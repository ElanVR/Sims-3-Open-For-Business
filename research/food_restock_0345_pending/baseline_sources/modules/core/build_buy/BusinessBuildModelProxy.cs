// Forward the actual native UI contracts; selection changes prices before native creation.
using System;using System.Collections.Generic;using Sims3.SimIFace;using Sims3.SimIFace.BuildBuy;using Sims3.UI;using Sims3.UI.Hud;using Sims3.UI.InteriorDesigner;using Sims3.UI.Store;
namespace Elanvr.OpenForBusiness{internal sealed class BusinessBuildModelProxy:IBuyModel,IBuildModel{
internal readonly IBuildBuyModel Native;private IBuyModel Buy{get{return (IBuyModel)Native;}}private IBuildModel Build{get{return (IBuildModel)Native;}}public BusinessBuildModelProxy(IBuildBuyModel model){Native=model;}
public bool FromGameEntry{get{return Native.FromGameEntry;}}
public int AvailableFunds{get{return Native.AvailableFunds;}}
public IInventory FamilyInventory{get{return Native.FamilyInventory;}}
public IBBCollectionInfo CollectionInfo{get{return Native.CollectionInfo;}}
public IRenovationModel InteriorDesignerModel{get{return Native.InteriorDesignerModel;}}
public event FundsChangedDelegate FundsChanged{add{Native.FundsChanged+=value;}remove{Native.FundsChanged-=value;}}
public event StoreTNSItemSelected StoreTNSItemSelected{add{Native.StoreTNSItemSelected+=value;}remove{Native.StoreTNSItemSelected-=value;}}
public void OnEnteredDesignMode(){Native.OnEnteredDesignMode();}
public void OnStoreTNSItemSelected(IFeaturedStoreItem product){Native.OnStoreTNSItemSelected(product);}
public bool IsCommunityLot(ulong lotId){return Native.IsCommunityLot(lotId);}
public bool NoCharge(){return Native.NoCharge();}
public ThumbnailKey GetObjectThumbnailKey(ObjectGuid objGuid, ThumbnailSize size){return Native.GetObjectThumbnailKey(objGuid,size);}
public ThumbnailKey GetObjectProductThumbnailKey(ObjectGuid objGuid, ThumbnailSize size){return Native.GetObjectProductThumbnailKey(objGuid,size);}
public uint[] GetObjectPresetIdList(ObjectGuid objGuid){return Native.GetObjectPresetIdList(objGuid);}
public string GetPresetString(ResourceKey objKey){return Native.GetPresetString(objKey);}
public string GetObjectCatalogName(ObjectGuid objGuid){return Native.GetObjectCatalogName(objGuid);}
public string GetObjectDescription(ObjectGuid objGuid){return Native.GetObjectDescription(objGuid);}
public int GetObjectValue(ObjectGuid objGuid){return Native.GetObjectValue(objGuid);}
public void UnhideAndAddToWorld(ObjectGuid objGuid){Native.UnhideAndAddToWorld(objGuid);}
public ResourceKey GetObjectProductKey(ObjectGuid objGuid){return Native.GetObjectProductKey(objGuid);}
public BuildBuyProduct GetObjectProduct(ObjectGuid objGuid){return Native.GetObjectProduct(objGuid);}
public void LoadMoodletXML(){Native.LoadMoodletXML();}
public bool MoodletEffectData(uint id, out string localizedName){return Native.MoodletEffectData(id,out localizedName);}
public bool MoodletIconData(uint id, out string localizedName, out ResourceKey resourceKey){return Native.MoodletIconData(id,out localizedName,out resourceKey);}
public bool GetMoodletIconInfo(ObjectGuid objGuid, ref uint iconId, ref uint iconDegree){return Native.GetMoodletIconInfo(objGuid,ref iconId,ref iconDegree);}
public uint[] GetMoodletEffectTextIds(ObjectGuid objGuid){return Native.GetMoodletEffectTextIds(objGuid);}
public uint[] GetMoodletEffectTextValues(ObjectGuid objGuid){return Native.GetMoodletEffectTextValues(objGuid);}
public Vector3 GetLotPosition(ulong lotId){return Native.GetLotPosition(lotId);}
public void EnterBlueprintMode(ulong lotId){Native.EnterBlueprintMode(lotId);}
public void ExitBlueprintMode(){Native.ExitBlueprintMode();}
public void TransitionToBlueprintMode(ulong lotId, bool isBuyMode){Native.TransitionToBlueprintMode(lotId,isBuyMode);}
public void TransitionToBuyMode(ulong lotId, EventArgs optionalArgs){Native.TransitionToBuyMode(lotId,optionalArgs);}
public bool IsResort(ulong lotId){return Native.IsResort(lotId);}
public void EnterBuyMode(ulong lotId){WholesaleCatalog.RestorePrices();Buy.EnterBuyMode(lotId);}
public void ExitBuyMode(){WholesaleCatalog.RestorePrices();Buy.ExitBuyMode();}
public void TransitionToBuildMode(ulong lotId, EventArgs optionalArgs){Buy.TransitionToBuildMode(lotId,optionalArgs);}
public bool GetShowBuyProduct(BuildBuyProduct product, uint categoryFlags){return Buy.GetShowBuyProduct(product,categoryFlags);}
public void SelectBuyProduct(BuildBuyProduct product, bool bHide){WholesaleCatalog.Select(product,false);Buy.SelectBuyProduct(product,BusinessBuildTools.Wholesale&&BusinessBuildTools.Valid?WholesaleCatalog.HideSelected(product):bHide);}
public void SelectBuyPreset(BuildBuyPreset preset, bool bHide){WholesaleCatalog.Select(preset==null?null:preset.Product,false);Buy.SelectBuyPreset(preset,BusinessBuildTools.Wholesale&&BusinessBuildTools.Valid?WholesaleCatalog.HideSelected(preset==null?null:preset.Product):bHide);}
public bool CanObjectBeSold(ObjectGuid obj){return Buy.CanObjectBeSold(obj);}
public string ActorsUsingObject(ObjectGuid obj){return Buy.ActorsUsingObject(obj);}
public uint GetBuildCurrCatalogButtonId(){return Buy.GetBuildCurrCatalogButtonId();}
public void SetBuildCurrCatalogButtonId(uint id){Buy.SetBuildCurrCatalogButtonId(id);}
public bool IsCurrCatalogButtonIdSet(){return Buy.IsCurrCatalogButtonIdSet();}
public uint GetLastRoomFilter(){return Buy.GetLastRoomFilter();}
public void SetLastRoomFilter(uint filter){Buy.SetLastRoomFilter(filter);}
public bool GetLastRoomSubCategoryFilter(uint key, ref int value){return Buy.GetLastRoomSubCategoryFilter(key,ref value);}
public void SetLastRoomSubCategoryFilter(uint key, int value){Buy.SetLastRoomSubCategoryFilter(key,value);}
public bool GetLastCategoryFilter(uint key, ref uint value){return Buy.GetLastCategoryFilter(key,ref value);}
public void SetLastCategoryFilter(uint key, uint value){Buy.SetLastCategoryFilter(key,value);}
public bool GetLastSubCategoryFilter(uint key, ref ulong value, ref ulong value2){return Buy.GetLastSubCategoryFilter(key,ref value,ref value2);}
public void SetLastSubCategoryFilter(uint key, ulong value, ulong value2){Buy.SetLastSubCategoryFilter(key,value,value2);}
public void SellAllItems(List<ObjectGuid> itemsToSell){Buy.SellAllItems(itemsToSell);}
public void SetShopMode(bool enabled, Function updateCallback){Buy.SetShopMode(enabled,updateCallback);}
public bool IsInShopMode(){return Buy.IsInShopMode();}
public void SimPointsChanged(){Buy.SimPointsChanged();}
public void EnterBuildMode(ulong lotId){WholesaleCatalog.RestorePrices();Build.EnterBuildMode(lotId);}
public void ExitBuildMode(){WholesaleCatalog.RestorePrices();Build.ExitBuildMode();}
public bool GetShowBuildProduct(BuildBuyProduct product, uint categoryFlags){return Build.GetShowBuildProduct(product,categoryFlags);}
public void SelectBuildProduct(uint toolID, BuildBuyProduct product){WholesaleCatalog.Select(product,true);Build.SelectBuildProduct(toolID,product);}
public void SelectBuildPreset(uint toolID, BuildBuyPreset preset){WholesaleCatalog.Select(preset==null?null:preset.Product,true);Build.SelectBuildPreset(toolID,preset);}
public void SetAutoroofActive(bool enable, BuildBuyProduct roofProduct){WholesaleCatalog.Select(null,true);Build.SetAutoroofActive(enable,roofProduct);}
public bool IsAutoRoofEnabled(){return Build.IsAutoRoofEnabled();}
public bool IsAutoRoofActive(){return Build.IsAutoRoofActive();}
public bool AreRoofChangesAllowed(){return Build.AreRoofChangesAllowed();}
public BuildBuyProduct GetAutoRoofProduct(){return Build.GetAutoRoofProduct();}
public bool IsLotEmptyOfObjects(ulong lotId){return Build.IsLotEmptyOfObjects(lotId);}
}}