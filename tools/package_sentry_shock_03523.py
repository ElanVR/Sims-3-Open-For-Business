"""One complete package: original Sentry discharge, confirmed flight resources preserved."""
from pathlib import Path
import json,sys
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/sentry_shock_0_35_23');OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.23')
def read(p):return json.loads(p.read_text(encoding='utf8'))
def main():
 assets=read(S/'assets_manifest.json');proofs={n:read(S/(n+'.json'))for n in ['asset_verification','shock_verification','profile_verification','recovery_verification','controller_verification','regression']};assert all(p['status']=='PASS'for p in proofs.values()) and proofs['regression']['gates']==9
 for p in [assets,*proofs.values()]:
  for n,h in p.get('sources',{}).items():assert writer.digest(ROOT/n)==h,n
 frozen=read(S/'frozen_inputs.json');assert all(writer.digest(ROOT/n)==h for n,h in frozen.items()),'frozen inputs changed'
 writer.VERSION='0.35.23.0';writer.BASE=Path(assets['base']);assert writer.digest(writer.BASE)==assets['base_sha256'];original=writer.table(writer.BASE);script,=[k for k in original if k[0]==writer.SCRIPT];dll,dll_hash,stamp=writer.check_build();assert proofs['profile_verification']['assembly_sha256']==dll_hash and proofs['shock_verification']['assembly_sha256']==dll_hash;replacement=script_resource(dll);extra={}
 for row in assets['resources']:
  key=tuple(row[k]for k in ['type','group','instance']);p=Path(row['file']);assert key not in original and key not in extra and writer.digest(p)==row['sha256'];extra[key]=p.read_bytes()
 assert len(extra)==7;OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists();pending=package.with_suffix('.package.pending');writer.pack(original,extra,script,replacement,pending);count=writer.round_trip(pending,original,extra,script,replacement);assert count==7042
 report=dict(status='PASS',version='0.35.23',package_sha256=writer.digest(pending),assembly_sha256=dll_hash,resources=count,replaced_resources=1,added_resources=7,unchanged_previous_resources=len(original)-1,base=str(writer.BASE),base_sha256=assets['base_sha256'],regression_suites=stamp['test_suites'],native_game_executed=False,sentry_shock_only=True,previous_flight_resources_preserved=True,single_object=True,private_lift_rig=1584779380403907447,private_graph=assets['graph'],lift=assets['lift'],other_robots_03522_profiles_preserved=True,servo_appearance_revision=5,verification=proofs,production_source_hashes={r['new']:writer.digest(ROOT/r['new'])for r in project.current_sources()},frozen_inputs_sha256=writer.digest(S/'frozen_inputs.json'))
 pending.rename(package);package.with_suffix('.manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print('PASS:7042 resources;7034 previous resources identical;7 private additions and one script replacement.');print('SHA256:',report['package_sha256']);print(package)
if __name__=='__main__':main()
