"""Complete package: rear repair contacts and original Servo recovery effects."""
from pathlib import Path
import sys,json
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/servo_arms_0_35_38');OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.38')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.37/Elanvr_OpenForBusiness_TS3.package');BASE_HASH='4d83853338c1cb80856035f1b2329f5fff0b0c521a7c40bb8bca627baa191bb2'
def read(p):return json.loads(p.read_text(encoding='utf8'))
def main():
 proof=read(S/'verification.json');reg=read(S/'regression.json');assert proof['status']=='PASS'and reg['status']=='PASS'and reg['gates']==9
 for n,h in proof['sources'].items():assert writer.digest(ROOT/n)==h,n
 assert all(writer.digest(ROOT/n)==h for n,h in read(S/'frozen_inputs.json').items())
 sources={r['new']:writer.digest(ROOT/r['new'])for r in project.current_sources()};prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes'];assert set(sources)==set(prior)
 changed=[n for n,h in sources.items()if prior.get(n)!=h];expected={'modules/core/lifecycle/Bootstrap.cs','modules/services/crafting/WorkbenchRobotDiagnostics.cs','modules/services/crafting/WorkbenchServoRunOverlay.cs'};assert set(changed)==expected,changed
 writer.VERSION='0.35.38.0';writer.BASE=BASE;assert writer.digest(BASE)==BASE_HASH;original=writer.table(BASE);script,=[k for k in original if k[0]==writer.SCRIPT];dll,dll_hash,stamp=writer.check_build();assert proof['assembly_sha256']==dll_hash
 replacement=script_resource(dll);OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists();pending=package.with_suffix('.package.pending');extra={}
 for row in read(S/'assets_manifest.json')['resources']:
  key=row['type'],row['group'],row['instance'];p=S/'assets'/row['file'];assert (key not in original)==row.get('added',False) and writer.digest(p)==row['sha256'];extra[key]=p.read_bytes()
 assert len(extra)==4
 writer.pack({k:e for k,e in original.items()if k not in extra},extra,script,replacement,pending);count=writer.round_trip(pending,original,extra,script,replacement);assert count==7063
 report=dict(status='PASS',version='0.35.38',package_sha256=writer.digest(pending),assembly_sha256=dll_hash,resources=count,replaced_resources=1,added_resources=4,unchanged_previous_resources=7058,base=str(BASE),base_sha256=BASE_HASH,regression_suites=stamp['test_suites'],native_game_executed=False,changed_source_files=changed,verification=proof,regression=reg,production_source_hashes=sources,frozen_inputs_sha256=writer.digest(S/'frozen_inputs.json'))
 pending.rename(package);package.with_suffix('.manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print('PASS:7063 resources;7058 previous resources identical; DLL and four private resources.');print(report['package_sha256'])
if __name__=='__main__':main()
