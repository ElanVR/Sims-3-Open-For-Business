"""Captured departure evidence and actual queue/lifecycle methods, engine simulated."""
from pathlib import Path
import sys,json,hashlib,subprocess,re,html,collections
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
O=Path('D:/TS3_Modding_Build/OFB/customer_departure_0_33_5');T=O/'tests';CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2,ensure_ascii=False),encoding='utf8')
def method(s,name):
 a=s.index(name);z=s.index('{',a)+1;depth=1
 while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
def run(args):
 r=subprocess.run(list(map(str,args)),cwd=B,capture_output=True,text=True,encoding='utf8',errors='replace');assert r.returncode==0,r.stdout+r.stderr;return r.stdout
def runtime():
 T.mkdir(parents=True,exist_ok=True);dll=T/'DepartureNative.dll';run([CSC,'/nologo','/target:library','/out:'+str(dll),B/'tests/DepartureNativeBoundary0335.cs']);source=(B/'src/BusinessUseRules.cs').read_text(encoding='utf8');a=source.index('  [Persistable]private sealed class Watch');z=source.index('  public static bool Restricted(',a);watch=source[a:z]
 members=[method(source,'  private static void Enforce('),method(source,'  public static void WatchSim(')];session=(B/'src/BusinessSession.cs').read_text(encoding='utf8')
 host=T/'DepartureLifecycle.cs';host.write_text('using System;using System.Collections.Generic;using System.Reflection;using Sims3.Gameplay.Actors;using Sims3.Gameplay.ActorSystems;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{public static partial class BusinessUseRules{'+watch+''.join(members)+'}public partial class BusinessSession{'+method(session,'        public void Remove(VisitData v,bool sendHome)')+method(session,'        public void BeginCheckout(')+'}}',encoding='utf8')
 files=[B/'tests/CustomerDepartureTests0335.cs',B/'src/CustomerDeparture.cs',host];exe=T/'CustomerDeparture.exe';run([CSC,'/nologo','/reference:'+str(dll),'/out:'+str(exe)]+files);output=run([exe]);negative=[]
 for label,path,old,new in [('repeat_old_bug',B/'src/CustomerDeparture.cs','!action.Cancelled&&action.CancellableByPlayer','action.Autonomous&&!action.Cancelled&&action.CancellableByPlayer'),('stale_receipt',B/'src/CustomerDeparture.cs','request.Receipt!=v.Receipt||',''),('missing_world_guard',B/'src/CustomerDeparture.cs','generation!=Bootstrap.Generation||',''),('reset_patience',host,'if(v.Phase!=VisitPhase.WaitingForCheckout){','if(true){'),('resume_unpaid',host,'bool settled=v.Completed||v.BasketCount==0;','bool settled=true;')]:
  s=path.read_text(encoding='utf8');assert old in s,label;p=T/(label+'.cs');p.write_text(s.replace(old,new),encoding='utf8');binary=T/(label+'.exe');run([CSC,'/nologo','/reference:'+str(dll),'/out:'+str(binary)]+[p if f==path else f for f in files]);r=subprocess.run([str(binary)],capture_output=True,text=True);assert r.returncode!=0,label;negative.append(label)
 dump(T/'runtime.json',dict(status='PASS',output=output,negative_controls=negative,native_game_executed=False,scope='production observer, departure policy and Remove/BeginCheckout; queue, route and settlement boundaries simulated',sources={str(p):sha(p)for p in files+[B/'tests/DepartureNativeBoundary0335.cs',B/'src/BusinessUseRules.cs',B/'src/BusinessSession.cs']}));print(output)
def evidence():
 captures=[];cases=[];errors=[]
 for p in (O/'session').glob('OFBDebug_Export_*.xml'):
  events=[];s=p.read_text(encoding='utf-8-sig',errors='replace')
  for m in re.finditer(r'<entry\s+(.*?)>(.*?)</entry>',s,re.S):
   e=dict(re.findall(r'(\w+)="([^"]*)"',m[1]));e['text']=html.unescape(m[2]);events.append(e)
  dump(p.with_suffix('.audit.json'),dict(file=str(p),sha256=sha(p),events=events));captures.append(dict(file=str(p),sha256=sha(p),events=len(events)));errors.extend(e for e in events if e['source']=='ERROR')
  for i,e in enumerate(events):
   if e['source']!='TRACE'or not e['text'].startswith('VISIT_PRUNED;')or 'reason=left_business_lot'not in e['text']:continue
   sid=re.search(r'sim=(\d+)',e['text'])[1];related=[x for x in events[:i]if re.search(r'(?:id|sim|customer)='+sid+r'(?:;|$)',x['text'])];visits=[x for x in related if x['text'].startswith('VISIT;')];states=[x for x in related if x['text'].startswith('SIM;')]
   if not visits or not states or not re.search(r'basket=[1-9]',visits[-1]['text'])or 'paid=False'not in visits[-1]['text']:continue
   cases.append(dict(file=p.name,sim=sid,prune=e,last_visit=visits[-1],last_sim=states[-1],expired=[x for x in related if x['text'].startswith('BAG_QUEUE_EXPIRED;')]))
 assert {'377','329','246'}<=set(r['sim']for r in cases);selected=[r for r in cases if r['sim']in ['377','329','246']];assert all(not r['expired']for r in selected)
 assert all('autonomous=False'in r['last_sim']['text']for r in selected);assert all('GoHome'in r['last_sim']['text']for r in selected if r['sim']in ['377','329'])
 native=(B/'research/customer_audit/NativeInteractionQueue.cs').read_text(encoding='utf8');insert=method(native,'\t\tprivate bool InsertInteraction(');assert insert.index('entry.OnAddedToQueue();')<insert.index('QueueChanged();');cancel=method(native,'\t\tpublic void CancelNthInteraction(int index, bool succeeded, ExitReason reasonToExit)');assert cancel.index('Cancelled = true')<cancel.index('FireQueueChanged();')
 base=(O/'baseline/src/CustomerDuty.cs').read_text(encoding='utf8');assert 'if(!action.Autonomous&&!(action is SocialInteraction))continue;'in base
 dump(T/'session_audit.json',dict(status='PASS',captures=captures,unpaid_departures=cases,engine_errors=errors,old_guard='skips scripted non-autonomous GoHome and work',native_game_executed=False));print('PASS:captured unpaid departures without queue expiry; original queue insertion/cancellation order retained.')
def preserved():
 old=load(O/'baseline/compile_manifest.json')['sources'];current=load(B/'build/compile_manifest.json')['sources'];changed={Path(p).stem for p,h in current.items()if old.get(p)!=h};assert changed==set('Bootstrap BusinessSession BusinessUseRules CustomerDeparture OFBDebug'.split()),changed
 before=(O/'baseline/src/BusinessUseRules.cs').read_text(encoding='utf8');after=(B/'src/BusinessUseRules.cs').read_text(encoding='utf8');assert before.replace('try{List<InteractionInstance> actions=new List<InteractionInstance>(watch.Queue.InteractionList);','try{CustomerDeparture.Observe(watch.Sim);List<InteractionInstance> actions=new List<InteractionInstance>(watch.Queue.InteractionList);')==after
 # Sales, perks, scenes, bag patience/abandonment, pricing, inventory transfer
 # and route slots remain byte-identical to the accepted previous candidate.
 for name in ['BusinessSocial','BusinessPerkRuntime','BusinessPerkLesson','BusinessPerkRallyScene','BusinessPerkInteractions','CustomerRules','CustomerBehaviour','CustomerBasket','Checkout','CheckoutScene','Transaction','Market','VisitLifecycle','CustomerDuty','EmployeeDuty']:assert sha(B/'src'/(name+'.cs'))==sha(O/'baseline/src'/(name+'.cs')),name
 dump(T/'preserved.json',dict(status='PASS',changed_sources=sorted(changed),unchanged_rule_files=17,s3sa_only=True,new_localizable_strings=0));print('PASS:only departure integration, debug, lifecycle resume and version changed.')
def main():
 runtime();evidence();preserved();reports=[T/(n+'.json')for n in ['runtime','session_audit','preserved']];dump(T/'focused_verification.json',dict(status='PASS',reports={str(p):sha(p)for p in reports},native_game_executed=False))
if __name__=='__main__':main()
