using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CelebritySystem;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Miscellaneous.Shopping;
using Sims3.Gameplay.Roles;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.RouteDestinations;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.Register;

public abstract class ShoppingRegister : GameObject, IRoleGiver, IShoppingRegister, ICounterSurfaceAppliance, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
{
	protected sealed class Browse : Interaction<Sim, ShoppingRegister>
	{
		private sealed class Definition : InteractionDefinition<Sim, ShoppingRegister, Browse>
		{
			[CompilerGenerated]
			private static GreyedOutTooltipCallback <>9__CachedAnonymousMethodDelegate1;

			protected override bool Test(Sim a, ShoppingRegister target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (!target.InteractionTestAvailability())
				{
					greyedOutTooltipCallback = () => LocalizeString("Closed");
					return false;
				}
				return true;
			}
		}

		[Tunable]
		[TunableComment("Range: int 1-x. Description: how long after sim plays look at before exiting browse interaction")]
		private static int kMaxBrowseMaxTimeInMinutes = 10;

		[TunableComment("Range:  float  Description:  Radius sim will route to object")]
		[Tunable]
		private static float kRouteRadius = 1.5f;

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			bool flag = false;
			StandardEntry();
			BeginCommodityUpdates();
			if (base.Autonomous)
			{
				List<GameObject> list = Target.LotCurrent.ObjectsToLookAtInRoom(Target.RoomId, includeSims: false);
				GameObject gameObject = null;
				gameObject = ((list != null && list.Count != 0) ? RandomUtil.GetRandomObjectFromList(list) : Target);
				if (Actor.RouteToObjectRadius(gameObject, kRouteRadius))
				{
					Actor.PlaySoloAnimation("a_trait_view_soso_x", yield: true);
					flag = DoTimedLoop(kMaxBrowseMaxTimeInMinutes);
				}
			}
			else
			{
				string message = LocalizeString(Target.BrowseTextKey);
				Actor.ShowTNSIfSelectable(message, StyledNotification.NotificationStyle.kGameMessagePositive, Target.ObjectId, ObjectGuid.InvalidObjectGuid);
				flag = true;
			}
			EndCommodityUpdates(flag);
			StandardExit();
			return flag;
		}
	}

	protected sealed class Buy : Interaction<Sim, ShoppingRegister>
	{
		private sealed class Definition : InteractionDefinition<Sim, ShoppingRegister, Buy>
		{
			protected override bool Test(Sim a, ShoppingRegister target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return target.InteractionTestAvailability();
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Sim simInRole = Target.CurrentRole.SimInRole;
			InteractionInstance instance = BuyItemsWithRegister.BuyItemsSingleton.CreateInstance(simInRole, Actor, Actor.InheritedPriority(), base.Autonomous, base.CancellableByPlayer);
			Actor.InteractionQueue.PushAsContinuation(instance, mustRun: true);
			return true;
		}
	}

	protected sealed class Buy_Comics : Interaction<Sim, HobbyShopRegister>
	{
		private sealed class Definition : InteractionDefinition<Sim, HobbyShopRegister, Buy_Comics>
		{
			protected override bool Test(Sim a, HobbyShopRegister target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return target.InteractionTestAvailability();
			}

			protected override string GetInteractionName(Sim actor, HobbyShopRegister target, InteractionObjectPair iop)
			{
				return LocalizeString(actor.IsFemale, "BuyComics");
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Sim simInRole = Target.CurrentRole.SimInRole;
			InteractionInstance instance = BuyItemsWithRegister.BuyItemsSingleton.CreateInstance(simInRole, Actor, Actor.InheritedPriority(), base.Autonomous, base.CancellableByPlayer);
			Actor.InteractionQueue.PushAsContinuation(instance, mustRun: true);
			return true;
		}
	}

	protected sealed class Buy_Tutoring : Interaction<Sim, HobbyShopRegister>
	{
		private sealed class Definition : InteractionDefinition<Sim, HobbyShopRegister, Buy_Tutoring>
		{
			protected override bool Test(Sim a, HobbyShopRegister target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return target.InteractionTestAvailability();
			}

			protected override string GetInteractionName(Sim actor, HobbyShopRegister target, InteractionObjectPair iop)
			{
				return LocalizeString(actor.IsFemale, "BuyTutoring");
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			float radius = RandomUtil.GetFloat(1f, 4f);
			if (!Actor.RouteToObjectRadius(Target, radius))
			{
				return false;
			}
			InteractionInstance instance = Sim.Tutoring.SingletonA.CreateInstance(Target.CurrentRole.SimInRole, Actor, new InteractionPriority(InteractionPriorityLevel.UserDirected), isAutonomous: false, cancellableByPlayer: true);
			Actor.InteractionQueue.PushAsContinuation(instance, mustRun: true);
			return true;
		}
	}

	protected class Buy_Food : Interaction<Sim, ShoppingRegister>
	{
		private sealed class Definition : InteractionDefinition<Sim, ShoppingRegister, Buy_Food>
		{
			protected override bool Test(Sim a, ShoppingRegister target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return target.InteractionTestAvailability();
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			StandardEntry();
			BeginCommodityUpdates();
			Sim simInRole = Target.CurrentRole.SimInRole;
			InteractionInstance instance = BuyFoodWithRegister.BuyFoodSingleton.CreateInstance(simInRole, Actor, Actor.InheritedPriority(), base.Autonomous, base.CancellableByPlayer);
			Actor.InteractionQueue.PushAsContinuation(instance, mustRun: true);
			EndCommodityUpdates(succeeded: true);
			StandardExit();
			return true;
		}
	}

	public abstract class BuyWithRegister : SocialInteraction
	{
		public class DefinitionBase<T> : InteractionDefinition<Sim, Sim, T> where T : BuyWithRegister, new()
		{
			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return TestIfSocialValid(a, target);
			}
		}

		protected ShoppingRegister mRegister;

		public bool IsMaster = true;

		[Tunable]
		[TunableComment("Range:  0 - 100  Description:  Min Route Distance")]
		private static float kMinDistance = 0.7f;

		[TunableComment("Range:  0 - 100  Description:  Max Route Distance")]
		[Tunable]
		private static float kMaxDistance = 1f;

		[Tunable]
		[TunableComment("The arc/cone's angle for finding a suitable spot for a sim that will stand to buy items. Units: Radians. Valid range [0, Pi]. Initial GPE Default: (Pi)/6 (30 degreees.")]
		private static float kConeAngle = (float)Math.PI / 6f;

		private bool RouteActorToTargetLot()
		{
			InteractionDefinition interactionDefinition = (Target.LotCurrent.IsCommunityLot ? VisitCommunityLot.Singleton : GoToLot.Singleton);
			InteractionInstance interactionInstance = interactionDefinition.CreateInstance(Target.LotCurrent, Actor, GetPriority(), base.Autonomous, cancellableByPlayer: true);
			return interactionInstance.RunInteraction();
		}

		protected override bool Run()
		{
			if (IsMaster && Actor.LotCurrent != Target.LotCurrent && !RouteActorToTargetLot())
			{
				return false;
			}
			if (!SafeToSync())
			{
				return false;
			}
			if (IsMaster)
			{
				if (!TryGetRegister(Target))
				{
					return false;
				}
				BuyWithRegister buyWithRegister = base.InteractionDefinition.CreateInstance(Actor, Target, new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior), isAutonomous: false, base.CancellableByPlayer) as BuyWithRegister;
				buyWithRegister.IsMaster = false;
				buyWithRegister.LinkedInteractionInstance = this;
				Target.InteractionQueue.AddNext(buyWithRegister);
				if (!RouteCustomerToRegister())
				{
					return false;
				}
				Actor.SynchronizationLevel = Sim.SyncLevel.Started;
				Actor.SynchronizationTarget = Target;
				Actor.SynchronizationRole = Sim.SyncRole.Initiator;
				if (!StartSync(IsMaster))
				{
					return false;
				}
				if (!Actor.WaitForSynchronizationLevelWithSim(Target, Sim.SyncLevel.Routed, 30f))
				{
					return false;
				}
			}
			else
			{
				if (!StartSync(IsMaster))
				{
					return false;
				}
				if (!TryGetRegister(Actor))
				{
					return false;
				}
			}
			StandardEntry();
			BeginCommodityUpdates();
			bool flag = true;
			if (IsMaster)
			{
				EnterStateMachine("social_askFor", "Enter", "x", "y");
				mCurrentStateMachine.RequestState(yield: false, "x", "AskFor");
				mCurrentStateMachine.RequestState(yield: true, "y", "AskFor");
				mCurrentStateMachine.RequestState(yield: false, "x", "Neutral");
				mCurrentStateMachine.RequestState(yield: true, "y", "Neutral");
				PostAnimation();
			}
			else if (!RouteMerchantToRegister())
			{
				Actor.AddExitReason(ExitReason.RouteFailed);
				flag = false;
			}
			else
			{
				Actor.SynchronizationLevel = Sim.SyncLevel.Routed;
				DoLoop(ExitReason.Default);
			}
			FinishLinkedInteraction(IsMaster);
			WaitForSyncComplete();
			EndCommodityUpdates(flag);
			StandardExit();
			return flag;
		}

		protected virtual bool TryGetRegister(Sim tender)
		{
			Role assignedRole = tender.SimDescription.AssignedRole;
			if (assignedRole == null && assignedRole.RoleGivingObject == null)
			{
				return false;
			}
			mRegister = assignedRole.RoleGivingObject as ShoppingRegister;
			return true;
		}

		public abstract void PostAnimation();

		protected virtual bool RouteCustomerToRegister()
		{
			RadialRangeDestination radialRangeDestination = new RadialRangeDestination();
			radialRangeDestination.mTargetObject = mRegister;
			radialRangeDestination.mCenterPoint = mRegister.Position;
			radialRangeDestination.mConeVector = -mRegister.ForwardVector;
			radialRangeDestination.mfConeAngle = kConeAngle;
			radialRangeDestination.mfMinRadius = kMinDistance;
			radialRangeDestination.mfMaxRadius = kMaxDistance;
			radialRangeDestination.mFacingPreference = RouteOrientationPreference.TowardsObject;
			radialRangeDestination.ScoreFunctionWeights[6] = 1f;
			Route route = Actor.CreateRoute();
			route.AddDestination(radialRangeDestination);
			route.SetValidRooms(mRegister.LotCurrent.LotId, new int[1] { mRegister.RoomId });
			route.SetOption(Route.RouteOption.DoLineOfSightCheckUserOverride, value: true);
			route.Plan();
			return Actor.DoRoute(route);
		}

		protected virtual bool RouteMerchantToRegister()
		{
			return ((Counter)mRegister.Parent).RouteToObjectOnSurface(Actor, mRegister);
		}
	}

	public class BuyTutoringWithRegister : BuyWithRegister
	{
		public class BuyTutoringDefinition : DefinitionBase<BuyTutoringWithRegister>
		{
		}

		public static readonly BuyTutoringDefinition BuyTutoringSingleton = new BuyTutoringDefinition();

		public override void PostAnimation()
		{
		}
	}

	public class BuyComicsWithRegister : BuyWithRegister
	{
		public class BuyComicsDefinition : DefinitionBase<BuyComicsWithRegister>
		{
		}

		public static readonly BuyComicsDefinition BuyComicsSingleton = new BuyComicsDefinition();

		public override void PostAnimation()
		{
			mRegister.ShowShoppingDialog(Actor);
		}
	}

	public class BuyItemsWithRegister : BuyWithRegister
	{
		public class BuyItemsDefinition : DefinitionBase<BuyItemsWithRegister>
		{
		}

		public static readonly BuyItemsDefinition BuyItemsSingleton = new BuyItemsDefinition();

		public override void PostAnimation()
		{
			mRegister.ShowShoppingDialog(Actor);
		}
	}

	public class BuyFoodWithRegister : BuyWithRegister
	{
		public class BuyFoodDefinition : DefinitionBase<BuyFoodWithRegister>
		{
		}

		public static readonly BuyFoodDefinition BuyFoodSingleton = new BuyFoodDefinition();

		public override void PostAnimation()
		{
			mRegister.BuyAndEatFood(Actor, base.Autonomous);
		}
	}

	protected sealed class RouteNearRegister : Interaction<Sim, ShoppingRegister>
	{
		private sealed class Definition : InteractionDefinition<Sim, ShoppingRegister, RouteNearRegister>
		{
			protected override bool Test(Sim a, ShoppingRegister target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.SimDescription.HasActiveRole)
				{
					return a.SimDescription.AssignedRole.Type == Role.RoleType.SpecialMerchant;
				}
				return false;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		[Tunable]
		[TunableComment("Description:  Minimum routing distance")]
		private static float kMinimumRouteDistance = 1f;

		[Tunable]
		[TunableComment("Description:  Maximum routing distance")]
		private static float kMaximumRouteDistance = 4f;

		protected override bool Run()
		{
			float radius = RandomUtil.GetFloat(kMinimumRouteDistance, kMaximumRouteDistance);
			return Actor.RouteToObjectRadius(Target, radius);
		}
	}

	protected sealed class TendRegister : Interaction<Sim, ShoppingRegister>
	{
		private sealed class Definition : InteractionDefinition<Sim, ShoppingRegister, TendRegister>
		{
			protected override bool Test(Sim a, ShoppingRegister target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.SimDescription.HasActiveRole)
				{
					return a.SimDescription.AssignedRole.RoleGivingObject == target;
				}
				return false;
			}
		}

		private float mTimeToExitBehindTend;

		private bool mbInStateMachine;

		public static readonly InteractionDefinition Singleton = new Definition();

		[TunableComment("Description:  Maximum distance the sim will go away from the register when tending it")]
		[Tunable]
		private static float kMaxDistance = 7f;

		[TunableComment("Description:  When the sim Routes back to the register they won't get any closer than this")]
		[Tunable]
		private static float kMinRadiusDistance = 0.5f;

		[TunableComment("Description:  When the sim Routes back to the register they will route at least this close")]
		[Tunable]
		private static float kMaxRadiusDistance = 3f;

		[Tunable]
		[TunableComment("Description:  When the sim wanders they will walk at least this far")]
		private static float kMinWanderDistance = 2f;

		[Tunable]
		[TunableComment("Description:  Maximum distance the sim will walk when they wander")]
		private static float kMaxWanderDistance = 5f;

		[Tunable]
		[TunableComment("Description:  Chance sim will wander after an animation loop")]
		private static float kWanderChance = 10f;

		[TunableComment("Range:  0 - 100  Description:  Chance sim will look at a nearby sim, or if none turn")]
		[Tunable]
		private static float kLookAtSimChance = 40f;

		[TunableComment("Description:  A sim needs to be this close in order to consider facing them")]
		[Tunable]
		private static float kMaxTurnToDistance = 6f;

		[Tunable]
		[TunableComment("Range: 1-100 Description:  This is the chance sim will stand behind register")]
		private static int kChanceToStandBehindRegister = 40;

		[Tunable]
		[TunableComment("Range:  1-x  Description:  Time in Sim minutes sim will stand behind counter playing randomd idle loop")]
		private static int kSimMinBehindRegister = 15;

		protected override bool Run()
		{
			StandardEntry();
			EnterStateMachine("tendregister", "Enter", "x");
			BeginCommodityUpdates();
			AnimateSim("TendLoop");
			mbInStateMachine = true;
			bool flag = DoLoop(ExitReason.Default, LoopCallback, null);
			EndCommodityUpdates(flag);
			if (mbInStateMachine)
			{
				AnimateSim("Exit");
			}
			StandardExit();
			return flag;
		}

		private void LoopCallback(StateMachineClient smc, LoopData ld)
		{
			if (!Actor.SimDescription.HasActiveRole)
			{
				Actor.AddExitReason(ExitReason.Finished);
			}
			else
			{
				if (!(mTimeToExitBehindTend < ld.mLifeTime))
				{
					return;
				}
				if (RandomUtil.RandomChance(kChanceToStandBehindRegister))
				{
					if (mbInStateMachine)
					{
						AnimateSim("Exit");
						mbInStateMachine = false;
					}
					if (((Counter)Target.Parent).RouteToObjectOnSurface(Actor, Target))
					{
						Actor.LoopIdle();
						mTimeToExitBehindTend = ld.mLifeTime + (float)kSimMinBehindRegister;
					}
					return;
				}
				if (!mbInStateMachine)
				{
					Actor.Wander(kMinWanderDistance, kMaxWanderDistance, limitOutdoors: false, RouteDistancePreference.NoPreference, doRoutFail: false);
					EnterStateMachine("tendregister", "Enter", "x");
					AnimateSim("TendLoop");
					mbInStateMachine = true;
					return;
				}
				float num = RandomUtil.GetFloat(100f);
				if (Actor.GetDistanceToObject(Target) > kMaxDistance)
				{
					float radius = RandomUtil.GetFloat(kMinRadiusDistance, kMaxRadiusDistance);
					Actor.RouteToObjectRadius(Target, radius);
				}
				else if ((num -= kWanderChance) < 0f)
				{
					Actor.Wander(kMinWanderDistance, kMaxWanderDistance, limitOutdoors: false, RouteDistancePreference.NoPreference, doRoutFail: false);
				}
				else if ((num -= kLookAtSimChance) < 0f)
				{
					AnimateSim("HaltToTurn");
					List<Sim> list = new List<Sim>(Queries.GetObjects<Sim>(Actor.Position, kMaxTurnToDistance));
					list.Remove(Actor);
					if (list.Count > 0)
					{
						Sim randomObjectFromList = RandomUtil.GetRandomObjectFromList(list);
						Actor.RouteTurnToFace(randomObjectFromList.Position);
						return;
					}
					float num2 = (float)Math.PI / 2f;
					float y = RandomUtil.GetFloat(0f - num2, num2);
					Vector3 vector = Quaternion.MakeFromEulerAngles(0f, y, 0f).ToMatrix().TransformVector(Actor.ForwardVector);
					Actor.RouteTurnToFace(vector + Actor.Position);
				}
			}
		}
	}

	private sealed class DEBUG_BUY : ImmediateInteraction<Sim, ShoppingRegister>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ImmediateInteractionDefinition<Sim, ShoppingRegister, DEBUG_BUY>
		{
			protected override string GetInteractionName(Sim a, ShoppingRegister target, InteractionObjectPair interaction)
			{
				return "DEBUG_BUY";
			}

			protected override bool Test(Sim a, ShoppingRegister target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.ShowShoppingDialog(Actor);
			return true;
		}
	}

	private sealed class DEBUG_BUYFOOD : ImmediateInteraction<Sim, ShoppingRegister>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ImmediateInteractionDefinition<Sim, ShoppingRegister, DEBUG_BUYFOOD>
		{
			protected override string GetInteractionName(Sim a, ShoppingRegister target, InteractionObjectPair interaction)
			{
				return "DEBUG_BUYFOOD";
			}

			protected override bool Test(Sim a, ShoppingRegister target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.BuyAndEatFood(Actor, autonomous: false);
			return true;
		}
	}

	protected static readonly string sLocalizationKey = "Gameplay/Objects/Register/ShoppingRegister";

	private Role mCurrentRole;

	public abstract RegisterType GetRegisterType { get; }

	public abstract float PercentModifier { get; }

	public virtual string BrowseTextKey => GetClassName();

	public Role CurrentRole
	{
		get
		{
			return mCurrentRole;
		}
		set
		{
			mCurrentRole = value;
		}
	}

	public virtual Role.RoleType RoleType => Role.RoleType.LocationMerchant;

	protected static string LocalizeString(string name, params object[] parameters)
	{
		return Localization.LocalizeString(sLocalizationKey + ":" + name, parameters);
	}

	protected static string LocalizeString(bool isFemale, string name, params object[] parameters)
	{
		return Localization.LocalizeString(isFemale, sLocalizationKey + ":" + name, parameters);
	}

	public abstract string RegisterRoleName(bool isFemale);

	public abstract Dictionary<string, List<StoreItem>> ItemDictionary(Sim sim);

	public abstract List<ISellableUIItem> CreateSellableObjectsList(Sim customer);

	protected virtual void ShoppingCompleted(Sim customer)
	{
	}

	public ShoppingRegister()
	{
	}

	public override void OnStartup()
	{
		AddInteraction(Browse.Singleton);
		AddInteraction(Buy.Singleton);
		AddInteraction(TendRegister.Singleton);
		AddInteraction(RouteNearRegister.Singleton);
	}

	protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
	{
		debugInteractions.Add(DEBUG_BUYFOOD.Singleton);
		debugInteractions.Add(DEBUG_BUY.Singleton);
		base.AddDebugInteractions(debugInteractions);
	}

	public override void Dispose()
	{
		if (mCurrentRole != null)
		{
			mCurrentRole.RemoveSimFromRole();
		}
	}

	public static void ParseData()
	{
		XmlDbData xmlDbData = XmlDbData.ReadData("Register");
		_ = xmlDbData?.Tables;
		XmlDbTable value = null;
		if (GameUtils.IsInstalled(ProductVersion.EP1))
		{
			xmlDbData.Tables.TryGetValue("GeneralStore", out value);
			if (value != null)
			{
				GeneralStoreRegister.ParseData(value);
			}
			value = null;
			xmlDbData.Tables.TryGetValue("Relics", out value);
			if (value != null)
			{
				RelicStoreRegister.ParseData(value);
			}
			value = null;
			xmlDbData.Tables.TryGetValue("Nectar", out value);
			if (value != null)
			{
				NectarRegister.ParseData(value);
			}
		}
		if (GameUtils.IsInstalled(ProductVersion.EP2) && xmlDbData.Tables.TryGetValue("Consignment", out value))
		{
			ConsignmentRegister.ParseData(value);
		}
		if (GameUtils.IsInstalled(ProductVersion.EP7) && xmlDbData.Tables.TryGetValue("PotionShopConsignment", out value))
		{
			PotionShopConsignmentRegister.ParseData(value);
		}
		ResourceKey key = GlobalFunctions.CreateProductKey("registerPetstore", ProductVersion.Store);
		if (World.ResourceExists(key) && xmlDbData.Tables.TryGetValue("PetStore", out value))
		{
			PetstoreRegister.ParseData(value);
		}
		if (GameUtils.IsInstalled(ProductVersion.EP8))
		{
			value = null;
			if (xmlDbData.Tables.TryGetValue("ConcessionsStand", out value))
			{
				ConcessionsStand.SeasonalFoodData.ParseData(value);
			}
		}
		if (GameUtils.IsInstalled(ProductVersion.EP10))
		{
			value = null;
			if (xmlDbData.Tables.TryGetValue("ResortFoodStand", out value))
			{
				ResortFoodStand.ResortFoodData.ParseData(value);
			}
		}
		if (GameUtils.IsInstalled(ProductVersion.EP11) && xmlDbData.Tables.TryGetValue("BotConsignmentShop", out value))
		{
			BotShopRegister.ParseData(value);
		}
	}

	public static void Shutdown()
	{
		GeneralStoreRegister.ClearData();
		RelicStoreRegister.ClearData();
		NectarRegister.ClearData();
		PetstoreRegister.ClearData();
		ConcessionsStand.SeasonalFoodData.ClearData();
	}

	protected virtual float GetSalePercentage(Sim sim)
	{
		float num = 1f;
		if (sim != null && sim.HasTrait(TraitNames.Haggler))
		{
			num *= 1f - TraitTuning.HagglerSalePercentAdd / 100f;
		}
		return num;
	}

	public bool ShowShoppingDialog(Sim sim)
	{
		float num = (1f - GetSalePercentage(sim)) * 100f;
		Dictionary<string, List<StoreItem>> dictionary = ItemDictionary(sim);
		if (dictionary.Count == 0)
		{
			return false;
		}
		ShoppingModel.CurrentStore = this;
		ShoppingRabbitHole.StartShopping(sim, dictionary, PercentModifier, (int)num, 0, null, sim.Inventory, null, FinishedCallBack, CreateSellableObjectsList, GetRegisterType != RegisterType.General);
		return true;
	}

	private void FinishedCallBack(Sim customer, bool boughtItemForFamilyInventory)
	{
		if (customer != null && boughtItemForFamilyInventory)
		{
			customer.ShowTNSIfSelectable(LocalizeString("PurchaseForFamilyInventory"), StyledNotification.NotificationStyle.kGameMessagePositive);
		}
		ShoppingCompleted(customer);
	}

	private Recipe ShowBuyFoodDialog(Sim sim)
	{
		new List<StoreItem>();
		Recipe.MealTime currentMealTime = Food.GetCurrentMealTime();
		List<ObjectPicker.RowInfo> list = new List<ObjectPicker.RowInfo>();
		foreach (Recipe recipe2 in Recipe.Recipes)
		{
			if (!recipe2.IsAvailableFor(currentMealTime) || recipe2.RegisterValue <= 0)
			{
				continue;
			}
			bool flag = sim.TraitManager.HasElement(TraitNames.Vegetarian);
			if (!flag || recipe2.IsVegetarian)
			{
				string text = (flag ? recipe2.GenericVegetarianName : recipe2.GenericName);
				WorldName currentWorld = GameUtils.GetCurrentWorld();
				if (recipe2.RequiredWorld == WorldName.Undefined || recipe2.RequiredWorld == currentWorld)
				{
					List<ObjectPicker.ColumnInfo> list2 = new List<ObjectPicker.ColumnInfo>();
					list2.Add(new ObjectPicker.ThumbAndTextColumn(recipe2.GetThumbnailKey(ThumbnailSize.Medium), text));
					list2.Add(new ObjectPicker.MoneyColumn(recipe2.RegisterValue));
					ObjectPicker.RowInfo item = new ObjectPicker.RowInfo(recipe2, list2);
					list.Add(item);
				}
			}
		}
		List<ObjectPicker.HeaderInfo> list3 = new List<ObjectPicker.HeaderInfo>();
		List<ObjectPicker.TabInfo> list4 = new List<ObjectPicker.TabInfo>();
		list3.Add(new ObjectPicker.HeaderInfo(sLocalizationKey + ":BuyFoodColumnName", sLocalizationKey + ":BuyFoodColumnTooltip", 200));
		list3.Add(new ObjectPicker.HeaderInfo("Ui/Caption/Shopping/Cart:Price", "Ui/Tooltip/Shopping/Cart:Price"));
		list4.Add(new ObjectPicker.TabInfo("coupon", LocalizeString("AvailableFoods"), list));
		List<ObjectPicker.RowInfo> list5 = SimplePurchaseDialog.Show(LocalizeString("BuyFoodTitle"), sim.FamilyFunds, list4, list3, viewTypeToggle: true);
		if (list5 != null && list5.Count == 1)
		{
			Recipe recipe = list5[0].Item as Recipe;
			if (!CelebrityManager.TryModifyFundsWithCelebrityDiscount(sim, sim.LotCurrent, recipe.RegisterValue, forceReaction: true))
			{
				return null;
			}
			return recipe;
		}
		return null;
	}

	public bool BuyAndEatFood(Sim sim, bool autonomous)
	{
		Recipe recipe = null;
		if (!autonomous)
		{
			recipe = ShowBuyFoodDialog(sim);
		}
		else
		{
			Recipe.MealTime currentMealTime = Food.GetCurrentMealTime();
			List<Recipe> list = new List<Recipe>();
			foreach (Recipe recipe2 in Recipe.Recipes)
			{
				if (!recipe2.IsAvailableFor(currentMealTime) || recipe2.RegisterValue <= 0)
				{
					continue;
				}
				bool flag = sim.TraitManager.HasElement(TraitNames.Vegetarian);
				if (!flag || recipe2.IsVegetarian)
				{
					if (!flag)
					{
						_ = recipe2.GenericName;
					}
					else
					{
						_ = recipe2.GenericVegetarianName;
					}
					WorldName currentWorld = GameUtils.GetCurrentWorld();
					if (recipe2.RequiredWorld == WorldName.Undefined || recipe2.RequiredWorld == currentWorld)
					{
						list.Add(recipe2);
					}
				}
			}
			recipe = RandomUtil.GetRandomObjectFromList(list);
		}
		if (recipe != null)
		{
			IFoodContainer foodContainer = recipe.CreateFinishedFood(Recipe.MealQuantity.Single, Quality.Nice);
			if (foodContainer != null)
			{
				if (!autonomous)
				{
					foodContainer.InitialStoreDepreciation(recipe.RegisterValue);
				}
				if (!sim.IsNPC && sim.Inventory.TryToAdd(foodContainer))
				{
					sim.InteractionQueue.PushAsContinuation(Eat.Singleton, foodContainer, mustRun: false);
				}
				else if (sim.ParentToRightHand(foodContainer))
				{
					CarrySystem.EnterWhileHolding(sim, foodContainer as ICarryable);
					sim.InteractionQueue.PushAsContinuation(EatHeldFood.Singleton, foodContainer, mustRun: false);
				}
			}
		}
		return true;
	}

	public bool InteractionTestAvailability()
	{
		if (CurrentRole != null && CurrentRole.IsActive && CurrentRole.SimInRole != null)
		{
			return CurrentRole.SimInRole.LotCurrent == base.LotCurrent;
		}
		return false;
	}

	public override Tooltip CreateTooltip(Vector2 mousePosition, WindowBase mousedOverWindow, ref Vector2 tooltipPosition)
	{
		return new SimpleTextTooltip(CatalogName);
	}

	public static bool TestIfSocialValid(Sim actor, Sim target)
	{
		if (actor == target)
		{
			return false;
		}
		if (actor.SimDescription.HasActiveRole)
		{
			return true;
		}
		if (target.SimDescription.HasActiveRole)
		{
			Role assignedRole = target.SimDescription.AssignedRole;
			if (assignedRole == null && assignedRole.RoleGivingObject == null)
			{
				return false;
			}
			return assignedRole.RoleGivingObject.LotCurrent == target.LotCurrent;
		}
		return false;
	}

	public string RoleName(bool isFemale)
	{
		return RegisterRoleName(isFemale);
	}

	public virtual void AddRoleGivingInteraction(Sim sim)
	{
		if (sim != null)
		{
			sim.RemoveInteractionByType(BuyItemsWithRegister.BuyItemsSingleton);
			sim.AddInteraction(BuyItemsWithRegister.BuyItemsSingleton);
		}
	}

	public virtual void RemoveRoleGivingInteraction(Sim sim)
	{
		sim.RemoveInteractionByType(BuyItemsWithRegister.BuyItemsSingleton);
	}

	public virtual void PushRoleStartingInteraction(Sim sim)
	{
		if (sim != null)
		{
			InteractionInstance instance = TendRegister.Singleton.CreateInstance(this, sim, new InteractionPriority(InteractionPriorityLevel.Autonomous), isAutonomous: false, cancellableByPlayer: false);
			sim.InteractionQueue.AddAfterCheckingForDuplicates(instance);
		}
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.1.0.9782' (yours is '9.1.0.7988')
