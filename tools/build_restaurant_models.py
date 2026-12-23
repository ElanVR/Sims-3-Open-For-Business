"""Original local TS2 restaurant meshes/materials on private native TS3 physics.
Does not regenerate retail assets. Preserve original skin palettes and native
cooking slots; extend the stove body footprint to its original two-tile width.
"""
import hashlib,io,json,math,struct,subprocess,sys
from pathlib import Path
import numpy as np
from PIL import Image
from animation_retarget import BASE,rotate,multiply,inverse,unit,COORDINATES,euler
from build_trade_objects import skeleton,texture
import build_trade_objects as trade
from s3py.animation.rig import SkeletonRig,Bone
from s3py.helpers import FNV32
from gmdc_tools import load_resource
sys.path.insert(0,str(BASE))
from dbpf import read_index,read_resource
from package_mod import fnv
A=BASE/'research/restaurant_models/assets';N=BASE/'research/restaurant_models/native';O=BASE/'local_ts3_restaurant_models';C=BASE/'local_ts3_restaurant';T=BASE/'build/object_tools'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def original(name):
 m=json.loads((A/'assets.json').read_text());r=next(r for r in m if r.get('name','').lower()==name.lower());return A/r['file']
def compile_tool(name,deps):
 subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/reference:System.Web.Extensions.dll','/reference:System.Core.dll','/out:'+str(T/(name+'.exe'))]+['/reference:'+str(T/(x+'.dll'))for x in deps]+[str(BASE/'tools'/(name+'.cs'))],check=True)
def native_parts(obj):
 # The earlier extraction contains the native VPXY/RIG/RSLT; get each distinct
 # footprint rather than accidentally replacing the body with the slot polygon.
 source=Path(obj['sources'][str(0x319e4f1d)]['package']).parent
 packages=sorted(source.glob('*Build*.package'),key=lambda p:(not p.name.startswith('Delta'),p.name))
 info=json.loads(subprocess.check_output([str(T/'RestockMeshTool.exe'),'inspect',str(N/(obj['label']+'.vpxy'))],text=True));parts=[]
 for ch in info['chunks']:
  for ref in ch['refs']:
   if ref['type']!=0xd382bf57:continue
   for pkg in packages:
    e=next((e for e in read_index(pkg)if e[:3]==(ref['type'],ref['group'],ref['instance'])),None)
    if e:
     raw=read_resource(pkg,e);file=N/(obj['label']+'.footprint'+str(len(parts))+'.ftpt');file.write_bytes(raw);parts.append(file);break
   else:raise ValueError('Missing native footprint')
 return parts
def groups(label):
 file=original('podiumIntl_root_rot_gmdc'if label=='HostStand'else'stoveRestaurant_tslocator_gmdc');geo=load_resource(str(file),0).nodes[0].geometry
 maps={'podium':'podiumintl_podium_brasseriedkwood','handset':'podiumintl_handset_on','podiumintl_glass':'podiumintl_glass'}
 result=[]
 for ix in geo.index_groups:
  if 'shadow'in ix.name.lower()or'null'in ix.name.lower():continue
  mat=maps.get(ix.name,ix.name);props=dict(load_resource(str(original(mat+'_txmt')),0).nodes[0].Mat_properties)
  d=geo.data_groups[ix.data_group_index];used=sorted({i for face in ix.indices for i in face});remap={x:i for i,x in enumerate(used)}
  result.append(dict(name=ix.name,material=mat,properties=props,vertices=[list(d.vertices[i])for i in used],normals=[list(d.normals[i])for i in used],uv=[list(d.tex_coords[i])for i in used],faces=[[remap[i]for i in face]for face in ix.indices],source_indices=used,data=d,ix=ix))
 return result,file
def apply_material_alpha(image,props):
 # The TXMT multiplier applies once to source alpha. Keep
 # straight RGB unchanged: neither the source texture nor the atlas is premultiplied.
 # Call only on freshly loaded TXTR/untextured color, never on an existing atlas.
 multiplier=float(props.get('stdMatAlphaMultiplier','1'))
 if not math.isfinite(multiplier)or multiplier<0:raise ValueError('Invalid original material alpha multiplier')
 if multiplier==1:return image
 pixels=np.array(image.convert('RGBA'));pixels[:,:,3]=np.clip(np.rint(pixels[:,:,3].astype(float)*multiplier),0,255).astype('uint8')
 return Image.fromarray(pixels)

def atlas(groups,label):
 tiles=[];pad=4
 for g in groups:
  props=g['properties'];tex=props.get('stdMatBaseTextureName');diff=[float(x)for x in props.get('stdMatDiffCoef','1,1,1').split(',')[:3]]
  if tex:
   image=Image.open(io.BytesIO(texture(tex+'_txtr'))).convert('RGBA')
   pixels=np.array(image);pixels[:,:,:3]=np.clip(pixels[:,:,:3].astype(float)*np.array(diff)/.8,0,255).astype('uint8');image=Image.fromarray(pixels)
  else:
   alpha=float(props.get('stdMatUntexturedDiffAlpha','1'));image=Image.new('RGBA',(16,16),tuple(round(min(1,c/.8)*255)for c in diff)+(round(alpha*255),))
  uv=np.array(g['uv']);lo=np.floor(uv.min(axis=0)+1e-5).astype(int);hi=np.ceil(uv.max(axis=0)-1e-5).astype(int);hi=np.maximum(hi,lo+1);span=hi-lo
  if max(span)>16:raise ValueError('Unbounded original texture tiling')
  tile=Image.new('RGBA',(image.width*int(span[0]),image.height*int(span[1])))
  for y in range(int(span[1])):
   for x in range(int(span[0])):tile.paste(image,(x*image.width,y*image.height))
  tiles.append((tile,lo,span,props))
 w=2**math.ceil(math.log2(sum(tile.width+2*pad for tile,lo,span,props in tiles)));h=2**math.ceil(math.log2(max(tile.height+2*pad for tile,lo,span,props in tiles)))
 if w*h>8*1024*1024:raise ValueError('Atlas size budget')
 merged=Image.new('RGBA',(w,h));x=pad
 for g,(tile,lo,span,props)in zip(groups,tiles):
  merged.paste(tile,(x,pad));merged.paste(tile.crop((0,0,1,tile.height)).resize((pad,tile.height)),(x-pad,pad));merged.paste(tile.crop((tile.width-1,0,tile.width,tile.height)).resize((pad,tile.height)),(x+tile.width,pad));merged.paste(tile.crop((0,0,tile.width,1)).resize((tile.width,pad)),(x,0));merged.paste(tile.crop((0,tile.height-1,tile.width,tile.height)).resize((tile.width,pad)),(x,pad+tile.height))
  # Build edge padding from the unchanged TXTR first: Pillow's RGBA resize
  # premultiplies colors internally. Updating alpha afterward preserves RGB,
  # including the existing edge texels, and the multiplier is still baked once.
  box=(x-pad,0,x+tile.width+pad,tile.height+2*pad)
  merged.paste(apply_material_alpha(merged.crop(box),props),box[:2])
  g['source_uv']=g['uv'];g['uv']=[[(x+(u-lo[0])/span[0]*tile.width)/w,(pad+(v-lo[1])/span[1]*tile.height)/h]for u,v in g['uv']];x+=tile.width+2*pad
 merged.save(O/(label+'.png'));merged.save(O/(label+'.dds'),pixel_format='DXT5');return w,h
def main():
 O.mkdir(exist_ok=True);trade.original=original
 deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom']
 compile_tool('RestaurantMeshTool',deps+['s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks'])
 compile_tool('RestaurantPhysicsTool',deps+['s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks'])
 manifest=json.loads((C/'manifest.json').read_text(encoding='utf8'));resources=[];models=[]
 def add(t,g,k,p):resources.append(dict(type=t,group=g,instance=k,file=p.name,sha256=sha(p)))
 for obj in manifest['objects']:
  label=obj['label'];gs,gmdc=groups(label);size=atlas(gs,label);cres=original('podiumIntl_cres'if label=='HostStand'else'stoveRestaurant_cres');skel,indices=skeleton(cres);world=skel.world(skel.bind());axis=euler([-90,0,0])if label=='HostStand'else COORDINATES;placement=np.array([0.,0.,0.])if label=='HostStand'else np.array([1.,0.,0.])
  rig=SkeletonRig();rig.read(io.BytesIO((N/(label+'.rig')).read_bytes()));rig.name='OFBRestaurant'+label;native_count=len(rig.bones);anchor=next(b for b in rig.bones if b.name=='transformBone');attachment=Bone(rig);attachment.name='OFB_restaurant_attachment';attachment.parent=anchor;attachment.position=list(placement);attachment.flags=anchor.flags;rig.bones.append(attachment);attachment.opposite=attachment;byname={}
  for name in skel.names:
   src=skel.bones[name];bone=Bone(rig);bone.name=name;bone.position=list(rotate(axis,src['p']));bone.orientation=list(unit(multiply(multiply(axis,src['q']),inverse(axis))));bone.parent=byname.get(src['parent'],attachment);bone.flags=anchor.flags;rig.bones.append(bone);bone.opposite=bone;byname[name]=bone
  hashes=[FNV32.hash(b.name)for b in rig.bones]
  if len(set(hashes))!=len(hashes):raise ValueError('Duplicate native/original bone hash')
  palette=sorted(indices);pi={v:i for i,v in enumerate(palette)};skin=[]
  for ix in palette:
   name=indices[ix];p,q=world[name];q=unit(multiply(multiply(axis,q),inverse(axis)));p=rotate(axis,p)+placement;iq=inverse(q);cols=[rotate(iq,np.eye(3)[i])for i in range(3)];trans=-rotate(iq,p);skin.append(dict(name=name,hash=FNV32.hash(name),inverse=[float(x)for v in cols+[trans]for x in v]))
  for g in gs:
   d,ix=g.pop('data'),g.pop('ix');joints=[];weights=[]
   for i in g.pop('source_indices'):
    js=[j for j in (d.bones[i]if d.bones else(0,))if j!=255];ws=list(d.weights[i])if d.weights else[1.]
    if len(ws)<len(js):ws.append(1-sum(ws))
    ws=ws[:len(js)];total=sum(ws)
    if total<=0:raise ValueError('Empty original weight')
    joints.append([pi[ix.bones[j]]for j in js]if ix.bones else[pi[next(k for k,v in indices.items()if v=='root_rot')]]);weights.append([v/total for v in ws]if ix.bones else[1.])
   g['joints']=joints;g['weights']=weights;offset=rotate(inverse(axis),placement);g['vertices']=[list(np.array(v)+offset)for v in g['vertices']]
  model=fnv('Elanvr.OpenForBusiness.Restaurant.'+label+'.Model');tex=fnv('Elanvr.OpenForBusiness.Restaurant.'+label+'.Texture');rigkey=model
  (O/(label+'.json')).write_text(json.dumps(gs));(O/(label+'.skin.json')).write_text(json.dumps(skin));stream=io.BytesIO();rig.write(stream);(O/(label+'.rig')).write_bytes(stream.getvalue());add(0x8eaf13de,0,rigkey,O/(label+'.rig'));add(0x00b2d882,0,tex,O/(label+'.dds'))
  donor=BASE/'research/retail_0_6/native'
  for t,group,ext,f in[(0x01661233,0x18000001,'modl','01661233_18000001_0000000018D0EFEE.bin'),(0x01d10f34,0x18000000,'mlod','01D10F34_18000000_0000000018D0EFEE.bin')]:
   target=O/(label+'.'+ext);subprocess.run([str(T/'RestaurantMeshTool.exe'),'convert',str(donor/f),str(O/(label+'.json')),str(target),f'{model:016X}',f'{tex:016X}','0','animated'if label=='HostStand'else'animated-register',str(O/(label+'.skin.json'))],check=True);add(t,group,model,target)
  footprints=[]
  for i,source in enumerate(native_parts(obj)):
   key=fnv('Elanvr.OpenForBusiness.Restaurant.'+label+'.Footprint'+str(i));target=O/(label+'.footprint'+str(i)+'.ftpt');subprocess.run([str(T/'RestaurantPhysicsTool.exe'),'footprint',str(source),str(target),f'{key:016X}',label],check=True);add(0xd382bf57,0,key,target);footprints.append(key)
  target=O/(label+'.vpxy');subprocess.run([str(T/'RestaurantPhysicsTool.exe'),'proxy',str(N/(label+'.vpxy')),str(target),f'{model:016X}',f'{rigkey:016X}']+[f'{key:016X}'for key in footprints]+[str(O/(label+'.modl'))],check=True);add(0x736884f1,0x18000001,model,target)
  catalog_exe=T/'RestaurantCatalogTool.exe';args=[str(catalog_exe),str(BASE/'research/restaurant_objects/native'/(label+'.objd')),str(BASE/'research/restaurant_objects/native'/(label+'.objk')),str(C/label),label,f"{obj['keys']['Name']:016X}",f"{obj['keys']['Description']:016X}",f"{obj['keys']['OBJK']:016X}",str(obj['catalog']['price']),f'{model:016X}'];obj['catalog']=json.loads(subprocess.check_output(args,text=True));obj['model']=model;obj['original_model']=True
  models.append(dict(label=label,model=model,texture=tex,native_bones=native_count,original_bones=len(rig.bones)-native_count,source_cres_sha256=sha(cres),source_mesh_sha256=sha(gmdc),atlas=list(size),source_mesh=str(gmdc),placement=list(placement),rotation=list(axis),footprints=footprints,groups=[dict(name=g['name'],material=g['material'],faces=len(g['faces']))for g in gs],limitations=['Native shader lighting approximates the original material; TS2 reflection cube not imported','Original object motion tracks not yet connected; native cooking slots retained']))
 for r in manifest['resources']:r['sha256']=sha(C/r['file'])
 manifest['donor_asset_policy']='Original TS2 meshes/textures and CRES joints on private hybrid TS3 rigs; native cooking slots and private two-tile footprint.'
 manifest['objects'][0]['requires_expansion']='EP9 (native host physics template)'
 manifest['strings']['Elanvr.OpenForBusiness.Restaurant.HostStand.Description']='Podio de recepción original de Los Sims 2 Abren Negocios. Permite registrar un restaurante, organizar las mesas y administrar la carta. Asigna un recepcionista y deja libre el acceso al podio.'
 manifest['strings']['Elanvr.OpenForBusiness.Restaurant.Stove.Description']='Cocina comercial original de Los Sims 2 Abren Negocios, con área de preparación y fogones. Ocupa dos casillas de ancho. Asigna un cocinero y deja libre su frente para preparar y recoger los pedidos.'
 (C/'manifest.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False),encoding='utf8');(O/'manifest.json').write_text(json.dumps(dict(resources=resources,objects=models,in_game_tested=False),indent=2));print(json.dumps(dict(models=models,resources=len(resources))))
if __name__=='__main__':main()
