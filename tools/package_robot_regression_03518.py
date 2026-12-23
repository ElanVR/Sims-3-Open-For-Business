"""Single replacement package preserving every resource outside this correction."""
from pathlib import Path
import json,sys
ROOT=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
from research_workbenches_0350 import dump
STAGE=Path('D:/TS3_Modding_Build/OFB/robot_regression_0_35_18')
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.18')
def read(p):return json.loads(p.read_text(encoding='utf8'))
def main():
    assets=read(STAGE/'assets_manifest.json');proof=read(STAGE/'presentation_verification.json');controller=read(STAGE/'controller_verification.json')
    assert proof['status']==controller['status']=='PASS' and proof['graphs']==5 and len(controller['negative_controls'])==4
    for evidence in [proof,controller]:
        for path,value in evidence['sources'].items():assert writer.digest(ROOT/path)==value
    writer.VERSION='0.35.18.0';writer.BASE=Path(assets['base'])
    assert writer.digest(writer.BASE)==assets['base_sha256']
    original=writer.table(writer.BASE);script,=[key for key in original if key[0]==writer.SCRIPT]
    dll,dll_hash,stamp=writer.check_build();replacement=script_resource(dll)
    extra={}
    for row in assets['resources']:
        key=tuple(row[k] for k in ['type','group','instance']);path=Path(row['file'])
        assert key in original and key not in extra and writer.digest(path)==row['sha256']
        extra[key]=path.read_bytes()
    assert len(extra)==5
    preserved={k:e for k,e in original.items() if k not in extra}
    OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists()
    pending=package.with_suffix('.package.pending');writer.pack(preserved,extra,script,replacement,pending)
    count=writer.round_trip(pending,preserved,extra,script,replacement);assert count==6989
    report=dict(status='PASS',version='0.35.18',package_sha256=writer.digest(pending),assembly_sha256=dll_hash,
        base_sha256=assets['base_sha256'],resources=count,replaced_resources=6,unchanged_previous_resources=len(preserved)-1,
        regression_suites=stamp['test_suites'],native_game_executed=False,native_steering_definitions_preserved=True,
        resource_gate=proof,controller_gate=controller,servo_appearance_revision=5,
        production_source_hashes={r['new']:writer.digest(ROOT/r['new']) for r in project.current_sources()},
        asset_manifest_sha256=writer.digest(STAGE/'assets_manifest.json'))
    pending.rename(package);dump(package.with_suffix('.manifest.json'),report)
    dump(OUT/'verification.json',{k:v for k,v in report.items() if k!='production_source_hashes'})
    print(json.dumps({k:v for k,v in report.items() if k!='production_source_hashes'},indent=2));print(package)
if __name__=='__main__':main()
