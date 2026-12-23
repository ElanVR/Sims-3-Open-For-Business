"""Script-only candidate: preserve every approved resource from installed 0.11.5."""
import argparse, hashlib, json, shutil, struct, sys
from pathlib import Path

BASE = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(BASE))
from package_mod import script_resource, write_dbpf
from dbpf import read_index, read_resource

BASELINE_SHA = 'ba2f6d89964165c1d46732721ed2d3bed862a0405eeb7bc28581c17b4b92015d'
def digest(path): return hashlib.sha256(path.read_bytes()).hexdigest()

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--input', type=Path, default=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.11.5/Elanvr_OpenForBusiness_TS3.package'))
    parser.add_argument('--out', type=Path, default=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.11.6'))
    args = parser.parse_args()
    if digest(args.input) != BASELINE_SHA: raise ValueError('Expected the installed regular 0.11.5 package')
    compile_stamp = json.loads((BASE/'build/compile_manifest.json').read_text())
    tests_stamp = json.loads((BASE/'build/verification_stamp.json').read_text())
    dll = BASE/'build/Elanvr_OpenForBusiness.dll'
    if compile_stamp['version'] != '0.11.6.0' or compile_stamp['assembly_sha256'] != digest(dll) or tests_stamp['assembly_sha256'] != digest(dll): raise ValueError('Wrong or untested compiled assembly')
    sources = {str(p.relative_to(BASE)): digest(p) for p in sorted((BASE/'src').glob('*.cs'))}
    tests = {str(p.relative_to(BASE)): digest(p) for p in sorted((BASE/'tests').glob('*')) if p.suffix in ('.cs','.py','.tsv')}
    if sources != compile_stamp['sources'] or tests != tests_stamp['tests'] or digest(BASE/'build/test_report.json') != tests_stamp['report_sha256']: raise ValueError('Source or verification changed after build')
    reports = json.loads((BASE/'build/test_report.json').read_text())
    if any(r['exit_code'] for r in reports): raise ValueError('A verification failed')
    old = {(e[0],e[1],e[2]): read_resource(args.input,e) for e in read_index(args.input)}
    if sum(t==0x073faa07 for t,g,i in old) != 1: raise ValueError('Expected one script resource')
    resources = [(t,g,i,script_resource(dll.read_bytes()) if t==0x073faa07 else b) for (t,g,i),b in old.items()]
    args.out.mkdir(parents=True, exist_ok=True)
    package = args.out/'Elanvr_OpenForBusiness_TS3.package'
    write_dbpf(package,resources)
    new = {(e[0],e[1],e[2]): read_resource(package,e) for e in read_index(package)}
    if set(new)!=set(old) or any(new[k]!=old[k] for k in old if k[0]!=0x073faa07): raise ValueError('An approved object/clip/UI asset changed')
    payload = next(v for k,v in new.items() if k[0]==0x073faa07)
    blocks = struct.unpack_from('<H',payload,69)[0]; offset=71+blocks*8
    binary = dll.read_bytes()
    if payload[offset:offset+len(binary)]!=binary or any(payload[offset+len(binary):]): raise ValueError('Packaged script differs from tested binary')
    unchanged=sum(k[0]!=0x073faa07 for k in old)
    if unchanged!=433: raise ValueError('Unexpected asset baseline')
    manifest=dict(version='0.11.6',candidate=True,package=package.name,sha256=digest(package),assembly_sha256=digest(dll),baseline_sha256=BASELINE_SHA,approved_resources_unchanged=unchanged,automatic_fixture_driver=False,automatic_exit=False,in_game_tested=False,runtime_pass=False,
      changes=['Restore the 0.9.6 and native BuyWithRegister same-class master/receiver protocol, inverse factory, native cashier route, Routed wait and native finishing handshake','Use the master interaction to acquire one native driver for both Sims, register and cash props','Await native finite animation requests in AnimateJoinSims order without independent item or cash timers','Treat original TS2 cash visibility events as presentation and diagnostic evidence, not transaction authorization','Preparent hidden cash to the correct hand before graph actor binding; show/hide callbacks retain that parenting','Dispose the graph and cash props before the existing validated merchandise/funds transaction and bag release','Preserve cancellation checks, original basket identity, receipt idempotency, reserved nonhousehold cashier and existing inventory diagnostics'],
      limitation='Native source audits and simulated production tests pass. No TS3 runtime or rendering test has run. The observed 0.9.6 to 0.10.0 source differences do not establish a unique cause for every historical refusal or native crash. This is a candidate for runtime validation.',
      commands=['ofbtest start 3','ofbtest status','ofbtest dump','ofbtest stop','ofbtest help'],test_suites=len(reports))
    (args.out/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
    for name in ('compile_manifest.json','verification_stamp.json','test_report.json','checkout_rebuild_report.json'):
        shutil.copyfile(BASE/'build'/name,args.out/name)
    shutil.copyfile(BASE/'docs/DIAGNOSTICO_PAGO_0_11_6.md',args.out/'LEEME_DIAGNOSTICO.md')
    shutil.copyfile(BASE/'docs/PAGO_0_11_6_PROTOCOLO_NATIVO.md',args.out/'CAMBIOS_PAGO.md')
    for name in ('Recoger_diagnostico.cmd','Recoger_diagnostico.ps1'):
        shutil.copyfile(BASE/'diagnostics'/name,args.out/name)
    print(json.dumps(manifest,indent=2))

if __name__=='__main__': main()
