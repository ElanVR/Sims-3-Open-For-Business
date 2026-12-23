"""Freeze manager source and focused proofs after the shared 59-suite gate.

This gate does not start compilation or the shared suite runner. Run those once
sources and tests are frozen. --refresh-focused only refreshes the manager
verifiers named in focused_verifiers(), then validates their reports.
"""
import argparse
import json
import subprocess
import sys
from pathlib import Path
from prepare_managers_0290 import B, O, VERSION, ASSEMBLY_VERSION, BASELINE_VERSION, BASELINE_SHA256, sha, diagnostic_sources


def focused_verifiers():
    # Keep these explicit: unrelated historical scripts must never count as proof.
    return [
        ('verify_managers_0290.py', 'managers_verification.json'),
        ('verify_manager_ui_0290.py', 'manager_ui_verification.json'),
        ('verify_manager_call_0290.py', 'manager_call_verification.json'),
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
        for tool, _ in focused_verifiers():
            subprocess.run([sys.executable, str(B / 'tools' / tool), '--stage', str(O)], cwd=str(B), check=True)
    sys.path[:0] = [str(B / 'tools'), str(B)]
    import verify_ticket_0_21_2 as regression

    manifest = json.loads((O / 'manifest.json').read_text(encoding='utf-8'))
    assert manifest['version'] == VERSION and manifest['baseline']['version'] == BASELINE_VERSION
    assert sha(manifest['baseline']['package']) == manifest['baseline']['sha256'] == BASELINE_SHA256
    compiled = json.loads((B / 'build/compile_manifest.json').read_text(encoding='utf-8'))
    old = json.loads((O / 'baseline/compile_manifest.json').read_text(encoding='utf-8'))
    assert old['version'] == BASELINE_VERSION + '.0' and len(old['sources']) == 169
    assert compiled['version'] == ASSEMBLY_VERSION and len(compiled['sources']) == 170
    added = set(compiled['sources']) - set(old['sources'])
    removed = set(old['sources']) - set(compiled['sources'])
    assert added == {'src\\BusinessManagers.cs'} and not removed, (added, removed)
    changed = {p: {'before': digest, 'after': compiled['sources'][p]} for p, digest in old['sources'].items() if compiled['sources'][p] != digest}
    assert 'src\\Bootstrap.cs' in changed and 'src\\BusinessModel.cs' in changed, changed
    assert all(sha(B / p) == digest for p, digest in compiled['sources'].items())
    assert sha(B / 'build/Elanvr_OpenForBusiness.dll') == compiled['assembly_sha256']

    evidence = ['research/original_manager_audit.json']
    for _, name in focused_verifiers():
        report = json.loads((O / name).read_text(encoding='utf-8'))
        assert report['status'] == 'PASS', name
        checked(report)
        controls = report.get('negative_controls', [])
        assert controls and all(row.get('rejected') for row in controls), name
        evidence.append(name)
    original = json.loads((O / evidence[0]).read_text(encoding='utf-8'))
    assert original['version'] == VERSION and original['status'] == 'PRIMARY_AUDIT'
    assert original['primary_resources'] and set(original['packages']) == {'EP3', 'EP9'}
    checked(original)

    tests = json.loads((B / 'build/ticket_0_21_2_tests.json').read_text(encoding='utf-8'))
    stamp = json.loads((B / 'build/ticket_0_21_2_stamp.json').read_text(encoding='utf-8'))
    assert len(tests) == 59 and all(row['exit_code'] == 0 for row in tests)
    assert stamp['status'] == 'PASS' and stamp['inputs'] == regression.inputs()
    assert stamp['assembly_sha256'] == compiled['assembly_sha256']
    assert stamp['report_sha256'] == sha(B / 'build/ticket_0_21_2_tests.json')

    proof = dict(
        status='PASS', version=VERSION, sources=compiled['sources'],
        added_sources={p: compiled['sources'][p] for p in sorted(added)}, changed_sources=changed,
        removed_sources=[], assembly_sha256=compiled['assembly_sha256'], regression_suites=59,
        regression_report_sha256=sha(B / 'build/ticket_0_21_2_tests.json'),
        regression_stamp_sha256=sha(B / 'build/ticket_0_21_2_stamp.json'),
        documentation_sha256=sha(B / 'docs/GERENTES_0_29_0.md'),
        evidence={name: sha(O / name) for name in evidence},
        auxiliary_inputs={str(path): sha(path) for path in diagnostic_sources().values()},
        tools={path.name: sha(path) for path in (B / 'tools').glob('*0290*') if path.is_file()},
        tests={path.name: sha(path) for path in (B / 'tests').glob('*.cs')},
        native_game_executed=False,
    )
    (O / 'verification_stamp.json').write_text(json.dumps(proof, ensure_ascii=False, indent=2), encoding='utf-8')
    print('0.29.0 gate PASS; manager rules, native boundaries and 59 general suites. In-game verification pending.')


if __name__ == '__main__':
    main()
