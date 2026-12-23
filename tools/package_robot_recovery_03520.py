"""Single script correction preserving all resources needed to read old saves."""
from pathlib import Path
import json,sys
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/robot_recovery_0_35_20');OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.20');BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.19/Elanvr_OpenForBusiness_TS3.package');BASE_HASH='6040c6fbec68c5dc8391fe91032622be410edfd289b6770f22903a300a688db8'
def read(p):return json.loads(p.read_text(encoding='utf8'))
def main():
 proofs={n:read(S/(n+'.json'))for n in ['recovery_verification','controller_verification','regression']};assert all(p['status']=='PASS'for p in proofs.values()) and len(proofs['recovery_verification']['negative_controls'])==8 and proofs['regression']['gates']==9
 for p in proofs.values():
  for n,h in p.get('sources',{}).items():assert writer.digest(ROOT/n)==h,n
 frozen=read(S/'frozen_inputs.json');assert all(writer.digest(ROOT/n)==h for n,h in frozen.items()),'verification inputs changed'
 writer.VERSION='0.35.20.0';writer.BASE=BASE;assert writer.digest(BASE)==BASE_HASH
 original=writer.table(BASE);script,=[k for k in original if k[0]==writer.SCRIPT];dll,dll_hash,stamp=writer.check_build();assert proofs['recovery_verification']['assembly_sha256']==dll_hash;replacement=script_resource(dll)
 OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists();pending=package.with_suffix('.package.pending');writer.pack(original,{},script,replacement,pending);count=writer.round_trip(pending,original,{},script,replacement);assert count==6996
 report=dict(status='PASS',version='0.35.20',package_sha256=writer.digest(pending),assembly_sha256=dll_hash,resources=count,replaced_resources=1,added_resources=0,unchanged_previous_resources=count-1,base=str(BASE),base_sha256=BASE_HASH,regression_suites=stamp['test_suites'],native_game_executed=False,experimental_presentation_retired=True,retired_definitions_preserved_for_save_recovery=True,servo_appearance_revision=5,verification=proofs,production_source_hashes={r['new']:writer.digest(ROOT/r['new'])for r in project.current_sources()},frozen_inputs_sha256=writer.digest(S/'frozen_inputs.json'))
 pending.rename(package);package.with_suffix('.manifest.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print('PASS:6996 resources;6995 previous resources identical; only script replaced.');print('SHA256:',report['package_sha256']);print(package)
if __name__=='__main__':main()
