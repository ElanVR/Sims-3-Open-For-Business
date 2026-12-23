"""Full replacement; only toy-station rig/slots and DLL version change."""
from pathlib import Path
import json,sys
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
from build_toy_output_03511 import STAGE,BASE,HASH,sha
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.11')
def main():
 proof=json.loads((STAGE/'verification.json').read_text());assert proof['status']=='PASS' and proof['old_reset_rejected'] and proof['material_animation_preserved']
 for name,h in proof['sources'].items():assert sha(ROOT/name)==h,name
 writer.VERSION='0.35.11.0';writer.BASE=BASE;assert sha(BASE)==HASH;original=writer.table(BASE);script,=[k for k in original if k[0]==writer.SCRIPT];dll,dll_hash,stamp=writer.check_build();replacement=script_resource(dll);extra={}
 for row in json.loads((STAGE/'assets_manifest.json').read_text())['resources']:
  key=tuple(row[k] for k in ['type','group','instance']);assert key in original and key not in extra and sha(row['file'])==row['sha256'];extra[key]=Path(row['file']).read_bytes()
 assert len(extra)==2;preserved={k:e for k,e in original.items() if k not in extra};OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists();pending=package.with_suffix('.package.pending');writer.pack(preserved,extra,script,replacement,pending);count=writer.round_trip(pending,preserved,extra,script,replacement);assert count==6989
 report=dict(status='PASS',version='0.35.11',package_sha256=sha(pending),assembly_sha256=dll_hash,base_sha256=HASH,resources=count,replaced_resources=3,unchanged_previous_resources=count-3,added_resources=0,regression_suites=stamp['test_suites'],focused_checks=proof['checks'],native_game_executed=False,servo_appearance_revision=5,production_source_hashes={r['new']:sha(ROOT/r['new']) for r in project.current_sources()})
 pending.rename(package);package.with_suffix('.manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');(OUT/'verification.json').write_text(json.dumps({k:v for k,v in report.items() if k!='production_source_hashes'},indent=2)+'\n',encoding='utf8');print(package);print(report['package_sha256'])
if __name__=='__main__':main()
