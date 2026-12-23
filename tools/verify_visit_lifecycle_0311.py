from pathlib import Path
import subprocess,json
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/stability_0_31_1');C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def member(s,name):
 a=s.index(name);z=s.index('{',a)+1;depth=1
 while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
def main():
 source=(B/'modules/core/business/BusinessSession.cs').read_text(encoding='utf8');p=O/'tests/VisitCleanupProduction.cs';p.write_text('using System;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Autonomy;namespace Elanvr.OpenForBusiness{public partial class BusinessSession{'+member(source,'private void QueueTravel(')+member(source,'public void Remove(VisitData v,bool sendHome)')+'}}',encoding='utf8');exe=O/'tests/VisitLifecycleTests.exe'
 files=[p,B/'modules/shared/customers/VisitLifecycle.cs',B/'tests/VisitLifecycleTests0311.cs']
 for args in[[C,'/nologo','/out:'+str(exe)]+list(map(str,files)),[str(exe)]]:
  r=subprocess.run(args,capture_output=True,text=True);print(r.stdout,r.stderr);assert r.returncode==0
 assert source.index('if(VisitLifecycle.Prune(this,v,false))continue;')<source.index('MixedBusiness.RecoverVisit(v);')
 recovery=member(source,'public void RecoverOnLoad(');assert recovery.index('VisitLifecycle.Prune(this,visit,true)')<recovery.index('if(visit.DiningParty!=null')
 (O/'tests/visit_lifecycle.json').write_text(json.dumps(dict(status='PASS',output=r.stdout,native_game_tested=False),indent=2),encoding='utf8')
if __name__=='__main__':main()
