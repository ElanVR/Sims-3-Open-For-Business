using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
 // Runtime phases belong to the dining controller, separately from the
 // retained retail VisitPhase and the original TS2 Dining State constants.
 public enum RestaurantStage{WaitingHost,Seating,WaitingOrder,WaitingFood,ReadyToServe,Eating,WaitingBill,Paid,Leaving,Reception,ClearingCourse}
 public enum RestaurantTask{Seat,TakeOrder,Cook,Serve,Eat,Bill,Clean,Host,Pass,ArrivePodium,BrowseMenu,FollowHost,ReturnToPodium,PrepareBatch,ServeBatch,ReturnTray,DrinkWater,TipServer,LeaveWithoutPaying,CatchDiner,DropTray,Greet,WaitHost}
 [Persistable]
 public sealed class RestaurantDiner
 {
  public ulong SimId;
  public GameObject Table,Chair,Plate,MenuObject,Kitchen;
  public ulong ChefId;public bool Prepared;
  public bool AtPodium,MenuReviewed,Followed;
  // 0: legacy/not started; 1: considering; 2: accepted; 3: declined.
  public int MenuDecision,MenuPricePercent;
  public Slot FoodSlot;
  public string RecipeKey;
  public int Price,SupplyCost;
  public int RequiredSkill,BaseWholesale,EntryLoyalty,WaitPenaltyUnits,CompPercent;
  public uint FoodGuid;
  public bool Seated,Ordered,Served,Eaten,Complimentary,SupplyCharged,Removed;
  public bool FreeMealGranted,MealReviewRecorded,BillReviewRecorded;
  public bool Burnt,DropRequested,CookingOutcomeChosen,CompChosen;
  public bool WaterRequested,WaterConsumed,TipAnimationDone;
  public bool RestaurantEventRecorded,GroupEventRecorded;
  public int SeatedMenuReads;
  public int CarriedBill;public uint NextCourseGuid;public bool SkipCurrentCourse;
  public Receipt TipReceipt=new Receipt();public int TipAttempts;public double NextTip;public ulong TipServerId;
  public int AutoWaitCycles;public bool AutoWaitPenaltyApplied;
  public int CashPaid,DeferredAmount;
  public bool TipHandled;public int TipAmount;
  // NPC-Tip 1005 runs once per explicit tip; reset only by a new tip.
  public bool TipEffectsApplied;
  public int NativeFailures;
  public double NextAction;
  public Receipt Receipt=new Receipt();
  public Sim Sim{get{SimDescription d=SimDescription.Find(SimId);return d==null?null:d.CreatedSim;}}
 }
 [Persistable]
 public sealed class RestaurantSeatHold
 {
  public GameObject Chair;public Sim Holder;public bool Added;
 }
 [Persistable]
 public sealed class RestaurantParty
 {
  public long Id;
  public BusinessData Business;
  public List<RestaurantDiner> Diners=new List<RestaurantDiner>();
  public GameObject Table,SecondTable,Podium;
  public RestaurantStage Stage;
  public double Started,StageStarted,WaitStarted,LastLoyaltyMinute,NextAction;
  public double NextHostSale;
  public ulong LeaderId,HostId,WaiterId;
  public int MenuPricePercent;
  public int OriginalDiningState;
  public bool HostOnly,PlayerParty,MenuReviewed,ReservationReleased,ManualBill,SkipBill,ReviewRecorded;
  public bool IngredientBillCharged,SeatingReserved;
  public List<RestaurantSeatHold> SeatHolds=new List<RestaurantSeatHold>();
  public double SeatBlockedAt,NextSeatRecovery;
  public int ServiceFailures,DropFailures;
  public bool HostCompleted,TrayOutcomeChosen,TrayDropped,RecoveryInvalid;
  // Opt-in only for new player visits to a business owned by another household.
  public bool VisitorFlow,HostWelcomed,OrderTaking,OrderSubmitted;
  public bool VisitorBarSeating,VisitorNextCourse,CouponUsed,VisitorResumeSeating;
  public bool ReceptionFlow,ReceptionComplete,HostReserved,EscortStarted,EscortArrived,EscortFailed,HostReturned;
  // Version zero retains a persisted pre-batch visit. New visits opt in only
  // when the original scene resources are present; never discard its plates.
  public int ServiceVersion,ChefSkill,CookVariant;
  public ulong ChefId;
  public GameObject Kitchen,Tray;
  public List<GameObject> SceneHelpers=new List<GameObject>();
  public bool BatchReady,BatchServing,BatchDelivered,TrayReturned,ServeUpscaleChosen,ServeUpscale;
  public bool TrayWillDrop,DropEffectApplied;
  public bool WaiterPracticeAwarded;
  public int CashPaid,DeferredAmount;
  public int IngredientsWholesale,IngredientsPaid;
  public int ExtraPenalty,GlobalCompPercent,LocalCompPercent;
  public bool LocalCompChosen;
  public double DashStarted=-1;
  public bool DashFineApplied;public ulong DashRunnerId;
  public int Generation;
  public Receipt Receipt=new Receipt();
  public int ActionFailures;
  public int ReceptionWaitCycles,ReceptionSocialWaitCycles;public double ReceptionNextWait;public bool ReceptionWaitStarted;
  // 7FDFFE55:2006 appends the arriving leader to the podium queue; 0 = not queued.
  public double PodiumQueued;
  // 0.40.10: the wait until seated is judged once per visit; TurnedAway groups stay in the business.
  public bool SeatWaitClosed,TurnedAway;public int SeatWaitUnits;
  public bool AllSeated{get{foreach(RestaurantDiner d in Diners)if(!d.Removed&&!d.Seated)return false;return Diners.Count>0;}}
  public bool AllOrdered{get{foreach(RestaurantDiner d in Diners)if(!d.Removed&&!d.SkipCurrentCourse&&!d.Ordered)return false;return Diners.Count>0;}}
  public bool AllServed{get{foreach(RestaurantDiner d in Diners)if(!d.Removed&&!d.SkipCurrentCourse&&!d.Served)return false;return Diners.Count>0;}}
  public bool AllEaten{get{foreach(RestaurantDiner d in Diners)if(!d.Removed&&!d.Eaten)return false;return Diners.Count>0;}}
  public int Bill{get{long amount=0;foreach(RestaurantDiner d in Diners)if(!d.Removed&&!d.Receipt.Completed)amount+=(long)d.CarriedBill+(d.Served&&!d.Complimentary?d.Price:0);return (int)Math.Max(0,Math.Min(int.MaxValue,amount));}}
 }
 [Persistable]
 public sealed class RestaurantOwnerDuty{public ulong SimId;public StaffJob Job;public GameObject Station;public bool Active;}
 [Persistable]
 public sealed class RestaurantDebt
 {
  public long PartyId;
  public ulong DebtorHouseholdId,OwnerHouseholdId,SimId;
  public int Amount;
  public bool Paid;
  public bool OwnerCredited,FoldedIntoBills;
  public GameObject BillObject;
  public Receipt Receipt=new Receipt();
 }
 // Native actions are disposable simulator work, never persisted as a
 // second copy of the authoritative party/order/receipt state.
 public sealed class RestaurantAction
 {
  public RestaurantParty Party;public RestaurantDiner Diner;public RestaurantTask Task;
  public InteractionInstance Instance,NativeChild;public int Generation;public bool Running;
 }
}
