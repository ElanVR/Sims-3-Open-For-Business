// Runs the production definition, owned-offer guard and consideration state,
// plus the native receiver's linked Test method. Routing/animation are doubles.
using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Socializing;
class SalesRetestTests0333{
 static int checks;static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
 static int Main(){try{foreach(BusinessSocial.Mode mode in new[]{BusinessSocial.Mode.Sell,BusinessSocial.Mode.Manipulate,BusinessSocial.Mode.Discount,BusinessSocial.Mode.HardSell,BusinessSocial.Mode.Dazzle,BusinessSocial.Mode.Help}){
  Bootstrap.Generation++;Bootstrap.Ready=true;var lot=new object();var actor=new Sim{LotCurrent=lot};var target=new Sim{LotCurrent=lot};var stock=new StockData{Display=new Sims3.Gameplay.Abstracts.GameObject{LotCurrent=lot}};var visit=new VisitData{Sim=target,Stock=stock};Registry.Current=visit.Business;Market.Current=visit;
  var definition=new BusinessSocial.Definition(mode);var sale=new BusinessSocial{Actor=actor,Target=target,InteractionDefinition=definition};actor.CurrentInteraction=sale;
  var browse=new InteractionInstance();target.CurrentInteraction=browse;RetailConsideration.Seed(visit,stock,browse);CustomerBehaviour.Help=true;visit.Shopping.NeedsHelp=true;
  Check(sale.Test(),"initial offer eligible: "+mode);int interest=visit.Shopping.Interest;
  sale.Capture(visit,stock);RetailConsideration.BeginSales(visit,sale,null);RetailConsideration.EndOld(visit,browse);CustomerBehaviour.Help=false;
  var receiver=new SocialInteractionB{Actor=target,Target=actor,LinkedInteractionInstance=sale};
  Check(!RetailConsideration.Considering(visit),"approach keeps meter hidden: "+mode);
  Check(receiver.Test(),"native receiver re-test accepts its own handoff: "+mode);
  Check(visit.Shopping.Interest==interest,"re-test never mutates interest: "+mode);
  var menu=new BusinessSocial.Definition(mode);Check(!menu.Check(actor,target),"another menu definition cannot borrow the handoff: "+mode);
  var other=new BusinessSocial{Actor=actor,Target=target,InteractionDefinition=definition};actor.CurrentInteraction=other;Check(!receiver.Test(),"another running interaction cannot borrow reservation: "+mode);actor.CurrentInteraction=sale;
  sale.NativeAllowed=false;Check(!receiver.Test(),"native actor Test failures remain authoritative: "+mode);sale.NativeAllowed=true;receiver.NativeAllowed=false;Check(!receiver.Test(),"native receiver failures remain authoritative: "+mode);receiver.NativeAllowed=true;
  visit.Receipt=new Receipt();Check(!receiver.Test(),"new receipt invalidates stale sale: "+mode);sale.Capture(visit,stock);RetailConsideration.BeginSales(visit,sale,null);
  stock.Available=false;Check(!receiver.Test(),"sold item invalidates sale: "+mode);stock.Available=true;stock.Display.HasBeenDestroyed=true;Check(!receiver.Test(),"destroyed display invalidates sale: "+mode);stock.Display.HasBeenDestroyed=false;
  visit.Stock=new StockData();Check(!receiver.Test(),"switched offer invalidates sale: "+mode);visit.Stock=stock;visit.Completed=true;Check(!receiver.Test(),"completed visit invalidates sale: "+mode);visit.Completed=false;
  visit.Business.Open=false;Check(!receiver.Test(),"closed business invalidates sale: "+mode);visit.Business.Open=true;visit.Phase=VisitPhase.WaitingForCheckout;Check(!receiver.Test(),"checkout invalidates sale: "+mode);visit.Phase=VisitPhase.Browsing;
  Bootstrap.Generation++;Check(!receiver.Test(),"world generation invalidates sale: "+mode);
 }
 // Admission handoff uses its original machine/receipt/world validity too.
 var a=new Sim();var t=new Sim{LotCurrent=a.LotCurrent};var v=new VisitData{Sim=t};Registry.Current=v.Business;Market.Current=v;var d=new BusinessSocial.Definition(BusinessSocial.Mode.Manipulate);var s=new BusinessSocial{Actor=a,Target=t,InteractionDefinition=d};a.CurrentInteraction=s;s.CaptureTicket(v);TicketBrowsing.Seed(v,s);var r=new SocialInteractionB{Actor=t,Target=a,LinkedInteractionInstance=s};Check(r.Test(),"ticket owner survives hidden approach");TicketBrowsing.Enabled=false;Check(!r.Test(),"disabled machine invalidates ticket sale");
 Console.WriteLine(checks+" production sales re-test checks passed; native linked Test replayed, routing/animation not executed.");return 0;
 }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
}
namespace Sims3.UI{public delegate string GreyedOutTooltipCallback();}
namespace Sims3.Gameplay.Abstracts{public class GameObject{public object LotCurrent=new object();public bool HasBeenDestroyed;}}
namespace Sims3.Gameplay.Actors{public class Description{public ulong SimDescriptionId;public bool IsHuman=true;}public class Sim:Sims3.Gameplay.Abstracts.GameObject{public Description SimDescription=new Description();public InteractionInstance CurrentInteraction;}}
namespace Sims3.Gameplay.Autonomy{}
namespace Sims3.Gameplay.Interactions{
 public class InteractionDefinition{}public class InteractionInstance{public Sim Actor,Target;public InteractionDefinition InteractionDefinition;public InteractionInstance LinkedInteractionInstance;public bool NativeAllowed=true;public virtual bool Test(){return NativeAllowed;}}
}
namespace Sims3.Gameplay.Socializing{
 public class SocialInteractionA:InteractionInstance{public class Definition:InteractionDefinition{protected virtual bool Test(Sim a,Sim t,bool auto,ref Sims3.UI.GreyedOutTooltipCallback tip){return true;}}}
 public partial class SocialInteractionB:InteractionInstance{}
}
namespace Elanvr.OpenForBusiness{
 public class Receipt{}public enum VisitPhase{Browsing,WaitingForCheckout,Leaving}public enum BadgeKind{Sales}public enum PerkTrack{Perception,Motivation,Connections}
 public class StaffData{}public class TalentData{public int[] Perks={5,5,5};public int Badge(BadgeKind k){return 3;}}
 public class BusinessData{public bool Open=true;public StaffData Employee(ulong id){return null;}}
 public class StockData{public Sims3.Gameplay.Abstracts.GameObject Shown{get{return Display;}}public bool Available=true;public Sims3.Gameplay.Abstracts.GameObject Display;public string Name="stock";}
 public class CustomerBrain{public bool NeedsHelp;public int BargainPrice,Interest=47;}
 public class VisitData{public BusinessData Business=new BusinessData();public Receipt Receipt=new Receipt();public StockData Stock;public Sim Sim;public bool Completed;public VisitPhase Phase;public CustomerBrain Shopping=new CustomerBrain();public ulong SimId;}
 public static class Registry{public static BusinessData Current;public static BusinessData At(object lot){return Current;}public static bool Owns(Sim s,BusinessData b){return true;}public static TalentData Talents(ulong id){return new TalentData();}}
 public static class Market{public static VisitData Current;public static VisitData Visit(Sim s,BusinessData b){return Current!=null&&Current.Sim==s&&Current.Business==b?Current:null;}}
 public static class Bootstrap{public static bool Ready=true;public static int Generation;public static void Trace(string s){}}
 public static class CustomerBehaviour{public static bool Help;public static CustomerBrain Brain(VisitData v){return v.Shopping;}public static bool HelpReady(VisitData v){return Help;}}
 public static class RestaurantCustomers{public static object Considering(VisitData v){return null;}}
 public static class TicketAdmission{public static bool Considering(VisitData v){return false;}}
 public static class CustomerOffer{public static List<StockData> Available(VisitData v){return new List<StockData>();}}
 public static class CustomerIndicators{public static void Hide(VisitData v){}}
 public static class BusinessPerkRuntime{public static bool CanSocial(Sim a,Sim t,BusinessSocial.Mode m){return false;}public static bool CanPayMotives(Sim a,object costs){return false;}public static int Level(Sim s,PerkTrack p){return 5;}}
 public static class OriginalPerkRules{public static object PerkUpCosts,SpeechCosts;}
 public partial class BusinessSocial:SocialInteractionA{
  VisitData mRetailVisit,mTicketVisit;Receipt mRetailReceipt;StockData mRetailOffer;
  public enum Mode{Help,Sell,Discount,HardSell,Dazzle,Assess,Encourage,Rally,Interest,Prospect,Manipulate,Network,Numbers,Speech,Teach,Show}
  public void Capture(VisitData v,StockData st){mRetailVisit=v;mRetailReceipt=v.Receipt;mRetailOffer=st;}
  public void CaptureTicket(VisitData v){mTicketVisit=v;}
  public override bool Test(){return base.Test()&&((Definition)InteractionDefinition).Check(Actor,Target);}
  public partial class Definition:SocialInteractionA.Definition{bool mBound=true;public Mode Action;public Definition(Mode m){Action=m;}public bool Check(Sim a,Sim t){Sims3.UI.GreyedOutTooltipCallback tip=null;return Test(a,t,false,ref tip);}}
 }
 public static partial class RetailConsideration{
  static readonly Dictionary<VisitData,State> Active=new Dictionary<VisitData,State>();
  public static void Seed(VisitData v,StockData st,InteractionInstance owner){Active[v]=new State{Visit=v,Stock=st,Receipt=v.Receipt,Owner=owner,Generation=Bootstrap.Generation,Ready=true};}
  public static void EndOld(VisitData v,InteractionInstance old){if(Active[v].Owner==old)Active.Remove(v);}
 }
 // Machine native boundary; real TicketBrowsing.OwnsSales is compiled in host.
 public static partial class TicketBrowsing{
  class State{public InteractionInstance Owner;public int Generation;public Receipt Receipt;public VisitData Visit;}
  static Dictionary<VisitData,State>Active=new Dictionary<VisitData,State>();public static bool Enabled=true;
  static bool Live(State s){return Enabled&&s.Generation==Bootstrap.Generation&&s.Receipt==s.Visit.Receipt&&!s.Visit.Completed&&s.Visit.Business.Open;}
  public static void Seed(VisitData v,InteractionInstance owner){Active[v]=new State{Visit=v,Receipt=v.Receipt,Generation=Bootstrap.Generation,Owner=owner};}
 }
}
