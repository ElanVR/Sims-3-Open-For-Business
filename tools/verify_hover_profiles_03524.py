"""Actual profile selection/restoration/observer plus compiled integration."""
from pathlib import Path
import json,hashlib,subprocess
ROOT=Path(__file__).resolve().parents[1];S=Path('D:/TS3_Modding_Build/OFB/sentry_tracking_0_35_24')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def run(files,name):
 exe=S/(name+'.exe');r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),*map(str,files)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 return subprocess.run([str(exe)],capture_output=True,text=True,timeout=30)
def main():
 files=[ROOT/'modules/services/crafting/WorkbenchMunchieHover.cs',ROOT/'tests/MunchieHover03522Boundary.cs',ROOT/'tests/MunchieHover03522Tests.cs'];r=run(files,'MunchieProfile');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);negative=[]
 for label,old,new in [('other_robots_modified','body.Home.RecipeId==17','body.Home.RecipeId>=14'),('wrong_lift_rig','new ResourceKey(Rig,0x8EAF13DE,0)','new ResourceKey(OriginalRig,0x8EAF13DE,0)'),('missing_original_restore','new ResourceKey(OriginalRig,0x8EAF13DE,0)','new ResourceKey(Rig,0x8EAF13DE,0)'),('debug_off_native_reads','if(!OFBDebug.Enabled||!Supported(body))','if(!Supported(body))'),('wrong_visibility_on_restore','body.SetHiddenFlags(HiddenFlags.Nothing);','body.SetHiddenFlags(HiddenFlags.Model);')]:
  s=files[0].read_text(encoding='utf8');assert s.count(old)==1;mut=S/(label+'.cs');mut.write_text(s.replace(old,new),encoding='utf8');r=run([mut,*files[1:]],label);assert r.returncode!=0 and'FAIL:'in r.stdout+r.stderr,(label,r.stdout,r.stderr);negative.append(label)
 probe=ROOT/'tests/MunchieHover03522Probe.cs';exe=S/'MunchieProbe.exe';r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(probe)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 r=subprocess.run([str(exe),str(ROOT/'build/Elanvr_OpenForBusiness.dll'),str((ROOT/'local_refs').resolve())],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;print(r.stdout.strip())
 oldfiles=[ROOT/'modules/services/crafting/WorkbenchSentryHover.cs',ROOT/'tests/SentryHover03521Boundary.cs',ROOT/'tests/SentryHover03521Tests.cs'];old=run(oldfiles,'SentryRegression');assert old.returncode==0,old.stdout+old.stderr;print(old.stdout.strip())
 oldprobe=ROOT/'tests/SentryHover03521Probe.cs';oldexe=S/'SentryRegressionProbe.exe';compileold=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(oldexe),str(oldprobe)],capture_output=True,text=True);assert compileold.returncode==0,compileold.stdout+compileold.stderr;compiledold=subprocess.run([str(oldexe),str(ROOT/'build/Elanvr_OpenForBusiness.dll'),str((ROOT/'local_refs').resolve())],capture_output=True,text=True);assert compiledold.returncode==0,compiledold.stdout+compiledold.stderr;print(compiledold.stdout.strip())
 paths=[*files,*oldfiles,oldprobe,probe,Path(__file__),ROOT/'modules/services/crafting/WorkbenchRobots.cs',ROOT/'modules/services/crafting/WorkbenchRobotRouting.cs'];proof=dict(status='PASS',result=result,sentry_regression=old.stdout.strip(),sentry_compiled_regression=compiledold.stdout.strip(),negative_controls=negative,compiled_probe=r.stdout.strip(),assembly_sha256=sha(ROOT/'build/Elanvr_OpenForBusiness.dll'),native_game_executed=False,sources={str(p.relative_to(ROOT)):sha(p)for p in paths})
 (S/'profile_verification.json').write_text(json.dumps(proof,indent=2)+'\n',encoding='utf8')
if __name__=='__main__':main()
