"""Organize salon assets and activate the release only after verified installation."""
import json
import os
from pathlib import Path
from package_salon_0280 import B,O,sha
from index_awning_0271 import junction

def category(t):
    return {0x1661233:'models/render',0x1d10f34:'models/render',0x8eaf13de:'models/rig',
        0xd382bf57:'models/placement',0xd3044521:'models/placement',0x736884f1:'models/references',
        0xb2d882:'textures/diffuse',0x319e4f1d:'catalog/definitions',0x2dc343f:'catalog/bindings',
        0x333406c:'materials/compositors',0x33a1435:'materials/compositors',
        0x341acc9:'materials/compositors'}.get(t,'resources')

def views():
    plan=json.loads((B/'.project/asset_views.json').read_text())
    objects=json.loads((B/'.project/objects.json').read_text())
    manifest=json.loads((O/'objects/manifest.json').read_text())
    prefix='resources/generated/overlays/salon_0_28_0/'
    junction(B/prefix,O,plan)
    folders={'SalonChair':'salon_chair','SalonScissors':'scissors',
             'SalonPowderPuff':'powder_puff','SalonHandMirror':'hand_mirror'}
    index=B/'docs/OBJECT_INDEX.md'
    indextext=index.read_text(encoding='utf8')
    for obj in manifest['objects']:
        label=obj['label'];home=B/'modules/services/objects'/folders[label]
        home.mkdir(parents=True,exist_ok=True)
        store=O/'object_views'/label
        records=[]
        for row in obj['resources']:
            group=category(row['type']);source=O/'objects'/row['file']
            name=f'{row["type"]:08X}_{row["group"]:08X}_{row["instance"]:016X}'+source.suffix
            target=store/group/name;target.parent.mkdir(parents=True,exist_ok=True)
            if not target.exists():os.link(source,target)
            assert os.path.samefile(source,target) and sha(source)==row['sha256']
            link=dict(path=str(target),target=str(source),sha256=row['sha256'])
            if link not in plan['files']:plan['files'].append(link)
            records.append(dict(tgi=f'{row["type"]:08X}:{row["group"]:08X}:{row["instance"]:016X}',
                category=group,sha256=row['sha256'],package_source=prefix+'objects/'+row['file']))
        for group in {category(row['type'])for row in obj['resources']}:junction(home/group,store/group,plan)
        for name,group in [(label+'.json','source/geometry'),(label+'.skin.json','models/rig'),(label+'.slots.json','models/placement')]:
            source=O/'objects'/name
            if source.exists():
                target=store/group/name;target.parent.mkdir(parents=True,exist_ok=True)
                if not target.exists():os.link(source,target)
                junction(home/group,store/group,plan)
                link=dict(path=str(target),target=str(source),sha256=sha(source))
                if link not in plan['files']:plan['files'].append(link)
        if label=='SalonChair':junction(home/'animations/library',O/'animations',plan)
        metadata=dict(label=label,folder=home.relative_to(B).as_posix(),business='services',
            script_class=obj['script_class'],scripts=['modules/services/objects/salon_chair/scripts/SalonChair.cs']if label=='SalonChair'else['modules/services/logic/SalonAnimation.cs'],
            resources=records,visible_in_catalog=obj['visible_in_catalog'],price=obj['price'],
            source_manifest=prefix+'objects/manifest.json',swatches=obj.get('swatches'),version='0.28.0')
        existing=next((r for r in objects if r['label']==label),None)
        if existing is None:objects.append(metadata)
        else:existing.update(metadata)
        (home/'object.json').write_text(json.dumps(metadata,indent=2),encoding='utf8')
        (home/'README.md').write_text('# '+label+' — peluquería\n\n'
            +('Centro de maquillaje «Patito feo», original de TS2. Cuatro swatches y precio §1200. '
              if label=='SalonChair'else'Accesorio privado sincronizado de la peluquería. No aparece en Comprar ni en la colección. ')
            +'Los recursos se agrupan en modelos, texturas, materiales, catálogo y fuente. '
            +'`object.json` registra TGI, procedencia y SHA. La biblioteca compartida de animaciones está en la silla.\n\n'
            +'[Uso y verificaciones](../../../../docs/PELUQUERIA_0_28_0.md).\n',encoding='utf8')
        if folders[label] not in indextext:indextext+='\n| services | '+label+' | ['+metadata['folder']+'](../'+metadata['folder']+'/README.md) | '+str(len(records))+' |'
    plan['object_count']=len(objects)
    (B/'.project/objects.json').write_text(json.dumps(objects,indent=2),encoding='utf8')
    (B/'.project/asset_views.json').write_text(json.dumps(plan,indent=2),encoding='utf8')
    index.write_text(indextext+'\n',encoding='utf8')

def main():
    views()
    release=O/'candidate'
    installed=json.loads((release/'installation.json').read_text(encoding='utf-8-sig'))
    package=json.loads((release/'manifest.json').read_text())
    assert installed['version']=='0.28.0' and installed['game_was_closed']
    assert sha(installed['installed_package'])==installed['installed_sha256']==package['package_sha256']
    lock=json.loads((O/'baseline/current_resource_lock.json').read_text())
    prefix='resources/generated/overlays/salon_0_28_0/'
    patches={(r['type'],r['group'],r['instance']):r for r in package['patches']}
    found=set()
    for row in lock['resources']:
        key=row['type'],row['group'],row['instance']
        if key in patches:
            patch=patches[key];row.update(path=prefix+patch['file'],size=patch['size'],sha256=patch['sha256']);found.add(key)
    assert len(found)==1
    for key,row in patches.items():
        if key not in found:lock['resources'].append(dict(type=key[0],group=key[1],instance=key[2],path=prefix+row['file'],size=row['size'],sha256=row['sha256']))
    assert len(lock['resources'])==package['resources']
    lock.update(version='0.28.0',package_sha256=package['package_sha256'])
    (B/'.project/current_resource_lock.json').write_text(json.dumps(lock,indent=2),encoding='utf8')
    current=json.loads((O/'baseline/current_release.json').read_text())
    current.update(version='0.28.0',candidate=True,package=str(release/'Elanvr_OpenForBusiness_TS3.package'),
        sha256=package['package_sha256'],assembly_version='0.28.0.0',asset_manifest=str(O/'manifest.json'),
        installation=installed,salon_status='local_gate_passed_native_game_validation_pending',in_game_tested=False)
    (B/'.project/current_release.json').write_text(json.dumps(current,indent=2),encoding='utf8')
    page=B/'README.md';text=page.read_text(encoding='utf8');a=text.index('Entrega actual:');z=text.index('\n',a)
    text=text[:a]+'Entrega actual: **0.28.0 candidata**, [peluquería](docs/PELUQUERIA_0_28_0.md). Verificación local completada; comprobación dentro de TS3 pendiente. `.project/current_release.json` registra la instalación.'+text[z:]
    text=text.replace('167 objetos y variantes','171 objetos y variantes');page.write_text(text,encoding='utf8')
    print('Salon 0.28.0 indexed: four objects, private resources, original release assets preserved.')

if __name__=='__main__':main()
