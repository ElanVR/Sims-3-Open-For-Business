"""Actual small-pet adapter with native boundaries doubled; no game claims."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/small_pet_retail_0_34_3');T=O/'tests';CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2),encoding='utf8')
def run(source,label):
 exe=T/(label+'.exe');compiled=subprocess.run([CSC,'/nologo','/define:GAME','/out:'+str(exe),str(B/'tests/SmallPetRetailTests0343.cs'),str(source)],capture_output=True,text=True);assert compiled.returncode==0,compiled.stdout+compiled.stderr
 result=subprocess.run([str(exe)],capture_output=True,text=True);return dict(exit_code=result.returncode,stdout=result.stdout,stderr=result.stderr)
def main():
 source=B/'modules/pets/logic/SmallPetRetail.cs';s=source.read_text(encoding='utf8');result=run(source,'small_pets');assert result['exit_code']==0 and '183 actual'in result['stdout'],result;negatives=[]
 for label,old,new in [('no_immortality','Counters[i].SetValue(pet,i==3?int.MinValue/2:int.MaxValue);','Counters[i].SetValue(pet,(int)Counters[i].GetValue(pet));'),('container_instead_of_pet','Stock=stock,Object=pet,','Stock=stock,Object=habitat,'),('lost_original_lifetime','Counters[i].SetValue(pet,life.Counters[i]);','Counters[i].SetValue(pet,int.MaxValue);'),('unrelated_habitat','obj is MinorPetTerrarium;','obj is GameObject;')]:
  assert s.count(old)==1,(label,s.count(old));p=T/(label+'.cs');p.write_text(s.replace(old,new),encoding='utf8');bad=run(p,label);assert bad['exit_code']!=0,(label,bad);negatives.append(dict(name=label,rejected=True,result=bad))
 native=(O/'research/MinorPet.cs').read_text(encoding='utf-8-sig');assert 'DeathUpdate();'in native and 'mBaseLifespan--;'in native
 for name in ['mBaseLifespan','mExtendedLifespan','mAnimalExpertLifeSpan','mDaysHungry']:assert 'int '+name in native
 for cls,parent in [('Sims3.Gameplay.Objects.Decorations.BirdTree','BirdCage'),('Sims3.Gameplay.Objects.Decorations.BirdCage','MinorPetTerrarium')]:assert 'class '+cls.split('.')[-1]+' : '+parent in (O/'research'/(cls+'.cs')).read_text(encoding='utf-8-sig')
 compile=load(B/'build/compile_manifest.json');assert compile['version']=='0.34.3.0'and len(compile['sources'])==218;assert all(sha(B/p)==h for p,h in compile['sources'].items())
 dump(T/'focused.json',dict(status='PASS',version='0.34.3',assembly_sha256=compile['assembly_sha256'],sources=compile['sources'],assertions=183,result=result,negative_controls=negatives,test_sha256=sha(B/'tests/SmallPetRetailTests0343.cs'),verifier_sha256=sha(__file__),native_evidence={str(p):sha(p)for p in (O/'research').glob('*.cs')},native_game_executed=False))
 print('PASS:183 assertions;4 negative controls rejected;native counter/inheritance evidence checked')
if __name__=='__main__':main()
