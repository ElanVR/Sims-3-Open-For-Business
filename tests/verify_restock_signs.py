"""Re-read actual packaged objects and converted vertex/index buffers."""
from pathlib import Path
import argparse,hashlib,json,subprocess,sys,struct,math,io,base64
from PIL import Image
BASE=Path(__file__).resolve().parents[1];sys.path.insert(0,str(BASE/'tools'))
from dbpf import read_index,read_resource

def chunk_from_model(packed_model,ref):
    version,public,unused,refs,chunk_count=struct.unpack_from('<5I',packed_model);index_start=20+16*(refs+chunk_count)
    idx=(ref&0x0fffffff)-1+(public if ref>>28==1 else 0);pos,length=struct.unpack_from('<II',packed_model,index_start+8*idx)
    return packed_model[pos:pos+length]

def rig_bones(raw):
    major,minor,count=struct.unpack_from('<III',raw);assert major in(3,4);offset=12;bones={}
    for _ in range(count):
        transform=struct.unpack_from('<10f',raw,offset);offset+=40
        length=struct.unpack_from('<I',raw,offset)[0];offset+=4;name=raw[offset:offset+length].decode('ascii');offset+=length
        mirror,parent,hash,flags=struct.unpack_from('<iiII',raw,offset);offset+=16;bones[hash]=dict(name=name,transform=transform,parent=parent)
    return bones

def merged_source(groups):
    combined=dict(name='surface',vertices=[],normals=[],uv=[],faces=[])
    for g in groups:
        offset=len(combined['vertices'])
        for field in ('vertices','normals','uv'):combined[field].extend(g[field])
        combined['faces'].extend([[i+offset for i in face]for face in g['faces']])
    return combined

def main():
    parser=argparse.ArgumentParser();parser.add_argument('release',type=Path);parser.add_argument('--game-root',type=Path,required=True);args=parser.parse_args()
    manifest=json.loads((args.release/'manifest.json').read_text(encoding='utf8'));signs=manifest['restock_signs'];pak=args.release/manifest['package'];entries={e[:3]:e for e in read_index(pak)};temp=BASE/'build/verify_signs';temp.mkdir(exist_ok=True);checks=[]
    def check(ok,label):
        if not ok:raise AssertionError(label)
        checks.append(label)
    mesh_tool=BASE/'build/object_tools/RestockMeshTool.exe';catalog=BASE/'build/object_tools/ObjectCatalogTool.exe';wanted=set();local_keys=set(entries);embedded=set();draw_bones=set()
    native_dir=BASE/'research/retail_0_6/native';native_geometry={};native_models={};native_order={}
    for ext,file in [('modl','01661233_18000001_0000000018D0EFEE.bin'),('mlod','01D10F34_18000000_0000000018D0EFEE.bin')]:
        native_geometry[ext]=json.loads(subprocess.check_output([str(mesh_tool),'geometry',str(native_dir/file)],text=True))[0]
        native_models[ext]=(native_dir/file).read_bytes()
        native_order[ext]=next(c['meshes']for c in json.loads(subprocess.check_output([str(mesh_tool),'inspect',str(native_dir/file)],text=True))['chunks']if c['tag']=='MLOD')
    for entry in signs['resources']:
        key=(entry['type'],entry['group'],entry['instance']);raw=read_resource(pak,entries[key]);check(hashlib.sha256(raw).hexdigest()==entry['sha256'],'packaged '+entry['file']);path=temp/entry['file'];path.write_bytes(raw)
        if entry['type']==0x00b2d882:
            im=Image.open(io.BytesIO(raw));check(im.size==(256,128)and im.format=='DDS','original texture dimensions');source=(BASE/'research/retail_0_6/assets/ED534136_1C0532FA_5ADE4990FF193DB9.bin').read_bytes();check(raw[128:]==source[-16384:],'original DXT1 pixels unchanged')
        if entry['type']in(0x736884f1,0x01661233,0x01d10f34):
            r=json.loads(subprocess.check_output([str(mesh_tool),'inspect',str(path)],text=True))
            for c in r['chunks']:
                k=c['key'];embedded.add((k['type'],k['group'],k['instance']))
                for k in c['refs']:wanted.add((k['type'],k['group'],k['instance']))
            for k in r['refs']:wanted.add((k['type'],k['group'],k['instance']))
    for obj in signs['objects']:
        variant=obj['variant'];info=json.loads(next(line for line in subprocess.check_output([str(catalog),'inspect',str(temp)],text=True).splitlines()if json.loads(line)['file'].endswith(variant+'.objd')))['data']
        check(info['name']==obj['name'],'factory name '+variant);check(info['price']==0 and info['status']&1==0,'internal auto-created object '+variant)
        if variant in ('Shelf','Counter'):check(info['placement']&0x80008==0x80008,'small decorative surface compatibility')
        if variant=='Wall':
            check(info['wall']==0xCC02 and info['placement']==1 and info['object_type']&0x40,'native wall edge/placement/visibility')
            vpxy=json.loads(subprocess.check_output([str(mesh_tool),'inspect',str(temp/'Wall.vpxy')],text=True))
            footprint=[k for c in vpxy['chunks']for k in c['refs']if k['type']==0x03B4C61D]
            check(len(footprint)==1 and footprint[0]['group']==0 and footprint[0]['instance']==0xF62D0778A37A8E13,'actual VPXY wall footprint, not floor-donor footprint')
        if variant=='Ceiling':check(info['object_type']&0x8000000,'ceiling elevation classification')
        k=info['tgi'][info['objk_index']];check((k['type'],k['group'],k['instance'])==(0x02dc343f,0,obj['keys']['OBJK']),'private script key '+variant)
        text=subprocess.check_output([str(catalog),'key',str(temp/(variant+'.objk'))],text=True);check('Sims3.Gameplay.Objects.ElanvrBusiness.RestockSign'in text,'custom factory class '+variant);check(f"{obj['keys']['Model']:016X}"in text,'private model link '+variant)
        groups=json.loads((BASE/'research/retail_0_6/assets'/(obj['source']['key']+'.json')).read_text());
        if variant=='Wall':
            shift=-.495-min(v[1]for g in groups if 'shadow'not in g['name'].lower()for v in g['vertices'])
            for g in groups:
                g['vertices']=[[-v[0],-v[1]-shift,v[2]]for v in g['vertices']]
                g['normals']=[[-n[0],-n[1],n[2]]for n in g['normals']]
            check(all(-.496<=-v[1]<-.46 for g in groups if 'shadow'not in g['name'].lower()for v in g['vertices']),'wall mesh rear/face occupy native min-Z wall plane')
        groups=[merged_source([g for g in groups if 'shadow'not in g['name'].lower()])]
        for ext in ('modl','mlod'):
            packed_model=(temp/(variant+'.'+ext)).read_bytes();version,public,unused,refs,chunk_count=struct.unpack_from('<5I',packed_model);index_start=20+16*(refs+chunk_count)
            def chunk(ref):
                idx=(ref&0x0fffffff)-1+(public if ref>>28==1 else 0);pos,length=struct.unpack_from('<II',packed_model,index_start+8*idx);return packed_model[pos:pos+length]
            geometry=json.loads(subprocess.check_output([str(mesh_tool),'geometry',str(temp/(variant+'.'+ext))],text=True));check(len(geometry)==len(groups),'subset count '+variant+ext)
            actual_order=next(c['meshes']for c in json.loads(subprocess.check_output([str(mesh_tool),'inspect',str(temp/(variant+'.'+ext))],text=True))['chunks']if c['tag']=='MLOD')
            check([(m['name'],m['shader'])for m in actual_order]==[(m['name'],m['shader'])for m in native_order[ext]],'native subset names and shadow/visible order preserved '+variant+ext)
            for converted,source in zip(geometry,groups):
                check(len(converted['indices'])==3*len(source['faces']),'original triangle count '+variant+ext);check(converted['shader']=='Phong','textured native shader on both subsets '+variant+ext)
                remap=[]
                for face in source['faces']:
                    for vertex in face:
                        if vertex not in remap:remap.append(vertex)
                check(len(converted['vertices'])==len(remap),'no accidental vertex loss '+variant+ext)
                for actual,old in zip(converted['vertices'],remap):
                    p=source['vertices'][old];n=source['normals'][old];offset=-.975 if variant=='Counter'else 0
                    check(all(math.isfinite(v)for v in actual['position']+actual['normal']+actual['uv'][0]),'finite vertex data')
                    check(all(abs(a-b)<1e-4 for a,b in zip(actual['position'],[p[0],p[2]+offset,-p[1]])),'geometry and surface anchor conversion')
                    check(all(abs(a-b)<.012 for a,b in zip(actual['normal'],[n[0],n[2],-n[1]])),'normal conversion')
                    check(all(abs(a-b)<converted['uv_scale']*.51 for a,b in zip(actual['uv'][0],source['uv'][old])),'UV preserved; top of sign remains upright')
                expected=[remap.index(i)for f in source['faces']for i in f];check(converted['indices']==expected,'original face winding and indices '+variant+ext)
                # Decode actual serialized bytes independently of the converter/s3pi reader.
                raw_indices=chunk(converted['index_ref']);check(raw_indices==base64.b64decode(converted['index_raw']),'actual package IBUF matches inspector')
                check(raw_indices[:4]==b'IBUF' and struct.unpack_from('<III',raw_indices,4)==(2,1,0),'native version-2 delta-coded IBUF header')
                deltas=struct.unpack_from('<'+'h'*((len(raw_indices)-16)//2),raw_indices,16);decoded=[];last=0
                for delta in deltas:last+=delta;decoded.append(last)
                check(decoded==expected,'independent signed-delta triangle decoding')
                layouts=[(x['usage'],x['format'],x['offset'])for x in converted['layouts']]
                check(converted['stride']==28 and layouts==[('Position','Short4',0),('Normal','ColorUByte4',8),('UV','Short2',12),('BlendIndex','UByte4',16),('BlendWeight','ColorUByte4',20),('Tangent','ColorUByte4',24)],'complete native packed vertex declaration')
                native=native_geometry[ext];draw_bones.update(converted['joints'])
                check(converted['joints']==native['joints'],'exact original native draw-bone palette per LOD')
                skin_bytes=chunk(converted['skin_ref']);bone_count=struct.unpack_from('<I',skin_bytes,8)[0];bone_names=struct.unpack_from('<'+'I'*bone_count,skin_bytes,12)
                check(skin_bytes==chunk_from_model(native_models[ext],native['skin_ref']),'SKIN bytes equal original native skin per LOD')
                check(all(joint in bone_names for joint in converted['joints']),'every palette bone is represented in SKIN')
                check(converted['swizzle_count']==len(remap),'vertex metadata rebuilt to current geometry')
                swizzle_index=(converted['swizzle_ref']&0x0fffffff)-1+public
                instance,typ,group=struct.unpack_from('<QII',packed_model,20+16*swizzle_index)
                check((typ,group,instance)==(0,0,0),'native untyped VBSI chunk key; no 0xffffffff resource type')
                params={p['field']:p for p in converted['parameters']}
                check(params['Diffuse']['type']=='ElementFloat4' and params['DiffuseMap']['type']=='ElementTextureRef','native diffuse float4 and actual atlas texture on each subset')
                vertex_chunk=chunk(converted['vertex_ref']);check(vertex_chunk[:4]==b'VBUF' and struct.unpack_from('<II',vertex_chunk,4)==(0x101,0),'native VBUF header')
                raw_vertices=vertex_chunk[16:];check(raw_vertices==base64.b64decode(converted['vertex_raw']),'actual package VBUF matches inspector');check(len(raw_vertices)==28*len(remap),'native vertex buffer length')
                for i,old in enumerate(remap):
                    start=i*28;x,y,z,scale=struct.unpack_from('<hhhH',raw_vertices,start)
                    original=source['vertices'][old];offset=-.975 if variant=='Counter'else 0
                    check(scale>0 and all(abs(a-b)<1e-4 for a,b in zip([x/scale,y/scale,z/scale],[original[0],original[2]+offset,-original[1]])),'independent packed position and divisor')
                    nu=raw_vertices[start+8:start+12];normal=[-1 if nu[j]==0 else (nu[j]+1)/128-1 for j in (2,1,0)];original_normal=source['normals'][old]
                    check(nu[3]==127 and all(abs(a-b)<.012 for a,b in zip(normal,[original_normal[0],original_normal[2],-original_normal[1]])),'independent packed normal and neutral fourth component')
                    u,v=struct.unpack_from('<hh',raw_vertices,start+12)
                    check(all(abs(a-b)<converted['uv_scale']*.51 for a,b in zip([u*converted['uv_scale'],v*converted['uv_scale']],source['uv'][old])),'independent packed UV')
                    check(raw_vertices[start+16:start+24]==bytes(native['vertices'][0]['blend_indices']+[0,0,255,0]),'original native blend indices and single rigid bone with full weight')
                    tangent=converted['vertices'][i]['tangent'];check(abs(sum(c*c for c in tangent[:3])-1)<.02 and abs(sum(a*b for a,b in zip(normal,tangent[:3])))<.02 and tangent[3]in(-1,1),'finite normalized tangent orthogonal to normal')

    # Null/default and embedded chunks are not external resources.
    wanted={k for k in wanted if k[0]and k[2]}-local_keys-embedded;matches={};scanned=0
    for path in sorted(p for p in args.game_root.rglob('*.package')if 'GameData'in p.parts and 'Shared'in p.parts):
        if not wanted:break
        try:index={e[:3]for e in read_index(path)}
        except (ValueError,struct.error):continue
        scanned+=1
        for key in wanted&index:matches['%08X:%08X:%016X'%key]=str(path)
        wanted-=index
    check(not wanted,'all retained native model/rig/material references resolve: '+str(wanted))
    rig_key=(0x8eaf13de,0,0xfc5401bc74391e09);rig_file=Path(matches['%08X:%08X:%016X'%rig_key]);rig_entry=next(e for e in read_index(rig_file)if e[:3]==rig_key);bones=rig_bones(read_resource(rig_file,rig_entry))
    check(all(j in bones for j in draw_bones),'draw bones exist in actual installed native RIG')
    check(bones[0xcd68f001]['name']=='transformBone','original render anchor name in actual native RIG')
    check(bones[0xcd68f001]['transform']==(0,0,0,0,0,0,1,1,1,1),'original render anchor has identity rest transform')
    report=dict(result='passed',assertions=len(checks),native_references=matches,packages_scanned=scanned,variants=[o['variant']for o in signs['objects']],game_execution=False,package_sha256=hashlib.sha256(pak.read_bytes()).hexdigest())
    (args.release/'verificacion_carteles.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps(dict(result='passed',sign_asset_assertions=len(checks),resolved_native_references=len(matches))))
if __name__=='__main__':main()
