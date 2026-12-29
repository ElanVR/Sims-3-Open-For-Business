"""0.40.13: script events that start and stop the original effects, added to the shipped clips at the TS2 times.

Only the event table grows; every curve of the 0.40.12 clip stays identical. Ids 52xxx, handled by src/SceneEffects.cs.
"""
from pathlib import Path
import sys,json,io,hashlib,struct,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B),str(B/'research/animations/vendor')]
from s3py.animation import ClipResource,EventSACS
from clip_verify import read_clip
from dbpf import read_index,read_resource
from ts2_reader import Package
from ts2_anim import decode
from build_effects_0413 import CUES
P=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.40.12/Elanvr_OpenForBusiness_TS3.package');PSHA='3fd29f60b9f081dad10408e8e6f4bd53709fc0e38c4e50827d85754f62255bb7'
OUT=Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_13/clips');CLIP=0x6B20C4F3
# Original clip -> shipped clips made from it (found through the manifests of every animation build).
CLIPS={'a-servo-poweron':'68d65f02b6bf8f8a',
 'a2a-makeoverchair-get-makee-start-2':'6579ef173d7d35b0',
 'a2a-makeoverchair-get-makee-stop-bad':'7eb3b16273fdc22d',
 'a2a-makeoverchair-get-makee-stop-good':'6eef8b97ef305dad',
 'a2a-sales-manipulate-sellee-accept':'4bd3308667f5228f',
 'a2a-sales-manipulate-sellee-reject':'3d1caa21d1a7494d',
 'a2a-sales-manipulate-seller-accept':'0a047bd67b386f42',
 'a2a-sales-manipulate-seller-reject':'4e1b0f8f060bb274',
 'a2c-sales-manipulate-seller-accept':'500f92bb39f263d8',
 'a2c-sales-manipulate-seller-reject':'346dc89bbdae7c52',
 'a2o-lemonadestand-makelemonade':'03ee60d9acf81e64',
 'a2o-waterwiggle-splash-loop01':'74537414cfae40dd',
 'a2o-waterwiggle-splash-stop':'2d58f690aea80984',
 'c2a-makeoverchair-get-makee-start-2':'e679ef173d7d35b0',
 'c2a-makeoverchair-get-makee-stop-bad':'fdb3b16273fdc22d',
 'c2a-makeoverchair-get-makee-stop-good':'edef8b97ef305dad',
 'c2a-sales-manipulate-sellee-accept':'f511014d02f4647c',
 'c2a-sales-manipulate-sellee-reject':'a20a23861e969a67',
 'c2o-lemonadestand-makelemonade':'9afc67ec3ab2ca0e',
 'c2o-twirlnwobble-spin-stopfail':'bcab6b46c70090e6 9d3cc75a5116332d',
 'c2o-twirlnwobble-throwup-start':'ab1937d033600ba1 92fab66841cfd4de',
 'c2o-twirlnwobble-throwup-stop':'b7ee9cb48fb6abfb d77f0e4226fe2a7e',
 'c2o-waterwiggle-splash-loop1':'f7537414cfae40dd',
 'c2o-waterwiggle-splash-stop':'ae58f690aea80984',
 'o-roverbot-cleanbot-clean':'6c911bf9317b7da0',
 'o-roverbot-cleanbot-malfunction':'640c8ff16e719f01',
 'o-roverbot-hydrobot-malfunction':'5be5100b73e9e234',
 'o-roverbot-hydrobot-water':'07e84e296cc3eb13',
 'o2a-kite-fly-loopelectrocute':'46a8d75125d02e6f',
 'o2a-lemonadestand-makelemonade':'4daab0727268c5c9',
 'o2a-toybench-build-getin':'2eba01377d3c0848',
 'o2a-toybench-build-getout':'3c1bd4c64e7548d9',
 'o2c-lemonadestand-makelemonade':'9fbe139bf4803067',
 'o2c-waterwiggle-start':'0033d6a94883e953 8333d6a94883e953',
 'o2c-waterwiggle-stop':'405beaf768103c41 c35beaf768103c41',
 'p2o-twirlnwobble-spin-stopfail':'bdab6b46c70090e6 9c3cc75a5116332d'}
# The brush of the seat belongs to the chair's own clip; here it rides on the customer's, which always plays with it.
BRUSH={'a2a-makeoverchair-get-makee-start-1':'o2a-makeoverchair-get-make-start-1','c2a-makeoverchair-get-makee-start-1':'o2c-makeoverchair-get-make-start-1'}
SALON=Path('D:/TS3_Modding_Build/OFB/salon_0_28_0/animations/manifest.json')
G=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP3/TSData/Res/3D')
def ts2_events(names):
 """clip -> [(ms, effect, slot, op)] of the original effect events (type 8)."""
 cache=OUT.parent/'ts2_effect_events.json'
 if cache.exists():
  out=json.loads(cache.read_text(encoding='utf8'))
  if set(names)<=set(out):return out
 left=set(names);out={}
 for f in sorted(G.glob('*0[0-9].package'))+sorted(G.glob('Sims1*.package')):
  p=Package(f)
  for e in p.entries:
   if e[0]!=0xFB00791E or not left:continue
   raw=p.read(e);m=re.search(rb'([\w\-]+)_anim',raw[:200]);n=m and m.group(1).decode().lower()
   if n not in left:continue
   left.discard(n);rows=[]
   for ev in decode(raw)['events']:
    if ev['type']==8:d=dict(l.split('=',1)for l in ev['text'].split('\n')if'='in l);rows.append((ev['time_ms'],d['effectName'].strip(),d['boneName'].strip(),d['op']))
   out[n]=rows
 assert not left,left;cache.write_text(json.dumps(out),encoding='utf8');return out
def cues(name,rows):
 table={(n.lower(),s):i for i,n,s,_ in CUES};out=[]
 for ms,fx,slot,op in rows:
  if fx=='285':fx='EP3_sellPopsAccept' # a number typed over the name in the original accept clip
  i=table[fx.lower(),slot];stop='Stop'in op;out.append((ms,i+stop,fx+('_stop'if stop else'')))
 return out
def add_events(raw,rows):
 c=ClipResource();c.read(io.BytesIO(raw));length=(c.clip.max_frame_count-1)*c.clip.frame_duration;have={e.id for e in c.event_table.events}
 for ms,i,name in rows:
  assert i not in have and ms/1000<=length+.05,(i,ms,length);e=EventSACS();e.id=i;e.name=name;e.time_code=min(ms/1000,length);c.event_table.events.append(e)
 c.event_table.events.sort(key=lambda e:e.time_code)
 # Splice the event table alone: rewriting the curves through the library would quantise them again.
 at={n:n+struct.unpack_from('<I',raw,n)[0]for n in(12,16,20,24,36)if struct.unpack_from('<I',raw,n)[0]};E,V=at[24],at[36];assert max(v for k,v in at.items()if k not in(24,36))<E<V,at
 old=ClipResource();old.read(io.BytesIO(raw));check=io.BytesIO(raw[:E]);check.seek(E);old.event_table.write(check);assert check.getvalue()[E:]==raw[E:E+len(check.getvalue())-E],'event table writer'
 end=len(check.getvalue());t=io.BytesIO(raw[:E]);t.seek(E);c.event_table.write(t);new=bytearray(t.getvalue())
 while(len(new)-end)%16:new+=b'\x7e'
 struct.pack_into('<I',new,36,V+len(new)-end-36);new=bytes(new)+raw[end:];back=ClipResource();back.read(io.BytesIO(new));assert back.vector==old.vector and len(back.event_table.events)==len(old.event_table.events)+len(rows)
 a,b=read_clip(raw),read_clip(new);assert a['curves']==b['curves']and a['frames']==b['frames'];return new
def main():
 assert hashlib.sha256(P.read_bytes()).hexdigest()==PSHA;ix={tuple(e[:3]):e for e in read_index(P)};res=[];OUT.mkdir(parents=True,exist_ok=True)
 def put(instance,file,rows):
  raw=read_resource(P,ix[CLIP,0,instance]);new=add_events(raw,rows);(OUT/file).write_bytes(new);res.append(dict(type=CLIP,group=0,instance=instance,file=file,sha256=hashlib.sha256(new).hexdigest(),replaces=hashlib.sha256(raw).hexdigest(),events=rows))
 man=json.loads(SALON.read_text(encoding='utf8'));by={c['name']:c for c in man['clips']};work=dict(CLIPS)
 for n in BRUSH:work[n]=' '.join(sorted({'%016x'%by[g['states']['Start1']['x']]['instance']for g in man['graphs']if by[g['states']['Start1']['x']]['source'].lower()==n}))
 events=ts2_events([BRUSH.get(n,n)for n in work])
 for n in sorted(work):
  rows=cues(n,events[BRUSH.get(n,n)])
  for i in work[n].split():print(n,i,[(r[0],r[1])for r in rows]);put(int(i,16),i+'.clip',rows)
 (OUT/'manifest.json').write_text(json.dumps(dict(version='0.40.13',base_sha256=PSHA,resources=res),indent=1),encoding='utf8');print(len(res),'clips')
if __name__=='__main__':main()
