"""Bounded Servo-only full package replacement, preserving all other resources."""
from pathlib import Path
import json,sys
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
from build_servo_skinning_0356 import STAGE,BASE,HASH,sha
from research_workbenches_0350 import dump
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.6')
def read(p):return json.loads(p.read_text(encoding='utf8'))
def main():
 assets=read(STAGE/'assets_manifest.json');proof=read(STAGE/'verification.json');appearance=read(STAGE/'tests/appearance_verification.json');assert proof['status']==appearance['status']=='PASS' and proof['resources']==18 and proof['native_skin_bones']==121
 for r in [proof,appearance]:
  for name,h in r['sources'].items():assert sha(ROOT/name)==h,name
 writer.VERSION='0.35.6.0';writer.BASE=BASE;assert sha(BASE)==HASH
 original=writer.table(BASE);script,=[k for k in original if k[0]==writer.SCRIPT];dll,dll_hash,stamp=writer.check_build();replacement=script_resource(dll);extra={}
 for r in assets['resources']:
  key=tuple(r[k] for k in ['type','group','instance']);path=Path(r['file']);assert key in original and key not in extra and sha(path)==r['sha256'];extra[key]=path.read_bytes()
 assert len(extra)==18
 preserved={k:e for k,e in original.items() if k not in extra};OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists();pending=package.with_suffix('.package.pending');writer.pack(preserved,extra,script,replacement,pending);count=writer.round_trip(pending,preserved,extra,script,replacement);assert count==len(original)==6987
 report=dict(status='PASS',version='0.35.6',package_sha256=sha(pending),assembly_sha256=dll_hash,base_sha256=HASH,resources=count,replaced_resources=19,unchanged_previous_resources=len(preserved)-1,added_resources=0,regression_suites=stamp['test_suites'],focused_checks=proof['checks'],native_game_executed=False,production_source_hashes={r['new']:sha(ROOT/r['new']) for r in project.current_sources()},asset_manifest_sha256=sha(STAGE/'assets_manifest.json'),servo_appearance_revision=4,workbenches_clips=527,workbenches_graphs=47)
 pending.rename(package);dump(package.with_suffix('.manifest.json'),report);dump(OUT/'verification.json',{k:v for k,v in report.items() if k!='production_source_hashes'});print(json.dumps({k:v for k,v in report.items() if k!='production_source_hashes'},indent=2));print(package)
if __name__=='__main__':main()
