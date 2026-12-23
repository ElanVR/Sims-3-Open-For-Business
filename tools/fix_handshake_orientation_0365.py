"""0.36.5: rebuild ONLY the four Show-To-Table / Network handshake clips.

Defect (found with tools/preview_host_greeting_0365.py): two original TS2
handshake ANIMs are authored turned 180 degrees about the vertical axis
(a2a-soc-shakeHands-shakee and a2c-soc-shakeHands-shaker; root_rot [0,180,0];
the other 195 sources of 0.34.0 have none). build_business_scenes_0340
treated every clip as facing forward:

1. the turned role kept the 180 degrees, so in TS3 (both Sims routed face to
   face by the native social) that Sim turns its back on the partner;
2. the active role solves its hand onto the partner's hand with the partner
   placed 1 m ahead AND turned 180 (peerAnchor), so the partner faced away,
   its hand was 1.31 m ahead and the stretched arm never reached it.

Fix, source-faithful: the turned roles are expressed in their own forward
frame (180 degrees removed from the TS3 root bind; the whole posed body
rotates rigidly, IK results included), and as a peer such an ANIM already
faces the actor, so its anchor needs no extra 180. Everything else is the
accepted 0.34.0 conversion. Same clip names -> same instances: the package
replaces 4 CLIP resources; graphs and every other resource stay identical.
"""
from pathlib import Path
import sys,json,inspect,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
import build_business_scenes_0340 as b
from animation_retarget import multiply,rotate
FLIPPED={'a2a-soc-shakeHands-shakee','a2c-soc-shakeHands-shaker'}
STAGE=Path('D:/TS3_Modding_Build/OFB/host_greeting_0_36_5')
b.OUT=STAGE/'scene'
YAW180=np.array([0.,1.,0.,0.])   # TS3: 180 degrees about +Y (up), xyzw
def turned(anim):return anim.get('name','').removesuffix('_anim')in FLIPPED
# (2) A turned peer already faces the actor: anchor at 1 m with identity.
src=inspect.getsource(b.pose_at)
old="bones['peerAnchor']=dict(p=rotate(inverse(COORDINATES),np.array([0.,0.,1.])),q=np.array([0.,0.,1.,0.]),parent=None)"
assert src.count(old)==1
src=src.replace(old,"bones['peerAnchor']=dict(p=rotate(inverse(COORDINATES),np.array([0.,0.,1.])),q=np.array([0.,0.,0.,1.])if TURNED(pa)else np.array([0.,0.,1.,0.]),parent=None)")
b.TURNED=turned;exec(compile(src,b.__file__,'exec'),b.__dict__)
# (1) The turned role's own clip: rotate the TS3 root bind rigidly by 180.
_make=b.make_clip;CURRENT={}
def make_clip(name,tgt,poses,actor=None):
 if CURRENT.get('turned'):
  out=[]
  for pose in poses:
   p,q=pose['b__ROOT_bind__'];pose=dict(pose);pose['b__ROOT_bind__']=(rotate(YAW180,np.array(p)),multiply(YAW180,np.array(q)));out.append(pose)
  poses=out
 return _make(name,tgt,poses,actor=actor)
b.make_clip=make_clip
def main():
 b.OUT.mkdir(parents=True,exist_ok=True)
 recipes=json.loads((b.O/'research/recipes.json').read_text());old=json.loads((b.O/'scene/manifest.json').read_text())
 oldclips={r['name']:r for r in old['resources']if r['type']==0x6b20c4f3}
 rows=[]
 for r in recipes:
  if r['name']not in('HandshakeAdult','HandshakeChild'):continue
  for a in r['actors']:
   other=next(x for x in r['actors']if x!=a);CURRENT['turned']=a['source']in FLIPPED
   row=b.convert((a,other),force=True);prev=oldclips[row['name']]
   assert row['instance']==prev['instance']and row['frames']==prev['frames'],row['name']
   row['replaces_sha256']=prev['sha256'];row['turned_source']=CURRENT['turned'];rows.append(row)
 # Review folder for the previewer: new clips + the unchanged installed graphs.
 R=B/'build/handshake_review/fixed';R.mkdir(parents=True,exist_ok=True);res=[]
 for row in rows:shutil.copy2(b.OUT/row['file'],R/row['file']);res.append(dict(type=row['type'],instance=row['instance'],name=row['name'],file=row['file'],sha256=row['sha256']))
 inst=json.loads((B/'build/handshake_review/installed/manifest.json').read_text())
 for r in inst['resources']:
  if r['type']==0x02d5df13:shutil.copy2(B/'build/handshake_review/installed'/r['file'],R/r['file']);res.append(r)
 (R/'manifest.json').write_text(json.dumps({'resources':res},indent=1))
 (STAGE/'clips.json').write_text(json.dumps(rows,indent=1,default=str))
 for row in rows:print(row['name'],row['frames'],'turned' if row['turned_source']else '',row['sha256'][:12],'<-',row['replaces_sha256'][:12])
if __name__=='__main__':main()
