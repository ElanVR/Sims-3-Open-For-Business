from pathlib import Path
import hashlib,json,subprocess,sys
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/badge_effects_0_24_0');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.23.3')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return{k.replace('\\','/'):v for k,v in d.items()}
def main():
 for name in ['run_badge_effects_tests.py','run_badge_service_runtime_tests.py']:
  r=subprocess.run([sys.executable,str(B/'tests'/name)],capture_output=True,text=True);print(r.stdout,r.stderr);assert not r.returncode
 compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));old=json.loads((R/'compile_manifest.json').read_text(encoding='utf8'));sources=norm(compiled['sources']);previous=norm(old['sources'])
 assert compiled['version']=='0.24.0.0'and compiled['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for file,digest in sources.items():assert sha(B/file)==digest
 changed={k for k in previous if sources.get(k)!=previous[k]};added=set(sources)-set(previous)
 assert changed=={'src/Bootstrap.cs','src/Checkout.cs','src/CheckoutScene.cs','src/CheckoutDiagnostics.cs','src/Interactions.cs','src/TradeAnimationSession.cs','src/ClothingInteractions.cs','src/CustomerSalesRules.cs','src/BusinessSession.cs'}and added=={'src/BadgeServiceRules.cs'}
 tests=json.loads((O/'tests.json').read_text(encoding='utf8'));runtime=json.loads((O/'runtime_tests.json').read_text(encoding='utf8'));assert tests['status']==runtime['status']=='PASS'
 for file,digest in tests['sources'].items():assert sha(B/file)==digest
 for file,digest in runtime['sources'].items():assert sha(B/('tests'if file.endswith('Tests.cs')or file=='run_tests.py'else'src')/file)==digest
 assert tests['asset_manifest_sha256']==sha(O/'manifest.json')and tests['oracle_sha256']==sha(O/'oracle.tsv')
 manifest=json.loads((O/'manifest.json').read_text());assert len(manifest['resources'])==15
 for row in manifest['resources']:assert sha(O/row['file'])==row['sha256']
 awning=O/'awning_regression';assert json.loads((awning/'input_tests.json').read_text())['exit_code']==0 and json.loads((awning/'fixed_scenario.json').read_text())['exit_code']==0 and json.loads((awning/'baseline_failure.json').read_text())['exit_code']==1
 regress=json.loads((B/'build/ticket_0_21_2_tests.json').read_text());stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text());assert len(regress)==59 and all(not r['exit_code']for r in regress)
 assert stamp['status']=='PASS'and stamp['assembly_sha256']==compiled['assembly_sha256']and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 proof=dict(status='PASS',version='0.24.0',assembly_sha256=compiled['assembly_sha256'],sources=compiled['sources'],tests_sha256=sha(O/'tests.json'),runtime_tests_sha256=sha(O/'runtime_tests.json'),asset_manifest_sha256=sha(O/'manifest.json'),original_service_cases=tests['oracle_cases'],regression_suites=59,regression_report_sha256=stamp['report_sha256'],changed_sources=sorted(changed),added_sources=sorted(added),original_evidence={p.name:sha(p)for p in(O/'original').glob('*')if p.is_file()},awning_evidence={p.name:sha(p)for p in awning.glob('*.json')},native_game_executed=False)
 (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2));print('Original badge service effects and 59-suite regression gate PASS')
if __name__=='__main__':main()
