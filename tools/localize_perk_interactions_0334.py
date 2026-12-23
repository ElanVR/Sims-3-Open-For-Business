"""Add original EP3 interaction captions to all 23 locales; numeric lookup unchanged."""
from pathlib import Path
import json,sys,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import make_message,find_message,signature
from build_localization_stbl_0300 import read_table,write_table
from dbpf import read_index,read_resource
O=Path('D:/TS3_Modding_Build/OFB/perk_interactions_0_33_4')
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def dump(p,v):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(v,ensure_ascii=False,indent=2),encoding='utf8')
def main():
 c=load(B/'resources/localization/catalog.json');tables=load(O/'research/interaction_texts_EP3.json');messages=[]
 rewards=next(t for t in tables if '7FFD6D58'in t['tgi']);social=next(t for t in tables if t['tgi'].startswith('53545223:7F01EC29'));actions=next(t for t in tables if t['tgi'].startswith('54544173:7F01EC29'))
 spec=[(rewards,0,0,'Μετάδοση...')]+[(rewards,n,1,g)for n,g in enumerate(['Ανταμοιβές γνωριμιών','Ανταμοιβές κινήτρων','Ανταμοιβές αντίληψης','Ανταμοιβές χονδρικής','Συνέχεια γνωριμιών','Συνέχεια κινήτρων','Συνέχεια αντίληψης','Συνέχεια χονδρικής'])]+[(social,237,1,'Ισχυρό δίκτυο'),(social,238,1,'Δίκτυο'),(actions,405,1,'Διάθεση'),(actions,423,1,'Επιθυμία')]
 for table,index,part,greek in spec:
  select=lambda text:text.split('/')[part];source=select(table['strings']['6'][index]);m=find_message(c,source)
  if m is None:m=make_message(source,dict(original_tgi=table['tgi'],index=index,part=part,sha256=table['sha256'],greek='authored'));c['messages'].append(m)
  values={loc['locale']:greek if loc['ts2_language']is None else select(table['strings'][str(loc['ts2_language'])][index])for loc in c['locales']}
  for code,value in values.items():assert value.strip()and '\ufffd'not in value and signature(value)==signature(source),(source,code,value)
  messages.append(dict(source=source,id=m['id'],key=m['private_stbl_key'],values=values,original_tgi=table['tgi'],index=index,part=part,sha256=table['sha256']))
 for loc in c['locales']:
  p=B/'resources/localization/locales'/(loc['locale']+'.json');data=load(p)
  for m in messages:data['translations'][m['id']]=m['values'][loc['locale']]
  dump(p,data)
 c['messages'].sort(key=lambda m:m['id']);dump(B/'resources/localization/catalog.json',c)
 p=B/'tools/generate_localization_keys_0303.py';code=p.read_text(encoding='utf8');code=code[:code.index('# Record actual successful native experiment')];a=code.index("p=B/'src/Bootstrap.cs';");z=code.index("(O/'key_manifest.json')",a);code=code[:a]+code[z:];code=code.replace('D:/TS3_Modding_Build/OFB/localization_load_0_30_3',O.as_posix()).replace("version='0.30.3'","version='0.33.4'")
 target=B/'src/OFBLocalization.cs';prefix=target.read_text(encoding='utf8').split('  private static ulong Key(')[0];exec(compile(code,str(p),'exec'),{'__name__':'perk_interaction_numeric_generator'});assert target.read_text(encoding='utf8').split('  private static ulong Key(')[0]==prefix
 bycode={loc['stbl']:loc for loc in c['locales']};resources=[]
 for e in read_index(O/'baseline/Elanvr_OpenForBusiness_TS3.package'):
  if e[0]!=0x220557da:continue
  before=read_table(read_resource(O/'baseline/Elanvr_OpenForBusiness_TS3.package',e));rows=dict(before);loc=bycode[e[2]>>56]
  for m in messages:rows[int(m['key'],16)]=m['values'][loc['locale']]
  allowed={int(m['key'],16)for m in messages};assert all(rows[k]==v for k,v in before.items()if k not in allowed)
  p=O/'strings'/('%02x.stbl'%(e[2]>>56));p.parent.mkdir(exist_ok=True);p.write_bytes(write_table(rows));assert read_table(p.read_bytes())==rows
  resources.append(dict(type=e[0],group=e[1],instance=e[2],file=p.relative_to(O).as_posix(),sha256=sha(p),added=len(rows)-len(before),changed_existing=sum(rows[k]!=v for k,v in before.items())))
 dump(O/'localization_manifest.json',dict(version='0.33.4',resources=resources,messages=messages,original_languages=22,greek='authored'));print('PASS:',len(messages),'original interaction captions in23languages; safe numeric runtime unchanged.')
if __name__=='__main__':main()
