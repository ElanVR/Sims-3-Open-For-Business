"""Original recipe pie-menu paths for all23 locales; additive to0.36.1."""
from pathlib import Path
import sys,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
from build_localization_stbl_0300 import read_table,write_table
from dbpf import read_index,read_resource
from package_mod import fnv
S=Path('D:/TS3_Modding_Build/OFB/restaurant_rebuild_0_36_2')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.1/Elanvr_OpenForBusiness_TS3.package')
def read(p):return json.loads(p.read_text(encoding='utf8'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 c=read(B/'resources/localization/catalog.json');original=read(S/'original_order_paths.json');messages=[]
 for source,index in [('Pedir para mí',186),('Pedir para todos',212),('{0} (§{1})',None),(':: {0} ::',None),('Pedir',190),('Cambiar mi pedido',201)]:
  row=next((r for r in original if r['index']==index),None)
  context=dict(feature='restaurant visitor recipe pie menu 0.36.2',original_tgi=row['tgi']if row else None,original_index=index,original_sha256=row['sha256']if row else None,translation='Original TS2 path; Greek authored'if row else 'Shared numeric price/selection presentation')
  m=find_message(c,source)
  if m is None:m=make_message(source,context);c['messages'].append(m)
  values={}
  for loc in c['locales']:
   if row is None:value=source
   elif loc['ts2_language'] is None:value={186:'Παραγγελία για εμένα',212:'Παραγγελία για όλους',190:'Παραγγελία',201:'Αλλαγή της παραγγελίας μου'}[index]
   else:value=row['values'][str(loc['ts2_language'])].split('/')[0].replace('...','').replace('…','').strip()
   assert value and signature(value)==signature(source)and '\ufffd'not in value,(loc,value)
   values[loc['locale']]=value
  messages.append(dict(source=source,id=m['id'],key=m['private_stbl_key'],values=values,provenance=context))
 for loc in c['locales']:
  p=B/'resources/localization/locales'/(loc['locale']+'.json');d=read(p)
  for m in messages:d['translations'][m['id']]=m['values'][loc['locale']]
  dump(p,d)
 c['messages'].sort(key=lambda m:m['id']);dump(B/'resources/localization/catalog.json',c)
 runtime=B/'modules/shared/localization/OFBLocalization.cs';prefix=runtime.read_text(encoding='utf8').split('  private static ulong Key(')[0]
 generator=B/'tools/generate_localization_keys_0303.py';code=generator.read_text(encoding='utf8').split('# Record actual successful native experiment')[0];a=code.index("p=B/'src/Bootstrap.cs';");z=code.index("(O/'key_manifest.json')",a);code=code[:a]+code[z:];code=code.replace('D:/TS3_Modding_Build/OFB/localization_load_0_30_3',S.as_posix()).replace("version='0.30.3'","version='0.36.2'")
 exec(compile(code,str(generator),'exec'),{'__name__':'restaurant_audit_keys'});assert prefix==runtime.read_text(encoding='utf8').split('  private static ulong Key(')[0]
 resources=[];bycode={loc['stbl']:loc for loc in c['locales']}
 for e in read_index(BASE):
  if e[0]!=0x220557da or e[2]&0x00FFFFFFFFFFFFFF!=fnv('Elanvr.OpenForBusiness.Localization.Strings')&0x00FFFFFFFFFFFFFF:continue
  before=read_table(read_resource(BASE,e));rows=dict(before);loc=bycode[e[2]>>56]
  for m in messages:rows[int(m['key'],16)]=m['values'][loc['locale']]
  assert all(rows[k]==v for k,v in before.items())and len(rows)==len(before)+len(messages)
  p=S/'strings'/('%02x.stbl'%(e[2]>>56));p.parent.mkdir(exist_ok=True);p.write_bytes(write_table(rows));assert read_table(p.read_bytes())==rows
  resources.append(dict(type=e[0],group=e[1],instance=e[2],file=p.relative_to(S).as_posix(),sha256=sha(p)))
 assert len(resources)==23;dump(S/'localization_manifest.json',dict(resources=resources,messages=messages));print('PASS: 6 messages in 23 locales; previous strings and numeric runtime preserved')
if __name__=='__main__':main()
