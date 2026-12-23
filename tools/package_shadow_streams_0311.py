from pathlib import Path
import sys,json,struct,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource
from prepare_shadow_streams_0311 import O,sha
def main():
 c=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));assert c['version']=='0.30.11.0'and c['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for name,h in c['sources'].items():
  assert sha(B/name)==h;dest=O/'sources'/name;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/name,dest)
 base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)=='53b3440a6e7f38744fa3b0c1ea3b836a7cb424c04a8cd95f2ce79e04ce37954d'
 entries=read_index(base);oldkeys={e[:3]for e in entries};assets=json.loads((O/'assets_manifest.json').read_text(encoding='utf8'));files={(r['type'],r['group'],r['instance']):O/r['file']for r in assets['resources']}
 key,=[e[:3]for e in entries if e[0]==0x073faa07];p=O/'Script_0.30.11.bin';p.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));files[key]=p
 patch={k:p.read_bytes()for k,p in files.items()};out=O/'candidate/Elanvr_OpenForBusiness_TS3.package';assert not out.exists(),'Reviewed candidate already exists'
 allkeys=[e[:3]for e in entries]+sorted(set(patch)-oldkeys);before={e[:3]:e for e in entries};rows=[]
 with out.open('wb')as f:
  f.write(bytes(96))
  for k in allkeys:
   raw=patch[k]if k in patch else read_resource(base,before[k]);f.write(bytes((-f.tell())%4));off=f.tell();f.write(raw);rows.append((k,off,len(raw)))
  f.write(bytes((-f.tell())%4));off=f.tell();raw=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in rows);f.write(raw)
  h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
  for pos,v in [(36,len(rows)),(44,len(raw)),(60,3),(64,off)]:struct.pack_into('<I',h,pos,v)
  f.seek(0);f.write(h)
 ix={e[:3]:e for e in read_index(out)};assert set(ix)==set(allkeys)
 for k in allkeys:assert read_resource(out,ix[k])==(patch[k]if k in patch else read_resource(base,before[k]))
 shutil.copyfile(B/'build/Elanvr_OpenForBusiness.dll',O/'Elanvr_OpenForBusiness.dll');shutil.copyfile(B/'build/compile_manifest.json',O/'compile_manifest.json')
 manifest=dict(version='0.30.11',assembly_version='0.30.11.0',status='PREPARED_AWAITING_GATE',package_sha256=sha(out),assembly_sha256=c['assembly_sha256'],resources=len(ix),changed_existing_resources=len(set(patch)&oldkeys),added_resources=len(set(patch)-oldkeys),unchanged_resources=len(oldkeys-set(patch)),locale_tables_preserved=23,patches=[dict(type=k[0],group=k[1],instance=k[2],file=str(p.relative_to(O)),size=p.stat().st_size,sha256=sha(p))for k,p in files.items()],native_game_tested=False)
 assert (manifest['resources'],manifest['changed_existing_resources'],manifest['added_resources'],manifest['unchanged_resources'])==(4656,491,0,4165)
 (O/'candidate/manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8');print(json.dumps({k:v for k,v in manifest.items()if k!='patches'}))
if __name__=='__main__':main()
