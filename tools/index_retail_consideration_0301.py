"""Index only an actually installed, hash-verified retail script overlay."""
import json
from prepare_retail_consideration_0301 import B, O, VERSION, ASSEMBLY_VERSION, RESOURCE_COUNT, sha
from index_awning_0271 import junction


def main():
    release = O / 'candidate'
    installed = json.loads((release / 'installation.json').read_text(encoding='utf-8-sig'))
    package = json.loads((release / 'manifest.json').read_text(encoding='utf8'))
    assert installed['version'] == package['version'] == VERSION and installed['game_was_closed']
    assert sha(installed['installed_package']) == installed['installed_sha256'] == package['package_sha256']
    assert sha(release / 'Elanvr_OpenForBusiness_TS3.package') == package['package_sha256']
    patches = {(p['type'], p['group'], p['instance']): p for p in package['patches']}
    assert len(patches) == 1 and next(iter(patches))[0] == 0x073faa07
    for patch in patches.values():
        path = O / patch['file']
        assert path.stat().st_size == patch['size'] and sha(path) == patch['sha256']
    plan = json.loads((B / '.project/asset_views.json').read_text(encoding='utf8'))
    prefix = 'resources/generated/overlays/retail_consideration_0_30_1/'
    junction(B / prefix, O, plan)
    (B / '.project/asset_views.json').write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding='utf8')
    lock = json.loads((O / 'baseline/current_resource_lock.json').read_text(encoding='utf8'))
    found = set()
    for row in lock['resources']:
        key = row['type'], row['group'], row['instance']
        if key in patches:
            patch = patches[key]
            row.update(path=prefix + patch['file'], size=patch['size'], sha256=patch['sha256'])
            found.add(key)
    assert found == set(patches) and len(lock['resources']) == RESOURCE_COUNT
    assert sum(row['type'] == 0x220557da for row in lock['resources']) == 23
    lock.update(version=VERSION, package_sha256=package['package_sha256'])
    (B / '.project/current_resource_lock.json').write_text(json.dumps(lock, ensure_ascii=False, indent=2), encoding='utf8')
    current = json.loads((O / 'baseline/current_release.json').read_text(encoding='utf8'))
    current.update(version=VERSION, candidate=True,
                   package=str(release / 'Elanvr_OpenForBusiness_TS3.package'),
                   sha256=package['package_sha256'], assembly_version=ASSEMBLY_VERSION,
                   asset_manifest=str(O / 'manifest.json'), installation=installed,
                   retail_consideration_status='localized_active_browse_and_help_lifecycle_pending_game_validation',
                   in_game_tested=False)
    (B / '.project/current_release.json').write_text(json.dumps(current, ensure_ascii=False, indent=2), encoding='utf8')
    page = B / 'README.md'
    text = page.read_text(encoding='utf8')
    start = text.index('Entrega actual:')
    end = text.index('\n', start)
    text = text[:start] + ('Entrega actual: **0.30.1 candidata**, [examen de productos y atención comercial](docs/EXAMEN_COMPRA_0_30_1.md). '
                          'Verificación local completada; comprobación en TS3 pendiente. `.project/current_release.json` registra la instalación.') + text[end:]
    page.write_text(text, encoding='utf8')
    print('0.30.1 installation indexed; one script overlay, 23 localized tables preserved.')


if __name__ == '__main__':
    main()
