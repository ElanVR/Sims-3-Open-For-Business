"""0.36.20 on the EXACT 0.36.19 package: a served dish belongs to its diner (TS2).

Bench run 20261203_101631 (0.36.19): Bruno left the podium queue after the
original 45 polls but stayed on the lot; 150 sim minutes later, starving, TS3
autonomy picked up Carla's served plate and ate it. Carla's Eat then failed
forever (plate no longer in her slot) and the game looked frozen.

TS2 dish 7F3C9675:2003 'Interaction - Eat - TEST' and 2005 'Interaction -
Clean Up - TEST' both fail on 2066 'Test - Dish - In Use?': only the diner it
was served to (and the staff) can use a dish in use. The restaurant now
registers that rule with BusinessUseRules: native menus of a reserved dish are
wrapped (autonomy and the player cannot choose another table's dish) and the
existing queue observer removes any foreign action that bypasses the test.
BusinessSession.Remove also traces whether the GoHome it pushes is queued
(Bruno's GoHome disappeared without trace).

Replaces only the DLL (compile.py + 59-suite gate). Every other resource stays
byte-identical. One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/dish_owner_0_36_20');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.20')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.19/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='3d6d633e22ec9efb4b2900976c0348ca24e2f331a0778aeacfef028993023fce'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/core/business/BusinessUseRules.cs','modules/core/business/BusinessSession.cs','modules/restaurant/logic/RestaurantService.cs'}
BEFORE='D:/TS3_Modding_Diagnostics/test_bench/20261203_101631'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.20.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 base=dict(original);extra={}
 writer.pack(base,extra,script,replacement,pending)
 count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(original)
 report=dict(status='PASS',version='0.36.20',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.36.20.0',resources=count,replaced_resources=1,added_resources=0,
  unchanged_previous_resources=len(original)-1,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,
  ts2_reference=['7F3C9675:2003 Interaction - Eat - TEST fails on 2066 Test - Dish - In Use?','7F3C9675:2005 Interaction - Clean Up - TEST fails on 2066'],
  in_game_bench=dict(before=BEFORE),
  limits=['Why the released guest GoHome vanished is only traced, not yet fixed.','No recovery if a reserved dish is lost by other means (cannot happen in TS2).'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced; every other resource byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
