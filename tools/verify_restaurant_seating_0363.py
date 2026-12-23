"""Actual coordinator/reception methods, pinned native boundaries and rejected regressions."""
from pathlib import Path
import hashlib,json,subprocess,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B/'tests')]
from localization_test_support_0300 import compiler_args
from mixed_legacy_fixture import generate
S=Path('D:/TS3_Modding_Build/OFB/restaurant_parity_0_36_3');T=S/'tests/seating';T.mkdir(parents=True,exist_ok=True)
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def method(s,key):
 a=s.index(key);z=s.index('{',a)+1;n=1
 while n:n+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
def main():
 reception=(B/'src/RestaurantReception.cs').read_text(encoding='utf8');a=reception.index('  public static bool Tick');z=reception.index('  public static bool Arrive',a)
 host=T/'Reception.cs';host.write_text('using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;namespace Elanvr.OpenForBusiness{public static class RestaurantReception{'+reception[a:z]+'}}',encoding='utf8')
 sources=[B/'tests/RestaurantFlowTests.cs',*[B/'src'/n for n in ['RestaurantRules.cs','RestaurantModel.cs','RestaurantFlow.cs','RestaurantAccounting.cs','RestaurantRunLedger.cs','Transaction.cs']],B/'tests/RestaurantLegacyAdapters.cs',host,generate(B,'RestaurantFlowTests')]
 args=compiler_args(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo']+[str(p)for p in sources]);pinned=[]
 for i,arg in enumerate(args[2:]):
  p=Path(arg)
  if p.suffix=='.cs':
   q=T/(str(i)+'_'+p.name);q.write_bytes(p.read_bytes());pinned.append(q)
 def run(label,flow=None,rx=None):
  source=[]
  for p in pinned:
   content=p.read_text(encoding='utf8')
   if flow is not None and p.name.endswith('_RestaurantFlow.cs'):content=flow
   if rx is not None and p.name.endswith('_Reception.cs'):content=rx
   q=T/(label+'_'+p.name);q.write_text(content,encoding='utf8');source.append(q)
  exe=T/(label+'.exe');r=subprocess.run([args[0],'/nologo','/out:'+str(exe)]+[str(p)for p in source],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True)
 passed=run('current');print(passed.stdout,passed.stderr);assert passed.returncode==0
 flow=(B/'src/RestaurantFlow.cs').read_text(encoding='utf8');old=(S/'baseline_sources/modules/restaurant/logic/RestaurantFlow.cs').read_text(encoding='utf8');rx=host.read_text(encoding='utf8');negatives=[]
 cases=[('cancelled_load_reseats',flow.replace(method(flow,'  public static void Recover('),method(old,'  public static void Recover('),1),None),('companion_blocks_host',None,rx.replace('(!party.VisitorFlow||d.SimId==party.LeaderId)&&','',1)),('reception_never_expires',None,rx.replace('&&!AdvanceWait(session,party)','&&false',1)),('auto_wait_never_expires',flow.replace('++diner.AutoWaitCycles<100','++diner.AutoWaitCycles<10000',1),None),('waiter_captures_without_host',flow.replace('StaffJob role=StaffJob.Host; // Original capture is host-only; no waiter fallback.','StaffJob role=StaffJob.Host;if(host==null){host=Worker(session,StaffJob.Waiter);role=StaffJob.Waiter;}',1),None),('settlement_continues_unserved_course',flow.replace('Settled(party);return true;}if(!IsLive(party)','return true;}if(!IsLive(party)',1),None)]
 for label,f,r in cases:
  assert f!=flow or r is not None,label
  q=run(label,f,r);assert q.returncode!=0,label;negatives.append(dict(name=label,rejected=True,output=q.stdout+q.stderr));print('Rejected:',label)
 report=dict(status='PASS',output=passed.stdout,negative_controls=negatives,sources={str(p.relative_to(B)):sha(p)for p in sources if p.is_relative_to(B)},native_game_executed=False)
 (T/'seating.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
if __name__=='__main__':main()
