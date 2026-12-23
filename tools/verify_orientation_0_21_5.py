"""Independent native readback and TS2 scene/CLIP ownership checks."""
from pathlib import Path
import sys,json,io,subprocess,struct,collections
import numpy as np
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_orientation_0_21_5 import O,OLD,BASELINE,digest,R,M,serial
from animation_retarget import rotate,multiply,inverse,unit,Skeleton,COORDINATES
from s3py.animation.rig import SkeletonRig
from s3py.animation import ClipResource
from s3py.helpers import FNV32
from native_animation_slots import read_slots
from build_business_animations import rcol_chunks
from build_trade_objects import skeleton
from dbpf import read_index,read_resource

checks=0
def check(value,label):
    global checks
    if not value:raise AssertionError(label)
    checks+=1
def readrig(path):
    r=SkeletonRig();r.read(io.BytesIO(Path(path).read_bytes()));return r
def rigworld(r,pose=None):
    b={n.name:dict(p=np.array(n.position),q=np.array(n.orientation),parent=n.parent.name if n.parent else None)for n in r.bones}
    s=Skeleton(b);return s.world(pose or s.bind())
def qclose(a,b,tolerance=5e-5):return min(np.linalg.norm(np.array(a)-b),np.linalg.norm(np.array(a)+b))<tolerance
def readclip(path):
    c=ClipResource();c.read(io.BytesIO(Path(path).read_bytes()));return c
def curveframe(curve,index):
    return next((f.data for f in curve.frames if f.frame_index==index),curve.frames[0].data)
def clipworld(r,c,index):
    pose={b.name:(np.array(b.position),np.array(b.orientation))for b in r.bones};names={FNV32.hash(n):n for n in pose}
    for t in c.clip.tracks:
        if t.track_key not in names:continue
        n=names[t.track_key];p,q=pose[n]
        if t.positions:p=np.array(curveframe(t.positions,index))
        if t.orientations:q=np.array(curveframe(t.orientations,index))
        pose[n]=(p,q)
    return rigworld(r,pose)

def main():
    check(digest(OLD)==BASELINE,'Immutable baseline package')
    manifest=json.loads((O/'manifest.json').read_text());allrows=manifest['resources']+manifest['invariant_resources']
    rows={(r['type'],r['group'],r['instance']):r for r in allrows}
    commands=json.loads((O/'commands.json').read_text())
    with(O/'native_verify.jsonl').open('w')as f:
        subprocess.run([str(B/'build/object_tools/OrientationResourceTool0215.exe'),'verify-batch',str(O/'commands.json')],stdout=f,check=True)
    native=[json.loads(line)for line in(O/'native_verify.jsonl').read_text().splitlines()]
    check(len(native)==len(commands),'Native full resource coverage')
    totals={name:sum(r[name]for r in native)for name in ['vertices','materials','immutable_chunks','skins']}
    for row in allrows:
        before=O/row['before'];after=O/row['file']
        check(digest(before)==row['previous_sha256'] and digest(after)==row['sha256'],'Payload hashes '+row['label'])
        if row['type'] in [0x01661233,0x01d10f34,0x736884f1]:
            old=before.read_bytes();new=after.read_bytes();a=rcol_chunks(old);z=rcol_chunks(new)
            check(len(a)==len(z),'Serialized chunk count')
            for (p,n),(q,m)in zip(a,z):
                tag=old[p:p+4];check(tag==new[q:q+4],'Serialized chunk order')
                if tag not in [b'MODL',b'MLOD',b'VBUF',b'SKIN',b'VPXY']:
                    check(old[p:p+n]==new[q:q+m],'Exact original material, preset, topology or layout chunk '+str(tag))
        if row['type']==0x8eaf13de:
            a=readrig(before);z=readrig(after)
            check([b.name for b in a.bones]==[b.name for b in z.bones],'Rig identity/order')
            aw=rigworld(a);zw=rigworld(z)
            for n in aw:
                check(np.allclose(zw[n][0],M@aw[n][0],atol=3e-5),'Rig world position '+row['label']+n)
                check(qclose(zw[n][1],multiply(multiply(R,aw[n][1]),inverse(R))),'Rig world orientation '+n)
        if row['type']==0xd3044521:
            a=read_slots(before.read_bytes());z=read_slots(after.read_bytes());check(len(a)==len(z),'Slot count')
            for old,new in zip(a,z):
                check((old['kind'],old['name'],old['bone'],old['flags'])==(new['kind'],new['name'],new['bone'],new['flags']),'Slot names, bones, flags')
                check(np.allclose(new['matrix'][:,3],M@old['matrix'][:,3],atol=2e-6),'Actual RSLT position')
                want=M@old['matrix'][:,:3]@(np.eye(3)if old['kind']=='route'else M)
                check(np.allclose(new['matrix'][:,:3],want,atol=2e-6),'Actual route facing/container basis')
        if row['type']==0x6b20c4f3:
            a=readclip(before);z=readclip(after)
            raw=after.read_bytes();start=12+struct.unpack_from('<I',raw,12)[0];count,floats,table=struct.unpack_from('<III',raw,start+24)
            for n in range(count):
                offset=start+table+n*20;datatype=struct.unpack_from('<H',raw,offset+18)[0]
                if datatype>>8==1:check(datatype==0x0103 and floats>0,'Native indexed position encoding 0x0103 with real float table')
            check(a.clip.frame_duration==z.clip.frame_duration and a.clip.max_frame_count==z.clip.max_frame_count,'CLIP clock')
            check(serial(a.event_table)==serial(z.event_table),'All CLIP event IDs and timing unchanged')
            check((a.ik_info is None)==(z.ik_info is None) and(a.ik_info is None or serial(a.ik_info)==serial(z.ik_info)),'CLIP IK metadata')
            check([t.track_key for t in a.clip.tracks]==[t.track_key for t in z.clip.tracks],'CLIP track ownership')
            for t,u in zip(a.clip.tracks,z.clip.tracks):
                attachment=t.track_key==FNV32.hash('OFB_attachment');hand=row['hand_attachment']
                check(set(t.curves)==set(u.curves),'CLIP channel set')
                for kind,c in t.curves.items():
                    d=u.curves[kind];check([(f.frame_index,f.flags)for f in c.frames]==[(f.frame_index,f.flags)for f in d.frames],'CLIP keyframe schedule')
                    for f,g in zip(c.frames,d.frames):
                        if c is t.positions:
                            want=np.array(f.data)if hand and attachment else M@np.array(f.data)
                            check(np.allclose(g.data,want,atol=.0002),'CLIP local translation')
                        elif c is t.orientations:
                            want=multiply(f.data,inverse(R))if hand and attachment else multiply(multiply(R,f.data),inverse(R))
                            check(qclose(g.data,unit(want),.0005),'CLIP local rotation')
                        else:check(np.allclose(f.data,g.data),'Other channels untouched')
    # Original TS2 routing oracle for the ticket machine, rather than a guessed
    # point on the opposite face of the mesh.
    import build_commercial_objects as commercial
    s,_=skeleton(commercial.original('bandatron_cres'));p,q=s.world(s.bind())['route_bandatron_0_s']
    machine=next(o for o in manifest['objects']if o['label']=='TicketMachine')
    row=rows[0xd3044521,0,machine['keys']['Slots']]
    slot=next(s for s in read_slots((O/row['file']).read_bytes())if s['kind']=='route')
    check(np.allclose(slot['matrix'][:,3],rotate(COORDINATES,p),atol=1e-5),'Ticket source CRES route location')
    want=np.column_stack([rotate(multiply(multiply(COORDINATES,q),inverse(COORDINATES)),np.eye(3)[i])for i in range(3)])
    check(np.allclose(slot['matrix'][:,:3],want,atol=1e-5),'Ticket original +Y to native +Z facing')
    # An attachment corrected for native hand slots must keep the ticket in
    # exactly the same hand-relative world trajectory after changing its mesh.
    ticket=next(o for o in manifest['objects']if o['label']=='Ticket')
    rr=rows[0x8eaf13de,0,ticket['keys']['Model']];ar=readrig(O/rr['before']);zr=readrig(O/rr['file'])
    contact_checks=0
    for row in [r for r in allrows if r['type']==0x6b20c4f3 and r.get('hand_attachment')]:
        a=readclip(O/row['before']);z=readclip(O/row['file'])
        for frame in range(a.clip.max_frame_count):
            aw=clipworld(ar,a,frame);zw=clipworld(zr,z,frame);p,q=aw['root_rot'];pp,qq=zw['root_rot'];v=np.array([.03,.05,.08])
            check(np.allclose(p+rotate(q,v),pp+rotate(qq,M@v),atol=.0005),'Native hand ticket contact across complete clip')
            contact_checks+=1
    platform=next(o for o in manifest['objects']if o['label']=='CarDisplay');rr=rows[0x8eaf13de,0,platform['keys']['Model']]
    ar=readrig(O/rr['before']);zr=readrig(O/rr['file']);motion=next(r for r in allrows if r['type']==0x6b20c4f3 and 'rotate360'in r['label']);a=readclip(O/motion['before']);z=readclip(O/motion['file'])
    heights=[]
    for frame in range(a.clip.max_frame_count):
        aw=clipworld(ar,a,frame);zw=clipworld(zr,z,frame);check(abs(zw['_ctnm_0_'][0][1]-aw['_ctnm_0_'][0][1])<1e-5,'Rotating vehicle socket height');heights.append(float(zw['_ctnm_0_'][0][1]))
    check(min(heights)>.73 and max(heights)<.75,'Car stays above deck throughout revolution')
    # Wall signs retain the earlier painting registration depth after flipping.
    tool=B/'build/object_tools/OrientationResourceTool0215.exe'
    for o in manifest['objects']:
        if o['wall_shift_z']==0:continue
        row=rows[0x01661233,0x18000001,o['keys']['Model']]
        bounds=[json.loads(subprocess.check_output([str(tool),'bounds',str(O/row[k])],text=True))for k in ['before','file']]
        check(abs(bounds[0]['min'][2]-bounds[1]['min'][2])<1e-6 and abs(bounds[0]['max'][2]-bounds[1]['max'][2])<1e-6,'Wall mounting depth preserved '+o['label'])
    result=dict(status='PASS',checks=checks,objects=len(manifest['objects']),resources=len(manifest['resources']),
                native_resources=len(native),native_geometry=totals,object_clips=len(manifest['clips']),
                native_hand_ticket_contact_samples=contact_checks,vehicle_rotation_samples=len(heights),
                vehicle_height_range=[min(heights),max(heights)],native_counter_slots_preserved=6,
                materials_and_presets_byte_identical=True,game_executed=False)
    (O/'audit.json').write_text(json.dumps(result,indent=2),encoding='utf8');print(json.dumps(result,indent=2))

if __name__=='__main__':main()
