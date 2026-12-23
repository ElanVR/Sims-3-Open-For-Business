using System.Collections.Generic;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interfaces;
using Sims3.SimIFace;

namespace Sims3.Gameplay.ActorSystems;

[Persistable]
public class PreconditionSet
{
	private PosturePreconditionSetData mData;

	public CommodityKind Commodity => mData.Commodity;

	public IEnumerable<CommodityKind> Conditions => mData.Conditions;

	public float Value => mData.Value;

	private PreconditionSet()
	{
	}

	public PreconditionSet(PosturePreconditionSetData data)
	{
		mData = data;
	}

	public float Satisfaction(Posture posture, IGameObject target)
	{
		float num = mData.Value;
		foreach (CommodityKind condition in mData.Conditions)
		{
			num *= posture.Satisfaction(condition, target);
			if (num == 0f)
			{
				break;
			}
		}
		return num;
	}

	public bool Satisfies(Posture posture, IGameObject target)
	{
		float num = 1f;
		foreach (CommodityKind condition in mData.Conditions)
		{
			num *= posture.Satisfaction(condition, target);
			if (num == 0f)
			{
				break;
			}
		}
		return num > 0f;
	}

	public bool ContainsCheck(CommodityKind postureCheck)
	{
		return mData.ContainsCheck(postureCheck);
	}

	public override string ToString()
	{
		return Commodity.ToString();
	}
}
