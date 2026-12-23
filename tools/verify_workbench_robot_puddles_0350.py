"""Execute the actual puddle adapter; native index/route/animation simulated."""
import subprocess,hashlib
from research_workbenches_0350 import B,O,dump
def main():
 out=O/'tests/robot_puddles';out.mkdir(parents=True,exist_ok=True);source=B/'modules/services/crafting/WorkbenchRobotPuddles.cs';bounds=[B/'tests/WorkbenchRobotPuddles0350Boundary.cs',B/'tests/WorkbenchRobotPuddles0350Tests.cs'];csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 def run(paths,name):
  exe=out/(name+'.exe');r=subprocess.run([csc,'/nologo','/out:'+str(exe),*map(str,paths)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;return subprocess.run([str(exe)],capture_output=True,text=True,timeout=20)
 r=run([source]+bounds,'Puddles');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);negative=[]
 for name,old,new in [('no_target_reservation','Active.TryGetValue(key,out owner)&&owner.Generation==Bootstrap.Generation||',''),('wrong_floor','dock.Level==key.Location.mLevel&&',''),('ignores_sims','out blocker,false','out blocker,true'),('lost_revalidation','if(Valid(dock,lease.Key)){','if(true){'),('stale_room','lease.Key.Location.mLevel,World.GetRoomId(point),1.2f','lease.Key.Location.mLevel,lease.Key.Location.mRoom,1.2f'),('lost_ignore','attempted.Add(lease.Key);failures.Add(new Failure{Key=lease.Key,Generation=Bootstrap.Generation,Room=World.GetRoomId(point),Until=Bootstrap.Now+5});',';'),('missing_wear','if(live())WorkbenchRobotWear.AfterWork(dock);','')]:
  s=source.read_text(encoding='utf8');assert s.count(old)==1,name;p=out/(name+'.cs');p.write_text(s.replace(old,new),encoding='utf8');r=run([p]+bounds,name);assert r.returncode!=0 and'FAIL:'in r.stdout+r.stderr,'Survived: '+name;negative.append(name)
 dump(O/'tests/robot_puddles_verification.json',dict(status='PASS',result=result,negative_controls=negative,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in[source]+bounds},native_game_executed=False,scope='Actual full ordinary-puddle floor-feature query (same API as Sim.MopPuddles), target leases, accessibility revalidation and native removal calls. Native paths/render/engine index and rain puddles remain unverified.'))
 print('Robot puddle negative controls rejected:',len(negative))
if __name__=='__main__':main()
