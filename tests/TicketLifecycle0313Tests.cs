using System;
using System.Collections.Generic;
using System.Reflection;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Objects.ElanvrBusiness;
class TicketLifecycle0313Tests
{
 static int checks;static void Check(bool value,string why){if(!value)throw new Exception(why);checks++;}
 static BusinessSession Setup(){Bootstrap.Ready=true;Bootstrap.Generation++;Bootstrap.Now=0;Registry.Owner=new Wallet();Registry.Business=new BusinessData();Registry.LotValue=new Lot();Market.Current=new BusinessSession{Business=Registry.Business,Lot=Registry.LotValue};return Market.Current;}
 static Sim Guest(BusinessSession s){Sim sim=new Sim{LotCurrent=s.Lot};s.Lot.Sims.Add(sim);return sim;}
 static TicketMachine Machine(BusinessSession s){var m=new TicketMachine{Enabled=true,LotCurrent=s.Lot};s.Lot.Machines.Add(m);return m;}
 static Sim Owner(){Bootstrap.Ready=true;Registry.Business=null;Registry.LotValue=new Lot();Market.OpenSucceeds=true;Market.StartEvents.Clear();var sim=new Sim{Owns=true,LotCurrent=Registry.LotValue,LotHome=Registry.LotValue};return sim;}
 static void Main(){
  typeof(TicketFlow0312Tests).GetMethod("Main",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
  Sim owner=Owner();BusinessUI.PhoneAction(owner,0);BusinessData phone=Registry.Business;string order=string.Join(",",Market.StartEvents.ToArray());Check(phone!=null&&phone.Open,"phone creation opens business");Check(phone.Kind==BusinessKind.Retail&&phone.PriceBand==3&&order=="Create,Price,Open,HUD","phone runs complete shared opening sequence");
  owner=Owner();var machine=new TicketMachine{LotCurrent=owner.LotCurrent};Check(CommercialCreationProbe.Run(owner,machine),"ticket machine creation reports success");BusinessData ticket=Registry.Business;Check(ticket.Open&&ticket.Kind==phone.Kind&&ticket.PriceBand==phone.PriceBand&&string.Join(",",Market.StartEvents.ToArray())==order,"machine creation matches phone registration pricing opening and HUD");Check(!ticket.AdmissionEnabled,"opening business does not silently turn on ticket charges");
  owner=Owner();owner.LotCurrent=new Lot();Check(!BusinessUI.StartBusiness(owner,owner.LotHome)&&Registry.Business==null,"cannot start remotely at a different lot");
  owner=Owner();owner.Owns=false;Check(!CommercialCreationProbe.Run(owner,new TicketMachine{LotCurrent=owner.LotCurrent})&&Registry.Business==null,"machine creation preserves property ownership guard");
  owner=Owner();Bootstrap.Ready=false;Check(!BusinessUI.StartBusiness(owner,owner.LotHome)&&Market.StartEvents.Count==0,"world transition cannot create or open business");Bootstrap.Ready=true;
  owner=Owner();BusinessUI.StartBusiness(owner,owner.LotHome);Registry.Business.Open=false;Market.StartEvents.Clear();Check(!BusinessUI.StartBusiness(owner,owner.LotHome)&&!Registry.Business.Open&&Market.StartEvents.Count==1,"duplicate creation does not reopen an intentionally closed business");
  owner=Owner();Market.OpenSucceeds=false;Check(!BusinessUI.StartBusiness(owner,owner.LotHome)&&!Registry.Business.Open&&!Market.StartEvents.Contains("HUD"),"failed open cannot report success or show running business HUD");
  owner=Owner();owner.LotHome=new Lot();BusinessUI.PhoneAction(owner,0);Check(Registry.Business==null,"phone retains home-only entry constraint");
  owner=Owner();owner.LotHome=new Lot();Check(CommercialCreationProbe.Run(owner,new TicketMachine{LotCurrent=owner.LotCurrent})&&Registry.Business.Open,"owned community lot uses same start sequence");
  BusinessSession s=Setup();machine=Machine(s);Sim sim=Guest(s);TicketVisitors.Observe(s);VisitData visit=Market.Visit(sim,s.Business);s.Business.AdmissionHourly=999999;TicketAdmission.Tick(s,visit,0);TicketUse use=visit.AdmissionAction;sim.CurrentInteraction=use;Check(!use.Execute()&&visit.AdmissionLeaving&&TicketAdmission.RefusedHere(s.Business,visit.SimId),"rejection records terminal physical visit");sim.InteractionQueue.InteractionList.Remove(use);sim.CurrentInteraction=null;
  Check(s.Business.Customer(visit.SimId).Loyalty==-50&&!TicketAdmission.Refuse(visit),"first refusal applies one penalty and repeated decline is idempotent");
  Check(!TicketAdmission.Tick(s,visit,Bootstrap.Now)&&s.Customers.Count==0,"next tick retires rejected customer");
  for(int n=0;n<4;n++){TicketVisitors.Observe(s);Check(s.Customers.Count==0&&!TicketAdmission.Gate(sim,s.Business),"same physical visit cannot be admitted again after rejection");}
  var second=Machine(s);Check(!TicketAdmission.Queue(visit,second)&&sim.InteractionQueue.InteractionList.Count==0,"trying another machine cannot restart rejected visit");
  TicketAdmission.RefreshFreeList(s.Business);Check(TicketAdmission.RefusedHere(s.Business,visit.SimId),"refusal remains while the Sim is still physically on lot");
  sim.LotCurrent=new Lot();s.Lot.Sims.Remove(sim);TicketAdmission.RefreshFreeList(s.Business);Check(!TicketAdmission.RefusedHere(s.Business,visit.SimId),"physical departure clears refusal instead of imposing a timed cooldown");
  sim.LotCurrent=s.Lot;s.Lot.Sims.Add(sim);TicketVisitors.Observe(s);Check(s.Customers.Count==1&&Market.Visit(sim,s.Business)!=visit,"genuine later visit can evaluate entry again");
  s=Setup();machine=Machine(s);sim=Guest(s);visit=s.Admit(sim);s.Business.AdmissionRefusals=null;Check(TicketAdmission.Refuse(visit)&&s.Business.AdmissionRefusals.Count==1,"old saves without refusal field initialize safely");s.Business.AdmissionEnabled=false;Check(!TicketAdmission.Tick(s,visit,0)&&s.Customers.Count==0,"turning machine off cannot cancel a previously chosen departure");
  s=Setup();machine=Machine(s);sim=Guest(s);TicketVisitors.Observe(s);visit=Market.Visit(sim,s.Business);TicketAdmission.Tick(s,visit,0);use=visit.AdmissionAction;sim.CurrentInteraction=use;VisitData leaving=visit;TicketUse successor=null;
  sim.OnTimedLoop=delegate{successor=new TicketUse.Definition(leaving).CreateInstance(machine,sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);leaving.AdmissionAction=successor;leaving.AdmissionPending=true;TicketAdmission.Refuse(leaving);leaving.NextAction=1234;return false;};
  Check(!use.Execute()&&visit.AdmissionLeaving&&visit.NextAction==1234&&visit.AdmissionAction==successor,"late cleanup cannot change successor departure or retry deadline");
  Check(TicketAdmission.RefusedHere(s.Business,visit.SimId),"successor rejection remains protected after predecessor cleanup");
  s=Setup();sim=Guest(s);visit=s.Admit(sim);TicketAdmission.Refuse(visit);Registry.Data.Businesses.Clear();Registry.Data.Businesses.Add(s.Business);sim.LotCurrent=new Lot();s.Lot.Sims.Remove(sim);CommercialBusiness.Tick();Check(!TicketAdmission.RefusedHere(s.Business,visit.SimId)&&!s.Business.AdmissionEnabled,"removing last machine still clears refusal after physical departure");
  s=Setup();machine=Machine(s);sim=Guest(s);visit=s.Admit(sim);sim.IsSelectable=true;TicketAdmission.Queue(visit,machine);use=visit.AdmissionAction;sim.CurrentInteraction=use;VisitData exiting=visit;
  sim.OnStandardExit=delegate{successor=new TicketUse.Definition(exiting).CreateInstance(machine,sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);exiting.AdmissionAction=successor;exiting.AdmissionPending=true;TicketAdmission.Refuse(exiting);exiting.NextAction=2345;};Registry.Owner=null;
  Check(!use.Execute()&&visit.AdmissionLeaving&&visit.NextAction==2345&&visit.AdmissionAction==successor,"yielding StandardExit cannot authorize stale cleanup of successor");
  Console.WriteLine(checks+" lifecycle checks passed: shared creation, one refusal per physical visit, controlled late cleanup; native engine simulated");
 }
}
namespace Elanvr.OpenForBusiness
{
 public class SaveData{public List<BusinessData> Businesses=new List<BusinessData>();}
 public enum BusinessKind{Retail,Venue}
 public static partial class Market
 {
  public static List<BusinessSession> Sessions=new List<BusinessSession>();
  public static List<string> StartEvents=new List<string>();public static bool OpenSucceeds=true;
  public static bool OwnsLot(Sim sim,Lot lot){return sim.Owns;}
  public static BusinessData Create(Sim sim,Lot lot,BusinessKind kind,string name){StartEvents.Add("Create");if(!sim.Owns||Registry.Business!=null)return null;return Registry.Business=new BusinessData{Open=false,AdmissionEnabled=false,Kind=kind,Name=name,OwnerSimId=sim.SimDescription.SimDescriptionId};}
  public static void SetPriceBand(BusinessData b,int n,bool all){StartEvents.Add("Price");b.PriceBand=n;}
  public static bool SetOpen(BusinessData b,bool open){StartEvents.Add("Open");if(OpenSucceeds)b.Open=open;return OpenSucceeds;}
  public static bool IsHomeBusiness(BusinessData b){return true;}public static void Unregister(BusinessData b){Registry.Business=null;}
 }
 public static partial class Registry{public static SaveData Data=new SaveData();public static BusinessData At(Lot lot){return lot==LotValue?Business:null;}}
 public static partial class BusinessUI{public static bool Valid(Sim s,BusinessData b){return s!=null&&b!=null;}public static void CheckInBusiness(Sim s){}public static void Hire(Sim s,BusinessData b){}}
 public static class BusinessHud{public static void Show(Sim s,BusinessData b){Market.StartEvents.Add("HUD");}}
 public static partial class CommercialBusiness{public static void Bind(GameObject obj){}}
}

namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class CarDisplay:Sims3.Gameplay.Abstracts.GameObject{public void RefreshRotation(){}}}
