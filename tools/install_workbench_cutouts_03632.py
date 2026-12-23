"""Install the single complete 0.36.32 package over the exact installed 0.36.31 (TS3 must be closed).

The installed 0.36.30 must match its release hash before replacement; the
release folder keeps it as rollback. scriptCache is moved aside (not deleted)
as in previous installers, and so is compositorCache.package: it holds the old
DXT1 composites without cutouts, which TS3 would otherwise keep reusing. No DLL is written to Overrides.
"""
from pathlib import Path
import json,shutil,subprocess,os,hashlib
from datetime import datetime,timezone,timedelta
S=Path('D:/TS3_Modding_Build/OFB/workbench_cutouts_0_36_32');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.32');PREV=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.31/Elanvr_OpenForBusiness_TS3.package');GAME=Path('D:/Sims 3 Saves/Los Sims 3');TARGET=GAME/'Mods/Packages/Elanvr_OpenForBusiness_TS3.package'
def sha(p):
 h=hashlib.sha256()
 with p.open('rb')as f:
  for b in iter(lambda:f.read(1<<20),b''):h.update(b)
 return h.hexdigest()
def closed():
 p=subprocess.run(['powershell.exe','-NoProfile','-Command','if(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue){exit 9}else{exit 0}'],capture_output=True);assert p.returncode==0,'TS3 is open; installation not performed'
def main():
 closed();report=json.loads((R/'Elanvr_OpenForBusiness_TS3.manifest.json').read_text(encoding='utf8'));package=R/'Elanvr_OpenForBusiness_TS3.package';backup=PREV
 assert report['status']=='PASS'and report['regression_suites']==59 and sha(package)==report['package_sha256']
 assert sha(TARGET)==sha(backup),'Installed package is not the exact 0.36.31 release'
 overrides=GAME/'Mods/Overrides';assert not any(overrides.glob('Elanvr_OpenForBusiness*.dll'))if overrides.exists()else True
 pending=TARGET.with_suffix('.package.update-03632');assert not pending.exists();shutil.copy2(package,pending);assert sha(pending)==report['package_sha256'];closed();os.replace(pending,TARGET);assert sha(TARGET)==report['package_sha256']
 moved={}
 for name in['scriptCache.package','compositorCache.package']:
  cache=GAME/name
  if cache.exists():
   dest=S/'cache_previous_03632'/name;dest.parent.mkdir(exist_ok=True,parents=True);assert not dest.exists();os.replace(cache,dest);moved[name]=str(dest)
 receipt=dict(version='0.36.32',installed_package=str(TARGET),installed_sha256=sha(TARGET),backup=str(backup),backup_sha256=sha(backup),game_was_closed=True,in_game_tested=False,saves_changed=False,caches_moved_aside_not_deleted=moved,installed_at=datetime.now(timezone(timedelta(hours=-6))).isoformat())
 for p in [S/'installation.json',R/'installation.json']:p.write_text(json.dumps(receipt,indent=2)+'\n',encoding='utf8')
 print('Installed 0.36.32; SHA256 re-read from target; rollback 0.36.31 kept; caches moved aside:',moved,'; saves unchanged.')
if __name__=='__main__':main()
