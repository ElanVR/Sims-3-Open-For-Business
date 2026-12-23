"""Actor entry yaw, seamless full rotation and original illuminated bulbs."""
from pathlib import Path
import json,io,sys,math,subprocess,hashlib,struct
import numpy as np
from PIL import Image
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from animation_retarget import rotate,multiply,inverse,unit,COORDINATES,source_pose,euler
from s3py.animation import ClipResource
from s3py.helpers import FNV32
from build_business_animations import make_clip
from precise_object_clip_0215 import PreciseObjectClip
from build_trade_objects import skeleton
from ts2_anim import decode
from swatch_audit_0213_inventory import OBJECTS,groups,image,props
from package_mod import fnv
from build_swatch_binding_0251 import hash32
from build_trade_animations import template
from dbpf import read_index
O=Path('D:/TS3_Modding_Build/OFB/commercial_motion_0_25_3')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def key(r):return r['type'],r['group'],r['instance']
def serial(c):s=io.BytesIO();c.write(s);return s.getvalue()
def main():
    lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'));ix={key(r):r for r in lock['resources']};records=[];evidence=[]
    for sub in ['before','after']:(O/sub).mkdir(exist_ok=True)
    def add(k,label,data):
        old=ix[k];source=B/old['path'];assert sha(source)==old['sha256'];name=f'{label}_{k[0]:08X}_{k[1]:08X}_{k[2]:016X}'+source.suffix;before=O/'before'/name;after=O/'after'/name
        if before.exists():assert sha(before)==old['sha256']
        else:before.write_bytes(source.read_bytes())
        after.write_bytes(data);row=dict(type=k[0],group=k[1],instance=k[2],label=label,before='before/'+name,file='after/'+name,previous_path=old['path'],previous_sha256=old['sha256'],sha256=sha(after));records.append(row);return row
    motion=json.loads((B/'local_ts3_fixture_motion/manifest.json').read_text(encoding='utf8'))
    for r in motion['clips']:
        if not r['source'].startswith(('a2o-foodDisplay','c2o-foodDisplay')):continue
        c=ClipResource();c.read(io.BytesIO((B/ix[key(r)]['path']).read_bytes()));root=next(t for t in c.clip.tracks if t.track_key==FNV32.hash('b__ROOT_bind__'));forward=rotate(root.orientations.frames[0].data,[0,0,1]);backwards=forward[2]<-.9
        evidence.append(dict(source=r['source'],original_forward=forward.tolist(),changed=bool(backwards)))
        if not backwards:continue
        correction=np.array([0.,1.,0.,0.])
        for f in root.orientations.frames:f.data=unit(multiply(correction,np.array(f.data))).tolist()
        if root.positions:
            for f in root.positions.frames:f.data=rotate(correction,np.array(f.data)).tolist()
        c.clip=PreciseObjectClip(c.clip);add(key(r),r['source'],serial(c))
    assert sum(e['changed']for e in evidence)==3
    commercial=json.loads((B/'local_ts3_commercial_objects/manifest.json').read_text(encoding='utf8'));car=next(o for o in commercial['objects']if o['label']=='CarDisplay')
    anims=json.loads((B/'local_ts3_commercial_animations/manifest.json').read_text(encoding='utf8'));old=next(c for c in anims['clips']if c['source']=='o-displayCarRotating-rotate360')
    source_dir=B/'research/commercial_objects/animations';sources=[source_dir/'o-dislplayCarRotating-rotate180_anim.bin',source_dir/'o-displayCarRotating-rotate360_anim.bin'];decoded=[decode(p.read_bytes())for p in sources];duration=sum(a['duration_ms']for a in decoded)/1000
    assets=json.loads((B/'research/commercial_objects/assets/assets.json').read_text(encoding='utf8'));cres=B/'research/commercial_objects/assets'/next(r['file']for r in assets if r['name']=='displayCarRotating_cres');skel,_=skeleton(cres);base,_=source_pose(skel,decoded[0],0,False)
    intervals=round(duration*30/4)*4;poses=[]
    # Native SLERP between exact quarter turns avoids packed-quaternion
    # microsteps. The final antipodal identity closes the complete revolution.
    for n in range(5):
        pose={name:(rotate(COORDINATES,p),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES))))for name,(p,q)in base.items()}
        pose['turntable_rot']=(pose['turntable_rot'][0],unit(multiply(multiply(COORDINATES,euler([0,0,90*n])),inverse(COORDINATES))))
        pose['OFB_attachment']=(np.zeros(3),np.array([0.,0.,0.,1.]));poses.append(pose)
    _,raw=make_clip(old['name'],None,poses,positions=True,actor='platform');c=ClipResource();c.read(io.BytesIO(raw));c.clip.frame_duration=duration/intervals;c.clip.max_frame_count=intervals+1
    for track in c.clip.tracks:
        for curve in track:
            for n,f in enumerate(curve.frames):f.frame_index=n*intervals//4
    c.clip=PreciseObjectClip(c.clip);add(key(old),'CarDisplayRotation',serial(c))
    graph=next(r for r in anims['resources']if r['type']==0x02d5df13 and r['file']=='ElanvrOFBCarDisplayRotate.jazz');raw=bytearray((B/ix[key(graph)]['path']).read_bytes());from build_business_animations import rcol_chunks
    # SACS repeats this object clip; crossfade would ease a mechanically steady turn.
    for offset,length in rcol_chunks(raw):
        if raw[offset:offset+4]==b'Play':struct.pack_into('<ff',raw,offset+104,0.,0.)
    add(key(graph),'CarDisplayRotation',bytes(raw))
    for r in car['resources']:
        if r['type']not in[0x01661233,0x01d10f34]:continue
        current=ix[key(r)];temp=O/'after'/('bulb'+Path(current['path']).suffix);subprocess.run([str(B/'build/object_tools/CarBulb0253.exe'),str(B/current['path']),str(temp),f'{hash32("ofbPart.CarDisplay.3"):08X}'],check=True);add(key(r),'CarDisplay',temp.read_bytes())
    # Atlas location is defined by original group extents. Only the bulb RGB changes.
    atlas_key=(0x00b2d882,0,OBJECTS['CarDisplay']['variants'][0]['texture']);atlas=np.array(Image.open(B/ix[atlas_key]['path']).convert('RGBA'));before=atlas.copy();x=4
    for n,g in enumerate(groups('CarDisplay')):
        original=image(g['properties']);uv=np.array(g.get('source_uv',g['uv']));lo=np.floor(uv.min(axis=0)+1e-5).astype(int);hi=np.maximum(np.ceil(uv.max(axis=0)-1e-5).astype(int),lo+1);span=hi-lo;w,h=original.width*int(span[0]),original.height*int(span[1])
        if n==3:
            lit=image(props('displaycarrotating_bulb_on')).resize(original.size,Image.Resampling.LANCZOS);rgb=np.clip(np.rint(np.array(lit)[:,:,:3].astype(float)/.8),0,255).astype('uint8');tile=np.tile(rgb,(int(span[1]),int(span[0]),1));atlas[4:h+4,x:x+w,:3]=tile;atlas[4:h+4,x-4:x,:3]=tile[:,:1];atlas[4:h+4,x+w:x+w+4,:3]=tile[:,-1:];atlas[:4,x:x+w,:3]=tile[:1];atlas[h+4:h+8,x:x+w,:3]=tile[-1:]
            rectangle=[x-4,0,w+8,h+8]
        x+=w+8
    assert np.array_equal(atlas[:,:,3],before[:,:,3]);mask=np.zeros(atlas.shape[:2],bool);x,y,w,h=rectangle;mask[y:y+h,x:x+w]=True;assert np.array_equal(atlas[~mask],before[~mask])
    stream=io.BytesIO();Image.fromarray(atlas).save(stream,format='DDS');add(atlas_key,'CarDisplayBulbs',stream.getvalue())
    manifest=dict(version='0.25.3',baseline_sha256=lock['package_sha256'],resources=records,actor_audit=evidence,rotation=dict(source_files=[str(p)for p in sources],source_sha256=[sha(p)for p in sources],period_seconds=duration,frames=intervals+1,slerp_keys=5,constant_angular_velocity=True,closed_periodic_curve=True),bulbs=dict(original_material='displaycarrotating_bulb_on',rectangle=rectangle,alpha_and_other_groups_exact=True),swatch_xml_and_presets_unchanged=True,in_game_tested=False)
    (O/'manifest.json').write_text(json.dumps(manifest,indent=2));print('Built',len(records),'scoped motion/bulb resources; swatch presets retained')
if __name__=='__main__':main()
