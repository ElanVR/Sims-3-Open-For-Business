"""Independent TS2 admission and rotating display CLIP/JAZZ conversion."""
from pathlib import Path
import json,io,math,hashlib,sys,inspect
import numpy as np
from animation_retarget import BASE,source_pose,rotate,multiply,inverse,unit,COORDINATES as D
from build_trade_objects import skeleton
import build_trade_animations as motion
import build_clothing_animations as clothing
from build_business_animations import make_clip
from ts2_anim import decode
from package_mod import fnv
A=BASE/'research/commercial_objects/assets';S=BASE/'research/commercial_objects/animations';O=BASE/'local_ts3_commercial_animations'
ROWS=json.loads((A/'assets.json').read_text(encoding='utf8'))
def original(name):return A/next(r['file']for r in ROWS if r['name'].lower()==name.lower())
def attachment_clip(*args,**kwargs):
 previous=clothing.D
 try:
  clothing.D=D;return clothing.object_clip(*args,**kwargs)
 finally:clothing.D=previous
def object_clip(source,cres,role,duration):
 anim=decode((S/(source+'_anim.bin')).read_bytes());skel,_=skeleton(original(cres));poses=[]
 count=max(2,math.ceil(duration*.03)+1)
 for frame in range(count):
  p,_=source_pose(skel,anim,min(frame*1000/30,anim['duration_ms']),False)
  pose={n:(rotate(D,v),unit(multiply(multiply(D,q),inverse(D))))for n,(v,q)in p.items()};pose['OFB_attachment']=(np.zeros(3),np.array([0.,0.,0.,1.]));poses.append(pose)
 name='o_elanvrOFB_commercial_'+source.replace('-','_')+'_'+role;key,raw=make_clip(name,None,poses,positions=True,actor=role);return motion.save(name,key,raw,dict(source=source,frames=count,duration_ms=duration))
def main():
 O.mkdir(exist_ok=True);motion.A=S;motion.OUT=O;motion.CACHE={};motion.RESOURCES=[];motion.CLIPS=[];clothing.SOURCE=S;clothing.OUT=O;clothing.original=original;graphs=[]
 for age in ['a','c']:
  source=age+'2o-bandATron-use';duration=decode((S/(source+'_anim.bin')).read_bytes())['duration_ms']
  states={'Enter':{},'Start':{'x':motion.body_clip(source,'x',age,duration),'machine':object_clip('o2'+age+'-bandATron-use','bandatron_cres','machine',duration),'ticket':attachment_clip('o2a-bandATron-ticket-hand-pose'if age=='a'else'o2c-bandATron-ticket-hand','accessoryBandatronTicket_cres','ticket',age+'Hand',age,duration,'r_hand_grip'),'printed':attachment_clip('o2a-bandATron-ticket-pose'if age=='a'else'o2c-bandATron-ticket','accessoryBandatronTicket_cres','printed',age+'Slot',age,duration)},'Exit':{}}
  name='ElanvrOFBTicketUse'+('Child'if age=='c'else'');graphs.append(clothing.state_graph(name,['x','machine','ticket','printed'],states,{'Enter':['Start'],'Start':['Exit'],'Exit':[]}))
 clip=object_clip('o-displayCarRotating-rotate360','displayCarRotating_cres','platform',32733)
 states={'Enter':{},'LoopRotate':{'platform':clip},'Exit':{}};name='ElanvrOFBCarDisplayRotate';raw=motion.graph(name,['platform'],states);file=O/(name+'.jazz');file.write_bytes(raw);motion.RESOURCES.append(dict(type=0x2d5df13,group=0,instance=fnv(name),file=file.name,sha256=hashlib.sha256(raw).hexdigest()));graphs.append(dict(name=name,actors=['platform'],original_source='o-displayCarRotating-rotate360',loop=True))
 result=dict(resources=motion.RESOURCES,clips=motion.CLIPS,graphs=graphs,sources=json.loads((S/'sources.json').read_text(encoding='utf8')),in_game_tested=False,limitations=['Original facial blend shapes and TS2 sound event playback are not converted','Native TS3 contact and full interaction timing require game validation'])
 (O/'manifest.json').write_text(json.dumps(result,indent=2),encoding='utf8');print('Commercial motion',len(result['resources']))
if __name__=='__main__':main()
