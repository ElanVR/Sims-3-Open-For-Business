using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
class SignFlowTests
{
 static int checks;static void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;}
 static void Main()
 {
  var lot=new Lot();var b=new BusinessData{Kind=BusinessKind.Retail};Registry.LotValue=lot;Registry.Data.Businesses.Add(b);var sign=new OpenClosedSign{LotCurrent=lot};var second=new OpenClosedSign{LotCurrent=lot};lot.Signs.AddRange(new[]{sign,second});sign.RefreshState(true);Check(sign.LastModel.InstanceId==872664978597528769UL,"closed model on load");
  var d=new SimDescription{SimDescriptionId=10,FullName="Cajero"};var sim=new Sim{SimDescription=d,LotHome=new Lot()};d.CreatedSim=sim;SimDescription.All[10]=d;var staff=new StaffData{SimId=10,SentHome=true};b.Employees.Add(staff);
  Market.HasRegister=false;Check(Market.SetOpen(b,true)&&b.Open,"missing retail register does not prevent other services from opening");Market.SetOpen(b,false);Market.HasRegister=true;Check(Market.SetOpen(b,true)&&b.Open&&!b.StaffOnDuty&&staff.SentHome,"opening does not summon staff");Check(sign.LastModel.InstanceId==5405248922074170353UL&&second.LastModel.InstanceId==sign.LastModel.InstanceId,"all placed signs switch to same open model");int before=sign.ModelChanges;Market.SetOpen(b,true);Check(sign.ModelChanges==before,"unchanged state avoids repeated model swaps");
  Check(Market.CallStaff(b)==1&&b.StaffOnDuty&&!staff.SentHome&&Market.Live.Wakes==1,"summon wakes employee while public state independent");Check(Market.CallStaff(b)==0&&staff.ShiftWorkedMinutes==0,"repeated summon cannot reset active shift");
  var v=new VisitData{BasketCount=2};Market.Live.Customers.Add(v);Check(Market.SetOpen(b,false)&&!b.Open&&b.StaffOnDuty&&!staff.SentHome,"close keeps staff available for cleanup");Check(Market.Live.Customers.Count==0&&v.Removed&&v.SentHome,"closing removes customers with unpaid baskets too");Check(sign.LastModel.InstanceId==872664978597528769UL&&second.LastModel.InstanceId==sign.LastModel.InstanceId,"both signs show closed");
  staff.Accrue(60);Bootstrap.Now=100;sim.MoodManager.MoodValue=0;Market.DismissStaff(b);Check(staff.SentHome&&!b.StaffOnDuty&&staff.RestRecorded&&staff.RestDurationMinutes==240&&staff.LastSentHomeMinutes==100,"dismiss records original-ratio rest for completed shift");Check(Market.Settlements==1&&Market.Live.Released==1&&Market.Live.Exited,"dismiss pays wages and releases session");Check(sim.InteractionQueue.Added==1,"NPC employee routed home");Bootstrap.Now=101;Check(Market.CallStaff(b)==0&&staff.SentHome&&!b.StaffOnDuty,"not rested employee is not summoned");Check(Bootstrap.LastMessage.Contains("239"),"remaining simulated minutes reported");
  Bootstrap.Now=340;Check(Market.CallStaff(b)==1&&!staff.SentHome&&!staff.RestRecorded&&b.StaffOnDuty&&!b.Open,"rested staff can prepare a closed business");Check(Market.Live.Wakes==2,"recalled workers resume immediately");
  staff.SentHome=true;b.StaffOnDuty=false;sim.Occupation=new Occupation{IsAtWork=true};Check(Market.CallStaff(b)==0,"another active job prevents summon");sim.Occupation=null;d.AssignedRole=new object();Check(Market.CallStaff(b)==0,"service role prevents summon");d.AssignedRole=null;staff.Quit=true;Check(Market.CallStaff(b)==0&&!SignRules.CanSummon(b),"quit employee excluded");staff.Quit=false;
  Check(SignRules.CanOperate(true,false,true,true)&&SignRules.CanOperate(false,true,true,true),"owner family and manager permissions");Check(!SignRules.CanOperate(false,false,true,true)&&!SignRules.CanOperate(true,false,false,true)&&!SignRules.CanOperate(true,false,true,false),"visitor child and wrong property rejected");
  for(int wage=0;wage<8;wage++){int pay=wage*25;int level=Math.Max(0,Math.Min(6,wage-1));Check(SignRules.WageLevel(pay,100)==level,"original seven wage percentage tiers");}
  Check(SignRules.RestMinutes(100,100,100)==480&&SignRules.RestMinutes(-100,100,100)==0&&SignRules.RestMinutes(0,25,100)==300&&SignRules.RestMinutes(0,175,100)==180,"ratio and wage rest adjustments from local tuning");Check(SignRules.RestMinutes(float.NaN,100,100)==240&&SignRules.RestMinutes(float.PositiveInfinity,100,100)==240,"invalid mood remains bounded");
  staff.RestRecorded=true;staff.LastSentHomeMinutes=400;staff.RestDurationMinutes=180;Check(SignRules.RemainingRest(staff,410)==170&&SignRules.RemainingRest(staff,390)==180,"rest timestamp and backwards clock bounded");
  Registry.Data.Businesses.Clear();sign.RefreshState(false);Check(sign.LastModel.InstanceId==872664978597528769UL,"unregistered lot sign defaults closed");Registry.LotValue=null;var offLot=new OpenClosedSign{InWorld=false};offLot.RefreshState(true);Check(offLot.ModelChanges==0,"inventory sign does not change world model");
  Registry.Data.Businesses.Add(b);Registry.LotValue=lot;sim.SimDescription.TeenOrAbove=true;sim.OwnerFamily=true;staff.SentHome=true;staff.RestRecorded=false;b.StaffOnDuty=false;b.Open=false;
  var action=new Elanvr.OpenForBusiness.SignInteractionHost{Actor=sim,Target=sign,InteractionDefinition=new Elanvr.OpenForBusiness.SignInteractionHost.Definition{Command=0}};sim.RouteSuccess=false;Check(!action.Execute()&&!b.Open&&action.Entries==0,"inaccessible sign cannot change business state");sim.RouteSuccess=true;Check(action.Execute()&&b.Open&&sim.Animations==1&&action.Entries==1&&action.Exits==1,"routed sign opens using native animation and balanced lifecycle");
  sim.Cancelled=true;Check(!action.Execute()&&b.Open&&action.Entries==2&&action.Exits==2,"cancelled sign use does not change business state");sim.Cancelled=false;sim.OwnerFamily=false;Check(!action.Execute()&&b.Open,"visitor cannot operate sign");sim.OwnerFamily=true;sim.SimDescription.TeenOrAbove=false;Check(!action.Execute(),"child cannot use sign");sim.SimDescription.TeenOrAbove=true;
  action.InteractionDefinition=new Elanvr.OpenForBusiness.SignInteractionHost.Definition{Command=1};Check(action.Execute()&&b.Open&&b.StaffOnDuty&&!staff.SentHome,"routed summon preserves open state");action.InteractionDefinition=new Elanvr.OpenForBusiness.SignInteractionHost.Definition{Command=2};Check(action.Execute()&&b.Open&&!b.StaffOnDuty&&staff.SentHome,"routed dismissal preserves open state");
  Check(sign.LastModel.TypeId==0x01661233&&sign.LastModel.GroupId==0x18000001,"live model switch uses MODL resource, not the VPXY instantiation proxy");
  Console.WriteLine(checks+" open/closed sign flow assertions passed (production methods; simulator doubles, no game executed)");
 }
}
namespace Sims3.SimIFace{
 [AttributeUsage(AttributeTargets.Class|AttributeTargets.Field)]public class PersistableAttribute:Attribute{public PersistableAttribute(){}public PersistableAttribute(bool value){}}
 public class ResetException:Exception{}public struct ResourceKey{public ulong InstanceId;public uint TypeId,GroupId;public ResourceKey(ulong instance,uint type,uint group){InstanceId=instance;TypeId=type;GroupId=group;}}
}
namespace Sims3.Gameplay.Abstracts{
 public class GameObject{public object ObjectId;public bool HasBeenDestroyed,InWorld=true;public Lot LotCurrent;public ResourceKey LastModel;public int ModelChanges;public virtual void OnStartup(){}public virtual string GetLocalizedName(){return "";}public void SetModel(ResourceKey key){if(key.TypeId!=0x01661233)throw new Exception("ObjectSetModel requires a render MODL resource");LastModel=key;ModelChanges++;}}
}
namespace Sims3.Gameplay.Core{public class Lot{public bool IsResidentialLot;public List<OpenClosedSign> Signs=new List<OpenClosedSign>();public IEnumerable<T> GetObjects<T>(){foreach(var s in Signs)if(s is T)yield return (T)(object)s;}}}
namespace Sims3.Gameplay.CAS{public class SimDescription{public static Dictionary<ulong,SimDescription> All=new Dictionary<ulong,SimDescription>();public ulong SimDescriptionId;public string FullName;public bool IsDead,TeenOrAbove=true;public object Household=new object(),AssignedRole;public Sim CreatedSim;public static SimDescription Find(ulong id){return All.ContainsKey(id)?All[id]:null;}}}
namespace Sims3.Gameplay.Actors{
 public class MoodManager{public float MoodValue;}public class Occupation{public bool IsAtWork;}public class Queue{public int Added;public void Add(object value){Added++;}}
 public class Sim{public SimDescription SimDescription;public MoodManager MoodManager=new MoodManager();public Occupation Occupation;public bool IsSelectable,OwnerFamily,Cancelled,HasBeenDestroyed,RouteSuccess=true;public int Animations;public bool RouteToObjectRadius(Sims3.Gameplay.Abstracts.GameObject target,float distance){return RouteSuccess;}public void PlaySoloAnimation(string name,bool yield){Animations++;}public bool HasExitReason(Sims3.Gameplay.Interactions.ExitReason reason){return Cancelled;}public Lot LotHome;public Queue InteractionQueue=new Queue();}
}
namespace Sims3.Gameplay.Interactions{public enum ExitReason{Default}public enum InteractionPriorityLevel{UserDirected}public class InteractionPriority{public InteractionPriority(InteractionPriorityLevel value){}}}
namespace Sims3.Gameplay.Objects{public static class GoHome{public static Factory Singleton=new Factory();public class Factory{public object CreateInstance(Lot target,Sim actor,Sims3.Gameplay.Interactions.InteractionPriority p,bool autonomous,bool cancel){return new object();}}}}
namespace Elanvr.OpenForBusiness{
 public static class BusinessManagers{public static bool IsManager(StaffData e){return e!=null&&!e.Quit&&e.IsManager;}}
 public static class EmployeeManagement{public static void RestoreUniform(Sim sim,StaffData e){}}
 public class Save{public List<BusinessData> Businesses=new List<BusinessData>();}public static class Registry{public static Save Data=new Save();public static Lot LotValue;public static bool Owns(Sim sim,BusinessData b){return sim.OwnerFamily;}public static TalentData Talents(ulong id){return new TalentData();}public static BusinessData At(Lot lot){return Data.Businesses.Count==0?null:Data.Businesses[0];}public static object Household(BusinessData b){return new object();}public static Lot Lot(BusinessData b){return LotValue;}public static Sim Owner(BusinessData b){return null;}}
 public static class Bootstrap{public static bool Ready=true;public static double Now;public static string LastMessage;public static void Trace(string line){}public static void Notify(Sim actor,string message,bool bad){LastMessage=message;}public static void Error(string where,Exception error){throw error;}public static void Defer(Action action){action();}public static void Bind(Sims3.Gameplay.Abstracts.GameObject obj){}}
 public static partial class Market{public static bool IsBusinessSign(Sims3.Gameplay.Abstracts.GameObject target){return target is OpenClosedSign;}public static bool HasRegister=true;public static int Settlements;public static BusinessSession Live=new BusinessSession();public static object Register(BusinessData b){return HasRegister?new object():null;}public static bool OwnsBusinessProperty(BusinessData b){return true;}public static BusinessSession Session(BusinessData b,bool create){return Live;}public static int FairWage(SimDescription d){return 15;}public static void SettleWage(BusinessData b,StaffData e){Settlements++;}}
 public enum RestaurantStage{WaitingHost,Seating,WaitingOrder,WaitingFood,Paid}public class RestaurantParty{public RestaurantStage Stage;}public class VisitData{public RestaurantParty DiningParty;public int BasketCount;public bool Removed,SentHome;}
 public partial class BusinessSession{public List<VisitData> Customers=new List<VisitData>();public int Wakes,Released;public bool Exited;public void WakeStaff(){Wakes++;}public void ReleaseEmployee(ulong id){Released++;}public void Exit(){Exited=true;}public void Remove(VisitData v,bool home){v.Removed=true;v.SentHome=home;Customers.Remove(v);}}
}

namespace Elanvr.OpenForBusiness{public partial class SignInteractionHost{
 public Sim Actor;public Sims3.Gameplay.Abstracts.GameObject Target;public object InteractionDefinition;public int Entries,Exits;public class Definition{public int Command;}public bool Execute(){return Run();}void StandardEntry(){Entries++;}void StandardExit(){Exits++;}void BeginCommodityUpdates(){}void EndCommodityUpdates(bool done){}
}}

namespace Sims3.SimIFace{public static class Objects{public static void EnableDropShadow(object id,bool value){}}}

namespace Elanvr.OpenForBusiness{public static class RestaurantFlow{public static bool Setup(BusinessData b,out string missing){missing="";return true;}}}
