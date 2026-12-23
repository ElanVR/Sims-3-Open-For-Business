"""Existing production checkout/restock suites, including badge service timing."""
from pathlib import Path
import sys,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tests'),str(B/'tools'),str(B)]
O=Path('D:/TS3_Modding_Build/OFB/badge_effects_0_24_0')
def main():
 source=(B/'tests/run_tests.py').read_text(encoding='utf8');start=source.index('for name,models in cases:');end=source.index("p=subprocess.run([sys.executable,str(BASE/'tests/verify_native_sacs_request_contract.py')]")
 sys.argv=['run_tests.py'];env={'__file__':str(B/'tests/run_tests.py'),'__name__':'badge_service_runtime_checks'};exec(source[:start],env);env['cases']=[c for c in env['cases']if c[0]in ['CheckoutRebuildTests','SoloTradeAnimationTests']];exec(source[start:end],env)
 assert len(env['reports'])==2 and all(r['exit_code']==0 for r in env['reports'])
 report=dict(status='PASS',suites=env['reports'],native_game_executed=False,sources={p.name:hashlib.sha256(p.read_bytes()).hexdigest()for p in [B/'tests/CheckoutRebuildTests.cs',B/'tests/SoloTradeAnimationTests.cs',B/'tests/run_tests.py',B/'src/Checkout.cs',B/'src/CheckoutScene.cs',B/'src/TradeAnimationSession.cs',B/'src/BadgeServiceRules.cs']})
 (O/'runtime_tests.json').write_text(json.dumps(report,indent=2),encoding='utf8')
if __name__=='__main__':main()
