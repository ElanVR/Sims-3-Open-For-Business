"""Four existing resources change; all other 0.25.4 resources remain exact."""
from pathlib import Path
import json,struct,shutil
from build_sim_preview_0262 import B,O,sha,key
from dbpf import read_index
from package_mod import script_resource
from package_awning_tool_0_22_0 import resource_sha
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.26.1/Elanvr_OpenForBusiness_TS3.package')
R=O/'candidate'

def main():
    manifest=json.loads((O/'manifest.json').read_text());proof=json.loads((O/'verification_stamp.json').read_text());assert proof['status']=='PASS'
    assert sha(OLD)==manifest['baseline_sha256']=='cecdbebc420c40d6e11300cf1620b3ba1d3fae51e9b7c8ceac7fabebddb3bc0b'
    for field,file in [('asset_manifest_sha256','manifest.json'),('asset_test_sha256','asset_tests.json'),('runtime_test_sha256','runtime_tests.json'),('dialog_test_sha256','dialog_tests.json'),('employee_test_sha256','employee_tests.json')]:assert proof[field]==sha(O/file)
    assert proof['native_namespace_probe_sha256']==sha(O/'namespace_probe.json')
    assert proof['regression_report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')and proof['regression_suites']==59
    for p,d in proof['sources'].items():assert sha(B/p)==d
    for p,d in proof['tool_sources'].items():assert sha(B/'tools'/p)==d
    for p,d in proof['awning_evidence'].items():assert sha(O/'awning_regression'/p)==d
    dll=B/'build/Elanvr_OpenForBusiness.dll';assert sha(dll)==proof['assembly_sha256']
    patches={key(r):O/r['file']for r in manifest['resources']};assert len(patches)==3
    for r in manifest['resources']:assert sha(patches[key(r)])==r['sha256']
    index=read_index(OLD);oldkeys={e[:3]:e for e in index};assert len(oldkeys)==3942
    scriptkey=next(k for k in oldkeys if k[0]==0x073faa07);script=O/'after/Elanvr_OpenForBusiness.S3SA';script.write_bytes(script_resource(dll.read_bytes()));patches[scriptkey]=script
    assert len(patches)==4 and set(patches)<=set(oldkeys)
    R.mkdir(exist_ok=True);output=R/'Elanvr_OpenForBusiness_TS3.package';pending=output.with_suffix('.package.pending');assert not output.exists()and not pending.exists(),'Frozen release already exists'
    entries=[]
    with pending.open('wb')as f,OLD.open('rb')as old:
        f.write(bytes(96))
        for e in index:
            k=e[:3];f.write(bytes((-f.tell())%4));offset=f.tell()
            if k in patches:
                with patches[k].open('rb')as source:
                    for block in iter(lambda:source.read(65536),b''):f.write(block)
                size=patches[k].stat().st_size
            else:
                assert e[4]==e[5]and e[6]==0x10000;size=e[5];left=size;old.seek(e[3])
                while left:
                    block=old.read(min(left,65536));assert block;f.write(block);left-=len(block)
            entries.append(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,offset,size|0x80000000,size,0x10000))
        f.write(bytes((-f.tell())%4));pos=f.tell();raw=bytes(4)+b''.join(entries);f.write(raw);header=bytearray(96);header[:4]=b'DBPF';struct.pack_into('<II',header,4,2,0);struct.pack_into('<I',header,36,len(entries));struct.pack_into('<I',header,44,len(raw));struct.pack_into('<I',header,60,3);struct.pack_into('<I',header,64,pos);f.seek(0);f.write(header)
    after=read_index(pending);assert len(after)==3942;unchanged=0
    for e in after:
        k=e[:3];actual=resource_sha(pending,e)
        if k in patches:assert actual==sha(patches[k])
        else:assert actual==resource_sha(OLD,oldkeys[k]);unchanged+=1
    assert unchanged==3938
    # Every swatch/catalog/pattern/compositor resource retains its accepted bytes.
    assert not any(k[0]in[0x033a1435,0x0341acc9,0x319e4f1d,0x0333406c]for k in patches)
    pending.rename(output)
    report=dict(version='0.26.2',candidate=True,package_sha256=sha(output),baseline_sha256=manifest['baseline_sha256'],resources=3942,unchanged_resources=3938,changed_existing_resources=4,new_resources=0,removed_resources=[],assembly_unchanged=False,assembly_version='0.26.2.0',swatch_presets_and_compositors_unchanged=True,script_resource=dict(type=scriptkey[0],group=scriptkey[1],instance=scriptkey[2],file='after/'+script.name,sha256=sha(script)),asset_audit=json.loads((O/'asset_tests.json').read_text()),runtime_tests=json.loads((O/'runtime_tests.json').read_text()),verification=proof,regression_suites=59,in_game_tested=False,saves_changed=False)
    (R/'manifest.json').write_text(json.dumps(report,indent=2))
    for name,path in [('namespace_probe.json',O/'namespace_probe.json'),('preview_assets.json',O/'manifest.json'),('preview_tests.json',O/'asset_tests.json'),('preview_runtime_tests.json',O/'runtime_tests.json'),('dialog_tests.json',O/'dialog_tests.json'),('employee_tests.json',O/'employee_tests.json'),('verification_stamp.json',O/'verification_stamp.json'),('regression_tests.json',B/'build/ticket_0_21_2_tests.json'),('compile_manifest.json',B/'build/compile_manifest.json'),('LEEME.md',B/'docs/PREVIEWS_3D_0_26_2.md')]:shutil.copyfile(path,R/name)
    for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
        if(OLD.parent/name).exists():shutil.copyfile(OLD.parent/name,R/name)
    print(json.dumps({k:report[k]for k in ['version','package_sha256','resources','unchanged_resources','changed_existing_resources','new_resources']},indent=2))

if __name__=='__main__':main()
