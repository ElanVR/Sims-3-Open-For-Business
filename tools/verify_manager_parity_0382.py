"""0.38.2 manager parity: run the real coordinator against explicit order/stand doubles.

BusinessManagers.cs and BusinessModel.cs are compiled unchanged without GAME, with
MANAGER_ORDERS_DOUBLE so tests/ManagerParityBoundary0382.cs supplies the Assign Job
social and the lemonade stand. Negative controls prove each TS2 rule is load-bearing.
"""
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
    parser.add_argument('--stage', type=Path, default=Path('D:/TS3_Modding_Build/OFB/manager_parity_0_38_2'))
    args = parser.parse_args()
    out = args.stage / 'parity_tests'
    out.mkdir(parents=True, exist_ok=True)
    helper = B / 'modules/shared/employees/BusinessManagers.cs'
    model = B / 'modules/core/business/BusinessModel.cs'
    boundary = B / 'tests/ManagerParityBoundary0382.cs'
    tests = B / 'tests/ManagerParityTests0382.cs'
    audit = Path('D:/TS3_Modding_Build/OFB/manager_0_29_0/research/original_manager_audit.json')
    text = helper.read_text(encoding='utf-8-sig')
    rules = model.read_text(encoding='utf-8-sig')

    def run(name, source, model_source=None):
        folder = out / name
        folder.mkdir(exist_ok=True)
        actual = folder / helper.name
        actual.write_text(source, encoding='utf8')
        model_file = model
        if model_source is not None:
            model_file = folder / model.name
            model_file.write_text(model_source, encoding='utf8')
        exe = folder / (name + '.exe')
        compiled = subprocess.run([CSC, '/nologo', '/define:MANAGER_ORDERS_DOUBLE', '/out:' + str(exe)] + [str(p) for p in (actual, model_file, boundary, tests)], capture_output=True, text=True)
        assert compiled.returncode == 0, name + '\n' + compiled.stdout + compiled.stderr
        return subprocess.run([str(exe)], capture_output=True, text=True)

    result = run('current', text)
    assert result.returncode == 0, result.stdout + result.stderr
    print(result.stdout.strip())
    negatives = []
    for name, before, after, target in [
        ('all_orders_in_one_pass', 'idle.Remove(manager);Order(', 'Order(', 'helper'),
        ('cashier_guard_restored', '                StaffJob proposed=need.Lemonade?e.Job:need.Job;', '                if(!e.Unassigned&&!IsManager(e)&&e.Job==StaffJob.Cashier&&need.Job!=StaffJob.Cashier)continue;\n                StaffJob proposed=need.Lemonade?e.Job:need.Job;', 'helper'),
        ('silent_assignment', 'object order=ManagerOrders.Queue(boss,chosen,need.Job);', 'object order=null;', 'helper'),
        ('no_fallback', 'if(waiting)ManagerOrders.Cancel(manager,p.Order);Pending.RemoveAt(i);\n                // Someone', 'continue;\n                // Someone', 'helper'),
        ('scene_cut', 'if(waiting&&(now<p.Deadline||ManagerOrders.Running(manager,p.Order)))continue;\n                if(Reserved', 'if(waiting&&now<p.Deadline)continue;\n                if(Reserved', 'helper'),
        ('owner_order_overwritten', 'if(worker.Job!=p.Previous||worker.Unassigned!=p.PreviousUnassigned)continue;', '', 'helper'),
        ('crafter_locked', 'private static bool Handoff(StaffData e,Sim sim){return SalesHandoff(e,sim)||CraftHandoff(e,sim);}', 'private static bool Handoff(StaffData e,Sim sim){return SalesHandoff(e,sim);}', 'helper'),
        ('lemonade_ignored', 'if(lemonade>0)needs.Add(', 'if(false)needs.Add(', 'helper'),
        ('second_manager_idle', 'List<StaffData> idle=new List<StaffData>(managers);', 'List<StaffData> idle=new List<StaffData>(managers.GetRange(0,1));', 'helper'),
        ('cover_blocks_urgent', '                StaffData covered=Covering(session,need,used);', '                foreach(Need other in needs){StaffData c=Covering(session,other,used);if(c!=null&&other!=need)used.Add(c.SimId);}\n                StaffData covered=Covering(session,need,used);', 'helper'),
        ('call_from_shop', 'return HasAssignedManager(b)&&CheckInDue(b)&&!OwnerPresent(b);', 'return HasAssignedManager(b)&&CheckInDue(b);', 'helper'),
        ('craft_rule_flat', 'return inventory<=2?3:inventory<soldOut?2:inventory<=10?1:0;', 'return 1;', 'model'),
        ('lemonade_rule_flat', 'return stands<=0?0:averageHunger<=50?3:averageHunger<=75?2:1;', 'return stands<=0?0:1;', 'model'),
    ]:
        source = text if target == 'helper' else rules
        assert source.count(before) == 1, name + ' anchor missing'
        mutated = source.replace(before, after)
        mutation = run(name, mutated if target == 'helper' else text, None if target == 'helper' else mutated)
        assert mutation.returncode != 0, 'Negative control passed: ' + name
        negatives.append({'name': name, 'rejected': True, 'output': (mutation.stdout + mutation.stderr)[-600:]})
        print('Rejected', name)
    inputs = (helper, model, boundary, tests, audit, Path(__file__))
    report = {
        'status': 'PASS', 'version': '0.38.2',
        'current_output': result.stdout + result.stderr,
        'negative_controls': negatives,
        'inputs': {str(p): sha(p) for p in inputs},
        'native_game_executed': False,
        'scope': 'BusinessManagers.cs and BusinessModel.cs compiled unchanged without GAME (MANAGER_ORDERS_DOUBLE). Doubles supply the Assign Job social queue, scene completion/stall and the lemonade stand. Native routing, the OrderAccept animation, the bench loop exit and the stand interaction require TS3.',
    }
    (args.stage / 'manager_parity_verification.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf8')
    print('manager parity PASS;', len(negatives), 'negative controls rejected')


if __name__ == '__main__':
    main()
