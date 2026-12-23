using System;
using System.Collections.Generic;
using System.Xml;
using Sims3.Metadata;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.PetSystems;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
 // Transient modal choices. Only the resulting generated SimDescription is
 // transferred to a buyer; there is no reference to the live CAS singleton.
 public sealed class PetCoatLayer
 {
  public CASPart Part;public string Preset;public uint Color=0xffb0a090;public float Opacity=1;public bool Tint;
  public PetCoatLayer Copy(){return new PetCoatLayer{Part=Part,Preset=Preset,Color=Color,Opacity=Opacity,Tint=Tint};}
 }
 public sealed class PetMorphChoice
 {public ResourceKey Key;public string Name;public uint Region;}
 public sealed class PetCustomization
 {
  public bool TintBase,ReplaceLayers;public uint BaseColor=0xffb0a090;public SimOutfit Template;
  public List<PetCoatLayer> Layers=new List<PetCoatLayer>();
  public Dictionary<ResourceKey,float> Blends=new Dictionary<ResourceKey,float>();
  public int[] Personality=new int[]{1,1,1,1,1};public int Zodiac=-1,FurStyle=-1;
  public PetCustomization Copy(){PetCustomization value=new PetCustomization{TintBase=TintBase,ReplaceLayers=ReplaceLayers,BaseColor=BaseColor,Template=Template,Zodiac=Zodiac,FurStyle=FurStyle,Personality=Personality==null?null:(int[])Personality.Clone()};foreach(PetCoatLayer layer in Layers)if(layer!=null)value.Layers.Add(layer.Copy());foreach(KeyValuePair<ResourceKey,float> blend in Blends)value.Blends.Add(blend.Key,blend.Value);return value;}
 }
 public sealed class PetBreed
 {
  public CASAgeGenderFlags Species;
  public string OutfitName,LocalizationKey;
  public string Name{get{return Localization.LocalizeString(LocalizationKey);}}
 }
 [Persistable]
 public sealed class PetOwnershipData
 {
  public SimDescription Pet;
  public ulong PetId,HoldingHouseholdId,BuyerHouseholdId;
  public int World;
  public bool Generated,OriginalAgingEnabled,Moved,Committed,AdoptionNotified;
 }
 // New generated animals only. Never accepts an arbitrary town/family pet as
 // inventory, and never opens CAS or touches the world's adoption pools.
 public static class PetOwnership
 {
  public static bool SpeciesAllowed(CASAgeGenderFlags species)
  {return species==CASAgeGenderFlags.Cat||species==CASAgeGenderFlags.Dog||species==CASAgeGenderFlags.LittleDog;}
  public static bool SettingsAllowed(CASAgeGenderFlags species,CASAgeGenderFlags age,CASAgeGenderFlags gender)
  {return SpeciesAllowed(species)&&(age==CASAgeGenderFlags.Child||age==CASAgeGenderFlags.Adult||age==CASAgeGenderFlags.Elder)&&(gender==CASAgeGenderFlags.Male||gender==CASAgeGenderFlags.Female);}
  public static List<PetBreed> Breeds(CASAgeGenderFlags species)
  {
   List<PetBreed> result=new List<PetBreed>();if(!SpeciesAllowed(species)||!GameUtils.IsInstalled(ProductVersion.EP5))return result;
   // Same resource/keys and existence checks as CASLogic.LoadPetBreedsXML.
   // Do not initialize Responder.CASModel or switch the live world into CAS.
   using(XmlReader reader=Simulator.ReadXml("CAPPetBreeds")){
    if(reader==null)return result;CASAgeGenderFlags current=CASAgeGenderFlags.None;
    while(reader.Read())if(reader.NodeType==XmlNodeType.Element){
     if(reader.Name=="Species"){string kind=reader.GetAttribute("type");try{current=(CASAgeGenderFlags)Enum.Parse(typeof(CASAgeGenderFlags),kind,true);}catch(ArgumentException){current=CASAgeGenderFlags.None;}}
     else if(reader.Name=="Breed"&&current==species){string outfit=reader.GetAttribute("outfitName"),key=reader.GetAttribute("localizationID");
      if(string.IsNullOrEmpty(outfit)||string.IsNullOrEmpty(key)||(outfit=="breedahDelta"||outfit=="breedacDelta"||outfit=="breedadDelta"||outfit=="breedalDelta"))continue;
      if(World.ResourceExists(ResourceKey.CreateOutfitKeyFromProductVersion(outfit,ProductVersion.EP5)))result.Add(new PetBreed{Species=species,OutfitName=outfit,LocalizationKey=key});
     }
    }
   }
   return result;
  }
  public static PetOwnershipData Create(CASAgeGenderFlags species,CASAgeGenderFlags age,CASAgeGenderFlags gender,PetBreed breed)
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress||!GameUtils.IsInstalled(ProductVersion.EP5)||!SettingsAllowed(species,age,gender)||breed!=null&&breed.Species!=species)return null;
   int generation=Bootstrap.Generation,world=(int)GameUtils.GetCurrentWorld();SimDescription pet=null;PetOwnershipData data=null;
   try{
    if(breed!=null){ResourceKey key=ResourceKey.CreateOutfitKeyFromProductVersion(breed.OutfitName,ProductVersion.EP5);if(!World.ResourceExists(key))return null;pet=GeneticsPet.MakePet(age,gender,species,key);}
    else pet=GeneticsPet.MakeRandomPet(age,gender,species);
    // Native outfit building can yield. Revalidate before adding to any world household.
    if(pet==null)return null;
    if(pet.Household!=null||pet.CreatedSim!=null)return null;
    if(generation!=Bootstrap.Generation||!Bootstrap.Ready||ModRemoval.InProgress||world!=(int)GameUtils.GetCurrentWorld()){pet.Dispose();return null;}
    data=new PetOwnershipData{Pet=pet,PetId=pet.SimDescriptionId,Generated=true,World=world,OriginalAgingEnabled=pet.AgingEnabled};
    Household.CreateNpcHousehold();Household holding=Household.NpcHousehold;data.HoldingHouseholdId=holding.HouseholdId;holding.Add(pet);
    if(pet.Household!=holding)throw new InvalidOperationException("Generated pet did not enter its holding household.");
    pet.AgingEnabled=false;GeneticsPet.AssignRandomTraits(pet);if(breed!=null&&pet.PetManager!=null)pet.PetManager.BreedName=breed.Name;
    Bootstrap.Trace("PET_CREATED; id="+pet.SimDescriptionId+"; species="+species+"; age="+age+"; gender="+gender+"; holding="+data.HoldingHouseholdId);return data;
   }catch(ResetException){if(data!=null)Discard(data);else if(pet!=null&&pet.Household==null&&pet.CreatedSim==null)pet.Dispose();throw;}
   catch{if(data!=null)Discard(data);else if(pet!=null&&pet.Household==null&&pet.CreatedSim==null)pet.Dispose();throw;}
  }
  [Persistable(false)]private static long CustomSerial;
  [Persistable(false)]private static readonly Dictionary<CASAgeGenderFlags,List<CASPart>> CoatCatalog=new Dictionary<CASAgeGenderFlags,List<CASPart>>();
  [Persistable(false)]private static readonly Dictionary<CASAgeGenderFlags,List<PetMorphChoice>> MorphCatalog=new Dictionary<CASAgeGenderFlags,List<PetMorphChoice>>();
  private static bool Dogs(CASAgeGenderFlags species){return species==CASAgeGenderFlags.Dog||species==CASAgeGenderFlags.LittleDog;}
  public static List<CASPart> CoatChoices(CASAgeGenderFlags species,CASAgeGenderFlags age,CASAgeGenderFlags gender)
  {
   CASAgeGenderFlags flags=species|age|gender;List<CASPart> choices;
   if(CoatCatalog.TryGetValue(flags,out choices))return new List<CASPart>(choices);
   choices=new List<CASPart>();if(!SettingsAllowed(species,age,gender)||!GameUtils.IsInstalled(ProductVersion.EP5))return choices;
   List<ResourceKey> seen=new List<ResourceKey>();KeySearch keys=new KeySearch(0x034aeecb);
   // GeneticsPet.MakePet runs OutfitUtils.MakeCategoryAppropriate, which swaps any pelt layer
   // without the Everyday category (or not covering the pet's age/gender) for a random one:
   // offer only markings that survive it, so the chosen marking is the one the pet gets.
   foreach(ResourceKey key in keys){CASPart part=new CASPart(key);if(part.BodyType!=BodyTypes.PeltLayer||(part.Species&species)==0||(part.Age&age)!=age||(part.Gender&gender)!=gender||((uint)part.CategoryFlags&(uint)OutfitCategories.Everyday)==0||part.PeltRegion!=eCASPeltLayerRegionFlags.PeltRegionNone&&part.Species!=species&&!(Dogs(species)&&Dogs(part.Species)))continue;ResourceKey canonical=OutfitUtils.BaseKeyFromResourceKey(part.Key);if(!seen.Contains(canonical)){seen.Add(canonical);choices.Add(new CASPart(canonical));}}
   choices.Sort(delegate(CASPart a,CASPart b){int display=a.DisplayIndex.CompareTo(b.DisplayIndex);return display!=0?display:a.Key.InstanceId.CompareTo(b.Key.InstanceId);});CoatCatalog[flags]=choices;return new List<CASPart>(choices);
  }
  public static List<PetMorphChoice> MorphChoices(CASAgeGenderFlags flags,uint regionMask)
  {
   List<PetMorphChoice> all;if(!MorphCatalog.TryGetValue(flags,out all)){
    all=new List<PetMorphChoice>();if(!SpeciesAllowed(flags&CASAgeGenderFlags.SpeciesMask)||!GameUtils.IsInstalled(ProductVersion.EP5))return all;
    KeySearch keys=new KeySearch(0x0358b08a);foreach(ResourceKey key in keys){FacialBlend blend=new FacialBlend(key);if(!blend.SupportsAgeGenderSpecies(flags))continue;uint region=blend.GetRegionFlags();if(region==0)continue;all.Add(new PetMorphChoice{Key=key,Name=blend.Name,Region=region});}
    all.Sort(delegate(PetMorphChoice a,PetMorphChoice b){return String.Compare(a.Name,b.Name,StringComparison.Ordinal);});MorphCatalog[flags]=all;
   }
   List<PetMorphChoice> result=new List<PetMorphChoice>();foreach(PetMorphChoice choice in all)if(regionMask==0||(choice.Region&regionMask)!=0)result.Add(choice);return result;
  }
  // Read an existing breed's actual native layers before changing its layer
  // stack. Without this import, adding one marking would erase its markings.
  public static List<PetCoatLayer> ReadCoatLayers(SimOutfit outfit)
  {
   List<PetCoatLayer> result=new List<PetCoatLayer>();if(outfit==null||!outfit.IsValid)return result;
   foreach(CASPart part in outfit.Parts)if(part.BodyType==BodyTypes.PeltLayer){string preset=outfit.GetPartPreset(part.Key);result.Add(new PetCoatLayer{Part=part,Preset=preset,Opacity=CoatOpacity(preset)});}
   result.Sort(delegate(PetCoatLayer a,PetCoatLayer b){return OutfitUtils.GetCASPartLayer(a.Part).CompareTo(OutfitUtils.GetCASPartLayer(b.Part));});return result;
  }
  public static float CoatOpacity(string preset)
  {if(String.IsNullOrEmpty(preset))return 1;KeyValuePair<string,Dictionary<string,Complate>> entry=OutfitUtils.GetPresetEntryFromPresetString(preset);if(entry.Value!=null)foreach(Complate complate in entry.Value.Values){Complate.Variable opacity=complate.FindVariable("Opacity");float value;if(opacity!=null&&float.TryParse(opacity.Value,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out value))return Math.Max(0,Math.Min(1,value));}return 1;}
  public static string CoatPreset(PetCoatLayer layer)
  {if(layer==null)return null;if(!String.IsNullOrEmpty(layer.Preset))return layer.Preset;ResourceKey key=OutfitUtils.BaseKeyFromResourceKey(layer.Part.Key);return CASUtils.PartDataNumPresets(key)>0?CASUtils.PartDataGetPreset(key,0):null;}
  public static string TintCoatPreset(string preset,uint color,float opacity,bool tint)
  {
   if(String.IsNullOrEmpty(preset))return preset;
   KeyValuePair<string,Dictionary<string,Complate>> entry=OutfitUtils.GetPresetEntryFromPresetString(preset);if(entry.Value==null)return preset;
   string rgb=(((color>>16)&255)/255f).ToString("R",System.Globalization.CultureInfo.InvariantCulture)+","+(((color>>8)&255)/255f).ToString("R",System.Globalization.CultureInfo.InvariantCulture)+","+((color&255)/255f).ToString("R",System.Globalization.CultureInfo.InvariantCulture)+",1";
   string alpha=Math.Max(0,Math.Min(1,opacity)).ToString("R",System.Globalization.CultureInfo.InvariantCulture);
   foreach(Complate complate in entry.Value.Values){bool changed=false;Complate.Variable variable=tint?complate.FindVariable("Color1"):null;if(variable!=null){variable.Value=rgb;changed=true;}variable=complate.FindVariable("Opacity");if(variable!=null){variable.Value=alpha;changed=true;}if(changed)complate.Process();}
   return OutfitUtils.GetPresetStringFromPresetEntry(entry);
  }
  public static void ApplyPersonality(SimDescription pet,PetCustomization settings)
  {
   if(pet==null||settings==null||!SpeciesAllowed(pet.Species)||pet.TraitManager==null)return;
   Sims3.Gameplay.ActorSystems.TraitNames[,] traits=new Sims3.Gameplay.ActorSystems.TraitNames[,]{{Sims3.Gameplay.ActorSystems.TraitNames.GeniusPet,Sims3.Gameplay.ActorSystems.TraitNames.CluelessPet},{Sims3.Gameplay.ActorSystems.TraitNames.HyperPet,Sims3.Gameplay.ActorSystems.TraitNames.LazyPet},{Sims3.Gameplay.ActorSystems.TraitNames.IndependentPet,Sims3.Gameplay.ActorSystems.TraitNames.FriendlyPet},{Sims3.Gameplay.ActorSystems.TraitNames.AggressivePet,Sims3.Gameplay.ActorSystems.TraitNames.SkittishPet},{Sims3.Gameplay.ActorSystems.TraitNames.PiggyPet,Sims3.Gameplay.ActorSystems.TraitNames.NeatPet}};
   if(settings.Personality!=null&&settings.Personality.Length==5)for(int axis=0;axis<5;axis++){pet.TraitManager.RemoveElement(traits[axis,0]);pet.TraitManager.RemoveElement(traits[axis,1]);int value=settings.Personality[axis];if(value==0||value==2)pet.TraitManager.AddElement(traits[axis,value==0?0:1]);}
   if(settings.Zodiac>=0&&settings.Zodiac<12)pet.Zodiac=(Sims3.SimIFace.CAS.Zodiac)settings.Zodiac;
  }
  // The five TS2 buttons select fur SHAPES, not marking categories. Their
  // closest native TS3 profiles use the same shape resources and builder
  // channels as CAPFurShapes/CAPCCMAdvanced, without touching live CAS.
  private static readonly ulong[][] FurStyleShapes=new ulong[][]{
   new ulong[]{0x3593DE2F826FD4CDUL}, // Short
   new ulong[]{0xF92F4A45D6B23F80UL,0x081E26D4E1982C70UL,0xF1FABD399324E0FEUL}, // Havanese/Terrier/Schnauzer
   new ulong[]{0x74B34BD8CC3BAA23UL,0xD0668A7EC6417873UL,0xADD8A6DA4D2377C8UL,0xA78E02437415325DUL}, // LongCombed/Long/GoldenRetriever/Collie
   new ulong[]{0xEC24429BA740F734UL,0xB62A1C5131A75B7DUL,0x494FAAB0D05D53DDUL,0x9D6DEABA42F63CC9UL}, // Fluff/Samoyed/ChowChow/Pomeranian
   new ulong[]{0x71353C9A6661CD16UL,0xBD5E989C782CE16CUL,0xE647A993E62BD1DDUL}}; // Poodle/Bichon/KerryBlue
  [Persistable(false)]private static readonly Dictionary<CASAgeGenderFlags,List<ResourceKey>> FurShapeCatalog=new Dictionary<CASAgeGenderFlags,List<ResourceKey>>();
  private static List<ResourceKey> SupportedFurShapes(CASAgeGenderFlags species,CASAgeGenderFlags age)
  {
   List<ResourceKey> result=new List<ResourceKey>();if(!SpeciesAllowed(species)||!GameUtils.IsInstalled(ProductVersion.EP5))return result;
   // Native FurBlendFitsSpecies treats elder fur as adult.
   CASAgeGenderFlags flags=species|(age==CASAgeGenderFlags.Elder?CASAgeGenderFlags.Adult:age);
   List<ResourceKey> cached;if(FurShapeCatalog.TryGetValue(flags,out cached))return cached;
   KeySearch keys=new KeySearch(0x93d84841);foreach(ResourceKey key in keys)if(key.InstanceId!=0xF00C03E0A5390E48UL&&new FacialBlend(key).SupportsAgeGenderSpecies(flags))result.Add(key);
   FurShapeCatalog[flags]=result;return result;
  }
  private static ResourceKey FurShapeForStyle(List<ResourceKey> shapes,int style)
  {if(style<0||style>=FurStyleShapes.Length)return ResourceKey.kInvalidResourceKey;foreach(ulong instance in FurStyleShapes[style])foreach(ResourceKey key in shapes)if(key.InstanceId==instance)return key;return ResourceKey.kInvalidResourceKey;}
  public static bool FurStyleAvailable(CASAgeGenderFlags species,CASAgeGenderFlags age,CASAgeGenderFlags gender,int style)
  {if(species==CASAgeGenderFlags.Cat&&(style==1||style==4))return false;return FurShapeForStyle(SupportedFurShapes(species,age),style)!=ResourceKey.kInvalidResourceKey;}
  private static bool ApplyFurStyle(SimBuilder builder,CASAgeGenderFlags species,CASAgeGenderFlags age,int style)
  {
   if(style<0)return true;if(species==CASAgeGenderFlags.Cat&&(style==1||style==4))return false;
   List<ResourceKey> shapes=SupportedFurShapes(species,age);ResourceKey chosen=FurShapeForStyle(shapes,style);if(chosen==ResourceKey.kInvalidResourceKey)return false;
   foreach(ResourceKey shape in shapes)builder.SetFacialBlend(shape,shape==chosen?1.5f:0f);
   string[] maps=new string[]{"adBody_fur_fine","adBody_fur_medCoarse","adBody_fur_medFine","adBody_fur_coarse","adBody_fur_med"};
   ResourceKey furMap=ResourceKey.CreateTextureKey(maps[style],ResourceUtils.ProductVersionToGroupId(ProductVersion.EP5));if(World.ResourceExists(furMap))builder.FurMap=furMap;
   builder.NumCurls=style==4?2.5f:0f;builder.CurlPixelRadius=style==4?1f:0f;return true;
  }
  // 0.40.0: the bought animal from the purchase window's last outfit (PetDesigner), held like BuildCandidate's.
  public static PetOwnershipData FromOutfit(CASAgeGenderFlags species,CASAgeGenderFlags age,CASAgeGenderFlags gender,PetBreed breed,ResourceKey key)
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress||!GameUtils.IsInstalled(ProductVersion.EP5)||!SettingsAllowed(species,age,gender)||key==ResourceKey.kInvalidResourceKey)return null;
   int generation=Bootstrap.Generation,world=(int)GameUtils.GetCurrentWorld();SimDescription built=null;PetOwnershipData result=null;
   try{
    built=GeneticsPet.MakePet(age,gender,species,key);if(built==null)return null;
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||world!=(int)GameUtils.GetCurrentWorld()||ModRemoval.InProgress)return null;
    if(built.Household!=null||built.CreatedSim!=null)throw new InvalidOperationException("Customized animal is already resident.");
    result=new PetOwnershipData{Pet=built,PetId=built.SimDescriptionId,Generated=true,World=world,OriginalAgingEnabled=built.AgingEnabled};built=null;Household.CreateNpcHousehold();Household holding=Household.NpcHousehold;result.HoldingHouseholdId=holding.HouseholdId;holding.Add(result.Pet);if(!IsHeld(result))throw new InvalidOperationException("Customized pet did not enter its holding household.");result.Pet.AgingEnabled=false;
    if(breed!=null&&result.Pet.PetManager!=null)result.Pet.PetManager.BreedName=breed.Name;Bootstrap.Trace("PET_DESIGNED; id="+result.Pet.SimDescriptionId+"; species="+species+"; age="+age+"; gender="+gender);return result;
   }catch{if(result!=null){SimDescription pending=result.Pet;Discard(result);if(result.Generated&&pending!=null&&pending.Household==null&&pending.CreatedSim==null){pending.Dispose();result.Pet=null;result.Generated=false;}}result=null;throw;}
   finally{if(built!=null&&built.Household==null&&built.CreatedSim==null)built.Dispose();}
  }
  public static PetOwnershipData BuildCandidate(CASAgeGenderFlags species,CASAgeGenderFlags age,CASAgeGenderFlags gender,PetBreed breed,PetCustomization state)
  {return BuildCandidate(species,age,gender,breed,state,null);}
  // 0.38.6: an edit of an existing template recomposes from the dialog's current held
  // candidate (same species/age/sex) instead of making a throwaway breed pet first.
  // The full SetOutfit mask never reads the description (no hair-colour pass).
  public static PetOwnershipData BuildCandidate(CASAgeGenderFlags species,CASAgeGenderFlags age,CASAgeGenderFlags gender,PetBreed breed,PetCustomization state,SimDescription basis)
  {
   if(state==null)return Create(species,age,gender,breed);PetCustomization settings=state.Copy();
   PetOwnershipData original=null,result=null;SimDescription built=null;SimOutfit cached=null;int generation=Bootstrap.Generation,world=(int)GameUtils.GetCurrentWorld();
   try{
    CASAgeGenderFlags requested=species|age|gender;const CASAgeGenderFlags Identity=CASAgeGenderFlags.SpeciesMask|CASAgeGenderFlags.AgeMask|CASAgeGenderFlags.GenderMask;
    bool reuse=settings.Template!=null&&basis!=null&&basis.Household!=null&&basis.Household==Household.NpcHousehold&&basis.CreatedSim==null&&(basis.AgeGenderSpecies&Identity)==requested;
    if(!reuse){original=Create(species,age,gender,breed);if(original==null)return null;}
    if(!reuse&&settings.Template==null&&!settings.TintBase&&!settings.ReplaceLayers&&settings.Blends.Count==0&&settings.FurStyle<0){ApplyPersonality(original.Pet,settings);result=original;return result;}
    SimOutfit source=settings.Template??original.Pet.GetOutfit(OutfitCategories.Everyday,0);if(source==null||!source.IsValid)return null;if(settings.Template!=null&&(source.AgeGenderSpecies&Identity)!=requested)return null;
    using(SimBuilder builder=new SimBuilder()){
     builder.Age=age;builder.Gender=gender;builder.Species=species;builder.TextureSize=1024;builder.UseCompression=true;OutfitUtils.SetOutfit(builder,source,reuse?basis:original.Pet);builder.Age=age;builder.Gender=gender;builder.Species=species;
     if(settings.TintBase)foreach(CASPart part in builder.GetWornParts(BodyTypes.BasePeltLayer))OutfitUtils.ApplyPresetStringToPart(builder,part,TintCoatPreset(builder.GetDesignPresetString(part),settings.BaseColor,1,true));
     if(settings.ReplaceLayers){builder.RemoveParts(BodyTypes.PeltLayer);uint order=0;foreach(PetCoatLayer layer in settings.Layers){CASPart part=layer.Part;if(part.BodyType!=BodyTypes.PeltLayer||(part.Species&species)==0||(part.Age&age)==0||(part.Gender&gender)==0)continue;OutfitUtils.SetCASPartLayer(ref part,order++);if(!builder.AddPart(part))throw new InvalidOperationException("Native pet marking could not be added.");string preset=CoatPreset(layer);if(String.IsNullOrEmpty(preset))preset=builder.GetDesignPresetString(part);OutfitUtils.ApplyPresetStringToPart(builder,part,TintCoatPreset(preset,layer.Color,layer.Opacity,layer.Tint));}}
     if(!ApplyFurStyle(builder,species,age,settings.FurStyle))return null;
     foreach(KeyValuePair<ResourceKey,float> blend in settings.Blends){FacialBlend shape=new FacialBlend(blend.Key);if(shape.SupportsAgeGenderSpecies(species|age|gender))builder.SetFacialBlend(blend.Key,Math.Max(0,Math.Min(1,blend.Value)));}
     ResourceKey key=builder.CacheOutfit("ElanvrOFBPetCustom_"+generation+"_"+(++CustomSerial)+"_"+Simulator.TicksElapsed());if(key==ResourceKey.kInvalidResourceKey||key.InstanceId==0)return null;cached=new SimOutfit(key);
     if(!cached.IsValid||!Bootstrap.Ready||generation!=Bootstrap.Generation||world!=(int)GameUtils.GetCurrentWorld()||(reuse?basis.Household!=Household.NpcHousehold:!IsHeld(original)))return null;
     // MakePet copies the temporary cached outfit into a different builder and
     // caches all resident pet categories before returning (native lines621+).
     built=GeneticsPet.MakePet(age,gender,species,key);
    }
    if(built==null)return null;
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||world!=(int)GameUtils.GetCurrentWorld()||ModRemoval.InProgress)return null;
    if(built.Household!=null||built.CreatedSim!=null)throw new InvalidOperationException("Customized animal is already resident.");
    result=new PetOwnershipData{Pet=built,PetId=built.SimDescriptionId,Generated=true,World=world,OriginalAgingEnabled=built.AgingEnabled};built=null;Household.CreateNpcHousehold();Household holding=Household.NpcHousehold;result.HoldingHouseholdId=holding.HouseholdId;holding.Add(result.Pet);if(!IsHeld(result))throw new InvalidOperationException("Customized pet did not enter its holding household.");result.Pet.AgingEnabled=false;
    if(breed!=null&&result.Pet.PetManager!=null)result.Pet.PetManager.BreedName=breed.Name;ApplyPersonality(result.Pet,settings);return result;
   }catch{if(result!=null){SimDescription pending=result.Pet;Discard(result);if(result.Generated&&pending!=null&&pending.Household==null&&pending.CreatedSim==null){pending.Dispose();result.Pet=null;result.Generated=false;}}result=null;throw;}
   finally{if(original!=result)Discard(original);if(built!=null&&built.Household==null&&built.CreatedSim==null)built.Dispose();if(cached!=null)cached.Uncache();}
  }
  public static bool IsHeld(PetOwnershipData data)
  {return data!=null&&data.World==(int)GameUtils.GetCurrentWorld()&&data.Generated&&!data.Committed&&!data.Moved&&data.Pet!=null&&data.Pet.SimDescriptionId==data.PetId&&SpeciesAllowed(data.Pet.Species)&&data.Pet.Household!=null&&data.Pet.Household==Household.NpcHousehold&&data.Pet.Household.HouseholdId==data.HoldingHouseholdId;}
  public static bool CanAccept(Household buyer,CASAgeGenderFlags species,int pendingPurchases)
  {return GameUtils.IsInstalled(ProductVersion.EP5)&&SpeciesAllowed(species)&&buyer!=null&&buyer!=Household.NpcHousehold&&!buyer.IsSpecialHousehold&&buyer.LotHome!=null&&pendingPurchases>=0&&pendingPurchases<6&&buyer.CanAddSpeciesToHousehold(species,pendingPurchases+1,true);}
  public static bool CanTransfer(PetOwnershipData data,Household buyer)
  {return Bootstrap.Ready&&!ModRemoval.InProgress&&data!=null&&data.World==(int)GameUtils.GetCurrentWorld()&&IsHeld(data)&&!data.Pet.IsDead&&buyer!=null&&buyer!=Household.NpcHousehold&&!buyer.IsSpecialHousehold&&buyer.LotHome!=null&&buyer.CanAddSimDescriptionToHousehold(data.Pet,true)&&PetAdoption.CanAddPetInHouse(buyer);}
  // Intended for ITrade.MoveItem. Generation, UI, routing, notifications and
  // Sim instantiation belong before/after Transaction, not in this adapter.
  public static bool Move(PetOwnershipData data,Household buyer)
  {
   if(!CanTransfer(data,buyer))return false;
   SimDescription pet=data.Pet;Household holding=pet.Household;data.BuyerHouseholdId=buyer.HouseholdId;
   holding.RemoveSimKeepHousehold(pet);buyer.Add(pet);
   data.Moved=pet.Household==buyer;if(data.Moved)pet.AgingEnabled=data.OriginalAgingEnabled;
   return data.Moved;
  }
  public static void Undo(PetOwnershipData data)
  {
   if(data==null||!data.Generated||data.Committed||data.Pet==null||data.Pet.SimDescriptionId!=data.PetId)return;
   Household holding=Household.NpcHousehold;if(holding==null||holding.HouseholdId!=data.HoldingHouseholdId||data.World!=(int)GameUtils.GetCurrentWorld())throw new InvalidOperationException("Pet rollback belongs to a different world or holding household.");
   SimDescription pet=data.Pet;Household current=pet.Household;
   if(current!=null&&current!=holding&&current.HouseholdId!=data.BuyerHouseholdId)throw new InvalidOperationException("Pet rollback will not remove an animal from an unrelated household.");
   if(current!=null&&current!=holding)current.RemoveSimKeepHousehold(pet);
   if(pet.Household!=holding)holding.Add(pet);
   if(pet.Household!=holding)throw new InvalidOperationException("Pet rollback could not restore the generated animal.");
   pet.AgingEnabled=false;data.Moved=false;data.BuyerHouseholdId=0;
  }
  // Call only once Receipt.Completed is true. No future cleanup/rollback may
  // destroy or move a pet after ownership has been committed to that buyer.
  public static bool Commit(PetOwnershipData data,Household buyer)
  {if(data==null||!data.Generated||!data.Moved||data.Pet==null||buyer==null||data.Pet.Household!=buyer||data.BuyerHouseholdId!=buyer.HouseholdId)return false;data.Committed=true;return true;}
  // Post-commit only. Root creates/routes the real purchased animal first.
  // Native adoption events invoke third-party listeners; never roll a paid
  // animal back merely because an optional listener/relationship update fails.
  public static bool NotifyAdoption(PetOwnershipData data,Sim buyer)
  {
   if(data==null||!data.Committed||data.AdoptionNotified||data.Pet==null||buyer==null||data.Pet.Household!=buyer.Household||data.Pet.CreatedSim==null)return false;
   data.AdoptionNotified=true;Sim pet=data.Pet.CreatedSim;
   Relationship.CheckAddHumanParentFlagOnAdoption(buyer,pet);return PetAdoption.PetAdoptionEnd(pet,buyer,false);
  }
  public static void Discard(PetOwnershipData data)
  {
   if(!IsHeld(data))return;
   SimDescription pet=data.Pet;Sim actor=pet.CreatedSim;
   if(actor!=null&&!actor.HasBeenDestroyed)actor.Destroy();
   if(pet.Household==Household.NpcHousehold&&pet.Household.HouseholdId==data.HoldingHouseholdId)pet.Household.RemoveSimKeepHousehold(pet);
   if(pet.Household==null){pet.Dispose();data.Pet=null;data.Generated=false;}
  }
 }
}
