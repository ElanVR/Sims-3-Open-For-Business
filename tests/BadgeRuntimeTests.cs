// Production badge clocks, passive diagnostic state and UI lifecycle with explicit native boundaries.
// These tests cannot validate rendering, native widget creation or Sim animations.
using System;using System.Collections.Generic;using System.Reflection;
using Sims3.Gameplay.Utilities;
using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Interactions;using Sims3.SimIFace;using Sims3.UI;
class BadgeRuntimeTests
{
 static int checks;static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
 static void Frame(){System.Threading.Thread.Sleep(160);UIManager.Main.Pulse();}
 static void Main()
 {
  Bootstrap.Ready=true;Sim sim=new Sim(11);Sim.ActiveActor=sim;Sims3.Gameplay.Queries.Sims.Add(sim);Responder.Instance.HudModel.Description=sim.SimDescription;
  WindowBase panel=new Sims3.UI.Hud.SkillsPanel(),container=new Window();panel.Add(container);UIManager.Main.Add(panel);
  Sims3.UI.ScrollWindow skills=new Sims3.UI.ScrollWindow();skills.ID=0x2fa51a02;skills.Area=new Rect(8,5,228,125);container.Add(skills);
  skills.Add(new Window{ID=0x2fa51a04});
  WindowBase border=new Window();border.ID=0x2fa51a07;container.Add(border);
  var background=new Window{ID=0x2fa51a09,Area=new Rect(-13,6,190,135)};panel.Add(background);var right=new Window{ID=0x2fa51a07,Area=new Rect(224,-2,352,126)};background.Add(right);
  foreach(uint id in new uint[]{0x2fa51a05,0x2fa51a08,0x2fa51a0a,0x0bfba561,0x2fa51a06}){WindowBase w=new Window();w.ID=id;container.Add(w);}
  var native=(Sims3.UI.Hud.SkillsPanel)panel;native.BindFixture();Responder.Instance.HudModel.SkillPanelEntries.Add(new Sims3.UI.Hud.ISkillJournalEntry());
  skills.Visible=false;panel.Visible=false;panel.Visible=true;Check(!skills.Visible&&skills.GetChildByID(0x2fa51a04,true).Visible,"Real native PopulateSkills does not restore hidden ScrollWindow: old regression reproduced");skills.Visible=true;native.Populates=0;
  TalentBadges.Start();Frame();Check(BadgeSkillsPanel.Status.Contains("attached=True"),"Find native skills panel through actual control IDs");Check(skills.Area.TopLeft.x==42&&background.Area.TopLeft.x==21,"Reserve left strip and move the native background with its list");Check(right.Area.BottomRight.x==318,"Keep unused right backdrop inside original panel bounds");
  Button badge=(Button)container.GetChildByID(0xd0fb6002,true),skill=(Button)container.GetChildByID(0xd0fb6001,true);Check(badge!=null&&skill!=null&&badge.TooltipText!=skill.TooltipText,"Two separate tabs in native panel");
  TalentData t=Registry.Talents(11);t.AddPoints(BadgeKind.Flowers,333);t.AddPoints(BadgeKind.Cashier,666);
  badge.Press();Frame();Check(!skills.Visible&&BadgeSkillsPanel.Status.Contains("rows=2"),"Badge view replaces native entries and lists earned badges");
  skill.Press();Check(skills.Visible&&((Sims3.UI.Hud.SkillsPanel)panel).Populates==1,"Switching back invokes native populate event");
  Check(skills.GetChildByID(0x2fa51a04,true).Children.Count==1,"Actual native algorithm rebuilds a visible skill row");
  for(int repeat=0;repeat<6;repeat++){badge.Press();skill.Press();Check(skills.Visible&&skills.GetChildByID(0x2fa51a04,true).Visible,"Repeated switching restores parent and native content");}
  Responder.Instance.HudModel.SkillPanelEntries.Clear();
  foreach(string age in new string[]{"adult","toddler","baby","pet"}){
   badge.Press();var empty=new SimDescription(50){TeenOrAbove=age=="adult",IsPet=age=="pet",Toddler=age=="toddler",Baby=age=="baby"};Responder.Instance.HudModel.Description=empty;Responder.Instance.HudModel.Changed();Frame();skill.Press();
   uint message=age=="adult"?0x2fa51a05u:age=="toddler"?0x2fa51a08u:age=="baby"?0x2fa51a0au:0x0bfba561u;
   foreach(uint id in new uint[]{0x2fa51a05,0x2fa51a08,0x2fa51a0a,0x0bfba561})Check(container.GetChildByID(id,true).Visible==(id==message),"Native empty view follows selected age/species "+age);
   Check(!background.Visible&&!border.Visible,"Empty skills view has no orphaned list backdrop "+age);
  }
  Responder.Instance.HudModel.Description=sim.SimDescription;Responder.Instance.HudModel.SkillPanelEntries.Add(new Sims3.UI.Hud.ISkillJournalEntry());Responder.Instance.HudModel.Changed();
  badge.Press();Responder.Instance.HudModel.Description=new SimDescription(12);Responder.Instance.HudModel.Changed();Frame();Check(BadgeSkillsPanel.Status.Contains("sim=12")&&BadgeSkillsPanel.Status.Contains("rows=0"),"View follows selected Sim instead of business owner");
  Responder.Instance.HudModel.Description=sim.SimDescription;Responder.Instance.HudModel.Changed();Frame();
  using(BadgePractice p=TalentBadges.Begin(sim,BadgeKind.Sales,100)){
   Bootstrap.Now=64/30.0;AlarmManager.Global.Pulse();Check(t.Experience[0]==1,"Active clock uses original first interval");Bootstrap.Now=128/30.0;
  }
  Check(t.Experience[0]==2&&t.BadgeTicks[0]==0,"Dispose credits last active time and ends tracker");double old=t.Experience[0];Bootstrap.Now+=200;AlarmManager.Global.Pulse();Check(t.Experience[0]==old,"No idle or offline practice credit");
  TalentBadges.Sale(sim,0,true);Check(t.Experience[0]==26,"Completed basic sale uses original discrete award");TalentBadges.Sale(sim,0,false);Check(t.Experience[0]==38,"Completed rejected pitch still learns partial points");
  Sim child=new Sim(13);child.SimDescription.TeenOrAbove=false;using(BadgePractice p=TalentBadges.Begin(child,BadgeKind.Sales,100)){Bootstrap.Now+=10;}Check(!Registry.Stored.ContainsKey(13),"Original eligible age guard");
  TalentBadges.Completed(sim,BadgeKind.Cashier);Check(t.Experience[1]==671,"Silver cashier receives five points once per successful transaction");
  t.Experience[1]=995;TalentBadges.Completed(sim,BadgeKind.Cashier);Check(t.Experience[1]==1000,"Cashier caps on gold transition");
  t.Experience[2]=332;TalentBadges.Completed(sim,BadgeKind.Restock);Check(t.Experience[2]==344,"Restock award uses prior rank");
  using(BadgePractice p=TalentBadges.Begin(sim,BadgeKind.Restock,640)){Bootstrap.Now+=5;Bootstrap.Ready=false;Bootstrap.Generation++;}
  Check(t.Experience[2]==344,"World quit invalidates clock before finally cleanup");Bootstrap.Ready=true;
  sim.CurrentInteraction=new Sims3.Gameplay.Objects.HobbiesSkills.StylingStation.GiveMakeover();AlarmManager.Global.Pulse();Bootstrap.Now+=10;AlarmManager.Global.Pulse();Check(t.Experience[3]>0,"Native stylist earns independently of business ownership");
  sim.CurrentInteraction=new Sims3.Gameplay.Objects.HobbiesSkills.StylingStation.GetMakeover();AlarmManager.Global.Pulse();float customerXp=t.Experience[3];Bootstrap.Now+=10;AlarmManager.Global.Pulse();Check(t.Experience[3]==customerXp,"Customer receiving makeover earns no stylist badge");
  Sim bystander=new Sim(21);Sims3.Gameplay.Queries.Sims.Add(bystander);bystander.CurrentInteraction=new InteractionInstance{InteractionDefinition=new Checkout.Definition{Cycle=new CheckoutCycle{Cashier=sim}}};
  AlarmManager.Global.Pulse();Check(!TalentBadges.Dump().Contains("PRACTICE; sim=21"),"Payment customer never earns cashier points");
  BadgeHeadlines.Enqueue(11,BadgeKind.Flowers,0,false);UIManager.Main.Pulse();Check(BadgeHeadlines.Status.Contains("active=1"),"Only one headline per Sim");
  ResourceKey head=BadgeArt.Key(BadgeKind.Flowers,0,false,true);Check(head.Name.Contains("badgeflowercraftingsingleplus"),"Original progress art includes green plus");
  var tinted=new Window{ShadeColor=new Color(0xff18337a)};BadgeArt.Set(tinted,head);Check(tinted.ShadeColor.Value==0xffffffff,"Full-color badge art clears the native monochrome blue tint");
  Check(BadgeArt.Key(BadgeKind.Restock,0,true,true).Name.Contains("badgestockdoubleplus"),"Original irregular stocking double-plus name resolved");
  Check(BadgeArt.Key(BadgeKind.Robotics,2,false,true).Name.Contains("silverrobotcraftingbadge"),"Level headline differs from progress art");
  Check(CommandSystem.Handler==null,"badge runtime registers no separate diagnostic command");AlarmManager.Global.Pulse();string diagnostic=TalentBadges.Dump();Check(Bootstrap.Report==null&&diagnostic.Contains("BADGES_DIAGNOSTIC")&&diagnostic.Contains("SIM; id=11"),"central snapshot can obtain passive badge state without an independent file");
  Bootstrap.Ready=false;TalentBadges.Stop();Check(UIManager.Main.TickCount==0,"UI ticks detached on world quit");Check(skills.Area.TopLeft.x==8&&!skills.Disposed&&border.Parent==container&&background.Area.TopLeft.x==-13&&right.Area.BottomRight.x==352,"Remove private controls and restore all native geometry");Check(skills.Visible,"Stopping in badge view restores the native parent without querying gameplay");Check(!AlarmManager.Global.Active,"Badge alarm removed without a yield");
  Console.WriteLine(checks+" badge gameplay and UI lifecycle assertions passed (native engine boundaries are doubles)");
 }
}
namespace Elanvr.OpenForBusiness
{
 public static class OFBDebug{public static bool Enabled;}
 public static class Bootstrap{public static bool Ready;public static int Generation;public static double Now;public static string Report;public static void Trace(string s){}public static void Error(string s,Exception e){throw new Exception(s,e);}public static void Notify(Sim s,string text,bool b){}public static void RuntimeReport(string text){Report=text;}}
 public static class Registry{public class Save{public List<TalentData> Talents=new List<TalentData>();}public static Save Data=new Save();public static Dictionary<ulong,TalentData> Stored=new Dictionary<ulong,TalentData>();public static BusinessData At(object lot){return null;}public static TalentData Talents(ulong id){TalentData t;if(!Stored.TryGetValue(id,out t)){t=new TalentData{SimId=id};Stored.Add(id,t);Data.Talents.Add(t);}t.EnsureBadges();return t;}}
 public class BusinessSession{}public static class EmployeeDuty{public static bool UrgentNeed(Sim s){return false;}}public static class Market{public static BusinessSession Session(BusinessData b,bool c){return null;}public static int SkillLevel(Sim sim,Sims3.Gameplay.Skills.SkillNames kind){return 0;}}
 public class CheckoutCycle{public Sim Cashier;public bool Released;}
 public class Checkout{public class Definition:InteractionDefinition{public CheckoutCycle Cycle;}}
 public class CheckoutDiagnosticCommand{public bool Valid=true;public string Name;public static CheckoutDiagnosticCommand Parse(object[] args,string label){return new CheckoutDiagnosticCommand{Name=args.Length>1?(string)args[1]:"help"};}}
}
namespace Sims3.Gameplay
{
 public static class GameStates{public static bool IsLiveState=true;}
 public static class Queries{public static List<Sim> Sims=new List<Sim>();public static IEnumerable<T> GetObjects<T>()where T:class{foreach(Sim s in Sims)yield return s as T;}}
}
namespace Sims3.Gameplay.Abstracts{public class GameObject{}}
namespace Sims3.Gameplay.Actors
{
 public class Sim:Sims3.Gameplay.Abstracts.GameObject{public object LotCurrent;public class SituationsHolder{public List<object> Situations=new List<object>();}public class AutonomyHolder{public SituationsHolder SituationComponent=new SituationsHolder();}public AutonomyHolder Autonomy=new AutonomyHolder();public SimDescription SimDescription;public bool HasBeenDestroyed;public InteractionInstance CurrentInteraction;public static Sim ActiveActor;public string FullName{get{return "Sim "+SimDescription.SimDescriptionId;}}public ObjectGuid ObjectId{get{return new ObjectGuid{Value=SimDescription.SimDescriptionId};}}public Sim(ulong id){SimDescription=new SimDescription(id);SimDescription.CreatedSim=this;}}
}
namespace Sims3.Gameplay.CAS
{
 public class SimDescription:Sims3.UI.CAS.ISimDescription{public ulong Id;public ulong SimDescriptionId{get{return Id;}}public bool TeenOrAbove=true,IsDead;public bool IsPet{get;set;}public bool Toddler{get;set;}public bool Baby{get;set;}public bool ToddlerOrBelow{get{return !TeenOrAbove;}}public Sim CreatedSim;private static Dictionary<ulong,SimDescription> All=new Dictionary<ulong,SimDescription>();public SimDescription(ulong id){Id=id;All[id]=this;}public static SimDescription Find(ulong id){SimDescription d;All.TryGetValue(id,out d);return d;}}
}
namespace Sims3.Gameplay.EventSystem{}
namespace Sims3.Gameplay.Interactions{public class InteractionDefinition{}public class InteractionInstance{public object Target;public InteractionDefinition InteractionDefinition;}}
namespace Sims3.Gameplay.Objects.HobbiesSkills
{
 public class StylingStation{public class GiveMakeover:InteractionInstance{public GiveMakeover(){Target=new StylingStation();}}public class GetMakeover:InteractionInstance{public GetMakeover(){Target=new StylingStation();}}}public class BotMakingStation{}
}
namespace Sims3.Gameplay.Objects.HobbiesSkills.Inventing
{
 public enum InventionType{Toy,Other}public class InventionData{public InventionType InventType;}public class InventionWorkbench{public class MakeInvention{public class Definition:InteractionDefinition{public InventionData ChosenData;}}}
}
namespace Sims3.Gameplay.Skills{public enum SkillNames{Charisma,Logic,Athletic,Styling,Painting,Handiness}}
namespace Sims3.Gameplay.Utilities
{
 public class AlarmManager{public static AlarmManager Global=new AlarmManager();public Action Callback;public bool Active;public AlarmHandle AddAlarmRepeating(float a,TimeUnit b,Action c,float d,TimeUnit e,string f,AlarmType g,object h){Callback=c;Active=true;return new AlarmHandle{Id=1};}public void RemoveAlarm(AlarmHandle h){Active=false;}public void Pulse(){if(Active)Callback();}}
}
namespace Sims3.SimIFace
{
 public class ResetException:Exception{}public struct AlarmHandle{public int Id;public static AlarmHandle kInvalidHandle=new AlarmHandle();public static bool operator==(AlarmHandle a,AlarmHandle b){return a.Id==b.Id;}public static bool operator!=(AlarmHandle a,AlarmHandle b){return a.Id!=b.Id;}public override bool Equals(object o){return o is AlarmHandle&&((AlarmHandle)o).Id==Id;}public override int GetHashCode(){return Id;}}public enum TimeUnit{Minutes}public enum AlarmType{NeverPersisted}
 public delegate int CommandHandler(object[] args);public static class CommandSystem{public static CommandHandler Handler;public static bool RegisterCommand(string a,string b,CommandHandler c,bool d){Handler=c;return true;}}
 public struct ObjectGuid{public ulong Value;}public struct Color{public uint Value;public Color(uint v){Value=v;}}
 public struct Vector2{public float x,y;public Vector2(float a,float b){x=a;y=b;}public static Vector2 operator+(Vector2 a,Vector2 b){return new Vector2(a.x+b.x,a.y+b.y);}}
 public struct Vector3{public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}}
 public struct Rect{public Vector2 TopLeft,BottomRight;public float Width{get{return BottomRight.x-TopLeft.x;}}public float Height{get{return BottomRight.y-TopLeft.y;}}public Rect(Vector2 a,Vector2 b){TopLeft=a;BottomRight=b;}public Rect(float a,float b,float c,float d){TopLeft=new Vector2(a,b);BottomRight=new Vector2(c,d);}}
 public struct ResourceKey{public string Name;public ResourceKey(string name,uint type,uint group){Name=name;}public static ResourceKey CreateUILayoutKey(string name,uint group){return new ResourceKey(name,0,group);}}
 public static class ResourceUtils{public static string HashString64(string name){return name.ToLowerInvariant();}}
 public static class World{public static bool IsObjectOnScreen(ObjectGuid id){return true;}public static bool GetObjectScreenSpacePos(ObjectGuid id,Vector3 offset,out Vector2 point){point=new Vector2(200,300);return true;}}
}
namespace Sims3.UI.CAS{public interface ISimDescription{ulong SimDescriptionId{get;}bool IsPet{get;}bool ToddlerOrBelow{get;}bool Toddler{get;}bool Baby{get;}}}
namespace Sims3.UI.Hud
{
 public interface IHudModel{event Action<ObjectGuid> SimChanged;Sims3.UI.CAS.ISimDescription GetSimDescription();}
 public class HudModel:IHudModel{public List<ISkillJournalEntry> SkillPanelEntries=new List<ISkillJournalEntry>();public IOccupationEntry CurrentOccupation;public Sims3.UI.CAS.ISimDescription Description;public event Action<ObjectGuid> SimChanged;public Sims3.UI.CAS.ISimDescription GetSimDescription(){return Description;}public void Changed(){if(SimChanged!=null)SimChanged(new ObjectGuid());}}
 public class ISkillJournalEntry{public ResourceKey IconKey;public int MaxSkillLevel=10,SkillLevel=2;public ulong SkillGuid;public string Name="Logic";}public class PerfFactor{public ulong SkillGuid;public int NegPerfLevel,NeutralPerfLevel,PosPerfLevel;}public class IOccupationEntry{public bool ShowRetiredCareerUI;public List<PerfFactor> PerfFactors;}
 public partial class SkillsPanel:Window{
  public int Populates;private Window mScrollingWindow,mScrollBorderWin,mScrollBGWin;private WindowBase mNoSkillsText,mNoSkillsToddlerText,mNoSkillsBabyText,mNoSkillPets;private ScrollWindow mScrollWindow;private List<Layout> mScrollingLayouts=new List<Layout>();private List<ISkillJournalEntry> mEntries;private HudModel mHudModel;
  public SkillsPanel(){VisibilityChange+=delegate{if(Visible)PopulateSkills();};}
  public void BindFixture(){mHudModel=Responder.Instance.HudModel;mScrollingWindow=(Window)GetChildByID(0x2fa51a04,true);mScrollBorderWin=(Window)GetChildByID(0x2fa51a07,true);mScrollBGWin=(Window)GetChildByID(0x2fa51a09,true);mScrollWindow=(ScrollWindow)GetChildByID(0x2fa51a02,true);mNoSkillsText=GetChildByID(0x2fa51a05,true);mNoSkillsToddlerText=GetChildByID(0x2fa51a08,true);mNoSkillsBabyText=GetChildByID(0x2fa51a0a,true);mNoSkillPets=GetChildByID(0x0bfba561,true);mHudModel.SimChanged+=delegate{PopulateSkills();};}
  private void PopulateSkills(){Populates++;NativePopulateSkills();}private void OnOpenSkillJournal(WindowBase w,UIButtonClickEventArgs e){}private void OnScrollingWindowMouseWheel(WindowBase w,UIMouseEventArgs e){}
 }
}
namespace Sims3.UI
{
 public class UIEventArgs:EventArgs{}public class UIButtonClickEventArgs:EventArgs{public bool Handled;}public class UIMouseEventArgs:EventArgs{public int MouseWheelDelta;public bool Handled;}
 public class UIImage{public ResourceKey Key;}public class ImageDrawable{public UIImage Image;}
 public class WindowBase
 {
  public uint ID;public bool Disposed,IgnoreMouse,Enabled=true;private bool visible=true;public bool Visible{get{return visible;}set{if(visible==value)return;visible=value;if(VisibilityChange!=null)VisibilityChange();}}public event Action VisibilityChange;
  public WindowBase Parent;public List<WindowBase> Children=new List<WindowBase>();public Rect Area=new Rect(0,0,216,120);public Vector2 Position;public Color ShadeColor;public string TooltipText;public object Tag;
  public event Action<WindowBase,UIEventArgs> Tick;public event Action<WindowBase,UIMouseEventArgs> MouseWheel;public int TickCount{get{return Tick==null?0:Tick.GetInvocationList().Length;}}
  public void Pulse(){if(Tick!=null)Tick(this,new UIEventArgs());}public void Add(WindowBase w){w.Parent=this;Children.Add(w);}public WindowBase GetChildByID(uint id,bool recursive){foreach(WindowBase w in Children){if(w.ID==id)return w;if(recursive){WindowBase f=w.GetChildByID(id,true);if(f!=null)return f;}}return null;}
  public void RemoveChild(WindowBase w){Children.Remove(w);w.Parent=null;}public void DestroyAllChildren(){foreach(WindowBase w in Children)w.Dispose();Children.Clear();}public void Dispose(){Disposed=true;}public void Invalidate(){}public void MoveToFront(){}public Vector2 WindowToScreen(Vector2 p){return p;}public Vector2 ScreenToWindow(Vector2 p){return p;}
 }
 public class Window:WindowBase{public object Drawable=new ImageDrawable();}public class Text:Window{public string Caption;}public class Button:Window{public bool Selected;public event Action<WindowBase,UIButtonClickEventArgs> Click;public void Press(){if(Click!=null)Click(this,new UIButtonClickEventArgs());}}
 public class Scrollbar:Window{public bool ScrollToIncrement;public int Value,TargetValue,ArrowDelta,MinValue,UpperBoundValue,VisibleRange;}
 internal class ScrollWindow:Window{public Scrollbar VerticalScrollBar{get;private set;}public ScrollWindow(){VerticalScrollBar=new Scrollbar();}public void Update(){}}
 public class BubbleMeter:Window{public void Initialize(int a,int b,int c){}public void SetupCareerHighlighting(int a,int b,int c,int d){}}
 public class Layout{public WindowBase Root;public WindowBase GetWindowByExportID(uint id){return Root;}public void Shutdown(){}public void Dispose(){if(Root.Parent!=null)Root.Parent.RemoveChild(Root);Root.Dispose();}}
 public enum UICategory{Gameplay}public class Scene{public bool MapViewModeEnabled;}
 public static class UIManager
 {
  public static Window Main=new Window();public static Window GetMainWindow(){return Main;}public static Scene GetSceneWindow(){return new Scene();}public static bool IsModal(){return false;}public static UIImage LoadUIImage(ResourceKey key){return new UIImage{Key=key};}
  public static Layout LoadLayoutAndAddToWindow(ResourceKey key,UICategory cat){return LoadLayoutAndAddToWindow(key,Main);}
  public static Layout LoadLayoutAndAddToWindow(ResourceKey key,WindowBase parent){WindowBase w=new Window();
   if(key.Name.EndsWith("HUDSmallSkillEntry")){w.Area=new Rect(0,0,216,30);w.Add(new Window{ID=105545888});w.Add(new BubbleMeter{ID=105545903});w.Add(new Button{ID=105545897});w.Add(new Window{ID=105545904});}
   else if(key.Name.EndsWith("TalentTabs")){w.ID=0xd0fb6000;w.Add(new Button{ID=0xd0fb6001});w.Add(new Button{ID=0xd0fb6002});}
   else if(key.Name.EndsWith("TalentScroll")){w=new ScrollWindow();w.Add(new Window{ID=0xd0fb600b});}
   else if(key.Name.EndsWith("TalentRow")){w.Add(new Window{ID=0xd0fb6015});w.Add(new Text{ID=0xd0fb6016});w.Add(new Text{ID=0xd0fb6017});}
   else if(key.Name.EndsWith("TalentEmpty")){w=new Text();}
   else if(key.Name.EndsWith("TalentHeadline")){w.Add(new Window{ID=0xd0fb601f});}
   parent.Add(w);return new Layout{Root=w};}
 }
 public class Responder{public static Responder Instance=new Responder();public Sims3.UI.Hud.HudModel HudModel=new Sims3.UI.Hud.HudModel();}
}
