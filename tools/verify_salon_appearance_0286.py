"""Isolated native-reference compile and managed salon appearance lifecycle tests."""
from pathlib import Path
import hashlib,json,re,subprocess
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/salon_interactions_0_28_6/appearance_tests')
CSC=Path('C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe')
SOURCE=B/'ui/salon/scripts/SalonAppearance.cs'
TEST=B/'tests/SalonAppearanceModalTests.cs'
REFS=['mscorlib','System','System.Xml','Sims3GameplaySystems','Sims3GameplayObjects','Sims3StoreObjects','UI','SimIFace','ScriptCore','Sims3Metadata']
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def run(args):
 r=subprocess.run([str(x) for x in args],cwd=B,capture_output=True,text=True)
 if r.returncode:raise RuntimeError(r.stdout+r.stderr)
 return r.stdout+r.stderr
def member(path,label):
 text=path.read_text(encoding='utf8');start=text.index(label);end=text.index('{',start)+1;depth=1
 while depth:depth+=(text[end]=='{')-(text[end]=='}');end+=1
 return text[start:end]
def main():
 O.mkdir(parents=True,exist_ok=True)
 exe=O/'SalonAppearanceTests.exe'
 wardrobe=B/'modules/clothing/logic/ClothingCollection.cs';outfits=B/'modules/clothing/logic/ClothingOutfits.cs';uniforms=B/'modules/shared/employees/EmployeeUniforms.cs'
 generated=O/'SalonAppearanceWardrobeMembers.cs'
 generated.write_text('using System;using Sims3.Gameplay.CAS;using Sims3.SimIFace;using Sims3.SimIFace.CAS;namespace Elanvr.OpenForBusiness{public static partial class ClothingCollection{'+member(wardrobe,'public static SimOutfit DefaultOutfit(')+'}public static class ClothingOutfits{'+member(outfits,'public static OutfitCategories NativeCategory(')+'}public static class EmployeeUniforms{'+member(uniforms,'private static int Find(')+'public static int Index(SimDescription d,StaffData e){return Find(d,e);}}}',encoding='utf8')
 compile_output=run([CSC,'/nologo','/target:exe','/define:GAME','/out:'+str(exe),TEST,SOURCE,generated])
 output=run([exe]);checks=int(re.search(r'(\d+) checks passed',output)[1])
 negative_source=O/'SalonAppearance.no_reference_remap.cs'
 negative_source.write_text(SOURCE.read_text(encoding='utf8').replace('CaptureReferences();','/* Negative control: reference snapshot disabled. */').replace('RemapReferences();','/* Negative control: reference remap disabled. */').replace('RestoreReferences();','/* Negative control: reference restore disabled. */'),encoding='utf8')
 negative_exe=O/'SalonAppearanceNoRemapTests.exe'
 run([CSC,'/nologo','/target:exe','/define:GAME','/out:'+str(negative_exe),TEST,negative_source,generated])
 negative=subprocess.run([str(negative_exe)],capture_output=True,text=True,cwd=B)
 negative_output=negative.stdout+negative.stderr
 assert negative.returncode!=0 and 'planned Sleep and Underwear references track their exact separate slots'in negative_output,'The wardrobe-reference tests did not reject the disabled-remap negative control'
 (O/'appearance_no_remap_negative_control.log').write_text(negative_output,encoding='utf8')
 negative_control=dict(passed=True,expected_failure=True,exit_code=negative.returncode,source=str(negative_source),source_sha256=sha(negative_source),log=str(O/'appearance_no_remap_negative_control.log'),log_sha256=sha(O/'appearance_no_remap_negative_control.log'),scope='Current production helper with only the three reference transaction calls deliberately disabled; this is a negative control, not an archived shipped DLL.')
 dll=O/'SalonAppearance.probe.dll'
 native_compile=run([CSC,'/nologo','/noconfig','/nostdlib+','/target:library','/define:GAME','/out:'+str(dll)]+['/reference:'+str(B/'local_refs'/f'{name}.dll')for name in REFS]+['/reference:'+str(B/'build/Elanvr_OpenForBusiness.dll'),SOURCE,B/'ui/salon/scripts/SalonAppearanceDialog.cs'])
 report=dict(checks=checks,passed=True,negative_control=negative_control,managed_output=output,native_reference_compile=True,renderer_executed=False,game_executed=False,limits='Managed native-boundary tests do not execute CAS, shaders, routing or animations in TS3.',inputs={str(p):sha(p)for p in[SOURCE,TEST,Path(__file__),wardrobe,outfits,uniforms,generated]},native_references={name:sha(B/'local_refs'/f'{name}.dll')for name in REFS},probe_assembly_sha256=sha(dll),compile_output=compile_output,native_compile_output=native_compile)
 (O/'appearance_tests.json').write_text(json.dumps(report,indent=2),encoding='utf8')
 (O/'appearance_tests.log').write_text(output+compile_output+native_compile,encoding='utf8')
 print(output.strip())
if __name__=='__main__':main()
