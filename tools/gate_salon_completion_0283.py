import json
from pathlib import Path
from prepare_salon_completion_0283 import B,O,sha

def main():
    compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'))
    old=json.loads((O/'baseline/compile_manifest.json').read_text(encoding='utf8'))
    assert compiled['version']=='0.28.3.0'
    changed={p for p,h in old['sources'].items() if compiled['sources'][p]!=h}
    assert changed=={'src\\Bootstrap.cs','src\\SalonAnimation.cs'},changed
    for p,h in compiled['sources'].items():assert sha(B/p)==h,p
    report=json.loads((O/'tests/animation_runtime_tests.json').read_text(encoding='utf8'))
    assert report['status']=='PASS' and '72 salon animation' in report['output']
    for p,h in report['inputs'].items():assert sha(Path(p))==h,p
    assert json.loads((O/'tests/negative.json').read_text(encoding='utf8'))['rejected']
    import verify_ticket_0_21_2 as regression
    tests=json.loads((B/'build/ticket_0_21_2_tests.json').read_text(encoding='utf8'))
    stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text(encoding='utf8'))
    assert len(tests)==59 and all(t['exit_code']==0 for t in tests)
    assert stamp['inputs']==regression.inputs() and stamp['assembly_sha256']==compiled['assembly_sha256']
    proof=dict(status='PASS',version='0.28.3',sources=compiled['sources'],assembly_sha256=compiled['assembly_sha256'],
        regression_suites=59,regression_report_sha256=sha(B/'build/ticket_0_21_2_tests.json'),
        documentation_sha256=sha(B/'docs/SALON_SALIDA_0_28_3.md'),
        evidence={str(p.relative_to(O)).replace('\\','/'):sha(p) for p in (O/'tests').glob('*.json')},
        tools={p.name:sha(p) for p in (B/'tools').glob('*0283*') if p.is_file()},
        tests={p.name:sha(p) for p in [B/'tests/SalonCompletionTests.cs',B/'tests/SalonAnimationTests.cs',B/'tests/BootstrapTests.cs']},
        native_game_executed=False)
    (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2),encoding='utf8')
    print('0.28.3 gate PASS: shared exit, retained salon history and 59 regression suites; native validation pending.')
if __name__=='__main__':main()
