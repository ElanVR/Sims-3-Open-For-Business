"""Add a private-builder pet customizer in place, preserving source hardlinks."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
CLASSES=''' // Transient modal choices. Only the resulting generated SimDescription is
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
  public bool TintBase,ReplaceLayers;public uint BaseColor=0xffb0a090;
  public List<PetCoatLayer> Layers=new List<PetCoatLayer>();
  public Dictionary<ResourceKey,float> Blends=new Dictionary<ResourceKey,float>();
  public int[] Personality=new int[]{1,1,1,1,1};public int Zodiac=-1;
  public PetCustomization Copy(){PetCustomization value=new PetCustomization{TintBase=TintBase,ReplaceLayers=ReplaceLayers,BaseColor=BaseColor,Zodiac=Zodiac,Personality=Personality==null?null:(int[])Personality.Clone()};foreach(PetCoatLayer layer in Layers)if(layer!=null)value.Layers.Add(layer.Copy());foreach(KeyValuePair<ResourceKey,float> blend in Blends)value.Blends.Add(blend.Key,blend.Value);return value;}
 }
'''
METHODS='''  [Persistable(false)]private static long CustomSerial;
  [Persistable(false)]private static readonly Dictionary<CASAgeGenderFlags,List<CASPart>> CoatCatalog=new Dictionary<CASAgeGenderFlags,List<CASPart>>();
  [Persistable(false)]private static readonly Dictionary<CASAgeGenderFlags,List<PetMorphChoice>> MorphCatalog=new Dictionary<CASAgeGenderFlags,List<PetMorphChoice>>();
  public static List<CASPart> CoatChoices(CASAgeGenderFlags species,CASAgeGenderFlags age,CASAgeGenderFlags gender)
  {
   CASAgeGenderFlags flags=species|age|gender;List<CASPart> choices;
   if(CoatCatalog.TryGetValue(flags,out choices))return new List<CASPart>(choices);
   choices=new List<CASPart>();if(!SettingsAllowed(species,age,gender)||!GameUtils.IsInstalled(ProductVersion.EP5))return choices;
   HashSet<ResourceKey> seen=new HashSet<ResourceKey>();KeySearch keys=new KeySearch(0x034aeecb);
   foreach(ResourceKey key in keys){CASPart part=new CASPart(key);if(part.BodyType!=BodyTypes.PeltLayer||(part.Species&species)==0||(part.Age&age)==0||(part.Gender&gender)==0)continue;ResourceKey canonical=OutfitUtils.BaseKeyFromResourceKey(part.Key);if(seen.Add(canonical))choices.Add(new CASPart(canonical));}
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
   foreach(CASPart part in outfit.Parts)if(part.BodyType==BodyTypes.PeltLayer)result.Add(new PetCoatLayer{Part=part,Preset=outfit.GetPartPreset(part.Key)});
   result.Sort(delegate(PetCoatLayer a,PetCoatLayer b){return OutfitUtils.GetCASPartLayer(a.Part).CompareTo(OutfitUtils.GetCASPartLayer(b.Part));});return result;
  }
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
   if(settings.Zodiac>=0&&settings.Zodiac<12)pet.Zodiac=(Sims3.Gameplay.CAS.Zodiac)settings.Zodiac;
  }
  public static PetOwnershipData BuildCandidate(CASAgeGenderFlags species,CASAgeGenderFlags age,CASAgeGenderFlags gender,PetBreed breed,PetCustomization state)
  {
   if(state==null)return Create(species,age,gender,breed);PetCustomization settings=state.Copy();
   PetOwnershipData original=null,result=null;SimDescription built=null;SimOutfit cached=null;int generation=Bootstrap.Generation,world=(int)GameUtils.GetCurrentWorld();
   try{
    original=Create(species,age,gender,breed);if(original==null)return null;
    if(!settings.TintBase&&!settings.ReplaceLayers&&settings.Blends.Count==0){ApplyPersonality(original.Pet,settings);result=original;return result;}
    SimOutfit source=original.Pet.GetOutfit(OutfitCategories.Everyday,0);if(source==null||!source.IsValid)return null;
    using(SimBuilder builder=new SimBuilder()){
     builder.Age=age;builder.Gender=gender;builder.Species=species;builder.TextureSize=1024;builder.UseCompression=true;OutfitUtils.SetOutfit(builder,source,original.Pet);
     if(settings.TintBase)foreach(CASPart part in builder.GetWornParts(BodyTypes.BasePeltLayer))OutfitUtils.ApplyPresetStringToPart(builder,part,TintCoatPreset(builder.GetDesignPresetString(part),settings.BaseColor,1,true));
     if(settings.ReplaceLayers){builder.RemoveParts(BodyTypes.PeltLayer);uint order=0;foreach(PetCoatLayer layer in settings.Layers){CASPart part=layer.Part;if(part.BodyType!=BodyTypes.PeltLayer||(part.Species&species)==0||(part.Age&age)==0||(part.Gender&gender)==0)continue;OutfitUtils.SetCASPartLayer(ref part,order++);if(!builder.AddPart(part))throw new InvalidOperationException("Native pet marking could not be added.");string preset=CoatPreset(layer);if(String.IsNullOrEmpty(preset))preset=builder.GetDesignPresetString(part);OutfitUtils.ApplyPresetStringToPart(builder,part,TintCoatPreset(preset,layer.Color,layer.Opacity,layer.Tint));}}
     foreach(KeyValuePair<ResourceKey,float> blend in settings.Blends){FacialBlend shape=new FacialBlend(blend.Key);if(shape.SupportsAgeGenderSpecies(species|age|gender))builder.SetFacialBlend(blend.Key,Math.Max(0,Math.Min(1,blend.Value)));}
     ResourceKey key=builder.CacheOutfit("ElanvrOFBPetCustom_"+generation+"_"+(++CustomSerial)+"_"+Simulator.TicksElapsed());if(key==ResourceKey.kInvalidResourceKey||key.InstanceId==0)return null;cached=new SimOutfit(key);
     if(!cached.IsValid||!Bootstrap.Ready||generation!=Bootstrap.Generation||world!=(int)GameUtils.GetCurrentWorld()||!IsHeld(original))return null;
     // MakePet copies the temporary cached outfit into a different builder and
     // caches all resident pet categories before returning (native lines621+).
     built=GeneticsPet.MakePet(age,gender,species,key);
    }
    if(built==null)return null;
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||world!=(int)GameUtils.GetCurrentWorld()||ModRemoval.InProgress)return null;
    if(built.Household!=null||built.CreatedSim!=null)throw new InvalidOperationException("Customized animal is already resident.");
    result=new PetOwnershipData{Pet=built,PetId=built.SimDescriptionId,Generated=true,World=world,OriginalAgingEnabled=built.AgingEnabled};built=null;Household.CreateNpcHousehold();Household holding=Household.NpcHousehold;result.HoldingHouseholdId=holding.HouseholdId;holding.Add(result.Pet);if(!IsHeld(result))throw new InvalidOperationException("Customized pet did not enter its holding household.");result.Pet.AgingEnabled=false;
    if(breed!=null&&result.Pet.PetManager!=null)result.Pet.PetManager.BreedName=breed.Name;ApplyPersonality(result.Pet,settings);return result;
   }catch{Discard(result);result=null;throw;}
   finally{if(original!=result)Discard(original);if(built!=null&&built.Household==null&&built.CreatedSim==null)built.Dispose();if(cached!=null)cached.Uncache();}
  }
'''
def main():
 p=B/'modules/pets/logic/PetOwnership.cs';s=p.read_text(encoding='utf8');assert 'public sealed class PetCustomization'not in s
 s=s.replace(' public sealed class PetBreed\n',CLASSES+' public sealed class PetBreed\n',1)
 marker='  public static bool IsHeld(PetOwnershipData data)';assert marker in s;s=s.replace(marker,METHODS+marker,1);p.write_text(s,encoding='utf8');print('Pet native customization helper added in place.')
if __name__=='__main__':main()
