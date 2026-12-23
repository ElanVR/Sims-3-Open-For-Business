"""Index the installed DLL-only recovery, keeping all prior resource views."""
from package_retail_motion_0341 import *
from index_pet_shops_0320 import junction
import copy


def main():
    manifest = load(O/'candidate/manifest.json')
    installed = load(O/'candidate/installation.json')
    assert installed['installed_sha256'] == manifest['package_sha256'] == sha(installed['installed_package'])
    assert sha(installed['backup']) == BASEHASH
    proofs()
    lock = load(B/'.project/current_resource_lock.json')
    current = load(B/'.project/current_release.json')
    assert lock['version'] == current['version'] == '0.34.0'
    assert lock['package_sha256'] == current['sha256'] == BASEHASH
    old = {tuple(row[k] for k in ('type','group','instance')):row for row in lock['resources']}
    patches = {tuple(row[k] for k in ('type','group','instance')):row for row in manifest['patches']}
    assert len(old) == 5479 and len(patches) == 1 and set(patches) < set(old)
    assert next(iter(patches))[0] == 0x073FAA07
    backup = O/'metadata_before'
    assert not backup.exists()
    backup.mkdir()
    for name in ('current_release.json','current_resource_lock.json','asset_views.json'):
        shutil.copyfile(B/'.project'/name, backup/name)
    views = load(B/'.project/asset_views.json')
    prefix = 'resources/generated/overlays/retail_motion_recovery_0_34_1/'
    junction(B/prefix, O, views)
    rows = []
    package = O/'candidate/Elanvr_OpenForBusiness_TS3.package'
    entries = read_index(package)
    assert {e[:3] for e in entries} == set(old)
    for entry in entries:
        key = entry[:3]
        raw = read_resource(package, entry)
        row = copy.deepcopy(old[key])
        if key in patches:
            patch = patches[key]
            assert raw == (O/patch['file']).read_bytes() and sha(O/patch['file']) == patch['sha256']
            row.update(path=prefix+patch['file'], sha256=patch['sha256'], size=len(raw))
        else:
            assert row['sha256'] == sha(B/row['path']) == hashlib.sha256(raw).hexdigest()
            assert row['size'] == len(raw)
        rows.append(row)
    lock.update(version=VERSION, package_sha256=manifest['package_sha256'], resources=rows)
    current.update(
        version=VERSION, assembly_version=VERSION+'.0', candidate=True,
        package=str(package), sha256=manifest['package_sha256'],
        asset_manifest=str(O/'candidate/manifest.json'), installation=installed,
        resources=5479, sources=217, in_game_tested=False,
        rally_pose_status='user_confirmed_0.33.8_preserved_byte_for_byte',
        hiring_pose_status='user_confirmed_0.33.8_preserved_byte_for_byte',
        retail_motion_status='bag_body_idle_and_social_handoff_corrected_pending_native_visual_test',
        retail_motion_evidence=prefix+'tests/focused_verification.json',
        business_scenes_previous_status='0.34.0_bag_body_handoff_and_initial_social_guard_rejected_by_user',
        business_scenes_status='0.34.1_original_assets_preserved_controller_recovery_pending_TS3_visual_test',
        localization_status='23_STBL_byte_identical_to0.34.0_existing_UTF8_keys_restored')
    dump(B/'.project/current_release.json', current)
    dump(B/'.project/current_resource_lock.json', lock)
    dump(B/'.project/asset_views.json', views)
    dump(O/'indexed.json', dict(status='PASS', version=VERSION, resources=5479,
         sources=217, package_sha256=manifest['package_sha256'], native_game_tested=False, saves_changed=False))
    readme = B/'README.md'
    text = readme.read_text(encoding='utf8')
    start = text.index('Entrega actual:')
    end = text.index('\n', start)
    text = text[:start] + ('Entrega actual: **0.34.1 candidata instalada**, '
        '[bolsas, retorno a espera y ventas](docs/BOLSAS_Y_VENTAS_0_34_1.md). '
        'Corrige el relevo corporal con bolsa, las cancelaciones antiguas de Browse al iniciar ventas '
        'y la altura de las escenas. Conserva todos los clips, grafos, modelos y 23 idiomas; '
        '5479 recursos/217 fuentes. Las 59 suites y pruebas locales pasan; comprobacion visual en TS3 pendiente.') + text[end:]
    readme.write_text(text, encoding='utf8')
    with (B/'AGENTS.md').open('a', encoding='utf8') as stream:
        stream.write('\n- Desde0.34.1 OriginalCanBegin no veta el inicio por flags de salida del Browse anterior del destinatario; BeginSocialInteraction inicializa el receptor y OriginalLive conserva despues cancelacion e identidad estrictas. No borrar globalmente flags ni omitir el Test nativo. BusinessSoloScene/OriginalDriver usan UseActorBridgeOrigins=false antes de SetActor; BusinessAnimationHandoff prepara la espera bajo el cuerpo y ShoppingBagPosture inicializa Standing antes de base.Idle, conservando sus flags sin UseInterrupt para no detener la mascara. No cambiar ClothingAnimationHandoff ni Hire/Rally0338 aceptados. La altura del mundo TS3 es Y, no Z. Leer/escribir codigo con encoding UTF8 explicito; restaurar solo claves conocidas, nunca recodificar globalmente. Solo S3SA cambia;5478 recursos/23STBL/894CLIP/227JAZZ identicos. Ver docs/BOLSAS_Y_VENTAS_0_34_1.md. Gate59 y fronteras simuladas no prueban render o planificador TS3.\n')
    print('Indexed0.34.1; native visual validation pending.')


if __name__ == '__main__':
    main()
