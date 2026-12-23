from pathlib import Path
B=Path(__file__).resolve().parents[1]
def main():
 p=B/'modules/pets/logic/PetOwnership.cs';s=p.read_text(encoding='utf8')
 marker='  private static List<ResourceKey> SupportedFurShapes('
 s=s.replace(marker,'  [Persistable(false)]private static readonly Dictionary<CASAgeGenderFlags,List<ResourceKey>> FurShapeCatalog=new Dictionary<CASAgeGenderFlags,List<ResourceKey>>();\n'+marker)
 s=s.replace('   KeySearch keys=new KeySearch(0x93d84841);','   List<ResourceKey> cached;if(FurShapeCatalog.TryGetValue(flags,out cached))return cached;\n   KeySearch keys=new KeySearch(0x93d84841);')
 s=s.replace('   return result;\n  }\n  private static ResourceKey FurShapeForStyle','   FurShapeCatalog[flags]=result;return result;\n  }\n  private static ResourceKey FurShapeForStyle')
 s=s.replace('public static bool FurStyleAvailable(CASAgeGenderFlags species,CASAgeGenderFlags age,int style)','public static bool FurStyleAvailable(CASAgeGenderFlags species,CASAgeGenderFlags age,CASAgeGenderFlags gender,int style)')
 p.write_text(s,encoding='utf8');print('FurStyleAvailable exposes gender-compatible signature; native fur catalog cached.')
if __name__=='__main__':main()
