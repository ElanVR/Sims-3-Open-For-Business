using System;using System.Collections.Generic;using Sims3.Gameplay.Core;using Sims3.Gameplay.Actors;using Sims3.UI;
namespace Sims3.UI{public class ObjectPicker{public class RowInfo{public object Item;public RowInfo(object item){Item=item;}}}public static class TwoButtonDialog{public static bool Answer=true;public static Action During;public static int Calls;public static string Text;public static bool Show(string a,string b,string c){Calls++;Text=a;if(During!=null)During();return Answer;}}}
namespace Sims3.Gameplay.Core{public class Lot{public bool IsCommunityLot;public string Name="Lot";public string Address="";}}
namespace Sims3.Gameplay.Actors{using Sims3.Gameplay.CAS;public class Sim{public bool HasBeenDestroyed;public Lot LotHome,LotCurrent;public SimDescription SimDescription=new SimDescription();}}
namespace Sims3.Gameplay.CAS{public class SimDescription{public string FullName="Owner";public bool YoungAdultOrAbove=true,TeenOrAbove=true,IsHuman=true;}}
namespace Elanvr.OpenForBusiness{
 public enum BusinessKind{Retail,Restaurant,Salon,TicketVenue}
 public class BusinessData{public ulong LotId,OwnerSimId;public bool Open,PublicCommunity;public BusinessKind Kind;public string Name;public int Staff=3,Funds=1000;public void Record(double t,string s,int n){}}
 public class VisitData{public bool Pending;public int BasketCount;}
 public class BusinessSession{public List<object> DiningParties=new List<object>();public List<VisitData> Customers=new List<VisitData>();public bool Exited;public void Exit(){Exited=true;}}
 public static class Bootstrap{public static bool Ready=true;public static int Generation;public static double Now;public static void Trace(string text){}public static void Notify(Sim s,string text,bool warn){}}
 public static class Registry{public static BusinessData Business;public static BusinessData At(object lot){return Business;}}
 public static class Market{
  public static List<Lot> Owned=new List<Lot>();public static bool OwnsLot(Sim a,Lot l){return a!=null&&l!=null&&(l==a.LotHome||Owned.Contains(l));}public static int Created,Prices,Closed,Opened,Bound;public static BusinessSession Active;
  public static BusinessData Create(Sim s,object lot,BusinessKind kind,string name){Created++;return Registry.Business=new BusinessData{Kind=kind,Name=name};}
  public static void SetPriceBand(BusinessData b,int p,bool all){Prices++;}
  public static bool SetOpen(BusinessData b,bool open){b.Open=open;if(open)Opened++;else Closed++;return true;}
  public static bool IsHomeBusiness(BusinessData b){return true;}public static void Unregister(BusinessData b){}
  public static BusinessSession Session(BusinessData b,bool create){return Active;}
  public static void BindLot(BusinessData b){Bound++;}
 }
 public static class SaleTool{public static int Stops;public static void Stop(){Stops++;}}
 public static class RestaurantMenu{public static int Init;public static void Initialize(BusinessData b){Init++;}}
 public static class BusinessHud{public static int Shown;public static void Show(Sim a,BusinessData b){Shown++;}}
 public static partial class BusinessUI{
  static readonly string[] KindNames={"Retail","Restaurant","Salon","Ticket"};public static object Choice;public static List<ObjectPicker.RowInfo> Offered;public static Action DuringPick;public static bool Authorized=true;
  public static ObjectPicker.RowInfo Row(object item,string name,string state){return new ObjectPicker.RowInfo(item);}
  public static object Pick(string title,List<ObjectPicker.RowInfo> rows){Offered=rows;if(DuringPick!=null)DuringPick();return Choice;}
  public static bool Valid(Sim a,BusinessData b){return Authorized&&Bootstrap.Ready&&b!=null&&Registry.Business==b;}
  public static void CheckInBusiness(Sim actor){}
  static void Hire(Sim s,BusinessData b){}
 }
 public static class RestaurantRegistrationTests{
  static int Checks;static void Check(bool value,string name){if(!value)throw new Exception(name);Checks++;}
  static Sim Reset(){TwoButtonDialog.Answer=true;TwoButtonDialog.During=null;Market.Owned.Clear();TwoButtonDialog.Calls=0;Registry.Business=null;Market.Created=Market.Prices=Market.Opened=Market.Closed=Market.Bound=0;Market.Active=null;BusinessUI.Choice=null;BusinessUI.DuringPick=null;BusinessUI.Authorized=true;Bootstrap.Ready=true;BusinessHud.Shown=RestaurantMenu.Init=SaleTool.Stops=0;Lot lot=new Lot();return new Sim{LotHome=lot,LotCurrent=lot};}
  public static void Main(){
   Sim actor=Reset();TwoButtonDialog.Answer=false;BusinessUI.PhoneAction(actor,0);Check(Market.Created==0&&Market.Opened==0&&TwoButtonDialog.Calls==1,"cancel home confirmation leaves no business");actor=Reset();TwoButtonDialog.During=delegate{Bootstrap.Generation++;};BusinessUI.PhoneAction(actor,0);Check(Market.Created==0,"world changes during confirmation prevent creation");actor=Reset();BusinessUI.PhoneAction(actor,0);Check(Market.Created==1&&Market.Opened==1&&BusinessHud.Shown==1,"Home business registers directly without choosing a type");Check(BusinessUI.Offered==null&&Market.Prices==1,"No exclusive-kind picker; merchandise price initialized");
   foreach(BusinessKind kind in Enum.GetValues(typeof(BusinessKind))){actor=Reset();BusinessData saved=Registry.Business=new BusinessData{Kind=kind,Name="Saved mixed shop"};Market.Active=new BusinessSession();BusinessUI.PhoneAction(actor,0);Check(Registry.Business==saved&&saved.Kind==kind&&Market.Created==0,"Existing business identity and legacy metadata retained "+kind);Check(Market.Closed==0&&!Market.Active.Exited,"Existing session never closed or converted "+kind);}
   actor=Reset();actor.LotCurrent=new Lot();BusinessUI.PhoneAction(actor,0);Check(Market.Created==0,"Cannot register on a lot the household does not own");
   actor=Reset();actor.LotCurrent=new Lot();Market.Owned.Add(actor.LotCurrent);BusinessUI.PhoneAction(actor,0);Check(Market.Created==1&&Market.Opened==1,"Registers on another lot the household owns (0.38.19)");
   actor=Reset();Lot other=new Lot();Market.Owned.Add(other);BusinessUI.PhoneAction(actor,0,other);Check(Market.Created==0,"A device on another lot cannot register it while the Sim is elsewhere");
   actor=Reset();Lot community=new Lot();Market.Owned.Add(community);Check(BusinessUI.CanCreate(actor,community)&&BusinessUI.CanCreate(actor,actor.LotHome),"adult owns anywhere");
   actor.SimDescription.YoungAdultOrAbove=false;Check(BusinessUI.CanCreate(actor,actor.LotHome)&&!BusinessUI.CanCreate(actor,community),"teen only at home");BusinessUI.PhoneAction(actor,0);Check(Market.Created==1,"teen opens the home business");
   actor.SimDescription.TeenOrAbove=false;Check(!BusinessUI.CanCreate(actor,actor.LotHome),"children cannot");actor.SimDescription.TeenOrAbove=true;actor.SimDescription.IsHuman=false;Check(!BusinessUI.CanCreate(actor,actor.LotHome),"pets cannot");
   actor=Reset();actor.LotHome=null;BusinessUI.PhoneAction(actor,0);Check(Market.Created==0,"Cannot register absent home");
   actor=Reset();Bootstrap.Ready=false;BusinessUI.PhoneAction(actor,0);Check(Market.Created==0,"World teardown cannot register");
   Console.WriteLine("Restaurant registration: "+Checks+" checks PASS (production methods, UI doubles)");
  }
 }
}
