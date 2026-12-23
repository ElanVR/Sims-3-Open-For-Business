"""Index the installed awning orientation, preserving the accepted 0.27.0 UI."""
from pathlib import Path
import collections
import json
import os
import subprocess
from prepare_awning_0271 import B, O, VERSION, sha


def key(row):
    return row['type'], row['group'], row['instance']


def junction(path, target, views):
    path.parent.mkdir(parents=True, exist_ok=True)
    target.mkdir(parents=True, exist_ok=True)
    if not path.exists():
        subprocess.run(['cmd', '/c', 'mklink', '/J', str(path), str(target)], capture_output=True, check=True)
    assert os.path.samefile(path, target)
    row = dict(path=path.relative_to(B).as_posix(), target=str(target))
    if row not in views['junctions']:
        views['junctions'].append(row)


def main():
    release = O / 'candidate'
    manifest = json.loads((O / 'manifest.json').read_text())
    package = json.loads((release / 'manifest.json').read_text())
    installation = json.loads((release / 'installation.json').read_text(encoding='utf-8-sig'))
    assert installation['version'] == VERSION and installation['game_was_closed']
    assert sha(Path(installation['installed_package'])) == installation['installed_sha256'] == package['package_sha256']
    assert sha(release / 'Elanvr_OpenForBusiness_TS3.package') == package['package_sha256']
    views = json.loads((B / '.project/asset_views.json').read_text())
    prefix = 'resources/generated/overlays/awning_orientation_0_27_1/'
    junction(B / prefix, O, views)
    lock = json.loads((O / 'baseline/current_resource_lock.json').read_text())
    patches = {key(row): row for row in package['patches']}
    changes = 0
    for row in lock['resources']:
        patch = patches.get(key(row))
        if patch:
            row.update(path=prefix + patch['file'], size=patch['size'], sha256=patch['sha256'])
            changes += 1
    assert changes == len(patches) == package['changed_existing_resources'] and len(lock['resources']) == 3942
    lock.update(version=VERSION, package_sha256=package['package_sha256'])
    (B / '.project/current_resource_lock.json').write_text(json.dumps(lock, indent=2), encoding='utf8')
    objects = json.loads((B / '.project/objects.json').read_text())
    bylabel = {row['label']: row for row in objects}
    owned = collections.defaultdict(list)
    for row in manifest['resources']:
        label = row['label']
        assert label.startswith('AwningTool'), label
        style = int(label[len('AwningTool'):len('AwningTool') + 2])
        owned['Awning' + str(style * 7 + 5).zfill(3)].append(row)
    assert len(owned) == 13
    for label, rows in owned.items():
        obj = bylabel[label]
        home = B / obj['folder']
        revision = home / 'revisions' / VERSION
        store = O / 'object_views' / label
        junction(revision / 'assets', store, views)
        records = []
        for row in rows:
            source = O / row['file']
            name = f'{row["type"]:08X}_{row["group"]:08X}_{row["instance"]:016X}' + source.suffix
            piece = row['label'][len('AwningTool') + 2:]
            target = store / piece / name
            target.parent.mkdir(parents=True, exist_ok=True)
            if not target.exists():
                os.link(source, target)
            assert os.path.samefile(source, target) and sha(target) == row['sha256']
            view = dict(path=str(target), target=str(source), sha256=row['sha256'])
            if view not in views['files']:
                views['files'].append(view)
            records.append(dict(label=row['label'], piece=piece, tgi=f'{row["type"]:08X}:{row["group"]:08X}:{row["instance"]:016X}', file='assets/' + piece + '/' + name, sha256=row['sha256']))
        metadata = dict(version=VERSION, role='awning_tool_native_frame',
            previous_active_revision=obj.get('active_revision'), tool_parts=sorted({r['piece'] for r in records}), resources=records,
            base_resources_unchanged_if_not_listed=True)
        (revision / 'manifest.json').write_text(json.dumps(metadata, indent=2), encoding='utf8')
        (revision / 'README.md').write_text('# ' + label + ' — orientación 0.27.1\n\n'
            'Las piezas internas comparten COORDINATES con los módulos anteriores; sus conexiones se orientan hacia los vecinos y las paredes. Las superficies previas migran su dirección una sola vez al cargar. '
            'Los assets de las seis piezas se agrupan por nombre dentro de `assets/`; no cambian el Tile anterior. '
            'Se conservan materiales, colores, rigs, UI y recursos no enumerados.\n', encoding='utf8')
        obj['active_revision'] = dict(version=VERSION, folder=revision.relative_to(B).as_posix(), manifest=(revision / 'manifest.json').relative_to(B).as_posix())
        (home / 'object.json').write_text(json.dumps(obj, indent=2), encoding='utf8')
        page = home / 'README.md'
        text = page.read_text(encoding='utf8')
        link = 'revisions/' + VERSION + '/README.md'
        if link not in text:
            page.write_text(text + '\n[Orientación de toldos 0.27.1](' + link + ').\n', encoding='utf8')
    (B / '.project/objects.json').write_text(json.dumps(objects, indent=2), encoding='utf8')
    (B / '.project/asset_views.json').write_text(json.dumps(views, indent=2), encoding='utf8')
    current = json.loads((O / 'baseline/current_release.json').read_text())
    current.update(version=VERSION, candidate=True, package=str(release / 'Elanvr_OpenForBusiness_TS3.package'),
        sha256=package['package_sha256'], assembly_version=VERSION + '.0',
        asset_manifest=str(O / 'manifest.json'), installation=installation,
        awning_status='user_confirmed_0.27.0_tool_preserved_orientation_pending_validation',
        awning_orientation_status='native_frame_and_neighbour_direction_corrected_pending_render', in_game_tested=False)
    (B / '.project/current_release.json').write_text(json.dumps(current, indent=2), encoding='utf8')
    page = B / 'README.md'
    text = page.read_text(encoding='utf8')
    start = text.index('Entrega actual:')
    end = text.index('\n', start)
    page.write_text(text[:start] + 'Entrega actual: **0.27.1 candidata**, [orientación de toldos](docs/TOLDOS_0_27_1.md). '
        'La herramienta 0.27.0 fue confirmada por el usuario; falta comprobar visualmente la orientación corregida. '
        '`.project/current_release.json` registra la instalación.' + text[end:], encoding='utf8')
    print('0.27.1 indexed after installation; ' + str(changes) + ' replacements; 13 awning style revisions; accepted UI metadata preserved.')


if __name__ == '__main__':
    main()
