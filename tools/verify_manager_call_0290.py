"""Exercise exact native Phone.Call subclass with explicit callback/phone doubles."""
from pathlib import Path
import argparse,hashlib,json,subprocess
B=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 p=argparse.ArgumentParser();p.add_argument('--stage',type=Path,default=Path('D:/TS3_Modding_Build/OFB/manager_0_29_0'));a=p.parse_args();out=a.stage/'call_tests';out.mkdir(exist_ok=True)
 source=B/'modules/shared/employees/BusinessManagers.cs';boundary=B/'tests/ManagerCallBoundary.cs';test=B/'tests/ManagerCallTests.cs';native=a.stage/'research/native_phone/Phone.cs'
 original=source.read_text(encoding='utf8');start=original.index('    public sealed class BusinessManagerCall:');code=original[start:original.index('\n#endif',start)]
 host='using System;using Sims3.Gameplay;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.Actors;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{'+code+'}'
 def run(name,text):
  cs=out/(name+'.cs');cs.write_text(text,encoding='utf8');exe=out/(name+'.exe');r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(cs),str(boundary),str(test)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True)
 r=run('call',host);print(r.stdout+r.stderr);assert r.returncode==0
 controls=[]
 for name,before,after in [('commit_on_queue','return actor.InteractionQueue.Add(instance);','BusinessManagers.CheckIn(actor,business);return actor.InteractionQueue.Add(instance);'),('cancel_commits','Completed=Live&&Bootstrap.Now-started>=minutes&&!Actor.HasExitReason(ExitReason.Default&~ExitReason.StageComplete);','Completed=Live;'),('world_guard_lost','Generation==Bootstrap.Generation&&',''),('manager_guard_lost','BusinessManagers.HasAssignedManager(Business)&&','')]:
  assert before in host,name;result=run(name,host.replace(before,after));assert result.returncode!=0,name;controls.append(dict(name=name,rejected=True,output=result.stdout+result.stderr))
 # Pin the native parent contract used by the subclass (read-only decompilation).
 text=native.read_text(encoding='utf8');assert 'public abstract class Call : Interaction<Sim, Phone>' in text
 call=text[text.index('public abstract class Call :'):text.index('protected sealed class CallChat :')]
 assert call.index('OnCallFinished();')<call.index('Target.ReplaceHandset(Actor, mCurrentStateMachine);')<call.index('OnPhoneFinished();')
 assert 'protected override bool RunFromInventory()' in call and 'return Run();' in call and 'public override void Cleanup()' in call
 report=dict(status='PASS',version='0.29.0',output=r.stdout,negative_controls=controls,inputs={str(q):sha(q)for q in [source,boundary,test,native,B/'local_refs/Sims3GameplayObjects.dll',Path(__file__)]},native_game_executed=False,boundaries='Exact BusinessManagerCall class; explicit doubles of inherited Phone.Call callbacks, queue, phone, time and manager collaborator. Native parent decompilation verifies callbacks/cleanup contract; routing, handset animation, native stage rendering and actual engine execution are not tested.')
 (a.stage/'manager_call_verification.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8');print('manager phone call PASS; four negative controls rejected')
if __name__=='__main__':main()
