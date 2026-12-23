"""0.36.5 (host greeting handshake fix) full replacement on the EXACT 0.36.4 package.

Replaces only the DLL (route separation of the greeting with a child) and the
four Show-To-Table/Network handshake CLIPs rebuilt by
tools/fix_handshake_orientation_0365.py (same instances). Every other
resource, including graphs and all 23 STBL, stays byte-identical. One complete
.package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,os,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/host_greeting_0_36_5');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.5')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.4/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='1ed79cde7579dd00820622c9d8e0b84ef0ed29ea1c50697f1b3b09072227e344'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/shared/socials/OriginalBusinessSocial.cs','modules/restaurant/logic/RestaurantPeers.cs','modules/restaurant/logic/RestaurantRules.cs'}
CLIP=0x6b20c4f3
def read(p):return json.loads(p.read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def sha(p):return writer.digest(p)
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:sha(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.5.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 proof=read(S/'verify_results.json');assert proof['passed']and all(proof['negatives_rejected'])
 clips=read(S/'clips.json');extra={}
 for row in clips:
  key,=[k for k in original if k[0]==CLIP and k[2]==row['instance']]
  raw=(S/'scene'/row['file']).read_bytes();assert hashlib.sha256(raw).hexdigest()==row['sha256']
  extra[key]=raw
 assert len(extra)==4
 from dbpf import read_resource
 for row in clips:
  key,=[k for k in original if k[0]==CLIP and k[2]==row['instance']]
  assert hashlib.sha256(read_resource(BASE,original[key])).hexdigest()==row['replaces_sha256'],row['name']
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack({k:e for k,e in original.items()if k not in extra},extra,script,replacement,pending)
 count=writer.round_trip(pending,{k:e for k,e in original.items()if k not in extra},extra,script,replacement);assert count==len(original)
 report=dict(status='PASS',version='0.36.5',package_sha256=sha(pending),assembly_sha256=dllhash,resources=count,replaced_resources=5,added_resources=0,
  unchanged_previous_resources=len(original)-5,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,targeted_tests=dict(host_greeting=dict(file=str(S/'verify_results.json'),sha256=sha(S/'verify_results.json'))),
  replaced_clips=[dict(name=r['name'],instance=r['instance'],sha256=r['sha256'],replaces_sha256=r['replaces_sha256'])for r in clips],
  limits=['Renders are diagnostic, not game captures; native routing tolerance and the in-game contact need validation.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 doc=B/'docs/SALUDO_RECEPCIONISTA_0_36_5.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 pv=R/'previews';pv.mkdir(exist_ok=True)
 for f in (B/'build/handshake_review').glob('saludo_*_antes_despues.gif'):shutil.copy2(f,pv/f.name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL + 4 CLIP replaced; previous resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
