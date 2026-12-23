"""Install the single complete 0.38.44 package (Servo need cheats and native tooltips) over the exact installed 0.38.43 (TS3 must be closed).

The installed package must match the 0.38.43 release hash before replacement; the 0.38.43
release folder keeps it as rollback. The DLL changes, so scriptCache and compositorCache are moved aside (never deleted). No DLL is written to Overrides.
Saves are not touched. .project/current_release.json is updated (the bench checks it).
"""
from pathlib import Path
import json,shutil,subprocess,os,hashlib
from datetime import datetime,timezone,timedelta
B=Path(__file__).resolve().parents[1]
S=Path('D:/TS3_Modding_Build/OFB/servo_cheats_0_38_44');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.44');PREV=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.43/Elanvr_OpenForBusiness_TS3.package');GAME=Path('D:/Sims 3 Saves/Los Sims 3');TARGET=GAME/'Mods/Packages/Elanvr_OpenForBusiness_TS3.package'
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
 assert not Path('D:/TS3_Modding_Diagnostics/test_bench/ACTIVE_RUN.json').exists(),'a bench run is active'
 assert sha(TARGET)==sha(backup),'Installed package is not the exact 0.38.43 release'
 overrides=GAME/'Mods/Overrides';assert not any(overrides.glob('Elanvr_OpenForBusiness*.dll'))if overrides.exists()else True
 pending=TARGET.with_suffix('.package.update-03844');assert not pending.exists();shutil.copy2(package,pending);assert sha(pending)==report['package_sha256'];closed();os.replace(pending,TARGET);assert sha(TARGET)==report['package_sha256']
 moved={}
 for name in['scriptCache.package','compositorCache.package']:
  cache=GAME/name
  if cache.exists():
   dest=S/'cache_previous_03844'/name;dest.parent.mkdir(exist_ok=True,parents=True);assert not dest.exists();os.replace(cache,dest);moved[name]=str(dest)
 receipt=dict(version='0.38.44',installed_package=str(TARGET),installed_sha256=sha(TARGET),backup=str(backup),backup_sha256=sha(backup),game_was_closed=True,in_game_tested=report['native_game_executed']+'; user validation pending',saves_changed=False,caches_moved_aside_not_deleted=moved,installed_at=datetime.now(timezone(timedelta(hours=-6))).isoformat())
 for p in [S/'installation.json',R/'installation.json']:p.write_text(json.dumps(receipt,indent=2)+'\n',encoding='utf8')
 cr=B/'.project/current_release.json';cur=json.loads(cr.read_text(encoding='utf8'))
 cur.update(version='0.38.44',package=str(package).replace('\\','/'),sha256=report['package_sha256'],assembly_version='0.38.44.0',in_game_tested=False,installation=receipt,
  booth_romance_status='03816_bench_pass',business_travel_status='03818_bench_pass',business_devices_status='03826_bench_pass',staff_picker_status='03827_bench_pass',staff_window_status='03828_bench_pass',staff_fixes_status='03829_bench_pass',staff_posts_status='03830_bench_pass',staff_jobs_status='03831_bench_pass',hire_window_status='03832_bench_pass',town_bar_status='03837_bench_pass',formal_job_status='03839_bench_pass',staff_cap_status='03840_bench_pass',ts2_gaps_status='03841_bench_pass',conversation_scale_status='03842_bench_pass',servo_occult_status='03843_bench_pass',servo_cheats_status='03844_bench_pass')
 cr.write_text(json.dumps(cur,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
 print('Installed 0.38.44; SHA256 re-read from target; rollback 0.38.43 kept; caches moved aside:',moved,'; saves unchanged.')
if __name__=='__main__':main()
