using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.DreamsAndPromises;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // 0.38.39 (user, 13/12/2026): when world progression (NRaas "assign dream job to employed") gives an employee the
 // career of his lifetime wish, he resigns. The owner of the active household is asked: convince him without a raise
 // (50 % he stays), offer a raise (70 %) or let him go. NPC owners try without a raise. One who stays is not tempted
 // again for a week: NRaas offers it again every few hours, and it is silently taken back meanwhile.
 // Retirement (NRaas Retired occupation, native or MasterController kRetired) ends the employment, with a notice.
 public static class EmployeeOffers
 {
  public const int StayChance=50,RaiseStayChance=70;public const double LoyaltyMinutes=7*24*60;
  public enum Choice{Convince,Raise,LetGo}
  // Bench hook: answers the owner's dialog without the native modal (null: the real dialog).
  [Persistable(false)]internal static Converter<int,Choice?> BenchChooser;[Persistable(false)]internal static int BenchRoll=-1;
  [Persistable(false)]internal static Predicate<Occupation> BenchDream;
  [Persistable(false)]private static readonly Dictionary<ulong,Occupation> Open=new Dictionary<ulong,Occupation>();

  // Called by EmployeeEmployment.Ensure for a non-selectable employee outside the owning household holding a
  // foreign occupation. true: handled here (pending, resigned or retired), Ensure must not take the job back.
  internal static bool Handle(BusinessData b,StaffData e,SimDescription d,Occupation job)
  {
   if(b==null||e==null||d==null||job==null)return false;
   if(IsRetirement(job)){Retire(b,e,d,"nraas");return true;}
   Occupation pending;if(Open.TryGetValue(e.SimId,out pending)){if(pending==job)return true;Open.Remove(e.SimId);}
   if(Bootstrap.Now<e.DreamLoyalUntil||!IsDream(d,job))return false;
   Household owner=Registry.Household(b);
   if(owner!=null&&owner==Household.ActiveHousehold){Open[e.SimId]=job;Ask(b,e,d,job);return true;}
   Resolve(b,e,d,job,Choice.Convince,"npc_owner");return true;
  }
  internal static bool IsRetirement(Occupation job){return job!=null&&!(job is EmployeeOccupation)&&job.GetType().Name=="Retired";}

  // The career of the lifetime wish (native), or one of NRaas StoryProgression's dream jobs for that wish.
  internal static bool IsDream(SimDescription d,Occupation job)
  {
   if(d==null||job==null)return false;if(BenchDream!=null)return BenchDream(job);OccupationNames guid=job.Guid;
   try{DreamNodeInstance node;if(DreamsAndPromisesManager.sMajorWishes!=null&&DreamsAndPromisesManager.sMajorWishes.TryGetValue(d.LifetimeWish,out node)&&node!=null&&node.InputSubject!=null&&node.InputSubject.mType==DreamNodePrimitive.InputSubjectType.Career&&(OccupationNames)node.InputSubject.EnumValue==guid)return true;}
   catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("DreamJob native",ex);}
   try{MethodInfo m=NRaasDreamJobs();if(m==null)return false;IEnumerable list=m.Invoke(null,new object[]{d})as IEnumerable;if(list==null)return false;
    foreach(object item in list){if(item==null)continue;FieldInfo f=item.GetType().GetField("mCareer",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance);if(f!=null&&(OccupationNames)f.GetValue(item)==guid)return true;}}
   catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("DreamJob NRaas",ex);}
   return false;
  }
  [Persistable(false)]private static MethodInfo sDreamJobs;[Persistable(false)]private static bool sDreamJobsSearched;
  private static MethodInfo NRaasDreamJobs()
  {
   if(sDreamJobsSearched)return sDreamJobs;sDreamJobsSearched=true;
   foreach(Assembly a in AppDomain.CurrentDomain.GetAssemblies())
   {Type t=a.GetType("NRaas.StoryProgressionSpace.Managers.ManagerCareer",false);if(t==null)continue;sDreamJobs=t.GetMethod("GetDreamJob",BindingFlags.Public|BindingFlags.Static,null,new Type[]{typeof(SimDescription)},null);break;}
   return sDreamJobs;
  }

  public static int RaiseWage(StaffData e,SimDescription d)
  {
   int fair=Market.FairWage(d);int level=BusinessPresentation.WageLevel(e.HourlyWage,fair);int wage=BusinessPresentation.WageFor(fair,Math.Min(6,level+1));
   return wage>e.HourlyWage?wage:BusinessRules.ClampWage(e.HourlyWage+5);
  }
  private static string Title(BusinessData b,StaffData e,SimDescription d)
  {return OFBLocalization.Text("{0} ({1} de {2})",d.FullName,BusinessUI.StaffRank(e),BusinessInfoDialog.DisplayName(b));}

  private static void Ask(BusinessData b,StaffData e,SimDescription d,Occupation job)
  {
   int generation=Bootstrap.Generation;ulong id=e.SimId;
   Bootstrap.Trace("EMPLOYEE_DREAM_OFFER; lot="+b.LotId+"; sim="+id+"; career="+job.Guid+"; owner=active");
   Bootstrap.Defer(delegate
   {
    try
    {
     if(generation!=Bootstrap.Generation||!Bootstrap.Ready)return;
     if(!Still(b,e,d,job)){Open.Remove(id);return;}
     int raise=RaiseWage(e,d);Choice choice;
     Choice? bench=BenchChooser==null?null:BenchChooser(raise);
     if(bench.HasValue)choice=bench.Value;
     else
     {
      // Short buttons (bench 20261213_201628: longer labels overflowed the native button); the raise goes in the text.
      string text=OFBLocalization.Text("{0} recibió una propuesta para su trabajo de ensueño: {1}. Le interesa mucho y presenta su renuncia.",Title(b,e,d),job.CareerName)+"\n\n"+OFBLocalization.Text("Si le ofreces un aumento, cobrará §{0}/h.",raise);
      ThreeButtonDialog.ButtonPressed pressed=ThreeButtonDialog.Show(text,OFBLocalization.Text("Convencer"),OFBLocalization.Text("Ofrecer aumento"),OFBLocalization.Text("Dejar que se vaya"));
      Bootstrap.Trace("EMPLOYEE_DREAM_DIALOG; sim="+id+"; pressed="+pressed);
      choice=pressed==ThreeButtonDialog.ButtonPressed.FirstButton?Choice.Convince:pressed==ThreeButtonDialog.ButtonPressed.SecondButton?Choice.Raise:Choice.LetGo;
     }
     Open.Remove(id);
     if(generation!=Bootstrap.Generation||!Bootstrap.Ready||!Still(b,e,d,job))return;
     Resolve(b,e,d,job,choice,"owner");
    }
    catch(ResetException){throw;}
    catch(Exception ex){Open.Remove(id);Bootstrap.Error("EmployeeDreamOffer",ex);}
   });
  }
  private static bool Still(BusinessData b,StaffData e,SimDescription d,Occupation job)
  {return b!=null&&e!=null&&!e.Quit&&b.Employees.Contains(e)&&Registry.Data.Businesses.Contains(b)&&d!=null&&!d.IsDead&&d.Occupation==job;}

  internal static void Resolve(BusinessData b,StaffData e,SimDescription d,Occupation job,Choice choice,string who)
  {
   int roll=BenchRoll>=0?BenchRoll:RandomUtil.GetInt(0,99);int chance=choice==Choice.Raise?RaiseStayChance:choice==Choice.Convince?StayChance:0;
   bool stays=choice!=Choice.LetGo&&roll<chance;int wage=e.HourlyWage;
   if(stays)
   {
    if(choice==Choice.Raise){Market.SettleWage(b,e);e.HourlyWage=RaiseWage(e,d);}
    e.DreamLoyalUntil=Bootstrap.Now+LoyaltyMinutes;
    EmployeeRecruitment.ReleaseOccupation(d);if(d.Occupation==null)EmployeeOccupation.Assign(d,b);
    Tell(b,choice==Choice.Raise?OFBLocalization.Text("{0} acepta el aumento y se queda en {1}.",d.FullName,BusinessInfoDialog.DisplayName(b)):OFBLocalization.Text("{0} se deja convencer y se queda en {1}.",d.FullName,BusinessInfoDialog.DisplayName(b)),d,false);
   }
   else
   {
    Market.SendEmployeeHome(b,e);e.Quit=true;
    Tell(b,choice==Choice.LetGo?OFBLocalization.Text("{0} deja {1} para ir tras su trabajo de ensueño.",d.FullName,BusinessInfoDialog.DisplayName(b)):OFBLocalization.Text("{0} no cambia de opinión y deja {1} para ir tras su trabajo de ensueño.",d.FullName,BusinessInfoDialog.DisplayName(b)),d,true);
   }
   Bootstrap.Trace("EMPLOYEE_DREAM_DECISION; lot="+b.LotId+"; sim="+e.SimId+"; career="+job.Guid+"; by="+who+"; choice="+choice+"; roll="+roll+"; chance="+chance+"; stays="+stays+"; wage="+wage+"->"+e.HourlyWage+"; occupation="+(d.Occupation==null?"none":d.Occupation.GetType().Name));
  }

  // The employee retires: he leaves the business (wage settled) and keeps his retirement.
  internal static void Retire(BusinessData b,StaffData e,SimDescription d,string source)
  {
   if(b==null||e==null||e.Quit||!b.Employees.Contains(e))return;
   string title=d==null?string.Empty:Title(b,e,d);
   Market.SendEmployeeHome(b,e);e.Quit=true;Open.Remove(e.SimId);
   if(d!=null)Tell(b,OFBLocalization.Text("{0} se jubila y deja el negocio.",title),d,false);
   Bootstrap.Trace("EMPLOYEE_RETIRED; lot="+b.LotId+"; sim="+e.SimId+"; source="+source);
  }
  // Only the active household (the owner's) hears about it, with the employee's portrait when he is in the world.
  private static void Tell(BusinessData b,string text,SimDescription d,bool bad)
  {
   Bootstrap.Trace("EMPLOYEE_OFFER_NOTICE; lot="+b.LotId+"; sim="+(d==null?0:d.SimDescriptionId)+"; text="+text);
   Household owner=Registry.Household(b);if(owner==null||owner!=Household.ActiveHousehold)return;
   try{Sim sim=d==null?null:d.CreatedSim;ObjectGuid portrait=sim==null?ObjectGuid.InvalidObjectGuid:sim.ObjectId;
    StyledNotification.Show(new StyledNotification.Format(OFBLocalization.Text("Abren Negocios\n{0}",text),portrait,bad?StyledNotification.NotificationStyle.kGameMessageNegative:StyledNotification.NotificationStyle.kSimTalking));}
   catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("EmployeeOfferNotice",ex);}
  }
  public static void Stop(){Open.Clear();BenchChooser=null;BenchRoll=-1;BenchDream=null;}
 }
}
