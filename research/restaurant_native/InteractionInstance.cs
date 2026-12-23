using System;
using System.Collections.Generic;
using System.Diagnostics;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Academics;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.ChildAndTeenUpdates;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.DreamsAndPromises;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI.CAS;
using Sims3.UI.Hud;
using Sims3.UI.Resort;

namespace Sims3.Gameplay.Interactions;

[Persistable]
public abstract class InteractionInstance : IInteractionInstance
{
	private enum InteractionState
	{
		None,
		StandardEntry,
		StandardExit,
		StandardExitDoNotValidateUseList
	}

	public delegate void InteractionPriorityChanged();

	protected delegate void ActiveStageChangedCallback(Stage oldStage, Stage newStage);

	public struct LoopData
	{
		public float mLifeTime;

		public float mDeltaTime;
	}

	public delegate void InsideLoopFunction(StateMachineClient smc, LoopData loopData);

	public enum InteractionLogSource
	{
		Interaction,
		Routing
	}

	public StateMachineClient mCurrentStateMachine;

	public Inventory mTargetInventoryWhenCreated;

	private List<VisualEffect> mVfxs;

	private StackTrace mInitStackTrace;

	private StackTrace mAddedStackTrace;

	[TunableComment("The Number Of Minutes a Sim will wait for another sim to begin the interaction that we are linked to.")]
	[Tunable]
	private static int kNumMinToWaitOnPreSync = 15;

	[TunableComment("The Number Of Minutes a Sim will waits for the target Sim to be in the desiredSynchLevel during the run function of a linked interaction.")]
	[Tunable]
	private static int kNumMinToWaitOnSyncStart = 30;

	[Tunable]
	[TunableComment("The Number Of Minutes a Sim will wait on the Wait for sync complete which is called before exiting the Run Function when it is a linked interaction .  This needs to be at least as long as the longest sequence of animations they might have to wait on, like the WooHoo sequence which isn't interruptible.")]
	private static int kNumMinToWaitOnSync = 15;

	private InteractionState mInteractionState;

	private List<DreamNames> mExcludedDreams;

	private AutonomySearchType mAutonomySearchType;

	private InteractionFlags mFlags;

	public DateAndTime InteractionStartedAt = new DateAndTime(0L);

	public InteractionObjectPair InteractionObjectPair;

	public bool Prioritized;

	public bool ShouldReenque;

	public bool WasInUse;

	private bool mHidden;

	private bool mCancelled;

	public ExitReason CancelledReason;

	public bool WasAskedToJoin;

	private bool mbOnStopCalled;

	private bool mbOnStartCalled;

	protected InteractionPriority mPriority = default;

	private object mInstanceActor;

	public PreconditionOptions PosturePreconditions;

	private ulong mId;

	private ulong mGroupId;

	public bool mMustRun;

	[PersistableStatic]
	private static ulong sNextId = 1uL;

	public InteractionPriorityChanged InteractionPriorityChangedCallback;

	private List<object> mSelectedObjects;

	protected List<Stage> mStages;

	private Stage mActiveStage;

	protected ActiveStageChangedCallback mActiveStageChangedCallback;

	private List<Tone> mAvailableTones;

	private Tone mCurrentTone;

	private bool mToneActive;

	private bool mUpdateCaption;

	private bool mForceUpdateQueue;

	private List<MotiveDelta> mMotiveDeltas = new List<MotiveDelta>();

	private Dictionary<SkillNames, float> mSkillMultipliers;

	private InteractionInstance mLinkedInteractionInstance;

	private List<IGameObject> mAdditionalObjcectsToClearInUse;

	private List<CommodityKind> mActiveCommodityUpdates = new List<CommodityKind>();

	private List<CommodityKind> mAllCommodityUpdates = new List<CommodityKind>();

	private List<CommodityChange> mActiveCommodityChanges = new List<CommodityChange>();

	private Vector3 mSavedTargetPosition = Vector3.Invalid;

	private SimRoutingComponent.WalkStyleRequestHelper mWalkStyleRequestHelper;

	public bool StandardEntryCalled => mInteractionState >= InteractionState.StandardEntry;

	public bool StandardExitCalled => mInteractionState >= InteractionState.StandardExit;

	public bool PushedAsContinuation => mId != mGroupId;

	public bool AutoSolve => mAutonomySearchType == AutonomySearchType.BuffAutoSolve;

	public virtual bool IsRejected => false;

	public List<DreamNames> ExcludedDreams
	{
		get
		{
			if (mExcludedDreams == null)
			{
				mExcludedDreams = new List<DreamNames>();
				AddExcludedDreams(mExcludedDreams);
			}
			return mExcludedDreams;
		}
	}

	public bool Cancelled
	{
		get
		{
			return mCancelled;
		}
		set
		{
			mCancelled = value;
		}
	}

	public object IInstanceActor
	{
		get
		{
			return mInstanceActor;
		}
		set
		{
			InstanceActor = value as Sim;
		}
	}

	public Sim InstanceActor
	{
		get
		{
			return mInstanceActor as Sim;
		}
		set
		{
			mInstanceActor = value;
		}
	}

	public ulong Id
	{
		get
		{
			return mId;
		}
		set
		{
			mId = value;
		}
	}

	public ulong GroupId
	{
		get
		{
			return mGroupId;
		}
		set
		{
			mGroupId = value;
		}
	}

	public bool MustRun
	{
		get
		{
			return mMustRun;
		}
		set
		{
			if (mMustRun != value)
			{
				mMustRun = value;
				if (!mMustRun)
				{
					OnPriorityChanged();
				}
			}
		}
	}

	public bool Autonomous => HasFlags(InteractionFlags.Autonomous);

	public bool EffectivelyAutonomous => GetInteractionParameters().EffectivelyAutonomous;

	public bool CancellableByPlayer
	{
		get
		{
			return !HasFlags(InteractionFlags.Uncancellable);
		}
		set
		{
			SetFlags(InteractionFlags.Uncancellable, !value);
		}
	}

	public bool WasInventoryStackOfObjectsPicked
	{
		get
		{
			return HasFlags(InteractionFlags.InventoryStack);
		}
		private set
		{
			SetFlags(InteractionFlags.InventoryStack, value);
		}
	}

	public bool PartOfGoHereSituation
	{
		get
		{
			return HasFlags(InteractionFlags.PartOfGoHereWithSituation);
		}
		set
		{
			SetFlags(InteractionFlags.PartOfGoHereWithSituation, value);
		}
	}

	public List<object> SelectedObjects
	{
		get
		{
			PruneSelectedObjects();
			return mSelectedObjects;
		}
		set
		{
			mSelectedObjects = value;
		}
	}

	public IGameObject Target => InteractionObjectPair.Target;

	public InteractionDefinition InteractionDefinition
	{
		get
		{
			if (InteractionObjectPair != null)
			{
				return InteractionObjectPair.InteractionDefinition;
			}
			return null;
		}
	}

	public virtual InteractionInstance LinkedInteractionInstance
	{
		get
		{
			return mLinkedInteractionInstance;
		}
		set
		{
			if (value != null)
			{
				value.mLinkedInteractionInstance = this;
			}
			else if (mLinkedInteractionInstance != null)
			{
				mLinkedInteractionInstance.mLinkedInteractionInstance = null;
			}
			mLinkedInteractionInstance = value;
		}
	}

	public virtual List<MotiveDelta> MotiveDeltas => mMotiveDeltas;

	public bool HasMotiveDelta => mMotiveDeltas.Count > 0;

	public bool HasInteractionBeenRunningLongEnoughToConsiderFunExit
	{
		get
		{
			float num = SimClock.ElapsedTime(TimeUnit.Hours, InteractionStartedAt);
			return num > Sims3.Gameplay.Autonomy.Autonomy.InteractionTimeBeforeConsideringFunExit;
		}
	}

	public bool UpdateCaption
	{
		get
		{
			return mUpdateCaption;
		}
		set
		{
			mUpdateCaption = value;
		}
	}

	public ITone CurrentITone
	{
		get
		{
			return mCurrentTone;
		}
		set
		{
			CurrentTone = value as Tone;
			mForceUpdateQueue = false;
		}
	}

	public Tone CurrentTone
	{
		get
		{
			return mCurrentTone;
		}
		set
		{
			if (mCurrentTone != value)
			{
				mForceUpdateQueue = true;
				if (value != null && mAvailableTones != null && mAvailableTones.Contains(value))
				{
					SetCurrentTone(value);
				}
				else
				{
					SetCurrentTone(null);
				}
			}
		}
	}

	public List<IStage> IStages
	{
		get
		{
			if (mStages != null)
			{
				List<IStage> list = new List<IStage>();
				{
					foreach (Stage mStage in mStages)
					{
						list.Add(mStage);
					}
					return list;
				}
			}
			return null;
		}
	}

	public List<Stage> Stages
	{
		set
		{
			SetStages(value);
		}
	}

	public IStage ActiveIStage
	{
		get
		{
			return mActiveStage;
		}
		set
		{
			ActiveStage = value as Stage;
		}
	}

	public Stage ActiveStage
	{
		get
		{
			return mActiveStage;
		}
		set
		{
			if (value != mActiveStage && (value == null || (mStages != null && mStages.Contains(value))))
			{
				if (mActiveStageChangedCallback != null)
				{
					mActiveStageChangedCallback(mActiveStage, value);
				}
				mActiveStage = value;
				if (mActiveStage is TimedStage && StandardEntryCalled)
				{
					mActiveStage.Start();
				}
			}
		}
	}

	public bool Hidden
	{
		get
		{
			return mHidden;
		}
		set
		{
			if (mHidden != value)
			{
				InstanceActor?.InteractionQueue.FireQueueChanged();
				mHidden = value;
			}
		}
	}

	public virtual bool IsWorkingInCareerInteraction => false;

	public bool IsSocialInteraction => this is SocialInteraction;

	public virtual string DefaultToneText => Localization.LocalizeString("Ui/Caption/HUD/InteractionQueue/Tones:AutomaticName");

	public virtual string DefaultToneDescription => Localization.LocalizeString("Ui/Caption/HUD/InteractionQueue/Tones:AutomaticDescription");

	public ObjectGuid InstanceActorGuid => InstanceActor.ObjectId;

	public ISimDescription TargetActorSimDescription
	{
		get
		{
			if (Target is Sim sim)
			{
				return sim.SimDescription;
			}
			return null;
		}
	}

	[Conditional("EA_DEBUG")]
	[Conditional("EA_DEBUGRELEASE")]
	public void LogDebugInfo()
	{
		_ = mInitStackTrace;
		_ = mAddedStackTrace;
	}

	public InteractionInstance()
	{
		Id = 0uL;
		InteractionObjectPair = null;
		InstanceActor = null;
		mAvailableTones = null;
		Prioritized = false;
	}

	public virtual void Init(ref InteractionInstanceParameters parameters)
	{
		mAutonomySearchType = parameters.AutonomySearchType;
		mFlags = parameters.Flags;
		Id = sNextId++;
		GroupId = Id;
		InteractionObjectPair = parameters.InteractionObjectPair;
		InstanceActor = parameters.Actor as Sim;
		mPriority = parameters.Priority;
		Prioritized = false;
		mTargetInventoryWhenCreated = null;
		IGameObject target = parameters.Target;
		if (target != null)
		{
			ItemComponent itemComp = target.ItemComp;
			if (itemComp != null)
			{
				mTargetInventoryWhenCreated = itemComp.InventoryParent;
			}
		}
		if (InteractionObjectPair.Tuning != null && InteractionObjectPair.Tuning.PosturePreconditions != null)
		{
			PosturePreconditions = new PreconditionOptions(InteractionObjectPair.Tuning.PosturePreconditions);
		}
		mSelectedObjects = parameters.SelectedObjects;
		mInitStackTrace = new StackTrace(4, needFileInfo: true);
	}

	public virtual bool OnLoadFixup()
	{
		if (InteractionObjectPair != null)
		{
			return InteractionObjectPair.OnLoadFixup();
		}
		return false;
	}

	protected void StartInteraction()
	{
		InteractionStartedAt = SimClock.CurrentTime();
		if (InteractionDefinition is IOverrideStartInteractionBehavior overrideStartInteractionBehavior)
		{
			overrideStartInteractionBehavior.StartInteraction(InstanceActor, Target);
		}
		else
		{
			InteractionDefinitionUtilities.StartInteraction(InstanceActor, Target);
		}
		if (WasAskedToJoin && !InstanceActor.IsSelectable && GetPriority().Level < InteractionPriorityLevel.High)
		{
			SetPriority(InteractionPriorityLevel.Autonomous);
		}
	}

	public virtual void Resume()
	{
		mInteractionState = InteractionState.None;
		bool flag = (Cancelled = false);
		mbOnStartCalled = (mbOnStopCalled = flag);
		if (Target != null)
		{
			ItemComponent itemComp = Target.ItemComp;
			if (itemComp != null)
			{
				mTargetInventoryWhenCreated = itemComp.InventoryParent;
			}
		}
	}

	protected void ValidatePostconditions(bool exitedNormally)
	{
	}

	public void StandardEntry()
	{
		StandardEntry(addToUseList: true);
	}

	public void StandardEntry(bool addToUseList)
	{
		mInteractionState = InteractionState.StandardEntry;
		if (addToUseList)
		{
			Target.AddToUseList(InstanceActor);
		}
		LookAtTuning lookAtTuning = Target.LookAtTuning;
		if (lookAtTuning != null && lookAtTuning.DefaultInteractionLookAtThreshold >= 0)
		{
			Sim instanceActor = InstanceActor;
			instanceActor.LookAtManager.SetInteractionLookAtThreshold(lookAtTuning.DefaultInteractionLookAtThreshold);
		}
	}

	public void StandardExit()
	{
		StandardExit(removeFromUseList: true);
	}

	public void StandardExit(bool removeFromUseList)
	{
		StandardExit(removeFromUseList, validateUseList: true);
	}

	public void StandardExit(bool removeFromUseList, bool validateUseList)
	{
		mInteractionState = InteractionState.StandardExit;
		DeactivateTone();
		if (removeFromUseList)
		{
			Sim instanceActor = InstanceActor;
			if (Target != null)
			{
				Target.RemoveFromUseList(instanceActor);
			}
		}
		if (!validateUseList)
		{
			mInteractionState = InteractionState.StandardExitDoNotValidateUseList;
		}
		LookAtTuning lookAtTuning = ((Target != null) ? Target.LookAtTuning : null);
		if (lookAtTuning != null && lookAtTuning.DefaultInteractionLookAtThreshold >= 0)
		{
			Sim instanceActor2 = InstanceActor;
			instanceActor2.LookAtManager.ClearInteractionLookAt();
		}
	}

	public virtual void Cleanup()
	{
		Sim instanceActor = InstanceActor;
		RemoveFromLine();
		if (instanceActor != null)
		{
			ProgressMeter.CleanupProgressMeter(instanceActor, this);
		}
		EndCommodityUpdates(succeeded: false);
		if (instanceActor != null && instanceActor.LookAtManager != null && !(this is IImmediateInteraction) && instanceActor.InteractionQueue.GetHeadInteraction() == this)
		{
			instanceActor.LookAtManager.ClearInteractionLookAt();
		}
		if (StandardEntryCalled)
		{
			InstanceActor.SimDescription.HealthManager?.PossibleDirtyObjectContagion(Target);
		}
		if (mInteractionState == InteractionState.StandardEntry && Target != null && Target.IsActorUsingMe(InstanceActor))
		{
			StandardExit();
		}
		if (mAdditionalObjcectsToClearInUse != null)
		{
			foreach (IGameObject item in mAdditionalObjcectsToClearInUse)
			{
				if (item.IsActorUsingMe(instanceActor))
				{
					item.RemoveFromUseList(instanceActor);
				}
			}
		}
		CleanupWalkStyleRequests();
		if (!GameStates.IsGameShuttingDown || mVfxs == null)
		{
			return;
		}
		foreach (VisualEffect mVfx in mVfxs)
		{
			mVfx.Dispose();
		}
		mVfxs = null;
	}

	public void DestroyObject(IGameObject obj)
	{
		if (obj == Target)
		{
			DetachFromTarget();
		}
		else if (mInstanceActor != null && mInstanceActor != obj && obj.IsActorUsingMe(InstanceActor))
		{
			obj.RemoveFromUseList(InstanceActor);
		}
		obj.Destroy();
	}

	protected void RemoveFromLine()
	{
		if (Target != null && Target.SimLine != null && !Target.IsActorUsingMe(InstanceActor))
		{
			Target.SimLine.RemoveFromQueue(InstanceActor);
		}
	}

	public virtual bool CheckForCancelAndCleanup()
	{
		bool result = false;
		if (InstanceActor.HasExitReason(ExitReason.CancelExternal))
		{
			CleanupAfterExitReason();
			result = true;
		}
		return result;
	}

	protected virtual void CleanupAfterExitReason()
	{
		if (Target != null && Target.IsActorUsingMe(InstanceActor))
		{
			StandardExit();
		}
	}

	protected virtual void AddExcludedDreams(ICollection<DreamNames> excludedDreams)
	{
	}

	public void AddExcludedDream(DreamNames excludedDream)
	{
		if (!ExcludedDreams.Contains(excludedDream))
		{
			ExcludedDreams.Add(excludedDream);
		}
	}

	public void RemoveExcludedDream(DreamNames excludedDream)
	{
		ExcludedDreams.Remove(excludedDream);
	}

	public bool ScoreIsConsiderablyHigher(float otherScore)
	{
		return mPriority.Value > otherScore * Sims3.Gameplay.Autonomy.Autonomy.MinInterruptabilityRatio;
	}

	public override string ToString()
	{
		return InteractionObjectPair.ToString() + "(" + mPriority.Value + ")";
	}

	public InteractionInstance Clone()
	{
		InteractionInstanceParameters parameters = GetInteractionParameters();
		return InteractionDefinition.CreateInstanceFromParameters(ref parameters);
	}

	public bool IsInteractionProvidingSatiableMotive(CommodityKind satiableMotive)
	{
		Sim instanceActor = InstanceActor;
		Motive motive = instanceActor.Motives.GetMotive(satiableMotive);
		if (motive == null)
		{
			return false;
		}
		float value = motive.Value;
		float num = value;
		if (satiableMotive == CommodityKind.Temperature && value > 0f)
		{
			num = 0f - value;
		}
		if (num == motive.Tuning.Max || motive.Tuning.Insatiable)
		{
			return false;
		}
		foreach (CommodityChange mActiveCommodityChange in mActiveCommodityChanges)
		{
			if (mActiveCommodityChange.Commodity != satiableMotive)
			{
				continue;
			}
			if (satiableMotive == CommodityKind.Temperature)
			{
				if (value > 0f)
				{
					return mActiveCommodityChange.Value < 0f;
				}
				return mActiveCommodityChange.Value > 0f;
			}
			return mActiveCommodityChange.Value > 0f;
		}
		return false;
	}

	public bool IsInteractionProvidingBenefit()
	{
		Sim instanceActor = InstanceActor;
		if (instanceActor != null)
		{
			if (instanceActor.HasShapeDelta())
			{
				return true;
			}
			foreach (CommodityChange mActiveCommodityChange in mActiveCommodityChanges)
			{
				if (CommodityTest.IsSkill(mActiveCommodityChange.Commodity))
				{
					if (SkillManager.SkillCommodityMap.TryGetValue(mActiveCommodityChange.Commodity, out var value))
					{
						Skill element = instanceActor.SkillManager.GetElement(value);
						if (element != null && !element.IsHiddenSkill() && element.SkillLevel < element.MaxSkillLevel && element.SkillGainRate > 0f)
						{
							return true;
						}
					}
				}
				else if (CommodityTest.IsMotive(mActiveCommodityChange.Commodity) && !CommodityTest.IsTrait(mActiveCommodityChange.Commodity))
				{
					Motive motive = instanceActor.Motives.GetMotive(mActiveCommodityChange.Commodity);
					if (motive != null && mActiveCommodityChange.Value > 0f && !motive.Tuning.Insatiable && motive.Value < motive.Tuning.Max)
					{
						return true;
					}
				}
			}
			if (Target is Book book && !Book.HasBeenRead(instanceActor, book.Data.ID))
			{
				return true;
			}
		}
		return false;
	}

	public virtual bool DoFunExit()
	{
		Tradeoff mTradeoff = InteractionObjectPair.Tuning.mTradeoff;
		return mTradeoff.FunExit;
	}

	public virtual bool DoStressExit()
	{
		Tradeoff mTradeoff = InteractionObjectPair.Tuning.mTradeoff;
		if (mTradeoff.StressExit)
		{
			return InstanceActor.Motives.StressExitCheck();
		}
		return false;
	}

	public void SetAutonomous()
	{
		SetFlags(InteractionFlags.Autonomous, add: true);
	}

	private bool HasFlags(InteractionFlags test)
	{
		return (mFlags & test) == test;
	}

	private void AddFlags(InteractionFlags add)
	{
		mFlags |= add;
	}

	private void RemoveFlags(InteractionFlags remove)
	{
		mFlags &= (InteractionFlags)(short)(~(int)remove);
	}

	private void SetFlags(InteractionFlags flags, bool add)
	{
		if (add)
		{
			mFlags |= flags;
		}
		else
		{
			mFlags &= (InteractionFlags)(short)(~(int)flags);
		}
	}

	private void SetFlags(InteractionFlags mask, InteractionFlags values)
	{
		mFlags &= (InteractionFlags)(short)(~(int)mask);
		values &= mask;
		mFlags |= values;
	}

	[LoadField("Autonomous")]
	private void LoadFieldAutonomous(bool value)
	{
		SetFlags(InteractionFlags.Autonomous | InteractionFlags.TriggeringInteractionAutonomous, value);
	}

	[LoadField("CancellableByPlayer")]
	private void LoadFieldCancellableByPlayer(bool value)
	{
		CancellableByPlayer = value;
	}

	[LoadField("WasInventoryStackOfObjectsPicked")]
	private void LoadFieldWasInventoryStackOfObjectsPicked(bool value)
	{
		WasInventoryStackOfObjectsPicked = value;
	}

	public object GetSelectedObject()
	{
		PruneSelectedObjects();
		if (mSelectedObjects != null && mSelectedObjects.Count > 0)
		{
			return mSelectedObjects[0];
		}
		return null;
	}

	public List<Sim> GetSelectedObjectsAsSims()
	{
		if (mSelectedObjects == null)
		{
			return null;
		}
		List<Sim> lazyList = null;
		foreach (GameObject selectedObject in SelectedObjects)
		{
			if (selectedObject is Sim item)
			{
				Lazy.Add(ref lazyList, item);
			}
		}
		return lazyList;
	}

	public List<SimDescription> GetSelectedObjectsAsSimDescriptions()
	{
		if (SelectedObjects == null)
		{
			return null;
		}
		List<SimDescription> lazyList = null;
		foreach (GameObject selectedObject in SelectedObjects)
		{
			if (selectedObject is Sim sim)
			{
				Lazy.Add(ref lazyList, sim.SimDescription);
			}
		}
		return lazyList;
	}

	private void PruneSelectedObjects()
	{
		if (mSelectedObjects == null)
		{
			return;
		}
		for (int num = mSelectedObjects.Count - 1; num >= 0; num--)
		{
			if (mSelectedObjects[num] is GameObject { HasBeenDestroyed: not false })
			{
				mSelectedObjects.RemoveAt(num);
			}
		}
	}

	public bool SatisfiesCommodity(CommodityKind commodity)
	{
		return InteractionObjectPair.Tradeoff?.SatisfiesCommodity(commodity) ?? false;
	}

	protected void OnPriorityChanged()
	{
		if (InteractionPriorityChangedCallback != null)
		{
			InteractionPriorityChangedCallback();
		}
	}

	public InteractionPriority GetPriority()
	{
		return mPriority;
	}

	public void SetPriority(InteractionPriorityLevel priorityLevel)
	{
		mPriority = new InteractionPriority(priorityLevel);
		OnPriorityChanged();
	}

	public void SetPriority(InteractionPriorityLevel level, float value)
	{
		mPriority = new InteractionPriority(level, value);
		OnPriorityChanged();
	}

	public void SetPriority(InteractionPriority priority)
	{
		SetPriority(priority.Level, priority.Value);
	}

	public void LowerPriority()
	{
		mPriority.Value--;
		OnPriorityChanged();
	}

	public void RaisePriority()
	{
		mPriority.Value++;
		OnPriorityChanged();
	}

	public virtual void DetachFromTarget()
	{
		if (Target != null)
		{
			mSavedTargetPosition = GetTargetPosition();
			if (Target.IsActorUsingMe(InstanceActor))
			{
				Target.RemoveFromUseList(InstanceActor);
			}
			if (!(this is IImmediateInteraction))
			{
				Target.RemoveFromReferenceList(InstanceActor);
				Target.RemoveFromRoutingReferenceList(InstanceActor);
			}
			InteractionObjectPair = (InteractionObjectPair)InteractionObjectPair.Clone();
			InteractionObjectPair.ClearTarget();
		}
	}

	public List<InteractionToneDisplay> AvailableTonesForDisplay()
	{
		List<InteractionToneDisplay> list = new List<InteractionToneDisplay>();
		if (mAvailableTones == null)
		{
			return null;
		}
		foreach (Tone mAvailableTone in mAvailableTones)
		{
			bool flag = mAvailableTone.Test(this, out var reason);
			if (flag || reason != null)
			{
				list.Add(new InteractionToneDisplay(mAvailableTone, reason, flag));
				if (!(this is Terrain.GoHere) && !(this is ILifeguardInteraction))
				{
					Tutorialette.TriggerLesson(Lessons.Tones, InstanceActor);
				}
			}
		}
		if (list.Count == 0)
		{
			list = null;
		}
		return list;
	}

	public void SetAvailableTones(IEnumerable<Tone> newTones)
	{
		if (newTones == null)
		{
			SetCurrentTone(null);
			mAvailableTones = null;
			return;
		}
		if (mCurrentTone != null)
		{
			bool flag = false;
			foreach (Tone newTone in newTones)
			{
				if (mCurrentTone == newTone)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				SetCurrentTone(null);
			}
		}
		if (mAvailableTones == null)
		{
			mAvailableTones = new List<Tone>();
		}
		else
		{
			mAvailableTones.Clear();
		}
		mAvailableTones.AddRange(newTones);
	}

	protected void ActivateTone()
	{
		SetToneStatus(active: true);
	}

	protected void DeactivateTone()
	{
		SetToneStatus(active: false);
	}

	public void UpdateLoop()
	{
		bool flag = false;
		if (mCurrentTone != null && mToneActive)
		{
			mCurrentTone.Update(this);
		}
		if (ActiveStage != null && ActiveStage.IsComplete(this))
		{
			InstanceActor.AddExitReason(ExitReason.StageComplete);
			flag = true;
		}
		if (InteractionObjectPair.Tuning != null)
		{
			if (DoFunExit())
			{
				bool flag2 = !IsInteractionProvidingSatiableMotive(CommodityKind.Fun);
				if (InstanceActor.Motives.FunExitCheck(this, flag2, Autonomous))
				{
					ExitReason reason = (flag2 ? ExitReason.Finished : ExitReason.MoodFailure);
					InstanceActor.AddExitReason(reason);
					return;
				}
				if (!IsInteractionProvidingBenefit())
				{
					if (Autonomous || mPriority.Level <= InteractionPriorityLevel.Autonomous)
					{
						if (HasInteractionBeenRunningLongEnoughToConsiderFunExit)
						{
							InstanceActor.AddExitReason(ExitReason.Finished);
							return;
						}
					}
					else if (mPriority.Level == InteractionPriorityLevel.UserDirected && mPriority.Value != float.MinValue)
					{
						mPriority.Value = float.MinValue;
					}
				}
			}
			if (DoStressExit())
			{
				InstanceActor.AddExitReason(ExitReason.MoodFailure);
			}
			if ((Autonomous || mPriority.Level <= InteractionPriorityLevel.Autonomous) && !InstanceActor.Autonomy.IsRunningLocalAutonomy)
			{
				Tradeoff mTradeoff = InteractionObjectPair.Tuning.mTradeoff;
				if ((mTradeoff.FunExit || mTradeoff.StressExit) && SimClock.ElapsedTime(TimeUnit.Hours, InteractionStartedAt) > Sims3.Gameplay.Autonomy.Autonomy.TimeoutForFunOrStressInteractions)
				{
					InstanceActor.AddExitReason(ExitReason.Finished);
				}
			}
		}
		if (flag || mForceUpdateQueue)
		{
			InstanceActor.InteractionQueue.FireQueueChanged();
			mForceUpdateQueue = false;
		}
		OccultImaginaryFriend.InteractionUpdateLoop(this);
	}

	private void SetCurrentTone(Tone tone)
	{
		if (mToneActive)
		{
			mToneActive = false;
			if (mCurrentTone != null)
			{
				mCurrentTone.OnSelectionEnd(this);
				mCurrentTone.End(this, tone);
			}
			if (!mAvailableTones.Contains(tone))
			{
				tone = null;
			}
			mCurrentTone = tone;
			mToneActive = true;
			if (tone != null)
			{
				mCurrentTone.OnSelectionBegin(this);
				tone.Begin(this);
			}
		}
		else if (mCurrentTone != tone)
		{
			if (mCurrentTone != null)
			{
				mCurrentTone.OnSelectionEnd(this);
			}
			mCurrentTone = tone;
			if (mCurrentTone != null)
			{
				mCurrentTone.OnSelectionBegin(this);
			}
		}
	}

	private void SetToneStatus(bool active)
	{
		if (mToneActive == active)
		{
			return;
		}
		if (mCurrentTone != null)
		{
			if (active)
			{
				mCurrentTone.Begin(this);
			}
			else
			{
				mCurrentTone.End(this, null);
			}
		}
		mToneActive = active;
	}

	public void StartStages()
	{
		if (mStages == null)
		{
			return;
		}
		foreach (Stage mStage in mStages)
		{
			if (mStage != null && (!(mStage is TimedStage) || mStage == ActiveStage))
			{
				mStage.Start();
			}
		}
	}

	public void SetStages(ICollection<Stage> stages)
	{
		if (stages == null)
		{
			mStages = null;
			mActiveStage = null;
			return;
		}
		if (mStages != null)
		{
			mStages.Clear();
		}
		else
		{
			mStages = new List<Stage>();
		}
		mStages.AddRange(stages);
		if (mActiveStage == null || !mStages.Contains(mActiveStage))
		{
			mActiveStage = ((mStages.Count == 0) ? null : mStages[0]);
		}
	}

	public IList<Stage> GetStages()
	{
		return mStages;
	}

	public void DoCommodityUpdates()
	{
		BeginCommodityUpdates();
		EndCommodityUpdates(succeeded: true);
	}

	public bool HasCommodityUpdate(CommodityKind k)
	{
		InteractionTuning tuning = InteractionObjectPair.Tuning;
		if (tuning != null && tuning.mTradeoff != null)
		{
			foreach (CommodityChange mOutput in tuning.mTradeoff.mOutputs)
			{
				if (mOutput.Commodity == k)
				{
					return true;
				}
			}
		}
		return false;
	}

	public void BeginCommodityUpdatesAccountingForAcademicPerformance(List<AcademicDegreeNames> namesNeeded)
	{
		InteractionTuning tuning = InteractionObjectPair.Tuning;
		if (tuning != null && tuning.mTradeoff != null)
		{
			bool allowPraiseAutonomousReinforcement = tuning.mTradeoff.AllowPraiseAutonomousReinforcement;
			bool allowScoldAutonomousReinforcement = tuning.mTradeoff.AllowScoldAutonomousReinforcement;
			foreach (CommodityChange mOutput in tuning.mTradeoff.mOutputs)
			{
				if (mOutput.Commodity != CommodityKind.AcademicPerformance || InstanceActor.OccupationAsAcademicCareer == null || InstanceActor.OccupationAsAcademicCareer.DegreeInformation == null || InstanceActor.OccupationAsAcademicCareer.DegreeInformation.AcademicDegreeName == AcademicDegreeNames.Undefined || namesNeeded.Contains(InstanceActor.OccupationAsAcademicCareer.DegreeInformation.AcademicDegreeName))
				{
					BeginCommodityUpdate(mOutput, 1f, allowPraiseAutonomousReinforcement, allowScoldAutonomousReinforcement);
				}
			}
		}
		ActivateTone();
	}

	public void BeginCommodityUpdates()
	{
		InteractionTuning tuning = InteractionObjectPair.Tuning;
		if (tuning != null && tuning.mTradeoff != null)
		{
			bool allowPraiseAutonomousReinforcement = tuning.mTradeoff.AllowPraiseAutonomousReinforcement;
			bool allowScoldAutonomousReinforcement = tuning.mTradeoff.AllowScoldAutonomousReinforcement;
			foreach (CommodityChange mOutput in tuning.mTradeoff.mOutputs)
			{
				BeginCommodityUpdate(mOutput, 1f, allowPraiseAutonomousReinforcement, allowScoldAutonomousReinforcement);
			}
		}
		ActivateTone();
	}

	public void BeginCommodityUpdates(float multiplier)
	{
		InteractionTuning tuning = InteractionObjectPair.Tuning;
		if (tuning != null && tuning.mTradeoff != null)
		{
			bool allowPraiseAutonomousReinforcement = tuning.mTradeoff.AllowPraiseAutonomousReinforcement;
			bool allowScoldAutonomousReinforcement = tuning.mTradeoff.AllowScoldAutonomousReinforcement;
			foreach (CommodityChange mOutput in tuning.mTradeoff.mOutputs)
			{
				BeginCommodityUpdate(mOutput, multiplier, allowPraiseAutonomousReinforcement, allowScoldAutonomousReinforcement);
			}
		}
		ActivateTone();
	}

	public void BeginCommodityUpdate(CommodityKind k, float multiplier)
	{
		InteractionTuning tuning = InteractionObjectPair.Tuning;
		if (tuning == null || tuning.mTradeoff == null)
		{
			return;
		}
		bool allowPraiseAutonomousReinforcement = tuning.mTradeoff.AllowPraiseAutonomousReinforcement;
		bool allowScoldAutonomousReinforcement = tuning.mTradeoff.AllowScoldAutonomousReinforcement;
		foreach (CommodityChange mOutput in tuning.mTradeoff.mOutputs)
		{
			if (mOutput.Commodity == k)
			{
				BeginCommodityUpdate(mOutput, multiplier, allowPraiseAutonomousReinforcement, allowScoldAutonomousReinforcement);
				break;
			}
		}
	}

	public float GetCommodityUpdate(CommodityKind k)
	{
		return GetCommodityUpdate(k, advertisedValue: false);
	}

	public float GetCommodityUpdate(CommodityKind k, bool advertisedValue)
	{
		foreach (CommodityChange mActiveCommodityChange in mActiveCommodityChanges)
		{
			if (mActiveCommodityChange.Commodity == k)
			{
				if (advertisedValue)
				{
					return mActiveCommodityChange.ConstantChange;
				}
				return mActiveCommodityChange.Value;
			}
		}
		InteractionTuning tuning = InteractionObjectPair.Tuning;
		if (tuning != null && tuning.mTradeoff != null)
		{
			foreach (CommodityChange mOutput in tuning.mTradeoff.mOutputs)
			{
				if (mOutput.Commodity == k)
				{
					if (advertisedValue)
					{
						return mOutput.ConstantChange;
					}
					return mOutput.Value;
				}
			}
		}
		return 0f;
	}

	public void ModifyCommodityUpdate(CommodityKind k, float multiplier)
	{
		EndCommodityUpdate(k, succeeded: false);
		foreach (CommodityChange mActiveCommodityChange in mActiveCommodityChanges)
		{
			if (mActiveCommodityChange.Commodity == k)
			{
				mActiveCommodityChanges.Remove(mActiveCommodityChange);
				break;
			}
		}
		BeginCommodityUpdate(k, multiplier);
	}

	public void EndCommodityUpdates(bool succeeded)
	{
		foreach (CommodityChange mActiveCommodityChange in mActiveCommodityChanges)
		{
			EndCommodityUpdate(mActiveCommodityChange, succeeded);
		}
	}

	public void EndCommodityUpdate(CommodityKind k, bool succeeded)
	{
		foreach (CommodityChange mActiveCommodityChange in mActiveCommodityChanges)
		{
			if (mActiveCommodityChange.Commodity == k)
			{
				EndCommodityUpdate(mActiveCommodityChange, succeeded);
			}
		}
	}

	public void BeginCommodityUpdate(CommodityChange c, float multiplier)
	{
		BeginCommodityUpdate(c, multiplier, allowPraiseAutonomous: false, allowScoldAutonomous: false);
	}

	public void BeginCommodityUpdate(CommodityChange c, float multiplier, bool allowPraiseAutonomous, bool allowScoldAutonomous)
	{
		if (!mActiveCommodityUpdates.Contains(c.Commodity))
		{
			CommodityChange commodityChange = c.Clone();
			mActiveCommodityChanges.Add(commodityChange);
			mActiveCommodityUpdates.Add(commodityChange.Commodity);
			mAllCommodityUpdates.Add(commodityChange.Commodity);
			if (CommodityTest.IsSkill(commodityChange.Commodity))
			{
				BeginSkillUpdate(commodityChange, multiplier);
			}
			else if (CommodityTest.IsMotive(commodityChange.Commodity))
			{
				BeginMotiveUpdate(commodityChange, multiplier);
			}
			if (commodityChange.CommodityIsMeantForReinforcement && CommodityTest.IsTrait(commodityChange.Commodity))
			{
				PetReinforcementManager.AddReinforceEvent(InstanceActor, commodityChange.Commodity, commodityChange.mActualValue, GetInteractionName(), allowPraiseAutonomous, allowScoldAutonomous);
			}
		}
	}

	private void BeginMotiveUpdate(CommodityChange c, float multiplier)
	{
		if (c.mUpdateType == OutputUpdateType.First)
		{
			bool enabledBelowZero = c.mUpdateAboveAndBelowZero != UpdateAboveAndBelowZeroType.DontDecreaseBelowZero;
			bool enabledAboveZero = c.mUpdateAboveAndBelowZero != UpdateAboveAndBelowZeroType.DontIncreaseAboveZero;
			c.mMultiplier = multiplier;
			AddMotiveDelta(c.Commodity, c.mActualValue * multiplier, enabledBelowZero, enabledAboveZero);
		}
		else
		{
			c.mMultiplier = multiplier;
		}
	}

	private void BeginSkillUpdate(CommodityChange c, float multiplier)
	{
		if (!SkillManager.SkillCommodityMap.TryGetValue(c.Commodity, out var value))
		{
			return;
		}
		CreateSkillMultipliersIfNecessary();
		if (!mSkillMultipliers.ContainsKey(value))
		{
			mSkillMultipliers.Add(value, multiplier);
		}
		else
		{
			mSkillMultipliers[value] = multiplier;
		}
		if (c.mActualValue == 0f || c.mUpdateType == OutputUpdateType.ImmediateDelta)
		{
			if (SkillManager.GetStaticSkill(value) is InfluenceSkill)
			{
				bool flag = true;
				if (InstanceActor.IsEP11Bot)
				{
					flag = InstanceActor.SimDescription.TraitChipManager.HasElement(7uL);
				}
				if (flag)
				{
					InstanceActor.SkillManager.AddElement(value);
				}
			}
		}
		else
		{
			c.mMultiplier = multiplier;
			if (SkillManager.GetStaticSkill(value) is InfluenceSkill)
			{
				InstanceActor.SkillManager.StartGainAndAddSkillIfNeeded(value, c.mActualValue * multiplier / 60f);
			}
			else
			{
				InstanceActor.SkillManager.StartSkillGain(value, c.mActualValue * multiplier / 60f);
			}
		}
	}

	private void ValidateCommodityUpdates(bool exitedNormally)
	{
		InteractionTuning tuning = InteractionObjectPair.Tuning;
		if (!exitedNormally || tuning == null || tuning.mTradeoff == null)
		{
			return;
		}
		InteractionInstance headInteraction = InstanceActor.InteractionQueue.GetHeadInteraction();
		bool flag = headInteraction != null && headInteraction.GroupId == GroupId;
		bool flag2 = InstanceActor.HasExitReason(ExitReason.SuspensionRequested);
		if (flag || flag2)
		{
			return;
		}
		foreach (CommodityChange mOutput in tuning.mTradeoff.mOutputs)
		{
			if (mOutput.mActualValue != 0f && !mAllCommodityUpdates.Contains(mOutput.Commodity))
			{
				string interactionName = GetInteractionName();
				if (string.IsNullOrEmpty(interactionName))
				{
					interactionName = ToString();
				}
			}
		}
	}

	public void EndCommodityUpdate(CommodityChange c, bool succeeded)
	{
		CommodityKind commodity = c.Commodity;
		if (mActiveCommodityUpdates.Contains(commodity))
		{
			mActiveCommodityUpdates.Remove(commodity);
			if (CommodityTest.IsSkill(commodity))
			{
				EndSkillUpdate(c, succeeded);
			}
			else if (CommodityTest.IsMotive(commodity))
			{
				EndMotiveUpdate(c, succeeded);
			}
			if (c.CommodityIsMeantForReinforcement && CommodityTest.IsTrait(commodity))
			{
				PetReinforcementManager.StartReinforceEvent(InstanceActor, Autonomous, commodity);
			}
			if (commodity == CommodityKind.Temperature && succeeded)
			{
				InstanceActor.SimDescription.HealthManager?.TemperatureChange(c.Value > 0f);
			}
		}
	}

	private void EndMotiveUpdate(CommodityChange c, bool succeeded)
	{
		switch (c.mUpdateType)
		{
		case OutputUpdateType.ImmediateDelta:
			if (succeeded || c.mUpdateEvenOnFailure)
			{
				InstanceActor.Motives.ChangeValue(c.Commodity, c.Value, c.mUpdateAboveAndBelowZero);
			}
			break;
		case OutputUpdateType.First:
			RemoveMotiveDelta(c.Commodity);
			break;
		}
	}

	private void EndSkillUpdate(CommodityChange c, bool succeeded)
	{
		if (!SkillManager.SkillCommodityMap.TryGetValue(c.Commodity, out var value))
		{
			return;
		}
		CreateSkillMultipliersIfNecessary();
		if (!mSkillMultipliers.ContainsKey(value))
		{
			return;
		}
		switch (c.mUpdateType)
		{
		case OutputUpdateType.ImmediateDelta:
			if (succeeded || c.mUpdateEvenOnFailure)
			{
				InstanceActor.SkillManager.AddSkillPoints(value, c.mActualValue * mSkillMultipliers[value]);
			}
			break;
		case OutputUpdateType.First:
			InstanceActor.SkillManager.StopSkillGain(value, c.mActualValue * mSkillMultipliers[value] / 60f);
			break;
		}
		mSkillMultipliers.Remove(value);
	}

	public void AlterSkillUpdateMultiplier(CommodityKind k, float multiplier)
	{
		if (!SkillManager.SkillCommodityMap.TryGetValue(k, out var value))
		{
			return;
		}
		bool flag = false;
		float num = 400f;
		_ = InteractionObjectPair.Tuning;
		foreach (CommodityChange mActiveCommodityChange in mActiveCommodityChanges)
		{
			if (mActiveCommodityChange.Commodity == k)
			{
				num = mActiveCommodityChange.mActualValue;
				if (mActiveCommodityChange.mUpdateType == OutputUpdateType.First)
				{
					flag = true;
				}
				break;
			}
		}
		CreateSkillMultipliersIfNecessary();
		float num2 = multiplier;
		if (mSkillMultipliers.ContainsKey(value))
		{
			num2 = mSkillMultipliers[value];
			mSkillMultipliers[value] += multiplier;
			if (flag && num2 > 0f)
			{
				InstanceActor.SkillManager.StopSkillGain(value, num * num2 / 60f);
			}
			float num3 = mSkillMultipliers[value];
			if (flag && num3 > 0f)
			{
				InstanceActor.SkillManager.StartSkillGain(value, num * num3 / 60f);
			}
		}
	}

	private void CreateSkillMultipliersIfNecessary()
	{
		if (mSkillMultipliers == null)
		{
			mSkillMultipliers = new Dictionary<SkillNames, float>();
		}
	}

	public void AddMotiveArrow(CommodityKind motive, bool isPositive)
	{
		if (isPositive)
		{
			AddMotiveDelta(motive, 0.02f);
		}
		else
		{
			AddMotiveDelta(motive, -0.02f);
		}
	}

	public MotiveDelta AddMotiveDelta(CommodityKind motive, float decay)
	{
		return AddMotiveDelta(motive, decay, enabledBelowZero: true, enabledAboveZero: true);
	}

	public MotiveDelta AddMotiveDelta(CommodityKind motive, float decay, bool enabledBelowZero, bool enabledAboveZero)
	{
		if (decay > 0f)
		{
			Sim sim = Target as Sim;
			Sim instanceActor = InstanceActor;
			switch (motive)
			{
			case CommodityKind.Fun:
			{
				if (instanceActor.Autonomy.Actor.SimDescription.Age == CASAgeGenderFlags.Child)
				{
					decay *= Sim.ChildFunMotiveMultiplier;
				}
				if (instanceActor.BuffManager.HasElement(BuffNames.SugarRush))
				{
					decay *= BuffSugarRush.kFunMultiplier;
				}
				if (instanceActor.Motives.SimIsAWereWolf())
				{
					decay *= TraitTuning.LycanthropyWerewolfSlowingFunMotives;
				}
				if (sim == null)
				{
					break;
				}
				TraitManager traitManager = instanceActor.TraitManager;
				if (sim.HasTrait(TraitNames.PlayfulPet) || traitManager.HasElement(TraitNames.PlayfulPet))
				{
					decay *= TraitTuning.PlayfulPetFunMultiplier;
				}
				if (sim.IsHuman && traitManager.HasElement(TraitNames.ShyPet))
				{
					Sim bFFOrSimWithHighestLikingForPet2 = Relationship.GetBFFOrSimWithHighestLikingForPet(instanceActor);
					if (bFFOrSimWithHighestLikingForPet2 == sim)
					{
						decay *= TraitTuning.ShyPetFunMultiplier;
					}
				}
				break;
			}
			case CommodityKind.Social:
				if (sim != null && sim.IsHuman && instanceActor.HasTrait(TraitNames.ShyPet))
				{
					Sim bFFOrSimWithHighestLikingForPet = Relationship.GetBFFOrSimWithHighestLikingForPet(instanceActor);
					if (bFFOrSimWithHighestLikingForPet == sim)
					{
						decay *= TraitTuning.ShyPetSocialMultiplier;
					}
				}
				if (sim != null && sim.IsPet && instanceActor.IsHuman && instanceActor.HasTrait(TraitNames.RaisedbyWolves))
				{
					decay = TraitTuning.kRaisedbyWolvesSocialUpdate;
				}
				break;
			case CommodityKind.Bladder:
				if (instanceActor.Motives.SimIsAWereWolf())
				{
					decay *= TraitTuning.LycanthropyWerewolfSlowingBladderMotives;
				}
				break;
			case CommodityKind.Energy:
				if (instanceActor.Motives.SimIsAWereWolf())
				{
					decay *= TraitTuning.LycanthropyWerewolfSlowingEnergyMotives;
				}
				break;
			case CommodityKind.Temperature:
				if (instanceActor.IsGhostOrHasGhostBuff)
				{
					decay = 0f;
				}
				else if (instanceActor.SimDescription.IsVampire && decay > 0f)
				{
					decay *= SimTemperature.kVampireHeatGainMultiplier;
				}
				break;
			}
		}
		MotiveDelta motiveDelta = new MotiveDelta(motive, decay, enabledBelowZero, enabledAboveZero);
		mMotiveDeltas.Add(motiveDelta);
		return motiveDelta;
	}

	public void RemoveMotiveDelta(MotiveDelta delta)
	{
		mMotiveDeltas.Remove(delta);
	}

	public void RemoveMotiveDelta(CommodityKind motive)
	{
		List<MotiveDelta> list = new List<MotiveDelta>();
		foreach (MotiveDelta mMotiveDelta in mMotiveDeltas)
		{
			if (mMotiveDelta.Motive == motive)
			{
				list.Add(mMotiveDelta);
			}
		}
		foreach (MotiveDelta item in list)
		{
			mMotiveDeltas.Remove(item);
		}
	}

	public void EnableMotiveDelta(MotiveDelta delta)
	{
		delta.Enabled = true;
	}

	public void EnableMotiveDelta(CommodityKind motive)
	{
		foreach (MotiveDelta mMotiveDelta in mMotiveDeltas)
		{
			if (mMotiveDelta.Motive == motive)
			{
				EnableMotiveDelta(mMotiveDelta);
			}
		}
	}

	public void DisableMotiveDelta(MotiveDelta delta)
	{
		delta.Enabled = false;
	}

	public void DisableMotiveDelta(CommodityKind motive)
	{
		foreach (MotiveDelta mMotiveDelta in mMotiveDeltas)
		{
			if (mMotiveDelta.Motive == motive)
			{
				DisableMotiveDelta(mMotiveDelta);
			}
		}
	}

	public void SetMotiveMultiplier(MotiveDelta delta, float multiplier)
	{
		delta.Multiplier = multiplier;
	}

	public void SetMotiveMultiplier(CommodityKind motive, float multiplier)
	{
		foreach (MotiveDelta mMotiveDelta in mMotiveDeltas)
		{
			if (mMotiveDelta.Motive == motive)
			{
				SetMotiveMultiplier(mMotiveDelta, multiplier);
			}
		}
	}

	public void AlterMotiveMultiplier(CommodityKind motive, float multiplier)
	{
		foreach (MotiveDelta mMotiveDelta in mMotiveDeltas)
		{
			if (mMotiveDelta.Motive == motive)
			{
				SetMotiveMultiplier(mMotiveDelta, mMotiveDelta.Multiplier + multiplier);
			}
		}
	}

	internal void OnAddedToQueue()
	{
		IGameObject target = InteractionObjectPair.Target;
		if (target != null)
		{
			target.AddToReferenceList(InstanceActor);
			if (target.InUse)
			{
				WasInUse = true;
			}
		}
		mAddedStackTrace = new StackTrace(1, needFileInfo: true);
	}

	internal void OnRemovedFromQueue(bool isHeadInteraction)
	{
		Gameflow.NotifyOfInteractionRemoval(this);
		if (isHeadInteraction)
		{
			Sim instanceActor = InstanceActor;
			if (instanceActor != null && instanceActor.LookAtManager != null)
			{
				instanceActor.LookAtManager.ClearInteractionLookAt();
				if (instanceActor.HasGroupTalk)
				{
					instanceActor.UnregisterGroupTalk();
				}
			}
		}
		if (InteractionObjectPair != null)
		{
			InteractionObjectPair.Target?.RemoveFromReferenceList(InstanceActor);
		}
	}

	public bool RunInteraction()
	{
		try
		{
			return RunInteractionWithoutCleanup();
		}
		finally
		{
			Cleanup();
		}
	}

	public bool RunInteractionWithoutCleanup()
	{
		if (StandardEntryCalled)
		{
			return false;
		}
		StartInteraction();
		bool flag = false;
		bool flag2 = InteractionDefinition is IActorlessDefinition;
		bool flag3;
		try
		{
			if (Target.GetOwnerLot() == null && InstanceActor != null && Target.LotCurrent == InstanceActor.LotHome)
			{
				Target.SetOwnerLot(InstanceActor.LotHome);
			}
			MustRun = false;
			if (!(this is IImmediateInteraction))
			{
				InstanceActor.InteractionQueue.PushRunningInteraction(this);
				flag = true;
			}
			if (!flag2)
			{
				Punishment.PunishmentPreRun(InstanceActor, this);
				OccultImaginaryFriend.StartReactionsIfNecessary(InstanceActor, this);
			}
			if (InstanceActor != null && InstanceActor.Inventory != null && InstanceActor.Inventory.Contains(Target))
			{
				if (!(this is IRouteFromInventoryOrSelfWithoutCarrying) && !(this is IImmediateInteraction))
				{
					if (!(Target is Cane))
					{
						InstanceActor.PopCanePostureIfNecessary();
					}
					if (!(Target is Umbrella))
					{
						Umbrella.PopUmbrellaPostureIfNecessary(InstanceActor, overlay: false);
					}
					if (!(Target is Backpack))
					{
						InstanceActor.PopBackpackPostureIfNecessary();
					}
					if (!(this is IJetpackInteraction))
					{
						InstanceActor.PopJetpackPostureIfNecessary();
					}
				}
				flag3 = RunFromInventory();
			}
			else
			{
				flag3 = Run();
			}
		}
		catch (Exception ex)
		{
			if (InstanceActor != null && !ex.Data.Contains("Actor"))
			{
				ex.Data.Add("Actor", InstanceActor.ObjectId.Value);
			}
			if (Target != null && !ex.Data.Contains("Target"))
			{
				ex.Data.Add("Target", Target.ObjectId.Value);
			}
			if (!ex.Data.Contains("Interaction"))
			{
				ex.Data.Add("Interaction", GetType().FullName);
			}
			if (Target != null && InstanceActor != null && InstanceActor.InteractionQueue != null && InstanceActor.InteractionQueue.TransitionInteraction == this && Target.IsActorUsingMe(InstanceActor))
			{
				Target.SetObjectToReset();
			}
			throw;
		}
		finally
		{
			if (flag)
			{
				InstanceActor.InteractionQueue.PopRunningInteraction(this);
			}
			if (!flag2)
			{
				Punishment.PunishmentPostRun(InstanceActor);
				OccultImaginaryFriend.StopReactionsIfNecessary(InstanceActor);
			}
			if (InstanceActor != null && InstanceActor.SimDescription.IsBonehilda)
			{
				Relationship.RemoveSimDescriptionRelationships(InstanceActor.SimDescription);
			}
			if (Target is Sim sim && sim.SimDescription.IsBonehilda)
			{
				Relationship.RemoveSimDescriptionRelationships(sim.SimDescription);
			}
		}
		if (InteractionDefinition is IResortManagementInteraction || InteractionDefinition is IResortManagementStaffingInteraction || InteractionDefinition is IResortManagementCrewInteraction)
		{
			ResortExpenseDialog.RefreshGrid();
		}
		if (InstanceActor != null && (InstanceActor.ExitReason & ExitReason.RouteFailed) != 0)
		{
			EventTracker.SendEvent(EventTypeId.kUsedObect, InstanceActor, Target);
		}
		try
		{
			ValidatePostconditions(flag3);
			return flag3;
		}
		catch (Exception ex2)
		{
			if (InstanceActor != null && !ex2.Data.Contains("Actor"))
			{
				ex2.Data.Add("Actor", InstanceActor.ObjectId.Value);
			}
			if (Target != null && !ex2.Data.Contains("Target"))
			{
				ex2.Data.Add("Target", Target.ObjectId.Value);
			}
			if (!ex2.Data.Contains("Interaction"))
			{
				ex2.Data.Add("Interaction", GetType().FullName);
			}
			throw;
		}
	}

	[Conditional("EA_LOG_ENABLED")]
	private static void LogInteraction(InteractionInstance i, IActor actor, string message, InteractionLogSource source)
	{
	}

	[Conditional("EA_LOG_ENABLED")]
	public static void LogInteraction(IActor actor, string message, InteractionLogSource source)
	{
		if (actor != null && actor.InteractionQueue.IsInteractionRunning())
		{
			InteractionInstance currentInteraction = actor.InteractionQueue.GetCurrentInteraction();
			if (currentInteraction == null)
			{
				currentInteraction = actor.InteractionQueue.TransitionInteraction;
			}
		}
	}

	public static void LogInteractionHeader()
	{
	}

	[Conditional("EA_LOG_ENABLED")]
	public static void LogInteraction(InteractionInstance i, IActor actor, string message, bool attachAutonomyInfo, InteractionLogSource source)
	{
	}

	public void AddObjectToClearInUseList(IGameObject obj)
	{
		if (mAdditionalObjcectsToClearInUse == null)
		{
			mAdditionalObjcectsToClearInUse = new List<IGameObject>();
		}
		if (!mAdditionalObjcectsToClearInUse.Contains(obj))
		{
			mAdditionalObjcectsToClearInUse.Add(obj);
		}
	}

	public virtual bool ShouldReplace(InteractionInstance interaction)
	{
		return false;
	}

	public virtual Vector3 GetTargetPosition()
	{
		if (Target == null)
		{
			return mSavedTargetPosition;
		}
		IGameObject gameObject = Target;
		if (gameObject != null)
		{
			if (gameObject.InInventory)
			{
				ItemComponent itemComp = gameObject.ItemComp;
				if (itemComp != null)
				{
					gameObject = itemComp.InventoryParent.Owner;
				}
			}
			return gameObject.Position;
		}
		return Vector3.OutOfWorld;
	}

	public virtual Lot GetTargetLot()
	{
		if (Target == null)
		{
			return LotManager.GetLotAtPoint(mSavedTargetPosition);
		}
		IGameObject gameObject = Target;
		if (gameObject != null)
		{
			if (gameObject.InInventory)
			{
				ItemComponent itemComp = gameObject.ItemComp;
				if (itemComp != null)
				{
					gameObject = itemComp.InventoryParent.Owner;
				}
			}
			if (gameObject.LotCurrent != null)
			{
				return gameObject.LotCurrent;
			}
			if (InstanceActor != null)
			{
				return InstanceActor.LotCurrent;
			}
		}
		return null;
	}

	public virtual void ConfigureInteraction()
	{
	}

	public virtual void PostureTransitionFailed(bool transitionExitResult)
	{
	}

	public virtual bool Test()
	{
		InteractionInstanceParameters parameters = GetInteractionParameters();
		GreyedOutTooltipCallback greyedOutTooltipCallback = null;
		InteractionTestResult result = InteractionDefinition.Test(ref parameters, ref greyedOutTooltipCallback);
		if (IUtil.IsPass(result))
		{
			return true;
		}
		return false;
	}

	public bool IsTargetValid()
	{
		Inventory inventory = null;
		IGameObject target = InteractionObjectPair.Target;
		if (target == null || target.HasBeenDestroyed)
		{
			return false;
		}
		if (!(target is ICanHaveInvalidObjectId) && !Sims3.SimIFace.Objects.IsValid(target.ObjectId))
		{
			return false;
		}
		ItemComponent itemComp = target.ItemComp;
		if (itemComp != null)
		{
			inventory = itemComp.InventoryParent;
		}
		if (target is IHoloComputer)
		{
			return true;
		}
		if (mTargetInventoryWhenCreated != inventory)
		{
			return TargetInventoryChangeIsValid(inventory);
		}
		return true;
	}

	protected virtual bool TargetInventoryChangeIsValid(Inventory newInventory)
	{
		return false;
	}

	public virtual InteractionInstanceParameters GetInteractionParameters()
	{
		return new InteractionInstanceParameters(InteractionObjectPair, InstanceActor, GetPriority(), mAutonomySearchType, mFlags);
	}

	public static GameObjectHit CreateFakeGameObjectHit(Vector3 position)
	{
		GameObjectHit result = new GameObjectHit
		{
			mPoint = position
		};
		switch ((TerrainType)World.GetTerrainType(position.x, position.z, 0))
		{
		case TerrainType.LotTerrain:
		case TerrainType.LotFloor:
			result.mType = GameObjectHitType.LotTerrain;
			break;
		case TerrainType.WorldPond:
		case TerrainType.LotPond:
			result.mType = GameObjectHitType.WaterPond;
			break;
		case TerrainType.WorldSea:
			result.mType = GameObjectHitType.WaterSea;
			break;
		case TerrainType.LotPool:
			result.mType = GameObjectHitType.WaterPool;
			break;
		default:
			result.mType = GameObjectHitType.Terrain;
			break;
		}
		return result;
	}

	public virtual string GetInteractionName()
	{
		return "";
	}

	protected virtual bool Run()
	{
		return true;
	}

	protected virtual bool RunFromInventory()
	{
		return true;
	}

	public string GetInteractionNameForUI()
	{
		return GetInteractionName();
	}

	public void CallCallbackOnStart(Sim actor)
	{
		if (!mbOnStartCalled)
		{
			mbOnStartCalled = true;
			if (actor != null)
			{
				InteractionObjectPair.CallbackOnStart(actor);
				actor.Autonomy.SituationComponent.OnInteractionStarted(this);
			}
		}
	}

	public void CallCallbackOnCompletion(Sim actor)
	{
		if (!mbOnStopCalled)
		{
			mbOnStopCalled = true;
			if (actor != null)
			{
				InteractionObjectPair.CallbackOnCompletion(actor);
				actor.Autonomy.SituationComponent.OnInteractionFinished(this);
				actor.OnInteractionEnded(success: true);
			}
		}
	}

	public void CallCallbackOnFailure(Sim actor)
	{
		if (!mbOnStopCalled)
		{
			mbOnStopCalled = true;
			if (actor != null)
			{
				InteractionObjectPair.CallbackOnFailure(actor);
				actor.OnInteractionEnded(success: false);
			}
		}
	}

	public void AcquireStateMachine(string stateMachineName, AnimationPriority priority)
	{
		mCurrentStateMachine = StateMachineClient.Acquire(InstanceActor, stateMachineName, priority);
	}

	public void AcquireStateMachine(string stateMachineName)
	{
		mCurrentStateMachine = StateMachineClient.Acquire(InstanceActor, stateMachineName);
	}

	public void EnterStateMachine(string stateMachineName, string entryState, string actorName, string targetName)
	{
		EnterStateMachine(stateMachineName, entryState, actorName, targetName, AnimationPriority.kAPDefault);
	}

	public void EnterStateMachine(string stateMachineName, string entryState, string actorName, string targetName, AnimationPriority priority)
	{
		AcquireStateMachine(stateMachineName, priority);
		mCurrentStateMachine.SetActor(actorName, InstanceActor);
		mCurrentStateMachine.SetActor(targetName, Target);
		mCurrentStateMachine.EnterState(actorName, entryState);
		mCurrentStateMachine.EnterState(targetName, entryState);
	}

	public void EnterStateMachine(string stateMachineName, string entryState, string actorName)
	{
		mCurrentStateMachine = StateMachineClient.Acquire(InstanceActor, stateMachineName, AnimationPriority.kAPDefault);
		mCurrentStateMachine.SetActor(actorName, InstanceActor);
		mCurrentStateMachine.EnterState(actorName, entryState);
	}

	public void UseAutoParameter(TraitNames trait)
	{
		mCurrentStateMachine.AddInterest(trait);
	}

	public void UseAutoParameter(BuffNames buff)
	{
		mCurrentStateMachine.AddInterest(buff);
	}

	public void UseAutoParameter(MoodFlavor mood)
	{
		mCurrentStateMachine.AddInterest(mood);
	}

	public void UseAutoParameters(params TraitNames[] traits)
	{
		mCurrentStateMachine.AddInterests(traits);
	}

	public void UseAutoParameters(params BuffNames[] buffs)
	{
		mCurrentStateMachine.AddInterests(buffs);
	}

	public void UseAutoParameters(params MoodFlavor[] moods)
	{
		mCurrentStateMachine.AddInterests(moods);
	}

	public void SetActor(string actorName, IHasScriptProxy actor)
	{
		mCurrentStateMachine.SetActor(actorName, actor);
	}

	public void SetActorAndEnter(string actorName, IHasScriptProxy actor, string entryState)
	{
		mCurrentStateMachine.SetActor(actorName, actor);
		mCurrentStateMachine.EnterState(actorName, entryState);
	}

	public void EnterState(string actorName, string stateName)
	{
		mCurrentStateMachine.EnterState(actorName, stateName);
	}

	public void EnterSim(string stateName)
	{
		mCurrentStateMachine.EnterState("x", stateName);
	}

	public void RemoveActor(string actorName)
	{
		mCurrentStateMachine.RemoveActor(actorName);
	}

	public void RemoveActor(IHasScriptProxy actor)
	{
		mCurrentStateMachine.RemoveActor(actor);
	}

	private VisualEffect CreateEffect(string effectName)
	{
		if (mVfxs == null)
		{
			mVfxs = new List<VisualEffect>();
		}
		VisualEffect visualEffect = VisualEffect.Create(effectName);
		mVfxs.Add(visualEffect);
		return visualEffect;
	}

	public void SetEffectActor(string actorName, string effectName)
	{
		mCurrentStateMachine.SetEffectActor(actorName, CreateEffect(effectName));
	}

	public void SetEffectActor(string actorName, VisualEffect effect)
	{
		mCurrentStateMachine.SetEffectActor(actorName, effect);
	}

	public void SetParameter(string paramName, bool paramValue)
	{
		mCurrentStateMachine.SetParameter(paramName, paramValue);
	}

	public void SetParameter(string paramName, string paramValue, ProductVersion productVersion)
	{
		mCurrentStateMachine.SetParameter(paramName, paramValue, productVersion);
	}

	public void SetParameter(string paramName, string paramValue)
	{
		mCurrentStateMachine.SetParameter(paramName, paramValue);
	}

	public void SetParameter(string paramName, object paramValue)
	{
		mCurrentStateMachine.SetParameter(paramName, paramValue);
	}

	public void AddOneShotScriptEventHandler(uint xEventId, SacsEventHandler sacsEventHandler)
	{
		mCurrentStateMachine.AddOneShotScriptEventHandler(xEventId, sacsEventHandler);
	}

	public void AddSynchronousOneShotScriptEventHandler(uint xEventId, SacsEventHandler sacsEventHandler)
	{
		mCurrentStateMachine.AddSynchronousOneShotScriptEventHandler(xEventId, sacsEventHandler);
	}

	public void AddPersistentScriptEventHandler(uint xEventId, SacsEventHandler sacsEventHandler)
	{
		mCurrentStateMachine.AddPersistentScriptEventHandler(xEventId, sacsEventHandler);
	}

	public void AddPersistentSynchronousScriptEventHandler(uint xEventId, SacsEventHandler sacsEventHandler)
	{
		mCurrentStateMachine.AddPersistentSynchronousScriptEventHandler(xEventId, sacsEventHandler);
	}

	public void Animate(string actorName, string state)
	{
		mCurrentStateMachine.RequestState(actorName, state);
	}

	public void AnimateNoYield(string actorName, string state)
	{
		mCurrentStateMachine.RequestState(yield: false, actorName, state);
	}

	public void AnimateSim(string state)
	{
		mCurrentStateMachine.RequestState("x", state);
	}

	public void AnimateSimNoYield(string state)
	{
		mCurrentStateMachine.RequestState(yield: false, "x", state);
	}

	public void AnimateJoinSims(string state)
	{
		mCurrentStateMachine.RequestState(yield: false, "x", state);
		mCurrentStateMachine.RequestState(yield: true, "y", state);
	}

	public bool SafeToSync()
	{
		InteractionInstance targetCurrentInteraction = GetTargetCurrentInteraction();
		if (targetCurrentInteraction == null || targetCurrentInteraction.LinkedInteractionInstance == this)
		{
			return true;
		}
		foreach (InteractionInstance interaction in InstanceActor.InteractionQueue.InteractionList)
		{
			if (interaction.LinkedInteractionInstance == targetCurrentInteraction)
			{
				return false;
			}
		}
		return true;
	}

	private InteractionInstance GetTargetCurrentInteraction()
	{
		return ((IActor)GetSyncTarget())?.InteractionQueue.RunningInteraction;
	}

	public virtual Sim GetSyncTarget()
	{
		if (LinkedInteractionInstance == null)
		{
			return null;
		}
		return LinkedInteractionInstance.InstanceActor;
	}

	public bool StartSync(bool shouldBeMaster)
	{
		return StartSync(shouldBeMaster, ignoreExitReasons: false, null, 0f, performSocializeWithTest: true);
	}

	public bool StartSync(bool shouldBeMaster, bool ignoreExitReasons)
	{
		return StartSync(shouldBeMaster, ignoreExitReasons, null, 0f, performSocializeWithTest: true);
	}

	public bool StartSync(bool shouldBeMaster, bool ignoreExitReasons, SyncLoopCallbackFunction loopCallback, float notifySimMinutes)
	{
		return StartSync(shouldBeMaster, ignoreExitReasons, loopCallback, notifySimMinutes, performSocializeWithTest: true);
	}

	public bool StartSync(bool shouldBeMaster, bool ignoreExitReasons, SyncLoopCallbackFunction loopCallback, float notifySimMinutes, bool performSocializeWithTest)
	{
		if (!SafeToSync())
		{
			return false;
		}
		Sim syncTarget = GetSyncTarget();
		if (syncTarget == null)
		{
			return false;
		}
		ExitReason exitReason = ((!ignoreExitReasons) ? ExitReason.Default : ExitReason.None);
		DateAndTime dateAndTime = SimClock.CurrentTime();
		DateAndTime previousDateAndTime = dateAndTime;
		while (SimClock.ElapsedTime(TimeUnit.Minutes, dateAndTime) < (float)kNumMinToWaitOnPreSync && (GetTargetCurrentInteraction() == null || GetTargetCurrentInteraction().LinkedInteractionInstance != this))
		{
			if (InstanceActor.HasExitReason(exitReason))
			{
				return false;
			}
			bool flag = false;
			if (syncTarget.InteractionQueue.IsRunning(LinkedInteractionInstance, includeHeadInteraction: true))
			{
				flag = true;
			}
			else
			{
				foreach (InteractionInstance interaction in syncTarget.InteractionQueue.InteractionList)
				{
					if (interaction.LinkedInteractionInstance == this)
					{
						flag = true;
						break;
					}
				}
			}
			if (syncTarget.InteractionQueue.GetHeadInteraction() is IPreventSocialization preventSocialization && !preventSocialization.SocializationAllowed(InstanceActor, syncTarget))
			{
				return false;
			}
			if (!flag)
			{
				return false;
			}
			if (loopCallback != null && SimClock.ElapsedTime(TimeUnit.Minutes, previousDateAndTime) >= notifySimMinutes)
			{
				if (!loopCallback())
				{
					return false;
				}
				previousDateAndTime = SimClock.CurrentTime();
			}
			Simulator.Sleep(0u);
		}
		InstanceActor.SynchronizationRole = (shouldBeMaster ? Sim.SyncRole.Initiator : Sim.SyncRole.Receiver);
		InstanceActor.SynchronizationTarget = syncTarget;
		InstanceActor.SynchronizationLevel = Sim.SyncLevel.Started;
		return InstanceActor.WaitForSynchronizationLevelWithSim(syncTarget, Sim.SyncLevel.Started, exitReason, kNumMinToWaitOnSyncStart, loopCallback, notifySimMinutes, performSocializeWithTest);
	}

	public void PostLoop()
	{
		CopyExitReasonToLinkedInteraction();
	}

	public void FinishLinkedInteraction()
	{
		InstanceActor.AddExitReason(ExitReason.Finished);
		CopyExitReasonToLinkedInteraction();
	}

	public void FinishLinkedInteraction(bool isMaster)
	{
		if (isMaster)
		{
			InstanceActor.AddExitReason(ExitReason.Finished);
		}
		CopyExitReasonToLinkedInteraction();
		if (!isMaster)
		{
			WaitForMasterInteractionToFinish();
		}
	}

	public void CopyExitReasonToLinkedInteraction()
	{
		CopyExitReasonToLinkedInteraction(InstanceActor, LinkedInteractionInstance);
	}

	public void CopyExitReasonToLinkedInteraction(Sim actor, InteractionInstance instance)
	{
		if (instance != null)
		{
			ExitReason exitReason = actor.ExitReason;
			if ((exitReason & ExitReason.CancelledByPosture) != 0)
			{
				exitReason &= ~ExitReason.CancelledByPosture;
				exitReason |= ExitReason.CanceledByScript;
			}
			Sim instanceActor = instance.InstanceActor;
			if (instanceActor.InteractionQueue.IsRunning(instance, includeHeadInteraction: true))
			{
				instanceActor.AddExitReason(exitReason);
			}
			else if (instanceActor.InteractionQueue.HasInteraction(instance))
			{
				instanceActor.InteractionQueue.CancelInteraction(instance, succeeded: false);
			}
			else
			{
				instance.Cancelled = true;
			}
		}
	}

	public bool WaitForMasterInteractionToFinish()
	{
		Sim syncTarget = GetSyncTarget();
		if (syncTarget != null)
		{
			while (!InstanceActor.HasExitReason(ExitReason.Finished) && syncTarget.InteractionQueue.IsRunning(LinkedInteractionInstance, includeHeadInteraction: true))
			{
				Simulator.Sleep(0u);
			}
			PostLoop();
		}
		return InstanceActor.HasExitReason(ExitReason.Finished);
	}

	public bool WaitForSyncComplete()
	{
		return WaitForSyncComplete(kNumMinToWaitOnSync);
	}

	public bool WaitForSyncComplete(float waitTime)
	{
		if (LinkedInteractionInstance != null)
		{
			Sim instanceActor = InstanceActor;
			Sim syncTarget = GetSyncTarget();
			instanceActor.SynchronizationLevel = Sim.SyncLevel.Completed;
			bool result = instanceActor.WaitForSynchronizationLevelWithSim(syncTarget, Sim.SyncLevel.Completed, ExitReason.None, waitTime);
			Simulator.Sleep(0u);
			return result;
		}
		return false;
	}

	private void CleanupWalkStyleRequests()
	{
		if (mWalkStyleRequestHelper != null)
		{
			mWalkStyleRequestHelper.Clear();
		}
	}

	public void ReplaceWalkStyle(Sim.WalkStyle walkStyle)
	{
		ReplaceWalkStyle(InstanceActor, walkStyle);
	}

	public void RequestWalkStyle(Sim.WalkStyle walkStyle)
	{
		RequestWalkStyle(InstanceActor, walkStyle);
	}

	public void ClearRequestedWalkStyles()
	{
		ClearRequestedWalkStyles(InstanceActor);
	}

	public void UnrequestWalkStyle(Sim.WalkStyle walkStyle)
	{
		UnrequestWalkStyle(InstanceActor, walkStyle);
	}

	protected void ReplaceWalkStyle(Sim sim, Sim.WalkStyle walkStyle)
	{
		if (mWalkStyleRequestHelper == null)
		{
			mWalkStyleRequestHelper = new SimRoutingComponent.WalkStyleRequestHelper();
		}
		mWalkStyleRequestHelper.ReplaceAllRequests(sim, walkStyle);
	}

	protected void RequestWalkStyle(Sim sim, Sim.WalkStyle walkStyle)
	{
		if (mWalkStyleRequestHelper == null)
		{
			mWalkStyleRequestHelper = new SimRoutingComponent.WalkStyleRequestHelper();
		}
		mWalkStyleRequestHelper.Request(sim, walkStyle);
	}

	protected void ClearRequestedWalkStyles(Sim sim)
	{
		if (mWalkStyleRequestHelper != null)
		{
			mWalkStyleRequestHelper.UnrequestAll(sim);
		}
	}

	protected void UnrequestWalkStyle(Sim sim, Sim.WalkStyle walkStyle)
	{
		if (mWalkStyleRequestHelper != null)
		{
			mWalkStyleRequestHelper.Unrequest(sim, walkStyle);
		}
	}

	public void RemoveInteractionByRef()
	{
		InstanceActor.InteractionQueue.RemoveInteractionByRef(this);
	}

	public virtual ThumbnailKey GetIconKey()
	{
		if (Target != null)
		{
			ThumbnailKey thumbnailKey = Target.GetThumbnailKey();
			thumbnailKey.mSize = ThumbnailSize.Large;
			return thumbnailKey;
		}
		return default;
	}

	public static GreyedOutTooltipCallback CreateTooltipCallback(string localizedString)
	{
		return () => localizedString;
	}

	public bool TryPushAsContinuation(InteractionInstance continuation)
	{
		return InstanceActor.InteractionQueue.TryPushAsContinuation(this, continuation);
	}

	public bool TryPushAsContinuation(InteractionDefinition continuationDefinition)
	{
		return InstanceActor.InteractionQueue.TryPushAsContinuation(this, continuationDefinition);
	}

	public bool TryPushAsContinuation(InteractionDefinition continuationDefinition, IGameObject target)
	{
		return InstanceActor.InteractionQueue.TryPushAsContinuation(this, continuationDefinition, target);
	}

	public void SetAsContinuation(InteractionInstance runningInteraction, bool mustRun)
	{
		SetAsContinuation(null, runningInteraction, mustRun, assertOnFail: true);
	}

	public void SetAsContinuation(InteractionInstance triggeringInteraction, InteractionInstance runningInteraction, bool mustRun, bool assertOnFail)
	{
		if (triggeringInteraction == null)
		{
			triggeringInteraction = runningInteraction;
		}
		if (runningInteraction != null)
		{
			GroupId = runningInteraction.GroupId;
			SetFlags(InteractionFlags.TriggeringInteractionAutonomous, triggeringInteraction.Autonomous);
			SetFlags(InteractionFlags.Situation | InteractionFlags.Reaction | InteractionFlags.UserDirected, triggeringInteraction.mFlags);
			SetFlags(InteractionFlags.Continuation, add: true);
		}
		MustRun = mustRun;
		if (MustRun && InstanceActor != null)
		{
			InstanceActor.Autonomy.UpdateCacheIfNeeded(Target);
			if (InstanceActor.Autonomy.BabyIsComing || InstanceActor.Autonomy.IsOnFire || InstanceActor.Autonomy.IsFireOnLot)
			{
				SetPriority(InteractionPriorityLevel.MaxDeath);
			}
		}
	}
}
