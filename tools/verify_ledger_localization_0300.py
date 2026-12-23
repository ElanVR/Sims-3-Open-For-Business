"""Compile ledger source boundary tests and audit unchanged accounting operands."""
from pathlib import Path
import hashlib,json,subprocess,sys
from localize_sources_0300 import B,OUT,load_parser,walk
P=load_parser(Path('D:/TS3_Modding_Build/OFB/localization_research/python_deps'))
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def calls(raw):
 result=[]
 def text(n):return raw[n.start_byte:n.end_byte].decode('utf8')
 for n in walk(P.parse(raw).root_node):
  if n.type!='invocation_expression':continue
  fun=n.child_by_field_name('function');name=text(fun);args=n.child_by_field_name('arguments')
  if not name.endswith('.Record')or'Diagnostics'in name or args is None or len(args.named_children)!=3:continue
  result.append((name,text(args.named_children[0]),text(args.named_children[2])))
 return result
def method(raw,name,param_fragment=None):
 for n in walk(P.parse(raw).root_node):
  if n.type!='method_declaration':continue
  child=n.child_by_field_name('name');params=n.child_by_field_name('parameters')
  if raw[child.start_byte:child.end_byte].decode('utf8')==name and(param_fragment is None or param_fragment in raw[params.start_byte:params.end_byte].decode('utf8')):
   body=n.child_by_field_name('body');return raw[body.start_byte:body.end_byte].replace(b'\r\n',b'\n')
 raise AssertionError(name)
def main():
 baseline=OUT.parent/'baseline/sources/src';checked=[];count=0
 for folder in('modules','ui'):
  for p in sorted((B/folder).rglob('*.cs')):
   old=baseline/p.name
   if not old.is_file():continue
   a,b=calls(old.read_bytes()),calls(p.read_bytes())
   assert a==b,('accounting target/time/amount changed',p)
   if a:checked.append(dict(file=p.relative_to(B).as_posix(),calls=len(a),sha256=sha(p)));count+=len(a)
 model=B/'modules/core/business/BusinessModel.cs';old=(baseline/'BusinessModel.cs').read_bytes();now=model.read_bytes()
 assert method(old,'Record','string text')==method(now,'Record','string text')
 assert method(old,'RecordCash')==method(now,'RecordCash')
 assert method(old,'EnsureCashHistory')==method(now,'EnsureCashHistory')
 exe=OUT/'LedgerTests.exe';test=B/'tests/localization_LedgerTests.cs'
 compile=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/target:exe','/out:'+str(exe),str(model),str(test)],capture_output=True,text=True)
 assert compile.returncode==0,compile.stdout+compile.stderr
 run=subprocess.run([str(exe)],capture_output=True,text=True);assert run.returncode==0,run.stdout+run.stderr
 proof=dict(status='PASS',version='0.30.0',accounting_calls=count,accounting_operands_identical=True,original_record_body_identical=True,cash_sentinel_logic_identical=True,cash_history_recovery_identical=True,managed_test=run.stdout.strip(),test_sha256=sha(test),model_sha256=sha(model),files=checked,native_save_engine_tested=False)
 (OUT/'ledger_localization_verification.json').write_text(json.dumps(proof,indent=2),encoding='utf8');print(json.dumps({k:v for k,v in proof.items()if k!='files'},indent=2))
if __name__=='__main__':main()
