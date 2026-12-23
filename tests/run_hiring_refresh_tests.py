from pathlib import Path
import subprocess,sys,json,hashlib
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/hiring_0_23_2');PREVIOUS=Path('D:/TS3_Modding_Build/OFB/hiring_0_23_1')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def method(text,decl):
 start=text.index(decl);end=text.index('{',start)+1;depth=1
 while depth:depth+=(text[end]=='{')-(text[end]=='}');end+=1
 return text[start:end]
def main():
 O.mkdir(parents=True,exist_ok=True)
 boundary=(B/'tests/HiringNativeBoundary.cs').read_text(encoding='utf8')
 boundary=boundary.replace('public static int Calls;','public static int Calls;public static Queue<int> Forced=new Queue<int>();')
 boundary=boundary.replace('Calls++;return s.Next(min,max+1);','Calls++;if(Forced.Count>0){int v=Forced.Dequeue();if(v<min||v>max)throw new Exception("RNG fixture outside native range");return v;}return s.Next(min,max+1);')
 boundary=boundary.replace('public static class RandomUtil{','public class Lot{public ulong LotId=100;public bool IsResidentialLot=true;}\n public static class RandomUtil{')
 boundary=boundary.replace('public ulong HouseholdId;','public Sims3.Gameplay.Core.Lot LotHome=new Sims3.Gameplay.Core.Lot();public ulong HouseholdId;')
 boundary=boundary.replace('public static List<SimDescription> All=', 'public Sims3.Gameplay.Core.Lot LotHome{get{return Household==null?null:Household.LotHome;}}public Sims3.Gameplay.Core.Lot VirtualLotHome;public ulong CachedHomeId;public static List<SimDescription> All=')
 native=O/'HiringNativeBoundary.cs';native.write_text(boundary,encoding='utf8')
 text=(B/'src/Market.cs').read_text(encoding='utf8');part=''.join(method(text,decl)for decl in ['public static bool Hire(','public static int DescriptionSkill(','public static int FairWage(']);host=O/'HiringMarketHost.cs';host.write_text('using Sims3.Gameplay.CAS;using Sims3.Gameplay.Skills;namespace Elanvr.OpenForBusiness{public static partial class Market{'+part+'}}',encoding='utf8')
 sources=[B/'tests/HiringRefreshTests.cs',native,host]+[B/'src'/(n+'.cs')for n in ['EmployeeRecruitment','BusinessModel','BusinessDialog','BusinessPresentation']];exe=O/'HiringRefreshTests.exe'
 p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/define:GAME','/reference:System.Core.dll','/out:'+str(exe),*map(str,sources)],capture_output=True,text=True);print(p.stdout,p.stderr);assert not p.returncode
 p=subprocess.run([str(exe),str(PREVIOUS/'badge_oracle.tsv'),str(PREVIOUS/'ui/Elanvr.OpenForBusiness.Hire.xml')],capture_output=True,text=True);print(p.stdout,p.stderr)
 report=dict(exit_code=p.returncode,output=p.stdout,stderr=p.stderr,native_game_executed=False,sources={str(p.relative_to(B)):sha(p)for p in sources if p.is_relative_to(B)},market_sha256=sha(B/'src/Market.cs'),boundary_sha256=sha(native),oracle_sha256=sha(PREVIOUS/'badge_oracle.tsv'),layout_sha256=sha(PREVIOUS/'ui/Elanvr.OpenForBusiness.Hire.xml'));(O/'tests.json').write_text(json.dumps(report,indent=2));assert not p.returncode
if __name__=='__main__':main()
