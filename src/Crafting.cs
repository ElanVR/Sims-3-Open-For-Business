using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.HobbiesSkills;
using Sims3.Gameplay.Objects.HobbiesSkills.Inventing;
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
        private static List<InteractionInstance> Choices(Sim sim,GameObject target,bool clean){
            List<InteractionInstance> result=new List<InteractionInstance>();
            foreach(InteractionObjectPair pair in target.GetAllInteractionsForActor(sim)){
                string type=pair.InteractionDefinition.GetType().FullName;
                if(type.StartsWith(typeof(Crafting).Namespace,StringComparison.Ordinal))continue;
                bool suitable=clean?type.Contains("Clean"):type.Contains("MakeInvention+")||type.Contains("SculptingStation+CreateSculpture+")||type.Contains("SculptingStation+ContinueSculpture+")||type.Contains("CreateTraitChip+");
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
            foreach(GameObject obj in sim.LotCurrent.GetObjects<GameObject>())if(NativeStation(obj)&&!obj.InUse){List<InteractionInstance> choices=Choices(sim,obj,false);if(choices.Count>0)return sim.InteractionQueue.Add(choices[0]);}return false;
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
            // 0.39.5: this ran every maintenance tick for each cleaner and built every interaction of every object on
            // the lot (seconds of freeze with nothing to clean): each Sim on the lot cost ~0.5 s of social interactions. Sims are
            // not cleaning targets; Object types that offer no native clean interaction
            // are now remembered and skipped, and the stock lookup is a set instead of a scan per object.
            if(sCleanGeneration!=Bootstrap.Generation){CleanTypes.Clear();sCleanGeneration=Bootstrap.Generation;}
            Dictionary<GameObject,bool> stocked=new Dictionary<GameObject,bool>();foreach(StockData s in Registry.Data.Stock)if(s!=null&&!s.Removed){if(s.Display!=null)stocked[s.Display]=true;if(s.Sign!=null)stocked[s.Sign]=true;}
            foreach(GameObject obj in sim.LotCurrent.GetObjects<GameObject>())if(!(obj is Sim)&&!obj.InUse&&!stocked.ContainsKey(obj)&&MayClean(sim,obj)){List<InteractionInstance> choices=Choices(sim,obj,true);if(choices.Count>0)return sim.InteractionQueue.Add(choices[0]);}return false;
        }
        private static readonly Dictionary<Type,bool> CleanTypes=new Dictionary<Type,bool>();private static int sCleanGeneration=-1;
        private static bool MayClean(Sim sim,GameObject obj)
        {
            Type t=obj.GetType();bool known;if(CleanTypes.TryGetValue(t,out known))return known;bool any=false;
            foreach(InteractionObjectPair pair in obj.GetAllInteractionsForActor(sim)){string type=pair.InteractionDefinition.GetType().FullName;if(!type.StartsWith(typeof(Crafting).Namespace,StringComparison.Ordinal)&&type.Contains("Clean")){any=true;break;}}
            CleanTypes[t]=any;return any;
        }
        public static void ChooseProduction(Sim sim,GameObject station){
            BusinessData b=Registry.At(station.LotCurrent);if(b==null||!Registry.Owns(sim,b))return;
            List<Sims3.UI.ObjectPicker.RowInfo> rows=new List<Sims3.UI.ObjectPicker.RowInfo>();
            foreach(InteractionInstance instance in Choices(sim,station,false)){InteractionInstanceParameters p=instance.GetInteractionParameters();string name=instance.InteractionDefinition.GetInteractionName(ref p);rows.Add(BusinessUI.Row(instance,name,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Requiere las habilidades y materiales nativos")));}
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
}
