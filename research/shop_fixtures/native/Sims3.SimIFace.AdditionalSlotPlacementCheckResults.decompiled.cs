namespace Sims3.SimIFace;

public class AdditionalSlotPlacementCheckResults
{
	private SlotPlacementCheckResults mResults;

	public bool IsCompatibleUpgrade
	{
		get
		{
			return 0 != (mResults & SlotPlacementCheckResults.CompatibleUpgrade);
		}
		set
		{
			if (value)
			{
				mResults |= SlotPlacementCheckResults.CompatibleUpgrade;
			}
			else
			{
				mResults &= ~SlotPlacementCheckResults.CompatibleUpgrade;
			}
		}
	}

	public bool IgnoreSlotPlacementFlags
	{
		get
		{
			return 0 != (mResults & SlotPlacementCheckResults.OverrideSlotPlacementFlags);
		}
		set
		{
			if (value)
			{
				mResults |= SlotPlacementCheckResults.OverrideSlotPlacementFlags;
			}
			else
			{
				mResults &= ~SlotPlacementCheckResults.OverrideSlotPlacementFlags;
			}
		}
	}

	public bool IgnoreIntersectionCheck
	{
		get
		{
			return 0 != (mResults & SlotPlacementCheckResults.OverrideIntersectionCheck);
		}
		set
		{
			if (value)
			{
				mResults |= SlotPlacementCheckResults.OverrideIntersectionCheck;
			}
			else
			{
				mResults &= ~SlotPlacementCheckResults.OverrideIntersectionCheck;
			}
		}
	}

	public bool CacheResult
	{
		get
		{
			return 0 == (mResults & SlotPlacementCheckResults.DoNotCacheResult);
		}
		set
		{
			if (!value)
			{
				mResults |= SlotPlacementCheckResults.DoNotCacheResult;
			}
			else
			{
				mResults &= ~SlotPlacementCheckResults.DoNotCacheResult;
			}
		}
	}

	public SlotPlacementCheckResults GetResults()
	{
		return mResults;
	}
}
