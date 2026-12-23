"""Evaluate proposed duty against real EmployeeNeeds without mutating persisted staff."""
import argparse, hashlib, json, subprocess
from pathlib import Path
B=Path(__file__).resolve().parents[1]
CSC=Path('C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe')
def main():
    p=argparse.ArgumentParser();p.add_argument('--stage',type=Path,default=Path('D:/TS3_Modding_Build/OFB/staff_0_29_3'));a=p.parse_args();out=a.stage/'staff_needs_tests';out.mkdir(parents=True,exist_ok=True)
    source=B/'modules/shared/employees/EmployeeNeeds.cs';model=B/'modules/core/business/BusinessModel.cs';rules=B/'modules/shared/employees/EmployeeNeedsRules.cs';boundary=B/'tests/StaffNeedsBoundary0293.cs';tests=B/'tests/StaffNeedsTests0293.cs';raw=source.read_text(encoding='utf8')
    def run(name,text):
        folder=out/name;folder.mkdir(exist_ok=True);local=folder/'EmployeeNeeds.cs';local.write_text(text,encoding='utf8');exe=folder/'test.exe'
        c=subprocess.run([str(CSC),'/nologo','/out:'+str(exe)]+[str(f) for f in (local,model,rules,boundary,tests)],capture_output=True,text=True)
        assert c.returncode==0,c.stdout+c.stderr
        return subprocess.run([str(exe)],capture_output=True,text=True)
    r=run('current',raw);assert r.returncode==0,r.stdout+r.stderr;print(r.stdout.strip())
    negatives=[]
    for name,before,after in [('proposed_reads_old_badge','JobBadge(e,job),OwnerPresent','JobBadge(e),OwnerPresent'),('proposed_mutates_job','{return MustStopWithJob(sim,b,e,Math.Max(0,e.WorkPressureUntil-now),job);}','{e.Job=job;return MustStopWithJob(sim,b,e,Math.Max(0,e.WorkPressureUntil-now),job);}'),('proposed_erases_pressure','Math.Max(0,e.WorkPressureUntil-now),job','0,job')]:
        assert before in raw,name
        n=run(name,raw.replace(before,after));assert n.returncode!=0,'Mutation survived '+name;negatives.append({'name':name,'rejected':True,'output':n.stdout+n.stderr});print('Rejected '+name)
    report={'status':'PASS','version':'0.29.3','checks':int(r.stdout.split()[0]),'output':r.stdout,'negative_controls':negatives,'inputs':{str(f):hashlib.sha256(f.read_bytes()).hexdigest() for f in (source,model,rules,boundary,tests,Path(__file__))},'native_game_executed':False,'scope':'Real complete EmployeeNeeds.cs plus model/rules; native motives, wage/owner/world queries replaced by explicit doubles. Persistence immutability compares serialized StaffData before/after read-only evaluation.'}
    path=a.stage/'staff_needs_verification.json';path.write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8');print(path)
if __name__=='__main__':main()
