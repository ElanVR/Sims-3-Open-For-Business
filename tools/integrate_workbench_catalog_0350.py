"""Generate additive crafting catalog membership; preserve legacy fixtures."""
import json,hashlib
from research_workbenches_0350 import B,O,dump
def main():
 objects=json.loads((O/'assets/manifest.json').read_text(encoding='utf8'))['objects'];accessories=json.loads((O/'accessories/manifest.json').read_text(encoding='utf8'));assert accessories['complete']and len(accessories['objects'])==20
 visible=sorted(o['keys']['OBJD']for o in objects if o['visible_in_catalog']);allkeys=sorted(o['keys']['OBJD']for o in objects+accessories['objects']);assert len(visible)==3 and len(allkeys)==len(set(allkeys))==44
 code='using System;using Sims3.SimIFace;\nnamespace Elanvr.OpenForBusiness{public static class WorkbenchCatalogProducts{\npublic static readonly ulong[] VisibleProducts=new ulong[]{'+','.join(f'0x{k:016X}UL'for k in visible)+'};\nprivate static readonly ulong[] AllProducts=new ulong[]{'+','.join(f'0x{k:016X}UL'for k in allkeys)+'};\npublic static bool Contains(ResourceKey key){return key.TypeId==0x319e4f1d&&key.GroupId==0&&Array.BinarySearch(AllProducts,key.InstanceId)>=0;}\n}}\n'
 path=B/'modules/services/crafting/WorkbenchCatalogProducts.cs';path.write_text(code,encoding='utf8');dump(O/'catalog_integration.json',dict(visible=visible,all_products=allkeys,source_sha256=hashlib.sha256(path.read_bytes()).hexdigest(),legacy_fixture_catalog_changed=False));print('Crafting catalog:',len(visible),'visible workstations;',len(allkeys),'private products')
if __name__=='__main__':main()
