"""Index an installed fresh carry candidate; inherit accepted UI/body metadata."""
from pathlib import Path
import json
import os
import subprocess
from prepare_clothing_recovery_02613 import B, O, sha

VERSION = '0.26.13'


def main():
    folder = O / 'candidate'
    release = json.loads((folder / 'manifest.json').read_text())
    assert release['version'] == VERSION
    assert sha(folder / 'Elanvr_OpenForBusiness_TS3.package') == release['package_sha256']
    installation = json.loads((folder / 'installation.json').read_text(encoding='utf-8-sig'))
    assert installation['version'] == VERSION
    assert installation['installed_sha256'] == release['package_sha256']
    assert sha(Path(installation['installed_package'])) == release['package_sha256']
    assert installation['game_was_closed'] and not installation['game_controlled'] and not installation['saves_changed']
    prefix = 'resources/generated/overlays/clothing_recovery_0_26_13/'
    overlay = B / prefix
    overlay.parent.mkdir(parents=True, exist_ok=True)
    if not overlay.exists():
        subprocess.run(['cmd', '/c', 'mklink', '/J', str(overlay), str(O)], capture_output=True, check=True)
    assert os.path.samefile(overlay, O)
    views = json.loads((B / '.project/asset_views.json').read_text())
    entry = dict(path=overlay.relative_to(B).as_posix(), target=str(O))
    if entry not in views['junctions']:
        views['junctions'].append(entry)
    (B / '.project/asset_views.json').write_text(json.dumps(views, indent=2), encoding='utf8')
    lock = json.loads((O / 'baseline/current_resource_lock.json').read_text())
    patch = release['script_resource']
    changes = 0
    for row in lock['resources']:
        if all(row[key] == patch[key] for key in ['type', 'group', 'instance']):
            row.update(path=prefix + patch['file'], size=(O / patch['file']).stat().st_size,
                       sha256=patch['sha256'])
            changes += 1
    assert changes == 1 and len(lock['resources']) == 3942
    lock.update(version=VERSION, package_sha256=release['package_sha256'])
    (B / '.project/current_resource_lock.json').write_text(json.dumps(lock, indent=2), encoding='utf8')
    current = json.loads((O / 'baseline/current_release.json').read_text())
    current.pop('installation', None)
    # Preserve renderer, orientation, accepted handoff and prior video metadata.
    current.update(version=VERSION, candidate=True,
                   package=str(folder / 'Elanvr_OpenForBusiness_TS3.package'),
                   sha256=release['package_sha256'], asset_manifest=str(O / 'manifest.json'),
                   assembly_version=VERSION + '.0', user_testing_preferred=True,
                   carry_mask_status='awaiting_user_walking_validation',
                   carry_recovery_status='fresh_native_enter_to_carry_at_both_route_boundaries',
                   rejected_0_26_12_evidence=str(O / 'native_carry_contract.json'),
                   in_game_tested=False, installation=installation)
    assert current['native_render_status'] == 'user_confirmed_0.26.5_renderer_unchanged'
    assert current['handoff_status'] == 'user_confirmed_other_transitions_fixed'
    (B / '.project/current_release.json').write_text(json.dumps(current, indent=2), encoding='utf8')
    readme = B / 'README.md'
    text = readme.read_text(encoding='utf8')
    start = text.index('Entrega actual:')
    end = text.index('\n', start)
    line = ('Entrega actual: **0.26.13 candidata**, '
            '[recuperación del transporte de prendas](docs/RECUPERACION_TRANSPORTE_0_26_13.md). '
            '`.project/current_release.json` registra la instalación y la validación visual.')
    readme.write_text(text[:start] + line + text[end:], encoding='utf8')
    print('0.26.13 indexed after installation: one changed S3SA, 3941 accepted resources unchanged; renderer/body metadata preserved')


if __name__ == '__main__':
    main()
