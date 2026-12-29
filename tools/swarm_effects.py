"""Swarm particle effects (0xEA5118B0) of both games, driven by field tables.

TS2 (version 0): little-endian reader for the original effects.package.
TS3 (version 2): big-endian reader and writer; vectors and boxes are stored little-endian.
Layouts checked by parsing every byte of the installed originals; see docs/EFECTOS_PARTICULAS_0_40_13.md.
"""
import struct

# Scalar codes follow struct; v2/v3/v6 are vectors, c3 a colour. '*x' is a counted list of x.
_LIFE='life:v2 preroll:f delay:v2 trigger:v2 direction:v6 speed:v2 volume:v6'
WIGGLE='rate:f rate_dir:v3 dir:v3'
WALK2='time:v2 strength:v2 turn:f turn_offset:f mix:f'

class Wave(list):
    """Sine curve parameters instead of sampled values."""

class Reader:
    def __init__(self,data,big):self.d=data;self.p=0;self.big=big;self.version=0
    def s(self,code,big=None):
        fmt=('>'if(self.big if big is None else big)else'<')+code;v=struct.unpack_from(fmt,self.d,self.p);self.p+=struct.calcsize(fmt)
        return v[0]if len(v)==1 else list(v)
    def zs(self):
        e=self.d.index(b'\0',self.p);v=self.d[self.p:e].decode('latin1');self.p=e+1;return v
    def ps(self):
        n=self.s('I')
        if n>300:raise ValueError(f'string length {n} at {self.p:#x}')
        v=self.d[self.p:self.p+n].decode('latin1');self.p+=n;return v
    def value(self,t):
        if t[0]=='*':
            n=self.s('I');wave=not self.big and n>>24==0x81
            if wave:
                # TS2 only: amplitude, angular frequency, phase and base of a sine over the particle's life.
                if n&0xffffff!=4 or t!='*f':raise ValueError(f'wave curve at {self.p:#x}')
                return Wave(self.s('4f'))
            if n>200000:raise ValueError(f'list length {n} at {self.p:#x}')
            return[self.value(t[1:])for _ in range(n)]
        if t in('v2','v3','v6'):return self.s(t[1]+'f',False)
        if t=='c3':return self.s('3f',False)
        if t=='z':return self.zs()
        if t=='ps':return self.ps()
        if t in STRUCTS:return self.fields(STRUCTS[t])
        return self.s(t)
    def fields(self,spec):
        o={}
        for item in spec.split():
            if '?'in item:
                item,low=item.split('?')
                if self.version<int(low):continue
            n,t=item.split(':');o[n]=self.value(t)
        return o

class Writer:
    def __init__(self):self.b=bytearray();self.version=0
    def s(self,code,*v,big=True):self.b+=struct.pack(('>'if big else'<')+code,*v)
    def value(self,t,v):
        if t[0]=='*':
            self.s('I',len(v))
            for x in v:self.value(t[1:],x)
        elif t in('v2','v3','v6'):self.s(t[1]+'f',*v,big=False)
        elif t=='c3':self.s('3f',*v,big=False)
        elif t=='z':self.b+=v.encode('latin1')+b'\0'
        elif t=='draw':write_draw(self,v)
        elif t in STRUCTS:self.fields(STRUCTS[t],v)
        else:self.s(t,v)
    def fields(self,spec,o):
        for item in spec.split():
            if '?'in item:
                item,low=item.split('?')
                if self.version<int(low):continue
            n,t=item.split(':');self.value(t,o[n])

def read_draw(r):
    o=dict(resource=r.s('Q'),format=r.s('B'),mode=r.s('B'))
    if o['mode']&0x80:o['int1']=r.s('I')
    if o['mode']&0x40:o['byte1']=r.s('B')
    o['flags']=r.s('H'if r.version>=6 else'B');o['buffer']=r.s('B');o['layer']=r.s('h');o['sort']=r.s('f');o['resource2']=r.s('Q')
    return o
def write_draw(w,o):
    w.s('QBB',o['resource'],o['format'],o['mode'])
    if o['mode']&0x80:w.s('I',o['int1'])
    if o['mode']&0x40:w.s('B',o['byte1'])
    w.s('H'if w.version>=6 else'B',o['flags']);w.s('BhfQ',o['buffer'],o['layer'],o['sort'],o['resource2'])

STRUCTS={
 'wiggle':WIGGLE,'walk2':WALK2,
 'surface':'flags:I id:Q bounce:f slide:f radius:f death:f pin:f s1:z s2:z data:*v3',
 'walk3':WALK2+' offsets:*f loop:B','point':'position:v3 velocity:v3 time:f',
 'attract':'strength:*f range:f kill:f','lod':'emit:f size:f alpha:f',
 'xform':'flags:H scale:f m0:v3 m1:v3 m2:v3 position:v3',
 'desc':'type:B flags:I xform:xform lod0:B lod1:B lods:*lod emit0:f emit1:f size0:f size1:f alpha0:f alpha1:f app:I app_mask:I group:H chance:H time:f index:i b3:B?2 b4:B?2 floats:*f?3',
 'seq':'time:v2 name:z','curve':'length:v2 curve:*f vary:f speed:f channel:B mode:B',
 'filter':'type:B dest:B source:Q params:*B','temp':'ratio:I size:I',
 # TS2
 'xform2':'flags:B scale:f m0:v3 m1:v3 m2:v3 position:v3',
 'desc2':'name:ps type:B flags:I xform:xform2 lod0:B lod1:B emit0:f emit1:f size0:f size1:f alpha0:f alpha1:f app:H app_mask:H group:H chance:H time:f index:i',
 'seq2':'time:v2 name:ps',
}
TS3={
 1:'flags:I '+_LIFE+' torus:f rate:*f rate_time:f rate_cycles:H speed_scale:f size:*f size_vary:f aspect:*f aspect_vary:f rot_vary:f rot_offset:f rotation:*f alpha:*f alpha_vary:f color:*c3 color_vary:c3 draw:draw physics:B override:B tile_u:B tile_v:B align:B frame_speed:f frame_start:B frame_count:B frame_random:B force:v3 wind:f gravity:f radial:f radial_at:v3 drag:f stretch:f screw:f wiggles:*wiggle bloom:4B loop_color:*c3 loop_alpha:*f surfaces:*surface map:7f altitude:v2 map_force:Q map_rate:Q map_color:Q walk:walk3 attract_at:v3 attract:attract path:*point v1:v3?2 vl1:*v3?2 b1:B?3 f1:f?4 f2:f?5',
 2:'flags:Q '+_LIFE+' torus:f rate:*f rate_time:f rate_cycles:I size:*f size_vary:f pitch:*f roll:*f heading:*f orient_vary:3f orient_offset:3f color:*c3 color_vary:c3 alpha:*f alpha_vary:f name:z kind:z align:B force:v3 global_force:v3 wind:f gravity:f radial:f radial_at:v3 drag:f screw:f wiggles:*wiggle bloom:4B loop_color:*c3 loop_alpha:*f surfaces:*surface map:7f altitude:v2 map_force:Q map_rate:Q map_color:Q walk1:walk3 walk2:walk3 walk_dir:v3 damping:f bank:f bank_restore:f attract_at:v3 attract:attract path:*point reset:f',
 3:'flags:I texture:Q draw:B int1:I b2:B life:f rotation:*f size:*f alpha:*f color:*c3 aspect:*f alpha_vary:f size_vary:f rot_vary:f repeat:f offset:v2 map_color:Q b3:B?2',
 4:'parts:*seq flags:I',5:'flags:I sound:Q delta:f time:f volume:f',
 11:'flags:I model:Q size:f color:c3 alpha:f curves:*curve material:Q override:B',
 12:'mode:B flags:I color:*c3 strength:*f distance:*f life:f delay:f falloff:f base:f texture:Q filters:*filter temps:*temp floats:*f v3s:*v3 v2s:*v2 ids:*I',
}
VISUAL='flags:I app_mask:I notify:I screen:v2 cursor:f button:B lods:*f lod_weights:v3 seed:I parts:*desc'
_draw=Reader.value
def _value(self,t):
    return read_draw(self)if t=='draw'else _draw(self,t)
Reader.value=_value
_wvalue=Writer.value
def _w(self,t,v):
    if len(t)>1 and t[0].isdigit():self.s(t,*v)
    else:_wvalue(self,t,v)
Writer.value=_w

def read_ts3(data,only=None):
    r=Reader(data,True);out=dict(version=r.s('H'),sections=[],resources=[]);block=r.s('H')
    while block!=0xffff:
        r.version=v=r.s('H');n=r.s('I');rows=[]
        if n:
            if block not in TS3:raise ValueError(f'section {block} v{v} n={n} not described at {r.p:#x}')
            for _ in range(n):
                rows.append(r.fields(TS3[block]))
        out['sections'].append((block,v,rows));
        if only==block:return out
        block=r.s('H')
    block=r.s('H')
    while block!=0xffff:
        r.version=v=r.s('H');n=r.s('I')
        if n:raise ValueError(f'resource section {block} n={n}')
        out['resources'].append((block,v,[]));block=r.s('H')
    r.version=v=r.s('H');out['visual']=(v,r.value_list(VISUAL));ids=[];names=[]
    i=r.s('I')
    while i!=0xffffffff:ids.append((i,r.s('Q')));i=r.s('I')
    i=r.s('I')
    while i!=0xffffffff:names.append((i,r.zs()));i=r.s('I')
    out['ids']=ids;out['names']=names
    if r.p!=len(data):raise ValueError(f'trailing bytes {len(data)-r.p}')
    return out
Reader.value_list=lambda self,spec:[self.fields(spec)for _ in range(self.s('I'))]

def write_ts3(o):
    w=Writer();w.s('H',o['version'])
    for block,v,rows in o['sections']:
        w.version=v;w.s('HHI',block,v,len(rows))
        for row in rows:w.fields(TS3[block],row)
    w.s('H',0xffff)
    for block,v,rows in o['resources']:w.s('HHI',block,v,0)
    w.s('H',0xffff);v,rows=o['visual'];w.version=v;w.s('HI',v,len(rows))
    for row in rows:w.fields(VISUAL,row)
    for i,k in o['ids']:w.s('IQ',i,k)
    w.s('I',0xffffffff)
    for i,n in o['names']:w.s('I',i);w.b+=n.encode('latin1')+b'\0'
    w.s('I',0xffffffff);return bytes(w.b)

def _forces(r,o):
    if r.s('H')!=1:raise ValueError('attractor list version')
    rows=[]
    for _ in range(r.s('I')):
        if r.s('H')!=1:raise ValueError('attractor version')
        rows.append(dict(type=r.s('B'),at=r.s('3f'),strength=r.value('*f'),range=r.s('f'),kill=r.s('f')))
    o['attractors']=rows
    if r.s('H')!=1:raise ValueError('tail version')
    o['path_flags']=r.s('H');o['path']=r.value('*point');o['reset']=r.s('f')
def _particle2(r):
    v=r.version=r.s('H');o=dict(version=v,flags=r.s('I'if v<5 else'Q'))
    o.update(r.fields(_LIFE+' torus:f?3 rate:*f rate_time:f rate_cycles:H speed_scale:f size:*f size_vary:f aspect:*f aspect_vary:f rot_axis:v3 rot_v:v3 rot_b:B'))
    o['rot_f']=r.s('2f'if v<6 else'4f')
    o.update(r.fields('rot_ox:f rot_oy:f rot_x:*f rot_y:*f vl:*v3?5 vl1:v3?5 alpha:*f alpha_vary:f color:*c3 color_vary:c3 material:ps tile_u:B tile_v:B align:B draw:B layer:f frame_speed:f frame_start:B frame_count:B force:v3 wind:f radial:f radial_at:v3 drag:f stretch:f screw:f wiggles:*wiggle'))
    o['bloom']=r.s('4B');o['colliders']=_colliders(r);o['string']=r.ps();o['terrain']=r.s('8f')
    o.update(r.fields('altitude:v2 walk_delay:v2 walk_strength:v2 walk_turn:v2'))
    if v<8:o.update(r.fields('attract_at:v3 attract:*f attract_range:f'))
    else:
        _forces(r,o);o['spawn']=r.ps()
    return o
def _colliders(r):
    rows=[]
    for _ in range(r.s('I')):
        f=r.s('I');b=r.s('B')if f&1 else 0;c=dict(flags=f,b=b,s1=r.ps(),v=[r.s('3f')for _ in range(3)],f=[r.s('f'),r.s('f')])
        if f&1 and b:c['f3']=r.s('f')
        c['f']+=[r.s('f'),r.s('f')];c['s2']=r.ps();c['s3']=r.ps();rows.append(c)
    return rows
def _meta2(r):
    v=r.version=r.s('H');o=dict(version=v,flags=r.s('Q'))
    o.update(r.fields(_LIFE+' torus:f?2 rate:*f rate_time:f rate_cycles:I size:*f size_vary:f aspect:*f aspect_vary:f rotation:*f rot_vary:f rot_offset:f color:*c3 color_vary:c3 alpha:*f alpha_vary:f base:ps align:B force:v3 wind:f radial:f radial_at:v3 drag:f screw:f wiggles:*wiggle'))
    o['bloom']=r.s('4B');o['colliders']=_colliders(r);o['terrain']=r.s('8f')
    o.update(r.fields('altitude:v2 walk1:walk2 walk2:walk2 walk_dir:v3 damping:f bank:f bank_restore:f'))
    if v>=4:_forces(r,o);o['spawn']=r.ps()
    else:o.update(r.fields('attract_at:v3 attract:*f attract_range:f path:*point reset:f'))
    return o
def _plain(spec):
    def f(r):r.version=r.s('H');return r.fields(spec)
    return f
_curves='shake_life:f fade:f amp:*f freq:*f aspect:f kind:B heading:*f pitch:*f roll:*f orbit:*f fov:*f near:*f far:*f zoom:b rotate:b radius:f name:ps'
def _water(r):
    r.version=r.s('H');f=r.s('I');v=r.s('2f')if f==0 else r.s('BBhffff');return dict(flags=f,v=v,last=r.s('f'))
TS2=[('particle',_particle2),('meta',_meta2),
 ('decal',_plain('flags:I texture:ps draw:B life_type:B life:f rotation:*f size:*f alpha:*f color:*c3 aspect:*f alpha_vary:f size_vary:f rot_vary:f repeat:f offset:v2')),
 ('brush',None),('scrubber',None),('sequence',_plain('parts:*seq2 flags:I')),('sound',_plain('flags:I sound:I delta:f time:f volume:f')),
 ('camera',_plain('flags:I '+_curves)),('game',None),('model',_plain('model:ps size:f color:c3 alpha:f')),
 ('screen',_plain('mode:B flags:I color:*c3 strength:*f length:f delay:f texture:ps')),('water',_water),('light',None)]
def read_ts2(data):
    r=Reader(data,False);out=dict(version=r.s('H'))
    for name,f in TS2:
        n=r.s('I')
        if n and f is None:raise ValueError(name)
        out[name]=[f(r)for _ in range(n)]
    v=r.s('H');rows=[]
    for _ in range(r.s('I')):
        o=dict(flags=r.s('I'),a=r.s('H'),b=r.s('H'if v<3 else'I'),c=r.s('I'),notify=r.s('I'),screen=r.s('2f'));o['parts']=r.value('*desc2');rows.append(o)
    out['visual_version']=v;out['visual']=rows;out['names']={}
    while True:
        n=r.ps();i=r.s('I')
        if n=='end'or r.p>=len(data):
            if n!='end':out['names'][n]=i
            break
        out['names'][n]=i
    out['rest']=len(data)-r.p
    return out
