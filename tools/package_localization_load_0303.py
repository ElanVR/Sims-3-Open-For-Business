from pathlib import Path
import sys,json,struct,hashlib,shutil
B=Path.cwd();sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import script_resource
O=Path('D:/TS3_Modding_Build/OFB/localization_load_0_30_3');D=O/'candidate';D.mkdir(exist_ok=True)
sha=lambda p:hashlib.sha256(Path(p).read_bytes()).hexdigest()
compiled=json.loads((B/'build/compile_manifest.json').read_text());assert compiled['version']=='0.30.3.0'and sha(B/'build/Elanvr_OpenForBusiness.dll')==compiled['assembly_sha256']
for name,h in compiled['sources'].items():
 assert sha(B/name)==h;p=O/'sources'/name;p.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(B/name,p)
base=Path('D:/TS3_Modding_Build/OFB/load_crash_0_30_3/diagnostic_B/Elanvr_OpenForBusiness_TS3.package');assert sha(base)=='124b9b8a17608e00c9ee21e37ec7ecdb0341b2bf00e6f46d037588c708ac3177'
strings=json.loads((O/'strings_manifest.json').read_text());patches={(r['type'],r['group'],r['instance']):Path(r['file']).read_bytes()for r in strings['resources']};entries=read_index(base);script_key,=[e[:3]for e in entries if e[0]==0x073faa07];patches[script_key]=script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes());(O/'Script_0.30.3.bin').write_bytes(patches[script_key])
rows=[];out=D/'Elanvr_OpenForBusiness_TS3.package';assert not out.exists()
with out.open('wb')as f:
 f.write(bytes(96))
 for e in entries:
  raw=patches.get(e[:3]);raw=read_resource(base,e)if raw is None else raw;f.write(bytes((-f.tell())%4));off=f.tell();f.write(raw);rows.append((e[:3],off,len(raw)))
 f.write(bytes((-f.tell())%4));off=f.tell();raw=bytes(4)+b''.join(struct.pack('<8I',k[0],k[1],k[2]>>32,k[2]&0xffffffff,p,n|0x80000000,n,0x10000)for k,p,n in rows);f.write(raw);h=bytearray(96);h[:4]=b'DBPF';struct.pack_into('<II',h,4,2,0)
 for p,v in [(36,len(rows)),(44,len(raw)),(60,3),(64,off)]:struct.pack_into('<I',h,p,v)
 f.seek(0);f.write(h)
new={e[:3]:e for e in read_index(out)};assert set(new)=={e[:3]for e in entries}
for e in entries:assert read_resource(out,new[e[:3]])==(patches[e[:3]]if e[:3]in patches else read_resource(base,e))
shutil.copyfile(B/'build/Elanvr_OpenForBusiness.dll',O/'Elanvr_OpenForBusiness.dll');shutil.copyfile(B/'build/compile_manifest.json',O/'compile_manifest.json')
m=dict(version='0.30.3',assembly_version='0.30.3.0',status='PREPARED_AWAITING_GATE',package_sha256=sha(out),assembly_sha256=compiled['assembly_sha256'],resources=len(new),unchanged_resources=len(new)-len(patches),changed_resources=len(patches),locale_tables=23,translations_changed=0,native_game_tested=False)
(D/'manifest.json').write_text(json.dumps(m,indent=2));print(json.dumps(m))
