"""0.38.30 post name "Masajista" (user, 10/12/2026: an employee moved to another post must not keep the old one in
his info): the massage table's fixed post is shown as the current task, like the lemonade stand and the workbenches.
Authored. Additive and idempotent: existing messages and translations are never changed.
"""
from pathlib import Path
import sys,json
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
O=Path('D:/TS3_Modding_Build/OFB/staff_posts_0_38_30')
FEATURE='staff post names 0.38.30'
TRANSLATION="Authored; same register as the 0.38.28 post names (Florista, Fabricante de juguetes)"
STRINGS={
 'Masajista':{'en-US':'Massage Therapist','zh-CHS':'按摩师','zh-TW':'按摩師','cs-CZ':'Masér','da-DK':'Massør','nl-NL':'Masseur','fi-FI':'Hieroja','fr-FR':'Masseur','de-DE':'Masseur','el-GR':'Μασέρ','hu-HU':'Masszőr','it-IT':'Massaggiatore','ja-JP':'マッサージ師','ko-KR':'마사지사','no-NO':'Massør','pl-PL':'Masażysta','pt-PT':'Massagista','pt-BR':'Massagista','ru-RU':'Массажист','es-ES':'Masajista','es-MX':'Masajista','sv-SE':'Massör','th-TH':'หมอนวด'},
}
def read(p):return json.loads(p.read_text(encoding='utf8'))
def dump(p,v):p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
def main():
 cp=B/'resources/localization/catalog.json';c=read(cp);messages=[]
 for source,values in STRINGS.items():
  assert set(values)=={loc['locale']for loc in c['locales']},source
  for loc,value in values.items():assert value and signature(value)==signature(source)and'%'not in value,(source,loc,value)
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
