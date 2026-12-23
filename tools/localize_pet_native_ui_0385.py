"""0.38.5 native pet purchase window: its new string in the catalog and all 23 locales.

- "Capa {0}": layer rows of the native layer table (user, 7/12: "Capa 4" instead of
  "Seleccionar capa 4"). Each language uses the word TS3 itself uses for a pet coat layer
  in that language (its CAS strings "Base Layer" 25b47375fe12d2eb / "Layers" 989b6638b9af3604);
  Simplified Chinese and Thai (no TS3 tables) authored.
- (8/12: the alternate-window entry "Comprar (interfaz TS3)" was dropped: the native window
  replaced the old one, so "Comprar" opens it; tools/localize_pet_native_release_0385.py.)

Additive and idempotent: existing messages and translations are never changed. The STBLs are
written when the release package is assembled (the catalog / locale files are the source).
"""
from pathlib import Path
import sys,json
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
O=Path('D:/TS3_Modding_Build/OFB/pet_native_ui_0_38_5')
STRINGS={
 'Capa {0}':dict(feature='native pet purchase window 0.38.5: layer table rows',translation='TS3 CAS layer word per language; zh-CHS and th-TH authored',values={
  'en-US':'Layer {0}','zh-CHS':'图层 {0}','zh-TW':'圖層 {0}','cs-CZ':'Vrstva {0}','da-DK':'Lag {0}','nl-NL':'Laag {0}','fi-FI':'Kerros {0}',
  'fr-FR':'Couche {0}','de-DE':'Layer {0}','el-GR':'Στρώμα {0}','hu-HU':'{0}. réteg','it-IT':'Strato {0}','ja-JP':'レイヤー{0}','ko-KR':'레이어 {0}',
  'no-NO':'Lag {0}','pl-PL':'Warstwa {0}','pt-PT':'Camada {0}','pt-BR':'Camada {0}','ru-RU':'Слой {0}','es-ES':'Capa {0}','es-MX':'Capa {0}',
  'sv-SE':'Lager {0}','th-TH':'เลเยอร์ {0}'}),
}
def read(p):return json.loads(p.read_text(encoding='utf8'))
def dump(p,v):p.write_text(json.dumps(v,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
def main():
 cp=B/'resources/localization/catalog.json';c=read(cp);messages=[]
 for source,info in STRINGS.items():
  values=info['values'];assert set(values)=={loc['locale']for loc in c['locales']},source
  for loc,value in values.items():assert value and signature(value)==signature(source)and'%'not in value,(source,loc,value)
  context=dict(feature=info['feature'],translation=info['translation'])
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
