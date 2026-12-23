using System.Collections.Generic;
using Sims3.Gameplay.Autonomy;
using Sims3.SimIFace;

namespace Sims3.Gameplay.ActorSystems;

[Persistable]
public class PosturePreconditionSetData
{
	private List<CommodityKind> mPreconditions;

	private float mValue;

	public CommodityKind Commodity
	{
		get
		{
			if (mPreconditions.Count > 0)
			{
				return mPreconditions[0];
			}
			return CommodityKind.None;
		}
	}

	public IEnumerable<CommodityKind> Conditions => mPreconditions;

	public float Value => mValue;

	private PosturePreconditionSetData()
	{
	}

	public PosturePreconditionSetData(CommodityKind posture, float value)
	{
		mPreconditions = new List<CommodityKind>();
		mPreconditions.Add(posture);
		mValue = value;
	}

	public void AddCheck(CommodityKind postureCheck)
	{
		mPreconditions.Add(postureCheck);
	}

	public bool ContainsCheck(CommodityKind postureCheck)
	{
		return mPreconditions.Contains(postureCheck);
	}

	public void AddConditions(List<CommodityKind> commodities)
	{
		mPreconditions.AddRange(commodities);
	}
}
