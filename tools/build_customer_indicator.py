"""Original TS2 buyBarSimolean with native TS3 renderer rotation."""
from pathlib import Path
import hashlib, io, json, math, struct, subprocess, sys
import numpy as np
from animation_retarget import BASE, SkeletonRig, euler
from s3py.animation.rig import Bone
from s3py.animation import ClipResource
from s3py.helpers import FNV32
from gmdc_tools import load_resource
from build_business_animations import make_clip
from build_trade_animations import graph
sys.path.insert(0,str(BASE));from package_mod import fnv

SOURCE=BASE/'research/customer_indicator/assets';OUT=BASE/'local_ts3_customer_indicator'
NATIVE=BASE/'research/retail_0_6/native';TOOLS=BASE/'build/object_tools'
MODEL=fnv('Elanvr.OpenForBusiness.CustomerIndicator.Glyph.Model')
NAME='ElanvrOFBPurchaseGlyph';BONE='OFB_decision_spin';OFFSET=.46
GRAPH='ElanvrOFBPurchaseGlyphSpin';CLIP='o_elanvrOFB_purchaseGlyph_spin'

def original(name):
 r=next(r for r in json.loads((SOURCE/'index.json').read_text())if any(n.lower()==name.lower()for n in r['names']))
 p=SOURCE/r['file']
 if hashlib.sha256(p.read_bytes()).hexdigest()!=r['sha256']:raise ValueError('Original resource changed: '+name)
 return p,r

def main():
 OUT.mkdir(exist_ok=True);resources=[]
 def add(t,g,i,file):resources.append(dict(type=t,group=g,instance=i,file=file,sha256=hashlib.sha256((OUT/file).read_bytes()).hexdigest()))
 mesh,mr=original('buyBarSimolean_tslocator_gmdc');cres,cr=original('buyBarSimolean_cres');mat,tr=original('buybarsimolean_material_txmt')
 geo=load_resource(str(mesh),0).nodes[0].geometry;groups=[]
 for ix in geo.index_groups:
  d=geo.data_groups[ix.data_group_index];used=sorted({i for f in ix.indices for i in f});remap={i:n for n,i in enumerate(used)}
  groups.append(dict(name=ix.name,vertices=[[float(v[0]),float(v[1]),float(v[2])+OFFSET]for v in (d.vertices[i]for i in used)],normals=[list(d.normals[i])for i in used],uv=[list(d.tex_coords[i])if d.tex_coords else [0,0]for i in used],faces=[[remap[i]for i in f]for f in ix.indices],joints=[[0]for _ in used],weights=[[1]for _ in used]))
 (OUT/'Glyph.json').write_text(json.dumps(groups),encoding='utf8')
 rig=SkeletonRig();rig.read(io.BytesIO((NATIVE/'NativeSign.rig').read_bytes()));rig.name='OFBPurchaseGlyph'
 parent=next(b for b in rig.bones if b.name=='transformBone');spin=Bone(rig);spin.name=BONE;spin.parent=parent;spin.position=[0,OFFSET,0];spin.orientation=[0,0,0,1];spin.flags=parent.flags;rig.bones.append(spin);spin.opposite=spin
 stream=io.BytesIO();rig.write(stream);(OUT/'Glyph.rig').write_bytes(stream.getvalue());add(0x8eaf13de,0,MODEL,'Glyph.rig')
 skin=[dict(name=BONE,hash=FNV32.hash(BONE),inverse=[1,0,0,0,1,0,0,0,1,0,-OFFSET,0])];(OUT/'Glyph.skin.json').write_text(json.dumps(skin))
 props=dict(load_resource(str(mat),0).nodes[0].Mat_properties);original_diffuse=[float(x)for x in props['stdMatDiffCoef'].split(',')[:3]]
 evidence=json.loads((BASE/'research/customer_indicator/native_plumbbob/rotation_evidence.json').read_text(encoding='utf8'));period=evidence['period_seconds'];native_material=BASE/evidence['native_material']['file']
 if hashlib.sha256(native_material.read_bytes()).hexdigest()!=evidence['native_material']['sha256']:raise ValueError('Native material changed')
 # Original TS2 also uses a boosted (3.5 green) night material and camera light.
 # TS3 Plumbob includes a 0.2 diffuse floor: 4.0 green keeps it bright indoors.
 diffuse=[.35,4.,.65]
 refs=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource','s3pi.MeshChunks','s3pi.RCOLChunks']
 subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/reference:System.Core.dll','/out:'+str(TOOLS/'GlyphMaterialTool.exe')]+['/reference:'+str(TOOLS/(r+'.dll'))for r in refs]+[str(BASE/'tools/GlyphMaterialTool.cs')],check=True)
 for t,g,src,ext in [(0x736884f1,0x18000001,'NativeSign.vpxy','vpxy'),(0x01661233,0x18000001,'01661233_18000001_0000000018D0EFEE.bin','modl'),(0x01d10f34,0x18000000,'01D10F34_18000000_0000000018D0EFEE.bin','mlod')]:
  file='Glyph.'+ext;subprocess.run([str(TOOLS/'RestockMeshTool.exe'),'convert',str(NATIVE/src),str(OUT/'Glyph.json'),str(OUT/file),f'{MODEL:016X}','0','0','animated',str(OUT/'Glyph.skin.json')],check=True,stdout=subprocess.DEVNULL)
  if ext!='vpxy':subprocess.run([str(TOOLS/'GlyphMaterialTool.exe'),str(OUT/file),str(native_material),str(period)]+list(map(str,diffuse)),check=True)
  add(t,g,MODEL,file)
 keys={k:fnv('Elanvr.OpenForBusiness.CustomerIndicator.Glyph.'+k)for k in ('OBJD','OBJK')}
 subprocess.run([str(TOOLS/'ObjectCatalogTool.exe'),'bagclone',str(NATIVE/'NativeSign.objd'),str(NATIVE/'NativeSign.objk'),str(OUT/'Glyph'),NAME,f'{fnv("Elanvr.OpenForBusiness.CustomerBag.Name"):016X}',f'{fnv("Elanvr.OpenForBusiness.CustomerBag.Description"):016X}',f'{keys["OBJK"]:016X}',f'{MODEL:016X}','Sims3.Gameplay.Objects.ElanvrBusiness.PurchaseInterestGlyph'],check=True,stdout=subprocess.DEVNULL)
 subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/out:'+str(TOOLS/'GlyphObjectTool.exe')]+['/reference:'+str(TOOLS/(r+'.dll'))for r in ['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.CatalogResource','s3pi.ObjKeyResource']]+[str(BASE/'tools/GlyphObjectTool.cs')],check=True)
 subprocess.run([str(TOOLS/'GlyphObjectTool.exe'),str(OUT/'Glyph.objd'),str(OUT/'Glyph.objk')],check=True)
 for t,k,ext in [(0x319e4f1d,'OBJD','objd'),(0x02dc343f,'OBJK','objk')]:add(t,0,keys[k],'Glyph.'+ext)
 product=fnv('Elanvr.OpenForBusiness.CustomerIndicator.Products');(OUT/'Glyph.ngmp').write_bytes(struct.pack('<IIQQ',1,1,fnv(NAME),keys['OBJD']));add(0xf3a38370,0,product,'Glyph.ngmp')
 poses=[{BONE:(np.array([0.,OFFSET,0.]),euler([0.,360.*i/60,0.]))}for i in range(61)]
 instance,raw=make_clip(CLIP,None,poses,positions=True,actor='glyph');clip=ClipResource();clip.read(io.BytesIO(raw));clip.clip.source_file_name='Original TS2 buyBarSimolean; authored native TS3 continuous rotary motion';stream=io.BytesIO();clip.write(stream)
 (OUT/'GlyphSpin.clip').write_bytes(stream.getvalue());add(0x6b20c4f3,0,instance,'GlyphSpin.clip')
 states={'Enter':{},'Loop':{'glyph':dict(instance=instance)},'Exit':{}};raw=graph(GRAPH,['glyph'],states);(OUT/'GlyphSpin.jazz').write_bytes(raw);add(0x02d5df13,0,fnv(GRAPH),'GlyphSpin.jazz')
 result=dict(resources=resources,name=NAME,model=MODEL,keys=keys,bone=BONE,anchor_slot='ProgressMeter FXJoint_0 / _FX_slot_glow',anchor_y=OFFSET,period_seconds=period,rotation_radians_per_second=evidence['angular_speed'],rotation_driver='native Plumbob vertex shader / GameTimeData.x',legacy_clip_active=False,native_rotation_evidence='research/customer_indicator/native_plumbbob/rotation_evidence.json',original_diffuse=original_diffuse,triangles=sum(len(g['faces'])for g in groups),source_mesh=mr,source_cres=cr,source_material=tr,diffuse=diffuse,native_game_executed=False,limitations=['Native shader clock, colour and rotation still require the user visual test in TS3','TS2 cel outline/camera-light shader is approximated with the native TS3 Plumbob material; original mesh and 3-second source cycle are preserved'])
 (OUT/'manifest.json').write_text(json.dumps(result,indent=2),encoding='utf8');print(json.dumps({k:v for k,v in result.items()if k not in('resources','source_mesh','source_cres','source_material')},indent=2))

if __name__=='__main__':main()
