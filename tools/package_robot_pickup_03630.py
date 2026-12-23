"""0.36.30 on the EXACT 0.36.29 package: a switched-off workbench robot moves in Buy mode.

User report: robots say "No se puede mover objeto en uso" even when off and unused;
only "moveobjects on" moves them. The dock also wanted RobotBusy=false and its body
in the slot; an off robot with its body away got a return-home run every pulse, so
the base refused forever. Off, no food trip, no Sim user and not in progress is now
enough; pickup stows the body in its base. Stale use lists are cleared on load.
tools/verify_robot_pickup_03630.py checks it.

Replaces only the DLL. Every other resource stays byte-identical.
One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/robot_pickup_0_36_30');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.30')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.29/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='4a307e959d97dba34f869ebead9fecc4e6c19302c6ec0632b4db4717e15cab63'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/services/crafting/WorkbenchObjects.cs'}
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.30.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 import verify_text_catalog_03626 as catalog_check
 assert catalog_check.main()==0,'Localizable literal missing from the catalog'
 import verify_salon_timeout_03627 as timeout_check
 assert timeout_check.main()==0,'Salon phase limit shorter than its clips'
 import verify_restaurant_peer_yield_03628 as peer_check
 assert peer_check.main()==0,'Table wait does not yield to the queued peer scene'
 import verify_restaurant_umbrella_03629 as umbrella_check
 assert umbrella_check.main()==0,'Restaurant work does not fold the umbrella'
 import verify_robot_pickup_03630 as robot_check
 assert robot_check.main()==0,'Switched-off robot still refuses Buy mode pickup'
 extra={}
 added=0
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 base={k:e for k,e in original.items()if k not in extra}
 writer.pack(base,extra,script,replacement,pending)
 count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(original)
 report=dict(status='PASS',version='0.36.30',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.36.30.0',resources=count,replaced_resources=1,added_resources=added,
  unchanged_previous_resources=len(original)-1,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,
  targeted_tests=dict(text_catalog='tools/verify_text_catalog_03626.py',salon_timeout='tools/verify_salon_timeout_03627.py',peer_yield='tools/verify_restaurant_peer_yield_03628.py',umbrella='tools/verify_restaurant_umbrella_03629.py',robot_pickup='tools/verify_robot_pickup_03630.py: off robot pickup no longer needs RobotBusy=false or the body in its slot; old rule control refuses'),
  locale_tables_changed=0,
  evidence=['User report: off, unused robots refuse Buy mode pickup ("objeto en uso"); moveobjects on moves them','Sims3GameplaySystems IL: LotManager.HandToolAllowUserPickup -> HandToolAllowUserPickupBase -> IsSafeToDelete -> HandToolAllowUserPickup; FirePit+FirePitChair returns false yet the fire pit moves (children are not asked)','WorkbenchRobotWorker.Pulse schedules a return-home run (RobotBusy=true) for an off dock whose body is away'],
  limits=['Native Buy mode pickup of an off robot not exercised by the bench; confirm in game.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 doc=B/'docs/ROBOTS_MOVER_0_36_30.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced; previous resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
