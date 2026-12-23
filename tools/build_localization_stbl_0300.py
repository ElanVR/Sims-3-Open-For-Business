"""Build complete native STBLs; preserve every catalog/header string identity."""
from pathlib import Path
import json,struct,hashlib,sys
from prepare_localization_0300 import B,O,sha
sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import fnv
STBL=0x220557DA
def read_table(raw):
 assert raw[:5]==b'STBL\x02';count=struct.unpack_from('<I',raw,7)[0];pos=17;rows={}
 for _ in range(count):
  key,length=struct.unpack_from('<QI',raw,pos);pos+=12;assert key not in rows
  rows[key]=raw[pos:pos+length*2].decode('utf-16-le');pos+=length*2
 assert pos==len(raw);return rows
def write_table(rows):
 raw=bytearray(struct.pack('<4sBHIHI',b'STBL',2,0,len(rows),0,0))
 for key,text in sorted(rows.items()):
  value=text.encode('utf-16-le');raw+=struct.pack('<QI',key,len(value)//2)+value
 return bytes(raw)
def main():
 catalog=json.loads((B/'resources/localization/catalog.json').read_text(encoding='utf8'))
 baseline=O/'baseline/Elanvr_OpenForBusiness_TS3.package'
 old_index=read_index(baseline);old_tables=[e for e in old_index if e[0]==STBL]
 old_keys={key for e in old_tables for key in read_table(read_resource(baseline,e))}
 represented={int(key,16)for m in catalog['messages']for key in m.get('stbl_keys',[])}
 assert old_keys==represented,(old_keys-represented,represented-old_keys)
 root=fnv('Elanvr.OpenForBusiness.Localization.Strings')&0x00FFFFFFFFFFFFFF
 out=O/'strings';out.mkdir(exist_ok=True);resources=[]
 locales=catalog['locales'];assert len(locales)==23
 if isinstance(locales,dict):locales=[dict(locale=k,**v)for k,v in locales.items()]
 for locale in locales:
  name=locale['locale'];path=B/'resources/localization/locales'/(name+'.json')
  data=json.loads(path.read_text(encoding='utf8'));translations=data['translations'];rows={}
  expected={m['id']for m in catalog['messages']};assert expected<=set(translations),'Missing '+name+': '+str(len(expected-set(translations)))
  for message in catalog['messages']:
   text=translations[message['id']];assert isinstance(text,str)and text.strip(),(name,message['id'])
   keys=[int(message['private_stbl_key'],16)]+[int(v,16)for v in message.get('stbl_keys',[])]
   for key in keys:
    assert key not in rows or rows[key]==text,(name,hex(key),'conflicting translation')
    rows[key]=text
  assert old_keys<=set(rows)
  code=locale['stbl'];code=int(code,16)if isinstance(code,str)else code
  target=out/('Strings_'+name+'.stbl');target.write_bytes(write_table(rows));assert read_table(target.read_bytes())==rows
  resources.append(dict(type=STBL,group=0,instance=(code<<56)|root,file=target.relative_to(O).as_posix(),sha256=sha(target),size=target.stat().st_size,locale=name,code=code,entries=len(rows),source_sha256=sha(path)))
 report=dict(version='0.30.0',status='PASS',catalog_sha256=sha(B/'resources/localization/catalog.json'),messages=len(catalog['messages']),locales=23,preserved_catalog_keys=len(old_keys),removed_tables=[dict(type=e[0],group=e[1],instance=e[2])for e in old_tables],resources=resources)
 (O/'strings_manifest.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
 print(json.dumps({k:report[k]for k in ('status','messages','locales','preserved_catalog_keys')},indent=2))
if __name__=='__main__':main()
