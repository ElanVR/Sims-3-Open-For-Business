using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.Vehicles;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.Hud;
namespace Elanvr.OpenForBusiness
{
 public static class SaleUse
 {
  public static bool Blocked(GameObject obj){
#if GAME
if(SmallPetRetail.Protected(obj))return true;
#endif
StockData s=obj==null?null:Registry.StockFor(obj);return s!=null&&!s.Clothing&&!s.Removed&&!s.SoldOut&&s.Display==obj;}
  private static bool Ours(InteractionDefinition d){return d!=null&&d.GetType().Assembly==typeof(SaleUse).Assembly;}
  public static void Bind(GameObject obj)
  {
   if(obj==null||obj.HasBeenDestroyed||obj.Interactions==null)return;
   StockData stock=Registry.StockFor(obj);bool block=Blocked(obj);
   foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions)){
    Guard existing=pair.InteractionDefinition as Guard;
    if(existing!=null){if(block&&existing.Owner==obj)continue;InteractionObjectPair restored=new InteractionObjectPair(existing.Original,pair.Target);Replace(obj,pair,restored);if(existing.Owner==obj)RestoreVehicle(obj,existing.Stock);if(block&&!Ours(existing.Original))Replace(obj,restored,new InteractionObjectPair(new Guard{Original=existing.Original,Owner=obj,Stock=stock},pair.Target));}
    if(block&&existing==null&&!Ours(pair.InteractionDefinition))Replace(obj,pair,new InteractionObjectPair(new Guard{Original=pair.InteractionDefinition,Owner=obj,Stock=stock},pair.Target));
   }
   CarOwnable car=obj as CarOwnable;
   if(block&&car!=null){if(!stock.SaleVehicleOwnerSaved){stock.SaleVehicleOwner=car.GetOwnerLot();stock.SaleVehicleHome=car.LotHome;stock.SaleVehicleOwnerSaved=true;}car.SetOwnerLot(null);car.LotHome=null;}
   if(block&&obj.LotCurrent!=null)foreach(Sim sim in obj.LotCurrent.GetSims())if(sim.InteractionQueue!=null)foreach(InteractionInstance action in new List<InteractionInstance>(sim.InteractionQueue.InteractionList))if(action.Target==obj&&!Ours(action.InteractionDefinition))sim.InteractionQueue.CancelInteraction(action,false);
  }
  private static void Replace(GameObject obj,InteractionObjectPair old,InteractionObjectPair next){int index=obj.Interactions.IndexOf(old);if(index<0)return;var map=obj.CurrentCommodityInteractionMap;if(map!=null)map.RemoveInteractionForObject(old);obj.Interactions[index]=next;if(map!=null)map.AddInteractionsForObject(next);}
  private static void RestoreVehicle(GameObject obj,StockData stock){CarOwnable car=obj as CarOwnable;if(car==null||stock==null||!stock.SaleVehicleOwnerSaved)return;car.SetOwnerLot(stock.SaleVehicleOwner);car.LotHome=stock.SaleVehicleHome;stock.SaleVehicleOwnerSaved=false;stock.SaleVehicleOwner=stock.SaleVehicleHome=null;}
  public static void RestoreAll(){foreach(GameObject obj in Sims3.Gameplay.Queries.GetObjects<GameObject>())Restore(obj);}
  public static void Restore(GameObject obj){if(obj==null||obj.HasBeenDestroyed||obj.Interactions==null)return;foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions)){Guard g=pair.InteractionDefinition as Guard;if(g==null)continue;Replace(obj,pair,new InteractionObjectPair(g.Original,pair.Target));if(g.Owner==obj)RestoreVehicle(obj,g.Stock);}}
  [Persistable,DoesntRequireTuning]public sealed class Guard:InteractionDefinition
  {
   public InteractionDefinition Original;public GameObject Owner;public StockData Stock;
   public string GetInteractionName(IActor a,IGameObject t,InteractionObjectPair p){return Original.GetInteractionName(a,t,new InteractionObjectPair(Original,t));}
   public string GetInteractionName(ref InteractionInstanceParameters p){InteractionInstanceParameters original=p.CloneForNewInteraction(Original);return Original.GetInteractionName(ref original);}
   // Preserve native hidden/unavailable results before adding a sale tooltip.
   // Blocking first exposed internal native definitions as disabled menu entries.
   public InteractionTestResult Test(ref InteractionInstanceParameters p,ref GreyedOutTooltipCallback tip){
#if GAME
if(SmallPetRetail.Protected(Owner)){tip=null;return InteractionTestResult.GenericFail;}
#endif
InteractionInstanceParameters original=p.CloneForNewInteraction(Original);InteractionTestResult result=Original.Test(ref original,ref tip);if(result!=InteractionTestResult.Pass)return result;if(Blocked(Owner)){tip=delegate{return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Este artículo está a la venta. Retíralo de la venta para utilizarlo.");};return InteractionTestResult.GenericFail;}return result;}
   public InteractionInstance CreateInstance(IGameObject t,IActor a,InteractionPriority p,bool auto,bool cancel){return Original.CreateInstance(t,a,p,auto,cancel);}
   public InteractionInstance CreateInstanceWithCallbacks(IGameObject t,IActor a,InteractionPriority p,bool auto,bool cancel,Callback started,Callback completed,Callback failed){return Original.CreateInstanceWithCallbacks(t,a,p,auto,cancel,started,completed,failed);}
   public InteractionInstance CreateInstanceFromParameters(ref InteractionInstanceParameters p){InteractionInstanceParameters original=p.CloneForNewInteraction(Original);return Original.CreateInstanceFromParameters(ref original);}
   public string[] GetPath(bool female){return Original.GetPath(female);}
   public void AddInteractions(InteractionObjectPair p,IActor actor,List<InteractionObjectPair> results){
#if GAME
if(SmallPetRetail.Protected(Owner))return;
#endif
var expanded=new List<InteractionObjectPair>();Original.AddInteractions(new InteractionObjectPair(Original,p.Target),actor,expanded);foreach(var child in expanded){results.Add(Blocked(Owner)?new InteractionObjectPair(new Guard{Original=child.InteractionDefinition,Owner=Owner,Stock=Stock},child.Target):child);}}
   public void PopulatePieMenuPicker(ref InteractionInstanceParameters p,out List<ObjectPicker.TabInfo> tabs,out List<ObjectPicker.HeaderInfo> heads,out int count){InteractionInstanceParameters original=p.CloneForNewInteraction(Original);Original.PopulatePieMenuPicker(ref original,out tabs,out heads,out count);}
   public MenuItem.ObjectPickerTitleDelegate GetPickerTitleDelegate(){return Original.GetPickerTitleDelegate();}
  }
 }
}
