"""Execute the real queued salon request against explicit native route/clock/UI boundaries."""
from pathlib import Path
import argparse,hashlib,json,subprocess,re
B=Path(__file__).resolve().parents[1]
CSC=Path('C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def member(path,label):
 s=path.read_text(encoding='utf8');start=s.index(label);end=s.index('{',start)+1;depth=1
 while depth:depth+=(s[end]=='{')-(s[end]=='}');end+=1
 return s[start:end]
def main():
 p=argparse.ArgumentParser();p.add_argument('--stage',type=Path,default=Path('D:/TS3_Modding_Build/OFB/salon_browse_0_28_9'));args=p.parse_args();out=args.stage/'local_browsing_tests';out.mkdir(parents=True,exist_ok=True)
 host=out/'SalonLocalProductionHost.cs';host.write_text('using System;using Sims3.Gameplay.Core;namespace Elanvr.OpenForBusiness{public static partial class Market{'+member(B/'src/Market.cs','public static bool PayService(VisitData v,string service,int loyalty,int price)')+'}public static partial class CustomerBehaviour{'+member(B/'modules/shared/customers/CustomerBehaviour.cs','public static bool ResumeShopping(')+'}}',encoding='utf8')
 paths=['modules/core/business/MixedBusinessRules.cs','modules/services/logic/SalonRules.cs','modules/services/logic/SalonTips.cs','modules/services/logic/SalonService.cs','modules/services/logic/SalonRequest.cs','modules/services/logic/SalonOffers.cs','modules/shared/customers/CustomerSalesRules.cs','modules/services/logic/SalonBrowsing.cs','modules/services/objects/salon_chair/scripts/SalonChair.cs','modules/shared/customers/CustomerRules.cs','modules/shared/customers/OriginalCustomerTuning.cs','src/Transaction.cs','tests/SalonLocalBrowsingBoundary.cs','tests/SalonLocalBrowsingTests.cs']
 session=B/'modules/core/business/BusinessSession.cs';session_text=session.read_text(encoding='utf8');condition=re.search(r'if\((HasPendingInteraction\(sim\)\|\|SalonOffers.Owns\(v\)\|\|now<v.NextAction)\)continue;',session_text);assert condition,'Situation pending guard missing'
 guard=out/'SalonSessionPendingProductionHost.cs';guard.write_text('namespace Elanvr.OpenForBusiness{public static class SalonSessionPendingProductionHost{private static bool HasPendingInteraction(Sims3.Gameplay.Actors.Sim sim){return false;}public static bool SkipCleanup(VisitData v,double now){var sim=v.Sim;return '+condition.group(1)+';}}}',encoding='utf8')
 sources=[B/x for x in paths]+[host,guard]
 def compile_run(items,name):
  exe=out/(name+'.exe');r=subprocess.run([str(CSC),'/nologo','/define:SALON_REQUEST_TESTS;SALON_BROWSE_TESTS;SALON_LOCAL_OFFERS_TESTS','/out:'+str(exe),*map(str,items)],capture_output=True,text=True)
  if r.returncode:raise RuntimeError(r.stdout+r.stderr)
  return subprocess.run([str(exe)],capture_output=True,text=True)
 offers_test=B/'tests/SalonLocalOffersTests.cs';offers_sources=[offers_test if x==B/'tests/SalonLocalBrowsingTests.cs'else x for x in sources]
 offers=compile_run(offers_sources,'SalonLocalOffersTests');print(offers.stdout,offers.stderr);assert offers.returncode==0,offers.stdout+offers.stderr
 result=compile_run(sources,'SalonLocalBrowsingTests');print(result.stdout,result.stderr);assert result.returncode==0,result.stdout+result.stderr
 negatives=[]
 request=B/'modules/services/logic/SalonRequest.cs';service=B/'modules/services/logic/SalonService.cs';raw=request.read_text(encoding='utf8')
 mutations=[('missing_route',request,'if(!Actor.RouteToObjectRadialRange(Target,2f,BrowseVisit!=null&&!SkipBrowsing?3f:5f)||!Current)return false;','if(!Current)return false;'),('missing_generation',request,'Generation==Bootstrap.Generation','true'),('missing_empty_counter',B/'modules/services/logic/SalonBrowsing.cs','if(brain.Interest<=0)brain.EmptyCycles++;',''),('missing_handoff_turn',request,'Handoff=true;','Handoff=false;'),('premature_interest',service,'return selected!=null&&SalonRequest.QueueBrowse(visit,selected);','if(selected!=null)SalonBrowsing.Ready(visit,selected);return selected!=null&&SalonRequest.QueueBrowse(visit,selected);')]
 for name,path,before,after in mutations:
  source=path.read_text(encoding='utf8');assert before in source,name
  modified=out/(name+'.cs');modified.write_text(source.replace(before,after),encoding='utf8');r=compile_run([modified if x==path else x for x in sources],name);assert r.returncode!=0,'Negative control passed: '+name
  negatives.append(dict(name=name,rejected=True,output=r.stdout+r.stderr,source_sha256=sha(modified)))
 baseline=args.stage/'baseline/sources/src/SalonService.cs'
 if baseline.exists():
  r=compile_run([baseline if x==service else x for x in sources],'baseline_0288');assert r.returncode!=0,'Frozen 0.28.8 service unexpectedly passed local browsing regression'
  negatives.append(dict(name='frozen_0_28_8_service',rejected=True,output=r.stdout+r.stderr,source_sha256=sha(baseline)))
 offer_negatives=[]
 for name,before,after in [('missing_yield','if(!SalonRequest.YieldToOffer(considering,Chair,this))return false;',';'),('clear_foreign_owner','if(OfferedVisit==null||OfferedVisit.NativeAction!=this)return;','if(OfferedVisit==null)return;'),('native_default_not_cancel_mask','ExitReason.UserCanceled|ExitReason.CanceledByScript|ExitReason.Canceled|ExitReason.InterruptionRequested|ExitReason.SynchronizationFailed|ExitReason.RouteFailed','ExitReason.Default')]:
  path=B/'modules/services/logic/SalonOffers.cs';raw=path.read_text(encoding='utf8');assert before in raw,name
  modified=out/(name+'.cs');modified.write_text(raw.replace(before,after),encoding='utf8');r=compile_run([modified if x==path else x for x in offers_sources],name);assert r.returncode!=0,'Negative accepted: '+name
  offer_negatives.append(dict(name=name,rejected=True,output=r.stdout+r.stderr,source_sha256=sha(modified)))
 guard_negative=out/'missing_session_guard.cs';guard_negative.write_text(guard.read_text(encoding='utf8').replace('SalonOffers.Owns(v)','false'),encoding='utf8');r=compile_run([guard_negative if x==guard else x for x in offers_sources],'missing_session_guard');assert r.returncode!=0,'Situation ownership guard negative accepted'
 offer_negatives.append(dict(name='missing_session_guard',rejected=True,output=r.stdout+r.stderr,source_sha256=sha(guard_negative)))
 negatives+=offer_negatives
 report=dict(status='PASS',output=result.stdout+offers.stdout,negative_controls=negatives,inputs={str(x):sha(x)for x in sources+[offers_test,session,Path(__file__)]},native_game_executed=False,boundaries='Real SalonService, SalonRequest, SalonBrowsing, shopping equations and service transaction compiled unchanged. Native queue execution, route outcome, timer, idle and UI are explicit doubles; no rendered TS3 behavior is asserted.')
 (args.stage/'local_browsing_verification.json').write_text(json.dumps(report,indent=2),encoding='utf8')
 print('0.28.9 local salon browsing PASS; route, generation, handoff and premature-interest negative controls rejected')
if __name__=='__main__':main()
