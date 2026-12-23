"""Bind catalog recolors to native TXTC outputs, using TS3's own serializer.

Only MATD diffuse/specular references and the catalog's daeFileName change.
All geometry, shader fields, alpha policy, swatch atlases and gameplay stay exact.
"""
from pathlib import Path
import json,sys,subprocess,hashlib,xml.etree.ElementTree as ET,collections
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from package_mod import fnv
O=Path('D:/TS3_Modding_Build/OFB/swatch_binding_0_25_1')
TOOL=B/'build/object_tools/SwatchBindingTool0251.exe'
TXTC=0x033a1435
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def key(r):return r['type'],r['group'],r['instance']
def call(*args):return json.loads(subprocess.check_output([str(TOOL),*map(str,args)],text=True))
def main():
    lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'));ix={key(r):r for r in lock['resources']}
    for r in ix.values():assert sha(B/r['path'])==r['sha256'],r['path']
    sources={o['label']:o for kind in ['commercial_objects','shop_fixtures'] for o in json.loads((B/('local_ts3_'+kind)/'manifest.json').read_text(encoding='utf8'))['objects']}
    catalogs=json.loads((O/'catalogs.json').read_text());catalogs={Path(c['path']).stem:c for c in catalogs}
    records=[];commands=[];exports={};bindings=[];audits=[]
    for sub in ['before','after','recipes']:(O/sub).mkdir(exist_ok=True)
    def prepare(k,label,ext):
        old=ix[k];source=B/old['path'];name=label+'_'+f'{k[0]:08X}_{k[1]:08X}_{k[2]:016X}'+ext
        before=O/'before'/name;after=O/'after'/name
        if before.exists():assert sha(before)==old['sha256']
        else:before.write_bytes(source.read_bytes())
        records.append(dict(type=k[0],group=k[1],instance=k[2],label=label,before='before/'+name,file='after/'+name,previous_path=old['path'],previous_sha256=old['sha256']))
        return before,after
    for label,source in sources.items():
        if label.startswith('Awning'):continue # hidden construction-tool products remain static
        catalog=catalogs[label];presets=catalog['presets'];assert presets
        xmlkey=key(presets[0]['xml']);root=ET.parse(B/ix[xmlkey]['path']).getroot();parts=root.findall('texturePart')
        if not parts:continue
        family=next((f for f in ['ClubCounter','LoftCounter'] if label.startswith(f)),label)
        model=next(r for r in sources[family]['resources']if r['type']==0x01661233)
        group=model['instance']&0xffffffff;prefix='ElanvrOFB_'+family
        model_resources=[r for r in source['resources']if r['type']in[0x01661233,0x01d10f34]]
        own_parts={p.attrib['part']:p for p in parts if p.attrib['part'].startswith('ofbPart.'+label+'.')}
        if not own_parts:
            assert len(presets)==1,(label,'Recolorable object has no mutable draw targets')
            continue
        for resource in model_resources:
            old=ix[key(resource)];info=call('model-info',B/old['path']);rows=[]
            for material in info['materials']:
                target=next((p for p in own_parts if hash32(p)==material['name']),None)
                if target is None:continue
                destinations=own_parts[target].findall('destination');assert {d.attrib['textureName']for d in destinations}=={'DiffuseMap','SpecMap'}
                row=dict(material=material['index'])
                for dest in destinations:
                    output=dest.attrib['textureName'];field='DiffuseMap'if output=='DiffuseMap'else'SpecularMap'
                    steps=dest.findall('step');assert len(steps)==1 and steps[0].attrib['type']=='DrawImage'
                    parameter=steps[0].attrib['texture'];assert parameter.startswith('($')and parameter.endswith(')');parameter=parameter[2:-1]
                    maps={m['field']:m['key']for m in material['maps']};default=presets[0]['textures'][parameter]
                    if field not in maps:
                        assert field=='SpecularMap'and material['shader']=='FullBright',(label,material['index'],material['shader'],field,'Missing baseline map')
                        continue
                    assert maps[field]==default,(label,field,'Baseline atlas differs from preset zero')
                    name=prefix+root.attrib['name']+'_'+target+'_'+output;instance=fnv(name);k=TXTC,group,instance
                    if k not in exports:
                        filename=f'after/{label}_{TXTC:08X}_{group:08X}_{instance:016X}.txtc'
                        exports[k]=dict(type=TXTC,group=group,instance=instance,label=label,file=filename,source=default,name=name,part=target,destination=output,parameter=parameter)
                    assert exports[k]['source']==default
                    row[field]=dict(group=group,instance=f'{instance:016X}')
                    bindings.append(dict(label=label,model=key(resource),material=material['index'],field=field,part=target,output=key(exports[k]),parameter=parameter,default=default,swatches=[p['textures'][parameter]for p in presets]))
                rows.append(row)
            assert len(rows)==len(own_parts),(label,len(rows),len(own_parts))
            recipe=O/'recipes'/(label+Path(old['path']).suffix+'.json');recipe.write_text(json.dumps(rows))
            before,after=prepare(key(resource),label,Path(old['path']).suffix);commands.append(['model',str(before),str(after),str(recipe)])
        resource=next(r for r in source['resources']if r['type']==0x319e4f1d)
        before,after=prepare(key(resource),label,'.objd');commands.append(['catalog',str(before),str(after),prefix])
        audits.append(dict(label=label,family=family,prefix=prefix,group=group,presets=len(presets),parts=list(own_parts),catalog_key=key(resource),xml_key=xmlkey))
    plan=O/'commands.json';plan.write_text(json.dumps(commands))
    result=subprocess.run([str(TOOL),'batch',str(plan)],capture_output=True,text=True,check=True);(O/'protected_chunks.json').write_text(json.dumps([json.loads(l)for l in result.stdout.splitlines()],indent=2))
    export_plan=O/'native/exports.tsv';export_plan.write_text('\n'.join(str(O/r['file'])+'\t'+f'key:{r["source"]["type"]:08X}:{r["source"]["group"]:08X}:{r["source"]["instance"]:016X}'for r in exports.values()))
    subprocess.run([str(O/'native/NativeCompositorOracle0251.exe'),str(B/'local_refs'),str(export_plan)],check=True)
    records+=list(exports.values())
    for r in records:r['sha256']=sha(O/r['file'])
    manifest=dict(version='0.25.1',baseline_sha256=lock['package_sha256'],resources=records,objects=audits,bindings=bindings,native_serializer_sha256=sha(B/'local_refs/Sims3Metadata.dll'),assembly_unchanged=True,in_game_tested=False)
    (O/'manifest.json').write_text(json.dumps(manifest,indent=2));print(json.dumps(dict(objects=len(audits),presets=sum(a['presets']for a in audits),resources=len(records),new_compositors=len(exports),bindings=len(bindings))))
def hash32(s):
    h=0x811c9dc5
    for c in s.lower().encode():h=((h*0x1000193)^c)&0xffffffff
    return h
if __name__=='__main__':main()
