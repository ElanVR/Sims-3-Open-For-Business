"""Actual customer help methods; native game calls explicitly doubled."""
from pathlib import Path
import hashlib,json,subprocess,sys
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/retail_consideration_0_30_1')
O.mkdir(parents=True,exist_ok=True)
p=B/'modules/shared/customers/CustomerBehaviour.cs'
s=p.read_text(encoding='utf8')
def member(label):
 a=s.index(label);z=s.index('{',a)+1;depth=1
 while depth:
  depth+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
headers='using System;using System.Collections.Generic;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.ActorSystems;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.Gameplay.Utilities;using Sims3.SimIFace;'
host=headers+'namespace Elanvr.OpenForBusiness{public static partial class CustomerBehaviour{'+member('public static bool HelpReady(')+member('public static ulong HelpDesired(')+member('public static bool QueueHelp(')+'}'+member('public sealed class WaitForHelp:')+'}'
# Regression check at the dispatch boundary: the route-only choice cannot initialize interest.
think=member('public static void Think(')
branch=think[think.index('if(choice==ShoppingChoice.AskForHelp)'):think.index('InteractionInstance action=')]
assert 'Interest(v,selected' not in branch and 'QueueHelp(session,v)' in branch
assert think.index('ShoppingChoice choice=') < think.index('if(available.Count==0)')
assert 'if(choice==ShoppingChoice.AskForHelp)' in think[think.index('if(available.Count==0)'):think.index('CustomerReview.BeginActivity(v);',think.index('if(available.Count==0)'))]
assert 'brain.WantsToLeave=true' not in member('public sealed class WaitForHelp:')
source=O/'RetailHelpProduction0301.cs';source.write_text(host,encoding='utf8')
exe=O/'RetailHelpTests0301.exe'
args=[r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/out:'+str(exe),str(source),str(B/'tests/RetailHelpTests0301.cs')]
r=subprocess.run(args,capture_output=True,text=True)
if r.returncode:print(r.stdout,r.stderr)
else:r=subprocess.run([str(exe)],capture_output=True,text=True);print(r.stdout,r.stderr)
negatives=[]
if not r.returncode:
 for name,old,new in [('ready_before_route','if(!Actor.RouteToObjectRadialRange(Target,2,5)){','Ready=true;if(!Actor.RouteToObjectRadialRange(Target,2,5)){'),('early_buy_interest','Ready=true;if(brain.HelpStarted<0)','brain.Interest=50;Ready=true;if(brain.HelpStarted<0)'),('forced_departure','CustomerReview.Change(visit,-50);brain.NeedsHelp=false;','CustomerReview.Change(visit,-50);brain.WantsToLeave=true;brain.NeedsHelp=false;'),('claimed_product_use','StandardEntry(false);','StandardEntry(true);')]:
  assert old in host
  mutant=O/('RetailHelpMutation_'+name+'.cs');mutant.write_text(host.replace(old,new,1),encoding='utf8')
  mutant_exe=O/('RetailHelpMutation_'+name+'.exe')
  c=subprocess.run([args[0],'/nologo','/out:'+str(mutant_exe),str(mutant),str(B/'tests/RetailHelpTests0301.cs')],capture_output=True,text=True)
  assert not c.returncode,c.stdout+c.stderr
  m=subprocess.run([str(mutant_exe)],capture_output=True,text=True)
  assert m.returncode!=0,'negative control escaped: '+name
  negatives.append({'name':name,'detected':True,'rejected':True,'exit_code':m.returncode})
 print(str(len(negatives))+' negative controls detected')
report={'status':'PASS' if r.returncode==0 else 'FAIL','version':'0.30.1','inputs':{str(q):hashlib.sha256(q.read_bytes()).hexdigest()for q in [p,B/'tests/RetailHelpTests0301.cs',Path(__file__)]},'exit_code':r.returncode,'output':r.stdout,'stderr':r.stderr,'source_sha256':hashlib.sha256(p.read_bytes()).hexdigest(),'test_sha256':hashlib.sha256((B/'tests/RetailHelpTests0301.cs').read_bytes()).hexdigest(),'negative_controls':negatives,'actual_production_methods':['WaitForHelp','CustomerBehaviour.HelpReady','CustomerBehaviour.QueueHelp'],'native_game_executed':False,'limitations':['Native routing, idle reactions and clock use explicit doubles; no visual fidelity claim.']}
(O/'retail_help_verification.json').write_text(json.dumps(report,indent=2),encoding='utf8')
sys.exit(r.returncode)
