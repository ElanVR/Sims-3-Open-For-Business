"""Read installed booth rigs, approach slots and real body/object CLIP roots."""
from pathlib import Path
import io,json,sys
import numpy as np
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from animation_retarget import rotate,COORDINATES
from build_clothing_objects import original,AXIS
from build_trade_objects import skeleton
from dbpf import read_index,read_resource
from s3py.animation import ClipResource
from s3py.animation.rig import SkeletonRig
from s3py.helpers import FNV32
from native_animation_slots import read_slots
O=Path('D:/TS3_Modding_Build/OFB/booth_orientation_0_26_7')
def vector(v):return np.round(v,5).tolist()
def main():
 O.mkdir(parents=True,exist_ok=True)
 current=json.loads((B/'.project/current_release.json').read_text());package=Path(current['installation']['installed_package']);index={e[:3]:e for e in read_index(package)}
 objects=json.loads((B/'local_ts3_clothing_objects/manifest.json').read_text());animations=json.loads((B/'local_ts3_clothing_animations/manifest.json').read_text());report=dict(version=current['version'],objects=[],graphs=[],axes=dict(clothing_positive_y=vector(rotate(AXIS,[0,1,0])),sim_positive_y=vector(rotate(COORDINATES,[0,1,0]))),native_game_executed=False)
 for obj in objects['objects']:
  if not (obj['label'].startswith('FittingBooth')or'Rack'in obj['label']):continue
  label=obj['label'];rigraw=read_resource(package,index[0x8eaf13de,0,obj['keys']['Model']]);r=SkeletonRig();r.read(io.BytesIO(rigraw));bones={bone.name:bone for bone in r.bones};rows=[]
  source,_=skeleton(Path(obj['source_cres']));world=source.world(source.bind())
  raw=read_resource(package,index[0xd3044521,0,obj['keys']['Slots']])
  for slot in read_slots(raw):
   if slot['kind']=='route':rows.append(dict(name=slot.get('name',slot.get('name_hash')),position=vector(slot['matrix'][:,3]),forward=vector(slot['matrix'][:,:3]@np.array([0,0,1]))))
  record=dict(label=label,mesh_axis=obj['axis'],routes=rows,rig_roots=[dict(name=name,p=vector(bones[name].position),q=vector(bones[name].orientation))for name in ['transformBone','OFB_attachment','root_trans','root_rot']if name in bones])
  report['objects'].append(record)
 clips={c['name']:c for c in animations['clips']}
 for graph in animations['graphs']:
  if not any(word in graph['name']for word in ['ClothingBooth','FittingBooth']):continue
  phases=[]
  for phase,roles in graph.get('states',{}).items():
   for role,name in roles.items():
    record=clips[name];key=(record['type'],record['group'],record['instance']);c=ClipResource();c.read(io.BytesIO(read_resource(package,index[key])))
    root=next((t for t in c.clip.tracks if t.track_key==FNV32.hash('b__ROOT_bind__'if role in ['x','y']else'root_rot')),None)
    if root is None:continue
    pos=root.positions.frames if root.positions else [];ori=root.orientations.frames if root.orientations else []
    phases.append(dict(phase=phase,role=role,source=record['source'],name=name,first_position=vector(pos[0].data)if pos else None,last_position=vector(pos[-1].data)if pos else None,first_forward=vector(rotate(ori[0].data,[0,0,1]))if ori else None,last_forward=vector(rotate(ori[-1].data,[0,0,1]))if ori else None))
  report['graphs'].append(dict(name=graph['name'],phases=phases))
 (O/'orientation_audit_before.json').write_text(json.dumps(report,indent=2))
 print(json.dumps(dict(version=report['version'],axes=report['axes'],objects=[dict(label=o['label'],routes=o['routes'])for o in report['objects']]),indent=2))
if __name__=='__main__':main()
