"""Exercise actual collection code through a persistent native collection boundary."""
from pathlib import Path
import json,base64,subprocess,re
from prepare_localization_0300 import B,O,sha
def run(name,source):
 stage=O/'collection_tests'/name;stage.mkdir(parents=True,exist_ok=True)
 boundary=(B/'tests/FixtureRuntimeTests.cs').read_text(encoding='utf8');boundary='using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Abstracts;using Sims3.SimIFace;using Sims3.SimIFace.BuildBuy;'+boundary[boundary.index('namespace Sims3.Gameplay.Interfaces'):]
 boundary=boundary.replace('public List<DisplayFoodHold> DisplayFood=new List<DisplayFoodHold>();','')
 (stage/'Boundary.cs').write_text(boundary,encoding='utf8');(stage/'BusinessCatalogCollection.cs').write_text(source,encoding='utf8')
 catalog=json.loads((B/'resources/localization/catalog.json').read_text(encoding='utf8'));rows=[]
 for loc in catalog['locales']:
  values=json.loads((B/'resources/localization/locales'/(loc['locale']+'.json')).read_text(encoding='utf8'))['translations'];title=values['1E3F58D6EA3BC7E6'];rows.append(loc['locale']+'\t'+base64.b64encode(title.encode('utf8')).decode('ascii'))
 (stage/'Titles.tsv').write_text('\n'.join(rows),encoding='ascii');exe=stage/'Tests.exe'
 args=['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(stage/'Boundary.cs'),str(stage/'BusinessCatalogCollection.cs'),str(B/'src/FixtureCatalog.cs'),str(B/'modules/shared/localization/OFBLocalization.cs'),str(B/'tests/LocalizationCollectionTests0300.cs')]
 result=subprocess.run(args,capture_output=True,text=True);assert result.returncode==0,result.stdout+result.stderr
 return subprocess.run([str(exe),str(stage/'Titles.tsv')],capture_output=True,text=True)
def main():
 path=B/'ui/catalog_collection/scripts/BusinessCatalogCollection.cs';source=path.read_text(encoding='utf8');result=run('production',source);assert result.returncode==0,result.stdout+result.stderr
 bad=re.sub(r'private static readonly string\[\] KnownNames=.*?;', 'private static readonly string[] KnownNames=new string[]{"Open For Business"};',source,count=1)
 negative=run('legacy_name_only',bad);assert negative.returncode!=0,'legacy-only lookup failed to reproduce duplicate bug'
 report=dict(status='PASS',version='0.30.0',output=result.stdout,negative_control=dict(rejected=True,output=negative.stdout+negative.stderr),inputs={str(path):sha(path),str(B/'tests/LocalizationCollectionTests0300.cs'):sha(B/'tests/LocalizationCollectionTests0300.cs'),str(B/'tests/FixtureRuntimeTests.cs'):sha(B/'tests/FixtureRuntimeTests.cs')},native_game_executed=False)
 (O/'collection_localization_verification.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8');print(result.stdout)
if __name__=='__main__':main()
