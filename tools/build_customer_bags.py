"""Private TS3 objects from the locally installed original OFB shopping bag meshes."""
from pathlib import Path
import json,sys,struct,hashlib,subprocess
B=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(B),str(B/'build/gmdc_source')]
from package_mod import fnv
from gmdc_tools import load_resource
from animation_retarget import rotate,inverse
import numpy as np

def main():
 out=B/'local_ts3_customer_bags';out.mkdir(exist_ok=True)
 source=B/'research/customer_audit/bag_assets';native=B/'research/retail_0_6/native';tools=B/'build/object_tools'
 refs=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.CatalogResource','s3pi.ObjKeyResource']
 subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/reference:System.Web.Extensions.dll','/reference:System.Core.dll','/out:'+str(tools/'ObjectCatalogTool.exe')]+['/reference:'+str(tools/(r+'.dll'))for r in refs]+[str(B/'tools/ObjectCatalogTool.cs')],check=True)
 resources=[];objects=[]
 def add(t,g,i,f):resources.append(dict(type=t,group=g,instance=i,file=f,sha256=hashlib.sha256((out/f).read_bytes()).hexdigest()))
 for grade,lifo in [('Cheap','1DEDE446FFF3D501'),('Medium','2AE85117FF26C614'),('Expensive','4756D153FF1AFFA9')]:
  texture=fnv('Elanvr.OpenForBusiness.CustomerBag.'+grade+'.Texture')
  raw=(source/('ED534136_1C0532FA_'+lifo+'.bin')).read_bytes()
  h=bytearray(128);h[:4]=b'DDS ';struct.pack_into('<7I',h,4,124,0x81007,128,128,8192,0,0);struct.pack_into('<II4s',h,76,32,4,b'DXT1');struct.pack_into('<I',h,108,0x1000)
  (out/(grade+'.dds')).write_bytes(h+raw[-8192:]);add(0x00b2d882,0,texture,grade+'.dds')
  for variant,key in [('Carry','9716CEC5FFBB3655'),('Pile','5E5F991BFF225952')]:
   geo=load_resource(str(source/('AC4F8687_1C0532FA_'+key+'.bin')),0).nodes[0].geometry;groups=[]
   for ix in geo.index_groups:
    if 'shadow'in ix.name.lower() or 'null'in ix.name.lower():continue
    dg=geo.data_groups[ix.data_group_index];used=sorted(set(v for face in ix.indices for v in face));remap={old:new for new,old in enumerate(used)}
    groups.append(dict(name=ix.name,vertices=[list(dg.vertices[v])for v in used],normals=[list(dg.normals[v])for v in used],uv=[list(dg.tex_coords[v])for v in used],faces=[[remap[v]for v in face]for face in ix.indices]))
   if not groups:raise ValueError('No visible bag geometry')
   # Reconstruct original accessory/grip transform in the converted hand's
   # coordinates. Rebuild from original GMDC every time, never transform twice.
   if variant=='Carry':
    transform=json.loads((B/'local_ts3_animations/bag_hand_transform.json').read_text())
    q=np.array(transform['rotation']);p=np.array(transform['position']);d=np.array(transform['mesh_axes_rotation'])
    for group in groups:
     group['vertices']=[list(rotate(inverse(d),rotate(q,rotate(d,v))+p))for v in group['vertices']]
     group['normals']=[list(rotate(inverse(d),rotate(q,rotate(d,v))))for v in group['normals']]
   mesh=out/(variant+'.json');mesh.write_text(json.dumps(groups))
   asset=variant+grade;name='ElanvrOFBCustomerBag'+asset;keys={k:fnv('Elanvr.OpenForBusiness.CustomerBag.'+asset+'.'+k)for k in ['OBJD','OBJK','Model']}
   for t,g,src,ext in [(0x736884f1,0x18000001,'NativeSign.vpxy','vpxy'),(0x01661233,0x18000001,'01661233_18000001_0000000018D0EFEE.bin','modl'),(0x01d10f34,0x18000000,'01D10F34_18000000_0000000018D0EFEE.bin','mlod')]:
    f=asset+'.'+ext;subprocess.run([str(tools/'RestockMeshTool.exe'),'convert',str(native/src),str(mesh),str(out/f),f"{keys['Model']:016X}",f'{texture:016X}','0'],check=True);add(t,g,keys['Model'],f)
   subprocess.run([str(tools/'ObjectCatalogTool.exe'),'bagclone',str(native/'NativeSign.objd'),str(native/'NativeSign.objk'),str(out/asset),name,f"{fnv('Elanvr.OpenForBusiness.CustomerBag.Name'):016X}",f"{fnv('Elanvr.OpenForBusiness.CustomerBag.Description'):016X}",f"{keys['OBJK']:016X}",f"{keys['Model']:016X}"],check=True,stdout=subprocess.DEVNULL)
   for t,ext in [(0x319e4f1d,'objd'),(0x02dc343f,'objk')]:add(t,0,keys[ext.upper()],asset+'.'+ext)
   objects.append(dict(name=name,keys=keys,variant=variant,grade=grade))
 (out/'manifest.json').write_text(json.dumps(dict(objects=objects,resources=resources,provenance='Original local TS2 OFB cheap, medium and expensive shopping bag materials and two meshes. Carry mesh aligned to the converted original TS2 hand/grip pose; Pile unchanged. Private IDs.'),indent=2))
 models=['// Generated private model IDs; do not depend on user catalog instance names.', 'namespace Elanvr.OpenForBusiness { public static class CustomerBagModels { public static readonly ulong[] Carry={'+','.join(str(o['keys']['Model'])+'UL'for o in objects if o['variant']=='Carry')+'}; public static readonly ulong[] Pile={'+','.join(str(o['keys']['Model'])+'UL'for o in objects if o['variant']=='Pile')+'}; }}']
 (B/'src/CustomerBagModels.cs').write_text('\n'.join(models)+'\n')
 print('Customer bags:',len(resources),'resources')
if __name__=='__main__':main()
