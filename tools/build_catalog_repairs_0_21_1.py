"""Package targeted catalog repairs against the immutable 0.21.0 release."""
from pathlib import Path
import sys,json,hashlib,struct,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from package_mod import fnv,write_dbpf,script_resource
from verify_shop_fixtures_0_21_0 import inputs
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.0/Elanvr_OpenForBusiness_TS3.package');OUT=OLD.parent.parent/'Abren_Negocios_TS3_0.21.1';O=B/'local_ts3_catalog_repairs'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def stbl(raw):
 assert raw[:4]==b'STBL'and raw[4]==2;count=struct.unpack_from('<I',raw,7)[0];out={};p=17
 for _ in range(count):
  key,length=struct.unpack_from('<QI',raw,p);p+=12;out[key]=raw[p:p+length*2].decode('utf-16-le');p+=length*2
 assert p==len(raw);return out
def table(strings):
 data=bytearray(struct.pack('<4sBH I H I',b'STBL',2,0,len(strings),0,0))
 for key,text in sorted(strings.items()):
  raw=text.encode('utf-16-le');data+=struct.pack('<QI',key,len(raw)//2)+raw
 return bytes(data)
def main():
 if sha(OLD)!='cc97602a68eeafa519e8d646c749ab1432bcc320abf7082efc09074f4c4dc8a0':raise ValueError('Baseline changed')
 compiled=json.loads((B/'build/compile_manifest.json').read_text());sources={p.relative_to(B).as_posix():sha(p)for p in sorted((B/'src').glob('*.cs'))};normalize=lambda d:{k.replace(chr(92),'/'):v for k,v in d.items()}
 assert compiled['version']=='0.21.1.0'and normalize(compiled['sources'])==sources and compiled['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 previous=normalize(json.loads((OLD.parent/'compile_manifest.json').read_text())['sources']);assert sources.keys()==previous.keys();changed={k for k in sources if sources[k]!=previous[k]};assert changed<={'src/'+s+'.cs'for s in ['Bootstrap','ClothingDiagnostics','ShopFixtures','FixtureCatalog','BusinessCatalogCollection']}
 stamp=json.loads((B/'build/shop_fixtures_0_21_0_stamp.json').read_text());assert stamp['status']=='PASS'and stamp['assembly_sha256']==compiled['assembly_sha256']and stamp['inputs']==inputs()
 tests=json.loads((B/'build/shop_fixtures_0_21_0_tests.json').read_text());assert len(tests)==57 and all(t['exit_code']==0 for t in tests)
 old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};actual=dict(old);manifest=json.loads((O/'manifest.json').read_text(encoding='utf8'));changes=[]
 for r in manifest['resources']:
  key=r['type'],r['group'],r['instance'];file=O/r['file'];assert sha(file)==r['sha256'];assert (hashlib.sha256(old[key]).hexdigest()if key in old else None)==r['previous_sha256'];actual[key]=file.read_bytes();changes.append(key)
 # Rebuild just the catalog strings from the final GUIDs, covering every visible
 # product in native Spanish 0x13/0x14 and English 0x00. Decimal 13/14 was wrong.
 catalogs=json.loads((B/'build/fixture_catalog.json').read_text());visible=set(catalogs['visible']);selected=[r['data']for r in catalogs['catalogs']if int(Path(r['file']).stem,16)in visible]
 locales={}
 for (t,g,k),raw in old.items():
  if t==0x220557da:locales.setdefault(k>>56,{}).update(stbl(raw))
 authored={}
 for folder in ['local_ts3_clothing_objects','local_ts3_restaurant','local_ts3_commercial_objects','local_ts3_shop_fixtures']:
  content=json.loads((B/folder/'manifest.json').read_text(encoding='utf8'));authored.update({fnv(k):v for k,v in content.get('strings',{}).items()})
 root=fnv('Elanvr.OpenForBusiness.CatalogRepairs.Strings')&0x00ffffffffffffff
 for lang in [0,0x13,0x14]:
  values={}
  for row in selected:
   for field in ['name_guid','desc_guid']:
    guid=row[field];value=locales.get(lang,{}).get(guid,locales[0].get(guid,authored.get(guid)));assert value and value.strip(),(row['name'],field,lang);values[guid]=value.replace('\ufffd','·')
  actual[(0x220557da,0,(lang<<56)|root)]=table(values)
 script=next(k for k in old if k[0]==0x073faa07);actual[script]=script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes())
 OUT.mkdir(exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,[(*k,v)for k,v in actual.items()]);back={e[:3]:read_resource(package,e)for e in read_index(package)};assert back==actual and not(set(old)-set(back));allowed=set(changes)|{script};assert{k for k in old if old[k]!=back[k]}<=allowed
 result=dict(version='0.21.1',candidate=True,package_sha256=sha(package),resources=len(back),source_changes=sorted(changed),new_resources=len(set(back)-set(old)),previous_resources_byte_identical=sum(old[k]==back[k]for k in old),regression_suites=len(tests),in_game_tested=False,saves_changed=False,game_controlled=False,asset_audit_pending=True)
 (OUT/'manifest.json').write_text(json.dumps(result,indent=2),encoding='utf8');shutil.copyfile(O/'manifest.json',OUT/'catalog_repairs_assets.json');shutil.copyfile(B/'build/compile_manifest.json',OUT/'compile_manifest.json');shutil.copyfile(B/'build/shop_fixtures_0_21_0_tests.json',OUT/'regression_tests.json')
 print(json.dumps(result,indent=2))
if __name__=='__main__':main()
