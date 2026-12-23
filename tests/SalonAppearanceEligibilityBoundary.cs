// Explicit native-only boundary for appearance eligibility tests.
using System;
using System.Collections;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;

public sealed class Data
{
 public List<CASPart> Parts=new List<CASPart>();public Dictionary<ResourceKey,string> Presets=new Dictionary<ResourceKey,string>();public float A=.1f,B=.2f,C=.3f,D;
 public Data Clone(){Data d=new Data();d.Parts.AddRange(Parts);foreach(KeyValuePair<ResourceKey,string> p in Presets)d.Presets.Add(p.Key,p.Value);d.A=A;d.B=B;d.C=C;d.D=D;return d;}
}
public static class Store
{
 public static Dictionary<ResourceKey,Data> Items=new Dictionary<ResourceKey,Data>();public static ulong Next=100;public static bool Corrupt;public static int Builders,CacheCalls,ColorReads,ColorCopies,WardrobeReads,MetadataWrites,Switches,CurrentOutfitReads,Editors,OutfitWrites;public static bool ForbidSnapshots;public static void ResetCounters(){Builders=CacheCalls=ColorReads=ColorCopies=WardrobeReads=MetadataWrites=Switches=CurrentOutfitReads=Editors=OutfitWrites=0;}public static void SnapshotRead(){if(ForbidSnapshots)throw new Exception("Unchanged success accessed editing snapshot");}
 public static SimOutfit Create(Data data){ResourceKey key=new ResourceKey(++Next);Data d=data.Clone();if(Corrupt)d.D=2;Items.Add(key,d);return new SimOutfit(key);}
}
namespace Elanvr.OpenForBusiness
{
 public static class Bootstrap{public static bool Ready=true;public static int Generation,Errors;public static List<string> Traces=new List<string>();public static void Trace(string text){Traces.Add(text);}public static void Error(string stage,Exception ex){Errors++;}}
 public static partial class ClothingCollection
 {static int serial;public static string CacheName(string stage,SimDescription d){return stage+(++serial);}public static bool Enabled{get{return Registry.Data.ClothingSystemChoice==1;}}
 public static HouseholdClothing For(SimDescription d){if(Registry.Data.ClothingCollections==null)Registry.Data.ClothingCollections=new List<HouseholdClothing>();foreach(HouseholdClothing c in Registry.Data.ClothingCollections)if(c.HouseholdId==d.Household.HouseholdId)return c;HouseholdClothing n=new HouseholdClothing{HouseholdId=d.Household.HouseholdId};Registry.Data.ClothingCollections.Add(n);return n;}}
 public enum ClothingCategory{Everyday,Formal,Sleep,Swim,Athletic,Outerwear,Underwear}
 public sealed class ClothingDefault{public ulong SimId;public int Category;public ResourceKey Outfit;}
 public sealed class HouseholdClothing{public ulong HouseholdId;public List<ClothingDefault> Defaults=new List<ClothingDefault>();}
 public sealed class StaffData{public ulong SimId,UniformOutfitInstance,BusinessUniformId;public uint UniformOutfitType,UniformOutfitGroup;public bool UniformApplied,HasUniform;public int UniformCategory,UniformIndex,Job,HourlyWage;}
 public sealed class BusinessData{public List<StaffData> Employees=new List<StaffData>();}
 public sealed class SalonLedger{public int ClothingSystemChoice=1;public List<HouseholdClothing> ClothingCollections=new List<HouseholdClothing>();public List<BusinessData> Businesses=new List<BusinessData>();}
 public static class Registry{public static SalonLedger Data=new SalonLedger();}
}
namespace Sims3.SimIFace
{
 public struct ResourceKey:IEquatable<ResourceKey>{public ulong Id;public ulong InstanceId{get{return Id;}}public uint TypeId,GroupId;public ResourceKey(ulong id){Id=id;TypeId=0x025ED6F4;GroupId=0;}public ResourceKey(ulong id,uint type,uint group){Id=id;TypeId=type;GroupId=group;}public bool Equals(ResourceKey o){return Id==o.Id&&TypeId==o.TypeId&&GroupId==o.GroupId;}public override bool Equals(object o){return o is ResourceKey&&Equals((ResourceKey)o);}public override int GetHashCode(){return (int)Id^(int)TypeId^(int)GroupId;}public static bool operator==(ResourceKey a,ResourceKey b){return a.Equals(b);}public static bool operator!=(ResourceKey a,ResourceKey b){return !a.Equals(b);}}
 public class ResetException:Exception{}
 public static class Simulator{public static void Sleep(uint n){}}
 public static class Gameflow{public enum GameSpeed{Pause,Normal}}
}
namespace Sims3.SimIFace.CAS
{
 public enum BodyTypes:uint{Hair=1,Glasses=12,Face=3,FullBody=4,Beard=16,Lipstick=17,EyeShadow=18,EyeLiner=19,Blush=20,CostumeMakeup=21,Eyebrows=22,Mascara=26,BodyHairUpperChest=39,BodyHairStomach,BodyHairLowerBack,BodyHairUpperBack,BodyHairFullBack,BodyHairForearms,BodyHairCalves,BodyHairFeet}
 public enum OutfitCategories{Everyday=1,Formalwear=2,Career=4,Sleepwear=8,Swimwear=16,Athletic=32,Outerwear=64,Special=128}
 public enum CASAgeGenderFlags{Adult=1}
 public sealed class GeneticColor{public int Value;public GeneticColor(int v){Value=v;}public GeneticColor(GeneticColor g){Store.ColorCopies++;Store.SnapshotRead();Value=g.Value;}}
 public struct CASPart{public ResourceKey Key;public BodyTypes BodyType;public CASPart(ResourceKey key,BodyTypes b){Key=key;BodyType=b;}public CASPart(ResourceKey key){Key=key;BodyType=BodyTypes.Hair;}}
 public sealed class SimOutfit
 {
  public struct BlendInfo{public ResourceKey key;public float amount;}public BlendInfo[] Blends{get{return new BlendInfo[]{new BlendInfo{key=new ResourceKey(777),amount=.45f}};}}public float HairBaseColor{get{return 1;}}public float HairHaloLowColor{get{return 2;}}public float HairHaloHighColor{get{return 3;}}public readonly ResourceKey Key;public SimOutfit(ResourceKey key){Key=key;}public bool IsValid{get{return Store.Items.ContainsKey(Key);}}public CASPart[] Parts{get{return Store.Items[Key].Parts.ToArray();}}public string GetPartPreset(ResourceKey key){string s;return Store.Items[Key].Presets.TryGetValue(key,out s)?s:null;}
  public float MorphWeightA{get{return Store.Items[Key].A;}}public float MorphWeightB{get{return Store.Items[Key].B;}}public float MorphWeightC{get{return Store.Items[Key].C;}}public float MorphWeightD{get{return Store.Items[Key].D;}}public ResourceKey FurMap{get{return new ResourceKey(0);}}public ResourceKey SkinToneKey{get{return new ResourceKey(999);}}public float SkinToneIndex{get{return .5f;}}public void Uncache(){Store.Items.Remove(Key);}
 }
 public sealed class SimBuilder:IDisposable
 {
  public SimBuilder(){Store.Builders++;}public Data Data=new Data();public float HairBaseColor,HairHaloLowColor,HairHaloHighColor;public bool UseCompression;public float MorphSpecial{get{return Data.D;}set{Data.D=value;}}public ResourceKey FurMap;public CASPart[] Parts{get{return Data.Parts.ToArray();}}
  public void RemoveParts(params BodyTypes[] bodies){Data.Parts.RemoveAll(delegate(CASPart p){return Array.IndexOf(bodies,p.BodyType)>=0;});}public bool AddPart(CASPart part){Data.Parts.Add(part);return true;}public void SetPartPreset(ResourceKey key,object ignored,string preset){Data.Presets[key]=preset;}
  public ResourceKey CacheOutfit(string name){Store.CacheCalls++;return Store.Create(Data).Key;}public void Dispose(){}
 }
 public static class CASUtils{public static uint PartDataNumPresets(ResourceKey k){return 1;}public static string PartDataGetDefaultPreset(ResourceKey k){return "random";}public static string PartDataGetPreset(ResourceKey k,uint i){return "random";}public static bool ApplyPresetToPart(SimBuilder b,CASPart p,string s){b.SetPartPreset(p.Key,null,s);return true;}}
}
namespace Sims3.Gameplay.Core
{
 public sealed class Household
 {
  public ulong HouseholdId;public static Household TouristHousehold;public static int Temporary;public static void CreateTouristHousehold(){TouristHousehold=new Household();}public void AddTemporary(SimDescription d){d.Household=this;Temporary++;}public void RemoveTemporary(SimDescription d){d.Household=null;Temporary--;}
 }
}
namespace Sims3.Gameplay.CAS
{
 public sealed class SimDescription
 {
  public ulong SimDescriptionId;public Sims3.Gameplay.Core.Household Household;public bool IsHuman=true,ChildOrAbove=true,IsDead,IsEP11Bot,IsUsingMaternityOutfits,AgingEnabled=true,PropagateHairStyle=true;
  public CASAgeGenderFlags AgeGenderSpecies=CASAgeGenderFlags.Adult;public string FirstName,LastName;public string FirstNameUnlocalized{get{return "Jane";}}public string LastNameUnlocalized{get{return "Doe";}}private int career;private float aging;public int CareerOutfitIndex{get{return career;}set{Store.MetadataWrites++;career=value;}}public float AgingYearsSinceLastAgeTransition{get{return aging;}set{Store.MetadataWrites++;aging=value;}}
  public bool BeardUsesHairColor,EyebrowsUseHairColor,BodyHairUsesHairColor;GeneticColor[] hair=new GeneticColor[]{new GeneticColor(0),new GeneticColor(0),new GeneticColor(0),new GeneticColor(0)},face=new GeneticColor[]{new GeneticColor(0),new GeneticColor(0),new GeneticColor(0),new GeneticColor(0)};GeneticColor brow=new GeneticColor(0),body=new GeneticColor(0);
  static GeneticColor[] Copy(GeneticColor[] c){GeneticColor[] n=new GeneticColor[c.Length];for(int i=0;i<c.Length;i++)n[i]=new GeneticColor(c[i]);return n;}
  public GeneticColor[] HairColors{get{Store.ColorReads++;Store.SnapshotRead();return Copy(hair);}set{hair=Copy(value);}}public GeneticColor[] FacialHairColors{get{return Copy(BeardUsesHairColor?hair:face);}set{face=Copy(value);BeardUsesHairColor=false;}}
  public GeneticColor EyebrowColor{get{return new GeneticColor(EyebrowsUseHairColor?hair[2]:brow);}set{brow=new GeneticColor(value);EyebrowsUseHairColor=false;}}public GeneticColor BodyHairColor{get{return new GeneticColor(BodyHairUsesHairColor?hair[2]:body);}set{body=new GeneticColor(value);BodyHairUsesHairColor=false;}}
  Hashtable outfits=new Hashtable();public SimDescription(){}public SimDescription(SimOutfit o){}
  public Hashtable GetCurrentOutfits(){Store.WardrobeReads++;Store.SnapshotRead();return outfits;}public void AddOutfit(SimOutfit o,OutfitCategories c,int i){Store.OutfitWrites++;if(!outfits.ContainsKey(c))outfits[c]=new ArrayList();((ArrayList)outfits[c]).Insert(i,o);}public SimOutfit GetOutfit(OutfitCategories c,int i){ArrayList a=outfits[c]as ArrayList;return a==null||i>=a.Count?null:a[i]as SimOutfit;}
  public ArrayList GetOutfits(OutfitCategories c){return GetOutfits(c,false);}public ArrayList GetOutfits(OutfitCategories c,bool maternity){return maternity?new ArrayList():(outfits[c]as ArrayList??new ArrayList());}public void RemoveOutfit(OutfitCategories c,int i,bool release){Store.OutfitWrites++;ArrayList a=(ArrayList)outfits[c];SimOutfit o=a[i]as SimOutfit;a.RemoveAt(i);if(release)o.Uncache();}public void ClearOutfits(bool safe){foreach(DictionaryEntry e in outfits)foreach(SimOutfit o in (ArrayList)e.Value)o.Uncache();outfits.Clear();}public void Dispose(bool b){}
 }
 public sealed class CASLogic
 {
  public static readonly CASLogic Singleton=new CASLogic();public static Action<SimDescription> Action;public bool IsEditingMannequin;public static CASLogic GetSingleton(){return Singleton;}public void LoadSim(SimDescription p,OutfitCategories c,int i){if(Action!=null)Action(p);Sims3.Gameplay.GameStates.NextInWorldStateId=Sims3.Gameplay.InWorldState.SubState.LiveMode;}
 }
 public sealed class CASChangeReporter{public static readonly CASChangeReporter Instance=new CASChangeReporter();public bool CasCancelled;public void ClearChanges(){CasCancelled=false;}}
 public static class OutfitUtils
 {
  public static void SetOutfit(SimBuilder b,SimOutfit o,SimDescription d,ulong mask,bool yield)
  {Data source=Store.Items[o.Key];if(mask==ulong.MaxValue){b.Data=source.Clone();foreach(CASPart part in b.Parts)if(!b.Data.Presets.ContainsKey(part.Key))b.Data.Presets[part.Key]=string.Empty;return;}foreach(CASPart part in source.Parts)if((mask&(1UL<<(int)part.BodyType))!=0){b.RemoveParts(part.BodyType);b.AddPart(part);b.SetPartPreset(part.Key,null,o.GetPartPreset(part.Key));}}
  public static CASPart[] GetCachedParts(CASAgeGenderFlags a,BodyTypes body,uint c,uint t){return new CASPart[]{new CASPart(new ResourceKey(200+(uint)body),body)};}public static bool PartMatchesSim(SimBuilder b,uint c,CASPart p){return true;}public static void AdjustPresetForHairColor(SimBuilder b,CASPart p,SimDescription d){}
 }
}
namespace Sims3.Gameplay.Interactions{[Flags]public enum ExitReason{Default=1}}
namespace Sims3.Gameplay.Actors
{
 public class Sim
 {public bool HasBeenDestroyed,IsSleeping;public SimDescription SimDescription;public object Occupation;public int SwitchFails;public OutfitCategories CurrentOutfitCategory;public int CurrentOutfitIndex;public ResourceKey ObjectId;public Sims3.Gameplay.Core.Household Household{get{return SimDescription.Household;}}public bool OverrideCurrent;public SimOutfit CurrentOverride;public SimOutfit CurrentOutfit{get{Store.CurrentOutfitReads++;Store.SnapshotRead();return OverrideCurrent?CurrentOverride:SimDescription.GetOutfit(CurrentOutfitCategory,CurrentOutfitIndex);}}public readonly Occult OccultManager=new Occult();public readonly Buffs BuffManager=new Buffs();public bool HasExitReason(Sims3.Gameplay.Interactions.ExitReason r){return false;}public void SwitchToOutfitWithoutSpin(OutfitCategories c,SimOutfit o,int i){Store.Switches++;if(SwitchFails-->0)throw new Exception("switch failed");CurrentOutfitCategory=c;CurrentOutfitIndex=i;}}
 public sealed class Occult{public bool Disallowed;public bool DisallowClothesChange(){return Disallowed;}}public sealed class Buffs{public bool Transformed;public bool HasTransformBuff(){return Transformed;}}
}
namespace Sims3.Gameplay
{
 public static class GameStates{public static bool IsGameShuttingDown;public static int Semaphore;public static InWorldState.SubState NextInWorldStateId;public static bool WaitForInteractionStateChangeSemaphore(Sim s,Sims3.Gameplay.Interactions.ExitReason r){Semaphore++;return true;}public static void ReleaseInteractionStateChangeSemaphore(){Semaphore--;}public static void TransitionToCASMirrorMode(){NextInWorldStateId=InWorldState.SubState.CASMirrorMode;}}
 public static class InWorldState{public enum SubState{LiveMode,CASMirrorMode}}
 public static class Gameflow{public static Sims3.SimIFace.Gameflow.GameSpeed CurrentGameSpeed=Sims3.SimIFace.Gameflow.GameSpeed.Normal;}
}
namespace Sims3.Gameplay.Tutorial{public static class IntroTutorial{public static bool IsRunning;public static bool AreYouExitingTutorial(){return true;}}}
namespace Sims3.Gameplay.Utilities{public static class RandomUtil{public static int GetInt(int max){return 0;}}}
namespace Sims3.Gameplay.UI{public sealed class Responder{public static readonly Responder Instance=new Responder();public readonly Options OptionsModel=new Options();}public sealed class Options{public bool SaveGameInProgress;}public sealed class HudModel{public void NotifySimChanged(ResourceKey id){}}}
namespace Sims3.UI{public static class MoveDialog{public static bool Active;public static bool InProgress(){return Active;}}public sealed class Responder{public static readonly Responder Instance=new Responder();public object HudModel=new Sims3.Gameplay.UI.HudModel();}}

namespace Elanvr.OpenForBusiness{
 // Only the visual modal is doubled here; the complete production transaction is compiled.
 internal static class SalonAppearanceDialog{
  internal static bool Unavailable;
  internal static SalonAppearance.Selection Show(Sim customer){bool cancelled;return Show(customer,out cancelled);}
  internal static SalonAppearance.Selection Show(Sim customer,out bool cancelled){
   Store.Editors++;cancelled=false;if(Unavailable)return null;
   SimDescription preview=new SimDescription(customer.CurrentOutfit);SimOutfit basis=SalonAppearance.Copy(customer.CurrentOutfit,null,"TestPreview");preview.AddOutfit(basis,OutfitCategories.Everyday,0);new SalonAppearance.Colors(customer.SimDescription).Apply(preview);
   try{if(CASLogic.Action!=null)CASLogic.Action(preview);if(CASChangeReporter.Instance.CasCancelled){cancelled=true;return null;}SimOutfit result=SalonAppearance.Copy(preview.GetOutfit(OutfitCategories.Everyday,0),null,"TestSelected");return new SalonAppearance.Selection(result,new SalonAppearance.Colors(preview));}
   finally{foreach(System.Collections.DictionaryEntry entry in preview.GetCurrentOutfits())foreach(SimOutfit outfit in (System.Collections.ArrayList)entry.Value)outfit.Uncache();if(Store.Items.ContainsKey(basis.Key))basis.Uncache();preview.ClearOutfits(false);preview.Dispose(false);}
  }
 }
}
