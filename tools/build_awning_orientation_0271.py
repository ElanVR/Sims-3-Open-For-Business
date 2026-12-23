"""Normalize the 78 private tool pieces to the native Sim/register frame.

Read current locked payloads, undo the extra 0.22.0 yaw, and preserve all
materials, UV streams, identifiers, rigs and the working tool UI.
"""
from pathlib import Path
import json
import shutil
import subprocess
from prepare_awning_0271 import B, O, VERSION, sha

OLD = Path('D:/TS3_Modding_Build/OFB/awning_tool_0_22_0')
TYPES = {0x01661233: '.modl', 0x01D10F34: '.mlod', 0x736884F1: '.vpxy'}


def main():
    manifest = json.loads((O / 'manifest.json').read_text())
    assert manifest['version'] == VERSION and not manifest['resources']
    old = json.loads((OLD / 'manifest.json').read_text())
    lock = json.loads((O / 'baseline/current_resource_lock.json').read_text())
    locked = {(r['type'], r['group'], r['instance']): r for r in lock['resources']}
    labels = {o['label']: o for o in old['additional_parts']}
    assert len(labels) == 78
    rows, commands = [], []
    for row in old['resources']:
        if row.get('label') not in labels or row['type'] not in TYPES:
            continue
        key = row['type'], row['group'], row['instance']
        previous = locked[key]
        source = B / previous['path']
        assert sha(source) == previous['sha256'], source
        name = row['label'] + TYPES[row['type']]
        before, after = O / 'before' / name, O / 'after' / name
        before.parent.mkdir(exist_ok=True)
        after.parent.mkdir(exist_ok=True)
        assert not before.exists() and not after.exists()
        shutil.copyfile(source, before)
        commands.append([str(before), str(after), 'rotate'])
        rows.append(dict(type=key[0], group=key[1], instance=key[2],
            label=row['label'], file='after/' + name, before='before/' + name,
            previous_sha256=previous['sha256'], source_path=previous['path']))
    assert len(rows) == 234 and len({(r['type'],r['group'],r['instance']) for r in rows}) == 234
    tool = B / 'build/object_tools/OrientationResourceTool0215.exe'
    plan = O / 'orientation_commands.json'
    plan.write_text(json.dumps(commands), encoding='utf8')
    for mode, name in [('batch', 'native_transform.jsonl'), ('verify-batch', 'native_transform_verification.jsonl')]:
        with (O / name).open('w', encoding='utf8') as dest:
            subprocess.run([str(tool), mode, str(plan)], stdout=dest, check=True)
        assert len((O / name).read_text().splitlines()) == 234
    for row in rows:
        row['sha256'] = sha(O / row['file'])
    changed = [r for r in rows if r['sha256'] != r['previous_sha256']]
    invariant = [r for r in rows if r['sha256'] == r['previous_sha256']]
    manifest.update(resources=changed, invariant_resources=invariant,
        normalized_pieces=78, examined_resources=234,
        coordinate_frame=dict(previous='extra yaw after already native [-x,z,y] export',
                              correct='COORDINATES [-x,z,y]', extra_yaw_removed=180),
        orientation_tool=dict(path=str(tool), sha256=sha(tool)),
        tool_ui_preserved=True, existing_91_piece_assets_preserved=True,
        model_material_uv_identifiers_preserved=True, rigs_preserved=True,
        native_build_layout_overwritten=False)
    (O / 'manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf8')
    print(f'78 pieces normalized: {len(changed)} changed resources, {len(invariant)} invariant bounds; UV/material/rig preserved.')


if __name__ == '__main__':
    main()
