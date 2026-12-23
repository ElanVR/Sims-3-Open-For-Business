"""0.36.24 on the EXACT 0.36.23 package: hired staff, community waiters, salon chairs.

Bench runs 20261204 (hired_restaurant, hired_salon, employees):
- community (unowned) restaurants now staff waiters with TS2's rule from
  "Calc - Podium - Num Servers (w/ obj)" (7F38AAD5:2061, BCON 0x1001 [7,3]):
  1 + min(floor(tables/7), 3); one host; one chef per stove (unchanged);
- salon customers pick the free staffed chair with the fewest customers waiting
  (all of them queued at chair 1 and the second stylist idled);
- Notify, employee orders and the business sign are traced (diagnostics only).

Replaces only the DLL (compile.py + 59-suite gate). Every other resource stays
byte-identical. One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/business_bench_0_36_24');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.24')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.23/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='92764127465c9b9a2601cf8c7d8e2951e200a532e2bfbb36a83c3c327b9741d4'
EXPECTED_CHANGED={'modules/clothing/logic/ClothingCommunity.cs','modules/core/interactions/Interactions.cs','modules/core/lifecycle/Bootstrap.cs','modules/services/logic/SalonService.cs','modules/shared/employees/EmployeeManagement.cs','modules/shared/employees/EmployeeOrder.cs'}
BEFORE='bench 11-14 (20261204): hired_salon, hired_restaurant, employees'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.24.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 base=dict(original);extra={}
 writer.pack(base,extra,script,replacement,pending)
 count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(original)
 report=dict(status='PASS',version='0.36.24',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.36.24.0',resources=count,replaced_resources=1,added_resources=0,
  unchanged_previous_resources=len(original)-1,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,
  ts2_reference=['TS2 unowned restaurant waiters: 1+min(tables/7,3) (Dining - Podium 2061, BCON 0x1001 [7,3])','TS2 customers go to a free staffed salon chair','TS2 hired host, chef, waiter and stylist work and are paid while on duty'],
  in_game_bench=dict(before=BEFORE),
  limits=['Hire and wage dialogs, CAS for clothing/salon, pet selector and workbench name dialogs: native validation by the user.','The waiter formula applies only to unowned (community) restaurants; owned lots keep the player-assigned staff.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced; every other resource byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
