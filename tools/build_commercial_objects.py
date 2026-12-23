"""Original local TS2 commercial objects; independent private TS3 resources."""
import json,sys,io,struct,hashlib,subprocess,re,math
from contextlib import contextmanager
from pathlib import Path
import numpy as np
from animation_retarget import BASE,rotate,multiply,inverse,unit,euler,COORDINATES
import build_clothing_objects as clothing
import build_restaurant_models as materials
import build_trade_objects as trade
from gmdc_tools import load_resource
from s3py.helpers import FNV32
from s3py.animation.rig import SkeletonRig,Bone
from package_mod import fnv
A=BASE/'research/commercial_objects/assets';O=BASE/'local_ts3_commercial_objects';T=BASE/'build/object_tools';N=BASE/'research/clothing/native';D=COORDINATES
ROWS=json.loads((A/'assets.json').read_text(encoding='utf8'));BY={r['name'].lower():A/r['file']for r in ROWS}
def original(name):return BY[name.lower()]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def tool(name,*args):return subprocess.check_output([str(T/(name+'.exe'))]+[str(v)for v in args],text=True)
def props(name):
 p=dict(load_resource(str(original(name+'_txmt')),0).nodes[0].Mat_properties)
 for k,v in [('stdMatSpecPower','20'),('stdMatSpecCoef','0,0,0'),('stdMatAlphaBlendMode','none')]:p.setdefault(k,v)
 return p
def subsets(mesh,bind,overrides=None,only=None):
 g=load_resource(str(original(mesh)),0).nodes[0].geometry
 stem=mesh.removesuffix('_gmdc').removesuffix('_tslocator');shape_name=stem+'_'+stem.lower()+'_shpe';shape=BY.get(mesh.replace('_gmdc','_shpe').lower(),BY.get(shape_name.lower()))
 text=shape.read_bytes()if shape else b'';result=[]
 for ix in g.index_groups:
  if 'shadow'in ix.name.lower()or'null'in ix.name.lower()or only is not None and ix.name not in only:continue
  mat=(overrides or {}).get(ix.name,ix.name)
  if mat.lower()+'_txmt'not in BY:
   token=bytes([len(ix.name)])+ix.name.encode();at=text.find(token)
   if at>=0:
    at+=len(token);n=text[at];mat=text[at+1:at+1+n].decode('ascii')
  if mat.lower()+'_txmt'not in BY:
   if ix.name=='unknown':continue
   raise ValueError('Unresolved material '+mesh+':'+ix.name+':'+mat)
  data=g.data_groups[ix.data_group_index];used=sorted({v for f in ix.indices for v in f});remap={v:i for i,v in enumerate(used)}
  result.append(dict(name=ix.name,material=mat,properties=props(mat),vertices=[list(data.vertices[i])for i in used],normals=[list(data.normals[i])for i in used],uv=[list(data.tex_coords[i])for i in used],faces=[[remap[v]for v in f]for f in ix.indices],bind=bind,source=str(original(mesh)),source_sha256=sha(original(mesh))))
 return result
def route(name,bone,p=(0,0,0),q=(0,0,0,1),container=False):
 cols=np.column_stack([rotate(q,np.eye(3)[j])for j in range(3)]);return dict(slot_hash=FNV32.hash(name),bone_hash=FNV32.hash(bone),matrix=list(np.column_stack([cols,np.array(p)]).reshape(-1)),container=container)
@contextmanager
def native_front_axes():
 previous=clothing.AXIS
 try:
  clothing.AXIS=D;yield
 finally:clothing.AXIS=previous
def build(*args,**kwargs):
 with native_front_axes():return _build(*args,**kwargs)
def _build(label,cres,meshes,script,display,description,price,wall=False,radius=.5,routes=None,catalog=True,unskinned=False):
 source,indices,pi,skin,_,native_count,rig=clothing.make_rig(label,original(cres));world=source.world(source.bind());gs=[]
 for mesh,bind,overrides,only in meshes:gs+=subsets(mesh,bind,overrides,only)
 for g in gs:
  g['bind']=g['bind']if g['bind']in world else source.names[0];p,q=world[g['bind']];g['vertices']=[list(rotate(q,np.array(v))+p)for v in g['vertices']];g['normals']=[list(rotate(q,np.array(v)))for v in g['normals']]
 if wall:
  # Original back edge registered to the base-game painting wall plane.
  from wall_profile import profile
  wall_plane=profile()['wall_plane_z'];back=max(v[1]for g in gs for v in g['vertices']);shift=wall_plane+back
  for g in gs:g['vertices']=[[-v[0],-v[1]+shift,v[2]]for v in g['vertices']];g['normals']=[[-v[0],-v[1],v[2]]for v in g['normals']]
 if wall or unskinned:
  # Decorations have no motion; keep original CRES placement baked exactly.
  skin=[dict(name='transformBone',hash=FNV32.hash('transformBone'),inverse=[1,0,0,0,1,0,0,0,1,0,0,0])]
  for g in gs:g['joints']=[[0]for v in g['vertices']];g['weights']=[[1]for v in g['vertices']]
 else:
  palette={entry['name']:i for i,entry in enumerate(skin)}
  for g in gs:
   index=palette[g['bind']];g['joints']=[[index]for v in g['vertices']];g['weights']=[[1]for v in g['vertices']]
 size=materials.atlas(gs,label);stem='Elanvr.OpenForBusiness.Commercial.'+label;keys={s:fnv(stem+'.'+s)for s in ['Model','Texture','Footprint','Slots','OBJD','OBJK','Name','Description']};model=keys['Model']
 (O/(label+'.json')).write_text(json.dumps(gs),encoding='utf8');(O/(label+'.skin.json')).write_text(json.dumps(skin),encoding='utf8');(O/(label+'.slots.json')).write_text(json.dumps(routes or []),encoding='utf8')
 resources=[]
 def add(t,g,k,file):resources.append(dict(type=t,group=g,instance=k,file=file.name,sha256=sha(file)))
 add(0x8eaf13de,0,model,O/(label+'.rig'));add(0xb2d882,0,keys['Texture'],O/(label+'.dds'))
 donor=BASE/'research/retail_0_6/native'
 for t,g,ext,file in [(0x1661233,0x18000001,'modl','01661233_18000001_0000000018D0EFEE.bin'),(0x1d10f34,0x18000000,'mlod','01D10F34_18000000_0000000018D0EFEE.bin')]:
  target=O/(label+'.'+ext);tool('CommercialMeshTool','convert',donor/file,O/(label+'.json'),target,f'{model:016X}',f"{keys['Texture']:016X}",0,'animated-front',O/(label+'.skin.json'));add(t,g,model,target)
 for mode,sourcefile,ext,k in [('footprint','Dresser_2D1880D46FE4B5A5.ftpt','ftpt',keys['Footprint']),('slots','Dresser_8DA50A85609E4ACC.rslt','rslt',keys['Slots'])]:
  target=O/(label+'.'+ext);extra=[radius,'walkable'if wall or script=='CommercialAwning'else'solid','circle'if label=='CarDisplay'else'rectangle']if mode=='footprint'else[O/(label+'.slots.json')];tool('CommercialPhysicsTool',mode,N/sourcefile,target,f'{k:016X}',*extra);add(0xd382bf57 if mode=='footprint'else 0xd3044521,0,k,target)
 target=O/(label+'.vpxy');tool('CommercialPhysicsTool','proxy',N/'Dresser.vpxy',target,f'{model:016X}',f"{keys['Footprint']:016X}",f"{keys['Slots']:016X}",O/(label+'.modl'));add(0x736884f1,0x18000001,model,target)
 tool('CommercialCatalogTool',N/'Dresser.objd',N/'Dresser.objk',O/label,label,f"{keys['Name']:016X}",f"{keys['Description']:016X}",f"{keys['OBJK']:016X}",price,f'{model:016X}',script,'wall'if wall else'floor','catalog'if catalog else'hidden')
 for t,ext in [(0x319e4f1d,'objd'),(0x2dc343f,'objk')]:add(t,0,keys[ext.upper()],O/(label+'.'+ext))
 return dict(label=label,name='ElanvrOFB'+label,script=script,keys=keys,resources=resources,display=display,description=description,price=price,wall=wall,atlas_size=size,source_cres_sha256=sha(original(cres)),mesh_sources=[dict(file=g['source'],sha256=g['source_sha256'])for g in gs],triangles=sum(len(g['faces'])for g in gs),vertices=sum(len(g['vertices'])for g in gs))
def main():
 O.mkdir(exist_ok=True);clothing.O=O;materials.O=O;materials.original=original;trade.original=original;materials.texture=lambda n:trade.texture(n)
 common=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom']
 for name,deps in [('CommercialMeshTool',common+['s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks']),('CommercialPhysicsTool',common+['s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks']),('CommercialCatalogTool',common+['s3pi.CatalogResource','s3pi.ObjKeyResource'])]:clothing.compile_tool(name,deps)
 objects=[]
 def add(*args,**kw):r=build(*args,**kw);objects.append(r);print(r['label'],r['triangles'],flush=True);return r
 routes=[route('RoutingSlot_0','transformBone',(0,0,-.35)),route('ContainmentSlot_0','ticket_trans',container=True),route('ContainmentSlot_1','root_rot',container=True)]
 add('TicketMachine','bandatron_cres',[('bandatron_root_rot_gmdc','root_rot',{'glass':'bandatron_glass_lit'},['glass','surfacemetal','surface'])],'TicketMachine','Electrón-Ticket','Máquina original de Abren Negocios. Cobra una tarifa por hora a los visitantes que acepten la entrada. Permite activar y desactivar el cobro, ajustar precios y autorizar acceso gratuito.',499,radius=.1,routes=routes)
 for state in ['off','state1','state2','state3']:
  add('TicketScreen'+state,'bandatron_cres',[('bandatron_root_rot_gmdc','root_rot',{'screen':'bandatron_screen_'+state},['screen'])],'CommercialProp','Pantalla Electrón-Ticket','Pantalla original de la máquina.',0,radius=0,catalog=False)
 add('Ticket','accessoryBandatronTicket_cres',[('accessoryBandatronTicket_root_rot_gmdc','root_rot',{'surface':'accessorybandatronticket_surface'},None)],'AdmissionTicketProp','Boleto Electrón-Ticket','Boleto original entregado por la máquina.',0,radius=0,catalog=False)
 add('CarDisplay','displayCarRotating_cres',[('displayCarRotating_root_rot_gmdc','root_rot',{},None),('displayCarRotating_turntable_rot_gmdc','turntable_rot',{},None)],'CarDisplay','Podio giratorio de concesionario','Plataforma original de Abren Negocios. Coloca un automóvil en su ranura, ponlo a la venta y fija su precio. El coche gira junto a la plataforma; la venta y reposición usan el sistema comercial del solar.',500,radius=4.5,routes=[route('ContainmentSlot_0','turntable_rot',(0,.711,0),container=True)])
 for label,stem,display in [('ProduceMarketSign','signGrocery','Produce Market Shingle'),('SynapseSign','signVideoGame','SimCity SynapseSnapper'),('ClothingSaleSign','signClothing',"Wear’s the Sale?")]:
  add(label,stem+'_cres',[(stem+'_tslocator_gmdc','root_rot',{},None)],label,display,'Rótulo comercial original de Los Sims 2. Se coloca en una pared exterior o interior y permite encender o apagar su iluminación.',99,wall=True,radius=0)
  overrides={'signilluminated':'signgrocery_null'}if stem=='signGrocery'else{'controller':'signvideogame_controller_unlit','controllerlight':'signvideogame_controller_pulsinglightoff'}if stem=='signVideoGame'else{'shirt':'signclothing_shirt_unlit'}
  add(label+'Off',stem+'_cres',[(stem+'_tslocator_gmdc','root_rot',overrides,None)],'CommercialProp',display,'Estado apagado del letrero.',0,wall=True,radius=0,catalog=False)
 styles=sorted({r['name'].split('Tile_')[0]for r in ROWS if r['name'].endswith('Tile_tslocator_gmdc')and not r['name'].startswith(('template','awningPrototype'))})
 pieces=['HExt','HCap','HCorner','QExt','QCap','Tile','Pole'];awning=[]
 for style in styles:
  for piece in pieces:
   mesh=style+piece+'_tslocator_gmdc';cres=style+piece+'_cres'
   if mesh.lower()not in BY or cres.lower()not in BY:continue
   label='Awning'+str(len(awning)).zfill(3)
   r=add(label,cres,[(mesh,'root_rot',{},None)],'CommercialAwning','Toldo comercial · '+style.removeprefix('awning')+' · '+piece,'Módulo original de Abren Negocios. Combina tramos, remates, esquinas, paneles y postes en Comprar/Construir; gira las piezas para adaptar el toldo a la fachada.',50,radius=.06 if piece=='Pole'else .5,unskinned=True)
   r.update(style=style,piece=piece);awning.append(r)
 resources=[r for obj in objects for r in obj['resources']];product=struct.pack('<II',1,len(objects))+b''.join(struct.pack('<QQ',fnv(obj['name']),obj['keys']['OBJD'])for obj in objects);file=O/'CommercialObjects.ngmp';file.write_bytes(product);resources.append(dict(type=0xf3a38370,group=0,instance=fnv('Elanvr.OpenForBusiness.Commercial.Products'),file=file.name,sha256=sha(file)))
 strings={key:text for o in objects for key,text in [('Elanvr.OpenForBusiness.Commercial.'+o['label']+'.Name',o['display']),('Elanvr.OpenForBusiness.Commercial.'+o['label']+'.Description',o['description'])]}
 result=dict(objects=objects,resources=resources,strings=strings,awning_styles=styles,awning_modules=len(awning),in_game_tested=False,limitations=['Awnings use original modular pieces placed with native TS3 Buy/Build, not the TS2 drag-to-draw build tool','Native TS3 rendering, lighting and placement require in-game validation'])
 (O/'manifest.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8')
 subprocess.run([sys.executable,str(BASE/'tools/compress_commercial_dds.py')],check=True);print('COMMERCIAL',len(objects),len(resources))
if __name__=='__main__':main()
