using Sims3.UI;using System;using System.Collections.Generic;using Sims3.SimIFace;using Sims3.SimIFace.BuildBuy;using Sims3.UI.Hud;using Sims3.UI.InteriorDesigner;using Sims3.UI.Store;
namespace Sims3.UI{public interface IBuildBuyModel
{
	bool FromGameEntry { get; }

	int AvailableFunds { get; }

	IInventory FamilyInventory { get; }

	IBBCollectionInfo CollectionInfo { get; }

	IRenovationModel InteriorDesignerModel { get; }

	event FundsChangedDelegate FundsChanged;

	event StoreTNSItemSelected StoreTNSItemSelected;

	void OnEnteredDesignMode();

	void OnStoreTNSItemSelected(IFeaturedStoreItem product);

	bool IsCommunityLot(ulong lotId);

	bool NoCharge();

	ThumbnailKey GetObjectThumbnailKey(ObjectGuid objGuid, ThumbnailSize size);

	ThumbnailKey GetObjectProductThumbnailKey(ObjectGuid objGuid, ThumbnailSize size);

	uint[] GetObjectPresetIdList(ObjectGuid objGuid);

	string GetPresetString(ResourceKey objKey);

	string GetObjectCatalogName(ObjectGuid objGuid);

	string GetObjectDescription(ObjectGuid objGuid);

	int GetObjectValue(ObjectGuid objGuid);

	void UnhideAndAddToWorld(ObjectGuid objGuid);

	ResourceKey GetObjectProductKey(ObjectGuid objGuid);

	BuildBuyProduct GetObjectProduct(ObjectGuid objGuid);

	void LoadMoodletXML();

	bool MoodletEffectData(uint id, out string localizedName);

	bool MoodletIconData(uint id, out string localizedName, out ResourceKey resourceKey);

	bool GetMoodletIconInfo(ObjectGuid objGuid, ref uint iconId, ref uint iconDegree);

	uint[] GetMoodletEffectTextIds(ObjectGuid objGuid);

	uint[] GetMoodletEffectTextValues(ObjectGuid objGuid);

	Vector3 GetLotPosition(ulong lotId);

	void EnterBlueprintMode(ulong lotId);

	void ExitBlueprintMode();

	void TransitionToBlueprintMode(ulong lotId, bool isBuyMode);

	void TransitionToBuyMode(ulong lotId, EventArgs optionalArgs);

	bool IsResort(ulong lotId);
}
public interface IBuyModel : IBuildBuyModel
{
	void EnterBuyMode(ulong lotId);

	void ExitBuyMode();

	void TransitionToBuildMode(ulong lotId, EventArgs optionalArgs);

	bool GetShowBuyProduct(BuildBuyProduct product, uint categoryFlags);

	void SelectBuyProduct(BuildBuyProduct product, bool bHide);

	void SelectBuyPreset(BuildBuyPreset preset, bool bHide);

	bool CanObjectBeSold(ObjectGuid obj);

	string ActorsUsingObject(ObjectGuid obj);

	uint GetBuildCurrCatalogButtonId();

	void SetBuildCurrCatalogButtonId(uint id);

	bool IsCurrCatalogButtonIdSet();

	uint GetLastRoomFilter();

	void SetLastRoomFilter(uint filter);

	bool GetLastRoomSubCategoryFilter(uint key, ref int value);

	void SetLastRoomSubCategoryFilter(uint key, int value);

	bool GetLastCategoryFilter(uint key, ref uint value);

	void SetLastCategoryFilter(uint key, uint value);

	bool GetLastSubCategoryFilter(uint key, ref ulong value, ref ulong value2);

	void SetLastSubCategoryFilter(uint key, ulong value, ulong value2);

	void SellAllItems(List<ObjectGuid> itemsToSell);

	void SetShopMode(bool enabled, Function updateCallback);

	bool IsInShopMode();

	void SimPointsChanged();
}
public interface IBuildModel : IBuildBuyModel
{
	void EnterBuildMode(ulong lotId);

	void ExitBuildMode();

	bool GetShowBuildProduct(BuildBuyProduct product, uint categoryFlags);

	void SelectBuildProduct(uint toolID, BuildBuyProduct product);

	void SelectBuildPreset(uint toolID, BuildBuyPreset preset);

	void SetAutoroofActive(bool enable, BuildBuyProduct roofProduct);

	bool IsAutoRoofEnabled();

	bool IsAutoRoofActive();

	bool AreRoofChangesAllowed();

	BuildBuyProduct GetAutoRoofProduct();

	bool IsLotEmptyOfObjects(ulong lotId);

	bool CanObjectBeSold(ObjectGuid obj);

	string ActorsUsingObject(ObjectGuid obj);
}
}
namespace Elanvr.OpenForBusiness{public partial class NativeBuildModel:IBuyModel,IBuildModel{
public bool FromGameEntry{get{return false;}}
public int AvailableFunds{get{return SimState.Owner.Household.Funds;}}
public IInventory FamilyInventory{get{return null;}}
public IBBCollectionInfo CollectionInfo{get{return null;}}
public IRenovationModel InteriorDesignerModel{get{return null;}}
public event FundsChangedDelegate FundsChanged;
public event StoreTNSItemSelected StoreTNSItemSelected;
public void OnEnteredDesignMode(){}
public void OnStoreTNSItemSelected(IFeaturedStoreItem product){}
public bool IsCommunityLot(ulong lotId){return default(bool);}
public bool NoCharge(){return default(bool);}
public ThumbnailKey GetObjectThumbnailKey(ObjectGuid objGuid, ThumbnailSize size){return default(ThumbnailKey);}
public ThumbnailKey GetObjectProductThumbnailKey(ObjectGuid objGuid, ThumbnailSize size){return default(ThumbnailKey);}
public uint[] GetObjectPresetIdList(ObjectGuid objGuid){return default(uint[]);}
public string GetPresetString(ResourceKey objKey){return default(string);}
public string GetObjectCatalogName(ObjectGuid objGuid){return "Native name";}
public string GetObjectDescription(ObjectGuid objGuid){return default(string);}
public int GetObjectValue(ObjectGuid objGuid){return default(int);}
public void UnhideAndAddToWorld(ObjectGuid objGuid){}
public ResourceKey GetObjectProductKey(ObjectGuid objGuid){return default(ResourceKey);}
public BuildBuyProduct GetObjectProduct(ObjectGuid objGuid){return default(BuildBuyProduct);}
public void LoadMoodletXML(){}
public bool MoodletEffectData(uint id, out string localizedName){localizedName=default(string);return default(bool);}
public bool MoodletIconData(uint id, out string localizedName, out ResourceKey resourceKey){localizedName=default(string);resourceKey=default(ResourceKey);return default(bool);}
public bool GetMoodletIconInfo(ObjectGuid objGuid, ref uint iconId, ref uint iconDegree){return default(bool);}
public uint[] GetMoodletEffectTextIds(ObjectGuid objGuid){return default(uint[]);}
public uint[] GetMoodletEffectTextValues(ObjectGuid objGuid){return default(uint[]);}
public Vector3 GetLotPosition(ulong lotId){return default(Vector3);}
public void EnterBlueprintMode(ulong lotId){}
public void ExitBlueprintMode(){}
public void TransitionToBlueprintMode(ulong lotId, bool isBuyMode){}
public void TransitionToBuyMode(ulong lotId, EventArgs optionalArgs){}
public bool IsResort(ulong lotId){return default(bool);}
public void EnterBuyMode(ulong lotId){}
public void ExitBuyMode(){Exits++;}
public void TransitionToBuildMode(ulong lotId, EventArgs optionalArgs){}
public bool GetShowBuyProduct(BuildBuyProduct product, uint categoryFlags){return default(bool);}
public void SelectBuyProduct(BuildBuyProduct product, bool bHide){Choose(product,bHide);}
public void SelectBuyPreset(BuildBuyPreset preset, bool bHide){Choose(preset==null?null:preset.Product,bHide);}
public bool CanObjectBeSold(ObjectGuid obj){return default(bool);}
public string ActorsUsingObject(ObjectGuid obj){return default(string);}
public uint GetBuildCurrCatalogButtonId(){return default(uint);}
public void SetBuildCurrCatalogButtonId(uint id){}
public bool IsCurrCatalogButtonIdSet(){return default(bool);}
public uint GetLastRoomFilter(){return default(uint);}
public void SetLastRoomFilter(uint filter){}
public bool GetLastRoomSubCategoryFilter(uint key, ref int value){return default(bool);}
public void SetLastRoomSubCategoryFilter(uint key, int value){}
public bool GetLastCategoryFilter(uint key, ref uint value){return default(bool);}
public void SetLastCategoryFilter(uint key, uint value){}
public bool GetLastSubCategoryFilter(uint key, ref ulong value, ref ulong value2){return default(bool);}
public void SetLastSubCategoryFilter(uint key, ulong value, ulong value2){}
public void SellAllItems(List<ObjectGuid> itemsToSell){}
public void SetShopMode(bool enabled, Function updateCallback){}
public bool IsInShopMode(){return default(bool);}
public void SimPointsChanged(){}
public void EnterBuildMode(ulong lotId){}
public void ExitBuildMode(){Exits++;}
public bool GetShowBuildProduct(BuildBuyProduct product, uint categoryFlags){return default(bool);}
public void SelectBuildProduct(uint toolID, BuildBuyProduct product){Choose(product,false);}
public void SelectBuildPreset(uint toolID, BuildBuyPreset preset){Choose(preset==null?null:preset.Product,false);}
public void SetAutoroofActive(bool enable, BuildBuyProduct roofProduct){}
public bool IsAutoRoofEnabled(){return default(bool);}
public bool IsAutoRoofActive(){return default(bool);}
public bool AreRoofChangesAllowed(){return default(bool);}
public BuildBuyProduct GetAutoRoofProduct(){return default(BuildBuyProduct);}
public bool IsLotEmptyOfObjects(ulong lotId){return default(bool);}
}}