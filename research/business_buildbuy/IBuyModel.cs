using System;
using System.Collections.Generic;
using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;

namespace Sims3.UI;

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
