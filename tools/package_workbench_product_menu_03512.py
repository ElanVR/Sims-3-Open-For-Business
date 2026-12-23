"""Full 0.35.12 replacement: only the verified script resource changes."""
from pathlib import Path
import json,sys,hashlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
STAGE=Path('D:/TS3_Modding_Build/OFB/workbench_interactions_0_35_12')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.11/Elanvr_OpenForBusiness_TS3.package')
HASH='0b8335e8a48889057b629c1fe17db37235ed33570d820a4fca99a3c31418037d'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.12')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 proof=json.loads((STAGE/'verification.json').read_text());assert proof['status']=='PASS' and len(proof['negative_controls'])==4
 for path,h in proof['sources'].items():assert sha(ROOT/path)==h,path
 service=json.loads((STAGE/'service/tests/service_verification.json').read_text());assert service['status']=='PASS' and len(service['negative_controls'])==6
 writer.VERSION='0.35.12.0';writer.BASE=BASE;assert sha(BASE)==HASH
 original=writer.table(BASE);script,=[k for k in original if k[0]==writer.SCRIPT];dll,dll_hash,stamp=writer.check_build();replacement=script_resource(dll)
 OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists();pending=package.with_suffix('.package.pending')
 writer.pack(original,{},script,replacement,pending);count=writer.round_trip(pending,original,{},script,replacement);assert count==6989
 report=dict(status='PASS',version='0.35.12',package_sha256=sha(pending),assembly_sha256=dll_hash,base_sha256=HASH,resources=count,replaced_resources=1,unchanged_previous_resources=count-1,added_resources=0,regression_suites=stamp['test_suites'],focused_result=proof['result'],service_result=service['result'],native_game_executed=False,servo_appearance_revision=5,production_source_hashes={r['new']:sha(ROOT/r['new']) for r in project.current_sources()})
 pending.rename(package);package.with_suffix('.manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');(OUT/'verification.json').write_text(json.dumps({k:v for k,v in report.items() if k!='production_source_hashes'},indent=2)+'\n',encoding='utf8');print(package);print(report['package_sha256'])
if __name__=='__main__':main()
