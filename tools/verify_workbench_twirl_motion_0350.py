"""Read serialized CLIPs against original FK roots and mirrored route frames.

The software sheet is a geometric inspection, never a TS3 rendering claim.
"""
import io,json,bisect,math,copy
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw,ImageFont
from research_workbenches_0350 import B,O,dump
from animation_retarget import Skeleton,source_skeleton,target_skeleton,source_pose,rotate,multiply,inverse,unit,COORDINATES
from social_motion_source_0338 import read_anim
from clip_verify import read_clip
from s3py.animation.rig import SkeletonRig
from s3py.helpers import FNV32
COUNT=0
def check(v,msg):
 global COUNT
 COUNT+=1
 if not v:raise AssertionError(msg)
def value(keys,frame,rotation=False):
 frames=[k[0]for k in keys];i=bisect.bisect_right(frames,frame)-1
 if i<0:return np.array(keys[0][1])
 if i>=len(keys)-1:return np.array(keys[-1][1])
 a=np.array(keys[i][1]);b=np.array(keys[i+1][1]);t=(frame-frames[i])/(frames[i+1]-frames[i])
 if rotation and np.dot(a,b)<0:b=-b
 result=a*(1-t)+b*t;return unit(result)if rotation else result
def pose(rig,clip,frame):
 result=rig.bind()
 for name in rig.names:
  p,q=result[name];h=FNV32.hash(name)
  for kind in[1,2]:
   keys=clip['curves'].get((h,kind))
   if keys:
    v=value(keys,frame,kind==2)
    if kind==1:p=v
    else:q=unit(v)
  result[name]=(p,q)
 return result
def transformed(rig,clip,frame,route):
 w=rig.world(pose(rig,clip,frame));rp,rq=route;return{n:(rp+rotate(rq,p),unit(multiply(rq,q)))for n,(p,q)in w.items()}
def mirror_error(a,b):
 maximum=0.
 for name in['Pelvis','Spine0','Spine1','Spine2','Head','L_UpperArm','L_Forearm','L_Hand','L_Thigh','L_Calf','L_Foot','R_UpperArm','R_Forearm','R_Hand','R_Thigh','R_Calf','R_Foot']:
  n='b__'+name+'__';other='b__'+(name.replace('L_','R_',1)if name.startswith('L_')else name.replace('R_','L_',1)if name.startswith('R_')else name)+'__';expected=a[n][0]*np.array([-1.,1.,1.])+np.array([-1.,0.,0.]);maximum=max(maximum,float(np.linalg.norm(expected-b[other][0])))
 return maximum
def main():
 manifest=json.loads((O/'toy_motion/manifest.json').read_text(encoding='utf8'));rows=manifest['resources'];rigfile=O/'assets/CraftTwirl.rig';rawrig=SkeletonRig();rawrig.read(io.BytesIO(rigfile.read_bytes()));obj=Skeleton({b.name:dict(p=np.array(b.position),q=unit(np.array(b.orientation)),parent=b.parent.name if b.parent else None)for b in rawrig.bones});ow=obj.world(obj.bind());routes=[ow['RoutingSlot_'+str(i)]for i in[0,1]];maximum=0.;root_error=0.;frames=0;examples={}
 for age in['c','p']:
  native=target_skeleton(str(O/'research/toddler/puRig.rig')if age=='p'else'cuRig.rig');original=source_skeleton(str(O/'research/toddler/puSkel_controls.cres')if age=='p'else'cuSkel_controls.cres')
  bodyrows=[r for r in rows if r.get('source_age')==age and r['side']==0]
  for r in bodyrows:
   mate=next(s for s in rows if s.get('source_age')==age and s['side']==1 and s['phase']==r['phase']);clips=[read_clip((O/'toy_motion'/s['file']).read_bytes())for s in[r,mate]];check(clips[0]['frames']==clips[1]['frames'],'Mirrored phase durations match');check(clips[0]['frames']>=2,'A held pose has a real finite interval');anim=read_anim(O/'research/animations'/(r['source']+'_anim.bin'))
   # Independent FK-root check needs only original root channels. It never
   # evaluates the exporter's retargeting or external-contact implementation.
   if r['foot_contact_mode']=='FK':
    for frame in range(clips[0]['frames']):
     source,_=source_pose(original,anim,min(anim['duration_ms'],int(frame*1000/30+1/6)),False);expected=rotate(COORDINATES,original.world(source)['root_rot'][0]);actual=pose(native,clips[0],frame)['b__ROOT_bind__'][0];error=float(np.linalg.norm(actual-expected));root_error=max(root_error,error);check(error<.012,'FK phase does not acquire dormant bind-foot constraints')
   for frame in range(clips[0]['frames']):
    worlds=[transformed(native,c,frame,routes[side])for side,c in enumerate(clips)];error=mirror_error(*worlds);maximum=max(maximum,error);check(error<.012,'Both routes preserve reflected body geometry');frames+=1
   examples[age,r['phase']]=(native,clips)
 # Faults are applied after reading actual bytes, leaving metadata untouched.
 a,b=[transformed(*[examples['c','Slow'][0],c],20,routes[s])for s,c in enumerate(examples['c','Slow'][1])];negative=[]
 for name,mutate in [('half_turn',lambda w:w.update({n:(np.array([-p[0],p[1],-p[2]]),q)for n,(p,q)in w.items()})),('bind_leg',lambda w:w.__setitem__('b__R_Foot__',(np.array([0.,0.,0.]),w['b__R_Foot__'][1]))),('collapsed_arm',lambda w:w.__setitem__('b__R_Hand__',w['b__R_UpperArm__']))]:
  broken=copy.deepcopy(b);mutate(broken)
  try:check(mirror_error(a,broken)<.012,'Reject '+name)
  except AssertionError:negative.append(name)
  else:raise AssertionError('Survived: '+name)
 image=Image.new('RGB',(1560,660),(236,240,244));draw=ImageDraw.Draw(image);font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',16);small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',13);draw.text((18,8),'Recursos serializados: proyección de esqueletos, no captura de TS3',(28,39,54),font=font)
 stages=[('Start',0),('Start',-1),('Mount',-1),('Slow',.5),('Stop',-1),('Success',-1)]
 for row,age in enumerate(['c','p']):
  for col,(phase,fraction)in enumerate(stages):
   x,y=col*260,row*305+40;rig,clips=examples[age,phase];frame=clips[0]['frames']-1 if fraction==-1 else int((clips[0]['frames']-1)*fraction);draw.rectangle((x+5,y+3,x+254,y+299),fill='white',outline=(180,190,200));draw.text((x+14,y+10),('Niño'if age=='c'else'Niño pequeño')+' · '+phase,(25,40,60),font=small)
   def project(p):return(x+130+(p[0]+.5-p[2]*.40)*90,y+240-p[1]*115-p[2]*30)
   for side,clip in enumerate(clips):
    w=transformed(rig,clip,frame,routes[side]);color=(37,97,170)if side==0 else(194,78,34)
    for n,bone in rig.bones.items():
     parent=bone['parent']
     if parent and n in ['b__Pelvis__','b__Spine0__','b__Spine1__','b__Spine2__','b__Neck__','b__Head__',*['b__'+s+'_'+j+'__'for s in['L','R']for j in['Clavicle','UpperArm','Forearm','Hand','Thigh','Calf','Foot','Toe']]]:draw.line((project(w[parent][0]),project(w[n][0])),fill=color,width=3)
    head=project(w['b__Head__'][0]);draw.ellipse((head[0]-7,head[1]-8,head[0]+7,head[1]+6),outline=color,width=2)
   draw.line((x+25,y+250,x+235,y+250),fill=(149,166,145),width=2)
 path=O/'tests/Twirl_serialized_skeletons.png';image.save(path)
 dump(O/'tests/twirl_motion_verification.json',dict(status='PASS',checks=COUNT,paired_frames=frames,max_mirror_error_m=maximum,max_fk_root_error_m=root_error,negative_controls=negative,software_preview=str(path),native_game_executed=False,scope='Every serialized child/toddler body frame in both original route frames; FK roots checked against source curves; no native rendering'))
 print('Twirl serialized motion PASS:',COUNT,'checks;',frames,'paired frames; max mirror error',round(maximum,5),'m; FK root error',round(root_error,5),'m')
if __name__=='__main__':main()
