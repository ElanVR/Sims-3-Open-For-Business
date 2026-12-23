from pathlib import Path
import sys,json,hashlib,subprocess,base64,re
B=Path.cwd();sys.path[:0]=[str(B),str(B/'tools')]
from build_localization_stbl_0300 import read_table
O=Path('D:/TS3_Modding_Build/OFB/localization_load_0_30_3');(O/'tests').mkdir(exist_ok=True)
keys=json.loads((O/'key_manifest.json').read_text());strings=json.loads((O/'strings_manifest.json').read_text());enc=lambda s:base64.b64encode(s.encode('utf8')).decode('ascii')
locales=[]
for row in strings['resources']:
 table=read_table(Path(row['file']).read_bytes());out=O/'tests'/(row['locale']+'.tsv');out.write_text('\n'.join(format(k,'016X')+'\t'+enc(v)for k,v in table.items()),encoding='ascii');locales.append(row['locale']+'\t'+row['marker']+'\t'+str(out))
(O/'tests/locales.tsv').write_text('\n'.join(locales),encoding='ascii');cases=[]
for source,key in keys['keys'].items():
 indexes=[int(i)for i in re.findall(r'(?<!\{)\{(\d+)',source)];count=max(indexes)+1 if indexes else 0;cases.append(enc(source)+'\t'+key+'\t'+str(count))
(O/'tests/cases.tsv').write_text('\n'.join(cases),encoding='ascii')
production=B/'modules/shared/localization/OFBLocalization.cs';inputs=[production,B/'tests/LocalizationNumericBoundary0303.cs',B/'tests/LocalizationNumericTests0303.cs'];exe=O/'tests/NumericTests.exe'
r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe)]+list(map(str,inputs)),capture_output=True);assert r.returncode==0,(r.stdout+r.stderr).decode(errors='replace')
r=subprocess.run([str(exe),str(O/'tests/locales.tsv'),str(O/'tests/cases.tsv')],capture_output=True);assert r.returncode==0,(r.stdout+r.stderr).decode(errors='replace');output=r.stdout.decode();print(output)
sha=lambda p:hashlib.sha256(Path(p).read_bytes()).hexdigest()
report=dict(status='PASS',version='0.30.3',output=output,locales=23,spellings=len(cases),inputs={str(p):sha(p)for p in inputs},native_game_executed=False,limits='Numeric lookup boundary and real STBL values; native load requires user test.')
(O/'numeric_verification.json').write_text(json.dumps(report,indent=2))
