using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.Objects.Appliances
{
	public abstract class Stove : UpdateableCabinetry, ICookingAppliance, ICabinetryExtender, ISemiBurnable, ICanBeDusted, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent, IStove
	{
		public class ImprovedCookingQualityTuning
		{
			[TunableComment("Upgrade tuning for ImproveCookingQuality upgrade")]
			public Handiness.UpgradeTuning UpgradeTuning = new Handiness.UpgradeTuning();

			[TunableComment("Multiplier applied to bonus food points")]
			public float CookingQualityMultiplier = 1.2f;
		}

		public class Tuning
		{
			[TunableComment("The chance of a fire *if* it has already been decided the sim will fail randomly.")]
			public float ChanceOfRandomFireAfterFailure = 5f;

			[TunableComment("The chance of a random failure at the end of cooking (either burning or fire.")]
			public float ChanceOfRandomFailureMultiplier = 1.2f;

			[TunableComment("A food point bonus for this stove variety.")]
			public int ApplianceBonusFoodPoints = 10;

			[TunableComment("A multiplier applied to the cooking skill points the sim gets when completing a recipe using this stove.")]
			public float ApplianceCookingSkillMultiplier = 1f;

			[TunableComment("Set to true if this stove can catch fire.")]
			public bool CanCatchFire = true;

			[TunableComment("Set to true if this stove can burn food.")]
			public bool CanBurn = true;

			[TunableComment("The minutes the sim has to overcook food on this stove until it burns.")]
			public float MinutesUntilBurning = 10f;

			[TunableComment("A multiplier applied to the cooking speed. Higher == faster.")]
			public float CookSpeedMultiplier = 1f;

			[TunableComment("The minutes the sim has to overcook food on this stove until it catches fire.")]
			public float MinutesUntilFire = 30f;
		}

		[Persistable]
		internal class StartContainerVFXHelper
		{
			private ServingContainer mContainer;

			private StartContainerVFXHelper()
			{
			}

			public StartContainerVFXHelper(ServingContainer container)
			{
				mContainer = container;
			}

			public void Callback(StateMachineClient smc, IEvent evt)
			{
				mContainer.StartSmokeSteamVFX();
			}
		}

		[Persistable]
		internal class BakingDishVFXHelper
		{
			private BakingDish mDish;

			private BakingDishVFXHelper()
			{
			}

			public BakingDishVFXHelper(BakingDish dish)
			{
				mDish = dish;
			}

			public void Callback(StateMachineClient smc, IEvent evt)
			{
				mDish.StartSmokeSteamVFX();
			}
		}

		[Persistable]
		internal class StopCookingHelper
		{
			private Stove mStove;

			private IPartOfCookingProcess mTarget;

			private StopCookingHelper()
			{
			}

			public StopCookingHelper(Stove stove, IPartOfCookingProcess target)
			{
				mStove = stove;
				mTarget = target;
			}

			public void Callback(StateMachineClient smc, IEvent evt)
			{
				mTarget.StopVFX();
			}
		}

		[Persistable]
		internal class TransferToFryingPanHelper
		{
			private FryingPan mFryingPan;

			private ServingContainer mContainer;

			private FoodProp mNewFoodProp;

			private FoodProp mOldFoodProp;

			public TransferToFryingPanHelper()
			{
			}

			public TransferToFryingPanHelper(FryingPan fryingPan, ServingContainer servingContainer, FoodProp foodProp)
			{
				mFryingPan = fryingPan;
				mContainer = servingContainer;
				mNewFoodProp = foodProp;
				mOldFoodProp = fryingPan.ContainedFood;
			}

			public void Callback(StateMachineClient smc, IEvent evt)
			{
				if (mOldFoodProp != null)
				{
					mOldFoodProp.Destroy();
				}
				if (mNewFoodProp != null && mContainer != null)
				{
					mNewFoodProp.ParentToSlot(mContainer, Slot.ContainmentSlot_0);
				}
			}
		}

		public sealed class UpgradeSelfCleaning : CleanableComponent.UpgradeSelfCleaning<Stove>
		{
			private new sealed class Definition : Definition<UpgradeSelfCleaning>
			{
				protected override string GetInteractionName(Sim a, Stove target, InteractionObjectPair interaction)
				{
					return target.Upgradable.GetInteractionName(Upgrade.SelfCleaning);
				}

				protected override bool Test(Sim a, Stove target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.IsSelfCleaning || target.InUse || target.mHasGasLeak)
					{
						return false;
					}
					return base.Test(a, target, isAutonomous, ref greyedOutTooltipCallback);
				}
			}

			private const string sLocalizationKey = "Gameplay/Objects/Appliances/Stove/UpgradeSelfCleaning";

			public static readonly InteractionDefinition Singleton = new Definition();

			private static string LocalizeString(string name, params object[] parameters)
			{
				return Localization.LocalizeString("Gameplay/Objects/Appliances/Stove/UpgradeSelfCleaning:" + name, parameters);
			}

			public override string GetInteractionName()
			{
				return Target.Upgradable.GetInteractionQueueName(Upgrade.SelfCleaning);
			}

			protected override bool Run()
			{
				if (!Actor.RouteToSlot(Target, Slot.RoutingSlot_1))
				{
					return false;
				}
				UpgradableComponent upgradable = Target.Upgradable;
				if (Target.IsSelfCleaning)
				{
					return false;
				}
				StandardEntry();
				Stove.EnterStateMachine((InteractionInstance)this, "Enter Upgrade");
				AnimateSim("Upgrade loop");
				upgradable.StartUpgrade(Upgrade.SelfCleaning, this, UpgradeTuning);
				BeginCommodityUpdates();
				bool flag = DoLoop(ExitReason.Default);
				EndCommodityUpdates(flag);
				AnimateSim("Upgrade Exit");
				switch (upgradable.StopUpgrade(this, UpgradeTuning))
				{
				case UpgradeResult.Success:
					Target.Cleanable.SelfClean();
					break;
				case UpgradeResult.BadFailure:
					Target.Cleanable.ForceDirty();
					break;
				}
				TraitFunctions.CheckForNeuroticAnxiety(Actor, TraitFunctions.NeuroticTraitAnxietyType.Stove);
				StandardExit();
				return flag;
			}
		}

		private sealed class UpgradeFireproof : Interaction<Sim, Stove>, IOutfitChangeInteraction, IInteractionInstance
		{
			private sealed class Definition : InteractionDefinition<Sim, Stove, UpgradeFireproof>
			{
				protected override string GetInteractionName(Sim a, Stove target, InteractionObjectPair interaction)
				{
					return target.Upgradable.GetInteractionName(Upgrade.Fireproof);
				}

				protected override bool Test(Sim a, Stove target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.Upgradable.Fireproof || !target.StoveTuning.CanCatchFire || target.InUse || target.mHasGasLeak)
					{
						return false;
					}
					return true;
				}
			}

			private const string sLocalizationKey = "Gameplay/Objects/Appliances/Stove/UpgradeFireproof";

			private Sim.SwitchOutfitHelper mSwitchOutfitHelper;

			public static readonly InteractionDefinition Singleton = new Definition();

			public Sim.SwitchOutfitHelper SwitchOutfitHelper
			{
				get
				{
					return mSwitchOutfitHelper;
				}
				set
				{
					if (mSwitchOutfitHelper != value)
					{
						if (mSwitchOutfitHelper != null)
						{
							mSwitchOutfitHelper.Dispose();
						}
						mSwitchOutfitHelper = value;
					}
				}
			}

			private static string LocalizeString(string name, params object[] parameters)
			{
				return Localization.LocalizeString("Gameplay/Objects/Appliances/Stove/UpgradeFireproof:" + name, parameters);
			}

			public override void Cleanup()
			{
				SwitchOutfitHelper = null;
				base.Cleanup();
			}

			public override string GetInteractionName()
			{
				return Target.Upgradable.GetInteractionQueueName(Upgrade.Fireproof);
			}

			public override void ConfigureInteraction()
			{
				Target.Upgradable.ConfigureStages(this, Target.UpgradeMakeFireproofTuning, Upgrade.Fireproof);
			}

			protected override bool Run()
			{
				if (!Actor.RouteToSlot(Target, Slot.RoutingSlot_1))
				{
					return false;
				}
				UpgradableComponent upgradable = Target.Upgradable;
				if (upgradable.Fireproof)
				{
					return false;
				}
				StandardEntry();
				Stove.EnterStateMachine((InteractionInstance)this, "Enter Upgrade");
				AnimateSim("Upgrade loop");
				upgradable.StartUpgrade(Upgrade.Fireproof, this, Target.UpgradeMakeFireproofTuning);
				BeginCommodityUpdates();
				bool flag = DoLoop(ExitReason.Default);
				EndCommodityUpdates(flag);
				AnimateSim("Upgrade Exit");
				UpgradeResult upgradeResult = upgradable.StopUpgrade(this, Target.UpgradeMakeFireproofTuning);
				if (upgradeResult == UpgradeResult.BadFailure)
				{
					FireManager.AddFire(Target);
				}
				TraitFunctions.CheckForNeuroticAnxiety(Actor, TraitFunctions.NeuroticTraitAnxietyType.Stove);
				StandardExit();
				return flag;
			}
		}

		private sealed class UpgradeImproveCookingQuality : Interaction<Sim, Stove>, IOutfitChangeInteraction, IInteractionInstance
		{
			private sealed class Definition : InteractionDefinition<Sim, Stove, UpgradeImproveCookingQuality>
			{
				protected override string GetInteractionName(Sim a, Stove target, InteractionObjectPair interaction)
				{
					return target.Upgradable.GetInteractionName(Upgrade.ImprovedCookingQuality);
				}

				protected override bool Test(Sim a, Stove target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.Upgradable.ImprovedCookingQuality || target.InUse || target.mHasGasLeak)
					{
						return false;
					}
					return true;
				}
			}

			private const string sLocalizationKey = "Gameplay/Objects/Appliances/Stove/UpgradeImproveCookingQuality";

			private Sim.SwitchOutfitHelper mSwitchOutfitHelper;

			public static readonly InteractionDefinition Singleton = new Definition();

			public Sim.SwitchOutfitHelper SwitchOutfitHelper
			{
				get
				{
					return mSwitchOutfitHelper;
				}
				set
				{
					if (mSwitchOutfitHelper != value)
					{
						if (mSwitchOutfitHelper != null)
						{
							mSwitchOutfitHelper.Dispose();
						}
						mSwitchOutfitHelper = value;
					}
				}
			}

			private static string LocalizeString(string name, params object[] parameters)
			{
				return Localization.LocalizeString("Gameplay/Objects/Appliances/Stove/UpgradeImproveCookingQuality:" + name, parameters);
			}

			public override void Cleanup()
			{
				SwitchOutfitHelper = null;
				base.Cleanup();
			}

			public override string GetInteractionName()
			{
				return Target.Upgradable.GetInteractionQueueName(Upgrade.ImprovedCookingQuality);
			}

			public override void ConfigureInteraction()
			{
				Target.Upgradable.ConfigureStages(this, Target.UpgradeImprovedCookingQualityTuning.UpgradeTuning, Upgrade.ImprovedCookingQuality);
			}

			protected override bool Run()
			{
				if (!Actor.RouteToSlot(Target, Slot.RoutingSlot_1))
				{
					return false;
				}
				UpgradableComponent upgradable = Target.Upgradable;
				if (upgradable.ImprovedCookingQuality)
				{
					return false;
				}
				StandardEntry();
				Stove.EnterStateMachine((InteractionInstance)this, "Enter Upgrade");
				AnimateSim("Upgrade loop");
				UpgradeResult upgradeResult = upgradable.StartUpgrade(Upgrade.ImprovedCookingQuality, this, Target.UpgradeImprovedCookingQualityTuning.UpgradeTuning);
				BeginCommodityUpdates();
				bool flag = DoLoop(ExitReason.Default);
				EndCommodityUpdates(flag);
				if (upgradeResult == UpgradeResult.BadFailure)
				{
					upgradable.UpgradeResult = UpgradeResult.Shocked;
				}
				AnimateSim("Upgrade Exit");
				upgradeResult = upgradable.StopUpgrade(this, Target.UpgradeImprovedCookingQualityTuning.UpgradeTuning);
				TraitFunctions.CheckForNeuroticAnxiety(Actor, TraitFunctions.NeuroticTraitAnxietyType.Stove);
				StandardExit();
				return flag;
			}
		}

		public class Tinker : UpgradableComponent.TinkerBaseInteraction<Stove>
		{
			private new sealed class Definition : Definition<Tinker>
			{
				protected override bool Test(Sim a, Stove target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.mHasGasLeak)
					{
						return false;
					}
					return base.Test(a, target, isAutonomous, ref greyedOutTooltipCallback);
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				if (!Actor.RouteToSlot(Target, Slot.RoutingSlot_1))
				{
					return false;
				}
				UpgradableComponent upgradable = Target.Upgradable;
				StandardEntry();
				Stove.EnterStateMachine((InteractionInstance)this, "Enter Upgrade");
				AnimateSim("Upgrade loop");
				StartTinkering(Actor);
				BeginCommodityUpdates();
				bool flag = DoLoop(ExitReason.Default, TinkerLoopCallback, mCurrentStateMachine, Handiness.kMinutesPerTinkerDiceRoll);
				EndCommodityUpdates(flag);
				AnimateSim("Upgrade Exit");
				StopTinkering();
				StandardExit();
				return flag;
			}
		}

		public class FixGasLeak : Interaction<Sim, Stove>
		{
			public class FixGasLeakStage : Stage
			{
				private FixGasLeak mInteractionInstance;

				public override string Name
				{
					get
					{
						return mInteractionInstance.GetInteractionName();
					}
				}

				public override bool Selectable
				{
					get
					{
						return false;
					}
				}

				public override bool VisibleProgress
				{
					get
					{
						return true;
					}
				}

				public FixGasLeakStage()
				{
				}

				public FixGasLeakStage(FixGasLeak instance)
				{
					mInteractionInstance = instance;
				}

				public override float TotalTime()
				{
					return mInteractionInstance.mTotalTime;
				}

				public override float TimeRemaining(InteractionInstance instance)
				{
					return TotalTime() * (1f - PortionComplete(instance));
				}

				public override bool IsComplete(InteractionInstance instance)
				{
					return false;
				}

				public override float PortionComplete(InteractionInstance instance)
				{
					return mInteractionInstance.Target.mGasLeakProgress;
				}

				public override void Start()
				{
				}
			}

			private sealed class Definition : InteractionDefinition<Sim, Stove, FixGasLeak>, IUsableDuringFire
			{
				protected override bool Test(Sim a, Stove target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.mHasGasLeak && a.Occupation != null)
					{
						return a.Occupation.CareerGuid == 18577542249709024L;
					}
					return false;
				}

				protected override string GetInteractionName(Sim actor, Stove target, InteractionObjectPair iop)
				{
					return GetLocalizedName(target);
				}
			}

			private float mTotalTime;

			private static string kLocKey = "Gameplay/Objects/Appliances/Stove:";

			[TunableComment("How many Sim minutes it takes to fix gas leak if Sim has no handiness skill")]
			[Tunable]
			private static int kMaxTimeToFix = 60;

			[Tunable]
			[TunableComment("How many Sim minutes it takes to fix gas leak if Sim has max handiness skill level")]
			private static int kMinTimeToFix = 10;

			public static readonly InteractionDefinition Singleton = new Definition();

			private static string GetLocalizedName(Stove target)
			{
				if (target.mGasLeakProgress > 0f)
				{
					return Localization.LocalizeString(kLocKey + "FixGasLeakContinue", target.mGasLeakProgress * 100f);
				}
				return Localization.LocalizeString(kLocKey + "FixGasLeak");
			}

			public override void ConfigureInteraction()
			{
				List<Stage> list = new List<Stage>();
				FixGasLeakStage item = new FixGasLeakStage(this);
				list.Add(item);
				SetStages(list);
			}

			public override string GetInteractionName()
			{
				return GetLocalizedName(Target);
			}

			protected override bool Run()
			{
				RequestWalkStyle(Sim.WalkStyle.Run);
				bool flag = Actor.RouteToSlot(Target, Slot.RoutingSlot_1);
				UnrequestWalkStyle(Sim.WalkStyle.Run);
				if (!flag)
				{
					return false;
				}
				StandardEntry();
				Handiness skill = Actor.SkillManager.GetSkill<Handiness>(SkillNames.Handiness);
				if (skill == null)
				{
					Actor.SkillManager.AddElement(SkillNames.Handiness);
				}
				mTotalTime = GetTimeToCompletion();
				StartStages();
				Stove.EnterStateMachine((InteractionInstance)this, "Enter Upgrade");
				AnimateSim("Upgrade loop");
				BeginCommodityUpdates();
				bool flag2 = DoLoop(ExitReason.Default, FixLoopCallback, mCurrentStateMachine);
				EndCommodityUpdates(flag2);
				AnimateSim("Upgrade Exit");
				if (flag2)
				{
					Target.StopGasLeak();
					Occupation.SimCompletedTask(Actor, TaskId.GasLeak, Target);
				}
				StandardExit();
				return flag2;
			}

			public void FixLoopCallback(StateMachineClient smc, LoopData ld)
			{
				Target.mGasLeakProgress += ld.mDeltaTime / mTotalTime;
				if (Target.mGasLeakProgress >= 1f)
				{
					Target.mGasLeakProgress = 0f;
					Actor.AddExitReason(ExitReason.Finished);
				}
			}

			private float GetTimeToCompletion()
			{
				Handiness skill = Actor.SkillManager.GetSkill<Handiness>(SkillNames.Handiness);
				return MathHelpers.LinearInterpolate(0f, skill.MaxSkillLevel, kMaxTimeToFix, kMinTimeToFix, skill.SkillLevel);
			}
		}

		public const string kActorName = "Stove";

		private const string kSmokeLeakFX = "stoveSmokeLeakFx";

		private const string kBurnerFX = "stoveBurnerFlameFx";

		private const string kBurnerSFX = "stove_burner_lp";

		private const string kGasFX = "ep2gasleak";

		public const Slot kContainmentSlot_Burner = Slot.ContainmentSlot_3;

		public const Slot kContainmentSlot_OvenShelf = Slot.ContainmentSlot_2;

		public const Slot kRoutingSlotOven = Slot.RoutingSlot_0;

		public const Slot kRoutingSlotStove = Slot.RoutingSlot_1;

		public const Slot kFXSlot_Oven = Slot.FXJoint_6;

		public const Slot kFXSlot_Burner = Slot.FXJoint_0;

		private VisualEffect mOvenSmokeVFX;

		private VisualEffect mBurnerEffect;

		private AlarmHandle mCookingAlarm = AlarmHandle.kInvalidHandle;

		private AlarmHandle mAbsentMindedAlarm = AlarmHandle.kInvalidHandle;

		private ObjectSound mBurnerSound;

		private bool mHasGasLeak;

		private float mGasLeakProgress;

		private VisualEffect mGasLeakVFX;

		[TunableComment("Make Fireproof upgrade tuning for all stoves.")]
		[Tunable]
		private static Handiness.UpgradeTuning kUpgradeMakeFireproofTuning = new Handiness.UpgradeTuning();

		[Tunable]
		[TunableComment("Tuning for ImproveCookingQuality upgrade for all stoves.")]
		private static ImprovedCookingQualityTuning kUpgradeImprovedCookingQualityTuning = new ImprovedCookingQualityTuning();

		private List<Cabinetry> mCounterUtilsList;

		public static GlobalFunctions.FindObjectValidityTest sStoveTopUseTestDelegate = TestUseStoveTop;

		public static GlobalFunctions.FindObjectValidityTest sInOvenUseTestDelegate = TestUseOven;

		public abstract CleanableComponent.Tuning CleanableTuning { get; }

		public abstract Tuning StoveTuning { get; }

		public bool HasGasLeak
		{
			get
			{
				return mHasGasLeak;
			}
		}

		public virtual bool IsSelfCleaning
		{
			get
			{
				return Upgradable.CurrentUpgrade == Upgrade.SelfCleaning;
			}
		}

		public virtual string BurnerVFXName
		{
			get
			{
				return "stoveBurnerFlameFx";
			}
		}

		public Handiness.UpgradeTuning UpgradeMakeFireproofTuning
		{
			get
			{
				return kUpgradeMakeFireproofTuning;
			}
		}

		public ImprovedCookingQualityTuning UpgradeImprovedCookingQualityTuning
		{
			get
			{
				return kUpgradeImprovedCookingQualityTuning;
			}
		}

		public float ChanceOfRandomFireAfterFailure
		{
			get
			{
				return StoveTuning.ChanceOfRandomFireAfterFailure;
			}
		}

		public float ChanceOfRandomFailureMultiplier
		{
			get
			{
				return StoveTuning.ChanceOfRandomFailureMultiplier;
			}
		}

		public int ApplianceBonusFoodPoints
		{
			get
			{
				return StoveTuning.ApplianceBonusFoodPoints;
			}
		}

		public float ApplianceFoodPointMultiplier
		{
			get
			{
				if (Upgradable.ImprovedCookingQuality)
				{
					return UpgradeImprovedCookingQualityTuning.CookingQualityMultiplier;
				}
				return 1f;
			}
		}

		public float ApplianceCookingSkillMultiplier
		{
			get
			{
				return StoveTuning.ApplianceCookingSkillMultiplier;
			}
		}

		public bool CanCatchFire
		{
			get
			{
				if (!Upgradable.Fireproof)
				{
					return StoveTuning.CanCatchFire;
				}
				return false;
			}
		}

		public bool CanBurn
		{
			get
			{
				return StoveTuning.CanBurn;
			}
		}

		public float MinutesUntilBurning
		{
			get
			{
				return StoveTuning.MinutesUntilBurning;
			}
		}

		public float MinutesUntilFire
		{
			get
			{
				return StoveTuning.MinutesUntilFire;
			}
		}

		public PrivateEyeInteractions.DustingLoopState AnimationStateName
		{
			get
			{
				return PrivateEyeInteractions.DustingLoopState.DustCounterLoop;
			}
		}

		public SurfaceHeight HeightForDusting
		{
			get
			{
				return SurfaceHeight.Counter;
			}
		}

		public void StopCooking()
		{
			StopCooking(false);
		}

		public void StopCooking(bool bFromDtor)
		{
			RemoveAlarm(mCookingAlarm);
			mCookingAlarm = AlarmHandle.kInvalidHandle;
			StopOvenSmokeVFX(bFromDtor);
			StopBurnerVFX(bFromDtor);
			StopBurnerSound(null, null);
			IPartOfCookingProcess partOfCookingProcess = GetContainedObject(Slot.ContainmentSlot_3) as IPartOfCookingProcess;
			if (partOfCookingProcess != null)
			{
				partOfCookingProcess.StopVFX();
			}
		}

		public Stove()
		{
		}

		public override void OnStartup()
		{
			AddComponent<StoveCleanable>(new object[1] { CleanableTuning });
			AddComponent<SyphonableComponent>(new object[0]);
			AddInteraction(Stove_Have.Singleton);
			AddInteraction(Stove_Clean.Singleton);
			AddInteraction(UpgradeFireproof.Singleton);
			AddInteraction(UpgradeImproveCookingQuality.Singleton);
			AddInteraction(Stove_Check.Singleton);
			AddInteraction(Tinker.Singleton);
			AddInteraction(FixGasLeak.Singleton);
			AddInteraction(HeatGenieLamp.Singleton);
		}

		public void StartCooking(Sim actor)
		{
			mCookingAlarm = AddAlarmRepeating(1f, TimeUnit.Minutes, Cook, 1f, TimeUnit.Minutes, "Stove cooking alarm", AlarmType.AlwaysPersisted);
		}

		private void Cook()
		{
			IPartOfCookingProcess partOfCookingProcess = null;
			partOfCookingProcess = GetContainedObject(Slot.ContainmentSlot_3) as IPartOfCookingProcess;
			if (partOfCookingProcess != null && partOfCookingProcess.CookingProcess.CookedFor(ActorsUsingMe, StoveTuning.CookSpeedMultiplier) && partOfCookingProcess.CookingProcess.FoodState == FoodCookState.Cooked)
			{
				FoodDone(partOfCookingProcess);
			}
			partOfCookingProcess = GetContainedObject(Slot.ContainmentSlot_2) as IPartOfCookingProcess;
			if (partOfCookingProcess != null && partOfCookingProcess.CookingProcess.CookedFor(ActorsUsingMe, StoveTuning.CookSpeedMultiplier) && partOfCookingProcess.CookingProcess.FoodState == FoodCookState.Cooked)
			{
				FoodDone(partOfCookingProcess);
			}
		}

		public override List<InteractionObjectPair> GetAllInteractionsForActor(IActor s)
		{
			List<InteractionObjectPair> parentInteractions = base.GetAllInteractionsForActor(s);
			AddInteractionsForContainedObject(s, Slot.ContainmentSlot_3, ref parentInteractions);
			AddInteractionsForContainedObject(s, Slot.ContainmentSlot_2, ref parentInteractions);
			return parentInteractions;
		}

		public override bool HasAnyInteraction(IActor actor, ref InteractionInstanceParameters parameters)
		{
			bool flag = base.HasAnyInteraction(actor, ref parameters);
			if (!flag)
			{
				GameObject gameObject = GetContainedObject(Slot.ContainmentSlot_3) as GameObject;
				if (gameObject != null)
				{
					flag = gameObject.HasAnyInteraction(actor, ref parameters);
				}
				if (!flag)
				{
					gameObject = GetContainedObject(Slot.ContainmentSlot_2) as GameObject;
					if (gameObject != null)
					{
						return gameObject.HasAnyInteraction(actor, ref parameters);
					}
				}
			}
			return flag;
		}

		protected override void DoReset(ResetInformation resetInformation)
		{
			foreach (IGameObject containedObject in GetContainedObjectList<IGameObject>(GetContainmentSlots()))
			{
				containedObject.Destroy();
			}
			StopCooking();
			base.DoReset(resetInformation);
		}

		public override void OnReplace()
		{
			foreach (IGameObject containedObject in GetContainedObjectList<IGameObject>(GetContainmentSlots()))
			{
				containedObject.Destroy();
			}
			StopCooking();
			base.OnReplace();
		}

		public override void Dispose()
		{
			base.Dispose();
			StopCooking(true);
			if (mBurnerSound != null)
			{
				mBurnerSound.Stop();
				mBurnerSound.Dispose();
				mBurnerSound = null;
			}
			StopGasLeak();
		}

		public override void OnHandToolPickup(ePickupTypeHandTool pickupType)
		{
			CounterUtils.OnHandToolPickup(this, ref mCounterUtilsList);
		}

		public override void OnHandToolMovement()
		{
			CounterUtils.OnHandToolMovement(this, ref mCounterUtilsList);
		}

		public override void OnHandToolPlacement()
		{
			CounterUtils.OnHandToolPlacement(this, ref mCounterUtilsList);
		}

		public override void OnHandToolDeleted()
		{
			CounterUtils.OnHandToolDeleted(this, ref mCounterUtilsList);
		}

		public override void OnHandToolHidden()
		{
			CounterUtils.OnHandToolHidden(this, ref mCounterUtilsList);
		}

		public InteractionDefinition GetFixGasLeakDefinition()
		{
			return FixGasLeak.Singleton;
		}

		public void StartGasLeak()
		{
			mHasGasLeak = true;
			mGasLeakProgress = 0f;
			if (mGasLeakVFX == null)
			{
				mGasLeakVFX = VisualEffect.Create("ep2gasleak");
				mGasLeakVFX.ParentTo(this, Slot.FXJoint_0);
				mGasLeakVFX.Start();
			}
		}

		public void StopGasLeak()
		{
			if (mGasLeakVFX != null)
			{
				mGasLeakVFX.Stop();
				mGasLeakVFX.Dispose();
				mGasLeakVFX = null;
			}
			mHasGasLeak = false;
			mGasLeakProgress = 0f;
		}

		public static void EnterStateMachine(InteractionInstance ii, string enterState)
		{
			ii.AcquireStateMachine("Stove");
			ii.UseAutoParameter(TraitNames.Clumsy);
			ii.SetActorAndEnter("x", ii.InstanceActor, enterState);
			ii.SetActor("Stove", ii.Target);
		}

		public void StartOvenSmokeVFX()
		{
			if (mOvenSmokeVFX == null)
			{
				mOvenSmokeVFX = VisualEffect.Create("stoveSmokeLeakFx");
				mOvenSmokeVFX.ParentTo(this, Slot.FXJoint_6);
				mOvenSmokeVFX.Start();
			}
		}

		public void StopOvenSmokeVFX()
		{
			StopOvenSmokeVFX(false);
		}

		public void StopOvenSmokeVFX(bool bFromDtor)
		{
			if (mOvenSmokeVFX != null)
			{
				mOvenSmokeVFX.Stop(bFromDtor ? VisualEffect.TransitionType.HardTransition : VisualEffect.TransitionType.SoftTransition);
				mOvenSmokeVFX.Dispose();
				mOvenSmokeVFX = null;
			}
		}

		public void SetBurnerVFX(StateMachineClient smc)
		{
			if (mBurnerEffect == null)
			{
				mBurnerEffect = VisualEffect.Create(BurnerVFXName);
				mBurnerEffect.ParentTo(this, Slot.FXJoint_0);
			}
			smc.SetEffectActor("stoveBurner", mBurnerEffect);
		}

		public void StartBurnerVFX(StateMachineClient smc, IEvent evt)
		{
			if (mBurnerEffect != null)
			{
				mBurnerEffect.Start();
			}
		}

		public void StopBurnerVFX()
		{
			StopBurnerVFX(false);
		}

		public void StopBurnerVFX(bool bFromDtor)
		{
			if (mBurnerEffect != null)
			{
				mBurnerEffect.Stop(bFromDtor ? VisualEffect.TransitionType.HardTransition : VisualEffect.TransitionType.SoftTransition);
				mBurnerEffect.Dispose();
				mBurnerEffect = null;
			}
		}

		public void StartBurnerSound(StateMachineClient smc, IEvent evt)
		{
			if (mBurnerSound == null)
			{
				mBurnerSound = new ObjectSound(ObjectId, "stove_burner_lp");
			}
			mBurnerSound.Start(true);
		}

		public void StopBurnerSound(StateMachineClient smc, IEvent evt)
		{
			if (mBurnerSound != null)
			{
				mBurnerSound.Stop();
			}
		}

		private static bool TestUseStoveTop(IGameObject candidateStove, ref float score)
		{
			Stove stove = candidateStove as Stove;
			if (stove.InUse || stove.IsCookingSomething())
			{
				return false;
			}
			return true;
		}

		private static bool TestUseOven(IGameObject candidateStove, ref float score)
		{
			Stove stove = candidateStove as Stove;
			if (stove.InUse || stove.IsCookingSomething())
			{
				return false;
			}
			return true;
		}

		public bool IsCookingSomething()
		{
			if (GetContainedObject(Slot.ContainmentSlot_3) == null)
			{
				return GetContainedObject(Slot.ContainmentSlot_2) != null;
			}
			return true;
		}

		public static Stove GetToStoveToPutHeldObjectOnOrDrop(Sim actor)
		{
			return GetToStoveToPutHeldObjectOnOrInOrDrop(actor, Slot.ContainmentSlot_3, sStoveTopUseTestDelegate);
		}

		public static Stove GetToOvenToPutHeldObjectInOrDrop(Sim actor)
		{
			return GetToStoveToPutHeldObjectOnOrInOrDrop(actor, Slot.ContainmentSlot_2, sInOvenUseTestDelegate);
		}

		private static Stove GetToStoveToPutHeldObjectOnOrInOrDrop(Sim actor, Slot targetStoveSlot, GlobalFunctions.FindObjectValidityTest stoveTest)
		{
			List<Stove> list = new List<Stove>();
			bool flag = true;
			bool searchAllRooms = true;
			Stove stove = null;
			while (flag)
			{
				flag = false;
				stove = GlobalFunctions.GetClosestObject(actor, true, searchAllRooms, list, stoveTest);
				list.Add(stove);
				if (stove == null)
				{
					Food.PutHeldObjectDownOnCounterTableOrFloor(actor, SurfaceType.Normal);
					continue;
				}
				bool flag2 = stove.RouteAndCheckInUse(actor, targetStoveSlot, stoveTest);
				if (actor.HasExitReason() || !flag2)
				{
					if (!actor.OnlyHasExitReason(ExitReason.RouteFailed) && !actor.HasNoExitReason())
					{
						searchAllRooms = false;
					}
					actor.RemoveExitReason(ExitReason.RouteFailed);
					flag = true;
					continue;
				}
				CarrySystem.ExitAndKeepHolding(actor);
				return stove;
			}
			return null;
		}

		public bool RouteAndCheckInUse(Sim actor, Slot targetStoveSlot, GlobalFunctions.FindObjectValidityTest stoveTest)
		{
			bool flag = false;
			flag = ((targetStoveSlot != Slot.ContainmentSlot_3) ? actor.RouteToSlot(this, Slot.RoutingSlot_0) : actor.RouteToSlot(this, Slot.RoutingSlot_1));
			float score = 1f;
			if (flag)
			{
				return stoveTest(this, ref score);
			}
			return false;
		}

		public static bool DoneCookingWithStove_CreateContainerWithFood(Stove stove, Sim actor, IPartOfCookingProcess target, StateMachineClient smc)
		{
			return DoneCookingWithStove_CreateContainerWithFood(stove, actor, target, smc, false);
		}

		public static bool DoneCookingWithStove_CreateContainerWithFood(Stove stove, Sim actor, IPartOfCookingProcess target, StateMachineClient smc, bool bParentFood)
		{
			Food.FailureState failureState = Food.CheckForRandomFailure(actor, target);
			if (failureState != Food.FailureState.Fire)
			{
				bool flag = actor.HasTrait(TraitNames.NaturalCook) && actor.SkillManager.GetSkillLevel(SkillNames.Cooking) >= TraitTuning.NaturalCookTraitLevelToEnhanceFood && RandomUtil.RandomChance01(TraitTuning.NaturalCookTraitChanceToPlayEnhanceAnimation);
				smc.SetParameter("burned", failureState == Food.FailureState.Burnt);
				smc.SetParameter("isNaturalCook", flag);
				if (flag)
				{
					target.CookingProcess.NaturalCookEnhanced = true;
				}
				if (actor.HasTrait(TraitNames.BornToCook))
				{
					target.CookingProcess.BornToCookEnhanced = true;
				}
				ServingContainer servingContainer = target.CookingProcess.CreateFinishedFood(target, true);
				stove.StopCooking();
				if (target is BakingDish)
				{
					BakingDishVFXHelper bakingDishVFXHelper = new BakingDishVFXHelper(target as BakingDish);
					smc.AddOneShotScriptEventHandler(302u, bakingDishVFXHelper.Callback);
				}
				else if (target is Pot)
				{
					if (servingContainer is BowlLarge)
					{
						PlayFoodVFXHelper playFoodVFXHelper = new PlayFoodVFXHelper(target as Pot, Pot.kFXSlot, "stovePotToBowl" + target.CookingProcess.Recipe.NameForVFX);
						smc.AddOneShotScriptEventHandler(403u, playFoodVFXHelper.Callback);
					}
					else
					{
						PlayFoodVFXHelper playFoodVFXHelper2 = new PlayFoodVFXHelper(target as Pot, Pot.kFXSlot, "stovePotToPlate" + target.CookingProcess.Recipe.NameForVFX);
						smc.AddOneShotScriptEventHandler(402u, playFoodVFXHelper2.Callback);
					}
				}
				StopCookingHelper stopCookingHelper = new StopCookingHelper(stove, target);
				smc.AddOneShotScriptEventHandler(305u, stopCookingHelper.Callback);
				smc.AddOneShotScriptEventHandler(303u, stopCookingHelper.Callback);
				StartContainerVFXHelper startContainerVFXHelper = new StartContainerVFXHelper(servingContainer);
				smc.AddOneShotScriptEventHandler(301u, startContainerVFXHelper.Callback);
				if (!bParentFood)
				{
					FoodProp containedFood = servingContainer.GetContainedFood();
					if (containedFood != null)
					{
						containedFood.UnParent();
					}
					ShowFoodInContainerHelper showFoodInContainerHelper = new ShowFoodInContainerHelper(servingContainer, containedFood, target);
					smc.AddOneShotScriptEventHandler(109u, showFoodInContainerHelper.Callback);
					smc.AddOneShotScriptEventHandler(111u, showFoodInContainerHelper.Callback);
					if (target is FryingPan)
					{
						TransferToFryingPanHelper transferToFryingPanHelper = new TransferToFryingPanHelper(target as FryingPan, servingContainer, containedFood);
						smc.AddOneShotScriptEventHandler(101u, transferToFryingPanHelper.Callback);
					}
				}
				string text = "Plate";
				if (servingContainer.ActorName == "BowlLarge")
				{
					text = servingContainer.ActorName;
				}
				smc.SetActor(text, servingContainer);
				smc.RequestState("x", target.ActorName + " - Transfer To " + text);
				CarrySystem.EnterWhileHolding(actor, servingContainer);
				if (target.CookingProcess.Recipe.IsPetFood)
				{
					int numberPetFoodCreated = target.CookingProcess.Recipe.NumberPetFoodCreated;
					if (target.CookingProcess.Recipe.IsHarvestable)
					{
						servingContainer.CookingProcess.CompletedMakingARecipe(actor, stove);
						List<IGameObject> ingredientStack = null;
						Sims3.Gameplay.Skills.Gardening.AddHarvestablesToSimInventory(actor, target.CookingProcess.Recipe.HarvestableName, numberPetFoodCreated, ref ingredientStack);
						Quality quality = servingContainer.CookingProcess.Quality;
						foreach (IGameObject item in ingredientStack)
						{
							(item as Ingredient).SetQuality(quality);
						}
					}
					else
					{
						List<IGameObject> list = new List<IGameObject>();
						servingContainer.CookingProcess.CompletedMakingARecipe(actor, stove);
						servingContainer.AddSpoilageAlarm();
						for (int i = 0; i < numberPetFoodCreated; i++)
						{
							list.Add(servingContainer.Clone());
						}
						if (list.Count > 0)
						{
							actor.Inventory.TryToAddStack(list);
						}
					}
					actor.CarryStateMachine.SetParameter("model", "plasticBowl", ProductVersion.BaseGame);
					actor.CarryStateMachine.SetParameter("NamespaceMap0From", "plasticBowl");
					CarrySystem.AnimateIntoSimInventory(actor);
					servingContainer.Destroy();
				}
				else
				{
					servingContainer.PushFollowUpInteractionFinishedPreparation(actor, true, stove);
				}
				actor.CurrentInteraction.DestroyObject(target);
				return true;
			}
			return false;
		}

		public bool CommonMakeTest(Sim sim)
		{
			if (LotCurrent == null || LotCurrent.GetSharedFridgeInventory(sim) == null)
			{
				return false;
			}
			if (IsCookingSomething())
			{
				return false;
			}
			if (LotCurrent.GetObjects<Fridge>().Length == 0)
			{
				return false;
			}
			return true;
		}

		public virtual void SimStartedCooking(Sim sim, IPartOfCookingProcess cookingObj)
		{
			if (sim.HasTrait(TraitNames.AbsentMinded) && RandomUtil.RandomChance01(TraitTuning.AbsentMindedTraitSimChanceToIdleWhileCooking))
			{
				float time = RandomUtil.RandomFloatGaussianDistribution(TraitTuning.AbsentMindedTraitSimCookingIdleFrequencyStart, TraitTuning.AbsentMindedTraitSimCookingIdleFrequencyEnd);
				mAbsentMindedAlarm = sim.AddAlarm(time, TimeUnit.Minutes, sim.AbsentMindedCookingDelegate, "Absent-Minded Trait: Cooking", AlarmType.DeleteOnReset);
			}
			if (mCookingAlarm == AlarmHandle.kInvalidHandle && !cookingObj.CookingProcess.IsDoneCooking)
			{
				StartCooking(sim);
			}
			AddToUseList(sim);
		}

		public virtual void SimStoppedCooking(Sim sim)
		{
			sim.RemoveAlarm(mAbsentMindedAlarm);
			mAbsentMindedAlarm = AlarmHandle.kInvalidHandle;
			if (IsActorUsingMe(sim))
			{
				RemoveFromUseList(sim);
			}
		}

		public virtual void FoodDone(IPartOfCookingProcess cookingObject)
		{
		}

		public bool RouteToObjectForDusting(InteractionInstance ii)
		{
			return ii.InstanceActor.RouteToSlotAndCheckInUse(this, Slot.RoutingSlot_1);
		}
	}
}
