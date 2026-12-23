"""Register the tool and migrate only its 91 former catalog products."""
from pathlib import Path
import json,re
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/awning_tool_0_22_0')
def write(p,s):p.open('wb').write(s.encode('utf8')) # preserve canonical hard links
def main():
    manifest=json.loads((O/'manifest.json').read_text(encoding='utf8'));hidden=set(manifest['hidden_products'])
    p=B/'modules/retail/generated/FixtureCatalog.cs';s=p.read_text(encoding='utf8')
    if 'HiddenAwningProducts'not in s:
        match=re.search(r'public static readonly ulong\[\] VisibleProducts=new ulong\[\]\{([^}]+)\};',s);old=[int(v.removesuffix('UL'),16)for v in match[1].split(',')];assert hidden<=set(old)
        visible=[v for v in old if v not in hidden]
        s=s[:match.start(1)]+','.join(f'0x{k:016X}UL'for k in visible)+s[match.end(1):]
        s=s.replace('public static bool TrySlot','public static readonly ulong[] HiddenAwningProducts=new ulong[]{'+','.join(f'0x{k:016X}UL'for k in sorted(hidden))+'};\npublic static bool TrySlot',1);write(p,s)
    p=B/'ui/catalog_collection/scripts/BusinessCatalogCollection.cs';s=p.read_text(encoding='utf8')
    if 'PruneAwnings'not in s:
        at=s.index('  private static bool OnlyModEntries')
        s=s[:at]+'''  private static bool Ours(ResourceKey key){return key.TypeId==0x319e4f1d&&key.GroupId==0&&(Array.IndexOf(FixtureCatalog.VisibleProducts,key.InstanceId)>=0||Array.IndexOf(FixtureCatalog.HiddenAwningProducts,key.InstanceId)>=0);}
  private static int PruneAwnings(ulong id)
  {int removed=0;List<object> list=UserToolUtils.GetCollectionPresetList(id);if(list!=null)foreach(object item in list){BuildBuyPreset preset=item as BuildBuyPreset;if(preset==null||preset.Product==null)continue;ResourceKey key=preset.Product.ProductResourceKey;if(key.TypeId==0x319e4f1d&&key.GroupId==0&&Array.IndexOf(FixtureCatalog.HiddenAwningProducts,key.InstanceId)>=0){UserToolUtils.UpdateItemInCollection(false,id,key,preset.ID);removed++;}}return removed;}
'''+s[at:]
        s=s.replace('if(key.TypeId!=0x319e4f1d||key.GroupId!=0||Array.IndexOf(FixtureCatalog.VisibleProducts,key.InstanceId)<0)return false;if(!products.Contains(key.InstanceId))products.Add(key.InstanceId);','if(!Ours(key))return false;if(Array.IndexOf(FixtureCatalog.VisibleProducts,key.InstanceId)>=0&&!products.Contains(key.InstanceId))products.Add(key.InstanceId);')
        s=s.replace('if(complete&&!Consolidate(selected,collections))complete=false;','if(complete&&!Consolidate(selected,collections))complete=false;\n   int pruned=PruneAwnings(id);foreach(Collection old in collections)if(old.Id!=id&&Managed(old))pruned+=PruneAwnings(old.Id);if(pruned>0)UserToolUtils.ModifyCollectionInfo(id,Name,flags,icon,true);')
        s=s.replace('if(key.TypeId==0x319e4f1d&&Array.IndexOf(FixtureCatalog.VisibleProducts,key.InstanceId)>=0)UserToolUtils.UpdateItemInCollection(false,id,key,preset.ID);','if(Ours(key))UserToolUtils.UpdateItemInCollection(false,id,key,preset.ID);')
        write(p,s)
    p=B/'modules/core/lifecycle/Bootstrap.cs';s=p.read_text(encoding='utf8').replace('0.21.7','0.22.0')
    s=s.replace('BusinessCatalogCollection.Start();DisplayFood.Tick();','BusinessCatalogCollection.Start();AwningToolUI.Start();DisplayFood.Tick();')
    s=s.replace('Cleanup("BusinessCatalog",BusinessCatalogCollection.Stop);','Cleanup("AwningTool",AwningToolUI.Stop);Cleanup("BusinessCatalog",BusinessCatalogCollection.Stop);')if 'Cleanup("AwningTool"'not in s else s
    write(p,s)
    print('Tool registered; catalog entries',len(re.findall(r'0x[0-9A-F]+UL',(B/'src/FixtureCatalog.cs').read_text(encoding='utf8').split('HiddenAwningProducts')[0])),'hidden',len(hidden))
if __name__=='__main__':main()
