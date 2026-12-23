from pathlib import Path
B=Path(__file__).resolve().parents[1]
def main():
 p=B/'modules/pets/logic/PetOwnership.cs';s=p.read_text(encoding='utf8')
 s=s.replace('  public bool TintBase,ReplaceLayers;public uint BaseColor=0xffb0a090;','  public bool TintBase,ReplaceLayers;public uint BaseColor=0xffb0a090;public SimOutfit Template;')
 s=s.replace('new PetCustomization{TintBase=TintBase,ReplaceLayers=ReplaceLayers,BaseColor=BaseColor,Zodiac=Zodiac','new PetCustomization{TintBase=TintBase,ReplaceLayers=ReplaceLayers,BaseColor=BaseColor,Template=Template,Zodiac=Zodiac')
 s=s.replace('if(!settings.TintBase&&!settings.ReplaceLayers&&settings.Blends.Count==0)','if(settings.Template==null&&!settings.TintBase&&!settings.ReplaceLayers&&settings.Blends.Count==0)')
 s=s.replace('    SimOutfit source=original.Pet.GetOutfit(OutfitCategories.Everyday,0);if(source==null||!source.IsValid)return null;','    SimOutfit source=settings.Template??original.Pet.GetOutfit(OutfitCategories.Everyday,0);if(source==null||!source.IsValid)return null;CASAgeGenderFlags requested=species|age|gender;if(settings.Template!=null&&(source.AgeGenderSpecies&(CASAgeGenderFlags.SpeciesMask|CASAgeGenderFlags.AgeMask|CASAgeGenderFlags.GenderMask))!=requested)return null;')
 s=s.replace('builder.TextureSize=1024;builder.UseCompression=true;OutfitUtils.SetOutfit(builder,source,original.Pet);','builder.TextureSize=1024;builder.UseCompression=true;OutfitUtils.SetOutfit(builder,source,original.Pet);builder.Age=age;builder.Gender=gender;builder.Species=species;')
 p.write_text(s,encoding='utf8');print('Template immutable outfit snapshot and post-copy requested flags added.')
 p=B/'tests/PetCustomizationBoundary0323.cs';s=p.read_text(encoding='utf8')
 s=s.replace('public ResourceKey Key;public List<CASPart> PartList','public ResourceKey Key;public CASAgeGenderFlags AgeGenderSpecies;public List<CASPart> PartList')
 s=s.replace('PartList=new List<CASPart>(other.PartList);','AgeGenderSpecies=other.AgeGenderSpecies;PartList=new List<CASPart>(other.PartList);')
 s=s.replace('outfit.PartList=new List<CASPart>(Parts);','outfit.AgeGenderSpecies=Age|Gender|Species;outfit.PartList=new List<CASPart>(Parts);')
 s=s.replace('builder.Parts=new List<CASPart>(outfit.Parts);','builder.Age=outfit.AgeGenderSpecies&CASAgeGenderFlags.AgeMask;builder.Gender=outfit.AgeGenderSpecies&CASAgeGenderFlags.GenderMask;builder.Species=outfit.AgeGenderSpecies&CASAgeGenderFlags.SpeciesMask;builder.Parts=new List<CASPart>(outfit.Parts);')
 s=s.replace('Template=new SimOutfit(new ResourceKey(7,0x025ed6f4,0));','Template=new SimOutfit(new ResourceKey(7,0x025ed6f4,0));Template.AgeGenderSpecies=CASAgeGenderFlags.Cat|CASAgeGenderFlags.Adult|CASAgeGenderFlags.Female;')
 s=s.replace('SimDescription.Disposals==1&&SimOutfit.Uncaches==1,"generation invalidation','SimDescription.Disposals==2&&SimOutfit.Uncaches==1,"generation invalidation')
 at='  Native.Reset();string originalCulture='
 extra='''  Native.Reset();PetCustomization stable=new PetCustomization{Template=Native.Template};stable.Template.Blends[Native.MorphKey]=.48f;pet=Build(stable);Check(pet!=null&&Math.Abs(pet.Pet.Outfit.Blends[Native.MorphKey]-.48f)<.0001f,"personality-only changes keep immutable random-pet template appearance");Check(stable.Copy().Template==stable.Template,"snapshot shares immutable outfit reference without owning its cache");stable.BaseColor=0xff447788;stable.TintBase=true;pet=Build(stable);Check(Math.Abs(pet.Pet.Outfit.Blends[Native.MorphKey]-.48f)<.0001f,"coat edit never rerandomizes random-pet base shape");stable.Template.AgeGenderSpecies=CASAgeGenderFlags.Dog|CASAgeGenderFlags.Adult|CASAgeGenderFlags.Female;Check(Build(stable)==null,"stale cross-species template rejected rather than mixed with requested rig");
'''
 assert at in s;s=s.replace(at,extra+at);p.write_text(s,encoding='utf8')
if __name__=='__main__':main()
