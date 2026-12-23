"""Four debug-only messages, translated in every supported locale."""
from pathlib import Path
import sys,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
from build_localization_stbl_0300 import read_table,write_table
from dbpf import read_index,read_resource
O=Path('D:/TS3_Modding_Build/OFB/debug_mailbox_0_33_1')
TEXT={
'en-US':['Add Business Perk Points','How many Business Perk points would you like to add to “{0}”?','Enter a positive whole number no greater than {0}.','Added {0} Business Perk points to “{1}”. Total available: {2}.'],
'es-ES':['Añadir puntos de extras de negocio','¿Cuántos puntos de extras de negocio quieres añadir a «{0}»?','Introduce un número entero positivo que no supere {0}.','Se han añadido {0} puntos de extras de negocio a «{1}». Total disponible: {2}.'],
'fr-FR':['Ajouter des points de bonus commerciaux','Combien de points de bonus commerciaux voulez-vous ajouter à « {0} » ?','Saisissez un entier positif ne dépassant pas {0}.','{0} points de bonus commerciaux ont été ajoutés à « {1} ». Total disponible : {2}.'],
'pt-BR':['Adicionar pontos de vantagens comerciais','Quantos pontos de vantagens comerciais você quer adicionar a “{0}”?','Digite um número inteiro positivo de até {0}.','Foram adicionados {0} pontos de vantagens comerciais a “{1}”. Total disponível: {2}.'],
'pt-PT':['Adicionar pontos de privilégios','Quantos pontos de privilégios queres adicionar a «{0}»?','Introduz um número inteiro positivo que não exceda {0}.','Foram adicionados {0} pontos de privilégios a «{1}». Total disponível: {2}.'],
'de-DE':['Geschäftsvorteilspunkte hinzufügen','Wie viele Geschäftsvorteilspunkte möchtest du „{0}“ hinzufügen?','Gib eine positive ganze Zahl bis höchstens {0} ein.','{0} Geschäftsvorteilspunkte für „{1}“ hinzugefügt. Insgesamt verfügbar: {2}.'],
'it-IT':["Aggiungi punti per i poteri dell'attività","Quanti punti per i poteri dell'attività vuoi aggiungere a «{0}»?",'Inserisci un numero intero positivo non superiore a {0}.',"Aggiunti {0} punti per i poteri dell'attività a «{1}». Totale disponibile: {2}."],
'nl-NL':['Extraatjespunten toevoegen','Hoeveel extraatjespunten wil je toevoegen aan ‘{0}’?','Voer een positief geheel getal van maximaal {0} in.','{0} extraatjespunten toegevoegd aan ‘{1}’. Totaal beschikbaar: {2}.'],
'da-DK':['Tilføj forretningsfordelspoint','Hvor mange forretningsfordelspoint vil du tilføje til »{0}«?','Indtast et positivt heltal på højst {0}.','Der er føjet {0} forretningsfordelspoint til »{1}«. Til rådighed i alt: {2}.'],
'fi-FI':['Lisää yrityspalkintopisteitä','Kuinka monta yrityspalkintopistettä haluat lisätä yritykselle ”{0}”?','Anna positiivinen kokonaisluku, joka on enintään {0}.','Lisätty {0} yrityspalkintopistettä yritykselle ”{1}”. Käytettävissä yhteensä: {2}.'],
'no-NO':['Legg til ekstrafordelspoeng','Hvor mange ekstrafordelspoeng vil du legge til «{0}»?','Skriv inn et positivt heltall som ikke overstiger {0}.','{0} ekstrafordelspoeng er lagt til «{1}». Totalt tilgjengelig: {2}.'],
'sv-SE':['Lägg till företagsfördelspoäng','Hur många företagsfördelspoäng vill du lägga till för ”{0}”?','Ange ett positivt heltal som inte överstiger {0}.','{0} företagsfördelspoäng har lagts till för ”{1}”. Totalt tillgängligt: {2}.'],
'cs-CZ':['Přidat body obchodních výhod','Kolik bodů obchodních výhod chceš přidat podniku „{0}“?','Zadej kladné celé číslo, které nepřesahuje {0}.','Přidáno {0} bodů obchodních výhod podniku „{1}“. Celkem k dispozici: {2}.'],
'pl-PL':['Dodaj punkty premii','Ile punktów premii chcesz dodać do firmy „{0}”?','Wpisz dodatnią liczbę całkowitą nie większą niż {0}.','Dodano {0} punktów premii do firmy „{1}”. Łącznie dostępnych: {2}.'],
'hu-HU':['Üzleti fogáspontok hozzáadása','Hány üzleti fogáspontot szeretnél hozzáadni ehhez: „{0}”?','Adj meg egy pozitív egész számot, amely legfeljebb {0}.','{0} üzleti fogáspont hozzáadva ehhez: „{1}”. Összesen elérhető: {2}.'],
'el-GR':['Προσθήκη πόντων επιχειρηματικών προνομίων','Πόσους πόντους επιχειρηματικών προνομίων θέλεις να προσθέσεις στην επιχείρηση «{0}»;','Πληκτρολόγησε έναν θετικό ακέραιο αριθμό έως {0}.','Προστέθηκαν {0} πόντοι επιχειρηματικών προνομίων στην επιχείρηση «{1}». Σύνολο διαθέσιμων πόντων: {2}.'],
'ru-RU':['Добавить очки деловых навыков','Сколько очков деловых навыков вы хотите добавить предприятию «{0}»?','Введите положительное целое число не больше {0}.','Добавлено {0} очков деловых навыков предприятию «{1}». Всего доступно: {2}.'],
'ja-JP':['商売の特典ポイントを追加','「{0}」に商売の特典ポイントをいくつ追加しますか？','{0}以下の正の整数を入力してください。','商売の特典ポイントを{0}、「{1}」に追加しました。利用可能な合計：{2}。'],
'ko-KR':['사업 특전 포인트 추가','“{0}”에 사업 특전 포인트를 얼마나 추가할까요?','{0} 이하의 양의 정수를 입력하세요.','사업 특전 포인트 {0}점을 “{1}”에 추가했습니다. 사용 가능한 총 포인트: {2}.'],
'zh-CHS':['增加商业额外津贴点数','要为“{0}”增加多少商业额外津贴点数？','请输入不超过{0}的正整数。','已增加{0}点商业额外津贴点数至“{1}”。可用点数总计：{2}。'],
'zh-TW':['增加事業紅利點數','要為「{0}」增加多少事業紅利點數？','請輸入不超過{0}的正整數。','已增加{0}點事業紅利點數至「{1}」。可用點數總計：{2}。'],
'th-TH':['เพิ่มคะแนนการยกระดับธุรกิจ','ต้องการเพิ่มคะแนนการยกระดับธุรกิจให้กับ “{0}” เท่าไร?','กรอกจำนวนเต็มบวกที่ไม่เกิน {0}','เพิ่มคะแนนการยกระดับธุรกิจ {0} คะแนนให้กับ “{1}” แล้ว คะแนนที่ใช้ได้ทั้งหมด: {2}']}
TEXT['es-MX']=TEXT['es-ES']
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2,ensure_ascii=False),encoding='utf8')
def main():
 c=load(B/'resources/localization/catalog.json');messages=[]
 for n,source in enumerate(TEXT['es-ES']):
  m=find_message(c,source)
  if m is None:m=make_message(source,dict(feature='OFBDEBUG mailbox',authored=True,terms='existing localized TS2 Business Perks names'));c['messages'].append(m)
  messages.append(dict(source=source,id=m['id'],key=m['private_stbl_key'],values={loc['locale']:TEXT[loc['locale']][n]for loc in c['locales']}))
 for loc in c['locales']:
  path=B/'resources/localization/locales'/(loc['locale']+'.json');data=load(path)
  for m in messages:
   value=m['values'][loc['locale']];assert value.strip()and '\ufffd'not in value and signature(value)==signature(m['source']);data['translations'][m['id']]=value
  dump(path,data)
 c['messages'].sort(key=lambda m:m['id']);dump(B/'resources/localization/catalog.json',c)
 p=B/'tools/generate_localization_keys_0303.py';code=p.read_text(encoding='utf8');code=code[:code.index('# Record actual successful native experiment')];a=code.index("p=B/'src/Bootstrap.cs';");z=code.index("(O/'key_manifest.json')",a);code=code[:a]+code[z:];code=code.replace('D:/TS3_Modding_Build/OFB/localization_load_0_30_3',O.as_posix()).replace("version='0.30.3'","version='0.33.1'")
 target=B/'src/OFBLocalization.cs';prefix=target.read_text(encoding='utf8').split('  private static ulong Key(')[0];exec(compile(code,str(p),'exec'),{'__name__':'mailbox_numeric_generator'});assert target.read_text(encoding='utf8').split('  private static ulong Key(')[0]==prefix
 bycode={loc['stbl']:loc for loc in c['locales']};resources=[]
 for e in read_index(O/'baseline/Elanvr_OpenForBusiness_TS3.package'):
  if e[0]!=0x220557da:continue
  rows=read_table(read_resource(O/'baseline/Elanvr_OpenForBusiness_TS3.package',e));before=dict(rows);loc=bycode[e[2]>>56]
  for m in messages:rows[int(m['key'],16)]=m['values'][loc['locale']]
  assert all(rows[k]==v for k,v in before.items())and len(rows)==len(before)+4
  p=O/'strings'/('%02x.stbl'%(e[2]>>56));p.parent.mkdir(exist_ok=True);p.write_bytes(write_table(rows));assert read_table(p.read_bytes())==rows
  resources.append(dict(type=e[0],group=e[1],instance=e[2],file=p.relative_to(O).as_posix(),sha256=sha(p),added=4))
 assert len(resources)==23;dump(O/'localization_manifest.json',dict(version='0.33.1',resources=resources,messages=messages));print('PASS:4new messages in23languages, all previous translations preserved.')
if __name__=='__main__':main()
