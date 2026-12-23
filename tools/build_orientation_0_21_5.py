"""Basis correction of verified 0.21.4 commercial objects, without re-export.

Meshes/materials stay native. Immutable snapshots and package IDs are retained.
World-object bones/CLIPs change basis; native Sim-facing routes change frame.
Native counter slots and unrelated Sim/carry/register clips are protected.
"""
from pathlib import Path
import sys, json, io, hashlib, subprocess
import numpy as np
B = Path(__file__).resolve().parents[1]; sys.path[:0] = [str(B/'tools'), str(B)]
from animation_retarget import multiply, rotate, inverse, unit, COORDINATES
from s3py.animation.rig import SkeletonRig
from s3py.animation import ClipResource
from s3py.helpers import FNV32
from native_animation_slots import read_slots
from dbpf import read_index, read_resource
from precise_object_clip_0215 import PreciseObjectClip

OLD = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.4/Elanvr_OpenForBusiness_TS3.package')
BASELINE = 'aac015fc27a3d8c9c5f28a4f96984b24185d3bead1b4d0bffd22798434f501a0'
O = B/'resources/generated/overlays/orientation_0_21_5'
R = np.array([0., 1., 0., 0.])
M = np.diag([-1., 1., -1.])
TYPES = {0x01661233:'.modl',0x01d10f34:'.mlod',0x8eaf13de:'.rig',0x736884f1:'.vpxy',0xd3044521:'.rslt',0xd382bf57:'.ftpt'}

def digest(path):
    h=hashlib.sha256()
    with Path(path).open('rb') as f:
        for block in iter(lambda:f.read(65536),b''): h.update(block)
    return h.hexdigest()

def serial(value):
    s=io.BytesIO();value.write(s);return s.getvalue()

def qyaw(q):
    return unit(multiply(multiply(R,np.array(q)),inverse(R))).tolist()

def rig(raw):
    r=SkeletonRig();r.read(io.BytesIO(raw))
    for bone in r.bones:
        bone.position=rotate(R,np.array(bone.position)).tolist()
        bone.orientation=qyaw(bone.orientation)
    return serial(r)

def clip(raw,hand):
    c=ClipResource();c.read(io.BytesIO(raw))
    for track in c.clip.tracks:
        attachment=track.track_key==FNV32.hash('OFB_attachment')
        if track.positions:
            for f in track.positions.frames:
                if not(hand and attachment): f.data=rotate(R,np.array(f.data)).tolist()
        if track.orientations:
            for f in track.orientations.frames:
                f.data=(unit(multiply(np.array(f.data),inverse(R))).tolist()
                        if hand and attachment else qyaw(f.data))
    c.clip=PreciseObjectClip(c.clip)
    return serial(c)

def main():
    assert O.is_dir() and digest(OLD)==BASELINE
    before=O/'before';after=O/'after';before.mkdir(exist_ok=True);after.mkdir(exist_ok=True)
    index={e[:3]:e for e in read_index(OLD)};commands=[];resources=[];protected=[];objects=[]
    def add(k,label,raw,new=None,mode='rotate',**extra):
        ext=TYPES.get(k[0],'.clip');name=f'{label}_{k[0]:08X}_{k[1]:08X}_{k[2]:016X}{ext}'
        source=before/name;target=after/name
        if source.exists():assert source.read_bytes()==raw
        else:source.write_bytes(raw)
        if new is not None:target.write_bytes(new)
        else:commands.append([str(source),str(target),mode])
        resources.append(dict(type=k[0],group=k[1],instance=k[2],label=label,file='after/'+name,before='before/'+name,previous_sha256=hashlib.sha256(raw).hexdigest(),**extra))
    for family in ['commercial_objects','shop_fixtures']:
        data=json.loads((B/('local_ts3_'+family)/'manifest.json').read_text(encoding='utf-8-sig'))
        for obj in data['objects']:
            label=obj['label'];native_counter=label.startswith(('ClubCounter','LoftCounter'))
            shift=0.
            if obj.get('wall'):
                # The earlier painting patch already registered the wall back
                # edge. Reverse the sign around its own depth centre, retaining
                # that plane instead of moving its mesh to the opposite tile.
                k=(0x01661233,0x18000001,obj['keys']['Model'])
                tmp=before/(label+'.bounds.modl');tmp.write_bytes(read_resource(OLD,index[k]))
                bounds=json.loads(subprocess.check_output([str(B/'build/object_tools/OrientationResourceTool0215.exe'),'bounds',str(tmp)],text=True))
                shift=float(bounds['min'][2]+bounds['max'][2])
            objects.append(dict(label=label,family=family,native_counter=native_counter,keys=obj['keys'],wall_shift_z=shift))
            for row in obj['resources']:
                k=(row['type'],row['group'],row['instance'])
                if k[0]not in TYPES:continue
                raw=read_resource(OLD,index[k])
                if native_counter and k[0]==0xd3044521:
                    protected.append(dict(label=label,key=list(k),sha256=hashlib.sha256(raw).hexdigest(),reason='Native TS3 counter slots already face the correct way'))
                    continue
                if k[0]==0x8eaf13de:add(k,label,raw,rig(raw))
                else:add(k,label,raw,mode='wall:'+str(shift) if obj.get('wall')and k[0]in[0x01661233,0x01d10f34,0x736884f1]else'rotate',wall_shift_z=shift if obj.get('wall')else 0.)
    selected_clips=[]
    for family in ['commercial_animations','fixture_motion']:
        data=json.loads((B/('local_ts3_'+family)/'manifest.json').read_text(encoding='utf-8-sig'))
        for row in data['clips']:
            if family=='fixture_motion': selected=row['file'].startswith('o_elanvrOFB_food_freezer_')
            else:selected=not row['file'].endswith('_x.clip')
            k=(row['type'],row['group'],row['instance']);raw=read_resource(OLD,index[k])
            if not selected:
                protected.append(dict(label=row['file'],key=list(k),sha256=hashlib.sha256(raw).hexdigest(),reason='Existing Sim/stool motion is not an object basis'))
                continue
            hand=bool(row.get('grip'))
            add(k,Path(row['file']).stem,raw,clip(raw,hand),hand_attachment=hand,source=row['source'])
            selected_clips.append(row['file'])
    path=O/'commands.json';path.write_text(json.dumps(commands),encoding='utf8')
    tool=B/'build/object_tools/OrientationResourceTool0215.exe'
    # Stream command output to disk; no full geometry JSON is held in memory.
    with(O/'native_transform.jsonl').open('w',encoding='utf8')as f:
        subprocess.run([str(tool),'batch',str(path)],stdout=f,check=True)
    assert len((O/'native_transform.jsonl').read_text().splitlines())==len(commands)
    unchanged=[];changed=[]
    for row in resources:
        row['sha256']=digest(O/row['file'])
        (changed if row['sha256']!=row['previous_sha256'] else unchanged).append(row)
    # Exclude invariant identity rigs/symmetric footprints from package edits.
    result=dict(version='0.21.5',baseline_sha256=BASELINE,resources=changed,invariant_resources=unchanged,
                objects=objects,protected_resources=protected,clips=selected_clips,
                source_basis=dict(previous='TS2 -90deg X',correct='Same as TS3 Sim/register retarget',yaw_difference_degrees=180),
                route_policy='Rotate positions and convert TS2 +Y facing to native TS3 +Z; keep native counter RSLT unchanged',
                native_game_executed=False,status='BUILT_PENDING_AUDIT')
    (O/'manifest.json').write_text(json.dumps(result,indent=2),encoding='utf8')
    print(json.dumps(dict(objects=len(objects),changed=len(changed),invariant=len(unchanged),object_clips=len(selected_clips),native_commands=len(commands))))

if __name__=='__main__':main()
