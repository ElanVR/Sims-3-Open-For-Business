"""Execute the exact reporting method against legacy and malformed save rows."""
from pathlib import Path
import argparse
import hashlib
import json
import subprocess

B=Path(__file__).resolve().parents[1]

def method(text,declaration):
    start=text.index(declaration);begin=text.index('{',start);end=begin+1;depth=1
    while depth:
        depth+=(text[end]=='{')-(text[end]=='}');end+=1
    return text[start:end]

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--stage',type=Path,default=Path('D:/TS3_Modding_Build/OFB/debug_0_29_2'));args=parser.parse_args()
    out=args.stage/'badge_dump_tests';out.mkdir(parents=True,exist_ok=True)
    source=B/'modules/shared/badges/TalentBadges.cs';model=B/'modules/core/business/BusinessModel.cs';test=B/'tests/BadgeDumpTests0291.cs'
    dump=method(source.read_text(encoding='utf8'),'public static string Dump()')
    def run(name,body):
        generated=out/(name+'.cs');generated.write_text('using System;using System.Text;using System.Collections.Generic;namespace Elanvr.OpenForBusiness{public static class TalentBadges{private static readonly List<BadgePractice> Active=new List<BadgePractice>();private static readonly List<string> History=new List<string>();'+body+'}}',encoding='utf8')
        exe=out/(name+'.exe');result=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(generated),str(model),str(test)],capture_output=True,text=True)
        assert not result.returncode,result.stdout+result.stderr
        return subprocess.run([str(exe)],capture_output=True,text=True)
    result=run('production',dump);assert not result.returncode,result.stdout+result.stderr
    # Reintroduce the observed bug in the exact loop: the same data must fail.
    negative=dump.replace('if(t==null){text.AppendLine("SIM; missingTalentRow=true");continue;}','if(t==null){text.AppendLine("SIM; missingTalentRow=true");continue;}t.EnsureBadges();')
    assert negative!=dump
    control=run('mutating_dump',negative);assert control.returncode,'mutating diagnostic negative control accepted'
    report=dict(status='PASS',version='0.29.2',output=result.stdout,negative_control=dict(rejected=True,output=control.stdout+control.stderr),inputs={str(p):hashlib.sha256(p.read_bytes()).hexdigest()for p in [source,model,test,Path(__file__)]},native_game_executed=False,boundaries='Exact production Dump extracted without changing its body; actual TalentData/BadgeRules/BusinessRules execute in subprocess; native UI status properties and active practice list are explicit doubles. Null, short, oversized, legacy and malformed arrays retain references and exact bytes across repeated snapshots.')
    (args.stage/'badge_dump_verification.json').write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n',encoding='utf8');print(result.stdout.strip());print('mutating snapshot negative control rejected')
if __name__=='__main__':main()
