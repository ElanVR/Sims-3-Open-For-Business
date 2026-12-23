"""Full replacement; only Servo CAS bindings, private inputs and version change."""
from pathlib import Path
import json,sys
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
from build_servo_compositor_0357 import STAGE,BASE,HASH,sha
from research_workbenches_0350 import dump
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.7')

def read(p):return json.loads(p.read_text(encoding='utf8'))
def main():
 assets=read(STAGE/'assets_manifest.json');proof=read(STAGE/'verification.json');appearance=read(STAGE/'tests/appearance_verification.json')
 assert proof['status']==appearance['status']=='PASS' and proof['resources']==4 and proof['added']==2 and proof['native_bond_slots']==84
 for report in [proof,appearance]:
  for name,h in report['sources'].items():assert sha(ROOT/name)==h,name
 writer.VERSION='0.35.7.0';writer.BASE=BASE;assert sha(BASE)==HASH
 original=writer.table(BASE);assert len(original)==6987
 script,=[k for k in original if k[0]==writer.SCRIPT];dll,dll_hash,stamp=writer.check_build();replacement=script_resource(dll);extra={}
 for row in assets['resources']:
  key=tuple(row[k] for k in ['type','group','instance']);path=Path(row['file'])
  assert key not in extra and sha(path)==row['sha256'] and row['added']==(key not in original)
  if key in original:assert key[0]==0x034aeecb
  else:assert key[0] in (0x00b2d882,0x0355e0a6)
  extra[key]=path.read_bytes()
 assert len(extra)==4 and len(extra.keys()-original.keys())==2
 preserved={k:e for k,e in original.items() if k not in extra};assert len(preserved)==6985
 OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists()
 pending=package.with_suffix('.package.pending');writer.pack(preserved,extra,script,replacement,pending)
 count=writer.round_trip(pending,preserved,extra,script,replacement);assert count==6989
 report=dict(status='PASS',version='0.35.7',package_sha256=sha(pending),assembly_sha256=dll_hash,base_sha256=HASH,
  resources=count,replaced_resources=3,unchanged_previous_resources=len(preserved)-1,added_resources=2,
  regression_suites=stamp['test_suites'],focused_checks=proof['checks'],appearance_checks=17,native_game_executed=False,
  production_source_hashes={r['new']:sha(ROOT/r['new']) for r in project.current_sources()},
  asset_manifest_sha256=sha(STAGE/'assets_manifest.json'),servo_appearance_revision=5,workbenches_clips=527,workbenches_graphs=47,
  hand_target_separation=proof['hand_target_separation'],native_bond_slots=84,
  original_geometry_skin_clips_and_textures_preserved=True)
 pending.rename(package);dump(package.with_suffix('.manifest.json'),report)
 dump(OUT/'verification.json',{k:v for k,v in report.items() if k!='production_source_hashes'})
 print(json.dumps({k:v for k,v in report.items() if k!='production_source_hashes'},indent=2));print(package)
if __name__=='__main__':main()
