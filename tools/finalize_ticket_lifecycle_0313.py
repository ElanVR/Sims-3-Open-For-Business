from pathlib import Path
import shutil
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/ticket_lifecycle_0_30_13')
def update(path,old,new):
 p=B/path;s=p.read_text(encoding='utf8');assert old in s,path;p.write_text(s.replace(old,new),encoding='utf8')
def main():
 archive=O/'review_before_departure_cleanup';archive.mkdir(exist_ok=False)
 for n in ['manifest.json','Elanvr_OpenForBusiness_TS3.package']:
  p=O/'candidate'/n;dest=archive/n;assert p.resolve().is_relative_to(O.resolve())and dest.resolve().is_relative_to(O.resolve());p.rename(dest)
 for n in ['compile_manifest.json','Elanvr_OpenForBusiness.dll','lifecycle_verification.json']:shutil.copyfile(O/n,archive/n)
 for n in ['ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/n,archive/n)
 update('modules/retail/logic/CommercialBusiness.cs','foreach(BusinessData b in Registry.Data.Businesses)if(b.TicketAdmissionEnabled&&Registry.Lot(b)!=null&&!linked.Contains(b)){b.AdmissionEnabled=false;', 'foreach(BusinessData b in Registry.Data.Businesses)if(!linked.Contains(b)){TicketAdmission.RefreshFreeList(b);if(!b.TicketAdmissionEnabled||Registry.Lot(b)==null)continue;b.AdmissionEnabled=false;')
 update('modules/ticket_venues/logic/TicketAdmission.cs','bool owned=visit.AdmissionAction==this;','bool owned=false;')
 update('modules/ticket_venues/logic/TicketAdmission.cs','}finally{ReleaseReservation();ReleaseVisit();}', '}finally{ReleaseReservation();owned=visit.AdmissionAction==this;ReleaseVisit();}')
 update('tests/TicketFlow0312Tests.cs','public Func<bool> OnTimedLoop;','public Func<bool> OnTimedLoop;public Action OnStandardExit;')
 update('tests/TicketFlow0312Tests.cs','protected void StandardExit(){}','protected void StandardExit(){if(Actor.OnStandardExit!=null)Actor.OnStandardExit();}')
 update('tests/TicketFlow0312Tests.cs','public static class TicketVenueValue{','public static class TicketVenueValue{public static void Refresh(BusinessData b,bool force){}')
 update('tests/TicketLifecycle0313Tests.cs','public static class CommercialBusiness{','public static partial class CommercialBusiness{')
 update('tests/TicketLifecycle0313Tests.cs','public static partial class Registry{public static BusinessData At(', 'public static partial class Registry{public static SaveData Data=new SaveData();public static BusinessData At(')
 update('tests/TicketLifecycle0313Tests.cs','public enum BusinessKind{Retail,Venue}', 'public class SaveData{public List<BusinessData> Businesses=new List<BusinessData>();}\n public enum BusinessKind{Retail,Venue}')
 update('tests/TicketLifecycle0313Tests.cs','public static List<string> StartEvents=', 'public static List<BusinessSession> Sessions=new List<BusinessSession>();\n  public static List<string> StartEvents=')
 update('tests/TicketLifecycle0313Tests.cs','  Console.WriteLine(checks+', '''  s=Setup();sim=Guest(s);visit=s.Admit(sim);TicketAdmission.Refuse(visit);Registry.Data.Businesses.Clear();Registry.Data.Businesses.Add(s.Business);sim.LotCurrent=new Lot();s.Lot.Sims.Remove(sim);CommercialBusiness.Tick();Check(!TicketAdmission.RefusedHere(s.Business,visit.SimId)&&!s.Business.AdmissionEnabled,"removing last machine still clears refusal after physical departure");
  s=Setup();machine=Machine(s);sim=Guest(s);visit=s.Admit(sim);sim.IsSelectable=true;TicketAdmission.Queue(visit,machine);use=visit.AdmissionAction;sim.CurrentInteraction=use;VisitData exiting=visit;
  sim.OnStandardExit=delegate{successor=new TicketUse.Definition(exiting).CreateInstance(machine,sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);exiting.AdmissionAction=successor;exiting.AdmissionPending=true;TicketAdmission.Refuse(exiting);exiting.NextAction=2345;};Registry.Owner=null;
  Check(!use.Execute()&&visit.AdmissionLeaving&&visit.NextAction==2345&&visit.AdmissionAction==successor,"yielding StandardExit cannot authorize stale cleanup of successor");
  Console.WriteLine(checks+''')
 # Only compile-time signatures for native objects used by the actual Tick.
 with (B/'tests/TicketLifecycle0313Tests.cs').open('a',encoding='utf8')as f:
  f.write('\nnamespace Sims3.Gameplay.Objects.ElanvrBusiness{public class CarDisplay:Sims3.Gameplay.Abstracts.GameObject{public void RefreshRotation(){}}}\n')
 update('tools/verify_ticket_lifecycle_0313.py',"+'return false;}}}'", "+'return false;}}}'") if False else None
 p=B/'tools/verify_ticket_lifecycle_0313.py';s=p.read_text(encoding='utf8');anchor="host,direct]";assert anchor in s
 s=s.replace(anchor,"host,direct,tick]")
 anchor=" files=[B/'src'";assert anchor in s
 s=s.replace(anchor," tick=out/'CommercialTick.cs';tick.write_text('using System.Collections.Generic;using Sims3.Gameplay.Objects.ElanvrBusiness;namespace Elanvr.OpenForBusiness{public static partial class CommercialBusiness{'+member(control,'public static void Tick(')+'}}',encoding='utf8')\n"+anchor)
 anchor=" negatives=[]";assert anchor in s
 s=s.replace(anchor," cases += [('missing_departure_cleanup_without_machines',{'CommercialTick.cs':tick.read_text(encoding='utf8').replace('TicketAdmission.RefreshFreeList(b);','')},'removing last machine still clears refusal'),('ownership_captured_before_native_exit',{'TicketAdmission.cs':admission.replace('bool owned=false;','bool owned=visit.AdmissionAction==this;').replace('ReleaseReservation();owned=visit.AdmissionAction==this;ReleaseVisit();','ReleaseReservation();ReleaseVisit();')},'yielding StandardExit cannot authorize stale cleanup')]\n"+anchor)
 s=s.replace('three faulty implementations rejected','five faulty implementations rejected')
 p.write_text(s,encoding='utf8')
 print('Departure cleanup remains independent of live machines; ownership checked after native cleanup')
if __name__=='__main__':main()
