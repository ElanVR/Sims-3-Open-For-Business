"""Production eligibility plus native B -> A re-test, with rejected 0.33.2 replay."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/social_sync_0_33_3');T=O/'tests';CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def method(s,name):
 a=s.index(name);z=s.index('{',a)+1;d=1
 while d:d+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
def run(args):
 r=subprocess.run(list(map(str,args)),cwd=B,capture_output=True,text=True,encoding='utf8',errors='replace');assert r.returncode==0,r.stdout+r.stderr;return r.stdout
def host(definition):
 social=(B/'src/BusinessSocial.cs').read_text(encoding='utf8');retail=(B/'src/RetailConsideration.cs').read_text(encoding='utf8');ticket=(B/'src/TicketBrowsing.cs').read_text(encoding='utf8');native=(B/'build/SocialInteractionB_native.cs').read_text(encoding='utf8')
 test=method(native,'\tpublic override bool Test()').replace('_ = LinkedInteractionInstance.InstanceActor.CurrentInteraction;','object ignored = LinkedInteractionInstance.Actor.CurrentInteraction;').replace('_ = LinkedInteractionInstance;','ignored = LinkedInteractionInstance;')
 text='using System;using System.Collections.Generic;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;using Sims3.UI;namespace Elanvr.OpenForBusiness{public partial class BusinessSocial{'+method(social,'        private bool OwnsOffer(')+'public partial class Definition{'+method(definition,'            protected override bool Test(')+'}}public static partial class RetailConsideration{'+method(retail,'  private sealed class State')+method(retail,'  private static bool Live(')+method(retail,'  public static bool Considering(')+method(retail,'  public static void BeginSales(')+method(retail,'  public static bool OwnsSales(')+'private static void Trace(State s,string p){}'+'}public static partial class TicketBrowsing{'+method(ticket,'  public static bool OwnsSales(')+'}}namespace Sims3.Gameplay.Socializing{public partial class SocialInteractionB{'+test+'}}'
 return text
def main():
 T.mkdir(parents=True,exist_ok=True);legacy=(B/'tools/verify_perks_bags_0332.py').read_text(encoding='utf8').replace('D:/TS3_Modding_Build/OFB/perks_bags_0_33_2',str(O).replace('\\','/'));scope={'__name__':'legacy_boundary','__file__':str(B/'tools/verify_perks_bags_0332.py')};exec(compile(legacy,str(B/'tools/verify_perks_bags_0332.py'),'exec'),scope);print(scope['flow']());perkcopy=T/'PerksRuntimeBoundary0333.cs';perkcopy.write_text((B/'tests/PerksRuntimeTests0330.cs').read_text(encoding='utf8').replace('public class CustomerBrain{public int BargainPrice;}','public class CustomerBrain{public bool NeedsHelp;public int BargainPrice;}'),encoding='utf8');perks=(B/'tests/run_perks_runtime_0330.py').read_text(encoding='utf8').replace('D:/TS3_Modding_Build/OFB/perks_0_33_0/tests/runtime',str(T/'perks_runtime').replace('\\','/')).replace(']+[definition]',']+[definition];sources=[perkcopy if p==B/"tests/PerksRuntimeTests0330.cs" else p for p in sources]');exec(compile(perks,str(B/'tests/run_perks_runtime_0330.py'),'exec'),{'__name__':'__main__','__file__':str(B/'tests/run_perks_runtime_0330.py'),'perkcopy':perkcopy});source=(B/'src/BusinessSocial.cs').read_text(encoding='utf8');outputs={}
 for name,definition in [('production',source),('rejected_0332',(O/'baseline/src/BusinessSocial.cs').read_text(encoding='utf8'))]:
  path=T/(name+'.cs');path.write_text(host(definition),encoding='utf8');exe=T/(name+'.exe');run([CSC,'/nologo','/out:'+str(exe),B/'tests/SalesRetestTests0333.cs',path]);r=subprocess.run([str(exe)],capture_output=True,text=True);outputs[name]=dict(exit_code=r.returncode,stdout=r.stdout,stderr=r.stderr)
  assert (r.returncode==0)==(name=='production'),outputs[name]
 # Pin the native causal chain rather than assuming base.Run is opaque.
 queue=(B/'research/customer_audit/NativeInteractionQueue.cs').read_text(encoding='utf8');cleanup=method(queue,'\t\tprivate void CleanupInteraction(');assert 'linkedInteractionInstance' in cleanup and 'CancelInteraction(linkedInteractionInstance, succeeded)'in cleanup
 counts=[]
 for p in (O/'session').glob('OFBDebug*.audit.json'):
  d=json.loads(p.read_text());counts.extend(e for e in d['events']if 'BusinessSocial incomplete:'in e['text'])
 assert len(counts)==4 and all('actorExit=CanceledByScript'in e['text']for e in counts)
 manifest=json.loads((B/'build/compile_manifest.json').read_text());old=json.loads((O/'baseline/compile_manifest.json').read_text());changed=[p for p,h in manifest['sources'].items()if old['sources'][p]!=h];assert {Path(p).stem for p in changed}=={'BusinessSocial','TicketBrowsing','Bootstrap'}
 report=dict(status='PASS',runs=outputs,observed_failures=counts,changed_sources=changed,native_game_executed=False,scope='real production eligibility/reservation and native receiver linked Test; native routes/animation simulated',sources={str(p):sha(p)for p in [B/'src/BusinessSocial.cs',B/'src/RetailConsideration.cs',B/'src/TicketBrowsing.cs',B/'build/SocialInteractionB_native.cs',B/'research/customer_audit/NativeInteractionQueue.cs',B/'tests/SalesRetestTests0333.cs']})
 (T/'retest_verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(outputs['production']['stdout']);print('Rejected 0.33.2 reproduces failed linked re-test:',outputs['rejected_0332']['stderr'].splitlines()[0]);(T/'focused_verification.json').write_text(json.dumps(dict(status='PASS',reports={str(p):sha(p)for p in [T/'retest_verification.json',T/'flow.json',T/'perks_runtime/verification.json']},native_game_executed=False),indent=2))
if __name__=='__main__':main()
