"""Apply native fur-shape support in place, retaining source hardlinks."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def main():
 p=B/'modules/pets/logic/PetOwnership.cs';s=p.read_text(encoding='utf8')
 s=s.replace('public int[] Personality=new int[]{1,1,1,1,1};public int Zodiac=-1;','public int[] Personality=new int[]{1,1,1,1,1};public int Zodiac=-1,FurStyle=-1;')
 s=s.replace('Template=Template,Zodiac=Zodiac,Personality=','Template=Template,Zodiac=Zodiac,FurStyle=FurStyle,Personality=')
 marker='  public static PetOwnershipData BuildCandidate('
 at=s.index(marker)
 helper='''  // The five TS2 buttons select fur SHAPES, not marking categories. Their
  // closest native TS3 profiles use the same shape resources and builder
  // channels as CAPFurShapes/CAPCCMAdvanced, without touching live CAS.
  private static readonly ulong[][] FurStyleShapes=new ulong[][]{
   new ulong[]{0x3593DE2F826FD4CDUL}, // Short
   new ulong[]{0xF92F4A45D6B23F80UL,0x081E26D4E1982C70UL,0xF1FABD399324E0FEUL}, // Havanese/Terrier/Schnauzer
   new ulong[]{0x74B34BD8CC3BAA23UL,0xD0668A7EC6417873UL,0xADD8A6DA4D2377C8UL,0xA78E02437415325DUL}, // LongCombed/Long/GoldenRetriever/Collie
   new ulong[]{0xEC24429BA740F734UL,0xB62A1C5131A75B7DUL,0x494FAAB0D05D53DDUL,0x9D6DEABA42F63CC9UL}, // Fluff/Samoyed/ChowChow/Pomeranian
   new ulong[]{0x71353C9A6661CD16UL,0xBD5E989C782CE16CUL,0xE647A993E62BD1DDUL}}; // Poodle/Bichon/KerryBlue
  private static List<ResourceKey> SupportedFurShapes(CASAgeGenderFlags species,CASAgeGenderFlags age)
  {
   List<ResourceKey> result=new List<ResourceKey>();if(!SpeciesAllowed(species)||!GameUtils.IsInstalled(ProductVersion.EP5))return result;
   // Native CASLogic.FurBlendFitsSpecies treats elder fur as adult.
   CASAgeGenderFlags flags=species|(age==CASAgeGenderFlags.Elder?CASAgeGenderFlags.Adult:age);
   KeySearch keys=new KeySearch(0x93d84841);foreach(ResourceKey key in keys)if(key.InstanceId!=0xF00C03E0A5390E48UL&&new FacialBlend(key).SupportsAgeGenderSpecies(flags))result.Add(key);
   return result;
  }
  private static ResourceKey FurShapeForStyle(List<ResourceKey> shapes,int style)
  {if(style<0||style>=FurStyleShapes.Length)return ResourceKey.kInvalidResourceKey;foreach(ulong instance in FurStyleShapes[style])foreach(ResourceKey key in shapes)if(key.InstanceId==instance)return key;return ResourceKey.kInvalidResourceKey;}
  public static bool FurStyleAvailable(CASAgeGenderFlags species,CASAgeGenderFlags age,int style)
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
'''
 s=s[:at]+helper+s[at:]
 s=s.replace('settings.Blends.Count==0){ApplyPersonality','settings.Blends.Count==0&&settings.FurStyle<0){ApplyPersonality')
 marker='     foreach(KeyValuePair<ResourceKey,float> blend in settings.Blends)'
 assert marker in s;s=s.replace(marker,'     if(!ApplyFurStyle(builder,species,age,settings.FurStyle))return null;\n'+marker)
 p.write_text(s,encoding='utf8');print('Native fur shape adapter applied in place.')
if __name__=='__main__':main()
