using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Interfaces;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Objects.Spawners;

public class WildflowerSpawner : ObjectSpawner
{
	[Tunable]
	[TunableComment("The diameter (in tiles) around minor pet spawners that we'll try to place rgm's within.  Minor pets might be placed outside this depending on the footprints of nearby objects.")]
	private static float kSpawnDiameter = 8f;

	[Tunable]
	[TunableComment("The diameter (in tiles, disregarding elevation difference) around minor pet spawners outside of which we'll consider a spawned minor pet placement invalid.  Each time we try to spawn a rgm we'll try to find a good location for it several times but if each find good location attempt ends up placing it outside this range then we will eventually fail (in which case we'll delete the spawned object and pop up a debug warning dialog saying that the worldbuilder crew should change the location of this spawner to a more route-friendly location). NOTE: This should be tuned with consideration of what the 'kSpawnDiameter' tuning var is set to (this var should not be set any lower than 'kSpawnDiameter' but can be greater than 'kSpawnDiameter' if desired).")]
	private static float kInvalidSpawnDiameter = 10f;

	private ObjectSpawnerTuning mSpawnerTuning = new ObjectSpawnerTuning();

	public override CollectionHelperSearchType SpawnerType => CollectionHelperSearchType.kWildflowers;

	public override ObjectSpawnerTuning TuningObjectSpawner => mSpawnerTuning;

	protected override float SpawnDiameter => kSpawnDiameter;

	protected override float InvalidSpawnDiameter => kInvalidSpawnDiameter;

	protected override IGameObject SpawnObject()
	{
		if (!Wildflower.CanSpawnWildflowers())
		{
			return null;
		}
		IGameObject retObj = Wildflower.CreateRandomWildflowerForSpawner();
		if (retObj == null)
		{
			return null;
		}
		TryPlaceSpawnedObjectInWorld(ref retObj);
		return retObj;
	}

	protected override void OnObjectAddedToInventory(IGameObject obj, Inventory inventory)
	{
		base.OnObjectAddedToInventory(obj, inventory);
	}

	public override ThumbnailKey GetThumbnailKey()
	{
		return new ThumbnailKey(ResourceKey.CreatePNGKey("hud_collection_gem", 0u), ThumbnailSize.Medium);
	}
}
