from pathlib import Path
import sys,subprocess,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from verify_pet_checkout_0320 import block
O=Path('D:/TS3_Modding_Build/OFB/pet_fixes_0_32_1/tests/binding');C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def run(args,check=True):
 r=subprocess.run(list(map(str,args)),capture_output=True,text=True)
 if check:assert r.returncode==0,r.stdout+r.stderr
 return r
def main():
 O.mkdir(parents=True,exist_ok=True);native=B/'research/object_clone/GameObject.cs';production=B/'modules/pets/logic/PetShopInteraction.cs';fixture=B/'tests/PetInteractionBindingTests0321.cs';source=production.read_text(encoding='utf8');game=native.read_text(encoding='utf8')
 native_methods=block(game,'\tpublic void RemoveInteractionByType(InteractionDefinition')+'\n'+block(game,'\tpublic void RemoveInteractionByType(Type')
 body=fixture.read_text(encoding='utf8').replace('/* NATIVE REMOVAL */',native_methods).replace('/* PET BIND */',block(source,'  public static void Bind(')).replace('/* REMOVE ALL */',block(source,'  public static void RemoveAll(')).replace('/* MANAGEMENT BIND */',block(source,'  public static void Bind(PetShopDisplay display){'))
 actual=O/'actual.cs';actual.write_text(body,encoding='utf8');exe=O/'binding.exe';run([C,'/nologo','/out:'+str(exe),actual]);r=run([exe]);print(r.stdout.strip());negative=[]
 for name,old,new in [('management_cleanup_single_match','PetShopInteraction.RemoveAll(display,new Definition());','display.RemoveInteractionByType(new Definition());'),('all_cleanup_single_match',block(body,'  public static void RemoveAll('),'public static void RemoveAll(GameObject display,InteractionDefinition definition){display.RemoveInteractionByType(definition);}')]:
  assert old in body;path=O/(name+'.cs');path.write_text(body.replace(old,new),encoding='utf8');exe=O/(name+'.exe');run([C,'/nologo','/out:'+str(exe),path]);bad=run([exe],False);assert bad.returncode!=0,name;negative.append(dict(name=name,rejected=True))
 (O/'verification.json').write_text(json.dumps(dict(status='PASS',output=r.stdout,negative_controls=negative,sources={str(p):hashlib.sha256(p.read_bytes()).hexdigest()for p in [native,production,fixture]},native_game_tested=False),indent=2),encoding='utf8')
 print('Two negative controls rejected.')
if __name__=='__main__':main()
