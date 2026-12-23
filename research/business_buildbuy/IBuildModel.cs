using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;

namespace Sims3.UI;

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
