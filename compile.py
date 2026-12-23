from pathlib import Path
import subprocess,argparse,hashlib,json,re
BASE=Path(__file__).resolve().parent
parser=argparse.ArgumentParser();parser.add_argument('--refs',type=Path,default=BASE/'local_refs');options=parser.parse_args()
REFS=options.refs.resolve()
(BASE/'build').mkdir(exist_ok=True)
names=['mscorlib','System','System.Xml','Sims3GameplaySystems','Sims3GameplayObjects','Sims3StoreObjects','UI','SimIFace','ScriptCore','Sims3Metadata']
args=[r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/noconfig','/nostdlib+','/target:library','/platform:anycpu','/define:GAME','/optimize+',f'/out:{BASE}/build/Elanvr_OpenForBusiness.dll']
args += [f'/reference:{REFS}/{n}.dll'for n in names]+[str(p)for p in sorted((BASE/'src').glob('*.cs'))]
# 0.38.39: 303 sources exceed the Windows command-line limit; csc reads them from a response file.
rsp=BASE/'build/csc_sources.rsp';rsp.write_text('\n'.join('"'+a+'"' for a in args[1:] if a!='/noconfig')+'\n',encoding='utf8')
p=subprocess.run([args[0],'/noconfig','@'+str(rsp)],capture_output=True)
output=p.stdout.decode('utf8',errors='replace')+p.stderr.decode('utf8',errors='replace')
(BASE/'build/compile.log').write_text(output,encoding='utf8');print(output,flush=True)
if not p.returncode:
    source_hashes={str(p.relative_to(BASE)):hashlib.sha256(p.read_bytes()).hexdigest()for p in sorted((BASE/'src').glob('*.cs'))}
    version=re.search(r'AssemblyVersion\("([^"]+)"\)',(BASE/'src/Bootstrap.cs').read_text(encoding='utf8'))[1]
    stamp=dict(version=version,assembly_sha256=hashlib.sha256((BASE/'build/Elanvr_OpenForBusiness.dll').read_bytes()).hexdigest(),sources=source_hashes)
    (BASE/'build/compile_manifest.json').write_text(json.dumps(stamp,indent=2),encoding='utf8')
raise SystemExit(p.returncode)
