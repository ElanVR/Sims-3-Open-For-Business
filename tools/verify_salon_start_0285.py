from pathlib import Path
import json,subprocess,sys,re
from prepare_salon_start_0285 import B,O,sha
T=O/'tests';T.mkdir(exist_ok=True)
def run(args):
 r=subprocess.run(list(map(str,args)),cwd=B,capture_output=True,text=True);print(r.stdout,r.stderr);assert r.returncode==0,r.stdout+r.stderr;return r.stdout
def main():
 source=B/'modules/services/logic/SalonAnimation.cs';test=B/'tests/SalonGlobalRequestTests.cs';exe=T/'SalonGlobalRequestTests.exe';csc=Path('C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe')
 run([csc,'/nologo','/out:'+str(exe),source,test]);output=run([exe]);assert '78 salon global-request'in output
 old=O/'baseline/sources/src/SalonAnimation.cs';negative=T/'Previous.exe';run([csc,'/nologo','/out:'+str(negative),old,test]);r=subprocess.run([str(negative)],capture_output=True,text=True);assert r.returncode!=0 and 'Shared salon phase consumed a participant bridge'in r.stdout+r.stderr
 run([sys.executable,B/'tools/verify_salon_runtime_0280.py','--stage',O]);service=json.loads((O/'runtime_tests/runtime_tests.json').read_text(encoding='utf8'));assert service['status']=='PASS'and int(re.search(r'(\d+) salon runtime',service['output'])[1])>=888
 old_chair=O/'baseline/sources/src/SalonChair.cs';negative_chair=T/'PreviousChair.exe';sources=[old_chair if Path(p).name=='SalonChair.cs' else Path(p)for p in service['sources']];run([csc,'/nologo','/out:'+str(negative_chair),*sources]);old_result=subprocess.run([str(negative_chair)],capture_output=True,text=True);assert old_result.returncode!=0 and 'Startup clears orphaned loaded use-list'in old_result.stdout+old_result.stderr
 native=json.loads((O/'native_audit/audit.json').read_text(encoding='utf8'));assert native['status']=='PASS'and '20 native SACS'in native['native_request_output']
 assert sha(Path(native['native_source']))==native['native_source_sha256']
 evidence={p.relative_to(O).as_posix():sha(p)for p in (O/'native_audit').iterdir()if p.suffix in ['.json','.cs','.py']}
 proof=dict(status='PASS',output=output,startup_negative_rejected=True,startup_negative_output=old_result.stdout+old_result.stderr,negative_rejected=True,negative_output=r.stdout+r.stderr,native_audit=evidence,service_report_sha256=sha(O/'runtime_tests/runtime_tests.json'),inputs={str(p):sha(p)for p in [source,test,Path(__file__),B/'tests/SalonRuntimeTests.cs']},native_game_executed=False)
 (O/'start_verification.json').write_text(json.dumps(proof,indent=2),encoding='utf8');print('0.28.5 targeted verification PASS: global phases/exit, old-source rejection, native request replay and read-only diagnostics')
if __name__=='__main__':main()
