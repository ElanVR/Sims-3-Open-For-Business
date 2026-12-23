"""Index scoped overrides under their object owners without moving frozen assets."""
from pathlib import Path
import json,os,subprocess,collections
from build_commercial_motion_0253 import B,O,key
R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.25.3')
PREFIX='resources/generated/overlays/commercial_motion_0_25_3/'

def junction(path,target,views):
    path.parent.mkdir(parents=True,exist_ok=True)
    if not path.exists():subprocess.run(['cmd','/c','mklink','/J',str(path),str(target)],capture_output=True,check=True)
    assert os.path.samefile(path,target)
    row=dict(path=path.relative_to(B).as_posix(),target=str(target))
    if row not in views['junctions']:views['junctions'].append(row)

def main():
    release=json.loads((R/'manifest.json').read_text());stage=json.loads((O/'manifest.json').read_text());views=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'))
    junction(B/PREFIX,O,views);objects=json.loads((B/'.project/objects.json').read_text(encoding='utf8'));bylabel={o['label']:o for o in objects};owned=collections.defaultdict(list)
    for r in stage['resources']:
        labels=['CarDisplay']if r['label'].startswith('CarDisplay')else(['FoodShrine','FoodTemple']if 'Case' in r['label']else['GazeEase','VeggiStuf','PoleAir'])
        for label in labels:owned[label].append(r)
    for label,rows in owned.items():
        obj=bylabel[label];home=B/obj['folder'];revision=home/'revisions/0.25.3';revision.mkdir(parents=True,exist_ok=True)
        target=O/'object_views'/obj['folder']/'0.25.3';target.mkdir(parents=True,exist_ok=True);junction(revision/'assets',target,views);records=[]
        for r in rows:
            source=O/r['file'];dest=target/source.name
            if not dest.exists():os.link(source,dest)
            assert os.path.samefile(source,dest)
            v=dict(path=str(dest),target=str(source),sha256=r['sha256'])
            if v not in views['files']:views['files'].append(v)
            records.append(dict(tgi=f'{r["type"]:08X}:{r["group"]:08X}:{r["instance"]:016X}',file='assets/'+source.name,sha256=r['sha256']))
        previous=obj.get('active_revision')
        if previous and previous.get('version')=='0.25.3':previous=json.loads((revision/'manifest.json').read_text())['inherits']
        data=dict(version='0.25.3',role='motion_and_bulbs',inherits=previous,resources=records,base_resources_unchanged_if_not_listed=True)
        (revision/'manifest.json').write_text(json.dumps(data,indent=2),encoding='utf8')
        (revision/'README.md').write_text('# '+label+' — animaciones 0.25.3\n\nCorrecciones acotadas de orientación/giro/bombillas. Presets, patrones y compositores 0.25.2 conservados. Consulta manifest.json y docs/ANIMACIONES_Y_VENTA_0_25_3.md.\n',encoding='utf8')
        obj['active_revision']=dict(version='0.25.3',folder=revision.relative_to(B).as_posix(),manifest=(revision/'manifest.json').relative_to(B).as_posix());(home/'object.json').write_text(json.dumps(obj,indent=2),encoding='utf8')
        p=home/'README.md';s=p.read_text(encoding='utf8')
        if 'revisions/0.25.3/README.md'not in s:p.write_text(s+'\n[Animaciones 0.25.3](revisions/0.25.3/README.md).\n',encoding='utf8')
    (B/'.project/objects.json').write_text(json.dumps(objects,indent=2),encoding='utf8');(B/'.project/asset_views.json').write_text(json.dumps(views,indent=2),encoding='utf8')
    lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'));patches={key(r):r for r in stage['resources']};patches[key(release['script_resource'])]=release['script_resource']
    assert len(patches)==9
    for r in lock['resources']:
        if key(r)in patches:
            u=patches[key(r)];r.update(path=PREFIX+u['file'],size=(O/u['file']).stat().st_size,sha256=u['sha256'])
    assert len(lock['resources'])==3942;lock.update(version='0.25.3',package_sha256=release['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,indent=2),encoding='utf8')
    current=dict(version='0.25.3',package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=release['package_sha256'],asset_manifest=str(B/PREFIX/'manifest.json'),in_game_tested=False,assembly_version='0.25.3.0')
    if(R/'installation.json').exists():current['installation']=json.loads((R/'installation.json').read_text(encoding='utf-8-sig'))
    else:current['installed_version']='0.25.2'
    (B/'.project/current_release.json').write_text(json.dumps(current,indent=2),encoding='utf8')
    p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\n',start);p.write_text(s[:start]+'Entrega actual: **0.25.3 candidata**, [animaciones, plataforma y mercancía en venta](docs/ANIMACIONES_Y_VENTA_0_25_3.md). Conserva los swatches 0.25.2 confirmados en juego. `.project/current_release.json` registra la instalación; falta validar estos cambios dentro de TS3.'+s[end:],encoding='utf8')
    print('0.25.3 indexed:',len(owned),'object revisions;',sum(map(len,owned.values())),'asset views; 3942 resources')

if __name__=='__main__':main()
