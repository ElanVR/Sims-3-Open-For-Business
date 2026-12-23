"""Production salon dispatcher regression and frozen-baseline negative controls."""
from pathlib import Path
import argparse
import hashlib
import json
import subprocess
import sys

B=Path(__file__).resolve().parents[1]

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--stage',type=Path,default=Path('D:/TS3_Modding_Build/OFB/salon_alignment_0_28_2'))
    args=parser.parse_args();stage=args.stage
    subprocess.run([sys.executable,str(B/'tools/verify_salon_runtime_0280.py'),'--stage',str(stage)],cwd=B,check=True)
    runtime=json.loads((stage/'runtime_tests/runtime_tests.json').read_text(encoding='utf8'))
    assert runtime['status']=='PASS'
    production=B/'modules/services/logic/SalonService.cs'
    current=production.read_text(encoding='utf8')
    baseline=stage/'baseline/sources/src/SalonService.cs'
    automatic_guard='   if((visit.CompletedActivities&CustomerActivity.Styling)!=0){Waiting.Remove(visit);return false;}\n'
    shutdown_guard='else if(Bootstrap.Ready&&Generation==Bootstrap.Generation&&!ModRemoval.InProgress)'
    assert automatic_guard in current and shutdown_guard in current
    controls=[('baseline_0281',baseline.read_text(encoding='utf8'),'Interrupted attempt leaves styling'),
              ('without_automatic_guard',current.replace(automatic_guard,''),'Maintenance must not restart failed appointment'),
              ('without_shutdown_guard',current.replace(shutdown_guard,'else if(true)'),'Shutdown does not consume interrupted service attempt')]
    reports=[];folder=stage/'repeat_negative_controls';folder.mkdir(parents=True,exist_ok=True)
    for name,text,expected in controls:
        source=folder/(name+'.cs');source.write_text(text,encoding='utf8')
        sources=[Path(p)for p in runtime['sources']]
        sources=[source if p==production else p for p in sources]
        exe=folder/(name+'.exe')
        compile_result=subprocess.run([r'C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),*map(str,sources)],capture_output=True,text=True)
        assert compile_result.returncode==0,compile_result.stdout+compile_result.stderr
        result=subprocess.run([str(exe)],capture_output=True,text=True)
        output=result.stdout+result.stderr
        assert result.returncode!=0 and expected in output,(name,result.returncode,output)
        reports.append(dict(name=name,status='REJECTED_AS_EXPECTED',exit_code=result.returncode,expected_failure=expected,output=output,source_sha256=sha(source)))
    # The real mixed dispatcher must release an exhausted salon-only NPC visit
    # without turning its receipt into a paid transaction or sending players home.
    subprocess.run([sys.executable,str(B/'tests/run_mixed_business_tests.py')],cwd=B,check=True)
    mixed_report_path=B/'build/mixed_business_runtime_tests.json'
    mixed=json.loads(mixed_report_path.read_text(encoding='utf8'))
    assert mixed['exit_code']==0
    mixed_checks=int(mixed['output'].split('runtime: ')[1].split(' checks')[0])
    assert mixed_checks>=80
    (stage/'mixed_runtime_tests.json').write_text(json.dumps(mixed,indent=2),encoding='utf8')
    mixed_baseline=stage/'baseline/sources/src/MixedBusiness.cs'
    mixed_sources=[B/'tests/MixedBusinessRuntimeTests.cs',B/'build/MixedBusinessProductionHost.cs',mixed_baseline,B/'src/MixedBusinessRules.cs',B/'src/Transaction.cs']
    exe=folder/'baseline_mixed_idle_0281.exe'
    compile_result=subprocess.run([r'C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),*map(str,mixed_sources)],capture_output=True,text=True)
    assert compile_result.returncode==0,compile_result.stdout+compile_result.stderr
    result=subprocess.run([str(exe)],capture_output=True,text=True)
    expected='Exhausted salon-only NPC leaves through normal removal immediately'
    output=result.stdout+result.stderr
    assert result.returncode!=0 and expected in output,(result.returncode,output)
    reports.append(dict(name='baseline_mixed_idle_0281',status='REJECTED_AS_EXPECTED',exit_code=result.returncode,expected_failure=expected,output=output,source_sha256=sha(mixed_baseline)))
    report=dict(status='PASS',native_game_executed=False,
                limitations='Native actor queues and rendering are explicit doubles. The tests prove managed retry dispatch, receipts and terminal visit selection; they do not identify the initial failure in the unretained live salon logs.',
                runtime_checks=int(runtime['output'].split(' salon runtime checks')[0].strip()),
                runtime_report_sha256=sha(stage/'runtime_tests/runtime_tests.json'),mixed_runtime_checks=mixed_checks,mixed_runtime_report_sha256=sha(stage/'mixed_runtime_tests.json'),
                baseline_service_sha256=sha(baseline),production_service_sha256=sha(production),
                negative_controls=reports,inputs={str(p):sha(p)for p in [production,B/'modules/core/business/MixedBusiness.cs',B/'modules/core/business/BusinessSession.cs',B/'tests/SalonRuntimeBoundary.cs',B/'tests/SalonRuntimeTests.cs',B/'tests/MixedBusinessRuntimeTests.cs',B/'tests/run_mixed_business_tests.py',B/'build/MixedBusinessProductionHost.cs',B/'tools/verify_salon_runtime_0280.py',Path(__file__)]})
    (stage/'salon_retry_verification.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print('SALON RETRY 0.28.2 PASS:',report['runtime_checks'],'runtime checks;',mixed_checks,'mixed dispatcher checks; 4 negative controls rejected; native renderer not executed')

if __name__=='__main__':main()
