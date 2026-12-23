"""One full package: Servo water cycle and four private original-motion resources."""
from pathlib import Path
import sys,json
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/servo_water_0_35_28');OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.28')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.27/Elanvr_OpenForBusiness_TS3.package');BASE_HASH='466d94c215980bf8451e0357130c7cb1056fa949573010c53a7ded5f5765d40a'
def read(p):return json.loads(p.read_text(encoding='utf8'))
def main():
 proof=read(S/'verification.json');reg=read(S/'regression.json');assert proof['status']=='PASS'and reg['status']=='PASS'and reg['gates']==9
 for n,h in proof['sources'].items():assert writer.digest(ROOT/n)==h,n
 frozen=read(S/'frozen_inputs.json');assert all(writer.digest(ROOT/n)==h for n,h in frozen.items())
 sources={r['new']:writer.digest(ROOT/r['new'])for r in project.current_sources()};prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 changed=[n for n,h in sources.items()if n not in prior or prior[n]!=h]
 expected={'modules/core/lifecycle/Bootstrap.cs','modules/services/crafting/WorkbenchServoNeeds.cs','modules/services/crafting/WorkbenchServoFault.cs','modules/services/crafting/WorkbenchServoCommand.cs','modules/services/crafting/WorkbenchServoDischarge.cs','modules/services/crafting/WorkbenchServoWater.cs','modules/services/crafting/WorkbenchPlay.cs','modules/services/crafting/WorkbenchServoRescue.cs','modules/services/crafting/WorkbenchProducts.cs'}
 assert set(changed)==expected,(changed,expected)
 assert set(sources)-set(prior)=={'modules/services/crafting/WorkbenchServoWater.cs','modules/services/crafting/WorkbenchServoDischarge.cs','modules/services/crafting/WorkbenchServoRescue.cs'}
 writer.VERSION='0.35.28.0';writer.BASE=BASE;assert writer.digest(BASE)==BASE_HASH;original=writer.table(BASE);script,=[k for k in original if k[0]==writer.SCRIPT];dll,dll_hash,stamp=writer.check_build();assert proof['assembly_sha256']==dll_hash
 assets=read(S/'assets_manifest.json');extra={}
 for row in assets['resources']:
  key=row['type'],row['group'],row['instance'];p=S/'assets'/row['file'];assert key not in original and key not in extra and writer.digest(p)==row['sha256'];extra[key]=p.read_bytes()
 assert len(extra)==4;replacement=script_resource(dll);OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists();pending=package.with_suffix('.package.pending')
 writer.pack(original,extra,script,replacement,pending);count=writer.round_trip(pending,original,extra,script,replacement);assert count==7046
 report=dict(status='PASS',version='0.35.28',package_sha256=writer.digest(pending),assembly_sha256=dll_hash,resources=count,replaced_resources=1,added_resources=4,unchanged_previous_resources=7041,base=str(BASE),base_sha256=BASE_HASH,regression_suites=stamp['test_suites'],native_game_executed=False,changed_source_files=changed,verification=proof,regression=reg,production_source_hashes=sources,frozen_inputs_sha256=writer.digest(S/'frozen_inputs.json'),added_assets=assets['resources'],original_electrocution_type=2)
 pending.rename(package);package.with_suffix('.manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print('PASS:7046 resources;7041 previous resources identical.');print('SHA256:',report['package_sha256']);print(package)
if __name__=='__main__':main()
