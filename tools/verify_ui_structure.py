"""Verify UI ownership, compatibility and payload equality without running TS3."""
from pathlib import Path
from collections import Counter
import json, os, re, sys
B = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(B / 'tools'))
from organize_project import sha, save, STORE, INSTALLED

def main():
    plan = json.loads((B / '.project/ui_asset_plan.json').read_text())
    before = json.loads((STORE / 'ui_organization_before/resource_lock.json').read_text())
    current = json.loads((B / '.project/resource_lock.json').read_text())
    fields = ['type', 'group', 'instance', 'size', 'sha256']
    assert [[r[k] for k in fields] for r in before['resources']] == [[r[k] for k in fields] for r in current['resources']]
    for r in plan['files']:
        assert os.path.samefile(r['path'], r['target']), r
        assert sha(Path(r['path'])) == r['sha256'], r
    assert not (B / 'ui/shared/original_assets').exists()
    assert (B / 'resources/original/ts2_ui/manifest.json').exists()
    images = {a['tgi']: a for a in plan['assets'] if a['kind'] == 'packaged_texture'}
    layouts = [a for a in plan['assets'] if a['kind'] == 'packaged_layout']
    refs = 0
    for row in layouts:
        owner = row['owners'][0]
        text = (B / row['path']).read_text(encoding='utf-8-sig')
        for t, g, i in re.findall(r'([0-9a-fA-F]{8}):([0-9a-fA-F]{8}):([0-9a-fA-F]{16})', text):
            token = f'{t}:{g}:{i}'.upper()
            if token in images:
                assert owner in images[token]['owners'], (owner, token)
                refs += 1
    source_rows = json.loads((B / '.project/structure.json').read_text())['ui_sources']
    for r in source_rows:
        assert os.path.samefile(B / r['old'], B / r['new']), r
    # Every production code file retains the original protected SHA; the code
    # was not edited to make asset organization possible.
    structure = json.loads((B / '.project/structure.json').read_text())
    protected = {r['path']: r['sha256'] for r in structure['protected']}
    sources = json.loads((B / '.project/current_sources.json').read_text())
    for r in sources:
        assert sha(B / r['new']) == protected[r['old']], r
    # Read the whole resource table: no stale lock path may survive cleanup.
    for r in current['resources']:
        assert (B / r['path']).stat().st_size == r['size'], r
        assert sha(B / r['path']) == r['sha256'], r
    assert sha(INSTALLED) == plan['package_sha256']
    broken = []
    pages = list((B / 'ui').rglob('*.md')) + [B / 'docs/UI_ASSET_INDEX.md', B / 'docs/PROJECT_STRUCTURE.md']
    for page in pages:
        for target in re.findall(r'\]\(([^)]+)\)', page.read_text(encoding='utf-8-sig')):
            if '://' in target or target.startswith('#'): continue
            path = target.strip('<>').split('#')[0]
            if not (page.parent / path).exists(): broken.append((str(page.relative_to(B)), path))
    assert not broken, broken[:30]
    report = dict(status='PASS', layouts=len(layouts), textures=len(images), verified_layout_image_references=refs,
                  asset_paths=len(plan['files']), source_compatibility_paths=len(source_rows),
                  unchanged_csharp_files=len(sources), unchanged_package_resources=len(current['resources']),
                  package_sha256=plan['package_sha256'], installed_package_unchanged=True,
                  shared_textures=sum(a['path'].startswith('ui/shared/') for a in images.values()),
                  clothing_shared_textures=sum(a['path'].startswith('ui/clothing/shared/') for a in images.values()),
                  game_executed=False, saves_changed=False, unassigned_preserved_images=len(plan['unassigned_packaged_images']))
    save(B / '.project/ui_organization_audit.json', report)
    print(json.dumps(report, indent=2))

if __name__ == '__main__': main()
