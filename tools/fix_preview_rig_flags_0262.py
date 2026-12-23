from pathlib import Path
B=Path(__file__).resolve().parents[1]
def edit(path,fn):
 p=B/path;s=fn(p.read_text(encoding='utf8'))
 with p.open('wb')as f:f.write(s.encode('utf8'))
def renderer(s):
 s=s.replace('   if(mDisposed||source==null)return;\n   string signature=', '   if(mDisposed||source==null)return;\n   flags=ModelFlags(source,flags);\n   string signature=')
 marker='  public void Clear(){'
 assert marker in s
 code='''  // Catalog filters may contain Adult|YoungAdult; a render rig cannot.
  public static CASAgeGenderFlags ModelFlags(SimDescription source,CASAgeGenderFlags filter)
  {
   CASAgeGenderFlags ages=filter&CASAgeGenderFlags.AgeMask,age=source.AgeGenderSpecies&CASAgeGenderFlags.AgeMask;
   if((ages&age)==0){age=CASAgeGenderFlags.None;foreach(CASAgeGenderFlags candidate in new[]{CASAgeGenderFlags.Adult,CASAgeGenderFlags.YoungAdult,CASAgeGenderFlags.Teen,CASAgeGenderFlags.Child,CASAgeGenderFlags.Toddler,CASAgeGenderFlags.Elder})if((ages&candidate)!=0){age=candidate;break;}}
   if(age==CASAgeGenderFlags.None)age=CASAgeGenderFlags.Adult;
   CASAgeGenderFlags genders=filter&CASAgeGenderFlags.GenderMask,gender=source.AgeGenderSpecies&CASAgeGenderFlags.GenderMask;
   if((genders&gender)==0)gender=(genders&CASAgeGenderFlags.Female)!=0?CASAgeGenderFlags.Female:CASAgeGenderFlags.Male;
   return CASAgeGenderFlags.Human|age|gender;
  }
'''
 return s.replace(marker,code+marker)
edit('ui/shared/sim_preview/scripts/ClothingSimPreview.cs',renderer)
edit('ui/clothing/scripts/ClothingCollectionDialog.cs',lambda s:s.replace('member.AgeGenderSpecies==flags','member.IsHuman&&(member.Age&flags)!=0&&(member.Gender&flags)!=0').replace('if(mRecipient.AgeGenderSpecies==flags)','if((mRecipient.Age&flags)!=0&&(mRecipient.Gender&flags)!=0)'))
def engine(s):
 s=s.replace('None=0,Human=0,Adult=1,Child=2,AgeMask=3,Male=16,Female=32,GenderMask=48','None=0,Human=0,Adult=1,Child=2,YoungAdult=4,Teen=8,Toddler=16,Elder=32,AgeMask=63,Male=256,Female=512,GenderMask=768')
 s=s.replace('public static ResourceKey GetRigKeyForAgeGenderSpecies(CASAgeGenderFlags f){return new ResourceKey{InstanceId=(ulong)f};}', 'public static ResourceKey GetRigKeyForAgeGenderSpecies(CASAgeGenderFlags f){uint age=(uint)(f&CASAgeGenderFlags.AgeMask);if(age==0||(age&(age-1))!=0)throw new Exception("native rig requires a single age");return new ResourceKey{InstanceId=(ulong)f};}')
 return s
edit('tests/SimPreviewNativeBoundary.cs',engine)
def tests(s):
 marker='  Console.WriteLine(checks+'
 code='''  PreviewWorld.Reset();var adultFilter=CASAgeGenderFlags.Adult|CASAgeGenderFlags.YoungAdult|CASAgeGenderFlags.Female;
  Check((ClothingSimPreview.ModelFlags(source,adultFilter)&CASAgeGenderFlags.AgeMask)==CASAgeGenderFlags.Adult,"combined adult filter preserves matching recipient age");
  var young=new SimDescription{Basis=Outfit(81),AgeGenderSpecies=CASAgeGenderFlags.YoungAdult|CASAgeGenderFlags.Female};
  Check((ClothingSimPreview.ModelFlags(young,adultFilter)&CASAgeGenderFlags.AgeMask)==CASAgeGenderFlags.YoungAdult,"combined adult filter preserves young adult rig");
  scene=new BabyMakerSceneWindow();view=new ClothingSimPreview(scene,new WindowBase());view.ShowCatalog(young,adultFilter,ClothingCategory.Everyday,new List<ClothingGarment>());Bootstrap.Pump();Check(scene.Adds==1,"adult UI filter creates a valid single-age native rig");view.Dispose();
'''
 assert marker in s;return s.replace(marker,code+marker)
edit('tests/SimPreviewTests.cs',tests)
print('Single-age render flags and adult/young-adult household matching corrected')
