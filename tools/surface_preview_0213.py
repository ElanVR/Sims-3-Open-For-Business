"""External CPU views of actual repaired meshes/DDS; not a TS3 renderer proof.

Packed UV values are interpreted through each actual GPU UV selector. Native
PhongAlpha opacity comes from AlphaMap and byte-valued AlphaMaskThreshold.
Opaque materials ignore texture alpha. Approximate lighting is only for shape.
"""
from pathlib import Path
import io,json,math,subprocess,hashlib,sys
import numpy as np
from PIL import Image,ImageDraw,ImageFont
import build_commercial_objects as c
from dbpf import read_index,read_resource

B=c.BASE;O=B/'research/surface_preview_0213';SUR=B/'local_ts3_surface_repairs_0_21_3'
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.2/Elanvr_OpenForBusiness_TS3.package')
LABELS=['FoodShrine','FoodTemple','DecraChill','JustShelves','StockStackCube','Magisplay']

def decode(raw):return np.array(Image.open(io.BytesIO(raw)).convert('RGBA'))/255.

def render(meshes,materials,texture,resolve,yaw=math.pi+.55,pitch=-.25,w=360,h=320):
 cy,sy=math.cos(yaw),math.sin(yaw);cp,sp=math.cos(pitch),math.sin(pitch)
 matrix=np.array([[cy,0,-sy],[sp*sy,cp,sp*cy],[cp*sy,-sp,cp*cy]])
 points=np.array([v['position']for m in meshes for v in m['vertices']]);center=(points.max(0)+points.min(0))/2
 transformed=(points-center)@matrix.T;scale=265/max(np.ptp(transformed[:,:2],axis=0))
 pixels=np.full((h,w,3),.92);depth=np.full((h,w),-np.inf);draws=[];audit=[]
 for mesh,material in zip(meshes,materials):
  shader=mesh['shader'];params={x['field']:x['value']for x in material['body']['fields']};glass=shader in ['GlassForObjects','GlassForObjectsTranslucent'];cutoff=params.get('AlphaMaskThreshold',[0])[0]
  def uv_for(name):
   selector=params.get(name,[mesh['uv_scale'],0,0]);uv=np.array([v['uv'][0]for v in mesh['vertices']])
   assert selector[1:]==[0,0],'CPU view only supports the actual single-stream fixtures'
   return uv*selector[0]/mesh['uv_scale']
  p=(np.array([v['position']for v in mesh['vertices']])-center)@matrix.T;p[:,0]=w/2+scale*p[:,0];p[:,1]=h/2-scale*p[:,1]
  normals=np.array([v['normal'][:3]for v in mesh['vertices']])@matrix.T
  diffuse=texture if'DiffuseMap'in params else None
  if shader=='PhongAlpha':
   assert'AlphaMap'in params,'Native alpha sampler absent'
   # The new COMPLATE feeds the selected swatch atlas to both samplers.
   alpha_texture=texture if'DiffuseMap'in params and params['AlphaMap']['key']==params['DiffuseMap']['key']else resolve(params['AlphaMap']['key'])
  else:alpha_texture=None
  duv=uv_for('DiffuseUVSelector');auv=uv_for('AlphaMapUVSelector')if alpha_texture is not None and'AlphaMapUVSelector'in params else duv
  transparent=glass or(shader=='PhongAlpha'and cutoff==0)or shader=='Additive'
  for face in np.array(mesh['indices']).reshape(-1,3):draws.append((transparent,float(p[face,2].mean()),p[face],normals[face],duv[face],auv[face],diffuse,alpha_texture,params,shader,cutoff,glass))
  audit.append(dict(shader=shader,cutoff=cutoff,diffuse_selector=params.get('DiffuseUVSelector'),uv_scale=mesh['uv_scale'],has_alpha_sampler='AlphaMap'in params))
 # Alpha passes are back-to-front; opaque/cutout passes write depth normally.
 draws.sort(key=lambda d:(d[0],d[1]if d[0]else 0))
 def sample(tex,at):
  # Bilinear texture sampling with wrap, as the original tiled textures use.
  q=at*[tex.shape[1],tex.shape[0]]-.5;lo=np.floor(q).astype(int);f=q-lo;x0=lo[...,0]%tex.shape[1];y0=lo[...,1]%tex.shape[0];x1=(x0+1)%tex.shape[1];y1=(y0+1)%tex.shape[0];fx=f[...,0,None];fy=f[...,1,None]
  return tex[y0,x0]*(1-fx)*(1-fy)+tex[y0,x1]*fx*(1-fy)+tex[y1,x0]*(1-fx)*fy+tex[y1,x1]*fx*fy
 for transparent,zorder,triangle,normals,duv,auv,diffuse,alpha_texture,params,shader,cutoff,glass in draws:
  a,b,c=triangle;x0=max(0,int(np.floor(triangle[:,0].min())));x1=min(w,int(np.ceil(triangle[:,0].max()))+1);y0=max(0,int(np.floor(triangle[:,1].min())));y1=min(h,int(np.ceil(triangle[:,1].max()))+1)
  if x0>=x1 or y0>=y1:continue
  den=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
  if abs(den)<1e-8 or den>0:continue
  x,y=np.meshgrid(np.arange(x0,x1)+.5,np.arange(y0,y1)+.5);wa=((b[1]-c[1])*(x-c[0])+(c[0]-b[0])*(y-c[1]))/den;wb=((c[1]-a[1])*(x-c[0])+(a[0]-c[0])*(y-c[1]))/den;wc=1-wa-wb;z=wa*a[2]+wb*b[2]+wc*c[2];region=depth[y0:y1,x0:x1];mask=(wa>=-1e-7)&(wb>=-1e-7)&(wc>=-1e-7)&(z>region+1e-6)
  bary=np.stack([wa,wb,wc],axis=-1);at=bary@duv
  rgba=sample(diffuse,at)if diffuse is not None else np.broadcast_to(np.array(params.get('Diffuse',[.8,.8,.8,1])),(*mask.shape,4))
  opacity=sample(alpha_texture,bary@auv)[...,3]if alpha_texture is not None else rgba[...,3]if glass else np.ones(mask.shape)
  if cutoff>0:mask&=opacity*255>=cutoff
  if transparent:mask&=opacity>.001
  normal=bary@normals;normal/=np.maximum(np.linalg.norm(normal,axis=-1,keepdims=True),1e-6)
  light=np.array([-.35,.65,.7]);light/=np.linalg.norm(light);shade=.70+.30*np.maximum(normal@light,0)
  color=rgba[...,:3]*shade[...,None]
  if shader=='FullBright':color=rgba[...,:3]
  target=pixels[y0:y1,x0:x1]
  if transparent:color=color*opacity[...,None]+target*(1-opacity[...,None])
  target[mask]=np.clip(color[mask],0,1)
  if not transparent:region[mask]=z[mask]
 return Image.fromarray(np.rint(pixels*255).astype('uint8')),audit

def main():
 O.mkdir(exist_ok=True);manifest=json.loads((SUR/'manifest.json').read_text());models={m['label']:m for m in manifest['models']if m['type']==0x01661233};overrides={(r['type'],r['group'],r['instance']):SUR/r['file']for r in manifest['resources']};index={e[:3]:e for e in read_index(OLD)};cached={}
 def raw(k):return overrides[k].read_bytes()if k in overrides else read_resource(OLD,index[k])
 def resolve(k):
  key=k['type'],k['group'],k['instance']
  if key not in cached:cached[key]=decode(raw(key))
  return cached[key]
 presets={o['label']:o for o in json.loads((B/'local_ts3_catalog_repairs/manifest.json').read_text())['objects']};sheet=Image.new('RGB',(1080,6*365+80),'white');d=ImageDraw.Draw(sheet);font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',16);small=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',14);report=[]
 for row,label in enumerate(LABELS):
  model=models[label];path=SUR/model['file'];meshes=json.loads(subprocess.check_output([str(B/'build/object_tools/CommercialMeshTool.exe'),'geometry',str(path)],text=True));meshes=[m for m in meshes if m['indices']];materials=json.loads(subprocess.check_output([str(B/'build/object_tools/material_audit_0213_repair.exe'),'dump',str(path)],text=True))['materials'];assert len(meshes)==len(materials)
  for vi,variant in enumerate(presets[label]['variants'][:3]):
   texkey=dict(type=0x00b2d882,group=0,instance=variant['texture']);view,audit=render(meshes,materials,resolve(texkey),resolve);name=label+'.style'+str(vi+1)+'.png';view.save(O/name);x=vi*360;y=row*365;sheet.paste(view,(x,y+28));d.text((x+12,y+6),label+' / original '+str(vi+1),font=font,fill='black');d.text((x+12,y+346),'UV selector / AlphaMap / byte cutoff',font=small,fill='#444444');report.append(dict(label=label,variant=vi+1,model_sha256=hashlib.sha256(path.read_bytes()).hexdigest(),texture=variant['texture'],texture_sha256=hashlib.sha256(raw((0x00b2d882,0,variant['texture']))).hexdigest(),file=name,materials=audit))
  if len(presets[label]['variants'])<3:d.text((370,row*365+140),'Este objeto no tiene mas variantes originales.',font=font,fill='#555555')
 d.text((12,6*365+12),'Vista externa CPU de mallas y DDS reales. Iluminacion aproximada.',font=font,fill='black');d.text((12,6*365+36),'No es una captura del juego ni confirma el renderizado del motor de TS3.',font=font,fill='black');sheet.save(O/'contact_sheet.png');(O/'manifest.json').write_text(json.dumps(dict(views=report,native_game_executed=False,lighting='external CPU approximation'),indent=2));print(O/'contact_sheet.png')
if __name__=='__main__':main()
