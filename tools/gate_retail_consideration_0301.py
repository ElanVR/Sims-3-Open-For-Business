"""Freeze retail consideration proofs after real compilation and 59 suites.

source_scope.json in this release's stage is a reviewed, explicit contract:
  changed_sources / added_sources / removed_sources: compile-manifest paths;
  focused_reports: [{file, version, negative_controls_required}].
Every report must be PASS and its declared current input hashes must match.
This tool does not start compilation, verifiers or the regression runner.
"""
import json
from pathlib import Path
import sys
from prepare_retail_consideration_0301 import (
    B, O, VERSION, ASSEMBLY_VERSION, BASELINE_VERSION, BASELINE_SHA256,
    DOCUMENT, RESOURCE_COUNT, freeze, sha)


def check_report(report):
    for section in ('inputs', 'sources'):
        values = report.get(section, {})
        if isinstance(values, dict):
            for path, digest in values.items():
                if isinstance(digest, str) and len(digest) == 64:
                    target = Path(path)
                    if not target.is_absolute():
                        target = B / target
                    assert sha(target) == digest, path
    children = report.get('reports', {})
    if isinstance(children, dict):
        for child in children.values():
            if isinstance(child, dict):
                check_report(child)


def main():
    sys.path[:0] = [str(B / 'tools'), str(B)]
    import verify_ticket_0_21_2 as regression
    manifest = json.loads((O / 'manifest.json').read_text(encoding='utf8'))
    compiled = json.loads((B / 'build/compile_manifest.json').read_text(encoding='utf8'))
    old = json.loads((O / 'baseline/compile_manifest.json').read_text(encoding='utf8'))
    scope = json.loads((O / 'source_scope.json').read_text(encoding='utf8'))
    assert manifest['version'] == VERSION and manifest['baseline']['version'] == BASELINE_VERSION
    assert sha(manifest['baseline']['package']) == BASELINE_SHA256 == manifest['baseline']['sha256']
    assert old['version'] == BASELINE_VERSION + '.0' and compiled['version'] == ASSEMBLY_VERSION
    added = set(compiled['sources']) - set(old['sources'])
    removed = set(old['sources']) - set(compiled['sources'])
    changed = {p: dict(before=digest, after=compiled['sources'][p])
               for p, digest in old['sources'].items()
               if p in compiled['sources'] and compiled['sources'][p] != digest}
    assert set(changed) == set(scope['changed_sources']), changed
    assert added == set(scope.get('added_sources', [])), added
    assert removed == set(scope.get('removed_sources', [])), removed
    assert changed, 'Empty correction'
    assert all(sha(B / p) == digest for p, digest in compiled['sources'].items())
    assert sha(B / 'build/Elanvr_OpenForBusiness.dll') == compiled['assembly_sha256']
    localization = json.loads((O / 'baseline/localization_sources.json').read_text(encoding='utf8'))
    current = {p.relative_to(B / 'resources/localization').as_posix(): sha(p)
               for p in (B / 'resources/localization').rglob('*.json')}
    assert current == localization, 'Localization source changed during DLL-only correction'
    inputs = {}
    def collect(path):
        inputs[str(path)] = sha(path)
    focused = scope['focused_reports']
    assert focused and any(r.get('negative_controls_required') for r in focused)
    for descriptor in focused:
        path = O / descriptor['file']
        report = json.loads(path.read_text(encoding='utf8'))
        assert report['status'] == 'PASS', path
        if descriptor.get('version'):
            assert report['version'] == descriptor['version'], path
        check_report(report)
        if descriptor.get('negative_controls_required'):
            controls = report.get('negative_controls',
                                  [report['negative_control']] if 'negative_control' in report else [])
            assert controls and all(row.get('rejected') for row in controls), path
        collect(path)
    tests = json.loads((B / 'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'))
    stamp = json.loads((B / 'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'))
    assert len(tests) == 59 and all(r['exit_code'] == 0 for r in tests)
    assert stamp['status'] == 'PASS' and stamp['inputs'] == regression.inputs()
    assert stamp['assembly_sha256'] == compiled['assembly_sha256']
    assert stamp['report_sha256'] == sha(B / 'build/ticket_0_21_2_tests.json')
    for path in [DOCUMENT, O / 'source_scope.json', O / 'baseline/localization_sources.json',
                 B / 'build/compile_manifest.json', B / 'build/ticket_0_21_2_tests.json',
                 B / 'build/ticket_0_21_2_stamp.json', B / 'project.py', B / 'AGENTS.md',
                 B / 'tools/run_localization_regressions_0300.py',
                 B / 'tools/localization_test_support_0300.py',
                 B / 'tests/localization_bootstrap/sitecustomize.py']:
        collect(path)
    # The explicit localization boundary is used only by isolated old suites;
    # the production compiler above still targets the actual game assemblies.
    audit = Path('D:/TS3_Modding_Build/OFB/localization_0_30_0/legacy_compiler_boundaries.jsonl')
    assert audit.is_file() and audit.stat().st_size, 'Missing regression boundary audit'
    freeze(audit, O / 'legacy_compiler_boundaries.jsonl')
    collect(O / 'legacy_compiler_boundaries.jsonl')
    for folder, pattern in [(B / 'tools', '*0301*'), (B / 'tests', '*')]:
        for path in folder.glob(pattern):
            if path.is_file() and path.suffix in ('.cs', '.py', '.tsv', '.ps1'):
                collect(path)
    for name, digest in compiled['sources'].items():
        freeze(B / name, O / 'sources' / name, digest)
    freeze(B / 'build/compile_manifest.json', O / 'compile_manifest.json')
    freeze(B / 'build/Elanvr_OpenForBusiness.dll', O / 'after/Elanvr_OpenForBusiness.dll', compiled['assembly_sha256'])
    proof = dict(status='PASS', version=VERSION, sources=compiled['sources'],
                 added_sources={p: compiled['sources'][p] for p in sorted(added)},
                 changed_sources=changed, removed_sources=sorted(removed),
                 assembly_sha256=compiled['assembly_sha256'], regression_suites=59,
                 resources=RESOURCE_COUNT, preserved_locale_tables=23,
                 localization_sources=localization, inputs=inputs,
                 native_game_executed=False,
                 limits='Managed behavior and original-resource audit; native animation and autonomy need user observation.')
    (O / 'verification_stamp.json').write_text(json.dumps(proof, ensure_ascii=False, indent=2), encoding='utf8')
    print('0.30.1 gate PASS: %s current sources, focused proofs, unchanged localization, 59 suites.' % len(compiled['sources']))


if __name__ == '__main__':
    main()
