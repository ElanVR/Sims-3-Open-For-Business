"""TS2 PC ANIM decoder and continuous curve sampler.

Format references: MTS ANIM wiki; OpenTS2 AnimResourceConstBlock (MPL-2.0).
Independent Python implementation. No Unity dependency and no executable
SimAntics events: events are returned as data for explicit TS3 remapping.
"""
import bisect
import math
import struct
from dataclasses import dataclass

class Reader:
    def __init__(self, data, offset=0):
        self.data, self.p = data, offset
    def take(self, n):
        if n < 0 or self.p+n > len(self.data):
            raise ValueError(f'Truncated ANIM at {self.p}, need {n}')
        value = self.data[self.p:self.p+n]
        self.p += n
        return value
    def unpack(self, fmt):
        return struct.unpack('<'+fmt, self.take(struct.calcsize('<'+fmt)))
    def u8(self): return self.unpack('B')[0]
    def u16(self): return self.unpack('H')[0]
    def u32(self): return self.unpack('I')[0]
    def f32(self): return self.unpack('f')[0]
    def zs(self):
        end = self.data.index(b'\0', self.p)
        text = self.take(end-self.p).decode('cp1252')
        self.take(1)
        return text
    def padding(self, start):
        length = self.p-start
        count = length % 4
        if self.take(count) != bytes(range(count)):
            raise ValueError('Invalid ANIM string padding')

def fixed(raw, fraction, width):
    """Two's complement, including the stolen 17th bit in timed curves."""
    if raw & (1 << (width-1)):
        raw -= 1 << width
    return raw / (1 << fraction)

@dataclass
class Component:
    packed: int
    count: int
    keys: list = None
    def read_keys(self, r, duration):
        kind = self.packed & 3
        precision = (self.packed >> 2) & 3
        floating = bool(self.packed & 16)
        if kind > 2 or (not floating and precision not in (0, 1, 3)):
            raise ValueError(f'Unsupported component type {self.packed}')
        fraction = {0:7, 1:10, 3:12}.get(precision, 0) + (kind != 0 and precision != 0)
        self.keys = []
        for i in range(self.count):
            time = r.u16() if kind else duration*i/max(1,self.count-1)
            if floating:
                value = r.f32()
            else:
                raw = r.u16()
                width = 16
                if kind:
                    raw = (raw << 1) | (int(time) >> 15)
                    time = int(time) & 0x7fff
                    width = 17
                value = fixed(raw, fraction, width)
            incoming = outgoing = 0.0
            if kind == 1:
                incoming = r.unpack('e')[0]
            elif kind == 2:
                incoming, outgoing = r.unpack('ee')
            if not all(math.isfinite(x) for x in (time,value,incoming,outgoing)):
                raise ValueError('Non-finite ANIM key')
            if self.keys and time < self.keys[-1][0]:
                raise ValueError('Unsorted ANIM keys')
            self.keys.append((time, value, incoming, outgoing))
    def sample(self, t):
        if not self.keys:
            raise ValueError('Empty component')
        times = [k[0] for k in self.keys]
        i = bisect.bisect_right(times, t)-1
        if i < 0: return self.keys[0][1]
        if i >= len(self.keys)-1: return self.keys[-1][1]
        a, b = self.keys[i:i+2]
        dt = b[0]-a[0]
        if dt == 0: return b[1]
        u = (t-a[0])/dt
        if self.packed & 3 == 0:
            return a[1]+u*(b[1]-a[1])
        # Provisional reconstruction: 16-bit floating tangents, derivative
        # per 30 Hz frame. The published fixed-point interpretation produces
        # meter-scale overshoot on centimeter-scale pelvis curves. Do not
        # release time-varying conversions until compared inside TS2/TS3.
        outgoing = b[2] if self.packed & 3 == 1 else a[3]
        return ((2*u**3-3*u*u+1)*a[1] + (u**3-2*u*u+u)*dt*.03*outgoing
                + (-2*u**3+3*u*u)*b[1] + (u**3-u*u)*dt*.03*b[2])

def decode(data, component_type=Component):
    marker = b'\x0bcSGResource\x00\x00\x00\x00\x02\x00\x00\x00'
    r = Reader(data, data.index(marker)+len(marker))
    n = r.u8()
    name = r.take(n).decode('ascii')
    size = r.u32()
    duration, nt, ne = r.unpack('HHH')
    modifier_len, version, flags, priority, locomotion, skeleton_len = r.unpack('6B')
    if version not in (6, 7): raise ValueError(f'ANIM version {version}')
    r.take(16)
    motion = r.unpack('9f')
    start = r.p
    skeleton, modifier = r.zs(), r.zs()
    if len(skeleton) != skeleton_len or len(modifier) != modifier_len:
        raise ValueError('ANIM string length mismatch')
    r.padding(start)
    targets = []
    for _ in range(nt):
        r.take(8)
        typ, nc, ni, ct, name_len = r.unpack('HHBBH')
        r.take(12)
        targets.append(dict(type=typ, count=nc, ik_count=ni, channels=[], ik=[]))
    start = r.p
    for target in targets: target['name'] = r.zs()
    r.padding(start)
    channels = []
    for target in targets:
        for _ in range(target['count']):
            r.take(8)
            crc = r.u32(); r.take(4)
            f = r.u32(); r.take(4)
            c = dict(crc=crc, flags=f, attribute=(f>>17)&31, type=(f>>22)&7,
                     ik_index=(f>>25)&15, duration=f&0x7fff, components=[])
            target['channels'].append(c); channels.append(c)
    start = r.p
    for c in channels: c['name'] = r.zs()
    r.padding(start)
    for c in channels:
        for _ in range(c['flags']>>29):
            count, packed, ignored = r.unpack('HBB'); r.take(4)
            c['components'].append(component_type(packed,count))
    for c in channels:
        for comp in c['components']: comp.read_keys(r,c['duration'])
    ik_fields = ['name','mirror','strategy','begin','begin_mirror','end','end_mirror',
                 'twist','twist_bone','twist_mirror','weight']
    for target in targets:
        for _ in range(target['ik_count']):
            r.take(8); actor, count = r.unpack('HH')
            chain = dict(actor=actor,count=count,targets=[])
            for f in ik_fields:
                chain[f] = r.u32()
                if f != 'strategy': r.take(1)
            r.take(4)
            target['ik'].append(chain)
    for target in targets:
        for chain in target['ik']:
            for _ in range(chain['count']):
                r.take(8)
                actor, index, typ = r.unpack('HHB')
                it = dict(actor=actor,index=index,type=typ)
                for f in ['bone','mirror','rotation','rotation2','translation','contact']:
                    it[f] = r.u32(); r.take(1)
                chain['targets'].append(it)
    events = []
    for _ in range(ne):
        r.take(4); time, typ, length = r.unpack('HHH');r.take(4)
        events.append(dict(time_ms=time,type=typ,length=length))
    for event in events:
        event['text'] = r.zs()
        if len(event['text']) != event['length']:
            raise ValueError('ANIM event length mismatch')
    if r.p != len(data):
        raise ValueError(f'Unconsumed ANIM bytes {len(data)-r.p}')
    return dict(name=name,duration_ms=duration,version=version,flags=flags,
                locomotion=locomotion,motion=motion,skeleton=skeleton,
                targets=targets,channels=channels,events=events,serialized_size=size)
