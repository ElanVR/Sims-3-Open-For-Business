"""Package only the receiver routing/category code and three graph entries."""
from pathlib import Path
import hashlib, json, shutil, sys
B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B), str(B / 'tools')]
from package_mod import script_resource, write_dbpf, fnv
from dbpf import read_index, read_resource

PREVIOUS = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.15.3/Elanvr_OpenForBusiness_TS3.package')
SHA = '81d657216e4487c1653a320b8d9395f20421d70cd38010f00799862b04e598fc'
OUT = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.15.4')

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
    if (compile['version'] != '0.15.4.0' or normal(compile['sources']) != sources
        or compile['assembly_sha256'] != digest(dll) or stamp['assembly_sha256'] != digest(dll)
        or normal(stamp['tests']) != tests or stamp['report_sha256'] != digest(B / 'build/test_report.json')
        or len(reports) != 65 or any(r['exit_code'] for r in reports)):
        raise ValueError('Changed or unverified build')
    original = normal(json.loads((PREVIOUS.parent / 'compile_manifest.json').read_text(encoding='utf8'))['sources'])
    allowed = {'src/' + n + '.cs' for n in ['Bootstrap', 'ClothingBoothSocials', 'ClothingDiagnostics', 'ClothingOutfits']}
    changed = {k for k in original if original[k] != sources.get(k)}
    if changed != allowed or sources.keys() != original.keys(): raise ValueError('Unexpected source changes ' + str(changed))
    for file in ('Checkout.cs', 'CheckoutScene.cs', 'CheckoutResult.cs', 'ShoppingBagPosture.cs', 'TradeAnimationSession.cs'):
        if original['src/' + file] != sources['src/' + file]: raise ValueError('Protected source changed ' + file)
    assets = json.loads((B / 'local_ts3_clothing_animations/manifest.json').read_text(encoding='utf8'))
    for resource in assets['resources']:
        if digest(B / 'local_ts3_clothing_animations' / resource['file']) != resource['sha256']:
            raise ValueError('Unverified asset ' + resource['file'])
    old = {e[:3]: read_resource(PREVIOUS, e) for e in read_index(PREVIOUS)}
    if len(old) != 1330: raise ValueError('Unexpected previous resource table')
    proof = assets['entry_route_fix']; replacements = {}
    if {r['name'] for r in proof} != {'ElanvrOFBFittingBoothPair', 'ElanvrOFBFittingBoothPairModern', 'ElanvrOFBClothingStepStoolChild'}: raise ValueError('Unexpected graph changes')
    for record in proof:
        key = (0x02d5df13, 0, fnv(record['name']))
        resource = next(r for r in assets['resources'] if (r['type'], r['group'], r['instance']) == key)
        raw = (B / 'local_ts3_clothing_animations' / resource['file']).read_bytes()
        if hashlib.sha256(old[key]).hexdigest() != record['previous_sha256'] or hashlib.sha256(raw).hexdigest() != record['sha256']: raise ValueError('Graph evidence does not match old and new resources')
        replacements[key] = raw
    script = next(k for k in old if k[0] == 0x073faa07)
    new = dict(old); new[script] = script_resource(dll.read_bytes()); new.update(replacements)
    OUT.mkdir(parents=True, exist_ok=True)
    package = OUT / 'Elanvr_OpenForBusiness_TS3.package'
    write_dbpf(package, [(*k, v) for k, v in new.items()])
    actual = {e[:3]: read_resource(package, e) for e in read_index(package)}
    if actual != new or {k for k in old if actual[k] != old[k]} != {script} | set(replacements):
        raise ValueError('Package changed unrelated resource')
    manifest = dict(version='0.15.4', candidate=True, in_game_tested=False, runtime_pass=False,
        complete_one_to_one=False, sha256=digest(package), assembly_sha256=digest(dll), previous_sha256=SHA,
        previous_user_test='0.15.3: pair FirstIn completes, receiver front route fails; child StepOff rejected; category discarded despite user selection',
        resources=len(actual), test_suites=len(reports), booth_flow_checks=153, session_checks=87,
        native_source_checks=21, diagnostic_episode_checks=5, category_picker_checks=18, previous_resources_byte_identical=1326,
        changed_sources=sorted(changed), new_sources=[], changed_non_script_resources=3,
        entry_route_fix=proof, game_controlled=False, saves_changed=False,
        features=['Receiver executes and acknowledges its own physical route',
                  'Paired animation scene released before any between-phase routing',
                  'Fresh pair graphs can start with the appropriate exit phase',
                  'Fresh child stool graph permits direct StepOff without replaying StepOn',
                  'Stable string category row identities and exact return type/value diagnostics'],
        limitations=['Previous category return type was not logged; compatibility adjustment requires user verification',
                     'Candidate not executed in TS3; native runtime remains to be tested',
                     'Existing clothing-port limits remain'])
    (OUT / 'manifest.json').write_text(json.dumps(manifest, indent=2, ensure_ascii=False), encoding='utf8')
    for name in ('compile_manifest.json', 'verification_stamp.json', 'test_report.json', 'clothing_native_lifecycle_audit.json', 'clothing_objects_audit.json', 'clothing_animation_audit.json'):
        shutil.copyfile(B / 'build' / name, OUT / name)
    shutil.copyfile(B / 'local_ts3_clothing_animations/manifest.json', OUT / 'clothing_asset_manifest.json')
    shutil.copyfile(B / 'research/clothing/diagnostic_20261014_082309_443.json', OUT / 'diagnostico_anterior.json')
    shutil.copyfile(B / 'docs/ROPA_DIAGNOSTICO_0_15_4.md', OUT / 'LEEME.md')
    shutil.copyfile(B / 'docs/ROPA_PROBADORES_0_15_0.md', OUT / 'LIMITES_ROPA.md')
    for name in ('Recoger_diagnostico.cmd', 'Recoger_diagnostico.ps1'):
        content = (PREVIOUS.parent / name).read_text(encoding='utf-8-sig').replace('clothing_0_15_3', 'clothing_0_15_4').replace('0.15.3', '0.15.4')
        (OUT / name).write_text(content, encoding='utf-8-sig' if name.endswith('.ps1') else 'utf8')
    print(json.dumps(manifest, indent=2))

if __name__ == '__main__': main()
