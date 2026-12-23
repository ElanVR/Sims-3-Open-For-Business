"""Exercise production localization and font selection against native API boundaries."""
from pathlib import Path
import base64,hashlib,json,subprocess,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/localization_0_30_0')
CSC=Path('C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe')
PRODUCTION=['modules/shared/localization/OFBLocalization.cs','ui/shared/scripts/UiFontGuard.cs']
TESTS=['tests/LocalizationRuntimeBoundary0300.cs','tests/LocalizationRuntimeTests0300.cs']
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def run(name,helper=None,font=None):
 target=O/'runtime_tests'/name;target.mkdir(parents=True,exist_ok=True)
 paths=[]
 for path,override in zip(PRODUCTION,[helper,font]):
  if override is None:paths.append(B/path)
  else:
   p=target/Path(path).name;p.write_text(override,encoding='utf8');paths.append(p)
 exe=target/'runtime.exe';result=subprocess.run([str(CSC),'/nologo','/out:'+str(exe)]+[str(p)for p in paths]+[str(B/p)for p in TESTS],capture_output=True,text=True,encoding='utf8')
 assert result.returncode==0,result.stdout+result.stderr
 return subprocess.run([str(exe)],capture_output=True,text=True,encoding='utf8')
def main():
 result=run('production');assert result.returncode==0,result.stdout+result.stderr
 vectors=[]
 for line in result.stdout.splitlines():
  if line.startswith('HASH\t'):
   _,encoded,key=line.split('\t');source=base64.b64decode(encoded).decode('utf8')
   expected='Elanvr/OpenForBusiness/Localization:'+format(fnv(source),'016X');assert key==expected,(source,key,expected)
   vectors.append(dict(source=source,key=key))
 assert len(vectors)>=14
 helper=(B/PRODUCTION[0]).read_text(encoding='utf8');font=(B/PRODUCTION[1]).read_text(encoding='utf8')
 negative=[]
 variants=[('stale_locale_cache',helper.replace('if(CurrentLocale==locale)return;','if(CurrentLocale!=null)return;'),None),
           ('wrong_fnv1a',helper.replace('hash=(hash*0x100000001b3UL)^value','hash=(hash^value)*0x100000001b3UL'),None),
           ('latin_probe_for_nonlatin',None,font.replace('if(OFBLocalization.NativeFontRequired){loaded=false;}','if(false){loaded=false;}'))]
 for name,h,f in variants:
  bad=run(name,h,f)
  if name=='wrong_fnv1a':
   mismatch=any(line.startswith('HASH\t')and line.split('\t')[2]!='Elanvr/OpenForBusiness/Localization:'+format(fnv(base64.b64decode(line.split('\t')[1]).decode('utf8')),'016X')for line in bad.stdout.splitlines())
   assert mismatch,'wrong hash unexpectedly matched Python'
  else:assert bad.returncode!=0,'negative control passed '+name
  negative.append(dict(name=name,rejected=True,exit_code=bad.returncode,output=bad.stdout+bad.stderr))
 inputs={str(B/p):sha(B/p)for p in PRODUCTION+TESTS};inputs[str(Path(__file__))]=sha(__file__)
 report=dict(status='PASS',version='0.30.0',inputs=inputs,output=result.stdout,hash_parity_vectors=vectors,negative_controls=negative,native_game_executed=False,limits='Managed API boundary only; native STBL loading, glyph rendering and translated layout fit require TS3 runtime observation.')
 (O/'localization_runtime_verification.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
 print(result.stdout.splitlines()[-1]);print(str(len(vectors))+' Python/C# hash parity vectors; '+str(len(negative))+' negative controls rejected.')
if __name__=='__main__':main()
