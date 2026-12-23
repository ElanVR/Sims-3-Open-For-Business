using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace.CAS;
using Sims3.UI;
namespace Sims3.Gameplay{}
namespace Sims3.SimIFace{public class ResetException:Exception{}}
namespace Sims3.Gameplay.Autonomy{[AttributeUsage(AttributeTargets.Class)]public class DoesntRequireTuningAttribute:Attribute{}}
namespace Sims3.SimIFace.CAS{public enum OutfitCategories{Everyday,Formalwear,Athletic,Career}}
namespace Sims3.Gameplay.Core{public class Lot{public string Name="Lot";public bool IsCommunityLot=true;public int Id;}public static class GameUtils{public static int GetCurrentWorld(){return 1;}}}
namespace Sims3.Gameplay.CAS{
 public class SimDescription{public static Dictionary<ulong,SimDescription> All=new Dictionary<ulong,SimDescription>();public ulong SimDescriptionId;public bool TeenOrAbove=true;public string FullName="Employee";public Sim CreatedSim;public int GetOutfitCount(OutfitCategories c){return 2;}public static SimDescription Find(ulong id){SimDescription result;return All.TryGetValue(id,out result)?result:null;}}
}
namespace Sims3.Gameplay.Actors{
 public class Sim{public SimDescription SimDescription;public Lot LotCurrent,LotHome;public bool HasBeenDestroyed;public string FullName{get{return SimDescription.FullName;}}public OutfitCategories CurrentOutfitCategory;public int CurrentOutfitIndex;public List<InteractionObjectPair> Interactions=new List<InteractionObjectPair>();public Sim(ulong id){SimDescription=new SimDescription{SimDescriptionId=id,CreatedSim=this,FullName="Sim "+id};SimDescription.All[id]=SimDescription;}public void RemoveInteractionByType(InteractionDefinition d){for(int n=0;n<Interactions.Count;n++)if(Interactions[n].InteractionDefinition.GetType()==d.GetType()){Interactions.RemoveAt(n);break;}}public void AddInteraction(InteractionDefinition d){Interactions.Add(new InteractionObjectPair{InteractionDefinition=d});}public bool SwitchToOutfitWithoutSpin(OutfitCategories c,int i){CurrentOutfitCategory=c;CurrentOutfitIndex=i;return true;}}
}
namespace Sims3.Gameplay.Interactions{
 public delegate string GreyedOutTooltipCallback();public class InteractionObjectPair{public InteractionDefinition InteractionDefinition;}public class InteractionDefinition{}
 public class ImmediateInteraction<A,T>{public A Actor;public T Target;public InteractionDefinition InteractionDefinition;protected virtual bool Run(){return true;}public bool Invoke(){return Run();}}
 public class ImmediateInteractionDefinition<A,T,I>:InteractionDefinition{public virtual string[] GetPath(bool f){return null;}protected virtual string GetInteractionName(A a,T t,InteractionObjectPair p){return null;}protected virtual bool Test(A a,T t,bool auto,ref GreyedOutTooltipCallback tip){return true;}}
}
namespace Sims3.UI{
 public class ObjectPicker{public class RowInfo{public object Item;public string Name,State;public RowInfo(object item,string name,string state){Item=item;Name=name;State=state;}}}
 public static class StringInputDialog{public static string Value;public static Action During;public static string Show(string a,string b,string c,bool numeric,int max){if(During!=null)During();return Value;}}
 public static class TwoButtonDialog{public static bool Answer;public static Action During;public static bool Show(string a,string yes,string no){if(During!=null)During();return Answer;}}
 public static class SimpleMessageDialog{public static int Count;public static string Text;public static void Show(string title,string message){Count++;Text=message;}}
}
namespace Elanvr.OpenForBusiness{
 public class SaveData{public List<BusinessData> Businesses=new List<BusinessData>();}
 public static class Bootstrap{public static bool Ready=true;public static int Generation;public static double Now=100;public static int Notices;public static void Trace(string text){}public static void Notify(Sim s,string text,bool error){Notices++;}public static void Error(string action,Exception ex){throw ex;}}
 public static class Registry{public static SaveData Data=new SaveData();public static Dictionary<BusinessData,Lot> Lots=new Dictionary<BusinessData,Lot>();public static HashSet<BusinessData> Owned=new HashSet<BusinessData>();public static TalentData Talent=new TalentData();public static BusinessData At(Lot lot){foreach(KeyValuePair<BusinessData,Lot> entry in Lots)if(entry.Value==lot)return entry.Key;return null;}public static Lot Lot(BusinessData b){Lot result;return b!=null&&Lots.TryGetValue(b,out result)?result:null;}public static TalentData Talents(ulong id){return Talent;}public static bool Owns(Sim actor,BusinessData b){return actor!=null&&b!=null&&actor.SimDescription.SimDescriptionId==1&&Owned.Contains(b);}}
 public class BusinessSession{public bool Reserved;public int Releases;public bool CheckoutReserved(ulong id){return Reserved;}public void ReleaseEmployee(ulong id,bool onBreak){Releases++;}}
 public static class Market{public static BusinessSession Live=new BusinessSession();public static int Settlements,Homes;public static BusinessSession Session(BusinessData b,bool create){return Live;}public static void SettleWage(BusinessData b,StaffData e){Settlements++;}public static void SendEmployeeHome(BusinessData b,StaffData e){Homes++;SettleWage(b,e);e.SentHome=true;}public static bool IsHomeBusiness(BusinessData b){return false;}public static BusinessData Create(Sim actor,Lot lot,BusinessKind kind,string name){throw new Exception("Unexpected local registration");}public static void SetPriceBand(BusinessData b,int v,bool all){}public static bool SetOpen(BusinessData b,bool open){b.Open=open;return true;}public static void Unregister(BusinessData b){Registry.Data.Businesses.Remove(b);}}
 public static class RestaurantFlow{public static bool Reserved;public static bool ReservedWorker(ulong id){return Reserved;}}
 public static class SalonService{public static bool Reserved;public static bool ReservedWorker(ulong id){return Reserved;}}
 public static class EmployeeNeeds{public static void StartBreak(StaffData e,double now,bool automatic){e.OnBreak=true;e.AutomaticNeedBreak=automatic;e.BreakUntil=now+60;}public static bool Resume(Sim sim,BusinessData b,StaffData e,double now){return true;}}
 public static class BusinessUniformDialog{public static Action During;public static BusinessUniformData Choice;public static BusinessUniformData Show(Sim a,Sim t,BusinessData b,StaffData e){if(During!=null)During();return Choice;}}
 public static class EmployeeUniforms{public static int Assigns;public static void Assign(Sim s,BusinessData b,StaffData e,BusinessUniformData u){Assigns++;}public static void Apply(Sim s,StaffData e){}public static void Restore(Sim s,StaffData e){}}
 public static class BusinessHud{public static void Show(Sim actor,BusinessData b){}}
 // Pure collaborator spy: rule qualification, wage arithmetic, coordination and persistence are tested against the real BusinessManagers helper by verify_managers_0290.py.
 public static class BusinessManagers{
  public static bool Authority=true,Eligible=true,CanPhone=true,AcceptCheckIn=true;public static int Promoted,Demoted,Minded,Checked,Reported,Directed;public static BusinessData CheckedBusiness;
  public static bool IsManager(StaffData e){e.EnsureManagerRank();return e.Manager;}
  public static bool CanPromote(BusinessData b,StaffData e){return Eligible&&!IsManager(e);}
  public static bool Promote(BusinessData b,StaffData e){Promoted++;return true;}
  public static bool Demote(BusinessData b,StaffData e){Demoted++;return true;}
  public static bool SetMindStore(BusinessData b,StaffData e,bool value){Minded++;return true;}
  public static bool CanDirect(Sim a,BusinessData b,StaffData e){Directed++;return Authority;}
  public static bool HasAssignedManager(BusinessData b){foreach(StaffData e in b.Employees)if(!e.Quit&&IsManager(e))return true;return false;}
  public static bool CheckInDue(BusinessData b){return true;}
  public static bool CallAvailable(BusinessData b){return HasAssignedManager(b)&&CheckInDue(b);}
  public static bool CanCheckIn(Sim a){return a!=null&&CanPhone;}
  public static bool CheckIn(Sim a,BusinessData b){Checked++;CheckedBusiness=b;return AcceptCheckIn;}
  public static string Report(BusinessData b){Reported++;return "Report "+b.Name;}
 }
 public static class BusinessManagerCall{public static bool Queue(Sim a,BusinessData b){if(!BusinessManagers.CheckIn(a,b))return false;SimpleMessageDialog.Show(b.Name,BusinessManagers.Report(b));return true;}}
 public static partial class BusinessUI{
  internal static readonly string[] JobNames={"Ventas","Caja","Reposición","Limpieza","Fabricación","Cocina","Estilismo","Gerente","Camarero","Recepción"};
  public static Queue<object> Answers=new Queue<object>();public static List<ObjectPicker.RowInfo> Offered;public static Action DuringPick;public static int Picks;public static string Executed;public static ulong ExecutedEmployee;
  public static bool Valid(Sim actor,BusinessData b){return Bootstrap.Ready&&actor!=null&&!actor.HasBeenDestroyed&&Registry.Data.Businesses.Contains(b)&&Registry.Owns(actor,b)&&Registry.Lot(b)!=null;}
  public static bool ValidLocal(Sim actor,BusinessData b){return Valid(actor,b)&&actor.LotCurrent==Registry.Lot(b);}
  public static ObjectPicker.RowInfo Row(object item,string name,string state){return new ObjectPicker.RowInfo(item,name,state);}
  public static ObjectPicker.RowInfo Person(object item,SimDescription d,string state){return Row(item,d==null?"Unavailable":d.FullName,state);}
  public static object Pick(string title,List<ObjectPicker.RowInfo> rows){Picks++;Offered=rows;if(DuringPick!=null){Action action=DuringPick;DuringPick=null;action();}return Answers.Count>0?Answers.Dequeue():null;}
  private static string Action(string title,params string[] actions){List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(string action in actions)rows.Add(Row(action,action,""));return Pick(title,rows)as string;}
  private static int? Number(string title,string prompt,int value,int min,int max){return null;}
  private static void Hire(Sim actor,BusinessData b){}
  public static void Execute(Sim actor,BusinessData b,string command,ulong employee){Executed=command;ExecutedEmployee=employee;}
 }
}
