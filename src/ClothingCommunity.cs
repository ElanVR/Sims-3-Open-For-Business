using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.RealEstate;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
    // Shared lifecycle for unowned community clothing shops, restaurants and salons.
    // Each service keeps its existing checkout, kitchen and table controllers.
    public static class ClothingCommunity
    {
        private static readonly Dictionary<BusinessData,int> CreatingStaff=new Dictionary<BusinessData,int>();
        public static bool Unowned(Lot lot)
        {
            if(lot==null||lot.IsResidentialLot||lot.IsWorldLot)return false;
            foreach(Household household in Household.sHouseholdList){PropertyData property=household.RealEstateManager==null?null:household.RealEstateManager.FindProperty(lot);if(property!=null&&property.IsFullOwner&&property.World==GameUtils.GetCurrentWorld())return false;}return true;
        }
        public static void Refresh()
        {
            if(!Bootstrap.Ready||ModRemoval.InProgress)return;
            foreach(ClothingRack rack in Sims3.Gameplay.Queries.GetObjects<ClothingRack>()){
                Lot lot=rack.LotCurrent;if(rack.HasBeenDestroyed||!rack.InWorld)continue;BusinessData business=EnsureBusiness(lot,true);if(business==null)continue;
                if(business.PublicClothing){StockData stock=Registry.StockFor(rack);if(stock==null){ClothingRetail.Mark(business,rack);Bootstrap.Bind(rack);}else if(!stock.Clothing&&stock.Display==rack&&rack.UseCount==0){stock.Clothing=true;stock.Name="Prendas de ropa";stock.Value=ClothingRules.BaseStockUnitValue;stock.CustomPrice=0;stock.PricePercent=business.PricePercent;ClothingRetail.RecoverStock(stock);Bootstrap.Trace("PUBLIC_CLOTHING_FIXTURE_REPAIRED; rack="+rack.ObjectId);}}
            }
            foreach(RestaurantHostStand stand in Sims3.Gameplay.Queries.GetObjects<RestaurantHostStand>()){
                Lot lot=stand.LotCurrent;if(stand.HasBeenDestroyed||!stand.InWorld||!Unowned(lot))continue;
                bool kitchen=false;foreach(RestaurantStove stove in lot.GetObjects<RestaurantStove>())if(!stove.HasBeenDestroyed&&stove.InWorld)kitchen=true;
                if(kitchen)EnsureBusiness(lot,false);
            }
            foreach(SalonChair chair in Sims3.Gameplay.Queries.GetObjects<SalonChair>())if(!chair.HasBeenDestroyed&&chair.InWorld)EnsureBusiness(chair.LotCurrent,false,true);
            PublicRetail.Refresh();
        }
        private static BusinessData EnsureBusiness(Lot lot,bool clothing){return EnsureBusiness(lot,clothing,false);}
        public static BusinessData EnsureRetail(Lot lot){return EnsureBusiness(lot,false,false,true);}
        private static BusinessData EnsureBusiness(Lot lot,bool clothing,bool salon){return EnsureBusiness(lot,clothing,salon,false);}
        private static BusinessData EnsureBusiness(Lot lot,bool clothing,bool salon,bool retail)
        {
            if(!Unowned(lot))return null;BusinessData business=Registry.At(lot);bool bind=false;
            if(business==null){Household.CreateNpcHousehold();business=new BusinessData{World=(int)GameUtils.GetCurrentWorld(),LotId=lot.LotId,OwnerHouseholdId=Household.NpcHousehold.HouseholdId,Open=true,StaffOnDuty=true,MixedServicesVersion=1,LastTick=Bootstrap.Now};Registry.Data.Businesses.Add(business);bind=true;}
            else if(!business.PublicCommunity)return null;
            if(retail){bind|=!business.PublicRetail;business.PublicRetail=true;}
            else if(salon){bind|=!business.PublicSalon;business.PublicSalon=true;}
            else if(clothing){bind|=!business.PublicClothing;business.PublicClothing=true;}else{bind|=!business.PublicRestaurant;business.PublicRestaurant=true;RestaurantMenu.Initialize(business);}
            business.Name=business.PublicClothing?(business.PublicRestaurant?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Tienda y restaurante comunitarios"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Tienda comunitaria de ropa")):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Restaurante comunitario");
            if(business.PublicSalon)business.Name=business.PublicClothing||business.PublicRestaurant?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Negocio comunitario mixto"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Peluquería comunitaria");
            if(business.PublicRetail&&(business.PublicClothing||business.PublicRestaurant||business.PublicSalon))business.Name=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Negocio comunitario mixto");
            if(business.PublicRetail&&!business.PublicClothing&&!business.PublicRestaurant&&!business.PublicSalon)business.Name=lot.Name;
            // A stand placed before discovery only had the register-business action.
            if(bind){Market.BindLot(business);Bootstrap.Trace("PUBLIC_BUSINESS_READY; lot="+business.LotId+"; clothing="+business.PublicClothing+"; restaurant="+business.PublicRestaurant);}
            return business;
        }
        public static bool Occupied(BusinessSession session)
        {
            if(session==null||session.Lot==null)return false;
            if(Sim.ActiveActor!=null&&Sim.ActiveActor.LotCurrent==session.Lot||session.Customers.Count>0)return true;
            foreach(Sim sim in session.Lot.GetSims())if(sim!=null&&!PetShop.IsDisplayPet(sim)&&!sim.HasBeenDestroyed&&sim.SimDescription!=null&&!Market.IsEmployeeAnywhere(sim.SimDescription.SimDescriptionId)&&sim.SimDescription.AssignedRole==null)return true;
            return false;
        }
        // TS2 podium (7FDFFE55:2000/2061, Dining - Podium Tuning - General = [7, 3]): an
        // unowned restaurant gets one server, plus one per 7 tables, up to 3 more.
        internal static int CommunityWaiters(int tables)
        {return 1+Math.Min(Math.Max(0,tables)/7,3);}
        // 0.39.2 (user request): every unowned business also keeps one cleaner in the TS3 maid uniform.
        private static readonly StaffJob[] CommunityJobs={StaffJob.Host,StaffJob.Chef,StaffJob.Waiter,StaffJob.Cashier,StaffJob.Stylist,StaffJob.Clean};
        private static int RequiredStaff(BusinessData business,Lot lot,StaffJob job)
        {
            if(job==StaffJob.Clean){foreach(StaffJob other in CommunityJobs)if(other!=StaffJob.Clean&&RequiredStaff(business,lot,other)>0)return 1;return 0;}
            if(job==StaffJob.Stylist){int chairs=0;if(business.PublicSalon)foreach(SalonChair chair in lot.GetObjects<SalonChair>())if(!chair.HasBeenDestroyed&&chair.InWorld)chairs++;return chairs;}
            if(job==StaffJob.Cashier){int count=0;if(business.PublicClothing||business.PublicRetail)foreach(BusinessRegister register in lot.GetObjects<BusinessRegister>())if(!register.HasBeenDestroyed&&register.InWorld&&register.Parent!=null)count++;return count;}
            string missing;if(!business.PublicRestaurant||!RestaurantFlow.Setup(business,out missing))return 0;
            if(job==StaffJob.Host)return 1;
            if(job==StaffJob.Waiter)return CommunityWaiters(RestaurantNative.FindTables(lot,true).Count);
            int kitchens=0;if(job==StaffJob.Chef)foreach(RestaurantStove stove in lot.GetObjects<RestaurantStove>())if(!stove.HasBeenDestroyed&&stove.InWorld)kitchens++;return kitchens;
        }
        private static int AvailableStaff(BusinessData business,StaffJob job)
        {
            int count=0;foreach(StaffData staff in business.Employees)if(!staff.Quit&&staff.Job==job){SimDescription description=SimDescription.Find(staff.SimId);if(description!=null&&!description.IsDead&&description.Household==Household.NpcHousehold&&description.AssignedRole==null&&(description.CreatedSim==null||!description.CreatedSim.IsSelectable))count++;}return count;
        }
        private static bool CanCreate(BusinessData business,Lot lot,int generation)
        {
            return !ModRemoval.InProgress&&Bootstrap.Ready&&generation==Bootstrap.Generation&&business.PublicCommunity&&Registry.Data.Businesses.Contains(business)&&Registry.Lot(business)==lot&&Unowned(lot);
        }
        public static void Tick(BusinessData business,double now,double elapsed)
        {
            Lot lot=Registry.Lot(business);if(lot==null)return;
            if(!Unowned(lot)){Market.Unregister(business);return;}
            // 0.38.36: community businesses follow their hours (24 hours by default; set from Edit Town).
            if(!CommunityHours.Apply(business,lot,now,elapsed))return;
            BusinessSession session=Market.Session(business,true);if(session==null)return;
            foreach(StockData stock in Registry.StockAt(business)){ClothingRack rack=stock.Display as ClothingRack;if(rack!=null&&!rack.HasBeenDestroyed&&rack.Quantity<rack.Maximum){rack.Quantity=rack.Maximum;ClothingRetail.RecoverStock(stock);}}
            PublicRetail.Tick(business,now);foreach(StaffData employee in business.Employees)CommunityStaff.Schedule(business,employee);
            if(Occupied(session)&&!CreatingStaff.ContainsKey(business)){
                bool needed=false;foreach(StaffJob job in CommunityJobs)if(AvailableStaff(business,job)<RequiredStaff(business,lot,job))needed=true;
                if(needed){int generation=Bootstrap.Generation;CreatingStaff.Add(business,generation);Bootstrap.Defer(delegate{
                    try{foreach(StaffJob job in CommunityJobs){
                        if(!CanCreate(business,lot,generation)||!Occupied(session))return;
                        int neededCount=Math.Max(0,RequiredStaff(business,lot,job)-AvailableStaff(business,job));
                        for(int n=0;n<neededCount;n++)if(!CreateWorker(business,lot,job,generation))break;
                    }}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Public community staff",ex);}
                    finally{int pending;if(CreatingStaff.TryGetValue(business,out pending)&&pending==generation)CreatingStaff.Remove(business);}
                });}
            }
            session.Tick(now,elapsed);
        }
        private static bool CreateWorker(BusinessData business,Lot lot,StaffJob job,int generation)
        {
            if(!CanCreate(business,lot,generation)||AvailableStaff(business,job)>=RequiredStaff(business,lot,job))return false;
            // Native role-style generation; this runs on a simulator task,
            // never in a console callback or a yielding constructor.
            SimDescription description=Genetics.MakeSim(CASAgeGenderFlags.YoungAdult);if(description==null)return false;CommunityStaff.Name(description);
            bool retained=false;
            try{
                if(!CanCreate(business,lot,generation))return false;
                Household.CreateNpcHousehold();Household.NpcHousehold.Add(description);description.AgingEnabled=false;
                Sim sim=StaffArrival.Instantiate(description,lot);if(sim==null||!CanCreate(business,lot,generation)||AvailableStaff(business,job)>=RequiredStaff(business,lot,job))return false;
                StaffData employee=new StaffData{SimId=description.SimDescriptionId,Job=job,HourlyWage=0,Satisfaction=100};business.Employees.Add(employee);retained=true;CommunityStaff.Prepare(business,sim,employee);BusinessIdlePolicy.Hold(sim);Bootstrap.Bind(sim);Market.Session(business,true).WakeStaff();
                Bootstrap.Trace("PUBLIC_COMMUNITY_STAFF; lot="+business.LotId+"; job="+job+"; sim="+description.SimDescriptionId);return true;
            }finally{if(!retained){Sim created=description.CreatedSim;if(created!=null&&!created.HasBeenDestroyed)created.Destroy();if(description.Household!=null)description.Household.Remove(description);description.Dispose();}}
        }
        public static bool SelectPurchase(Sim actor,SimDescription recipient,ClothingParcel parcel,int budget){return SelectPurchase(actor,recipient,parcel,budget,ClothingCategory.Everyday);}
        public static bool SelectPurchase(Sim actor,SimDescription recipient,ClothingParcel parcel,int budget,ClothingCategory category)
        {
            if(ClothingCollection.Enabled)return ClothingCollectionDialog.ChoosePurchase(actor,recipient,parcel,int.MaxValue,budget,0,true,category);
            parcel.Quantity=0;long total=0;
            do{
                int price=ClothingRules.CommunityCategoryPrice(category);
                ClothingOutfitLine line=ClothingActions.Select(actor,recipient,category,true);if(line==null)return false;line.CollectionCategory=(int)category;
                long amount=(long)price*Math.Max(1,line.Units);if(total+amount>budget){ClothingOutfits.Release(line);Bootstrap.Notify(actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("No hay fondos suficientes para estas prendas."),true);return false;}
                total+=amount;parcel.Outfits.Add(line);parcel.Quantity+=Math.Max(1,line.Units);if(total>=budget)break;
            }while(TwoButtonDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Selección: {0} prendas · §{1}. ¿Elegir otra prenda?",parcel.Quantity,total),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Elegir otra"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Añadir a la cesta")));return parcel.Quantity>0;
        }
        public static bool QueuePlayerCheckout(VisitData visit)
        {
            if(visit==null||visit.Business==null||visit.Sim==null||!visit.Sim.IsSelectable||visit.Completed||visit.BasketCount==0)return false;
            Lot lot=Registry.Lot(visit.Business);if(lot==null||lot.IsResidentialLot||lot.IsWorldLot||!visit.Business.Open||Registry.Owns(visit.Sim,visit.Business))return false;BusinessSession session=Market.Session(visit.Business,false);if(session==null||session.Find(visit.SimId)!=visit||visit.Sim.LotCurrent!=lot)return false;
            if(visit.Phase!=VisitPhase.WaitingForCheckout){ClothingDiagnostics.Record("public purchase","begin checkout; basket="+visit.BasketCount,visit.Sim,null);session.BeginCheckout(visit);}return visit.Phase==VisitPhase.WaitingForCheckout;
        }
        public static int Price(ClothingParcel parcel)
        {
            long total=0;if(parcel.Outfits!=null)foreach(ClothingOutfitLine line in parcel.Outfits)total+=(long)ClothingRules.CommunityCategoryPrice(line.CollectionCategory>=0?(ClothingCategory)line.CollectionCategory:ClothingCollection.FromNative(line.Category))*Math.Max(1,line.Units);
            if(parcel.Fake)total=ClothingRules.CommunityCategoryPrice(ClothingCategory.Everyday)*parcel.Quantity;return total<1||total>int.MaxValue?0:(int)total;
        }
        public static ClothingOutfitLine RandomSelection(Sim recipient,ClothingCategory category)
        {
            if(recipient==null)return null;List<ClothingGarment> candidates=ClothingCollection.Available(recipient.SimDescription,category,true,BodyTypes.FullBody);if(candidates.Count==0)return null;
            ClothingGarment garment=RandomUtil.GetRandomObjectFromList(candidates);List<ClothingGarment> selection=new List<ClothingGarment>{garment};SimOutfit outfit=ClothingCollection.Compose(recipient.SimDescription,category,selection);if(outfit==null)return null;
            return new ClothingOutfitLine{Outfit=outfit,RecipientId=recipient.SimDescription.SimDescriptionId,Category=ClothingOutfits.NativeCategory(category),CollectionCategory=(int)category,Garments=selection,Units=1};
        }
        public static void Stop(){CreatingStaff.Clear();}
    }
}
