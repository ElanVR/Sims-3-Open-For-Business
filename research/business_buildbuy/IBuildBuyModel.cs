using System;
using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;
using Sims3.UI.Hud;
using Sims3.UI.InteriorDesigner;
using Sims3.UI.Store;

namespace Sims3.UI;

public interface IBuildBuyModel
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
