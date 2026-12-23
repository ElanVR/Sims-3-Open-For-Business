"""Run actual supply helper, RestockItem.Run and Market.Restock at doubled boundaries."""
from pathlib import Path
import sys,subprocess,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from verify_pet_checkout_0320 import block
O=Path('D:/TS3_Modding_Build/OFB/food_restock_0_34_5/tests');CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def run(host,helper,name,expected=True):
 p=O/(name+'.cs');p.write_text(host,encoding='utf8');exe=O/(name+'.exe');r=subprocess.run([CSC,'/nologo','/define:GAME','/out:'+str(exe),str(p),str(helper)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 r=subprocess.run([str(exe)],capture_output=True,text=True);result=dict(exit_code=r.returncode,stdout=r.stdout,stderr=r.stderr)
 if expected:assert r.returncode==0,result
 else:assert r.returncode!=0,(name,result)
 return result
def main():
 O.mkdir(parents=True,exist_ok=True);market=B/'modules/core/business/Market.cs';interactions=B/'modules/core/interactions/Interactions.cs';helper=B/'modules/retail/logic/displays/FoodRestock.cs';fixture=B/'tests/FoodRestockTests0345.cs'
 body=fixture.read_text(encoding='utf8').replace('/* PRODUCTION RESTOCK */',block(market.read_text(encoding='utf8'),'        public static bool Restock(')).replace('/* PRODUCTION RUN */',block(interactions.read_text(encoding='utf8').split('public sealed class RestockItem:')[1],'        protected override bool Run()').replace('protected override bool Run()','private bool Run()'))
 actual=run(body,helper,'actual');negative=[]
 for name,old,new in [('catalog_only_match','food.CookingProcess.Recipe.Key!=stock.FoodRecipeKey','false'),('spoiled_allowed','food.IsSpoiled||',''),('no_recipe_capture','stock.FoodRecipeKey=food.CookingProcess.Recipe.Key;','stock.FoodRecipeKey=null;')]:
  s=helper.read_text(encoding='utf8');assert s.count(old)==1,(name,s.count(old));p=O/(name+'.helper.cs');p.write_text(s.replace(old,new),encoding='utf8')
  # Spoilage is also rejected by native IsEdible; mutate both checks to ensure
  # this control actually tests a bad supply, rather than a redundant guard.
  mutant=body.replace('&&Left>0&&!IsSpoiled','&&Left>0')if name=='spoiled_allowed'else body
  result=run(mutant,p,name,False);negative.append(dict(name=name,rejected=True))
 anchor='if(FoodRestock.Applies(def.Stock)){replacement=FoodRestock.Resolve(def.Stock,Actor,Actor.IsSelectable&&!Autonomous);if(replacement==null){Bootstrap.Trace("FOOD_RESTOCK_UNAVAILABLE; product="+def.Stock.Name);return false;}}';assert anchor in body;run(body.replace(anchor,''),helper,'no_preflight',False);negative.append(dict(name='no_preflight',rejected=True))
 manifest=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));assert manifest['version']=='0.34.5.0'and len(manifest['sources'])==219;assert all(sha(B/p)==h for p,h in manifest['sources'].items())
 report=dict(status='PASS',version='0.34.5',sources=manifest['sources'],assembly_sha256=manifest['assembly_sha256'],result=actual,negative_controls=negative,inputs={str(p):sha(p)for p in [market,interactions,helper,fixture,Path(__file__)]},native_game_executed=False)
 (O/'focused.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(actual['stdout'].strip());print('4 negative controls rejected.')
if __name__=='__main__':main()
