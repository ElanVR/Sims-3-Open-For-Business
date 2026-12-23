"""Scoped choreography overlay on the installed 0.26.7, never re-export meshes.

Finite SACS plays retain their pose; object actors do not blend through their
unanimated bind pose. Exit clips use the outward actor frame before revelation.
"""
from pathlib import Path
import sys,json,hashlib,io,struct,copy
import numpy as np
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/clothing_choreography_0_26_8')
sys.path[:0]=[str(B/'tools'),str(B)]
from animation_retarget import rotate,multiply,unit
from dbpf import read_index,read_resource
from s3py.animation import ClipResource,EventSACS
from s3py.animation.rig import SkeletonRig
from s3py.helpers import FNV32
from build_business_animations import rcol_chunks
from build_animation_transitions_0_17_5 import play_offset
from precise_object_clip_0215 import PreciseObjectClip

def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def key(r):return r['type'],r['group'],r['instance']
def loadclip(raw):
 c=ClipResource();c.read(io.BytesIO(raw));return c
def serialize(c):
 if isinstance(c,ClipResource):c.clip=PreciseObjectClip(c.clip)
 s=io.BytesIO();c.write(s);return s.getvalue()
def marker(c,ident,name):
 assert all(e.id!=ident for e in c.event_table.events)
 e=EventSACS();e.id=ident;e.name=name;e.time_code=2/30
 c.event_table.events.append(e);c.event_table.events.sort(key=lambda e:e.time_code)

def patch_graph(raw):
 data=bytearray(raw);chunks=rcol_chunks(raw);plays=[]
 # S_SM tail is flags, priority and four unused words after the delimiter.
 p,n=chunks[0];root=raw[p:p+n];delimiter=root.index(struct.pack('<I',0xdeadbeef))
 flags=struct.unpack_from('<I',root,delimiter+4)[0];assert flags==1
 struct.pack_into('<I',data,p+delimiter+4,flags|8) # HoldAllPoses
 for off,n in chunks:
  node=raw[off:off+n]
  if node[:4]==b'Play':
   x=play_offset(node);flags=struct.unpack_from('<I',node,x)[0]
   assert not flags&0x82,'Do not change carry/interruptible loops'
   # Native Eat/TattooChair use machine-level HoldAllPoses (flags=9)
   # with ordinary finite Play nodes. Keep that proven request contract.
   actorref=struct.unpack_from('<I',node,x+28)[0]&0xfffffff
   actorhash=struct.unpack_from('<I',raw,chunks[actorref][0]+8)[0]
   obj=actorhash not in(FNV32.hash('x'),FNV32.hash('y'))
   # Outgoing poses remain at full weight until a replacement is scheduled.
   # Props must never interpolate OFB_attachment from the identity bind pose.
   oldin=struct.unpack_from('<f',node,x+12)[0]
   struct.pack_into('<ff',data,off+x+12,0 if obj else oldin,0)
   plays.append(dict(offset=off,clip=struct.unpack_from('<Q',node,8)[0],object=obj,flags=flags))
 return bytes(data),plays

def main():
 before=O/'before';after=O/'after';before.mkdir(exist_ok=True);after.mkdir(exist_ok=True)
 old=O/'baseline/Elanvr_OpenForBusiness_TS3.package'
 assert sha(old)=='f073b1bbad97e48ec6559726cdc03ce782c7a1ab5cb9726006037c266af6d2f4'
 baseline=json.loads((O/'baseline/current_release.json').read_text());baseline['package']=str(old)
 index={e[:3]:e for e in read_index(old)};rows={}
 def add(k,name,new,**extra):
  raw=read_resource(old,index[k]);assert raw!=new
  suffix={0x02d5df13:'.jazz',0x6b20c4f3:'.clip',0x8eaf13de:'.rig'}[k[0]]
  file=name+'_'+f'{k[2]:016X}'+suffix
  (before/file).write_bytes(raw);(after/file).write_bytes(new)
  rows[k]=dict(type=k[0],group=k[1],instance=k[2],name=name,file='after/'+file,before='before/'+file,previous_sha256=hashlib.sha256(raw).hexdigest(),sha256=hashlib.sha256(new).hexdigest(),**extra)
 manifests=[json.loads((B/f/ 'manifest.json').read_text())for f in['local_ts3_clothing_animations','local_ts3_clothing_extensions']]
 resources={key(r):r for m in manifests for r in m['resources']}
 graphs=[g for m in manifests for g in m['graphs']if 'Carry'not in g['name']]
 outward=set();reveal=set();putback=set()
 for g in graphs:
  k=(0x02d5df13,0,g['instance']);raw=read_resource(old,index[k]);new,plays=patch_graph(raw)
  exits={c for phase,roles in g['states'].items()if phase in('GetOut','FirstOut','SecondOut')for role,c in roles.items()if role in('x','y')}
  other={c for phase,roles in g['states'].items()if phase in('RejectedOut','KickedOut')for role,c in roles.items()if role in('x','y')}
  for r in resources.values():
   if r.get('name')in exits:outward.add(key(r));reveal.add(key(r))
   if r.get('name')in other:reveal.add(key(r))
  for phase,roles in g['states'].items():
   if phase=='PutBack':
    for r in resources.values():
     if r.get('name')==roles['parcel']:putback.add(key(r))
  # Revealing from a source frame requires zero entry blend: Change's hidden
  # outside root must not drag GetOut out through the closed curtain.
  exitkeys={key(r)[2]for r in resources.values()if r.get('name')in exits|other}
  data=bytearray(new)
  for play in plays:
   if play['clip']in exitkeys:
    off=play['offset'];x=play_offset(data[off:]);struct.pack_into('<f',data,off+x+12,0)
  add(k,g['name'],bytes(data),graph=True,plays=plays)
 for k in sorted(reveal|putback):
  c=loadclip(read_resource(old,index[k]));r=resources[k]
  if k in outward:
   root=next(t for t in c.clip.tracks if t.track_key==FNV32.hash('b__ROOT_bind__'))
   for f in root.positions.frames:f.data=list(rotate([0,1,0,0],f.data))
   for f in root.orientations.frames:f.data=list(unit(multiply([0,1,0,0],f.data)))
  marker(c,49001 if k in reveal else 49002,'OFBRevealFromPreparedPose'if k in reveal else'OFBGarmentPoseReady')
  add(k,r['name'],serialize(c),exit_rebased=k in outward,reveal=k in reveal,garment_ready=k in putback)
 # Use the same calibrated hand pose between pickup/carry/return drivers,
 # including native Reset. No parcel mesh, UV, material or bone identity edit.
 carryclips=[r for r in resources.values()if r.get('name','').endswith('_clothing_trashbag_Carry')]
 assert len(carryclips)==2
 for r in carryclips:
  k=key(r);c=loadclip(read_resource(old,index[k]));marker(c,49002,'OFBGarmentPoseReady');add(k,r['name'],serialize(c),garment_carry=True)
 adult=next(r for r in carryclips if r['name'].startswith('a'))
 carry=loadclip(read_resource(old,index[key(adult)]));tracks={t.track_key:t for t in carry.clip.tracks}
 objects=json.loads((B/'local_ts3_clothing_objects/manifest.json').read_text());parcel=next(o for o in objects['objects']if o['label']=='ClothingParcel')
 k=0x8eaf13de,0,parcel['keys']['Model'];rig=SkeletonRig();rig.read(io.BytesIO(read_resource(old,index[k])))
 for bone in rig.bones:
  t=tracks.get(FNV32.hash(bone.name))
  if t is None:continue
  if t.positions and t.positions.frames:bone.position=list(t.positions.frames[0].data)
  if t.orientations and t.orientations.frames:bone.orientation=list(t.orientations.frames[0].data)
 add(k,'ClothingParcel',serialize(rig),parcel_bind=True)
 manifest=dict(version='0.26.8',baseline=baseline,resources=list(rows.values()),graphs=len(graphs),exit_clips_rebased=len(outward),in_game_tested=False)
 (O/'manifest.json').write_text(json.dumps(manifest,indent=2));print('Choreography resources:',len(rows),'graphs:',len(graphs),'outward body clips:',len(outward))
if __name__=='__main__':main()
