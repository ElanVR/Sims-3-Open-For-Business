using System.Collections.Generic;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interfaces;
using Sims3.SimIFace;

namespace Sims3.Gameplay.ActorSystems;

[Persistable]
public class PreconditionOptions
{
	private List<PreconditionSet> mOptions = new List<PreconditionSet>(1);

	public IEnumerable<PreconditionSet> Sets => mOptions;

	public PreconditionOptions()
	{
	}

	public PreconditionOptions(PosturePreconditionOptionsData data)
	{
		foreach (PosturePreconditionSetData option in data.Options)
		{
			mOptions.Add(new PreconditionSet(option));
		}
	}

	public bool Satisfies(Posture posture, IGameObject target, CommodityKind requiredCheck)
	{
		foreach (PreconditionSet mOption in mOptions)
		{
			if ((requiredCheck == CommodityKind.None || Posture.PostureCommodityImpliesCheck(mOption.Commodity, requiredCheck) || (mOption.ContainsCheck(requiredCheck) && posture.Satisfies(requiredCheck, target))) && mOption.Satisfies(posture, target))
			{
				return true;
			}
		}
		return false;
	}

	public bool ContainsPosture(CommodityKind posture)
	{
		foreach (PreconditionSet mOption in mOptions)
		{
			if (mOption.Commodity == posture)
			{
				return true;
			}
		}
		return false;
	}

	public bool ContainsCheck(CommodityKind postureCheck)
	{
		foreach (PreconditionSet mOption in mOptions)
		{
			if (mOption.ContainsCheck(postureCheck))
			{
				return true;
			}
		}
		return false;
	}
}
