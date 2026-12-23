from pathlib import Path
B=Path(__file__).resolve().parents[1]
def main():
 p=B/'ui/catalog_collection/scripts/BusinessCatalogIdentity.cs';s=p.read_text(encoding='utf8');s=s.replace('Enabled=true;Main.Tick+=Tick;','Enabled=true;Next=NextGridDiscovery=DateTime.MinValue;Main.Tick+=Tick;')
 old='  private static void Detach()\n  {'
 assert old in s;s=s.replace(old,old+'\n   if(Filters.Count>0)Bootstrap.Trace("CATALOG_EVENTS; refreshes="+GridRefreshes+"; cells="+CellsRead);GridRefreshes=CellsRead=0;');p.write_text(s,encoding='utf8')
 p=B/'modules/core/lifecycle/Bootstrap.cs';s=p.read_text(encoding='utf8');assert '0.32.0'in s;p.write_text(s.replace('0.32.0','0.32.1'),encoding='utf8')
 # Keep fixture generators reproducible after their first compiled run.
 p=B/'tools/prepare_pet_tests_0321.py';s=p.read_text(encoding='utf8');s=s.replace('for(uint n=0;n<9;n++)mModalDialogWindow.Children[b+0x120+n]','for(uint tile=0;tile<9;tile++)mModalDialogWindow.Children[b+0x120+tile]');p.write_text(s,encoding='utf8')
 p=B/'tools/apply_catalog_events_0321.py';s=p.read_text(encoding='utf8');s=s.replace("s=s.replace('}Decorate(f.Controller);','}}')","s=s.replace('Decorate(f.Controller);','')");p.write_text(s,encoding='utf8')
 print('0.32.1 version, event counters and reproducible fixture generation finalized.')
if __name__=='__main__':main()
