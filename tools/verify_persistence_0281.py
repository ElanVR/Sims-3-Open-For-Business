"""Fresh-process real-DLL persistence contract replay; no edits to player saves.

The installed native IsFieldSerializable implementation executes. Assembly
admission and root field write/read follow its decompiled native contract.
An explicit managed XML reference writer replaces the .nhd serializer boundary;
this does not claim native game save/load, world routing, NPC autonomy or render.
"""
from pathlib import Path
import hashlib
import json
import re
import struct
import subprocess
import sys

B = Path(__file__).resolve().parents[1]
O = Path('D:/TS3_Modding_Build/OFB/persistence_0_28_1/persistence_tests')
sys.path.insert(0, str(B))
from dbpf import read_index


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def run(args, expected=0):
    result = subprocess.run([str(x) for x in args], cwd=B, text=True, capture_output=True)
    if result.returncode != expected:
        raise RuntimeError(result.stdout + result.stderr)
    return result


def main():
    O.mkdir(parents=True, exist_ok=True)
    baseline = O.parent / 'baseline/Elanvr_OpenForBusiness_TS3.package'
    entry, = [row for row in read_index(baseline) if row[0] == 0x073faa07]
    assert entry[4] == entry[5] and entry[6] == 0x10000
    with baseline.open('rb') as handle:
        handle.seek(entry[3])
        payload = handle.read(entry[5])
    blocks = struct.unpack_from('<H', payload, 69)[0]
    old_dll = O / 'Baseline_0.28.0.dll'
    old_dll.write_bytes(payload[71 + blocks * 8:])
    assert old_dll.read_bytes()[:2] == b'MZ'
    source = B / 'tests/PersistenceNativeRegistryTests.cs'
    exe = O / 'PersistenceNativeRegistryTests.exe'
    compile_output = run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe', '/nologo', '/out:' + str(exe), source]).stdout
    refs = B / 'local_refs'
    current = B / 'build/Elanvr_OpenForBusiness.dll'
    results = {}
    for label, dll in [('baseline', old_dll), ('candidate', current)]:
        a, b, empty = [O / f'{label}_{suffix}.xml' for suffix in ['save_a', 'save_b', 'empty']]
        output = []
        for mode, path, number in [('save', a, '1'), ('save', b, '2'), ('save-empty', empty, '0')]:
            output.append(run([exe, mode, dll, refs, path, number]).stdout)
        restored = subprocess.run([str(x) for x in [exe, 'load', dll, refs, a, b, empty]], cwd=B, text=True, capture_output=True)
        output.append(restored.stdout + restored.stderr)
        if label == 'baseline':
            assert all('SAVE roots=0 ' in text for text in output[:3]), output
            assert restored.returncode != 0 and 'native scanner admits exactly Registry.sData' in output[-1], output[-1]
        else:
            assert all('SAVE roots=1 ' in text for text in output[:3]), output
            assert restored.returncode == 0, output[-1]
            assert re.search(r'LOAD (\d+) checks passed', output[-1]), output[-1]
        log = O / f'{label}.log'
        log.write_text(''.join(output), encoding='utf8')
        results[label] = dict(assembly=str(dll), assembly_sha256=sha(dll), expected_failure=label == 'baseline',
            load_exit_code=restored.returncode, output=''.join(output), log=str(log), log_sha256=sha(log),
            snapshots={str(path): sha(path) for path in [a, b, empty]})
    inputs = [Path(__file__), source, current, baseline,
        B / 'research/persistence_0_28_1/Sims3.SimIFace.PersistStatic.cs',
        B / 'research/persistence_0_28_1/Sims3.SimIFace.PersistableAttribute.cs', refs / 'SimIFace.dll']
    report = dict(status='PASS', checks=int(re.search(r'LOAD (\d+) checks passed', results['candidate']['output'])[1]),
        baseline_negative_control_reproduced=True, fresh_processes=True, results=results, compile_output=compile_output,
        native_methods_executed=['Sims3.SimIFace.PersistStatic.IsFieldSerializable'],
        actual_shipped_types=True, game_executed=False, native_nhd_serializer_executed=False,
        limits='Managed XML reference writer is the explicit .nhd serializer boundary. Native graphical runtime, world/NPC recovery and routing are not executed.',
        inputs={str(path): sha(path) for path in inputs})
    (O / 'persistence_tests.json').write_text(json.dumps(report, indent=2), encoding='utf8')
    print(f"{report['checks']} fresh-process real-DLL persistence checks passed; archived 0.28.0 fails native root admission as expected.")


if __name__ == '__main__':
    main()
