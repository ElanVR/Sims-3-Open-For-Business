using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.MapTags;
using Sims3.Gameplay.Pools;
using Sims3.Gameplay.RealEstate;
using Sims3.Gameplay.Routing;
using Sims3.Gameplay.Seasons;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.RouteDestinations;
using Sims3.UI;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.Objects.Vehicles;

public abstract class Vehicle : GameObject, INonPurgeableFromNPCInventory, ISupportMapTags, IImplementsGameObjectRelationship, IPetGuardable, IParentedToObjectListener, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
{
	public class CarTunables
	{
		[TunableComment("Car speed in meters / second (second = Sim minute).")]
		public float Speed = 18f;

		[TunableComment("Car acceleration in meters / second^2 (second = Sim minute).")]
		public float Acceleration = 5f;
	}

	[Persistable]
	private class TireEffectHelper
	{
		private List<VisualEffect> mEffects;

		private bool mIsSnow;

		private Vehicle mVehicle;

		[Persistable(false)]
		private EventListener mSnowLevelChangeListener;

		[Persistable(false)]
		private EventListener mRoadWetnessChanged;

		private TireEffectHelper()
		{
		}

		public TireEffectHelper(Vehicle vehicle)
		{
			mVehicle = vehicle;
		}

		public void Destroy()
		{
			StopEffects();
			DestroyListeners();
		}

		public void OnStartup()
		{
			CreateListeners();
			UpdateEffects();
		}

		private void CreateListeners()
		{
			if (mSnowLevelChangeListener == null)
			{
				mSnowLevelChangeListener = EventTracker.AddListener(EventTypeId.kSnowLevelChanged, UpdateEffects);
			}
			if (mRoadWetnessChanged == null)
			{
				mRoadWetnessChanged = EventTracker.AddListener(EventTypeId.kRoadWetnessChanged, UpdateEffects);
			}
		}

		private void DestroyListeners()
		{
			if (mSnowLevelChangeListener != null)
			{
				EventTracker.RemoveListener(mSnowLevelChangeListener);
				mSnowLevelChangeListener = null;
			}
			if (mRoadWetnessChanged != null)
			{
				EventTracker.RemoveListener(mRoadWetnessChanged);
				mRoadWetnessChanged = null;
			}
		}

		private ListenerAction UpdateEffects(Event e)
		{
			UpdateEffects();
			return ListenerAction.Keep;
		}

		private void UpdateEffects()
		{
			if (SeasonsManager.CurrentSnowLevel > SnowLevel.Low)
			{
				if (mEffects == null || !mIsSnow)
				{
					StartEffects(isSnow: true);
				}
			}
			else if (SeasonsManager.IsRoadWet)
			{
				if (mEffects == null || mIsSnow)
				{
					StartEffects(isSnow: false);
				}
			}
			else
			{
				StopEffects();
			}
		}

		private void StartEffects(bool isSnow)
		{
			StopEffects();
			Slot[] tireEffectSlots = mVehicle.TireEffectSlots;
			string[] array = (isSnow ? mVehicle.SnowEffectNames : mVehicle.RainEffectNames);
			for (int i = 0; i < array.Length; i++)
			{
				VisualEffect visualEffect = VisualEffect.Create(array[i]);
				Vector3 slotPosition = mVehicle.GetSlotPosition(tireEffectSlots[i]);
				float terrainHeight = World.GetTerrainHeight(slotPosition.x, slotPosition.z);
				Vector3 trans = new Vector3(0f, terrainHeight - slotPosition.y + 0.01f, 0f);
				visualEffect.ParentTo(mVehicle, tireEffectSlots[i], ref trans);
				visualEffect.Start();
				Lazy.Add(ref mEffects, visualEffect);
			}
			mIsSnow = isSnow;
		}

		private void StopEffects()
		{
			if (mEffects == null)
			{
				return;
			}
			foreach (VisualEffect mEffect in mEffects)
			{
				mEffect.Stop();
				mEffect.Dispose();
			}
			mEffects = null;
		}
	}

	[Persistable]
	private class HoverEffectHelper
	{
		private List<VisualEffect> mEffects;

		private Vehicle mVehicle;

		private HoverEffectHelper()
		{
		}

		public HoverEffectHelper(Vehicle vehicle)
		{
			mVehicle = vehicle;
		}

		public void Destroy()
		{
			StopEffects();
		}

		public void OnStartup()
		{
			StartEffects();
		}

		private void StartEffects()
		{
			StopEffects();
			Slot[] array = new Slot[mVehicle.HoverEffectTuning.HoverEffectSlotNamess.Length];
			for (int i = 0; i < mVehicle.HoverEffectTuning.HoverEffectSlotNamess.Length; i++)
			{
				array[i] = Slots.Hash(mVehicle.HoverEffectTuning.HoverEffectSlotNamess[i]);
			}
			string[] hoverEffectNames = mVehicle.HoverEffectTuning.HoverEffectNames;
			mEffects = new List<VisualEffect>(hoverEffectNames.Length);
			for (int j = 0; j < hoverEffectNames.Length; j++)
			{
				VisualEffect visualEffect = VisualEffect.Create(hoverEffectNames[j]);
				visualEffect.ParentTo(mVehicle, array[j]);
				visualEffect.Start();
				mEffects.Add(visualEffect);
			}
		}

		private void StopEffects()
		{
			if (mEffects == null)
			{
				return;
			}
			foreach (VisualEffect mEffect in mEffects)
			{
				mEffect.Stop();
				mEffect.Dispose();
			}
			mEffects = null;
		}
	}

	public class HoverEffectTunables
	{
		[TunableComment("The VFX Slots that the hover effect(s) are parented to. These will be hashed by code into Slot enums.")]
		public string[] HoverEffectSlotNamess = new string[1] { "_FX_2" };

		[TunableComment("Name of the VFX effect to play at specified location.")]
		public string[] HoverEffectNames = new string[1] { "ep11HoverCar_main" };
	}

	public class GetOutOfVehicle : Interaction<Sim, Vehicle>
	{
		private sealed class Definition : InteractionDefinition<Sim, Vehicle, GetOutOfVehicle>
		{
			protected override string GetInteractionName(Sim a, Vehicle target, InteractionObjectPair interaction)
			{
				return "HIDDEN: GetOut";
			}

			protected override bool Test(Sim a, Vehicle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			BeginCommodityUpdates();
			Target.GetOut(Actor);
			EndCommodityUpdates(succeeded: true);
			return true;
		}
	}

	private sealed class DEBUG_GetInVehicle : Interaction<Sim, Vehicle>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, Vehicle, DEBUG_GetInVehicle>
		{
			protected override string GetInteractionName(Sim a, Vehicle target, InteractionObjectPair interaction)
			{
				return "DEBUG_GetInVehicle";
			}

			protected override bool Test(Sim a, Vehicle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (Target.Driver == null)
			{
				Target.RouteToAndGetIn(Actor, bDriver: true);
			}
			else
			{
				Target.RouteToAndGetIn(Actor, bDriver: false);
			}
			return true;
		}
	}

	private sealed class DEBUG_GetOutVehicle : ImmediateInteraction<Sim, Vehicle>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ActorlessInteractionDefinition<Sim, Vehicle, DEBUG_GetOutVehicle>
		{
			protected override string GetInteractionName(Sim a, Vehicle target, InteractionObjectPair interaction)
			{
				return "DEBUG_GetOutVehicle";
			}

			protected override bool Test(Sim a, Vehicle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.GetOut(Target.Occupants);
			if (!Target.HasBeenDestroyed)
			{
				Target.AddToWorld();
				Target.FadeIn();
			}
			return true;
		}
	}

	private sealed class DEBUG_FrostVehicleWindows : ImmediateInteraction<Sim, Vehicle>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ActorlessInteractionDefinition<Sim, Vehicle, DEBUG_FrostVehicleWindows>
		{
			protected override string GetInteractionName(Sim a, Vehicle target, InteractionObjectPair interaction)
			{
				return "DEBUG_FrostVehicleWindows";
			}

			protected override bool Test(Sim a, Vehicle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (!Target.HasBeenDestroyed)
			{
				Target.EnableFogSnow();
			}
			return true;
		}
	}

	private sealed class DEBUG_UnFrostVehicleWindows : ImmediateInteraction<Sim, Vehicle>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ActorlessInteractionDefinition<Sim, Vehicle, DEBUG_UnFrostVehicleWindows>
		{
			protected override string GetInteractionName(Sim a, Vehicle target, InteractionObjectPair interaction)
			{
				return "DEBUG_UnFrostVehicleWindows";
			}

			protected override bool Test(Sim a, Vehicle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (!Target.HasBeenDestroyed)
			{
				Target.DisableFogSnow();
			}
			return true;
		}
	}

	public class VehicleInfo
	{
		public string MedatorName;

		public string LocName;

		public string Description;

		public ThumbnailKey ThumbKey;

		public int Cost;

		public ProductVersion ProdVersion;

		public ResourceKey ResKey;

		public BuildBuyProduct BuildBuyProd;
	}

	public sealed class BuyVehicleFromISupportsBuyingVehicles : ImmediateInteraction<Sim, ISupportsBuyingVehicles>
	{
		private sealed class Definition : ImmediateInteractionDefinition<Sim, ISupportsBuyingVehicles, BuyVehicleFromISupportsBuyingVehicles>
		{
			protected override bool Test(Sim actor, ISupportsBuyingVehicles target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				Lot lotCurrent = target.LotCurrent;
				if (lotCurrent.LotType == LotType.Residential && !lotCurrent.CanSimTreatAsHome(actor))
				{
					return false;
				}
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			VehicleInfo vehicleInfo = ShowBuyDialog(Actor, Target);
			if (vehicleInfo != null)
			{
				IGameObject gameObject = GlobalFunctions.CreateObjectOutOfWorld(vehicleInfo.MedatorName, vehicleInfo.ProdVersion);
				if (gameObject == null)
				{
					return false;
				}
				if (!(gameObject is Vehicle vehicle))
				{
					gameObject.Destroy();
					return false;
				}
				if (Target.GetContainedVehicle() != null || Target.LotCurrent.IsCommunityLot || !Target.TryParkVehicle(vehicle))
				{
					if (!Actor.Inventory.TryToAdd(vehicle))
					{
						vehicle.Destroy();
						return false;
					}
					Vector2 globalPositionForInfoStateTab = Navigation.Instance.GetGlobalPositionForInfoStateTab(InfoState.Inventory);
					globalPositionForInfoStateTab.x += 10f;
					Vector2 startPt = default;
					startPt.x = globalPositionForInfoStateTab.x - 150f;
					startPt.y = globalPositionForInfoStateTab.y - 150f;
					IconZoop.Zoop(null, UIUtils.GetUIImageFromThumbnailKey(vehicleInfo.ThumbKey), startPt, globalPositionForInfoStateTab, isSmallImage: false, vehicle, null, fadeIn: false, 0.8f);
				}
				Actor.ModifyFunds(-vehicleInfo.Cost);
				vehicle.SetOwnerLot(Actor.LotHome);
			}
			return true;
		}
	}

	public const float kSimToVehicleFadeTime = 0.4f;

	protected static uint VehicleFx0 = 921948771u;

	protected static uint VehicleFx1 = 921948770u;

	public static uint VehicleFx2 = 921948769u;

	public Sim Driver;

	protected int mChosenRoutingSlotIndex = -1;

	[Persistable(false)]
	private string mVehicleAudioIdleName;

	private uint mIdleAudioHandle;

	public bool DestroyOnRelease;

	private Dictionary<ulong, int> mTimesSimHasUsedCar;

	private TireEffectHelper mTireEffectHelper;

	private HoverEffectHelper mHoverEffectHelper;

	[TunableComment("How interesting to look at this (range 0:100) when turned on")]
	[Tunable]
	private static int kLookAtInterestingnessWhenMoving = 20;

	[Tunable]
	[TunableComment("How interesting to look at this (range 0:100) when turned off")]
	private static int kLookAtInterestingnessWhenNotMoving = 0;

	[Tunable]
	[TunableComment("Size of radius when routing to the car (goHereWith, carpools, etc)")]
	protected static float kVehicleGetInRadius = 3.5f;

	[Tunable]
	[TunableComment("Distance away from a car a sim can be before they will try and route to get into the car.")]
	public static float kPrePutInDistance = 10f;

	[Tunable]
	[TunableComment("Distance away from a boat a sim can be before they will try and route to get into the boat.")]
	public static float kPrePutInDistanceForBoat = 15f;

	[Tunable]
	[TunableComment("Range:  0 - ?  Description:  Number of times a sim has to ride in a car to get relationship with it.")]
	private static int kRidesToBecomeFriends = 3;

	[TunableComment("Range:  0 - ?  Description:  Number of times a sim has to ride in a car to get relationship with it when they are a vehicle enthusiast.")]
	[Tunable]
	private static int kRidesToBecomeFriendsForEnthusiast = 2;

	public abstract CarTunables CarTuning { get; }

	protected virtual bool HasTireEffects => false;

	protected virtual string[] SnowEffectNames => null;

	protected virtual string[] RainEffectNames => null;

	protected virtual Slot[] TireEffectSlots => null;

	protected virtual HoverEffectTunables HoverEffectTuning => null;

	public CarRoutingComponent CarRoutingComponent => RoutingComponent as CarRoutingComponent;

	public virtual Sim[] Occupants => new Sim[1] { Driver };

	protected virtual string IdleAudioName => null;

	public virtual bool AddWastingNaturalResourcesBuff => false;

	public virtual bool AddSavingTheEnvironmentBuff => false;

	public virtual bool AddRebelRideBuff => false;

	public virtual Origin RebelRideBuffOrigin => Origin.None;

	public virtual Slot DriverSlot => Slot.ContainmentSlot_1;

	public virtual float CarSpeed => CarTuning.Speed;

	public virtual float CarAcceleration => CarTuning.Acceleration;

	public override bool CanBeLookedAt => true;

	private void CreateTireEffectHelper()
	{
		if (SeasonsManager.Enabled && HasTireEffects && HoverEffectTuning == null)
		{
			mTireEffectHelper = new TireEffectHelper(this);
			mTireEffectHelper.OnStartup();
		}
	}

	private void DestroyTireEffectHelper()
	{
		if (mTireEffectHelper != null)
		{
			mTireEffectHelper.Destroy();
			mTireEffectHelper = null;
		}
	}

	private void OnStartupTireEffectHelper()
	{
		if (mTireEffectHelper != null)
		{
			if (SeasonsManager.Enabled)
			{
				mTireEffectHelper.OnStartup();
			}
			else
			{
				DestroyTireEffectHelper();
			}
		}
	}

	private void CreateHoverEffectHelper()
	{
		if (GameUtils.IsInstalled(ProductVersion.EP11) && HoverEffectTuning != null)
		{
			mHoverEffectHelper = new HoverEffectHelper(this);
			mHoverEffectHelper.OnStartup();
		}
	}

	private void DestroyHoverEffectHelper()
	{
		if (mHoverEffectHelper != null)
		{
			mHoverEffectHelper.Destroy();
			mHoverEffectHelper = null;
		}
	}

	private void OnStartupHoverEffectHelper()
	{
		if (mHoverEffectHelper != null)
		{
			DestroyHoverEffectHelper();
		}
	}

	public void IdleAudio(bool enable)
	{
		if (mVehicleAudioIdleName == null)
		{
			return;
		}
		if (enable)
		{
			if (mIdleAudioHandle == 0)
			{
				mIdleAudioHandle = Audio.StartObjectSound(ObjectId, mVehicleAudioIdleName, loop: true);
			}
		}
		else if (mIdleAudioHandle != 0)
		{
			Audio.StopObjectSound(ObjectId, mIdleAudioHandle);
		}
	}

	public static void PostWorldLoadFixup()
	{
		Vehicle[] objects = Queries.GetObjects<Vehicle>();
		Vehicle[] array = objects;
		foreach (Vehicle vehicle in array)
		{
			Sim[] occupants = vehicle.Occupants;
			foreach (Sim sim in occupants)
			{
				if (sim == null || sim.MapTagManager == null || sim.Household == null)
				{
					continue;
				}
				foreach (Sim allActor in sim.Household.AllActors)
				{
					if (allActor != null && allActor.MapTagManager != null && allActor.MapTagManager.HasTag(sim))
					{
						if (allActor.MapTagManager.HasTag(vehicle))
						{
							allActor.MapTagManager.RefreshTag(vehicle);
						}
						else
						{
							allActor.MapTagManager.AddTag(vehicle);
						}
					}
				}
			}
			if (GameUtils.IsInstalled(ProductVersion.EP8))
			{
				vehicle.OnStartupFogSnow();
			}
			if (GameUtils.IsInstalled(ProductVersion.EP11) && vehicle.InUse)
			{
				vehicle.CreateHoverEffectHelper();
			}
		}
	}

	public static bool WorldHasSpecialCarRules(WorldName world)
	{
		switch (world)
		{
		case WorldName.Egypt:
		case WorldName.China:
		case WorldName.France:
		case WorldName.University:
			return true;
		default:
			return false;
		}
	}

	public static Vehicle CreateTaxi()
	{
		Vehicle vehicle = null;
		WorldName currentWorld = GameUtils.GetCurrentWorld();
		if (WorldHasSpecialCarRules(currentWorld))
		{
			return CreateTaxiForSpecialWorld(currentWorld);
		}
		return CarNpcManager.Singleton.CreateNpcCarWithDriver(CarNpcManager.NpcCars.Taxi);
	}

	public static Boat CreateTaxiBoat()
	{
		Boat boat = GlobalFunctions.CreateObjectOutOfWorld("BoatTaxiBoat", ProductVersion.EP10) as Boat;
		boat.DestroyOnRelease = true;
		return boat;
	}

	private static Vehicle CreateTaxiForSpecialWorld(WorldName world)
	{
		Vehicle result = null;
		switch (world)
		{
		case WorldName.China:
		case WorldName.University:
			result = GlobalFunctions.CreateObjectOutOfWorld("BicycleAdultStreet", "Sims3.Gameplay.Objects.Vehicles.AdultTaxiBicycle", null) as Vehicle;
			break;
		case WorldName.Egypt:
		case WorldName.France:
			result = GlobalFunctions.CreateObjectOutOfWorld("Scooter", "Sims3.Gameplay.Objects.Vehicles.ScooterTaxi", null) as Vehicle;
			break;
		}
		return result;
	}

	protected override void DoReset(ResetInformation resetInformation)
	{
		TurnHeadlightsOff();
		DestroyTireEffectHelper();
		DestroyHoverEffectHelper();
		base.DoReset(resetInformation);
		OnStartupFogSnow();
	}

	public override void Dispose()
	{
		TurnHeadlightsOff();
		DestroyTireEffectHelper();
		DestroyHoverEffectHelper();
		base.Dispose();
	}

	public override void OnUnParent(IGameObject parent)
	{
		if (SeasonsManager.Enabled)
		{
			DisableFogSnow();
		}
	}

	public override bool HandToolAllowUserPickup()
	{
		Lot ownerLot = GetOwnerLot();
		if (ownerLot != LotCurrent)
		{
			return ownerLot == PlumbBob.SelectedActor.LotHome;
		}
		return true;
	}

	public override void OnHandToolPlacement()
	{
		base.OnHandToolPlacement();
		SetOpacity(1f, 0f);
		if (SeasonsManager.Enabled && Parent is IVehicleContainer)
		{
			EnableFogSnow();
		}
	}

	public void OnParentedToGameObject(IGameObject newParent)
	{
		if (SeasonsManager.Enabled && newParent is IVehicleContainer)
		{
			EnableFogSnow();
		}
	}

	public Vehicle()
	{
	}

	public override void OnCreation()
	{
		base.OnCreation();
	}

	public override void OnStartup()
	{
		mVehicleAudioIdleName = IdleAudioName;
		World.ObjectSetPropagateFade(ObjectId, propagateFade: true);
		UpdateHeadlights();
		AddInteraction(PetGuardSitutation.GuardObject.Singleton);
		if (this is IBoat)
		{
			AddComponent<BoatRoutingComponent>(new object[0]);
			return;
		}
		AddComponent<CarRoutingComponent>(new object[0]);
		SetCarSpeed(CarSpeed);
		SetCarAcceleration(CarAcceleration);
		OnStartupTireEffectHelper();
		OnStartupFogSnow();
		OnStartupHoverEffectHelper();
	}

	protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
	{
		base.AddDebugInteractions(debugInteractions);
		debugInteractions.Add(DEBUG_GetInVehicle.Singleton);
		debugInteractions.Add(DEBUG_GetOutVehicle.Singleton);
		if (GameUtils.IsInstalled(ProductVersion.EP8) && !(this is IBoat))
		{
			debugInteractions.Add(DEBUG_FrostVehicleWindows.Singleton);
			debugInteractions.Add(DEBUG_UnFrostVehicleWindows.Singleton);
		}
	}

	public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		if (!base.ImportContent(resKeyTable, objIdTable, reader))
		{
			return false;
		}
		SetCarSpeed(CarSpeed);
		SetCarAcceleration(CarAcceleration);
		World.ObjectSetPropagateFade(ObjectId, propagateFade: true);
		UpdateHeadlights();
		OnStartupFogSnow();
		return true;
	}

	public override bool OnSelect(UIMouseEventArgs eventArgs)
	{
		if (Driver != null)
		{
			return Driver.OnSelect(eventArgs);
		}
		return base.OnSelect(eventArgs);
	}

	public abstract string GetObjectStateMachineName();

	public virtual AnimationPriority GetObjectStateMachineAnimationPriority(Sim mSim, Slot seatSlot)
	{
		return AnimationPriority.kAPDefault;
	}

	public abstract void SetStateMachineParameters(Sim mSim, StateMachineClient CurrentStateMachine, Slot mSeatSlot);

	public abstract bool IsPermittedForNPCUseInCurrentWorld();

	public virtual void OnReservingSimDisposed(Sim sim)
	{
	}

	protected virtual void OnCarEntered(Sim s)
	{
		if (!(this is Boat))
		{
			EventTracker.SendEvent(EventTypeId.kUsedVehicle, s, this);
		}
		if (s == Driver)
		{
			MidlifeCrisisManager.AddFeelingAliveIfAppropriate(s.SimDescription, this);
		}
		if (s.HasTrait(TraitNames.EnvironmentallyConscious))
		{
			if (s.CurrentInteraction is VisitCommunityLotWith || s.CurrentInteraction is Terrain.GoHereWith || s.CurrentInteraction is RabbitHole.VisitRabbitHoleWith || s.CurrentInteraction is FollowerMeetUpAtPoint || s.CurrentInteraction is CarpoolManager.GetInCarpool)
			{
				s.BuffManager.AddElementPaused(BuffNames.Carpooling, Origin.FromCarpooling);
			}
			else
			{
				if (AddWastingNaturalResourcesBuff)
				{
					s.BuffManager.AddElementPaused(BuffNames.WastingNaturalResources, Origin.FromDrivingAlone);
				}
				if (AddSavingTheEnvironmentBuff)
				{
					s.BuffManager.AddElementPaused(BuffNames.SavingTheEnvironment, Origin.FromRidingBike);
				}
			}
		}
		if (AddRebelRideBuff)
		{
			s.BuffManager.AddElementPaused(BuffNames.RebelRide, RebelRideBuffOrigin);
		}
		AddToUseList(s);
		if (Sim.ActiveActor != null && Sim.ActiveActor.Household != null)
		{
			foreach (Sim allActor in Sim.ActiveActor.Household.AllActors)
			{
				if (allActor.MapTagManager != null && allActor.MapTagManager.HasTag(s))
				{
					if (allActor.MapTagManager.HasTag(this))
					{
						allActor.MapTagManager.RefreshTag(this);
					}
					else
					{
						allActor.MapTagManager.AddTag(this);
					}
				}
			}
		}
		if (this is IUsesParkingSpace usesParkingSpace)
		{
			usesParkingSpace.ExitParkingSpace();
		}
		UpdateHeadlights();
		if (HoverEffectTuning != null)
		{
			Tutorialette.TriggerLesson(Lessons.FutureTravel, s);
		}
	}

	protected abstract bool ShouldRelease();

	protected virtual Slot[] GetCarDoorSlots()
	{
		return GetRoutingSlots();
	}

	public void PutInDriver(Sim a)
	{
		PutIn(a, isDriver: true);
	}

	public void PutInPassenger(Sim a)
	{
		PutIn(a, isDriver: false);
	}

	protected void PutIn(Sim a, bool isDriver)
	{
		if (a == null || a.Posture == null || a.Parent != null || a.Posture.Container == this)
		{
			return;
		}
		Boat boat = this as Boat;
		if (boat != null)
		{
			boat.SimIsGettingIn = true;
		}
		a.RoutingComponent.RoutingParent = this;
		Slot seatSlot;
		if (isDriver)
		{
			seatSlot = AddToVehicleDriver(a);
			a.GetObjectInRightHand()?.SetHiddenFlags(HiddenFlags.Model);
		}
		else
		{
			seatSlot = AddToVehiclePassenger(a);
		}
		if (boat != null)
		{
			if (a.Posture is SwimmingInPool { CurrentStateMachine: { } currentStateMachine })
			{
				currentStateMachine.RequestState("x", "Exit");
			}
			SittingInBoat sittingInBoat = (SittingInBoat)(a.Posture = new SittingInBoat(boat, a, seatSlot, GetVehiclePostureNameKey()));
			a.SetPostureIdleBridgeOrigin(sittingInBoat.Idle(yield: true));
			boat.SimIsGettingIn = false;
		}
		else
		{
			SittingInVehicle sittingInVehicle = (SittingInVehicle)(a.Posture = new SittingInVehicle(this, a, seatSlot, GetVehiclePostureNameKey()));
			a.SetPostureIdleBridgeOrigin(sittingInVehicle.Idle(yield: false));
		}
		OnCarEntered(a);
		CancelDragOfObjectsFromInventoryOnEnteringCar(a);
		int value = 0;
		ulong simDescriptionId = a.SimDescription.SimDescriptionId;
		int num = (a.TraitManager.HasElement(TraitNames.VehicleEnthusiast) ? kRidesToBecomeFriendsForEnthusiast : kRidesToBecomeFriends);
		if (mTimesSimHasUsedCar == null)
		{
			mTimesSimHasUsedCar = new Dictionary<ulong, int>();
			mTimesSimHasUsedCar.Add(simDescriptionId, 1);
		}
		else if (!mTimesSimHasUsedCar.TryGetValue(simDescriptionId, out value))
		{
			mTimesSimHasUsedCar.Add(simDescriptionId, 1);
		}
		else if (value + 1 >= num)
		{
			float ltrDelta = (a.SimDescription.TraitManager.HasElement(TraitNames.VehicleEnthusiast) ? CarRelationship.kLtrBoostPerRideForEnthusiast : CarRelationship.kLtrBoostPerRide);
			a.SimDescription.BoostGameObjectRelationship(this, ltrDelta);
		}
		else
		{
			mTimesSimHasUsedCar[simDescriptionId] = value + 1;
		}
	}

	private void CancelDragOfObjectsFromInventoryOnEnteringCar(Sim actor)
	{
		if (LiveDragHelperModel.Singleton.TopDraggedObject != null)
		{
			Inventory inventory = Inventory.ParentInventory(LiveDragHelperModel.Singleton.TopDraggedObject);
			if (inventory != null && inventory.Owner as Sim == actor)
			{
				UserToolUtils.OnClose();
			}
		}
	}

	public virtual bool RouteToAndGetIn(Sim a, bool bDriver)
	{
		if (a.Posture is SittingInVehicle sittingInVehicle && sittingInVehicle.Container == this)
		{
			return true;
		}
		if (PrePutIn(a))
		{
			a.SwitchToOutfitWithSpin(Sim.ClothesChangeReason.GoingOffLot);
			PlayGetInFXOnActor(a);
			a.FadeOut(yield: true);
			PutIn(a, bDriver);
			if (a.Posture is SittingInVehicle { SeatSlot: not Slot.None })
			{
				a.FadeIn(yield: false);
			}
			return true;
		}
		a.FadeIn(yield: false, 0f);
		return false;
	}

	protected bool PrePutIn(Sim a)
	{
		bool flag = GlobalFunctions.IsInside(a.Position.x, a.Position.y, a.Position.z, 0f);
		float num = (Position - a.Position).LengthSqr();
		float num2 = ((this is Boat) ? (kPrePutInDistanceForBoat * kPrePutInDistanceForBoat) : (kPrePutInDistance * kPrePutInDistance));
		if (num > num2 || flag)
		{
			if (a.Posture == null)
			{
				return false;
			}
			if (a.Posture != null && a.Posture.Container == this)
			{
				return true;
			}
			Route r = CreateGetInRoute(a);
			return a.DoRoute(r);
		}
		return true;
	}

	public virtual Route CreateGetInRoute(Sim a)
	{
		Route route = a.CreateRoute();
		route.SetOption(Route.RouteOption.EnablePlanningAsCar, value: false);
		RadialRangeDestination radialRangeDestination = new RadialRangeDestination();
		radialRangeDestination.mCenterPoint = Position;
		radialRangeDestination.mfMinRadius = 2f;
		radialRangeDestination.mfMaxRadius = kVehicleGetInRadius;
		radialRangeDestination.mfPreferredSpacing = 0.15f;
		radialRangeDestination.ScoreFunctionWeights[0] = 1f;
		route.AddDestination(radialRangeDestination);
		route.Plan();
		route.ExitReasonsInterrupt = 35376;
		return route;
	}

	protected abstract string GetVehiclePostureNameKey();

	protected abstract Slot AddToVehicleDriver(Sim a);

	protected abstract Slot AddToVehiclePassenger(Sim a);

	public void GetOut(Sim a)
	{
		GetOut(a, bOnReset: false);
		RestoreItemsInHand(a);
	}

	public void GetOut(Sim[] sims)
	{
		GetOut(sims, bOnReset: false);
		foreach (Sim s in sims)
		{
			RestoreItemsInHand(s);
		}
	}

	public static void RestoreItemsInHand(Sim s)
	{
		GameObject objectInRightHand = s.GetObjectInRightHand();
		objectInRightHand?.SetHiddenFlags(objectInRightHand.GetHiddenFlags() & ~HiddenFlags.Model);
	}

	public abstract void GetOut(Sim a, bool bOnReset);

	public virtual void GetOut(Sim[] sims, bool bOnReset)
	{
		int num = sims.Length;
		if (num > 0)
		{
			for (int i = 0; i < num; i++)
			{
				GetOut(sims[i], bOnReset);
			}
		}
	}

	protected abstract void ReleaseSim(Sim s, bool bOnReset);

	public abstract void ReleaseSimRef(Sim s);

	protected virtual void OnRemoveSimFromVehicle(Sim s)
	{
		if (IsActorUsingMe(s))
		{
			RemoveFromUseList(s);
		}
		if (Sim.ActiveActor == null || Sim.ActiveActor.Household == null)
		{
			return;
		}
		foreach (Sim allActor in Sim.ActiveActor.Household.AllActors)
		{
			if (allActor.MapTagManager != null && allActor.MapTagManager.HasTag(this))
			{
				allActor.MapTagManager.RemoveTag(this);
			}
		}
	}

	public Lot GetLotToParkAt(Sim driver, Route r, bool routeSuccess)
	{
		if (!routeSuccess)
		{
			return null;
		}
		if (RouteHasRoadSegmentsRemaining(r))
		{
			return null;
		}
		Lot lotAtPoint = LotManager.GetLotAtPoint(r.PlanResult.mDestination);
		if (lotAtPoint.IsWorldLot)
		{
			return null;
		}
		return lotAtPoint;
	}

	protected virtual ParkingSpace[] GetParkingSpaces(Lot targetlot)
	{
		return Queries.GetObjects<ParkingSpace>(targetlot);
	}

	public bool TryParkCarInSpace(Lot targetlot, IUsesParkingSpace vehicle)
	{
		if (targetlot == null)
		{
			return true;
		}
		ParkingSpace[] parkingSpaces = GetParkingSpaces(targetlot);
		ParkingSpace parkingSpace = GetReservedParkingSpace(parkingSpaces, vehicle);
		if (parkingSpace == null)
		{
			parkingSpace = GetClosestUnreservedParkingSpace(parkingSpaces, vehicle);
		}
		if (parkingSpace != null)
		{
			parkingSpace.ParkVehicle(vehicle);
			return true;
		}
		return false;
	}

	private bool RouteHasRoadSegmentsRemaining(Route r)
	{
		uint currentSegment = r.GetCurrentSegment();
		uint numSegments = r.GetNumSegments();
		for (uint num = currentSegment; num < numSegments; num++)
		{
			RouteInterestPoint[] interestPointsForSegment = r.GetInterestPointsForSegment(num);
			RouteInterestPoint[] array = interestPointsForSegment;
			for (int i = 0; i < array.Length; i++)
			{
				RouteInterestPoint routeInterestPoint = array[i];
				if (routeInterestPoint.mEventType == RouteEvent.tEventType.EventStartFollowingRoad)
				{
					return true;
				}
			}
		}
		return false;
	}

	protected virtual void Release(bool fadeOut)
	{
		if (fadeOut)
		{
			FadeOut(yield: false, destroyObject: false, 0f);
		}
		if (DestroyOnRelease)
		{
			Destroy();
		}
		else
		{
			RemoveFromWorld();
		}
	}

	public bool HasAnyOccupants()
	{
		Sim[] occupants = Occupants;
		int num = occupants.Length;
		if (num == 0 || (num == 1 && occupants[0] == null))
		{
			return false;
		}
		return true;
	}

	public static ParkingSpace GetReservedParkingSpace(ParkingSpace[] parkingSpaces, IUsesParkingSpace vehicle)
	{
		foreach (ParkingSpace parkingSpace in parkingSpaces)
		{
			if (parkingSpace.ReservedVehicle == vehicle)
			{
				return parkingSpace;
			}
		}
		return null;
	}

	public static ParkingSpace GetClosestUnreservedParkingSpace(ParkingSpace[] parkingSpaces, IUsesParkingSpace vehicle)
	{
		ParkingSpace result = null;
		float num = float.MaxValue;
		bool flag = vehicle is FireEngine;
		bool flag2 = vehicle is FoodTruckBase;
		foreach (ParkingSpace parkingSpace in parkingSpaces)
		{
			if (parkingSpace.ReservedVehicle == null && parkingSpace.GetParkedVehicle() == null && (flag || !(parkingSpace is LargeParkingSpace)) && (flag2 || !(parkingSpace is WideParkingSpace)))
			{
				float num2 = (parkingSpace.Position - vehicle.Position).LengthSqr();
				if (num2 < num)
				{
					result = parkingSpace;
					num = num2;
				}
			}
		}
		return result;
	}

	protected abstract void TurnHeadlightsOff();

	protected abstract void TurnHeadlightsOn();

	protected virtual bool ShouldTurnHeadlightsOn()
	{
		if (Driver == null)
		{
			return false;
		}
		return IsValidTimeToTurnHeadlightsOn();
	}

	protected bool IsValidTimeToTurnHeadlightsOn()
	{
		float endHour = World.GetSunriseTime() + Car.kCarHeadlightOffSunriseTimeDelta;
		float startHour = World.GetSunsetTime() + Car.kCarHeadlightOnSunsetTimeDelta;
		if (SimClock.IsTimeBetweenTimes(startHour, endHour))
		{
			return true;
		}
		return false;
	}

	public void UpdateHeadlights()
	{
		if (ShouldTurnHeadlightsOn())
		{
			TurnHeadlightsOn();
		}
		else
		{
			TurnHeadlightsOff();
		}
	}

	public virtual void OnRouteFinished(Route r, bool routeSuccess, bool atDestination)
	{
		if (SeasonsManager.Enabled && routeSuccess)
		{
			float routeLength = r.GetRouteLength();
			SeasonsManager.OnVehicleRouteFinished(routeLength);
		}
	}

	public virtual void PostScriptAdaptorRoute()
	{
		DestroyTireEffectHelper();
		DestroyHoverEffectHelper();
	}

	protected void NotifySelectVehicleInteractionOnRouteFinished(Route r, bool routeSuccess, bool atDestination, Sim driver)
	{
		if (driver.CurrentInteraction is Sim.ISelectVehicleInteraction selectVehicleInteraction)
		{
			selectVehicleInteraction.OnRouteFinished(r, routeSuccess, atDestination);
		}
	}

	public virtual void OnRouteStarted()
	{
		SetCarSpeed(CarSpeed);
		SetCarAcceleration(CarAcceleration);
		CreateTireEffectHelper();
		CreateHoverEffectHelper();
	}

	public virtual void PlaceAt(Vector3 carPos, Vector3 carFwd, Sim sim)
	{
		PlaceVehicleAt(carPos, carFwd);
	}

	protected void PlaceVehicleAt(Vector3 carPos, Vector3 carFwd)
	{
		if (InWorld)
		{
			if (Parent != null)
			{
				SetOpacity(0f, 0f);
				UnParent();
				SetPosition(carPos);
				SetForward(carFwd);
				FadeIn(yield: false);
			}
			else
			{
				SetPosition(carPos);
				SetForward(carFwd);
			}
		}
		else
		{
			SetPosition(carPos);
			SetForward(carFwd);
			AddToWorld();
			World.AddObjectToScene(ObjectId);
			FadeIn(yield: false);
		}
		UpdateHeadlights();
	}

	public static bool IsValidLotToPlace(Lot lotToTest)
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		if (lotToTest != null && lotToTest.Household == null)
		{
			if (selectedActor != null)
			{
				Household household = selectedActor.Household;
				if (household != null)
				{
					RealEstateManager realEstateManager = household.RealEstateManager;
					if (realEstateManager != null && realEstateManager.FindProperty(lotToTest) != null)
					{
						return true;
					}
				}
			}
			if (!GameStates.IsBuildBuyLikeState)
			{
				return World.IsEditInGameFromWBMode();
			}
			return true;
		}
		if (selectedActor != null)
		{
			if (selectedActor.CareerManager != null && selectedActor.CareerManager.Occupation is InteriorDesigner interiorDesigner && interiorDesigner.HasJobAtLot(lotToTest))
			{
				return true;
			}
			return lotToTest == selectedActor.LotHome;
		}
		return true;
	}

	public void SetCarSpeed(float speed)
	{
		Route.SetCarSpeed(ObjectId, speed);
	}

	public void SetCarAcceleration(float acceleration)
	{
		Route.SetCarAcceleration(ObjectId, acceleration);
	}

	public void SetCarSoundSpec(RouteSoundSpec carSoundSpec)
	{
		Route.SetRouteSoundSpec(ObjectId, carSoundSpec);
	}

	public override int GetLookAtInterestingness(Sim watcher)
	{
		if (CarRoutingComponent != null && CarRoutingComponent.IsRouting)
		{
			return kLookAtInterestingnessWhenMoving;
		}
		return kLookAtInterestingnessWhenNotMoving;
	}

	protected abstract bool ValidAgeToUse(SimDescription desc, bool bIgnoreCanDrive);

	protected virtual uint BaseFadePriority()
	{
		return 0u;
	}

	public bool IsOwnershipMeaningful(Sim a)
	{
		if (!ValidAgeToUse(a.SimDescription, bIgnoreCanDrive: true))
		{
			return false;
		}
		if (this is WindSurfboard || this is IBoatNotUsuallyUsedForTransportation)
		{
			return true;
		}
		List<Sim> sims = a.Household.Sims;
		foreach (Sim item in sims)
		{
			if (item != a && ValidAgeToUse(item.SimDescription, bIgnoreCanDrive: true))
			{
				return true;
			}
		}
		Vehicle reservedVehicle = a.GetReservedVehicle();
		if (reservedVehicle != null && reservedVehicle != this)
		{
			return true;
		}
		int num = 0;
		SimDescription simDescription = a.SimDescription;
		List<Vehicle> list = a.Inventory.FindAll<Vehicle>(checkInUse: false);
		foreach (Vehicle item2 in list)
		{
			if (item2.ValidAgeToUse(simDescription, bIgnoreCanDrive: true))
			{
				num++;
			}
			if (num >= 2)
			{
				return true;
			}
		}
		Vehicle[] objects = a.LotHome.GetObjects<Vehicle>();
		Vehicle[] array = objects;
		foreach (Vehicle vehicle in array)
		{
			if (vehicle.ValidAgeToUse(simDescription, bIgnoreCanDrive: true))
			{
				num++;
			}
			if (num >= 2)
			{
				return true;
			}
		}
		return false;
	}

	protected void GetSidewalkPositions(Sim sim, int numPositions, out Matrix44[] outMatrices)
	{
		GetPositionsInternal(sim, numPositions, out outMatrices, isBoat: false);
	}

	protected void GetShorelinePositions(Sim sim, int numPositions, out Vector3[] outVectors)
	{
		Matrix44[] outMatrices = null;
		outVectors = new Vector3[numPositions];
		GetPositionsInternal(sim, numPositions, out outMatrices, isBoat: true);
		int num = outMatrices.Length;
		for (int i = 0; i < num; i++)
		{
			ref Vector3 reference = ref outVectors[i];
			reference = outMatrices[i].pos.V3;
		}
	}

	private void GetPositionsInternal(Sim sim, int numPositions, out Matrix44[] outMatrices, bool isBoat)
	{
		outMatrices = new Matrix44[numPositions];
		ObjectGuid[] objIdsToIgnore = new ObjectGuid[1] { ObjectId };
		bool flag = false;
		Vector3 outPosition = Position;
		bool flag2 = false;
		Vector3[] posResults;
		Quaternion[] orientResults;
		if (isBoat)
		{
			Vector3 vector = Vector3.Invalid;
			if (sim.Posture is SittingInBoat { Container: Boat container })
			{
				vector = container.ForceGetOutStartPosition;
			}
			if (vector != Vector3.Invalid)
			{
				outPosition = vector;
			}
			else if (sim.RoutingComponent != null && sim.RoutingComponent.GetCurrentRouteAction() is FollowRouteAction { RouteKillType: FollowRouteAction.KillType.Success } followRouteAction)
			{
				uint numPaths = followRouteAction.RouteToBeFollowed.GetNumPaths();
				if (numPaths > 1)
				{
					outPosition = sim.Position;
					followRouteAction.RouteToBeFollowed.GetPathStartPoint(1u, ref outPosition);
				}
			}
			flag2 = World.FindPlacesToDisembarkOnShoreline(sim.Proxy, outPosition, (uint)numPositions, out posResults, out orientResults);
		}
		else
		{
			if (sim.RoutingComponent != null && sim.RoutingComponent.GetCurrentRouteAction() is FollowRouteAction { RouteKillType: FollowRouteAction.KillType.Success } followRouteAction2)
			{
				uint numPaths2 = followRouteAction2.RouteToBeFollowed.GetNumPaths();
				if (numPaths2 > 1)
				{
					outPosition = sim.Position;
					followRouteAction2.RouteToBeFollowed.GetPathStartPoint(1u, ref outPosition);
					flag = true;
				}
			}
			flag2 = World.FindPlacesOnRoad(null, objIdsToIgnore, outPosition, FindPlaceOnRoadOption.Sidewalk, (uint)numPositions, 1f, out posResults, out orientResults);
		}
		if (flag2)
		{
			if (numPositions > orientResults.Length)
			{
				for (int i = 0; i < numPositions; i++)
				{
					int num = i;
					if (i >= orientResults.Length)
					{
						num = orientResults.Length - 1;
					}
					ref Matrix44 reference = ref outMatrices[i];
					reference = orientResults[num].ToMatrix();
					outMatrices[i].pos = posResults[num].P4;
				}
			}
			else
			{
				for (int j = 0; j < numPositions; j++)
				{
					ref Matrix44 reference2 = ref outMatrices[j];
					reference2 = orientResults[j].ToMatrix();
					outMatrices[j].pos = posResults[j].P4;
				}
			}
		}
		else
		{
			for (int k = 0; k < numPositions; k++)
			{
				outMatrices[k].pos = outPosition.P4;
			}
		}
		if (flag)
		{
			outMatrices[0].pos = outPosition.P4;
		}
	}

	protected bool IsValidGetOutPosition(float posX, float posY, float posZ, float absAngle)
	{
		Lot lotAtPoint = LotManager.GetLotAtPoint(new Vector3(posX, posY, posZ));
		if (lotAtPoint == null || lotAtPoint.IsWorldLot)
		{
			return true;
		}
		return false;
	}

	public void ClearSimDescription(ulong mSimDescId)
	{
		if (mTimesSimHasUsedCar != null)
		{
			mTimesSimHasUsedCar.Remove(mSimDescId);
		}
	}

	public virtual MapTag CreateMapTag(Sim simOwner)
	{
		return new CarMapTag(this, simOwner);
	}

	public GameObjectRelationship GetNewRelationship(SimDescription simDesc)
	{
		if (simDesc.IsValid)
		{
			return new CarRelationship(simDesc, this);
		}
		return null;
	}

	private void OnStartupFogSnow()
	{
		if (SeasonsManager.Enabled && Parent is IVehicleContainer)
		{
			EnableFogSnow();
		}
		else
		{
			DisableFogSnow();
		}
	}

	private void EnableFogSnow()
	{
		World.ObjectSetVisualOverride(ObjectId, eVisualOverrideTypes.FrostedGlass, null);
		World.SetObjectSnow(ObjectId, bEnable: true);
	}

	private void DisableFogSnow()
	{
		World.ObjectRemoveVisualOverride(ObjectId, eVisualOverrideTypes.FrostedGlass);
		World.SetObjectSnow(ObjectId, bEnable: false);
	}

	public virtual void PlayGetInFXOnActor(Sim actor)
	{
	}

	public virtual void PlayGetOutFXOnActor(Sim actor)
	{
	}

	public static void ParsePurchasableVehicles()
	{
		XmlDbData xmlData = XmlDbData.ReadData("PurchasableVehicles");
		ParsePurchasableVehiclesData(xmlData, "CarData", ref ParkingSpace.sPurchasableVehicleInfo);
		ParsePurchasableVehiclesData(xmlData, "BoatData", ref MooringPost.sPurchasableVehicleInfo);
	}

	public static void ParsePurchasableVehiclesData(XmlDbData xmlData, string tableName, ref List<VehicleInfo> purchasableVehicleInfo)
	{
		xmlData.Tables.TryGetValue(tableName, out var value);
		foreach (XmlDbRow row in value.Rows)
		{
			row.TryGetEnum("ProductVersion", out var value2, ProductVersion.Undefined);
			if (!GameUtils.IsInstalled(value2))
			{
				continue;
			}
			VehicleInfo vehicleInfo = new VehicleInfo();
			vehicleInfo.MedatorName = row.GetString("MedatorName");
			vehicleInfo.ProdVersion = value2;
			vehicleInfo.ResKey = GlobalFunctions.CreateProductKey(vehicleInfo.MedatorName, value2);
			if (vehicleInfo.ResKey == ResourceKey.kInvalidResourceKey)
			{
				continue;
			}
			vehicleInfo.BuildBuyProd = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Object, vehicleInfo.ResKey);
			if (vehicleInfo.BuildBuyProd == null)
			{
				if (vehicleInfo.ProdVersion == ProductVersion.Store)
				{
				}
			}
			else
			{
				vehicleInfo.ThumbKey = new ThumbnailKey(vehicleInfo.BuildBuyProd.ProductResourceKey, ThumbnailSize.Medium, 0u, 0u);
				vehicleInfo.LocName = vehicleInfo.BuildBuyProd.CatalogName;
				vehicleInfo.Description = vehicleInfo.BuildBuyProd.Description;
				vehicleInfo.Cost = (int)vehicleInfo.BuildBuyProd.Price;
				purchasableVehicleInfo.Add(vehicleInfo);
			}
		}
	}

	private static VehicleInfo ShowBuyDialog(Sim sim, ISupportsBuyingVehicles target)
	{
		VehicleInfo result = null;
		List<ObjectPicker.RowInfo> list = new List<ObjectPicker.RowInfo>();
		List<VehicleInfo> purchasableVehicleInfo = target.GetPurchasableVehicleInfo();
		foreach (VehicleInfo item2 in purchasableVehicleInfo)
		{
			List<ObjectPicker.ColumnInfo> list2 = new List<ObjectPicker.ColumnInfo>();
			list2.Add(new ObjectPicker.ThumbAndTextColumn(item2.ThumbKey, item2.LocName, item2.Description));
			list2.Add(new ObjectPicker.MoneyColumn(item2.Cost));
			ObjectPicker.RowInfo item = new ObjectPicker.RowInfo(item2, list2);
			list.Add(item);
		}
		List<ObjectPicker.HeaderInfo> list3 = new List<ObjectPicker.HeaderInfo>();
		List<ObjectPicker.TabInfo> list4 = new List<ObjectPicker.TabInfo>();
		list3.Add(new ObjectPicker.HeaderInfo("Gameplay/Objects/Register/ShoppingRegister:BuyVehicleColumnName", "Gameplay/Objects/Register/ShoppingRegister:BuyVehicleColumnTooltip", 200));
		list3.Add(new ObjectPicker.HeaderInfo("Ui/Caption/Shopping/Cart:Price", "Ui/Tooltip/Shopping/Cart:Price"));
		list4.Add(new ObjectPicker.TabInfo("coupon", Localization.LocalizeString("Gameplay/Objects/Register/ShoppingRegister:AvailableVehicles"), list));
		List<ObjectPicker.RowInfo> list5 = SimplePurchaseDialog.Show(Localization.LocalizeString("Gameplay/Objects/Register/ShoppingRegister:BuyVehicleTitle"), sim.FamilyFunds, list4, list3, viewTypeToggle: true);
		if (list5 != null && list5.Count == 1)
		{
			result = list5[0].Item as VehicleInfo;
		}
		return result;
	}
}
