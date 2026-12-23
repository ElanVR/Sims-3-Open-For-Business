from pathlib import Path
B=Path(__file__).resolve().parents[1]
def main():
 p=B/'modules/pets/logic/PetOwnership.cs';s=p.read_text(encoding='utf8').replace('Native CASLogic.FurBlendFitsSpecies treats elder fur as adult.','Native FurBlendFitsSpecies treats elder fur as adult.');p.write_text(s,encoding='utf8')
 p=B/'tests/PetCustomizationBoundary0323.cs';s=p.read_text(encoding='utf8')
 s=s.replace('public static readonly ResourceKey kInvalidResourceKey=', 'public static ResourceKey CreateTextureKey(string name,uint group){return Native.Texture(name,group);}public static readonly ResourceKey kInvalidResourceKey=')
 s=s.replace(' public static class Simulator{',' public static class ResourceUtils{public static uint ProductVersionToGroupId(ProductVersion p){return 0x48000000;}}public static class World{public static bool ResourceExists(ResourceKey key){return Native.MapsAvailable;}}\n public static class Simulator{')
 s=s.replace('(supports&CASAgeGenderFlags.SpeciesMask)==(flags&CASAgeGenderFlags.SpeciesMask)','((supports&CASAgeGenderFlags.SpeciesMask)&(flags&CASAgeGenderFlags.SpeciesMask))!=0&&((supports&CASAgeGenderFlags.AgeMask)&(flags&CASAgeGenderFlags.AgeMask))!=0')
 s=s.replace('public static int Uncaches;public ResourceKey Key;','public static int Uncaches;public ResourceKey FurMap;public float NumCurls,CurlPixelRadius;public ResourceKey Key;')
 s=s.replace('AgeGenderSpecies=other.AgeGenderSpecies;PartList=', 'FurMap=other.FurMap;NumCurls=other.NumCurls;CurlPixelRadius=other.CurlPixelRadius;AgeGenderSpecies=other.AgeGenderSpecies;PartList=')
 s=s.replace('public CASAgeGenderFlags Age,Gender,Species;public uint TextureSize;','public CASAgeGenderFlags Age,Gender,Species;public ResourceKey FurMap;public float NumCurls,CurlPixelRadius;public uint TextureSize;')
 s=s.replace('outfit.AgeGenderSpecies=Age|Gender|Species;','outfit.FurMap=FurMap;outfit.NumCurls=NumCurls;outfit.CurlPixelRadius=CurlPixelRadius;outfit.AgeGenderSpecies=Age|Gender|Species;')
 s=s.replace('builder.Age=outfit.AgeGenderSpecies&CASAgeGenderFlags.AgeMask;','builder.FurMap=outfit.FurMap;builder.NumCurls=outfit.NumCurls;builder.CurlPixelRadius=outfit.CurlPixelRadius;builder.Age=outfit.AgeGenderSpecies&CASAgeGenderFlags.AgeMask;')
 s=s.replace('static class Native{','static class Native{\n public static bool MapsAvailable=true;public static Dictionary<string,ResourceKey> Textures=new Dictionary<string,ResourceKey>();public static ResourceKey Texture(string n,uint g){ResourceKey key;if(!Textures.TryGetValue(n,out key)){key=new ResourceKey((ulong)(Textures.Count+5000),0x00b2d882,g);Textures[n]=key;}return key;}')
 s=s.replace('public static void Reset(){Bootstrap.Ready=true;','public static void Reset(){MapsAvailable=true;Textures.Clear();var field=typeof(PetOwnership).GetField("FurShapeCatalog",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);((System.Collections.IDictionary)field.GetValue(null)).Clear();Bootstrap.Ready=true;')
 marker='  Console.WriteLine("Pet customization: '
 at=s.index(marker)
 tests='''  Native.Reset();source=new PetCustomization{FurStyle=4};Check(source.Copy().FurStyle==4,"fur style included in immutable queued snapshot");
  ulong[] furIds={0x3593DE2F826FD4CDUL,0xF92F4A45D6B23F80UL,0x74B34BD8CC3BAA23UL,0xEC24429BA740F734UL,0x71353C9A6661CD16UL};
  foreach(ulong id in furIds)Native.Shapes[new ResourceKey(id,0x93d84841,0)]=CASAgeGenderFlags.Cat|CASAgeGenderFlags.Dog|CASAgeGenderFlags.LittleDog|CASAgeGenderFlags.Adult;
  for(int style=0;style<5;style++){Check(PetOwnership.FurStyleAvailable(CASAgeGenderFlags.Dog,CASAgeGenderFlags.Adult,CASAgeGenderFlags.Male,style),"native dog fur style exists and supports species");var settings=new PetCustomization{FurStyle=style};pet=PetOwnership.BuildCandidate(CASAgeGenderFlags.Dog,CASAgeGenderFlags.Adult,CASAgeGenderFlags.Male,null,settings);Check(pet!=null&&GeneticsPet.Calls==style+1,"fur-only selection actually builds a changed outfit");var outfit=pet.Pet.Outfit;for(int shape=0;shape<5;shape++)Check(outfit.Blends[new ResourceKey(furIds[shape],0x93d84841,0)]==(shape==style?1.5f:0f),"native selected silhouette and competing silhouettes normalized");Check(outfit.NumCurls==(style==4?2.5f:0f)&&outfit.CurlPixelRadius==(style==4?1f:0f),"curly profile uses native curl controls and other styles clear curls");Check(outfit.FurMap!=ResourceKey.kInvalidResourceKey,"fur grain map copied to delivered native outfit");}
  Check(!PetOwnership.FurStyleAvailable(CASAgeGenderFlags.Cat,CASAgeGenderFlags.Adult,CASAgeGenderFlags.Female,1)&&!PetOwnership.FurStyleAvailable(CASAgeGenderFlags.Cat,CASAgeGenderFlags.Adult,CASAgeGenderFlags.Female,4),"original cat pane excludes shag and curly");
  Check(PetOwnership.FurStyleAvailable(CASAgeGenderFlags.Cat,CASAgeGenderFlags.Elder,CASAgeGenderFlags.Female,0),"native elder fur support uses adult metadata");
  Check(!PetOwnership.FurStyleAvailable(CASAgeGenderFlags.Dog,CASAgeGenderFlags.Adult,CASAgeGenderFlags.Male,5),"invalid fur index unavailable");
  Native.Reset();source=new PetCustomization{FurStyle=0};Check(Build(source)==null&&SimOutfit.Uncaches==0&&PetOwnership.Discards==1,"missing native style defers without partial pet/cache leak");
  Native.Reset();Native.Template.NumCurls=.8f;Native.Template.CurlPixelRadius=.4f;Native.Template.FurMap=Native.Texture("existing",0x48000000);source=new PetCustomization{Template=Native.Template,TintBase=true};pet=Build(source);Check(pet.Pet.Outfit.NumCurls==.8f&&pet.Pet.Outfit.CurlPixelRadius==.4f&&pet.Pet.Outfit.FurMap==Native.Template.FurMap,"unselected fur style preserves existing breed grain and curls");
'''
 s=s[:at]+tests+s[at:];p.write_text(s,encoding='utf8')
 p=B/'tools/verify_pet_customization_0323.py';s=p.read_text(encoding='utf8')
 old="('snapshot_layers_shared','value.Layers.Add(layer.Copy())','value.Layers.Add(layer)')"
 new=old+",('fur_only_fastpath_ignored','&&settings.FurStyle<0',''),('fur_selected_silhouette_wrong','shape==chosen?1.5f:0f','0f'),('fur_curls_lost','builder.NumCurls=style==4?2.5f:0f;','builder.NumCurls=0f;'),('fur_cat_restriction_lost','if(species==CASAgeGenderFlags.Cat&&(style==1||style==4))return false;','if(false)return false;'),('fur_elder_unsupported','age==CASAgeGenderFlags.Elder?CASAgeGenderFlags.Adult:age','age')"
 assert old in s;s=s.replace(old,new).replace("print('Six negative controls rejected.')","print(str(len(controls))+' negative controls rejected.')")
 p.write_text(s,encoding='utf8');print('Extended existing customization fixture with native fur state/copy/control boundaries.')
if __name__=='__main__':main()
