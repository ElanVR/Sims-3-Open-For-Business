"""Append original pet-display price-type/show actions to the applied stage.

This is an additive extension, not a second invocation of the initial --apply.
Default is a read-only validation/plan; --apply preserves a before-extension
snapshot, updates two messages and regenerates only the safe numeric key tree.
"""
from pathlib import Path
import argparse,copy,hashlib,json,shutil,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import O,make_message,find_message,signature,regenerate_numeric_tree
from build_localization_stbl_0300 import read_table,write_table
from dbpf import read_index,read_resource

ACTIONS=(('Ajustar precio para este tipo de artículo',5,'Ορισμός τιμής για αυτόν τον τύπο αντικειμένου'),('Mostrar objeto',6,'Παρουσίαση αντικειμένου'))

def load(path):return json.loads(Path(path).read_text(encoding='utf8'))
def sha(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()

def main():
 parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--apply',action='store_true');args=parser.parse_args()
 catalog_path=B/'resources/localization/catalog.json';manifest_path=O/'localization_manifest.json'
 before_catalog=load(catalog_path);catalog=copy.deepcopy(before_catalog);before_manifest=load(manifest_path);manifest=copy.deepcopy(before_manifest)
 table=load(O/'research/original/pet_original_strings.json')['interactions']
 assert table['tgi']=='54544173:7F9EACC0:0000000000000001'
 assert len(catalog['messages'])==1061 and len([m for m in manifest['messages'].values()if m['new']])==29,'Extension already applied or unexpected baseline'
 locale_before={loc['locale']:load(B/'resources/localization/locales'/(loc['locale']+'.json'))for loc in catalog['locales']}
 locales=copy.deepcopy(locale_before);messages=[];provenance={};values={}
 for source,index,greek in ACTIONS:
  assert table['strings']['6'][index]==source
  assert find_message(catalog,source)is None,('Existing message/alias requires review',source)
  context=dict(boundary='original-ts2-pet-display',tgi=table['tgi'],index=index,resource_sha256=table['resource_sha256'])
  message=make_message(source,context);messages.append(message);catalog['messages'].append(message);provenance[source]=context
  manifest['messages'][source]=dict(id=message['id'],private_stbl_key=message['private_stbl_key'],aliases=[],new=True)
  manifest['provenance'][source]=context
  for loc in catalog['locales']:
   code=loc['locale'];language=loc['ts2_language'];text=greek if language is None else table['strings'][str(language)][index]
   assert text.strip()and signature(text)==message['format_signature'],(source,code)
   assert message['id']not in locales[code]['translations']
   locales[code]['translations'][message['id']]=text;values[code,message['id']]=text
 catalog['messages'].sort(key=lambda m:m['id'])
 for code,data in locales.items():assert all(data['translations'][k]==v for k,v in locale_before[code]['translations'].items())
 old_by_id={m['id']:m for m in before_catalog['messages']};new_by_id={m['id']:m for m in catalog['messages']};assert all(new_by_id[k]==v for k,v in old_by_id.items())
 baseline=O/'baseline/Elanvr_OpenForBusiness_TS3.package';native={e[:3]:e for e in read_index(baseline)}
 resources=[];files={};preserved=0
 for old in before_manifest['resources']:
  path=O/old['file'];assert sha(path)==old['sha256'];prior=read_table(path.read_bytes());base=read_table(read_resource(baseline,native[old['type'],old['group'],old['instance']]))
  assert old['added']==35 and len(prior)==len(base)+35 and all(prior[k]==v for k,v in base.items())
  code=next(loc['locale']for loc in catalog['locales']if loc['stbl']==old['instance']>>56);rows=dict(prior)
  for message in messages:
   key=int(message['private_stbl_key'],16);assert key not in rows;rows[key]=values[code,message['id']]
  data=write_table(rows);assert read_table(data)==rows and all(rows[k]==v for k,v in prior.items())
  row=dict(old);row.update(sha256=hashlib.sha256(data).hexdigest(),added=37);resources.append(row);files[path]=data;preserved+=len(prior)
 assert len(resources)==23 and len(catalog['messages'])==1063
 manifest['resources']=resources
 for loc in manifest['locales']:assert loc['new_messages']==29 and loc['added_keys']==35;loc.update(new_messages=31,added_keys=37)
 extension=dict(version='0.32.0',original_tgi=table['tgi'],resource_sha256=table['resource_sha256'],original_indexes=[5,6],original_locales=22,authored_locales=['el-GR'],authored_greek={s:g for s,_,g in ACTIONS},new_messages=2,previous_messages_preserved=1061,previous_stage_rows_preserved=preserved,added_rows_per_locale=2,total_added_rows_per_locale=37)
 manifest['action_extension']=extension
 plan=O/'localization_actions_plan.json';plan.write_text(json.dumps(extension,ensure_ascii=False,indent=2),encoding='utf8')
 if not args.apply:print('Plan PASS: two original actions, 23 locales, prior stage preserved; production untouched.');return
 backup=O/'baseline/localization_actions_before';assert not backup.exists(),'Preserve existing extension backup';backup.mkdir()
 for path in[catalog_path,manifest_path,B/'modules/shared/localization/OFBLocalization.cs',*list((B/'resources/localization/locales').glob('*.json'))]:
  target=backup/('locales/'+path.name if path.parent.name=='locales'else path.name);target.parent.mkdir(exist_ok=True);shutil.copyfile(path,target)
 (backup/'strings').mkdir()
 for path in files:shutil.copyfile(path,backup/'strings'/path.name)
 catalog_path.write_text(json.dumps(catalog,ensure_ascii=False,indent=2),encoding='utf8')
 for code,data in locales.items():(B/'resources/localization/locales'/(code+'.json')).write_text(json.dumps(data,ensure_ascii=False,indent=2),encoding='utf8')
 prior_numeric=manifest['numeric_key_generation'];manifest['numeric_key_generation']=regenerate_numeric_tree();manifest['numeric_key_generation_before_action_extension']=prior_numeric
 for path,data in files.items():path.write_bytes(data)
 manifest_path.write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf8')
 (B/'resources/localization/extensions/pet_shops_0_32_0.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf8')
 (O/'localization_actions_extension.json').write_text(json.dumps(extension,ensure_ascii=False,indent=2),encoding='utf8')
 print('Applied two original pet actions in 23 locales; 37 additive rows per table, 31 new messages total; safe0.30.3 prefix unchanged.')

if __name__=='__main__':main()
