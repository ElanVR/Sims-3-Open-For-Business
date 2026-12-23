using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Autonomy;

[Persistable]
public class InteractionObjectPair : IComparable<InteractionObjectPair>, ICloneable, IPersistPostLoad
{
	protected InteractionDefinition mInteraction;

	protected IGameObject mTarget;

	private Type mTargetType;

	[Persistable(false)]
	protected InteractionTuning mTuning;

	private static Dictionary<Type, bool> sRequiresTuningCache = new Dictionary<Type, bool>();

	public static Dictionary<Pair<Type, Type>, InteractionTuning> sTuningCache = new Dictionary<Pair<Type, Type>, InteractionTuning>();

	public InteractionDefinition InteractionDefinition => mInteraction;

	public IGameObject Target => mTarget;

	public Tradeoff Tradeoff
	{
		get
		{
			if (mTuning != null)
			{
				return mTuning.mTradeoff;
			}
			return null;
		}
	}

	public List<CheckWhat> Checks
	{
		get
		{
			if (mTuning != null)
			{
				return mTuning.mChecks;
			}
			return Autonomy.sAllChecks;
		}
	}

	public InteractionTuning Tuning => mTuning;

	public bool IsValidPostLoad
	{
		get
		{
			if (mTarget == null && mTargetType == null)
			{
				return false;
			}
			return true;
		}
	}

	protected InteractionObjectPair()
	{
	}

	public InteractionObjectPair(InteractionDefinition interaction, IGameObject targetObject)
	{
		Initialize(interaction, targetObject, null);
	}

	protected InteractionObjectPair(InteractionDefinition interaction, IGameObject targetObject, InteractionTuning tuning)
	{
		Initialize(interaction, targetObject, tuning);
	}

	protected void Initialize(InteractionDefinition interaction, IGameObject targetObject, InteractionTuning tuning)
	{
		mInteraction = interaction;
		mTarget = targetObject;
		mTargetType = ((mTarget != null) ? mTarget.GetType() : null);
		if (tuning == null)
		{
			AddTuning();
		}
		else
		{
			mTuning = tuning;
		}
	}

	public bool OnLoadFixup()
	{
		if (mTarget == null)
		{
			return false;
		}
		if (mInteraction is IRequiresPostLoad requiresPostLoad && !requiresPostLoad.OnLoadFixup())
		{
			return false;
		}
		AddTuning();
		return true;
	}

	public float TestAndCalculateScore(Autonomy autonomy, AutonomySearchType autonomySearchType, InteractionFlags flags)
	{
		if (autonomy.OverrideInteractionParameters.HasValue)
		{
			flags |= autonomy.OverrideInteractionParameters.Value.Flags;
		}
		InteractionInstanceParameters parameters = new InteractionInstanceParameters(this, autonomy.Actor, new InteractionPriority(InteractionPriorityLevel.Autonomous), autonomySearchType, flags);
		GreyedOutTooltipCallback greyedOutTooltipCallback = null;
		if (InteractionDefinition.Test(ref parameters, ref greyedOutTooltipCallback) != InteractionTestResult.Pass)
		{
			return 0f;
		}
		if (mInteraction is IOverridesCalculateScore overridesCalculateScore)
		{
			return overridesCalculateScore.CalculateScore(this, autonomy);
		}
		return autonomy.CalculateScoreForObjectInteraction(this);
	}

	public override bool Equals(object obj)
	{
		if (obj is InteractionObjectPair interactionObjectPair)
		{
			if (InteractionDefinition.Equals(interactionObjectPair.InteractionDefinition))
			{
				return Target == interactionObjectPair.Target;
			}
			return false;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return mInteraction.GetHashCode() ^ ((Target != null) ? Target.GetHashCode() : 0);
	}

	public override string ToString()
	{
		return mInteraction.ToString();
	}

	public ResourceKey GetTraitIconKey(Sim actor)
	{
		IHasTraitIcon hasTraitIcon = InteractionDefinition as IHasTraitIcon;
		ResourceKey resourceKey = ResourceKey.kInvalidResourceKey;
		if (hasTraitIcon != null)
		{
			resourceKey = hasTraitIcon.GetTraitIcon(actor, mTarget as GameObject);
		}
		if (Tuning != null)
		{
			List<CommodityKind> list = new List<CommodityKind>();
			TraitManager traitManager = actor.TraitManager;
			Motives motives = actor.Motives;
			foreach (CommodityChange mOutput in Tuning.mTradeoff.mOutputs)
			{
				CommodityKind commodity = mOutput.Commodity;
				if (!CommodityTest.IsTrait(commodity))
				{
					continue;
				}
				if (motives.HasMotive(commodity) && mOutput.ConstantChange >= 0f)
				{
					if (mOutput.ConstantChange >= 0f)
					{
						return traitManager.GetTraitIcon(commodity);
					}
					return traitManager.GetDislikeTraitIcon(commodity);
				}
				list.Add(commodity);
			}
			if (resourceKey != ResourceKey.kInvalidResourceKey)
			{
				return resourceKey;
			}
			if (InteractionDefinition is IRestrictedAntiTraitIcons restrictedAntiTraitIcons)
			{
				List<TraitNames> restrictedAntiTraitIcons2 = restrictedAntiTraitIcons.GetRestrictedAntiTraitIcons(actor);
				return traitManager.GetAntiTraitIcon(list, restrictedAntiTraitIcons2);
			}
		}
		return resourceKey;
	}

	public void AddTuning()
	{
		if (InteractionDefinition == null)
		{
			return;
		}
		Type type = InteractionDefinition.GetType();
		if (!sRequiresTuningCache.TryGetValue(type, out var value))
		{
			value = true;
			Type type2 = type;
			while (type2 != null && value)
			{
				value &= type2.GetCustomAttributes(typeof(DoesntRequireTuningAttribute), inherit: false).Length == 0;
				type2 = type2.BaseType;
			}
			sRequiresTuningCache.Add(type, value);
		}
		if (!value)
		{
			return;
		}
		Type type3 = null;
		type3 = ((mTarget == null) ? mTargetType : mTarget.GetType());
		if (type3 != null)
		{
			Pair<Type, Type> key = new Pair<Type, Type>(type, type3);
			if (sTuningCache.TryGetValue(key, out var value2))
			{
				mTuning = value2;
				return;
			}
			string fullName = type.FullName;
			value2 = (mTuning = AutonomyTuning.GetTuning(type, fullName, type3));
			sTuningCache[key] = value2;
		}
	}

	public void AddInteractions(IActor s, List<InteractionObjectPair> results)
	{
		mInteraction.AddInteractions(this, s, results);
	}

	public bool CheckIfInteractionValid()
	{
		bool result = true;
		if (Tuning != null && Tuning.HasFlags(InteractionTuning.FlagField.ConsiderCodeVersion))
		{
			result = false;
			ProductVersion[] codeVersion = Tuning.CodeVersion;
			foreach (ProductVersion version in codeVersion)
			{
				if (GameUtils.IsInstalled(version))
				{
					return true;
				}
			}
		}
		return result;
	}

	public int CompareTo(InteractionObjectPair other)
	{
		if (this == other)
		{
			return 0;
		}
		if (other == null)
		{
			return 1;
		}
		string[] path = other.InteractionDefinition.GetPath(isFemale: false);
		string[] path2 = InteractionDefinition.GetPath(isFemale: false);
		if (path.Length > 0 && path2.Length > 0)
		{
			int num = -string.Compare(path[0], path2[0]);
			if (num != 0)
			{
				return num;
			}
		}
		if (path.Length < path2.Length)
		{
			return -1;
		}
		if (path2.Length < path.Length)
		{
			return 1;
		}
		Sim activeActor = Sim.ActiveActor;
		if (activeActor != null)
		{
			InteractionPriority priority = new InteractionPriority(InteractionPriorityLevel.UserDirected);
			InteractionInstanceParameters parameters = new InteractionInstanceParameters(other, activeActor, priority, autonomous: false, cancellableByPlayer: true);
			InteractionInstanceParameters parameters2 = new InteractionInstanceParameters(this, activeActor, priority, autonomous: false, cancellableByPlayer: true);
			string interactionName = other.InteractionDefinition.GetInteractionName(ref parameters);
			string interactionName2 = InteractionDefinition.GetInteractionName(ref parameters2);
			return -string.Compare(interactionName, interactionName2);
		}
		return 1;
	}

	public virtual object Clone()
	{
		return new InteractionObjectPair(mInteraction, mTarget, mTuning);
	}

	public void ClearTarget()
	{
		mTarget = null;
	}

	public virtual void CallbackOnStart(Sim actor)
	{
	}

	public virtual void CallbackOnCompletion(Sim actor)
	{
	}

	public virtual void CallbackOnFailure(Sim actor)
	{
	}

	public virtual void ClearCallbacks()
	{
	}

	public virtual void PersistPostLoad()
	{
		if (mTuning == null)
		{
			AddTuning();
		}
	}
}
