"""Validate native locale coverage, format contracts, source keys and provenance."""
from pathlib import Path
import argparse,collections,json,re,string,sys
from prepare_localization_0300 import B,O,sha
sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import fnv
def signature(text):
 try:return sorted([field,spec,conversion]for _,field,spec,conversion in string.Formatter().parse(text)if field is not None)
 except ValueError:return [['INVALID',text,None]]
def validate(catalog,locale,values,provenance,complete=True):
 errors=[];expected={m['id']for m in catalog['messages']};actual=set(values)
 if complete and actual!=expected:errors.append(('coverage',len(expected-actual),len(actual-expected)))
 for message in catalog['messages']:
  key=message['id'];source=message['source'];text=values.get(key)
  if text is None:continue
  if not isinstance(text,str)or not text.strip():errors.append((key,'blank'));continue
  if signature(text)!=message['format_signature']:errors.append((key,'format'))
  if text.count('\n')!=source.count('\n'):errors.append((key,'linebreaks'))
  if any(0xD800<=ord(c)<=0xDFFF for c in text):errors.append((key,'surrogate'))
  if '\ufffd'in text or re.search(r'\[\[{0,1}(?:P|OFB)\d{4}\]',text):errors.append((key,'damaged text or draft token'))
  for token in ('RETIRAR','ofbdebug on','ofbdebug off','OFBDEBUG'):
   if source.count(token)!=text.count(token):errors.append((key,'changed command',token))
  for token in re.findall(r'\b[A-Za-z0-9_.-]+\.(?:package|xml|zip|dll|sims3pack)\b',source,re.I):
   if source.count(token)!=text.count(token):errors.append((key,'changed file',token))
  if locale not in provenance.get(key,{}):errors.append((key,'missing provenance'))
 return errors
def main():
 parser=argparse.ArgumentParser();parser.add_argument('--incomplete',action='store_true');args=parser.parse_args()
 root=B/'resources/localization';catalog=json.loads((root/'catalog.json').read_text(encoding='utf8'));provenance=json.loads((root/'provenance.json').read_text(encoding='utf8'))
 messages=catalog['messages'];ids=[m['id']for m in messages];assert len(ids)==len(set(ids));assert len(catalog['locales'])==23;assert sorted(loc['stbl']for loc in catalog['locales'])==list(range(23))
 for m in messages:
  assert m['id']==format(fnv(m['source']),'016X')
  assert m['private_key']=='Elanvr/OpenForBusiness/Localization:'+m['id']
  assert m['private_stbl_key']==format(fnv(m['private_key']),'016X')
  assert m['format_signature']==signature(m['source'])
 result=[];errors=[];inputs={str(root/'catalog.json'):sha(root/'catalog.json'),str(root/'provenance.json'):sha(root/'provenance.json')}
 for loc in catalog['locales']:
  name=loc['locale'];path=root/'locales'/(name+'.json');data=json.loads(path.read_text(encoding='utf8'));values=data['translations'];assert data['locale']==name and data['stbl']==loc['stbl'];inputs[str(path)]=sha(path)
  # Catalog-only refresh consolidates authored provenance without rewriting values.
  rows={k:dict(v)for k,v in provenance['messages'].items()}
  side=root/'authored'/(name+'.provenance.json')
  if side.exists():
   inputs[str(side)]=sha(side)
   for key,row in json.loads(side.read_text(encoding='utf8'))['entries'].items():rows.setdefault(key,{})[name]=row
  issues=validate(catalog,name,values,rows,not args.incomplete);errors.extend((name,)+tuple(v)for v in issues)
  kinds=collections.Counter(rows.get(k,{}).get(name,{}).get('kind','MISSING')for k in values)
  result.append(dict(locale=name,slot=loc['stbl'],messages=len(values),expected=len(messages),provenance=dict(kinds),errors=len(issues)))
 negative=[]
 # Re-run the same validator with actual complete data and controlled corruptions.
 en=json.loads((root/'locales/en-US.json').read_text(encoding='utf8'))['translations'];p=provenance['messages']
 for name,mutate in [('missing',lambda v:v.pop(next(iter(v)))),('placeholder',lambda v:v.update({next(m['id']for m in messages if '{0}'in m['source']):'{9}'})),('token',lambda v:v.update({messages[0]['id']:'[[[P0000]]]'}))]:
  changed=dict(en);mutate(changed);rejected=bool(validate(catalog,'en-US',changed,p,True));assert rejected;negative.append(dict(name=name,rejected=True))
 report=dict(status='PASS'if not errors else'INCOMPLETE'if args.incomplete else'FAIL',version='0.30.0',messages=len(messages),locales=result,errors=errors,negative_controls=negative,inputs=inputs,native_game_executed=False)
 (O/'translation_catalog_verification.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
 print(json.dumps(dict(status=report['status'],coverage=[(r['locale'],r['messages'],r['expected'])for r in result],errors=errors[:30]),ensure_ascii=True,indent=2))
 if errors and not args.incomplete:raise SystemExit(1)
if __name__=='__main__':main()
