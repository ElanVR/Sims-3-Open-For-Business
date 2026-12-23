"""Original register TTAs captions, additive in23STBL; safe numeric runtime retained."""
from pathlib import Path
import sys,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
from build_localization_stbl_0300 import read_table,write_table
from dbpf import read_index,read_resource
O=Path('D:/TS3_Modding_Build/OFB/retail_service_fixes_0_33_6')
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,ensure_ascii=False,indent=2),encoding='utf8')
def main():
 c=load(B/'resources/localization/catalog.json');ep3=next(r for r in load(O/'research/register_EP3.json')if r['type']==0x54544173);ep9=next(r for r in load(O/'research/register_EP9.json')if r['type']==0x54544173);assert not ep3['strings']['decode_errors'];messages=[]
 for index,greek in [(3,'Εξυπηρέτηση αυτών των πελατών'),(4,'Πληρωμή αντικειμένων'),(6,'Ορισμός τιμής για όλα'),(7,'Ανάθεση')]:
  source=ep3['strings']['strings']['6'][index];m=find_message(c,source)
  if m is None:m=make_message(source,dict(original_tgi='54544173:7FDE81DC:0000000000000001',index=index,sha256=ep3['sha256'],greek='authored'));c['messages'].append(m)
  values={}
  for locale in c['locales']:
   lang=locale['ts2_language'];code=locale['locale']
   if lang is None:value=greek
   else:
    a=ep3['strings']['strings'].get(str(lang),[]);z=ep9['strings']['strings'].get(str(lang),[])
    if len(a)>index:value=a[index]
    elif len(z)>index:value=z[index]
    elif index==7:
     prior=find_message(c,'Asignar...');assert prior is not None;value=load(B/'resources/localization/locales'/(code+'.json'))['translations'][prior['id']].rstrip('.…')
    else:raise ValueError((lang,index,'Missing original register caption'))
   assert value.strip()and '\ufffd'not in value and signature(value)==signature(source),(code,source,value);values[code]=value
  messages.append(dict(source=source,id=m['id'],key=m['private_stbl_key'],values=values,index=index,original_tgi='54544173:7FDE81DC:0000000000000001',sha256=ep3['sha256']))
 for locale in c['locales']:
  p=B/'resources/localization/locales'/(locale['locale']+'.json');v=load(p)
  for message in messages:v['translations'][message['id']]=message['values'][locale['locale']]
  dump(p,v)
 c['messages'].sort(key=lambda m:m['id']);dump(B/'resources/localization/catalog.json',c)
 p=B/'tools/generate_localization_keys_0303.py';code=p.read_text(encoding='utf8');code=code[:code.index('# Record actual successful native experiment')];a=code.index("p=B/'src/Bootstrap.cs';");z=code.index("(O/'key_manifest.json')",a);code=code[:a]+code[z:];code=code.replace('D:/TS3_Modding_Build/OFB/localization_load_0_30_3',O.as_posix()).replace("version='0.30.3'","version='0.33.6'")
 p=B/'src/OFBLocalization.cs';prefix=p.read_text(encoding='utf8').split('  private static ulong Key(')[0];exec(compile(code,str(B/'tools/generate_localization_keys_0303.py'),'exec'),{'__name__':'register_numeric_generator'});assert p.read_text(encoding='utf8').split('  private static ulong Key(')[0]==prefix
 bycode={locale['stbl']:locale for locale in c['locales']};base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';resources=[]
 for e in read_index(base):
  if e[0]!=0x220557da:continue
  before=read_table(read_resource(base,e));rows=dict(before);locale=bycode[e[2]>>56]
  for message in messages:rows[int(message['key'],16)]=message['values'][locale['locale']]
  allowed={int(message['key'],16)for message in messages};assert all(rows[k]==v for k,v in before.items()if k not in allowed);p=O/'strings'/('%02x.stbl'%(e[2]>>56));p.parent.mkdir(exist_ok=True);p.write_bytes(write_table(rows));assert read_table(p.read_bytes())==rows;resources.append(dict(type=e[0],group=e[1],instance=e[2],file=p.relative_to(O).as_posix(),sha256=sha(p)))
 dump(O/'localization_manifest.json',dict(version='0.33.6',messages=messages,resources=resources,original_languages=22,greek='authored'));print('PASS:4 original register captions,23 locales, numeric runtime unchanged.')
if __name__=='__main__':main()
