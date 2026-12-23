"""Localize collection display while recognizing every previously stored title."""
import json,re,hashlib
from prepare_localization_0300 import B,O,sha
BRAND='1E3F58D6EA3BC7E6'
def main():
 path=B/'ui/catalog_collection/scripts/BusinessCatalogCollection.cs'
 source=path.read_text(encoding='utf8');before=sha(path)
 titles={'Open For Business','Open for Business','Abren Negocios'}
 for locale in (B/'resources/localization/locales').glob('*.json'):
  value=json.loads(locale.read_text(encoding='utf8'))['translations'].get(BRAND)
  if value:titles.add(value)
 declaration='  private static readonly string[] KnownNames=new string[]{'+','.join(json.dumps(s,ensure_ascii=False)for s in sorted(titles))+'};'
 if 'KnownNames='not in source:
  source=source.replace('  private const string Name="Open For Business";',declaration+'\n  private static string DisplayName{get{return OFBLocalization.Text("Abren Negocios");}}\n  private static bool KnownName(string value){return Array.IndexOf(KnownNames,value)>=0;}')
  source=source.replace('public ulong Id;public uint Flags;', 'public ulong Id;public string Title;public uint Flags;')
  source=source.replace('f[1]!=Name','!KnownName(f[1])').replace('new Collection{Id=id,Flags=flags,Icon=', 'new Collection{Id=id,Title=f[1],Flags=flags,Icon=')
  source=source.replace('CreateNewCollection(Name,','CreateNewCollection(DisplayName,').replace('ModifyCollectionInfo(target.Id,Name,','ModifyCollectionInfo(target.Id,DisplayName,').replace('ModifyCollectionInfo(id,Name,','ModifyCollectionInfo(id,DisplayName,')
  source=source.replace('selected=new Collection{Id=id,Flags=1,Icon=icon};','selected=new Collection{Id=id,Title=DisplayName,Flags=1,Icon=icon};')
  anchor='   List<object> presets=UserToolUtils.GetCollectionPresetList(id);'
  assert source.count(anchor)==1
  source=source.replace(anchor,'   // A language change renames the same native collection, even when all\n   // products are already present. Recognize old localized titles on new saves.\n   if(Managed(selected)&&selected.Title!=DisplayName){if(!UserToolUtils.ModifyCollectionInfo(id,DisplayName,flags,icon,true))complete=false;else{List<Collection> renamed;bool found=false;if(Read(out renamed))foreach(Collection row in renamed)if(row.Id==id&&row.Title==DisplayName){found=true;break;}if(!found)complete=false;}}\n'+anchor)
 else:
  source=re.sub(r'  private static readonly string\[\] KnownNames=.*?;',lambda _:declaration,source,count=1)
 # In-place writes preserve the canonical source/compatibility hardlink.
 with path.open('w',encoding='utf8',newline='')as stream:stream.write(source)
 report=dict(version='0.30.0',file=path.relative_to(B).as_posix(),before_sha256=before,sha256=sha(path),names=sorted(titles),brand_id=BRAND)
 (O/'research/collection_localization_edits.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
 print('Collection title localized; '+str(len(titles))+' persisted names recognized.')
if __name__=='__main__':main()
