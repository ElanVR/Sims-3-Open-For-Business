"""Repair absolute control IDs in new, isolated awning catalog/marker resources.

The historical node() helper adds its own ROOT to a relative ID. The former
generators passed absolute IDs, producing uint32 properties above 0xffffffff.
Read the frozen layouts, change only those IDs, and preserve original artwork.
"""
import copy
import json
import sys
import xml.etree.ElementTree as E
from prepare_awning_0270 import B, O, VERSION, sha
sys.path.insert(0, str(B))
from package_mod import fnv

HELPER_ROOT = 0xD0FB1000


def repair(source, name):
    tree = E.parse(source)
    original = copy.deepcopy(tree.getroot())
    fixes = []
    for prop in tree.getroot().iter('prop'):
        if prop.get('name') != 'ControlID':
            continue
        value = int(prop.get('value'), 0)
        if value > 0xFFFFFFFF:
            corrected = value - HELPER_ROOT
            assert 0 <= corrected <= 0xFFFFFFFF
            fixes.append(dict(before=hex(value), after=hex(corrected)))
            prop.set('value', hex(corrected))
    expected = 130 if name == 'Marker' else 1
    assert len(fixes) == expected, (name, fixes)
    controls = [int(p.get('value'), 0) for p in tree.getroot().iter('prop')
                if p.get('name') == 'ControlID']
    assert all(0 <= value <= 0xFFFFFFFF for value in controls)
    if name == 'Marker':
        assert len(controls) == len(set(controls))
        assert set(controls) == {0xD0FBA000, 0xD0FBA001,
            *range(0xD0FBA064, 0xD0FBA0C4), *range(0xD0FBA0C8, 0xD0FBA0E8)}
        for obj in tree.getroot().iter('object'):
            control = obj.find("prop[@name='ControlID']")
            if control is not None:
                assert int(obj.find("prop[@name='WindowFlags']").get('value'), 0) & 0x10
    else:
        private = [value for value in controls if value >= 0xD0FB9000]
        assert len(private) == len(set(private))
        assert {0xD0FB9010, 0xD0FB9011, 0xD0FB9012,
                0xD0FB9020, 0xD0FB9021, 0xD0FB9023, 0xD0FB9024} <= set(controls)
    # Independent readback proves no image key, flag, area or other property was changed.
    for prop in original.iter('prop'):
        if prop.get('name') == 'ControlID' and int(prop.get('value'), 0) > 0xFFFFFFFF:
            prop.set('value', hex(int(prop.get('value'), 0) - HELPER_ROOT))
    assert E.tostring(original) == E.tostring(tree.getroot())
    return tree, fixes


def main():
    ui = O / 'ui'
    ui.mkdir(exist_ok=True)
    manifest = json.loads((O / 'manifest.json').read_text())
    assert manifest['version'] == VERSION and not manifest['resources']
    records, repairs = [], {}
    for name in ['Catalog', 'Marker']:
        label = 'Elanvr.OpenForBusiness.Awning.' + name
        source = O / 'baseline/ui/awning_tool/layouts' / (label + '.xml')
        tree, fixes = repair(source, name)
        target = ui / source.name
        tree.write(target, encoding='utf-8', xml_declaration=True)
        records.append(dict(type=0x025C95B6, group=0, instance=fnv(label),
                            label=label, file='ui/' + target.name, sha256=sha(target)))
        repairs[name] = dict(source=str(source), source_sha256=sha(source),
                             control_id_fixes=fixes, all_other_properties_identical=True)
        # Authored copies are independent of historical staging assets.
        with (B / 'ui/awning_tool/layouts' / target.name).open('wb') as dest:
            dest.write(target.read_bytes())
    manifest.update(resources=records, layout_repairs=repairs,
                    original_artwork_unchanged=True, native_build_layout_overwritten=False)
    (O / 'manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf8')
    print('Repaired 130 marker IDs and one catalog status ID; all other layout properties preserved.')


if __name__ == '__main__':
    main()
