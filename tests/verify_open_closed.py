"""Inspect the real packaged open/closed models, independently decode GPU buffers."""
from pathlib import Path
import sys,json,struct,hashlib,subprocess,io,math
from PIL import Image
BASE=Path(__file__).resolve().parents[1];sys.path.insert(0,str(BASE/'tools'))
from dbpf import read_index,read_resource
from verify_restock_signs import merged_source
checks=0
def check(value,label):
    global checks
    if not value:raise AssertionError(label)
    checks+=1
def main():
    release=Path(sys.argv[1]);manifest=json.loads((release/'manifest.json').read_text());sign=manifest['open_closed_sign'];entries={e[:3]:e for e in read_index(release/manifest['package'])};folder=BASE/'build/verify_open_closed';folder.mkdir(exist_ok=True);tool=BASE/'build/object_tools/RestockMeshTool.exe';catalog=BASE/'build/object_tools/ObjectCatalogTool.exe';assets=BASE/'research/open_closed/assets'
    originals=json.loads((assets/'assembled.json').read_text());source=merged_source(originals);remap=[]
    for face in source['faces']:
        for vertex in face:
            if vertex not in remap:remap.append(vertex)
    expected_indices=[remap.index(i)for f in source['faces']for i in f]
    expected_bounds=[[min(v[i]for v in source['vertices']),max(v[i]for v in source['vertices'])]for i in range(3)]
    check(len(source['vertices'])==350,'both original sign and mounting bracket retained');check(1.19<expected_bounds[2][0]<1.21 and 1.87<expected_bounds[2][1]<1.89,'panel uses CRES wall-height transform, not ground origin')
    wall_depth=[-v[1]for v in source['vertices']]
    check(abs(min(wall_depth)+.495)<1e-6 and max(wall_depth)<-.42,'mounting bracket is attached at native min-Z wall edge')
    check(sign['wall_transform']['rotation_y_degrees']==180 and sign['runtime_model_type']==0x01661233,'wall orientation and live MODL contract recorded')
    wanted=set();embedded=set();native_dir=BASE/'research/retail_0_6/native'
    for e in sign['resources']:
        raw=read_resource(release/manifest['package'],entries[(e['type'],e['group'],e['instance'])]);check(hashlib.sha256(raw).hexdigest()==e['sha256'],'package matches '+e['file']);p=folder/e['file'];p.write_bytes(raw)
        if e['type']==0x00b2d882:
            key='C425240AFF7BFDAE'if e['file'].startswith('Open')else'5E29BFEAFF27E47F';lifo=next(assets.glob('*'+key+'.bin')).read_bytes();check(raw[128:]==lifo[-8192:],'original state DXT1 pixels unchanged');im=Image.open(io.BytesIO(raw));check(im.size==(128,128)and im.getextrema()[-1]==(255,255),'opaque native sign atlas');continue
        if e['type']not in(0x736884f1,0x01661233,0x01d10f34):continue
        state=e['file'].split('.')[0];data=json.loads(subprocess.check_output([str(tool),'inspect',str(p)],text=True))
        for k in data['refs']:wanted.add((k['type'],k['group'],k['instance']))
        for c in data['chunks']:
            k=c['key'];embedded.add((k['type'],k['group'],k['instance']))
            for k in c['refs']:wanted.add((k['type'],k['group'],k['instance']))
        if e['type']==0x736884f1:
            footprint=[k for c in data['chunks']for k in c['refs']if k['type']==0x03B4C61D]
            check(len(footprint)==1 and footprint[0]['group']==0 and footprint[0]['instance']==0xF62D0778A37A8E13,'real wall FTPT referenced; floor donor removed')
            private_models={(k['type'],k['group'],k['instance'])for c in data['chunks']for k in c['refs']if k['type']in(0x01661233,0x01d10f34)}
            check(len(private_models)==2 and all(i==sign['models'][state]for t,g,i in private_models),'state VPXY uses its own complete model chain');continue
        geometry=json.loads(subprocess.check_output([str(tool),'geometry',str(p)],text=True));check(len(geometry)==1,'single native visible subset');g=geometry[0]
        check(g['shader']=='Phong'and g['stride']==28,'native packed Phong layout');check(g['indices']==expected_indices,'all original faces retained without reordered winding')
        check(abs(g['uv_scale']-1/32767)<1e-10,'float overshoot near UV=1 must not double atlas scale')
        check(len(g['vertices'])==len(remap),'all referenced vertices retained')
        version,public,unused,refs,nchunks=struct.unpack_from('<5I',raw);index_start=20+16*(refs+nchunks)
        def chunk(ref):
            idx=(ref&0xfffffff)-1+(public if ref>>28==1 else 0);pos,length=struct.unpack_from('<II',raw,index_start+8*idx);return raw[pos:pos+length]
        swizzle=(g['swizzle_ref']&0xfffffff)-1+public;check(struct.unpack_from('<QII',raw,20+16*swizzle)==(0,0,0),'native untyped VBSI, no invalid resource type')
        ib=chunk(g['index_ref']);check(struct.unpack_from('<III',ib,4)==(2,1,0),'native differenced IBUF header');deltas=struct.unpack_from('<'+'h'*((len(ib)-16)//2),ib,16);indices=[];last=0
        for delta in deltas:last+=delta;indices.append(last)
        check(indices==expected_indices,'independent actual triangle-buffer decoding');vb=chunk(g['vertex_ref']);check(vb[:4]==b'VBUF'and len(vb)==16+28*len(remap),'native actual vertex-buffer length')
        for i,old in enumerate(remap):
            off=16+i*28;x,y,z,scale=struct.unpack_from('<hhhH',vb,off);v=source['vertices'][old];check(scale>0 and all(abs(a-b)<1e-4 for a,b in zip([x/scale,y/scale,z/scale],[v[0],v[2],-v[1]])),'independent packed positions with original wall transform')
            u,v=struct.unpack_from('<hh',vb,off+12);check(all(abs(a-b)<g['uv_scale']*.51 for a,b in zip([u*g['uv_scale'],v*g['uv_scale']],source['uv'][old])),'original UV coordinates');n=vb[off+8:off+12];normal=[-1 if n[j]==0 else (n[j]+1)/128-1 for j in(2,1,0)];original=source['normals'][old];check(all(abs(a-b)<.012 for a,b in zip(normal,[original[0],original[2],-original[1]])),'packed source normals')
        native_file='01661233_18000001_0000000018D0EFEE.bin'if e['file'].endswith('modl')else'01D10F34_18000000_0000000018D0EFEE.bin';native=json.loads(subprocess.check_output([str(tool),'inspect',str(native_dir/native_file)],text=True));actual=next(c['meshes']for c in data['chunks']if c['tag']=='MLOD');expected=next(c['meshes']for c in native['chunks']if c['tag']=='MLOD');check([(m['name'],m['shader'])for m in actual]==[(m['name'],m['shader'])for m in expected],'native group count/order and shader names');check(all(m['vertices']==0 and m['faces']==0 for m in actual if m['shader']=='DropShadow'),'floor donor shadow disabled for wall object')
    check((folder/'Open.dds').read_bytes()!=(folder/'Closed.dds').read_bytes(),'distinct original open/closed states')
    info=json.loads(next(line for line in subprocess.check_output([str(catalog),'inspect',str(folder)],text=True).splitlines()))['data'];check(info['name']==sign['name']and info['price']==20 and info['status']&1,'purchasable private sign, original 20 simoleon price');check(info['rooms']&0x600==0,'no residential/community exclusive restriction');check(info['function']==0x80 and info['subcategory']&0x10000000,'Decor/Misc sorting');check(info['wall']==0xCC02 and info['placement']==1 and info['object_type']&0x40,'native min-Z wall anchor, diagonal restrictions, surface clearance and wall visibility');text=subprocess.check_output([str(catalog),'key',str(folder/'OpenClosedSign.objk')],text=True);check('Sims3.Gameplay.Objects.ElanvrBusiness.OpenClosedSign'in text and f"{sign['models']['Closed']:016X}"in text,'custom script and default closed model')
    runtime=(BASE/'src/OpenClosedSign.cs').read_text();check(all(str(i)+'UL'in runtime for i in sign['models'].values()),'runtime state keys match actual models')
    check('0x01661233,0x18000001'in runtime and '0x736884F1,0x18000001'not in runtime,'state switch uses render MODL rather than VPXY')
    wanted={k for k in wanted if k[0]and k[2]}-set(entries)-embedded;resolved=json.loads((release/'verificacion_carteles.json').read_text())['native_references'];paths={}
    for key in wanted:
        label='%08X:%08X:%016X'%key;check(label in resolved,'external native reference accounted for '+label);path=resolved[label];paths.setdefault(path,set()).add(key)
    for path,keys in paths.items():check(keys<={e[:3]for e in read_index(Path(path))},'retained external resources exist in installed game')
    report=dict(result='passed',assertions=checks,game_execution=False,native_references=len(wanted),models=sign['models'],package_sha256=hashlib.sha256((release/manifest['package']).read_bytes()).hexdigest());(release/'verificacion_abierto_cerrado.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
if __name__=='__main__':main()
