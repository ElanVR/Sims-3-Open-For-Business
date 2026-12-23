using System;using System.Collections;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.SimIFace;using Sims3.SimIFace.CAS;
namespace Sims3.SimIFace{
 public enum CASAgeGenderFlags{Human,Adult,Elder,Male,Female}public enum ProductVersion{EP8}public enum OutfitCategories{Everyday,Formalwear,Sleepwear,Swimwear,Athletic,Naked,Outerwear,Special}
 public sealed class ResetException:Exception{}
 public struct ResourceKey{
  public ulong InstanceId;public static readonly ResourceKey kInvalidResourceKey=new ResourceKey();
  public ResourceKey(ulong id,uint t,uint g){InstanceId=id;}
  public static bool operator==(ResourceKey a,ResourceKey b){return a.InstanceId==b.InstanceId;}public static bool operator!=(ResourceKey a,ResourceKey b){return !(a==b);}
  public override bool Equals(object o){return o is ResourceKey&&((ResourceKey)o)==this;}public override int GetHashCode(){return InstanceId.GetHashCode();}
 }
 public static class GameUtils{public static bool IsInstalled(ProductVersion p){return true;}}
 public static class Simulator{public static double TicksElapsed(){return 1;}}
}
namespace Sims3.SimIFace.CAS{
 public struct CASPart{public ResourceKey Key;public CASPart(ResourceKey k){Key=k;}}
 public class SimOutfit{
  public ResourceKey Key;public bool IsValid=true;public CASPart[] Parts;public int Uncached;
  public SimOutfit(ResourceKey key){Key=key;Parts=AppearanceNative.Caches[key.InstanceId];}
  public void Uncache(){Uncached++;AppearanceNative.Uncached++;}
 }
 public sealed class SimBuilder:IDisposable{
  public CASAgeGenderFlags Age,Gender,Species;public bool UseCompression;public uint TextureSize;public float MorphFat,MorphFit,MorphThin,MorphSpecial;
  readonly List<CASPart> parts=new List<CASPart>();public void ClearBlends(){}public bool AddPart(CASPart p){parts.Add(p);return true;}
  public void SetPartPreset(ResourceKey key,object o,string p){}public ResourceKey CacheOutfit(string name){AppearanceNative.Builds++;AppearanceNative.Names.Add(name);var key=new ResourceKey(++AppearanceNative.Serial,0,0);AppearanceNative.Caches[key.InstanceId]=parts.ToArray();if(AppearanceNative.BuildHook!=null)AppearanceNative.BuildHook();return key;}
  public void Dispose(){}
 }
 public static class CASUtils{public static uint PartDataNumPresets(ResourceKey k){return 1;}public static string PartDataGetPreset(ResourceKey k,uint i){return "preset";}public static bool ApplyPresetToPart(SimBuilder b,CASPart p,string s){return true;}}
}
namespace Sims3.Gameplay.CAS{
 public class OutfitCategoryMap:Hashtable{}
 public class SimDescription{
  public bool IsFemale;public CASAgeGenderFlags Age=CASAgeGenderFlags.Adult;public OutfitCategoryMap Outfits;
  public SimOutfit GetOutfit(OutfitCategories c,int n){var list=Outfits[c] as ArrayList;return list!=null&&list.Count>n?list[n] as SimOutfit:null;}
  public void UpdateFromOutfit(OutfitCategories c){}
  public void SetBodyShapeInGameObject(object id,bool expire){AppearanceNative.Thumbnails++;if(AppearanceNative.ThumbnailFailure)throw new Exception("native thumbnail failure");}
 }
}
namespace Sims3.Gameplay.Actors{
 public class Sim{
  public bool HasBeenDestroyed;public SimDescription SimDescription;public object ObjectId=new object();
  public bool SwitchToOutfitWithoutSpin(OutfitCategories c,int index){AppearanceNative.Switches++;return AppearanceNative.Switches>1||!AppearanceNative.SwitchFailure;}
  public void SwitchToOutfitWithoutSpin(OutfitCategories c){AppearanceNative.Rollbacks++;}
 }
}
namespace Sims3.Gameplay{}
namespace Elanvr.OpenForBusiness{
 public static class Bootstrap{public static bool Ready=true;public static int Generation;public static void Trace(string s){}public static void Error(string s,Exception ex){AppearanceNative.Errors++;}}
 public static class ModRemoval{public static bool InProgress;}
 public class WorkbenchServoState{public int AppearanceRevision;public ulong SimId=123;}
}
public static class AppearanceNative{
 public static ulong Serial=500;public static int Builds,Uncached,Thumbnails,Switches,Rollbacks,Errors;public static bool SwitchFailure,ThumbnailFailure;public static Action BuildHook;
 public static readonly Dictionary<ulong,CASPart[]> Caches=new Dictionary<ulong,CASPart[]>();public static readonly List<string> Names=new List<string>();
}
class ServoAppearanceTests{
 static int checks;static Sim sim;static WorkbenchServoState state;static OutfitCategoryMap original;
 static void Check(bool value,string label){checks++;if(!value)throw new Exception("FAIL: "+label);}
 static void Seed(int revision){
  AppearanceNative.Caches.Clear();AppearanceNative.Names.Clear();AppearanceNative.Builds=AppearanceNative.Uncached=AppearanceNative.Thumbnails=AppearanceNative.Switches=AppearanceNative.Rollbacks=AppearanceNative.Errors=0;
  AppearanceNative.SwitchFailure=AppearanceNative.ThumbnailFailure=false;AppearanceNative.BuildHook=null;Bootstrap.Generation++;Bootstrap.Ready=true;ModRemoval.InProgress=false;
  AppearanceNative.Caches[1]=new[]{new CASPart(new ResourceKey(WorkbenchServoAppearance.MaleBody,0,0)),new CASPart(new ResourceKey(WorkbenchServoAppearance.MaleHead,0,0))};
  original=new OutfitCategoryMap();original[OutfitCategories.Everyday]=new ArrayList{new SimOutfit(new ResourceKey(1,0,0))};original[OutfitCategories.Special]=new ArrayList{"native retirement fallback"};
  sim=new Sim{SimDescription=new SimDescription{Outfits=original,Age=CASAgeGenderFlags.Elder}};state=new WorkbenchServoState{AppearanceRevision=revision};
 }
 static void Main(){
  Seed(1);Check(WorkbenchServoAppearance.Recover(sim,state),"existing invisible Servo rebuilt");Check(state.AppearanceRevision==WorkbenchServoAppearance.CurrentRevision&&AppearanceNative.Builds==7,"old cached CAS revision rebuilt across all categories");Check(sim.SimDescription.Age==CASAgeGenderFlags.Adult,"native adult skeleton restored");Check(sim.SimDescription.Outfits[OutfitCategories.Special]==original[OutfitCategories.Special],"retirement/user special outfit list retained by identity");Check(AppearanceNative.Thumbnails==1&&AppearanceNative.Switches==1,"body and portrait refreshed once");Check(AppearanceNative.Uncached==0,"committed outfits retained");Check(AppearanceNative.Names.TrueForAll(delegate(string name){return name.StartsWith("ElanvrOFBServo_r"+WorkbenchServoAppearance.CurrentRevision+"_");}),"revision-specific cache keys");
  Check(WorkbenchServoAppearance.Recover(sim,state)&&AppearanceNative.Builds==7&&AppearanceNative.Thumbnails==1,"recovery idempotent");
  Seed(WorkbenchServoAppearance.CurrentRevision-1);Check(WorkbenchServoAppearance.Recover(sim,state)&&AppearanceNative.Builds==7,"immediately previous appearance revision rebuilt");
  Seed(WorkbenchServoAppearance.CurrentRevision);Check(WorkbenchServoAppearance.Recover(sim,state)&&AppearanceNative.Builds==0,"already-current valid outfit retained");
  Seed(1);AppearanceNative.SwitchFailure=true;Check(!WorkbenchServoAppearance.Recover(sim,state),"native switch failure rejected");Check(sim.SimDescription.Outfits==original&&sim.SimDescription.Age==CASAgeGenderFlags.Elder&&state.AppearanceRevision==1,"failed replacement restores exact prior map, age and revision");Check(AppearanceNative.Uncached==7&&AppearanceNative.Rollbacks==1,"all uncommitted caches released with visible rollback");
  Seed(1);AppearanceNative.BuildHook=delegate{Bootstrap.Generation++;};Check(!WorkbenchServoAppearance.Recover(sim,state),"world change during cache rejects migration");Check(sim.SimDescription.Outfits==original&&state.AppearanceRevision==1&&AppearanceNative.Uncached==1,"world boundary retains original and releases new cache");
  Seed(1);AppearanceNative.ThumbnailFailure=true;Check(WorkbenchServoAppearance.Recover(sim,state),"portrait fault cannot erase successfully recovered outfit");Check(state.AppearanceRevision==WorkbenchServoAppearance.CurrentRevision&&sim.SimDescription.Outfits!=original&&AppearanceNative.Uncached==0,"valid resident appearance retained after thumbnail fault");
  Console.WriteLine(checks+" production Servo appearance recovery assertions passed");
 }
}
