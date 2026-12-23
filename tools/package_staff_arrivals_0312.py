from pathlib import Path
import sys,json,struct,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource
O=Path('D:/TS3_Modding_Build/OFB/staff_arrivals_0_31_2');BASEHASH='3dc557b0daa11004c45ba13871c6481d0ed3bf9781ff38b4dc5b6f573fff9d29'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 c=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));assert c['version']=='0.31.2.0'and c['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')and len(c['sources'])==191
 for name,h in c['sources'].items():
  assert sha(B/name)==h;p=O/'sources'/name;p.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/name,p)
 old=json.loads((O/'baseline/compile_manifest.json').read_text(encoding='utf8'))['sources'];changed={Path(p).name for p,h in c['sources'].items()if p in old and old[p]!=h};added={Path(p).name for p in set(c['sources'])-set(old)}
 assert changed=={'Bootstrap.cs','BusinessSession.cs','ClothingCommunity.cs','RestaurantInteractions.cs','RegisterInteractions.cs'},changed
 assert added=={'StaffArrival.cs','BusinessIdlePolicy.cs'}and not set(old)-set(c['sources'])
 (O/'candidate').mkdir(exist_ok=True);base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH;entries=read_index(base);key,=[e[:3]for e in entries if e[0]==0x073faa07];p=O/'Script_0.31.2.bin';p.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));out=O/'candidate/Elanvr_OpenForBusiness_TS3.package';assert not out.exists(),'Preserve reviewed candidate';rows=[]
 with out.open('wb')as f:
  f.write(bytes(96))
  for e in entries:
   raw=p.read_bytes()if e[:3]==key else read_resource(base,e);f.write(bytes((-f.tell())%4));off=f.tell();f.write(raw);rows.append((e[:3],off,len(raw)))
  f.write(bytes((-f.tell())%4));off=f.tell();raw=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,pos,n|0x80000000,n,0x10000)for k,pos,n in rows);f.write(raw);h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
  for pos,v in[(36,len(rows)),(44,len(raw)),(60,3),(64,off)]:struct.pack_into('<I',h,pos,v)
  f.seek(0);f.write(h)
 ix={e[:3]:e for e in read_index(out)};assert len(ix)==4735 and set(ix)=={e[:3]for e in entries}
 for e in entries:assert read_resource(out,ix[e[:3]])==(p.read_bytes()if e[:3]==key else read_resource(base,e))
 for n in['compile_manifest.json','Elanvr_OpenForBusiness.dll']:shutil.copyfile(B/'build'/n,O/n)
 m=dict(version='0.31.2',assembly_version='0.31.2.0',status='PREPARED_AWAITING_GATE',package_sha256=sha(out),baseline_sha256=BASEHASH,assembly_sha256=c['assembly_sha256'],sources=191,resources=len(ix),changed_existing_resources=1,added_resources=0,unchanged_resources=4734,locale_tables_preserved=23,changed_sources=sorted(changed),added_sources=sorted(added),native_game_tested=False,patches=[dict(type=key[0],group=key[1],instance=key[2],file=p.relative_to(O).as_posix(),size=p.stat().st_size,sha256=sha(p))]);(O/'candidate/manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8');print(json.dumps({k:v for k,v in m.items()if k!='patches'},indent=2))
if __name__=='__main__':main()
