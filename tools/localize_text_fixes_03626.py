"""0.36.26 restaurant booth social names for all 23 locales; additive to the exact 0.36.25 tables.

"Acurrucarse", "Charla amorosa" and "Besuqueo ardiente" (RestaurantDiningSocials)
were shown in Spanish in every language: they never reached the catalog. Their
originals are the TS2 Nightlife booth pie menu, EP2 objects.package TTAs
0x7FECE1E3:0x80 [0] Cuddle, [1] Love Talk, [2] Hot Smooch.

Original TS2 texts are read fresh from the installed package, never typed by
hand, except Greek (no TS2 Greek).
"""
from pathlib import Path
import sys,json,hashlib,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
from localize_restaurant_menus_0366 import ts2_strings
from build_localization_stbl_0300 import read_table,write_table
from dbpf import read_index,read_resource
from package_mod import fnv
from ts2_reader import Package
S=Path('D:/TS3_Modding_Build/OFB/text_fixes_0_36_26')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.25/Elanvr_OpenForBusiness_TS3.package')
BASE_SHA='4f49f721a93aa7521001c54756b7ae86f1d78ef85b3181317d0fcfd32954677c'
EP2='D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP2/TSData/Res/Objects/objects.package'
# (Spanish source = TS2 es-ES text, TTAs group, instance, index, Greek authored)
ORIGINALS=[('Acurrucarse',0x7FECE1E3,0x80,0,'Αγκαλίτσες'),
           ('Charla amorosa',0x7FECE1E3,0x80,1,'Ερωτική κουβέντα'),
           ('Besuqueo ardiente',0x7FECE1E3,0x80,2,'Καυτό φιλί')]
GAPS={}
def read(p):return json.loads(p.read_text(encoding='utf8'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def clean(text):return re.sub(' {2,}',' ',text.replace('%s','{0}')).strip()
def main():
 if sha(BASE)!=BASE_SHA:raise SystemExit('Base 0.36.25 package hash mismatch')
 c=read(B/'resources/localization/catalog.json');messages=[];pk=Package(EP2);tables={}
 root=fnv('Elanvr.OpenForBusiness.Localization.Strings')&0x00FFFFFFFFFFFFFF
 bycode0={loc['stbl']:loc['locale'] for loc in c['locales']};published={}
 for e in read_index(BASE):
  if e[0]==0x220557da and e[2]&0x00FFFFFFFFFFFFFF==root:published[bycode0[e[2]>>56]]=read_table(read_resource(BASE,e))
 for source,group,inst,index,greek in ORIGINALS:
  if inst not in tables:
   e=next(e for e in pk.entries if e[0]==0x54544173 and e[1]==group and e[2]==inst);raw=pk.read(e);tables[inst]=(ts2_strings(raw),hashlib.sha256(raw).hexdigest())
  per,digest=tables[inst];assert clean(per[6][index])==source,(source,per[6][index])
  context=dict(feature='restaurant booth socials 0.36.26',original_tgi=[0x54544173,group,inst],original_index=index,original_sha256=digest,original_english=per[1][index],translation='Original TS2 text; Greek authored')
  m=find_message(c,source)
  if m is None:m=make_message(source,context);c['messages'].append(m)
  values={}
  for loc in c['locales']:
   gap=GAPS.get((inst,index,loc['ts2_language']))
   value=greek if loc['ts2_language']is None else gap if gap else clean(per[loc['ts2_language']][index])
   if gap:context=dict(context,authored_gaps=sorted(set(context.get('authored_gaps',[]))|{loc['locale']}))
   assert value and signature(value)==signature(source)and '\ufffd'not in value and '%'not in value,(loc,value)
   values[loc['locale']]=value
  k=int(m['private_stbl_key'],16)
  if k in published['en-US']:values={loc:published[loc][k] for loc in published};context=dict(context,reused_published_translation=True)
  messages.append(dict(source=source,id=m['id'],key=m['private_stbl_key'],values=values,provenance=context))
 for loc in c['locales']:
  p=B/'resources/localization/locales'/(loc['locale']+'.json');d=read(p)
  for m in messages:d['translations'][m['id']]=m['values'][loc['locale']]
  dump(p,d)
 c['messages'].sort(key=lambda m:m['id']);dump(B/'resources/localization/catalog.json',c)
 runtime=B/'modules/shared/localization/OFBLocalization.cs';prefix=runtime.read_text(encoding='utf8').split('  private static ulong Key(')[0]
 (S/'before').mkdir(parents=True,exist_ok=True)
 generator=B/'tools/generate_localization_keys_0303.py';code=generator.read_text(encoding='utf8').split('# Record actual successful native experiment')[0];a=code.index("p=B/'src/Bootstrap.cs';");z=code.index("(O/'key_manifest.json')",a);code=code[:a]+code[z:];code=code.replace('D:/TS3_Modding_Build/OFB/localization_load_0_30_3',S.as_posix()).replace("version='0.30.3'","version='0.36.26'")
 exec(compile(code,str(generator),'exec'),{'__name__':'text_fixes_keys'});assert prefix==runtime.read_text(encoding='utf8').split('  private static ulong Key(')[0]
 resources=[];bycode={loc['stbl']:loc for loc in c['locales']}
 for e in read_index(BASE):
  if e[0]!=0x220557da or e[2]&0x00FFFFFFFFFFFFFF!=root:continue
  before=read_table(read_resource(BASE,e));rows=dict(before);loc=bycode[e[2]>>56];added=0
  for m in messages:
   k=int(m['key'],16)
   if k in before:assert before[k]==m['values'][loc['locale']],(loc['locale'],m['source']);continue
   rows[k]=m['values'][loc['locale']];added+=1
  assert all(rows[k]==v for k,v in before.items())and len(rows)==len(before)+added
  p=S/'strings'/('%02x.stbl'%(e[2]>>56));p.parent.mkdir(exist_ok=True);p.write_bytes(write_table(rows));assert read_table(p.read_bytes())==rows
  resources.append(dict(type=e[0],group=e[1],instance=e[2],file=p.relative_to(S).as_posix(),sha256=sha(p),added=added))
 assert len(resources)==23;dump(S/'localization_manifest.json',dict(resources=resources,messages=messages))
 print('PASS:',len(messages),'messages in 23 locales; previous strings preserved; added per table',sorted({r['added']for r in resources}))
if __name__=='__main__':main()
