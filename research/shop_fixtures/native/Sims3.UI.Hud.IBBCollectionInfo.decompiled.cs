using System.Collections.Generic;

namespace Sims3.UI.Hud;

public interface IBBCollectionInfo
{
	List<IBBCollectionData> CollectionData { get; }

	void LoadCollectionsInfo();
}
