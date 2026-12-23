"""0.38.40 localization: no staff cap per business (user 13/12/2026: «Podrías retirar el limite de 8 empleados por
negocio?»). The hire result notice loses its «/8»: «Empleados contratados: {0}. Personal: {1}.» Each translation is the
0.38.39 one of «Empleados contratados: {0}. Personal: {1}/8.» without the «/8» (no-NO also drops the repeated word).
The old message stays in the catalog (unused) so the release stays additive.
Additive and idempotent: existing messages and translations are never changed.
"""
from pathlib import Path
import sys,json
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
O=Path('D:/TS3_Modding_Build/OFB/staff_cap_0_38_40')
FEATURE='no staff cap 0.38.40'
TRANSLATION="0.38.39 translation of 'Empleados contratados: {0}. Personal: {1}/8.' without '/8'"
OLD='Empleados contratados: {0}. Personal: {1}/8.'
NEW='Empleados contratados: {0}. Personal: {1}.'
FIX={'no-NO':'Nyansatte: {0}. Ansatte: {1}.'}
def read(p):return json.loads(p.read_text(encoding='utf8'))
def dump(p,v):p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
def derive(c):
 old=find_message(c,OLD);assert old is not None,OLD;values={}
 for loc in c['locales']:
  code=loc['locale'];v=read(B/'resources/localization/locales'/(code+'.json'))['translations'][old['id']]
  assert v.count('{1}/8')==1,(code,v);values[code]=FIX.get(code,v.replace('{1}/8','{1}'))
 assert values['es-ES']==values['es-MX']==NEW,values['es-ES'];return values
def strings():return{NEW:derive(read(B/'resources/localization/catalog.json'))}
def main():
 cp=B/'resources/localization/catalog.json';c=read(cp);messages=[]
 for source,values in {NEW:derive(c)}.items():
  assert set(values)=={loc['locale']for loc in c['locales']},source
  for loc,value in values.items():assert value and signature(value)==signature(source)and'%'not in value and'/8'not in value,(source,loc,value)
  context=dict(feature=FEATURE,translation=TRANSLATION)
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
 print('PASS:',len(messages),'messages,',added,'translations added in',len(c['locales']),'locales')
if __name__=='__main__':main()
