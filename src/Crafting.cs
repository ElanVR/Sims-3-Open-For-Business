using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.HobbiesSkills;
using Sims3.Gameplay.Objects.HobbiesSkills.Inventing;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Skills;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;

namespace Elanvr.OpenForBusiness
{
    public static class Crafting
    {
        private static bool NativeStation(GameObject obj){return obj is InventionWorkbench||obj is SculptingStation||obj is BotMakingStation;}
        public static bool IsStation(GameObject obj){return NativeStation(obj)
#if GAME
            ||obj is Sims3.Gameplay.Objects.ElanvrBusiness.OFBWorkbench
#endif
            ;}
        public static void Bind(GameObject obj){if(NativeStation(obj)){if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is Produce.Definition)obj.RemoveInteractionByType(Produce.Singleton);obj.AddInteraction(Produce.Singleton);}if(obj is StylingStation){if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is OfferStyling.Definition)obj.RemoveInteractionByType(OfferStyling.Singleton);obj.AddInteraction(OfferStyling.Singleton);}}
        public static StylingStation Station(BusinessData b){Lot lot=Registry.Lot(b);if(lot==null)return null;foreach(StylingStation s in lot.GetObjects<StylingStation>())if(!s.HasBeenDestroyed&&!s.InUse)return s;return null;}
        public static bool ValidNative(InteractionInstance instance){if(instance==null)return false;InteractionInstanceParameters p=instance.GetInteractionParameters();GreyedOutTooltipCallback tooltip=null;return instance.InteractionDefinition.Test(ref p,ref tooltip)==InteractionTestResult.Pass;}
        private static List<InteractionInstance> Choices(Sim sim,GameObject target){
            List<InteractionInstance> result=new List<InteractionInstance>();
            foreach(InteractionObjectPair pair in target.GetAllInteractionsForActor(sim)){
                string type=pair.InteractionDefinition.GetType().FullName;
                if(type.StartsWith(typeof(Crafting).Namespace,StringComparison.Ordinal))continue;
                bool suitable=type.Contains("MakeInvention+")||type.Contains("SculptingStation+CreateSculpture+")||type.Contains("SculptingStation+ContinueSculpture+")||type.Contains("CreateTraitChip+");
                if(!suitable)continue;
                InventionWorkbench.MakeInvention.Definition invention=pair.InteractionDefinition as InventionWorkbench.MakeInvention.Definition;
                if(invention!=null&&(invention.ChosenData==null||invention.MakeMany))continue;
                InteractionInstance instance=pair.InteractionDefinition.CreateInstance(pair.Target,sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);
                if(ValidNative(instance))result.Add(instance);
            }
            return result;
        }
        public static bool RequestCraft(Sim sim,BusinessData b){
            if((!b.Open&&!b.StaffOnDuty)||BusinessSession.HasPendingInteraction(sim)||sim.LotCurrent!=Registry.Lot(b))return false;
#if GAME
            if(WorkbenchService.Request(sim,b))return true;
#endif
            foreach(GameObject obj in sim.LotCurrent.GetObjects<GameObject>())if(NativeStation(obj)&&!obj.InUse){List<InteractionInstance> choices=Choices(sim,obj);if(choices.Count>0)return sim.InteractionQueue.Add(choices[0]);}return false;
        }
#if GAME
        public static bool ManagerCanCraft(Sim sim,BusinessData business)
        {
            if(sim==null||business==null||sim.LotCurrent!=Registry.Lot(business))return false;
            if(WorkbenchService.HasAssignment(sim,business))return true;
            foreach(GameObject obj in sim.LotCurrent.GetObjects<GameObject>())if(!obj.HasBeenDestroyed&&NativeStation(obj))return true;
            return false;
        }
        public static bool ManagerCraftDemand(BusinessData business)
        {
            Lot lot=Registry.Lot(business);if(lot==null)return false;
            foreach(GameObject obj in lot.GetObjects<GameObject>())if(!obj.HasBeenDestroyed&&NativeStation(obj))return true;
            foreach(StaffData staff in business.Employees)if(!staff.Quit&&WorkbenchService.HasAssignment(WorkbenchService.Sim(staff.SimId),business))return true;
            return false;
        }
#endif
        public static bool RequestClean(Sim sim,BusinessData b){
            if((!b.Open&&!b.StaffOnDuty)||BusinessSession.HasPendingInteraction(sim)||sim.LotCurrent!=Registry.Lot(b))return false;
            return Upkeep.Request(sim,b);
        }
        public static void ChooseProduction(Sim sim,GameObject station){
            BusinessData b=Registry.At(station.LotCurrent);if(b==null||!Registry.Owns(sim,b))return;
            List<Sims3.UI.ObjectPicker.RowInfo> rows=new List<Sims3.UI.ObjectPicker.RowInfo>();
            foreach(InteractionInstance instance in Choices(sim,station)){InteractionInstanceParameters p=instance.GetInteractionParameters();string name=instance.InteractionDefinition.GetInteractionName(ref p);rows.Add(BusinessUI.Row(instance,name,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Requiere las habilidades y materiales nativos")));}
            InteractionInstance selected=BusinessUI.Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Fabricación del negocio"),rows) as InteractionInstance;if(selected!=null&&Bootstrap.Ready&&ValidNative(selected))sim.InteractionQueue.Add(selected);
        }
        public static bool RequestMakeover(VisitData v,StylingStation station,Sim stylist){
            if(v==null||!MixedBusiness.CanStartService(v)||v.Completed||v.Pending||v.Sim==null||!v.Business.Open||BusinessSession.HasPendingInteraction(stylist)||station==null||station.InUse||v.Sim.FamilyFunds<v.Business.ServicePrice)return false;
            StylingStation.GetMakeover instance=StylingStation.GetMakeover.Singleton.CreateInstance(station,v.Sim,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true) as StylingStation.GetMakeover;
            if(instance==null)return false;instance.Styler=stylist;instance.ShouldPushOtherHalf=true;Receipt receipt=v.Receipt;int generation=Bootstrap.Generation;instance.OnMakeoverCompleted=delegate(Sim stylee,Sim styler,SkillLevel reaction,Styling.MakeoverOutcome outcome,out float relationshipChange,out bool showedJobIncompleteTns){relationshipChange=0;showedJobIncompleteTns=false;if(Bootstrap.Ready&&generation==Bootstrap.Generation&&Market.Visit(stylee,v.Business)==v&&v.Receipt==receipt&&v.NativeAction==instance&&v.Activity==CustomerActivity.Styling)MakeoverCompleted(v,stylee,styler,reaction,outcome,out relationshipChange,out showedJobIncompleteTns);};
            v.Pending=v.Sim.InteractionQueue.Add(instance);v.NativeAction=v.Pending?instance:null;if(v.Pending){v.Activity=CustomerActivity.Styling;v.Stock=null;CustomerIndicators.Hide(v);}return v.Pending;
        }
        private static void MakeoverCompleted(VisitData v,Sim stylee,Sim styler,SkillLevel reaction,Styling.MakeoverOutcome outcome,out float relationshipChange,out bool showedJobIncompleteTns){
            relationshipChange=0;showedJobIncompleteTns=false;if(v==null||v.DiningParty!=null||MixedBusiness.UnpaidItems(v)>0||v.Completed||!v.Business.Open)return;
            v.Pending=false;v.NativeAction=null;
            if(outcome==Styling.MakeoverOutcome.Success){if(Market.PayService(v,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cambio de imagen"),reaction==SkillLevel.poor?-20:50))relationshipChange=2;}
            else {v.Business.Customer(v.SimId).Change(outcome==Styling.MakeoverOutcome.EpicFailure?-150:-50);v.Completed=true;v.Phase=VisitPhase.Served;}
        }
        public static void ChooseMakeover(Sim stylist,BusinessData b){
            if(SalonService.HasChairs(b)){SalonService.ChooseClient(stylist,b);return;}
            StylingStation station=Station(b);if(station==null||!b.Open)return;
            List<Sims3.UI.ObjectPicker.RowInfo> rows=new List<Sims3.UI.ObjectPicker.RowInfo>();foreach(Sim sim in Registry.Lot(b).GetSims())if(sim!=stylist&&sim.Household!=null&&!Registry.Owns(sim,b)&&sim.SimDescription.YoungAdultOrAbove)rows.Add(BusinessUI.Person(sim,sim.SimDescription,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cambio de imagen · §{0}",b.ServicePrice)));
            Sim selected=BusinessUI.Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Elegir cliente del salón"),rows) as Sim;if(selected==null)return;
            BusinessSession session=Market.Session(b,true);VisitData v=selected.IsSelectable?session.AdmitPlayer(selected):session.Admit(selected);if(v!=null)RequestMakeover(v,station,stylist);
        }
        public static ListenerAction NativeEvent(Event e){
            Sim sim=e.Actor as Sim;if(!Bootstrap.Ready||sim==null)return ListenerAction.Keep;
            BusinessData b=Registry.At(sim.LotCurrent);if(b==null||(!Registry.Owns(sim,b)&&b.Employee(sim.SimDescription.SimDescriptionId)==null))return ListenerAction.Keep;
            GameObject product=e.TargetObject as GameObject;StaffData employee=b.Employee(sim.SimDescription.SimDescriptionId);
            if(product!=null&&employee!=null&&employee.Job==StaffJob.Craft&&Market.CanMark(product))Bootstrap.Defer(delegate{PlaceOutput(b,product);});
            return ListenerAction.Keep;
        }
        private static void PlaceOutput(BusinessData b,GameObject product){
            if(!b.Open||product==null||product.HasBeenDestroyed||Registry.StockFor(product)!=null)return;Inventory inventory=Inventory.ParentInventory(product);
            if(inventory!=null){if(!inventory.TryToRemove(product))return;Vector3 pos=Registry.Lot(b).Position,forward=new Vector3(1,0,0);Sim owner=Registry.Owner(b);if(owner!=null&&owner.LotCurrent==Registry.Lot(b)){pos=owner.Position;forward=owner.ForwardVector;}
                if(!GlobalFunctions.FindGoodLocationNearby(product,ref pos,ref forward)){inventory.TryToAdd(product);return;}product.SetPosition(pos);product.SetForward(forward);product.AddToWorld();if(product.LotCurrent!=Registry.Lot(b)){inventory.TryToMove(product);return;}}
            if(product.LotCurrent==Registry.Lot(b))Market.Mark(b,product);
        }
    }
    public sealed class Produce:ImmediateInteraction<Sim,GameObject>
    {
        [DoesntRequireTuning]public sealed class Definition:ImmediateInteractionDefinition<Sim,GameObject,Produce>{public override string[] GetPath(bool f){return new string[0];}protected override string GetInteractionName(Sim a,GameObject t,InteractionObjectPair p){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Fabricar para el negocio");}protected override bool Test(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tip){return !auto&&Bootstrap.Ready&&Registry.Owns(a,Registry.At(t.LotCurrent));}}
        public static readonly InteractionDefinition Singleton=new Definition();protected override bool Run(){if(BusinessTravel.Defer(Actor,Target,InteractionDefinition,Autonomous))return true;Crafting.ChooseProduction(Actor,Target);return true;}
    }
    public sealed class OfferStyling:ImmediateInteraction<Sim,GameObject>
    {
        [DoesntRequireTuning]public sealed class Definition:ImmediateInteractionDefinition<Sim,GameObject,OfferStyling>{public override string[] GetPath(bool f){return new string[0];}protected override string GetInteractionName(Sim a,GameObject t,InteractionObjectPair p){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Atender cliente del salón");}protected override bool Test(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tip){return !auto&&Bootstrap.Ready&&Registry.Owns(a,Registry.At(t.LotCurrent));}}
        public static readonly InteractionDefinition Singleton=new Definition();protected override bool Run(){if(BusinessTravel.Defer(Actor,Target,InteractionDefinition,Autonomous))return true;Crafting.ChooseMakeover(Actor,Registry.At(Target.LotCurrent));return true;}
    }

    // 0.40.9: the Clean job (one employee) washes dirty dishes, mops, cleans and also repairs what breaks.
    // It used to take any native interaction whose name contained "Clean", so it installed the
    // "self-cleaning" upgrade on the restaurant's sink and never saw a plate. Native clean and repair
    // definitions are now matched by their own interfaces, on objects that need it, and everything
    // the restaurant is using is left alone (see RestaurantUses / DishesWaiting).
    public static class Upkeep
    {
        private const double IdleMinutes=2,SkipMinutes=15,AsideMinutes=10,TableMinutes=5;private const int AttemptLimit=3,ChoiceLimit=8;private const float AsideRange=1.4f;
        private sealed class Attempt{public string Key;public int Count;}
        private static readonly Dictionary<string,double> Skipped=new Dictionary<string,double>();
        private static readonly Dictionary<ulong,Attempt> Attempts=new Dictionary<ulong,Attempt>();
        private static readonly Dictionary<ulong,double> NextLook=new Dictionary<ulong,double>(),NextAside=new Dictionary<ulong,double>(),NextTable=new Dictionary<ulong,double>();
        private static int sGeneration=-1;

        public static bool Request(Sim sim,BusinessData b)
        {
            Fresh();ulong id=sim.SimDescription.SimDescriptionId;if(Waiting(NextLook,id,IdleMinutes))return false;
            InteractionInstance task=Find(sim,b);
            if(task!=null&&sim.InteractionQueue.Add(task)){Bootstrap.Trace("UPKEEP; worker="+id+"; target="+task.Target.ObjectId+"; type="+task.Target.GetType().Name+"; action="+task.InteractionDefinition.GetType().FullName);return true;}
            NextLook[id]=Bootstrap.Now+IdleMinutes;return StepAside(sim,b,id);
        }
        private static void Fresh(){if(sGeneration!=Bootstrap.Generation){sGeneration=Bootstrap.Generation;Skipped.Clear();Attempts.Clear();NextLook.Clear();NextAside.Clear();NextTable.Clear();Left.Clear();}}
        // A guest who had to go in the middle of the meal leaves food nobody will finish: it is cleared like an
        // empty plate instead of keeping the table until it spoils.
        private static readonly List<GameObject> Left=new List<GameObject>();
        public static void Abandon(GameObject dish)
        {Fresh();Left.RemoveAll(delegate(GameObject d){return d.HasBeenDestroyed;});if(dish!=null&&!dish.HasBeenDestroyed&&dish.Parent is IEatingSurface&&!Left.Contains(dish))Left.Add(dish);}
        internal static bool Finished(ServingContainer dish){return !dish.HasFood||dish.IsSpoiled||Left.Contains(dish);}
        // A free waiter also takes the dishes left on a table by guests who are gone: the table is not
        // offered again until they are off it. Live tables come first.
        public static bool ClearTable(Sim sim,BusinessData b)
        {
            Fresh();ulong id=sim.SimDescription.SimDescriptionId;if(Waiting(NextTable,id,TableMinutes))return false;NextTable[id]=Bootstrap.Now+TableMinutes;
            BusinessSession session=Market.Session(b,false);if(session==null||session.DiningParties==null||DishesWaiting(session)||FreeWashers(sim.LotCurrent)==0)return false;
            foreach(RestaurantParty p in session.DiningParties)if(p!=null&&!p.ReservationReleased&&(p.Stage==RestaurantStage.WaitingOrder||p.Stage==RestaurantStage.ReadyToServe))return false;
            List<GameObject> dishes=new List<GameObject>();
            foreach(ServingContainer dish in sim.LotCurrent.GetObjects<ServingContainer>()){
                if(dish==null||dish.HasBeenDestroyed||!dish.InWorld||dish.InUse||!dish.Washable||!Finished(dish)||!(dish.Parent is IEatingSurface))continue;
                if(IsSkipped(dish.ObjectId.ToString())||WorkbenchRobotJobs.Protected(dish)||RestaurantUses(session,b,dish)||SeatTaken(dish.Parent as GameObject)||Claimed(sim,dish))continue;
                dishes.Add(dish);
            }
            Nearest(dishes,sim);
            foreach(GameObject dish in dishes){
                InteractionInstance wash=UpkeepDish.Singleton.CreateInstance(dish,sim,Priority,false,true);if(!ValidNative(wash))continue;
                Count(sim,dish.ObjectId.ToString(),wash);if(!sim.InteractionQueue.Add(wash))return false;
                Bootstrap.Trace("UPKEEP_TABLE; waiter="+id+"; dish="+dish.ObjectId);return true;
            }
            return false;
        }
        private static bool Waiting(Dictionary<ulong,double> next,ulong id,double span){double until;return next.TryGetValue(id,out until)&&Bootstrap.Now<until&&until-Bootstrap.Now<=span;}

        // Repairs first (a broken sink stops the dishes), then dishes, puddles and everything else, nearest first.
        private static InteractionInstance Find(Sim sim,BusinessData b)
        {
            Lot lot=sim.LotCurrent;BusinessSession session=Market.Session(b,false);bool dishesWaiting=DishesWaiting(session)&&FreeWashers(lot)<2;
            List<GameObject> broken=new List<GameObject>(),dishes=new List<GameObject>(),dirty=new List<GameObject>();
            foreach(GameObject obj in lot.GetObjects<GameObject>()){
                if(obj==null||obj is Sim||obj.HasBeenDestroyed||!obj.InWorld||obj.InUse)continue;
                ServingContainer dish=obj as ServingContainer;bool isBroken=IsBroken(obj);
                if(!isBroken&&(dish==null?obj is Book||!Lot.DoesObjectNeedCleaning(obj):!dish.Washable||!Finished(dish)))continue;
                if(IsSkipped(obj.ObjectId.ToString())||WorkbenchRobotJobs.Protected(obj)||RestaurantUses(session,b,obj)||Claimed(sim,obj))continue;
                if(isBroken)broken.Add(obj);else if(dish!=null){if(!dishesWaiting&&!SeatTaken(obj.Parent as GameObject))dishes.Add(obj);}else if(!dishesWaiting||!IsWasher(obj))dirty.Add(obj);
            }
            // Natively a singed Sim who touches wiring again is electrocuted: wait until the moodlet is gone.
            bool singed=sim.BuffManager!=null&&sim.BuffManager.HasElement(BuffNames.SingedElectricity);
            Nearest(broken,sim);int tried=0;
            foreach(GameObject obj in broken){
                if(singed&&obj.Repairable.ObjectRepairableType==RepairableComponent.RepairableType.Electrical)continue;
                if(++tried>ChoiceLimit)break;InteractionInstance repair=Choice(sim,obj,true);if(repair!=null)return Count(sim,obj.ObjectId.ToString(),repair);
            }
            Nearest(dishes,sim);tried=0;
            foreach(GameObject obj in dishes){
                if(++tried>ChoiceLimit)break;InteractionInstance wash=UpkeepDish.Singleton.CreateInstance(obj,sim,Priority,false,true);if(ValidNative(wash))return Count(sim,obj.ObjectId.ToString(),wash);
            }
            InteractionInstance mop=Mop(sim,lot);if(mop!=null)return mop;
            Nearest(dirty,sim);tried=0;
            foreach(GameObject obj in dirty){if(++tried>ChoiceLimit)break;InteractionInstance clean=Choice(sim,obj,false);if(clean!=null)return Count(sim,obj.ObjectId.ToString(),clean);}
            return null;
        }
        private static bool ValidNative(InteractionInstance instance){return Crafting.ValidNative(instance);}
        private static InteractionPriority Priority{get{return new InteractionPriority(InteractionPriorityLevel.UserDirected);}}
        public static bool IsBroken(GameObject obj){RepairableComponent r=obj.Repairable;return r!=null&&r.Broken;}
        private static bool IsWasher(GameObject obj){return obj is Sims3.Gameplay.Objects.Plumbing.Sink||obj is Sims3.Gameplay.Objects.Appliances.Dishwasher;}
        private static void Nearest(List<GameObject> list,Sim sim){Vector3 from=sim.Position;list.Sort(delegate(GameObject a,GameObject b){return (a.Position-from).LengthSqr().CompareTo((b.Position-from).LengthSqr());});}
        // The definitions the native maid and repair technician use; never an upgrade.
        private static InteractionInstance Choice(Sim sim,GameObject obj,bool repair)
        {
            foreach(InteractionObjectPair pair in obj.GetAllInteractionsForActor(sim)){
                InteractionDefinition d=pair.InteractionDefinition;if(d==null)continue;
                string type=d.GetType().FullName;if(type.StartsWith(typeof(Upkeep).Namespace,StringComparison.Ordinal)||type.IndexOf("Upgrade",StringComparison.Ordinal)>=0||type.IndexOf("DEBUG",StringComparison.Ordinal)>=0)continue;
                bool suitable=repair?d is RepairableComponent.IRepairingInteractionDefinition:d is CleanableComponent.ICleaningInteractionDefinition||pair.Tradeoff!=null&&pair.Tradeoff.SatisfiesCommodity(CommodityKind.TraitNeat);
                if(!suitable)continue;
                InteractionInstance instance=d.CreateInstance(pair.Target,sim,Priority,false,true);if(ValidNative(instance))return instance;
            }
            return null;
        }
        private static InteractionInstance Mop(Sim sim,Lot lot)
        {
            bool burnt=false;Vector3 best=Vector3.Invalid;float distance=float.MaxValue;
            foreach(LotLocation tile in World.GetBurntTiles(lot.LotId,LotLocation.Invalid))NearTile(sim,lot,tile,true,ref burnt,ref best,ref distance);
            foreach(LotLocation tile in World.GetPuddles(lot.LotId,LotLocation.Invalid))NearTile(sim,lot,tile,false,ref burnt,ref best,ref distance);
            if(distance==float.MaxValue)return null;
            Terrain.Mopping mop=(burnt?Terrain.MopBurnt.Singleton:Terrain.MopPuddle.Singleton).CreateInstance(Terrain.Singleton,sim,Priority,false,true)as Terrain.Mopping;if(mop==null)return null;
            GameObjectHit hit=new GameObjectHit(GameObjectHitType.LotTerrain);hit.mPoint=best;mop.Hit=hit;return Count(sim,TileKey(best),mop);
        }
        private static string TileKey(Vector3 p){return "tile:"+(int)p.x+","+(int)p.y+","+(int)p.z;}
        // The native mop only works on built floor; a puddle on the grass dries by itself.
        private static void NearTile(Sim sim,Lot lot,LotLocation tile,bool isBurnt,ref bool burnt,ref Vector3 best,ref float distance)
        {Vector3 p=Vector3.Empty;World.GetWorldPosition(lot.LotId,tile,ref p);if(World.GetTerrainType(p)!=TerrainType.LotFloor)return;float d=(p-sim.Position).LengthSqr();if(d<distance&&!IsSkipped(TileKey(p))){distance=d;best=p;burnt=isBurnt;}}

        // The same target chosen over and over is one this Sim cannot finish (no route): let it rest.
        private static InteractionInstance Count(Sim sim,string key,InteractionInstance task)
        {
            ulong id=sim.SimDescription.SimDescriptionId;Attempt a;if(!Attempts.TryGetValue(id,out a)){a=new Attempt();Attempts[id]=a;}
            if(a.Key!=key){a.Key=key;a.Count=0;}if(++a.Count>=AttemptLimit){Skipped[key]=Bootstrap.Now+SkipMinutes;a.Count=0;}
            return task;
        }
        private static bool IsSkipped(string key){double until;if(!Skipped.TryGetValue(key,out until))return false;if(Bootstrap.Now<until&&until-Bootstrap.Now<=SkipMinutes)return true;Skipped.Remove(key);return false;}
        private static bool Claimed(Sim sim,GameObject obj)
        {
            foreach(Sim other in sim.LotCurrent.GetSims())if(other!=null&&other!=sim&&other.InteractionQueue!=null)foreach(InteractionInstance next in other.InteractionQueue.InteractionList)if(next!=null&&!next.Cancelled&&next.Target==obj)return true;
            return false;
        }

        // Everything a live party or the open kitchen depends on.
        public static bool RestaurantUses(BusinessSession session,BusinessData b,GameObject obj)
        {
            if(obj is Sims3.Gameplay.Objects.ElanvrBusiness.RestaurantStove){
                Sims3.Gameplay.Objects.ElanvrBusiness.RestaurantStove stove=(Sims3.Gameplay.Objects.ElanvrBusiness.RestaurantStove)obj;
                if(b.Open||stove.IsCookingSomething()||stove.GetContainedObject(Sims3.Gameplay.Objects.ElanvrBusiness.RestaurantStove.PassSlot)!=null)return true;
            }else if(obj.GetType().Namespace=="Sims3.Gameplay.Objects.ElanvrBusiness")return true;
            if(session==null||session.DiningParties==null)return false;
            foreach(RestaurantParty p in session.DiningParties){
                if(p==null||p.ReservationReleased)continue;if(p.Kitchen==obj||p.Tray==obj||p.SceneHelpers!=null&&p.SceneHelpers.Contains(obj))return true;
                foreach(RestaurantDiner d in p.Diners)if(d.Plate==obj||!d.Removed&&p.SeatingReserved&&(d.Table==obj||d.Chair==obj||d.Table!=null&&obj.Parent==d.Table))return true;
            }
            return false;
        }
        // Plates the waiters still have to wash: they come first at the only free sink.
        private static bool DishesWaiting(BusinessSession session)
        {
            if(session==null||session.DiningParties==null)return false;
            foreach(RestaurantParty p in session.DiningParties)if(p!=null&&!p.ReservationReleased)foreach(RestaurantDiner d in p.Diners)if(d.Plate!=null&&!d.Plate.HasBeenDestroyed&&(d.Eaten||p.Stage==RestaurantStage.ClearingCourse||p.Stage==RestaurantStage.Paid))return true;
            return false;
        }
        private static int FreeWashers(Lot lot){int n=0;foreach(GameObject obj in lot.GetObjects<GameObject>())if(IsWasher(obj)&&obj.InWorld&&!obj.HasBeenDestroyed&&!obj.InUse&&!IsBroken(obj))n++;return n;}
        internal static bool SeatTaken(GameObject table)
        {
            IEatingSurface surface=table as IEatingSurface;if(surface==null||surface.FoodSlotPairs==null)return false;
            foreach(SlotPair pair in surface.FoodSlotPairs){GameObject chair=pair==null?null:table.GetContainedObject(pair.ChairSlot)as GameObject;if(chair!=null&&chair.InUse)return true;}
            return false;
        }

        // Nothing to do: never wait where waiters, cooks or diners have to stand.
        private static bool StepAside(Sim sim,BusinessData b,ulong id)
        {
            if(!MixedBusiness.HasDining(b)||Waiting(NextAside,id,AsideMinutes))return false;
            BusinessSession session=Market.Session(b,false);GameObject near=null;float distance=AsideRange*AsideRange;
            foreach(GameObject obj in sim.LotCurrent.GetObjects<GameObject>()){
                if(obj==null||obj.HasBeenDestroyed||!obj.InWorld||obj.RoomId!=sim.RoomId)continue;float d=(obj.Position-sim.Position).LengthSqr();if(d>=distance)continue;
                if(IsWasher(obj)||obj is Sims3.Gameplay.Objects.ElanvrBusiness.RestaurantStove||obj is Sims3.Gameplay.Objects.ElanvrBusiness.RestaurantHostStand||SeatOf(session,obj)){near=obj;distance=d;}
            }
            if(near==null)return false;NextAside[id]=Bootstrap.Now+AsideMinutes;
            Bootstrap.Trace("UPKEEP_ASIDE; worker="+id+"; from="+near.ObjectId+"; type="+near.GetType().Name);
            return sim.InteractionQueue.Add(UpkeepAside.Singleton.CreateInstance(near,sim,Priority,false,true));
        }
        private static bool SeatOf(BusinessSession session,GameObject obj)
        {if(session!=null&&session.DiningParties!=null)foreach(RestaurantParty p in session.DiningParties)if(p!=null&&!p.ReservationReleased&&p.SeatingReserved)foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&d.Chair==obj)return true;return false;}
        internal static bool Working(Sim sim){return OnJob(sim,false);}
        internal static bool Washing(Sim sim){return OnJob(sim,true);}
        private static bool OnJob(Sim sim,bool waiters)
        {BusinessData b=sim==null||sim.HasBeenDestroyed?null:Registry.At(sim.LotCurrent);StaffData e=b==null?null:b.Employee(sim.SimDescription.SimDescriptionId);return Bootstrap.Ready&&e!=null&&!e.Quit&&(e.Job==StaffJob.Clean||waiters&&e.Job==StaffJob.Waiter);}
        internal static bool Reserved(Sim sim,GameObject obj){BusinessData b=Registry.At(sim.LotCurrent);return b==null||WorkbenchRobotJobs.Protected(obj)||RestaurantUses(Market.Session(b,false),b,obj);}
    }

    // One dish to the sink or dishwasher. The native clean-up goes on by itself to every other empty
    // dish of the room, including those of diners still at their table.
    public sealed class UpkeepDish:Interaction<Sim,ServingContainer>
    {
        [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,ServingContainer,UpkeepDish>
        {
            protected override string GetInteractionName(Sim actor,ServingContainer target,InteractionObjectPair pair){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Limpiar la mesa");}
            protected override bool Test(Sim actor,ServingContainer target,bool autonomous,ref GreyedOutTooltipCallback tip){return target!=null&&!target.HasBeenDestroyed&&target.Washable&&Upkeep.Finished(target)&&Upkeep.Washing(actor);}
        }
        public static readonly InteractionDefinition Singleton=new Definition();
        private bool Free{get{return Target!=null&&!Target.HasBeenDestroyed&&!(Target.Parent is Sim)&&!Upkeep.Reserved(Actor,Target)&&!Upkeep.SeatTaken(Target.Parent as GameObject);}}
        protected override bool Run()
        {
            RestaurantNative.FoldUmbrella(Actor);if(!Free||Actor.IsHoldingAnything())return false;
            GameObject washer=RestaurantNativeAction.FindWasher(Actor);if(washer==null)return false;
            StandardEntry(false);
            try{
                if(!CarrySystem.PickUp(Actor,Target)||Actor.GetObjectInRightHand()!=Target)return false;
                InteractionInstance wash=Actor.InteractionQueue.PushAsContinuation(washer is Sims3.Gameplay.Objects.Appliances.Dishwasher?Sims3.Gameplay.Objects.Appliances.Dishwasher.UseDishwasher.Singleton:Sims3.Gameplay.Objects.Plumbing.Sink.WashDishes.Singleton,washer,true);
                if(wash!=null&&Actor.InteractionQueue.HasInteraction(wash))return true;
                Food.PutHeldObjectDownOnCounterTableOrFloor(Actor,SurfaceType.Normal);return false;
            }finally{StandardExit(false,false);}
        }
    }
    public sealed class UpkeepAside:Interaction<Sim,GameObject>
    {
        [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,GameObject,UpkeepAside>
        {
            protected override string GetInteractionName(Sim actor,GameObject target,InteractionObjectPair pair){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Limpieza");}
            protected override bool Test(Sim actor,GameObject target,bool autonomous,ref GreyedOutTooltipCallback tip){return target!=null&&!target.HasBeenDestroyed&&Upkeep.Working(actor);}
        }
        public static readonly InteractionDefinition Singleton=new Definition();
        protected override bool Run(){return Actor.RouteToObjectRadialRange(Target,2.5f,5f);}
    }
}
