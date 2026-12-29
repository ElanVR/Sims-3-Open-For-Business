using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Objects.Vehicles;
using Sims3.SimIFace;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
 public static class CommercialBusiness
 {
  private static readonly List<ulong> Bound=new List<ulong>();
  public static ResourceKey Model(string label){return new ResourceKey(ResourceUtils.HashString64("Elanvr.OpenForBusiness.Commercial."+label+".Model"),0x01661233,0x18000001);}
  public static bool Fixture(GameObject obj){return ShopFixtures.Fixture(obj)||obj is TicketMachine||obj is CarDisplay||obj is CommercialProp;}
  public static float BrowseRadius(GameObject obj){return obj!=null&&obj.Parent is CarDisplay?5.25f:1.5f;}
  public static bool RouteBrowse(Sim sim,GameObject obj){return DisplayRouting.Platform(obj)!=null?DisplayRouting.RouteTo(sim,obj):sim.RouteToObjectRadius(obj,BrowseRadius(obj));}
  public static bool NativeView(GameObject obj){return DisplayRouting.Platform(obj)==null;}
  public static bool RouteRestock(Sim sim,GameObject obj){return obj is PetShopDisplay?sim.RouteToSlotAndCheckInUse(obj,Slot.RoutingSlot_0):obj!=null&&obj.Parent is CarDisplay?RouteBrowse(sim,obj):sim.RouteToObjectRadius(obj,obj is ShopDisplay?1.5f:1f);}
  public static void RemovedVehicle(StockData stock,GameObject obj){CarDisplay platform=stock.Parent as CarDisplay;CarOwnable car=obj as CarOwnable;if(platform!=null&&car!=null){platform.UnReserveSpot(car);car.ExitParkingSpace();}}
  public static void PlacedVehicle(StockData stock,GameObject obj){CarDisplay platform=stock.Parent as CarDisplay;CarOwnable car=obj as CarOwnable;if(platform!=null&&car!=null)platform.OnHandToolChildSlotted(car,stock.ParentSlot);}
  public static void DeliveredVehicles(List<BasketItem> items,Sim buyer)
  {if(buyer==null||buyer.LotHome==null)return;foreach(BasketItem item in items){CarOwnable car=item.Object as CarOwnable;if(car==null||car.HasBeenDestroyed)continue;try{car.LotHome=buyer.LotHome;car.SetOwnerLot(buyer.LotHome);Bootstrap.Trace("CAR_DELIVERED; car="+car.ObjectId+"; buyer="+buyer.SimDescription.SimDescriptionId);}catch(Exception ex){Bootstrap.Error("Vehicle ownership after committed purchase",ex);}}}
  public static void Bind(GameObject obj)
  {
   if(obj==null||obj.HasBeenDestroyed)return;
   if((obj is CommercialSign||obj is CarDisplay||obj is TicketMachine)&&!Bound.Contains(obj.ObjectId.Value)){Bound.Add(obj.ObjectId.Value);if(obj.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions))if(pair!=null&&pair.InteractionDefinition is CommercialControl.Definition)obj.RemoveInteractionByType(new CommercialControl.Definition());
    foreach(CommercialControl.Command command in obj is CommercialSign?new[]{CommercialControl.Command.Light}:obj is CarDisplay?new[]{CommercialControl.Command.Rotate,CommercialControl.Command.MarkCar,CommercialControl.Command.PriceCar,CommercialControl.Command.RestockCar,CommercialControl.Command.BuyCar}:new[]{CommercialControl.Command.Subscribe,CommercialControl.Command.Unsubscribe,CommercialControl.Command.Power,CommercialControl.Command.Rate,CommercialControl.Command.Free,CommercialControl.Command.Create})obj.AddInteraction(new CommercialControl.Definition(command));}
   TicketMachine machine=obj as TicketMachine;BusinessData business=Registry.At(obj.LotCurrent);
   if(machine!=null&&business!=null){bool first=!business.TicketAdmissionEnabled;business.TicketAdmissionEnabled=true;if(first){TicketVenueValue.Refresh(business,true);business.AdmissionHourly=Math.Max(1,(int)(business.AdmissionBaseRate*1.15));business.AdmissionEnabled=machine.Enabled;}if(!machine.Configured){machine.Configured=true;Bootstrap.Trace("TICKET_MACHINE_LINK; lot="+business.LotId);}}
  }
  public static void Tick(){List<BusinessData> linked=new List<BusinessData>();foreach(TicketMachine machine in Sims3.Gameplay.Queries.GetObjects<TicketMachine>()){if(machine.HasBeenDestroyed||!machine.InWorld)continue;Bind(machine);BusinessData b=Registry.At(machine.LotCurrent);if(b!=null){if(!linked.Contains(b)){linked.Add(b);TicketVenueValue.Refresh(b,false);TicketAdmission.RefreshFreeList(b);}if(machine.Enabled!=b.AdmissionEnabled){machine.Enabled=b.AdmissionEnabled;machine.ShowScreen(machine.Enabled?1:0);}}}foreach(BusinessData b in Registry.Data.Businesses)if(!linked.Contains(b)){TicketAdmission.RefreshFreeList(b);if(!b.TicketAdmissionEnabled||Registry.Lot(b)==null)continue;b.AdmissionEnabled=false;foreach(BusinessSession session in Market.Sessions)if(session.Business==b)foreach(VisitData visit in session.Customers)TicketAdmission.End(visit);}foreach(CarDisplay display in Sims3.Gameplay.Queries.GetObjects<CarDisplay>())if(!display.HasBeenDestroyed)display.RefreshRotation();}
  public static void Stop(){Bound.Clear();TicketBrowsing.Stop();TicketVenueValue.Stop();foreach(CarDisplay display in Sims3.Gameplay.Queries.GetObjects<CarDisplay>())display.StopRotation();}
 }
 public sealed class CommercialControl:ImmediateInteraction<Sim,GameObject>
 {
  public enum Command{Subscribe,Unsubscribe,Power,Rate,Free,Create,Light,Rotate,MarkCar,PriceCar,RestockCar,BuyCar}
  [DoesntRequireTuning]public sealed class Definition:ImmediateInteractionDefinition<Sim,GameObject,CommercialControl>
  {
   public Command Action;public Definition(){}public Definition(Command command){Action=command;}
   protected override string GetInteractionName(Sim a,GameObject t,InteractionObjectPair p)
   {BusinessData b=Registry.At(t.LotCurrent);switch(Action){case Command.Subscribe:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comprar boleto Â· Â§{0}/h",(b==null?0:b.AdmissionHourly));case Command.Unsubscribe:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cancelar suscripciÃ³n de entrada");case Command.Power:return b!=null&&b.AdmissionEnabled?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Desactivar cobro de entrada"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Activar cobro de entrada");case Command.Rate:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Establecer tarifa por hora");case Command.Free:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Lista de acceso gratuito...");case Command.Create:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Establecer negocio con entrada");case Command.Light:return ((CommercialSign)t).Lit?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Apagar letrero"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Encender letrero");case Command.Rotate:return ((CarDisplay)t).Rotating?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Detener plataforma"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Girar plataforma");case Command.MarkCar:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Poner coche a la venta");case Command.PriceCar:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Establecer precio del coche");case Command.RestockCar:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Reponer coche");default:return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comprar coche expuesto");}}
   protected override bool Test(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tip){using(BusinessTravel.Assume(a,t,auto))return TestHere(a,t,auto,ref tip);}private bool TestHere(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tip)
   {
    if(auto||!Bootstrap.Ready||a==null||t==null||BusinessTravel.LotOf(a)!=t.LotCurrent)return false;BusinessData b=Registry.At(t.LotCurrent);
    if(Action==Command.Light)return true;if(Action==Command.Create)return b==null&&BusinessUI.CanCreate(a,t.LotCurrent);
    if(Action==Command.Subscribe){VisitData v=Market.Visit(a,b);return b!=null&&b.Open&&b.AdmissionEnabled&&!TicketAdmission.Exempt(a,b)&&(v==null||!v.AdmissionPending&&v.AdmissionTicket==0);}
    if(Action==Command.Unsubscribe){VisitData v=Market.Visit(a,b);return v!=null&&v.AdmissionTicket!=0;}
    if(Action==Command.BuyCar){CarDisplay display=t as CarDisplay;StockData stock=display==null?null:Registry.StockFor(display.GetContainedObject(Slot.ContainmentSlot_0)as GameObject);return b!=null&&b.Open&&!Registry.Owns(a,b)&&stock!=null&&stock.Available;}
    if(Action==Command.Free)return b!=null&&b.AdmissionEnabled&&Registry.Owns(a,b);
    return b!=null&&(Registry.Owns(a,b)||Action==Command.Power&&b.Employee(a.SimDescription.SimDescriptionId)!=null)||Action==Command.Rotate&&Market.OwnsLot(a,t.LotCurrent);
   }
  }
  protected override bool Run()
  {if(BusinessTravel.Defer(Actor,Target,InteractionDefinition,Autonomous))return true;
   Definition def=InteractionDefinition as Definition;if(def==null||!Bootstrap.Ready||Target==null||Target.HasBeenDestroyed||Actor.LotCurrent!=Target.LotCurrent)return false;BusinessData b=Registry.At(Target.LotCurrent);int generation=Bootstrap.Generation;
   bool customer=def.Action==Command.Subscribe||def.Action==Command.Unsubscribe||def.Action==Command.BuyCar;
   if(!customer&&def.Action!=Command.Light&&!(b!=null&&(Registry.Owns(Actor,b)||def.Action==Command.Power&&b.Employee(Actor.SimDescription.SimDescriptionId)!=null)||Market.OwnsLot(Actor,Target.LotCurrent)))return false;
   if(def.Action==Command.Light){CommercialSign sign=Target as CommercialSign;sign.Lit=!sign.Lit;sign.RefreshLight();return true;}
   if(def.Action==Command.Rotate){CarDisplay display=Target as CarDisplay;display.Rotating=!display.Rotating;display.RefreshRotation();return true;}
   if(def.Action==Command.Create)return BusinessUI.StartBusiness(Actor,Target.LotCurrent);
   if(b==null)return false;
   if(def.Action==Command.Power){b.AdmissionEnabled=!b.AdmissionEnabled;foreach(TicketMachine machine in Target.LotCurrent.GetObjects<TicketMachine>()){machine.Enabled=b.AdmissionEnabled;machine.ShowScreen(machine.Enabled?1:0);}return true;}
   if(def.Action==Command.Rate)return TicketPriceDialog.Show(Actor,b,Target as TicketMachine);
   if(def.Action==Command.Free){if(b.AdmissionFreeList==null)b.AdmissionFreeList=new List<ulong>();List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(Sim present in Target.LotCurrent.GetSims()){SimDescription sim=present.SimDescription;if(sim.IsHuman&&sim.ChildOrAbove&&!Registry.Owns(present,b)&&b.Employee(sim.SimDescriptionId)==null&&sim.AssignedRole==null)rows.Add(BusinessUI.Person(sim,sim,b.AdmissionFreeList.Contains(sim.SimDescriptionId)?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Acceso gratuito"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Paga entrada")));}SimDescription selected=BusinessUI.Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Autorizar o retirar acceso gratuito"),rows)as SimDescription;if(selected==null||!Bootstrap.Ready||generation!=Bootstrap.Generation||!Registry.Owns(Actor,b)||Target.HasBeenDestroyed||selected.CreatedSim==null||selected.CreatedSim.LotCurrent!=Target.LotCurrent)return false;if(!b.AdmissionFreeList.Remove(selected.SimDescriptionId)){b.AdmissionFreeList.Add(selected.SimDescriptionId);if(b.AdmissionRefusals!=null)b.AdmissionRefusals.Remove(selected.SimDescriptionId);VisitData guest=Market.Visit(selected.CreatedSim,b);if(guest!=null)guest.AdmissionLeaving=false;}return true;}
   BusinessSession session=Market.Session(b,true);VisitData visit=Market.Visit(Actor,b);
   if(def.Action==Command.Unsubscribe){if(visit==null)return false;TicketAdmission.End(visit);visit.AdmissionLeaving=true;return true;}
   if(def.Action==Command.Subscribe){if(visit==null)visit=session.AdmitPlayer(Actor);return visit!=null&&TicketAdmission.Queue(visit,Target as TicketMachine);}
   CarDisplay platform=Target as CarDisplay;if(platform==null)return false;GameObject car=platform.GetContainedObject(Slot.ContainmentSlot_0)as GameObject;StockData stock=Registry.StockFor(car);
   if(def.Action==Command.MarkCar)return car is CarOwnable&&(stock!=null||Market.Mark(b,car)!=null);
   if(def.Action==Command.PriceCar){if(stock==null)return false;BusinessUI.Stock(Actor,stock);return true;}
   if(def.Action==Command.RestockCar){foreach(StockData item in Registry.StockAt(b))if(item.Parent==platform&&item.SoldOut){Actor.InteractionQueue.Add(new RestockItem.Definition(item).CreateInstance(item.Sign,Actor,GetPriority(),false,true));return true;}return false;}
   if(def.Action==Command.BuyCar&&stock!=null)return Actor.InteractionQueue.Add(new BuyDisplayCar.Definition(stock).CreateInstance(car,Actor,GetPriority(),false,true));return false;
  }
 }
 public sealed class BuyDisplayCar:Interaction<Sim,GameObject>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,GameObject,BuyDisplayCar>{public StockData Stock;public Definition(){}public Definition(StockData stock){Stock=stock;}protected override string GetInteractionName(Sim a,GameObject t,InteractionObjectPair p){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comprar coche expuesto");}protected override bool Test(Sim a,GameObject t,bool auto,ref GreyedOutTooltipCallback tip){return Stock!=null&&Stock.Available;}}
  protected override bool Run(){Definition def=InteractionDefinition as Definition;if(def==null||def.Stock==null)return false;InteractionInstance browse=new Browse.Definition(def.Stock).CreateInstance(Target,Actor,GetPriority(),false,true);if(!browse.RunInteraction())return false;VisitData visit=Market.Visit(Actor,Registry.ForStock(def.Stock));if(visit!=null&&visit.BasketCount>0)Market.Session(visit.Business,true).BeginCheckout(visit);return true;}
 }
}
