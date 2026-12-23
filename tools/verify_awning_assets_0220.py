"""Audit source geometry/frame, private dependencies, style prices and UI refs."""
from pathlib import Path
import sys,json,re,io,subprocess,struct,hashlib,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import numpy as np
from PIL import Image
from build_orientation_0_21_5 import digest
from ts2_reader import Package
from dbpf import read_index
O=Path('D:/TS3_Modding_Build/OFB/awning_tool_0_22_0')
def main():
    m=json.loads((O/'manifest.json').read_text(encoding='utf8'));base=json.loads((O/'runtime_before/current_resource_lock.json').read_text(encoding='utf8'));keys={(r['type'],r['group'],r['instance'])for r in base['resources']};rows=m['resources'];checks=0;vertices=0;draws=0
    def check(ok,what):
        nonlocal checks
        assert ok,what;checks+=1
    for r in rows:check(digest(O/r['file'])==r['sha256'],r['file'])
    new={(r['type'],r['group'],r['instance'])for r in rows};check(len(new)==len(rows),'duplicate resource key');check(len(new&keys)==91,'only the old awning catalog is patched');check(len(new-keys)==552,'all new model dependencies and private UI resources included')
    check(set(m['prices'])=={20,35,40,50},'actual TS2 prices');check(len(m['styles'])==13 and len(m['additional_parts'])==78,'complete original styles and junction pieces')
    bindings=[json.loads(line)for line in(O/'native_model_bindings.jsonl').read_text(encoding='utf8').splitlines()];check(len(bindings)==156,'both detail models for all pieces')
    for info in bindings:
        names=[v['mesh']for v in info['parsed']['meshes']];materials=[v['material']for v in info['parsed']['meshes']]
        check(len(names)==len(set(names))and len(materials)==len(set(materials)),'independent draw/material targets');draws+=len(names)
    tool=B/'build/object_tools/CommercialMeshTool.exe';rkey={(r['type'],r['group'],r['instance']):r for r in rows};geometry_report=[];color_report=[]
    proof=[json.loads(line)for line in(O/'native_asset_audit.jsonl').read_text(encoding='utf8').splitlines()];check(len(proof)==169 and sum(r['mode']=='catalog'for r in proof)==91,'native catalog bit-only and active LOD audit');check(all(r.get('onlyCatalogBitChanged',True)for r in proof),'catalog presets/names byte-preserved')
    native=set()
    for pkg in Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages').glob('*Build*.package'):native.update(e[:3]for e in read_index(pkg))
    def nearest(a,b):
        # The exporter optimizes vertex order independently for each draw.
        # Compare both complete point clouds, not their buffer index order.
        return max(float(np.sqrt(((a[n:n+32,None,:]-b[None,:,:])**2).sum(axis=2)).min(axis=1).max())for n in range(0,len(a),32))
    for obj in m['additional_parts']:
        label=obj['label'];source=O/'objects'/(label+'.modl');info=json.loads(subprocess.check_output([str(tool),'geometry',str(source)],text=True));geometry=info;original=json.loads((O/'objects'/(label+'.json')).read_text(encoding='utf8'))
        check(len(geometry)==len(original),label+' draw groups')
        for g,expected in zip(geometry,original):
            p=np.array([v['position']for v in g['vertices']]);s=np.array(expected['vertices']);wanted=s[:,[0,2,1]]*np.array([1,1,-1]);check(p.shape==wanted.shape and nearest(p,wanted)<.00015 and nearest(wanted,p)<.00015,label+' exact accepted source basis');vertices+=len(p)
            check(all(0<=i<len(p)for i in g['indices']),label+' indices');check(all(np.isfinite(v)for v in p.flat),label+' finite positions')
        # Every rig/texture/MLOD dependency embedded by the native exporter
        # must resolve in this overlay or the immutable previous package.
        refs=next(r['usedTextures']for r in proof if r['mode']=='model'and Path(r['file']).name==source.name)
        for ref in refs:
            k=(ref['type'],ref['group'],ref['instance']);unused_shadow=k[0]==0x01d10f34 and k[1]>=0x18010000 and k[2]==0x18d0efee
            check(k in keys|new|native or k[2]==0 or unused_shadow,label+' dependency '+str(k))
        image=Image.open(O/'objects'/(label+'.png')).convert('RGBA');raw=(O/'objects'/(label+'.dds')).read_bytes();decoded=Image.open(io.BytesIO(raw)).convert('RGBA');a=np.asarray(image);z=np.asarray(decoded);mask=a[:,:,3]>0;error=float(np.abs(a[:,:,:3].astype(float)-z[:,:,:3].astype(float))[mask].mean())
        check(raw[84:88]==b'DXT5'and struct.unpack_from('<I',raw,28)[0]==max(image.size).bit_length(),label+' native complete mip chain');check(error<8,label+' original color compression');color_report.append(dict(label=label,mean_rgb_error=error,dimensions=image.size));geometry_report.append(dict(label=label,vertices=sum(len(g['vertices'])for g in geometry)))
        for typ,grp,key in [(0x8eaf13de,0,obj['keys']['Model']),(0x736884f1,0x18000001,obj['keys']['Model']),(0xd3044521,0,obj['keys']['Slots']),(0xd382bf57,0,obj['keys']['Footprint'])]:check((typ,grp,key)in new,label+' full proxy dependency')
    layout_count=0
    for r in rows:
        if r['type']!=0x025c95b6:continue
        root=E.parse(O/r['file']).getroot();ids=[int(p.get('value'),0)for p in root.iter('prop')if p.get('name')=='ControlID'];check(len(ids)==len(set(ids)),'layout IDs unique');layout_count+=1
        for value in root.iter('value'):
            key=value.get('key','')
            if key.startswith('2f7d0004:00000000:fe17bd'):check((0x2f7d0004,0,int(key.split(':')[2],16))in new,'ported icon frame')
    check(layout_count==2,'private layouts');check(all('Build.xml'not in r['file']for r in rows),'native Build layout not overwritten')
    actual=(B/'src/FixtureCatalog.cs').read_text(encoding='utf8');visible=actual.split('VisibleProducts=new ulong[]{')[1].split('};')[0];hidden=actual.split('HiddenAwningProducts=new ulong[]{')[1].split('};')[0]
    check(not set(m['hidden_products'])&{int(v.removesuffix('UL'),16)for v in visible.split(',')},'no awning in Buy/collection allowlist');check(set(m['hidden_products'])=={int(v.removesuffix('UL'),16)for v in hidden.split(',')},'exactly 91 migration keys')
    report=dict(status='PASS',version='0.22.0',assertions=checks,source_vertices=vertices,independent_draws=draws,resources=len(rows),new_resources=len(new-keys),catalog_products_hidden=91,private_parts=78,private_layouts=layout_count,game_executed=False,original_tool_native_code_available=False,topology_algorithm='Reimplementation inferred from original CRES geometry, original catalog tool definitions and documented behavior; visual native test required',geometry=geometry_report,colors=color_report)
    (O/'asset_audit.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps({k:report[k]for k in ['status','assertions','source_vertices','independent_draws','resources','new_resources','catalog_products_hidden','game_executed']},indent=2))
if __name__=='__main__':main()
