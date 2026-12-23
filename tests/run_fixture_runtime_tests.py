"""Production freshness, slot placement and collection methods; native API doubles."""
from pathlib import Path
import sys,subprocess,json
B=Path(__file__).resolve().parents[1]
def member(file,label):
 s=(B/'src'/file).read_text(encoding='utf8');a=s.index(label);z=s.index('{',a)+1;depth=1
 while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
header='using System;using System.Collections.Generic;using Sims3.Gameplay;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Interfaces;using Sims3.Gameplay.Objects.CookingObjects;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;'
host=header+'namespace Elanvr.OpenForBusiness{'+member('DisplayFood.cs','public sealed class DisplayFoodHold')+member('DisplayFood.cs','public static class DisplayFood')+'public static class ShopFixtures{static bool Produce(ShopDisplay d){return false;}static System.Collections.Generic.List<object> Bulk(ShopDisplay d){return new System.Collections.Generic.List<object>();}'+member('ShopFixtures.cs','public static bool Fixture(')+member('ShopFixtures.cs','public static bool Fits(')+member('ShopFixtures.cs','public static bool AllowPlacement(')+'}}'
p=B/'build/FixtureProductionHost.cs';p.write_text(host,encoding='utf8');exe=B/'build/FixtureRuntimeTests.exe';args=[r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/out:'+str(exe),str(p),str(B/'src/BusinessCatalogCollection.cs'),str(B/'src/FixtureCatalog.cs'),str(B/'tests/FixtureRuntimeTests.cs')]
r=subprocess.run(args,capture_output=True,text=True);print(r.stdout,r.stderr)
if not r.returncode:r=subprocess.run([str(exe)],capture_output=True,text=True);print(r.stdout,r.stderr)
(B/'build/fixture_runtime_tests.json').write_text(json.dumps(dict(exit_code=r.returncode,output=r.stdout,stderr=r.stderr,native_game_executed=False),indent=2),encoding='utf8');sys.exit(r.returncode)
