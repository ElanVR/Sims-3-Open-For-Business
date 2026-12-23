"""Packed restaurant reading clips/mesh, diagnostic render (not game capture)."""
import io,json,sys,subprocess
import numpy as np
from PIL import Image,ImageDraw
from animation_retarget import *
from animation_preview import CHAINS,render,font
from s3py.helpers import FNV32
from s3py.animation.rig import BoneDelta
from clip_verify import read_clip
B=BASE;O=B/'local_ts3_restaurant_reception';m=json.loads((O/'manifest.json').read_text());tgt=target_skeleton();src=source_skeleton()
body=read_clip((O/next(c['file']for c in m['clips']if c['name']=='a_elanvrOFB_podium_browse_menu_general_loop_x')).read_bytes())
prop=read_clip((O/next(c['file']for c in m['clips']if c['name'].startswith('a2o_')and 'Read' in c['name'])).read_bytes())
def posed(skeleton,clip,frame):
 pose=skeleton.bind()
 for n in skeleton.names:
  p,q=pose[n]
  for kind in (1,2):
   keys=clip['curves'].get((FNV32.hash(n),kind))
   if keys:
    data=next((v for f,v in reversed(keys)if f<=frame),keys[0][1])
    if kind==1:p=np.array(data)
    else:q=unit(data)
  pose[n]=(p,q)
 return pose
rig=SkeletonRig();rig.read(io.BytesIO((O/'RestaurantMenu.rig').read_bytes()));ps=Skeleton({b.name:dict(p=np.array(b.position),q=np.array(b.orientation),parent=b.parent.name if b.parent else None)for b in rig.bones});pw=ps.world(posed(ps,prop,0));byhash={FNV32.hash(n):v for n,v in pw.items()}
meshes=json.loads(subprocess.check_output([str(B/'build/object_tools/RestockMeshTool.exe'),'geometry',str(O/'RestaurantMenu.modl')],text=True))
bond=BoneDelta();bond.read(io.BytesIO((RESEARCH/'afBottomPantsSkinnyLegLowRise_longnormal.bond').read_bytes()));delta=bond.deltas[FNV32.hash('b__R_Hand_slot')]
image=Image.new('RGB',(1280,660),'#fafbfd');draw=ImageDraw.Draw(image);draw.text((25,15),'Carta · lectura de archivos exportados TS3 (fuera del juego)',font=font(22),fill='#182f46')
for column,frame in enumerate([0,45,90]):
 tp=posed(tgt,body,frame);tw=tgt.world(tp);handp,handq=tw['b__R_Hand__'];anchor=handp+rotate(handq,np.array(delta.position));aq=multiply(handq,np.array(delta.orientation));geometry=[]
 for mesh in meshes:
  skin={v['hash']:np.array(v['matrix']).reshape(4,3)for v in mesh['skin_bones']};vertices=[]
  for v in mesh['vertices']:
   p=np.array(v['position']);out=np.zeros(3)
   for index,w in zip(v['blend_indices'],v['blend_weights']):
    if not w:continue
    h=mesh['joints'][index];mat=skin[h];bp,bq=byhash[h];out+=(rotate(bq,p@mat[:3]+mat[3])+bp)*w
   vertices.append(anchor+rotate(aq,out))
  faces=np.array(mesh['indices']).reshape(-1,3);geometry.append((vertices,faces))
 render(draw,{n:p for n,(p,q)in tw.items()},CHAINS,(210+column*430,590),False,geometry,f'{frame/30:.2f} s',color='#00735c')
draw.text((25,620),'Malla, rig, curvas y offsets CAS normales reales. No prueba el mezclado del motor ni sustituye la comparación en TS3.',font=font(15),fill='#3b5063');image.save(B/'build/restaurant_reading_preview.png')
print('Saved packed reading preview')
