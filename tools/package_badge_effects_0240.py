"""Ship original cash register, restock and sales badge service effects."""
from pathlib import Path
import hashlib,json,shutil,struct,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from dbpf import read_index
from package_mod import script_resource,fnv
from package_awning_tool_0_22_0 import resource_sha
O=Path('D:/TS3_Modding_Build/OFB/badge_effects_0_24_0')
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.23.3/Elanvr_OpenForBusiness_TS3.package')
OUT=OLD.parent.parent/'Abren_Negocios_TS3_0.24.0'
BASELINE='59082fa39d3787e25176485fe4ef8f39d5ba2af5de5cc6457a4d075f1a279a71'
def sha(p):
    h=hashlib.sha256()
    with p.open('rb')as f:
        for block in iter(lambda:f.read(65536),b''):h.update(block)
    return h.hexdigest()
def main():
    assert sha(OLD)==BASELINE
    proof=json.loads((O/'verification_stamp.json').read_text(encoding='utf8'))
    compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'))
    assert proof['status']=='PASS'and proof['assembly_sha256']==compiled['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
    assert compiled['version']=='0.24.0.0'and proof['sources']==compiled['sources']
    for file,digest in compiled['sources'].items():assert sha(B/file)==digest,file
    assert proof['asset_manifest_sha256']==sha(O/'manifest.json')and proof['tests_sha256']==sha(O/'tests.json')
    regression=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'))
    assert len(regression)==59 and all(not r['exit_code']for r in regression)
    assert stamp['assembly_sha256']==compiled['assembly_sha256']and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
    for name,digest in proof['awning_evidence'].items():assert sha(O/'awning_regression'/name)==digest
    index=read_index(OLD);bykey={e[:3]:e for e in index};assert len(bykey)==3689
    script=next(k for k in bykey if k[0]==0x073faa07)
    payload=O/'Script_0.24.0.bin';payload.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()))
    patches={script:payload}
    for row in json.loads((O/'manifest.json').read_text(encoding='utf8'))['resources']:
        k=row['type'],row['group'],row['instance'];p=O/row['file'];assert k not in bykey and sha(p)==row['sha256'];patches[k]=p
    assert len(patches)==16
    output=OUT/'Elanvr_OpenForBusiness_TS3.package';pending=output.with_suffix('.package.pending');OUT.mkdir(exist_ok=True)
    assert not output.exists()and not pending.exists(),'Never replace a frozen release'
    ordered=[e[:3]for e in index]+sorted(set(patches)-set(bykey));entries=[]
    with pending.open('wb')as f,OLD.open('rb')as old:
        f.write(bytes(96))
        for k in ordered:
            f.write(bytes((-f.tell())%4));offset=f.tell();p=patches.get(k)
            if p:
                size=p.stat().st_size
                with p.open('rb')as source:
                    for block in iter(lambda:source.read(65536),b''):f.write(block)
            else:
                e=bykey[k];assert e[4]==e[5]and e[6]==0x10000;size=e[5];left=size;old.seek(e[3])
                while left:
                    block=old.read(min(left,65536));assert block;f.write(block);left-=len(block)
            entries.append(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,offset,size|0x80000000,size,0x10000))
        f.write(bytes((-f.tell())%4));pos=f.tell();raw=bytes(4)+b''.join(entries);f.write(raw);header=bytearray(96);header[:4]=b'DBPF'
        struct.pack_into('<II',header,4,2,0);struct.pack_into('<I',header,36,len(entries));struct.pack_into('<I',header,44,len(raw));struct.pack_into('<I',header,60,3);struct.pack_into('<I',header,64,pos);f.seek(0);f.write(header)
    after=read_index(pending);assert len(after)==3704 and [e[:3]for e in after]==ordered
    unchanged=0;changes=[]
    for e in after:
        k=e[:3];digest=resource_sha(pending,e)
        if k in patches:
            assert digest==sha(patches[k]);changes.append(dict(type=k[0],group=k[1],instance=k[2],sha256=digest,new=k not in bykey))
        else:assert digest==resource_sha(OLD,bykey[k]);unchanged+=1
    assert unchanged==3688 and len(changes)==16
    assert (0x025c95b6,0,0x199b49be84becab7)not in patches
    pending.rename(output)
    report=dict(version='0.24.0',candidate=True,package_sha256=sha(output),baseline_sha256=BASELINE,resources=3704,unchanged_resources=unchanged,changed_existing_resources=1,new_resources=15,removed_resources=[],changes=changes,verification=proof,regression_suites=59,regression_report_sha256=stamp['report_sha256'],original_service_cases=proof['original_service_cases'],cashier_levels=4,original_cashier_selector=True,original_restock_cycles=True,original_automatic_sales_selector=True,loyalty_queue_policy_preserved=True,models_materials_textures_preserved=True,original_native_build_layout_overwritten=False,in_game_tested=False,game_controlled=False,saves_changed=False)
    (OUT/'manifest.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    for name,p in [('compile_manifest.json',B/'build/compile_manifest.json'),('verification_stamp.json',O/'verification_stamp.json'),('badge_service_tests.json',O/'tests.json'),('runtime_tests.json',O/'runtime_tests.json'),('badge_service_assets.json',O/'manifest.json'),('original_badge_evidence.json',OLD.parent/'original_badge_evidence.json'),('regression_tests.json',B/'build/ticket_0_21_2_tests.json'),('LEEME.md',B/'docs/INSIGNIAS_EFECTOS_0_24_0.md')]:shutil.copyfile(p,OUT/name)
    for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
        if(OLD.parent/name).exists():shutil.copyfile(OLD.parent/name,OUT/name)
    print(json.dumps({k:report[k]for k in ['version','package_sha256','resources','unchanged_resources','changed_existing_resources','new_resources','in_game_tested']},indent=2))
if __name__=='__main__':main()
