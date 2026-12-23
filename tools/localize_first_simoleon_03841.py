"""0.38.41 localization: TS2 First Simoleon Award texts, read fresh from the installed TS2 EP9 objects.package (never
typed by hand, except Greek: TS2 has no Greek).
  Premio "Primer simoleón"           CTSS 0x7F1CB141:0x7D0[0]     (object name)
  ¡Felicidades! ... {0} ... {1} ...  STR# 0x7FD46CD0:0x12D[50]    (BHAV 04FE dialog: $NeighborLocal:0 -> {0} owner,
                                                                   $LotNameLocalByLotId:1 -> {1} business)
  Éste es el primer simoleón ...     STR# 0x7F1CB141:0x12D[0]     (View: $PropertyGlobalString:1:2 -> {0} business,
                                                                   $PropertyGlobalString:1:3 -> {1} owner)
  Ver                                TTAs 0x7F1CB141:0x1[0]       (interaction name)
TS2 double spaces after a full stop become one (no-break spaces are kept). Additive and idempotent.
"""
from pathlib import Path
import sys,json,re,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
from localize_restaurant_menus_0366 import ts2_strings
from ts2_reader import Package
O=Path('D:/TS3_Modding_Build/OFB/first_simoleon_0_38_41')
PACKAGE='D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP9/TSData/Res/Objects/objects.package'
FEATURE='TS2 First Simoleon Award 0.38.41'
TOKENS=[('$NeighborLocal:0','{0}'),('$LotNameLocalByLotId:1','{1}'),('$PropertyGlobalString:1:2','{0}'),('$PropertyGlobalString:1:3','{1}')]
ORIGINALS=[('Premio "Primer simoleón"',0x43545353,0x7F1CB141,0x7D0,0,'Βραβείο «Πρώτο Simoleon»'),
 ('¡Felicidades! Éste es el primer simoleón ganado por {0} a través de {1}. Se ha colocado en el inventario de {0}. ¡Exhibe este premio con orgullo para que todos lo vean!',0x53545223,0x7FD46CD0,0x12D,50,
  'Συγχαρητήρια! Αυτό είναι το πρώτο Simoleon που κέρδισε {0} από {1}. Τοποθετήθηκε στο απόθεμα του Sim {0}. Εκθέστε αυτό το βραβείο με περηφάνια για να το βλέπουν όλοι!'),
 ('Éste es el primer simoleón ganado en {0} por {1}.',0x53545223,0x7F1CB141,0x12D,0,'Αυτό είναι το πρώτο Simoleon που κερδήθηκε στο {0} από {1}.'),
 ('Ver',0x54544173,0x7F1CB141,0x1,0,'Προβολή')]
def read(p):return json.loads(p.read_text(encoding='utf8'))
def dump(p,v):p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
def clean(text):
 for a,b in TOKENS:text=text.replace(a,b)
 return re.sub(' {2,}',' ',text).strip()
def fields(text):return sorted(set(re.findall(r'\{\d\}',text)))
def collect(c):
 pk=Package(PACKAGE);result=[]
 for source,typ,grp,inst,index,greek in ORIGINALS:
  e=next(e for e in pk.entries if e[0]==typ and e[1]==grp and e[2]==inst);raw=pk.read(e);per=ts2_strings(raw)
  assert clean(per[6][index])==source,(source,per[6][index])
  values={}
  for loc in c['locales']:
   lang=loc['ts2_language'];value=greek if lang is None else clean(per[lang][index])
   assert value and '$' not in value and '%' not in value and '\ufffd' not in value and fields(value)==fields(source),(loc['locale'],value)
   values[loc['locale']]=value
  result.append((source,values,dict(feature=FEATURE,original_tgi=['%08X'%typ,'%08X'%grp,'%X'%inst],original_index=index,original_sha256=hashlib.sha256(raw).hexdigest(),original_english=per[1][index],translation='Original TS2 text; Greek authored')))
 return result
def strings():return{s:v for s,v,_ in collect(read(B/'resources/localization/catalog.json'))}
def main():
 cp=B/'resources/localization/catalog.json';c=read(cp);messages=[]
 for source,values,context in collect(c):
  m=find_message(c,source)
  if m is None:m=make_message(source,context);c['messages'].append(m)
  messages.append(dict(source=source,id=m['id'],key=m['private_stbl_key'],values=values,provenance=context))
 added=0
 for loc in c['locales']:
  p=B/'resources/localization/locales'/(loc['locale']+'.json');d=read(p)
  for m in messages:
   old=d['translations'].get(m['id'])
   if old is None:d['translations'][m['id']]=m['values'][loc['locale']];added+=1
   else:assert old==m['values'][loc['locale']],(loc['locale'],m['source'],old)
  dump(p,d)
 c['messages'].sort(key=lambda m:m['id']);dump(cp,c)
 O.mkdir(parents=True,exist_ok=True);(O/'localization_messages.json').write_text(json.dumps(messages,ensure_ascii=False,indent=1),encoding='utf8')
 for m in messages:print(m['source'][:40],'|',m['values']['en-US'][:60],'|',m['values']['ja-JP'][:40])
 print('PASS:',len(messages),'messages,',added,'translations added in',len(c['locales']),'locales')
if __name__=='__main__':main()
