"""Package the load-boundary repair after compiling and passing the full gate."""
from pathlib import Path
import json,hashlib,struct,shutil,sys
B=Path(r'C:/Users/adaf2/OneDrive/Documentos/ChatGPT/The Sims 3 Modding/work/ofb_port')
O=Path('D:/TS3_Modding_Build/OFB/load_crash_0_30_2')
sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource
import verify_ticket_0_21_2 as gate
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'))
 stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'))
 report=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'))
 assert stamp['status']=='PASS' and stamp['inputs']==gate.inputs()
 assert compiled['version']=='0.30.2.0' and compiled['assembly_sha256']==stamp['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 assert stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 for name,digest in compiled['sources'].items():
  assert sha(B/name)==digest
  target=O/'sources'/name;target.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/name,target)
 old=Path('D:/TS3_Modding_Build/OFB/retail_consideration_0_30_1/candidate/Elanvr_OpenForBusiness_TS3.package')
 assert sha(old)=='25af2d8e7f79eda1d5880db0630bfbef761858a26160d014eb95637c79c11797'
 boundary=json.loads((O/'load_boundary_verification.json').read_text());assert boundary['status']=='PASS'and boundary['assembly_sha256']==compiled['assembly_sha256']
 baseline=json.loads(Path('D:/TS3_Modding_Build/OFB/retail_consideration_0_30_1/compile_manifest.json').read_text(encoding='utf8'))
 changed=[name for name,digest in compiled['sources'].items() if baseline['sources'][name]!=digest]
 assert set(changed)=={r'src\Bootstrap.cs',r'src\BusinessModel.cs',r'src\OFBLocalization.cs'},changed
 entries=read_index(old);replacements=script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes());rows=[]
 (O/'candidate').mkdir(exist_ok=True);out=O/'candidate/Elanvr_OpenForBusiness_TS3.package';assert not out.exists()
 with out.open('wb') as f:
  f.write(bytes(96))
  for e in entries:
   raw=replacements if e[0]==0x073faa07 else read_resource(old,e)
   f.write(bytes((-f.tell())%4));off=f.tell();f.write(raw);rows.append((e[:3],off,len(raw)))
  f.write(bytes((-f.tell())%4));off=f.tell();index=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,size|0x80000000,size,0x10000)for k,p,size in rows);f.write(index)
  h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
  for p,v in [(36,len(rows)),(44,len(index)),(60,3),(64,off)]:struct.pack_into('<I',h,p,v)
  f.seek(0);f.write(h)
 new={e[:3]:e for e in read_index(out)};assert set(new)=={e[:3]for e in entries}
 for e in entries:assert read_resource(out,new[e[:3]])==(replacements if e[0]==0x073faa07 else read_resource(old,e))
 assert len(new)==4166 and sum(e[0]==0x220557da for e in entries)==23
 for name in ['compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/name,O/name)
 manifest=dict(version='0.30.2',assembly_version='0.30.2.0',status='PASS',package_sha256=sha(out),assembly_sha256=compiled['assembly_sha256'],regression_suites=59,changed_sources=changed,resources=4166,unchanged_resources=4165,locale_tables_preserved=23,baseline_sha256=sha(old),in_game_tested=False,causal_status='suspected named culture and early localization paths removed; native load confirmation pending')
 (O/'candidate/manifest.json').write_text(json.dumps(manifest,indent=2))
 print(json.dumps(manifest,indent=2))
if __name__=='__main__':main()
