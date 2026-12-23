"""Apply the reviewed 0.30.4 source changes in place (preserves hardlinks)."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def edit(name,changes):
 p=B/name;s=p.read_text(encoding='utf8')
 for old,new in changes:
  assert old in s,(name,old[:90]);s=s.replace(old,new,1)
 p.write_text(s,encoding='utf8')
edit('ui/awning_tool/scripts/AwningToolUI.cs',[
 ('private static ItemGrid Grid;', '''private static ItemGrid Grid;
  // BuildController must know which catalog owns the middle puck. Keep the
  // product grids null: awning cells are tool styles, not native Buy products.
  private sealed class ContextLease {public FieldInfo Field;public object Before,Owned;}
  private static readonly List<ContextLease> Context=new List<ContextLease>();
  private static float ViewportWidth=-1;private static bool LayoutBusy;'''),
 ('BuildController.GetCurrentCatalogWindow()!=NativeCatalog','BuildController.GetCurrentCatalogWindow()!=Catalog'),
 ('r.BottomRight.x-14,r.TopLeft.y+8,r.BottomRight.x+12,r.TopLeft.y+32','r.BottomRight.x-26,r.TopLeft.y+2,r.BottomRight.x+26,r.TopLeft.y+50'),
 ('private static void Open()','''private static void Own(string name,object value)
  {
   FieldInfo field=typeof(BuildController).GetField(name,Private);
   if(field==null)throw new InvalidOperationException("Missing BuildController context: "+name);
   Context.Add(new ContextLease{Field=field,Before=field.GetValue(Controller),Owned=value});field.SetValue(Controller,value);
  }
  private static void ReleaseContext()
  {
   if(Controller!=null&&!Controller.Disposed)foreach(ContextLease lease in Context)
    if(object.ReferenceEquals(lease.Field.GetValue(Controller),lease.Owned))lease.Field.SetValue(Controller,lease.Before);
   Context.Clear();
  }
  private static void Hide(WindowBase window){Save(window);if(window!=null&&!window.Disposed)window.Visible=false;}
  private static void ExpandedChanged(){if(Controller!=null&&!Controller.Disposed)Controller.UpdateCatalogPreviewHeight();}
  private static void Open()'''),
 ('Grid.ItemClicked+=Choose;', '''Grid.ItemClicked+=Choose;Expandable.ExpandChanged+=ExpandedChanged;
    Expandable.Expanded=false;ViewportWidth=-1;'''),
 ('show.Invoke(Controller,new object[]{true});if(NativeCatalog!=null)NativeCatalog.Visible=false;', '''// The native selection path hides the previous catalog, collapses its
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
    // Keep the native Back button available; it returns to the Build puck.
    WindowBase back=FieldWindow("mMiddlePuckBackButton");if(back!=null)back.Visible=true;'''),
 ('Select();Resize();Scene.StartForwarding','Select();Resize();ExpandedChanged();AwningBuilder.Reconcile(Lot);Scene.StartForwarding'),
 ('''if(Catalog==null||Grid==null||Middle==null)return;
   BuildController.ResizeCatalogGrid(Grid,AwningCatalog.Styles.Length,Catalog,Middle as Window,true);
   Text label=Catalog.GetChildByID(Base+0x11,true)as Text;if(label!=null)label.Area=new Rect(111,139,Math.Max(170,Catalog.Area.Width-20),158);''','''if(Catalog==null||Grid==null||Middle==null||Scene==null||LayoutBusy)return;
   float width=Scene.Area.Width-Middle.Position.x-Middle.Parent.Position.x;
   if(Math.Abs(width-ViewportWidth)<.5f)return;
   LayoutBusy=true;try{
    bool expanded=Expandable.Expanded;Expandable.Expanded=false;
    // ResizeCatalogGrid includes the CURRENT panel width in its calculation.
    // Repeating it on its own output creates feedback through stretch anchors.
    // Start from the authored size only when the viewport actually changes.
    Catalog.Area=new Rect(0,0,533,159);
    BuildController.ResizeCatalogGrid(Grid,AwningCatalog.Styles.Length,Catalog,Middle as Window,true);
    if(expanded&&Grid.ItemRows>Expandable.ClosedNumRows)Expandable.Expanded=true;
    Text label=Catalog.GetChildByID(Base+0x11,true)as Text;if(label!=null)label.Area=new Rect(111,139,Math.Max(170,Catalog.Area.Width-20),158);
    ViewportWidth=width;ExpandedChanged();
   }finally{LayoutBusy=false;}'''),
 ('if(Grid!=null&&!Grid.Disposed){Grid.ItemClicked-=Choose;Grid.Clear();}Grid=null;Expandable=null;', '''bool same=BuildController.Active&&Controller!=null&&!Controller.Disposed&&(BuildController.GetCurrentCatalogWindow()==Catalog||Context.Count==0&&BuildController.GetCurrentCatalogWindow()==NativeCatalog);
   if(Expandable!=null&&!Expandable.Disposed){Expandable.ExpandChanged-=ExpandedChanged;Expandable.Expanded=false;}
   ReleaseContext();ExpandedChanged();ViewportWidth=-1;
   if(Grid!=null&&!Grid.Disposed){Grid.ItemClicked-=Choose;Grid.Clear();}Grid=null;Expandable=null;'''),
 ('   bool same=BuildController.Active&&Controller!=null&&!Controller.Disposed&&BuildController.GetCurrentCatalogWindow()==NativeCatalog;\n',''),
 ('(restoreShell||v.Window==NativeCatalog)','(restoreShell||v.Window!=Middle&&v.Window!=Mode)')
])
edit('ui/awning_tool/layouts/Elanvr.OpenForBusiness.Awning.Button.xml',[
 ('value="0,0,26,24"','value="0,0,52,48"'),
 ('value="0,0,26,24"','value="0,0,52,48"'),
 ('name="ScaleFactor" propid="0xef3c000b" type="pointf" value="1,1"','name="ScaleFactor" propid="0xef3c000b" type="pointf" value="2,2"')
])
edit('modules/core/build_buy/AwningBuilder.cs',[
 ('Affected(Dictionary<string,AwningCell> before,Dictionary<string,AwningCell> next)','Affected(Lot lot,Dictionary<string,AwningCell> before,Dictionary<string,AwningCell> next)'),
 ('   }return keys;','''   }
   // Occupancy alone cannot detect walls added/removed around an existing
   // awning. Compare the model and native facing with the current wall query.
   foreach(CommercialAwning obj in Parts(lot,next.Count>0?FirstLevel(next):before.Count>0?FirstLevel(before):0)){
    AwningCell c;if(!obj.TileRoot||!next.TryGetValue(AwningGrid.Key(obj.TileX,obj.TileZ),out c))continue;
    AwningShape shape=AwningGrid.Shape(next,c,Walls(lot,c));int[] dx={0,1,0,-1},dz={1,0,-1,0};
    Vector3 forward=lot.WorldToLotTransform.InverseTransformVector(new Vector3(dx[shape.Turns],0,dz[shape.Turns])),actual=obj.ForwardVector;
    if(obj.ToolModel==AwningCatalog.Model(c.Style,shape.Piece)&&Math.Abs(forward.x-actual.x)<.01f&&Math.Abs(forward.z-actual.z)<.01f)continue;
    for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++)keys[AwningGrid.Key(c.X+x,c.Z+z)]=true;
   }return keys;'''),
 ('  public static Dictionary<string,AwningCell> Read','''  private static int FirstLevel(Dictionary<string,AwningCell> cells){foreach(AwningCell c in cells.Values)return c.Level;return 0;}
  public static void Reconcile(Lot lot)
  {
   if(Replacing||lot==null||lot!=LotManager.sActiveBuildBuyLot||!BusinessContext.Editing)return;
   Dictionary<int,bool> levels=new Dictionary<int,bool>();foreach(CommercialAwning obj in PartsAll(lot))levels[obj.DeckLevel]=true;
   foreach(int level in levels.Keys){Dictionary<string,AwningCell> cells=Read(lot,level);if(Affected(lot,cells,cells).Count==0)continue;
    string error;if(!Replace(lot,level,cells,0,out error))Bootstrap.Trace("AWNING_REFLOW_FAILED; lot="+lot.LotId+"; level="+level+"; error="+error);
    else Bootstrap.Trace("AWNING_REFLOW; lot="+lot.LotId+"; level="+level+"; tiles="+cells.Count+"; charge=0");
   }
  }
  private static List<CommercialAwning> PartsAll(Lot lot){List<CommercialAwning> parts=new List<CommercialAwning>();foreach(CommercialAwning obj in lot.GetObjects<CommercialAwning>())if(obj.InWorld&&!obj.HasBeenDestroyed&&obj.ToolMade&&!obj.ToolPreview)parts.Add(obj);return parts;}
  public static Dictionary<string,AwningCell> Read'''),
 ('Affected(before,next)','Affected(lot,before,next)'),
 ('Affected(Read(lot,level),next)','Affected(lot,Read(lot,level),next)')
])
# Keep crash-safe numeric localization helper and every translation unchanged.
edit('modules/core/lifecycle/Bootstrap.cs', [('0.30.3','0.30.4')])
print('0.30.4 source edits applied in place')
