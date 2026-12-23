"""Update current release metadata after verified installation of the DLL fix."""
import json
from prepare_salon_video_0287 import B, O, sha
from index_awning_0271 import junction

def main():
    release = O / 'candidate'
    installed = json.loads((release / 'installation.json').read_text(encoding='utf-8-sig'))
    package = json.loads((release / 'manifest.json').read_text(encoding='utf8'))
    assert installed['version'] == '0.28.7' and installed['game_was_closed']
    assert sha(installed['installed_package']) == installed['installed_sha256'] == package['package_sha256']
    plan = json.loads((B / '.project/asset_views.json').read_text(encoding='utf8'))
    prefix = 'resources/generated/overlays/salon_video_0_28_7/'
    junction(B / prefix, O, plan)
    (B / '.project/asset_views.json').write_text(json.dumps(plan, indent=2), encoding='utf8')
    lock = json.loads((O / 'baseline/current_resource_lock.json').read_text(encoding='utf8'))
    patch, = package['patches']
    found = 0
    for row in lock['resources']:
        if (row['type'], row['group'], row['instance']) == (patch['type'], patch['group'], patch['instance']):
            row.update(path=prefix+patch['file'], size=patch['size'], sha256=patch['sha256'])
            found += 1
    assert found == 1 and len(lock['resources']) == package['resources'] == 4161
    lock.update(version='0.28.7', package_sha256=package['package_sha256'])
    (B / '.project/current_resource_lock.json').write_text(json.dumps(lock, indent=2), encoding='utf8')
    current = json.loads((O / 'baseline/current_release.json').read_text(encoding='utf8'))
    current.update(version='0.28.7', candidate=True, package=str(release / 'Elanvr_OpenForBusiness_TS3.package'),
        sha256=package['package_sha256'], assembly_version='0.28.7.0', asset_manifest=str(O / 'manifest.json'),
        installation=installed, salon_completion_status='single_actor_scene_dispatch_and_modal_commit_pending_game_validation',salon_within_service_repeat_status='isolated_single_actor_dispatch_pending_game_validation',
        in_game_tested=False)
    (B / '.project/current_release.json').write_text(json.dumps(current, indent=2), encoding='utf8')
    page = B / 'README.md'
    text = page.read_text(encoding='utf8')
    start = text.index('Entrega actual:')
    end = text.index('\n', start)
    text = text[:start] + 'Entrega actual: **0.28.7 candidata**, [despacho único y confirmación de peluquería](docs/PELUQUERIA_0_28_7.md). Verificación local completada; confirmación visual del servicio completo en TS3 pendiente. `.project/current_release.json` registra la instalación.' + text[end:]
    page.write_text(text, encoding='utf8')
    print('Salon video 0.28.7 installed release indexed; all existing asset paths preserved.')

if __name__ == '__main__':
    main()
