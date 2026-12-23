"""One full package replacement; preserve all non-script resources byte-for-byte."""
from pathlib import Path
import json,sys,hashlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
STAGE=Path('D:/TS3_Modding_Build/OFB/robot_debug_0_35_13')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.12/Elanvr_OpenForBusiness_TS3.package')
HASH='11ea89737a33b6a520e20dbb163507dee695876f1ca4ab3a65cc7952268caa26'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.13')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 proof=json.loads((STAGE/'verification.json').read_text());regression=json.loads((STAGE/'regression.json').read_text());assert proof['status']=='PASS' and len(proof['negative_controls'])==4 and regression['status']=='PASS' and regression['gates']==7
 for name,h in proof['sources'].items():assert sha(ROOT/name)==h,name
 assert proof['assembly_sha256']==sha(ROOT/'build/Elanvr_OpenForBusiness.dll')
 writer.VERSION='0.35.13.0';writer.BASE=BASE;assert sha(BASE)==HASH;original=writer.table(BASE);script,=[k for k in original if k[0]==writer.SCRIPT];dll,dll_hash,stamp=writer.check_build();replacement=script_resource(dll)
 OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists();pending=package.with_suffix('.package.pending');writer.pack(original,{},script,replacement,pending);count=writer.round_trip(pending,original,{},script,replacement);assert count==6989
 report=dict(status='PASS',version='0.35.13',package_sha256=sha(pending),assembly_sha256=dll_hash,base_sha256=HASH,resources=count,replaced_resources=1,unchanged_previous_resources=count-1,added_resources=0,regression_suites=stamp['test_suites'],robot_gates=regression,diagnostic_result=proof['result'],compiled_hooks=proof['compiled_hooks'],native_game_executed=False,native_robot_cause_established=False,servo_appearance_revision=5,production_source_hashes={r['new']:sha(ROOT/r['new']) for r in project.current_sources()})
 pending.rename(package);package.with_suffix('.manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');(OUT/'verification.json').write_text(json.dumps({k:v for k,v in report.items() if k!='production_source_hashes'},indent=2)+'\n',encoding='utf8');print(package);print(report['package_sha256'])
if __name__=='__main__':main()
