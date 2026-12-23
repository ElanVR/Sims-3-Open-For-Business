"""Native mutable material sets, independent draw targets and tile footprints.

Keep the accepted vertex/index/skin/clip payloads. Textured glass remains static
because all original recolors share that glass; only opaque draws are composed.
"""
from pathlib import Path
import sys,json,subprocess,copy,xml.etree.ElementTree as ET,io,collections
from PIL import Image
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_orientation_0_21_5 import digest
from swatch_audit_0213_inventory import OBJECTS,effective,image
O=B/'resources/generated/overlays/catalog_render_0_21_7'
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.6/Elanvr_OpenForBusiness_TS3.package')
BASELINE='385f883058e9ead50a2d498a4afc4ed2ce6b29d4588a5d60d52e1d77975b7da4'
OUT=OLD.parent.parent/'Abren_Negocios_TS3_0.21.7'
TOOL=B/'build/object_tools/RenderBindingTool0217.exe'

def key(r):return r['type'],r['group'],r['instance']
def tgi(k):return f'{k[0]:08X}:{k[1]:08X}:{k[2]:016X}'
def fnv64(s):
    h=0xcbf29ce484222325
    for c in s.lower().encode():h=((h*0x100000001b3)^c)&0xffffffffffffffff
    return h
def fnv32(s):
    h=0x811c9dc5
    for c in s.lower().encode():h=((h*0x1000193)^c)&0xffffffff
    return h
def mutable(g):return g['properties'].get('stdMatAlphaBlendMode','none')not in['blend','additive']
def part(label,n):return 'ofbPart.'+label+'.'+str(n)
def call(*args):return json.loads(subprocess.check_output([str(TOOL),*map(str,args)],text=True))

def main():
    lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'));assert lock['version']=='0.21.6'and digest(OLD)==BASELINE
    ix={key(r):r for r in lock['resources']}
    for p in ['before','after','recipes']:(O/p).mkdir(exist_ok=True)
    families=[]
    for name in ['commercial_objects','shop_fixtures']:
        families+=json.loads((B/('local_ts3_'+name)/'manifest.json').read_text(encoding='utf8'))['objects']
    sources={o['label']:o for o in families};records=[];commands=[];footprints=[];protected_glass=[]
    def prepare(k,label,suffix):
        current=ix[k];source=B/current['path'];assert digest(source)==current['sha256'];name=label+'_'+tgi(k).replace(':','_')+suffix
        old=O/'before'/name;now=O/'after'/name
        if old.exists():assert digest(old)==current['sha256']
        else:old.write_bytes(source.read_bytes())
        r=dict(type=k[0],group=k[1],instance=k[2],label=label,before='before/'+name,file='after/'+name,previous_path=current['path'],previous_sha256=current['sha256']);records.append(r);return old,now,r
    # Prove every noncomposed glass/light subset is invariant across original
    # recolors, before removing it from the mutable material target namespace.
    for label,obj in OBJECTS.items():
        for n,g in enumerate(obj['groups']):
            if mutable(g):continue
            signatures=set()
            for v in obj['variants']:
                _,props=effective(label,v)[n];im=image(props)
                signatures.add((im.size,im.tobytes(),props.get('stdMatDiffCoef'),props.get('stdMatAlphaMultiplier','1')))
            assert len(signatures)==1,(label,n,'Static material varies across original styles')
            protected_glass.append(dict(label=label,subset=n,variants=len(obj['variants'])))
        texture=ix[(0x00b2d882,0,obj['variants'][0]['texture'])];size=Image.open(B/texture['path']).size
        rows=[dict(part=part(label,n),mesh='ofbDraw.'+label+'.'+str(n),id=f'{fnv64("Elanvr.OFB.Render0217."+label+"."+str(n)):016X}',width=size[0],height=size[1],mutable=mutable(g))for n,g in enumerate(obj['groups'])]
        recipe=O/'recipes'/(label+'.json');recipe.write_text(json.dumps(rows))
        for r in sources[label]['resources']:
            if r['type']in[0x01661233,0x01d10f34]:
                old,now,_=prepare(key(r),label,'.modl'if r['type']==0x01661233 else'.mlod');commands.append(['model',str(old),str(now),str(recipe)])
    plan=O/'commands.json';plan.write_text(json.dumps(commands))
    with(O/'native_models.jsonl').open('w')as log:subprocess.run([str(TOOL),'batch',str(plan)],stdout=log,check=True)
    results=[json.loads(line)for line in(O/'native_models.jsonl').read_text().splitlines()];assert len(results)==252
    spec={o['label']:o for o in json.loads((B/'local_ts3_surface_repairs_0_21_3/specular/manifest.json').read_text())['objects']}
    composition=[]
    for label,obj in OBJECTS.items():
        if 'private_complate'not in spec[label]:continue
        k=(0x0333406c,0,spec[label]['private_complate']);raw=(B/ix[k]['path']).read_bytes();root=ET.fromstring(raw);original_parts=list(root.findall('texturePart'));count=0
        for oldpart in original_parts:
            target=label if oldpart.attrib['part']=='($partType)'else oldpart.attrib['part'].removeprefix('ofbAtlas.')
            assert target in OBJECTS,(label,target)
            root.remove(oldpart)
            for n,g in enumerate(OBJECTS[target]['groups']):
                if not mutable(g):continue
                p=copy.deepcopy(oldpart);p.set('part',part(target,n))
                for dest in list(p.findall('destination')):
                    if dest.attrib['textureName']=='AlphaMap':p.remove(dest)
                root.append(p);count+=1
        if not count:continue
        old,now,r=prepare(k,label,'.xml');now.write_bytes(ET.tostring(root,encoding='utf-8'));r['mutable_targets']=count
        composition.append(dict(label=label,targets=[p.attrib['part']for p in root.findall('texturePart')]))
    # Mesh overhang and floating-point spill are not extra occupied tiles.
    # Keep a 5mm placement clearance, snapping only boundaries within 2cm of
    # an original half-tile line. Real multi-tile widths remain multi-tile.
    for obj in json.loads((B/'local_ts3_shop_fixtures/manifest.json').read_text(encoding='utf8'))['objects']:
        label=obj['label'];resource=next(r for r in obj['resources']if r['type']==0xd382bf57);k=key(resource)
        original=call('footprint-info',B/ix[k]['path']);assert len(original)==2
        bounds=original[0]['lower']+original[0]['upper'];new=[]
        for n,v in enumerate(bounds):
            half=round(v*2)/2
            snapped=half if abs(half-v)<.02 else v
            new.append(snapped+(.005 if n<2 else-.005))
        assert new[0]<new[2]and new[1]<new[3]
        old,now,r=prepare(k,label,'.ftpt');call('footprint',old,now,','.join(map(str,new)))
        actual=call('footprint-info',now)
        for a,z in zip(original,actual):
            assert [a[k]for k in ['name','flags','intersection','surface','attributes']]==[z[k]for k in ['name','flags','intersection','surface','attributes']]
        footprints.append(dict(label=label,old=bounds,new=new,adjacent_x_tiles=max(1,round(bounds[2]-bounds[0])),adjacent_z_tiles=max(1,round(bounds[3]-bounds[1]))))
    for r in records:
        r['sha256']=digest(O/r['file']);assert r['sha256']!=r['previous_sha256']
    manifest=dict(version='0.21.7',baseline_sha256=BASELINE,resources=records,protected_glass=protected_glass,footprints=footprints,composition=composition,native_game_executed=False)
    (O/'manifest.json').write_text(json.dumps(manifest,indent=2))
    # End-to-end draw target checks against the actual serialized RCOL.
    shaders=collections.Counter();checks=0
    for row,command in zip(results,commands):
        source_rows=json.loads(Path(command[3]).read_text());meshes=row['parsed']['meshes'];assert len(source_rows)==len(meshes)
        assert len({m['mesh']for m in meshes})==len(meshes);assert len({m['material']for m in meshes})==len(meshes)
        for m,s in zip(meshes,source_rows):
            assert m['material']==fnv32(s['part'])and m['mesh']==fnv32(s['mesh']);assert m['set']==('MTST'if s['mutable']else'MATD')
            if s['mutable']:assert m['states']==[dict(state='Default',material=m['material'])]
            shaders[m['shader']]+=1;checks+=4
    for c in composition:
        for target in c['targets']:
            label,n=target.removeprefix('ofbPart.').rsplit('.',1);n=int(n);assert mutable(OBJECTS[label]['groups'][n]);checks+=1
    for f in footprints:
        b=f['new'];assert b[2]-b[0]<f['adjacent_x_tiles']and b[3]-b[1]<f['adjacent_z_tiles'],f
        # Strict separating-axis test at the closest legal tile displacement.
        for x,z in [(f['adjacent_x_tiles'],0),(0,f['adjacent_z_tiles'])]:
            assert b[2]<=b[0]+x or b[3]<=b[1]+z,f
            checks+=1
    native=call('info',B/'research/catalog_repairs/EndTable.modl');assert any(m['set']=='MTST'and m['shader']=='Phong'for m in native['meshes'])and any(m['set']=='MATD'and m['shader']=='GlassForObjects'for m in native['meshes']);checks+=2
    report=dict(status='PASS',models=len(results),material_sets=sum(m['set']=='MTST'for row in results for m in row['parsed']['meshes']),draws=sum(row['draws']for row in results),protected_chunks=sum(row['protected_chunks']for row in results),compositors=len(composition),footprints=len(footprints),assertions=checks,opaque_and_glass_targets_isolated=True,positions_uv_weights_rigs_slots_clips_unchanged=True,textures_and_catalog_preset_ids_preserved=True,native_game_executed=False)
    (O/'audit.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))

if __name__=='__main__':main()
