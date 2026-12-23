"""Execute the real retirement transaction with native appearance/cache faults."""
import subprocess,hashlib
from research_workbenches_0350 import B,O,dump
def main():
 out=O/'tests/servo_removal';out.mkdir(parents=True,exist_ok=True);source=B/'modules/services/crafting/WorkbenchServoRemoval.cs';paths=[source,B/'tests/WorkbenchServoRemoval0350Boundary.cs',B/'tests/WorkbenchServoRemoval0350Tests.cs'];csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 def run(paths,name):
  exe=out/(name+'.exe');r=subprocess.run([csc,'/nologo','/out:'+str(exe),*map(str,paths)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;return subprocess.run([str(exe)],capture_output=True,text=True)
 r=run(paths,'Removal');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);negative=[]
 for label,old,new in [('lost_private_map_rollback','description.Outfits=privateOutfits;description.AgingEnabled=aging;','description.AgingEnabled=aging;'),('premature_special_clear','description.Outfits=fallback;description.UpdateFromOutfit','description.ClearSpecialOutfitIndices();description.Outfits=fallback;description.UpdateFromOutfit'),('uncached_native_fallback','if(outfit!=null&&!kept.Contains(outfit.Key)&&!seen.Contains(outfit.Key))','if(outfit!=null&&!seen.Contains(outfit.Key))'),('duplicate_uncache','&&!seen.Contains(outfit.Key)',''),('foreign_retirement','if(state.World!=world)continue;',''),('unlocalized_failure','WorkbenchUseCatalog.Text(WorkbenchUseCatalog.RemoveServoFailure)','"untranslated error"')]:
  text=source.read_text(encoding='utf8');assert text.count(old)==1,(label,text.count(old));p=out/(label+'.cs');p.write_text(text.replace(old,new),encoding='utf8');r=run([p,*paths[1:]],label);assert r.returncode!=0 and'FAIL:'in r.stdout+r.stderr,'Survived: '+label;negative.append(label)
 dump(O/'tests/servo_removal_verification.json',dict(status='PASS',result=result,negative_controls=negative,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in paths},native_game_executed=False,boundaries=['Native descriptions/outfit maps/cache/model swaps simulated','Actual production retirement and rollback executed','Native save export and rendering not executed']))
 print('Servo retirement negative controls rejected:',len(negative))
if __name__=='__main__':main()
