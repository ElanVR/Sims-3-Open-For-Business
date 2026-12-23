from pathlib import Path
import subprocess,json,hashlib
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/pet_shops_0_32_0');T=O/'tests/native';T.mkdir(parents=True,exist_ok=True)
C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def run(args,success=True):
 r=subprocess.run(list(map(str,args)),capture_output=True,text=True)
 if success:assert r.returncode==0,(r.stdout,r.stderr)
 return r
def main():
 source=B/'modules/pets/logic/PetOwnership.cs';fixture=B/'tests/PetOwnershipTests0320.cs';transaction=B/'modules/core/transactions/Transaction.cs'
 if not transaction.exists():transaction=next(p for p in (B/'modules').rglob('Transaction.cs'))
 files=[source,fixture,transaction];exe=T/'PetOwnershipTests.exe'
 run([C,'/nologo','/out:'+str(exe)]+files);r=run([exe]);print(r.stdout)
 code=source.read_text(encoding='utf8');negatives=[]
 cases=[('capacity_bypassed','buyer.CanAddSimDescriptionToHousehold(data.Pet,true)&&PetAdoption.CanAddPetInHouse(buyer)','true'),('dispose_committed','if(!IsHeld(data))return;','if(data==null||data.Pet==null)return;'),('world_generation_ignored','generation!=Bootstrap.Generation||!Bootstrap.Ready||ModRemoval.InProgress||world!=(int)GameUtils.GetCurrentWorld()','false')]
 for name,old,new in cases:
  assert old in code;mutant=T/(name+'.cs');mutant.write_text(code.replace(old,new),encoding='utf8');out=T/(name+'.exe');run([C,'/nologo','/out:'+str(out),mutant,fixture,transaction]);bad=run([out],False);assert bad.returncode!=0,name;negatives.append(dict(name=name,rejected=True,exit_code=bad.returncode,error=bad.stderr.splitlines()[:3]))
 manifest=dict(status='PASS',output=r.stdout,native_game_tested=False,negative_controls=negatives,sources={str(p):hashlib.sha256(p.read_bytes()).hexdigest()for p in files})
 (T/'verification.json').write_text(json.dumps(manifest,indent=2),encoding='utf8');print('Three negative controls rejected; native game verification not performed')
if __name__=='__main__':main()
