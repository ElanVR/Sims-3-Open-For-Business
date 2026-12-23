"""Reject impossible customers before either queue or chair reservation; retain public NPC providers."""
from pathlib import Path
import argparse,hashlib,json,re,subprocess
B=Path(__file__).resolve().parents[1];CSC=Path('C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def member(p,label):
 s=p.read_text(encoding='utf8');start=s.index(label);end=s.index('{',start)+1;depth=1
 while depth:depth+=(s[end]=='{')-(s[end]=='}');end+=1
 return s[start:end]
def main():
 ap=argparse.ArgumentParser();ap.add_argument('--stage',type=Path,default=Path('D:/TS3_Modding_Build/OFB/salon_staff_0_28_10'));args=ap.parse_args();out=args.stage/'admission_eligibility_tests';out.mkdir(parents=True,exist_ok=True)
 market=B/'src/Market.cs';behaviour=B/'modules/shared/customers/CustomerBehaviour.cs';host=out/'SalonAdmissionProductionHost.cs';host.write_text('using System;using Sims3.Gameplay.Core;namespace Elanvr.OpenForBusiness{public static partial class Market{'+member(market,'public static bool PayService(VisitData v,string service,int loyalty,int price)')+'}public static partial class CustomerBehaviour{'+member(behaviour,'public static bool ResumeShopping(')+'}}',encoding='utf8')
 paths=['modules/core/business/MixedBusinessRules.cs','modules/services/logic/SalonRules.cs','modules/services/logic/SalonTips.cs','modules/services/logic/SalonService.cs','modules/services/logic/SalonRequest.cs','modules/services/objects/salon_chair/scripts/SalonChair.cs','src/Transaction.cs','tests/SalonRuntimeBoundary.cs','tests/SalonAdmissionEligibilityTests.cs'];sources=[B/x for x in paths]+[host];service=B/'modules/services/logic/SalonService.cs'
 def compile_run(items,name):
  exe=out/(name+'.exe');r=subprocess.run([str(CSC),'/nologo','/define:SALON_REQUEST_TESTS','/out:'+str(exe),*map(str,items)],capture_output=True,text=True)
  if r.returncode:raise RuntimeError(r.stdout+r.stderr)
  return subprocess.run([str(exe)],capture_output=True,text=True)
 r=compile_run(sources,'SalonAdmissionEligibilityTests');print(r.stdout,r.stderr);assert r.returncode==0,r.stdout+r.stderr;output=r.stdout;neg=[];raw=service.read_text(encoding='utf8')
 for name,before in [('missing_household_gate','sim.Household!=null&&'),('missing_bot_gate','!sim.SimDescription.IsEP11Bot&&')]:
  assert before in raw,name;p=out/(name+'.cs');p.write_text(raw.replace(before,''),encoding='utf8');r=compile_run([p if x==service else x for x in sources],name);assert r.returncode!=0,'Negative accepted: '+name;neg.append(dict(name=name,rejected=True,output=r.stdout+r.stderr,sha256=sha(p)))
 baseline=args.stage/'baseline/sources/src/SalonService.cs';r=compile_run([baseline if x==service else x for x in sources],'frozen_0289');assert r.returncode!=0,'Frozen0.28.9 admitted impossible customers undetected';neg.append(dict(name='frozen_0_28_9_admission',rejected=True,output=r.stdout+r.stderr,sha256=sha(baseline)))
 report=dict(status='PASS',checks=int(re.search(r'(\d+) salon',output)[1]),output=output,negative_controls=neg,inputs={str(p):sha(p)for p in sources+[market,behaviour,Path(__file__)]},native_game_executed=False,boundaries='Production SalonService and SalonRequest admission/queue/reservation/payment source compiled unchanged. Native queues, routes, worker scheduling and unrelated appearance controller are explicit doubles; autonomous interest equations are outside this narrow admission fixture.')
 (args.stage/'admission_eligibility_verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('0.28.10 admission PASS; bot/household mutations and frozen0.28.9 rejected')
if __name__=='__main__':main()
