using System;
using System.Collections;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;

public static class SalonAppearanceTests
{
 static int Checks;
 static void Check(bool result,string message){Checks++;if(!result)throw new Exception(message);}
 static Sim Setup()
 {
  Bootstrap.Ready=true;Bootstrap.Generation=7;Bootstrap.Errors=0;Registry.Data=new SalonLedger();Store.Items.Clear();Store.Next=100;Store.Corrupt=false;
  Sims3.Gameplay.Core.Household.Temporary=0;CASLogic.Action=null;SalonAppearanceDialog.Unavailable=false;Sims3.Gameplay.UI.Responder.Instance.OptionsModel.SaveGameInProgress=false;Sims3.UI.MoveDialog.Active=false;CASLogic.Singleton.IsEditingMannequin=false;
  Sims3.Gameplay.GameStates.Semaphore=0;CASChangeReporter.Instance.ClearChanges();
  Sim sim=new Sim();sim.SimDescription=new SimDescription();sim.SimDescription.Household=new Sims3.Gameplay.Core.Household();sim.SimDescription.SimDescriptionId=42;sim.SimDescription.Household.HouseholdId=100;
  foreach(OutfitCategories category in new OutfitCategories[]{OutfitCategories.Everyday,OutfitCategories.Formalwear,OutfitCategories.Career})
  {Data data=new Data();data.Parts.Add(new CASPart(new ResourceKey(1),BodyTypes.Hair));data.Parts.Add(new CASPart(new ResourceKey((ulong)(10+(int)category)),BodyTypes.FullBody));data.Parts.Add(new CASPart(new ResourceKey(30),BodyTypes.Face));foreach(CASPart p in data.Parts)if(p.BodyType!=BodyTypes.Face)data.Presets[p.Key]="original-"+p.Key.Id;data.D=.4f;sim.SimDescription.AddOutfit(Store.Create(data),category,0);}
  sim.SimDescription.HairColors=Colors(1);sim.SimDescription.FacialHairColors=Colors(8);sim.SimDescription.EyebrowColor=new GeneticColor(13);sim.SimDescription.BodyHairColor=new GeneticColor(15);
  sim.SimDescription.BeardUsesHairColor=true;sim.SimDescription.EyebrowsUseHairColor=true;sim.SimDescription.BodyHairUsesHairColor=true;
  sim.CurrentOutfitCategory=OutfitCategories.Formalwear;sim.CurrentOutfitIndex=0;sim.SimDescription.CareerOutfitIndex=4;sim.SimDescription.AgingYearsSinceLastAgeTransition=27;
  sim.Occupation=new object();return sim;
 }
 static GeneticColor[] Colors(int n){return new GeneticColor[]{new GeneticColor(n),new GeneticColor(n+1),new GeneticColor(n+2),new GeneticColor(n+3)};}
 static void SelectHair(SimDescription preview)
 {
  SimOutfit outfit=preview.GetOutfit(OutfitCategories.Everyday,0);Data data=Store.Items[outfit.Key].Clone();data.Parts.RemoveAll(delegate(CASPart p){return p.BodyType==BodyTypes.Hair;});CASPart hair=new CASPart(new ResourceKey(2),BodyTypes.Hair);data.Parts.Add(hair);data.Presets[hair.Key]="selected";
  preview.RemoveOutfit(OutfitCategories.Everyday,0,false);preview.AddOutfit(Store.Create(data),OutfitCategories.Everyday,0);preview.HairColors=Colors(20);preview.BeardUsesHairColor=false;preview.FacialHairColors=Colors(50);
 }
 static ResourceKey[] Keys(Sim sim){return new ResourceKey[]{sim.SimDescription.GetOutfit(OutfitCategories.Everyday,0).Key,sim.SimDescription.GetOutfit(OutfitCategories.Formalwear,0).Key,sim.SimDescription.GetOutfit(OutfitCategories.Career,0).Key};}
 static void Original(Sim sim,ResourceKey[] keys,object occupation)
 {
  ResourceKey[] now=Keys(sim);for(int n=0;n<keys.Length;n++)Check(keys[n]==now[n],"outfit rollback "+n);
  Check(sim.SimDescription.HairColors[0].Value==1,"hair rollback");Check(sim.SimDescription.BeardUsesHairColor,"link rollback");
  sim.SimDescription.BeardUsesHairColor=false;Check(sim.SimDescription.FacialHairColors[0].Value==8,"latent beard color rollback");sim.SimDescription.BeardUsesHairColor=true;
  Check(sim.SimDescription.AgingYearsSinceLastAgeTransition==27,"age unchanged");Check(sim.SimDescription.CareerOutfitIndex==4,"career index unchanged");Check(sim.Occupation==occupation,"occupation unchanged");
  Check(sim.CurrentOutfitCategory==OutfitCategories.Formalwear,"current category preserved");
 }
 static void Clean(){Check(Sims3.Gameplay.GameStates.Semaphore==0,"semaphore released");Check(Sims3.Gameplay.Core.Household.Temporary==0,"temporary removed");Check(!CASLogic.Singleton.IsEditingMannequin,"CAS flag restored");}
 sealed class ReferenceFixture
 {
  public Sim Sim;public HouseholdClothing Clothes;public ClothingDefault Sleep,Underwear,OtherSim,ForeignGroup,Everyday;
  public ResourceKey OldSleep,OldUnderwear,OldUniform;public StaffData Employee,OtherEmployee,WrongGroup;
 }
 static ReferenceFixture ReferenceSetup()
 {
  ReferenceFixture f=new ReferenceFixture();f.Sim=Setup();SimDescription d=f.Sim.SimDescription;
  SimOutfit basis=d.GetOutfit(OutfitCategories.Everyday,0);
  d.AddOutfit(Store.Create(Store.Items[basis.Key]),OutfitCategories.Sleepwear,0);d.AddOutfit(Store.Create(Store.Items[basis.Key]),OutfitCategories.Sleepwear,1);
  d.AddOutfit(Store.Create(Store.Items[basis.Key]),OutfitCategories.Special,0);
  f.OldSleep=d.GetOutfit(OutfitCategories.Sleepwear,0).Key;f.OldUnderwear=d.GetOutfit(OutfitCategories.Sleepwear,1).Key;f.OldUniform=d.GetOutfit(OutfitCategories.Special,0).Key;
  f.Clothes=new HouseholdClothing{HouseholdId=100};Registry.Data.ClothingCollections.Add(f.Clothes);
  f.Sleep=new ClothingDefault{SimId=42,Category=(int)ClothingCategory.Sleep,Outfit=f.OldSleep};f.Underwear=new ClothingDefault{SimId=42,Category=(int)ClothingCategory.Underwear,Outfit=f.OldUnderwear};
  f.OtherSim=new ClothingDefault{SimId=43,Category=(int)ClothingCategory.Sleep,Outfit=f.OldSleep};f.ForeignGroup=new ClothingDefault{SimId=42,Category=(int)ClothingCategory.Sleep,Outfit=new ResourceKey(f.OldSleep.InstanceId,f.OldSleep.TypeId,99)};
  f.Everyday=new ClothingDefault{SimId=42,Category=(int)ClothingCategory.Everyday,Outfit=basis.Key};f.Clothes.Defaults.AddRange(new ClothingDefault[]{f.Sleep,f.Underwear,f.OtherSim,f.ForeignGroup,f.Everyday});
  f.Employee=new StaffData{SimId=42,HasUniform=true,UniformApplied=true,UniformCategory=(int)OutfitCategories.Special,UniformIndex=0,Job=3,HourlyWage=999,UniformOutfitInstance=f.OldUniform.InstanceId,UniformOutfitType=f.OldUniform.TypeId,UniformOutfitGroup=f.OldUniform.GroupId,BusinessUniformId=555};
  f.OtherEmployee=new StaffData{SimId=43,UniformOutfitInstance=f.OldUniform.InstanceId,UniformOutfitType=f.OldUniform.TypeId,UniformOutfitGroup=f.OldUniform.GroupId};
  f.WrongGroup=new StaffData{SimId=42,UniformOutfitInstance=f.OldUniform.InstanceId,UniformOutfitType=f.OldUniform.TypeId,UniformOutfitGroup=99};
  BusinessData first=new BusinessData();first.Employees.AddRange(new StaffData[]{f.Employee,f.OtherEmployee,f.WrongGroup});Registry.Data.Businesses.Add(first);BusinessData second=new BusinessData();second.Employees.Add(f.Employee);Registry.Data.Businesses.Add(second);
  CASLogic.Action=SelectHair;return f;
 }
 static ResourceKey Uniform(StaffData employee){return new ResourceKey(employee.UniformOutfitInstance,employee.UniformOutfitType,employee.UniformOutfitGroup);}
 static void References(ReferenceFixture f,bool changed)
 {
  SimDescription d=f.Sim.SimDescription;ResourceKey sleep=d.GetOutfit(OutfitCategories.Sleepwear,0).Key,underwear=d.GetOutfit(OutfitCategories.Sleepwear,1).Key,uniform=d.GetOutfit(OutfitCategories.Special,0).Key;
  Check(f.Sleep.Outfit==sleep&&f.Underwear.Outfit==underwear,"planned Sleep and Underwear references track their exact separate slots");
  Check(sleep!=underwear,"Sleep and Underwear stay independent");Check((sleep!=f.OldSleep)==changed&&(underwear!=f.OldUnderwear)==changed,"expected remap or rollback keys");
  Check(ClothingCollection.DefaultOutfit(d,ClothingCategory.Sleep).Key==sleep,"actual wardrobe resolver finds Sleep");Check(ClothingCollection.DefaultOutfit(d,ClothingCategory.Underwear).Key==underwear,"actual wardrobe resolver finds Underwear instead of falling back to index zero");
  Check(f.Clothes.Defaults.Count==5&&Registry.Data.ClothingCollections.Count==1,"remap adds no defaults or collections");Check(object.ReferenceEquals(f.Clothes.Defaults[0],f.Sleep)&&object.ReferenceEquals(f.Clothes.Defaults[1],f.Underwear),"same persisted default objects retained");
  Check(f.Everyday.Outfit==d.GetOutfit(OutfitCategories.Everyday,0).Key,"other category tracks exact outfit");Check(f.OtherSim.Outfit==f.OldSleep,"different Sim default untouched");Check(f.ForeignGroup.Outfit.GroupId==99,"different full outfit TGI untouched");
  Check(Uniform(f.Employee)==uniform,"employee uniform key tracks actual Special outfit");Check(EmployeeUniforms.Index(d,f.Employee)==0,"actual native uniform resolver finds installed outfit");
  Check(f.Employee.UniformApplied&&f.Employee.HasUniform&&f.Employee.UniformIndex==0&&f.Employee.UniformCategory==(int)OutfitCategories.Special&&f.Employee.BusinessUniformId==555,"uniform metadata and current applied state retained");Check(f.Employee.Job==3&&f.Employee.HourlyWage==999,"employee job and salary untouched");
  Check(Uniform(f.OtherEmployee)==f.OldUniform,"different Sim employee record untouched");Check(f.WrongGroup.UniformOutfitGroup==99,"different employee full TGI untouched");
 }
 static void ReferenceTests()
 {
  ReferenceFixture f=ReferenceSetup();References(f,false);using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(f.Sim,true,false)){Check(change.Accepted&&change.Changed,"planned wardrobe and uniform change accepted");References(f,true);}References(f,false);Clean();
  f=ReferenceSetup();using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(f.Sim,true,false)){References(f,true);change.Commit();}References(f,true);Check(Store.Items.ContainsKey(f.OldSleep)&&Store.Items.ContainsKey(f.OldUniform),"cache retained while another Sim ledger still references original");Clean();
  f=ReferenceSetup();f.Sim.SwitchFails=1;using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(f.Sim,true,false)){Check(!change.Accepted,"post-remap visual failure rejected");}References(f,false);Check(Bootstrap.Errors==1,"failed transaction is diagnosed");Clean();
  f=ReferenceSetup();CASLogic.Action=delegate(SimDescription p){SelectHair(p);CASChangeReporter.Instance.CasCancelled=true;};using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(f.Sim,true,false)){Check(change.Accepted&&!change.Changed,"editor cancel keeps references and allows completed service");}References(f,false);Clean();
  f=ReferenceSetup();Registry.Data.ClothingSystemChoice=2;using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(f.Sim,true,false)){Check(change.Accepted&&f.Sleep.Outfit!=f.OldSleep&&f.Underwear.Outfit!=f.OldUnderwear,"disabled clothing system still remaps existing ledger");Registry.Data.ClothingSystemChoice=1;References(f,true);}References(f,false);Clean();
  Sim sim=Setup();Registry.Data.ClothingCollections=null;using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,false,false)){Check(change.Accepted,"appearance works without acquired collection");change.Commit();}Check(Registry.Data.ClothingCollections==null,"no collection created or enabled by salon");Clean();
 }
 static void Main()
 {
  Sim sim=Setup();ResourceKey[] keys=Keys(sim);object occupation=sim.Occupation;
  CASLogic.Action=delegate(SimDescription p){SelectHair(p);CASChangeReporter.Instance.CasCancelled=true;};
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false)){Check(change.Accepted,"editor cancel completes unchanged");Check(!change.Changed,"cancel no applied changes");change.Commit();}
  Original(sim,keys,occupation);Clean();
  sim=Setup();keys=Keys(sim);occupation=sim.Occupation;CASLogic.Action=SelectHair;
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false))
  {Check(change.Accepted&&change.Changed,"accepted change");Check(Keys(sim)[0]!=keys[0],"change applied before commit");Check(sim.SimDescription.HairColors[0].Value==20,"chosen color applied");}
  Original(sim,keys,occupation);Clean();
  sim=Setup();keys=Keys(sim);occupation=sim.Occupation;CASLogic.Action=SelectHair;
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false))
  {Check(change.Accepted&&change.Changed,"commit accepted");foreach(DictionaryEntry entry in sim.SimDescription.GetCurrentOutfits()){SimOutfit outfit=((ArrayList)entry.Value)[0]as SimOutfit;Check(outfit.MorphWeightD==.4f,"fourth morph preserved");bool clothes=false;foreach(CASPart p in outfit.Parts)if(p.BodyType==BodyTypes.FullBody)clothes=p.Key.Id==(ulong)(10+(int)(OutfitCategories)entry.Key);Check(clothes,"clothes preserved");}change.Commit();}
  Check(Keys(sim)[0]!=keys[0],"committed remains");foreach(ResourceKey key in keys)Check(!Store.Items.ContainsKey(key),"old cache released on commit");Check(sim.Occupation==occupation,"commit occupation unchanged");Clean();
  sim=Setup();keys=Keys(sim);occupation=sim.Occupation;
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false)){Check(change.Accepted&&!change.Changed,"unchanged accepted");change.Commit();}
  Original(sim,keys,occupation);Clean();Check(Store.Items.Count==3,"unchanged prepared caches released");
  sim=Setup();keys=Keys(sim);occupation=sim.Occupation;CASLogic.Action=SelectHair;sim.SwitchFails=1;
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false)){Check(!change.Accepted,"failed visible switch rejected");}
  Original(sim,keys,occupation);Check(Bootstrap.Errors==1,"switch failure diagnosed");Clean();
  sim=Setup();keys=Keys(sim);occupation=sim.Occupation;CASLogic.Action=delegate(SimDescription p){SelectHair(p);Store.Corrupt=true;};
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false)){Check(!change.Accepted,"body corruption rejected");}
  Store.Corrupt=false;Original(sim,keys,occupation);Clean();
  sim=Setup();keys=Keys(sim);occupation=sim.Occupation;
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,false,false)){Check(change.Accepted&&!change.Changed,"successful autonomous service preserves appearance");change.Commit();}
  Original(sim,keys,occupation);Clean();
  sim=Setup();keys=Keys(sim);occupation=sim.Occupation;
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,false,true)){Check(change.Accepted&&change.Changed,"failure look applied");bool makeup=false;foreach(CASPart part in sim.CurrentOutfit.Parts)if(part.BodyType==BodyTypes.CostumeMakeup)makeup=true;Check(makeup,"failure makeup present");}
  Original(sim,keys,occupation);Clean();
  sim=Setup();keys=Keys(sim);CASLogic.Action=SelectHair;Check(SalonAppearance.Choose(sim),"Choose wrapper commits");Check(Keys(sim)[0]!=keys[0],"Choose wrapper persisted");Clean();
  sim=Setup();Check(SalonAppearance.ApplyRandom(sim,false),"random wrapper commits");Clean();
  sim=Setup();keys=Keys(sim);occupation=sim.Occupation;sim.SimDescription.IsEP11Bot=true;
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false)){Check(!change.Accepted,"robots rejected");}
  sim.SimDescription.IsEP11Bot=false;Original(sim,keys,occupation);Clean();
  sim=Setup();CASLogic.Singleton.IsEditingMannequin=true;
  CASLogic.Action=delegate(SimDescription p){Check(CASLogic.Singleton.IsEditingMannequin,"ported modal never changes the global CAS editor owner");SelectHair(p);};
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false)){Check(change.Accepted,"previous mannequin owner preserved");}
  Check(CASLogic.Singleton.IsEditingMannequin,"previous mannequin flag restored");CASLogic.Singleton.IsEditingMannequin=false;Clean();
  sim=Setup();CASLogic.Action=delegate(SimDescription p){SelectHair(p);Data data=Store.Items[p.GetOutfit(OutfitCategories.Everyday,0).Key];data.Parts.RemoveAll(delegate(CASPart part){return part.BodyType==BodyTypes.FullBody;});CASPart wrongClothes=new CASPart(new ResourceKey(9999),BodyTypes.FullBody);data.Parts.Add(wrongClothes);data.Presets[wrongClothes.Key]="forbidden-clothes";data.D=9;};
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false))
  {Check(change.Accepted&&change.Changed,"select appearance from edited preview");foreach(DictionaryEntry entry in sim.SimDescription.GetCurrentOutfits()){SimOutfit outfit=((ArrayList)entry.Value)[0]as SimOutfit;Check(outfit.MorphWeightD==.4f,"preview body edits excluded");foreach(CASPart part in outfit.Parts)Check(part.Key.Id!=9999,"preview clothing edits excluded");}}
  Clean();Check(Store.Items.Count==3,"rollback releases every owned preview and replacement cache");
  sim=Setup();CASLogic.Action=delegate(SimDescription p){Bootstrap.Generation++;};
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false)){Check(!change.Accepted,"world change rejects old CAS result");}
  Check(Sims3.Gameplay.GameStates.Semaphore==0,"world change releases owned semaphore");
  sim=Setup();keys=Keys(sim);occupation=sim.Occupation;CASLogic.Action=delegate(SimDescription p){throw new Exception("autonomous success opened editor");};
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,false,false)){Check(change.Accepted&&!change.Changed,"NPC success does not request random/editor selection");change.Commit();}Original(sim,keys,occupation);Check(Store.Items.Count==3,"NPC success creates no temporary outfits");Clean();
  sim=Setup();Sims3.Gameplay.UI.Responder.Instance.OptionsModel.SaveGameInProgress=true;
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false)){Check(!change.Accepted,"saving rejects editor, not treated as user cancel");}Clean();
  sim=Setup();Sims3.UI.MoveDialog.Active=true;
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false)){Check(!change.Accepted,"moving rejects editor, not treated as user cancel");}Clean();
  sim=Setup();SalonAppearanceDialog.Unavailable=true;
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false)){Check(!change.Accepted,"disabled modal rejects editor, not treated as user cancel");}Clean();
  sim=Setup();keys=Keys(sim);occupation=sim.Occupation;CASLogic.Action=delegate(SimDescription p){throw new Exception("editor failure");};
  using(SalonAppearance.AppearanceChange change=SalonAppearance.Begin(sim,true,false)){Check(!change.Accepted,"actual editor exception aborts service");}Original(sim,keys,occupation);Check(Bootstrap.Errors==1,"editor failure diagnosed");Clean();
  ReferenceTests();
  Console.WriteLine("SalonAppearance: "+Checks+" checks passed; managed native-boundary tests, no CAS renderer executed.");
 }
}
public sealed class Data
{
 public List<CASPart> Parts=new List<CASPart>();public Dictionary<ResourceKey,string> Presets=new Dictionary<ResourceKey,string>();public float A=.1f,B=.2f,C=.3f,D;
 public Data Clone(){Data d=new Data();d.Parts.AddRange(Parts);foreach(KeyValuePair<ResourceKey,string> p in Presets)d.Presets.Add(p.Key,p.Value);d.A=A;d.B=B;d.C=C;d.D=D;return d;}
}
public static class Store
{
 public static Dictionary<ResourceKey,Data> Items=new Dictionary<ResourceKey,Data>();public static ulong Next=100;public static bool Corrupt;
 public static SimOutfit Create(Data data){ResourceKey key=new ResourceKey(++Next);Data d=data.Clone();if(Corrupt)d.D=2;Items.Add(key,d);return new SimOutfit(key);}
}
namespace Elanvr.OpenForBusiness
{
 public static class Bootstrap{public static bool Ready=true;public static int Generation,Errors;public static void Trace(string text){}public static void Error(string stage,Exception ex){Errors++;}}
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
 public sealed class GeneticColor{public int Value;public GeneticColor(int v){Value=v;}public GeneticColor(GeneticColor g){Value=g.Value;}}
 public struct CASPart{public ResourceKey Key;public BodyTypes BodyType;public CASPart(ResourceKey key,BodyTypes b){Key=key;BodyType=b;}public CASPart(ResourceKey key){Key=key;BodyType=BodyTypes.Hair;}}
 public sealed class SimOutfit
 {
  public struct BlendInfo{public ResourceKey key;public float amount;}public BlendInfo[] Blends{get{return new BlendInfo[]{new BlendInfo{key=new ResourceKey(777),amount=.45f}};}}public float HairBaseColor{get{return 1;}}public float HairHaloLowColor{get{return 2;}}public float HairHaloHighColor{get{return 3;}}public readonly ResourceKey Key;public SimOutfit(ResourceKey key){Key=key;}public bool IsValid{get{return Store.Items.ContainsKey(Key);}}public CASPart[] Parts{get{return Store.Items[Key].Parts.ToArray();}}public string GetPartPreset(ResourceKey key){string s;return Store.Items[Key].Presets.TryGetValue(key,out s)?s:null;}
  public float MorphWeightA{get{return Store.Items[Key].A;}}public float MorphWeightB{get{return Store.Items[Key].B;}}public float MorphWeightC{get{return Store.Items[Key].C;}}public float MorphWeightD{get{return Store.Items[Key].D;}}public ResourceKey FurMap{get{return new ResourceKey(0);}}public ResourceKey SkinToneKey{get{return new ResourceKey(999);}}public float SkinToneIndex{get{return .5f;}}public void Uncache(){Store.Items.Remove(Key);}
 }
 public sealed class SimBuilder:IDisposable
 {
  public Data Data=new Data();public float HairBaseColor,HairHaloLowColor,HairHaloHighColor;public bool UseCompression;public float MorphSpecial{get{return Data.D;}set{Data.D=value;}}public ResourceKey FurMap;public CASPart[] Parts{get{return Data.Parts.ToArray();}}
  public void RemoveParts(params BodyTypes[] bodies){Data.Parts.RemoveAll(delegate(CASPart p){return Array.IndexOf(bodies,p.BodyType)>=0;});}public bool AddPart(CASPart part){Data.Parts.Add(part);return true;}public void SetPartPreset(ResourceKey key,object ignored,string preset){Data.Presets[key]=preset;}
  public ResourceKey CacheOutfit(string name){return Store.Create(Data).Key;}public void Dispose(){}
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
  public CASAgeGenderFlags AgeGenderSpecies=CASAgeGenderFlags.Adult;public string FirstName,LastName;public string FirstNameUnlocalized{get{return "Jane";}}public string LastNameUnlocalized{get{return "Doe";}}public int CareerOutfitIndex;public float AgingYearsSinceLastAgeTransition;
  public bool BeardUsesHairColor,EyebrowsUseHairColor,BodyHairUsesHairColor;GeneticColor[] hair=new GeneticColor[]{new GeneticColor(0),new GeneticColor(0),new GeneticColor(0),new GeneticColor(0)},face=new GeneticColor[]{new GeneticColor(0),new GeneticColor(0),new GeneticColor(0),new GeneticColor(0)};GeneticColor brow=new GeneticColor(0),body=new GeneticColor(0);
  static GeneticColor[] Copy(GeneticColor[] c){GeneticColor[] n=new GeneticColor[c.Length];for(int i=0;i<c.Length;i++)n[i]=new GeneticColor(c[i]);return n;}
  public GeneticColor[] HairColors{get{return Copy(hair);}set{hair=Copy(value);}}public GeneticColor[] FacialHairColors{get{return Copy(BeardUsesHairColor?hair:face);}set{face=Copy(value);BeardUsesHairColor=false;}}
  public GeneticColor EyebrowColor{get{return new GeneticColor(EyebrowsUseHairColor?hair[2]:brow);}set{brow=new GeneticColor(value);EyebrowsUseHairColor=false;}}public GeneticColor BodyHairColor{get{return new GeneticColor(BodyHairUsesHairColor?hair[2]:body);}set{body=new GeneticColor(value);BodyHairUsesHairColor=false;}}
  Hashtable outfits=new Hashtable();public SimDescription(){}public SimDescription(SimOutfit o){}
  public Hashtable GetCurrentOutfits(){return outfits;}public void AddOutfit(SimOutfit o,OutfitCategories c,int i){if(!outfits.ContainsKey(c))outfits[c]=new ArrayList();((ArrayList)outfits[c]).Insert(i,o);}public SimOutfit GetOutfit(OutfitCategories c,int i){ArrayList a=outfits[c]as ArrayList;return a==null||i>=a.Count?null:a[i]as SimOutfit;}
  public ArrayList GetOutfits(OutfitCategories c){return GetOutfits(c,false);}public ArrayList GetOutfits(OutfitCategories c,bool maternity){return maternity?new ArrayList():(outfits[c]as ArrayList??new ArrayList());}public void RemoveOutfit(OutfitCategories c,int i,bool release){ArrayList a=(ArrayList)outfits[c];SimOutfit o=a[i]as SimOutfit;a.RemoveAt(i);if(release)o.Uncache();}public void ClearOutfits(bool safe){foreach(DictionaryEntry e in outfits)foreach(SimOutfit o in (ArrayList)e.Value)o.Uncache();outfits.Clear();}public void Dispose(bool b){}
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
 {public bool HasBeenDestroyed;public SimDescription SimDescription;public object Occupation;public int SwitchFails;public OutfitCategories CurrentOutfitCategory;public int CurrentOutfitIndex;public ResourceKey ObjectId;public Sims3.Gameplay.Core.Household Household{get{return SimDescription.Household;}}public SimOutfit CurrentOutfit{get{return SimDescription.GetOutfit(CurrentOutfitCategory,CurrentOutfitIndex);}}public readonly Occult OccultManager=new Occult();public readonly Buffs BuffManager=new Buffs();public bool HasExitReason(Sims3.Gameplay.Interactions.ExitReason r){return false;}public void SwitchToOutfitWithoutSpin(OutfitCategories c,SimOutfit o,int i){if(SwitchFails-->0)throw new Exception("switch failed");CurrentOutfitCategory=c;CurrentOutfitIndex=i;}}
 public sealed class Occult{public bool DisallowClothesChange(){return false;}}public sealed class Buffs{public bool HasTransformBuff(){return false;}}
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
   cancelled=false;if(Unavailable)return null;
   SimDescription preview=new SimDescription(customer.CurrentOutfit);SimOutfit basis=SalonAppearance.Copy(customer.CurrentOutfit,null,"TestPreview");preview.AddOutfit(basis,OutfitCategories.Everyday,0);new SalonAppearance.Colors(customer.SimDescription).Apply(preview);
   try{if(CASLogic.Action!=null)CASLogic.Action(preview);if(CASChangeReporter.Instance.CasCancelled){cancelled=true;return null;}SimOutfit result=SalonAppearance.Copy(preview.GetOutfit(OutfitCategories.Everyday,0),null,"TestSelected");return new SalonAppearance.Selection(result,new SalonAppearance.Colors(preview));}
   finally{foreach(System.Collections.DictionaryEntry entry in preview.GetCurrentOutfits())foreach(SimOutfit outfit in (System.Collections.ArrayList)entry.Value)outfit.Uncache();if(Store.Items.ContainsKey(basis.Key))basis.Uncache();preview.ClearOutfits(false);preview.Dispose(false);}
  }
 }
}
