using Sims3.SimIFace;

namespace Sims3.Gameplay.Autonomy;

[Persistable]
public class CommodityChange
{
	private bool mAddCommodityChangeToSolver;

	private CommodityKind mCommodity;

	private float mConstantChange;

	public float mMultiplier = 1f;

	public readonly bool mLocked;

	public readonly float mActualValue;

	public readonly OutputUpdateType mUpdateType = OutputUpdateType.ImmediateDelta;

	public readonly bool mTimeDependsOnCommodityFilling;

	public readonly bool mUpdateEvenOnFailure;

	public readonly bool CommodityIsMeantForReinforcement;

	public readonly UpdateAboveAndBelowZeroType mUpdateAboveAndBelowZero;

	public CommodityKind Commodity => mCommodity;

	public float ConstantChange => mConstantChange;

	public bool AddCommodityChangeToSolver => mAddCommodityChangeToSolver;

	public float Value => mActualValue * mMultiplier;

	public CommodityChange()
	{
	}

	public CommodityChange(CommodityKind c, float constantChange)
	{
		mCommodity = c;
		mConstantChange = constantChange;
		mAddCommodityChangeToSolver = true;
	}

	public CommodityChange(CommodityKind c, float constantChange, bool locked, float actualValue, OutputUpdateType updateType, bool timeDependsOnCommodityFilling, bool updateEvenOnFailure, UpdateAboveAndBelowZeroType updateAboveAndBelowZero)
		: this(c, constantChange, locked, actualValue, updateType, timeDependsOnCommodityFilling, updateEvenOnFailure, updateAboveAndBelowZero, commodityIsForReinforcement: false)
	{
	}

	public CommodityChange(CommodityKind c, float constantChange, bool locked, float actualValue, OutputUpdateType updateType, bool timeDependsOnCommodityFilling, bool updateEvenOnFailure, UpdateAboveAndBelowZeroType updateAboveAndBelowZero, bool commodityIsForReinforcement)
	{
		mCommodity = c;
		mConstantChange = constantChange;
		mAddCommodityChangeToSolver = true;
		mLocked = locked;
		mActualValue = actualValue;
		mUpdateType = updateType;
		mTimeDependsOnCommodityFilling = timeDependsOnCommodityFilling;
		mUpdateEvenOnFailure = updateEvenOnFailure;
		mUpdateAboveAndBelowZero = updateAboveAndBelowZero;
		CommodityIsMeantForReinforcement = commodityIsForReinforcement;
	}

	public CommodityChange Clone()
	{
		return new CommodityChange(mCommodity, mConstantChange, mLocked, mActualValue, mUpdateType, mTimeDependsOnCommodityFilling, mUpdateEvenOnFailure, mUpdateAboveAndBelowZero, CommodityIsMeantForReinforcement);
	}

	public float GetActualChange()
	{
		return mConstantChange;
	}

	public override bool Equals(object obj)
	{
		if (obj is CommodityChange commodityChange)
		{
			if (mCommodity.Equals(commodityChange.Commodity) && AddCommodityChangeToSolver == commodityChange.AddCommodityChangeToSolver)
			{
				return mConstantChange == commodityChange.ConstantChange;
			}
			return false;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return mCommodity.GetHashCode() ^ mConstantChange.GetHashCode();
	}

	internal bool ValidForCommodityInteractionMap()
	{
		if (mConstantChange != 0f)
		{
			if (Commodity == CommodityKind.Temperature)
			{
				return true;
			}
			bool flag = Commodities.IsCommodityGenerallyPositive(mCommodity);
			if ((flag && mConstantChange > 0f) || (!flag && mConstantChange < 0f))
			{
				return true;
			}
		}
		return false;
	}
}
