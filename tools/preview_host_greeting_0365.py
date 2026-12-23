"""Diagnostic renders of the host greeting (Show To Table handshake) as INSTALLED.

Reads ElanvrOFB0340HandshakeAdult/Child and their CLIPs extracted byte-exact
from the installed package (build/handshake_review/installed), the real TS3
rigs, and places the receiver 1.0 m in front facing the host, which is the
distance RestaurantGreeting passes to the native BeginSocialInteraction.
Writes GIF + contact sheet and a per-frame hand-contact report.
"""
import sys,json,math
from pathlib import Path
T=Path(__file__).resolve().parent;sys.path.insert(0,str(T))
import numpy as np
import preview_dining_socials_0363 as pv
from s3py.helpers import FNV32
SRC=Path(sys.argv[1]) if len(sys.argv)>1 and not sys.argv[1].startswith('Elanvr') else pv.B/'build/handshake_review/installed'
GAP=float(next((a.split('=')[1] for a in sys.argv if a.startswith('gap=')),'1.0'))
pv.OUT=pv.B/'build/handshake_review'/SRC.name;pv.OUT.mkdir(parents=True,exist_ok=True)
m=json.loads((SRC/'manifest.json').read_text())
for r in m['resources']:
 if r['type']==0x6b20c4f3:pv.CLIPS[r['instance']]=SRC/r['file'];pv._cache.pop(r['instance'],None)
 elif r['type']==0x02d5df13:pv.GRAPHS[Path(r['file']).stem]=SRC/r['file']
def layout(graph,roles):return {'x':(np.zeros(3),pv.yaw(0)),'y':(np.array([0.,0.,GAP]),pv.yaw(180))}
pv.layout=layout
def contact(graph):
 raw=pv.GRAPHS[graph].read_bytes();st=pv.inspect(raw)[FNV32.hash('Start')]
 hashes={FNV32.hash(a):a for a in 'xy'};plays={hashes[p['actor']]:pv.clip(p['instance'])for p in st['plays']}
 place=layout(graph,None);n=max(pv.frames(c)for c in plays.values());rows=[]
 for f in range(n):
  w={}
  for a,c in plays.items():
   age='c' if Path(c['path']).name.startswith('c_') else 'a';sk=pv.RIG[age];tw=sk.world(pv.posed(sk,c,min(f,pv.frames(c)-1)))
   w[a]={k:pv.to_world(place[a],v[0])for k,v in tw.items()}
  d=float(np.linalg.norm(w['x']['b__R_Hand__']-w['y']['b__R_Hand__']))
  rows.append(dict(frame=f,t=round(f/30.,3),hand_gap_m=round(d,3),x_hand_y=round(float(w['x']['b__R_Hand__'][1]),3),y_hand_y=round(float(w['y']['b__R_Hand__'][1]),3),
   x_root=[round(float(v),3)for v in w['x']['b__ROOT_bind__']],y_root=[round(float(v),3)for v in w['y']['b__ROOT_bind__']],
   x_head_y=round(float(w['x']['b__Head__'][1]),3),y_head_y=round(float(w['y']['b__Head__'][1]),3)))
 best=min(rows,key=lambda r:r['hand_gap_m'])
 # Frames within 6 cm: a handshake should hold contact for a stretch, not graze once.
 held=[r['t']for r in rows if r['hand_gap_m']<=.06]
 return dict(graph=graph,gap=GAP,frames=n,min=best,held_s=round(len(held)/30.,2),held_from=held[0]if held else None,held_to=held[-1]if held else None,rows=rows)
if __name__=='__main__':
 out={}
 for g in [a for a in sys.argv[1:] if a.startswith('Elanvr')] or ['ElanvrOFB0340HandshakeAdult','ElanvrOFB0340HandshakeChild']:
  print(pv.render_scene(g,['Start'],g+'  (saludo del recepcionista, separación %.2f m)'%GAP))
  c=contact(g);out[g]=c;print(g,'min hand gap',c['min']['hand_gap_m'],'at',c['min']['t'],'s; held<=6cm',c['held_s'],'s',c['held_from'],'-',c['held_to'])
 (pv.OUT/('contact_gap%.2f.json'%GAP)).write_text(json.dumps(out,indent=1))
