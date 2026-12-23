"""Production Market.Recover on restored situation graphs; native boundaries doubled."""
from pathlib import Path
import hashlib,json,subprocess
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/persistence_0_28_1')
S=B/'modules/core/business/Market.cs'
def method(source,declaration):
    start=source.index(declaration);body=source.index('{',start);end=body+1;depth=1
    while depth:
        depth+=(source[end]=='{')-(source[end]=='}');end+=1
    return source[start:end]
def main():
    text=S.read_text(encoding='utf8');directory=O/'session_recovery';directory.mkdir(parents=True,exist_ok=True)
    generated=directory/'MarketRecoveryProduction.cs'
    declarations=['public static void Recover()', 'private static void RecoverSessionRegistry(', 'private static void RecoverSessionStock(', 'public static bool OwnsBusinessProperty(']
    code='using System;using System.Collections.Generic;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.Gameplay.RealEstate;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{public static class Market{public static readonly List<BusinessSession> Sessions=new List<BusinessSession>();static void MakeSign(StockData s){s.Sign=new RestockSign{InWorld=true};}'
    generated.write_text(code+'\n'.join(method(text,d)for d in declarations)+'}}',encoding='utf8')
    fixture=B/'tests/PersistenceSessionRecoveryTests.cs';exe=directory/'PersistenceSessionRecoveryTests.exe'
    compile=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/out:'+str(exe),str(generated),str(fixture)],capture_output=True,text=True)
    if compile.returncode:raise RuntimeError(compile.stdout+compile.stderr)
    run=subprocess.run([str(exe)],capture_output=True,text=True)
    negative=directory/'MarketRecoveryWithoutMigration.cs'
    negative.write_text(generated.read_text(encoding='utf8').replace('                RecoverSessionRegistry(session);',''),encoding='utf8')
    negative_exe=directory/'PersistenceSessionRecoveryWithoutMigration.exe'
    negative_compile=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/out:'+str(negative_exe),str(negative),str(fixture)],capture_output=True,text=True)
    if negative_compile.returncode:raise RuntimeError(negative_compile.stdout+negative_compile.stderr)
    negative_run=subprocess.run([str(negative_exe)],capture_output=True,text=True)
    rejected=negative_run.returncode!=0 and 'Adopt the exact private graph' in negative_run.stderr
    report=dict(passed=run.returncode==0 and rejected,stdout=run.stdout,stderr=run.stderr,negative_control=dict(rejected=rejected,exit_code=negative_run.returncode,stderr=negative_run.stderr),native_game_executed=False,scope='Native deserialization is doubled. The real Market.Recover and migration helpers validate lot/world/ownership, retain complete business and escrow references, reject stale/colliding graphs, recover only demonstrable stock references, and run idempotently.',inputs={str(p):hashlib.sha256(p.read_bytes()).hexdigest()for p in[S,fixture,Path(__file__)]})
    (directory/'tests.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(run.stdout,run.stderr)
    if not rejected:raise RuntimeError('Fixture did not reject the previous discard-without-migration path')
    raise SystemExit(run.returncode)
if __name__=='__main__':main()
