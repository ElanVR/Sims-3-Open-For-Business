"""Original TS2 perk and influence captions; explicit TS3 adaptation strings."""
from pathlib import Path
import sys,json,copy,re,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
from build_localization_stbl_0300 import read_table,write_table
from package_mod import fnv
from dbpf import read_index,read_resource
O=Path('D:/TS3_Modding_Build/OFB/perks_0_33_0')
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,ensure_ascii=False,indent=2),encoding='utf8')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
GREEK_NAMES=['Αξιόλογη φήμη','Εξαιρετική φήμη','Κοινωνικό δίκτυο','Μνήμη αριθμών','Ισχυρό κοινωνικό δίκτυο','Βραβείο LeTourneau','Επιστροφή σε εκλεκτό πελάτη','Βραβείο Εμπορικού Επιμελητηρίου','Βραβείο Ένωσης Ιδιοκτητών','Χορηγία Will Wright','Απλά επιδραστικός','Εμψύχωση','Εμψυχωτικός λόγος','Απεριόριστη επιρροή','Εμπρός, ομάδα!','Αξιολόγηση διάθεσης','Αξιολόγηση επιθυμίας','Αναζήτηση αγοραστή','Πειστική προσωπικότητα','Χειραγώγηση','Έκπτωση χονδρικής','Συνεργασία προμηθευτών','Κυνηγός ευκαιριών','Σκληρός διαπραγματευτής','Καρχαρίας των καρχαριών']
GREEK_DESC=['Οι νέες γνωριμίες σου ξεκινούν με καλύτερη σχέση.','Η εξαιρετική σου φήμη βελτιώνει ακόμα περισσότερο τις νέες σχέσεις.','Γνώρισε τις γνωριμίες ενός άλλου Sim και κέρδισε αρχικό μπόνους σχέσης.','Μπορείς να τηλεφωνήσεις σε κατοίκους που δεν έχεις γνωρίσει ακόμα.','Γνώρισε τις γνωριμίες ενός άλλου Sim με ισχυρότερο αρχικό μπόνους.','Η οικογένειά σου κερδίζει εφάπαξ 1.000 §.','Η οικογένειά σου κερδίζει εφάπαξ 2.500 §.','Η οικογένειά σου κερδίζει εφάπαξ 10.000 §.','Η οικογένειά σου κερδίζει εφάπαξ 20.000 §.','Η οικογένειά σου κερδίζει εφάπαξ 50.000 §.','Η χωρητικότητα επιρροής υπολογίζεται σαν να είχες τρεις επιπλέον φίλους.','Βελτίωσε προσωρινά τη διάθεση ενός άλλου Sim, ξοδεύοντας τις δικές σου ανάγκες.','Βελτίωσε προσωρινά τα σήματα ταλέντου ενός άλλου Sim για τρεις ώρες.','Κέρδισε διπλάσιους πόντους επιρροής όταν εκπληρώνεις μια επιθυμία.','Εμψύχωσε τους παρευρισκόμενους, θυσιάζοντας τις δικές σου ανάγκες. Πρόσεχε την εξάντληση!','Αξιολόγησε τη διάθεση ενός άλλου Sim.','Ανακάλυψε τι επιθυμεί να αγοράσει ένας πελάτης.','Εντόπισε έναν πιθανό αγοραστή ανάμεσα στους παρευρισκόμενους.','Οι κοινωνικές σου αλληλεπιδράσεις πώλησης γίνονται αποτελεσματικότερες.','Χρησιμοποίησε ισχυρή πειθώ για να ενθαρρύνεις μια αγορά.','Αγόραζε εμπόρευμα με έκπτωση 12%.','Αγόραζε εμπόρευμα με έκπτωση 15%.','Αγόραζε εμπόρευμα με έκπτωση 19%.','Αγόραζε εμπόρευμα με έκπτωση 24%.','Αγόραζε εμπόρευμα με έκπτωση 30%.']
GREEK_ORDERS=['Καθάρισμα','Επισκευή','Κηπουρική','Σερβίρισμα γεύματος','Κάνε την εργασία μου','Συζήτηση','Εκτίμηση','Διασκέδαση','Φάρσα','Φλερτ','Αγκαλιά','Φιλί','Καβγάς','Παιχνίδι']
# Each row: insufficient influence; no eligible task; mood label; desired product;
# very bad, bad, good, very good. Numeric templates have identical placeholders.
EXTRA={
'en-US':['Not enough influence points.','There is no eligible task for this order.','Mood: {0}','\nDesired product: {0}','Very bad','Bad','Good','Very good'],
'es-ES':['Puntos de influencia insuficientes.','No hay una tarea disponible para esta orden.','Estado de ánimo: {0}','\nProducto deseado: {0}','Muy mal','Mal','Bien','Muy bien'],
'fr-FR':["Points d’influence insuffisants.","Aucune tâche ne convient à cet ordre.",'Humeur : {0}','\nProduit désiré : {0}','Très mauvaise','Mauvaise','Bonne','Très bonne'],
'pt-PT':['Pontos de influência insuficientes.','Não há tarefas disponíveis para esta ordem.','Disposição: {0}','\nProduto desejado: {0}','Muito má','Má','Boa','Muito boa'],
'pt-BR':['Pontos de influência insuficientes.','Não há tarefas disponíveis para esta ordem.','Humor: {0}','\nProduto desejado: {0}','Muito ruim','Ruim','Bom','Muito bom'],
'de-DE':['Nicht genügend Einflusspunkte.','Für diesen Auftrag ist keine passende Aufgabe verfügbar.','Stimmung: {0}','\nGewünschtes Produkt: {0}','Sehr schlecht','Schlecht','Gut','Sehr gut'],
'it-IT':['Punti influenza insufficienti.','Non ci sono attività disponibili per questo ordine.','Umore: {0}','\nProdotto desiderato: {0}','Pessimo','Cattivo','Buono','Ottimo'],
'nl-NL':['Niet genoeg invloedspunten.','Er is geen geschikte taak voor deze opdracht.','Humeur: {0}','\nGewenst product: {0}','Erg slecht','Slecht','Goed','Erg goed'],
'da-DK':['Ikke nok indflydelsespoint.','Der er ingen passende opgave til denne ordre.','Humør: {0}','\nØnsket vare: {0}','Meget dårligt','Dårligt','Godt','Meget godt'],
'fi-FI':['Vaikutusvaltapisteitä ei ole tarpeeksi.','Tälle käskylle ei ole sopivaa tehtävää.','Mieliala: {0}','\nToivottu tuote: {0}','Erittäin huono','Huono','Hyvä','Erittäin hyvä'],
'no-NO':['Ikke nok innflytelsespoeng.','Ingen passende oppgave er tilgjengelig for denne ordren.','Humør: {0}','\nØnsket vare: {0}','Svært dårlig','Dårlig','Bra','Svært bra'],
'sv-SE':['Inte tillräckligt med inflytandepoäng.','Det finns ingen lämplig uppgift för denna order.','Humör: {0}','\nÖnskad produkt: {0}','Mycket dåligt','Dåligt','Bra','Mycket bra'],
'pl-PL':['Za mało punktów wpływu.','Nie ma dostępnego zadania dla tego polecenia.','Nastrój: {0}','\nPożądany produkt: {0}','Bardzo zły','Zły','Dobry','Bardzo dobry'],
'cs-CZ':['Nedostatek bodů vlivu.','Pro tento příkaz není dostupný vhodný úkol.','Nálada: {0}','\nPožadovaný výrobek: {0}','Velmi špatná','Špatná','Dobrá','Velmi dobrá'],
'hu-HU':['Nincs elég befolyáspont.','Ehhez az utasításhoz nincs megfelelő feladat.','Hangulat: {0}','\nKívánt termék: {0}','Nagyon rossz','Rossz','Jó','Nagyon jó'],
'el-GR':['Δεν υπάρχουν αρκετοί πόντοι επιρροής.','Δεν υπάρχει κατάλληλη εργασία για αυτή την εντολή.','Διάθεση: {0}','\nΕπιθυμητό προϊόν: {0}','Πολύ κακή','Κακή','Καλή','Πολύ καλή'],
'ru-RU':['Недостаточно очков влияния.','Для этого поручения нет подходящей задачи.','Настроение: {0}','\nЖелаемый товар: {0}','Очень плохое','Плохое','Хорошее','Очень хорошее'],
'ja-JP':['影響力ポイントが足りません。','この指示に適した作業がありません。','気分：{0}','\n欲しい商品：{0}','とても悪い','悪い','良い','とても良い'],
'ko-KR':['영향력 포인트가 부족합니다.','이 지시에 적합한 작업이 없습니다.','기분: {0}','\n원하는 상품: {0}','매우 나쁨','나쁨','좋음','매우 좋음'],
'zh-CHS':['影响力点数不足。','没有适合此命令的任务。','心情：{0}','\n想要的商品：{0}','很差','差','好','很好'],
'zh-TW':['影響力點數不足。','沒有適合此命令的工作。','心情：{0}','\n想要的商品：{0}','很差','差','好','很好'],
'th-TH':['คะแนนอิทธิพลไม่เพียงพอ','ไม่มีงานที่เหมาะสมกับคำสั่งนี้','อารมณ์: {0}','\nสินค้าที่ต้องการ: {0}','แย่มาก','แย่','ดี','ดีมาก']}
EXTRA['es-MX']=EXTRA['es-ES']
def main():
 catalog=load(B/'resources/localization/catalog.json');locales={loc['locale']:load(B/'resources/localization/locales'/(loc['locale']+'.json'))for loc in catalog['locales']};before=copy.deepcopy(locales);records=[]
 tables=load(O/'original_text_tables.json');get=lambda key:next(t for t in tables if t['tgi']==key and 'EP3'in t['package_info']['path'])
 table=get('53545223:7FFD6D58:0000000000000093');actions=get('53545223:7F01EC29:000000000000012E');meter=get('53545223:FFFFFFFF:000000000000009F')
 def register(source,values,context):
  m=find_message(catalog,source)
  if m is None:m=make_message(source,context);catalog['messages'].append(m)
  for loc in catalog['locales']:
   code=loc['locale'];value=values[code];assert value.strip() and signature(value)==m['format_signature'],(source,code,value)
   locales[code]['translations'][m['id']]=value
  records.append(dict(source=source,id=m['id'],key=m['private_stbl_key'],values=values,context=context));return source
 def original(t,index,transform,greek):
  source=transform(t['strings']['6'][index]);values={loc['locale']:greek if loc['ts2_language']is None else transform(t['strings'][str(loc['ts2_language'])][index])for loc in catalog['locales']}
  # Four descriptions were shipped blank in the original Traditional Chinese
  # table. Translate these explicitly rather than inheriting an empty tooltip.
  if t is table and not values['zh-TW'].strip():
   values['zh-TW']={6:'恭喜！在顧客的推薦下，你獲得了頒給新進企業家的 LeTourneau 獎，以及 1,000 模擬幣獎金。',8:'恭喜！商會肯定你的經營成果，頒給你的家庭 10,000 模擬幣獎金。',9:'業主協會肯定你的經營成就，頒給你的家庭 20,000 模擬幣獎金。',21:'你已學會批發採購的訣竅。現在購買商品可享有 12% 折扣。'}[index]
  return register(source,values,dict(original_tgi=t['tgi'],index=index,package=t['package_info']['path'],original_sha256=t.get('sha256'),greek='authored'))
 names=[];descs=[]
 for n in range(1,26):
  names.append(original(table,n,lambda s:s.split('|')[0],GREEK_NAMES[n-1]));descs.append(original(table,n,lambda s:s.split('|')[1],GREEK_DESC[n-1]))
 ranges=[[5,6,7,8,9],[0,1,2,3,4],[15,16,17,18,19],[10,11,12,13,14],[20,21,22,23,24]]
 q=lambda s:json.dumps(s,ensure_ascii=True)
 p=B/'modules/core/business/BusinessModel.cs';s=p.read_text(encoding='utf8');a=s.index('        public static string[][] PerkNames');z=s.index('        public static bool TeachBadge',a)
 blocks=[]
 for label,values in [('PerkNames',names),('PerkDescriptions',descs)]:blocks.append('        public static string[][] '+label+' {get{return new string[][]{'+','.join('new string[]{'+','.join('OFBLocalization.Text('+q(values[n])+')'for n in r)+'}'for r in ranges)+'};}}\n')
 p.write_text(s[:a]+''.join(blocks)+s[z:],encoding='utf8')
 root=original(actions,107,lambda s:s.split('/')[0],'Επιρροή...');influence=original(meter,12,lambda s:s,'Επιρροή')
 indices=[107,108,109,118,131,120,124,121,127,119,122,123,125,126];labels=[]
 for n,index in enumerate(indices):labels.append(original(actions,index,lambda s:re.sub(r'\s*\(\$[Ll]ocal:\d+\)','',s.split('/')[1]).strip(),GREEK_ORDERS[n]))
 p=B/'modules/shared/perks/BusinessInfluence.cs';s=p.read_text(encoding='utf8');a=s.index('private static readonly string[] Labels=');z=s.index(';',a);s=s[:a]+'private static readonly string[] Labels={'+','.join(map(q,labels))+'}'+s[z:];s=s.replace('OFBLocalization.Text("Influir para...")','OFBLocalization.Text('+q(root)+')');p.write_text(s,encoding='utf8')
 # The same original strings label their actual actions and phone entry.
 replacements={'Cabeza para los números':names[3],'Buscar marca':names[17],'Humor':names[15],'Deseo':names[16],'Red':names[2]}
 for filename in ['modules/shared/socials/BusinessSocial.cs','modules/shared/perks/BusinessPerkInteractions.cs']:
  p=B/filename;s=p.read_text(encoding='utf8')
  for old,new in replacements.items():s=s.replace('OFBLocalization.Text('+q(old)+')','OFBLocalization.Text('+q(new)+')').replace('OFBLocalization.Text("'+old+'")','OFBLocalization.Text('+q(new)+')')
  s=s.replace('ActionKind.Prospect?"Buscar marca"','ActionKind.Prospect?'+q(names[17]));p.write_text(s,encoding='utf8')
 for i,source in enumerate(EXTRA['es-ES']):register(source,{loc['locale']:EXTRA[loc['locale']][i]for loc in catalog['locales']},dict(adaptation='TS3-specific UI label, not attributed to original TS2'))
 register('{0} / {1}',{loc['locale']:'{0} / {1}'for loc in catalog['locales']},dict(adaptation='numeric influence meter'))
 catalog['messages'].sort(key=lambda m:m['id']);dump(B/'resources/localization/catalog.json',catalog)
 for code,data in locales.items():dump(B/'resources/localization/locales'/(code+'.json'),data)
 # Regenerate ONLY the safe numeric lookup tree, preserving its proven runtime.
 p=B/'tools/generate_localization_keys_0303.py';code=p.read_text(encoding='utf8');code=code[:code.index('# Record actual successful native experiment')];a=code.index("p=B/'src/Bootstrap.cs';");z=code.index("(O/'key_manifest.json')",a);code=code[:a]+code[z:];code=code.replace('D:/TS3_Modding_Build/OFB/localization_load_0_30_3',O.as_posix()).replace("version='0.30.3'","version='0.33.0'")
 target=B/'modules/shared/localization/OFBLocalization.cs';prefix=target.read_text(encoding='utf8').split('  private static ulong Key(')[0];exec(compile(code,str(p),'exec'),{'__name__':'perk_numeric_generator'});assert target.read_text(encoding='utf8').split('  private static ulong Key(')[0]==prefix
 resources=[];bycode={loc['stbl']:loc for loc in catalog['locales']}
 for e in read_index(O/'baseline/Elanvr_OpenForBusiness_TS3.package'):
  if e[0]!=0x220557da:continue
  loc=bycode[e[2]>>56];rows=read_table(read_resource(O/'baseline/Elanvr_OpenForBusiness_TS3.package',e));originals=dict(rows)
  for r in records:rows[int(r['key'],16)]=r['values'][loc['locale']]
  # Native BuffManager resolves these engine-defined names itself.
  rows[fnv('Gameplay/Excel/buffs/BuffList:ElanvrOFBPerkUp')]=next(r for r in records if r['source']==names[11])['values'][loc['locale']]
  rows[fnv('Gameplay/Excel/buffs/BuffList:ElanvrOFBPerkUpDescription')]=next(r for r in records if r['source']==descs[11])['values'][loc['locale']]
  blob=write_table(rows);assert read_table(blob)==rows;out=O/'strings'/('%02x.stbl'%(e[2]>>56));out.parent.mkdir(exist_ok=True);out.write_bytes(blob)
  resources.append(dict(type=e[0],group=e[1],instance=e[2],file=out.relative_to(O).as_posix(),sha256=sha(out),changed_existing=sum(rows[k]!=v for k,v in originals.items()),added=len(rows)-len(originals)))
 dump(O/'localization_manifest.json',dict(version='0.33.0',resources=resources,messages=records,original_languages=22,greek='authored',native_buff_keys=True))
 print('Localized',len(records),'captions/descriptions in23languages; original TS2 names and descriptions; numeric runtime unchanged.')
if __name__=='__main__':main()
