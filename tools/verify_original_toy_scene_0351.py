"""Exercise production scene ownership, hand events and native failure cleanup."""

import hashlib
import json
from pathlib import Path
import subprocess

ROOT=Path(__file__).resolve().parents[1]
OUT=Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/tests/original_scene_0351')


def main():
    OUT.mkdir(exist_ok=True)
    source=ROOT/'modules/services/crafting/WorkbenchOriginalToyScene.cs'
    boundary=ROOT/'tests/OriginalToyScene0351Tests.cs'
    compiler='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'

    def execute(implementation,name):
        exe=OUT/(name+'.exe')
        built=subprocess.run([compiler,'/nologo','/out:'+str(exe),str(implementation),str(boundary)],capture_output=True,text=True)
        assert built.returncode==0,built.stdout+built.stderr
        return subprocess.run([str(exe)],capture_output=True,text=True,timeout=20)

    result=execute(source,'Production')
    assert result.returncode==0,result.stdout+result.stderr
    print(result.stdout.strip())
    original=source.read_text(encoding='utf8')
    mutants=[
        ('wrong_screwdriver_hand','Held(tool, true, id == 105)','Held(tool, false, id == 105)'),
        ('bridge_origin_enabled','driver.UseActorBridgeOrigins = false','driver.UseActorBridgeOrigins = true'),
        ('lost_visibility_restore','toy.HiddenForPlay = false; toy.SetHiddenFlags(HiddenFlags.Nothing);','toy.HiddenForPlay = false;'),
        ('native_add_failure_leak','if (!retained && !prop.HasBeenDestroyed) prop.Destroy();','if (false) prop.Destroy();'),
    ]
    rejected=[]
    for name,old,new in mutants:
        assert original.count(old)==1,name
        mutant=OUT/(name+'.cs')
        mutant.write_text(original.replace(old,new),encoding='utf8')
        failure=execute(mutant,name)
        assert failure.returncode!=0 and 'FAIL:' in failure.stdout+failure.stderr,name
        rejected.append(name)
    report=dict(status='PASS',result=result.stdout.strip(),negative_controls=rejected,native_game_executed=False,
        sources={str(path.relative_to(ROOT)):hashlib.sha256(path.read_bytes()).hexdigest() for path in [source,boundary]},
        scope='Production scene helper with simulated native routing, state machines, prop factories and reset events')
    (OUT/'report.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
    print(len(rejected),'negative controls rejected')


if __name__=='__main__':
    main()
