from pathlib import Path
import hashlib,json,re,subprocess,sys
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/salon_browse_0_28_9');T=O/'interaction_tests';T.mkdir(exist_ok=True)
CSC=Path('C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def member(path,label):
 s=path.read_text(encoding='utf8');start=s.index(label);end=s.index('{',start)+1;depth=1
 while depth:depth+=(s[end]=='{')-(s[end]=='}');end+=1
 return s[start:end]
def run(args):
 r=subprocess.run(list(map(str,args)),cwd=B,capture_output=True,text=True);print(r.stdout,r.stderr);assert r.returncode==0,r.stdout+r.stderr;return r.stdout
def main():
 reports={}
 source=B/'modules/services/logic/SalonWork.cs';test=B/'tests/SalonWorkTests.cs';exe=T/'SalonWorkTests.exe'
 run([CSC,'/nologo','/out:'+str(exe),source,test]);reports['work']=dict(output=run([exe]),inputs={str(p):sha(p)for p in[source,test]})
 host=T/'SalonRequestProductionHost.cs';host.write_text('using System;using Sims3.Gameplay.Core;namespace Elanvr.OpenForBusiness{public static partial class Market{'+member(B/'src/Market.cs','public static bool PayService(VisitData v,string service,int loyalty,int price)')+'}public static partial class CustomerBehaviour{'+member(B/'modules/shared/customers/CustomerBehaviour.cs','public static bool ResumeShopping(')+'}}',encoding='utf8')
 paths=['modules/core/business/MixedBusinessRules.cs','modules/services/logic/SalonRules.cs','modules/services/logic/SalonTips.cs','modules/services/logic/SalonService.cs','modules/services/logic/SalonRequest.cs','modules/services/objects/salon_chair/scripts/SalonChair.cs','src/Transaction.cs','tests/SalonRuntimeBoundary.cs','tests/SalonRequestTests.cs']
 sources=[B/p for p in paths]+[host];exe=T/'SalonRequestTests.exe';run([CSC,'/nologo','/define:SALON_REQUEST_TESTS','/out:'+str(exe),*sources]);output=run([exe]);reports['requests']=dict(output=output,inputs={str(p):sha(p)for p in sources})
 negatives=[]
 mutations=[('immediate_request',B/'modules/services/logic/SalonService.cs','SalonRequest.Queue(customer,chair,null,false)','Start(customer,Worker(chair,Registry.At(chair.LotCurrent)),chair,Market.Session(Registry.At(chair.LotCurrent),true).AdmitPlayer(customer),false)'),('old_receipt',B/'modules/services/logic/SalonRequest.cs','if(!CustomerBehaviour.ResumeShopping(visit))return null;','return null;')]
 for name,path,before,after in mutations:
  raw=path.read_text(encoding='utf8');assert before in raw,name
  negative=T/(name+'.cs');negative.write_text(raw.replace(before,after),encoding='utf8');exe=T/(name+'.exe');changed=[negative if p==path else p for p in sources]
  run([CSC,'/nologo','/define:SALON_REQUEST_TESTS','/out:'+str(exe),*changed]);r=subprocess.run([str(exe)],cwd=B,capture_output=True,text=True);assert r.returncode!=0,'Negative accepted: '+name
  negatives.append(dict(name=name,rejected=True,output=r.stdout+r.stderr,source_sha256=sha(negative)))
 browse=[B/p for p in['modules/services/logic/SalonBrowsing.cs','modules/services/logic/SalonRules.cs','modules/shared/customers/CustomerRules.cs','modules/shared/customers/OriginalCustomerTuning.cs','tests/SalonBrowsingTests.cs']];exe=T/'SalonBrowsingTests.exe';run([CSC,'/nologo','/out:'+str(exe),*browse]);reports['browsing']=dict(output=run([exe]),inputs={str(p):sha(p)for p in browse})
 run([CSC,'/nologo','/out:'+str(T/'SalonGlobalRequestTests.exe'),B/'modules/services/logic/SalonAnimation.cs',B/'tests/SalonGlobalRequestTests.cs']);reports['shared_animation']=dict(output=run([T/'SalonGlobalRequestTests.exe']),inputs={str(p):sha(p)for p in[B/'modules/services/logic/SalonAnimation.cs',B/'tests/SalonGlobalRequestTests.cs']})
 proof=dict(status='PASS',reports=reports,negative_controls=negatives,inputs={str(p):sha(p)for p in[B/'modules/shared/customers/CustomerBehaviour.cs',B/'src/Market.cs',Path(__file__)]},native_game_executed=False)
 (O/'interactions_verification.json').write_text(json.dumps(proof,indent=2),encoding='utf8')
 print('0.28.9 queued client, worker duty, repeat visit and binding verification PASS')
if __name__=='__main__':main()
