"""Read exact serialized SACS flags, every exit sample and garment bind pose.

This is resource/coordinate evidence, not a replacement for a new TS3 video.
"""
from build_clothing_choreography_0268 import *
from build_business_animations import rcol_chunks
checks=0
def check(ok,why):
 global checks
 checks+=1
 if not ok:raise AssertionError(why)
def values(curve):return np.array([f.data for f in curve.frames])
def closeq(a,b):return np.all(np.minimum(np.linalg.norm(a-b,axis=-1),np.linalg.norm(a+b,axis=-1))<.003)
def main():
 m=json.loads((O/'manifest.json').read_text());exits=0;samples=0;graphs=0
 for name in ['Eat','TattooChair']:
  native=(B/'research/animation_transitions_0_17_5'/(name+'.jazz')).read_bytes();p,n=rcol_chunks(native)[0];root=native[p:p+n];d=root.index(struct.pack('<I',0xdeadbeef))+4
  check(struct.unpack_from('<I',root,d)[0]==9,'Same HoldAllPoses contract as native '+name)
 for r in m['resources']:
  a=(O/r['before']).read_bytes();z=(O/r['file']).read_bytes();check(sha(O/r['before'])==r['previous_sha256']and sha(O/r['file'])==r['sha256'],'Frozen resource hashes')
  if r.get('graph'):
   graphs+=1;ca=rcol_chunks(a);cz=rcol_chunks(z);check(ca==cz,'Graph size/chunk layout remains identical')
   for (p,n),(v,k)in zip(ca,cz):
    old=a[p:p+n];new=z[v:v+k]
    if old[:4]==b'S_SM':
     d=old.index(struct.pack('<I',0xdeadbeef))+4;mask=bytearray(new);mask[d:d+4]=old[d:d+4];check(bytes(mask)==old,'Graph identity, actors, states, priority unchanged');check(struct.unpack_from('<I',new,d)[0]==9,'Native unilateral + HoldAllPoses')
    elif old[:4]==b'Play':
     x=play_offset(old);flags=struct.unpack_from('<I',new,x)[0];check(flags==struct.unpack_from('<I',old,x)[0]and not flags&0x82,'Native finite Play flags retained, as in Eat/TattooChair')
     mask=bytearray(new);mask[x:x+4]=old[x:x+4];mask[x+12:x+20]=old[x+12:x+20];check(bytes(mask)==old,'Clip binding, track mask, actor and priority unchanged')
     check(struct.unpack_from('<f',new,x+16)[0]==0,'No fade toward bind/T pose before replacement')
     if flags&0x2000:check(struct.unpack_from('<f',new,x+12)[0]==0,'Object attachment/curtain never blends through identity pose')
    else:check(new==old,'Native states, transitions and explicit stops unchanged')
  elif r['type']==0x6b20c4f3:
   old=loadclip(a);new=loadclip(z);check(old.clip.name==new.clip.name and old.actor_name==new.actor_name,'Clip lookup and actor')
   check(old.clip.max_frame_count==new.clip.max_frame_count and old.clip.frame_duration==new.clip.frame_duration,'Original frame clock and sample count')
   original=[(e.id,e.time_code,e.name)for e in old.event_table.events];retained=[(e.id,e.time_code,e.name)for e in new.event_table.events if e.id not in(49001,49002)];check(original==retained,'All original change/prop/terminal events retained')
   added=[e for e in new.event_table.events if e.id in(49001,49002)];check(len(added)==1 and abs(added[0].time_code-2/30)<1e-6,'Reveal only after two actual source frames')
   check(len(old.clip.tracks)==len(new.clip.tracks),'Bone track count unchanged')
   for t,u in zip(old.clip.tracks,new.clip.tracks):
    check(t.track_key==u.track_key,'Bone track identity')
    for ca,cz in [(t.positions,u.positions),(t.orientations,u.orientations)]:
     check(bool(ca)==bool(cz),'Curve presence')
     if not ca:continue
     check([f.frame_index for f in ca.frames]==[f.frame_index for f in cz.frames],'All original frame indices, no sparse interpolation')
     av,zv=values(ca),values(cz);root=r.get('exit_rebased')and t.track_key==FNV32.hash('b__ROOT_bind__')
     wanted=av*np.array([-1,1,-1])if root and ca is t.positions else np.array([unit(multiply([0,1,0,0],q))for q in av])if root else av
     check(np.allclose(zv,wanted,atol=.0004)if ca is t.positions else closeq(zv,wanted),'Every curve retains source motion in its actor frame');samples+=len(av)
   if r.get('exit_rebased'):
    exits+=1;t=next(t for t in old.clip.tracks if t.track_key==FNV32.hash('b__ROOT_bind__'));u=next(v for v in new.clip.tracks if v.track_key==t.track_key)
    # Independent world-space equivalence for all samples and eight headings:
    # the new outward actor heading cancels the new outward clip basis.
    for angle in range(0,360,45):
     from animation_retarget import euler
     heading=euler([0,angle,0]);outward=unit(multiply(heading,[0,1,0,0]))
     for f,g in zip(t.positions.frames,u.positions.frames):check(np.linalg.norm(rotate(heading,f.data)-rotate(outward,g.data))<.0004,'Exit trajectory unchanged in world space')
     for f,g in zip(t.orientations.frames,u.orientations.frames):check(closeq(unit(multiply(heading,f.data)),unit(multiply(outward,g.data))),'Exit world orientation unchanged')
    check(np.dot(rotate(u.orientations.frames[-1].data,[0,0,1]),[0,0,1])>.999,'End pose already faces native outward standing direction')
  elif r.get('parcel_bind'):
   before=SkeletonRig();before.read(io.BytesIO(a));after=SkeletonRig();after.read(io.BytesIO(z));check(len(before.bones)==len(after.bones),'Parcel rig identity')
   m0=json.loads((B/'local_ts3_clothing_animations/manifest.json').read_text());cr=next(x for x in m['resources']if x.get('garment_carry')and x['name'].startswith('a'));c=loadclip((O/cr['file']).read_bytes());tracks={t.track_key:t for t in c.clip.tracks}
   for x,y in zip(before.bones,after.bones):
    check(x.name==y.name and x.flags==y.flags and (x.parent.name if x.parent else None)==(y.parent.name if y.parent else None),'Parcel hierarchy/flags preserved')
    t=tracks.get(FNV32.hash(y.name))
    if t is not None:
     check(np.allclose(y.position,t.positions.frames[0].data,atol=.00001),'Bind reset keeps garment hand calibration');check(closeq(np.array(y.orientation),np.array(t.orientations.frames[0].data)),'Bind reset keeps garment grip orientation')
    else:check(x.position==y.position and x.orientation==y.orientation,'Native donor anchor unchanged')
 check(graphs==22 and exits==3,'Complete variants, ages and paired exits')
 result=dict(status='PASS',checks=checks,graphs=graphs,exit_clips=exits,curve_samples=samples,native_game_executed=False,visual_validation='User must validate the new package in TS3; no claim of native render from this verifier')
 (O/'asset_verification.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
if __name__=='__main__':main()
