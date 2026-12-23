"""Read-only investigation of native carry masks, prop axes and Jazz priority."""
import io,struct,json
from animation_retarget import *
from build_business_animations import rcol_chunks
from s3py.animation import ClipResource

def play_fields(data,offset):
    p=offset+40;count=struct.unpack_from('<I',data,p)[0];p+=16+count*16
    count=struct.unpack_from('<I',data,p)[0];p+=4+count*12
    if struct.unpack_from('<I',data,p)[0]!=0xDEADBEEF:raise ValueError('Play delimiter')
    p+=20
    for i in range(2):
        n=struct.unpack_from('<I',data,p)[0];p+=4+n*2+(2 if n else 0);p=(p+3)&~3
    if struct.unpack_from('<I',data,p)[0]!=0xDEADBEEF:raise ValueError('Play animation delimiter')
    p+=4
    return dict(flags=struct.unpack_from('<I',data,p)[0],priority=struct.unpack_from('<I',data,p+4)[0],priority_offset=p+4,
                blends=struct.unpack_from('<5f',data,p+8),actor=struct.unpack_from('<I',data,p+28)[0])

def main():
    target=target_skeleton();hashes={FNV32.hash(n):n for n in target.names}
    print('COMMON HASHES',[(n,hex(FNV32.hash(n)))for n in ['offsetBone','transformBone','_slot_0','b__R_Hand_slot','b__ROOT__']])
    for n in target.names:
        if any(s in n.lower()for s in ['hand','wrist','exportpole','stigmata']):
            b=target.bones[n];print('BONE',n,b['parent'],list(b['p']),list(b['q']))
    for filename in ['a2o_trashPile_carry_x.clip','a2o_trashPile_carry_trashbag.clip']:
        resource=ClipResource();resource.read(io.BytesIO((RESEARCH/filename).read_bytes()))
        print('CLIP',filename,'IK',repr(resource.ik_info.__dict__ if resource.ik_info else None),'actor',resource.actor_name)
        if resource.ik_info:
            for i,chain in enumerate(resource.ik_info.chains):print('IK CHAIN',i,[t.__dict__ for t in chain])
            pose=target.bind()
            for t in resource.clip.tracks:
                n=hashes.get(t.track_key)
                if n is None:continue
                p,q=pose[n]
                if t.positions and t.positions.frames:p=np.array(t.positions.frames[0].data)
                if t.orientations and t.orientations.frames:q=unit(t.orientations.frames[0].data)
                pose[n]=(p,q)
            w=target.world(pose);anchor=w['b__R_ThighTarget_slot'];hand=w['b__R_Hand__']
            print('NATIVE RIGHT IK OFFSET',list(rotate(inverse(anchor[1]),hand[0]-anchor[0])),list(multiply(inverse(anchor[1]),hand[1])))
        for t in resource.clip.tracks:
            name=hashes.get(t.track_key,f'{t.track_key:08X}')
            if 'R_'in name or name.endswith('ROOT__')or name[0].isdigit():
                print('TRACK',name,[(c.type,len(c.frames),c.frames[0].data if c.frames else None)for c in t])
    graph=(BASE/'research/customer_audit/carry_graphs/A935EDD8147081B8.jazz').read_bytes()
    for n in [31,37,38,39,40,41,42]:
        offset,length=rcol_chunks(graph)[n]
        print('PLAY',n,hex(struct.unpack_from('<Q',graph,offset+8)[0]),play_fields(graph,offset))
    mask=(RESEARCH/'native_carry_right.tkmk').read_bytes();offset,_=rcol_chunks(mask)[0];weights=struct.unpack_from('<257f',mask,offset+60)
    print('NATIVE MASK',[(n,w)for n,w in zip(target.names,weights)if w])

if __name__=='__main__':main()
