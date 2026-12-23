using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay.Actors;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.Hud;
namespace Elanvr.OpenForBusiness
{
 // Scoped to the selected, registered Servo. Use the native, already-scaled
 // control areas instead of assuming a pixel size or changing HUD resources.
 public static class WorkbenchServoHud
 {
  private sealed class Row
  {
   public WindowBase Root,Reference,Size,Back,Front,Arrows;public Text Text;
   public Rect Area,AppliedArea;public bool Visible;public string Caption,AppliedCaption;
   public WindowBase.CreateTooltipCallback OriginalTip,Tip;public bool Synthetic;
   public object OriginalTag;public bool Tagged,Dragging;
  }
  // The native need tooltip («MotivesTooltip» layout, export 1, as MotiveTooltip builds it) with the Servo need's
  // name, description and icons; the description grows the window exactly as MotiveTooltip does.
  private sealed class NeedTip:Tooltip
  {
   public NeedTip(string name,string description,ResourceKey icon,ResourceKey overlay):base("MotivesTooltip",1)
   {
    if(TooltipWindow==null)return;
    Text title=TooltipWindow.GetChildByID(118336512,true)as Text;if(title!=null)title.Caption=name;
    Text text=TooltipWindow.GetChildByID(118336513,true)as Text;float height=text==null?0:text.Area.Height;if(text!=null)text.Caption=description;
    Icon(118336514,icon);Icon(118336515,overlay);
    if(text==null)return;text.AutoSize(true);float grow=text.Area.Height-height;if(grow<=0)return;
    Rect area=mTooltipWindow.Area;area.Height+=grow;mTooltipWindow.Area=area;
    WindowBase inner=TooltipWindow.GetChildByID(118336516,true);if(inner!=null){area=inner.Area;area.Height+=grow;inner.Area=area;}
   }
   private void Icon(uint id,ResourceKey key)
   {
    Window window=TooltipWindow.GetChildByID(id,true)as Window;if(window==null)return;
    if(key==ResourceKey.kInvalidResourceKey){window.Visible=false;return;}
    ImageDrawable image=window.Drawable as ImageDrawable;if(image!=null){image.Image=UIManager.LoadUIImage(key);window.Invalidate();}
   }
  }
  // Native need tooltips show two example pictures (MotiveIconPNGKey [n,0] in 118336514, the right one, and [n,1] in
  // 118336515, the left one). Energía: the Plumbot battery pictures (EP11) when installed, else the native Energy ones.
  // Entorno: TS3 has no environment need; the pictures of the native environment moodlets, «Nicely Decorated» on the
  // left and «Dirty Surroundings» on the right (it rises with decoration, falls with dirt).
  private static ResourceKey Png(string name){ResourceKey key=ResourceKey.CreatePNGKey(name,0);return World.ResourceExists(key)?key:ResourceKey.kInvalidResourceKey;}
  private static void PowerIcons(out ResourceKey icon,out ResourceKey overlay)
  {icon=Png("motivebattery_robot1");overlay=Png("motivebattery_robot2");if(icon==ResourceKey.kInvalidResourceKey){icon=Png("motiveenergy1");overlay=Png("motiveenergy2");}}
  private static ResourceKey Thumb(Sims3.Gameplay.ActorSystems.BuffNames name)
  {
   try{Sims3.Gameplay.ActorSystems.BuffInstance buff;if(Sims3.Gameplay.ActorSystems.BuffManager.BuffDictionary.TryGetValue((ulong)name,out buff)&&buff!=null)return buff.ThumbKey;}
   catch(Exception){}
   return ResourceKey.kInvalidResourceKey;
  }
  private static void RoomIcons(out ResourceKey right,out ResourceKey left)
  {left=Thumb(Sims3.Gameplay.ActorSystems.BuffNames.NicelyDecorated);right=Thumb(Sims3.Gameplay.ActorSystems.BuffNames.DirtySurroundings);}
  private static Tooltip NativeTip(WindowBase anchorRoot,string name,string description,ResourceKey icon,ResourceKey overlay,ref Vector2 position)
  {
   NeedTip tip=new NeedTip(name,description,icon,overlay);if(tip.TooltipWindow==null)return null;
   // Same anchor as MotivesPanel.CreateMotiveTooltip: the panel's tooltip anchor window, tooltip bottom on its bottom.
   WindowBase anchor=anchorRoot==null?null:anchorRoot.GetChildByID(7331280,true);
   if(anchor!=null&&anchor.Parent!=null){position=anchor.Parent.WindowToScreen(new Vector2(anchor.Area.TopLeft.x,anchor.Area.BottomRight.y));position.y-=tip.TooltipWindow.Area.Height;}
   return tip;
  }
  public const string PowerText="La batería del Servo. Se va descargando con el tiempo; cuando está muy baja, el Servo va a recargarse. Si se agota del todo, se apaga y alguien tiene que volver a encenderlo.";
  public const string RoomText="Lo agradable que es el lugar donde está el Servo. Sube con una buena decoración y baja con la suciedad.";
  // testingcheats: the native bar handlers capture the mouse; with the row's MotiveID tag removed they change nothing,
  // and this handler sets the Servo's Power from the same bar fraction (Bar() draws -100..100 over the bar width).
  private static void Drag(WindowBase sender,UIMouseEventArgs e)
  {
   try{
    if(Model==null||!Model.CheatsEnabled||UIManager.GetCaptureTarget(InputContext.kICMouse)!=sender)return;
    Row power=null;foreach(Row row in Rows)if(row.Dragging&&row.Reference==sender)power=row;if(power==null)return;
    float fraction=Math.Min(1f,Math.Max(0f,e.MousePosition.x/sender.Area.Width));
    if(WorkbenchServoNeeds.SetPower(Sim.ActiveActor,fraction*200-100))Next=DateTime.MinValue;
   }catch(Exception ex){Bootstrap.Error("Servo.HudDrag",ex);}
  }
  private static Window Main;private static IHudModel Model;private static Sim Selected;private static int Layout=-2;
  private static readonly List<Row> Rows=new List<Row>();private static DateTime Next;
  private static WindowBase.CreateTooltipCallback GetTip(WindowBase window)
  {PropertyInfo property=typeof(WindowBase).GetProperty("CreateTooltipCallbackFunction",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);return property==null?null:property.GetValue(window,null)as WindowBase.CreateTooltipCallback;}
  public static void Start()
  {
   if(Main!=null)return;Main=UIManager.GetMainWindow();if(Main==null||Main.Disposed){Main=null;return;}
   Model=Responder.Instance.HudModel;Main.Tick+=Tick;if(Model!=null){Model.SimChanged+=Changed;Model.SimMotivesChanged+=MotivesChanged;}Next=DateTime.MinValue;
  }
  private static void Changed(ObjectGuid id){Restore();Next=DateTime.MinValue;Refresh();}
  private static void MotivesChanged(SimInfo info){Refresh();}
  private static void Tick(WindowBase sender,UIEventArgs e){if(DateTime.UtcNow<Next)return;Next=DateTime.UtcNow.AddMilliseconds(200);try{Refresh();}catch(Exception ex){Restore();Bootstrap.Error("Servo.Hud",ex);}}
  private static bool Attach()
  {
   WindowBase first=Main.GetChildByID(117300736,true);if(first==null||first.Disposed||first.Parent==null)return false;WindowBase panel=first.Parent;
   // Validate the whole native contract before changing any one control.
   List<Row> found=new List<Row>();for(int n=0;n<6;n++){
    WindowBase root=panel.GetChildByID((uint)(117300736+n),true);if(root==null||root.Disposed)return false;
    Row row=new Row{Root=root,Area=root.Area,AppliedArea=root.Area,Visible=root.Visible,Text=root.GetChildByID(117309440,true)as Text,Reference=root.GetChildByID(117300994,true),Size=root.GetChildByID(117300995,true),Back=root.GetChildByID(117300997,true),Front=root.GetChildByID(117300996,true),Arrows=root.GetChildByID(117301504,true)};
    if(row.Text==null||row.Reference==null||row.Size==null||row.Back==null||row.Front==null||row.Arrows==null)return false;row.Caption=row.Text.Caption;row.OriginalTip=GetTip(row.Reference);found.Add(row);
   }
   Rows.AddRange(found);return true;
  }
  // HudModel.GetMotives: the real occult's own need replaces one native row (vampire thirst row 0, mermaid hydration
  // row 4, evolved alien brain power row 2), in the same order of checks. That row stays native and visible (0.38.43,
  // «Sumar la del oculto»). Power and Environment use the first two rows left whose native need is a full, frozen base
  // need of the Servo; Fun and Social keep their native rows.
  private static int OccultRow(Sim sim)
  {Sims3.Gameplay.CAS.SimDescription d=sim.SimDescription;if(d==null)return -1;if(d.YoungAdultOrAbove&&d.IsVampire)return 0;if(d.IsMatureMermaid)return 4;if(d.IsAlienEvolved)return 2;return -1;}
  private static void Bar(Row row,float value)
  {
   Rect area=row.Size.Area;float fraction=(WorkbenchServoRules.Clamp(value)+100)/200;
   area.Set(area.TopLeft.x,area.TopLeft.y,area.TopLeft.x+row.Reference.Area.Width*fraction,area.BottomRight.y);row.Size.Area=area;
   uint color=value< -33?0xffd64b36u:value<33?0xffd9c958u:0xff65bb36u;row.Front.ShadeColor=new Color(color);row.Arrows.Visible=false;row.Synthetic=true;
  }
  private static void Refresh()
  {
   Sim sim=Sim.ActiveActor;WorkbenchServoState state=WorkbenchServoNeeds.Find(sim);
   if(!Bootstrap.Ready||ModRemoval.InProgress||sim==null||state==null){if(Rows.Count>0)Restore();return;}
   int occult=OccultRow(sim);
   if(Selected!=sim||Layout!=occult||Rows.Count!=6||Rows[0].Root.Disposed){Restore();if(!Attach())return;Selected=sim;Layout=occult;}
   List<int> pool=new List<int>(new int[]{2,4,0,1});pool.Remove(occult);int powerRow=pool[0],environmentRow=pool[1];
   List<int> order=new List<int>(new int[]{powerRow,5,3,environmentRow});if(occult>=0)order.Add(occult);
   ulong[] names={WorkbenchUseCatalog.Power,WorkbenchUseCatalog.Fun,WorkbenchUseCatalog.Social,WorkbenchUseCatalog.Environment};
   for(int n=0;n<6;n++)if(!order.Contains(n))Rows[n].Root.Visible=false;
   for(int n=0;n<order.Count;n++){
    Row row=Rows[order[n]];row.AppliedArea=Rows[n].Area;row.Root.Area=row.AppliedArea;row.Root.Visible=true;
    if(n<4){row.AppliedCaption=WorkbenchUseCatalog.Text(names[n]);row.Text.Caption=row.AppliedCaption;}
   }
   // Power (mod state, written to the native battery need) and Environment are drawn on full, frozen base-need rows.
   Bar(Rows[powerRow],state.Power);Bar(Rows[environmentRow],state.Environment);
   WindowBase panel=Rows[0].Root.Parent;
   foreach(int index in new[]{powerRow,environmentRow}){Row row=Rows[index];bool power=index==powerRow;
    if(!row.Tagged){row.OriginalTag=row.Reference.Tag;row.Reference.Tag=null;row.Tagged=true;}
    if(power&&!row.Dragging){row.Reference.MouseMove+=Drag;row.Dragging=true;}
    if(row.Tip==null){row.Tip=delegate(Vector2 mouse,WindowBase parent,ref Vector2 position){
     if(WorkbenchServoNeeds.Find(Sim.ActiveActor)==null||Selected!=Sim.ActiveActor)return null;
     ResourceKey icon,overlay;if(power)PowerIcons(out icon,out overlay);else RoomIcons(out icon,out overlay);
     return NativeTip(panel,row.AppliedCaption,OFBLocalization.Text(power?PowerText:RoomText),icon,overlay,ref position);};
     row.Reference.CreateTooltipCallbackFunction=row.Tip;}}
  }
  private static bool Same(Rect a,Rect b){return a.TopLeft==b.TopLeft&&a.BottomRight==b.BottomRight;}
  private static void Restore()
  {
   foreach(Row row in Rows){if(row.Root==null||row.Root.Disposed)continue;if(Same(row.Root.Area,row.AppliedArea))row.Root.Area=row.Area;
    row.Root.Visible=row.Visible;
    if(row.Text!=null&&!row.Text.Disposed&&row.Text.Caption==row.AppliedCaption)row.Text.Caption=row.Caption;
    if(row.Reference!=null&&!row.Reference.Disposed&&row.Tip!=null&&GetTip(row.Reference)==row.Tip)row.Reference.CreateTooltipCallbackFunction=row.OriginalTip;
    if(row.Synthetic&&row.Arrows!=null&&!row.Arrows.Disposed)row.Arrows.Visible=true;
    if(row.Reference!=null&&!row.Reference.Disposed){if(row.Tagged)row.Reference.Tag=row.OriginalTag;if(row.Dragging)row.Reference.MouseMove-=Drag;}
   }Rows.Clear();Selected=null;Layout=-2;
  }
  public static void Stop(){Restore();if(Main!=null&&!Main.Disposed)Main.Tick-=Tick;if(Model!=null){Model.SimChanged-=Changed;Model.SimMotivesChanged-=MotivesChanged;}Main=null;Model=null;Next=DateTime.MinValue;}
 }
}
