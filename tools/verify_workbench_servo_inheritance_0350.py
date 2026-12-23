"""Run actual inheritance with cumulative points, trait slots and hostile gates."""
import subprocess,hashlib
from research_workbenches_0350 import B,O,dump
def main():
 out=O/'tests/servo_inheritance';out.mkdir(parents=True,exist_ok=True);source=B/'modules/services/crafting/WorkbenchServoInheritance.cs';paths=[source,B/'tests/WorkbenchServoInheritance0350Boundary.cs',B/'tests/WorkbenchServoInheritance0350Tests.cs'];csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 def run(paths,name):
  exe=out/(name+'.exe');r=subprocess.run([csc,'/nologo','/out:'+str(exe),*map(str,paths)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;return subprocess.run([str(exe)],capture_output=True,text=True)
 r=run(paths,'Inheritance');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);negative=[]
 for label,old,new in [('double_cumulative_points','skill.SkillPoints=originalSkill.SkillPoints;','skill.AddPoints(originalSkill.SkillPoints);'),('gated_level_lost','skill.SkillLevel=originalSkill.SkillLevel;',''),('completed_wish_reward','servo.HasCompletedLifetimeWish=false;','servo.HasCompletedLifetimeWish=creator.HasCompletedLifetimeWish;'),('lost_extra_trait_slot','traits.AddUniversityGraduateTrait(trait.Guid)','traits.AddElement(trait.Guid)'),('wrong_mandatory_skill','SkillNames.Cooking,SkillNames.Handiness','SkillNames.Cooking'),('no_age_species_filter','if(!SkillManager.SimCanLearnSkill(originalSkill,servo))continue;','')]:
  text=source.read_text(encoding='utf8');assert text.count(old)==1,(label,text.count(old));p=out/(label+'.cs');p.write_text(text.replace(old,new),encoding='utf8');r=run([p,*paths[1:]],label);assert r.returncode!=0 and'FAIL:'in r.stdout+r.stderr,'Survived: '+label;negative.append(label)
 dump(O/'tests/servo_inheritance_verification.json',dict(status='PASS',result=result,negative_controls=negative,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in paths},native_game_executed=False,primary_contract='Native Skill.SkillPercentage/UpdateProgress use cumulative SkillPoints. The copied total must not pass through AddPoints or gain modifiers.',boundaries=['Native trait/skill factories simulated; actual inheritance executed','Creation, rendering and native save not executed']))
 print('Servo inheritance negative controls rejected:',len(negative))
if __name__=='__main__':main()
