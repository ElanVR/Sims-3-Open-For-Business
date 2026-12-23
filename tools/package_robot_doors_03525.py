"""One full replacement, only pursuit code and startup version change."""
from pathlib import Path
import sys,json
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/robot_doors_0_35_25');OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.25')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.24/Elanvr_OpenForBusiness_TS3.package');BASE_HASH='21a4d71664cf12b458db28cb0bf673c1638cf62abb9c16d8002863b00a38d45a'
def read(p):return json.loads(p.read_text(encoding='utf8'))
def main():
 proofs={n:read(S/(n+'.json'))for n in ['tracking_verification','retry_verification','shock_verification','profile_verification','recovery_verification','controller_verification','regression']};assert all(p['status']=='PASS'for p in proofs.values())and proofs['regression']['gates']==9
 for p in proofs.values():
  for n,h in p.get('sources',{}).items():assert writer.digest(ROOT/n)==h,n
 frozen=read(S/'frozen_inputs.json');assert all(writer.digest(ROOT/n)==h for n,h in frozen.items())
 sources={r['new']:writer.digest(ROOT/r['new'])for r in project.current_sources()};prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes'];assert sources.keys()==prior.keys()
 changed=[n for n,h in sources.items()if h!=prior[n]];assert set(changed)=={'modules/core/lifecycle/Bootstrap.cs','modules/services/crafting/WorkbenchRobotRouting.cs','modules/services/crafting/WorkbenchRobotWorker.cs','modules/services/crafting/WorkbenchRobotPuddles.cs'}
 writer.VERSION='0.35.25.0';writer.BASE=BASE;assert writer.digest(BASE)==BASE_HASH;original=writer.table(BASE);script,=[k for k in original if k[0]==writer.SCRIPT];dll,dll_hash,stamp=writer.check_build()
 assert all(p.get('assembly_sha256',dll_hash)==dll_hash for p in proofs.values());replacement=script_resource(dll)
 OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists();pending=package.with_suffix('.package.pending');writer.pack(original,{},script,replacement,pending);count=writer.round_trip(pending,original,{},script,replacement);assert count==7042
 report=dict(status='PASS',version='0.35.25',package_sha256=writer.digest(pending),assembly_sha256=dll_hash,resources=count,replaced_resources=1,added_resources=0,unchanged_previous_resources=count-1,base=str(BASE),base_sha256=BASE_HASH,regression_suites=stamp['test_suites'],native_game_executed=False,ground_access_and_retry_only=True,flight_and_shock_resources_preserved=True,changed_source_files=changed,verification=proofs,production_source_hashes=sources,frozen_inputs_sha256=writer.digest(S/'frozen_inputs.json'))
 pending.rename(package);package.with_suffix('.manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print('PASS:7042 resources;7041 previous resources identical; only script replaced.');print('SHA256:',report['package_sha256']);print(package)
if __name__=='__main__':main()
