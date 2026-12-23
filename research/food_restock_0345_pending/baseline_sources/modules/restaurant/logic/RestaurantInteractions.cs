using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
 public sealed class RestaurantInteractions:ImmediateInteraction<Sim,GameObject>
 {
  public enum Command{BeSeated,BeSeatedGroup,Menu,Prices,Host,Waiter,Chef,StopWork,Order,OrderGroup,Bill,Dash,FreeMeal,ViewMenu,AssignHost,AssignWaiter,AssignChef,Register,CallStaff,Water}
  private static string[] Names { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pedir mesa"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pedir mesa para el grupo"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Planificar carta"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Establecer precios de la carta"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Trabajar de recepcionista"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Trabajar de camarero"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Trabajar en la cocina"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Dejar de trabajar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Elegir plato"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Elegir plato para el grupo"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pagar cuenta"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Irse sin pagar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Invitar a la comida"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Consultar carta"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar recepcionista"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar camarero"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar cocinero"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Establecer restaurante en este solar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Convocar empleados"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Solo agua")}; } }
  [DoesntRequireTuning]
  public sealed class Definition:ImmediateInteractionDefinition<Sim,GameObject,RestaurantInteractions>
  {
   public Command Action;public Definition(){}public Definition(Command action){Action=action;}
   public override string[] GetPath(bool female){return new string[0];}
   protected override string GetInteractionName(Sim a,GameObject t,InteractionObjectPair p){return Names[(int)Action];}
   protected override bool Test(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tooltip)
   {
    BusinessData b=t==null?null:Registry.At(t.LotCurrent);if(auto||!Bootstrap.Ready||a==null||t==null||a.LotCurrent!=t.LotCurrent)return false;
    if(Action==Command.Register)return t is RestaurantHostStand&&a.SimDescription.YoungAdultOrAbove&&Market.OwnsLot(a,t.LotCurrent)&&b==null;
    if(b==null)return false;
    RestaurantParty party=RestaurantFlow.Find(a);
    if(Action==Command.BeSeated||Action==Command.BeSeatedGroup){if(!b.Open||party!=null||!(t is RestaurantHostStand))return false;if(!MixedBusiness.CanStartService(Market.Visit(a,b))){tooltip=delegate{return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Termina y paga la compra o el servicio pendiente antes de pedir mesa.");};return false;}return true;}
    if(Action==Command.ViewMenu)return t is RestaurantHostStand;
    if(Action==Command.Water){RestaurantDiner d=RestaurantFlow.Member(party,a.SimDescription.SimDescriptionId);return RestaurantCourses.CanOrder(party)||party!=null&&RestaurantService.Handles(party)&&d!=null&&!d.Ordered&&(party.Stage==RestaurantStage.Reception&&d.MenuReviewed||party.Stage==RestaurantStage.WaitingOrder);}
    if(Action==Command.Order||Action==Command.OrderGroup)return RestaurantCourses.CanOrder(party)||party!=null&&(party.Stage==RestaurantStage.WaitingOrder&&RestaurantNative.IsSeated(RestaurantFlow.Member(party,a.SimDescription.SimDescriptionId))||party.Stage==RestaurantStage.Reception&&RestaurantFlow.Member(party,a.SimDescription.SimDescriptionId)!=null&&RestaurantFlow.Member(party,a.SimDescription.SimDescriptionId).MenuReviewed);
    if(Action==Command.Bill)return party!=null&&(party.AllServed||RestaurantService.Handles(party)&&party.AllEaten)&&party.Bill>0&&!party.Receipt.Completed;
    if(Action==Command.Dash)return party!=null&&party.Bill>0&&!Registry.Owns(a,b);
    if(Action==Command.Chef)return (Registry.Owns(a,b)||b.Employee(a.SimDescription.SimDescriptionId)!=null)&&t is RestaurantStove;
    if(Action==Command.FreeMeal){Sim customer=t as Sim;RestaurantParty invited=customer==null?null:RestaurantFlow.Find(customer);return BusinessUI.Valid(a,b)&&invited!=null&&!invited.Receipt.Completed;}
    if(Action==Command.Host||Action==Command.Waiter||Action==Command.StopWork)return Registry.Owns(a,b)||b.Employee(a.SimDescription.SimDescriptionId)!=null;
    return BusinessUI.Valid(a,b);
   }
  }
  public static void Bind(GameObject obj)
  {
   if(obj==null||obj.HasBeenDestroyed)return;if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is Definition)obj.RemoveInteractionByType(new Definition());
   BusinessData b=Registry.At(obj.LotCurrent);if(b==null){if(obj is RestaurantHostStand)obj.AddInteraction(new Definition(Command.Register));return;}
   if(obj is RestaurantHostStand){foreach(Command action in new Command[]{Command.BeSeated,Command.BeSeatedGroup,Command.Menu,Command.Prices,Command.Host,Command.Waiter,Command.StopWork,Command.ViewMenu,Command.AssignHost,Command.AssignWaiter,Command.AssignChef,Command.Bill,Command.Dash,Command.CallStaff,Command.Order,Command.OrderGroup})obj.AddInteraction(new Definition(action));}
   else if(obj is RestaurantStove){obj.AddInteraction(new Definition(Command.Chef));obj.AddInteraction(new Definition(Command.StopWork));obj.AddInteraction(new Definition(Command.AssignChef));}
   else if(obj is Sim||obj is IEatingSurface){foreach(Command action in new Command[]{Command.Order,Command.OrderGroup,Command.Bill,Command.Dash,Command.FreeMeal})obj.AddInteraction(new Definition(action));}
   if(obj is RestaurantHostStand||obj is Sim||obj is IEatingSurface)obj.AddInteraction(new Definition(Command.Water));
  }
  protected override bool Run()
  {
   Definition definition=InteractionDefinition as Definition;BusinessData b=Registry.At(Target.LotCurrent);if(definition==null)return false;
   try{
    Command action=definition.Action;
    if(action==Command.Register){if(!Market.OwnsLot(Actor,Target.LotCurrent))return false;if(b==null){if(!BusinessUI.ConfirmCreation(Actor,Target.LotCurrent)||Actor.HasBeenDestroyed||Target.HasBeenDestroyed||Actor.LotCurrent!=Target.LotCurrent)return false;b=Market.Create(Actor,Target.LotCurrent,BusinessKind.Restaurant,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Restaurante de {0}",Actor.FullName));}if(b==null)return false;BusinessHud.Show(Actor,b);return true;}
    if(b==null)return false;
    if(action==Command.CallStaff){Market.CallStaff(b);return true;}
    BusinessSession session=Market.Session(b,true);RestaurantParty party=RestaurantFlow.Find(Actor);
    if(action==Command.BeSeated||action==Command.BeSeatedGroup){if(!TicketAdmission.Gate(Actor,b))return false;List<Sim> group=new List<Sim>();if(action==Command.BeSeatedGroup){IEnumerable<Sim> pack=Actor.GetPack();if(pack!=null)foreach(Sim sim in pack)if(sim!=Actor&&sim.LotCurrent==Actor.LotCurrent)group.Add(sim);if(group.Count==0){List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(Sim sim in Actor.LotCurrent.GetSims())if(sim!=Actor&&sim.SimDescription.ChildOrAbove&&RestaurantFlow.Find(sim)==null&&b.Employee(sim.SimDescription.SimDescriptionId)==null)rows.Add(BusinessUI.Person(sim,sim.SimDescription,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comer conmigo")));object picked=BusinessUI.Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Invitar a comer"),rows);if(picked is Sim)group.Add((Sim)picked);}}string missing;if(!RestaurantFlow.Setup(b,out missing)){Bootstrap.Notify(Actor,missing,true);return false;}if(!MixedBusiness.CanStartService(session.Find(Actor.SimDescription.SimDescriptionId))){Bootstrap.Notify(Actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Termina y paga la compra o el servicio pendiente antes de pedir mesa."),true);return false;}return RestaurantFlow.Join(session,Actor,group,true)!=null;}
    if(action==Command.Menu){RestaurantMenuDialog.Show(Actor,b);return true;}
    if(action==Command.Prices){BusinessUI.RestaurantPrices(Actor,b);return true;}
    if(action==Command.Host||action==Command.Waiter||action==Command.Chef)return RestaurantFlow.AssignWork(Actor,b,action==Command.Host?StaffJob.Host:action==Command.Waiter?StaffJob.Waiter:StaffJob.Chef,Target);
    if(action==Command.StopWork){RestaurantFlow.StopWork(Actor,b);return true;}
    if(action==Command.AssignHost||action==Command.AssignWaiter||action==Command.AssignChef){AssignEmployee(b,action==Command.AssignHost?StaffJob.Host:action==Command.AssignWaiter?StaffJob.Waiter:StaffJob.Chef);return true;}
    if(action==Command.ViewMenu){List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(RestaurantMenuEntry entry in RestaurantMenu.Included(b))rows.Add(BusinessUI.Row(entry,entry.Recipe.GenericName,"§"+RestaurantRules.PercentPrice(entry.BaseWholesale,b.RestaurantPricePercent)));BusinessUI.Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Carta de {0}",b.Name),rows);return true;}
    if(action==Command.FreeMeal&&Target is Sim)party=RestaurantFlow.Find((Sim)Target);
    if(party==null)return false;
    if(action==Command.Water)return RestaurantCourses.CanOrder(party)?RestaurantCourses.Order(Actor,party,false,true):RestaurantMenu.QuoteWater(party,RestaurantFlow.Member(party,Actor.SimDescription.SimDescriptionId));
    if(action==Command.Order||action==Command.OrderGroup){if(RestaurantCourses.CanOrder(party))return RestaurantCourses.Order(Actor,party,action==Command.OrderGroup,false);RestaurantDiner diner=RestaurantFlow.Member(party,Actor.SimDescription.SimDescriptionId);RestaurantMenuDialog.Choose(Actor,party,diner,action==Command.OrderGroup);return true;}
    if(action==Command.Bill)return RestaurantFlow.Pay(Actor,party);
    if(action==Command.Dash)return RestaurantFlow.Dash(Actor,party);
    if(action==Command.FreeMeal&&BusinessUI.Valid(Actor,b)){RestaurantDiner diner=Target is Sim?RestaurantFlow.Member(party,((Sim)Target).SimDescription.SimDescriptionId):null;if(diner!=null){diner.Complimentary=true;diner.FreeMealGranted=true;}else foreach(RestaurantDiner d in party.Diners){d.Complimentary=true;d.FreeMealGranted=true;}RestaurantDiagnostics.Event(party,"COMPLIMENTARY",diner);return true;}
    return false;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Restaurant interaction",ex);return false;}
  }
  private void AssignEmployee(BusinessData b,StaffJob job)
  {
   List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(StaffData staff in b.Employees)if(!staff.Quit){SimDescription sim=SimDescription.Find(staff.SimId);if(sim!=null)rows.Add(BusinessUI.Person(staff,sim,BusinessUI.JobNames[(int)staff.Job]));}
   StaffData selected=BusinessUI.Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar {0}",BusinessUI.JobNames[(int)job]),rows) as StaffData;
   if(selected!=null&&BusinessUI.Valid(Actor,b)){selected.Job=job;selected.Unassigned=false;}
  }
 }
}
