"""Pet-shop strings: original TS2 text where available, explicit TS3 adaptations.

Default/--plan performs a read-only plan against production localization files.
--apply adds that plan, generates only the proven numeric key tree, and writes
23 additive STBL resources to this version's isolated staging directory.
"""
from pathlib import Path
import argparse,copy,hashlib,json,os,re,string,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import fnv
from dbpf import read_index,read_resource
from build_localization_stbl_0300 import read_table,write_table
O=Path('D:/TS3_Modding_Build/OFB/pet_shops_0_32_0')
VERSION='0.32.0'

# These messages describe TS3-specific expansion, deferred ownership and refunds.
# They have no equivalent original pet-display string, and are not attributed to
# TS2. Common menu/species/gender/name text below comes from the original tables.
EXTRA=[
 'Necesitas Los Sims 3 ¡Vaya fauna! para usar este objeto.',
 'Compra de mascota','Reponer mascotas','Vitrina vacía',
 '¿Quieres incorporar esta mascota a tu unidad doméstica?',
 'Se devolverá el importe de la compra.','Raza',
]
AUTHORED={
 'en-US':['You need The Sims 3 Pets to use this object.','Pet Purchase','Restock Pets','Empty Display','Would you like to add this pet to your household?','The purchase price will be refunded.','Breed'],
 'zh-CHS':['你需要安装《The Sims 3 Pets》才能使用此物品。','购买宠物','补充宠物','空展示柜','要将这只宠物加入你的家庭吗？','购买费用将予以退还。','品种'],
 'zh-TW':['你需要安裝《The Sims 3 Pets》才能使用此物品。','購買寵物','補充寵物','空展示櫃','要將這隻寵物加入你的家庭嗎？','購買費用將予以退還。','品種'],
 'cs-CZ':['K použití tohoto předmětu potřebujete The Sims 3 Domácí mazlíčci.','Nákup mazlíčka','Doplnit mazlíčky','Prázdná vitrína','Chcete tohoto mazlíčka přidat do své domácnosti?','Kupní cena vám bude vrácena.','Plemeno'],
 'da-DK':['Du skal have The Sims 3 Pets for at bruge denne genstand.','Køb af kæledyr','Genopfyld kæledyr','Tom udstilling','Vil du føje dette kæledyr til din husholdning?','Købsprisen bliver refunderet.','Race'],
 'nl-NL':['Je hebt De Sims 3 Beestenbende nodig om dit voorwerp te gebruiken.','Aankoop van huisdier','Huisdieren aanvullen','Lege vitrine','Wil je dit huisdier aan je huishouden toevoegen?','Het aankoopbedrag wordt terugbetaald.','Ras'],
 'fi-FI':['Tarvitset The Sims 3 Lemmikit -lisäosan tämän esineen käyttämiseen.','Lemmikin osto','Täydennä lemmikit','Tyhjä vitriini','Haluatko lisätä tämän lemmikin talouteesi?','Ostohinta palautetaan.','Rotu'],
 'fr-FR':['Vous devez posséder Les Sims 3 Animaux & Cie pour utiliser cet objet.','Achat d’un animal','Réapprovisionner les animaux','Vitrine vide','Voulez-vous ajouter cet animal à votre foyer ?','Le prix d’achat sera remboursé.','Race'],
 'de-DE':['Du benötigst Die Sims 3 Einfach tierisch, um dieses Objekt zu verwenden.','Haustierkauf','Haustiere auffüllen','Leere Auslage','Möchtest du dieses Haustier zu deinem Haushalt hinzufügen?','Der Kaufpreis wird erstattet.','Rasse'],
 'el-GR':['Χρειάζεσαι το The Sims 3 Pets για να χρησιμοποιήσεις αυτό το αντικείμενο.','Αγορά κατοικιδίου','Ανανέωση αποθέματος κατοικιδίων','Άδεια προθήκη','Θέλεις να προσθέσεις αυτό το κατοικίδιο στο νοικοκυριό σου;','Το ποσό της αγοράς θα επιστραφεί.','Ράτσα'],
 'hu-HU':['A tárgy használatához szükséged van a The Sims 3 Házi kedvenc kiegészítőre.','Kisállat vásárlása','Kisállatok újratöltése','Üres vitrin','Szeretnéd ezt a kisállatot a háztartásodhoz adni?','A vételárat visszatérítjük.','Fajta'],
 'it-IT':['Per usare questo oggetto è necessario The Sims 3 Animali & Co.','Acquisto di un animale','Rifornisci animali','Espositore vuoto','Vuoi aggiungere questo animale alla tua unità familiare?','Il prezzo di acquisto verrà rimborsato.','Razza'],
 'ja-JP':['このオブジェクトを使用するには「The Sims 3 ペット」が必要です。','ペットの購入','ペットを補充する','空の展示ケース','このペットを世帯に加えますか？','購入代金は返金されます。','品種'],
 'ko-KR':['이 물건을 사용하려면 심즈 3 나는 심 너는 펫이 필요합니다.','반려동물 구입','반려동물 재입고','빈 진열장','이 반려동물을 가족에 추가하시겠습니까?','구입 금액이 환불됩니다.','품종'],
 'no-NO':['Du trenger The Sims 3 Pets for å bruke denne gjenstanden.','Kjøp av kjæledyr','Fyll på kjæledyr','Tom utstilling','Vil du legge dette kjæledyret til husstanden din?','Kjøpesummen blir refundert.','Rase'],
 'pl-PL':['Aby korzystać z tego obiektu, potrzebujesz dodatku The Sims 3 Zwierzaki.','Zakup zwierzaka','Uzupełnij zwierzaki','Pusta witryna','Czy chcesz dodać tego zwierzaka do swojej rodziny?','Cena zakupu zostanie zwrócona.','Rasa'],
 'pt-PT':['Precisas de Os Sims 3 Mascotes para usar este objeto.','Compra de Mascote','Repor Mascotes','Expositor Vazio','Queres adicionar esta mascote ao teu agregado familiar?','O valor da compra será reembolsado.','Raça'],
 'pt-BR':['Você precisa de The Sims 3 Pets para usar este objeto.','Compra de Animal de Estimação','Repor Animais de Estimação','Expositor Vazio','Deseja adicionar este animal à sua família?','O valor da compra será reembolsado.','Raça'],
 'ru-RU':['Для использования этого объекта требуется The Sims 3 Питомцы.','Покупка питомца','Пополнить запас питомцев','Пустая витрина','Хотите добавить этого питомца в свою семью?','Стоимость покупки будет возвращена.','Порода'],
 'es-ES':EXTRA[:],
 'es-MX':EXTRA[:],
 'sv-SE':['Du behöver The Sims 3 Husdjur för att använda detta föremål.','Köp av husdjur','Fyll på husdjur','Tom monter','Vill du lägga till det här husdjuret i ditt hushåll?','Köpesumman återbetalas.','Ras'],
 'th-TH':['คุณต้องมี The Sims 3 Pets เพื่อใช้วัตถุนี้','การซื้อสัตว์เลี้ยง','เติมสต็อกสัตว์เลี้ยง','ตู้แสดงว่างเปล่า','คุณต้องการเพิ่มสัตว์เลี้ยงตัวนี้เข้าครอบครัวหรือไม่?','จะคืนเงินค่าซื้อให้','สายพันธุ์'],
}
GREEK={
 'Comprar':'Αγορά','Examinar':'Περιήγηση','Ajustar precio':'Ορισμός τιμής',
 'Reponer':'Ανανέωση αποθέματος','Cambiar raza para vender':'Αλλαγή ράτσας προς πώληση',
 'Comprar una mascota':'Αγορά κατοικιδίου',
 'Elige tu mascota y ponle un nombre':'Επίλεξε και ονόμασε το κατοικίδιό σου',
 'Elegir una raza':'Επιλογή ράτσας','Macho':'Αρσενικό','Hembra':'Θηλυκό',
 'Perro grande':'Μεγάλος σκύλος','Perro pequeño':'Μικρός σκύλος','Gato':'Γάτα',
 'Perro':'Σκύλος','Cachorro':'Κουτάβι','Anciano':'Ηλικιωμένο','Adulto':'Ενήλικο',
 'Gatito':'Γατάκι','Introducir nombre':'Εισαγωγή ονόματος',
 'Lo siento, pero en casa no nos queda sitio para otra mascota.':'Λυπάμαι, αλλά δεν υπάρχει χώρος στο σπίτι για άλλο κατοικίδιο.',
 'Lástima, no tienes suficiente dinero para comprar esta mascota.':'Δυστυχώς, δεν έχεις αρκετά χρήματα για να αγοράσεις αυτό το κατοικίδιο.',
}
GREEK_CATALOG={
 'catalog_cat':['Προθήκη κατοικιδίων «Γατομανία»',
  'Η επίσκεψη στο κατάστημα κατοικιδίων για να διαλέξετε ένα νέο ζωάκι είναι υπέροχη εμπειρία! Ο ενθουσιασμός του ζώου και η έκφραση του νέου ιδιοκτήτη του είναι δύο από τις μεγαλύτερες χαρές της ζωής. Αν το ζωάκι μπορούσε να φωνάξει «ελευθερία», σίγουρα θα το έκανε. Αντί γι’ αυτό, θα χοροπηδήσει μπροστά σας ή θα γρατσουνίσει με αγάπη την καινούργια σας πολυθρόνα. Μοιράστε αυτή τη χαρά με τις προθήκες Γατομανία, τις καλύτερες προθήκες κατοικιδίων!'],
 'catalog_dog':['Προθήκη κατοικιδίων «Σκυλοχαρά»',
  'Η επίσκεψη στο κατάστημα κατοικιδίων για να διαλέξετε ένα νέο ζωάκι είναι υπέροχη εμπειρία! Ο ενθουσιασμός του ζώου και η έκφραση του νέου ιδιοκτήτη του είναι δύο από τις μεγαλύτερες χαρές της ζωής. Αν το ζωάκι μπορούσε να φωνάξει «ελευθερία», σίγουρα θα το έκανε. Αντί γι’ αυτό, θα χοροπηδήσει μπροστά σας ή θα γρατσουνίσει με αγάπη την καινούργια σας πολυθρόνα. Μοιράστε αυτή τη χαρά με τις προθήκες Σκυλοχαρά, τις καλύτερες προθήκες κατοικιδίων!'],
}
# These two Dutch cells are empty in the installed original CAP table.
# Supply Dutch text rather than silently substituting English or an empty label.
ORIGINAL_EMPTY_FALLBACK={('Cachorro','nl-NL'):'Puppy',('Gatito','nl-NL'):'Kitten'}

def sha(data):return hashlib.sha256(data).hexdigest()
def signature(text):return [[field,spec,conv]for _,field,spec,conv in string.Formatter().parse(text)if field is not None]
def find_message(catalog,source):
 return next((m for m in catalog['messages']if m['source']==source or source in m.get('aliases',[])),None)
def make_message(source,context):
 identifier='%016X'%fnv(source);private='Elanvr/OpenForBusiness/Localization:'+identifier
 return dict(id=identifier,source=source,aliases=[],context=[context],private_key=private,private_stbl_key='%016X'%fnv(private),stbl_keys=[],format_signature=signature(source))

def make_plan():
 cpath=B/'resources/localization/catalog.json';catalog=json.loads(cpath.read_text(encoding='utf8'))
 candidates=json.loads((O/'research/original/phrase_candidates.json').read_text(encoding='utf8'))
 original=json.loads((O/'research/original/pet_original_strings.json').read_text(encoding='utf8'))
 assets=json.loads((O/'assets/manifest.json').read_text(encoding='utf8'))['objects']
 sources={};reused=[];added=[];catalog_keys={};provenance={};locale_data={}
 def register(source,context,values,aliases=()):
  m=find_message(catalog,source)
  if m is None:
   m=make_message(source,context);catalog['messages'].append(m);added.append(m)
  elif m['id']not in reused:reused.append(m['id'])
  # Preserve existing canonical IDs/translations. Aliases resolve only if they
  # are not already owned by an existing catalog entry.
  for alias in aliases:
   if alias!=m['source']and find_message(catalog,alias)is None:m['aliases'].append(alias)
  sources[source]=m;provenance[source]=context
  for loc,value in values.items():
   assert value.strip(),(source,loc)
   assert signature(value)==m['format_signature'],(source,loc,signature(value),m['format_signature'])
  return m
 for loc in catalog['locales']:
  path=B/'resources/localization/locales'/(loc['locale']+'.json');locale_data[loc['locale']]=json.loads(path.read_text(encoding='utf8'))
 for p in candidates:
  source=p['spanish'];values={loc['locale']:(GREEK[source]if loc['ts2_language']is None else p['translations'][str(loc['ts2_language'])]or ORIGINAL_EMPTY_FALLBACK[source,loc['locale']])for loc in catalog['locales']}
  register(source,dict(boundary='original-ts2-pet-display',tgi=p['tgi'],index=p['index'],resource_sha256=p['resource_sha256']),values,[p['source_key']])
  for loc,value in values.items():
   m=sources[source]
   if m in added:locale_data[loc]['translations'][m['id']]=value
 for index,source in enumerate(EXTRA):
  values={loc['locale']:AUTHORED[loc['locale']][index]for loc in catalog['locales']}
  m=register(source,dict(boundary='pet-display-ts3-adaptation',version=VERSION),values)
  for loc,value in values.items():
   if m in added:locale_data[loc]['translations'][m['id']]=value
 # Reuse the existing localized short Price label, preserving the native § and
 # numeric placeholder. There is no runtime textual lookup/hash introduced.
 price=find_message(catalog,'Precio');assert price is not None
 source='Precio: §{0}';values={loc:locale_data[loc]['translations'][price['id']]+': §{0}'for loc in locale_data}
 m=register(source,dict(boundary='pet-display-ts3-adaptation',derived_from_existing=price['id'],version=VERSION),values)
 for loc,value in values.items():
  if m in added:locale_data[loc]['translations'][m['id']]=value
 for asset in assets:
  if asset['label']=='PetSaleToken':
   for field in ['Name','Description']:
    source='Compra de mascota';m=sources[source];key=asset['keys'][field];assert key not in catalog_keys
    values={code:data['translations'][m['id']]for code,data in locale_data.items()}
    catalog_keys[key]=dict(source=source,values=values,asset=asset['label'],field=field,adapted=True)
   continue
  tablekey='catalog_cat'if asset['species']=='Cat'else'catalog_dog';table=original[tablekey]
  for index,field in enumerate(['Name','Description']):
   source=table['strings']['6'][index]
   values={loc['locale']:(GREEK_CATALOG[tablekey][index]if loc['ts2_language']is None else table['strings'][str(loc['ts2_language'])][index])for loc in catalog['locales']}
   m=register(source,dict(boundary='original-ts2-pet-display-catalog',tgi=table['tgi'],index=index,resource_sha256=table['resource_sha256']),values)
   key=asset['keys'][field];assert key not in catalog_keys
   catalog_keys[key]=dict(source=source,values=values,asset=asset['label'],field=field,tgi=table['tgi'],index=index)
   for loc,value in values.items():
    if m in added and m['id']not in locale_data[loc]['translations']:locale_data[loc]['translations'][m['id']]=value
 # The original Spanish dog/cat descriptions are identical. Registering that
 # source twice must not erase the first message's per-locale original text;
 # direct catalog STBL keys remain distinct and preserve each original CTSS.
 catalog['messages'].sort(key=lambda m:m['id'])
 mapping={};translations={};summaries=[]
 for loc in catalog['locales']:
  code=loc['locale'];rows={}
  for m in added:rows[int(m['private_stbl_key'],16)]=locale_data[code]['translations'][m['id']]
  for key,entry in catalog_keys.items():
   assert key not in rows;rows[key]=entry['values'][code]
  translations[loc['stbl']]=rows
  for source,m in sources.items():
   mapping[source]=dict(id=m['id'],private_stbl_key=m['private_stbl_key'],aliases=m['aliases'],new=m in added)
  summaries.append(dict(locale=code,original_ts2_language=loc['ts2_language'],added_keys=len(rows),new_messages=len(added)))
 assert len(translations)==23 and len(catalog_keys)==6
 return catalog,locale_data,translations,added,dict(version=VERSION,messages=mapping,locales=summaries,catalog_keys={str(k):{a:b for a,b in v.items()if a!='values'}for k,v in catalog_keys.items()},provenance=provenance,reused_message_ids=reused,authored_sources=EXTRA+['Precio: §{0}'],original_languages=22,authored_languages=['el-GR'],empty_original_cells=[dict(source=source,locale=loc,authored_translation=value)for(source,loc),value in ORIGINAL_EMPTY_FALLBACK.items()])

def regenerate_numeric_tree():
 path=B/'tools/generate_localization_keys_0303.py';code=path.read_text(encoding='utf8')
 code=code[:code.index('# Record actual successful native experiment')]
 start=code.index("p=B/'src/Bootstrap.cs';");end=code.index("(O/'key_manifest.json')",start);code=code[:start]+code[end:]
 code=code.replace('D:/TS3_Modding_Build/OFB/localization_load_0_30_3',O.as_posix()).replace("version='0.30.3'","version='0.32.0'")
 target=B/'modules/shared/localization/OFBLocalization.cs';before=target.read_text(encoding='utf8');prefix=before[:before.index('  private static ulong Key(string source)')]
 previous=Path.cwd()
 try:
  os.chdir(B);exec(compile(code,str(path),'exec'),{'__name__':'pet_display_numeric_generator'})
 finally:os.chdir(previous)
 after=target.read_text(encoding='utf8');assert after[:after.index('  private static ulong Key(string source)')]==prefix,'Proven localization methods changed'
 return dict(algorithm='0.30.3 numeric ordinal key tree',helper_prefix_sha256=sha(prefix.encode('utf8')),before_sha256=sha(before.encode('utf8')),after_sha256=sha(after.encode('utf8')))

def main():
 parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--apply',action='store_true');parser.add_argument('--plan',action='store_true');args=parser.parse_args()
 catalog,locale_data,translations,messages,report=make_plan()
 # Validate all additive resources before mutating shared localization sources.
 base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';tables=[]
 for entry in read_index(base):
  if entry[0]!=0x220557DA:continue
  old=read_table(read_resource(base,entry));new=translations[entry[2]>>56]
  assert not set(old)&set(new),(entry[2],set(old)&set(new))
  rows=dict(old);rows.update(new);data=write_table(rows);decoded=read_table(data);assert decoded==rows
  assert all(decoded[k]==v for k,v in old.items())
  tables.append((entry,data,len(old),len(new)))
 assert len(tables)==23
 plan=O/'localization_plan.json';plan.write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
 if not args.apply:
  print('Plan only:',len(messages),'new messages, 6 catalog keys in 23 languages; production files untouched.');return
 manifest=O/'localization_manifest.json';assert not manifest.exists(),'This localization stage was already applied'
 backup=O/'baseline/localization';backup.mkdir(parents=True,exist_ok=True)
 cpath=B/'resources/localization/catalog.json'
 if not (backup/'catalog.json').exists():(backup/'catalog.json').write_bytes(cpath.read_bytes())
 for code,data in locale_data.items():
  path=B/'resources/localization/locales'/(code+'.json')
  if not (backup/path.name).exists():(backup/path.name).write_bytes(path.read_bytes())
 cpath.write_text(json.dumps(catalog,ensure_ascii=False,indent=2),encoding='utf8')
 for code,data in locale_data.items():(B/'resources/localization/locales'/(code+'.json')).write_text(json.dumps(data,ensure_ascii=False,indent=2),encoding='utf8')
 report['numeric_key_generation']=regenerate_numeric_tree();resources=[];out=O/'strings';out.mkdir(exist_ok=True)
 for entry,data,preserved,added in tables:
  path=out/('%02x.stbl'%(entry[2]>>56));path.write_bytes(data)
  resources.append(dict(type=entry[0],group=entry[1],instance=entry[2],file=path.relative_to(O).as_posix(),sha256=sha(data),added=added,preserved=preserved))
 report['resources']=resources;manifest.write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
 extension=B/'resources/localization/extensions/pet_shops_0_32_0.json';extension.parent.mkdir(exist_ok=True);extension.write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
 print('Applied:',len(messages),'new messages, 4 original display + 2 adapted token catalog keys, 23 additive STBL resources; old entries and proven methods preserved.')
if __name__=='__main__':main()
