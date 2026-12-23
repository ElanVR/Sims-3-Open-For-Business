"""Stream verified choreography replacements into the accepted 0.26.7 package."""
from pathlib import Path
import json,struct,sys,shutil
from build_clothing_choreography_0268 import B,O,sha
sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index
from package_mod import script_resource
from package_awning_tool_0_22_0 import resource_sha
def key(r):return r['type'],r['group'],r['instance']
def main():
 stage=json.loads((O/'manifest.json').read_text());proof=json.loads((O/'verification_stamp.json').read_text());assert proof['status']=='PASS'and proof['version']=='0.26.8'
 old=Path(stage['baseline']['package']);assert sha(old)==stage['baseline']['sha256']
 for p,d in proof['sources'].items():assert sha(B/p)==d,p
 for p,d in proof['tool_sources'].items():assert sha(B/'tools'/p)==d,p
 for p,d in proof['evidence'].items():assert sha(O/p)==d,p
 for p,d in proof['awning_evidence'].items():assert sha(O/'awning_regression'/p)==d,p
 assert proof['regression_suites']==59 and proof['regression_report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 dll=B/'build/Elanvr_OpenForBusiness.dll';assert sha(dll)==proof['assembly_sha256']
 rows={key(r):r for r in stage['resources']};assert len(rows)==32
 for r in rows.values():assert sha(O/r['file'])==r['sha256']and sha(O/r['before'])==r['previous_sha256']
 index=read_index(old);original={e[:3]:e for e in index};assert len(original)==3942 and set(rows)<=set(original);scriptkey=next(k for k in original if k[0]==0x073faa07)
 script=O/'after/Elanvr_OpenForBusiness.S3SA';script.write_bytes(script_resource(dll.read_bytes()));scriptrow=dict(type=scriptkey[0],group=scriptkey[1],instance=scriptkey[2],file='after/'+script.name,sha256=sha(script));replacements=dict(rows);replacements[scriptkey]=scriptrow
 release=O/'candidate';release.mkdir(exist_ok=True);output=release/'Elanvr_OpenForBusiness_TS3.package';pending=output.with_suffix('.package.pending');assert not output.exists()and not pending.exists()
 entries=[]
 with pending.open('wb')as target,old.open('rb')as source:
  target.write(bytes(96))
  for e in index:
   k=e[:3];target.write(bytes((-target.tell())%4));offset=target.tell()
   if k in replacements:data=(O/replacements[k]['file']).read_bytes();target.write(data);size=len(data)
   else:
    assert e[4]==e[5]and e[6]==0x10000;size=e[5];source.seek(e[3]);left=size
    while left:
     block=source.read(min(left,65536));assert block;target.write(block);left-=len(block)
   entries.append(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,offset,size|0x80000000,size,0x10000))
  target.write(bytes((-target.tell())%4));pos=target.tell();raw=bytes(4)+b''.join(entries);target.write(raw);header=bytearray(96);header[:4]=b'DBPF';struct.pack_into('<II',header,4,2,0);struct.pack_into('<I',header,36,len(entries));struct.pack_into('<I',header,44,len(raw));struct.pack_into('<I',header,60,3);struct.pack_into('<I',header,64,pos);target.seek(0);target.write(header)
 updated=read_index(pending);assert len(updated)==3942;unchanged=0
 for e in updated:
  k=e[:3]
  if k in replacements:assert resource_sha(pending,e)==replacements[k]['sha256']and resource_sha(old,original[k])!=replacements[k]['sha256']
  else:assert resource_sha(pending,e)==resource_sha(old,original[k]);unchanged+=1
 assert unchanged==3909;pending.rename(output)
 report=dict(version='0.26.8',candidate=True,package_sha256=sha(output),baseline_sha256=stage['baseline']['sha256'],resources=3942,unchanged_resources=unchanged,changed_existing_resources=len(replacements),new_resources=0,removed_resources=[],assembly_version='0.26.8.0',verification=proof,regression_suites=59,script_resource=scriptrow,changed_assets=stage['resources'],in_game_tested=False,saves_changed=False)
 (release/'manifest.json').write_text(json.dumps(report,indent=2),encoding='utf8')
 for name in ['asset_verification.json','source_scope.json','verification_stamp.json','video_audit.json']:shutil.copyfile(O/name,release/name)
 shutil.copyfile(B/'build/compile_manifest.json',release/'compile_manifest.json');shutil.copyfile(B/'build/ticket_0_21_2_tests.json',release/'regression_tests.json');shutil.copyfile(B/'docs/COREOGRAFIA_ROPA_0_26_8.md',release/'LEEME.md')
 for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  path=old.parent/name
  if path.exists():(release/name).write_text(path.read_text(encoding='utf-8-sig').replace(stage['baseline']['version'],'0.26.8').replace(old.parents[1].name,O.name),encoding='utf-8-sig')
 print(json.dumps({k:report[k]for k in ['version','package_sha256','resources','unchanged_resources','changed_existing_resources']},indent=2))
if __name__=='__main__':main()
