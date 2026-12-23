"""Index UI ownership from the frozen package layouts, preserving all payloads.

This is an organizational operation, not an asset exporter or release builder.
The PowerShell companion applies only verified hardlinks and removes old views.
"""
from pathlib import Path
from collections import defaultdict, Counter
import json, os, re, sys

B = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(B / 'tools'))
from organize_project import sha, save, STORE

HOMES = {
    'Tracker': 'business_hud', 'Panel': 'perks', 'Hire': 'employees/hiring',
    'Price': 'pricing', 'EmployeeMarker': 'employees/indicators',
    'RestaurantMenu': 'restaurant/menu', 'TalentTabs': 'badges/skills_panel',
    'TalentScroll': 'badges/skills_panel', 'TalentRow': 'badges/skills_panel',
    'TalentEmpty': 'badges/skills_panel', 'TalentHeadline': 'badges/headlines',
    'ClothingCollection': 'clothing/wardrobe', 'ClothingBuy': 'clothing/buy',
    'ClothingTry': 'clothing/try_on', 'ClothingStyle': 'clothing/change_style',
}
LABELS = {
    'business_hud': 'Panel de negocio y sus vistas', 'perks': 'Ventajas del negocio',
    'employees/hiring': 'Contratar empleados', 'employees/indicators': 'Indicador de empleado',
    'pricing': 'Precios', 'restaurant/menu': 'Carta del restaurante',
    'badges/skills_panel': 'Insignias en el panel de habilidades',
    'badges/headlines': 'Indicadores de progreso de insignias',
    'clothing/buy': 'Comprar ropa', 'clothing/try_on': 'Probarse ropa',
    'clothing/change_style': 'Cambiar estilo de vestir', 'clothing/wardrobe': 'Armario adquirido',
}

def fnv(name):
    h = 0xcbf29ce484222325
    for c in name.lower().encode():
        h = ((h * 0x100000001b3) ^ c) & 0xffffffffffffffff
    return h

def key(r):
    return f'{r["type"]:08X}:{r["group"]:08X}:{r["instance"]:016X}'

def bucket(owners):
    owners = sorted(owners)
    if len(owners) == 1:
        return owners[0]
    families = {s.split('/')[0] for s in owners}
    return next(iter(families)) + '/shared' if len(families) == 1 else 'shared'

def plan():
    assert not (B / '.project/ui_organization_audit.json').exists(), 'Organization already applied; use verify_ui_structure.py'
    structure = json.loads((B / '.project/structure.json').read_text())
    stable = {str((B / r['new']).resolve()).casefold(): B / r['old'] for r in structure['ui_sources']}
    lock = json.loads((B / '.project/resource_lock.json').read_text())
    resources = lock['resources']; bykey = {key(r): r for r in resources}
    images = {r['instance']: r for r in resources if r['type'] == 0x2f7d0004 and r['group'] == 0}
    usage = defaultdict(set); evidence = defaultdict(set); layouts = []; native = []
    for r in resources:
        if r['type'] != 0x025c95b6:
            continue
        name = Path(r['path']).stem.rsplit('.', 1)[-1]; home = HOMES[name]
        layouts.append(dict(name=name, home=home, **r))
        xml = (B / r['path']).read_text(encoding='utf-8-sig')
        for t, g, i in re.findall(r'([0-9a-fA-F]{8}):([0-9a-fA-F]{8}):([0-9a-fA-F]{16})', xml):
            token = f'{t}:{g}:{i}'.upper()
            if int(t, 16) != 0x2f7d0004:
                continue
            if token in bykey:
                usage[token].add(home); evidence[token].add('layout:' + name)
            else:
                native.append(dict(tgi=token, owner=home, layout=name))
    converted = json.loads((B / 'resources/original/ts2_ui/converted/resources.json').read_text())
    for i, data in converted.items():
        if 'sample' in data and int(i, 16) in images:
            token = key(images[int(i, 16)])
            usage[token].add('business_hud'); evidence[token].add('BusinessHud.RefreshCash: width/step')
    # BadgeArt.Key builds these keys at runtime. The earned icons are also used
    # by the HUD employee view; the headline atlas has its own distinct keys.
    groups = [0x7f00facb, 0x7fad17e1, 0x7fbf272f, 0x7faa8142, 0x7f1ca6f1, 0x7f2eba31, 0x7f75ee7f]
    for group in groups:
        for level in range(1, 4):
            i = fnv(f'Elanvr.OpenForBusiness.TS2.{group:08x}.{level:08x}')
            if i in images:
                token = key(images[i]); usage[token].add('badges/skills_panel'); evidence[token].add('BadgeArt.Key: earned badge')
    badge_manifest = json.loads((B / 'resources/generated/ui/badges/manifest.json').read_text())
    for r in badge_manifest['resources']:
        token = key(r)
        if token in bykey and r['instance'] == fnv('Elanvr.OpenForBusiness.Badges.Head.' + Path(r['file']).stem):
            usage[token].add('badges/headlines'); evidence[token].add('BadgeArt.Key: headline atlas')
    # Literal PNG keys in UI code (including decimal or hex constructors) remain
    # accounted for by the layout/dynamic-key rules above. Future unexplained
    # packaged UI images are reported explicitly, never labelled as shared.
    candidates = [r for r in images.values() if any(p in r['path'] for p in [
        'resources/original/ts2_ui/', 'resources/generated/ui/',
        'resources/generated/clothing/clothing_collection/',
        'resources/generated/restaurant/restaurant/ui/', 'ui/employees/'])]
    unassigned = [r for r in candidates if key(r) not in usage]
    files = []; rows = []; destinations = {}

    def expose(source, dest, kind, owners, **extra):
        source = Path(source).resolve(); dest = B / dest
        source = stable.get(str(source).casefold(), source)
        assert source.drive.lower() == dest.drive.lower(), (source, dest)
        folded = str(dest).casefold()
        if folded in destinations:
            assert os.path.samefile(source, destinations[folded]), dest
            return
        destinations[folded] = str(source)
        row = dict(path=str(dest), target=str(source), sha256=sha(source))
        files.append(row)
        rows.append(dict(path=dest.relative_to(B).as_posix(), source=str(source), kind=kind,
                         owners=sorted(owners), sha256=row['sha256'], **extra))

    for token, owners in sorted(usage.items()):
        r = bykey[token]; home = bucket(owners); name = Path(r['path']).name
        # Exporters can reuse the same display filename for different TGIs.
        cash = 'BusinessHud.RefreshCash: width/step' in evidence[token]
        dest = 'ui/' + home + '/textures/' + ('cash_history/' if cash else '') + name
        if str(B / dest).casefold() in destinations:
            dest = 'ui/' + home + '/textures/' + Path(name).stem + f'_{r["instance"]:016X}.png'
        expose(B / r['path'], dest, 'packaged_texture', owners, tgi=token, evidence=sorted(evidence[token]))
    for r in layouts:
        expose(B / r['path'], f'ui/{r["home"]}/layouts/packaged/{Path(r["path"]).name}',
               'packaged_layout', [r['home']], tgi=key(r), evidence=['frozen 0.21.4 resource'])
    authored = []
    for r in structure['ui_sources']:
        source = B / r['new']; stem = source.stem.rsplit('.', 1)[-1]
        home = HOMES.get(stem, 'employees/indicators')
        category = 'layouts/source' if source.suffix == '.xml' else 'textures/source'
        dest = f'ui/{home}/{category}/{source.name}'
        expose(source, dest, 'authored_layout' if source.suffix == '.xml' else 'authored_texture', [home], legacy=r['old'])
        authored.append(dict(old=r['old'], new=dest, previous=r['new']))
    # Original atlases receive the union of all consumers of their converted
    # frames. Unused candidate extractions stay in resources/original/ts2_ui.
    atlas_use = defaultdict(set)
    for i, data in converted.items():
        token = f'2F7D0004:00000000:{int(i, 16):016X}'
        atlas_use[data['group'], data['instance']].update(usage.get(token, set()))
    original = json.loads((B / 'resources/original/ts2_ui/manifest.json').read_text())
    for a in original['assets']:
        owners = atlas_use[a['group'], a['instance']]
        if owners:
            expose(B / 'resources/original/ts2_ui' / a['file'],
                   f'ui/{bucket(owners)}/source/atlases/{a["file"]}', 'original_atlas', owners)
    for r in unassigned:
        # Retired or currently unbound images are provenance, not common chrome.
        # Keep them accessible in the original snapshots and list them below.
        pass
    oldviews = json.loads((B / '.project/asset_views.json').read_text())
    oldfiles = [r for r in oldviews['files'] if any(
        str(Path(r['path'])).casefold().startswith(str(B / 'ui' / c / d).casefold() + os.sep)
        for c in ['clothing', 'badges'] for d in ['textures', 'generated_layouts'])]
    oldjunctions = [r for r in oldviews['junctions'] if r['path'] == 'ui/shared/original_assets']
    assert len(oldjunctions) == 1
    cleanup = []
    for r in oldfiles:
        if str(Path(r['path'])).casefold() not in destinations:
            cleanup.append(dict(path=r['path'], target=r['target'], kind='old_asset_view'))
    for r in authored:
        if r['previous'] != r['new']:
            cleanup.append(dict(path=str(B / r['previous']), target=str(B / r['old']), kind='old_authored_view'))
    result = dict(project=str(B), external_store=str(STORE), files=files,
                  junctions=[dict(path='ui/shared/fonts', target=str((B / 'resources/original/ts2_ui/font').resolve()))],
                  remove_files=cleanup, remove_junctions=oldjunctions,
                  authored=authored, assets=rows, layouts=layouts, native_references=native,
                  unassigned_packaged_images=unassigned,
                  package_sha256=lock['package_sha256'], status='PLANNED')
    save(B / '.project/ui_asset_plan.json', result)
    print(json.dumps(dict(files=len(files), textures=len(usage), atlases=len(atlas_use),
                          ownership=Counter(bucket(v) for v in usage.values()),
                          unassigned=[r['path'] for r in unassigned]), indent=2))

if __name__ == '__main__':
    plan()
