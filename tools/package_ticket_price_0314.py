from pathlib import Path
import sys,json,struct,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource
O=Path('D:/TS3_Modding_Build/OFB/ticket_price_0_30_14');BASEHASH='3ed1943ddd44b83306ef982c674c38d559ec9b693d3b27e02f9bb66dd3f0947d'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 c=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));assert c['version']=='0.30.14.0'and c['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for name,h in c['sources'].items():
  assert sha(B/name)==h;p=O/'sources'/name;p.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/name,p)
 base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';assert sha(base)==BASEHASH;entries=read_index(base);original={e[:3]for e in entries};key,=[e[:3]for e in entries if e[0]==0x073faa07];p=O/'Script_0.30.14.bin';p.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));resources=[dict(type=key[0],group=key[1],instance=key[2],file=p.name,sha256=sha(p))]
 for name in ['localization_manifest.json','ui_manifest.json']:resources+=json.loads((O/name).read_text(encoding='utf8'))['resources']
 patches={(r['type'],r['group'],r['instance']):r for r in resources};assert len(patches)==len(resources)==84
 added=set(patches)-original;changed=set(patches)&original;assert len(added)==60 and len(changed)==24
 payload={k:(O/r['file']).read_bytes()for k,r in patches.items()};out=O/'candidate/Elanvr_OpenForBusiness_TS3.package';assert not out.exists();rows=[]
 with out.open('wb')as f:
  f.write(bytes(96))
  for k in [e[:3]for e in entries]+sorted(added):
   raw=payload[k]if k in payload else read_resource(base,next(e for e in entries if e[:3]==k));f.write(bytes((-f.tell())%4));off=f.tell();f.write(raw);rows.append((k,off,len(raw)))
  f.write(bytes((-f.tell())%4));off=f.tell();raw=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in rows);f.write(raw);h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
  for pos,v in [(36,len(rows)),(44,len(raw)),(60,3),(64,off)]:struct.pack_into('<I',h,pos,v)
  f.seek(0);f.write(h)
 ix={e[:3]:e for e in read_index(out)};assert set(ix)==original|added
 for e in entries:assert read_resource(out,ix[e[:3]])==(payload[e[:3]]if e[:3]in payload else read_resource(base,e))
 for k in added:assert read_resource(out,ix[k])==payload[k]
 for r in resources:r['size']=(O/r['file']).stat().st_size
 shutil.copyfile(B/'build/Elanvr_OpenForBusiness.dll',O/'Elanvr_OpenForBusiness.dll');shutil.copyfile(B/'build/compile_manifest.json',O/'compile_manifest.json')
 m=dict(version='0.30.14',assembly_version='0.30.14.0',status='PREPARED_AWAITING_GATE',baseline_sha256=BASEHASH,package_sha256=sha(out),assembly_sha256=c['assembly_sha256'],resources=len(ix),changed_existing_resources=24,added_resources=60,unchanged_resources=4632,locale_tables=23,added_phrases_per_locale=7,patches=resources,native_game_tested=False)
 assert len(ix)==4716;(O/'candidate/manifest.json').write_text(json.dumps(m,ensure_ascii=False,indent=2),encoding='utf8');print('Prepared 0.30.14; 4716 resources; 24 replaced, 60 added, 4632 identical')
if __name__=='__main__':main()
