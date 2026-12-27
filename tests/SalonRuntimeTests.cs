using System;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Socializing;
class SalonRuntimeTests
{
 static int checks;static BusinessData b;static BusinessSession session;static Lot lot;static Household buyer,seller;static Sim customer,stylist;static SalonChair chair;
 static void Check(bool value,string text){if(!value)throw new Exception(text);checks++;}
 static Sim SimAt(ulong id,Household family){Sim s=new Sim{Household=family,LotCurrent=lot,SimDescription=new SimDescription{SimDescriptionId=id}};s.SimDescription.CreatedSim=s;SimDescription.All[id]=s.SimDescription;lot.Sims.Add(s);return s;}
 static void Setup(){SalonService.Stop();Registry.Badges.Clear();Bootstrap.Generation++;Bootstrap.Ready=true;Bootstrap.Errors.Clear();Bootstrap.Traces.Clear();ModRemoval.InProgress=false;Relationship.Fail=false;Sims3.Gameplay.Utilities.RandomUtil.Draws.Clear();SalonAnimation.Phases.Clear();SalonAnimation.FailPhase=null;SalonAppearance.Accept=true;SalonAppearance.Commits=SalonAppearance.Rollbacks=0;TalentBadges.Awards=0;RestaurantFlow.ReservedId=0;Market.Property=true;lot=new Lot();buyer=new Household{FamilyFunds=500};seller=new Household{FamilyFunds=1000};customer=SimAt(1,buyer);stylist=SimAt(2,new Household{FamilyFunds=100});b=new BusinessData{Owner=seller,Lot=lot};b.Employees.Add(new StaffData{SimId=2,Job=StaffJob.Stylist});Registry.Current=b;session=new BusinessSession{Business=b};Market.Live=session;chair=new SalonChair{ObjectId=10,LotCurrent=lot};lot.Objects.Add(chair);}
 static VisitData Visit(){return session.AdmitPlayer(customer);}
 static SalonCycle Begin(bool free){VisitData v=Visit();Check(SalonService.Start(customer,stylist,chair,v,free),"Appointment queues successfully");return chair.Cycle;}
 static void Released(SalonCycle c){Check(c.Released&&chair.Cycle==null&&!SalonService.ReservedWorker(2),"Release exact chair and stylist reservation");Check(!c.Visit.Pending&&c.Visit.NativeAction==null,"Release own visit queue ownership");Check(chair.Uses.Count==0,"Native use-list registrations balanced");}
 static void Main(){
  foreach(bool community in new[]{false,true})foreach(bool player in new[]{false,true})foreach(bool free in new[]{false,true})foreach(bool failed in new[]{false,true}){
   Setup();b.PublicSalon=community;customer.IsSelectable=player;SalonCycle c=Begin(free);
   Check(c.Price==(free?0:58)&&c.Current,"Captured chair tariff and native visit ownership");Check(customer.InteractionQueue.InteractionList.Count==1&&stylist.InteractionQueue.InteractionList.Count==0,"Customer first; stylist half pushed when lead runs");
   Check(SalonService.Settle(c,failed),"Completed result settles");int paid=free?0:58;Check(buyer.FamilyFunds==500-paid&&seller.FamilyFunds==1000+paid,"Exact private/community service funds");Check(b.Customer(1).Loyalty==(failed?-80:50),"Original result loyalty for free and paid");Check(!SalonService.Settle(c,failed),"Repeated settle cannot charge or reward twice");Check(buyer.FamilyFunds==500-paid&&seller.FamilyFunds==1000+paid,"Idempotent funds");c.Release();Released(c);
  }
  foreach(string blocked in new[]{"unpaid","receipt","pending","checkout","meal","closed","worker break","worker quit","worker unavailable","assigned other","crosslot","customer pet","customer baby","stylist child","restaurant duty","worker queue","funds"}){
   Setup();VisitData v=Visit();
   switch(blocked){case"unpaid":v.Unpaid=1;break;case"receipt":v.Completed=true;break;case"pending":v.Pending=true;break;case"checkout":v.Phase=VisitPhase.WaitingForCheckout;break;case"meal":v.DiningParty=new object();break;case"closed":b.Open=false;break;case"worker break":b.Employees[0].OnBreak=true;break;case"worker quit":b.Employees[0].Quit=true;break;case"worker unavailable":b.StaffOnDuty=false;break;case"assigned other":chair.AssignedStylist=99;break;case"crosslot":stylist.LotCurrent=new Lot();break;case"customer pet":customer.SimDescription.IsHuman=false;break;case"customer baby":customer.SimDescription.ChildOrAbove=false;break;case"stylist child":stylist.SimDescription.TeenOrAbove=false;break;case"restaurant duty":RestaurantFlow.ReservedId=2;break;case"worker queue":stylist.InteractionQueue.InteractionList.Add(new InteractionInstance());break;case"funds":buyer.FamilyFunds=57;break;}
   Check(!SalonService.Start(customer,stylist,chair,v,false),"Preflight rejects "+blocked);Check(chair.Cycle==null&&!SalonService.ReservedWorker(2),"Rejected preflight reserves nothing: "+blocked);
  }
  Setup();customer.InteractionQueue.AllowAdd=false;Check(!SalonService.Start(customer,stylist,chair,Visit(),false),"Rejected customer queue rolls back reservation");Check(chair.Available&&!Visit().Pending&&Visit().NativeAction==null,"No ghost queue owner after rejection");
  Setup();SalonCycle live=Begin(false);SalonChair second=new SalonChair{ObjectId=11,LotCurrent=lot};lot.Objects.Add(second);Sim other=SimAt(3,new Household{FamilyFunds=300});VisitData otherVisit=session.Admit(other);Check(!SalonService.Start(other,stylist,second,otherVisit,false),"One stylist cannot occupy two chairs");Sim secondStylist=SimAt(4,new Household{FamilyFunds=100});b.Employees.Add(new StaffData{SimId=4,Job=StaffJob.Stylist});Check(!SalonService.Start(customer,secondStylist,second,live.Visit,false),"One customer cannot occupy two chairs");Check(SalonService.Start(other,secondStylist,second,otherVisit,false),"Two independent pairs can work in parallel");live.Release();Check(second.Cycle!=null&&second.Cycle.Current,"Releasing one pair preserves the other");second.Cycle.Release();
  Setup();b.PublicSalon=true;stylist.Household=seller;b.Employees[0].Job=StaffJob.Cashier;Check(!SalonService.Start(customer,stylist,chair,Visit(),false),"Public NPC household ownership cannot turn a cashier into a stylist");
  Setup();stylist.Household=seller;b.Employees[0].Job=StaffJob.Cashier;Check(SalonService.Start(customer,stylist,chair,Visit(),false),"Private owner may volunteer despite another employee job");chair.Cycle.Release();
  Setup();customer.Household=seller;Check(SalonService.Start(customer,stylist,chair,null,true),"Family service may have no customer visit");SalonCycle family=chair.Cycle;Check(SalonService.Settle(family,false)&&!SalonService.Settle(family,false),"No-visit free service still settles at most once");Check(seller.FamilyFunds==1000,"Family service does not transfer money within household");family.Release();
  foreach(string invalid in new[]{"generation","receipt","action","lot","destroy","close"}){
   Setup();SalonCycle c=Begin(false);if(invalid=="generation")Bootstrap.Generation++;else if(invalid=="receipt")c.Visit.Receipt=new Receipt();else if(invalid=="action")c.Visit.NativeAction=new object();else if(invalid=="lot")customer.LotCurrent=new Lot();else if(invalid=="destroy")chair.HasBeenDestroyed=true;else b.Open=false;
   Check(!SalonService.Settle(c,false),"Stale appointment cannot settle: "+invalid);Check(buyer.FamilyFunds==500&&seller.FamilyFunds==1000,"Stale appointment never changes funds: "+invalid);c.Release();
  }
  foreach(string fail in new[]{"route","stylist queue","Start1","Start2","Loop","Good","appearance"}){
   Setup();SalonCycle c=Begin(false);if(fail=="route")customer.RouteResult=false;else if(fail=="stylist queue")stylist.InteractionQueue.AllowAdd=false;else if(fail=="appearance")SalonAppearance.Accept=false;else SalonAnimation.FailPhase=fail;
   Check(!c.CustomerAction.Execute(),"Lead fails safely at "+fail);Check(buyer.FamilyFunds==500&&seller.FamilyFunds==1000,"No charge on interrupted scene "+fail);Released(c);Check(stylist.InteractionQueue.InteractionList.Count==0,"Receiver withdrawn after "+fail);
  }
  foreach(bool failed in new[]{false,true}){
   Setup();Sims3.Gameplay.Utilities.RandomUtil.Draw=failed?0:99;SalonCycle c=Begin(false);Check(c.CustomerAction.Execute(),"Real production lead completes "+failed);Check(SalonAppearance.Commits==1&&buyer.FamilyFunds==442&&b.Customer(1).Loyalty==(failed?-80:50),"Result commit and money occur once");Check(TalentBadges.Awards==1,"One stylist badge award");Check(stylist.InteractionQueue.Adds==1&&stylist.InteractionQueue.Cancels==1,"Linked receiver owned and cleaned in its queue");Check(customer.Routes[0]==100,"Customer uses exact imported route alias");Released(c);
  }
  Setup();SalonCycle close=Begin(false);SalonService.Close(b);Check(close.Released&&chair.Available&&!close.Visit.Pending,"Closing business cancels queued appointment");
  Setup();SalonCycle pickup=Begin(false);Check(!chair.HandToolAllowUserPickup()&&!chair.CanBeSold(),"Hand tool/sale disabled during reservation");pickup.Release();Check(chair.HandToolAllowUserPickup()&&chair.CanBeSold(),"Hand tool restored after cleanup");
  // This boundary models only queue creation. Local routing, original wait and
  // lifecycle ownership are executed against SalonRequest in SalonLocalBrowsingTests.
  Setup();b.Employees[0].OnBreak=true;VisitData waiting=Visit();Bootstrap.Now=100;
  Check(SalonService.Request(waiting)&&waiting.Pending&&waiting.NativeAction is SalonRequest,"Unavailable worker still allows an autonomous request to queue");
  Check(chair.Cycle==null&&buyer.FamilyFunds==500&&seller.FamilyFunds==1000,"Dispatch reserves neither stylist nor payment before the queued request runs");
  int queuedAdds=customer.InteractionQueue.Adds;Bootstrap.Now=190;
  Check(!SalonService.Request(waiting)&&customer.InteractionQueue.Adds==queuedAdds&&!waiting.Completed,"Dispatch cannot advance or time out an owned request in the background");
  customer.InteractionQueue.CancelInteraction((SalonRequest)waiting.NativeAction,false);
  Check(!waiting.Pending&&waiting.NativeAction==null,"Canceling queued browse releases only its ownership");
  foreach(int draw in new[]{0,1,20,39}){
   Setup();SalonCycle c=Begin(false);b.Customer(1).Loyalty=450;int staffBefore=stylist.FamilyFunds;
   Sims3.Gameplay.Utilities.RandomUtil.Draws.Enqueue(99);Sims3.Gameplay.Utilities.RandomUtil.Draws.Enqueue(draw);LTR.Total=0;Check(SalonService.Settle(c,false),"Production settlement automatically handles optional tip");int tip=10+draw;
   Check(stylist.FamilyFunds==staffBefore+tip&&buyer.FamilyFunds==442-tip,"Original optional tip amount to stylist household");Check(seller.FamilyFunds==1058&&b.Revenue==58&&b.Sales==1,"Tip never changes salon revenue or sale count");Check(c.Visit.Receipt.Completed&&c.Visit.SalonTipReceipt.Completed&&c.Visit.SalonTipReceipt!=c.Visit.Receipt,"Independent tip receipt preserves paid service");SalonTips.Complete(c.Visit,stylist,58);Check(stylist.FamilyFunds==staffBefore+tip,"Tip at most once per paid service receipt");Check(LTR.Total==3,"A tip adds 3 of relationship, once");c.Release();
  }
  foreach(string skip in new[]{"free","playable","same household","loyalty","chance","funds"}){
   Setup();SalonCycle c=Begin(skip=="free");b.Customer(1).Loyalty=skip=="loyalty"?449:450;if(skip=="playable")customer.IsSelectable=true;if(skip=="same household")stylist.Household=buyer;if(skip=="funds")buyer.FamilyFunds=67;
   int before=buyer.FamilyFunds,staffBefore=stylist.FamilyFunds;Sims3.Gameplay.Utilities.RandomUtil.Draws.Enqueue(skip=="chance"?49:99);Sims3.Gameplay.Utilities.RandomUtil.Draws.Enqueue(39);LTR.Total=0;Check(SalonService.Settle(c,false),"Base service succeeds without optional tip: "+skip);int cost=skip=="free"?0:58;Check(buyer.FamilyFunds==before-cost&&stylist.FamilyFunds==staffBefore-(stylist.Household==buyer?cost:0),"Optional tip omitted: "+skip);Check(LTR.Total==0,"The service alone never changes the relationship: "+skip);c.Release();
  }
  Setup();SalonCycle ownerTip=Begin(false);b.Customer(1).Loyalty=450;stylist.Household=seller;Sims3.Gameplay.Utilities.RandomUtil.Draws.Enqueue(99);Sims3.Gameplay.Utilities.RandomUtil.Draws.Enqueue(0);Check(SalonService.Settle(ownerTip,false),"Owner stylist settles service");Check(seller.FamilyFunds==1068&&b.Revenue==58,"Owner-stylist receives personal tip without adding service revenue");ownerTip.Release();
  Setup();SalonCycle rollback=Begin(false);b.Customer(1).Loyalty=450;stylist.Household.FailCreditOnce=true;Sims3.Gameplay.Utilities.RandomUtil.Draws.Enqueue(99);Sims3.Gameplay.Utilities.RandomUtil.Draws.Enqueue(39);Check(SalonService.Settle(rollback,false),"Optional tip failure cannot invalidate base service");Check(buyer.FamilyFunds==442&&stylist.FamilyFunds==100,"Tip credit failure refunds buyer independently");Check(rollback.Visit.Receipt.Completed&&!rollback.Visit.SalonTipReceipt.Completed&&!rollback.Visit.SalonTipReceipt.InFlight&&b.Revenue==58,"Tip failure preserves paid base-service receipt");rollback.Release();
  Setup();stylist.InteractionQueue.InteractionList.Add(new Manage());SalonCycle managing=Begin(false);Check(managing.Current,"Management command may request the owner service before returning");managing.Release();
  // A notification/relationship failure after committed money must not roll back the new appearance.
  Setup();SalonCycle presentation=Begin(false);Sims3.Gameplay.Utilities.RandomUtil.Draw=99;Relationship.Fail=true;bool completed=presentation.CustomerAction.Execute();Check(completed&&SalonAppearance.Commits==1&&buyer.FamilyFunds==442,"Committed service survives unrelated relationship failure");
  // A failed attempt is an exhausted autonomous service, not a paid receipt.
  // Repeated maintenance dispatches may offer other businesses on the same lot.
  foreach(string fail in new[]{"route","stylist queue","Start1","Start2","Loop","Good","appearance","cancel before Run","customer queue"}){
   Setup();customer.IsSelectable=false;VisitData visit=Visit();
   if(fail=="customer queue"){
    customer.InteractionQueue.AllowAdd=false;Check(!SalonService.Start(customer,stylist,chair,visit,false),"Rejected lead queue consumes automatic attempt");customer.InteractionQueue.AllowAdd=true;
   }else{
    SalonCycle cycle=Begin(false);
    if(fail=="route")customer.RouteResult=false;else if(fail=="stylist queue")stylist.InteractionQueue.AllowAdd=false;else if(fail=="appearance")SalonAppearance.Accept=false;else SalonAnimation.FailPhase=fail;
    if(fail=="cancel before Run")customer.InteractionQueue.CancelInteraction(cycle.CustomerAction,false);
    else Check(!cycle.CustomerAction.Execute(),"Interrupted production service ends: "+fail);
    Released(cycle);
   }
   Check(!visit.Completed&&!visit.PaidService,"Interrupted attempt does not fabricate a paid service: "+fail);
   Check((visit.CompletedActivities&CustomerActivity.Styling)!=0&&visit.Activity==CustomerActivity.None,"Interrupted attempt leaves styling and exhausts autonomous choice: "+fail);
   Check(buyer.FamilyFunds==500&&seller.FamilyFunds==1000&&b.Customer(1).Loyalty==0,"Interrupted attempt changes neither money nor loyalty: "+fail);
   int adds=customer.InteractionQueue.Adds;
   for(int tick=0;tick<20;tick++){
    Bootstrap.Now+=10;Check(!SalonService.Request(visit),"Maintenance must not restart failed appointment: "+fail+" tick "+tick);
    CustomerActivity next=MixedBusinessRules.Choose(visit.Activity,visit.CompletedActivities,CustomerActivity.Styling|CustomerActivity.Shopping|CustomerActivity.Dining,false,tick);
    Check(next==CustomerActivity.Shopping||next==CustomerActivity.Dining,"Other services remain available after failed salon: "+fail);
   }
   Check(customer.InteractionQueue.Adds==adds&&chair.Available,"No queue/reservation growth after failed appointment: "+fail);
   bool logged=false;foreach(string line in Bootstrap.Traces)if(line.Contains("SALON_RELEASE;")&&line.Contains("customer=1;")&&line.Contains("automaticRetrySuppressed=True"))logged=true;
   Check(logged,"Failure diagnostics identify customer and retry decision: "+fail);
   customer.RouteResult=true;stylist.InteractionQueue.AllowAdd=true;SalonAppearance.Accept=true;SalonAnimation.FailPhase=null;Sims3.Gameplay.Utilities.RandomUtil.Draw=99;
   Check(SalonService.Start(customer,stylist,chair,visit,false),"Explicit manual request can retry: "+fail);
   Check(chair.Cycle.CustomerAction.Execute()&&visit.Completed,"Explicit retry can complete: "+fail);
   Check(buyer.FamilyFunds==442&&seller.FamilyFunds==1058&&b.Customer(1).Loyalty==50,"Only explicit successful retry settles once: "+fail);
  }
  Setup();customer.IsSelectable=false;VisitData queueFailure=Visit();SalonChair alternate=new SalonChair{ObjectId=11,LotCurrent=lot};lot.Objects.Add(alternate);customer.InteractionQueue.AllowAdd=false;
  int beforeAdds=customer.InteractionQueue.Adds;Check(!SalonService.Request(queueFailure),"Automatic queue failure ends chair search");
  Check(customer.InteractionQueue.Adds==beforeAdds+1&&alternate.Cycle==null,"Rejected queue does not repeat across alternate chairs in the same dispatch");
  foreach(bool generationChange in new[]{false,true}){
   Setup();SalonCycle loading=Begin(false);Bootstrap.Ready=generationChange;if(generationChange)Bootstrap.Generation++;
   customer.InteractionQueue.CancelInteraction(loading.CustomerAction,false);
   Check((loading.Visit.CompletedActivities&CustomerActivity.Styling)==0&&loading.Visit.Activity==CustomerActivity.Styling,"Shutdown does not consume interrupted service attempt");
   Check(!loading.Visit.Completed&&buyer.FamilyFunds==500,"Shutdown preserves unfinished receipt without charge");
   Bootstrap.Ready=true;Check(SalonService.Request(loading.Visit)&&loading.Visit.Pending,"Restored visit may enqueue salon service after shutdown");Check(chair.Cycle==null,"Restored dispatch does not reserve a chair before queued execution");customer.InteractionQueue.CancelInteraction((SalonRequest)loading.Visit.NativeAction,false);
  }
  foreach(bool customerMissing in new[]{false,true}){
   Setup();SalonCycle unloading=Begin(false);Bootstrap.Ready=false;
   if(customerMissing)customer.SimDescription=null;else stylist.SimDescription=null;
   unloading.Release();Released(unloading);
   bool safeLog=false;foreach(string line in Bootstrap.Traces)if(line.Contains("SALON_RELEASE;")&&line.Contains(customerMissing?"customer=none;":"stylist=none;"))safeLog=true;
   Check(safeLog,"Release diagnostics tolerate a description already removed during unload");
  }
  foreach(int badge in new[]{0,1,2,3}){
   Setup();Registry.Talents(2).Level=badge;Sims3.Gameplay.Utilities.RandomUtil.Draw=99;SalonCycle exact=Begin(false);
   Check(exact.CustomerAction.Execute(),"Original finite work sequence completes for badge "+badge);
   int loops=0,entries=0;foreach(string phase in SalonAnimation.Phases){if(phase=="Loop")loops++;if(phase=="Start1")entries++;}
   Check(loops==SalonRules.Loops(badge)&&loops==5-badge&&entries==1,"Original counter-controlled loops remain exact, with one entrance "+badge);
  }
  Setup();System.Text.StringBuilder diagnostic=new System.Text.StringBuilder();int fundsBefore=buyer.FamilyFunds;SalonService.Diagnose(lot,diagnostic);Check(diagnostic.ToString().Contains("SALON_CHAIR;")&&diagnostic.ToString().Contains("available=True"),"Diagnostic records usable chair before a request");Check(diagnostic.ToString().Contains("SALON_WORKER;")&&diagnostic.ToString().Contains("eligible=True"),"Diagnostic records eligible staff");Check(chair.Cycle==null&&buyer.FamilyFunds==fundsBefore&&customer.InteractionQueue.Adds==0,"Snapshot never mutates funds, queue or reservation");
  SalonCycle diagnosticCycle=Begin(false);diagnostic.Length=0;SalonService.Diagnose(lot,diagnostic);Check(diagnostic.ToString().Contains("phase=Reserved")&&diagnostic.ToString().Contains("available=False"),"Snapshot exposes reserved cycle before animation starts");Check(chair.Cycle==diagnosticCycle&&diagnosticCycle.Current,"Snapshot preserves active cycle");diagnosticCycle.Release();b.Employees[0].OnBreak=true;diagnostic.Length=0;SalonService.Diagnose(lot,diagnostic);Check(diagnostic.ToString().Contains("break=True"),"Snapshot exposes reason unavailable stylist cannot start");
  Setup();chair.ServicePrice=91;chair.AssignedStylist=2;chair.OfferFreeMakeovers=true;chair.AddToUseList(customer);chair.AddToUseList(stylist);Check(chair.Cycle==null&&!chair.Available,"Loaded use-list without transient cycle blocks the old startup path");chair.OnStartup();Check(chair.Available&&chair.Uses.Count==0,"Startup clears orphaned loaded use-list");Check(chair.ServicePrice==91&&chair.AssignedStylist==2&&chair.OfferFreeMakeovers,"Startup recovery preserves saved chair configuration");SalonCycle recoveredStart=Begin(false);chair.AddToUseList(customer);chair.AddToUseList(stylist);chair.OnStartup();Check(chair.Cycle==recoveredStart&&recoveredStart.Current&&chair.Uses.Count==2,"Repeated startup preserves actual live reservation and use-list");recoveredStart.Release();chair.OnStartup();Check(chair.Available&&chair.Uses.Count==0,"Recovery remains idempotent after normal release");
  Console.WriteLine(checks+" salon runtime checks PASS; production service/receipt/payment sources compiled unchanged; native engine/render not executed");
 }
}
