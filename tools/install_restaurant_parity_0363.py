"""Install the single complete 0.36.3 package (TS3 must be closed).

The installed 0.36.2 must match its release hash before replacement; the
release folder keeps it as rollback. scriptCache is moved aside (not deleted)
as in previous installers. No DLL is written to Overrides.
"""
from pathlib import Path
import json,shutil,subprocess,os,hashlib
from datetime import datetime,timezone,timedelta
S=Path('D:/TS3_Modding_Build/OFB/restaurant_parity_0_36_3');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.3');GAME=Path('D:/Sims 3 Saves/Los Sims 3');TARGET=GAME/'Mods/Packages/Elanvr_OpenForBusiness_TS3.package'
def sha(p):
 h=hashlib.sha256()
 with p.open('rb')as f:
  for b in iter(lambda:f.read(1<<20),b''):h.update(b)
 return h.hexdigest()
def closed():
 p=subprocess.run(['powershell.exe','-NoProfile','-Command','if(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue){exit 9}else{exit 0}'],capture_output=True);assert p.returncode==0,'TS3 is open; installation not performed'
def main():
 closed();report=json.loads((R/'Elanvr_OpenForBusiness_TS3.manifest.json').read_text(encoding='utf8'));package=R/'Elanvr_OpenForBusiness_TS3.package';backup=Path(report['base'])
 assert report['status']=='PASS'and report['regression_suites']==59 and sha(package)==report['package_sha256']
 assert sha(TARGET)==sha(backup)==report['base_sha256'],'Installed package is not the exact 0.36.2 base'
 overrides=GAME/'Mods/Overrides';assert not any(overrides.glob('Elanvr_OpenForBusiness*.dll'))if overrides.exists()else True
 pending=TARGET.with_suffix('.package.update-0363');assert not pending.exists();shutil.copy2(package,pending);assert sha(pending)==report['package_sha256'];closed();os.replace(pending,TARGET);assert sha(TARGET)==report['package_sha256']
 cache=GAME/'scriptCache.package';cache_backup=None
 if cache.exists():
  cache_backup=S/'cache_previous/scriptCache.package';cache_backup.parent.mkdir(exist_ok=True);assert not cache_backup.exists();os.replace(cache,cache_backup)
 receipt=dict(version='0.36.3',installed_package=str(TARGET),installed_sha256=sha(TARGET),backup=str(backup),backup_sha256=report['base_sha256'],game_was_closed=True,in_game_tested=False,saves_changed=False,script_cache_preserved_at=str(cache_backup)if cache_backup else None,installed_at=datetime.now(timezone(timedelta(hours=-6))).isoformat())
 for p in [S/'installation.json',R/'installation.json']:p.write_text(json.dumps(receipt,indent=2)+'\n',encoding='utf8')
 print('Installed 0.36.3; SHA256 re-read from target; rollback 0.36.2 kept; saves unchanged.')
if __name__=='__main__':main()
