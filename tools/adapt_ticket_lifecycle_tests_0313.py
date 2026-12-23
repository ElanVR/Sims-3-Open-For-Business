from pathlib import Path
B=Path(__file__).resolve().parents[1]
def edit(file,old,new):
 p=B/file;s=p.read_text(encoding='utf8');assert old in s,(file,old);p.write_text(s.replace(old,new),encoding='utf8')
def main():
 edit('tests/run_commercial_runtime_tests.py',"methods=['public static bool Controlled('","methods=['public static bool RefusedHere(','public static bool Refuse(','public static bool Controlled('")
 edit('tests/CommercialAdmissionTests.cs','public int AdmissionHourly=10,AdmissionBaseRate=10,Rank,Revenue;','public ulong LotId=1;public int AdmissionHourly=10,AdmissionBaseRate=10,Rank,Revenue;')
 for file in ('tests/CommercialAdmissionTests.cs','tests/TicketFlow0312Tests.cs'):
  edit(file,'public List<ulong> AdmissionFreeList=new List<ulong>();','public List<ulong> AdmissionFreeList=new List<ulong>();public List<ulong> AdmissionRefusals=new List<ulong>();')
 edit('tests/CommercialAdmissionTests.cs','next.InteractionQueue.Fail=false;second.AdmissionLeaving=true;Check(TicketAdmission.Queue(second,m)','next.InteractionQueue.Fail=false;second.AdmissionLeaving=true;Check(!TicketAdmission.Queue(second,m),"autonomous departure cannot restart admission");next.IsSelectable=true;Check(TicketAdmission.Queue(second,m)')
 f='tests/TicketFlow0312Tests.cs'
 edit(f,'public class BusinessData{public ulong LotId=1,EmployeeId;','public class BusinessData{public string Name;public BusinessKind Kind;public int PriceBand;public ulong OwnerSimId;public ulong LotId=1,EmployeeId;')
 edit(f,'public class Description{public ulong SimDescriptionId;','public class Description{public string FullName="Test Sim";public ulong SimDescriptionId;')
 edit(f,'public Sim(){SimDescription.SimDescriptionId=++next;}','public Sims3.Gameplay.Core.Lot LotHome;public Func<bool> OnTimedLoop;public Sim(){SimDescription.SimDescriptionId=++next;}')
 edit(f,'Bootstrap.Now+=n;return true;','Bootstrap.Now+=n;return Actor.OnTimedLoop==null||Actor.OnTimedLoop();')
 edit(f,'public static class Market{public static BusinessSession Current;','public static partial class Market{public static BusinessSession Current;')
 edit(f,'public static class Registry{public static BusinessData Business;','public static partial class Registry{public static BusinessData Business;')
 edit(f,'public static string Text(string s){return s;}','public static string Text(string s,params object[] args){return args.Length==0?s:string.Format(s,args);}')
 print('Historical accounting boundary and full ticket flow host updated for terminal refusals')
if __name__=='__main__':main()
