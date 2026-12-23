"""Compile the production offer flow and original sales rules against explicit native boundaries."""
from pathlib import Path
import argparse,hashlib,json,subprocess,sys
B=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 parser=argparse.ArgumentParser();parser.add_argument('--stage',type=Path,default=Path('D:/TS3_Modding_Build/OFB/salon_interactions_0_28_6'));args=parser.parse_args()
 out=args.stage/'offers_tests';out.mkdir(parents=True,exist_ok=True)
 source=B/'modules/services/logic/SalonOffers.cs';rules=B/'modules/shared/customers/CustomerSalesRules.cs';test=B/'tests/SalonOffersTests.cs';exe=out/'SalonOffersTests.exe';csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 def compile_run(path,output):
  compiled=subprocess.run([csc,'/nologo','/out:'+str(output),str(path),str(rules),str(test)],capture_output=True,text=True)
  if compiled.returncode:raise RuntimeError(compiled.stdout+compiled.stderr)
  return subprocess.run([str(output)],capture_output=True,text=True)
 result=compile_run(source,exe);print(result.stdout,result.stderr);assert result.returncode==0,result.stdout+result.stderr
 original=source.read_text(encoding='utf8');negatives=[]
 mutations=[('forced_acceptance','accepted=CustomerSalesRules.Accept(', 'accepted=true||CustomerSalesRules.Accept('),('missing_generation','Generation!=Bootstrap.Generation||','false||'),('free_forced_social','if(free)return SalonRequest.Queue(target,chair,actor,true);','if(false&&free)return SalonRequest.Queue(target,chair,actor,true);')]
 for name,before,after in mutations:
  assert before in original,name
  mutated=out/(name+'.cs');mutated.write_text(original.replace(before,after),encoding='utf8');r=compile_run(mutated,out/(name+'.exe'));assert r.returncode!=0,'negative control unexpectedly passed: '+name
  negatives.append(dict(name=name,rejected=True,output=r.stdout+r.stderr,source_sha256=sha(mutated)))
 report=dict(status='PASS',output=result.stdout,negative_controls=negatives,inputs={str(p):sha(p)for p in(source,rules,test,Path(__file__))},native_game_executed=False,boundaries='Production SalonOffers and CustomerSalesRules compiled unchanged. Native social synchronization, alarms, queues, UI and business dependencies are explicit doubles; native routing, animation and visual behavior are not exercised.')
 (args.stage/'offers_verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('0.28.6 offers PASS; three negative controls rejected')
if __name__=='__main__':main()
