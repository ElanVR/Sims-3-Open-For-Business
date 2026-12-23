"""Reuse the existing localized refund template through a correct UTF-8 alias."""
from pathlib import Path
import argparse,copy,hashlib,json,shutil,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from localize_pet_shops_0320 import O,find_message,regenerate_numeric_tree
ALIAS='Devolución de compra abandonada'
MESSAGE='63319D9FB686FB8B'
def sha(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()
def load(path):return json.loads(Path(path).read_text(encoding='utf8'))
def main():
 parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--apply',action='store_true');parser.add_argument('--resume',action='store_true');args=parser.parse_args()
 path=B/'resources/localization/catalog.json';backup=O/'baseline/localization_refund_alias_before';before=load(backup/'catalog.json')if args.resume else load(path);catalog=copy.deepcopy(before);message=next(m for m in catalog['messages']if m['id']==MESSAGE)
 assert find_message(catalog,ALIAS)is None,'Alias already applied or owned by another message'
 assert message['source']=='DevoluciÃ³n de compra abandonada' and not message['aliases']
 translations={loc['locale']:load(B/'resources/localization/locales'/(loc['locale']+'.json'))['translations'][MESSAGE]for loc in catalog['locales']}
 assert len(translations)==23 and all(v.strip()for v in translations.values())
 old_tables={str(p):sha(p)for p in (O/'strings').glob('*.stbl')};assert len(old_tables)==23
 message['aliases'].append(ALIAS)
 manifest_path=O/'localization_manifest.json';manifest=load(manifest_path)
 manifest['messages'][ALIAS]=dict(id=MESSAGE,private_stbl_key=message['private_stbl_key'],aliases=message['aliases'],new=False)
 manifest['provenance'][ALIAS]=dict(boundary='existing-localization-utf8-alias',existing_message_id=MESSAGE,translations_reused=23)
 if not args.apply:print('Plan PASS: one UTF-8 alias reuses existing23translations; no new messages/STBL rows.');return
 if args.resume:
  assert backup.exists()and load(path)==catalog,'Resume requires exact alias-only partial state'
 else:
  assert not backup.exists();backup.mkdir()
  for p in[path,manifest_path,B/'modules/shared/localization/OFBLocalization.cs',O/'key_manifest.json']:shutil.copyfile(p,backup/p.name)
 path.write_text(json.dumps(catalog,ensure_ascii=False,indent=2),encoding='utf8');manifest['numeric_key_generation_before_refund_alias']=manifest['numeric_key_generation'];manifest['numeric_key_generation']=regenerate_numeric_tree()
 assert len(catalog['messages'])==len(before['messages'])
 assert old_tables=={str(p):sha(p)for p in (O/'strings').glob('*.stbl')}
 manifest['refund_utf8_alias']=dict(source=ALIAS,existing_message_id=MESSAGE,locales_reused=23,new_messages=0,new_stbl_rows=0)
 manifest_path.write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf8')
 (B/'resources/localization/extensions/pet_shops_0_32_0.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf8')
 (O/'localization_refund_alias.json').write_text(json.dumps(manifest['refund_utf8_alias'],ensure_ascii=False,indent=2),encoding='utf8')
 print('Applied UTF-8 refund alias: existing23translations and all23STBL bytes preserved; safe0.30.3 prefix unchanged.')
if __name__=='__main__':main()
