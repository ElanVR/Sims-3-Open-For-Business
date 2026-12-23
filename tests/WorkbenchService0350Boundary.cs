// Native boundaries only. WorkbenchService, catalog/rules and Transaction are
// compiled from their actual production files by the companion verifier.
using System;using System.Collections.Generic;
namespace Sims3.Gameplay{}
namespace Sims3.Gameplay.Utilities{public static class RandomUtil{public static int Calls,Roll;public static int GetInt(int a,int b){Calls++;return Roll;}}}
namespace Sims3.SimIFace
{
 public enum ProductVersion{BaseGame}public enum HiddenFlags{Nothing,Model}public enum Slot{None,ContainmentSlot_0}public enum ExitReason{ObjectStateChanged}
 public struct Vector3{}
 public struct ResourceKey{}
 public static class StringTable{public static string GetLocalizedString(ulong id){return "Localized";}}
 public sealed class DesignModeSwap:IDisposable{public bool SetSourceObject(ulong id){return !Boundary.BadPreset;}public void ApplyToObject(){if(Boundary.PresetCallback!=null)Boundary.PresetCallback();}public void Dispose(){}}
 public static class UserToolUtils{public static string GetPresetString(ResourceKey key){return "preset";}}
}
namespace Sims3.SimIFace.BuildBuy
{public sealed class BuildBuyProduct{public uint NumPresets=64;public BuildBuyPreset PresetAtIndex(uint n){return new BuildBuyPreset();}}public sealed class BuildBuyPreset{public Sims3.SimIFace.ResourceKey KeyForThumbnail;}}
namespace Sims3.Metadata
{public sealed class Complate{public static string ProcessPreset(string xml,Dictionary<string,Complate> dict){dict["root"]=new Complate();return "root";}public static bool SetupDesignSwap(Sims3.SimIFace.DesignModeSwap s,SortedList<string,Complate> p,string xml,bool b,object n){return true;}}}
namespace Sims3.Gameplay.Interactions{public enum InteractionPriorityLevel{UserDirected}public struct InteractionPriority{public InteractionPriority(InteractionPriorityLevel level){}}public class InteractionInstance{public object Target;public int Recipe;}public sealed class InteractionQueue{public List<InteractionInstance> List=new List<InteractionInstance>();public bool Add(InteractionInstance i){List.Add(i);return true;}}}
namespace Sims3.Gameplay.Abstracts
{
 public class GameObject
 {
  private static ulong Next=1;public ulong ObjectId=Next++;public bool HasBeenDestroyed,InWorld=true,IsOnHandTool,InUse;public GameObject Parent;public Sims3.Gameplay.Core.Lot LotCurrent;public Sims3.SimIFace.Vector3 Position,ForwardVector;public Sims3.SimIFace.HiddenFlags Hidden;public Sims3.SimIFace.BuildBuy.BuildBuyProduct Product=new Sims3.SimIFace.BuildBuy.BuildBuyProduct();
  public bool ParentToSlot(GameObject parent,Sims3.SimIFace.Slot slot){if(Boundary.FailParent)return false;Parent=parent;return true;}public void UnParent(){Parent=null;}public void AddToWorld(){InWorld=true;}public void RemoveFromWorld(){InWorld=false;}public void Destroy(){HasBeenDestroyed=true;Parent=null;InWorld=false;}public void SetHiddenFlags(Sims3.SimIFace.HiddenFlags flags){Hidden=flags;}
 }
}
namespace Sims3.Gameplay.Core
{
 public sealed class Lot{public List<Sims3.Gameplay.Abstracts.GameObject> Objects=new List<Sims3.Gameplay.Abstracts.GameObject>();public List<T> GetObjects<T>()where T:class{var r=new List<T>();foreach(var o in Objects)if(o is T)r.Add(o as T);return r;}}
 public sealed class Inventory{public bool Reject;public List<Sims3.Gameplay.Abstracts.GameObject> Objects=new List<Sims3.Gameplay.Abstracts.GameObject>();public bool TryToMove(Sims3.Gameplay.Abstracts.GameObject o){if(Reject)return false;o.UnParent();o.RemoveFromWorld();Objects.Add(o);return true;}}
 public sealed class SharedInventory{public Inventory Inventory=new Inventory();}
 public static class GlobalFunctions{public static Sims3.Gameplay.Abstracts.GameObject CreateObjectOutOfWorld(string name,Sims3.SimIFace.ProductVersion version){Boundary.Created++;if(Boundary.FailFactory)return null;Boundary.Last=new Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchArtifact();if(Boundary.FactoryCallback!=null)Boundary.FactoryCallback();return Boundary.Last;}}
}
namespace Sims3.Gameplay.CAS
{
 public sealed class SimDescription{public ulong SimDescriptionId;public bool IsHuman=true,TeenOrAbove=true;public Sims3.Gameplay.Actors.Sim CreatedSim;public static Dictionary<ulong,SimDescription> All=new Dictionary<ulong,SimDescription>();public static SimDescription Find(ulong id){SimDescription r;return All.TryGetValue(id,out r)?r:null;}}
 public sealed class Household{public ulong HouseholdId;public int FamilyFunds=10000;public bool ThrowPayment;public Sims3.Gameplay.Core.SharedInventory SharedFamilyInventory=new Sims3.Gameplay.Core.SharedInventory();public static Dictionary<ulong,Household> All=new Dictionary<ulong,Household>();public static Household Find(ulong id){Household r;return All.TryGetValue(id,out r)?r:null;}public void ModifyFamilyFunds(int amount){if(ThrowPayment&&amount<0)throw new InvalidOperationException("injected payment failure");FamilyFunds+=amount;}}
}
namespace Sims3.Gameplay.Actors
{
 public sealed class Mood{public int MoodValue;}
 public sealed class Sim:Sims3.Gameplay.Abstracts.GameObject{public Sims3.Gameplay.CAS.SimDescription SimDescription;public Sims3.Gameplay.CAS.Household Household;public Sims3.Gameplay.Core.Inventory Inventory=new Sims3.Gameplay.Core.Inventory();public Sims3.Gameplay.Interactions.InteractionQueue InteractionQueue=new Sims3.Gameplay.Interactions.InteractionQueue();public object CurrentInteraction;public Mood MoodManager=new Mood();public bool Exited;public void AddExitReason(Sims3.SimIFace.ExitReason e){Exited=true;}}
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 public sealed class OFBWorkbench:Sims3.Gameplay.Abstracts.GameObject{public Elanvr.OpenForBusiness.WorkbenchKind Kind;public Elanvr.OpenForBusiness.WorkbenchOrder Order;public WorkbenchArtifact Output;public Sims3.Gameplay.Actors.Sim Worker;public ulong AssignedEmployeeId;public int AssignedRecipeId,AssignedPreset;public string AssignedName,AssignedDescription;}
 public sealed class WorkbenchArtifact:Sims3.Gameplay.Abstracts.GameObject{public bool InProgress,Defective;public ulong CraftedBy;public string CraftedName,CraftedDescription;public int ColorPreset;}
}
namespace Elanvr.OpenForBusiness
{
 public enum BadgeKind{Sales,Cashier,Restock,Cosmetology,Flowers,Toys,Robotics}
 public sealed class Talent{public int Level=3;public int Badge(BadgeKind kind){return Level;}}
 public sealed class StaffData{public ulong SimId;public bool Quit;}
 public sealed class BusinessData{public ulong OwnerSimId;public Sims3.Gameplay.CAS.Household Household;public Sims3.Gameplay.Core.Lot Lot;public List<StaffData> Employees=new List<StaffData>();public int StockExpenses,Entries;public StaffData Employee(ulong id){foreach(var e in Employees)if(e.SimId==id)return e;return null;}public void Record(double when,LedgerText t,int amount){Entries++;}}
 public sealed class LedgerText{public LedgerText(string text){}}
 public static class Registry{public static BusinessData Business;public static Talent Talent=new Talent();public static BusinessData At(Sims3.Gameplay.Core.Lot lot){return Business!=null&&Business.Lot==lot?Business:null;}public static bool Owns(Sims3.Gameplay.Actors.Sim actor,BusinessData b){return b!=null&&actor.Household==b.Household;}public static Sims3.Gameplay.CAS.Household Household(BusinessData b){return b.Household;}public static Sims3.Gameplay.Core.Lot Lot(BusinessData b){return b.Lot;}public static Talent Talents(ulong id){return Talent;}}
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;public static double Now;public static void Trace(string text){}}
 public static class ModRemoval{public static bool InProgress;}
 public sealed class WorkbenchOrder{public int RecipeId,Preset;public string Name,Description;public double Progress,PendingTicks;public bool Paid,Finished,Defective,OutcomeRolled;public ulong PayerHouseholdId,CrafterId,OutputOwnerId;public Receipt Receipt=new Receipt();}
 public sealed class WorkbenchInteraction{public enum Command{Many}public static void Bind(Sims3.Gameplay.Objects.ElanvrBusiness.OFBWorkbench s){}public sealed class Definition{private int Recipe;public Definition(Command c,int recipe){Recipe=recipe;}public bool Available(Sims3.Gameplay.Actors.Sim a,Sims3.Gameplay.Objects.ElanvrBusiness.OFBWorkbench s){return true;}public Sims3.Gameplay.Interactions.InteractionInstance CreateInstance(object target,object a,Sims3.Gameplay.Interactions.InteractionPriority p,bool x,bool y){return new Sims3.Gameplay.Interactions.InteractionInstance{Target=target,Recipe=Recipe};}}}
 public static class WorkbenchProducts{public static void ReleasePose(object obj){}public static void Bind(object obj){}public static bool BenchPose(object obj){return true;}public static Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchArtifact DefectiveResult(Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchArtifact obj,Sims3.Gameplay.Objects.ElanvrBusiness.OFBWorkbench station,WorkbenchOrder order,int generation){if(Boundary.ReplacementCallback!=null)Boundary.ReplacementCallback();if(Boundary.FailReplacement)return null;return obj;}}
 public static class WorkbenchRobots{public static void Suspend(object obj){}}
}
public static class Boundary
{public static bool BadPreset,FailParent,FailFactory,FailReplacement;public static int Created;public static Action FactoryCallback,PresetCallback,ReplacementCallback;public static Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchArtifact Last;public static void Reset(){BadPreset=FailParent=FailFactory=FailReplacement=false;Created=0;Last=null;FactoryCallback=PresetCallback=ReplacementCallback=null;}}
