"""0.36.3 visitor restaurant strings for all 23 locales; additive to the exact 0.36.2 tables.

Original TS2 texts are read fresh from the installed EP9 package (STR#/TTAs),
never typed by hand, except Greek (no TS2 Greek) and the numeric '§{0}'.
"""
from pathlib import Path
import sys,json,hashlib,struct
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
from build_localization_stbl_0300 import read_table,write_table
from dbpf import read_index,read_resource
from package_mod import fnv
from ts2_reader import Package
S=Path('D:/TS3_Modding_Build/OFB/restaurant_parity_0_36_3')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.2/Elanvr_OpenForBusiness_TS3.package')
BASE_SHA='a8108209d357d13b7c2f8ca98865c438bc573df9078579395363a3dac32d5598'
EP9='D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP9/TSData/Res/Objects/objects.package'
EP2='D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP2/TSData/Res/Objects/objects.package'
def read(p):return json.loads(p.read_text(encoding='utf8'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def ts2_strings(raw):
 fmt,n=struct.unpack_from('<HH',raw,64);pos=68;per={}
 if fmt!=0xFFFD:raise ValueError('Unexpected TS2 string format')
 for _ in range(n):
  lang=raw[pos];pos+=1;e=raw.index(b'\0',pos);s=raw[pos:e].decode('utf8');pos=raw.index(b'\0',e+1)+1;per.setdefault(lang,[]).append(s)
 return per
# (Spanish source, TS2 type, group, instance, index, Greek authored)
# (Spanish source, TS2 type, group, instance, index, Greek authored, path segment, package)
ORIGINALS=[('Elección del chef',0x53545223,2130832425,302,207,'Επιλογή του σεφ',-1,EP9),
           ('Dar propina',0x54544173,0x7F46B637,128,0,'Δώσε φιλοδώρημα',-1,EP9),
           # D1 FoodSocial pie menu: EP2 dining chair 7F1FCAC0 TTAs 0x80.
           ('Besar...',0x54544173,0x7F1FCAC0,0x80,2,'Φιλί...',0,EP2),('Soplar beso',0x54544173,0x7F1FCAC0,0x80,2,'Στείλε φιλί',1,EP2),
           ('Irritar...',0x54544173,0x7F1FCAC0,0x80,3,'Εκνευρισμός...',0,EP2),('Arrojar la bebida',0x54544173,0x7F1FCAC0,0x80,3,'Πέτα το ποτό',1,EP2),
           ('Coquetear...',0x54544173,0x7F1FCAC0,0x80,4,'Φλερτ...',0,EP2),('Dar un bocadito',0x54544173,0x7F1FCAC0,0x80,4,'Τάισε μια μπουκιά',1,EP2),
           ('Jugar...',0x54544173,0x7F1FCAC0,0x80,5,'Παιχνίδι...',0,EP2),('Robar un bocadito',0x54544173,0x7F1FCAC0,0x80,5,'Κλέψε μια μπουκιά',1,EP2),
           ('Arrojar la comida',0x54544173,0x7F1FCAC0,0x80,16,'Πέτα το φαγητό',1,EP2),
           ('Proponer...',0x54544173,0x7F1FCAC0,0x80,6,'Πρόταση...',0,EP2),('Compromiso por sorpresa',0x54544173,0x7F1FCAC0,0x80,6,'Αιφνιδιαστικός αρραβώνας',1,EP2),
           ('Acariciar manos',0x54544173,0x7F1FCAC0,0x80,7,'Χάιδεψε τα χέρια',1,EP2),
           ('Entretener...',0x54544173,0x7F1FCAC0,0x80,8,'Διασκέδαση...',0,EP2),('Brindar',0x54544173,0x7F1FCAC0,0x80,8,'Πρόποση',1,EP2)]
def main():
 if sha(BASE)!=BASE_SHA:raise SystemExit('Base 0.36.2 package hash mismatch')
 c=read(B/'resources/localization/catalog.json');packs={};messages=[]
 # Published 0.36.2 tables: a key that already exists keeps its released
 # translation in every locale (the same Spanish source is one message).
 bycode0={loc['stbl']:loc['locale'] for loc in c['locales']};published={}
 for e in read_index(BASE):
  if e[0]==0x220557da and e[2]&0x00FFFFFFFFFFFFFF==fnv('Elanvr.OpenForBusiness.Localization.Strings')&0x00FFFFFFFFFFFFFF:published[bycode0[e[2]>>56]]=read_table(read_resource(BASE,e))
 for source,typ,grp,inst,index,greek,segment,package in ORIGINALS:
  pk=packs.setdefault(package,Package(package));e=next(e for e in pk.entries if e[0]==typ and e[1]==grp and e[2]==inst);raw=pk.read(e);per=ts2_strings(raw)
  context=dict(feature='restaurant visitor 0.36.3',original_tgi=[typ,grp,inst],original_index=index,original_sha256=hashlib.sha256(raw).hexdigest(),translation='Original TS2 text; Greek authored')
  m=find_message(c,source)
  if m is None:m=make_message(source,context);c['messages'].append(m)
  values={}
  for loc in c['locales']:
   value=greek if loc['ts2_language']is None else per[loc['ts2_language']][index].split('/')[segment].strip()
   if segment!=0:value=value.replace('...','').replace('…','').strip()
   assert value and signature(value)==signature(source)and '\ufffd'not in value,(loc,value)
   values[loc['locale']]=value
  k=int(m['private_stbl_key'],16)
  if k in published['en-US']:values={loc:published[loc][k] for loc in published};context=dict(context,reused_published_translation=True)
  messages.append(dict(source=source,id=m['id'],key=m['private_stbl_key'],values=values,provenance=context))
 source='§{0}';context=dict(feature='restaurant manual tip amount 0.36.3',translation='Shared numeric amount presentation (Person 212F amounts)')
 m=find_message(c,source)
 if m is None:m=make_message(source,context);c['messages'].append(m)
 messages.append(dict(source=source,id=m['id'],key=m['private_stbl_key'],values={loc['locale']:source for loc in c['locales']},provenance=context))
 for loc in c['locales']:
  p=B/'resources/localization/locales'/(loc['locale']+'.json');d=read(p)
  for m in messages:d['translations'][m['id']]=m['values'][loc['locale']]
  dump(p,d)
 c['messages'].sort(key=lambda m:m['id']);dump(B/'resources/localization/catalog.json',c)
 runtime=B/'modules/shared/localization/OFBLocalization.cs';prefix=runtime.read_text(encoding='utf8').split('  private static ulong Key(')[0]
 generator=B/'tools/generate_localization_keys_0303.py';code=generator.read_text(encoding='utf8').split('# Record actual successful native experiment')[0];a=code.index("p=B/'src/Bootstrap.cs';");z=code.index("(O/'key_manifest.json')",a);code=code[:a]+code[z:];code=code.replace('D:/TS3_Modding_Build/OFB/localization_load_0_30_3',S.as_posix()).replace("version='0.30.3'","version='0.36.3'")
 exec(compile(code,str(generator),'exec'),{'__name__':'restaurant_parity_keys'});assert prefix==runtime.read_text(encoding='utf8').split('  private static ulong Key(')[0]
 resources=[];bycode={loc['stbl']:loc for loc in c['locales']}
 for e in read_index(BASE):
  if e[0]!=0x220557da or e[2]&0x00FFFFFFFFFFFFFF!=fnv('Elanvr.OpenForBusiness.Localization.Strings')&0x00FFFFFFFFFFFFFF:continue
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
