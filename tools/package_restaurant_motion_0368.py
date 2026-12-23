"""0.36.8 (cook and tray pick-up without vibration, contacts kept) on the EXACT
0.36.7 package.

Replaces the three cook body CLIPs and the tray pick-up CLIP (same instances,
events, actors and frame counts): corrected 0.34 re-conversion whose left
arm is re-solved onto the accepted legacy hand path while the original ANIM
declares the object contact (tools/fix_cook_contact_0367.py). The DLL, graphs, props, STBL and
every other resource stay byte-identical. One complete .package; no DLL in
Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,io
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import package_workbenches_0350 as writer
from dbpf import read_resource
S=Path('D:/TS3_Modding_Build/OFB/restaurant_motion_0_36_8');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.8')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.7/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='2607c8fa741f438a840da11643f389c14e98e3c52d689caabea4f4dbb5f4dfdb'
ASSETS=B/'local_ts3_restaurant_motion_0368';CLIP=0x6b20c4f3
# Kept legacy: cook x3 (only legacy holds the fry-pan handle) and the strong
# lecture (legacy pads it to its partner's 88 frames; no added jitter).
EXCLUDE={'a_elanvrOFB_soc_talkLectureStrong_loop1xTalkIForbid_x'}
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def assets():
 import measure_clip_jitter_0367 as jit
 ASSETS.mkdir(exist_ok=True);res=[]
 sources={'a_elanvrOFB_industrialStove_cook_version1_x':B/'local_ts3_restaurant_completion','a_elanvrOFB_industrialStove_cook_version2_x':B/'local_ts3_restaurant_completion',
  'a_elanvrOFB_industrialStove_cook_version3_x':B/'local_ts3_restaurant_completion','a_elanvrOFB_servingTray_pickUp_x':B/'local_ts3_restaurant_motion_0367'}
 for r in json.loads((B/'build/motion_0368/reconverted.json').read_text()):
  src=B/'build/motion_0368'/r['file'];dst=ASSETS/r['file'];shutil.copy2(src,dst);prev=sources[r['name']]/r['file']
  jb=jit.measure(prev);ja=jit.measure(dst)
  res.append(dict(type=CLIP,group=0,instance=r['instance'],name=r['name'],file=r['file'],sha256=sha(dst),replaces_sha256=sha(prev),
   jitter_before=dict(jerk_p95_mm=jb['jerk_p95_mm'],ang_p95_deg=jb['ang_p95_deg']),jitter_after=dict(jerk_p95_mm=ja['jerk_p95_mm'],ang_p95_deg=ja['ang_p95_deg'])))
 dump(ASSETS/'manifest.json',dict(version='0.36.8',purpose='Cook v1-3 and tray pick-up without per-frame IK noise; object contact kept on the accepted legacy hand path.',resources=res,
  builder=['tools/reconvert_restaurant_scenes_0367.py','tools/fix_cook_contact_0367.py'],in_game_tested=False))
 return res
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE);res=assets();extra={}
 import verify_ticket_0_21_2  # noqa: imported for parity with other packagers
 from s3py.animation import ClipResource
 for r in res:
  key=next(k for k in original if k[0]==CLIP and k[2]==r['instance'])
  installed=read_resource(BASE,original[key]);assert hashlib.sha256(installed).hexdigest()==r['replaces_sha256'],r['name']
  raw=(ASSETS/r['file']).read_bytes()
  def ev(b):
   c=ClipResource();c.read(io.BytesIO(b));return sorted((e.id,round(e.time_code,3))for e in c.event_table.events),c.actor_name,c.clip.max_frame_count
  assert ev(raw)==ev(installed),('event/actor/frames contract',r['name'])
  extra[key]=raw
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 base={k:e for k,e in original.items()if k not in extra}
 writer.BASE=BASE;writer.pack(base,extra,None,None,pending)
 count=writer.round_trip(pending,base,extra,None,None);assert count==len(original)
 prior=json.loads(BASE.with_suffix('.manifest.json').read_text(encoding='utf8'))
 report=dict(status='PASS',version='0.36.8',package_sha256=sha(pending),assembly_sha256=prior['assembly_sha256'],assembly_unchanged=True,resources=count,replaced_resources=len(extra),added_resources=0,
  unchanged_previous_resources=len(original)-len(extra),base=str(BASE),base_sha256=BASEHASH,regression_suites=prior['regression_suites'],native_game_executed=False,
  production_source_hashes=prior['production_source_hashes'],replaced_clips=[dict(name=r['name'],instance=r['instance'],sha256=r['sha256'],replaces_sha256=r['replaces_sha256'],jitter_before=r['jitter_before'],jitter_after=r['jitter_after'])for r in res],
  limits=['Clips verified frame by frame against the TS2 source and with TS3-mesh renders; in-game blending and contacts need validation.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report);S.mkdir(parents=True,exist_ok=True);dump(S/'delivery.json',report)
 doc=B/'docs/RESTAURANTE_ANIMACIONES_0_36_8.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 pv=R/'previews';pv.mkdir(exist_ok=True)
 for f in [B/'build/previews_0367/ElanvrOFBRestaurantCook1_compare.png',B/'build/previews_0367/cocinar_fotograma_a_fotograma_antes_despues.gif']:
  if f.exists():shutil.copy2(f,pv/f.name)
 print('PASS:',count,'resources;',len(extra),'CLIP replaced; DLL and all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
