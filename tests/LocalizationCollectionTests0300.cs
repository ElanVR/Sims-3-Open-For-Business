using System;using System.IO;using System.Text;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.SimIFace;using Sims3.SimIFace.BuildBuy;
class LocalizationCollectionTests0300{
 static int checks;
 static void Check(bool valid,string label){checks++;if(!valid)throw new Exception(label);}
 static void Main(string[] args){
  Bootstrap.Ready=true;BusinessContext.Editing=true;
  foreach(ulong key in FixtureCatalog.VisibleProducts)UserToolUtils.Products[key]=new BuildBuyProduct{ProductResourceKey=new ResourceKey(key,0x319e4f1d,0),NumPresets=4,FirstPreset=1};
  UserToolUtils.Products[BusinessCatalogCollection.SalonChairProduct]=new BuildBuyProduct{ProductResourceKey=new ResourceKey(BusinessCatalogCollection.SalonChairProduct,0x319e4f1d,0),NumPresets=4,FirstPreset=1};
  UserToolUtils.Reset();UserToolUtils.Existing=true;UserToolUtils.MainName="Open For Business";
  string[][] cases=Array.ConvertAll(File.ReadAllLines(args[0]),delegate(string row){string[] cells=row.Split('\t');cells[1]=Encoding.UTF8.GetString(Convert.FromBase64String(cells[1]));return cells;});
  Check(cases.Length==23,"all 23 native locale slots tested");
  foreach(string[] item in cases){
   StringTable.Locale=item[0];StringTable.Title=item[1];Registry.Data.BusinessCollectionId=0;BusinessCatalogCollection.Stop();
   Check(BusinessCatalogCollection.Ensure(),"locale migration finishes: "+item[0]);
   Check(UserToolUtils.MainName==item[1],"localized native name: "+item[0]);
   Check(UserToolUtils.Creates==0&&UserToolUtils.Deletes==0,"no collection replacement across saves: "+item[0]);
   int adds=UserToolUtils.Updates;Check(BusinessCatalogCollection.Ensure()&&UserToolUtils.Updates==adds,"colors retained across repeated ensure: "+item[0]);
  }
  // A new save has no per-save collection ID, but the global native title is sufficient.
  UserToolUtils.Reset();StringTable.Locale="en-US";StringTable.Title=cases[0][1];
  Check(BusinessCatalogCollection.Ensure()&&UserToolUtils.Creates==1,"first collection creation");ulong identity=Registry.Data.BusinessCollectionId;
  for(int i=cases.Length-1;i>=0;i--){StringTable.Locale=cases[i][0];StringTable.Title=cases[i][1];Registry.Data.BusinessCollectionId=0;Check(BusinessCatalogCollection.Ensure()&&UserToolUtils.Creates==1,"new save reuses translated global collection");}
  Check(identity==0xAB&&UserToolUtils.Presets.Count==FixtureCatalog.VisibleProducts.Length+1,"native ID and product count retained");
  var other=new UserToolUtils.NativeCollection{Id=0xEE,Name="A custom collection"};other.Items.AddRange(UserToolUtils.Presets);UserToolUtils.Others.Add(other);
  StringTable.Locale="es-ES";StringTable.Title="Abren Negocios";UserToolUtils.FailWrites=true;Check(!BusinessCatalogCollection.Ensure(),"failed rename remains retryable");Check(UserToolUtils.Creates==1&&UserToolUtils.Deletes==0,"failed rename cannot create duplicate");UserToolUtils.FailWrites=false;Check(BusinessCatalogCollection.Ensure(),"rename retry succeeds");
  Check(UserToolUtils.Others.Contains(other)&&other.Name=="A custom collection","unrelated same-icon collection preserved");
  var extra=new BuildBuyPreset{Product=new BuildBuyProduct{ProductResourceKey=new ResourceKey(777,0x319e4f1d,0)},ID=13};UserToolUtils.Presets.Add(extra);
  Check(BusinessCatalogCollection.Ensure()&&UserToolUtils.Presets.Contains(extra),"custom product and swatch survive locale rename");
  Console.WriteLine(checks+" assertions passed: 23 locales, stable collection identity, retry, custom data.");
 }
}
namespace Sims3.SimIFace{public static class StringTable{public static string Locale,Title;public static string GetLocale(){return Locale;}public static string GetLocalizedString(ulong key){return key==0x3013008BA85F41C4UL?Locale:key==0x28D403BE741CECF1UL?Title:null;}public static bool GetLocalizedString(string key,out string text){text=key=="Elanvr/OpenForBusiness/Localization:1E3F58D6EA3BC7E6"?Title:null;return text!=null;}}}
