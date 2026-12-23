using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActiveCareer;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.CelebritySystem;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.MapTags;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.Electronics;
using Sims3.Gameplay.Objects.Elevator;
using Sims3.Gameplay.Objects.Fishing;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Gardening;
using Sims3.Gameplay.Objects.Island;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.Gameplay.Objects.Vehicles;
using Sims3.Gameplay.Opportunities;
using Sims3.Gameplay.PetSystems;
using Sims3.Gameplay.Pools;
using Sims3.Gameplay.RealEstate;
using Sims3.Gameplay.Scenarios;
using Sims3.Gameplay.Seasons;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;
using Sims3.SimIFace.RouteDestinations;
using Sims3.UI;

namespace Sims3.Gameplay.Core;

[Persistable(FormatterType = typeof(LotFormatter))]
public class Lot : GameObject, IMetaObject, ICanHaveInvalidObjectId, ISupportMapTags, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
{
	private class TriggerVolumeInfo
	{
		public GameObject GameObject;

		public uint Footprint;

		public TriggerVolumeCallback TriggerVolumeCallback;
	}

	public delegate void TriggerVolumeCallback(Sim actor);

	[Persistable]
	private class SavedData
	{
		public DateAndTime mTimeOfLastBuildBuy = default;

		public AlarmManager mAlarmManager;

		public PuddleManager mPuddleManager;

		public FireManager mFireManager;

		public TombRoomManager mTombRoomManager;

		public LaundryManager mLaundryManager;

		public ResortManager mResortManager;

		public DateAndTime mTimeOfLastVisit = default;

		public OpportunityHelper mOpportunityHelper;

		public Scenario mMoveInScenario;

		public int mLastDisplayedLevel = int.MaxValue;

		public List<ReactionBroadcaster> mReactions = new List<ReactionBroadcaster>();

		public List<ReactionBroadcaster> mBroadcastersWithSims = new List<ReactionBroadcaster>();

		public SimDescription mLastDiedSim;

		public int mNumDeathsOnLot;

		public bool mShouldBlockAutomousInstrumentUsage;

		public List<int> mPublicResidentialRooms = new List<int>();

		public List<int> mHiddenRooms = new List<int>();

		public List<int> mSkippedLevels = new List<int>();

		public Dictionary<ObjectGuid, object> mDoorsToVirtualResidentDictionary = new Dictionary<ObjectGuid, object>();

		public bool mHasVirtualResidentialSlots;

		public DateAndTime mLastTimePranked = DateAndTime.Invalid;

		public int mCachedCost = -1;

		public List<Gig> mScheduledGigs = new List<Gig>();

		public Sim mProprietor;

		public DateAndTime mNextLeavesUpdateTime = DateAndTime.Invalid;

		public EggHuntController mEggHuntController;

		public ObjectGuid mHouseboatParent = ObjectGuid.InvalidObjectGuid;
	}

	private class AddOpportunityHelper
	{
		private Sim mSim;

		private OpportunityNames mOpportunity;

		public AddOpportunityHelper(Sim sim, OpportunityNames op)
		{
			mSim = sim;
			mOpportunity = op;
		}

		public void TryAddOpportunity()
		{
			mSim.OpportunityManager.AddOpportunityNow(mOpportunity, allowReject: true, allowSuppression: true);
		}
	}

	[Persistable]
	private class OpportunityHelper
	{
		public OpportunityNames OpportunityType;

		private Lot mLot;

		private ulong mLotId;

		private float mLength;

		private bool mActive;

		private AlarmHandle mActivateOpportunityAlarm = AlarmHandle.kInvalidHandle;

		private AlarmHandle mDeactivateOpportunityAlarm = AlarmHandle.kInvalidHandle;

		public Lot Lot
		{
			get
			{
				if (mLot != null)
				{
					return mLot;
				}
				Lot lot = LotManager.GetLot(mLotId);
				mLot = lot;
				return mLot;
			}
		}

		public bool Active => mActive;

		private OpportunityHelper()
		{
		}

		public OpportunityHelper(Lot lot, OpportunityNames op, DaysOfTheWeek startDay, float startTime, float length)
		{
			mLot = lot;
			mLotId = lot?.LotId ?? 0;
			OpportunityType = op;
			mLength = length;
			mActivateOpportunityAlarm = lot.AlarmManager.AddAlarmDayNonRepeating(startTime, startDay, ActivateOpportunity, "Activate location based opportunity", AlarmType.AlwaysPersisted, null);
		}

		private void ActivateOpportunity()
		{
			mActive = true;
			if (Household.ActiveHousehold != null)
			{
				foreach (Sim allActor in Household.ActiveHousehold.AllActors)
				{
					if (allActor.OpportunityManager != null)
					{
						allActor.OpportunityManager.SetupLocationBasedOpportunity(Lot);
					}
				}
			}
			mDeactivateOpportunityAlarm = Lot.AlarmManager.AddAlarm(mLength, TimeUnit.Hours, OpportunityTimedOut, "Deactive location-based opportunity", AlarmType.AlwaysPersisted, null);
		}

		public void CancelOpportunity()
		{
			Lot.AlarmManager.RemoveAlarm(mActivateOpportunityAlarm);
			mActivateOpportunityAlarm = AlarmHandle.kInvalidHandle;
			Lot.AlarmManager.RemoveAlarm(mDeactivateOpportunityAlarm);
			mDeactivateOpportunityAlarm = AlarmHandle.kInvalidHandle;
			DeactivateOpportunity();
		}

		private void OpportunityTimedOut()
		{
			bool flag = false;
			if (Household.ActiveHousehold != null)
			{
				foreach (Sim allActor in Household.ActiveHousehold.AllActors)
				{
					if (allActor.OpportunityManager != null)
					{
						Opportunity activeOpportunity = allActor.OpportunityManager.GetActiveOpportunity(OpportunityCategory.Special);
						if (activeOpportunity != null && activeOpportunity.Guid == OpportunityType)
						{
							flag = true;
							break;
						}
					}
				}
			}
			if (flag)
			{
				Opportunity staticOpportunity = OpportunityManager.GetStaticOpportunity(OpportunityType);
				StyledNotification.Format format = new StyledNotification.Format(Localization.LocalizeString("Core/Lot/Opportunity:Expired", staticOpportunity.Name), StyledNotification.NotificationStyle.kGameMessageNegative);
				StyledNotification.Show(format);
			}
			DeactivateOpportunity();
		}

		private void DeactivateOpportunity()
		{
			if (Household.ActiveHousehold != null)
			{
				foreach (Sim allActor in Household.ActiveHousehold.AllActors)
				{
					if (allActor.OpportunityManager != null)
					{
						allActor.OpportunityManager.TearDownLocationBasedOpportunity(Lot);
					}
				}
			}
			foreach (Sim sim in Lot.GetSims())
			{
				sim.Motives.RemoveMotive(CommodityKind.DoLocationOpportunity);
			}
			mActive = false;
			Lot.DestroyOpportunity();
		}
	}

	public enum MetaAutonomyType
	{
		None,
		Residential,
		BigPark,
		SmallPark,
		Pool,
		Graveyard,
		Library,
		Gym,
		ArtGallery,
		FishingVenue,
		BeachVenue,
		MiscellaneousExpectingPeople,
		MiscellaneousEmpty,
		Dojo,
		Market,
		ChineseGarden,
		Nectary,
		MarketSmall,
		BaseCamp,
		ConsignmentStore,
		Laundromat,
		Salon,
		FireStation,
		Junkyard,
		JunkyardNoVisitors,
		Hangout,
		DiveBarSports,
		DiveBarIrish,
		DiveBarCriminal,
		CocktailLoungeAsian,
		CocktailLoungeVampire,
		CocktailLoungeCelebrity,
		DanceClubRave,
		DanceClubPool,
		DanceClubLiveMusic,
		HorseRanch,
		DogPark,
		CatJungle,
		PetStore,
		EquestrianCenter,
		Bistro,
		PerformanceClub,
		PrivateVenue,
		BigShow,
		PotionShopConsignmentStore,
		WerewolfBar,
		Mausoleum,
		Arboretum,
		GypsyCaravan,
		VaultOfAntiquity,
		FestivalLot,
		Dormitory,
		Fraternity,
		Sorority,
		StudentUnion,
		RebelHangout,
		UniversityHangout,
		NerdShop,
		Arcade,
		CoffeeShop,
		GroupSciencePark,
		Resort,
		Diving,
		Port,
		BaseCampFuture,
		BotEmporium,
		CommunityLivingCenter,
		Cafeteria,
		GalleryShop,
		RecreationPark,
		Wasteland,
		FutureBar,
		ServoBotArena,
		StellarObservatory,
		DerelictFutureBeach
	}

	public abstract class LotSubTypeData
	{
		public string LocalizationStringKey;

		public bool IsVisible;

		public List<WorldType> WorldTypeAllowed;

		public List<WorldName> WorldAllowed;

		public LotSubTypeData(XmlDbRow row)
		{
			if (row.GetString("WorldName") == "None")
			{
				WorldAllowed = new List<WorldName>();
			}
			else
			{
				ParserFunctions.TryParseCommaSeparatedList(row["WorldName"], out WorldAllowed, WorldName.Undefined);
				if (WorldAllowed.Count == 0)
				{
					WorldAllowed = null;
				}
			}
			ParserFunctions.TryParseCommaSeparatedList(row["WorldType"], out WorldTypeAllowed, WorldType.Undefined);
			IsVisible = row.GetBool("Visible");
		}

		public bool IsAllowedWorld(WorldName worldName)
		{
			if (WorldAllowed == null)
			{
				return true;
			}
			return WorldAllowed.Contains(worldName);
		}

		public bool IsAllowWorldType(WorldType type)
		{
			if (WorldTypeAllowed == null || WorldTypeAllowed.Count == 0)
			{
				return true;
			}
			return WorldTypeAllowed.Contains(type);
		}
	}

	public class CommercialSubTypeData : LotSubTypeData
	{
		public CommercialLotSubType CommercialLotSubType;

		public bool AutoPlaceable;

		public bool HouseboatValid;

		public bool CanWorkOutOn;

		public CommercialSubTypeData(XmlDbRow row)
			: base(row)
		{
			LocalizationStringKey = "Gameplay/Excel/Venues/CommuntiyTypes:" + row["LocalizedNameKey"];
			CanWorkOutOn = row.GetBool("CanWorkOutOn");
		}
	}

	public class ResidentialSubTypeData : LotSubTypeData
	{
		public ResidentialLotSubType ResidentialLotSubType;

		public ResidentialSubTypeData(XmlDbRow row)
			: base(row)
		{
			LocalizationStringKey = "Gameplay/Excel/Venues/ResidentialTypes:" + row["LocalizedNameKey"];
		}
	}

	private delegate bool QueriesTestFn(IGameObject obj);

	private interface IObjectCache
	{
		int Version { get; }

		List<T> GetObjectsInRoom<T>(int roomId) where T : class, IGameObject;

		void Refresh();

		void RefreshUsers();
	}

	private class ObjectCache<T> : IObjectCache where T : class, IGameObject
	{
		private Dictionary<int, List<T>> mObjectCache;

		private Lot mLotOwner;

		private int mVersion;

		public int Version => mVersion;

		public ObjectCache(Lot owner)
		{
			mObjectCache = new Dictionary<int, List<T>>();
			mLotOwner = owner;
			mVersion = 0;
			Refresh();
		}

		public void RefreshUsers()
		{
			mVersion++;
		}

		public void Refresh()
		{
			mObjectCache.Clear();
			T[] objects = mLotOwner.GetObjects<T>();
			for (int i = 0; i < objects.Length; i++)
			{
				T val = objects[i];
				if (val is IPortalConnectionObject portalConnectionObject)
				{
					int[] roomConnections = portalConnectionObject.GetRoomConnections();
					foreach (int roomId in roomConnections)
					{
						AddObjectToRoom(val, roomId);
					}
				}
				else
				{
					AddObjectToRoom(val, val.RoomId);
				}
			}
			mVersion++;
		}

		private void AddObjectToRoom(T obj, int roomId)
		{
			if (!mObjectCache.ContainsKey(roomId))
			{
				mObjectCache.Add(roomId, new List<T>());
			}
			mObjectCache[roomId].Add(obj);
		}

		public List<U> GetObjectsInRoom<U>(int roomId) where U : class, IGameObject
		{
			return (GetObjectsInRoom(roomId) as List<U>) ?? new List<U>();
		}

		private List<T> GetObjectsInRoom(int roomId)
		{
			mObjectCache.TryGetValue(roomId, out var value);
			return value;
		}
	}

	public delegate bool OnAllowedInRoomCheck(int srcRoom, Sim sim);

	public struct LotMetrics(bool dirty)
	{
		public int BedCount = 0;

		public int FridgeCount = 0;

		public bool Dirty = dirty;

		public bool HasBotBed = false;
	}

	public delegate bool RouteRandomNPCSimsToLotTest(Sim sim, Lot lot);

	public class NearbyLot : IComparable<NearbyLot>
	{
		public readonly Lot Lot;

		public readonly float Distance;

		public NearbyLot(Lot lot, float distance)
		{
			Lot = lot;
			Distance = distance;
		}

		public int CompareTo(NearbyLot other)
		{
			if (other.Distance > Distance)
			{
				return -1;
			}
			if (other.Distance < Distance)
			{
				return 1;
			}
			return 0;
		}
	}

	[Persistable]
	internal class HouseboatUninstallHelper
	{
		internal List<ulong> Sims;

		internal ulong HouseholdId;

		internal HouseboatUninstallHelper()
		{
		}

		internal void DoHouseboatUninstallBehavior()
		{
			Simulator.Sleep(0u);
			foreach (ulong sim in Sims)
			{
				SimDescription simDescription = SimDescription.Find(sim);
				if (simDescription == null)
				{
					continue;
				}
				Sim createdSim = simDescription.CreatedSim;
				if (createdSim != null)
				{
					Lot lotCurrent = createdSim.LotCurrent;
					if (lotCurrent != null)
					{
						lotCurrent.LotId.ToString();
						_ = lotCurrent.Name;
					}
					if (createdSim.IsNPC && createdSim.Household != null && createdSim.Household.HouseholdId == HouseholdId)
					{
						createdSim.Destroy();
					}
					else
					{
						createdSim.SetObjectToReset();
					}
					Simulator.Sleep(0u);
				}
			}
		}
	}

	public class LotComparator : IComparable
	{
		internal Lot mLot;

		internal uint mCount;

		internal LotComparator(Lot l, uint count)
		{
			mLot = l;
			mCount = count;
		}

		public int CompareTo(object obj)
		{
			LotComparator lotComparator = obj as LotComparator;
			return lotComparator.mCount.CompareTo(mCount);
		}
	}

	private const string sCommonTestLocalizationKey = "Gameplay/Core/VisitLot";

	public const int kInvalidRoomId = 36863;

	private const int kCorners = 4;

	private const float kMinutesPerTriggerVolumeCheck = 0.1f;

	private const uint kHashObjects = 1695690031u;

	private const uint kLatestNewspaper = 129830637u;

	private const uint kOverrideFrontDoor = 151081945u;

	private const uint kDoorIsHouseholdList = 170418785u;

	private const uint kDoorList = 170418795u;

	private const uint kResidentList = 170418801u;

	private ulong mLotId;

	private Vector3 mPosition;

	private Vector3[] mLotEntryPnts = new Vector3[0];

	private float mLotEntryRadius;

	private Corners mCorners;

	private Matrix44 mWorldToLotTransform = Matrix44.Invalid;

	private Household mHousehold;

	private List<Household> mVirtualSlotHouseholds = new List<Household>();

	private List<SimDescription> mVirtualSlotSims = new List<SimDescription>();

	private bool[] mImportedDoorIsHouseholdList;

	private List<ObjectGuid> mImportedDoorList;

	private ulong[] mImportedResidentList;

	private LotDisplayLevelInfo mDisplayLevelInfo;

	public ArrayList Checks = new ArrayList();

	private ArrayList mMetaAds = new ArrayList();

	private VisualEffect mLotwideVfx;

	private AlarmHandle mVfxAlarmHandle = AlarmHandle.kInvalidHandle;

	private List<Sim> mSims = new List<Sim>();

	private List<Sim> mAnimals = new List<Sim>();

	private bool mbNeedPrivacyUpdate;

	private PortalPathPlanHandler mOnPortalPathPlanHandler;

	public bool WasPurchasedFurnished = true;

	private Dictionary<int, List<GameObject>> mObjectsToLookAtPerRoom = new Dictionary<int, List<GameObject>>();

	private float mLastTime;

	private bool mIsEditable;

	public bool DisplayLevelChanged;

	public bool FrontDoorCalculatedValidated;

	public bool FrontDoorOverrideValidated;

	public bool BestRouteIntoLotLocationValidated;

	private Vector3 mBestRouteIntoLotLocation = Vector3.Invalid;

	private string mName;

	private string mDescription;

	private string mAddress;

	private string mAddressLocalizationKey;

	private string mFileName;

	private LotType mLotType;

	private ResidentialLotSubType mResidentialSubType;

	private CommercialLotSubType mCommercialSubType;

	private INewspaper mLatestNewspaper;

	private bool mbIsEP10HouseboatLot;

	private AlarmHandle mCheckMailTimer;

	private AlarmHandle mEmptyTrashTimer;

	private AlarmHandle mGardenOutsideTimer;

	private AlarmHandle mGoHomeForSeasonChangeTimer;

	private float mRandomChanceThatChangesOnceADay;

	private StreetParking mStreetParking;

	private bool mAllowBuildBuyEdit = true;

	private bool mIsEnchanted;

	private AlarmHandle mEnchantmentAlarmHandle = AlarmHandle.kInvalidHandle;

	private long mEnchantmentStartTime;

	private float mSearchForZombieInterval;

	private List<TriggerVolumeInfo> mTriggerVolumeCallbacks = new List<TriggerVolumeInfo>();

	private AlarmHandle mTriggerVolumeAlarmHandle = AlarmHandle.kInvalidHandle;

	private VenueAmbienceManager mVenueAmbienceManager;

	private SavedData mSavedData;

	[Persistable(false)]
	private LotMetrics mLotMetrics = new LotMetrics(dirty: true);

	[Persistable(false)]
	private static ulong sBuildBuyOnThisLotCheatLotID = 0uL;

	private bool mIsPrivateVenueOpen;

	[TunableComment("The min number of arty objects needed on a venue before the game will think it is an art gallery")]
	[Tunable]
	private static int kNumArtObjectsToConstituteAnArtGallery = 10;

	[Tunable]
	[TunableComment("The min number of graveyard objects needed on a venue before the game will think it is graveyard")]
	private static int kNumGraveyardObjectsToConstituteAGraveyard = 4;

	[TunableComment("The min number of mausoleums needed on a venue before the game will think it is graveyard")]
	[Tunable]
	private static int kNumMausoleumsToConstituteAGraveyard = 1;

	[Tunable]
	[TunableComment("The min number of fishing spots needed on a venue before the game will think it is fishing venue")]
	private static int kNumFishingSpotsToConstituteAFishingVenue = 1;

	[TunableComment("The min number of beach objects needed on a venue before the game will think it is a beach")]
	[Tunable]
	private static int kNumBeachObjectsToConstituteABeach = 1;

	[Tunable]
	[TunableComment("The min number of bookshelfs needed on a venue before the game will think it is a library")]
	private static int kNumBookshelfsToConstituteALibrary = 4;

	[Tunable]
	[TunableComment("The min number of gym objects needed on a venue before the game will think it is a gym")]
	private static int kNumGymObjectsToConstituteAGym = 6;

	[Tunable]
	[TunableComment("The min number of park objects needed on a venue before the game will think it is a park")]
	private static int kNumParkObjectsToConstituteAPark = 1;

	[Tunable]
	[TunableComment("The min number of pools needed on a venue before the game will think it is a swimming pool")]
	private static int kNumPoolsToConstituteASwimmingPool = 1;

	[Tunable]
	[TunableComment("The min number of days between a sim making consecutive autonomous visits to lots")]
	private static float kAutonomousVisitFrequencyInDays = 3f;

	[Tunable]
	[TunableComment("The angle in degrees around the door vector when routing to the door")]
	private static float kConeAngleWhenRoutingToDoor = 110f;

	[TunableComment("The number of ticks that an inactive lot delays.")]
	[Tunable]
	private static uint kInactiveLotSleepTicks = 30u;

	[TunableComment("Min number of hours between autonomous visits to the player's lot")]
	[Tunable]
	private static float kMinTimeSinceLastVisitForActiveLot = 24f;

	[Tunable]
	[TunableComment("Min number of hours between autonomous visits to the player's lot")]
	private static float kMinTimeSinceLastVisitForNPCLot = 3f;

	[Tunable]
	[TunableComment("The number of park-objects before the park counts as a big park.")]
	private static uint kNumParkObjectsForBigPark = 10u;

	[Tunable]
	[TunableComment("Unit: Sim minutes. The min number of minutes a Sim will wait outside a rabbit hole after being inside.")]
	private static float kMinRestTimeOutsideRabbitHole = 15f;

	[TunableComment("Unit: Sim minutes. The max number of minutes a Sim will wait outside a rabbit hole after being inside.")]
	[Tunable]
	private static float kMaxRestTimeOutsideRabbitHole = 35f;

	[Tunable]
	[TunableComment("Unit: 0 - 100. The percentage chance of a Sim bringing other members of his household when going to a community lot")]
	private static float kChanceOfBringingOtherPeopleToCommunityLot = 20f;

	[TunableComment("Unit: 0 - 100. The percentage chance of a Sim bringing a pet of his household when going to a community lot that allows them")]
	[Tunable]
	private static float kChanceOfBringingPetsToCommunityLot = 50f;

	[Tunable]
	[TunableComment("Unit: 0 - 100. The percentage chance of a Sim traveling by car to a venue")]
	private static float kChanceOfGoingToCommunityLotByCar = 50f;

	[Tunable]
	[TunableComment("Unit: Sim hours. Amount of time sim will hang around the world lot without getting user directed interactions before going home.")]
	public static float kTimeToWaitForInstructions = 2f;

	[TunableComment("Unit: Sim hours. Amount of time sim will hang around the world lot without getting user directed interactions before going home when in a negative mood.")]
	[Tunable]
	public static float kTimeToWaitForInstructionsWhenInNegativeMood = 0.4f;

	[Tunable]
	[TunableComment("While finding the front door, any door at level x will have an additional weight of this tunable times x. Positive float. Constraint > 1. Initial GPE default 100f.")]
	public static float kWeightForConsideringFrontDoorOnHigherFloors = 100f;

	[Tunable]
	[TunableComment("While finding the front door, any electronic gate will their suitability multiplied by this value.")]
	public static float kWeightForConsideringElectronicGates = 0.1f;

	[TunableComment("Min Distance to use when radial routing to the mailbox on a lot.")]
	[Tunable]
	public static float kMailboxRouteMin = 0f;

	[TunableComment("Max Distance to use when radial routing to the mailbox on a lot.")]
	[Tunable]
	public static float kMailboxRouteMax = 1f;

	[Tunable]
	[TunableComment("Min Distance to use when radial routing with horse to the mailbox on a lot.")]
	public static float kMailboxHorseRouteMin = 0f;

	[TunableComment("Max Distance to use when radial routing with horse to the mailbox on a lot.")]
	[Tunable]
	public static float kMailboxHorseRouteMax = 5f;

	[TunableComment("Pct [0...1] weight given to the inital room size.  Used in front door suitability.")]
	[Tunable]
	public static float kFrontRoomInitialRoomDesiredWeight = 1f;

	[Tunable]
	[TunableComment("Pct [0...1] weight given to the total size of all rooms.  Used in front door suitability.")]
	public static float kFrontRoomTotalWeight = 1f;

	[TunableComment("Pct [0...1] weight given to the number of connected rooms.  Used in front door suitability.")]
	[Tunable]
	public static float kFrontRoomConnectedWeight = 1f;

	[TunableComment("Max total size of all connected rooms, in quadrants.  Used in front door suitability.")]
	[Tunable]
	public static uint kFrontRoomTotalQuadrantCount = 600u;

	[Tunable]
	[TunableComment("Min total size of all connected rooms, in quadrants.  Used in front door suitability.")]
	public static uint kFrontRoomMinTotalQuadrantCount = 64u;

	[TunableComment("Min number of connected rooms.  Used in front door suitability.")]
	[Tunable]
	public static uint kFrontRoomMinConnectedRoomCount = 0u;

	[Tunable]
	[TunableComment("Prefer initial rooms of at least this size, in quadrants.  Used in front door suitability.")]
	public static float kFrontRoomInitialRoomDesiredQuadrantCount = 150f;

	[Tunable]
	[TunableComment("Prefer front rooms connected to at least this many other rooms.  Used in front door suitability.")]
	public static float kFrontRoomDesiredConnectedRoomCount = 3f;

	[TunableComment("Weighting given to suitability of a front room over distance of door to mailbox.  [0...1], where a value of 1 can override distance completely.")]
	[Tunable]
	public static float kFrontRoomSuitabilityWeight = 0.75f;

	[Tunable]
	[TunableComment("Range: Lot Name Array Description:  The names of the lots in China that we don't want sims to choose the front door as their location to route to when going to this lot.")]
	private static string[] kLotNamesDontRouteToFrontDoorChina = new string[1] { "EP01/World/China/LotName:ShangSimlaMarket" };

	[TunableComment("Range: Lot Name Array Description:  The names of the lots in Egypt that we don't want sims to choose the front door as their location to route to when going to this lot.")]
	[Tunable]
	private static string[] kLotNamesDontRouteToFrontDoorEgypt = new string[1] { "EP01/World/Egypt/LotName:AlSimharaMarket" };

	[Tunable]
	[TunableComment("Range: Lot Name Array Description:  The names of the lots in France that we don't want sims to choose the front door as their location to route to when going to this lot.")]
	private static string[] kLotNamesDontRouteToFrontDoorFrance = new string[1] { "EP01/World/France/LotName:LeCimetiereDesSims" };

	[TunableComment("The number of hours that must pass before a lot can be pranked again.")]
	[Tunable]
	public static float kPrankCooldownHours = 24f;

	[Tunable]
	[TunableComment("The amount that Enchant House improves the environment score")]
	public static float kEnchantmentEnvironmentBoost = 10f;

	[TunableComment("The duration of the Enchant House effects, in Sim minutes")]
	[Tunable]
	public static float kEnchantmentDuration = 240f;

	[TunableComment("The duration between updates to check to see if the Enchant House effect is over")]
	[Tunable]
	public static float kCheckEnchantmentInterval = 5f;

	[TunableComment("The number of effects to spawn on each interval.")]
	[Tunable]
	public static int kNumEnchantmentEffectsToSpawn = 10;

	[Tunable]
	[TunableComment("The number of Zombies on the lot before they start dancing")]
	public static int kNumZombiesToDance = 3;

	[TunableComment("Time interval between searching for zombie on the lot, in sim minutes")]
	[Tunable]
	public static float kSearchForZombieInterval = 3f;

	[Tunable]
	[TunableComment("Venue types that should penalize the meta-autonomy score when it's raining or hailing.")]
	public static MetaAutonomyVenueType[] kMetaAutonomyVenueTypesToPenalizeScoreInRainOrHail = new MetaAutonomyVenueType[11]
	{
		MetaAutonomyVenueType.WinterFestival,
		MetaAutonomyVenueType.SpringFestival,
		MetaAutonomyVenueType.SummerFestival,
		MetaAutonomyVenueType.FallFestival,
		MetaAutonomyVenueType.BigPark,
		MetaAutonomyVenueType.SmallPark,
		MetaAutonomyVenueType.BeachVenue,
		MetaAutonomyVenueType.FishingVenue,
		MetaAutonomyVenueType.DogPark,
		MetaAutonomyVenueType.CatJungle,
		MetaAutonomyVenueType.Pool
	};

	[TunableComment("For venues affected by kMetaAutonomyVenueTypesToPenalizeScoreInRainOrHail, what the score should be multiplied by after all other calculations.")]
	[Tunable]
	public static float kkMetaAutonomyPenaltyScoreMultiplier = 0.1f;

	[TunableComment("Range: (0.0-1.0) This value is multiplied by the cost of a lot (meaning cost of the empty lot and the value of all objects on the lot) to get the rent amount charged per week while living in an apartment lot.")]
	[Tunable]
	public static float kApartmentLotRentMultiplier = 0.1f;

	[TunableComment("Meta autonomy multiplier to go to a resort where you are already checked in (for when you had to leave it for whatever reason)")]
	[Tunable]
	public static float kMetaAutonomyMultiplierAtCheckedInResort = 3f;

	public static MetaAutonomyType[] ParkTypes = new MetaAutonomyType[7]
	{
		MetaAutonomyType.SmallPark,
		MetaAutonomyType.BigPark,
		MetaAutonomyType.FestivalLot,
		MetaAutonomyType.DogPark,
		MetaAutonomyType.CatJungle,
		MetaAutonomyType.HorseRanch,
		MetaAutonomyType.RecreationPark
	};

	private MetaAutonomyType mMetaAutonomyType = MetaAutonomyType.MiscellaneousEmpty;

	public static List<CommercialSubTypeData> sCommnunityTypeData = new List<CommercialSubTypeData>();

	public static List<ResidentialSubTypeData> sResidentialTypeData = new List<ResidentialSubTypeData>();

	private List<ActiveTopic> mActiveTopics = new List<ActiveTopic>();

	private CommodityInteractionMap mCommodityInteractionMap;

	[Persistable(false)]
	private List<CommodityInteractionMap> mAllCommodityInteractionMaps = new List<CommodityInteractionMap>();

	public BuildableShell[] BuildableShells = new BuildableShell[0];

	public bool IsCelebrityLot;

	public bool IsPurchaseableVenue;

	private Dictionary<Type, IObjectCache> mObjectCaches = new Dictionary<Type, IObjectCache>();

	[Persistable(false)]
	private int mNumberOfPrivacySituations;

	[Persistable(false)]
	private Dictionary<int, List<OnAllowedInRoomCheck>> mRoomRestrictionCheckCallbacks = new Dictionary<int, List<OnAllowedInRoomCheck>>();

	private static List<sbyte> sRandomLevels;

	[TunableComment("The time-delta(in Sim hours) between checking if the Sim should get his mail")]
	[Tunable]
	private static float kMailCheckTimerIncrease = 1f;

	[Tunable]
	[TunableComment("The earliest time (in Sim hours) at which neighbors will check their mail")]
	private static float kMailCheckBeginTime = 6f;

	[TunableComment("The latest time (in Sim hours) at which neighbors will check their mail")]
	[Tunable]
	private static float kMailCheckEndTime = 22f;

	[TunableComment("The time-delta(in Sim hours) between checking if the Sim should empty his trash")]
	[Tunable]
	private static float kEmptyTrashTimerIncrease = 1f;

	[Tunable]
	[TunableComment("The earliest time (in Sim hours) at which neighbors will empty their trash")]
	private static float kEmptyTrashBeginTime = 6f;

	[Tunable]
	[TunableComment("The latest time (in Sim hours) at which neighbors will empty their trash")]
	private static float kEmptyTrashEndTime = 22f;

	[TunableComment("The time-delta(in Sim hours) between checking if the Sim should garden")]
	[Tunable]
	private static float kGardenOutsideTimerIncrease = 1f;

	[Tunable]
	[TunableComment("The earliest time (in Sim hours) at which neighbors will garden")]
	private static float kGardenOutsideBeginTime = 6f;

	[Tunable]
	[TunableComment("The latest time (in Sim hours) at which neighbors will garden")]
	private static float kGardenOutsideEndTime = 22f;

	public static List<ulong> PlayerNeighbors = new List<ulong>();

	private static int kNumPlayerNeighborHouseholds = 3;

	[CompilerGenerated]
	private static Predicate<GameObject> <>9__CachedAnonymousMethodDelegate1;

	[CompilerGenerated]
	private static Predicate<RabbitHole> <>9__CachedAnonymousMethodDelegate3;

	[CompilerGenerated]
	private static GreyedOutTooltipCallback <>9__CachedAnonymousMethodDelegatec;

	[CompilerGenerated]
	private static GreyedOutTooltipCallback <>9__CachedAnonymousMethodDelegatee;

	public StreetParking StreetParking
	{
		get
		{
			if (IsHouseboatLot())
			{
				Houseboat houseboat = GetHouseboat();
				if (houseboat != null && houseboat.CurrentStatus == Houseboat.Status.Docked)
				{
					Lot portLot = houseboat.GetPortLot();
					if (portLot != null)
					{
						return portLot.StreetParking;
					}
				}
				return null;
			}
			return mStreetParking;
		}
		set
		{
			mStreetParking = value;
		}
	}

	private List<Gig> mScheduledGigs
	{
		get
		{
			return mSavedData.mScheduledGigs;
		}
		set
		{
			mSavedData.mScheduledGigs = value;
		}
	}

	public Sim mProprietor
	{
		get
		{
			return mSavedData.mProprietor;
		}
		set
		{
			mSavedData.mProprietor = value;
		}
	}

	public bool HasActiveLocationOpportunity
	{
		get
		{
			if (mSavedData.mOpportunityHelper != null)
			{
				return mSavedData.mOpportunityHelper.Active;
			}
			return false;
		}
	}

	private OpportunityHelper CurrentOpportunity => mSavedData.mOpportunityHelper;

	public OpportunityNames OpportunityType => mSavedData.mOpportunityHelper?.OpportunityType ?? OpportunityNames.Undefined;

	public static float AutonomousVisitFrequencyInDays => kAutonomousVisitFrequencyInDays;

	public static float ConeAngleWhenRoutingToDoor => kConeAngleWhenRoutingToDoor;

	public static float MinRestTimeOutsideRabbitHole => kMinRestTimeOutsideRabbitHole;

	public static float MaxRestTimeOutsideRabbitHole => kMaxRestTimeOutsideRabbitHole;

	public static float ChanceOfBringingOtherPeopleToCommunityLot => kChanceOfBringingOtherPeopleToCommunityLot;

	public static float ChanceOfBringingPetsToCommunityLot => kChanceOfBringingPetsToCommunityLot;

	public static float ChanceOfGoingToCommunityLotByCar => kChanceOfGoingToCommunityLotByCar;

	public MetaAutonomyType GetMetaAutonomyType => mMetaAutonomyType;

	private int NumSimsGoingToOrAtThisLot
	{
		get
		{
			int num = 0;
			foreach (Sim reference in ReferenceList)
			{
				if (reference.LotCurrent != this)
				{
					num++;
					if (reference.CurrentInteraction is VisitCommunityLot visitCommunityLot)
					{
						num += visitCommunityLot.NumFollowers;
					}
				}
			}
			int count = mSims.Count;
			return num + count;
		}
	}

	public CommodityInteractionMap Map => mCommodityInteractionMap;

	public int NumRecentVenueCounts => 0;

	public ulong LotId => mLotId;

	public virtual bool IsWorldLot => false;

	public bool IsEditable
	{
		get
		{
			return mIsEditable;
		}
		set
		{
			mIsEditable = value;
		}
	}

	public bool IsJunkyardLot
	{
		get
		{
			if (CommercialLotSubType != CommercialLotSubType.kEP2_Junkyard)
			{
				return CommercialLotSubType == CommercialLotSubType.kEP2_JunkyardNoVisitors;
			}
			return true;
		}
	}

	public Corners Corners => mCorners;

	public Vector3[] LotEntryPnts => mLotEntryPnts;

	public float LotEntryRadius => mLotEntryRadius;

	public Matrix44 WorldToLotTransform => mWorldToLotTransform;

	public Household Household => mHousehold;

	public Household EffectiveHousehold
	{
		get
		{
			if (Household.ActiveHousehold == null || Household.ActiveHousehold.RealEstateManager.FindProperty(this) == null)
			{
				return mHousehold;
			}
			return Household.ActiveHousehold;
		}
	}

	public List<Household> VirtualSlotHouseholds => mVirtualSlotHouseholds;

	public List<SimDescription> VirtualSlotSims => mVirtualSlotSims;

	public bool HasVirtualResidentialSlots
	{
		get
		{
			if (mSavedData.mHasVirtualResidentialSlots)
			{
				return IsResidentialLot;
			}
			return false;
		}
	}

	public int VirtualSlotsFilled => ((mVirtualSlotHouseholds != null) ? mVirtualSlotHouseholds.Count : 0) + ((mVirtualSlotSims != null) ? mVirtualSlotSims.Count : 0);

	public int RoofLevel
	{
		get
		{
			UpdateDisplayLevelInfo();
			return mDisplayLevelInfo.mMax;
		}
	}

	public bool HasBasement
	{
		get
		{
			UpdateDisplayLevelInfo();
			return mDisplayLevelInfo.mMin < 0;
		}
	}

	public DateAndTime TimeOfLastBuildBuy
	{
		get
		{
			return mSavedData.mTimeOfLastBuildBuy;
		}
		set
		{
			mSavedData.mTimeOfLastBuildBuy = value;
		}
	}

	public SimDescription LastDiedSim
	{
		get
		{
			return mSavedData.mLastDiedSim;
		}
		set
		{
			mSavedData.mLastDiedSim = value;
		}
	}

	public int NumDeathsOnLot
	{
		get
		{
			return mSavedData.mNumDeathsOnLot;
		}
		set
		{
			mSavedData.mNumDeathsOnLot = value;
		}
	}

	public bool ShouldBlockAutomousInstrumentUsage
	{
		get
		{
			return mSavedData.mShouldBlockAutomousInstrumentUsage;
		}
		set
		{
			mSavedData.mShouldBlockAutomousInstrumentUsage = value;
		}
	}

	public INewspaper LatestNewspaper
	{
		get
		{
			return mLatestNewspaper;
		}
		set
		{
			mLatestNewspaper = value;
		}
	}

	public EggHuntController CurrEggHuntController
	{
		get
		{
			return mSavedData.mEggHuntController;
		}
		set
		{
			mSavedData.mEggHuntController = value;
		}
	}

	public int RequiredDivingLevel
	{
		get
		{
			IScubaBuoy[] objects = GetObjects<IScubaBuoy>();
			if (objects != null && objects.Length > 0)
			{
				return objects[0].RequiredDivingSkill;
			}
			return -1;
		}
		set
		{
			IScubaBuoy[] objects = GetObjects<IScubaBuoy>();
			if (objects != null && objects.Length > 0)
			{
				objects[0].RequiredDivingSkill = value;
			}
		}
	}

	public int CurrentLotDisplayLevel
	{
		get
		{
			UpdateDisplayLevelInfo();
			return mDisplayLevelInfo.mCurrent;
		}
	}

	public int InitialLotDisplayLevel
	{
		get
		{
			UpdateDisplayLevelInfo();
			return mDisplayLevelInfo.mInitialDisplayLevel;
		}
	}

	public int LastDisplayedLevel
	{
		get
		{
			return mSavedData.mLastDisplayedLevel;
		}
		set
		{
			mSavedData.mLastDisplayedLevel = value;
		}
	}

	public ArrayList MetaAds => mMetaAds;

	public override Vector3 Position => mPosition;

	public override Vector3 DisplayPosition
	{
		get
		{
			if (World.GetWorldToHouseboatDisplayPosition(LotId, mPosition, out var outPos))
			{
				return outPos;
			}
			return mPosition;
		}
	}

	public string Name
	{
		get
		{
			mName = RawName;
			if (IsCommunityLot)
			{
				SeasonalLotMarker[] objects = GetObjects<SeasonalLotMarker>();
				if (objects.Length > 0)
				{
					string lotName = objects[0].LotName;
					if (!string.IsNullOrEmpty(lotName))
					{
						return lotName;
					}
				}
			}
			return mName;
		}
		set
		{
			if (CommercialLotSubType == CommercialLotSubType.kEP8_Festival)
			{
				SeasonalLotMarker[] objects = GetObjects<SeasonalLotMarker>();
				if (objects.Length > 0)
				{
					SeasonalLotMarker seasonalLotMarker = objects[0];
					string lotName = seasonalLotMarker.LotName;
					if (!string.IsNullOrEmpty(lotName))
					{
						seasonalLotMarker.LotName = value;
					}
				}
			}
			else
			{
				RawName = value;
			}
		}
	}

	public string RawName
	{
		get
		{
			if (string.IsNullOrEmpty(mName))
			{
				string lotNameKey = World.GetLotNameKey(mLotId);
				if (!string.IsNullOrEmpty(lotNameKey))
				{
					if (Localization.HasLocalizationString(lotNameKey))
					{
						mName = Localization.LocalizeString(lotNameKey);
					}
					else
					{
						mName = lotNameKey;
					}
				}
				else
				{
					mName = World.GetLotName(mLotId);
				}
			}
			return mName;
		}
		set
		{
			World.SetLotName(mLotId, value);
			mName = World.GetLotName(mLotId);
		}
	}

	public string NameLocalizationKey => World.GetLotNameKey(mLotId);

	public string Description
	{
		get
		{
			if (string.IsNullOrEmpty(mDescription))
			{
				mDescription = World.GetLotDescription(mLotId);
			}
			return mDescription;
		}
		set
		{
			World.SetLotDescription(mLotId, value);
			mDescription = World.GetLotDescription(mLotId);
		}
	}

	public string DescriptionLocalizationKey => World.GetLotDescriptionKey(mLotId);

	public string Address
	{
		get
		{
			string addressLocalizationKey = AddressLocalizationKey;
			if (!string.IsNullOrEmpty(addressLocalizationKey))
			{
				if (Localization.HasLocalizationString(addressLocalizationKey))
				{
					mAddress = Localization.LocalizeString(addressLocalizationKey);
				}
				else
				{
					mAddress = addressLocalizationKey;
				}
			}
			else if (mAddress == null)
			{
				mAddress = string.Empty;
			}
			return mAddress;
		}
	}

	public string AddressLocalizationKey
	{
		get
		{
			if (string.IsNullOrEmpty(mAddressLocalizationKey))
			{
				mAddressLocalizationKey = World.GetLotAddressKey(mLotId);
			}
			return mAddressLocalizationKey;
		}
	}

	public string FileName
	{
		get
		{
			if (string.IsNullOrEmpty(mFileName))
			{
				mFileName = World.GetLotSaveFileName(mLotId);
			}
			return mFileName;
		}
	}

	public LotType LotType
	{
		get
		{
			return mLotType;
		}
		set
		{
			LotType lotType = mLotType;
			mLotType = value;
			World.SetLotType(mLotId, mLotType);
			mResidentialSubType = ResidentialLotSubType.kResidentialUndefined;
			mCommercialSubType = CommercialLotSubType.kCommercialUndefined;
			if (lotType != mLotType)
			{
				RealEstateManager.OnLotUpdateType(this);
			}
			EnsureLotObjects();
		}
	}

	public ResidentialLotSubType ResidentialLotSubType
	{
		get
		{
			return mResidentialSubType;
		}
		set
		{
			if (LotType == LotType.Residential && value != mResidentialSubType)
			{
				mResidentialSubType = value;
				World.SetResidentialLotSubType(LotId, mResidentialSubType);
			}
		}
	}

	public bool IsReservedForPlayer
	{
		get
		{
			if (LotType == LotType.Residential)
			{
				if (mResidentialSubType != ResidentialLotSubType.kEP10_PrivateLot)
				{
					return mResidentialSubType == ResidentialLotSubType.kEP1_PlayerOwnable;
				}
				return true;
			}
			return false;
		}
	}

	public CommercialLotSubType CommercialLotSubType
	{
		get
		{
			return GetOutwardFacingLotSubType(mCommercialSubType);
		}
		set
		{
			if (LotType == LotType.Commercial && value != mCommercialSubType)
			{
				mCommercialSubType = value;
				World.SetCommercialLotSubType(LotId, mCommercialSubType);
			}
		}
	}

	public bool IsBaseCampLotType
	{
		get
		{
			if (GetOutwardFacingLotSubType(mCommercialSubType) != CommercialLotSubType.kEP1_BaseCamp)
			{
				return GetOutwardFacingLotSubType(mCommercialSubType) == CommercialLotSubType.kEP11_BaseCampFuture;
			}
			return true;
		}
	}

	public bool IsFutureBaseCampLotType => GetOutwardFacingLotSubType(mCommercialSubType) == CommercialLotSubType.kEP11_BaseCampFuture;

	public bool IsOwned
	{
		get
		{
			if (GameUtils.IsOnVacation() || GameUtils.IsFutureWorld())
			{
				return RealEstateManager.IsVacationLotOwned(Household.ActiveHousehold, GameUtils.GetCurrentWorld(), LotId);
			}
			return false;
		}
	}

	public bool IsControllable
	{
		get
		{
			if (!GameStates.IsBuildBuyLikeState)
			{
				if (Household.ActiveHousehold != null)
				{
					return Household.ActiveHousehold.RealEstateManager.FindVenueProperty(this) != null;
				}
				return false;
			}
			return true;
		}
	}

	public bool IsHomeLotOfVacationingFamily
	{
		get
		{
			if (GameStates.IsEditingOtherTown && mHousehold != null)
			{
				return mHousehold.IsActive;
			}
			return false;
		}
	}

	public bool IsPark
	{
		get
		{
			switch (GetMetaAutonomyType)
			{
			case MetaAutonomyType.BigPark:
			case MetaAutonomyType.SmallPark:
			case MetaAutonomyType.HorseRanch:
			case MetaAutonomyType.DogPark:
			case MetaAutonomyType.CatJungle:
			case MetaAutonomyType.FestivalLot:
			case MetaAutonomyType.RecreationPark:
				return true;
			default:
				return false;
			}
		}
	}

	public bool IsParkVenueType
	{
		get
		{
			switch (GetMetaAutonomyVenueType())
			{
			case MetaAutonomyVenueType.SmallPark:
			case MetaAutonomyVenueType.BigPark:
			case MetaAutonomyVenueType.HorseRanch:
			case MetaAutonomyVenueType.DogPark:
			case MetaAutonomyVenueType.CatJungle:
			case MetaAutonomyVenueType.SpringFestival:
			case MetaAutonomyVenueType.SummerFestival:
			case MetaAutonomyVenueType.FallFestival:
			case MetaAutonomyVenueType.WinterFestival:
			case MetaAutonomyVenueType.ConstructionFestival:
			case MetaAutonomyVenueType.RecreationPark:
				return true;
			default:
				return false;
			}
		}
	}

	public uint LotSubType => LotType switch
	{
		LotType.Residential => (uint)ResidentialLotSubType, 
		LotType.Commercial => (uint)CommercialLotSubType, 
		_ => 0u, 
	};

	public bool IsCommunityLot
	{
		get
		{
			if (mLotType == LotType.Commercial)
			{
				return !IsDormitoryLot;
			}
			return false;
		}
	}

	public bool IsResidentialLot
	{
		get
		{
			if (mLotType != LotType.Residential)
			{
				return IsDormitoryLot;
			}
			return true;
		}
	}

	public bool IsDivingLot => mCommercialSubType == CommercialLotSubType.kEP10_Diving;

	public bool IsDormitoryLot
	{
		get
		{
			if (CommercialLotSubType != CommercialLotSubType.kEP9_Dormitory && CommercialLotSubType != CommercialLotSubType.kEP9_Fraternity)
			{
				return CommercialLotSubType == CommercialLotSubType.kEP9_Sorority;
			}
			return true;
		}
	}

	public bool IsCoedDormitoryLot => CommercialLotSubType == CommercialLotSubType.kEP9_Dormitory;

	public bool IsFraternityLot => CommercialLotSubType == CommercialLotSubType.kEP9_Fraternity;

	public bool IsSororityLot => CommercialLotSubType == CommercialLotSubType.kEP9_Sorority;

	public bool IsApartmentLot => ResidentialLotSubType == ResidentialLotSubType.kEP9_Apartment;

	public override int Cost => mSavedData.mCachedCost;

	public int RentalCost => (int)((float)Cost * kApartmentLotRentMultiplier);

	public AlarmManager AlarmManager
	{
		get
		{
			if (mSavedData.mAlarmManager == null)
			{
				return AlarmManager.Global;
			}
			return mSavedData.mAlarmManager;
		}
	}

	public PuddleManager PuddleManager => mSavedData.mPuddleManager;

	public FireManager FireManager => mSavedData.mFireManager;

	public TombRoomManager TombRoomManager
	{
		get
		{
			return mSavedData.mTombRoomManager;
		}
		set
		{
			mSavedData.mTombRoomManager = value;
		}
	}

	public LaundryManager LaundryManager
	{
		get
		{
			return mSavedData.mLaundryManager;
		}
		set
		{
			mSavedData.mLaundryManager = value;
		}
	}

	public ResortManager ResortManager
	{
		get
		{
			return mSavedData.mResortManager;
		}
		set
		{
			mSavedData.mResortManager = value;
		}
	}

	public VenueAmbienceManager VenueAmbienceManager => mVenueAmbienceManager;

	public Scenario MoveInScenario
	{
		get
		{
			return mSavedData.mMoveInScenario;
		}
		set
		{
			mSavedData.mMoveInScenario = value;
		}
	}

	public DateAndTime LastTimePranked
	{
		get
		{
			return mSavedData.mLastTimePranked;
		}
		set
		{
			mSavedData.mLastTimePranked = value;
		}
	}

	public DateAndTime NextLeavesUpdateTime
	{
		get
		{
			return mSavedData.mNextLeavesUpdateTime;
		}
		set
		{
			mSavedData.mNextLeavesUpdateTime = value;
		}
	}

	public bool IsRentable => RentScheduler.IsRentableMetaAutonomyType(mMetaAutonomyType);

	public DateAndTime TimeOfLastVisit
	{
		get
		{
			return mSavedData.mTimeOfLastVisit;
		}
		set
		{
			mSavedData.mTimeOfLastVisit = value;
		}
	}

	public bool BuildBuyEnabledOnLot
	{
		get
		{
			return mAllowBuildBuyEdit;
		}
		set
		{
			mAllowBuildBuyEdit = value;
			World.SetLotBuildBuyEnabledFlag(mLotId, value);
		}
	}

	public bool IsPartiallyInSea => World.GetLotIsPartiallyInSea(mLotId);

	public bool BuildBuyOnThisLotCheatEnabled
	{
		get
		{
			return sBuildBuyOnThisLotCheatLotID == LotId;
		}
		set
		{
			if (value)
			{
				sBuildBuyOnThisLotCheatLotID = LotId;
			}
			else
			{
				sBuildBuyOnThisLotCheatLotID = 0uL;
			}
		}
	}

	public bool IsPrivateVenueOpen
	{
		get
		{
			return mIsPrivateVenueOpen;
		}
		set
		{
			mIsPrivateVenueOpen = value;
		}
	}

	public bool HasZombieDanceStereo
	{
		get
		{
			if (ZombieDanceTimeOut.Instance() != null)
			{
				return ZombieDanceTimeOut.Instance().HasStereoOnTheLot(LotId);
			}
			return false;
		}
	}

	public bool IsFutureDescendantLot
	{
		get
		{
			if (mHousehold != null && mHousehold.IsFutureDescendantHousehold)
			{
				return true;
			}
			return false;
		}
	}

	protected override bool UsableByCommonInteractions => false;

	public string ComboBoxDisplayMember
	{
		get
		{
			string text = $"0x{mLotId:x16}";
			string text2 = (IsCommunityLot ? "C " : "R ");
			if (Household != null)
			{
				return text2 + Household.Name + " (" + text + ")";
			}
			RabbitHole[] objects = GetObjects<RabbitHole>();
			if (objects.Length == 1)
			{
				return text2 + objects[0].GetType().Name + " (" + text + ")";
			}
			return text2 + text;
		}
	}

	public bool HasPrivacySituation => mNumberOfPrivacySituations > 0;

	public bool AreHolidayHouseLightsEnabled => World.LotAreHolidayHouseLightsEnabled(mLotId);

	public override bool IsOutside
	{
		get
		{
			if (LotType == LotType.Residential)
			{
				return false;
			}
			return true;
		}
	}

	public override bool IsInPublicResidentialRoom => false;

	public override bool IsInHiddenResidentialRoom => false;

	public bool IsPlayerHomeLot
	{
		get
		{
			if (Sim.ActiveActor != null)
			{
				return this == Sim.ActiveActor.LotHome;
			}
			return false;
		}
	}

	public static Lot PlayerHomeLot
	{
		get
		{
			if (Sim.ActiveActor != null)
			{
				return Sim.ActiveActor.LotHome;
			}
			return null;
		}
	}

	public bool IsActive => LotManager.ActiveLot == this;

	public bool ShouldSimulate
	{
		get
		{
			if (LotManager.ActiveLot != this && !IsWorldLot && (Sim.ActiveActor == null || this != Sim.ActiveActor.LotCurrent))
			{
				return LotType == LotType.Commercial;
			}
			return true;
		}
	}

	public event PortalPathPlanHandler PortalPathPlan
	{
		add
		{
			if (mOnPortalPathPlanHandler == null && value != null)
			{
				Route.SetPortalLockStatus(LotId, locked: true);
			}
			mOnPortalPathPlanHandler = (PortalPathPlanHandler)Delegate.Combine(mOnPortalPathPlanHandler, value);
			mbNeedPrivacyUpdate = true;
		}
		remove
		{
			mbNeedPrivacyUpdate = true;
			mOnPortalPathPlanHandler = (PortalPathPlanHandler)Delegate.Remove(mOnPortalPathPlanHandler, value);
			if (mOnPortalPathPlanHandler == null)
			{
				Route.SetPortalLockStatus(LotId, locked: false);
				UpdateDoorPrivacy();
			}
		}
	}

	protected static string CommonTestLocalizeString(string name, params object[] parameters)
	{
		return Localization.LocalizeString("Gameplay/Core/VisitLot:" + name, parameters);
	}

	protected static string CommonTestLocalizeString(bool isFemale, string name, params object[] parameters)
	{
		return Localization.LocalizeString(isFemale, "Gameplay/Core/VisitLot:" + name, parameters);
	}

	public void AddLocationBasedOpportunity(DaysOfTheWeek day, float startTime, float endTime, OpportunityNames op)
	{
		float length = (endTime - startTime + 24f) % 24f;
		OpportunityManager.AddLocationBasedOpportunity(op, mLotId);
		mSavedData.mOpportunityHelper = new OpportunityHelper(this, op, day, startTime, length);
	}

	public bool CancelCurrentOpportunity()
	{
		if (mSavedData != null && mSavedData.mOpportunityHelper != null)
		{
			mSavedData.mOpportunityHelper.CancelOpportunity();
			return true;
		}
		return false;
	}

	private void DestroyOpportunity()
	{
		if (mSavedData.mOpportunityHelper != null)
		{
			OpportunityManager.RemoveLocationBasedOpportunity(mSavedData.mOpportunityHelper.OpportunityType);
		}
		mSavedData.mOpportunityHelper = null;
	}

	public void TryAddLocationOpportunity(Sim sim)
	{
		if (!sim.SimDescription.ToddlerOrBelow && !sim.HasOpportunity(OpportunityCategory.Special) && CurrentOpportunity != null && CurrentOpportunity.Active)
		{
			sim.Motives.CreateMotive(CommodityKind.DoLocationOpportunity);
			if (sim.IsSelectable)
			{
				AddOpportunityHelper addOpportunityHelper = new AddOpportunityHelper(sim, CurrentOpportunity.OpportunityType);
				Simulator.AddObject(new OneShotFunctionTask(addOpportunityHelper.TryAddOpportunity));
			}
		}
	}

	public void VerifyLocationOpportunity()
	{
		if (CurrentOpportunity != null)
		{
			Opportunity staticOpportunity = OpportunityManager.GetStaticOpportunity(CurrentOpportunity.OpportunityType);
			if (staticOpportunity != null && !OpportunityManager.CheckTargetLotRequirement(staticOpportunity, this))
			{
				CurrentOpportunity.CancelOpportunity();
			}
		}
	}

	public void TryFailLocationOpportunity(Sim sim)
	{
		if (CurrentOpportunity != null)
		{
			sim.Motives.RemoveMotive(CommodityKind.DoLocationOpportunity);
			if (sim.IsSelectable && sim.HasOpportunity(OpportunityCategory.Special))
			{
				sim.OpportunityManager.FailOpportunity(CurrentOpportunity.OpportunityType);
			}
		}
	}

	public void AddRoomLookAt(GameObject gameObject, int roomId)
	{
		if (!mObjectsToLookAtPerRoom.TryGetValue(roomId, out var value))
		{
			value = new List<GameObject>();
			mObjectsToLookAtPerRoom.Add(roomId, value);
		}
		value.Add(gameObject);
	}

	public bool RemoveRoomLookAt(GameObject gameObject, int roomId)
	{
		if (mObjectsToLookAtPerRoom.TryGetValue(roomId, out var value))
		{
			return value.Remove(gameObject);
		}
		return false;
	}

	public void ValidateNoLeakedLookAts(GameObject gameObject)
	{
		foreach (List<GameObject> value in mObjectsToLookAtPerRoom.Values)
		{
			value.Remove(gameObject);
		}
	}

	public List<GameObject> ObjectsToLookAtInRoom(int roomId)
	{
		mObjectsToLookAtPerRoom.TryGetValue(roomId, out var value);
		return value;
	}

	public List<GameObject> ObjectsToLookAtInRoom(int roomId, bool includeSims)
	{
		List<GameObject> list = ObjectsToLookAtInRoom(roomId);
		if (list != null && !includeSims)
		{
			list.RemoveAll((GameObject o) => o is Sim);
			if (list.Count == 0)
			{
				list = null;
			}
		}
		return list;
	}

	public void CalculateMetaAutonomyTypeAndConsiderAddingToPublicMetaObjects()
	{
		if (LotType == LotType.Residential)
		{
			mMetaAutonomyType = MetaAutonomyType.Residential;
		}
		else
		{
			UpdateCommercialMetaAutonomyType();
			switch (mMetaAutonomyType)
			{
			case MetaAutonomyType.BigPark:
			case MetaAutonomyType.SmallPark:
			case MetaAutonomyType.Pool:
			case MetaAutonomyType.Graveyard:
			case MetaAutonomyType.Library:
			case MetaAutonomyType.Gym:
			case MetaAutonomyType.ArtGallery:
			case MetaAutonomyType.FishingVenue:
			case MetaAutonomyType.BeachVenue:
			case MetaAutonomyType.MiscellaneousExpectingPeople:
			case MetaAutonomyType.Dojo:
			case MetaAutonomyType.Market:
			case MetaAutonomyType.ChineseGarden:
			case MetaAutonomyType.Nectary:
			case MetaAutonomyType.MarketSmall:
			case MetaAutonomyType.BaseCamp:
			case MetaAutonomyType.ConsignmentStore:
			case MetaAutonomyType.Laundromat:
			case MetaAutonomyType.Salon:
			case MetaAutonomyType.FireStation:
			case MetaAutonomyType.Junkyard:
			case MetaAutonomyType.Hangout:
			case MetaAutonomyType.DiveBarSports:
			case MetaAutonomyType.DiveBarIrish:
			case MetaAutonomyType.DiveBarCriminal:
			case MetaAutonomyType.CocktailLoungeAsian:
			case MetaAutonomyType.CocktailLoungeVampire:
			case MetaAutonomyType.CocktailLoungeCelebrity:
			case MetaAutonomyType.DanceClubRave:
			case MetaAutonomyType.DanceClubPool:
			case MetaAutonomyType.DanceClubLiveMusic:
			case MetaAutonomyType.HorseRanch:
			case MetaAutonomyType.PetStore:
			case MetaAutonomyType.EquestrianCenter:
			case MetaAutonomyType.Bistro:
			case MetaAutonomyType.PerformanceClub:
			case MetaAutonomyType.PrivateVenue:
			case MetaAutonomyType.BigShow:
			case MetaAutonomyType.PotionShopConsignmentStore:
			case MetaAutonomyType.WerewolfBar:
			case MetaAutonomyType.Mausoleum:
			case MetaAutonomyType.Arboretum:
			case MetaAutonomyType.GypsyCaravan:
			case MetaAutonomyType.VaultOfAntiquity:
			case MetaAutonomyType.FestivalLot:
			case MetaAutonomyType.Dormitory:
			case MetaAutonomyType.Fraternity:
			case MetaAutonomyType.Sorority:
			case MetaAutonomyType.StudentUnion:
			case MetaAutonomyType.RebelHangout:
			case MetaAutonomyType.UniversityHangout:
			case MetaAutonomyType.NerdShop:
			case MetaAutonomyType.Arcade:
			case MetaAutonomyType.CoffeeShop:
			case MetaAutonomyType.GroupSciencePark:
			case MetaAutonomyType.Resort:
			case MetaAutonomyType.Diving:
			case MetaAutonomyType.Port:
			case MetaAutonomyType.BaseCampFuture:
			case MetaAutonomyType.BotEmporium:
			case MetaAutonomyType.CommunityLivingCenter:
			case MetaAutonomyType.Cafeteria:
			case MetaAutonomyType.GalleryShop:
			case MetaAutonomyType.RecreationPark:
			case MetaAutonomyType.Wasteland:
			case MetaAutonomyType.FutureBar:
			case MetaAutonomyType.DerelictFutureBeach:
				Sims3.Gameplay.Autonomy.Autonomy.AddPublicMetaObject(this);
				break;
			case MetaAutonomyType.DogPark:
			case MetaAutonomyType.CatJungle:
			{
				Sims3.Gameplay.Autonomy.Autonomy.AddPublicMetaObject(this);
				IPetBowl[] objects = GetObjects<IPetBowl>();
				foreach (IPetBowl petBowl in objects)
				{
					petBowl.OnHandToolPlacementOnTerrainBase();
				}
				break;
			}
			}
		}
		UpdateActiveTopics();
	}

	private void UpdateCommercialMetaAutonomyType()
	{
		MetaAutonomyType metaAutonomyType = mMetaAutonomyType;
		if (mCommercialSubType == CommercialLotSubType.kCommercialUndefined)
		{
			uint num = CountObjects<IParkObject>();
			mMetaAutonomyType = MetaAutonomyType.MiscellaneousExpectingPeople;
			if (CountObjects<IGraveyardObject>() >= kNumGraveyardObjectsToConstituteAGraveyard || CountObjects<IMausoleum>() >= kNumMausoleumsToConstituteAGraveyard)
			{
				mMetaAutonomyType = MetaAutonomyType.Graveyard;
			}
			else if (CountObjects<IGymObject>() >= kNumGymObjectsToConstituteAGym)
			{
				mMetaAutonomyType = MetaAutonomyType.Gym;
			}
			else if (CountObjects<Bookshelf>() >= kNumBookshelfsToConstituteALibrary)
			{
				mMetaAutonomyType = MetaAutonomyType.Library;
			}
			else if (CountObjects<IPainting>() + CountObjects<ISculpture>() >= kNumArtObjectsToConstituteAnArtGallery)
			{
				mMetaAutonomyType = MetaAutonomyType.ArtGallery;
			}
			else if (GetSwimmingPoolCount() >= kNumPoolsToConstituteASwimmingPool)
			{
				mMetaAutonomyType = MetaAutonomyType.Pool;
			}
			else if (CountObjects<IBeachObject>() >= kNumBeachObjectsToConstituteABeach)
			{
				mMetaAutonomyType = MetaAutonomyType.BeachVenue;
			}
			else if (num < kNumParkObjectsToConstituteAPark && CountObjects<FishingSpot>() >= kNumFishingSpotsToConstituteAFishingVenue)
			{
				mMetaAutonomyType = MetaAutonomyType.FishingVenue;
			}
			else if (num >= kNumParkObjectsToConstituteAPark && CountObjects<RabbitHole>() == 0)
			{
				if (num >= kNumParkObjectsForBigPark)
				{
					mMetaAutonomyType = MetaAutonomyType.BigPark;
				}
				else
				{
					mMetaAutonomyType = MetaAutonomyType.SmallPark;
				}
			}
			else if (CountObjects<ISchoolRabbitHole>() != 0 || CountObjects<IPoliceStation>() != 0 || CountObjects<IBusinessRabbitHole>() != 0 || CountObjects<ICriminalRabbitHole>() != 0 || CountObjects<IScienceLab>() != 0 || CountObjects<IMilitaryBase>() != 0)
			{
				mMetaAutonomyType = MetaAutonomyType.MiscellaneousEmpty;
			}
		}
		else
		{
			switch (mCommercialSubType)
			{
			case CommercialLotSubType.kEP2_Salon:
			case CommercialLotSubType.kEP5_Salon:
				mMetaAutonomyType = MetaAutonomyType.Salon;
				break;
			case CommercialLotSubType.kEP2_ConsignmentStore:
			case CommercialLotSubType.kEP5_ConsignmentStore:
				mMetaAutonomyType = MetaAutonomyType.ConsignmentStore;
				break;
			case CommercialLotSubType.kEP2_Laundromat:
				mMetaAutonomyType = MetaAutonomyType.Laundromat;
				break;
			case CommercialLotSubType.kEP1_Market:
				mMetaAutonomyType = MetaAutonomyType.Market;
				break;
			case CommercialLotSubType.kEP1_Nectary:
				mMetaAutonomyType = MetaAutonomyType.Nectary;
				break;
			case CommercialLotSubType.kEP1_ChineseGarden:
				mMetaAutonomyType = MetaAutonomyType.ChineseGarden;
				break;
			case CommercialLotSubType.kEP1_Dojo:
				mMetaAutonomyType = MetaAutonomyType.Dojo;
				break;
			case CommercialLotSubType.kSmallPark:
				mMetaAutonomyType = MetaAutonomyType.SmallPark;
				break;
			case CommercialLotSubType.kBigPark:
				mMetaAutonomyType = MetaAutonomyType.BigPark;
				break;
			case CommercialLotSubType.kGraveyard:
				mMetaAutonomyType = MetaAutonomyType.Graveyard;
				break;
			case CommercialLotSubType.kPool:
				mMetaAutonomyType = MetaAutonomyType.Pool;
				break;
			case CommercialLotSubType.kLibrary:
				mMetaAutonomyType = MetaAutonomyType.Library;
				break;
			case CommercialLotSubType.kGym:
				mMetaAutonomyType = MetaAutonomyType.Gym;
				break;
			case CommercialLotSubType.kArtGallery:
				mMetaAutonomyType = MetaAutonomyType.ArtGallery;
				break;
			case CommercialLotSubType.kFishingSpot:
				mMetaAutonomyType = MetaAutonomyType.FishingVenue;
				break;
			case CommercialLotSubType.kBeach:
				mMetaAutonomyType = MetaAutonomyType.BeachVenue;
				break;
			case CommercialLotSubType.kMisc_NoVisitors:
				mMetaAutonomyType = MetaAutonomyType.MiscellaneousEmpty;
				break;
			case CommercialLotSubType.kEP1_MarketSmall:
				mMetaAutonomyType = MetaAutonomyType.MarketSmall;
				break;
			case CommercialLotSubType.kEP1_LandmarkTomb:
			case CommercialLotSubType.kEP1_HiddenTomb:
				mMetaAutonomyType = MetaAutonomyType.MiscellaneousEmpty;
				break;
			case CommercialLotSubType.kEP1_BaseCamp:
				mMetaAutonomyType = MetaAutonomyType.BaseCamp;
				break;
			case CommercialLotSubType.kEP2_FireStation:
			case CommercialLotSubType.kEP5_FireStation:
				mMetaAutonomyType = MetaAutonomyType.FireStation;
				break;
			case CommercialLotSubType.kEP2_Junkyard:
			case CommercialLotSubType.kEP5_Junkyard:
				mMetaAutonomyType = MetaAutonomyType.Junkyard;
				break;
			case CommercialLotSubType.kEP2_JunkyardNoVisitors:
				mMetaAutonomyType = MetaAutonomyType.JunkyardNoVisitors;
				break;
			case CommercialLotSubType.kHangout:
				mMetaAutonomyType = MetaAutonomyType.Hangout;
				break;
			case CommercialLotSubType.kEP3_DiveBarCriminal:
			case CommercialLotSubType.kEP5_DiveBarCriminal:
				mMetaAutonomyType = MetaAutonomyType.DiveBarCriminal;
				break;
			case CommercialLotSubType.kEP3_DiveBarIrish:
				mMetaAutonomyType = MetaAutonomyType.DiveBarIrish;
				break;
			case CommercialLotSubType.kEP3_DiveBarSports:
				mMetaAutonomyType = MetaAutonomyType.DiveBarSports;
				break;
			case CommercialLotSubType.kEP3_CocktailLoungeAsian:
				mMetaAutonomyType = MetaAutonomyType.CocktailLoungeAsian;
				break;
			case CommercialLotSubType.kEP3_CocktailLoungeCelebrity:
				mMetaAutonomyType = MetaAutonomyType.CocktailLoungeCelebrity;
				break;
			case CommercialLotSubType.kEP3_CocktailLoungeVampire:
				mMetaAutonomyType = MetaAutonomyType.CocktailLoungeVampire;
				break;
			case CommercialLotSubType.kEP3_DanceClubRave:
				mMetaAutonomyType = MetaAutonomyType.DanceClubRave;
				break;
			case CommercialLotSubType.kEP3_DanceClubLiveMusic:
				mMetaAutonomyType = MetaAutonomyType.DanceClubLiveMusic;
				break;
			case CommercialLotSubType.kEP3_DanceClubPool:
				mMetaAutonomyType = MetaAutonomyType.DanceClubPool;
				break;
			case CommercialLotSubType.kEP5_HorseRanch:
				mMetaAutonomyType = MetaAutonomyType.HorseRanch;
				break;
			case CommercialLotSubType.kEP5_DogPark:
				mMetaAutonomyType = MetaAutonomyType.DogPark;
				break;
			case CommercialLotSubType.kEP5_CatJungle:
				mMetaAutonomyType = MetaAutonomyType.CatJungle;
				break;
			case CommercialLotSubType.kEP5_PetStore:
				mMetaAutonomyType = MetaAutonomyType.PetStore;
				break;
			case CommercialLotSubType.kEP5_EquestrianCenter:
			case CommercialLotSubType.kEP5_EquestrianCenterSmall:
				mMetaAutonomyType = MetaAutonomyType.MiscellaneousEmpty;
				break;
			case CommercialLotSubType.kEP6_Bistro:
				mMetaAutonomyType = MetaAutonomyType.Bistro;
				break;
			case CommercialLotSubType.kEP6_PerformanceClub:
				mMetaAutonomyType = MetaAutonomyType.PerformanceClub;
				break;
			case CommercialLotSubType.kEP6_PrivateVenue:
				mMetaAutonomyType = MetaAutonomyType.PrivateVenue;
				break;
			case CommercialLotSubType.kEP6_BigShow:
				mMetaAutonomyType = MetaAutonomyType.BigShow;
				break;
			case CommercialLotSubType.kEP7_PotionShopConsignmentStore:
				mMetaAutonomyType = MetaAutonomyType.PotionShopConsignmentStore;
				break;
			case CommercialLotSubType.kEP7_WerewolfBar:
				mMetaAutonomyType = MetaAutonomyType.WerewolfBar;
				break;
			case CommercialLotSubType.kEP7_Mausoleum:
				mMetaAutonomyType = MetaAutonomyType.Mausoleum;
				break;
			case CommercialLotSubType.kEP7_Arboretum:
				mMetaAutonomyType = MetaAutonomyType.Arboretum;
				break;
			case CommercialLotSubType.kEP7_GypsyCaravan:
				mMetaAutonomyType = MetaAutonomyType.GypsyCaravan;
				break;
			case CommercialLotSubType.kEP7_VaultOfAntiquity:
				mMetaAutonomyType = MetaAutonomyType.VaultOfAntiquity;
				break;
			case CommercialLotSubType.kEP8_Festival:
				mMetaAutonomyType = MetaAutonomyType.FestivalLot;
				break;
			case CommercialLotSubType.kEP9_Dormitory:
				mMetaAutonomyType = MetaAutonomyType.Dormitory;
				break;
			case CommercialLotSubType.kEP9_Fraternity:
				mMetaAutonomyType = MetaAutonomyType.Fraternity;
				break;
			case CommercialLotSubType.kEP9_Sorority:
				mMetaAutonomyType = MetaAutonomyType.Sorority;
				break;
			case CommercialLotSubType.kEP9_StudentUnion:
				mMetaAutonomyType = MetaAutonomyType.StudentUnion;
				break;
			case CommercialLotSubType.kEP9_RebelHangout:
				mMetaAutonomyType = MetaAutonomyType.RebelHangout;
				break;
			case CommercialLotSubType.kEP9_UniversityHangout:
				mMetaAutonomyType = MetaAutonomyType.UniversityHangout;
				break;
			case CommercialLotSubType.kEP9_NerdShop:
				mMetaAutonomyType = MetaAutonomyType.NerdShop;
				break;
			case CommercialLotSubType.kEP9_Arcade:
				mMetaAutonomyType = MetaAutonomyType.Arcade;
				break;
			case CommercialLotSubType.kEP9_CoffeeShop:
				mMetaAutonomyType = MetaAutonomyType.CoffeeShop;
				break;
			case CommercialLotSubType.kEP9_GroupSciencePark:
				mMetaAutonomyType = MetaAutonomyType.GroupSciencePark;
				break;
			case CommercialLotSubType.kEP10_Resort:
				mMetaAutonomyType = MetaAutonomyType.Resort;
				break;
			case CommercialLotSubType.kEP10_Diving:
				mMetaAutonomyType = MetaAutonomyType.Diving;
				break;
			case CommercialLotSubType.kEP10_Port:
				mMetaAutonomyType = MetaAutonomyType.Port;
				break;
			case CommercialLotSubType.kEP11_BaseCampFuture:
				mMetaAutonomyType = MetaAutonomyType.BaseCampFuture;
				break;
			case CommercialLotSubType.kEP11_BotEmporium:
				mMetaAutonomyType = MetaAutonomyType.BotEmporium;
				break;
			case CommercialLotSubType.kEP11_CommunityLivingCenter:
				mMetaAutonomyType = MetaAutonomyType.CommunityLivingCenter;
				break;
			case CommercialLotSubType.kEP11_Cafeteria:
				mMetaAutonomyType = MetaAutonomyType.Cafeteria;
				break;
			case CommercialLotSubType.kEP11_GalleryShop:
				mMetaAutonomyType = MetaAutonomyType.GalleryShop;
				break;
			case CommercialLotSubType.kEP11_RecreationPark:
				mMetaAutonomyType = MetaAutonomyType.RecreationPark;
				break;
			case CommercialLotSubType.kEP11_Wasteland:
				mMetaAutonomyType = MetaAutonomyType.Wasteland;
				break;
			case CommercialLotSubType.kEP11_FutureBar:
				mMetaAutonomyType = MetaAutonomyType.FutureBar;
				break;
			case CommercialLotSubType.kEP11_ServoBotArena:
				mMetaAutonomyType = MetaAutonomyType.ServoBotArena;
				break;
			case CommercialLotSubType.kEP11_StellarObservatory:
				mMetaAutonomyType = MetaAutonomyType.StellarObservatory;
				break;
			case CommercialLotSubType.kEP11_DerelictFutureBeach:
				mMetaAutonomyType = MetaAutonomyType.DerelictFutureBeach;
				break;
			default:
				mMetaAutonomyType = MetaAutonomyType.MiscellaneousExpectingPeople;
				break;
			}
		}
		if (mMetaAutonomyType != metaAutonomyType)
		{
			RealEstateManager.OnLotUpdateType(this);
		}
	}

	private CommercialLotSubType GetCommercialLotSubTypeFromMetaAutonomyType()
	{
		return GetCommercialLotSubTypeFromMetaAutonomyType(mMetaAutonomyType);
	}

	public static CommercialLotSubType GetCommercialLotSubTypeFromMetaAutonomyType(MetaAutonomyType type)
	{
		return type switch
		{
			MetaAutonomyType.BigPark => CommercialLotSubType.kBigPark, 
			MetaAutonomyType.SmallPark => CommercialLotSubType.kSmallPark, 
			MetaAutonomyType.Pool => CommercialLotSubType.kPool, 
			MetaAutonomyType.Graveyard => CommercialLotSubType.kGraveyard, 
			MetaAutonomyType.Library => CommercialLotSubType.kLibrary, 
			MetaAutonomyType.Gym => CommercialLotSubType.kGym, 
			MetaAutonomyType.ArtGallery => CommercialLotSubType.kArtGallery, 
			MetaAutonomyType.FishingVenue => CommercialLotSubType.kFishingSpot, 
			MetaAutonomyType.BeachVenue => CommercialLotSubType.kBeach, 
			MetaAutonomyType.Dojo => CommercialLotSubType.kEP1_Dojo, 
			MetaAutonomyType.Market => CommercialLotSubType.kEP1_Market, 
			MetaAutonomyType.ChineseGarden => CommercialLotSubType.kEP1_ChineseGarden, 
			MetaAutonomyType.Nectary => CommercialLotSubType.kEP1_Nectary, 
			MetaAutonomyType.MarketSmall => CommercialLotSubType.kEP1_MarketSmall, 
			MetaAutonomyType.BaseCamp => CommercialLotSubType.kEP1_BaseCamp, 
			MetaAutonomyType.ConsignmentStore => CommercialLotSubType.kEP2_ConsignmentStore, 
			MetaAutonomyType.Laundromat => CommercialLotSubType.kEP2_Laundromat, 
			MetaAutonomyType.Salon => CommercialLotSubType.kEP2_Salon, 
			MetaAutonomyType.FireStation => CommercialLotSubType.kEP2_FireStation, 
			MetaAutonomyType.Junkyard => CommercialLotSubType.kEP2_Junkyard, 
			MetaAutonomyType.JunkyardNoVisitors => CommercialLotSubType.kEP2_JunkyardNoVisitors, 
			MetaAutonomyType.Hangout => CommercialLotSubType.kHangout, 
			MetaAutonomyType.DiveBarCriminal => CommercialLotSubType.kEP3_DiveBarCriminal, 
			MetaAutonomyType.DiveBarIrish => CommercialLotSubType.kEP3_DiveBarIrish, 
			MetaAutonomyType.DiveBarSports => CommercialLotSubType.kEP3_DiveBarSports, 
			MetaAutonomyType.CocktailLoungeAsian => CommercialLotSubType.kEP3_CocktailLoungeAsian, 
			MetaAutonomyType.CocktailLoungeCelebrity => CommercialLotSubType.kEP3_CocktailLoungeCelebrity, 
			MetaAutonomyType.CocktailLoungeVampire => CommercialLotSubType.kEP3_CocktailLoungeVampire, 
			MetaAutonomyType.DanceClubLiveMusic => CommercialLotSubType.kEP3_DanceClubLiveMusic, 
			MetaAutonomyType.DanceClubPool => CommercialLotSubType.kEP3_DanceClubPool, 
			MetaAutonomyType.DanceClubRave => CommercialLotSubType.kEP3_DanceClubRave, 
			MetaAutonomyType.HorseRanch => CommercialLotSubType.kEP5_HorseRanch, 
			MetaAutonomyType.DogPark => CommercialLotSubType.kEP5_DogPark, 
			MetaAutonomyType.CatJungle => CommercialLotSubType.kEP5_CatJungle, 
			MetaAutonomyType.PetStore => CommercialLotSubType.kEP5_PetStore, 
			MetaAutonomyType.EquestrianCenter => CommercialLotSubType.kEP5_EquestrianCenter, 
			MetaAutonomyType.FestivalLot => CommercialLotSubType.kEP8_Festival, 
			MetaAutonomyType.MiscellaneousEmpty => CommercialLotSubType.kMisc_NoVisitors, 
			MetaAutonomyType.Bistro => CommercialLotSubType.kEP6_Bistro, 
			MetaAutonomyType.PerformanceClub => CommercialLotSubType.kEP6_PerformanceClub, 
			MetaAutonomyType.PrivateVenue => CommercialLotSubType.kEP6_PrivateVenue, 
			MetaAutonomyType.BigShow => CommercialLotSubType.kEP6_BigShow, 
			MetaAutonomyType.PotionShopConsignmentStore => CommercialLotSubType.kEP7_PotionShopConsignmentStore, 
			MetaAutonomyType.WerewolfBar => CommercialLotSubType.kEP7_WerewolfBar, 
			MetaAutonomyType.Mausoleum => CommercialLotSubType.kEP7_Mausoleum, 
			MetaAutonomyType.Arboretum => CommercialLotSubType.kEP7_Arboretum, 
			MetaAutonomyType.GypsyCaravan => CommercialLotSubType.kEP7_GypsyCaravan, 
			MetaAutonomyType.VaultOfAntiquity => CommercialLotSubType.kEP7_VaultOfAntiquity, 
			MetaAutonomyType.Dormitory => CommercialLotSubType.kEP9_Dormitory, 
			MetaAutonomyType.Fraternity => CommercialLotSubType.kEP9_Fraternity, 
			MetaAutonomyType.Sorority => CommercialLotSubType.kEP9_Sorority, 
			MetaAutonomyType.StudentUnion => CommercialLotSubType.kEP9_StudentUnion, 
			MetaAutonomyType.RebelHangout => CommercialLotSubType.kEP9_RebelHangout, 
			MetaAutonomyType.UniversityHangout => CommercialLotSubType.kEP9_UniversityHangout, 
			MetaAutonomyType.NerdShop => CommercialLotSubType.kEP9_NerdShop, 
			MetaAutonomyType.Arcade => CommercialLotSubType.kEP9_Arcade, 
			MetaAutonomyType.CoffeeShop => CommercialLotSubType.kEP9_CoffeeShop, 
			MetaAutonomyType.GroupSciencePark => CommercialLotSubType.kEP9_GroupSciencePark, 
			MetaAutonomyType.Resort => CommercialLotSubType.kEP10_Resort, 
			MetaAutonomyType.Diving => CommercialLotSubType.kEP10_Diving, 
			MetaAutonomyType.Port => CommercialLotSubType.kEP10_Port, 
			MetaAutonomyType.BaseCampFuture => CommercialLotSubType.kEP11_BaseCampFuture, 
			MetaAutonomyType.BotEmporium => CommercialLotSubType.kEP11_BotEmporium, 
			MetaAutonomyType.CommunityLivingCenter => CommercialLotSubType.kEP11_CommunityLivingCenter, 
			MetaAutonomyType.Cafeteria => CommercialLotSubType.kEP11_Cafeteria, 
			MetaAutonomyType.GalleryShop => CommercialLotSubType.kEP11_GalleryShop, 
			MetaAutonomyType.RecreationPark => CommercialLotSubType.kEP11_RecreationPark, 
			MetaAutonomyType.Wasteland => CommercialLotSubType.kEP11_Wasteland, 
			MetaAutonomyType.FutureBar => CommercialLotSubType.kEP11_FutureBar, 
			MetaAutonomyType.ServoBotArena => CommercialLotSubType.kEP11_ServoBotArena, 
			MetaAutonomyType.StellarObservatory => CommercialLotSubType.kEP11_StellarObservatory, 
			MetaAutonomyType.DerelictFutureBeach => CommercialLotSubType.kEP11_DerelictFutureBeach, 
			_ => CommercialLotSubType.kCommercialUndefined, 
		};
	}

	public static void ParseLotSubTypes()
	{
		XmlDbData xmlDbData = XmlDbData.ReadData("Venues");
		if (xmlDbData.Tables.TryGetValue("CommuntiyTypes", out var value))
		{
			ParseLotTypes(value, isResidential: false);
		}
		if (xmlDbData.Tables.TryGetValue("ResidentialTypes", out value))
		{
			ParseLotTypes(value, isResidential: true);
		}
	}

	public static void ParseLotTypes(XmlDbTable sheet, bool isResidential)
	{
		foreach (XmlDbRow row in sheet.Rows)
		{
			bool flag = true;
			if (!row.TryGetEnum("CodeVersion", out var value, ProductVersion.BaseGame))
			{
				continue;
			}
			string[] list = null;
			ParserFunctions.ParseCommaSeparatedString(row["RequiredStoreItems"], out list);
			if (list != null)
			{
				bool flag2 = true;
				string[] array = list;
				foreach (string instanceName in array)
				{
					ResourceKey key = GlobalFunctions.CreateProductKey(instanceName, ProductVersion.Store);
					if (!World.ResourceExists(key))
					{
						flag2 = false;
						break;
					}
				}
				if (!flag2)
				{
					flag = false;
				}
			}
			if (!GameUtils.IsInstalled(value))
			{
				continue;
			}
			if (isResidential)
			{
				ResidentialSubTypeData residentialSubTypeData = new ResidentialSubTypeData(row);
				if (ParserFunctions.TryParseEnum(row["ResidentialLotSubType"], out residentialSubTypeData.ResidentialLotSubType, ResidentialLotSubType.kResidentialUndefined))
				{
					if (!flag)
					{
						residentialSubTypeData.IsVisible = false;
					}
					sResidentialTypeData.Add(residentialSubTypeData);
				}
				continue;
			}
			CommercialSubTypeData commercialSubTypeData = new CommercialSubTypeData(row);
			if (ParserFunctions.TryParseEnum(row["CommercialLotSubType"], out commercialSubTypeData.CommercialLotSubType, CommercialLotSubType.kCommercialUndefined))
			{
				if (!flag)
				{
					commercialSubTypeData.IsVisible = false;
				}
				commercialSubTypeData.AutoPlaceable = row.GetBool("AutoPlaceable");
				commercialSubTypeData.HouseboatValid = row.GetBool("HouseboatValid");
				sCommnunityTypeData.Add(commercialSubTypeData);
			}
		}
	}

	public static CommercialSubTypeData GetCommercialSubTypeDataForLotType(CommercialLotSubType lotType)
	{
		foreach (CommercialSubTypeData sCommnunityTypeDatum in sCommnunityTypeData)
		{
			if (sCommnunityTypeDatum.CommercialLotSubType == lotType)
			{
				return sCommnunityTypeDatum;
			}
		}
		return null;
	}

	public bool IsActorHereOrComingHere(Sim sim)
	{
		if (sim == null)
		{
			return false;
		}
		if (sim.LotCurrent == this)
		{
			return true;
		}
		if (sim.CurrentInteraction != null && sim.CurrentInteraction.Target != null)
		{
			IGameObject target = sim.CurrentInteraction.Target;
			if (target != null)
			{
				if (target is Lot lot && lot == LotCurrent)
				{
					return true;
				}
				if (target.LotCurrent == LotCurrent)
				{
					return true;
				}
			}
		}
		return false;
	}

	public void MakeSimDoSomethingAfterArrivingAtVenue(MetaAutonomyVenueType venueType, Sim sim)
	{
		if (sim.HasBeenDestroyed || sim.LotCurrent != this || venueType == MetaAutonomyVenueType.None || (!sim.IsSelectable && sim.IsTimeForBed))
		{
			return;
		}
		MetaAutonomyTuning tuning = MetaAutonomyManager.GetTuning(venueType);
		InteractionInstance interactionInstance = null;
		if (tuning != null)
		{
			List<CommodityKind> list = new List<CommodityKind>(tuning.OneShotMotives);
			while (list.Count > 0)
			{
				int index = ChooseConsistentSlightlyRandomMotive(sim, list.Count);
				CommodityKind commodity = list[index];
				interactionInstance = sim.Autonomy.FindBestActionForCommodityOnLot(commodity, this, prioritizeDistance: false, AutonomySearchType.Generic);
				if (interactionInstance != null)
				{
					break;
				}
				list.RemoveAt(index);
			}
		}
		if (interactionInstance == null)
		{
			if (sim.Posture is InRabbitHolePosture { CurrentRabbitHole: var currentRabbitHole })
			{
				InteractionInstance entry = RabbitHole.WaitOutsideRabbitHole.MySingleton.CreateInstance(currentRabbitHole, sim, new InteractionPriority(InteractionPriorityLevel.Autonomous), isAutonomous: false, cancellableByPlayer: false);
				sim.InteractionQueue.AddNext(entry);
			}
		}
		else
		{
			sim.InteractionQueue.AddNext(interactionInstance);
		}
		tuning = null;
		Simulator.Sleep(0u);
	}

	private int ChooseConsistentSlightlyRandomMotive(Sim sim, int num)
	{
		float num2 = (float)SimClock.CurrentTime().Ticks * 0.0002f;
		int num3 = (int)((sim.Household == null) ? 0 : sim.Household.HouseholdId) + (int)num2 + (int)sim.LotCurrent.LotId;
		if (num3 < 0)
		{
			num3 = -num3;
		}
		return num3 % num;
	}

	public void AddMotiveForVenue(Sim sim)
	{
		MetaAutonomyVenueType metaAutonomyVenueType = GetMetaAutonomyVenueType();
		MetaAutonomyTuning tuning = MetaAutonomyManager.GetTuning(metaAutonomyVenueType);
		if (tuning != null && tuning.ContinuousMotive != CommodityKind.None && (!ResortManager.IsResortWorker(sim) || !sim.SimDescription.IsServicePerson || tuning.ContinuousMotive != CommodityKind.BeAtResort))
		{
			sim.Motives.CreateMotive(tuning.ContinuousMotive);
		}
	}

	public void RemoveMotiveForVenue(Sim sim)
	{
		MetaAutonomyVenueType metaAutonomyVenueType = GetMetaAutonomyVenueType();
		MetaAutonomyTuning tuning = MetaAutonomyManager.GetTuning(metaAutonomyVenueType);
		if (tuning != null && tuning.ContinuousMotive != CommodityKind.None)
		{
			sim.Motives.RemoveMotive(tuning.ContinuousMotive);
		}
	}

	public float HowMuchItWantsSimToCome(Sim sim, float hours24)
	{
		if (sim.LotCurrent == this)
		{
			return 0f;
		}
		if (IsResidentialLot)
		{
			if (sim.LotHome == this)
			{
				return 0f;
			}
			float num = NumSimsGoingToOrAtThisLot;
			MetaAutonomyTuning metaAutonomyTuning = null;
			if (IsPlayerHomeLot)
			{
				metaAutonomyTuning = MetaAutonomyManager.GetTuning(MetaAutonomyVenueType.VisitPlayer);
			}
			else
			{
				metaAutonomyTuning = ((!IsNeighborOfPlayer()) ? MetaAutonomyManager.GetTuning(MetaAutonomyVenueType.VisitOther) : MetaAutonomyManager.GetTuning(MetaAutonomyVenueType.VisitNeighbor));
			}
			float num2 = metaAutonomyTuning.DesiredNumSims(this, hours24, bConsiderPlayersCommunityLotPreference: false);
			int numUniqueReferences = GetNumUniqueReferences();
			Gig scheduledGigForToday = GetScheduledGigForToday();
			if (scheduledGigForToday != null)
			{
				float num3 = SimClock.HoursUntil(scheduledGigForToday.StartTime);
				bool flag = num3 < 2f && num3 > 0f;
				if (flag)
				{
					num2 = scheduledGigForToday.DesiredAudienceSize;
				}
				if (flag && num < num2)
				{
					return 100f;
				}
			}
			float num4 = SimClock.ElapsedTime(TimeUnit.Hours, TimeOfLastVisit);
			bool flag2 = Household != null && Household.IsActive;
			float num5 = ((!flag2) ? kMinTimeSinceLastVisitForNPCLot : kMinTimeSinceLastVisitForActiveLot);
			if (num4 >= num5)
			{
				if ((float)numUniqueReferences < num2)
				{
					if (flag2)
					{
						foreach (Sim allActor in Household.AllActors)
						{
							Relationship relationship = Relationship.Get(sim, allActor, createIfNone: false);
							if (relationship != null && relationship.LTR.Liking < 0f)
							{
								return 0f;
							}
						}
					}
					return num2 * metaAutonomyTuning.GetIntensity(this, sim);
				}
				return 0f;
			}
			return 0f;
		}
		if (sim.SimDescription.IsVampire && !SimClock.IsNightTime())
		{
			return 0f;
		}
		switch (mMetaAutonomyType)
		{
		case MetaAutonomyType.Graveyard:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Graveyard, sim, hours24);
		case MetaAutonomyType.BigPark:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.BigPark, sim, hours24);
		case MetaAutonomyType.SmallPark:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.SmallPark, sim, hours24);
		case MetaAutonomyType.Pool:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Pool, sim, hours24);
		case MetaAutonomyType.ArtGallery:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.ArtGallery, sim, hours24);
		case MetaAutonomyType.Library:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Library, sim, hours24);
		case MetaAutonomyType.Gym:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Gym, sim, hours24);
		case MetaAutonomyType.MiscellaneousExpectingPeople:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.MiscellaneousExpectingPeople, sim, hours24);
		case MetaAutonomyType.FishingVenue:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.FishingVenue, sim, hours24);
		case MetaAutonomyType.BeachVenue:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.BeachVenue, sim, hours24);
		case MetaAutonomyType.Dojo:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Dojo, sim, hours24);
		case MetaAutonomyType.Market:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Market, sim, hours24);
		case MetaAutonomyType.ChineseGarden:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.ChineseGarden, sim, hours24);
		case MetaAutonomyType.Nectary:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Nectary, sim, hours24);
		case MetaAutonomyType.MarketSmall:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.MarketSmall, sim, hours24);
		case MetaAutonomyType.BaseCamp:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.BaseCamp, sim, hours24);
		case MetaAutonomyType.Laundromat:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Laundromat, sim, hours24);
		case MetaAutonomyType.ConsignmentStore:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.ConsignmentStore, sim, hours24);
		case MetaAutonomyType.Salon:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Salon, sim, hours24);
		case MetaAutonomyType.FireStation:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.FireStation, sim, hours24);
		case MetaAutonomyType.Junkyard:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Junkyard, sim, hours24);
		case MetaAutonomyType.Hangout:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Hangout, sim, hours24);
		case MetaAutonomyType.DiveBarCriminal:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.DiveBarCriminal, sim, hours24);
		case MetaAutonomyType.DiveBarIrish:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.DiveBarIrish, sim, hours24);
		case MetaAutonomyType.DiveBarSports:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.DiveBarSports, sim, hours24);
		case MetaAutonomyType.CocktailLoungeAsian:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.CocktailLoungeAsian, sim, hours24);
		case MetaAutonomyType.CocktailLoungeCelebrity:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.CocktailLoungeCelebrity, sim, hours24);
		case MetaAutonomyType.CocktailLoungeVampire:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.CocktailLoungeVampire, sim, hours24);
		case MetaAutonomyType.DanceClubLiveMusic:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.DanceClubLiveMusic, sim, hours24);
		case MetaAutonomyType.DanceClubPool:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.DanceClubPool, sim, hours24);
		case MetaAutonomyType.DanceClubRave:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.DanceClubRave, sim, hours24);
		case MetaAutonomyType.HorseRanch:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.HorseRanch, sim, hours24);
		case MetaAutonomyType.DogPark:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.DogPark, sim, hours24);
		case MetaAutonomyType.CatJungle:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.CatJungle, sim, hours24);
		case MetaAutonomyType.PetStore:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.PetStore, sim, hours24);
		case MetaAutonomyType.Bistro:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Bistro, sim, hours24);
		case MetaAutonomyType.PerformanceClub:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.PerformanceClub, sim, hours24);
		case MetaAutonomyType.PrivateVenue:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.PrivateVenue, sim, hours24);
		case MetaAutonomyType.BigShow:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.BigShow, sim, hours24);
		case MetaAutonomyType.PotionShopConsignmentStore:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.PotionShopConsignmentStore, sim, hours24);
		case MetaAutonomyType.WerewolfBar:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.WerewolfBar, sim, hours24);
		case MetaAutonomyType.Mausoleum:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Mausoleum, sim, hours24);
		case MetaAutonomyType.Arboretum:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Arboretum, sim, hours24);
		case MetaAutonomyType.GypsyCaravan:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.GypsyCaravan, sim, hours24);
		case MetaAutonomyType.VaultOfAntiquity:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.VaultOfAntiquity, sim, hours24);
		case MetaAutonomyType.FestivalLot:
			if (SeasonsManager.Enabled && SeasonsManager.DaysElapsed > 1f)
			{
				switch (SeasonsManager.CurrentSeason)
				{
				case Season.Spring:
					return HowMuchItWantsSimToCome(MetaAutonomyVenueType.SpringFestival, sim, hours24);
				case Season.Summer:
					return HowMuchItWantsSimToCome(MetaAutonomyVenueType.SummerFestival, sim, hours24);
				case Season.Fall:
					return HowMuchItWantsSimToCome(MetaAutonomyVenueType.FallFestival, sim, hours24);
				case Season.Winter:
					return HowMuchItWantsSimToCome(MetaAutonomyVenueType.WinterFestival, sim, hours24);
				}
			}
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.ConstructionFestival, sim, hours24);
		case MetaAutonomyType.Dormitory:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Dormitory, sim, hours24);
		case MetaAutonomyType.Fraternity:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Fraternity, sim, hours24);
		case MetaAutonomyType.Sorority:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Sorority, sim, hours24);
		case MetaAutonomyType.StudentUnion:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.StudentUnion, sim, hours24);
		case MetaAutonomyType.RebelHangout:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.RebelHangout, sim, hours24);
		case MetaAutonomyType.UniversityHangout:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.UniversityHangout, sim, hours24);
		case MetaAutonomyType.NerdShop:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.NerdShop, sim, hours24);
		case MetaAutonomyType.Arcade:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Arcade, sim, hours24);
		case MetaAutonomyType.CoffeeShop:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.CoffeeShop, sim, hours24);
		case MetaAutonomyType.GroupSciencePark:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.GroupSciencePark, sim, hours24);
		case MetaAutonomyType.Resort:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Resort, sim, hours24);
		case MetaAutonomyType.Diving:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Diving, sim, hours24);
		case MetaAutonomyType.Port:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Port, sim, hours24);
		case MetaAutonomyType.BaseCampFuture:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.BaseCampFuture, sim, hours24);
		case MetaAutonomyType.BotEmporium:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.BotEmporium, sim, hours24);
		case MetaAutonomyType.CommunityLivingCenter:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.CommunityLivingCenter, sim, hours24);
		case MetaAutonomyType.Cafeteria:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Cafeteria, sim, hours24);
		case MetaAutonomyType.GalleryShop:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.GalleryShop, sim, hours24);
		case MetaAutonomyType.RecreationPark:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.RecreationPark, sim, hours24);
		case MetaAutonomyType.Wasteland:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.Wasteland, sim, hours24);
		case MetaAutonomyType.FutureBar:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.FutureBar, sim, hours24);
		case MetaAutonomyType.DerelictFutureBeach:
			return HowMuchItWantsSimToCome(MetaAutonomyVenueType.DerelictFutureBeach, sim, hours24);
		default:
			return 0f;
		}
	}

	private float HowMuchItWantsSimToCome(MetaAutonomyVenueType type, Sim sim, float hours24)
	{
		if (sim.LotCurrent == LotCurrent)
		{
			return 0f;
		}
		float num = NumSimsGoingToOrAtThisLot;
		MetaAutonomyTuning tuning = MetaAutonomyManager.GetTuning(type);
		if (tuning != null)
		{
			if (tuning.CelebrityMax != -1 && sim.SimDescription.IsCelebrity && (tuning.CelebrityMax == 0 || GetNumberOfCelebritiesAtThisLot() >= tuning.CelebrityMax))
			{
				return 0f;
			}
			float num2 = Sims3.Gameplay.Autonomy.Autonomy.GetDesiredNumSimsForMetaObject(this, tuning, hours24, bConsiderPlayersCommunityLotPreference: true);
			bool flag = false;
			Gig scheduledGigForToday = GetScheduledGigForToday();
			if (scheduledGigForToday != null)
			{
				float num3 = SimClock.HoursUntil(scheduledGigForToday.StartTime);
				flag = num3 < 2f && num3 > 0f;
				if (flag)
				{
					num2 = scheduledGigForToday.DesiredAudienceSize;
				}
			}
			float num4 = 0f;
			if ((HasActiveLocationOpportunity || flag) && num < num2)
			{
				num4 = 100f;
			}
			else
			{
				float intensity = tuning.GetIntensity(this, sim);
				num4 = Sims3.Gameplay.Autonomy.Autonomy.ScoreMetaObject(mRandomChanceThatChangesOnceADay, num, num2, intensity);
			}
			if (Array.IndexOf(kMetaAutonomyVenueTypesToPenalizeScoreInRainOrHail, type) >= 0 && SeasonsManager.Enabled && (SeasonsManager.CurrentWeather == Weather.Rain || SeasonsManager.CurrentWeather == Weather.Hail))
			{
				num4 *= kkMetaAutonomyPenaltyScoreMultiplier;
			}
			if (type == MetaAutonomyVenueType.Resort && IsCheckedInResort(sim))
			{
				num4 *= kMetaAutonomyMultiplierAtCheckedInResort;
			}
			return num4;
		}
		return 0f;
	}

	public HotSpotStatus GetHotSpotStatus()
	{
		if (MetaAutonomyManager.sHotSpots != null && MetaAutonomyManager.sHotSpots.ContainsKey(this))
		{
			return HotSpotStatus.HotSpot;
		}
		if (MetaAutonomyManager.sDeadZones != null && MetaAutonomyManager.sDeadZones.ContainsKey(this))
		{
			return HotSpotStatus.DeadZone;
		}
		return HotSpotStatus.None;
	}

	public string MetaObjectString()
	{
		switch (mMetaAutonomyType)
		{
		case MetaAutonomyType.Residential:
			return "Residential " + ToString();
		case MetaAutonomyType.Graveyard:
			return "Graveyard " + ToString();
		case MetaAutonomyType.MiscellaneousExpectingPeople:
			return "Misc With People " + ToString();
		case MetaAutonomyType.MiscellaneousEmpty:
			return "Misc Empty " + ToString();
		case MetaAutonomyType.BigPark:
			return "Big Park " + ToString();
		case MetaAutonomyType.SmallPark:
			return "Small Park " + ToString();
		case MetaAutonomyType.ArtGallery:
			return "Art Gallery " + ToString();
		case MetaAutonomyType.Pool:
			return "Pool " + ToString();
		case MetaAutonomyType.Library:
			return "Library " + ToString();
		case MetaAutonomyType.Gym:
			return "Gym " + ToString();
		case MetaAutonomyType.BeachVenue:
			return "Beach " + ToString();
		case MetaAutonomyType.FishingVenue:
			return "Fishing Venue " + ToString();
		case MetaAutonomyType.Dojo:
			return "Dojo Venue " + ToString();
		case MetaAutonomyType.Market:
			return "Market Venue " + ToString();
		case MetaAutonomyType.ChineseGarden:
			return "Chinese Garden Venue " + ToString();
		case MetaAutonomyType.Nectary:
			return "Nectary Venue " + ToString();
		case MetaAutonomyType.MarketSmall:
			return "Market Small " + ToString();
		case MetaAutonomyType.BaseCamp:
			return "Base Camp " + ToString();
		case MetaAutonomyType.ConsignmentStore:
			return "Consignment Store " + ToString();
		case MetaAutonomyType.Laundromat:
			return "Laundromat " + ToString();
		case MetaAutonomyType.Salon:
			return "Salon " + ToString();
		case MetaAutonomyType.FireStation:
			return "FireStation " + ToString();
		case MetaAutonomyType.Junkyard:
			return "Junkyard " + ToString();
		case MetaAutonomyType.JunkyardNoVisitors:
			return "Junkyard (no visitors) " + ToString();
		case MetaAutonomyType.Hangout:
			return "Hangout " + ToString();
		case MetaAutonomyType.DiveBarSports:
		case MetaAutonomyType.DiveBarIrish:
		case MetaAutonomyType.DiveBarCriminal:
			return "Dive Bar " + ToString();
		case MetaAutonomyType.CocktailLoungeAsian:
		case MetaAutonomyType.CocktailLoungeVampire:
		case MetaAutonomyType.CocktailLoungeCelebrity:
			return "Cocktail Lounge " + ToString();
		case MetaAutonomyType.DanceClubRave:
		case MetaAutonomyType.DanceClubPool:
		case MetaAutonomyType.DanceClubLiveMusic:
			return "Dance Club " + ToString();
		case MetaAutonomyType.HorseRanch:
			return "Horse Ranch " + ToString();
		case MetaAutonomyType.DogPark:
			return "Dog Park " + ToString();
		case MetaAutonomyType.CatJungle:
			return "Cat Jungle " + ToString();
		case MetaAutonomyType.PetStore:
			return "Pet Store " + ToString();
		case MetaAutonomyType.EquestrianCenter:
			return "Equestrian Center " + ToString();
		case MetaAutonomyType.Bistro:
			return "Bistro" + ToString();
		case MetaAutonomyType.PerformanceClub:
			return "Performance Club" + ToString();
		case MetaAutonomyType.PrivateVenue:
			return "Private Club" + ToString();
		case MetaAutonomyType.BigShow:
			return "BigShow" + ToString();
		case MetaAutonomyType.PotionShopConsignmentStore:
			return "Potion Shop Consignment Store " + ToString();
		case MetaAutonomyType.WerewolfBar:
			return "Werewolf Bar " + ToString();
		case MetaAutonomyType.Mausoleum:
			return "Mausoleum " + ToString();
		case MetaAutonomyType.Arboretum:
			return "Arboretum " + ToString();
		case MetaAutonomyType.GypsyCaravan:
			return "Gypsy Caravan " + ToString();
		case MetaAutonomyType.VaultOfAntiquity:
			return "Vault Of Antiquity " + ToString();
		case MetaAutonomyType.FestivalLot:
			return "Festival Lot " + ToString();
		case MetaAutonomyType.Dormitory:
			return "Dormitory " + ToString();
		case MetaAutonomyType.Fraternity:
			return "Fraternity " + ToString();
		case MetaAutonomyType.Sorority:
			return "Sorority " + ToString();
		case MetaAutonomyType.StudentUnion:
			return "Student Union " + ToString();
		case MetaAutonomyType.RebelHangout:
			return "Rebel Hangout " + ToString();
		case MetaAutonomyType.UniversityHangout:
			return "University Hangout " + ToString();
		case MetaAutonomyType.NerdShop:
			return "Nerd Shop " + ToString();
		case MetaAutonomyType.Arcade:
			return "Arcade " + ToString();
		case MetaAutonomyType.CoffeeShop:
			return "Coffee Shop " + ToString();
		case MetaAutonomyType.GroupSciencePark:
			return "Group Science Park " + ToString();
		case MetaAutonomyType.Resort:
			return "Resort " + ToString();
		case MetaAutonomyType.Diving:
			return "Diving " + ToString();
		case MetaAutonomyType.Port:
			return "Port " + ToString();
		case MetaAutonomyType.BaseCampFuture:
			return "Base Camp Future " + ToString();
		case MetaAutonomyType.BotEmporium:
			return "Bot Emporium " + ToString();
		case MetaAutonomyType.CommunityLivingCenter:
			return "Community Living Center " + ToString();
		case MetaAutonomyType.Cafeteria:
			return "Cafeteria " + ToString();
		case MetaAutonomyType.GalleryShop:
			return "GalleryShop " + ToString();
		case MetaAutonomyType.RecreationPark:
			return "RecreationPark " + ToString();
		case MetaAutonomyType.Wasteland:
			return "Wasteland " + ToString();
		case MetaAutonomyType.FutureBar:
			return "FutureBar " + ToString();
		case MetaAutonomyType.ServoBotArena:
			return "Servo Bot Arena " + ToString();
		case MetaAutonomyType.DerelictFutureBeach:
			return "Derelict Beach " + ToString();
		default:
			return "Undefined " + ToString();
		}
	}

	public IEnumerable<ActiveTopic> GetActiveTopics()
	{
		return mActiveTopics;
	}

	private void UpdateActiveTopics()
	{
		mActiveTopics.Clear();
		if (IsPark)
		{
			mActiveTopics.Add(new ActiveTopic("Visiting Park"));
		}
		else
		{
			switch (mMetaAutonomyType)
			{
			case MetaAutonomyType.Graveyard:
				mActiveTopics.Add(new ActiveTopic("Visiting Graveyard"));
				break;
			case MetaAutonomyType.ArtGallery:
				mActiveTopics.Add(new ActiveTopic("Artistic Trait"));
				break;
			case MetaAutonomyType.Pool:
				mActiveTopics.Add(new ActiveTopic("Visiting Pool"));
				break;
			case MetaAutonomyType.Library:
				mActiveTopics.Add(new ActiveTopic("Visiting Library"));
				break;
			case MetaAutonomyType.Market:
				mActiveTopics.Add(new ActiveTopic("Visiting Market"));
				break;
			case MetaAutonomyType.FishingVenue:
				mActiveTopics.Add(new ActiveTopic("Acquired Fishing Skill"));
				break;
			case MetaAutonomyType.BeachVenue:
				mActiveTopics.Add(new ActiveTopic("Outdoors"));
				break;
			case MetaAutonomyType.Laundromat:
				mActiveTopics.Add(new ActiveTopic("Visiting Laundromat"));
				break;
			case MetaAutonomyType.DiveBarSports:
			case MetaAutonomyType.DiveBarIrish:
			case MetaAutonomyType.DiveBarCriminal:
				mActiveTopics.Add(new ActiveTopic("Visiting Dive Bar"));
				break;
			case MetaAutonomyType.DanceClubRave:
			case MetaAutonomyType.DanceClubPool:
			case MetaAutonomyType.DanceClubLiveMusic:
				mActiveTopics.Add(new ActiveTopic("Visiting Dance Club"));
				break;
			case MetaAutonomyType.CocktailLoungeAsian:
			case MetaAutonomyType.CocktailLoungeVampire:
			case MetaAutonomyType.CocktailLoungeCelebrity:
				mActiveTopics.Add(new ActiveTopic("Visiting Cocktail Lounge"));
				break;
			case MetaAutonomyType.HorseRanch:
				mActiveTopics.Add(new ActiveTopic("Visiting Horse Ranch"));
				break;
			}
		}
		RabbitHole[] objects = GetObjects<RabbitHole>();
		RabbitHole[] array = objects;
		foreach (RabbitHole rabbitHole in array)
		{
			ActiveTopic activeTopic = rabbitHole.GetActiveTopic();
			if (activeTopic != null)
			{
				mActiveTopics.Add(activeTopic);
			}
		}
	}

	public void SetRandomChanceThatChangesOnceADay()
	{
		mRandomChanceThatChangesOnceADay = RandomUtil.GetFloat(1f);
	}

	public MetaAutonomyVenueType GetMetaAutonomyVenueType()
	{
		if (mLotType == LotType.Residential)
		{
			return MetaAutonomyVenueType.VisitOther;
		}
		switch (mMetaAutonomyType)
		{
		case MetaAutonomyType.Graveyard:
			return MetaAutonomyVenueType.Graveyard;
		case MetaAutonomyType.BigPark:
			return MetaAutonomyVenueType.BigPark;
		case MetaAutonomyType.SmallPark:
			return MetaAutonomyVenueType.SmallPark;
		case MetaAutonomyType.Pool:
			return MetaAutonomyVenueType.Pool;
		case MetaAutonomyType.Library:
			return MetaAutonomyVenueType.Library;
		case MetaAutonomyType.Gym:
			return MetaAutonomyVenueType.Gym;
		case MetaAutonomyType.ArtGallery:
			return MetaAutonomyVenueType.ArtGallery;
		case MetaAutonomyType.FishingVenue:
			return MetaAutonomyVenueType.FishingVenue;
		case MetaAutonomyType.BeachVenue:
			return MetaAutonomyVenueType.BeachVenue;
		case MetaAutonomyType.MiscellaneousExpectingPeople:
			return MetaAutonomyVenueType.MiscellaneousExpectingPeople;
		case MetaAutonomyType.MiscellaneousEmpty:
			return MetaAutonomyVenueType.MiscellaneousEmpty;
		case MetaAutonomyType.Dojo:
			return MetaAutonomyVenueType.Dojo;
		case MetaAutonomyType.Market:
			return MetaAutonomyVenueType.Market;
		case MetaAutonomyType.ChineseGarden:
			return MetaAutonomyVenueType.ChineseGarden;
		case MetaAutonomyType.Nectary:
			return MetaAutonomyVenueType.Nectary;
		case MetaAutonomyType.MarketSmall:
			return MetaAutonomyVenueType.MarketSmall;
		case MetaAutonomyType.BaseCamp:
			return MetaAutonomyVenueType.BaseCamp;
		case MetaAutonomyType.ConsignmentStore:
			return MetaAutonomyVenueType.ConsignmentStore;
		case MetaAutonomyType.Laundromat:
			return MetaAutonomyVenueType.Laundromat;
		case MetaAutonomyType.Salon:
			return MetaAutonomyVenueType.Salon;
		case MetaAutonomyType.FireStation:
			return MetaAutonomyVenueType.FireStation;
		case MetaAutonomyType.Junkyard:
			return MetaAutonomyVenueType.Junkyard;
		case MetaAutonomyType.JunkyardNoVisitors:
			return MetaAutonomyVenueType.JunkyardNoVisitors;
		case MetaAutonomyType.Hangout:
			return MetaAutonomyVenueType.Hangout;
		case MetaAutonomyType.DiveBarCriminal:
			return MetaAutonomyVenueType.DiveBarCriminal;
		case MetaAutonomyType.DiveBarIrish:
			return MetaAutonomyVenueType.DiveBarIrish;
		case MetaAutonomyType.DiveBarSports:
			return MetaAutonomyVenueType.DiveBarSports;
		case MetaAutonomyType.CocktailLoungeAsian:
			return MetaAutonomyVenueType.CocktailLoungeAsian;
		case MetaAutonomyType.CocktailLoungeCelebrity:
			return MetaAutonomyVenueType.CocktailLoungeCelebrity;
		case MetaAutonomyType.CocktailLoungeVampire:
			return MetaAutonomyVenueType.CocktailLoungeVampire;
		case MetaAutonomyType.DanceClubLiveMusic:
			return MetaAutonomyVenueType.DanceClubLiveMusic;
		case MetaAutonomyType.DanceClubPool:
			return MetaAutonomyVenueType.DanceClubPool;
		case MetaAutonomyType.DanceClubRave:
			return MetaAutonomyVenueType.DanceClubRave;
		case MetaAutonomyType.HorseRanch:
			return MetaAutonomyVenueType.HorseRanch;
		case MetaAutonomyType.DogPark:
			return MetaAutonomyVenueType.DogPark;
		case MetaAutonomyType.CatJungle:
			return MetaAutonomyVenueType.CatJungle;
		case MetaAutonomyType.PetStore:
			return MetaAutonomyVenueType.PetStore;
		case MetaAutonomyType.EquestrianCenter:
			return MetaAutonomyVenueType.EquestrianCenter;
		case MetaAutonomyType.Bistro:
			return MetaAutonomyVenueType.Bistro;
		case MetaAutonomyType.PerformanceClub:
			return MetaAutonomyVenueType.PerformanceClub;
		case MetaAutonomyType.PrivateVenue:
			return MetaAutonomyVenueType.PrivateVenue;
		case MetaAutonomyType.BigShow:
			return MetaAutonomyVenueType.BigShow;
		case MetaAutonomyType.PotionShopConsignmentStore:
			return MetaAutonomyVenueType.PotionShopConsignmentStore;
		case MetaAutonomyType.WerewolfBar:
			return MetaAutonomyVenueType.WerewolfBar;
		case MetaAutonomyType.Mausoleum:
			return MetaAutonomyVenueType.Mausoleum;
		case MetaAutonomyType.Arboretum:
			return MetaAutonomyVenueType.Arboretum;
		case MetaAutonomyType.GypsyCaravan:
			return MetaAutonomyVenueType.GypsyCaravan;
		case MetaAutonomyType.VaultOfAntiquity:
			return MetaAutonomyVenueType.VaultOfAntiquity;
		case MetaAutonomyType.FestivalLot:
			if (SeasonsManager.Enabled)
			{
				SeasonalLotMarker[] objects = GetObjects<SeasonalLotMarker>();
				if (objects.Length > 0)
				{
					switch (objects[0].MarkerSeason)
					{
					case SeasonalLotMarker.LotSeason.Spring:
						return MetaAutonomyVenueType.SpringFestival;
					case SeasonalLotMarker.LotSeason.Summer:
						return MetaAutonomyVenueType.SummerFestival;
					case SeasonalLotMarker.LotSeason.Fall:
						return MetaAutonomyVenueType.FallFestival;
					case SeasonalLotMarker.LotSeason.Winter:
						return MetaAutonomyVenueType.WinterFestival;
					}
				}
			}
			return MetaAutonomyVenueType.ConstructionFestival;
		case MetaAutonomyType.Dormitory:
			return MetaAutonomyVenueType.Dormitory;
		case MetaAutonomyType.Fraternity:
			return MetaAutonomyVenueType.Fraternity;
		case MetaAutonomyType.Sorority:
			return MetaAutonomyVenueType.Sorority;
		case MetaAutonomyType.StudentUnion:
			return MetaAutonomyVenueType.StudentUnion;
		case MetaAutonomyType.RebelHangout:
			return MetaAutonomyVenueType.RebelHangout;
		case MetaAutonomyType.UniversityHangout:
			return MetaAutonomyVenueType.UniversityHangout;
		case MetaAutonomyType.NerdShop:
			return MetaAutonomyVenueType.NerdShop;
		case MetaAutonomyType.Arcade:
			return MetaAutonomyVenueType.Arcade;
		case MetaAutonomyType.CoffeeShop:
			return MetaAutonomyVenueType.CoffeeShop;
		case MetaAutonomyType.GroupSciencePark:
			return MetaAutonomyVenueType.GroupSciencePark;
		case MetaAutonomyType.Resort:
			return MetaAutonomyVenueType.Resort;
		case MetaAutonomyType.Diving:
			return MetaAutonomyVenueType.Diving;
		case MetaAutonomyType.Port:
			return MetaAutonomyVenueType.Port;
		case MetaAutonomyType.BaseCampFuture:
			return MetaAutonomyVenueType.BaseCampFuture;
		case MetaAutonomyType.BotEmporium:
			return MetaAutonomyVenueType.BotEmporium;
		case MetaAutonomyType.CommunityLivingCenter:
			return MetaAutonomyVenueType.CommunityLivingCenter;
		case MetaAutonomyType.Cafeteria:
			return MetaAutonomyVenueType.Cafeteria;
		case MetaAutonomyType.GalleryShop:
			return MetaAutonomyVenueType.GalleryShop;
		case MetaAutonomyType.RecreationPark:
			return MetaAutonomyVenueType.RecreationPark;
		case MetaAutonomyType.Wasteland:
			return MetaAutonomyVenueType.Wasteland;
		case MetaAutonomyType.FutureBar:
			return MetaAutonomyVenueType.FutureBar;
		case MetaAutonomyType.ServoBotArena:
			return MetaAutonomyVenueType.ServoBotArena;
		case MetaAutonomyType.DerelictFutureBeach:
			return MetaAutonomyVenueType.DerelictFutureBeach;
		default:
			return MetaAutonomyVenueType.None;
		}
	}

	public string GetMetaAutonomyVenueName()
	{
		return Localization.LocalizeString("Gameplay/Core/Lot/CommunityLotName:" + GetMetaAutonomyVenueType());
	}

	private int GetNumberOfCelebritiesAtThisLot()
	{
		int num = 0;
		foreach (Sim reference in ReferenceList)
		{
			if (reference.LotCurrent != this && reference.SimDescription.IsCelebrity)
			{
				num++;
			}
		}
		foreach (Sim mSim in mSims)
		{
			if (mSim.SimDescription.IsCelebrity)
			{
				num++;
			}
		}
		return num;
	}

	public bool SatisfiesCommodity(CommodityKind c)
	{
		return mCommodityInteractionMap.SatisfiesCommodity(c);
	}

	public bool SatisfiesAnyCommodity(IEnumerable<CommodityKind> commodities)
	{
		foreach (CommodityKind commodity in commodities)
		{
			if (SatisfiesCommodity(commodity))
			{
				return true;
			}
		}
		return false;
	}

	public void UpdateVenueCount()
	{
	}

	public Sims3.Gameplay.Autonomy.Autonomy.VenueCount GetVenueCount(int i)
	{
		return null;
	}

	public static bool IsValidName(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return true;
		}
		if ((!GameUtils.IsInstalled(ProductVersion.EP1) && name.Contains("EP01/")) || (!GameUtils.IsInstalled(ProductVersion.EP2) && name.Contains("EP02/")))
		{
			return false;
		}
		return true;
	}

	public static string GetDefaultLotName(LotType type)
	{
		return type switch
		{
			LotType.Commercial => Localization.LocalizeString("Gameplay/Core/Lot/CommunityLotName:None"), 
			LotType.Residential => Localization.LocalizeString("Ui/Caption/GameEntry/PlayFlow/Panel:LotName"), 
			_ => string.Empty, 
		};
	}

	public void SetLotType(LotType type, ResidentialLotSubType resType, CommercialLotSubType comType)
	{
		mLotType = type;
		World.SetLotType(mLotId, mLotType);
		ResidentialLotSubType = resType;
		CommercialLotSubType = comType;
		RealEstateManager.OnLotUpdateType(this);
		EnsureLotObjects();
	}

	public bool IsResidentialOwnedBy(Sim sim)
	{
		if (sim != null)
		{
			if (sim.LotHome == this)
			{
				return true;
			}
			if (IsResidentialLot && sim.IsSelectable)
			{
				RealEstateManager realEstateManager = sim.Household.RealEstateManager;
				if (realEstateManager != null && realEstateManager.FindProperty(this) != null)
				{
					return true;
				}
			}
		}
		return false;
	}

	private CommercialLotSubType GetOutwardFacingLotSubType(CommercialLotSubType taggedLotSubType)
	{
		return taggedLotSubType switch
		{
			CommercialLotSubType.kEP5_ConsignmentStore => CommercialLotSubType.kEP2_ConsignmentStore, 
			CommercialLotSubType.kEP5_FireStation => CommercialLotSubType.kEP2_FireStation, 
			CommercialLotSubType.kEP5_Junkyard => CommercialLotSubType.kEP2_Junkyard, 
			CommercialLotSubType.kEP5_Salon => CommercialLotSubType.kEP2_Salon, 
			CommercialLotSubType.kEP5_DiveBarCriminal => CommercialLotSubType.kEP3_DiveBarCriminal, 
			_ => taggedLotSubType, 
		};
	}

	public bool CanSimTreatAsHome(Sim sim)
	{
		if (sim == null)
		{
			return false;
		}
		if (this == sim.LotHome)
		{
			return true;
		}
		if (IsResidentialLot && sim.IsSelectable)
		{
			return sim.Household.RealEstateManager.FindProperty(this) != null;
		}
		return false;
	}

	public SharedFridgeInventory GetSharedFridgeInventory(Sim sim)
	{
		if (Household != null)
		{
			return Household.SharedFridgeInventory;
		}
		if (sim != null && CanSimTreatAsHome(sim))
		{
			return sim.Household.SharedFridgeInventory;
		}
		return null;
	}

	public SharedFridgeInventory GetSharedFridgeInventory()
	{
		return GetSharedFridgeInventory(PlumbBob.SelectedActor);
	}

	public void OnLotTypeChanged(LotType lotType)
	{
		mLotType = lotType;
		ResidentialLotSubType = World.GetResidentialLotSubType(LotId);
		CommercialLotSubType = World.GetCommercialLotSubType(LotId);
		if (!LotManager.sWorldHasDiveLots && CommercialLotSubType == CommercialLotSubType.kEP10_Diving)
		{
			LotManager.sWorldHasDiveLots = true;
		}
	}

	public bool IsCommunityLotOfType(CommercialLotSubType type)
	{
		if (!IsCommunityLot)
		{
			return false;
		}
		return CommercialLotSubType == type;
	}

	public void UpdateCachedValues()
	{
		UpdateCachedValues(bCacheCost: true);
	}

	public void UpdateCachedValues(bool bCacheCost)
	{
		if (bCacheCost)
		{
			UpdateCachedCost();
		}
		UpdateCachedIsCelebrityLotStatus();
		UpdateCachedIsPurchaseableVenue();
		UpdateCachedBuildableShells();
	}

	private void UpdateCachedBuildableShells()
	{
		BuildableShells = GetObjects<BuildableShell>();
	}

	private void UpdateCachedIsCelebrityLotStatus()
	{
		IsCelebrityLot = mLotType == LotType.Residential && CountObjects<IElectronicGate>() != 0;
	}

	private void UpdateCachedIsPurchaseableVenue()
	{
		IsPurchaseableVenue = false;
		if (IsCommunityLot && RealEstateData.IsPurchasableType(CommercialLotSubType))
		{
			List<RabbitHole> objects = GetObjects((RabbitHole h) => h.RabbitHoleTuning.kPreventLotPurchase);
			IsPurchaseableVenue = objects == null || objects.Count == 0;
		}
	}

	private void UpdateStreetParking()
	{
		if (!IsWorldLot)
		{
			if (!World.GetLotMainEntranceLocation(mLotId, out var worldPos))
			{
				Vector3[] lotEntryPnts = LotEntryPnts;
				worldPos = ((lotEntryPnts.Length == 0) ? Position : lotEntryPnts[0]);
			}
			mStreetParking = new StreetParking(worldPos);
		}
	}

	public void UpdateCachedCost()
	{
		World.MarkLotWorthDirty(LotId);
		mSavedData.mCachedCost = World.GetLotWorth(LotId);
		Vehicle[] objects = GetObjects<Vehicle>();
		Vehicle[] array = objects;
		foreach (Vehicle vehicle in array)
		{
			if (vehicle.GetOwnerLot() != this)
			{
				mSavedData.mCachedCost -= vehicle.Value;
			}
		}
		if (IsHouseboatLot())
		{
			HouseboatSize houseboatSize = GetHouseboatSize();
			if (houseboatSize != HouseboatSize.None)
			{
				HouseboatInfo info = HouseboatUtils.GetInfo(houseboatSize);
				mSavedData.mCachedCost += (int)info.Price;
			}
		}
	}

	public int GetUnfurnishedCost()
	{
		return Cost - CostOfNonStayAfterEvictObjects();
	}

	public int CostOfNonStayAfterEvictObjects()
	{
		int num = 0;
		GameObject[] objects = GetObjects<GameObject>();
		foreach (GameObject gameObject in objects)
		{
			if (!gameObject.StaysAfterEvict() && !gameObject.IsInPublicResidentialRoom && !gameObject.IsInHiddenResidentialRoom)
			{
				num += gameObject.Value;
			}
		}
		return num;
	}

	public bool SelectableSimsCanGoHomeAutonomously(Sim sim)
	{
		float num = SimClock.ElapsedTime(TimeUnit.Hours) - sim.TimeOfLastUserDirectedAction;
		if ((sim.Occupation == null || !sim.Occupation.IsAtWork) && num >= kTimeToWaitForInstructions)
		{
			return true;
		}
		if (num >= kTimeToWaitForInstructionsWhenInNegativeMood)
		{
			float value = sim.Motives.GetValue(CommodityKind.Hunger);
			float value2 = sim.Motives.GetValue(CommodityKind.Energy);
			float value3 = sim.Motives.GetValue(CommodityKind.Bladder);
			if (value < Sims3.Gameplay.Autonomy.Autonomy.HungerThresholdForGoingHome || value2 < Sims3.Gameplay.Autonomy.Autonomy.EnergyThresholdForGoingHome || value3 < Sims3.Gameplay.Autonomy.Autonomy.BladderThresholdForGoingHome)
			{
				return true;
			}
			if (GameUtils.IsInstalled(ProductVersion.EP8))
			{
				float value4 = sim.Motives.GetValue(CommodityKind.Temperature);
				if (value4 < Sims3.Gameplay.Autonomy.Autonomy.SimTemperatureColdThresholdForGoingHome || value4 > Sims3.Gameplay.Autonomy.Autonomy.SimTemperatureHotThresholdForGoingHome)
				{
					return true;
				}
			}
		}
		return false;
	}

	protected Lot()
	{
		InitializeMaps();
	}

	public Lot(ulong lotId)
	{
		InitializeMaps();
		mLotId = lotId;
		mLotCurrent = this;
		mSavedData = new SavedData();
		LoadSaveManager.ObjectGroupsPostLoad += LoadSaveManager_ObjectGroupsPostLoad;
		mSavedData.mAlarmManager = new AlarmManager(lotId);
		mSavedData.mPuddleManager = new PuddleManager();
		mSavedData.mFireManager = new FireManager();
		mSavedData.mTombRoomManager = null;
		mSavedData.mLaundryManager = new LaundryManager();
	}

	private void InitializeMaps()
	{
		mCommodityInteractionMap = new CommodityInteractionMap(this, "Lot Map");
	}

	public void AttachSaveGroup(IScriptObjectGroup isog)
	{
		object obj = isog.FindAttachedObject(typeof(SavedData));
		if (obj == null)
		{
			isog.AttachObject(mSavedData);
		}
	}

	private void LoadSaveManager_ObjectGroupsPostLoad()
	{
		IScriptObjectGroup scriptObjectGroup = ((mLotId == ulong.MaxValue) ? LoadSaveManager.GetGlobalObjectGroup() : LoadSaveManager.GetObjectGroup(new ObjectGuid(mLotId)));
		if (scriptObjectGroup != null && scriptObjectGroup.FindAttachedObject(typeof(SavedData)) is SavedData savedData)
		{
			mSavedData = savedData;
			mSavedData.mAlarmManager.LotId = mLotId;
			if (mSavedData.mPuddleManager == null)
			{
				mSavedData.mPuddleManager = new PuddleManager();
			}
			if (mSavedData.mFireManager == null)
			{
				mSavedData.mFireManager = new FireManager();
			}
			if (mSavedData.mTombRoomManager == null)
			{
				mSavedData.mTombRoomManager = new TombRoomManager(mLotId);
			}
			if (mSavedData.mLaundryManager == null)
			{
				mSavedData.mLaundryManager = new LaundryManager();
			}
		}
	}

	public override void OnCreation()
	{
		base.OnCreation();
		AddInteraction(VisitLot.Singleton);
		AddInteraction(VisitLotWith.VisitWithSingleton);
		AddInteraction(VisitCommunityLot.Singleton);
		AddInteraction(VisitCommunityLotWith.VisitWithSingleton);
		AddInteraction(SneakIntoHouse.Singleton);
		AddInteraction(PurchaseVenue.Singleton);
		AddInteraction(CollectMoney.Singleton);
		AddInteraction(BuyOnThisLot.Singleton);
		AddInteraction(BuildOnThisLot.Singleton);
		AddInteraction(MoveToThisLot.Singleton);
		AddInteraction(CheckUpgradeRequirements.Singleton);
		AddInteraction(Door.PrankDoorbellDitch.Singleton);
		AddInteraction(Door.PrankFlamingBag.Singleton);
		AddInteraction(Door.PrankThrowingEggs.Singleton);
		AddInteraction(TrickOrTreatSituation.TrickOrTreat.Singleton);
		AddInteraction(Helm.LotProxy.Singleton);
		AddInteraction(Helm.ReturnToPortLotProxy.Singleton);
		AddInteraction(Helm.MoveToPortLotProxy.Singleton);
		AddInteraction(Houseboat.GoBelowDeck.LotProxySingleton);
		if (GameUtils.IsInstalled(ProductVersion.EP10))
		{
			AddInteraction(FrontDeskProxyInteractions.Singleton);
		}
		if (GameUtils.IsInstalled(ProductVersion.EP11))
		{
			AddInteraction(AskToStayOverDescendantHome.Singleton);
			Map.AddInteraction(AskToStayOverDescendantHome.Singleton, this);
		}
		if (!GameUtils.IsOnVacation())
		{
			if (GameUtils.IsInstalled(ProductVersion.EP2))
			{
				AddInteraction(InteriorDesigner.EnterRenovationMode.Singleton);
				AddInteraction(InteriorDesigner.CompleteRenovation.Singleton);
				AddInteraction(PrivateEyeInteractions.Stakeout.Singleton);
				AddInteraction(JoinStylistActiveCareer.Singleton);
				AddInteraction(JoinFirefighterActiveCareer.Singleton);
				AddInteraction(PrivateEyeInteractions.BreakIntoHouse.Singleton);
				AddInteraction(GoToOccupationJobLocation.FirefighterSingleton);
			}
			if (Sims3.Gameplay.ActiveCareer.ActiveCareer.ActiveCareerInstalled)
			{
				AddInteraction(GoToOccupationJobLocation.Singleton);
			}
			AddInteraction(ConvertToResort.Singleton);
		}
		Map.AddInteraction(SwipeSomethingAutonomous.Singleton, this);
		Map.AddInteraction(ContemplateSomethingAutonomous.Singleton, this);
		MetaAds.Add(new InteractionObjectPair(VisitLot.Singleton, this));
		MetaAds.Add(new InteractionObjectPair(VisitCommunityLot.Singleton, this));
	}

	public override void OnPick(UIMouseEventArgs eventArgs, GameObjectHit gameObjectHit)
	{
		if (IsResidentialLot)
		{
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null && selectedActor.LotHome != this)
			{
				Tutorialette.TriggerLesson(Lessons.Visiting, null);
			}
		}
		BuildableShell[] buildableShells = BuildableShells;
		int num = 0;
		if (num < buildableShells.Length)
		{
			BuildableShell buildableShell = buildableShells[num];
			buildableShell.OnPick(eventArgs, gameObjectHit);
		}
		else
		{
			base.OnPick(eventArgs, gameObjectHit);
		}
	}

	public void OnHouseholdPick(UIMouseEventArgs eventArgs, GameObjectHit gameObjectHit)
	{
		if (IsResidentialLot)
		{
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null && selectedActor.LotHome != this)
			{
				Tutorialette.TriggerLesson(Lessons.Visiting, null);
			}
		}
		base.OnPick(eventArgs, gameObjectHit);
	}

	protected override void AddCheatInteractions(List<InteractionDefinition> cheatInteractions)
	{
		if (Sims3.Gameplay.ActiveCareer.ActiveCareer.ActiveCareerInstalled)
		{
			cheatInteractions.Add(SpawnJob.Singleton);
		}
	}

	protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
	{
		debugInteractions.Add(DisplayLevelDown.Singleton);
		debugInteractions.Add(DisplayLevelUp.Singleton);
		debugInteractions.Add(MoveHouseholdIn.Singleton);
		debugInteractions.Add(MoveHouseholdOut.Singleton);
		debugInteractions.Add(AddToHousehold.Singleton);
		debugInteractions.Add(DisplayLevelAllDown.Singleton);
		debugInteractions.Add(DisplayLevelAllUp.Singleton);
		debugInteractions.Add(BuildOnThisLot.DebugSingleton);
		debugInteractions.Add(BuyOnThisLot.DebugSingleton);
		debugInteractions.Add(BulldozeThisLot.Singleton);
		debugInteractions.Add(MoveLotToGameBin.Singleton);
		debugInteractions.Add(MoveHouseholdToGameBin.Singleton);
		debugInteractions.Add(IsLotEmpty.Singleton);
		debugInteractions.Add(GenerateLotThumbnails.Singleton);
		debugInteractions.Add(GenerateHouseholdThumbnail.Singleton);
		debugInteractions.Add(GenerateHolidayGreetingCard.Singleton);
		debugInteractions.Add(GeneratePromPicture.Singleton);
		debugInteractions.Add(GenerateEquestrianPicture.Singleton);
		debugInteractions.Add(DeleteObjectsInMeterRange.Singleton);
		debugInteractions.Add(RebuildLotCompositors.Singleton);
		debugInteractions.Add(Debug_SpawnPortalIntro.Singleton);
	}

	public void PostWorldLoad()
	{
		string lotNameKey = World.GetLotNameKey(mLotId);
		if (!string.IsNullOrEmpty(lotNameKey))
		{
			if (Localization.HasLocalizationString(lotNameKey))
			{
				mName = Localization.LocalizeString(lotNameKey);
			}
			else
			{
				mName = lotNameKey;
			}
		}
		else
		{
			mName = World.GetLotName(mLotId);
		}
		mFileName = World.GetLotSaveFileName(mLotId);
		mAllowBuildBuyEdit = World.GetLotBuildBuyEnabledFlag(mLotId);
		mCommercialSubType = World.GetCommercialLotSubType(mLotId);
		mResidentialSubType = World.GetResidentialLotSubType(mLotId);
		mbIsEP10HouseboatLot = World.IsHouseboatLot(mLotId);
		if (mbIsEP10HouseboatLot && mSavedData.mHouseboatParent != ObjectGuid.InvalidObjectGuid)
		{
			World.ParentLotToHouseboat(LotId, mSavedData.mHouseboatParent);
		}
		UpdateLotPosition();
		CalculateMetaAutonomyTypeAndConsiderAddingToPublicMetaObjects();
		UpdateVirtualResidentialSlots();
		if (mLotType != LotType.Residential && mCommercialSubType != CommercialLotSubType.kCommercialUndefined)
		{
			MetaAutonomyTuning tuning = MetaAutonomyManager.GetTuning(GetMetaAutonomyVenueType());
			bool flag = false;
			foreach (CommercialSubTypeData sCommnunityTypeDatum in sCommnunityTypeData)
			{
				if (sCommnunityTypeDatum.CommercialLotSubType == mCommercialSubType)
				{
					flag = true;
					break;
				}
			}
			bool flag2 = tuning == null;
			if (!flag2 && !string.IsNullOrEmpty(mName) && !Localization.HasLocalizationString(mName))
			{
				flag2 = mName.Contains("CatalogObjects/Name:") || mName.Contains("World/");
			}
			if (flag2 || !flag)
			{
				CommercialLotSubType = CommercialLotSubType.kMisc_NoVisitors;
				Name = GetDefaultLotName(mLotType);
				Description = string.Empty;
				CalculateMetaAutonomyTypeAndConsiderAddingToPublicMetaObjects();
				mSavedData.mHasVirtualResidentialSlots = false;
			}
		}
		else if (mLotType == LotType.Residential && mName != null && !IsValidName(mName))
		{
			Name = GetDefaultLotName(mLotType);
			Description = string.Empty;
		}
		if (IsApartmentLot && !GameUtils.IsInstalled(ProductVersion.EP9))
		{
			ResidentialLotSubType = ResidentialLotSubType.kResidentialUndefined;
		}
		if (IsCommunityLot && mCommercialSubType == CommercialLotSubType.kCommercialUndefined)
		{
			CommercialLotSubType = GetCommercialLotSubTypeFromMetaAutonomyType();
		}
		if (mStreetParking == null && !IsWorldLot)
		{
			UpdateStreetParking();
		}
		CacheRoomObjects<IPortalConnectionObject>();
		PortalPathPlan += Sim.OnPortalPathPlan;
		if (mVenueAmbienceManager == null)
		{
			mVenueAmbienceManager = new VenueAmbienceManager(this);
		}
		UpdateCachedValues(mSavedData.mCachedCost == -1);
	}

	private void Dispose(bool fromDtor)
	{
		StopLotVfx();
		mCommodityInteractionMap.Dispose();
		if (mSims != null)
		{
			mSims.Clear();
		}
		if (mAnimals != null)
		{
			mAnimals.Clear();
		}
		if (mObjectsToLookAtPerRoom != null)
		{
			mObjectsToLookAtPerRoom.Clear();
		}
		if (mSavedData.mReactions != null)
		{
			while (mSavedData.mReactions.Count > 0)
			{
				ReactionBroadcaster reactionBroadcaster = mSavedData.mReactions[0];
				reactionBroadcaster.Dispose();
				if (mSavedData.mReactions.Contains(reactionBroadcaster))
				{
					mSavedData.mReactions.Remove(reactionBroadcaster);
				}
			}
		}
		if (CurrEggHuntController != null)
		{
			CurrEggHuntController.StopAndCleanEggHunt();
			CurrEggHuntController = null;
		}
		Sims3.Gameplay.Autonomy.Autonomy.RemovePublicMetaObject(this);
		LoadSaveManager.ObjectGroupsPostLoad -= LoadSaveManager_ObjectGroupsPostLoad;
		AlarmManager alarmManager = AlarmManager;
		if (alarmManager != null)
		{
			alarmManager.RemoveAlarm(mCheckMailTimer);
			alarmManager.RemoveAlarm(mEmptyTrashTimer);
			alarmManager.RemoveAlarm(mGardenOutsideTimer);
			if (mEnchantmentAlarmHandle != AlarmHandle.kInvalidHandle)
			{
				alarmManager.RemoveAlarm(mEnchantmentAlarmHandle);
				mEnchantmentAlarmHandle = AlarmHandle.kInvalidHandle;
			}
			if (mVfxAlarmHandle != AlarmHandle.kInvalidHandle)
			{
				alarmManager.RemoveAlarm(mVfxAlarmHandle);
				mEnchantmentAlarmHandle = AlarmHandle.kInvalidHandle;
			}
			alarmManager.RemoveAlarm(mGoHomeForSeasonChangeTimer);
			DeleteTriggerVolumeTimer();
			if (LotManager.sDebugDestroyedAlarmManagers != null)
			{
				LotManager.sDebugDestroyedAlarmManagers.Add(alarmManager);
			}
			mSavedData.mAlarmManager.Dispose();
			mSavedData.mAlarmManager = null;
		}
		TryTurnOffHolidayHouseLights();
		mRoomRestrictionCheckCallbacks.Clear();
		if (!fromDtor)
		{
			GC.SuppressFinalize(this);
		}
	}

	public override void Dispose()
	{
		base.Dispose();
		Dispose(fromDtor: false);
	}

	~Lot()
	{
		Dispose(fromDtor: true);
	}

	protected override string DefineToString()
	{
		return string.Format("{0:s} 0x{1:x16} {2:s} {3:s}", GetClassName(), LotId, (mLotType == LotType.Residential) ? "Residential" : "Commercial", GetMetaAutonomyType.ToString());
	}

	public override string ToTooltipString()
	{
		return string.Format("{0:s} {1:s} Name: {2:s} Filename: {3:s} \nLotID: {4:x}", GetClassName(), (mLotType == LotType.Residential) ? "Residential" : "Commercial", Name, FileName, LotId);
	}

	public override Tooltip CreateTooltip(Vector2 mousePosition, WindowBase mousedOverWindow, ref Vector2 tooltipPosition)
	{
		TriggerOnHover();
		return new SimpleTextTooltip(ToTooltipString(), !LotManager.DisplayLotTooltip);
	}

	public void LogDumpSummary()
	{
		mCommodityInteractionMap.LogDumpSummary();
		if (Household != null)
		{
			Household.LogDumpSummary();
		}
	}

	public void LogDumpDetails()
	{
		GameObject[] objects = GetObjects<GameObject>();
		for (int i = 0; i < objects.Length; i++)
		{
			_ = objects[i];
		}
		mCommodityInteractionMap.LogDumpDetails();
		if (Household != null)
		{
			Household.LogDumpDetails();
		}
	}

	public virtual uint CountObjects<T>() where T : class
	{
		return Queries.CountObjects<T>(this);
	}

	public virtual T[] GetObjects<T>() where T : class
	{
		return Queries.GetObjects<T>(this);
	}

	public List<T> GetObjects<T>(Predicate<T> predicate) where T : class
	{
		if (predicate == null)
		{
			return new List<T>(GetObjects<T>());
		}
		List<T> list = new List<T>();
		T[] objects = GetObjects<T>();
		foreach (T val in objects)
		{
			if (predicate(val))
			{
				list.Add(val);
			}
		}
		return list;
	}

	private uint CountObjects(Type type, QueriesTestFn testFn)
	{
		if (testFn == null)
		{
			return Sims3.SimIFace.Queries.CountObjects(type, LotId);
		}
		return (uint)GetObjects(type, testFn).Count;
	}

	private List<IGameObject> GetObjects(Type type, QueriesTestFn testFn)
	{
		if (testFn == null)
		{
			Array objects = Sims3.SimIFace.Queries.GetObjects(type, LotId);
			if (objects != null)
			{
				return new List<IGameObject>(objects as IGameObject[]);
			}
			return new List<IGameObject>();
		}
		List<IGameObject> list = new List<IGameObject>();
		if (Sims3.SimIFace.Queries.GetObjects(type, LotId) is IGameObject[] array)
		{
			IGameObject[] array2 = array;
			foreach (IGameObject gameObject in array2)
			{
				if (testFn(gameObject))
				{
					list.Add(gameObject);
				}
			}
		}
		return list;
	}

	public int CountObjectsInRoom<T>(int roomId) where T : class, IGameObject
	{
		int num = 0;
		T[] objects = GetObjects<T>();
		for (int i = 0; i < objects.Length; i++)
		{
			T val = objects[i];
			if (val is IPortalConnectionObject portalConnectionObject)
			{
				int[] roomConnections = portalConnectionObject.GetRoomConnections();
				foreach (int num2 in roomConnections)
				{
					if (num2 == roomId)
					{
						num++;
						break;
					}
				}
			}
			else if (val.RoomId == roomId)
			{
				num++;
			}
		}
		return num;
	}

	public void CacheRoomObjects<T>() where T : class, IGameObject
	{
		mObjectCaches.Remove(typeof(T));
		mObjectCaches.Add(typeof(T), new ObjectCache<T>(this));
	}

	public void RefreshObjectCacheUsers()
	{
		foreach (IObjectCache value in mObjectCaches.Values)
		{
			value.RefreshUsers();
		}
	}

	public void RefreshObjectCaches()
	{
		foreach (IObjectCache value in mObjectCaches.Values)
		{
			value.Refresh();
		}
	}

	public void RefreshObjectCachesIfNecessary(IGameObject obj)
	{
		foreach (Type key in mObjectCaches.Keys)
		{
			if (key.IsInstanceOfType(obj))
			{
				RefreshObjectCaches();
			}
		}
	}

	public int GetObjectCacheVersion<T>()
	{
		if (mObjectCaches.TryGetValue(typeof(T), out var value))
		{
			return value.Version;
		}
		return -1;
	}

	public List<T> GetObjectsInRoom<T>(int roomId) where T : class, IGameObject
	{
		if (mObjectCaches.TryGetValue(typeof(T), out var value))
		{
			return value.GetObjectsInRoom<T>(roomId);
		}
		List<T> list = new List<T>();
		T[] objects = GetObjects<T>();
		for (int i = 0; i < objects.Length; i++)
		{
			T val = objects[i];
			if (val is IPortalConnectionObject portalConnectionObject)
			{
				int[] roomConnections = portalConnectionObject.GetRoomConnections();
				foreach (int num in roomConnections)
				{
					if (num == roomId)
					{
						list.Add(val);
						break;
					}
				}
			}
			else if (val is RoomConnectionObject roomConnectionObject)
			{
				if (roomConnectionObject.ConnectsToRoom(roomId))
				{
					list.Add(val);
				}
			}
			else if (val.RoomId == roomId)
			{
				list.Add(val);
			}
		}
		return list;
	}

	public int GetAllActorsCount()
	{
		return mSims.Count + mAnimals.Count;
	}

	public int GetSimsCount()
	{
		return mSims.Count;
	}

	public int GetPetsCount()
	{
		return mAnimals.Count;
	}

	public bool DoesActorExistOnLot(Sim actor)
	{
		if (!mSims.Contains(actor))
		{
			return mAnimals.Contains(actor);
		}
		return true;
	}

	public bool DoesSimExist(Predicate<Sim> test)
	{
		return mSims.Exists(test);
	}

	public IEnumerable<Sim> GetSims()
	{
		return mSims;
	}

	public List<Sim> GetSims(Predicate<Sim> test)
	{
		List<Sim> list = new List<Sim>();
		if (test == null)
		{
			return list;
		}
		foreach (Sim mSim in mSims)
		{
			if (test(mSim))
			{
				list.Add(mSim);
			}
		}
		return list;
	}

	public List<Sim> GetAllActors()
	{
		List<Sim> list = new List<Sim>();
		if (mSims.Count > 0)
		{
			list.AddRange(mSims);
		}
		if (mAnimals.Count > 0)
		{
			list.AddRange(mAnimals);
		}
		return list;
	}

	public IEnumerable<Sim> GetAnimals()
	{
		return mAnimals;
	}

	public List<Sim> GetAnimals(Predicate<Sim> test)
	{
		List<Sim> list = new List<Sim>();
		if (test == null)
		{
			return list;
		}
		foreach (Sim mAnimal in mAnimals)
		{
			if (test(mAnimal))
			{
				list.Add(mAnimal);
			}
		}
		return list;
	}

	public List<Sim> GetAnimalsOfType(CASAGSAvailabilityFlags type)
	{
		List<Sim> list = new List<Sim>();
		foreach (Sim mAnimal in mAnimals)
		{
			if ((mAnimal.SimDescription.GetCASAGSAvailabilityFlags() & type) != 0)
			{
				list.Add(mAnimal);
			}
		}
		return list;
	}

	public static bool CanObjBePackedOrSold(GameObject obj, bool bAllowInventoryObjects)
	{
		if (!bAllowInventoryObjects && obj.ItemComp != null && obj.ItemComp.InventoryParent != null)
		{
			return false;
		}
		if (!obj.CanObjBePackedOrSold())
		{
			return false;
		}
		if (obj.GetBuildBuyCategoryFlags(out var buildFlags, out var buyFlags, out var _, out var _))
		{
			if ((buildFlags != 2147483648u && buildFlags != 0) || buyFlags == 0 || buyFlags == 2147483648u || (buyFlags & 0x40000000) != 0)
			{
				return obj.PackForMovingOverride();
			}
			return true;
		}
		return false;
	}

	public int CalculateFurnitureWorth()
	{
		int num = 0;
		GameObject[] objects = GetObjects<GameObject>();
		foreach (GameObject gameObject in objects)
		{
			if (CanObjBePackedOrSold(gameObject, bAllowInventoryObjects: false))
			{
				num += gameObject.Value;
			}
		}
		return num;
	}

	public bool CommonVisitTest(Sim a, Lot target, bool isAutonomous, bool shouldTestTimeOfLastVisit, ulong simFinderActorID, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
	{
		if (isAutonomous && a.IsSelectable && AutonomyRestrictions.GetLevel(a.IsHuman) < AutonomyLevel.Max)
		{
			return false;
		}
		if (shouldTestTimeOfLastVisit && isAutonomous && a.LastAutonomousVisitDate.Ticks != 0)
		{
			float num = SimClock.ElapsedTime(TimeUnit.Days, a.LastAutonomousVisitDate);
			if (num < AutonomousVisitFrequencyInDays)
			{
				return false;
			}
			if (target.IsHouseboatLot())
			{
				Houseboat houseboat = target.GetHouseboat();
				if (houseboat != null && houseboat.CurrentStatus != Houseboat.Status.Docked)
				{
					return false;
				}
			}
		}
		if (target.IsCommunityLot)
		{
			return false;
		}
		if (target.IsResidentialOwnedBy(a))
		{
			return false;
		}
		Callbox callbox = null;
		if (target.IsResidentialLot)
		{
			callbox = target.FindCallbox();
		}
		if ((target == null || target.Household == null) && callbox == null)
		{
			if (RealEstateManager.IsVacationLotOwned(a.Household, GameUtils.GetCurrentWorld(), target.LotId))
			{
				greyedOutTooltipCallback = () => CommonTestLocalizeString("OwnedVacationLot");
			}
			else
			{
				greyedOutTooltipCallback = () => CommonTestLocalizeString("NoOneLivesHere", a);
			}
			return false;
		}
		NpcParty npcParty = NpcParty.TryGetNpcPartyOnLot(target);
		if (target.IsCelebrityLot && npcParty == null && !target.CanVisitCelebrityLot(a))
		{
			greyedOutTooltipCallback = () => CommonTestLocalizeString("PrivateCelebrityLot");
			return false;
		}
		if (simFinderActorID == 0 && VisitSituation.IsTooLateToVisit())
		{
			greyedOutTooltipCallback = () => CommonTestLocalizeString("TooLateToVisit", a);
			return false;
		}
		if (npcParty != null && npcParty.IsVisibleToPlayer() && npcParty.IsSimBanned(a))
		{
			greyedOutTooltipCallback = () => CommonTestLocalizeString("NotOnGuestList", a);
			return false;
		}
		if ((a.Occupation == null || !a.Occupation.HasJobAtLot(target)) && callbox == null)
		{
			if (target.GetSimsCount() == 0)
			{
				greyedOutTooltipCallback = () =>
				{
					if (target.Household != null)
					{
						Sim sim = a.SocialComponent.FindSimIKnowBest(target.Household.Sims);
						if (sim != null)
						{
							if (sim.LotCurrent.IsPark)
							{
								return CommonTestLocalizeString("OwnerAtPark", sim);
							}
							return sim.LotCurrent.GetMetaAutonomyType switch
							{
								MetaAutonomyType.ArtGallery => CommonTestLocalizeString("OwnerAtArtGallery", sim), 
								MetaAutonomyType.BeachVenue => CommonTestLocalizeString("OwnerAtBeach", sim), 
								MetaAutonomyType.Pool => CommonTestLocalizeString("OwnerAtPool", sim), 
								MetaAutonomyType.Library => CommonTestLocalizeString("OwnerAtLibrary", sim), 
								MetaAutonomyType.Graveyard => CommonTestLocalizeString("OwnerAtGraveyard", sim), 
								_ => CommonTestLocalizeString("OwnerOutSomewhere", sim), 
							};
						}
					}
					return CommonTestLocalizeString("NobodyHome", a);
				};
				return false;
			}
			IEnumerable<Sim> sims = target.GetSims();
			bool flag = false;
			bool flag2 = false;
			foreach (Sim item in sims)
			{
				if (item.IsAtHome)
				{
					flag = true;
				}
				if (item.SimDescription.Age == CASAgeGenderFlags.Child)
				{
					flag2 = true;
				}
			}
			if (!flag)
			{
				greyedOutTooltipCallback = () => CommonTestLocalizeString("NobodyHome", a);
				return false;
			}
			if (a.SimDescription.Age == CASAgeGenderFlags.Child && !flag2 && isAutonomous)
			{
				greyedOutTooltipCallback = () => CommonTestLocalizeString("NoChildrenLiveHere", a);
				return false;
			}
		}
		if (a.LotCurrent == target && !a.IsOutside && a.VirtualLotHome != a.LotCurrent)
		{
			return false;
		}
		if (isAutonomous && a.IsNeighborOfPlayerWhoIsLastOneAtHome)
		{
			return false;
		}
		if (shouldTestTimeOfLastVisit && a.LastVisitedSomeone.Ticks != 0)
		{
			float num2 = SimClock.ElapsedTime(TimeUnit.Days, a.LastVisitedSomeone);
			if (num2 < 1f && isAutonomous)
			{
				return false;
			}
		}
		if (a.LotHome == target)
		{
			return false;
		}
		if (isAutonomous && a.IsNPC && a.SimDescription.IsCelebrity)
		{
			Household household = target.Household;
			if (household != null && household.IsActive)
			{
				bool flag3 = false;
				foreach (Sim sim2 in household.Sims)
				{
					if (sim2.LotCurrent == target && CelebrityManager.CanSocialize(sim2, a))
					{
						flag3 = true;
						break;
					}
				}
				if (!flag3)
				{
					return false;
				}
			}
		}
		return true;
	}

	public Sim CheckForHostWhenVisiting(Sim actor, Lot lotTarget, Route r, RouteEvent re)
	{
		VisitSituation visitSituation = VisitSituation.FindVisitSituationInvolvingGuest(actor);
		if (visitSituation != null && visitSituation.IsInStateHostOutside())
		{
			return null;
		}
		Sim sim = null;
		if (actor.LotCurrent == lotTarget && actor.LotCurrent.Household != null)
		{
			foreach (Sim sim2 in actor.LotCurrent.Household.Sims)
			{
				if (sim2.IsAtHome && sim2.IsOutside)
				{
					sim = sim2;
					break;
				}
			}
		}
		if (sim != null)
		{
			r?.Stop(StopMode.kStop_Soft);
		}
		return sim;
	}

	public bool MoveAwayFromDoor(Sim actor, Lot lotTarget)
	{
		Door door = null;
		Route r = null;
		bool result = lotTarget.RouteToFrontDoor(actor, Sim.MinStandBackFromDoorDistance, Sim.MaxStandBackFromDoorDistance, ref door, wantToBeOutside: true, ref r, doRoute: true);
		if (door != null)
		{
			actor.RouteTurnToFace(door.Position);
		}
		return result;
	}

	public bool IsAnotherSimPreparingFood(Sim sim)
	{
		if (!IsResidentialLot)
		{
			return false;
		}
		IEnumerable<Sim> sims = GetSims();
		if (sims != null)
		{
			foreach (Sim item in sims)
			{
				if (item != sim && !item.HasBeenDestroyed && item.InteractionQueue.GetHeadInteraction() is ICookingInteraction { IsPreparingGroupServing: not false })
				{
					return true;
				}
			}
		}
		return false;
	}

	public static IEnumerable<LotLocation> GetAllLotLocations(Vector3 min, Vector3 max)
	{
		LotLocation location = default;
		LotLocation location2 = default;
		World.GetLotLocation(min, ref location);
		World.GetLotLocation(max, ref location2);
		int num = Math.Min(location.mX, location2.mX);
		int num2 = Math.Max(location.mX, location2.mX);
		int num3 = Math.Min(location.mZ, location2.mZ);
		int num4 = Math.Max(location.mZ, location2.mZ);
		List<LotLocation> list = new List<LotLocation>();
		for (int i = num; i <= num2; i++)
		{
			for (int j = num3; j <= num4; j++)
			{
				list.Add(new LotLocation(i, j, location.mLevel, 0));
			}
		}
		return list;
	}

	public void AddPrivacySituation()
	{
		mNumberOfPrivacySituations++;
	}

	public void RemovePrivacySituation()
	{
		mNumberOfPrivacySituations--;
	}

	public void RegisterRoomRestrictionCheckCallback(int roomId, OnAllowedInRoomCheck callback)
	{
		if (!mRoomRestrictionCheckCallbacks.TryGetValue(roomId, out var value))
		{
			value = new List<OnAllowedInRoomCheck>();
			mRoomRestrictionCheckCallbacks.Add(roomId, value);
		}
		value.Add(callback);
		RefreshObjectCacheUsers();
	}

	public void UnRegisterRoomRestrictionCheckCallback(int roomId, OnAllowedInRoomCheck callback)
	{
		if (mRoomRestrictionCheckCallbacks.TryGetValue(roomId, out var value))
		{
			value.Remove(callback);
			if (value.Count == 0)
			{
				mRoomRestrictionCheckCallbacks.Remove(roomId);
			}
			RefreshObjectCacheUsers();
		}
	}

	public bool IsRoomRestricted(int roomId, Sim sim)
	{
		if (mRoomRestrictionCheckCallbacks.TryGetValue(roomId, out var value))
		{
			foreach (OnAllowedInRoomCheck item in value)
			{
				if (!item(roomId, sim))
				{
					return true;
				}
			}
		}
		return false;
	}

	public List<PrivacySituation> GetRoomPrivacySituations(int roomId)
	{
		List<PrivacySituation> list = new List<PrivacySituation>();
		if (mOnPortalPathPlanHandler != null)
		{
			Delegate[] invocationList = mOnPortalPathPlanHandler.GetInvocationList();
			Delegate[] array = invocationList;
			for (int i = 0; i < array.Length; i++)
			{
				PortalPathPlanHandler portalPathPlanHandler = (PortalPathPlanHandler)array[i];
				if (portalPathPlanHandler.Target is PrivacySituation { SyncTarget: not null } privacySituation && privacySituation.RoomId == roomId)
				{
					list.Add(privacySituation);
				}
			}
		}
		return list;
	}

	private void UpdateDoorPrivacy()
	{
		if (!mbNeedPrivacyUpdate)
		{
			return;
		}
		Door[] objects = Queries.GetObjects<Door>(this);
		if (mOnPortalPathPlanHandler != null)
		{
			List<int> list = new List<int>();
			try
			{
				Delegate[] invocationList = mOnPortalPathPlanHandler.GetInvocationList();
				Delegate[] array = invocationList;
				for (int i = 0; i < array.Length; i++)
				{
					PortalPathPlanHandler portalPathPlanHandler = (PortalPathPlanHandler)array[i];
					if (portalPathPlanHandler.Target is PrivacySituation privacySituation)
					{
						list.Add(privacySituation.SyncTarget.RoomId);
					}
				}
			}
			catch (Exception)
			{
			}
			Door[] array2 = objects;
			foreach (Door door in array2)
			{
				if (list.IndexOf(door.RoomId) != -1)
				{
					door.EnablePrivacy();
				}
				else
				{
					door.DisablePrivacy();
				}
			}
		}
		else
		{
			Door[] array3 = objects;
			foreach (Door door2 in array3)
			{
				door2.DisablePrivacy();
			}
		}
		mbNeedPrivacyUpdate = false;
	}

	public void RequestPrivacyUpdate()
	{
		mbNeedPrivacyUpdate = true;
	}

	public PortalLockedCallbackResults OnPortalPathPlan(Sim actor, GameObject portalObj, int roomFrom, int roomTo, bool initialLockedSetting)
	{
		if (mOnPortalPathPlanHandler != null)
		{
			PortalPlanEventArgs e = new PortalPlanEventArgs(actor, portalObj, this, roomFrom, roomTo, initialLockedSetting);
			Delegate[] invocationList = mOnPortalPathPlanHandler.GetInvocationList();
			int i = 0;
			for (int num = invocationList.Length; i < num; i++)
			{
				PortalPathPlanHandler portalPathPlanHandler = invocationList[i] as PortalPathPlanHandler;
				try
				{
					portalPathPlanHandler(e);
				}
				catch (Exception)
				{
				}
			}
			if (e.Locked)
			{
				return PortalLockedCallbackResults.PortalLocked;
			}
			if (e.Discouraged)
			{
				return PortalLockedCallbackResults.PortalDiscouraged;
			}
			return PortalLockedCallbackResults.PortalUnlocked;
		}
		return PortalLockedCallbackResults.NoListeners;
	}

	public bool RoomLockedByPrivacy(Sim actor, int roomId)
	{
		if (actor.RoomId == roomId)
		{
			return false;
		}
		InteractionInstance headInteraction = actor.InteractionQueue.GetHeadInteraction();
		if (headInteraction is IJealousReaction)
		{
			return false;
		}
		if (mOnPortalPathPlanHandler != null)
		{
			Delegate[] invocationList = mOnPortalPathPlanHandler.GetInvocationList();
			int i = 0;
			for (int num = invocationList.Length; i < num; i++)
			{
				PortalPathPlanHandler portalPathPlanHandler = invocationList[i] as PortalPathPlanHandler;
				if (portalPathPlanHandler.Target is PrivacySituation privacySituation && privacySituation.RoomId == roomId && !privacySituation.SimIsInPrivacySituation(actor) && !privacySituation.OtherSimCanJoinSituation(actor) && !privacySituation.OtherSimCanIgnorePrivacy(actor))
				{
					return true;
				}
			}
		}
		return false;
	}

	private void UpdateDisplayLevelInfo()
	{
		mDisplayLevelInfo = World.LotGetDisplayLevelInfo(LotId);
	}

	public bool ChangeDisplayLevelCheck(int count)
	{
		UpdateDisplayLevelInfo();
		int num = mDisplayLevelInfo.mCurrent;
		if (num < mDisplayLevelInfo.mMin)
		{
			num = mDisplayLevelInfo.mMin;
		}
		if (num > mDisplayLevelInfo.mMax)
		{
			num = mDisplayLevelInfo.mMax;
		}
		int num2 = num + count;
		if (num2 < mDisplayLevelInfo.mMin)
		{
			return false;
		}
		if (num2 > mDisplayLevelInfo.mMax + 1)
		{
			return false;
		}
		return true;
	}

	public bool ChangeDisplayLevel(int count)
	{
		UpdateDisplayLevelInfo();
		return SetDisplayLevel(mDisplayLevelInfo.mCurrent + count);
	}

	public bool SetDisplayLevel(int newLevel)
	{
		UpdateDisplayLevelInfo();
		int i = mDisplayLevelInfo.mCurrent;
		if (i == newLevel)
		{
			return true;
		}
		if (IsDivingLot && !GameStates.IsBuildBuyLikeState && !World.IsEditInGameFromWBMode())
		{
			bool flag = false;
			Household activeHousehold = Household.ActiveHousehold;
			if (activeHousehold != null)
			{
				foreach (Sim sim in activeHousehold.Sims)
				{
					if (sim.LotCurrent == this && sim.IsOnDivingFloor)
					{
						flag = true;
						break;
					}
				}
			}
			if (!flag && newLevel == 0)
			{
				return false;
			}
		}
		bool result = true;
		int num = mDisplayLevelInfo.mMax + 1;
		if (newLevel < mDisplayLevelInfo.mMin)
		{
			newLevel = mDisplayLevelInfo.mMin;
			result = false;
		}
		if (newLevel > num)
		{
			newLevel = num;
			result = false;
		}
		int num2 = ((newLevel > i) ? 1 : (-1));
		bool p = num2 > 0;
		for (; i != newLevel; i += num2)
		{
			LotManager.LotChangeDisplayLevel(this, p);
		}
		LastDisplayedLevel = newLevel;
		return result;
	}

	public void OnLevelChanged()
	{
		int mCurrent = mDisplayLevelInfo.mCurrent;
		UpdateDisplayLevelInfo();
		int mCurrent2 = mDisplayLevelInfo.mCurrent;
		int mMax = mDisplayLevelInfo.mMax;
		BuildableShell[] buildableShells = BuildableShells;
		foreach (BuildableShell buildableShell in buildableShells)
		{
			buildableShell.OnLotLevelChanged(mCurrent2, mCurrent, mMax);
		}
	}

	public void SetVisibility(bool bVisible, bool bOutside)
	{
		World.LotSetVisibility(LotId, bVisible, bOutside);
	}

	public void UpdateVisibility()
	{
		World.LotUpdateVisibility(LotId);
	}

	public void RoofUp()
	{
		World.LotRoofUp(mLotId);
		DisplayLevelChanged = true;
	}

	public bool IsCurrentLevelOnRoofOrAttic()
	{
		UpdateDisplayLevelInfo();
		return mDisplayLevelInfo.mCurrent >= mDisplayLevelInfo.mMax;
	}

	public int NextCameraLevelUp()
	{
		if (mDisplayLevelInfo.mCurrent >= mDisplayLevelInfo.mMaxAvailableLevel)
		{
			return int.MinValue;
		}
		bool flag = false;
		if (HasVirtualResidentialSlots && (Household == null || !Household.IsActive) && Household.ActiveHousehold != null && !Household.ActiveHousehold.IsGreetedOnLot(this, ObjectGuid.InvalidObjectGuid))
		{
			flag = true;
		}
		if (!GameStates.IsLiveState && (!Commands.sRestrictBuildBuyInBuildings || BuyController.IsBuyDebugEnabled()))
		{
			return mDisplayLevelInfo.mCurrent + 1;
		}
		for (int i = mDisplayLevelInfo.mCurrent + 1; i <= mDisplayLevelInfo.mMaxAvailableLevel; i++)
		{
			bool flag2 = true;
			if (IsLevelSkipped(i))
			{
				flag2 = false;
			}
			else if (GameStates.IsLiveState && PlumbBob.SelectedActor != null)
			{
				LotLocation location = default;
				ulong lotLocation = World.GetLotLocation(PlumbBob.SelectedActor.Position, ref location);
				int num = (World.IsDeckFoundationAtLotLoc(lotLocation, location.mX, location.mZ, 0) ? 1 : 0);
				if (flag && PlumbBob.SelectedActor != null && i > num && i > PlumbBob.SelectedActor.Level)
				{
					flag2 = false;
				}
				else if (TombRoomManager != null && !TombRoomManager.CanChangeLotCameraLevel(i))
				{
					flag2 = false;
				}
			}
			if (flag2)
			{
				return i;
			}
		}
		return int.MinValue;
	}

	public int NextCameraLevelDown()
	{
		if (mDisplayLevelInfo.mCurrent <= mDisplayLevelInfo.mMin)
		{
			return int.MaxValue;
		}
		bool flag = false;
		if (HasVirtualResidentialSlots && (Household == null || !Household.IsActive) && Household.ActiveHousehold != null && !Household.ActiveHousehold.IsGreetedOnLot(this, ObjectGuid.InvalidObjectGuid))
		{
			flag = true;
		}
		if (!GameStates.IsLiveState && (!Commands.sRestrictBuildBuyInBuildings || BuyController.IsBuyDebugEnabled()))
		{
			return mDisplayLevelInfo.mCurrent - 1;
		}
		for (int num = mDisplayLevelInfo.mCurrent - 1; num >= mDisplayLevelInfo.mMin; num--)
		{
			bool flag2 = true;
			if (IsLevelSkipped(num))
			{
				flag2 = false;
			}
			else if (GameStates.IsLiveState)
			{
				if (flag && !HasPublicRooms(num))
				{
					flag2 = false;
				}
				else if (TombRoomManager != null && !TombRoomManager.CanChangeLotCameraLevel(num))
				{
					flag2 = false;
				}
			}
			if (flag2)
			{
				return num;
			}
		}
		return int.MaxValue;
	}

	public bool CanLevelUp(bool fogEnabled)
	{
		if (CommercialLotSubType == CommercialLotSubType.kEP6_BigShow && World.IsDarkLotRenderingEnabled(LotId) && mDisplayLevelInfo.mCurrent >= 0)
		{
			return false;
		}
		UpdateDisplayLevelInfo();
		if (mDisplayLevelInfo.mCurrent < mDisplayLevelInfo.mMaxAvailableLevel && (!fogEnabled || NextCameraLevelUp() > mDisplayLevelInfo.mCurrent))
		{
			return true;
		}
		return false;
	}

	public bool CanLevelDown(bool fogEnabled)
	{
		if (CommercialLotSubType == CommercialLotSubType.kEP6_BigShow && World.IsDarkLotRenderingEnabled(LotId) && mDisplayLevelInfo.mCurrent <= 0)
		{
			return false;
		}
		UpdateDisplayLevelInfo();
		if (mDisplayLevelInfo.mCurrent > mDisplayLevelInfo.mMin && (!fogEnabled || NextCameraLevelDown() < mDisplayLevelInfo.mCurrent))
		{
			if (IsDivingLot && !GameStates.IsBuildBuyLikeState && !World.IsEditInGameFromWBMode())
			{
				bool result = false;
				if (Household.ActiveHousehold != null)
				{
					foreach (Sim sim in Household.ActiveHousehold.Sims)
					{
						if (sim.LotCurrent == this && sim.IsOnDivingFloor)
						{
							result = true;
							break;
						}
					}
				}
				return result;
			}
			return true;
		}
		return false;
	}

	public bool WasRefreshed()
	{
		return World.LotWasRefreshed(mLotId);
	}

	public void DoAutoRoof()
	{
		World.LotDoAutoRoof(mLotId);
	}

	public void SetAutoRoofStyle(ResourceKey productKey)
	{
		World.LotSetAutoRoofStyle(mLotId, productKey);
	}

	public ResourceKey GetAutoRoofStyle()
	{
		return World.LotGetAutoRoofStyle(mLotId);
	}

	public ResourceKey GetDefaultAutoRoofStyle()
	{
		return World.LotGetDefaultAutoRoofStyle(mLotId);
	}

	public bool GetIsAutoRoofEnabled()
	{
		return World.LotGetIsAutoRoofEnabled(mLotId);
	}

	public bool GetAreRoofChangesAllowed()
	{
		return World.LotAreRoofChangesAllowed(mLotId);
	}

	public void WorldBuilderSetPublicResidentialRoom(PublicRoomMarker marker)
	{
		if (!mSavedData.mPublicResidentialRooms.Contains(marker.RoomId))
		{
			mSavedData.mPublicResidentialRooms.Add(marker.RoomId);
		}
	}

	public void WorldBuilderSetHiddenRoom(HiddenRoomMarker marker)
	{
		if (!mSavedData.mHiddenRooms.Contains(marker.RoomId))
		{
			mSavedData.mHiddenRooms.Add(marker.RoomId);
		}
	}

	public void WorldBuilderSetLevelSkipLevel(LevelSkipMarker marker)
	{
		if (!mSavedData.mSkippedLevels.Contains(marker.Level))
		{
			mSavedData.mSkippedLevels.Add(marker.Level);
		}
	}

	public void UpdateRoomMarkers()
	{
		mSavedData.mPublicResidentialRooms.Clear();
		PublicRoomMarker[] objects = GetObjects<PublicRoomMarker>();
		foreach (PublicRoomMarker publicRoomMarker in objects)
		{
			int roomId = publicRoomMarker.RoomId;
			if (!mSavedData.mPublicResidentialRooms.Contains(roomId))
			{
				mSavedData.mPublicResidentialRooms.Add(publicRoomMarker.RoomId);
			}
		}
		mSavedData.mHiddenRooms.Clear();
		HiddenRoomMarker[] objects2 = GetObjects<HiddenRoomMarker>();
		foreach (HiddenRoomMarker hiddenRoomMarker in objects2)
		{
			int roomId2 = hiddenRoomMarker.RoomId;
			if (!mSavedData.mHiddenRooms.Contains(roomId2))
			{
				mSavedData.mHiddenRooms.Add(hiddenRoomMarker.RoomId);
			}
		}
		mSavedData.mSkippedLevels.Clear();
		LevelSkipMarker[] objects3 = GetObjects<LevelSkipMarker>();
		foreach (LevelSkipMarker levelSkipMarker in objects3)
		{
			int level = levelSkipMarker.Level;
			if (!mSavedData.mSkippedLevels.Contains(level))
			{
				mSavedData.mSkippedLevels.Add(levelSkipMarker.Level);
			}
		}
	}

	public bool IsRoomInPublicList(int roomId)
	{
		return mSavedData.mPublicResidentialRooms.Contains(roomId);
	}

	public bool IsRoomPublic(int roomId)
	{
		if (!mSavedData.mPublicResidentialRooms.Contains(roomId))
		{
			return LotManager.RoomIdIsOutside(roomId);
		}
		return true;
	}

	public bool IsRoomHidden(int roomId)
	{
		return mSavedData.mHiddenRooms.Contains(roomId);
	}

	public bool IsLevelSkipped(int level)
	{
		return mSavedData.mSkippedLevels.Contains(level);
	}

	public bool HasPublicRooms(int level)
	{
		if (level < 1 || level >= mDisplayLevelInfo.mMaxAvailableLevel)
		{
			return true;
		}
		int[] insideRoomsAtLevel = World.GetInsideRoomsAtLevel(LotId, level, eRoomDefinition.LightBlocking);
		if (insideRoomsAtLevel.Length == 0)
		{
			return false;
		}
		int[] array = insideRoomsAtLevel;
		foreach (int roomId in array)
		{
			if (IsRoomPublic(roomId))
			{
				return true;
			}
		}
		return false;
	}

	public bool HasValidStreetParking()
	{
		if (StreetParking == null)
		{
			return false;
		}
		return StreetParking.ParkingIsOnSamePieceOfLand(mPosition);
	}

	private void ClearNPCDoor(object householdOrSimdesc)
	{
		if (!mSavedData.mDoorsToVirtualResidentDictionary.ContainsValue(householdOrSimdesc))
		{
			return;
		}
		ObjectGuid objectGuid = ObjectGuid.InvalidObjectGuid;
		foreach (KeyValuePair<ObjectGuid, object> item in mSavedData.mDoorsToVirtualResidentDictionary)
		{
			if (item.Value == householdOrSimdesc)
			{
				objectGuid = item.Key;
				break;
			}
		}
		if (objectGuid != ObjectGuid.InvalidObjectGuid)
		{
			mSavedData.mDoorsToVirtualResidentDictionary.Remove(objectGuid);
		}
	}

	public void UpdateVirtualResidentialSlots()
	{
		mSavedData.mHasVirtualResidentialSlots = IsResidentialLot && GetObjects<PublicRoomMarker>().Length != 0;
		if (!mSavedData.mHasVirtualResidentialSlots)
		{
			return;
		}
		Door[] objects = GetObjects<Door>();
		foreach (Door door in objects)
		{
			if (door.IsNPCDoor)
			{
				return;
			}
		}
		if (GetObjects<IElevatorObject>().Length == 0)
		{
			mSavedData.mHasVirtualResidentialSlots = false;
		}
	}

	public void PlaceInNPCDoor(object simDescOrHousehold)
	{
		List<Door> list = new List<Door>();
		Door[] objects = GetObjects<Door>();
		foreach (Door door in objects)
		{
			if (door.IsNPCDoor && !mSavedData.mDoorsToVirtualResidentDictionary.ContainsKey(door.ObjectId))
			{
				list.Add(door);
			}
		}
		if (list.Count > 0)
		{
			mSavedData.mDoorsToVirtualResidentDictionary.Add(RandomUtil.GetRandomObjectFromList(list).ObjectId, simDescOrHousehold);
		}
	}

	public void AssignNPCDoors()
	{
		List<Door> list = new List<Door>();
		Door[] objects = GetObjects<Door>();
		Dictionary<ObjectGuid, object> mDoorsToVirtualResidentDictionary = mSavedData.mDoorsToVirtualResidentDictionary;
		Door[] array = objects;
		foreach (Door door in array)
		{
			if (door.IsNPCDoor)
			{
				if (mDoorsToVirtualResidentDictionary.TryGetValue(door.ObjectId, out var value))
				{
					bool flag = false;
					if (mVirtualSlotHouseholds.Contains(value as Household))
					{
						flag = true;
					}
					if (mVirtualSlotSims.Contains(value as SimDescription))
					{
						flag = true;
					}
					if (!flag)
					{
						mDoorsToVirtualResidentDictionary.Remove(door.ObjectId);
						list.Add(door);
					}
				}
				else
				{
					list.Add(door);
				}
			}
			else if (mDoorsToVirtualResidentDictionary.ContainsKey(door.ObjectId))
			{
				mDoorsToVirtualResidentDictionary.Remove(door.ObjectId);
			}
		}
		List<object> list2 = new List<object>();
		List<ObjectGuid> list3 = new List<ObjectGuid>();
		foreach (SimDescription mVirtualSlotSim in mVirtualSlotSims)
		{
			if (mDoorsToVirtualResidentDictionary.ContainsValue(mVirtualSlotSim))
			{
				foreach (KeyValuePair<ObjectGuid, object> item in mDoorsToVirtualResidentDictionary)
				{
					if (item.Value == mVirtualSlotSim)
					{
						Door door2 = GameObject.GetObject<Door>(item.Key);
						List<Door> list4 = new List<Door>(objects);
						if (!list4.Contains(door2) || door2 == null)
						{
							list2.Add(mVirtualSlotSim);
							list3.Add(item.Key);
						}
					}
				}
			}
			else
			{
				list2.Add(mVirtualSlotSim);
			}
		}
		foreach (Household mVirtualSlotHousehold in mVirtualSlotHouseholds)
		{
			if (mDoorsToVirtualResidentDictionary.ContainsValue(mVirtualSlotHousehold))
			{
				foreach (KeyValuePair<ObjectGuid, object> item2 in mDoorsToVirtualResidentDictionary)
				{
					if (item2.Value == mVirtualSlotHousehold)
					{
						Door door3 = GameObject.GetObject<Door>(item2.Key);
						List<Door> list5 = new List<Door>(objects);
						if (!list5.Contains(door3) || door3 == null)
						{
							list2.Add(mVirtualSlotHousehold);
							list3.Add(item2.Key);
						}
					}
				}
			}
			else
			{
				list2.Add(mVirtualSlotHousehold);
			}
		}
		foreach (ObjectGuid item3 in list3)
		{
			mDoorsToVirtualResidentDictionary.Remove(item3);
		}
		while (list.Count > 0 && list2.Count != 0)
		{
			object randomObjectFromList = RandomUtil.GetRandomObjectFromList(list2);
			Door randomObjectFromList2 = RandomUtil.GetRandomObjectFromList(list);
			list.Remove(randomObjectFromList2);
			mDoorsToVirtualResidentDictionary.Add(randomObjectFromList2.ObjectId, randomObjectFromList);
			list2.Remove(randomObjectFromList);
		}
	}

	public Door GetAssociatedNPCDoor(object simDescOrHousehold)
	{
		if (!mSavedData.mDoorsToVirtualResidentDictionary.ContainsValue(simDescOrHousehold))
		{
			if (simDescOrHousehold is SimDescription simDescription)
			{
				return GetAssociatedNPCDoor(simDescription.Household);
			}
			return null;
		}
		foreach (KeyValuePair<ObjectGuid, object> item in mSavedData.mDoorsToVirtualResidentDictionary)
		{
			if (item.Value == simDescOrHousehold)
			{
				return GameObject.GetObject<Door>(item.Key);
			}
		}
		return null;
	}

	public object GetAssociatedNPCResident(Door door)
	{
		if (!mSavedData.mDoorsToVirtualResidentDictionary.ContainsKey(door.ObjectId))
		{
			return null;
		}
		return mSavedData.mDoorsToVirtualResidentDictionary[door.ObjectId];
	}

	public void PostImportDoorFixup()
	{
		mSavedData.mDoorsToVirtualResidentDictionary.Clear();
		if (mImportedDoorList == null || mImportedDoorList.Count <= 0)
		{
			return;
		}
		uint num = 0u;
		foreach (ObjectGuid mImportedDoor in mImportedDoorList)
		{
			object obj = null;
			obj = ((!mImportedDoorIsHouseholdList[num]) ? ((object)SimDescription.Find(mImportedResidentList[num])) : ((object)Household.Find(mImportedResidentList[num])));
			mSavedData.mDoorsToVirtualResidentDictionary.Add(mImportedDoor, obj);
			num++;
		}
		mImportedDoorList = null;
		mImportedResidentList = null;
		mImportedDoorIsHouseholdList = null;
	}

	public List<SimDescription> GetAllSimDescriptionsThatLiveOnThisLot()
	{
		List<SimDescription> list = new List<SimDescription>();
		if (Household != null)
		{
			list.AddRange(Household.AllSimDescriptions);
		}
		foreach (Household virtualSlotHousehold in VirtualSlotHouseholds)
		{
			list.AddRange(virtualSlotHousehold.AllSimDescriptions);
		}
		list.AddRange(VirtualSlotSims);
		return list;
	}

	public void UpdateLotPosition()
	{
		if (!IsWorldLot)
		{
			UpdateCornersAndPosition();
			UpdateDisplayLevelInfo();
		}
		else
		{
			Rect terrainExtents = World.GetTerrainExtents();
			mCorners = new Corners(terrainExtents);
			SetPositionFromCorners();
		}
	}

	public float GetClosestCornerToPoint(Vector3 point, out Vector3 corner)
	{
		Vector3 cornerToLotCenter;
		return GetClosestCornerToPoint(point, out corner, out cornerToLotCenter);
	}

	public float GetClosestCornerToPoint(Vector3 point, out Vector3 corner, out Vector3 cornerToLotCenter)
	{
		float num = float.MaxValue;
		int corner2 = 0;
		for (int i = 0; i < 4; i++)
		{
			float num2 = (point - Corners[(Corner)i]).LengthSqr();
			if (num2 < num)
			{
				num = num2;
				corner2 = i;
			}
		}
		corner = Corners[(Corner)corner2];
		cornerToLotCenter = (mPosition - corner).Normalize();
		return num;
	}

	public Vector3 GetClosestPointOnLotBoundary(Vector3 point)
	{
		GetClosestCornerToPoint(point, out var corner, out var _);
		return corner;
	}

	public void GetClosestPointOnLotBoundary(Vector3 point, out Vector3 lotBoundaryPoint, out Vector3 lotEdgeNormal)
	{
		float num = float.MaxValue;
		Vector3 vector = Vector3.Zero;
		Vector3 vector2 = Vector3.Zero;
		for (int i = 0; i < 4; i++)
		{
			Vector3 vector3 = Corners[(Corner)i];
			Vector3 vector4 = Corners[(Corner)((i + 1) % 4)];
			Vector3 vector5 = MathUtils.ClosestPointOnLineSegment(vector3, vector4, point);
			float num2 = (point - vector5).LengthSqr();
			if (num2 < num)
			{
				num = num2;
				vector = vector5;
				Vector3 a = vector4 - vector3;
				vector2 = Vector3.CrossProduct(a, Vector3.UnitY);
				vector2.Normalize();
			}
		}
		lotBoundaryPoint = vector;
		lotEdgeNormal = vector2;
	}

	public float GetDistanceToLotBoundary(Vector3 point)
	{
		float num = float.MaxValue;
		for (int i = 0; i < 4; i++)
		{
			Vector3 p = Corners[(Corner)i];
			Vector3 p2 = Corners[(Corner)((i + 1) % 4)];
			Vector3 vector = MathUtils.ClosestPointOnLineSegment(p, p2, point);
			float num2 = (point - vector).LengthSqr();
			if (num2 < num)
			{
				num = num2;
			}
		}
		return (float)Math.Sqrt(num);
	}

	private void SetPositionFromCorners()
	{
		if (!float.IsInfinity(mCorners[0].x))
		{
			Vector3 vector = mCorners[0];
			for (int i = 1; i < 4; i++)
			{
				vector += mCorners[i];
			}
			mPosition.x = vector.x * 0.25f;
			mPosition.z = vector.z * 0.25f;
			mPosition.y = World.GetTerrainHeight(mPosition.x, mPosition.z);
			Vector3[] array = new Vector3[4];
			Vector3 vector2 = mCorners[Corner.Origin];
			Vector3 vector3 = mCorners[Corner.YAxis];
			Vector3 vector4 = mCorners[Corner.Extent];
			Vector3 vector5 = mCorners[Corner.XAxis];
			Vector3 vector6 = ((vector2 + vector3) * 0.5f + mPosition) * 0.5f;
			vector6.y = World.GetTerrainHeight(vector6.x, vector6.z);
			array[0] = vector6;
			vector6 = ((vector3 + vector4) * 0.5f + mPosition) * 0.5f;
			vector6.y = World.GetTerrainHeight(vector6.x, vector6.z);
			array[1] = vector6;
			vector6 = ((vector4 + vector5) * 0.5f + mPosition) * 0.5f;
			vector6.y = World.GetTerrainHeight(vector6.x, vector6.z);
			array[2] = vector6;
			vector6 = ((vector5 + vector2) * 0.5f + mPosition) * 0.5f;
			vector6.y = World.GetTerrainHeight(vector6.x, vector6.z);
			array[3] = vector6;
			mLotEntryRadius = (array[0] - array[1]).Length();
			Vector3 outPos = Vector3.Invalid;
			Quaternion outOrient = Quaternion.Identity;
			float[] array2 = new float[4]
			{
				float.MaxValue,
				float.MaxValue,
				float.MaxValue,
				float.MaxValue
			};
			for (int j = 0; j < 4; j++)
			{
				vector2 = array[j];
				if (World.FindPlaceOnRoad(null, vector2, 4u, ref outPos, ref outOrient))
				{
					array2[j] = (vector2 - outPos).LengthSqr();
				}
			}
			List<Vector3> list = new List<Vector3>();
			for (int k = 0; k < 4; k++)
			{
				float num = float.MaxValue;
				int num2 = 0;
				for (int l = 0; l < 4; l++)
				{
					if (array2[l] < num)
					{
						num = array2[l];
						num2 = l;
					}
				}
				if (num == float.MaxValue)
				{
					break;
				}
				array2[num2] = float.MaxValue;
				list.Add(array[num2]);
			}
			if (list.Count > 0)
			{
				mLotEntryPnts = list.ToArray();
				return;
			}
			mLotEntryPnts = new Vector3[1] { mPosition };
		}
		else
		{
			mLotEntryPnts = new Vector3[0];
			mPosition.x = float.PositiveInfinity;
			mPosition.y = float.PositiveInfinity;
			mPosition.z = float.PositiveInfinity;
		}
	}

	public Vector3 GetRandomPosition(bool insideValid, bool outsideValid)
	{
		return GetRandomPosition(insideValid, outsideValid, TerrainType.LotTerrain | TerrainType.LotFloor);
	}

	public Vector3 GetRandomPosition(bool insideValid, bool outsideValid, TerrainType validTypes, params sbyte[] validFloors)
	{
		return GetRandomPosition(insideValid, outsideValid, validTypes, mCorners, validFloors);
	}

	public Vector3 GetRandomPosition(bool insideValid, bool outsideValid, TerrainType validTypes, Vector3 startPosition, float squareSize, params sbyte[] validFloors)
	{
		Rect rect = default;
		float num = squareSize / 2f;
		rect.TopLeft = new Vector2(Math.Max(mCorners[0].x, startPosition.x - num), Math.Max(mCorners[0].z, startPosition.z - num));
		rect.BottomRight = new Vector2(Math.Min(mCorners[2].x, startPosition.x + num), Math.Min(mCorners[2].z, startPosition.z + num));
		return GetRandomPosition(insideValid, outsideValid, validTypes, new Corners(rect), validFloors);
	}

	public Vector3 GetRandomPosition(bool insideValid, bool outsideValid, TerrainType validTypes, Corners corners, params sbyte[] validFloors)
	{
		Vector3 vector = corners[1] - corners[0];
		Vector3 vector2 = corners[3] - corners[0];
		LotLocation location = LotLocation.Invalid;
		int num = 0;
		List<sbyte> list = null;
		if (validFloors != null && validFloors.Length > 0)
		{
			list = new List<sbyte>(validFloors);
		}
		else
		{
			if (sRandomLevels == null)
			{
				sRandomLevels = new List<sbyte>();
				for (sbyte b = 0; b < 5; b++)
				{
					sRandomLevels.Add(b);
				}
			}
			list = sRandomLevels;
		}
		RandomUtil.RandomizeListOfObjects(list);
		do
		{
			Vector3 vector3 = corners[0] + vector2 * RandomUtil.GetFloat(1f) + vector * RandomUtil.GetFloat(1f);
			ulong lotLocation = World.GetLotLocation(vector3, ref location);
			foreach (sbyte item in list)
			{
				location.mLevel = item;
				short roomId = World.GetRoomId(lotLocation, location, eRoomDefinition.LightBlocking);
				if (!IsValidRoom(insideValid, outsideValid, roomId))
				{
					continue;
				}
				TerrainType terrainType = World.GetTerrainType(vector3);
				if ((terrainType & validTypes) == 0)
				{
					continue;
				}
				if (insideValid != outsideValid)
				{
					Vector3 position = new Vector3(vector3);
					position.x += 0.5f;
					if (roomId != World.GetRoomId(position, eRoomDefinition.LightBlocking))
					{
						continue;
					}
					position.x--;
					if (roomId != World.GetRoomId(position, eRoomDefinition.LightBlocking))
					{
						continue;
					}
					position.x += 0.5f;
					position.z += 0.5f;
					if (roomId != World.GetRoomId(position, eRoomDefinition.LightBlocking))
					{
						continue;
					}
					position.z--;
					if (roomId != World.GetRoomId(position, eRoomDefinition.LightBlocking))
					{
						continue;
					}
				}
				if (location.mLevel != 0)
				{
					vector3.y = World.GetLevelHeight(vector3.x, vector3.z, location.mLevel);
				}
				return vector3;
			}
			num++;
		}
		while (num < 20);
		return Vector3.Invalid;
	}

	public Vector3 GetCenterPosition()
	{
		Vector3 result = new Vector3((mCorners[0].x + mCorners[2].x) / 2f, 0f, (mCorners[0].z + mCorners[2].z) / 2f);
		result.y = World.GetTerrainHeight(result.x, result.z);
		return result;
	}

	public Dictionary<Vector3, Vector3> GetRoutableIndoorPositions(Sim sim, uint minRoomSizeInTileQuadrants)
	{
		return GetRoutableIndoorPositions(sim, minRoomSizeInTileQuadrants, "FireTile", ProductVersion.BaseGame);
	}

	public Dictionary<Vector3, Vector3> GetRoutableIndoorPositions(Sim sim, uint minRoomSizeInTileQuadrants, string placementTestObjectMedatorName, ProductVersion placementTestObjectProductVersion)
	{
		Dictionary<Vector3, Vector3> dictionary = new Dictionary<Vector3, Vector3>();
		_ = Vector3.Invalid;
		if (sim != null)
		{
			LotDisplayLevelInfo lotDisplayLevelInfo = World.LotGetDisplayLevelInfo(LotId);
			IGameObject gameObject = GlobalFunctions.CreateObjectOutOfWorld(placementTestObjectMedatorName, placementTestObjectProductVersion, null, null);
			Route route = sim.CreateRoute();
			for (int i = lotDisplayLevelInfo.mMin; i <= lotDisplayLevelInfo.mMax; i++)
			{
				int[] insideRoomsAtLevel = World.GetInsideRoomsAtLevel(LotId, i, eRoomDefinition.PlacementBlocking);
				foreach (int num in insideRoomsAtLevel)
				{
					if ((HasVirtualResidentialSlots && IsRoomPublic(num)) || World.GetInformationAboutRoom(LotId, num).roomData.sizeInTileQuadrants <= minRoomSizeInTileQuadrants)
					{
						continue;
					}
					List<GameObject> objectsInRoom = GetObjectsInRoom<GameObject>(num);
					RandomUtil.RandomizeListOfObjects(objectsInRoom);
					bool flag = false;
					foreach (GameObject item in objectsInRoom)
					{
						Vector3[] firePositions = item.GetFirePositions();
						Vector3[] array = firePositions;
						foreach (Vector3 vector in array)
						{
							int roomId = World.GetRoomId(vector);
							if (roomId == num)
							{
								Vector3 position = vector;
								Vector3 forward = RandomUtil.GetRandomDirXZ();
								if (GlobalFunctions.FindGoodLocationInSameRoom(gameObject, ref position, ref forward, tempPlacement: false) && route.PlanToPointRadius(position, 0.5f).Succeeded() && !dictionary.ContainsKey(position))
								{
									dictionary.Add(position, forward);
									flag = true;
									break;
								}
							}
						}
						if (flag)
						{
							break;
						}
					}
				}
			}
			gameObject.Destroy();
		}
		return dictionary;
	}

	private bool IsValidRoom(bool insideValid, bool outsideValid, short roomId)
	{
		return roomId switch
		{
			-1 => false, 
			0 => outsideValid, 
			_ => insideValid, 
		};
	}

	private void UpdateCornersAndPosition()
	{
		LotCorners corners = World.LotGetCorners(mLotId);
		mCorners = new Corners(corners);
		mWorldToLotTransform = World.LotGetWorldToLotTransform(mLotId);
		SetPositionFromCorners();
	}

	public void AddObjectToLot(ref IGameObject scriptObject, ObjectGuid objectId)
	{
		if (scriptObject == null)
		{
			IScriptProxy proxy = Simulator.GetProxy(objectId);
			if (proxy != null)
			{
				scriptObject = proxy.Target as IGameObject;
				if (!Simulator.IsInitDone(objectId))
				{
					scriptObject = null;
				}
			}
		}
		if (scriptObject == null)
		{
			return;
		}
		if (scriptObject is Sim sim)
		{
			if (sim.IsPet)
			{
				mAnimals.Add(sim);
			}
			else if (!sim.SimDescription.IsBonehilda)
			{
				mSims.Add(sim);
			}
		}
		scriptObject.InternalOnSetLotCurrent(this);
	}

	public void RemoveObjectFromLot(ObjectGuid objectId, bool destructed)
	{
		IGameObject gameObject = objectId.ObjectFromId<IGameObject>();
		if (gameObject != null)
		{
			RemoveSimFromLot(gameObject as Sim);
			gameObject.InternalOnSetLotCurrent(null);
		}
	}

	public void RemoveSimFromLot(Sim sim)
	{
		if (sim != null)
		{
			mSims.Remove(sim);
			mAnimals.Remove(sim);
		}
	}

	public void UpdateSimDesires()
	{
		foreach (Sim sim in GetSims())
		{
			sim.Autonomy.UpdateMotivesWhenTuningsChange();
		}
	}

	public void MoveSelectableIntoRoommateLot(Household selectableHousehold)
	{
		if (mHousehold == null)
		{
			MoveIn(selectableHousehold, bOnLoad: false);
			Household.RoommateManager.StartAcceptingRoommates(8, selectableHousehold);
			return;
		}
		List<SimDescription> list = new List<SimDescription>();
		int num = 8 - selectableHousehold.NumActorMembersCountingPregnancy;
		while (num > 0 && mHousehold != null && mHousehold.SimDescriptions.Count > 0)
		{
			SimDescription randomObjectFromList = RandomUtil.GetRandomObjectFromList(mHousehold.SimDescriptions);
			mHousehold.Remove(randomObjectFromList);
			list.Add(randomObjectFromList);
			num--;
		}
		while (mHousehold != null && mHousehold.AllSimDescriptions.Count > 0)
		{
			SimDescription simDescription = mHousehold.AllSimDescriptions[0];
			mHousehold.Remove(simDescription);
			RoommateManager.PutRoommateInTowniePool(simDescription);
			if (simDescription.CreatedSim != null)
			{
				simDescription.CreatedSim.Destroy();
			}
		}
		if (mHousehold != null)
		{
			mHousehold.MoveOut();
		}
		MoveIn(selectableHousehold);
		Household.RoommateManager.StartAcceptingRoommates(8, mHousehold);
		foreach (SimDescription item in list)
		{
			Household.RoommateManager.AddRoommate(item, mHousehold);
		}
	}

	public void MoveIn(Household household)
	{
		MoveIn(household, bOnLoad: false);
	}

	public void MoveIn(Household household, bool bOnLoad)
	{
		if (IsWorldLot)
		{
			return;
		}
		if (mHousehold != null)
		{
			MoveOut(mHousehold);
		}
		mHousehold = household;
		if (mHousehold != null)
		{
			if (mHousehold == Household.ActiveHousehold)
			{
				OnBecameSelected();
			}
			mHousehold.SetLot(this);
			mHousehold.UpdateSharedInventories(this, bOnLoad);
			if (mHousehold.IsActive)
			{
				UpdatePlayerNeighbors();
			}
			Bill[] objects = GetObjects<Bill>();
			foreach (Bill bill in objects)
			{
				if (bill.OriginatingHousehold == null)
				{
					bill.OriginatingHousehold = mHousehold;
				}
			}
			if (!bOnLoad && GameUtils.IsInstalled(ProductVersion.EP5))
			{
				PetAdoption.OnHouseholdMoved(mHousehold);
			}
			foreach (Sim sim in mHousehold.Sims)
			{
				EventTracker.SendEvent(EventTypeId.kMovedIntoLot, sim);
			}
		}
		FindMailbox()?.MoveIn(household, isVirtual: false);
	}

	public void VirtualMoveIn(Household household)
	{
		if (!IsWorldLot)
		{
			if (mVirtualSlotHouseholds == null)
			{
				mVirtualSlotHouseholds = new List<Household>();
			}
			mVirtualSlotHouseholds.Add(household);
			household?.SetVirtualLot(this);
			FindMailbox()?.MoveIn(household, isVirtual: true);
		}
	}

	public void VirtualMoveIn(List<Household> households)
	{
		if (IsWorldLot)
		{
			return;
		}
		if (mVirtualSlotHouseholds == null)
		{
			mVirtualSlotHouseholds = new List<Household>();
		}
		Mailbox mailbox = FindMailbox();
		foreach (Household household in households)
		{
			mVirtualSlotHouseholds.Add(household);
			household?.SetVirtualLot(this);
			mailbox?.MoveIn(household, isVirtual: false);
		}
	}

	public void VirtualMoveIn(SimDescription simDesc)
	{
		if (!IsWorldLot)
		{
			if (mVirtualSlotSims == null)
			{
				mVirtualSlotSims = new List<SimDescription>();
			}
			mVirtualSlotSims.Add(simDesc);
			simDesc?.SetVirtualLot(this);
		}
	}

	public void VirtualMoveIn(List<SimDescription> simDescs)
	{
		if (IsWorldLot)
		{
			return;
		}
		if (mVirtualSlotSims == null)
		{
			mVirtualSlotSims = new List<SimDescription>();
		}
		foreach (SimDescription simDesc in simDescs)
		{
			mVirtualSlotSims.Add(simDesc);
			simDesc?.SetVirtualLot(this);
		}
	}

	public bool CheckIfLotNeedsBabysitter()
	{
		if (Household == null)
		{
			return false;
		}
		int num = 0;
		int num2 = 0;
		foreach (Sim sim in Household.Sims)
		{
			if (sim.IsAtHome)
			{
				if (sim.SimDescription.ChildOrBelow)
				{
					num++;
				}
				else
				{
					num2++;
				}
			}
		}
		if (num > 0 && num2 == 0)
		{
			Babysitter instance = Babysitter.Instance;
			if (instance != null)
			{
				instance.MakeServiceRequest(this, active: true, ObjectGuid.InvalidObjectGuid, bImmediate: true);
				return true;
			}
		}
		return false;
	}

	public Household MoveOut(Household household)
	{
		Household household2 = null;
		if (household == mHousehold)
		{
			if (household == Household.ActiveHousehold)
			{
				OnBecameUnselected();
			}
			FindMailbox()?.MoveOut(mHousehold);
			Party.CancelAllHouseParties(this);
			TryTurnOffHolidayHouseLights();
			household2 = mHousehold;
			household2.SetLot(null);
			household2.UpdateSharedInventories(this, bOnLoad: false);
			mHousehold = null;
			Service.OnMoveOut(this);
		}
		UpdatePlayerNeighbors();
		return household2;
	}

	public void VirtualMoveOut(Household household)
	{
		if (mVirtualSlotHouseholds != null && mVirtualSlotHouseholds.Contains(household))
		{
			household.SetVirtualLot(null);
			mVirtualSlotHouseholds.Remove(household);
			ClearNPCDoor(household);
			FindMailbox()?.MoveOut(household);
			Service.OnMoveOut(this);
		}
	}

	public void VirtualMoveOut(List<Household> households)
	{
		List<Household> list = new List<Household>(households);
		Mailbox mailbox = FindMailbox();
		foreach (Household item in list)
		{
			if (mVirtualSlotHouseholds != null && mVirtualSlotHouseholds.Contains(item))
			{
				item.SetVirtualLot(null);
				mVirtualSlotHouseholds.Remove(item);
				ClearNPCDoor(item);
				mailbox?.MoveOut(item);
				Service.OnMoveOut(this);
			}
		}
	}

	public void VirtualMoveOut(SimDescription simDesc)
	{
		if (mVirtualSlotSims != null && mVirtualSlotSims.Contains(simDesc))
		{
			simDesc.SetVirtualLot(null);
			mVirtualSlotSims.Remove(simDesc);
			ClearNPCDoor(simDesc);
			Service.OnMoveOut(this);
		}
	}

	public void VirtualMoveOut(List<SimDescription> simDescs)
	{
		List<SimDescription> list = new List<SimDescription>(simDescs);
		foreach (SimDescription item in list)
		{
			if (mVirtualSlotSims != null && mVirtualSlotSims.Contains(item))
			{
				item.SetVirtualLot(null);
				mVirtualSlotSims.Remove(item);
				ClearNPCDoor(item);
				Service.OnMoveOut(this);
			}
		}
	}

	public bool IsCheckedInResort(Sim sim)
	{
		ResortManager resortManager = ResortManager;
		if (resortManager != null && !resortManager.Closed)
		{
			if (!resortManager.IsCheckedIn(sim))
			{
				if (sim.IsSelectable)
				{
					return sim.Household.RealEstateManager.FindVenueProperty(this) != null;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	public bool IsStayInResortVIP(Sim sim)
	{
		if (!IsCheckedInResort(sim))
		{
			return false;
		}
		if (ResortManager.GetAssignedVIPGroupId(sim) == 0)
		{
			return false;
		}
		return true;
	}

	public void OnBecameUnselected()
	{
		BuildableShell[] buildableShells = BuildableShells;
		foreach (BuildableShell buildableShell in buildableShells)
		{
			buildableShell.OnLotBecameUnselected();
		}
	}

	public void OnBecameSelected()
	{
		BuildableShell[] buildableShells = BuildableShells;
		foreach (BuildableShell buildableShell in buildableShells)
		{
			buildableShell.OnLotBecameSelected();
		}
	}

	public void AddZombieDanceStereo()
	{
		IZombieDanceTarget zombieDanceTarget = null;
		if (!(GlobalFunctions.CreateObjectOutOfWorld("StereoCheapContemporary", ProductVersion.BaseGame) is IZombieDanceTarget zombieDanceTarget2))
		{
			return;
		}
		RandomObjectPlacementParams ropParams = new RandomObjectPlacementParams(insideValid: false, outsideValid: true);
		ropParams.FglParams.BooleanConstraints = FindGoodLocationBooleans.PreferEmptyTiles | FindGoodLocationBooleans.Routable;
		ropParams.ValidTypes = TerrainType.LotTerrain;
		if (GlobalFunctions.PlaceObjectOnLot(zombieDanceTarget2, this, ropParams))
		{
			zombieDanceTarget2.AddToWorld();
			zombieDanceTarget2.SwitchMusic(FavoriteMusicType.DarkWave, null);
			if (ZombieDanceTimeOut.Instance() != null)
			{
				zombieDanceTarget2.StartZombieDance();
				ZombieDanceTimeOut.Instance().SetStereoOnTheLot(LotId, zombieDanceTarget2.ObjectId);
			}
		}
		else
		{
			zombieDanceTarget2.RemoveFromWorld();
		}
	}

	public void SetHighlightColor(float red, float green, float blue)
	{
		World.LotSetHighlightColor(mLotId, red, green, blue);
	}

	public void SetHolidayHouseLightsColor(bool bEnable, bool bMultiColored, ushort lightsType, float red, float green, float blue)
	{
		World.LotSetHolidayHouseLights(mLotId, bEnable, bMultiColored, lightsType, red, green, blue);
	}

	public void TryTurnOffHolidayHouseLights()
	{
		if (AreHolidayHouseLightsEnabled)
		{
			SetHolidayHouseLightsColor(bEnable: false, bMultiColored: false, 0, 0f, 0f, 0f);
		}
		HolidayHouseLights.ClearCustomLightColorsForLot(LotId);
	}

	public void GetLotMetrics(ref LotMetrics metrics)
	{
		if (mLotMetrics.Dirty)
		{
			mLotMetrics.BedCount = 0;
			mLotMetrics.HasBotBed = false;
			IBed[] objects = GetObjects<IBed>();
			foreach (IBed bed in objects)
			{
				if (bed is IBotBed)
				{
					mLotMetrics.HasBotBed = true;
				}
				mLotMetrics.BedCount += bed.NumberOfSpots();
			}
			mLotMetrics.FridgeCount = (int)CountObjects<IProducesFood>();
			mLotMetrics.Dirty = false;
		}
		metrics.BedCount = mLotMetrics.BedCount;
		metrics.HasBotBed = mLotMetrics.HasBotBed;
		metrics.FridgeCount = mLotMetrics.FridgeCount;
	}

	public bool CanSupportPopulation(int numSims)
	{
		return CanSupportPopulation(numSims, requireBotBed: false);
	}

	public bool CanSupportPopulation(int numSims, bool requireBotBed)
	{
		LotMetrics metrics = default;
		GetLotMetrics(ref metrics);
		if (metrics.FridgeCount > 0 && metrics.BedCount >= numSims && (!requireBotBed || metrics.HasBotBed))
		{
			return true;
		}
		return false;
	}

	public bool CanVisitCelebrityLot(Sim sim)
	{
		IElectronicGate[] objects = GetObjects<IElectronicGate>();
		if (objects.Length == 0)
		{
			return false;
		}
		float minVisitRelationship = objects[0].MinVisitRelationship;
		SimDescription simDescription = sim.SimDescription;
		bool flag = true;
		Occupation occupation = sim.Occupation;
		if (occupation != null && occupation.HasJobAtLot(this) && occupation.IsWorkHour(SimClock.CurrentTime()))
		{
			flag = false;
		}
		foreach (Sim allActor in Household.AllActors)
		{
			SimDescription simDescription2 = allActor.SimDescription;
			if (allActor.IsAtHome && !simDescription2.ChildOrBelow)
			{
				if (!flag)
				{
					return true;
				}
				Relationship relationship = allActor.GetRelationship(simDescription, bCreateIfNotPresent: false);
				if (relationship != null && relationship.LTR.Liking > minVisitRelationship)
				{
					return true;
				}
			}
		}
		return false;
	}

	public void MakeLotMetricsDirty()
	{
		mLotMetrics.Dirty = true;
	}

	public static void EnsureAllLotObjects()
	{
		foreach (Lot allLot in LotManager.AllLots)
		{
			if (!allLot.IsWorldLot)
			{
				allLot.EnsureLotObjects();
			}
		}
	}

	private bool IsNotPostBox(IGameObject obj)
	{
		return !(obj is IPostBox);
	}

	public void EnsureLotObjects()
	{
		EnsureLotObjects(bRecheckPlacement: false, duringLotImport: false);
	}

	public void EnsureLotObjects(bool bRecheckPlacement)
	{
		EnsureLotObjects(bRecheckPlacement, duringLotImport: false);
	}

	public void EnsureLotObjects(bool bRecheckPlacement, bool duringLotImport)
	{
		uint desiredCount = 0u;
		uint desiredCount2;
		uint num;
		uint desiredCount3;
		switch (LotType)
		{
		default:
			return;
		case LotType.Commercial:
			desiredCount2 = 0u;
			num = 0u;
			desiredCount3 = 0u;
			switch (CommercialLotSubType)
			{
			case CommercialLotSubType.kEP1_BaseCamp:
			case CommercialLotSubType.kEP9_Dormitory:
			case CommercialLotSubType.kEP9_Fraternity:
			case CommercialLotSubType.kEP9_Sorority:
				desiredCount2 = 0u;
				num = 1u;
				desiredCount3 = 1u;
				break;
			case CommercialLotSubType.kEP11_BaseCampFuture:
				desiredCount2 = 1u;
				num = 1u;
				desiredCount3 = 0u;
				break;
			case CommercialLotSubType.kEP10_Resort:
				desiredCount2 = 0u;
				desiredCount3 = 0u;
				num = 1u;
				desiredCount = uint.MaxValue;
				break;
			}
			break;
		case LotType.Residential:
			desiredCount2 = 1u;
			num = 1u;
			desiredCount3 = 0u;
			break;
		case LotType.Tutorial:
			return;
		}
		IGameObject gameObject = null;
		string instanceName = "MailboxColonial";
		ProductVersion version = ProductVersion.BaseGame;
		string instanceName2 = "TrashcanOutdoor";
		string instanceName3 = (IsDormitoryLot ? "jobBoardDorms" : "PostBoxJobBoard");
		uint desiredCount4 = 0u;
		uint desiredCount5 = 0u;
		bool isHouseboatLot = false;
		if (IsHouseboatLot() && GameUtils.IsInstalled(ProductVersion.EP10))
		{
			isHouseboatLot = true;
			desiredCount4 = 1u;
			instanceName = "MailboxHouseboat";
			version = ProductVersion.EP10;
			desiredCount5 = num;
			num = 0u;
		}
		else if (GameUtils.IsFutureWorld())
		{
			instanceName = "MailboxFuture";
			instanceName2 = "trashcanOutdoorFuture";
		}
		gameObject = EnsureHouseboatJigOnLot(isHouseboatLot);
		gameObject = EnsureLotObjects(typeof(IMailbox), desiredCount2, instanceName, gameObject, IsNotPostBox, bRecheckPlacement, version, duringLotPlacement: false);
		gameObject = EnsureLotObjects(typeof(IResidentialTrashCan), num, instanceName2, gameObject, null, bRecheckPlacement, duringBlotPlacement: false);
		gameObject = EnsureLotObjects(typeof(IResidentialHouseboatTrashCan), desiredCount5, "TrashcanIndoorModernHouseboat", gameObject, null, bRecheckPlacement, ProductVersion.EP10, duringLotPlacement: false);
		gameObject = EnsureLotObjects(typeof(IHelm), desiredCount4, "Helm", gameObject, null, bRecheckPlacement, ProductVersion.EP10, duringLotPlacement: false);
		gameObject = EnsureLotObjects(typeof(IPostBox), desiredCount3, instanceName3, gameObject, null, bRecheckPlacement, duringBlotPlacement: false);
		gameObject = EnsureLotObjects(typeof(IResortFrontDesk), desiredCount, "FrontDesk", gameObject, null, bRecheckPlacement, ProductVersion.EP10, duringLotImport);
		if (LotType == LotType.Commercial && CommercialLotSubType == CommercialLotSubType.kEP8_Festival)
		{
			gameObject = EnsureLotObjects(typeof(SeasonalLotMarker), 1u, "SeasonalLotMarker", gameObject, null, bRecheckPlacement, duringBlotPlacement: false);
		}
	}

	private IGameObject EnsureLotObjects(Type type, uint desiredCount, string instanceName, IGameObject lastPlacedObject, QueriesTestFn testFn, bool bRecheckPlacement, bool duringBlotPlacement)
	{
		return EnsureLotObjects(type, desiredCount, instanceName, lastPlacedObject, testFn, bRecheckPlacement, ProductVersion.BaseGame, duringBlotPlacement);
	}

	private IGameObject EnsureLotObjects(Type type, uint desiredCount, string instanceName, IGameObject lastPlacedObject, QueriesTestFn testFn, bool bRecheckPlacement, ProductVersion version, bool duringLotPlacement)
	{
		uint num = CountObjects(type, testFn);
		if (bRecheckPlacement && num != 0 && (desiredCount != 0 || duringLotPlacement))
		{
			List<IGameObject> objects = GetObjects(type, testFn);
			foreach (IGameObject item in objects)
			{
				Vector3 position = item.Position;
				if (!World.TestObjectPlacement(item.ObjectId, TestObjectPlacementBooleans.None, position))
				{
					Vector3 outPos = Vector3.Invalid;
					Quaternion outOrient = Quaternion.Identity;
					if (!World.FindGoodLocationForSpecialLotObject(item.ObjectId.Value, ObjectGuid.InvalidObjectGuid.Value, LotId, ref outPos, ref outOrient))
					{
						item.Destroy();
						num--;
					}
					else
					{
						item.SetPosition(outPos);
						item.SetRotation(Quaternion.GetAngle(outOrient));
					}
				}
			}
		}
		if (num > desiredCount && !duringLotPlacement)
		{
			List<IGameObject> objects2 = GetObjects(type, testFn);
			num -= desiredCount;
			foreach (IGameObject item2 in objects2)
			{
				if (num != 0)
				{
					item2.Destroy();
					num--;
					continue;
				}
				break;
			}
		}
		else if (desiredCount == uint.MaxValue)
		{
			desiredCount = 1u;
		}
		if (num < desiredCount && !duringLotPlacement)
		{
			for (; num < desiredCount; num++)
			{
				IGameObject gameObject = GlobalFunctions.CreateObjectOutOfWorld(instanceName, version);
				ObjectGuid objectGuid = ObjectGuid.InvalidObjectGuid;
				if (lastPlacedObject != null)
				{
					objectGuid = lastPlacedObject.ObjectId;
				}
				Vector3 outPos2 = Vector3.Invalid;
				Quaternion outOrient2 = Quaternion.Identity;
				if (!World.FindGoodLocationForSpecialLotObject(gameObject.ObjectId.Value, objectGuid.Value, LotId, ref outPos2, ref outOrient2))
				{
					gameObject.Destroy();
					break;
				}
				gameObject.SetPosition(outPos2);
				gameObject.SetRotation(Quaternion.GetAngle(outOrient2));
				gameObject.AddToWorld();
				lastPlacedObject = gameObject;
			}
		}
		return lastPlacedObject;
	}

	public void Bulldoze(bool bAllowDestruction, bool bRestartLotRenderer)
	{
		Bulldoze(bAllowDestruction, bRestartLotRenderer, bForceIncludeSpawners: false);
	}

	public void Bulldoze(bool bAllowDestruction, bool bRestartLotRenderer, bool bForceIncludeSpawners)
	{
		Bulldoze(bAllowDestruction, bRestartLotRenderer, bForceIncludeSpawners, bAllowEnsureObjects: true);
	}

	public void Bulldoze(bool bAllowDestruction, bool bRestartLotRenderer, bool bForceIncludeSpawners, bool bAllowEnsureObjects)
	{
		SeasonalLotMarker[] objects = GetObjects<SeasonalLotMarker>();
		SeasonalLotMarker[] array = objects;
		foreach (SeasonalLotMarker seasonalLotMarker in array)
		{
			seasonalLotMarker.Destroy();
		}
		List<SpawnerBase> list = null;
		Vector3[] array2 = null;
		if (!bForceIncludeSpawners)
		{
			list = GetObjects<SpawnerBase>(ShouldKeepSpawnerAfterBulldoze);
			array2 = new Vector3[list.Count];
			for (int j = 0; j < list.Count; j++)
			{
				ref Vector3 reference = ref array2[j];
				reference = list[j].Position;
				list[j].SetPosition(Vector3.OutOfWorld);
			}
		}
		RealEstateManager.OnLotBulldozed(this);
		bool flag = bAllowDestruction && World.LotIsEmpty(LotId);
		World.BulldozeLot(LotId, bAllowDestruction, bRestartLotRenderer);
		if (list != null)
		{
			for (int k = 0; k < list.Count; k++)
			{
				list[k].SetPosition(array2[k]);
			}
		}
		if (mSavedData.mOpportunityHelper != null)
		{
			mSavedData.mOpportunityHelper.CancelOpportunity();
		}
		if (bAllowDestruction)
		{
			if (mVirtualSlotHouseholds != null && mVirtualSlotHouseholds.Count > 0)
			{
				VirtualMoveOut(mVirtualSlotHouseholds);
			}
			if (mVirtualSlotSims != null && mVirtualSlotSims.Count > 0)
			{
				VirtualMoveOut(mVirtualSlotSims);
			}
		}
		mImportedDoorList = null;
		mImportedResidentList = null;
		mImportedDoorIsHouseholdList = null;
		if (IsCommunityLot)
		{
			CommercialLotSubType = CommercialLotSubType.kMisc_NoVisitors;
		}
		if (flag)
		{
			if (IsHouseboatLot())
			{
				GetHouseboat()?.Destroy();
			}
			MetaAutonomyManager.RemoveHotSpotsOrDeadZoneIfNecessary(this);
			return;
		}
		Occupation.OnBulldozeLot(this);
		if (bAllowEnsureObjects)
		{
			EnsureLotObjects();
		}
		Name = "";
		Description = "";
	}

	public void Bulldoze()
	{
		Bulldoze(bAllowDestruction: false, bRestartLotRenderer: true);
	}

	private bool ShouldKeepSpawnerAfterBulldoze(SpawnerBase spawner)
	{
		if (spawner.StaysAfterBulldoze)
		{
			return spawner.Level >= 0;
		}
		return false;
	}

	private bool IsRoomConnectedToWorldDirectlyOrByOutdoorOnlyDoors(int placementRoomId)
	{
		Stack<int> stack = new Stack<int>();
		List<int> list = new List<int>();
		stack.Push(placementRoomId);
		list.Add(placementRoomId);
		while (stack.Count > 0)
		{
			int roomId = stack.Pop();
			List<Door> objectsInRoom = GetObjectsInRoom<Door>(roomId);
			foreach (Door item in objectsInRoom)
			{
				int adjoiningRoom = item.GetAdjoiningRoom(roomId, eRoomDefinition.PlacementBlocking);
				if (adjoiningRoom == 0)
				{
					return true;
				}
				if (!list.Contains(adjoiningRoom))
				{
					int[] roomConnections = item.GetRoomConnections(eRoomDefinition.LightBlocking);
					bool flag = true;
					int num = 0;
					while (flag && num < roomConnections.Length)
					{
						flag = flag && roomConnections[num] == 0;
						num++;
					}
					if (flag)
					{
						stack.Push(adjoiningRoom);
						list.Add(adjoiningRoom);
					}
				}
			}
		}
		return false;
	}

	public int GetRoomConnectedToOutside(Door door)
	{
		if (door != null)
		{
			int[] roomConnections = door.GetRoomConnections(eRoomDefinition.PlacementBlocking);
			int[] roomConnections2 = door.GetRoomConnections(eRoomDefinition.LightBlocking);
			if (roomConnections.Length >= 2 && roomConnections2.Length >= 2)
			{
				if (roomConnections[0] == 0)
				{
					return roomConnections[1];
				}
				if (roomConnections[1] == 0)
				{
					return roomConnections[0];
				}
				if (roomConnections2[0] == 0 && IsRoomConnectedToWorldDirectlyOrByOutdoorOnlyDoors(roomConnections[0]))
				{
					return roomConnections[1];
				}
				if (roomConnections2[1] == 0 && IsRoomConnectedToWorldDirectlyOrByOutdoorOnlyDoors(roomConnections[1]))
				{
					return roomConnections[0];
				}
			}
		}
		return 36863;
	}

	public float ValidateRoomForFrontDoor(int roomId, int level)
	{
		if (roomId == 36863 || (roomId == 0 && Queries.CountObjects<IElectronicGate>(this, roomId) == 0))
		{
			return float.MaxValue;
		}
		float num = kFrontRoomInitialRoomDesiredWeight + kFrontRoomTotalWeight + kFrontRoomConnectedWeight;
		if (num == 0f)
		{
			return 0f;
		}
		Dictionary<int, uint> dictionary = new Dictionary<int, uint>();
		Stack<int> stack = new Stack<int>();
		stack.Push(roomId);
		uint num2 = 0u;
		uint num3 = 0u;
		int num4 = 0;
		while (num2 < kFrontRoomTotalQuadrantCount && stack.Count > 0)
		{
			int num5 = stack.Pop();
			uint sizeInTileQuadrants = World.GetInformationAboutRoom(mLotId, num5).roomData.sizeInTileQuadrants;
			num2 += sizeInTileQuadrants;
			if (num4 == 0)
			{
				num3 = sizeInTileQuadrants;
			}
			dictionary[num5] = sizeInTileQuadrants;
			int[] connectedRooms = World.GetConnectedRooms(mLotId, num5, level);
			int i = 0;
			for (int num6 = connectedRooms.Length; i < num6; i++)
			{
				int num7 = connectedRooms[i];
				if (num7 != 36863 && num7 != 0 && !dictionary.ContainsKey(num7))
				{
					num4++;
					stack.Push(num7);
				}
			}
		}
		if (num2 < kFrontRoomMinTotalQuadrantCount || num4 < kFrontRoomMinConnectedRoomCount)
		{
			return float.MaxValue;
		}
		if (Queries.CountObjects<IToiletOrUrinal>(this, roomId) != 0 || Queries.CountObjects<IBathtub>(this, roomId) != 0 || Queries.CountObjects<IShower>(this, roomId) != 0)
		{
			return float.MaxValue;
		}
		float num8 = ((kFrontRoomInitialRoomDesiredQuadrantCount != 0f) ? Math.Min((float)num3 / kFrontRoomInitialRoomDesiredQuadrantCount, 1f) : 0f);
		num8 *= kFrontRoomInitialRoomDesiredWeight;
		float num9 = ((kFrontRoomTotalQuadrantCount != 0) ? Math.Min((float)num2 / (float)kFrontRoomTotalQuadrantCount, 1f) : 0f);
		num9 *= kFrontRoomTotalWeight;
		float num10 = ((kFrontRoomDesiredConnectedRoomCount != 0f) ? Math.Min((float)num4 / kFrontRoomDesiredConnectedRoomCount, 1f) : 0f);
		num10 *= kFrontRoomConnectedWeight;
		float num11 = (num8 + num9 + num10) / num;
		return 0f - kFrontRoomSuitabilityWeight + (1f - num11) * (2f * kFrontRoomSuitabilityWeight);
	}

	public bool SetFrontDoor(Door door, eFrontDoorType frontDoorType, bool validate)
	{
		switch (frontDoorType)
		{
		case eFrontDoorType.kFrontDoorTypeOverride:
			FrontDoorOverrideValidated = false;
			break;
		case eFrontDoorType.kFrontDoorTypeCalculated:
			FrontDoorCalculatedValidated = false;
			break;
		default:
			return false;
		}
		if (door != null)
		{
			if (validate)
			{
				int roomConnectedToOutside = GetRoomConnectedToOutside(door);
				if (ValidateRoomForFrontDoor(roomConnectedToOutside, door.Level) == float.MaxValue)
				{
					return false;
				}
				World.SetLotFrontDoor(LotId, door.ObjectId, frontDoorType);
				switch (frontDoorType)
				{
				case eFrontDoorType.kFrontDoorTypeOverride:
					FrontDoorOverrideValidated = true;
					break;
				case eFrontDoorType.kFrontDoorTypeCalculated:
					FrontDoorCalculatedValidated = true;
					break;
				}
			}
			else
			{
				World.SetLotFrontDoor(LotId, door.ObjectId, frontDoorType);
			}
		}
		else
		{
			World.SetLotFrontDoor(LotId, ObjectGuid.InvalidObjectGuid, frontDoorType);
		}
		UpdateStreetParking();
		return true;
	}

	public void SetEntranceByTargetPoint(Vector3 targetPt)
	{
		World.LotSetEntranceByTargetPoint(LotId, bEnable: true, targetPt);
		UpdateStreetParking();
	}

	public void ClearEntranceByTargetPoint()
	{
		World.LotSetEntranceByTargetPoint(LotId, bEnable: false, new Vector3(0f, 0f, 0f));
		UpdateStreetParking();
	}

	public bool IsEntranceFromTargetPoint()
	{
		return World.LotIsEntranceFromTargetPoint(LotId);
	}

	public Vector3 GetEntraceTargetPoint()
	{
		return World.LotGetEntraceTargetPoint(LotId);
	}

	private Door GetFallbackShellDoor()
	{
		BuildableShell[] buildableShells = BuildableShells;
		foreach (BuildableShell buildableShell in buildableShells)
		{
			if (buildableShell.MainEntranceDoor is Door result)
			{
				return result;
			}
		}
		return null;
	}

	public Door GetFrontDoor(eFrontDoorType frontDoorType)
	{
		Dictionary<int, float> dictionary = null;
		ObjectGuid invalidObjectGuid = ObjectGuid.InvalidObjectGuid;
		eFrontDoorType eFrontDoorType2 = eFrontDoorType.kFrontDoorTypeCalculated;
		switch (frontDoorType)
		{
		case eFrontDoorType.kFrontDoorTypeOverride:
			invalidObjectGuid = World.GetLotFrontDoor(LotId, frontDoorType);
			eFrontDoorType2 = frontDoorType;
			break;
		case eFrontDoorType.kFrontDoorTypeCalculated:
			invalidObjectGuid = World.GetLotFrontDoor(LotId, frontDoorType);
			eFrontDoorType2 = frontDoorType;
			break;
		default:
			invalidObjectGuid = World.GetLotFrontDoor(LotId, eFrontDoorType.kFrontDoorTypeOverride);
			eFrontDoorType2 = eFrontDoorType.kFrontDoorTypeOverride;
			if (invalidObjectGuid == ObjectGuid.InvalidObjectGuid)
			{
				invalidObjectGuid = World.GetLotFrontDoor(LotId, eFrontDoorType.kFrontDoorTypeCalculated);
				eFrontDoorType2 = eFrontDoorType.kFrontDoorTypeCalculated;
			}
			break;
		}
		if (invalidObjectGuid != ObjectGuid.InvalidObjectGuid)
		{
			if (GameObject.GetObject(invalidObjectGuid) is Door door)
			{
				if ((eFrontDoorType2 == eFrontDoorType.kFrontDoorTypeOverride && FrontDoorOverrideValidated) || (eFrontDoorType2 == eFrontDoorType.kFrontDoorTypeCalculated && FrontDoorCalculatedValidated))
				{
					return door;
				}
				int num = 36863;
				if (door.LotCurrent != null)
				{
					num = door.LotCurrent.GetRoomConnectedToOutside(door);
				}
				if (ValidateRoomForFrontDoor(num, door.Level) != float.MaxValue)
				{
					if (eFrontDoorType2 == eFrontDoorType.kFrontDoorTypeOverride)
					{
						FrontDoorOverrideValidated = true;
					}
					else
					{
						FrontDoorCalculatedValidated = true;
					}
					return door;
				}
				dictionary = new Dictionary<int, float>();
				dictionary[num] = 0f;
			}
			else
			{
				if (eFrontDoorType2 == eFrontDoorType.kFrontDoorTypeOverride)
				{
					SetFrontDoor(null, eFrontDoorType.kFrontDoorTypeOverride, validate: false);
					if (frontDoorType == eFrontDoorType.kFrontDoorTypeDefault)
					{
						return GetFrontDoor(eFrontDoorType.kFrontDoorTypeCalculated);
					}
					return GetFallbackShellDoor();
				}
				FrontDoorCalculatedValidated = false;
			}
		}
		if (eFrontDoorType2 == eFrontDoorType.kFrontDoorTypeOverride)
		{
			FrontDoorOverrideValidated = true;
			return null;
		}
		if (FrontDoorCalculatedValidated)
		{
			return null;
		}
		if (dictionary == null)
		{
			dictionary = new Dictionary<int, float>();
		}
		Door door2 = null;
		Mailbox mailboxOnLot = Mailbox.GetMailboxOnLot(this);
		float num2 = float.MaxValue;
		Door[] objects = GetObjects<Door>();
		foreach (Door door3 in objects)
		{
			if (door3 is IAmNotAFrontDoor || door3.ObjectId == invalidObjectGuid)
			{
				continue;
			}
			int num3 = 36863;
			if (door3.LotCurrent != null)
			{
				num3 = door3.LotCurrent.GetRoomConnectedToOutside(door3);
			}
			if (num3 == 36863)
			{
				continue;
			}
			if (!dictionary.TryGetValue(num3, out var value))
			{
				value = (dictionary[num3] = ValidateRoomForFrontDoor(num3, door3.Level));
			}
			if (value == float.MaxValue)
			{
				continue;
			}
			float num5 = float.MaxValue;
			num5 = ((mailboxOnLot == null) ? 0f : door3.GetDistanceToObject(mailboxOnLot));
			num5 += num5 * value;
			num5 += (float)door3.Level * kWeightForConsideringFrontDoorOnHigherFloors;
			if (door3 is IElectronicGate)
			{
				IElectronicGate electronicGate = door3 as IElectronicGate;
				if (electronicGate.IsOpen)
				{
					continue;
				}
				num5 *= kWeightForConsideringElectronicGates;
			}
			if (num5 <= num2)
			{
				door2 = door3;
				num2 = num5;
			}
		}
		if (door2 == null)
		{
			door2 = GetFallbackShellDoor();
		}
		if (door2 != null)
		{
			SetFrontDoor(door2, eFrontDoorType.kFrontDoorTypeCalculated, validate: false);
			FrontDoorCalculatedValidated = true;
		}
		return door2;
	}

	public bool ShouldUseFrontDoor()
	{
		string[] array = null;
		array = GameUtils.GetCurrentWorld() switch
		{
			WorldName.Egypt => kLotNamesDontRouteToFrontDoorEgypt, 
			WorldName.China => kLotNamesDontRouteToFrontDoorChina, 
			WorldName.France => kLotNamesDontRouteToFrontDoorFrance, 
			_ => null, 
		};
		if (array != null)
		{
			string lotNameKey = World.GetLotNameKey(LotId);
			for (int i = 0; i < array.Length; i++)
			{
				if (lotNameKey == array[i])
				{
					return false;
				}
			}
		}
		return true;
	}

	public Door FindFrontDoor()
	{
		if (!ShouldUseFrontDoor())
		{
			return null;
		}
		return GetFrontDoor(eFrontDoorType.kFrontDoorTypeDefault);
	}

	public Door FindOutsideDoor(Vector3 position)
	{
		Door result = null;
		float num = float.MaxValue;
		Door[] objects = GetObjects<Door>();
		foreach (Door door in objects)
		{
			int adjoiningRoom = door.GetAdjoiningRoom(0, eRoomDefinition.LightBlocking);
			if (adjoiningRoom != 36863)
			{
				float num2 = float.MaxValue;
				num2 = new Vector3(door.Position.x - position.x, door.Position.y - position.y, door.Position.z - position.z).LengthSqr();
				if (num2 <= num)
				{
					result = door;
					num = num2;
				}
			}
		}
		return result;
	}

	public PostBoxJobBoard FindPostBox()
	{
		if (CommercialLotSubType == CommercialLotSubType.kEP1_BaseCamp)
		{
			PostBoxJobBoard[] objects = GetObjects<PostBoxJobBoard>();
			if (objects.Length >= 1)
			{
				return objects[0];
			}
		}
		return null;
	}

	public Mailbox FindMailbox()
	{
		return Mailbox.GetMailboxOnLot(this);
	}

	public Callbox FindCallbox()
	{
		Callbox[] objects = GetObjects<Callbox>();
		if (objects.Length >= 1)
		{
			return objects[0];
		}
		return null;
	}

	public List<Sim> GetRomanticInterestsOnLot(Sim actor, bool tryForBaby)
	{
		List<Sim> list = new List<Sim>();
		foreach (Sim mSim in mSims)
		{
			if (CanWoohoo(actor, mSim, tryForBaby))
			{
				list.Add(mSim);
			}
		}
		return list;
	}

	public bool IsRomanticInterestOnLot(Sim actor, bool tryForBaby)
	{
		foreach (Sim mSim in mSims)
		{
			if (CanWoohoo(actor, mSim, tryForBaby))
			{
				return true;
			}
		}
		return false;
	}

	private bool CanWoohoo(Sim actor, Sim target, bool tryForBaby)
	{
		GreyedOutTooltipCallback greyedOutTooltipCallback = null;
		if (!target.SimDescription.IsZombie && actor.CanGetRomantic(target, tryingToWooHoo: true) && (!tryForBaby || Pregnancy.CanTryForBaby(actor, target, ref greyedOutTooltipCallback)))
		{
			return true;
		}
		return false;
	}

	public Vector3 EntryPoint()
	{
		Vector3 vector = Vector3.Invalid;
		Door door = FindFrontDoor();
		if (door != null && door.GetSideOfDoorInRoom(0, out var side))
		{
			List<Slot> routingSlotsOnSide = door.GetRoutingSlotsOnSide(side);
			if (routingSlotsOnSide.Count > 0)
			{
				vector = door.GetPositionOfSlot(routingSlotsOnSide[0]);
			}
		}
		if (vector == Vector3.Invalid)
		{
			Mailbox mailbox = FindMailbox();
			if (mailbox != null)
			{
				vector = mailbox.GetPositionOfSlot(mailbox.GetAnyRoutingSlot());
			}
		}
		if (vector == Vector3.Invalid)
		{
			vector = Position;
			vector.y = World.GetTerrainHeight(vector.x, vector.z);
		}
		return vector;
	}

	public RoutePlanResult PlanToLotEx(Route route)
	{
		if (IsDivingLot)
		{
			Vector3 centerPosition = GetCenterPosition();
			centerPosition.y = World.GetSeaLevel();
			return route.PlanToPointRadialRange(centerPosition, 1f, 5f);
		}
		if (IsHouseboatLot())
		{
			HouseboatJig houseboatJig = GetHouseboatJig();
			if (houseboatJig != null)
			{
				Vector3 positionOfSlot = houseboatJig.GetPositionOfSlot(Slot.RoutingSlot_2);
				return route.PlanToPointRadialRange(positionOfSlot, 0f, 10f, RouteDistancePreference.PreferNearestToRouteDestination, RouteOrientationPreference.NoPreference, 0uL, null);
			}
		}
		if (AddLotEntryPointDestinations(route))
		{
			RoutePlanResult result = route.Plan();
			if (result.Succeeded())
			{
				return result;
			}
		}
		return route.PlanToLotCore(LotId);
	}

	public RoutePlanResult PlanToLot(Route route)
	{
		if (IsDivingLot)
		{
			Vector3 centerPosition = GetCenterPosition();
			centerPosition.y = World.GetSeaLevel();
			return route.PlanToPointRadialRange(centerPosition, 1f, 5f);
		}
		if (IsHouseboatLot())
		{
			HouseboatJig houseboatJig = GetHouseboatJig();
			if (houseboatJig != null)
			{
				Vector3 positionOfSlot = houseboatJig.GetPositionOfSlot(Slot.RoutingSlot_2);
				return route.PlanToPointRadialRange(positionOfSlot, 0f, 10f, RouteDistancePreference.PreferNearestToRouteDestination, RouteOrientationPreference.NoPreference, 0uL, null);
			}
		}
		return route.PlanToLotCore(LotId);
	}

	public static RoutePlanResult PlanToLot(ulong lotId, Route route)
	{
		return LotManager.GetLot(lotId)?.PlanToLot(route) ?? route.PlanResult;
	}

	public bool AddLotEntryPointDestinations(Route route)
	{
		if (mLotEntryPnts.Length == 0)
		{
			return false;
		}
		route.SetOption(Route.RouteOption.CheckForFootprintsNearGoals, value: true);
		route.SetOption(Route.RouteOption.AllowGoalsToLeavePools, value: true);
		route.SetOption(Route.RouteOption.AllowGoalsToLeavePlatforms, value: true);
		route.SetOption(Route.RouteOption.PenalizeGoalsOnDifferentLevels, value: false);
		route.SetOption2(Route.RouteOption2.DestinationMustBeOnLand, value: true);
		int[] array = new int[1];
		int[] validRooms = array;
		float num = 1000f;
		route.SetValidRooms(mLotId, validRooms);
		int num2 = 0;
		int num3 = mLotEntryPnts.Length;
		while (num2 < num3 && num > 0f)
		{
			RadialRangeDestination radialRangeDestination = new RadialRangeDestination();
			radialRangeDestination.mCenterPoint = mLotEntryPnts[num2];
			radialRangeDestination.mfMinRadius = 0f;
			radialRangeDestination.mfMaxRadius = mLotEntryRadius;
			radialRangeDestination.ScoreFunctionWeights[2] = 0f;
			radialRangeDestination.ScoreFunctionWeights[6] = 1f;
			radialRangeDestination.Weight = num;
			route.AddDestination(radialRangeDestination);
			num2++;
			num -= 200f;
		}
		return true;
	}

	public bool RouteToFrontDoorOrMailbox(Sim actor, float minDistance, float maxDistance, ref Door door, bool wantToBeOutside)
	{
		return RouteToFrontDoorOrMailbox(actor, minDistance, maxDistance, ref door, wantToBeOutside, wantToBeAsNearAsPossibleToDestination: true);
	}

	public bool RouteToFrontDoorOrMailbox(Sim actor, float minDistance, float maxDistance, ref Door door, bool wantToBeOutside, bool wantToBeAsNearAsPossibleToDestination)
	{
		return RouteToFrontDoorOrMailbox(actor, minDistance, maxDistance, ref door, wantToBeOutside, wantToBeAsNearAsPossibleToDestination, null, float.MaxValue);
	}

	public bool RouteToFrontDoorOrMailbox(Sim actor, float minDistance, float maxDistance, ref Door door, bool wantToBeOutside, bool wantToBeAsNearAsPossibleToDestination, Dictionary<Route.RouteOption, bool> routeOptions, float maxRouteDistance)
	{
		return RouteToFrontDoorOrMailbox(actor, minDistance, maxDistance, ref door, wantToBeOutside, wantToBeAsNearAsPossibleToDestination, routeOptions, maxRouteDistance, null);
	}

	public bool RouteToFrontDoorOrMailbox(Sim actor, float minDistance, float maxDistance, ref Door door, bool wantToBeOutside, bool wantToBeAsNearAsPossibleToDestination, Dictionary<Route.RouteOption, bool> routeOptions, float maxRouteDistance, List<Sim> followers)
	{
		Route r = null;
		if (!wantToBeOutside && HasVirtualResidentialSlots)
		{
			r = actor.CreateRoute();
			r.SetOption2(Route.RouteOption2.DestinationMustBeOnLand, value: true);
			PlanRouteIntoLot(r, planToLotAsFallback: true, actor);
			if (r.PlanResult.Succeeded())
			{
				return actor.DoRouteWithFollowers(r, followers);
			}
			return false;
		}
		if (!RouteToDoor(FindFrontDoor(), actor, minDistance, maxDistance, ref door, wantToBeOutside, ref r, doRoute: true, wantToBeAsNearAsPossibleToDestination, routeOptions, maxRouteDistance, followers))
		{
			return RouteToMailbox(actor, kMailboxRouteMin, kMailboxRouteMax, ref r, doRoute: true, routeOptions, maxRouteDistance, followers);
		}
		return true;
	}

	public bool RouteToFrontDoor(Sim actor, float minDistance, float maxDistance, ref Door door, bool wantToBeOutside, ref Route r, bool doRoute)
	{
		return RouteToDoor(FindFrontDoor(), actor, minDistance, maxDistance, ref door, wantToBeOutside, ref r, doRoute);
	}

	public bool RouteToOutsideDoor(Sim actor, float minDistance, float maxDistance, ref Door door, bool wantToBeOutside, ref Route r, bool doRoute)
	{
		return RouteToDoor(FindOutsideDoor(actor.Position), actor, minDistance, maxDistance, ref door, wantToBeOutside, ref r, doRoute);
	}

	private bool RouteToDoor(Door outsideDoor, Sim actor, float minDistance, float maxDistance, ref Door door, bool wantToBeOutside, ref Route r, bool doRoute)
	{
		return RouteToDoor(outsideDoor, actor, minDistance, maxDistance, ref door, wantToBeOutside, ref r, doRoute, wantToBeAsNearAsPossibleToDestination: true, null, float.MaxValue);
	}

	public bool RouteToDoor(Door outsideDoor, Sim actor, float minDistance, float maxDistance, ref Door door, bool wantToBeOutside, ref Route r, bool doRoute, bool wantToBeAsNearAsPossibleToDestination, Dictionary<Route.RouteOption, bool> routeOptions, float maxRouteLength)
	{
		return RouteToDoor(outsideDoor, actor, minDistance, maxDistance, ref door, wantToBeOutside, ref r, doRoute, wantToBeAsNearAsPossibleToDestination, routeOptions, maxRouteLength, null);
	}

	public bool RouteToDoor(Door outsideDoor, Sim actor, float minDistance, float maxDistance, ref Door door, bool wantToBeOutside, ref Route r, bool doRoute, bool wantToBeAsNearAsPossibleToDestination, Dictionary<Route.RouteOption, bool> routeOptions, float maxRouteLength, List<Sim> followers)
	{
		if (outsideDoor != null)
		{
			RouteDistancePreference distancePreference = RouteDistancePreference.PreferNearestToRouteDestination;
			if (!wantToBeAsNearAsPossibleToDestination)
			{
				distancePreference = RouteDistancePreference.PreferFurthestFromRouteDestination;
			}
			Vector3 destPosition = (outsideDoor.GetPositionOfSlot(Door.RoutingSlots.Door0_Front) + outsideDoor.GetPositionOfSlot(Door.RoutingSlots.Door0_Rear)) * 0.5f;
			r = actor.CreateRoute();
			if (routeOptions != null)
			{
				foreach (KeyValuePair<Route.RouteOption, bool> routeOption in routeOptions)
				{
					r.SetOption(routeOption.Key, routeOption.Value);
				}
			}
			r.SetOption2(Route.RouteOption2.DestinationMustBeOnLand, value: true);
			if (wantToBeOutside)
			{
				CommonDoor.tSide outdoorSide = outsideDoor.GetOutdoorSide();
				int roomIdOfDoorSide = outsideDoor.GetRoomIdOfDoorSide(outdoorSide);
				Vector3 vector = outsideDoor.GetPositionOfSlot(Door.RoutingSlots.Door0_Front) - outsideDoor.GetPositionOfSlot(Door.RoutingSlots.Door0_Rear);
				if (outdoorSide != CommonDoor.tSide.Front)
				{
					vector = -vector;
				}
				r.PlanToPointRadialRange(destPosition, minDistance, maxDistance, vector, kConeAngleWhenRoutingToDoor, distancePreference, RouteOrientationPreference.NoPreference, outsideDoor.LotCurrent.LotId, new int[2] { roomIdOfDoorSide, 0 });
			}
			else
			{
				int roomIdOfDoorSide = outsideDoor.GetAdjoiningRoom(outsideDoor.GetRoomIdOfDoorSide(outsideDoor.GetOutdoorSide()));
				r.PlanToPointRadialRange(destPosition, minDistance, maxDistance, distancePreference, RouteOrientationPreference.NoPreference, outsideDoor.LotCurrent.LotId, new int[1] { roomIdOfDoorSide });
			}
			door = outsideDoor;
			if (doRoute && r.PlanResult.Succeeded())
			{
				TryTeleportAndReplan(actor, r, maxRouteLength);
				return actor.DoRouteWithFollowers(r, followers);
			}
			return r.PlanResult.Succeeded();
		}
		return false;
	}

	private void TryTeleportAndReplan(Sim actor, Route r, float maxRouteLength)
	{
		if (r.GetDistanceRemaining() < maxRouteLength)
		{
			return;
		}
		if (r.GetOption(Route.RouteOption.EnablePlanningAsCar))
		{
			r.SetOption(Route.RouteOption.EnablePlanningAsCar, value: false);
			r.Plan();
		}
		uint segmentAtDistanceBeforeEnd = r.GetSegmentAtDistanceBeforeEnd(maxRouteLength, bCreate: true);
		if (r.GetSegmentStartPoint(segmentAtDistanceBeforeEnd, out var pt))
		{
			Terrain.Teleport(actor, pt, null, lerpCamera: false, changeClothingToNaked: false, bPlayVFX: false, playIdle: true, fadeSim: true);
			r.Plan();
			return;
		}
		IGameObject gameObject = null;
		try
		{
			gameObject = GlobalFunctions.CreateObjectOutOfWorld("ReservedTile");
			RandomObjectPlacementParams ropParams = new RandomObjectPlacementParams(insideValid: false, outsideValid: true);
			sbyte[] validFloors = new sbyte[1];
			ropParams.ValidFloors = validFloors;
			if (GlobalFunctions.PlaceObjectOnLot(gameObject, this, ropParams))
			{
				Terrain.Teleport(actor, gameObject.Position, null, lerpCamera: false, changeClothingToNaked: false, bPlayVFX: false, playIdle: true, fadeSim: true);
				r.Plan();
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
	}

	public int GetLevelOfOutsideDoor()
	{
		return FindFrontDoor()?.Level ?? 0;
	}

	private bool PlanToMailbox(Route r, float minDistance, float maxDistance)
	{
		return PlanToMailbox(r, minDistance, maxDistance, RouteDistancePreference.PreferNearestToRouteOrigin);
	}

	private bool PlanToMailbox(Route r, float minDistance, float maxDistance, RouteDistancePreference preference)
	{
		Mailbox mailbox = FindMailbox();
		if (mailbox != null)
		{
			r.SetOption2(Route.RouteOption2.DestinationMustBeOnLand, value: true);
			Vector3 position = mailbox.Position;
			ulong lotId = mailbox.LotCurrent.LotId;
			int[] validRooms = new int[1];
			r.PlanToPointRadialRange(position, minDistance, maxDistance, preference, RouteOrientationPreference.NoPreference, lotId, validRooms);
			return r.PlanResult.Succeeded();
		}
		return false;
	}

	public bool RouteToMailbox(Sim actor, float minDistance, float maxDistance, ref Route r, bool doRoute)
	{
		return RouteToMailbox(actor, minDistance, maxDistance, ref r, doRoute, null, float.MaxValue);
	}

	public bool RouteToMailbox(Sim actor, float minDistance, float maxDistance, ref Route r, bool doRoute, Dictionary<Route.RouteOption, bool> routeOptions, float maxRouteDistance)
	{
		return RouteToMailbox(actor, minDistance, maxDistance, ref r, doRoute, routeOptions, maxRouteDistance, null);
	}

	public bool RouteToMailbox(Sim actor, float minDistance, float maxDistance, ref Route r, bool doRoute, Dictionary<Route.RouteOption, bool> routeOptions, float maxRouteDistance, List<Sim> followers)
	{
		r = actor.CreateRoute();
		if (routeOptions != null)
		{
			foreach (KeyValuePair<Route.RouteOption, bool> routeOption in routeOptions)
			{
				r.SetOption(routeOption.Key, routeOption.Value);
			}
		}
		r.SetOption2(Route.RouteOption2.DestinationMustBeOnLand, value: true);
		if (PlanToMailbox(r, minDistance, maxDistance))
		{
			if (doRoute && r.PlanResult.Succeeded())
			{
				TryTeleportAndReplan(actor, r, maxRouteDistance);
				return actor.DoRouteWithFollowers(r, followers);
			}
			return r.PlanResult.Succeeded();
		}
		return false;
	}

	public int RouteRandomNPCSimsHere(int n, RouteRandomNPCSimsToLotTest npcRouteHereTest, Callback onFailed)
	{
		List<Sim> list = new List<Sim>(LotManager.Actors);
		int num = 0;
		int num2 = 0;
		while (num2 < n && num < 50 && list.Count > 0)
		{
			Sim randomObjectFromList = RandomUtil.GetRandomObjectFromList(list);
			if (npcRouteHereTest(randomObjectFromList, this))
			{
				GoToCommunityLot goToCommunityLot = GoToCommunityLot.Singleton.CreateInstanceWithCallbacks(this, randomObjectFromList, new InteractionPriority(InteractionPriorityLevel.NonCriticalNPCBehavior), isAutonomous: true, cancellableByPlayer: true, null, null, onFailed) as GoToCommunityLot;
				if (goToCommunityLot.Test())
				{
					randomObjectFromList.InteractionQueue.Add(goToCommunityLot);
					num2++;
				}
			}
			list.Remove(randomObjectFromList);
			num++;
		}
		return num2;
	}

	public GameObject FindBrokenObject()
	{
		Lot lot = ((Household.ActiveHousehold != null) ? Household.ActiveHousehold.LotHome : null);
		GameObject[] objects = GetObjects<GameObject>();
		foreach (GameObject gameObject in objects)
		{
			if (gameObject == null)
			{
				continue;
			}
			if (gameObject is Sim sim)
			{
				if (sim.SimDescription.IsFrankenstein && sim.BuffManager.HasElement(BuffNames.ShortOut))
				{
					return gameObject;
				}
			}
			else if (gameObject.IsRepairable)
			{
				RepairableComponent repairable = gameObject.Repairable;
				if (repairable != null && repairable.Broken && (lot != LotCurrent || (!gameObject.IsInPublicResidentialRoom && !gameObject.IsInHiddenResidentialRoom)))
				{
					return gameObject;
				}
			}
		}
		return null;
	}

	public void DestroyAllGameObjects()
	{
		GameObject[] objects = GetObjects<GameObject>();
		foreach (GameObject gameObject in objects)
		{
			gameObject.Destroy();
		}
	}

	public void MakeLotUnfurnished()
	{
		GameObject[] objects = GetObjects<GameObject>();
		foreach (GameObject gameObject in objects)
		{
			if (!(gameObject is Sim) && !gameObject.IsInPublicResidentialRoom && !gameObject.IsInHiddenResidentialRoom && !gameObject.StaysAfterEvict())
			{
				gameObject.Destroy();
			}
		}
		WasPurchasedFurnished = false;
	}

	public List<GameObject> FindAllObjectsToClean()
	{
		return GetObjects<GameObject>(DoesObjectNeedCleaning);
	}

	public List<GameObject> FindAllObjectsToAutoClean()
	{
		return GetObjects<GameObject>(DoesObjectNeedAutoCleaning);
	}

	public GameObject FindObjectToClean()
	{
		GameObject[] objects = GetObjects<GameObject>();
		foreach (GameObject gameObject in objects)
		{
			if (DoesObjectNeedCleaning(gameObject))
			{
				return gameObject;
			}
		}
		return null;
	}

	public bool HasUnmadeBed()
	{
		Lot lot = ((Household.ActiveHousehold != null) ? Household.ActiveHousehold.LotHome : null);
		IBed[] objects = GetObjects<IBed>();
		if (objects != null && objects.Length > 0)
		{
			IBed[] array = objects;
			foreach (IBed bed in array)
			{
				if (!bed.IsMade() && (lot != this || (!bed.IsInPublicResidentialRoom && !bed.IsInHiddenResidentialRoom)))
				{
					return true;
				}
			}
		}
		return false;
	}

	public InteractionInstance FindNearestObjectToClean(Sim actor, bool autonomous, bool ignoreInteractionScoring, Dictionary<GameObject, int> blockCounts)
	{
		Vector3 position = actor.Position;
		bool flag = false;
		bool flag2 = false;
		float num = float.MaxValue;
		GameObject gameObject = null;
		Vector3 mPoint = Vector3.Invalid;
		List<GameObject> list = FindAllObjectsToClean();
		Lot lot = ((Household.ActiveHousehold != null) ? Household.ActiveHousehold.LotHome : null);
		int value;
		foreach (GameObject item in list)
		{
			if (!blockCounts.TryGetValue(item, out value) || value <= 4)
			{
				float num2 = new Vector3(position - item.Position).LengthSqr();
				if (num2 < num)
				{
					num = num2;
					gameObject = item;
				}
			}
		}
		IBed[] objects = GetObjects<IBed>();
		if (objects != null && objects.Length > 0)
		{
			IBed[] array = objects;
			foreach (IBed bed in array)
			{
				if ((!blockCounts.TryGetValue(bed as GameObject, out value) || value <= 4) && (lot != this || (!bed.IsInPublicResidentialRoom && !bed.IsInHiddenResidentialRoom)) && !bed.IsMade())
				{
					GameObject gameObject2 = bed as GameObject;
					float num3 = new Vector3(position - gameObject2.Position).LengthSqr();
					if (num3 < num)
					{
						num = num3;
						gameObject = gameObject2;
					}
				}
			}
		}
		if (!blockCounts.TryGetValue(Terrain.Singleton, out value) || value <= 4)
		{
			LotLocation[] puddles = World.GetPuddles(LotId, LotLocation.Invalid);
			LotLocation[] array2 = puddles;
			foreach (LotLocation location in array2)
			{
				if (lot != this || !LotLocationIsPublicResidential(location))
				{
					Vector3 worldPos = Vector3.Empty;
					World.GetWorldPosition(LotId, location, ref worldPos);
					float num4 = new Vector3(position - worldPos).LengthSqr();
					if (num4 < num)
					{
						num = num4;
						flag = true;
						mPoint = worldPos;
						break;
					}
				}
			}
			LotLocation[] burntTiles = World.GetBurntTiles(LotId, LotLocation.Invalid);
			LotLocation[] array3 = burntTiles;
			foreach (LotLocation location2 in array3)
			{
				if (lot != this || !LotLocationIsPublicResidential(location2))
				{
					Vector3 worldPos2 = Vector3.Empty;
					World.GetWorldPosition(LotId, location2, ref worldPos2);
					float num5 = new Vector3(position - worldPos2).LengthSqr();
					if (num5 < num)
					{
						num = num5;
						flag2 = true;
						mPoint = worldPos2;
						break;
					}
				}
			}
		}
		if (flag2)
		{
			Terrain.MopBurnt mopBurnt = Terrain.MopBurnt.Singleton.CreateInstance(Terrain.Singleton, actor, actor.InheritedPriority(), autonomous, cancellableByPlayer: true) as Terrain.MopBurnt;
			mopBurnt.Hit = new GameObjectHit(GameObjectHitType.LotTerrain);
			mopBurnt.Hit.mPoint = mPoint;
			return mopBurnt;
		}
		if (flag)
		{
			Terrain.MopPuddle mopPuddle = Terrain.MopPuddle.Singleton.CreateInstance(Terrain.Singleton, actor, actor.InheritedPriority(), autonomous, cancellableByPlayer: true) as Terrain.MopPuddle;
			mopPuddle.Hit = new GameObjectHit(GameObjectHitType.LotTerrain);
			mopPuddle.Hit.mPoint = mPoint;
			return mopPuddle;
		}
		if (gameObject != null)
		{
			List<InteractionObjectPair> allInteractionsForActor = gameObject.GetAllInteractionsForActor(actor);
			foreach (InteractionObjectPair item2 in allInteractionsForActor)
			{
				InteractionFlags flags = (autonomous ? InteractionFlags.Autonomous : InteractionFlags.None);
				Tradeoff tradeoff = item2.Tradeoff;
				if (tradeoff != null)
				{
					bool flag3 = tradeoff.SatisfiesCommodity(CommodityKind.TraitNeat);
					bool flag4;
					if (ignoreInteractionScoring)
					{
						InteractionInstanceParameters parameters = new InteractionInstanceParameters(item2, actor, new InteractionPriority(InteractionPriorityLevel.Autonomous), AutonomySearchType.None, flags);
						GreyedOutTooltipCallback greyedOutTooltipCallback = null;
						flag4 = item2.InteractionDefinition.Test(ref parameters, ref greyedOutTooltipCallback) == InteractionTestResult.Pass;
					}
					else
					{
						flag4 = item2.TestAndCalculateScore(actor.Autonomy, AutonomySearchType.None, flags) > 0f;
					}
					if (flag3 && flag4)
					{
						return item2.InteractionDefinition.CreateInstance(item2.Target, actor, actor.InheritedPriority(), autonomous, cancellableByPlayer: true);
					}
				}
			}
		}
		return null;
	}

	public static bool DoesObjectNeedAutoCleaning(GameObject gameObject)
	{
		return DoesObjectNeedCleaning(gameObject, auto: true);
	}

	public static bool DoesObjectNeedCleaning(GameObject gameObject)
	{
		return DoesObjectNeedCleaning(gameObject, auto: false);
	}

	public static bool DoesObjectNeedCleaning(IGameObject gameObject)
	{
		return DoesObjectNeedCleaning(gameObject as GameObject, auto: false);
	}

	public static bool DoesObjectNeedCleaning(GameObject gameObject, bool auto)
	{
		if (!gameObject.InWorld || gameObject.HasBeenDestroyed)
		{
			return false;
		}
		Lot lotCurrent = gameObject.LotCurrent;
		if (lotCurrent.CanSimTreatAsHome(Sim.ActiveActor))
		{
			if (!gameObject.IsInPublicResidentialRoom && !gameObject.IsInHiddenResidentialRoom)
			{
				if (auto)
				{
					return false;
				}
			}
			else if (!auto)
			{
				return false;
			}
		}
		if (gameObject.IsBlocked)
		{
			return false;
		}
		if (lotCurrent.IsJunkyardLot && gameObject.IsOutside)
		{
			return false;
		}
		if (gameObject is ISnackBowl)
		{
			return true;
		}
		if (gameObject.InUse)
		{
			return false;
		}
		IGameObject parent = gameObject.Parent;
		if (parent is Sim)
		{
			return false;
		}
		if (gameObject is AshPile)
		{
			return true;
		}
		if (gameObject is Book && (lotCurrent.IsCommunityLot || parent == null))
		{
			return true;
		}
		if (gameObject != null && gameObject.IsCleanable)
		{
			CleanableComponent cleanable = gameObject.Cleanable;
			if (cleanable != null && cleanable.NeedsToBeCleaned)
			{
				return true;
			}
		}
		if (gameObject is IDestroyOnMagicalCleanup)
		{
			return true;
		}
		if (gameObject is IThrowAwayable throwAwayable && throwAwayable.ShouldBeThrownAway())
		{
			return true;
		}
		return false;
	}

	public void MagicallyCleanUp(bool bAlsoRepair)
	{
		MagicallyCleanUp(bAlsoRepair, checkLots: true);
	}

	public void MagicallyCleanUp()
	{
		MagicallyCleanUp(bAlsoRepair: false);
	}

	public void MagicallyCleanUp(bool bAlsoRepair, bool checkLots)
	{
		Household.CleanupHighlightedDiveLotDictionary();
		if (Occupation.DoesLotHaveAnyActiveJobs(this))
		{
			return;
		}
		List<GameObject> collection = FindAllObjectsToClean();
		List<GameObject> list = new List<GameObject>();
		list.AddRange(collection);
		bool flag = CanSimTreatAsHome(Sim.ActiveActor);
		foreach (GameObject item in list)
		{
			if (item.InUse)
			{
				continue;
			}
			if (item.IsCleanable)
			{
				CleanableComponent cleanable = item.Cleanable;
				cleanable.ForceClean();
			}
			if (item is ISnackBowl snackBowl)
			{
				snackBowl.Refill();
			}
			if (item is IThrowAwayable throwAwayable)
			{
				throwAwayable.ThrowAwayImmediately();
			}
			if (item is Book)
			{
				Book book = item as Book;
				if (book.MyShelf != null)
				{
					if (!book.InInventory)
					{
						book.MyShelf.Inventory.TryToAdd(book);
					}
				}
				else
				{
					Lot ownerLot = book.GetOwnerLot();
					if (ownerLot != null && ownerLot.LotId == Sim.ActiveActor.LotHome.LotId)
					{
						Sim.ActiveActor.Household.SharedFamilyInventory.Inventory.TryToAdd(book);
					}
					else
					{
						book.FadeOut(yield: false, destroyObject: true);
					}
				}
			}
			if (item is IDestroyOnMagicalCleanup)
			{
				item.FadeOut(yield: false, destroyObject: true);
			}
		}
		FireManager.RestoreObjects();
		LotLocation[] puddles = World.GetPuddles(LotCurrent.LotId, LotLocation.Invalid);
		if (puddles.Length > 0)
		{
			LotLocation[] array = puddles;
			foreach (LotLocation lotLocation in array)
			{
				if ((!checkLots || !flag || LotLocationIsPublicResidential(lotLocation)) && (TombRoomManager == null || !TombRoomManager.IsObjectInATombRoom(lotLocation)))
				{
					PuddleManager.RemovePuddle(LotCurrent.LotId, lotLocation);
				}
			}
		}
		LotLocation[] burntTiles = World.GetBurntTiles(LotCurrent.LotId, LotLocation.Invalid);
		if (burntTiles.Length > 0)
		{
			LotLocation[] array2 = burntTiles;
			foreach (LotLocation lotLocation2 in array2)
			{
				if ((!checkLots || !flag || LotLocationIsPublicResidential(lotLocation2)) && (TombRoomManager == null || !TombRoomManager.IsObjectInATombRoom(lotLocation2)))
				{
					World.SetBurnt(LotId, lotLocation2, burnt: false);
				}
			}
		}
		ICatPrey[] objects = Queries.GetObjects<ICatPrey>(LotCurrent);
		foreach (ICatPrey catPrey in objects)
		{
			if (catPrey.IsUnconscious)
			{
				catPrey.Destroy();
			}
		}
		if (bAlsoRepair)
		{
			RepairAllObjects();
		}
		SeasonalLotMarker[] objects2 = GetObjects<SeasonalLotMarker>();
		if (objects2.Length <= 0 || !objects2[0].IsKickNeeded())
		{
			return;
		}
		if (IsCommunityLot)
		{
			List<Sim> allActors = GetAllActors();
			if (allActors.Count > 0)
			{
				foreach (Sim allActor in GetAllActors())
				{
					Sim.MakeSimGoHome(allActor, drivenSimsGoHomeWith: true, new InteractionPriority(InteractionPriorityLevel.High));
				}
				mGoHomeForSeasonChangeTimer = AlarmManager.AddAlarm(1f, TimeUnit.Hours, ChangeSeason, "timer to give sims chance to leave lot for season change", AlarmType.DeleteOnReset, this);
				AlarmManager.AlarmWillYield(mGoHomeForSeasonChangeTimer);
			}
			else
			{
				mGoHomeForSeasonChangeTimer = AlarmManager.AddAlarm(1f, TimeUnit.Minutes, ChangeSeason, "timer just to make it yieldable", AlarmType.DeleteOnReset, this);
				AlarmManager.AlarmWillYield(mGoHomeForSeasonChangeTimer);
			}
		}
		else
		{
			mGoHomeForSeasonChangeTimer = AlarmManager.AddAlarm(1f, TimeUnit.Minutes, ChangeSeason, "timer just to make it yieldable", AlarmType.DeleteOnReset, this);
			AlarmManager.AlarmWillYield(mGoHomeForSeasonChangeTimer);
		}
	}

	public void MagicallyChangeSeason()
	{
		SeasonalLotMarker[] objects = GetObjects<SeasonalLotMarker>();
		if (objects.Length > 0 && objects[0].IsKickNeeded())
		{
			mGoHomeForSeasonChangeTimer = AlarmManager.AddAlarm(1f, TimeUnit.Minutes, ChangeSeason, "timer just to make it yieldable", AlarmType.DeleteOnReset, this);
			AlarmManager.AlarmWillYield(mGoHomeForSeasonChangeTimer);
		}
	}

	private void ChangeSeason()
	{
		if (IsCommunityLot)
		{
			bool flag = false;
			if (GrimReaper.Instance != null && (GrimReaper.Instance.IsAnySimActiveOnLot(this) || GrimReaper.Instance.IsServiceRequested(this)))
			{
				flag = true;
			}
			foreach (Sim allActor in GetAllActors())
			{
				SimDescription simDescription = allActor.SimDescription;
				if (simDescription.DeathStyle != SimDescription.DeathType.None && (!simDescription.IsGhost || !simDescription.IsPlayableGhost))
				{
					flag = true;
					break;
				}
			}
			if (flag)
			{
				foreach (Sim allActor2 in GetAllActors())
				{
					Sim.MakeSimGoHome(allActor2, drivenSimsGoHomeWith: true, new InteractionPriority(InteractionPriorityLevel.High));
				}
				mGoHomeForSeasonChangeTimer = AlarmManager.AddAlarm(0.5f, TimeUnit.Hours, ChangeSeason, "timer to give sims chance to leave lot for season change", AlarmType.DeleteOnReset, this);
				AlarmManager.AlarmWillYield(mGoHomeForSeasonChangeTimer);
				return;
			}
			foreach (Sim allActor3 in GetAllActors())
			{
				allActor3.SetToResetAndSendHome();
			}
			if (Simulator.CheckYieldingContext(shouldThrowException: false))
			{
				Simulator.Sleep(0u);
			}
		}
		SeasonalLotMarker[] objects = GetObjects<SeasonalLotMarker>();
		if (objects.Length > 0)
		{
			objects[0].UpdateSeason(isBuildBuy: false);
		}
		if (GetMetaAutonomyVenueType() == MetaAutonomyVenueType.SpringFestival)
		{
			if (CurrEggHuntController == null)
			{
				CurrEggHuntController = new EggHuntController(this);
			}
		}
		else if (CurrEggHuntController != null)
		{
			CurrEggHuntController.StopAndCleanEggHunt();
			CurrEggHuntController = null;
		}
	}

	public bool LotLocationIsPublicResidential(LotLocation location)
	{
		if (HasVirtualResidentialSlots)
		{
			return IsRoomPublic(location.mRoom);
		}
		return false;
	}

	public bool HasCleanAllAblePuddlesOrBurntTiles()
	{
		Lot lot = ((Household.ActiveHousehold != null) ? Household.ActiveHousehold.LotHome : null);
		LotLocation[] puddles = World.GetPuddles(LotId, LotLocation.Invalid);
		foreach (LotLocation location in puddles)
		{
			if (this != lot || !LotLocationIsPublicResidential(location))
			{
				return true;
			}
		}
		LotLocation[] burntTiles = World.GetBurntTiles(LotId, LotLocation.Invalid);
		foreach (LotLocation location2 in burntTiles)
		{
			if (this != lot || !LotLocationIsPublicResidential(location2))
			{
				return true;
			}
		}
		return false;
	}

	public void RepairAllObjects()
	{
		bool isJunkyardLot = IsJunkyardLot;
		bool flag = CanSimTreatAsHome(Sim.ActiveActor);
		GameObject[] objects = GetObjects<GameObject>();
		foreach (GameObject gameObject in objects)
		{
			if (gameObject.InUse || !gameObject.InWorld || (isJunkyardLot && gameObject.IsOutside) || (flag && !gameObject.IsInPublicResidentialRoom && !gameObject.IsInHiddenResidentialRoom))
			{
				continue;
			}
			if (gameObject.Charred)
			{
				gameObject.Charred = false;
				if (gameObject is Windows)
				{
					RepairableComponent.CreateReplaceObject(gameObject);
				}
			}
			RepairableComponent repairable = gameObject.Repairable;
			if (repairable != null && repairable.Broken)
			{
				repairable.ForceRepaired(null);
			}
		}
	}

	public void CleanUpForMoving()
	{
		GameObject[] objects = GetObjects<GameObject>();
		foreach (GameObject gameObject in objects)
		{
			if (gameObject.ItemComp != null && gameObject.ItemComp.InventoryParent != null)
			{
				continue;
			}
			if (gameObject is Sim)
			{
				Sim sim = gameObject as Sim;
				if (sim.SimDescription.IsGhost && !sim.SimDescription.IsPlayableGhost)
				{
					Urnstone urnstone = Urnstone.FindGhostsGrave(sim);
					if (urnstone != null)
					{
						InteractionInstance entry = Urnstone.ReturnToGrave.Singleton.CreateInstance(urnstone, sim, new InteractionPriority(InteractionPriorityLevel.MaxDeath), isAutonomous: true, cancellableByPlayer: false);
						sim.InteractionQueue.AddNext(entry);
					}
				}
			}
			if (gameObject is IThrowAwayable)
			{
				IThrowAwayable throwAwayable = gameObject as IThrowAwayable;
				throwAwayable.ThrowAwayImmediately();
				continue;
			}
			gameObject.Charred = false;
			if (gameObject.IsCleanable)
			{
				CleanableComponent cleanable = gameObject.Cleanable;
				if (cleanable.NeedsToBeCleaned)
				{
					gameObject.Cleanable.ForceClean();
				}
			}
			if (gameObject.IsRepairable)
			{
				RepairableComponent repairable = gameObject.Repairable;
				if (repairable.Broken)
				{
					repairable.ForceRepaired(null);
				}
			}
		}
	}

	public bool AreAllSimsAsleepOrGone(Sim lastSim)
	{
		foreach (Sim sim in GetSims())
		{
			if (lastSim != sim && !sim.IsSleeping)
			{
				return false;
			}
		}
		return true;
	}

	public int NumZombiesOnLot()
	{
		int num = 0;
		foreach (Sim sim in GetSims())
		{
			if (sim.SimDescription.IsZombie)
			{
				num++;
			}
		}
		return num;
	}

	public void SpawnBurglar()
	{
		Burglar.Instance?.MakeServiceRequest(this, active: true, ObjectGuid.InvalidObjectGuid);
	}

	public Sim GetBurglarOnLot()
	{
		foreach (Sim sim in GetSims())
		{
			if (sim.Service is Burglar)
			{
				return sim;
			}
		}
		return null;
	}

	public uint GetSwimmingPoolCount()
	{
		return CountObjects<Pool>() - CountObjects<IBuildableFountain>();
	}

	public bool IsBurglarOnLot()
	{
		return GetBurglarOnLot() != null;
	}

	public Sim GetPoliceOnLot()
	{
		foreach (Sim sim in GetSims())
		{
			if (sim.Service is Police)
			{
				return sim;
			}
		}
		return null;
	}

	public bool IsTeenOrYoungerOnLot()
	{
		foreach (Sim sim in GetSims())
		{
			if (sim.SimDescription.TeenOrBelow)
			{
				return true;
			}
		}
		return false;
	}

	public bool IsPoliceOnLot()
	{
		return GetPoliceOnLot() != null;
	}

	public void ArmAllBurglarAlarms()
	{
		BurglarAlarm[] objects = GetObjects<BurglarAlarm>();
		foreach (BurglarAlarm burglarAlarm in objects)
		{
			burglarAlarm.Arm();
		}
	}

	public void DisarmAllBurglarAlarms()
	{
		BurglarAlarm[] objects = GetObjects<BurglarAlarm>();
		foreach (BurglarAlarm burglarAlarm in objects)
		{
			burglarAlarm.Disarm();
		}
	}

	public static bool AreInSameRoom(IGameObject obj1, IGameObject obj2)
	{
		if (obj1.LotCurrent != null && obj2.LotCurrent != null)
		{
			if (obj1.RoomId == obj2.RoomId)
			{
				return obj1.LotCurrent == obj2.LotCurrent;
			}
			return false;
		}
		return false;
	}

	public override List<InteractionObjectPair> GetAllInteractionsForActor(IActor s)
	{
		List<InteractionObjectPair> allInteractionsForActor = base.GetAllInteractionsForActor(s);
		if (this == s.LotHome)
		{
			allInteractionsForActor.Add(new InteractionObjectPair(GoHome.Singleton, this));
		}
		return allInteractionsForActor;
	}

	public void Enchant()
	{
		mIsEnchanted = true;
		if (mEnchantmentAlarmHandle != AlarmHandle.kInvalidHandle)
		{
			AlarmManager.Global.RemoveAlarm(mEnchantmentAlarmHandle);
			mEnchantmentAlarmHandle = AlarmHandle.kInvalidHandle;
		}
		mEnchantmentAlarmHandle = AlarmManager.Global.AddAlarmRepeating(kCheckEnchantmentInterval, TimeUnit.Minutes, CheckToEndEnchantment, kCheckEnchantmentInterval, TimeUnit.Minutes, "End Enchantment", AlarmType.AlwaysPersisted, this);
		mEnchantmentStartTime = SimClock.CurrentTicks;
	}

	public void CheckToEndEnchantment()
	{
		if (SimClock.ConvertFromTicks(SimClock.CurrentTicks - mEnchantmentStartTime, TimeUnit.Minutes) < kEnchantmentDuration)
		{
			for (int i = 0; i < kNumEnchantmentEffectsToSpawn; i++)
			{
				Vector3 randomPosition = GetRandomPosition(insideValid: true, outsideValid: false);
				VisualEffect visualEffect = VisualEffect.Create("ep6GenieLotSparks_main");
				visualEffect.SetPosAndOrient(randomPosition, Vector3.UnitX, Vector3.UnitZ);
				visualEffect.SubmitOneShotEffect(VisualEffect.TransitionType.SoftTransition);
			}
		}
		else
		{
			mIsEnchanted = false;
			AlarmManager.RemoveAlarm(mEnchantmentAlarmHandle);
			mEnchantmentAlarmHandle = AlarmHandle.kInvalidHandle;
		}
	}

	public override float GetEnvironmentScore(Sim mSim)
	{
		if (mIsEnchanted)
		{
			return kEnchantmentEnvironmentBoost;
		}
		return 0f;
	}

	public bool ScheduleGig(Gig gig)
	{
		bool flag = true;
		foreach (Gig mScheduledGig in mScheduledGigs)
		{
			if (mScheduledGig.StartTime.DayOfWeek == gig.StartTime.DayOfWeek)
			{
				flag = false;
				break;
			}
		}
		if (flag)
		{
			mScheduledGigs.Add(gig);
		}
		return flag;
	}

	public bool CanScheduleAnotherGigOnLot()
	{
		return mScheduledGigs.Count < 6;
	}

	public Gig GetScheduledGigForToday()
	{
		return GetScheduledGigOnSpecificDay(SimClock.CurrentDayOfWeek);
	}

	public Gig GetScheduledGigOnSpecificDay(DaysOfTheWeek dayOfWeek)
	{
		Gig gig = null;
		if (GetMetaAutonomyType == MetaAutonomyType.BigShow)
		{
			foreach (Lot item in LotManager.FindAllLotsOfType(MetaAutonomyType.BigShow))
			{
				foreach (Gig mScheduledGig in item.mScheduledGigs)
				{
					if (mScheduledGig.StartTime.DayOfWeek == dayOfWeek)
					{
						gig = mScheduledGig;
						break;
					}
				}
				if (gig != null)
				{
					break;
				}
			}
		}
		else
		{
			foreach (Gig mScheduledGig2 in mScheduledGigs)
			{
				if (mScheduledGig2.StartTime.DayOfWeek == dayOfWeek)
				{
					gig = mScheduledGig2;
					break;
				}
			}
		}
		return gig;
	}

	public void UnscheduleGig(Gig gig)
	{
		if (mScheduledGigs.Contains(gig))
		{
			mScheduledGigs.Remove(gig);
		}
	}

	public void StartLotVfx(string effectName, Vector3 position, Vector3 forward, float duration)
	{
		StopLotVfx();
		mLotwideVfx = VisualEffect.Create(effectName);
		mLotwideVfx.SetPosAndOrient(position, forward, Vector3.UnitY);
		mLotwideVfx.Start();
		if (mVfxAlarmHandle != AlarmHandle.kInvalidHandle)
		{
			AlarmManager.Global.RemoveAlarm(mVfxAlarmHandle);
			mVfxAlarmHandle = AlarmHandle.kInvalidHandle;
		}
		mVfxAlarmHandle = AlarmManager.Global.AddAlarm(duration, TimeUnit.Minutes, StopLotVfx, "Stop Vfx", AlarmType.AlwaysPersisted, this);
	}

	public void StopLotVfx()
	{
		if (mLotwideVfx != null)
		{
			mLotwideVfx.Stop();
			mLotwideVfx.Dispose();
			mLotwideVfx = null;
		}
	}

	public override void OnStartup()
	{
		SetRandomChanceThatChangesOnceADay();
		CreateNeighborActivityTimers();
		if (CurrEggHuntController != null && !GameUtils.IsInstalled(ProductVersion.EP8))
		{
			CurrEggHuntController.StopAndCleanEggHunt();
			CurrEggHuntController = null;
		}
	}

	public override bool AddToLot()
	{
		return false;
	}

	public override ScriptExecuteType GetScriptExecuteType()
	{
		return ScriptExecuteType.Threaded;
	}

	public override void SetOwnerLot(Lot lot)
	{
	}

	public override void Simulate()
	{
		while (true)
		{
			mSavedData.mAlarmManager.Simulate();
			UpdateDoorPrivacy();
			UpdateDetailPriority();
			if (DisplayLevelChanged)
			{
				UpdateDisplayLevelInfo();
				DisplayLevelChanged = false;
			}
			if (ShouldSimulate)
			{
				if (mLastTime == 0f)
				{
					mLastTime = SimClock.ElapsedTime(TimeUnit.Minutes);
				}
				else
				{
					float timePassed = SimClock.ElapsedTimeInMinutes(ref mLastTime);
					UpdateReactions(timePassed, simulateFullLot: true);
					if (GameUtils.IsInstalled(ProductVersion.EP7))
					{
						UpdateNumZombiesOnLot(timePassed);
					}
				}
			}
			else if (mSavedData.mBroadcastersWithSims.Count > 0)
			{
				if (mLastTime == 0f)
				{
					mLastTime = SimClock.ElapsedTime(TimeUnit.Minutes);
				}
				else
				{
					float timePassed2 = SimClock.ElapsedTimeInMinutes(ref mLastTime);
					UpdateReactions(timePassed2, simulateFullLot: false);
				}
			}
			else
			{
				Simulator.Sleep(kInactiveLotSleepTicks);
			}
			Simulator.Sleep(0u);
		}
	}

	private void UpdateDetailPriority()
	{
		World.LotSetDetailPriority(LotId, CalculateDetailPriority());
	}

	private LotDetailPriority CalculateDetailPriority()
	{
		Household activeHousehold = Household.ActiveHousehold;
		if (activeHousehold != null)
		{
			if (activeHousehold.LotHome == this)
			{
				return LotDetailPriority.Home;
			}
			foreach (Sim allActor in Household.ActiveHousehold.AllActors)
			{
				if (allActor.LotCurrent == this && allActor.RabbitHoleCurrent == null)
				{
					return LotDetailPriority.PlayerSim;
				}
			}
		}
		return LotDetailPriority.None;
	}

	public void AddActiveBroadcaster(ReactionBroadcaster rb)
	{
		if (!mSavedData.mBroadcastersWithSims.Contains(rb))
		{
			mSavedData.mBroadcastersWithSims.Add(rb);
		}
	}

	public void RemoveActiveBroadcaster(ReactionBroadcaster rb)
	{
		mSavedData.mBroadcastersWithSims.Remove(rb);
	}

	internal void AddReaction(ReactionBroadcaster ReactionBroadcaster)
	{
		mSavedData.mReactions.Add(ReactionBroadcaster);
	}

	internal void RemoveReaction(ReactionBroadcaster ReactionBroadcaster)
	{
		mSavedData.mReactions.Remove(ReactionBroadcaster);
		RemoveActiveBroadcaster(ReactionBroadcaster);
	}

	internal void UpdateNumZombiesOnLot(float timePassed)
	{
		mSearchForZombieInterval -= timePassed;
		bool flag = !HasZombieDanceStereo && ZombieDanceTimeOut.Instance() != null;
		if (mSearchForZombieInterval <= 0f)
		{
			if (NumZombiesOnLot() >= kNumZombiesToDance && flag && ZombieDanceTimeOut.Instance().GetTimeOutOnTheLot(LotId) <= 0f)
			{
				AddZombieDanceStereo();
			}
			mSearchForZombieInterval = kSearchForZombieInterval;
		}
		if (flag)
		{
			ZombieDanceTimeOut.Instance().UpdateTimeOutOnTheLots(LotId, timePassed);
		}
	}

	internal void UpdateReactions(float timePassed, bool simulateFullLot)
	{
		List<ReactionBroadcaster> list = ((!simulateFullLot) ? mSavedData.mBroadcastersWithSims : mSavedData.mReactions);
		if (list.Count == 0)
		{
			return;
		}
		List<ReactionBroadcaster> list2 = null;
		ReactionBroadcaster[] array = list.ToArray();
		foreach (ReactionBroadcaster reactionBroadcaster in array)
		{
			if (reactionBroadcaster.CheckEndCondition() || reactionBroadcaster.BroadcastingObject == null || reactionBroadcaster.BroadcastingObject.HasBeenDestroyed || reactionBroadcaster.BroadcastingObject.LotCurrent == null)
			{
				if (list2 == null)
				{
					list2 = new List<ReactionBroadcaster>();
				}
				list2.Add(reactionBroadcaster);
			}
			else if (reactionBroadcaster.BroadcastingObject != null)
			{
				reactionBroadcaster.Simulate(timePassed, simulateFullLot);
			}
		}
		if (list2 == null)
		{
			return;
		}
		foreach (ReactionBroadcaster item in list2)
		{
			RemoveReaction(item);
			item.Dispose();
		}
	}

	public void MoveReactions(IGameObject gameObject, Lot newLot)
	{
		List<ReactionBroadcaster> list = new List<ReactionBroadcaster>();
		foreach (ReactionBroadcaster mReaction in mSavedData.mReactions)
		{
			if (newLot != this && newLot != null && mReaction.BroadcastingObject == gameObject)
			{
				newLot.mSavedData.mReactions.Add(mReaction);
				list.Add(mReaction);
				if (mSavedData.mBroadcastersWithSims.Contains(mReaction))
				{
					newLot.mSavedData.mBroadcastersWithSims.Add(mReaction);
					mSavedData.mBroadcastersWithSims.Remove(mReaction);
				}
			}
		}
		if (list.Count <= 0)
		{
			return;
		}
		foreach (ReactionBroadcaster item in list)
		{
			mSavedData.mReactions.Remove(item);
		}
	}

	public void OnDisposeReaction(GameObject obj)
	{
		bool flag;
		do
		{
			flag = false;
			foreach (ReactionBroadcaster mReaction in mSavedData.mReactions)
			{
				if (mReaction.BroadcastingObject == obj)
				{
					if (mSavedData.mBroadcastersWithSims.Contains(mReaction))
					{
						mSavedData.mBroadcastersWithSims.Remove(mReaction);
					}
					mReaction.Dispose();
					flag = true;
					break;
				}
			}
		}
		while (flag);
	}

	public bool IsLotEmptyFromObjects()
	{
		IGameObject[] objects = GetObjects<IGameObject>();
		IGameObject[] array = objects;
		foreach (IGameObject gameObject in array)
		{
			Trashcan trashcan = gameObject as Trashcan;
			if (trashcan != null)
			{
				continue;
			}
			Mailbox mailbox = gameObject as Mailbox;
			if (mailbox != null)
			{
				continue;
			}
			FishingSpot fishingSpot = gameObject as FishingSpot;
			if (fishingSpot != null || gameObject is ObjectSpawner { CountsAsLotObject: false })
			{
				continue;
			}
			PlumbBob plumbBob = gameObject as PlumbBob;
			if (plumbBob != null)
			{
				continue;
			}
			Sim sim = gameObject as Sim;
			if (sim == null && !(gameObject is SpawnerBase { StaysAfterBulldoze: not false }))
			{
				SeasonalLotMarker seasonalLotMarker = gameObject as SeasonalLotMarker;
				if (seasonalLotMarker == null && !(gameObject is IResortFrontDesk) && !(gameObject is Helm) && !(gameObject is HouseboatJig))
				{
					return false;
				}
			}
		}
		return true;
	}

	public bool DoesFoundationExistOnLot()
	{
		return World.DoesFoundationExistOnLot(LotId);
	}

	public override bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
	{
		if (TombRoomManager != null)
		{
			TombRoomManager.OnPreExport();
		}
		ISlidingBookcase[] objects = GetObjects<ISlidingBookcase>();
		ISlidingBookcase[] array = objects;
		foreach (ISlidingBookcase slidingBookcase in array)
		{
			slidingBookcase.UnfogThisRoom();
		}
		IGameObject[] objects2 = GetObjects<IGameObject>();
		List<uint> list = new List<uint>(objects2.Length);
		IGameObject[] array2 = objects2;
		foreach (IGameObject gameObject in array2)
		{
			if (!(gameObject is Sim) && !(gameObject is PlumbBob) && !gameObject.InInventory)
			{
				objIdTable.AddId(gameObject.ObjectId);
				if (gameObject.Inventory != null && !(gameObject is IFridge))
				{
					gameObject.Inventory.AddToObjectIdTable(objIdTable);
				}
			}
		}
		if (mLatestNewspaper != null)
		{
			int index = objIdTable.GetIndex(mLatestNewspaper.ObjectId);
			writer.WriteInt32(129830637u, index);
		}
		Door frontDoor = GetFrontDoor(eFrontDoorType.kFrontDoorTypeOverride);
		if (frontDoor != null)
		{
			int index2 = objIdTable.GetIndex(frontDoor.ObjectId);
			writer.WriteInt32(151081945u, index2);
		}
		if (mSavedData.mDoorsToVirtualResidentDictionary != null && mSavedData.mDoorsToVirtualResidentDictionary.Count > 0)
		{
			List<bool> list2 = new List<bool>();
			List<uint> list3 = new List<uint>();
			List<ulong> list4 = new List<ulong>();
			foreach (KeyValuePair<ObjectGuid, object> item in mSavedData.mDoorsToVirtualResidentDictionary)
			{
				object value = item.Value;
				if (value is Household household)
				{
					list2.Add(item: true);
					list4.Add(household.HouseholdId);
					list3.Add((uint)objIdTable.GetIndex(item.Key));
				}
				else if (value is SimDescription simDescription)
				{
					list2.Add(item: false);
					list4.Add(simDescription.SimDescriptionId);
					list3.Add((uint)objIdTable.GetIndex(item.Key));
				}
			}
			if (list3.Count > 0)
			{
				writer.WriteBool(170418785u, list2.ToArray());
				writer.WriteUint32(170418795u, list3.ToArray());
				writer.WriteUint64(170418801u, list4.ToArray());
			}
		}
		IGameObject[] array3 = objects2;
		foreach (IGameObject gameObject2 in array3)
		{
			if (gameObject2 is Sim || gameObject2.InInventory || gameObject2 is PlumbBob)
			{
				continue;
			}
			int index3 = objIdTable.GetIndex(gameObject2.ObjectId);
			if (index3 != -1)
			{
				uint key = (uint)index3;
				IPropertyStreamWriter propertyStreamWriter = writer.CreateChild(key);
				bool flag;
				try
				{
					flag = gameObject2.ExportContent(resKeyTable, objIdTable, propertyStreamWriter);
				}
				catch (Exception)
				{
					flag = false;
				}
				if (!flag)
				{
					writer.CancelChild(key);
					objIdTable.InvalidateId(gameObject2.ObjectId);
				}
				else if (propertyStreamWriter.Count > 0)
				{
					writer.CommitChild();
				}
				else
				{
					writer.CancelChild(key);
				}
			}
		}
		int count = objIdTable.Count;
		for (int l = 0; l < count; l++)
		{
			if (objIdTable[l] != ObjectGuid.InvalidObjectGuid)
			{
				list.Add((uint)l);
			}
		}
		if (TombRoomManager != null)
		{
			TombRoomManager.OnPostExport();
		}
		ISlidingBookcase[] array4 = objects;
		foreach (ISlidingBookcase slidingBookcase2 in array4)
		{
			slidingBookcase2.FogIfUnexplored();
		}
		return writer.WriteUint32(1695690031u, list.ToArray());
	}

	public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		reader.ReadInt32(129830637u, out var value, -1);
		if (value != -1)
		{
			mLatestNewspaper = GameObject.GetObject<INewspaper>(objIdTable[value]);
		}
		mImportedDoorIsHouseholdList = null;
		mImportedDoorList = null;
		mImportedResidentList = null;
		uint[] values = null;
		if (!reader.ReadBool(170418785u, out mImportedDoorIsHouseholdList) || !reader.ReadUint32(170418795u, out values) || !reader.ReadUint64(170418801u, out mImportedResidentList))
		{
			mImportedDoorIsHouseholdList = null;
			mImportedDoorList = null;
			mImportedResidentList = null;
		}
		else
		{
			mImportedDoorList = new List<ObjectGuid>();
			uint[] array = values;
			foreach (uint index in array)
			{
				mImportedDoorList.Add(objIdTable[(int)index]);
			}
		}
		if (!reader.ReadUint32(1695690031u, out var values2))
		{
			return false;
		}
		uint[] array2 = values2;
		foreach (uint num in array2)
		{
			IGameObject gameObject = GameObject.GetObject<IGameObject>(objIdTable[(int)num]);
			if (gameObject == null)
			{
				continue;
			}
			IPropertyStreamReader child = reader.GetChild(num);
			if (child != null)
			{
				bool flag;
				try
				{
					flag = gameObject.ImportContent(resKeyTable, objIdTable, child);
				}
				catch (Exception)
				{
					flag = false;
				}
				if (!flag)
				{
					gameObject.Destroy();
				}
			}
		}
		Simulator.Sleep(0u);
		EnsureLotObjects(bRecheckPlacement: true, duringLotImport: true);
		RefreshObjectCaches();
		FrontDoorCalculatedValidated = false;
		BestRouteIntoLotLocationValidated = false;
		GetFrontDoor(eFrontDoorType.kFrontDoorTypeCalculated);
		reader.ReadInt32(151081945u, out value, -1);
		if (value != -1)
		{
			Door door = GameObject.GetObject<Door>(objIdTable[value]);
			if (door != null)
			{
				SetFrontDoor(door, eFrontDoorType.kFrontDoorTypeOverride, validate: true);
			}
		}
		objIdTable.InvokePostImportCallbacks();
		if (TombRoomManager.CreateOrRemoveTombRoomManagerFromLotAsNecessary(this))
		{
			TombRoomManager.OnPostImport();
		}
		UpdateRoomMarkers();
		ISlidingBookcase[] objects = GetObjects<ISlidingBookcase>();
		ISlidingBookcase[] array3 = objects;
		foreach (ISlidingBookcase slidingBookcase in array3)
		{
			slidingBookcase.FogIfUnexplored();
		}
		ElevatorInterior.ElevatorPortalComponent.UpdateAllElevatorPortalsOnLot(this);
		if (mOnPortalPathPlanHandler != null)
		{
			Route.SetPortalLockStatus(LotId, locked: true);
			mbNeedPrivacyUpdate = true;
		}
		return true;
	}

	private void CreateNeighborActivityTimers()
	{
		if (!Sims3.SimIFace.Environment.HasEditInGameModeSwitch)
		{
			UpdateCheckMailTimer(add24: false);
			UpdateEmptyTrashTimer(add24: false);
			UpdateGardenOutsideTimer(add24: false);
		}
	}

	private void CheckMail()
	{
		if (AutonomyRestrictions.IsTotallyOffForAllSims)
		{
			return;
		}
		foreach (Sim sim in GetSims())
		{
			if (sim.IsAtHome && sim.SimDescription.TeenOrAbove && !sim.IsSelectable && sim.InteractionQueue.IsInteractionQueueEmpty())
			{
				MakeSimCheckMail(sim);
				UpdateCheckMailTimer(add24: true);
				return;
			}
		}
		float num = SimClock.Hours24;
		if (num + kMailCheckTimerIncrease > kMailCheckEndTime)
		{
			UpdateCheckMailTimer(add24: true);
		}
		else
		{
			mCheckMailTimer = AlarmManager.AddAlarm(kMailCheckTimerIncrease, TimeUnit.Hours, CheckMail, "Neighbor activity: checking mail", AlarmType.NeverPersisted, this);
		}
	}

	private void UpdateCheckMailTimer(bool add24)
	{
		DateAndTime dateAndTime = SimClock.CurrentTime();
		float num = RandomUtil.GetFloat(kMailCheckBeginTime, kMailCheckEndTime);
		float hour = dateAndTime.Hour;
		float num2 = num - hour;
		if (add24)
		{
			num2 += 24f;
		}
		mCheckMailTimer = AlarmManager.AddAlarm(num2, TimeUnit.Hours, CheckMail, "Neighbor activity: checking mail", AlarmType.NeverPersisted, this);
	}

	private void MakeSimCheckMail(Sim sim)
	{
		if (LotType != LotType.Tutorial)
		{
			Mailbox mailbox = FindMailbox();
			if (mailbox != null)
			{
				InteractionInstance instance = Mailbox.GetMail.FakeSingleton.CreateInstance(mailbox, sim, new InteractionPriority(InteractionPriorityLevel.NonCriticalNPCBehavior), isAutonomous: false, cancellableByPlayer: false);
				sim.InteractionQueue.AddAfterCheckingForDuplicates(instance);
			}
		}
	}

	private void EmptyTrash()
	{
		if (AutonomyRestrictions.IsTotallyOffForAllSims)
		{
			return;
		}
		foreach (Sim sim in GetSims())
		{
			if (sim.IsAtHome && sim.SimDescription.TeenOrAbove && !sim.IsSelectable && sim.InteractionQueue.IsInteractionQueueEmpty())
			{
				MakeSimEmptyTrash(sim);
				UpdateEmptyTrashTimer(add24: true);
				return;
			}
		}
		float num = SimClock.Hours24;
		if (num + kEmptyTrashTimerIncrease > kEmptyTrashEndTime)
		{
			UpdateEmptyTrashTimer(add24: true);
		}
		else
		{
			mEmptyTrashTimer = AlarmManager.AddAlarm(kEmptyTrashTimerIncrease, TimeUnit.Hours, EmptyTrash, "Neighbor activity: emptying trash", AlarmType.NeverPersisted, this);
		}
	}

	private void UpdateEmptyTrashTimer(bool add24)
	{
		DateAndTime dateAndTime = SimClock.CurrentTime();
		float num = RandomUtil.GetFloat(kEmptyTrashBeginTime, kEmptyTrashEndTime);
		float hour = dateAndTime.Hour;
		float num2 = num - hour;
		if (add24)
		{
			num2 += 24f;
		}
		mEmptyTrashTimer = AlarmManager.AddAlarm(num2, TimeUnit.Hours, EmptyTrash, "Neighbor activity: emptying trash", AlarmType.NeverPersisted, this);
	}

	private void MakeSimEmptyTrash(Sim sim)
	{
		if (LotType != LotType.Tutorial)
		{
			TrashcanIndoor[] objects = GetObjects<TrashcanIndoor>();
			if (objects.Length > 0)
			{
				TrashcanIndoor randomObjectFromList = RandomUtil.GetRandomObjectFromList(objects);
				InteractionInstance instance = TrashcanIndoor.EmptyTrash.FakeSingleton.CreateInstance(randomObjectFromList, sim, new InteractionPriority(InteractionPriorityLevel.NonCriticalNPCBehavior), isAutonomous: false, cancellableByPlayer: false);
				sim.InteractionQueue.AddAfterCheckingForDuplicates(instance);
			}
		}
	}

	private void GardenOutside()
	{
		if (AutonomyRestrictions.IsTotallyOffForAllSims)
		{
			return;
		}
		foreach (Sim sim in GetSims())
		{
			if (sim.IsAtHome && sim.SimDescription.TeenOrAbove && !sim.IsSelectable && sim.InteractionQueue.IsInteractionQueueEmpty() && !sim.TraitManager.HasElement(TraitNames.HatesOutdoors))
			{
				MakeSimGardenOutside(sim);
				UpdateGardenOutsideTimer(add24: true);
				return;
			}
		}
		float num = SimClock.Hours24;
		if (num + kGardenOutsideTimerIncrease > kGardenOutsideEndTime)
		{
			UpdateGardenOutsideTimer(add24: true);
		}
		else
		{
			mGardenOutsideTimer = AlarmManager.AddAlarm(kGardenOutsideTimerIncrease, TimeUnit.Hours, GardenOutside, "Neighbor activity: gardening", AlarmType.NeverPersisted, this);
		}
	}

	private void UpdateGardenOutsideTimer(bool add24)
	{
		DateAndTime dateAndTime = SimClock.CurrentTime();
		float num = RandomUtil.GetFloat(kGardenOutsideBeginTime, kGardenOutsideEndTime);
		float hour = dateAndTime.Hour;
		float num2 = num - hour;
		if (add24)
		{
			num2 += 24f;
		}
		mGardenOutsideTimer = AlarmManager.AddAlarm(num2, TimeUnit.Hours, GardenOutside, "Neighbor activity: gardening", AlarmType.NeverPersisted, this);
	}

	private void MakeSimGardenOutside(Sim sim)
	{
		if (LotType == LotType.Tutorial)
		{
			return;
		}
		Plant[] objects = GetObjects<Plant>();
		foreach (Plant plant in objects)
		{
			if (Plant.WaterTest(plant, sim))
			{
				InteractionInstance entry = Plant.WaterPlant.Singleton.CreateInstance(plant, sim, new InteractionPriority(InteractionPriorityLevel.NonCriticalNPCBehavior), isAutonomous: true, cancellableByPlayer: false);
				sim.InteractionQueue.Add(entry);
				break;
			}
		}
	}

	public bool IsBetterLocation(int bestLevel, int level)
	{
		if (level >= 0)
		{
			if (level < bestLevel || bestLevel < 0)
			{
				return true;
			}
		}
		else if (level > bestLevel)
		{
			return true;
		}
		return false;
	}

	public Door FindApartmentDoor()
	{
		int bestLevel = -10;
		Door result = null;
		Door[] objects = GetObjects<Door>();
		foreach (Door door in objects)
		{
			bool flag = false;
			int[] roomConnections = door.GetRoomConnections();
			int[] array = roomConnections;
			foreach (int num in array)
			{
				int[] array2 = roomConnections;
				foreach (int num2 in array2)
				{
					if (num != num2 && IsRoomPublic(num) != IsRoomPublic(num2) && !door.IsLocked)
					{
						flag = true;
						break;
					}
				}
				if (flag)
				{
					if (IsBetterLocation(bestLevel, door.Level))
					{
						result = door;
						bestLevel = door.Level;
					}
					break;
				}
			}
		}
		return result;
	}

	private bool PrivateBetterElevatorDoorTestCheck(ElevatorDoors elevatorDoor, ref int bestRoom, ref int bestLevel, bool skipLevelCheck, int lobbyLevel)
	{
		Vector3 slotPosition = elevatorDoor.GetSlotPosition(Slot.RoutingSlot_0);
		LotLocation location = default;
		World.GetLotLocation(slotPosition, ref location);
		if (!IsRoomPublic(location.mRoom) && (location.mLevel != lobbyLevel || skipLevelCheck))
		{
			if (IsBetterLocation(bestLevel, location.mLevel))
			{
				mBestRouteIntoLotLocation = slotPosition;
				bestRoom = location.mRoom;
				bestLevel = location.mLevel;
			}
			return true;
		}
		return false;
	}

	public void PlanRouteIntoLot(Route r, bool planToLotAsFallback, Sim actor)
	{
		if (BestRouteIntoLotLocationValidated && mBestRouteIntoLotLocation != Vector3.Invalid)
		{
			r.PlanToPointRadialRange(mBestRouteIntoLotLocation, 1f, 3f, RouteDistancePreference.PreferFurthestFromRouteDestination, RouteOrientationPreference.NoPreference, LotId, new int[1] { World.GetRoomId(mBestRouteIntoLotLocation) });
			if (r.PlanResult.Succeeded())
			{
				return;
			}
		}
		if (!BestRouteIntoLotLocationValidated)
		{
			BestRouteIntoLotLocationValidated = true;
			mBestRouteIntoLotLocation = Vector3.Invalid;
			if (HasVirtualResidentialSlots)
			{
				BuildableShell[] buildableShells = BuildableShells;
				bool skipLevelCheck = true;
				int lobbyLevel = 0;
				if (buildableShells.Length != 0)
				{
					skipLevelCheck = false;
					lobbyLevel = buildableShells[0].Level;
				}
				int bestRoom = 0;
				int bestLevel = -10;
				IPortalConnectionObject[] objects = GetObjects<IPortalConnectionObject>();
				foreach (IPortalConnectionObject portalConnectionObject in objects)
				{
					if (portalConnectionObject is ElevatorDoors || portalConnectionObject is ElevatorInterior)
					{
						continue;
					}
					bool flag = false;
					int[] roomConnections = portalConnectionObject.GetRoomConnections();
					int[] array = roomConnections;
					foreach (int num in array)
					{
						int[] array2 = roomConnections;
						foreach (int num2 in array2)
						{
							if (num != num2 && IsRoomPublic(num) != IsRoomPublic(num2) && portalConnectionObject.IsAllowedThrough(num, num2, actor) == PortalRestriction.None)
							{
								flag = true;
								break;
							}
						}
						if (flag)
						{
							break;
						}
					}
					if (!flag)
					{
						continue;
					}
					Vector3[] portalOpenings = portalConnectionObject.GetPortalOpenings();
					Vector3[] array3 = portalOpenings;
					foreach (Vector3 vector in array3)
					{
						Vector3[] array4 = portalOpenings;
						foreach (Vector3 vector2 in array4)
						{
							if (!(vector != vector2))
							{
								continue;
							}
							LotLocation location = default;
							World.GetLotLocation(vector, ref location);
							LotLocation location2 = default;
							World.GetLotLocation(vector2, ref location2);
							bool flag2 = LotLocationIsPublicResidential(location);
							bool flag3 = LotLocationIsPublicResidential(location2);
							if (flag2 == flag3)
							{
								continue;
							}
							if (flag2)
							{
								if (IsBetterLocation(bestLevel, location2.mLevel))
								{
									mBestRouteIntoLotLocation = vector2;
									bestRoom = location2.mRoom;
									bestLevel = location2.mLevel;
								}
							}
							else if (flag3 && IsBetterLocation(bestLevel, location.mLevel))
							{
								mBestRouteIntoLotLocation = vector;
								bestRoom = location.mRoom;
								bestLevel = location.mLevel;
							}
						}
					}
				}
				if (mBestRouteIntoLotLocation == Vector3.Invalid)
				{
					ElevatorDoors[] objects2 = GetObjects<ElevatorDoors>();
					if (objects2.Length > 1)
					{
						List<ElevatorDoors> list = new List<ElevatorDoors>();
						ElevatorDoors[] array5 = objects2;
						foreach (ElevatorDoors elevatorDoors in array5)
						{
							if (list.Contains(elevatorDoors))
							{
								continue;
							}
							short roomId = World.GetRoomId(elevatorDoors.GetSlotPosition(Slot.RoutingSlot_0));
							if (!IsRoomPublic(roomId))
							{
								continue;
							}
							list.Add(elevatorDoors);
							ElevatorDoors elevatorDoors2 = elevatorDoors;
							while (elevatorDoors2.InteriorObj.ElevatorInteriorAbove != null)
							{
								elevatorDoors2 = elevatorDoors2.InteriorObj.ElevatorInteriorAbove.DoorsObj;
								if (list.Contains(elevatorDoors2))
								{
									break;
								}
								list.Add(elevatorDoors2);
								if ((mBestRouteIntoLotLocation != Vector3.Invalid && elevatorDoors2.Level > bestLevel && bestLevel >= 0) || PrivateBetterElevatorDoorTestCheck(elevatorDoors2, ref bestRoom, ref bestLevel, skipLevelCheck, lobbyLevel))
								{
									break;
								}
							}
							elevatorDoors2 = elevatorDoors;
							while (elevatorDoors2.InteriorObj.ElevatorInteriorBelow != null)
							{
								elevatorDoors2 = elevatorDoors2.InteriorObj.ElevatorInteriorBelow.DoorsObj;
								if (list.Contains(elevatorDoors2))
								{
									break;
								}
								list.Add(elevatorDoors2);
								if (mBestRouteIntoLotLocation != Vector3.Invalid && elevatorDoors2.Level < 0 && bestLevel >= 0)
								{
									break;
								}
								PrivateBetterElevatorDoorTestCheck(elevatorDoors2, ref bestRoom, ref bestLevel, skipLevelCheck, lobbyLevel);
							}
						}
					}
				}
				if (mBestRouteIntoLotLocation != Vector3.Invalid)
				{
					r.PlanToPointRadialRange(mBestRouteIntoLotLocation, 1f, 3f, RouteDistancePreference.PreferFurthestFromRouteDestination, RouteOrientationPreference.NoPreference, LotId, new int[1] { bestRoom });
					if (r.PlanResult.Succeeded())
					{
						return;
					}
					mBestRouteIntoLotLocation = Vector3.Invalid;
				}
			}
			Door door = FindFrontDoor();
			if (door != null)
			{
				Slot[] routingSlots = door.GetRoutingSlots();
				Slot[] array6 = routingSlots;
				foreach (Slot slotName in array6)
				{
					Vector3 slotPosition = door.GetSlotPosition(slotName);
					LotLocation location3 = default;
					World.GetLotLocation(slotPosition, ref location3);
					if (!LotManager.RoomIdIsOutside(location3.mRoom))
					{
						mBestRouteIntoLotLocation = slotPosition;
						r.PlanToPointRadius(mBestRouteIntoLotLocation, 2f, RouteOrientationPreference.NoPreference, LotId, new int[1] { location3.mRoom });
						if (r.PlanResult.Succeeded())
						{
							return;
						}
						mBestRouteIntoLotLocation = Vector3.Invalid;
						break;
					}
				}
			}
		}
		r.SetValidRooms(LotId, null);
		RouteDistancePreference preference = RouteDistancePreference.PreferNearestToRouteOrigin;
		float[] array7 = new float[2] { kMailboxRouteMin, kMailboxRouteMax };
		if (actor.IsHorse)
		{
			preference = RouteDistancePreference.PreferFurthestFromRouteOrigin;
			array7[0] = kMailboxHorseRouteMin;
			array7[1] = kMailboxHorseRouteMax;
		}
		PlanToMailbox(r, array7[0], array7[1], preference);
		if (planToLotAsFallback && !r.PlanResult.Succeeded())
		{
			r.SetValidRooms(LotId, null);
			PlanToLotEx(r);
		}
	}

	public bool IsNeighborOfPlayer()
	{
		return PlayerNeighbors.Contains(LotId);
	}

	public static void UpdatePlayerNeighbors()
	{
		Lot lot = null;
		if (Sim.ActiveActor != null)
		{
			lot = Sim.ActiveActor.LotHome;
		}
		if (lot == null)
		{
			return;
		}
		PlayerNeighbors.Clear();
		List<NearbyLot> list = new List<NearbyLot>();
		foreach (Lot allLot in LotManager.AllLots)
		{
			if (allLot != lot && allLot.Household != null && allLot.Household.NumMembers > 0)
			{
				float distanceToObject = allLot.GetDistanceToObject(lot);
				NearbyLot item = new NearbyLot(allLot, distanceToObject);
				list.Add(item);
			}
		}
		list.Sort();
		for (int i = 0; i < list.Count && i < kNumPlayerNeighborHouseholds; i++)
		{
			PlayerNeighbors.Add(list[i].Lot.LotId);
		}
	}

	public override ThumbnailKey GetThumbnailKey()
	{
		if (IsResidentialLot)
		{
			ulong inst = ResourceUtils.HashString64("hud_interactions_ringbell");
			return new ThumbnailKey(new ResourceKey(inst, 796721156u, 0u), ThumbnailSize.Medium);
		}
		if (IsCommunityLot)
		{
			MetaAutonomyTuning tuning = MetaAutonomyManager.GetTuning(GetMetaAutonomyVenueType());
			if (tuning != null && tuning.IconKey != ResourceKey.kInvalidResourceKey)
			{
				return new ThumbnailKey(tuning.IconKey, ThumbnailSize.Medium);
			}
			return new ThumbnailKey(ResourceKey.CreatePNGKey("hud_interactions_gohere", 0u), ThumbnailSize.Medium);
		}
		return default;
	}

	public bool IsMeteorFallingOnLot()
	{
		Meteor[] objects = Queries.GetObjects<Meteor>(this);
		if (objects.Length > 0)
		{
			return true;
		}
		return false;
	}

	public bool IsFireOnLot()
	{
		if (FireManager != null && !FireManager.NoFire)
		{
			return true;
		}
		foreach (Sim mSim in mSims)
		{
			if (FirefighterSituation.IsSimOnFire(mSim))
			{
				return true;
			}
		}
		return false;
	}

	internal void RemoveAllFires()
	{
		FireManager.RemoveAllFires();
		foreach (Sim mSim in mSims)
		{
			FirefighterSituation.PutFireOnSimOut(mSim);
		}
	}

	public string GetHoursOfOperation()
	{
		if (!IsCommunityLot)
		{
			return string.Empty;
		}
		float openHour = 0f;
		float closingHour = 0f;
		MetaAutonomyTuning tuning = MetaAutonomyManager.GetTuning(GetMetaAutonomyVenueType());
		if (Bartending.TryGetHoursOfOperationExtended(this, ref openHour, ref closingHour) || (tuning != null && tuning.TryGetHoursOfOperation(ref openHour, ref closingHour)))
		{
			string text = "VenueTooltip";
			return Localization.LocalizeString("Gameplay/Skills/Bartending:" + text, openHour, closingHour);
		}
		if (GetMetaAutonomyType == MetaAutonomyType.FestivalLot && GetMetaAutonomyVenueType() != MetaAutonomyVenueType.ConstructionFestival && tuning.HasHours())
		{
			return Localization.LocalizeString("Gameplay/Lots/FestivalLot:HoursString", tuning.HourOpen, tuning.HourClose);
		}
		return string.Empty;
	}

	public bool GetHoursOfOperation(ref float openHour, ref float closingHour)
	{
		MetaAutonomyTuning tuning = MetaAutonomyManager.GetTuning(GetMetaAutonomyVenueType());
		if (Bartending.TryGetHoursOfOperationExtended(this, ref openHour, ref closingHour) || (tuning != null && tuning.TryGetHoursOfOperation(ref openHour, ref closingHour)))
		{
			return true;
		}
		return false;
	}

	public bool IsOpenVenue()
	{
		return IsOpenVenue(SimClock.HoursPassedOfDay);
	}

	public bool IsOpenVenue(float currentTime)
	{
		if (!IsCommunityLot)
		{
			return false;
		}
		float openHour = 0f;
		float closingHour = 0f;
		if (GetHoursOfOperation(ref openHour, ref closingHour) && !SimClock.IsTimeBetweenTimes(currentTime, openHour, closingHour))
		{
			return false;
		}
		if (CommercialLotSubType == CommercialLotSubType.kEP6_BigShow)
		{
			Gig scheduledGigForToday = GetScheduledGigForToday();
			if (scheduledGigForToday != null)
			{
				return SimClock.HoursUntil(scheduledGigForToday.StartTime) <= Gig.kHoursBeforeGigToPullAudience;
			}
			return false;
		}
		return true;
	}

	public static void ValidateFollowers(List<Sim> followers)
	{
		if (followers == null)
		{
			return;
		}
		int num = 0;
		while (num < followers.Count)
		{
			if (followers[num].HasBeenDestroyed)
			{
				followers.RemoveAt(num);
			}
			else
			{
				num++;
			}
		}
	}

	private static void UpdatePresetLevel(ulong lotId, int level)
	{
		LotManager.GetLot(lotId)?.SetDisplayLevel(level);
	}

	public static void UpdateHouseboats()
	{
		if (GameUtils.IsInstalled(ProductVersion.EP10))
		{
			return;
		}
		List<Lot> list = new List<Lot>(LotManager.Lots);
		foreach (Lot item in list)
		{
			if (!item.IsHouseboatLot())
			{
				continue;
			}
			item.UnparentFromHouseboat();
			Household household = item.Household;
			MoveOrEvictHouse(household);
			HouseboatUninstallHelper houseboatUninstallHelper = new HouseboatUninstallHelper();
			houseboatUninstallHelper.Sims = new List<ulong>();
			foreach (Sim sim in item.GetSims())
			{
				houseboatUninstallHelper.Sims.Add(sim.SimDescription.SimDescriptionId);
			}
			houseboatUninstallHelper.HouseholdId = household.HouseholdId;
			AlarmHandle handle = AlarmManager.Global.AddAlarm(0f, TimeUnit.Seconds, houseboatUninstallHelper.DoHouseboatUninstallBehavior, "DoHouseboatUninstallBehavior", AlarmType.AlwaysPersisted, household);
			AlarmManager.Global.AlarmWillYield(handle);
			World.DeleteHouseboatLot(item.LotId);
		}
	}

	private static void MoveOrEvictHouse(Household house)
	{
		if (house == null)
		{
			return;
		}
		house.MoveOut();
		if (!house.IsActive)
		{
			return;
		}
		List<Lot> list = new List<Lot>();
		List<Lot> list2 = new List<Lot>();
		foreach (Lot allLotsWithoutCommonException in LotManager.AllLotsWithoutCommonExceptions)
		{
			if (allLotsWithoutCommonException.IsResidentialLot)
			{
				if (allLotsWithoutCommonException.Household == null)
				{
					list.Add(allLotsWithoutCommonException);
				}
				else
				{
					list2.Add(allLotsWithoutCommonException);
				}
			}
		}
		if (list.Count > 0)
		{
			List<LotComparator> list3 = new List<LotComparator>(list.Count);
			foreach (Lot item3 in list)
			{
				LotComparator item = new LotComparator(item3, Queries.CountObjects<IGameObject>(item3));
				list3.Add(item);
			}
			list3.Sort();
			Lot mLot = list3[0].mLot;
			mLot.MoveIn(house);
			Simulator.AddObject(new OneShotFunctionWithParams(NotifyHouseboatUninstall, "Ui/Tooltip/GameEntry/HouseboatSave:FamilyMoved"));
		}
		else
		{
			if (list2.Count <= 0)
			{
				return;
			}
			List<LotComparator> list4 = new List<LotComparator>(list2.Count);
			foreach (Lot item4 in list2)
			{
				uint num = 0u;
				foreach (SimDescription allSimDescription in house.AllSimDescriptions)
				{
					foreach (SimDescription allSimDescription2 in item4.Household.AllSimDescriptions)
					{
						Relationship relationship = Relationship.Get(allSimDescription, allSimDescription2, createIfNone: false);
						if (relationship != null && relationship.AreFriendsOrRomantic())
						{
							num++;
						}
					}
				}
				LotComparator item2 = new LotComparator(item4, num);
				list4.Add(item2);
			}
			list4.Sort();
			Lot mLot2 = list4[list4.Count - 1].mLot;
			mLot2.MoveOut(mLot2.Household);
			mLot2.MoveIn(house);
			Simulator.AddObject(new OneShotFunctionWithParams(NotifyHouseboatUninstall, "Ui/Tooltip/GameEntry/HouseboatSave:FamilyMoved"));
		}
	}

	private static void NotifyHouseboatUninstall(object param)
	{
		string titleText = Localization.LocalizeString(false, param as string);
		StyledNotification.Format format = new StyledNotification.Format(titleText, StyledNotification.NotificationStyle.kGameMessagePositive);
		StyledNotification.Show(format);
	}

	private IGameObject EnsureHouseboatJigOnLot(bool isHouseboatLot)
	{
		HouseboatJig[] objects = GetObjects<HouseboatJig>();
		if (!isHouseboatLot)
		{
			HouseboatJig[] array = objects;
			foreach (HouseboatJig houseboatJig in array)
			{
				houseboatJig.Destroy();
			}
			return null;
		}
		bool flag = false;
		IGameObject gameObject = null;
		if (objects.Length > 0)
		{
			gameObject = objects[0];
			for (int j = 1; j < objects.Length; j++)
			{
				objects[j].Destroy();
			}
		}
		else
		{
			gameObject = GlobalFunctions.CreateObjectOutOfWorld("houseboatPortal_jig", ProductVersion.EP10);
			flag = true;
		}
		Vector3 position = WorldToLotTransform.InverseTransformPoint(HouseboatJig.kLotPosition);
		Vector3 forward = WorldToLotTransform.InverseTransformVector(HouseboatJig.kLotForward);
		gameObject.SetPosition(position);
		gameObject.SetForward(forward);
		gameObject.SetHiddenFlags(HiddenFlags.Model);
		gameObject.AddToWorld();
		if (flag)
		{
			return gameObject;
		}
		return null;
	}

	public HouseboatJig GetHouseboatJig()
	{
		HouseboatJig[] objects = GetObjects<HouseboatJig>();
		if (objects.Length > 0)
		{
			return objects[0];
		}
		return null;
	}

	public bool IsHouseboatLot()
	{
		return mbIsEP10HouseboatLot;
	}

	public bool IsParentedToHouseboat()
	{
		return mSavedData.mHouseboatParent != ObjectGuid.InvalidObjectGuid;
	}

	public void ParentToHouseboat(Houseboat houseboat)
	{
		mSavedData.mHouseboatParent = houseboat.ObjectId;
		World.ParentLotToHouseboat(LotId, mSavedData.mHouseboatParent);
		UpdateCachedCost();
	}

	public void UnparentFromHouseboat()
	{
		mSavedData.mHouseboatParent = ObjectGuid.InvalidObjectGuid;
		World.ParentLotToHouseboat(LotId, ObjectGuid.InvalidObjectGuid);
		UpdateCachedCost();
	}

	public Houseboat GetHouseboat()
	{
		if (mSavedData.mHouseboatParent == ObjectGuid.InvalidObjectGuid)
		{
			return null;
		}
		return GameObject.GetObject<Houseboat>(mSavedData.mHouseboatParent);
	}

	public ObjectGuid GetHouseboatObjectGuid()
	{
		return mSavedData.mHouseboatParent;
	}

	public HouseboatSize GetHouseboatSize()
	{
		return GetHouseboat()?.Size ?? HouseboatSize.None;
	}

	public Gangway GetGangway()
	{
		if (!IsPortLot())
		{
			return null;
		}
		Gangway[] objects = GetObjects<Gangway>();
		return (objects.Length == 0) ? null : objects[0];
	}

	public Houseboat GetPortHouseboat()
	{
		return GetGangway()?.GetHouseboat();
	}

	public bool IsPortLot()
	{
		return CommercialLotSubType == CommercialLotSubType.kEP10_Port;
	}

	public bool IsUnoccupiedPortLot()
	{
		Gangway gangway = GetGangway();
		if (gangway == null || gangway.GetHouseboat() != null)
		{
			return false;
		}
		return true;
	}

	public void AddTriggerVolumeCallback(GameObject gameObject, uint footprintHash, TriggerVolumeCallback triggerVolumeCallback)
	{
		TriggerVolumeInfo triggerVolumeInfo = new TriggerVolumeInfo();
		triggerVolumeInfo.GameObject = gameObject;
		triggerVolumeInfo.Footprint = footprintHash;
		triggerVolumeInfo.TriggerVolumeCallback = triggerVolumeCallback;
		mTriggerVolumeCallbacks.Add(triggerVolumeInfo);
		if (mTriggerVolumeAlarmHandle == AlarmHandle.kInvalidHandle)
		{
			SetupTriggerVolumeTimer();
		}
	}

	public void RemoveTriggerVolumeCallback(GameObject gameObject, TriggerVolumeCallback triggerVolumeCallback)
	{
		for (int i = 0; i < mTriggerVolumeCallbacks.Count; i++)
		{
			if (mTriggerVolumeCallbacks[i].GameObject == gameObject && mTriggerVolumeCallbacks[i].TriggerVolumeCallback == triggerVolumeCallback)
			{
				mTriggerVolumeCallbacks.RemoveAt(i);
				break;
			}
		}
		if (mTriggerVolumeCallbacks.Count == 0)
		{
			DeleteTriggerVolumeTimer();
		}
	}

	public void RunTriggerVolumeCallbacks()
	{
		int count = mSims.Count;
		if (count == 0 || mTriggerVolumeCallbacks.Count == 0)
		{
			return;
		}
		Sim[] array = mSims.ToArray();
		ulong[] array2 = new ulong[count];
		for (int i = 0; i < count; i++)
		{
			array2[i] = array[i].ObjectId.mValue;
		}
		TriggerVolumeInfo[] array3 = mTriggerVolumeCallbacks.ToArray();
		TriggerVolumeInfo[] array4 = array3;
		foreach (TriggerVolumeInfo triggerVolumeInfo in array4)
		{
			ObjectGuid objectId = triggerVolumeInfo.GameObject.ObjectId;
			int[] results = null;
			if (World.ObjectFootprintContainsPoints(objectId, triggerVolumeInfo.Footprint, array2, ref results))
			{
				int num = results.Length;
				for (int k = 0; k < num; k++)
				{
					triggerVolumeInfo.TriggerVolumeCallback(array[results[k]]);
				}
			}
		}
	}

	private void SetupTriggerVolumeTimer()
	{
		mTriggerVolumeAlarmHandle = AlarmManager.AddAlarmRepeating(0.1f, TimeUnit.Minutes, RunTriggerVolumeCallbacks, 0.1f, TimeUnit.Minutes, "Trigger Volume Alarm", AlarmType.NeverPersisted, null);
	}

	private void DeleteTriggerVolumeTimer()
	{
		AlarmManager.RemoveAlarm(mTriggerVolumeAlarmHandle);
		mTriggerVolumeAlarmHandle = AlarmHandle.kInvalidHandle;
	}

	public MapTag CreateMapTag(Sim simOwner)
	{
		if (this == simOwner.LotHome)
		{
			return new HomeLotMapTag(this, simOwner);
		}
		if (IsCommunityLot)
		{
			if (CommercialLotSubType == CommercialLotSubType.kEP10_Diving)
			{
				return new DivingLotMapTag(this, simOwner);
			}
			switch (GetMetaAutonomyType)
			{
			case MetaAutonomyType.MiscellaneousExpectingPeople:
			case MetaAutonomyType.MiscellaneousEmpty:
				if (CountObjects<GameObject>() == 0)
				{
					return null;
				}
				break;
			}
			return new VenueMapTag(this, simOwner);
		}
		if (IsReservedForPlayer)
		{
			return new OwnedLocationLotMapTag(this, simOwner);
		}
		NpcParty npcParty = NpcParty.TryGetNpcPartyOnLot(this);
		if (npcParty != null)
		{
			return new NpcPartyMapTag(npcParty, simOwner);
		}
		if (IsDormitoryLot)
		{
			return new DormitoryMapTag(this, simOwner);
		}
		if (IsApartmentLot)
		{
			return new ApartmentMapTag(this, simOwner);
		}
		if (IsFutureDescendantLot)
		{
			return new DescendantMapTag(this, simOwner);
		}
		if (ResidentialLotSubType == ResidentialLotSubType.kEP1_PlayerOwnable)
		{
			return new OwnedLocationLotMapTag(this, simOwner);
		}
		return new NeighborLotMapTag(this, simOwner);
	}
}
