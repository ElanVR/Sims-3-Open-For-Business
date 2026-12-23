import json,shutil,struct,sys
from pathlib import Path
from prepare_salon_runtime_0284 import B,O,sha
sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource
def key(r):return r['type'],r['group'],r['instance']
def main():
 manifest=json.loads((O/'manifest.json').read_text(encoding='utf8'));proof=json.loads((O/'verification_stamp.json').read_text(encoding='utf8'));compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'))
 assert manifest['version']==proof['version']=='0.28.4'and proof['status']=='PASS'and compiled['version']=='0.28.4.0'
 assert compiled['sources']==proof['sources']and sha(B/'build/Elanvr_OpenForBusiness.dll')==proof['assembly_sha256']==compiled['assembly_sha256']
 for p,h in proof['sources'].items():assert sha(B/p)==h,p
 for p,h in proof['evidence'].items():assert sha(O/p)==h,p
 for folder,field in [('tools','tools'),('tests','tests')]:
  for p,h in proof[field].items():assert sha(B/folder/p)==h,p
 assert sha(B/'docs/PELUQUERIA_0_28_4.md')==proof['documentation_sha256']and sha(B/'build/ticket_0_21_2_tests.json')==proof['regression_report_sha256']
 previous=Path(manifest['baseline']['package']);assert sha(previous)==manifest['baseline']['sha256'];original=read_index(previous);assert len(original)==4092;old={r[:3]:r for r in original}
 assets=json.loads((O/'assets_manifest.json').read_text(encoding='utf8'));patches=[];payload={}
 for r in assets['resources']:
  p=O/r['file'];assert sha(p)==r['sha256'];assert key(r)not in payload
  if key(r)in old:assert r['type']==0x02d5df13 and sha(O/'baseline'/p.name)==r['previous_sha256']
  payload[key(r)]=p.read_bytes();patches.append(dict(r,size=p.stat().st_size))
 script=O/'after/Script_0.28.4.bin';script.parent.mkdir(exist_ok=True);script.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));skey,=[e[:3]for e in original if e[0]==0x073faa07];payload[skey]=script.read_bytes();patches.append(dict(type=skey[0],group=skey[1],instance=skey[2],file=script.relative_to(O).as_posix(),size=script.stat().st_size,sha256=sha(script)))
 assert len(payload)==72 and len(set(payload)&set(old))==3
 target=O/'candidate';target.mkdir(exist_ok=True);output=target/'Elanvr_OpenForBusiness_TS3.package';pending=output.with_suffix('.package.pending');assert not output.exists()and not pending.exists()
 rows=[]
 with pending.open('wb')as f:
  f.write(bytes(96))
  for tgi in list(old)+[k for k in payload if k not in old]:
   data=payload[tgi]if tgi in payload else read_resource(previous,old[tgi]);f.write(bytes((-f.tell())%4));offset=f.tell();f.write(data);rows.append((tgi,offset,len(data)))
  f.write(bytes((-f.tell())%4));position=f.tell();raw=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,offset,size|0x80000000,size,0x10000)for k,offset,size in rows);f.write(raw)
  header=bytearray(96);header[:4]=b'DBPF';struct.pack_into('<II',header,4,2,0);struct.pack_into('<I',header,36,len(rows));struct.pack_into('<I',header,44,len(raw));struct.pack_into('<I',header,60,3);struct.pack_into('<I',header,64,position);f.seek(0);f.write(header)
 updated=read_index(pending);assert len(updated)==4161
 for e in updated:assert read_resource(pending,e)==(payload[e[:3]]if e[:3]in payload else read_resource(previous,old[e[:3]])),e[:3]
 pending.rename(output);report=dict(version='0.28.4',assembly_version='0.28.4.0',candidate=True,package_sha256=sha(output),baseline_sha256=manifest['baseline']['sha256'],resources=4161,unchanged_resources=4089,changed_existing_resources=3,new_resources=69,removed_resources=[],patches=patches,regression_suites=59,verification=proof,in_game_tested=False,saves_changed=False)
 manifest['resources']=patches;(O/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8');(target/'manifest.json').write_text(json.dumps(report,indent=2),encoding='utf8');shutil.copyfile(O/'verification_stamp.json',target/'verification_stamp.json');shutil.copyfile(B/'docs/PELUQUERIA_0_28_4.md',target/'LEEME.md')
 for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  text=(O/'baseline'/name).read_text(encoding='utf-8-sig').replace('0.28.3','0.28.4').replace('salon_completion_0_28_3','salon_runtime_0_28_4');(target/name).write_text(text,encoding='utf-8-sig')
 print(json.dumps({k:report[k]for k in ['version','resources','unchanged_resources','changed_existing_resources','new_resources','package_sha256']},indent=2))
if __name__=='__main__':main()
