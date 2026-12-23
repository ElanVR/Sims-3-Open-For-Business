"""Verified HUD-only patch over the frozen installed release."""
import hashlib,json,struct,sys
from pathlib import Path
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource
O=Path('D:/TS3_Modding_Build/OFB/hud_0_28_8')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 import verify_ticket_0_21_2 as regression
 plan=json.loads((O/'plan.json').read_text());compiled=json.loads((B/'build/compile_manifest.json').read_text());old=json.loads((O/'baseline/compile_manifest.json').read_text())
 assert compiled['version']=='0.28.8.0'
 assert {p for p,h in old['sources'].items()if compiled['sources'][p]!=h}=={'src\\Bootstrap.cs','src\\BusinessHud.cs'}
 assert all(sha(B/p)==h for p,h in compiled['sources'].items())
 stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text());tests=json.loads((B/'build/ticket_0_21_2_tests.json').read_text())
 assert len(tests)==59 and all(r['exit_code']==0 for r in tests)
 assert stamp['inputs']==regression.inputs() and stamp['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')==compiled['assembly_sha256']
 baseline=O/'baseline/baseline.package';assert sha(baseline)==plan['baseline_sha256'];entries=read_index(baseline)
 patches={(r['type'],r['group'],r['instance']):Path(r['file'])for r in plan['patches']}
 key,=[e[:3] for e in entries if e[0]==0x073faa07];script=O/'after/Script.bin';script.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patches[key]=script
 assert len(patches)==5 and len(entries)==4161
 target=O/'candidate';target.mkdir(exist_ok=True);output=target/'Elanvr_OpenForBusiness_TS3.package';assert not output.exists()
 records=[]
 with output.open('wb')as f:
  f.write(bytes(96))
  for e in entries:
   data=patches[e[:3]].read_bytes()if e[:3]in patches else read_resource(baseline,e);f.write(bytes((-f.tell())%4));pos=f.tell();f.write(data);records.append((e[:3],pos,len(data)))
  pos=f.tell();index=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in records);f.write(index);header=bytearray(96);header[:4]=b'DBPF';struct.pack_into('<II',header,4,2,0);struct.pack_into('<I',header,36,len(records));struct.pack_into('<I',header,44,len(index));struct.pack_into('<I',header,60,3);struct.pack_into('<I',header,64,pos);f.seek(0);f.write(header)
 after=read_index(output);assert [e[:3]for e in entries]==[e[:3]for e in after]
 for a,b in zip(entries,after):assert read_resource(output,b)==(patches[a[:3]].read_bytes()if a[:3]in patches else read_resource(baseline,a)),a[:3]
 report=dict(version='0.28.8',assembly_version='0.28.8.0',candidate=True,package_sha256=sha(output),baseline_sha256=plan['baseline_sha256'],resources=4161,unchanged_resources=4156,changed_existing_resources=5,new_resources=0,regression_suites=59,in_game_tested=False,verification=dict(status='PASS',version='0.28.8'),patches=[dict(type=k[0],group=k[1],instance=k[2],file=str(p),sha256=sha(p),size=p.stat().st_size)for k,p in patches.items()])
 (target/'manifest.json').write_text(json.dumps(report,indent=2));print(json.dumps({k:report[k]for k in ['version','package_sha256','unchanged_resources']},indent=2))
if __name__=='__main__':main()
