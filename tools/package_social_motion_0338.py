"""Package a verified, nine-CLIP-only animation correction over 0.33.7."""
from pathlib import Path
import sys,json,struct,shutil

B=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(B/'tools'),str(B)]
from build_social_motion_0338 import O,sha,load,dump
from dbpf import read_index,read_resource
from package_mod import script_resource
from verify_social_motion_0338 import animation_inputs
import verify_ticket_0_21_2 as regression

VERSION='0.33.8'
BASEHASH='e092143b6f5c1934d665fdc28b91fc0270c9c13e144a492e731cdce78580f79b'


def proofs():
    c=load(B/'build/compile_manifest.json')
    assert c['version']==VERSION+'.0' and len(c['sources'])==210
    assert c['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
    assert all(sha(B/p)==h for p,h in c['sources'].items())
    old=load(O/'baseline/compile_manifest.json')['sources']
    assert old.keys()==c['sources'].keys()
    assert {Path(p).name for p,h in c['sources'].items() if h!=old[p]}=={'Bootstrap.cs'}
    assert (B/'src/Bootstrap.cs').read_text(encoding='utf8').replace(VERSION,'0.33.7')==(O/'baseline/src/Bootstrap.cs').read_text(encoding='utf8')
    g=load(B/'build/ticket_0_21_2_stamp.json')
    rows=load(B/'build/ticket_0_21_2_tests.json')
    assert g['status']=='PASS' and len(rows)==g['test_suites']==59 and all(r['exit_code']==0 for r in rows)
    assert g['assembly_sha256']==c['assembly_sha256'] and g['inputs']==regression.inputs()
    assert g['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
    f=load(O/'tests/focused_verification.json')
    assert f['status']=='PASS' and f['inputs']==animation_inputs() and len(f['reports'])==3
    assert all(sha(p)==h for p,h in f['reports'].items())
    assert load(O/'tests/clips.json')['frames']==1183
    return c,g,f


def main():
    c,g,f=proofs()
    before={str(p):sha(p) for p in [B/'tools/package_social_motion_0338.py',B/'docs/ANIMACIONES_CONTRATAR_PINYA_0_33_8.md']}
    base=O/'baseline/Elanvr_OpenForBusiness_TS3.package'
    assert sha(base)==BASEHASH==load(O/'baseline/manifest.json')['package_sha256']
    prior={e[:3]:e for e in read_index(base)}
    assert len(prior)==5128
    key,=[k for k in prior if k[0]==0x073faa07]
    script=O/'Script_0.33.8.bin'
    script.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()))
    patches={key:script}
    for r in load(O/'scene/manifest.json')['resources']:
        k=r['type'],r['group'],r['instance']
        assert k in prior and k not in patches
        patches[k]=O/'scene'/r['file']
        assert read_resource(base,prior[k])!=patches[k].read_bytes()
    assert len(patches)==10
    out=O/'candidate/Elanvr_OpenForBusiness_TS3.package'
    pending=out.with_suffix('.pending')
    assert not out.exists() and not pending.exists()
    rows=[]
    with pending.open('wb') as stream:
        stream.write(bytes(96))
        for k,e in prior.items():
            raw=patches[k].read_bytes() if k in patches else read_resource(base,e)
            stream.write(bytes((-stream.tell())%4));offset=stream.tell();stream.write(raw)
            rows.append((k,offset,len(raw)))
        stream.write(bytes((-stream.tell())%4));offset=stream.tell()
        index=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000) for k,p,n in rows)
        stream.write(index)
        header=bytearray(96);header[:4]=b'DBPF';struct.pack_into('<II',header,4,2,0)
        for p,n in [(36,len(rows)),(44,len(index)),(60,3),(64,offset)]:struct.pack_into('<I',header,p,n)
        stream.seek(0);stream.write(header)
    actual={e[:3]:e for e in read_index(pending)}
    assert set(actual)==set(prior)
    unchanged=0;locales=0
    for k,e in actual.items():
        expected=patches[k].read_bytes() if k in patches else read_resource(base,prior[k])
        assert read_resource(pending,e)==expected,k
        if k not in patches:unchanged+=1
        if k[0]==0x220557da:
            assert k not in patches;locales+=1
    assert unchanged==5118 and locales==23
    proofs()
    assert all(sha(p)==h for p,h in before.items())
    pending.rename(out)
    for rel,h in c['sources'].items():
        dest=O/'sources'/rel;dest.parent.mkdir(parents=True,exist_ok=True)
        shutil.copyfile(B/rel,dest);assert sha(dest)==h
    for name in ('Elanvr_OpenForBusiness.dll','compile_manifest.json'):
        shutil.copyfile(B/'build'/name,O/name)
    for name in ('ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json'):
        shutil.copyfile(B/'build'/name,O/'tests'/name)
    report=O/'tests/focused_verification.json';gate=O/'tests/ticket_0_21_2_tests.json'
    dump(O/'candidate/manifest.json',dict(status='PASS',version=VERSION,assembly_version=VERSION+'.0',
        assembly_sha256=c['assembly_sha256'],package_sha256=sha(out),baseline_sha256=BASEHASH,
        installed_baseline_sha256=BASEHASH,baseline_version='0.33.7',sources=210,resources=5128,
        changed_existing_resources=10,added_resources=0,unchanged_resources=5118,locale_tables=23,
        regression_suites=59,focused_reports=3,verification_report=str(report),verification_sha256=sha(report),
        regression_report=str(gate),regression_report_sha256=sha(gate),native_game_tested=False,saves_changed=False,
        native_visual_status='user_rejected0.33.7_poses;corrected0.33.8_not_yet_tested_in_TS3',
        unchanged_gameplay_code=True,unchanged_localization=True,patches=[dict(type=k[0],group=k[1],instance=k[2],
            file=p.relative_to(O).as_posix(),size=p.stat().st_size,sha256=sha(p)) for k,p in patches.items()]))
    shutil.copyfile(B/'docs/ANIMACIONES_CONTRATAR_PINYA_0_33_8.md',O/'candidate/LEEME.md')
    print('PASS:5128 resources;9CLIP+version DLL;5118 unchanged;23STBL identical.')


if __name__=='__main__':main()
