"""Independent bounded reader for the TS3 packed curves used by this exporter."""
import struct,math

def read_clip(blob):
    if struct.unpack_from('<I',blob)[0]!=0x6B20C4F3:raise ValueError('CLIP wrapper magic')
    size,relative=struct.unpack_from('<II',blob,8);start=12+relative
    data=blob[start:start+size]
    if len(data)!=size or data[:8]!=b'_pilC3S_':raise ValueError('CLIP payload bounds')
    version,unknown,dt,frames,unknown2,curves,floats,table,float_pos,name_pos,source_pos=struct.unpack_from('<IIfHH6I',data,8)
    if version!=2 or not dt>0 or not frames:raise ValueError('CLIP header')
    indexed=struct.unpack_from('<'+'f'*floats,data,float_pos)
    result={}
    for i in range(curves):
        offset,key,bias,scale,count,flags,kind=struct.unpack_from('<IIffHBB',data,table+20*i)
        typ=flags&7;nc={2:3,3:3,4:4,5:1}[typ];keys=[];pos=offset
        for _ in range(count):
            frame,sign=struct.unpack_from('<HH',data,pos);pos+=4
            if typ==2:
                word=struct.unpack_from('<I',data,pos)[0];pos+=4
                vals=[((word>>(10*n))&1023)/1023 for n in range(3)]
            elif typ==3:
                ix=struct.unpack_from('<3H',data,pos);pos+=6;vals=[indexed[n] for n in ix]
            else:
                words=struct.unpack_from('<'+'H'*nc,data,pos);pos+=2*nc
                vals=[(n&4095)/4095 if typ==4 else n/65535 for n in words]
            value=[bias+scale*v*(-1 if sign&(1<<n) else 1) for n,v in enumerate(vals)]
            if frame>=frames or keys and frame<=keys[-1][0] or not all(math.isfinite(x) for x in value):raise ValueError('Invalid curve frame')
            keys.append((frame,value))
        if (key,kind) in result:raise ValueError('Duplicate curve')
        result[key,kind]=keys
    # Independently decode bounded outer IK actor/slot tables (not s3py).
    ik=[];relative=struct.unpack_from('<I',blob,16)[0]
    if relative:
        p=16+relative;count=struct.unpack_from('<I',blob,p)[0];table=p+4
        if count>32 or table+4*count>len(blob):raise ValueError('IK chain bounds')
        for chain in range(count):
            p=table+struct.unpack_from('<I',blob,table+4*chain)[0]
            magic,n=struct.unpack_from('<II',blob,p);targets=p+8;rows=[]
            if magic!=0x7e7e7e7e or n>16:raise ValueError('IK chain header')
            for j in range(n):
                start=targets+struct.unpack_from('<I',blob,targets+4*j)[0]
                if start+1028>len(blob):raise ValueError('IK target bounds')
                index=struct.unpack_from('<I',blob,start)[0]
                namespace=blob[start+4:start+516].split(b'\0',1)[0].decode()
                bone=blob[start+516:start+1028].split(b'\0',1)[0].decode()
                rows.append((index,namespace,bone))
            ik.append(rows)
    actor=20+struct.unpack_from('<I',blob,20)[0]
    return dict(frames=frames,dt=dt,curves=result,ik=ik,actor=blob[actor:blob.index(b'\0',actor)].decode(),name=data[name_pos:data.index(b'\0',name_pos)].decode())
