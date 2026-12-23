"""Convert the four existing checkout graphs to one object-choreography owner.

Only S_SM.UnilateralActor and S_St.Synchronized bits change. Clip bytes,
decision roots, meshes, parenting, priorities and state transitions stay exact.
The native TattooChair source/graph demonstrates this contract; playback still
requires TS3. Build from the release package rather than regenerating motions.
"""
import hashlib, struct, sys
from pathlib import Path

BASE=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(BASE))
from dbpf import read_index,read_resource
from package_mod import fnv

NAMES=('ElanvrOFBCheckoutLow','ElanvrOFBCheckoutLowChild','ElanvrOFBCheckoutHigh','ElanvrOFBCheckoutHighChild')
KEYS={(0x02d5df13,0,fnv(name)):name for name in NAMES}

def chunks(raw):
    version,public,unused,external,count=struct.unpack_from('<5I',raw)
    if version!=3:raise ValueError('Unexpected RCOL version')
    offset=20+16*(external+count)
    return [struct.unpack_from('<II',raw,offset+n*8)for n in range(count)]

def root_flag_offset(raw,offset):
    p=offset+12
    for _ in range(3):
        count=struct.unpack_from('<I',raw,p)[0];p+=4+4*count
    animations=struct.unpack_from('<I',raw,p)[0];p+=4+12*animations
    if struct.unpack_from('<I',raw,p)[0]!=0xdeadbeef:raise ValueError('Unexpected state machine trailer')
    return p+4

def patch(raw):
    result=bytearray(raw);changes=[];states=0;roots=0
    for offset,length in chunks(raw):
        tag=raw[offset:offset+4]
        if tag==b'S_SM':
            p=root_flag_offset(raw,offset);before=struct.unpack_from('<I',raw,p)[0]
            after=before|1;roots+=1
            if before!=after:struct.pack_into('<I',result,p,after);changes.append(dict(offset=p,before=before,after=after,kind='UnilateralActor'))
        elif tag==b'S_St':
            p=offset+12;before=struct.unpack_from('<I',raw,p)[0];after=before&~0x40;states+=1
            if before!=after:struct.pack_into('<I',result,p,after);changes.append(dict(offset=p,before=before,after=after,kind='clear Synchronized'))
    if roots!=1 or states!=6 or len(changes)!=5:raise ValueError('Expected one bilateral six-state checkout graph')
    return bytes(result),changes

def from_package(path):
    originals={(e[0],e[1],e[2]):read_resource(path,e)for e in read_index(path)if (e[0],e[1],e[2])in KEYS}
    if set(originals)!=set(KEYS):raise ValueError('Missing original checkout graph')
    replacements={};report=[]
    for key,raw in originals.items():
        modified,changes=patch(raw);replacements[key]=modified
        report.append(dict(name=KEYS[key],key=list(key),baseline_sha256=hashlib.sha256(raw).hexdigest(),sha256=hashlib.sha256(modified).hexdigest(),changes=changes))
    return replacements,report
