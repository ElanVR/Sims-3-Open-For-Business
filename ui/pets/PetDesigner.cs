using System;
using System.Collections;
using System.Collections.Generic;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.SimIFace.CustomContent;
using Sims3.UI.CAS.CAP;
using Sims3.Gameplay.Utilities;
using Sims3.Metadata;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;
using Sims3.UI.CAS;
namespace Elanvr.OpenForBusiness
{
 // 0.40.0 (user 20/12/2026: "adapta la ui que ya tenemos para que sea capaz de hacer todo lo que se puede hacer en el
 // CAS de mascotas"): the purchase window edits the animal the way CASLogic does, on one live SimBuilder over the held
 // breed pet, without CAS. Every native edit is reproduced on that builder (the CASLogic steps work on Complate
 // variables of the pelt presets and on facial blends); each change caches an outfit that the 3D view shows and that
 // the undo / redo history keeps. Accepting makes the bought pet from the last outfit (GeneticsPet.MakePet).
 // Design: docs/MASCOTAS_CAS_COMPLETO_0_40_0.md.
 internal sealed class PetDesigner:IDisposable
 {
  internal const ulong CoatComponents=0x60000000000000UL;
  internal const uint CoatType=0xdea2951c,FurBlendType=0x93d84841,BlendUnitType=0xb52f5055,CasPartType=0x034aeecb;
  internal const float MaxFurLength=1.5f;
  internal sealed class Snapshot{internal SimOutfit Outfit;internal List<ulong> Traits;internal float Pitch;internal bool Final=true;}
  internal CASAgeGenderFlags Species,Age,Gender;internal PetBreed Breed;internal PetOwnershipData Base;internal SimBuilder B;internal SimOutfit Outfit;
  internal string First="",Last="",Bio="";internal float Pitch=.5f;internal List<ulong> Traits=new List<ulong>();
  internal Action<SimOutfit> Retire;
  private readonly List<Snapshot> History=new List<Snapshot>();private int Cursor=-1,Serial;private bool Disposed;
  private readonly List<PetOwnershipData> Bases=new List<PetOwnershipData>();
  internal bool CanUndo{get{return Cursor>0;}}internal bool CanRedo{get{return Cursor>=0&&Cursor<History.Count-1;}}
  internal CASAgeGenderFlags Flags{get{return Species|Age|Gender;}}
  internal bool Dogs{get{return Species==CASAgeGenderFlags.Dog||Species==CASAgeGenderFlags.LittleDog;}}
  // ---------- lifecycle
  // A new animal of the breed (or a random one) for this species, age and sex; keep: carry an outfit across (age / sex).
  internal bool Load(CASAgeGenderFlags species,CASAgeGenderFlags age,CASAgeGenderFlags gender,PetBreed breed,SimOutfit keep)
  {
   if(Disposed)return false;PetOwnershipData data=PetOwnership.Create(species,age,gender,breed);if(data==null)return false;
   Bases.Add(data);Base=data;Species=species;Age=age;Gender=gender;Breed=breed;
   if(B!=null)B.Dispose();B=new SimBuilder();B.TextureSize=1024;B.UseCompression=true;Fix();
   SimOutfit source=keep!=null&&keep.IsValid?keep:data.Pet.GetOutfit(OutfitCategories.Everyday,0);OutfitUtils.SetOutfit(B,source,data.Pet);Fix();
   if(keep!=null){RemoveElderPart();if(age==CASAgeGenderFlags.Elder)CASLogic.MakePetElder(B);}
   if(Traits.Count==0&&data.Pet.TraitManager!=null)foreach(Trait t in data.Pet.TraitManager.List)if(t.IsVisible)Traits.Add(t.TraitGuid);
   ClearHistory();Commit(true);return true;
  }
  private void Fix(){B.Species=Species;B.Age=Age;B.Gender=Gender;}
  private void RemoveElderPart(){foreach(CASPart p in new List<CASPart>(B.Parts)){string name=CASUtils.PartDataGetName(p.Key);if(!string.IsNullOrEmpty(name)&&name.EndsWith("RegionsAll_oldAge",StringComparison.OrdinalIgnoreCase))B.RemovePart(p);}}
  // Cache the builder as the shown outfit. final=false: a drag in progress, replaced by the next step (like the
  // non-final CASLogic operations), so a slider drag is one undo step.
  internal SimOutfit Commit(bool final)
  {
   if(Disposed||B==null)return null;Fix();
   ResourceKey key=B.CacheOutfit("ElanvrOFBPetDesign_"+Bootstrap.Generation+"_"+(++Serial)+"_"+Simulator.TicksElapsed());
   if(key==ResourceKey.kInvalidResourceKey||key.InstanceId==0)throw new InvalidOperationException("No se pudo componer la mascota.");
   SimOutfit outfit=new SimOutfit(key);if(!outfit.IsValid)throw new InvalidOperationException("Atuendo de mascota no válido.");
   while(History.Count>Cursor+1)Drop(History.Count-1);
   if(Cursor>=0&&!History[Cursor].Final)Drop(Cursor--);
   History.Add(new Snapshot{Outfit=outfit,Traits=new List<ulong>(Traits),Pitch=Pitch,Final=final});Cursor=History.Count-1;
   while(History.Count>40){Drop(0);Cursor--;}
   Outfit=outfit;return outfit;
  }
  // Name, traits, voice: recorded with the current outfit (no new outfit).
  internal void Record(){if(Cursor<0)return;Snapshot s=History[Cursor];if(s.Outfit!=Outfit)return;History.Add(new Snapshot{Outfit=Outfit,Traits=new List<ulong>(Traits),Pitch=Pitch});while(History.Count>Cursor+2)Drop(Cursor+1);Cursor=History.Count-1;}
  private void Drop(int index){SimOutfit o=History[index].Outfit;History.RemoveAt(index);foreach(Snapshot s in History)if(s.Outfit==o)return;if(o!=Outfit)Free(o);}
  private void Free(SimOutfit o){if(o==null)return;if(Retire!=null)Retire(o);else o.Uncache();}
  private void ClearHistory(){SimOutfit shown=Outfit;foreach(Snapshot s in History)if(s.Outfit!=shown)Free(s.Outfit);History.Clear();Cursor=-1;if(shown!=null)Free(shown);Outfit=null;}
  internal bool Undo(){if(!CanUndo)return false;Cursor--;Apply(History[Cursor]);return true;}
  internal bool Redo(){if(!CanRedo)return false;Cursor++;Apply(History[Cursor]);return true;}
  private void Apply(Snapshot s){OutfitUtils.SetOutfit(B,s.Outfit,Base.Pet);Fix();Outfit=s.Outfit;Traits=new List<ulong>(s.Traits);Pitch=s.Pitch;}
  // The bought animal: native pet made from the last outfit, with the chosen identity.
  internal PetOwnershipData Finish()
  {
   if(Outfit==null)return null;PetOwnershipData data=PetOwnership.FromOutfit(Species,Age,Gender,Breed,Outfit.Key);if(data==null)return null;
   SimDescription pet=data.Pet;pet.FirstName=First;pet.LastName=Last;pet.VoicePitchModifier=Pitch;if(!string.IsNullOrEmpty(Bio))pet.Bio=Bio;
   if(pet.TraitManager!=null){pet.TraitManager.RemoveAllElements();foreach(ulong t in Traits)pet.TraitManager.AddElement((TraitNames)t);}
   return data;
  }
  public void Dispose()
  {
   if(Disposed)return;Disposed=true;ClearHistory();if(B!=null){B.Dispose();B=null;}
   // The bases stay alive until the 3D view lets go of them (PetSelectionDialog discards them after closing).
  }
  internal List<PetOwnershipData> TakeBases(){List<PetOwnershipData> list=new List<PetOwnershipData>(Bases);Bases.Clear();return list;}
  // ---------- presets (Complate) of a worn part, as CompositorUtil.GetPatternsFromCASPart does on CAS's builder
  internal KeyValuePair<string,Dictionary<string,Complate>> Entry(CASPart part){string preset=B.GetDesignPresetString(part);return string.IsNullOrEmpty(preset)?new KeyValuePair<string,Dictionary<string,Complate>>(null,null):OutfitUtils.GetPresetEntryFromPresetString(preset);}
  internal static Complate Main(KeyValuePair<string,Dictionary<string,Complate>> e){Complate c;return e.Value!=null&&e.Key!=null&&e.Value.TryGetValue(e.Key,out c)?c:null;}
  internal void Put(CASPart part,KeyValuePair<string,Dictionary<string,Complate>> e){Complate c=Main(e);if(c!=null)c.Process();OutfitUtils.ApplyPresetStringToPart(B,part,OutfitUtils.GetPresetStringFromPresetEntry(e));}
  internal static string Safe(float v){return v.ToString("0.######",System.Globalization.CultureInfo.InvariantCulture);}
  internal static float Num(string s,float fallback){float v;return float.TryParse(s,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out v)?v:fallback;}
  internal float Var(CASPart part,string name,float fallback){Complate c=Main(Entry(part));Complate.Variable v=c==null?null:c.FindVariable(name);return v==null?fallback:Num(v.Value,fallback);}
  internal bool SetVar(CASPart part,string name,string value){KeyValuePair<string,Dictionary<string,Complate>> e=Entry(part);Complate c=Main(e);Complate.Variable v=c==null?null:c.FindVariable(name);if(v==null)return false;v.Value=value;Put(part,e);return true;}
  internal static Vector3 ToVector(Color c){const float k=1f/255f;return new Vector3(c.Red*k,c.Green*k,c.Blue*k);}
  internal static Color ToColor(Vector3 v){return new Color((int)(Math.Max(0,Math.Min(1,v.x))*255f+.5f),(int)(Math.Max(0,Math.Min(1,v.y))*255f+.5f),(int)(Math.Max(0,Math.Min(1,v.z))*255f+.5f));}
  internal static Color ParseColor(string value){if(string.IsNullOrEmpty(value))return new Color(0xff000000);string[] p=value.Split(',');if(p.Length<3)return new Color(0xff000000);return ToColor(new Vector3(Num(p[0],0),Num(p[1],0),Num(p[2],0)));}
  internal static string ColorText(Color c){Vector3 v=ToVector(c);return Safe(v.x)+","+Safe(v.y)+","+Safe(v.z)+",1";}
  // ---------- breeds and coats
  private static Dictionary<CASAgeGenderFlags,List<CASController.BreedOutfit>> sBreeds;
  internal static List<CASController.BreedOutfit> BreedOutfits(CASAgeGenderFlags species)
  {
   if(sBreeds==null){CASLogic.LoadPetBreedsXML();System.Reflection.FieldInfo f=typeof(CASLogic).GetField("sBreedOutfitDict",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);sBreeds=f==null?null:f.GetValue(null)as Dictionary<CASAgeGenderFlags,List<CASController.BreedOutfit>>;if(sBreeds==null)sBreeds=new Dictionary<CASAgeGenderFlags,List<CASController.BreedOutfit>>();}
   List<CASController.BreedOutfit> list;return sBreeds.TryGetValue(species,out list)?list:new List<CASController.BreedOutfit>();
  }
  // CAPCoat.PopulateCoatsGrid: breed coats (all dogs share them), then the saved / downloaded coats of the species.
  internal List<SimOutfit> Coats(bool customOnly)
  {
   List<ResourceKey> keys=new List<ResourceKey>();uint group=ResourceUtils.ProductVersionToGroupId(ProductVersion.EP5);
   foreach(CASAgeGenderFlags s in Dogs?new CASAgeGenderFlags[]{CASAgeGenderFlags.Dog,CASAgeGenderFlags.LittleDog}:new CASAgeGenderFlags[]{Species})
    foreach(CASController.BreedOutfit b in BreedOutfits(s)){ResourceKey k=ResourceKey.CreateOutfitKey(b.BreedOutfitName,group);if(!keys.Contains(k))keys.Add(k);foreach(ResourceKey c in b.CoatKeys)if(!keys.Contains(c))keys.Add(c);}
   foreach(ResourceKey k in new KeySearch(CoatType)){if(keys.Contains(k)||k.InstanceId==1)continue;CASAgeGenderFlags s=(CASAgeGenderFlags)(k.GroupId&0xCF00);if(Dogs?(s==CASAgeGenderFlags.Dog||s==CASAgeGenderFlags.LittleDog):s==Species)keys.Add(k);}
   List<SimOutfit> result=new List<SimOutfit>();
   foreach(ResourceKey k in keys){if(customOnly&&!UIUtils.IsCustomFiltered(UIUtils.GetCustomContentType(k)))continue;SimOutfit o=new SimOutfit(k);if(o.IsValid&&o.GetComponents()==(long)CoatComponents)result.Add(o);}
   return result;
  }
  internal static bool UserCreated(ResourceKey key){return UIUtils.GetCustomContentType(key)==ResourceKeyContentCategory.kLocalUserCreated;}
  internal void SetCoat(SimOutfit coat,bool colorationOnly){CASLogic.ExecuteSetCoat(B,coat,colorationOnly);Commit(true);}
  internal static int UserCoatsVersion;
  internal bool SaveCoat(){Fix();bool ok=B.SaveUserOutfit(CoatComponents)!=ResourceKey.kInvalidResourceKey;if(ok)UserCoatsVersion++;return ok;}
  internal bool ShareCoat(string name,string description){Fix();return B.ShareOutfit(name,description,CoatComponents);}
  internal static void DeleteCoat(ResourceKey key){SimOutfit.FreeUserOutfit(key);}
  // ---------- coat colour (CAPCoat colour grid / CoatShift picker): hue shift of the base and the coat layers
  internal static List<ResourceKey> CoatColors(bool customOnly)
  {
   List<ResourceKey> list=new List<ResourceKey>();
   foreach(ResourceKey k in new KeySearch(979742505u)){ColorInfo info=ColorInfo.FromResourceKey(k);if(info==null||info.UsageSubCategory!=ColorInfo.eUsageSubCategory.PeltShift)continue;if(customOnly&&!UIUtils.IsCustomFiltered(UIUtils.GetCustomContentType(k)))continue;list.Add(k);}
   return list;
  }
  internal static Color ColorOf(ResourceKey key){ColorInfo info=ColorInfo.FromResourceKey(key);return info==null||info.Colors==null||info.Colors.Length==0?new Color(0xff808080):info.Colors[0];}
  internal static bool SaveCoatColor(Color c){foreach(ResourceKey k in CoatColors(false))if(ToVector(ColorOf(k)).IsSimilarTo(ToVector(c)))return false;ColorInfo info=new ColorInfo();info.Usage=ColorInfo.PreferredUse.Makeup;info.UsageSubCategory=ColorInfo.eUsageSubCategory.PeltShift;info.Colors=new Color[]{c};return info.SaveMakeupPreset(info.UsageSubCategory)!=ResourceKey.kInvalidResourceKey;}
  internal static bool CustomColor(ResourceKey key){return ObjectDesigner.IsUserColorInfoPreset(key);}
  internal static void DeleteCoatColor(ResourceKey key){if(CustomColor(key))ColorInfo.DeletePreset(key);}
  internal static bool ShareCoatColor(ResourceKey key,string name,string description){return CustomColor(key)&&ColorInfo.ShareColorInfo(name,description,key,global::Sims3.ResourceTypes.kHairColorInfoResourceID);}
  internal CASPart CoatPart(){List<CASPart> l=B.GetWornParts(BodyTypes.BasePeltLayer);if(l.Count==0)l=B.GetWornParts(BodyTypes.PeltLayer);return l.Count==0?new CASPart():l[0];}
  internal static bool Valid(CASPart p){return p.Key!=ResourceKey.kInvalidResourceKey&&p.Key.InstanceId!=0;}
  internal Color CoatColor(){CASPart p=CoatPart();if(!Valid(p))return new Color(0xff808080);Color[] c=Colors(p);return c.Length>0?c[0]:new Color(0xff808080);}
  // Captured at the start of a colour change (HueShiftPeltOperation): every later value shifts from these.
  private Dictionary<CASPart,Vector3[]> mShiftSources;private Vector3 mShiftOld;
  internal void BeginShift(List<CASPart> parts)
  {
   CASPart basis=CoatPart();if(!Valid(basis)){mShiftSources=null;return;}
   mShiftSources=new Dictionary<CASPart,Vector3[]>();List<CASPart> all=new List<CASPart>();all.Add(basis);foreach(CASPart p in parts)if(p.Key!=basis.Key)all.Add(p);
   foreach(CASPart p in all){Color[] c=RawColors(p,4);Vector3[] hsv=new Vector3[4];for(int i=0;i<4;i++)hsv[i]=CompositorUtil.ColorShifter.ColorToHsv(ToVector(c[i]));mShiftSources[p]=hsv;}
   mShiftOld=mShiftSources[basis][0];
  }
  // The coat layers the coat colour moves (CAPCoat.GetLayersToShift).
  internal List<CASPart> CoatLayers(){List<CASPart> list=new List<CASPart>();foreach(CASPart p in B.GetWornParts(BodyTypes.PeltLayer))if((p.CategoryFlags&0x1000000)==0)list.Add(p);return list;}
  internal void Shift(Color target,bool final)
  {
   if(mShiftSources==null)BeginShift(CoatLayers());if(mShiftSources==null)return;Vector3 targetHSV=CompositorUtil.ColorShifter.ColorToHsv(ToVector(target));
   foreach(KeyValuePair<CASPart,Vector3[]> s in mShiftSources){KeyValuePair<string,Dictionary<string,Complate>> e=Entry(s.Key);Complate c=Main(e);if(c==null)continue;
    for(int i=1;i<=4;i++){Complate.Variable v=c.FindVariable("Color"+i);if(v==null)continue;Vector3 src=s.Value[i-1];Vector3 a=targetHSV-mShiftOld+src;
     if(mShiftOld.y<.1f&&src.y>.1f)a.x=src.x+(targetHSV.x-mShiftOld.x)*mShiftOld.y;if(src.y<.1f&&targetHSV.y>.1f)a.x=targetHSV.x;if(a.x>1f)a.x--;else if(a.x<0f)a.x++;
     Vector3 hsv=Vector3.Clamp(a,Vector3.Zero,new Vector3(1,1,1));Vector3 rgb=CompositorUtil.ColorShifter.HsvToColor(hsv);v.Value=Safe(rgb.x)+","+Safe(rgb.y)+","+Safe(rgb.z)+",1";}
    Put(s.Key,e);}
   Commit(final);if(final)mShiftSources=null;
  }
  internal void EndShift(){mShiftSources=null;}
  // ---------- pelt layers (CAPCCMAdvanced): base first, then the layers in their layer order
  internal List<CASPart> Layers()
  {
   List<CASPart> list=new List<CASPart>(B.GetWornParts(BodyTypes.PeltLayer));list.Sort(delegate(CASPart a,CASPart b){return OutfitUtils.GetCASPartLayer(a).CompareTo(OutfitUtils.GetCASPartLayer(b));});
   List<CASPart> bases=B.GetWornParts(BodyTypes.BasePeltLayer);list.InsertRange(0,bases);return list;
  }
  internal Color[] RawColors(CASPart part,int count){Complate c=Main(Entry(part));Color[] r=new Color[count];for(int i=0;i<count;i++){Complate.Variable v=c==null?null:c.FindVariable("Color"+(i+1));r[i]=v==null?new Color(0xff000000):ParseColor(v.Value);}return r;}
  // The colour slots a layer really uses (CAPCCMAdvanced.ExtractCoatColors: Color1..4 present in the preset).
  internal Color[] Colors(CASPart part){Complate c=Main(Entry(part));List<Color> r=new List<Color>();for(int i=1;i<=4;i++){Complate.Variable v=c==null?null:c.FindVariable("Color"+i);if(v==null)break;r.Add(ParseColor(v.Value));}return r.ToArray();}
  internal void SetLayerColor(CASPart part,int slot,Color color,bool final){if(SetVar(part,"Color"+(slot+1),ColorText(color)))Commit(final);}
  internal float Opacity(CASPart part){return Var(part,"Opacity",1f);}
  internal void SetOpacity(CASPart part,float value,bool final){if(SetVar(part,"Opacity",Safe(Math.Max(0,Math.Min(1,value)))))Commit(final);}
  internal float Rotation(CASPart part){return Var(part,"Rotation",0f);}
  // SetPeltLayersRotationStep: the angle in degrees; the marking turns around its own centre (translation kept).
  internal void SetRotation(CASPart part,float degrees,bool final){while(degrees>=360f)degrees-=360f;while(degrees<0f)degrees+=360f;if(SetVar(part,"Rotation",Safe(degrees)))Commit(final);}
  internal Vector2 Translation(CASPart part){Complate c=Main(Entry(part));Complate.Variable v=c==null?null:c.FindVariable("Translation");if(v==null)return new Vector2(0,0);string[] p=v.Value.Split(',');return new Vector2(p.Length>0?Num(p[0],0):0,p.Length>1?Num(p[1],0):0);}
  internal Vector2 Scale(CASPart part){return new Vector2(Var(part,"ScaleX",1f),Var(part,"ScaleY",1f));}
  internal bool Movable(CASPart part){Complate c=Main(Entry(part));return c!=null&&c.FindVariable("Translation")!=null&&c.FindVariable("ScaleX")!=null;}
  internal void SetPlacement(CASPart part,Vector2 translation,Vector2 scale,bool final)
  {
   KeyValuePair<string,Dictionary<string,Complate>> e=Entry(part);Complate c=Main(e);if(c==null)return;Complate.Variable v=c.FindVariable("Translation");if(v!=null)v.Value=Safe(translation.x)+","+Safe(translation.y);
   v=c.FindVariable("ScaleX");if(v!=null)v.Value=Safe(Math.Max(.05f,scale.x));v=c.FindVariable("ScaleY");if(v!=null)v.Value=Safe(Math.Max(.05f,scale.y));Put(part,e);Commit(final);
  }
  // Markings (free: PeltRegionNone) and region masks (one region) of the species, as the marking grids list them.
  private static readonly Dictionary<CASAgeGenderFlags,List<CASPart>> sMarkings=new Dictionary<CASAgeGenderFlags,List<CASPart>>();
  internal List<CASPart> Markings(eCASPeltLayerRegionFlags region,bool customOnly)
  {
   List<CASPart> all;CASAgeGenderFlags flags=Species|(Age==CASAgeGenderFlags.Elder?CASAgeGenderFlags.Adult:Age);
   if(!sMarkings.TryGetValue(flags,out all)){all=PetOwnership.CoatChoices(Species,Age,Gender);sMarkings[flags]=all;}
   List<CASPart> result=new List<CASPart>();
   foreach(CASPart p in all){bool free=p.PeltRegion==eCASPeltLayerRegionFlags.PeltRegionNone;eCASPeltLayerRegionFlags own=(eCASPeltLayerRegionFlags)((uint)p.PeltRegion&(uint)eCASPeltLayerRegionFlags.PeltRegionMask);if(region==eCASPeltLayerRegionFlags.PeltRegionNone?!free:own!=region)continue;if(customOnly&&!UIUtils.IsCustomFiltered(UIUtils.GetCustomContentType(p.Key)))continue;result.Add(p);}
   return result;
  }
  internal static string DefaultPreset(CASPart part){ResourceKey key=OutfitUtils.BaseKeyFromResourceKey(part.Key);return CASUtils.PartDataNumPresets(key)>0?CASUtils.PartDataGetPreset(key,0):null;}
  // New layer above `above` (or on top); the layers over it move up one place.
  internal CASPart AddLayer(CASPart marking,string preset,CASPart above)
  {
   List<CASPart> layers=B.GetWornParts(BodyTypes.PeltLayer);uint at=0;bool after=Valid(above)&&above.BodyType==BodyTypes.PeltLayer;
   if(after)at=OutfitUtils.GetCASPartLayer(above)+1;else foreach(CASPart p in layers)at=Math.Max(at,OutfitUtils.GetCASPartLayer(p)+1);
   Renumber(layers,at);CASPart part=new CASPart(OutfitUtils.BaseKeyFromResourceKey(marking.Key));OutfitUtils.SetCASPartLayer(ref part,at);
   if(string.IsNullOrEmpty(preset))preset=DefaultPreset(part);if(!B.AddPart(part))throw new InvalidOperationException("No se pudo añadir la capa.");
   if(!string.IsNullOrEmpty(preset))OutfitUtils.ApplyPresetStringToPart(B,part,preset);Commit(true);return part;
  }
  private void Renumber(List<CASPart> layers,uint from)
  {
   layers.Sort(delegate(CASPart a,CASPart b){return OutfitUtils.GetCASPartLayer(b).CompareTo(OutfitUtils.GetCASPartLayer(a));});
   foreach(CASPart p in layers){uint l=OutfitUtils.GetCASPartLayer(p);if(l<from)continue;Relayer(p,l+1);}
  }
  private CASPart Relayer(CASPart p,uint layer){string preset=B.GetDesignPresetString(p);B.RemovePart(p);CASPart q=p;OutfitUtils.SetCASPartLayer(ref q,layer);B.AddPart(q);if(!string.IsNullOrEmpty(preset))OutfitUtils.ApplyPresetStringToPart(B,q,preset);return q;}
  internal CASPart CopyLayer(CASPart part){if(part.BodyType!=BodyTypes.PeltLayer)return part;return AddLayer(part,B.GetDesignPresetString(part),part);}
  internal void RemoveLayer(CASPart part){if(part.BodyType!=BodyTypes.PeltLayer)return;B.RemovePart(part);Commit(true);}
  // Native drag-to-reorder, as one step up or down (MovePeltLayerOperation swaps layer numbers).
  internal CASPart MoveLayer(CASPart part,int direction)
  {
   if(part.BodyType!=BodyTypes.PeltLayer)return part;List<CASPart> layers=Layers();layers.RemoveAll(delegate(CASPart p){return p.BodyType!=BodyTypes.PeltLayer;});
   int i=layers.FindIndex(delegate(CASPart p){return p.Key==part.Key;}),j=i+direction;if(i<0||j<0||j>=layers.Count)return part;
   uint a=OutfitUtils.GetCASPartLayer(layers[i]),b=OutfitUtils.GetCASPartLayer(layers[j]);if(a==b)b=direction>0?a+1:Math.Max(0,(int)a-1)>0?a-1:0;
   CASPart other=Relayer(layers[j],uint.MaxValue-1);CASPart moved=Relayer(layers[i],b);Relayer(other,a);Commit(true);return moved;
  }
  // Replace the selected layer's marking, keeping its colours (CAPCCMAdvanced.InjectCoatColors).
  internal CASPart ChangeLayer(CASPart layer,CASPart marking)
  {
   if(layer.BodyType!=BodyTypes.PeltLayer)return AddLayer(marking,null,layer);uint at=OutfitUtils.GetCASPartLayer(layer);Color[] keep=Colors(layer);float opacity=Opacity(layer);
   B.RemovePart(layer);CASPart part=new CASPart(OutfitUtils.BaseKeyFromResourceKey(marking.Key));OutfitUtils.SetCASPartLayer(ref part,at);string preset=DefaultPreset(part);
   if(!B.AddPart(part))throw new InvalidOperationException("No se pudo cambiar la capa.");if(!string.IsNullOrEmpty(preset))OutfitUtils.ApplyPresetStringToPart(B,part,preset);
   KeyValuePair<string,Dictionary<string,Complate>> e=Entry(part);Complate c=Main(e);if(c!=null){for(int i=0;i<keep.Length;i++){Complate.Variable v=c.FindVariable("Color"+(i+1));if(v!=null)v.Value=ColorText(keep[i]);}Complate.Variable o=c.FindVariable("Opacity");if(o!=null)o.Value=Safe(opacity);Put(part,e);}
   Commit(true);return part;
  }
  // ---------- fur (CAPFurShapes / CCM advanced blends, density, curls)
  internal List<FacialBlend> FurShapes()
  {
   List<FacialBlend> list=new List<FacialBlend>();if(Species==CASAgeGenderFlags.Horse)return list;CASAgeGenderFlags flags=Species|(Age==CASAgeGenderFlags.Elder?CASAgeGenderFlags.Adult:Age);
   foreach(ResourceKey k in new KeySearch(FurBlendType)){FacialBlend f=new FacialBlend(k);if(f.SupportsAgeGenderSpecies(flags)&&f.Name!="deltaOld")list.Add(f);}
   return list;
  }
  internal float Blend(ResourceKey key){return B.GetFacialBlend(key);}
  internal void SetFurShape(ResourceKey chosen){foreach(FacialBlend f in FurShapes()){ResourceKey k=f.GetKey();if(k==chosen)B.SetFacialBlend(k,MaxFurLength);else if(B.GetFacialBlend(k)!=0f)B.SetFacialBlend(k,0f);}Commit(true);}
  // Advanced blends: each fur shape amount, and the total (all scaled together, as RequestSetFurBlendValues).
  internal void SetFurAmount(ResourceKey key,float amount,bool final){B.SetFacialBlend(key,Math.Max(0,Math.Min(MaxFurLength,amount)));Commit(final);}
  // CAPCCMAdvanced fur blend items: each shape is a share of the total length; moving one share rescales the others.
  internal float FurShare(ResourceKey key){float t=FurTotal();return t<=0f?0f:B.GetFacialBlend(key)/t;}
  internal void SetFurShare(ResourceKey key,float share,bool final)
  {
   List<FacialBlend> shapes=FurShapes();float total=FurTotal();if(total<=0f)total=MaxFurLength;share=Math.Max(0,Math.Min(1,share));float others=0f;
   foreach(FacialBlend f in shapes){ResourceKey k=f.GetKey();if(k!=key)others+=B.GetFacialBlend(k);}float rest=total*(1f-share);
   foreach(FacialBlend f in shapes){ResourceKey k=f.GetKey();if(k==key)B.SetFacialBlend(k,total*share);else{float v=B.GetFacialBlend(k);if(v!=0f||others<=0f)B.SetFacialBlend(k,others<=0f?0f:v/others*rest);}}
   Commit(final);
  }
  internal float FurTotal(){float t=0;foreach(FacialBlend f in FurShapes())t+=B.GetFacialBlend(f.GetKey());return t;}
  internal void SetFurTotal(float total,bool final)
  {
   List<FacialBlend> shapes=FurShapes();float now=0;foreach(FacialBlend f in shapes)now+=B.GetFacialBlend(f.GetKey());
   if(now<=0f){if(shapes.Count>0)B.SetFacialBlend(shapes[0].GetKey(),Math.Min(MaxFurLength,total));}
   else{float k=total/now;foreach(FacialBlend f in shapes){float v=B.GetFacialBlend(f.GetKey());if(v!=0f)B.SetFacialBlend(f.GetKey(),Math.Min(MaxFurLength,v*k));}}
   Commit(final);
  }
  internal const float MinCurls=0f,MaxCurls=3f,MinCurlSize=0f,MaxCurlSize=1.5f;
  internal float NumCurls{get{return B.NumCurls;}}internal float CurlSize{get{return B.CurlPixelRadius;}}
  internal void SetNumCurls(float v,bool final){B.NumCurls=Math.Max(MinCurls,Math.Min(MaxCurls,v));Commit(final);}
  internal void SetCurlSize(float v,bool final){B.CurlPixelRadius=Math.Max(MinCurlSize,Math.Min(MaxCurlSize,v));Commit(final);}
  // Fur density: CAPCCMAdvanced's fur maps from fine to coarse.
  internal static readonly string[] FurMapNames={"adBody_fur_fine","adBody_fur_medFine","adBody_fur_med","adBody_fur_medCoarse","adBody_fur_coarse"};
  internal int FurMapIndex(){ResourceKey now=B.FurMap;for(int i=0;i<FurMapNames.Length;i++)if(FurMapKey(i)==now)return i;return 2;}
  internal static ResourceKey FurMapKey(int i){return ResourceKey.CreateTextureKey(FurMapNames[i],ResourceUtils.ProductVersionToGroupId(ProductVersion.EP5));}
  internal void SetFurMap(int i,bool final){i=Math.Max(0,Math.Min(FurMapNames.Length-1,i));ResourceKey k=FurMapKey(i);if(World.ResourceExists(k))B.FurMap=k;Commit(final);}
  // ---------- shape (CAPFaceBody presets, CAPFBDAdvanced sliders), eyes, ears, nose
  internal ArrayList Presets(FacialBlend.PresetFacialRegions region){ArrayList list=OutfitUtils.GetPresetBlendsForRegion(region,Species);return list??new ArrayList();}
  internal void ApplyPreset(CompoundBlend preset,float amount)
  {
   if(Dogs&&(preset.Name??"").ToLower().Contains("earsup")!=UpEars()&&((preset.Name??"").ToLower().Contains("earsup")||(preset.Name??"").ToLower().Contains("earsdown")))SwitchEars((preset.Name??"").ToLower().Contains("earsup"));
   foreach(CompoundBlend.BlendInfo b in preset.Blends)B.SetFacialBlend(b.key,b.amount*amount);Commit(true);
  }
  internal bool UpEars(){List<CASPart> l=B.GetWornParts(BodyTypes.PetEars);if(l.Count==0)return true;ulong id=l[0].Key.InstanceId;return id==ResourceUtils.HashString64(Species==CASAgeGenderFlags.Dog?"adEarsUp":"alEarsUp")||id==ResourceUtils.HashString64(Species==CASAgeGenderFlags.Dog?"cdEarsUp":"clEarsUp");}
  private void SwitchEars(bool up){string name=(Species==CASAgeGenderFlags.Dog?"ad":"al")+(up?"EarsUp":"EarsDown");CASPart part=new CASPart(new ResourceKey(ResourceUtils.HashString64(name),0x034aeecb,ResourceUtils.ProductVersionToGroupId(ProductVersion.EP5)));B.RemoveParts(BodyTypes.PetEars);B.AddPart(part);string preset=DefaultPreset(part);if(!string.IsNullOrEmpty(preset))OutfitUtils.ApplyPresetStringToPart(B,part,preset);}
  internal sealed class Slider{internal string Name;internal FacialBlend Blend1,Blend2;internal bool Bidirectional;internal int Sort;}
  private static List<BlendUnit> sUnits;
  // CASFacialBlendPanel.PopulateSliderGrid: the blend units of a region and species category (dogs: ears depend on the ear part).
  internal List<Slider> Sliders(FacialBlendRegions region)
  {
   if(sUnits==null){sUnits=new List<BlendUnit>();foreach(ResourceKey k in new KeySearch(BlendUnitType))sUnits.Add(new BlendUnit(k));sUnits.Sort(new BlendUnitComparer());}
   if(region==FacialBlendRegions.Ears&&Dogs&&!UpEars())region=FacialBlendRegions.EarsAlt;
   FacialBlendCategories category=Species==CASAgeGenderFlags.Cat?FacialBlendCategories.Cat:Species==CASAgeGenderFlags.LittleDog?FacialBlendCategories.LittleDog:FacialBlendCategories.Dog;
   List<Slider> result=new List<Slider>();
   foreach(FacialBlendCategories c in new FacialBlendCategories[]{category,FacialBlendCategories.PetCommon})foreach(BlendUnit u in sUnits){if(u.Region!=region||u.Category!=c)continue;
    Slider s=new Slider{Name=StringTable.GetLocalizedString(u.LocalizationKey),Bidirectional=u.Bidirectional,Sort=u.SortIndex};ResourceKey[] keys=u.FacialBlendResourceKeys;
    if(keys!=null&&keys.Length>=1&&keys[0].InstanceId!=0)s.Blend1=new FacialBlend(keys[0]);if(keys!=null&&keys.Length>=2&&keys[1].InstanceId!=0)s.Blend2=new FacialBlend(keys[1]);if(s.Blend1!=null)result.Add(s);}
   return result;
  }
  internal float Value(Slider s){float a=B.GetFacialBlend(s.Blend1.GetKey()),b=s.Blend2==null?0f:B.GetFacialBlend(s.Blend2.GetKey());return s.Blend2!=null&&b>0f?-b:a;}
  internal void SetValue(Slider s,float value,bool final)
  {
   if(s.Blend2==null)B.SetFacialBlend(s.Blend1.GetKey(),value);
   else if(value>=0f){B.SetFacialBlend(s.Blend2.GetKey(),0f);B.SetFacialBlend(s.Blend1.GetKey(),value);}
   else{B.SetFacialBlend(s.Blend1.GetKey(),0f);B.SetFacialBlend(s.Blend2.GetKey(),-value);}
   Commit(final);
  }
  // Parts of a body type that fit this animal (PartSearch + OutfitUtils.PartMatchesSim, as CASLogic.RandomizePet).
  internal List<CASPart> Parts(BodyTypes type){List<CASPart> list=new List<CASPart>();uint categories=type==(BodyTypes)51?(uint)OutfitCategories.Everyday:(uint)OutfitCategories.Naked;foreach(CASPart p in new PartSearch())if(p.BodyType==type&&(p.CategoryFlags&0x1000000)==0&&OutfitUtils.PartMatchesSim(B,categories,p))list.Add(p);return list;}
  internal CASPart Worn(BodyTypes type){List<CASPart> l=B.GetWornParts(type);return l.Count==0?new CASPart():l[0];}
  internal void SetPart(CASPart part,string preset){B.RemoveParts(part.BodyType);if(!B.AddPart(part))throw new InvalidOperationException("No se pudo poner la pieza.");if(string.IsNullOrEmpty(preset))preset=DefaultPreset(part);if(!string.IsNullOrEmpty(preset))OutfitUtils.ApplyPresetStringToPart(B,part,preset);Commit(true);}
  internal void RemoveParts(BodyTypes type){B.RemoveParts(type);Commit(true);}
  internal void SetPreset(CASPart part,string preset,bool final){OutfitUtils.ApplyPresetStringToPart(B,part,preset);Commit(final);}
  internal static bool UniformEyes(CASPart part,CASAgeGenderFlags species){string n=species==CASAgeGenderFlags.Dog?"adBodyEyeColor4same":species==CASAgeGenderFlags.LittleDog?"alBodyEyeColor4same":species==CASAgeGenderFlags.Cat?"acBodyEyeColor4same":"ahBodyEyeColor4same";return part.Key.InstanceId==ResourceUtils.HashString64(n);}
  internal Color[] EyeColors(){CASPart eye=Worn(BodyTypes.EyeColor);if(!Valid(eye))return new Color[0];return CAPEyeUtils.ExtractColorsFromPreset(Entry(eye));}
  internal void SetEyeColors(Color[] colors,bool final){CASPart eye=Worn(BodyTypes.EyeColor);if(!Valid(eye))return;KeyValuePair<string,Dictionary<string,Complate>> e=Entry(eye);if(e.Value==null||!e.Value.ContainsKey("CasOverlayMultiTintable"))return;CAPEyeUtils.InjectColorToPreset(colors,e);OutfitUtils.ApplyPresetStringToPart(B,eye,OutfitUtils.GetPresetStringFromPresetEntry(e));Commit(final);}
  // Nose colour: CAPSnout's skin tone slider (index on the pet skin ramp).
  internal float NoseColor{get{return B.SkinToneIndex;}}
  internal void SetNoseColor(float value,bool final){B.SkinToneIndex=Math.Max(0,Math.Min(1,value));Commit(final);}
  // ---------- randomise (CAPPetSheet dice)
  internal string RandomizeAll()
  {
   string breedKey=CASLogic.RandomizePet(B,Base.Pet,new Random());Fix();
   Traits=RandomTraits();Commit(true);return breedKey;
  }
  internal void RandomizeShape()
  {
   foreach(FacialBlend.PresetFacialRegions r in new FacialBlend.PresetFacialRegions[]{FacialBlend.PresetFacialRegions.PetHead,FacialBlend.PresetFacialRegions.PetBody,FacialBlend.PresetFacialRegions.PetEyes,FacialBlend.PresetFacialRegions.PetEars,FacialBlend.PresetFacialRegions.PetSnout}){
    ArrayList list=Presets(r);if(list.Count==0)continue;CompoundBlend c=list[RandomUtil.GetInt(list.Count-1)]as CompoundBlend;if(c==null)continue;foreach(CompoundBlend.BlendInfo b in c.Blends)B.SetFacialBlend(b.key,b.amount);}
   List<CASPart> eyes=Parts(BodyTypes.EyeColor);if(eyes.Count>0){CASPart e=eyes[RandomUtil.GetInt(eyes.Count-1)];uint n=CASUtils.PartDataNumPresets(e.Key);B.RemoveParts(BodyTypes.EyeColor);B.AddPart(e);if(n>0)OutfitUtils.ApplyPresetStringToPart(B,e,CASUtils.PartDataGetPreset(e.Key,(uint)RandomUtil.GetInt((int)n-1)));}
   if(B.GetWornParts(BodyTypes.PetEars).Count>0){List<CASPart> ears=Parts(BodyTypes.PetEars);if(ears.Count>0){CASPart e=ears[RandomUtil.GetInt(ears.Count-1)];B.RemoveParts(BodyTypes.PetEars);B.AddPart(e);string p=DefaultPreset(e);if(!string.IsNullOrEmpty(p))OutfitUtils.ApplyPresetStringToPart(B,e,p);}}
   Commit(true);
  }
  internal void RandomizeCoat(){List<SimOutfit> coats=Coats(false);if(coats.Count==0)return;CASLogic.ExecuteSetCoat(B,coats[RandomUtil.GetInt(coats.Count-1)],false);Commit(true);}
  // ---------- personality (CAPCharacter)
  internal const int MaxTraits=3;
  internal CASAGSAvailabilityFlags TraitFlags{get{return CASUtils.CASAGSAvailabilityFlagsFromCASAgeGenderFlags(Age|Species);}}
  internal List<ITraitEntryInfo> PossibleTraits(){List<ITraitEntryInfo> list=new List<ITraitEntryInfo>();foreach(Trait t in TraitManager.GetDictionaryTraits)if(t.IsVisible&&t.TraitValidForAgeSpecies(TraitFlags))list.Add(t);return list;}
  internal List<ulong> RandomTraits()
  {
   TraitManager manager=new TraitManager();List<Trait> pool=new List<Trait>(TraitManager.GetDictionaryTraits);int count=0;
   while(count<MaxTraits&&pool.Count>0){Trait t=RandomUtil.GetRandomObjectFromList(pool);if(t.IsVisible&&t.TraitValidForAgeSpecies(TraitFlags)&&manager.AddElement((TraitNames)t.TraitGuid))count++;pool.Remove(t);}
   List<ulong> result=new List<ulong>();foreach(Trait t in manager.List)result.Add(t.TraitGuid);return result;
  }
  internal void SetTraits(List<ulong> traits){Traits=new List<ulong>(traits);Record();}
  internal void SetPitch(float pitch){Pitch=Math.Max(0,Math.Min(1,pitch));Record();}
  internal string VoiceName{get{return Species==CASAgeGenderFlags.Cat?"vo_cas_playera_ra":Species==CASAgeGenderFlags.LittleDog?"vo_cas_playera_sa":"vo_cas_playera_da";}}
  private uint mVoice;
  internal void PlayVoice(){if(mVoice!=0)Audio.StopSound(mVoice);mVoice=Audio.CreateSound(VoiceName);Audio.SetSoundProperty(mVoice,1218197346u,Age==CASAgeGenderFlags.Elder?6f:5f);Audio.SetSoundProperty(mVoice,2006605812u,Pitch);Audio.StartSoundById(mVoice);}
  internal void RandomName(){bool male=Gender==CASAgeGenderFlags.Male;First=SimUtils.GetRandomPetName(male,Species,true);Last=SimUtils.GetRandomFamilyName(GameUtils.GetCurrentWorld());}
 }
}
