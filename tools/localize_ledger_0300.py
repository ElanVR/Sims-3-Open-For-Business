"""Capture accounting text templates without localizing persisted descriptions."""
from pathlib import Path
import json,hashlib,sys
from localize_sources_0300 import B,OUT,Planner,load_parser,walk,decode
CALL='new global::Elanvr.OpenForBusiness.LedgerText'
class LedgerPlanner(Planner):
 def __init__(self,parser):super().__init__(parser);self.messages=set()
 def ledger(self,n):
  if n.type=='parenthesized_expression':return self.ledger(n.named_children[0])
  if n.type=='conditional_expression':
   condition=n.child_by_field_name('condition');a=n.child_by_field_name('consequence');b=n.child_by_field_name('alternative')
   return '('+self.raw(condition)+'?'+self.ledger(a)+':'+self.ledger(b)+')'
  raw=self.raw(n)
  # These conditions are plain bool values; no side effects move across an
  # operand. Only the selected branch captures the original name once.
  if raw=='Name(e)+(value?": encargarse del negocio":": dejar de encargarse")':
   a='{0}: encargarse del negocio';b='{0}: dejar de encargarse';self.messages.update((a,b));return '(value?'+CALL+'('+json.dumps(a)+',Name(e)):'+CALL+'('+json.dumps(b)+',Name(e)))'
  if raw=='(group?"Cuenta de mesa: ":"Cuenta: ")+name':
   a='Cuenta de mesa: {0}';b='Cuenta: {0}';self.messages.update((a,b));return '(group?'+CALL+'('+json.dumps(a)+',name):'+CALL+'('+json.dumps(b)+',name))'
  if n.type in('string_literal','verbatim_string_literal'):
   text=self.literal(n);self.messages.add(text);return CALL+'('+json.dumps(text,ensure_ascii=False)+')'
  if self.is_plus(n):
   parts=[]
   def flat(c):
    if self.is_plus(c)and self.contains_string(c):flat(c.child_by_field_name('left'));flat(c.child_by_field_name('right'))
    else:parts.append(c)
   flat(n);template='';args=[]
   for part in parts:
    if part.type in('string_literal','verbatim_string_literal'):template+=self.literal(part).replace('{','{{').replace('}','}}')
    else:
     assert not self.contains_string(part),('unreviewed nested text',self.relative,self.raw(part))
     template+='{'+str(len(args))+'}';args.append(self.raw(part))
   self.messages.add(template);return CALL+'('+','.join([json.dumps(template,ensure_ascii=False)]+args)+')'
  raise AssertionError(('unknown ledger expression',self.relative,raw))
 def build(self,path):
  self.code=path.read_bytes();self.relative=path.relative_to(B).as_posix();edits=[]
  for n in walk(self.parser.parse(self.code).root_node):
   if n.type!='invocation_expression':continue
   f=n.child_by_field_name('function');name=self.raw(f);a=n.child_by_field_name('arguments')
   if not name.endswith('.Record')or'Diagnostics'in name or a is None or len(a.named_children)!=3:continue
   arg=self.arg(a.named_children[1])
   if 'new global::Elanvr.OpenForBusiness.LedgerText'in self.raw(arg)or not self.contains_string(arg):continue
   edits.append(dict(start=arg.start_byte,end=arg.end_byte,before=self.raw(arg),after=self.ledger(arg),line=arg.start_point[0]+1))
  if edits:
   after=self.code
   for e in sorted(edits,key=lambda e:e['start'],reverse=True):after=after[:e['start']]+e['after'].encode('utf8')+after[e['end']:]
   self.files.append(dict(file=self.relative,sha256_before=hashlib.sha256(self.code).hexdigest(),sha256_after=hashlib.sha256(after).hexdigest(),edits=edits))
def main():
 from localize_sources_0300 import apply_plan
 if '--verify'in sys.argv:
  plan=json.loads((OUT/'ledger_edit_plan.json').read_text(encoding='utf8'))
  for row in plan['files']:
   assert hashlib.sha256((B/row['file']).read_bytes()).hexdigest()==row['sha256_after'],row['file']
  print('Ledger capture plan readback verified for '+str(plan['edits'])+' calls.');return
 planner=LedgerPlanner(load_parser(Path('D:/TS3_Modding_Build/OFB/localization_research/python_deps')))
 for folder in('modules','ui'):
  for p in sorted((B/folder).rglob('*.cs')):planner.build(p)
 existing={r['source']for r in json.loads((OUT/'source_catalog.json').read_text(encoding='utf8'))}
 additions=[dict(source=s,context=[dict(boundary='persisted-ledger-template')])for s in sorted(planner.messages-existing)]
 plan=dict(version='0.30.0',files=planner.files,edits=sum(len(r['edits'])for r in planner.files),messages=sorted(planner.messages))
 (OUT/'ledger_edit_plan.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
 (OUT/'ledger_catalog_additions.json').write_text(json.dumps(additions,ensure_ascii=False,indent=2),encoding='utf8')
 print(json.dumps(dict(files=len(planner.files),edits=plan['edits'],messages=len(planner.messages),new_sources=[r['source']for r in additions]),ensure_ascii=True,indent=2))
 if '--apply'in sys.argv:apply_plan(plan);print('Applied ledger capture edits in place.')
if __name__=='__main__':main()
