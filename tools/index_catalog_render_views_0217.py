"""Expose the new overlay beside each object's historical model resources."""
from pathlib import Path
import sys,json,os,collections
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_catalog_render_0_21_7 import O
from build_catalog_render_0_21_7 import OUT

def main():
    stage=json.loads((O/'manifest.json').read_text());release=json.loads((OUT/'manifest.json').read_text())
    objects=json.loads((B/'.project/objects.json').read_text());bylabel={r['label']:r for r in objects};owned=collections.defaultdict(list)
    for r in stage['resources']:
        if r['type']!=0x6b20c4f3:owned[r['label']].append(r);continue
        label=r['label']
        if 'rotate360'in label:owners=['CarDisplay']
        elif 'food_freezer'in label:owners=['FoodShrine','FoodTemple']
        elif 'bandATron_use_machine'in label:owners=['TicketMachine']
        else:owners=['Ticket']
        for owner in owners:owned[owner].append(r)
    view_plan=dict(project=str(B),external_store=str(O.resolve()),files=[],junctions=[])
    for label,rows in owned.items():
        obj=bylabel[label];home=B/obj['folder'];revision=home/'revisions/0.21.7';revision.mkdir(parents=True,exist_ok=True)
        target=O.resolve()/'object_views'/obj['folder']/'0.21.7';target.mkdir(parents=True,exist_ok=True)
        junction=(revision/'assets').relative_to(B).as_posix();view_plan['junctions'].append(dict(path=junction,target=str(target)))
        records=[]
        for r in rows:
            source=(O/r['file']).resolve();name=r['label']+source.suffix
            view_plan['files'].append(dict(path=str(target/name),target=str(source),sha256=r['sha256']))
            records.append(dict(tgi=f'{r["type"]:08X}:{r["group"]:08X}:{r["instance"]:016X}',file='assets/'+name,sha256=r['sha256']))
        data=dict(version='0.21.7',role='active_material_override',resources=records,base_resources_unchanged_if_not_listed=True)
        data['baseline_version']='0.21.6'
        if (revision.parent/'0.21.6/manifest.json').exists():data['inherits']='../0.21.6/manifest.json'
        elif (revision.parent/'0.21.5/manifest.json').exists():data['inherits']='../0.21.5/manifest.json'
        (revision/'manifest.json').write_text(json.dumps(data,indent=2),encoding='utf8')
        links='\n'.join('- ['+r['file']+']('+r['file']+')'for r in records)
        (revision/'README.md').write_text('# '+label+' — materiales 0.21.7\n\nOverrides exactos del paquete nuevo. Los recursos que no aparecen aquí mantienen la versión base de este objeto. Los archivos enlazan el staging verificado, sin copiar las imágenes ni modificar los snapshots originales.\n\n'+links+'\n',encoding='utf8')
        obj['active_revision']=dict(version='0.21.7',folder=(revision.relative_to(B)).as_posix(),manifest=(revision/'manifest.json').relative_to(B).as_posix())
        (home/'object.json').write_text(json.dumps(obj,indent=2),encoding='utf8')
        page=home/'README.md';text=page.read_text(encoding='utf8')
        if 'revisions/0.21.7/README.md'not in text:page.write_text(text+'\n## Revisión activa\n\n[Corrección de materiales 0.21.7](revisions/0.21.7/README.md).\n',encoding='utf8')
    (B/'.project/objects.json').write_text(json.dumps(objects,indent=2),encoding='utf8')
    (B/'.project/catalog_render_views_pending.json').write_text(json.dumps(view_plan,indent=2),encoding='utf8')
    lock=json.loads((B/'.project/current_resource_lock.json').read_text());updates={(r['type'],r['group'],r['instance']):r for r in stage['resources']}
    for r in lock['resources']:
        k=(r['type'],r['group'],r['instance'])
        if k in updates:
            u=updates[k];p=O/u['file'];r.update(path=p.relative_to(B).as_posix(),sha256=u['sha256'],size=p.stat().st_size)
        elif r['type']==0x073faa07:
            p=O/'Script_0.21.7.bin';u=next(c for c in release['changed']if c['type']==0x073faa07);r.update(path=p.relative_to(B).as_posix(),sha256=u['sha256'],size=p.stat().st_size)
    lock['version']='0.21.7';lock['package_sha256']=release['package_sha256']
    (B/'.project/current_resource_lock.json').write_text(json.dumps(lock,indent=2),encoding='utf8')
    (B/'.project/current_release.json').write_text(json.dumps(dict(version='0.21.7',package=str(OUT/'Elanvr_OpenForBusiness_TS3.package'),sha256=release['package_sha256'],asset_manifest=str(O/'manifest.json'),in_game_tested=False),indent=2),encoding='utf8')
    print('New asset views:',len(view_plan['files']),'files across',len(owned),'object revisions')

if __name__=='__main__':main()
