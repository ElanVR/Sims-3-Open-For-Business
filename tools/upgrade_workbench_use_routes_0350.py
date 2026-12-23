"""Add missing product-use routes in private staging, preserving every mesh.

The station poses already use their original route. Products previously had
only containment aliases: source slot_route_* joints are routes too. Rebuild
only _RIG/RSLT; no atlas, preset, model, footprint or baseline resource changes.
"""
import io,json
from pathlib import Path
import numpy as np
from research_workbenches_0350 import B,O,dump
import build_workbench_objects_0350 as factory
from build_trade_objects import skeleton
from s3py.animation.rig import SkeletonRig
def main():
 out=O/'assets';manifest=json.loads((out/'manifest.json').read_text(encoding='utf8'));before={r['file']:r['sha256']for r in manifest['resources']};backup=O/'research/assets_before_use_routes_manifest.json'
 if not backup.exists():dump(backup,manifest)
 changes=[]
 for obj in manifest['objects']:
  if obj.get('slot_schema')==3:continue
  label=obj['label'];p=out/(label+'.rig');rig=SkeletonRig();rig.read(io.BytesIO(p.read_bytes()))
  for bone in list(rig.bones)[::-1]:
   if bone.name.startswith(('RoutingSlot_','ContainmentSlot_')):rig.bones.remove(bone)
  stream=io.BytesIO();rig.write(stream);p.write_bytes(stream.getvalue());source,_=skeleton(factory.BY[obj['stem'].lower()+'_cres']);routes=factory.aliases(label,source,np.array(obj['source_center']),obj['visible_in_catalog']);obj['routes']=routes;obj['slot_schema']=3;dump(out/(label+'.slots.json'),routes)
  factory.run('CommercialPhysicsTool','slots',factory.mesh.N/'Dresser_8DA50A85609E4ACC.rslt',out/(label+'.rslt'),f'{obj["keys"]["Slots"]:016X}',out/(label+'.slots.json'))
  for row in obj['resources']:
   if row['type']not in[0x8eaf13de,0xd3044521]:continue
   path=out/row['file'];row['sha256']=factory.mesh.sha(path);row['size']=path.stat().st_size
   public=next(r for r in manifest['resources']if r['file']==row['file']);public.update(row)
   if before[row['file']]!=row['sha256']:changes.append(row['file'])
 for row in manifest['resources']:
  if row['file']in changes:assert row['type']in[0x8eaf13de,0xd3044521]
  else:assert row['sha256']==before[row['file']]
 dump(out/'manifest.json',manifest);dump(out/'progress.json',manifest['objects']);dump(O/'tests/use_route_upgrade.json',dict(changed=changes,unchanged=len(before)-len(changes),meshes_preserved=True,presets_preserved=True,baseline_modified=False,native_game_executed=False))
 print('Private use routes:',len(changes),'_RIG/RSLT changed;',len(before)-len(changes),'other resources identical')
if __name__=='__main__':main()
