"""Execute production category leaves/paths from every clothing entry point."""
from pathlib import Path
import subprocess,json
B=Path(__file__).resolve().parents[1]
def member(s,label):
 a=s.index(label);z=s.index('{',a)+1;depth=1
 while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
rows=[]
for file,outer,target in [('ClothingTryOn.cs','ClothingTryOn','GameObject'),('ClothingWardrobe.cs','ClothingWardrobe','FittingBooth'),('ClothingInteractions.cs','ClothingBuy','GameObject'),('ClothingAccess.cs','CollectionWardrobeAccess','GameObject'),('ClothingSuggest.cs','ClothingSuggest','GameObject')]:
 s=(B/'src'/file).read_text(encoding='utf8');s=s[s.index('public sealed class '+outer+':'):];s=s[s.index('public sealed class Definition:'):];body=s.index('{');prefix=s[body+1:s.index('public override string[] GetPath')]
 methods=[member(s,label)for label in ['public override string[] GetPath','protected override string GetInteractionName','protected override void AddInteractions']]
 rows.append('public sealed class '+outer+'{public class Definition:MenuDefinition<'+target+'>{'+prefix+''.join(methods)+'}}')
host=B/'build/ClothingCategoryMenuHost.cs';host.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ElanvrBusiness;namespace Elanvr.OpenForBusiness{'+''.join(rows)+'}',encoding='utf8')
assert all('ChooseCategory('not in p.read_text(encoding='utf8')for p in (B/'src').glob('Clothing*.cs')),'No modal category picker remains in clothing runtime'
exe=B/'build/ClothingCategoryPickerTests.exe';p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo',f'/out:{exe}',str(host),str(B/'tests/ClothingCategoryPickerTests.cs'),str(B/'src/ClothingCategoryMenu.cs'),str(B/'src/ClothingRules.cs')],capture_output=True,text=True);print(p.stdout,p.stderr)
if p.returncode:raise SystemExit(p.returncode)
p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr);(B/'build/clothing_category_menu_tests.json').write_text(json.dumps(dict(exit_code=p.returncode,stdout=p.stdout,stderr=p.stderr,native_game_executed=False),indent=2),encoding='utf8');raise SystemExit(p.returncode)
