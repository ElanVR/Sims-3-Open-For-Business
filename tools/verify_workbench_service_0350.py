"""Exercise actual production material/order/output code with native boundaries.

No edited copy of the implementation supplies the successful test result.
Mutated copies exist exclusively to prove the regression checks can fail.
"""
from pathlib import Path
import subprocess,json,hashlib
from research_workbenches_0350 import B,O,dump
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 out=O/'tests/service';out.mkdir(parents=True,exist_ok=True);service=B/'modules/services/crafting/WorkbenchService.cs';sources=[service,B/'modules/services/crafting/WorkbenchRules.cs',B/'modules/services/crafting/WorkbenchCatalog.cs',B/'modules/retail/logic/Transaction.cs',B/'tests/WorkbenchService0350Boundary.cs',B/'tests/WorkbenchService0350Tests.cs'];csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 def compile(paths,exe):
  result=subprocess.run([csc,'/nologo','/out:'+str(exe),*map(str,paths)],capture_output=True,text=True);assert result.returncode==0,result.stdout+result.stderr
 exe=out/'WorkbenchService0350Tests.exe';compile(sources,exe);result=subprocess.run([str(exe)],capture_output=True,text=True);assert result.returncode==0,result.stdout+result.stderr;print(result.stdout.strip());mutants=[];original=service.read_text(encoding='utf8')
 changes=[
  ('employee_keeps_output','business!=null&&Registry.Household(business)==payer?business.OwnerSimId:choice.CrafterId','choice.CrafterId'),
  ('always_family_inventory','if(inventory==null&&destination.SharedFamilyInventory!=null)','if(destination.SharedFamilyInventory!=null)'),
  ('reroll_failed_product','if(!order.OutcomeRolled)','if(true)'),
  ('stale_generation_payment','Generation==Bootstrap.Generation&&Eligible(Actor,Station)','Eligible(Actor,Station)'),
  ('lost_output_on_full_inventory','if(!stored){product.ParentToSlot','if(!stored){station.Output=null;station.Order=null;product.ParentToSlot'),
  ('extra_material_charge','public int Price{get{return Recipe.Cost;}}','public int Price{get{return Recipe.Cost+1;}}')]
 for name,old,new in changes:
  assert original.count(old)==1,(name,original.count(old));path=out/(name+'.cs');path.write_text(original.replace(old,new),encoding='utf8');binary=out/(name+'.exe');compile([path if p==service else p for p in sources],binary);r=subprocess.run([str(binary)],capture_output=True,text=True);assert r.returncode!=0 and'FAIL:'in r.stderr+r.stdout,'Survived mutation: '+name;mutants.append(name)
 report=dict(status='PASS',result=result.stdout.strip(),actual_sources={str(p.relative_to(B)):sha(p)for p in sources},negative_controls=mutants,native_game_executed=False,boundaries=['object factory, presets and parent/world operations','household funds and personal/family inventory insertion','random number generator and save/load object lookup','animation/product appearance callbacks; no animation or native persistence claim'])
 dump(O/'tests/service_verification.json',report);print('Negative controls rejected:',len(mutants))
if __name__=='__main__':main()
