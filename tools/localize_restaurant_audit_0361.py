"""Add restaurant audit strings; retain original TS2 translations and provenance."""
from pathlib import Path
import sys,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
from build_localization_stbl_0300 import read_table,write_table
from dbpf import read_index,read_resource
from package_mod import fnv
S=Path('D:/TS3_Modding_Build/OFB/restaurant_audit_0_36_1')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.0/Elanvr_OpenForBusiness_TS3.package')
DESCRIPTION='Este cupón permite comer gratis a tu Sim y a sus acompañantes en un restaurante. Úsalo en el podio o con el recepcionista al pagar la cuenta.'
AUTHORED={
 'en-US':['Order More','Read Coupon'],
 'zh-CHS':['继续点餐','查看优惠券'], 'zh-TW':['繼續點餐','查看優待券'],
 'cs-CZ':['Objednat další jídlo','Přečíst poukázku'], 'da-DK':['Bestil mere','Læs kupon'],
 'nl-NL':['Meer bestellen','Waardebon lezen'], 'fi-FI':['Tilaa lisää','Lue kuponki'],
 'fr-FR':['Commander à nouveau','Lire le bon'], 'de-DE':['Mehr bestellen','Coupon lesen'],
 'el-GR':['Παραγγελία επιπλέον φαγητού','Ανάγνωση κουπονιού'], 'hu-HU':['Rendeljen még','Kupon elolvasása'],
 'it-IT':['Ordina ancora','Leggi il buono'], 'ja-JP':['追加注文する','クーポンを読む'],
 'ko-KR':['추가 주문하기','쿠폰 읽기'], 'no-NO':['Bestill mer','Les bong'],
 'pl-PL':['Zamów więcej','Przeczytaj kupon'], 'pt-PT':['Pedir Mais','Ler Cupão'],
 'pt-BR':['Pedir Mais','Ler Cupom'], 'ru-RU':['Заказать ещё','Прочитать купон'],
 'es-ES':['Pedir más','Consultar cupón'], 'es-MX':['Pedir más','Consultar cupón'],
 'sv-SE':['Beställ mer','Läs kupong'], 'th-TH':['สั่งอาหารเพิ่ม','อ่านคูปอง'],
}
GREEK={
 'Pedir sitio en la barra':'Αίτημα θέσης στον πάγκο', 'Utilizar cupón':'Χρήση κουπονιού',
 'Cambiar pedido para {0}':'Αλλαγή παραγγελίας για {0}',
 'No hay mesas disponibles para este grupo.':'Λυπάμαι, αλλά όλα τα τραπέζια μας είναι γεμάτα ή κρατημένα από άλλη παρέα. Μπορείτε να επιστρέψετε αργότερα.',
 'Cupón de comida gratuita':'Κουπόνι για δωρεάν γεύμα',
 DESCRIPTION:'Αυτό το κουπόνι ισχύει για δωρεάν γεύμα για εσάς και τους καλεσμένους σας σε οποιοδήποτε εστιατόριο. Δεν έχει ημερομηνία λήξης. Ισχύει μέχρι εξαντλήσεως των αποθεμάτων. Δεν εφαρμόζεται σε προηγούμενες αγορές ούτε στο διαδίκτυο. Άκυρο όπου απαγορεύεται. Η χρηματική του αξία είναι το 1/20 ενός σιμολέον.',
}
def read(p):return json.loads(p.read_text(encoding='utf8'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 c=read(B/'resources/localization/catalog.json');original=read(S/'original_labels.json');messages=[]
 specs=[('Pedir sitio en la barra',0x7F1F9E13,6),('Utilizar cupón',0x7F1F9E13,7),('Cambiar pedido para {0}',0x7F01EC29,202),('No hay mesas disponibles para este grupo.',0x7F264EB3,12),('Cupón de comida gratuita',0x7F6D880B,0),(DESCRIPTION,0x7F6D880B,1),('Pedir más',None,0),('Consultar cupón',None,1)]
 for source,group,index in specs:
  row=next((r for r in original if r['tgi'][1]==group and r['index']==index),None)if group else None
  context=dict(feature='restaurant visitor audit 0.36.1',original_tgi=row['tgi']if row else None,original_index=index if row else None,original_sha256=row['sha256']if row else None,translation='Original TS2; Greek authored'if row else 'Authored action label; not attributed to TS2')
  m=find_message(c,source)
  if m is None:m=make_message(source,context);c['messages'].append(m)
  values={}
  for loc in c['locales']:
   if row is None:value=AUTHORED[loc['locale']][index]
   elif loc['ts2_language']is None:value=GREEK[source]
   else:
    value=row['values'][str(loc['ts2_language'])]
    if index==202:value=value.split('/')[0].replace('$NameLocal:8','{0}').replace('...','').replace('…','').strip()
   assert value and signature(value)==signature(source)and '\ufffd'not in value,(loc,value)
   values[loc['locale']]=value
  messages.append(dict(source=source,id=m['id'],key=m['private_stbl_key'],values=values,provenance=context))
 for loc in c['locales']:
  p=B/'resources/localization/locales'/(loc['locale']+'.json');d=read(p)
  for m in messages:d['translations'][m['id']]=m['values'][loc['locale']]
  dump(p,d)
 c['messages'].sort(key=lambda m:m['id']);dump(B/'resources/localization/catalog.json',c)
 runtime=B/'modules/shared/localization/OFBLocalization.cs';prefix=runtime.read_text(encoding='utf8').split('  private static ulong Key(')[0]
 generator=B/'tools/generate_localization_keys_0303.py';code=generator.read_text(encoding='utf8').split('# Record actual successful native experiment')[0];a=code.index("p=B/'src/Bootstrap.cs';");z=code.index("(O/'key_manifest.json')",a);code=code[:a]+code[z:];code=code.replace('D:/TS3_Modding_Build/OFB/localization_load_0_30_3',S.as_posix()).replace("version='0.30.3'","version='0.36.1'")
 exec(compile(code,str(generator),'exec'),{'__name__':'restaurant_audit_keys'});assert prefix==runtime.read_text(encoding='utf8').split('  private static ulong Key(')[0]
 resources=[];bycode={loc['stbl']:loc for loc in c['locales']}
 for e in read_index(BASE):
  if e[0]!=0x220557da or e[2]&0x00FFFFFFFFFFFFFF!=fnv('Elanvr.OpenForBusiness.Localization.Strings')&0x00FFFFFFFFFFFFFF:continue
  before=read_table(read_resource(BASE,e));rows=dict(before);loc=bycode[e[2]>>56]
  for m in messages:rows[int(m['key'],16)]=m['values'][loc['locale']]
  assert all(rows[k]==v for k,v in before.items())and len(rows)==len(before)+len(messages)
  p=S/'strings'/('%02x.stbl'%(e[2]>>56));p.parent.mkdir(exist_ok=True);p.write_bytes(write_table(rows));assert read_table(p.read_bytes())==rows
  resources.append(dict(type=e[0],group=e[1],instance=e[2],file=p.relative_to(S).as_posix(),sha256=sha(p)))
 assert len(resources)==23;dump(S/'localization_manifest.json',dict(resources=resources,messages=messages));print('PASS: 8 messages in 23 locales; previous strings and numeric runtime preserved')
if __name__=='__main__':main()
