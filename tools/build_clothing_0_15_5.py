"""Package only booth facing code plus two routing rigs and two slot tables."""
from pathlib import Path
import hashlib, json, shutil, sys
B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B), str(B / 'tools')]
from package_mod import script_resource, write_dbpf, fnv
from dbpf import read_index, read_resource

PREVIOUS = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.15.4/Elanvr_OpenForBusiness_TS3.package')
SHA = 'b97a0ae105ea6391f1b09fbff85823e57a11d10daf540860e73cb591b456e17a'
OUT = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.15.5')

def digest(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def normal(d): return {k.replace('\\', '/'): v for k, v in d.items()}

def main():
    if digest(PREVIOUS) != SHA: raise ValueError('Previous release changed')
    dll = B / 'build/Elanvr_OpenForBusiness.dll'
    compile = json.loads((B / 'build/compile_manifest.json').read_text(encoding='utf8'))
    stamp = json.loads((B / 'build/verification_stamp.json').read_text(encoding='utf8'))
    reports = json.loads((B / 'build/test_report.json').read_text(encoding='utf8'))
    sources = {p.relative_to(B).as_posix(): digest(p) for p in sorted((B / 'src').glob('*.cs'))}
    tests = {p.relative_to(B).as_posix(): digest(p) for p in sorted((B / 'tests').glob('*')) if p.suffix in ('.cs', '.py', '.tsv')}
    if (compile['version'] != '0.15.5.0' or normal(compile['sources']) != sources
        or compile['assembly_sha256'] != digest(dll) or stamp['assembly_sha256'] != digest(dll)
        or normal(stamp['tests']) != tests or stamp['report_sha256'] != digest(B / 'build/test_report.json')
        or len(reports) != 65 or any(r['exit_code'] for r in reports)):
        raise ValueError('Changed or unverified build')
    original = normal(json.loads((PREVIOUS.parent / 'compile_manifest.json').read_text(encoding='utf8'))['sources'])
    allowed = {'src/' + n + '.cs' for n in ['Bootstrap', 'ClothingBoothRouting', 'ClothingDiagnostics']}
    changed = {k for k in original if original[k] != sources.get(k)}
    if changed != allowed or sources.keys() != original.keys(): raise ValueError('Unexpected source changes ' + str(changed))
    for file in ('Checkout.cs', 'CheckoutScene.cs', 'CheckoutResult.cs', 'ShoppingBagPosture.cs', 'TradeAnimationSession.cs'):
        if original['src/' + file] != sources['src/' + file]: raise ValueError('Protected source changed ' + file)
    assets = json.loads((B / 'local_ts3_clothing_objects/manifest.json').read_text(encoding='utf8'))
    for resource in assets['resources']:
        if digest(B / 'local_ts3_clothing_objects' / resource['file']) != resource['sha256']:
            raise ValueError('Unverified asset ' + resource['file'])
    old = {e[:3]: read_resource(PREVIOUS, e) for e in read_index(PREVIOUS)}
    if len(old) != 1330: raise ValueError('Unexpected previous resource table')
    proof = assets['facing_fix']; replacements = {}
    if {r['label'] for r in proof} != {'FittingBooth', 'FittingBoothModern'}: raise ValueError('Unexpected object changes')
    for record in proof:
        for ext,kind in [('rig',0x8eaf13de),('rslt',0xd3044521)]:
            resource = next(r for r in assets['resources'] if r['file']==record['label']+'.'+ext)
            key=(resource['type'],resource['group'],resource['instance'])
            if key[0]!=kind or key[1]!=0: raise ValueError('Unexpected resource type')
            raw=(B/'local_ts3_clothing_objects'/resource['file']).read_bytes();tag='rig' if ext=='rig' else 'slots'
            if hashlib.sha256(old[key]).hexdigest()!=record[tag+'_previous_sha256'] or hashlib.sha256(raw).hexdigest()!=record[tag+'_sha256']: raise ValueError('Object evidence does not match old and new resources')
            replacements[key]=raw
    script = next(k for k in old if k[0] == 0x073faa07)
    new = dict(old); new[script] = script_resource(dll.read_bytes()); new.update(replacements)
    OUT.mkdir(parents=True, exist_ok=True)
    package = OUT / 'Elanvr_OpenForBusiness_TS3.package'
    write_dbpf(package, [(*k, v) for k, v in new.items()])
    actual = {e[:3]: read_resource(package, e) for e in read_index(package)}
    if actual != new or {k for k in old if actual[k] != old[k]} != {script} | set(replacements):
        raise ValueError('Package changed unrelated resource')
    manifest = dict(version='0.15.5', candidate=True, in_game_tested=False, runtime_pass=False,
        complete_one_to_one=False, sha256=digest(package), assembly_sha256=digest(dll), previous_sha256=SHA,
        previous_user_test='0.15.4 screenshot: Sims face away from fitting booth entrance while animating',
        resources=len(actual), test_suites=len(reports), booth_flow_checks=218, session_checks=87,
        native_source_checks=21, diagnostic_episode_checks=5, category_picker_checks=18, previous_resources_byte_identical=1325,
        changed_sources=sorted(changed), new_sources=[], changed_non_script_resources=4,
        facing_fix=proof, game_controlled=False, saves_changed=False,
        features=['Native routing alias +Z matches original TS2 slot +Y facing',
                  'Both fitting booth rigs and RSLT headings face into the cabin',
                  'Entry points and all original animated source bones preserved',
                  'Front routing corrects old cached outward headings before animation',
                  'Staging uses the same entrance facing basis and diagnostics record headings'],
        limitations=[
                     'Candidate not executed in TS3; native runtime remains to be tested',
                     'Existing clothing-port limits remain'])
    (OUT / 'manifest.json').write_text(json.dumps(manifest, indent=2, ensure_ascii=False), encoding='utf8')
    for name in ('compile_manifest.json', 'verification_stamp.json', 'test_report.json', 'clothing_native_lifecycle_audit.json', 'clothing_objects_audit.json', 'clothing_animation_audit.json'):
        shutil.copyfile(B / 'build' / name, OUT / name)
    shutil.copyfile(B / 'local_ts3_clothing_objects/manifest.json', OUT / 'clothing_object_asset_manifest.json')
    shutil.copyfile(B / 'docs/ROPA_DIAGNOSTICO_0_15_5.md', OUT / 'LEEME.md')
    shutil.copyfile(B / 'docs/ROPA_PROBADORES_0_15_0.md', OUT / 'LIMITES_ROPA.md')
    for name in ('Recoger_diagnostico.cmd', 'Recoger_diagnostico.ps1'):
        content = (PREVIOUS.parent / name).read_text(encoding='utf-8-sig').replace('clothing_0_15_4', 'clothing_0_15_5').replace('0.15.4', '0.15.5')
        (OUT / name).write_text(content, encoding='utf-8-sig' if name.endswith('.ps1') else 'utf8')
    print(json.dumps(manifest, indent=2))

if __name__ == '__main__': main()
