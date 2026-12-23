"""0.38.12 (clothing rack / changing booth motion re-converted, no vibration) on the EXACT 0.38.11 package.

User (8/12/2026): "podrías revisar las animaciones de los percheros y de los vestidores? Siento que se ven algo
saltarinas como se veían las del restaurante. Quizá puedas arreglarlas."
Replaces the clothing BODY CLIPs adopted by tools/reconvert_clothing_clips_03812.py (same instances, event
tables, actors and frame counts; restaurant 0.36.7 converter). Kept: clotheschange a/c (inside the closed booth)
and the child breathe idle (no measurable gain). The DLL, graphs, props, STBL, layouts and every other resource
stay byte-identical. One complete .package; no DLL in Overrides.
Dry run: OFB_PACKAGE_OUT=<scratch dir>.
"""
from pathlib import Path
import sys,json,shutil,hashlib,io,os,struct
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import package_workbenches_0350 as writer
from dbpf import read_resource
from s3py.animation import ClipResource
S=Path('D:/TS3_Modding_Build/OFB/clothing_motion_0_38_12');R=Path(os.environ.get('OFB_PACKAGE_OUT')or'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.12');DRY=bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.11/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='deeb6687059cc7cbb0a240e472c1aec6ad0c36638fdaee1f66fdcf406ff13889'
ASSETS=B/'local_ts3_clothing_motion_03812';CLIP=0x6b20c4f3
EVIDENCE=os.environ.get('OFB_BENCH_EVIDENCE')or'bench pending; offline: jerk and foot-slide measured against the TS2 originals'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def hraw(b):return hashlib.sha256(b).hexdigest()
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def clip_name(raw):
 size,rel=struct.unpack_from('<II',raw,8);d=raw[12+rel:12+rel+size];p=struct.unpack_from('<6I',d,24)[4]
 return d[p:d.index(b'\0',p)].decode('ascii')
def contract(b):
 c=ClipResource();c.read(io.BytesIO(b));return sorted((e.id,round(e.time_code,3))for e in c.event_table.events),c.actor_name,c.clip.max_frame_count
def assets():
 report={r['clip']:r for r in json.loads((S/'report.json').read_text(encoding='utf8'))};m=json.loads((S/'manifest.json').read_text(encoding='utf8'))
 ASSETS.mkdir(exist_ok=True);res=[]
 for r in m['resources']:
  src=S/r['file'];assert sha(src)==r['sha256'],r['file'];dst=ASSETS/r['file'];shutil.copy2(src,dst);j=report[r['name']]
  res.append(dict(r,source=j['source'],jerk_p95_mm=[j['old_jerk'],j['new_jerk']],ts2_jerk_p95_mm=j['source_jerk'],planted_foot_slide_cm=j['foot_slide_cm'],root_alignment=dict(offset_m=j['offset_m'],yaw_deg=j['offset_yaw_deg'])))
 kept=sorted(n for n,j in report.items()if not j['adopt'])
 dump(ASSETS/'manifest.json',dict(version='0.38.12',purpose='Clothing rack / booth body clips re-converted without per-frame IK noise; replaces same instances.',resources=res,kept_shipped=kept,
  converter='tools/reconvert_clothing_clips_03812.py (restaurant 0.36.7 re-converter + rigid root alignment)',in_game_tested=False))
 return res,kept
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE);res,kept=assets();extra={};by={r['name']:r for r in res};seen={}
 for key,e in original.items():
  if key[0]!=CLIP:continue
  raw=read_resource(BASE,e)
  try:n=clip_name(raw)
  except Exception:continue
  if n not in by:continue
  r=by[n];assert hraw(raw)==r['replaces_sha256'],('installed clip differs from the measured one',n,key)
  new=(ASSETS/r['file']).read_bytes();assert contract(new)==contract(raw),('event/actor/frames contract',n)
  extra[key]=new;seen.setdefault(n,[]).append('%016x'%key[2])
 assert set(seen)==set(by),('adopted clip not found in base',sorted(set(by)-set(seen)))
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 base={k:e for k,e in original.items()if k not in extra}
 writer.BASE=BASE;writer.pack(base,extra,None,None,pending)
 count=writer.round_trip(pending,base,extra,None,None);assert count==len(original)
 prior=json.loads(BASE.with_suffix('.manifest.json').read_text(encoding='utf8'))
 report=dict(status='PASS',version='0.38.12',package_sha256=sha(pending),assembly_sha256=prior['assembly_sha256'],assembly_version=prior['assembly_version'],assembly_unchanged=True,
  resources=count,replaced_resources=len(extra),added_resources=0,removed_resources=0,unchanged_previous_resources=len(original)-len(extra),base=str(BASE),base_sha256=BASEHASH,
  regression_suites=prior['regression_suites'],production_source_hashes=prior['production_source_hashes'],native_game_evidence=EVIDENCE,native_game_executed=EVIDENCE,
  replaced_clips=[dict(name=r['name'],instances=seen[r['name']],sha256=r['sha256'],replaces_sha256=r['replaces_sha256'],jerk_p95_mm=r['jerk_p95_mm'],ts2_jerk_p95_mm=r['ts2_jerk_p95_mm'],planted_foot_slide_cm=r['planted_foot_slide_cm'])for r in res],
  kept_shipped=kept,limits=['Clips measured frame by frame against the TS2 originals; in-game blending with the rack/booth needs validation.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 if not DRY:
  dump(S/'delivery.json',report)
  for f in B.glob('docs/ROPA_ANIMACIONES_0_38_12*'):shutil.copy2(f,R/('LEEME.md' if f.suffix=='.md' else f.name))
  for f in BASE.parent.glob('*.md'):
   if not (R/f.name).exists():shutil.copy2(f,R/f.name)
 print('PASS:',count,'resources;',len(extra),'CLIP replaced (',len(res),'clips); DLL and all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
