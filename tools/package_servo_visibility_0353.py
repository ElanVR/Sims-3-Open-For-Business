"""Full package replacement: script + 16 CAS envelopes; preserve all other bytes."""
from pathlib import Path
import hashlib,json,sys
ROOT=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
from research_workbenches_0350 import dump

STAGE=Path('D:/TS3_Modding_Build/OFB/servo_visibility_0_35_3')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.2/Elanvr_OpenForBusiness_TS3.package')
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.3')
def read(p):return json.loads(p.read_text(encoding='utf8'))
def sha(p):return writer.digest(p)
def main():
    writer.VERSION='0.35.3.0';writer.BASE=BASE
    assert sha(BASE)=='dfa1edb7731d5cfdd9569be1e6d303aca371d58797fecbc0195bdcf3f4dc260e'
    for file in ['cas_verification.json','tests/visibility_verification.json','tests/appearance_verification.json']:
        report=read(STAGE/file);assert report['status']=='PASS'
        for path,value in report.get('sources',{}).items():assert sha(ROOT/path)==value
    all_base=writer.table(BASE);script,=[key for key in all_base if key[0]==writer.SCRIPT]
    dll,dll_hash,stamp=writer.check_build();replacement=script_resource(dll)
    assets=read(STAGE/'assets_manifest.json');extra={}
    for row in assets['resources']:
        key=tuple(row[k] for k in ['type','group','instance']);path=Path(row['file'])
        assert key in all_base and sha(path)==row['sha256'];extra[key]=path.read_bytes()
    assert len(extra)==16
    base={key:entry for key,entry in all_base.items() if key not in extra}
    OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists()
    pending=package.with_suffix('.package.pending');writer.pack(base,extra,script,replacement,pending)
    count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(all_base)==6987
    report=dict(status='PASS',version='0.35.3',package_sha256=sha(pending),assembly_sha256=dll_hash,
        base_sha256=sha(BASE),resources=count,replaced_resources=17,unchanged_previous_resources=len(base)-1,
        added_resources=0,regression_suites=stamp['test_suites'],native_game_executed=False,
        production_source_hashes={row['new']:sha(ROOT/row['new']) for row in project.current_sources()},
        asset_manifest_sha256=sha(STAGE/'assets_manifest.json'),workbenches_clips=527,workbenches_graphs=47)
    pending.rename(package);dump(package.with_suffix('.manifest.json'),report)
    dump(OUT/'verification.json',{k:v for k,v in report.items() if k!='production_source_hashes'})
    print(json.dumps({k:v for k,v in report.items() if k!='production_source_hashes'},indent=2));print(package)
if __name__=='__main__':main()
