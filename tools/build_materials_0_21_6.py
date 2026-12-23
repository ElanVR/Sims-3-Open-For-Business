"""Material-only correction over the accepted 0.21.5 coordinate frame.

Native Phong byte alpha-test versus podium PhongAlpha smooth transparency.
No geometry export, texture rebake, catalog, rig, slot or animation mutation.
"""
from pathlib import Path
import json, sys, subprocess, collections, copy, xml.etree.ElementTree as ET
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_orientation_0_21_5 import digest
from swatch_audit_0213_inventory import triangle_alpha_samples
O=B/'resources/generated/overlays/materials_0_21_6'
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.21.5/Elanvr_OpenForBusiness_TS3.package')
BASELINE='adaf5c8aba2d48026cb6583c648e21cf69a3fd4f11ce255f660aa6090ba3880d'
OUT=OLD.parent.parent/'Abren_Negocios_TS3_0.21.6'

def key(r):return r['type'],r['group'],r['instance']
def tgi(r):return f'{r["type"]:08X}:{r["group"]:08X}:{r["instance"]:016X}'

def main():
    lock=json.loads((B/'.project/current_resource_lock.json').read_text())
    assert lock['version']=='0.21.5' and digest(OLD)==BASELINE
    ix={key(r):r for r in lock['resources']}
    owners=json.loads((B/'.project/objects.json').read_text());host=next(o for o in owners if o['label']=='HostStand')
    hostkey=next(r['tgi']for r in host['resources']if r['tgi'].startswith('01661233:'))
    podium=B/next(r['path']for r in lock['resources']if tgi(r)==hostkey)
    before=O/'before';after=O/'after';recipes=O/'recipes'
    for p in [before,after,recipes]:p.mkdir(exist_ok=True)
    objects=json.loads((B/'local_ts3_catalog_repairs/manifest.json').read_text())['objects']
    families=[]
    for f in ['commercial_objects','shop_fixtures']:
        families+=json.loads((B/('local_ts3_'+f)/'manifest.json').read_text())['objects']
    sources={o['label']:o for o in families};commands=[];records=[]
    for o in objects:
        label=o['label'];recipe=recipes/(label+'.json')
        recipe.write_text(json.dumps([dict(name=g['name'],properties=g['properties'])for g in o['groups']]))
        for r in sources[label]['resources']:
            if r['type']not in [0x01661233,0x01d10f34]:continue
            current=ix[key(r)];source=B/current['path'];assert digest(source)==current['sha256']
            name=label+'_'+tgi(r).replace(':','_')+source.suffix;target=after/name;snapshot=before/name
            if snapshot.exists():assert digest(snapshot)==digest(source)
            else:snapshot.write_bytes(source.read_bytes())
            commands.append(['repair',str(snapshot),str(target),str(recipe),str(podium),f'{o["variants"][0]["texture"]:016X}'])
            records.append(dict(type=r['type'],group=r['group'],instance=r['instance'],label=label,file='after/'+name,before='before/'+name,previous_path=current['path'],previous_sha256=current['sha256']))
    plan=O/'commands.json';plan.write_text(json.dumps(commands))
    with(O/'native_repair.jsonl').open('w')as f:subprocess.run([str(B/'build/object_tools/MaterialRepair0216.exe'),'batch',str(plan)],stdout=f,check=True)
    runs=[json.loads(line)for line in(O/'native_repair.jsonl').read_text().splitlines()];assert len(runs)==len(records)==252
    changes=[];invariants=[]
    for r,run in zip(records,runs):
        r['sha256']=digest(O/r['file']);r['changed_materials']=run['changed_materials']
        if run['changed_materials']:
            assert r['sha256']!=r['previous_sha256'];changes.append(r)
        else:
            # A serializer may reorder unused bytes. Never ship such changes.
            invariants.append(r)
    # A catalog compositor must produce both the color and alpha destinations
    # for smooth glass, even when all presets share the same alpha mask. Keep
    # already-correct textured glass MATDs; repair their preset recipe instead.
    preset_meta={o['label']:o for o in json.loads((B/'local_ts3_surface_repairs_0_21_3/specular/manifest.json').read_text())['objects']}
    compositors=[];compositor_checks=0
    for o in objects:
        if not any(g['properties'].get('stdMatAlphaBlendMode')=='blend'for g in o['groups']):continue
        k=(0x0333406c,0,preset_meta[o['label']]['private_complate']);current=ix[k];raw=(B/current['path']).read_bytes();tree=ET.fromstring(raw);saved=copy.deepcopy(tree);added=0
        for part in tree.findall('texturePart'):
            diffuse=part.find("destination[@textureName='DiffuseMap']");assert diffuse is not None
            alpha=part.find("destination[@textureName='AlphaMap']")
            if alpha is None:
                alpha=copy.deepcopy(diffuse);alpha.set('textureName','AlphaMap');part.append(alpha);added+=1
            normalized=copy.deepcopy(alpha);normalized.set('textureName','DiffuseMap')
            assert ET.tostring(normalized)==ET.tostring(diffuse),'Alpha compositor must copy identical RGBA from the selected preset'
            compositor_checks+=1
        if not added:continue
        # Remove only the additions and independently prove all original XML
        # elements/attributes/draw operations remained structurally identical.
        check=copy.deepcopy(tree)
        for a,z in zip(saved.findall('texturePart'),check.findall('texturePart')):
            if a.find("destination[@textureName='AlphaMap']")is None:z.remove(z.find("destination[@textureName='AlphaMap']"))
        assert ET.tostring(check)==ET.tostring(saved)
        name=o['label']+f'_{k[0]:08X}_{k[1]:08X}_{k[2]:016X}.xml';snapshot=before/name;target=after/name
        if snapshot.exists():assert snapshot.read_bytes()==raw
        else:snapshot.write_bytes(raw)
        target.write_bytes(ET.tostring(tree,encoding='utf-8'))
        compositors.append(dict(type=k[0],group=k[1],instance=k[2],label=o['label'],file='after/'+name,before='before/'+name,previous_path=current['path'],previous_sha256=current['sha256'],sha256=digest(target),added_alpha_destinations=added))
    manifest=dict(version='0.21.6',baseline_sha256=BASELINE,resources=changes+compositors,unchanged_models=invariants,objects_reviewed=len(objects),models_reviewed=len(records),podium_reference=str(podium),podium_sha256=digest(podium),native_game_executed=False)
    (O/'manifest.json').write_text(json.dumps(manifest,indent=2))
    verify=[]
    for r in changes:verify.append(['verify-append',str(O/r['before']),str(O/r['file'])])
    plan=O/'verify_commands.json';plan.write_text(json.dumps(verify))
    with(O/'native_verification.jsonl').open('w')as f:subprocess.run([str(B/'build/object_tools/MaterialRepair0216.exe'),'batch',str(plan)],stdout=f,check=True)
    parsed={r['file']:json.loads(line)for r,line in zip(changes,(O/'native_verification.jsonl').read_text().splitlines())}
    checks=0;categories=collections.Counter()
    for r in changes:
        o=next(o for o in objects if o['label']==r['label']);draws=parsed[r['file']]['parsed']['materials'];assert len(draws)==len(o['groups'])
        for draw,g in zip(draws,o['groups']):
            p=g['properties'];body=draw['body'];fields={v['field']:v['value']for v in body['fields']};blend=p.get('stdMatAlphaBlendMode','none')=='blend';cutout=p.get('stdMatAlphaTestEnabled')=='1'
            if blend:
                assert body['shader']=='PhongAlpha';assert fields['DiffuseMap']['key']==fields['AlphaMap']['key']
                assert fields['DiffuseMap']['key']['instance']==o['variants'][0]['texture'];assert fields['Diffuse']==[.8,.8,.8,1]
                assert fields['AlphaMaskThreshold']==[0]and fields['Transparency']==[1]
                categories['smooth_transparency']+=1;checks+=6
            elif cutout:
                assert body['shader']=='Phong'and'AlphaMap'not in fields
                assert fields['AlphaMaskThreshold']==[float(p.get('stdMatAlphaRefValue',127))];categories['depth_tested_cutout']+=1;checks+=2
    samples=[]
    for o in objects:
        if not any(g['properties'].get('stdMatAlphaBlendMode')=='blend'for g in o['groups']):continue
        for n,v in enumerate(o['variants']):
            tex=ix[0x00b2d882,0,v['texture']];data=(B/tex['path']).read_bytes()
            for row in triangle_alpha_samples(o['label'],v,data):
                # Existing DXT cutout edges may differ at a few interpolated samples.
                # Smooth glass must match everywhere; cutouts keep their DDS bytes.
                assert row['mae']<.02 and (row['above_01']==0 if row['category']=='blend' else row['above_01']/row['samples']<.01),(o['label'],n,row)
                samples.append(dict(label=o['label'],variant=n,texture_sha256=tex['sha256'],**row));checks+=1
    (O/'alpha_samples.json').write_text(json.dumps(samples,indent=2))
    native=json.loads((O/'native_shader/evidence.json').read_text())
    phong=next(p for p in native['programs']if p['shader']=='Phong')
    assert any(p['field']=='AlphaMaskThreshold'for p in phong['parameters'])and'texkill'in(O/'native_shader'/phong['assembly']).read_text()
    pha=next(p for p in native['programs']if p['shader']=='PhongAlpha')
    assert not any(p['field']=='AlphaMaskThreshold'for p in pha['parameters'])
    assert digest(podium)==manifest['podium_sha256'];checks+=3
    report=dict(status='PASS',objects_reviewed=len(objects),models_reviewed=len(records),changed_models=len(changes),changed_materials=sum(r['changed_materials']for r in changes),repaired_preset_compositors=len(compositors),compositor_checks=compositor_checks,assertions=checks,categories=categories,alpha_sample_variants=len({(r['label'],r['variant'])for r in samples}),sampled_points=sum(r['samples']for r in samples),non_material_chunks_preserved=sum(v['non_material_chunks_preserved']for v in parsed.values()),appended_private_dds_references=sum(v['appended_dds_references']for v in parsed.values()),podium_unchanged=True,geometry_orientation_slots_rigs_animations_unchanged=True,native_game_executed=False)
    (O/'audit.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))

if __name__=='__main__':main()
