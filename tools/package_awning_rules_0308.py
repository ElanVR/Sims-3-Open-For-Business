"""Package and read back only the two reviewed 0.30.8 changes."""
from pathlib import Path
import sys,json,struct,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import fnv,script_resource
O=Path('D:/TS3_Modding_Build/OFB/awning_rules_0_30_8');D=O/'candidate';D.mkdir(exist_ok=True)
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));assert compiled['version']=='0.30.8.0'
 assert compiled['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for name,h in compiled['sources'].items():
  assert sha(B/name)==h;dest=O/'sources'/name;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/name,dest)
 base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)=='d797178c5522be410d34410af585da5e75e268fcd33adf028c9c2426b7cbea56'
 entries=read_index(base);patches={};files={}
 for name in ['Elanvr.OpenForBusiness.Awning.Catalog']:
  p=O/'ui'/(name+'.xml');p.parent.mkdir(exist_ok=True);shutil.copyfile(B/'ui/awning_tool/layouts'/p.name,p);key=(0x025c95b6,0,fnv(name));patches[key]=p.read_bytes();files[key]=p
 key,=[e[:3]for e in entries if e[0]==0x073faa07];p=O/'Script_0.30.8.bin';p.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patches[key]=p.read_bytes();files[key]=p
 assert set(patches)<={e[:3]for e in entries}
 out=D/'Elanvr_OpenForBusiness_TS3.package';assert not out.exists(),'Candidate already exists; do not overwrite a reviewed snapshot'
 rows=[]
 with out.open('wb')as f:
  f.write(bytes(96))
  for e in entries:
   raw=patches[e[:3]]if e[:3]in patches else read_resource(base,e);f.write(bytes((-f.tell())%4));off=f.tell();f.write(raw);rows.append((e[:3],off,len(raw)))
  f.write(bytes((-f.tell())%4));off=f.tell();raw=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in rows);f.write(raw)
  h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
  for pos,v in [(36,len(rows)),(44,len(raw)),(60,3),(64,off)]:struct.pack_into('<I',h,pos,v)
  f.seek(0);f.write(h)
 new={e[:3]:e for e in read_index(out)};assert set(new)=={e[:3]for e in entries}
 for e in entries:assert read_resource(out,new[e[:3]])==(patches[e[:3]]if e[:3]in patches else read_resource(base,e))
 shutil.copyfile(B/'build/Elanvr_OpenForBusiness.dll',O/'Elanvr_OpenForBusiness.dll');shutil.copyfile(B/'build/compile_manifest.json',O/'compile_manifest.json')
 m=dict(version='0.30.8',assembly_version='0.30.8.0',status='PREPARED_AWAITING_GATE',package_sha256=sha(out),assembly_sha256=compiled['assembly_sha256'],resources=len(new),changed_resources=2,unchanged_resources=len(new)-2,locale_tables_preserved=23,patches=[dict(type=k[0],group=k[1],instance=k[2],file=str(p.relative_to(O)),sha256=sha(p))for k,p in files.items()],native_game_tested=False)
 (D/'manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8');print(json.dumps(m,indent=2))
if __name__=='__main__':main()
