"""Build original TS2 open/closed wall sign as one TS3 object with two models.
Uses local read-only TS2 resources and the verified native TS3 vertex encoder.
"""
from pathlib import Path
import sys,json,subprocess,hashlib,struct
BASE=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(BASE));sys.path.insert(0,str(BASE/'build/gmdc_source'))
from package_mod import fnv
from gmdc_tools import load_resource
from wall_profile import DONOR,PROXY,profile

def main():
    assets=BASE/'research/open_closed/assets';out=BASE/'local_ts3_open_closed';out.mkdir(exist_ok=True)
    tools=BASE/'build/object_tools';native=BASE/'research/retail_0_6/native'
    deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom']
    for name,extra in [('ObjectCatalogTool',['s3pi.CatalogResource','s3pi.ObjKeyResource']),('RestockMeshTool',['s3pi.GenericRCOLResource','s3pi.MeshChunks','s3pi.RCOLChunks'])]:
        subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/reference:System.Web.Extensions.dll','/reference:System.Core.dll','/out:'+str(tools/(name+'.exe'))]+['/reference:'+str(tools/(d+'.dll'))for d in deps+extra]+[str(BASE/'tools'/(name+'.cs'))],check=True)
    # Apply the installed CRES transform hierarchy, not guessed panel heights.
    cres=load_resource(str(next(assets.glob('E519*.bin'))),0);nodes=cres.nodes
    def translation(index):
        node=nodes[index];total=list(getattr(node,'T_loc',(0,0,0)))
        rotation=getattr(node,'T_rot',(0,0,0,1))
        if any(abs(a-b)>1e-6 for a,b in zip(rotation,(0,0,0,1))):raise ValueError('Non-identity CRES transform requires quaternion conversion')
        parent=next((p.index for p in nodes if (1,0,index)in getattr(p,'child_nodes',[])),None)
        return [a+b for a,b in zip(total,translation(parent))]if parent is not None else total
    groups=[];sources=[]
    for file,node in [('AC4F8687_1C0532FA_0B133949FF7087B7.bin',5),('AC4F8687_1C0532FA_1DC18978FFF38F8F.bin',9)]:
        path=assets/file;g=load_resource(str(path),0).nodes[0].geometry;offset=translation(node)
        sources.append(dict(file=file,sha256=hashlib.sha256(path.read_bytes()).hexdigest(),cres_node=node,translation=offset))
        for ix in g.index_groups:
            if 'shadow'in ix.name.lower():continue
            data=g.data_groups[ix.data_group_index];used=sorted(set(i for face in ix.indices for i in face));remap={v:i for i,v in enumerate(used)}
            groups.append(dict(name=ix.name,vertices=[[a+b for a,b in zip(data.vertices[i],offset)]for i in used],normals=[data.normals[i]for i in used],uv=[data.tex_coords[i]for i in used],faces=[[remap[i]for i in face]for face in ix.indices]))
    # Original TS2 wall object occupies negative Y. The generic floor-object
    # rotation (x,z,-y) placed it in positive TS3 Z, away from the wall.
    # Rotate the assembled object 180 degrees around vertical (preserves winding),
    # then attach the bracket's rear surface to the native min-Z wall plane.
    wall_profile=profile();bracket=groups[0];wall_plane=wall_profile['wall_plane_z']
    wall_shift=wall_plane-min(v[1]for v in bracket['vertices'])
    for g in groups:
        g['vertices']=[[-v[0],-v[1]-wall_shift,v[2]]for v in g['vertices']]
        g['normals']=[[-n[0],-n[1],n[2]]for n in g['normals']]
    mesh=assets/'assembled.json';mesh.write_text(json.dumps(groups),encoding='utf8')
    resources=[];models={};keys={k:fnv('Elanvr.OpenForBusiness.OpenClosedSign.'+k)for k in ['OBJD','OBJK','Name','Description']}
    def add(typ,group,instance,file):resources.append(dict(type=typ,group=group,instance=instance,file=file,sha256=hashlib.sha256((out/file).read_bytes()).hexdigest()))
    for state,lifo in [('Open','ED534136_1C0532FA_C425240AFF7BFDAE.bin'),('Closed','ED534136_1C0532FA_5E29BFEAFF27E47F.bin')]:
        texture=fnv('Elanvr.OpenForBusiness.OpenClosedSign.Texture.'+state);model=fnv('Elanvr.OpenForBusiness.OpenClosedSign.Model.'+state);models[state]=model
        raw=(assets/lifo).read_bytes();h=bytearray(128);h[:4]=b'DDS ';struct.pack_into('<7I',h,4,124,0x81007,128,128,8192,0,0);struct.pack_into('<II4s',h,76,32,4,b'DXT1');struct.pack_into('<I',h,108,0x1000)
        (out/(state+'.dds')).write_bytes(h+raw[-8192:]);add(0x00b2d882,0,texture,state+'.dds')
        for typ,group,source,ext in [(0x736884f1,0x18000001,'NativeSign.vpxy','vpxy'),(0x01661233,0x18000001,'01661233_18000001_0000000018D0EFEE.bin','modl'),(0x01d10f34,0x18000000,'01D10F34_18000000_0000000018D0EFEE.bin','mlod')]:
            file=state+'.'+ext;donor=PROXY if ext=='vpxy' else native/source;subprocess.run([str(tools/'RestockMeshTool.exe'),'convert',str(donor),str(mesh),str(out/file),f'{model:016X}',f'{texture:016X}','0','wall'],check=True);add(typ,group,model,file)
    name='ElanvrOFBOpenClosedSign'
    raw=subprocess.check_output([str(tools/'ObjectCatalogTool.exe'),'openclone',str(DONOR/'PaintingHomeSweetHome.objd'),str(DONOR/'PaintingHomeSweetHome.objk'),str(out/'OpenClosedSign'),name,f"{keys['Name']:016X}",f"{keys['Description']:016X}",f"{keys['OBJK']:016X}",f"{models['Closed']:016X}"],text=True)
    for typ,ext in [(0x319e4f1d,'objd'),(0x02dc343f,'objk')]:add(typ,0,keys[ext.upper()],'OpenClosedSign.'+ext)
    manifest=dict(name=name,keys=keys,models=models,resources=resources,catalog=json.loads(raw),mesh_sources=sources,cres_sha256=hashlib.sha256(next(assets.glob('E519*.bin')).read_bytes()).hexdigest(),wall_transform=dict(rotation_y_degrees=180,translation_z=wall_shift,wall_plane_z=wall_plane),runtime_model_type=0x01661233,provenance='Original TS2 EP3 wall sign assembled with original CRES transforms, rotated to the native TS3 min-Z wall edge and attached by its bracket. Original open/closed DXT1 pixels. Native TS3 rig and packed geometry layout. No native objects overridden.',dynamic_shadows=False)
    manifest['wall_profile']=wall_profile
    (out/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8');print(json.dumps(dict(models=models,resources=len(resources),price=manifest['catalog']['price'])))
if __name__=='__main__':main()
