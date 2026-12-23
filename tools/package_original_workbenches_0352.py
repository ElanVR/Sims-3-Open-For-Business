"""One replacement package, preserving 0.35.1 original assets and adding scenes."""
from pathlib import Path
import json
import sys

ROOT=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import package_workbenches_0350 as writer
from package_mod import script_resource
from research_workbenches_0350 import O,dump

OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.2')

def main():
    writer.VERSION='0.35.2.0'
    assert writer.digest(writer.BASE)==writer.BASE_HASH
    base=writer.table(writer.BASE);script,=[key for key in base if key[0]==writer.SCRIPT]
    dll,dll_hash,stamp=writer.check_build();replacement=script_resource(dll)
    extra={};rows=[]
    for folder in ['original_release_0351','secondary_motion_0352']:
        manifest=json.loads((O/folder/'manifest.json').read_text(encoding='utf8'))
        for row in manifest['resources']:
            path=Path(row['file']);path=path if path.is_absolute() else O/folder/path
            key=tuple(row[field] for field in ['type','group','instance'])
            assert path.resolve().is_relative_to(O.resolve()) and key not in base and key not in extra
            assert writer.digest(path)==row['sha256'],path
            extra[key]=path.read_bytes();rows.append(dict(row,file=str(path)))
    stage=O/'original_release_0352';stage.mkdir(exist_ok=True)
    dump(stage/'manifest.json',dict(version='0.35.2',resources=rows,native_game_executed=False))
    OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';assert not package.exists()
    pending=package.with_suffix('.package.pending')
    writer.pack(base,extra,script,replacement,pending)
    count=writer.round_trip(pending,base,extra,script,replacement)
    report=dict(status='PASS',version='0.35.2.0',package_sha256=writer.digest(pending),assembly_sha256=dll_hash,
        base_sha256=writer.BASE_HASH,resources=count,unchanged_base_resources=len(base)-1,added_resources=len(extra),
        clips=sum(key[0]==0x6b20c4f3 for key in extra),graphs=sum(key[0]==0x02d5df13 for key in extra),
        regression_suites=stamp['test_suites'],native_game_executed=False,production_sources=len(json.loads((ROOT/'build/compile_manifest.json').read_text())['sources']),
        provenance='Existing original user-provided TS2 models and original skeletal clips',
        source_manifest_sha256=writer.digest(stage/'manifest.json'))
    pending.rename(package);dump(package.with_suffix('.manifest.json'),report)
    print(json.dumps(report,indent=2));print(package)

if __name__=='__main__':main()
