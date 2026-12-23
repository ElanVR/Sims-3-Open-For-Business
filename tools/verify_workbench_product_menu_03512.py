"""Run actual product menu code with native menu/permission boundaries simulated."""
from pathlib import Path
import json,subprocess,hashlib,sys
ROOT=Path(__file__).resolve().parents[1]
STAGE=Path('D:/TS3_Modding_Build/OFB/workbench_interactions_0_35_12')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 STAGE.mkdir(exist_ok=True);source=ROOT/'modules/services/crafting/WorkbenchProductMenu.cs';test=ROOT/'tests/WorkbenchProductMenu03512Tests.cs'
 def run(p,name):
  exe=STAGE/(name+'.exe');r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(p),str(test)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True)
 r=run(source,'menu');assert r.returncode==0,r.stdout+r.stderr;print(r.stdout.strip())
 mutants=[];original=source.read_text(encoding='utf8')
 for name,old,new in [('wrong_target','new InteractionObjectPair(definition,station)','new InteractionObjectPair(definition,product)'),('no_access_check','if(!definition.Available(actor,station))return;',''),('unfinished','||!station.Order.Finished',''),('duplicates','if(pair.Target==station&&existing!=null&&existing.Action==WorkbenchInteraction.Command.Sell)return;','')]:
  assert original.count(old)==1;path=STAGE/(name+'.cs');path.write_text(original.replace(old,new),encoding='utf8');bad=run(path,name);assert bad.returncode!=0 and 'FAIL:' in bad.stderr+bad.stdout;mutants.append(name)
 # Additional wiring/stale-menu checks are source-contract checks, not native execution.
 objects=ROOT/'modules/services/crafting/WorkbenchObjects.cs';interaction=ROOT/'modules/services/crafting/WorkbenchInteraction.cs'
 assert 'WorkbenchProductMenu.Append(actor as Sim,this,results)' in objects.read_text(encoding='utf8')
 assert 'ExpectedOutput.HasBeenDestroyed||ExpectedOutput.InProgress||t.Output!=ExpectedOutput||ExpectedOutput.Parent!=t' in interaction.read_text(encoding='utf8')
 report=dict(status='PASS',result=r.stdout.strip(),negative_controls=mutants,native_game_executed=False,sources={str(p.relative_to(ROOT)):sha(p) for p in [source,test,objects,interaction]})
 (STAGE/'verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
if __name__=='__main__':main()
