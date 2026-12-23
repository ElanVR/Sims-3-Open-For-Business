"""One complete reversible package; only MunchieBot receives an experimental profile."""
from pathlib import Path
import json,sys
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/munchie_lift_0_35_22');OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.22')
def read(p):return json.loads(p.read_text(encoding='utf8'))
def main():
 assets=read(S/'assets_manifest.json');proofs={n:read(S/(n+'.json'))for n in ['asset_verification','profile_verification','recovery_verification','controller_verification','regression']};assert all(p['status']=='PASS'for p in proofs.values()) and proofs['regression']['gates']==9
 for p in [assets,*proofs.values()]:
  for n,h in p.get('sources',{}).items():assert writer.digest(ROOT/n)==h,n
 frozen=read(S/'frozen_inputs.json');assert all(writer.digest(ROOT/n)==h for n,h in frozen.items()),'frozen inputs changed'
 writer.VERSION='0.35.22.0';writer.BASE=Path(assets['base']);assert writer.digest(writer.BASE)==assets['base_sha256'];original=writer.table(writer.BASE);script,=[k for k in original if k[0]==writer.SCRIPT];dll,dll_hash,stamp=writer.check_build();assert proofs['profile_verification']['assembly_sha256']==dll_hash;replacement=script_resource(dll);extra={}
 for row in assets['resources']:
  key=tuple(row[k]for k in ['type','group','instance']);p=Path(row['file']);assert key not in original and key not in extra and writer.digest(p)==row['sha256'];extra[key]=p.read_bytes()
 assert len(extra)==27;OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists();pending=package.with_suffix('.package.pending');writer.pack(original,extra,script,replacement,pending);count=writer.round_trip(pending,original,extra,script,replacement);assert count==7035
 report=dict(status='PASS',version='0.35.22',package_sha256=writer.digest(pending),assembly_sha256=dll_hash,resources=count,replaced_resources=1,added_resources=27,unchanged_previous_resources=len(original)-1,base=str(writer.BASE),base_sha256=assets['base_sha256'],regression_suites=stamp['test_suites'],native_game_executed=False,munchie_only=True,sentry_03521_assets_preserved=True,single_object=True,private_lift_rig=assets['rig'],private_graph=assets['graph'],lift=assets['height'],other_robots_03521_profiles_preserved=True,servo_appearance_revision=5,verification=proofs,production_source_hashes={r['new']:writer.digest(ROOT/r['new'])for r in project.current_sources()},frozen_inputs_sha256=writer.digest(S/'frozen_inputs.json'))
 pending.rename(package);package.with_suffix('.manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print('PASS:7035 resources;7007 previous resources identical;27 private additions and one script replacement.');print('SHA256:',report['package_sha256']);print(package)
if __name__=='__main__':main()
