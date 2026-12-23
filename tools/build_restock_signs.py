"""Convert the user's TS2 GMDC/LIFO artwork to private TS3 object resources.
Build-only s3pi dependencies are not included in the game package.
"""
from pathlib import Path
import json,subprocess,struct,sys,hashlib
BASE=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(BASE))
from package_mod import fnv
from wall_profile import DONOR,PROXY,profile

def main():
    tools=BASE/'build/object_tools';out=BASE/'local_ts3_restock_signs';out.mkdir(exist_ok=True)
    native=BASE/'research/retail_0_6/native';assets=BASE/'research/retail_0_6/assets'
    dependencies=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom']
    for name,extra in [('ObjectCatalogTool',['s3pi.CatalogResource','s3pi.ObjKeyResource']),('RestockMeshTool',['s3pi.GenericRCOLResource','s3pi.MeshChunks','s3pi.RCOLChunks'])]:
        subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/debug+','/reference:System.Web.Extensions.dll','/reference:System.Core.dll','/out:'+str(tools/(name+'.exe'))]+['/reference:'+str(tools/(d+'.dll'))for d in dependencies+extra]+[str(BASE/'tools'/(name+'.cs'))],check=True)
    resources=[];objects=[]
    def add(typ,group,instance,file):
        resources.append(dict(type=typ,group=group,instance=instance,file=file,sha256=hashlib.sha256((out/file).read_bytes()).hexdigest()))
    texture=fnv('Elanvr.OpenForBusiness.RestockSign.Texture')
    raw=(assets/'ED534136_1C0532FA_5ADE4990FF193DB9.bin').read_bytes();h=bytearray(128);h[:4]=b'DDS ';struct.pack_into('<7I',h,4,124,0x81007,128,256,16384,0,0);struct.pack_into('<II4s',h,76,32,4,b'DXT1');struct.pack_into('<I',h,108,0x1000)
    (out/'RestockSign.dds').write_bytes(h+raw[-16384:]);add(0x00b2d882,0,texture,'RestockSign.dds')
    index=json.loads((assets/'index.json').read_text())
    for variant in ['Floor','Shelf','Wall','Ceiling','Counter']:
        original=next(e for e in index if e['key'].startswith('AC4F8687')and any(('signOutOfStock'+variant+'_root_rot_gmdc').lower()in s.lower()for s in e['strings']))
        mesh=assets/(original['key']+'.json')
        if variant=='Wall':
            wall_profile=profile();groups=json.loads(mesh.read_text());shift=wall_profile['wall_plane_z']-min(v[1]for g in groups if 'shadow'not in g['name'].lower() for v in g['vertices'])
            for g in groups:
                g['vertices']=[[-v[0],-v[1]-shift,v[2]]for v in g['vertices']]
                g['normals']=[[-n[0],-n[1],n[2]]for n in g['normals']]
            mesh=out/'Wall.assembled.json';mesh.write_text(json.dumps(groups))
        name='ElanvrOFBRestock'+variant
        keys={k:fnv('Elanvr.OpenForBusiness.RestockSign.'+variant+'.'+k)for k in ['OBJD','OBJK','Model']}
        for typ,group,source,ext in [(0x736884f1,0x18000001,'NativeSign.vpxy','vpxy'),(0x01661233,0x18000001,'01661233_18000001_0000000018D0EFEE.bin','modl'),(0x01d10f34,0x18000000,'01D10F34_18000000_0000000018D0EFEE.bin','mlod')]:
            file=variant+'.'+ext
            donor=PROXY if variant=='Wall'and ext=='vpxy'else native/source
            subprocess.run([str(tools/'RestockMeshTool.exe'),'convert',str(donor),str(mesh),str(out/file),f"{keys['Model']:016X}",f'{texture:016X}',str(-.975 if variant=='Counter'else 0)]+(['wall']if variant=='Wall'else []),check=True)
            add(typ,group,keys['Model'],file)
        catalog_donor=DONOR/'PaintingHomeSweetHome'if variant=='Wall'else native/'NativeSign'
        raw=subprocess.check_output([str(tools/'ObjectCatalogTool.exe'),'signclone',str(catalog_donor.with_suffix('.objd')),str(catalog_donor.with_suffix('.objk')),str(out/variant),name,f"{fnv('Elanvr.OpenForBusiness.RestockSign.Name'):016X}",f"{fnv('Elanvr.OpenForBusiness.RestockSign.Description'):016X}",f"{keys['OBJK']:016X}",f"{keys['Model']:016X}"],text=True)
        for typ,ext in [(0x319e4f1d,'objd'),(0x02dc343f,'objk')]:add(typ,0,keys[ext.upper()],variant+'.'+ext)
        objects.append(dict(variant=variant,name=name,keys=keys,source=original,catalog=json.loads(raw),wall_transform=dict(rotation_y_degrees=180,translation_z=shift,wall_plane_z=wall_profile['wall_plane_z'],wall_profile=wall_profile)if variant=='Wall'else None))
    result=dict(objects=objects,resources=resources,provenance='Original meshes and DXT1 texture extracted read-only from the local TS2 EP3 installation. TS3 coordinate conversion (x,z,-y); TS2 shadow quads omitted, native donor drop-shadow draw group disabled while preserving its index; donor dynamic-shadow caster flag removed. Native TS3 object rig/footprint reused; no native objects overridden.',dynamic_shadows=False,geometry_encoding='Native TS3 packed 28-byte vertices; version-2 delta-coded indices; original native transformBone palette and SKIN; tangents and untyped VBSI (0,0,0); TS2 visible subsets merged into the single native Phong group, preserving native group names/order and private material identifiers')
    (out/'manifest.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf8');print('Built',len(resources),'private resources for',len(objects),'original TS2 sign variants.')
if __name__=='__main__':main()
