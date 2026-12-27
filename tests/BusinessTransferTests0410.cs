// Runs the production BusinessTransfer and BusinessSuccession classes with simulator doubles.
using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.Gameplay.RealEstate;using Sims3.UI;
class BusinessTransferTests0410{
 static int checks;static void Check(bool yes,string why){if(!yes)throw new Exception(why);checks++;}
 static Sim New(Household h,ulong id){Sim s=new Sim{Household=h,LotHome=h.LotHome};s.SimDescription=new SimDescription{SimDescriptionId=id,Household=h,CreatedSim=s,FullName="Sim"+id};SimDescription.All[id]=s.SimDescription;h.SimDescriptions.Add(s.SimDescription);return s;}
 static Household House(ulong id){Household h=new Household{HouseholdId=id,LotHome=new Lot{LotId=100+id}};Household.All[id]=h;return h;}
 static Household mine,theirs;static Sim giver,receiver,relative;static Lot shop;static BusinessData b;
 static void Reset(){SimDescription.All.Clear();Household.All.Clear();Registry.Data.Businesses.Clear();Bootstrap.Notices=0;Bootstrap.Ready=true;TwoButtonDialog.Answer=true;TwoButtonDialog.Calls=0;TwoButtonDialog.During=null;BusinessUI.Picked=null;BusinessUI.Picks=0;BusinessManagers.Assigned=false;OriginalBusinessSocial.Works=true;OriginalBusinessSocial.During=null;OriginalBusinessSocial.Scenes.Clear();
  mine=House(1);theirs=House(2);giver=New(mine,11);receiver=New(theirs,21);relative=New(theirs,22);shop=new Lot{LotId=7,IsCommunityLot=true};LotManager.Lots[7]=shop;mine.RealEstateManager.Deeds[shop]=new PropertyData.Venue{IsFullOwner=true,CurrentCollectibleFunds=30};
  b=new BusinessData{LotId=7,Name="Shop",OwnerSimId=11,OwnerHouseholdId=1,Open=true,StaffOnDuty=true};b.Employees.Add(new StaffData{SimId=22});b.Employees.Add(new StaffData{SimId=99});SimDescription.All[99]=new SimDescription{SimDescriptionId=99,Household=House(3)};Registry.Data.Businesses.Add(b);giver.LotCurrent=receiver.LotCurrent=shop;}
 static bool Go(){return new BusinessTransfer{Actor=giver,Target=receiver}.Execute();}
 static void Untouched(string why){Check(b.OwnerSimId==11&&b.OwnerHouseholdId==1&&mine.RealEstateManager.Deeds.ContainsKey(shop)&&!theirs.RealEstateManager.Deeds.ContainsKey(shop)&&b.Open&&Bootstrap.Notices==0,why);}
 public static int Main(){
  try{
   Reset();Check(Go(),"transfers");Check(b.OwnerSimId==21&&b.OwnerHouseholdId==2,"new owner");Check(!mine.RealEstateManager.Deeds.ContainsKey(shop)&&theirs.RealEstateManager.Deeds.ContainsKey(shop),"deed moved");Check(theirs.RealEstateManager.Deeds[shop].CurrentCollectibleFunds==30,"funds kept");
   Check(b.Employees[0].Quit&&!b.Employees[1].Quit,"only relatives of the new owner leave the staff");Check(!b.Open&&!b.StaffOnDuty,"closed without a manager");Check(Bootstrap.Notices==1&&TwoButtonDialog.Calls==1&&BusinessUI.Picks==0,"one question, one notice");
   Check(OriginalBusinessSocial.Scenes[0]=="TransferAsk|TransferYes"||OriginalBusinessSocial.Scenes[0]=="TransferAsk|TransferGlad","original scene");Check(!BusinessTransfer.Transferable(giver,b)&&BusinessTransfer.Transferable(receiver,b),"only the new owner may give it now");
   Reset();BusinessManagers.Assigned=true;Check(Go()&&b.Open&&b.StaffOnDuty&&b.OwnerSimId==21,"a manager keeps it running");
   Reset();TwoButtonDialog.Answer=false;Check(!Go()&&OriginalBusinessSocial.Scenes.Count==0,"refused");Untouched("no after refusing");
   Reset();OriginalBusinessSocial.Works=false;Check(!Go(),"scene cancelled");Untouched("cancelled scene");
   Reset();TwoButtonDialog.During=delegate{mine.RealEstateManager.Deeds.Clear();};Check(!Go()&&b.OwnerSimId==11&&OriginalBusinessSocial.Scenes.Count==0,"lot sold while asking");
   Reset();OriginalBusinessSocial.During=delegate{Bootstrap.Generation++;};Check(!Go(),"another save loaded");Untouched("generation");
   Reset();OriginalBusinessSocial.During=delegate{receiver.HasBeenDestroyed=true;};Check(!Go(),"receiver gone");Untouched("receiver gone");
   Reset();b.LotId=mine.LotHome.LotId;LotManager.Lots[b.LotId]=mine.LotHome;Check(!BusinessTransfer.Transferable(giver,b)&&!Go(),"never the family home");
   Reset();b.PublicCommunity=true;Check(!BusinessTransfer.Transferable(giver,b),"public shop");
   Reset();mine.RealEstateManager.Deeds[shop].IsFullOwner=false;Check(!BusinessTransfer.Transferable(giver,b),"partner only");
   Reset();receiver.Household=mine;Check(!BusinessTransfer.Eligible(giver,receiver),"same household has its own option");
   Reset();theirs.LotHome=null;Check(!BusinessTransfer.Eligible(giver,receiver),"homeless or service Sim");
   Reset();receiver.SimDescription.YoungAdultOrAbove=false;Check(!BusinessTransfer.Eligible(giver,receiver),"teenager cannot own a community lot");
   Reset();giver.SimDescription.YoungAdultOrAbove=false;Check(!BusinessTransfer.Eligible(giver,receiver),"teenager cannot give");
   Reset();receiver.SimDescription.IsHuman=false;Check(!BusinessTransfer.Eligible(giver,receiver),"pet");
   Reset();Check(!BusinessTransfer.Eligible(giver,giver),"self");receiver.LotCurrent=null;Check(!BusinessTransfer.Eligible(giver,receiver),"another lot");
   Reset();Lot second=new Lot{LotId=8,IsCommunityLot=true};LotManager.Lots[8]=second;mine.RealEstateManager.Deeds[second]=new PropertyData.PrivateLot{IsFullOwner=true};BusinessData other=new BusinessData{LotId=8,Name="Two",OwnerSimId=11,OwnerHouseholdId=1};Registry.Data.Businesses.Add(other);
   Check(!Go()&&BusinessUI.Picks==1&&TwoButtonDialog.Calls==0,"nothing chosen");Untouched("nothing chosen");BusinessUI.Picked=other;Check(Go()&&other.OwnerSimId==21&&b.OwnerSimId==11,"the chosen one, on a private lot");
   Console.WriteLine("Ownership transfer PASS; checks="+checks+"; native_game_executed=false");return 0;
  }catch(Exception ex){Console.WriteLine("FAIL "+ex);return 1;}
 }
}
namespace Sims3.SimIFace{public class PersistableAttribute:Attribute{public PersistableAttribute(bool x){}}public class DoesntRequireTuningAttribute:Attribute{}public delegate string GreyedOutTooltipCallback();public static class RandomUtil{static int n;public static int GetInt(int a,int b){return n++%(b-a+1)+a;}}}
namespace Sims3.UI{public class ObjectPicker{public class RowInfo{public object Item;}}public static class TwoButtonDialog{public static bool Answer;public static int Calls;public static Action During;public static bool Show(string a,string b,string c){Calls++;if(During!=null)During();return Answer;}}}
namespace Sims3.Gameplay{public static class GameStates{public static bool IsOnVacation,IsTravelling;}}
namespace Sims3.Gameplay.Autonomy{}
namespace Sims3.Gameplay.Interactions{public class InteractionDefinition{}public class InteractionInstance{public void Init(ref InteractionInstanceParameters p){}}public struct InteractionInstanceParameters{}public class InteractionObjectPair{}}
namespace Sims3.Gameplay.Core{public class Lot{public ulong LotId;public bool IsCommunityLot;}public static class LotManager{public static Dictionary<ulong,Lot> Lots=new Dictionary<ulong,Lot>();}}
namespace Sims3.Gameplay.RealEstate{
 public class PropertyData{public bool IsFullOwner;public int CurrentCollectibleFunds;public string PropertyType="x";public class Venue:PropertyData{}public class PrivateLot:PropertyData{}}
 public class RealEstateManager{public Dictionary<Lot,PropertyData> Deeds=new Dictionary<Lot,PropertyData>();public PropertyData FindProperty(Lot l){PropertyData p;return Deeds.TryGetValue(l,out p)?p:null;}public object GivePrivateLot(Lot l){return Deeds[l]=new PropertyData.PrivateLot{IsFullOwner=true};}public object PurchaseVenue(Lot l,bool free){if(!free)throw new Exception("paid");return Deeds[l]=new PropertyData.Venue{IsFullOwner=true};}public void RemoveFromProperties(PropertyData p){foreach(Lot l in new List<Lot>(Deeds.Keys))if(Deeds[l]==p)Deeds.Remove(l);}}
}
namespace Sims3.Gameplay.Actors{public class Sim{public static Sim ActiveActor;public bool HasBeenDestroyed,IsSelectable;public Household Household;public Lot LotHome,LotCurrent;public SimDescription SimDescription;public string FullName{get{return SimDescription.FullName;}}}}
namespace Sims3.Gameplay.Socializing{public class MiniSim{public ulong SimDescriptionId;}public class Genealogy{public MiniSim IMiniSimDescription;public Genealogy Spouse;public List<Genealogy> Children,Parents;}
 public class SocialInteractionA:Sims3.Gameplay.Interactions.InteractionInstance{public Sim Actor,Target;public class Definition:Sims3.Gameplay.Interactions.InteractionDefinition{public Definition(string a,string[] b,object c,bool d){}protected virtual string GetInteractionName(Sim a,Sim t,Sims3.Gameplay.Interactions.InteractionObjectPair p){return "";}protected virtual Sims3.Gameplay.Interactions.InteractionInstance CreateInstance(ref Sims3.Gameplay.Interactions.InteractionInstanceParameters p){return null;}protected virtual bool Test(Sim a,Sim t,bool auto,ref Sims3.SimIFace.GreyedOutTooltipCallback tip){return false;}}protected virtual bool Run(){return false;}public bool Execute(){return Run();}}}
namespace Sims3.Gameplay.CAS{public class Household{public static Dictionary<ulong,Household> All=new Dictionary<ulong,Household>();public ulong HouseholdId;public Lot LotHome;public RealEstateManager RealEstateManager=new RealEstateManager();public List<SimDescription> SimDescriptions=new List<SimDescription>();}
 public class SimDescription{public static Dictionary<ulong,SimDescription> All=new Dictionary<ulong,SimDescription>();public static SimDescription Find(ulong id){SimDescription d;return All.TryGetValue(id,out d)?d:null;}public ulong SimDescriptionId;public string FullName;public bool IsDead,IsMarried,IsHuman=true,YoungAdultOrAbove=true;public int Age;public Household Household;public SimDescription Partner;public Sim CreatedSim;public Sims3.Gameplay.Socializing.Genealogy Genealogy;}}
namespace Elanvr.OpenForBusiness{
 public class StaffData{public ulong SimId;public bool Quit;}
 public class BusinessData{public ulong LotId,OwnerSimId,OwnerHouseholdId;public string Name;public bool PublicCommunity,Open,StaffOnDuty;public List<StaffData> Employees=new List<StaffData>();}
 public class Data{public List<BusinessData> Businesses=new List<BusinessData>();}
 public static class Registry{public static Data Data=new Data();public static Lot Lot(BusinessData b){Lot l;return b!=null&&LotManager.Lots.TryGetValue(b.LotId,out l)?l:null;}public static Household Household(BusinessData b){Household h;return Sims3.Gameplay.CAS.Household.All.TryGetValue(b.OwnerHouseholdId,out h)?h:null;}}
 public static class BusinessUI{public static object Picked;public static int Picks;public static bool Valid(Sim a,BusinessData b){return a.Household.HouseholdId==b.OwnerHouseholdId;}public static string LotName(Lot l){return "lot";}public static ObjectPicker.RowInfo Row(object o,string a,string b){return new ObjectPicker.RowInfo{Item=o};}public static object Pick(string t,List<ObjectPicker.RowInfo> rows){Picks++;return Picked;}}
 public static class BusinessManagers{public static bool Assigned;public static bool HasAssignedManager(BusinessData b){return Assigned;}}
 public static class Market{public static void SetOpen(BusinessData b,bool open){b.Open=open;}public static void DismissStaff(BusinessData b){b.StaffOnDuty=false;}public static void SendEmployeeHome(BusinessData b,StaffData e){}public static void Unregister(BusinessData b){}}
 public static class ModRemoval{public static bool InProgress;}
 public static class Bootstrap{public static bool Ready=true;public static int Generation,Notices;public static void Trace(string s){}public static void Notify(Sim s,string t,bool x){Notices++;}}
 public static class OFBLocalization{public static string Text(string s,params object[] a){return string.Format(s,a);}}
 public static class TownBusinessText{public const ulong Inherited=1,Ended=2;public static string Text(ulong k,params object[] a){return "";}}
 public abstract class OriginalBusinessSocial:Sims3.Gameplay.Socializing.SocialInteractionA{public static bool Works;public static Action During;public static List<string> Scenes=new List<string>();protected bool OriginalScene(string label){Scenes.Add(label);if(During!=null)During();return Works;}}
}
