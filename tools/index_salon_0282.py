"""Index installed salon clip corrections and the current runtime release."""
import json
from prepare_salon_0282 import B, O, sha
from index_awning_0271 import junction

def main():
    release = O / 'candidate'
    installed = json.loads((release / 'installation.json').read_text(encoding='utf-8-sig'))
    package = json.loads((release / 'manifest.json').read_text(encoding='utf8'))
    assert installed['version'] == '0.28.2' and installed['game_was_closed']
    assert sha(installed['installed_package']) == installed['installed_sha256'] == package['package_sha256']
    plan = json.loads((B / '.project/asset_views.json').read_text(encoding='utf8'))
    prefix = 'resources/generated/overlays/salon_alignment_0_28_2/'
    junction(B / prefix, O, plan)
    junction(B / 'modules/services/objects/salon_chair/animations/corrections_0_28_2', O / 'animations', plan)
    (B / '.project/asset_views.json').write_text(json.dumps(plan, indent=2), encoding='utf8')
    chair = B / 'modules/services/objects/salon_chair'
    metadata = json.loads((chair / 'object.json').read_text(encoding='utf8'))
    metadata['animation_corrections'] = dict(version='0.28.2', manifest=prefix+'animations/manifest.json',
        library='animations/corrections_0_28_2', scope='Twenty body ROOT position tracks; original chair, props and graph unchanged')
    (chair / 'object.json').write_text(json.dumps(metadata, indent=2), encoding='utf8')
    objects = json.loads((B / '.project/objects.json').read_text(encoding='utf8'))
    for obj in objects:
        if obj['label'] == 'SalonChair':obj['animation_corrections'] = metadata['animation_corrections']
    (B / '.project/objects.json').write_text(json.dumps(objects, indent=2), encoding='utf8')
    page = chair / 'README.md'
    text = page.read_text(encoding='utf8')
    text += '\nLa corrección de las posiciones corporales está en `animations/corrections_0_28_2`; '
    text += 'consulta [alineación y reintentos](../../../../docs/PELUQUERIA_0_28_2.md).\n'
    page.write_text(text, encoding='utf8')
    lock = json.loads((O / 'baseline/current_resource_lock.json').read_text(encoding='utf8'))
    patches = {(r['type'],r['group'],r['instance']):r for r in package['patches']}
    assert len(patches) == 21
    found = 0
    for row in lock['resources']:
        key = row['type'], row['group'], row['instance']
        if key in patches:
            patch = patches[key]
            row.update(path=prefix+patch['file'], size=patch['size'], sha256=patch['sha256'])
            found += 1
    assert found == 21 and len(lock['resources']) == package['resources'] == 4092
    lock.update(version='0.28.2', package_sha256=package['package_sha256'])
    (B / '.project/current_resource_lock.json').write_text(json.dumps(lock, indent=2), encoding='utf8')
    current = json.loads((O / 'baseline/current_release.json').read_text(encoding='utf8'))
    current.update(version='0.28.2', candidate=True, package=str(release / 'Elanvr_OpenForBusiness_TS3.package'),
        sha256=package['package_sha256'], assembly_version='0.28.2.0', asset_manifest=str(O / 'manifest.json'),
        installation=installed, salon_alignment_status='source_center_offset_corrected_pending_game_validation',
        salon_retry_status='failed_attempt_not_requeued_automatically',
        in_game_tested=False)
    (B / '.project/current_release.json').write_text(json.dumps(current, indent=2), encoding='utf8')
    page = B / 'README.md'
    text = page.read_text(encoding='utf8')
    start = text.index('Entrega actual:')
    end = text.index('\n', start)
    text = text[:start] + 'Entrega actual: **0.28.2 candidata**, [alineación y reintentos de peluquería](docs/PELUQUERIA_0_28_2.md). Verificación local completada; comprobación visual dentro de TS3 pendiente. `.project/current_release.json` registra la instalación.' + text[end:]
    page.write_text(text, encoding='utf8')
    print('Salon 0.28.2 installed release indexed; twenty body clip corrections and current DLL registered.')

if __name__ == '__main__':
    main()
