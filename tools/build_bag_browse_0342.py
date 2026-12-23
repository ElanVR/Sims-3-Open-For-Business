"""Bag-specific browse clips: original body plus the accepted carry arm.
All non-carry curves and events are preserved. Offline rig validation only.
"""
from pathlib import Path
import sys, json, hashlib, struct, io, copy, math
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from animation_retarget import *
from build_business_animations import carry_pose, make_clip, rcol_chunks
from build_business_scenes_0340 import finite
from clip_verify import read_clip
from s3py.animation import ClipResource
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/bag_browse_0_34_2')
P=Path('D:/TS3_Modding_Build/OFB/business_scenes_0_34_0/scene')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2),encoding='utf8')
def sample(keys,i,rotation):
 if i<=keys[0][0]:return np.array(keys[0][1])
 for (a,x),(b,y) in zip(keys,keys[1:]):
  if i<=b:
   x=np.array(x);y=np.array(y)
   if rotation and np.dot(x,y)<0:y=-y
   v=x+(y-x)*(i-a)/(b-a);return unit(v)if rotation else v
 return np.array(keys[-1][1])
def main():
 out=O/'assets';out.mkdir(parents=True,exist_ok=True);rows=[];frames=0;maxangle=0.;maxgap=0.
 for age,suffix in [('a','Adult'),('c','Child')]:
  _,rig,_,carry,masked,native,_=carry_pose(age);wanted=rig.world(carry)['b__R_Hand__'];names={FNV32.hash(n):n for n in rig.names}
  for graph in sorted(P.glob('ElanvrOFB0340Browse*'+suffix+'.jazz')):
   raw=graph.read_bytes();plays=[off for off,size in rcol_chunks(raw)if raw[off:off+4]==b'Play'];assert len(plays)==1
   clipkey=struct.unpack_from('<Q',raw,plays[0]+8)[0]
   source=next(p for p in P.glob('*.clip')if ClipResource.create_key(p.stem).i==clipkey)
   old=read_clip(source.read_bytes());poses=[]
   for i in range(old['frames']):
    pose=rig.bind()
    for (h,kind),keys in old['curves'].items():
     n=names.get(h)
     if n is not None:
      p,q=pose[n];v=sample(keys,i,kind==2);pose[n]=(v,q)if kind==1 else(p,v)
    for n in masked:pose[n]=copy.deepcopy(carry[n])
    world=rig.world(pose);root=world['b__ROOT__'];goal=root[0]+rotate(root[1],wanted[0]);goalq=multiply(root[1],wanted[1]);pole=world['R_armExportPole'][0]
    result=solve(rig,pose,'b__R_UpperArm__','b__R_Forearm__','b__R_Hand__',goal,pole,goalq)
    maxgap=max(maxgap,result['error']);poses.append({n:pose[n]for n in masked});frames+=1
   name=old['name'].replace('_elanvrOFB0340_','_elanvrOFB0342Bag_');key,arm=make_clip(name,rig,poses,native.ik_info,positions=True)
   original=ClipResource();original.read(io.BytesIO(source.read_bytes()));replacement=ClipResource();replacement.read(io.BytesIO(arm))
   hashes={FNV32.hash(n)for n in masked};original.clip.tracks=[t for t in original.clip.tracks if t.track_key not in hashes]+replacement.clip.tracks
   original.key=ClipResource.create_key(name);original.clip.name=name;original.ik_info=copy.deepcopy(native.ik_info)
   stream=io.BytesIO();original.write(stream);file=out/(name+'.clip');file.write_bytes(stream.getvalue());new=read_clip(file.read_bytes())
   for k,v in old['curves'].items():
    if k[0]not in hashes:
     assert [x[0]for x in new['curves'][k]]==[x[0]for x in v]
     for (_,a),(_,b)in zip(v,new['curves'][k]):
      if k[1]==2:assert math.degrees(2*math.acos(min(1.,abs(np.dot(unit(a),unit(b))))))<.15,('body rotation drift',k)
      else:assert np.max(np.abs(np.array(a)-np.array(b)))<.001,('body translation drift',k)
   assert old['frames']==new['frames']
   for i in range(new['frames']):
    pose=rig.bind()
    for (h,kind),keys in new['curves'].items():
     n=names.get(h)
     if n is not None:
      p,q=pose[n];v=sample(keys,i,kind==2);pose[n]=(v,q)if kind==1 else(p,v)
    world=rig.world(pose);expected=multiply(world['b__ROOT__'][1],wanted[1]);actual=world['b__R_Hand__'][1]
    angle=math.degrees(2*math.acos(min(1.,abs(np.dot(unit(expected),unit(actual))))));maxangle=max(maxangle,angle);assert angle<.15,angle
   rows.append(dict(type=0x6b20c4f3,group=0,instance=key,file='assets/'+file.name,sha256=sha(file),source=str(source),source_sha256=sha(source)))
   label=graph.stem[len('ElanvrOFB0340'):-len(suffix)];gname='ElanvrOFB0340'+label+'Bag'+suffix;gfile=out/(gname+'.jazz');gfile.write_bytes(finite(gname,['x'],{'x':rows[-1]}));rows.append(dict(type=0x02d5df13,group=0,instance=fnv(gname),file='assets/'+gfile.name,sha256=sha(gfile)))
 assert len(rows)==96,len(rows)
 dump(O/'assets_manifest.json',dict(status='PASS',resources=rows,frames=frames,max_hand_rotation_error_degrees=maxangle,max_reach_clamp_m=maxgap,non_carry_curves_preserved_within_codec_precision=True,native_render_tested=False))
 print('PASS',len(rows),'resources;',frames,'frames; wrist degrees',maxangle,'reach clamp',maxgap)
if __name__=='__main__':main()
