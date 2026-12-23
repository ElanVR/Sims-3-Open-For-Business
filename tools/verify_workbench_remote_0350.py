"""Execute the actual remote scene with cancellation, world and age boundaries."""
import subprocess,hashlib
from research_workbenches_0350 import B,O,dump
def main():
 out=O/'tests/remote';out.mkdir(parents=True,exist_ok=True);source=B/'modules/services/crafting/WorkbenchRemoteScene.cs';bounds=[B/'tests/WorkbenchRemote0350Boundary.cs',B/'tests/WorkbenchRemote0350Tests.cs'];csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 def run(paths,name):
  exe=out/(name+'.exe');r=subprocess.run([csc,'/nologo','/out:'+str(exe),*map(str,paths)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;return subprocess.run([str(exe)],capture_output=True,text=True,timeout=20)
 r=run([source]+bounds,'Remote');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);negative=[]
 for name,old,new in [('dangling_bridge','ClothingAnimationHandoff.Forget(actor,driver);',''),('missing_dispose','driver.Dispose();',''),('adult_for_child','actor.SimDescription.Child?"ElanvrOFB0350RemoteChild":"ElanvrOFB0350Remote"','"ElanvrOFB0350Remote"'),('foreign_world','generation==Bootstrap.Generation&&',''),('changed_interaction','actor.CurrentInteraction==action&&',''),('no_cleanup','remote.Destroy();',';'),('toddler_fallback','!actor.SimDescription.ChildOrAbove||','')]:
  s=source.read_text(encoding='utf8');assert s.count(old)==1,name;p=out/(name+'.cs');p.write_text(s.replace(old,new),encoding='utf8');r=run([p]+bounds,name);assert r.returncode!=0 and'FAIL:'in r.stdout+r.stderr,'Survived: '+name;negative.append(name)
 dump(O/'tests/remote_verification.json',dict(status='PASS',result=result,negative_controls=negative,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in[source]+bounds},native_game_executed=False,scope='Actual production age selection, ownership, cancellation and cleanup; native SACS/prop factories/handoffs simulated. No native render proof.'))
 print('Remote negative controls rejected:',len(negative))
if __name__=='__main__':main()
