"""One complete package; replace only S3SA after all verification gates."""
from pathlib import Path
import json,sys
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
from verify_servo_activation_0359 import STAGE,BASE,HASH,sha
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.9')
def main():
 proof=json.loads((STAGE/'verification.json').read_text());assert proof['status']=='PASS' and proof['previous_0358_rejected']
 for n,h in proof['sources'].items():assert sha(ROOT/n)==h,n
 writer.VERSION='0.35.9.0';writer.BASE=BASE;assert sha(BASE)==HASH;original=writer.table(BASE);script,=[k for k in original if k[0]==writer.SCRIPT]
 dll,dll_hash,stamp=writer.check_build();replacement=script_resource(dll);OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists();pending=package.with_suffix('.package.pending')
 writer.pack(original,{},script,replacement,pending);count=writer.round_trip(pending,original,{},script,replacement);assert count==6989
 report=dict(status='PASS',version='0.35.9',package_sha256=sha(pending),assembly_sha256=dll_hash,base_sha256=HASH,resources=count,replaced_resources=1,unchanged_previous_resources=count-1,added_resources=0,regression_suites=stamp['test_suites'],focused_result=proof['result'],native_game_executed=False,servo_appearance_revision=5,production_source_hashes={r['new']:sha(ROOT/r['new']) for r in project.current_sources()})
 pending.rename(package);package.with_suffix('.manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');(OUT/'verification.json').write_text(json.dumps({k:v for k,v in report.items() if k!='production_source_hashes'},indent=2)+'\n',encoding='utf8');print(package);print(report['package_sha256'])
if __name__=='__main__':main()
