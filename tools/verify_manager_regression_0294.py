"""Run the real manager coordinator against explicit worker, stock and native boundaries."""
from pathlib import Path
import argparse
import hashlib
import json
import subprocess

B = Path(__file__).resolve().parents[1]
CSC = 'C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--stage', type=Path, default=Path('D:/TS3_Modding_Build/OFB/staff_0_29_3'))
    args = parser.parse_args()
    out = args.stage / 'manager_restock_tests'
    out.mkdir(parents=True, exist_ok=True)
    helper = B / 'modules/shared/employees/BusinessManagers.cs'
    model = B / 'modules/core/business/BusinessModel.cs'
    boundary = B / 'tests/ManagerRuntimeBoundary.cs'
    tests = B / 'tests/ManagerRestockTests0293.cs'
    baseline = Path('D:/TS3_Modding_Build/OFB/staff_0_29_3/baseline/sources/src/BusinessManagers.cs')
    native_audit = Path('D:/TS3_Modding_Build/OFB/manager_0_29_0/research/original_manager_audit.json')
    text = helper.read_text(encoding='utf-8-sig')

    def run(name, source):
        folder = out / name
        folder.mkdir(exist_ok=True)
        actual = folder / helper.name
        actual.write_text(source, encoding='utf8')
        exe = folder / (name + '.exe')
        compiled = subprocess.run([CSC, '/nologo', '/out:' + str(exe)] + [str(p) for p in (actual, model, boundary, tests)], capture_output=True, text=True)
        assert compiled.returncode == 0, name + '\n' + compiled.stdout + compiled.stderr
        return subprocess.run([str(exe)], capture_output=True, text=True)

    result = run('current', text)
    assert result.returncode == 0, result.stdout + result.stderr
    print(result.stdout.strip())
    previous = run('baseline_0292', baseline.read_text(encoding='utf-8-sig'))
    assert previous.returncode != 0, '0.29.2 unexpectedly passed the new cashier-role regression'
    negatives = []
    for name, before, after in [
        ('cashier_guard_removed', 'if(!e.Unassigned&&!IsManager(e)&&e.Job==StaffJob.Cashier&&need.Job!=StaffJob.Cashier)continue;', ''),
        ('manager_locked_in_till', '&&!IsManager(e)&&e.Job==StaffJob.Cashier', '&&e.Job==StaffJob.Cashier'),
        ('busy_sales_ignored', '(!StandingDuty(sim)&&!SalesHandoff(e,sim))', '!StandingDuty(sim)'),
        ('social_canceled_on_handoff', 'if(!deferred)session.ReleaseEmployee(best.SimId);', 'session.ReleaseEmployee(best.SimId);'),
        ('future_needs_ignored', 'if(EmployeeNeeds.MustStopForJob(sim,b,e,now,need.Job))', 'if(false)'),
        ('existing_cover_ignored', 'if(covered!=null){used.Add(covered.SimId);', 'if(false){used.Add(covered.SimId);'),
        ('scan_interval_removed', 'now-b.LastManagerScan<ManagerRules.ScanMinutes', 'false'),
    ]:
        assert before in text, name + ' anchor missing'
        mutation = run(name, text.replace(before, after))
        assert mutation.returncode != 0, 'Negative control passed: ' + name
        negatives.append({'name': name, 'rejected': True, 'output': mutation.stdout + mutation.stderr})
        print('Rejected', name)
    inputs = (helper, model, boundary, tests, baseline, native_audit, Path(__file__))
    report = {
        'status': 'PASS', 'version': '0.29.4',
        'current_output': result.stdout + result.stderr,
        'baseline_0292': {'reproduced': True, 'output': previous.stdout + previous.stderr},
        'negative_controls': negatives,
        'inputs': {str(p): sha(p) for p in inputs},
        'native_game_executed': False,
        'scope': 'BusinessManagers.cs and BusinessModel.cs compiled unchanged without GAME. Explicit native/session boundary supplies available Sims, queues, motives, stock and world identity. It proves scheduling, fixed cashier duty, deferred sales handoff, prospective need rejection and unchanged scan priorities. It does not run native conversation completion, restock animation or the real EmployeeNeeds calculation; the latter has its own focused verifier.'
    }
    (args.stage / 'manager_restock_verification.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf8')


if __name__ == '__main__':
    main()
