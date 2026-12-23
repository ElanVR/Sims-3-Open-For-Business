"""One full replacement for owned restaurant trips, safe recovery and ranked delivery surfaces."""
from pathlib import Path
import sys,json
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/munchie_trip_0_35_27');OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.27')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.26/Elanvr_OpenForBusiness_TS3.package');BASE_HASH='7446980b06b526befd6b516a6b2f9f706a54cd5f987fc4fb7dd77a1a9d60c3c3'
def read(p):return json.loads(p.read_text(encoding='utf8'))
def main():
 proofs={n:read(S/(n+'.json'))for n in ['trip_verification','surface_verification','tracking_verification','retry_verification','shock_verification','profile_verification','recovery_verification','controller_verification','regression']};assert all(p['status']=='PASS'for p in proofs.values())and proofs['regression']['gates']==9
 for p in proofs.values():
  for n,h in p.get('sources',{}).items():assert writer.digest(ROOT/n)==h,n
 frozen=read(S/'frozen_inputs.json');assert all(writer.digest(ROOT/n)==h for n,h in frozen.items())
 sources={r['new']:writer.digest(ROOT/r['new'])for r in project.current_sources()};prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes'];assert set(sources)-set(prior)=={'modules/services/crafting/WorkbenchMunchieTrip.cs'} and set(prior).issubset(sources)
 changed=[n for n,h in sources.items()if n not in prior or h!=prior[n]];assert set(changed)=={'modules/services/crafting/WorkbenchObjects.cs', 'modules/services/crafting/WorkbenchRobots.cs', 'modules/services/crafting/WorkbenchRobotSpatial.cs', 'modules/services/crafting/WorkbenchMunchieDelivery.cs', 'modules/services/crafting/WorkbenchRobotWorker.cs', 'modules/core/lifecycle/Bootstrap.cs', 'modules/services/crafting/WorkbenchProducts.cs', 'modules/services/crafting/WorkbenchMunchieTrip.cs'}
 writer.VERSION='0.35.27.0';writer.BASE=BASE;assert writer.digest(BASE)==BASE_HASH;original=writer.table(BASE);script,=[k for k in original if k[0]==writer.SCRIPT];dll,dll_hash,stamp=writer.check_build()
 assert all(p.get('assembly_sha256',dll_hash)==dll_hash for p in proofs.values());replacement=script_resource(dll)
 OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists();pending=package.with_suffix('.package.pending');writer.pack(original,{},script,replacement,pending);count=writer.round_trip(pending,original,{},script,replacement);assert count==7042
 report=dict(status='PASS',version='0.35.27',package_sha256=writer.digest(pending),assembly_sha256=dll_hash,resources=count,replaced_resources=1,added_resources=0,unchanged_previous_resources=count-1,base=str(BASE),base_sha256=BASE_HASH,regression_suites=stamp['test_suites'],native_game_executed=False,munchie_restaurant_trip_and_surface_priority=True,payment_only_after_placement=True,flight_and_shock_resources_preserved=True,changed_source_files=changed,verification=proofs,production_source_hashes=sources,frozen_inputs_sha256=writer.digest(S/'frozen_inputs.json'))
 pending.rename(package);package.with_suffix('.manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print('PASS:7042 resources;7041 previous resources identical; only script replaced.');print('SHA256:',report['package_sha256']);print(package)
if __name__=='__main__':main()
