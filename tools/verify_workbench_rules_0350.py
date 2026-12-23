"""Execute actual pure production rules and compare catalog to primary tables."""
from pathlib import Path
import sys,json,re,hashlib,subprocess,shutil
from research_workbenches_0350 import B,O,dump
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 out=O/'tests/rules';out.mkdir(parents=True,exist_ok=True);source=B/'modules/services/crafting/WorkbenchCatalog.cs';rows=json.loads((O/'research/recipes.json').read_text(encoding='utf8'))['recipes'];code=source.read_text(encoding='utf8')
 for r in rows:
  line=next(line for line in code.splitlines()if line.startswith('new WorkbenchRecipeData('+str(r['id'])+','))
  for values in[r['badge_rates'],r['failure_percent'],r['delay_ticks']]:assert 'new int[]{'+','.join(map(str,values))+'}'in line
  assert f',WorkbenchKind.{r["badge"]},{r["required_badge"]},{r["cost"]},'in line
 sources=[B/'modules/services/crafting/WorkbenchRules.cs',source,B/'tests/WorkbenchRules0350Tests.cs'];stub=out/'BadgeKind.cs';stub.write_text('namespace Elanvr.OpenForBusiness{public enum BadgeKind{Sales,Cashier,Restock,Cosmetology,Flowers,Toys,Robotics}}',encoding='utf8');exe=out/'WorkbenchRules0350Tests.exe'
 for name in['SimIFace.dll']:
  dest=out/name
  if not dest.exists():shutil.copyfile(B/'local_refs'/name,dest)
 csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe';result=subprocess.run([csc,'/nologo','/out:'+str(exe),'/reference:'+str(out/'SimIFace.dll'),*map(str,sources),str(stub)],capture_output=True,text=True);assert result.returncode==0,result.stdout+result.stderr
 result=subprocess.run([str(exe)],capture_output=True,text=True);assert result.returncode==0,result.stdout+result.stderr;assert result.stdout.startswith('PASS: ')
 dump(O/'tests/rule_verification.json',dict(status='PASS',actual_sources={str(p.relative_to(B)):sha(p)for p in sources},primary_recipe_sha256=sha(O/'research/recipes.json'),result=result.stdout.strip(),native_game_executed=False));print(result.stdout.strip())
if __name__=='__main__':main()
