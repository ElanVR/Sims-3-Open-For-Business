from pathlib import Path
import hashlib,json,os,re,subprocess,sys
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/salon_runtime_0_28_4');sys.path[:0]=[str(B),str(B/'tools')]
CSC=Path('C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe');T=O/'tests';T.mkdir(exist_ok=True)
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def run(*args,env=None):
 p=subprocess.run(list(map(str,args)),cwd=B,capture_output=True,text=True,env=env)
 print(p.stdout,p.stderr);assert p.returncode==0,p.stdout+p.stderr;return p.stdout
def compile_run(name,sources,env=None):
 exe=T/(name+'.exe');run(CSC,'/nologo','/define:GAME','/out:'+str(exe),*sources);output=run(exe,env=env)
 return dict(output=output,inputs={str(p):sha(p)for p in sources},native_game_executed=False)
reports={}
reports['work']=compile_run('SalonWorkStateTests',[B/'modules/services/logic/SalonAnimation.cs',B/'tests/SalonWorkStateTests.cs'])
# Retain the production appearance transaction and real modal. Double only native boundaries.
text=(B/'tests/SalonAppearanceModalTests.cs').read_text(encoding='utf8');text=text[text.index('public sealed class Data'):text.index('\nnamespace Elanvr.OpenForBusiness{\n // Only the visual modal')]
text='using System;using System.Collections;using System.Collections.Generic;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.SimIFace;using Sims3.SimIFace.CAS;\n'+text
text=text.replace('public sealed class GeneticColor{public int Value;','public sealed class GeneticColor{public Color Dye;public bool UseDye;public int Value;').replace('Value=g.Value;','Value=g.Value;Dye=g.Dye;UseDye=g.UseDye;')
text=text.replace('public struct CASPart','public struct CASPart')
text=text.replace('public struct CASPart{public ResourceKey Key;','public struct CASPart{public CASAgeGenderFlags AgeGenderSpecies;public ResourceKey Key;').replace('Key=key;BodyType=b;','Key=key;BodyType=b;AgeGenderSpecies=CASAgeGenderFlags.Adult;').replace('Key=key;BodyType=BodyTypes.Hair;','Key=key;BodyType=key.Id==1?BodyTypes.Hair:(BodyTypes)(key.Id-200);AgeGenderSpecies=CASAgeGenderFlags.Adult;')
text=text.replace('public void Dispose(bool b){}','private bool dead;public void Dispose(bool b){if(dead)throw new Exception("Description disposed twice");dead=true;}')
text+='''
namespace Sims3.SimIFace{public struct Color{public uint ARGB;public Color(uint value){ARGB=value;}}}
namespace Sims3.UI{public partial class ModalDialog{public static bool EnableModalDialogs=true;}}
namespace Elanvr.OpenForBusiness{
 public static class UiFontGuard{public static void Prepare(Sims3.UI.WindowBase w){}}
 public sealed class ClothingGarment{public ResourceKey Part;public int Body,Category;public uint AgeGenderSpecies,PresetIndex;public string NativePreset;public ClothingGarment Copy(){return (ClothingGarment)MemberwiseClone();}}
 public static partial class ClothingCollection{public static void LoadDesign(ClothingGarment g){g.NativePreset="catalog"+g.PresetIndex;}public static void ApplyDesign(SimBuilder b,CASPart p,ClothingGarment g){b.SetPartPreset(p.Key,null,g.NativePreset??"original");}}
 public static partial class EmployeeUniforms{public static List<ClothingGarment> Catalog(SimDescription d,ClothingCategory c,BodyTypes body){return new List<ClothingGarment>{new ClothingGarment{Part=new ResourceKey(200+(uint)body),Body=(int)body}};}}
 public sealed class ClothingSimPreview:IDisposable{public ClothingSimPreview(Sims3.UI.WindowBase scene,Sims3.UI.WindowBase status){}public void Camera(int n){}public void Show(SimDescription d,SimOutfit o){}public void Retire(SimOutfit o){o.Uncache();}public void Dispose(){}}
}
'''
# EmployeeUniforms already carries only the wardrobe resolver in this boundary's generated member host.
boundary=T/'SalonModalBoundary.cs';boundary.write_text(text,encoding='utf8')
ui=(B/'tests/ClothingUiNativeDoubles.cs').read_text(encoding='utf8').split('namespace Elanvr.OpenForBusiness{public static class UiFontGuard')[0]
ui=ui.replace('0xd0fb9000','0xd0fbc000').replace('xml.Load("assets/"+layout+".xml")','xml.Load(Environment.GetEnvironmentVariable("OFB_SALON_LAYOUT"))')
ui_path=T/'SalonUiBoundary.cs';ui_path.write_text('using Sims3.SimIFace.CAS;\n'+ui+'\nnamespace Sims3.Gameplay{public delegate void Function();}',encoding='utf8')
# Bring only the existing wardrobe/uniform resolver methods used by the transaction.
sys.path.insert(0,str(B/'tools'));import verify_salon_appearance_0284 as app
host=T/'SalonWardrobeHost.cs';host.write_text((O/'appearance_tests/SalonAppearanceWardrobeMembers.cs').read_text(encoding='utf8').replace('public static class EmployeeUniforms','public static partial class EmployeeUniforms'),encoding='utf8')
env=dict(os.environ,OFB_SALON_LAYOUT=str(O/'ui/Elanvr.OpenForBusiness.SalonAppearance.xml'))
reports['modal']=compile_run('SalonModalUiTests',[boundary,ui_path,host,B/'ui/salon/scripts/SalonAppearance.cs',B/'ui/salon/scripts/SalonAppearanceDialog.cs',B/'tests/SalonModalUiTests.cs'],env=env)
(O/'runtime_verification.json').write_text(json.dumps(dict(status='PASS',reports=reports),indent=2),encoding='utf8')
