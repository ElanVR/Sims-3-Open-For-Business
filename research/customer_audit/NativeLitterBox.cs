using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;

namespace Sims3.Gameplay.Objects.Pets;

public abstract class LitterBox : GameObject, IPetGuardable
{
	private sealed class UseLitterBox : Interaction<Sim, LitterBox>
	{
		private sealed class Definition : InteractionDefinition<Sim, LitterBox, UseLitterBox>
		{
			protected override bool Test(Sim a, LitterBox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		[ScoringFunction]
		public static float UseLitterBoxScoringFunction(Sim Actor, InteractionObjectPair interactionObjectPair)
		{
			if (!(interactionObjectPair.Target is LitterBox litterBox))
			{
				return 0f;
			}
			if (!litterBox.IsUber)
			{
				CleanableComponent cleanable = litterBox.Cleanable;
				if (cleanable == null)
				{
					return 0f;
				}
				return MathHelpers.LinearInterpolate(-100f, 0f, kCleanlinessScoreMultiplyer[1], kCleanlinessScoreMultiplyer[0], cleanable.DirtyLevel);
			}
			return 1f;
		}

		protected override bool Run()
		{
			if (!Actor.RouteToSlotListAndCheckInUse((IGameObject)Target, mRouteSlotsPet, out int slotIndex))
			{
				return false;
			}
			if (IsTooDirtyToUse())
			{
				return TryPushPeeOnFloor();
			}
			float chance = (Target.IsUber ? kSkittishTraitScaredChanceUberBox : kSkittishTraitScaredChance);
			if (Actor.HasTrait(TraitNames.SkittishPet) && RandomUtil.RandomChance(chance))
			{
				ThoughtBalloonManager.BalloonData balloonData = new ThoughtBalloonManager.BalloonData(Target.GetThumbnailKey());
				balloonData.BalloonType = ThoughtBalloonTypes.kThoughtBalloon;
				balloonData.LowAxis = ThoughtBalloonAxis.kDislike;
				balloonData.Duration = ThoughtBalloonDuration.Short;
				Actor.ThoughtBalloonManager.ShowBalloon(balloonData);
				Sim.PetStartle.Definition definition = new Sim.PetStartle.Definition(PetStartleReactionType.CatDogCoward, shouldRunAwayAfter: false, isFromRandomObject: false);
				InteractionInstance interactionInstance = definition.CreateInstance(Target, Actor, new InteractionPriority(InteractionPriorityLevel.High), Autonomous, cancellableByPlayer: false);
				if (Actor.InteractionQueue.TryPushAsContinuation(this, interactionInstance))
				{
					Sim.CatPeeStart catPeeStart = Sim.CatPeeStart.Singleton.CreateInstance(Actor, Actor, new InteractionPriority(InteractionPriorityLevel.High), Autonomous, cancellableByPlayer: true) as Sim.CatPeeStart;
					catPeeStart.FromLitterBox = true;
					Actor.InteractionQueue.TryPushAsContinuation(interactionInstance, catPeeStart);
				}
			}
			else
			{
				StandardEntry();
				if (Target.mIsCleaning && !WaitForLitterbox())
				{
					StandardExit();
					return false;
				}
				Target.EnableFootprint(kFootprintHash[slotIndex]);
				EnterStateMachine("LitterBox", "Enter", "x");
				SetActor("litterBox", Target);
				bool flag = Actor.HasTrait(TraitNames.PiggyPet) && RandomUtil.RandomChance(kChancePlayPiggyAnims);
				SetParameter("isPiggy", flag);
				BeginCommodityUpdates();
				AnimateSim("Use");
				EndCommodityUpdates(succeeded: true);
				AnimateSim("Exit");
				if (flag)
				{
					MakeLitterPile();
				}
				UpdateMotivesAndDirtyLevel();
				StandardExit();
			}
			return true;
		}

		private void UpdateMotivesAndDirtyLevel()
		{
			if (Target.IsUber)
			{
				Target.StartOneShotFunction(Target.RunSelfCleanOneShotTask, OneShotFunctionDisposeFlag.OnReset);
				return;
			}
			CleanableComponent cleanable = Target.Cleanable;
			int num = kHygieneLossPerUse[0];
			if (cleanable.VisualDirtyState == CleanableComponent.DirtyState.Dirty)
			{
				num = kHygieneLossPerUse[1];
			}
			else if (cleanable.VisualDirtyState == CleanableComponent.DirtyState.VeryDirty)
			{
				num = kHygieneLossPerUse[2];
			}
			Actor.Motives.SetValue(CommodityKind.Hygiene, Actor.Motives.GetValue(CommodityKind.Hygiene) + (float)num);
			cleanable.DirtyInc(Actor);
		}

		private void MakeLitterPile()
		{
			LitterPile litterPile = (LitterPile)GlobalFunctions.CreateObjectOutOfWorld("litterPile", ProductVersion.EP5);
			if (litterPile != null)
			{
				Vector3 position = Target.Position;
				Vector3 forward = Target.ForwardVector;
				FindGoodLocationBooleans fglBools = FindGoodLocationBooleans.StayInRoom | FindGoodLocationBooleans.PreferEmptyTiles | FindGoodLocationBooleans.Routable;
				if (GlobalFunctions.FindGoodLocationNearby(litterPile, ref position, ref forward, 0.5f, GlobalFunctions.FindGoodLocationStrategies.All, fglBools))
				{
					litterPile.SetPosition(position);
					litterPile.SetForward(forward);
					litterPile.SetOpacity(0f, 0f);
					litterPile.AddToWorld();
					litterPile.FadeIn(yield: false);
				}
				else
				{
					litterPile.Destroy();
					litterPile = null;
				}
			}
		}

		private bool IsTooDirtyToUse()
		{
			if (Target.IsUber)
			{
				return false;
			}
			CleanableComponent cleanable = Target.Cleanable;
			if (cleanable == null)
			{
				return false;
			}
			if (cleanable.VisualDirtyState == CleanableComponent.DirtyState.Clean || Actor.HasTrait(TraitNames.PiggyPet))
			{
				return false;
			}
			if (cleanable.VisualDirtyState == CleanableComponent.DirtyState.VeryDirty)
			{
				if (Actor.HasTrait(TraitNames.ProudPet) || Actor.HasTrait(TraitNames.NeatPet))
				{
					return true;
				}
				return RandomUtil.RandomChance(kChanceNormalNotUseVeryDirtyBox);
			}
			if (Actor.HasTrait(TraitNames.ProudPet) || Actor.HasTrait(TraitNames.NeatPet))
			{
				return RandomUtil.RandomChance(kChanceProudNotUseDirtyBox);
			}
			return false;
		}

		private bool TryPushPeeOnFloor()
		{
			ThoughtBalloonManager.BalloonData balloonData = new ThoughtBalloonManager.BalloonData(Target.GetThoughtBalloonThumbnailKey());
			balloonData.LowAxis = ThoughtBalloonAxis.kDislike;
			Actor.ThoughtBalloonManager.ShowBalloon(balloonData);
			Sim.CatPeeStart catPeeStart = Sim.CatPeeStart.Singleton.CreateInstance(Actor, Actor, new InteractionPriority(InteractionPriorityLevel.High), Autonomous, cancellableByPlayer: true) as Sim.CatPeeStart;
			catPeeStart.FromLitterBox = true;
			return Actor.InteractionQueue.TryPushAsContinuation(this, catPeeStart);
		}

		private bool WaitForLitterbox()
		{
			Actor.LoopIdle();
			DateAndTime previousDateAndTime = SimClock.CurrentTime();
			while (Target.mIsCleaning)
			{
				Simulator.Sleep(30u);
				if (SimClock.ElapsedTime(TimeUnit.Minutes, previousDateAndTime) > 5f)
				{
					return false;
				}
				if (Actor.HasExitReason(ExitReason.Default))
				{
					return false;
				}
			}
			return true;
		}

		public override void Cleanup()
		{
			for (int i = 0; i < kFootprintHash.Length; i++)
			{
				Target.DisableFootprint(kFootprintHash[i]);
			}
			base.Cleanup();
		}
	}

	public class CleanLitterBox : CleanableComponent.Clean<LitterBox>
	{
		private new sealed class Definition : Definition<CleanLitterBox>
		{
		}

		private TrashPile mTrashPile;

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (!Actor.RouteToSlotListAndCheckInUse((IGameObject)Target, mRouteSlotsSim, out int _))
			{
				return false;
			}
			StandardEntry();
			bool flag = Target.Cleanable.VisualDirtyState == CleanableComponent.DirtyState.VeryDirty;
			mTrashPile = (TrashPile)GlobalFunctions.CreateObject("TrashPileIndoor", Vector3.Origin, 0, Vector3.UnitZ);
			mTrashPile.SetHiddenFlags(HiddenFlags.Everything);
			mTrashPile.SwitchToBag();
			if (flag && RandomUtil.RandomChance(kChanceDryHeave))
			{
				Actor.PlayReaction(ReactionTypes.Nauseous, ReactionSpeed.ImmediateWithoutOverlay);
				Actor.BuffManager.AddElement(BuffNames.Nauseous, Origin.FromDirtyLitterBox);
			}
			EnterStateMachine("LitterBox", "Enter", "x");
			SetActor("litterBox", Target);
			SetActor("trashBag", mTrashPile);
			AddOneShotScriptEventHandler(101u, EventCallbackCreateBagInHand);
			BeginCommodityUpdates();
			AnimateSim("Clean");
			EndCommodityUpdates(succeeded: true);
			AnimateSim("Exit");
			Target.Cleanable.ForceClean();
			EventTracker.SendEvent(EventTypeId.kCleanedObject, Actor, Target);
			TrashPile.PutHeldTrashInCan(this, forceOutdoor: false, 1);
			StandardExit();
			return true;
		}

		public void EventCallbackCreateBagInHand(StateMachineClient sender, IEvent evt)
		{
			CarrySystem.EnterWhileHolding(Actor, mTrashPile);
			mTrashPile.TrashUnits = 1;
			mTrashPile.SetHiddenFlags(HiddenFlags.Nothing);
		}
	}

	public class EatFromLitterBox : Interaction<Sim, LitterBox>
	{
		private sealed class Definition : InteractionDefinition<Sim, LitterBox, EatFromLitterBox>
		{
			protected override bool Test(Sim a, LitterBox target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (!Actor.RouteToSlotListAndCheckInUse((IGameObject)Target, mRouteSlotsPet, out int _))
			{
				return false;
			}
			StandardEntry();
			EnterStateMachine("LitterBox", "Enter", "x");
			BeginCommodityUpdates();
			AnimateSim("Eat");
			EndCommodityUpdates(succeeded: true);
			AnimateSim("Exit");
			if (RandomUtil.RandomChance((float)kChanceNauseousFromEat + PetManager.GetSkittishPetNausousMultiplier(Actor)))
			{
				Actor.BuffManager.AddElement(BuffNames.NauseousPet, Origin.FromEatingKittyLitter);
			}
			StandardExit();
			return true;
		}
	}

	public class LitterBoxCleanable : CleanableComponent
	{
		private LitterBoxCleanable()
		{
		}

		public LitterBoxCleanable(LitterBox o, Tuning tuning)
			: base(o, tuning)
		{
		}

		public override void SetVisualState(DirtyState state)
		{
			switch (state)
			{
			case DirtyState.Clean:
				Owner.SetGeometryState(kGeoStateClean);
				break;
			case DirtyState.Dirty:
				Owner.SetGeometryState(kGeoStateDirty);
				break;
			case DirtyState.VeryDirty:
				Owner.SetGeometryState(kGeoStateVeryDirty);
				break;
			}
			((LitterBox)Owner).UpdateStinkFX(state);
		}
	}

	private static readonly string sLocalizationKey = "Sims3/Gameplay/Objects/Pets/LitterBox:";

	[Tunable]
	[TunableComment("Range 0-100: Chance of using piggy cat version use litter box animations if pet is piggy.")]
	private static int kChancePlayPiggyAnims = 80;

	[Tunable]
	[TunableComment("negative values [Clean, Dirty, VeryDirty] Hygiene Loss when cat uses litter box for each clean stage of the box")]
	private static int[] kHygieneLossPerUse = new int[3] { -10, -20, -30 };

	[TunableComment("Range 0-100: Chance Sim dry heaving and getting disgusted buff when cleaning an extremely dirty litter box.")]
	[Tunable]
	private static int kChanceDryHeave = 50;

	[Tunable]
	[TunableComment("Range 0-100: Chance Dog gets nauseous buff from eating out of the litter box.")]
	private static int kChanceNauseousFromEat = 50;

	[Tunable]
	[TunableComment("Chance for skittish pets to get scared by the litter box and go somewhere else.")]
	private static float kSkittishTraitScaredChance = 50f;

	[TunableComment("Chance for skittish pets to get scared by the UBER litter box and go somewhere else.")]
	[Tunable]
	private static float kSkittishTraitScaredChanceUberBox = 80f;

	[TunableComment("Range 0-100: Chance Proud cats will refuse to use Dirty Litter Box and pee on floor instead.")]
	[Tunable]
	private static int kChanceProudNotUseDirtyBox = 80;

	[TunableComment("Range 0-100: Chance Normal pets cats will refuse to use Extremely Dirty Litter Box and pee on floor instead.")]
	[Tunable]
	private static int kChanceNormalNotUseVeryDirtyBox = 80;

	[TunableComment("Range:[cleanest state, dirtiest state] float, Description: Scoring multiplier to autonomously choose this litter box.  Actual value is linearly interpolated based on dirty level of box.")]
	[Tunable]
	private static float[] kCleanlinessScoreMultiplyer = new float[2] { 1f, 0.2f };

	private static Slot[] mRouteSlotsPet = new Slot[4]
	{
		Slot.RoutingSlot_4,
		Slot.RoutingSlot_5,
		Slot.RoutingSlot_6,
		Slot.RoutingSlot_7
	};

	private static Slot[] mRouteSlotsSim = new Slot[4]
	{
		Slot.RoutingSlot_8,
		Slot.RoutingSlot_9,
		Slot.RoutingSlot_10,
		Slot.RoutingSlot_11
	};

	private static readonly uint[] kFootprintHash = new uint[4]
	{
		ResourceUtils.HashString32("litterBox_ftp_placementPathingToggleNShape"),
		ResourceUtils.HashString32("litterBox_ftp_placementPathingToggleEShape"),
		ResourceUtils.HashString32("litterBox_ftp_placementPathingToggleSShape"),
		ResourceUtils.HashString32("litterBox_ftp_placementPathingToggleWShape")
	};

	protected static string kGeoStateClean = "sandClean";

	private static string kGeoStateDirty = "sandDirty";

	private static string kGeoStateVeryDirty = "sandVeryDirty";

	private static string kUberBoxMaterialInUse = "InUse";

	private VisualEffect mStinkFX;

	private bool mIsCleaning;

	private StateMachineClient mSelfCleanStateMachine;

	protected virtual bool IsUber => false;

	private static string LocalizeString(string name, params object[] parameters)
	{
		return Localization.LocalizeString(sLocalizationKey + name, parameters);
	}

	public LitterBox()
	{
	}

	public override void OnStartup()
	{
		AddInteraction(UseLitterBox.Singleton);
	}

	public override void Dispose()
	{
		if (mStinkFX != null)
		{
			mStinkFX.Dispose();
			mStinkFX = null;
		}
		if (mSelfCleanStateMachine != null)
		{
			mSelfCleanStateMachine.Dispose();
			mSelfCleanStateMachine = null;
		}
		base.Dispose();
	}

	private void UpdateStinkFX(CleanableComponent.DirtyState dirtyState)
	{
		if (mStinkFX != null)
		{
			mStinkFX.Stop();
			mStinkFX.Dispose();
			mStinkFX = null;
		}
		switch (dirtyState)
		{
		case CleanableComponent.DirtyState.Dirty:
			mStinkFX = VisualEffect.Create("Ep5litterpilestink");
			mStinkFX.ParentTo(this, Slot.FXJoint_0);
			mStinkFX.Start();
			break;
		case CleanableComponent.DirtyState.VeryDirty:
			mStinkFX = VisualEffect.Create("Ep5litterpilestinknflies");
			mStinkFX.ParentTo(this, Slot.FXJoint_0);
			mStinkFX.Start();
			break;
		}
	}

	private void RunSelfCleanOneShotTask()
	{
		if (mSelfCleanStateMachine == null)
		{
			mIsCleaning = true;
			mSelfCleanStateMachine = StateMachineClient.Acquire(this, "LitterBox", AnimationPriority.kAPDefault);
			mSelfCleanStateMachine.SetActor("litterBox", this);
			mSelfCleanStateMachine.EnterState("litterBox", "Enter");
			mSelfCleanStateMachine.AddOneShotScriptEventHandler(117u, OnSelfCleanAnimationEvent);
			mSelfCleanStateMachine.AddOneShotScriptEventHandler(118u, OnSelfCleanAnimationEvent);
			mSelfCleanStateMachine.RequestState("litterBox", "SelfClean");
			mSelfCleanStateMachine.RequestState("litterBox", "Exit");
			mSelfCleanStateMachine.Dispose();
			mSelfCleanStateMachine = null;
			mIsCleaning = false;
		}
	}

	protected virtual void OnSelfCleanAnimationEvent(StateMachineClient smc, IEvent evt)
	{
		if (evt.EventId == 117)
		{
			SetMaterial(kUberBoxMaterialInUse);
		}
		else
		{
			SetMaterial("Default");
		}
	}

	protected override void DoReset(ResetInformation resetInformation)
	{
		for (int i = 0; i < kFootprintHash.Length; i++)
		{
			DisableFootprint(kFootprintHash[i]);
		}
		base.DoReset(resetInformation);
	}
}
