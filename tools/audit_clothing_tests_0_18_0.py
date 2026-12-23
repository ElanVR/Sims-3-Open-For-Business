"""Existing focused regressions for a read-only clothing audit; no TS3 control."""
from pathlib import Path
import sys,json,subprocess,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tests'),str(B/'tools'),str(B)]
cases={'ClothingRulesTests','ClothingRomanceRulesTests','ClothingRuntimeTests','RetailFlowTests','CheckoutRebuildTests'}
text=(B/'tests/run_tests.py').read_text(encoding='utf8');start=text.index('for name,models in cases:');end=text.index("p=subprocess.run([sys.executable,str(BASE/'tests/verify_native_sacs_request_contract.py')]")
env={'__file__':str(B/'tests/run_tests.py'),'__name__':'clothing_functional_audit'};exec(text[:start],env);env['cases']=[c for c in env['cases']if c[0]in cases];assert {c[0]for c in env['cases']}==cases
exec(text[start:end],env);reports=env['reports']
for label,file in [('ClothingBoothFlowTests','run_clothing_booth_tests.py'),('ClothingCategoryPickerTests','run_clothing_category_picker_tests.py'),('ClothingDiagnosticEpisodeTests','run_clothing_diagnostic_episode_tests.py'),('ClothingNativeLifecycleAudit','verify_clothing_native_lifecycle.py')]:
 p=subprocess.run([sys.executable,str(B/'tests'/file)],capture_output=True,text=True);row={'name':label,'exit_code':p.returncode,'output':p.stdout,'stderr':p.stderr};reports.append(row);print(label,p.returncode,p.stdout,p.stderr,flush=True)
result={'status':'PASS'if all(r['exit_code']==0 for r in reports)else'FAIL','suites':reports,'native_game_executed':False,'scope':'Existing method-level and native-boundary regressions; not all original TS2 branches and not rendering/concurrent native execution','sources':{p.relative_to(B).as_posix():hashlib.sha256(p.read_bytes()).hexdigest()for p in sorted((B/'src').glob('*.cs'))}}
(B/'research/clothing/audit_0_18_0_tests.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8');sys.exit(result['status']!='PASS')
