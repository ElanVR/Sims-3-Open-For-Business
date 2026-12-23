using System;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
class SalonLocalOffersTests
{
 static int checks;static Lot lot;static Sim customer,seller;static SalonChair chair;static BusinessData business;static BusinessSession session;static VisitData visit;
 static void Check(bool value,string label){checks++;if(!value)throw new Exception(label);}
 static Sim Person(ulong id,Household h){Sim s=new Sim{Household=h,LotCurrent=lot,SimDescription=new SimDescription{SimDescriptionId=id}};s.SimDescription.CreatedSim=s;SimDescription.All[id]=s.SimDescription;lot.Sims.Add(s);return s;}
 static void Setup(){Bootstrap.Ready=true;Bootstrap.Generation++;SalonService.Stop();Bootstrap.Now=100;Bootstrap.Errors.Clear();Bootstrap.Traces.Clear();ModRemoval.InProgress=false;Simulator.OnSleep=null;InteractionInstance.OnTimedLoop=null;InteractionInstance.TimedLoops=0;Sim.OnRoute=null;Sim.OnRadialRoute=null;RestaurantFlow.ReservedId=0;SimDescription.All.Clear();Registry.Badges.Clear();SocialInteractionA.Success=true;SocialInteractionA.Sync=true;SocialInteractionA.During=null;SocialInteractionA.Throw=null;SocialInteractionA.Runs=0;Relationship.Fail=false;Sims3.Gameplay.Utilities.AlarmManager.Global=new Sims3.Gameplay.Utilities.AlarmManager();lot=new Lot();customer=Person(1,new Household{FamilyFunds=500});seller=Person(2,new Household{FamilyFunds=1000});business=new BusinessData{Lot=lot,Owner=seller.Household};business.Employees.Add(new StaffData{SimId=2,Job=StaffJob.Stylist});Registry.Current=business;session=new BusinessSession{Business=business};Market.Live=session;visit=session.Admit(customer);visit.Activity=CustomerActivity.Styling;visit.Shopping.Initialized=true;visit.Shopping.Shopping=-60;chair=new SalonChair{ObjectId=11,LotCurrent=lot};lot.Objects.Add(chair);}
 static SalonOfferSocial Offer(){foreach(InteractionInstance a in seller.InteractionQueue.InteractionList)if(a is SalonOfferSocial)return(SalonOfferSocial)a;return null;}
 static SalonRequest Browse(){Check(SalonService.Request(visit),"Autonomous browse queued for offer test");return(SalonRequest)visit.NativeAction;}
 static void NoMoney(){Check(customer.FamilyFunds==500&&seller.FamilyFunds==1000&&!visit.Completed&&chair.Cycle==null,"Offer transfers no service money and owns no chair reservation");}
 static void Main(){
  foreach(bool accept in new[]{false,true}){
   Setup();customer.MoodManager.MoodValue=accept?50:-100;SalonRequest browse=Browse();CustomerBrain originalBrain=visit.Shopping;Receipt receipt=visit.Receipt;bool socialRan=false;
   InteractionInstance.OnTimedLoop=delegate{
    Check(SalonBrowsing.Considering(visit)&&SalonOffers.Customer(seller,customer,chair,false),"Current undecided chair browser remains a valid sales prospect");
    Check(SalonOffers.Push(seller,customer,chair,false),"Seller may enqueue offer to undecided customer");SalonOfferSocial social=Offer();
    SocialInteractionA.During=delegate{
     socialRan=true;Check(SalonOffers.Owns(visit)&&visit.Pending&&visit.NativeAction==social,"Native social holds exact visit owner while customer queue yields");Check(SalonSessionPendingProductionHost.SkipCleanup(visit,Bootstrap.Now),"Real situation guard retains social-owned visit when customer queue has returned");
     Check(browse.SocializationAllowed(customer,seller)&&!browse.SocializationAllowed(customer,Person(9,new Household())),"Yield grants only the matched salon conversation");
     Check(!SalonOffers.Push(seller,customer,chair,false),"Reentrant seller offer cannot create a second owner");
     int adds=customer.InteractionQueue.Adds;Check(!SalonService.Request(visit)&&customer.InteractionQueue.Adds==adds,"Situation maintenance cannot start another browse during social");NoMoney();
    };
    Check(social.Execute(),"Sales conversation completes with original accept/reject result");
   };
   Check(!browse.Execute()&&socialRan,"Old local browse yields without continuing behind sales conversation");Check(visit.Shopping==originalBrain&&visit.Receipt==receipt&&(visit.CompletedActivities&CustomerActivity.Styling)==0,"Offer yield preserves purchase interest, receipt and future styling eligibility");
   Check(!SalonOffers.Owns(visit)&&!SalonBrowsing.Considering(visit),"Finished conversation cannot retain browse or offer meter");NoMoney();
   if(accept){SalonRequest accepted=visit.NativeAction as SalonRequest;Check(accepted!=null&&accepted!=browse&&visit.Pending,"Accepted offer owns one successor customer request");InteractionInstance.OnTimedLoop=null;customer.Reasons=ExitReason.None;Check(accepted.Execute()&&chair.Cycle!=null,"Accepted sales offer starts service without another interest decision");Check(InteractionInstance.TimedLoops==1&&visit.NativeAction is SalonMakeover,"Accepted handoff never repeats browse loops or clears paired-service owner");chair.Cycle.Release();}
   else{Check(!visit.Pending&&visit.NativeAction==null,"Rejected sales offer releases only itself");Check(SalonService.Request(visit),"Rejected customer may resume considering with preserved interest");double priorMinutes=visit.Shopping.BrowseMinutes;int priorCycles=visit.Shopping.BrowseCycles;InteractionInstance.OnTimedLoop=delegate{Check(visit.Shopping.BrowseMinutes==priorMinutes&&visit.Shopping.BrowseCycles==priorCycles,"Resuming after rejected offer adds no synthetic initial interest update");customer.AddExitReason(ExitReason.Canceled);};Check(!((SalonRequest)visit.NativeAction).Execute(),"Resumed consideration remains independently cancellable");}
  }
  Setup();SalonRequest freeBrowse=Browse();InteractionInstance.OnTimedLoop=delegate{Check(SalonOffers.Push(seller,customer,chair,true),"Free1008 offer may claim undecided browser directly");Check(SocialInteractionA.Runs==0&&visit.Pending&&visit.NativeAction is SalonRequest&&visit.NativeAction!=freeBrowse,"Free offer skips invented conversation and owns successor");};Check(!freeBrowse.Execute(),"Free offer ends only the old browse");Check((visit.CompletedActivities&CustomerActivity.Styling)==0&&visit.Shopping.Interest<99,"Free acceptance skips purchase-bar requirement without consuming visit");InteractionInstance.OnTimedLoop=null;customer.Reasons=ExitReason.None;Check(((SalonRequest)visit.NativeAction).Execute()&&chair.Cycle.Price==0,"Free offered successor starts free paired service");chair.Cycle.Release();
  foreach(string failure in new[]{"social failure","exception","generation","shutdown","new receipt","new owner","new visit","cancel","customer cancel","customer user cancel"}){
   Setup();SalonRequest browse=Browse();InteractionInstance successor=new InteractionInstance();VisitData replacement=null;int beforeErrors=Bootstrap.Errors.Count;
   InteractionInstance.OnTimedLoop=delegate{
    Check(SalonOffers.Push(seller,customer,chair,false),"Offer queued before invalidation: "+failure);SalonOfferSocial social=Offer();
    SocialInteractionA.During=delegate{
     Check(SalonOffers.Owns(visit),"Offer owns visit before invalidation: "+failure);
     if(failure=="social failure")SocialInteractionA.Success=false;else if(failure=="exception")SocialInteractionA.Throw=new Exception("injected social failure");else if(failure=="generation")Bootstrap.Generation++;else if(failure=="shutdown")Bootstrap.Ready=false;else if(failure=="new receipt")visit.Receipt=new Receipt();else if(failure=="new owner"){visit.NativeAction=successor;visit.Pending=true;}else if(failure=="new visit"){session.Customers.Remove(visit);replacement=session.Admit(customer);replacement.Pending=true;replacement.NativeAction=successor;}else if(failure=="customer cancel")customer.AddExitReason(ExitReason.Canceled);else if(failure=="customer user cancel")customer.AddExitReason(ExitReason.UserCanceled);else seller.AddExitReason(ExitReason.Canceled);
    };
    Check(!social.Execute(),"Invalidated offer cannot accept or enqueue service: "+failure);
   };
   Check(!browse.Execute(),"Old browse exits after invalidated offer: "+failure);NoMoney();Check((visit.CompletedActivities&CustomerActivity.Styling)==0,"Offer interruption does not exhaust original consideration: "+failure);
   if(failure=="new owner")Check(visit.Pending&&visit.NativeAction==successor,"Offer cleanup preserves foreign successor");else Check(!visit.Pending&&visit.NativeAction==null,"Offer cleanup releases original owner after invalidation: "+failure);
   if(replacement!=null)Check(replacement.Pending&&replacement.NativeAction==successor,"Offer cleanup does not mutate replacement visit ownership");Check(Bootstrap.Errors.Count==beforeErrors+(failure=="exception"?1:0),"Only injected ordinary exception logged: "+failure);
  }
  Setup();SalonRequest normalFinish=Browse();InteractionInstance.OnTimedLoop=delegate{Check(SalonOffers.Push(seller,customer,chair,false),"Normal finished social queued for considering customer");SocialInteractionA.During=delegate{seller.AddExitReason(ExitReason.Finished);customer.AddExitReason(ExitReason.StageComplete);Check(seller.HasExitReason(ExitReason.Default)&&customer.HasExitReason(ExitReason.Default),"Native Default includes normal Finished and StageComplete flags");Check(SalonOffers.Owns(visit),"Normal actor Finished and customer StageComplete preserve offer ownership");};Check(Offer().Execute(),"Normal conversation completion accepts despite benign finish flags");};Check(!normalFinish.Execute()&&visit.NativeAction is SalonRequest&&visit.Pending,"Benign finish flags retain accepted successor instead of cancelling it");NoMoney();
  Setup();SalonRequest untouched=Browse();int untouchedLoops=0;InteractionInstance.OnTimedLoop=delegate{untouchedLoops++;if(untouchedLoops==1){Check(SalonOffers.Push(seller,customer,chair,false),"Queued sales pitch may be cancelled before it starts");seller.InteractionQueue.CancelInteraction(Offer(),false);Check(visit.NativeAction==untouched&&SalonBrowsing.Considering(visit),"Cancelling queued seller action leaves current browse owner intact");}else visit.Shopping.Interest=99;};Check(untouched.Execute()&&chair.Cycle!=null&&untouchedLoops==2,"Customer continues ordinary browse after unstarted offer cancellation");chair.Cycle.Release();
  Setup();SalonRequest rejectedFree=Browse();InteractionInstance.OnTimedLoop=delegate{customer.InteractionQueue.AllowAdd=false;Check(!SalonOffers.Push(seller,customer,chair,true),"Rejected free-successor queue fails without reserving service");};Check(!rejectedFree.Execute(),"Rejected offered successor stops only yielded browse");Check(!visit.Pending&&visit.NativeAction==null&&(visit.CompletedActivities&CustomerActivity.Styling)==0,"Rejected offered queue permits future consideration without orphaned ownership");NoMoney();
  Setup();Check(SalonService.Request(visit),"Queued but not arrived browse exists");Check(!SalonRequest.CanYieldToOffer(visit,chair)&&!SalonOffers.Customer(seller,customer,chair,false),"Queued remote customer cannot be taken as a local sales target");customer.InteractionQueue.CancelInteraction((SalonRequest)visit.NativeAction,false);
  Console.WriteLine(checks+" integrated salon offer/browse checks PASS; real ownership and original sales rules, native social/queue/render explicitly doubled");
 }
}
