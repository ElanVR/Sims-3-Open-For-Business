"""Selective original TS2 register and animation accessories, including skin/rig.

Private TS3 resource IDs. Original joint palettes and inverse bind transforms
are preserved; unlike the sign converter these meshes are not rigidly bound.
"""
import io,json,struct,subprocess,hashlib,sys
from pathlib import Path
import numpy as np
from animation_retarget import BASE,rotate,multiply,inverse,unit,euler,Skeleton,COORDINATES
from s3py.animation.rig import SkeletonRig,Bone
from s3py.helpers import FNV32
from gmdc_tools import load_resource
sys.path.insert(0,str(BASE))
from package_mod import fnv
from dbpf import read_index,read_resource

A=BASE/'research/register_port'
OUT=BASE/'local_ts3_trade_objects'
D=euler([-90,0,0])

def axes(label):
    # TS2 register local front is opposite the native TS3 counter front.
    # Match the same world axes used for the Sim clips, including yaw.
    return COORDINATES if label=='Register'else D

def original(name):
    entries=json.loads((A/'assets.json').read_text())
    candidates=[e for e in entries if e['name'].lower()==name.lower()]
    if not candidates:raise ValueError('Missing original asset: '+name)
    return A/candidates[-1]['file']

def skeleton(cres):
    r=load_resource(str(cres),0)
    nodes={n.index:n for n in r.nodes if hasattr(n,'T_loc')}
    names={i:n.obj_string or 'OFBNode'+str(i) for i,n in nodes.items()}
    bones={};indices={}
    for i,n in nodes.items():
        parent=next((p.index for p in r.nodes if (1,0,i)in getattr(p,'child_nodes',[])),None)
        bones[names[i]]=dict(p=np.array(n.T_loc),q=unit(np.array(n.T_rot)),parent=names.get(parent))
        if n.T_bone_index is not None:indices[n.T_bone_index]=names[i]
    return Skeleton(bones),indices

def dds(width,height,mips,fmt):
    fourcc,block={4:(b'DXT1',8),5:(b'DXT3',16),6:(b'DXT5',16)}[fmt]
    for i,data in enumerate(mips):
        w,h=max(1,width>>i),max(1,height>>i)
        if len(data)!=max(1,(w+3)//4)*max(1,(h+3)//4)*block:raise ValueError('Original mip dimensions/format mismatch')
    header=bytearray(128);header[:4]=b'DDS ';struct.pack_into('<7I',header,4,124,0xa1007,height,width,len(mips[0]),0,len(mips))
    struct.pack_into('<II4s',header,76,32,4,fourcc);struct.pack_into('<I',header,108,0x401008)
    return header+b''.join(mips)

def texture(txtr):
    raw=original(txtr).read_bytes()
    marker=b'\x0bcSGResource\0\0\0\0\x02\0\0\0';p=raw.index(marker)+len(marker);p+=1+raw[p]
    w,h,fmt,levels=struct.unpack_from('<4I',raw,p);p+=16
    if fmt not in (4,5,6):raise ValueError('Unsupported original compressed TXTR format')
    p+=4;frames=struct.unpack_from('<I',raw,p)[0];p+=4
    if frames!=1:raise ValueError('Multi-frame texture needs explicit selection')
    p+=4;name_len=raw[p];p+=1+name_len;n=struct.unpack_from('<I',raw,p)[0];p+=4;mips=[]
    if n!=levels:raise ValueError('Original mip count mismatch')
    for i in range(n):
        external=raw[p];p+=1
        if external:
            size=raw[p];p+=1;name=raw[p:p+size].decode('ascii');p+=size
            lifo=original(name).read_bytes();q=lifo.index(marker)+len(marker);q+=1+lifo[q]
            lw,lh,z,length=struct.unpack_from('<4I',lifo,q);q+=16
            if (lw,lh)!=(max(1,w>>(n-i-1)),max(1,h>>(n-i-1))) or q+length!=len(lifo):raise ValueError('LIFO header mismatch')
            data=lifo[q:]
        else:
            length=struct.unpack_from('<I',raw,p)[0];p+=4;data=raw[p:p+length];p+=length
        mips.append(data)
    return dds(w,h,list(reversed(mips)),fmt)

def register_atlas(data):
    """Bake original TS2 tile addressing into a bounded TS3 texture atlas.

    Original register UVs cross negative and >1 tiles. The old offline preview
    applied modulo, concealing the runtime sampler difference. A 4x2 repeat of
    the original DXT1 blocks, paired with (u+1)/4,(v+1)/2, keeps every triangle's
    interpolation and all original texels without signed/out-of-range UVs.
    Small mip blocks repeat their valid 1x1/2x2 indices, not their padded pixels.
    """
    height,width=struct.unpack_from('<II',data,12)
    count=struct.unpack_from('<I',data,28)[0]
    if data[84:88]!=b'DXT1' or (width,height)!=(256,256) or count!=9:raise ValueError('Unexpected original register atlas format')
    source=[];p=128
    for level in range(count):
        w,h=max(1,width>>level),max(1,height>>level);n=max(1,(w+3)//4)*max(1,(h+3)//4)*8
        source.append((w,h,data[p:p+n]));p+=n
    if p!=len(data):raise ValueError('Register DDS mip length mismatch')
    mips=[]
    for level in range(11):
        w,h=max(1,1024>>level),max(1,512>>level);sw,sh,raw=source[min(level,count-1)]
        blocks=np.frombuffer(raw,dtype=np.uint8).reshape(max(1,(sh+3)//4),max(1,(sw+3)//4),8)
        if sw<4 or sh<4:
            # Endpoints remain byte-for-byte original. Reuse only valid texels
            # from the cropped TS2 mip when building the final physical block.
            original_indices=int.from_bytes(raw[4:8],'little');indices=0
            for y in range(4):
                for x in range(4):indices|=((original_indices>>(2*((y%sh)*4+x%sw)))&3)<<(2*(y*4+x))
            blocks=blocks.copy();blocks[0,0,4:]=list(indices.to_bytes(4,'little'))
        rows,cols=max(1,(h+3)//4),max(1,(w+3)//4)
        repeated=np.empty((rows,cols,8),dtype=np.uint8)
        for y in range(rows):
            for x in range(cols):repeated[y,x]=blocks[y%blocks.shape[0],x%blocks.shape[1]]
        mips.append(repeated.tobytes())
    return dds(1024,512,mips,4)

def compile_tools():
    t=BASE/'build/object_tools';deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom']
    for name,extra in [('RestockMeshTool',['s3pi.GenericRCOLResource','s3pi.MeshChunks','s3pi.RCOLChunks']),('ObjectCatalogTool',['s3pi.CatalogResource','s3pi.ObjKeyResource'])]:
        subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/reference:System.Web.Extensions.dll','/reference:System.Core.dll','/out:'+str(t/(name+'.exe'))]+['/reference:'+str(t/(x+'.dll'))for x in deps+extra]+[str(BASE/'tools'/(name+'.cs'))],check=True)

def native_register_proxy():
    out=A/'NativeRegister.vpxy'
    if not out.exists():
        p=Path('D:/The Sims 3 Ultimate Collection/The Sims 3 World Adventures/GameData/Shared/Packages/FullBuildep1.package')
        e=next(e for e in read_index(p)if e[:3]==(0x736884f1,0x08000001,0x08e2a6d2));out.write_bytes(read_resource(p,e))
    return out

def register_registration():
    """Place the TS2 scene against the native counter's cashier route.

    Native registers occupy ContainmentSlotCenterBase, not the counter origin.
    The TS2 object's north route is the cashier's actor origin. Aligning these
    two routes preserves the original finger/keypad and drawer distance; merely
    centering the model over the containment slot shortens that distance.
    """
    from native_animation_slots import read_slots,slot_local
    package=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages/DeltaBuild0.package')
    entry=next(e for e in read_index(package)if e[:3]==(0xd3044521,0,0x387570fd2b4bb834))
    raw=read_resource(package,entry);slots=read_slots(raw)
    cashier=slot_local(next(s for s in slots if s['kind']=='route'and s['name']==FNV32.hash('RoutingSlotBase')))[0]
    center=slot_local(next(s for s in slots if s['kind']=='container'and s['name']==FNV32.hash('ContainmentSlotCenterBase')))[0]
    skel,_=skeleton(original('cashRegister_cres'));world=skel.world(skel.bind())
    source_cashier=rotate(axes('Register'),world['route_cashregister_0_n'][0])
    source_customer=rotate(axes('Register'),world['route_cashregister_0_s'][0])
    # Only adapt horizontal placement. The original register's local zero is
    # already its counter surface; native containment supplies the 1m height.
    delta=cashier-center-source_cashier;delta[1]=0.
    return delta,dict(native_counter_slots=dict(package=str(package),resource=[entry[0],entry[1],entry[2]],sha256=hashlib.sha256(raw).hexdigest(),cashier=list(cashier),containment_center=list(center)),source_cashier_route=list(source_cashier),source_customer_route=list(source_customer),scene_offset_from_containment=list(delta),offset_driver='transformBone',scene_root_above_counter=list(center+delta),original_actor_spacing_m=float(np.linalg.norm((source_cashier-source_customer)[[0,2]])))

def build_one(label,cres_name,gmdc_name,texture_data,register=False):
    source=original(cres_name);skel,indices=skeleton(source);world=skel.world(skel.bind());axis=axes(label)
    rig=SkeletonRig();native=BASE/'research/retail_0_6/native'
    rig.read(io.BytesIO((native/'NativeSign.rig').read_bytes()));rig.name='OFB'+label
    # The original native sign bones have the same non-mirrored policy as
    # animated TS3 dishwasher, litter-box and pencil rigs. Newly constructed
    # s3py Bone objects default to flags=0/opposite=-1; leaving those defaults
    # loses the native translation/rotation bone policy on every ported track.
    native_flags=rig.bones[0].flags
    if native_flags!=0x23:raise ValueError('Unexpected native object bone policy')
    placement=np.zeros(3);registration=None
    if register:
        placement,registration=register_registration()
        transform=next(b for b in rig.bones if b.name=='transformBone')
        transform.position=list(placement)
    # This native ancestor is deliberately absent from the original object
    # animation tracks. Moving OFB_attachment itself would be overwritten when
    # the drawer clip starts and would make the register jump back to center.
    attachment=Bone(rig);attachment.name='OFB_attachment';attachment.parent=transform if register else rig.bones[0];attachment.flags=native_flags;rig.bones.append(attachment);attachment.opposite=attachment
    byname={}
    for name in skel.names:
        src=skel.bones[name];b=Bone(rig);b.name=name;b.position=list(rotate(axis,src['p']));b.orientation=list(unit(multiply(multiply(axis,src['q']),inverse(axis))))
        b.parent=byname.get(src['parent'],attachment);b.flags=native_flags;rig.bones.append(b);b.opposite=b;byname[name]=b
    key=fnv('Elanvr.OpenForBusiness.TradeObject.'+label+'.Model');texture=fnv('Elanvr.OpenForBusiness.TradeObject.'+label+'.Texture')
    palette=sorted(indices);palette_index={v:i for i,v in enumerate(palette)};skin=[]
    for index in palette:
        name=indices[index];p,q=world[name];q=unit(multiply(multiply(axis,q),inverse(axis)));p=rotate(axis,p)+placement;iq=inverse(q)
        columns=[rotate(iq,np.eye(3)[i])for i in range(3)];translation=-rotate(iq,p)
        skin.append(dict(name=name,hash=FNV32.hash(name),inverse=[float(x)for v in columns+[translation]for x in v]))
    gmdc=original(gmdc_name);g=load_resource(str(gmdc),0).nodes[0].geometry;groups=[]
    for ix in g.index_groups:
        if 'shadow'in ix.name.lower()or'null'in ix.name.lower():continue
        d=g.data_groups[ix.data_group_index];used=sorted({i for f in ix.indices for i in f});remap={i:j for j,i in enumerate(used)}
        joints=[];weights=[]
        for i in used:
            js=d.bones[i]if d.bones else (0,);ws=list(d.weights[i])if d.weights else [1.]
            js=[j for j in js if j!=255]
            if len(ws)<len(js):ws.append(1.-sum(ws))
            ws=ws[:len(js)];total=sum(ws);ws=[w/total for w in ws]
            joints.append([palette_index[ix.bones[j]]for j in js]if ix.bones else [palette_index[next(k for k,v in indices.items()if v=="root_rot")]]);weights.append(ws if ix.bones else [1.])
        uv=[list(d.tex_coords[i])for i in used]
        group=dict(name=ix.name,vertices=[list(d.vertices[i])for i in used],normals=[list(d.normals[i])for i in used],uv=uv,faces=[[remap[i]for i in f]for f in ix.indices],joints=joints,weights=weights)
        if register:
            group['source_vertices']=group['vertices']
            original_axis_offset=rotate(inverse(axis),placement)
            group['vertices']=[list(np.array(v)+original_axis_offset)for v in group['vertices']]
            group['source_uv']=uv;group['uv']=[[(u+1)/4,(v+1)/2]for u,v in uv]
            if not all(0<=c<=1 for pair in group['uv']for c in pair):raise ValueError('Register UV leaves baked atlas')
        groups.append(group)
    (OUT/(label+'.json')).write_text(json.dumps(groups));(OUT/(label+'.skin.json')).write_text(json.dumps(skin))
    stream=io.BytesIO();rig.write(stream);(OUT/(label+'.rig')).write_bytes(stream.getvalue());(OUT/(label+'.dds')).write_bytes(texture_data)
    resources=[]
    def add(t,g,i,f):resources.append(dict(type=t,group=g,instance=i,file=f,sha256=hashlib.sha256((OUT/f).read_bytes()).hexdigest()))
    add(0x8eaf13de,0,key,label+'.rig');add(0x00b2d882,0,texture,label+'.dds')
    for t,g,f,ext in [(0x736884f1,0x18000001,native_register_proxy()if register else native/'NativeSign.vpxy','vpxy'),(0x01661233,0x18000001,native/'01661233_18000001_0000000018D0EFEE.bin','modl'),(0x01d10f34,0x18000000,native/'01D10F34_18000000_0000000018D0EFEE.bin','mlod')]:
        target=label+'.'+ext;subprocess.run([str(BASE/'build/object_tools/RestockMeshTool.exe'),'convert',str(f),str(OUT/(label+'.json')),str(OUT/target),f'{key:016X}',f'{texture:016X}','0','animated-register'if register else'animated',str(OUT/(label+'.skin.json'))],check=True);add(t,g,key,target)
    record=dict(label=label,model=key,texture=texture,axes_rotation=list(axis),bones=[b.name for b in rig.bones],bone_policy=dict(flags=native_flags,opposite='own index',reference='native non-mirrored TS3 object bones'),palette=skin,source_cres=str(source),source_cres_sha256=hashlib.sha256(source.read_bytes()).hexdigest(),source_gmdc_sha256=hashlib.sha256(gmdc.read_bytes()).hexdigest(),resources=resources)
    if label in ('Clipboard','Register'):
        material_names=('cashregister_colors_txmt',)if register else('accessoryclipboard_surface_txmt','accessoryclipboard_metal_txmt')
        record['source_materials']={name:dict(file=original(name).name,sha256=hashlib.sha256(original(name).read_bytes()).hexdigest(),properties=dict(load_resource(str(original(name)),0).nodes[0].Mat_properties))for name in material_names}
    if register:
        record['texture_addressing']=dict(original='tile',baked_tiles=[4,2],original_dimensions=[256,256],dimensions=[1024,512],uv_offset=[1,1],uv_divisor=[4,2],base_blocks_preserved=True,small_mip_indices_tiled=True)
        record['registration']=registration
    if not register:
        name='ElanvrOFBProp'+label;keys={s:fnv('Elanvr.OpenForBusiness.TradeObject.'+label+'.'+s)for s in ('OBJD','OBJK')}
        subprocess.run([str(BASE/'build/object_tools/ObjectCatalogTool.exe'),'bagclone',str(native/'NativeSign.objd'),str(native/'NativeSign.objk'),str(OUT/label),name,f'{fnv("Elanvr.OpenForBusiness.CustomerBag.Name"):016X}',f'{fnv("Elanvr.OpenForBusiness.CustomerBag.Description"):016X}',f'{keys["OBJK"]:016X}',f'{key:016X}','Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp'],check=True,stdout=subprocess.DEVNULL)
        for t,ext in [(0x319e4f1d,'objd'),(0x02dc343f,'objk')]:add(t,0,keys[ext.upper()],label+'.'+ext)
        record.update(name=name,keys=keys)
    return record

def main():
    OUT.mkdir(exist_ok=True);compile_tools()
    register=build_one('Register','cashRegister_cres','cashRegister_tslocator_gmdc',register_atlas(texture('cashregister-colors_txtr')),True)
    clipboard=build_one('Clipboard','accessoryClipBoard_cres','accessoryClipBoard_tslocator_gmdc',texture('accessoryclipboard-surface_txtr'))
    cash=build_one('Cash','cashRegisterBills_cres','cashRegisterBills_tslocator_gmdc',texture('cashregistercash-bill_txtr'))
    objects=[register,clipboard,cash]
    pen=build_one('Pen','accessoryPen_cres','accessoryPen_root_rot_gmdc',texture('accessorypen_txtr'));objects.append(pen)
    manifest=dict(objects=objects,resources=[r for o in objects for r in o['resources']],in_game_tested=False,provenance='Original local TS2 register, cash, clipboard and pen; original CRES hierarchy, weighted GMDC palette and inverse bind transforms, converted axes. Private IDs; original TS3 register routing proxy preserved.')
    (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2));print('Trade objects:',len(manifest['resources']))

if __name__=='__main__':main()
