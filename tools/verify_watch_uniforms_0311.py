from pathlib import Path
import sys,subprocess,json,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/stability_0_31_1');C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def main():
 code=(B/'tools/verify_business_use_0310.py').read_text(encoding='utf8').replace('D:/TS3_Modding_Build/OFB/service_staff_0_31_0/tests',(O/'tests').as_posix())
 code=code.replace("native=O/'BusinessUseNativeBoundary.cs'",'''code=code.replace('public class PersistableAttribute:Attribute{}','public class PersistableAttribute:Attribute{public PersistableAttribute(){}public PersistableAttribute(bool v){}}public class ResetException:Exception{}')
 native=O/'BusinessUseNativeBoundary.cs' ''')
 ns={'__name__':'watch_boundary','__file__':str(B/'tools/verify_business_use_0310.py')};exec(compile(code,'watch_0311','exec'),ns);ns['main']()
 exe=O/'tests/BusinessUsePersistenceTests.exe';dll=O/'tests/BusinessUseNativeBoundary.dll'
 for args in[[C,'/nologo','/main:BusinessUsePersistenceTests0311','/r:'+str(dll),'/out:'+str(exe),str(B/'modules/core/business/BusinessUseRules.cs'),str(B/'tests/BusinessUseRulesTests.cs'),str(B/'tests/BusinessUsePersistenceTests0311.cs')],[str(exe)]]:
  r=subprocess.run(args,capture_output=True,text=True);print(r.stdout,r.stderr);assert r.returncode==0
 (O/'tests/watch_persistence.json').write_text(json.dumps(dict(status='PASS',output=r.stdout,native_game_tested=False),indent=2),encoding='utf8')
 code=(B/'tools/verify_community_staff_0310.py').read_text(encoding='utf8').replace('D:/TS3_Modding_Build/OFB/service_staff_0_31_0/tests',(O/'tests').as_posix());ns={'__name__':'uniform_boundary','__file__':str(B/'tools/verify_community_staff_0310.py')};exec(compile(code,'uniform_0311','exec'),ns);ns['main']()
 # The old test double incorrectly supplied uniform keys for every career.
 # Independently pin the shipped part-time rows and working fallback outfits.
 root=E.parse(O/'research/Careers.xml').getroot()
 for tag in['PTGroceryStoreClerk','PTDaySpaReceptionist']:
  rows=root.findall(tag);assert rows and not any((v.text or'').strip()for r in rows for v in r if v.tag.startswith('Outfit'))
 for tag,level in[('Business','2'),('Culinary','3')]:
  row=next(r for r in root.findall(tag)if r.findtext('Level')==level);assert all(row.findtext(k)for k in['OutfitMale','OutfitFemale','OutfitMaleElder','OutfitFemaleElder'])
 print('Shipped career XML: part-time rows have no uniforms; all four base-game fallback age/gender keys present')
if __name__=='__main__':main()
