"""Retarget the exact adult/child purchase clips referenced by Pet Display 2029."""
from pathlib import Path
import sys,json,hashlib,io
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
from ts2_reader import Package
from ts2_anim import decode
import build_trade_animations as motion
import build_clothing_animations as clothing
from s3py.animation import ClipResource
from s3py.helpers import FNV32
from animation_retarget import rotate,multiply,unit
from precise_object_clip_0215 import PreciseObjectClip
O=Path('D:/TS3_Modding_Build/OFB/pet_shops_0_32_0');R=O/'research/animations';OUT=O/'animations'
def main():
 R.mkdir(exist_ok=True);OUT.mkdir(exist_ok=True);catalog=json.loads((B/'research/animations/ts2_catalog.json').read_text(encoding='utf8'));sources=[];graphs=[];audits=[];motion.A=R;motion.OUT=OUT;motion.CACHE={};motion.RESOURCES=[];motion.CLIPS=[];clothing.OUT=OUT
 for age in ['a','c']:
  source=age+'-buyObject-med';row=next(r for r in catalog if r['name']==source+'_anim');package=Package(row['package']);key=tuple(int(x,16)for x in row['tgi']);raw=package.read(next(e for e in package.entries if e[:3]==key));assert hashlib.sha256(raw).hexdigest()==row['sha256'];p=R/(source+'_anim.bin');p.write_bytes(raw);sources.append(dict(row,file=str(p)))
  duration=decode(raw)['duration_ms'];clip=motion.body_clip(source,'x',age,duration);p=OUT/clip['file'];c=ClipResource();c.read(io.BytesIO(p.read_bytes()));root=next(t for t in c.clip.tracks if t.track_key==FNV32.hash('b__ROOT_bind__'));forward=rotate(root.orientations.frames[0].data,[0,0,1]);backwards=bool(forward[2]<-.9)
  if backwards:
   correction=np.array([0.,1.,0.,0.])
   for f in root.orientations.frames:f.data=unit(multiply(correction,np.array(f.data))).tolist()
   if root.positions:
    for f in root.positions.frames:f.data=rotate(correction,np.array(f.data)).tolist()
   c.clip=PreciseObjectClip(c.clip);s=io.BytesIO();c.write(s);p.write_bytes(s.getvalue());h=hashlib.sha256(p.read_bytes()).hexdigest()
   for r in motion.RESOURCES+motion.CLIPS:
    if r['file']==p.name:r['sha256']=h
  clip['sha256']=hashlib.sha256(p.read_bytes()).hexdigest();audits.append(dict(source=source,initial_root_forward=list(forward),native_forward_correction=backwards,duration_ms=duration,events=decode(raw)['events']))
  name='ElanvrOFBPetDisplayBuy'+('Child'if age=='c'else'');graphs.append(clothing.state_graph(name,['x'],{'Enter':{},'Start':{'x':clip},'Exit':{}},{'Enter':['Start','Exit'],'Start':['Exit'],'Exit':[]}));print(name,duration,'ms',flush=True)
 (OUT/'manifest.json').write_text(json.dumps(dict(version='0.32.0',resources=motion.RESOURCES,clips=motion.CLIPS,graphs=graphs,sources=sources,axis_audit=audits,native_game_tested=False,object_has_animated_door=False,original_contract='Pet Display semiglobal 7FA083E3 BHAV2029 /STR#81,82 index1',restock_contract='Original global restock callbacks; existing common restock animations retained'),indent=2),encoding='utf8')
 print('Pet purchase animations complete',len(motion.RESOURCES))
if __name__=='__main__':main()
