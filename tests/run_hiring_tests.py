from pathlib import Path
import subprocess,sys,json,hashlib
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/hiring_0_23_1')
def method(text,decl):
 start=text.index(decl);end=text.index('{',start)+1;depth=1
 while depth:depth+=(text[end]=='{')-(text[end]=='}');end+=1
 return text[start:end]
def main():
 text=(B/'src/Market.cs').read_text(encoding='utf8');part=''.join(method(text,decl)for decl in ['public static bool Hire(','public static int DescriptionSkill(','public static int FairWage(']);host=O/'HiringMarketHost.cs';host.write_text('using Sims3.Gameplay.CAS;using Sims3.Gameplay.Skills;namespace Elanvr.OpenForBusiness{public static partial class Market{'+part+'}}',encoding='utf8')
 sources=[B/'tests/HiringTests.cs',B/'tests/HiringNativeBoundary.cs',host]+[B/'src'/(n+'.cs')for n in ['EmployeeRecruitment','BusinessModel','BusinessDialog','BusinessPresentation']];exe=O/'HiringTests.exe'
 p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/define:GAME','/reference:System.Core.dll','/out:'+str(exe),*map(str,sources)],capture_output=True,text=True);print(p.stdout,p.stderr);assert not p.returncode
 p=subprocess.run([str(exe),str(O/'badge_oracle.tsv'),str(O/'ui/Elanvr.OpenForBusiness.Hire.xml')],capture_output=True,text=True);print(p.stdout,p.stderr)
 report=dict(exit_code=p.returncode,output=p.stdout,stderr=p.stderr,native_game_executed=False,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in sources if p.is_relative_to(B)},market_sha256=hashlib.sha256((B/'src/Market.cs').read_bytes()).hexdigest(),oracle_sha256=hashlib.sha256((O/'badge_oracle.tsv').read_bytes()).hexdigest());(O/'tests.json').write_text(json.dumps(report,indent=2));assert not p.returncode
if __name__=='__main__':main()
