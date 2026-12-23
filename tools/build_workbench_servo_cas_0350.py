"""Original playable Servo meshes, skinned to the actual TS3 adult skeleton.

Private CASP/VPXY/GEOM/skcon assets only; no default replacement. Native
SimBot parts supply the CAS schema, not the Servo appearance or motives.
"""
from pathlib import Path
import sys,json,subprocess,io,re,hashlib,struct,xml.etree.ElementTree as ET
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
from PIL import Image
from animation_retarget import *
from build_trade_objects import skeleton
import build_workbench_objects_0350 as original
from gmdc_tools import load_resource
from compress_clothing_dds import encode
from package_mod import fnv
from research_workbenches_0350 import O,dump
OUT=O/'servo_cas';N=O/'research/servo_native'
def key(typ,name):return dict(type=typ,group=0,instance=f'{fnv("Elanvr.OFB0350.Servo."+name):016X}')
def matrix(p,q):return np.array([*map(lambda v:rotate(inverse(q),v),np.eye(3)),-rotate(inverse(q),p)]).reshape(-1).tolist()
def material_for(stem):
 row=next(r for r in original.ROWS if r['name'].lower()==(stem+'_untagged0_shpe').lower());raw=Path(row['file']).read_bytes();pos=raw.rindex(b'_gmnd')+5;count=struct.unpack_from('<I',raw,pos)[0];assert count==1;pos+=4;size=raw[pos];pos+=1+size;size=raw[pos];pos+=1;material=raw[pos:pos+size].decode('ascii').split('!')[-1];assert pos+size+9==len(raw);return material
def geometry(stem,lod):
 sk,indices=skeleton(original.original(stem+'_cres'));sw=sk.world(sk.bind());target=target_skeleton();tw=target.world(target.bind());mp=mapping();mp.update(root_trans='b__ROOT_bind__',auskel='b__ROOT__',breathe_trans='b__Spine1__')
 def mapped(name):
  while name not in mp:name=sk.bones[name]['parent'];assert name is not None
  return mp[name]
 file=original.original(stem+('LOD15'if lod>1 else'')+'_tslocator_gmdc');g=load_resource(str(file),0).nodes[0].geometry;visible=[ix for ix in g.index_groups if ix.name not in['shadow','null']];assert len(visible)==1;ix=visible[0];d=g.data_groups[ix.data_group_index];used=sorted({v for f in ix.indices for v in f});remap={v:i for i,v in enumerate(used)};palette=[];vertices=[]
 for i in used:
  assignments=[j for j in d.bones[i]if j!=255];weights=list(d.weights[i]);weights=weights+[1-sum(weights)]if len(weights)<len(assignments)else weights;weights=np.maximum(0,weights[:len(assignments)]);weights=weights/sum(weights);merged={};p=np.zeros(3);n=np.zeros(3)
  for local,w in zip(assignments,weights):
   src=indices[ix.bones[local]];dst=mapped(src);sp,sq=sw[src];tp,tq=tw[dst];localp=rotate(inverse(sq),np.array(d.vertices[i])-sp);localn=rotate(inverse(sq),d.normals[i]);p+=w*(tp+rotate(tq,localp));n+=w*rotate(tq,localn);merged[dst]=merged.get(dst,0)+float(w)
  assert np.isfinite(p).all()and np.isfinite(n).all();joints=[];ws=[]
  for name,w in sorted(merged.items(),key=lambda x:-x[1]):
   if name not in palette:palette.append(name)
   joints.append(palette.index(name));ws.append(w)
  assert len(joints)<=4;joints+=([joints[0]]*(4-len(joints)));ws+=([0.]*(4-len(ws)));vertices.append(dict(position=p.tolist(),normal=unit(n).tolist(),uv=list(d.tex_coords[i]),joints=joints,weights=ws))
 faces=[[remap[v]for v in f]for f in ix.indices];tangents=np.zeros((len(vertices),3))
 for face in faces:
  ps=np.array([vertices[v]['position']for v in face]);uv=np.array([vertices[v]['uv']for v in face]);a,b=ps[1]-ps[0],ps[2]-ps[0];u,v=uv[1]-uv[0],uv[2]-uv[0];det=u[0]*v[1]-v[0]*u[1]
  if abs(det)>1e-10:
   tangent=(a*v[1]-b*u[1])/det
   for vertex in face:tangents[vertex]+=tangent
 for i,vertex in enumerate(vertices):
  normal=np.array(vertex['normal']);t=tangents[i]-normal*np.dot(normal,tangents[i]);vertex['tangent']=unit(t if np.linalg.norm(t)>1e-9 else np.cross(normal,np.eye(3)[np.argmin(abs(normal))])).tolist()
 return dict(vertices=vertices,faces=faces,bone_hashes=[FNV32.hash(n)for n in palette],source=str(file),source_sha256=hashlib.sha256(file.read_bytes()).hexdigest(),source_palette=indices,native_palette=palette)
def main():
 OUT.mkdir(exist_ok=True);original.mesh.original=original.original;original.mesh.trade.original=original.original
 donors=json.loads((N/'donor_metadata.json').read_text(encoding='utf8'));native=json.loads((N/'mesh_metadata.json').read_text(encoding='utf8'));plan=dict(skins=[],geometry=[],proxies=[],parts=[]);resources=[];parts=[]
 def register(k,path,**meta):resources.append(dict(type=k['type'],group=k['group'],instance=int(k['instance'],16),file=Path(path).name,**meta))
 textures={}
 for name,color in [('White',(255,255,255,255)),('Black',(0,0,0,255)),('Normal',(0,128,0,128)),('Specular',(96,96,96,96))]:
  k=key(0x00b2d882,name);path=OUT/(name+'.dds');path.write_bytes(encode(Image.new('RGBA',(16,16),color)));textures[name]=k;register(k,path)
 target=target_skeleton();world=target.world(target.bind());skin=key(0xae6c67,'Skeleton');skinpath=OUT/'Servo.skcon';plan['skins'].append(dict(key=skin,file=str(skinpath),bones=[dict(name=n,inverse=matrix(*world[n]))for n in target.names]));register(skin,skinpath)
 for donor in donors:
  gender='Female'if donor['name'].startswith('af')else'Male';head=donor['clothing']=='Hair';name=gender+('Head'if head else'Body');stem=('afHairLobot'if gender=='Female'else'amHairLobot')if head else'auBodyLobotNaked';material=material_for(stem);props=original.mesh.props(material);tex=props['stdMatBaseTextureName'].split('!')[-1];image=Image.open(io.BytesIO(original.mesh.trade.texture(tex+'_txtr'))).convert('RGBA');diffuse=key(0x00b2d882,name+'Diffuse');path=OUT/(name+'.dds');path.write_bytes(encode(image));register(diffuse,path,source_texture=tex)
  vk=next(k for k in donor['keys']if k['type']==0x736884f1);proxy=next(p for p in native if Path(p['file']).name=='%08X_%08X_%s.bin'%(vk['type'],vk['group'],vk['instance']));refs=proxy['chunks'][0]['keys'];geoms=[k for k in refs if k['type']==0x015a1849];assert len(geoms)==3
  # VPXY entry order is the native high/medium/low contract, not numeric TGI.
  entries=proxy['chunks'][0]['entries'];geoms=[next(k for k in geoms if k['instance']in e)for e in entries if 'EntryID:'in e];meshkeys=[];high=None
  for lod,k in enumerate(geoms,1):
   g=geometry(stem,lod);geomkey=key(0x015a1849,name+'LOD'+str(lod));meshkeys.append(geomkey);nativefile=N/('%08X_%08X_%s.bin'%(k['type'],k['group'],k['instance']));g.update(donor=str(nativefile),key=geomkey,file=str(OUT/(name+'.lod'+str(lod)+'.geom')),references=[textures['Normal'],diffuse,textures['Specular'],skin]);plan['geometry'].append(g);register(geomkey,g['file'],source_mesh=g['source'],source_sha256=g['source_sha256'],lod=lod,vertices=len(g['vertices']),triangles=len(g['faces']));high=high or g
  points=np.array([v['position']for v in high['vertices']]);vpxy=key(0x736884f1,name+'Proxy');vpxypath=OUT/(name+'.vpxy');plan['proxies'].append(dict(donor=proxy['file'],key=vpxy,file=str(vpxypath),skin_keys=[skin,skin,skin],mesh_keys=meshkeys,bounds=[*points.min(axis=0).tolist(),*points.max(axis=0).tolist()]));register(vpxy,vpxypath)
  xml=ET.fromstring(donor['presets'][0]['xml']);replacements={};private_name='OFBServo'+name
  for v in xml.iter('value'):
   label=v.get('key','');value=v.get('value','');to=None
   if value.startswith('key:00B2D882:'):
    to=diffuse if label=='Overlay'else textures['Specular']if'Specular'in label else textures['Normal']if'Normal'in label else textures['White']if label in['Multiplier','Diffuse Map','Transparency Map','Clothing Ambient']else textures['Black'];old=value.split(':');replacements[value]=dict(**{'from':dict(type=int(old[1],16),group=int(old[2],16),instance=old[3])},to=to);v.set('value','key:%08X:%08X:%s'%(to['type'],to['group'],to['instance']))
   elif label in['PartName','partName']:v.set('value',private_name)
   elif 'Channel'in label and'Enabled'in label:v.set('value','False')
  # Same donor key may be used by several semantically different maps.
  # Indexed default diffuse/specular references are set explicitly below.
  indexed=[]
  for ix in donor['diffuse']:indexed.append(dict(**{'from':donor['keys'][ix]},to=diffuse))
  for ix in donor['specular']:indexed.append(dict(**{'from':donor['keys'][ix]},to=textures['Specular']))
  partkey=key(0x034aeecb,name+'Part');partfile=OUT/(name+'.casp');plan['parts'].append(dict(donor=donor['file'],name=private_name,key=partkey,vpxy=vpxy,diffuse=diffuse,specular=textures['Specular'],file=str(partfile),preset=ET.tostring(xml,encoding='unicode'),replacements=[*replacements.values(),*indexed]));register(partkey,partfile,gender=gender,body_type=donor['clothing']);parts.append(dict(name=name,part=partkey,proxy=vpxy,meshes=meshkeys,original_material=material,source_diffuse=tex,bounds=plan['proxies'][-1]['bounds']))
 dump(OUT/'build_plan.json',plan)
 # Compile external GPL wrappers in the isolated build directory, retaining
 # their notices; they never become runtime references or packaged scripts.
 vendor=N/'vendor';libs=B/'build/object_tools';csc='C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe';deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom'];r=subprocess.run([csc,'/nologo','/target:library','/out:'+str(vendor/'WorkbenchCASP0350.dll'),*['/reference:'+str(vendor/(n+'.dll'))for n in deps],*[str(vendor/n)for n in['CASPartResource.cs','CASPartFlags.cs','BoneResource.cs']]],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 for n in['s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks']:
  import shutil
  shutil.copyfile(libs/(n+'.dll'),vendor/(n+'.dll'))
 exe=vendor/'WorkbenchServoCasTool0350.exe';r=subprocess.run([csc,'/nologo','/out:'+str(exe),'/reference:System.Web.Extensions.dll','/reference:'+str(vendor/'WorkbenchCASP0350.dll'),*['/reference:'+str(vendor/(n+'.dll'))for n in deps+['s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks']],str(B/'tools/WorkbenchServoCasTool0350.cs')],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 r=subprocess.run([str(exe),str(OUT/'build_plan.json')],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 for r in resources:r['sha256']=hashlib.sha256((OUT/r['file']).read_bytes()).hexdigest()
 dump(OUT/'manifest.json',dict(version='0.35.0',resources=resources,parts=parts,native_game_tested=False,notes=['Original high and LOD15 meshes retained in all three native LOD slots','Skeleton inverse bind from auRig; no inherited SimBot BOND or body morphs','Original TS2 colored texture; native SimSkin shader and compositor schema','NoSkinTone required when creating playable Servo; gameplay/visual test still pending']))
 print('Servo CAS:',len(resources),'private resources;',len(parts),'parts; native serialization roundtrip passed')
if __name__=='__main__':main()
