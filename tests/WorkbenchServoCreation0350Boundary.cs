// Native factory/placement/outfit boundaries only. No native creation is run.
using System;using System.Collections;using System.Collections.Generic;
namespace Sims3.SimIFace{
 public class ResetException:Exception{}public enum ExitReason{Default}public enum ProductVersion{BaseGame,EP8}public enum HiddenFlags{Nothing,Model}public enum FindGoodLocationBooleans{PreferEmptyTiles=1,Routable=2}
 public struct ResourceKey{public ulong Id;public override bool Equals(object o){return o is ResourceKey&&((ResourceKey)o).Id==Id;}public override int GetHashCode(){return Id.GetHashCode();}}
 public struct Vector3{public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}public static Vector3 Invalid=new Vector3(float.NaN,0,0);public static Vector3 operator+(Vector3 a,Vector3 b){return new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);}public static Vector3 operator-(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);}public float LengthSqr(){return x*x+y*y+z*z;}public float Length(){return(float)Math.Sqrt(LengthSqr());}}
 public enum Slot{None,ContainmentSlot_0}public static class GameUtils{public static int World=1;public static bool Outerwear=true;public static int GetCurrentWorld(){return World;}public static bool IsInstalled(ProductVersion v){return Outerwear;}}
 public static class World{public sealed class FindGoodLocationParams{public Vector3 Point;public float MaximumSearchRadius;public int RequiredRoomID;public FindGoodLocationBooleans BooleanConstraints;public FindGoodLocationParams(Vector3 p){Point=p;}}public static int GetRoomId(Vector3 p){return 1;}public static bool IsSimRoutable(float x,float z){return true;}}
}
namespace Sims3.SimIFace.CAS{[Flags]public enum CASAgeGenderFlags{Human=1,Adult=2,Female=4,Male=8,Elder=16}public enum OutfitCategories{Everyday,Formalwear,Sleepwear,Swimwear,Athletic,Naked,Outerwear,Special}public sealed class SimOutfit{public Sims3.SimIFace.ResourceKey Key;public bool IsValid=true;public void Uncache(){Elanvr.OpenForBusiness.TestCreation.Uncache(Key.Id);}}}
namespace Sims3.Gameplay.ActorSystems{}namespace Sims3.Gameplay.Skills{}
namespace Sims3.Gameplay.Autonomy{public enum CommodityKind{Fun,Social}public sealed class Motives{public float Fun,Social;public void SetValue(CommodityKind k,float n){if(k==CommodityKind.Fun)Fun=n;else Social=n;}}}
namespace Sims3.Gameplay.Interactions{public enum ExitReason{Default}}
namespace Sims3.Gameplay.Abstracts{public class GameObject{public bool HasBeenDestroyed,InWorld=true;public Sims3.Gameplay.Core.Lot LotCurrent;public Sims3.SimIFace.Vector3 Position;public object Parent;}}
namespace Sims3.Gameplay.Core{public sealed class Lot{public bool IsResidentialLot=true;}public static class LotManager{public static Lot GetLotAtPoint(Sims3.SimIFace.Vector3 p){return Elanvr.OpenForBusiness.TestCreation.Lot;}}}
namespace Sims3.Gameplay.Utilities{public static class SimUtils{public sealed class SimCreationSpec{public Sims3.SimIFace.CAS.CASAgeGenderFlags Age,Gender;public string FamilyName,GivenName;public void Normalize(){}public Sims3.Gameplay.CAS.SimDescription Instantiate(int world,uint seed){var d=new Sims3.Gameplay.CAS.SimDescription();d.HomeWorld=world;Elanvr.OpenForBusiness.TestCreation.Generated=d;Elanvr.OpenForBusiness.TestCreation.Call("description");return d;}}}}
namespace Sims3.Gameplay{
 public static class GlobalFunctions{public static bool FindGoodLocation(object a,Sims3.SimIFace.World.FindGoodLocationParams p,out Sims3.SimIFace.Vector3 point,out Sims3.SimIFace.Vector3 forward){Elanvr.OpenForBusiness.TestCreation.Call("placement");point=p.Point;forward=new Sims3.SimIFace.Vector3(0,0,1);return !Elanvr.OpenForBusiness.TestCreation.NoPlacement;}}
 public static class Queries{public static List<T> GetObjects<T>(){var result=new List<T>();foreach(object o in Elanvr.OpenForBusiness.TestCreation.Sims)if(o is T)result.Add((T)o);return result;}}
}
namespace Sims3.Gameplay.CAS{
 public sealed class OutfitCategoryMap:Hashtable{}
 public sealed class Household{public ulong HouseholdId=1;public bool IsSpecialHousehold,Capacity=true;public bool CanAddSpeciesToHousehold(Sims3.SimIFace.CAS.CASAgeGenderFlags f){return Capacity;}public void Add(SimDescription d){d.Household=this;Elanvr.OpenForBusiness.TestCreation.Call("household");}public void RemoveSimKeepHousehold(SimDescription d){d.Household=null;}}
 public sealed class SimDescription{
  public ulong SimDescriptionId;public Household Household;public Sims3.Gameplay.Actors.Sim CreatedSim;public bool AgingEnabled=true,TeenOrAbove=true,Disposed;public int HomeWorld=1;public string LastName="Owner",FirstName;public OutfitCategoryMap Outfits=new OutfitCategoryMap();public readonly Dictionary<string,int> Special=new Dictionary<string,int>();
  public SimDescription(){SimDescriptionId=++Elanvr.OpenForBusiness.TestCreation.NextId;AddOutfit(Elanvr.OpenForBusiness.TestCreation.Outfit(),Sims3.SimIFace.CAS.OutfitCategories.Everyday,0,false);}
  public int GetOutfitCount(Sims3.SimIFace.CAS.OutfitCategories c){ArrayList list=Outfits[c]as ArrayList;return list==null?0:list.Count;}public void ClearSpecialOutfitIndices(){Special.Clear();}
  private void AddOutfit(Sims3.SimIFace.CAS.SimOutfit o,Sims3.SimIFace.CAS.OutfitCategories c,int index,bool hook){ArrayList list=Outfits[c]as ArrayList;if(list==null)Outfits[c]=list=new ArrayList();list.Add(o);if(hook)Elanvr.OpenForBusiness.TestCreation.Call("outfit-added");}
  public void AddOutfit(Sims3.SimIFace.CAS.SimOutfit o,Sims3.SimIFace.CAS.OutfitCategories c,int index){AddOutfit(o,c,index,true);}public void AddSpecialOutfit(Sims3.SimIFace.CAS.SimOutfit o,string key){Special[key]=GetOutfitCount(Sims3.SimIFace.CAS.OutfitCategories.Special);AddOutfit(o,Sims3.SimIFace.CAS.OutfitCategories.Special,0,false);}
  public void UpdateFromOutfit(Sims3.SimIFace.CAS.OutfitCategories c){Elanvr.OpenForBusiness.TestCreation.Call("metadata");}public void ForceSetBodyShape(float a,float b,float c,float d){}
  public Sims3.Gameplay.Actors.Sim Instantiate(Sims3.SimIFace.Vector3 point){CreatedSim=new Sims3.Gameplay.Actors.Sim{SimDescription=this,Position=point,Household=Household,LotCurrent=Elanvr.OpenForBusiness.TestCreation.Lot};Elanvr.OpenForBusiness.TestCreation.Sims.Add(CreatedSim);Elanvr.OpenForBusiness.TestCreation.Call("instantiate");return CreatedSim;}
  public static void SafeUncacheOutfit(Sims3.SimIFace.CAS.SimOutfit outfit){Elanvr.OpenForBusiness.TestCreation.Uncache(outfit.Key.Id);}public void Dispose(){Disposed=true;}
 }
}
namespace Sims3.Gameplay.Actors{public sealed class Sim:Sims3.Gameplay.Abstracts.GameObject{public bool IsSelectable=true,Exit;public Sims3.Gameplay.CAS.SimDescription SimDescription;public Sims3.Gameplay.CAS.Household Household;public Sims3.Gameplay.Autonomy.Motives Motives=new Sims3.Gameplay.Autonomy.Motives();public Sims3.SimIFace.HiddenFlags Hidden;public bool Selected;public bool HasExitReason(Sims3.SimIFace.ExitReason e){return Exit;}public void SetHiddenFlags(Sims3.SimIFace.HiddenFlags f){Hidden=f;}public void OnBecameSelectable(){Selected=true;}public void Destroy(){HasBeenDestroyed=true;}}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{
 public sealed class OFBWorkbench:Sims3.Gameplay.Abstracts.GameObject{public Sims3.Gameplay.Actors.Sim Worker;public CraftServo Output;public object Order;}
 public sealed class CraftServo:Sims3.Gameplay.Abstracts.GameObject{public Sims3.Gameplay.Actors.Sim Activator;public bool InProgress,InInventory;public ulong ServoCreatedId;public void Destroy(){Elanvr.OpenForBusiness.TestCreation.Call("consume");HasBeenDestroyed=true;}}
}
namespace Elanvr.OpenForBusiness{
 public static class TestCreation{public static ulong NextId;public static Sims3.Gameplay.Core.Lot Lot;public static Sims3.Gameplay.CAS.SimDescription Generated;public static Action<string> Hook;public static bool NoPlacement;public static readonly List<object> Sims=new List<object>();public static readonly Dictionary<ulong,int> Uncached=new Dictionary<ulong,int>();public static int Builds,Inherited;public static Sims3.SimIFace.CAS.SimOutfit Outfit(){return new Sims3.SimIFace.CAS.SimOutfit{Key=new Sims3.SimIFace.ResourceKey{Id=++NextId}};}public static void Uncache(ulong key){if(!Uncached.ContainsKey(key))Uncached[key]=0;Uncached[key]++;}public static void Call(string stage){if(Hook!=null)Hook(stage);}}
 public static class Bootstrap{public static int Generation=1;public static bool Ready=true;public static readonly List<string> TraceLines=new List<string>();public static void Trace(string s){TraceLines.Add(s);}public static void Error(string s,Exception e){}}
 public static class Registry{public static bool Stock;public static object StockFor(object p){return Stock?new object():null;}}
 public static class WorkbenchServoAppearance{public const int CurrentRevision=2;public static Sims3.SimIFace.CAS.SimOutfit Build(bool f){TestCreation.Builds++;var outfit=TestCreation.Outfit();TestCreation.Call("build");return outfit;}}
 public sealed class WorkbenchServoState{public ulong SimId,CreatorId,HouseholdId;public int World,AppearanceRevision;public bool Committed,OriginalAgingEnabled,BootPending;public Sims3.Gameplay.CAS.OutfitCategoryMap RetirementOutfits;public Sims3.Gameplay.Objects.ElanvrBusiness.CraftServo Source;}
 public static class WorkbenchServoNeeds{public static readonly List<WorkbenchServoState> States=new List<WorkbenchServoState>();public static bool Bind(object sim){return true;}}
 public static class WorkbenchServoCommand{public enum Command{Boot}public static bool BootQueued=true;public static void Bind(object sim){}public static bool Queue(object sim,Command c){return BootQueued;}}
 public static class BusinessAnimationHandoff{public static bool Idle(object sim,int generation){return true;}}
 public static class ModRemoval{public static bool InProgress;}
 public static class WorkbenchServoInheritance{public static void Apply(Sims3.Gameplay.CAS.SimDescription a,Sims3.Gameplay.CAS.SimDescription b){TestCreation.Inherited++;TestCreation.Call("inherit");}}
}
