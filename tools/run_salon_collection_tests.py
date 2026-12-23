"""Check the salon collection extension against its actual OBJD and native-boundary suite."""
from pathlib import Path
import hashlib,json,re,subprocess,sys
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/salon_0_28_0')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 manifest=O/'objects/manifest.json';objects=json.loads(manifest.read_text(encoding='cp1252'))
 objds={r['label']:r['instance']for r in objects['resources']if r['type']==0x319e4f1d}
 source=B/'ui/catalog_collection/scripts/BusinessCatalogCollection.cs';text=source.read_text(encoding='utf8')
 chair=int(re.search(r'SalonChairProduct=0x([0-9A-F]+)UL',text)[1],16)
 assert chair==objds['SalonChair']
 test=B/'tests/FixtureRuntimeTests.cs';test_text=test.read_text(encoding='utf8')
 for label in ['SalonScissors','SalonPowderPuff','SalonHandMirror']:assert f'0x{objds[label]:016X}UL'in test_text,label
 catalog=B/'modules/retail/generated/FixtureCatalog.cs';baseline=O/'baseline/sources/src/FixtureCatalog.cs'
 assert sha(catalog)==sha(baseline),'Accepted fixture/awning product tables changed'
 result=subprocess.run([sys.executable,str(B/'tests/run_fixture_runtime_tests.py')],capture_output=True,text=True,cwd=B)
 if result.returncode:raise RuntimeError(result.stdout+result.stderr)
 checks=int(re.search(r'(\d+) assertions passed',result.stdout)[1])
 report=dict(passed=True,checks=checks,native_game_executed=False,collection_ui_executed=False,salon_chair=f'0x{chair:016X}',hidden_props={label:f'0x{key:016X}'for label,key in objds.items()if label!='SalonChair'},legacy_fixture_catalog_preserved=True,scope='Upgrade existing global 0.27.1 collection without creating a duplicate; exact swatch preservation, persistent readback, retry, duplicate consolidation, removal and hidden prop/awning exclusions.',inputs={str(p):sha(p)for p in[manifest,source,test,catalog,B/'tests/run_fixture_runtime_tests.py',Path(__file__)]},stdout=result.stdout)
 (O/'research/collection_extension_tests.json').write_text(json.dumps(report,indent=2),encoding='utf8')
 print(result.stdout.strip())
if __name__=='__main__':main()
