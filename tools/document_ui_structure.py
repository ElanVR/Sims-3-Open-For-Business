"""Finalize UI view metadata and write component-specific navigation guides."""
from pathlib import Path
from collections import Counter
import json, os, re, sys
B = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(B / 'tools'))
from organize_project import save, sha, STORE
from organize_ui_assets import LABELS

def link(target, base):
    return os.path.relpath(target, base).replace('\\', '/')

def asset_home(path):
    return re.split(r'/(?:textures|source|layouts)/', path, maxsplit=1)[0][3:]

def main():
    plan = json.loads((B / '.project/ui_asset_plan.json').read_text())
    for r in plan['files']:
        assert os.path.samefile(r['path'], r['target']), r
    previous = STORE / 'ui_organization_before'
    assert (previous / 'asset_views.json').exists(), 'Required pre-operation backup'
    views = json.loads((previous / 'asset_views.json').read_text())
    removed = {str(Path(r['path'])).casefold() for r in plan['remove_files']}
    views['files'] = [r for r in views['files'] if str(Path(r['path'])).casefold() not in removed]
    known = {str(Path(r['path'])).casefold() for r in views['files']}
    for r in plan['files']:
        if str(Path(r['path'])).casefold() not in known:
            views['files'].append(r); known.add(str(Path(r['path'])).casefold())
    removed_dirs = {r['path'] for r in plan['remove_junctions']}
    views['junctions'] = [r for r in views['junctions'] if r['path'] not in removed_dirs] + plan['junctions']
    save(B / '.project/asset_views.json', views)
    structure = json.loads((previous / 'structure.json').read_text())
    structure['ui_sources'] = [dict(old=r['old'], new=r['new']) for r in plan['authored']]
    save(B / '.project/structure.json', structure)
    lock = json.loads((previous / 'resource_lock.json').read_text())
    canonical = {a['tgi']: a['path'] for a in plan['assets'] if 'tgi' in a}
    for r in lock['resources']:
        token = f'{r["type"]:08X}:{r["group"]:08X}:{r["instance"]:016X}'
        if token in canonical:
            r['path'] = canonical[token]
    save(B / '.project/resource_lock.json', lock)
    save(B / '.project/ui_assets.json', {k: plan[k] for k in ['assets', 'native_references', 'unassigned_packaged_images', 'package_sha256']})
    homes = {asset_home(a['path']) for a in plan['assets']}
    for home in sorted(homes):
        base = B / 'ui' / home; base.mkdir(parents=True, exist_ok=True)
        assets = [a for a in plan['assets'] if asset_home(a['path']) == home]
        consumers = sorted({s for a in assets for s in a['owners']})
        save(base / 'assets.json', dict(component=home, assets=assets))
        title = LABELS.get(home, 'Recursos compartidos de ' + home.split('/')[0])
        lines = ['# ' + title, '', 'Recursos agrupados por referencias reales de los layouts del paquete 0.21.4 y las claves que construyen los controladores.', '',
                 '- `layouts/source/`: XML de autoría, conservado sin cambios, cuando existe.',
                 '- `layouts/packaged/`: XML exacto usado por el paquete; puede proceder de una corrección posterior al XML de autoría.',
                 '- `textures/`: imágenes exactas del paquete para esta interfaz.',
                 '- `source/atlases/`: tiras originales de TS2 utilizadas para generar esas imágenes, cuando están disponibles.', '',
                 'Los archivos son enlaces duros al mismo contenido. Los exports históricos siguen en `resources/`; no hay copias independientes de las imágenes.', '',
                 '## Uso', '']
        for owner in consumers:
            lines.append('- [' + LABELS.get(owner, owner) + '](' + link(B / 'ui' / owner / 'README.md', base) + ').')
        lines += ['', '## Recursos de esta carpeta', '', '| Tipo | Archivos |', '|---|---:|']
        for kind, count in sorted(Counter(a['kind'] for a in assets).items()):
            lines.append(f'| {kind} | {count} |')
        lines += ['', '[assets.json](assets.json) enumera los archivos de esta carpeta. El inventario [' + 'ui_assets.json](' + link(B / '.project/ui_assets.json', base) + ') registra cada TGI, hash, consumidor y evidencia de uso.', '']
        if home.startswith('clothing/') and home != 'clothing/shared':
            lines += ['Controles comunes de ropa: [shared](' + link(B / 'ui/clothing/shared/README.md', base) + ').', '']
        if home != 'shared':
            lines += ['Controles y fuentes comunes entre componentes: [UI compartida](' + link(B / 'ui/shared/README.md', base) + ').', '']
        if home == 'business_hud':
            lines += ['`textures/cash_history/` contiene las 402 variantes dinámicas de los tubos del historial de caja.', '']
        (base / 'README.md').write_text('\n'.join(lines), encoding='utf8')
    # Keep component scripts discoverable. Never split C# classes to organize art.
    for base in sorted((B / 'ui').iterdir()):
        if not base.is_dir(): continue
        readme = base / 'README.md'; children = [p for p in base.iterdir() if p.is_dir() and (p / 'README.md').exists() and p.name != 'scripts']
        if not readme.exists() or base.name in ['clothing', 'badges', 'employees', 'restaurant']:
            text = '# UI: ' + base.name + '\n\n'
            if children:
                text += '## Interfaces\n\n' + '\n'.join('- [' + p.name + '](' + p.name + '/README.md)' for p in sorted(children)) + '\n\n'
        else:
            text = readme.read_text(encoding='utf8')
        text = text.replace('El arte original compartido está en `../shared/original_assets/`.', 'Los recursos comunes están en [UI compartida](' + link(B / 'ui/shared/README.md', base) + '); las extracciones históricas permanecen en `resources/original/ts2_ui`.')
        scripts = sorted((base / 'scripts').glob('*.cs'))
        if scripts:
            text += '\n## Controladores\n\n' + '\n'.join('- [' + p.name + '](scripts/' + p.name + ')' for p in scripts) + '\n'
        readme.write_text(text, encoding='utf8')
    # Raw screens are provenance excerpts, not replacements for packaged layouts.
    screens = json.loads((B / 'resources/original/ts2_ui/screens.json').read_text())
    for name, home in [('hud', 'business_hud'), ('perks', 'perks'), ('hire', 'employees/hiring'), ('price', 'pricing'), ('loyalty_card', 'business_hud'), ('loyalty_panel', 'business_hud')]:
        save(B / 'ui' / home / 'source' / (name + '.original_layout.json'), dict(source='resources/original/ts2_ui/screens.json', screen=name, nodes=screens[name]))
    shared = B / 'ui/shared/README.md'
    shared.write_text(shared.read_text(encoding='utf8') + '\n## Qué permanece compartido\n\nSolo imágenes con consumidores en varios componentes, sus atlases y [fuentes comunes](fonts/). Los recursos compartidos exclusivamente por los menús de ropa están en [clothing/shared](../clothing/shared/README.md).\n\nLa extracción completa, incluidos candidatos descartados, está en [resources/original/ts2_ui](../../resources/original/ts2_ui/); no representa recursos comunes en uso.\n', encoding='utf8')
    summary = ['# Assets de interfaz', '', 'Clasificación basada en las referencias de los 15 layouts del paquete 0.21.4 y las claves dinámicas de HUD e insignias.', '', '| Interfaz | Texturas del paquete |', '|---|---:|']
    counts = Counter(a['path'].split('/textures/')[0][3:] for a in plan['assets'] if a['kind'] == 'packaged_texture')
    for home, count in sorted(counts.items()):
        summary.append(f'| [{LABELS.get(home, home)}](../ui/{home}/README.md) | {count} |')
    summary += ['', 'Los 15 layouts empaquetados están en `layouts/packaged/` de sus respectivas interfaces. Los XML de autoría se conservan aparte en `layouts/source/`. `Tracker` pertenece al HUD del negocio; `Panel` es la ventana de ventajas.', '',
                'Las texturas de prendas y Sims se obtienen dinámicamente mediante ThumbnailKey del juego: no son imágenes fijas del menú y no se duplican.', '',
                'Los 59 usos de imágenes nativas de TS3 quedan identificados en `native_references` del inventario; sus recursos permanecen en los paquetes del juego.', '',
                'Una imagen empaquetada de la exportación histórica de ropa (`499db772_a9b30110.png`) ya no tiene referencias en los layouts/controladores actuales. Se conserva en el snapshot y en el paquete; no se etiqueta como compartida.', '',
                'La clasificación conserva todos los TGIs y bytes. Las rutas antiguas de exportación y `assets/` siguen disponibles. El cambio no requiere reinstalar el mod ni abrir el juego.', '']
    (B / 'docs/UI_ASSET_INDEX.md').write_text('\n'.join(summary), encoding='utf8')
    index = B / 'ui/README.md'
    index.write_text(index.read_text(encoding='utf8') + '\n## Organización de los assets\n\n[Índice de texturas por interfaz](../docs/UI_ASSET_INDEX.md). Ropa separa `buy`, `try_on`, `change_style` y `wardrobe`; empleados separa contratación e indicadores; insignias separa panel e indicadores. `shared` contiene únicamente recursos utilizados por varios componentes.\n', encoding='utf8')
    print('UI metadata and guides updated:', len(plan['assets']), 'asset paths')

if __name__ == '__main__': main()
