using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.Hud;
namespace Elanvr.OpenForBusiness
{
 public static class BusinessHud
 {
  private const uint Base=0xD0FB1000;
  private static Window sMain;private static WindowBase sRoot;private static IHudModel sModel;
  private static UICategory sCategory;private static ulong sClicked;private static DateTime sClickAt;
  private static Sim sActor;private static BusinessData sBusiness;private static bool sExpanded,sCollapsed,sBusy,sFailed;
  private static int sView,sPage,sTab,sBadgePage,sPuck;private static ulong sSelected;private static DateTime sNext;
  private static readonly Dictionary<uint,UIImage> Photos=new Dictionary<uint,UIImage>();
  private static readonly Dictionary<uint,ulong> PhotoIds=new Dictionary<uint,ulong>();
  private static readonly List<ulong> Rows=new List<ulong>();
  private static readonly int[] IconViews={3,2,1,0,4};
  private static readonly uint[] IconArt={0xabba0029,0xabba0026,0xabba0028,0xabba0023,0xabba0021,0xabba8010};
  private static string[] Jobs { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ventas"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Caja"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Reposición"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Limpieza"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Fabricación"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cocina"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Estilismo"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Gerente"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Camarero"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Recepción")}; } }
  public static void Start(){if(sMain!=null||sFailed)return;sMain=UIManager.GetMainWindow();if(sMain==null||sMain.Disposed){sMain=null;return;}WindowBase old=sMain.GetChildByID(Base,true);if(old!=null)Destroy(old);sMain.Tick+=Tick;sModel=Responder.Instance.HudModel;if(sModel!=null)sModel.SimChanged+=Changed;Refresh();}
  private static void Changed(ObjectGuid id){SaleTool.Stop();sActor=null;sClicked=0;sNext=DateTime.MinValue;Refresh();}
  private static void Tick(WindowBase w,UIEventArgs e){if(sBusy||DateTime.UtcNow<sNext)return;sNext=DateTime.UtcNow.AddMilliseconds(400);Refresh();}
  public static void Show(Sim a,BusinessData b){Start();if(!BusinessContext.Valid(a,b))return;sActor=a;sBusiness=b;sView=0;sExpanded=true;sCollapsed=false;sPage=0;sSelected=0;Refresh();}
  private static WindowBase Child(uint n){return sRoot==null||sRoot.Disposed?null:sRoot.GetChildByID(Base+n,true);}
  private static Button Button(uint n){return Child(n)as Button;}
  private static void Text(uint n,string value){Text t=Child(n)as Text;if(t!=null){t.Caption=value;t.IgnoreMouse=true;}}
  private static void Visible(uint n,bool value){WindowBase w=Child(n);if(w!=null){w.Visible=value;if(!(w is Button))w.IgnoreMouse=true;}}
  private static void Hook(uint n,uint art,Sims3.Gameplay.Function action){Button b=Button(n);if(b==null)return;if(art!=0xab201705&&n!=0x161)Ts2Skin.BindMask(b,art);b.Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;if(sBusy)return;if(!BusinessContext.Valid(Sim.ActiveActor,sBusiness)){Refresh();return;}action();};}
  private static void Wire()
  {
   Ts2Skin.PrepareLayout(sRoot,"Elanvr.OpenForBusiness.Tracker");
   Hook(2,0xabba8025,delegate{SelectView(sView,true);});
   // TS2 tracker puck (ABBA8000 0x0000A002-A004): clicking cycles Rank, Value and Profit.
   // Real clicks: the puck must take the mouse (Text()/Visible() set IgnoreMouse on captions) and sit above the
   // view panels (0x900+), whose rectangles cover it although they draw nothing there (0.38.39).
   WindowBase puck=Child(4);if(puck!=null){puck.IgnoreMouse=false;puck.MouseUp+=delegate(WindowBase w,UIMouseEventArgs e){if(e.MouseKey!=MouseKeys.kMouseLeft||sBusy)return;e.Handled=true;sPuck=(sPuck+1)%3;Refresh();};}
   for(int n=0;n<5;n++){int view=IconViews[n];Hook((uint)(10+n),IconArt[n],delegate{SelectView(view,false);});}
   Hook(15,IconArt[5],delegate{Run(delegate(Sim a,BusinessData b){BusinessDialog.Perks(a,b);});});
   Hook(0x180,0xac76e130,delegate{sPage=Math.Max(0,sPage-1);sSelected=0;Refresh();});Hook(0x182,0xac76e125,delegate{sPage++;sSelected=0;Refresh();});
   Hook(0x190,0xac76e130,delegate{sPage=Math.Max(0,sPage-1);sSelected=0;sClicked=0;Refresh();});Hook(0x192,0xac76e125,delegate{sPage++;sSelected=0;sClicked=0;Refresh();});
   for(int n=0;n<4;n++){int row=n;Hook((uint)(0x110+n),0xab201705,delegate{SelectPerson(row);});Hook((uint)(0x210+n),0xab201705,delegate{SelectPerson(row);});}
   Hook(0x175,0xac76e130,delegate{sBadgePage=Math.Max(0,sBadgePage-1);Refresh();});Hook(0x176,0xac76e125,delegate{sBadgePage++;Refresh();});
   uint[] tabs={0x000bb415,0x000bb410,0x000bb405};for(int n=0;n<3;n++){int tab=n;Hook((uint)(0x170+n),tabs[n],delegate{sTab=tab;sBadgePage=0;Refresh();});}
   uint[] wedges={0x500b5100,0x500b5105,0x500b5110,0x500b5115,0x500b5120,0x500b5125,0x500b5130};for(int n=0;n<7;n++){int band=n;Hook((uint)(0x380+n),wedges[n],delegate{Run(delegate(Sim a,BusinessData b){Market.SetPriceBand(b,band,false);});});}
   Hook(0x161,0xabba0034,delegate{Run(delegate(Sim a,BusinessData b){BusinessBuildTools.ToggleWholesale(a,b);});});
   Hook(0x160,0x500b5143,delegate{Run(delegate(Sim a,BusinessData b){SaleTool.Start(a,b);});});
   string[] names={global::Elanvr.OpenForBusiness.OFBLocalization.Text("Fidelidad del cliente"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Información del empleado"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Seguidor de la caja"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Información del negocio"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Herramientas de construcción del negocio"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Extras de negocio")};for(int n=0;n<6;n++)Button((uint)(10+n)).TooltipText=names[n];Button(2).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Expandir / contraer");Button(0x160).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Poner objetos a la venta");Button(0x161).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Modo mayorista");
   Visible(7,true);Visible(6,true);Visible(4,true);for(uint n=0;n<5;n++){Visible(0xA00+n,true);Visible(0xA10+n,true);WindowBase view=Child(0x900+n);if(view!=null)view.ClickToFront=false;}
   if(puck!=null){puck.IgnoreMouse=false;puck.MoveToFront();}
   // Transparent corners and the hidden left panel must not capture world clicks.
   sRoot.ComplexHitTesting=true;sRoot.HitTest+=delegate(WindowBase w,UIHitTestEventArgs e){Vector2 p=w.ScreenToWindow(UIManager.GetCursorPosition());e.HitTestResult=TrackerHit(p.x,p.y);e.Handled=true;};
  }
  private static void SelectView(int view,bool arrow)
  {
   if(arrow){sCollapsed=!sCollapsed;if(sCollapsed){if(BusinessBuildTools.Active)BusinessBuildTools.Stop(true);else SaleTool.Stop();}else if(sExpanded&&sView==4)OpenSaleTools();Refresh();return;}
   bool close=!sCollapsed&&sExpanded&&sView==view;
   if(close||view!=4){if(BusinessBuildTools.Active)BusinessBuildTools.Stop(true);else SaleTool.Stop();}
   if(sView!=view){sPage=0;sSelected=0;sBadgePage=0;sClicked=0;Rows.Clear();}
   sView=view;sExpanded=!close;sCollapsed=false;if(sExpanded&&view==4)OpenSaleTools();Refresh();
  }
  private static void OpenSaleTools(){Run(delegate(Sim a,BusinessData b){if(!BusinessBuildTools.Tagging)SaleTool.Start(a,b);if(!BusinessBuildTools.Tagging)TaggingStopped(b);});}
  public static void TaggingStopped(BusinessData business){if(business==sBusiness&&sView==4){sExpanded=false;Rows.Clear();Refresh();}}
  private static void SelectPerson(int row)
  {
   if(row<0||row>=Rows.Count)return;ulong id=Rows[row];DateTime now=DateTime.UtcNow;
   bool twice=sClicked==id&&(now-sClickAt).TotalMilliseconds<500;
   sClicked=twice?0:id;sClickAt=now;sSelected=id;sBadgePage=0;Refresh();
   if(twice){SimDescription d=SimDescription.Find(id);Sim sim=d==null?null:d.CreatedSim;
    if(sim!=null&&!sim.HasBeenDestroyed&&sim.LotCurrent==Registry.Lot(sBusiness)&&sModel!=null)sModel.CenterCameraOnSim(sim.ObjectId);}
  }
  private static bool Visiting(ulong id)
  {SimDescription d=SimDescription.Find(id);Sim sim=d==null?null:d.CreatedSim;return sim!=null&&!sim.HasBeenDestroyed&&sim.LotCurrent==Registry.Lot(sBusiness)&&Market.Visit(sim,sBusiness)!=null;}
  private static bool TrackerHit(float x,float y)
  {
   if(sRoot==null||!sRoot.Visible)return false;float scale=OFBUIScale.Factor;x/=scale;y/=scale;
   if(Ts2Skin.Hit(0xabba8025,x-467,y-42,30,30))return true;
   if(x>=420&&x<506&&y>=15&&y<45)return true;
   if(sCollapsed)return false;
   if(Ts2Skin.Hit(0xabba8000,x-350,y-13,147,148))return true;
   // Staff badge tab extends beyond the ordinary left pane into the puck.
   if(sExpanded&&sView==2&&x>=250&&x<364&&y>=13&&y<47)return true;
   return sExpanded&&Ts2Skin.Hit(sView==1?0xabba8100u:sView==4?0xabba8007u:0xabba8005u,x,y-10,470,sView==1||sView==4?146:147);
  }
  private static bool BindLocal(Sim actor)
  {
   BusinessData business=BusinessContext.Business(actor);
   if(actor!=sActor||business!=sBusiness){
    SaleTool.Stop();sActor=actor;sClicked=0;
    if(business!=sBusiness){sBusiness=business;sPage=0;sSelected=0;sBadgePage=0;sTab=0;sCollapsed=false;Rows.Clear();if(business==null)sExpanded=false;}
   }
   return business!=null;
  }
  private static void EnsureLayer()
  {
   // Native Puck/SimDisplay use NewHUD. HUD is an unused legacy category.
   UICategory category=BusinessContext.Editing?UICategory.BuildBuy:UICategory.NewHUD;
   if(sRoot!=null&&!sRoot.Disposed&&sCategory==category)return;
   Destroy(sRoot);sRoot=null;foreach(UIImage stale in Photos.Values)stale.Dispose();Photos.Clear();PhotoIds.Clear();
   // Attach inside the native layer, never alongside the entire UI at MainWindow.
   sRoot=UIManager.LoadLayoutAndAddToWindow(ResourceKey.CreateUILayoutKey("Elanvr.OpenForBusiness.Tracker",0),category).GetWindowByExportID(1);
   if(sRoot==null)throw new InvalidOperationException("No se pudo cargar el panel OFB.");sCategory=category;Wire();Bootstrap.Trace("BusinessHUD layer="+category+" parent="+(sRoot.Parent==null?0:sRoot.Parent.ID)+" lot="+(sBusiness==null?0:sBusiness.LotId));
  }
  private static void Position(Rect screen)
  {
   WindowBase parent=sRoot.Parent;Vector2 limit=new Vector2(screen.Width,screen.Height);
   if(parent!=null)limit=parent.ScreenToWindow(sMain.WindowToScreen(limit));
   // Tiny UI Fix scales packaged controls; match their authored size here.
   float scale=OFBUIScale.Factor,width=512*scale,height=177*scale;float x=Math.Max(4*scale,limit.x-width),y=HudTop(new Rect(0,0,limit.x,limit.y));sRoot.Area=new Rect(x,y,x+width,y+height);
  }
  private static string PuckText()
  {
   if(sPuck==1){Sims3.Gameplay.Core.Lot lot=Registry.Lot(sBusiness);return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Valor: {0}",BusinessPresentation.CompactMoney(BusinessPresentation.BusinessValue(lot!=null&&lot.IsResidentialLot,lot==null?0:lot.Cost,sBusiness.Rank)));}
   if(sPuck==2)return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ganancia: {0}",BusinessPresentation.CompactMoney(sBusiness.Profit));
   return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Nivel: {0}",sBusiness.Rank);
  }
  private static void Refresh()
  {
   if(sBusy||sFailed)return;try{
    Sim a=Sim.ActiveActor;if(!Bootstrap.Ready||(!GameStates.IsLiveState&&!BusinessContext.Editing)||a==null||sMain==null||sMain.Disposed){Hide();return;}
    if(!BindLocal(a)){Hide();return;}
    EnsureLayer();Position(sMain.Area);sRoot.Visible=!UIManager.IsModal();Text(4,PuckText());if(Child(4)!=null)Child(4).IgnoreMouse=false;Child(4).TooltipText=sBusiness.Name+"\n"+BusinessContext.ViewedLot.Name;
    Visible(7,!sCollapsed);Visible(6,!sCollapsed);for(uint n=10;n<16;n++)Visible(n,!sCollapsed);
    for(uint n=0;n<5;n++){Child(0x900+n).Visible=!sCollapsed&&sExpanded&&sView==n;Button(10+n).Selected=!sCollapsed&&sExpanded&&IconViews[n]==sView;}Button(2).Selected=!sCollapsed;Button(15).Selected=false;Button(15).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Extras de negocio · {0} puntos disponibles",Registry.Talents(sBusiness.OwnerSimId).PerkPoints);UpdateOverlay();if(sCollapsed||!sExpanded)return;Rows.Clear();
    if(sView==0)DrawInfo();else if(sView==1)DrawCash();else if(sView==2||sView==3)DrawPeople();else DrawTools();
   }catch(Exception ex){sFailed=true;Hide();Bootstrap.Error("BusinessHUD",ex);}
  }
  private static void UpdateOverlay()
  {
   BusinessData business=sBusiness;int generation=Bootstrap.Generation;
   BusinessBuildTools.Defer(delegate{if(generation!=Bootstrap.Generation)return;if(sRoot!=null&&sRoot.Visible&&!UIManager.IsModal()&&!sCollapsed&&sExpanded&&sView==4&&business==sBusiness&&BusinessContext.Valid(sActor,business))SaleTool.UpdateOverlay(business);else if(!BusinessBuildTools.Tagging&&!BusinessBuildTools.Wholesale)SaleTool.ClearOverlay();});
  }
  private static float HudTop(Rect screen)
  {
   float scale=OFBUIScale.Factor,top=4*scale;NotificationManager manager=NotificationManager.Instance;WindowBase tray=manager==null?null:manager.NotificationHolder;
   // Only the visible tray reserves space. Its native glide may be collapsed.
   if(tray!=null&&!tray.Disposed&&tray.Visible){WindowBase host=sRoot!=null&&sRoot.Parent!=null?sRoot.Parent:sMain;Vector2 bottom=host.ScreenToWindow(tray.WindowToScreen(new Vector2(0,tray.Area.Height)));top=Math.Max(top,bottom.y+8*scale);}
   return Math.Min(top,Math.Max(4*scale,screen.Height-(177+240)*scale));
  }
  private static void DrawInfo(){Text(0x320,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Nivel del negocio: {0}",sBusiness.Rank));Text(0x321,BusinessPresentation.RankName(sBusiness.Rank));Text(0x322,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Valor del negocio: §{0}",BusinessPresentation.BusinessValue(Registry.Lot(sBusiness).IsResidentialLot,Registry.Lot(sBusiness).Cost,sBusiness.Rank)));Text(0x323,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Estrellas de fidelidad: {0}",sBusiness.TotalStars));int next=BusinessPresentation.StarsToNextRank(sBusiness.TotalStars);Text(0x324,next==0?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Tu negocio ha alcanzado el nivel máximo."):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Necesitas {0} estrellas de fidelidad para alcanzar el próximo nivel.",next));bool review=sBusiness.ReviewScore!=0&&Bootstrap.Now-sBusiness.LastReview<3*1440;Visible(0x32A,review);Text(0x32A,sBusiness.ReviewScore>0?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Tu negocio ha recibido una reseña positiva."):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Tu negocio ha recibido una reseña negativa."));if(review)Child(0x32A).ShadeColor=new Color(sBusiness.ReviewScore>0?0xff014d36u:0xffb61138u);}
  private static void DrawCash()
  {
   sBusiness.EnsureCashHistory(Bootstrap.Now,Registry.Lot(sBusiness).IsResidentialLot);long[] sessions=sBusiness.CashBars();long max=1;for(int n=0;n<6;n++)max=Math.Max(max,Math.Abs(sessions[n]));
   for(uint n=0;n<6;n++){long value=sessions[n];int step=(int)Math.Round(value*100.0/max);int width=n<5?16:20;CashImage(0x310+n,width,step);Child(0x300+n).TooltipText="§"+value;}Text(0x325,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Caja acumulada:"));Text(0x326,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sesión actual"));Text(0x327,"§"+sBusiness.Profit);Text(0x328,"§"+max);Text(0x329,"−§"+max);Child(0x327).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Balance de sesión · Beneficio acumulado: §{0}",sBusiness.Profit);
  }
  private static void DrawPeople()
  {
   bool staff=sView==2;List<ulong> ids=new List<ulong>();if(staff){foreach(StaffData e in sBusiness.Employees)if(!e.Quit)if(e.SimId!=0&&!ids.Contains(e.SimId))ids.Add(e.SimId);}else {for(int pass=0;pass<2;pass++)foreach(CustomerData c in sBusiness.Customers)if(c.SimId!=0&&!ids.Contains(c.SimId)&&Visiting(c.SimId)==(pass==0))ids.Add(c.SimId);}
   int pages=BusinessPresentation.PageCount(ids.Count,4);sPage=Math.Max(0,Math.Min(sPage,pages-1));if(sSelected==0||!ids.Contains(sSelected))sSelected=ids.Count==0?0:ids[Math.Min(sPage*4,ids.Count-1)];
   for(uint n=0;n<4;n++){bool show=sPage*4+n<ids.Count;uint slot=staff?0x110+n:0x210+n;Visible(slot,show);Visible(staff?0x120+n:0x220+n,show);if(!staff){Visible(0x230+n,show);Visible(0x280+n,show&&Visiting(ids[sPage*4+(int)n]));}if(show){ulong id=ids[sPage*4+(int)n];Rows.Add(id);SimDescription d=SimDescription.Find(id);Button(slot).Selected=staff?id==sSelected:Visiting(id);Button(slot).TooltipText=d==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sim no disponible"):d.FullName;Photo(staff?0x120+n:0x220+n,id);}if(!staff){int stars=show?sBusiness.Customer(ids[sPage*4+(int)n]).Stars:0;for(uint star=0;star<5;star++){Visible(0x240+n*10+star,show&&stars>star);Visible(0x245+n*10+star,show&&-stars>star);}}}
   Button(staff?0x180u:0x190u).Enabled=sPage>0;Button(staff?0x182u:0x192u).Enabled=sPage<pages-1;Visible(staff?0x152u:0x290u,ids.Count==0);
   if(!staff){for(uint n=0;n<4;n++)if(n<Rows.Count){CustomerData c=sBusiness.Customer(Rows[(int)n]);Child(0x230+n).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Fidelidad: {0} · Compras: {1}",c.Stars,c.Purchases);}return;}
   for(uint n=0;n<3;n++){Visible(0x170+n,ids.Count>0);Button(0x170+n).Selected=sTab==n;}bool have=sSelected!=0;Visible(0x150,have&&sTab==0);Visible(0x151,have&&sTab==0);Visible(0x153,have&&sTab==0);Visible(0x154,have&&sTab==0);Visible(0x155,false);Visible(0x156,false);Visible(0x175,have&&sTab==2);Visible(0x176,have&&sTab==2);Visible(0x157,false);
   for(uint n=0;n<7;n++){Visible(0x350+n,have&&sTab==1);Visible(0x360+n,have&&sTab==1);for(uint cell=0;cell<10;cell++)Visible(0x400+n*10+cell,false);for(uint lev=0;lev<3;lev++)Visible(0xB00+n*3+lev,false);}
   if(!have)return;SimDescription selected=SimDescription.Find(sSelected);StaffData e2=sBusiness.Employee(sSelected);TalentData t=Registry.Talents(sSelected);Text(0x150,selected==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sim no disponible"):selected.FullName);Text(0x151,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Salario: §{0}/h ({1})",e2.HourlyWage,BusinessPresentation.WageNames[BusinessPresentation.WageLevel(e2.HourlyWage,Market.FairWage(selected))]));Text(0x153,BusinessUI.StaffRank(e2));Text(0x154,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Tarea actual: {0}",BusinessUI.StaffPost(sBusiness,e2)));Child(0x153).TooltipText=BusinessManagers.IsManager(e2)?(e2.ManagerMindStore?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Coordina el negocio, también con el hogar presente"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Coordina el negocio cuando el hogar está ausente")):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Empleado");
   List<int> badges=new List<int>();for(uint n=0;n<7;n++){Text(0x350+n,n==2?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Destreza"):BusinessDialog.SkillLabels[n]);Text label=Child(0x350+n)as Text;if(label!=null){label.WordWrap=Sims3.UI.Text.TextWrapModes.kTWNone;label.Area=OFBUIScale.Design(145,46+n*14,243,60+n*14);label.TooltipText=BusinessDialog.SkillLabels[n];}int skill=Market.DescriptionSkill(selected,BusinessDialog.Skills[n]);for(uint cell=0;cell<10;cell++)Visible(0x400+n*10+cell,sTab==1&&cell<skill);if(t.Badge((BadgeKind)n)>0)badges.Add((int)n);}
   sBadgePage=Math.Min(sBadgePage,BusinessPresentation.PageCount(badges.Count,2)-1);Visible(0x157,sTab==2&&badges.Count==0);Text(0x157,global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} no tiene insignias de talento.",(selected==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("El Sim"):selected.FullName)));Button(0x175).Enabled=sBadgePage>0;Button(0x176).Enabled=(sBadgePage+1)*2<badges.Count;
   for(int slot=0;slot<2&&sBadgePage*2+slot<badges.Count;slot++){int n=badges[sBadgePage*2+slot],level=t.Badge((BadgeKind)n);WindowBase icon=Child((uint)(0xB00+n*3+level-1));float x=175+slot*70;icon.Area=OFBUIScale.Design(x,53,x+60,113);icon.Visible=sTab==2;icon.IgnoreMouse=true;icon.TooltipText=BusinessDialog.Badges[n]+" · "+(level==1?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Bronce"):level==2?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Plata"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Oro"));}

  }
  private static void DrawTools(){int discount=BusinessRules.WholesaleDiscount[Market.WholesaleLevel(sBusiness)],band=BusinessPresentation.NearestBand(sBusiness.PricePercent,discount),cost=100-discount;Text(0x370,BusinessPresentation.PriceNames[band]);Text(0x371,global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0}% {1} coste mayorista",Math.Abs(Math.Round((sBusiness.PricePercent-cost)*100.0/Math.Max(1,cost))),(sBusiness.PricePercent>=cost?global::Elanvr.OpenForBusiness.OFBLocalization.Text("sobre"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("bajo"))));for(uint n=0;n<7;n++){Button(0x380+n).Selected=n<=band;Button(0x380+n).TooltipText=BusinessPresentation.PriceNames[n];Visible(0x390+n,n==band);}Button(0x160).Selected=SaleTool.Active;Button(0x161).Selected=BusinessBuildTools.Wholesale;}
  private static void CashImage(uint slot,int width,int step)
  {
   ResourceKey key=ResourceKey.CreatePNGKey("Elanvr.OpenForBusiness.Tracker.CashFill."+width+"."+Math.Max(-100,Math.Min(100,step)),0);
   ulong previous;if(PhotoIds.TryGetValue(slot,out previous)&&previous==key.InstanceId)return;
   Window w=Child(slot)as Window;ImageDrawable drawable=w==null?null:w.Drawable as ImageDrawable;if(drawable==null)return;
   UIImage old;if(Photos.TryGetValue(slot,out old)){drawable.Image=null;old.Dispose();Photos.Remove(slot);}PhotoIds.Remove(slot);
   UIImage image=UIManager.LoadUIImage(key);if(image!=null){drawable.Image=image;Photos[slot]=image;PhotoIds[slot]=key.InstanceId;}w.IgnoreMouse=true;w.Invalidate();
  }
  private delegate void BusinessAction(Sim a,BusinessData b);
  private static void Run(BusinessAction action){if(sBusy)return;Sim a=sActor;BusinessData b=sBusiness;if(!BusinessContext.Valid(a,b)){Refresh();return;}int generation=Bootstrap.Generation;sBusy=true;BusinessBuildTools.Defer(delegate{try{if(generation==Bootstrap.Generation&&a==Sim.ActiveActor&&BusinessContext.Valid(a,b))action(a,b);}finally{sBusy=false;if(generation==Bootstrap.Generation)Refresh();}});}
  private static void Photo(uint slot,ulong id){Window w=Child(slot)as Window;if(w==null)return;w.IgnoreMouse=true;ImageDrawable d=w.Drawable as ImageDrawable;if(d==null)return;ulong prev;if(PhotoIds.TryGetValue(slot,out prev)&&prev==id)return;UIImage old;if(Photos.TryGetValue(slot,out old)){d.Image=null;old.Dispose();Photos.Remove(slot);}PhotoIds.Remove(slot);w.Invalidate();SimDescription sim=SimDescription.Find(id);if(sim==null)return;UIImage im=UIUtils.GetUIImageFromThumbnailKey(sim.GetThumbnailKey(ThumbnailSize.Large,0));if(im!=null){d.Image=im;Photos[slot]=im;PhotoIds[slot]=id;w.Invalidate();}}
  private static void Hide(){if(sRoot!=null&&!sRoot.Disposed){bool shown=sRoot.Visible;sRoot.Visible=false;if(shown&&Bootstrap.Ready)UpdateOverlay();}}
  private static void Destroy(WindowBase w){if(w==null||w.Disposed)return;w.Visible=false;w.DestroyAllChildren();if(w.Parent!=null&&!w.Parent.Disposed)w.Parent.RemoveChild(w);if(!w.Disposed)w.Dispose();}
  public static void Stop(){Hide();if(sMain!=null&&!sMain.Disposed)sMain.Tick-=Tick;if(sModel!=null)sModel.SimChanged-=Changed;foreach(uint id in Photos.Keys){Window w=Child(id)as Window;if(w!=null&&!w.Disposed&&w.Drawable is ImageDrawable)((ImageDrawable)w.Drawable).Image=null;}foreach(UIImage p in Photos.Values)p.Dispose();Photos.Clear();PhotoIds.Clear();Destroy(sRoot);sRoot=null;sMain=null;sModel=null;sBusiness=null;sActor=null;sBusy=false;sExpanded=false;sCollapsed=false;sFailed=false;sPage=0;sSelected=0;sTab=0;sView=0;sBadgePage=0;sClicked=0;sClickAt=DateTime.MinValue;sCategory=UICategory.NewHUD;sNext=DateTime.MinValue;}
 }
}
