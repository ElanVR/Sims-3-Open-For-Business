using System;
using Sims3.Gameplay.Objects.FoodObjects;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Objects.Electronics;
using Sims3.Gameplay.Objects.Register;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Objects.RabbitHoles;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.HobbiesSkills;
using Sims3.Gameplay.RealEstate;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
    public static class Market
    {
        public static readonly SkillNames[] StaffSkills={SkillNames.Cooking,SkillNames.Charisma,SkillNames.Handiness,SkillNames.Athletic,SkillNames.Logic,SkillNames.Painting,SkillNames.Guitar};
        public static readonly List<BusinessSession> Sessions=new List<BusinessSession>();
        public static bool IsTerminal(GameObject obj) {return obj is BusinessRegister;}
        public static bool IsBusinessSign(GameObject obj){return obj is OpenClosedSign;}
        public static bool IsHomeBusiness(BusinessData b){Household h=Registry.Household(b);return h!=null&&h.LotHome==Registry.Lot(b);}
        public static int EmployeeCount(BusinessData b){int count=0;foreach(StaffData e in b.Employees)if(!e.Quit)count++;return count;}
        public static bool CanCheckout(VisitData v){return v!=null&&v.Business!=null&&Registry.Data.Businesses.Contains(v.Business)&&Register(v.Business)!=null&&BusinessPresentation.CanCompleteCheckout(v.Business.Open,v.Business.StaffOnDuty,v.Phase);}
        public static bool AllowRegisterWork(BusinessData b){BusinessSession session=Session(b,false);return b!=null&&(b.Open||(b.StaffOnDuty&&session!=null&&session.PendingCheckouts>0));}
        public static void SetPriceBand(BusinessData b,int band,bool all){int percent=BusinessPresentation.BandPercent(band,BusinessRules.WholesaleDiscount[WholesaleLevel(b)]);b.PricePercent=percent;if(all)foreach(StockData s in Registry.StockAt(b)){s.PricePercent=percent;s.CustomPrice=0;}}
        public static bool OwnsLot(Sim actor,Lot lot)
        {
            if(actor==null||actor.Household==null||lot==null)return false;
            if(lot==actor.LotHome)return true;
            PropertyData p=actor.Household.RealEstateManager==null?null:actor.Household.RealEstateManager.FindProperty(lot);
            return p!=null&&p.IsFullOwner&&p.World==GameUtils.GetCurrentWorld();
        }
        public static bool CanMark(GameObject obj)
        {

#if GAME
            if(SmallPetRetail.Habitat(obj))return SmallPetRetail.CanMark(obj);
            if(obj is MinorPet||obj is OFBWorkbench||obj is BusinessAnimationProp||obj is WorkbenchRobotBody)return false;CraftServo usedServo=obj as CraftServo;if(usedServo!=null&&usedServo.ServoCreatedId!=0)return false;WorkbenchRobotDock robotDock=obj as WorkbenchRobotDock;if(robotDock!=null&&!WorkbenchRobots.Packaged(robotDock))return false;WorkbenchArtifact unfinished=obj as WorkbenchArtifact;if(unfinished!=null&&(unfinished.InProgress||unfinished.User!=null||unfinished.Parent is OFBWorkbench))return false;
#endif
            if(obj is PetShopDisplay)return !obj.HasBeenDestroyed;
            if(PetShop.Fixture(obj))return false;
            if(obj is SalonChair||obj is SalonProp||obj is CommercialAwning||CommercialBusiness.Fixture(obj))return false;
            if(obj!=null&&ClothingRetail.IsFixture(obj))return ClothingRetail.IsRack(obj)&&!obj.HasBeenDestroyed;
            if(obj==null||obj.HasBeenDestroyed||obj is RestockSign||obj is CustomerBag||obj is Sim||obj is Lot||obj is RabbitHole||obj is ShoppingRegister||obj is ConsignmentRegister||IsBusinessSign(obj))return false;
            string type=obj.GetType().FullName;
            if(type.Contains("Mailbox")||type.Contains("Terrain")||type.Contains("Marker")||type.Contains("Spawner"))return false;
            if(obj.Product==null && !(obj is ServingContainer)&&!(obj is Ingredient))return false;
            // Personal inventory portability is not a merchandise requirement:
            // native family inventory accepts ordinary catalog objects without ItemComp.
            if(obj is ICanNotAddToFamilyInventory && obj.ItemComp==null)return false;
            return Math.Max(obj.Value,obj.Cost)>0&&(obj.Inventory==null||obj.Inventory.IsEmpty);
        }
        public static bool IsCrafted(GameObject obj)
        {
            string type=obj.GetType().FullName;
            return obj is GameObject.IDoNotDuplicateOnClone || obj is ServingContainer || obj is Ingredient || obj.SculptureComponent!=null || obj is IHasCustomPrice || type.Contains("Crafted")||type.Contains("Invention")||type.Contains("Wildflower")||type.Contains("Harvest")||type.Contains("WrittenBook");
        }
        public static BusinessData Create(Sim actor,Lot lot,BusinessKind kind,string name)
        {
            BusinessData publicShop=Registry.At(lot);if(publicShop!=null&&publicShop.PublicCommunity&&OwnsLot(actor,lot))Unregister(publicShop);
            if(!OwnsLot(actor,lot)||Registry.At(lot)!=null)return null;
            BusinessData b=new BusinessData();b.World=(int)GameUtils.GetCurrentWorld();b.LotId=lot.LotId;
            b.OwnerHouseholdId=actor.Household.HouseholdId;b.OwnerSimId=actor.SimDescription.SimDescriptionId;b.Kind=kind;b.MixedServicesVersion=1;b.AdmissionEnabled=kind==BusinessKind.Venue;b.Name=name;b.LastTick=Bootstrap.Now;
            bool another=false;foreach(BusinessData old in Registry.Data.Businesses)if(old.OwnerSimId==b.OwnerSimId&&!old.PublicCommunity)another=true;
            Registry.Data.Businesses.Add(b);BusinessMemories.Opened(b,another);BindLot(b);OpenClosedSign.RefreshLot(lot,true);Bootstrap.Notify(actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Has registrado {0}. Los servicios se reconocen por la mercancía, el podio y las estaciones del solar. Asigna los puestos y abre al público.",name),false);return b;
        }
        public static void BindLot(BusinessData b)
        {Lot lot=Registry.Lot(b);if(lot==null)return;Bootstrap.Bind(lot);foreach(GameObject obj in lot.GetObjects<GameObject>())Bootstrap.Bind(obj);}
        public static StockData Mark(BusinessData b,GameObject obj)
        {

#if GAME
            if(SmallPetRetail.Habitat(obj))return SmallPetRetail.Mark(b,obj);
#endif
            if(obj is PetShopDisplay)return PetShop.Mark(b,(PetShopDisplay)obj);
            if(ClothingRetail.IsRack(obj))return ClothingRetail.Mark(b,obj);
            bool bundledRobot=false;
#if GAME
            bundledRobot=WorkbenchRobots.Packaged(obj);
#endif
            if(b==null||!CanMark(obj)||!obj.InWorld||obj.LotCurrent!=Registry.Lot(b)||Registry.StockFor(obj)!=null||obj.UseCount!=0||(!bundledRobot&&!(obj is PreparedFood)&&obj.GetContainedObjectList<GameObject>(obj.GetContainmentSlots()).Count>0))return null;
            StockData s=new StockData();s.World=b.World;s.LotId=b.LotId;s.Display=obj;s.Position=obj.Position;s.Forward=obj.ForwardVector;s.Parent=obj.Parent as GameObject;s.Name=obj.CatalogName;
            if(s.Parent!=null)foreach(Slot slot in s.Parent.GetContainmentSlots())if(s.Parent.GetContainedObject(slot)==obj){s.ParentSlot=slot;break;}

#if GAME
            FoodRestock.Capture(s,obj);CraftedRestock.Capture(s,obj);
#endif
            s.Manufactured=IsCrafted(obj);s.Value=Math.Max(1,s.Manufactured?obj.Value:obj.Cost);s.PricePercent=b.PricePercent;
            if(!s.Manufactured) {
                GameObject sample=null;
                try{sample=obj.Clone() as GameObject;}
                catch(ResetException){throw;}
                catch(Exception ex){Bootstrap.Error("Mark.CloneTemplate",ex);}
                if(sample==null||sample==obj||sample is FailureObject) {if(sample!=null&&sample!=obj)sample.Destroy();s.Manufactured=true;}
                else {sample.RemoveFromWorld();Household.GetPersistGroup().AttachObject(sample);s.Template=sample;}
            }
            CustomerProductSelection.Describe(s);Registry.Data.Stock.Add(s);Bootstrap.Bind(obj);return s;
        }
        public static BusinessRegister Register(BusinessData b)
        {Lot lot=b==null?null:Registry.Lot(b);if(lot==null)return null;foreach(BusinessRegister r in lot.GetObjects<BusinessRegister>())if(!r.HasBeenDestroyed&&r.Parent is Counter)return r;return null;}
        public static BusinessRegister Register(BusinessData b,Sim cashier)
        {Lot lot=b==null?null:Registry.Lot(b);if(lot==null||cashier==null)return null;ulong id=cashier.SimDescription.SimDescriptionId;StaffData employee=b.Employee(id);BusinessRegister free=null,preferred=null;foreach(BusinessRegister r in lot.GetObjects<BusinessRegister>())if(!r.HasBeenDestroyed&&r.Parent is Counter){bool occupied=r.HasCashier;if(occupied&&r.CashierSimId==id)return r;if(!occupied){if(employee!=null&&employee.PreferredRegisterId==r.ObjectId.Value)preferred=r;bool reserved=false;foreach(StaffData other in b.Employees)if(other.SimId!=id&&!other.Quit&&!other.SentHome&&other.PreferredRegisterId==r.ObjectId.Value){reserved=true;break;}if(!reserved&&free==null)free=r;}}return preferred??free;}
        public static BusinessRegister RegisterFor(VisitData v,Sim cashier)
        {BusinessRegister r=v==null?null:GameObject.GetObject(new ObjectGuid(v.RegisterId)) as BusinessRegister;return r!=null&&!r.HasBeenDestroyed&&r.Parent is Counter&&r.LotCurrent==Registry.Lot(v.Business)&&cashier!=null&&r.HasCashier&&r.CashierSimId==cashier.SimDescription.SimDescriptionId?r:null;}
        public static void ReleaseRegisters(BusinessData b,ulong id){Lot lot=b==null?null:Registry.Lot(b);if(lot!=null)foreach(BusinessRegister r in lot.GetObjects<BusinessRegister>())r.Release(id);}
        public static BusinessSession Session(BusinessData b,bool create)
        {
            foreach(BusinessSession s in Sessions)if(s.Business==b&&!s.SituationExited)return s;
            if(!create)return null;Lot lot=Registry.Lot(b);if(lot==null)return null;
            BusinessSession added=new BusinessSession(b,lot);Sessions.Add(added);return added;
        }
        public static bool OwnsBusinessProperty(BusinessData b){Household h=Registry.Household(b);Lot lot=Registry.Lot(b);if(b!=null&&b.PublicCommunity)return ClothingCommunity.Unowned(lot);if(h==null||lot==null)return false;
            // 0.38.36: an evicted household (no home in town) no longer holds its business, whatever lot it is on. Not while
            // travelling: a household away on vacation keeps its businesses.
            if(h.LotHome==null&&!GameStates.IsOnVacation&&!GameStates.IsTravelling&&GameStates.TravelHousehold!=h)return false;if(h.LotHome==lot)return true;PropertyData p=h.RealEstateManager==null?null:h.RealEstateManager.FindProperty(lot);return p!=null&&p.IsFullOwner&&p.World==GameUtils.GetCurrentWorld();}
        public static VisitData Visit(Sim customer)
        {
            if(customer==null)return null;VisitData local=Visit(customer,Registry.At(customer.LotCurrent));if(local!=null)return local;
            // Arrival and outstanding escrow still reserve this Sim globally.
            foreach(BusinessSession s in Sessions)if(!s.SituationExited&&s.Business!=null&&s.Business.World==(int)GameUtils.GetCurrentWorld()){VisitData v=s.Find(customer.SimDescription.SimDescriptionId);if(v!=null)return v;}return null;
        }
        public static VisitData Visit(Sim customer,BusinessData business)
        {if(customer==null||business==null||business.World!=(int)GameUtils.GetCurrentWorld())return null;BusinessSession session=Session(business,false);return session==null?null:session.Find(customer.SimDescription.SimDescriptionId);}
        public static bool SetOpen(BusinessData b,bool open)
        {
            if(b==null)return false;if(b.Open==open){OpenClosedSign.RefreshLot(Registry.Lot(b),false);return true;}
            if(open) {
                if(Registry.Household(b)==null||Registry.Lot(b)==null)return false;
                MixedBusinessRules.Migrate(b);
                // Each service checks its own equipment; one incomplete service cannot close the others.
                b.EnsureCashHistory(Bootstrap.Now,Registry.Lot(b).IsResidentialLot);b.Open=true;b.LastTick=Bootstrap.Now;b.SessionStarted=Bootstrap.Now;Session(b,true);b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Apertura"),0);
            } else { b.Open=false;SalonService.Close(b);BusinessSession s=Session(b,false);if(s!=null)s.CloseToCustomers();b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Cierre al pÃºblico"),0); }
            OpenClosedSign.RefreshLot(Registry.Lot(b),false);return true;
        }
        public static void SendEmployeeHome(BusinessData b,StaffData e)
        {if(b==null||e==null)return;SimDescription d=SimDescription.Find(e.SimId);Sim sim=d==null?null:d.CreatedSim;EmployeeManagement.RestoreUniform(sim,e);if(!e.SentHome&&e.ShiftWorkedMinutes>0){e.LastSentHomeMinutes=Bootstrap.Now;e.RestDurationMinutes=SignRules.RestMinutes(sim==null||sim.MoodManager==null?0:sim.MoodManager.MoodValue,e.HourlyWage,FairWage(d));e.RestRecorded=true;}SettleWage(b,e);e.SentHome=true;e.OnBreak=false;e.AutomaticNeedBreak=false;e.ShiftWorkedMinutes=0;BusinessSession session=Session(b,false);if(session!=null)session.ReleaseEmployee(e.SimId);EmployeeDeparture.Send(sim,e.SimId);}
        public static void DismissStaff(BusinessData b)
        {foreach(StaffData e in b.Employees)if(!e.Quit)SendEmployeeHome(b,e);b.StaffOnDuty=false;if(!b.Open){BusinessSession session=Session(b,false);if(session!=null)session.Exit();}}
        public static int CallStaff(BusinessData b)
        {
            if(b==null||!Registry.Data.Businesses.Contains(b)||!OwnsBusinessProperty(b))return 0;int called=0;string unavailable="";
            foreach(StaffData e in b.Employees)if(!e.Quit&&(e.SentHome||!b.StaffOnDuty)){
                SimDescription d=SimDescription.Find(e.SimId);if(d==null||d.IsDead||d.Household==null)continue;
                EmployeeEmployment.Ensure(b,e);double rest=SignRules.RemainingRest(e,Bootstrap.Now);Sim sim=d.CreatedSim;
                string reason=rest>0?global::Elanvr.OpenForBusiness.OFBLocalization.Text("necesita descansar {0} min mÃ¡s",Math.Ceiling(rest)):d.AssignedRole!=null||(sim!=null&&sim.Occupation!=null&&sim.Occupation.IsAtWork)?global::Elanvr.OpenForBusiness.OFBLocalization.Text("estÃ¡ cumpliendo otro trabajo"):null;
                if(reason==null&&EmployeeFeelings.StaysHome(b,e,d)){e.SentHome=true;reason=global::Elanvr.OpenForBusiness.OFBLocalization.Text("hoy no quiere venir; súbele el sueldo o mejora vuestra relación");}
                if(reason!=null){unavailable+=(unavailable.Length==0?"":"\n")+d.FullName+": "+reason+".";continue;}
                e.SentHome=false;e.OnBreak=false;e.AutomaticNeedBreak=false;e.RestRecorded=false;e.ShiftWorkedMinutes=0;e.Arriving=ArrivalNeeds.Comes(sim,b);called++;
            }
            if(called>0){b.StaffOnDuty=true;BusinessSession s=Session(b,true);if(s!=null)s.WakeStaff();b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Convocar empleados: {0}",called),0);}
            if(unavailable.Length>0)Bootstrap.Notify(Registry.Owner(b),unavailable,true);return called;
        }
        public static void Tick()
        {
            ProcessReturns();
            CustomerBasket.ExpireAbandoned(Bootstrap.Now);
            // 0.38.38: every lookup skips removed stock, but the entries stayed in the save for good, still pointing at
            // destroyed displays, signs and shelves (NRaas ErrorTrap: hundreds of stale references after a long game).
            Registry.Data.Stock.RemoveAll(delegate(StockData s){return s==null||s.Removed;});
            EmployeeOccupation.Reconcile();
            double now=Bootstrap.Now;
            foreach(BusinessData b in new List<BusinessData>(Registry.Data.Businesses)) {
                if(b.World!=(int)GameUtils.GetCurrentWorld())continue;
                Lot lot=Registry.Lot(b);Household owner=Registry.Household(b);
                if(b.PublicCommunity){double elapsed=BusinessRules.TickElapsed(now,b.LastTick);b.LastTick=now;ClothingCommunity.Tick(b,now,elapsed);continue;}
                // 0.38.36: a deleted owning household leaves nobody to inherit: the business ends (BusinessSuccession).
                if(lot!=null&&owner==null&&!BusinessSuccession.Away){BusinessSuccession.End(b,"household_gone");continue;}
                if(lot==null){if(b.Open)SetOpen(b,false);DismissStaff(b);continue;}
                if(!OwnsBusinessProperty(b)){BusinessSuccession.End(b,"property_lost");continue;}
                if(!BusinessSuccession.Check(b,owner))continue;BusinessSuccession.ReleaseFamilyStaff(b);
                EmployeeEmployment.Maintain(b);EmployeeDeparture.Tick(b,lot,now);CustomerSendHome.Tick(b,lot,now);BusinessManagers.Migrate(b);EmployeeZombies.Lift(b);
                Sim actor=Registry.Owner(b);bool present=BusinessManagers.OwnerPresent(b);
                bool manager=BusinessManagers.HasAssignedManager(b);
                if(b.AutomaticHours) {
                    int plan=BusinessScheduleRules.Decide(b,now,present||manager);
                    if((plan&BusinessScheduleRules.CloseNow)!=0)SetOpen(b,false);
                    if((plan&BusinessScheduleRules.OpenNow)!=0&&!SetOpen(b,true))plan&=~BusinessScheduleRules.CallNow;
                    if((plan&BusinessScheduleRules.CallNow)!=0)CallStaff(b);
                }
                OpenClosedSign.RefreshLot(lot,false);double dt=BusinessRules.TickElapsed(now,b.LastTick);b.LastTick=now;
                CustomerLoyalty.Tick(b,lot,now);
                CustomerAward.Deliver(b);FirstSimoleonReward.Deliver(b);
                if(!b.Open&&!b.StaffOnDuty){BusinessSession dining=Session(b,false);if(dining==null||dining.DiningParties.Count==0)continue;}
                if(!present&&!manager) {SetOpen(b,false);DismissStaff(b);Bootstrap.Notify(actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("El negocio cerrÃ³: falta alguien del hogar propietario o un gerente autorizado."),false);continue;}
                BusinessSession session=Session(b,true);if(session!=null)session.Tick(now,dt);
                if(b.AutomaticHours&&b.ScheduleDismiss&&!b.Open&&session!=null&&session.PendingCheckouts==0&&session.DiningParties.Count==0){b.ScheduleDismiss=false;DismissStaff(b);}
                b.AwardRank(Registry.Talents(b.OwnerSimId));
                if(b.AutoRestock&&session!=null&&session.HasWorker(StaffJob.Restock))foreach(StockData stock in Registry.StockAt(b))if(BusinessSession.CanRestock(stock,null))session.RequestRestock(stock);
            }
            Sessions.RemoveAll(delegate(BusinessSession s){return s.SituationExited;});
        }
        public static void Recover()
        {
            Sessions.Clear();
            foreach(Situation situation in new List<Situation>(Situation.sAllSituations)){BusinessSession session=situation as BusinessSession;if(session==null||session.SituationExited)continue;
                RecoverSessionRegistry(session);
                if(session.Business==null||!Registry.Data.Businesses.Contains(session.Business)||session.Business.World!=(int)GameUtils.GetCurrentWorld()||Sessions.Exists(delegate(BusinessSession other){return other.Business==session.Business;})){session.Exit();continue;}
                session.RecoverOnLoad();Sessions.Add(session);
            }
            foreach(BusinessData b in Registry.Data.Businesses) {
                if(b.World!=(int)GameUtils.GetCurrentWorld())continue;
                b.LastTick=Bootstrap.Now; // preserve independent public/staff states; no load-screen wages
                MixedBusinessRules.Migrate(b);BusinessManagers.Migrate(b);b.LastManagerScan=-1;
                foreach(StaffData e in b.Employees)if(e.OnBreak&&e.BreakUntil<Bootstrap.Now)e.OnBreak=false;
            }
            foreach(StockData s in Registry.Data.Stock)if(!s.Removed&&s.World==(int)GameUtils.GetCurrentWorld()) {

#if GAME
                if(s.SmallPet!=null){SmallPetRetail.Recover(s);continue;}
                if(s.Stored){s.Sign=null;continue;} // ShopFixtures.Tick checks it against the inventory of its display
#endif
                if(s.Pets){PetShop.RecoverStock(s);continue;}
                if(s.Clothing){ClothingRetail.RecoverStock(s);continue;}
                if(s.Template!=null&&s.Template.HasBeenDestroyed)s.Template=null;
                if(s.Template!=null){if(s.TemplatePreviewActive){if(s.Template.InWorld){World.ObjectSetColorTint(s.Template.ObjectId,1,1,1,0);World.ObjectSetOpacity(s.Template.ObjectId,1,0);}s.Template.SetPosition(s.TemplatePreviewPosition);s.Template.SetForward(s.TemplatePreviewForward);if(s.TemplatePreviewFootprints!=null)foreach(uint footprint in s.TemplatePreviewFootprints)s.Template.EnableFootprint(footprint);s.TemplatePreviewActive=false;}if(s.Template.InWorld)s.Template.RemoveFromWorld();}
                if(s.Available)Bootstrap.Bind(s.Display);
                else if(s.SoldOut){if(s.Sign!=null&&!s.Sign.HasBeenDestroyed&&!(s.Sign is RestockSign)){s.Sign.Destroy();s.Sign=null;}if(s.Sign==null||s.Sign.HasBeenDestroyed)MakeSign(s);if(s.Sign!=null)Bootstrap.Bind(s.Sign);}
                else s.Removed=true; // item deleted in Build/Buy; never recreate or charge
            }
        }
        // Old releases omitted the assembly's static-persistence declaration.
        // A native situation may still retain the complete business graph. Adopt
        // that exact graph only when its original lot and ownership still agree.
        private static void RecoverSessionRegistry(BusinessSession session)
        {
            BusinessData business=session.Business;
            if(business==null||business.World!=(int)GameUtils.GetCurrentWorld()||business.LotId==0)return;
            Lot lot=Registry.Lot(business);if(lot==null||session.Lot!=lot)return;
            if(!Registry.Data.Businesses.Contains(business)){
                foreach(BusinessData current in Registry.Data.Businesses)if(current.World==business.World&&current.LotId==business.LotId)return;
                Household owner=Registry.Household(business);
                if(owner==null||business.PublicCommunity&&owner!=Household.NpcHousehold||!OwnsBusinessProperty(business))return;
                Registry.Data.Businesses.Add(business);
                Bootstrap.Trace("PERSISTENCE_SESSION_RECOVERED; lot="+business.LotId+"; public="+business.PublicCommunity+"; employees="+business.Employees.Count);
            }
            if(session.Customers==null)return;
            foreach(VisitData visit in session.Customers)if(visit!=null&&visit.Business==business){
                RecoverSessionStock(business,visit.Stock);RecoverSessionStock(business,visit.SuggestedClothingStock);RecoverSessionStock(business,visit.ClothingTriedStock);
                if(visit.Basket!=null)foreach(StockData stock in visit.Basket)RecoverSessionStock(business,stock);
                if(visit.BasketItems!=null)foreach(BasketItem item in visit.BasketItems)if(item!=null)RecoverSessionStock(business,item.Stock);
            }
        }
        private static void RecoverSessionStock(BusinessData business,StockData stock)
        {
            if(stock==null||stock.Removed||stock.World!=business.World||stock.LotId!=business.LotId||Registry.Data.Stock.Contains(stock))return;
            foreach(StockData current in Registry.Data.Stock)if(!current.Removed&&current.World==stock.World&&current.LotId==stock.LotId&&
                (stock.Display!=null&&current.Display==stock.Display||stock.Sign!=null&&current.Sign==stock.Sign))return;
            Registry.Data.Stock.Add(stock);
        }
        public static void Stop() {try{BusinessSession.ReleaseAll();}finally{Sessions.Clear();}}
        public static int CostToRestock(StockData s)
        {BusinessData b=Registry.ForStock(s);return s==null||b==null?0:s.Clothing?ClothingRules.WholesaleUnitCost(1-BusinessRules.WholesaleDiscount[WholesaleLevel(b)]/100.0):BusinessRules.RestockCost(s.Value,WholesaleLevel(b));}
        public static int WholesaleLevel(BusinessData b){if(b==null)return 0;int level=Registry.Talents(b.OwnerSimId).Perks[(int)PerkTrack.Wholesale];Lot lot=Registry.Lot(b);if(lot!=null)foreach(Sim sim in lot.GetSims())if(Registry.Owns(sim,b)||b.Employee(sim.SimDescription.SimDescriptionId)!=null)level=Math.Max(level,Registry.Talents(sim.SimDescription.SimDescriptionId).Perks[(int)PerkTrack.Wholesale]);return level;}
        public static bool Restock(StockData s,Sim worker,GameObject replacement)
        {

#if GAME
            if(s!=null&&s.SmallPet!=null)return SmallPetRetail.Restock(s,worker,false);
#endif
            if(s!=null&&s.Pets)return PetShop.Restock(s,worker);
            if(s!=null&&s.Clothing)return ClothingRetail.Restock(s,worker);
            BusinessData b=Registry.ForStock(s);if(b==null||s.Removed||!s.SoldOut||worker==null||(!Registry.Owns(worker,b)&&b.Employee(worker.SimDescription.SimDescriptionId)==null)||!OwnsBusinessProperty(b))return false;
            Household owner=Registry.Household(b);if(owner==null)return false;
            GameObject obj=replacement;int cost=0;bool matchingFood=false,matchingCraft=false,harvest=false;
#if GAME
            harvest=HarvestRestock.Needed(s)&&HarvestRestock.Matches(s,worker,obj);
            if(s.Manufactured&&FoodRestock.Applies(s)&&!harvest){if(obj==null)obj=FoodRestock.Find(s,worker);if(!FoodRestock.Matches(s,worker,obj))return false;matchingFood=true;}
            if(CraftedRestock.Applies(s)){if(obj==null)obj=CraftedRestock.Find(s,worker);if(!CraftedRestock.Matches(s,worker,obj))return false;matchingCraft=true;}
#endif

            if(s.Manufactured) {if(obj==null||obj.HasBeenDestroyed||!CanMark(obj)||obj.UseCount>0||(!matchingFood&&!matchingCraft&&s.Name!=obj.CatalogName)||Registry.StockFor(obj)!=null)return false;Inventory inv=Inventory.ParentInventory(obj);if(!matchingCraft&&inv!=worker.Inventory&&inv!=owner.SharedFamilyInventory.Inventory&&obj.LotCurrent!=Registry.Lot(b))return false;}
            else {cost=CostToRestock(s);if(owner.FamilyFunds<cost||s.Template==null||s.Template.HasBeenDestroyed)return false;obj=CloneTemplateForRestock(s);if(obj==null||obj==s.Template||obj is FailureObject){if(obj!=null&&obj!=s.Template)obj.Destroy();return false;}}
            Inventory prior=Inventory.ParentInventory(obj);Vector3 oldPosition=obj.Position,oldForward=obj.ForwardVector;GameObject oldParent=obj.Parent as GameObject;Slot oldSlot=default(Slot);if(oldParent!=null)foreach(Slot slot in oldParent.GetContainmentSlots())if(oldParent.GetContainedObject(slot)==obj){oldSlot=slot;break;}
            if(prior!=null&&!prior.TryToRemove(obj)){if(!s.Manufactured)obj.Destroy();return false;}
            bool placed=Place(s,obj);
            if(!placed) {if(prior!=null)prior.TryToMove(obj);else if(!s.Manufactured)obj.Destroy();else{if(oldParent!=null&&!oldParent.HasBeenDestroyed) obj.ParentToSlot(oldParent,oldSlot);else {obj.SetPosition(oldPosition);obj.SetForward(oldForward);obj.AddToWorld();}}return false;}
            if(cost>0){owner.ModifyFamilyFunds(-cost);b.StockExpenses+=cost;b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("ReposiciÃ³n: {0}",s.Name),-cost);}
            if(s.Sign!=null&&!s.Sign.HasBeenDestroyed)s.Sign.Destroy();s.Sign=null;s.Display=obj;s.SoldOut=false;
            World.ObjectSetColorTint(obj.ObjectId,1,1,1,0);World.ObjectSetOpacity(obj.ObjectId,1,0);
            TalentBadges.Completed(worker,BadgeKind.Restock);

#if GAME
            // The price follows the quality of the unit now on sale.
            if(harvest){s.Value=Math.Max(1,obj.Value);s.BoughtWholesale=false;s.WholesalePurchaseCost=0;Bootstrap.Trace("HARVEST_RESTOCK; product="+s.Name+"; value="+s.Value);}
            if(matchingFood)FoodRestock.Capture(s,obj);CraftedRestock.Capture(s,obj);
#endif
            Bootstrap.Bind(obj);return true;
        }
        public static bool EnsurePublicTemplate(StockData stock)
        {
            BusinessData business=Registry.ForStock(stock);if(!PublicRetail.Eligible(business)||stock==null||stock.Clothing||stock.Pets||!stock.Available)return false;

#if GAME
            if(stock.SmallPet!=null)return true;
#endif
            if(stock.Template!=null&&!stock.Template.HasBeenDestroyed)return true;
            GameObject original=stock.Display;if(original is GameObject.IDoNotDuplicateOnClone)return false;
            GameObject sample=null;
            try{sample=original.Clone() as GameObject;if(sample==null||sample==original||sample.HasBeenDestroyed||sample is FailureObject)return false;sample.RemoveFromWorld();PreparedFood food=sample as PreparedFood;if(food!=null)food.RemoveSpoilageAlarm();Household.GetPersistGroup().AttachObject(sample);stock.Template=sample;return true;}
            catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PublicRetail.Template",ex);return false;}
            finally{if(sample!=null&&sample!=original&&sample!=stock.Template&&!sample.HasBeenDestroyed)sample.Destroy();}
        }
        public static bool RestockPublic(StockData stock)
        {
#if GAME
            if(stock!=null&&stock.SmallPet!=null)return SmallPetRetail.Restock(stock,null,true);
#endif

            BusinessData business=Registry.ForStock(stock);
            if(!PublicRetail.Eligible(business)||stock==null||stock.Removed||stock.Clothing||stock.Pets||!stock.SoldOut||PublicRetail.Pending(stock)||stock.Template==null||stock.Template.HasBeenDestroyed)return false;
            GameObject replacement=null;bool placed=false;
            try{
                replacement=CloneTemplateForRestock(stock);if(replacement==null||replacement==stock.Template||replacement.HasBeenDestroyed||replacement is FailureObject)return false;
                if(!Place(stock,replacement))return false;
                if(stock.Sign!=null&&!stock.Sign.HasBeenDestroyed)stock.Sign.Destroy();stock.Sign=null;stock.Display=replacement;stock.SoldOut=false;stock.PublicRestockAt=0;placed=true;
                World.ObjectSetColorTint(replacement.ObjectId,1,1,1,0);World.ObjectSetOpacity(replacement.ObjectId,1,0);DisplayFood.Sync(replacement as PreparedFood);Bootstrap.Bind(replacement);return true;
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PublicRetail.Restock",ex);return false;}
            finally{if(!placed&&replacement!=null&&replacement!=stock.Template&&!replacement.HasBeenDestroyed)replacement.Destroy();}
        }
        private static GameObject CloneTemplateForRestock(StockData stock){GameObject template=stock.Template;bool preview=stock.TemplatePreviewActive;if(preview){if(stock.TemplatePreviewFootprints!=null)foreach(uint footprint in stock.TemplatePreviewFootprints)template.EnableFootprint(footprint);if(template.InWorld){World.ObjectSetColorTint(template.ObjectId,1,1,1,0);World.ObjectSetOpacity(template.ObjectId,1,0);}}try{return template.Clone() as GameObject;}finally{if(preview){if(stock.TemplatePreviewFootprints!=null)foreach(uint footprint in stock.TemplatePreviewFootprints)template.DisableFootprint(footprint);if(template.InWorld){World.ObjectSetColorTint(template.ObjectId,1,1,0.15f,0);World.ObjectSetOpacity(template.ObjectId,0.4f,0);}}}}
        public static bool PlaceStock(StockData s,GameObject obj){return Place(s,obj);}
        private static bool Place(StockData s,GameObject obj)
        {
#if GAME
            if(s.Stored)return ShopStorage.Return(s,obj);
#endif
            GameObject sign=s.Sign;bool hide=sign!=null&&sign!=obj&&!sign.HasBeenDestroyed&&(sign.InWorld||sign.Parent!=null),shown=hide&&sign.InWorld;
            // A hidden sign (bulk produce bin) is out of world but still holds the slot: free it too.
            if(hide){sign.UnParent();if(shown)sign.RemoveFromWorld();}
            bool placed=false;
            try{
                if(s.Parent!=null){if(s.Parent.HasBeenDestroyed||s.Parent.LotCurrent!=Registry.Lot(Registry.ForStock(s))||s.Parent.GetContainedObject(s.ParentSlot)!=null)return false;if(!obj.ParentToSlot(s.Parent,s.ParentSlot))return false;obj.AddToWorld();obj.SetForward(s.Forward);placed=obj.LotCurrent==Registry.Lot(Registry.ForStock(s));if(placed){CommercialBusiness.PlacedVehicle(s,obj);DisplayFood.Sync(obj as PreparedFood);}return placed;}
                obj.SetPosition(s.Position);obj.SetForward(s.Forward);
                if(!(obj is RestockSign)&&!World.TestObjectPlacement(obj.ObjectId,TestObjectPlacementBooleans.None,s.Position))return false;
                obj.AddToWorld();placed=obj.LotCurrent==Registry.Lot(Registry.ForStock(s));if(placed&&obj is RoomConnectionObject)obj.DoPostReachingValidSpatialConfiguration();return placed;
            }finally{if(hide&&!placed){if(s.Parent!=null&&!s.Parent.HasBeenDestroyed)sign.ParentToSlot(s.Parent,s.ParentSlot);else{sign.SetPosition(s.Position);sign.SetForward(s.Forward);}if(shown)sign.AddToWorld();}}
        }
        public static bool TakeForBasket(VisitData visit,StockData stock)
        {
            if(visit==null||visit.DiningParty!=null||visit.Activity==CustomerActivity.Styling&&visit.Pending||visit.Completed||stock==null||stock.Clothing||stock.Pets||ClothingRetail.IsFixture(stock.Display)||!stock.Available||Registry.ForStock(stock)!=visit.Business)return false;

#if GAME
            if(stock.SmallPet!=null)return SmallPetRetail.Take(visit,stock);
#endif
            BusinessSession session=Session(visit.Business,false);GameObject obj=stock.Display;if(session==null||session.IsReserved(stock,visit)||obj.UseCount>0)return false;

#if GAME
            FoodRestock.Capture(stock,obj);CraftedRestock.Capture(stock,obj);WorkbenchRobots.Suspend(obj);
#endif
#if GAME
            if(stock.Stored)
            {
                BasketItem stored=new BasketItem{Stock=stock,Object=obj,Price=CustomerBehaviour.OfferedPrice(visit,stock),OwnerHouseholdId=visit.Business.OwnerHouseholdId,Refund=CostToRestock(stock)};
                if(!ShopStorage.Take(stock))return false;if(obj.InWorld)obj.RemoveFromWorld();DisplayFood.Sync(obj as PreparedFood);Household.GetPersistGroup().AttachObject(obj);stock.Display=null;stock.SoldOut=true;
                if(visit.BasketItems==null)visit.BasketItems=new List<BasketItem>();visit.BasketItems.Add(stored);if(!visit.Basket.Contains(stock))visit.Basket.Add(stock);visit.Stock=null;ShopFixtures.Schedule();return true;
            }
#endif
            stock.Position=obj.Position;stock.Forward=obj.ForwardVector;stock.Parent=obj.Parent as GameObject;
            if(stock.Parent!=null)foreach(Slot slot in stock.Parent.GetContainmentSlots())if(stock.Parent.GetContainedObject(slot)==obj){stock.ParentSlot=slot;break;}
            stock.SignVariant=stock.Parent is Counter?"Counter":stock.Parent!=null?"Shelf":obj.Product!=null&&obj.Product.IsWallObject?"Wall":obj.GetType().Name.Contains("Ceiling")?"Ceiling":"Floor";
            BasketItem unit=new BasketItem{Stock=stock,Object=obj,Price=CustomerBehaviour.OfferedPrice(visit,stock),OwnerHouseholdId=visit.Business.OwnerHouseholdId,Refund=CostToRestock(stock)};
            if(obj.Parent!=null&&!obj.UnParent())return false;if(obj is RoomConnectionObject)obj.DoPreLeavingValidSpatialConfiguration();obj.RemoveFromWorld();DisplayFood.Sync(obj as PreparedFood);Household.GetPersistGroup().AttachObject(obj);stock.Display=null;stock.SoldOut=true;
            if(visit.BasketItems==null)visit.BasketItems=new List<BasketItem>();visit.BasketItems.Add(unit);
            try{MakeSign(stock);if(stock.Sign==null)throw new InvalidOperationException("No se pudo crear el cartel de agotado en el puesto original.");if(!visit.Basket.Contains(stock))visit.Basket.Add(stock);visit.Stock=null;CommercialBusiness.RemovedVehicle(stock,obj);obj.RemoveInteractionByType(Browse.Singleton);obj.RemoveInteractionByType(StockControl.Singleton);return true;}
            catch(Exception ex){if(Place(stock,obj)){if(stock.Sign!=null&&!stock.Sign.HasBeenDestroyed)stock.Sign.Destroy();stock.Sign=null;stock.Display=obj;stock.SoldOut=false;unit.Returned=true;unit.Object=null;visit.BasketItems.Remove(unit);Bootstrap.Bind(obj);}else{QueueReturn(unit);visit.BasketItems.Remove(unit);}if(ex is ResetException)throw;Bootstrap.Error("TakeForBasket",ex);return false;}
        }
        public static void ReturnBasket(VisitData visit)
        {
            if(visit==null||visit.BasketItems==null||visit.Completed)return;
            foreach(BasketItem unit in visit.BasketItems)if(unit!=null&&!unit.Paid&&!unit.Returned)QueueReturn(unit);
            ProcessReturns();
        }
        public static bool RestoreForRemoval(BasketItem item)
        {
            if(item==null||item.Paid||item.Returned)return true;

#if GAME
            if(item.Stock!=null&&item.Stock.SmallPet!=null)return SmallPetRetail.Return(item);
#endif
            if(item.Object is PetSaleToken)return PetShop.Return(item);
            ClothingParcel parcel=item.Object as ClothingParcel;StockData stock=item.Stock;
            if(parcel!=null){ClothingDelivery.Rollback(new List<GameObject>{parcel});ClothingRack rack=stock==null?null:stock.Display as ClothingRack;if(rack!=null&&!rack.HasBeenDestroyed){rack.Quantity=Math.Min(rack.Maximum,rack.Quantity+parcel.Quantity);ClothingRetail.RecoverStock(stock);}if(parcel.Parent!=null)parcel.UnParent();parcel.Destroy();}
            else{
                GameObject obj=item.Object;if(obj==null||obj.HasBeenDestroyed)return false;Inventory prior=Inventory.ParentInventory(obj);if(prior!=null&&!prior.TryToRemove(obj))return false;
                bool placed=stock!=null&&Registry.ForStock(stock)!=null&&stock.World==(int)GameUtils.GetCurrentWorld()&&Place(stock,obj);
                if(!placed){Household owner=Household.Find(item.OwnerHouseholdId);if(owner==null||!owner.SharedFamilyInventory.Inventory.TryToMove(obj))return false;}
                if(stock!=null){if(stock.Sign!=null&&stock.Sign!=obj&&!stock.Sign.HasBeenDestroyed)stock.Sign.Destroy();stock.Sign=null;stock.SoldOut=false;stock.Display=obj;}
                World.ObjectSetColorTint(obj.ObjectId,1,1,1,0);World.ObjectSetOpacity(obj.ObjectId,1,0);
            }
            item.Returned=true;item.Object=null;if(Registry.Data.PendingReturns!=null)Registry.Data.PendingReturns.Remove(item);return true;
        }
        private static void QueueReturn(BasketItem unit){if(Registry.Data.PendingReturns==null)Registry.Data.PendingReturns=new List<BasketItem>();if(!Registry.Data.PendingReturns.Contains(unit))Registry.Data.PendingReturns.Add(unit);}
        public static void ProcessReturns(){if(Registry.Data.PendingReturns==null)return;foreach(BasketItem unit in new List<BasketItem>(Registry.Data.PendingReturns)){try{
#if GAME
if(unit.Stock!=null&&unit.Stock.SmallPet!=null){if(unit.Paid||unit.Returned||SmallPetRetail.Return(unit))Registry.Data.PendingReturns.Remove(unit);continue;}
#endif
if(unit.Object is PetSaleToken){PetSaleToken token=(PetSaleToken)unit.Object;if(unit.Paid||unit.Returned||token.Paid){Registry.Data.PendingReturns.Remove(unit);continue;}if(PetShop.Return(unit))Registry.Data.PendingReturns.Remove(unit);continue;}Household owner=Household.Find(unit.OwnerHouseholdId);if(owner==null)continue;if(!unit.Returned){if(unit.Stock!=null&&unit.Stock.Manufactured){if(unit.Object==null||unit.Object.HasBeenDestroyed||!owner.SharedFamilyInventory.Inventory.TryToMove(unit.Object))continue;unit.Returned=true;unit.Object=null;}else{int before=owner.FamilyFunds;try{owner.ModifyFamilyFunds(unit.Refund);unit.Returned=true;}catch{if(owner.FamilyFunds==before+unit.Refund)unit.Returned=true;else throw;}if(unit.Returned){BusinessData business=Registry.ForStock(unit.Stock);if(business!=null){business.StockExpenses-=unit.Refund;business.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Devolución de compra abandonada"),unit.Refund);}}}}if(unit.Returned){if(unit.Object!=null&&!unit.Object.HasBeenDestroyed)unit.Object.Destroy();unit.Object=null;Registry.Data.PendingReturns.Remove(unit);}}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Basket cleanup",ex);}}}
        public static void MakeSign(StockData s)
        {
            GameObject sign=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBRestock"+(stockVariant(s)),ProductVersion.BaseGame) as GameObject;
            if(sign==null||sign is FailureObject){if(sign!=null)sign.Destroy();Bootstrap.Error("MakeSign factory",new InvalidOperationException("La fÃ¡brica no creÃ³ el cartel Agotado: "+stockVariant(s)));return;}
            foreach(uint footprint in sign.GetFootprintNameHashes())sign.DisableFootprint(footprint);
            if(!Place(s,sign)){sign.Destroy();Bootstrap.Error("MakeSign placement",new InvalidOperationException("No se pudo colocar el cartel Agotado en la ubicaciÃ³n original: "+s.Name));return;}foreach(uint footprint in sign.GetFootprintNameHashes())sign.DisableFootprint(footprint);if(s.Parent is Counter)sign.SetForward(s.Parent.ForwardVector);s.Sign=sign;Bootstrap.Bind(sign);
            Bootstrap.Trace("RestockSign created: variant="+stockVariant(s)+"; id="+sign.ObjectId+"; inWorld="+sign.InWorld+"; position="+sign.Position+"; product="+s.Name);
        }
        private static string stockVariant(StockData s){return string.IsNullOrEmpty(s.SignVariant)?s.Parent!=null?"Shelf":"Floor":s.SignVariant;}
        public static bool Sell(VisitData visit,Sim cashier){return SettleCheckout(visit,cashier).Success;}
        public static CheckoutResult PreflightCheckout(VisitData visit,Sim cashier)
        {BasketTrade trade;return PrepareCheckout(visit,cashier,out trade);}
        private static Inventory CheckoutFamilyInventory(Household household)
        {
            // Use the household's own native container. Its OnStartup sets
            // IgnoreInventoryValidation=true, while CanAdd still excludes
            // ICanNotAddToFamilyInventory and enforces capacity.
            if(household==null)return null;
            if(household.SharedFamilyInventory==null&&!household.IsInited)household.Init(false);
            SharedFamilyInventory shared=household.SharedFamilyInventory;
            if(shared==null||shared.HasBeenDestroyed||shared.OwnerHousehold!=household)return null;
            Inventory inventory=shared.Inventory;
            if(inventory!=null&&!inventory.IgnoreInventoryValidation){
                inventory.IgnoreInventoryValidation=true;
                Bootstrap.Trace("Checkout family inventory: restored native validation flag; household="+household.HouseholdId);
            }
            return inventory;
        }
        private static string CheckoutInventoryState(Inventory inventory,GameObject obj)
        {return inventory==null?"missing":"canAdd="+inventory.CanAdd(obj)+",ignoreValidation="+inventory.IgnoreInventoryValidation+",count="+inventory.NumItemsStored+",capacity="+inventory.mMaxInventoryCapacity;}
        private static CheckoutResult PrepareCheckout(VisitData visit,Sim cashier,out BasketTrade trade)
        {
            trade=null;
            if(visit==null||visit.Business==null||visit.Receipt==null||visit.Completed||visit.Receipt.InFlight)return CheckoutResult.Fail(CheckoutFailure.Obsolete,"Missing, completed or busy receipt");
            BusinessData business=visit.Business;Sim buyer=visit.Sim;Household owner=Registry.Household(business);
            if(buyer==null||buyer.HasBeenDestroyed||buyer.Household==null||owner==null||Registry.Owns(buyer,business))return CheckoutResult.Fail(CheckoutFailure.InvalidVisit,"Buyer/owner household unavailable or same household");
            if(!OwnsBusinessProperty(business))return CheckoutResult.Fail(CheckoutFailure.PropertyChanged,"Business lot ownership changed");
            if(buyer.LotCurrent!=Registry.Lot(business))return CheckoutResult.Fail(CheckoutFailure.WrongLot,"Buyer left business lot");
            if(!CanCheckout(visit)||RegisterFor(visit,cashier)==null)return CheckoutResult.Fail(CheckoutFailure.RegisterUnavailable,"register="+visit.RegisterId+"; cashier="+visit.CashierSimId+"; phase="+visit.Phase);
            if(visit.BasketItems==null||visit.BasketItems.Count==0)return CheckoutResult.Fail(CheckoutFailure.EmptyBasket,"No escrow merchandise");
            trade=new BasketTrade(visit,owner,buyer,new List<BasketItem>(visit.BasketItems));return trade.ValidateResult();
        }
        public static CheckoutResult SettleCheckout(VisitData visit,Sim cashier)
        {
            BasketTrade trade;CheckoutResult result=PrepareCheckout(visit,cashier,out trade);if(!result.Success)return result;
            BusinessData b=visit.Business;Sim buyer=visit.Sim;List<BasketItem> items=trade.Items;
            try{
                // The adapter revalidates immediately. Transfer, debit, credit and
                // receipt commit contain no route, dialog or animation yield.
                int buyerBefore=buyer.FamilyFunds,sellerBefore=Registry.Household(b).FamilyFunds;
                if(!Transaction.Execute(visit.Receipt,trade))return trade.Failure.Success?CheckoutResult.Fail(CheckoutFailure.TransferFailed,"Transaction rejected before receipt commit"):trade.Failure;
                CheckoutDiagnostics.Trade(visit,trade.Price,buyerBefore,buyer.FamilyFunds,sellerBefore,Registry.Household(b).FamilyFunds);
                if(!b.PublicCommunity){b.Revenue+=trade.Price;b.Sales+=items.Count;b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Compra en caja · {0} productos",items.Count),trade.Price);}
                CustomerData customer=b.Customer(buyer.SimDescription.SimDescriptionId);customer.Purchases+=items.Count;CustomerBehaviour.Bought(visit,items,trade.Price);if(!b.PublicCommunity)b.AwardRank(Registry.Talents(b.OwnerSimId));
                foreach(BasketItem item in items)if(item.Object!=null)Bootstrap.Bind(item.Object);
                CommercialBusiness.DeliveredVehicles(items,buyer);ClothingDelivery.Commit(items);PetShop.CommitNpc(items);

#if GAME
                SmallPetRetail.Delivered(items);
#endif
                foreach(BasketItem item in items){item.Paid=true;PublicRetail.Purchased(b,item.Stock);item.Object=null;}
                // The payment scene is already stopped/disposed. This releases
                // the independent bag driver after ownership has been committed.
                CustomerBasket.RemoveCarry(visit);
                TalentBadges.Completed(cashier,BadgeKind.Cashier);
                if(!b.PublicCommunity&&!b.FirstSaleAwarded){b.FirstSaleAwarded=true;FirstSimoleonReward.Deliver(b);}
                return CheckoutResult.Ok();
            }catch(ResetException){throw;}
            catch(Exception ex){Bootstrap.Error("Sale",ex);return visit.Completed?CheckoutResult.Ok():CheckoutResult.Fail(CheckoutFailure.TransferFailed,ex.GetType().Name+": "+ex.Message);}
        }
        private sealed class BasketTrade:ITrade
        {
            private readonly VisitData Visit;
            private readonly Household Owner;
            private readonly Sim Buyer;
            public readonly List<BasketItem> Items;
            private readonly List<GameObject> Objects=new List<GameObject>();
            private readonly List<Inventory> Destinations=new List<Inventory>();
            private readonly Inventory Family;
            private readonly int Amount;
            public CheckoutResult Failure=CheckoutResult.Ok();
            public BasketTrade(VisitData visit,Household owner,Sim buyer,List<BasketItem> items)
            {
                Visit=visit;Owner=owner;Buyer=buyer;Items=items;
                Family=CheckoutFamilyInventory(buyer.Household);
                long total=0;
                foreach(BasketItem item in items){total+=item==null?0:item.Price;GameObject obj=item==null?null:item.Object;Objects.Add(obj);Destinations.Add(DestinationFor(obj));}
                Amount=total>int.MaxValue||total<1?0:(int)total;
            }
            private Inventory DestinationFor(GameObject obj)
            {
                // Native TryToMove/TryToAdd purges ordinary objects from every
                // nonselectable Sim's personal inventory, even when it returns
                // true. Household storage does not run that NPC purge branch.
                if(obj!=null&&Buyer.IsNPC&&!(obj is INonPurgeableFromNPCInventory)&&Family!=null&&Family.CanAdd(obj))return Family;
                return obj!=null&&Buyer.Inventory!=null&&Buyer.Inventory.CanAdd(obj)?Buyer.Inventory:Family;
            }
            public int Price{get{return Amount;}}
            private CheckoutResult Reject(CheckoutFailure failure,string detail){return Failure=CheckoutResult.Fail(failure,detail);}
            public CheckoutResult ValidateResult()
            {
                BusinessData b=Visit.Business;BusinessSession session=Session(b,false);
                if(!CanCheckout(Visit)||session==null||session.Find(Visit.SimId)!=Visit)return Reject(CheckoutFailure.InvalidVisit,"Business session no longer owns visitor");
                if(!PetShopCheckout.Validate(Items,Buyer))return Reject(CheckoutFailure.InvalidItem,"Pet purchase capacity or reservation changed");
                if(Buyer.Household==Owner||!OwnsBusinessProperty(b))return Reject(CheckoutFailure.PropertyChanged,"Household or property changed");
                if(Buyer.LotCurrent!=Registry.Lot(b))return Reject(CheckoutFailure.WrongLot,"Buyer left lot");
                if(Amount<=0)return Reject(CheckoutFailure.InvalidItem,"Invalid total price");
                if(Buyer.FamilyFunds<Amount)return Reject(CheckoutFailure.InsufficientFunds,"price="+Amount+"; funds="+Buyer.FamilyFunds+"; household="+Buyer.Household.HouseholdId);
                for(int n=0;n<Items.Count;n++){
                    BasketItem unit=Items[n];GameObject obj=Objects[n];
                    if(unit==null||unit.Price<=0||unit.Paid||unit.Returned||obj==null||obj.HasBeenDestroyed||unit.Object!=obj||obj.InWorld||Inventory.ParentInventory(obj)!=null||!Visit.BasketItems.Contains(unit))return Reject(CheckoutFailure.InvalidItem,"item="+n+"; object="+(obj==null?"null":obj.GetType().FullName+"/"+obj.ObjectId+"; inWorld="+obj.InWorld+"; destroyed="+obj.HasBeenDestroyed+"; inventory="+(Inventory.ParentInventory(obj)!=null)));
                    if(!ClothingDelivery.Validate(obj,Buyer))return Reject(CheckoutFailure.InvalidItem,"Invalid clothing selection: item="+n);
                    if(Destinations[n]==null||!Destinations[n].CanAdd(obj)){
                        if(Family!=null&&Family.CanAdd(obj))Destinations[n]=Family;
                        else return Reject(CheckoutFailure.InventoryUnavailable,"item="+n+"; object="+obj.GetType().FullName+"/"+obj.ObjectId+"; household="+Buyer.Household.HouseholdId+"; personal{"+CheckoutInventoryState(Buyer.Inventory,obj)+"}; family{"+CheckoutInventoryState(Family,obj)+"}");
                    }
                    for(int previous=0;previous<n;previous++)if(Objects[previous]==obj)return Reject(CheckoutFailure.InvalidItem,"Duplicate escrow object at item="+n);
                }
                return Failure=CheckoutResult.Ok();
            }
            public bool Validate(){return ValidateResult().Success;}
            private bool MoveTo(Inventory destination,GameObject obj)
            {
                // Objects which cannot use household storage still use the
                // native personal container, with its explicit nonpurging add.
                // Validation guarantees that these objects are in escrow.
                bool moved=destination==Buyer.Inventory&&Buyer.IsNPC&&!(obj is INonPurgeableFromNPCInventory)?destination.TryToAddTemporary(obj):destination.TryToMove(obj);
                return moved&&!obj.HasBeenDestroyed&&destination.Contains(obj);
            }
            public bool MoveItem()
            {
                for(int n=0;n<Items.Count;n++){
                    GameObject obj=Objects[n];
                    if(MoveTo(Destinations[n],obj))continue;
                    // A personal inventory can become full during a basket transfer.
                    // Use the native household inventory only if the original is
                    // still in escrow; never transfer an already moved object twice.
                    if(Destinations[n]!=Family&&Family!=null&&!obj.HasBeenDestroyed&&!obj.InInventory&&Inventory.ParentInventory(obj)==null&&Family.CanAdd(obj)&&MoveTo(Family,obj)){Destinations[n]=Family;continue;}
                    Reject(CheckoutFailure.TransferFailed,"item="+n+"; object="+obj.GetType().FullName+"/"+obj.ObjectId+"; destroyed="+obj.HasBeenDestroyed+"; destinationContains="+(!obj.HasBeenDestroyed&&Destinations[n].Contains(obj)));return false;
                }
                // Native callbacks may run during inventory insertion. Confirm
                // every original remains in its actual destination before funds.
                for(int n=0;n<Objects.Count;n++)if(Objects[n].HasBeenDestroyed||!Destinations[n].Contains(Objects[n])){
                    Reject(CheckoutFailure.TransferFailed,"Transferred original missing before payment: item="+n+"; object="+Objects[n].ObjectId);return false;
                }
                if(!ClothingDelivery.Stage(Objects,Buyer)){Reject(CheckoutFailure.TransferFailed,"Clothing delivery failed before payment");return false;}
                return true;
            }
            public void UndoItemMove()
            {
                Exception failure=null;
                try{ClothingDelivery.Rollback(Objects);}catch(Exception ex){failure=ex;}
                for(int n=Items.Count-1;n>=0;n--)if(Destinations[n]!=null&&Destinations[n].Contains(Objects[n]))try{if(!Destinations[n].TryToRemove(Objects[n]))throw new InvalidOperationException("No se pudo recuperar un producto del cobro cancelado.");Objects[n].RemoveFromWorld();Household.GetPersistGroup().AttachObject(Objects[n]);}catch(Exception ex){failure=ex;}
                if(failure!=null)throw failure;
            }
            public void ChangeBuyerFunds(int amount){Buyer.Household.ModifyFamilyFunds(amount);}
            public void ChangeSellerFunds(int amount){if(!Visit.Business.PublicCommunity)Owner.ModifyFamilyFunds(amount);}
        }
        private sealed class GameTrade:ITrade{
            private readonly VisitData Visit;private readonly Household Owner,Buyer;private readonly int Amount;private readonly StockData Stock;private readonly GameObject Object;private readonly Inventory Inventory;
            public GameTrade(VisitData v,Household owner,Household buyer,int price,StockData stock,GameObject obj,Inventory inventory){Visit=v;Owner=owner;Buyer=buyer;Amount=price;Stock=stock;Object=obj;Inventory=inventory;}
            public int Price{get{return Amount;}}
            public bool Validate(){BusinessSession session=Session(Visit.Business,false);return Visit.Business.Open&&Buyer!=Owner&&Buyer.FamilyFunds>=Amount&&OwnsBusinessProperty(Visit.Business)&&session!=null&&session.Find(Visit.SimId)==Visit&&(Stock==null||(Stock.Available&&!session.IsReserved(Stock,Visit)&&Object.UseCount==0));}
            public bool MoveItem(){return Object==null||Inventory.TryToMove(Object);}
            public void UndoItemMove(){if(Object!=null&&Inventory.Contains(Object)){if(!Inventory.TryToRemove(Object)||!Place(Stock,Object))throw new InvalidOperationException("No se pudo devolver el objeto a su expositor durante la compensaciÃ³n.");}}
            public void ChangeBuyerFunds(int amount){Buyer.ModifyFamilyFunds(amount);}
            public void ChangeSellerFunds(int amount){Owner.ModifyFamilyFunds(amount);}
        }
        public static int SkillLevel(Sim sim,SkillNames kind)
        {Skill skill=sim==null?null:sim.SkillManager.GetSkill<Skill>(kind);return skill==null?0:skill.SkillLevel;}
        public static int DescriptionSkill(SimDescription sim,SkillNames kind){Skill skill=sim==null||sim.SkillManager==null?null:sim.SkillManager.GetSkill<Skill>(kind);return skill==null?0:skill.SkillLevel;}
        public static int FairWage(SimDescription d){if(d==null)return 0;int total=0;foreach(SkillNames skill in StaffSkills)total+=DescriptionSkill(d,skill);int wage=BusinessRules.FairWage(total,Registry.Talents(d.SimDescriptionId));foreach(BusinessData b in Registry.Data.Businesses)if(b.World==(int)GameUtils.GetCurrentWorld()&&BusinessManagers.IsManager(b.Employee(d.SimDescriptionId)))return wage+ManagerRules.ManagerWageBonus;return wage;}
        public static bool Hire(BusinessData b,SimDescription description)
        {
            if(b==null||!Registry.Data.Businesses.Contains(b)||!BusinessPresentation.CanHire(EmployeeCount(b),0)||!EmployeeRecruitment.Eligible(b,description))return false;
            foreach(BusinessData other in Registry.Data.Businesses)if(other.Employee(description.SimDescriptionId)!=null)return false;
            EmployeeRecruitment.PrepareBadges(description);
            StaffData staff=new StaffData();staff.SimId=description.SimDescriptionId;staff.HourlyWage=FairWage(description);staff.SentHome=!b.StaffOnDuty;staff.Arriving=ArrivalNeeds.Comes(description.CreatedSim,b);
            // Reserve first: career callbacks cannot hire this Sim twice or take
            // this business's roster place before the native quit completes.
            b.Employees.Add(staff);bool hired=false;
            try{hired=EmployeeRecruitment.ReleaseOccupation(description);if(hired)EmployeeOccupation.Assign(description,b);return hired;}
            finally{if(!hired)b.Employees.Remove(staff);}
        }
        public static bool IsEmployeeAnywhere(ulong id){foreach(BusinessData b in Registry.Data.Businesses)if(b.Employee(id)!=null)return true;return false;}
        public static bool PayService(VisitData v,string service,int loyalty){return PayService(v,service,loyalty,v==null||v.Business==null?0:v.Business.ServicePrice);}
        public static bool PayService(VisitData v,string service,int loyalty,int price){
            if(price<0)return false;
            if(v==null||v.DiningParty!=null||MixedBusiness.UnpaidItems(v)>0||v.Completed||v.PaidService||!v.Business.Open||v.Sim==null||v.Sim.LotCurrent!=Registry.Lot(v.Business)||!OwnsBusinessProperty(v.Business))return false;
            BusinessSession session=Session(v.Business,false);if(session==null||session.Find(v.SimId)!=v)return false;
            Household buyer=v.Sim.Household,owner=Registry.Household(v.Business);
            if(buyer==null||owner==null||buyer==owner||buyer.FamilyFunds<price)return false;
            if(!Transaction.Execute(v.Receipt,new GameTrade(v,owner,buyer,price,null,null,null)))return false;
            v.PaidService=true;v.Phase=VisitPhase.Served;v.Business.Revenue+=price;v.Business.Sales++;v.Business.Record(Bootstrap.Now,service,price);v.Business.Customer(v.SimId).Purchases++;v.Business.Customer(v.SimId).Change(loyalty);v.Business.AwardRank(Registry.Talents(v.Business.OwnerSimId));return true;
        }
        public static void SettleWage(BusinessData b,StaffData staff)
        {
            Household owner=Registry.Household(b);SimDescription d=SimDescription.Find(staff.SimId);Household worker=d==null?null:d.Household;
            if(owner==null||worker==null||owner==worker)return;
            int due=BusinessRules.WageDue(staff.UnpaidWages),paid=Math.Min(due,Math.Max(0,owner.FamilyFunds));
            if(paid>0){owner.ModifyFamilyFunds(-paid);worker.ModifyFamilyFunds(paid);staff.UnpaidWages-=paid;b.WageExpenses+=paid;b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Salario: {0}",d.FullName),-paid);}
            if(due>0)staff.PaymentShortfall=paid<due;
            if(paid<due)staff.Satisfaction=Math.Max(0,staff.Satisfaction-10);
        }
        public static void SettleAllWages(BusinessData b){foreach(StaffData staff in b.Employees)SettleWage(b,staff);}
        public static void RemoveStock(StockData s)
        {
            if(s==null||s.Removed)return;

#if GAME
            if(s.SmallPet!=null){SmallPetRetail.Unmark(s);return;}
#endif
            if(s.Pets){PetShop.Unmark(s);return;}
            foreach(BusinessSession session in Sessions)session.ReleaseStock(s);
            if(s.Template!=null&&!s.Template.HasBeenDestroyed)s.Template.Destroy();
            if(s.Sign!=null&&!s.Sign.HasBeenDestroyed&&s.Sign!=s.Display)s.Sign.Destroy();
            if(s.Display!=null&&!s.Display.HasBeenDestroyed){s.Display.RemoveInteractionByType(Browse.Singleton);s.Display.RemoveInteractionByType(StockControl.Singleton);}
            s.Template=null;s.Sign=null;s.Removed=true;if(s.Display!=null)Bootstrap.Bind(s.Display);
        }
        public static void Unregister(BusinessData b)
        {SetOpen(b,false);DismissStaff(b);
#if GAME
         Lot town=b.PublicCommunity?Registry.Lot(b):null;if(town!=null)foreach(ShopDisplay display in town.GetObjects<ShopDisplay>())ShopFixtures.DropTown(display);
#endif
         foreach(StaffData employee in b.Employees)EmployeeManagement.RestoreUniform(null,employee);foreach(StockData s in Registry.StockAt(b))RemoveStock(s);Registry.Data.Businesses.Remove(b);
#if GAME
         // The town's own produce does not pass to whoever buys the lot: its bins are left empty and usable.
         Lot place=b.PublicCommunity?Registry.Lot(b):null;if(place!=null)foreach(ShopDisplay bin in place.GetObjects<ShopDisplay>())if(ShopFixtures.Produce(bin)){ShopFixtures.DropHidden(bin);ShopFixtures.Refresh(bin);}
#endif
        }
    }
}
