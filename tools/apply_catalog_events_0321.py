"""Replace polling of the native UI tree with per-grid dirty notifications."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def main():
 p=B/'ui/catalog_collection/scripts/BusinessCatalogIdentity.cs';s=p.read_text(encoding='utf8')
 anchor='  private static readonly List<FilterLease> Filters=new List<FilterLease>();'
 assert anchor in s;s=s.replace(anchor,'''  private sealed class GridLease
  {public ItemGrid Grid;public WindowBase Controller;public bool Dirty=true,WasVisible;public ItemGrid.ItemGridItemRowsChangedCallback Rows;public ItemGrid.ItemGridVisibleSizeChangedCallback Size;public UIEventHandler<UIValueChangedEventArgs> Scroll;}
  private static readonly Dictionary<ItemGrid,GridLease> CatalogGrids=new Dictionary<ItemGrid,GridLease>();
  private static readonly Dictionary<Type,FieldInfo[]> GridFields=new Dictionary<Type,FieldInfo[]>();
  private static DateTime NextGridDiscovery;
  private static long GridRefreshes,CellsRead;
'''+anchor)
 s=s.replace('Decorate(f.Controller);','')
 old='    foreach(CustomContentIcon icon in new List<CustomContentIcon>(Badges.Keys))if(icon.Disposed)Badges.Remove(icon);'
 assert old in s;s=s.replace(old,'''    if(DateTime.UtcNow>=NextGridDiscovery){NextGridDiscovery=DateTime.UtcNow.AddMilliseconds(500);foreach(FilterLease f in Filters)DiscoverCatalogGrids(f.Controller);foreach(CustomContentIcon icon in new List<CustomContentIcon>(Badges.Keys))if(icon.Disposed)Badges.Remove(icon);}
    foreach(GridLease grid in new List<GridLease>(CatalogGrids.Values)){if(grid.Controller.Disposed||grid.Grid.Disposed){RemoveGrid(grid);continue;}bool visible=grid.Grid.Visible;if(visible&&!grid.WasVisible)grid.Dirty=true;grid.WasVisible=visible;if(visible&&grid.Dirty){grid.Dirty=false;DecorateGrid(grid.Grid);}}
''')
 # The usual unchecked-filter path does not need a managed stack trace.
 old='   StackFrame[] frames=new StackTrace().GetFrames();'
 assert old in s;s=s.replace(old,'   bool checkedFilter=false;foreach(FilterLease lease in Filters)if(!lease.Controller.Disposed&&Checked(lease.NativeCell)){checkedFilter=true;break;}if(!checkedFilter)return null;\n'+old)
 start=s.index('  private static void Decorate(WindowBase controller)');end=s.index('  private static void Badge(',start)
 s=s[:start]+'''  private static void DiscoverCatalogGrids(WindowBase controller)
  {
   FieldInfo[] fields;if(!GridFields.TryGetValue(controller.GetType(),out fields)){List<FieldInfo> found=new List<FieldInfo>();foreach(FieldInfo field in controller.GetType().GetFields(Private))if(typeof(ItemGrid).IsAssignableFrom(field.FieldType))found.Add(field);fields=found.ToArray();GridFields.Add(controller.GetType(),fields);}
   foreach(FieldInfo field in fields){ItemGrid grid=field.GetValue(controller)as ItemGrid;if(grid==null||grid.Disposed||CatalogGrids.ContainsKey(grid))continue;
    GridLease lease=new GridLease{Grid=grid,Controller=controller};lease.Rows=delegate{lease.Dirty=true;};lease.Size=delegate{lease.Dirty=true;};lease.Scroll=delegate(WindowBase w,UIValueChangedEventArgs e){lease.Dirty=true;};
    grid.ItemRowsChanged+=lease.Rows;grid.VisibleSizeChanged+=lease.Size;if(grid.HScrollbar!=null)grid.HScrollbar.ScrollbarValueChange+=lease.Scroll;if(grid.VScrollbar!=null)grid.VScrollbar.ScrollbarValueChange+=lease.Scroll;CatalogGrids.Add(grid,lease);
   }
  }
  private static void RemoveGrid(GridLease lease)
  {if(!lease.Grid.Disposed){lease.Grid.ItemRowsChanged-=lease.Rows;lease.Grid.VisibleSizeChanged-=lease.Size;if(lease.Grid.HScrollbar!=null)lease.Grid.HScrollbar.ScrollbarValueChange-=lease.Scroll;if(lease.Grid.VScrollbar!=null)lease.Grid.VScrollbar.ScrollbarValueChange-=lease.Scroll;}CatalogGrids.Remove(lease.Grid);}
  private static void DecorateGrid(ItemGrid grid)
  {
   GridRefreshes++;
   foreach(ItemGridCellItem item in grid.Items){CellsRead++;BuildBuyProduct product=item.mTag as BuildBuyProduct;BuildBuyPreset preset=item.mTag as BuildBuyPreset;if(product==null&&preset!=null)product=preset.Product;CustomContentIcon icon=item.mWin==null?null:item.mWin.GetChildByID(35,true)as CustomContentIcon;if(icon!=null)Badge(icon,product!=null&&BusinessCatalogProducts.Contains(product.ProductResourceKey));}
  }
'''+s[end:]
 anchor='   foreach(FilterLease lease in new List<FilterLease>(Filters))Remove(lease);'
 assert anchor in s;s=s.replace(anchor,'   foreach(GridLease grid in new List<GridLease>(CatalogGrids.Values))RemoveGrid(grid);\n'+anchor)
 p.write_text(s,encoding='utf8');print('Catalog grids are event-driven; unchecked filter avoids stack walking.')
if __name__=='__main__':main()
