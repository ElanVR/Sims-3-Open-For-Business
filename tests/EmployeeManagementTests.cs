using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace.CAS;
class EmployeeManagementTests
{
 static int checks;static void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;}
 static EmployeeManagement.Definition D(EmployeeManagement.Command c){return new EmployeeManagement.Definition(c,StaffJob.Restock);}
 static bool Run(Sim owner,Sim worker,EmployeeManagement.Command c){return new EmployeeManagement{Actor=owner,Target=worker,InteractionDefinition=D(c)}.Invoke();}
 static void Main(){
  var owner=new Sim(1);var worker=new Sim(2);var visitor=new Sim(3);worker.LotCurrent=visitor.LotCurrent=owner.LotCurrent;
  var b=new BusinessData();Registry.Current=b;Registry.OwnerId=1;var staff=new StaffData{SimId=2,Job=StaffJob.Cashier};b.Employees.Add(staff);
  EmployeeManagement.Bind(worker);Check(worker.Interactions.Count==21,"all employee commands installed without a gated root");EmployeeManagement.Bind(worker);Check(worker.Interactions.Count==21,"binding does not duplicate actions");
  Check(D(EmployeeManagement.Command.Wage).Available(owner,worker),"owner manages closed business too");Check(!D(EmployeeManagement.Command.Wage).Available(visitor,worker),"visitor cannot manage");owner.SimDescription.TeenOrAbove=false;Check(!D(EmployeeManagement.Command.Wage).Available(owner,worker),"child cannot manage staff");owner.SimDescription.TeenOrAbove=true;Check(!D(EmployeeManagement.Command.Wage).Available(worker,worker),"no self management");
  Market.Live.Reserved=true;Check(Run(owner,worker,EmployeeManagement.Command.Break)&&!staff.OnBreak,"linked checkout protected from duty changes");Market.Live.Reserved=false;Run(owner,worker,EmployeeManagement.Command.Break);Check(staff.OnBreak&&staff.BreakUntil==Bootstrap.Now+60&&Market.Live.Releases==1,"timed break releases role");EmployeeDuty.Urgent=true;Run(owner,worker,EmployeeManagement.Command.Resume);Check(staff.OnBreak,"resume cannot suppress urgent needs");EmployeeDuty.Urgent=false;Run(owner,worker,EmployeeManagement.Command.Resume);Check(!staff.OnBreak,"worker can resume");
  Run(owner,worker,EmployeeManagement.Command.Unassign);Check(staff.Unassigned,"unassigned duty persists");Run(owner,worker,EmployeeManagement.Command.Assign);Check(!staff.Unassigned&&staff.Job==StaffJob.Restock,"assign job restores duty");
  Sims3.UI.StringInputDialog.Value="30";Run(owner,worker,EmployeeManagement.Command.Wage);Check(staff.HourlyWage==30&&Market.Settlements==1,"old wages settled before new rate");Sims3.UI.StringInputDialog.Value="invalid";Run(owner,worker,EmployeeManagement.Command.Wage);Check(staff.HourlyWage==30,"invalid wages ignored");
  Check(!D(EmployeeManagement.Command.Promote).Available(owner,worker),"promotion needs badges");Registry.Talent.Experience[0]=1800;Registry.Talent.Experience[1]=1800;Check(D(EmployeeManagement.Command.Promote).Available(owner,worker),"qualified promotion");Run(owner,worker,EmployeeManagement.Command.Promote);Check(BusinessManagers.IsManager(staff)&&staff.Job==StaffJob.Restock&&staff.HourlyWage==30,"promotion retains duty and negotiated wage");Run(owner,worker,EmployeeManagement.Command.Demote);Check(!BusinessManagers.IsManager(staff)&&staff.Job==StaffJob.Restock&&staff.HourlyWage==30,"demotion retains duty and negotiated wage");
  var manager=new Sim(4){LotCurrent=owner.LotCurrent};b.Employees.Add(new StaffData{SimId=4,Job=StaffJob.Manager});Check(D(EmployeeManagement.Command.Wage).Available(manager,worker),"qualified manager manages staff");staff.Manager=true;Check(D(EmployeeManagement.Command.Wage).Available(manager,worker),"manager can manage peer manager under original common authority");staff.Manager=false;
  staff.HasUniform=true;staff.UniformCategory=(int)OutfitCategories.Formalwear;staff.UniformIndex=1;worker.CurrentOutfitCategory=OutfitCategories.Everyday;worker.CurrentOutfitIndex=0;EmployeeManagement.ApplyUniform(worker,staff);Check(staff.UniformApplied&&worker.CurrentOutfitCategory==OutfitCategories.Formalwear,"existing outfit applied");EmployeeManagement.RestoreUniform(worker,staff);Check(!staff.UniformApplied&&worker.CurrentOutfitCategory==OutfitCategories.Everyday,"original outfit restored");staff.UniformIndex=99;EmployeeManagement.ApplyUniform(worker,staff);Check(!staff.UniformApplied,"missing uniform not applied");
  Sims3.UI.TwoButtonDialog.Answer=false;Run(owner,worker,EmployeeManagement.Command.Fire);Check(!staff.Quit,"dismissal can be cancelled");Sims3.UI.TwoButtonDialog.Answer=true;Run(owner,worker,EmployeeManagement.Command.Fire);Check(staff.Quit&&staff.SentHome&&Market.Settlements==2,"dismissal settles wages and removes staff");Check(!D(EmployeeManagement.Command.Wage).Available(owner,worker),"dismissed employee loses commands");
  Check(EmployeePresentation.MoraleColor(80)!=EmployeePresentation.MoraleColor(50)&&EmployeePresentation.MoraleColor(50)!=EmployeePresentation.MoraleColor(30)&&EmployeePresentation.MoraleColor(30)!=EmployeePresentation.MoraleColor(0),"four satisfaction sphere colors");
  Console.WriteLine(checks+" employee management assertions passed (production interactions with simulator doubles; not an in-game test)");
 }
}
namespace Elanvr.OpenForBusiness
{
 public static class Bootstrap{public static bool Ready=true;public static int Generation;public static double Now=100;public static void Notify(Sim s,string text,bool error){}public static void Error(string action,Exception ex){throw ex;}}
 public static class Registry{public static BusinessData Current;public static ulong OwnerId;public static TalentData Talent=new TalentData();public static BusinessData At(object lot){return Current;}public static bool Owns(Sim sim,BusinessData b){return sim.SimDescription.SimDescriptionId==OwnerId;}public static TalentData Talents(ulong id){return Talent;}}
 public class BusinessSession{public bool Reserved;public int Releases;public bool CheckoutReserved(ulong id){return Reserved;}public void ReleaseEmployee(ulong id){Releases++;}public void ReleaseEmployee(ulong id,bool onBreak){Releases++;}}
 public static class Market{public static int Settlements;public static BusinessSession Live=new BusinessSession();public static BusinessSession Session(BusinessData b,bool create){return Live;}public static bool IsHomeBusiness(BusinessData b){return false;}public static void SettleWage(BusinessData b,StaffData e){Settlements++;}public static void SendEmployeeHome(BusinessData b,StaffData e){SettleWage(b,e);e.SentHome=true;}}
 public static class BusinessUI{public static string[] JobNames=new string[10];public static Sims3.UI.ObjectPicker.RowInfo Row(object item,string a,string z){return new Sims3.UI.ObjectPicker.RowInfo();}public static object Pick(string name,List<Sims3.UI.ObjectPicker.RowInfo> rows){return null;}}
 public static class EmployeeDuty{public static bool Urgent;public static bool UrgentNeed(Sim sim){return Urgent;}}
}
namespace Sims3.Gameplay{}
namespace Sims3.SimIFace{public class ResetException:Exception{}}
namespace Sims3.Gameplay.Autonomy{[AttributeUsage(AttributeTargets.Class)]public class DoesntRequireTuningAttribute:Attribute{}}
namespace Sims3.SimIFace.CAS{public enum OutfitCategories{Everyday,Formalwear,Athletic,Career}}
namespace Sims3.Gameplay.CAS{public class SimDescription{public ulong SimDescriptionId;public bool TeenOrAbove=true;public int GetOutfitCount(OutfitCategories c){return 2;}}}
namespace Sims3.Gameplay.Actors
{
 public class Sim{public SimDescription SimDescription;public object LotCurrent=new object();public bool HasBeenDestroyed;public string FullName="Employee";public OutfitCategories CurrentOutfitCategory;public int CurrentOutfitIndex;public List<InteractionObjectPair> Interactions=new List<InteractionObjectPair>();public Sim(ulong id){SimDescription=new SimDescription{SimDescriptionId=id};}public void RemoveInteractionByType(InteractionDefinition d){for(int n=0;n<Interactions.Count;n++)if(Interactions[n].InteractionDefinition.GetType()==d.GetType()){Interactions.RemoveAt(n);break;}}public void AddInteraction(InteractionDefinition d){Interactions.Add(new InteractionObjectPair{InteractionDefinition=d});}public bool SwitchToOutfitWithoutSpin(OutfitCategories c,int i){CurrentOutfitCategory=c;CurrentOutfitIndex=i;return true;}}
}
namespace Sims3.Gameplay.Interactions
{
 public delegate string GreyedOutTooltipCallback();public class InteractionObjectPair{public InteractionDefinition InteractionDefinition;}public class InteractionDefinition{}
 public class ImmediateInteraction<A,T>{public A Actor;public T Target;public InteractionDefinition InteractionDefinition;protected virtual bool Run(){return true;}public bool Invoke(){return Run();}}
 public class ImmediateInteractionDefinition<A,T,I>:InteractionDefinition{public virtual string[] GetPath(bool f){return null;}protected virtual string GetInteractionName(A a,T t,InteractionObjectPair p){return null;}protected virtual bool Test(A a,T t,bool auto,ref GreyedOutTooltipCallback tip){return true;}}
}
namespace Sims3.UI
{
 public class ObjectPicker{public class RowInfo{}}
 public static class StringInputDialog{public static string Value;public static string Show(string a,string b,string c,bool numeric,int max){return Value;}}
 public static class TwoButtonDialog{public static bool Answer;public static bool Show(string a,string yes,string no){return Answer;}}
}

namespace Elanvr.OpenForBusiness{public static class RestaurantFlow{public static bool ReservedWorker(ulong id){return false;}}}

namespace Elanvr.OpenForBusiness{
 public static class EmployeeNeeds{public static void StartBreak(StaffData e,double now,bool automatic){e.OnBreak=true;e.AutomaticNeedBreak=automatic;e.BreakUntil=now+60;}public static bool Resume(Sim sim,BusinessData b,StaffData e,double now){return !EmployeeDuty.Urgent;}}
 public static class BusinessUniformDialog{public static BusinessUniformData Show(Sim a,Sim t,BusinessData b,StaffData e){return null;}}
 public static class EmployeeUniforms{public static void Assign(Sim s,BusinessData b,StaffData e,BusinessUniformData u){}public static void Apply(Sim s,StaffData e){}public static void Restore(Sim s,StaffData e){}}
}

namespace Elanvr.OpenForBusiness{
 // This legacy suite tests interaction delegation. Manager rules are exercised with the real helper in the versioned manager suites.
 public static class BusinessManagers{
  public static bool IsManager(StaffData e){e.EnsureManagerRank();return e.Manager;}
  public static bool CanPromote(BusinessData b,StaffData e){return !e.Quit&&!IsManager(e)&&Registry.Talents(e.SimId).CanManage;}
  public static bool Promote(BusinessData b,StaffData e){if(!CanPromote(b,e))return false;e.Manager=true;return true;}
  public static bool Demote(BusinessData b,StaffData e){if(!IsManager(e))return false;e.Manager=false;return true;}
  public static bool SetMindStore(BusinessData b,StaffData e,bool value){if(!IsManager(e))return false;e.ManagerMindStore=value;return true;}
  public static bool CanDirect(Sim a,BusinessData b,StaffData e){StaffData actor=b.Employee(a.SimDescription.SimDescriptionId);return Registry.Owns(a,b)||actor!=null&&!actor.SentHome&&IsManager(actor);}
 }
 public static class SalonService{public static bool ReservedWorker(ulong id){return false;}}
}

// Legacy commit-rule boundary: the paired controller is exercised separately
// by BusinessSceneProtocol0340 against the production scene implementation.
namespace Elanvr.OpenForBusiness{public class EmployeeOrder{
 public int Wage=-1;public BusinessUniformData Uniform;
 public static bool Queue(Sims3.Gameplay.Actors.Sim actor,Sims3.Gameplay.Actors.Sim target,EmployeeManagement.Definition d){BusinessData b;StaffData e;if(!EmployeeManagement.Context(actor,target,out b,out e)||!d.Available(actor,target))return false;if(EmployeeManagement.Busy(b,e))return true;EmployeeOrder choice=new EmployeeOrder();if(d.Action==EmployeeManagement.Command.Wage){int wage;if(!int.TryParse(Sims3.UI.StringInputDialog.Value,out wage))return true;choice.Wage=BusinessRules.ClampWage(wage);}if(d.Action==EmployeeManagement.Command.Fire&&!Sims3.UI.TwoButtonDialog.Answer)return true;return EmployeeManagement.Apply(actor,target,d,choice);}
}}
