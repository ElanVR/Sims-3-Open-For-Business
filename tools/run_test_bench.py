"""OFB Test Bench runner: test real TS3 interactions without touching saves.

  python tools/run_test_bench.py --scenarios pickup_carry[,cook,...] [--base-save "Testing Island.sims3"]

1. Requires TS3 closed and the installed package == .project/current_release.json.
2. Builds the lab package (tools/build_test_bench.py) and copies the base save to
   a disposable Elanvr_OFB_Auto_<run>.sims3 (base save hashes checked before/after).
3. Temporarily replaces the installed package with the lab package (production
   copy kept in the run folder; ACTIVE_RUN.json allows recovery after a crash).
4. Launches TS3W.exe. The lab DLL loads the copy from the main menu, spawns its
   own Sims/objects, runs the scenarios, logs everything to OFBDEBUG and quits
   WITHOUT saving. Logs are archived live; the TS3 window is recorded with ffmpeg
   from READY to RESULT.
5. Always: stops only its own TS3 process if needed, restores the production
   package and verifies its SHA256, moves the lab scriptCache aside, deletes the
   copy (unless --keep-fixture), writes run.json and a contact sheet.
Output: D:/TS3_Modding_Diagnostics/test_bench/<run>/
"""
import argparse,ctypes,ctypes.wintypes as wt,hashlib,json,os,shutil,subprocess,sys,time,re
from datetime import datetime
from pathlib import Path
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import build_test_bench as lab
GAME=Path('D:/Sims 3 Saves/Los Sims 3');SAVES=GAME/'Saves';INSTALLED=GAME/'Mods/Packages/Elanvr_OpenForBusiness_TS3.package'
EXE=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/Game/Bin/TS3W.exe');ROOT=lab.ROOT;ACTIVE=ROOT/'ACTIVE_RUN.json';TESTWORLD='Elanvr_OFB_TestWorld.sims3'
def sha(p):
 h=hashlib.sha256()
 with open(p,'rb')as f:
  for b in iter(lambda:f.read(1<<20),b''):h.update(b)
 return h.hexdigest()
def tree_hashes(folder):return {p.name:sha(p)for p in sorted(Path(folder).iterdir())if p.is_file()}
def ts3_running():
 out=subprocess.run(['tasklist','/FO','CSV','/NH'],capture_output=True,text=True).stdout.lower()
 return any(n in out for n in ['"ts3w.exe"','"ts3.exe"'])
def window_title(pid):
 u=ctypes.windll.user32;found=[]
 @ctypes.WINFUNCTYPE(wt.BOOL,wt.HWND,wt.LPARAM)
 def cb(h,l):
  p=wt.DWORD();u.GetWindowThreadProcessId(h,ctypes.byref(p))
  if p.value==pid and u.IsWindowVisible(h):
   n=u.GetWindowTextLengthW(h)
   if n:
    buf=ctypes.create_unicode_buffer(n+1);u.GetWindowTextW(h,buf,n+1);found.append(buf.value)
  return True
 u.EnumWindows(cb,0);return found[0] if found else None
def error_dialogs(pid):
 """Visible message boxes (#32770) owned by the TS3 process: title + texts."""
 u=ctypes.windll.user32;found=[]
 def text(h):
  n=u.GetWindowTextLengthW(h);buf=ctypes.create_unicode_buffer(n+1);u.GetWindowTextW(h,buf,n+1);return buf.value
 def cls(h):
  buf=ctypes.create_unicode_buffer(64);u.GetClassNameW(h,buf,64);return buf.value
 @ctypes.WINFUNCTYPE(wt.BOOL,wt.HWND,wt.LPARAM)
 def top(h,l):
  p=wt.DWORD();u.GetWindowThreadProcessId(h,ctypes.byref(p))
  if p.value==pid and u.IsWindowVisible(h) and cls(h)=='#32770':
   parts=[]
   @ctypes.WINFUNCTYPE(wt.BOOL,wt.HWND,wt.LPARAM)
   def child(c,l2):
    t=text(c)
    if t and cls(c)!='Button':parts.append(t)
    return True
   u.EnumChildWindows(h,child,0);found.append(text(h)+': '+' | '.join(parts))
  return True
 u.EnumWindows(top,0);return found
def recover():
 """Restore production after an interrupted run (TS3 must be closed)."""
 if not ACTIVE.exists():return False
 st=json.loads(ACTIVE.read_text(encoding='utf8'))
 if ts3_running():raise SystemExit('A previous bench run is still active and TS3 is open; close TS3 and rerun to restore production.')
 backup=Path(st['production_backup'])
 if sha(INSTALLED)!=st['production_sha256']:
  assert sha(backup)==st['production_sha256'],'production backup corrupt'
  tmp=INSTALLED.with_suffix('.package.restore');shutil.copy2(backup,tmp);os.replace(tmp,INSTALLED)
 assert sha(INSTALLED)==st['production_sha256'];fx=SAVES/st['fixture']
 if fx.exists() and re.fullmatch(r'Elanvr_OFB_Auto_[A-Za-z0-9_]+\.sims3',fx.name):shutil.rmtree(fx)
 ACTIVE.unlink();print('Recovered production package from interrupted run',st['run']);return True
def main():
 ap=argparse.ArgumentParser(description=__doc__,formatter_class=argparse.RawDescriptionHelpFormatter)
 ap.add_argument('--scenarios',default='');ap.add_argument('--base-save',default=None)
 ap.add_argument('--prepare-world',action='store_true',help='build the clean test world (%s) from --base-save (default Testing Island)'%TESTWORLD)
 ap.add_argument('--timeout',type=int,default=1200);ap.add_argument('--attempts',type=int,default=3);ap.add_argument('--ready-timeout',type=int,default=480);ap.add_argument('--keep-fixture',action='store_true')
 a=ap.parse_args()
 recover()
 if ts3_running():raise SystemExit('TS3 is running: close it first (the bench never touches a live session).')
 release=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'))
 if sha(INSTALLED)!=release['sha256']:raise SystemExit('Installed package is not the current release %s'%release['version'])
 if not a.prepare_world and not a.scenarios:raise SystemExit('--scenarios is required (or --prepare-world)')
 # Tests run on the clean world when it exists; it is (re)built from Testing Island.
 if a.base_save is None:a.base_save='Testing Island.sims3' if a.prepare_world or not (SAVES/TESTWORLD).is_dir() else TESTWORLD
 base=SAVES/a.base_save
 if not base.is_dir():raise SystemExit('Base save not found: %s'%base)
 run=datetime.now().strftime('%Y%m%d_%H%M%S');fixture='Elanvr_OFB_Auto_%s.sims3'%run;out=ROOT/run
 start_build=time.time();manifest=lab.build(fixture,[s.strip()for s in a.scenarios.split(',')if s.strip()],run,INSTALLED,'prepare' if a.prepare_world else 'test')
 built_at=time.time();print('lab built in %.0fs'%(built_at-start_build),flush=True);logs=out/'logs';logs.mkdir()
 base_hashes=tree_hashes(base);fx=SAVES/fixture;shutil.copytree(base,fx)
 assert tree_hashes(fx)==base_hashes,'fixture copy mismatch'
 backup=out/'production_backup.package';shutil.copy2(INSTALLED,backup);assert sha(backup)==release['sha256']
 receipt=dict(run=run,fixture=fixture,base_save=str(base),scenarios=manifest['scenarios'],production_version=release['version'],production_sha256=release['sha256'],
  production_backup=str(backup),lab_package_sha256=manifest['lab_package_sha256'],started=datetime.now().isoformat(),result='RUNNING')
 ACTIVE.write_text(json.dumps(receipt,indent=2),encoding='utf8')
 proc=rec=None;video=out/'bench.mp4';seen={};start=time.time();ready_at=result_at=None;result=None;stage=[]
 try:
  tmp=INSTALLED.with_suffix('.package.lab');shutil.copy2(manifest['lab_package'],tmp);os.replace(tmp,INSTALLED)
  assert sha(INSTALLED)==manifest['lab_package_sha256']
  cache=GAME/'scriptCache.package'
  if cache.exists():os.replace(cache,out/'scriptCache_before.package')
  # TS3W.exe carries the user's "run as administrator" compatibility flag; the
  # bench runs this one process as the invoking user (setting left untouched).
  def launch():
   p=subprocess.Popen([str(EXE)],cwd=str(EXE.parent),env=dict(os.environ,__COMPAT_LAYER='RunAsInvoker'))
   receipt['pid']=p.pid;receipt['attempts']=receipt.get('attempts',0)+1;print('TS3 started; pid',p.pid,'attempt',receipt['attempts'],'fixture',fixture,flush=True);return p,time.time()
  def kill(p):
   p.kill()
   try:p.wait(60)
   except Exception:pass
   for _ in range(30):
    if not ts3_running():break
    time.sleep(1)
  proc,launched=launch();receipt['startup_failures']=[]
  deadline=start+a.timeout
  while time.time()<deadline:
   # Startup failures (e.g. "El dispositivo 0 no puede ejecutar este titulo",
   # a crash dialog, or no READY in time): force-close our TS3 and relaunch.
   if ready_at is None:
    why=None
    try:
     d=error_dialogs(proc.pid)
     if d:why='dialog: '+' / '.join(d)
    except Exception:pass
    if why is None and proc.poll() is not None:why='exited before READY (code %s)'%proc.returncode
    if why is None and time.time()-launched>a.ready_timeout:why='no READY after %ds'%a.ready_timeout
    if why:
     print('startup failure:',why,flush=True);receipt['startup_failures'].append(dict(attempt=receipt['attempts'],reason=why,at=datetime.now().isoformat()))
     if proc.poll() is None:kill(proc)
     cache=GAME/'scriptCache.package'
     if cache.exists():os.replace(cache,out/('scriptCache_failed_%d.package'%receipt['attempts']))
     if receipt['attempts']>=a.attempts:break
     time.sleep(3);proc,launched=launch();stage=[];continue
   for pat in ['ScriptError_*.xml','OFBDebug_Export_*.xml']:
    for p in GAME.glob(pat):
     try:
      st=p.stat()
      if st.st_mtime<start-2:continue
      key=(p.name,st.st_mtime_ns,st.st_size)
      if seen.get(p.name)==key:continue
      # 26/12/2026: a long batch passes 32 MB; then only the tail is read for the result (the full log is moved at the end).
      if st.st_size>32*1024*1024:
       with p.open('rb')as h:h.seek(-262144,2);raw=h.read()
       seen[p.name]=key;m=re.search(r'RESULT; ([A-Z]+); ([^<&]*)',raw.decode('utf8','replace'))
       if m and result is None:result=m.group(1);receipt['detail']=m.group(2);result_at=time.time();print('RESULT',result,m.group(2),flush=True)
       continue
      raw=p.read_bytes();seen[p.name]=key
      if b'OFB_Bench' not in raw and b'BENCH' not in raw and b'OpenForBusiness' not in raw:continue
      (logs/p.name).write_bytes(raw);text=raw.decode('utf8','replace')
      for s in re.findall(r'OFB_BenchProgress[^>]*stage="([^"]+)"',text):
       if s not in stage:stage.append(s);print('stage',s,flush=True)
      if ready_at is None and 'READY; run='+run in text:
       ready_at=time.time();print('bench READY',flush=True)
      m=re.search(r'RESULT; ([A-Z]+); ([^<&]*)',text)
      if m and result is None:result=m.group(1);receipt['detail']=m.group(2);result_at=time.time();print('RESULT',result,m.group(2),flush=True)
     except OSError:pass
   if ready_at and rec is None:
    title=window_title(proc.pid)
    if title:
     rec=subprocess.Popen(['ffmpeg','-loglevel','error','-y','-f','gdigrab','-draw_mouse','0','-framerate','30','-i','title='+title,'-vf','crop=trunc(iw/2)*2:trunc(ih/2)*2','-c:v','libx264','-preset','ultrafast','-crf','26','-pix_fmt','yuv420p',str(video)],stdin=subprocess.PIPE)
     receipt['video_started']=datetime.now().isoformat();receipt['window_title']=title;print('recording',title,flush=True)
   if rec and result_at and time.time()-result_at>4 and rec.poll() is None:
    rec.communicate(b'q',timeout=30);receipt['video_stopped']=datetime.now().isoformat();print('recording stopped',flush=True)
   if proc.poll() is not None:break
   if result_at and time.time()-result_at>120:break
   time.sleep(0.5)
 finally:
  if rec and rec.poll() is None:
   try:rec.communicate(b'q',timeout=30)
   except Exception:rec.kill()
  if proc and proc.poll() is None:
   receipt['forced_termination']=True;proc.terminate()
   try:proc.wait(60)
   except Exception:proc.kill()
  elif proc:receipt['exit_code']=proc.returncode
  for _ in range(30):
   if not ts3_running():break
   time.sleep(1)
  tmp=INSTALLED.with_suffix('.package.restore');shutil.copy2(backup,tmp);os.replace(tmp,INSTALLED)
  receipt['production_restored']=sha(INSTALLED)==release['sha256']
  receipt['lab_build_seconds']=round(built_at-start_build,1)
  cache=GAME/'scriptCache.package'
  if cache.exists():os.replace(cache,out/'scriptCache_lab.package')
  # Move (not copy) this run's debug logs and ScriptError/bench markers out of the game folder on C: (14/12/2026: 348
  # left-behind logs had filled C:). The run folder on D: keeps them.
  for pat in ['OFBDebug_Export_*.xml','ScriptError_*.xml']:
   for p in GAME.glob(pat):
    try:
     if p.stat().st_mtime>=start-2:shutil.move(str(p),str(logs/p.name))
    except OSError as e:print('WARNING: log not moved',p.name,e,flush=True)
  if a.prepare_world and result=='PASS' and fx.exists():
   # The prepared copy (saved in game) becomes the clean test world.
   world=SAVES/TESTWORLD
   if world.exists():shutil.rmtree(world)
   os.replace(fx,world);receipt['test_world']=str(world);print('clean test world saved:',world,flush=True)
  elif not a.keep_fixture and fx.exists():shutil.rmtree(fx)
  receipt['base_save_unchanged']=tree_hashes(base)==base_hashes
  receipt.update(result=result or 'NO_RESULT',stages=stage,finished=datetime.now().isoformat(),video=str(video)if video.exists()else None,logs=sorted(p.name for p in logs.iterdir()))
  (out/'run.json').write_text(json.dumps(receipt,indent=2),encoding='utf8')
  if receipt['production_restored']:
   if ACTIVE.exists():ACTIVE.unlink()
   # 750 MB each; the lab DLL, sources and manifest stay for reproducibility.
   for big in [backup,Path(manifest['lab_package'])]:
    if big.exists():big.unlink()
 receipt['video_ok']=video.exists() and video.stat().st_size>0
 if not receipt['video_ok']:print('WARNING: no video recorded',flush=True)
 else:
  subprocess.run(['ffmpeg','-loglevel','error','-y','-i',str(video),'-vf','fps=1,scale=320:-1,tile=8x6','-frames:v','1',str(out/'contact_sheet.png')])
 print(json.dumps(receipt,indent=2))
 if not receipt['production_restored']:raise SystemExit('PRODUCTION PACKAGE NOT RESTORED - see ACTIVE_RUN.json')
if __name__=='__main__':main()
