"""Original OFB display geometry, skin, slot trays and native counter sections."""
import json,sys,struct,subprocess,io,hashlib
from pathlib import Path
import numpy as np
import build_commercial_objects as c
from animation_retarget import rotate,multiply,inverse,unit
from build_trade_objects import skeleton
from gmdc_tools import load_resource
from native_animation_slots import read_slots,matrix_quaternion
from s3py.animation.rig import Bone
from package_mod import fnv
from dbpf import read_index,read_resource
B=c.BASE;A=B/'research/shop_fixtures/assets';O=B/'local_ts3_shop_fixtures';N=c.N
ROWS=json.loads((A/'assets.json').read_text(encoding='utf8'));BY={r['name'].lower():A/r['file']for r in ROWS}
def original(n):return BY[n.lower()]
def world(n):
 s,_=skeleton(original(n+'_cres'));return s.world(s.bind())
def raw_groups(mesh,stem,bind,indices,pi):
 geo=load_resource(str(original(mesh)),0).nodes[0].geometry
 shapes=[p for n,p in BY.items()if n.startswith(stem.lower()+'_')and n.endswith('_shpe')]
 text=b''.join(p.read_bytes()for p in shapes);out=[];w=world(stem)
 for ix in geo.index_groups:
  if any(x in ix.name.lower()for x in ['shadow','null']):continue
  token=bytes([len(ix.name)])+ix.name.encode();at=text.find(token);mat=ix.name
  if stem.startswith('counterCommercialClub')and ix.name in ['counterfinish','countertop']:mat='counterclub_'+ix.name+('_mahog_clean'if ix.name=='counterfinish'else'_concrete_clean')
  if stem.startswith('counterCommercialLoft')and ix.name in ['counterfinish','countertop']:mat='countercommercialloft_'+ix.name+('_green'if ix.name=='counterfinish'else'_butcherblock')
  if at>=0:
   at+=len(token);mat=text[at+1:at+1+text[at]].decode('ascii').split('!')[-1]
  if mat.lower()+'_txmt'not in BY:
   candidates=[n[:-5]for n in BY if n.endswith('_txmt')and n.startswith(stem.lower()+'_')and ('_'+ix.name.lower()+'_'in n or n.endswith('_'+ix.name.lower()+'_txmt'))]
   if not candidates:raise ValueError((mesh,ix.name,mat))
   mat=sorted(candidates)[0]
  d=geo.data_groups[ix.data_group_index];used=sorted({i for f in ix.indices for i in f});remap={v:i for i,v in enumerate(used)};vs=[list(d.vertices[i])for i in used];ns=[list(d.normals[i])for i in used];joints=[];weights=[]
  if geo.inverse_transforms is None:
   p,q=w[bind];vs=[list(rotate(q,np.array(v))+p)for v in vs];ns=[list(rotate(q,np.array(v)))for v in ns]
  for i in used:
   if ix.bones:
    js=[j for j in (d.bones[i]if d.bones else[0])if j!=255];ws=list(d.weights[i])if d.weights else[1.]
    if len(ws)<len(js):ws.append(1-sum(ws))
    ws=ws[:len(js)];joints.append([pi[ix.bones[j]]for j in js]);weights.append([v/sum(ws)for v in ws])
   else:joints.append([pi[next(k for k,v in indices.items()if v==bind)]]);weights.append([1.])
  out.append(dict(name=ix.name,material=mat,properties=c.props(mat),vertices=vs,normals=ns,uv=[list(d.tex_coords[i])for i in used],faces=[[remap[i]for i in f]for f in ix.indices],joints=joints,weights=weights,source=str(original(mesh)),source_sha256=c.sha(original(mesh))))
 return out
def slots(stem,tray=None):
 w=world(stem);placements=[(p,q)for n,(p,q)in w.items()if n.startswith('slot_displayslot_')];result=[]
 if tray:
  t=world(tray)
  for p,q in placements:
   for n,(tp,tq)in t.items():
    if n.startswith('slot_display_'):result.append((n,rotate(q,tp)+p,unit(multiply(q,tq))))
 else:result=[(n,p,q)for n,(p,q)in w.items()if n.startswith('slot_display_')]
 if stem=='displayCaseCubeStackable':
  p,q=w['slot_cube_upper_0'];result.append(('slot_cube_upper_0',p,q))
 return result
def build(*args,**kwargs):
 with c.native_front_axes():return _build(*args,**kwargs)
def _build(label,stem,mesh,bind,script,title,price,tray=None,refrigerated=False,counter=False,hidden=False,positions=None):
 source,indices,pi,skin,_,nc,rig=c.clothing.make_rig(label,original(stem+'_cres'));gs=raw_groups(mesh,stem,bind,indices,pi)
 size=c.materials.atlas(gs,label);routes=[];metadata=[];anchor=next(b for b in rig.bones if b.name=='transformBone')
 if counter:
  path=B/'research/shop_fixtures/native/CounterSlots.rslt'
  if not path.exists():
   pack=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages/DeltaBuild0.package');entry=next(e for e in read_index(pack)if e[:3]==(0xd3044521,0,0x387570fd2b4bb834));path.write_bytes(read_resource(pack,entry))
  for row in read_slots(path.read_bytes()):
   if row['kind']not in ['container','route']:continue
   m=row['matrix'];routes.append(dict(slot_hash=row['name'],bone_hash=c.FNV32.hash('transformBone'),matrix=list(m.reshape(-1)),container=row['kind']=='container',flags=row['flags']))

 else:
  raw=positions if positions is not None else slots(stem,tray)
  for i,(name,p,q)in enumerate(raw):
   p=rotate(c.D,p);q=unit(multiply(multiply(c.D,q),inverse(c.D)));n='ContainmentSlot_'+str(i);row=c.route(n,'transformBone',p,q,True);row['flags']=0x40000000|0xC0000|(32 if name=='slot_cube_upper_0'else 8 if name.startswith('slot_display_s')else 24 if name.startswith('slot_display_m')else 56);routes.append(row);metadata.append(dict(name=n,source=name,position=list(p),size='stack'if name=='slot_cube_upper_0'else'small'if name.startswith('slot_display_s')else'medium'if name.startswith('slot_display_m')else'large'))
  w=source.world(source.bind());north=next(((p,q)for n,(p,q)in w.items()if n.startswith('route_fooddisplay')and n.endswith('_0_n')),None)
  if north:
   p,q=north;p=rotate(c.D,p);q=unit(multiply(multiply(c.D,q),inverse(c.D)));routes.append(c.route('RoutingSlot_0','transformBone',p,q))
  else:routes.append(c.route('RoutingSlot_0','transformBone',(0,0,-1.0)))
 stream=io.BytesIO();rig.write(stream);(O/(label+'.rig')).write_bytes(stream.getvalue())
 stemkey='Elanvr.OpenForBusiness.Commercial.'+label;keys={s:fnv(stemkey+'.'+s)for s in ['Model','Texture','Footprint','Slots','OBJD','OBJK','Name','Description']};model=keys['Model'];resources=[]
 def add(t,g,k,file):resources.append(dict(type=t,group=g,instance=k,file=file.name,sha256=c.sha(file)))
 for ext,data in [('json',gs),('skin.json',skin),('slots.json',routes)]: (O/(label+'.'+ext)).write_text(json.dumps(data),encoding='utf8')
 add(0x8eaf13de,0,model,O/(label+'.rig'));add(0xb2d882,0,keys['Texture'],O/(label+'.dds'))
 donor=B/'research/retail_0_6/native'
 for t,g,ext,file in [(0x1661233,0x18000001,'modl','01661233_18000001_0000000018D0EFEE.bin'),(0x1d10f34,0x18000000,'mlod','01D10F34_18000000_0000000018D0EFEE.bin')]:
  target=O/(label+'.'+ext);c.tool('CommercialMeshTool','convert',donor/file,O/(label+'.json'),target,f'{model:016X}',f"{keys['Texture']:016X}",0,'animated-front',O/(label+'.skin.json'));add(t,g,model,target)
 vs=np.array([rotate(c.D,np.array(v))for g in gs for v in g['vertices']]);lo=vs.min(axis=0);hi=vs.max(axis=0);bounds=[float(lo[0]),float(lo[2]),float(hi[0]),float(hi[2])]
 ftpt=O/(label+'.ftpt');c.tool('FixturePhysicsTool','footprint',N/'Dresser_2D1880D46FE4B5A5.ftpt',ftpt,f"{keys['Footprint']:016X}",','.join(str(v)for v in bounds),'solid','rectangle');add(0xd382bf57,0,keys['Footprint'],ftpt)
 rslt=O/(label+'.rslt');c.tool('FixturePhysicsTool','slots',N/'Dresser_8DA50A85609E4ACC.rslt',rslt,f"{keys['Slots']:016X}",O/(label+'.slots.json'));add(0xd3044521,0,keys['Slots'],rslt)
 proxy=O/(label+'.vpxy');c.tool('FixturePhysicsTool','proxy',N/'Dresser.vpxy',proxy,f'{model:016X}',f"{keys['Footprint']:016X}",f"{keys['Slots']:016X}",O/(label+'.modl'));add(0x736884f1,0x18000001,model,proxy)
 c.tool('FixtureCatalogTool',N/'Dresser.objd',N/'Dresser.objk',O/label,label,f"{keys['Name']:016X}",f"{keys['Description']:016X}",f"{keys['OBJK']:016X}",price,f'{model:016X}',script,'counter'if counter else'tray'if label=='Magisplay'else'display','hidden'if hidden else'catalog')
 for t,ext in [(0x319e4f1d,'objd'),(0x2dc343f,'objk')]:add(t,0,keys[ext.upper()],O/(label+'.'+ext))
 desc=('Mostrador original de Abren Negocios. Admite la caja registradora y forma esquinas con los mostradores de su familia.'if counter else'Expositor original de Abren Negocios. Coloca la mercancía en sus ranuras y ponla a la venta.')+(' Conserva el tiempo de frescura de los alimentos mientras permanezcan dentro.'if refrigerated else'')
 return dict(label=label,name='ElanvrOFB'+label,script=script,display=title,description=desc,price=price,keys=keys,resources=resources,slots=metadata,bounds=[list(lo),list(hi)],visible_in_catalog=not hidden,refrigerated=refrigerated,source_cres=str(original(stem+'_cres')),source_cres_sha256=c.sha(original(stem+'_cres')),mesh_sources=[dict(file=g['source'],sha256=g['source_sha256'])for g in gs],triangles=sum(len(g['faces'])for g in gs))
def main():
 O.mkdir(exist_ok=True);c.BY=BY;c.O=O;c.clothing.O=O;c.materials.O=O;c.materials.original=original;c.trade.original=original;c.materials.texture=lambda n:c.trade.texture(n)
 common=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom'];c.clothing.compile_tool('FixturePhysicsTool',common+['s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks']);c.clothing.compile_tool('FixtureCatalogTool',common+['s3pi.CatalogResource','s3pi.ObjKeyResource'])
 objects=[]
 def add(*a,**k):
  obj=build(*a,**k);objects.append(obj);print(obj['label'],obj['triangles'],len(obj['slots']),flush=True);return obj
 specs=[('JustShelves','displayShelfIntl','Estante Just Shelves',400,'displaySlotsShelvingFloor'),('JustShelvesInside','displayShelfIntlCorner','Just More Corner Shelves',200,'displaySlotsShelvingFloorInsideCorner'),('JustShelvesOutside','displayShelfIntlConvexCorner','Just Corner Shelves',200,'displaySlotsShelvingFloorOutsideCorner'),('Roedisplay','displayCaseShelvingFloorEuro','Roedisplay de Grant Industries',500,'displaySlotsShelvingFloor'),('RoedisplayInside','displayCaseShelvingFloorInsideCornerEuro','Roedisplay · esquina cóncava',250,'displaySlotsShelvingFloorInsideCorner'),('RoedisplayOutside','displayCaseShelvingFloorOutsideCornerEuro','Roedisplay · esquina convexa',250,'displaySlotsShelvingFloorOutsideCorner'),('DecraChill','displayCaseRefrigerator','Decra-Chill de Refrigifreeze',800,'displaySlotsRefrigerator'),('SquatPedestal','displayPedestalIntl','Pedestal Squat',220,'displaySlotsPedestal'),('QuickDisplay','displayPedestalShortEuro','Quick Display de Sims Club',200,'displaySlotsPedestal'),('StockStackCube','displayCaseCubeStackable','Cubo Stock-n-Stack',150,'displaySlotsCubeStackable'),('Magisplay','displayCaseCounterCommercial','Bandeja Magisplay',50,None)]
 for label,stem,title,price,tray in specs:add(label,stem,stem+'_root_rot_gmdc','root_rot','RefrigeratedDisplay'if label=='DecraChill'else'ShopDisplay',title,price,tray=tray,refrigerated=label=='DecraChill')
 for label,stem,title,price in [('GazeEase','foodDisplayProduceEmpty','GazeEase Stow ’N’ Show',500),('VeggiStuf','foodDisplayProduceCenterEmpty','VeggiStuf',500),('FoodShrine','foodDisplayFreezerCaseEmpty','Food Shrine · congelador comercial',1500),('FoodTemple','foodDisplayFreezerCaseAlternateEmpty','Food Temple · congelador comercial',1500),('PoleAir','foodDisplayFreezerBinEmpty','Pole-Air · congelador comercial',1000)]:
  w=world(stem);bind=next(iter(w));freeze='Freezer'in stem;pos=[]
  # Original empty grocery cases have no merchandise slots. Use their actual interior bounds.
  geo=load_resource(str(original(stem+'_tslocator_gmdc')),0).nodes[0].geometry
  def hits(x,y):
   values=[]
   for ix in geo.index_groups:
    if 'shadow'in ix.name.lower()or'glass'in ix.name.lower():continue
    d=geo.data_groups[ix.data_group_index]
    for face in ix.indices:
     v=np.array([d.vertices[i]for i in face]);matrix=np.vstack([v[:,:2].T,np.ones(3)])
     if abs(np.linalg.det(matrix))<1e-8:continue
     bary=np.linalg.solve(matrix,[x,y,1])
     if min(bary)>=-1e-6:values.append(float(bary@v[:,2]))
   return sorted(set(round(v,5)for v in values))
  samples=[(x,.2)for x in [-.22,.22]]if 'Case'in stem else[(x,y)for x in ([-.1,.5,1.1]if 'Bin'in stem else[-.25,0,.25])for y in [-.22,.1]]
  for x,y in samples:
   levels=hits(x,y)
   if 'Case'in stem:levels=[v for v in levels if .45<v<2.3]
   else:levels=[max(v for v in levels if v<(.7 if 'Bin'in stem else 2))]
   for z in levels:pos.append(('slot_display_s'+str(len(pos)),np.array([x,y,z+.005]),np.array([0,0,0,1.])))
  add(label,stem,stem+'_tslocator_gmdc',bind,'RefrigeratedDisplay'if freeze else'ShopDisplay',title,price,refrigerated=freeze,positions=pos)
 for family,stem,title,price in [('ClubCounter','counterCommercialClub','Old Boys Club · mostrador comercial',710),('LoftCounter','counterCommercialLoft','CounterRevolution · mostrador comercial',750)]:
  group=[]
  for suffix in ['', 'Top','Corner']:
   s=stem+('Corner'if suffix=='Corner'else'');group.append(add(family+suffix,s,s+('_root_rot_gmdc'if suffix=='Corner'else'_tslocator_gmdc'),'root_rot'if suffix=='Corner'else'root_trans','ClubShopCounter'if family=='ClubCounter'else'LoftShopCounter',title+(' · esquina'if suffix=='Corner'else''),price,counter=True,hidden=bool(suffix)))
  raw=(B/'research/shop_fixtures/native/NativeCounter.modlr').read_bytes();copy=bytearray(raw)
  for old,obj in zip([0x5f3,0x1128,0x112f],group):
   oldkey=struct.pack('<IIQ',0x319e4f1d,0,old);assert raw.count(oldkey)==1;at=raw.index(oldkey);copy[at:at+16]=struct.pack('<IIQ',0x319e4f1d,0,obj['keys']['OBJD'])
  p=O/(family+'.modlr');p.write_bytes(copy);group[0]['resources'].append(dict(type=0xcf9a4ace,group=0,instance=fnv('Elanvr.OpenForBusiness.Fixtures.'+family+'.MODLR'),file=p.name,sha256=c.sha(p)))
 resources=[r for o in objects for r in o['resources']];p=O/'ShopFixtures.ngmp';p.write_bytes(struct.pack('<II',1,len(objects))+b''.join(struct.pack('<QQ',fnv(o['name']),o['keys']['OBJD'])for o in objects));resources.append(dict(type=0xf3a38370,group=0,instance=fnv('Elanvr.OpenForBusiness.Fixtures.Products'),file=p.name,sha256=c.sha(p)))
 strings={key:text for o in objects for key,text in [('Elanvr.OpenForBusiness.Commercial.'+o['label']+'.Name',o['display']),('Elanvr.OpenForBusiness.Commercial.'+o['label']+'.Description',o['description'])]}
 (O/'manifest.json').write_text(json.dumps(dict(objects=objects,resources=resources,strings=strings,in_game_tested=False),indent=2,ensure_ascii=False),encoding='utf8')
 subprocess.run([sys.executable,str(B/'tools/compress_fixture_dds.py')],check=True)
if __name__=='__main__':main()
