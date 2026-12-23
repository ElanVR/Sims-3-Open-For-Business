"""Replace only the script resource; preserve all 3941 accepted artwork/resources."""
from pathlib import Path
import sys,json,struct,shutil
from prepare_wardrobe_0266 import B,O,sha
sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index
from package_mod import script_resource
from package_awning_tool_0_22_0 import resource_sha
def main():
 stage=json.loads((O/'manifest.json').read_text());proof=json.loads((O/'verification_stamp.json').read_text());assert proof['status']=='PASS'and proof['version']=='0.26.6'
 old=Path(stage['baseline']['package']);assert sha(old)==stage['baseline']['sha256']
 for p,digest in proof['sources'].items():assert sha(B/p)==digest,p
 for p,digest in proof['tool_sources'].items():assert sha(B/'tools'/p)==digest,p
 for p,digest in proof['evidence'].items():assert sha(O/p)==digest,p
 for p,digest in proof['awning_evidence'].items():assert sha(O/'awning_regression'/p)==digest,p
 for p,digest in proof['flow_test_sources'].items():assert sha(B/'tests'/p)==digest,p
 assert proof['accepted_renderer_unchanged']and sha(B/'src/ClothingSimPreview.cs')==sha(O/'baseline/ClothingSimPreview.cs')
 assert proof['regression_report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')and proof['regression_suites']==59
 dll=B/'build/Elanvr_OpenForBusiness.dll';assert sha(dll)==proof['assembly_sha256']
 index=read_index(old);keys={e[:3]:e for e in index};assert len(keys)==3942
 scriptkey=next(k for k in keys if k[0]==0x073faa07);after=O/'after';after.mkdir(exist_ok=True);script=after/'Elanvr_OpenForBusiness.S3SA';script.write_bytes(script_resource(dll.read_bytes()))
 release=O/'candidate';release.mkdir(exist_ok=True);output=release/'Elanvr_OpenForBusiness_TS3.package';pending=output.with_suffix('.package.pending');assert not output.exists()and not pending.exists()
 entries=[]
 with pending.open('wb')as f,old.open('rb')as source:
  f.write(bytes(96))
  for e in index:
   k=e[:3];f.write(bytes((-f.tell())%4));offset=f.tell()
   if k==scriptkey:
    data=script.read_bytes();f.write(data);size=len(data)
   else:
    assert e[4]==e[5]and e[6]==0x10000;size=e[5];left=size;source.seek(e[3])
    while left:
     data=source.read(min(left,65536));assert data;f.write(data);left-=len(data)
   entries.append(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,offset,size|0x80000000,size,0x10000))
  f.write(bytes((-f.tell())%4));pos=f.tell();raw=bytes(4)+b''.join(entries);f.write(raw);header=bytearray(96);header[:4]=b'DBPF';struct.pack_into('<II',header,4,2,0);struct.pack_into('<I',header,36,len(entries));struct.pack_into('<I',header,44,len(raw));struct.pack_into('<I',header,60,3);struct.pack_into('<I',header,64,pos);f.seek(0);f.write(header)
 updated=read_index(pending);assert len(updated)==3942;unchanged=0
 for e in updated:
  if e[:3]==scriptkey:assert resource_sha(pending,e)==sha(script)
  else:assert resource_sha(pending,e)==resource_sha(old,keys[e[:3]]);unchanged+=1
 assert unchanged==3941;pending.rename(output)
 report=dict(version='0.26.6',candidate=True,package_sha256=sha(output),baseline_sha256=stage['baseline']['sha256'],resources=3942,unchanged_resources=unchanged,changed_existing_resources=1,new_resources=0,removed_resources=[],assembly_version='0.26.6.0',verification=proof,regression_suites=59,script_resource=dict(type=scriptkey[0],group=scriptkey[1],instance=scriptkey[2],file='after/'+script.name,sha256=sha(script)),in_game_tested=False,saves_changed=False)
 (release/'manifest.json').write_text(json.dumps(report,indent=2))
 for name in ['wardrobe_flow_tests.json','verification_stamp.json']:shutil.copyfile(O/name,release/name)
 shutil.copyfile(B/'build/ticket_0_21_2_tests.json',release/'regression_tests.json');shutil.copyfile(B/'build/compile_manifest.json',release/'compile_manifest.json');shutil.copyfile(B/'docs/ARMARIO_0_26_6.md',release/'LEEME.md')
 for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  p=old.parent/name
  if p.exists():(release/name).write_text(p.read_text(encoding='utf-8-sig').replace(stage['baseline']['version'],'0.26.6').replace('sim_preview_'+stage['baseline']['version'].replace('.','_'),'wardrobe_0_26_6'),encoding='utf-8-sig')
 print(json.dumps({k:report[k]for k in ['version','package_sha256','resources','unchanged_resources','changed_existing_resources']},indent=2))
if __name__=='__main__':main()
