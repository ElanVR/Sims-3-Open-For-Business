from pathlib import Path
import subprocess,sys
B=Path(__file__).resolve().parents[1];s=(B/'src/ClothingSuggest.cs').read_text(encoding='utf8');s=s[s.index('public sealed class ClothingSuggestionSocial:'):];a=s.index('protected override bool Run()');p=s.index('{',a);z=p+1;depth=1
while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
host=B/'build/ClothingSuggestionProductionHost.cs';host.write_text('using System;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Autonomy;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{public class SuggestionProduction:NativeSocial{public Sim Actor,Target;public StockData Stock;public ClothingCategory Category;private VisitData mRetailVisit;private Receipt mRetailReceipt;public bool Execute(){return Run();}private void RemoveAlarm(){}'+s[a:z]+'}}',encoding='utf8')
exe=B/'build/ClothingShoppingFlowTests.exe';p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo',f'/out:{exe}',str(host),str(B/'tests/ClothingShoppingFlowTests.cs'),str(B/'src/ClothingShoppingFlow.cs'),str(B/'src/ClothingRules.cs')],capture_output=True,text=True);print(p.stdout,p.stderr)
if p.returncode:sys.exit(p.returncode)
sys.exit(subprocess.call([str(exe)]))
