"""Actual GAME diagnostic formatter + compiled hook audit; no TS3 launched."""
from pathlib import Path
import subprocess,json,hashlib
ROOT=Path(__file__).resolve().parents[1];STAGE=Path('D:/TS3_Modding_Build/OFB/robot_debug_0_35_13')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 STAGE.mkdir(exist_ok=True);source=ROOT/'modules/services/crafting/WorkbenchRobotDiagnostics.cs';test=ROOT/'tests/RobotDiagnostics03513Tests.cs';csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 def run(p,name):
  exe=STAGE/(name+'.exe');r=subprocess.run([csc,'/nologo','/define:GAME','/out:'+str(exe),str(p),str(test)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True)
 r=run(source,'Diagnostics');assert r.returncode==0,r.stdout+r.stderr;print(r.stdout.strip());mutants=[];original=source.read_text(encoding='utf8')
 for name,old,new in [('off_reads_native','if(!OFBDebug.Enabled)return;',''),('unbounded_cache','if(Previous.Count>=2048)Previous.Clear();',''),('lost_dedup','if(Previous.TryGetValue(key,out old)&&old.Detail==detail&&now>=old.At&&now-old.At<10)return;',''),('missing_context','; powered=','; powerflag=')]:
  assert old in original;path=STAGE/(name+'.cs');path.write_text(original.replace(old,new),encoding='utf8');bad=run(path,name);assert bad.returncode!=0 and 'FAIL:' in bad.stdout+bad.stderr,name;mutants.append(name)
 probe=ROOT/'tests/RobotDiagnostics03513Probe.cs';exe=STAGE/'Probe.exe';subprocess.run([csc,'/nologo','/out:'+str(exe),str(probe)],check=True);il=subprocess.run([str(exe),str(ROOT/'build/Elanvr_OpenForBusiness.dll'),str((ROOT/'local_refs').resolve())],capture_output=True,text=True);assert il.returncode==0,il.stdout+il.stderr;print(il.stdout.strip())
 files=[source,test,probe,ROOT/'tools/verify_robot_diagnostics_03513.py'];report=dict(status='PASS',result=r.stdout.strip(),compiled_hooks=il.stdout.strip(),negative_controls=mutants,assembly_sha256=sha(ROOT/'build/Elanvr_OpenForBusiness.dll'),native_game_executed=False,sources={str(p.relative_to(ROOT)):sha(p) for p in files})
 (STAGE/'verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
if __name__=='__main__':main()
