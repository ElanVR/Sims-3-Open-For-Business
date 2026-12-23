"""Exercise the corrected factory prefix and scene readiness contract."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def edit(path,fn):
 p=B/path
 s=fn(p.read_text(encoding='utf8'))
 with p.open('wb')as out:out.write(s.encode('utf8'))
def production(s):
 s=s.replace('if(!Alive||mRunning)return;mRunning=true;','if(!Alive||mRunning||mDesired==null)return;mRunning=true;')
 s=s.replace('ClothingPreviewModel model=GlobalFunctions.CreateObjectWithOverrides("GameSim",Vector3.Zero,0,Vector3.UnitZ,data,init)as ClothingPreviewModel;\n   if(model==null)throw new InvalidOperationException("No se pudo crear el modelo temporal de ropa.");','GameObject created=GlobalFunctions.CreateObjectWithOverrides("GameSim",Vector3.Zero,0,Vector3.UnitZ,data,init)as GameObject;\n   ClothingPreviewModel model=created as ClothingPreviewModel;\n   if(model==null){if(created!=null&&!created.HasBeenDestroyed)created.Destroy();throw new InvalidOperationException("No se pudo crear el modelo temporal de ropa.");}')
 return s
edit('ui/shared/sim_preview/scripts/ClothingSimPreview.cs',production)
def engine(s):
 s=s.replace('if(((string)data["scriptClass"]).Contains(","))', 'if(!((string)data["scriptClass"]).StartsWith("Sims3.Gameplay.Objects.",StringComparison.Ordinal))throw new Exception("native object-class prefix recursion regression");if(((string)data["scriptClass"]).Contains(","))')
 s=s.replace('public bool SceneOk=true;public bool InitScene(){return SceneOk;}public void AddObject(ObjectGuid id){Adds++;}', 'public bool SceneOk=true;public bool SceneLoaded=true;public bool InitScene(){if(!Visible)throw new Exception("scene initialized while hidden");return SceneOk;}public void AddObject(ObjectGuid id){if(!SceneLoaded)throw new Exception("object added before scene loaded");Adds++;}')
 s=s.replace('public static int Errors;public static void Error', 'public static void Trace(string s){}public static int Errors;public static void Error')
 return s
edit('tests/SimPreviewNativeBoundary.cs',engine)
def lifecycle(s):
 s=s.replace('  Console.WriteLine(checks+', '''  PreviewWorld.Reset();scene=new BabyMakerSceneWindow{SceneLoaded=false};view=new ClothingSimPreview(scene,new WindowBase());view.Show(source,Outfit(70));PreviewWorld.OnYield=delegate{Check(scene.Adds==0,"no model added while scene is loading");scene.SceneLoaded=true;PreviewWorld.OnYield=null;};Bootstrap.Pump();Check(scene.Adds==1,"model is added after native scene readiness");view.Dispose();
  PreviewWorld.Reset();scene=new BabyMakerSceneWindow{SceneLoaded=false};view=new ClothingSimPreview(scene,new WindowBase());view.Show(source,Outfit(71));PreviewWorld.OnYield=delegate{PreviewWorld.OnYield=null;view.Dispose();};Bootstrap.Pump();Check(scene.Adds==0&&PreviewWorld.Models.Count==0,"closing during scene loading never creates a model");
  PreviewWorld.Reset();scene=new BabyMakerSceneWindow();view=new ClothingSimPreview(scene,new WindowBase());view.Show(source,Outfit(72));view.Clear();Bootstrap.Pump();Check(scene.Adds==0,"cleared queued request cannot create an empty preview");view.Dispose();
  Check(typeof(Sims3.Gameplay.Objects.ElanvrBusiness.ClothingPreviewModel).FullName.StartsWith("Sims3.Gameplay.Objects."),"proxy has native object namespace");
  Console.WriteLine(checks+''')
 return s
edit('tests/SimPreviewTests.cs',lifecycle)
stub='''namespace Elanvr.OpenForBusiness{public sealed class ClothingSimPreview:System.IDisposable{public static int Outfits,Catalogs,LastCamera;public static SimOutfit LastOutfit;public static Sims3.SimIFace.CAS.CASAgeGenderFlags LastFlags;public ClothingSimPreview(Sims3.UI.WindowBase scene,Sims3.UI.WindowBase status){}public void Show(SimDescription source,SimOutfit outfit){Outfits++;LastOutfit=outfit;}public void ShowCatalog(SimDescription source,Sims3.SimIFace.CAS.CASAgeGenderFlags flags,ClothingCategory cat,System.Collections.Generic.IList<ClothingGarment> garments){Catalogs++;LastFlags=flags;}public void Camera(int mode){LastCamera=mode;}public void Retire(SimOutfit outfit){if(outfit!=null)outfit.Uncache();}public void Dispose(){}public static void StopAll(){}}}
'''
edit('tests/ClothingUiNativeDoubles.cs',lambda s:s.replace('if(type=="SceneMgrWindow")throw new Exception("CAS scene control is not supported in these live-mode modals");','')+stub)
old='Check(((ImageDrawable)((Window)d.Control(0x50)).Drawable).Image!=null,"uniform shows composed outfit preview");Click(d,0x70);Check(((ImageDrawable)((Window)d.Control(0x50)).Drawable).Image.Key.Camera==ThumbnailCamera.BustCam,"detail button displays head preview");Click(d,0x71);Check(((ImageDrawable)((Window)d.Control(0x50)).Drawable).Image.Key.Camera==ThumbnailCamera.Body,"body button restores full outfit preview");'
new='Check(ClothingSimPreview.LastOutfit!=null,"uniform hands composed outfit to 3D controller");Click(d,0x70);Check(ClothingSimPreview.LastCamera==1,"detail button controls 3D camera");Click(d,0x71);Check(ClothingSimPreview.LastCamera==0,"body button restores 3D framing");'
def employee(s):assert old in s;return s.replace(old,new)
edit('tests/EmployeeNativeTests0250.cs',employee)
edit('tests/shop_fixture_boundary.py',lambda s:s.replace("if name=='BootstrapTests':code='", "if name=='BootstrapTests':code='public static class ClothingSimPreview{public static void StopAll(){}}"))
for old,new in [('tests/run_sim_preview_tests.py','tests/run_sim_preview_tests_0262.py'),('tests/run_clothing_preview_dialog_tests.py','tests/run_clothing_preview_dialog_tests_0262.py')]:
 p=B/new;assert not p.exists();p.write_text((B/old).read_text().replace('sim_preview_0_26_0','sim_preview_0_26_2'))
print('Native prefix, scene readiness and close-during-load regression tests added')
