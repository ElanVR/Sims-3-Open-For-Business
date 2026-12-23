"""Replace only script and complete STBL families over the frozen 0.29.5 package."""
import json,shutil,struct,sys
from pathlib import Path
from prepare_localization_0300 import B,O,sha,BASELINE_SHA256
sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource
from build_localization_stbl_0300 import read_table
STBL=0x220557DA
def main():
 proof=json.loads((O/'verification_stamp.json').read_text(encoding='utf8'));assert proof['status']=='PASS'and proof['version']=='0.30.0'and proof['regression_suites']==59
 for name,digest in proof['inputs'].items():assert sha(name)==digest,name
 for name,digest in proof['sources'].items():assert sha(B/name)==digest,name
 dll=B/'build/Elanvr_OpenForBusiness.dll';assert sha(dll)==proof['assembly_sha256']
 strings=json.loads((O/'strings_manifest.json').read_text(encoding='utf8'));assert strings['status']=='PASS'and strings['locales']==23
 baseline=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(baseline)==BASELINE_SHA256
 original=read_index(baseline);script_key,=[e[:3]for e in original if e[0]==0x073faa07];assert len(original)==4161
 script=O/'after/Script_0.30.0.bin';script.parent.mkdir(exist_ok=True);script.write_bytes(script_resource(dll.read_bytes()))
 patches=[dict(type=script_key[0],group=script_key[1],instance=script_key[2],file=script.relative_to(O).as_posix(),sha256=sha(script),size=script.stat().st_size)]+strings['resources']
 replacements={}
 for row in patches:
  path=O/row['file'];assert sha(path)==row['sha256'];key=(row['type'],row['group'],row['instance']);assert key not in replacements;replacements[key]=path.read_bytes()
 removed={tuple(r[k]for k in('type','group','instance'))for r in strings['removed_tables']};assert removed=={e[:3]for e in original if e[0]==STBL}
 target=O/'candidate';target.mkdir(exist_ok=True);output=target/'Elanvr_OpenForBusiness_TS3.package';pending=output.with_suffix('.package.pending');assert not output.exists()and not pending.exists()
 rows=[];preserved=[]
 with pending.open('wb')as dest:
  dest.write(bytes(96))
  def emit(key,raw):
   dest.write(bytes((-dest.tell())%4));offset=dest.tell();dest.write(raw);rows.append((key,offset,len(raw)))
  for entry in original:
   key=entry[:3]
   if key in removed:continue
   emit(key,replacements[key]if key in replacements else read_resource(baseline,entry))
   if key not in replacements:preserved.append(key)
  for key,raw in replacements.items():
   if key!=script_key:emit(key,raw)
  dest.write(bytes((-dest.tell())%4));position=dest.tell();raw=bytes(4)+b''.join(struct.pack('<8I',key[0],key[1],key[2]>>32,key[2]&0xffffffff,offset,size|0x80000000,size,0x10000)for key,offset,size in rows);dest.write(raw)
  header=bytearray(96);header[:4]=b'DBPF';struct.pack_into('<II',header,4,2,0)
  for off,value in[(36,len(rows)),(44,len(raw)),(60,3),(64,position)]:struct.pack_into('<I',header,off,value)
  dest.seek(0);dest.write(header)
 updated=read_index(pending);native={e[:3]:e for e in updated};assert len(native)==len(updated)==len(original)-len(removed)+23
 assert set(native)==({e[:3]for e in original}-removed)|set(replacements)
 for entry in original:
  key=entry[:3]
  if key in removed:continue
  expected=replacements[key]if key in replacements else read_resource(baseline,entry)
  assert read_resource(pending,native[key])==expected,key
 for row in strings['resources']:
  key=(row['type'],row['group'],row['instance']);assert read_resource(pending,native[key])==replacements[key];assert read_table(replacements[key])==read_table(read_resource(pending,native[key]))
 assert len(preserved)==len(original)-len(removed)-1
 pending.rename(output)
 report=dict(version='0.30.0',assembly_version='0.30.0.0',candidate=True,package_sha256=sha(output),baseline_sha256=BASELINE_SHA256,resources=len(updated),unchanged_resources=len(preserved),changed_existing_resources=1,new_string_resources=23,removed_resources=strings['removed_tables'],patches=patches,regression_suites=59,verification=proof,locales=23,messages=strings['messages'],preserved_catalog_keys=strings['preserved_catalog_keys'],in_game_tested=False,saves_changed=False)
 manifest=dict(version='0.30.0',baseline=dict(version='0.29.5',package=str(baseline),sha256=BASELINE_SHA256),resources=patches)
 (O/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf8');(target/'manifest.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
 shutil.copyfile(O/'verification_stamp.json',target/'verification_stamp.json');shutil.copyfile(B/'docs/IDIOMAS_0_30_0.md',target/'LEEME.md')
 print(json.dumps({k:report[k]for k in('version','resources','unchanged_resources','new_string_resources','locales','messages','package_sha256')},indent=2))
if __name__=='__main__':main()
