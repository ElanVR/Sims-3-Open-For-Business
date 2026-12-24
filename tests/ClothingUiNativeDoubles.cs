// Reproduce ModalDialog's real close order: Dispose destroys/nulls its root
// BEFORE StartModal returns. No native rendering or simulator is executed.
using System;using System.Collections.Generic;using System.Xml;using Sims3.SimIFace;using Sims3.Gameplay.CAS;using Elanvr.OpenForBusiness;
namespace Sims3.SimIFace{
 public struct Vector2{public float x,y;public Vector2(float a,float b){x=a;y=b;}}
 public struct Rect{public Vector2 TopLeft;public float Right,Bottom;public Rect(float x,float y,float r,float b){TopLeft=new Vector2(x,y);Right=r;Bottom=b;}public float Width{get{return Right-TopLeft.x;}}public float Height{get{return Bottom-TopLeft.y;}}}
 public enum ThumbnailSize{Large}public enum ThumbnailCamera{Body}
 public static class ThumbnailManager{public static int Invalidated;public static void InvalidateThumbnail(ThumbnailKey key){Invalidated++;}}
 public struct ThumbnailKey{public ulong Id;public uint Flags;public int Preset;public ThumbnailCamera Camera;public ThumbnailKey(ResourceKey p,int preset,uint body,uint flags,ThumbnailSize size){Id=p.InstanceId;Flags=flags;Preset=preset;Camera=ThumbnailCamera.Body;}public ThumbnailKey(SimOutfit o,int index,ThumbnailSize size,ThumbnailCamera camera,uint flags){Id=o.Key.InstanceId;Flags=flags;Preset=index;Camera=camera;}}
}
namespace Sims3.UI{
 public delegate void UIEventHandler<T>(WindowBase w,T args);public class UIButtonClickEventArgs{public bool Handled;}public class UIValueChangedEventArgs{}
 public class WindowBase{public uint ID;public bool Disposed,Visible=true,IgnoreMouse;private bool enabled=true;public virtual bool Enabled{get{return enabled;}set{enabled=value;}}public static int NextZ;public int Z=++NextZ;public Rect Area;public string Caption,TooltipText;public Dictionary<uint,WindowBase> Children=new Dictionary<uint,WindowBase>();public WindowBase GetChildByID(uint id,bool deep){if(Disposed)throw new Exception("Access to disposed UI root");WindowBase value;return Children.TryGetValue(id,out value)?value:null;}public void MoveToFront(){Z=++NextZ;}public void Invalidate(){}}
 public class ImageDrawable{public UIImage Image;}
 public class Window:WindowBase{public object Drawable=new ImageDrawable();}public class Text:WindowBase{}
 public class Button:WindowBase{
  public enum ButtonTypes:uint{Standard=1,Toggle=2,Radio=3}public ButtonTypes ButtonType=ButtonTypes.Standard;public uint StateFlags=1;public string[] Images;
  public bool Selected{get{return (StateFlags&4)!=0;}set{if(value)StateFlags|=4;else StateFlags&=~4u;}}public bool Highlighted;
  public override bool Enabled{get{return base.Enabled;}set{base.Enabled=value;if(value)StateFlags|=1;else StateFlags&=~1u;}}
  public int StateIndex{get{return (Selected?4:0)+(!Enabled?1:Highlighted?2:0);}}public string CurrentImage{get{return Images==null||StateIndex>=Images.Length?null:Images[StateIndex];}}
  public event UIEventHandler<UIButtonClickEventArgs> Click;public void Press(){if(Visible&&Enabled&&(StateFlags&1)!=0&&!IgnoreMouse&&Click!=null){if(ButtonType==ButtonTypes.Toggle)Selected=!Selected;Click(this,new UIButtonClickEventArgs());if(ButtonType==ButtonTypes.Standard)Selected=false;}}
 }
 // 0.38.8 native windows: TS3 tabs (SkewerTabControl) in a TabContainer; the dialog reaches TabSelect / SelectTab by reflection.
 public delegate void TabSelectHandler(TabControl old,TabControl now);
 public class TabControl:WindowBase{public TabContainer Owner;public void Press(){if(Visible&&Enabled&&Owner!=null)Owner.SelectTab(this);}}
 public class TabContainer:WindowBase{public TabControl Selected;public event TabSelectHandler TabSelect;public void SelectTab(TabControl tab){if(tab==Selected)return;TabControl old=Selected;Selected=tab;if(TabSelect!=null)TabSelect(old,tab);}}
 public class Slider:WindowBase{int val;public int MaxValue;public int Value{get{return val;}set{if(val==value)return;val=value;if(SliderValueChange!=null)SliderValueChange(this,new UIValueChangedEventArgs());}}public event UIEventHandler<UIValueChangedEventArgs> SliderValueChange;}
 public class UIImage:IDisposable{public static int Live,MaxLive;public readonly ThumbnailKey Key;public bool Disposed;public UIImage(ThumbnailKey k){Key=k;Live++;MaxLive=Math.Max(MaxLive,Live);}public void Dispose(){if(!Disposed){Disposed=true;Live--;}}}
 public static class UIUtils{public static UIImage GetUIImageFromThumbnailKey(ThumbnailKey k){return new UIImage(k);}}
 public static class UIManager{public static WindowBase GetMainWindow(){return new WindowBase{Area=new Rect(0,0,1920,1080)};}}
 public partial class ModalDialog:IDisposable{
  public enum PauseMode{PauseSimulator}protected WindowBase mModalDialogWindow;protected uint OkayID,CancelID,SelectedID;public static Action<ModalDialog> Script;public static string OpenedLayout;public bool RootGone{get{return mModalDialogWindow==null;}}public WindowBase Control(uint offset){return mModalDialogWindow.GetChildByID(0xd0fb9000+offset,true)??mModalDialogWindow.GetChildByID(0xd0fd6000+offset,true)??mModalDialogWindow.GetChildByID(0xd0fd7000+offset,true)??mModalDialogWindow.GetChildByID(0xd0fd8000+offset,true);}
  public ModalDialog(string layout,int id,bool b,PauseMode mode,string sound){OpenedLayout=layout;mModalDialogWindow=new WindowBase();XmlDocument xml=new XmlDocument();xml.Load("assets/"+layout+".xml");
   // Native layouts (*.NativeSelect) nest controls in containers with relative areas and draw the first child on top.
   bool native=layout.EndsWith(".NativeSelect");Load(xml.SelectNodes("graph/object/prop[@name='Children']/object"),native,0,0,null);}
  private void Load(XmlNodeList nodes,bool native,float ox,float oy,TabContainer box){
   List<XmlNode> list=new List<XmlNode>();foreach(XmlNode n in nodes)list.Add(n);if(native)list.Reverse();
   foreach(XmlNode n in list){string type=n.Attributes["cls"].Value;WindowBase c=type=="Button"||type=="Sims3IconButton"?(WindowBase)new Button():type=="Slider"?(WindowBase)new Slider():type=="Text"?(WindowBase)new Text():type=="SkewerTabControl"||type=="TabControl"?(WindowBase)new TabControl():type=="TabContainer"?(WindowBase)new TabContainer():new Window();
    XmlNode cidNode=n.SelectSingleNode("prop[@name='ControlID']"),areaNode=n.SelectSingleNode("prop[@name='Area']"),flagNode=n.SelectSingleNode("prop[@name='WindowFlags']");
    c.ID=cidNode==null?0:Convert.ToUInt32(cidNode.Attributes["value"].Value.Substring(2),16);Rect a=areaNode==null?new Rect(0,0,0,0):ReadRect(areaNode.Attributes["value"].Value);c.Area=new Rect(a.TopLeft.x+ox,a.TopLeft.y+oy,a.Right+ox,a.Bottom+oy);uint flags=flagNode==null?3u:Convert.ToUInt32(flagNode.Attributes["value"].Value.Substring(2),16);c.Visible=(flags&1)!=0;c.Enabled=(flags&2)!=0;c.IgnoreMouse=(flags&16)!=0;
    Button button=c as Button;if(button!=null){XmlNode kind=n.SelectSingleNode("prop[@name='ButtonType']"),state=n.SelectSingleNode("prop[@name='ButtonStateFlags']");button.ButtonType=kind==null?Button.ButtonTypes.Standard:(Button.ButtonTypes)uint.Parse(kind.Attributes["value"].Value);string sv=state==null?"1":state.Attributes["value"].Value;button.StateFlags=sv.StartsWith("0x")?Convert.ToUInt32(sv.Substring(2),16):uint.Parse(sv);if(native&&c.Enabled)button.StateFlags|=1;XmlNode imageProp=n.SelectSingleNode("prop[@name='ButtonDrawable']/object/prop[@name='Image']")??n.SelectSingleNode("prop[@name='ButtonDrawable']//prop[@name='Image']");XmlNodeList images=imageProp==null?n.SelectNodes("nothing"):imageProp.SelectNodes("value");button.Images=new string[images.Count];for(int i=0;i<images.Count;i++)button.Images[i]=images[i].Attributes["key"].Value;}
    TabControl tab=c as TabControl;if(tab!=null){tab.IgnoreMouse=false;/* TS3 skewer tabs carry flag 0x10 yet take clicks in game */tab.Owner=box;if(box!=null&&box.Selected==null)box.Selected=tab;}
    if(c.ID!=0&&!mModalDialogWindow.Children.ContainsKey(c.ID)||c.ID!=0&&!native)mModalDialogWindow.Children[c.ID]=c;
    XmlNodeList kids=native?n.SelectNodes("prop[@name='Children']/object"):null;if(kids!=null&&kids.Count>0)Load(kids,native,c.Area.TopLeft.x,c.Area.TopLeft.y,c as TabContainer??box);}}
  private static Rect ReadRect(string text){string[] p=text.Split(',');return new Rect(float.Parse(p[0],System.Globalization.CultureInfo.InvariantCulture),float.Parse(p[1],System.Globalization.CultureInfo.InvariantCulture),float.Parse(p[2],System.Globalization.CultureInfo.InvariantCulture),float.Parse(p[3],System.Globalization.CultureInfo.InvariantCulture));}
  public void PointerPress(uint offset){WindowBase requested=Control(offset);if(requested==null)throw new Exception("No control "+offset.ToString("X"));float x=(requested.Area.TopLeft.x+requested.Area.Right)/2,y=(requested.Area.TopLeft.y+requested.Area.Bottom)/2;WindowBase hit=null;foreach(WindowBase c in mModalDialogWindow.Children.Values)if(c.Visible&&!c.IgnoreMouse&&x>=c.Area.TopLeft.x&&x<c.Area.Right&&y>=c.Area.TopLeft.y&&y<c.Area.Bottom&&(hit==null||c.Z>hit.Z))hit=c;if(hit!=requested)throw new Exception("Pointer intercepted for "+offset.ToString("X")+" by "+(hit==null?"none":hit.ID.ToString("X")));Button button=hit as Button;if(button!=null)button.Press();TabControl tab=hit as TabControl;if(tab!=null)tab.Press();}
  public void StartModal(){if(Script!=null)Script(this);if(mModalDialogWindow!=null)OnTriggerCancel();}protected virtual bool OnEnd(uint id){return true;}protected virtual void EndDialog(uint id){if(OnEnd(id))Dispose();}public virtual void OnTriggerCancel(){EndDialog(CancelID);}public virtual void OnTriggerOk(){EndDialog(OkayID);}public virtual void Dispose(){if(mModalDialogWindow==null)return;foreach(var child in mModalDialogWindow.Children.Values)child.Disposed=true;mModalDialogWindow.Disposed=true;mModalDialogWindow=null;}
 }
}
namespace Elanvr.OpenForBusiness{public static class UiFontGuard{public static void Prepare(Sims3.UI.WindowBase w){}}public static partial class ClothingOutfits{public static ClothingCategory? ChooseCategory(Sims3.Gameplay.Actors.Sim a,SimDescription d){return ClothingCategory.Everyday;}}}

namespace Elanvr.OpenForBusiness{public static class ClothingDiagnostics{public static System.Collections.Generic.List<string> Lines=new System.Collections.Generic.List<string>();public static void Record(string action,string stage,Sims3.Gameplay.Actors.Sim actor,Sims3.Gameplay.Abstracts.GameObject target){Lines.Add(action+": "+stage);}}}

// The separate 3D suite exercises the real viewer. Legacy suites isolate cart/selection behavior.
namespace Elanvr.OpenForBusiness{public sealed class ClothingSimPreview:System.IDisposable{public static int Outfits,Catalogs,LastCamera;public static SimOutfit LastOutfit;public static Sims3.SimIFace.CAS.CASAgeGenderFlags LastFlags;public ClothingSimPreview(Sims3.UI.WindowBase scene,Sims3.UI.WindowBase status){}public void Show(SimDescription source,SimOutfit outfit){Outfits++;LastOutfit=outfit;}public void ShowCatalog(SimDescription source,Sims3.SimIFace.CAS.CASAgeGenderFlags flags,ClothingCategory cat,System.Collections.Generic.IList<ClothingGarment> garments){Catalogs++;LastFlags=flags;}public void Camera(int mode){LastCamera=mode;}public void AdjustView(float yaw,float zoom){}public void Retire(SimOutfit outfit){if(outfit!=null)outfit.Uncache();}public void Dispose(){}public static void StopAll(){}}}

// Optional UI scaling boundary; legacy scenarios run at their original scale.
namespace Elanvr.OpenForBusiness {
 public static class TinyUIFixForTS3Integration
 {
  public delegate float FloatGetter();
  public static FloatGetter getUIScale=delegate{return 1f;};
 }
 public static class OFBUIScale
 {
  public static float Factor {get{float value=TinyUIFixForTS3Integration.getUIScale();return Single.IsNaN(value)||Single.IsInfinity(value)||value<=0?1f:value;}}
  public static float Pixels(float value){return value*Factor;}
  public static Sims3.SimIFace.Rect Design(float left,float top,float right,float bottom){float s=Factor;return new Sims3.SimIFace.Rect(left*s,top*s,right*s,bottom*s);}
  public static Sims3.SimIFace.Rect Center(float width,float height,float margin)
  {Sims3.SimIFace.Rect screen=Sims3.UI.UIManager.GetMainWindow().Area;float s=Factor; width*=s;height*=s;margin*=s;float x=Math.Max(margin,(screen.Width-width)/2),y=Math.Max(margin,(screen.Height-height)/2);return new Sims3.SimIFace.Rect(x,y,x+width,y+height);}
 }
}
