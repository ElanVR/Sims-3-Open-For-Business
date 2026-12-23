using System;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Objects.ElanvrBusiness;
class SalonBrowsingTests
{
 static int checks;static VisitData visit;static SalonChair chair;
 static void Check(bool ok,string label){checks++;if(!ok)throw new Exception(label);}
 static void Setup(){visit=new VisitData{Activity=CustomerActivity.Styling};chair=new SalonChair{ObjectId=1};CustomerIndicators.Shown=CustomerIndicators.Hidden=0;}
 static void Main(){
  Setup();Check(!SalonBrowsing.Ready(visit,chair),"NPC considers service before buying");Check(!SalonBrowsing.Considering(visit)&&CustomerIndicators.Shown==1,"Equation alone cannot claim a local queued decision");Check(!visit.Completed&&!visit.Pending&&visit.Unpaid==3,"Browsing creates no receipt and preserves basket");
  visit.Shopping.Interest=99;double before=visit.Shopping.Shopping;Check(SalonBrowsing.Ready(visit,chair),"Original chair1012 threshold99 triggers purchase");Check(visit.Shopping.DecisionRecorded&&visit.Shopping.Shopping==before+35,"Decision completes original shopping motive once");Check(!SalonBrowsing.Considering(visit)&&CustomerIndicators.Hidden==1,"Buying ends browsing meter");Check(SalonBrowsing.Ready(visit,chair)&&visit.Shopping.Shopping==before+35,"Waiting for occupied chair cannot fulfill shopping twice");
  Setup();visit.Sim.FamilyFunds=0;Check(!SalonBrowsing.Ready(visit,chair),"Insolvent NPC does not start paid service");Check((visit.CompletedActivities&CustomerActivity.Styling)!=0&&visit.Activity==CustomerActivity.None&&!visit.Completed&&!visit.Pending&&visit.Unpaid==3,"Rejected purchase exhausts only styling and never pays or loses merchandise");
  Setup();chair.OfferFreeMakeovers=true;Check(!SalonBrowsing.Ready(visit,chair)&&visit.Shopping.InterestPrice==0,"Free advertisement uses zero price in shopping formula");
  Setup();SalonBrowsing.Ready(visit,chair);visit.Shopping.Interest=-50;Check(!SalonBrowsing.Ready(visit,chair)&&visit.Activity==CustomerActivity.None,"Original disinterest sentinel rejects service");
  Setup();SalonBrowsing.Ready(visit,chair);visit.Shopping.BrowseCycles=14;visit.Shopping.Interest=0;Check(!SalonBrowsing.Ready(visit,chair)&&(visit.CompletedActivities&CustomerActivity.Styling)!=0,"Original browse counter bounds unsuccessful decision");
  Setup();visit.Sim.IsSelectable=true;Check(SalonBrowsing.Ready(visit,chair)&&visit.Shopping.ProductKey==0&&CustomerIndicators.Shown==0,"Player explicitly chooses purchase and bypasses NPC decision");
  Setup();SalonBrowsing.Ready(visit,chair);visit.Pending=true;Check(!SalonBrowsing.Considering(visit),"Active service cannot display browse interest");visit.Pending=false;visit.Completed=true;Check(!SalonBrowsing.Considering(visit),"Paid service cannot display browse interest");
  Console.WriteLine(checks+" salon browsing assertions PASS; production shopping equations and original99 threshold; native world/render not executed");
 }
}
namespace Sims3.SimIFace{}
namespace Sims3.Gameplay{}
namespace Sims3.Gameplay.Utilities{}
namespace Sims3.Gameplay.Autonomy{public enum CommodityKind{Hunger}}
namespace Sims3.Gameplay.Core{public static class RandomUtil{public static int GetInt(int a,int b){return a;}public static bool RandomChance(int chance){return true;}}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public struct Guid{public ulong Value;public static implicit operator Guid(ulong value){return new Guid{Value=value};}}public class SalonChair{public Guid ObjectId;public bool OfferFreeMakeovers;public int ServicePrice=58;}}
namespace Elanvr.OpenForBusiness{
 [Flags]public enum CustomerActivity{None=0,Styling=4}public static class BusinessRules{public static int[] CustomerCaps=new int[11];}
 public class Household{}public class Motives{public float GetValue(Sims3.Gameplay.Autonomy.CommodityKind kind){return 50;}}
 public class Sim{public bool IsSelectable;public Household Household=new Household();public int FamilyFunds=500;public Motives Motives=new Motives();}
 public class CustomerData{public int Loyalty;}public class BusinessData{public bool BestOfTheBest;public CustomerData Data=new CustomerData();public CustomerData Customer(ulong id){return Data;}}
 public class VisitData{public CustomerActivity Activity,CompletedActivities;public bool Pending,Completed;public ulong SimId=1;public int Unpaid=3;public Sim Sim=new Sim();public BusinessData Business=new BusinessData();public CustomerBrain Shopping=new CustomerBrain{Shopping=-60,Initialized=true};}
 public static class SalonRequest{public static bool Considering(VisitData v){return false;}}
 public static class CustomerBehaviour{public static CustomerBrain Brain(VisitData visit){return visit.Shopping;}}
 public static class CustomerIndicators{public static int Shown,Hidden;public static void Refresh(VisitData v){Shown++;}public static void Hide(VisitData v){Hidden++;}}
}
