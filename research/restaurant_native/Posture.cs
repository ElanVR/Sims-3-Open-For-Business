using System.Collections.Generic;
using System.Diagnostics;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.UI;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;

namespace Sims3.Gameplay.ActorSystems;

[Persistable]
public abstract class Posture
{
	public delegate StateMachineClient GetStateMachineDelegate();

	[Persistable]
	public class FindTransitionInteractionHelper
	{
		private InteractionInstance mInteraction;

		private IGameObject mTarget;

		public PreconditionSet mSet;

		private FindTransitionInteractionHelper()
		{
		}

		public FindTransitionInteractionHelper(InteractionInstance interaction, IGameObject target)
		{
			mInteraction = interaction;
			mTarget = target;
		}

		public float CalculatePostureCheckScore(InteractionObjectPair iop)
		{
			return InteractionDefinitionUtilities.CalculatePostureCheckScore(iop.InteractionDefinition, mInteraction.InstanceActor, mSet, iop, mTarget);
		}
	}

	public StateMachineClient CurrentStateMachine;

	public Posture PreviousPosture;

	[Persistable(false)]
	public CommodityInteractionMap CommodityInteractionMap;

	public bool HasBeenCanceled;

	[Persistable(false)]
	private List<InteractionObjectPair> mInteractions;

	[Persistable(false)]
	private List<InteractionDefinition> mSocialInteractionDefinitions;

	public IdleInstance CurrentIdleInstance;

	public virtual string StateMachineActorName => "x";

	public List<InteractionObjectPair> Interactions
	{
		get
		{
			TryPopulateInteractionList();
			return mInteractions;
		}
	}

	public abstract IGameObject Container { get; }

	public abstract string Name { get; }

	public abstract bool PerformIdleLogic { get; }

	public virtual bool Implicit => false;

	public virtual bool OverrideAllowIntersection => false;

	public virtual bool OverrideFxSlots => false;

	public virtual bool OverridePlumbBob => false;

	public virtual bool AllowNonScreamThoughBalloons => true;

	public void AddSocialInteractions(Sim target, List<InteractionObjectPair> results)
	{
		TryPopulateInteractionList();
		foreach (InteractionDefinition mSocialInteractionDefinition in mSocialInteractionDefinitions)
		{
			results.Add(new InteractionObjectPair(mSocialInteractionDefinition, target));
		}
	}

	private void TryPopulateInteractionList()
	{
		if (mInteractions == null)
		{
			mInteractions = new List<InteractionObjectPair>();
			mSocialInteractionDefinitions = new List<InteractionDefinition>();
			PopulateInteractions();
		}
	}

	protected Posture()
	{
	}

	protected Posture(StateMachineClient smc)
		: this()
	{
		CurrentStateMachine = smc;
	}

	[Conditional("ENABLE_SACS_WEAK_REFERENCE_LISTS")]
	public static void DebugDump()
	{
	}

	public virtual float GetPostureMotiveDecayUpdate(float currentValue, CommodityKind commodity, float hoursPassed)
	{
		return 0f;
	}

	public virtual void OnInteractionQueueEmpty()
	{
	}

	protected abstract void PopulateInteractions();

	public abstract float Satisfaction(CommodityKind condition, IGameObject target);

	public abstract InteractionInstance GetStandingTransition();

	public virtual InteractionInstance GetCancelTransition()
	{
		return GetStandingTransition();
	}

	public virtual bool RemoveInteractionFromQueue(InteractionInstance instance)
	{
		return true;
	}

	public virtual BridgeOrigin Idle()
	{
		CurrentIdleInstance = null;
		return null;
	}

	public void GetNextPostureIdle(Sim sim, ScriptPosture scriptPosture, List<IdleInfo> idleInfoList, out string idleName, out object thoughtBalloon, out ThoughtBalloonAxis thoughtBalloonAxis, out bool customJazzGraph, out ProductVersion productVersion)
	{
		idleName = null;
		productVersion = ProductVersion.BaseGame;
		thoughtBalloon = null;
		thoughtBalloonAxis = ThoughtBalloonAxis.kNeutral;
		customJazzGraph = false;
		int nLoops = 0;
		if (CurrentIdleInstance != null)
		{
			idleName = CurrentIdleInstance.GetNextAnimationName();
			productVersion = CurrentIdleInstance.ProductVersion;
		}
		if (string.IsNullOrEmpty(idleName))
		{
			string text;
			for (text = null; text == null; text = sim.IdleManager.ChoosePostureIdle(scriptPosture, idleInfoList, out thoughtBalloon, out thoughtBalloonAxis, out customJazzGraph, out productVersion, out nLoops))
			{
			}
			CurrentIdleInstance = new IdleInstance(text, productVersion, nLoops);
			idleName = CurrentIdleInstance.GetNextAnimationName();
		}
	}

	public abstract ScriptPosture GetSacsPostureParameter();

	public abstract void Shoo(bool yield, List<Sim> shooedSims);

	public bool Satisfies(CommodityKind condition, IGameObject target)
	{
		return Satisfaction(condition, target) > 0f || (PreviousPosture != null && PreviousPosture.Satisfies(condition, target));
	}

	public virtual bool Compatible(Posture currentPosture)
	{
		return false;
	}

	public virtual bool HandToolAllowIntersection(IGameObject objectToIntersect, Matrix44 testMatrix, bool bThisObjectShifted)
	{
		return false;
	}

	public virtual void ParentHeadlineFx(VisualEffect effect, Slot normalSlot)
	{
	}

	public virtual bool ParentPlumbBob(PlumbBob plumbbob, Slot originalSlot, Vector3 originalOffset)
	{
		return false;
	}

	public virtual bool Satisfies(PreconditionOptions options, IGameObject target, CommodityKind requiredCheck)
	{
		return options?.Satisfies(this, target, requiredCheck) ?? false;
	}

	public virtual float GetAutonomyScoreMultiplierForInteraction(Sim actor, IGameObject target, PosturePreconditionOptionsData options)
	{
		return 1f;
	}

	public virtual InteractionInstance GetTransition(InteractionInstance interaction)
	{
		CommodityKind requiredCheck = GetRequiredCheck();
		if (Satisfies(interaction.PosturePreconditions, interaction.Target, requiredCheck))
		{
			return null;
		}
		InteractionInstance interactionInstance = FindTransitionInteraction(interaction, requiredCheck);
		if (interactionInstance != null && Satisfies(interactionInstance.PosturePreconditions, interactionInstance.Target, requiredCheck))
		{
			return interactionInstance;
		}
		return GetStandingTransition();
	}

	public CommodityKind GetRequiredCheck()
	{
		CommodityKind result = CommodityKind.None;
		if (Satisfies(CommodityKind.CarryingChild, null) || Satisfies(CommodityKind.CarryingPet, null) || Satisfies(CommodityKind.CarryingHoloPet, null))
		{
			result = CommodityKind.MayCarryChild;
		}
		return result;
	}

	public virtual void AddInteractions(IActor actor, IActor target, List<InteractionObjectPair> results)
	{
		foreach (InteractionObjectPair interaction in Interactions)
		{
			interaction.AddInteractions(actor, results);
		}
	}

	public virtual StateMachineClient GetPostureStateMachine(PostureInteractions interaction, GetStateMachineDelegate GetInteractionStateMachine)
	{
		return GetInteractionStateMachine?.Invoke();
	}

	public void AddInteraction(InteractionDefinition interactionDefinition, IGameObject target)
	{
		InteractionObjectPair item = new InteractionObjectPair(interactionDefinition, target);
		mInteractions.Add(item);
	}

	public void AddSocialInteraction(InteractionDefinition interactionDefinition)
	{
		mSocialInteractionDefinitions.Add(interactionDefinition);
	}

	protected static InteractionInstance FindTransitionInteraction(InteractionInstance interaction, CommodityKind requiredCheck)
	{
		PreconditionOptions posturePreconditions = interaction.PosturePreconditions;
		IActor instanceActor = interaction.InstanceActor;
		IGameObject target = interaction.Target;
		Lot lotCurrent = target.LotCurrent;
		if (target.InInventory)
		{
			lotCurrent = instanceActor.LotCurrent;
		}
		FindTransitionInteractionHelper findTransitionInteractionHelper = new FindTransitionInteractionHelper(interaction, target);
		instanceActor.Autonomy.InteractionScorer.InteractionModifier = findTransitionInteractionHelper.CalculatePostureCheckScore;
		instanceActor.Autonomy.OverrideInteractionParameters = interaction.GetInteractionParameters().CloneForPostureTransition();
		InteractionInstance result = null;
		float num = 0f;
		foreach (PreconditionSet set in posturePreconditions.Sets)
		{
			if (requiredCheck != CommodityKind.None && !PostureCommodityImpliesCheck(set.Commodity, requiredCheck) && !set.ContainsCheck(requiredCheck))
			{
				continue;
			}
			findTransitionInteractionHelper.mSet = set;
			InteractionInstance interactionInstance;
			float num3;
			if (set.Commodity == CommodityKind.Standing)
			{
				InteractionObjectPair iop = new InteractionObjectPair(RemainStanding.Singleton, target);
				float useValue = instanceActor.Autonomy.InteractionScorer.GetUseValue(CommodityKind.Standing);
				instanceActor.Autonomy.InteractionScorer.SetUseValue(CommodityKind.Standing, 1f);
				float num2 = instanceActor.Autonomy.CalculateScore(iop, AutonomySearchType.PostureTransition, InteractionFlags.None);
				instanceActor.Autonomy.InteractionScorer.SetUseValue(CommodityKind.Standing, useValue);
				interactionInstance = null;
				num3 = set.Value;
				foreach (CommodityKind condition in set.Conditions)
				{
					switch (condition)
					{
					case CommodityKind.TargetInInventory:
						num3 = ((!instanceActor.Inventory.Contains(target)) ? 0f : 1f);
						break;
					case CommodityKind.PreferIfCurrentPosture:
						num3 = ((!(instanceActor.Posture is Sim.StandingPosture)) ? 0f : 1f);
						break;
					}
				}
				num3 = ((!(num3 > 1f)) ? (num3 * num2) : float.MaxValue);
			}
			else
			{
				interactionInstance = instanceActor.Autonomy.FindBestActionForCommodityOnLot(set.Commodity, lotCurrent, AutonomySearchType.PostureTransition);
				if (interactionInstance == null)
				{
					continue;
				}
				num3 = interactionInstance.GetPriority().Value;
			}
			if (num3 > num)
			{
				result = interactionInstance;
				num = num3;
			}
		}
		instanceActor.Autonomy.InteractionScorer.InteractionModifier = null;
		instanceActor.Autonomy.OverrideInteractionParameters = null;
		return result;
	}

	public static bool PostureCommodityImpliesCheck(CommodityKind postureCommodity, CommodityKind requiredCheck)
	{
		if ((postureCommodity == CommodityKind.CarryingChild || postureCommodity == CommodityKind.CarryingPet || postureCommodity == CommodityKind.CarryingHoloPet) && requiredCheck == CommodityKind.MayCarryChild)
		{
			return true;
		}
		return false;
	}

	protected Vector3 FindAveragePosition(List<Sim> sims)
	{
		Vector3 zero = Vector3.Zero;
		foreach (Sim sim in sims)
		{
			zero += sim.Position;
		}
		return zero / sims.Count;
	}

	public void CancelPosture(Sim sim)
	{
		OnCancelPosture();
		HasBeenCanceled = true;
		InteractionQueue interactionQueue = sim.InteractionQueue;
		InteractionInstance cancelTransition = GetCancelTransition();
		if (cancelTransition != null && cancelTransition.InteractionDefinition == interactionQueue.GetHeadInteraction())
		{
			return;
		}
		bool flag = true;
		List<ulong> list = new List<ulong>();
		IEnumerable<InteractionInstance> interactionList = interactionQueue.InteractionList;
		foreach (InteractionInstance item in interactionList)
		{
			if (Satisfies(item.PosturePreconditions, item.Target, CommodityKind.None))
			{
				if (RemoveInteractionFromQueue(item) && item.CancellableByPlayer && !item.MustRun)
				{
					list.Add(item.Id);
				}
				continue;
			}
			flag = false;
			break;
		}
		foreach (ulong item2 in list)
		{
			interactionQueue.CancelInteraction(item2, ExitReason.CancelledByPosture);
		}
		if (flag && cancelTransition != null)
		{
			cancelTransition.Hidden = true;
			interactionQueue.AddNext(cancelTransition);
		}
	}

	public virtual void CancelSocializing(Sim sim)
	{
		SimDescription simDescription = (SimDescription)Responder.Instance.HudModel.TalkedToSimDesc;
		sim.SocialComponent.LeaveConversation();
		Sim sim2 = simDescription?.CreatedSim;
		if (sim2 == null)
		{
			return;
		}
		InteractionQueue interactionQueue = sim.InteractionQueue;
		List<ulong> list = new List<ulong>();
		IEnumerable<InteractionInstance> interactionList = interactionQueue.InteractionList;
		foreach (InteractionInstance item in interactionList)
		{
			if (!Satisfies(item.PosturePreconditions, item.Target, CommodityKind.None))
			{
				break;
			}
			if (item.CancellableByPlayer && !item.MustRun)
			{
				if (item.Target != sim2)
				{
					break;
				}
				list.Add(item.Id);
			}
		}
		foreach (ulong item2 in list)
		{
			interactionQueue.CancelInteraction(item2, ExitReason.UserCanceled);
		}
		interactionQueue.FireQueueChanged();
	}

	public abstract Posture OnReset(IGameObject objectBeingReset);

	public virtual void OnCancelPosture()
	{
	}

	public virtual void OnExitPosture()
	{
	}

	public virtual void OnSimDestroy()
	{
	}

	public virtual void OnSimDisposed()
	{
	}

	public virtual ThumbnailKey GetIconKey()
	{
		if (Container != null)
		{
			ThumbnailKey thumbnailKey = Container.GetThumbnailKey();
			if (!(Container is Sim))
			{
				thumbnailKey.mSize = ThumbnailSize.Medium;
			}
			return thumbnailKey;
		}
		return ThumbnailKey.kInvalidThumbnailKey;
	}

	public abstract bool AllowsReactionOverlay();

	public abstract bool AllowsNormalSocials();

	public abstract bool AllowsRouting();

	public virtual bool AllowsCallOver()
	{
		return true;
	}

	public virtual bool AllowsReaction(AutonomyLevel level)
	{
		return true;
	}

	public virtual bool AllowsOverlays()
	{
		return true;
	}

	public static bool TestForShouldReplace(InteractionInstance thisInteraction, InteractionInstance existingInteraction)
	{
		if (!existingInteraction.StandardEntryCalled && existingInteraction.InteractionDefinition == thisInteraction.InteractionDefinition)
		{
			return true;
		}
		return false;
	}

	public static bool TestForRunningDuplicateInteraction(InteractionDefinition definition, Sim actor, IGameObject target)
	{
		InteractionInstance currentInteraction = actor.CurrentInteraction;
		if (currentInteraction != null && currentInteraction.StandardEntryCalled && currentInteraction.InteractionDefinition == definition && currentInteraction.Target == target)
		{
			return true;
		}
		return false;
	}

	public virtual void PlayScheduledIdle(IdleAnimationData idleAnimData, string jazzStateNamePrefix, bool isDistressIdle)
	{
	}

	public virtual bool HasSlaveRouteObjects(out List<GameObject> slaveObjs, out bool bSlavesRoute)
	{
		slaveObjs = null;
		bSlavesRoute = false;
		return false;
	}

	public virtual bool GroupTalkStartTalking()
	{
		return false;
	}

	public virtual bool GroupTalkStartListening()
	{
		return false;
	}

	public virtual bool GroupTalkPlayResponse(ReactionTypes response)
	{
		return false;
	}

	public virtual void GroupTalkStopTalking()
	{
	}

	public virtual void GroupTalkStopListening()
	{
	}

	public virtual bool ReactionAllowed()
	{
		return false;
	}
}
