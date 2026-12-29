using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Objects.HobbiesSkills;
using Sims3.Gameplay.Objects.ElanvrBusiness;

class MixedBusinessRuntimeTests
{
 static int checks;static void Check(bool ok,string text){if(!ok)throw new Exception(text);checks++;}
 static BusinessSession s;static BusinessData b;static Lot lot;static Household seller;
 static void Setup(){SalonOffers.Owned=null;Bootstrap.Now=100;Bootstrap.Ready=true;ClothingCommunity.Populated=true;lot=new Lot();seller=new Household{FamilyFunds=1000};b=new BusinessData{Open=true,Kind=BusinessKind.Retail,Owner=seller};s=new BusinessSession{Business=b,Lot=lot};Market.Live=s;Registry.Live=b;Registry.CurrentLot=lot;Registry.Stock.Clear();RestaurantFlow.Actions.Clear();RestaurantFlow.SetupReady=true;RestaurantFlow.DiningTicks=0;CustomerBehaviour.ShoppingTicks=0;CustomerBehaviour.QueueTicks=0;Crafting.Requests=0;TicketAdmission.Retaining=false;Sim.All.Clear();Sims3.Gameplay.RandomUtil.Roll=0;}
 static VisitData Visit(ulong id,bool player){Sim sim=new Sim{IsSelectable=player,LotCurrent=lot,Household=new Household{FamilyFunds=500},SimDescription=new Desc{SimDescriptionId=id}};Sim.All[id]=sim;var v=new VisitData{Business=b,SimId=id,MixedServicesVersion=1};s.Customers.Add(v);return v;}
 static void Retail(){lot.Register=new object();Registry.Stock.Add(new StockData());}
 static void Dining(){lot.Podium=new RestaurantHostStand{InWorld=true};}
 static void Styling(){lot.Objects.Add(new StylingStation{InWorld=true});s.Stylist=new Sim{SimDescription=new Desc{SimDescriptionId=99}};}
 static void Tick(){Bootstrap.Now+=3;s.Tick(Bootstrap.Now,3);}
 static RestaurantParty Party(VisitData visit,bool player){var p=new RestaurantParty{Business=b,Stage=RestaurantStage.Paid,PlayerParty=player,Receipt=new Receipt{Completed=true}};p.Diners.Add(new RestaurantDiner{SimId=visit.SimId});s.DiningParties.Add(p);visit.DiningParty=p;visit.Activity=CustomerActivity.Dining;return p;}
 public static void Main(){
  foreach(BusinessKind kind in Enum.GetValues(typeof(BusinessKind))){Setup();b.Kind=kind;b.Revenue=123;b.RestaurantPricePercent=170;MixedBusinessRules.Migrate(b);Check(b.MixedServicesVersion==1&&b.AdmissionEnabled==(kind==BusinessKind.Venue),"legacy admission migration "+kind);b.AdmissionEnabled=!b.AdmissionEnabled;MixedBusinessRules.Migrate(b);Check(b.Revenue==123&&b.RestaurantPricePercent==170&&b.AdmissionEnabled!=(kind==BusinessKind.Venue),"migration once, preserve accounts/settings "+kind);}
  Setup();Retail();Dining();Styling();foreach(BusinessKind kind in Enum.GetValues(typeof(BusinessKind))){b.Kind=kind;b.MixedServicesVersion=1;Check(MixedBusiness.Offers(s)==(CustomerActivity.Shopping|CustomerActivity.Dining|CustomerActivity.Styling),"all services independent of legacy type "+kind);}
  b.AdmissionEnabled=true;Check((MixedBusiness.Offers(s)&CustomerActivity.Admission)!=0,"time admission is additive");
  Setup();b.Kind=BusinessKind.Restaurant;Check(MixedBusiness.Offers(s)==CustomerActivity.None,"legacy restaurant enum does not create facilities");
  Retail();Dining();RestaurantFlow.SetupReady=false;Check(MixedBusiness.Offers(s)==CustomerActivity.Shopping,"incomplete restaurant leaves store available");RestaurantFlow.SetupReady=true;Registry.Stock[0].Available=false;Check(MixedBusiness.Offers(s)==CustomerActivity.Dining,"sold-out retail does not trap new visitors away from dining");Registry.Stock[0].Available=true;lot.Register=null;Check(MixedBusiness.Offers(s)==CustomerActivity.Dining,"missing register leaves dining available");lot.Register=new object();
  var a=Visit(1,false);a.Activity=CustomerActivity.Shopping;var d=Visit(2,false);d.Activity=CustomerActivity.Dining;Tick();Check(CustomerBehaviour.ShoppingTicks==1&&d.DiningParty!=null&&RestaurantFlow.DiningTicks==1,"single session dispatches retail and dining in same maintenance tick");
  Styling();var salon=Visit(3,false);salon.Activity=CustomerActivity.Styling;Tick();Check(Crafting.Requests==1&&salon.Pending&&CustomerBehaviour.ShoppingTicks==2,"stylist and retail continue while diners are seated");
  int stable=RestaurantFlow.DiningTicks;lot.Podium=null;Tick();Check(RestaurantFlow.DiningTicks==stable+1&&d.DiningParty!=null,"removing podium never invalidates live meal controller");
  Setup();Retail();Dining();var basket=Visit(10,false);basket.BasketItems.Add(new BasketItem());basket.Activity=CustomerActivity.Dining;basket.Sim.Motives.Hunger=-20;Tick();Check(basket.DiningParty==null&&basket.Activity==CustomerActivity.Shopping&&CustomerBehaviour.ShoppingTicks==1,"unpaid goods take priority over dining choice");var receipt=basket.Receipt;Check(RestaurantFlow.Join(s,basket.Sim,null,true)==null&&basket.Receipt==receipt,"manual dining cannot replace merchandise escrow");
  foreach(string blocked in new[]{"pending","queue","receipt","meal","goods"}){Setup();var v=Visit(11,false);if(blocked=="pending")v.Pending=true;if(blocked=="queue")v.Phase=VisitPhase.WaitingForCheckout;if(blocked=="receipt")v.Completed=true;if(blocked=="meal")v.DiningParty=new RestaurantParty();if(blocked=="goods")v.BasketItems.Add(new BasketItem());Check(!MixedBusiness.CanStartService(v),"block overlapping service: "+blocked);}
  Setup();Retail();Dining();var leader=Visit(12,true);var busy=Visit(13,true);busy.BasketItems.Add(new BasketItem());var group=RestaurantFlow.Join(s,leader.Sim,new List<Sim>{busy.Sim},true);Check(group!=null&&group.Diners.Count==1&&leader.DiningParty==group&&busy.DiningParty==null,"unpaid companion excluded without disturbing basket");Check(busy.BasketItems.Count==1&&!busy.Receipt.Completed,"excluded companion retains unpaid receipt");
  Setup();Retail();Dining();var eater=Visit(20,false);var meal=Party(eater,false);var retailReceipt=eater.Receipt;var mealReceipt=meal.Receipt;RestaurantFlow.Release(s,meal,true);Check(s.Customers.Contains(eater)&&eater.DiningParty==null&&eater.Activity==CustomerActivity.None&&eater.CompletedActivities==CustomerActivity.Dining,"paid diner can continue to another service");Check(eater.Receipt==retailReceipt&&!eater.Completed&&mealReceipt.Completed,"dining settlement never substitutes retail receipt");Check(meal.ReservationReleased&&s.DiningParties.Count==0,"dining cleanup releases only its own reservations");Tick();Check(eater.Activity==CustomerActivity.Shopping&&CustomerBehaviour.ShoppingTicks==1,"retail follows completed meal on same visit");
  Setup();Retail();Dining();var unpaidDiner=Visit(21,false);var failed=Party(unpaidDiner,false);failed.Receipt.Completed=false;failed.Stage=RestaurantStage.WaitingBill;RestaurantFlow.Release(s,failed,false);Check(!s.Customers.Contains(unpaidDiner),"aborted dining cannot start new service");
  Setup();Retail();Dining();var shopping=Visit(30,false);shopping.Activity=CustomerActivity.Shopping;shopping.Completed=true;shopping.BasketItems.Add(new BasketItem{Paid=true});var paidReceipt=shopping.Receipt;Tick();Check(s.Customers.Contains(shopping)&&!shopping.Completed&&shopping.Receipt!=paidReceipt&&paidReceipt.Completed,"new activity starts with fresh receipt after queue release");Check(shopping.CompletedActivities==CustomerActivity.Shopping,"completed service persisted for next selection");Tick();Check(shopping.DiningParty!=null,"paid shopper joins dining in same visit");
  Setup();Retail();var pure=Visit(31,false);pure.Activity=CustomerActivity.Shopping;pure.Completed=true;Tick();Tick();Check(pure.Activity==CustomerActivity.Shopping&&CustomerBehaviour.ShoppingTicks==1,"pure retail repeat-shopping remains available");
  Setup();Retail();Dining();var payment=Visit(32,false);payment.Phase=VisitPhase.WaitingForCheckout;payment.Pending=true;payment.BasketItems.Add(new BasketItem());var unchanged=payment.Receipt;Tick();Check(CustomerBehaviour.QueueTicks==1&&payment.Receipt==unchanged&&payment.DiningParty==null,"live checkout untouched by mixed dispatcher");
  Setup();Retail();Dining();Styling();var playerVisit=Visit(33,true);Tick();Check(playerVisit.DiningParty==null&&!playerVisit.Pending&&CustomerBehaviour.ShoppingTicks==0,"playable visitor retains own service choices");
  Setup();Retail();Styling();var stylee=Visit(40,false);stylee.Activity=CustomerActivity.Styling;stylee.BasketItems.Add(new BasketItem());Check(!Market.PayService(stylee,"Styling",50)&&seller.FamilyFunds==1000&&stylee.Sim.FamilyFunds==500,"styling cannot settle merchandise basket");stylee.BasketItems.Clear();Check(Market.PayService(stylee,"Styling",50)&&seller.FamilyFunds==1050&&stylee.Sim.FamilyFunds==450,"styling debits/credits its separate service receipt");Check(!Market.PayService(stylee,"Styling",50)&&seller.FamilyFunds==1050&&b.Revenue==50,"styling callback cannot double-charge receipt");var styleReceipt=stylee.Receipt;Tick();Check(!stylee.Completed&&!stylee.PaidService&&styleReceipt.Completed&&stylee.Receipt!=styleReceipt,"salon-to-retail clears service payment only after completion");Tick();Check(stylee.Activity==CustomerActivity.Shopping,"salon customer can shop afterwards");
  Setup();b.MixedServicesVersion=1;b.AdmissionEnabled=true;Dining();var ticket=Visit(50,false);ticket.AdmissionAccepted=true;Party(ticket,false);Tick();Check(ticket.Sim.FamilyFunds==499&&seller.FamilyFunds==1001&&ticket.DiningParty!=null,"time admission accrues independently while dining");
  var manual=Visit(51,true);manual.AdmissionAccepted=true;manual.Completed=true;Tick();Check(s.Customers.Contains(manual)&&manual.AdmissionAccepted&&!manual.Completed,"service completion does not cancel playable admission");var manualMeal=Party(manual,true);RestaurantFlow.Release(s,manualMeal,true);Check(s.Customers.Contains(manual)&&manual.AdmissionAccepted&&manual.DiningParty==null,"manual meal retains accepted admission");
  b.AdmissionEnabled=false;int funds=manual.Sim.FamilyFunds;Tick();Check(manual.Sim.FamilyFunds==funds,"disabling admission does not charge diners or shoppers");
  Setup();var old=Visit(60,false);old.MixedServicesVersion=0;old.BasketItems.Add(new BasketItem());old.Activity=CustomerActivity.None;MixedBusiness.RecoverVisit(old);Check(old.Activity==CustomerActivity.Shopping&&old.BasketCount==1&&old.MixedServicesVersion==1,"old saved basket migrates without loss");old.Activity=CustomerActivity.Styling;old.CompletedActivities=CustomerActivity.Dining;MixedBusiness.RecoverVisit(old);Check(old.Activity==CustomerActivity.Styling&&old.CompletedActivities==CustomerActivity.Dining,"persisted mixed selection is stable on repeated recovery");
  Setup();var canceled=Visit(61,true);canceled.Activity=CustomerActivity.Styling;Check(MixedBusiness.CanShop(canceled.Sim,b),"canceled styling does not lock playable retail");canceled.Pending=true;Check(!MixedBusiness.CanShop(canceled.Sim,b),"live styling cannot overlap shopping");
  foreach(int roll in new[]{0,1,2,99})Check(MixedBusinessRules.Choose(CustomerActivity.Styling,CustomerActivity.None,CustomerActivity.Styling|CustomerActivity.Shopping,true,roll)==CustomerActivity.Styling,"selected service stable across random ticks "+roll);
  Check(MixedBusinessRules.Choose(CustomerActivity.None,CustomerActivity.None,CustomerActivity.Shopping|CustomerActivity.Dining,true,0)==CustomerActivity.Dining,"hungry visitor can prefer a meal");
  Setup();b.RestaurantPricePercent=175;BusinessUI.Prices(new Sim(),b,true);Check(b.PricePercent==120&&b.RestaurantPricePercent==175&&!BusinessDialog.Restaurant,"retail price dialog cannot overwrite restaurant menu");BusinessDialog.Band=2;BusinessUI.RestaurantPrices(new Sim(),b);Check(b.RestaurantPricePercent==150&&b.PricePercent==120&&BusinessDialog.Restaurant,"restaurant price dialog cannot overwrite merchandise");
  Setup();b.PublicRestaurant=true;b.LastRecruit=0;ClothingCommunity.Populated=false;Tick();Check(b.LastRecruit==0,"empty unowned restaurant does not recruit the town");
  ClothingCommunity.Populated=true;Tick();Check(b.LastRecruit==Bootstrap.Now,"occupied unowned restaurant can recruit diners");
  Setup();b.PublicClothing=true;b.LastRecruit=0;Tick();Check(b.LastRecruit==0,"clothes-only public recruitment preserved");
  b.PublicRestaurant=true;Tick();Check(b.LastRecruit==Bootstrap.Now,"mixed unowned clothing restaurant recruits diners");
  Setup();b.LastRecruit=0;ClothingCommunity.Populated=false;Tick();Check(b.LastRecruit==Bootstrap.Now,"owned business recruitment unchanged");
  // 0.40.10: turned away without a table: the request is locked, the visit goes on.
  Setup();Styling();var locked=Visit(71,false);locked.Phase=VisitPhase.Browsing;locked.Activity=CustomerActivity.Dining;b.Customer(71).DiningLockUntil=Bootstrap.Now+90;
  Check(MixedBusiness.KeepBrowsing(s,locked)&&s.Customers.Contains(locked)&&locked.Activity==CustomerActivity.None&&(locked.CompletedActivities&CustomerActivity.Dining)==0,"No table keeps the visit and leaves dining for later");
  MixedBusiness.Think(s,locked,Bootstrap.Now,CustomerActivity.Dining);Check(locked.Activity!=CustomerActivity.Dining,"No new table request while locked");
  b.Customer(71).DiningLockUntil=Bootstrap.Now;MixedBusiness.Think(s,locked,Bootstrap.Now,CustomerActivity.Dining);Check(locked.Activity==CustomerActivity.Dining,"Dining is offered again after the lock");
  // A failed salon-only appointment releases the unpaid NPC visit through
  // normal Remove, after the owning interaction returns to maintenance.
  foreach(bool direct in new[]{false,true}){
   Setup();Styling();var canceledSalon=Visit(70,false);canceledSalon.CompletedActivities=CustomerActivity.Styling;canceledSalon.Activity=CustomerActivity.None;
   var canceledReceipt=canceledSalon.Receipt;var canceledSim=canceledSalon.Sim;b.Customer(70).Loyalty=123;
   if(direct)MixedBusiness.Think(s,canceledSalon,Bootstrap.Now,CustomerActivity.Styling);else Tick();
   Check(!s.Customers.Contains(canceledSalon)&&canceledSalon.Phase==VisitPhase.Leaving,"Exhausted salon-only NPC leaves through normal removal immediately: "+direct);
   Check(canceledSalon.Receipt==canceledReceipt&&!canceledReceipt.Completed&&!canceledSalon.PaidService,"Canceled salon removal never creates a completed/paid receipt: "+direct);
   Check(seller.FamilyFunds==1000&&canceledSim.FamilyFunds==500&&b.Revenue==0&&b.Customer(70).Loyalty==123,"Canceled salon removal preserves balances/revenue/loyalty: "+direct);
   var requestedAgain=s.Admit(canceledSim);Check(requestedAgain!=canceledSalon&&MixedBusiness.CanStartService(requestedAgain),"A later manual admission can request another service: "+direct);
  }
  foreach(bool direct in new[]{false,true}){
   Setup();Styling();var playableSalon=Visit(71,true);playableSalon.CompletedActivities=CustomerActivity.Styling;
   if(direct)MixedBusiness.Think(s,playableSalon,Bootstrap.Now,CustomerActivity.Styling);else Tick();
   Check(s.Customers.Contains(playableSalon)&&playableSalon.Phase!=VisitPhase.Leaving,"Exhausted salon does not send a playable Sim home: "+direct);
  }
  Setup();Styling();Retail();var salonShopper=Visit(72,false);salonShopper.CompletedActivities=CustomerActivity.Styling;Tick();
  Check(s.Customers.Contains(salonShopper)&&salonShopper.Activity==CustomerActivity.Shopping&&CustomerBehaviour.ShoppingTicks==1,"Failed salon visitor may continue shopping");
  Setup();Styling();Dining();var salonDiner=Visit(73,false);salonDiner.CompletedActivities=CustomerActivity.Styling;Tick();
  Check(s.Customers.Contains(salonDiner)&&salonDiner.DiningParty!=null,"Failed salon visitor may request the restaurant");
  Setup();Styling();b.MixedServicesVersion=1;b.AdmissionEnabled=true;var salonTicket=Visit(74,false);salonTicket.AdmissionAccepted=true;salonTicket.CompletedActivities=CustomerActivity.Styling;TicketAdmission.Retaining=true;Tick();
  Check(s.Customers.Contains(salonTicket)&&salonTicket.Activity==CustomerActivity.Admission,"Failed salon visit preserves accepted time admission");
  Setup();Styling();var unresolvedSalon=Visit(75,false);Tick();
  Check(s.Customers.Contains(unresolvedSalon)&&unresolvedSalon.Pending&&Crafting.Requests==1,"Unattempted salon visit still requests the service");
  Setup();Styling();var salonEscrow=Visit(76,false);salonEscrow.CompletedActivities=CustomerActivity.Styling;salonEscrow.BasketItems.Add(new BasketItem());Tick();
  Check(s.Customers.Contains(salonEscrow)&&CustomerBehaviour.ShoppingTicks==1&&!salonEscrow.Completed,"Failed salon never discards outstanding merchandise escrow");
  // This fixture doubles the unrelated salon social; the integrated salon
  // suite executes SalonOffers.Owns itself against its real request/social flow.
  Setup();Styling();var offeredSalon=Visit(77,false);offeredSalon.Activity=CustomerActivity.Styling;offeredSalon.Pending=true;object offeredOwner=new object();offeredSalon.NativeAction=offeredOwner;var offeredReceipt=offeredSalon.Receipt;SalonOffers.Owned=offeredSalon;
  Tick();Check(offeredSalon.Pending&&offeredSalon.NativeAction==offeredOwner&&offeredSalon.Receipt==offeredReceipt&&Crafting.Requests==0,"Full situation tick preserves active salon-social ownership after customer queue returns");
  SalonOffers.Owned=null;Tick();Check(offeredSalon.NativeAction==null&&Crafting.Requests==1&&!offeredSalon.Completed&&offeredSalon.Receipt==offeredReceipt,"Ended salon-social ownership permits ordinary service dispatch with original receipt");
  Console.WriteLine("Mixed business production runtime: "+checks+" checks PASS; native scheduling/routing/facilities simulated, no TS3 executed.");
 }
}

namespace Sims3.Gameplay{public static class RandomUtil{public static int Roll;public static int GetInt(int a,int z){return Roll;}}}
namespace Sims3.Gameplay.Utilities{}
namespace Sims3.SimIFace{}
namespace Sims3.Gameplay.Autonomy{public enum CommodityKind{Hunger}public delegate string GreyedOutTooltipCallback();}
namespace Sims3.Gameplay.Interactions{public class InteractionInstance{public Sim InstanceActor;} }
namespace Sims3.Gameplay.Abstracts{public class GameObject{public bool HasBeenDestroyed,InWorld,InUse;public GameObject Parent;public void UnParent(){}public void Destroy(){HasBeenDestroyed=true;}}}
namespace Sims3.Gameplay.Core{public class Lot{public object Register;public RestaurantHostStand Podium;public List<GameObject> Objects=new List<GameObject>();public IEnumerable<T> GetObjects<T>()where T:GameObject{foreach(GameObject obj in Objects)if(obj is T)yield return (T)obj;}}}
namespace Sims3.Gameplay.Objects.HobbiesSkills{public class StylingStation:GameObject{}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class RestaurantHostStand:GameObject{}public class CustomerBag:GameObject{public void RefreshPlacement(){}}}
namespace Sims3.Gameplay.Actors{
 public class Household{public int FamilyFunds;public void ModifyFamilyFunds(int n){FamilyFunds+=n;}}
 public class Desc{public ulong SimDescriptionId;public bool ChildOrAbove=true;}
 public class Occupation{public bool IsAtWork;}
 public class Motives{public float Hunger=10;public float GetValue(Sims3.Gameplay.Autonomy.CommodityKind c){return Hunger;}}
 public class Queue{public void CancelInteraction(Sims3.Gameplay.Interactions.InteractionInstance i,bool b){}}
 public class Sim{public static Dictionary<ulong,Sim> All=new Dictionary<ulong,Sim>();public bool IsSelectable,HasBeenDestroyed;public Lot LotCurrent;public Household Household;public Desc SimDescription;public Occupation Occupation;public Motives Motives=new Motives();public Queue InteractionQueue=new Queue();public int FamilyFunds{get{return Household.FamilyFunds;}}public object GetObjectInRightHand(){return null;}}
}
namespace Elanvr.OpenForBusiness{public static class RestaurantSeating{public static void Release(RestaurantParty p){}}public static class ClothingCommunity{public static bool Populated=true;public static bool Occupied(BusinessSession session){return Populated;}}
 public enum BusinessKind{Retail,Restaurant,Salon,Venue}public enum StaffJob{Stylist}public enum VisitPhase{Arriving,Browsing,WaitingForCheckout,Served,Leaving}public enum PerkTrack{Connections}
 public enum RestaurantStage{WaitingHost,Reception,WaitingBill,Paid,Leaving}
 public class BusinessData{public bool PublicClothing,PublicRestaurant,PublicSalon;public bool PublicCommunity{get{return PublicClothing||PublicRestaurant||PublicSalon;}}public BusinessKind Kind;public ulong OwnerSimId;public int MixedServicesVersion;public bool AdmissionEnabled,TicketAdmissionEnabled,Open,StaffOnDuty;public Household Owner;public int PricePercent=100,ServicePrice=50,AdmissionHourly=20,RestaurantPricePercent=100,Revenue,Sales;public long NextRestaurantPartyId=1;public List<object> RestaurantDebts=new List<object>();public double LastRecruit=Bootstrap.Now;public int RecruitDelay;public object Employee(ulong id){return null;}private Dictionary<ulong,CustomerData> customers=new Dictionary<ulong,CustomerData>();public CustomerData Customer(ulong id){CustomerData data;if(!customers.TryGetValue(id,out data)){data=new CustomerData();customers.Add(id,data);}return data;}public void Record(double now,string text,int n){}public void AwardRank(object t){}}
 public class CustomerData{public double DiningLockUntil;public int Purchases,Loyalty;public void Change(int n){}}
 public class StockData{public bool Pets;public bool Removed,Available=true;}
 public class BasketItem{public bool Paid,Returned;}
 public class CustomerBrain{public double Shopping;public bool NeedsHelp,Abandoning;public int QueuePatience,QueueStage,RouteFailures;public ulong QueueRegister,ChosenRegister;public void NewProduct(int a,int b){}}
 public class VisitData{public bool FromOutside;public double BrowseSince;public BusinessData Business;public ulong SimId,RegisterId,CashierSimId;public int MixedServicesVersion;public CustomerActivity Activity,CompletedActivities;public ulong AdmissionTicket;public bool AdmissionLeaving;public bool AdmissionAccepted,Held,Pending,PaidService,AdmissionRewarded;public Receipt Receipt=new Receipt();public bool Completed{get{return Receipt.Completed;}set{Receipt.Completed=value;}}public VisitPhase Phase=VisitPhase.Browsing;public RestaurantParty DiningParty;public StockData Stock;public CustomerBag ShoppingBag;public List<BasketItem> BasketItems=new List<BasketItem>();public List<StockData> Basket=new List<StockData>();public int BasketCount{get{return BasketItems.Count>0?BasketItems.Count:Basket.Count;}}public Sim Sim{get{return Sim.All[SimId];}}public double Started=100,NextAction,AdmissionAccrued;public object NativeAction;public CustomerBrain Shopping=new CustomerBrain();}
 public partial class BusinessSession{
  // 0.40.4 store checkout deadline needs the native queue and session lifecycle; bench-tested in game.
  private bool ShoppingDeadline(VisitData v,Sim sim,double now,CustomerActivity offered){return false;}
  public BusinessData Business;public Lot Lot;public bool SituationExited;public Sim Stylist;public List<VisitData> Customers=new List<VisitData>();public List<RestaurantParty> DiningParties=new List<RestaurantParty>();public List<object> DiningDuties=new List<object>();
  public VisitData Find(ulong id){return Customers.Find(delegate(VisitData v){return v.SimId==id;});}public VisitData Admit(Sim sim){return AdmitPlayer(sim);}public VisitData AdmitPlayer(Sim sim){var v=Find(sim.SimDescription.SimDescriptionId);if(v==null){v=new VisitData{Business=Business,SimId=sim.SimDescription.SimDescriptionId};Customers.Add(v);}return v;}
  public Sim Worker(StaffJob job,bool owner){return Stylist;}public static bool HasPendingInteraction(Sim sim){return false;}public void Remove(VisitData v,bool sendHome){Customers.Remove(v);v.Phase=VisitPhase.Leaving;}private void TickWorkers(double n,double dt){}private void QueueTravel(Sim sim){}private void Recruit(){}
 }
 public static class Bootstrap{public static bool Ready;public static int Generation=1;public static double Now;}
 public static class Registry{public static BusinessData Live;public static Lot CurrentLot;public static List<StockData> Stock=new List<StockData>();public static IEnumerable<StockData> StockAt(BusinessData b){return Stock;}public static Lot Lot(BusinessData b){return CurrentLot;}public static bool Owns(Sim sim,BusinessData b){return sim.Household==b.Owner;}public static Household Household(BusinessData b){return b.Owner;}public static object Talents(ulong id){return null;}}
 public static partial class Market{public static void SetPriceBand(BusinessData b,int band,bool all){b.PricePercent=BusinessPresentation.PriceBands[band];}public static BusinessSession Live;public static object Register(BusinessData b){return Live.Lot.Register;}public static BusinessSession Session(BusinessData b,bool create){return Live;}public static VisitData Visit(Sim sim,BusinessData b){return Live.Find(sim.SimDescription.SimDescriptionId);}public static bool OwnsBusinessProperty(BusinessData b){return true;}}
 public class GameTrade:ITrade{Household buyer,seller;int price;public GameTrade(VisitData v,Household a,Household b,int p,object x,object y,object z){seller=a;buyer=b;price=p;}public int Price{get{return price;}}public bool Validate(){return buyer.FamilyFunds>=price;}public bool MoveItem(){return true;}public void UndoItemMove(){}public void ChangeBuyerFunds(int n){buyer.ModifyFamilyFunds(n);}public void ChangeSellerFunds(int n){seller.ModifyFamilyFunds(n);}}
 public static class BusinessRules{public static int WageDue(double x){return (int)x;}}
 public static class CustomerRules{public const int MinimumArrivalDelay=3;public static bool LeavesAfterPayment(int n){return false;}}
 public static partial class CustomerBehaviour{public static int ShoppingTicks,QueueTicks;public static CustomerBrain Brain(VisitData v){return v.Shopping;}public static bool WantsToLeave(VisitData v){return false;}public static void Think(BusinessSession s,VisitData v,double n){ShoppingTicks++;}public static void TickQueue(BusinessSession s,VisitData v,double n){QueueTicks++;}}
 public static class CustomerDuty{public static void Refresh(VisitData v){}} public static class EmployeeDuty{public static void ReleaseCarried(Sim sim){}}
 public static class ShoppingBagPosture{public static void Hold(Sim s,CustomerBag b){}}
 public static class CustomerIndicators{public static void Refresh(VisitData v){}public static void Hide(VisitData v){}}
 public static class CustomerReview{public static void EndActivity(VisitData v){}public static void Publish(VisitData v){}}
 public static class CustomerWindowShopping{public static void Tick(BusinessSession s){}}
 public static class Crafting{public static int Requests;public static StylingStation Station(BusinessData b){foreach(StylingStation st in Registry.CurrentLot.GetObjects<StylingStation>())return st;return null;}public static bool RequestMakeover(VisitData v,StylingStation st,Sim stylist){if(!MixedBusiness.CanStartService(v))throw new Exception("invalid dispatch");Requests++;v.Pending=true;return true;}}
 public static class Services{public static void RequestDining(VisitData v){RestaurantFlow.Join(Market.Live,v.Sim,null,false);}}
 public class RestaurantParty{public bool TurnedAway;public long Id;public BusinessData Business;public GameObject Podium;public ulong LeaderId;public bool PlayerParty,VisitorFlow,ReceptionFlow,ReservationReleased;public int MenuPricePercent,Generation,ServiceVersion;public double Started,StageStarted,WaitStarted;public RestaurantStage Stage;public Receipt Receipt=new Receipt();public List<RestaurantDiner> Diners=new List<RestaurantDiner>();}
 public class RestaurantDiner{public ulong SimId;public int EntryLoyalty;public bool Served;public GameObject Plate;public Sim Sim{get{return Sim.All[SimId];}}}
 public class RestaurantAction{public RestaurantParty Party;public Sims3.Gameplay.Interactions.InteractionInstance Instance;}
 public static partial class RestaurantFlow{public static List<RestaurantAction> Actions=new List<RestaurantAction>();public static int DiningTicks;public static bool SetupReady=true;public static RestaurantHostStand Podium(BusinessData b){return Registry.CurrentLot.Podium;}public static bool Setup(BusinessData b,out string missing){missing="";return SetupReady&&Podium(b)!=null;}public static RestaurantParty Find(Sim sim){foreach(var p in Market.Live.DiningParties)foreach(var d in p.Diners)if(d.SimId==sim.SimDescription.SimDescriptionId)return p;return null;}public static bool ReservedWorker(ulong id){return false;}public static void Tick(BusinessSession s){DiningTicks++;}}
 public static class RestaurantRules{public static bool EligibleToDine(bool a,bool b,bool c,bool d,int e){return true;}}
 public static class RestaurantScene{public static bool Available{get{return true;}}}
 public static class RestaurantNative{public static void FinishWait(RestaurantParty p,Sim sim){}}
 public static class RestaurantDiningSocials{public static int Cancelled;public static void Cancel(RestaurantParty p){Cancelled++;}public static void Stop(){}public static bool IsParticipant(RestaurantParty p,Sims3.Gameplay.Actors.Sim s){return false;}}public static class RestaurantPeers{public static void Cancel(RestaurantParty p){}}
 public static class RestaurantService{public static void DiscardTray(RestaurantParty p){}}
 public static class RestaurantDiagnostics{public static void Event(RestaurantParty p,string text,object d){}}
}

namespace Elanvr.OpenForBusiness{public static class BusinessPresentation{public static int[] PriceBands={100,120,150};}public static class BusinessDialog{public static int Band=1;public static bool Restaurant;public static int? Price(Sim a,BusinessData b,bool all){Restaurant=false;return Band;}public static int? Price(Sim a,BusinessData b,bool all,bool restaurant){Restaurant=restaurant;return Band;}}public static partial class BusinessUI{public static bool Valid(Sim a,BusinessData b){return Bootstrap.Ready&&Registry.Live==b;}}}

namespace Elanvr.OpenForBusiness{public static class TicketAdmission{public static bool Retaining;public static bool Remains(VisitData v){return Retaining;}public static bool Controlled(BusinessData b){return false;}public static bool Tick(BusinessSession s,VisitData v,double now){return true;}}}

namespace Elanvr.OpenForBusiness{public static class SalonService{public static bool HasChairs(BusinessData b){return false;}public static bool Request(VisitData v){return false;}}}

namespace Elanvr.OpenForBusiness{public static class SalonOffers{public static VisitData Owned;public static bool Owns(VisitData v){return v!=null&&v==Owned&&v.Pending&&v.NativeAction!=null;}}}

namespace Elanvr.OpenForBusiness{public static class BusinessManagers{public static void Tick(BusinessSession session,double now){}}}

namespace Elanvr.OpenForBusiness{public static class TicketVisitors{public static void Observe(BusinessSession session){}}}
