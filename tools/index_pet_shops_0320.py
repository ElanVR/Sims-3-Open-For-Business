"""Index the combined installed release; never packages or installs anything.

This is deliberately gated by --apply, finalized proofs, the exact installed
package and its retained baseline backup. Prepare this script before freezing
release inputs, then run it only after the normal installer has succeeded.
"""
from pathlib import Path
import argparse
import copy
import json
import os
import shutil
import subprocess
import sys

B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B), str(B / 'tools')]
from dbpf import read_index, read_resource
from package_pet_shops_0320 import (
    O, IDENTITY, VERSION, BASEHASH, load, sha,
    verified_compile, verified_gate, verified_focused,
)

PET_PREFIX = 'resources/generated/overlays/pet_shops_0_32_0/'
IDENTITY_PREFIX = 'resources/generated/overlays/catalog_identity_0_32_0/'
META = B / '.project'


def key(row):
    return tuple(row[name] for name in ('type', 'group', 'instance'))


def tgi(value):
    parts = value.split(':')
    assert len(parts) == 3, value
    return tuple(int(part, 16) for part in parts)


def write_json(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2), encoding='utf8')


def game_closed():
    result = subprocess.run(
        ['powershell', '-NoProfile', '-NonInteractive', '-Command',
         'if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) { exit 1 }'],
        capture_output=True, text=True,
    )
    assert result.returncode == 0, 'Close TS3 normally before indexing the installed release'


def patch_source(row):
    path = Path(row['file'])
    path = path if path.is_absolute() else O / path
    resolved = path.resolve()
    for root, prefix in ((O, PET_PREFIX), (IDENTITY, IDENTITY_PREFIX)):
        if resolved.is_relative_to(root.resolve()):
            relative = resolved.relative_to(root.resolve()).as_posix()
            assert sha(path) == row['sha256'], ('Patch changed after packaging', path)
            if 'size' in row:
                assert path.stat().st_size == row['size'], path
            return path, prefix + relative
    raise AssertionError(('Patch outside reviewed pet/catalog stages', path))


def checked_release():
    manifest = load(O / 'candidate/manifest.json')
    installed = load(O / 'candidate/installation.json')
    assert manifest['status'] == 'PASS' and manifest['version'] == VERSION
    assert manifest['regression_suites'] == 59 and manifest['locale_tables_extended'] == 23
    assert manifest['combined_catalog_identity'] and not manifest['native_game_tested']
    assert installed['version'] == VERSION and installed['game_was_closed']
    assert not installed['saves_changed']
    package = O / 'candidate/Elanvr_OpenForBusiness_TS3.package'
    assert sha(package) == manifest['package_sha256'] == installed['installed_sha256']
    assert sha(installed['installed_package']) == manifest['package_sha256']
    assert manifest['baseline_sha256'] == BASEHASH == sha(installed['backup'])
    for name in ('verification', 'regression_report'):
        path_key = 'verification_report' if name == 'verification' else name
        hash_key = 'verification_sha256' if name == 'verification' else name + '_sha256'
        assert sha(manifest[path_key]) == manifest[hash_key]
    assert sha(manifest['identity_ready']) == manifest['identity_ready_sha256']
    compile_manifest, _, _ = verified_compile()
    assert compile_manifest['assembly_sha256'] == manifest['assembly_sha256']
    verified_gate()
    verified_focused()
    game_closed()
    return manifest, installed, package


def prepare_lock(prior, manifest, package):
    """Preserve unpatched rows, resolve final overlays, audit actual DBPF bytes."""
    assert prior['version'] == '0.31.4' and prior['package_sha256'] == BASEHASH
    previous = {key(row): row for row in prior['resources']}
    assert len(previous) == len(prior['resources'])
    patches = {key(row): row for row in manifest['patches']}
    assert len(patches) == len(manifest['patches'])
    entries = read_index(package)
    actual = {entry[:3]: entry for entry in entries}
    assert len(actual) == len(entries) == manifest['resources']
    assert set(actual) == set(previous) | set(patches)
    added = set(patches) - set(previous)
    changed = set(patches) & set(previous)
    assert len(added) == manifest['added_resources']
    assert len(changed) == manifest['changed_existing_resources']
    assert len(previous) - len(changed) == manifest['unchanged_resources']
    rows = []
    for entry in entries:
        resource_key = entry[:3]
        raw = read_resource(package, entry)
        import hashlib
        digest = hashlib.sha256(raw).hexdigest()
        row = copy.deepcopy(previous.get(resource_key, dict(zip(('type', 'group', 'instance'), resource_key))))
        if resource_key in patches:
            patch = patches[resource_key]
            source, relative = patch_source(patch)
            assert raw == source.read_bytes() and digest == patch['sha256']
            row.update(path=relative, size=len(raw), sha256=digest)
        else:
            assert row['size'] == len(raw) and row['sha256'] == digest, resource_key
            assert sha(B / row['path']) == digest, ('Prior unmodified resource changed', row['path'])
        rows.append(row)
    result = copy.deepcopy(prior)
    result.update(version=VERSION, package_sha256=manifest['package_sha256'], resources=rows)
    return result, patches


def checked_plan(patches):
    plan = load(O / 'organization/plan.json')
    assert plan['status'] == 'PREPARED_NOT_APPLIED' and plan['version'] == VERSION
    objects = plan['objects']
    assert {row['label'] for row in objects} == {'PetShopCatDisplay', 'PetShopDogDisplay', 'PetSaleToken'}
    links = plan['asset_links']
    assert len(links) == sum(len(row['resources']) for row in objects) == 62
    assert len({row['path'] for row in links}) == len(links)
    for obj in objects:
        assert obj['business'] == 'pets' and obj['requires_expansion'] == 'EP5'
        assert (B / obj['folder']).resolve().is_relative_to((B / 'modules/pets/objects').resolve())
        for resource in obj['resources']:
            patch = patches[tgi(resource['tgi'])]
            assert patch['sha256'] == resource['sha256']
            _, relative = patch_source(patch)
            assert resource['package_source'] == relative
    for row in links:
        target = Path(row['target'])
        assert target.resolve().is_relative_to(O.resolve()) and sha(target) == row['sha256']
        assert patches[tgi(row['resource'])]['sha256'] == row['sha256']
    for row in plan['files']:
        assert Path(row['staged']).resolve().is_relative_to((O / 'organization').resolve())
        assert Path(row['staged']).is_file()
        assert (B / row['destination']).resolve().is_relative_to((B / 'modules/pets/objects').resolve())
    return plan


def junction(path, target, views):
    path.parent.mkdir(parents=True, exist_ok=True)
    target.mkdir(parents=True, exist_ok=True)
    if os.path.lexists(path):
        assert os.path.samefile(path, target), ('Existing path belongs to another target', path)
    else:
        subprocess.run(['cmd', '/c', 'mklink', '/J', str(path), str(target)], capture_output=True, check=True)
    assert os.path.samefile(path, target)
    row = dict(path=path.relative_to(B).as_posix(), target=str(target))
    if row not in views['junctions']:
        views['junctions'].append(row)


def apply_views(plan, views):
    junction(B / PET_PREFIX, O, views)
    junction(B / IDENTITY_PREFIX, IDENTITY, views)
    for obj in plan['objects']:
        folder = B / obj['folder']
        for category in sorted({row['category'] for row in obj['resources']}):
            junction(folder / category, O / 'object_views' / obj['label'] / category, views)
    for row in plan['asset_links']:
        path, source = B / row['path'], Path(row['target'])
        assert path.parent.is_dir()
        if not path.exists():
            os.link(source, path)
        assert os.path.samefile(path, source) and sha(path) == row['sha256']
        # Resolve the view through its category junction: both physical files
        # remain on D:, while the source tree exposes the same exact hard link.
        record = dict(path=str(path.resolve()), target=str(source), sha256=row['sha256'])
        if record not in views['files']:
            views['files'].append(record)


def append_link(path, line):
    text = path.read_text(encoding='utf8')
    if line not in text:
        path.write_text(text.rstrip() + '\n' + line + '\n', encoding='utf8')


def object_pages(plan, objects):
    labels = {row['label'] for row in objects}
    assert not labels & {row['label'] for row in plan['objects']}
    for row in plan['files']:
        destination = B / row['destination']
        assert not destination.exists(), ('New object descriptor already exists', destination)
        destination.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(row['staged'], destination)
    objects.extend(copy.deepcopy(plan['objects']))
    index = B / 'docs/OBJECT_INDEX.md'
    for obj in plan['objects']:
        append_link(index, '| pets | ' + obj['label'] + ' | [' + obj['folder'] + '](../' + obj['folder'] + '/README.md) | ' + str(len(obj['resources'])) + ' |')
    module = B / 'modules/pets/README.md'
    assert not module.exists()
    module.write_text(
        '# Tiendas de mascotas\n\n'
        'Vitrinas de perros y gatos procedentes de Los Sims 2 Mascotas. Requiere Los Sims 3 ¡Vaya fauna! (EP5).\n\n'
        '- [Vitrina de gatos](objects/cat_display/README.md).\n'
        '- [Vitrina de perros](objects/dog_display/README.md).\n'
        '- [Token de compra interno](objects/pet_sale_token/README.md).\n'
        '- [Interfaz de compra y precio](../../ui/pets/README.md).\n\n'
        '[Reglas originales, adaptación y límites](../../docs/PET_SHOPS_0_32_0.md).\n', encoding='utf8')
    ui = B / 'ui/pets/README.md'
    assert not ui.exists()
    ui.write_text(
        '# Compra y precio de mascotas\n\n'
        '`PetSelectionDialog.cs` reutiliza el visor 3D compartido para escoger especie, raza, sexo y nombre. '
        'El layout empaquetado está en `resources/generated/overlays/pet_shops_0_32_0/ui/`, con su manifiesto y evidencias. '
        '`PetPriceDialog.cs` adapta el diálogo de precios existente.\n\n'
        'La selección es una adaptación fuera de CAS; no equivale al editor completo de pelaje o cuerpo de TS2. '
        'Render, rutas y guardado nativos permanecen pendientes de prueba.\n\n'
        '[Implementación y evidencia](../../docs/PET_SHOPS_0_32_0.md).\n', encoding='utf8')
    append_link(B / 'modules/README.md', '- [Tiendas de mascotas](pets/README.md)')
    append_link(B / 'ui/README.md', '- [pets](pets/README.md)')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true', help='Apply only after finalized candidate installation')
    args = parser.parse_args()
    if not args.apply:
        parser.error('--apply is required; this script is not a build or installer')
    manifest, installed, package = checked_release()
    prior = load(META / 'current_resource_lock.json')
    current = load(META / 'current_release.json')
    assert current['version'] == '0.31.4' and current['sha256'] == BASEHASH
    lock, patches = prepare_lock(prior, manifest, package)
    plan = checked_plan(patches)
    views = load(META / 'asset_views.json')
    objects = load(META / 'objects.json')
    assert views['object_count'] == len(objects)
    baseline_count = len(objects)
    backup = O / 'metadata_before'
    assert not backup.exists(), 'Metadata backup already exists; review any partially completed index operation'
    for relative in ('.project/current_release.json', '.project/current_resource_lock.json',
                     '.project/asset_views.json', '.project/objects.json',
                     'docs/OBJECT_INDEX.md', 'modules/README.md', 'ui/README.md'):
        destination = backup / relative
        destination.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(B / relative, destination)
    game_closed()
    apply_views(plan, views)
    object_pages(plan, objects)
    views['object_count'] = len(objects)
    assert len(objects) == baseline_count + 3
    current.update(
        version=VERSION, assembly_version=VERSION + '.0', candidate=True,
        package=str(package), sha256=manifest['package_sha256'],
        asset_manifest=str(O / 'candidate/manifest.json'), installation=installed,
        in_game_tested=False, resources=manifest['resources'], sources=manifest['sources'],
        localization_languages=23, localization_status='23_locales_extended_TS2_pet_terms_and_catalog_brand',
        pet_shop_status='original_displays_direct_purchase_NPC_checkout_restock_pending_native_test',
        pet_preview_status='native_TS3_pet_builder_shared_3D_scene_pending_native_test',
        pet_shop_requires_expansion='EP5',
        pet_shop_evidence=PET_PREFIX + 'tests/release_verification.json',
        pet_shop_assets=PET_PREFIX + 'assets/manifest.json',
        combined_catalog_identity=True,
        catalog_identity_status='combined_catalog_icons_and_localized_brand_pending_native_test',
        catalog_identity_evidence=IDENTITY_PREFIX + 'tests/verification.json',
        catalog_identity_assets=IDENTITY_PREFIX + 'assets_manifest.json',
    )
    write_json(META / 'objects.json', objects)
    write_json(META / 'current_resource_lock.json', lock)
    write_json(META / 'asset_views.json', views)
    write_json(META / 'current_release.json', current)
    evidence = dict(status='PASS', version=VERSION, package_sha256=manifest['package_sha256'],
                    resources=len(lock['resources']), objects=len(objects),
                    added_objects=3, asset_links=len(plan['asset_links']),
                    indexer_sha256=sha(Path(__file__)), native_game_tested=False,
                    saves_changed=False, metadata_backup=str(backup))
    write_json(O / 'organization/applied.json', evidence)
    print('Indexed installed ' + VERSION + ': ' + str(len(lock['resources'])) +
          ' resources, ' + str(len(objects)) + ' objects, 62 exact asset links; native test pending.')


if __name__ == '__main__':
    main()
