using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Resort;
using Sims3.Gameplay.Objects.Seating;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.Enums;

namespace Sims3.Gameplay.Objects.CookingObjects
{
	public class EatHeldFood : Interaction<Sim, IEdible>, IGroupTalk, IPushAsContinuationCanFail, IPetWatchableFoodInteraction
	{
		public class Definition : InteractionDefinition<Sim, IEdible, EatHeldFood>
		{
			protected override string GetInteractionName(Sim a, IEdible target, InteractionObjectPair interaction)
			{
				if (target != null)
				{
					if (target.IsDrinkable)
					{
						return LocalizeString("Drink", target.FoodName);
					}
					return LocalizeString("Eat", target.FoodName);
				}
				return string.Empty;
			}

			protected override bool Test(Sim a, IEdible target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}

			protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters parameters)
			{
				InteractionInstance interactionInstance = base.CreateInstance(ref parameters);
				if (interactionInstance.Target.Parent != interactionInstance.InstanceActor)
				{
					PosturePreconditionOptionsData posturePreconditionOptionsData = new PosturePreconditionOptionsData();
					foreach (PreconditionSet set in interactionInstance.PosturePreconditions.Sets)
					{
						PosturePreconditionSetData posturePreconditionSetData = new PosturePreconditionSetData(set.Commodity, set.Value);
						foreach (CommodityKind condition in set.Conditions)
						{
							if (condition != CommodityKind.ChairNotScootedIntoSurface)
							{
								posturePreconditionSetData.AddCheck(condition);
							}
						}
						posturePreconditionOptionsData.AddOption(posturePreconditionSetData);
					}
					interactionInstance.PosturePreconditions = new PreconditionOptions(posturePreconditionOptionsData);
				}
				if (interactionInstance.InteractionDefinition is EatResortFoodDefinition)
				{
					(interactionInstance as EatHeldFood).ShouldDestroyContainer = true;
				}
				return interactionInstance;
			}
		}

		public class EatResortFoodDefinition : Definition
		{
		}

		[Persistable]
		internal class ObjectHideHelper
		{
			private IGameObject mObject;

			private ObjectHideHelper()
			{
			}

			public ObjectHideHelper(IGameObject obj)
			{
				mObject = obj;
			}

			public void Callback(StateMachineClient sender, IEvent evt)
			{
				if (mObject != null)
				{
					mObject.SetHiddenFlags(HiddenFlags.Everything);
				}
			}
		}

		private const string sLocalizationKey = "Gameplay/Objects/CookingObjects/IEdible/EatHeldFood";

		private const string kSloppyVFXName = "foodSloppy";

		private const string kSloppySittingVFXName = "foodSloppySitting";

		private ObjectGuid mPropHandle = ObjectGuid.InvalidObjectGuid;

		private VisualEffect mSloppyFX;

		private float HungerGiven;

		private bool mIsSufficientlyFullForStuffed;

		private bool mHasFatDelta;

		private bool mbFoodAlreadySpoiled;

		public bool ShouldDestroyContainer;

		private PetWatchableFoodInteractionHelper mPetWatchSimEatingHelper = new PetWatchableFoodInteractionHelper(false);

		private bool mAllowsThrowScrap;

		[TunableComment("Range:  Hunger value gain.  Description:  Maximum amount of hunger gain from eating a real meal.")]
		[Tunable]
		private static float kHungerValueForMeal = 200f;

		[Tunable]
		[TunableComment("Range:  Hunger value.  Description:  Hunger gain value per bite from eating a real meal.  Usually 8 bites a meal.")]
		private static float kHungerValuePerBiteForMeal = 25f;

		[Tunable]
		[TunableComment("Range:  Hunger value gain.  Description:  Maximum amount of hunger gain from eating a snack.")]
		private static float kHungerValueForSnack = 100f;

		[Tunable]
		[TunableComment("Range:  Hunger value.  Description:  Hunger gain value per bite from eating a snack.  Usually 8 bites a snack.")]
		private static float kHungerValuePerBiteForSnack = 12.5f;

		[Tunable]
		[TunableComment("Range:  Hunger value gain.  Description:  Maximum amount of hunger gain from drinking juice from the bar.")]
		private static float kHungerValueForJuice = 20f;

		[TunableComment("Range:  Hunger value.  Description:  Hunger gain value per sip from drinking juice from the bar.  Usually 8 sips a drink.")]
		[Tunable]
		private static float kHungerValuePerSipForJuice = 2.5f;

		[Tunable]
		[TunableComment("Multiplier:  Hunger value.  Description:  This multiplier is applied to the hunger gain value whenever Frankenstein is eating.  This should be less than 1.0 as the goal is to make 'regular' food less satisfactory for Frankenstein.")]
		private static float kHungerValueMultiplierFrankenstein = 0.5f;

		[TunableComment("Range:  minutes. How long the sim will hang around grouptalking after eating food, if there is somebody to talk to")]
		[Tunable]
		private static float kNumMinutesToTalkToOthersAfterEating = 20f;

		[Tunable]
		[TunableComment("Percent chance of throwing up after receiving a bad drink from the bar.  Random 0-100, default 5")]
		private static int kChanceToThrowUpFromBarGlass = 5;

		public static readonly InteractionDefinition Singleton = new Definition();

		public static readonly InteractionDefinition EatResortFoodSingleton = new EatResortFoodDefinition();

		private DateAndTime mTimeWaitForOtherStarted;

		public bool Watchable
		{
			get
			{
				return mPetWatchSimEatingHelper.Watchable;
			}
		}

		public bool AllowsThrowScrap
		{
			get
			{
				return mAllowsThrowScrap;
			}
		}

		public bool IsCooking
		{
			get
			{
				return false;
			}
		}

		public int NumWatchingPets
		{
			get
			{
				return mPetWatchSimEatingHelper.NumWatchingPets;
			}
		}

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/Objects/CookingObjects/IEdible/EatHeldFood:" + name, parameters);
		}

		private EatingPosture GetPostureParam()
		{
			if (Actor.Posture.Satisfies(CommodityKind.Standing, Target))
			{
				return EatingPosture.standing;
			}
			if (Actor.Posture.Satisfies(CommodityKind.Sitting, Target))
			{
				SitData sitData = null;
				SittingPosture sittingPosture = Actor.Posture as SittingPosture;
				if (sittingPosture != null)
				{
					sitData = sittingPosture.Part.Target;
				}
				else
				{
					ISittable sittable = SittingHelpers.CastToSittable(Actor.Posture.Container as GameObject);
					if (sittable != null)
					{
						PartData partSimIsIn = sittable.PartComponent.GetPartSimIsIn(Actor);
						sitData = partSimIsIn as SitData;
					}
				}
				if (sitData != null)
				{
					switch (sitData.SitStyle)
					{
					case SitStyle.Dining:
						if (Target.Parent != Actor)
						{
							return EatingPosture.diningIn;
						}
						return EatingPosture.diningOut;
					case SitStyle.Living:
						if (Target is HotBeverageMachine.Cup)
						{
							return EatingPosture.living;
						}
						if (Target.Parent != Actor)
						{
							return EatingPosture.diningIn;
						}
						return EatingPosture.diningOut;
					case SitStyle.Stool:
						if (Target.Parent != Actor)
						{
							return EatingPosture.barstoolIn;
						}
						return EatingPosture.barstoolOut;
					}
				}
				return EatingPosture.diningOut;
			}
			return EatingPosture.standing;
		}

		private string GetUtensilMedatorName(string utensilName)
		{
			if (utensilName == "fork")
			{
				return "UtensilFork";
			}
			if (utensilName == "spoon")
			{
				return "UtensilSpoon";
			}
			return "Fork";
		}

		public override void PostureTransitionFailed(bool transitionExitResult)
		{
			if (Target.Parent == Actor)
			{
				if (Target.CanBeCleanedUp || Target is ICarryDestroyOnPutDown)
				{
					Actor.InteractionQueue.PushAsContinuation(CarrySystem.PutDownHeldObject.Singleton, Target, true);
					return;
				}
				Actor.LoopIdle();
				Simulator.Sleep(0u);
				CarrySystem.ExitCarry(Actor);
				(Target as GameObject).FadeOut(true, true);
			}
		}

		private bool InteractionTest(Sim actor, IEdible target)
		{
			if (target.IsEmpty)
			{
				return false;
			}
			if (actor.Posture.Satisfies(CommodityKind.Standing, target))
			{
				return target.Parent == actor;
			}
			if (actor.Posture.Satisfies(CommodityKind.Sitting, target))
			{
				if (target.Parent == actor)
				{
					return true;
				}
				if (target.Parent is IEatingSurface)
				{
					IEatingSurface eatingSurface = target.Parent as IEatingSurface;
					return eatingSurface.IsSimInFrontOfFood(actor, target);
				}
			}
			return false;
		}

		private void ParentFoodToContainer(StateMachineClient smc, IEvent evt)
		{
			if (Target != null && !Target.HasBeenDestroyed && Target.UtensilType == UtensilType.hand && Target.ThingToEat != null && !Target.ThingToEat.HasBeenDestroyed && Target.ThingToEat != Target)
			{
				Target.ThingToEat.ParentToSlot(Target, Slot.ContainmentSlot_0);
				ServingContainer servingContainer = Target as ServingContainer;
				FoodProp foodProp = Target.ThingToEat as FoodProp;
				if (foodProp != null && servingContainer != null && servingContainer.CookingProcess != null && servingContainer.CookingProcess.Recipe != null && !servingContainer.HasFoodLeft())
				{
					string empty = string.Empty;
					empty = ((servingContainer.CookingProcess.FoodState != FoodCookState.Burnt) ? servingContainer.CookingProcess.Recipe.ModelsAndMaterials.SingleServingEmpty : servingContainer.CookingProcess.Recipe.ModelsAndMaterials.SingleServingEmptyBurnt);
					foodProp.InitToModelAndMaterial(empty);
				}
			}
		}

		private void StartSloppyVFX(StateMachineClient smc, IEvent evt)
		{
			if (Target.Recipe != null)
			{
				if (Actor.Posture is Sim.StandingPosture)
				{
					mSloppyFX = VisualEffect.Create("foodSloppy" + Target.Recipe.NameForVFX);
				}
				else
				{
					mSloppyFX = VisualEffect.Create("foodSloppySitting" + Target.Recipe.NameForVFX);
				}
				mSloppyFX.ParentTo(Actor, Sim.FXJoints.LowerLip);
				mSloppyFX.Start();
			}
		}

		private void StopSloppyVFX(StateMachineClient smc, IEvent evt)
		{
			if (mSloppyFX != null)
			{
				mSloppyFX.Stop();
				mSloppyFX.Dispose();
				mSloppyFX = null;
			}
		}

		public override void Cleanup()
		{
			mPetWatchSimEatingHelper.Watchable = false;
			if (mPropHandle != ObjectGuid.InvalidObjectGuid)
			{
				Slots.DetachFromSlot(mPropHandle);
				Simulator.DestroyObject(mPropHandle);
			}
			ParentFoodToContainer(null, null);
			Food.PostEat(Actor, Target as GameObject, mIsSufficientlyFullForStuffed, HungerGiven > 0f, mHasFatDelta);
			RemoveMotiveDelta(CommodityKind.VampireThirst);
			base.Cleanup();
			if (ShouldDestroyContainer && !Actor.InteractionQueue.HasInteractionOfType(FinishEatingOutside.Singleton))
			{
				if (Target.Parent == Actor)
				{
					CarrySystem.ExitCarry(Actor);
				}
				DestroyObject(Target);
			}
		}

		private void TryPushCleanup()
		{
			if (!TryPushAsContinuation(Target.CleanUpInteraction))
			{
				TryPushAsContinuation(CarrySystem.PutDownHeldObject.Singleton);
			}
		}

		public override void Init(ref InteractionInstanceParameters parameters)
		{
			base.Init(ref parameters);
			mbFoodAlreadySpoiled = Target.Spoiled;
			ISingleServingContainer singleServingContainer = Target as ISingleServingContainer;
			if (singleServingContainer != null)
			{
				ShouldDestroyContainer = singleServingContainer.FromFoodTruck;
			}
		}

		protected override bool Run()
		{
			if (Actor.Posture != null && !Actor.Posture.Satisfies(CommodityKind.Sitting, null) && !(Target is PoisonedApple))
			{
				Actor.Wander(ServingContainerGroup.kMinDistanceToMoveAwayAfterGrabbingPlate, ServingContainerGroup.kMaxDistanceToMoveAwayAfterGrabbingPlate, true, RouteDistancePreference.NoPreference, true);
			}
			Target.BeforeEatingCallback(Actor);
			if (!InteractionTest(Actor, Target))
			{
				if (Target.Parent == Actor)
				{
					Actor.InteractionQueue.PushAsContinuation(CarrySystem.PutDownHeldObject.Singleton, Target, false, Actor.InheritedPriority(), true);
				}
				return false;
			}
			bool flag = true;
			if (Target.Parent == Actor)
			{
				flag = false;
			}
			if (Autonomous)
			{
				mPriority = new InteractionPriority(InteractionPriorityLevel.UserDirected);
			}
			StandardEntry(flag);
			ChairDining chairDining = Actor.Posture.Container as ChairDining;
			if (chairDining != null && chairDining.Parent != null && chairDining.ChairState == ChairDining.State.Angled && Target.Parent != Actor)
			{
				InteractionInstance interactionInstance = SitTransitionAngledToStraight.Singleton.CreateInstance(Actor.Posture.Container, Actor, GetPriority(), false, false);
				interactionInstance.RunInteraction();
			}
			Food.PreEat(Actor, Target as GameObject, ref mIsSufficientlyFullForStuffed, ref mHasFatDelta);
			mCurrentStateMachine = StateMachineClient.Acquire(Actor, "eat", AnimationPriority.kAPCarryRightPlus);
			SetActor("x", Actor);
			SetParameter("isWerewolf", chairDining != null && Actor.BuffManager.HasElement(BuffNames.Werewolf));
			SetActor("ServingContainer", Target);
			SetActor("thingToEat", Target.ThingToEat);
			Counter counter = Target.Parent as Counter;
			if (counter != null)
			{
				SetActor("Counter", counter);
				SetParameter("IKSuffix", counter.IkSuffix);
			}
			mCurrentStateMachine.EnterState("x", "Enter");
			if (Actor.Posture != null && Actor.Posture.Satisfies(CommodityKind.Sitting, Target))
			{
				SetActor("sitTemplate", Actor.Posture.Container);
				SittingPosture sittingPosture = Actor.Posture as SittingPosture;
				SetParameter("sitTemplateSuffix", sittingPosture.Part.Target.IKSuffix);
			}
			EatingPosture postureParam = GetPostureParam();
			SetParameter("eatPosture", postureParam);
			bool paramValue = false;
			if (Actor.SimDescription.FavoriteFood != FavoriteFoodType.None && Target.Recipe != null && Target.Recipe.Favorite == Actor.SimDescription.FavoriteFood)
			{
				paramValue = true;
			}
			SetParameter("isFavorite", paramValue);
			SetParameter("isSloppy", Actor.HasTrait(TraitNames.Slob));
			SetParameter("isSpoiled", Target.Spoiled);
			SetParameter("isIceCream", Target is SnackIceCream);
			NectarBottle.NectarGlass nectarGlass = Target as NectarBottle.NectarGlass;
			if (nectarGlass != null)
			{
				nectarGlass.SetParameters(Actor, this);
			}
			if (Target is FutureBar.FutureBarGlass && Target.Spoiled)
			{
				SetParameter("isServoJuice", true);
			}
			UtensilType utensilType = Target.UtensilType;
			if (Target.UtensilName == "fork" && (Actor.HasTrait(TraitNames.CultureChina) || GameUtils.GetCurrentWorld() == WorldName.China))
			{
				utensilType = UtensilType.chopsticks;
			}
			SetParameter("UtensilType", utensilType);
			if (Target.CountsAsFood && !Target.IsDrinkable)
			{
				switch (postureParam)
				{
				case EatingPosture.diningIn:
					if (utensilType == UtensilType.fork || utensilType == UtensilType.hand)
					{
						mAllowsThrowScrap = true;
					}
					break;
				case EatingPosture.diningOut:
					if (utensilType == UtensilType.fork)
					{
						mAllowsThrowScrap = true;
					}
					break;
				}
				mPetWatchSimEatingHelper.Watchable = true;
				mPetWatchSimEatingHelper.TriggerReactionBroadcaster(Actor);
			}
			mPropHandle = ObjectGuid.InvalidObjectGuid;
			if (utensilType != UtensilType.hand)
			{
				if (utensilType == UtensilType.chopsticks)
				{
					mPropHandle = GlobalFunctions.CreateProp("UtensilChopsticks", Vector3.OutOfWorld, 0, Vector3.UnitZ);
				}
				else
				{
					mPropHandle = GlobalFunctions.CreateProp(GetUtensilMedatorName(Target.UtensilName), Vector3.OutOfWorld, 0, Vector3.UnitZ);
				}
				if (mPropHandle != ObjectGuid.InvalidObjectGuid)
				{
					mCurrentStateMachine.SetPropActor("utensil", mPropHandle);
				}
			}
			ObjectHideHelper objectHideHelper = new ObjectHideHelper(Target);
			mCurrentStateMachine.AddOneShotScriptEventHandler(101u, objectHideHelper.Callback);
			mCurrentStateMachine.AddOneShotScriptEventHandler(105u, ParentFoodToContainer);
			mCurrentStateMachine.AddPersistentScriptEventHandler(501u, StartSloppyVFX);
			mCurrentStateMachine.AddPersistentScriptEventHandler(502u, StopSloppyVFX);
			if (postureParam == EatingPosture.living)
			{
				Seat.EnsureLivingChairPosture(Actor);
			}
			AnimateSim(Target.EatLoopStateName);
			SetParameter("wasInterrupted", true);
			AddMotiveArrow(CommodityKind.Hunger, true);
			BeginCommodityUpdates();
			if (Target.IsVampireFood)
			{
				AddMotiveDelta(CommodityKind.VampireThirst, SnackVampireJuice.kThirstPerHour);
			}
			ReactionBroadcaster reactionBroadcaster = null;
			if (Target.Recipe != null && Target.Recipe.Key == "BrainFreeze")
			{
				AddMotiveDelta(CommodityKind.BeAZombie, BuffZombieFreeze.kZombieCommodityChangeRate);
				reactionBroadcaster = new ReactionBroadcaster(Actor, BuffZombieFreeze.kBrainFreezeCreepedOutBroadcasterParams, OnEnterCreepedOut);
			}
			Actor.RegisterGroupTalk();
			OccultImaginaryFriend.GrantMilestoneBuff(Actor, BuffNames.ImaginaryFriendAteFood, Origin.FromImaginaryFriendFirstTime, false, true, false);
			bool flag2 = DoLoop(ExitReason.Default, LoopCallback, mCurrentStateMachine);
			HotBeverageMachine.Cup cup = Target.ThingToEat as HotBeverageMachine.Cup;
			if (flag2 && GameUtils.IsInstalled(ProductVersion.EP9) && cup != null && cup.IsEnergyDrink)
			{
				Actor.BuffManager.AddElement(BuffNames.LiquidEnergy, Origin.FromEnergyDrink);
			}
			Actor.UnregisterGroupTalk();
			EndCommodityUpdates(flag2);
			RemoveMotiveDelta(CommodityKind.VampireThirst);
			RemoveMotiveDelta(CommodityKind.BeAZombie);
			Herb.HerbData herbData = default(Herb.HerbData);
			if (Target.GetAddedHerb(ref herbData))
			{
				Herb.ApplyHerbEffects(Actor, Herb.IngestionType.EatWithFood, herbData);
			}
			if (reactionBroadcaster != null)
			{
				reactionBroadcaster.EndBroadcast();
				reactionBroadcaster.Dispose();
				reactionBroadcaster = null;
			}
			bool paramValue2 = !Actor.HasExitReason(ExitReason.Finished);
			SetParameter("wasInterrupted", paramValue2);
			mCurrentStateMachine.RemoveEventHandler(StartSloppyVFX);
			mCurrentStateMachine.RemoveEventHandler(StopSloppyVFX);
			AnimateSim("Exit");
			mPetWatchSimEatingHelper.Watchable = false;
			if (mPropHandle != ObjectGuid.InvalidObjectGuid)
			{
				Simulator.DestroyObject(mPropHandle);
			}
			if (Actor.HasExitReason())
			{
				Actor.RemoveExitReason(ExitReason.MoodFailure);
				if (Actor.OnlyHasExitReason(ExitReason.Finished))
				{
					Target.FinishedEatingCallback(Actor);
					if (Autonomous && Actor.Posture.Container != null && Actor.Posture.Container.Parent != null)
					{
						IEatingSurface eatingSurface = Actor.Posture.Container.Parent as IEatingSurface;
						if (eatingSurface != null && eatingSurface.AllowWaitForOthers && (eatingSurface.NumOtherSimsAtSurface(Actor) > 0 || ((GameObject)eatingSurface).ReferenceList.Count > 0))
						{
							Actor.LoopIdle();
							Actor.RegisterGroupTalk();
							mTimeWaitForOtherStarted = SimClock.CurrentTime();
							Actor.RemoveExitReason(ExitReason.Finished);
							Actor.TryGroupTalk();
							DoLoop(ExitReason.Default, WaitForOthersLoopCallback, null, 5f);
							Actor.UnregisterGroupTalk();
						}
					}
					if (Target.CanBeCleanedUp && !ShouldDestroyContainer)
					{
						float chance = Food.CleanupChance;
						if (Actor.HasTrait(TraitNames.Slob) || (Target.Recipe != null && Actor.SimDescription.IsGhost && Target.Recipe.Key == "Ambrosia") || (Actor.LotCurrent.IsCommunityLot && Target is IPaperContainer))
						{
							chance = 0f;
						}
						else if (Actor.HasTrait(TraitNames.Neat))
						{
							chance = 100f;
						}
						if (RandomUtil.RandomChance(chance))
						{
							TryPushCleanup();
						}
						else if (Target.Parent == Actor)
						{
							Actor.InteractionQueue.PushAsContinuation(CarrySystem.PutDownHeldObject.Singleton, Target, false, new InteractionPriority(InteractionPriorityLevel.UserDirected), true);
						}
					}
					ISingleServingContainer singleServingContainer = Target as ISingleServingContainer;
					if (singleServingContainer != null && singleServingContainer.FromResortBuffetTable && !Actor.BuffManager.HasElement(BuffNames.Stuffed) && Actor.Motives.GetMotiveValue(CommodityKind.Hunger) <= (float)ResortBuffetTable.kHungerToStopFeeding)
					{
						ResortBuffetTable.ConsumeMoreFood(Actor);
					}
				}
				else
				{
					ServingContainer servingContainer = Target as ServingContainer;
					if (Actor.HasTrait(TraitNames.Vegetarian) && servingContainer != null)
					{
						TraitFunctions.VegetarianTraitEatingMeatCallback(Actor, servingContainer.CookingProcess.StartedByVegetarian, servingContainer.CookingProcess.Recipe);
					}
					else if (Target.Parent == Actor && !ShouldDestroyContainer)
					{
						Actor.InteractionQueue.PushAsContinuation(CarrySystem.PutDownHeldObject.Singleton, Target, false, new InteractionPriority(InteractionPriorityLevel.UserDirected), true);
					}
				}
			}
			Food.PostEat(Actor, Target as GameObject, mIsSufficientlyFullForStuffed, HungerGiven > 0f, mHasFatDelta);
			if (Target.Recipe != null && !Target.Recipe.IsSnack)
			{
				Target.Recipe.LearnFromEating(Actor);
			}
			bool flag3 = false;
			Bar.Glass glass = Target as Bar.Glass;
			if (glass != null)
			{
				flag3 = glass.Spoiled;
			}
			if (Actor.SimDescription.IsBonehilda && Target is IGlass)
			{
				PuddleManager.AddPuddle(Actor.Position);
			}
			if (nectarGlass != null)
			{
				nectarGlass.DoPostDrink(Actor, GetPriority().Level == InteractionPriorityLevel.Autonomous);
			}
			else if (Target is Bar.Glass && !flag3)
			{
				Actor.BuffManager.AddElement(BuffNames.SugarRush, Origin.FromJuice);
			}
			if (Target is Bar.Glass)
			{
				Actor.BuffManager.RemoveElement(BuffNames.TooSpicy);
				if (Actor.BuffManager.HasElement(BuffNames.Spicy))
				{
					float value = Actor.Motives.GetValue(CommodityKind.Hunger);
					if (value == Actor.Motives.GetMax(CommodityKind.Hunger))
					{
						Actor.BuffManager.RemoveElement(BuffNames.Spicy);
					}
				}
			}
			if (!Target.CanBeCleanedUp)
			{
				CarrySystem.ExitCarry(Actor);
				flag = false;
				DestroyObject(Target);
			}
			if (flag3 && RandomUtil.RandomChance(kChanceToThrowUpFromBarGlass))
			{
				Actor.PlayReaction(ReactionTypes.ThrowUp, new InteractionPriority(InteractionPriorityLevel.High), null, ReactionSpeed.AfterInteraction);
			}
			if ((Actor.LotCurrent.IsCommunityLot && Target is IPaperContainer) || ShouldDestroyContainer)
			{
				Actor.InteractionQueue.PushAsContinuation(FinishEatingOutside.Singleton, Target, true);
			}
			Actor.BuffManager.RemoveElement(BuffNames.MintyBreath);
			StandardExit(flag, flag);
			return flag2;
		}

		private void LoopCallback(StateMachineClient smc, LoopData ld)
		{
			if (!mbFoodAlreadySpoiled && Target.Spoiled && !Actor.HasTrait(TraitNames.Slob))
			{
				Actor.AddExitReason(ExitReason.CanceledByScript);
				Actor.InteractionQueue.PushAsContinuation(CarrySystem.PutDownHeldObject.Singleton, Target, false, Actor.InheritedPriority(), true);
				Actor.PlayReaction(ReactionTypes.Retch, ReactionSpeed.AfterInteraction);
				return;
			}
			if (Actor.ShouldDoGroupTalk())
			{
				Actor.DoGroupTalk(PauseSim, UnpauseSim, true);
			}
			Target.DecrementFoodUnits();
			bool flag = false;
			if (Target.Recipe != null && Target.Recipe.IsSnack)
			{
				flag = true;
			}
			if (Target.CountsAsFood)
			{
				if (mAllowsThrowScrap)
				{
					ThrowScrapAnimationIfNecessary();
				}
				float num = 0f;
				bool flag2 = false;
				if (Target.IsDrinkable && HungerGiven <= kHungerValueForJuice)
				{
					num = Math.Min(kHungerValuePerSipForJuice, kHungerValueForJuice - HungerGiven);
					flag2 = true;
				}
				else if (flag && HungerGiven <= kHungerValueForSnack)
				{
					num = Math.Min(kHungerValuePerBiteForSnack, kHungerValueForSnack - HungerGiven);
					flag2 = true;
				}
				else if (HungerGiven <= kHungerValueForMeal)
				{
					num = Math.Min(kHungerValuePerBiteForMeal, kHungerValueForMeal - HungerGiven);
					flag2 = true;
				}
				if (flag2)
				{
					SimDescription simDescription = Actor.SimDescription;
					if (simDescription.IsFrankenstein)
					{
						num *= kHungerValueMultiplierFrankenstein;
					}
					if (simDescription.IsMermaid)
					{
						num *= OccultMermaid.kHungerValueMultiplier;
					}
					Actor.Motives.ChangeValue(CommodityKind.Hunger, num);
					HungerGiven += num;
				}
			}
			Bar.Glass glass = Target as Bar.Glass;
			if (Target.IsEmpty || (glass != null && glass.Spoiled))
			{
				Actor.AddExitReason(ExitReason.Finished);
			}
		}

		private void WaitForOthersLoopCallback(StateMachineClient smc, LoopData ld)
		{
			if (Actor.Posture.Container != null && Actor.Posture.Container.Parent != null)
			{
				IEatingSurface eatingSurface = Actor.Posture.Container.Parent as IEatingSurface;
				GameObject gameObject = eatingSurface as GameObject;
				if (eatingSurface.NumOtherSimsAtSurface(Actor) == 0 && gameObject.ReferenceList.Count == 0)
				{
					Actor.AddExitReason(ExitReason.Finished);
					return;
				}
			}
			if (SimClock.ElapsedTime(TimeUnit.Minutes, mTimeWaitForOtherStarted) > kNumMinutesToTalkToOthersAfterEating)
			{
				Actor.AddExitReason(ExitReason.Finished);
			}
			else
			{
				Actor.TryGroupTalk();
			}
		}

		private void PauseSim(bool isSpeaking)
		{
			if (isSpeaking)
			{
				AnimateSim("Pause");
			}
		}

		private void UnpauseSim(bool isSpeaking)
		{
			if (isSpeaking)
			{
				mCurrentStateMachine.Return("x");
			}
		}

		private void OnEnterCreepedOut(Sim s, ReactionBroadcaster broadcaster)
		{
			if (Actor != null && RandomUtil.RandomChance(BuffZombieFreeze.kBrainFreezeCreepedOutChance))
			{
				BuffCreepedOut.BuffInstanceCreepedOut buffInstanceCreepedOut = s.BuffManager.GetElement(BuffNames.CreepedOut) as BuffCreepedOut.BuffInstanceCreepedOut;
				if (buffInstanceCreepedOut == null)
				{
					s.BuffManager.AddElementPaused(BuffNames.CreepedOut, Origin.FromSocialization);
					buffInstanceCreepedOut = s.BuffManager.GetElement(BuffNames.CreepedOut) as BuffCreepedOut.BuffInstanceCreepedOut;
				}
				if (buffInstanceCreepedOut != null)
				{
					buffInstanceCreepedOut.mCreepySim = Actor.SimDescription;
					s.BuffManager.UnpauseBuff(BuffNames.CreepedOut);
				}
			}
		}

		public void RegisterPetWatching(Sim pet)
		{
			mPetWatchSimEatingHelper.RegisterPetWatching(pet);
		}

		public void UnregisterPetWatching(Sim pet)
		{
			mPetWatchSimEatingHelper.UnregisterPetWatching(pet);
		}

		public void RegisterUserDirectedThrowScrap(Sim pet)
		{
			mPetWatchSimEatingHelper.RegisterUserDirectedThrowScrap(pet);
		}

		private void GenerateFoodScrapsCallBack(StateMachineClient smc, IEvent evt)
		{
			mPetWatchSimEatingHelper.GenerateFoodScrapsCallBack(Actor);
		}

		private void ThrowScrapAnimationIfNecessary()
		{
			if (mPetWatchSimEatingHelper.ShouldThrowScrap(Actor))
			{
				AddOneShotScriptEventHandler(301u, GenerateFoodScrapsCallBack);
				AnimateSim("ThrowScrap");
				mPetWatchSimEatingHelper.HasUserDirectedThrow = false;
			}
		}

		public List<Sim> GetWatchingPets()
		{
			return mPetWatchSimEatingHelper.GetWatchingPets();
		}
	}
}
