"""Replay actual consideration ownership/timing and UI guard at native boundaries."""
import argparse
import json
import re
import subprocess
from pathlib import Path
from prepare_retail_consideration_0301 import B, O, VERSION, sha

CSC = Path('C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe')
HELPER = B / 'modules/shared/customers/RetailConsideration.cs'
INDICATORS = B / 'ui/purchase_interest/scripts/CustomerIndicators.cs'
BOUNDARY = B / 'tests/RetailConsiderationBoundary0301.cs'
TESTS = B / 'tests/RetailConsiderationTests0301.cs'
RULES = B / 'modules/shared/customers/CustomerRules.cs'
TUNING = B / 'modules/shared/customers/OriginalCustomerTuning.cs'


def run(stage, name, helper, indicators, *args):
    target = stage / 'consideration_tests' / name
    target.mkdir(parents=True, exist_ok=True)
    helper_path, indicator_path = target / 'RetailConsideration.cs', target / 'CustomerIndicators.cs'
    helper_path.write_text(helper, encoding='utf8')
    indicator_path.write_text(indicators, encoding='utf8')
    exe = target / 'Tests.exe'
    command = [str(CSC), '/nologo', '/out:' + str(exe)] + [str(p) for p in
               [helper_path, indicator_path, BOUNDARY, TESTS, RULES, TUNING]]
    compiled = subprocess.run(command, capture_output=True, text=True)
    assert compiled.returncode == 0, compiled.stdout + compiled.stderr
    return subprocess.run([str(exe), *args], capture_output=True, text=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--stage', type=Path, default=O)
    args = parser.parse_args()
    helper, indicators = HELPER.read_text(encoding='utf8'), INDICATORS.read_text(encoding='utf8')
    result = run(args.stage, 'production', helper, indicators)
    assert result.returncode == 0, result.stdout + result.stderr
    match = re.search(r'(\d+) checks in (\d+) cases; failures=0', result.stdout)
    assert match, result.stdout
    # Replay the actual installed 0.30.0 guard, not a hand-written approximation:
    # it permits selected stock + nonnegative persisted interest during any task.
    baseline = O / 'baseline/sources/src/CustomerIndicators.cs'
    legacy = run(args.stage, 'installed_0300_guard', helper, baseline.read_text(encoding='utf8'), '--guard-replay')
    assert legacy.returncode != 0, 'Installed guard did not reproduce stale meter regression'
    # Independent control: removal of owner check must be caught in the actual
    # helper while leaving the production indicator guard intact.
    old = 'if(context!=owner&&!(context is BuyDisplayCar&&owner is Browse&&context.Target==stock.Display))return false;'
    assert helper.count(old) == 1, 'Owner boundary changed; update reviewed mutation'
    weakened = helper.replace(old, '', 1)
    wrong_owner = run(args.stage, 'missing_owner_guard', weakened, indicators)
    assert wrong_owner.returncode != 0, 'Missing begin ownership guard escaped tests'
    inputs = {str(path): sha(path) for path in [HELPER, INDICATORS, BOUNDARY, TESTS, RULES, TUNING, baseline, Path(__file__)]}
    report = dict(status='PASS', version=VERSION, checks=int(match.group(1)), cases=int(match.group(2)),
                  output=result.stdout, inputs=inputs,
                  negative_controls=[dict(name='installed_0300_selected_stock_guard', rejected=True,
                    output=legacy.stdout + legacy.stderr), dict(name='removed_current_owner_guard', rejected=True,
                    output=wrong_owner.stdout + wrong_owner.stderr)],
                  actual_sources=['RetailConsideration.cs', 'CustomerIndicators.cs', 'CustomerRules.cs', 'OriginalCustomerTuning.cs'],
                  native_game_executed=False,
                  limits='Native queue/meter/motive collaborators are explicit doubles. Actual owner, timer, continuation and UI guard logic runs; no drawing or native autonomy claim.')
    args.stage.mkdir(parents=True, exist_ok=True)
    (args.stage / 'retail_consideration_verification.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf8')
    print(result.stdout)


if __name__ == '__main__':
    main()
