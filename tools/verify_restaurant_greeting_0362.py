"""Execute production greeting dispatch/lifecycle with the native social boundary explicit."""
from pathlib import Path
import hashlib,json,subprocess
B=Path(__file__).resolve().parents[1];S=Path('D:/TS3_Modding_Build/OFB/restaurant_rebuild_0_36_2/handshake_tests');S.mkdir(parents=True,exist_ok=True)
def member(text,name):
 a=text.index(name);p=text.index('{',a)+1;depth=1
 while depth:depth+=(text[p]=='{')-(text[p]=='}');p+=1
 return text[a:p]
def main():
 p=B/'src/RestaurantPeers.cs';source=p.read_text(encoding='utf8');old=(S.parent/'handshake_baseline/modules/restaurant/logic/RestaurantPeers.cs').read_text(encoding='utf8')
 greeting=member(source,' public sealed class RestaurantGreeting:')
 dispatch=member(source,'  private static bool Dispatch(').replace('private static bool','public static bool',1)
 fixture=(B/'tests/RestaurantGreetingTests0362.cs').read_text(encoding='utf8')
 prefix='using System;using System.Collections.Generic;using Sims3.Gameplay;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Socializing;using Sims3.SimIFace;'
 host='namespace Elanvr.OpenForBusiness{'+prefix+greeting+'public static partial class RestaurantPeers{'+dispatch+'}}'
 def run(name,production,expect):
  f=S/(name+'.cs');f.write_text(fixture+'\n'+production,encoding='utf8');exe=S/(name+'.exe')
  r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(f)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  r=subprocess.run([str(exe)],capture_output=True,text=True);assert (r.returncode==0)==expect,(name,r.stdout,r.stderr);return r.stdout
 out=run('Greeting',host,True);print(out)
 baseline=host.replace(dispatch,member(old,'  private static bool Dispatch(').replace('private static bool','public static bool',1))
 run('old_manual_peer_dispatch',baseline,False)
 run('stale_cycle_success',host.replace('c.Success=completed&&Current();','c.Success=completed;'),False)
 report=dict(status='PASS',output=out,rejected_controls=['exact_0.36.1_manual_peer_dispatch','success_after_cycle_invalidated'],production_sha256=hashlib.sha256(p.read_bytes()).hexdigest(),native_game_executed=False,native_boundary='OriginalBusinessSocial invokes engine routing/synchronization; this replay simulates that boundary, not world placement/render')
 (S/'report.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('Rejected exact previous dispatch and stale-cycle completion.')
if __name__=='__main__':main()
