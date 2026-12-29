using System;
using System.Collections.Generic;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Objects.Electronics;
using Sims3.Gameplay.Objects.Register;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;

[assembly:Tunable]
[assembly:PersistableStatic]
[assembly:System.Reflection.AssemblyVersion("0.40.19.0")]
namespace Elanvr.OpenForBusiness
{
    public static class Bootstrap
    {
        // TS3 Mono: Assembly.GetName() throws in the startup lambda; keep in step with AssemblyVersion.
        public const string VersionText="0.40.19";
        [Tunable] private static bool kInstantiator=false;
        public static int Generation;
        public static bool Ready;
        public static bool Retired;
        private static AlarmHandle sAlarm=AlarmHandle.kInvalidHandle;
        private static readonly List<EventListener> sListeners=new List<EventListener>();
        static Bootstrap()
        {
            World.OnWorldLoadFinishedEventHandler+=Loaded;
            World.OnWorldQuitEventHandler+=Quit;
            World.OnObjectPlacedInLotEventHandler+=Placed;
        }
        public static double Now { get { return SimClock.ConvertFromTicks(SimClock.CurrentTicks,TimeUnit.Minutes); } }
        private static void Loaded(object sender,EventArgs e)
        {
            Retired=false;
            // Tuning instantiates this type; it is not a second enable/disable switch.
            // A restored world must initialize even if the private tuning value is false.
            try { Stop(true); } catch(Exception ex){Error("LoadCleanup",ex);}
            Trace("WorldLoadFinished: queued startup; tuning="+kInstantiator);
            int generation=Generation;
            Defer(delegate {
                if(generation!=Generation)return;
                Trace("Live startup: begin");
                TradeAnimationSession.RecoverProps();TicketAdmission.RecoverProps();
                CustomerIndicators.Recover();
                PurchaseInterestDiagnostics.Reset();
                ClothingDiagnostics.Reset();
                Trace("Persistence startup: saved businesses="+Registry.Data.Businesses.Count);
                Market.Recover();
                Trace("Persistence startup: recovered businesses="+Registry.Data.Businesses.Count);
                ClothingFittingJourney.RecoverOrphans();
                foreach(FittingBooth booth in Sims3.Gameplay.Queries.GetObjects<FittingBooth>())booth.Recover();
                foreach(ClothingStepStool stool in Sims3.Gameplay.Queries.GetObjects<ClothingStepStool>())stool.Recover();
                foreach(Computer c in Sims3.Gameplay.Queries.GetObjects<Computer>()) BindSafely(c);
                foreach(Phone p in Sims3.Gameplay.Queries.GetObjects<Phone>()) BindSafely(p);
                foreach(Mailbox mailbox in Sims3.Gameplay.Queries.GetObjects<Mailbox>()) BindSafely(mailbox);
                foreach(ShoppingRegister r in Sims3.Gameplay.Queries.GetObjects<ShoppingRegister>()) BindSafely(r);
                foreach(ConsignmentRegister r in Sims3.Gameplay.Queries.GetObjects<ConsignmentRegister>()) BindSafely(r);
                foreach(Lot lot in LotManager.AllLots) BindSafely(lot);
                foreach(Sim sim in Sims3.Gameplay.Queries.GetObjects<Sim>()) BindSafely(sim);
                foreach(BusinessData b in Registry.Data.Businesses) if(b.World==(int)GameUtils.GetCurrentWorld()) Market.BindLot(b);
                Ready=true;BusinessUseRules.Refresh();BusinessPerkRuntime.Start();CustomerConversation.Start();
#if GAME
                WorkbenchProducts.Start();RestaurantCoupons.Start();
#endif
                ClothingCollection.AskFirstUse();ClothingAccess.ScheduleRefresh();PublicRetail.Start();ClothingCommunity.Refresh();PetShop.Refresh();
                OFBDebug.Register();
                try{BusinessHud.Start();}catch(Exception ex){Error("HudStart",ex);}
                try{EmployeeMarkers.Start();}catch(Exception ex){Error("MarkersStart",ex);}
                try{TalentBadges.Start();}catch(Exception ex){Error("BadgesStart",ex);}
                try{CustomerLoyaltyHeadlines.Start();}catch(Exception ex){Error("LoyaltyHeadlinesStart",ex);}
                sListeners.Add(EventTracker.AddListener(EventTypeId.kSimInstantiated,Instantiated));
                sListeners.Add(EventTracker.AddListener(EventTypeId.kGaveMakeover,Crafting.NativeEvent));
                sListeners.Add(EventTracker.AddListener(EventTypeId.kCreatedInvention,Crafting.NativeEvent));
                sListeners.Add(EventTracker.AddListener(EventTypeId.kSculptureMade,Crafting.NativeEvent));
                sListeners.Add(EventTracker.AddListener(EventTypeId.kCookedMeal,Crafting.NativeEvent));
                sListeners.Add(EventTracker.AddListener(EventTypeId.kCollectedWildFlower,Crafting.NativeEvent));
                sListeners.Add(EventTracker.AddListener(EventTypeId.kCreatedBot,Crafting.NativeEvent));
                sAlarm=AlarmManager.Global.AddAlarmRepeating(2f,TimeUnit.Minutes,Tick,2f,TimeUnit.Minutes,
                    "Abren Negocios: mantenimiento",AlarmType.NeverPersisted,null);
                Trace("Live startup: ready; active actor="+(Sim.ActiveActor==null?"none":Sim.ActiveActor.ObjectId.ToString()));
                AwningBuilder.Recover();try{AwningVisibility.Start();}catch(Exception ex){Error("AwningVisibilityStart",ex);}CatalogDiagnostics.Trace();BusinessCatalogCollection.Start();try{BusinessCatalogIdentity.Start();}catch(Exception ex){Error("CatalogIdentityStart",ex);}try{AwningToolUI.Start();}catch(Exception ex){Error("AwningToolStart",ex);}DisplayFood.Tick();
                Notify(Sim.ActiveActor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Versión {0} cargada. Usa ofbdebug on para registrar el diagnóstico completo y ofbdebug off para cerrarlo.",VersionText),false);
            });
        }
        private static ListenerAction Instantiated(Event e)
        { Sim sim=e.TargetObject as Sim ?? e.Actor as Sim; if(sim!=null)Defer(delegate{Bind(sim);foreach(FittingBooth booth in Sims3.Gameplay.Queries.GetObjects<FittingBooth>())if(!booth.Busy&&(booth.HiddenActors.Contains(sim.SimDescription.SimDescriptionId)||booth.PreviewActor==sim.SimDescription.SimDescriptionId))booth.Recover();}); return ListenerAction.Keep; }
        private static void Placed(object sender,EventArgs e)
        { World.OnObjectPlacedInLotEventArgs placed=e as World.OnObjectPlacedInLotEventArgs; if(Ready && placed!=null){BusinessBuildTools.Defer(delegate{ClearFlatShadow(GameObject.GetObject(placed.ObjectId));});Defer(delegate { Bind(GameObject.GetObject(placed.ObjectId)); });} }
        private static void Tick()
        {
            if(!Ready || !GameStates.IsLiveState)return;
            try { OFBDebug.Register();OFBDebug.Process();if(ModRemoval.Process())return;ClothingCollection.ScheduleFirstUse();ClothingCommunity.Refresh();PetShop.Refresh();BusinessHud.Start();CommercialBusiness.Tick();DisplayFood.Tick();ShopFixtures.Tick();Market.Tick();EmployeeRouting.Maintain();BusinessIdlePolicy.Tick();BusinessUseRules.Refresh();BusinessPerkRuntime.Tick();
#if GAME
 RestaurantCoupons.Tick();
#endif
 OFBDebug.Checkpoint("MAINTENANCE_END",false); }
            catch(ResetException){throw;}
            catch(Exception ex){Error("Tick",ex);}
        }
        private static void Quit(object sender,EventArgs e) { try{Stop();}finally{OFBDebug.WorldQuit();Registry.Clear();} }
        private static void Stop(){Stop(false);}
        public static void RetireForRemoval(){Stop(false);Retired=true;}
        private static void Stop(bool preserveSessions)
        {
            // World quit callbacks cannot suspend into a disappearing SACS.
            // Invalidate every deferred task and animation gate BEFORE cleanup.
            Ready=false;Generation++;Trace("World cleanup: begin; preserveSessions="+preserveSessions);
#if GAME
            Cleanup("WorkbenchProducts",WorkbenchProducts.Stop);
#endif
            Cleanup("PerkRally",BusinessPerkRallyScene.Shutdown);Cleanup("PerkHighlight",BusinessPerkSelf.ClearHighlight);Cleanup("ClothingDiagnostics",ClothingDiagnostics.Shutdown);Cleanup("ClothingScenes",ClothingAnimationSession.Shutdown);Cleanup("ClothingBoothSocials",ClothingBoothSocials.Shutdown);Cleanup("ClothingPreviews",ClothingTrial.Shutdown);Cleanup("ClothingChildStools",ClothingChildStool.Shutdown);
            Cleanup("Clothing3DPreview",ClothingSimPreview.StopAll);Cleanup("BusinessUse",BusinessUseRules.Stop);Cleanup("CommunityStaff",CommunityStaff.Stop);Cleanup("EmployeeEmployment",EmployeeEmployment.Stop);Cleanup("EmployeeBreaks",EmployeeBreaks.Stop);Cleanup("SaleUse",SaleUse.RestoreAll);Cleanup("ModRemoval",ModRemoval.Stop);Cleanup("ClothingAccess",ClothingAccess.Restore);Cleanup("ClothingCollection",ClothingCollection.Stop);
            Cleanup("AwningVisibility",AwningVisibility.Stop);Cleanup("AwningTool",AwningToolUI.Stop);Cleanup("CatalogIdentity",BusinessCatalogIdentity.Stop);Cleanup("BusinessCatalog",BusinessCatalogCollection.Stop);Cleanup("DisplayFood",DisplayFood.Stop);
            
#if GAME
 Cleanup("RestaurantCoupons",RestaurantCoupons.Stop);
#endif
            Cleanup("PublicRetail",PublicRetail.Stop);Cleanup("EmployeeRouting",EmployeeRouting.Stop);Cleanup("StaffArrival",StaffArrival.Stop);Cleanup("BusinessIdlePolicy",BusinessIdlePolicy.Stop);Cleanup("Salon",SalonService.Stop);Cleanup("CommunityBusinesses",ClothingCommunity.Stop);Cleanup("PetShop",PetShop.Stop);Cleanup("CommercialObjects",CommercialBusiness.Stop);
            Cleanup("BusinessPerks",BusinessPerkRuntime.Stop);Cleanup("CustomerConversation",CustomerConversation.Stop);Cleanup("LoyaltyHeadlines",CustomerLoyaltyHeadlines.Stop);
            Cleanup("TalentBadges",TalentBadges.Stop);Cleanup("Diagnostics",CheckoutDiagnostics.Shutdown);Cleanup("Restaurant",RestaurantFlow.Stop);Cleanup("BuildTools",BusinessBuildTools.Shutdown);Cleanup("SaleTool",SaleTool.Stop);Cleanup("EmployeeMarkers",EmployeeMarkers.Stop);Cleanup("RetailConsideration",RetailConsideration.Stop);Cleanup("CustomerIndicators",CustomerIndicators.Stop);Cleanup("WindowShopping",CustomerWindowShopping.Stop);Cleanup("BusinessHud",BusinessHud.Stop);
            Cleanup("Alarm",delegate{if(sAlarm!=AlarmHandle.kInvalidHandle && AlarmManager.Global!=null)AlarmManager.Global.RemoveAlarm(sAlarm);});
            sAlarm=AlarmHandle.kInvalidHandle;
            foreach(EventListener listener in sListeners){EventListener owned=listener;Cleanup("EventListener",delegate{EventTracker.RemoveListener(owned);});}
            sListeners.Clear();if(!preserveSessions)Cleanup("Market",Market.Stop);
            Trace("World cleanup: complete; "+PurchaseInterestDiagnostics.Summary+"\n"+CustomerLoyaltyHeadlines.Status+"\n"+ClothingDiagnostics.Recent);
        }
        private static void Cleanup(string label,Sims3.Gameplay.Function action)
        {Trace("World cleanup: "+label+" begin");try{action();}catch(Exception ex){Error("Cleanup "+label,ex);}Trace("World cleanup: "+label+" end");}
        private static void ClearFlatShadow(GameObject obj)
        {if(!Retired&&obj!=null&&!obj.HasBeenDestroyed&&obj.GetType().Namespace=="Sims3.Gameplay.Objects.ElanvrBusiness")Sims3.SimIFace.Objects.EnableDropShadow(obj.ObjectId,false);}
        public static void Bind(GameObject obj)
        {
            if(Retired||obj==null||obj.HasBeenDestroyed)return;
            ClearFlatShadow(obj);

#if GAME
            FoodRestock.Capture(Registry.StockFor(obj),obj);
            Sim servoSim=obj as Sim;if(servoSim!=null&&WorkbenchServoNeeds.IsServo(servoSim)){WorkbenchServoNeeds.Bind(servoSim);WorkbenchServoCommand.Bind(servoSim);}
            CraftedRestock.Capture(Registry.StockFor(obj),obj);
            Sims3.Gameplay.Objects.ElanvrBusiness.OFBWorkbench bench=obj as Sims3.Gameplay.Objects.ElanvrBusiness.OFBWorkbench;if(bench!=null)WorkbenchService.Bind(bench);
            Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchArtifact craft=obj as Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchArtifact;if(craft!=null)WorkbenchProducts.Bind(craft);
#endif
            BusinessUseRules.Restore(obj);SaleUse.Bind(obj);if(ModRemoval.InProgress)return;
            ClothingAccess.Bind(obj);CommercialBusiness.Bind(obj);ShopFixtures.Bind(obj);PetShopDisplay petDisplay=obj as PetShopDisplay;if(petDisplay!=null)PetShop.Bind(petDisplay);
            if(obj is Computer || obj is Phone || obj is Sim){RemoveDefinitions(obj,Manage.Singleton);RemoveDefinitions(obj,BusinessPhone.Start);Sim sim=obj as Sim;PhoneCell cell=sim==null||sim.Inventory==null?null:sim.Inventory.Find<PhoneCell>();if(cell!=null)Bind(cell);else{bool mobile=obj is Sim;for(int command=0;command<6;command++)obj.AddInteraction(new BusinessPhone.Definition(command,mobile));}}
            if(obj is Computer){RemoveDefinitions(obj,OpenOwnedBusiness.Singleton);obj.AddInteraction(OpenOwnedBusiness.Singleton);}
            if(obj is PhoneCell&&obj.ItemComp!=null){foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.ItemComp.InteractionsInventory))if(pair.InteractionDefinition is BusinessPhone.Definition)obj.ItemComp.InteractionsInventory.Remove(pair);for(int command=0;command<6;command++)obj.AddInventoryInteraction(new BusinessPhone.Definition(command,false));}
            if(obj is Lot){RemoveDefinitions(obj,Manage.Singleton);obj.AddInteraction(Manage.Singleton);}
            if(obj is Lot){RemoveDefinitions(obj,VenueEntry.Singleton);obj.AddInteraction(VenueEntry.Singleton);}
            if(obj is Sim) { RemoveDefinitions(obj,EmployeeHire.Singleton);obj.AddInteraction(EmployeeHire.Singleton);RemoveDefinitions(obj,BusinessSocial.Singleton);obj.AddInteraction(BusinessSocial.Singleton);BusinessPerkBinding.Bind((Sim)obj);EmployeeManagement.Bind((Sim)obj);DebugSimInteractions.Bind((Sim)obj); }
            if(obj is ShoppingRegister||obj is ConsignmentRegister){
                InteractionDefinition[] actions={Manage.Singleton,WorkRegister.Singleton,WorkRegister.TheseCustomersSingleton,RegisterPrice.Singleton,AssignRegister.Singleton,PayAtRegister.Singleton};
                foreach(InteractionDefinition action in actions)RemoveDefinitions(obj,action);
                if(obj is BusinessRegister)foreach(InteractionDefinition action in actions)if(action!=Manage.Singleton)obj.AddInteraction(action);
            }
            if(obj is Phone)BusinessPerkBinding.BindPhone((Phone)obj);
            if(obj is Mailbox)DebugMailboxInteractions.Bind((Mailbox)obj);
            BusinessData b=Registry.At(obj.LotCurrent);
            RemoveDefinitions(obj,BusinessSign.Open);
            OpenClosedSign sign=obj as OpenClosedSign;if(sign!=null){obj.AddInteraction(BusinessSign.Open);obj.AddInteraction(BusinessSign.Call);obj.AddInteraction(BusinessSign.Dismiss);sign.RefreshState(false);}
            RestaurantInteractions.Bind(obj);if(obj is SalonChair)SalonService.Bind((SalonChair)obj);VenuePosts.Bind(obj);StockControl.Bind(obj);if(b==null){BusinessUseRules.Bind(obj);return;}
            if(obj is PetShopDisplay)RemoveDefinitions(obj,Browse.Singleton);
            else if(Registry.StockFor(obj)!=null) {RemoveDefinitions(obj,Browse.Singleton);if(!(obj is RestockSign))obj.AddInteraction(Browse.Singleton);}
            ClothingRetail.Bind(obj);
            if(obj is RestockSign){RestockItem.Definition restock=new RestockItem.Definition(Registry.StockFor(obj));RemoveDefinitions(obj,restock);obj.AddInteraction(restock);}
            Crafting.Bind(obj);BusinessUseRules.Bind(obj);
#if GAME
            SmallPetRetail.Bind(obj);
#endif

        }
        private static void BindSafely(GameObject obj){try{Bind(obj);}catch(ResetException){throw;}catch(Exception ex){Error("Bind "+(obj==null?"null":obj.GetType().FullName),ex);}}
        private static void RemoveDefinitions(GameObject obj,InteractionDefinition definition){if(obj.Interactions==null)return;foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition!=null&&pair.InteractionDefinition.GetType()==definition.GetType())obj.RemoveInteractionByType(definition);}
        public static void Defer(Sims3.Gameplay.Function action) { Simulator.AddObject(new LiveTask(action,Generation)); }
        public static void Notify(Sim sim,string message,bool bad)
        { Trace("NOTIFY; sim="+(sim==null||sim.SimDescription==null?0:sim.SimDescription.SimDescriptionId)+"; bad="+bad+"; text="+message);if(sim==null||!sim.IsSelectable)return;sim.ShowTNSIfSelectable(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Abren Negocios\n{0}",message),bad?StyledNotification.NotificationStyle.kGameMessageNegative:StyledNotification.NotificationStyle.kGameMessagePositive,ObjectGuid.InvalidObjectGuid,sim.ObjectId); }
        public static void Trace(string stage){OFBDebug.Write("TRACE",stage);}
        public static void Error(string where,Exception ex){OFBDebug.Write("ERROR",where+": "+ex);}
        public static void RuntimeReport(string message){OFBDebug.Write("REPORT",message);}

    }
    [Persistable(false)]
    internal sealed class LiveTask:Task
    {
        private readonly Sims3.Gameplay.Function mAction; private readonly int mGeneration;private bool mDone;
        public LiveTask(Sims3.Gameplay.Function action,int generation){mAction=action;mGeneration=generation;}
        public override void Simulate()
        {
            if(mDone)return;
            if(mGeneration!=Bootstrap.Generation){mDone=true;Simulator.DestroyObject(ObjectId);return;}
            if(!GameStates.IsLiveState||Sim.ActiveActor==null)return;
            mDone=true;
            try{mAction();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("LiveTask",ex);}
            finally{Simulator.DestroyObject(ObjectId);}
        }
    }
}
