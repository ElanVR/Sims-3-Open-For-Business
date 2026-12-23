"""Add the original four-page pet buyer captions to23 native locale tables.

Default is a read-only plan. --apply preserves every pre-existing translation
and generates only the accepted numeric lookup tree, never the runtime prefix.
"""
from pathlib import Path
import argparse,copy,hashlib,json,os,shutil,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import find_message,make_message,signature
from build_localization_stbl_0300 import read_table,write_table
from dbpf import read_index,read_resource
O=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3');VERSION='0.32.3'
ORIGINAL=O.parent/'pet_shops_0_32_0/research/original/pet_original_strings.json'
EXTRA=O/'research/extra_tables.json'
CAP_GREEK={
 5:'Επίλεξε το βασικό χρώμα τριχώματος του κατοικιδίου σου',6:'Επιλογή σχεδίου σημαδιών',9:'Επιλογή ράτσας',11:'Χρώματα και σημάδια τριχώματος',12:'Αλλαγή προσώπου',13:'Αλλαγή φρυδιών / ματιών',14:'Αλλαγή μουσούδας',15:'Αλλαγή σώματος',16:'Αλλαγή αυτιών',17:'Αλλαγή ουράς',19:'Αλλαγή σώματος και προσώπου',21:'Εναλλαγή χρώματος ματιών (και τα δύο / χωριστά)',22:'Επιλογή χρώματος για το αριστερό μάτι',23:'Επιλογή χρώματος για το δεξί μάτι',25:'Προσθήκη νέας στρώσης',26:'Μετακίνηση στρώσης επάνω',27:'Μετακίνηση στρώσης κάτω',28:'Στρώση χρώματος και σημαδιών τριχώματος',29:'Διαγραφή επιλεγμένης στρώσης',30:'Κάνε κλικ για να επιλέξεις και να επεξεργαστείς τη στρώση τριχώματος',31:'Δημιουργία γάτας',32:'Δημιουργία σκύλου',43:'Κάνε κλικ για να επιλέξεις αυτή τη ράτσα',45:'Λείο τρίχωμα',46:'Ανακατεμένο τρίχωμα',47:'Μακρύ τρίχωμα',48:'Πυκνό τρίχωμα',49:'Σγουρό τρίχωμα',51:'Ρύθμιση αδιαφάνειας της τρέχουσας στρώσης:',52:'Ολόκληρο κατοικίδιο',53:'Σώμα',54:'Ολόκληρο πρόσωπο',55:'Φρύδια και μάτια',56:'Μουσούδα και σαγόνι',57:'Αυτιά',58:'Ουρές',59:'Σχήμα τριχώματος',60:'Αξεσουάρ τριχώματος',67:'Για να προσθέσεις σημάδια στο κατοικίδιό σου, πρόσθεσε μια νέα στρώση. Κάνε κλικ στο κουμπί «Προσθήκη στρώσης» και επίλεξε το σημάδι που θέλεις και το χρώμα του. Επανάλαβε τη διαδικασία για να προσθέσεις όσες στρώσεις θέλεις και να δημιουργήσεις το τέλειο κατοικίδιο!',71:'Αλλαγή σχήματος τριχώματος',72:'Προσαρμογή ματιών του κατοικιδίου σου',75:'Βήμα 1: Επιλογή ράτσας',76:'Βήμα 2: Χρώματα και σημάδια τριχώματος',77:'Βήμα 3: Αρχέτυπο και τροποποιήσεις',78:'Βήμα 4: Προσωπικότητα',79:'Επιλογή αξεσουάρ τριχώματος',83:'Επιλογή στρώσης',87:'Χωρίς ρύθμιση',88:'Επιλογή σχήματος τριχώματος',96:'Τροποποίηση σχήματος τριχώματος',97:'Προσθήκη',98:'Αφαίρεση',99:'Αυτή η επιλογή είναι ανενεργή επειδή το κατοικίδιό σου δεν έχει τον κατάλληλο τύπο ουράς.'}
CAP_ALIASES={12:['Cabeza','Cara'],13:['Ojos'],14:['Hocico'],16:['Orejas'],17:['Cola'],25:['Agregar capa','Añadir capa'],26:['Subir capa'],27:['Bajar capa'],29:['Eliminar capa'],51:['Opacidad'],67:['Ayuda de capas del pelaje']}
AXIS_GREEK=['Πανέξυπνο','Χαζούλι','Υπερκινητικό','Τεμπέλικο','Ανεξάρτητο','Στοργικό','Επιθετικό','Δειλό','Βρόμικο','Σχολαστικό']
ZODIAC_GREEK=['Κριός','Ταύρος','Δίδυμοι','Καρκίνος','Λέων','Παρθένος','Ζυγός','Σκορπιός','Τοξότης','Αιγόκερως','Υδροχόος','Ιχθύες']
BASE_COAT={'en-US':'Base Coat','zh-CHS':'底层毛色','zh-TW':'基礎毛色','cs-CZ':'Základní srst','da-DK':'Grundpels','nl-NL':'Basisvacht','fi-FI':'Pohjaturkki','fr-FR':'Pelage de base','de-DE':'Grundfell','el-GR':'Βασικό τρίχωμα','hu-HU':'Alapszőrzet','it-IT':'Mantello di base','ja-JP':'基本の毛色','ko-KR':'기본 털','no-NO':'Grunnpels','pl-PL':'Podstawowa sierść','pt-PT':'Pelagem base','pt-BR':'Pelagem básica','ru-RU':'Основная шерсть','es-ES':'Pelaje base','es-MX':'Pelaje base','sv-SE':'Grundpäls','th-TH':'สีขนพื้นฐาน'}
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def dump(p,d):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(d,ensure_ascii=False,indent=2),encoding='utf8')
def plan():
 original=load(ORIGINAL);extra=load(EXTRA);before=load(B/'resources/localization/catalog.json');catalog=copy.deepcopy(before)
 before_locales={loc['locale']:load(B/'resources/localization/locales'/(loc['locale']+'.json'))for loc in catalog['locales']};locales=copy.deepcopy(before_locales)
 records={};added=[]
 def register(source,values,context,aliases=()):
  m=find_message(catalog,source);new=m is None
  if new:m=make_message(source,context);catalog['messages'].append(m);added.append(m)
  for alias in aliases:
   owner=find_message(catalog,alias)
   if alias!=m['source']and owner is None:m['aliases'].append(alias)
   elif owner is not None:assert owner['id']==m['id'],('Conflicting alias',alias)
  for code,value in values.items():
   assert value.strip(),(source,code,'Empty original cell needs explicit fallback')
   assert signature(value)==m['format_signature'],(source,code)
   if new:locales[code]['translations'][m['id']]=value
  records[source]=dict(id=m['id'],private_stbl_key=m['private_stbl_key'],new=new,aliases=m['aliases'],provenance=context,values={code:locales[code]['translations'][m['id']]for code in values})
 def exact(table,index,greek,aliases=()):
  source=table['strings']['6'][index]
  context=dict(boundary='original-ts2-pet-buy-ui',tgi=table['tgi'],index=index,resource_sha256=table['resource_sha256'],package=table['package'])
  values={loc['locale']:greek if loc['ts2_language']is None else table['strings'][str(loc['ts2_language'])][index]for loc in catalog['locales']}
  register(source,values,context,aliases)
 for index,greek in CAP_GREEK.items():exact(original['cap_breed'],index,greek,CAP_ALIASES.get(index,()))
 for index,greek in enumerate(AXIS_GREEK):exact(extra['CAS_0x9a'],index,greek)
 for index,greek in enumerate(ZODIAC_GREEK):exact(extra['CAS_0x8a'],index,greek)
 exact(extra['Live_0x83'],0,'Προσωπικότητα')
 register('Pelaje base',BASE_COAT,dict(boundary='pet-buy-ui-ts3-adaptation',reason='Standalone label for native TS3 base-coat layer; no standalone original TS2 string identified.'))
 catalog['messages'].sort(key=lambda m:m['id'])
 for code,old in before_locales.items():assert all(locales[code]['translations'][k]==v for k,v in old['translations'].items())
 old_by_id={m['id']:m for m in before['messages']};new_by_id={m['id']:m for m in catalog['messages']}
 for key,old in old_by_id.items():
  now=new_by_id[key];assert {k:v for k,v in old.items()if k!='aliases'}=={k:v for k,v in now.items()if k!='aliases'} and set(old.get('aliases',[]))<=set(now.get('aliases',[]))
 additions={loc['stbl']:{int(m['private_stbl_key'],16):locales[loc['locale']]['translations'][m['id']]for m in added}for loc in catalog['locales']}
 base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';resources=[];blobs={}
 for entry in read_index(base):
  if entry[0]!=0x220557da:continue
  old=read_table(read_resource(base,entry));new=additions[entry[2]>>56];assert not set(old)&set(new)
  rows=dict(old);rows.update(new);data=write_table(rows);assert read_table(data)==rows
  name='strings/%02x.stbl'%(entry[2]>>56);blobs[name]=data
  resources.append(dict(type=entry[0],group=entry[1],instance=entry[2],file=name,sha256=hashlib.sha256(data).hexdigest(),size=len(data),preserved=len(old),added=len(new)))
 assert len(resources)==23
 report=dict(version=VERSION,status='PASS',messages=records,new_messages=len(added),original_languages=22,authored_greek=True,authored_base_coat=BASE_COAT,source_resources={str(p):sha(p)for p in [ORIGINAL,EXTRA]},resources=resources,previous_messages_preserved=len(before['messages']),native_game_tested=False)
 return catalog,locales,blobs,report
def regenerate():
 p=B/'tools/generate_localization_keys_0303.py';code=p.read_text(encoding='utf8');code=code[:code.index('# Record actual successful native experiment')]
 a=code.index("p=B/'src/Bootstrap.cs';");z=code.index("(O/'key_manifest.json')",a);code=code[:a]+code[z:]
 code=code.replace('D:/TS3_Modding_Build/OFB/localization_load_0_30_3',O.as_posix()).replace("version='0.30.3'","version='0.32.3'")
 target=B/'modules/shared/localization/OFBLocalization.cs';before=target.read_text(encoding='utf8');prefix=before.split('  private static ulong Key(')[0];cwd=Path.cwd()
 try:os.chdir(B);exec(compile(code,str(p),'exec'),{'__name__':'pet_buy_numeric_generator'})
 finally:os.chdir(cwd)
 after=target.read_text(encoding='utf8');assert after.split('  private static ulong Key(')[0]==prefix
 return dict(algorithm='0.30.3 numeric ordinal tree',helper_prefix_sha256=hashlib.sha256(prefix.encode('utf8')).hexdigest(),before_sha256=hashlib.sha256(before.encode('utf8')).hexdigest(),after_sha256=hashlib.sha256(after.encode('utf8')).hexdigest())
def main():
 parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--apply',action='store_true');args=parser.parse_args();catalog,locales,blobs,report=plan();dump(O/'localization_plan.json',report)
 if not args.apply:print('PlanPASS:',report['new_messages'],'newmessages;23additiveSTBL;original22languages plus authoredGreek/basecoat.');return
 assert not(O/'localization_manifest.json').exists(),'Retain already applied localization stage'
 backup=O/'baseline/localization';backup.mkdir(parents=True,exist_ok=True)
 for path in[B/'resources/localization/catalog.json',B/'modules/shared/localization/OFBLocalization.cs',*list((B/'resources/localization/locales').glob('*.json'))]:
  dest=backup/('locales/'+path.name if path.parent.name=='locales'else path.name);dest.parent.mkdir(exist_ok=True);assert not dest.exists();shutil.copyfile(path,dest)
 dump(B/'resources/localization/catalog.json',catalog)
 for code,data in locales.items():dump(B/'resources/localization/locales'/(code+'.json'),data)
 report['numeric_key_generation']=regenerate()
 for name,data in blobs.items():p=O/name;p.parent.mkdir(exist_ok=True);p.write_bytes(data)
 dump(O/'localization_manifest.json',report);dump(B/'resources/localization/extensions/pet_buy_ui_0_32_3.json',report)
 dump(B/'resources/localization/authored/pet_buy_ui_0_32_3.json',dict(version=VERSION,reason='Greek not shipped in TS2; base-coat standalone caption adapts TS3.',greek_cap=CAP_GREEK,greek_axes=AXIS_GREEK,greek_zodiac=ZODIAC_GREEK,greek_personality='Προσωπικότητα',base_coat=BASE_COAT))
 print('Applied:',report['new_messages'],'newmessages,23additiveSTBL;existingtranslations andprovenruntimeprefixpreserved.')
if __name__=='__main__':main()
