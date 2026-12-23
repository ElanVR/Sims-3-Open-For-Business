"""Read-only DBPF 1.x, QFS and SimAntics control-flow disassembler.

No TS2 bytecode or artwork is shipped in the TS3 implementation.
Reference: https://modthesims.info/wiki.php?title=42484156
"""
from pathlib import Path
import struct
from dbpf import qfs_decompress

BHAV, BCON, DIR = 0x42484156, 0x42434F4E, 0xE86B1EEF

class Package:
    def __init__(self, path):
        self.path = Path(path)
        self.data = self.path.read_bytes()
        h = self.data
        if h[:4] != b'DBPF' or struct.unpack_from('<I',h,4)[0] != 1:
            raise ValueError('Expected DBPF v1')
        major, count, pos, size, minor = [struct.unpack_from('<I',h,n)[0] for n in (32,36,40,44,60)]
        if major != 7 or minor not in (0,1,2): raise ValueError((major,minor))
        stride = 24 if minor >= 2 else 20
        if size != count*stride or pos+size > len(h): raise ValueError('Invalid index bounds')
        self.entries = []
        for n in range(count):
            vals = struct.unpack_from('<'+('6I' if stride==24 else '5I'), h,pos+n*stride)
            if stride==24: typ,grp,lo,hi,offset,length = vals
            else: typ,grp,lo,offset,length=vals;hi=0
            if offset+length>len(h): raise ValueError('Resource exceeds file')
            self.entries.append((typ,grp,(hi<<32)|lo,offset,length))
    def read(self, entry):
        data = self.data[entry[3]:entry[3]+entry[4]]
        if len(data)>=9 and data[4:6]==b'\x10\xfb':
            return qfs_decompress(data[4:])
        return data

def name(data): return data[:64].split(b'\0',1)[0].decode('cp1252',errors='replace')

# Verified TS2 primitive names. Unlisted opcodes stay explicitly undecoded;
# do not conflate TS1/TSO opcode meanings with those used by TS2.
PRIMITIVES = {0x00:'Sleep',0x01:'Generic Sims Call',0x02:'Expression',0x03:'Find Best Interaction',
0x07:'Refresh',0x08:'Random Number',0x0A:'Tutorial',0x0B:'Get Distance',0x0C:'Get Direction',
0x0D:'Push Interaction',0x0E:'Find Best Object for Function',0x0F:'Breakpoint',0x10:'Find Location',
0x11:'Idle for Input',0x12:'Remove Object Instance',0x13:'Make New Character',0x14:'Run Functional Tree',
0x16:'Turn Towards',0x17:'Sound Event',0x19:'Alter Budget',0x1A:'Relationship',0x1B:'Relative Routing',
0x1C:'Run Tree by Name',0x1D:'Motive Change',0x1E:'Gosub Found Action',0x1F:'Set to Next',
0x20:'Object Type Test',0x21:'Worst Motives',0x22:'UI Effect',0x23:'Camera',0x24:'Dialog',
0x25:'Sim Interacting Test',0x2A:'New Object',0x2D:'Route to Slot',0x2E:'Snap',0x30:'Stop Sounds',
0x31:'Notify Idle',0x32:'Action String',0x33:'Inventory',0x69:'Animate Object',0x6A:'Animate Sim',
0x6B:'Overlay Animation',0x6C:'Stop Animation',0x6D:'Material',0x6E:'Look At',0x6F:'Light',
0x70:'Effect',0x71:'Snap Into',0x72:'Locomotion',0x73:'Debug',0x74:'Reach/Put',0x75:'Age',
0x76:'Array',0x77:'Message',0x78:'Ray Trace',0x79:'Outfit',0x7A:'Timer',0x7B:'Cinematic',
0x7C:'Want',0x7D:'Influence',0x7E:'Lua'}

def branch(n, wide):
    endings = {0xfffc:'ERROR',0xfffd:'TRUE',0xfffe:'FALSE'} if wide else {0xfd:'ERROR',0xfe:'TRUE',0xff:'FALSE'}
    return endings.get(n, str(n))

def disassemble(data):
    signature,count,tree,args,locals_,flags,version=struct.unpack_from('<HHBBBBi',data,64)
    if not 0x8000<=signature<=0x8009: raise ValueError(f'Unknown BHAV version {signature:04X}')
    # Installed Legacy 8009 resources have one cache byte after the header,
    # then 23-byte nodes (NOT a cache byte per node as older wiki says).
    start = 77 if signature==0x8009 else 76
    stride = 12 if signature<=0x8002 else 20 if signature<=0x8004 else 21 if signature<=0x8006 else 23
    if len(data)!=start+count*stride: raise ValueError(f'BHAV length mismatch {len(data)} vs {start+count*stride}')
    nodes=[]
    for i in range(count):
        row=data[start+i*stride:start+(i+1)*stride]
        op=struct.unpack_from('<H',row)[0]
        wide=signature>=0x8007
        yes,no=struct.unpack_from('<HH',row,2) if wide else row[2:4]
        operands=row[7:23] if wide else row[5:21] if stride==21 else row[4:]
        nodes.append(dict(index=i,opcode=op,true=branch(yes,wide),false=branch(no,wide),
                          node_version=row[6] if wide else row[4] if stride==21 else None,operands=operands.hex()))
    return dict(name=name(data),signature=f'{signature:04X}',args=args,locals=locals_,version=version,nodes=nodes)

def constants(data):
    count=data[64]
    if len(data)<66+2*count: raise ValueError('Truncated BCON')
    return dict(name=name(data),values=list(struct.unpack_from('<'+str(count)+'h',data,66)))

