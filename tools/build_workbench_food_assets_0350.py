"""Original MunchieBot delivery props in a private, separate asset stage.

The workstation/accessory manifests and their bytes remain untouched. Only
the existing material/skin/physics helpers are reused with new output paths.
"""
import json,struct,copy
import numpy as np
from pathlib import Path
import build_workbench_accessories_0350 as props
from research_workbenches_0350 import O,dump
from package_mod import fnv

def main():
 rows=json.loads((O/'research/food_assets/assets.json').read_text(encoding='utf8'))
 variants=[]
 for ending in['One','Empty']:
  for row in rows:
   if row['name'].lower().startswith('foodtraytakeout_'):
    variant=dict(row);variant['name']='foodTrayTakeOut'+ending+row['name'][len('foodTrayTakeOut'):];variants.append(variant)
 props.factory.ROWS+=rows+variants;props.factory.BY.update({r['name'].lower():Path(r['file'])for r in rows+variants})
 original_geometry=props.factory.geometry;original_load=props.factory.load_resource
 def geometry(stem,*args):
  ending='One'if stem.endswith('One')else'Empty'if stem.endswith('Empty')else None
  def load(path,version):
   resource=copy.deepcopy(original_load(path,version));geo=resource.nodes[0].geometry;wanted='foodboxesone'if ending=='One'else'foodboxesnone';index=next(i for i,n in enumerate(geo.morph_names)if n[1]==wanted)
   for data in geo.data_groups:
    for i,key in enumerate(data.keys):
     if index not in key:continue
     j=key.index(index)
     if data.dVerts[j]:data.vertices[i]=tuple(np.array(data.vertices[i])+np.array(data.dVerts[j][i]))
     if data.dNorms[j]:data.normals[i]=tuple(np.array(data.normals[i])+np.array(data.dNorms[j][i]))
   return resource
  if ending:props.factory.load_resource=load
  try:return original_geometry(stem,*args)
  finally:props.factory.load_resource=original_load
 props.factory.geometry=geometry
 props.OUT=O/'food_assets';props.SPECS=[('WorkbenchChineseTray','foodTrayTakeOut','WorkbenchTakeoutTray'),('WorkbenchChineseTrayOne','foodTrayTakeOutOne','BusinessAnimationProp'),('WorkbenchChineseTrayEmpty','foodTrayTakeOutEmpty','BusinessAnimationProp'),('WorkbenchChineseBox','foodEatTakeOut','BusinessAnimationProp'),('WorkbenchPizzaCarry','foodPizzaBox','BusinessAnimationProp')]
 props.main()
 manifest=json.loads((props.OUT/'manifest.json').read_text(encoding='utf8'));manifest['resources']=[r for r in manifest['resources']if r['type']!=0xf3a38370]
 # The common helper's final alias table has a fixed key. Give this stage
 # its own key so the two NGMPs can coexist in the eventual single package.
 aliases=[('OFB_'+r['label'],r['keys']['OBJD'])for r in manifest['objects']];p=props.OUT/'WorkbenchFood.ngmp';p.write_bytes(struct.pack('<II',1,len(aliases))+b''.join(struct.pack('<QQ',fnv(n),k)for n,k in aliases));manifest['resources'].append(dict(type=0xf3a38370,group=0,instance=fnv('Elanvr.OFB0350.FoodContainers'),file=p.name,sha256=props.mesh.sha(p),size=p.stat().st_size))
 manifest['scope']='Original delivery geometry/rigs/materials; tray full/one/empty GMDC morphs baked independently; native food scenes remain pending';manifest['morphs']={'WorkbenchChineseTrayOne':'foodtraytakeoutblend::foodboxesone','WorkbenchChineseTrayEmpty':'foodtraytakeoutblend::foodboxesnone'};dump(props.OUT/'manifest.json',manifest)
 models={r['label']:r['keys']['Model']for r in manifest['objects']};code='using Sims3.SimIFace;\nnamespace Elanvr.OpenForBusiness{internal static class WorkbenchFoodModels{\n'
 for label,key in sorted(models.items()):code+='internal const ulong '+label+'=0x%016XUL;\n'%key
 code+='}}\n';(props.factory.B/'modules/services/crafting/WorkbenchFoodModels.cs').write_text(code,encoding='utf8')
 print('Original food container assets:',len(manifest['resources']),'private resources')

if __name__=='__main__':main()
