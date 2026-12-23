"""Original TS2 ordering labels in 22 locales; authored Greek fallback."""
from pathlib import Path
import sys,json,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
from build_localization_stbl_0300 import read_table,write_table
from dbpf import read_index,read_resource
from package_mod import fnv
S=Path('D:/TS3_Modding_Build/OFB/restaurant_visitors_0_36_0')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.38/Elanvr_OpenForBusiness_TS3.package')
def read(p):return json.loads(p.read_text(encoding='utf8'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2,ensure_ascii=False),encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 c=read(B/'resources/localization/catalog.json');labels={r['index']:r for r in read(S/'original_order_labels.json')};messages=[]
 for source,index in [('Terminar de pedir',189),('Pedir para {0}',185)]:
  row=labels[index];context=dict(feature='restaurant visitor ordering',original_tgi=row['tgi'],original_index=index,original_sha256=row['sha256'],greek='Authored; TS2 has no Greek table')
  m=find_message(c,source)
  if m is None:m=make_message(source,context);c['messages'].append(m)
  values={}
  for loc in c['locales']:
   if loc['ts2_language'] is None:value='Ολοκλήρωση παραγγελίας' if index==189 else 'Παραγγελία για {0}'
   else:
    value=row['values'][str(loc['ts2_language'])]
    if index==185:value=value.split('/')[0].replace('$NameLocal:8','{0}').replace('...','').replace('…','').strip()
   assert value and signature(value)==signature(source) and '\ufffd' not in value,(loc,value)
   values[loc['locale']]=value
  messages.append(dict(source=source,id=m['id'],key=m['private_stbl_key'],values=values,provenance=context))
 for loc in c['locales']:
  p=B/'resources/localization/locales'/(loc['locale']+'.json');d=read(p)
  for m in messages:d['translations'][m['id']]=m['values'][loc['locale']]
  dump(p,d)
 c['messages'].sort(key=lambda m:m['id']);dump(B/'resources/localization/catalog.json',c)
 runtime=B/'modules/shared/localization/OFBLocalization.cs';backup=S/'baseline_sources/modules/shared/localization/OFBLocalization.cs';backup.parent.mkdir(exist_ok=True,parents=True)
 if not backup.exists():shutil.copy2(runtime,backup)
 baseline=read(S/'baseline_sources.json');baseline[runtime.relative_to(B).as_posix()]=sha(backup);dump(S/'baseline_sources.json',baseline)
 generator=B/'tools/generate_localization_keys_0303.py';code=generator.read_text(encoding='utf8').split('# Record actual successful native experiment')[0];a=code.index("p=B/'src/Bootstrap.cs';");z=code.index("(O/'key_manifest.json')",a);code=code[:a]+code[z:];code=code.replace('D:/TS3_Modding_Build/OFB/localization_load_0_30_3',S.as_posix()).replace("version='0.30.3'","version='0.36.0'")
 prefix=runtime.read_text(encoding='utf8').split('  private static ulong Key(')[0];exec(compile(code,str(generator),'exec'),{'__name__':'visitor_keys'});assert prefix==runtime.read_text(encoding='utf8').split('  private static ulong Key(')[0]
 resources=[];bycode={loc['stbl']:loc for loc in c['locales']}
 for e in read_index(BASE):
  if e[0]!=0x220557da or e[2]&0x00FFFFFFFFFFFFFF!=fnv('Elanvr.OpenForBusiness.Localization.Strings')&0x00FFFFFFFFFFFFFF:continue
  before=read_table(read_resource(BASE,e));rows=dict(before);loc=bycode[e[2]>>56]
  for m in messages:rows[int(m['key'],16)]=m['values'][loc['locale']]
  assert all(rows[k]==v for k,v in before.items()) and len(rows)==len(before)+2
  p=S/'strings'/('%02x.stbl'%(e[2]>>56));p.parent.mkdir(exist_ok=True);p.write_bytes(write_table(rows));assert read_table(p.read_bytes())==rows
  resources.append(dict(type=e[0],group=e[1],instance=e[2],file=p.relative_to(S).as_posix(),sha256=sha(p)))
 assert len(resources)==23;dump(S/'localization_manifest.json',dict(resources=resources,messages=messages));print('PASS: two labels in 23 locales; all earlier STBL entries and numeric runtime preserved')
if __name__=='__main__':main()
