"""Build a reviewed localization edit plan from C# syntax trees.

This tool never translates arbitrary literals. Only documented presentation
boundaries are selected, and item/command/asset identifiers remain unchanged.
Tree-sitter is a development-only dependency; --parser-path may point to staging.
The default action is a plan. --apply verifies every source hash and edits files
in place to preserve the project's hardlinks.
"""
from pathlib import Path
import argparse,hashlib,json,re,sys,collections
B=Path(__file__).resolve().parents[1]
OUT=Path('D:/TS3_Modding_Build/OFB/localization_0_30_0/research')
CALL='global::Elanvr.OpenForBusiness.OFBLocalization.Text'
METHODS={'GetInteractionName','GetPath','GetLocalizedName','GreyedOutTooltipText','RegisterRoleName','BadgeSummary','StaffRank','StaffTask','CategoryName','Label','CartReason','CannotAdd','PriceLabel'}
ARRAYS={
 'BusinessUI.cs':{'JobNames','BadgeNames','PerkNames','PerkEffects'},
 'BusinessDialog.cs':{'SkillLabels','Badges'},'BusinessPresentation.cs':{'PriceNames','RankNames'},
 'BusinessHud.cs':{'Jobs','names'},'BusinessModel.cs':{'PerkNames','PerkDescriptions','Names','Levels'},
 'SalonAppearanceDialog.cs':{'Names','Detail'},'BusinessSocial.cs':{'Names'},
 'RestaurantInteractions.cs':{'Names'},'EmployeeManagement.cs':{'Names'},
 'AwningCatalog.cs':{'Styles'},'BusinessUniformDialog.cs':{'tabs'},
}
# Explicit variable data-flow boundaries whose local values are later displayed.
VARS={
 'BusinessSocial.cs':{'report'},'BusinessUI.cs':{'text','state'},
 'BusinessManagers.cs':{'report'},'AwningGrid.cs':{'error'},
 'AwningBuilder.cs':{'error','reason'},'Market.cs':{'reason'},'MixedBusiness.cs':{'result'},'RestaurantFlow.cs':{'missing'},'ClothingRetail.cs':{'stock.Name','Name'},'ClothingCommunity.cs':{'business.Name'},
}
SKIP={'Ts2Skin.cs','ClothingDiagnostics.cs','CheckoutDiagnostics.cs','RestaurantDiagnostics.cs','RestaurantTableDiagnostics.cs','PurchaseInterestDiagnostics.cs','CatalogDiagnostics.cs','UiFontGuard.cs'}
WORD=re.compile(r'[^\W\d_]',re.UNICODE)
SPANISH=re.compile(r'[áéíóúñÁÉÍÓÚÑ¿¡]|\b(?:el|la|los|las|del|de|para|con|sin|por|tu|este|esta|tus|negocio|empleado|cliente|ropa|gerente|insignias|planificar|comprar|cambiar|reponer|trabajando|fabricar|ventas|barato|caro|oro|plata|bronce|cocina|estilismo|normal|cerrado|abierto|cancelar|atender|salario|sí)\b',re.I)

def sha(raw):return hashlib.sha256(raw).hexdigest()
def walk(n):
 yield n
 for child in n.named_children:yield from walk(child)
def ancestor(n,kind):
 while n:
  if n.type in kind:return n
  n=n.parent
 return None

def decode(raw):
 s=raw.decode('utf8')
 if s.startswith('@"'):return s[2:-1].replace('""','"')
 try:return json.loads(s)
 except json.JSONDecodeError:
  # C# permits escape sequences not present in JSON.
  inner=s[1:-1];return re.sub(r'\\([abv0])',lambda m:{'a':'\a','b':'\b','v':'\v','0':'\0'}[m[1]],inner)

def load_parser(path):
 if path:sys.path.insert(0,str(path))
 try:from tree_sitter import Language,Parser;import tree_sitter_c_sharp
 except ImportError as ex:raise SystemExit('Development parser unavailable: install tree-sitter and tree-sitter-c-sharp, or supply --parser-path.')from ex
 return Parser(Language(tree_sitter_c_sharp.language()))

class Planner:
 def __init__(self,parser):self.parser=parser;self.catalog={};self.files=[];self.suspects=[]
 def record(self,text,why,n):
  if not WORD.search(text)or text=='OFBDEBUG':return
  row=self.catalog.setdefault(text,dict(source=text,context=[]))
  context=dict(file=self.relative,line=n.start_point[0]+1,boundary=why)
  if context not in row['context']:row['context'].append(context)
 def raw(self,n):return self.code[n.start_byte:n.end_byte].decode('utf8')
 def literal(self,n):return decode(self.code[n.start_byte:n.end_byte])
 def contains_string(self,n):return any(c.type in ('string_literal','verbatim_string_literal')for c in walk(n))
 def is_plus(self,n):return n.type=='binary_expression'and self.raw(n.child_by_field_name('operator'))=='+'
 def is_user(self,text):
  return bool(WORD.search(text))and text!='OFBDEBUG'and not re.match(r'^(Elanvr[./]|Sims3[./]|[0-9A-Z_]+;)',text)
 def template(self,n,why):
  # Never inspect call arguments here: resource IDs and predicates are internal.
  if n.type in ('string_literal','verbatim_string_literal'):
   text=self.literal(n)
   if not self.is_user(text):return self.raw(n)
   self.record(text,why,n);return CALL+'('+json.dumps(text,ensure_ascii=False)+')'
  if n.type=='conditional_expression':
   edits=[]
   for field in ('consequence','alternative'):
    child=n.child_by_field_name(field)
    if child:
     value=self.template(child,why)
     if value!=self.raw(child):edits.append((child.start_byte,child.end_byte,value))
   return self.replace(n,edits)
  if self.is_plus(n):
   if not self.contains_string(n):return self.raw(n)
   parts=[]
   def flatten(child):
    if self.is_plus(child)and self.contains_string(child):
     flatten(child.child_by_field_name('left'));flatten(child.child_by_field_name('right'))
    else:parts.append(child)
   flatten(n);pieces=[];args=[];literal_text=''
   for part in parts:
    if part.type in ('string_literal','verbatim_string_literal'):
     value=self.literal(part);literal_text+=value;pieces.append(value.replace('{','{{').replace('}','}}'))
    else:
     pieces.append('{'+str(len(args))+'}');args.append(self.template(part,why))
   if self.is_user(literal_text):
    template=''.join(pieces);self.record(template,why,n)
    return CALL+'('+','.join([json.dumps(template,ensure_ascii=False)]+args)+')'
   # Composition of dynamic/localized names and punctuation remains native.
   return self.replace(n,[(c.start_byte,c.end_byte,self.template(c,why))for c in parts if c.type not in ('string_literal','verbatim_string_literal')])
  if n.type in ('array_creation_expression','implicit_array_creation_expression','initializer_expression','parenthesized_expression'):
   edits=[]
   for child in n.named_children:
    if child.type in ('array_type','predefined_type','implicit_type'):continue
    value=self.template(child,why)
    if value!=self.raw(child):edits.append((child.start_byte,child.end_byte,value))
   return self.replace(n,edits)
  # Coalesce is used by tooltip fallback: reason ?? "display message".
  if n.type=='binary_expression'and self.raw(n.child_by_field_name('operator'))=='??':
   child=n.child_by_field_name('right');return self.replace(n,[(child.start_byte,child.end_byte,self.template(child,why))])
  if n.type=='element_access_expression':
   child=n.child_by_field_name('expression')or n.named_children[0]
   if child.type in ('array_creation_expression','implicit_array_creation_expression'):
    return self.replace(n,[(child.start_byte,child.end_byte,self.template(child,why))])
  return self.raw(n)
 def replace(self,n,edits):
  raw=self.code[n.start_byte:n.end_byte]
  for start,end,value in sorted(edits,reverse=True):raw=raw[:start-n.start_byte]+value.encode('utf8')+raw[end-n.start_byte:]
  return raw.decode('utf8')
 def expr(self,n,why):
  if n is None:return
  value=self.template(n,why)
  if value!=self.raw(n):self.candidates.append(dict(start=n.start_byte,end=n.end_byte,before=self.raw(n),after=value,line=n.start_point[0]+1,boundary=why))
 def arg(self,arg):return arg.named_children[-1]if arg.named_children else arg
 def build(self,p):
  self.code=p.read_bytes();self.relative=p.relative_to(B).as_posix();self.name=p.name;self.candidates=[]
  if self.name in SKIP:return
  root=self.parser.parse(self.code).root_node
  errors=[n for n in walk(root)if n.type=='ERROR']
  # #if GAME parser alternatives produce isolated errors in old files; do not
  # infer a selection from those nodes. Compilation remains the final syntax gate.
  for n in walk(root):
   if n.type=='return_statement':
    method=ancestor(n,{'method_declaration'});name=self.raw(method.child_by_field_name('name'))if method else''
    if name in METHODS or(name=='Description'and self.name=='MixedBusiness.cs')or(name in ('Report','Name')and self.name=='BusinessManagers.cs')or(name in ('History','ShowPreview')and self.name=='AwningBuilder.cs')or(self.name=='SaleUse.cs'and ancestor(n,{'anonymous_method_expression'})):
     if n.named_children:self.expr(n.named_children[0],'display-return:'+name)
   elif n.type=='assignment_expression':
    left=n.child_by_field_name('left');right=n.child_by_field_name('right');target=self.raw(left)
    if target.endswith(('.Caption','.TooltipText')):self.expr(right,'display-property:'+target.split('.')[-1])
    elif target in VARS.get(self.name,set()):self.expr(right,'display-variable:'+target)
   elif n.type=='variable_declarator':
    name=self.raw(n.child_by_field_name('name'));initial=n.named_children[-1]if len(n.named_children)>1 else None
    if initial and name in ARRAYS.get(self.name,set()):
     field=ancestor(n,{'field_declaration'})
     if field:
      variable=n.parent;typ=variable.child_by_field_name('type');type_text=self.raw(typ)
      before=self.raw(field);prefix=self.code[field.start_byte:variable.start_byte].decode('utf8').replace('readonly','').rstrip()
      value=self.template(initial,'display-label-array:'+name)
      if initial.type=='initializer_expression':value='new '+type_text+value
      after=prefix+' '+type_text+' '+name+' { get { return '+value+'; } }'
      self.candidates.append(dict(start=field.start_byte,end=field.end_byte,before=before,after=after,line=field.start_point[0]+1,boundary='locale-aware-label-property:'+name))
     else:self.expr(initial,'display-label-array:'+name)
    if initial and name in VARS.get(self.name,set()):self.expr(initial,'display-variable:'+name)
    if self.name=='BusinessModel.cs'and name=='Name'and initial and self.raw(initial)=='"Mi negocio"':self.expr(initial,'new-business-default-name')
   elif n.type=='invocation_expression':
    fun=n.child_by_field_name('function');function=self.raw(fun);last=function.split('.')[-1];args=n.child_by_field_name('arguments');args=[self.arg(a)for a in args.named_children]if args else[]
    positions=[]
    if last=='Notify'and(function.endswith('Bootstrap.Notify')or self.name=='Bootstrap.cs'):positions=[1]
    elif last=='ShowTNSIfSelectable':positions=[0]
    elif last=='Caption'and self.name=='AwningToolUI.cs':positions=[0]
    elif last=='Status'and self.name=='ClothingSimPreview.cs':positions=[0]
    elif last=='Reject'and self.name=='SalonRequest.cs':positions=[0]
    elif last=='AddRecipient'and self.name=='ClothingOutfits.cs':positions=[3]
    elif last=='PayService'and function.endswith('Market.PayService'):positions=[1]
    elif last=='CreateTooltipCallback':positions=[0]
    elif last=='Show'and any(x in function for x in ['SimpleMessageDialog','TwoButtonDialog','StringInputDialog','ObjectPickerDialog']):
     positions=list(range(min(len(args),3 if'StringInputDialog'in function else 3)))
    elif last in ('Text','Set','Tip')and self.relative.startswith('ui/')and len(args)==2:positions=[1]
    elif last=='Pick'and(function.startswith('BusinessUI.')or self.name=='BusinessUI.cs'):positions=[0]
    elif last=='Number'and self.name=='BusinessUI.cs':positions=[0,1]
    elif last=='Action'and self.name=='BusinessUI.cs':
     positions=[0]
     for child in args[1:]:
      for literal in walk(child):
       if literal.type in ('string_literal','verbatim_string_literal'):self.record(self.literal(literal),'stable-action-token-display',literal)
    elif last=='Row'and(function.startswith('BusinessUI.')or self.name=='BusinessUI.cs'):positions=[1,2]
    elif last=='Person'and(function.startswith('BusinessUI.')or self.name=='BusinessUI.cs'):positions=[2]
    elif last=='ObjectRow'and(function.startswith('BusinessUI.')or self.name=='BusinessUI.cs'):positions=[2,3]
    elif last in('Append','AppendLine')and self.name=='BusinessManagers.cs':
     method=ancestor(n,{'method_declaration'})
     if method and self.raw(method.child_by_field_name('name'))=='Report':positions=[0]
    elif last=='Record'and len(args)==3 and 'Diagnostics'not in function:
     # Keep persisted descriptions invariant until the registry stores source
     # templates/arguments separately. Catalog extraction does not render here.
     self.template(args[1],'stable-ledger-template')
    elif last=='Create'and function.endswith('Market.Create'):positions=[3] # default generated business label
    for index in positions:
     if index<len(args):self.expr(args[index],'display-call:'+last+'['+str(index)+']')
    if self.name=='BusinessSocial.cs'and last=='Row'and len(args)>1 and self.raw(args[1])=='badge.ToString()':
     child=args[1];self.candidates.append(dict(start=child.start_byte,end=child.end_byte,before=self.raw(child),after='global::Elanvr.OpenForBusiness.BadgeRules.Names[(int)badge]',line=child.start_point[0]+1,boundary='badge-enum-display-label'))
    # Action and command IDs are intentionally unchanged; only their display copy
    # at these two picker boundaries is resolved dynamically.
    if self.name=='BusinessUI.cs'and last=='Row'and len(args)>1 and self.raw(args[0])in('s','command')and self.raw(args[1])==self.raw(args[0]):
     child=args[1];self.candidates.append(dict(start=child.start_byte,end=child.end_byte,before=self.raw(child),after=CALL+'('+self.raw(child)+')',line=child.start_point[0]+1,boundary='stable-command-display-copy'))
    # Food English identities are also recipe alias keys. Localize only the entry
    # display after Match(OtherAliases(source.Name)) has consumed the stable name.
   elif n.type=='object_creation_expression':
    typ=n.child_by_field_name('type');typ=self.raw(typ)if typ else''
    args=n.child_by_field_name('arguments');args=[self.arg(a)for a in args.named_children]if args else[]
    positions=[]
    if typ.endswith('TextColumn'):positions=[0]
    elif typ.endswith('ThumbAndTextColumn'):positions=[1]
    elif typ.endswith('TabInfo'):positions=[1]
    elif typ=='InvalidOperationException'and self.name=='ModRemoval.cs':positions=[0]
    for index in positions:
     if index<len(args):self.expr(args[index],'display-constructor:'+typ)
  # Catalog-only stable command arrays and original food names consumed by runtime
  # dynamic lookups. No edit is made to these literals.
  for n in walk(root):
   if n.type=='foreach_statement'and self.name=='BusinessUI.cs':
    left=n.child_by_field_name('left');right=n.child_by_field_name('right')
    # tree-sitter names the foreach iteration expression 'right' and the local
    # variable 'left'; current grammar may wrap a declaration around that name.
    if left and 'command' in self.raw(left)and right:
     for child in walk(right):
      if child.type in('string_literal','verbatim_string_literal'):self.record(self.literal(child),'stable-command-token-display',child)
   if n.type=='object_creation_expression'and self.name=='RestaurantRules.cs':
    typ=n.child_by_field_name('type');args=n.child_by_field_name('arguments')
    if typ and self.raw(typ)=='RestaurantOriginalFood'and args and len(args.named_children)>1:
     child=self.arg(args.named_children[1]);self.record(self.literal(child),'original-food-stable-identity-display',child)
   if n.type=='assignment_expression'and self.name=='RestaurantMenu.cs':
    left=n.child_by_field_name('left');right=n.child_by_field_name('right')
    if self.raw(left)=='Name'and self.raw(right)=='source.Name':self.candidates.append(dict(start=right.start_byte,end=right.end_byte,before='source.Name',after=CALL+'(source.Name)',line=right.start_point[0]+1,boundary='original-food-display-after-alias-match'))
  # Prefer the larger complete sentence boundary. Nested candidate translations
  # inside selected arguments are already generated recursively by template().
  chosen=[]
  for row in sorted(self.candidates,key=lambda x:(x['start'],-x['end'])):
   if any(a['start']<=row['start']and a['end']>=row['end']for a in chosen):continue
   if any(a['start']<row['end']and row['start']<a['end']for a in chosen):raise AssertionError(('overlap',self.relative,row))
   chosen.append(row)
  after=self.code
  for row in sorted(chosen,key=lambda x:x['start'],reverse=True):after=after[:row['start']]+row['after'].encode('utf8')+after[row['end']:]
  if chosen:self.files.append(dict(file=self.relative,sha256_before=sha(self.code),sha256_after=sha(after),edits=chosen))
  ranges=[(r['start'],r['end'])for r in chosen]
  for n in walk(root):
   if n.type not in('string_literal','verbatim_string_literal')or any(a<=n.start_byte and b>=n.end_byte for a,b in ranges):continue
   text=self.literal(n)
   if SPANISH.search(text)and self.is_user(text):
    line=self.code.splitlines()[n.start_point[0]].decode('utf8')
    if not any(marker in line for marker in('Bootstrap.Trace(','Bootstrap.Error(','ClothingDiagnostics.','AppendLine(','throw new ','throw exception')):
     self.suspects.append(dict(file=self.relative,line=n.start_point[0]+1,source=text,context=line[:1800]))
 def output(self,out):
  out.mkdir(parents=True,exist_ok=True)
  selected={}
  # Records may include an overlapping fragment that was replaced by its full
  # sentence. Keep only templates really present in the final edits, plus
  # explicitly documented dynamic token sources.
  for text,row in self.catalog.items():
   if any(CALL+'('+json.dumps(text,ensure_ascii=False)in e['after']for f in self.files for e in f['edits'])or any('stable-'in c['boundary']for c in row['context']):selected[text]=row
  catalog=list(sorted(selected.values(),key=lambda x:x['source']))
  plan=dict(version='0.30.0',api=CALL+'(string source, params object[] args)',files=self.files,source_messages=len(catalog),edits=sum(len(f['edits'])for f in self.files))
  (out/'source_edit_plan.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
  (out/'source_catalog.json').write_text(json.dumps(catalog,ensure_ascii=False,indent=2),encoding='utf8')
  (out/'source_unclassified.json').write_text(json.dumps(self.suspects,ensure_ascii=False,indent=2),encoding='utf8')
  print(json.dumps(dict(files=len(self.files),edits=plan['edits'],messages=len(catalog),unclassified_literals=len(self.suspects)),indent=2))
  return plan

def apply_plan(plan,root=B):
 # Verify the entire transaction before touching a source.
 for row in plan['files']:assert sha((root/row['file']).read_bytes())==row['sha256_before'],row['file']
 for row in plan['files']:
  path=root/row['file'];raw=path.read_bytes()
  for edit in sorted(row['edits'],key=lambda e:e['start'],reverse=True):
   assert raw[edit['start']:edit['end']].decode('utf8')==edit['before']
   raw=raw[:edit['start']]+edit['after'].encode('utf8')+raw[edit['end']:]
  assert sha(raw)==row['sha256_after']
  # Opening the existing inode preserves compatibility hardlinks.
  with path.open('wb')as stream:stream.write(raw)

def main():
 args=argparse.ArgumentParser(description=__doc__);args.add_argument('--parser-path',type=Path,default=Path('D:/TS3_Modding_Build/OFB/localization_research/python_deps'));args.add_argument('--out',type=Path,default=OUT);args.add_argument('--apply',action='store_true');a=args.parse_args()
 planner=Planner(load_parser(a.parser_path))
 for folder in('modules','ui'):
  for path in sorted((B/folder).rglob('*.cs')):planner.build(path)
 plan=planner.output(a.out)
 if a.apply:apply_plan(plan);print('Applied reviewed source plan in place.')
if __name__=='__main__':main()
