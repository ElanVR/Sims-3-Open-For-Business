using System;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // 0.38.41: TS2 global BHAV 7FD46CD0:04FE «Business - Award First Simolean Reward». At the first sale of an owned
 // business TS2 creates the «First Simoleon Award» (OBJD 7F1CB141, the framed first simoleon), stores the lot and
 // owner names on it and puts it in the owner's inventory with global STR# 0x12D[50]. Retried every business tick
 // while the owner is not instantiated; saves whose business already sold before 0.38.41 receive it the same way.
 public static class FirstSimoleonReward
 {
  public const string Instance="ElanvrOFBFirstSimoleonAward";
  public static void Deliver(BusinessData business)
  {
   if(business==null||business.PublicCommunity||!business.FirstSaleAwarded||business.FirstSimoleonDelivered)return;
   Sim owner=Registry.Owner(business);if(owner==null||owner.HasBeenDestroyed||owner.Inventory==null)return;
   FirstSimoleonAward award=business.FirstSimoleonObject as FirstSimoleonAward;
   if(award==null||award.HasBeenDestroyed)
   {
    award=GlobalFunctions.CreateObjectOutOfWorld(Instance,ProductVersion.BaseGame)as FirstSimoleonAward;if(award==null)return;
    award.BusinessName=business.Name;award.OwnerName=owner.SimDescription.FullName;award.OwnerId=business.OwnerSimId;business.FirstSimoleonObject=award;
   }
   if(!owner.Inventory.TryToMove(award))return;
   business.FirstSimoleonDelivered=true;
   Bootstrap.Notify(owner,OFBLocalization.Text("¡Felicidades! Éste es el primer simoleón ganado por {0} a través de {1}. Se ha colocado en el inventario de {0}. ¡Exhibe este premio con orgullo para que todos lo vean!",owner.SimDescription.FullName,business.Name),false);
  }
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable]public sealed class FirstSimoleonAward:GameObject,GameObject.IDoNotDuplicateOnClone
 {
  public string BusinessName;public string OwnerName;public ulong OwnerId;
  public override string GetLocalizedName(){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Premio \"Primer simoleón\"");}
  public override bool PackForMovingOverride(){return true;}
  public override void OnStartup()
  {
   base.OnStartup();AddComponent<ItemComponent>(new object[]{ItemComponent.SimAndMailboxInventoryItem});AddFlags(FlagField.DoesNotStack);
   RemoveInteractionByType(ViewFirstSimoleonAward.Singleton);AddInteraction(ViewFirstSimoleonAward.Singleton);
   Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);
  }
 }
 public sealed class ViewFirstSimoleonAward:Interaction<Sim,FirstSimoleonAward>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,FirstSimoleonAward,ViewFirstSimoleonAward>
  {
   protected override string GetInteractionName(Sim actor,FirstSimoleonAward target,InteractionObjectPair pair){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ver");}
   protected override bool Test(Sim actor,FirstSimoleonAward target,bool auto,ref GreyedOutTooltipCallback tip){return target!=null&&!target.HasBeenDestroyed&&target.InWorld;}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  protected override bool Run()
  {
   if(!Actor.RouteToObjectRadius(Target,2))return false;StandardEntry();BeginCommodityUpdates();
   try
   {
    Actor.RouteTurnToFace(Target.Position);Actor.PlayReaction(ReactionTypes.ViewLike,ReactionSpeed.ImmediateWithoutOverlay);
    Actor.ShowTNSIfSelectable(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Éste es el primer simoleón ganado en {0} por {1}.",Target.BusinessName??"",Target.OwnerName??""),Sims3.UI.StyledNotification.NotificationStyle.kGameMessagePositive,Target.ObjectId);
    return true;
   }
   finally{EndCommodityUpdates(true);StandardExit();}
  }
 }
}
