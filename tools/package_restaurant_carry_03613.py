"""0.36.13 on the EXACT 0.36.12 package: no tray dip between pickup and carry.

In-game bench (docs/BANCO_DE_PRUEBAS_TS3.md, runs in
D:/TS3_Modding_Diagnostics/test_bench/): with 0.36.12 the waiter carried the
tray at the hip for the whole walk (run 20261202_103238). Closing the pickup
scene reset its driver, and that Reset also cancelled the carry overlay entered
on the pickup's last frame. Renewing the carry afterwards still left a ~0.75 s
dip (run 111150). Entering the carry only after the standing bridge made the
bridge itself lower the arm for ~2.3 s (run 112232). 0.36.13 keeps the 0.36.12
order (carry overlay before the bridge) and disposes the pickup scene driver
WITHOUT Reset: tray up from the last pickup frame through the walk (run 113656).

Replaces only the DLL (compile.py + 59-suite gate). Every other resource stays
byte-identical. One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/restaurant_carry_0_36_13');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.13')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.12/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='d032dfd80a72078ce955efc9a253928fd88b9292ada4a6e4529af1128f773ed7'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/restaurant/logic/RestaurantServiceScenes.cs'}
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.13.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 extra={};base=dict(original)
 writer.pack(base,extra,script,replacement,pending)
 count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(original)
 report=dict(status='PASS',version='0.36.13',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.36.13.0',resources=count,replaced_resources=1,added_resources=0,
  unchanged_previous_resources=count-1,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,
  change='Pickup scene keeps the 0.36.12 carry handoff (overlay entered on the last pickup frame, before the standing bridge) and disposes its scene driver without Reset, which cancelled the carry overlay; RestaurantTrayCarry.Place factored out of Enter.',
  in_game_bench=dict(fixed='D:/TS3_Modding_Diagnostics/test_bench/20261202_113656',baseline_03612='D:/TS3_Modding_Diagnostics/test_bench/20261202_103238',rejected=['20261202_104255 reassert','20261202_111150 renew (~0.75 s dip)','20261202_112232 carry after bridge (~2.3 s dip)']),limits=['Verified in TS3 with the isolated test bench (pickup -> carry -> walk -> release, clean world); full restaurant service with diners still pending native validation.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 doc=B/'docs/RESTAURANTE_LLEVAR_BANDEJA_0_36_13.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 pv=R/'previews';pv.mkdir(exist_ok=True)
 for f in [B/'previews/recoger_llevar_03613.png']:
  if f.exists():shutil.copy2(f,pv/f.name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced; every other resource byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
