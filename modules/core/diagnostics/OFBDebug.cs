using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Sims3.Gameplay.Actors;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
    // Console callbacks post managed data only. Native file work and snapshots
    // run on maintenance, and every completed append is visible to live readers.
    public static class OFBDebug
    {
        private static readonly CommandHandler Handler=Command;
        private static bool Registered,Active,Suppress,Writing;
        private static int Pending,RequestGeneration;
        private static uint Handle;
        private static long Sequence;
        private static readonly Queue<string> Records=new Queue<string>();
        public static string LogPath{get;private set;}
        public static string LastError{get;private set;}
        public static bool Enabled{get{return Active&&!Suppress;}}
        public static void Register()
        {if(!Registered)Registered=CommandSystem.RegisterCommand("ofbdebug","ofbdebug on | off",Handler,false);}
        public static int Parse(object[] args)
        {
            List<string> words=new List<string>();if(args!=null)foreach(object arg in args)if(arg!=null)words.AddRange((arg is bool?((bool)arg?"on":"off"):Convert.ToString(arg,CultureInfo.InvariantCulture)).Split(new char[]{' ','\t','\r','\n'},StringSplitOptions.RemoveEmptyEntries));
            if(words.Count>0&&words[0].Equals("ofbdebug",StringComparison.OrdinalIgnoreCase))words.RemoveAt(0);
            if(words.Count!=1)return 0;return words[0].Equals("on",StringComparison.OrdinalIgnoreCase)?1:words[0].Equals("off",StringComparison.OrdinalIgnoreCase)?2:0;
        }
        private static int Command(object[] args)
        {int request=Parse(args);if(request==0){if(Pending==0){Pending=3;RequestGeneration=Bootstrap.Generation;}return 1;}Pending=request;RequestGeneration=Bootstrap.Generation;if(request==2)Suppress=true;return 0;}
        public static void Process()
        {
            int request=Pending;if(request==0)return;Pending=0;
            if(RequestGeneration!=Bootstrap.Generation){Suppress=false;return;}
            if(request==1){if(Enable())Bootstrap.Notify(Sim.ActiveActor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("OFBDEBUG activo. Registro persistente:\n{0}",LogPath),false);else Bootstrap.Notify(Sim.ActiveActor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("No se pudo abrir el registro OFBDEBUG: {0}",LastError),true);}
            else if(request==2){Disable("ofbdebug off");Bootstrap.Notify(Sim.ActiveActor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("OFBDEBUG desactivado. Registro conservado:\n{0}",(LogPath??global::Elanvr.OpenForBusiness.OFBLocalization.Text("No se creó un archivo."))),false);}
            else Bootstrap.Notify(Sim.ActiveActor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Usa ofbdebug on u ofbdebug off."),false);
        }
        public static bool Enable()
        {
            if(Active){Suppress=false;Write("CONTROL","DEBUG_ALREADY_ON");return true;}
            uint opened=0;string path=null;LastError=null;
            try{
                path=Simulator.CreateExportFile(ref opened,"OFBDebug_");
                if(opened==0||string.IsNullOrEmpty(path))throw new InvalidOperationException("La exportación nativa no devolvió un archivo válido.");
                Handle=opened;opened=0;LogPath=path;Sequence=0;Records.Clear();Active=true;Suppress=false;
                if(!Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<OFBDEBUG version=\"0.29.4\">\n"))return false;
                Write("CONTROL","DEBUG_ON; assembly="+typeof(Bootstrap).Assembly.FullName+"; file="+path+"; writer=native-export; engine-error-files=independent");
                OFBDebugSnapshot.Reset();Checkpoint("DEBUG_INITIAL_STATE",true);return Enabled;
            }catch(Exception ex){LastError=ex.ToString();Active=false;Suppress=false;return false;}
            finally{if(opened!=0)try{Simulator.CloseScriptErrorFile(opened);}catch{}if(!Active&&Handle!=0)CloseHandle();}
        }
        public static void Disable(string reason)
        {
            // Off still emits its own final control record, then all writes stop.
            if(Active){Suppress=false;Write("CONTROL","DEBUG_OFF; reason="+reason);Append("</OFBDEBUG>\n");}
            Active=false;Suppress=false;Records.Clear();CloseHandle();OFBDebugSnapshot.Reset();
        }
        public static void WorldQuit()
        {Pending=0;Disable("world quit");}
        public static void Checkpoint(string reason,bool full)
        {if(!Enabled)return;Write("CHECKPOINT",reason);try{OFBDebugSnapshot.Capture(full);}catch(Exception ex){Write("SNAPSHOT_ERROR",ex.ToString());}}
        private static string SimTime()
        {try{return Bootstrap.Now.ToString("0.###",CultureInfo.InvariantCulture);}catch{return "unavailable";}}
        public static void Write(string source,string message)
        {
            if(!Enabled)return;
            try{
                string row="<entry sequence=\""+(++Sequence).ToString(CultureInfo.InvariantCulture)+"\" localTime=\""+DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.fffzzz",CultureInfo.InvariantCulture)+"\" utc=\""+DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ",CultureInfo.InvariantCulture)+"\" simMinutes=\""+SimTime()+"\" generation=\""+Bootstrap.Generation+"\" source=\""+Escape(source)+"\">"+Escape(message)+"</entry>\n";
                Records.Enqueue(row);if(Writing)return;Writing=true;
                try{while(Enabled&&Records.Count>0)if(!Append(Records.Dequeue()))break;}
                finally{Writing=false;}
            }catch(Exception ex){Fail(ex.ToString());}
        }
        private static bool Append(string text)
        {
            if(Handle==0)return false;
            try{
                for(int start=0;start<text.Length;){char[] buffer=new char[8192];int count=Math.Min(8191,text.Length-start);text.CopyTo(start,buffer,0,count);buffer[count]='\0';if(!Simulator.AppendToScriptErrorFile(Handle,buffer))throw new InvalidOperationException("La escritura nativa del registro no se completó.");start+=count;}
                return true;
            }catch(Exception ex){Fail(ex.ToString());return false;}
        }
        private static void Fail(string error)
        {LastError=error;Active=false;Suppress=false;Records.Clear();CloseHandle();}
        private static void CloseHandle()
        {uint handle=Handle;Handle=0;if(handle!=0)try{if(!Simulator.CloseScriptErrorFile(handle))LastError="El juego no confirmó el cierre del registro.";}catch(Exception ex){LastError=ex.ToString();}}
        private static string Escape(string value)
        {
            StringBuilder result=new StringBuilder();string text=value??"NULL_STRING";
            for(int i=0;i<text.Length;i++){
                int code=text[i];if(code=='&'){result.Append("&amp;");continue;}if(code=='<'){result.Append("&lt;");continue;}if(code=='>'){result.Append("&gt;");continue;}if(code=='\"'){result.Append("&quot;");continue;}
                if(code>=0xd800&&code<=0xdbff&&i+1<text.Length&&text[i+1]>=0xdc00&&text[i+1]<=0xdfff){code=0x10000+((code-0xd800)<<10)+(text[++i]-0xdc00);}
                else if(code>=0xd800&&code<=0xdfff||code==0xfffe||code==0xffff||code<32&&code!='\t'&&code!='\r'&&code!='\n')code=0xfffd;
                if(code>126){result.Append("&#");result.Append(code.ToString(CultureInfo.InvariantCulture));result.Append(';');}else result.Append((char)code);
            }return result.ToString();
        }
    }
#if GAME
    // Read-only state deltas complement the fine-grained subsystem hooks.
    // They neither start interactions nor reserve, route, instantiate or pay.
    internal static class OFBDebugSnapshot
    {
        private static readonly Dictionary<string,string> Previous=new Dictionary<string,string>();
        private static double NextFull=-1;
        public static void Reset(){Previous.Clear();NextFull=-1;WorkbenchRobotDiagnostics.Reset();}
        private static void Row(string key,string value,bool full,List<string> seen)
        {seen.Add(key);string old;if(full||!Previous.TryGetValue(key,out old)||old!=value){Previous[key]=value;OFBDebug.Write("STATE",key+"; "+value);}}
        private static string Action(Sims3.Gameplay.Interactions.InteractionInstance action)
        {return action==null?"none":action.GetType().FullName+"; target="+action.Target+"; priority="+action.GetPriority()+"; autonomous="+action.Autonomous+"; cancellable="+action.CancellableByPlayer;}
        private static void CaptureLot(Sims3.Gameplay.Core.Lot lot,List<Sims3.Gameplay.Core.Lot> captured)
        {
            if(lot==null||captured.Contains(lot))return;captured.Add(lot);
            try{OFBDebug.Write("LOT_SNAPSHOT","lot="+lot.LotId);OFBDebug.Write("CHECKOUT_SNAPSHOT",CheckoutDiagnostics.Snapshot(lot));OFBDebug.Write("RESTAURANT_SNAPSHOT",RestaurantDiagnostics.Snapshot(lot));OFBDebug.Write("CLOTHING_SNAPSHOT",ClothingDiagnostics.Snapshot(lot));}
            catch(Exception ex){OFBDebug.Write("LOT_SNAPSHOT_ERROR","lot="+lot.LotId+"; "+ex);}
        }
        private static void CaptureAdditionalLots(List<Sims3.Gameplay.Core.Lot> captured)
        {
            // Free styling and fitting-room visits also work without BusinessData.
            if(Sim.ActiveActor!=null)CaptureLot(Sim.ActiveActor.LotCurrent,captured);
            foreach(Sims3.Gameplay.Objects.ElanvrBusiness.ClothingRack rack in Sims3.Gameplay.Queries.GetObjects<Sims3.Gameplay.Objects.ElanvrBusiness.ClothingRack>())if(rack!=null&&!rack.HasBeenDestroyed)CaptureLot(rack.LotCurrent,captured);
            foreach(Sims3.Gameplay.Objects.ElanvrBusiness.FittingBooth booth in Sims3.Gameplay.Queries.GetObjects<Sims3.Gameplay.Objects.ElanvrBusiness.FittingBooth>())if(booth!=null&&!booth.HasBeenDestroyed)CaptureLot(booth.LotCurrent,captured);
            foreach(Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair chair in Sims3.Gameplay.Queries.GetObjects<Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair>())if(chair!=null&&!chair.HasBeenDestroyed)CaptureLot(chair.LotCurrent,captured);
        }
        public static void Capture(bool full)
        {
            if(!OFBDebug.Enabled||!Bootstrap.Ready)return;double now=Bootstrap.Now;full=full||NextFull<0||now>=NextFull||now<NextFull-10;if(full)NextFull=now+10;
            WorkbenchRobotDiagnostics.Snapshot(full);
            List<string> seen=new List<string>();List<Sims3.Gameplay.Core.Lot> captured=new List<Sims3.Gameplay.Core.Lot>();int world=(int)GameUtils.GetCurrentWorld();
            Row("WORLD","world="+world+"; ready="+Bootstrap.Ready+"; actor="+(Sim.ActiveActor==null?"none":Sim.ActiveActor.ObjectId.ToString())+"; businesses="+Registry.Data.Businesses.Count+"; sessions="+Market.Sessions.Count+"; "+PurchaseInterestDiagnostics.Summary,full,seen);
            foreach(BusinessData b in Registry.Data.Businesses)if(b.World==world){
                try{
                    string key="BUSINESS; world="+b.World+"; lot="+b.LotId;Sims3.Gameplay.Core.Lot lot=Registry.Lot(b);Sims3.Gameplay.CAS.Household owner=Registry.Household(b);
                    Row(key,"name="+b.Name+"; owner="+b.OwnerHouseholdId+"; ownerSim="+b.OwnerSimId+"; open="+b.Open+"; onDuty="+b.StaffOnDuty+"; public="+b.PublicCommunity+"; remote="+b.RemoteManagement+"; autoHours="+b.AutomaticHours+"; hours="+b.OpenHour+"-"+b.CloseHour+"; funds="+(owner==null?"missing":owner.FamilyFunds.ToString())+"; revenue="+b.Revenue+"; stockExpenses="+b.StockExpenses+"; wageExpenses="+b.WageExpenses+"; profit="+b.Profit+"; ticketControlled="+b.TicketAdmissionEnabled+"; admissionEnabled="+b.AdmissionEnabled+"; admissionHourly="+b.AdmissionHourly+"; admissionBase="+b.AdmissionBaseRate+"; rank="+b.Rank+"; lastManagerScan="+b.LastManagerScan+"; lastManagerCheck="+b.LastManagerCheck,full,seen);
                    foreach(StaffData e in b.Employees)Row(key+"; STAFF="+e.SimId,"job="+e.Job+"; manager="+e.IsManager+"; mindStore="+e.ManagerMindStore+"; quit="+e.Quit+"; sentHome="+e.SentHome+"; onBreak="+e.OnBreak+"; unassigned="+e.Unassigned+"; wage="+e.HourlyWage+"; accrued="+e.UnpaidWages+"; worked="+e.WorkedMinutes+"; shift="+e.ShiftWorkedMinutes+"; restUntil="+(e.LastSentHomeMinutes+e.RestDurationMinutes)+"; breakUntil="+e.BreakUntil+"; satisfaction="+e.Satisfaction+"; uniform="+e.BusinessUniformId+"; register="+e.PreferredRegisterId,full,seen);
                    if(full)CaptureLot(lot,captured);
                }catch(Exception ex){OFBDebug.Write("BUSINESS_SNAPSHOT_ERROR","lot="+b.LotId+"; "+ex);}
            }
            foreach(BusinessSession session in Market.Sessions)if(!session.SituationExited&&session.Business!=null&&session.Business.World==world)foreach(VisitData visit in session.Customers){
                try{Row("VISIT; lot="+session.Business.LotId+"; sim="+visit.SimId,"phase="+visit.Phase+"; activity="+visit.Activity+"; completedActivities="+visit.CompletedActivities+"; basket="+visit.BasketCount+"; pending="+visit.Pending+"; paid="+visit.Completed+"; price="+(visit.Stock==null?0:visit.Stock.Price)+"; register="+visit.RegisterId+"; cashier="+visit.CashierSimId+"; failures="+visit.CheckoutFailures+"; nativeAction="+Action(visit.NativeAction)+"; deferredDeparture="+(visit.Departure==null||visit.Departure.Definition==null?"none":visit.Departure.Definition.GetType().FullName)+"; departureReceiptMatches="+(visit.Departure!=null&&visit.Departure.Receipt==visit.Receipt)+"; ticket="+visit.AdmissionTicket+"; admissionPending="+visit.AdmissionPending+"; next="+visit.NextAction,full,seen);}catch(Exception ex){OFBDebug.Write("VISIT_SNAPSHOT_ERROR",ex.ToString());}
            }
            foreach(Sims3.Gameplay.Objects.ElanvrBusiness.TicketMachine machine in Sims3.Gameplay.Queries.GetObjects<Sims3.Gameplay.Objects.ElanvrBusiness.TicketMachine>())if(machine!=null&&!machine.HasBeenDestroyed){
                Row("TICKET_MACHINE; object="+machine.ObjectId,"lot="+(machine.LotCurrent==null?0:machine.LotCurrent.LotId)+"; enabled="+machine.Enabled+"; configured="+machine.Configured+"; inWorld="+machine.InWorld+"; inUse="+machine.InUse+"; available="+machine.AvailableTo(null),full,seen);
            }
            foreach(Sims3.Gameplay.Objects.ElanvrBusiness.PetShopDisplay display in Sims3.Gameplay.Queries.GetObjects<Sims3.Gameplay.Objects.ElanvrBusiness.PetShopDisplay>())if(display!=null&&!display.HasBeenDestroyed){
                Sim animal=display.Animal==null||display.Animal.Pet==null?null:display.Animal.Pet.CreatedSim;
                Row("PET_DISPLAY; object="+display.ObjectId,"stocked="+display.Stocked+"; notForSale="+display.NotForSale+"; version="+display.SaleStateVersion+"; reserved="+display.ReservedBy+"; ready="+display.Ready+"; held="+PetOwnership.IsHeld(display.Animal)+"; pet="+(display.Animal==null?0:display.Animal.PetId)+"; parent="+(animal==null?"none":animal.Parent+"")+"; autonomyDisabled="+(animal!=null&&animal.Autonomy.AutonomyDisabled),full,seen);
            }
            foreach(Sim sim in Sims3.Gameplay.Queries.GetObjects<Sim>())if(sim!=null&&!sim.HasBeenDestroyed&&sim.SimDescription!=null){
                try{
                    StringBuilder text=new StringBuilder("name="+sim.FullName+"; lot="+(sim.LotCurrent==null?0:sim.LotCurrent.LotId)+"; position="+sim.Position+"; forward="+sim.ForwardVector+"; posture="+(sim.Posture==null?"none":sim.Posture.GetType().FullName)+"; exit="+sim.ExitReason+"; action="+Action(sim.CurrentInteraction)+"; carry="+(sim.CarryStateMachine==null?"none":sim.CarryStateMachine.Name)+"; rightHand="+sim.GetObjectInRightHand());
                    if(sim.InteractionQueue!=null){int index=0;foreach(Sims3.Gameplay.Interactions.InteractionInstance action in sim.InteractionQueue.InteractionList)text.Append("; queue[").Append(index++).Append("]=").Append(Action(action));}
                    Row("SIM; id="+sim.SimDescription.SimDescriptionId,text.ToString(),full,seen);
                }catch(Exception ex){OFBDebug.Write("SIM_SNAPSHOT_ERROR",ex.ToString());}
            }
            foreach(TalentData talent in new List<TalentData>(Registry.Data.Talents)){
                StringBuilder perks=new StringBuilder();if(talent.Perks!=null)for(int n=0;n<talent.Perks.Length;n++){if(n>0)perks.Append(",");perks.Append(talent.Perks[n]);}
                if(talent.PerkStudies!=null)foreach(PerkStudyData study in talent.PerkStudies)if(study!=null)Row("PERK_STUDY; learner="+talent.SimId+"; teacher="+study.Teacher+"; track="+study.Track,"level="+study.Level+"; exchanges="+study.CompletedExchanges,full,seen);
                Row("PERK_STATE; sim="+talent.SimId,"points="+talent.PerkPoints+"; levelsCashConnectionsPerceptionMotivationWholesale="+perks+"; influence="+talent.InfluencePoints+"; badgeBoostUntil="+talent.BadgeBoostUntil+"; moodBoostUntil="+talent.MoodBoostUntil+"; knownRelationships="+(talent.KnownRelationships==null?0:talent.KnownRelationships.Count),full,seen);
            }
            int stockIndex=0;foreach(StockData stock in Registry.Data.Stock){int index=stockIndex++;if(stock.World==world)Row("STOCK; index="+index+"; lot="+stock.LotId+"; display="+(stock.Display==null?"none":stock.Display.ObjectId.ToString())+"; name="+stock.Name,"removed="+stock.Removed+"; soldOut="+stock.SoldOut+"; clothing="+stock.Clothing+"; manufactured="+stock.Manufactured+"; price="+stock.Price,full,seen);}
            foreach(string key in new List<string>(Previous.Keys))if(!seen.Contains(key)){OFBDebug.Write("STATE_REMOVED",key+"; previous="+Previous[key]);Previous.Remove(key);}
            if(full){CaptureAdditionalLots(captured);OFBDebug.Write("BADGES_SNAPSHOT",TalentBadges.Dump());OFBDebug.Write("REMOVAL_SNAPSHOT",ModRemoval.DiagnosticStatus());}
        }
    }
#endif
}
