"""Single reversible replacement; all previous non-script resources untouched."""
from pathlib import Path
import json,sys
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/robot_split_0_35_19');OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.19')
def read(p):return json.loads(p.read_text(encoding='utf8'))
def main():
 assets=read(S/'assets_manifest.json');proofs={n:read(S/(n+'.json'))for n in ['visual_verification','asset_verification','controller_verification','regression']}
 assert all(p['status']=='PASS'for p in proofs.values()) and len(proofs['visual_verification']['negative_controls'])==7 and proofs['regression']['gates']==9
 for p in [assets,*proofs.values()]:
  for path,value in p.get('sources',{}).items():assert writer.digest(ROOT/path)==value,(path,'source changed after verification')
 freeze=read(S/'frozen_inputs.json');assert all(writer.digest(ROOT/name)==h for name,h in freeze.items()),'inputs changed during final verification'
 writer.VERSION='0.35.19.0';writer.BASE=Path(assets['base']);assert writer.digest(writer.BASE)==assets['base_sha256']
 original=writer.table(writer.BASE);script,=[k for k in original if k[0]==writer.SCRIPT];dll,dll_hash,stamp=writer.check_build();replacement=script_resource(dll)
 assert proofs['asset_verification']['assembly_sha256']==dll_hash
 extra={}
 for r in assets['resources']:
  key=tuple(r[k]for k in ['type','group','instance']);p=Path(r['file']);assert key not in original and key not in extra and writer.digest(p)==r['sha256'];extra[key]=p.read_bytes()
 assert len(extra)==7;OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists();pending=package.with_suffix('.package.pending')
 writer.pack(original,extra,script,replacement,pending);count=writer.round_trip(pending,original,extra,script,replacement);assert count==6996
 report=dict(status='PASS',version='0.35.19',package_sha256=writer.digest(pending),assembly_sha256=dll_hash,resources=count,replaced_resources=1,added_resources=7,unchanged_previous_resources=len(original)-1,base=str(writer.BASE),base_sha256=assets['base_sha256'],regression_suites=stamp['test_suites'],native_game_executed=False,split_robots=[16,17],native_steering_definitions_preserved=True,servo_appearance_revision=5,verification=proofs,production_source_hashes={r['new']:writer.digest(ROOT/r['new'])for r in project.current_sources()},frozen_inputs_sha256=writer.digest(S/'frozen_inputs.json'))
 pending.rename(package);package.with_suffix('.manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');(OUT/'verification.json').write_text(json.dumps({k:v for k,v in report.items()if k!='production_source_hashes'},indent=2)+'\n',encoding='utf8');print('PASS: 6996 resources; 6988 previous resources identical; 7 private additions; one script replaced.');print('SHA256:',report['package_sha256']);print(package)
if __name__=='__main__':main()
