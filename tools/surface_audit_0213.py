"""Read-only original subset/UV/opacity audit for the 0.21.2 release.

This does not emulate the game compositor. It checks independently whether
the original GMDC coordinates address the same texels in the final atlas.
"""
from pathlib import Path
import sys, json, io, subprocess, hashlib
import numpy as np
from PIL import Image
import build_shop_fixtures as f
import build_commercial_objects as c
from dbpf import read_index, read_resource

B = c.BASE
O = B / 'research/surface_audit_0213'
P = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.2/Elanvr_OpenForBusiness_TS3.package')
SOURCE = {**c.BY, **f.BY}
FOCUS = ['JustShelves', 'JustShelvesInside', 'JustShelvesOutside', 'DecraChill',
         'FoodShrine', 'FoodTemple', 'PoleAir', 'StockStackCube',
         'SquatPedestal', 'QuickDisplay', 'Magisplay']

def shape_materials(g):
    """Read the original resource's explicit subset->TXMT string pairs.

    We deliberately report every matching source SHPE, not a guessed filename.
    The GMDC resource stem uses distinct suffixes for CRES and SHPE.
    """
    label = Path(g['source']).name
    original_name = next(n for n,p in SOURCE.items() if p.name == label)
    stem = original_name.removesuffix('_gmdc')
    stem = stem.removesuffix('_root_rot').removesuffix('_tslocator')
    token = bytes([len(g['name'])]) + g['name'].encode('ascii')
    result = []
    for name,path in SOURCE.items():
        if not name.startswith(stem+'_') or not name.endswith('_shpe'):
            continue
        raw = path.read_bytes(); at = raw.find(token)
        if at < 0: continue
        at += len(token); count = raw[at]
        material = raw[at+1:at+1+count].decode('ascii').split('!')[-1]
        result.append(dict(resource=name, material=material))
    return result

def original_image(g):
    p = g['properties']; n = p.get('stdMatBaseTextureName')
    if n:
        c.trade.original = lambda name: SOURCE[name.lower()]
        im = Image.open(io.BytesIO(c.trade.texture(n.split('!')[-1]+'_txtr'))).convert('RGBA')
    else:
        diff = [float(v) for v in p.get('stdMatDiffCoef','1,1,1').split(',')]
        im = Image.new('RGBA',(16,16),tuple(round(min(1,v/.8)*255) for v in diff)+(round(float(p.get('stdMatUntexturedDiffAlpha','1'))*255),))
    a = np.array(im)
    if n:
        diff = np.array([float(v) for v in p.get('stdMatDiffCoef','1,1,1').split(',')])
        a[:,:,:3] = np.clip(a[:,:,:3].astype(float)*diff/.8,0,255).astype('uint8')
    return a

def main():
    O.mkdir(parents=True,exist_ok=True)
    package = {e[:3]:e for e in read_index(P)}
    catalog = json.loads((B/'local_ts3_catalog_repairs/manifest.json').read_text(encoding='utf8'))
    catalog = {o['label']:o for o in catalog['objects']}
    allrows = []; details = []
    for folder in ['local_ts3_shop_fixtures','local_ts3_commercial_objects']:
        manifest = json.loads((B/folder/'manifest.json').read_text(encoding='utf8'))
        for obj in manifest['objects']:
            label = obj['label']; groups = json.loads((B/folder/(label+'.json')).read_text(encoding='utf8'))
            for g in groups:
                p = g['properties']
                allrows.append(dict(label=label, subset=g['name'], material=g['material'],
                                    blend=p.get('stdMatAlphaBlendMode','none'),
                                    alpha_multiplier=float(p.get('stdMatAlphaMultiplier','1')),
                                    alpha_test=p.get('stdMatAlphaTestEnabled','0'),
                                    uniform_alpha=float(p.get('stdMatUntexturedDiffAlpha','1')),
                                    texture=p.get('stdMatBaseTextureName'),
                                    alpha_replicate=p.get('stdMatBaseTextureAlphaReplicate','0')))
            if label not in FOCUS: continue
            raw=read_resource(P,package[(0x01661233,0x18000001,obj['keys']['Model'])])
            path=O/(label+'.modl');path.write_bytes(raw)
            meshes=json.loads(subprocess.check_output([str(B/'build/object_tools/CommercialMeshTool.exe'),'geometry',str(path)],text=True))
            meshes=[m for m in meshes if m['indices']]
            variant=catalog[label]['variants'][0]
            atlasraw=read_resource(P,package[(0x00b2d882,0,variant['texture'])])
            atlas=np.array(Image.open(io.BytesIO(atlasraw)).convert('RGBA'))
            group_rows=[]
            for g,m in zip(groups,meshes):
                geo=f.load_resource(g['source'],0).nodes[0].geometry
                ix=next(i for i in geo.index_groups if i.name==g['name'])
                data=geo.data_groups[ix.data_group_index]
                used=sorted({v for face in ix.indices for v in face})
                source_uv=np.array([data.tex_coords[i]for i in used])
                source_uv_error=float(np.max(np.abs(source_uv-np.array(g['source_uv']))))
                declared_uv=np.array(g['uv'])
                actual_uv=np.array([v['uv'][0] for v in m['vertices']])[np.array(m['indices'])]
                expected_uv=declared_uv[np.array(g['faces']).reshape(-1)]
                uv_error=float(np.max(np.abs(actual_uv-expected_uv)))
                # Sample triangle interiors; original textures tile in both
                # dimensions. Barycentric interpolation is affine, as in D3D.
                faces=np.array(g['faces']); weights=np.array([.17,.31,.52])
                st=(source_uv[faces]*weights[None,:,None]).sum(1)
                at=(actual_uv.reshape(-1,3,2)*weights[None,:,None]).sum(1)
                original=original_image(g)
                sx=np.floor(np.mod(st[:,0],1)*original.shape[1]).astype(int)
                sy=np.floor(np.mod(st[:,1],1)*original.shape[0]).astype(int)
                ax=np.clip(np.floor(at[:,0]*atlas.shape[1]).astype(int),0,atlas.shape[1]-1)
                ay=np.clip(np.floor(at[:,1]*atlas.shape[0]).astype(int),0,atlas.shape[0]-1)
                expected=original[sy,sx].astype(int);actual=atlas[ay,ax].astype(int)
                err=np.abs(actual-expected)
                group_rows.append(dict(subset=g['name'], material=g['material'],
                    original_shape_assignments=shape_materials(g),
                    original_uv_error=source_uv_error, serialized_atlas_uv_error=uv_error,
                    samples=len(faces), sample_rgb_abs_mean=float(err[:,:3].mean()),
                    sample_alpha_abs_mean=float(err[:,3].mean()),
                    original_alpha_min=int(original[:,:,3].min()),
                    original_alpha_max=int(original[:,:,3].max()),
                    texture_size=list(original.shape[:2]),
                    blend=g['properties'].get('stdMatAlphaBlendMode','none'),
                    alpha_multiplier=float(g['properties'].get('stdMatAlphaMultiplier','1'))))
            details.append(dict(label=label,groups=group_rows))
    result=dict(package=str(P),package_sha256=hashlib.sha256(P.read_bytes()).hexdigest(),
                all_subsets=allrows,focused_sampling=details,native_game_executed=False)
    (O/'audit.json').write_text(json.dumps(result,indent=2),encoding='utf8')
    for row in details:
        print(row['label'],[(g['subset'],g['original_uv_error'],round(g['serialized_atlas_uv_error'],7),round(g['sample_rgb_abs_mean'],2),round(g['sample_alpha_abs_mean'],2))for g in row['groups']])
    print('Nonunit alpha multiplier',[(g['label'],g['subset'],g['alpha_multiplier'])for g in allrows if g['alpha_multiplier']!=1])

if __name__=='__main__':main()
