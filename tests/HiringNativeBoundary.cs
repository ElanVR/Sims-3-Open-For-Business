// Native widgets, world population, RNG, and save root are explicit doubles.
using System;using System.Collections.Generic;using System.Xml;using Sims3.UI;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Skills;using Sims3.SimIFace;
namespace Sims3.SimIFace
{
 [AttributeUsage(AttributeTargets.Class)]public class PersistableAttribute:Attribute{}
 public struct Color{public uint Value;public Color(uint value){Value=value;}}
 public struct Rect{public float Left,Top,Right,Bottom;public float Width{get{return Right-Left;}}public float Height{get{return Bottom-Top;}}public Rect(float l,float t,float r,float b){Left=l;Top=t;Right=r;Bottom=b;}}
 public enum ThumbnailSize{Large}public static class GameUtils{public static int World=1;public static int GetCurrentWorld(){return World;}}
}
namespace Sims3.Gameplay{public delegate void Function();}
namespace Sims3.Gameplay.Abstracts{public class GameObject{}}
namespace Sims3.Gameplay.Utilities{}
namespace Sims3.Gameplay.Core
{
 public static class RandomUtil{public static int Calls;private static Random s=new Random(231);public static int GetInt(int min,int max){Calls++;return s.Next(min,max+1);}}
}
namespace Sims3.Gameplay.Skills
{
 public enum SkillNames{Cooking,Charisma,Handiness,Athletic,Logic,Painting,Guitar}
 public class Skill{public int SkillLevel;}
 public class SkillManager{public Dictionary<SkillNames,Skill> Levels=new Dictionary<SkillNames,Skill>();public T GetSkill<T>(SkillNames kind)where T:Skill{return Levels.ContainsKey(kind)?Levels[kind]as T:null;}}
}
namespace Sims3.Gameplay.CAS
{
 public class Household{public ulong HouseholdId;public bool IsServiceNpcHousehold,IsTouristHousehold,IsPreviousTravelerHousehold;}
 public class Occupation{public string CareerName="Science";}
 public class SimDescription
 {
  public static List<SimDescription> All=new List<SimDescription>();public ulong SimDescriptionId;public bool IsHuman=true,IsDead,YoungAdultOrAbove=true,IsTeen;public bool TeenOrAbove{get{return YoungAdultOrAbove||IsTeen;}}public Household Household=new Household{HouseholdId=2};public object AssignedRole;public Occupation Occupation;public string FullName;public SkillManager SkillManager=new SkillManager();
  public static SimDescription Find(ulong id){return All.Find(delegate(SimDescription d){return d!=null&&d.SimDescriptionId==id;});}public static List<SimDescription> GetSimDescriptionsInWorld(){return All;}public int GetThumbnailKey(ThumbnailSize size,int i){return 1;}
 }
}
namespace Sims3.Gameplay.Actors{public class Sim{}}
namespace Elanvr.OpenForBusiness
{
 public class RestaurantDebt{}
 public static class Bootstrap{public static double Now=100;public static void Trace(string s){}}
 public class SaveData{public List<HiringPoolData> HiringPools;public List<TalentData> Talents=new List<TalentData>();public List<BusinessData> Businesses=new List<BusinessData>();}
 public static class Registry{public static SaveData Data=new SaveData();public static TalentData Talents(ulong id){TalentData t=Data.Talents.Find(delegate(TalentData p){return p.SimId==id;});if(t==null){t=new TalentData{SimId=id};Data.Talents.Add(t);}return t;}}
 public static partial class Market
 {
  public static readonly SkillNames[] StaffSkills={SkillNames.Cooking,SkillNames.Charisma,SkillNames.Handiness,SkillNames.Athletic,SkillNames.Logic,SkillNames.Painting,SkillNames.Guitar};
  public static int EmployeeCount(BusinessData b){return b.Employees.FindAll(delegate(StaffData s){return !s.Quit;}).Count;}
  public static bool IsEmployeeAnywhere(ulong id){foreach(BusinessData b in Registry.Data.Businesses)if(b.Employee(id)!=null)return true;return false;}
  public static int WholesaleLevel(BusinessData b){return 0;}
 }
 public static class Ts2Skin{public static void PrepareLayout(WindowBase root,string name){}public static void BindMask(Button b,uint image){}}
 public static class SaleTool{public static void Stop(){}}
 public static class BusinessUI{public static bool Valid(Sim actor,BusinessData b){return actor!=null&&Registry.Data.Businesses.Contains(b);}public static void ApplyPerks(Sim a,BusinessData b,object p){}}
 public class BusinessPerksDialog:IDisposable{public BusinessPerksDialog(Sim a,BusinessData b){}public bool Accepted;public object Pending;public void Run(){}public void Dispose(){}}
}
namespace Sims3.UI
{
 public class UIEventArgs:EventArgs{}public class UIButtonClickEventArgs:UIEventArgs{public bool Handled;}
 public class UIImage:IDisposable{public void Dispose(){}}public class ImageDrawable{public UIImage Image;}
 public class WindowBase
 {
  public uint ID;public bool Visible=true,Enabled=true,IgnoreMouse;public Rect Area;public string TooltipText;public List<WindowBase> Children=new List<WindowBase>();
  public WindowBase GetChildByID(uint id,bool recursive){foreach(WindowBase child in Children){if(child.ID==id)return child;WindowBase sub=child.GetChildByID(id,true);if(sub!=null)return sub;}return null;}
  public void Invalidate(){}
 }
 public class Window:WindowBase{public object Drawable=new ImageDrawable();}
 public class Text:Window{public enum TextWrapModes{kTWNone=0,kTWOn=4}public string Caption;public Color TextColor;public TextWrapModes WordWrap;}
 public class Button:Window{public string Caption;public bool Selected;public event Action<WindowBase,UIButtonClickEventArgs> Click;public void Press(){if(Visible&&Enabled&&Click!=null)Click(this,new UIButtonClickEventArgs());}}
 public static class UIManager
 {
  public static Window Main=new Window{Area=new Rect(0,0,1280,900)};public static Window GetMainWindow(){return Main;}
 }
 public static class UIUtils{public static UIImage GetUIImageFromThumbnailKey(int key){return new UIImage();}}
 public class ModalDialog:IDisposable
 {
  public enum PauseMode{PauseSimulator}public static bool EnableModalDialogs=true;public static string HireLayout;public static Action<WindowBase> OnStart;public static WindowBase Last;protected WindowBase mModalDialogWindow;protected uint OkayID,CancelID,SelectedID;
  public ModalDialog(string name,int id,bool pause,PauseMode mode,string triggers){XmlDocument doc=new XmlDocument();doc.Load(HireLayout);mModalDialogWindow=Load((XmlElement)doc.SelectSingleNode("/graph/object"));Last=mModalDialogWindow;}
  static WindowBase Load(XmlElement o){WindowBase w=o.GetAttribute("cls")=="Text"?(WindowBase)new Text():o.GetAttribute("cls")=="Button"?new Button():new Window();
   foreach(XmlElement p in o.SelectNodes("prop")){string value=p.GetAttribute("value");switch(p.GetAttribute("name")){
    case "ControlID":w.ID=Convert.ToUInt32(value,16);break;case "Area":string[] a=value.Split(',');w.Area=new Rect(float.Parse(a[0]),float.Parse(a[1]),float.Parse(a[2]),float.Parse(a[3]));break;case "WordWrap":((Text)w).WordWrap=(Text.TextWrapModes)int.Parse(value);break;
   }}foreach(XmlElement c in o.SelectNodes("prop[@name='Children']/object"))w.Children.Add(Load(c));return w;}
  public void StartModal(){if(OnStart!=null)OnStart(mModalDialogWindow);}protected void EndDialog(uint id){}public virtual void OnTriggerOk(){}public virtual void OnTriggerCancel(){}public virtual void Dispose(){}
 }
}
