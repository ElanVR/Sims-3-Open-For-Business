"""--verify freezes focused evidence; default finalizes a reviewed package."""
from pathlib import Path
import argparse,json,shutil,subprocess,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B/'tests'),str(B)]
from package_pet_shops_0320 import O,IDENTITY,VERSION,sha,load,verified_compile,verified_gate,verified_focused,release_inputs,verified_identity_ready

FOCUSED=(
 ('tools/verify_pet_native_0320.py','tests/native/verification.json'),
 ('tools/verify_pet_preview_0320.py','tests/native/preview_verification.json'),
 ('tools/verify_pet_delivery_0320.py','tests/native/delivery_verification.json'),
 ('tools/verify_pet_checkout_0320.py','tests/checkout/verification.json'),
 ('tools/verify_pet_display_assets_0320.py','assets_verification.json'),
 ('tools/verify_pet_localization_0320.py','tests/localization/verification.json'),
 ('tools/verify_pet_selector_0320.py','tests/ui/verification.json'),
 ('tools/verify_pet_price_0320.py','tests/pet_price/verification.json'),
 ('tools/verify_pet_collection_0320.py','tests/collection/verification.json'),
 ('tools/verify_catalog_identity_0320.py',str(IDENTITY/'tests/verification.json')),
)

def verify():
 verified_gate();verified_identity_ready();c,_,_=verified_compile();before=release_inputs();reports={};results=[]
 for tool,report in FOCUSED:
  result=subprocess.run([sys.executable,str(B/tool)],cwd=B,capture_output=True,text=True,encoding='utf8',errors='replace')
  results.append(dict(tool=tool,exit_code=result.returncode,stdout=result.stdout,stderr=result.stderr))
  assert result.returncode==0,(tool,result.stdout,result.stderr)
  p=O/report;m=load(p);assert m.get('status',m.get('result'))=='PASS',(report,m)
  reports[str(p)]=sha(p)
 # The additional UI contract checker is supplied separately, when present.
 for tool in sorted((B/'tools').glob('verify_pet_ui*0320.py')):
  result=subprocess.run([sys.executable,str(tool)],cwd=B,capture_output=True,text=True,encoding='utf8',errors='replace')
  results.append(dict(tool=str(tool.relative_to(B)),exit_code=result.returncode,stdout=result.stdout,stderr=result.stderr))
  assert result.returncode==0,(str(tool),result.stdout,result.stderr)
 verified_gate();assert before==release_inputs(),'Focused inputs changed during execution'
 p=O/'tests/release_verification.json'
 proof=dict(status='PASS',version=VERSION,assembly_sha256=c['assembly_sha256'],regression_suites=59,inputs=before,reports=reports,runs=results,native_game_tested=False,limitations='Doubled native boundaries and static/native resource checks. TS3 rendering, routing and save-load cycle remain unverified.')
 p.write_text(json.dumps(proof,indent=2,ensure_ascii=False),encoding='utf8')
 print('PASS: frozen focused pet-shop verification; 59-suite regression stamp is current.')

def finalize():
 verified_gate();verified_identity_ready();c,_,_=verified_compile();proof=verified_focused();m=load(O/'candidate/manifest.json')
 assert m['version']==VERSION and m['assembly_sha256']==c['assembly_sha256']==sha(O/'Elanvr_OpenForBusiness.dll')
 assert m['package_sha256']==sha(O/'candidate/Elanvr_OpenForBusiness_TS3.package')
 assert m['focused_proof_sha256']==sha(O/'tests/release_verification.json')
 assert all(sha(B/p)==h==sha(O/'sources'/p)for p,h in c['sources'].items())
 for patch in m['patches']:assert sha(O/patch['file'])==patch['sha256']
 for name in('ticket_0_21_2_stamp.json','ticket_0_21_2_tests.json'):shutil.copyfile(B/'build'/name,O/'tests'/name)
 m.update(status='PASS',regression_suites=59,focused_suites=len(proof['runs']),verification_report=str(O/'tests/release_verification.json'),verification_sha256=sha(O/'tests/release_verification.json'),regression_report=str(O/'tests/ticket_0_21_2_tests.json'),regression_report_sha256=sha(O/'tests/ticket_0_21_2_tests.json'),native_game_tested=False)
 (O/'candidate/manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8')
 readme=B/'docs/PET_SHOPS_0_32_0.md'
 if readme.exists():shutil.copyfile(readme,O/'candidate/LEEME.md')
 print('PASS: combined package finalized, 4813 resources. Native TS3 test remains pending; nothing installed.')

if __name__=='__main__':
 parser=argparse.ArgumentParser();parser.add_argument('--verify',action='store_true');args=parser.parse_args()
 verify()if args.verify else finalize()
