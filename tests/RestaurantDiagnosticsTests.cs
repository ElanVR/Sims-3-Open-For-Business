// Executes the passive production restaurant observer against hostile native doubles.
// Logging is enabled only by the unified controller, never by an observer event.
using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;using Sims3.SimIFace;
class RestaurantDiagnosticsTests{
 static int checks;static Lot lot;static BusinessData business;static BusinessSession session;
 static void Check(bool ok,string why){if(!ok)throw new Exception(why);checks++;}
 static void Reset(){RestaurantDiagnostics.Shutdown();Bootstrap.Logs.Clear();Bootstrap.Reports.Clear();Bootstrap.Notifications=0;Bootstrap.FailReport=false;Bootstrap.FailTrace=false;Bootstrap.Ready=true;Bootstrap.Now=100;Bootstrap.Generation++;OFBDebug.Enabled=false;Market.Sessions.Clear();SimDescription.Lookups=0;lot=new Lot{LotId=10};business=new BusinessData{Kind=BusinessKind.Restaurant,Open=true,World=1,LotId=10};Registry.Business=business;session=new BusinessSession{Business=business,Lot=lot};Market.Sessions.Add(session);Sim.ActiveActor=new Sim{LotCurrent=lot};}
 static RestaurantParty Party(){var p=new RestaurantParty{Id=1,Business=business,Generation=Bootstrap.Generation,ReceptionFlow=true,Stage=RestaurantStage.WaitingHost,Table=new GameObject()};p.Diners.Add(new RestaurantDiner{SimId=29103,Chair=new GameObject(),Plate=new GameObject()});session.DiningParties.Add(p);return p;}
 static bool Trace(string part){return Bootstrap.Logs.Exists(delegate(string s){return s.Contains(part);});}
 static void Main(){
  Reset();var p=Party();RestaurantDiagnostics.Event(p,"JOIN",p.Diners[0]);RestaurantDiagnostics.Fault(p,"CreateTray.Dome","ParentSlotUndefined");RestaurantDiagnostics.NativeStep(p,p.Diners[0],Sim.ActiveActor,"ASSIGNED ArrivePodium");
  Check(!OFBDebug.Enabled&&Bootstrap.Logs.Count==0&&Bootstrap.Reports.Count==0,"observer event/fault/native step cannot start diagnostics while off");
  Check(RestaurantDiagnostics.Snapshot(lot)=="","off snapshot returns no report");
  Check(CommandSystem.Handler==null&&Bootstrap.Notifications==0,"passive observer neither registers an alternate console nor notifies");
  OFBDebug.Enabled=true;RestaurantDiagnostics.Event(p,"JOIN",p.Diners[0]);
  Check(Bootstrap.Logs.Count==1&&Trace("RESTAURANT_EVENT; step=JOIN; member=29103"),"enabled event records its exact phase and diner");
  Check(Trace("party=1; businessWorld=1; businessLot=10")&&Trace("stage=WaitingHost"),"event contains business scope and authoritative stage");
  Check(Bootstrap.Reports.Count==0&&Bootstrap.Notifications==0,"event writes no separate dump or automatic test report");
  RestaurantDiagnostics.NativeStep(p,p.Diners[0],Sim.ActiveActor,"ASSIGNED ArrivePodium");
  Check(Trace("RESTAURANT_NATIVE;")&&Trace("actorId=7")&&Trace("staffRole=owner_or_customer"),"native transition includes actor identity without native lookups");
  business.Employees.Add(new StaffData{SimId=7,Job=StaffJob.Host,Manager=true});RestaurantDiagnostics.NativeStep(p,p.Diners[0],Sim.ActiveActor,"HOST_STEP");
  Check(Trace("step=HOST_STEP")&&Trace("staffRole=Host"),"native actor resolves only the managed employment row");
  RestaurantDiagnostics.Fault(p,"CreateTray.Dome","ParentSlotUndefined");Check(Trace("RESTAURANT_FAULT; step=CreateTray.Dome; reason=ParentSlotUndefined"),"native refusal carries reason and phase");
  int repeated=Bootstrap.Logs.Count;RestaurantDiagnostics.Fault(p,"CreateTray.Dome","ParentSlotUndefined");Check(Bootstrap.Logs.Count==repeated+1,"every repeated fault remains visible to the unified stream");
  RestaurantDiagnostics.Fault(p,"NullableReason",null);Check(Trace("reason=unspecified"),"null native reason is explicit");
  RestaurantTableDiagnostics.Record(lot,new List<string>{"TABLE_SEAT; rejection=no_attached_chair"});string snapshot=RestaurantDiagnostics.Snapshot(lot);
  Check(snapshot.Contains("RESTAURANT_SNAPSHOT; passive=true; lot=10")&&snapshot.Contains("registered=True"),"snapshot labels itself passive and identifies selected lot");
  Check(snapshot.Contains("CURRENT;")&&snapshot.Contains("atPodium=False")&&snapshot.Contains("STAFF; id=7; job=Host; manager=True"),"snapshot retains reception, task and manager rank");
  Check(snapshot.Contains("CACHED; TABLE_SEAT;")&&snapshot.Contains("no_attached_chair"),"snapshot reads the cached scan rather than performing another scan");
  Check(SimDescription.Lookups==0&&lot.NativeQueries==0,"events and snapshot never resolve Sims or native object/slot collections");
  int logs=Bootstrap.Logs.Count;RestaurantDiagnostics.Snapshot(lot);Check(Bootstrap.Logs.Count==logs&&Bootstrap.Reports.Count==0,"snapshot is returned to the unified caller without a separate write");
  var elsewhere=new RestaurantParty{Id=1,Business=new BusinessData{Kind=BusinessKind.Restaurant,World=1,LotId=20},Generation=Bootstrap.Generation};RestaurantDiagnostics.Event(elsewhere,"JOIN",null);
  Check(Trace("party=1; businessWorld=1; businessLot=20"),"same party number on another lot remains distinguishable");
  var otherSession=new BusinessSession{Lot=new Lot{LotId=20},Business=elsewhere.Business};otherSession.DiningParties.Add(elsewhere);Market.Sessions.Add(otherSession);
  Check(!RestaurantDiagnostics.Snapshot(lot).Contains("businessLot=20"),"lot snapshot excludes parties belonging to another restaurant");
  for(int i=0;i<600;i++)RestaurantDiagnostics.Event(p,"RECENT_"+i,null);Check(Trace("RECENT_0")&&Trace("RECENT_599"),"all enabled events enter the stream without an observer ring overwriting earlier phases");
  p.Receipt.Completed=true;p.ReservationReleased=true;p.CashPaid=20;p.Diners[0].Served=true;p.Diners[0].Eaten=true;p.Diners[0].Plate=null;RestaurantDiagnostics.Event(p,"RELEASE",null);snapshot=RestaurantDiagnostics.Snapshot(lot);
  Check(snapshot.Contains("cashPaid=20")&&snapshot.Contains("receipt=True")&&snapshot.Contains("released=True")&&snapshot.Contains("eaten=True"),"real completion state is reported without inventing a PASS verdict");
  Check(!snapshot.Contains("PAID_AND_CLEAN")&&Bootstrap.Reports.Count==0,"observer never certifies a simulated run or creates a second log");
  var original=new List<string>{"one"};RestaurantTableDiagnostics.Record(lot,original);original[0]="mutated";var captured=RestaurantTableDiagnostics.Capture(lot);captured[0]="mutated again";
  Check(RestaurantTableDiagnostics.Capture(lot)[0]=="one","cached table data remains a defensive copy");
  int beforeFailure=Bootstrap.Logs.Count;Bootstrap.FailTrace=true;RestaurantDiagnostics.Event(p,"trace failure injection",null);Bootstrap.FailTrace=false;RestaurantDiagnostics.Event(p,"AFTER_TRACE_FAILURE",null);Check(Bootstrap.Logs.Count==beforeFailure+1&&Trace("AFTER_TRACE_FAILURE"),"observer contains logging failure and accepts later events without affecting gameplay");
  logs=Bootstrap.Logs.Count;OFBDebug.Enabled=false;RestaurantDiagnostics.Event(p,"OFF_SENTINEL",null);RestaurantDiagnostics.NativeStep(p,p.Diners[0],Sim.ActiveActor,"OFF_NATIVE");RestaurantDiagnostics.Fault(p,"OFF_FAULT","no");
  Check(Bootstrap.Logs.Count==logs&&!Trace("OFF_SENTINEL")&&!Trace("OFF_NATIVE")&&!Trace("OFF_FAULT"),"off immediately silences every passive producer");
  RestaurantDiagnostics.Shutdown();Check(RestaurantTableDiagnostics.Capture(lot)[0].Contains("not_observed_yet"),"shutdown releases table scan references without writing");
  Check(Bootstrap.Logs.Count==logs&&!OFBDebug.Enabled,"shutdown cannot enable tracing or create a late report");
  Reset();OFBDebug.Enabled=true;RestaurantDiagnostics.Event(null,"null",null);RestaurantDiagnostics.Fault(null,"null",null);RestaurantDiagnostics.NativeStep(null,null,null,"null");Check(Bootstrap.Logs.Count==0,"null parties are ignored safely");
  Check(RestaurantDiagnostics.Snapshot(null).Contains("lot=none")&&RestaurantDiagnostics.Snapshot(null).Contains("registered=False"),"unselected-lot snapshot is explicit and safe");
  Console.WriteLine(checks+" passive restaurant diagnostic assertions PASS (production observer; hostile native doubles; no TS3 executed)");
 }
}
namespace Sims3.SimIFace{public delegate int CommandHandler(object[] args);public static class CommandSystem{static WeakReference weak;public static CommandHandler Handler{get{return weak==null?null:weak.Target as CommandHandler;}}public static bool RegisterCommand(string a,string b,CommandHandler h,bool hidden){weak=new WeakReference(h);return true;}public static void UnregisterCommand(string name){weak=null;}}[AttributeUsage(AttributeTargets.Class)]public class PersistableAttribute:Attribute{}public enum Slot{None}public struct ObjectGuid{public ulong Value;public override string ToString(){return Value.ToString();}}}
namespace Sims3.Gameplay.Abstracts{public class GameObject{public ObjectGuid ObjectId;public bool HasBeenDestroyed;public GameObject Parent{get{throw new Exception("Observer must not query native parent");}}}}
namespace Sims3.Gameplay.Interactions{public class InteractionInstance{}public class InteractionQueue{public List<InteractionInstance> InteractionList=new List<InteractionInstance>();}}
namespace Sims3.Gameplay.Actors{public class Sim:GameObject{public static Sim ActiveActor;public Lot LotCurrent;public SimDescription SimDescription=new SimDescription();public InteractionInstance CurrentInteraction;public InteractionQueue InteractionQueue=new InteractionQueue();}}
namespace Sims3.Gameplay.Core{public class Lot{public ulong LotId;public int NativeQueries;public List<Sim> Sims=new List<Sim>();public List<Sim> GetSims(){NativeQueries++;return Sims;}}}
namespace Sims3.Gameplay.CAS{public class SimDescription{public ulong SimDescriptionId=7;public Sim CreatedSim;public static int Lookups;public static SimDescription Find(ulong id){Lookups++;throw new Exception("Observer must not resolve native Sim");}}}
namespace Sims3.UI{}
namespace Elanvr.OpenForBusiness{
 public static class OFBDebug{public static bool Enabled;}
 public static class Bootstrap{public static bool Ready;public static int Generation;public static double Now=100;public static bool FailReport,FailTrace;public static List<string> Logs=new List<string>(),Reports=new List<string>();public static int Notifications;public static void Trace(string s){if(FailTrace)throw new Exception("Trace fixture");Logs.Add(s);}public static void RuntimeReport(string s){if(FailReport)throw new Exception("Writer fixture");Reports.Add(s);}public static void Notify(Sim sim,string s,bool bad){Notifications++;}}
 public enum BusinessKind{Retail,Restaurant}public enum StaffJob{Host,Chef,Waiter}public class StaffData{public ulong SimId;public StaffJob Job;public bool SentHome,Quit,OnBreak,Unassigned,Manager;public bool IsManager{get{return Manager;}}}public class BusinessData{public int World;public ulong LotId;public BusinessKind Kind;public bool Open,StaffOnDuty;public List<StaffData> Employees=new List<StaffData>();public StaffData Employee(ulong id){return Employees.Find(delegate(StaffData s){return s.SimId==id;});}}
 public static class Registry{public static BusinessData Business;public static BusinessData At(Lot lot){return lot==null?null:Business;}public static Lot Lot(BusinessData business){return Market.Sessions[0].Lot;}}
 public class BusinessSession{public BusinessData Business;public Lot Lot;public List<RestaurantParty> DiningParties=new List<RestaurantParty>();}public static class Market{public static List<BusinessSession> Sessions=new List<BusinessSession>();}
 public class Receipt{public bool Completed;}public class RestaurantNativeAction:InteractionInstance{public RestaurantParty Party;}public class RestaurantDiningWait:InteractionInstance{public RestaurantParty Party;}
}
