"""Convert original TS2 employee sphere, retaining historical exports untouched."""
from pathlib import Path
import sys,json,hashlib,struct,subprocess,io,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools'),str(B/'build/gmdc_source')]
from package_mod import fnv
from gmdc_tools import load_resource
from ts2_reader import Package
O=Path('D:/TS3_Modding_Build/OFB/service_staff_0_31_0');A=O/'assets';N=B/'research/retail_0_6/native';T=B/'build/object_tools'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def run(args):subprocess.run([str(x)for x in args],check=True,stdout=subprocess.DEVNULL)
def main():
 A.mkdir(exist_ok=True);resources=[]
 for dependency in T.glob("*.dll"):shutil.copy2(dependency,A/dependency.name)
 def add(t,g,i,p):resources.append(dict(type=t,group=g,instance=i,file=p.relative_to(O).as_posix(),sha256=sha(p)))
 source=next(r for r in json.loads((B/'research/commercial_objects/scene_names.json').read_text(encoding='utf8'))if r['name']=='plumbobEmployee_tslocator_gmdc');p=Package(Path(source['package']));e=next(e for e in p.entries if e[:3]==tuple(source['tgi']));mesh=O/'research/plumbobEmployee_tslocator_gmdc';mesh.write_bytes(p.read(e))
 geo=load_resource(str(mesh),0).nodes[0].geometry;groups=[]
 for ix in geo.index_groups:
  d=geo.data_groups[ix.data_group_index];used=sorted({i for f in ix.indices for i in f});remap={i:n for n,i in enumerate(used)}
  groups.append(dict(name=ix.name,vertices=[[float(v[0]),float(v[1]),float(v[2])-1.5]for v in(d.vertices[i]for i in used)],normals=[list(d.normals[i])for i in used],uv=[list(d.tex_coords[i])if d.tex_coords else[0,0]for i in used],faces=[[remap[i]for i in f]for f in ix.indices],joints=[[0]for _ in used],weights=[[1]for _ in used]))
 (A/'Sphere.json').write_text(json.dumps(groups),encoding='utf8')
 from animation_retarget import SkeletonRig
 from s3py.helpers import FNV32
 rig=SkeletonRig();rig.read(io.BytesIO((N/'NativeSign.rig').read_bytes()));root=next(b for b in rig.bones if b.name=='transformBone')
 (A/'Sphere.skin.json').write_text(json.dumps([dict(name=root.name,hash=FNV32.hash(root.name),inverse=[1,0,0,0,1,0,0,0,1,0,0,0])]))
 evidence=json.loads((B/'research/customer_indicator/native_plumbbob/rotation_evidence.json').read_text(encoding='utf8'));native=B/evidence['native_material']['file'];assert sha(native)==evidence['native_material']['sha256']
 csc='C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe'
 sourcecode=(B/'tools/GlyphObjectTool.cs').read_text(encoding='utf8').replace('Sims3.Gameplay.Objects.ElanvrBusiness.PurchaseInterestGlyph','Sims3.Gameplay.Objects.ElanvrBusiness.EmployeeStatusSphere');cs=O/'research/SphereObjectTool.cs';cs.write_text(sourcecode,encoding='utf8')
 run([csc,'/nologo','/out:'+str(A/'SphereObjectTool.exe')]+['/reference:'+str(T/(n+'.dll'))for n in['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.CatalogResource','s3pi.ObjKeyResource']]+[cs])
 models=[];colors=[0x66e644,0xf3df42,0xff9438,0xee4444]
 for index,color in enumerate(colors):
  model=fnv('Elanvr.OpenForBusiness.EmployeeStatus.Model.'+str(index));models.append(model);prefix=A/('Sphere'+str(index));rigpath=prefix.with_suffix('.rig');rigpath.write_bytes((N/'NativeSign.rig').read_bytes());add(0x8eaf13de,0,model,rigpath)
  for t,g,src,ext in[(0x736884f1,0x18000001,'NativeSign.vpxy','vpxy'),(0x01661233,0x18000001,'01661233_18000001_0000000018D0EFEE.bin','modl'),(0x01d10f34,0x18000000,'01D10F34_18000000_0000000018D0EFEE.bin','mlod')]:
   dest=prefix.with_suffix('.'+ext);run([T/'RestockMeshTool.exe','convert',N/src,A/'Sphere.json',dest,f'{model:016X}','0','0','animated',A/'Sphere.skin.json'])
   if ext!='vpxy':run([T/'GlyphMaterialTool.exe',dest,native,'3']+[str(((color>>shift)&255)/255*4)for shift in[16,8,0]])
   add(t,g,model,dest)
 keys={k:fnv('Elanvr.OpenForBusiness.EmployeeStatus.'+k)for k in['OBJD','OBJK']};prefix=A/'Sphere';name='ElanvrOFBEmployeeStatus'
 run([T/'ObjectCatalogTool.exe','bagclone',N/'NativeSign.objd',N/'NativeSign.objk',prefix,name,f'{fnv("Elanvr.OpenForBusiness.CustomerBag.Name"):016X}',f'{fnv("Elanvr.OpenForBusiness.CustomerBag.Description"):016X}',f'{keys["OBJK"]:016X}',f'{models[0]:016X}','Sims3.Gameplay.Objects.ElanvrBusiness.EmployeeStatusSphere'])
 run([A/'SphereObjectTool.exe',prefix.with_suffix('.objd'),prefix.with_suffix('.objk')])
 for t,k,ext in[(0x319e4f1d,'OBJD','objd'),(0x02dc343f,'OBJK','objk')]:add(t,0,keys[k],prefix.with_suffix('.'+ext))
 ng=A/'Sphere.ngmp';ng.write_bytes(struct.pack('<IIQQ',1,1,fnv(name),keys['OBJD']));add(0xf3a38370,0,fnv('Elanvr.OpenForBusiness.EmployeeStatus.Products'),ng)
 result=dict(resources=resources,models=models,colors=colors,source=source,source_sha256=sha(mesh),triangles=sum(len(g['faces'])for g in groups),native_game_tested=False)
 (O/'sphere_manifest.json').write_text(json.dumps(result,indent=2),encoding='utf8');print(json.dumps(dict(resources=len(resources),models=models,triangles=result['triangles'])))
if __name__=='__main__':main()
