"""Asset-only release; preserve every nonpatched resource byte for byte."""
from pathlib import Path
import json,sys,struct,shutil
from build_swatch_commit_0252 import B,O,sha,key
from dbpf import read_index
from package_awning_tool_0_22_0 import resource_sha
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.25.1/Elanvr_OpenForBusiness_TS3.package')
R=OLD.parent.parent/'Abren_Negocios_TS3_0.25.2'
def main():
    manifest=json.loads((O/'manifest.json').read_text());proof=json.loads((O/'verification_stamp.json').read_text());assert proof['status']=='PASS'
    assert sha(OLD)==manifest['baseline_sha256']=='247c4c1037dd76085d8929486f5246c6613596799f113614ecc0c31d1887eea1'
    assert proof['asset_manifest_sha256']==sha(O/'manifest.json')and proof['asset_test_sha256']==sha(O/'tests.json')
    assert proof['regression_report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')and proof['regression_suites']==59
    for p,d in proof['sources'].items():assert sha(B/p)==d
    for p,d in proof['tool_sources'].items():assert sha(B/'tools'/p)==d
    for p,d in proof['awning_evidence'].items():assert sha(O/'awning_regression'/p)==d
    assert sha(B/'build/Elanvr_OpenForBusiness.dll')==proof['assembly_sha256']
    patches={key(r):O/r['file']for r in manifest['resources']};assert len(patches)==155
    for r in manifest['resources']:assert sha(patches[key(r)])==r['sha256']
    index=read_index(OLD);oldkeys={e[:3]:e for e in index};assert len(oldkeys)==3912
    assert len(set(patches)&set(oldkeys))==125 and {k[0]for k in set(patches)-set(oldkeys)}=={0x0341acc9}
    R.mkdir(exist_ok=True);output=R/'Elanvr_OpenForBusiness_TS3.package';pending=output.with_suffix('.package.pending');assert not output.exists()and not pending.exists(),'Frozen releases must not be replaced'
    ordered=[e[:3]for e in index]+sorted(set(patches)-set(oldkeys));entries=[]
    with pending.open('wb')as f,OLD.open('rb')as old:
        f.write(bytes(96))
        for k in ordered:
            f.write(bytes((-f.tell())%4));offset=f.tell()
            if k in patches:
                with patches[k].open('rb')as source:
                    for block in iter(lambda:source.read(65536),b''):f.write(block)
                size=patches[k].stat().st_size
            else:
                e=oldkeys[k];assert e[4]==e[5]and e[6]==0x10000;size=e[5];left=size;old.seek(e[3])
                while left:
                    block=old.read(min(left,65536));assert block;f.write(block);left-=len(block)
            entries.append(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,offset,size|0x80000000,size,0x10000))
        f.write(bytes((-f.tell())%4));pos=f.tell();raw=bytes(4)+b''.join(entries);f.write(raw);header=bytearray(96);header[:4]=b'DBPF';struct.pack_into('<II',header,4,2,0);struct.pack_into('<I',header,36,len(entries));struct.pack_into('<I',header,44,len(raw));struct.pack_into('<I',header,60,3);struct.pack_into('<I',header,64,pos);f.seek(0);f.write(header)
    after=read_index(pending);assert len(after)==3942;unchanged=0
    for e in after:
        k=e[:3];actual=resource_sha(pending,e)
        if k in patches:assert actual==sha(patches[k])
        else:assert actual==resource_sha(OLD,oldkeys[k]);unchanged+=1
    assert unchanged==3787
    pending.rename(output)
    report=dict(version='0.25.2',candidate=True,package_sha256=sha(output),baseline_sha256=manifest['baseline_sha256'],resources=3942,unchanged_resources=3787,changed_existing_resources=125,new_resources=30,removed_resources=[],assembly_unchanged=True,gameplay_unchanged=True,asset_audit=json.loads((O/'tests.json').read_text()),verification=proof,regression_suites=59,in_game_tested=False,saves_changed=False)
    (R/'manifest.json').write_text(json.dumps(report,indent=2))
    for name,path in [('swatch_assets.json',O/'manifest.json'),('swatch_tests.json',O/'tests.json'),('verification_stamp.json',O/'verification_stamp.json'),('regression_tests.json',B/'build/ticket_0_21_2_tests.json'),('compile_manifest.json',B/'build/compile_manifest.json'),('LEEME.md',B/'docs/SWATCHES_0_25_2.md')]:shutil.copyfile(path,R/name)
    for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
        if(OLD.parent/name).exists():shutil.copyfile(OLD.parent/name,R/name)
    print(json.dumps({k:report[k]for k in ['version','package_sha256','resources','unchanged_resources','changed_existing_resources','new_resources','assembly_unchanged']},indent=2))
if __name__=='__main__':main()
