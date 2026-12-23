"""Original TS2 massage table and lemonade stand as private TS3 objects (0.37.0).

Reuses the proven 0.35.0 workbench pipeline (rig, GMDC geometry, atlas,
ClothingMeshTool MODL/MLOD, footprint, RSLT, VPXY, OBJD/OBJK, recolors and
shadows); only the object specification and slot aliases differ.  Reads the
TS2 scenegraph extracted by research_massage_lemonade_assets_0370.py.

Routing slots follow the TS2 frames used by the original animations:
  LemonadeStand  RoutingSlot_0 route_crate_std_0_e (operator, getIN frame)
                 RoutingSlot_1 route_stand_std_0_n (customer, buy/smash/clean)
                 RoutingSlot_2 route_crate_std_0_w
                 ContainmentSlot_0..7 slot_cup_1..8, ContainmentSlot_8 seat
  MassageTable   RoutingSlot_0 route_tablemassage_0_n (massagee, getOn frame)
                 RoutingSlot_1 route_tablemassage_1_n (masseuse)
                 RoutingSlot_2/3 the south twins, ContainmentSlot_0 the bed
"""
from pathlib import Path
import sys,json,io
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
import build_workbench_objects_0350 as wb
from animation_retarget import COORDINATES,rotate,multiply,inverse,unit
from s3py.animation.rig import SkeletonRig,Bone
from s3py.helpers import FNV32
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/massage_lemonade_0_37_0');OUT=O/'assets';A=O/'research/assets'
SPECS=[
 # label, stem, TS2 group, catalog, centre (TS2), footprint (TS3 x0,z0,x1,z1), routes, containers
 ('LemonadeStand','lemonadeStand','7F9C13A1',True,(0.,.5,0.),(-.49,-.99,.49,.99),['route_crate_std_0_e','route_stand_std_0_n','route_crate_std_0_w'],['slot_cup_%d'%i for i in range(1,9)]+['slot_crate_std_0']),
 ('LemonadeStandCrashed','lemonadeStandCrashed','7F9C13A1',False,(0.,.5,0.),(-.49,-.99,.49,.99),['route_crate_std_0_e','route_stand_std_0_n','route_crate_std_0_w'],['slot_crate_std_0']),
 ('LemonadeCup','glasswarePlasticCupLemonade','7F3BAFBA',False,(0.,0.,0.),(-.1,-.1,.1,.1),[],[]),
 # effectHolder (7F05CDE9) has no geometry: it only anchors TS2 dust effects
 # (EP3_lemonadeDust*), which have no TS3 equivalent; not ported as an object.
 ('MassageTable','tableMassage','7F21F23E',True,(1.,0.,0.),(-1.49,-.49,1.49,.49),['route_tablemassage_0_n','route_tablemassage_1_n','route_tablemassage_0_s','route_tablemassage_1_s'],['slot_tablemassage_0']),
 ('MassageOilBottle','accessoryTableMassageBottle','7F6800F3',False,(0.,0.,0.),(-.1,-.1,.1,.1),[],[]),
 ('MassageStone','accessoryTableMassageStone','7F949598',False,(0.,0.,0.),(-.1,-.1,.1,.1),[],[]),
 # Base wooden spoon (OBJD 7FEC7510), right-hand prop snapped by makeLemonade.
 ('LemonadeSpoon','utensilWoodenSpoon','7FEC7510',False,(0.,0.,0.),(-.1,-.1,.1,.1),[],[]),
]
def aliases(label,source,center,routes_,containers):
 p=OUT/(label+'.rig');rig=SkeletonRig();rig.read(io.BytesIO(p.read_bytes()));anchor=next(b for b in rig.bones if b.name=='transformBone');world=source.world(source.bind());rows=[]
 selected=[('RoutingSlot_'+str(i),n,False)for i,n in enumerate(routes_)]+[('ContainmentSlot_'+str(i),n,True)for i,n in enumerate(containers)]
 for name,old,container in selected:
  pos,q=world[old];pos=rotate(COORDINATES,pos-center);q=unit(multiply(multiply(COORDINATES,q),inverse(COORDINATES)));b=Bone(rig);b.name=name
  b.parent=next(x for x in rig.bones if x.name==old)if container else anchor;b.position=[0.,0.,0.]if container else list(pos);b.orientation=[0.,0.,0.,1.]if container else list(q);b.flags=anchor.flags;rig.bones.append(b);b.opposite=b
  cols=np.column_stack([rotate(q,np.eye(3)[j])for j in range(3)]);rows.append(dict(slot_hash=FNV32.hash(name),bone_hash=FNV32.hash(name),matrix=list(np.column_stack([cols,pos]).reshape(-1)),position=list(pos),orientation=list(q),source=old,container=container))
 s=io.BytesIO();rig.write(s);p.write_bytes(s.getvalue());return rows
# The table's stones and bottle (parts stone1..4/bottle) use tablemassage_stone
# and tablemassage_bottle; their family prefix 'tablemassage_' would otherwise
# offer the table's four TS2 recolors as stone/bottle colors. Only the table
# part (generic/fareast/mountain/tropical) is recolorable in TS2.
SINGLE=['tablemassage_stone','tablemassage_bottle']
def patch_presets():
 import inspect
 code=inspect.getsource(wb.presets);old="if g['material']in['toybench_material',";assert old in code
 # Redefined inside the workbench module itself so it keeps reading its live globals.
 wb.SINGLE=SINGLE;exec(code.replace(old,"if g['material']in SINGLE+['toybench_material',"),wb.__dict__)
def main():
 patch_presets()
 OUT.mkdir(parents=True,exist_ok=True);rows=json.loads((A/'assets.json').read_text(encoding='utf8'))
 wb.OUT=OUT;wb.A=A;wb.ROWS=rows;wb.BY={r['name'].lower():Path(r['file'])for r in rows}
 mesh=wb.mesh;modern=wb.modern;mesh.OUT=OUT;mesh.original=wb.original;mesh.atlas.O=OUT;mesh.atlas.original=wb.original;mesh.trade.original=wb.original;mesh.atlas.texture=mesh.trade.texture;mesh.make_atlas=wb.atlas;modern.OUT=OUT
 logic=json.loads((O/'research/original/EP9_logic.json').read_text(encoding='utf8'));objects=[];resources=[];run=wb.run
 only=set(a for a in sys.argv[1:]if not a.startswith('-'))
 previous={r['label']:r for r in json.loads((OUT/'progress.json').read_text(encoding='utf8'))}if(OUT/'progress.json').exists()else{}
 for label,stem,group,catalog,center,bounds,routes_,containers in SPECS:
  if only and label not in only and label in previous:objects.append(previous[label]);resources.extend(previous[label]['resources']);continue
  center=np.array(center);keys={k:fnv('Elanvr.OpenForBusiness.Workbenches.'+label+'.'+k)for k in['Model','Texture','Footprint','Slots','OBJD','OBJK','Name','Description']};model=keys['Model']
  source,indices,pi,skin,_=mesh.add_rig(label,stem+'_cres',COORDINATES,center);routes=aliases(label,source,center,routes_,containers);gs=wb.geometry(stem,source,indices,pi,center);assert gs,label
  size=wb.atlas(gs,label);(OUT/(label+'.json')).write_text(json.dumps(gs,separators=(',',':')),encoding='utf8');wb.dump(OUT/(label+'.skin.json'),skin);wb.dump(OUT/(label+'.slots.json'),routes);own=[]
  def add(t,g,k,p):
   r=dict(type=t,group=g,instance=k,file=p.name,sha256=mesh.sha(p),size=p.stat().st_size);own.append(r);resources.append(r)
  add(0x8eaf13de,0,model,OUT/(label+'.rig'));add(0xb2d882,0,keys['Texture'],OUT/(label+'.dds'));donor=B/'research/retail_0_6/native'
  for t,g,ext,file in[(0x1661233,0x18000001,'modl','01661233_18000001_0000000018D0EFEE.bin'),(0x1d10f34,0x18000000,'mlod','01D10F34_18000000_0000000018D0EFEE.bin')]:
   target=OUT/(label+'.'+ext);run('ClothingMeshTool','convert',donor/file,OUT/(label+'.json'),target,f'{model:016X}',f'{keys["Texture"]:016X}',0,'animated-register',OUT/(label+'.skin.json'));fixed=OUT/(label+'.materials.'+ext);run('WorkbenchRenderTool0350','materials',target,fixed,OUT/(label+'.json'));target.write_bytes(fixed.read_bytes());add(t,g,model,target)
  target=OUT/(label+'.ftpt');run('WorkbenchPhysicsTool0350',mesh.N/'Dresser_2D1880D46FE4B5A5.ftpt',target,f'{keys["Footprint"]:016X}',*bounds);add(0xd382bf57,0,keys['Footprint'],target)
  target=OUT/(label+'.rslt');run('CommercialPhysicsTool','slots',mesh.N/'Dresser_8DA50A85609E4ACC.rslt',target,f'{keys["Slots"]:016X}',OUT/(label+'.slots.json'));add(0xd3044521,0,keys['Slots'],target)
  target=OUT/(label+'.vpxy');run('CommercialPhysicsTool','proxy',mesh.N/'Dresser.vpxy',target,f'{model:016X}',f'{keys["Footprint"]:016X}',f'{keys["Slots"]:016X}',OUT/(label+'.modl'));add(0x736884f1,0x18000001,model,target)
  price=next(o for o in logic['objects']if o['group']==group and o['instance']=='41A7')['price']if catalog else 0
  run('CommercialCatalogTool',mesh.N/'Dresser.objd',mesh.N/'Dresser.objk',OUT/label,label,f'{keys["Name"]:016X}',f'{keys["Description"]:016X}',f'{keys["OBJK"]:016X}',price,f'{model:016X}',label,'floor','catalog'if catalog else'hidden')
  for t,ext in[(0x319e4f1d,'objd'),(0x2dc343f,'objk')]:add(t,0,keys[ext.upper()],OUT/(label+'.'+ext))
  colors=wb.presets(label,gs,keys,size)
  for v in colors['variants'][1:]:add(0xb2d882,0,int(v['texture'],16),OUT/v['file'])
  for e in[colors['xml']]+colors['exports']:add(e['type'],e['group'],e['instance'],OUT/e['file'])
  sun,audit=modern.shadows(label,model)
  for r in sun:add(r['type'],r['group'],r['instance'],OUT/r['file'])
  for r in own:r['sha256']=mesh.sha(OUT/r['file']);r['size']=(OUT/r['file']).stat().st_size
  objects.append(dict(label=label,stem=stem,group=group,keys=keys,price=price,visible_in_catalog=catalog,resources=own,routes=routes,source_center=list(center),axis=list(COORDINATES),source_cres=stem+'_cres',swatches=colors,shadows=audit,source_triangles=sum(len(g['faces'])for g in gs),source_parts=sorted({g['source_part']for g in gs})))
  wb.dump(OUT/'progress.json',objects);print(label,len(own),'resources',len(colors['variants']),'presets',sorted({g['source_part']for g in gs}),flush=True)
 names=[(n,o['keys']['OBJD'])for o in objects for n in['OFB_'+o['label'],'ElanvrOFB'+o['label']]];p=OUT/'MassageLemonadeObjects.ngmp'
 import struct;p.write_bytes(struct.pack('<II',1,len(names))+b''.join(struct.pack('<QQ',fnv(n),k)for n,k in names))
 resources.append(dict(type=0xf3a38370,group=0,instance=fnv('Elanvr.OpenForBusiness.MassageLemonade.Objects'),file=p.name,sha256=mesh.sha(p),size=p.stat().st_size))
 wb.dump(OUT/'manifest.json',dict(version='0.37.0',objects=objects,resources=resources,native_game_tested=False));print('Complete',len(resources))
if __name__=='__main__':main()
