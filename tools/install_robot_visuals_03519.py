"""Atomic closed-game install or rollback of the complete package. No save edits."""
from pathlib import Path
import hashlib,json,os,shutil,subprocess,argparse
from datetime import datetime,timezone,timedelta
S=Path('D:/TS3_Modding_Build/OFB/robot_split_0_35_19');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.19');GAME=Path('D:/Sims 3 Saves/Los Sims 3');TARGET=GAME/'Mods/Packages/Elanvr_OpenForBusiness_TS3.package';BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.18/Elanvr_OpenForBusiness_TS3.package');BASE_HASH='5d435054d37c55a93bf2c63a13b8a550c8cd63407ab14532164f432d425c20d9'
def sha(p):
 h=hashlib.sha256()
 with p.open('rb')as f:
  for b in iter(lambda:f.read(1<<20),b''):h.update(b)
 return h.hexdigest()
def closed():
 r=subprocess.run(['powershell.exe','-NoProfile','-Command','if(Get-Process -Name TS3,TS3W -ErrorAction SilentlyContinue){exit 9}else{exit 0}'],capture_output=True,text=True);assert r.returncode==0,'TS3 is open: no installation performed'
def main():
 p=argparse.ArgumentParser();p.add_argument('--rollback',action='store_true');a=p.parse_args();closed()
 m=json.loads((R/'Elanvr_OpenForBusiness_TS3.manifest.json').read_text());candidate=R/'Elanvr_OpenForBusiness_TS3.package';assert m['status']=='PASS' and m['resources']==6996 and m['unchanged_previous_resources']==6988 and m['regression_suites']==59
 assert sha(candidate)==m['package_sha256'] and sha(BASE)==BASE_HASH
 source,expected,old=(BASE,BASE_HASH,m['package_sha256'])if a.rollback else(candidate,m['package_sha256'],BASE_HASH)
 assert sha(TARGET)==old,'Installed package changed; refusing to overwrite an unknown version'
 pending=TARGET.with_suffix('.package.update-03519');assert not pending.exists();shutil.copy2(source,pending);assert sha(pending)==expected;closed();os.replace(pending,TARGET);assert sha(TARGET)==expected
 cache=GAME/'scriptCache.package';cache_backup=None
 if cache.exists():
  cache_backup=S/('cache_rollback'if a.rollback else'cache_previous')/'scriptCache.package';cache_backup.parent.mkdir(exist_ok=True);assert not cache_backup.exists();os.replace(cache,cache_backup)
 report=dict(version='0.35.18'if a.rollback else'0.35.19',installed_package=str(TARGET),installed_sha256=expected,backup=str(candidate if a.rollback else BASE),installed_at=datetime.now(timezone(timedelta(hours=-6))).isoformat(),game_was_closed=True,in_game_tested=False,saves_changed=False,script_cache_preserved_at=str(cache_backup)if cache_backup else None)
 name='rollback.json'if a.rollback else'installation.json'
 for folder in [S,R]:(folder/name).write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
 print(json.dumps(report,indent=2))
if __name__=='__main__':main()
