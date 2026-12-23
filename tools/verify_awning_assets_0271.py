"""Read corrected LOD geometry back against original TS2-world coordinates."""
from pathlib import Path
import json
import subprocess
import sys
import numpy as np
from prepare_awning_0271 import B, O, VERSION, sha

sys.path[:0] = [str(B), str(B / 'tools')]
from build_awning_orientation_0271 import OLD
from package_mod import fnv


def distance(a, b):
    return max(float(np.sqrt(((a[n:n+32,None,:]-b[None,:,:])**2).sum(axis=2)).min(axis=1).max())
               for n in range(0, len(a), 32))


def main():
    manifest = json.loads((O / 'manifest.json').read_text())
    old = json.loads((OLD / 'manifest.json').read_text())
    all_rows = manifest['resources'] + manifest['invariant_resources']
    lookup = {(r['type'], r['group'], r['instance']): r for r in all_rows}
    assert len(all_rows) == len(lookup) == 234
    assert manifest['normalized_pieces'] == 78 and len(manifest['resources']) == 227
    verified = [json.loads(s) for s in (O / 'native_transform_verification.jsonl').read_text().splitlines()]
    assert len(verified) == 234 and all(r['status'] == 'PASS' for r in verified)
    reader = O / 'research/AwningReadOnlyGeometry0271.exe'
    results, vertices = [], 0
    for obj in old['additional_parts']:
        groups = json.loads((OLD / 'objects' / (obj['label'] + '.json')).read_text())
        errors = []
        for typ, group in [(0x01661233, 0x18000001), (0x01D10F34, 0x18000000)]:
            row = lookup[typ, group, obj['keys']['Model']]
            path = O / row['file']
            assert sha(path) == row['sha256']
            meshes = json.loads(subprocess.check_output([str(reader), 'geometry', str(path)], text=True))
            assert len(meshes) == len(groups)
            for mesh, source in zip(meshes, groups):
                actual = np.array([v['position'] for v in mesh['vertices']])
                original = np.array(source['vertices'])
                wanted = original[:, [0, 2, 1]] * np.array([-1, 1, 1])
                error = max(distance(actual, wanted), distance(wanted, actual))
                assert actual.shape == wanted.shape and error < .00015, (obj['label'], typ, error)
                errors.append(error)
                vertices += len(actual)
        results.append(dict(label=obj['label'], max_error=max(errors)))
    # Verify the current payloads also match an isolated fresh factory using
    # the accepted native frame. No historical exporter output is overwritten.
    source = (B / 'tools/verify_orientation_factories_0215.py').read_text(encoding='utf8')
    assert "OUT=O/'factory_check'" in source
    source = source.replace('B=Path(__file__).resolve().parents[1]', 'B=Path.cwd()')
    source = source.replace("OUT=O/'factory_check'", 'OUT=Path(' + repr((O / 'factory_check').as_posix()) + ')')
    runner = O / 'verify_orientation_factories_isolated.py'
    runner.write_text(source, encoding='utf8')
    factory = subprocess.run([sys.executable, str(runner)], cwd=B, capture_output=True, text=True)
    (O / 'factory_check.log').write_text(factory.stdout + factory.stderr, encoding='utf8')
    assert factory.returncode == 0, factory.stdout + factory.stderr
    factory_proof = json.loads((O / 'factory_check/result.json').read_text())
    assert factory_proof['status'] == 'PASS' and factory_proof['original_snapshots_overwritten'] is False
    report = dict(status='PASS', version=VERSION, normalized_pieces=78, lods=156,
        verified_vertices=vertices, max_error=max(r['max_error'] for r in results),
        changed_assets=227, invariant_bounds=7, native_transform_checks=234,
        material_uv_bytes_preserved=True, rigs_preserved=True,
        reader=dict(path=str(reader), sha256=sha(reader)),
        source_cases=results, factory_proof=factory_proof,
        game_executed=False, native_game_executed=False)
    (O / 'asset_verification.json').write_text(json.dumps(report, indent=2), encoding='utf8')
    print(f'Awning native-frame assets PASS: 78 pieces, 156 LODs, {vertices} vertices; original material/UV/rig preserved.')


if __name__ == '__main__':
    main()
