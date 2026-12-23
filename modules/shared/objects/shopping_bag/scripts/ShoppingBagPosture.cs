using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 [Persistable]
 public sealed class ShoppingBagPosture:SimCarryingObjectPosture,IHaveCustomTransitionForNullPosturePreconditions
 {
  private ShoppingBagPosture(){}
  public ShoppingBagPosture(Sim actor,IGameObject bag):base(actor,bag){}
  private bool Holding{get{return mActor!=null&&ObjectBeingCarried!=null&&mActor.GetObjectInRightHand()==ObjectBeingCarried;}}
  // During native posture tests the head has not become CurrentInteraction yet.
  private InteractionInstance PendingAction{get{return mActor==null?null:mActor.CurrentInteraction??(mActor.InteractionQueue==null?null:mActor.InteractionQueue.GetHeadInteraction());}}
  public static bool KeepsBag(InteractionInstance action)
  {return action is Browse||action is PetShopBrowse||action is BuyDisplayCar||action is TicketUse||ClothingAction(action)||action is WaitForCheckout||action is WaitForHelp||action is AbandonShopping||action is Checkout||action is OriginalBusinessSocial||action is BusinessSocialReceiver;}
  public static bool ClothingAction(InteractionInstance action)
  {return action is ClothingBrowse||action is ClothingBuy||action is ClothingTryOn;}
  private bool Preserve(InteractionInstance action){if(!Holding)return false;if(KeepsBag(action))return true;if(action!=null&&action.GetType().FullName!="Sims3.Gameplay.Actors.Sim+CustomIdle"&&action.GetType().FullName!="Sims3.Gameplay.Actors.Sim+FollowParent")return false;VisitData visit=Market.Visit(mActor);return visit!=null&&!visit.Completed&&visit.ShoppingBag==ObjectBeingCarried&&visit.BasketCount>0&&!CustomerBehaviour.Brain(visit).Abandoning;}
  public override bool Compatible(Posture previous){return mActor!=null&&previous==mActor.Standing;}
#if GAME
  public override BridgeOrigin Idle()
  {
   // The native carry posture delegates to Standing; initialize its controller
   // before that call so a missing idle never executes StopAllAnimation.
   Sim.StandingPosture standing=mActor==null?null:mActor.Standing as Sim.StandingPosture;if(standing==null)return null;
   var posture=mActor.Posture;int generation=Bootstrap.Generation;if(standing.CurrentStateMachine==null)standing.StartHighLODIdle();
   if(!Bootstrap.Ready||generation!=Bootstrap.Generation||mActor.Posture!=posture||standing.CurrentStateMachine==null)return null;
   BridgeOrigin origin=base.Idle();
   // Keep native request flags but omit UseInterrupt, as for garment carry.
   // A subsequent body/locomotion bridge must not stop the separate arm mask.
   if(Holding&&origin!=null&&origin.IsOnStateMachine(standing.CurrentStateMachine))return new BridgeOrigin(origin.StateMachineClient,"x",origin.GetRequestFlags(),"standing");
   return origin;
  }
#endif
  public override bool Satisfies(PreconditionOptions options,IGameObject target,CommodityKind required)
  {return options==null?Preserve(PendingAction):base.Satisfies(options,target,required);}
  public override InteractionInstance GetTransition(InteractionInstance action)
  {
   if(Preserve(action))return null;
   // Native Posture.FindTransitionInteraction enumerates options.Sets without
   // a null check. This posture deliberately opts into null-precondition
   // transitions; CustomIdle and FollowParent have null options. Give them
   // the native put-down transition directly instead of the generic scorer.
   if(action==null||action.PosturePreconditions==null||action.Target==null)return StandingTransition();
   return base.GetTransition(action);
  }
  private InteractionInstance StandingTransition()
  {return mActor==null||!Holding?null:base.GetStandingTransition();}
  public override InteractionInstance GetStandingTransition()
  {return Preserve(PendingAction)?null:StandingTransition();}
  public static void Hold(Sim sim,IGameObject bag)
  {
   if(sim==null||sim.GetObjectInRightHand()!=bag)return;
   ShoppingBagPosture existing=sim.Posture as ShoppingBagPosture;
   if(existing!=null&&existing.ObjectBeingCarried==bag)return;
   if(sim.Posture==sim.Standing||sim.Posture is SimCarryingObjectPosture)sim.Posture=new ShoppingBagPosture(sim,bag);
  }
  public static void Release(Sim sim,IGameObject bag)
  {
   if(sim==null)return;
   Posture current=sim.Posture,previous=null;
   // A paired native social may wrap our carry posture. Remove only our bag's
   // link so ending that social cannot restore a posture for a destroyed bag.
   for(int depth=0;current!=null&&depth<64;depth++){
    ShoppingBagPosture held=current as ShoppingBagPosture;
    if(held!=null&&held.ObjectBeingCarried==bag){
     if(previous==null)sim.PopPosture();else previous.PreviousPosture=held.PreviousPosture;
     held.PreviousPosture=null;return;
    }
    previous=current;current=current.PreviousPosture;
   }
  }
 }
}
