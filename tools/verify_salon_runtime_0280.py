from pathlib import Path
import subprocess,sys,json,hashlib,argparse
B=Path(__file__).resolve().parents[1]
parser=argparse.ArgumentParser();parser.add_argument('--stage',type=Path,default=Path('D:/TS3_Modding_Build/OFB/salon_0_28_0'));args=parser.parse_args();O=args.stage/'runtime_tests';O.mkdir(parents=True,exist_ok=True)
def method(path,decl):
 t=path.read_text(encoding='utf8');start=t.index(decl);begin=t.index('{',start);end=begin+1;depth=1
 while depth:depth+=(t[end]=='{')-(t[end]=='}');end+=1
 return t[start:end]
host=O/'SalonMarketProductionHost.cs';host.write_text('using System;using Sims3.Gameplay.Core;namespace Elanvr.OpenForBusiness{public static partial class Market{'+method(B/'src/Market.cs','public static bool PayService(VisitData v,string service,int loyalty,int price)')+'}}',encoding='utf8')
sources=[B/'modules/core/business/MixedBusinessRules.cs',B/'modules/services/logic/SalonRules.cs',B/'modules/services/logic/SalonTips.cs',B/'modules/services/logic/SalonService.cs',B/'modules/services/objects/salon_chair/scripts/SalonChair.cs',B/'src/Transaction.cs',B/'tests/SalonRuntimeBoundary.cs',B/'tests/SalonRuntimeTests.cs',host];exe=O/'SalonRuntimeTests.exe'
r=subprocess.run([r'C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),*map(str,sources)],text=True,capture_output=True);print(r.stdout,r.stderr);r.check_returncode()
r=subprocess.run([str(exe)],text=True,capture_output=True);print(r.stdout,r.stderr)
report=dict(status='PASS'if r.returncode==0 else'FAIL',exit_code=r.returncode,output=r.stdout,stderr=r.stderr,sources={str(x):hashlib.sha256(x.read_bytes()).hexdigest()for x in sources},native_game_executed=False,boundaries='Native queues, two-Sim synchronization, rendering and appearance editing are explicit doubles; production service and payment transaction source compiled unchanged.')
(O/'runtime_tests.json').write_text(json.dumps(report,indent=2),encoding='utf8');sys.exit(r.returncode)
