using System;using System.Collections;using System.Collections.Generic;
namespace Sims3.SimIFace{public sealed class ResetException:Exception{}public static class GameUtils{public static int World=1;public static int GetCurrentWorld(){return World;}}public struct ResourceKey{public ulong Id;public override int GetHashCode(){return Id.GetHashCode();}public override bool Equals(object o){return o is ResourceKey&&((ResourceKey)o).Id==Id;}}}
namespace Sims3.SimIFace.CAS{public enum OutfitCategories{Everyday,Formalwear,Special}public sealed class SimOutfit{public bool IsValid=true;public Sims3.SimIFace.ResourceKey Key;public float MorphWeightA,MorphWeightB,MorphWeightC,MorphWeightD;}}
namespace Sims3.Gameplay.CAS{
 public sealed class OutfitCategoryMap:Hashtable{}
 public sealed class SimDescription{
  public static readonly Dictionary<ulong,SimDescription> All=new Dictionary<ulong,SimDescription>();public static readonly List<ulong> Uncached=new List<ulong>();public static bool CacheThrows;
  public ulong SimDescriptionId=1;public OutfitCategoryMap Outfits;public bool AgingEnabled;public Sims3.Gameplay.Actors.Sim CreatedSim;public bool FailUpdate;public float ShapeA;public readonly Dictionary<uint,int> Special=new Dictionary<uint,int>{{1,0},{2,1}};public readonly object Skills=new object(),Household=new object(),Relations=new object();public ulong DefaultKey;
  public static SimDescription Find(ulong id){SimDescription r;return All.TryGetValue(id,out r)?r:null;}
  public Sims3.SimIFace.CAS.SimOutfit GetOutfit(Sims3.SimIFace.CAS.OutfitCategories category,int i){ArrayList list=Outfits==null?null:Outfits[category]as ArrayList;return list==null||i>=list.Count?null:list[i]as Sims3.SimIFace.CAS.SimOutfit;}
  public void ClearSpecialOutfitIndices(){Special.Clear();}public void UpdateFromOutfit(Sims3.SimIFace.CAS.OutfitCategories category){if(FailUpdate){FailUpdate=false;throw new Exception("native update fault");}var outfit=GetOutfit(category,0);DefaultKey=outfit.Key.Id;}public void ForceSetBodyShape(float a,float b,float c,float d){ShapeA=a;}
  public static void SafeUncacheOutfit(Sims3.SimIFace.CAS.SimOutfit outfit){if(CacheThrows)throw new Exception("native cache fault");Uncached.Add(outfit.Key.Id);}
 }
}
namespace Sims3.Gameplay.Actors{
 public sealed class Sim{public bool HasBeenDestroyed,FailSwitch,ResetSwitch;public Sims3.Gameplay.CAS.SimDescription Description;public ulong CurrentKey;public void SwitchToOutfitWithoutSpin(Sims3.SimIFace.CAS.OutfitCategories category){if(FailSwitch){FailSwitch=false;if(ResetSwitch)throw new Sims3.SimIFace.ResetException();throw new Exception("native outfit swap fault");}CurrentKey=Description.GetOutfit(category,0).Key.Id;}}
}
namespace Elanvr.OpenForBusiness{
 public sealed class WorkbenchServoState{public bool Committed,OriginalAgingEnabled=true;public int World=1;public ulong SimId=1;public Sims3.Gameplay.CAS.OutfitCategoryMap RetirementOutfits;}
 public static class WorkbenchServoNeeds{public static List<WorkbenchServoState> States=new List<WorkbenchServoState>();public static int Released,Rebound;public static void Release(object sim){Released++;}public static bool Bind(object sim){Rebound++;return true;}}
 public static class WorkbenchServoCommand{public static int Bound;public static void Bind(object sim){if(sim==null)throw new Exception("null binding");Bound++;}}
 public static class WorkbenchUseCatalog{public const ulong RemoveServoFailure=42;public static string Text(ulong key){return "localized removal failure";}}
 public static class Bootstrap{public static readonly List<string> Errors=new List<string>();public static void Trace(string text){}public static void Error(string label,Exception ex){Errors.Add(label);}}
}
