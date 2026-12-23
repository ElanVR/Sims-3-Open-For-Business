"""0.38.26 unnamed lot texts in the catalog and all 23 locales (user, 10/12/2026: «Texto "este solar"»).

A lot without name or address (bench 20261210_053453: the purchased community lot) made the confirmation read
"abrir un negocio en ?". Two whole sentences replace the {0} forms for that case:
- "¿Seguro que quieres abrir un negocio en este solar?"  (confirmation, BusinessUI.ConfirmCreation)
- "Registrar negocio en este solar"                      (device menu, BusinessPhone.Definition)
Authored; each language reuses the lot word of its existing "Contratar empleados para este solar" row
(TS3's own wording) and the phrasing of its existing "{0}" row.
Additive and idempotent: existing messages and translations are never changed.
"""
from pathlib import Path
import sys,json
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
O=Path('D:/TS3_Modding_Build/OFB/unnamed_lot_0_38_26')
FEATURE='unnamed lot business texts 0.38.26'
TRANSLATION='Authored; lot word from each locale\'s "Contratar empleados para este solar" row'
STRINGS={
 '¿Seguro que quieres abrir un negocio en este solar?':{
  'en-US':'Are you sure you want to start a business on this lot?','zh-CHS':'确定要在此地块开办商业吗？','zh-TW':'確定要在此用地開辦事業嗎？',
  'cs-CZ':'Opravdu chcete zahájit podnikání na tomto pozemku?','da-DK':'Er du sikker på, at du vil starte en forretning på denne grund?',
  'nl-NL':'Weet je zeker dat je een bedrijf wilt beginnen op deze kavel?','fi-FI':'Haluatko varmasti perustaa yrityksen tälle tontille?',
  'fr-FR':'Voulez-vous vraiment ouvrir un commerce sur ce terrain ?','de-DE':'Möchtest du wirklich ein Geschäft auf diesem Grundstück eröffnen?',
  'el-GR':'Σίγουρα θέλεις να ανοίξεις επιχείρηση σε αυτό το οικόπεδο;','hu-HU':'Biztosan üzletet szeretnél nyitni ezen a telken?',
  'it-IT':'Vuoi davvero aprire un\'attività in questo lotto?','ja-JP':'この区画でビジネスを始めますか？','ko-KR':'이 부지에서 사업을 시작하시겠습니까?',
  'no-NO':'Er du sikker på at du vil starte en forretning på denne tomten?','pl-PL':'Czy na pewno chcesz otworzyć firmę na tej parceli?',
  'pt-PT':'Tens a certeza de que queres abrir um negócio neste lote?','pt-BR':'Tem certeza de que deseja abrir um negócio neste lote?',
  'ru-RU':'Вы уверены, что хотите открыть бизнес на этом участке?','es-ES':'¿Seguro que quieres abrir un negocio en este solar?',
  'es-MX':'¿Seguro que quieres abrir un negocio en este solar?','sv-SE':'Vill du verkligen starta ett företag på denna tomt?',
  'th-TH':'คุณแน่ใจหรือไม่ว่าต้องการเริ่มธุรกิจบนพื้นที่นี้?'},
 'Registrar negocio en este solar':{
  'en-US':'Register Business on This Lot','zh-CHS':'在此地块注册业务','zh-TW':'在此用地註冊業務','cs-CZ':'Zaregistrovat firmu na tomto pozemku',
  'da-DK':'Registrer virksomhed på denne grund','nl-NL':'Bedrijf registreren op deze kavel','fi-FI':'Rekisteröi yritys tälle tontille',
  'fr-FR':'Enregistrer un commerce sur ce terrain','de-DE':'Geschäft auf diesem Grundstück registrieren','el-GR':'Εγγραφή επιχείρησης σε αυτό το οικόπεδο',
  'hu-HU':'Vállalkozás regisztrálása ezen a telken','it-IT':'Registra l\'attività su questo lotto','ja-JP':'この区画にビジネスを登録する',
  'ko-KR':'이 부지에 업체 등록','no-NO':'Registrer virksomhet på denne tomten','pl-PL':'Zarejestruj firmę na tej parceli','pt-PT':'Registrar negócio neste lote',
  'pt-BR':'Registrar negócio neste lote','ru-RU':'Зарегистрировать бизнес на этом участке','es-ES':'Registrar negocio en este solar',
  'es-MX':'Registrar negocio en este solar','sv-SE':'Registrera företag på denna tomt','th-TH':'ลงทะเบียนธุรกิจบนพื้นที่นี้'},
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
