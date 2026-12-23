"""0.38.28 staff window texts in the catalog and all 23 locales (user, 10/12/2026: design A, list + card,
with badge icons and a skills summary).
- "En el solar" / "Fuera del solar": whether the selected employee is on the business lot;
- "{0} · nivel {1}": tooltip of each skill (name, level) in the card;
- post names and entries (user 10/12/2026): "Vendedor de limonada" / "Asignar vendedor de limonada", "Fabricante de robots" /
  "Asignar fabricante de robótica", "Fabricante de juguetes" / "Asignar fabricante de juguetes", "Florista" / "Asignar florista".
Authored; lot word from each locale's existing lot rows, skill word from "Habilidades".
Additive and idempotent: existing messages and translations are never changed.
"""
from pathlib import Path
import sys,json
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
O=Path('D:/TS3_Modding_Build/OFB/staff_picker_0_38_28')
FEATURE='staff window texts 0.38.28'
TRANSLATION="Authored; lot word from each locale's 'En este solar' / 'El solar ya no existe.' rows, skill word from 'Habilidades'"
STRINGS={
 'En el solar':{'en-US':'On the Lot','zh-CHS':'在地块上','zh-TW':'在地塊上','cs-CZ':'Na pozemku','da-DK':'På grunden','nl-NL':'Op de kavel','fi-FI':'Tontilla','fr-FR':'Sur le terrain','de-DE':'Auf dem Grundstück','el-GR':'Στο οικόπεδο','hu-HU':'A telken','it-IT':'Sul lotto','ja-JP':'区画内','ko-KR':'부지에 있음','no-NO':'På tomten','pl-PL':'Na parceli','pt-PT':'No lote','pt-BR':'No lote','ru-RU':'На участке','es-ES':'En el solar','es-MX':'En el solar','sv-SE':'På tomten','th-TH':'อยู่ในพื้นที่'},
 'Fuera del solar':{'en-US':'Away From the Lot','zh-CHS':'不在地块上','zh-TW':'不在地塊上','cs-CZ':'Mimo pozemek','da-DK':'Væk fra grunden','nl-NL':'Niet op de kavel','fi-FI':'Poissa tontilta','fr-FR':'Hors du terrain','de-DE':'Nicht auf dem Grundstück','el-GR':'Εκτός οικοπέδου','hu-HU':'Nincs a telken','it-IT':'Fuori dal lotto','ja-JP':'区画外','ko-KR':'부지에 없음','no-NO':'Borte fra tomten','pl-PL':'Poza parcelą','pt-PT':'Fora do lote','pt-BR':'Fora do lote','ru-RU':'Не на участке','es-ES':'Fuera del solar','es-MX':'Fuera del solar','sv-SE':'Borta från tomten','th-TH':'ไม่อยู่ในพื้นที่'},
 '{0} · nivel {1}':{'en-US':'{0} · Level {1}','zh-CHS':'{0} · 等级 {1}','zh-TW':'{0} · 等級 {1}','cs-CZ':'{0} · úroveň {1}','da-DK':'{0} · niveau {1}','nl-NL':'{0} · niveau {1}','fi-FI':'{0} · taso {1}','fr-FR':'{0} · niveau {1}','de-DE':'{0} · Stufe {1}','el-GR':'{0} · επίπεδο {1}','hu-HU':'{0} · {1}. szint','it-IT':'{0} · livello {1}','ja-JP':'{0} · レベル {1}','ko-KR':'{0} · 레벨 {1}','no-NO':'{0} · nivå {1}','pl-PL':'{0} · poziom {1}','pt-PT':'{0} · nível {1}','pt-BR':'{0} · nível {1}','ru-RU':'{0} · уровень {1}','es-ES':'{0} · nivel {1}','es-MX':'{0} · nivel {1}','sv-SE':'{0} · nivå {1}','th-TH':'{0} · ระดับ {1}'},
 'Vendedor de limonada':{'en-US': 'Lemonade Seller', 'zh-CHS': '柠檬水售货员', 'zh-TW': '檸檬水售貨員', 'cs-CZ': 'Prodavač limonády', 'da-DK': 'Limonadesælger', 'nl-NL': 'Limonadeverkoper', 'fi-FI': 'Limonadinmyyjä', 'fr-FR': 'Vendeur de limonade', 'de-DE': 'Limonadenverkäufer', 'el-GR': 'Πωλητής λεμονάδας', 'hu-HU': 'Limonádéárus', 'it-IT': 'Venditore di limonata', 'ja-JP': 'レモネード販売員', 'ko-KR': '레모네이드 판매원', 'no-NO': 'Limonadeselger', 'pl-PL': 'Sprzedawca lemoniady', 'pt-PT': 'Vendedor de limonada', 'pt-BR': 'Vendedor de limonada', 'ru-RU': 'Продавец лимонада', 'es-ES': 'Vendedor de limonada', 'es-MX': 'Vendedor de limonada', 'sv-SE': 'Lemonadförsäljare', 'th-TH': 'พนักงานขายน้ำมะนาว'},
 'Asignar vendedor de limonada':{'en-US': 'Assign Lemonade Seller', 'zh-CHS': '分配柠檬水售货员', 'zh-TW': '分配檸檬水售貨員', 'cs-CZ': 'Přiřadit prodavače limonády', 'da-DK': 'Tildel limonadesælger', 'nl-NL': 'Limonadeverkoper toewijzen', 'fi-FI': 'Määritä limonadinmyyjä', 'fr-FR': 'Désigner un vendeur de limonade', 'de-DE': 'Limonadenverkäufer zuweisen', 'el-GR': 'Ανάθεση πωλητή λεμονάδας', 'hu-HU': 'Limonádéárus kijelölése', 'it-IT': 'Assegna venditore di limonata', 'ja-JP': 'レモネード販売員を割り当てる', 'ko-KR': '레모네이드 판매원 지정', 'no-NO': 'Tildel limonadeselger', 'pl-PL': 'Przydziel sprzedawcę lemoniady', 'pt-PT': 'Atribuir vendedor de limonada', 'pt-BR': 'Atribuir vendedor de limonada', 'ru-RU': 'Назначить продавца лимонада', 'es-ES': 'Asignar vendedor de limonada', 'es-MX': 'Asignar vendedor de limonada', 'sv-SE': 'Tilldela lemonadförsäljare', 'th-TH': 'มอบหมายพนักงานขายน้ำมะนาว'},
 'Fabricante de robots':{'en-US': 'Robot Maker', 'zh-CHS': '机器人制作员', 'zh-TW': '機器人製作員', 'cs-CZ': 'Výrobce robotů', 'da-DK': 'Robotbygger', 'nl-NL': 'Robotbouwer', 'fi-FI': 'Robottien valmistaja', 'fr-FR': 'Fabricant de robots', 'de-DE': 'Roboterbauer', 'el-GR': 'Κατασκευαστής ρομπότ', 'hu-HU': 'Robotkészítő', 'it-IT': 'Costruttore di robot', 'ja-JP': 'ロボット製作者', 'ko-KR': '로봇 제작자', 'no-NO': 'Robotbygger', 'pl-PL': 'Konstruktor robotów', 'pt-PT': 'Fabricante de robôs', 'pt-BR': 'Fabricante de robôs', 'ru-RU': 'Сборщик роботов', 'es-ES': 'Fabricante de robots', 'es-MX': 'Fabricante de robots', 'sv-SE': 'Robotbyggare', 'th-TH': 'ช่างสร้างหุ่นยนต์'},
 'Asignar fabricante de robótica':{'en-US': 'Assign Robotics Maker', 'zh-CHS': '分配机器人技术制作员', 'zh-TW': '分配機器人技術製作員', 'cs-CZ': 'Přiřadit výrobce robotiky', 'da-DK': 'Tildel robotbygger', 'nl-NL': 'Robotbouwer toewijzen', 'fi-FI': 'Määritä robotiikan valmistaja', 'fr-FR': 'Désigner un fabricant en robotique', 'de-DE': 'Robotik-Hersteller zuweisen', 'el-GR': 'Ανάθεση κατασκευαστή ρομποτικής', 'hu-HU': 'Robotikai készítő kijelölése', 'it-IT': 'Assegna costruttore di robotica', 'ja-JP': 'ロボット工学製作者を割り当てる', 'ko-KR': '로봇 공학 제작자 지정', 'no-NO': 'Tildel robotikkbygger', 'pl-PL': 'Przydziel konstruktora robotyki', 'pt-PT': 'Atribuir fabricante de robótica', 'pt-BR': 'Atribuir fabricante de robótica', 'ru-RU': 'Назначить сборщика роботов', 'es-ES': 'Asignar fabricante de robótica', 'es-MX': 'Asignar fabricante de robótica', 'sv-SE': 'Tilldela robotikbyggare', 'th-TH': 'มอบหมายช่างหุ่นยนต์'},
 'Fabricante de juguetes':{'en-US': 'Toy Maker', 'zh-CHS': '玩具制作员', 'zh-TW': '玩具製作員', 'cs-CZ': 'Výrobce hraček', 'da-DK': 'Legetøjsmager', 'nl-NL': 'Speelgoedmaker', 'fi-FI': 'Lelujen valmistaja', 'fr-FR': 'Fabricant de jouets', 'de-DE': 'Spielzeugmacher', 'el-GR': 'Κατασκευαστής παιχνιδιών', 'hu-HU': 'Játékkészítő', 'it-IT': 'Costruttore di giocattoli', 'ja-JP': 'おもちゃ製作者', 'ko-KR': '장난감 제작자', 'no-NO': 'Leketøysmaker', 'pl-PL': 'Wytwórca zabawek', 'pt-PT': 'Fabricante de brinquedos', 'pt-BR': 'Fabricante de brinquedos', 'ru-RU': 'Мастер игрушек', 'es-ES': 'Fabricante de juguetes', 'es-MX': 'Fabricante de juguetes', 'sv-SE': 'Leksaksmakare', 'th-TH': 'ช่างทำของเล่น'},
 'Asignar fabricante de juguetes':{'en-US': 'Assign Toy Maker', 'zh-CHS': '分配玩具制作员', 'zh-TW': '分配玩具製作員', 'cs-CZ': 'Přiřadit výrobce hraček', 'da-DK': 'Tildel legetøjsmager', 'nl-NL': 'Speelgoedmaker toewijzen', 'fi-FI': 'Määritä lelujen valmistaja', 'fr-FR': 'Désigner un fabricant de jouets', 'de-DE': 'Spielzeugmacher zuweisen', 'el-GR': 'Ανάθεση κατασκευαστή παιχνιδιών', 'hu-HU': 'Játékkészítő kijelölése', 'it-IT': 'Assegna costruttore di giocattoli', 'ja-JP': 'おもちゃ製作者を割り当てる', 'ko-KR': '장난감 제작자 지정', 'no-NO': 'Tildel leketøysmaker', 'pl-PL': 'Przydziel wytwórcę zabawek', 'pt-PT': 'Atribuir fabricante de brinquedos', 'pt-BR': 'Atribuir fabricante de brinquedos', 'ru-RU': 'Назначить мастера игрушек', 'es-ES': 'Asignar fabricante de juguetes', 'es-MX': 'Asignar fabricante de juguetes', 'sv-SE': 'Tilldela leksaksmakare', 'th-TH': 'มอบหมายช่างทำของเล่น'},
 'Florista':{'en-US': 'Florist', 'zh-CHS': '花艺师', 'zh-TW': '花藝師', 'cs-CZ': 'Florista', 'da-DK': 'Blomsterbinder', 'nl-NL': 'Bloemist', 'fi-FI': 'Floristi', 'fr-FR': 'Fleuriste', 'de-DE': 'Florist', 'el-GR': 'Ανθοπώλης', 'hu-HU': 'Virágkötő', 'it-IT': 'Fiorista', 'ja-JP': 'フローリスト', 'ko-KR': '플로리스트', 'no-NO': 'Blomsterdekoratør', 'pl-PL': 'Florysta', 'pt-PT': 'Florista', 'pt-BR': 'Florista', 'ru-RU': 'Флорист', 'es-ES': 'Florista', 'es-MX': 'Florista', 'sv-SE': 'Florist', 'th-TH': 'นักจัดดอกไม้'},
 'Asignar florista':{'en-US': 'Assign Florist', 'zh-CHS': '分配花艺师', 'zh-TW': '分配花藝師', 'cs-CZ': 'Přiřadit floristu', 'da-DK': 'Tildel blomsterbinder', 'nl-NL': 'Bloemist toewijzen', 'fi-FI': 'Määritä floristi', 'fr-FR': 'Désigner un fleuriste', 'de-DE': 'Florist zuweisen', 'el-GR': 'Ανάθεση ανθοπώλη', 'hu-HU': 'Virágkötő kijelölése', 'it-IT': 'Assegna fiorista', 'ja-JP': 'フローリストを割り当てる', 'ko-KR': '플로리스트 지정', 'no-NO': 'Tildel blomsterdekoratør', 'pl-PL': 'Przydziel florystę', 'pt-PT': 'Atribuir florista', 'pt-BR': 'Atribuir florista', 'ru-RU': 'Назначить флориста', 'es-ES': 'Asignar florista', 'es-MX': 'Asignar florista', 'sv-SE': 'Tilldela florist', 'th-TH': 'มอบหมายนักจัดดอกไม้'},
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
