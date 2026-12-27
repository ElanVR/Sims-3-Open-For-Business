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
  public enum Command{BeSeated,BeSeatedGroup,Menu,Prices,Host,Waiter,Chef,StopWork,Order,OrderGroup,Bill,Dash,FreeMeal,ViewMenu,AssignHost,AssignWaiter,AssignChef,Register,CallStaff,Water,DoneOrdering,OrderFor,WaterFor,BeSeatedBar,OrderMore,UseCoupon,Tip}
  private static string[] Names { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pedir mesa"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pedir mesa para el grupo"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Planificar carta"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Establecer precios de la carta"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Trabajar de recepcionista"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Trabajar de camarero"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Trabajar en la cocina"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Dejar de trabajar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Elegir plato"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Elegir plato para el grupo"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pagar cuenta"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Irse sin pagar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Invitar a la comida"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Consultar carta"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar recepcionista"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar camarero"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar cocinero"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Establecer restaurante en este solar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Convocar empleados"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Solo agua")}; } }
  [DoesntRequireTuning]
  public sealed class Definition:ImmediateInteractionDefinition<Sim,GameObject,RestaurantInteractions>
  {
   public Command Action;public ulong DinerId;public uint RecipeGuid;public int TipAmount;public Definition(){}public Definition(Command action){Action=action;}
   public override string[] GetPath(bool female){if(Action==Command.Tip&&TipAmount>0)return new string[]{OFBLocalization.Text("Dar propina")};if(RecipeGuid!=0){SimDescription d=SimDescription.Find(DinerId);RestaurantParty party=d==null?null:RestaurantFlow.Find(d.CreatedSim);RestaurantDiner member=RestaurantFlow.Member(party,DinerId);bool changed=member!=null&&member.FoodGuid!=0;if(Action==Command.Order)return new string[]{OFBLocalization.Text(changed?"Cambiar mi pedido":"Pedir para mí")};if(Action==Command.OrderGroup)return new string[]{OFBLocalization.Text("Pedir para todos")};return new string[]{OFBLocalization.Text(changed?"Cambiar pedido para {0}":"Pedir para {0}",d==null?"":d.FullName)};}if(Action==Command.WaterFor){SimDescription d=SimDescription.Find(DinerId);return new string[]{OFBLocalization.Text("Pedir para {0}",d==null?"":d.FullName)};}return new string[0];}
   protected override string GetInteractionName(Sim a,GameObject t,InteractionObjectPair p){if(RecipeGuid!=0){RestaurantParty party=RestaurantFlow.Find(a);RestaurantMenuEntry entry=RestaurantMenu.Find(RecipeGuid);string food=RecipeGuid==1000?OFBLocalization.Text("Solo agua"):entry==null?"":entry.Recipe.GenericName;int price=entry==null||party==null?0:RestaurantMenu.Price(party,RestaurantFlow.Member(party,DinerId),entry);string label=OFBLocalization.Text("{0} (§{1})",food,price);RestaurantDiner diner=RestaurantFlow.Member(party,DinerId);return diner!=null&&diner.FoodGuid==RecipeGuid?OFBLocalization.Text(":: {0} ::",label):label;}if(Action==Command.Bill){RestaurantParty bill=RestaurantFlow.Find(a);if(bill!=null&&bill.VisitorFlow)return bill.Bill>0?OFBLocalization.Text("Pagar factura {0} §",bill.Bill):OFBLocalization.Text("Renunciar a asiento");}if(Action==Command.BeSeatedBar)return OFBLocalization.Text("Pedir sitio en la barra");if(Action==Command.OrderMore)return OFBLocalization.Text("Pedir");if(Action==Command.UseCoupon)return OFBLocalization.Text("Utilizar cupón");if(Action==Command.WaterFor)return OFBLocalization.Text("Solo agua");if(Action==Command.DoneOrdering){RestaurantParty visit=RestaurantFlow.Find(a);bool chosen=false;if(visit!=null)foreach(RestaurantDiner d in visit.Diners)if(!d.Removed&&d.FoodGuid!=0)chosen=true;return OFBLocalization.Text(chosen?"Terminar de pedir":"Elección del chef");}if(Action==Command.Tip)return TipAmount>0?OFBLocalization.Text("§{0}",TipAmount):OFBLocalization.Text("Dar propina");if(Action==Command.OrderFor||Action==Command.WaterFor){SimDescription d=SimDescription.Find(DinerId);RestaurantDiner member=RestaurantFlow.Member(RestaurantFlow.Find(a),DinerId);return OFBLocalization.Text(member!=null&&member.FoodGuid!=0?"Cambiar pedido para {0}":"Pedir para {0}",d==null?"":d.FullName);}return Names[(int)Action];}
   protected override void AddInteractions(InteractionObjectPair pair,Sim a,GameObject t,List<InteractionObjectPair> rows){using(BusinessTravel.Assume(a,t,false))AddHere(pair,a,t,rows);}private void AddHere(InteractionObjectPair pair,Sim a,GameObject t,List<InteractionObjectPair> rows)
   {
    RestaurantParty p=RestaurantFlow.Find(a);
#if GAME
    if(Action==Command.Tip&&TipAmount==0){foreach(int amount in new int[]{1,5,10,25,100}){Definition choice=new Definition(Command.Tip){TipAmount=amount};GreyedOutTooltipCallback tip=null;if(choice.Test(a,t,false,ref tip))rows.Add(new InteractionObjectPair(choice,t));}return;}
#endif
    if(p!=null&&p.VisitorFlow){
     if(RecipeGuid!=0){rows.Add(pair);return;}
     if(Action==Command.Water||Action==Command.WaterFor)return; // Included once in each recipe submenu.
     if(Action==Command.Order||Action==Command.OrderGroup){AddRecipes(a,t,p,a.SimDescription.SimDescriptionId,rows);return;}
     if(Action==Command.OrderFor){foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&d.Sim!=null&&d.Sim!=a)AddRecipes(a,t,p,d.SimId,rows);return;}
    }
    rows.Add(pair);
   }
   private void AddRecipes(Sim actor,GameObject target,RestaurantParty party,ulong dinerId,List<InteractionObjectPair> rows)
   {
    foreach(RestaurantMenuEntry entry in RestaurantMenu.Included(party.Business))AddRecipe(actor,target,dinerId,entry.Guid,rows);
    AddRecipe(actor,target,dinerId,1000,rows);
   }
   private void AddRecipe(Sim actor,GameObject target,ulong dinerId,uint guid,List<InteractionObjectPair> rows)
   {
    Definition choice=new Definition(Action){DinerId=dinerId,RecipeGuid=guid};GreyedOutTooltipCallback tip=null;if(choice.Test(actor,target,false,ref tip))rows.Add(new InteractionObjectPair(choice,target));
   }

   protected override bool Test(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tooltip){using(BusinessTravel.Assume(a,t,auto))return TestHere(a,t,auto,ref tooltip);}private bool TestHere(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tooltip)
   {
    BusinessData b=t==null?null:Registry.At(t.LotCurrent);if(auto||!Bootstrap.Ready||a==null||t==null||BusinessTravel.LotOf(a)!=t.LotCurrent)return false;
    if(Action==Command.Register)return t is RestaurantHostStand&&BusinessUI.AgeAllows(a.SimDescription,t.LotCurrent,a.LotHome)&&Market.OwnsLot(a,t.LotCurrent)&&b==null;
    if(b==null)return false;
    RestaurantParty party=RestaurantFlow.Find(a);
    if(RecipeGuid!=0){if(!CanVisitOrder(a,t,party))return false;RestaurantDiner member=RestaurantFlow.Member(party,DinerId);if(member==null||member.Ordered||!RestaurantNative.IsSeated(member))return false;return RecipeGuid==1000||RestaurantMenu.Find(RecipeGuid)!=null&&party.Business.RestaurantMenuGuids.Contains(RecipeGuid)&&RestaurantMenu.CanChoose(party,RestaurantMenu.Find(RecipeGuid));}
    if(Action==Command.BeSeatedBar&&Registry.Owns(a,b))return false;
    // A customer's Be Seated already seats the whole native group (TS2 has a
    // single Be Seated); the group variant stays an owner-directed tool.
    if(Action==Command.BeSeatedGroup&&!Registry.Owns(a,b))return false;
    if(Action==Command.BeSeated||Action==Command.BeSeatedGroup||Action==Command.BeSeatedBar){if(!b.Open||party!=null||!(t is RestaurantHostStand)&&(!(t is Sim)||Registry.Owns(a,b)||!CustomerStaff(b,(Sim)t)))return false;if(!MixedBusiness.CanStartService(Market.Visit(a,b))){string reason=MixedBusiness.BusyReason(Market.Visit(a,b),false)??global::Elanvr.OpenForBusiness.OFBLocalization.Text("Termina y paga la compra o el servicio pendiente antes de pedir mesa.");tooltip=delegate{return reason;};return false;}return true;}
    if(Action==Command.OrderMore)return party!=null&&party.VisitorFlow&&RestaurantCourses.CanOrder(party)&&(t is RestaurantHostStand||t is Sim&&RestaurantFlow.AssignedTo(b,((Sim)t).SimDescription.SimDescriptionId,StaffJob.Waiter));
#if GAME
    if(Action==Command.UseCoupon)return party!=null&&party.VisitorFlow&&RestaurantCoupons.CanRedeem(a,party)&&CustomerSettlementTarget(b,t,party);
#endif
    if(Action==Command.UseCoupon)return false;
    if(Action==Command.ViewMenu)return t is RestaurantHostStand;
#if GAME
    if(Action==Command.Tip)return party!=null&&t is Sim&&RestaurantAccounting.CanManualTip(party,RestaurantFlow.Member(party,a.SimDescription.SimDescriptionId),(Sim)t,TipAmount==0?1:TipAmount);
#endif
    if(Action==Command.Tip)return false;
    if(party!=null&&party.VisitorFlow&&(Action==Command.Order||Action==Command.OrderGroup||Action==Command.Water||Action==Command.DoneOrdering||Action==Command.OrderFor||Action==Command.WaterFor)){
     if(RestaurantCourses.CanOrder(party))return false;
     if(!CanVisitOrder(a,t,party))return false;
     if(Action==Command.OrderFor||Action==Command.WaterFor)return CanVisitDiner(party,a.SimDescription.SimDescriptionId,DinerId);
     if(Action==Command.DoneOrdering)return true;return true;
    }
    if(Action==Command.DoneOrdering||Action==Command.OrderFor||Action==Command.WaterFor)return false;
    if(Action==Command.Water){RestaurantDiner d=RestaurantFlow.Member(party,a.SimDescription.SimDescriptionId);return RestaurantCourses.CanOrder(party)||party!=null&&RestaurantService.Handles(party)&&d!=null&&!d.Ordered&&(party.Stage==RestaurantStage.Reception&&d.MenuReviewed||party.Stage==RestaurantStage.WaitingOrder);}
    if(Action==Command.Order||Action==Command.OrderGroup)return RestaurantCourses.CanOrder(party)||party!=null&&(party.Stage==RestaurantStage.WaitingOrder&&RestaurantNative.IsSeated(RestaurantFlow.Member(party,a.SimDescription.SimDescriptionId))||party.Stage==RestaurantStage.Reception&&RestaurantFlow.Member(party,a.SimDescription.SimDescriptionId)!=null&&RestaurantFlow.Member(party,a.SimDescription.SimDescriptionId).MenuReviewed);
    if(Action==Command.Bill)return party!=null&&!party.Receipt.Completed&&(party.VisitorFlow?CustomerSettlementTarget(b,t,party):party.AllServed||RestaurantService.Handles(party)&&party.AllEaten);
    if(Action==Command.Dash)return party!=null&&party.Bill>0&&!Registry.Owns(a,b)&&(!party.VisitorFlow||CustomerSettlementTarget(b,t,party));
    if(Action==Command.Chef)return (Registry.Owns(a,b)||b.Employee(a.SimDescription.SimDescriptionId)!=null)&&t is RestaurantStove;
    if(Action==Command.FreeMeal){Sim customer=t as Sim;RestaurantParty invited=customer==null?null:RestaurantFlow.Find(customer);return BusinessUI.Valid(a,b)&&invited!=null&&!invited.Receipt.Completed;}
    if(Action==Command.Host||Action==Command.Waiter||Action==Command.StopWork)return Registry.Owns(a,b)||b.Employee(a.SimDescription.SimDescriptionId)!=null;
    return BusinessUI.Valid(a,b);
   }
  }
  public static void Bind(GameObject obj)
  {
   if(obj==null||obj.HasBeenDestroyed)return;if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is Definition)obj.RemoveInteractionByType(new Definition());
   BusinessData b=Registry.At(obj.LotCurrent);if(b==null&&!(obj is Sim)){if(obj is RestaurantHostStand)obj.AddInteraction(new Definition(Command.Register));return;}
   if(obj is RestaurantHostStand){foreach(Command action in new Command[]{Command.BeSeated,Command.BeSeatedGroup,Command.Menu,Command.Prices,Command.Host,Command.Waiter,Command.StopWork,Command.ViewMenu,Command.AssignHost,Command.AssignWaiter,Command.AssignChef,Command.Bill,Command.Dash,Command.CallStaff,Command.Order,Command.OrderGroup,Command.BeSeatedBar,Command.OrderMore,Command.UseCoupon})obj.AddInteraction(new Definition(action));}
   else if(obj is RestaurantStove){obj.AddInteraction(new Definition(Command.Chef));obj.AddInteraction(new Definition(Command.StopWork));obj.AddInteraction(new Definition(Command.AssignChef));}
   else if(obj is Sim||obj is IEatingSurface){foreach(Command action in new Command[]{Command.Order,Command.OrderGroup,Command.Bill,Command.Dash,Command.FreeMeal})obj.AddInteraction(new Definition(action));}
   if(obj is RestaurantHostStand||obj is Sim||obj is IEatingSurface)obj.AddInteraction(new Definition(Command.Water));
   if(obj is Sim){obj.AddInteraction(new Definition(Command.BeSeated));obj.AddInteraction(new Definition(Command.BeSeatedGroup));obj.AddInteraction(new Definition(Command.DoneOrdering));obj.AddInteraction(new Definition(Command.OrderFor));obj.AddInteraction(new Definition(Command.WaterFor));obj.AddInteraction(new Definition(Command.BeSeatedBar));obj.AddInteraction(new Definition(Command.OrderMore));obj.AddInteraction(new Definition(Command.UseCoupon));obj.AddInteraction(new Definition(Command.Tip));RestaurantDiningSocials.Bind(obj);}
  }
  protected override bool Run()
  {if(BusinessTravel.Defer(Actor,Target,InteractionDefinition,Autonomous))return true;
   Definition definition=InteractionDefinition as Definition;BusinessData b=Registry.At(Target.LotCurrent);if(definition==null)return false;
   try{
    Command action=definition.Action;
    if(action==Command.Register){if(!Market.OwnsLot(Actor,Target.LotCurrent))return false;if(b==null){if(!BusinessUI.ConfirmCreation(Actor,Target.LotCurrent)||Actor.HasBeenDestroyed||Target.HasBeenDestroyed||Actor.LotCurrent!=Target.LotCurrent)return false;b=Market.Create(Actor,Target.LotCurrent,BusinessKind.Restaurant,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Restaurante de {0}",Actor.FullName));}if(b==null)return false;BusinessHud.Show(Actor,b);return true;}
    if(b==null)return false;
    if(action==Command.CallStaff){Market.CallStaff(b);return true;}
    BusinessSession session=Market.Session(b,true);RestaurantParty party=RestaurantFlow.Find(Actor);
    if(action==Command.BeSeated||action==Command.BeSeatedGroup||action==Command.BeSeatedBar){if(!TicketAdmission.Gate(Actor,b))return false;List<Sim> group=new List<Sim>();if(action==Command.BeSeatedGroup||!Registry.Owns(Actor,b)){IEnumerable<Sim> pack=Actor.GetPack();if(pack!=null)foreach(Sim sim in pack)if(sim!=Actor&&sim.LotCurrent==Actor.LotCurrent)group.Add(sim);if(group.Count==0&&action==Command.BeSeatedGroup){List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(Sim sim in Actor.LotCurrent.GetSims())if(sim!=Actor&&sim.SimDescription.ChildOrAbove&&RestaurantFlow.Find(sim)==null&&b.Employee(sim.SimDescription.SimDescriptionId)==null)rows.Add(BusinessUI.Person(sim,sim.SimDescription,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comer conmigo")));object picked=BusinessUI.Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Invitar a comer"),rows);if(picked is Sim)group.Add((Sim)picked);}}string missing;if(!RestaurantFlow.Setup(b,out missing)){Bootstrap.Notify(Actor,missing,true);return false;}if(!MixedBusiness.CanStartService(session.Find(Actor.SimDescription.SimDescriptionId))){Bootstrap.Notify(Actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Termina y paga la compra o el servicio pendiente antes de pedir mesa."),true);return false;}RestaurantParty joined=RestaurantFlow.Join(session,Actor,group,true);if(joined!=null&&joined.VisitorFlow)joined.VisitorBarSeating=action==Command.BeSeatedBar;return joined!=null;}
    if(action==Command.Menu){RestaurantMenuDialog.Show(Actor,b);return true;}
    if(action==Command.Prices){BusinessUI.RestaurantPrices(Actor,b);return true;}
    if(action==Command.Host||action==Command.Waiter||action==Command.Chef)return RestaurantFlow.AssignWork(Actor,b,action==Command.Host?StaffJob.Host:action==Command.Waiter?StaffJob.Waiter:StaffJob.Chef,Target);
    if(action==Command.StopWork){RestaurantFlow.StopWork(Actor,b);return true;}
    if(action==Command.AssignHost||action==Command.AssignWaiter||action==Command.AssignChef){AssignEmployee(b,action==Command.AssignHost?StaffJob.Host:action==Command.AssignWaiter?StaffJob.Waiter:StaffJob.Chef);return true;}
    if(action==Command.ViewMenu){List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(RestaurantMenuEntry entry in RestaurantMenu.Included(b))rows.Add(BusinessUI.Row(entry,entry.Recipe.GenericName,"§"+RestaurantMenu.Price(b,entry,b.RestaurantPricePercent)));BusinessUI.Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Carta de {0}",b.Name),rows);return true;}
    if(action==Command.FreeMeal&&Target is Sim)party=RestaurantFlow.Find((Sim)Target);
    if(party==null)return false;
    if(definition.RecipeGuid!=0)return SelectVisitorRecipe(Actor,Target,party,action,definition.DinerId,definition.RecipeGuid);
    if(action==Command.OrderMore)return RestaurantCourses.RequestVisitor(Actor,party);
#if GAME
    if(action==Command.UseCoupon)return RestaurantCoupons.Redeem(Actor,party);
    if(action==Command.Tip&&Target is Sim)return RestaurantAccounting.ManualTip(party,RestaurantFlow.Member(party,Actor.SimDescription.SimDescriptionId),(Sim)Target,definition.TipAmount);
#endif
    if(party.VisitorFlow&&(action==Command.Water||action==Command.Order||action==Command.OrderGroup||action==Command.OrderFor||action==Command.DoneOrdering||action==Command.WaterFor))return VisitorOrder(Actor,Target,party,action,definition.DinerId);
    if(action==Command.Water)return RestaurantCourses.CanOrder(party)?RestaurantCourses.Order(Actor,party,false,true):RestaurantMenu.QuoteWater(party,RestaurantFlow.Member(party,Actor.SimDescription.SimDescriptionId));
    if(action==Command.Order||action==Command.OrderGroup){if(RestaurantCourses.CanOrder(party))return RestaurantCourses.Order(Actor,party,action==Command.OrderGroup,false);RestaurantDiner diner=RestaurantFlow.Member(party,Actor.SimDescription.SimDescriptionId);RestaurantMenuDialog.Choose(Actor,party,diner,action==Command.OrderGroup);return true;}
    if(action==Command.Bill)return RestaurantFlow.Pay(Actor,party);
    if(action==Command.Dash)return RestaurantFlow.Dash(Actor,party);
    if(action==Command.FreeMeal&&BusinessUI.Valid(Actor,b)){RestaurantDiner diner=Target is Sim?RestaurantFlow.Member(party,((Sim)Target).SimDescription.SimDescriptionId):null;if(diner!=null){diner.Complimentary=true;diner.FreeMealGranted=true;}else foreach(RestaurantDiner d in party.Diners){d.Complimentary=true;d.FreeMealGranted=true;}RestaurantDiagnostics.Event(party,"COMPLIMENTARY",diner);return true;}
    return false;
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Restaurant interaction",ex);return false;}
  }
  public static bool SelectVisitorRecipe(Sim actor,GameObject target,RestaurantParty party,Command command,ulong dinerId,uint guid)
  {
   if(command!=Command.Order&&command!=Command.OrderFor&&command!=Command.OrderGroup||!CanVisitOrder(actor,target,party)||guid!=1000&&(RestaurantMenu.Find(guid)==null||!party.Business.RestaurantMenuGuids.Contains(guid)||!RestaurantMenu.CanChoose(party,RestaurantMenu.Find(guid))))return false;
   RestaurantDiner chosen=RestaurantFlow.Member(party,dinerId);if(chosen==null||chosen.Ordered||!RestaurantNative.IsSeated(chosen))return false;
   bool changed=false;
   foreach(RestaurantDiner diner in party.Diners)if(!diner.Removed&&!diner.Ordered&&(command==Command.OrderGroup||diner==chosen))changed|=guid==1000?RestaurantMenu.QuoteWater(party,diner):RestaurantMenu.Quote(party,diner,guid);
   if(changed)RestaurantDiagnostics.Event(party,"VISITOR_RECIPE_SELECTED guid="+guid+"; group="+(command==Command.OrderGroup),chosen);return changed;
  }
  public static bool VisitorOrder(Sim actor,GameObject target,RestaurantParty party,Command action,ulong dinerId)
  {
     if(RestaurantCourses.CanOrder(party))return false;
     if(!CanVisitOrder(actor,target,party))return false;
     if(action==Command.DoneOrdering){
      foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&d.FoodGuid==0&&!RestaurantMenu.ChooseAutomatic(party,d,0))return false;
      if(!CanVisitOrder(actor,target,party))return false;party.OrderSubmitted=true;RestaurantDiagnostics.Event(party,"VISITOR_ORDER_SUBMITTED",null);return true;
     }
     RestaurantDiner choice=RestaurantFlow.Member(party,action==Command.OrderFor||action==Command.WaterFor?dinerId:actor.SimDescription.SimDescriptionId);if(choice==null)return false;
     if(action==Command.Water||action==Command.WaterFor)return RestaurantMenu.QuoteWater(party,choice);
     return false; // Visitor recipes are direct child menu commands, never a modal picker.
    
  }
  public static bool CanVisitDiner(RestaurantParty party,ulong actorId,ulong dinerId)
  {
   if(party==null)return false;
   if(dinerId==0){foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&!d.Ordered&&d.SimId!=actorId)return true;return false;}
   RestaurantDiner member=RestaurantFlow.Member(party,dinerId);return member!=null&&!member.Ordered;
  }
  // TS2 customer menus live on the podium and on the Sims working as host
  // (7F57A034:1003) or server (7FE2EAAA:1002): never on the cook, other
  // diners, bystanders or tables.
  public static bool CustomerStaff(BusinessData b,Sim sim)
  {if(b==null||sim==null)return false;ulong id=sim.SimDescription.SimDescriptionId;return RestaurantFlow.AssignedTo(b,id,StaffJob.Host)||RestaurantFlow.AssignedTo(b,id,StaffJob.Waiter);}
  // Pay Bill/Give Up Seat, Use Coupon and Skip Out on Bill for a customer:
  // the podium at any time (201E/205B/203E); its host or server only in the
  // controller's final states 5/99.
  public static bool CustomerSettlementTarget(BusinessData b,GameObject target,RestaurantParty party)
  {if(target is RestaurantHostStand)return true;Sim sim=target as Sim;return party!=null&&CustomerStaff(b,sim)&&RestaurantRules.StaffSettlementMenu(party.OriginalDiningState);}
  public static bool CanVisitOrder(Sim actor,GameObject target,RestaurantParty party)
  {
   Sim waiter=target as Sim;if(actor==null||actor.HasBeenDestroyed||waiter==null||waiter.HasBeenDestroyed||!RestaurantFlow.IsLive(party)||!party.VisitorFlow||!party.PlayerParty||!RestaurantNative.IsSeated(RestaurantFlow.Member(party,actor.SimDescription.SimDescriptionId)))return false;
   // Original server CT menu depends on the dining controller state, not
   // on a currently running interaction identity. Its InUseServer flag remains required.
   return party.Stage==RestaurantStage.WaitingOrder&&party.OrderTaking&&!party.OrderSubmitted&&waiter!=actor&&Registry.At(waiter.LotCurrent)==party.Business&&RestaurantFlow.AssignedTo(party.Business,waiter.SimDescription.SimDescriptionId,StaffJob.Waiter)&&waiter.LotCurrent==actor.LotCurrent;
  }
  private void AssignEmployee(BusinessData b,StaffJob job)
  {
   object picked=BusinessUI.AssignStaff(Actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar {0}",BusinessUI.JobNames[(int)job]),b,null,delegate(ulong id){StaffData s=b.Employee(id);return s!=null&&!s.Unassigned&&s.Job==job;},null,null,false);
   StaffData selected=picked is ulong?b.Employee((ulong)picked):null;
   if(selected!=null&&!selected.Quit&&BusinessUI.Valid(Actor,b)){BusinessUI.ReleasePosts(b,selected.SimId,null);selected.Job=job;selected.Unassigned=false;
    // 0.38.31: like the employee menu, the old work stops now (the stand/table loops also see their post cleared).
    BusinessSession session=Market.Session(b,false);if(session!=null)session.ReleaseEmployee(selected.SimId);}
  }
 }
}
