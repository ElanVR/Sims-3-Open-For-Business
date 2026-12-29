using System;
using System.IO;
using System.Globalization;
using Elanvr.OpenForBusiness;
class CustomerRulesTests
{
 static int checks;static double N(string[] row,int n){return double.Parse(row[n],CultureInfo.InvariantCulture);}static int I(string[] row,int n){return (int)N(row,n);}
 static void Equal(double actual,double expected,string label){if(Math.Abs(actual-expected)>1e-8)throw new Exception(label+": actual="+actual+" original="+expected);checks++;}
 static void Check(bool value,string label){if(!value)throw new Exception(label);checks++;}
 // 0.40.10: TS2 7F028F29:105C, 1056, 100E, 105F and 1054.
 static void Arrivals(){
  for(int rank=-5;rank<=10;rank++)for(int review=-15;review<=15;review+=15)for(int hour=0;hour<=8;hour++){int p=CustomerRules.Population(rank,review,hour);Check(p>=2&&p==Math.Max(2,Math.Min(CustomerRules.TargetPopulation(rank,review),hour)),"open business population "+rank+"/"+review+"/"+hour);}
  Equal(CustomerRules.Population(-5,-15,0),2,"worst business at night keeps two");Equal(CustomerRules.Population(10,15,8),8,"hour still caps the best business");Equal(CustomerRules.Population(10,15,20),12,"rank ten with a good review");
  Equal(CustomerRules.ArrivalDelay(0,false,0,0),10,"shortest neutral wait");Equal(CustomerRules.ArrivalDelay(0,true,0,9),19,"longest neutral wait");Equal(CustomerRules.ArrivalDelay(0,false,15,0),5,"good review");Equal(CustomerRules.ArrivalDelay(0,false,-15,9),24,"bad review");
  Equal(CustomerRules.ArrivalDelay(4,false,0,5),11,"rank shortens the wait");Equal(CustomerRules.ArrivalDelay(10,false,15,0),3,"minimum wait");Equal(CustomerRules.ArrivalDelay(-2,false,0,5),15,"negative rank alone does not change the wait");Equal(CustomerRules.ArrivalDelay(-2,true,0,5),11,"negative rank one star from recovery");
  Equal(CustomerRules.PartySize(0,2),0,"full");Equal(CustomerRules.PartySize(-3,2),0,"over the cap");for(int missing=1;missing<=9;missing++)for(int roll=0;roll<30;roll++){int size=CustomerRules.PartySize(missing,roll);Check(size>=1&&size<=3&&size<=missing,"party fits "+missing);}Equal(CustomerRules.PartySize(9,2),3,"party of three");
  ulong[] homes={1,1,2,3,1};bool[] back={true,false,true,false,false};
  CustomerRules.Pick first=delegate(int n){return 0;};var family=CustomerRules.Party(homes,back,3,first);Check(family.Count==3&&family[0]==0&&family[1]==1&&family[2]==4,"relatives come together without a loyalty check");
  CustomerRules.Pick apart=delegate(int n){return n==100?75:0;};var strangers=CustomerRules.Party(homes,back,3,apart);Check(strangers.Count==2&&strangers[0]==0&&strangers[1]==2,"others need the loyalty check and never repeat");
  Equal(CustomerRules.Party(homes,new bool[5],3,first).Count,0,"nobody wants to come");Equal(CustomerRules.Party(new ulong[0],new bool[0],3,first).Count,0,"empty town");
  System.Random random=new System.Random(7);int same=0,pairs=20000;ulong[] town=new ulong[40];bool[] all=new bool[40];for(int n=0;n<40;n++){town[n]=(ulong)(n/4);all[n]=true;}
  for(int n=0;n<pairs;n++){var pair=CustomerRules.Party(town,all,2,delegate(int count){return random.Next(count);});Check(pair.Count==2&&pair[0]!=pair[1],"distinct pair");if(town[pair[0]]==town[pair[1]])same++;}
  double rate=same/(double)pairs,expected=0.75+0.25*3/39;Check(Math.Abs(rate-expected)<0.012,"family rate "+rate);
  int critics=0;for(int roll=0;roll<100;roll++){if(CustomerReviewRules.SendCritic(false,roll))critics++;Check(!CustomerReviewRules.SendCritic(true,roll),"no critic during a review");}Equal(critics,18,"critic chance per day");
  Check(CustomerReviewRules.Active(15,1000,1000)&&CustomerReviewRules.Active(-15,1000,5319),"review lasts three days");Check(!CustomerReviewRules.Active(-15,1000,5320)&&!CustomerReviewRules.Active(0,1000,1000),"review expires");
 }
 static void Main(string[] args){
  foreach(string line in File.ReadAllLines(args[0])){
   string[] row=line.Split('\t');double expected=N(row,row.Length-1),actual;
   switch(row[0]){
    case "I":actual=CustomerRules.InitialInterest(I(row,1),I(row,2),N(row,3),N(row,4),I(row,5),I(row,6),I(row,7)!=0,I(row,8)!=0,I(row,12),I(row,13)!=0);break;
    case "A":actual=CustomerRules.AdvanceInterest(N(row,9),I(row,1),I(row,2),N(row,10),N(row,3),N(row,4),I(row,5),I(row,6),I(row,7)!=0,I(row,11));break;
    case "L":actual=CustomerRules.LoyaltyForProfit((int)(10000*(100+N(row,1))/100),10000);break;
    case "S":actual=CustomerRules.SocialInterest(I(row,2),I(row,1),1);expected=(int)expected;break;
    case "D":actual=CustomerSalesRules.DiscountedPrice(I(row,1),I(row,2));expected=(int)expected;break;
    case "G":actual=CustomerRules.Advertisement(I(row,1),I(row,2),I(row,3));break;
    default:throw new Exception("Unknown oracle record");
   }
   Equal(actual,expected,line);
  }
  for(int roll=0;roll<100;roll++){ShoppingChoice c=CustomerRules.Choose(roll);Check(c==(roll<20?ShoppingChoice.LookForBetter:roll<35?ShoppingChoice.AskForHelp:roll<60?ShoppingChoice.BrowseRandom:ShoppingChoice.Idle),"CT Start Shopping branches");}
  Equal(CustomerRules.ShoppingAfterBrowse(-60,true),-25,"browse success fulfillment");Equal(CustomerRules.ShoppingAfterBrowse(-60,false),-35,"browse rejection fulfillment");
  CustomerBrain brain=new CustomerBrain();Check(!CustomerRules.BrowseFailed(brain),"initial browse active");brain.BrowseCycles=15;Check(CustomerRules.BrowseFailed(brain),"fifteen-cycle timeout");brain.BrowseCycles=0;brain.EmptyCycles=5;Check(CustomerRules.BrowseFailed(brain),"five empty-interest cycles");
  for(int occurrence=1;occurrence<5;occurrence++){Equal(CustomerRules.Diminish(100,occurrence),occurrence==1?100:occurrence==2?50:10,"repeat positive");Equal(CustomerRules.Diminish(-100,occurrence),occurrence==1?-100:occurrence==2?-50:-10,"repeat negative");}
  Equal(CustomerRules.Diminish(1,10),1,"minimum positive");Equal(CustomerRules.Diminish(-1,10),-1,"minimum negative");
  Equal(brain.RecordSale(1,11,0),1,"first social");Equal(brain.RecordSale(1,11,0),2,"repeat social");Equal(brain.RecordSale(1,12,0),1,"new product");Equal(brain.RecordSale(2,11,0),1,"new seller");Equal(brain.RecordSale(1,11,1),1,"new technique");
  int totalPenalty=0,stage=0;for(int patience=50;patience>=0;patience-=2){int next=CustomerRules.QueueStage(patience);while(stage<next)totalPenalty+=CustomerRules.QueuePenalty(++stage);}Equal(totalPenalty,-85,"three distinct queue penalties before abandonment");
  Check(!CustomerSalesRules.Accept(SalesTechnique.Basic,3,-100,50,800,false),"bad mood not overridden by badge");Check(!CustomerSalesRules.Accept(SalesTechnique.Dazzle,3,100,-25,800,false),"hostile relationship blocks sale");Check(CustomerSalesRules.Accept(SalesTechnique.Dazzle,3,20,25,800,false),"dazzle personality threshold");
  Equal(CustomerSalesRules.BuyBar(SalesTechnique.HardSell,false),-80,"hard sell rejection");Equal(CustomerSalesRules.Loyalty(SalesTechnique.Dazzle,false),-150,"dazzle rejection");Equal(CustomerSalesRules.Loyalty(SalesTechnique.Help,true),40,"help reward");
  Equal(CustomerRules.ClampInterest(99.5),99.5,"original Lua only replaces results at least one hundred");Equal(CustomerRules.ClampInterest(100),99,"full interest clamp");
  for(int roll=0;roll<101;roll++){Check(CustomerRules.LeavesAfterPayment(roll)==(roll<=75),"checkout leave boundary");if(roll<100)Check(CustomerRules.ReporterChoice(roll)==(roll<33?ShoppingChoice.AskForHelp:roll<66?ShoppingChoice.BrowseRandom:ShoppingChoice.Idle),"reporter choice branches");}
  for(int stars=-5;stars<=5;stars++){int[] expected={15,25,35,45,65,75,80,85,90,95,100};int count=0;for(int roll=0;roll<100;roll++)if(CustomerRules.Returns(stars,roll))count++;Equal(count,expected[stars+5],"original visitor return distribution");}
  Equal(CustomerRules.TargetPopulation(-1,0),0,"negative rank does not acquire rank-zero customers");Equal(CustomerRules.TargetPopulation(0,15),5,"good review population reward");Equal(CustomerRules.TargetPopulation(0,-15),1,"bad review population penalty");Equal(CustomerRules.HourlyCap(5,71,false,0),0,"no invented minimum customer population at night");
  Arrivals();
  Equal(CustomerRules.BagGrade(650),0,"cheap bag upper inclusive boundary");Equal(CustomerRules.BagGrade(651),1,"medium bag starts above six hundred fifty");Equal(CustomerRules.BagGrade(2000),1,"medium upper inclusive boundary");Equal(CustomerRules.BagGrade(2001),2,"expensive bag threshold");
  Equal(CustomerReviewRules.Note(99,100),40,"reporter records improvement");Equal(CustomerReviewRules.Note(100,99),-50,"reporter records loss");Equal(CustomerReviewRules.Note(1000,1000),0,"loyalty cap does not award phantom reviewer points");Equal(CustomerReviewRules.Finished(99),0,"review not ready");Equal(CustomerReviewRules.Finished(100),1,"good review boundary");Equal(CustomerReviewRules.Finished(-100),-1,"bad review boundary");Check(CustomerReviewRules.Award(2,3)&&!CustomerReviewRules.Award(3,3),"best award requires three stars and an actual improvement");
  Check(CustomerSalesRules.Accept(SalesTechnique.Manipulate,0,0,0,0,false)&&!CustomerSalesRules.Accept(SalesTechnique.Manipulate,0,-1,100,0,false)&&!CustomerSalesRules.Accept(SalesTechnique.Manipulate,0,100,-1,0,false),"NPC manipulation accepts from zero loyalty AND mood");Check(CustomerSalesRules.Relationship(SalesTechnique.Manipulate,true)==5&&CustomerSalesRules.Relationship(SalesTechnique.Manipulate,false)==-10,"manipulation relationship");Check(CustomerSalesRules.Social(SalesTechnique.Manipulate,true)==8&&CustomerSalesRules.Social(SalesTechnique.Manipulate,false)==0,"manipulation social");Equal(CustomerSalesRules.Loyalty(SalesTechnique.Manipulate,true),-300,"successful manipulation still sacrifices loyalty");Equal(CustomerSalesRules.Loyalty(SalesTechnique.Manipulate,false),-150,"rejected manipulation penalty");
  Equal(CustomerLoyaltyRules.Environment(-10,false),0,"native integer division truncates toward zero");Equal(CustomerLoyaltyRules.Environment(-44,true),0,"negative environment lockout");Equal(CustomerLoyaltyRules.Environment(44,true),4,"positive environment bypasses lockout");Equal(CustomerLoyaltyRules.Decay(true),0,"decay blocked after loyalty change");Equal(CustomerLoyaltyRules.Decay(false),-2,"original decay step");
  System.Collections.Generic.List<CustomerQueueCandidate> tills=new System.Collections.Generic.List<CustomerQueueCandidate>{new CustomerQueueCandidate{Id=1,Staffed=false,Waiting=0},new CustomerQueueCandidate{Id=2,Staffed=true,Waiting=3},new CustomerQueueCandidate{Id=3,Staffed=true,Waiting=2}};
  System.Collections.Generic.List<CustomerQueueCandidate> near=new System.Collections.Generic.List<CustomerQueueCandidate>{new CustomerQueueCandidate{Id=1,Staffed=true,Waiting=0,Distance=15},new CustomerQueueCandidate{Id=2,Staffed=true,Waiting=0,Distance=2},new CustomerQueueCandidate{Id=3,Staffed=true,Waiting=1,Distance=1},new CustomerQueueCandidate{Id=4,Staffed=false,Waiting=0,Distance=0}};
  Equal(CustomerQueueRules.Select(near,0,0,0,0),2,"free and near");Equal(CustomerQueueRules.Select(near,4,0,0,0),2,"leave an unattended till");Equal(CustomerQueueRules.Select(near,0,2,9,0),3,"skip the till that cannot be reached; one ahead beats a long walk");Equal(CustomerQueueRules.Select(near,0,0,0,0,4),4,"the clicked till wins");Equal(CustomerQueueRules.Select(near,0,4,9,0,4),2,"clicked till unreachable");
  foreach(int[] row in new int[][]{new int[]{0,1},new int[]{1,1},new int[]{2,1},new int[]{3,2}})Equal(CustomerQueueRules.Select(new System.Collections.Generic.List<CustomerQueueCandidate>{new CustomerQueueCandidate{Id=1,Staffed=true,Waiting=row[0],Distance=2},new CustomerQueueCandidate{Id=2,Staffed=true,Waiting=0,Distance=20}},0,0,0,0),row[1],"walking plus waiting with "+row[0]+" ahead");
  Equal(CustomerQueueRules.Select(tills,0,0,0,0),3,"prefer shortest attended line over empty unattended till");Equal(CustomerQueueRules.Select(tills,2,0,0,0),2,"retain FIFO position when cashier is present");Equal(CustomerQueueRules.Select(tills,1,0,0,0),3,"move from unattended till to a staffed line");Equal(CustomerQueueRules.Select(tills,3,3,10,9),2,"avoid temporarily inaccessible till");Equal(CustomerQueueRules.Select(tills,3,3,10,10),3,"failed till becomes eligible when timer expires");tills.Clear();tills.Add(new CustomerQueueCandidate{Id=3});Equal(CustomerQueueRules.Select(tills,3,3,10,9),0,"no forced route into only blocked checkout");
  Console.WriteLine(checks+" customer assertions passed (original Lua bytecode oracle plus BHAV boundaries; no game simulation)");
 }
}
