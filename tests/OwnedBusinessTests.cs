using System;using System.Collections.Generic;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Core;using Sims3.Gameplay.CAS;using Elanvr.OpenForBusiness;
namespace Sims3.Gameplay.Actors{public class Sim{public bool HasBeenDestroyed;public SimDescription SimDescription=new SimDescription();public Household Household=new Household();public Lot LotCurrent,LotHome;}}
namespace Sims3.Gameplay.CAS{public class SimDescription{public bool YoungAdultOrAbove=true;public string FullName="Owner";}public class Household{public Sims3.Gameplay.RealEstate.RealEstateManager RealEstateManager=new Sims3.Gameplay.RealEstate.RealEstateManager();}}
namespace Sims3.Gameplay.Core{public class Lot{public bool IsCommunityLot;public string Name="Lot";}public static class LotManager{public static List<Lot> AllLots=new List<Lot>();}}
namespace Sims3.Gameplay.RealEstate{public class PropertyData{public bool IsFullOwner;public int World;}public class RealEstateManager{public Dictionary<Lot,PropertyData> Owned=new Dictionary<Lot,PropertyData>();public PropertyData FindProperty(Lot l){return Owned.ContainsKey(l)?Owned[l]:null;}}}
namespace Sims3.Gameplay.Utilities{public static class GameUtils{public static int GetCurrentWorld(){return 0;}}}
namespace Sims3.SimIFace{public static class StringTable{public static string GetLocalizedString(ulong key){return null;}}}
namespace Sims3.UI{
 public class ObjectPicker{public class RowInfo{public object Item;public string Name;}}
 public static class TwoButtonDialog{public static bool Answer=true;public static Action During;public static int Calls;public static string Text;public static bool Show(string text,string yes,string no){Text=text;Calls++;if(During!=null)During();return Answer;}}
 public static class SimpleMessageDialog{public static int Calls;public static void Show(string title,string text){Calls++;}}
}
namespace Elanvr.OpenForBusiness{
 public enum BusinessKind{Retail}
 public class BusinessData{public ulong LotId,OwnerSimId;public Lot Lot;public bool PublicCommunity,Open;}
 public static class Bootstrap{public static bool Ready=true;public static int Generation;public static void Trace(string s){}}
 public static class Registry{public static List<BusinessData> Businesses=new List<BusinessData>();public static BusinessData At(Lot lot){return Businesses.Find(delegate(BusinessData b){return b.Lot==lot;});}}
 public static class BusinessManagers{public static bool OwnerPresent(BusinessData b){return BusinessUI.Actor.LotCurrent==b.Lot;}}
 public static class BusinessHud{public static void Show(Sim a,BusinessData b){BusinessUI.Managed=b;}}
 public static partial class Market{public static int Created,Opened;public static BusinessData Create(Sim a,Lot l,BusinessKind k,string n){Created++;BusinessData old=Registry.At(l);if(old!=null)Registry.Businesses.Remove(old);BusinessData b=new BusinessData{Lot=l};Registry.Businesses.Add(b);return b;}public static void SetPriceBand(BusinessData b,int p,bool all){}public static bool SetOpen(BusinessData b,bool open){b.Open=open;if(open)Opened++;return true;}}
 public static partial class BusinessUI{
  public static Sim Actor;public static Lot Choice;public static Action DuringPick;public static BusinessData Managed;public static List<Sims3.UI.ObjectPicker.RowInfo> Offered;
  public static Sims3.UI.ObjectPicker.RowInfo Row(object item,string name,string state){return new Sims3.UI.ObjectPicker.RowInfo{Item=item,Name=name};}public static object Pick(string title,List<Sims3.UI.ObjectPicker.RowInfo> rows){Offered=rows;if(DuringPick!=null)DuringPick();return Choice;}private static void OpenManagement(Sim actor,BusinessData b){Managed=b;}
 }
}
class OwnedBusinessTests{
 static int Checks;static Sim Actor;static Lot Home,Owned,Other,Partner,Foreign;
 static void Check(bool b,string why){if(!b)throw new Exception(why);Checks++;}
 static void Reset(){Home=new Lot{Name="Home"};Owned=new Lot{Name="Owned",IsCommunityLot=true};Other=new Lot{Name="Unowned",IsCommunityLot=true};Partner=new Lot{Name="Part-owned",IsCommunityLot=true};Foreign=new Lot{Name="Foreign world",IsCommunityLot=true};LotManager.AllLots=new List<Lot>{Home,Owned,Other,Partner,Foreign};Actor=BusinessUI.Actor=new Sim{LotHome=Home,LotCurrent=Home};Actor.Household.RealEstateManager.Owned[Owned]=new Sims3.Gameplay.RealEstate.PropertyData{IsFullOwner=true};Actor.Household.RealEstateManager.Owned[Partner]=new Sims3.Gameplay.RealEstate.PropertyData{IsFullOwner=false};Actor.Household.RealEstateManager.Owned[Foreign]=new Sims3.Gameplay.RealEstate.PropertyData{IsFullOwner=true,World=1};Registry.Businesses.Clear();Market.Created=Market.Opened=Sims3.UI.TwoButtonDialog.Calls=0;BusinessUI.Choice=Owned;BusinessUI.DuringPick=null;BusinessUI.Managed=null;Bootstrap.Ready=true;Sims3.UI.TwoButtonDialog.Answer=true;Sims3.UI.TwoButtonDialog.During=null;}
 static void Main(){
  Reset();Check(BusinessUI.OpenOwnedCommunity(Actor),"owned community registration succeeds remotely");Check(BusinessUI.Offered.Count==1&&BusinessUI.Offered[0].Item==Owned,"picker excludes home, unowned, partial ownership and other world");Check(Market.Created==1&&Market.Opened==0&&BusinessUI.Managed.Lot==Owned,"remote registration never immediately closes an empty owner-dependent shop");Check(Sims3.UI.TwoButtonDialog.Text.Contains("Owned"),"community confirmation identifies exact lot");
  Reset();Sims3.UI.TwoButtonDialog.Answer=false;Check(!BusinessUI.OpenOwnedCommunity(Actor)&&Market.Created==0,"cancel confirmation creates nothing");
  Reset();BusinessUI.Choice=null;Check(!BusinessUI.OpenOwnedCommunity(Actor)&&Sims3.UI.TwoButtonDialog.Calls==0,"cancel selection creates nothing and no confirmation");
  Reset();BusinessUI.DuringPick=delegate{Actor.Household.RealEstateManager.Owned.Clear();};Check(!BusinessUI.OpenOwnedCommunity(Actor)&&Market.Created==0,"ownership rechecked after picker");
  Reset();Sims3.UI.TwoButtonDialog.During=delegate{Actor.Household.RealEstateManager.Owned.Clear();};Check(!BusinessUI.OpenOwnedCommunity(Actor)&&Market.Created==0,"ownership rechecked after confirmation");
  Reset();Sims3.UI.TwoButtonDialog.During=delegate{Registry.Businesses.Add(new BusinessData{Lot=Owned});};Check(!BusinessUI.OpenOwnedCommunity(Actor)&&Market.Created==0,"concurrent registration cannot be replaced");
  Reset();Sims3.UI.TwoButtonDialog.During=delegate{Bootstrap.Generation++;};Check(!BusinessUI.OpenOwnedCommunity(Actor)&&Market.Created==0,"world change during modal cancels commit");
  Reset();Actor.LotCurrent=Owned;Check(BusinessUI.OpenOwnedCommunity(Actor)&&Market.Opened==1,"physically present owner opens registered lot");
  Reset();Registry.Businesses.Add(new BusinessData{Lot=Owned,PublicCommunity=true});Check(BusinessUI.OpenOwnedCommunity(Actor)&&Market.Created==1,"new full owner can take over former public service business");
  Reset();Check(BusinessUI.ConfirmCreation(Actor,Home)&&Sims3.UI.TwoButtonDialog.Text.Contains("Owner")&&Sims3.UI.TwoButtonDialog.Text.Contains("computadora"),"home confirmation names owner and explains computer path");Sims3.UI.TwoButtonDialog.Answer=false;Check(!BusinessUI.StartBusiness(Actor,Home)&&Market.Created==0,"ticket and phone shared creation respects cancel");
  Reset();Actor.Household.RealEstateManager.Owned.Clear();Check(!BusinessUI.OpenOwnedCommunity(Actor)&&Market.Created==0,"empty ownership offers no purchases or charges");
  Reset();Actor.SimDescription.YoungAdultOrAbove=false;Check(!BusinessUI.CanCreate(Actor,Owned),"underage actors cannot register");
  Console.WriteLine("Owned community opening: "+Checks+" checks; modal/property boundaries doubled");
 }
}
