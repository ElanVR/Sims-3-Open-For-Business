"""Run real staff dispatch members; native queues/motives/scene calls are explicit doubles."""
import argparse, hashlib, json, subprocess
from pathlib import Path
B=Path(__file__).resolve().parents[1]
CSC=Path('C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe')
def member(raw, signature):
    start=raw.index(signature); brace=raw.index('{',start); depth=0
    for i in range(brace,len(raw)):
        depth+=(raw[i]=='{')-(raw[i]=='}')
        if depth==0:return raw[start:i+1]
    raise AssertionError('Unbalanced method '+signature)
def main():
    p=argparse.ArgumentParser();p.add_argument('--stage',type=Path,default=Path('D:/TS3_Modding_Build/OFB/staff_0_29_3'));a=p.parse_args()
    session=B/'modules/core/business/BusinessSession.cs';model=B/'modules/core/business/BusinessModel.cs';boundary=B/'tests/StaffDispatchBoundary0293.cs';tests=B/'tests/StaffDispatchTests0293.cs'
    raw=session.read_text(encoding='utf-8-sig')
    names=['public Sim Worker(','private void TickWorkers(','public void RequestRestock(','public static bool HasOurInteraction(','public static bool HasPendingInteraction(']
    extracted=''.join(member(raw,s) for s in names)
    template='using System;using System.Collections.Generic;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ElanvrBusiness;namespace Elanvr.OpenForBusiness{public partial class BusinessSession{BODY}}'
    out=a.stage/'staff_dispatch_tests';out.mkdir(parents=True,exist_ok=True)
    def run(name,body):
        d=out/name;d.mkdir(exist_ok=True);path=d/'Dispatch.cs';path.write_text(template.replace('BODY',body),encoding='utf8');exe=d/'test.exe'
        c=subprocess.run([str(CSC),'/nologo','/out:'+str(exe),str(model),str(boundary),str(tests),str(path)],capture_output=True,text=True)
        assert c.returncode==0,c.stdout+c.stderr
        return subprocess.run([str(exe)],capture_output=True,text=True)
    r=run('current',extracted);assert r.returncode==0,r.stdout+r.stderr;print(r.stdout.strip())
    negatives=[]
    for name,before,after in [('restock_selects_cashier','Worker(StaffJob.Restock,false)','Worker(StaffJob.Cashier,false)'),('worker_matches_every_job','(e.Job==job)','(true)'),('restock_double_queue','HasOurInteraction(worker)||','')]:
        assert before in extracted,name
        n=run(name,extracted.replace(before,after));assert n.returncode!=0,'mutation survived '+name
        negatives.append({'name':name,'rejected':True,'output':n.stdout+n.stderr});print('Rejected '+name)
    files=[session,model,boundary,tests,Path(__file__)]
    report={'status':'PASS','version':'0.29.3','checks':int(r.stdout.split()[0]),'output':r.stdout,'negative_controls':negatives,'inputs':{str(f):hashlib.sha256(f.read_bytes()).hexdigest() for f in files},'native_game_executed':False,'scope':'Exact Worker/TickWorkers/RequestRestock/HasOurInteraction/HasPendingInteraction members; real model, explicit native queue/needs/uniform/service doubles. Manager scheduling is tested independently; no TS3 animation/routing claim.'}
    path=a.stage/'staff_dispatch_verification.json';path.write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8');print(path)
if __name__=='__main__':main()
