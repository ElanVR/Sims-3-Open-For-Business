using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay;
using Sims3.Gameplay.Core;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // The catalog uses the installed foundation panel's layout and native grid.
 // Scene input is consumed before reaching any native terrain/foundation tool.
 public static class AwningToolUI
 {
  private const uint Base=0xd0fb9000;
  private const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
  private static Window Main,Catalog;private static Layout CatalogLayout;private static bool Closing;
  private static BuildController Controller;
  private static WindowBase Icon,Roof,NativeFoundation,NativeCatalog,Middle,Mode;
  private static readonly List<Button> ExitButtons=new List<Button>();
  private static Button Toggle,NativeHand;private static bool HandSelected;
  private static AwningSceneInput Input;private static AwningMarker Marker;private static bool HoverValid,MarkerValid=true,HoverTraced;
  private static ExpandableCatalogGrid Expandable;
  private static ItemGrid Grid;
  // BuildController must know which catalog owns the middle puck. Keep the
  // product grids null: awning cells are tool styles, not native Buy products.
  private sealed class ContextLease {public FieldInfo Field;public object Before,Owned;}
  private static readonly List<ContextLease> Context=new List<ContextLease>();
  private static float ViewportWidth=-1;private static bool LayoutBusy;
  private static SceneMgrWindow Scene;
  private static bool Active,Dragging,Dirty,Pending,Erase,WasForwarding,Opening,OpenPending;
  private static int OpenEpoch;
  private static int Style,Level,DisplayLevel,X0,Z0,X1,Z1,Epoch;
  private static float Height;private static int PendingEpoch=-1;
  private static Lot Lot;
  private static uint Trigger;
  private static DateTime Next,NextPreview;
  private static readonly List<UIImage> Images=new List<UIImage>();
  private sealed class Visibility {public WindowBase Window;public bool Value;}
  private static readonly List<Visibility> Saved=new List<Visibility>();

  public static void Start()
  {
   if(Main!=null)return;Main=UIManager.GetMainWindow();
   if(Main!=null&&!Main.Disposed){Main.Tick+=Tick;UserToolUtils.BuildBuyGenericEvent+=NativeTool;World.OnUndoRedoStateChangeCallback+=AwningBuilder.NativeEdit;World.OnWallsChangedCallback+=WallsChanged;}
  }
  private static bool Shown(WindowBase window)
  {for(int n=0;window!=null&&n<32;n++,window=window.Parent)if(window.Disposed||!window.Visible)return false;return true;}
  private static Button Button(uint id){return Catalog==null?null:Catalog.GetChildByID(Base+id,true)as Button;}
  private static void Caption(string text)
  {if(Catalog==null||Catalog.Disposed)return;Text label=Catalog.GetChildByID(Base+0x11,true)as Text;if(label!=null){label.Caption=text;label.TooltipText=text;}}
  private static void Tick(WindowBase sender,UIEventArgs e)
  {
   if(!Bootstrap.Ready||DateTime.UtcNow<Next)return;Next=DateTime.UtcNow.AddMilliseconds(100);
   try{
    if(!BuildController.Active){if(Icon!=null){Close(false);DetachUI();AwningBuilder.ResetHistory();}return;}
    if(AwningBuilder.NeedsReconcile&&!Dragging&&UIManager.GetCaptureTarget(InputContext.kICMouse)==null){AwningBuilder.NeedsReconcile=false;Lot changed=LotManager.sActiveBuildBuyLot;BusinessBuildTools.Defer(delegate{AwningBuilder.Reconcile(changed);});}
    if(Icon==null||Icon.Disposed){DetachUI();Attach();}if(Icon==null)return;
    Icon.Visible=Shown(Roof);PositionIcon();
    if(!Active)return;
    if(UIManager.IsModal()){Close(true);return;}
    if(Lot!=LotManager.sActiveBuildBuyLot||Catalog==null||Catalog.Disposed||!Shown(Middle)||BuildController.GetCurrentCatalogWindow()!=Catalog){Close(false);return;}
    // Changing storeys cancels the current preview, but keeps the catalog open.
    int display=World.LotGetDisplayLevelInfo(Lot.LotId).mCurrent;
    if(display!=DisplayLevel){CancelDrag();DisplayLevel=display;Select();}
    if(Input!=null)Input.UpdateHistory(AwningBuilder.CanUndo,AwningBuilder.CanRedo);
    Resize();
    if(Scene!=null&&!Scene.ForwardingEventsToUserTools&&!Scene.IgnoreMouseFromCamera)Scene.StartForwardingEventsToUserTools();
    if(Input!=null&&Input.InScene&&!Scene.IgnoreMouseFromCamera){
     if(!Dragging){ScenePickArgs pick=Scene.GetPickArgs();RefreshHover(ref pick);}
     if(HoverValid||Dragging){Marker.Show(Lot,AwningDrag.Rectangle(X0,Z0,X1,Z1),Height,MarkerValid);Input.Cursor(Erase,MarkerValid);}
    }else{if(Marker!=null)Marker.Hide();if(!Dragging&&HoverValid)CancelDrag();}
    if((Dragging||HoverValid)&&Dirty&&!Pending&&DateTime.UtcNow>=NextPreview){Dirty=false;Pending=true;NextPreview=DateTime.UtcNow.AddMilliseconds(100);Schedule(false);}
   }catch(Exception ex){Bootstrap.Error("Awning.UI",ex);Close(true);DetachUI();Next=DateTime.UtcNow.AddSeconds(5);}
  }
  private static void Attach()
  {
   Roof=Main.GetChildByID(4105,true);WindowBase root=Roof;
   while(root!=null&&!(root is BuildController))root=root.Parent;Controller=root as BuildController;
   if(Controller==null)return;NativeFoundation=Controller.GetChildByID(697088,true);
   if(NativeFoundation==null)return;Middle=NativeFoundation.Parent;Mode=Controller.GetChildByID(115832448,true);
   Icon=UIManager.LoadLayoutAndAddToWindow(ResourceKey.CreateUILayoutKey("Elanvr.OpenForBusiness.Awning.Button",0),Roof.Parent).GetWindowByExportID(1);
   if(Icon==null)throw new InvalidOperationException("Falta el botón de toldos.");
   Toggle=Icon.GetChildByID(Base+1,true)as Button;Toggle.TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Toldos · Abren Negocios");Toggle.Click+=ToggleClick;Toggle.Visible=Toggle.Enabled=true;
  }
  private static void PositionIcon()
  {if(Roof==null||Roof.Disposed||Icon==null||Icon.Disposed)return;Rect r=Roof.Area;Icon.Area=new Rect(r.BottomRight.x,r.TopLeft.y,r.BottomRight.x+OFBUIScale.Pixels(41),r.TopLeft.y+OFBUIScale.Pixels(36));Icon.MoveToFront();}
  private static void ToggleClick(WindowBase sender,UIButtonClickEventArgs e)
  {
   e.Handled=true;if(Active){Close();return;}if(Opening||Closing||OpenPending)return;
   OpenPending=true;int request=++OpenEpoch,generation=Bootstrap.Generation;BuildController owner=Controller;
   BusinessBuildTools.Defer(delegate{
    if(request!=OpenEpoch)return;OpenPending=false;
    if(generation==Bootstrap.Generation&&object.ReferenceEquals(owner,Controller))Open();
   });
  }
  private static WindowBase FieldWindow(string name)
  {FieldInfo f=typeof(BuildController).GetField(name,Private);return f==null?null:f.GetValue(Controller)as WindowBase;}
  private static void Save(WindowBase window)
  {if(window==null||window.Disposed)return;foreach(Visibility v in Saved)if(v.Window==window)return;Saved.Add(new Visibility{Window=window,Value=window.Visible});}
  private static void Own(string name,object value)
  {
   FieldInfo field=typeof(BuildController).GetField(name,Private);
   if(field==null)throw new InvalidOperationException("Missing BuildController context: "+name);
   Context.Add(new ContextLease{Field=field,Before=field.GetValue(Controller),Owned=value});field.SetValue(Controller,value);
  }
  private static void ReleaseContext()
  {
   if(Controller!=null&&!Controller.Disposed){bool owned=BuildController.GetCurrentCatalogWindow()==Catalog;
    foreach(ContextLease lease in Context)if(object.ReferenceEquals(lease.Field.GetValue(Controller),lease.Owned)&&(owned||lease.Owned!=null))lease.Field.SetValue(Controller,owned?lease.Before:null);
   }
   Context.Clear();
  }
  private static void Hide(WindowBase window){Save(window);if(window!=null&&!window.Disposed)window.Visible=false;}
  private static void ExpandedChanged(){if(Controller!=null&&!Controller.Disposed)Controller.UpdateCatalogPreviewHeight();}
  private static void Open()
  {
   if(Active||Opening||Closing||!BuildController.Active||Controller==null||Controller.Disposed||UIManager.IsModal()||LotManager.sActiveBuildBuyLot==null)return;
   // Never detach an object the player has already picked up or is placing.
   if(World.HandToolGetObjectHeld()!=ObjectGuid.InvalidObjectGuid)return;
   Opening=true;
   try{
    BusinessBuildTools.Stop(false);
    MethodInfo cancel=typeof(BuildController).GetMethod("CancelCurrentTool",Private,null,new Type[]{typeof(bool)},null);
    MethodInfo show=typeof(BuildController).GetMethod("ShowMiddlePuck",Private);
    if(cancel==null||show==null||Middle==null||Mode==null)throw new InvalidOperationException("No se reconoce el catálogo nativo de Construir.");
    cancel.Invoke(Controller,new object[]{false});
    Lot=LotManager.sActiveBuildBuyLot;DisplayLevel=World.LotGetDisplayLevelInfo(Lot.LotId).mCurrent;
    NativeCatalog=BuildController.GetCurrentCatalogWindow();
    Saved.Clear();Save(Middle);Save(Mode);Save(NativeCatalog);Save(FieldWindow("mMiddlePuckBackButton"));Save(FieldWindow("mCollectionsTabHolder"));
    CatalogLayout=UIManager.LoadLayoutAndAddToWindow(ResourceKey.CreateUILayoutKey("Elanvr.OpenForBusiness.Awning.Catalog",0),Middle);
    Catalog=CatalogLayout.GetWindowByExportID(1)as Window;
    if(Catalog==null)throw new InvalidOperationException("Falta el catálogo de toldos.");
    OFBLayoutLocalization.Prepare(Catalog,"Elanvr.OpenForBusiness.Awning.Catalog");
    Expandable=Catalog.GetChildByID(Base+0x12,true)as ExpandableCatalogGrid;Grid=Expandable==null?null:Expandable.Grid;
    if(Grid==null)throw new InvalidOperationException("Falta la cuadrícula nativa de toldos.");
    if(Catalog.GetChildByID(Base+0x11,true)as Text==null||Button(0x23)==null)throw new InvalidOperationException("El catálogo de toldos tiene identificadores de control incompatibles.");
    ArrangeCatalog();
    Grid.ItemClicked+=Choose;Expandable.ExpandChanged+=ExpandedChanged;
    Expandable.Expanded=false;ViewportWidth=-1;
    for(int n=0;n<AwningCatalog.Styles.Length;n++)AddStyle(n);
    Button(0x23).Click+=DrawClick;
    Scene=UIManager.GetSceneWindow();if(Scene==null)throw new InvalidOperationException("Falta la vista de construcción.");WasForwarding=Scene.ForwardingEventsToUserTools;
    Marker=new AwningMarker(Main);
    Input=new AwningSceneInput(Scene,Down,Move,Up,CancelInput,CancelTool,Key);
    Input.LeaseHistory(Controller,delegate{History(false);},delegate{History(true);});
    Input.UpdateHistory(AwningBuilder.CanUndo,AwningBuilder.CanRedo);
    Input.LeaseNavigation(Controller,delegate{Close(true);});
    NativeHand=Controller.GetChildByID(740,true)as Button;if(NativeHand!=null){HandSelected=NativeHand.Selected;NativeHand.Selected=false;}
    foreach(uint id in new uint[]{740,741,742,743}){Button exit=Controller.GetChildByID(id,true)as Button;if(exit!=null){exit.Click+=HandClick;ExitButtons.Add(exit);}}
    Trigger=Main.AddTriggerHook("OKCancelDialog",TriggerActivationMode.kPermanent,30);Main.TriggerDown+=Key;
    // The native selection path hides the previous catalog, collapses its
    // grid, installs the new context, then opens the middle puck. Do likewise
    // without asking the C++ engine to run DeckFoundation or Roof placement.
    ExpandableCatalogGrid prior=typeof(BuildController).GetField("mCurrExpandableCatalogGrid",Private).GetValue(Controller)as ExpandableCatalogGrid;
    if(prior!=null)prior.Expanded=false;
    Own("mCurrentCatalogWindow",Catalog);Own("mCurrentCatalogGrid",null);Own("mCurrCatalogGrid",null);Own("mCurrExpandableCatalogGrid",Expandable);
    show.Invoke(Controller,new object[]{true});
    // Suppress every sibling catalog/decorative overlay during this lease.
    for(uint n=0;;n++){WindowBase sibling=Middle.GetChildByIndex(n);if(sibling==null)break;if(sibling!=Catalog)Hide(sibling);}
    Hide(FieldWindow("mCatalogPreviewPanelReshowWin"));Hide(FieldWindow("mCatalogProductFilter"));
    FieldInfo previewField=typeof(BuildController).GetField("mCatalogPreviewController",Private);
    object preview=previewField==null?null:previewField.GetValue(Controller);
    PropertyInfo previewWindow=preview==null?null:preview.GetType().GetProperty("CatalogPreviewWindow");
    if(previewWindow!=null)Hide(previewWindow.GetValue(preview,null)as WindowBase);
    Catalog.Area=OFBUIScale.Design(0,0,533,159);Catalog.ClickToFront=false;Catalog.Visible=true;Catalog.MoveToFront();
    Active=true;Erase=false;HoverTraced=false;Toggle.Selected=true;Select();Resize();ExpandedChanged();AwningBuilder.Reconcile(Lot);Scene.StartForwardingEventsToUserTools();
    // Native catalogs occupy x=0..width, overlapping Back at x=7..42.
    // Back must be the frontmost sibling, as in the native middle puck.
    WindowBase back=FieldWindow("mMiddlePuckBackButton");if(back!=null){back.Visible=true;back.MoveToFront();}
    Bootstrap.Trace("AWNING_CATALOG_OPEN; lot="+Lot.LotId+"; level="+DisplayLevel+"; styles="+Grid.Count);
   }catch(Exception ex){Bootstrap.Error("Awning.Catalog",ex);Close(true);}
   finally{Opening=false;}
  }
  private static void ArrangeCatalog()
  {
   WindowBase layer=Catalog.GetChildByID(Base+0x30,true);
   if(layer==null)throw new InvalidOperationException("Missing awning foreground layer");
   List<WindowBase> decoration=new List<WindowBase>();for(uint n=0;;n++){WindowBase child=Catalog.GetChildByIndex(n);if(child==null)break;if(child!=layer)decoration.Add(child);}
   foreach(WindowBase child in decoration){child.IgnoreMouse=true;child.ClickToFront=false;child.MoveToBack();}
   layer.ClickToFront=false;layer.MoveToFront();Expandable.MoveToFront();Grid.MoveToFront();
   WindowBase expand=Expandable.GetChildByID(174399709,true);if(expand!=null)expand.MoveToFront();
   foreach(uint id in new uint[]{0x23,0x11})Catalog.GetChildByID(Base+id,true).MoveToFront();
  }
  private static void AddStyle(int style)
  {
   WindowBase cell=UIManager.LoadLayout(ResourceKey.CreateUILayoutKey("BuildCatalogItem",0)).GetWindowByExportID(1);
   if(cell==null)throw new InvalidOperationException("Falta BuildCatalogItem.");
   Text name=cell.GetChildByID(33,true)as Text,price=cell.GetChildByID(34,true)as Text;
   if(name!=null)name.Caption=AwningCatalog.Styles[style];if(price!=null)price.Caption=EAText.GetMoneyString(AwningGrid.Price(style));
   cell.TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} · §{1} por casilla · arrastra para construir; Ctrl para borrar",AwningCatalog.Styles[style],AwningGrid.Price(style));
   Window image=cell.GetChildByID(32,true)as Window;ImageDrawable drawable=image==null?null:image.Drawable as ImageDrawable;
   if(drawable!=null){UIImage thumb=UIUtils.GetUIImageFromThumbnailKey(new ThumbnailKey(new ResourceKey(AwningCatalog.TileProducts[style],0x319e4f1d,0),ThumbnailSize.Medium));if(thumb!=null){Images.Add(thumb);drawable.Image=thumb;}}
   WindowBase cc=cell.GetChildByID(35,true);if(cc!=null)cc.Visible=false;
   Grid.AddItem(new ItemGridCellItem(cell,style));
  }
  private static void Resize()
  {
   if(Catalog==null||Grid==null||Middle==null||Scene==null||LayoutBusy)return;
   float width=Scene.Area.Width-Middle.Position.x-Middle.Parent.Position.x;
   if(Math.Abs(width-ViewportWidth)<.5f)return;
   LayoutBusy=true;try{
    bool expanded=Expandable.Expanded;Expandable.Expanded=false;
    // ResizeCatalogGrid includes the CURRENT panel width in its calculation.
    // Repeating it on its own output creates feedback through stretch anchors.
    // Start from the authored size only when the viewport actually changes.
    Catalog.Area=OFBUIScale.Design(0,0,533,159);
    BuildController.ResizeCatalogGrid(Grid,AwningCatalog.Styles.Length,Catalog,Middle as Window,true);
    if(expanded&&Grid.ItemRows>Expandable.ClosedNumRows)Expandable.Expanded=true;
    Text label=Catalog.GetChildByID(Base+0x11,true)as Text;if(label!=null)label.Area=new Rect(OFBUIScale.Pixels(111),OFBUIScale.Pixels(139),Math.Max(OFBUIScale.Pixels(170),Catalog.Area.Width-OFBUIScale.Pixels(20)),OFBUIScale.Pixels(158));
    ViewportWidth=width;ExpandedChanged();
   }finally{LayoutBusy=false;}
  }
  private static void Choose(ItemGrid sender,ItemGridCellClickEvent e)
  {if(e.mButton!=MouseKeys.kMouseLeft||!(e.mTag is int))return;CancelDrag();Style=(int)e.mTag;Erase=false;Select();}
  private static void Select()
  {if(Grid==null)return;Grid.SelectedItem=Style;Button draw=Button(0x23);draw.Depressed=draw.Highlighted=false;draw.Selected=true;Caption(global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} · §{1} por casilla · arrastra; Ctrl para borrar",AwningCatalog.Styles[Style],AwningGrid.Price(Style)));}
  private static void DrawClick(WindowBase sender,UIButtonClickEventArgs e){e.Handled=true;CancelDrag();Erase=false;Select();}
  private static bool Pick(ref ScenePickArgs e,out int x,out int z,out float height)
  {
   x=z=0;height=0;if(Lot==null||Lot!=LotManager.sActiveBuildBuyLot)return false;Vector3 hit=Vector3.Zero;
   bool floor=World.PickFloorAtWindowPoint(e.mX,e.mY,ref hit);
   if(!floor){if(e.mObjectType==ScenePickObjectType.None)return false;hit=e.mWorldPos;}
   height=World.GetLevelHeight(hit.x,hit.z,DisplayLevel);Vector3 camera=CameraController.GetPosition();float px,pz;
   if(!AwningDrag.Project(camera.x,camera.y,camera.z,hit.x,hit.y,hit.z,height,out px,out pz))return false;
   Vector3 point=new Vector3(px,height,pz);LotLocation location=LotLocation.Invalid;
   if(World.GetLotLocation(point,ref location)!=Lot.LotId)return false;
   Vector3 local=AwningBuilder.Local(Lot,point);x=AwningDrag.Snap(local.x);z=AwningDrag.Snap(local.z);return true;
  }
  private static void RefreshHover(ref ScenePickArgs e)
  {
   int x,z;float height;if(!Pick(ref e,out x,out z,out height)){if(HoverValid)CancelDrag();MarkerValid=false;Input.Cursor(Erase,false);return;}
   if(!HoverTraced){HoverTraced=true;Bootstrap.Trace("AWNING_CURSOR_READY; cell="+x+","+z+"; plane="+height+"; level="+DisplayLevel);}
   bool erase=e.mMouseEvent==null?Erase:(e.mMouseEvent.Modifiers&Modifiers.kModifierMaskControl)!=0;
   if(!HoverValid||x!=X1||z!=Z1||Level!=DisplayLevel||erase!=Erase){Epoch++;X0=X1=x;Z0=Z1=z;Level=DisplayLevel;Height=height;HoverValid=Dirty=true;MarkerValid=true;Erase=erase;}
  }
  private static bool Down(WindowBase sender,ref ScenePickArgs e)
  {
   if(!Active||e.mMouseEvent==null||e.mMouseEvent.MouseKey!=MouseKeys.kMouseLeft)return false;
   int x,z;float height;bool ok=Pick(ref e,out x,out z,out height);
   Bootstrap.Trace("AWNING_INPUT_DOWN; pick="+ok+"; pixels="+e.mX+","+e.mY+"; type="+e.mObjectType+"; world="+e.mWorldPos+"; forwarding="+Scene.ForwardingEventsToUserTools+"; level="+DisplayLevel);
   if(!ok){MarkerValid=false;Caption(global::Elanvr.OpenForBusiness.OFBLocalization.Text("No se pudo situar el cursor dentro del solar. Diagnóstico guardado."));return true;}
   Epoch++;Level=DisplayLevel;Height=height;X0=X1=x;Z0=Z1=z;Erase=(e.mMouseEvent.Modifiers&Modifiers.kModifierMaskControl)!=0;
   Dragging=true;HoverValid=false;MarkerValid=true;Dirty=true;return true;
  }
  private static bool Move(WindowBase sender,ref ScenePickArgs e)
  {
   if(!Active)return false;if(!Dragging){RefreshHover(ref e);return true;}
   // Capture, not the move event's modifier mask, owns the drag lifetime.
   int x,z;float height;if(Pick(ref e,out x,out z,out height)&&(x!=X1||z!=Z1)){X1=x;Z1=z;Dirty=true;}return true;
  }
  private static bool Up(WindowBase sender,ref ScenePickArgs e)
  {
   if(!Active||e.mMouseEvent==null||e.mMouseEvent.MouseKey!=MouseKeys.kMouseLeft)return false;if(!Dragging){Bootstrap.Trace("AWNING_INPUT_UP; ignored=no-drag");return true;}
   int x,z;float height;if(!Pick(ref e,out x,out z,out height)||Level!=DisplayLevel){CancelDrag();return true;}
   Bootstrap.Trace("AWNING_INPUT_UP; commit=true; cell="+x+","+z);X1=x;Z1=z;Dragging=Dirty=false;Epoch++;Schedule(true);Erase=(e.mMouseEvent.Modifiers&Modifiers.kModifierMaskControl)!=0;X0=X1;Z0=Z1;HoverValid=true;return true;
  }
  private static void Schedule(bool commit)
  {
   AwningRectangle r=AwningDrag.Rectangle(X0,Z0,X1,Z1);int epoch=Epoch,generation=Bootstrap.Generation,style=Style,level=Level,display=DisplayLevel;
   float height=Height;bool erase=Erase;Lot lot=Lot;
   if(!commit)PendingEpoch=epoch;
   if(commit)Caption(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Construyendo · {0} × {1}",r.Width,r.Depth));
   BusinessBuildTools.Defer(delegate{
    if(!commit&&PendingEpoch==epoch){Pending=false;PendingEpoch=-1;}
    // Mouse-up confirms an immutable edit. A later click, category change or Esc
    // must not silently discard it. Unconfirmed previews remain cancellable.
    if(generation!=Bootstrap.Generation||lot==null||lot!=LotManager.sActiveBuildBuyLot||!BuildController.Active)return;
    if(!commit&&(!Active||epoch!=Epoch||display!=DisplayLevel))return;
    try{
     Dictionary<string,AwningCell> before=AwningBuilder.Read(lot,level),next;string error;
     if(!AwningGrid.Change(before,r.X0,r.Z0,r.X1,r.Z1,level,style,height,erase,out next,out error)){AwningBuilder.ClearPreview();MarkerValid=false;if(Active)Caption(error);return;}
     if(commit){bool ok=AwningBuilder.Commit(lot,level,before,next,out error);if(Active)Caption(ok?(erase?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Toldo borrado"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Toldo construido"))+" · "+r.Width+" × "+r.Depth:error);Bootstrap.Trace("AWNING_STROKE; lot="+lot.LotId+"; level="+level+"; rect="+r.X0+","+r.Z0+","+r.X1+","+r.Z1+"; erase="+erase+"; ok="+ok+"; error="+error);}
     else{int charge=Sims3.UI.Responder.Instance.BuildModel.NoCharge()?0:AwningGrid.Value(next)-AwningGrid.Value(before);string quote=AwningBuilder.ShowPreview(lot,level,next,charge);MarkerValid=quote.StartsWith("§");Caption(r.Width+" × "+r.Depth+" · "+quote);}
    }catch(Exception ex){AwningBuilder.ClearPreview();if(Active)Caption(global::Elanvr.OpenForBusiness.OFBLocalization.Text("No se pudo completar el toldo. Diagnóstico guardado."));Bootstrap.Error("Awning.Tool",ex);}
   });
  }
  private static void CancelDrag(){Epoch++;Dragging=HoverValid=Dirty=Pending=false;PendingEpoch=-1;if(Input!=null)Input.Release();if(Marker!=null)Marker.Hide();BusinessBuildTools.Defer(AwningBuilder.ClearPreview);}
  private static void CancelInput(){CancelDrag();Select();}
  private static void CancelTool(){if(Dragging)CancelInput();else Close();}
  private static void HandClick(WindowBase sender,UIButtonClickEventArgs e){Button hand=NativeHand;Close(true);if(sender.ID!=740&&hand!=null&&!hand.Disposed)hand.Selected=false;}
  private static void Key(WindowBase sender,UITriggerEventArgs e)
  {
   if(!Active)return;
   if(e.TriggerCode==0x0255000b||e.TriggerCode==0x0255000c||e.TriggerCode==0x02550016||e.TriggerCode==0x02550019){Close(true);return;}
   if(e.TriggerCode==39129088||e.TriggerCode==39129089){e.Handled=true;History(e.TriggerCode==39129089);return;}
   if(e.TriggerCode==69926913||e.TriggerCode==39129091){e.Handled=true;CancelTool();}
  }
  private static void History(bool redo)
  {CancelDrag();int generation=Bootstrap.Generation;Lot lot=Lot;BusinessBuildTools.Defer(delegate{if(generation==Bootstrap.Generation&&lot==LotManager.sActiveBuildBuyLot){string result=AwningBuilder.History(redo);if(Active)Caption(result);}});}
  private static void WallsChanged(object sender,World.WallsEventArgs e)
  {Lot lot=LotManager.sActiveBuildBuyLot;if(lot!=null&&e.LotId==lot.LotId)AwningBuilder.NativeEdit(sender,e);}
  private static void NativeTool(object sender,UserToolUtils.BuildBuyGenericEventArgs e)
  {if(Active&&!Opening&&(e.FuncID==1||e.FuncID==2||e.FuncID==4))Close(BuildController.GetCurrentCatalogWindow()==Catalog);}
  public static void Close(){Close(true);}
  private static void Cleanup(string stage,Sims3.Gameplay.Function action)
  {try{action();}catch(Exception ex){Bootstrap.Error("Awning.Close."+stage,ex);}}
  private static void Close(bool restoreShell)
  {
   OpenEpoch++;OpenPending=false;if(Closing)return;Closing=true;
   Window panel=Catalog;Layout layout=CatalogLayout;
   bool same=BuildController.Active&&Controller!=null&&!Controller.Disposed&&(BuildController.GetCurrentCatalogWindow()==panel||Context.Count==0&&BuildController.GetCurrentCatalogWindow()==NativeCatalog);
   // Hide immediately, but keep the hierarchy alive until callbacks, grids and
   // BuildController references have been released. RemoveChild deregisters
   // native controls; detached/pooled wrappers cannot be used for later cleanup.
   Active=false;
   Cleanup("Hide",delegate{if(panel!=null&&!panel.Disposed)panel.Visible=false;});
   try{
    Cleanup("Trace",delegate{if(panel!=null)Bootstrap.Trace("AWNING_CATALOG_CLOSE; restoreShell="+restoreShell+"; same="+same+"; contextLeases="+Context.Count);});
    Cleanup("Preview",CancelDrag);
    Cleanup("Toggle",delegate{if(Toggle!=null&&!Toggle.Disposed)Toggle.Selected=false;});
    AwningSceneInput input=Input;Input=null;Cleanup("Input",delegate{if(input!=null)input.Dispose();});
    AwningMarker marker=Marker;Marker=null;Cleanup("Marker",delegate{if(marker!=null)marker.Dispose();});
    foreach(Button exit in ExitButtons)Cleanup("ExitButton",delegate{if(!exit.Disposed)exit.Click-=HandClick;});ExitButtons.Clear();
    Cleanup("Hand",delegate{if(NativeHand!=null&&!NativeHand.Disposed&&restoreShell)NativeHand.Selected=HandSelected;});NativeHand=null;
    Cleanup("Scene",delegate{if(Scene!=null&&!Scene.Disposed&&!WasForwarding&&GameStates.IsLiveState&&Scene.ForwardingEventsToUserTools)Scene.StartForwardingEventsToGame();});Scene=null;
    Cleanup("Triggers",delegate{if(Main!=null&&!Main.Disposed){Main.TriggerDown-=Key;if(Trigger!=0)Main.RemoveTriggerHook(Trigger);}});Trigger=0;
    Cleanup("Collapse",delegate{if(Expandable!=null&&!Expandable.Disposed){Expandable.ExpandChanged-=ExpandedChanged;Expandable.Expanded=false;}});
    Cleanup("Context",ReleaseContext);Cleanup("PreviewHeight",ExpandedChanged);ViewportWidth=-1;
    Cleanup("Grid",delegate{if(Grid!=null&&!Grid.Disposed){Grid.ItemClicked-=Choose;Grid.Clear();}});Grid=null;Expandable=null;
    // BuildController.Unload owns its hierarchy solely through Layout. A native
    // layout shutdown can invalidate a window without zeroing its managed
    // WinHandle. Do not detach or Dispose that stale WindowBase afterwards.
    Catalog=null;CatalogLayout=null;
    Cleanup("LayoutShutdown",delegate{if(layout!=null)layout.Shutdown();});
    Cleanup("LayoutDispose",delegate{if(layout!=null)layout.Dispose();});
    foreach(UIImage image in Images)Cleanup("Image",image.Dispose);Images.Clear();
    foreach(Visibility v in Saved)Cleanup("Visibility",delegate{if(v.Window!=null&&!v.Window.Disposed&&same&&(restoreShell||v.Window!=Middle&&v.Window!=Mode))v.Window.Visible=v.Value;});
   }finally{Catalog=null;CatalogLayout=null;Context.Clear();Saved.Clear();NativeCatalog=null;Lot=null;Closing=false;}
  }
  private static void DetachUI()
  {OpenEpoch++;OpenPending=false;if(Toggle!=null&&!Toggle.Disposed)Toggle.Click-=ToggleClick;if(Icon!=null&&!Icon.Disposed)Icon.Dispose();Icon=Roof=NativeFoundation=Middle=Mode=null;Toggle=null;Controller=null;}
  public static void Stop()
  {Close(false);DetachUI();if(Main!=null&&!Main.Disposed)Main.Tick-=Tick;Main=null;UserToolUtils.BuildBuyGenericEvent-=NativeTool;World.OnUndoRedoStateChangeCallback-=AwningBuilder.NativeEdit;World.OnWallsChangedCallback-=WallsChanged;AwningBuilder.Stop();}
 }
}
