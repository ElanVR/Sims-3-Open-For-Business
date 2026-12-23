"""0.37.2: massage table stones hidden at rest, as in TS2.

TS2 draws the four back stones (mesh groups stone1..4) only during a Hot Stone
massage: 'Anim - Start massage' (7F514EE5:2019) sets material
tablemassage_stone on them for type 3 and 'Anim - End Massage' (201A) sets
tablemassage_null again. The CRES bind pose of their bones (stoneback1..4) is
the on-the-back pose (z 0.89-0.94, 20 cm above the board), so the 0.37.0
table showed them floating whenever no table clip was playing (idle table,
Swedish/Acupressure/Deep Tissue loops).

Every original table clip keeps them inside the board while they are hidden in
TS2 (hotStone start t=0 = stop end). That pose becomes the rest pose here:
stones inside the board (z 0.657-0.722 within the board's 0.649-0.763) unless
a Hot Stone clip lifts them onto the back.

Seen in game (bench run 20261205_022415): changing only the RIG rest pose does
not move them; TS3 draws an idle object with its MLOD vertices as stored. So
the bind itself moves to the hidden pose, consistently in the three places:
- RIG: stoneback*_trans/_rot rest pose = hidden pose;
- geometry: stone1..4 vertices/normals re-bound to that pose (v' = H B^-1 v);
- SKIN: their inverse bind matrices = inverse of the hidden-pose world.
Any clip that sets the bones to a pose W still draws W H^-1 v' = W B^-1 v, so
the Hot Stone clips are unchanged. MODL/MLOD are rebuilt with the 0.37.0
converter (proven byte-identical on the unchanged inputs) and only the stone
VBUF/SKIN chunks are transplanted into the shipped models (all other chunks,
materials and swatch bindings byte-identical); the sun shadows are rebuilt from
them with the 0.37.0 shadow tool (also proven byte-identical on old inputs).

Reads the staged 0.37.0 assets (never rewritten) and writes the replacements to
D:/TS3_Modding_Build/OFB/massage_fixes_0_37_2/assets.
"""
from pathlib import Path
import sys,io,json,hashlib,struct,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
import build_massage_lemonade_animations_0370 as m
from animation_retarget import COORDINATES,rotate,multiply,inverse,unit
from s3py.animation.rig import SkeletonRig
from s3py.helpers import FNV32
SRC=Path('D:/TS3_Modding_Build/OFB/massage_lemonade_0_37_0/assets');OUT=Path('D:/TS3_Modding_Build/OFB/massage_fixes_0_37_2/assets');WORK=OUT/'work'
T=B/'build/object_tools';DONOR=B/'research/retail_0_6/native'
POSE='o2a-massage-hotStone-masseuse-start-male'
BOARD=(0.649,0.763);CENTER=np.array([1.,0.,0.]);MODEL='D0F2934877D6132E';TEXTURE='1427BE6CEEA052AC'
MODELS=[('modl','01661233_18000001_0000000018D0EFEE.bin'),('mlod','01D10F34_18000000_0000000018D0EFEE.bin')]
SUNS=[('mlod','sun402718720',0x18010000),('modl','sun402718721',0x18010001)]
def sha(b):return hashlib.sha256(b).hexdigest()
def ts3(p,q):return rotate(COORDINATES,p),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES)))
def run(tool,*args):return subprocess.check_output([str(T/(tool+'.exe')),*map(str,args)],text=True)
def chunks(d):
 _,_,_,external,count=struct.unpack_from('<5I',d);off=20+16*(external+count)
 return[struct.unpack_from('<II',d,off+i*8)for i in range(count)]
def body(d,c):return d[c[0]:c[0]+c[1]]
def staged(name):
 man=json.loads((SRC/'manifest.json').read_text(encoding='utf8'));row,=[r for r in man['resources']if r['file']==name]
 raw=(SRC/name).read_bytes();assert sha(raw)==row['sha256'],'staged 0.37.0 '+name+' changed';return row,raw
def inverse_bind(p,q):
 # Same convention as build_salon_objects_0280.add_rig (TS2 world -> TS3 object space).
 p=rotate(COORDINATES,p-CENTER);q=unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES)));iq=inverse(q)
 cols=[rotate(iq,np.eye(3)[i])for i in range(3)];return[float(v)for x in cols+[-rotate(iq,p)]for v in x]
def main():
 sk=m.skel('tableMassage');bind=sk.bind();a=m.anim(POSE);pose,_=m.pose_at(sk,a,0,None,{});bw=sk.world(bind);pw=sk.world(pose)
 stones=['stoneback%d_%s'%(i,part)for i in(1,2,3,4)for part in('trans','rot')];resources=[]
 # RIG: rest pose of the stone bones = hidden pose.
 row,raw=staged('MassageTable.rig');rig=SkeletonRig();rig.read(io.BytesIO(raw));bones={b.name:b for b in rig.bones};changed=[]
 for name in stones:
  b=bones[name];p0,q0=ts3(*bind[name])
  assert np.allclose(b.position,p0,atol=1e-3)and np.allclose(b.orientation,q0,atol=1e-3),(name,b.position,p0)
  p,q=ts3(*pose[name]);b.position=[float(x)for x in p];b.orientation=[float(x)for x in q];changed.append(dict(bone=name,before=[list(map(float,p0)),list(map(float,q0))],after=[b.position,b.orientation]))
 s=io.BytesIO();rig.write(s);new=s.getvalue()
 back=SkeletonRig();back.read(io.BytesIO(new));assert[b.name for b in back.bones]==[b.name for b in rig.bones]
 for c in changed:
  b=next(x for x in back.bones if x.name==c['bone']);assert np.allclose(b.position,c['after'][0],atol=1e-5)and np.allclose(b.orientation,c['after'][1],atol=1e-5)
 OUT.mkdir(parents=True,exist_ok=True);WORK.mkdir(exist_ok=True);(OUT/'MassageTable.rig').write_bytes(new)
 resources.append(dict(file='MassageTable.rig',type=row['type'],group=row['group'],instance=row['instance'],sha256=sha(new),replaces_sha256=row['sha256']))
 # SKIN: inverse binds of the stone bones from the hidden pose (the others unchanged).
 skin=json.loads((SRC/'MassageTable.skin.json').read_text(encoding='utf8'));names=[e['name']for e in skin]
 for e in skin:
  if e['name']in stones:
   assert np.allclose(e['inverse'],inverse_bind(*bw[e['name']]),atol=1e-4),e['name'];e['inverse']=inverse_bind(*pw[e['name']])
 # Geometry: stone vertices/normals re-bound to the hidden pose; verified inside the board.
 geo=json.loads((SRC/'MassageTable.json').read_text(encoding='utf8'));extent=[]
 for i in(1,2,3,4):
  gs=[g for g in geo if g['source_part']=='stone%d'%i];assert len(gs)==1;g=gs[0];bone='stoneback%d_rot'%i
  assert all(j==[names.index(bone)]for j in g['joints'])and all(w==[1.0]for w in g['weights']),('stone%d not rigidly bound to %s'%(i,bone))
  p0,q0=bw[bone];p1,q1=pw[bone];dq=unit(multiply(q1,inverse(q0)))
  nv=np.array([p1+rotate(dq,np.array(v)+CENTER-p0)for v in g['vertices']]);lo,hi=float(nv[:,2].min()),float(nv[:,2].max())
  assert BOARD[0]<lo and hi<BOARD[1],('stone%d outside the board'%i,lo,hi);extent.append(dict(stone=i,z=[round(lo,4),round(hi,4)]))
  g['vertices']=[[float(x)for x in v-CENTER]for v in nv];g['normals']=[[float(x)for x in rotate(dq,np.array(n))]for n in g['normals']]
 (WORK/'MassageTable.json').write_text(json.dumps(geo,separators=(',',':')),encoding='utf8');(WORK/'MassageTable.skin.json').write_text(json.dumps(skin,indent=1),encoding='utf8')
 # MODL/MLOD: rebuild with the 0.37.0 converter, transplant only the changed stone chunks.
 transplanted={}
 for ext,donor in MODELS:
  conv=WORK/('MassageTable.'+ext);mat=WORK/('MassageTable.materials.'+ext)
  run('ClothingMeshTool','convert',DONOR/donor,WORK/'MassageTable.json',conv,MODEL,TEXTURE,0,'animated-register',WORK/'MassageTable.skin.json');run('WorkbenchRenderTool0350','materials',conv,mat,WORK/'MassageTable.json')
  old=(SRC/('MassageTable.materials.'+ext)).read_bytes();fresh=mat.read_bytes();co,cn=chunks(old),chunks(fresh)
  assert[c[1]for c in co]==[c[1]for c in cn],ext+' chunk layout changed'
  diff=[i for i in range(len(co))if body(old,co[i])!=body(fresh,cn[i])]
  # MODL/MLOD headers only differ in the stone bounding boxes: the shipped (larger,
  # on-the-back) boxes stay, they enclose the Hot Stone pose and the board holds the rest pose.
  for i in[i for i in diff if body(old,co[i])[:4]in(b'MODL',b'MLOD')]:
   a,b=body(old,co[i]),body(fresh,cn[i]);words=sorted({k//4 for k in range(len(a))if a[k]!=b[k]})
   assert len(words)==(1 if a[:4]==b'MODL'else 24),(ext,a[:4],words)
   assert all(struct.unpack_from('<f',b,w*4)[0]<=struct.unpack_from('<f',a,w*4)[0]+1e-3 for w in words if a[:4]==b'MODL'),'MODL box grew'
   diff.remove(i)
  tags=sorted(body(old,co[i])[:4].decode()for i in diff);assert tags==['SKIN']*4+['VBUF']*4,(ext,tags)
  row,ship=staged('MassageTable.'+ext);cs=chunks(ship);out=bytearray(ship)
  for i in diff:
   assert body(ship,cs[i])==body(old,co[i]),(ext,i,'shipped chunk differs from the converter output');out[cs[i][0]:cs[i][0]+cs[i][1]]=body(fresh,cn[i])
  out=bytes(out);cs2=chunks(out);assert[i for i in range(len(cs))if body(ship,cs[i])!=body(out,cs2[i])]==diff
  (OUT/('MassageTable.'+ext)).write_bytes(out);transplanted[ext]=dict(chunks=diff,tags=tags)
  resources.append(dict(file='MassageTable.'+ext,type=row['type'],group=row['group'],instance=row['instance'],sha256=sha(out),replaces_sha256=row['sha256']))
 # Sun shadows: rebuilt from the patched models with the 0.37.0 shadow tool.
 for ext,stem,group in SUNS:
  row,old=staged('MassageTable.%s.mlod'%stem);target=OUT/('MassageTable.%s.mlod'%stem);batch=WORK/('shadow'+ext+'.txt')
  batch.write_text('|'.join([str(OUT/('MassageTable.'+ext)),str(DONOR/'01D10F34_18010000_0000000018D0EFEE.bin'),str(target),MODEL,f'{group:08X}']),encoding='utf8');run('ShadowResourceTool0311','shadow-batch',batch)
  new=target.read_bytes();assert len(new)==len(old)
  if new==old:target.unlink();continue
  resources.append(dict(file=target.name,type=row['type'],group=row['group'],instance=row['instance'],sha256=sha(new),replaces_sha256=row['sha256']))
 (OUT/'manifest.json').write_text(json.dumps(dict(version='0.37.2',resources=resources,pose_source=POSE+' t=0 (= hotStone stop end)',board_z=BOARD,stone_extent_z=extent,bones=changed,transplanted=transplanted,
  native_game_executed=False,note='rig-only fix (no effect in game, run 20261205_022415) superseded by rig+skin+geometry'),indent=1)+'\n',encoding='utf8')
 print('PASS',[(r['file'],r['sha256'][:12])for r in resources],extent)
if __name__=='__main__':main()
