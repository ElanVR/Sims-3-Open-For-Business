from pathlib import Path
import hashlib,json,subprocess,sys
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/hiring_0_23_3');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.23.2')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return{k.replace('\\','/'):v for k,v in d.items()}
def main():
 r=subprocess.run([sys.executable,str(B/'tests/run_hiring_career_tests.py')],capture_output=True,text=True);print(r.stdout,r.stderr);assert not r.returncode
 tests=json.loads((O/'tests.json').read_text(encoding='utf8'));compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));old=json.loads((R/'compile_manifest.json').read_text(encoding='utf8'));sources=norm(compiled['sources']);previous=norm(old['sources'])
 assert compiled['version']=='0.23.3.0'and compiled['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for file,digest in sources.items():assert sha(B/file)==digest
 changed={k for k in previous if sources.get(k)!=previous[k]};assert changed=={'src/Bootstrap.cs','src/BusinessDialog.cs','src/EmployeeRecruitment.cs','src/Market.cs'}and set(sources)==set(previous)
 for file,digest in tests['sources'].items():assert sha(B/file)==digest
 assert tests['market_sha256']==sha(B/'src/Market.cs')and tests['boundary_sha256']==sha(O/'HiringNativeBoundary.cs')
 prior=Path('D:/TS3_Modding_Build/OFB/hiring_0_23_1');assert tests['oracle_sha256']==sha(prior/'badge_oracle.tsv')and tests['layout_sha256']==sha(prior/'ui/Elanvr.OpenForBusiness.Hire.xml')
 for file,digest in tests['api'].items():assert sha(O/'api'/file)==digest
 awning=O/'awning_regression';assert json.loads((awning/'input_tests.json').read_text())['exit_code']==0 and json.loads((awning/'fixed_scenario.json').read_text())['exit_code']==0 and json.loads((awning/'baseline_failure.json').read_text())['exit_code']==1
 regress=json.loads((B/'build/ticket_0_21_2_tests.json').read_text());stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text());assert len(regress)==59 and all(not r['exit_code']for r in regress)
 assert stamp['status']=='PASS'and stamp['assembly_sha256']==compiled['assembly_sha256']and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 asset=dict(version='0.23.3',resources=[],preserved_hiring_layout_sha256=tests['layout_sha256']);(O/'manifest.json').write_text(json.dumps(asset,indent=2),encoding='utf8')
 proof=dict(status='PASS',version='0.23.3',assembly_sha256=compiled['assembly_sha256'],sources=compiled['sources'],tests_sha256=sha(O/'tests.json'),asset_manifest_sha256=sha(O/'manifest.json'),original_badge_cases=2126,regression_suites=59,regression_report_sha256=stamp['report_sha256'],changed_sources=sorted(changed),awning_evidence={p.name:sha(p)for p in awning.glob('*.json')},native_game_executed=False)
 (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2));print('Hiring career/hidden/residence verification PASS; production sample and confirm, original badges and 59 regression suites')
if __name__=='__main__':main()
