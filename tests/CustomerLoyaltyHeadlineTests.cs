using System;using System.Collections;using System.Reflection;
using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.UI;
class CustomerLoyaltyHeadlineTests
{
 static int checks;
 static void Check(bool value,string message){if(!value)throw new Exception(message);checks++;}
 static IDictionary Active{get{return (IDictionary)typeof(CustomerLoyaltyHeadlines).GetField("Active",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);}}
 static IList Pending{get{return (IList)typeof(CustomerLoyaltyHeadlines).GetField("Pending",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);}}
 static object Value(object o,string field){return o.GetType().GetField(field).GetValue(o);}
 static void Set(object o,string field,object value){o.GetType().GetField(field).SetValue(o,value);}
 static WindowBase Root(ulong id){return (WindowBase)Value(Active[id],"Root");}
 static string Art(ulong id){return ((ImageDrawable)((Window)Root(id).GetChildByID(0xd0fb611f,true)).Drawable).Image.Key.Name;}
 static void Expire(ulong id){Set(Active[id],"Started",DateTime.UtcNow.AddSeconds(-5));UIManager.Main.Pulse();}
 static void Main()
 {
  foreach(int n in new[]{0,1,9,10,49,50,51,1000})foreach(int sign in new[]{-1,1}){
   int want=n<10?0:sign*(n>=50?2:1);Check(CustomerLoyaltyFeedback.Kind(0,n*sign)==want,"Original 10/50 boundaries in both directions");
  }
  Check(CustomerLoyaltyFeedback.Kind(int.MinValue,int.MaxValue)==2&&CustomerLoyaltyFeedback.Kind(int.MaxValue,int.MinValue)==-2,"No signed magnitude overflow");
  Bootstrap.Ready=true;new Sim(101);new Sim(102);CustomerLoyaltyHeadlines.Start();CustomerLoyaltyHeadlines.Start();Check(UIManager.Main.TickCount==1,"Idempotent startup");
  CustomerData c=new CustomerData{SimId=101};c.Change(9);UIManager.Main.Pulse();Check(Active.Count==0,"Original small passive changes do not spam heads");
  c.Change(10);Check(Active.Count==0&&Pending.Count==1,"Gameplay event only queues presentation");UIManager.Main.Pulse();Check(Art(101).EndsWith("customerloyaltysingleplus"),"Original single positive artwork");
  Check(Root(101).IgnoreMouse&&Root(101).GetChildByID(0xd0fb611f,true).IgnoreMouse,"Both controls ignore clicks");
  Check(Root(101).Area.BottomRight.x<=164,"Loyalty headline is left of existing centered badge");
  Check(Root(101).GetChildByID(0xd0fb611f,true).ShadeColor.Value==0xffffffff,"No inherited blue tint");
  WindowBase old=Root(101);c.Change(50);c.Change(10);Check(Pending.Count==1,"Consecutive queued gains coalesce");Expire(101);Check(old.Disposed&&Art(101).EndsWith("customerloyaltydoubleplus"),"Previous controls disposed and queued double gain displayed");
  c.Change(-10);c.Change(10);Check(Pending.Count==2,"Opposite signs are preserved");Expire(101);Check(Art(101).EndsWith("customerloyaltysingleminus"),"Original single minus");Expire(101);Check(Art(101).EndsWith("customerloyaltysingleplus"),"Subsequent gain follows loss");Expire(101);
  c.Change(-50);UIManager.Main.Pulse();Check(Art(101).EndsWith("customerloyaltydoubleminus"),"Original double minus");
  Sims3.Gameplay.GameStates.IsLiveState=false;UIManager.Main.Pulse();Check(!Root(101).Visible,"Build/Buy hides feedback");Sims3.Gameplay.GameStates.IsLiveState=true;
  UIManager.Modal=true;UIManager.Main.Pulse();Check(!Root(101).Visible,"No feedback over modal dialogs");UIManager.Modal=false;
  UIManager.Scene.MapViewModeEnabled=true;UIManager.Main.Pulse();Check(!Root(101).Visible,"Map hides projected feedback");UIManager.Scene.MapViewModeEnabled=false;UIManager.Main.Pulse();Check(Root(101).Visible,"Live scene restores transient display");
  WindowBase root=Root(101);Bootstrap.Generation++;UIManager.Main.Pulse();Check(Active.Count==0&&root.Disposed,"World generation change discards controls");
  int events=0;CustomerData.LoyaltyChange observer=delegate(ulong id,int before,int after){events++;throw new Exception("broken observer");};CustomerData.LoyaltyChanged+=observer;
  CustomerData b=new CustomerData{SimId=102,Loyalty=990};b.Change(100);UIManager.Main.Pulse();Check(b.Loyalty==1000&&Art(102).EndsWith("customerloyaltysingleplus")&&events==1,"Clamped committed delta selects actual gain despite broken observer");Expire(102);
  b.Change(int.MaxValue);Check(events==1&&Pending.Count==0,"Saturated changes create no event");b.ChangeAt(-2000,42);Check(b.Loyalty==-1000&&b.LoyaltyLockUntil==102,"Feedback cannot alter ChangeAt arithmetic/lockout");UIManager.Main.Pulse();Check(Art(102).EndsWith("customerloyaltydoubleminus"),"ChangeAt also goes through shared hook");CustomerData.LoyaltyChanged-=observer;
  for(ulong id=1000;id<1200;id++)new CustomerData{SimId=id}.Change(10);Check(Pending.Count<=128,"Bounded waiting queue");
  foreach(object h in Pending)Set(h,"Queued",DateTime.UtcNow.AddSeconds(-9));UIManager.Main.Pulse();Check(Pending.Count==0,"Old waiting feedback expires rather than appearing much later");
  CustomerLoyaltyHeadlines.Stop();CustomerLoyaltyHeadlines.Stop();Check(UIManager.Main.TickCount==0&&Active.Count==0&&Pending.Count==0,"Stop removes ticks, controls, and queue without a yield");c.Change(50);Check(Pending.Count==0,"Unsubscribed after world quit or mod removal");
  CustomerLoyaltyHeadlines.Start();c.Change(10);UIManager.Main.Pulse();Check(Active.Count==1,"Next world can attach again once");CustomerLoyaltyHeadlines.Stop();
  Console.WriteLine(checks+" production loyalty headline assertions PASS; native widgets/projection are test doubles");
 }
}
