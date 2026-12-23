from pathlib import Path
import sys,json,struct,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource
O=Path('D:/TS3_Modding_Build/OFB/public_retail_0_30_16')
BASEHASH='491787bc6575ef2d24c355831660f2226efdaede566346ba9b5d9803e74cbd64'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 c=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));assert c['version']=='0.30.16.0'and c['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for name,h in c['sources'].items():
  assert sha(B/name)==h;dest=O/'sources'/name;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/name,dest)
 base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH;entries=read_index(base);scriptkey,=[e[:3]for e in entries if e[0]==0x073faa07]
 p=O/'Script_0.30.16.bin';p.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patches={scriptkey:p}
 ui=json.loads((O/'ui_manifest.json').read_text(encoding='utf8'))['resources'];assert len(ui)==1
 for r in ui:assert sha(O/r['file'])==r['sha256'];patches[(r['type'],r['group'],r['instance'])]=O/r['file']
 assert len(patches)==2;out=O/'candidate/Elanvr_OpenForBusiness_TS3.package';assert not out.exists(),'Preserve reviewed stages';rows=[]
 with out.open('wb')as f:
  f.write(bytes(96))
  for e in entries:
   raw=patches[e[:3]].read_bytes()if e[:3]in patches else read_resource(base,e);f.write(bytes((-f.tell())%4));off=f.tell();f.write(raw);rows.append((e[:3],off,len(raw)))
  f.write(bytes((-f.tell())%4));off=f.tell();raw=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in rows);f.write(raw)
  h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
  for pos,v in [(36,len(rows)),(44,len(raw)),(60,3),(64,off)]:struct.pack_into('<I',h,pos,v)
  f.seek(0);f.write(h)
 ix={e[:3]:e for e in read_index(out)};assert set(ix)=={e[:3]for e in entries}
 for e in entries:assert read_resource(out,ix[e[:3]])==(patches[e[:3]].read_bytes()if e[:3]in patches else read_resource(base,e))
 shutil.copyfile(B/'build/Elanvr_OpenForBusiness.dll',O/'Elanvr_OpenForBusiness.dll');shutil.copyfile(B/'build/compile_manifest.json',O/'compile_manifest.json')
 m=dict(version='0.30.16',assembly_version='0.30.16.0',status='PREPARED_AWAITING_GATE',package_sha256=sha(out),baseline_sha256=BASEHASH,assembly_sha256=c['assembly_sha256'],resources=len(ix),changed_existing_resources=2,added_resources=0,unchanged_resources=len(ix)-2,locale_tables_preserved=23,patches=[dict(type=k[0],group=k[1],instance=k[2],file=p.relative_to(O).as_posix(),size=p.stat().st_size,sha256=sha(p))for k,p in patches.items()],native_game_tested=False)
 assert len(ix)==4716;(O/'candidate/manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8');print(json.dumps(m,indent=2))
if __name__=='__main__':main()
