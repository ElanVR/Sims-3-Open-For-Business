using System;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Objects.ElanvrBusiness;
class ClothingShoppingFlowTests{
 static int checks;static void Check(bool yes,string why){if(!yes)throw new Exception(why);checks++;}
 static int Main(){try{
  var npc=new Sim();var seller=new Sim{IsSelectable=true};var stock=new StockData();var visit=new VisitData{Sim=npc,SuggestedClothingStock=stock,SuggestedClothingCategory=0};Market.VisitData=visit;var social=new SuggestionProduction{Actor=seller,Target=npc,Stock=stock,Category=ClothingCategory.Everyday};
  NativeSocial.Result=false;Check(!social.Execute()&&CustomerAttention.Calls==0,"Cancelled native social cannot apply sales result");NativeSocial.Result=true;CustomerAttention.Accepted=false;Check(social.Execute()&&CustomerAttention.Calls==1&&!visit.HasClothingSuggestion&&npc.InteractionQueue.Count==0,"Rejected suggestion calls commerce resolution but does not queue purchase");
  CustomerAttention.Accepted=true;Check(social.Execute()&&visit.HasClothingSuggestion&&visit.SuggestedClothingCategory==0&&RetailConsideration.ContinuationCalls==1&&RetailConsideration.LastVisit==visit&&RetailConsideration.LastStock==stock&&RetailConsideration.LastOwner==social,"Accepted suggestion delegates independent browse to the consideration owner and retains category");Check(ClothingActions.SelectCalls==0,"Suggestion itself must not open catalog or select actual outfit");
  seller.Cancelled=true;Check(!social.Execute()&&RetailConsideration.ContinuationCalls==1,"User cancellation does not enqueue a replacement clothing decision");seller.Cancelled=false;
  ClothingOutfitLine chosen=new ClothingOutfitLine{Units=1};ClothingActions.Result=chosen;Sim.ActiveActor=seller;var parcel=new ClothingParcel();Check(ClothingShoppingFlow.SelectSuggested(visit,stock,parcel)&&!visit.HasClothingSuggestion&&!parcel.Fake&&chosen.Wear,"Independent purchase creates a real everyday NPC choice to wear after payment");Check(parcel.Quantity==1&&parcel.Outfits.Count==1,"Selected quantity enters normal basket token");
  visit.HasClothingSuggestion=true;visit.SuggestedClothingCategory=(int)ClothingCategory.Formal;chosen=new ClothingOutfitLine{Units=1};ClothingActions.Result=chosen;Check(ClothingShoppingFlow.SelectSuggested(visit,stock,new ClothingParcel())&&!chosen.Wear,"Suggested formalwear is acquired without changing NPC daily outfit");
  ClothingActions.Result=new ClothingOutfitLine{Units=3};Check(!ClothingShoppingFlow.SelectSuggested(visit,stock,new ClothingParcel())&&ClothingOutfits.Released==1,"Suggested quantity respects available stock and budget");
  Check(ClothingShoppingFlow.ShouldTry(visit,stock),"Original autonomous idle branch may continue through fitting room");visit.Pending=true;Check(!ClothingShoppingFlow.ShouldTry(visit,stock),"Cannot interrupt a pending payment or service");visit.Pending=false;Check(ClothingShoppingFlow.QueueTry(visit,stock)&&visit.ClothingTriedStock==stock&&npc.InteractionQueue.LastAutonomous,"Fitting continuation is marked autonomous and retains stock context");Check(!ClothingShoppingFlow.ShouldTry(visit,stock),"Same product cannot repeatedly divert customer into fitting room");
  Console.WriteLine("Production clothing suggestion/continuation PASS; checks="+checks+"; native_game_executed=false");return 0;
 }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
}
namespace Sims3.Gameplay{public class Boundary{}}
namespace Sims3.Gameplay.Core{public static class RandomUtil{public static int GetInt(int a,int b){return 0;}}}
namespace Sims3.Gameplay.Utilities{public class Boundary{}}
namespace Sims3.SimIFace{public class ResetException:Exception{}[Flags]public enum ExitReason{Canceled=1,InterruptionRequested=2}}
namespace Sims3.SimIFace.CAS{public class Boundary{}}
namespace Sims3.Gameplay.Autonomy{public enum InteractionPriorityLevel{UserDirected}public class InteractionPriority{public InteractionPriority(InteractionPriorityLevel l){}}}
namespace Sims3.Gameplay.Interactions{public class InteractionInstance{public bool Auto;}public class InteractionDefinition{public virtual InteractionInstance CreateInstance(object target,Sim actor,object priority,bool auto,bool cancel){return new InteractionInstance{Auto=auto};}}}
namespace Sims3.Gameplay.CAS{public class SimDescription{}}
namespace Sims3.Gameplay.Actors{public class Queue{public int Count;public bool LastAutonomous;public bool AddNext(Sims3.Gameplay.Interactions.InteractionInstance a){Count++;LastAutonomous=a.Auto;return true;}}public class Sim{public static Sim ActiveActor;public bool IsSelectable,Cancelled;public bool HasExitReason(Sims3.SimIFace.ExitReason reason){return Cancelled;}public string FullName="NPC";public Sims3.Gameplay.CAS.SimDescription SimDescription=new Sims3.Gameplay.CAS.SimDescription();public Queue InteractionQueue=new Queue();}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class ClothingRack{public int Quantity=2;}public class ClothingParcel{public bool Fake;public int Quantity;public System.Collections.Generic.List<ClothingOutfitLine> Outfits=new System.Collections.Generic.List<ClothingOutfitLine>();}}
namespace Elanvr.OpenForBusiness{
 public class NativeSocial{public static bool Result;protected virtual bool Run(){return Result;}protected bool OriginalScene(Func<string> choose,string follow){if(!Result)return false;return choose()!=null;}}
 public class StockData{public bool Pets;public bool Available=true;public object Display=new ClothingRack();}public class Receipt{}public class VisitData{public Receipt Receipt=new Receipt();public StockData Stock;public Sim Sim;public object Business,DiningParty;public bool Pending,HasClothingSuggestion;public int SuggestedClothingCategory;public ulong SimId=3;public StockData SuggestedClothingStock,ClothingTriedStock;}
 public class ClothingOutfitLine{public int Units;public bool Wear,CollectionOnly;}
 public static class ClothingSuggest{public static bool Customer(Sim a,Sim b,StockData s){return true;}}
 public static class Market{public static VisitData VisitData;public static VisitData Visit(Sim s,object b){return VisitData;}}
 public static class Registry{public static object ForStock(StockData s){return null;}}
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;public static void Trace(string s){}public static void Notify(Sim a,string s,bool e){}public static void Error(string s,Exception e){throw new Exception(s,e);}}
 public static class CustomerAttention{public static bool Accepted;public static int Calls;public static bool Decide(Sim a,Sim b,VisitData v,BusinessSocial.Mode mode){return Accepted;}public static bool Apply(Sim a,Sim b,VisitData v,BusinessSocial.Mode m,StockData s,object owner,bool decision){Calls++;return decision;}}
 // Collaborator spy: Run must request an independent consideration. The real
 // owner, queue and handoff are exercised by RetailConsiderationTests0301.
 public static class RetailConsideration{public static int ContinuationCalls;public static VisitData LastVisit;public static StockData LastStock;public static object LastOwner;public static bool HasDecision(VisitData v,object owner){return false;}public static bool Continue(VisitData v,StockData s,object owner,int bonus){ContinuationCalls++;LastVisit=v;LastStock=s;LastOwner=owner;return true;}public static void End(VisitData v,object owner){}}
 public class BusinessSocial{public enum Mode{Show}public static string SceneName(Mode mode,bool accepted){return accepted?"SalesShowAcceptAndShowPoint":"SalesShowReject";}}
 public class ClothingBrowse{public class Definition:Sims3.Gameplay.Interactions.InteractionDefinition{public Definition(StockData s){}}}
 public class ClothingTryOn{public class Definition:Sims3.Gameplay.Interactions.InteractionDefinition{public VisitData ResumeVisit;public StockData ResumeStock;}}
 public static class ClothingActions{public static int SelectCalls;public static ClothingOutfitLine Result;public static ClothingOutfitLine Select(Sim a,Sims3.Gameplay.CAS.SimDescription r,ClothingCategory c,bool p){SelectCalls++;return Result;}}
 public static class ClothingOutfits{public static int Released;public static void Release(ClothingOutfitLine l){Released++;}}
 public static class ClothingCollection{public static bool Enabled=false;}public static class ClothingCollectionDialog{public static ClothingOutfitLine ChooseSuggested(Sim a,Sims3.Gameplay.CAS.SimDescription r,ClothingCategory c){throw new Exception("Acquired UI covered separately");}}public static class ClothingCommunity{public static ClothingOutfitLine RandomSelection(Sim r,ClothingCategory c){return ClothingActions.Result;}}
 public static class ClothingRetail{public static object Booth(Sim a){return new object();}}
 public static class CustomerBehaviour{public static int OfferedPrice(VisitData v,StockData s){return 200;}public static int Budget(VisitData v){return 500;}}
 public enum ShoppingChoice{Idle}public static class CustomerRules{public static ShoppingChoice Choose(int n){return ShoppingChoice.Idle;}}
}
