using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness{
 // Generated typed forwarding boundary. Only catalog list queries have a predicate.
 public sealed class CatalogToolProxy:IUserToolUtils{
 public readonly IUserToolUtils Inner;public CatalogToolProxy(IUserToolUtils inner){Inner=inner;}
 public void InitUserToolManager(){Inner.InitUserToolManager();}
 public void ShutdownUserToolManager(){Inner.ShutdownUserToolManager();}
 public void ToolInputGeneric(uint inputID, float floatParam1, float floatParam2, int intParam1, int intParam2){Inner.ToolInputGeneric(inputID,floatParam1,floatParam2,intParam1,intParam2);}
 public void UserToolGeneric(uint funcId, ResourceKey productKey, uint presetId){Inner.UserToolGeneric(funcId,productKey,presetId);}
 public bool SetCurrentUserTool(int toolID, ResourceKey arg1, ResourceKey arg2, ResourceKey arg3, string arg4, uint flags){return Inner.SetCurrentUserTool(toolID,arg1,arg2,arg3,arg4,flags);}
 public void SetUserToolMode(uint mode){Inner.SetUserToolMode(mode);}
 public string FeaturedItemGeneric(ulong productId, uint funcID, uint arg0, ref uint retUint32, ref ResourceKey retResKey, ref float retFloat, ref ulong retUint64){return Inner.FeaturedItemGeneric(productId,funcID,arg0,ref retUint32,ref retResKey,ref retFloat,ref retUint64);}
 public string ProductGeneric(uint productHandle, uint funcID, ref uint retUint32, ref ResourceKey retResKey, ref float retFloat){return Inner.ProductGeneric(productHandle,funcID,ref retUint32,ref retResKey,ref retFloat);}
 public uint GetProductCategory(uint productHandler, uint productType){return Inner.GetProductCategory(productHandler,productType);}
 public bool IsBlueprintOnLot(){return Inner.IsBlueprintOnLot();}
 public void DeleteBlueprintsOnLot(){Inner.DeleteBlueprintsOnLot();}
 public uint[] GetObjectProductListFiltered(uint buyCategoryFlag, uint buildCategoryFlag, ulong buySubCategoryFlag, ulong buySubCategory2Flag, ulong buyRoomSubCategoryFlag, ulong excludeBuyRoomSubCategoryFlag, uint includeRoomFlag, uint exxcludeRoomFlag, uint showAllInCatFlag){return BusinessCatalogIdentity.FilterHandles(Inner,Inner.GetObjectProductListFiltered(buyCategoryFlag,buildCategoryFlag,buySubCategoryFlag,buySubCategory2Flag,buyRoomSubCategoryFlag,excludeBuyRoomSubCategoryFlag,includeRoomFlag,exxcludeRoomFlag,showAllInCatFlag),false);}
 public void OnClose(){Inner.OnClose();}
 public void FlushCommandQueues(){Inner.FlushCommandQueues();}
 public uint GetProduct(uint productType, ResourceKey resKey){return Inner.GetProduct(productType,resKey);}
 public uint[] GetProductSet(uint productType, uint productSetID){return Inner.GetProductSet(productType,productSetID);}
 public uint GetPresetIdFromProductAndString(uint productHandle, string preset, bool bAllowApproxMatch){return Inner.GetPresetIdFromProductAndString(productHandle,preset,bAllowApproxMatch);}
 public uint[] GetProductList(uint productType){return BusinessCatalogIdentity.FilterHandles(Inner,Inner.GetProductList(productType),false);}
 public uint[] GetTerrainProductListByCategory(uint category){return BusinessCatalogIdentity.FilterHandles(Inner,Inner.GetTerrainProductListByCategory(category),false);}
 public uint[] GetWallPatternProductListByType(uint wallPatternType){return BusinessCatalogIdentity.FilterHandles(Inner,Inner.GetWallPatternProductListByType(wallPatternType),false);}
 public uint[] GetWallPatternPresetListByType(uint wallPatternType){return BusinessCatalogIdentity.FilterHandles(Inner,Inner.GetWallPatternPresetListByType(wallPatternType),true);}
 public uint[] GetFloorPatternProductListByType(uint floorPatternType){return BusinessCatalogIdentity.FilterHandles(Inner,Inner.GetFloorPatternProductListByType(floorPatternType),false);}
 public uint[] GetFloorPatternPresetListByType(uint floorPatternType){return BusinessCatalogIdentity.FilterHandles(Inner,Inner.GetFloorPatternPresetListByType(floorPatternType),true);}
 public uint[] GetDeckProductListByType(uint deckType, int subcatType){return BusinessCatalogIdentity.FilterHandles(Inner,Inner.GetDeckProductListByType(deckType,subcatType),false);}
 public uint[] GetRoofProductList(bool isDiagonal){return BusinessCatalogIdentity.FilterHandles(Inner,Inner.GetRoofProductList(isDiagonal),false);}
 public string[] GetCollectionList(){return Inner.GetCollectionList();}
 public uint[] GetCollectionPresetList(ulong collectionId){return BusinessCatalogIdentity.FilterHandles(Inner,Inner.GetCollectionPresetList(collectionId),true);}
 public ulong CreateNewCollection(string collectionName, uint flags, ResourceKey iconKey){return Inner.CreateNewCollection(collectionName,flags,iconKey);}
 public bool ModifyCollectionInfo(ulong collectionId, string collectionName, uint flags, ResourceKey iconKey){return Inner.ModifyCollectionInfo(collectionId,collectionName,flags,iconKey);}
 public void DeleteCollection(ulong collectionId){Inner.DeleteCollection(collectionId);}
 public void UpdateItemInCollection(bool bAdd, ulong collectionId, ResourceKey productKey, uint presetId){Inner.UpdateItemInCollection(bAdd,collectionId,productKey,presetId);}
 public void SetCollectionOrder(ulong[] newOrder){Inner.SetCollectionOrder(newOrder);}
 public void SetItemOrderInCollection(ulong collectionId, byte[] itemKeys, uint[] itemPresetIds){Inner.SetItemOrderInCollection(collectionId,itemKeys,itemPresetIds);}
 public ulong[] GetFeaturedCASItemsListFiltered(uint bodyPart, uint outfitTypeFlags, uint ageGenderFlags, uint numNonSetItems, bool isHat){return Inner.GetFeaturedCASItemsListFiltered(bodyPart,outfitTypeFlags,ageGenderFlags,numNonSetItems,isHat);}
 public ulong[] GetFeaturedMainMenuItemsList(){return Inner.GetFeaturedMainMenuItemsList();}
 public ulong[] GetTNSFeatureItem(){return Inner.GetTNSFeatureItem();}
 public ulong[] GetTNSListFeatureItems(){return Inner.GetTNSListFeatureItems();}
 public ulong[] GetFeaturedItemsList(uint productType){return Inner.GetFeaturedItemsList(productType);}
 public ulong[] GetFeaturedItemsListFiltered(uint buyCategoryFlag, uint buildCategoryFlag, ulong buySubCategoryFlag, ulong buySubCategoryFlag2, ulong buyRoomSubCategoryFlag, ulong excludeBuyRoomSubCategoryFlag, uint includeRoomFlag, uint exxcludeRoomFlag){return Inner.GetFeaturedItemsListFiltered(buyCategoryFlag,buildCategoryFlag,buySubCategoryFlag,buySubCategoryFlag2,buyRoomSubCategoryFlag,excludeBuyRoomSubCategoryFlag,includeRoomFlag,exxcludeRoomFlag);}
 public void TryBuyingStoreFeaturedItem(ulong itemId){Inner.TryBuyingStoreFeaturedItem(itemId);}
 public void MainMenuFeaturedSetUpdate(ulong itemId){Inner.MainMenuFeaturedSetUpdate(itemId);}
 public void IncViewCountStoreFeaturedItem(ulong itemId){Inner.IncViewCountStoreFeaturedItem(itemId);}
 public void SaveViewCountStoreFeaturedItem(){Inner.SaveViewCountStoreFeaturedItem();}
 public bool ShouldShowFeaturedItemTNS(){return Inner.ShouldShowFeaturedItemTNS();}
 public bool ShouldShowSingleFeaturedItemTNSFirst(){return Inner.ShouldShowSingleFeaturedItemTNSFirst();}
 public uint GetSimPointBalance(){return Inner.GetSimPointBalance();}
 public void ForwardUserToolMouseEvent(uint eventType, float x, float y, uint button, uint modifiers){Inner.ForwardUserToolMouseEvent(eventType,x,y,button,modifiers);}
 public void ForwardUserToolTriggerEvent(uint action, uint triggerCode){Inner.ForwardUserToolTriggerEvent(action,triggerCode);}
 public bool IsCatalogLoaded(){return Inner.IsCatalogLoaded();}
 public void SetBuildModePriceScale(float s){Inner.SetBuildModePriceScale(s);}
 public float GetBuildModePriceScale(){return Inner.GetBuildModePriceScale();}
 public void SetBuyModePriceScale(float s){Inner.SetBuyModePriceScale(s);}
 public float GetBuyModePriceScale(){return Inner.GetBuyModePriceScale();}
 public void SetElectronicsPriceScale(float s){Inner.SetElectronicsPriceScale(s);}
 public float GetElectronicsPriceScale(){return Inner.GetElectronicsPriceScale();}
 public bool CheckObjectPlacement(uint productHandle, uint checkForType){return Inner.CheckObjectPlacement(productHandle,checkForType);}
 public string CheckDeleteObject(ulong objId){return Inner.CheckDeleteObject(objId);}
 public bool TerrainSculptToolActive(){return Inner.TerrainSculptToolActive();}
 public bool TerrainPaintToolActive(){return Inner.TerrainPaintToolActive();}
 public bool IsUserToolBusy(){return Inner.IsUserToolBusy();}
 public uint[] GetObjectProductPresetIdList(ResourceKey resKey){return Inner.GetObjectProductPresetIdList(resKey);}
 public string GetPresetString(ResourceKey objKey){return Inner.GetPresetString(objKey);}
 public bool GetMoodletIconInfo(ResourceKey objKey, ref uint iconId, ref uint iconDegree){return Inner.GetMoodletIconInfo(objKey,ref iconId,ref iconDegree);}
 public uint[] GetMoodletEffectTextIds(ResourceKey objKey){return Inner.GetMoodletEffectTextIds(objKey);}
 public uint[] GetMoodletEffectTextValues(ResourceKey objKey){return Inner.GetMoodletEffectTextValues(objKey);}
}}
