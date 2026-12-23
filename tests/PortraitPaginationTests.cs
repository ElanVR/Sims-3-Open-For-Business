using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.CAS;
using Sims3.UI;
class PortraitPaginationTests
{
 static int checks;
 static void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;}
 static void Main(){
  PortraitHost.sBusiness=new BusinessData();for(ulong id=1;id<=9;id++){PortraitHost.sBusiness.Customer(id);SimDescription.All[id]=new SimDescription{id=id};}
  PortraitHost.sBusiness.Customers.Add(new CustomerData{SimId=1});PortraitHost.sBusiness.Customers.Add(new CustomerData{SimId=0});
  for(int page=0;page<3;page++){PortraitHost.Draw(page);int count=page==2?1:4;Check(PortraitHost.Rows.Count==count,"unique customers and exact last page");for(int n=0;n<count;n++){ulong expected=(ulong)(page*4+n+1);Check(PortraitHost.Rows[n]==expected,"page indexing");Check(PortraitHost.Painted((uint)(0x220+n))==expected,"new portrait actually repainted, not just assigned");}}
  Check(PortraitHost.sPage==2,"no fourth page from duplicate customer records");PortraitHost.Draw(50);Check(PortraitHost.sPage==2,"clamp after customer count changes");PortraitHost.Draw(0);Check(PortraitHost.Painted(0x220)==1,"backward paging repaints");
  SimDescription.All.Remove(99);PortraitHost.Load(0x220,99);Check(PortraitHost.Painted(0x220)==0,"missing Sim clears old portrait");SimDescription.All[99]=new SimDescription{id=99};UIUtils.Fail=true;PortraitHost.Load(0x220,99);Check(PortraitHost.Painted(0x220)==0,"failed thumbnail stays empty");UIUtils.Fail=false;PortraitHost.Load(0x220,99);Check(PortraitHost.Painted(0x220)==99,"failed thumbnail retries on next update");
  UIImage old=PortraitHost.Image(0x220);PortraitHost.Load(0x220,2);Check(old.Disposed,"replaced thumbnail disposed");int calls=UIUtils.Calls;PortraitHost.Load(0x220,2);Check(UIUtils.Calls==calls,"unchanged portrait avoids loading every tick");
  PortraitHost.Visitors.Add(9);PortraitHost.Draw(0);Check(PortraitHost.Rows[0]==9,"currently shopping visitor first, even when last in historical list");PortraitHost.Visitors.Clear();PortraitHost.Draw(0);Check(PortraitHost.Rows[0]==1,"historical ordering restores after visitor leaves");
  Console.WriteLine(checks+" portrait pagination assertions passed (production draw/photo methods; simulated native repaint contract)");
 }
}
namespace Elanvr.OpenForBusiness
{
 public static partial class PortraitHost
 {
  public static HashSet<ulong> Visitors=new HashSet<ulong>();static bool Visiting(ulong id){return Visitors.Contains(id);}
  static int sView=3;public static int sPage;static ulong sSelected;public static BusinessData sBusiness;
  public static readonly List<ulong> Rows=new List<ulong>();static readonly Dictionary<uint,UIImage> Photos=new Dictionary<uint,UIImage>();static readonly Dictionary<uint,ulong> PhotoIds=new Dictionary<uint,ulong>();static readonly Dictionary<uint,WindowBase> Controls=new Dictionary<uint,WindowBase>();
  static WindowBase Child(uint id){WindowBase w;if(!Controls.TryGetValue(id,out w)){w=id>=0x220&&id<0x224?(WindowBase)new Window():new Button();Controls[id]=w;}return w;}
  static Button Button(uint id){return Child(id)as Button;}static void Visible(uint id,bool show){Child(id).Visible=show;}
  public static void Draw(int page){sPage=page;Rows.Clear();DrawPeople();}
  public static void Load(uint slot,ulong id){Photo(slot,id);}public static ulong Painted(uint slot){return ((Window)Child(slot)).PaintedId;}public static UIImage Image(uint slot){return ((ImageDrawable)((Window)Child(slot)).Drawable).Image;}
 }
}
namespace Sims3.Gameplay.CAS{public class SimDescription{public ulong id;public string FullName="Customer";public static Dictionary<ulong,SimDescription> All=new Dictionary<ulong,SimDescription>();public static SimDescription Find(ulong id){SimDescription d;return All.TryGetValue(id,out d)?d:null;}public ulong GetThumbnailKey(Sims3.SimIFace.ThumbnailSize size,int index){return id;}}}
namespace Sims3.SimIFace{public enum ThumbnailSize{Large}}
namespace Sims3.UI
{
 public class UIImage{public ulong Id;public bool Disposed;public void Dispose(){Disposed=true;}}
 public class ImageDrawable{public UIImage Image;}
 public class WindowBase{public bool IgnoreMouse,Visible;public string TooltipText;}
 public class Window:WindowBase{public object Drawable=new ImageDrawable();public ulong PaintedId;public void Invalidate(){UIImage im=((ImageDrawable)Drawable).Image;PaintedId=im==null?0:im.Id;}}
 public class Button:WindowBase{public bool Selected,Enabled;}
 public static class UIUtils{public static bool Fail;public static int Calls;public static UIImage GetUIImageFromThumbnailKey(ulong key){Calls++;return Fail?null:new UIImage{Id=key};}}
}
