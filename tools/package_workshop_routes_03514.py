"""One replacement for robot locomotion and completed-product access."""
from pathlib import Path
import json,sys,hashlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
STAGE=Path('D:/TS3_Modding_Build/OFB/robot_fixes_0_35_14')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.13/Elanvr_OpenForBusiness_TS3.package')
HASH='9e94e69390032bd7736284b1900374a0e72e7ddf175e7066eddbf49a570029bf'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.14')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 proof=json.loads((STAGE/'verification.json').read_text());regression=json.loads((STAGE/'regression.json').read_text());assert proof['status']=='PASS' and len(proof['negative_controls'])==5 and regression['status']=='PASS' and regression['gates']==9
 for name,h in proof['sources'].items():assert sha(ROOT/name)==h,name
 assert proof['assembly_sha256']==sha(ROOT/'build/Elanvr_OpenForBusiness.dll')
 writer.VERSION='0.35.14.0';writer.BASE=BASE;assert sha(BASE)==HASH;original=writer.table(BASE);script,=[k for k in original if k[0]==writer.SCRIPT];dll,dll_hash,stamp=writer.check_build();replacement=script_resource(dll)
 OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists();pending=package.with_suffix('.package.pending');writer.pack(original,{},script,replacement,pending);count=writer.round_trip(pending,original,{},script,replacement);assert count==6989
 report=dict(status='PASS',version='0.35.14',package_sha256=sha(pending),assembly_sha256=dll_hash,base_sha256=HASH,resources=count,replaced_resources=1,unchanged_previous_resources=count-1,added_resources=0,regression_suites=stamp['test_suites'],robot_gates=regression,diagnostic_result=proof['result'],compiled_hooks=proof['compiled_hooks'],native_game_executed=False,native_route_validation='pending_user_test',faults_corrected=['zero_native_route_classification','unconditional_follower_on_empty_plan','collecting_requires_manufacturing_slot'],servo_appearance_revision=5,production_source_hashes={r['new']:sha(ROOT/r['new']) for r in project.current_sources()})
 pending.rename(package);package.with_suffix('.manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');(OUT/'verification.json').write_text(json.dumps({k:v for k,v in report.items() if k!='production_source_hashes'},indent=2)+'\n',encoding='utf8');print(package);print(report['package_sha256'])
if __name__=='__main__':main()
