"""Read-only, byte-exact scope audit of 0.30.0 against frozen 0.29.5.

Replays the recorded UTF-8 byte edit plans in memory. The four separately
reviewed integration diffs are pinned by both pre-integration and final SHA256,
and their complete unified diffs are included in the report. No source, build,
package, installed file, or historical proof is modified by this script.
"""
from pathlib import Path
import collections
import difflib
import hashlib
import json
import re
import sys

from localize_sources_0300 import load_parser, walk

B = Path(__file__).resolve().parents[1]
O = Path('D:/TS3_Modding_Build/OFB/localization_0_30_0')
R = O / 'research'
P = load_parser(Path('D:/TS3_Modding_Build/OFB/localization_research/python_deps'))

# These are exact reviewed integration revisions, not filename exemptions.
# The report also emits every changed line for each revision.
INTEGRATIONS = {
    'Bootstrap.cs': (
        'ae02ce464c82fdeee717caeb8d00ddeb9b2244fbca88a674fe6310e7dc5902db',
        '8fa407f24c8cdfd4eabbb6409877f047fb66c07ce774a5c5675fe066063c4ecb',
        'Assembly version 0.30.0.0 and parameterized localized startup version notice.'),
    'BusinessCatalogCollection.cs': (
        'b9068bf0e8bb2a780a73be7e473d051bbbee11364418e16c19662f4aacdb277b',
        'e1ff3323ff49b03965ffbc87ebb2a01df5d20cbfe84956008d179420bfa4297c',
        'Localized collection display title; recognize 21 original/localized titles for 23 '
        'tables; retain native collection IDs, products, presets and user data while '
        'renaming the same managed collection after a language change.'),
    'BusinessModel.cs': (
        '03b93ee2f9b1c4451b01c6a96a2379348c3431b05564aba0098862a707b28722',
        '2c1abe17a7fe5a34dfab55c7de2b08380241843b7f22ae7cf861bbc2511c6d68',
        'Optional persistent ledger template/string arguments, display-only localization, '
        'transient LedgerText, and Record overload delegating to unchanged accounting body.'),
    'UiFontGuard.cs': (
        'c26c35ab78253a73fe3f7a5ec186430d1296281b9a60e73902aa1967a040a7ed',
        'e2c9689655cb7d9e93d3bb9ecf714f77cd5bf1874df7baab9326d3f7e7773d7b',
        'Clear font availability cache on locale change; select existing native fallback '
        'styles for Greek, Chinese, Japanese, Korean and Thai, absent from custom font.'),
}
NEW = {
    'OFBLocalization.cs': (
        'edd2d853d44d40927f8515009fd3f27a84cd0181d85c87d720da65201c7da432',
        'Private FNV STBL lookup, locale-aware formatting, fallback and locale cache.'),
    'OFBLayoutLocalization.cs': (
        '5a9e9187a9e1cbb7478810c2d74b28e16b5ecfa08fe9e7169a01b4e887d10533',
        'Exact initial-caption/tooltip map by packaged layout and control ID; weak '
        'per-window initialization before data binding.'),
}
SENSITIVE = {
    'RequestState', 'Acquire', 'SetActor', 'SetParameter',
    'AddOneShotScriptEventHandler', 'GetMethod', 'GetField', 'GetProperty',
    'CreateUILayoutKey', 'HashString64', 'HashString32', 'PlaySoloAnimation',
    'SetPosition', 'SetForward', 'SetOpacity', 'RouteToSlot', 'RouteToPoint',
    'ModifyFamilyFunds', 'ModifyFunds', 'ModifyCollectionInfo', 'CreateNewCollection',
}


def sha(raw):
    return hashlib.sha256(raw).hexdigest()


def read_json(path):
    return json.loads(path.read_text(encoding='utf8'))


def text(raw, node):
    return raw[node.start_byte:node.end_byte].decode('utf8')


def inspect(raw):
    result = dict(asset_identifier_literals=[], comparison_literals=[], native_calls=[],
                  hexadecimal_ids=[], picker_item_arguments=[], accounting_operands=[])
    root = P.parse(raw).root_node
    for n in walk(root):
        if n.type in ('string_literal', 'verbatim_string_literal'):
            value = text(raw, n)
            if re.match(r'^"(?:Elanvr[./]|Sims3[./]|[atcpuf]-|a2[co]-|c2o-|b2o-|0x)', value):
                result['asset_identifier_literals'].append(value)
        if n.type == 'integer_literal' and re.match(r'0[xX]', text(raw, n)):
            result['hexadecimal_ids'].append(text(raw, n))
        if n.type == 'binary_expression':
            op = n.child_by_field_name('operator')
            if op and text(raw, op) in ('==', '!='):
                result['comparison_literals'].extend(text(raw, c) for c in walk(n)
                    if c.type in ('string_literal', 'verbatim_string_literal'))
        if n.type == 'switch_section':
            result['comparison_literals'].extend(text(raw, c) for c in n.named_children
                if c.type in ('string_literal', 'verbatim_string_literal'))
        if n.type != 'invocation_expression':
            continue
        fun = n.child_by_field_name('function')
        name = text(raw, fun)
        short = name.split('.')[-1]
        args = n.child_by_field_name('arguments')
        if short in SENSITIVE:
            result['native_calls'].append(text(raw, n))
        if args and args.named_children and short in ('Row', 'Person', 'ObjectRow'):
            result['picker_item_arguments'].append([name, text(raw, args.named_children[0])])
        if short == 'Record' and '.' in name and 'Diagnostics' not in name and args and len(args.named_children) == 3:
            result['accounting_operands'].append([name, text(raw, args.named_children[0]),
                                                text(raw, args.named_children[2])])
    return result


def method(raw, name, parameter=None):
    for n in walk(P.parse(raw).root_node):
        if n.type != 'method_declaration':
            continue
        if text(raw, n.child_by_field_name('name')) != name:
            continue
        if parameter and parameter not in text(raw, n.child_by_field_name('parameters')):
            continue
        return text(raw, n.child_by_field_name('body')).replace('\r\n', '\n')
    raise AssertionError(('method absent', name, parameter))


def same_scope(expected, current, name):
    assert expected == current, ('unexplained source difference', name, sha(expected), sha(current))


def main():
    index = read_json(B / '.project/current_sources.json')
    baseline_manifest = read_json(O / 'baseline/compile_manifest.json')
    compiled = read_json(B / 'build/compile_manifest.json')
    records = {Path(row['old']).name: row for row in index}
    assert len(records) == len(index) == 174
    original, expected, phases = {}, {}, collections.defaultdict(list)
    for name, row in records.items():
        path = O / 'baseline/sources' / row['old']
        if not path.is_file():
            continue
        raw = path.read_bytes()
        key = row['old'].replace('/', '\\')
        assert sha(raw) == baseline_manifest['sources'][key], ('baseline hash', name)
        original[name] = expected[name] = raw
    assert len(original) == 172 and len(baseline_manifest['sources']) == 172
    stages = []
    for plan_name in ('source_edit_plan.json', 'ledger_edit_plan.json'):
        plan = read_json(R / plan_name)
        total = 0
        for row in plan['files']:
            name = Path(row['file']).name
            raw = expected[name]
            if plan_name == 'ledger_edit_plan.json' and name == 'BusinessUI.cs':
                before = raw
                assert raw.count(b'Row(entry,entry.Description,') == 1
                raw = raw.replace(b'Row(entry,entry.Description,', b'Row(entry,entry.DisplayDescription,')
                phases[name].append(dict(phase='ledger-display integration before ledger plan',
                    before_sha256=sha(before), after_sha256=sha(raw),
                    before='Row(entry,entry.Description,', after='Row(entry,entry.DisplayDescription,'))
            assert sha(raw) == row['sha256_before'], (plan_name, name, 'input')
            for edit in sorted(row['edits'], key=lambda e: e['start'], reverse=True):
                assert raw[edit['start']:edit['end']] == edit['before'].encode('utf8'), (plan_name, name, edit['line'])
                raw = raw[:edit['start']] + edit['after'].encode('utf8') + raw[edit['end']:]
            assert sha(raw) == row['sha256_after'], (plan_name, name, 'output')
            expected[name] = raw
            total += len(row['edits'])
            phases[name].append(dict(phase=plan_name, edits=len(row['edits']),
                before_sha256=row['sha256_before'], after_sha256=sha(raw)))
        stages.append(dict(plan=plan_name, sha256=sha((R / plan_name).read_bytes()),
                           files=len(plan['files']), edits=total))
    layout_asset_additions = {}
    for edit in read_json(R / 'layout_entrypoint_edits.json'):
        name = Path(edit['path']).name
        before = expected[name]
        raw = before.replace(b'\r\n', b'\n')
        assert raw.count(edit['before'].encode('utf8')) == 1, ('layout entrypoint', name)
        raw = raw.replace(edit['before'].encode('utf8'), edit['after'].encode('utf8'))
        expected[name] = raw
        layout_asset_additions[name] = re.findall(r'"Elanvr[./][^"]*"', edit['after'])
        phases[name].append(dict(phase='layout entrypoint before data binding',
            before_sha256=sha(before), after_sha256=sha(raw),
            crlf_sequences_normalized=before.count(b'\r\n'),
            before=edit['before'], after=edit['after']))

    integration_diffs = []
    for name, (before_hash, after_hash, reason) in INTEGRATIONS.items():
        raw = (B / records[name]['new']).read_bytes()
        assert sha(expected[name]) == before_hash, ('integration input', name)
        assert sha(raw) == after_hash, ('unreviewed integration revision', name)
        diff = '\n'.join(difflib.unified_diff(expected[name].decode('utf8').splitlines(),
            raw.decode('utf8').splitlines(), 'planned/' + name, 'integrated/' + name, n=3))
        assert diff
        integration_diffs.append(dict(file=records[name]['new'], reason=reason,
            before_sha256=before_hash, after_sha256=after_hash,
            diff_sha256=sha(diff.encode('utf8')), diff=diff))
        phases[name].append(dict(phase='separately reviewed integration',
            before_sha256=before_hash, after_sha256=after_hash, reason=reason))
        expected[name] = raw

    current = {name: (B / row['new']).read_bytes() for name, row in records.items()}
    for name in original:
        same_scope(expected[name], current[name], name)
    assert set(current) - set(original) == set(NEW)
    for name, (digest, _) in NEW.items():
        assert sha(current[name]) == digest, ('new helper changed since reviewed tests', name)

    stable, checked = collections.Counter(), []
    for name in original:
        a, b = inspect(original[name]), inspect(current[name])
        for category in a:
            # Collection title matching/rename calls are the sole deliberate
            # native-call/comparison additions. The exact full diff is pinned above.
            if name == 'BusinessCatalogCollection.cs' and category in ('native_calls', 'comparison_literals'):
                continue
            if category == 'asset_identifier_literals' and layout_asset_additions.get(name):
                assert collections.Counter(b[category]) == collections.Counter(a[category]) + collections.Counter(layout_asset_additions[name]), ('unexpected layout identity', name)
                stable[category] += len(a[category])
                continue
            assert a[category] == b[category], ('protected behavior changed', name, category)
            stable[category] += len(a[category])
        checked.append(name)

    model_old, model_new = original['BusinessModel.cs'], current['BusinessModel.cs']
    for name, param in (('Record', 'string text'), ('RecordCash', None), ('EnsureCashHistory', None)):
        assert method(model_old, name, param) == method(model_new, name, param), ('cash method changed', name)
    old_ui, ui = original['BusinessUI.cs'], current['BusinessUI.cs']
    assert method(old_ui, 'Row') == method(ui, 'Row')
    assert 'new ObjectPicker.RowInfo(item,' in method(ui, 'Row')
    assert 'result[0].Item' in method(ui, 'Pick', 'List<ObjectPicker.TabInfo>')
    assert 'Row(s,global::Elanvr.OpenForBusiness.OFBLocalization.Text(s),"")' in method(ui, 'Action')
    assert 'rows.Add(Row(command,global::Elanvr.OpenForBusiness.OFBLocalization.Text(command),business.Name))' in ui.decode('utf8')
    menu_old, menu = original['RestaurantMenu.cs'], current['RestaurantMenu.cs']
    for name in ('OtherAliases', 'Match', 'Normalize', 'Find', 'Quote', 'QuoteWater', 'ChooseAutomatic', 'Initialize'):
        assert method(menu_old, name) == method(menu, name), ('recipe identity logic changed', name)
    assert 'Recipe recipe=Match(OtherAliases(source.Name))' in menu.decode('utf8')
    assert 'RecipeKey=recipe.Key' in menu.decode('utf8')

    renderer = next(x for x in read_json(R / 'source_edit_plan.json')['files'] if x['file'].endswith('ClothingSimPreview.cs'))
    assert len(renderer['edits']) == 4 and all(e['boundary'] == 'display-call:Status[0]' for e in renderer['edits'])
    assert not phases['ClothingSimPreview.cs'][1:]
    skin = current['Ts2Skin.cs'].replace(b'OFBLayoutLocalization.Prepare(root,name);', b'')
    assert skin == original['Ts2Skin.cs'].replace(b'\r\n', b'\n')

    proof_files = ('localization_runtime_verification.json', 'layout_localization_verification.json',
                   'collection_localization_verification.json', 'ledger_localization_verification.json')
    reused = []
    for name in proof_files:
        path = O / name
        if not path.exists():
            path = R / name
        proof = read_json(path)
        assert proof['status'] == 'PASS', name
        inputs = proof.get('inputs', {})
        for file, digest in inputs.items():
            path_input = Path(file)
            if path_input.suffix == '.cs' and path_input.name in records:
                assert sha(current[path_input.name]) == digest, ('stale production proof', name, file)
        if name == 'ledger_localization_verification.json':
            assert proof['model_sha256'] == sha(model_new)
        reused.append(dict(file=str(path), sha256=sha(path.read_bytes()), status=proof['status']))

    negatives = []
    def reject(label, action):
        try:
            action()
        except AssertionError:
            negatives.append(dict(name=label, rejected=True))
        else:
            raise AssertionError(('negative control accepted', label))
    reject('Unrecorded renderer change', lambda: same_scope(expected['ClothingSimPreview.cs'], current['ClothingSimPreview.cs'] + b'\n// unrecorded\n', 'ClothingSimPreview.cs'))
    reject('Translated or altered dispatch token', lambda: same_scope(expected['BusinessUI.cs'], ui.replace(b'command=="Retirar negocio"', b'command=="Remove Business"'), 'BusinessUI.cs'))
    reject('Picker label substituted for identity', lambda: same_scope(expected['BusinessUI.cs'], ui.replace(b'new ObjectPicker.RowInfo(item,', b'new ObjectPicker.RowInfo(name,'), 'BusinessUI.cs'))
    reject('Unrecorded transaction operand', lambda: same_scope(expected['BusinessModel.cs'], model_new.replace(b'RecordCash(time,text,value)', b'RecordCash(time,text,42)'), 'BusinessModel.cs'))

    files = []
    for name, row in sorted(records.items()):
        digest = sha(current[name])
        assert compiled['sources'][row['old'].replace('/', '\\')] == digest, ('compile manifest stale', name)
        files.append(dict(file=row['new'], baseline_sha256=sha(original[name]) if name in original else None,
            current_sha256=digest, compiled_sha256=digest, byte_identical_to_baseline=name in original and current[name] == original[name],
            phases=phases[name] if name in original else [dict(phase='new localization helper', reason=NEW[name][1])]))
    assert len(compiled['sources']) == 174
    report = dict(status='PASS', version='0.30.0', baseline_version=baseline_manifest['version'],
        baseline_sources=172, current_sources=174, unchanged_sources=sum(f['byte_identical_to_baseline'] for f in files),
        stages=stages, layout_entrypoints=5, integration_diffs=integration_diffs,
        unexplained_differences=[], protected_checks=dict(stable),
        accounting_bodies_identical=['Record(double,string,int)', 'RecordCash', 'EnsureCashHistory'],
        picker_identity_separate_from_labels=True, business_dispatch_tokens_unchanged=True,
        recipe_aliases_and_recipe_keys_unchanged=True, renderer_only_four_status_text_changes=True,
        ts2_skin_mask_bytes_and_geometry_unchanged_after_line_ending_normalization=True,
        collection_exception='Only localized title recognition/renaming; exact diff pinned and existing 123-assertion proof reused.',
        negative_controls=negatives, existing_proofs=reused, files=files,
        compiled_assembly_sha256=compiled['assembly_sha256'],
        limits=['Static byte/AST scope audit and prior managed boundary proofs; does not run TS3.',
                'Does not prove native rendering, font glyph appearance, UI clipping, native routing/animations or save-engine persistence.',
                'Four separately reviewed integration revisions are pinned by exact SHA256 and full diffs, not regenerated from edit plans.',
                'A locale title is deliberately used only to recognize legacy/global native collections; resource IDs and dispatch keys remain invariant.'])
    output = O / 'source_scope_verification.json'
    output.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps({k: v for k, v in report.items() if k not in ('files', 'integration_diffs')}, ensure_ascii=True, indent=2))


if __name__ == '__main__':
    main()
