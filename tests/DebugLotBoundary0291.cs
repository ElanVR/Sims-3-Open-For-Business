using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
namespace Sims3.SimIFace{public static class GameUtils{public static int GetCurrentWorld(){return 1;}}}
namespace Sims3.Gameplay.Core{public class Lot{public ulong LotId;}}
namespace Sims3.Gameplay.CAS{public class SimDescription{public ulong SimDescriptionId;}public class Household{public int FamilyFunds=1000;}}
namespace Sims3.Gameplay.Interactions{
 public class InteractionInstance{public object Target;public bool Autonomous,CancellableByPlayer;public object GetPriority(){return "priority";}}
 public class InteractionQueue{public List<InteractionInstance> InteractionList=new List<InteractionInstance>();}
}
namespace Sims3.Gameplay.Actors{
 public class CarryState{public string Name;}
 public class Sim{
  public static Sim ActiveActor;public bool HasBeenDestroyed;public Sims3.Gameplay.CAS.SimDescription SimDescription;public Lot LotCurrent;public ulong ObjectId;public string FullName="Sim",Position="position",ForwardVector="forward",ExitReason="none";public object Posture;public CarryState CarryStateMachine;public Sims3.Gameplay.Interactions.InteractionInstance CurrentInteraction;public Sims3.Gameplay.Interactions.InteractionQueue InteractionQueue;
  public object GetObjectInRightHand(){return null;}
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{
 public class SnapshotObject{public bool HasBeenDestroyed;public Lot LotCurrent;}
 public class ClothingRack:SnapshotObject{}
 public class FittingBooth:SnapshotObject{}
 public class SalonChair:SnapshotObject{}
}
namespace Sims3.Gameplay{
 public static class Queries{
  public static Dictionary<Type,object> Objects=new Dictionary<Type,object>();public static List<Type> Read=new List<Type>();
  public static T[] GetObjects<T>(){Read.Add(typeof(T));object values;return Objects.TryGetValue(typeof(T),out values)?(T[])values:new T[0];}
  public static void Set<T>(params T[] values){Objects[typeof(T)]=values;}
 }
}
namespace Elanvr.OpenForBusiness{
 public static class Bootstrap{public static bool Ready=true;public static double Now=100;}
 public static class OFBDebug{public static bool Enabled=true;public static List<string> Entries=new List<string>();public static void Write(string source,string message){Entries.Add(source+":"+message);}}
 public class SaveData{public List<BusinessData> Businesses=new List<BusinessData>();public List<StockData> Stock=new List<StockData>();}
 public static class Registry{
  public static SaveData Data=new SaveData();public static Dictionary<BusinessData,Lot> Lots=new Dictionary<BusinessData,Lot>();
  public static Lot Lot(BusinessData business){Lot lot;return Lots.TryGetValue(business,out lot)?lot:null;}public static Sims3.Gameplay.CAS.Household Household(BusinessData business){return null;}
 }
 public class StockData{public bool Pets;public int World,Price;public ulong LotId;public SnapshotDisplay Display;public string Name;public bool Removed,SoldOut,Clothing,Manufactured;}
 public class SnapshotDisplay{public ulong ObjectId;}
 public class VisitData{public ulong SimId,RegisterId,CashierSimId,AdmissionTicket;public string Phase,Activity,CompletedActivities;public int BasketCount,CheckoutFailures;public bool Pending,Completed,AdmissionPending;public double NextAction;public StockData Stock;public Sims3.Gameplay.Interactions.InteractionInstance NativeAction;}
 public class BusinessSession{public bool SituationExited;public BusinessData Business;public List<VisitData> Customers=new List<VisitData>();}
 public static class Market{public static List<BusinessSession> Sessions=new List<BusinessSession>();}
 public static class PurchaseInterestDiagnostics{public static string Summary{get{return "purchase summary";}}}
 public static class TalentBadges{public static string Dump(){return "badge state";}}
 public static class ModRemoval{public static string DiagnosticStatus(){return "removal state";}}
 public static class SnapshotBoundary{
  public static List<string> Calls=new List<string>();public static string FaultSource;public static ulong FaultLot;public static int Mutations,InteractionsStarted;
  public static string Read(string source,Lot lot){Calls.Add(source+":"+lot.LotId);if(source==FaultSource&&lot.LotId==FaultLot)throw new InvalidOperationException("snapshot fault");return "lot="+lot.LotId;}
 }
 public static class CheckoutDiagnostics{public static string Snapshot(Lot lot){return SnapshotBoundary.Read("checkout",lot);}}
 public static class RestaurantDiagnostics{public static string Snapshot(Lot lot){return SnapshotBoundary.Read("restaurant",lot);}}
 public static class ClothingDiagnostics{public static string Snapshot(Lot lot){return SnapshotBoundary.Read("clothing",lot);}}
}
