from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from verify_pet_checkout_0320 import block
O=Path('D:/TS3_Modding_Build/OFB/retail_recovery_0_34_4');T=O/'tests';CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2),encoding='utf8')
def run(paths,name,game=False):
 exe=T/(name+'.exe');compiled=subprocess.run([CSC,'/nologo',*(['/define:GAME']if game else []),'/out:'+str(exe),*map(str,paths)],capture_output=True,text=True);assert compiled.returncode==0,compiled.stdout+compiled.stderr
 r=subprocess.run([str(exe)],capture_output=True,text=True);return dict(exit_code=r.returncode,stdout=r.stdout,stderr=r.stderr)
def main():
 src=B/'modules/pets/logic/SmallPetRetail.cs';fixture=B/'tests/SmallPetRetailTests0344.cs';s=src.read_text(encoding='utf8');pet=run([fixture,src],'pets',True);assert pet['exit_code']==0 and '225 actual'in pet['stdout'],pet;negative=[]
 for name,old,new in [('pending_restock_block','||habitat.Pet!=null||business==null','||habitat.Pet!=null||PublicRetail.Pending(stock)||business==null'),('inactive_native_pet','pet.SetBehaviorSMCStateActive();',''),('lost_unit_snapshot','SmallPetLife=stock.SmallPet.Life','SmallPetLife=null')]:
  assert s.count(old)==1,(name,s.count(old));p=T/(name+'.cs');p.write_text(s.replace(old,new),encoding='utf8');bad=run([fixture,p],name,True);assert bad['exit_code']!=0,(name,bad);negative.append(dict(name=name,rejected=True))
 native=(O/'GameObject.cs').read_text(encoding='utf-8-sig');removal=block(native,'\t\tpublic void RemoveInteractionByType(InteractionDefinition')+'\n'+block(native,'\t\tpublic void RemoveInteractionByType(Type')
 interactions=(B/'modules/core/interactions/Interactions.cs').read_text(encoding='utf8');bind=block(interactions[interactions.index('public sealed class StockControl:'):],'        public static void Bind(')
 host=(B/'tests/StockBindingTests0344.cs').read_text(encoding='utf8').replace('/* NATIVE REMOVAL */',removal).replace('/* PRODUCTION BIND */',bind);p=T/'binding.cs';p.write_text(host,encoding='utf8');binding=run([p],'binding');assert binding['exit_code']==0,binding
 old='if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is Definition)obj.RemoveInteractionByType(pair.InteractionDefinition);';assert old in host;p=T/'binding_old.cs';p.write_text(host.replace(old,'obj.RemoveInteractionByType(Singleton);'),encoding='utf8');bad=run([p],'binding_old');assert bad['exit_code']!=0;negative.append(dict(name='single_match_cleanup',rejected=True))
 c=load(B/'build/compile_manifest.json');assert c['version']=='0.34.4.0'and len(c['sources'])==218;assert all(sha(B/p)==h for p,h in c['sources'].items())
 dump(T/'focused.json',dict(status='PASS',version='0.34.4',sources=c['sources'],assembly_sha256=c['assembly_sha256'],pets=pet,binding=binding,negative_controls=negative,inputs={str(p):sha(p)for p in [src,fixture,B/'tests/StockBindingTests0344.cs',B/'modules/core/interactions/Interactions.cs',Path(__file__),O/'GameObject.cs']},native_game_executed=False))
 print(pet['stdout'].strip());print(binding['stdout'].strip());print('4 negative controls rejected.')
if __name__=='__main__':main()
