"""Replay production social handoff/bag policies and retain the real-session audit."""
from pathlib import Path
import sys,json,hashlib,subprocess,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
O=Path('D:/TS3_Modding_Build/OFB/perks_bags_0_33_2');T=O/'tests';CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2,ensure_ascii=False),encoding='utf8')
def method(s,name):
 a=s.index(name);i=s.index('{',a)+1;depth=1
 while depth:depth+=(s[i]=='{')-(s[i]=='}');i+=1
 return s[a:i]
def run(args,env=None):
 r=subprocess.run(list(map(str,args)),cwd=B,env=env,capture_output=True,text=True,encoding='utf8',errors='replace');assert r.returncode==0,(r.stdout,r.stderr);return r.stdout
def flow():
 source=(B/'tests/run_tests.py').read_text(encoding='utf8');source=source.replace('reports=[]','cases=[p for p in cases if p[0] in ("ShoppingBagPostureTests","BusinessSocialFlowTests")]\nreports=[]',1);source=source[:source.index("p=subprocess.run([sys.executable,str(BASE/'tests/verify_native_sacs_request_contract.py')")]
 path=T/'selected_runner.py';path.write_text('import sys\nsys.path[:0]='+repr([str(B/'tests'),str(B/'tools')])+'\n'+source.replace('BASE=Path(__file__).resolve().parents[1]','BASE=Path('+repr(str(B))+')'),encoding='utf8')
 env=dict(os.environ);env.update(PYTHONPATH=os.pathsep.join([str(B/'tests/localization_bootstrap'),str(B/'tests'),str(B/'tools')]),OFB_LOCALIZATION_TEST_BOUNDARY='1');output=run([sys.executable,path],env)
 # The production receiver creation must not cancel under the native lock.
 social=(B/'src/BusinessSocial.cs').read_text(encoding='utf8');create=method(social,'        protected override SocialInteractionB CreateSocialB');assert 'CancelInteraction'not in create
 native=(B/'build/SocialInteraction_native.cs').read_text(encoding='utf8');begin=method(native,'\tpublic bool BeginSocialInteraction(InteractionDefinition socialToPushToTarget, bool pairedSocial, float separationDist');assert begin.index('if (actor.HasExitReason())')<begin.index('OnBeginSocialInteractionDone()')
 assert 'mPartner==null' in method(social,'        protected override bool OnBeginSocialInteractionDone')
 assert social.index('if(!PrepareCustomer())return false;')<social.index('bool result=base.Run();')
 # Execute a deliberately broken preflight: the same harness must detect
 # that the old action never yielded, before the native receiver is created.
 host=(B/'build/BusinessSocialFlowHost.cs').read_text(encoding='utf8');needle='previous.Add(action);Target.InteractionQueue.CancelInteraction(action,false);';assert needle in host
 mutant=T/'NoYield.cs';mutant.write_text(host.replace(needle,'previous.Add(action);'),encoding='utf8');binary=T/'NoYield.exe'
 run([CSC,'/nologo','/out:'+str(binary),B/'tests/BusinessSocialFlowTests.cs',mutant,B/'tests/RetailLegacyBoundary0301.cs',B/'src/OFBLocalization.cs',B/'tests/LocalizationLegacyNativeBoundary0300.cs'])
 rejected=subprocess.run([str(binary)],capture_output=True,text=True);assert rejected.returncode!=0
 dump(T/'flow.json',dict(status='PASS',output=output,negative_control='missing_preflight_yield_rejected',native_begin_callback_can_follow_failed_route=True,native_game_executed=False));return output
def cleanup():
 source=(B/'src/CustomerBasket.cs').read_text(encoding='utf8');body=method(source,'  public static void ExitCarry(')+method(source,'  public static void ReleaseDriver(');live=method(source,'  private static bool Live(Definition d,VisitData v,BusinessSession s)')
 host=T/'Cleanup.cs';host.write_text('using System;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{public static class CustomerBasket{'+body+'}public static class AbandonProbe{'+live.replace('private static bool','public static bool')+'}}',encoding='utf8')
 tests=B/'tests/BagCleanupTests0332.cs';exe=T/'Cleanup.exe';run([CSC,'/nologo','/out:'+str(exe),tests,host]);output=run([exe]);neg=[]
 for name,old,new in [('stale_receipt','&&v.Receipt==d.Receipt',''),('unconditional_drop','&&CustomerBehaviour.Brain(v).Abandoning',''),('unsafe_exit','try{ReleaseDriver(sim,owned);}','try{if(driver!=null)driver.RequestState("x","Exit");ReleaseDriver(sim,owned);}')]:
  text=host.read_text(encoding='utf8');assert old in text;mutant=T/(name+'.cs');mutant.write_text(text.replace(old,new),encoding='utf8');binary=T/(name+'.exe');run([CSC,'/nologo','/out:'+str(binary),tests,mutant]);r=subprocess.run([str(binary)],capture_output=True,text=True);assert r.returncode!=0,name;neg.append(name)
 assert 'if(!Live(def,visit,session))return false;'in source and source.count('if(!Live(def,visit,session)){CustomerBasket.DeferCarryRecovery')==2
 dump(T/'cleanup.json',dict(status='PASS',output=output,negative_controls=neg,native_game_executed=False));return output
def evidence():
 capture=load(O/'session/capture.json');assert all(sha(r['file'])==r['sha256']for r in capture)
 r=load(O/'session/summary.json');bags=load(O/'session/bags_audit.json');assert len(r['errors'])==1 and len([p for p in r['perk_events']if 'incomplete: Manipulate'in p['text']])==2
 assert len(bags['releases'])==8 and all('result=None: OK'in s for s in bags['releases'])and len({p['id']for p in bags['abandons']})==4 and all(p['waited']>50 for p in bags['abandons'])
 current=load(B/'build/compile_manifest.json')['sources'];old=load(O/'baseline/compile_manifest.json')['sources'];assert set(current)==set(old)and len(current)==206
 changed={Path(p).stem for p,h in current.items()if old[p]!=h};expected=set('Bootstrap BusinessSocial TicketBrowsing ShoppingBagPosture CustomerBasket BusinessUI BusinessPerkInteractions OFBDebug CheckoutDiagnostics CustomerBehaviour BusinessPerkRuntime CustomerAttention'.split());assert changed==expected,changed
 # No changes to motive costs, acceptance probabilities, loyalty, interest,
 # point capacity, XP, discounts or patience rules are hidden in this repair.
 for name in ['BusinessModel','CustomerSalesRules','CustomerRules','BusinessInfluence','CustomerQueueRules','RegisterRules','Transaction','CheckoutResult']:assert sha(B/'src'/(name+'.cs'))==sha(O/'baseline/src'/(name+'.cs')),name
 source=(B/'src/CustomerBehaviour.cs').read_text(encoding='utf8');prior=(O/'baseline/src/CustomerBehaviour.cs').read_text(encoding='utf8');trace=source[source.index('Bootstrap.Trace("BAG_QUEUE_EXPIRED;'):source.index('CustomerReview.Change(v,-150);',source.index('Bootstrap.Trace("BAG_QUEUE_EXPIRED;'))];assert source.replace(trace,'')==prior
 source=(B/'src/OFBDebug.cs').read_text(encoding='utf8');assert 'PERK_STATE; sim='in source and 'badgeBoostUntil='in source and 'influence='in source
 dump(T/'session_audit.json',dict(status='PASS',entries=r['entries'],incomplete_manipulations=2,legitimate_abandoning_customers=4,successful_checkouts=8,sole_error='ShoppingBag.ExitCarry during fitting',unobserved_perks='No evidence of other executions; previous log did not record purchases/point levels.',changed_sources=sorted(changed),native_game_executed=False))
def perks():
 script=(B/'tests/run_perks_runtime_0330.py').read_text(encoding='utf8').replace('D:/TS3_Modding_Build/OFB/perks_0_33_0/tests/runtime',str(T/'perks_runtime').replace('\\','/'))
 exec(compile(script,str(B/'tests/run_perks_runtime_0330.py'),'exec'),{'__name__':'__main__','__file__':str(B/'tests/run_perks_runtime_0330.py')})
 report=load(T/'perks_runtime/verification.json');assert report['status']=='PASS';print(report['output'])

def main():
 T.mkdir(parents=True,exist_ok=True);print(flow());print(cleanup());perks();evidence();reports=[T/(n+'.json')for n in ['flow','cleanup','session_audit']]+[T/'perks_runtime/verification.json'];dump(T/'focused_verification.json',dict(status='PASS',reports={str(p):sha(p)for p in reports},native_game_executed=False));print('PASS: production handoff, carry/abandonment guards, native source contract and captured session audit.')
if __name__=='__main__':main()
