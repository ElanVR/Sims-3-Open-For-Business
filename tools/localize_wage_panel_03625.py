"""0.36.25 TS2 wage panel and hire confirmation strings for all 23 locales; additive to the exact 0.36.24 tables.

Original TS2 texts are read fresh from the installed EP9 Text/Live.package
(STR# 0xFFFFFFFF:0xD8 business dialogs, 0xDC price/wage level names, 0xDB
tracker puck Profit/Value/Rank), never typed by hand, except Greek (no TS2
Greek). TS2's '%s' becomes '{0}' and its double spaces after a full stop become
one (no-break spaces, e.g. French ' :', are kept).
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
S=Path('D:/TS3_Modding_Build/OFB/wage_panel_0_36_25')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.24/Elanvr_OpenForBusiness_TS3.package')
BASE_SHA='e83d16a1cb1e4a0c5bc3f219d7fdb95669580ec970bdb10dfef77994ac102ff3'
LIVE='D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP9/TSData/Res/Text/Live.package'
# (Spanish source = TS2 es-ES text, STR# instance, index, Greek authored)
ORIGINALS=[('Ajustar salario',0xD8,31,'Ρύθμιση μισθού'),
           ('Salario:',0xD8,34,'Μισθός:'),
           ('Algunos de los Sims que quieres contratar ya tienen trabajo. ¿Seguro que quieres darles uno nuevo?',0xD8,43,'Ορισμένοι από τους Sims που θέλεις να προσλάβεις έχουν ήδη δουλειά. Σίγουρα θέλεις να τους δώσεις μια καινούργια;'),
           ('{0} ya tiene un trabajo. ¿Seguro que quieres darle uno nuevo a este Sim?',0xD8,44,'{0}: έχει ήδη δουλειά. Σίγουρα θέλεις να δώσεις σε αυτόν τον Sim μια καινούργια;'),
           ('Absurdamente mal pagado',0xDC,8,'Εξωφρενικά κακοπληρωμένος'),
           ('Muy mal pagado',0xDC,9,'Πολύ κακοπληρωμένος'),
           ('Mal pagado',0xDC,10,'Κακοπληρωμένος'),
           ('Salario justo',0xDC,11,'Δίκαια αμειβόμενος'),
           ('Salario excesivo',0xDC,12,'Υπερπληρωμένος'),
           ('Salario muy excesivo',0xDC,13,'Πολύ υπερπληρωμένος'),
           ('Salario absurdamente excesivo',0xDC,14,'Εξωφρενικά υπερπληρωμένος'),
           ('Ganancia: {0}',0xDB,0,'Κέρδος: {0}'),
           ('Valor: {0}',0xDB,1,'Αξία: {0}'),
           ('Nivel: {0}',0xDB,2,'Επίπεδο: {0}')]
# TS2 ships 'Profit: %s' (STR# 0xDB[0]) empty in Danish and Hungarian in every pack: authored like Greek.
GAPS={(0xDB,0,8):'Fortjeneste: {0}',(0xDB,0,28):'Nyereség: {0}'}
def read(p):return json.loads(p.read_text(encoding='utf8'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def clean(text):return re.sub(' {2,}',' ',text.replace('%s','{0}')).strip()
def main():
 if sha(BASE)!=BASE_SHA:raise SystemExit('Base 0.36.24 package hash mismatch')
 c=read(B/'resources/localization/catalog.json');messages=[];pk=Package(LIVE);tables={}
 root=fnv('Elanvr.OpenForBusiness.Localization.Strings')&0x00FFFFFFFFFFFFFF
 bycode0={loc['stbl']:loc['locale'] for loc in c['locales']};published={}
 for e in read_index(BASE):
  if e[0]==0x220557da and e[2]&0x00FFFFFFFFFFFFFF==root:published[bycode0[e[2]>>56]]=read_table(read_resource(BASE,e))
 for source,inst,index,greek in ORIGINALS:
  if inst not in tables:
   e=next(e for e in pk.entries if e[0]==0x53545223 and e[1]==0xFFFFFFFF and e[2]==inst);raw=pk.read(e);tables[inst]=(ts2_strings(raw),hashlib.sha256(raw).hexdigest())
  per,digest=tables[inst];assert clean(per[6][index])==source,(source,per[6][index])
  context=dict(feature='TS2 wage panel, hire confirmation and tracker puck 0.36.25',original_tgi=[0x53545223,0xFFFFFFFF,inst],original_index=index,original_sha256=digest,original_english=per[1][index],translation='Original TS2 text; Greek authored')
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
 generator=B/'tools/generate_localization_keys_0303.py';code=generator.read_text(encoding='utf8').split('# Record actual successful native experiment')[0];a=code.index("p=B/'src/Bootstrap.cs';");z=code.index("(O/'key_manifest.json')",a);code=code[:a]+code[z:];code=code.replace('D:/TS3_Modding_Build/OFB/localization_load_0_30_3',S.as_posix()).replace("version='0.30.3'","version='0.36.25'")
 exec(compile(code,str(generator),'exec'),{'__name__':'wage_panel_keys'});assert prefix==runtime.read_text(encoding='utf8').split('  private static ulong Key(')[0]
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
