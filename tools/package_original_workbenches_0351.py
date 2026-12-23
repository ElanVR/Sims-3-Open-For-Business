"""Single replacement package integrating the existing original asset exports."""

from pathlib import Path
import json
import sys

ROOT = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(ROOT),str(ROOT/'tools')]
import package_workbenches_0350 as writer
from package_mod import script_resource
from research_workbenches_0350 import O, dump

OUT = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.1')


def main():
    writer.VERSION='0.35.1.0'
    assert writer.digest(writer.BASE)==writer.BASE_HASH
    base=writer.table(writer.BASE)
    script,=[key for key in base if key[0]==writer.SCRIPT]
    dll,dll_hash,stamp=writer.check_build()
    replacement=script_resource(dll)
    manifest=json.loads((O/'original_release_0351/manifest.json').read_text(encoding='utf8'))
    extra={}
    for row in manifest['resources']:
        path=Path(row['file'])
        key=tuple(row[field] for field in ('type','group','instance'))
        assert path.resolve().is_relative_to(O.resolve()) and key not in base and key not in extra
        assert writer.digest(path)==row['sha256'],path
        extra[key]=path.read_bytes()
    OUT.mkdir(exist_ok=True)
    package=OUT/'Elanvr_OpenForBusiness_TS3.package'
    assert not package.exists()
    pending=package.with_suffix('.package.pending')
    writer.pack(base,extra,script,replacement,pending)
    count=writer.round_trip(pending,base,extra,script,replacement)
    result=dict(status='PASS',version='0.35.1.0',package_sha256=writer.digest(pending),assembly_sha256=dll_hash,
        base_sha256=writer.BASE_HASH,resources=count,unchanged_base_resources=len(base)-1,added_resources=len(extra),
        clips=sum(key[0]==0x6b20c4f3 for key in extra),graphs=sum(key[0]==0x02d5df13 for key in extra),
        regression_suites=stamp['test_suites'],native_game_executed=False,
        provenance='Existing original exports and adapted original toy clips provided to the project',
        source_manifest_sha256=writer.digest(O/'original_release_0351/manifest.json'))
    pending.rename(package)
    dump(package.with_suffix('.manifest.json'),result)
    print(json.dumps(result,indent=2))
    print(package)


if __name__=='__main__':
    main()
