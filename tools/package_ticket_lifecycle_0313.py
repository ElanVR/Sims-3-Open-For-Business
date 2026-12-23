from pathlib import Path
import sys,json,struct,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource
O=Path('D:/TS3_Modding_Build/OFB/ticket_lifecycle_0_30_13')
BASEHASH='58ffcc6e11820d68c9680f0b45491c89584f8ec10e5d5ae7f18195a4e3fa9291'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 c=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));assert c['version']=='0.30.13.0'and c['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for name,h in c['sources'].items():
  assert sha(B/name)==h;dest=O/'sources'/name;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/name,dest)
 base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH
 entries=read_index(base);key,=[e[:3]for e in entries if e[0]==0x073faa07];p=O/'Script_0.30.13.bin';p.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patch=p.read_bytes()
 out=O/'candidate/Elanvr_OpenForBusiness_TS3.package';assert not out.exists(),'Candidate already exists; preserve reviewed stages'
 rows=[]
 with out.open('wb')as f:
  f.write(bytes(96))
  for e in entries:
   raw=patch if e[:3]==key else read_resource(base,e);f.write(bytes((-f.tell())%4));off=f.tell();f.write(raw);rows.append((e[:3],off,len(raw)))
  f.write(bytes((-f.tell())%4));off=f.tell();raw=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in rows);f.write(raw)
  h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
  for pos,v in [(36,len(rows)),(44,len(raw)),(60,3),(64,off)]:struct.pack_into('<I',h,pos,v)
  f.seek(0);f.write(h)
 ix={e[:3]:e for e in read_index(out)};assert set(ix)=={e[:3]for e in entries}
 for e in entries:assert read_resource(out,ix[e[:3]])==(patch if e[:3]==key else read_resource(base,e))
 shutil.copyfile(B/'build/Elanvr_OpenForBusiness.dll',O/'Elanvr_OpenForBusiness.dll');shutil.copyfile(B/'build/compile_manifest.json',O/'compile_manifest.json')
 manifest=dict(version='0.30.13',assembly_version='0.30.13.0',status='PREPARED_AWAITING_GATE',package_sha256=sha(out),baseline_sha256=BASEHASH,assembly_sha256=c['assembly_sha256'],resources=len(ix),changed_existing_resources=1,added_resources=0,unchanged_resources=len(ix)-1,locale_tables_preserved=23,patches=[dict(type=key[0],group=key[1],instance=key[2],file=p.name,size=p.stat().st_size,sha256=sha(p))],native_game_tested=False)
 assert len(ix)==4656;(O/'candidate/manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8');print(json.dumps(manifest,indent=2))
if __name__=='__main__':main()
