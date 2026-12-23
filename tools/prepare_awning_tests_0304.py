from pathlib import Path
import re
B=Path(__file__).resolve().parents[1]
p=B/'tests/AwningInputBoundary.cs';s=p.read_text(encoding='utf8')
s=s.replace('public Rect Area;public string TooltipText;','public Rect Area;public Vector2 Position{get{return Area.TopLeft;}}public string TooltipText;')
s=s.replace('  public void MoveToFront(){}','  public WindowBase GetChildByIndex(uint n){return n<Children.Count?Children[(int)n]:null;}\n  public void MoveToFront(){}')
s=s.replace('public int SelectedItem;public int Count','public int SelectedItem;public uint VisibleColumns=2,VisibleRows=2;public Vector2 CellArea=new Vector2(64,64);public Rect CellPadding=new Rect(0,0,4,4),GridPadding=new Rect(0,0,0,0);public uint ItemRows{get{return(uint)((Count+(int)VisibleColumns-1)/(int)VisibleColumns);}}public int Count')
s=s.replace(' public class ExpandableCatalogGrid:Window{public ItemGrid Grid=new ItemGrid();}', ''' public class ExpandableCatalogGrid:Window{
  public ItemGrid Grid=new ItemGrid();public uint ClosedNumRows=2;public float ExtraHeight;private bool expanded;
  public event Action ExpandChanged;public ExpandableCatalogGrid(){Add(Grid,174056508);Grid.Area=new Rect(0,0,350,128);}
  public bool Expanded{get{return expanded;}set{if(expanded==value)return;expanded=value;uint rows=value?Math.Min(Grid.ItemRows,6):ClosedNumRows;ExtraHeight=value?(rows-ClosedNumRows)*(Grid.CellArea.y+Grid.CellPadding.Height):0;Grid.VisibleRows=rows;if(ExpandChanged!=null)ExpandChanged();}}
 }''')
s=s.replace('  public static bool Active=true;public static WindowBase Current;', '''  private Window mCurrentCatalogWindow;private ItemGrid mCurrentCatalogGrid,mCurrCatalogGrid;private ExpandableCatalogGrid mCurrExpandableCatalogGrid;
  private Window mCatalogPreviewPanelReshowWin=new Window(),mCatalogProductFilter=new Window();
  public static BuildController Instance;public BuildController(){Instance=this;}
  public static WindowBase Current{get{return Instance.mCurrentCatalogWindow;}set{Instance.mCurrentCatalogWindow=(Window)value;}}
  public static int ResizeCalls,PreviewUpdates;public static float PreviewHeight;
  public void UpdateCatalogPreviewHeight(){PreviewUpdates++;PreviewHeight=mCurrExpandableCatalogGrid==null?0:mCurrExpandableCatalogGrid.ExtraHeight;}
  public static bool Active=true;''')
old='  public static void ResizeCatalogGrid(ItemGrid g,int n,Window panel,Window middle,bool force){panel.Area=new Rect(0,0,600,159);}'
assert old in s
native=(B/'research/business_buildbuy/BuildController.cs').read_text(encoding='utf8')
methods=[]
for name in ['ResizeCatalogGrid','GetNumColumnsToDisplay','GetCatalogWidthToDisplayAllItems']:
 match=re.search(r'\t(?:public|private) static [^\n]+\b'+name+r'\([^\n]+\)\s*\{',native);assert match,name
 start=match.start();end=match.end();depth=1
 while depth:
  depth+=(native[end]=='{')-(native[end]=='}');end+=1
 method=native[start:end]
 if name=='ResizeCatalogGrid':method=method.replace('{','{\n ResizeCalls++;',1)
 methods.append(method)
s=s.replace(old,'\n'.join(methods));p.write_text(s,encoding='utf8')
p=B/'tests/AwningInputTests.cs';s=p.read_text(encoding='utf8');s=s.replace('Scene=new SceneMgrWindow();','Scene=new SceneMgrWindow{Area=new Rect(0,0,1280,720)};')
s=s.replace('  Check(UIManager.NativeCells==13', '''  Check(BuildController.GetCurrentCatalogWindow()==Field<Window>("Catalog"),"BuildController owns the awning catalog during the lease");
  Check(Field<WindowBase>("Icon").Area.Width==52,"larger awning hit target and image area");
  int resizes=BuildController.ResizeCalls;Rect stable=Field<Window>("Catalog").Area;
  for(int n=0;n<1000;n++)Tick();
  Check(BuildController.ResizeCalls==resizes&&Field<Window>("Catalog").Area.Width==stable.Width,"cursor ticks never feed native resize its previous result");
  Scene.Area=new Rect(0,0,640,720);Tick();Check(BuildController.ResizeCalls==resizes+1&&Field<Window>("Catalog").Area.Width<=640,"viewport resize recomputes once within scene bounds");
  Field<ExpandableCatalogGrid>("Expandable").Expanded=true;
  Check(BuildController.PreviewHeight==Field<ExpandableCatalogGrid>("Expandable").ExtraHeight&&BuildController.PreviewHeight<=4*68,"native preview follows bounded expansion");
  Scene.Area=new Rect(0,0,1920,1080);Tick();Check(!Field<ExpandableCatalogGrid>("Expandable").Expanded&&BuildController.PreviewHeight==0,"growing viewport collapses rows when expansion is no longer needed");
  for(int n=0;n<1000;n++)Tick();Check(BuildController.ResizeCalls==resizes+2,"resized layout remains stable");
  Check(UIManager.NativeCells==13''')
s=s.replace('  Check(!globalUndo.Enabled&&globalRedo.Enabled', '''  Check(BuildController.GetCurrentCatalogWindow()==null,"closing restores the original native catalog context");
  Check(!globalUndo.Enabled&&globalRedo.Enabled''')
s=s.replace('  AwningToolUI.Stop();', '''  Tick();Open();Middle.Visible=false;Mode.Visible=true;Tick();BusinessBuildTools.Flush();
  Check(!Field<bool>("Active")&&BuildController.GetCurrentCatalogWindow()==null&&Mode.Visible&&!Middle.Visible,"native Back closes and releases context without reopening the shelf");
  AwningToolUI.Stop();''')
p.write_text(s,encoding='utf8')
print('Updated UI boundary with verbatim native sizing methods and ownership regressions')
