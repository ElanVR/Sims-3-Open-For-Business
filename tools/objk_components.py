"""OBJK component list editing (0.36.11).

An OBJK cloned from a non-animated object (the restaurant tray was cloned from
NativeSign) lacks the Animation and Sacs components, so SACS never plays its
CLIPs: the hand-held tray stays at the bare hand-slot orientation (on edge)
and the dome on its slot turns sideways. ensure_components() adds the missing
component hashes in the native order of an animated prop OBJK (RestaurantDome)
and moves the TGI-list offset; component data and the TGI list are kept.

Layout: u32 version (7), u32 tgi_offset (relative to byte 8), u32 tgi_size,
u8 component_count, u32 component_hash[count], component data..., TGI list.
"""
import struct

ANIMATED_PROP_ORDER=[0x54CB7EBB,0x6693C8B3,0x1A8FEB14,0x2954E734,0xEE17C6AD,0x3AE9A8E7,0x23177498,0x461922C8]  # RestaurantDome OBJK
ANIMATION,SACS=0xEE17C6AD,0x3AE9A8E7

def components(raw):
    version,offset,size=struct.unpack_from('<III',raw,0)
    if version!=7 or offset+8+size!=len(raw):raise ValueError('OBJK header')
    n=raw[12];return list(struct.unpack_from('<%dI'%n,raw,13))

def ensure_components(raw,required=(ANIMATION,SACS)):
    have=components(raw)
    if all(h in have for h in required):return raw
    want=[h for h in ANIMATED_PROP_ORDER if h in have or h in required]+[h for h in have if h not in ANIMATED_PROP_ORDER]
    if set(have)-set(want):raise ValueError('Unknown component order')
    n=len(have);version,offset,size=struct.unpack_from('<III',raw,0)
    out=struct.pack('<IIIB',version,offset+4*(len(want)-n),size,len(want))+struct.pack('<%dI'%len(want),*want)+raw[13+4*n:]
    assert components(out)==want and out[-size:]==raw[-size:] and out[13+4*len(want):]==raw[13+4*n:]
    return out
