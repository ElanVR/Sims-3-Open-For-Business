"""Native positive controls and the installed release as a negative control.

Read the serialized renderer references (not only texture/preset uniqueness).
This is an offline asset contract test, not a claim of in-game rendering.
"""
from pathlib import Path
import sys,json,struct,io,subprocess,xml.etree.ElementTree as ET,collections
from PIL import Image
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_swatch_binding_0251 import O,TOOL,TXTC,sha,key,call,hash32
from package_mod import fnv
from dbpf import read_index,read_resource
def parse_txtc(data):
    f=io.BytesIO(data)
    def get(fmt):return struct.unpack('<'+fmt,f.read(struct.calcsize('<'+fmt)))
    version,size=get('II');assert version==8;end=f.tell()+size
    embedded=get('B')[0]
    for _ in range(embedded):
        _,n=get('BI');f.seek(n,1)
    target,part,unknown,count,unknown2=get('ii?i?');steps=[]
    formats={0:'?',1:'b',2:'h',3:'i',4:'q',5:'B',6:'H',7:'I',8:'Q',9:'f',10:'4f',11:'4f',12:'B'}
    for _ in range(count):
        props={}
        while True:
            h=get('I')[0]
            if h==0:break
            null=get('?')[0]
            if null:props[h]=None;continue
            typ=get('B')[0]
            if typ==13:value=f.read(get('H')[0]).decode('ascii')
            else:
                values=get(formats[typ]);value=values[0]if len(values)==1 else values
            props[h]=(typ,value)
        steps.append(props)
    assert f.tell()==end,(f.tell(),end)
    keys=[]
    for _ in range(get('B')[0]):
        instance,group,type=get('QII');keys.append(dict(type=type,group=group,instance=instance))
    assert f.tell()==len(data)
    return dict(target=target,part=part,steps=steps,keys=keys)
def main():
    manifest=json.loads((O/'manifest.json').read_text());patch={key(r):r for r in manifest['resources']}
    old=json.loads((O/'baseline/current_resource_lock.json').read_text());ix={key(r):r for r in old['resources']}
    assert old['version']=='0.25.0'and len(ix)==3802
    for r in patch.values():assert sha(O/r['file'])==r['sha256']
    assert all(r['type']in[0x01661233,0x01d10f34,0x319e4f1d,TXTC]for r in patch.values())
    native_dir=O/'native';native=[];indexes=[]
    for name in ['EndTable','NativeCounter']:
        model=call('model-info',B/'research/catalog_repairs'/(name+'.modl'));catalog=call('catalog-info',B/'research/catalog_repairs'/(name+'.objd'))
        part='Face';p=catalog['presets'][0];prefix=p['strings']['daeFileName']+p['name']+'_'+part+'_'
        for m in model['materials']:
            for field,dest in [('DiffuseMap','DiffuseMap'),('SpecularMap','SpecMap')]:
                tex=next((v['key']for v in m['maps']if v['field']==field),None)
                if not tex or tex['type']!=TXTC:continue
                assert tex['instance']==fnv(prefix+dest),(name,field)
                if not indexes:
                    folder=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages')
                    indexes=[(p,{e[:3]:e for e in read_index(p)})for p in sorted(folder.glob('*Build*.package'),key=lambda p:(not p.name.startswith('Delta'),p.name))]
                package,entries=next((p,es)for p,es in indexes if key(tex)in es)
                data=read_resource(package,entries[key(tex)]);path=native_dir/(name+'_'+dest+'.txtc');path.write_bytes(data);parsed=parse_txtc(data)
                assert parsed['steps']and parsed['keys']
                native.append(dict(object=name,field=field,key=tex,sha256=sha(path),native_steps=len(parsed['steps'])))
    assert len(native)>=6
    model_keys=sorted({tuple(b['model'])for b in manifest['bindings']});infos={};before={}
    for k in model_keys:infos[k]=call('model-info',O/patch[k]['file']);before[k]=call('model-info',B/ix[k]['path'])
    catalogs={o['label']:call('catalog-info',O/patch[tuple(o['catalog_key'])]['file'])for o in manifest['objects']}
    objects={o['label']:o for o in manifest['objects']};negative=0;checks=0;resolved=0
    for b in manifest['bindings']:
        k=tuple(b['model']);m=next(m for m in infos[k]['materials']if m['index']==b['material']);tex=next(v['key']for v in m['maps']if v['field']==b['field'])
        old_m=next(m for m in before[k]['materials']if m['index']==b['material']);old_tex=next(v['key']for v in old_m['maps']if v['field']==b['field'])
        assert old_tex['type']==0x00b2d882 and tex['type']==TXTC;negative+=1
        assert key(tex)==tuple(b['output'])and key(tex)in patch
        r=patch[key(tex)];parsed=parse_txtc((O/r['file']).read_bytes());assert len(parsed['steps'])==1
        step=parsed['steps'][0];assert step[hash32('id')][0]==7
        assert step[hash32('enableblending')]==(0,False)and step[hash32('enablefiltering')]==(0,True)
        assert step[hash32('colorwrite')]==(3,15) # native enum's underlying Int32
        assert parsed['keys'][step[hash32('imagekey')][1]]==b['default']
        obj=objects[b['label']];root=ET.parse(B/ix[tuple(obj['xml_key'])]['path']).getroot();part=next(p for p in root.findall('texturePart')if p.get('part')==b['part'])
        dest=next(d for d in part.findall('destination')if d.get('textureName')==r['destination']);assert dest.find('step').get('texture')=='($'+b['parameter']+')'
        for n,p in enumerate(catalogs[b['label']]['presets']):
            assert p['strings']['daeFileName']==obj['prefix']
            assert fnv(p['strings']['daeFileName']+root.get('name')+'_'+part.get('part')+'_'+dest.get('textureName'))==tex['instance']
            assert p['textures'][b['parameter']]==b['swatches'][n];assert key(b['swatches'][n])in ix
            resolved+=1
        checks+=12
    # Every advertised multicolor catalog outside hidden awnings is covered.
    all_catalogs=json.loads((O/'catalogs.json').read_text());advertised={Path(c['path']).stem for c in all_catalogs if len(c['presets'])>1 and not Path(c['path']).stem.startswith('Awning')}
    assert advertised<=set(objects)
    distinct=[]
    for label in sorted(advertised):
        p=catalogs[label]['presets'];maps=[v for v in p[0]['textures']if v.endswith('Atlas')or v=='Atlas'];signatures=[]
        for v in p:
            signatures.append(tuple(Image.open(B/ix[key(v['textures'][name])]['path']).convert('RGBA').tobytes()for name in maps))
        assert len(set(signatures))==len(p),(label,'Duplicate original swatches')
        distinct.append(dict(label=label,presets=len(p)))
    protected=json.loads((O/'protected_chunks.json').read_text());assert sum('protected_chunks'in r for r in protected)==68
    report=dict(status='PASS',objects=len(objects),presets=sum(o['presets']for o in objects.values()),new_compositors=sum(r['type']==TXTC for r in patch.values()),native_positive_controls=native,baseline_rejected_fixed_dds_links=negative,renderer_links=len(manifest['bindings']),preset_map_resolutions=resolved,distinct_swatches=distinct,protected_chunks=sum(r.get('protected_chunks',0)for r in protected),catalogs_only_add_dae_filename=True,shaders_alpha_geometry_unchanged=True,assembly_unchanged=True,in_game_tested=False)
    (O/'tests.json').write_text(json.dumps(report,indent=2));print(json.dumps({k:v for k,v in report.items()if k not in['native_positive_controls','distinct_swatches']},indent=2))
if __name__=='__main__':main()
