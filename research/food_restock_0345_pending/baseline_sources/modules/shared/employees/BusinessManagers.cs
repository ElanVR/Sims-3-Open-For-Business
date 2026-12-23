using System;
using System.Collections.Generic;
using System.Text;
#if GAME
using Sims3.Gameplay;
using Sims3.Gameplay.Autonomy;
#endif
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Skills;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
    // Rank persists independently of the ordinary job. No household membership,
    // imaginary off-lot sales or native service reservations belong here.
    public static class BusinessManagers
    {
        public static bool IsManager(StaffData staff){return staff!=null&&!staff.Quit&&staff.IsManager;}
        public static void Migrate(BusinessData b)
        {
            if(b==null)return;foreach(StaffData e in b.Employees)e.EnsureManagerRank();
            if(b.ManagementSchema==0){b.LastManagerScan=-1;b.LastManagerCheck=-1;b.LastManagerOwnerVisit=-1;b.LastManagerReportProfit=b.Profit;b.ManagementSchema=1;}
            b.RemoteManagement=HasAssignedManager(b);
        }
        public static bool Valid(BusinessData b)
        {return b!=null&&!b.PublicCommunity&&b.World==(int)GameUtils.GetCurrentWorld()&&Registry.Data.Businesses.Contains(b)&&Market.OwnsBusinessProperty(b);}
        public static bool CanPromote(BusinessData b,StaffData e)
        {return Valid(b)&&Registry.Lot(b)!=null&&Registry.Lot(b).IsCommunityLot&&e!=null&&b.Employees.Contains(e)&&!e.Quit&&!IsManager(e)&&Registry.Talents(e.SimId).CanManage&&Employed(e);}
        private static bool Employed(StaffData e)
        {SimDescription d=e==null?null:SimDescription.Find(e.SimId);return d!=null&&!d.IsDead&&d.Household!=null;}
        public static bool HasAssignedManager(BusinessData b)
        {if(b==null||b.PublicCommunity||b.World!=(int)GameUtils.GetCurrentWorld())return false;foreach(StaffData e in b.Employees)if(IsManager(e)&&Employed(e))return true;return false;}
        public static bool OwnerPresent(BusinessData b)
        {Household home=Registry.Household(b);Lot lot=Registry.Lot(b);if(home==null||lot==null)return false;foreach(SimDescription d in home.SimDescriptions)if(d.TeenOrAbove&&d.CreatedSim!=null&&!d.CreatedSim.HasBeenDestroyed&&d.CreatedSim.LotCurrent==lot)return true;return false;}
        public static bool CanDirect(Sim actor,BusinessData b,StaffData target)
        {
            if(!Bootstrap.Ready||actor==null||actor.HasBeenDestroyed||actor.SimDescription==null||!actor.SimDescription.TeenOrAbove||!Valid(b)||actor.LotCurrent!=Registry.Lot(b)||target==null||target.Quit||!b.Employees.Contains(target))return false;
            if(Registry.Owns(actor,b))return true;return IsManager(b.Employee(actor.SimDescription.SimDescriptionId));
        }
        public static bool Promote(BusinessData b,StaffData e)
        {if(!CanPromote(b,e))return false;e.EnsureManagerRank();e.Manager=true;b.RemoteManagement=true;b.LastManagerScan=-1;b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Ascenso a gerente: {0}",Name(e)),0);return true;}
        public static bool ForcePromote(BusinessData b,StaffData e)
        {
            if(!OFBDebug.Enabled||!Bootstrap.Ready||b==null||b.World!=(int)GameUtils.GetCurrentWorld()||!Registry.Data.Businesses.Contains(b)||!Market.OwnsBusinessProperty(b)||e==null||!b.Employees.Contains(e)||e.Quit||IsManager(e)||!Employed(e))return false;
            e.EnsureManagerRank();e.Manager=true;b.RemoteManagement=HasAssignedManager(b);b.LastManagerScan=-1;
            b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("OFBDEBUG: forzar gerente: {0}",Name(e)),0);
            Bootstrap.Trace("DEBUG_FORCE_PROMOTE; lot="+b.LotId+"; sim="+e.SimId+"; task="+e.Job+"; wage="+e.HourlyWage);return true;
        }
        public static bool Demote(BusinessData b,StaffData e)
        {if(!Valid(b)||!b.Employees.Contains(e)||!IsManager(e))return false;e.EnsureManagerRank();e.Manager=false;e.ManagerMindStore=false;b.RemoteManagement=HasAssignedManager(b);b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Degradar a empleado: {0}",Name(e)),0);return true;}
        public static bool SetMindStore(BusinessData b,StaffData e,bool value)
        {if(!Valid(b)||!b.Employees.Contains(e)||!IsManager(e))return false;e.EnsureManagerRank();e.ManagerMindStore=value;b.LastManagerScan=-1;b.Record(Bootstrap.Now,(value?new global::Elanvr.OpenForBusiness.LedgerText("{0}: encargarse del negocio",Name(e)):new global::Elanvr.OpenForBusiness.LedgerText("{0}: dejar de encargarse",Name(e))),0);return true;}
        public static bool CheckInDue(BusinessData b)
        {return b!=null&&(b.LastManagerCheck<0||Math.Floor(b.LastManagerCheck/1440)!=Math.Floor(Bootstrap.Now/1440));}
        public static bool CanCheckIn(Sim actor)
        {if(!Bootstrap.Ready||actor==null||actor.HasBeenDestroyed||actor.SimDescription==null||!actor.SimDescription.YoungAdultOrAbove)return false;foreach(BusinessData b in Registry.Data.Businesses)if(Valid(b)&&Registry.Owns(actor,b)&&HasAssignedManager(b)&&CheckInDue(b))return true;return false;}
        public static bool CheckIn(Sim actor,BusinessData b)
        {if(!CanCheckIn(actor)||!Valid(b)||!Registry.Owns(actor,b)||!HasAssignedManager(b)||!CheckInDue(b))return false;b.LastManagerCheck=Bootstrap.Now;b.LastManagerReportProfit=b.Profit;b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Consulta con el gerente"),0);return true;}
        private static string Name(StaffData e){SimDescription d=SimDescription.Find(e.SimId);return d==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Empleado"):d.FullName;}
        public static string Report(BusinessData b)
        {
            if(b==null)return global::Elanvr.OpenForBusiness.OFBLocalization.Text("El negocio ya no existe.");StringBuilder text=new StringBuilder();
            text.AppendLine(b.Open?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Abierto"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cerrado"));text.AppendLine(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Beneficio acumulado: §{0}",b.Profit));text.AppendLine(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ventas: {0} · Sueldos pagados: §{1}",b.Sales,b.WageExpenses));
            foreach(StaffData e in b.Employees)if(IsManager(e))text.AppendLine(Name(e)+" · "+(e.SentHome?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Fuera de turno"):e.OnBreak?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Descansando"):e.Unassigned?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sin tarea"):BusinessUI.JobNames[(int)e.Job])+" · "+(e.ManagerMindStore||!OwnerPresent(b)?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Gestión automática"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Órdenes del propietario")));
            text.AppendLine(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Última consulta: {0}",(b.LastManagerCheck<0?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ninguna"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} min atrás",Math.Max(0,(int)(Bootstrap.Now-b.LastManagerCheck))))));
            return text.ToString();
        }
        private sealed class Need{public StaffJob Job;public int Severity,Priority;}
        private static readonly StaffJob[] Jobs={StaffJob.Cashier,StaffJob.Clean,StaffJob.Host,StaffJob.Chef,StaffJob.Waiter,StaffJob.Restock,StaffJob.Stylist,StaffJob.Sales,StaffJob.Craft};
        private static bool Reserved(BusinessSession s,ulong id)
        {return s.CheckoutReserved(id)||RestaurantFlow.ReservedWorker(id)||SalonService.ReservedWorker(id);}
        private static bool Available(BusinessSession session,StaffData e,out Sim sim)
        {
            SimDescription d=SimDescription.Find(e.SimId);sim=d==null?null:d.CreatedSim;
            return !e.Quit&&!e.SentHome&&!e.OnBreak&&sim!=null&&!sim.HasBeenDestroyed&&!sim.IsSelectable&&sim.LotCurrent==session.Lot&&!sim.IsSleeping&&d.AssignedRole==null&&(sim.Occupation==null||!sim.Occupation.IsAtWork)&&!EmployeeNeeds.MustStop(sim,session.Business,e,Bootstrap.Now);
        }
        private static bool StandingDuty(Sim sim)
        {return sim.CurrentInteraction is WorkRegister||sim.CurrentInteraction is SalonWork||sim.CurrentInteraction is RestaurantHostDuty||sim.CurrentInteraction is RestaurantChefDuty;}
        private static bool SalesHandoff(StaffData e,Sim sim)
        {return e.Job==StaffJob.Sales&&sim.CurrentInteraction is BusinessSocial;}
        public static void Tick(BusinessSession session,double now)
        {
            BusinessData b=session==null?null:session.Business;if(!Valid(b)||!b.Open||!b.StaffOnDuty)return;Migrate(b);
            bool present=OwnerPresent(b);if(present)b.LastManagerOwnerVisit=now;
            StaffData manager=null;foreach(StaffData e in b.Employees){Sim sim;if(IsManager(e)&&(e.ManagerMindStore||!present)&&Available(session,e,out sim)){manager=e;break;}}
            if(manager==null||b.LastManagerScan>=0&&now>=b.LastManagerScan&&now-b.LastManagerScan<ManagerRules.ScanMinutes)return;b.LastManagerScan=now;
            List<Need> needs=new List<Need>();foreach(StaffJob job in Jobs){int severity=Severity(session,job);if(severity>0)needs.Add(new Need{Job=job,Severity=severity,Priority=ManagerRules.Priority(job,severity)});}
            needs.Sort(delegate(Need a,Need c){return c.Priority.CompareTo(a.Priority);});List<ulong> used=new List<ulong>();
            Bootstrap.Trace("MANAGER_SCAN; lot="+b.LotId+"; manager="+manager.SimId+"; ownerPresent="+present+"; needs="+needs.Count);
            foreach(Need need in needs){
                // A staffed, active job is already covered. Linked services cannot be interrupted.
                StaffData covered=null;foreach(StaffData e in b.Employees){Sim sim;if(!e.Unassigned&&e.Job==need.Job&&!used.Contains(e.SimId)&&Available(session,e,out sim)){covered=e;break;}}
                if(covered!=null){used.Add(covered.SimId);Bootstrap.Trace("MANAGER_COVERED; lot="+b.LotId+"; task="+need.Job+"; worker="+covered.SimId+"; severity="+need.Severity+"; priority="+need.Priority);continue;}
                StaffData best=null;bool bestFree=false;int bestBadge=0,bestMood=0,bestPriority=0;
                foreach(StaffData e in b.Employees){Sim sim;if(used.Contains(e.SimId)||IsManager(e)&&e!=manager||!Available(session,e,out sim)||Reserved(session,e.SimId))continue;
                    // An ordinary cashier keeps the assigned till between customers.
                    // The coordinating manager can finish its temporary till coverage.
                    // An explicit Unassign command still releases that assignment.
                    if(!e.Unassigned&&!IsManager(e)&&e.Job==StaffJob.Cashier&&need.Job!=StaffJob.Cashier)continue;
                    if(EmployeeNeeds.MustStopForJob(sim,b,e,now,need.Job)){Bootstrap.Trace("MANAGER_NEEDS_REST; lot="+b.LotId+"; worker="+e.SimId+"; current="+e.Job+"; proposed="+need.Job);continue;}
                    bool free=!BusinessSession.HasPendingInteraction(sim);int current=e.Unassigned?0:ManagerRules.Priority(e.Job,Severity(session,e.Job));
                    // A seller can receive the next duty while finishing this conversation.
                    // Do not release/cancel either participant or its native social controller.
                    if(!free&&e.Job!=need.Job&&((!StandingDuty(sim)&&!SalesHandoff(e,sim))||current>=need.Priority))continue;
                    int badge=JobBadge(e,need.Job),mood=sim.MoodManager==null?0:sim.MoodManager.MoodValue;
                    if(best==null||ManagerRules.Prefer(free,IsManager(e),badge,mood,current,bestFree,IsManager(best),bestBadge,bestMood,bestPriority)){best=e;bestFree=free;bestBadge=badge;bestMood=mood;bestPriority=current;}
                }
                if(best==null){Bootstrap.Trace("MANAGER_UNCOVERED; lot="+b.LotId+"; manager="+manager.SimId+"; task="+need.Job+"; severity="+need.Severity+"; priority="+need.Priority);continue;}used.Add(best.SimId);if(best.Job==need.Job&&!best.Unassigned)continue;
                Sim chosen;Available(session,best,out chosen);StaffJob previous=best.Job;bool deferred=chosen!=null&&SalesHandoff(best,chosen);
                if(!deferred)session.ReleaseEmployee(best.SimId);best.Job=need.Job;best.Unassigned=false;
                Bootstrap.Trace("MANAGER_ASSIGN; lot="+b.LotId+"; manager="+manager.SimId+"; worker="+best.SimId+"; task="+need.Job+"; severity="+need.Severity+"; priority="+need.Priority+"; previous="+previous+"; afterCurrentSocial="+deferred);
            }
        }
        private static int JobBadge(StaffData e,StaffJob job)
        {TalentData t=Registry.Talents(e.SimId);if(job==StaffJob.Clean||job==StaffJob.Chef||job==StaffJob.Host||job==StaffJob.Waiter)return 0;if(job==StaffJob.Craft)return Math.Max(t.Badge(BadgeKind.Robotics),Math.Max(t.Badge(BadgeKind.Toys),t.Badge(BadgeKind.Flowers)));return t.Badge(ManagerRules.BadgeFor(job));}
        public static int Severity(BusinessSession s,StaffJob job)
        {
            if(s==null||s.Lot==null)return 0;BusinessData b=s.Business;int customers=0,browsing=0;bool help=false;
            foreach(VisitData v in s.Customers)if(v.Phase!=VisitPhase.Leaving&&v.Sim!=null&&v.Sim.LotCurrent==s.Lot){customers++;if(v.Phase==VisitPhase.Browsing&&v.Stock!=null)browsing++;if(v.Phase==VisitPhase.Browsing&&CustomerBehaviour.Brain(v).NeedsHelp)help=true;}
            if(job==StaffJob.Cashier){bool register=false;foreach(BusinessRegister r in s.Lot.GetObjects<BusinessRegister>())if(!r.HasBeenDestroyed&&r.InWorld){register=true;break;}return !register?0:s.PendingCheckouts>=4?3:s.PendingCheckouts>0?2:browsing>0?1:0;}
            if(job==StaffJob.Sales)return help?3:browsing>0?2:customers>0?1:0;
            if(job==StaffJob.Restock){int empty=0,total=0;Household owner=Registry.Household(b);bool affordable=false;foreach(StockData stock in Registry.StockAt(b)){if(stock.Removed)continue;total++;if(stock.SoldOut||ClothingRetail.NeedsRestock(stock)){empty++;if(!stock.Manufactured&&owner!=null&&owner.FamilyFunds>=Market.CostToRestock(stock))affordable=true;}}int percent=total==0?0:100*empty/total;return !affordable?0:percent>=25?3:percent>=12?2:percent>=1?1:0;}
            if(job==StaffJob.Stylist){bool chair=false,service=false,waiting=false;foreach(SalonChair c in s.Lot.GetObjects<SalonChair>())if(!c.HasBeenDestroyed&&c.InWorld){chair=true;if(c.Cycle!=null)service=true;}if(!chair)return 0;foreach(Sim sim in s.Lot.GetSims()){SalonRequest request=sim.CurrentInteraction as SalonRequest;if(request!=null&&request.WaitingForService)waiting=true;}return waiting?3:service?2:customers>0?1:0;}
            if(job==StaffJob.Host||job==StaffJob.Chef||job==StaffJob.Waiter){if(RestaurantFlow.Podium(b)==null)return 0;int waiting=0,dining=0;bool ready=false;foreach(RestaurantParty p in s.DiningParties)if(!p.ReservationReleased){if(p.Stage==RestaurantStage.WaitingHost||p.Stage==RestaurantStage.Reception){foreach(RestaurantDiner d in p.Diners)if(!d.Removed)waiting++;}else dining++;if(p.BatchReady&&!p.BatchDelivered)ready=true;foreach(RestaurantDiner d in p.Diners)if(d.Prepared&&!d.Served)ready=true;}if(job==StaffJob.Host)return RestaurantFlow.Podium(b)==null?0:waiting>=2?3:waiting>0?2:customers>0?1:0;if(job==StaffJob.Chef){bool kitchen=false;foreach(RestaurantStove stove in s.Lot.GetObjects<RestaurantStove>())if(!stove.HasBeenDestroyed&&stove.InWorld)kitchen=true;return !kitchen?0:dining>0&&!ready?3:dining>0?2:customers>0?1:0;}return dining>0?3:waiting>0?2:customers>0?1:0;}
            if(job==StaffJob.Craft){foreach(GameObject obj in s.Lot.GetObjects<GameObject>())if(!obj.HasBeenDestroyed&&Crafting.IsStation(obj))return 1;return 0;}
            if(job==StaffJob.Clean){int dirty=DirtyCount(s);return dirty>=12?3:dirty>=6?2:dirty>0?1:0;}
            return 0;
        }
        private static int DirtyCount(BusinessSession s)
        {int dirty=0;foreach(GameObject obj in s.Lot.GetObjects<GameObject>())if(!obj.HasBeenDestroyed&&Registry.StockFor(obj)==null){CustomerBag bag=obj as CustomerBag;bool abandoned=bag!=null&&bag.Abandoned&&bag.Business==s.Business;bool cleanable=obj.Cleanable!=null&&obj.Cleanable.NeedsToBeCleaned&&(obj.Repairable==null||!obj.Repairable.Broken);if(abandoned||cleanable)dirty++;}return dirty;}
    }
#if GAME
    // Native Phone.Call owns handset, routing, phone animations and cleanup.
    // The report is committed only after a complete, uncancelled conversation.
    public sealed class BusinessManagerCall:Sims3.Gameplay.Objects.Electronics.Phone.Call
    {
        private BusinessData Business;private int Generation;private bool Completed;
        [DoesntRequireTuning]
        public sealed class Definition:CallDefinition<BusinessManagerCall>
        {
            protected override string GetInteractionName(Sim a,Sims3.Gameplay.Objects.Electronics.Phone t,Sims3.Gameplay.Autonomy.InteractionObjectPair p){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Consultar negocio con el gerente");}
            protected override bool Test(Sim a,Sims3.Gameplay.Objects.Electronics.Phone t,bool autonomous,ref GreyedOutTooltipCallback tip){return !autonomous&&BusinessManagers.CanCheckIn(a)&&base.Test(a,t,autonomous,ref tip);}
        }
        private bool Live{get{return Bootstrap.Ready&&Generation==Bootstrap.Generation&&Actor!=null&&!Actor.HasBeenDestroyed&&BusinessManagers.Valid(Business)&&Registry.Owns(Actor,Business)&&BusinessManagers.HasAssignedManager(Business)&&BusinessManagers.CheckInDue(Business);}}
        public static bool Queue(Sim actor,BusinessData business)
        {
            if(!BusinessManagers.CanCheckIn(actor)||!BusinessManagers.Valid(business)||!Registry.Owns(actor,business)||!BusinessManagers.HasAssignedManager(business)||!BusinessManagers.CheckInDue(business)||actor.InteractionQueue==null)return false;
            foreach(Sims3.Gameplay.Interactions.InteractionInstance action in actor.InteractionQueue.InteractionList){BusinessManagerCall call=action as BusinessManagerCall;if(call!=null&&call.Business==business)return false;}
            Sims3.Gameplay.Objects.Electronics.Phone phone=actor.Inventory==null?null:actor.Inventory.Find<Sims3.Gameplay.Objects.Electronics.PhoneCell>();
            if(phone==null&&actor.LotCurrent!=null)foreach(Sims3.Gameplay.Objects.Electronics.Phone candidate in actor.LotCurrent.GetObjects<Sims3.Gameplay.Objects.Electronics.Phone>())if(!candidate.HasBeenDestroyed&&candidate.IsUsableBy(actor)){phone=candidate;break;}
            if(phone==null||phone.HasBeenDestroyed||!phone.IsUsableBy(actor)){Bootstrap.Notify(actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Necesita un teléfono disponible para consultar al gerente."),false);return false;}
            BusinessManagerCall instance=new Definition().CreateInstance(phone,actor,new Sims3.Gameplay.Interactions.InteractionPriority(Sims3.Gameplay.Interactions.InteractionPriorityLevel.UserDirected),false,true) as BusinessManagerCall;
            if(instance==null)return false;instance.Business=business;instance.Generation=Bootstrap.Generation;return actor.InteractionQueue.Add(instance);
        }
        protected override DialBehavior GetDialBehavior(){return Live?DialBehavior.Pickup:DialBehavior.DoNotPick;}
        protected override ConversationBehavior OnCallConnected(){return Live?ConversationBehavior.Chat:ConversationBehavior.JustHangUp;}
        protected override void OnCallFinished()
        {
            if(!Live||Actor.HasExitReason(ExitReason.Default))return;
            int minutes=ManagerRules.CheckInMinutes(Business.Rank);double started=Bootstrap.Now;
            SetStages(new Sims3.Gameplay.Interactions.Stage[]{new Sims3.Gameplay.Interactions.TimedStage(GetInteractionName(),minutes,false,true,false)});StartStages();
            while(!Actor.WaitForExitReason(Sim.kWaitForExitReasonDefaultTime,ExitReason.Default)){
                if(!Live){Actor.AddExitReason(ExitReason.ObjectStateChanged);break;}
                if(Bootstrap.Now-started>=minutes){Actor.AddExitReason(ExitReason.StageComplete);break;}UpdateLoop();
            }
            Completed=Live&&Bootstrap.Now-started>=minutes&&!Actor.HasExitReason(ExitReason.Default&~ExitReason.StageComplete);
        }
        protected override void OnPhoneFinished()
        {if(Completed&&Live&&BusinessManagers.CheckIn(Actor,Business))Sims3.UI.SimpleMessageDialog.Show(Business.Name,BusinessManagers.Report(Business));}
    }
#endif

}
