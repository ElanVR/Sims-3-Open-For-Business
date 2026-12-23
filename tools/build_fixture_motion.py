"""Original grocery reach animation and synchronized animated freezer door."""
import json,sys,hashlib,io,math
from pathlib import Path
import numpy as np
from animation_retarget import BASE as B,source_pose,rotate,multiply,inverse,unit,COORDINATES
from build_trade_objects import skeleton,D
from ts2_reader import Package
from ts2_anim import decode
from build_business_animations import make_clip
import build_trade_animations as motion
import build_clothing_animations as clothing
from package_mod import fnv
O=B/'local_ts3_fixture_motion';S=B/'research/shop_fixtures/animations';A=B/'research/shop_fixtures/assets'
def main():
 O.mkdir(exist_ok=True);S.mkdir(exist_ok=True);catalog=json.loads((B/'research/animations/ts2_catalog.json').read_text(encoding='utf8'));needed={age+'2o-foodDisplay'+kind+'-get_anim'for age in ['a','c']for kind in ['Case','Low']}|{'o2a-fooddisplayFrdge-door-anim_anim','o2c-fooddisplayFrdge-door-anim_anim','o2c-foodDisplayLow-get-stepstool_anim'};sources=[];packs={}
 for row in catalog:
  if row['name']not in needed:continue
  p=packs.setdefault(row['package'],Package(row['package']));key=tuple(int(x,16)for x in row['tgi']);entry=next(e for e in p.entries if e[:3]==key);raw=p.read(entry);assert hashlib.sha256(raw).hexdigest()==row['sha256'];(S/(row['name']+'.bin')).write_bytes(raw);sources.append(row)
 assert len(sources)==len(needed)
 clothing.OUT=O;motion.A=S;motion.OUT=O;motion.CACHE={};motion.RESOURCES=[];motion.CLIPS=[];graphs=[];rows=json.loads((A/'assets.json').read_text(encoding='utf8'));by={r['name'].lower():A/r['file']for r in rows}
 for age in ['a','c']:
  for kind in ['Case','Low']:
   name='ElanvrOFBFoodDisplay'+kind+('Child'if age=='c'else'');source=age+'2o-foodDisplay'+kind+'-get';duration=decode((S/(source+'_anim.bin')).read_bytes())['duration_ms'];actors=['x'];start={'x':motion.body_clip(source,'x',age,duration)}
   if kind=='Case':
    original='o2'+age+'-fooddisplayFrdge-door-anim';anim=decode((S/(original+'_anim.bin')).read_bytes());skel,_=skeleton(by['fooddisplayfreezercaseempty_cres']);poses=[]
    for frame in range(max(2,math.ceil(duration*.03)+1)):
     pose,_=source_pose(skel,anim,min(frame*1000/30,anim['duration_ms']),False);pose={n:(rotate(COORDINATES,v),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES))))for n,(v,q)in pose.items()};pose['OFB_attachment']=(np.zeros(3),np.array([0.,0.,0.,1.]));poses.append(pose)
    alias='o_elanvrOFB_food_freezer_'+age;key,raw=make_clip(alias,None,poses,positions=True,actor='display');start['display']=motion.save(alias,key,raw,dict(source=original,duration_ms=duration,frames=len(poses)));actors.append('display')
   if kind=='Low'and age=='c':
    original='o2c-foodDisplayLow-get-stepstool';anim=decode((S/(original+'_anim.bin')).read_bytes());clothing_assets=json.loads((B/'research/clothing/assets/assets.json').read_text(encoding='utf8'));cres=B/'research/clothing/assets'/next(r['file']for r in clothing_assets if r['name'].lower()=='stepstool_cres');skel,_=skeleton(cres);poses=[]
    for frame in range(max(2,math.ceil(duration*.03)+1)):
     pose,_=source_pose(skel,anim,min(frame*1000/30,anim['duration_ms']),False);pose={n:(rotate(D,v),unit(multiply(multiply(D,q),inverse(D))))for n,(v,q)in pose.items()};pose['OFB_attachment']=(np.zeros(3),np.array([0.,0.,0.,1.]));poses.append(pose)
    alias='o_elanvrOFB_food_child_stool';key,raw=make_clip(alias,None,poses,positions=True,actor='stool');start['stool']=motion.save(alias,key,raw,dict(source=original,duration_ms=duration,frames=len(poses)));actors.append('stool')
   graphs.append(clothing.state_graph(name,actors,{'Enter':{},'Start':start,'Exit':{}},{'Enter':['Start'],'Start':['Exit'],'Exit':[]}))
 (O/'manifest.json').write_text(json.dumps(dict(resources=motion.RESOURCES,clips=motion.CLIPS,graphs=graphs,sources=sources,in_game_tested=False),indent=2),encoding='utf8');print('Grocery animation resources',len(motion.RESOURCES))
if __name__=='__main__':main()
