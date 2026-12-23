from pathlib import Path
import sys,json,hashlib,base64,re,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from dbpf import read_index,read_resource
from build_localization_stbl_0300 import read_table
O=Path('D:/TS3_Modding_Build/OFB/service_staff_0_31_0');T=O/'tests';enc=lambda s:base64.b64encode(s.encode('utf8')).decode('ascii')
def main():
 keys=json.loads((O/'key_manifest.json').read_text(encoding='utf8'));lm=json.loads((O/'localization_manifest.json').read_text(encoding='utf8'));catalog=json.loads((B/'resources/localization/catalog.json').read_text(encoding='utf8'));mapping={l['stbl']:l['locale']for l in catalog['locales']};base=O/'baseline/Elanvr_OpenForBusiness_TS3.package';old={e[:3]:e for e in read_index(base)};locales=[]
 for row in lm['resources']:
  raw=(O/row['file']).read_bytes();assert hashlib.sha256(raw).hexdigest()==row['sha256'];table=read_table(raw);before=read_table(read_resource(base,old[row['type'],row['group'],row['instance']]));assert len(table)==len(before)+4 and all(table[k]==v for k,v in before.items());locale=mapping[row['instance']>>56];p=T/(locale+'.tsv');p.write_text('\n'.join(format(k,'016X')+'\t'+enc(v)for k,v in table.items()),encoding='ascii');locales.append(locale+'\t'+table[keys['locale_key']]+'\t'+str(p))
 (T/'locales.tsv').write_text('\n'.join(locales),encoding='ascii');cases=[]
 for source,key in keys['keys'].items():
  indexes=[int(i)for i in re.findall(r'(?<!\{)\{(\d+)',source)];cases.append(enc(source)+'\t'+key+'\t'+str(max(indexes)+1 if indexes else 0))
 (T/'cases.tsv').write_text('\n'.join(cases),encoding='ascii');production=B/'modules/shared/localization/OFBLocalization.cs';before=Path('D:/TS3_Modding_Build/OFB/public_retail_0_30_16/sources/src/OFBLocalization.cs').read_text(encoding='utf8');assert production.read_text(encoding='utf8').split('  private static ulong Key(')[0]==before.split('  private static ulong Key(')[0]
 files=[production,B/'tests/LocalizationNumericBoundary0303.cs',B/'tests/LocalizationNumericTests0303.cs'];exe=T/'LocalizationNumericTests.exe'
 for args in[['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe)]+list(map(str,files)),[str(exe),str(T/'locales.tsv'),str(T/'cases.tsv')]]:
  r=subprocess.run(args,capture_output=True,text=True);print(r.stdout,r.stderr);assert r.returncode==0
 (O/'tests/localization.json').write_text(json.dumps(dict(result='PASS',output=r.stdout,locales=23,added_phrases=4,safe_formatter_unchanged=True,native_game_tested=False,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in files}),indent=2),encoding='utf8')
if __name__=='__main__':main()
