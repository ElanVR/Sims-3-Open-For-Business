from pathlib import Path
import sys,json,hashlib,re,string
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import fnv
from dbpf import read_index,read_resource
from build_localization_stbl_0300 import read_table,write_table
O=Path('D:/TS3_Modding_Build/OFB/service_staff_0_31_0')
SOURCES=["Abrir Negocio en solar comunitario propio","¿Seguro que quieres abrir un negocio en {0}?","Tu unidad doméstica no tiene solares comunitarios disponibles para abrir un negocio.","¿Quieres poner en marcha un negocio en casa que sea propiedad de {0}? Para abrir un negocio en un solar comunitario de tu propiedad, usa Bienes Inmuebles en una computadora."]
# Home confirmation questions come from EP9 STR#7FB06133:12D index0.
# Instructions are adapted to the requested owned-property computer flow.
T={
'en-US':["Start a Business on an Owned Community Lot","Are you sure you want to start a business at {0}?","Your household has no community lots available to start a business.",'To start a business on a community lot you own, choose "Real Estate" on a computer.'],
'zh-CHS':["在自有社区用地开办商业","确定要在{0}开办商业吗？","你的家庭没有可开办商业的社区用地。","要在自有社区用地开办商业，请使用计算机上的“房地产”选项。"],
'zh-TW':["在自有社區用地開辦事業","確定要在{0}開辦事業嗎？","你的家庭沒有可開辦事業的社區用地。","要在自有社區用地開辦事業，請使用電腦上的「房地產」選項。"],
'cs-CZ':["Zahájit podnikání na vlastním obecním pozemku","Opravdu chcete zahájit podnikání na pozemku {0}?","Vaše domácnost nemá žádné obecní pozemky dostupné pro podnikání.","Chcete-li podnikat na vlastním obecním pozemku, vyberte na počítači nabídku Reality."],
'da-DK':["Start forretning på egen offentlig grund","Er du sikker på, at du vil starte en forretning på {0}?","Din husholdning har ingen offentlige grunde til rådighed til en forretning.","Vil du starte en forretning på en offentlig grund, du ejer, skal du vælge Ejendom på en computer."],
'nl-NL':["Bedrijf beginnen op eigen openbare kavel","Weet je zeker dat je een bedrijf wilt beginnen op {0}?","Je huishouden heeft geen openbare kavels beschikbaar om een bedrijf te beginnen.","Kies Onroerend goed op een computer om een bedrijf te beginnen op een openbare kavel die je bezit."],
'fi-FI':["Perusta yritys omalle yhteisötontille","Haluatko varmasti perustaa yrityksen tontille {0}?","Taloudellasi ei ole yrityksen perustamiseen sopivia yhteisötontteja.","Jos haluat perustaa yrityksen omistamallesi yhteisötontille, valitse tietokoneelta kiinteistöt."],
'fr-FR':["Ouvrir un commerce sur un terrain communautaire possédé","Voulez-vous vraiment ouvrir un commerce sur le terrain {0} ?","Votre foyer ne possède aucun terrain communautaire disponible pour ouvrir un commerce.","Pour ouvrir un commerce sur un terrain communautaire que vous possédez, choisissez Immobilier sur un ordinateur."],
'de-DE':["Geschäft auf eigenem Gemeinschaftsgrundstück eröffnen","Möchtest du wirklich ein Geschäft auf {0} eröffnen?","Dein Haushalt besitzt keine Gemeinschaftsgrundstücke, auf denen ein Geschäft eröffnet werden kann.","Um ein Geschäft auf einem eigenen Gemeinschaftsgrundstück zu eröffnen, wähle am Computer Immobilien."],
'el-GR':["Άνοιγμα επιχείρησης σε ιδιόκτητο κοινοτικό οικόπεδο","Σίγουρα θέλεις να ανοίξεις επιχείρηση στο οικόπεδο {0};","Το νοικοκυριό σου δεν έχει διαθέσιμα κοινοτικά οικόπεδα για άνοιγμα επιχείρησης.","Για να ανοίξεις επιχείρηση σε κοινοτικό οικόπεδο που σου ανήκει, επίλεξε Ακίνητα σε έναν υπολογιστή."],
'hu-HU':["Üzlet nyitása saját közösségi telken","Biztosan üzletet szeretnél nyitni itt: {0}?","A háztartásodnak nincs üzletnyitásra alkalmas közösségi telke.","Ha saját közösségi telken szeretnél üzletet nyitni, válaszd a számítógépen az Ingatlan menüt."],
'it-IT':["Apri un'attività in un lotto comunitario di proprietà","Vuoi davvero aprire un'attività in {0}?","La tua unità familiare non ha lotti comunitari disponibili per aprire un'attività.","Per aprire un'attività in un lotto comunitario di tua proprietà, seleziona Immobili su un computer."],
'ja-JP':["所有する公共区画でビジネスを始める","{0}でビジネスを始めますか？","この世帯にはビジネスを始められる公共区画がありません。","所有する公共区画でビジネスを始めるには、コンピュータで「不動産」を選んでください。"],
'ko-KR':["소유한 공동 부지에서 사업 시작하기","{0}에서 사업을 시작하시겠습니까?","현재 가족은 사업을 시작할 수 있는 공동 부지를 소유하고 있지 않습니다.","소유한 공동 부지에서 사업을 시작하려면 컴퓨터에서 부동산을 선택하세요."],
'no-NO':["Start forretning på egen fellestomt","Er du sikker på at du vil starte en forretning på {0}?","Husstanden din har ingen fellestomter tilgjengelig for å starte en forretning.","For å starte en forretning på en fellestomt du eier, velger du Eiendom på en datamaskin."],
'pl-PL':["Otwórz firmę na własnej parceli publicznej","Czy na pewno chcesz otworzyć firmę na parceli {0}?","Twoja rodzina nie posiada parcel publicznych, na których można otworzyć firmę.","Aby otworzyć firmę na własnej parceli publicznej, wybierz Nieruchomości na komputerze."],
'pt-PT':["Abrir Negócio num Lote Comunitário Próprio","Tens a certeza de que queres abrir um negócio em {0}?","O teu agregado familiar não tem lotes comunitários disponíveis para abrir um negócio.","Para abrir um negócio num lote comunitário que te pertença, escolhe Imobiliária num computador."],
'pt-BR':["Abrir Negócio em Lote Comunitário Próprio","Tem certeza de que deseja abrir um negócio em {0}?","Sua família não tem lotes comunitários disponíveis para abrir um negócio.","Para abrir um negócio em um lote comunitário de sua propriedade, escolha Imobiliária em um computador."],
'ru-RU':["Открыть бизнес на собственном общественном участке","Вы уверены, что хотите открыть бизнес на участке {0}?","У вашей семьи нет общественных участков, на которых можно открыть бизнес.","Чтобы открыть бизнес на принадлежащем семье общественном участке, выберите «Недвижимость» на компьютере."],
'es-ES':[SOURCES[0],SOURCES[1],SOURCES[2],"Para abrir un negocio en un solar comunitario de tu propiedad, usa Bienes Inmuebles en un ordenador."],
'es-MX':[SOURCES[0],SOURCES[1],SOURCES[2],"Para abrir un negocio en un solar comunitario de tu propiedad, usa Bienes Inmuebles en una computadora."],
'sv-SE':["Starta företag på egen allmän tomt","Vill du verkligen starta ett företag på {0}?","Ditt hushåll har inga allmänna tomter tillgängliga för att starta ett företag.","För att starta ett företag på en allmän tomt som du äger väljer du Fastighet på en dator."],
'th-TH':["เริ่มธุรกิจบนพื้นที่ส่วนกลางที่เป็นเจ้าของ","คุณแน่ใจหรือไม่ว่าต้องการเริ่มธุรกิจที่ {0}?","ครอบครัวของคุณไม่มีพื้นที่ส่วนกลางที่พร้อมสำหรับเริ่มธุรกิจ","หากต้องการเริ่มธุรกิจบนพื้นที่ส่วนกลางที่คุณเป็นเจ้าของ ให้เลือกอสังหาริมทรัพย์บนคอมพิวเตอร์"]}
def main():
 catalogpath=B/'resources/localization/catalog.json';catalog=json.loads(catalogpath.read_text(encoding='utf8'));original=json.loads((O/'research/home_confirmation_original.json').read_text(encoding='utf8'));new=[]
 for source in SOURCES:
  existing=next((m for m in catalog['messages']if m['source']==source),None);id='%016X'%fnv(source);private='Elanvr/OpenForBusiness/Localization:'+id
  m=dict(id=id,source=source,aliases=[],context=[dict(boundary='service-staff-owned-community-0.31.0',home_reference='EP9 STR# 7FB06133:12D index0; original question, adapted computer instruction')],private_key=private,private_stbl_key='%016X'%fnv(private),stbl_keys=[],format_signature=[[f,s,v]for _,f,s,v in string.Formatter().parse(source)if f is not None]);
  if existing is None:catalog['messages'].append(m)
  else:assert existing['private_stbl_key']==m['private_stbl_key']and existing['context']==m['context']
  new.append(m)
 catalog['messages'].sort(key=lambda m:m['id']);catalogpath.write_text(json.dumps(catalog,ensure_ascii=False,indent=2),encoding='utf8');translations={};provenance={}
 for locale in catalog['locales']:
  code=locale['locale'];values=T[code];lang=locale['ts2_language'];question=original[str(lang)][0]if lang is not None else 'Θέλεις να ανοίξεις μια οικιακή επιχείρηση με ιδιοκτήτη τον/την {0};'
  matches=list(re.finditer(r'[?？]',question));assert matches or lang is None,(code,question)
  if matches:question=question[:matches[0].end()]
  question=question.replace('$Me','{0}');values=values[:3]+[question+' '+values[3]]
  p=B/'resources/localization/locales'/(code+'.json');d=json.loads(p.read_text(encoding='utf8'));added={}
  for m,value in zip(new,values):assert value.strip()and set(re.findall(r'\{\d+\}',value))=={'{'+f[0]+'}'for f in m['format_signature']};d['translations'][m['id']]=value;added[int(m['private_stbl_key'],16)]=value
  p.write_text(json.dumps(d,ensure_ascii=False,indent=2),encoding='utf8');translations[locale['stbl']]=added;provenance[code]=dict(original_question_language=lang,adapted_instruction=True)
 code=(B/'tools/generate_localization_keys_0303.py').read_text(encoding='utf8');code=code[:code.index('# Record actual successful native experiment')];a=code.index("p=B/'src/Bootstrap.cs';");z=code.index("(O/'key_manifest.json')",a);code=code[:a]+code[z:];code=code.replace('D:/TS3_Modding_Build/OFB/localization_load_0_30_3',O.as_posix()).replace("version='0.30.3'","version='0.31.0'")
 exec(compile(code,'numeric_keys_0310','exec'),{'__name__':'service_staff_numeric_generator'})
 base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';resources=[]
 for e in read_index(base):
  if e[0]!=0x220557da:continue
  old=read_table(read_resource(base,e));added=translations[e[2]>>56];assert not set(old)&set(added);rows=dict(old);rows.update(added);p=O/'strings'/('%02x.stbl'%(e[2]>>56));p.write_bytes(write_table(rows));assert read_table(p.read_bytes())==rows
  resources.append(dict(type=e[0],group=e[1],instance=e[2],file=p.relative_to(O).as_posix(),sha256=hashlib.sha256(p.read_bytes()).hexdigest(),added=len(added),preserved=len(old)))
 assert len(resources)==23;(O/'localization_manifest.json').write_text(json.dumps(dict(version='0.31.0',resources=resources,messages=new,provenance=provenance),ensure_ascii=False,indent=2),encoding='utf8');print('4 new phrases in all 23 languages; original TS2 home question in 22 languages')
if __name__=='__main__':main()
