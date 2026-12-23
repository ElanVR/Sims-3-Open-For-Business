using System;
using System.Collections;
using System.Collections.Generic;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Autonomy;

[Persistable]
public class Tradeoff : IPersistGroupAffinity
{
	[Flags]
	internal enum FlagField : short
	{
		None = 0,
		UseLocalization = 1,
		FunExit = 2,
		StressExit = 4,
		Interruptible = 8,
		JoinableInteraction = 0x10,
		AddRouteToTime = 0x20,
		AllowRouteLeadIn = 0x40,
		ContainsIntermediateInputCommodity = 0x80,
		AllowPraiseAutonomousReinforcement = 0x100,
		AllowScoldAutonomousReinforcement = 0x200
	}

	private FlagField mFlags = FlagField.AddRouteToTime;

	public string mName;

	public int mNumParameters;

	public float TimeEstimate = 1f;

	public List<CommodityChange> mInputs;

	public List<CommodityChange> mOutputs;

	public ArrayList mVariableRestrictions;

	public bool ContainsIntermediateInputCommodity => HasFlags(FlagField.ContainsIntermediateInputCommodity);

	public bool UseLocalization
	{
		get
		{
			return HasFlags(FlagField.UseLocalization);
		}
		set
		{
			SetFlags(FlagField.UseLocalization, value);
		}
	}

	public bool AddRouteToTime
	{
		get
		{
			return HasFlags(FlagField.AddRouteToTime);
		}
		set
		{
			SetFlags(FlagField.AddRouteToTime, value);
		}
	}

	public bool FunExit
	{
		get
		{
			return HasFlags(FlagField.FunExit);
		}
		set
		{
			SetFlags(FlagField.FunExit, value);
		}
	}

	public bool StressExit
	{
		get
		{
			return HasFlags(FlagField.StressExit);
		}
		set
		{
			SetFlags(FlagField.StressExit, value);
		}
	}

	public bool Interruptible
	{
		get
		{
			return HasFlags(FlagField.Interruptible);
		}
		set
		{
			SetFlags(FlagField.Interruptible, value);
		}
	}

	public bool JoinableInteraction
	{
		get
		{
			return HasFlags(FlagField.JoinableInteraction);
		}
		set
		{
			SetFlags(FlagField.JoinableInteraction, value);
		}
	}

	public bool AllowPraiseAutonomousReinforcement
	{
		get
		{
			return HasFlags(FlagField.AllowPraiseAutonomousReinforcement);
		}
		set
		{
			SetFlags(FlagField.AllowPraiseAutonomousReinforcement, value);
		}
	}

	public bool AllowScoldAutonomousReinforcement
	{
		get
		{
			return HasFlags(FlagField.AllowScoldAutonomousReinforcement);
		}
		set
		{
			SetFlags(FlagField.AllowScoldAutonomousReinforcement, value);
		}
	}

	public bool AllowRouteLeadIn
	{
		get
		{
			return HasFlags(FlagField.AllowRouteLeadIn);
		}
		set
		{
			SetFlags(FlagField.AllowRouteLeadIn, value);
		}
	}

	public object PersistGroup => CacheManager.PersistGroup;

	private Tradeoff()
	{
	}

	public Tradeoff(string name, int numParameters, List<CommodityChange> input, List<CommodityChange> output, ArrayList variableRestrictions)
	{
		mName = name;
		mNumParameters = numParameters;
		mInputs = input;
		mOutputs = output;
		mVariableRestrictions = variableRestrictions;
		SetFlags(FlagField.ContainsIntermediateInputCommodity, add: false);
		foreach (CommodityChange mInput in mInputs)
		{
			if (mInput.Commodity != CommodityKind.Time)
			{
				SetFlags(FlagField.ContainsIntermediateInputCommodity, add: true);
			}
		}
	}

	public float GetScore(object x, InteractionScorer d, object obj, float metaOutputScore, out ScoreDebugInfo tradeoffScore, float multiplier, CommodityKind onlyAppliesToCommodity)
	{
		float num = d.ScoreList(mOutputs, TradeoffSide.kOutput, out var _, multiplier, onlyAppliesToCommodity);
		num += metaOutputScore;
		float num2 = TimeMultiplier(x, obj, d);
		float result = num * num2;
		tradeoffScore = null;
		return result;
	}

	public float GetScore(object x, InteractionScorer d, object obj, InteractionObjectPair interactionEntry, float metaOutputScore, out ScoreDebugInfo tradeoffScore, float multiplier, CommodityKind onlyAppliesToCommodity)
	{
		return GetScore(x, d, obj, metaOutputScore, out tradeoffScore, multiplier, onlyAppliesToCommodity);
	}

	public float GetScore(object x, InteractionScorer d, object obj, InteractionObjectPair interactionEntry, float metaOutputScore, out ScoreDebugInfo tradeoffScore)
	{
		return GetScore(x, d, obj, metaOutputScore, out tradeoffScore, 1f, CommodityKind.None);
	}

	private float TimeMultiplier(object actor, object target, InteractionScorer d)
	{
		if (TimeEstimate == 0f)
		{
			return 1f;
		}
		return TimeEstimate / (TimeEstimate + TimeToRoute(actor, target, d));
	}

	private float TimeToRoute(object actor, object target, InteractionScorer d)
	{
		if (AddRouteToTime)
		{
			return d.TimeToRoute(actor, target);
		}
		return 0f;
	}

	public bool SatisfiesCommodity(CommodityKind c)
	{
		foreach (CommodityChange mOutput in mOutputs)
		{
			if (mOutput.Commodity == c)
			{
				if (mOutput.ConstantChange > 0f)
				{
					return true;
				}
				break;
			}
		}
		return false;
	}

	public CommodityKind GetMostPositiveMotive()
	{
		float num = 0f;
		CommodityKind result = CommodityKind.None;
		foreach (CommodityChange mOutput in mOutputs)
		{
			CommodityKind commodity = mOutput.Commodity;
			if (!CommodityTest.IsTrait(commodity))
			{
				float num2 = mOutput.ConstantChange;
				if (!Commodities.IsCommodityGenerallyPositive(commodity))
				{
					num2 = 0f - num2;
				}
				if (num2 > num)
				{
					result = commodity;
					num = num2;
				}
			}
		}
		return result;
	}

	public override string ToString()
	{
		return mName;
	}

	private Tradeoff Clone()
	{
		return new Tradeoff(mName, mNumParameters, new List<CommodityChange>(mInputs), new List<CommodityChange>(mOutputs), mVariableRestrictions);
	}

	internal bool HasFlags(FlagField test)
	{
		return (mFlags & test) == test;
	}

	internal void AddFlags(FlagField add)
	{
		mFlags |= add;
	}

	internal void RemoveFlags(FlagField remove)
	{
		mFlags &= (FlagField)(short)(~(int)remove);
	}

	internal void SetFlags(FlagField flags, bool add)
	{
		if (add)
		{
			AddFlags(flags);
		}
		else
		{
			RemoveFlags(flags);
		}
	}

	[LoadField("UseLocalization")]
	private void LoadFieldUseLocalization(bool bValue)
	{
		if (bValue)
		{
			AddFlags(FlagField.UseLocalization);
		}
	}

	[LoadField("AddRouteToTime")]
	private void LoadFieldAddRouteToTime(bool bValue)
	{
		if (bValue)
		{
			AddFlags(FlagField.AddRouteToTime);
		}
	}

	[LoadField("FunExit")]
	private void LoadFieldFunExit(bool bValue)
	{
		if (bValue)
		{
			AddFlags(FlagField.FunExit);
		}
	}

	[LoadField("StressExit")]
	private void LoadFieldStressExit(bool bValue)
	{
		if (bValue)
		{
			AddFlags(FlagField.StressExit);
		}
	}

	[LoadField("Interruptible")]
	private void LoadFieldInterruptible(bool bValue)
	{
		if (bValue)
		{
			AddFlags(FlagField.Interruptible);
		}
	}

	[LoadField("JoinableInteraction")]
	private void LoadFieldJoinableInteraction(bool bValue)
	{
		if (bValue)
		{
			AddFlags(FlagField.JoinableInteraction);
		}
	}

	[LoadField("AllowRouteLeadIn")]
	private void LoadFieldAllowRouteLeadIn(bool bValue)
	{
		if (bValue)
		{
			AddFlags(FlagField.AllowRouteLeadIn);
		}
	}

	[LoadField("mContainsIntermediateInputCommodity")]
	private void LoadFieldContainsIntermediateInputCommodity(bool bValue)
	{
		if (bValue)
		{
			AddFlags(FlagField.ContainsIntermediateInputCommodity);
		}
	}
}
