"""Exercise production yield permissions/idles and TS3's actual push dispatch.

The extracted native algorithm is unchanged except C# 3.5 syntax lowering.
Queue execution, paths, positions and clock remain explicit engine doubles.
"""
from pathlib import Path
import hashlib,json,re,subprocess,sys
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/employee_yield_0_30_15')
T=O/'tests';CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def method(s,label):
 start=s.index(label);end=s.index('{',start)+1;depth=1
 while depth:
  depth+=(s[end]=='{')-(s[end]=='}');end+=1
 return s[start:end]
def source(name):return (B/'src'/f'{name}.cs').read_text(encoding='utf8')
def generate():
 T.mkdir(exist_ok=True,parents=True)
 native_path=O/'research/native_systems/Sims3.Gameplay.ObjectComponents/RoutingComponent.cs'
 n=native_path.read_text(encoding='utf-8-sig')
 native='\n'.join(method(n,label)for label in ['public static InteractionInstance GetPushRelevantInteractionForSim','public static bool PushSimsStatic(Sim actor, List<Sim> sims, float minPushAwayDist, float maxPushAwayDist, bool allowPushOutOfConversation, bool waitForPushes, InteractionPriority priority, bool bForceAllowPushOutOfInteraction)','public static bool IsSimPushable','public static void RemoveNonPushableSims'])
 native=native.replace('actor?.LoopIdle();','if(actor!=null)actor.LoopIdle();')
 native=native.replace('if (bePushedCanCancelResult == BePushedCanCancelResult.Disallow || !(SimRoutingComponent.BePushed.Singleton.CreateInstance(item, item, priority, isAutonomous: false, cancellableByPlayer: false) is SimRoutingComponent.BePushed bePushed2))','SimRoutingComponent.BePushed bePushed2;\nif (bePushedCanCancelResult == BePushedCanCancelResult.Disallow || (bePushed2 = SimRoutingComponent.BePushed.Singleton.CreateInstance(item, item, priority, isAutonomous: false, cancellableByPlayer: false) as SimRoutingComponent.BePushed)==null)')
 native=re.sub(r'\b(?:isAutonomous|cancellableByPlayer):\s*','',native)
 native='using System;using System.Collections.Generic;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Interfaces;using Sims3.Gameplay.Routing;using Sims3.SimIFace;using Sims3.Gameplay;namespace Sims3.Gameplay.ObjectComponents{public static class RoutingComponent{'+native+'}}'
 (T/'NativePush.cs').write_text(native,encoding='utf8')
 fragments=[]
 for name in ['RestaurantHostDuty','RestaurantChefDuty']:
  s=source(name);fragments.append('public class '+name+':InteractionInstance,IBePushedCanCancel{public bool Ready=true,Active=true,Working=true,Released;'+method(s,'public BePushedCanCancelResult CanBePushedCancel')+method(s,'private void Idle(')+'public void Poll(){Idle(null,null);}}')
 s=source('Interactions');fragments.append('public class WorkRegister:InteractionInstance,IBePushedCanCancel{public bool Ready=true;public BusinessRegister Register;public static bool CanWork(Sim s,BusinessData b){return b!=null&&b.Open&&b.Assigned;}'+method(s,'private bool CanYieldRegister()')+method(s,'public BePushedCanCancelResult CanBePushedCancel')+method(s,'private void DutyLoop(')+'public void Poll(){DutyLoop(null,null);}}')
 s=source('SalonWork');fragments.append('public class SalonWork:InteractionInstance,IBePushedCanCancel{public bool mReady=true,mYielded,Active=true;private int mGeneration=Bootstrap.Generation;private void YieldTo(SalonCycle c){mYielded=true;mReady=false;Actor.AddExitReason(ExitReason.StageComplete);}'+method(s,'private bool CanYieldWork()')+method(s,'public BePushedCanCancelResult CanBePushedCancel')+method(s,'private void Idle(')+'public void Poll(){Idle(null,null);}}')
 s=source('RestaurantNative');s=s[s.index('public sealed class RestaurantNativeAction'):];fragments.append('public class RestaurantNativeAction:InteractionInstance,IBePushedCanCancel{public bool Current=true;public ActionData Data=new ActionData();'+method(s,'public BePushedCanCancelResult CanBePushedCancel')+'}')
 s=source('RestaurantReception');fragments.append('public static class RestaurantReception{public delegate bool Validator();'+method(s,'public static bool Escort(')+'}')
 header='using System;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Interfaces;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{'
 (T/'DutyMethods.cs').write_text(header+'\n'.join(fragments)+'}',encoding='utf8')
 return native_path
def main():
 native=generate();paths=[B/'src/EmployeeRouting.cs',B/'src/EmployeeDuty.cs',T/'NativePush.cs',T/'DutyMethods.cs',B/'tests/EmployeeYieldTests0315.cs']
 def run(name,overrides=None):
  files=[]
  for p in paths:
   s=(overrides or {}).get(p)
   if s is not None:
    f=T/(name+'_'+p.name);f.write_text(s,encoding='utf8');files.append(f)
   else:files.append(p)
  exe=T/(name+'.exe');r=subprocess.run([CSC,'/nologo','/out:'+str(exe),*map(str,files)],capture_output=True,text=True)
  assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True)
 good=run('current');assert good.returncode==0,good.stdout+good.stderr;print(good.stdout)
 negatives=[]
 mutations={
  'higher_priority_only':{B/'src/EmployeeRouting.cs':source('EmployeeRouting').replace('return BePushedCanCancelResult.Allow;','return BePushedCanCancelResult.AllowForHigherPriority;')},
  'cancel_native_push':{B/'src/EmployeeDuty.cs':source('EmployeeDuty').replace('||EmployeeRouting.IsYield(i)','')},
  'host_keeps_waiting':{T/'DutyMethods.cs':(T/'DutyMethods.cs').read_text(encoding='utf8').replace(method(source('RestaurantReception'),'public static bool Escort('),method(Path('D:/TS3_Modding_Build/OFB/ticket_price_0_30_14/sources/src/RestaurantReception.cs').read_text(encoding='utf8'),'public static bool Escort('))},
  'resume_over_player_order':{B/'src/EmployeeRouting.cs':source('EmployeeRouting').replace('queued.Count!=0||','')},
 }
 for name,overrides in mutations.items():
  r=run(name,overrides);assert r.returncode!=0,'Negative accepted: '+name;negatives.append(dict(name=name,rejected=True,output=r.stdout+r.stderr))
 production=[B/'src'/f'{name}.cs'for name in ['EmployeeRouting','EmployeeDuty','RestaurantHostDuty','RestaurantChefDuty','Interactions','SalonWork','RestaurantNative','RestaurantReception','RestaurantFlow','Bootstrap']]
 report=dict(status='PASS',output=good.stdout,negative_controls=negatives,native_game_executed=False,scope=__doc__,inputs={str(p):sha(p)for p in production+paths+[native,Path(__file__)]})
 (O/'yield_verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('Employee yield gate PASS; four negative controls rejected')
if __name__=='__main__':main()
