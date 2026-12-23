"""Atomic complete-package replacement with the game closed; no save edits."""
from pathlib import Path
import hashlib,json,os,shutil,subprocess
from datetime import datetime,timezone,timedelta
S=Path('D:/TS3_Modding_Build/OFB/animation_priority_0_35_32');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.32');GAME=Path('D:/Sims 3 Saves/Los Sims 3');TARGET=GAME/'Mods/Packages/Elanvr_OpenForBusiness_TS3.package';BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.31/Elanvr_OpenForBusiness_TS3.package');BASE_HASH='9dde402c6a4696397b18293ed392878dc9ef16704b75ebf93a858be1f66ce2fb'
def sha(p):
 h=hashlib.sha256()
 with p.open('rb')as f:
  for b in iter(lambda:f.read(1<<20),b''):h.update(b)
 return h.hexdigest()
def closed():
 r=subprocess.run(['powershell.exe','-NoProfile','-Command','if(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue){exit 9}else{exit 0}'],capture_output=True,text=True);assert r.returncode==0,'TS3 is open; installation not performed'
def main():
 closed();m=json.loads((R/'Elanvr_OpenForBusiness_TS3.manifest.json').read_text());package=R/'Elanvr_OpenForBusiness_TS3.package';expected=m['package_sha256'];assert m['status']=='PASS' and m['resources']==7046 and m['unchanged_previous_resources']==7040 and m['regression_suites']==59
 assert sha(package)==expected and sha(BASE)==BASE_HASH and sha(TARGET)==BASE_HASH
 pending=TARGET.with_suffix('.package.update-03532');assert not pending.exists();shutil.copy2(package,pending);assert sha(pending)==expected;closed();os.replace(pending,TARGET);assert sha(TARGET)==expected
 cache=GAME/'scriptCache.package';cache_backup=None
 if cache.exists():
  cache_backup=S/'cache_previous/scriptCache.package';cache_backup.parent.mkdir(exist_ok=True);assert not cache_backup.exists();os.replace(cache,cache_backup)
 report=dict(version='0.35.32',installed_package=str(TARGET),installed_sha256=expected,backup=str(BASE),stable_rollback='D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.27/Elanvr_OpenForBusiness_TS3.package',installed_at=datetime.now(timezone(timedelta(hours=-6))).isoformat(),game_was_closed=True,in_game_tested=False,saves_changed=False,script_cache_preserved_at=str(cache_backup)if cache_backup else None)
 for p in [S/'installation.json',R/'installation.json']:p.write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
 print(json.dumps(report,indent=2))
if __name__=='__main__':main()
