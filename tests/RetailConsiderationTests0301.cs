using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;

class RetailConsiderationTests0301
{
 static int checks,cases;static List<string> failures=new List<string>();
 static VisitData visit;static StockData stock;static Sim sim;static InteractionInstance browse;
 static void Check(bool value,string message){checks++;if(!value)throw new Exception(message);}
 static void Near(double value,double expected,string message){Check(Math.Abs(value-expected)<.00001,message+" actual="+value+" expected="+expected);}
 static void Setup()
 {
  CustomerIndicators.Stop();RetailConsideration.Stop();Bootstrap.Generation++;Bootstrap.Ready=true;Bootstrap.Now=100;
  Bootstrap.Errors=0;Bootstrap.Traces.Clear();Cheats.sHeadlineEffectsHidden=false;
  RestaurantCustomers.Active=TicketAdmission.Active=SalonBrowsing.Active=false;
  CustomerBehaviour.Initializations=CustomerBehaviour.Advances=0;CustomerBehaviour.LastStock=null;Browse.FailCreate=false;
  ProgressMeter.Shows=ProgressMeter.Hides=0;object lot=new object();sim=new Sim{LotCurrent=lot};
  stock=new StockData();stock.Display.LotCurrent=lot;visit=new VisitData{Sim=sim,SimId=1,Stock=stock};
  browse=new Browse{Target=stock.Display};
 }
 static void Begin(){sim.CurrentInteraction=browse;Check(RetailConsideration.Begin(visit,stock,browse),"positioned current browse begins");}
 static void Case(string name,Action action){Setup();cases++;try{action();Console.WriteLine("PASS "+name);}catch(Exception error){failures.Add(name+": "+error.Message);Console.WriteLine("FAIL "+name+": "+error.Message);}}
 static void GuardReplay()
 {
  Setup();visit.Shopping.Interest=49;sim.CurrentInteraction=new InteractionInstance();
  CustomerIndicators.Refresh(visit);Check(sim.ProgressMeter==null&&ProgressMeter.Shows==0,"a selected item plus stored interest must not display during unrelated activity");
 }
 static int Main(string[] args)
 {
  if(args.Length>0&&args[0]=="--guard-replay"){GuardReplay();Console.WriteLine("active interaction indicator guard PASS");return 0;}
  Case("selection and approach do not start interest",delegate{
   CustomerIndicators.Refresh(visit);Check(sim.ProgressMeter==null,"selection does not display");
   Bootstrap.Now+=10;RetailConsideration.Advance(visit,stock,browse);Near(visit.Shopping.Interest,-1,"arrival does not initialize");Near(visit.Shopping.BrowseMinutes,0,"routing does not accumulate time");
   visit.Shopping.Interest=49;sim.CurrentInteraction=new InteractionInstance();CustomerIndicators.Refresh(visit);Check(sim.ProgressMeter==null,"saved interest cannot bypass active interaction");
  });
  Case("begin validates actual caller and product before initialization",delegate{
   sim.CurrentInteraction=new InteractionInstance();Check(!RetailConsideration.Begin(visit,stock,browse),"wrong current interaction rejected");Near(visit.Shopping.Interest,-1,"wrong current does not initialize");
   sim.CurrentInteraction=browse;var wrong=new StockData();wrong.Display.LotCurrent=sim.LotCurrent;Check(!RetailConsideration.Begin(visit,wrong,browse),"wrong product rejected");Near(visit.Shopping.Interest,-1,"wrong product does not initialize");
   sim.LotCurrent=new object();Check(!RetailConsideration.Begin(visit,stock,browse),"different lot rejected");Near(visit.Shopping.Interest,-1,"invalid lot does not initialize");
   Check(CustomerBehaviour.Initializations==0&&sim.ProgressMeter==null,"no collaborator or visual activation from invalid begin");
  });
  Case("active browse advances actual simulation minutes",delegate{
   Begin();Check(RetailConsideration.Considering(visit)&&sim.ProgressMeter!=null,"begin owns decision and meter");Near(visit.Shopping.Interest,20,"interest initialized once");
   Bootstrap.Now=102.75;RetailConsideration.Advance(visit,stock,browse);Near(visit.Shopping.BrowseMinutes,2.75,"time delta not fixed callback interval");Check(visit.Shopping.BrowseCycles==1,"first browse cycle");
   Bootstrap.Now=103;RetailConsideration.Advance(visit,stock,browse);Near(visit.Shopping.BrowseMinutes,3,"fractional deltas accumulate");Check(CustomerBehaviour.Initializations==1&&CustomerBehaviour.Advances==2,"init/advance boundaries distinct");
   var wrong=new StockData();Bootstrap.Now=104;RetailConsideration.Advance(visit,wrong,browse);Near(visit.Shopping.BrowseMinutes,3,"wrong product cannot advance active decision");
  });
  Case("unrelated current interaction blocks updates and meter",delegate{
   Begin();double initial=visit.Shopping.Interest;sim.CurrentInteraction=new InteractionInstance();Bootstrap.Now+=12;
   RetailConsideration.Advance(visit,stock,browse);CustomerIndicators.Refresh(visit);
   Near(visit.Shopping.Interest,initial,"unrelated interaction does not add interest");Near(visit.Shopping.BrowseMinutes,0,"unrelated interaction does not add browse time");Check(!RetailConsideration.Considering(visit)&&sim.ProgressMeter==null,"unrelated activity hides indicator");
  });
  Case("linked sales conversation preserves decision across old browse finally",delegate{
   Begin();visit.Shopping.Interest=47;visit.Shopping.BrowseMinutes=3;
   var seller=new InteractionInstance();var receiver=new InteractionInstance();RetailConsideration.BeginSales(visit,seller,receiver);
   Check(!RetailConsideration.Considering(visit)&&sim.ProgressMeter==null,"sales approach hides meter");RetailConsideration.End(visit,browse);Near(visit.Shopping.Interest,47,"old browse finally cannot clear sales state");
   sim.CurrentInteraction=receiver;RetailConsideration.SalesReady(visit,seller);Check(RetailConsideration.Considering(visit)&&sim.ProgressMeter!=null,"linked receiver exposes meter only after social begins");
   Check(RetailConsideration.HasDecision(visit,seller)&&!RetailConsideration.HasDecision(visit,browse),"only seller owns decision");
   RetailConsideration.Adjust(visit,stock,seller,9);Near(visit.Shopping.Interest,56,"linked sales adjusts existing interest");
   RetailConsideration.Adjust(visit,stock,browse,20);Near(visit.Shopping.Interest,56,"obsolete browse owner cannot adjust successor");
   Check(RetailConsideration.Continue(visit,stock,seller,0),"sales returns to browse");var next=sim.InteractionQueue.Items[0];Check(next is Browse,"retail continuation is Browse");
   RetailConsideration.End(visit,seller);Near(visit.Shopping.Interest,56,"old seller finally cannot erase queued successor");Check(sim.ProgressMeter==null,"queued continuation stays hidden during route");
   sim.CurrentInteraction=next;Check(RetailConsideration.Begin(visit,stock,next),"successor begins after position");Near(visit.Shopping.Interest,56,"same-product successor preserves interest");Near(visit.Shopping.BrowseMinutes,3,"same-product successor preserves browse minutes");
  });
  Case("show item bonus waits until positioned initialization",delegate{
   var seller=new InteractionInstance();var receiver=new InteractionInstance();sim.CurrentInteraction=receiver;
   RetailConsideration.BeginSales(visit,seller,receiver);RetailConsideration.SalesReady(visit,seller);Check(!RetailConsideration.HasDecision(visit,seller),"unexamined product has no initial decision");
   RetailConsideration.Adjust(visit,stock,seller,14);Near(visit.Shopping.Interest,-1,"show bonus does not initialize during conversation");Check(sim.ProgressMeter==null,"show proposal is not browse meter");
   Check(RetailConsideration.Continue(visit,stock,seller,0),"shown product queued");var next=sim.InteractionQueue.Items[0];RetailConsideration.End(visit,seller);Near(visit.Shopping.Interest,-1,"old seller leaves deferred bonus");
   sim.CurrentInteraction=next;Check(RetailConsideration.Begin(visit,stock,next),"shown product begins at item");Near(visit.Shopping.Interest,34,"deferred bonus applied once to initialized interest");
   RetailConsideration.Begin(visit,stock,next);Near(visit.Shopping.Interest,34,"repeated begin does not duplicate deferred bonus");
  });
  Case("pet continuation resumes its specialized decision after sales",delegate{
   stock.Pets=true;Begin();visit.Shopping.Interest=84;var seller=new InteractionInstance();var receiver=new InteractionInstance();
   RetailConsideration.BeginSales(visit,seller,receiver);sim.CurrentInteraction=receiver;RetailConsideration.SalesReady(visit,seller);
   Check(RetailConsideration.Continue(visit,stock,seller,7),"pet continuation enqueued");var next=sim.InteractionQueue.Items[0];
   Check(next is PetShopBrowse,"pet continuation never falls through generic retail");RetailConsideration.End(visit,seller);
   Check(sim.ProgressMeter==null,"resumed decision remains hidden until arrival");sim.CurrentInteraction=next;Check(RetailConsideration.Begin(visit,stock,next),"pet arrival resumes original owner");Near(visit.Shopping.Interest,91,"interest and pending sales bonus retained once");
  });
  Case("clothing continuation uses clothing browse",delegate{
   stock.Clothing=true;Begin();visit.Shopping.Interest=43;var seller=new InteractionInstance();var receiver=new InteractionInstance();RetailConsideration.BeginSales(visit,seller,receiver);
   sim.CurrentInteraction=receiver;RetailConsideration.SalesReady(visit,seller);Check(RetailConsideration.Continue(visit,stock,seller,0),"clothing continuation enqueued");
   var next=sim.InteractionQueue.Items[0];Check(next is ClothingBrowse,"rack does not use generic Browse");RetailConsideration.End(visit,seller);sim.CurrentInteraction=next;Check(RetailConsideration.Begin(visit,stock,next),"clothing browse begins");Near(visit.Shopping.Interest,43,"rack retains same decision");
  });
  Case("fitting suspends decision and resumes local clothing consideration",delegate{
   stock.Clothing=true;Begin();visit.Shopping.Interest=46;visit.Shopping.BrowseMinutes=2.5;var foreign=new InteractionInstance();
   RetailConsideration.SuspendForFitting(visit,foreign);Check(RetailConsideration.Considering(visit),"foreign fitting suspension cannot steal decision");
   RetailConsideration.SuspendForFitting(visit,browse);Check(!RetailConsideration.Considering(visit)&&sim.ProgressMeter==null,"fitting route hides active meter");
   Near(visit.Shopping.Interest,46,"fitting preserves interest");RetailConsideration.End(visit,browse);Near(visit.Shopping.Interest,46,"old browse finally cannot discard fitting decision");
   sim.CurrentInteraction=foreign;Bootstrap.Now+=30;RetailConsideration.Advance(visit,stock,browse);Near(visit.Shopping.BrowseMinutes,2.5,"fitting and travel do not count as browse time");
   Check(RetailConsideration.Continue(visit,stock,null,6),"unowned fitting continuation resumes once");var next=sim.InteractionQueue.Items[0];Check(next is ClothingBrowse&&sim.ProgressMeter==null,"fitting resumes through queued clothing route");
   sim.CurrentInteraction=next;Check(RetailConsideration.Begin(visit,stock,next),"post-fitting browse begins at rack");Near(visit.Shopping.Interest,52,"post-fitting bonus applies to preserved decision");Near(visit.Shopping.BrowseMinutes,2.5,"fitting clock remains excluded");
  });
  Case("sales ownership binds receipt and generation",delegate{
   var seller=new InteractionInstance();var receiver=new InteractionInstance();RetailConsideration.BeginSales(visit,seller,receiver);
   Check(RetailConsideration.OwnsSales(visit,seller)&&!RetailConsideration.OwnsSales(visit,receiver),"only initiating seller owns handoff");
   var receipt=visit.Receipt;visit.Receipt=new Receipt();Check(!RetailConsideration.OwnsSales(visit,seller),"receipt replacement invalidates owner");visit.Receipt=receipt;
   Bootstrap.Generation++;Check(!RetailConsideration.OwnsSales(visit,seller),"world replacement invalidates owner");
  });
  Case("cancellation ends decision without later refresh resurrection",delegate{
   Begin();RetailConsideration.End(visit,browse);Check(sim.ProgressMeter==null&&!RetailConsideration.Considering(visit),"cancel clears meter and owner");Near(visit.Shopping.Interest,-1,"cancel clears unrecorded decision");Check(visit.Stock==null,"cancel clears selected stock without help");
   for(int n=0;n<5;n++){Bootstrap.Now+=5;CustomerIndicators.Refresh(visit);RetailConsideration.Advance(visit,stock,browse);}Check(sim.ProgressMeter==null,"maintenance cannot resurrect ended decision");Near(visit.Shopping.Interest,-1,"stale callback cannot initialize after cancellation");
  });
  Case("cancel help keeps intention without keeping decision",delegate{
   Begin();visit.Shopping.NeedsHelp=true;RetailConsideration.End(visit,browse);Check(visit.Stock==stock,"help intention preserved");Near(visit.Shopping.Interest,-1,"help intention not an active decision");CustomerIndicators.Refresh(visit);Check(sim.ProgressMeter==null,"help intention alone cannot show meter");
  });
  Case("queue failure terminates pending decision",delegate{
   Begin();visit.Shopping.Interest=45;sim.InteractionQueue.Succeeds=false;
   Check(!RetailConsideration.Continue(visit,stock,browse,0),"failed queue rejected");Check(sim.InteractionQueue.Items.Count==1,"queue attempted once");Near(visit.Shopping.Interest,-1,"failed continuation cannot keep stale interest");Check(!RetailConsideration.Considering(visit)&&sim.ProgressMeter==null,"failed continuation has no display");
   CustomerIndicators.Refresh(visit);Check(sim.ProgressMeter==null,"failed queue refresh cannot resurrect");
  });
  Case("foreign owner cannot replace live decision",delegate{
   Begin();var obsolete=new InteractionInstance();Check(!RetailConsideration.Continue(visit,stock,obsolete,8),"foreign continuation rejected");Check(sim.InteractionQueue.Items.Count==0,"foreign continuation never queues");RetailConsideration.End(visit,obsolete);Check(RetailConsideration.Considering(visit),"foreign end cannot remove decision");
  });
  Case("receipt and world changes invalidate state without erasing newer data",delegate{
   Begin();visit.Receipt=new Receipt();visit.Shopping.Interest=77;CustomerIndicators.Refresh(visit);Check(!RetailConsideration.Considering(visit)&&sim.ProgressMeter==null,"new receipt invalidates old decision");
   RetailConsideration.End(visit,browse);Near(visit.Shopping.Interest,77,"old receipt end does not clear replacement data");Check(visit.Stock==stock,"old receipt end does not clear new stock");
   Begin();Bootstrap.Generation++;visit.Shopping.Interest=66;CustomerIndicators.Refresh(visit);Check(!RetailConsideration.Considering(visit)&&sim.ProgressMeter==null,"world generation invalidates");RetailConsideration.End(visit,browse);Near(visit.Shopping.Interest,66,"old world cleanup cannot alter newer data");
  });
  Case("old visit cleanup cannot hide newer visit meter",delegate{
   Begin();var old=visit;var oldBrowse=browse;var replacement=new VisitData{Sim=sim,SimId=old.SimId,Stock=stock};var next=new Browse{Target=stock.Display};sim.CurrentInteraction=next;
   Check(RetailConsideration.Begin(replacement,stock,next),"new visit begins");var meter=sim.ProgressMeter;Check(meter!=null,"new visit has own meter");RetailConsideration.End(old,oldBrowse);Check(sim.ProgressMeter==meter&&!meter.HasBeenDestroyed,"old visit cleanup respects meter ownership");Check(RetailConsideration.Considering(replacement),"old visit cleanup cannot clear successor decision");
  });
  Case("native foreign meter stays owned by native system",delegate{
   var foreign=new ProgressMeter();sim.ProgressMeter=foreign;Begin();Check(sim.ProgressMeter==foreign&&!foreign.HasBeenDestroyed,"browse preserves foreign meter");RetailConsideration.End(visit,browse);Check(sim.ProgressMeter==foreign&&!foreign.HasBeenDestroyed,"browse cleanup preserves foreign meter");
  });
  Case("closed unavailable complete and checkout states invalidate",delegate{
   Begin();stock.Available=false;CustomerIndicators.Refresh(visit);Check(!RetailConsideration.Considering(visit)&&sim.ProgressMeter==null,"sold product clears meter");stock.Available=true;
   visit.Business.Open=false;Check(!RetailConsideration.Considering(visit),"closed business invalidates");visit.Business.Open=true;
   visit.Completed=true;Check(!RetailConsideration.Considering(visit),"complete visit invalidates");visit.Completed=false;
   visit.Phase=VisitPhase.WaitingForCheckout;CustomerIndicators.Refresh(visit);Check(!RetailConsideration.Considering(visit)&&sim.ProgressMeter==null,"checkout cannot reuse purchase interest bar");
  });
  Case("nested vehicle browse honors only matching root command",delegate{
   var car=new BuyDisplayCar{Target=stock.Display};sim.CurrentInteraction=car;Check(RetailConsideration.Begin(visit,stock,browse),"matching vehicle command may execute inline browse");Check(RetailConsideration.Considering(visit),"explicit car parent counts as current context");
   Bootstrap.Now+=2;RetailConsideration.Advance(visit,stock,browse);Near(visit.Shopping.BrowseMinutes,2,"inline browse advances");RetailConsideration.End(visit,browse);
   visit.Stock=stock;sim.CurrentInteraction=new BuyDisplayCar{Target=new object()};Check(!RetailConsideration.Begin(visit,stock,browse),"unrelated vehicle target rejected");
  });
  Case("service-specific indicator guards remain independent",delegate{
   stock=null;visit.Stock=null;visit.Shopping.Interest=40;RestaurantCustomers.Active=true;CustomerIndicators.Refresh(visit);Check(sim.ProgressMeter!=null,"dining uses own guard");RestaurantCustomers.Active=false;CustomerIndicators.Refresh(visit);Check(sim.ProgressMeter==null,"dining end hides");
   TicketAdmission.Active=true;CustomerIndicators.Refresh(visit);Check(sim.ProgressMeter!=null,"ticket uses own guard");TicketAdmission.Active=false;CustomerIndicators.Refresh(visit);Check(sim.ProgressMeter==null,"ticket end hides");
   SalonBrowsing.Active=true;CustomerIndicators.Refresh(visit);Check(sim.ProgressMeter!=null,"salon uses own guard");SalonBrowsing.Active=false;CustomerIndicators.Refresh(visit);Check(sim.ProgressMeter==null,"salon end hides");
  });
  Case("stop removes live decisions",delegate{
   Begin();RetailConsideration.Stop();CustomerIndicators.Refresh(visit);Check(!RetailConsideration.Considering(visit)&&sim.ProgressMeter==null,"world cleanup removes active decisions");
  });
  Case("forget prevents detached visit from restoring indicator",delegate{
   Begin();RetailConsideration.Forget(visit);CustomerIndicators.Refresh(visit);Check(!RetailConsideration.Considering(visit)&&sim.ProgressMeter==null,"visit removal forgets owner before refresh");
  });
  CustomerIndicators.Stop();RetailConsideration.Stop();
  Console.WriteLine(checks+" checks in "+cases+" cases; failures="+failures.Count+". Actual helper/UI guard; explicit native boundaries, no drawing.");
  if(failures.Count>0){foreach(string line in failures)Console.Error.WriteLine(line);return 1;}return 0;
 }
}
