from pathlib import Path
import sys,json,struct,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource
O=Path('D:/TS3_Modding_Build/OFB/service_staff_0_31_0');BASEHASH='ec82c6918434d51cc206e811820343a7f6a569f13c8c840956593ebf6babd88c'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 c=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));assert c['version']=='0.31.0.0'and c['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for name,h in c['sources'].items():
  assert sha(B/name)==h;dest=O/'sources'/name;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/name,dest)
 base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH;entries=read_index(base);scriptkey,=[e[:3]for e in entries if e[0]==0x073faa07];p=O/'Script_0.31.0.bin';p.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patches={scriptkey:p}
 for manifest in['sphere_manifest.json','localization_manifest.json']:
  for r in json.loads((O/manifest).read_text(encoding='utf8'))['resources']:
   p=O/r['file'];assert sha(p)==r['sha256'];k=(r['type'],r['group'],r['instance']);assert k not in patches;patches[k]=p
 existing={e[:3]:e for e in entries};added=set(patches)-set(existing);assert len(added)==19 and len(patches)==43;out=O/'candidate/Elanvr_OpenForBusiness_TS3.package';assert not out.exists(),'Preserve reviewed candidates';rows=[]
 with out.open('wb')as f:
  f.write(bytes(96))
  for k in list(existing)+sorted(added):
   raw=patches[k].read_bytes()if k in patches else read_resource(base,existing[k]);f.write(bytes((-f.tell())%4));off=f.tell();f.write(raw);rows.append((k,off,len(raw)))
  f.write(bytes((-f.tell())%4));off=f.tell();raw=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in rows);f.write(raw);h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
  for pos,v in[(36,len(rows)),(44,len(raw)),(60,3),(64,off)]:struct.pack_into('<I',h,pos,v)
  f.seek(0);f.write(h)
 ix={e[:3]:e for e in read_index(out)};assert len(ix)==4735 and set(ix)==set(existing)|added
 for k,e in ix.items():assert read_resource(out,e)==(patches[k].read_bytes()if k in patches else read_resource(base,existing[k]))
 shutil.copyfile(B/'build/Elanvr_OpenForBusiness.dll',O/'Elanvr_OpenForBusiness.dll');shutil.copyfile(B/'build/compile_manifest.json',O/'compile_manifest.json')
 m=dict(version='0.31.0',assembly_version='0.31.0.0',status='PREPARED_AWAITING_GATE',package_sha256=sha(out),baseline_sha256=BASEHASH,assembly_sha256=c['assembly_sha256'],sources=len(c['sources']),resources=len(ix),changed_existing_resources=24,added_resources=19,unchanged_resources=len(existing)-24,locale_tables_extended=23,native_game_tested=False,patches=[dict(type=k[0],group=k[1],instance=k[2],file=p.relative_to(O).as_posix(),sha256=sha(p))for k,p in patches.items()])
 (O/'candidate/manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8');print(json.dumps({k:v for k,v in m.items()if k!='patches'},indent=2))
if __name__=='__main__':main()
