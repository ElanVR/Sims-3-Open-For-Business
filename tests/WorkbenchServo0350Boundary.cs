// Native boundaries only. Tests compile the unedited Servo rules/controller.
using System;using System.Collections.Generic;
namespace Sims3.SimIFace{public sealed class PersistableAttribute:Attribute{public PersistableAttribute(){}public PersistableAttribute(bool value){}}public enum HiddenFlags{Nothing}public struct Vector3{}public static class GameUtils{public static int World=1;public static int GetCurrentWorld(){return World;}}}
namespace Sims3.SimIFace.CAS{public sealed class SimOutfit{}}
namespace Sims3.Gameplay{}
namespace Sims3.Gameplay.ActorSystems{public enum BuffNames{Soaked}public sealed class BuffManager{public bool Wet;public bool HasElement(BuffNames name){return Wet;}}}
namespace Sims3.Gameplay.Pools{public sealed class SwimmingInPool{}}
namespace Sims3.Gameplay.Utilities{public static class SimClock{public static bool Night;public static bool IsNightTime(){return Night;}}}
namespace Sims3.Gameplay.CAS{
 public sealed class OutfitCategoryMap{}
 public sealed class Household{public ulong HouseholdId=1;}
 public sealed class SimDescription{
  public static readonly Dictionary<ulong,SimDescription> All=new Dictionary<ulong,SimDescription>();public ulong SimDescriptionId;public Sims3.Gameplay.Actors.Sim CreatedSim;public bool IsVampire,AgingEnabled=true,MatchesServo=true,Disposed;public Household Household=new Household();public OutfitCategoryMap Outfits=new OutfitCategoryMap();
  public static SimDescription Find(ulong id){SimDescription value;return All.TryGetValue(id,out value)?value:null;}public void ClearOutfits(bool safe){}public void Dispose(){Disposed=true;All.Remove(SimDescriptionId);}
 }
}
namespace Sims3.Gameplay.Autonomy{
 public enum CommodityKind{Hunger,Bladder,Hygiene,Energy,Fun,Social,Decoration,Dirtiness}
 public sealed class Motive{public float Value;public bool HasDecay=true;public void FreezeDecay(bool ideal){if(ideal)Value=100;HasDecay=false;}public void SetDecay(bool value){HasDecay=value;}public void UpdateUIValue(){}}
 public sealed class Motives{
  public readonly Dictionary<CommodityKind,Motive> Values=new Dictionary<CommodityKind,Motive>();public Motives(){foreach(CommodityKind kind in Enum.GetValues(typeof(CommodityKind)))Values.Add(kind,new Motive());}
  public Motive GetMotive(CommodityKind kind){Motive value;return Values.TryGetValue(kind,out value)?value:null;}public float GetValue(CommodityKind kind){Motive value=GetMotive(kind);return value==null?0:value.Value;}
  public void ChangeValue(CommodityKind kind,float delta){Motive value=GetMotive(kind);if(value!=null&&value.HasDecay)value.Value+=delta;}
 }
}
namespace Sims3.Gameplay.Actors{
 public sealed class Sim{
  public bool HasBeenDestroyed,InWorld=true,IsOutside;public object Posture;public Sims3.Gameplay.CAS.SimDescription SimDescription;public Sims3.Gameplay.Autonomy.Motives Motives=new Sims3.Gameplay.Autonomy.Motives();public Sims3.Gameplay.ActorSystems.BuffManager BuffManager=new Sims3.Gameplay.ActorSystems.BuffManager();public void Destroy(){HasBeenDestroyed=true;}public void SetHiddenFlags(Sims3.SimIFace.HiddenFlags flags){}
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public sealed class CraftServo{}}
namespace Elanvr.OpenForBusiness{
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;public static double Now;public static void Trace(string text){}}
 public static class ModRemoval{public static bool InProgress;}
 public sealed class SaveData{public List<WorkbenchServoState> Servos=new List<WorkbenchServoState>();}
 public static class Registry{public static SaveData Data=new SaveData();}
 public static class WorkbenchServoAppearance{public static bool Matches(Sims3.Gameplay.CAS.SimDescription description){return description.MatchesServo;}}
 public static class WorkbenchServoCreation{public static int Consumed;public static void Consume(WorkbenchServoState state){Consumed++;}public static void DiscardPending(Sims3.Gameplay.CAS.SimDescription description,WorkbenchServoState state){if(description.CreatedSim!=null)description.CreatedSim.Destroy();description.Dispose();}}
 public static class WorkbenchServoCommand{
  public enum Command{Wait,PowerDown,Recharge}public static readonly List<Command> Queued=new List<Command>();public static bool Queue(Sims3.Gameplay.Actors.Sim sim,Command command){Queued.Add(command);return true;}public static void Bind(Sims3.Gameplay.Actors.Sim sim){}public static void CheckBoot(Sims3.Gameplay.Actors.Sim sim,WorkbenchServoState state){}
 }
 public static class WorkbenchServoChores{public static int Checks;public static void Tick(Sims3.Gameplay.Actors.Sim sim,WorkbenchServoState state){Checks++;}}
 public static class WorkbenchServoFault{public static int Checks;public static bool QueueResult;public static bool TryQueue(Sims3.Gameplay.Actors.Sim sim,WorkbenchServoState state,long minute){Checks++;return QueueResult;}}
}
