"""Actual recovery controller against the stale-cache/mode scenarios from trace."""
from pathlib import Path
import subprocess,json,hashlib
ROOT=Path(__file__).resolve().parents[1];S=Path('D:/TS3_Modding_Build/OFB/munchie_trip_0_35_27')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def run(files,name):
 exe=S/(name+'.exe');r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),*map(str,files)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 return subprocess.run([str(exe)],capture_output=True,text=True,timeout=30)
def main():
 files=[ROOT/'modules/services/crafting/WorkbenchRobotSpatial.cs',ROOT/'modules/services/crafting/WorkbenchRobotVisuals.cs',ROOT/'tests/RobotRecovery03520Tests.cs'];r=run(files,'Recovery');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);bad=[]
 for label,p,old,new in [
  ('inherited_lot_masks_stale_cache',files[0],'Lot previous=body.InternalLotCurrent;','Lot previous=body.LotCurrent;'),
  ('assign_foreign_physical_lot',files[0],'if(physical!=expected.LotId||location.mLevel!=expectedLevel)','if(false)'),
  ('missing_post_spatial',files[0],'body.DoPostReachingValidSpatialConfiguration();',';'),
  ('keep_stale_scene',files[0],'WorkbenchRobots.Suspend(dock);',';'),
  ('wrong_original_rig',files[1],'12592106132765383862UL','17870995277931664102UL'),
  ('keep_parent_visibility',files[1],'body.ResetParentVisibilityFlags();',';'),
  ('leave_retired_visual',files[1],'child.Destroy();',';'),
  ('late_mode_cleanup',files[0],'epoch!=Epoch||generation!=Bootstrap.Generation','false'),
 ]:
  s=p.read_text(encoding='utf8');assert s.count(old)==1;(S/(label+'.cs')).write_text(s.replace(old,new),encoding='utf8');r=run([S/(label+'.cs')if f==p else f for f in files],label);assert r.returncode!=0 and 'FAIL:'in r.stdout+r.stderr,(label,r.stdout,r.stderr);bad.append(label)
 probe=ROOT/'tests/RobotRecovery03520Probe.cs';exe=S/'RecoveryProbe.exe';r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(probe)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 r=subprocess.run([str(exe),str(ROOT/'build/Elanvr_OpenForBusiness.dll'),str((ROOT/'local_refs').resolve())],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;print(r.stdout.strip());compiled=r.stdout.strip()
 proof=dict(status='PASS',result=result,compiled_probe=compiled,assembly_sha256=sha(ROOT/'build/Elanvr_OpenForBusiness.dll'),negative_controls=bad,native_game_executed=False,sources={str(p.relative_to(ROOT)):sha(p)for p in [*files,probe,Path(__file__)]},limitations=['Native object rendering, position-to-lot resolution and mode events are simulated','World cache and inherited parent cache are distinct in this boundary, matching the native GameObject implementation','Visual and save-load behavior still need TS3 validation'])
 (S/'recovery_verification.json').write_text(json.dumps(proof,indent=2)+'\n',encoding='utf8');print('Negative controls rejected:',len(bad))
if __name__=='__main__':main()
