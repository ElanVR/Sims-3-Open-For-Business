using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.Elevator;
using Sims3.Gameplay.Objects.Fishing;
using Sims3.Gameplay.Objects.Gardening;
using Sims3.Gameplay.Objects.Island;
using Sims3.Gameplay.Objects.Vehicles;
using Sims3.Gameplay.Opportunities;
using Sims3.Gameplay.Passport;
using Sims3.Gameplay.Pools;
using Sims3.Gameplay.RealEstate;
using Sims3.Gameplay.Seasons;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Tasks;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.Core;

public class LotManager
{
	[Persistable(false)]
	internal class RunStuckCheckHelper
	{
		private const uint kMaxAttempts = 3u;

		private const int kWorldRouteOffset = 2;

		private ulong mSimId;

		private Vector3 mLocation;

		private uint mAttempt;

		private static Vector3[] kDirections = new Vector3[4]
		{
			new Vector3(1f, 0f, 0f),
			new Vector3(0f, 0f, 1f),
			new Vector3(-1f, 0f, 0f),
			new Vector3(0f, 0f, -1f)
		};

		private RunStuckCheckHelper(ulong simId, Vector3 loc, uint attempt)
		{
			mSimId = simId;
			mLocation = loc;
			mAttempt = attempt;
		}

		internal static void Init(Sim sim)
		{
			if (sim != null && sim.SimDescription != null)
			{
				CreateAlarm(sim, 1u);
			}
		}

		private static void CreateAlarm(Sim sim, uint attempt)
		{
			RunStuckCheckHelper runStuckCheckHelper = new RunStuckCheckHelper(sim.SimDescription.SimDescriptionId, sim.Position, attempt);
			AlarmManager.Global.AddAlarm(RandomUtil.GetFloat(20f, 60f), TimeUnit.Minutes, runStuckCheckHelper.Execute, $"RunStuckCheck(#{attempt}:{sim.FullName}", AlarmType.NeverPersisted, sim);
		}

		private void Execute()
		{
			SimDescription simDescription = SimDescription.Find(mSimId);
			if (simDescription != null)
			{
				Sim createdSim = simDescription.CreatedSim;
				if (createdSim != null)
				{
					RunStuckCheck(createdSim);
				}
			}
		}

		private void RunStuckCheck(Sim sim)
		{
			Lot lotCurrent = sim.LotCurrent;
			if (lotCurrent == Household.ActiveHouseholdLot || sim.Position != mLocation || sim.SimInRabbitHolePosture)
			{
				return;
			}
			int num = 0;
			if (lotCurrent.IsWorldLot)
			{
				if (sim.IsSelectable)
				{
					Vector3 forwardVector = sim.ForwardVector;
					Vector3 position = sim.Position;
					Vector3[] array = kDirections;
					foreach (Vector3 v in array)
					{
						Quaternion q = Quaternion.MakeFromForwardVector(forwardVector);
						Vector3 vector = Quaternion.VRotate(q, v);
						Vector3 destPosition = position + 2f * vector;
						Route route = sim.CreateRoute();
						if (route.PlanToPoint(destPosition).Succeeded())
						{
							return;
						}
						num++;
					}
				}
			}
			else
			{
				for (int j = 0; j < Sim.kNumberOfPlanAttemptsForStuckSim; j++)
				{
					Vector3 randomPosition = lotCurrent.GetRandomPosition(false, true, TerrainType.WorldTerrain | TerrainType.WorldSea | TerrainType.LotTerrain);
					if (!(randomPosition == Vector3.Invalid))
					{
						Route route2 = sim.CreateRoute();
						if (route2.PlanToPoint(randomPosition).Succeeded())
						{
							return;
						}
						num++;
					}
				}
			}
			if (mAttempt >= 3)
			{
				sim.SetObjectToReset();
			}
			else
			{
				CreateAlarm(sim, mAttempt + 1);
			}
		}
	}

	private delegate void EventDelegate(object sender, EventArgs args);

	private class OnLotDisplayLevelUpEventArgs : EventArgs
	{
		public ulong LotId;

		public OnLotDisplayLevelUpEventArgs(ulong lotId)
		{
			LotId = lotId;
		}
	}

	private class OnLotDisplayLevelDownEventArgs : EventArgs
	{
		public ulong LotId;

		public OnLotDisplayLevelDownEventArgs(ulong lotId)
		{
			LotId = lotId;
		}
	}

	private class OnAllLotsDisplayLevelUpEventArgs : EventArgs
	{
	}

	private class OnAllLotsDisplayLevelDownEventArgs : EventArgs
	{
	}

	public class ActiveLotChangedArgs : EventArgs
	{
		private readonly Lot mOldActiveLot;

		private readonly Lot mNewActiveLot;

		private readonly bool mUpdateCamera;

		public Lot OldActiveLot => mOldActiveLot;

		public Lot NewActiveLot => mNewActiveLot;

		public bool UpdateCamera => mUpdateCamera;

		public ActiveLotChangedArgs(Lot oldActiveLot, Lot newActiveLot, bool updateCamera)
		{
			mOldActiveLot = oldActiveLot;
			mNewActiveLot = newActiveLot;
			mUpdateCamera = updateCamera;
		}
	}

	public delegate void ActiveLotChangedHandler(object sender, ActiveLotChangedArgs e);

	public delegate bool LotPredicate(Lot lot);

	public const ulong kWorldLotId = ulong.MaxValue;

	public const ulong kLotIllegalId = 0uL;

	public const int kLevelGround = 0;

	public const int kLevelIllegal = int.MaxValue;

	public const int kMaxFloorLevel = 5;

	public const int kRoomIdOutside = 0;

	public const int kRoomIdOutOfLot = -1;

	[TunableComment("The number of days between changing teen hangouts")]
	[Tunable]
	private static float kNumDaysToChangeTeenHangout = 21f;

	[TunableComment("Scoring multiplier for interactions for teens to go to the teen hangout lot")]
	[Tunable]
	private static float kTeenHangoutAdvertisingMultiplier = 10f;

	[Tunable]
	[TunableComment("Range: [0,100] Chance for teen to learn about teen hangout lot when chatting with another teen in person or on the phone.")]
	public static int kChanceToLearnTeenHangoutWhenChatting = 10;

	[Tunable]
	[TunableComment("Hour of day community lots will be cleaned up each day.")]
	private static float kVenueCleanupTime = 3f;

	public static List<AlarmManager> sDebugDestroyedAlarmManagers = new List<AlarmManager>();

	public static bool sDebugShowLotLocalizationKeys = false;

	private static PairedListDictionary<ulong, DateAndTime> sVenuesThatShowClosingTNS = null;

	[Persistable(false)]
	private static AlarmHandle sTeenHangoutAlarm = AlarmHandle.kInvalidHandle;

	[PersistableStatic]
	private static ulong sTeenHangoutLotId;

	[PersistableStatic]
	private static DateAndTime sTeenHangoutWhenChosen;

	[Persistable(false)]
	private static AlarmHandle sVenueMaintenanceAlarm = AlarmHandle.kInvalidHandle;

	[PersistableStatic]
	private static GardeningMetaObject sGardeningMetaObject;

	[PersistableStatic]
	private static HomeMetaObject sHomeMetaObject;

	[PersistableStatic]
	private static WorkMetaObject sWorkMetaObject;

	[PersistableStatic(false)]
	private static Ocean sOceanObject;

	[Persistable(false)]
	private static AlarmHandle sLocationBasedOpportunitiesAlarm = AlarmHandle.kInvalidHandle;

	public static bool sAlwaysAllowUserToMoveObjects;

	private static LotManager sLotManager;

	private static Dictionary<Type, EventDelegate> sEventList;

	private static Dictionary<ulong, Lot> sLots;

	private static List<Sim> sActorList = new List<Sim>();

	private static Lot sWorldLot = null;

	private static Lot sActiveLot = null;

	private static Lot sFocusLot = null;

	private static Lot sActiveLotPending = null;

	private static bool sActiveLotLocked = false;

	public static Lot sActiveBuildBuyLot = null;

	private static ObjectGuid sAllLotsDisplayLevelTaskId;

	private static bool sAutoGameSpeedEnabled = false;

	public static bool sWorldHasDiveLots = false;

	public static bool sIsBuildBuyModeOn = false;

	private static int sIndentCnt = 0;

	private static StringBuilder sIndentString = new StringBuilder("");

	private static bool mLevelsUp;

	private static Comparison<Lot> HabitableLotComparer = (Lot lot1, Lot lot2) => lot1.Cost - lot2.Cost;

	[PersistableStatic]
	private static uint sWallsViewMode = 302u;

	[PersistableStatic]
	private static uint sGridDisplayMode = 401u;

	private static bool sFamilyFundsDisabled = false;

	private static bool sDisplayLotTooltip = false;

	[CompilerGenerated]
	private static Comparison<Lot> <>9__CachedAnonymousMethodDelegate1;

	public static float NumDaysToChangeTeenHangout => kNumDaysToChangeTeenHangout;

	public static float TeenHangoutAdvertisingMultiplier => kTeenHangoutAdvertisingMultiplier;

	public static Lot TeenHangout => GetLot(sTeenHangoutLotId);

	public static Ocean OceanObject => sOceanObject;

	public static IList<Sim> Actors => sActorList;

	public static Dictionary<ulong, Lot>.ValueCollection Lots => sLots.Values;

	public static Lot ActiveLot
	{
		get
		{
			return sActiveLot;
		}
		set
		{
			SetActiveLot(value, updateCamera: true);
		}
	}

	public static Lot FocusLot
	{
		get
		{
			return sFocusLot;
		}
		set
		{
			if (value != sFocusLot)
			{
				sFocusLot = value;
				if (sFocusLot != null)
				{
					World.SetFocusLot(sFocusLot.LotId);
				}
				else
				{
					World.SetFocusLot(0uL);
				}
			}
		}
	}

	public static bool ActiveLotLocked => sActiveLotLocked;

	public static Lot ActiveLotPending => sActiveLotPending;

	public static ICollection AllLots => sLots.Values;

	public static ICollection AllLotsWithoutCommonExceptions
	{
		get
		{
			List<Lot> list = new List<Lot>();
			foreach (Lot allLot in AllLots)
			{
				if (!allLot.IsWorldLot && !allLot.IsCommunityLotOfType(CommercialLotSubType.kEP10_Diving) && !allLot.IsHouseboatLot() && !UnchartedIslandMarker.IsUnchartedIsland(allLot))
				{
					list.Add(allLot);
				}
			}
			return list;
		}
	}

	public static List<Lot> AllHabitableShellLots
	{
		get
		{
			List<Lot> list = new List<Lot>();
			foreach (Lot allLot in AllLots)
			{
				if (allLot.HasVirtualResidentialSlots)
				{
					list.Add(allLot);
				}
			}
			list.Sort(HabitableLotComparer);
			return list;
		}
	}

	public static bool DisplayLotTooltip => sDisplayLotTooltip;

	public static event ActiveLotChangedHandler ActiveLotChanged;

	public static event VoidEventHandler EnteringBuildBuyMode;

	public static event VoidEventHandler ExitingBuildBuyMode;

	public static void InitTeenHangout()
	{
		float num = kNumDaysToChangeTeenHangout;
		if (sTeenHangoutLotId != 0)
		{
			num = Math.Max(1f, num - SimClock.ElapsedTime(TimeUnit.Days, sTeenHangoutWhenChosen));
		}
		else
		{
			ChooseNewTeenHangout();
		}
		sTeenHangoutAlarm = AlarmManager.Global.AddAlarmRepeating(num * 24f - SimClock.HoursPassedOfDay, TimeUnit.Hours, ChooseNewTeenHangout, kNumDaysToChangeTeenHangout, TimeUnit.Days, "Choose new Teen Hangout", AlarmType.NeverPersisted, null);
	}

	public static void ChooseNewTeenHangout()
	{
		List<Lot> list = new List<Lot>();
		foreach (Lot allLot in AllLots)
		{
			if (allLot.LotType == LotType.Commercial)
			{
				list.Add(allLot);
			}
		}
		if (list.Count > 0)
		{
			if (TeenHangout != null && list.Count > 1 && list.Contains(TeenHangout))
			{
				list.Remove(TeenHangout);
			}
			Lot randomObjectFromList = RandomUtil.GetRandomObjectFromList(list);
			sTeenHangoutLotId = randomObjectFromList.LotId;
			sTeenHangoutWhenChosen = SimClock.CurrentTime();
		}
		else
		{
			sTeenHangoutLotId = 0uL;
		}
	}

	public static void ShutdownTeenHangout()
	{
		AlarmManager.Global.RemoveAlarm(sTeenHangoutAlarm);
		sTeenHangoutAlarm = AlarmHandle.kInvalidHandle;
		sTeenHangoutLotId = 0uL;
	}

	public static void ShowTeenHangoutTNS(SimDescription simToShow)
	{
		Lot teenHangout = TeenHangout;
		if (teenHangout == null)
		{
			return;
		}
		string text = teenHangout.Name;
		if (string.IsNullOrEmpty(text))
		{
			text = teenHangout.Address;
		}
		if (!string.IsNullOrEmpty(text))
		{
			StyledNotification.Format format = new StyledNotification.Format(Localization.LocalizeString(simToShow.IsFemale, "Gameplay/Core/Lot:TeenHangoutTNS", text), StyledNotification.NotificationStyle.kSimTalking);
			Sim createdSim = simToShow.CreatedSim;
			if (createdSim != null)
			{
				format.mObject1 = createdSim.ObjectId;
			}
			else
			{
				format.mObject1Key = simToShow.GetThumbnailKey(ThumbnailSize.Medium, 0);
			}
			StyledNotification.Show(format);
		}
	}

	[ScoringFunction]
	public static float ScoreTeenHangoutForRabbitHole(Sim actor, InteractionObjectPair iop)
	{
		if (actor != null && actor.SimDescription.Age != CASAgeGenderFlags.Teen)
		{
			return 1f;
		}
		if (iop.Target is RabbitHole rabbitHole && rabbitHole.LotCurrent == TeenHangout)
		{
			return kTeenHangoutAdvertisingMultiplier;
		}
		return 1f;
	}

	[ScoringFunction]
	public static float ScoreTeenHangoutForLot(Sim actor, InteractionObjectPair iop)
	{
		if (actor != null && actor.SimDescription.Age != CASAgeGenderFlags.Teen)
		{
			return 1f;
		}
		if (iop.Target is Lot lot && lot == TeenHangout)
		{
			return kTeenHangoutAdvertisingMultiplier;
		}
		return 1f;
	}

	public static void InitVenueMaintenance()
	{
		sVenueMaintenanceAlarm = AlarmManager.Global.AddAlarmDay(kVenueCleanupTime, DaysOfTheWeek.All, CleanUpLotsAndInventories, "Global venue cleanup alarm", AlarmType.NeverPersisted, null);
		if (sGardeningMetaObject == null)
		{
			sGardeningMetaObject = new GardeningMetaObject();
			LoadSaveManager.GetGlobalObjectGroup()?.AttachObject(sGardeningMetaObject);
			Simulator.AddObject(sGardeningMetaObject);
		}
		if (sGardeningMetaObject != null)
		{
			Sims3.Gameplay.Autonomy.Autonomy.AddPublicMetaObject(sGardeningMetaObject);
		}
		if (sHomeMetaObject == null)
		{
			sHomeMetaObject = new HomeMetaObject();
			AttachMetaObject(sHomeMetaObject);
		}
		if (sHomeMetaObject != null)
		{
			Sims3.Gameplay.Autonomy.Autonomy.AddPublicMetaObject(sHomeMetaObject);
		}
		if (sWorkMetaObject == null)
		{
			sWorkMetaObject = new WorkMetaObject();
			AttachMetaObject(sWorkMetaObject);
		}
		if (sWorkMetaObject != null)
		{
			Sims3.Gameplay.Autonomy.Autonomy.AddPublicMetaObject(sWorkMetaObject);
		}
		if (sOceanObject == null)
		{
			sOceanObject = GlobalFunctions.CreateObjectOutOfWorld("OceanHelper") as Ocean;
			sOceanObject.SetHiddenFlags(HiddenFlags.Everything);
		}
		PondManager.OnStartup();
	}

	private static void AttachMetaObject(IMetaObject metaObject)
	{
		LoadSaveManager.GetGlobalObjectGroup()?.AttachObject(metaObject);
		Simulator.AddObject(metaObject);
	}

	public static void ShutdownVenueMaintenance()
	{
		AlarmManager.Global.RemoveAlarm(sVenueMaintenanceAlarm);
		sVenueMaintenanceAlarm = AlarmHandle.kInvalidHandle;
		if (sGardeningMetaObject != null)
		{
			RemoveMetaObject(sGardeningMetaObject);
			sGardeningMetaObject = null;
		}
		if (sHomeMetaObject != null)
		{
			RemoveMetaObject(sHomeMetaObject);
			sHomeMetaObject = null;
		}
		if (sWorkMetaObject != null)
		{
			RemoveMetaObject(sWorkMetaObject);
			sWorkMetaObject = null;
		}
		if (sOceanObject != null)
		{
			sOceanObject.Destroy();
			sOceanObject = null;
		}
		PondManager.OnShutdown();
	}

	private static void RemoveMetaObject(IMetaObject metaObject)
	{
		Sims3.Gameplay.Autonomy.Autonomy.RemovePublicMetaObject(metaObject);
		LoadSaveManager.GetGlobalObjectGroup()?.DetachObject(metaObject);
		metaObject.Destroy();
	}

	private static void CleanUpLotsAndInventories()
	{
		Sim activeActor = Sim.ActiveActor;
		foreach (Lot allLot in AllLots)
		{
			if ((!allLot.CanSimTreatAsHome(activeActor) && !allLot.IsControllable) || allLot.IsBaseCampLotType)
			{
				allLot.MagicallyCleanUp(!allLot.IsWorldLot);
				if (allLot.Household != null && allLot.Household.SharedFridgeInventory != null && allLot.Household.SharedFridgeInventory.Inventory != null)
				{
					allLot.Household.SharedFridgeInventory.Inventory.DestroyItems(bIgnoreInUse: false);
				}
			}
			else if (allLot.HasVirtualResidentialSlots)
			{
				allLot.MagicallyCleanUp(!allLot.IsWorldLot);
			}
			else
			{
				allLot.MagicallyChangeSeason();
			}
			if (!Bartending.IsBarVenue(allLot))
			{
				IVelvetRopes[] objects = allLot.GetObjects<IVelvetRopes>();
				foreach (IVelvetRopes velvetRopes in objects)
				{
					velvetRopes.NightlyCleanUp();
				}
			}
		}
		foreach (Sim actor in Actors)
		{
			if (!actor.IsSelectable)
			{
				actor.SeedNpcInventoryIfNeeded();
				actor.GrantVampireFruitToNpcVampires();
			}
			RunStuckCheckHelper.Init(actor);
		}
		MetaAutonomyManager.DecideTodaysHotSpotsAndDeadZones();
	}

	public static void InitLocationBasedOpportunities()
	{
		if (!GameUtils.IsOnVacation() && !Sims3.SimIFace.Environment.HasEditInGameModeSwitch)
		{
			sLocationBasedOpportunitiesAlarm = AlarmManager.Global.AddAlarmDay(OpportunityManager.kHourToChooseLocationBasedOpportunities, DaysOfTheWeek.Sunday, ChooseNewLocationBasedOpportunities, "Location based opportunities alarm", AlarmType.NeverPersisted, null);
		}
	}

	public static void ShutdownLocationBasedOpportunities()
	{
		AlarmManager.Global.RemoveAlarm(sLocationBasedOpportunitiesAlarm);
		sLocationBasedOpportunitiesAlarm = AlarmHandle.kInvalidHandle;
		OpportunityManager.sLocationBasedOpportunities.Clear();
	}

	private static void ChooseNewLocationBasedOpportunities()
	{
		if (OpportunityManager.sLocationBasedOpportunities.Count != 0)
		{
			Dictionary<OpportunityNames, ulong>.Enumerator enumerator = OpportunityManager.sLocationBasedOpportunities.GetEnumerator();
			while (enumerator.MoveNext())
			{
				Lot lot = GetLot(enumerator.Current.Value);
				if (lot != null)
				{
					if (!lot.CancelCurrentOpportunity())
					{
						OpportunityManager.sLocationBasedOpportunities.Remove(enumerator.Current.Key);
					}
				}
				else
				{
					OpportunityManager.sLocationBasedOpportunities.Remove(enumerator.Current.Key);
				}
				enumerator = OpportunityManager.sLocationBasedOpportunities.GetEnumerator();
			}
		}
		List<Opportunity> locationBasedOpportunityListCopy = OpportunityManager.GetLocationBasedOpportunityListCopy();
		List<Opportunity> list = new List<Opportunity>();
		List<Lot> list2 = new List<Lot>();
		int num = 0;
		while (num < OpportunityManager.kNumLocationBasedOpportunities)
		{
			Opportunity randomLocationOpportunity = OpportunityManager.GetRandomLocationOpportunity(locationBasedOpportunityListCopy, list);
			if (randomLocationOpportunity == null)
			{
				break;
			}
			locationBasedOpportunityListCopy.Remove(randomLocationOpportunity);
			if (randomLocationOpportunity.TargetWorldRequired == WorldName.Undefined || randomLocationOpportunity.TargetWorldRequired == GameUtils.GetCurrentWorld())
			{
				Lot lotTarget = OpportunityManager.GetLotTarget(randomLocationOpportunity, list2);
				if (lotTarget != null)
				{
					lotTarget.AddLocationBasedOpportunity(randomLocationOpportunity.EventDay, randomLocationOpportunity.EventStartTime, randomLocationOpportunity.EventEndTime, randomLocationOpportunity.Guid);
					list2.Add(lotTarget);
					list.Add(randomLocationOpportunity);
					num++;
				}
			}
		}
		if (Household.ActiveHousehold == null)
		{
			return;
		}
		foreach (Sim allActor in Household.ActiveHousehold.AllActors)
		{
			if (allActor.OpportunityManager != null && OpportunityManager.sLocationBasedOpportunities.ContainsKey(allActor.OpportunityManager.GetLastOpportunity(OpportunityCategory.Special)))
			{
				allActor.OpportunityManager.ClearLastOpportunity(OpportunityCategory.Special);
			}
		}
	}

	public static bool RoomIdIsOutside(int roomId)
	{
		if (roomId != 0)
		{
			return roomId == -1;
		}
		return true;
	}

	public static bool LightingRoomIdIsOutside(Vector3 position)
	{
		LotLocation location = default;
		World.GetLotLocation(position, ref location, eRoomDefinition.LightBlocking);
		return location.mRoom == 0;
	}

	public static bool RoomIdIsOutOfLot(int roomId)
	{
		return roomId == -1;
	}

	private static uint PortalLockedCallback(ulong lotId, ulong routingObjectId, ulong portalObjectId, short roomFrom, short roomTo, bool initialLockedSetting)
	{
		Lot lot = GetLot(lotId);
		if (lot == null)
		{
			return 0u;
		}
		ObjectGuid objectGuid = new ObjectGuid(routingObjectId);
		ObjectGuid objectGuid2 = new ObjectGuid(portalObjectId);
		return (uint)lot.OnPortalPathPlan(objectGuid.ObjectFromId<Sim>(), objectGuid2.ObjectFromId<GameObject>(), roomFrom, roomTo, initialLockedSetting);
	}

	public static bool DoorRoutingEventHandler(object sender, World.DoorRoutingEventArgs args)
	{
		return args.DoorObjId.ObjectFromId<Door>()?.AddRoutingEvent(args) ?? false;
	}

	public static bool ShouldDoorBeVisibleInLiveMode(object sender, World.HandToolEventArgs args)
	{
		Door door = args.ObjectId.ObjectFromId<Door>();
		if (door != null)
		{
			if (!door.HasVelvetRopes)
			{
				return door.IsVisibleInTombRoom();
			}
			return true;
		}
		return false;
	}

	public static bool OnRoutingEventHandler(object sender, World.OnRoutingEventArgs args)
	{
		GameObject gameObject = args.SimObjId.ObjectFromId<GameObject>();
		if (gameObject != null && !gameObject.HasBeenDestroyed)
		{
			RoutingComponent routingComponent = gameObject.RoutingComponent;
			if (routingComponent != null)
			{
				World.OnRouteEvent re = new World.OnRouteEvent(args);
				return routingComponent.RoutingDelegate(re);
			}
		}
		return false;
	}

	public static bool OnRoutingEvent_ObstaclesEncountered_Handler(object sender, World.OnRoutingEvent_ObstaclesEncountered_Args args)
	{
		GameObject gameObject = args.RoutingObjectId.ObjectFromId<GameObject>();
		if (gameObject != null)
		{
			RoutingComponent routingComponent = gameObject.RoutingComponent;
			if (routingComponent != null)
			{
				return routingComponent.RoutingEncounteredObstaclesDelegate(ref args.ObstacleIds, args.ForceReplan);
			}
		}
		return false;
	}

	public static void PreWorldLoad()
	{
		if (sLotManager == null)
		{
			sLotManager = new LotManager();
		}
		sLots = new Dictionary<ulong, Lot>();
		sEventList = new Dictionary<Type, EventDelegate>();
		sActorList.Clear();
		sWorldLot = AddLot(ulong.MaxValue, editable: false);
		ActiveLot = sWorldLot;
		sActiveLotPending = null;
		sActiveLotLocked = false;
		LoadSaveManager.ObjectGroupSaving += LoadSaveManager_ObjectGroupSaving;
		World.OnLotAddedEventHandler += OnWorldEvent;
		World.OnLotRemovedEventHandler += OnWorldEvent;
		World.OnLotTypeChangedEventHandler += OnLotTypeChanged;
		World.OnLotBoundsChangedEventHandler += OnLotBoundsChanged;
		World.OnObjectLotUpdateEventHandler += OnWorldEvent;
		World.OnObjectPendingDestructionEventHandler += OnWorldEvent;
		World.OnObjectVideoStoppedEventHandler += OnWorldEvent;
		World.OnObjectSoundMaterialUpdatedEventHandler += OnWorldEvent;
		World.HandToolAllowIntersectionCallback = (World.HandToolQueryEventHandler)Delegate.Combine(World.HandToolAllowIntersectionCallback, new World.HandToolQueryEventHandler(HandToolAllowIntersection));
		World.HandToolAllowUserPickupCallback = (World.HandToolQueryEventHandler)Delegate.Combine(World.HandToolAllowUserPickupCallback, new World.HandToolQueryEventHandler(HandToolAllowUserPickup));
		World.HandToolAllowPlacementCallback = (World.HandToolAllowPlacementEventHandler)Delegate.Combine(World.HandToolAllowPlacementCallback, new World.HandToolAllowPlacementEventHandler(HandToolAllowPlacement));
		World.HandToolAllowPlacementInSlotCallback = (World.HandToolQueryEventHandler)Delegate.Combine(World.HandToolAllowPlacementInSlotCallback, new World.HandToolQueryEventHandler(HandToolAllowPlacementInSlot));
		World.HandToolCanBeSoldCallback = (World.HandToolQueryEventHandler)Delegate.Combine(World.HandToolCanBeSoldCallback, new World.HandToolQueryEventHandler(HandToolCanBeSold));
		World.HandToolLetScriptRotateObjectCallback = (World.HandToolEventHandler)Delegate.Combine(World.HandToolLetScriptRotateObjectCallback, new World.HandToolEventHandler(HandToolLetScriptRotateObject));
		World.HandToolLetScriptChangeModelCallback = (World.HandToolEventHandler)Delegate.Combine(World.HandToolLetScriptChangeModelCallback, new World.HandToolEventHandler(HandToolLetScriptChangeModel));
		World.OnHandToolWallAdjacencyChangedCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolWallAdjacencyChangedCallback, new World.HandToolEventHandler(OnHandToolWallAdjacencyChanged));
		World.OnHandToolMovementCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolMovementCallback, new World.HandToolEventHandler(OnHandToolMovement));
		World.OnHandToolInvalidMovementCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolInvalidMovementCallback, new World.HandToolEventHandler(OnHandToolInvalidMovement));
		World.OnHandToolPickupCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolPickupCallback, new World.HandToolEventHandler(OnHandToolPickup));
		World.OnHandToolUnslottedCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolUnslottedCallback, new World.HandToolEventHandler(OnHandToolUnslotted));
		World.OnHandToolEditCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolEditCallback, new World.HandToolEventHandler(OnHandToolEdit));
		World.OnHandToolMovementInSlotCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolMovementInSlotCallback, new World.HandToolEventHandler(OnHandToolMovementInSlot));
		World.OnHandToolPlacementInSlotCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolPlacementInSlotCallback, new World.HandToolEventHandler(OnHandToolPlacementInSlot));
		World.OnHandToolRotatedCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolRotatedCallback, new World.HandToolEventHandler(OnHandToolRotated));
		World.OnHandToolSoldCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolSoldCallback, new World.HandToolEventHandler(OnHandToolSold));
		World.OnHandToolPlacementValidityChangedCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolPlacementValidityChangedCallback, new World.HandToolEventHandler(OnHandToolPlacementValidityChanged));
		World.OnHandToolPlacementModeChangedCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolPlacementModeChangedCallback, new World.HandToolEventHandler(OnHandToolPlacementModeChanged));
		World.DoesObjectHaveBuildBuyInteractionsCallback = (World.HandToolQueryEventHandler)Delegate.Combine(World.DoesObjectHaveBuildBuyInteractionsCallback, new World.HandToolQueryEventHandler(DoesObjectHaveBuildBuyInteractions));
		World.ShowBuildBuyInteractionsCallback = (World.HandToolEventHandler)Delegate.Combine(World.ShowBuildBuyInteractionsCallback, new World.HandToolEventHandler(ShowBuildBuyInteractions));
		World.OnFootprintChangedCallback = (World.FootprintEventHandler)Delegate.Combine(World.OnFootprintChangedCallback, new World.FootprintEventHandler(OnFootprintChanged));
		World.OnWallsChangedCallback = (World.WallsChangedEventHandler)Delegate.Combine(World.OnWallsChangedCallback, new World.WallsChangedEventHandler(OnWallsChanged));
		World.HandToolGetDepreciatedValueCallback = (World.HandToolGetDepreciatedValueEventHandler)Delegate.Combine(World.HandToolGetDepreciatedValueCallback, new World.HandToolGetDepreciatedValueEventHandler(HandToolGetDepreciatedValue));
		World.FamilyFundsQueryAvailableCallback = (World.FamilyFundsQueryAvailableEventHandler)Delegate.Combine(World.FamilyFundsQueryAvailableCallback, new World.FamilyFundsQueryAvailableEventHandler(FamilyFundsQueryAvailable));
		World.FamilyFundsMakeChangeCallback = (World.FamilyFundsMakeChangeEventHandler)Delegate.Combine(World.FamilyFundsMakeChangeCallback, new World.FamilyFundsMakeChangeEventHandler(FamilyFundsMakeChange));
		World.FamilyFundsCanBeChargedCallback = (World.FamilyFundsCanBeChargedEventHandler)Delegate.Combine(World.FamilyFundsCanBeChargedCallback, new World.FamilyFundsCanBeChargedEventHandler(FamilyFundsCanBeCharged));
		World.CanEyedropperPickObjectCallback = (World.CanEyedropperPickObjectEventHandler)Delegate.Combine(World.CanEyedropperPickObjectCallback, new World.CanEyedropperPickObjectEventHandler(CanEyedropperPickObject));
		World.IsIslandCounterCallback = (World.IsIslandCounterEventHandler)Delegate.Combine(World.IsIslandCounterCallback, new World.IsIslandCounterEventHandler(IsIslandCounter));
		World.DoesObjectBlockWallDragCallback = (World.DoesObjectBlockWallDragEventHandler)Delegate.Combine(World.DoesObjectBlockWallDragCallback, new World.DoesObjectBlockWallDragEventHandler(DoesObjectBlockWallDrag));
		World.DoorRoutingEventCallback = (World.DoorRoutingEventHandler)Delegate.Combine(World.DoorRoutingEventCallback, new World.DoorRoutingEventHandler(DoorRoutingEventHandler));
		World.ShouldDoorBeVisibleInLiveModeCallback = (World.ShouldDoorBeVisibleInLiveModeEventHandler)Delegate.Combine(World.ShouldDoorBeVisibleInLiveModeCallback, new World.ShouldDoorBeVisibleInLiveModeEventHandler(ShouldDoorBeVisibleInLiveMode));
		World.OnPortalLockedCallback += PortalLockedCallback;
		World.OnRoutingEventCallback = (World.OnRoutingEventHandler)Delegate.Combine(World.OnRoutingEventCallback, new World.OnRoutingEventHandler(OnRoutingEventHandler));
		World.OnRoutingEvent_ObstaclesEncountered_Callback = (World.OnRoutingEvent_ObstaclesEncountered_Handler)Delegate.Combine(World.OnRoutingEvent_ObstaclesEncountered_Callback, new World.OnRoutingEvent_ObstaclesEncountered_Handler(OnRoutingEvent_ObstaclesEncountered_Handler));
		World.OnBuildBuyFeedbackCallback = (EventHandler)Delegate.Combine(World.OnBuildBuyFeedbackCallback, new EventHandler(OnBuildBuyFeedback));
		World.OnHideAllBuildBuyFeedbackCallback = (EventHandler)Delegate.Combine(World.OnHideAllBuildBuyFeedbackCallback, new EventHandler(OnHideAllBuildBuyFeedback));
		LoadSaveManager.PreWorldBuilderSaveWorld += PreWorldBuilderSaveWorld;
		World.IsOkToTurnFaceToDestinationCallback = (World.IsOkToTurnFaceToDestinationEventHandler)Delegate.Combine(World.IsOkToTurnFaceToDestinationCallback, new World.IsOkToTurnFaceToDestinationEventHandler(IsOkToTurnFaceToDestination));
		World.ActiveSimIdCallback = (World.ActiveSimIdEventHandler)Delegate.Combine(World.ActiveSimIdCallback, new World.ActiveSimIdEventHandler(ActiveSimId));
		World.OnAddLotPostLoadCallback = (EventHandler)Delegate.Combine(World.OnAddLotPostLoadCallback, new EventHandler(PostLoadLot));
		ActiveLotChanged = (ActiveLotChangedHandler)Delegate.Combine(ActiveLotChanged, new ActiveLotChangedHandler(OnActiveLotChanged));
		World.OnLotLevelInfoChangeCallback = (EventHandler)Delegate.Combine(World.OnLotLevelInfoChangeCallback, new EventHandler(OnLotLevelInfoChanged));
		World.IsLotOwnedCallback = (World.IsLotOwnedEventHandler)Delegate.Combine(World.IsLotOwnedCallback, new World.IsLotOwnedEventHandler(IsLotOwned));
		World.HandToolGetObjectIdForCloneCallback = (World.HandToolGetObjectIdForCloneEventHandler)Delegate.Combine(World.HandToolGetObjectIdForCloneCallback, new World.HandToolGetObjectIdForCloneEventHandler(HandToolGetObjectIdForClone));
		World.HandToolCloneObjectCallback = (World.HandToolCloneObjectEventHandler)Delegate.Combine(World.HandToolCloneObjectCallback, new World.HandToolCloneObjectEventHandler(HandToolCloneObject));
		sWorldHasDiveLots = false;
	}

	private static uint[] GetWorldMetaData()
	{
		uint[] array = new uint[5];
		Sim[] objects = Queries.GetObjects<Sim>();
		array[0] = (uint)objects.Length;
		array[1] = (uint)Lots.Count;
		uint num = 0u;
		uint num2 = 0u;
		uint num3 = 0u;
		foreach (Lot lot in Lots)
		{
			if (lot.IsWorldLot)
			{
				array[1]--;
				continue;
			}
			switch (lot.LotType)
			{
			case LotType.Residential:
				num++;
				break;
			case LotType.Commercial:
				num2++;
				break;
			}
			if (lot.Household != null)
			{
				num3++;
			}
		}
		array[2] = num;
		array[3] = num2;
		array[4] = num3;
		return array;
	}

	public static void PostWorldLoad()
	{
		foreach (Lot allLot in AllLots)
		{
			allLot.PostWorldLoad();
		}
		SetAutoGameSpeed();
	}

	private static void PostLoadLot(object sender, EventArgs args)
	{
		if (args is World.AddLotPostLoadEventArgs e)
		{
			Lot lot = GetLot(e.LotId);
			if (lot != null)
			{
				lot.PostWorldLoad();
				lot.EnsureLotObjects();
			}
		}
	}

	private static bool IsLotOwned(object sender, EventArgs args)
	{
		if (args is World.IsLotOwnedEventArgs e)
		{
			Lot lot = GetLot(e.LotId);
			if (lot != null && lot.Household != null)
			{
				return lot.Household.NumMembers > 0;
			}
		}
		return false;
	}

	private static ObjectGuid HandToolGetObjectIdForClone(ObjectGuid objectId)
	{
		IOverrideHandToolCloneObject overrideHandToolCloneObject = objectId.ObjectFromId<IOverrideHandToolCloneObject>();
		if (overrideHandToolCloneObject != null)
		{
			IGameObject gameObject = overrideHandToolCloneObject.HandToolGetObjectForClone();
			if (gameObject != null)
			{
				return gameObject.ObjectId;
			}
		}
		return objectId;
	}

	private static ObjectGuid HandToolCloneObject(ObjectGuid objectId)
	{
		IOverrideHandToolCloneObject overrideHandToolCloneObject = objectId.ObjectFromId<IOverrideHandToolCloneObject>();
		if (overrideHandToolCloneObject != null)
		{
			IGameObject gameObject = overrideHandToolCloneObject.HandToolCloneObject();
			if (gameObject != null)
			{
				return gameObject.ObjectId;
			}
		}
		return ObjectGuid.InvalidObjectGuid;
	}

	private static void LoadSaveManager_ObjectGroupSaving(IScriptObjectGroup group)
	{
		Lot value;
		if (group.Id == World.GlobalObjectManagerId.Value)
		{
			sLots.TryGetValue(ulong.MaxValue, out value);
		}
		else
		{
			sLots.TryGetValue(group.Id, out value);
		}
		value?.AttachSaveGroup(group);
	}

	public static void Shutdown()
	{
		ActiveLotChanged = (ActiveLotChangedHandler)Delegate.Remove(ActiveLotChanged, new ActiveLotChangedHandler(OnActiveLotChanged));
		World.OnLotLevelInfoChangeCallback = (EventHandler)Delegate.Remove(World.OnLotLevelInfoChangeCallback, new EventHandler(OnLotLevelInfoChanged));
		World.OnLotAddedEventHandler -= OnWorldEvent;
		World.OnLotRemovedEventHandler -= OnWorldEvent;
		World.OnLotTypeChangedEventHandler -= OnLotTypeChanged;
		World.OnLotBoundsChangedEventHandler -= OnLotBoundsChanged;
		World.OnObjectLotUpdateEventHandler -= OnWorldEvent;
		World.OnObjectPendingDestructionEventHandler -= OnWorldEvent;
		World.OnObjectVideoStoppedEventHandler -= OnWorldEvent;
		World.OnObjectSoundMaterialUpdatedEventHandler -= OnWorldEvent;
		World.HandToolAllowIntersectionCallback = (World.HandToolQueryEventHandler)Delegate.Remove(World.HandToolAllowIntersectionCallback, new World.HandToolQueryEventHandler(HandToolAllowIntersection));
		World.HandToolAllowUserPickupCallback = (World.HandToolQueryEventHandler)Delegate.Remove(World.HandToolAllowUserPickupCallback, new World.HandToolQueryEventHandler(HandToolAllowUserPickup));
		World.HandToolAllowPlacementCallback = (World.HandToolAllowPlacementEventHandler)Delegate.Remove(World.HandToolAllowPlacementCallback, new World.HandToolAllowPlacementEventHandler(HandToolAllowPlacement));
		World.HandToolAllowPlacementInSlotCallback = (World.HandToolQueryEventHandler)Delegate.Remove(World.HandToolAllowPlacementInSlotCallback, new World.HandToolQueryEventHandler(HandToolAllowPlacementInSlot));
		World.HandToolCanBeSoldCallback = (World.HandToolQueryEventHandler)Delegate.Remove(World.HandToolCanBeSoldCallback, new World.HandToolQueryEventHandler(HandToolCanBeSold));
		World.HandToolLetScriptRotateObjectCallback = (World.HandToolEventHandler)Delegate.Remove(World.HandToolLetScriptRotateObjectCallback, new World.HandToolEventHandler(HandToolLetScriptRotateObject));
		World.HandToolLetScriptChangeModelCallback = (World.HandToolEventHandler)Delegate.Remove(World.HandToolLetScriptChangeModelCallback, new World.HandToolEventHandler(HandToolLetScriptChangeModel));
		World.OnHandToolWallAdjacencyChangedCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolWallAdjacencyChangedCallback, new World.HandToolEventHandler(OnHandToolWallAdjacencyChanged));
		World.OnHandToolMovementCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolMovementCallback, new World.HandToolEventHandler(OnHandToolMovement));
		World.OnHandToolInvalidMovementCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolInvalidMovementCallback, new World.HandToolEventHandler(OnHandToolInvalidMovement));
		World.OnHandToolPickupCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolPickupCallback, new World.HandToolEventHandler(OnHandToolPickup));
		World.OnHandToolUnslottedCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolUnslottedCallback, new World.HandToolEventHandler(OnHandToolUnslotted));
		World.OnHandToolEditCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolEditCallback, new World.HandToolEventHandler(OnHandToolEdit));
		World.OnHandToolMovementInSlotCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolMovementInSlotCallback, new World.HandToolEventHandler(OnHandToolMovementInSlot));
		World.OnHandToolPlacementInSlotCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolPlacementInSlotCallback, new World.HandToolEventHandler(OnHandToolPlacementInSlot));
		World.OnHandToolRotatedCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolRotatedCallback, new World.HandToolEventHandler(OnHandToolRotated));
		World.OnHandToolSoldCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolSoldCallback, new World.HandToolEventHandler(OnHandToolSold));
		World.OnHandToolPlacementValidityChangedCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolPlacementValidityChangedCallback, new World.HandToolEventHandler(OnHandToolPlacementValidityChanged));
		World.OnHandToolPlacementModeChangedCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolPlacementModeChangedCallback, new World.HandToolEventHandler(OnHandToolPlacementModeChanged));
		World.DoesObjectHaveBuildBuyInteractionsCallback = (World.HandToolQueryEventHandler)Delegate.Remove(World.DoesObjectHaveBuildBuyInteractionsCallback, new World.HandToolQueryEventHandler(DoesObjectHaveBuildBuyInteractions));
		World.ShowBuildBuyInteractionsCallback = (World.HandToolEventHandler)Delegate.Remove(World.ShowBuildBuyInteractionsCallback, new World.HandToolEventHandler(ShowBuildBuyInteractions));
		World.OnFootprintChangedCallback = (World.FootprintEventHandler)Delegate.Remove(World.OnFootprintChangedCallback, new World.FootprintEventHandler(OnFootprintChanged));
		World.HandToolGetDepreciatedValueCallback = (World.HandToolGetDepreciatedValueEventHandler)Delegate.Remove(World.HandToolGetDepreciatedValueCallback, new World.HandToolGetDepreciatedValueEventHandler(HandToolGetDepreciatedValue));
		World.FamilyFundsQueryAvailableCallback = (World.FamilyFundsQueryAvailableEventHandler)Delegate.Remove(World.FamilyFundsQueryAvailableCallback, new World.FamilyFundsQueryAvailableEventHandler(FamilyFundsQueryAvailable));
		World.FamilyFundsMakeChangeCallback = (World.FamilyFundsMakeChangeEventHandler)Delegate.Remove(World.FamilyFundsMakeChangeCallback, new World.FamilyFundsMakeChangeEventHandler(FamilyFundsMakeChange));
		World.FamilyFundsCanBeChargedCallback = (World.FamilyFundsCanBeChargedEventHandler)Delegate.Remove(World.FamilyFundsCanBeChargedCallback, new World.FamilyFundsCanBeChargedEventHandler(FamilyFundsCanBeCharged));
		World.CanEyedropperPickObjectCallback = (World.CanEyedropperPickObjectEventHandler)Delegate.Remove(World.CanEyedropperPickObjectCallback, new World.CanEyedropperPickObjectEventHandler(CanEyedropperPickObject));
		World.IsIslandCounterCallback = (World.IsIslandCounterEventHandler)Delegate.Remove(World.IsIslandCounterCallback, new World.IsIslandCounterEventHandler(IsIslandCounter));
		World.DoesObjectBlockWallDragCallback = (World.DoesObjectBlockWallDragEventHandler)Delegate.Remove(World.DoesObjectBlockWallDragCallback, new World.DoesObjectBlockWallDragEventHandler(DoesObjectBlockWallDrag));
		World.DoorRoutingEventCallback = (World.DoorRoutingEventHandler)Delegate.Remove(World.DoorRoutingEventCallback, new World.DoorRoutingEventHandler(DoorRoutingEventHandler));
		World.OnRoutingEventCallback = (World.OnRoutingEventHandler)Delegate.Remove(World.OnRoutingEventCallback, new World.OnRoutingEventHandler(OnRoutingEventHandler));
		World.OnRoutingEvent_ObstaclesEncountered_Callback = (World.OnRoutingEvent_ObstaclesEncountered_Handler)Delegate.Remove(World.OnRoutingEvent_ObstaclesEncountered_Callback, new World.OnRoutingEvent_ObstaclesEncountered_Handler(OnRoutingEvent_ObstaclesEncountered_Handler));
		World.OnBuildBuyFeedbackCallback = (EventHandler)Delegate.Remove(World.OnBuildBuyFeedbackCallback, new EventHandler(OnBuildBuyFeedback));
		World.OnHideAllBuildBuyFeedbackCallback = (EventHandler)Delegate.Remove(World.OnHideAllBuildBuyFeedbackCallback, new EventHandler(OnHideAllBuildBuyFeedback));
		LoadSaveManager.PreWorldBuilderSaveWorld -= PreWorldBuilderSaveWorld;
		World.IsOkToTurnFaceToDestinationCallback = (World.IsOkToTurnFaceToDestinationEventHandler)Delegate.Remove(World.IsOkToTurnFaceToDestinationCallback, new World.IsOkToTurnFaceToDestinationEventHandler(IsOkToTurnFaceToDestination));
		World.ActiveSimIdCallback = (World.ActiveSimIdEventHandler)Delegate.Remove(World.ActiveSimIdCallback, new World.ActiveSimIdEventHandler(ActiveSimId));
		World.OnAddLotPostLoadCallback = (EventHandler)Delegate.Remove(World.OnAddLotPostLoadCallback, new EventHandler(PostLoadLot));
		World.IsLotOwnedCallback = (World.IsLotOwnedEventHandler)Delegate.Remove(World.IsLotOwnedCallback, new World.IsLotOwnedEventHandler(IsLotOwned));
		ActiveLot = null;
		sActiveLotPending = null;
		sActiveLotLocked = false;
		sWorldLot.Dispose();
		sWorldLot = null;
		sEventList = null;
		ulong[] array = new ulong[sLots.Keys.Count];
		sLots.Keys.CopyTo(array, 0);
		for (int i = 0; i < array.Length; i++)
		{
			RemoveLot(array[i]);
		}
		sLots = null;
		sActorList.Clear();
		sLotManager = null;
		foreach (AlarmManager sDebugDestroyedAlarmManager in sDebugDestroyedAlarmManagers)
		{
			sDebugDestroyedAlarmManager.OnShutdown();
		}
		sDebugDestroyedAlarmManagers = new List<AlarmManager>();
	}

	[Conditional("LOT_MANAGER_LOG_ENABLED")]
	public static void Log(string message)
	{
	}

	[Conditional("LOT_MANAGER_LOG_ENABLED")]
	public static void LogQueueEntry(string message)
	{
	}

	[Conditional("LOT_MANAGER_LOG_ENABLED")]
	public static void LogLotDebug(string message)
	{
	}

	[Conditional("LOT_MANAGER_LOG_ENABLED")]
	public static void LogLotDebugEnter(string message)
	{
		sIndentCnt++;
		sIndentString.Append("  ");
	}

	[Conditional("LOT_MANAGER_LOG_ENABLED")]
	public static void LogLotDebugExit(string message)
	{
		sIndentCnt--;
		sIndentString.Remove(sIndentString.Length - 2, 2);
	}

	public static void LogDumpAll()
	{
		foreach (KeyValuePair<ulong, Lot> sLot in sLots)
		{
			Lot value = sLot.Value;
			if (value != null)
			{
				value.LogDumpSummary();
				value.LogDumpDetails();
			}
		}
	}

	public static void SetActiveLot(Lot newLot, bool updateCamera)
	{
		if (sActiveLotLocked)
		{
			sActiveLotPending = newLot;
		}
		else if (newLot != sActiveLot)
		{
			Lot oldActiveLot = sActiveLot;
			sActiveLot = newLot;
			if (sActiveLot != null)
			{
				World.SetActiveLot(sActiveLot.LotId);
			}
			else
			{
				World.SetActiveLot(0uL);
			}
			if (ActiveLotChanged != null)
			{
				ActiveLotChanged(null, new ActiveLotChangedArgs(oldActiveLot, sActiveLot, updateCamera));
			}
		}
	}

	public static void LockActiveLot(Lot lot)
	{
		if (sActiveLotLocked)
		{
			if (lot == ActiveLot)
			{
				return;
			}
			UnlockActiveLot();
		}
		sActiveLotPending = ActiveLot;
		ActiveLot = lot;
		sActiveLotLocked = true;
	}

	public static void UnlockActiveLot()
	{
		sActiveLotLocked = false;
		ActiveLot = sActiveLotPending;
		sActiveLotPending = null;
	}

	public static void OnActiveLotChanged(object sender, ActiveLotChangedArgs e)
	{
		Lot oldActiveLot = e.OldActiveLot;
		Lot newActiveLot = e.NewActiveLot;
		if (oldActiveLot != null && oldActiveLot.LotId != ulong.MaxValue)
		{
			oldActiveLot.LastDisplayedLevel = oldActiveLot.CurrentLotDisplayLevel;
			if (oldActiveLot.HasVirtualResidentialSlots || oldActiveLot.BuildableShells.Length > 0)
			{
				Household activeHousehold = Household.ActiveHousehold;
				if (activeHousehold != null && oldActiveLot != Household.ActiveHousehold.LotHome && !activeHousehold.IsGreetedOnLot(oldActiveLot, Sim.ActiveActor.ObjectId) && !activeHousehold.HasMemberOnLot(oldActiveLot))
				{
					int num = (oldActiveLot.DoesFoundationExistOnLot() ? 1 : 0);
					BuildableShell[] buildableShells = oldActiveLot.BuildableShells;
					foreach (BuildableShell buildableShell in buildableShells)
					{
						num = Math.Min(buildableShell.Level, num);
					}
					oldActiveLot.LastDisplayedLevel = num;
				}
			}
			World.LotRoofUp(oldActiveLot.LotId);
			oldActiveLot.DisplayLevelChanged = true;
			IBecameActiveLotListener[] objects = oldActiveLot.GetObjects<IBecameActiveLotListener>();
			foreach (IBecameActiveLotListener becameActiveLotListener in objects)
			{
				becameActiveLotListener.OnBecameInactiveLot();
			}
		}
		if (newActiveLot == null || newActiveLot.LotId == ulong.MaxValue)
		{
			return;
		}
		if (Sim.ActiveActor != null)
		{
			if (sIsBuildBuyModeOn)
			{
				Camera.FocusOnGivenPosition(newActiveLot.DisplayPosition, Camera.LerpDurationWhenBuildBuySwitchesVisibleLot);
			}
			int num2 = Camera.CameraNotification.CameraNotificationLevel;
			if (num2 == int.MaxValue)
			{
				num2 = newActiveLot.LastDisplayedLevel;
				if (oldActiveLot != null && oldActiveLot.IsDivingLot && newActiveLot.IsHouseboatLot() && oldActiveLot.LastDisplayedLevel < 1 && newActiveLot.LastDisplayedLevel < 0)
				{
					num2 = 0;
				}
				if (newActiveLot.IsCommunityLot)
				{
					bool flag = false;
					foreach (Sim allActor in Household.ActiveHousehold.AllActors)
					{
						if (allActor.LotCurrent == newActiveLot)
						{
							flag = true;
							break;
						}
					}
					if (!flag)
					{
						Sim hostedSim = Sims3.Gameplay.Passport.Passport.Instance.GetHostedSim();
						if (hostedSim != null && hostedSim.LotCurrent == newActiveLot)
						{
							flag = true;
						}
					}
					if (!flag)
					{
						num2 = newActiveLot.RoofLevel + 1;
					}
				}
				if (num2 == int.MaxValue)
				{
					int val = (newActiveLot.DoesFoundationExistOnLot() ? 1 : 0);
					BuildableShell[] buildableShells2 = newActiveLot.BuildableShells;
					foreach (BuildableShell buildableShell2 in buildableShells2)
					{
						num2 = Math.Min(buildableShell2.Level, val);
						val = num2;
					}
				}
			}
			Camera.CameraNotification.ResetCameraNotificationLevel();
			World.LotSetDisplayLevel(newActiveLot.LotId, num2);
			newActiveLot.DisplayLevelChanged = true;
		}
		IBecameActiveLotListener[] objects2 = newActiveLot.GetObjects<IBecameActiveLotListener>();
		foreach (IBecameActiveLotListener becameActiveLotListener2 in objects2)
		{
			becameActiveLotListener2.OnBecameActiveLot();
		}
	}

	public static void OnLotLevelInfoChanged(object sender, EventArgs e)
	{
		if (e is World.LotLevelInfoChangeEventArgs e2)
		{
			Lot lot = GetLot(e2.LotId);
			lot.OnLevelChanged();
		}
	}

	public static int GetBestLevelToDisplayForSim(Sim sim, Lot newActiveLot)
	{
		int num = 0;
		if (sim != null)
		{
			num = sim.Level;
		}
		if (newActiveLot != null)
		{
			if (newActiveLot.IsCommunityLot)
			{
				if (newActiveLot.CommercialLotSubType == CommercialLotSubType.kEP10_Diving)
				{
					num = 1;
				}
				else if (newActiveLot.DoesFoundationExistOnLot())
				{
					num = 1;
				}
			}
			else
			{
				Door door = newActiveLot.FindFrontDoor();
				if (door != null)
				{
					num = Math.Max(door.Level, num);
				}
			}
		}
		return num;
	}

	public static int SetBestDisplayLevelForSim(Sim sim)
	{
		int result = int.MaxValue;
		if (sim == null)
		{
			return result;
		}
		Lot lot = null;
		Lot lotCurrent = sim.LotCurrent;
		if (lotCurrent == null || lotCurrent.IsWorldLot)
		{
			result = 0;
			if (ActiveLot != null && ActiveLot.CurrentLotDisplayLevel < 0)
			{
				World.LotSetDisplayLevel(ActiveLot.LotId, result);
				lot = ActiveLot;
			}
		}
		else
		{
			result = sim.Level;
			int num = (lotCurrent.IsActive ? lotCurrent.CurrentLotDisplayLevel : lotCurrent.LastDisplayedLevel);
			if (sim.IsOutside && !ElevatorInterior.IsSimInsideElevator(sim))
			{
				if (lotCurrent.CommercialLotSubType == CommercialLotSubType.kEP6_BigShow && World.IsDarkLotRenderingEnabled(lotCurrent.LotId))
				{
					result = 0;
					World.LotSetDisplayLevel(lotCurrent.LotId, result);
				}
				else if (lotCurrent.LotType == LotType.Commercial && lotCurrent.CommercialLotSubType == CommercialLotSubType.kEP10_Diving)
				{
					World.LotSetDisplayLevel(lotCurrent.LotId, result);
				}
				else if (num < result)
				{
					result = GetBestLevelToDisplayForSim(sim, lotCurrent);
					World.LotSetDisplayLevel(lotCurrent.LotId, result);
				}
				else
				{
					result = num;
				}
			}
			else if (World.IsInPool(sim.Position))
			{
				World.LotSetDisplayLevel(lotCurrent.LotId, result + 1);
			}
			else
			{
				if (lotCurrent.CommercialLotSubType == CommercialLotSubType.kEP6_BigShow && World.IsDarkLotRenderingEnabled(lotCurrent.LotId))
				{
					result = 0;
				}
				World.LotSetDisplayLevel(lotCurrent.LotId, result);
			}
			lot = lotCurrent;
		}
		if (result != int.MaxValue && lot != null)
		{
			lot.LastDisplayedLevel = result;
		}
		return result;
	}

	public static Lot GetBuildBuyLot(Sim sim)
	{
		if (sActiveLotLocked)
		{
			return ActiveLot;
		}
		return sim?.LotHome;
	}

	public static void EnterBuildBuyMode(Lot lot, bool disableFunds)
	{
		if (lot == null)
		{
			foreach (Lot value in sLots.Values)
			{
				if (value.IsEditable)
				{
					lot = value;
					break;
				}
			}
		}
		if (lot == null)
		{
			lot = ActiveLot;
		}
		sActiveBuildBuyLot = lot;
		sIsBuildBuyModeOn = true;
		sFamilyFundsDisabled = disableFunds;
		CarOwnable.sCanShowCarTns = true;
		BoatOwnable.sCanShowBoatTns = true;
		Bicycle.sCanShowBikeTns = true;
		LockActiveLot(lot);
		lot.MakeLotMetricsDirty();
		World.LotClusterTrees(lot.LotId, cluster: false);
		if (SeasonsManager.Enabled)
		{
			SeasonsManager.OnEnterBuildBuy(lot);
		}
		IBuildBuyListener[] objects = sActiveBuildBuyLot.GetObjects<IBuildBuyListener>();
		foreach (IBuildBuyListener buildBuyListener in objects)
		{
			buildBuyListener.OnEnterBuildBuyMode();
		}
		FishingSpot.EnterBuildMode(sActiveBuildBuyLot);
		IntroTutorial.StateComplete(TutorialStates.BuyModeEntered);
		Camera.OnEnterBuildBuy(lot.LotId);
		if (TombRoomManager.CreateOrRemoveTombRoomManagerFromLotAsNecessary(sActiveBuildBuyLot))
		{
			sActiveBuildBuyLot.TombRoomManager.OnEnterBuildBuyMode();
		}
		ISlidingBookcase[] objects2 = sActiveBuildBuyLot.GetObjects<ISlidingBookcase>();
		ISlidingBookcase[] array = objects2;
		foreach (ISlidingBookcase slidingBookcase in array)
		{
			slidingBookcase.UnfogThisRoom();
		}
		if (!Sims3.Gameplay.UI.Responder.Instance.ClockSpeedModel.GameSpeedLocked)
		{
			Gameflow.LockGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Pause);
		}
		if (EnteringBuildBuyMode != null)
		{
			EnteringBuildBuyMode();
		}
	}

	public static void ExitBuildBuyMode()
	{
		UserToolUtils.FlushCommandQueues();
		Simulator.Sleep(0u);
		Route.OnExitBuildBuy();
		if (SeasonsManager.Enabled && GameStates.NextInWorldStateId == InWorldState.SubState.LiveMode)
		{
			SeasonsManager.OnExitBuildBuy(sActiveBuildBuyLot);
		}
		if (ActiveLot != null)
		{
			World.LotClusterTrees(ActiveLot.LotId, cluster: true);
			foreach (Sim sim in ActiveLot.GetSims())
			{
				sim.UpdateEnvironment = true;
				if (!(sim.Posture is SwimmingInPool) || sim.Posture.Container == null || !sim.Posture.Container.HasBeenDestroyed)
				{
					continue;
				}
				Pool poolNearestPoint = Pool.GetPoolNearestPoint(sim.Position);
				if (poolNearestPoint == null)
				{
					sim.SetObjectToReset();
					continue;
				}
				SwimmingInPool swimmingInPool = sim.Posture as SwimmingInPool;
				swimmingInPool.ContainerPool = poolNearestPoint;
				if (!poolNearestPoint.IsActorUsingMe(sim))
				{
					poolNearestPoint.AddToUseList(sim);
				}
			}
			ActiveLot.RefreshObjectCaches();
			Door[] objects = ActiveLot.GetObjects<Door>();
			foreach (Door door in objects)
			{
				door.OnBuildBuyExit();
			}
			ActiveLot.TimeOfLastBuildBuy = SimClock.CurrentTime();
		}
		foreach (Sim sActor in sActorList)
		{
			if (sActor != null && sActor.SimRoutingComponent != null)
			{
				sActor.SimRoutingComponent.OnBuildBuyExit();
			}
		}
		if (GameStates.NextInWorldStateId == InWorldState.SubState.EditTown)
		{
			GameObject.SendBoughtEventForEditTownMode();
		}
		else if (InteriorDesigner.ActiveRenovation == null)
		{
			GameObject.DepreciateNewPurchasesAndSendBoughtEvent();
		}
		IBuildBuyListener[] objects2 = sActiveBuildBuyLot.GetObjects<IBuildBuyListener>();
		foreach (IBuildBuyListener buildBuyListener in objects2)
		{
			buildBuyListener.OnExitBuildBuyMode();
		}
		if (HudModel.LightsToggledByDayNightMode != null)
		{
			foreach (LightGameObject item in HudModel.LightsToggledByDayNightMode)
			{
				if (Sims3.SimIFace.Objects.IsValid(item.ObjectId))
				{
					item.SwitchLight(turnOn: false, setUserControlled: false);
				}
			}
			HudModel.LightsToggledByDayNightMode = null;
		}
		IntroTutorial.StateComplete(TutorialStates.ReturnedToLiveMode);
		FishingSpot.ExitBuildMode(sActiveBuildBuyLot);
		Camera.OnExitBuildBuy();
		if (TombRoomManager.CreateOrRemoveTombRoomManagerFromLotAsNecessary(sActiveBuildBuyLot))
		{
			sActiveBuildBuyLot.TombRoomManager.OnExitBuildBuyMode();
		}
		ISlidingBookcase[] objects3 = sActiveBuildBuyLot.GetObjects<ISlidingBookcase>();
		ISlidingBookcase[] array = objects3;
		foreach (ISlidingBookcase slidingBookcase in array)
		{
			slidingBookcase.FogIfUnexplored();
		}
		sActiveBuildBuyLot.CalculateMetaAutonomyTypeAndConsiderAddingToPublicMetaObjects();
		sActiveBuildBuyLot.UpdateVirtualResidentialSlots();
		if (GameStates.NextInWorldStateId != InWorldState.SubState.EditTown)
		{
			sActiveBuildBuyLot.AssignNPCDoors();
		}
		sActiveBuildBuyLot.VerifyLocationOpportunity();
		sActiveBuildBuyLot.FrontDoorCalculatedValidated = false;
		sActiveBuildBuyLot.FrontDoorOverrideValidated = false;
		sActiveBuildBuyLot.BestRouteIntoLotLocationValidated = false;
		sActiveBuildBuyLot.UpdateRoomMarkers();
		sActiveBuildBuyLot.UpdateCachedValues();
		RealEstateManager.OnExitBuildBuy();
		sActiveBuildBuyLot = null;
		sIsBuildBuyModeOn = false;
		UnlockActiveLot();
		Gameflow.UnlockGameSpeed();
		foreach (Situation sAllSituation in Situation.sAllSituations)
		{
			sAllSituation.OnExitBuildBuyMode();
		}
		BorderTreatmentsController.OnExitBuildBuyMode();
		CareerManager.FixUpCareersAndCareerLocations();
		if (ExitingBuildBuyMode != null)
		{
			ExitingBuildBuyMode();
		}
	}

	public static void ForceReplanOfAllSimRoutes()
	{
		foreach (Sim sActor in sActorList)
		{
			if (sActor != null && sActor.SimRoutingComponent != null)
			{
				sActor.SimRoutingComponent.OnRoutingDataChanged();
			}
		}
	}

	public static Lot GetLot(ulong lotId)
	{
		Lot value = null;
		if (sLots != null)
		{
			sLots.TryGetValue(lotId, out value);
		}
		return value;
	}

	public static Lot GetLotAtPoint(Vector3 point)
	{
		LotLocation location = default;
		ulong lotLocation = World.GetLotLocation(point, ref location);
		Lot lot = GetLot(lotLocation);
		if (lot == null)
		{
			return sWorldLot;
		}
		return lot;
	}

	public static Lot FindLotWithAddressLocalizationKey(string address)
	{
		foreach (Lot allLot in AllLots)
		{
			if (allLot.AddressLocalizationKey == address)
			{
				return allLot;
			}
		}
		return null;
	}

	public static List<Lot> FindAllLotsOfType(Lot.MetaAutonomyType type)
	{
		List<Lot> list = new List<Lot>();
		foreach (Lot allLot in AllLots)
		{
			if (allLot.GetMetaAutonomyType == type)
			{
				list.Add(allLot);
			}
		}
		return list;
	}

	public static Lot FindLotOfType(Lot.MetaAutonomyType type)
	{
		List<Lot> list = FindAllLotsOfType(type);
		if (list.Count > 0)
		{
			return RandomUtil.GetRandomObjectFromList(list);
		}
		return null;
	}

	public static Lot GetWorldLot()
	{
		return sWorldLot;
	}

	public static ObjectGuid GetLotObjectGuid(ulong lotId)
	{
		Lot value = null;
		if (sLots != null)
		{
			sLots.TryGetValue(lotId, out value);
		}
		if (value == null || value.Proxy == null)
		{
			return ObjectGuid.InvalidObjectGuid;
		}
		return value.Proxy.ObjectId;
	}

	public static void LotDisplayLevelUp(ulong lotId)
	{
		DispatchMessage(new OnLotDisplayLevelUpEventArgs(lotId));
	}

	public static void LotDisplayLevelDown(ulong lotId)
	{
		DispatchMessage(new OnLotDisplayLevelDownEventArgs(lotId));
	}

	public static void AllLotsDisplayLevelToggle()
	{
		mLevelsUp = !mLevelsUp;
		EventArgs args = ((!mLevelsUp) ? ((EventArgs)new OnAllLotsDisplayLevelDownEventArgs()) : ((EventArgs)new OnAllLotsDisplayLevelUpEventArgs()));
		DispatchMessage(args);
	}

	private static void AllLotsDisplayLevelDown()
	{
		foreach (KeyValuePair<ulong, Lot> sLot in sLots)
		{
			Lot value = sLot.Value;
			if (value != null && !value.IsWorldLot)
			{
				value.ChangeDisplayLevel(-99);
			}
		}
		sAllLotsDisplayLevelTaskId = ObjectGuid.InvalidObjectGuid;
	}

	private static void AllLotsDisplayLevelUp()
	{
		foreach (KeyValuePair<ulong, Lot> sLot in sLots)
		{
			Lot value = sLot.Value;
			if (value != null && !value.IsWorldLot)
			{
				value.ChangeDisplayLevel(99);
			}
		}
		sAllLotsDisplayLevelTaskId = ObjectGuid.InvalidObjectGuid;
	}

	public static void UpdateAllTuning()
	{
		InteractionObjectPair.sTuningCache.Clear();
		foreach (CommodityInteractionMap sAllMap in CommodityInteractionMap.sAllMaps)
		{
			sAllMap.UpdateAllTuning();
		}
	}

	public static void UpdateAllSimDesires()
	{
		foreach (Sim sActor in sActorList)
		{
			sActor?.Autonomy.UpdateMotivesWhenTuningsChange();
		}
	}

	public static void RemoveRoomLookAtAndValidate(GameObject gameObject, Lot currentLot, int roomId)
	{
		if (currentLot != null && gameObject.CanBeLookedAt)
		{
			currentLot.RemoveRoomLookAt(gameObject, roomId);
		}
	}

	private static bool SimListMatchSelectedSim(IActor sim)
	{
		return PlumbBob.SelectedActor == sim;
	}

	public static void SelectNextSim()
	{
		SelectNextSim(allSims: false, bForward: true);
	}

	public static void SelectNextSim(bool allSims)
	{
		SelectNextSim(allSims, bForward: true);
	}

	public static void SelectPreviousSim(bool allSims)
	{
		SelectNextSim(allSims, bForward: false);
	}

	private static void SelectNextSim(bool allSims, bool bForward)
	{
		List<Sim> list = null;
		Sim selectedActor = PlumbBob.SelectedActor;
		if (!allSims)
		{
			if (selectedActor == null || selectedActor.Household == null)
			{
				return;
			}
			list = new List<Sim>();
			List<SimInfo> householdSims = Sims3.Gameplay.UI.Responder.Instance.HudModel.GetHouseholdSims();
			foreach (SimInfo item2 in householdSims)
			{
				Sim item = GameObject.GetObject<Sim>(item2.mGuid);
				list.Add(item);
			}
		}
		else
		{
			list = sActorList;
		}
		int num = list.Count;
		if (num == 0)
		{
			return;
		}
		int num2 = list.FindIndex(SimListMatchSelectedSim);
		int num3 = num2;
		while (num > 0)
		{
			if (bForward)
			{
				num3++;
				if (num3 >= list.Count)
				{
					num3 = 0;
				}
			}
			else
			{
				num3--;
				if (num3 < 0)
				{
					num3 = list.Count - 1;
				}
			}
			Sim sim = list[num3];
			if (sim != null)
			{
				if (!allSims)
				{
					if (PlumbBob.SelectActor(sim))
					{
						break;
					}
				}
				else if (PlumbBob.ForceSelectActor(sim))
				{
					break;
				}
			}
			num--;
		}
	}

	public static void PlaceObjectOnLot(IGameObject gameObject, ObjectGuid objectId)
	{
		ulong lotId = 0uL;
		int level = int.MaxValue;
		int roomId = 0;
		Sims3.SimIFace.Objects.GetLocation(objectId, out lotId, out level, out roomId);
		AddObjectToLot(gameObject, objectId, lotId, level, roomId, null);
	}

	public static List<Lot> GetAllCommunityLots()
	{
		List<Lot> possiblyNullObject = null;
		foreach (Lot allLot in AllLots)
		{
			if (allLot.IsCommunityLot)
			{
				Lazy.Allocate(ref possiblyNullObject);
				possiblyNullObject.Add(allLot);
			}
		}
		return possiblyNullObject;
	}

	public static void InitUIPreferences()
	{
		if (GameStates.IsNewGame && !Sims3.SimIFace.Environment.HasEditInGameModeSwitch)
		{
			sWallsViewMode = 302u;
			sGridDisplayMode = 401u;
		}
		SetWallsViewMode(sWallsViewMode);
		SetGridDisplayMode(sGridDisplayMode);
	}

	public static void ShutdownUIPreferences()
	{
	}

	public static void SetWallsViewMode(uint mode)
	{
		sWallsViewMode = mode;
		UserToolUtils.UserToolGeneric(sWallsViewMode, new ResourceKey(0uL, 0u, 0u));
		if (Sims3.Gameplay.UI.Responder.Instance.HudModel is HudModel hudModel)
		{
			hudModel.OnWallModeChanged();
		}
	}

	public static uint GetWallsViewMode()
	{
		return sWallsViewMode;
	}

	public static void SetGridDisplayMode(uint mode)
	{
		sGridDisplayMode = mode;
		UserToolUtils.UserToolGeneric(sGridDisplayMode, new ResourceKey(0uL, 0u, 0u));
	}

	public static uint GetGridDisplayMode()
	{
		return sGridDisplayMode;
	}

	public static void OnWorldEvent(object sender, EventArgs args)
	{
		DispatchMessage(args);
	}

	public static void OnLotTypeChanged(object sender, EventArgs args)
	{
		if (args is World.OnLotTypeChangedEventArgs e)
		{
			GetLot(e.LotId)?.OnLotTypeChanged(e.LotType);
		}
	}

	public static void OnLotBoundsChanged(object sender, EventArgs args)
	{
		if (args is World.OnLotBoundsChangedEventArgs e)
		{
			GetLot(e.LotId)?.UpdateLotPosition();
		}
	}

	private static IGameObject GetHandToolObjectFromId(ObjectGuid guid)
	{
		IScriptProxy proxyPreInit = Simulator.GetProxyPreInit(guid);
		if (proxyPreInit != null)
		{
			return proxyPreInit.Target as IGameObject;
		}
		return null;
	}

	public static bool HandToolAllowIntersection(object sender, World.HandToolEventArgs args)
	{
		if (args is World.HandToolIntersectEventArgs e)
		{
			IGameObject handToolObjectFromId = GetHandToolObjectFromId(args.ObjectId);
			IGameObject handToolObjectFromId2 = GetHandToolObjectFromId(e.ObjectToIntersectId);
			if (handToolObjectFromId != null && handToolObjectFromId2 != null)
			{
				if (!handToolObjectFromId2.HandToolAllowIntersectionBase(handToolObjectFromId, e.TestMatrix, bThisObjectShifted: false))
				{
					return handToolObjectFromId.HandToolAllowIntersectionBase(handToolObjectFromId2, e.TestMatrix, bThisObjectShifted: true);
				}
				return true;
			}
		}
		return false;
	}

	public static bool HandToolAllowUserPickup(object sender, World.HandToolEventArgs args)
	{
		if (!sAlwaysAllowUserToMoveObjects)
		{
			return GetHandToolObjectFromId(args.ObjectId)?.HandToolAllowUserPickupBase() ?? true;
		}
		return true;
	}

	public static bool HandToolAllowPlacement(object sender, World.HandToolEventArgs args, ref string errorStr)
	{
		if (!sAlwaysAllowUserToMoveObjects)
		{
			return GetHandToolObjectFromId(args.ObjectId)?.HandToolAllowPlacementBase(ref errorStr) ?? true;
		}
		return true;
	}

	public static bool HandToolAllowPlacementInSlot(object sender, World.HandToolEventArgs args)
	{
		if (!sAlwaysAllowUserToMoveObjects && args is World.HandToolSlotEventArgs e)
		{
			IGameObject handToolObjectFromId = GetHandToolObjectFromId(args.ObjectId);
			IGameObject handToolObjectFromId2 = GetHandToolObjectFromId(e.ObjectWithSlotId);
			if (handToolObjectFromId != null && handToolObjectFromId2 != null)
			{
				e.Result = handToolObjectFromId2.HandToolAllowPlacementInSlotBase(handToolObjectFromId, e.SlotToQuery);
				if (!handToolObjectFromId.HandToolChildAllowPlacementInSlotBase(handToolObjectFromId2, e.SlotToQuery))
				{
					e.Result &= ~SlotPlacementCheckResults.Valid;
				}
			}
			else
			{
				e.Result &= ~SlotPlacementCheckResults.Valid;
				e.Result |= SlotPlacementCheckResults.DoNotCacheResult;
			}
			return 0 != (e.Result & SlotPlacementCheckResults.Valid);
		}
		return true;
	}

	public static bool HandToolCanBeSold(object sender, World.HandToolEventArgs args)
	{
		return GetHandToolObjectFromId(args.ObjectId)?.CanBeSoldBase() ?? true;
	}

	public static void HandToolLetScriptRotateObject(object sender, World.HandToolEventArgs args)
	{
		GetHandToolObjectFromId(args.ObjectId)?.HandToolLetScriptRotateObjectBase();
	}

	public static void HandToolLetScriptChangeModel(object sender, World.HandToolEventArgs args)
	{
		World.HandToolChangeModelArgs handToolChangeModelArgs = args as World.HandToolChangeModelArgs;
		IGameObject handToolObjectFromId = GetHandToolObjectFromId(args.ObjectId);
		if (handToolObjectFromId != null && handToolChangeModelArgs != null)
		{
			handToolObjectFromId.HandToolLetScriptChangeModelBase(handToolChangeModelArgs.Position);
		}
	}

	public static void OnHandToolWallAdjacencyChanged(object sender, World.HandToolEventArgs args)
	{
		if (args is World.HandToolWallAdjacencyEventArgs e)
		{
			GetHandToolObjectFromId(args.ObjectId)?.OnHandToolWallAdjacencyChangedBase(e.WallFlags);
		}
	}

	public static void OnHandToolMovement(object sender, World.HandToolEventArgs args)
	{
		GetHandToolObjectFromId(args.ObjectId)?.OnHandToolMovementBase();
	}

	public static void OnHandToolInvalidMovement(object sender, World.HandToolEventArgs args)
	{
		GetHandToolObjectFromId(args.ObjectId)?.OnHandToolInvalidMovementBase();
	}

	public static void OnHandToolPickup(object sender, World.HandToolEventArgs args)
	{
		World.HandToolPickupEventArgs e = args as World.HandToolPickupEventArgs;
		GetHandToolObjectFromId(args.ObjectId)?.OnHandToolPickupBase(e.PickupType);
	}

	public static void OnHandToolUnslotted(object sender, World.HandToolEventArgs args)
	{
		if (args is World.HandToolSlotEventArgs e)
		{
			IGameObject handToolObjectFromId = GetHandToolObjectFromId(args.ObjectId);
			IGameObject handToolObjectFromId2 = GetHandToolObjectFromId(e.ObjectWithSlotId);
			if (handToolObjectFromId != null && handToolObjectFromId2 != null)
			{
				handToolObjectFromId2.OnHandToolChildUnslottedBase(handToolObjectFromId, e.SlotToQuery);
				handToolObjectFromId.OnHandToolUnslottedBase(handToolObjectFromId2, e.SlotToQuery);
			}
		}
	}

	public static void OnHandToolEdit(object sender, World.HandToolEventArgs args)
	{
		World.HandToolEditEventArgs e = args as World.HandToolEditEventArgs;
		IGameObject handToolObjectFromId = GetHandToolObjectFromId(args.ObjectId);
		switch (e.EditType)
		{
		case World.eEditTypeHandTool.kEditTypePlaced:
		case World.eEditTypeHandTool.kEditTypeUndoPlaced:
			handToolObjectFromId?.OnHandToolPlacementOnTerrainBase();
			break;
		case World.eEditTypeHandTool.kEditTypeDeleted:
			handToolObjectFromId?.OnHandToolDeletedBase();
			break;
		case World.eEditTypeHandTool.kEditTypeHidden:
			handToolObjectFromId?.OnHandToolHiddenBase();
			break;
		case World.eEditTypeHandTool.kEditTypeUndoPlacedFailed:
			handToolObjectFromId?.OnHandToolUndoPlacedFailedBase();
			break;
		case World.eEditTypeHandTool.kEditTypeCancelled:
		case World.eEditTypeHandTool.kEditTypeUndone:
		case World.eEditTypeHandTool.kEditTypeRedone:
		case World.eEditTypeHandTool.kEditTypeMovedToFamilyInventory:
			break;
		}
	}

	public static void OnHandToolMovementInSlot(object sender, World.HandToolEventArgs args)
	{
		if (args is World.HandToolSlotEventArgs e)
		{
			IGameObject handToolObjectFromId = GetHandToolObjectFromId(args.ObjectId);
			IGameObject handToolObjectFromId2 = GetHandToolObjectFromId(e.ObjectWithSlotId);
			if (handToolObjectFromId != null)
			{
				handToolObjectFromId2?.OnHandToolMovementInSlotBase(handToolObjectFromId, e.SlotToQuery);
			}
		}
	}

	public static void OnHandToolPlacementInSlot(object sender, World.HandToolEventArgs args)
	{
		if (args is World.HandToolSlotEventArgs e)
		{
			IGameObject handToolObjectFromId = GetHandToolObjectFromId(args.ObjectId);
			IGameObject handToolObjectFromId2 = GetHandToolObjectFromId(e.ObjectWithSlotId);
			if (handToolObjectFromId != null && handToolObjectFromId2 != null)
			{
				handToolObjectFromId2.OnHandToolChildSlottedBase(handToolObjectFromId, e.SlotToQuery);
				handToolObjectFromId.OnHandToolPlacementInSlotBase(handToolObjectFromId2, e.SlotToQuery);
			}
		}
	}

	public static void OnHandToolRotated(object sender, World.HandToolEventArgs args)
	{
		GetHandToolObjectFromId(args.ObjectId)?.OnHandToolRotatedBase();
	}

	public static void OnHandToolSold(object sender, World.HandToolEventArgs args)
	{
		GetHandToolObjectFromId(args.ObjectId)?.NotifySellBase();
	}

	public static void OnHandToolPlacementValidityChanged(object sender, World.HandToolEventArgs args)
	{
		if (args is World.HandToolPlacementValidityEventArgs e)
		{
			IGameObject handToolObjectFromId = GetHandToolObjectFromId(args.ObjectId);
			uint valid = e.Valid;
			handToolObjectFromId?.OnHandToolPlacementValidityChangedBase(valid);
		}
	}

	public static void OnHandToolPlacementModeChanged(object sender, World.HandToolEventArgs args)
	{
		if (args is World.HandToolPlacementModeEventArgs e)
		{
			IGameObject handToolObjectFromId = GetHandToolObjectFromId(args.ObjectId);
			uint placementMode = e.PlacementMode;
			handToolObjectFromId?.OnHandToolPlacementModeChangedBase((HandToolPlacementMode)placementMode);
		}
	}

	public static bool DoesObjectHaveBuildBuyInteractions(object sender, World.HandToolEventArgs args)
	{
		return PickObjectTask.Singleton.GetLastMouseMoveTarget()?.DoesObjectHaveBuildBuyInteractionsBase() ?? false;
	}

	public static void ShowBuildBuyInteractions(object sender, World.HandToolEventArgs args)
	{
		PickObjectTask.Singleton.GetLastMouseUpTarget()?.ShowBuildBuyInteractionsBase();
	}

	public static void OnFootprintChanged(object sender, World.FootprintEventArgs args)
	{
		IGameObject handToolObjectFromId = GetHandToolObjectFromId(args.ObjectId);
		if (handToolObjectFromId != null)
		{
			handToolObjectFromId.OnFootprintChanged(args.FootprintNameHash, args.Enabled);
		}
		else if (GameStates.PrevInWorldStateId != InWorldState.SubState.None)
		{
		}
	}

	public static void OnWallsChanged(object sender, World.WallsEventArgs args)
	{
		Lot lot = GetLot(args.LotId);
		if (lot != null)
		{
			IGlassWall[] objects = lot.GetObjects<IGlassWall>();
			IGlassWall[] array = objects;
			foreach (IGlassWall glassWall in array)
			{
				glassWall.OnWallsChanged();
			}
		}
	}

	private static void PreWorldBuilderSaveWorld()
	{
		SetWallsViewMode(300u);
		AllLotsDisplayLevelUp();
	}

	public static void OnBuildBuyFeedback(object sender, EventArgs args)
	{
		BuildBuyFeedbackManager.AddFeedback(sender, args);
	}

	public static bool IsOkToTurnFaceToDestination(object sender, EventArgs args)
	{
		if (!(args is World.IsOkToTurnFaceToDestinationEventArgs e))
		{
			return true;
		}
		if (!(GetHandToolObjectFromId(e.ObjId) is IActor actor))
		{
			return true;
		}
		if (actor.Posture is SwimmingInPool || actor.CurrentInteraction is SwimHere)
		{
			return true;
		}
		SimDescription simDescription = actor.SimDescription;
		if (simDescription == null)
		{
			return true;
		}
		List<ObjectGuid> list = new List<ObjectGuid>();
		list.Add(e.ObjId);
		ulong[] objectIdsToIgnore = e.ObjectIdsToIgnore;
		foreach (ulong value in objectIdsToIgnore)
		{
			list.Add(new ObjectGuid(value));
		}
		ulong[] endTurnObjectIdsToIgnore = e.EndTurnObjectIdsToIgnore;
		foreach (ulong value2 in endTurnObjectIdsToIgnore)
		{
			list.Add(new ObjectGuid(value2));
		}
		if (e.TargetObjId.mValue != 0)
		{
			list.Add(e.TargetObjId);
		}
		if (actor.Posture is BeingRiddenPosture beingRiddenPosture)
		{
			list.Add(beingRiddenPosture.Rider.ObjectId);
		}
		Route currentRoute = actor.RoutingComponent.GetCurrentRoute();
		if (currentRoute != null)
		{
			ObjectGuid[] objectsToIgnoreForRoute = currentRoute.GetObjectsToIgnoreForRoute();
			if (objectsToIgnoreForRoute != null)
			{
				list.AddRange(objectsToIgnoreForRoute);
			}
		}
		GameObject gameObject = null;
		bool flag = true;
		try
		{
			bool flag2 = World.IsOnPlatform(e.Pos);
			TestObjectPlacementBooleans testObjectPlacementBooleans = TestObjectPlacementBooleans.TemporaryPlacement | TestObjectPlacementBooleans.AllowInFrontOfDoors | TestObjectPlacementBooleans.AllowTunnelPortalIntersection | TestObjectPlacementBooleans.IgnoreDiscouragementFootprints | TestObjectPlacementBooleans.AllowOnStairTopAndBottomTiles | TestObjectPlacementBooleans.AllowOffLot | TestObjectPlacementBooleans.AllowOnSlopes;
			uint numErrors = 0u;
			ObjectPlacementError[] errors = new ObjectPlacementError[1];
			if (e.UseFullSimJig)
			{
				gameObject = GlobalFunctions.CreateObjectOutOfWorld("DynamicSlot") as GameObject;
				Vector3[] dynamicFootprintVertices = new Vector3[4];
				Vector3 vector = e.Orientation.ToMatrix().TransformVector(Vector3.UnitZ);
				gameObject.SetForward(vector);
				gameObject.SetHiddenFlags(HiddenFlags.Model);
				gameObject.SetPosition(e.Pos);
				gameObject.SetForward(vector);
				if (flag2)
				{
					DynamicSimFootprint.UpdateDynamicFootprintShape(ref dynamicFootprintVertices, actor as Sim, e.Pos, vector, gameObject.SideVector, bCropToCellMarginOnSides: true, bUseFeetBoundary: false);
					Route.AddDiscourageFootprint(gameObject.ObjectId.Value, dynamicFootprintVertices, bHighImpassable: true, bAllowPlacementInWorld: true, bPlacementFootprint: true);
					testObjectPlacementBooleans |= TestObjectPlacementBooleans.AllowIntersectionWithPlatformWalls;
					flag = flag && World.TestObjectPlacement(gameObject.ObjectId, testObjectPlacementBooleans, list.ToArray(), e.Pos, e.Orientation, 1u, ref numErrors, ref errors);
					Route.RemoveDiscourageFootprint(gameObject.ObjectId.Value);
					testObjectPlacementBooleans &= ~TestObjectPlacementBooleans.AllowIntersectionWithPlatformWalls;
				}
				DynamicSimFootprint.UpdateDynamicFootprintShape(ref dynamicFootprintVertices, actor as Sim, e.Pos, vector, gameObject.SideVector, bCropToCellMarginOnSides: true, flag2);
				Route.AddDiscourageFootprint(gameObject.ObjectId.Value, dynamicFootprintVertices, bHighImpassable: true, bAllowPlacementInWorld: true, bPlacementFootprint: true);
			}
			else if (simDescription.IsHorse)
			{
				gameObject = GlobalFunctions.CreateObjectOutOfWorld("horseRouteDestinationJig", ProductVersion.EP5) as GameObject;
			}
			else if (simDescription.IsFoal || simDescription.IsDeer)
			{
				gameObject = GlobalFunctions.CreateObjectOutOfWorld("foalRouteDestinationJig", ProductVersion.EP5) as GameObject;
			}
			else if (simDescription.IsFullSizeDog)
			{
				gameObject = GlobalFunctions.CreateObjectOutOfWorld("dogRouteDestinationJig", ProductVersion.EP5) as GameObject;
			}
			if (gameObject == null)
			{
				return true;
			}
			flag = flag && World.TestObjectPlacement(gameObject.ObjectId, testObjectPlacementBooleans, list.ToArray(), e.Pos, e.Orientation, 1u, ref numErrors, ref errors);
			if (e.UseFullSimJig)
			{
				Route.RemoveDiscourageFootprint(gameObject.ObjectId.Value);
			}
			if (actor != null && !flag && numErrors != 0)
			{
				SimRoutingComponent simRoutingComponent = actor.RoutingComponent as SimRoutingComponent;
				simRoutingComponent.HasRouteFailureFromTurnJig = true;
				simRoutingComponent.RouteFailureTurnJigBlocker = new ObjectGuid(errors[0].mData);
			}
		}
		finally
		{
			if (gameObject != null)
			{
				gameObject.Destroy();
				gameObject = null;
			}
		}
		return flag;
	}

	public static ulong ActiveSimId(object sender, EventArgs args)
	{
		if (PlumbBob.SelectedActor == null)
		{
			return 0uL;
		}
		return PlumbBob.SelectedActor.ObjectId.mValue;
	}

	public static void OnHideAllBuildBuyFeedback(object sender, EventArgs args)
	{
		BuildBuyFeedbackManager.HideAllFeedback();
	}

	public static int HandToolGetDepreciatedValue(object sender, World.HandToolEventArgs args)
	{
		return GetHandToolObjectFromId(args.ObjectId)?.Value ?? 0;
	}

	public static bool CanEyedropperPickObject(object sender, World.HandToolEventArgs args)
	{
		IGameObject handToolObjectFromId = GetHandToolObjectFromId(args.ObjectId);
		if (handToolObjectFromId != null)
		{
			if (handToolObjectFromId is ICannotBeEyedropperPicked)
			{
				return false;
			}
			if (handToolObjectFromId.SculptureComponent != null)
			{
				return false;
			}
		}
		return true;
	}

	public static bool IsIslandCounter(object sender, World.HandToolEventArgs args)
	{
		IGameObject handToolObjectFromId = GetHandToolObjectFromId(args.ObjectId);
		if (handToolObjectFromId != null && handToolObjectFromId is ICounter counter)
		{
			return counter.Island;
		}
		return false;
	}

	public static bool DoesObjectBlockWallDrag(object sender, World.HandToolEventArgs args)
	{
		IGameObject handToolObjectFromId = GetHandToolObjectFromId(args.ObjectId);
		if (handToolObjectFromId != null)
		{
			if (handToolObjectFromId is ICounter)
			{
				return true;
			}
			if (handToolObjectFromId is ICabinet)
			{
				return true;
			}
		}
		return false;
	}

	public static int FamilyFundsQueryAvailable(object sender, EventArgs args)
	{
		if (Sim.ActiveActor != null && Sim.ActiveActor.Household != null)
		{
			return Sim.ActiveActor.FamilyFunds;
		}
		return 0;
	}

	public static bool FamilyFundsMakeChange(object sender, World.FamilyFundsMakeChangeEventArgs args)
	{
		int amount = args.Amount;
		if (Sim.ActiveActor != null && Sim.ActiveActor.Household != null)
		{
			if (amount >= 0 || -amount <= Sim.ActiveActor.Household.FamilyFunds)
			{
				Sim.ActiveActor.ModifyFunds(amount);
				return true;
			}
			return false;
		}
		return false;
	}

	public static bool FamilyFundsCanBeCharged(object sender, EventArgs args)
	{
		if (!sFamilyFundsDisabled && Sim.ActiveActor != null)
		{
			return Sim.ActiveActor.Household != null;
		}
		return false;
	}

	private static Lot AddLot(ulong lotId, bool editable)
	{
		if (sLots.ContainsKey(lotId))
		{
			return null;
		}
		Lot lot = ((lotId != ulong.MaxValue) ? new Lot(lotId) : new WorldLot());
		if (lot != null)
		{
			lot.IsEditable = editable;
			sLots[lotId] = lot;
			Simulator.AddObject(lot);
		}
		return lot;
	}

	public static void ClusterAllLotTrees()
	{
		foreach (ulong key in sLots.Keys)
		{
			World.LotClusterTrees(key, cluster: true);
		}
	}

	public static List<Lot> LotsWithinRadialRange(Vector2 position, float range)
	{
		List<Lot> list = new List<Lot>();
		if (sLots != null && sLots.Values != null)
		{
			foreach (Lot value in sLots.Values)
			{
				if (value.Corners != null && (position - value.PositionXZ).LengthSqr() - range * range < (value.Corners.GetVector2Corner(Corner.Origin) - value.PositionXZ).LengthSqr())
				{
					list.Add(value);
				}
			}
		}
		return list;
	}

	private static void RemoveLot(ulong lotId)
	{
		if (sLots.ContainsKey(lotId))
		{
			Lot lot = sLots[lotId];
			Simulator.DestroyObject(lot.ObjectId);
			sLots.Remove(lotId);
		}
	}

	private static void AddObjectToLot(IGameObject gameObject, ObjectGuid objectId, ulong lotId, int level, int roomId, Lot previousLot)
	{
		if (previousLot == null)
		{
			previousLot = gameObject?.LotCurrent;
		}
		int previousRoomId = gameObject?.StaleRoomId ?? 0;
		int previousLevel = gameObject?.Level ?? 0;
		Lot lot = GetLot(lotId);
		if (lot == null)
		{
			lot = sWorldLot;
			level = 0;
			roomId = 0;
		}
		if (gameObject != null && gameObject.InternalLotCurrent != null && GetLot(gameObject.InternalLotCurrent.LotId) != null && !gameObject.InternalLotCurrent.IsWorldLot)
		{
			return;
		}
		lot.AddObjectToLot(ref gameObject, objectId);
		if (gameObject != null)
		{
			if (gameObject is Sim sim && !sActorList.Contains(sim) && Sims3.SimIFace.Objects.IsValid(sim.ObjectId))
			{
				sActorList.Add(sim);
			}
			gameObject.InternalOnSetRoomAndLevel(roomId, level, previousRoomId, previousLot);
			gameObject.LotChanged(previousLot, previousLevel, previousRoomId);
		}
	}

	private static void RemoveObjectFromLot(ObjectGuid objectId, ulong lotId, bool destructed)
	{
		GetLot(lotId)?.RemoveObjectFromLot(objectId, destructed);
		if (destructed)
		{
			Sim sim = objectId.ObjectFromId<Sim>();
			if (sim != null)
			{
				sActorList.Remove(sim);
			}
		}
	}

	private static void UpdateObjectLot(ObjectGuid objectId, ulong lotId, int level, int roomId)
	{
		IGameObject gameObject = objectId.ObjectFromId<IGameObject>();
		Lot lot = gameObject?.InternalLotCurrent;
		if (lotId == 0)
		{
			lotId = ulong.MaxValue;
			level = 0;
			roomId = 0;
		}
		ulong num = (ulong)(((long?)lot?.LotId) ?? (-1L));
		if (num != lotId)
		{
			RemoveObjectFromLot(objectId, num, destructed: false);
			AddObjectToLot(gameObject, objectId, lotId, level, roomId, lot);
		}
		else if (gameObject != null)
		{
			int staleRoomId = gameObject.StaleRoomId;
			gameObject.InternalOnSetRoomAndLevel(roomId, level, staleRoomId, lot);
		}
		if (gameObject != null && PlumbBob.SelectedActor == gameObject)
		{
			World.SetWallCutawayFocusPos(gameObject.Position);
		}
	}

	private static void OnObjectVideoStopped(ObjectGuid objectId)
	{
		objectId.ObjectFromId<IGameObject>()?.InternalOnVideoStopped();
	}

	private static void OnObjectSoundMaterialUpdated(ObjectGuid objectId, uint index, SurfaceTypes soundMaterial)
	{
		objectId.ObjectFromId<ISurface>()?.SetSoundMaterial(index, soundMaterial);
	}

	private static bool IsDisturbingRoom(IDisturbingElectronicObject electronicObj, int roomId, bool bWiredToShareDisturbance)
	{
		if (electronicObj == null || roomId == -1)
		{
			return false;
		}
		if (!electronicObj.IsTurnedOn())
		{
			return false;
		}
		return electronicObj.CanDisturbRoomWhenTurnedOn(roomId, bWiredToShareDisturbance);
	}

	private static void DispatchMessage(object args)
	{
		if (args is World.OnObjectLotUpdateEventArgs)
		{
			World.OnObjectLotUpdateEventArgs e = (World.OnObjectLotUpdateEventArgs)args;
			UpdateObjectLot(e.ObjectId, e.LotId, e.Level, e.RoomId);
		}
		else if (args is World.OnObjectPendingDestructionEventArgs)
		{
			World.OnObjectPendingDestructionEventArgs e2 = (World.OnObjectPendingDestructionEventArgs)args;
			ulong lotId = ((e2.LotId != 0) ? e2.LotId : ulong.MaxValue);
			RemoveObjectFromLot(e2.ObjectId, lotId, destructed: true);
		}
		else if (args is World.OnObjectVideoStoppedEventArgs)
		{
			World.OnObjectVideoStoppedEventArgs e3 = (World.OnObjectVideoStoppedEventArgs)args;
			OnObjectVideoStopped(e3.ObjectId);
		}
		else if (args is World.OnObjectSoundMaterialUpdatedEventArgs)
		{
			World.OnObjectSoundMaterialUpdatedEventArgs e4 = (World.OnObjectSoundMaterialUpdatedEventArgs)args;
			OnObjectSoundMaterialUpdated(e4.ObjectId, e4.Index, e4.SoundMaterial);
		}
		else if (args is World.OnLotAddedEventArgs)
		{
			World.OnLotAddedEventArgs e5 = (World.OnLotAddedEventArgs)args;
			AddLot(e5.LotId, e5.Editable);
		}
		else if (args is World.OnLotRemovedEventArgs)
		{
			World.OnLotRemovedEventArgs e6 = (World.OnLotRemovedEventArgs)args;
			RemoveLot(e6.LotId);
		}
		else if (args is OnLotDisplayLevelUpEventArgs)
		{
			OnLotDisplayLevelUpEventArgs e7 = (OnLotDisplayLevelUpEventArgs)args;
			Lot value = null;
			sLots.TryGetValue(e7.LotId, out value);
			value?.ChangeDisplayLevel(1);
		}
		else if (args is OnLotDisplayLevelDownEventArgs)
		{
			OnLotDisplayLevelDownEventArgs e8 = (OnLotDisplayLevelDownEventArgs)args;
			Lot value2 = null;
			sLots.TryGetValue(e8.LotId, out value2);
			value2?.ChangeDisplayLevel(-1);
		}
		else if (args is OnAllLotsDisplayLevelUpEventArgs)
		{
			_ = (OnAllLotsDisplayLevelUpEventArgs)args;
			if (sAllLotsDisplayLevelTaskId == ObjectGuid.InvalidObjectGuid)
			{
				sAllLotsDisplayLevelTaskId = Simulator.AddObject(new OneShotFunctionTask(AllLotsDisplayLevelUp));
			}
		}
		else if (args is OnAllLotsDisplayLevelDownEventArgs)
		{
			_ = (OnAllLotsDisplayLevelDownEventArgs)args;
			if (sAllLotsDisplayLevelTaskId == ObjectGuid.InvalidObjectGuid)
			{
				sAllLotsDisplayLevelTaskId = Simulator.AddObject(new OneShotFunctionTask(AllLotsDisplayLevelDown));
			}
		}
	}

	private static string GetObjectClassName(ObjectGuid id)
	{
		IScriptProxy proxy = Simulator.GetProxy(id);
		if (proxy != null)
		{
			IScriptLogic target = proxy.Target;
			if (target != null)
			{
				return target.GetType().ToString();
			}
		}
		return "null";
	}

	internal static void LotChangeDisplayLevel(Lot l, bool p)
	{
		if (l.CommercialLotSubType != CommercialLotSubType.kEP6_BigShow || !World.IsDarkLotRenderingEnabled(l.LotId))
		{
			World.LotChangeDisplayLevel(l.LotId, p);
		}
		else
		{
			World.LotSetDisplayLevel(l.LotId, 0);
		}
	}

	public static void UpdateAllLotsDisplayLevel()
	{
		foreach (Lot allLot in AllLots)
		{
			allLot.DisplayLevelChanged = true;
		}
	}

	public static void SetAutoGameSpeed()
	{
		SetAutoGameSpeed(ServiceType.None);
	}

	public static void SetAutoGameSpeed(ServiceType serviceToIgnore)
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		if (selectedActor == null)
		{
			return;
		}
		Household household = selectedActor.Household;
		if (household == null || household.LotHome == null)
		{
			return;
		}
		foreach (Sim allActor in household.AllActors)
		{
			if ((!(allActor.CurrentInteraction is IAutoGameSpeedRabbitHoleInteraction) || !(allActor.Posture is InRabbitHolePosture)) && !Household.RoommateManager.IsNPCRoommate(allActor) && !allActor.IsSleeping)
			{
				if (sAutoGameSpeedEnabled)
				{
					Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Normal, Gameflow.SetGameSpeedContext.Gameplay);
					sAutoGameSpeedEnabled = false;
				}
				return;
			}
		}
		if (!sAutoGameSpeedEnabled && !IsAutoGameSpeedEventHappening(household.LotHome, serviceToIgnore))
		{
			switch (Gameflow.CurrentGameSpeed)
			{
			case Sims3.SimIFace.Gameflow.GameSpeed.Pause:
			case Sims3.SimIFace.Gameflow.GameSpeed.Normal:
			case Sims3.SimIFace.Gameflow.GameSpeed.Double:
				Gameflow.SetGameSpeed(Sims3.SimIFace.Gameflow.GameSpeed.Triple, Gameflow.SetGameSpeedContext.Gameplay);
				break;
			}
			sAutoGameSpeedEnabled = true;
		}
	}

	private static bool IsAutoGameSpeedEventHappening(Lot lot, ServiceType serviceToIgnore)
	{
		if ((serviceToIgnore != ServiceType.GrimReaper && GrimReaper.Instance.IsAnySimActiveOnLot(lot)) || (serviceToIgnore != ServiceType.Repoman && Repoman.Instance != null && Repoman.Instance.IsAnySimActiveOnLot(lot)) || (serviceToIgnore != ServiceType.SocialWorkerChildProtection && SocialWorkerChildAbuse.Instance != null && SocialWorkerChildAbuse.Instance.IsAnySimActiveOnLot(lot)) || lot.IsFireOnLot())
		{
			return true;
		}
		return false;
	}

	public static int OnLotTooltipsCommand(object[] parameters)
	{
		if (parameters.Length > 0 && parameters[0] is bool)
		{
			sDisplayLotTooltip = (bool)parameters[0];
		}
		return 1;
	}

	private static void ChairDiningFixup(GameObject obj)
	{
		_ = obj.Parent;
		if (obj is IChairDining chairDining && chairDining.IsParentedToSurface())
		{
			chairDining.EnableScootedOutPlacementFootprint();
		}
	}

	public static void CleanupObjectsNotOnLot()
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		int num5 = 0;
		int num6 = 0;
		Rect terrainExtents = World.GetTerrainExtents();
		float x = terrainExtents.TopLeft.x;
		float x2 = terrainExtents.BottomRight.x;
		float y = terrainExtents.TopLeft.y;
		float y2 = terrainExtents.BottomRight.y;
		foreach (Lot allLot in AllLots)
		{
			GameObject[] objects = allLot.GetObjects<GameObject>();
			foreach (GameObject gameObject in objects)
			{
				if (gameObject.ItemComp != null && gameObject.ItemComp.InventoryParent != null)
				{
					if (!(gameObject is Umbrella { BeingHeld: not false }))
					{
						gameObject.UnParent();
						gameObject.RemoveFromWorld();
						gameObject.SetPosition(Vector3.OutOfWorld);
						if (!gameObject.InInventory)
						{
							gameObject.AddFlags(GameObject.FlagField.InInventory);
							num++;
						}
					}
					continue;
				}
				if (gameObject.Parent != null)
				{
					ChairDiningFixup(gameObject);
					if (gameObject is Plant plant)
					{
						plant.UpdateVisuals();
					}
					continue;
				}
				Vector3 positionOnFloor = gameObject.PositionOnFloor;
				if (positionOnFloor == Vector3.OutOfWorld)
				{
					if (gameObject is IDeletedIfOutOfWorldOnLoad && !gameObject.InteractionsDisabled && !gameObject.InInventory)
					{
						num2++;
						gameObject.Destroy();
					}
				}
				else if (positionOnFloor == Vector3.Empty)
				{
					if (gameObject is Sim sim)
					{
						sim.SetToResetAndSendHome();
						continue;
					}
					num3++;
					gameObject.Destroy();
				}
				else
				{
					if (gameObject is ICanExistNotOnLot)
					{
						continue;
					}
					LotLocation location = LotLocation.Invalid;
					ulong lotLocation = World.GetLotLocation(positionOnFloor, ref location);
					if (lotLocation != allLot.LotId)
					{
						if (lotLocation == 0 && allLot.LotId == ulong.MaxValue)
						{
							if (x < positionOnFloor.x && x2 > positionOnFloor.x && y < positionOnFloor.z && y2 > positionOnFloor.z)
							{
								continue;
							}
							num4++;
							gameObject.Destroy();
						}
						bool flag = false;
						for (IGameObject parent = gameObject.Parent; parent != null; parent = parent.Parent)
						{
							if (parent is Sim)
							{
								flag = true;
								break;
							}
						}
						if (flag)
						{
							continue;
						}
						num5++;
						gameObject.Destroy();
					}
					int staleRoomId = gameObject.StaleRoomId;
					int mRoom = location.mRoom;
					if (staleRoomId != mRoom)
					{
						num6++;
					}
				}
			}
		}
	}

	public static Lot SelectRandomLot(LotPredicate predicate)
	{
		List<Lot> list = new List<Lot>();
		foreach (Lot allLot in AllLots)
		{
			if (!allLot.IsWorldLot && (predicate == null || predicate(allLot)))
			{
				list.Add(allLot);
			}
		}
		Lot result = null;
		if (list.Count > 0)
		{
			result = RandomUtil.GetRandomObjectFromList(list);
		}
		return result;
	}

	public static Lot SelectRandomLotForNPCMoveIn(LotPredicate predicate)
	{
		List<Lot> list = new List<Lot>();
		foreach (Lot allLot in AllLots)
		{
			if (!allLot.IsWorldLot && !allLot.IsReservedForPlayer && !allLot.IsApartmentLot && !allLot.IsDormitoryLot && (predicate == null || predicate(allLot)))
			{
				list.Add(allLot);
			}
		}
		Lot result = null;
		if (list.Count > 0)
		{
			result = RandomUtil.GetRandomObjectFromList(list);
		}
		return result;
	}

	public static bool FindPlaceOutsideLot(Lot lot, ref uint offsetHint, ref Vector3 outPos)
	{
		if (lot == null)
		{
			return false;
		}
		if (!lot.IsHouseboatLot() && !lot.IsPartiallyInSea)
		{
			return World.FindPlaceOutsideLot(lot.LotId, ref offsetHint, ref outPos);
		}
		Vector3 outPos2 = outPos;
		uint offsetHint2 = offsetHint;
		if (FindPlaceImmediatelyOutsideLotOnLand(lot, ref offsetHint2, ref outPos2))
		{
			offsetHint = offsetHint2;
			outPos = outPos2;
			return true;
		}
		int i = 0;
		List<Lot> list = new List<Lot>(10);
		list.Add(lot);
		Vector3 displayPosition = lot.DisplayPosition;
		for (; i < 10; i++)
		{
			Lot nearestLot = GetNearestLot(displayPosition, list);
			if (nearestLot == null)
			{
				break;
			}
			offsetHint2 = offsetHint;
			if (FindPlaceImmediatelyOutsideLotOnLand(nearestLot, ref offsetHint2, ref outPos2))
			{
				offsetHint = offsetHint2;
				outPos = outPos2;
				return true;
			}
			list.Add(nearestLot);
		}
		return false;
	}

	private static bool FindPlaceImmediatelyOutsideLotOnLand(Lot lot, ref uint offsetHint, ref Vector3 outPos)
	{
		Vector3 outPos2 = outPos;
		uint offsetHint2 = offsetHint;
		if (!lot.IsHouseboatLot() && World.FindPlaceOutsideLot(lot.LotId, ref offsetHint2, ref outPos2))
		{
			TerrainType terrainType = (TerrainType)World.GetTerrainType(outPos2.x, outPos2.z, 0);
			if ((terrainType & (TerrainType.WorldTerrain | TerrainType.WorldRoad)) != 0)
			{
				offsetHint = offsetHint2;
				outPos = outPos2;
				return true;
			}
		}
		return false;
	}

	public static Lot GetNearestLot(Vector3 point)
	{
		return GetNearestLot(point, null);
	}

	public static Lot GetNearestLot(Vector3 point, List<Lot> ignoreList)
	{
		return GetNearestLot(point, ignoreList, requireStreetParking: false);
	}

	public static Lot GetNearestLot(Vector3 point, List<Lot> ignoreList, bool requireStreetParking)
	{
		Lot result = null;
		float num = float.MaxValue;
		foreach (Lot allLotsWithoutCommonException in AllLotsWithoutCommonExceptions)
		{
			if (!allLotsWithoutCommonException.IsWorldLot && (ignoreList == null || !ignoreList.Contains(allLotsWithoutCommonException)) && (!requireStreetParking || allLotsWithoutCommonException.HasValidStreetParking()))
			{
				float num2 = (point - allLotsWithoutCommonException.Position).LengthSqr();
				if (num2 < num)
				{
					result = allLotsWithoutCommonException;
					num = num2;
				}
			}
		}
		return result;
	}

	public static Lot GetNearestLot(Vector3 point, out Vector3 pos, bool insideValid, bool outsideValid, TerrainType type, params sbyte[] validFloors)
	{
		Lot result = null;
		pos = Vector3.Invalid;
		float num = float.MaxValue;
		foreach (Lot allLotsWithoutCommonException in AllLotsWithoutCommonExceptions)
		{
			if (allLotsWithoutCommonException.IsWorldLot)
			{
				continue;
			}
			float num2 = (point - allLotsWithoutCommonException.Position).LengthSqr();
			if (num2 < num)
			{
				Vector3 randomPosition = allLotsWithoutCommonException.GetRandomPosition(insideValid, outsideValid, type, validFloors);
				if (randomPosition != Vector3.Invalid)
				{
					pos = randomPosition;
					result = allLotsWithoutCommonException;
					num = num2;
				}
			}
		}
		return result;
	}

	public static Lot GetFarthestLot(Lot inputLot)
	{
		return GetFarthestLot(inputLot, null, bSimCanRoute: false);
	}

	public static Lot GetFarthestLot(Lot inputLot, Sim actor, bool bSimCanRoute)
	{
		if (inputLot == null || inputLot.IsWorldLot)
		{
			return null;
		}
		Lot result = null;
		float num = float.MinValue;
		foreach (Lot allLotsWithoutCommonException in AllLotsWithoutCommonExceptions)
		{
			if (allLotsWithoutCommonException != inputLot)
			{
				bool flag = false;
				float num2 = (inputLot.Position - allLotsWithoutCommonException.Position).LengthSqr();
				flag = num2 > num;
				if (flag && actor != null && bSimCanRoute)
				{
					Route route = actor.CreateRoute();
					flag = allLotsWithoutCommonException.PlanToLot(route).Succeeded();
				}
				if (flag)
				{
					result = allLotsWithoutCommonException;
					num = num2;
				}
			}
		}
		return result;
	}

	public static Lot GetBaseCampLot()
	{
		foreach (Lot allLot in AllLots)
		{
			if (allLot.CommercialLotSubType == CommercialLotSubType.kEP1_BaseCamp)
			{
				return allLot;
			}
		}
		return null;
	}

	public static Lot GetBaseCampLotFuture()
	{
		foreach (Lot allLot in AllLots)
		{
			if (allLot.CommercialLotSubType == CommercialLotSubType.kEP11_BaseCampFuture)
			{
				return allLot;
			}
		}
		return null;
	}

	public static List<Lot> GetCommercialLots(CommercialLotSubType type)
	{
		List<CommercialLotSubType> list = new List<CommercialLotSubType>();
		list.Add(type);
		return GetCommercialLots(list);
	}

	public static List<Lot> GetCommercialLots(List<CommercialLotSubType> types)
	{
		List<Lot> list = null;
		if (AllLots != null && types != null && types.Count > 0)
		{
			foreach (Lot allLot in AllLots)
			{
				if (types.Contains(allLot.CommercialLotSubType))
				{
					if (list == null)
					{
						list = new List<Lot>();
					}
					list.Add(allLot);
				}
			}
		}
		return list;
	}

	public static void OnMovedInVacationWorld(Lot oldHomeLot, Lot newHomeLot)
	{
		Mailbox mailboxOnLot = Mailbox.GetMailboxOnLot(oldHomeLot);
		Mailbox mailboxOnLot2 = Mailbox.GetMailboxOnLot(newHomeLot);
		if (mailboxOnLot != null && mailboxOnLot2 != null)
		{
			mailboxOnLot.TransferDataToNewMailbox(mailboxOnLot2);
			mailboxOnLot.StopListenToReturnFromWorld();
			mailboxOnLot2.ListenToReturnFromWorld();
		}
		Household activeHousehold = Household.ActiveHousehold;
		if (activeHousehold == null || oldHomeLot == null || !oldHomeLot.IsBaseCampLotType)
		{
			return;
		}
		foreach (Sim allActor in activeHousehold.AllActors)
		{
			if (allActor.Bed is IBed bed && bed.LotCurrent == oldHomeLot)
			{
				bed.RelinquishOwnership(allActor, activeHousehold);
			}
		}
	}

	public static List<IDisturbingElectronicObject> GetAllDisturbingElectronics(Lot lot, int roomId)
	{
		List<IDisturbingElectronicObject> list = new List<IDisturbingElectronicObject>();
		if (lot == null)
		{
			return list;
		}
		IDisturbingElectronicObject[] objects = lot.GetObjects<IDisturbingElectronicObject>();
		Dictionary<Type, bool> dictionary = new Dictionary<Type, bool>(2);
		for (int i = 0; i < objects.Length; i++)
		{
			IDisturbingElectronicObject disturbingElectronicObject = objects[i];
			Type sharedDisturbanceType = disturbingElectronicObject.GetSharedDisturbanceType();
			if (!dictionary.ContainsKey(sharedDisturbanceType))
			{
				bool value = disturbingElectronicObject.IsWiredToShareDisturbance(objects);
				dictionary[sharedDisturbanceType] = value;
			}
			bool bWiredToShareDisturbance = dictionary[sharedDisturbanceType];
			if (IsDisturbingRoom(objects[i], roomId, bWiredToShareDisturbance))
			{
				list.Add(objects[i]);
			}
		}
		return list;
	}

	public static bool IsRoomBeingDisturbedByElectronics(Lot lot, int roomId)
	{
		List<IDisturbingElectronicObject> allDisturbingElectronics = GetAllDisturbingElectronics(lot, roomId);
		return allDisturbingElectronics.Count > 0;
	}

	public static void TurnOffDisturbingElectronics(Lot lot, int roomId)
	{
		List<IDisturbingElectronicObject> allDisturbingElectronics = GetAllDisturbingElectronics(lot, roomId);
		foreach (IDisturbingElectronicObject item in allDisturbingElectronics)
		{
			item.TurnOff();
		}
	}

	public static void ShowVenueOpenCloseNotificationIfNecessary(Lot lot, Sim sim)
	{
		if (lot == null || sim == null || sim.IsNPC || !lot.IsCommunityLot)
		{
			return;
		}
		bool flag = false;
		float openHour = 0f;
		float closingHour = 0f;
		DateAndTime dateAndTime = SimClock.CurrentTime();
		float hour = dateAndTime.Hour;
		if (Bartending.TryGetHoursOfOperation(lot, ref openHour, ref closingHour) && !SimClock.IsTimeBetweenTimes(hour, openHour, closingHour))
		{
			if (sVenuesThatShowClosingTNS == null)
			{
				sVenuesThatShowClosingTNS = new PairedListDictionary<ulong, DateAndTime>();
			}
			DateAndTime value = default;
			if (sVenuesThatShowClosingTNS.TryGetValue(lot.LotId, out value))
			{
				if (!SimClock.IsSameDay(value, dateAndTime))
				{
					flag = true;
				}
			}
			else
			{
				flag = true;
			}
		}
		if (flag)
		{
			sVenuesThatShowClosingTNS[lot.LotId] = dateAndTime;
			TNSNames tNSNames = TNSNames.VenueClosed;
			string name = lot.Name;
			if (string.IsNullOrEmpty(name))
			{
				tNSNames = TNSNames.VenueClosedNoName;
			}
			TNSNames notificationId = tNSNames;
			bool[] isTextFemale = new bool[1];
			NotificationSystem.Show(notificationId, null, null, null, null, isTextFemale, false, null, name, openHour, sim.SimDescription);
		}
	}
}
