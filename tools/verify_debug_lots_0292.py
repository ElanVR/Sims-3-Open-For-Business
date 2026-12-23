"""Execute the complete production snapshot dispatch with standalone fixture lots."""
from pathlib import Path
import argparse
import hashlib
import json
import subprocess

B=Path(__file__).resolve().parents[1]
CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def method(source,declaration):
    start=source.index(declaration);body=source.index('{',start);cursor=body+1;depth=1
    while depth:
        depth+=(source[cursor]=='{')-(source[cursor]=='}');cursor+=1
    return source[start:cursor]

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--stage',type=Path,default=Path('D:/TS3_Modding_Build/OFB/debug_0_29_2'));args=parser.parse_args();out=args.stage/'lot_tests';out.mkdir(parents=True,exist_ok=True)
    source=B/'modules/core/diagnostics/OFBDebug.cs';model=B/'modules/core/business/BusinessModel.cs';boundary=B/'tests/DebugLotBoundary0291.cs';tests=B/'tests/DebugLotTests0291.cs';inputs=[source,model,boundary,tests,Path(__file__)];before={str(p):sha(p)for p in inputs}
    text=source.read_text(encoding='utf8');declarations=['public static void Reset(){Previous.Clear();','private static void Row(','private static string Action(','private static void CaptureLot(','private static void CaptureAdditionalLots(','public static void Capture(bool full)']
    methods=''.join(method(text,d)for d in declarations)
    host='using System;using System.Collections.Generic;using System.Text;using Sims3.Gameplay.Actors;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{internal static class OFBDebugSnapshot{private static readonly Dictionary<string,string> Previous=new Dictionary<string,string>();private static double NextFull=-1;'+methods+'}}'
    def run(code,name):
        hostpath=out/(name+'.cs');hostpath.write_text(code,encoding='utf8');exe=out/(name+'.exe');result=subprocess.run([CSC,'/nologo','/out:'+str(exe),str(model),str(boundary),str(tests),str(hostpath)],capture_output=True,text=True)
        if result.returncode:raise RuntimeError(result.stdout+result.stderr)
        return subprocess.run([str(exe)],capture_output=True,text=True)
    result=run(host,'DebugLotTests0291');print(result.stdout,result.stderr);assert result.returncode==0,result.stdout+result.stderr
    variants=[('missing_salon_fixture','if(chair!=null&&!chair.HasBeenDestroyed)CaptureLot(chair.LotCurrent,captured);','if(false)CaptureLot(chair.LotCurrent,captured);'),('missing_additional_dispatch','CaptureAdditionalLots(captured);',''),('missing_lot_dedup','lot==null||captured.Contains(lot)','lot==null'),('destroyed_rack_observed','rack!=null&&!rack.HasBeenDestroyed','rack!=null')]
    controls=[]
    for name,anchor,replacement in variants:
        assert anchor in host,name;changed=host.replace(anchor,replacement);negative=run(changed,name);assert negative.returncode!=0,'negative control unexpectedly passed: '+name;controls.append(dict(name=name,rejected=True,output=negative.stdout+negative.stderr,host_sha256=hashlib.sha256(changed.encode('utf8')).hexdigest()))
    assert before=={str(p):sha(p)for p in inputs},'verification inputs changed during run'
    report=dict(status='PASS',version='0.29.2',output=result.stdout,negative_controls=controls,inputs=before,extracted_methods=declarations,host_sha256=hashlib.sha256(host.encode('utf8')).hexdigest(),native_game_executed=False,boundaries='Capture, CaptureLot, CaptureAdditionalLots, Reset, Row and Action are extracted exactly from production. BusinessModel compiles unchanged. Native lot/Sim/object queries and diagnostic snapshot sinks are explicit fakes; tests prove complete managed dispatch, deduplication, disabled/full gating and per-lot exception isolation. They do not execute native snapshots or game rendering.')
    (args.stage/'debug_lot_verification.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8');print('Debug lot verification PASS; four negative controls rejected')

if __name__=='__main__':main()
