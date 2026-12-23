using System;
using System.Collections.Generic;
using System.Globalization;
using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public static class BusinessCatalogCollection
 {
  private static readonly string[] KnownNames=new string[]{"Aberto Para Negócios","Aberto para Negócios","Abren Negocios","Arbetsliv","Forretningsliv","Funky Business","Gaan het Maken","Kauppa auki","La bonne affaire","Megnyitottunk – Vár az üzlet!","Open For Business","Open for Business","Ve světě podnikání","Własny biznes","Ανοιχτές Επιχειρήσεις","Бизнес","เปิดโลกธุรกิจ เนรมิตฝัน","ハッピーショップライフ！","我要开店","開店達人","나도 사장님"};
  private static string DisplayName{get{return OFBLocalization.Text("Abren Negocios");}}
  private static bool KnownName(string value){return Array.IndexOf(KnownNames,value)>=0;}
  // Independent extension: the accepted legacy fixture catalog and hidden
  // architecture/prop lists retain their resource identities and membership.
  public const ulong SalonChairProduct=0x995D9FDEBD1690B5UL;
  public const ulong PetCatProduct=0x16C069EE5AF6AB51UL,PetDogProduct=0xD71A2486CC90E18FUL;
  private static bool PetProduct(ulong key){return key==PetCatProduct||key==PetDogProduct;}
  // 0.37.4: the massage table and the lemonade stand (0.37.0) were never added to the collection.
  public const ulong MassageTableProduct=0xB907F9DFD41E37AEUL,LemonadeStandProduct=0x882E3C34F0ADAB90UL;
  private static bool MassageLemonadeProduct(ulong key){return key==MassageTableProduct||key==LemonadeStandProduct;}
  private static uint GroupFor(ulong key){return PetProduct(key)?0x48000000u:0u;}
  private static List<ulong> Products()
  {List<ulong> products=new List<ulong>(FixtureCatalog.VisibleProducts);if(!products.Contains(SalonChairProduct))products.Add(SalonChairProduct);if(GameUtils.IsInstalled(ProductVersion.EP5)){products.Add(PetCatProduct);products.Add(PetDogProduct);}
#if GAME
   foreach(ulong product in WorkbenchCatalogProducts.VisibleProducts)if(!products.Contains(product))products.Add(product);
   foreach(ulong product in new ulong[]{MassageTableProduct,LemonadeStandProduct})if(!products.Contains(product))products.Add(product);
#endif
   return products;}
  private static int ExpectedProducts{get{return Products().Count;}}
  private static readonly ResourceKey DefaultIcon=new ResourceKey(0xDBD691576594BBACUL,0x2f7d0004,0);
  private const ulong LegacyIcon=0x4AB8F1126C504A9AUL;
  // Icon key that collections created before 0.39.0 still store in the
  // user's native collection list; Ensure moves them to DefaultIcon.
  private const ulong PreviousIcon=0x8F16CE76E0B773F3UL;
  private sealed class Collection{public ulong Id;public string Title;public uint Flags;public ResourceKey Icon;}
  private static Window Main;private static bool Queued,Done;private static DateTime Next;private static int Attempts;
  public static void Start(){if(Main!=null)return;Main=UIManager.GetMainWindow();if(Main!=null&&!Main.Disposed){Main.Tick+=Tick;Done=false;Attempts=0;Next=DateTime.UtcNow.AddSeconds(1);}else Main=null;}
  private static void Tick(WindowBase window,UIEventArgs args)
  {if(!Bootstrap.Ready||!BusinessContext.Editing||Done||Queued||DateTime.UtcNow<Next)return;Queued=true;BusinessBuildTools.Defer(delegate{Queued=false;try{Done=Ensure();}catch(Exception ex){Bootstrap.Error("Business collection",ex);}Attempts++;Next=DateTime.UtcNow.AddSeconds(Attempts>=3?30:3);});}
  private static bool Hex(string text,out ulong value)
  {
   value=0;if(text==null)return false;text=text.Trim();if(text.StartsWith("0x",StringComparison.OrdinalIgnoreCase))text=text.Substring(2);
   return UInt64.TryParse(text,NumberStyles.HexNumber,CultureInfo.InvariantCulture,out value);
  }
  private static bool UInt(string text,out uint value)
  {if(UInt32.TryParse(text,out value))return true;ulong parsed;if(text!=null&&text.Trim().StartsWith("0x",StringComparison.OrdinalIgnoreCase)&&Hex(text,out parsed)&&parsed<=UInt32.MaxValue){value=(uint)parsed;return true;}value=0;return false;}
  private static bool Read(out List<Collection> result)
  {
   result=new List<Collection>();string[] list=UserToolUtils.GetCollectionList();if(list==null)return false;
   // Collections are global user data, not per-save data. The native UI parses
   // IDs/icons with ParserFunctions.ParseHex, which expects the 0x prefix.
   foreach(string row in list){if(String.IsNullOrEmpty(row))continue;string[] f=row.Split(new char[]{'\u001d'});if(f.Length<2||!KnownName(f[1]))continue;
    ulong id,instance;uint flags,type,group;if(f.Length<6||!Hex(f[0],out id)||id==0||!UInt(f[5],out flags)||!UInt(f[2],out type)||!Hex(f[3],out instance)||!UInt(f[4],out group))return false;
    bool duplicate=false;foreach(Collection existing in result)if(existing.Id==id){duplicate=true;break;}if(!duplicate)result.Add(new Collection{Id=id,Title=f[1],Flags=flags,Icon=new ResourceKey(instance,type,group)});
   }return true;
  }
  private static bool Managed(Collection entry)
  {return (entry.Flags&1)!=0&&entry.Icon.TypeId==DefaultIcon.TypeId&&entry.Icon.GroupId==DefaultIcon.GroupId&&(entry.Icon.InstanceId==DefaultIcon.InstanceId||entry.Icon.InstanceId==LegacyIcon||entry.Icon.InstanceId==PreviousIcon);}
  private static Collection Select(List<Collection> entries)
  {foreach(Collection entry in entries)if(entry.Id==Registry.Data.BusinessCollectionId)return entry;foreach(Collection entry in entries)if(Managed(entry))return entry;return entries.Count==0?null:entries[0];}
  private static ulong Find(out uint flags,out ResourceKey icon)
  {flags=1;icon=DefaultIcon;List<Collection> entries;if(!Read(out entries))return 0;Collection entry=Select(entries);if(entry==null)return 0;flags=entry.Flags;icon=entry.Icon;return entry.Id;}
  private static bool SameResource(ResourceKey a,ResourceKey b){return a.TypeId==b.TypeId&&a.GroupId==b.GroupId&&a.InstanceId==b.InstanceId;}
  private static bool Contains(List<object> entries,BuildBuyPreset wanted)
  {if(entries==null)return false;ResourceKey key=wanted.Product.ProductResourceKey;foreach(object item in entries){BuildBuyPreset preset=item as BuildBuyPreset;if(preset==null||preset.Product==null||preset.ID!=wanted.ID)continue;ResourceKey saved=preset.Product.ProductResourceKey;if(saved.TypeId==key.TypeId&&saved.GroupId==key.GroupId&&saved.InstanceId==key.InstanceId)return true;}return false;}
  private static bool Ours(ResourceKey key){
#if GAME
   if(WorkbenchCatalogProducts.Contains(key))return true;
   if(key.TypeId==0x319e4f1d&&key.GroupId==0&&MassageLemonadeProduct(key.InstanceId))return true;
#endif
   return key.TypeId==0x319e4f1d&&(key.GroupId==0x48000000&&PetProduct(key.InstanceId)||key.GroupId==0&&(key.InstanceId==SalonChairProduct||Array.IndexOf(FixtureCatalog.VisibleProducts,key.InstanceId)>=0||Array.IndexOf(FixtureCatalog.HiddenAwningProducts,key.InstanceId)>=0));}
  private static int PruneAwnings(ulong id)
  {int removed=0;List<object> list=UserToolUtils.GetCollectionPresetList(id);if(list!=null)foreach(object item in list){BuildBuyPreset preset=item as BuildBuyPreset;if(preset==null||preset.Product==null)continue;ResourceKey key=preset.Product.ProductResourceKey;if(key.TypeId==0x319e4f1d&&key.GroupId==0&&Array.IndexOf(FixtureCatalog.HiddenAwningProducts,key.InstanceId)>=0){UserToolUtils.UpdateItemInCollection(false,id,key,preset.ID);removed++;}}return removed;}
  private static bool OnlyModEntries(List<object> entries)
  {if(entries==null||entries.Count==0)return false;List<ulong> products=new List<ulong>();foreach(object item in entries){BuildBuyPreset preset=item as BuildBuyPreset;if(preset==null||preset.Product==null)return false;ResourceKey key=preset.Product.ProductResourceKey;if(!Ours(key))return false;if(Array.IndexOf(FixtureCatalog.VisibleProducts,key.InstanceId)>=0&&!products.Contains(key.InstanceId))products.Add(key.InstanceId);}return products.Count==FixtureCatalog.VisibleProducts.Length;}
  private static bool Consolidate(Collection target,List<Collection> collections)
  {
   if(!Managed(target))return true;bool complete=true;int removed=0;
   foreach(Collection source in collections){if(source.Id==target.Id||!Managed(source))continue;List<object> entries=UserToolUtils.GetCollectionPresetList(source.Id);if(!OnlyModEntries(entries))continue;
    List<object> existing=UserToolUtils.GetCollectionPresetList(target.Id);if(existing==null){complete=false;continue;}
    foreach(object item in entries){BuildBuyPreset preset=(BuildBuyPreset)item;if(Contains(existing,preset))continue;UserToolUtils.UpdateItemInCollection(true,target.Id,preset.Product.ProductResourceKey,preset.ID);existing.Add(preset);}
    if(!UserToolUtils.ModifyCollectionInfo(target.Id,DisplayName,target.Flags,target.Icon,false)){complete=false;continue;}
    // Never delete a source until all its exact product/preset pairs have
    // survived native readback. User additions in the target remain intact.
    existing=UserToolUtils.GetCollectionPresetList(target.Id);bool copied=true;foreach(object item in entries)if(!Contains(existing,(BuildBuyPreset)item)){copied=false;break;}if(!copied){complete=false;continue;}
    UserToolUtils.DeleteCollection(source.Id,false);removed++;if(Registry.Data.BusinessCollectionId==source.Id)Registry.Data.BusinessCollectionId=target.Id;
   }
   if(removed>0){UserToolUtils.ModifyCollectionInfo(target.Id,DisplayName,target.Flags,target.Icon,true);Bootstrap.Trace("OFB_COLLECTION_MERGE; kept="+target.Id+"; removed="+removed);}
   return complete;
  }
  public static bool Ensure()
  {
   if(!Bootstrap.Ready||!BusinessContext.Editing)return false;List<Collection> collections;if(!Read(out collections)){Bootstrap.Trace("OFB_COLLECTION; enumeration=not-ready; create=false");return false;}Collection selected=Select(collections);uint flags=selected==null?1:selected.Flags;ResourceKey icon=selected==null?DefaultIcon:selected.Icon;ulong id=selected==null?0:selected.Id;
   List<BuildBuyProduct> products=new List<BuildBuyProduct>();bool complete=true;
   foreach(ulong key in Products()){BuildBuyProduct product=UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Object,new ResourceKey(key,0x319e4f1d,GroupFor(key)));if(product==null){complete=false;continue;}products.Add(product);}
   if(products.Count==0)return false;
   if(id==0){id=UserToolUtils.CreateNewCollection(DisplayName,1,icon,false);if(id==0)return false;Registry.Data.BusinessCollectionId=id;selected=new Collection{Id=id,Title=DisplayName,Flags=1,Icon=icon};}
   // A language change renames the same native collection, even when all
   // products are already present. Recognize old localized titles on new saves.
   if(Managed(selected)&&(selected.Title!=DisplayName||selected.Icon.InstanceId!=DefaultIcon.InstanceId)){icon=DefaultIcon;if(!UserToolUtils.ModifyCollectionInfo(id,DisplayName,flags,icon,true))complete=false;else{List<Collection> renamed;bool found=false;if(Read(out renamed))foreach(Collection row in renamed)if(row.Id==id&&row.Title==DisplayName&&row.Icon.InstanceId==DefaultIcon.InstanceId){selected.Title=DisplayName;selected.Icon=icon;found=true;break;}if(!found)complete=false;}}
   List<object> presets=UserToolUtils.GetCollectionPresetList(id);List<ResourceKey> present=new List<ResourceKey>();if(presets!=null)foreach(object entry in presets){BuildBuyPreset preset=entry as BuildBuyPreset;if(preset!=null&&preset.Product!=null)present.Add(preset.Product.ProductResourceKey);}
   // Migrate old zero and 0.21.1's shared ID four once. Later user choices
   // (including the fourth color) remain untouched on subsequent loads.
   int added=0;foreach(BuildBuyProduct product in products){ResourceKey key=product.ProductResourceKey;BuildBuyPreset preset=product.NumPresets>0?product.PresetAtIndex(0):null;List<uint> legacy=new List<uint>();bool other=false;if(presets!=null)foreach(object entry in presets){BuildBuyPreset saved=entry as BuildBuyPreset;if(saved==null||saved.Product==null||!SameResource(saved.Product.ProductResourceKey,key))continue;if(preset!=null&&(saved.ID==0&&preset.ID!=0||Registry.Data.BusinessCollectionPresetSchema==0&&Array.IndexOf(FixtureCatalog.VisibleProducts,key.InstanceId)>=0&&saved.ID==4&&preset.ID==1)){if(!legacy.Contains(saved.ID))legacy.Add(saved.ID);}else other=true;}if(legacy.Count>0){foreach(uint old in legacy)UserToolUtils.UpdateItemInCollection(false,id,key,old);if(!other)UserToolUtils.UpdateItemInCollection(true,id,key,preset.ID);added++;continue;}if(present.Exists(delegate(ResourceKey entry){return SameResource(entry,key);}))continue;UserToolUtils.UpdateItemInCollection(true,id,key,preset==null?0:preset.ID);added++;}
   if(added>0)UserToolUtils.ModifyCollectionInfo(id,DisplayName,flags,icon,true);
   // Read native persistence back before accepting the collection as complete.
   List<ResourceKey> actual=new List<ResourceKey>();presets=UserToolUtils.GetCollectionPresetList(id);if(presets!=null)foreach(object entry in presets){BuildBuyPreset preset=entry as BuildBuyPreset;if(preset!=null&&preset.Product!=null)actual.Add(preset.Product.ProductResourceKey);}
   foreach(BuildBuyProduct product in products)if(!actual.Exists(delegate(ResourceKey entry){return SameResource(entry,product.ProductResourceKey);}))complete=false;
   if(complete)Registry.Data.BusinessCollectionPresetSchema=1;
   if(complete&&!Consolidate(selected,collections))complete=false;
   int pruned=PruneAwnings(id);foreach(Collection old in collections)if(old.Id!=id&&Managed(old))pruned+=PruneAwnings(old.Id);if(pruned>0&&!UserToolUtils.ModifyCollectionInfo(id,DisplayName,flags,icon,true))complete=false;
   List<object> remaining=UserToolUtils.GetCollectionPresetList(id);if(remaining==null)complete=false;else foreach(object item in remaining){BuildBuyPreset preset=item as BuildBuyPreset;if(preset!=null&&preset.Product!=null){ResourceKey key=preset.Product.ProductResourceKey;if(key.TypeId==0x319e4f1d&&key.GroupId==0&&Array.IndexOf(FixtureCatalog.HiddenAwningProducts,key.InstanceId)>=0)complete=false;}}
   Bootstrap.Trace("OFB_COLLECTION; id="+id+"; expected="+ExpectedProducts+"; nativeProducts="+products.Count+"; added="+added+"; complete="+complete);return complete;
  }
  public static void RemoveEntries()
  {
   uint flags;ResourceKey icon;ulong id=Find(out flags,out icon);if(id==0)return;List<object> list=UserToolUtils.GetCollectionPresetList(id);if(list==null)return;int retained=0;
   foreach(object entry in list){BuildBuyPreset preset=entry as BuildBuyPreset;if(preset==null||preset.Product==null){retained++;continue;}ResourceKey key=preset.Product.ProductResourceKey;if(Ours(key))UserToolUtils.UpdateItemInCollection(false,id,key,preset.ID);else retained++;}
   if(retained==0&&id==Registry.Data.BusinessCollectionId)UserToolUtils.DeleteCollection(id,true);else UserToolUtils.ModifyCollectionInfo(id,DisplayName,flags,icon,true);Registry.Data.BusinessCollectionId=0;
  }
  public static void Stop(){if(Main!=null&&!Main.Disposed)Main.Tick-=Tick;Main=null;Queued=false;Done=false;Attempts=0;}
 }
}
