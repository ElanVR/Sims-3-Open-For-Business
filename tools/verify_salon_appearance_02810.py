"""Separate original autonomous success from TS3 appearance-editing preflight."""
from pathlib import Path
import argparse,hashlib,json,re,subprocess
B=Path(__file__).resolve().parents[1];CSC=Path('C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def member(path,label):
 s=path.read_text(encoding='utf8');start=s.index(label);end=s.index('{',start)+1;depth=1
 while depth:depth+=(s[end]=='{')-(s[end]=='}');end+=1
 return s[start:end]
def main():
 ap=argparse.ArgumentParser();ap.add_argument('--stage',type=Path,default=Path('D:/TS3_Modding_Build/OFB/salon_staff_0_28_10'));a=ap.parse_args();out=a.stage/'appearance_eligibility_tests';out.mkdir(parents=True,exist_ok=True)
 source=B/'ui/salon/scripts/SalonAppearance.cs';test=B/'tests/SalonAppearanceEligibilityTests.cs';boundary=B/'tests/SalonAppearanceEligibilityBoundary.cs';wardrobe=B/'modules/clothing/logic/ClothingCollection.cs';outfits=B/'modules/clothing/logic/ClothingOutfits.cs';uniforms=B/'modules/shared/employees/EmployeeUniforms.cs';service=B/'modules/services/logic/SalonService.cs'
 generated=out/'SalonAppearanceWardrobeMembers.cs';generated.write_text('using System;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.SimIFace;using Sims3.SimIFace.CAS;namespace Elanvr.OpenForBusiness{public static partial class ClothingCollection{'+member(wardrobe,'public static SimOutfit DefaultOutfit(')+'}public static class ClothingOutfits{'+member(outfits,'public static OutfitCategories NativeCategory(')+'}public static class EmployeeUniforms{'+member(uniforms,'private static int Find(')+'public static int Index(SimDescription d,StaffData e){return Find(d,e);}}}',encoding='utf8')
 admission_host=out/'SalonAdmissionSource.cs';admission_host.write_text('using Sims3.Gameplay.Actors;namespace Elanvr.OpenForBusiness{public static class SalonAdmissionSource{'+member(service,'public static bool EligibleCustomer(')+'}}',encoding='utf8')
 def compile_run(src,output,test_source=test,boundary_source=boundary):
  exe=out/(output+'.exe');parts=[test_source,src,generated]+([boundary_source,admission_host]if boundary_source else[])
  r=subprocess.run([str(CSC),'/nologo','/define:GAME','/out:'+str(exe),*map(str,parts)],capture_output=True,text=True)
  if r.returncode:raise RuntimeError(r.stdout+r.stderr)
  return subprocess.run([str(exe)],capture_output=True,text=True)
 r=compile_run(source,'SalonAppearanceEligibilityTests');print(r.stdout,r.stderr);assert r.returncode==0,r.stdout+r.stderr
 reports={'eligibility':dict(output=r.stdout,checks=int(re.search(r'(\d+) appearance',r.stdout)[1]))};negatives=[]
 mutations=[('fake_failed_unchanged','bool unchanged=!choose && !failed && !forceRandom;','bool unchanged=!choose;'),('dispose_uncaptured_snapshot','if(!HasSnapshot)return;',''),('eager_snapshot','AppearanceChange change=new AppearanceChange(customer,false);','AppearanceChange change=new AppearanceChange(customer,true);'),('unchanged_edit_gate','if(!editing)return null;',''),('bot_identity_gate','if(description.IsEP11Bot)return "bot_customer";','')]
 raw=source.read_text(encoding='utf8')
 for name,before,after in mutations:
  assert before in raw,name
  p=out/(name+'.cs');p.write_text(raw.replace(before,after),encoding='utf8');r=compile_run(p,name);assert r.returncode!=0,'Negative accepted: '+name;negatives.append(dict(name=name,rejected=True,output=r.stdout+r.stderr,sha256=sha(p)))
 baseline=a.stage/'baseline/sources/src/SalonAppearance.cs';assert baseline.exists()
 r=compile_run(baseline,'frozen_0289');assert r.returncode!=0,'Frozen0.28.9 appearance unexpectedly passed no-snapshot eligibility regression';negatives.append(dict(name='frozen_0_28_9',rejected=True,output=r.stdout+r.stderr,sha256=sha(baseline)))
 legacy=B/'tests/SalonAppearanceModalTests.cs';r=compile_run(source,'SalonAppearanceModalTests',legacy,None);print(r.stdout,r.stderr);assert r.returncode==0,r.stdout+r.stderr;reports['appearance_transaction']=dict(output=r.stdout,checks=int(re.search(r'(\d+) checks passed',r.stdout)[1]))
 refs=['mscorlib','System','System.Xml','Sims3GameplaySystems','Sims3GameplayObjects','Sims3StoreObjects','UI','SimIFace','ScriptCore','Sims3Metadata'];dll=out/'SalonAppearance.probe.dll';cmd=[str(CSC),'/nologo','/noconfig','/nostdlib+','/target:library','/define:GAME','/out:'+str(dll)]+['/reference:'+str(B/'local_refs'/f'{n}.dll')for n in refs]+['/reference:'+str(B/'build/Elanvr_OpenForBusiness.dll'),str(source),str(B/'ui/salon/scripts/SalonAppearanceDialog.cs')];r=subprocess.run(cmd,capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 inputs=[source,test,boundary,wardrobe,outfits,uniforms,service,generated,admission_host,legacy,Path(__file__)];report=dict(status='PASS',reports=reports,negative_controls=negatives,inputs={str(p):sha(p)for p in inputs},native_reference_compile=True,native_references={n:sha(B/'local_refs'/f'{n}.dll')for n in refs},probe_assembly_sha256=sha(dll),native_game_executed=False,boundaries='Production SalonAppearance transaction compiled unchanged against explicit native outfit/builder/UI doubles. Tests forbid color and wardrobe snapshot reads and observe actual state/cache/metadata preservation for no-op success; no native CAS rendering or live service execution asserted.')
 (a.stage/'appearance_eligibility_verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('0.28.10 appearance eligibility PASS; frozen0.28.9 and five mutated regressions rejected')
if __name__=='__main__':main()
