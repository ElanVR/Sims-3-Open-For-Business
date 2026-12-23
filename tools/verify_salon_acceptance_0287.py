"""Reproduce the real 0.28.6 accept failure with production cache naming."""
from pathlib import Path
import hashlib,json,os,subprocess

B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/salon_video_0_28_7')
T=O/'acceptance_tests'
CSC=Path('C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe')
APP=B/'ui/salon/scripts/SalonAppearance.cs'
DIALOG=B/'ui/salon/scripts/SalonAppearanceDialog.cs'

def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def member(path,label):
 text=path.read_text(encoding='utf8');start=text.index(label);end=text.index('{',start)+1;depth=1
 while depth:depth+=(text[end]=='{')-(text[end]=='}');end+=1
 return text[start:end]
def run(args,env=None,expect=True):
 p=subprocess.run(list(map(str,args)),cwd=B,capture_output=True,text=True,env=env)
 if expect and p.returncode:raise RuntimeError(p.stdout+p.stderr)
 return p
def main():
 T.mkdir(parents=True,exist_ok=True)
 fixture=B/'tests/SalonAppearanceModalTests.cs'
 text=fixture.read_text(encoding='utf8');text=text[text.index('public sealed class Data'):text.index('\nnamespace Elanvr.OpenForBusiness{\n // Only the visual modal')]
 text='using System;using System.Collections;using System.Collections.Generic;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.SimIFace;using Sims3.SimIFace.CAS;\n'+text
 # Replace the old permissive stub with the literal production method: a null
 # description must fail here exactly as it did in the user's native log.
 old='static int serial;public static string CacheName(string stage,SimDescription d){return stage+(++serial);}'
 cache=B/'modules/clothing/logic/ClothingCollection.cs'
 assert text.count(old)==1
 text=text.replace(old,member(cache,'public static string CacheName('))
 text=text.replace('public sealed class SalonLedger{','public sealed class SalonLedger{public uint ClothingOutfitSerial;')
 text=text.replace('public static Dictionary<ResourceKey,Data> Items=', 'public static List<string> CacheNames=new List<string>();public static Dictionary<ResourceKey,Data> Items=')
 text=text.replace('public ResourceKey CacheOutfit(string name){return Store.Create(Data).Key;}', 'public ResourceKey CacheOutfit(string name){Store.CacheNames.Add(name);return Store.Create(Data).Key;}')
 text=text.replace('public sealed class GeneticColor{public int Value;','public sealed class GeneticColor{public Color Dye;public bool UseDye;public int Value;').replace('Value=g.Value;','Value=g.Value;Dye=g.Dye;UseDye=g.UseDye;')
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
 boundary=T/'SalonAcceptanceBoundary.cs';boundary.write_text(text,encoding='utf8')
 native_ui=B/'tests/ClothingUiNativeDoubles.cs'
 ui=native_ui.read_text(encoding='utf8').split('namespace Elanvr.OpenForBusiness{public static class UiFontGuard')[0]
 ui=ui.replace('0xd0fb9000','0xd0fbc000').replace('xml.Load("assets/"+layout+".xml")','xml.Load(Environment.GetEnvironmentVariable("OFB_SALON_LAYOUT"))')
 ui_path=T/'SalonUiBoundary.cs';ui_path.write_text('using Sims3.SimIFace.CAS;\n'+ui+'\nnamespace Sims3.Gameplay{public delegate void Function();}',encoding='utf8')
 outfits=B/'modules/clothing/logic/ClothingOutfits.cs';uniforms=B/'modules/shared/employees/EmployeeUniforms.cs'
 host=T/'SalonWardrobeHost.cs'
 host.write_text('using System;using Sims3.Gameplay.CAS;using Sims3.SimIFace;using Sims3.SimIFace.CAS;namespace Elanvr.OpenForBusiness{public static partial class ClothingCollection{'+member(cache,'public static SimOutfit DefaultOutfit(')+'}public static class ClothingOutfits{'+member(outfits,'public static OutfitCategories NativeCategory(')+'}public static partial class EmployeeUniforms{'+member(uniforms,'private static int Find(')+'public static int Index(SimDescription d,StaffData e){return Find(d,e);}}}',encoding='utf8')
 layout=Path('D:/TS3_Modding_Build/OFB/salon_runtime_0_28_4/ui/Elanvr.OpenForBusiness.SalonAppearance.xml')
 env=dict(os.environ,OFB_SALON_LAYOUT=str(layout))
 reports={}
 for test in ['SalonAcceptanceTests','SalonModalUiTests']:
  sources=[boundary,ui_path,host,APP,DIALOG,B/'tests'/(test+'.cs')]
  exe=T/(test+'.exe');run([CSC,'/nologo','/define:GAME','/out:'+str(exe),*sources]);output=run([exe],env).stdout
  reports[test]=dict(output=output,inputs={str(p):sha(p) for p in sources});print(output.strip())
 old_dialog=O/'baseline/sources/src/SalonAppearanceDialog.cs'
 assert old_dialog.is_file()
 negative_exe=T/'SalonAcceptance0286.exe'
 sources=[boundary,ui_path,host,APP,old_dialog,B/'tests/SalonAcceptanceTests.cs']
 run([CSC,'/nologo','/define:GAME','/out:'+str(negative_exe),*sources])
 negative=run([negative_exe],env,False);negative_output=negative.stdout+negative.stderr
 assert negative.returncode!=0 and 'Pointer accept returns the selected outfit with the real cache-name helper' in negative_output,negative_output
 negative_log=T/'negative_0286.log';negative_log.write_text(negative_output,encoding='utf8')
 report=dict(status='PASS',reports=reports,real_cache_name=True,negative_control=dict(rejected=True,dialog=str(old_dialog),dialog_sha256=sha(old_dialog),exit_code=negative.returncode,log=str(negative_log),log_sha256=sha(negative_log)),inputs={str(p):sha(p) for p in [Path(__file__),APP,DIALOG,fixture,native_ui,cache,outfits,uniforms,layout,B/'tests/SalonAcceptanceTests.cs',B/'tests/SalonModalUiTests.cs']},native_game_executed=False,limits='Exercises the production modal, cache-name helper and appearance transaction with the real XML and native close order. Native outfits, viewer, renderer and simulator remain doubled.')
 (O/'acceptance_verification.json').write_text(json.dumps(report,indent=2),encoding='utf8')
 print('Frozen 0.28.6 dialog rejected by real cache-name regression.')
if __name__=='__main__':main()
