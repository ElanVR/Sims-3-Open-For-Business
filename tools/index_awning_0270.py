"""Index an installed awning candidate without replacing other accepted metadata."""
from pathlib import Path
import json
import os
import subprocess
from prepare_awning_0270 import B, O, VERSION, sha


def main():
    release = O / 'candidate'
    manifest = json.loads((O / 'manifest.json').read_text())
    package = json.loads((release / 'manifest.json').read_text())
    installation = json.loads((release / 'installation.json').read_text(encoding='utf-8-sig'))
    assert installation['version'] == VERSION and installation['game_was_closed']
    assert sha(Path(installation['installed_package'])) == installation['installed_sha256'] == package['package_sha256']
    views = json.loads((B / '.project/asset_views.json').read_text())
    prefix = 'resources/generated/overlays/awning_0_27_0/'
    for path, target in [(B / prefix, O),
            (B / 'ui/awning_tool/layouts/revisions/0.27.0/packaged', O / 'ui')]:
        path.parent.mkdir(parents=True, exist_ok=True)
        if not path.exists():
            subprocess.run(['cmd', '/c', 'mklink', '/J', str(path), str(target)], capture_output=True, check=True)
        assert os.path.samefile(path, target)
        row = dict(path=path.relative_to(B).as_posix(), target=str(target))
        if row not in views['junctions']:
            views['junctions'].append(row)
    (B / '.project/asset_views.json').write_text(json.dumps(views, indent=2), encoding='utf8')
    lock = json.loads((O / 'baseline/current_resource_lock.json').read_text())
    patches = {(r['type'], r['group'], r['instance']): r for r in package['patches']}
    changes = 0
    for row in lock['resources']:
        patch = patches.get((row['type'], row['group'], row['instance']))
        if patch:
            row.update(path=prefix + patch['file'], size=patch['size'], sha256=patch['sha256'])
            changes += 1
    assert changes == 3 and len(lock['resources']) == 3942
    lock.update(version=VERSION, package_sha256=package['package_sha256'])
    (B / '.project/current_resource_lock.json').write_text(json.dumps(lock, indent=2), encoding='utf8')
    ui = json.loads((B / 'ui/awning_tool/assets.json').read_text())
    labels = {r['label'] for r in manifest['resources']}
    ui['resources'] = [r for r in ui['resources'] if r['label'] not in labels] + manifest['resources']
    ui.update(version=VERSION, documentation='../../docs/TOLDOS_0_27_0.md',
              current_layouts='layouts/revisions/0.27.0/packaged/')
    (B / 'ui/awning_tool/assets.json').write_text(json.dumps(ui, indent=2), encoding='utf8')
    current = json.loads((O / 'baseline/current_release.json').read_text())
    current.update(version=VERSION, candidate=True, package=str(release / 'Elanvr_OpenForBusiness_TS3.package'),
        sha256=package['package_sha256'], assembly_version=VERSION + '.0',
        asset_manifest=str(O / 'manifest.json'), installation=installation,
        awning_status='real_layout_ids_and_native_history_fixed_pending_render', in_game_tested=False)
    (B / '.project/current_release.json').write_text(json.dumps(current, indent=2), encoding='utf8')
    readme = B / 'README.md'
    text = readme.read_text(encoding='utf8')
    start = text.index('Entrega actual:')
    end = text.index('\n', start)
    text = text[:start] + 'Entrega actual: **0.27.0 candidata**, [herramienta de toldos](docs/TOLDOS_0_27_0.md). `.project/current_release.json` registra la instalación y la validación dentro de TS3.' + text[end:]
    readme.write_text(text, encoding='utf8')
    (B / 'ui/awning_tool/README.md').write_text(
        '# Herramienta de toldos\n\n[Investigación, uso y verificación 0.27.0](../../docs/TOLDOS_0_27_0.md).\n\n'
        '- `scripts/`: catálogo, entrada/historial y marcador.\n'
        '- `layouts/`: fuentes de los layouts actuales.\n'
        '- `layouts/revisions/0.27.0/packaged/`: los dos layouts corregidos.\n'
        '- `textures/revisions/0.22.2/ported/`: arte de cimientos conservado.\n'
        '- Las otras revisiones y `Awning.Palette.xml` son evidencia histórica.\n', encoding='utf8')
    print('0.27.0 indexed after installation; 3 changed resources, 3939 unchanged; other feature metadata preserved.')


if __name__ == '__main__':
    main()
