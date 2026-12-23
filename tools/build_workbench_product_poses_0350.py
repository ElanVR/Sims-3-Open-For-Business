"""Read original CT - Pose Self on Craft Stn instead of guessing orientations."""
from pathlib import Path
import sys,json,io,struct
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
from build_workbench_animations_0350 import BY,A,save,graph,sha
import build_workbench_animations_0350 as motion
from animation_retarget import COORDINATES,source_pose,rotate,multiply,inverse,unit
from build_trade_objects import skeleton
from build_business_animations import make_clip,rcol_chunks
import build_trade_animations as jazz
from package_mod import fnv
from research_workbenches_0350 import O,dump
OUT=O/'product_poses'
def main():
 OUT.mkdir(exist_ok=True);motion.OUT=OUT;logic=json.loads((O/'research/original/EP3_logic.json').read_text(encoding='utf8'));assets=json.loads((O/'assets/manifest.json').read_text(encoding='utf8'))['objects'];rules=json.loads((O/'research/recipes.json').read_text(encoding='utf8'))['recipes'];resources=[];poses=[]
 for recipe in rules:
  obj=next(o for o in assets if o['label']=='Craft'+recipe['label']);group={'JackBox':'7FE1FE8A','Kite':'7FEF86EB','Sprinkler':'7F05E901'}.get(recipe['label'],obj['group'])
  # Utility robots are represented by their saleable base, not a moving body.
  if recipe['id']in[14,15,16,17]:group='7FC35F6C'if recipe['id']in[14,15]else'7F0BEAE0'
  callback=next(r for r in logic['resources']if r['group']==group and r['name']=='CT - Pose Self on Craft Stn');anims=[n for n in callback['nodes']if n['opcode']==0x69]
  if not anims:poses.append(dict(recipe=recipe['id'],animated=False,callback_tgi=callback['tgi'],callback_sha256=callback['sha256']));continue
  assert len(anims)==1;index=int.from_bytes(bytes.fromhex(anims[0]['operands'])[:2],'little');strings=next(r['strings']for r in logic['other']if r['group']==group and r['instance']=='0086');source=strings[index];rig,_=skeleton(BY[obj['stem'].lower()+'_cres']);anim=motion.read_anim(A/(source+'_anim.bin'));original,_=source_pose(rig,anim,0,False);converted={n:(rotate(COORDINATES,p),unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES))))for n,(p,q)in original.items()};converted['OFB_attachment']=(np.zeros(3),np.array([0.,0.,0.,1.]));name='a2o_elanvrOFB0350_BenchProduct'+str(recipe['id']);key,raw=make_clip(name,None,[converted,converted],positions=True,actor='product');clip=motion.save(name,raw,dict(source=source,source_sha256=sha(A/(source+'_anim.bin')),frames=2,recipe=recipe['id'],callback_tgi=callback['tgi'],callback_sha256=callback['sha256'],original_string_index=index));resources.append(clip)
  states={'Enter':{},'Start':{'product':clip},'Exit':{}};name='ElanvrOFB0350BenchProduct'+str(recipe['id']);raw=bytearray(jazz.graph(name,['product'],states))
  for off,size in rcol_chunks(raw):
   if raw[off:off+4]==b'S_SM':marker=raw.index(b'\xef\xbe\xad\xde',off,off+size);struct.pack_into('<I',raw,marker+4,9)
   if raw[off:off+4]==b'Play':struct.pack_into('<ff',raw,off+104,0.,0.)
  p=OUT/(name+'.jazz');p.write_bytes(raw);resources.append(dict(type=0x02d5df13,group=0,instance=fnv(name),name=name,file=p.name,sha256=sha(p)));poses.append(dict(recipe=recipe['id'],animated=True,graph=name,clip=clip['name'],callback_tgi=callback['tgi']))
 dump(OUT/'manifest.json',dict(version='0.35.0',poses=poses,resources=resources,native_game_tested=False));print('Original bench product poses:',len(resources),'resources')
if __name__=='__main__':main()
