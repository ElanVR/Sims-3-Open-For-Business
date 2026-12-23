"""Independent package readback, source pins and unchanged previous resources."""
import hashlib
import json
from pathlib import Path
import sys

ROOT=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
from dbpf import read_index
from package_mod import fnv,script_resource
from research_workbenches_0350 import O,dump

RELEASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.2')
PREVIOUS=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.1/Elanvr_OpenForBusiness_TS3.package')

def sha(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()
def read(path):return json.loads(Path(path).read_text(encoding='utf8'))
def table(path):
    entries=read_index(path);indexed={e[:3]:e for e in entries}
    assert len(indexed)==len(entries),path
    return indexed

def main():
    package=RELEASE/'Elanvr_OpenForBusiness_TS3.package';manifest=read(package.with_suffix('.manifest.json'))
    assert sha(package)==manifest['package_sha256']
    compiled=read(ROOT/'build/compile_manifest.json');dll=ROOT/'build/Elanvr_OpenForBusiness.dll'
    assert compiled['version']=='0.35.2.0' and sha(dll)==compiled['assembly_sha256']==manifest['assembly_sha256']
    assert all(sha(ROOT/path)==value for path,value in compiled['sources'].items())
    assets=read(O/'tests/asset_verification.json')
    assert assets['status']=='PASS' and assets['compiled_dll_sha256']==sha(dll)
    assert all(sha(ROOT/path)==value for path,value in assets['production_source_hashes'].items())
    assert len(compiled['sources'])==len(assets['production_source_hashes'])==269
    results={}
    for folder in ['original_scene_0351','secondary_scene_0352']:
        report=read(O/'tests'/folder/'report.json');assert report['status']=='PASS'
        assert all(sha(ROOT/path)==value for path,value in report['sources'].items())
        results[folder]=report['result']
    regression=read(ROOT/'build/ticket_0_21_2_stamp.json')
    assert regression['status']=='PASS' and regression['test_suites']==59
    assert regression['assembly_sha256']==sha(dll)
    assert regression['report_sha256']==sha(ROOT/'build/ticket_0_21_2_tests.json')
    before=table(PREVIOUS);after=table(package);script,=[key for key in after if key[0]==0x073faa07]
    previous_manifest=read(PREVIOUS.with_suffix('.manifest.json'))
    assert sha(PREVIOUS)==previous_manifest['package_sha256']
    preserved=0
    with PREVIOUS.open('rb') as old,package.open('rb') as new:
        for key,entry in before.items():
            assert key in after,key
            if key==script:continue
            placed=after[key];old.seek(entry[3]);new.seek(placed[3])
            assert placed[4:]==entry[4:] and old.read(entry[4])==new.read(placed[4]),key
            preserved+=1
        entry=after[script];new.seek(entry[3]);assert new.read(entry[4])==script_resource(dll.read_bytes())
    stage=read(O/'original_release_0352/manifest.json')
    with package.open('rb') as stream:
        for row in stage['resources']:
            key=tuple(row[k] for k in ['type','group','instance']);entry=after[key];stream.seek(entry[3])
            assert sha(row['file'])==row['sha256']==hashlib.sha256(stream.read(entry[4])).hexdigest(),key
    secondary=read(O/'secondary_motion_0352/manifest.json')
    for row in secondary['resources']:
        if row['type']==0x6b20c4f3:
            assert sha(O/'research/animations'/(row['source']+'_anim.bin'))==row['source_sha256']
    assert not any(key[2]==fnv('Elanvr.OFB0350.Workshop.AuthorPalette') for key in after)
    report=dict(status='PASS',version='0.35.2',package_sha256=sha(package),assembly_sha256=sha(dll),
        resources=len(after),unchanged_previous_resources=preserved,added_since_0351=len(set(after)-set(before)),
        production_sources=len(compiled['sources']),clips=assets['clips'],graphs=assets['graphs'],
        skeletal_resource_checks=assets['checks'],regression_suites=regression['test_suites'],
        controller_results=results,native_game_executed=False)
    dump(RELEASE/'verification.json',report)
    manifest['independent_verification_sha256']=sha(RELEASE/'verification.json')
    dump(package.with_suffix('.manifest.json'),manifest)
    print(json.dumps(report,indent=2))

if __name__=='__main__':main()
