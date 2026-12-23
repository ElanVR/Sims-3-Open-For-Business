"""Original hire dialogue/caption in22 languages plus Greek; additive23STBL."""
from pathlib import Path
import json,sys,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
from build_localization_stbl_0300 import read_table,write_table
from dbpf import read_index,read_resource
O=Path('D:/TS3_Modding_Build/OFB/direct_business_0_33_7')
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def dump(p,v):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(v,ensure_ascii=False,indent=2),encoding='utf8')
def main():
 c=load(B/'resources/localization/catalog.json');tables=load(O/'research/texts.json');messages=[]
 hire=next(t for t in tables if t['group']==0x7f710547 and t['instance']==0x12d);actions=next(t for t in tables if t['type']==0x54544173 and t['group']==0x7f01ec29 and t['instance']==0x81)
 spec=[(actions,392,'Πρόσληψη'),(hire,2,'Συγχαρητήρια! Ο/Η {0} θα ξεκινήσει να εργάζεται αμέσως! Μην ξεχάσεις να αναθέσεις μια εργασία στον νέο υπάλληλο.'),(hire,3,'Ο/Η {0} έχει ήδη δουλειά. Αν προσλάβεις Sims που εργάζονται, θα χάσουν τη δουλειά τους. Θέλεις να συνεχίσεις;'),(hire,4,'Έχεις ήδη προσλάβει τον μέγιστο αριθμό υπαλλήλων για το κατάστημά σου. Για να προσλάβεις αυτόν τον Sim, πρέπει πρώτα να απολύσεις κάποιον άλλον.')]
 convert=lambda s:s.replace('$Me','{0}').replace('$Object','{0}')
 for table,index,greek in spec:
  assert not table['table']['decode_errors'];values={loc['locale']:greek if loc['ts2_language']is None else convert(table['table']['strings'][str(loc['ts2_language'])][index])for loc in c['locales']};source=convert(table['table']['strings']['6'][index]);m=find_message(c,source)
  if m is None:m=make_message(source,dict(original_tgi=f'{table["type"]:08X}:{table["group"]:08X}:{table["instance"]:016X}',index=index,sha256=table['sha256'],greek='authored'));c['messages'].append(m)
  for code,value in values.items():assert value.strip()and '\ufffd'not in value and signature(value)==signature(source)and '$'not in value,(source,code,value)
  messages.append(dict(source=source,id=m['id'],key=m['private_stbl_key'],values=values,original_group=table['group'],original_instance=table['instance'],index=index,sha256=table['sha256']))
 table=next(t for t in tables if t['type']==0x54544173 and t['group']==0x7fe10572 and t['instance']==1);assert not table['table']['decode_errors'];source='Cambiar precio';m=find_message(c,source);assert m is not None
 values={loc['locale']:source if loc['locale'].startswith('es')else 'Ορισμός τιμής'if loc['ts2_language']is None else table['table']['strings'][str(loc['ts2_language'])][3]for loc in c['locales']};messages.append(dict(source=source,id=m['id'],key=m['private_stbl_key'],values=values,original_group=table['group'],original_instance=table['instance'],index=3,spanish='user_requested_caption',sha256=table['sha256']))
 source='Retirar de la venta';prior=find_message(c,'Quitar de la venta');assert prior is not None;m=find_message(c,source)
 if m is None:m=make_message(source,dict(alias_of=prior['id'],spanish='user_requested_caption'));c['messages'].append(m)
 values={loc['locale']:source if loc['locale'].startswith('es')else load(B/'resources/localization/locales'/(loc['locale']+'.json'))['translations'][prior['id']]for loc in c['locales']};messages.append(dict(source=source,id=m['id'],key=m['private_stbl_key'],values=values,alias_of=prior['id']))
 for loc in c['locales']:
  p=B/'resources/localization/locales'/(loc['locale']+'.json');data=load(p)
  for m in messages:data['translations'][m['id']]=m['values'][loc['locale']]
  dump(p,data)
 c['messages'].sort(key=lambda m:m['id']);dump(B/'resources/localization/catalog.json',c)
 generator=B/'tools/generate_localization_keys_0303.py';code=generator.read_text(encoding='utf8');code=code[:code.index('# Record actual successful native experiment')];a=code.index("p=B/'src/Bootstrap.cs';");z=code.index("(O/'key_manifest.json')",a);code=code[:a]+code[z:];code=code.replace('D:/TS3_Modding_Build/OFB/localization_load_0_30_3',O.as_posix()).replace("version='0.30.3'","version='0.33.7'")
 target=B/'src/OFBLocalization.cs';prefix=target.read_text(encoding='utf8').split('  private static ulong Key(')[0];exec(compile(code,str(generator),'exec'),{'__name__':'direct_hire_numeric_generator'});assert target.read_text(encoding='utf8').split('  private static ulong Key(')[0]==prefix
 bycode={loc['stbl']:loc for loc in c['locales']};resources=[]
 for e in read_index(O/'baseline/Elanvr_OpenForBusiness_TS3.package'):
  if e[0]!=0x220557da:continue
  before=read_table(read_resource(O/'baseline/Elanvr_OpenForBusiness_TS3.package',e));rows=dict(before);loc=bycode[e[2]>>56]
  for m in messages:rows[int(m['key'],16)]=m['values'][loc['locale']]
  allowed={int(m['key'],16)for m in messages};assert all(rows[k]==v for k,v in before.items()if k not in allowed);p=O/'strings'/('%02x.stbl'%(e[2]>>56));p.write_bytes(write_table(rows));assert read_table(p.read_bytes())==rows;resources.append(dict(type=e[0],group=e[1],instance=e[2],file=p.relative_to(O).as_posix(),sha256=sha(p)))
 dump(O/'localization_manifest.json',dict(version='0.33.7',messages=messages,resources=resources,original_languages=22,greek='authored'));print('PASS:6 localized captions/dialogues,23 locales, numeric runtime preserved.')
if __name__=='__main__':main()
