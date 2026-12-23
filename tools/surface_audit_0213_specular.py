"""Inspect the installed native TS3 Phong pixel shader without starting TS3.

All inputs are read-only; writes only research/surface_audit_0213. Uses the
Windows D3DDisassemble API, not a guessed HLSL interpretation or preview shader.
"""
from pathlib import Path
import ctypes, re, struct, json, hashlib

B=Path(__file__).resolve().parents[1]
O=B/'research/surface_audit_0213'
P=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/Game/Bin/Shaders_Win32.precomp')

def disassemble(code):
    dll=ctypes.WinDLL('d3dcompiler_47.dll');dis=dll.D3DDisassemble
    dis.argtypes=[ctypes.c_void_p,ctypes.c_size_t,ctypes.c_uint,ctypes.c_char_p,ctypes.POINTER(ctypes.c_void_p)]
    dis.restype=ctypes.c_long
    blob=ctypes.c_void_p();buf=ctypes.create_string_buffer(code)
    result=dis(buf,len(code),0,None,ctypes.byref(blob))
    if result:raise RuntimeError('Native D3DDisassemble failed: '+str(result))
    vtable=ctypes.cast(blob,ctypes.POINTER(ctypes.POINTER(ctypes.c_void_p))).contents
    try:
        ptr=ctypes.WINFUNCTYPE(ctypes.c_void_p,ctypes.c_void_p)(vtable[3])(blob)
        size=ctypes.WINFUNCTYPE(ctypes.c_size_t,ctypes.c_void_p)(vtable[4])(blob)
        return ctypes.string_at(ptr,size).decode().rstrip('\x00')
    finally:ctypes.WINFUNCTYPE(ctypes.c_ulong,ctypes.c_void_p)(vtable[2])(blob)

def main():
    O.mkdir(parents=True,exist_ok=True);raw=P.read_bytes()
    assert raw[:4]==b'SPKG' and raw[16:20]==b'LINK'
    links=[];at=24
    for n in range(struct.unpack_from('<I',raw,20)[0]):
        prefix=raw[at:at+3];size=struct.unpack_from('<I',raw,at+3)[0]
        tag=raw[at+7:at+11];length=struct.unpack_from('<I',raw,at+11)[0]
        assert tag in [b'VSHD',b'PSHD'] and size==length+8
        links.append((prefix,tag,raw[at+15:at+15+length]));at+=7+size
    # Native Phong hash, Windows platform + first shader profile. The same
    # material also has other quality/lighting variants in subsequent blocks.
    marker=b'SBLK'+struct.pack('<II',0xb9105a6d,0x101)
    start=raw.index(marker);end=raw.index(b'SBLK',start+4);block=raw[start:end]
    passes=list(re.finditer(b'PASS',block));chosen=None
    for n,m in enumerate(passes):
        tail=passes[n+1].start()if n+1<len(passes)else len(block)
        part=block[m.start():tail]
        if struct.pack('<I',0xad528a60)in part and struct.pack('<I',0xf755f7ff)in part:
            chosen=(m.start(),part);break
    assert chosen is not None
    offset,part=chosen;vs,ps=struct.unpack_from('<II',part,12)
    params=[]
    for m in re.finditer(b'PARM',part):
        pos=m.start();seq,count=struct.unpack_from('<II',part,pos+4);fields=[]
        for n in range(count):
            field=part[pos+12+n*12:pos+24+n*12];key,encoded,source=struct.unpack('<III',field)
            fields.append(dict(hash=f'{key:08X}',register=(encoded>>14)&0x3ff,
                               encoded=f'{encoded:08X}',source=f'{source:08X}'))
        params.append(dict(sequence=seq,fields=fields))
    text=disassemble(links[ps][2]);(O/f'phong_spec_{ps}.asm').write_text(text,encoding='utf8')
    (O/'phong_spec_pass.bin').write_bytes(part)
    result=dict(source=str(P),sha256=hashlib.sha256(raw).hexdigest(),
                link_shader_count=len(links),sblk_offset=start,pass_relative_offset=offset,
                vertex_shader_index=vs,pixel_shader_index=ps,parameters=params,
                actual_contract=dict(specular_rgb='SpecularMap.rgb * Specular.xyz',
                    power='Uniform MATD Shininess; no SpecularMap alpha in this traced Phong variant',
                    compositor_destination='SpecMap',
                    exact_per_swatch_power_via_texture=False),
                native_game_executed=False)
    (O/'native_specular_contract.json').write_text(json.dumps(result,indent=2),encoding='utf8')
    print(json.dumps({k:v for k,v in result.items()if k!='parameters'},indent=2))

if __name__=='__main__':main()
