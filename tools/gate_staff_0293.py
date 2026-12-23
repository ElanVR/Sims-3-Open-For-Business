"""Freeze staff corrections and focused proofs after the shared 59-suite gate.

This gate does not start compilation or the shared suite runner. Run those once
sources and tests are frozen. --refresh-focused only refreshes the named
verifiers named in focused_verifiers(), then validates their reports.
"""
import argparse
import json
import shutil
import subprocess
import sys
from pathlib import Path
from prepare_staff_0293 import B, O, VERSION, ASSEMBLY_VERSION, BASELINE_VERSION, BASELINE_SHA256, sha


def focused_verifiers():
    # Keep these explicit: unrelated historical scripts must never count as proof.
    return [
        ('verify_staff_dispatch_0293.py', 'staff_dispatch_verification.json', '0.29.3'),
        ('verify_staff_needs_0293.py', 'staff_needs_verification.json', '0.29.3'),
        ('verify_manager_restock_0293.py', 'manager_restock_verification.json', '0.29.3'),
        ('verify_debug_0292.py', 'debug_verification.json', '0.29.2'),
        ('verify_debug_sim_0292.py', 'debug_sim_verification.json', '0.29.2'),
        ('verify_badge_dump_0292.py', 'badge_dump_verification.json', '0.29.2'),
        ('verify_debug_lots_0292.py', 'debug_lot_verification.json', '0.29.2'),
    ]


def checked(report):
    for section in ('inputs', 'sources'):
        values = report.get(section, {})
        if isinstance(values, dict):
            for name, digest in values.items():
                if isinstance(digest, str) and len(digest) == 64:
                    assert sha(name) == digest, name
    for child in report.get('reports', {}).values():
        if isinstance(child, dict):
            checked(child)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--refresh-focused', action='store_true')
    args = parser.parse_args()
    if args.refresh_focused:
        for tool, _, _ in focused_verifiers():
            subprocess.run([sys.executable, str(B / 'tools' / tool), '--stage', str(O)], cwd=str(B), check=True)
    sys.path[:0] = [str(B / 'tools'), str(B)]
    import verify_ticket_0_21_2 as regression

    manifest = json.loads((O / 'manifest.json').read_text(encoding='utf-8'))
    assert manifest['version'] == VERSION and manifest['baseline']['version'] == BASELINE_VERSION
    assert sha(manifest['baseline']['package']) == manifest['baseline']['sha256'] == BASELINE_SHA256
    compiled = json.loads((B / 'build/compile_manifest.json').read_text(encoding='utf-8'))
    old = json.loads((O / 'baseline/compile_manifest.json').read_text(encoding='utf-8'))
    assert old['version'] == BASELINE_VERSION + '.0' and len(old['sources']) == 172
    assert compiled['version'] == ASSEMBLY_VERSION and len(compiled['sources']) == 172
    added = set(compiled['sources']) - set(old['sources'])
    removed = set(old['sources']) - set(compiled['sources'])
    assert not added and not removed, (added, removed)
    changed = {p: {'before': digest, 'after': compiled['sources'][p]} for p, digest in old['sources'].items() if compiled['sources'][p] != digest}
    assert 'src\\Bootstrap.cs' in changed, changed
    assert all(sha(B / p) == digest for p, digest in compiled['sources'].items())
    assert sha(B / 'build/Elanvr_OpenForBusiness.dll') == compiled['assembly_sha256']

    evidence = []
    for _, name, report_version in focused_verifiers():
        report = json.loads((O / name).read_text(encoding='utf-8'))
        assert report['status'] == 'PASS' and report['version'] == report_version, name
        checked(report)
        controls = report.get('negative_controls', [report['negative_control']] if 'negative_control' in report else [])
        assert controls and all(row.get('rejected') for row in controls), name
        evidence.append(name)

    # These are the original captured session files. The new build is not
    # declared game-tested just because its predecessor supplied real traces.
    logs = list((O / 'logs').glob('*'))
    assert any(path.name.startswith('OFBDebug_Export_') and path.suffix == '.xml' for path in logs)
    analysis = json.loads((O / 'logs/analysis.json').read_text(encoding='utf8'))
    assert analysis['status'] == 'ANALYZED' and analysis['complete_xml']
    assert analysis['debug_on'] and analysis['debug_off'] and analysis['entries'] == 37062
    assert analysis['cashier_reassignments'] == 1
    assert sha(analysis['log']) == analysis['sha256'] == '32393424cb59705c3450a7024f36c99136f60eecb88b678a7ad163377ad8bc3f'
    evidence.extend(path.relative_to(O).as_posix() for path in logs if path.is_file())
    tests = json.loads((B / 'build/ticket_0_21_2_tests.json').read_text(encoding='utf-8'))
    stamp = json.loads((B / 'build/ticket_0_21_2_stamp.json').read_text(encoding='utf-8'))
    assert len(tests) == 59 and all(row['exit_code'] == 0 for row in tests)
    assert stamp['status'] == 'PASS' and stamp['inputs'] == regression.inputs()
    assert stamp['assembly_sha256'] == compiled['assembly_sha256']
    assert stamp['report_sha256'] == sha(B / 'build/ticket_0_21_2_tests.json')

    # Keep the exact reviewed candidate sources outside the working checkout.
    # Existing snapshots may be verified repeatedly, never silently replaced.
    snapshot = O / 'sources'
    for name, digest in compiled['sources'].items():
        target = snapshot / name
        if target.exists():
            assert sha(target) == digest, 'Existing candidate snapshot differs: ' + name
        else:
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(B / name, target)
        assert sha(target) == digest, name
    saved_manifest = O / 'compile_manifest.json'
    if saved_manifest.exists():
        assert sha(saved_manifest) == sha(B / 'build/compile_manifest.json'), 'Candidate compilation changed after freeze'
    else:
        shutil.copyfile(B / 'build/compile_manifest.json', saved_manifest)

    proof = dict(
        status='PASS', version=VERSION, sources=compiled['sources'],
        added_sources={p: compiled['sources'][p] for p in sorted(added)}, changed_sources=changed,
        removed_sources=[], assembly_sha256=compiled['assembly_sha256'], regression_suites=59,
        regression_report_sha256=sha(B / 'build/ticket_0_21_2_tests.json'),
        regression_stamp_sha256=sha(B / 'build/ticket_0_21_2_stamp.json'),
        documentation_sha256=sha(B / 'docs/EMPLEADOS_0_29_3.md'),
        evidence={name: sha(O / name) for name in evidence},
        tools={path.name: sha(path) for path in (B / 'tools').glob('*0293*') if path.is_file()},
        regression_tools={tool: sha(B / 'tools' / tool) for tool, _, _ in focused_verifiers() if '0292' in tool},
        tests={path.name: sha(path) for path in (B / 'tests').iterdir() if path.suffix in ('.cs', '.py', '.tsv')},
        native_game_executed=False,
    )
    (O / 'verification_stamp.json').write_text(json.dumps(proof, ensure_ascii=False, indent=2), encoding='utf-8')
    print('0.29.3 gate PASS; employee duties, manager restocking, debug regression and 59 general suites. In-game verification pending.')


if __name__ == '__main__':
    main()
