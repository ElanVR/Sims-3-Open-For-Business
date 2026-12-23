using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 public static class CustomerAward
 {
  public static void Deliver(BusinessData business)
  {
   if(!business.BestOfTheBest||business.AwardDelivered)return;Household household=Registry.Household(business);if(household==null)return;
   BusinessAward award=business.AwardObject as BusinessAward;
   if(award==null||award.HasBeenDestroyed){award=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBBestBusinessAward",ProductVersion.BaseGame)as BusinessAward;if(award==null)return;award.BusinessName=business.Name;award.OwnerId=business.OwnerSimId;business.AwardObject=award;Household.GetPersistGroup().AttachObject(award);}
   Sim owner=Registry.Owner(business);bool placed=owner!=null&&owner.Inventory.TryToMove(award);if(!placed)placed=household.SharedFamilyInventory.Inventory.TryToMove(award);
   if(placed){business.AwardDelivered=true;Bootstrap.Notify(owner,global::Elanvr.OpenForBusiness.OFBLocalization.Text("El premio «Lo mejor de lo mejor» está en tu inventario. Puedes colocarlo en la pared del negocio."),false);}
  }
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable]public sealed class BusinessAward:GameObject,GameObject.IDoNotDuplicateOnClone
 {
  public string BusinessName;public ulong OwnerId;
  public override string GetLocalizedName(){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Premio «Lo mejor de lo mejor»");}
  public override bool PackForMovingOverride(){return true;}
  public override void OnStartup(){base.OnStartup();AddComponent<ItemComponent>(new object[]{ItemComponent.SimAndMailboxInventoryItem});AddFlags(FlagField.DoesNotStack);if(Interactions!=null)foreach(InteractionObjectPair pair in new System.Collections.Generic.List<InteractionObjectPair>(Interactions))if(pair!=null&&pair.InteractionDefinition is ViewBusinessAward.Definition)RemoveInteractionByType(ViewBusinessAward.Singleton);AddInteraction(ViewBusinessAward.Singleton);}
 }
 public sealed class ViewBusinessAward:Interaction<Sim,BusinessAward>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,BusinessAward,ViewBusinessAward>
  {
   protected override string GetInteractionName(Sim actor,BusinessAward target,InteractionObjectPair pair){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Contemplar premio del negocio");}
   protected override bool Test(Sim actor,BusinessAward target,bool auto,ref GreyedOutTooltipCallback tip){return target!=null&&!target.HasBeenDestroyed;}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run(){if(!Actor.RouteToObjectRadius(Target,2))return false;StandardEntry();BeginCommodityUpdates();try{Actor.PlayReaction(ReactionTypes.ViewLike,ReactionSpeed.ImmediateWithoutOverlay);Actor.ShowTNSIfSelectable(global::Elanvr.OpenForBusiness.OFBLocalization.Text("«Lo mejor de lo mejor»\n{0}\nConcedido por una reseña favorable del crítico comercial y una fidelidad de al menos tres estrellas.",Target.BusinessName),Sims3.UI.StyledNotification.NotificationStyle.kGameMessagePositive,Target.ObjectId);return true;}finally{EndCommodityUpdates(true);StandardExit();}}
 }
}
