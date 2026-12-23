"""Read actual RSLT transforms, not just the similarly named RIG bone.
Format: original native TS3 resources, MTS RSLT specification and s3py.
"""
import struct
import numpy as np
from animation_retarget import unit,euler,multiply,rotate

def read_slots(data):
    p=data.index(b'RSLT');version,*counts=struct.unpack_from('<6I',data,p+4);p+=28
    result=[]
    def read(fmt):
        nonlocal p
        values=struct.unpack_from('<'+fmt,data,p);p+=struct.calcsize('<'+fmt);return values
    for kind,count in zip(['route','container','effect','target','cone'],counts):
        names=read('I'*count);bones=read('I'*count)
        flags=read('I'*count)if kind=='container'else[0]*count
        slots=[]
        for name,bone,flag in zip(names,bones,flags):
            # StreamReader.m43 reads three rows of four floats.
            slots.append(dict(kind=kind,name=name,bone=bone,flags=flag,matrix=np.array(read('12f')).reshape(3,4),offset=None))
        if kind=='cone':read('2f'*count)
        if count:
            n=read('I')[0]
            for _ in range(n):
                i=read('I')[0];slots[i]['offset']=read('6f')
        result+=slots
    return result

def matrix_quaternion(m):
    # Proper rotation matrix -> xyzw quaternion, all branches including 180°.
    trace=float(np.trace(m))
    if trace>0:
        s=np.sqrt(trace+1)*2;q=np.array([(m[2,1]-m[1,2])/s,(m[0,2]-m[2,0])/s,(m[1,0]-m[0,1])/s,s/4])
    else:
        i=int(np.argmax(np.diag(m)));j=(i+1)%3;k=(i+2)%3;s=np.sqrt(1+m[i,i]-m[j,j]-m[k,k])*2
        q=np.zeros(4);q[i]=s/4;q[j]=(m[j,i]+m[i,j])/s;q[k]=(m[k,i]+m[i,k])/s;q[3]=(m[k,j]-m[j,k])/s
    return unit(q)

def slot_local(slot):
    m=slot['matrix'];q=matrix_quaternion(m[:,:3]);p=m[:,3]
    if slot['offset'] and any(slot['offset']):raise ValueError('Nonzero native slot offset requires explicit composition')
    return p,q

if __name__=='__main__':
    from animation_retarget import RESEARCH,target_skeleton,FNV32
    skeleton=target_skeleton();names={FNV32.hash(n):n for n in skeleton.names}
    for slot in read_slots((RESEARCH/'DeltaBuild0_D057FCC534C1BCBB.rslt').read_bytes()):
        if slot['name'] in [1557334703] or names.get(slot['bone'])in ['b__R_ThighTarget_slot','b__R_Hand_slot']:
            p,q=slot_local(slot)
            print(slot['kind'],hex(slot['name']),names.get(slot['bone']),list(p),list(q),slot['offset'])
