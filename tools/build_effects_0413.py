"""0.40.13: the original TS2 particle effects of the mod's scenes as one TS3 effects resource.

Reads the installed TS2 effects.package (read only), converts every effect listed in EFFECTS with its nested ones, and
writes a separate 0xEA5118B0 resource (as the Store worlds do) plus the particle images as DDS. Names get the prefix
elanvrofb_ so nothing of the game is replaced. Sounds and screen flashes are not converted: the scenes own their audio.
"""
from pathlib import Path
import sys,json,math,re,struct,hashlib,collections
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import swarm_effects as fx
from ts2_reader import Package
from package_mod import fnv
from build_trade_objects import dds
OUT=Path('D:/TS3_Modding_Build/OFB/elanvr_0_40_13/effects'+('_axes'if'--axes'in sys.argv else''));G=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')
PREFIX='elanvrofb_';NONE=0xffffffffffffffff;TXTR,TXMT,LIFO=0x1C4A276C,0x49596978,0xED534136
# TS2 attachment -> (TS3 effect slot, offset in the slot's axes, images there of the TS2 x, y and z axes). Measured on the
# converted sales clips with both skeletons posed at the same instant: constant within 3 cm and 6 degrees.
X,Y,Z=[1.,0.,0.],[0.,1.,0.],[0.,0.,1.];NX,NZ=[-1.,0.,0.],[0.,0.,-1.];BODY=(NX,Z,Y)
GRIP={'head_grip':('Head',[0.,.077,0.],(X,Y,Z)),'l_eye_grip':('Head',[.03,.04,.085],(X,Y,Z)),'mouth_grip':('Head',[0.,.008,.095],BODY),'root_grip':('Pelvis',[0.,-.111,0.],BODY),
 'r_hand_grip':('RightHand',[-.018,.055,0.],(Z,Y,NX)),'l_hand_grip':('LeftHand',[.018,.055,0.],(NZ,Y,X))}
# Object slots: the converted rigs keep the original points (build_effect_slots_0413), so only the axes change.
SLOT=(None,[0.,0.,0.],BODY)
# Lemonade stand: the converted hands do not hold the pitcher and the sugar pot with the wrist of TS2 (the stream left 20 cm
# from the lip), so both effects follow the prop itself: (lip in the prop, images there of the TS2 effect x, y and z axes).
POUR=([0.,.226,.116],([0.,0.,1.],[-1.,0.,0.],[0.,-1.,0.]));SUGAR=([.036,.047,.077],None)
def prop_frame(ts2,name,spec):
 part=ts2['visual'][{k.lower().strip():v for k,v in ts2['names'].items()}[name.lower()]]['parts'][0]['xform'];lip,axes=spec
 if axes is None: # the authored jet (its own z axis) leaves along the prop's z axis: the shortest turn that takes one to the other
  a=part['m2'];n=math.sqrt(sum(x*x for x in a));a=[x/n for x in a];v=[a[1],-a[0],0.];c=a[2];k=1/(1+c);M=[[c+v[0]*v[0]*k,v[0]*v[1]*k,v[1]],[v[0]*v[1]*k,c+v[1]*v[1]*k,-v[0]],[-v[1],v[0],c]];axes=[[M[r][i]for r in range(3)]for i in range(3)]
 at=[lip[i]-sum(part['position'][j]*axes[j][i]for j in range(3))for i in range(3)];C=lambda v:[-v[0],v[2],v[1]]
 return None,C(at),[C(v)for v in axes]
# Start event id (stop = id+1), original effect, original slot, actor of the TS3 graph.
CUES=[(52000,'EP3_salonchair_puff','head_grip','x'),(52002,'EP3_salonchair_hair','head_grip','x'),(52004,'EP3_salonchairHairBrushOff','slot_chairsalon_hairbrushaway_fx','chair'),
 (52010,'EP3_sellManipulate','l_eye_grip','x'),(52012,'EP3_sellPops','head_grip','y'),(52014,'EP3_sellPopsAccept','head_grip','y'),
 (52020,'EP3_lemonSqueezeLeft','l_hand_grip','x'),(52022,'EP3_lemonSqueezeRight','r_hand_grip','x'),(52024,'EP3_lemonSqueezeRHand','r_hand_grip','x'),(52026,'EP3_sugarPour','slot_lemonadestand_sugar_fx','stand'),(52028,'EP3_lemonadePour','slot_lemonadestand_pitcher_fx','stand'),
 (52030,'EP3_lemonSqueezeRChild','r_hand_grip','x'),(52032,'EP3_lemonadePourChild','slot_lemonadestand_pitcher_fx','stand'),(52034,'EP3_pitcherSlices','slot_lemonadestand_misc_fx','stand'),
 (52040,'EP3_wigglerHead','slot_waterwiggler_head_fx','product'),(52042,'EP3_wigglerHeadSplash','slot_waterwiggler_splash_fx','product'),(52044,'EP3_wigglerSplash','root_grip','x'),(52046,'EP3_wigglerHeadDrips','head_grip','x'),(52048,'EP3_wigglerHeadDripsAdult','head_grip','x'),
 (52050,'EP3_cThrowupFx','mouth_grip','x'),(52052,'starsRingChild','head_grip','x'),(52054,'starsRingToddler','head_grip','x'),
 (52060,'EP3_lightningFx','slot_kiteflyer_lightning_fx','flyer'),(52062,'EP3_lightningKite','slot_kiteflyer_lightning_fx','flyer'),(52064,'EP3_kite2Ash','slot_kiteflyer_lightning_fx','flyer'),
 (52070,'EP3_roboSuction','slot_robotroverclean_clean_fx','robot'),(52072,'EP3_roboClean','slot_robotroverclean_clean_fx','robot'),(52074,'EP3_roboSniff','slot_robotroverclean_clean_fx','robot'),(52076,'EP3_roboSpew','slot_robotroverclean_clean_fx','robot'),
 (52080,'EP3_hydroWater','slot_robotroverhydro_shooter_fx','robot'),(52082,'EP3_hydroWater1','slot_robotroverhydro_shooter_fx','robot'),(52084,'EP3_hydroWaterMalfunction','slot_robotroverhydro_shooter_fx','robot'),
 (52090,'EP3_toyBenchRedSiren','slot_toybench_warning_fx','station'),(52092,'EP3_servoPowerUp','root_grip','x'),(52094,'EP3_servoPowerUpHead','head_grip','x')]
# Effects started by the original object scripts (BHAV primitive 0x70) instead of by a clip: finished piece, broken robots,
# sirens, toy robot lights and snapdragon pollen. EP3_metal/plastic/flowers "in progress" exist but nothing calls them.
STATES='EP3_metalDone EP3_plasticDone EP3_flowersDone EP3_brickDone EP3_woodDone EP3_electronic_break EP3_electronic_breakRev EP3_electronic_breakLeft EP3_electronic_breakRight EP3_fxRobotRedSiren EP3_fireTruckSirenAll EP3_toyRobotBulb EP3_toyRobotEyes EP3_toyRobotHeart EP3_toyRobotEvilFx EP3_pollenMeta EP3_pollenMetaBad'.split()
KIND=dict(enumerate(['visual','particle','meta','decal','brush','scrubber','sequence','sound','camera','game','model','screen','water','light']))
FLAGS={0:0,1:1,2:2,5:3,8:4,20:19,26:23,31:25} # TS2 high dword bit -> TS3 bit
# TS3 adds bloom to full white: the dense cloud keeps its original pink only a little darker.
TONE={'EP3_salonchair_puff':.8}
MARK=b'\x0bcSGResource\0\0\0\0\x02\0\0\0'

def low_hash(name):
 v=0xb704ce
 for b in name.lower().encode('ascii'):
  v^=b<<16
  for _ in range(8):v=(v<<1)^(0x1864cfb if v&0x800000 else 0)
 return v&0xffffff|0xff000000
class Art:
 def __init__(self):
  self.p=[]
  for ep in('EP3','EP2','EP1','Base'):
   for sub in('Res/3D/Textures.package','Res/Sims3D/Textures.package','Res/Sims3D/Objects06.package','Res/Sims3D/Objects09.package'):
    f=G/ep/'TSData'/sub
    if f.exists():
     p=Package(f);self.p.append((p,{(e[0],e[2]&0xffffffff):e for e in p.entries if e[0]in(TXTR,TXMT,LIFO)}))
 def get(self,kind,name):
  h=low_hash(name)
  for p,ix in self.p:
   e=ix.get((kind,h))
   if e:return p.read(e)
  raise KeyError(name)
 def material(self,name):
  # Most effect materials name the image directly; a few have a material definition.
  try:raw=self.get(TXMT,name+'_txmt')
  except KeyError:return name,'none'
  o={}
  for k in('stdMatBaseTextureName','stdMatAlphaBlendMode'):
   i=raw.find(k.encode());assert i>=0 or k!='stdMatBaseTextureName',(name,k)
   if i>=0:i+=len(k);o[k]=raw[i+1:i+1+raw[i]].decode('latin1')
  return o['stdMatBaseTextureName'],o.get('stdMatAlphaBlendMode','none')
 def texture(self,name):
  raw=self.get(TXTR,name+'_txtr');p=raw.index(MARK)+len(MARK);p+=1+raw[p];w,h,fmt,levels=struct.unpack_from('<4I',raw,p);p+=20;frames,=struct.unpack_from('<I',raw,p);p+=4;assert frames==1,(name,frames)
  p+=4;p+=1+raw[p];n,=struct.unpack_from('<I',raw,p);p+=4;mips=[]
  for i in range(n):
   ext=raw[p];p+=1
   if ext:
    s=raw[p];q=self.get(LIFO,raw[p+1:p+1+s].decode('ascii'));p+=1+s;k=q.index(MARK)+len(MARK);k+=1+q[k];mips.append(q[k+16:])
   else:
    s,=struct.unpack_from('<I',raw,p);p+=4;mips.append(raw[p:p+s]);p+=s
  mips.reverse();return w,h,fmt,mips
 def image(self,name):
  w,h,fmt,mips=self.texture(name)
  if fmt==5:mips=[feather(m,max(1,w>>i),max(1,h>>i))for i,m in enumerate(mips)]
  if fmt in(4,5,6):return dds(w,h,mips,fmt)
  # raw formats become an uncompressed A8R8G8B8 file with its mips
  size={1:4,2:3,3:1,7:1,8:4,9:3}[fmt];out=[]
  for m in mips:
   px=bytearray()
   for i in range(0,len(m),size):
    c=m[i:i+size];px+=c if size==4 else c+b'\xff'if size==3 else bytes([c[0]]*3)+b'\xff'if fmt==7 else b'\xff\xff\xff'+c
   out.append(bytes(px))
  hd=bytearray(128);hd[:4]=b'DDS ';struct.pack_into('<7I',hd,4,124,0x2100f,h,w,w*4,0,len(out));struct.pack_into('<8I',hd,76,32,0x41,0,32,0xff0000,0xff00,0xff,0xff000000);struct.pack_into('<I',hd,108,0x401008);return bytes(hd)+b''.join(out)

def feather(mip,w,h):
 """Three smoke images reach their edge with alpha left (up to 85/255): TS3 shows the square, so the border fades to 0.

 DXT3 keeps 4 explicit alpha bits per texel; the colour blocks stay as they are."""
 if min(w,h)<4:return mip
 a=[[0]*w for _ in range(h)];out=bytearray(mip);cols=(w+3)//4
 def at(x,y):o=((y//4)*cols+x//4)*16+(y%4)*2+(x%4)//2;return o,4*(x%2)
 edge=[(x,y)for x in range(w)for y in range(h)if x in(0,w-1)or y in(0,h-1)];values=[mip[at(x,y)[0]]>>at(x,y)[1]&15 for x,y in edge]
 if sum(values)/len(values)<.8 or min(values)==15:return mip
 for x in range(w):
  for y in range(h):
   o,k=at(x,y);d=min((x+.5)/w,(y+.5)/h,(w-x-.5)/w,(h-y-.5)/h)*2;f=min(1.,max(0.,(d-1/w)/.35));v=out[o]>>k&15;out[o]=out[o]&~(15<<k)&255|round(v*f*f*(3-2*f))<<k
 return bytes(out)
def bake(v,n=17):
 if not isinstance(v,fx.Wave):return list(v)
 a,w,ph,base=v;return[base+a*math.sin(w*i/(n-1)+ph)for i in range(n)]
def flags(f,extra=()):
 out=0
 for i in range(32):
  if f>>32>>i&1 and i in FLAGS:out|=1<<FLAGS[i]
 for i in extra:out|=1<<i
 return out
class Build:
 def __init__(self,ts2,template):
  self.a=ts2;self.names={k.lower().strip():v for k,v in ts2['names'].items()};self.rows={1:[],2:[]};self.visual=[];self.done={};self.art=Art();self.images={};self.template=template;self.skipped=collections.Counter()
 def image(self,material):
  if material not in self.images:
   base,blend=self.art.material(material);name=PREFIX+'fx_'+base.lower();self.images[material]=(name,blend,self.art.image(base))
  return self.images[material]
 def particle(self,p):
  name,blend,_=self.image(p['material']);mode=p['draw']or(4 if blend=='additive'else 0);lo,hi=p['rot_f'][:2];curve=bake(p['rot_x'])
  if hi-lo<1e-6:rot,vary,off=[x*lo for x in curve],0.,0.
  else:rot,vary,off=[x*(hi-lo)/2 for x in curve],1.,lo
  tiles=p['tile_u']*p['tile_v']>1;atts=[t for t in p.get('attractors',())if t['strength']];att=atts[0]if atts else None
  o=dict(self.template)
  for k in'life preroll delay trigger direction speed volume torus rate rate_time rate_cycles speed_scale size size_vary aspect aspect_vary alpha alpha_vary color color_vary tile_u tile_v align force wind radial radial_at drag stretch screw wiggles bloom altitude'.split():o[k]=bake(p[k])if isinstance(p[k],list)else p[k]
  o.update(flags=flags(p['flags'],(1,)if not p['rate_cycles']and p['flags']>>33&1 else()),rot_vary=vary,rot_offset=off+(p['rot_ox']if vary==0 else 0),rotation=rot,frame_speed=p['frame_speed']if tiles else 0.,frame_start=p['frame_start'],frame_count=p['frame_count'],
   draw=dict(resource=fnv(name),format=0,mode=0xc0|mode,int1=0,byte1=0,flags=1 if mode==4 else 0,buffer=0,layer={5.:2,7.:4,9.:5}.get(p['layer'],0),sort=0.,resource2=NONE),gravity=0.,
   walk=dict(time=p['walk_delay'],strength=p['walk_strength'],turn=p['walk_turn'][0],turn_offset=p['walk_turn'][1],mix=0.,offsets=[],loop=2)if p['flags']>>52&1 else self.template['walk'],
   attract_at=att['at']if att else[0.]*3,attract=dict(strength=att['strength'],range=att['range'],kill=att['kill'])if att else self.template['attract'],path=[])
  tone=TONE.get(p['material'],1.);o['color']=[[x*tone for x in c]for c in o['color']]
  o['preroll']=0. # TS2 stores the life here; the 28 effects shared by both games all have 0 in TS3 (else a short burst starts already spent)
  self.rows[1].append(o);return len(self.rows[1])-1
 def meta(self,m):
  child=self.effect(m['base'])
  walk=self.template['walk'];w=lambda x:dict(x,offsets=[],loop=2)
  o={k:(bake(m[k])if isinstance(m[k],list)else m[k])for k in'life preroll delay trigger direction speed volume torus rate rate_time rate_cycles size size_vary color color_vary alpha alpha_vary align force wind radial radial_at drag screw wiggles bloom altitude damping bank bank_restore walk_dir'.split()}
  # bit 5 means something else in a TS3 meta (6 of 3733 have it): the pollen never appeared with it.
  o.update(flags=flags(m['flags'])&~8,pitch=[0.],roll=[0.],heading=bake(m['rotation']),orient_vary=[0.,0.,m['rot_vary']],orient_offset=[0.,0.,m['rot_offset']],name=child,kind='',global_force=[0.]*3,gravity=0.,loop_color=[],loop_alpha=[],surfaces=[],map=self.template['map'],map_force=NONE,map_rate=NONE,map_color=NONE,walk1=w(m['walk1']),walk2=w(m['walk2']),attract_at=[0.]*3,attract=self.template['attract'],path=[],reset=0.)
  o['preroll']=0.
  self.rows[2].append(o);return len(self.rows[2])-1
 def cue(self,name,frame):
  """The effect with its parts turned and moved into the axes of the TS3 slot, so the scripts attach it as it is."""
  import copy
  # TS3 reads effect space z-up inside a y-up slot (seen in game with the axis probe: x right, y front, z up), which is
  # the TS2 convention. The measured frames are in slot axes, so they go through that same axis change (its own inverse).
  _,at,axes=frame;flip=lambda v:[-v[0],v[2],v[1]];at,axes=flip(at),[flip(v)for v in axes];self.effect(name);key=name.lower();out=copy.deepcopy(self.visual[self.done[key]]);turn=lambda v:[sum(v[i]*axes[i][k]for i in range(3))for k in range(3)]
  for d in out['parts']:
   x=d['xform'];x['position']=[a+b for a,b in zip(turn(x['position']if x['flags']&4 else[0.]*3),at)];m=[x['m0'],x['m1'],x['m2']]if x['flags']&2 else[X,Y,Z];m=[turn(r)for r in m]
   x.update(flags=x['flags']&1|6,m0=m[0],m1=m[1],m2=m[2])
  self.visual.append(out);self.done['c_'+key]=len(self.visual)-1;return PREFIX+'c_'+key
 def effect(self,name):
  key=name.lower().strip();out=PREFIX+key
  if key in self.done:return out
  v=self.a['visual'][self.names[key]];self.done[key]=None;parts=[]
  def add(d,kind,index,scale=1.):
   e0,e1=d['emit0'],d['emit1'];s0,s1,a0,a1=d['size0'],d['size1'],d['alpha0'],d['alpha1'];x=d['xform'];mid=lambda a,b:(a+b)/2
   lods=[dict(emit=e1,size=s1,alpha=a1),dict(emit=mid(e0,e1),size=mid(s0,s1),alpha=mid(a0,a1)),dict(emit=e0,size=s0,alpha=a0)]
   parts.append(dict(type=kind,flags=0,xform=dict(flags=x['flags'],scale=x['scale'],m0=x['m0'],m1=x['m1'],m2=x['m2'],position=x['position']),lod0=1,lod1=3,lods=lods,emit0=1.,emit1=1.,size0=1.,size1=1.,alpha0=1.,alpha1=1.,app=0,app_mask=0,group=d['group'],chance=d['chance'],time=d['time'],index=index,b3=1,b4=255))
  for d in v['parts']:
   k=KIND[d['type']]
   if k=='particle':
    p=self.a[k][d['index']]
    if p['flags']>>54&1:self.skipped[name,'model '+p['material']]+=1;continue
    # A still glow moved only along +x: TS2 pulls it that much towards the camera (sirens, lamps, badge glints; the fires do
    # the same by their radius while they rise along z). TS3 has no such offset, so the glow stays on its lamp; the ones
    # on a curved front (heart and eyes of the toy robot) come out half of it to the front.
    x=d['xform'];q=x['position']
    if x['flags']==4 and q[0]>0 and abs(q[1])+abs(q[2])<1e-4 and max(map(abs,p['speed']))<1e-5:d=dict(d,xform=dict(x,position=[0.,q[0]/2 if key in('ep3_toyrobotheart','ep3_toyroboteye','ep3_toyroboteyeevil')else 0.,0.]))
    add(d,1,self.particle(p))
   elif k=='meta':add(d,2,self.meta(self.a[k][d['index']]))
   elif k=='visual':self.effect(d['name']);add(d,0,self.done[d['name'].lower().strip()])
   else:self.skipped[name,k]+=1
  self.visual.append(dict(flags=0,app_mask=0,notify=0,screen=[0.,0.],cursor=0.,button=0,lods=[0.,100.,200.],lod_weights=[0.,0.,0.],seed=0,parts=parts));self.done[key]=len(self.visual)-1;return out
def original():
 p=Package(G/'EP3/TSData/Res/Effects/effects.package');return fx.read_ts2(p.read(p.entries[0]))
TEMPLATE=dict(physics=0,override=0,frame_random=0,loop_color=[],loop_alpha=[],surfaces=[],map=[1.,0.,0.,0.,0.,-1e9,0.],map_force=NONE,map_rate=NONE,map_color=NONE,walk=dict(time=[5.,5.],strength=[0.,0.],turn=.25,turn_offset=0.,mix=0.,offsets=[],loop=2),attract=dict(strength=[],range=1.,kill=0.),v1=[0.]*3,vl1=[[0.,0.,1.]],b1=0,f1=0.,f2=0.)
VERSIONS=[(1,5),(2,1),(3,2),(4,1),(5,1),(6,1),(7,1),(8,1),(9,1),(11,1),(12,1),(13,1),(14,2),(15,2)]
def axes(b):
 """Laboratory only: red +x, green +y, blue +z jets, white falls with force -z; the parts start 0.3 along their axis."""
 import copy
 i=0;base=b.rows[1][i];parts=[]
 for v,c,f in(([1.,0.,0.],[1.,0.,0.],0.),([0.,1.,0.],[0.,1.,0.],0.),([0.,0.,1.],[0.,0.,1.],0.),([0.,0.,0.],[1.,1.,1.],-1.),([1.,0.,0.],[1.,0.,1.],0.)):
  o=copy.deepcopy(base);o.update(flags=0,direction=v+v if any(v)else[0.,0.,1.]*2,speed=[.6,.6]if any(v)else[0.,0.],volume=[0.]*6,size=[.12],alpha=[1.],color=[c],force=[0.,0.,f],rate=[25.],drag=0.);b.rows[1].append(o)
  d=copy.deepcopy(b.visual[0]['parts'][0]);d['index']=len(b.rows[1])-1;d['xform']=dict(flags=4,scale=1.,m0=[1.,0.,0.],m1=[0.,1.,0.],m2=[0.,0.,1.],position=[x*.3 for x in v])
  if c==[1.,0.,1.]:d['xform'].update(flags=6,m0=[0.,0.,1.],m1=[1.,0.,0.],m2=[0.,1.,0.],position=[0.,0.,0.]) # magenta: beside blue if rows are the axes, beside green if columns
  parts.append(d)
 b.visual.append(dict(b.visual[0],parts=parts));b.done['axes']=len(b.visual)-1
 for name,layer,flag,sort in(('l0',0,0,0.),('l1',1,0,0.),('l2',2,0,0.),('l4',4,0,0.),('l5',5,0,0.),('f1',0,1,0.),('s5',0,0,5.),('s300',0,0,300.),('s_5',0,0,-5.)):
  o=copy.deepcopy(b.rows[1][0]);o['draw'].update(layer=layer,flags=flag,sort=sort);b.rows[1].append(o);d=copy.deepcopy(b.visual[b.done['c_ep3_salonchair_puff']]['parts'][0]);d['index']=len(b.rows[1])-1;b.visual.append(dict(b.visual[0],parts=[d]));b.done['puff_'+name]=len(b.visual)-1
def main():
 b=Build(original(),TEMPLATE)
 props={'slot_lemonadestand_pitcher_fx':POUR,'slot_lemonadestand_sugar_fx':SUGAR}
 for _,n,slot,_ in CUES:b.cue(n,prop_frame(b.a,n,props[slot])if slot in props else GRIP.get(slot)or SLOT)
 for n in STATES:b.cue(n,SLOT)
 if'--axes'in sys.argv:axes(b)
 o=dict(version=2,sections=[(k,v,b.rows.get(k,[]))for k,v in VERSIONS],resources=[(0,0,[]),(1,0,[])],visual=(2,b.visual),ids=[],names=[(i,PREFIX+k)for k,i in sorted(b.done.items())])
 raw=fx.write_ts3(o);assert fx.write_ts3(fx.read_ts3(raw))==raw;OUT.mkdir(parents=True,exist_ok=True);res=[]
 def put(t,g,i,file,data):(OUT/file).write_bytes(data);res.append(dict(type=t,group=g,instance=i,file=file,sha256=hashlib.sha256(data).hexdigest(),replaces_sha256=None))
 put(0xEA5118B0,0x51185B,fnv('elanvrofb_effects'),'elanvrofb_effects.swb',raw)
 for name,blend,data in {v[0]:v for v in b.images.values()}.values():put(0xB2D882,0,fnv(name),name+'.dds',data)
 for f in OUT.iterdir():
  if f.name not in{r['file']for r in res}|{'manifest.json'}:f.unlink()
 (OUT/'manifest.json').write_text(json.dumps(dict(version='0.40.13',resources=res,effects=[PREFIX+k for k in sorted(b.done)],not_converted=[list(k)+[n]for k,n in b.skipped.items()]),indent=1),encoding='utf8')
 print(len(raw),'bytes',len(b.done),'effects',len(b.rows[1]),'particles',[(v[0],v[1])for v in b.images.values()],'skipped',dict(b.skipped))
if __name__=='__main__':main()
