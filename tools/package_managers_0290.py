"""Build and read back only the DLL over the frozen 0.28.10 package."""
import json,shutil,struct,sys
from pathlib import Path
from prepare_managers_0290 import B,O,sha,BASELINE_SHA256,diagnostic_sources
sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource
def main():
 manifest=json.loads((O/'manifest.json').read_text(encoding='utf-8'));proof=json.loads((O/'verification_stamp.json').read_text(encoding='utf-8'))
 compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf-8'))
 assert manifest['version']==proof['version']=='0.29.0' and proof['status']=='PASS'
 assert compiled['version']=='0.29.0.0' and compiled['sources']==proof['sources']
 assert sha(B/'build/Elanvr_OpenForBusiness.dll')==compiled['assembly_sha256']==proof['assembly_sha256']
 for section,folder in [('sources',B),('evidence',O),('tools',B/'tools'),('tests',B/'tests')]:
  for path,digest in proof[section].items():assert sha(folder/path)==digest,path
 for section in ['auxiliary_inputs']:
  for path,digest in proof[section].items():assert sha(path)==digest,path
 assert sha(B/'docs/GERENTES_0_29_0.md')==proof['documentation_sha256']
 assert sha(B/'build/ticket_0_21_2_tests.json')==proof['regression_report_sha256']
 assert sha(B/'build/ticket_0_21_2_stamp.json')==proof['regression_stamp_sha256']
 baseline=Path(manifest['baseline']['package']);assert sha(baseline)==manifest['baseline']['sha256']==BASELINE_SHA256
 original=read_index(baseline);assert len(original)==4161
 script_key,=[entry[:3]for entry in original if entry[0]==0x073faa07]
 script=O/'after/Script_0.29.0.bin';script.parent.mkdir(exist_ok=True)
 script.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()))
 patches=[dict(type=script_key[0],group=script_key[1],instance=script_key[2],file=script.relative_to(O).as_posix(),sha256=sha(script),size=script.stat().st_size)]
 replacement={}
 for row in patches:
  key=(row['type'],row['group'],row['instance']);path=O/row['file']
  assert key in {entry[:3]for entry in original} and sha(path)==row['sha256'] and path.stat().st_size==row['size']
  replacement[key]=path.read_bytes()
 assert len(replacement)==1 and script_key in replacement
 target=O/'candidate';target.mkdir(exist_ok=True);output=target/'Elanvr_OpenForBusiness_TS3.package';pending=output.with_suffix('.package.pending')
 assert not output.exists() and not pending.exists()
 entries=[]
 with pending.open('wb')as dest:
  dest.write(bytes(96))
  for entry in original:
   raw=replacement[entry[:3]]if entry[:3]in replacement else read_resource(baseline,entry)
   dest.write(bytes((-dest.tell())%4));offset=dest.tell();dest.write(raw);entries.append((entry[:3],offset,len(raw)))
  dest.write(bytes((-dest.tell())%4));position=dest.tell()
  raw=bytes(4)+b''.join(struct.pack('<8I',key[0],key[1],key[2]>>32,key[2]&0xffffffff,offset,size|0x80000000,size,0x10000)for key,offset,size in entries)
  dest.write(raw);header=bytearray(96);header[:4]=b'DBPF';struct.pack_into('<II',header,4,2,0)
  for off,value in [(36,len(entries)),(44,len(raw)),(60,3),(64,position)]:struct.pack_into('<I',header,off,value)
  dest.seek(0);dest.write(header)
 updated=read_index(pending);assert len(updated)==4161 and {row[:3]for row in updated}=={row[:3]for row in original}
 changed=0
 for old,new in zip(original,updated):
  assert old[:3]==new[:3];before=read_resource(baseline,old);after=read_resource(pending,new)
  assert after==(replacement[old[:3]]if old[:3]in replacement else before),old[:3]
  changed+=before!=after
 assert changed==1;pending.rename(output)
 report=dict(version='0.29.0',assembly_version='0.29.0.0',candidate=True,package_sha256=sha(output),baseline_sha256=BASELINE_SHA256,resources=4161,unchanged_resources=4160,changed_existing_resources=1,new_resources=0,removed_resources=[],patches=patches,regression_suites=59,verification=proof,in_game_tested=False,saves_changed=False)
 manifest['resources']=patches;(O/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8');(target/'manifest.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
 shutil.copyfile(O/'verification_stamp.json',target/'verification_stamp.json');shutil.copyfile(B/'docs/GERENTES_0_29_0.md',target/'LEEME.md')
 for name,path in diagnostic_sources().items():
  text=path.read_text(encoding='utf-8-sig').replace('0.28.10','0.29.0').replace('salon_staff_0_28_10','manager_0_29_0')
  (target/name).write_text(text,encoding='utf-8-sig')
 print(json.dumps({k:report[k]for k in ['version','resources','unchanged_resources','changed_existing_resources','package_sha256']},indent=2))
if __name__=='__main__':main()
