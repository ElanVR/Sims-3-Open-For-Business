from pathlib import Path
import hashlib,json,subprocess
B=Path(__file__).resolve().parents[1];T=Path('D:/TS3_Modding_Build/OFB/pet_shops_0_32_0/tests/native');T.mkdir(parents=True,exist_ok=True)
C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def run(args,check=True):
 r=subprocess.run(list(map(str,args)),capture_output=True,text=True)
 if check:assert r.returncode==0,(r.stdout,r.stderr)
 return r
def main():
 src=B/'modules/pets/logic/PetShop.cs';s=src.read_text(encoding='utf8');a=s.index('  private static void ProcessPurchases()');b=s.index('  public static PetBreed Breed(',a);process=s[a:b];a=s.index('  public static void Finish(');b=s.index('  public static void PrepareRemoval()',a);finish=s[a:b]
 fixture=B/'tests/PetDeliveryTests0320.cs';text=fixture.read_text(encoding='utf8').replace('/* PROCESS */',process).replace('/* FINISH */',finish);actual=T/'PetDelivery.actual.cs';actual.write_text(text,encoding='utf8');ownership=B/'modules/pets/logic/PetOwnership.cs';transaction=B/'modules/retail/logic/Transaction.cs';exe=T/'PetDelivery.exe'
 run([C,'/nologo','/out:'+str(exe),actual,ownership,transaction]);r=run([exe]);print(r.stdout.strip())
 negatives=[]
 for name,old,new in [('rollback_skipped','if(attemptedMove)try{PetOwnership.Undo(purchase.Animal);}','if(false)try{PetOwnership.Undo(purchase.Animal);}'),('instantiate_null_accepted','if(animal.Pet.CreatedSim==null){p.RetryAt=Bootstrap.Now+10;return;}','if(animal.Pet.CreatedSim==null){p.Done=true;return;}'),('foreign_adopter_used','if(actor==null||actor.HasBeenDestroyed||actor.Household!=buyer||!actor.SimDescription.IsHuman)','if(actor==null)')]:
  assert text.count(old)==1,(name,text.count(old));bad=T/(name+'.cs');bad.write_text(text.replace(old,new),encoding='utf8');out=T/(name+'.exe');run([C,'/nologo','/out:'+str(out),bad,ownership,transaction]);result=run([out],False);assert result.returncode!=0,name;negatives.append(dict(name=name,rejected=True,exit_code=result.returncode))
 result=dict(status='PASS',output=r.stdout,native_game_tested=False,negative_controls=negatives,sources={str(p):hashlib.sha256(p.read_bytes()).hexdigest()for p in [src,ownership,fixture]});(T/'delivery_verification.json').write_text(json.dumps(result,indent=2),encoding='utf8');print('Three delivery negative controls rejected; native game not exercised.')
if __name__=='__main__':main()
