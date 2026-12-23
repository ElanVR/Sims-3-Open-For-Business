from pathlib import Path
import sys,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from package_mod import fnv
from dbpf import read_index,read_resource
from build_localization_stbl_0300 import read_table,write_table
O=Path('D:/TS3_Modding_Build/OFB/ticket_price_0_30_14')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 cpath=B/'resources/localization/catalog.json';catalog=json.loads(cpath.read_text(encoding='utf8'));table=json.loads((O/'research/original_price_strings_EP9.json').read_text(encoding='utf8'))
 phrases={'Precio actual:':11,'Precio personalizado:':12,'Personalizar precio':13,'Aumentar precio':14,'Disminuir precio':15,'Precio personalizado':30}
 greek={'Precio actual:':'Τρέχουσα τιμή:','Precio personalizado:':'Προσαρμοσμένη τιμή:','Personalizar precio':'Προσαρμογή τιμής','Aumentar precio':'Αύξηση τιμής','Disminuir precio':'Μείωση τιμής','Precio personalizado':'Προσαρμοσμένη τιμή'}
 assert not (O/'localization_manifest.json').exists(),'Localization stage already generated'
 before=O/'baseline/localization';before.mkdir(exist_ok=True)
 if not (before/'catalog.json').exists():(before/'catalog.json').write_bytes(cpath.read_bytes())
 messages={m['source']:m for m in catalog['messages']};new=[]
 for source,index in phrases.items():
  if source in messages:
   assert messages[source]['context'][0]['boundary']=='original-ts2-price-dialog';new.append(messages[source]);continue
  id='%016X'%fnv(source);private='Elanvr/OpenForBusiness/Localization:'+id
  m=dict(id=id,source=source,aliases=[],context=[dict(boundary='original-ts2-price-dialog',layout='ABBA3900',tgi=table['tgi'],index=index,resource_sha256=table['sha256'])],private_key=private,private_stbl_key='%016X'%fnv(private),stbl_keys=[],format_signature=[])
  catalog['messages'].append(m);new.append(m)
 catalog['messages'].sort(key=lambda m:m['id']);cpath.write_text(json.dumps(catalog,ensure_ascii=False,indent=2),encoding='utf8')
 translations={}
 for locale in catalog['locales']:
  name=locale['locale'];p=B/'resources/localization/locales'/(name+'.json');d=json.loads(p.read_text(encoding='utf8'))
  if not (before/p.name).exists():(before/p.name).write_bytes(p.read_bytes())
  added={}
  for m in new:
   source=m['source'];index=phrases[source];language=locale['ts2_language'];value=greek[source]if language is None else table['strings'][str(language)][index];assert value.strip();d['translations'][m['id']]=value;added[int(m['private_stbl_key'],16)]=value
  p.write_text(json.dumps(d,ensure_ascii=False,indent=2),encoding='utf8');translations[locale['stbl']]=added
 # Regenerate only the numeric tree with the proven 0.30.3 algorithm. Do not
 # execute its historical diagnostic writes or change any old staging folder.
 code=(B/'tools/generate_localization_keys_0303.py').read_text(encoding='utf8');code=code[:code.index('# Record actual successful native experiment')];a=code.index("p=B/'src/Bootstrap.cs';");z=code.index("(O/'key_manifest.json')",a);code=code[:a]+code[z:];code=code.replace("D:/TS3_Modding_Build/OFB/localization_load_0_30_3",O.as_posix()).replace("version='0.30.3'","version='0.30.14'")
 exec(compile(code,str(B/'tools/generate_localization_keys_0303.py'),'exec'),{'__name__':'ticket_price_numeric_generator'})
 base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';out=O/'strings';out.mkdir(exist_ok=True);resources=[]
 for e in read_index(base):
  if e[0]!=0x220557da:continue
  code=e[2]>>56;old=read_table(read_resource(base,e));added=translations[code];assert not set(old)&set(added);rows=dict(old);rows.update(added);p=out/('%02x.stbl'%code);p.write_bytes(write_table(rows));assert read_table(p.read_bytes())==rows
  resources.append(dict(type=e[0],group=e[1],instance=e[2],file=p.relative_to(O).as_posix(),sha256=sha(p),added=len(added),preserved=len(old)))
 assert len(resources)==23
 report=dict(version='0.30.14',resources=resources,messages=new,original_table=table['tgi'],original_resource_sha256=table['sha256'],original_languages=22,authored_languages=['el-GR'],numeric_key_generation='same 0.30.3 algorithm; no added native calls')
 (O/'localization_manifest.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
 p=B/'resources/localization/extensions';p.mkdir(exist_ok=True);(p/'ticket_price_0_30_14.json').write_text(json.dumps(dict(source_table=table['tgi'],resource_sha256=table['sha256'],phrases=phrases,authored_greek=greek),ensure_ascii=False,indent=2),encoding='utf8')
 print('Six original UI phrases added to all 23 STBL tables; all previous strings preserved')
if __name__=='__main__':main()
