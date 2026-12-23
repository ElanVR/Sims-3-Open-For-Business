"""Original crafting tools/materials and robot bodies, private staging only.

Static accessories retain the original SHPE visibility and skin palette. They
are not catalog products and never share resource IDs with released objects.
"""
from pathlib import Path
import sys,json,struct,subprocess
import numpy as np
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import build_workbench_objects_0350 as factory
from package_mod import fnv
from research_workbenches_0350 import O,dump
from animation_retarget import COORDINATES
mesh=factory.mesh
OUT=O/'accessories'
SPECS=[
 ('WorkbenchHammer','accessoryToolsHammer','BusinessAnimationProp'),
 ('WorkbenchWrench','accessoryToolsWrench','BusinessAnimationProp'),
 ('WorkbenchScrewdriver','accessoryToolsScrewDriver','BusinessAnimationProp'),
 *[(f'WorkbenchToy{stage}{color.title()}',stem,'BusinessAnimationProp','accessorytoymaterialworkstate_materials_'+color)for stage,stem in [('Raw','accessoryToyMaterial'),('Work','accessoryToyMaterialWorkState')]for color in ['brick','plastic','wood']],
 ('WorkbenchFlowerBundle','accessoryFlowersBundle','BusinessAnimationProp'),
 ('WorkbenchFlowerWork','accessoryFlowersPartialCompletion','BusinessAnimationProp'),
 ('WorkbenchRobotRaw','accessoryCraftingStationRobotRawState','BusinessAnimationProp'),
 ('WorkbenchCleanBody','robotRoverClean','WorkbenchRobotBody'),
 ('WorkbenchHydroBody','robotRoverHydro','WorkbenchRobotBody'),
 ('WorkbenchMunchieBody','robotHoverMunchie','WorkbenchRobotBody'),
 ('WorkbenchSentryBody','robotHoverSentry','WorkbenchRobotBody')]
SPECS.extend([('WorkbenchRemote','TVAccessoryRemote','BusinessAnimationProp'),('WorkbenchKiteSpool','accessoryKiteSpool','BusinessAnimationProp'),('WorkbenchKiteFlyer','kiteFlyer','BusinessAnimationProp'),('WorkbenchKiteFlyerEvil','kiteFlyerEvil','BusinessAnimationProp')])
def main():
 OUT.mkdir(exist_ok=True);factory.OUT=OUT;factory.modern.OUT=OUT;mesh.OUT=OUT;mesh.original=factory.original;mesh.atlas.O=OUT;mesh.atlas.original=factory.original;mesh.trade.original=factory.original;mesh.atlas.texture=mesh.trade.texture;mesh.make_atlas=factory.atlas
 resources=[];objects=[]
 prior=json.loads((OUT/'manifest.json').read_text(encoding='utf8'))['objects']if '--resume'in sys.argv and(OUT/'manifest.json').exists()else[]
 for spec in SPECS:
  label,stem,script=spec[:3]
  saved=next((r for r in prior if r['label']==label),None)
  if saved and saved.get('solar_schema')==1 and all((OUT/r['file']).exists()and mesh.sha(OUT/r['file'])==r['sha256']for r in saved['resources']):objects.append(saved);resources.extend(saved['resources']);continue
  keys={k:fnv('Elanvr.OFB0350.Accessory.'+label+'.'+k)for k in ['Model','Texture','Footprint','Slots','OBJD','OBJK','Name','Description']};model=keys['Model'];source,indices,pi,skin,_=mesh.add_rig(label,stem+'_cres',COORDINATES,np.zeros(3));groups=factory.geometry(stem,source,indices,pi,np.zeros(3));assert groups,stem
  if len(spec)>3:
   for group in groups:
    if group['source_part']=='materials':group['material']=spec[3];group['properties']=mesh.props(spec[3])
  size=factory.atlas(groups,label);dump(OUT/(label+'.json'),groups);dump(OUT/(label+'.skin.json'),skin);routes=factory.aliases(label,source,np.zeros(3),False);dump(OUT/(label+'.slots.json'),routes);own=[]
  def add(t,g,k,p):
   row=dict(type=t,group=g,instance=k,file=p.name,sha256=mesh.sha(p),size=p.stat().st_size);own.append(row);resources.append(row)
  add(0x8eaf13de,0,model,OUT/(label+'.rig'));add(0xb2d882,0,keys['Texture'],OUT/(label+'.dds'));donor=B/'research/retail_0_6/native'
  for t,g,ext,file in [(0x1661233,0x18000001,'modl','01661233_18000001_0000000018D0EFEE.bin'),(0x1d10f34,0x18000000,'mlod','01D10F34_18000000_0000000018D0EFEE.bin')]:
   target=OUT/(label+'.'+ext);factory.run('ClothingMeshTool','convert',donor/file,OUT/(label+'.json'),target,f'{model:016X}',f'{keys["Texture"]:016X}',0,'animated-register',OUT/(label+'.skin.json'));fixed=OUT/(label+'.materials.'+ext);factory.run('WorkbenchRenderTool0350','materials',target,fixed,OUT/(label+'.json'));target.write_bytes(fixed.read_bytes());add(t,g,model,target)
  target=OUT/(label+'.ftpt');factory.run('WorkbenchPhysicsTool0350',mesh.N/'Dresser_2D1880D46FE4B5A5.ftpt',target,f'{keys["Footprint"]:016X}',-.01,-.01,.01,.01);add(0xd382bf57,0,keys['Footprint'],target)
  target=OUT/(label+'.rslt');factory.run('CommercialPhysicsTool','slots',mesh.N/'Dresser_8DA50A85609E4ACC.rslt',target,f'{keys["Slots"]:016X}',OUT/(label+'.slots.json'));add(0xd3044521,0,keys['Slots'],target)
  target=OUT/(label+'.vpxy');factory.run('CommercialPhysicsTool','proxy',mesh.N/'Dresser.vpxy',target,f'{model:016X}',f'{keys["Footprint"]:016X}',f'{keys["Slots"]:016X}',OUT/(label+'.modl'));add(0x736884f1,0x18000001,model,target)
  factory.run('CommercialCatalogTool',mesh.N/'Dresser.objd',mesh.N/'Dresser.objk',OUT/label,label,f'{keys["Name"]:016X}',f'{keys["Description"]:016X}',f'{keys["OBJK"]:016X}',0,f'{model:016X}',script,'floor','hidden')
  for t,ext in [(0x319e4f1d,'objd'),(0x2dc343f,'objk')]:add(t,0,keys[ext.upper()],OUT/(label+'.'+ext))
  solar,audit=factory.modern.shadows(label,model)
  for row in solar:add(row['type'],row['group'],row['instance'],OUT/row['file'])
  for row in own:row['sha256']=mesh.sha(OUT/row['file']);row['size']=(OUT/row['file']).stat().st_size
  objects.append(dict(label=label,stem=stem,script=script,keys=keys,resources=own,axis=list(COORDINATES),source_triangles=sum(len(g['faces'])for g in groups),atlas_dimensions=size,solar_schema=1,shadows=audit))
  dump(OUT/'manifest.json',dict(version='0.35.0',objects=objects,resources=resources,complete=False,native_game_tested=False));print(label,len(own),'resources',flush=True)
 aliases=[('OFB_'+obj['label'],obj['keys']['OBJD'])for obj in objects];p=OUT/'WorkbenchAccessories.ngmp';p.write_bytes(struct.pack('<II',1,len(aliases))+b''.join(struct.pack('<QQ',fnv(name),key)for name,key in aliases));resources.append(dict(type=0xf3a38370,group=0,instance=fnv('Elanvr.OFB0350.Accessories'),file=p.name,sha256=mesh.sha(p),size=p.stat().st_size));dump(OUT/'manifest.json',dict(version='0.35.0',objects=objects,resources=resources,complete=True,native_game_tested=False));print('Original accessories:',len(objects),len(resources),'resources')
if __name__=='__main__':main()
