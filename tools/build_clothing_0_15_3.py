"""Package a narrowly checked script + one carry actor definition delta."""
from pathlib import Path
import hashlib, json, shutil, sys
B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B), str(B / 'tools')]
from package_mod import script_resource, write_dbpf, fnv
from dbpf import read_index, read_resource

PREVIOUS = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.15.2/Elanvr_OpenForBusiness_TS3.package')
SHA = '3ad9994a3a027aea7349d13d247dc9d67893b168473009e60d571e4cbb126410'
OUT = Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.15.3')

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
    if (compile['version'] != '0.15.3.0' or normal(compile['sources']) != sources
        or compile['assembly_sha256'] != digest(dll) or stamp['assembly_sha256'] != digest(dll)
        or normal(stamp['tests']) != tests or stamp['report_sha256'] != digest(B / 'build/test_report.json')
        or len(reports) != 64 or any(r['exit_code'] for r in reports)):
        raise ValueError('Changed or unverified build')
    original = normal(json.loads((PREVIOUS.parent / 'compile_manifest.json').read_text(encoding='utf8'))['sources'])
    allowed = {'src/' + n + '.cs' for n in ['Bootstrap', 'ClothingBoothSocials', 'ClothingDiagnostics', 'ClothingInteractions', 'ClothingTryOn', 'ClothingWardrobe']}
    changed = {k for k in original if original[k] != sources.get(k)}
    if changed != allowed or sources.keys() != original.keys(): raise ValueError('Unexpected source changes ' + str(changed))
    for file in ('Checkout.cs', 'CheckoutScene.cs', 'CheckoutResult.cs', 'ShoppingBagPosture.cs', 'TradeAnimationSession.cs'):
        if original['src/' + file] != sources['src/' + file]: raise ValueError('Protected source changed ' + file)
    assets = json.loads((B / 'local_ts3_clothing_animations/manifest.json').read_text(encoding='utf8'))
    for resource in assets['resources']:
        if digest(B / 'local_ts3_clothing_animations' / resource['file']) != resource['sha256']:
            raise ValueError('Unverified asset ' + resource['file'])
    carry_resource = next(r for r in assets['resources'] if r['file'] == 'ClothingParcelCarry.jazz')
    carry = (0x02d5df13, 0, fnv('ElanvrOFBClothingParcelCarry'))
    if carry != (carry_resource['type'], carry_resource['group'], carry_resource['instance']): raise ValueError('Unexpected carry resource key')
    old = {e[:3]: read_resource(PREVIOUS, e) for e in read_index(PREVIOUS)}
    if len(old) != 1330: raise ValueError('Unexpected previous resource table')
    raw = (B / 'local_ts3_clothing_animations/ClothingParcelCarry.jazz').read_bytes()
    proof = assets['carry_actor_fix']
    if (len(raw) != len(old[carry]) or hashlib.sha256(old[carry]).hexdigest() != proof['previous_sha256']
        or sum(a != b for a, b in zip(old[carry], raw)) != 4): raise ValueError('Carry delta exceeds one actor hash')
    script = next(k for k in old if k[0] == 0x073faa07)
    new = dict(old); new[script] = script_resource(dll.read_bytes()); new[carry] = raw
    OUT.mkdir(parents=True, exist_ok=True)
    package = OUT / 'Elanvr_OpenForBusiness_TS3.package'
    write_dbpf(package, [(*k, v) for k, v in new.items()])
    actual = {e[:3]: read_resource(package, e) for e in read_index(package)}
    if actual != new or {k for k in old if actual[k] != old[k]} != {script, carry}:
        raise ValueError('Package changed unrelated resource')
    manifest = dict(version='0.15.3', candidate=True, in_game_tested=False, runtime_pass=False,
        complete_one_to_one=False, sha256=digest(package), assembly_sha256=digest(dll), previous_sha256=SHA,
        previous_user_test='0.15.2: try-on failed at carry; wardrobe and booth romance cancelled',
        resources=len(actual), test_suites=len(reports), booth_flow_checks=136, session_checks=87,
        native_source_checks=18, diagnostic_episode_checks=5, previous_resources_byte_identical=1328,
        changed_sources=sorted(changed), new_sources=[], changed_non_script_resources=1,
        changed_non_script_bytes=4, carry_actor_fix=proof, game_controlled=False, saves_changed=False,
        features=['Carry JAZZ actor matches actual native runtime binding',
                  'Partial carry allocation retained for cancellation cleanup',
                  'Ordinary rack browsing leaves hands free for subsequent purchase',
                  'Failed manual episode survives unrelated NPC trace traffic',
                  'Wardrobe picker and pre-finish romance stages preserved'],
        limitations=['Wardrobe and romance exact cancellation causes not recoverable from the supplied ZIP',
                     'Candidate not executed in TS3; native runtime remains to be tested',
                     'Existing clothing-port limits remain'])
    (OUT / 'manifest.json').write_text(json.dumps(manifest, indent=2, ensure_ascii=False), encoding='utf8')
    for name in ('compile_manifest.json', 'verification_stamp.json', 'test_report.json', 'clothing_native_lifecycle_audit.json', 'clothing_objects_audit.json', 'clothing_animation_audit.json'):
        shutil.copyfile(B / 'build' / name, OUT / name)
    shutil.copyfile(B / 'local_ts3_clothing_animations/manifest.json', OUT / 'clothing_asset_manifest.json')
    shutil.copyfile(B / 'research/clothing/diagnostic_20261014_062617_847.json', OUT / 'diagnostico_anterior.json')
    shutil.copyfile(B / 'docs/ROPA_DIAGNOSTICO_0_15_3.md', OUT / 'LEEME.md')
    shutil.copyfile(B / 'docs/ROPA_PROBADORES_0_15_0.md', OUT / 'LIMITES_ROPA.md')
    for name in ('Recoger_diagnostico.cmd', 'Recoger_diagnostico.ps1'):
        content = (PREVIOUS.parent / name).read_text(encoding='utf-8-sig').replace('clothing_0_15_2', 'clothing_0_15_3').replace('0.15.2', '0.15.3')
        (OUT / name).write_text(content, encoding='utf-8-sig' if name.endswith('.ps1') else 'utf8')
    print(json.dumps(manifest, indent=2))

if __name__ == '__main__': main()
