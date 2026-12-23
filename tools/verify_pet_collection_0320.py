"""Exact pet collection resource identities against native collection doubles."""
from pathlib import Path
import hashlib,json,subprocess
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/pet_shops_0_32_0/tests/collection');C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'

def run(args,check=True):
 p=subprocess.run(list(map(str,args)),capture_output=True,text=True)
 if check:assert p.returncode==0,p.stdout+p.stderr
 return p

def main():
 O.mkdir(parents=True,exist_ok=True);fixture=B/'tests/FixtureRuntimeTests.cs';tests=B/'tests/PetCollectionTests0320.cs';controller=B/'ui/catalog_collection/scripts/BusinessCatalogCollection.cs';catalog=B/'modules/retail/generated/FixtureCatalog.cs';source=fixture.read_text(encoding='utf8');source='using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Abstracts;using Sims3.SimIFace;using Sims3.SimIFace.BuildBuy;'+source[source.index('namespace Sims3.Gameplay.Interfaces'):];boundary=O/'Boundary.actual.cs';boundary.write_text(source,encoding='utf8');exe=O/'PetCollectionTests.exe';run([C,'/nologo','/out:'+str(exe),boundary,tests,controller,catalog]);result=run([exe]);print(result.stdout.strip());code=controller.read_text(encoding='utf8');negative=[]
 mutations=[('pet_group_erased','return PetProduct(key)?0x48000000u:0u;','return 0u;'),('EP5_guard_removed','if(GameUtils.IsInstalled(ProductVersion.EP5))','if(true)'),('same_instance_ignores_group','a.GroupId==b.GroupId&&','')]
 for name,old,new in mutations:
  assert old in code,name;changed=O/(name+'.cs');changed.write_text(code.replace(old,new),encoding='utf8');binary=O/(name+'.exe');run([C,'/nologo','/out:'+str(binary),boundary,tests,changed,catalog]);r=run([binary],False);assert r.returncode!=0,('ineffective negative',name);negative.append(dict(name=name,rejected=True))
 report=dict(status='PASS',output=result.stdout,negative_controls=negative,sources={str(p):hashlib.sha256(p.read_bytes()).hexdigest()for p in [fixture,tests,controller,catalog,Path(__file__)]},native_game_executed=False,limits=__doc__);(O/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('PASS exactTGIpets collection;three negative controls rejected.')
if __name__=='__main__':main()
