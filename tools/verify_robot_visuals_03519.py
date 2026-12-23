"""Run actual GAME split/lease logic against yielding native boundaries."""
from pathlib import Path
import sys,subprocess,json,hashlib
ROOT=Path(__file__).resolve().parents[1];S=Path('D:/TS3_Modding_Build/OFB/robot_split_0_35_19')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def run(files,name):
 exe=S/(name+'.exe');r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/define:GAME','/out:'+str(exe),*map(str,files)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 return subprocess.run([str(exe)],capture_output=True,text=True,timeout=30)
def main():
 c=ROOT/'modules/services/crafting';files=[c/'WorkbenchRobots.cs',c/'WorkbenchRobotVisuals.cs',ROOT/'tests/RobotVisual03519Boundary.cs',ROOT/'tests/RobotVisual03519Tests.cs'];r=run(files,'Visuals');assert r.returncode==0,r.stdout+r.stderr;print(r.stdout.strip());result=r.stdout.strip();negative=[]
 for label,p,old,new in [
  ('wrong_actor',files[0],'lease.Driver.SetActor("robot",lease.Actor);','lease.Driver.SetActor("robot",body);'),
  ('rover_split',files[1],'body.Home.RecipeId==16||body.Home.RecipeId==17','body.Home.RecipeId>=14'),
  ('reveal_mover',files[1],'p.Body.SetHiddenFlags(HiddenFlags.Model);','p.Body.SetHiddenFlags(HiddenFlags.Nothing);'),
  ('missing_parent_visibility_reset',files[1],'p.Actor.ResetParentVisibilityFlags();',';'),
  ('unbounded_helper',files[1],'actor.Destroy();',';'),
  ('missing_original_rig_restore',files[1],'AnimationUtil.SetRig(p.Body,new ResourceKey(original,0x8EAF13DE,0));',';'),
  ('wrong_parent_bone',files[1],'4272843137U','4272843136U'),
 ]:
  s=p.read_text(encoding='utf8');assert s.count(old)==1,(label,s.count(old));mut=S/(label+'.cs');mut.write_text(s.replace(old,new),encoding='utf8');r=run([mut if f==p else f for f in files],label);assert r.returncode!=0 and 'FAIL:' in r.stdout+r.stderr,(label,r.stdout,r.stderr);negative.append(label)
 paths=files+[ROOT/'tools/verify_robot_visuals_03519.py'];(S/'visual_verification.json').write_text(json.dumps(dict(status='PASS',result=result,negative_controls=negative,sources={str(p.relative_to(ROOT)):sha(p)for p in paths},native_game_executed=False,limitations=['Object factories, routing, SACS, visibility inheritance and saving are simulated, not native game proof','Both original visual rigs/clips and native Walk skeleton are validated separately in resource audit']),indent=2)+'\n',encoding='utf8');print('Negative controls rejected:',len(negative))
if __name__=='__main__':main()
