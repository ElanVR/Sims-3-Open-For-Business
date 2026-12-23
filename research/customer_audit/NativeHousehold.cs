using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Academics;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.ActorSystems.Children;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.ChildAndTeenUpdates;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.MapTags;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Gardening;
using Sims3.Gameplay.Objects.Vehicles;
using Sims3.Gameplay.Opportunities;
using Sims3.Gameplay.RealEstate;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.TimeTravel;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.Visa;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;
using Sims3.UI.CAS;
using Sims3.UI.Controller;

namespace Sims3.Gameplay.CAS
{
	[Persistable]
	public class Household : ScriptObject, IPersistGroupAffinity, IExportableContent, IHasLotHome, IPersistPostLoad, IAlarmOwner
	{
		public struct Member
		{
			public static readonly Member Empty = new Member(null, null);

			public SimDescription mSimDescription;

			public IActor mActor;

			public Member(SimDescription simDescription, IActor actor)
			{
				mSimDescription = simDescription;
				mActor = actor;
			}
		}

		[Persistable]
		public class Members : IExportableContent
		{
			private const uint kHashSimDescriptionCount = 3921240069u;

			private List<SimDescription> mAllSimDescriptions = new List<SimDescription>(10);

			private List<SimDescription> mSimDescriptions = new List<SimDescription>(8);

			private List<SimDescription> mPetSimDescriptions = new List<SimDescription>(6);

			public int Count
			{
				get
				{
					return mAllSimDescriptions.Count;
				}
			}

			public int PetCount
			{
				get
				{
					return mPetSimDescriptions.Count;
				}
			}

			public List<SimDescription> AllSimDescriptionList
			{
				get
				{
					return mAllSimDescriptions;
				}
			}

			public List<SimDescription> SimDescriptionList
			{
				get
				{
					return mSimDescriptions;
				}
			}

			public List<SimDescription> PetSimDescriptionList
			{
				get
				{
					return mPetSimDescriptions;
				}
			}

			public List<Sim> ActorList
			{
				get
				{
					return GetActorsOfType(CASAGSAvailabilityFlags.AllAnimalsMask | CASAGSAvailabilityFlags.HumanAgeMask);
				}
			}

			public List<Sim> SimList
			{
				get
				{
					return GetActorsOfType(CASAGSAvailabilityFlags.HumanAgeMask);
				}
			}

			public List<Sim> PetList
			{
				get
				{
					return GetActorsOfType(CASAGSAvailabilityFlags.AllAnimalsMask);
				}
			}

			public Member this[int index]
			{
				get
				{
					if (index >= 0 && index < mAllSimDescriptions.Count)
					{
						SimDescription simDescription = mAllSimDescriptions[index];
						return new Member(simDescription, simDescription.CreatedSim);
					}
					return Member.Empty;
				}
			}

			public SimDescription this[IActor actor]
			{
				get
				{
					foreach (SimDescription mAllSimDescription in mAllSimDescriptions)
					{
						if (mAllSimDescription.CreatedSim == actor)
						{
							return mAllSimDescription;
						}
					}
					return null;
				}
			}

			public List<Sim> GetActorsOfType(CASAGSAvailabilityFlags type)
			{
				List<SimDescription> prunedSimDescriptionList = GetPrunedSimDescriptionList(type);
				List<Sim> list = new List<Sim>();
				foreach (SimDescription item in prunedSimDescriptionList)
				{
					if (item.HasSameCASAGSFlags(type))
					{
						Sim createdSim = item.CreatedSim;
						if (createdSim != null)
						{
							list.Add(createdSim);
						}
					}
				}
				return list;
			}

			public List<SimDescription> GetSimDescriptionsOfType(CASAGSAvailabilityFlags type)
			{
				List<SimDescription> prunedSimDescriptionList = GetPrunedSimDescriptionList(type);
				List<SimDescription> list = new List<SimDescription>();
				foreach (SimDescription item in prunedSimDescriptionList)
				{
					if (item.HasSameCASAGSFlags(type))
					{
						list.Add(item);
					}
				}
				return list;
			}

			private List<SimDescription> GetPrunedSimDescriptionList(CASAGSAvailabilityFlags type)
			{
				List<SimDescription> list = new List<SimDescription>();
				if ((type & CASAGSAvailabilityFlags.HumanAgeMask) != 0)
				{
					list.AddRange(mSimDescriptions);
				}
				if ((type & CASAGSAvailabilityFlags.AllAnimalsMask) != 0)
				{
					list.AddRange(mPetSimDescriptions);
				}
				return list;
			}

			public override string ToString()
			{
				return string.Format("{0:d} members, {1:d} active", Count, GetInstancedSimsCount());
			}

			public int GetInstancedSimsCount()
			{
				int num = 0;
				foreach (SimDescription mAllSimDescription in mAllSimDescriptions)
				{
					if (mAllSimDescription != null && mAllSimDescription.CreatedSim != null)
					{
						num++;
					}
				}
				return num;
			}

			public SimDescription GetSimDescriptionFromId(ulong id)
			{
				foreach (SimDescription mAllSimDescription in mAllSimDescriptions)
				{
					if (id == mAllSimDescription.SimDescriptionId)
					{
						return mAllSimDescription;
					}
				}
				return null;
			}

			public void Update()
			{
				List<SimDescription> list = new List<SimDescription>();
				List<SimDescription> list2 = new List<SimDescription>();
				foreach (SimDescription mSimDescription in mSimDescriptions)
				{
					if (!mSimDescription.IsHuman)
					{
						list.Add(mSimDescription);
					}
				}
				foreach (SimDescription mPetSimDescription in mPetSimDescriptions)
				{
					if (mPetSimDescription.IsHuman)
					{
						list2.Add(mPetSimDescription);
					}
				}
				foreach (SimDescription item in list)
				{
					mSimDescriptions.Remove(item);
					mPetSimDescriptions.Add(item);
				}
				foreach (SimDescription item2 in list2)
				{
					mSimDescriptions.Add(item2);
					mPetSimDescriptions.Remove(item2);
				}
			}

			public bool Add(SimDescription simDescription, IActor actor)
			{
				int num = mAllSimDescriptions.IndexOf(simDescription);
				if (num < 0)
				{
					mAllSimDescriptions.Add(simDescription);
					if (simDescription.IsHuman)
					{
						mSimDescriptions.Add(simDescription);
					}
					else
					{
						mPetSimDescriptions.Add(simDescription);
					}
					return true;
				}
				return false;
			}

			public bool RemoveAt(int index)
			{
				if (index >= 0 && index < mAllSimDescriptions.Count)
				{
					SimDescription item = mAllSimDescriptions[index];
					mSimDescriptions.Remove(item);
					mPetSimDescriptions.Remove(item);
					mAllSimDescriptions.RemoveAt(index);
					return true;
				}
				return false;
			}

			public bool Remove(SimDescription simDescription)
			{
				return RemoveAt(mAllSimDescriptions.IndexOf(simDescription));
			}

			public void DisposeEachMember()
			{
				while (mAllSimDescriptions.Count > 0)
				{
					SimDescription simDescription = mAllSimDescriptions[0];
					mSimDescriptions.Remove(simDescription);
					mPetSimDescriptions.Remove(simDescription);
					mAllSimDescriptions.Remove(simDescription);
					simDescription.Dispose();
				}
			}

			public void PostLoadFixup()
			{
				if (mAllSimDescriptions.Count == 0 && mSimDescriptions.Count > 0)
				{
					mAllSimDescriptions.AddRange(mSimDescriptions);
				}
			}

			public bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
			{
				writer.WriteInt32(3921240069u, Count);
				uint num = 0u;
				foreach (SimDescription allSimDescription in AllSimDescriptionList)
				{
					IPropertyStreamWriter writer2 = writer.CreateChild(num++);
					allSimDescription.ExportContent(resKeyTable, objIdTable, writer2);
					writer.CommitChild();
					writer2 = null;
				}
				return true;
			}

			public bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
			{
				mAllSimDescriptions.Clear();
				try
				{
					sRemapSimDescriptionIdsOnImport = !IsTravelImport;
					int value;
					reader.ReadInt32(3921240069u, out value, 0);
					for (uint num = 0u; num < value; num++)
					{
						IPropertyStreamReader child = reader.GetChild(num);
						SimDescription simDescription = new SimDescription();
						if (simDescription.ImportContent(resKeyTable, objIdTable, child))
						{
							Add(simDescription, simDescription.CreatedSim);
						}
					}
				}
				finally
				{
					sRemapSimDescriptionIdsOnImport = false;
				}
				return true;
			}
		}

		[Persistable(false)]
		public delegate void FamilyFundsChangedCallback(int oldFunds, int newFunds);

		[Persistable(false)]
		public delegate void HouseholdSimsChangedCallback(HouseholdEvent householdEvent, IActor member, Household oldHousehold);

		[Persistable(false)]
		public delegate void AncientCoinCountChangedCallback(int oldFunds, int newFunds);

		[Persistable]
		public class ReportCardHelper
		{
			private Dictionary<ulong, AcademicsUtility.AcademicGrade> termGPAs;

			public ReportCardHelper()
			{
				termGPAs = new Dictionary<ulong, AcademicsUtility.AcademicGrade>(8);
			}

			public void AddGPA(ulong simDescriptionId, AcademicsUtility.AcademicGrade grade)
			{
				termGPAs.Add(simDescriptionId, grade);
			}

			public void ReportCardArrives()
			{
				foreach (SimDescription simDescription in ActiveHousehold.SimDescriptions)
				{
					if (simDescription.IsHuman && simDescription.CreatedSim != null)
					{
						Sim.ReceiveReportCard receiveReportCard = Sim.ReceiveReportCard.Singleton.CreateInstance(simDescription.CreatedSim, simDescription.CreatedSim, new InteractionPriority(InteractionPriorityLevel.UserDirected), false, true) as Sim.ReceiveReportCard;
						receiveReportCard.SetTermGPAs(termGPAs);
						simDescription.CreatedSim.InteractionQueue.AddNext(receiveReportCard);
					}
				}
			}
		}

		public const int kMaxFunds = 99999999;

		public const int kMembersMax = 10;

		public const int kMaxSimMembers = 8;

		public const int kMaxPetMembers = 6;

		private const int kMaxMoneySavedIndex = 3;

		private const uint kHashFamilyName = 1357107804u;

		private const uint kHashFamilyFunds = 867787827u;

		private const uint kHashMembers = 2449095374u;

		private const uint kHashNumRelationships = 308660384u;

		private const uint kHashRelationships = 2706303414u;

		private const uint kHashCurrentSimDescId = 3385230853u;

		private const uint kHashOtherSimDescId = 3205132738u;

		private const uint kHashBioText = 3647669240u;

		private const uint kHashExportTime = 1669643236u;

		private const uint kHashLifetimeHappinessNotificationShown = 571722353u;

		private const uint kHashUniqueObjectsObtained = 1193523264u;

		private const uint kHashUnpaidBills = 145720536u;

		private const uint kHashLotHomeWorth = 3338514733u;

		private const uint kAncientCoinCountKey = 141731785u;

		private const uint kKeystonePanelsCountKey = 129814813u;

		private const uint kKeystonePanelsKeyKey = 146578516u;

		private const uint kKeystonePanelsValueKey = 163369191u;

		private const uint kCompletedHouseholdOpportunities = 149611345u;

		private const uint kMoneySaved = 149611346u;

		private const uint kWardrobeCASParts = 153835052u;

		private const uint kServiceUniforms = 156333552u;

		public static bool IsTravelImport = false;

		[PersistableStatic]
		private static Household sTouristHousehold;

		[PersistableStatic]
		private static Household sNpcHousehold;

		[PersistableStatic]
		private static Household sPreviousTravelerHousehold;

		[PersistableStatic]
		private static Household sPetHousehold;

		[PersistableStatic]
		private static Household sAlienHousehold;

		[PersistableStatic]
		private static Household sMermaidHousehold;

		[PersistableStatic]
		private static Household sServobotHousehold;

		[PersistableStatic]
		private static ulong sHouseholdIdCounter = 1uL;

		public static List<Household> sHouseholdList = new List<Household>();

		private static List<Household> sHouseholdToDeleteList = new List<Household>();

		private static DateAndTime sTimeFundsOverflowTnsShow = default(DateAndTime);

		[PersistableStatic]
		private static RoommateManager sRoommateManager = null;

		[PersistableStatic]
		public static PairedListDictionary<ulong, DivingLotMapTag.DiveLotMapTagData> sHighlightedDiveLots = null;

		private ulong mHouseholdId;

		[Persistable]
		public uint mHouseholdTelemetryId = (uint)(4294967295.0 * RandomUtil.GetDouble(0.0, 1.0));

		[PersistableStatic(true)]
		public static List<ulong> mDirtyNameSimIds = new List<ulong>();

		[Persistable(false)]
		private bool mbInited;

		private Members mMembers = new Members();

		private string mName;

		private string mBioText = "";

		[Persistable(false)]
		private Lot mLotHome;

		[Persistable(false)]
		private Lot mVirtualLotHome;

		private int mLotHomeWorth;

		private ulong mLotId;

		private ulong mVirtualLotId;

		private int mFamilyFunds;

		public int mUnpaidBills;

		private int mDelinquentFunds;

		public string DoorbellSound;

		private SharedFridgeInventory mSharedFridgeInventory;

		private SharedFamilyInventory mSharedFamilyInventory;

		private DateTime mExportTime = DateTime.Now;

		private List<Lot> mGreetedLots = new List<Lot>();

		private Dictionary<ulong, List<ObjectGuid>> mSimsGreetedOnLot = new Dictionary<ulong, List<ObjectGuid>>();

		public List<GameObject> ComeAndSeeOutOfWorldObjects = new List<GameObject>();

		private CaregiverRoutingMonitor CaregiverRoutingMonitor;

		private Dictionary<Lot, CaregiverRoutingMonitor> mCaregiverRoutingMonitors;

		public bool AutoBabysitter;

		private bool mbHouseholdUnderSocialServiceWatch;

		private AlarmHandle mSocialWorkerTrigger = AlarmHandle.kInvalidHandle;

		private AlarmHandle mRepomanTrigger = AlarmHandle.kInvalidHandle;

		private AlarmHandle mParentFreeVacationTrigger = AlarmHandle.kInvalidHandle;

		private bool mbLifetimeHappinessNotificationShown;

		private int mAncientCoinCount;

		public UniqueObjectKey UniqueObjectsObtained;

		private uint[] mMoneySaved = new uint[3];

		private List<ulong> mWardrobeCasParts = new List<ulong>();

		private ServiceType mServiceUniforms;

		private bool mOwnedMapToTheStars;

		public DateAndTime LastChildFieldTripRequestDate = new DateAndTime(0L);

		public DateAndTime LastTeenFieldTripRequestDate = new DateAndTime(0L);

		private Dictionary<ulong, bool> mCompletedHouseholdOpportunities = new Dictionary<ulong, bool>();

		private RealEstateManager mRealEstateManager;

		private PairedListDictionary<ulong, DateAndTime> mPetAddedToHousehold;

		private bool mHasShownSUATMessage;

		[Tunable]
		[TunableComment("The starting funds for a household")]
		private static int kInitialFamilyFunds = 5000;

		[Tunable]
		[TunableComment("The minimum funds for a household")]
		private static int kMinFamilyFunds = 500;

		[TunableComment("Sims start worrying about lack of money when funds get below this value")]
		[Tunable]
		private static int kWorryinglyLowFamilyFunds = 500;

		[Tunable]
		[TunableComment("Others start gossiping about how much money a Sim has when funds get above this value")]
		private static int kImpressivelyHighFamilyFunds = 4000;

		[TunableComment("How many servings of level 0 ingredients each fridge gets on startup, or when the active household changes.")]
		[Tunable]
		public static int kNumServingsOnStartup = 3;

		[TunableComment("Once we have shown a TNS saying that you need to take care of the kids, we wait for this duration and then check for the motive levels of all the kids. Units: Sim Hours. Positive float. Initial GPE Default: 4.")]
		[Tunable]
		private static float kHoursToCheckForSocialWorkerTrigger = 4f;

		[TunableComment("Repoman was interrupted (e.g. due to fire). We re-trigger repoman in this many sim hours after he leaves. Units: Sim Hours. Positive float. Initial GPE Default: 24.")]
		[Tunable]
		private static float kHoursReTriggerRepoman = 24f;

		[TunableComment("Range:  0+  Description:  The time, in Sim minutes, after which the On Vacation event is sent")]
		[Tunable]
		private static float kOnVacationTriggerTime = 10f;

		[TunableComment("Range:  0+  Description:  The cooldown time, in Sim minutes, for the family funds overlow TNS")]
		[Tunable]
		private static float kFundsOverflowTnsCooldownTime = 1440f;

		[Tunable]
		[TunableComment("Weight penalty for each virtual slot filled on a lot when looking for a buildable shell to place a household")]
		private static float kVirtualHomeAssignmentWeightPenaltyPerSlotFilled = 1f;

		[Tunable]
		[TunableComment("Weight penalty for each location out of order (family funds vs. lot cost) when looking for a buildable shell to place a household")]
		private static float kVirtualHomeAssignmentWeightPenaltyPerOrderOffofFamilyFundsOrder = 1f;

		[TunableComment("Range:  Minutes  Description:  If another pet gets added to the household within this tunable amount of time : Default 2 then they are considered litter mates")]
		[Tunable]
		private static float kMinutesToBeConsideredLitterMates = 2f;

		[Tunable]
		[TunableComment("Time (in sim hours) when the Tutorial for At University to be triggered")]
		private static float kTimeAtUnivTutorial = 14f;

		[Tunable]
		[TunableComment("Time (in sim hours) when the Tutorial for Dorms to be triggered")]
		private static float kTimeDormsTutorial = 14f;

		[Tunable]
		[TunableComment("Hour at which report card will arrive")]
		private static float kWhenReportCardArrives = 8f;

		[TunableComment("Hour at which the one day left TNS appears, on Friday")]
		[Tunable]
		private static float kWhenOneDayLeftTNSAppears = 21f;

		[Tunable]
		[TunableComment("Hour at which final warning TNS appears")]
		private static float kWhenOneHourLeftTNSAppears = 19f;

		[Tunable]
		[TunableComment("Hour at which Sims start getting into the moving van to leave the University World")]
		private static float kWhenSimsStartLeaving = 21f;

		public static Dictionary<ulong, SimDescription> sOldIdToNewSimDescriptionMap = null;

		public static bool sRemapSimDescriptionIdsOnImport = false;

		public static Comparison<Household> VirtualHouseholdComparer = (Household household1, Household household2) => household1.FamilyFunds - household2.FamilyFunds;

		private static bool sCreatingNpcHousehold;

		private static bool sCreatingPreviousTravelerHousehold;

		private static bool sCreatingRolesHousehold;

		private static bool sCreatingPetHousehold;

		private static bool sCreatingAlienHousehold;

		private static bool sCreatingMermaidHousehold;

		private static bool sCreatingServobotHousehold;

		private AlarmHandle mDailyVacationAlarm;

		private AlarmHandle mLastDayAlarm;

		private AlarmHandle mTriggerVacationEventAlarm;

		private AlarmHandle mTriggerUniversityReturnFlowAlarm = AlarmHandle.kInvalidHandle;

		private static AlarmHandle mAtUnivTutorialAlarm = AlarmHandle.kInvalidHandle;

		private static AlarmHandle mDormsTutorialAlarm = AlarmHandle.kInvalidHandle;

		public PairedListDictionary<WorldName, List<string>> mKeystonePanelsUsed = new PairedListDictionary<WorldName, List<string>>();

		[CompilerGenerated]
		private static Comparison<Household> <>9__CachedAnonymousMethodDelegate1;

		public object PersistGroup
		{
			get
			{
				return GetPersistGroup();
			}
		}

		public int LotHomeWorth
		{
			get
			{
				return mLotHomeWorth;
			}
		}

		public bool IsTravelHousehold
		{
			get
			{
				return this == GameStates.TravelHousehold;
			}
		}

		public RealEstateManager RealEstateManager
		{
			get
			{
				return mRealEstateManager;
			}
			set
			{
				mRealEstateManager = value;
				mRealEstateManager.SetHouseHold(this);
			}
		}

		public bool HasShownSUATMessage
		{
			get
			{
				return mHasShownSUATMessage;
			}
			set
			{
				mHasShownSUATMessage = value;
			}
		}

		public bool IsFutureDescendantHousehold
		{
			get
			{
				return FutureDescendantService.IsDescendantHousehold(HouseholdId);
			}
		}

		public bool IsInited
		{
			get
			{
				return mbInited;
			}
		}

		public Lot LotHome
		{
			get
			{
				return mLotHome;
			}
		}

		public Lot VirtualLotHome
		{
			get
			{
				return mVirtualLotHome;
			}
		}

		public ulong LotId
		{
			get
			{
				return mLotId;
			}
		}

		public ulong VirtualLotId
		{
			get
			{
				return mVirtualLotId;
			}
		}

		public IEnumerable<Lot> GreetedLots
		{
			get
			{
				return mGreetedLots;
			}
		}

		public bool IsActive
		{
			get
			{
				if (Sim.ActiveActor != null)
				{
					return Sim.ActiveActor.Household == this;
				}
				return false;
			}
		}

		public DateTime ExportTime
		{
			get
			{
				return mExportTime;
			}
		}

		public static RoommateManager RoommateManager
		{
			get
			{
				if (sRoommateManager == null)
				{
					sRoommateManager = new RoommateManager();
					sRoommateManager.Init();
				}
				return sRoommateManager;
			}
		}

		public bool IsFull
		{
			get
			{
				return CurrentMembers.Count >= 10;
			}
		}

		public int FamilyFunds
		{
			get
			{
				return mFamilyFunds;
			}
		}

		public int UnpaidBills
		{
			get
			{
				return mUnpaidBills;
			}
			set
			{
				mUnpaidBills = Math.Max(value, 0);
			}
		}

		public int DelinquentFunds
		{
			get
			{
				return mDelinquentFunds;
			}
			set
			{
				if (mDelinquentFunds != value)
				{
					mDelinquentFunds = Math.Max(value, 0);
				}
			}
		}

		public int NetWorthOfHouseholdObjects
		{
			get
			{
				return ComputeNetWorthOfObjectsInHousehold(true);
			}
		}

		public SharedFridgeInventory SharedFridgeInventory
		{
			get
			{
				return mSharedFridgeInventory;
			}
		}

		public SharedFamilyInventory SharedFamilyInventory
		{
			get
			{
				return mSharedFamilyInventory;
			}
		}

		public Members CurrentMembers
		{
			get
			{
				return mMembers;
			}
		}

		public bool LifetimeHappinessNotificationShown
		{
			get
			{
				return mbLifetimeHappinessNotificationShown;
			}
			set
			{
				if (IsActive)
				{
					mbLifetimeHappinessNotificationShown = value;
				}
			}
		}

		public int AncientCoinCount
		{
			get
			{
				return mAncientCoinCount;
			}
		}

		public bool OwnedMapToTheStars
		{
			get
			{
				return mOwnedMapToTheStars;
			}
		}

		public static bool IsSomeActiveSimAging
		{
			get
			{
				ICake[] objects = Queries.GetObjects<ICake>();
				foreach (ICake cake in objects)
				{
					if (cake.IsSomeSimCurrentlyAgingUp())
					{
						return true;
					}
				}
				return false;
			}
		}

		public static Household ActiveHousehold
		{
			get
			{
				Sim activeActor = Sim.ActiveActor;
				if (activeActor != null)
				{
					return activeActor.Household;
				}
				return null;
			}
		}

		public static Lot ActiveHouseholdLot
		{
			get
			{
				Household activeHousehold = ActiveHousehold;
				if (activeHousehold != null)
				{
					return activeHousehold.LotHome;
				}
				return null;
			}
		}

		public static Household NpcHousehold
		{
			get
			{
				return sNpcHousehold;
			}
		}

		public static Household PreviousTravelerHousehold
		{
			get
			{
				return sPreviousTravelerHousehold;
			}
		}

		public static Household TouristHousehold
		{
			get
			{
				return sTouristHousehold;
			}
		}

		public static Household PetHousehold
		{
			get
			{
				return sPetHousehold;
			}
		}

		public static Household AlienHousehold
		{
			get
			{
				return sAlienHousehold;
			}
		}

		public static Household MermaidHousehold
		{
			get
			{
				return sMermaidHousehold;
			}
		}

		public static Household ServobotHousehold
		{
			get
			{
				return sServobotHousehold;
			}
		}

		public bool IsServiceNpcHousehold
		{
			get
			{
				return this == sNpcHousehold;
			}
		}

		public bool IsPreviousTravelerHousehold
		{
			get
			{
				return this == sPreviousTravelerHousehold;
			}
		}

		public bool IsTouristHousehold
		{
			get
			{
				return this == sTouristHousehold;
			}
		}

		public bool IsPetHousehold
		{
			get
			{
				return this == sPetHousehold;
			}
		}

		public bool IsAlienHousehold
		{
			get
			{
				return this == sAlienHousehold;
			}
		}

		public bool IsMermaidHousehold
		{
			get
			{
				return this == sMermaidHousehold;
			}
		}

		public bool IsServobotHousehold
		{
			get
			{
				return this == sServobotHousehold;
			}
		}

		public bool IsSpecialHousehold
		{
			get
			{
				if (!IsServiceNpcHousehold && !IsPreviousTravelerHousehold && !IsTouristHousehold && !IsPetHousehold && !IsAlienHousehold && !IsMermaidHousehold && !IsFutureDescendantHousehold)
				{
					return IsServobotHousehold;
				}
				return true;
			}
		}

		public string Name
		{
			get
			{
				if (Localization.HasLocalizationString(mName))
				{
					return Localization.LocalizeString(mName);
				}
				return mName;
			}
			set
			{
				mName = value;
			}
		}

		public string NameUnlocalized
		{
			get
			{
				return mName;
			}
		}

		public bool InWorld
		{
			get
			{
				return mLotHome != null;
			}
		}

		public int NumMembers
		{
			get
			{
				int num = mMembers.Count;
				if (IntroTutorial.IsRunning)
				{
					num += IntroTutorial.HouseholdMembersHidden;
				}
				return num;
			}
		}

		public string BioText
		{
			get
			{
				if (Localization.HasLocalizationString(mBioText))
				{
					return Localization.LocalizeString(mBioText);
				}
				return mBioText;
			}
			set
			{
				mBioText = value;
			}
		}

		public string BioTextUnlocalized
		{
			get
			{
				return mBioText;
			}
		}

		public ulong HouseholdId
		{
			get
			{
				return mHouseholdId;
			}
		}

		public int NumActorMembersCountingPregnancy
		{
			get
			{
				int num = 0;
				if (IsActive)
				{
					if (GameStates.IsOnVacation)
					{
						num += GameStates.NumHouseholdMembersNotInWorldCountingPregnant;
					}
					else if (IntroTutorial.IsRunning)
					{
						num += IntroTutorial.HouseholdPregnancyMembersHidden;
					}
					if (ParentsLeavingTownSituation.Adults != null)
					{
						num += ParentsLeavingTownSituation.Adults.Count;
					}
				}
				else if (mMembers.Count > 0)
				{
					SimDescription simDescription = mMembers.AllSimDescriptionList[0];
					if (GameUtils.GetCurrentWorld() != simDescription.HomeWorld)
					{
						MiniSimDescription miniSimDescription = MiniSimDescription.Find(simDescription.SimDescriptionId);
						if (miniSimDescription != null)
						{
							return miniSimDescription.NumHouseholdMembersIncludingPregnant;
						}
					}
				}
				foreach (SimDescription simDescription2 in mMembers.SimDescriptionList)
				{
					num = ((simDescription2.Pregnancy == null) ? (num + 1) : (num + 2));
				}
				return num;
			}
		}

		public List<Sim> AllActors
		{
			get
			{
				return mMembers.ActorList;
			}
		}

		public List<Sim> Sims
		{
			get
			{
				return mMembers.SimList;
			}
		}

		public List<Sim> Pets
		{
			get
			{
				return mMembers.PetList;
			}
		}

		public List<SimDescription> AllSimDescriptions
		{
			get
			{
				return mMembers.AllSimDescriptionList;
			}
		}

		public List<SimDescription> SimDescriptions
		{
			get
			{
				return mMembers.SimDescriptionList;
			}
		}

		public List<SimDescription> PetSimDescriptions
		{
			get
			{
				return mMembers.PetSimDescriptionList;
			}
		}

		public List<ulong> Wardrobe
		{
			get
			{
				return mWardrobeCasParts;
			}
		}

		public ServiceType ServiceUniforms
		{
			get
			{
				return mServiceUniforms;
			}
		}

		public event FamilyFundsChangedCallback FamilyFundsChanged;

		public event HouseholdSimsChangedCallback HouseholdSimsChanged;

		public event AncientCoinCountChangedCallback AncientCoinCountChanged;

		public static IScriptObjectGroup GetPersistGroup()
		{
			return LoadSaveManager.GetGlobalObjectGroup();
		}

		public bool HasCompletedOpportunity(OpportunityNames opName)
		{
			return mCompletedHouseholdOpportunities.ContainsKey((ulong)opName);
		}

		public void AddCompletedOpportunity(OpportunityNames opName)
		{
			mCompletedHouseholdOpportunities.Add((ulong)opName, true);
		}

		public void RemoveCompletedOpportunity(OpportunityNames opName)
		{
			mCompletedHouseholdOpportunities.Remove((ulong)opName);
		}

		public void ClearCompletedOportunities()
		{
			mCompletedHouseholdOpportunities.Clear();
		}

		public bool HasObtained(UniqueObjectKey uniqueObjects)
		{
			return uniqueObjects == (UniqueObjectsObtained & uniqueObjects);
		}

		private bool ExportRelationships(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
		{
			uint value = 0u;
			foreach (SimDescription allSimDescription in mMembers.AllSimDescriptionList)
			{
				foreach (SimDescription allSimDescription2 in mMembers.AllSimDescriptionList)
				{
					if (allSimDescription.SimDescriptionId != allSimDescription2.SimDescriptionId)
					{
						Relationship relationship = Relationship.Get(allSimDescription, allSimDescription2, false);
						if (relationship != null)
						{
							IPropertyStreamWriter propertyStreamWriter = writer.CreateChild(value++);
							propertyStreamWriter.WriteUint64(3385230853u, allSimDescription.SimDescriptionId);
							propertyStreamWriter.WriteUint64(3205132738u, allSimDescription2.SimDescriptionId);
							relationship.ExportContent(resKeyTable, objIdTable, propertyStreamWriter);
							writer.CommitChild();
							propertyStreamWriter = null;
						}
					}
				}
			}
			writer.WriteUint32(308660384u, value);
			return true;
		}

		private bool ImportRelationships(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
		{
			uint value = 0u;
			reader.ReadUint32(308660384u, out value, 0u);
			for (uint num = 0u; num < value; num++)
			{
				IPropertyStreamReader child = reader.GetChild(num);
				ulong value2;
				ulong value3;
				if (child == null || !child.ReadUint64(3385230853u, out value2, 0uL) || !child.ReadUint64(3205132738u, out value3, 0uL))
				{
					continue;
				}
				ulong id = value2;
				ulong id2 = value3;
				if (sOldIdToNewSimDescriptionMap != null)
				{
					SimDescription value4;
					if (sOldIdToNewSimDescriptionMap.TryGetValue(value2, out value4))
					{
						id = value4.SimDescriptionId;
					}
					if (sOldIdToNewSimDescriptionMap.TryGetValue(value3, out value4))
					{
						id2 = value4.SimDescriptionId;
					}
				}
				SimDescription simDescriptionFromId = mMembers.GetSimDescriptionFromId(id);
				SimDescription simDescriptionFromId2 = mMembers.GetSimDescriptionFromId(id2);
				Relationship relationship = Relationship.Get(simDescriptionFromId, simDescriptionFromId2, true);
				relationship.ImportContent(resKeyTable, objIdTable, child);
			}
			return true;
		}

		public bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
		{
			string name = mName;
			string bioText = mBioText;
			if (!DownloadContent.IsDevBuild())
			{
				name = Name;
				bioText = BioText;
			}
			writer.WriteString(1357107804u, name);
			writer.WriteInt32(867787827u, mFamilyFunds);
			writer.WriteString(3647669240u, bioText);
			writer.WriteInt64(1669643236u, DateTime.Now.ToBinary());
			writer.WriteBool(571722353u, mbLifetimeHappinessNotificationShown);
			writer.WriteInt32(145720536u, mUnpaidBills);
			if (LotHome != null)
			{
				writer.WriteInt32(3338514733u, LotHome.Cost);
			}
			IPropertyStreamWriter writer2 = writer.CreateChild(2449095374u);
			mMembers.ExportContent(resKeyTable, objIdTable, writer2);
			writer.CommitChild();
			writer2 = null;
			writer2 = writer.CreateChild(2706303414u);
			ExportRelationships(resKeyTable, objIdTable, writer2);
			writer.CommitChild();
			writer2 = null;
			writer.WriteInt32(141731785u, mAncientCoinCount);
			writer.WriteUint64(1193523264u, (ulong)UniqueObjectsObtained);
			int count = mKeystonePanelsUsed.Count;
			writer.WriteInt32(129814813u, count);
			uint num = 0u;
			foreach (WorldName key in mKeystonePanelsUsed.Keys)
			{
				writer.WriteInt32(146578516 + num, (int)key);
				List<string> list = new List<string>(mKeystonePanelsUsed[key]);
				writer.WriteString(163369191 + num, list.ToArray());
				num++;
			}
			ulong[] array = new ulong[mCompletedHouseholdOpportunities.Count];
			mCompletedHouseholdOpportunities.Keys.CopyTo(array, 0);
			writer.WriteUint64(149611345u, array);
			writer.WriteUint32(149611346u, mMoneySaved);
			ulong[] array2 = new ulong[mWardrobeCasParts.Count];
			mWardrobeCasParts.CopyTo(array2, 0);
			writer.WriteUint64(153835052u, array2);
			writer.WriteUint64(156333552u, (ulong)mServiceUniforms);
			return true;
		}

		public static void AddOldIdToDescription(ulong id, SimDescription desc)
		{
			if (sOldIdToNewSimDescriptionMap == null)
			{
				sOldIdToNewSimDescriptionMap = new Dictionary<ulong, SimDescription>();
			}
			if (!sOldIdToNewSimDescriptionMap.ContainsKey(id))
			{
				sOldIdToNewSimDescriptionMap.Add(id, desc);
			}
		}

		public static void CleanupOldIdToNewSimDescriptionMap()
		{
			if (sOldIdToNewSimDescriptionMap != null)
			{
				sOldIdToNewSimDescriptionMap.Clear();
				sOldIdToNewSimDescriptionMap = null;
			}
		}

		public bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
		{
			reader.ReadString(1357107804u, out mName, "");
			reader.ReadInt32(867787827u, out mFamilyFunds, 0);
			reader.ReadString(3647669240u, out mBioText, "");
			reader.ReadInt32(145720536u, out mUnpaidBills, 0);
			reader.ReadInt32(3338514733u, out mLotHomeWorth, 0);
			long value = DateTime.Now.ToBinary();
			reader.ReadInt64(1669643236u, out value, DateTime.Now.ToBinary());
			mExportTime = DateTime.FromBinary(value);
			reader.ReadBool(571722353u, out mbLifetimeHappinessNotificationShown, false);
			IPropertyStreamReader child = reader.GetChild(2449095374u);
			if (child != null)
			{
				mMembers.ImportContent(resKeyTable, objIdTable, child);
			}
			foreach (SimDescription allSimDescription in mMembers.AllSimDescriptionList)
			{
				allSimDescription.OnHouseholdChanged(this, true);
				allSimDescription.CareerManager.OnLoadFixup();
				Occupation occupation = allSimDescription.CareerManager.Occupation;
				if (occupation != null)
				{
					occupation.RepairLocation();
				}
			}
			foreach (SimDescription allSimDescription2 in mMembers.AllSimDescriptionList)
			{
				if (allSimDescription2.Pregnancy != null)
				{
					SimDescription value2;
					if (sOldIdToNewSimDescriptionMap != null && sOldIdToNewSimDescriptionMap.TryGetValue(allSimDescription2.Pregnancy.DadDescriptionId, out value2))
					{
						allSimDescription2.Pregnancy.DadDescriptionId = value2.SimDescriptionId;
					}
					else if (!IsTravelImport && mMembers.GetSimDescriptionFromId(allSimDescription2.Pregnancy.DadDescriptionId) == null)
					{
						allSimDescription2.Pregnancy.DadDescriptionId = 0uL;
					}
				}
			}
			child = reader.GetChild(2706303414u);
			if (child != null)
			{
				ImportRelationships(resKeyTable, objIdTable, child);
			}
			reader.ReadInt32(141731785u, out mAncientCoinCount, 0);
			ulong value3;
			reader.ReadUint64(1193523264u, out value3, 0uL);
			UniqueObjectsObtained = (UniqueObjectKey)value3;
			mKeystonePanelsUsed = new PairedListDictionary<WorldName, List<string>>();
			int value4;
			reader.ReadInt32(129814813u, out value4, 0);
			for (uint num = 0u; num < value4; num++)
			{
				int value5;
				reader.ReadInt32(146578516 + num, out value5, -1);
				WorldName key = (WorldName)value5;
				string[] value6;
				reader.ReadString(163369191 + num, out value6);
				mKeystonePanelsUsed[key] = new List<string>(value6);
			}
			mCompletedHouseholdOpportunities.Clear();
			ulong[] values;
			reader.ReadUint64(149611345u, out values);
			ulong[] array = values;
			foreach (ulong key2 in array)
			{
				mCompletedHouseholdOpportunities.Add(key2, true);
			}
			reader.ReadUint32(149611346u, out mMoneySaved);
			if (mMoneySaved == null || mMoneySaved.Length != 3)
			{
				mMoneySaved = new uint[3];
			}
			ulong[] values2;
			reader.ReadUint64(153835052u, out values2);
			ulong[] array2 = values2;
			foreach (ulong item in array2)
			{
				mWardrobeCasParts.Add(item);
			}
			ulong value7;
			reader.ReadUint64(156333552u, out value7, 0uL);
			AddServiceUniforms((ServiceType)value7);
			return true;
		}

		public void PostImport()
		{
			FixupGenealogy();
			if (mWardrobeCasParts.Count == 0)
			{
				InitializeWardrobe();
			}
		}

		public void FixupGenealogy()
		{
			List<ulong> list = new List<ulong>();
			if (sOldIdToNewSimDescriptionMap != null)
			{
				foreach (SimDescription value in sOldIdToNewSimDescriptionMap.Values)
				{
					value.Genealogy.PostHouseholdImportFixup(sOldIdToNewSimDescriptionMap);
					list.Add(value.SimDescriptionId);
				}
				CleanupOldIdToNewSimDescriptionMap();
			}
			if (mMembers == null || mMembers.AllSimDescriptionList == null)
			{
				return;
			}
			foreach (SimDescription allSimDescription in mMembers.AllSimDescriptionList)
			{
				if (!list.Contains(allSimDescription.SimDescriptionId))
				{
					allSimDescription.Genealogy.CommitImportData();
				}
			}
		}

		public void ModifyFamilyFunds(int delta)
		{
			long num = mFamilyFunds;
			num += delta;
			if (num > 99999999)
			{
				if (IsActive && Sim.ActiveActor != null && (sTimeFundsOverflowTnsShow.Ticks == 0 || SimClock.ElapsedTime(TimeUnit.Minutes, sTimeFundsOverflowTnsShow) >= kFundsOverflowTnsCooldownTime))
				{
					Sim.ActiveActor.ShowTNSIfSelectable(Localization.LocalizeString("Gameplay/Household:FamilyFundsOverflow"), StyledNotification.NotificationStyle.kGameMessagePositive, ObjectGuid.InvalidObjectGuid);
					sTimeFundsOverflowTnsShow = SimClock.CurrentTime();
				}
				num = 99999999L;
			}
			SetFamilyFunds((int)num, true);
		}

		public void SetFamilyFunds(int value)
		{
			SetFamilyFunds(value, true);
		}

		public void SetFamilyFunds(int value, bool sendEvents)
		{
			if (mFamilyFunds != value)
			{
				int num = mFamilyFunds;
				mFamilyFunds = Math.Min(Math.Max(value, 0), 99999999);
				if (FamilyFundsChanged != null)
				{
					FamilyFundsChanged(num, mFamilyFunds);
				}
				if (LotManager.sIsBuildBuyModeOn)
				{
					GameObject.sFundsDeltaInBuildBuy += value - num;
				}
				else if (sendEvents)
				{
					SendEventsOnFundsChanged(num);
				}
			}
		}

		public void SendEventsOnFundsChanged(float oldValue)
		{
			foreach (Sim sim in Sims)
			{
				if (mFamilyFunds < kWorryinglyLowFamilyFunds)
				{
					ActiveTopic.AddToSim(sim, "Worry About Money");
					EventTracker.SendEvent(EventTypeId.kLowFamilyFunds, sim);
				}
				else if (mFamilyFunds > kImpressivelyHighFamilyFunds)
				{
					EventTracker.SendEvent(EventTypeId.kHighFamilyFunds, sim);
				}
				EventTracker.SendEvent(new FamilyFundsChangedEvent(sim, oldValue, mFamilyFunds));
			}
		}

		public int AddAncientCoinCount(int value, Sim sim)
		{
			IMasterThiefsCoin masterThiefsCoin = sim.Inventory.Find<IMasterThiefsCoin>();
			if (masterThiefsCoin != null)
			{
				value += (int)((float)value * masterThiefsCoin.AdditionalAncientCoinsReceived);
			}
			sim.SimDescription.TombStats.IncrementAncientCoinsCollected(value);
			SetAncientCoinCount(mAncientCoinCount + value);
			EventTracker.SendEvent(EventTypeId.kFoundAncientCoins, sim);
			return value;
		}

		public void SetAncientCoinCount(int value)
		{
			if (mAncientCoinCount != value)
			{
				int oldFunds = mAncientCoinCount;
				mAncientCoinCount = MathUtils.Clamp(value, 0, 99999999);
				if (AncientCoinCountChanged != null)
				{
					AncientCoinCountChanged(oldFunds, mAncientCoinCount);
				}
			}
		}

		public void SetOwnedMapToTheStars()
		{
			mOwnedMapToTheStars = true;
		}

		protected override string DefineToString()
		{
			return "Household: " + mName + ", " + mMembers;
		}

		protected Household()
			: this(true)
		{
		}

		public Household(bool addToList)
		{
			if (addToList && !sHouseholdList.Contains(this))
			{
				sHouseholdList.Add(this);
			}
			mFamilyFunds = kInitialFamilyFunds;
			if (Door.kDoorbellSoundEffects.Length > 0)
			{
				DoorbellSound = Door.kDoorbellSoundEffects[0];
			}
		}

		public void PersistPostLoad()
		{
			if (mHouseholdId == 0)
			{
				mHouseholdId = sHouseholdIdCounter++;
			}
			else if (mHouseholdId >= sHouseholdIdCounter)
			{
				sHouseholdIdCounter = mHouseholdId + 1;
			}
			if (CaregiverRoutingMonitor != null)
			{
				if (mCaregiverRoutingMonitors == null)
				{
					mCaregiverRoutingMonitors = new Dictionary<Lot, CaregiverRoutingMonitor>();
				}
				mCaregiverRoutingMonitors[LotHome] = CaregiverRoutingMonitor;
				CaregiverRoutingMonitor = null;
			}
			mMembers.PostLoadFixup();
		}

		public void PostSimDescriptionLoadFixup()
		{
			if (mWardrobeCasParts.Count == 0)
			{
				InitializeWardrobe();
			}
		}

		public CaregiverRoutingMonitor GetCaregiverRoutingMonitor(Lot lot, bool createAndStartIfNotPresent)
		{
			if (lot == null)
			{
				return null;
			}
			if (mCaregiverRoutingMonitors == null)
			{
				mCaregiverRoutingMonitors = new Dictionary<Lot, CaregiverRoutingMonitor>();
			}
			CaregiverRoutingMonitor value;
			if (!mCaregiverRoutingMonitors.TryGetValue(lot, out value) && createAndStartIfNotPresent)
			{
				value = new CaregiverRoutingMonitor(this, lot);
				mCaregiverRoutingMonitors[lot] = value;
			}
			return value;
		}

		public void RemoveCaregiverRoutingMonitor(Lot lot)
		{
			if (mCaregiverRoutingMonitors != null)
			{
				mCaregiverRoutingMonitors.Remove(lot);
				if (mCaregiverRoutingMonitors.Count == 0)
				{
					mCaregiverRoutingMonitors = null;
				}
			}
		}

		public void ClearCaregiverRoutingMonitors()
		{
			if (mCaregiverRoutingMonitors != null)
			{
				mCaregiverRoutingMonitors.Clear();
				mCaregiverRoutingMonitors = null;
			}
		}

		public override ScriptExecuteType Init(bool postLoad)
		{
			if (mbInited)
			{
				return ExecuteType;
			}
			if (mSharedFridgeInventory == null)
			{
				mSharedFridgeInventory = SharedFridgeInventory.Create(this);
			}
			if (mSharedFamilyInventory == null)
			{
				mSharedFamilyInventory = SharedFamilyInventory.Create(this);
			}
			if (mSharedFamilyInventory != null && mSharedFamilyInventory.OwnerHousehold == null)
			{
				mSharedFamilyInventory.SetOwnerHousehold(this);
			}
			if (mRealEstateManager == null)
			{
				mRealEstateManager = new RealEstateManager(this);
				if (!postLoad)
				{
					mRealEstateManager.HasBeenFixedupInHomeworld = true;
				}
			}
			if (postLoad)
			{
				Lot lot = LotManager.GetLot(mLotId);
				if (lot != null)
				{
					SetLot(lot);
				}
				lot = LotManager.GetLot(mVirtualLotId);
				if (lot != null)
				{
					lot.VirtualMoveIn(this);
				}
			}
			IScriptObjectGroup persistGroup = GetPersistGroup();
			if (persistGroup != null)
			{
				persistGroup.AttachObject(this);
			}
			mbInited = true;
			return base.Init(postLoad);
		}

		private void Dispose(bool fromDtor)
		{
			base.Dispose();
			if (CurrentMembers != null)
			{
				CurrentMembers.DisposeEachMember();
			}
			if (mSharedFridgeInventory != null)
			{
				if (mSharedFridgeInventory.Proxy != null)
				{
					Simulator.DestroyObject(mSharedFridgeInventory.Proxy.ObjectId);
				}
				mSharedFridgeInventory = null;
			}
			if (mSharedFamilyInventory != null)
			{
				if (mSharedFamilyInventory.Proxy != null)
				{
					Simulator.DestroyObject(mSharedFamilyInventory.Proxy.ObjectId);
				}
				mSharedFamilyInventory = null;
			}
			if (mRealEstateManager != null)
			{
				mRealEstateManager.Dispose();
				mRealEstateManager = null;
			}
			AlarmManager.Global.OnDispose(this);
			if (!fromDtor && LotHome != null && LotHome.Household == this)
			{
				MoveOut();
			}
			IScriptObjectGroup persistGroup = GetPersistGroup();
			if (persistGroup != null)
			{
				persistGroup.DetachObject(this);
			}
			if (!fromDtor)
			{
				GC.SuppressFinalize(this);
			}
			if (!sHouseholdToDeleteList.Remove(this))
			{
				sHouseholdList.Remove(this);
			}
		}

		public override void Dispose()
		{
			Dispose(false);
		}

		public Household MoveOut()
		{
			if (LotHome != null)
			{
				return LotHome.MoveOut(this);
			}
			if (VirtualLotHome != null)
			{
				VirtualLotHome.VirtualMoveOut(this);
			}
			return null;
		}

		public void FindSuitableVirtualHome()
		{
			FindSuitableVirtualHome(null, 0, 0);
		}

		public void FindSuitableVirtualHome(List<Lot> lots, int minOptimalIndex, int maxOptimalIndex)
		{
			bool flag = false;
			if (lots == null)
			{
				lots = LotManager.AllHabitableShellLots;
				if (lots.Count == 0)
				{
					return;
				}
				List<Household> townieHouseholds = GetTownieHouseholds();
				if (!townieHouseholds.Contains(this))
				{
					return;
				}
				townieHouseholds.Sort(VirtualHouseholdComparer);
				int num = townieHouseholds.IndexOf(this);
				minOptimalIndex = 0;
				if (num > 0)
				{
					minOptimalIndex = (num - 1) * lots.Count / townieHouseholds.Count;
				}
				maxOptimalIndex = lots.Count - 1;
				if (num < townieHouseholds.Count - 1)
				{
					maxOptimalIndex = (num + 1) * lots.Count / townieHouseholds.Count;
				}
				flag = true;
			}
			float[] array = new float[lots.Count];
			int num2 = 0;
			float num3 = 0f;
			foreach (Lot lot in lots)
			{
				float num4 = kVirtualHomeAssignmentWeightPenaltyPerSlotFilled * (float)lot.VirtualSlotsFilled;
				if (minOptimalIndex != maxOptimalIndex)
				{
					if (num2 < minOptimalIndex)
					{
						num4 += kVirtualHomeAssignmentWeightPenaltyPerOrderOffofFamilyFundsOrder * (float)(1 + (minOptimalIndex - num2) / (maxOptimalIndex - minOptimalIndex));
					}
					else if (num2 > maxOptimalIndex)
					{
						num4 += kVirtualHomeAssignmentWeightPenaltyPerOrderOffofFamilyFundsOrder * (float)(1 + (num2 - maxOptimalIndex) / (maxOptimalIndex - minOptimalIndex));
					}
				}
				if (num4 > num3)
				{
					num3 = num4;
				}
				array[num2++] = num4;
			}
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = num3 - array[i] + 1f;
			}
			num2 = RandomUtil.GetWeightedIndex(array);
			if (num2 < lots.Count)
			{
				lots[num2].VirtualMoveIn(this);
				if (flag)
				{
					lots[num2].PlaceInNPCDoor(this);
				}
			}
		}

		public void UpdateSharedInventories(Lot lot, bool bOnLoad)
		{
			if (SharedFridgeInventory != null)
			{
				if (!bOnLoad)
				{
					SharedFridgeInventory.UpdateFridgeSpoilageMultiplier(null);
				}
				SharedFridgeInventory.Inventory.SetLotOwner(lot);
			}
			if (SharedFamilyInventory != null && SharedFamilyInventory.Inventory != null)
			{
				SharedFamilyInventory.Inventory.SetLotOwner(lot);
			}
		}

		public static void Startup()
		{
			if (sNpcHousehold == null)
			{
				CreateNpcHousehold();
			}
			if (GameUtils.IsInstalled(ProductVersion.EP5))
			{
				CreatePetHousehold();
			}
			else
			{
				DestroyPetHousehold();
			}
			if (GameUtils.IsInstalled(ProductVersion.EP8))
			{
				CreateAlienHousehold();
			}
			else
			{
				DestroyAlienHousehold();
			}
			if (GameUtils.IsInstalled(ProductVersion.EP10))
			{
				CreateMermaidHousehold();
			}
			else
			{
				DestroyMermaidHousehold();
			}
			if (GameUtils.IsInstalled(ProductVersion.EP11))
			{
				CreateServobotHousehold();
			}
			else
			{
				DestroyServobotHousehold();
			}
			if (sNpcHousehold.ObjectId == ObjectGuid.InvalidObjectGuid)
			{
				Household household = sNpcHousehold;
				sNpcHousehold = null;
				CreateNpcHousehold();
				while (household.AllSimDescriptions.Count > 0)
				{
					SimDescription simDescription = household.AllSimDescriptions[0];
					household.Remove(simDescription);
					sNpcHousehold.Add(simDescription);
				}
				sHouseholdList.Remove(household);
				household.Dispose();
			}
			if (sNpcHousehold != null)
			{
				sNpcHousehold.Name = "World/Household:ServiceNpcFamilyName";
			}
		}

		public static void Shutdown()
		{
			if (sNpcHousehold != null)
			{
				sNpcHousehold.Destroy();
				sNpcHousehold = null;
			}
			if (sPreviousTravelerHousehold != null)
			{
				sPreviousTravelerHousehold.Destroy();
				sPreviousTravelerHousehold = null;
			}
			if (sTouristHousehold != null)
			{
				sTouristHousehold.Destroy();
				sTouristHousehold = null;
			}
			DestroyPetHousehold();
			DestroyAlienHousehold();
			DestroyMermaidHousehold();
			DestroyServobotHousehold();
			foreach (Household sHousehold in sHouseholdList)
			{
				sHousehold.Destroy();
			}
			sHouseholdToDeleteList.Clear();
			sHouseholdList.Clear();
		}

		private static void DestroyPetHousehold()
		{
			if (sPetHousehold != null)
			{
				sHouseholdToDeleteList.Add(sPetHousehold);
				sHouseholdList.Remove(sPetHousehold);
				sPetHousehold.Destroy();
				sPetHousehold = null;
			}
		}

		private static void DestroyAlienHousehold()
		{
			if (sAlienHousehold != null)
			{
				sHouseholdToDeleteList.Add(sAlienHousehold);
				sHouseholdList.Remove(sAlienHousehold);
				sAlienHousehold.Destroy();
				sAlienHousehold = null;
			}
		}

		private static void DestroyMermaidHousehold()
		{
			if (sMermaidHousehold != null)
			{
				sHouseholdToDeleteList.Add(sMermaidHousehold);
				sHouseholdList.Remove(sMermaidHousehold);
				sMermaidHousehold.Destroy();
				sMermaidHousehold = null;
			}
		}

		private static void DestroyServobotHousehold()
		{
			if (sServobotHousehold != null)
			{
				sHouseholdToDeleteList.Add(sServobotHousehold);
				sHouseholdList.Remove(sServobotHousehold);
				sServobotHousehold.Destroy();
				sServobotHousehold = null;
			}
		}

		public static void AddServobotToHouseholdFixup(Sim bot)
		{
			if (bot == null)
			{
				return;
			}
			SimDescription simDescription = bot.SimDescription;
			if (simDescription == null || !simDescription.IsEP11Bot || bot.TraitManager == null)
			{
				return;
			}
			bot.TraitManager.RemoveAllElements();
			simDescription.TraitChipManager.ResetAllInstalledChips();
			CASRobotData cASRobotData = simDescription.SupernaturalData as CASRobotData;
			bot.TraitManager.AddHiddenElement(TraitNames.RobotHiddenTrait);
			switch (cASRobotData.Form)
			{
			case RobotForms.Hovering:
				bot.TraitManager.AddHiddenElement(TraitNames.HoverBot);
				break;
			case RobotForms.Humanoid:
				bot.TraitManager.AddHiddenElement(TraitNames.BipedBot);
				break;
			}
			CASAGSAvailabilityFlags ageSpecies = CASUtils.CASAGSAvailabilityFlagsFromCASAgeGenderFlags(simDescription.Age | simDescription.Species);
			foreach (SkillNames value in SkillManager.sSkillEnumValues.GetValues())
			{
				Skill staticSkill = SkillManager.GetStaticSkill(value);
				if (staticSkill != null && !staticSkill.IsHiddenSkill(ageSpecies) && simDescription.TraitChipManager != null)
				{
					int openTraitChipSlot = simDescription.TraitChipManager.GetOpenTraitChipSlot();
					if (openTraitChipSlot != -1)
					{
						TraitChip traitChip = TraitChipManager.CreateTraitChip(TraitChipName.AbilityToLearn);
						simDescription.TraitChipManager.AddTraitChip(traitChip, openTraitChipSlot);
						break;
					}
				}
			}
		}

		public static void ClearDirtyNameSimIDs()
		{
			mDirtyNameSimIds.Clear();
		}

		public static void AddDirtyNameSimID(ulong simId)
		{
			if (!mDirtyNameSimIds.Contains(simId))
			{
				mDirtyNameSimIds.Add(simId);
			}
		}

		public static List<SimDescription> AllSimsLivingInWorld()
		{
			List<SimDescription> list = new List<SimDescription>();
			foreach (Household item in GetHouseholdsLivingInWorld())
			{
				list.AddRange(item.AllSimDescriptions);
			}
			return list;
		}

		public static List<SimDescription> AllNonGhostSimsLivingInWorld()
		{
			List<SimDescription> list = AllSimsLivingInWorld();
			List<SimDescription> list2 = new List<SimDescription>();
			foreach (SimDescription item in list)
			{
				if (!item.IsGhost)
				{
					list2.Add(item);
				}
			}
			return list2;
		}

		public static List<SimDescription> AllTownieSimDescriptions()
		{
			List<SimDescription> list = new List<SimDescription>();
			foreach (Household townieHousehold in GetTownieHouseholds())
			{
				list.AddRange(townieHousehold.AllSimDescriptions);
			}
			return list;
		}

		public static List<SimDescription> AllTownieSimDescriptions(Predicate<SimDescription> validateSimPredicate)
		{
			List<SimDescription> list = new List<SimDescription>();
			foreach (Household townieHousehold in GetTownieHouseholds())
			{
				foreach (SimDescription allSimDescription in townieHousehold.AllSimDescriptions)
				{
					if (validateSimPredicate(allSimDescription))
					{
						list.Add(allSimDescription);
					}
				}
			}
			return list;
		}

		public static List<SimDescription> EverySimDescription()
		{
			List<SimDescription> list = new List<SimDescription>();
			foreach (Household sHousehold in sHouseholdList)
			{
				if (!sHousehold.IsPreviousTravelerHousehold)
				{
					list.AddRange(sHousehold.AllSimDescriptions);
				}
			}
			return list;
		}

		public static List<SimDescription> EveryHumanSimDescription()
		{
			List<SimDescription> list = new List<SimDescription>();
			foreach (Household sHousehold in sHouseholdList)
			{
				if (!sHousehold.IsPreviousTravelerHousehold)
				{
					list.AddRange(sHousehold.SimDescriptions);
				}
			}
			return list;
		}

		public static List<SimDescription> EveryPetSimDescription()
		{
			List<SimDescription> list = new List<SimDescription>();
			foreach (Household sHousehold in sHouseholdList)
			{
				if (!sHousehold.IsPreviousTravelerHousehold)
				{
					list.AddRange(sHousehold.PetSimDescriptions);
				}
			}
			return list;
		}

		public static List<Household> GetTownieHouseholds()
		{
			List<Household> list = new List<Household>();
			if (sHouseholdList != null)
			{
				foreach (Household sHousehold in sHouseholdList)
				{
					if (sHousehold.LotHome == null && !sHousehold.IsSpecialHousehold)
					{
						list.Add(sHousehold);
					}
				}
			}
			return list;
		}

		public static List<Household> GetHouseholdsLivingInWorld()
		{
			List<Household> list = new List<Household>();
			if (sHouseholdList != null)
			{
				foreach (Household sHousehold in sHouseholdList)
				{
					if (sHousehold.LotHome != null && !sHousehold.IsSpecialHousehold)
					{
						list.Add(sHousehold);
					}
				}
			}
			return list;
		}

		public static Household Create()
		{
			return Create(true);
		}

		public static Household Create(bool addToHouseholdList)
		{
			Household household = new Household(addToHouseholdList);
			household.mHouseholdId = sHouseholdIdCounter++;
			Simulator.AddObject(household);
			return household;
		}

		public static Household Find(ulong householdId)
		{
			foreach (Household sHousehold in sHouseholdList)
			{
				if (sHousehold.HouseholdId == householdId)
				{
					return sHousehold;
				}
			}
			return null;
		}

		public static void FindSuitableServiceAndTownieAccomodations()
		{
			FindSuitableServiceAndTownieAccomodations(false);
		}

		public static void FindSuitableServiceAndTownieAccomodations(bool forceReset)
		{
			List<Lot> allHabitableShellLots = LotManager.AllHabitableShellLots;
			if (allHabitableShellLots.Count <= 0)
			{
				return;
			}
			if (forceReset)
			{
				foreach (Lot item in allHabitableShellLots)
				{
					if (item.VirtualSlotHouseholds != null)
					{
						List<Household> list = new List<Household>(item.VirtualSlotHouseholds);
						foreach (Household item2 in list)
						{
							item.VirtualMoveOut(item2);
						}
					}
					if (item.VirtualSlotSims == null)
					{
						continue;
					}
					List<SimDescription> list2 = new List<SimDescription>(item.VirtualSlotSims);
					foreach (SimDescription item3 in list2)
					{
						item.VirtualMoveOut(item3);
					}
				}
			}
			List<Household> townieHouseholds = GetTownieHouseholds();
			townieHouseholds.Sort(VirtualHouseholdComparer);
			foreach (SimDescription simDescription in sNpcHousehold.SimDescriptions)
			{
				Lot lot = simDescription.VirtualLotHome;
				if ((lot == null) & (simDescription.VirtualLotHomeId != 0))
				{
					lot = LotManager.GetLot(simDescription.VirtualLotHomeId);
				}
				if (lot != null && !lot.VirtualSlotSims.Contains(simDescription))
				{
					simDescription.SetVirtualLot(null);
				}
				else if (allHabitableShellLots.Contains(lot))
				{
					continue;
				}
				simDescription.SetVirtualLot(null);
				simDescription.FindSuitableVirtualHome(allHabitableShellLots);
			}
			int num = 0;
			foreach (Household item4 in townieHouseholds)
			{
				Lot lot2 = item4.VirtualLotHome;
				if ((lot2 == null) & (item4.VirtualLotId != 0))
				{
					lot2 = LotManager.GetLot(item4.VirtualLotId);
				}
				if (lot2 != null && !lot2.VirtualSlotHouseholds.Contains(item4))
				{
					item4.SetVirtualLot(null);
				}
				else if (allHabitableShellLots.Contains(lot2))
				{
					continue;
				}
				item4.SetVirtualLot(null);
				int minOptimalIndex = 0;
				if (num > 0)
				{
					minOptimalIndex = (num - 1) * allHabitableShellLots.Count / townieHouseholds.Count;
				}
				int maxOptimalIndex = allHabitableShellLots.Count - 1;
				if (num < townieHouseholds.Count - 1)
				{
					maxOptimalIndex = (num + 1) * allHabitableShellLots.Count / townieHouseholds.Count;
				}
				item4.FindSuitableVirtualHome(allHabitableShellLots, minOptimalIndex, maxOptimalIndex);
				num++;
			}
			foreach (Lot item5 in allHabitableShellLots)
			{
				item5.AssignNPCDoors();
			}
		}

		public static void DestroyHouseholdsWithoutGuardians()
		{
			List<Household> list = new List<Household>(sHouseholdList);
			foreach (Household item in list)
			{
				if (item.IsSpecialHousehold)
				{
					continue;
				}
				bool flag = false;
				foreach (SimDescription simDescription in item.SimDescriptions)
				{
					if (simDescription.TeenOrAbove)
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					item.Dispose();
				}
			}
		}

		public static bool IsValidHousehold(IEnumerable<ISimDescription> simDescs, out string reason)
		{
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			int num4 = 0;
			foreach (ISimDescription simDesc in simDescs)
			{
				if (simDesc.Species == CASAgeGenderFlags.Human)
				{
					num++;
					if (simDesc.IsPregnant)
					{
						num3++;
					}
				}
				else
				{
					num2++;
					if (simDesc.IsPregnant)
					{
						num4++;
					}
				}
			}
			reason = string.Empty;
			if (num + num3 > 8)
			{
				if (num > 8)
				{
					reason = Localization.LocalizeString("Ui/Caption/MovingDialog:TooManySims");
				}
				else
				{
					reason = Localization.LocalizeString("Ui/Caption/MovingDialog:TooManySims_Pregnant");
				}
			}
			else if (num2 + num4 > 6)
			{
				if (num > 8)
				{
					reason = Localization.LocalizeString("Ui/Caption/MovingDialog:TooManyPets");
				}
				else
				{
					reason = Localization.LocalizeString("Ui/Caption/MovingDialog:TooManyPets_Pregnant");
				}
			}
			else if (num + num2 + num3 + num4 > 10)
			{
				reason = Localization.LocalizeString("Ui/Caption/MovingDialog:TooManySims");
			}
			return string.IsNullOrEmpty(reason);
		}

		public static int GetAllowableNumChildren(SimDescription desc, int desiredNumChilderen, int simCount, int petCount)
		{
			if (simCount + petCount + desiredNumChilderen > 10)
			{
				desiredNumChilderen = 10 - simCount - petCount;
			}
			if (desc.IsHuman)
			{
				if (desiredNumChilderen + simCount - 1 > 8)
				{
					desiredNumChilderen = 8 - simCount + 1;
				}
			}
			else if (desiredNumChilderen + petCount - 1 > 6)
			{
				desiredNumChilderen = 6 - petCount + 1;
			}
			if (desiredNumChilderen < 1)
			{
				desiredNumChilderen = 1;
			}
			return desiredNumChilderen;
		}

		public static bool CanSpeciesGetAddedToHousehold(CASAgeGenderFlags species, int currentSimCount, int currentPetCount)
		{
			if (currentSimCount + currentPetCount + 1 > 10)
			{
				return false;
			}
			if (species == CASAgeGenderFlags.Human)
			{
				return currentSimCount + 1 <= 8;
			}
			return currentPetCount + 1 <= 6;
		}

		public static void CleanupHighlightedDiveLotDictionary()
		{
			if (GameUtils.IsInstalled(ProductVersion.EP10))
			{
				sHighlightedDiveLots = null;
			}
			else
			{
				if (sHighlightedDiveLots == null)
				{
					return;
				}
				List<ulong> list = new List<ulong>();
				foreach (KeyValuePair<ulong, DivingLotMapTag.DiveLotMapTagData> sHighlightedDiveLot in sHighlightedDiveLots)
				{
					ulong key = sHighlightedDiveLot.Key;
					SimDescription simDescription = SimDescription.Find(key);
					if (simDescription == null || !simDescription.IsValid || !simDescription.IsValidDescription)
					{
						list.Add(key);
						continue;
					}
					if (!simDescription.Household.IsActive)
					{
						list.Add(key);
						continue;
					}
					DivingLotMapTag.DiveLotMapTagData value = sHighlightedDiveLot.Value;
					Lot lot = LotManager.GetLot(value.LotID);
					if (lot == null)
					{
						list.Add(key);
						continue;
					}
					float num = SimClock.ElapsedTime(TimeUnit.Hours, value.StartTime, SimClock.CurrentTime());
					if (num > (float)DivingLotMapTag.kGlowTimeout)
					{
						list.Add(key);
					}
				}
				foreach (ulong item in list)
				{
					sHighlightedDiveLots.Remove(item);
				}
			}
		}

		public static void AddHighlightedDivingSpot(ulong simID, ulong lotID)
		{
			if (GameUtils.IsInstalled(ProductVersion.EP10))
			{
				if (sHighlightedDiveLots == null)
				{
					sHighlightedDiveLots = new PairedListDictionary<ulong, DivingLotMapTag.DiveLotMapTagData>();
				}
				DivingLotMapTag.DiveLotMapTagData value;
				if (sHighlightedDiveLots.TryGetValue(simID, out value))
				{
					value.LotID = lotID;
					value.StartTime = SimClock.CurrentTime();
				}
				else
				{
					value = new DivingLotMapTag.DiveLotMapTagData(lotID, SimClock.CurrentTime());
					sHighlightedDiveLots.Add(simID, value);
				}
			}
		}

		public static void RemoveHighlightedDivingSpotForSimAndLot(ulong simID, ulong lotID)
		{
			DivingLotMapTag.DiveLotMapTagData value;
			if (GameUtils.IsInstalled(ProductVersion.EP10) && sHighlightedDiveLots != null && sHighlightedDiveLots.TryGetValue(simID, out value) && value.LotID == lotID)
			{
				sHighlightedDiveLots.Remove(simID);
			}
		}

		public static void ClearStatics()
		{
			sHighlightedDiveLots = null;
		}

		public static void FixHouseholdsInWorld()
		{
			Cleanup();
			Startup();
		}

		public static void Cleanup()
		{
			List<Household> list = new List<Household>();
			foreach (Household sHousehold in sHouseholdList)
			{
				if (sHousehold.LotHome != null)
				{
					if (sHousehold.LotHome.Household != sHousehold)
					{
						sHousehold.mLotHome = null;
					}
					else if (sHousehold == sNpcHousehold)
					{
						sHousehold.MoveOut();
					}
				}
				if (sHousehold.VirtualLotHome != null && !sHousehold.VirtualLotHome.VirtualSlotHouseholds.Contains(sHousehold))
				{
					sHousehold.SetVirtualLot(null);
				}
				List<SimDescription> allSimDescriptions = sHousehold.AllSimDescriptions;
				int num = 0;
				while (num < allSimDescriptions.Count)
				{
					if (allSimDescriptions[num] == null)
					{
						allSimDescriptions.RemoveAt(num);
					}
					else
					{
						num++;
					}
				}
			}
			foreach (Household sHousehold2 in sHouseholdList)
			{
				sHousehold2.LogDumpSummary();
				if (sHousehold2.IsSpecialHousehold)
				{
					continue;
				}
				if (sHousehold2.mParent == null)
				{
					list.Add(sHousehold2);
					continue;
				}
				if (sHousehold2.InWorld && sHousehold2.AllSimDescriptions.Count == 0)
				{
					list.Add(sHousehold2);
					continue;
				}
				bool flag = false;
				List<SimDescription> allSimDescriptions2 = sHousehold2.AllSimDescriptions;
				for (int i = 0; i < allSimDescriptions2.Count - 1; i++)
				{
					if (flag)
					{
						break;
					}
					for (int j = i + 1; j < allSimDescriptions2.Count; j++)
					{
						if (flag)
						{
							break;
						}
						if (allSimDescriptions2[i] == allSimDescriptions2[j])
						{
							list.Add(sHousehold2);
							flag = true;
						}
					}
				}
			}
			foreach (Household sHousehold3 in sHouseholdList)
			{
				if (list.Contains(sHousehold3) || sHousehold3.IsSpecialHousehold)
				{
					continue;
				}
				List<SimDescription> allSimDescriptions3 = sHousehold3.AllSimDescriptions;
				foreach (Household sHousehold4 in sHouseholdList)
				{
					if (list.Contains(sHousehold3) || sHousehold3.IsSpecialHousehold)
					{
						continue;
					}
					List<SimDescription> allSimDescriptions4 = sHousehold4.AllSimDescriptions;
					if (sHousehold4 == sHousehold3 || allSimDescriptions3.Count >= allSimDescriptions4.Count)
					{
						continue;
					}
					foreach (SimDescription item in allSimDescriptions3)
					{
						if (allSimDescriptions4.Contains(item))
						{
							if (sHousehold3.LotHome != null && sHousehold3.LotHome.Household == sHousehold3)
							{
								Lot lotHome = sHousehold3.LotHome;
								sHousehold3.MoveOut();
								lotHome.MoveIn(sHousehold4);
							}
							sHousehold3.AllSimDescriptions.Clear();
							list.Add(sHousehold3);
							break;
						}
					}
				}
			}
			foreach (Household sHousehold5 in sHouseholdList)
			{
				if (list.Contains(sHousehold5) || sHousehold5.IsSpecialHousehold)
				{
					continue;
				}
				int num2 = 0;
				while (num2 < sHousehold5.CurrentMembers.AllSimDescriptionList.Count)
				{
					SimDescription simDescription = sHousehold5.CurrentMembers.AllSimDescriptionList[num2];
					if (simDescription.Household == null)
					{
						simDescription.OnHouseholdChanged(sHousehold5, true);
					}
					else if (simDescription.Household != sHousehold5)
					{
						if (!list.Contains(simDescription.Household))
						{
							Household household = simDescription.Household;
							sHousehold5.Remove(simDescription);
							if (!household.Contains(simDescription))
							{
								household.Add(simDescription);
							}
							continue;
						}
						simDescription.OnHouseholdChanged(sHousehold5, true);
					}
					num2++;
				}
				if (sHousehold5.CurrentMembers.Count == 0)
				{
					list.Add(sHousehold5);
				}
			}
			bool flag2 = false;
			if (sTouristHousehold != null && !GameUtils.IsInstalled(ProductVersion.EP1))
			{
				if (!list.Contains(sTouristHousehold))
				{
					list.Add(sTouristHousehold);
				}
				flag2 = true;
			}
			foreach (Household item2 in list)
			{
				if (item2.Proxy != null)
				{
					Simulator.DestroyObject(item2.ObjectId);
					continue;
				}
				item2.Dispose();
				sHouseholdList.Remove(item2);
			}
			if (flag2)
			{
				sTouristHousehold = null;
			}
		}

		public static void CleanupBadlySavedInventories()
		{
			Household[] objects = Queries.GetObjects<Household>();
			List<SharedFridgeInventory> list = new List<SharedFridgeInventory>(Queries.GetObjects<SharedFridgeInventory>());
			List<SharedFamilyInventory> list2 = new List<SharedFamilyInventory>(Queries.GetObjects<SharedFamilyInventory>());
			Household[] array = objects;
			foreach (Household household in array)
			{
				if (list.Contains(household.SharedFridgeInventory))
				{
					list.Remove(household.SharedFridgeInventory);
				}
				if (list2.Contains(household.SharedFamilyInventory))
				{
					list2.Remove(household.SharedFamilyInventory);
				}
			}
			foreach (SharedFridgeInventory item in list)
			{
				Simulator.DestroyObject(item.ObjectId);
			}
			foreach (SharedFamilyInventory item2 in list2)
			{
				Simulator.DestroyObject(item2.ObjectId);
			}
		}

		public void CleanupRelationships()
		{
			foreach (SimDescription allSimDescription in AllSimDescriptions)
			{
				Relationship.RemoveSimDescriptionRelationships(allSimDescription);
			}
		}

		public void ExterminateHousehold()
		{
			foreach (SimDescription allSimDescription in AllSimDescriptions)
			{
				allSimDescription.Genealogy.ClearAllGenealogyInformation();
			}
		}

		public void OnHouseholdEvicted()
		{
			if (GameUtils.IsInstalled(ProductVersion.EP4))
			{
				OccultImaginaryFriend.ForceHouseholdImaginaryFriendsBackToInventory(this);
				BoardingSchool.RemoveAllSimsFromBoardingSchool(this);
			}
			if (GameUtils.IsInstalled(ProductVersion.EP9) && LotHome != null && LotHome.IsApartmentLot && IsActive)
			{
				RoommateManager.MakeAllRoommatesSelectable(this);
			}
			Occupation.OnHouseholdEvicted(this);
		}

		public static void CreateNpcHousehold()
		{
			if (sNpcHousehold != null)
			{
				return;
			}
			if (sCreatingNpcHousehold)
			{
				while (sNpcHousehold == null)
				{
					Simulator.Sleep(0u);
				}
				return;
			}
			sCreatingNpcHousehold = true;
			sNpcHousehold = Create();
			sNpcHousehold.Name = "NpcHousehold";
			sCreatingNpcHousehold = false;
		}

		public static void CreatePreviousTravelerHousehold()
		{
			if (sPreviousTravelerHousehold != null)
			{
				return;
			}
			if (sCreatingPreviousTravelerHousehold)
			{
				while (sPreviousTravelerHousehold == null)
				{
					Simulator.Sleep(0u);
				}
				return;
			}
			sCreatingPreviousTravelerHousehold = true;
			sPreviousTravelerHousehold = Create();
			sPreviousTravelerHousehold.Name = "Previous travelers";
			sCreatingPreviousTravelerHousehold = false;
		}

		public static void CreateTouristHousehold()
		{
			if (sTouristHousehold != null)
			{
				return;
			}
			if (sCreatingRolesHousehold)
			{
				while (sTouristHousehold == null)
				{
					Simulator.Sleep(0u);
				}
				return;
			}
			sCreatingRolesHousehold = true;
			sTouristHousehold = Create();
			sTouristHousehold.Name = "Tourist";
			sCreatingRolesHousehold = false;
		}

		public static void CreatePetHousehold()
		{
			if (sPetHousehold != null)
			{
				return;
			}
			if (sCreatingPetHousehold)
			{
				while (sPetHousehold == null)
				{
					Simulator.Sleep(0u);
				}
				return;
			}
			sCreatingPetHousehold = true;
			sPetHousehold = Create();
			sPetHousehold.Name = "PetHousehold";
			sCreatingPetHousehold = false;
		}

		public static void CreateAlienHousehold()
		{
			if (sAlienHousehold != null)
			{
				return;
			}
			if (sCreatingAlienHousehold)
			{
				while (sAlienHousehold == null)
				{
					Simulator.Sleep(0u);
				}
				return;
			}
			sCreatingAlienHousehold = true;
			sAlienHousehold = Create();
			sAlienHousehold.Name = "AlienHousehold";
			sCreatingAlienHousehold = false;
		}

		public static void CreateMermaidHousehold()
		{
			if (sMermaidHousehold != null)
			{
				return;
			}
			if (sCreatingMermaidHousehold)
			{
				while (sMermaidHousehold == null)
				{
					Simulator.Sleep(0u);
				}
				return;
			}
			sCreatingMermaidHousehold = true;
			sMermaidHousehold = Create();
			sMermaidHousehold.Name = "MermaidHousehold";
			sCreatingMermaidHousehold = false;
		}

		public static void SetMermaidHousehold(Household newMermaidHousehold)
		{
			if (sMermaidHousehold != newMermaidHousehold)
			{
				if (sMermaidHousehold != null)
				{
					DestroyMermaidHousehold();
				}
				sMermaidHousehold = newMermaidHousehold;
			}
		}

		public static void CreateServobotHousehold()
		{
			if (sServobotHousehold != null)
			{
				return;
			}
			if (sCreatingServobotHousehold)
			{
				while (sServobotHousehold == null)
				{
					Simulator.Sleep(0u);
				}
				return;
			}
			sCreatingServobotHousehold = true;
			sServobotHousehold = Create();
			sServobotHousehold.Name = "ServobotHousehold";
			sCreatingServobotHousehold = false;
		}

		public void SetName(string name)
		{
			mName = name;
		}

		public void SetLot(Lot lot)
		{
			if (lot == null || lot.IsWorldLot)
			{
				mLotHome = null;
				mLotId = 0uL;
				return;
			}
			Lot oldLot = ((mLotId != lot.LotId) ? LotManager.GetLot(mLotId) : lot);
			mLotHome = lot;
			mLotId = lot.LotId;
			foreach (Sim allActor in AllActors)
			{
				allActor.OnHomeLotChanged(oldLot, lot);
			}
			EventTracker.SendEvent(EventTypeId.kLotChosenForActiveHousehold, null, lot);
		}

		public void SetVirtualLot(Lot lot)
		{
			if (lot == null || lot.IsWorldLot)
			{
				mVirtualLotHome = null;
				mVirtualLotId = 0uL;
				return;
			}
			Lot oldLot = ((mVirtualLotId != lot.LotId) ? LotManager.GetLot(mVirtualLotId) : lot);
			mVirtualLotHome = lot;
			mVirtualLotId = lot.LotId;
			foreach (Sim allActor in AllActors)
			{
				allActor.OnHomeLotChanged(oldLot, mVirtualLotHome);
			}
		}

		public void GetNumberOfSimsAndPets(bool includePregnancyInCount, out int simCount, out int petCount)
		{
			petCount = (simCount = 0);
			if (IsActive)
			{
				if (GameStates.IsOnVacation)
				{
					GameStates.GetNumHouseholdMembersSimsAndPetsNotInWorldCountingPregnant(out simCount, out petCount);
				}
				else if (IntroTutorial.IsRunning)
				{
					List<Sim> list = new List<Sim>(IntroTutorial.SimsRemovedFromHousehold);
					foreach (Sim item in list)
					{
						if (item.IsHuman)
						{
							simCount++;
						}
						else
						{
							petCount++;
						}
					}
				}
			}
			else if (mMembers.Count > 0)
			{
				SimDescription simDescription = mMembers.AllSimDescriptionList[0];
				if (GameUtils.GetCurrentWorld() != simDescription.HomeWorld)
				{
					MiniSimDescription miniSimDescription = MiniSimDescription.Find(simDescription.SimDescriptionId);
					if (miniSimDescription != null)
					{
						simCount = miniSimDescription.NumSimMemberIncludingPregnant;
						petCount = miniSimDescription.NumPetMemberIncludingPregnant;
						return;
					}
				}
			}
			foreach (SimDescription allSimDescription in mMembers.AllSimDescriptionList)
			{
				if (allSimDescription.IsHuman)
				{
					if (includePregnancyInCount && allSimDescription.Pregnancy != null)
					{
						simCount += 2;
					}
					else
					{
						simCount++;
					}
				}
				else if (includePregnancyInCount && allSimDescription.Pregnancy != null)
				{
					petCount += 2;
				}
				else
				{
					petCount++;
				}
			}
		}

		public List<Sim> GetSimsOfType(CASAGSAvailabilityFlags type)
		{
			return mMembers.GetActorsOfType(type);
		}

		public List<Sim> GetRoommateSims()
		{
			List<Sim> list = new List<Sim>();
			if (RoommateManager != null)
			{
				foreach (Sim sim in mMembers.SimList)
				{
					if (RoommateManager.IsNPCRoommate(sim))
					{
						list.Add(sim);
					}
				}
			}
			return list;
		}

		public bool Contains(SimDescription simDescription)
		{
			return mMembers.AllSimDescriptionList.Contains(simDescription);
		}

		public bool HasMemberOnLot(Lot lot)
		{
			if (lot != null)
			{
				List<Sim> allActors = AllActors;
				foreach (Sim allActor in lot.GetAllActors())
				{
					if (allActors.Contains(allActor))
					{
						return true;
					}
				}
			}
			return false;
		}

		public SimDescription FindMember(ulong simDescriptionId)
		{
			foreach (SimDescription allSimDescription in mMembers.AllSimDescriptionList)
			{
				if (allSimDescription.SimDescriptionId == simDescriptionId)
				{
					return allSimDescription;
				}
			}
			return null;
		}

		public Sim FindSim(ulong simDescriptionId)
		{
			foreach (SimDescription allSimDescription in mMembers.AllSimDescriptionList)
			{
				if (allSimDescription.SimDescriptionId == simDescriptionId)
				{
					return allSimDescription.CreatedSim;
				}
			}
			return null;
		}

		public bool CanMergeWithHousehold(Household otherHouse, bool includePregnancy)
		{
			int simCount = 0;
			int petCount = 0;
			GetNumberOfSimsAndPets(includePregnancy, out simCount, out petCount);
			int num = simCount;
			int num2 = petCount;
			otherHouse.GetNumberOfSimsAndPets(includePregnancy, out simCount, out petCount);
			num += simCount;
			num2 += petCount;
			if (num + num2 > 10)
			{
				return false;
			}
			if (num > 8 || num2 > 6)
			{
				return false;
			}
			return true;
		}

		public bool CanAddSimDescriptionToHousehold(IMiniSimDescription miniSim)
		{
			return CanAddSimDescriptionToHousehold(miniSim, true);
		}

		public bool CanAddSimDescriptionToHousehold(IMiniSimDescription miniSim, bool includePregnancyInCount)
		{
			CASAgeGenderFlags cASAgeGenderFlags = miniSim.Species;
			if (cASAgeGenderFlags == CASAgeGenderFlags.None)
			{
				cASAgeGenderFlags = CASAgeGenderFlags.Human;
			}
			return CanAddSpeciesToHousehold(cASAgeGenderFlags, 1, includePregnancyInCount);
		}

		public bool CanAddSpeciesToHousehold(CASAgeGenderFlags species)
		{
			return CanAddSpeciesToHousehold(species, 1, true);
		}

		public bool CanAddSpeciesToHousehold(CASAgeGenderFlags species, int numToAdd, bool includePregnancyInCount)
		{
			if (species == CASAgeGenderFlags.Deer || species == CASAgeGenderFlags.Raccoon)
			{
				return false;
			}
			int simCount = 0;
			int petCount = 0;
			GetNumberOfSimsAndPets(includePregnancyInCount, out simCount, out petCount);
			if (simCount + petCount + numToAdd <= 10)
			{
				if (species == CASAgeGenderFlags.Human || species == CASAgeGenderFlags.None)
				{
					return simCount + numToAdd <= 8;
				}
				return petCount + numToAdd <= 6;
			}
			return false;
		}

		public Household ExtractRoommateSims()
		{
			Household household = Create();
			foreach (SimDescription allSimDescription in AllSimDescriptions)
			{
				if (RoommateManager != null && RoommateManager.IsNPCRoommate(allSimDescription))
				{
					Remove(allSimDescription, false);
					household.Add(allSimDescription);
				}
			}
			household.Name = Name;
			household.BioText = BioText;
			return household;
		}

		public bool CanSimBeAddedIfXSimAndYPetsRemoved(int numSimsRemoved, int numPetsRemoved)
		{
			int simCount = 0;
			int petCount = 0;
			GetNumberOfSimsAndPets(true, out simCount, out petCount);
			petCount -= numPetsRemoved;
			simCount -= numSimsRemoved;
			if (petCount >= 8)
			{
				return false;
			}
			if (simCount >= 8)
			{
				return false;
			}
			if (petCount + simCount >= 10)
			{
				return false;
			}
			return true;
		}

		public void InvalidateThumbnail()
		{
			ThumbnailManager.InvalidateHouseholdThumbnail(HouseholdId, HouseholdId, ThumbnailSizeMask.All);
		}

		private void OnMembersUpdated(bool invalidateThumbnails)
		{
			if (invalidateThumbnails)
			{
				InvalidateThumbnail();
			}
		}

		public void Add(SimDescription simDescription)
		{
			Sim createdSim = simDescription.CreatedSim;
			if (mMembers.Add(simDescription, createdSim))
			{
				Lot lotHome = simDescription.LotHome;
				simDescription.OnHouseholdChanged(this, true);
				if (createdSim != null)
				{
					if (HouseholdSimsChanged != null)
					{
						HouseholdSimsChanged(HouseholdEvent.kSimAdded, createdSim, null);
					}
					createdSim.Autonomy.AddLotKnownAbout(LotHome);
					createdSim.SetInventorysLot(LotHome);
					IOwnableVehicle ownableVehicle = createdSim.GetReservedVehicle() as IOwnableVehicle;
					if (ownableVehicle != null)
					{
						ownableVehicle.SetOwnerLot(LotHome);
					}
					ForeignVisitorsSituation foreignVisitorsSituation = ForeignVisitorsSituation.TryGetForeignVisitorsSituation(createdSim);
					if (foreignVisitorsSituation != null && foreignVisitorsSituation.Lot == createdSim.LotHome)
					{
						foreignVisitorsSituation.Exit();
					}
					AlienSituation situationOfType = createdSim.GetSituationOfType<AlienSituation>();
					if (situationOfType != null)
					{
						situationOfType.RemoveAlienFromSituation();
						situationOfType.Exit();
					}
					VisitSituation visitSituation = VisitSituation.FindVisitSituationInvolvingGuest(createdSim);
					if (visitSituation != null && visitSituation.Lot == createdSim.LotHome)
					{
						visitSituation.Exit();
					}
					VisitSituation visitSituation2 = VisitSituation.FindVisitSituationWithSimInHostList(createdSim);
					if (visitSituation2 != null && visitSituation2.Lot != createdSim.LotHome)
					{
						visitSituation2.OnParticipantHomeLotChanged(createdSim);
						VisitSituation.Create(createdSim, visitSituation2.Lot);
					}
					if (simDescription.IsPet && createdSim.LotCurrent == lotHome)
					{
						VisitSituation.Create(createdSim, lotHome);
					}
				}
				if (!IsSpecialHousehold)
				{
					bool flag = !simDescription.IsHuman;
					DateAndTime dateAndTime = SimClock.CurrentTime();
					if (flag)
					{
						if (mPetAddedToHousehold == null)
						{
							mPetAddedToHousehold = new PairedListDictionary<ulong, DateAndTime>();
						}
						if (!mPetAddedToHousehold.ContainsKey(simDescription.SimDescriptionId))
						{
							mPetAddedToHousehold.Add(simDescription.SimDescriptionId, dateAndTime);
						}
					}
					if (!RoommateManager.IsNPCRoommate(simDescription))
					{
						foreach (SimDescription allSimDescription in mMembers.AllSimDescriptionList)
						{
							if (allSimDescription == simDescription)
							{
								continue;
							}
							Relationship relationship = Relationship.Get(simDescription, allSimDescription, true);
							InformationLearnedAboutSim informationLearnedAboutSim = relationship.InformationAbout(simDescription);
							InformationLearnedAboutSim informationLearnedAboutSim2 = relationship.InformationAbout(allSimDescription);
							informationLearnedAboutSim.LearnInfoAboutHouseholdMember(allSimDescription, simDescription, true);
							informationLearnedAboutSim2.LearnInfoAboutHouseholdMember(simDescription, allSimDescription, true);
							if (relationship.CurrentLTR == LongTermRelationshipTypes.Stranger)
							{
								relationship.MakeAcquaintances();
							}
							DateAndTime value;
							if (flag && !allSimDescription.IsHuman && mPetAddedToHousehold != null && mPetAddedToHousehold.TryGetValue(allSimDescription.SimDescriptionId, out value))
							{
								if (SimClock.ElapsedTime(TimeUnit.Minutes, value, dateAndTime) <= kMinutesToBeConsideredLitterMates)
								{
									relationship.LTR.AddInteractionBit(LongTermRelationship.InteractionBits.AreLitterMates);
								}
								else
								{
									RemoveDescriptionIdFromPetAddedToHousehold(allSimDescription.SimDescriptionId);
								}
							}
							if (mPetAddedToHousehold != null && mPetAddedToHousehold.TryGetValue(allSimDescription.SimDescriptionId, out value) && SimClock.ElapsedTime(TimeUnit.Minutes, value, dateAndTime) > kMinutesToBeConsideredLitterMates)
							{
								RemoveDescriptionIdFromPetAddedToHousehold(allSimDescription.SimDescriptionId);
							}
						}
					}
					if (simDescription.IsAlien && GameUtils.IsInstalled(ProductVersion.EP8))
					{
						AddOutfitToWardrobe(AlienUtils.sAlienTeenFemaleOutfit);
						AddOutfitToWardrobe(AlienUtils.sAlienTeenMaleOutfit);
						AddOutfitToWardrobe(AlienUtils.sAlienAdultFemaleOutfit);
						AddOutfitToWardrobe(AlienUtils.sAlienAdultMaleOutfit);
						AddOutfitToWardrobe(AlienUtils.sAlienElderFemaleOutfit);
						AddOutfitToWardrobe(AlienUtils.sAlienElderMaleOutfit);
					}
				}
				if (this == ActiveHousehold)
				{
					simDescription.GetMiniSimForProtection().AddProtection(MiniSimDescription.ProtectionFlag.PartialFromPlayer);
					if (simDescription.IsPlantSim)
					{
						Tutorialette.TriggerLesson(Lessons.PlantSimMotives, null);
					}
				}
			}
			OnMembersUpdated(true);
			UpdateMotivesToLookAfterBabiesAndToddlers();
			UpdateMotivesToLookAfterPets();
		}

		public void AddSilent(SimDescription simDescription)
		{
			mMembers.Add(simDescription, simDescription.CreatedSim);
			OnMembersUpdated(true);
		}

		public void AddTemporary(SimDescription simDescription)
		{
			mMembers.Add(simDescription, simDescription.CreatedSim);
			simDescription.OnHouseholdChanged(this, false);
		}

		public void ClearSilent()
		{
			mMembers.AllSimDescriptionList.Clear();
			OnMembersUpdated(true);
		}

		public void RemoveDescriptionIdFromPetAddedToHousehold(ulong id)
		{
			if (mPetAddedToHousehold != null)
			{
				mPetAddedToHousehold.Remove(id);
				if (mPetAddedToHousehold.Count == 0)
				{
					mPetAddedToHousehold = null;
				}
			}
		}

		public void Remove(SimDescription simDescription)
		{
			Remove(simDescription, true);
		}

		public void RemoveSimKeepHousehold(SimDescription simDescription)
		{
			Remove(simDescription, false);
		}

		public void RemoveTemporary(SimDescription simDescription)
		{
			mMembers.Remove(simDescription);
			simDescription.OnHouseholdChanged(null, false);
		}

		public void FireSimRemovedEvent(SimDescription simDesc)
		{
			if (HouseholdSimsChanged != null && simDesc.CreatedSim != null)
			{
				HouseholdSimsChanged(HouseholdEvent.kSimRemoved, simDesc.CreatedSim, this);
			}
			HouseholdSimRemovedChangeFutureDescendants(simDesc);
		}

		private void Remove(SimDescription simDescription, bool deleteHouseholdIfEmpty)
		{
			if (IsServiceNpcHousehold && simDescription.VirtualLotHome != null)
			{
				simDescription.VirtualLotHome.VirtualMoveOut(simDescription);
			}
			if (simDescription.CreatedSim != null)
			{
				Sim createdSim = simDescription.CreatedSim;
				if (createdSim.LotCurrent != null)
				{
					createdSim.UpdateVisibleLotsForActiveHousehold(createdSim.LotCurrent);
				}
			}
			if (mMembers.Remove(simDescription))
			{
				simDescription.OnHouseholdChanged(null, true);
				if (HouseholdSimsChanged != null && simDescription.CreatedSim != null)
				{
					HouseholdSimsChanged(HouseholdEvent.kSimRemoved, simDescription.CreatedSim, this);
				}
				HouseholdSimRemovedChangeFutureDescendants(simDescription);
				if (ParentsLeavingTownSituation.Adults != null && ParentsLeavingTownSituation.Adults.Contains(simDescription.SimDescriptionId))
				{
					ParentsLeavingTownSituation parentsLeavingTownSituation = ParentsLeavingTownSituation.FindParentsGoneSituationForHousehold(this);
					parentsLeavingTownSituation.BringParentsBack();
				}
				RemoveDescriptionIdFromPetAddedToHousehold(simDescription.SimDescriptionId);
				if (mMembers.Count == 0 && deleteHouseholdIfEmpty)
				{
					HandleLastSimsDeath();
				}
			}
			OnMembersUpdated(true);
			UpdateMotivesToLookAfterPets();
		}

		private void HouseholdSimRemovedChangeFutureDescendants(SimDescription simDesc)
		{
			if (GameUtils.IsInstalled(ProductVersion.EP11))
			{
				FutureDescendantService instance = FutureDescendantService.GetInstance();
				if (instance != null)
				{
					instance.HouseholdSimRemoved(simDesc);
				}
			}
		}

		public void AddSims(List<Sim> sims, Household oldHousehold, bool bDeleteHouseholdIfEmpty, bool willBeActive)
		{
			bool flag = IsActive || willBeActive;
			foreach (Sim sim in sims)
			{
				SimDescription simDescription = sim.SimDescription;
				if (simDescription.ServiceHistory != ServiceType.None)
				{
					AddServiceUniform(simDescription.ServiceHistory);
				}
				if (flag)
				{
					if (!simDescription.IsMummy && !simDescription.IsRobot && !simDescription.IsImaginaryFriend && !simDescription.IsPlantSim && !sim.IsActiveFirefighter && !oldHousehold.IsAlienHousehold && !simDescription.IsMatureMermaid && simDescription.ReplaceHiddenCasParts())
					{
						sim.PushSwitchToOutfitInteraction(Sim.ClothesChangeReason.Force, OutfitCategories.Everyday);
					}
					if (simDescription.CreatedByService != null)
					{
						simDescription.CreatedByService.OnMoveInActiveHousehold(sim);
					}
				}
				if (oldHousehold != null)
				{
					oldHousehold.RemoveSim(sim, false, bDeleteHouseholdIfEmpty);
				}
				if (sim.Household != this)
				{
					Add(simDescription);
				}
			}
			AddWardrobeToWardrobe(oldHousehold.Wardrobe);
			AddServiceUniforms(oldHousehold.mServiceUniforms);
			if (flag)
			{
				foreach (Sim sim2 in sims)
				{
					sim2.OnBecameSelectable();
				}
				return;
			}
			foreach (Sim sim3 in sims)
			{
				sim3.OnBecameUnselectable();
			}
		}

		public void AddSelectableSimsToApartmentHousehold(List<Sim> simsToAdd, Household oldHousehold, bool bDeleteHouseholdIfEmpty, bool isActive)
		{
			if (LotHome == null || !LotHome.IsApartmentLot)
			{
				return;
			}
			for (int num = NumActorMembersCountingPregnancy + simsToAdd.Count - 8; num > 0; num--)
			{
				SimDescription randomObjectFromList = RandomUtil.GetRandomObjectFromList(SimDescriptions);
				Remove(randomObjectFromList, false);
				if (randomObjectFromList.CreatedSim != null)
				{
					Sim.MakeSimGoHome(randomObjectFromList.CreatedSim, false);
				}
			}
			List<SimDescription> list = new List<SimDescription>(SimDescriptions);
			AddSims(simsToAdd, oldHousehold, bDeleteHouseholdIfEmpty, isActive);
			if (!isActive)
			{
				return;
			}
			RoommateManager.StartAcceptingRoommates(8, this);
			foreach (SimDescription item in list)
			{
				RoommateManager.AddRoommate(item, this);
			}
		}

		public void AddSim(Sim sim)
		{
			if (sim.Household != this)
			{
				if (sim.Household != null)
				{
					sim.Household.RemoveSim(sim);
				}
				Add(sim.SimDescription);
				if (sim.IsSelectable)
				{
					sim.OnBecameSelectable();
				}
			}
		}

		public void RemoveSim(Sim sim, bool bDoCallbacks, bool bDeleteHouseholdIfEmpty)
		{
			bool isActive = IsActive;
			if (sim.Household == this)
			{
				Remove(sim.SimDescription, bDeleteHouseholdIfEmpty);
			}
			if (isActive && bDoCallbacks)
			{
				sim.OnBecameUnselectable();
			}
		}

		public void RemoveSim(Sim sim)
		{
			if (sim.Household == this)
			{
				Remove(sim.SimDescription);
				GetCaregiverRoutingMonitor(sim.LotCurrent, true);
			}
			if (!sim.IsSelectable)
			{
				sim.OnBecameUnselectable();
			}
		}

		public void OnMemberChanged(SimDescription simDescription, Sim member)
		{
			if (HouseholdSimsChanged != null)
			{
				if (simDescription.CreatedSim != null)
				{
					HouseholdSimsChanged(HouseholdEvent.kSimAdded, member, null);
				}
				else
				{
					HouseholdSimsChanged(HouseholdEvent.kSimRemoved, member, this);
					HouseholdSimRemovedChangeFutureDescendants(member.SimDescription);
				}
			}
			OnMembersUpdated(false);
		}

		public static void RoommateManagerPostWorldInit()
		{
			if (sRoommateManager == null)
			{
				sRoommateManager = new RoommateManager();
				sRoommateManager.Init();
			}
			else
			{
				sRoommateManager.FixUp();
			}
		}

		public static void RoommateManagerShutdown()
		{
			if (sRoommateManager != null)
			{
				sRoommateManager.Shutdown();
				sRoommateManager = null;
			}
		}

		public void UpdateMotivesToLookAfterBabiesAndToddlers()
		{
			if (IsSpecialHousehold && !IsFutureDescendantHousehold)
			{
				return;
			}
			if (IsThereABabyOrToddlerOnLot())
			{
				foreach (Sim sim in Sims)
				{
					if (sim.SimDescription.TeenOrAbove)
					{
						sim.Motives.CreateMotive(CommodityKind.LookAfterBabyOrToddler);
					}
				}
				return;
			}
			foreach (Sim sim2 in Sims)
			{
				sim2.Motives.RemoveMotive(CommodityKind.LookAfterBabyOrToddler);
			}
		}

		public bool IsThereABabyOrToddlerOnLot()
		{
			foreach (SimDescription simDescription in mMembers.SimDescriptionList)
			{
				if (simDescription.ToddlerOrBelow)
				{
					return true;
				}
			}
			return false;
		}

		public void UpdateMotivesToLookAfterPets()
		{
			if (!GameUtils.IsInstalled(ProductVersion.EP5) || IsSpecialHousehold)
			{
				return;
			}
			bool bHasDogs = false;
			bool bHasHorses = false;
			bool bHasCats = false;
			HasPetsOfType(out bHasDogs, out bHasHorses, out bHasCats);
			foreach (Sim sim in mMembers.SimList)
			{
				if (sim.SimDescription.TeenOrAbove)
				{
					Motives motives = sim.Motives;
					if (bHasDogs)
					{
						motives.CreateMotive(CommodityKind.LookAfterDog);
					}
					else
					{
						motives.RemoveMotive(CommodityKind.LookAfterDog);
					}
					if (bHasCats)
					{
						motives.CreateMotive(CommodityKind.LookAfterCat);
					}
					else
					{
						motives.RemoveMotive(CommodityKind.LookAfterCat);
					}
					if (bHasHorses)
					{
						motives.CreateMotive(CommodityKind.LookAfterHorse);
					}
					else
					{
						motives.RemoveMotive(CommodityKind.LookAfterHorse);
					}
				}
			}
		}

		public void HasPetsOfType(out bool bHasDogs, out bool bHasHorses, out bool bHasCats)
		{
			bHasHorses = false;
			bHasDogs = false;
			bHasCats = false;
			if (IsSpecialHousehold)
			{
				return;
			}
			foreach (SimDescription petSimDescription in mMembers.PetSimDescriptionList)
			{
				switch (petSimDescription.Species)
				{
				case CASAgeGenderFlags.Horse:
					bHasHorses = true;
					break;
				case CASAgeGenderFlags.Dog:
				case CASAgeGenderFlags.LittleDog:
					bHasDogs = true;
					break;
				case CASAgeGenderFlags.Cat:
					bHasCats = true;
					break;
				}
			}
		}

		public void AddGreetedLotToHousehold(Lot lot, ObjectGuid simBeingGreeted)
		{
			if (lot == null || lot.IsWorldLot)
			{
				return;
			}
			AddLearnRichInformation(lot, simBeingGreeted);
			if (!mGreetedLots.Contains(lot))
			{
				mGreetedLots.Add(lot);
			}
			if (simBeingGreeted != ObjectGuid.InvalidObjectGuid)
			{
				if (!mSimsGreetedOnLot.ContainsKey(lot.LotId))
				{
					mSimsGreetedOnLot.Add(lot.LotId, new List<ObjectGuid>());
				}
				if (!mSimsGreetedOnLot[lot.LotId].Contains(simBeingGreeted))
				{
					mSimsGreetedOnLot[lot.LotId].Add(simBeingGreeted);
				}
			}
		}

		private void AddLearnRichInformation(Lot lot, ObjectGuid simBeingGreeted)
		{
			bool sSuppressTNS = InformationLearnedAboutSim.sSuppressTNS;
			if (lot.Household != null)
			{
				foreach (Sim sim2 in Sims)
				{
					if (sim2.LotCurrent != lot || (IsTouristHousehold && !(sim2.ObjectId == simBeingGreeted)))
					{
						continue;
					}
					Sim sim = sim2.SocialComponent.FindSimIKnowBest(lot.Household.Sims);
					foreach (Sim sim3 in lot.Household.Sims)
					{
						InformationLearnedAboutSim.sSuppressTNS = !sim2.IsActiveSim || sim3 != sim;
						Relationship relationship = Relationship.Get(sim2, sim3, false);
						if (relationship != null)
						{
							relationship.InformationAbout(sim3).IsRichKnown = true;
						}
					}
				}
			}
			InformationLearnedAboutSim.sSuppressTNS = sSuppressTNS;
		}

		public void RemoveGreetedLotForHousehold(Lot lot, ObjectGuid simBeingUngreeted)
		{
			if (mGreetedLots.Remove(lot))
			{
				lot.LastDisplayedLevel = lot.CurrentLotDisplayLevel;
			}
			if (mSimsGreetedOnLot.ContainsKey(lot.LotId))
			{
				mSimsGreetedOnLot[lot.LotId].Remove(simBeingUngreeted);
				if (mSimsGreetedOnLot[lot.LotId].Count == 0)
				{
					mSimsGreetedOnLot.Remove(lot.LotId);
				}
			}
			if (!IsActive || !lot.HasVirtualResidentialSlots)
			{
				return;
			}
			Lot lot2 = ((PlumbBob.SelectedActor != null) ? PlumbBob.SelectedActor.LotHome : null);
			if (lot != lot2)
			{
				int num = (lot.DoesFoundationExistOnLot() ? 1 : 0);
				BuildableShell[] buildableShells = lot.BuildableShells;
				foreach (BuildableShell buildableShell in buildableShells)
				{
					num = Math.Min(buildableShell.Level, num);
				}
				if (LotManager.ActiveLot == lot)
				{
					lot.SetDisplayLevel(num);
				}
				lot.LastDisplayedLevel = num;
			}
		}

		public bool IsGreetedOnLot(Lot lot, ObjectGuid simToCheck)
		{
			if (lot.IsBaseCampLotType)
			{
				return true;
			}
			bool result = false;
			if (!IsServiceNpcHousehold && !IsTouristHousehold)
			{
				result = mGreetedLots.Contains(lot);
			}
			else if (simToCheck != ObjectGuid.InvalidObjectGuid && mSimsGreetedOnLot.ContainsKey(lot.LotId))
			{
				result = mSimsGreetedOnLot[lot.LotId].Contains(simToCheck);
			}
			return result;
		}

		public void AddWardrobeToWardrobe(List<ulong> otherWardrobe)
		{
			foreach (ulong item in otherWardrobe)
			{
				if (!mWardrobeCasParts.Contains(item))
				{
					mWardrobeCasParts.Add(item);
				}
			}
		}

		public void AddOutfitToWardrobe(ResourceKey outfitKey)
		{
			if (!(outfitKey != ResourceKey.kInvalidResourceKey))
			{
				return;
			}
			SimOutfit simOutfit = new SimOutfit(outfitKey);
			if (simOutfit == null)
			{
				return;
			}
			CASPart[] parts = simOutfit.Parts;
			for (int i = 0; i < parts.Length; i++)
			{
				CASPart cASPart = parts[i];
				if (!mWardrobeCasParts.Contains(cASPart.Key.InstanceId))
				{
					mWardrobeCasParts.Add(cASPart.Key.InstanceId);
				}
			}
		}

		public bool WardrobeHasPart(CASPart part)
		{
			if (mWardrobeCasParts.Contains(part.Key.InstanceId) || mWardrobeCasParts.Contains(part.ParentKey.InstanceId))
			{
				return true;
			}
			return false;
		}

		private void InitializeWardrobe()
		{
			foreach (SimDescription simDescription in SimDescriptions)
			{
				if (simDescription.CareerManager == null)
				{
					continue;
				}
				foreach (Career allCareer in simDescription.CareerManager.AllCareers)
				{
					CareerLevel careerLevel = allCareer.CurLevel;
					if (careerLevel != null)
					{
						int level2 = careerLevel.Level;
						CareerLevel[] array = new CareerLevel[careerLevel.Level + 2];
						do
						{
							int level = careerLevel.Level;
							array[level] = careerLevel;
							AddOutfitToWardrobe(careerLevel.GetCareerUniformKey(CASAgeGenderFlags.Adult, CASAgeGenderFlags.Male));
							AddOutfitToWardrobe(careerLevel.GetCareerUniformKey(CASAgeGenderFlags.Adult, CASAgeGenderFlags.Female));
							AddOutfitToWardrobe(careerLevel.GetCareerUniformKey(CASAgeGenderFlags.Elder, CASAgeGenderFlags.Male));
							AddOutfitToWardrobe(careerLevel.GetCareerUniformKey(CASAgeGenderFlags.Elder, CASAgeGenderFlags.Female));
							careerLevel = careerLevel.LastLevel;
						}
						while (careerLevel != null);
					}
				}
			}
		}

		public void AddServiceUniform(ServiceType services)
		{
			foreach (ulong value in Enum.GetValues(typeof(ServiceType)))
			{
				ServiceType serviceType = (ServiceType)value;
				if ((int)(mServiceUniforms & serviceType) != 0 || (int)(services & serviceType) == 0)
				{
					continue;
				}
				string npc = serviceType.ToString();
				ResourceKey uniform;
				string uniformName;
				if (ServiceNPCSpecifications.TryGetUniform(npc, CASAgeGenderFlags.Male, out uniform, out uniformName))
				{
					SimOutfit simOutfit = new SimOutfit(uniform);
					if (simOutfit.IsValid)
					{
						mServiceUniforms |= serviceType;
						AddOutfitToWardrobe(uniform);
					}
				}
				if (ServiceNPCSpecifications.TryGetUniform(npc, CASAgeGenderFlags.Female, out uniform, out uniformName))
				{
					SimOutfit simOutfit2 = new SimOutfit(uniform);
					if (simOutfit2.IsValid)
					{
						mServiceUniforms |= serviceType;
						AddOutfitToWardrobe(uniform);
					}
				}
			}
		}

		public void AddServiceUniforms(ServiceType services)
		{
			AddServiceUniform(services);
		}

		public void SetParentFreeVacationTrigger(bool showedLastCall, bool acceptedLastCall)
		{
			if (!IsActive)
			{
				return;
			}
			ParentsLeavingTownSituation parentsLeavingTownSituation = ParentsLeavingTownSituation.FindParentsGoneSituationForHousehold(this);
			if (GameUtils.IsInstalled(ProductVersion.EP4))
			{
				if ((parentsLeavingTownSituation == null || !parentsLeavingTownSituation.AreParentsOutOfTown()) && mParentFreeVacationTrigger == AlarmHandle.kInvalidHandle)
				{
					float time = ParentsLeavingTownSituation.NextCheckTime(showedLastCall, acceptedLastCall);
					mParentFreeVacationTrigger = AlarmManager.Global.AddAlarm(time, TimeUnit.Hours, TriggerParentVacations, "Trigger Parents Vacation", AlarmType.AlwaysPersisted, this);
					AlarmManager.Global.AlarmWillYield(mParentFreeVacationTrigger);
				}
			}
			else
			{
				TeenParty.CollapseTeenPartyScenario(this);
			}
		}

		private void TriggerParentVacations()
		{
			mParentFreeVacationTrigger = AlarmHandle.kInvalidHandle;
			if (!GameUtils.IsInstalled(ProductVersion.EP4) || !IsActive || ParentsLeavingTownSituation.FindParentsGoneSituationForHousehold(this) != null)
			{
				return;
			}
			bool showedLastCall = false;
			List<Sim> teens;
			List<Sim> adults;
			if (ParentsLeavingTownSituation.ShouldShowOptionOfLeavingTown(this) && ParentsLeavingTownSituation.TryGetAdultsAndTeens(this, out teens, out adults))
			{
				showedLastCall = true;
				if (ParentsLeavingTownSituation.TryShowingDialogForVacation(this, teens, adults))
				{
					return;
				}
			}
			SetParentFreeVacationTrigger(showedLastCall, false);
		}

		public void ResetParentVacationsTrigger()
		{
			ParentsLeavingTownSituation parentsLeavingTownSituation = ParentsLeavingTownSituation.FindParentsGoneSituationForHousehold(this);
			if (parentsLeavingTownSituation != null && parentsLeavingTownSituation.AreParentsOutOfTown())
			{
				parentsLeavingTownSituation.BringParentsBack();
			}
			RemoveParentsFreeVacationAlarm();
		}

		public void ResetVacationTriggerIfNeeded()
		{
			if (mParentFreeVacationTrigger == AlarmHandle.kInvalidHandle && ParentsLeavingTownSituation.FindParentsGoneSituationForHousehold(this) == null)
			{
				SetParentFreeVacationTrigger(false, false);
			}
		}

		public void RemoveParentsFreeVacationAlarm()
		{
			if (mParentFreeVacationTrigger != AlarmHandle.kInvalidHandle)
			{
				AlarmManager.Global.RemoveAlarm(mParentFreeVacationTrigger);
			}
			mParentFreeVacationTrigger = AlarmHandle.kInvalidHandle;
		}

		public void SetSocialWorkerTrigger(Sim actor, CommodityKind failureCommodity)
		{
			SocialWorkerChildAbuse instance = SocialWorkerChildAbuse.Instance;
			if (instance != null && IsActive && !mbHouseholdUnderSocialServiceWatch && !instance.IsServiceRequested(mLotHome) && !instance.IsAnySimAssignedToLot(mLotHome))
			{
				mbHouseholdUnderSocialServiceWatch = true;
				ShowSocialWorkerWarningTns(actor, failureCommodity);
				float kDaycareHoursToCheckForSocialWorkerTrigger = kHoursToCheckForSocialWorkerTrigger;
				if (DaycareWorkdaySituation.GetDaycareWorkdaySituationForLot(mLotHome) != null)
				{
					kDaycareHoursToCheckForSocialWorkerTrigger = Daycare.kDaycareHoursToCheckForSocialWorkerTrigger;
				}
				mSocialWorkerTrigger = AlarmManager.Global.AddAlarm(kDaycareHoursToCheckForSocialWorkerTrigger, TimeUnit.Hours, TriggerSocialWorkerForChildAbuse, "Trigger Social Worker", AlarmType.DeleteOnReset, this);
			}
		}

		private void TriggerSocialWorkerForChildAbuse()
		{
			SocialWorkerChildAbuse instance = SocialWorkerChildAbuse.Instance;
			if (instance == null)
			{
				return;
			}
			List<Sim> list = new List<Sim>(AllActors);
			DaycareWorkdaySituation daycareWorkdaySituationForLot = DaycareWorkdaySituation.GetDaycareWorkdaySituationForLot(LotHome);
			if (daycareWorkdaySituationForLot != null)
			{
				foreach (ulong childSimDescriptionId in daycareWorkdaySituationForLot.ChildSimDescriptionIds)
				{
					SimDescription simDescription = SimDescription.Find(childSimDescriptionId);
					list.Add(simDescription.CreatedSim);
				}
			}
			foreach (Sim item in list)
			{
				if (item.IsPetBelowSocialWorkerThresholds() || item.IsChildBelowSocialWorkerThresholds())
				{
					instance.MakeServiceRequest(mLotHome, true, ObjectGuid.InvalidObjectGuid);
					break;
				}
			}
			mbHouseholdUnderSocialServiceWatch = false;
		}

		public void ResetSocialWorkerTrigger()
		{
			mbHouseholdUnderSocialServiceWatch = false;
			AlarmManager.Global.RemoveAlarm(mSocialWorkerTrigger);
			mSocialWorkerTrigger = AlarmHandle.kInvalidHandle;
		}

		private void ShowSocialWorkerWarningTns(Sim actor, CommodityKind failureCommodity)
		{
			bool flag = (actor.IsPet ? (CurrentMembers.PetCount > 1) : (GetNumberOfKids() > 1));
			bool flag2 = DaycareSituation.GetDaycareSituationForChild(actor) != null && !actor.IsPet;
			string entryKey;
			switch (failureCommodity)
			{
			default:
				return;
			case CommodityKind.Hunger:
				if (flag2)
				{
					entryKey = "Gameplay/ActiveCareers/Daycare:TnsMessage_SocialWorker_Starving";
				}
				else if (actor.IsPet)
				{
					entryKey = (flag ? "Gameplay/Actors/Sim:StarvingSocialWorker_MultiplePets" : "Gameplay/Actors/Sim:StarvingSocialWorkerPet");
				}
				else
				{
					entryKey = (flag ? "Gameplay/Actors/Sim:StarvingSocialWorker_MultipleKids" : "Gameplay/Actors/Sim:StarvingSocialWorker");
				}
				break;
			case CommodityKind.Social:
				if (flag2)
				{
					entryKey = "Gameplay/ActiveCareers/Daycare:TnsMessage_SocialWorker_Desolate";
				}
				else if (actor.IsPet)
				{
					entryKey = (flag ? "Gameplay/Actors/Sim:DesolateSocialWorker_MultiplePets" : "Gameplay/Actors/Sim:DesolateSocialWorkerPet");
				}
				else
				{
					entryKey = (flag ? "Gameplay/Actors/Sim:DesolateSocialWorker_MultipleKids" : "Gameplay/Actors/Sim:DesolateSocialWorker");
				}
				break;
			case CommodityKind.Temperature:
			{
				float value = actor.Motives.GetValue(CommodityKind.Temperature);
				string text = ((value > 0f) ? "TooHot" : "TooCold");
				if (flag2)
				{
					entryKey = "Gameplay/ActiveCareers/Daycare:TnsMessage_SocialWorker_" + text;
				}
				else
				{
					entryKey = (flag ? ("Gameplay/Actors/Sim:" + text + "SocialWorker_MultipleKids") : ("Gameplay/Actors/Sim:" + text + "SocialWorker"));
				}
				break;
			}
			}
			string text2 = Localization.LocalizeString(actor.IsFemale, entryKey, actor);
			if (flag2)
			{
				StyledNotification.Format format = new StyledNotification.Format(text2, actor.ObjectId, ObjectGuid.InvalidObjectGuid, StyledNotification.NotificationStyle.kGameMessageNegative);
				StyledNotification.Show(format);
			}
			else
			{
				actor.ShowTNSIfSelectable(text2, StyledNotification.NotificationStyle.kGameMessageNegative);
			}
		}

		public int GetNumberOfKids()
		{
			int num = 0;
			foreach (SimDescription simDescription in SimDescriptions)
			{
				if (simDescription.ChildOrBelow)
				{
					num++;
				}
			}
			return num;
		}

		public int GetNumberOfRoommates()
		{
			int num = 0;
			if (RoommateManager != null)
			{
				foreach (SimDescription simDescription in SimDescriptions)
				{
					if (RoommateManager.IsNPCRoommate(simDescription))
					{
						num++;
					}
				}
			}
			return num;
		}

		public void SetRepomanRevisitTrigger()
		{
			if (IsActive && mRepomanTrigger == AlarmHandle.kInvalidHandle)
			{
				mRepomanTrigger = AlarmManager.Global.AddAlarm(kHoursReTriggerRepoman, TimeUnit.Hours, TriggerRepoman, "Trigger Repoman", AlarmType.DeleteOnReset, this);
			}
		}

		private void TriggerRepoman()
		{
			Repoman instance = Repoman.Instance;
			if (instance != null && !instance.IsServiceRequested(mLotHome) && !instance.IsAnySimAssignedToLot(mLotHome))
			{
				instance.MakeServiceRequest(mLotHome, true, ObjectGuid.InvalidObjectGuid);
			}
			mRepomanTrigger = AlarmHandle.kInvalidHandle;
		}

		public void LogDumpSummary()
		{
		}

		public void LogDumpDetails()
		{
			foreach (Sim actor in mMembers.ActorList)
			{
				Sim sim = actor;
			}
		}

		public void HandleLastSimsDeath()
		{
			MoveOut();
			Destroy();
		}

		public int NetWorth()
		{
			return mFamilyFunds + ComputeNetWorthOfObjectsInHousehold(true);
		}

		public int CalculateTotalWorth()
		{
			int num = mFamilyFunds;
			if (mLotHome != null)
			{
				num += mLotHome.Cost;
			}
			return num;
		}

		public void EnsureMinimumFunds()
		{
			if (!IsActive && !IsPreviousTravelerHousehold && FamilyFunds < kMinFamilyFunds)
			{
				mFamilyFunds = Math.Max(kMinFamilyFunds, 0);
			}
		}

		public uint TotalMoneySaved(int index)
		{
			if (index >= 3)
			{
				return 0u;
			}
			return mMoneySaved[index];
		}

		public void MoneySaved(int index, uint amount)
		{
			if (index < 3)
			{
				mMoneySaved[index] += amount;
			}
		}

		public int ComputeNetWorthOfObjectsInHousehold(bool includeObjectsRemovedOnEvict)
		{
			int num = 0;
			if (mLotId != 0)
			{
				Lot lot = LotManager.GetLot(mLotId);
				if (lot != null)
				{
					GameObject[] objects = lot.GetObjects<GameObject>();
					foreach (GameObject gameObject in objects)
					{
						if (!(gameObject is Sim) && !(gameObject is PlumbBob) && (includeObjectsRemovedOnEvict || gameObject.StaysAfterEvict()))
						{
							num += gameObject.Value;
						}
					}
				}
			}
			return num;
		}

		public WorldName GetHomeWorld()
		{
			return AllSimDescriptions[0].HomeWorld;
		}

		internal void MoveToPreviousTravelerHousehold()
		{
			PlumbBob.SelectActor(null);
			CreatePreviousTravelerHousehold();
			while (AllSimDescriptions.Count > 0)
			{
				SimDescription simDescription = AllSimDescriptions[0];
				if (simDescription.CreatedSim != null)
				{
					simDescription.CreatedSim.Destroy();
				}
				Remove(simDescription);
				sPreviousTravelerHousehold.Add(simDescription);
			}
			Destroy();
			Simulator.Sleep(0u);
		}

		internal void SetupVacationAlarms()
		{
			OneDayPassed();
			mDailyVacationAlarm = AlarmManager.Global.AddAlarmDay(0f, DaysOfTheWeek.All, OneDayPassed, "Daily Vacation Alarm", AlarmType.AlwaysPersisted, this);
			AlarmManager.Global.AlarmWillYield(mDailyVacationAlarm);
			mTriggerVacationEventAlarm = AlarmManager.Global.AddAlarm(kOnVacationTriggerTime, TimeUnit.Minutes, OnTriggerVacationEvent, "Initial On Vacation Trigger", AlarmType.AlwaysPersisted, this);
		}

		internal void RemoveVacationAlarms()
		{
			AlarmManager.Global.RemoveAlarm(mDailyVacationAlarm);
			AlarmManager.Global.RemoveAlarm(mLastDayAlarm);
			AlarmManager.Global.RemoveAlarm(mTriggerVacationEventAlarm);
			if (mTriggerUniversityReturnFlowAlarm != AlarmHandle.kInvalidHandle)
			{
				AlarmManager.Global.RemoveAlarm(mTriggerUniversityReturnFlowAlarm);
				mTriggerUniversityReturnFlowAlarm = AlarmHandle.kInvalidHandle;
			}
		}

		private void OnTriggerVacationEvent()
		{
			WorldName currentWorld = GameUtils.GetCurrentWorld();
			int tripLength = GameStates.TripLength;
			foreach (Sim allActor in AllActors)
			{
				foreach (Sim allActor2 in AllActors)
				{
					EventTracker.SendEvent(new TravelUtil.TravelEvent(EventTypeId.kLeftForVacation, allActor, (allActor == allActor2) ? null : allActor2, currentWorld, tripLength));
				}
			}
		}

		private void OneDayPassed()
		{
			GameStates.CurrentDayOfTrip++;
			if (PlumbBob.SelectedActor != null)
			{
				(Sims3.Gameplay.UI.Responder.Instance.HudModel as HudModel).OnSimAgeChanged(PlumbBob.SelectedActor.ObjectId);
			}
			if (GameUtils.IsUniversityWorld())
			{
				OneDayPassedUniversityUpdates();
			}
			else if (GameUtils.IsFutureWorld())
			{
				OneDayPassedFutureUpdates();
			}
			else
			{
				OneDayPassedVacationUpdates();
			}
		}

		private void OneDayPassedVacationUpdates()
		{
			if (GameStates.CurrentDayOfTrip == GameStates.TripLength)
			{
				if (!GameStates.IsTravelling)
				{
					StyledNotification.Format format = new StyledNotification.Format(Localization.LocalizeString("Gameplay/Vacation:OneDayLeft"), StyledNotification.NotificationStyle.kSystemMessage);
					StyledNotification.Show(format);
				}
				float time = SimClock.HoursUntil(12f);
				mLastDayAlarm = AlarmManager.Global.AddAlarm(time, TimeUnit.Hours, HalfDayLeft, "Half Day left TNS", AlarmType.AlwaysPersisted, this);
			}
			else
			{
				if (GameStates.CurrentDayOfTrip <= GameStates.TripLength)
				{
					return;
				}
				bool flag = false;
				if (!GameStates.IsTravelling)
				{
					foreach (Sim allActor in AllActors)
					{
						allActor.VisaManager.UpdateDaysSpentInWorld(GameUtils.GetCurrentWorld(), GameStates.CurrentDayOfTrip - 1);
						if (allActor.IsDying())
						{
							flag = true;
						}
					}
				}
				GameStates.StopSnappingPicturesIfNeccessary();
				HudModel hudModel = Sims3.UI.Responder.Instance.HudModel as HudModel;
				if (hudModel != null)
				{
					if (!flag)
					{
						TravelUtil.PlayerMadeTravelRequest = true;
					}
					Simulator.AddObject(new OneShotFunctionTask(ShowTripOverDialog));
				}
				if (!flag)
				{
					GameStates.UpdateTelemetryAndTriggerTravelBackToHomeWorld();
				}
			}
		}

		private void OneDayPassedUniversityUpdates()
		{
			try
			{
				if (GameStates.CurrentDayOfTrip == GameStates.TripLength)
				{
					ReportCardHelper reportCardHelper = new ReportCardHelper();
					foreach (SimDescription simDescription in ActiveHousehold.SimDescriptions)
					{
						if (simDescription != null && simDescription.OccupationAsAcademicCareer != null)
						{
							reportCardHelper.AddGPA(simDescription.SimDescriptionId, simDescription.OccupationAsAcademicCareer.GetGradeAsLetter());
						}
					}
					float time = SimClock.HoursUntil(kWhenReportCardArrives);
					AlarmManager.Global.AddAlarm(time, TimeUnit.Hours, reportCardHelper.ReportCardArrives, "Report Card Arrives", AlarmType.AlwaysPersisted, this);
					foreach (Household sHousehold in sHouseholdList)
					{
						if (sHousehold == null || sHousehold.IsPreviousTravelerHousehold)
						{
							continue;
						}
						foreach (SimDescription simDescription2 in sHousehold.SimDescriptions)
						{
							if (simDescription2 != null)
							{
								AcademicCareer occupationAsAcademicCareer = simDescription2.OccupationAsAcademicCareer;
								if (occupationAsAcademicCareer != null)
								{
									occupationAsAcademicCareer.OnTermCompleted();
								}
							}
						}
					}
					time = SimClock.HoursUntil(kWhenOneHourLeftTNSAppears);
					mLastDayAlarm = AlarmManager.Global.AddAlarm(time, TimeUnit.Hours, OneHourLeft, "One Hour left TNS", AlarmType.AlwaysPersisted, this);
					time = SimClock.HoursUntil(kWhenSimsStartLeaving);
					mTriggerUniversityReturnFlowAlarm = AlarmManager.Global.AddAlarm(time, TimeUnit.Hours, BeginReturnFromUniversityFlow, "Start University Return Home Flow Alarm", AlarmType.AlwaysPersisted, this);
				}
				else if (GameStates.CurrentDayOfTrip > GameStates.TripLength)
				{
					bool flag = false;
					if (!GameStates.IsTravelling)
					{
						foreach (Sim allActor in AllActors)
						{
							if (allActor != null && allActor.IsDying())
							{
								flag = true;
							}
						}
					}
					GameStates.StopSnappingPicturesIfNeccessary();
					HudModel hudModel = Sims3.UI.Responder.Instance.HudModel as HudModel;
					if (hudModel != null)
					{
						if (!flag)
						{
							TravelUtil.PlayerMadeTravelRequest = true;
						}
						Simulator.AddObject(new OneShotFunctionTask(ShowTripOverDialog));
					}
					if (!flag)
					{
						GameStates.ReturnFromVacationWorld();
					}
				}
				else if (GameStates.CurrentDayOfTrip <= 1)
				{
					AlarmManager.Global.RemoveAlarm(mAtUnivTutorialAlarm);
					mAtUnivTutorialAlarm = AlarmHandle.kInvalidHandle;
					AlarmManager.Global.RemoveAlarm(mDormsTutorialAlarm);
					mDormsTutorialAlarm = AlarmHandle.kInvalidHandle;
					mAtUnivTutorialAlarm = AlarmManager.Global.AddAlarmDay(kTimeAtUnivTutorial, DaysOfTheWeek.All, TriggerAtUniversityTutorial, "At University Lesson", AlarmType.AlwaysPersisted, null);
					mDormsTutorialAlarm = AlarmManager.Global.AddAlarmDay(kTimeDormsTutorial, DaysOfTheWeek.All, TriggerDormsTutorial, "Dorms Lesson", AlarmType.AlwaysPersisted, null);
				}
				else if (GameStates.CurrentDayOfTrip == GameStates.TripLength - 1)
				{
					float time2 = SimClock.HoursUntil(kWhenOneDayLeftTNSAppears);
					mLastDayAlarm = AlarmManager.Global.AddAlarm(time2, TimeUnit.Hours, OneDayLeft, "One Day left TNS", AlarmType.AlwaysPersisted, this);
				}
			}
			catch (ResetException)
			{
				throw;
			}
			catch (Exception)
			{
			}
		}

		private void OneDayPassedFutureUpdates()
		{
		}

		private void OneDayLeft()
		{
			StyledNotification.Format format = new StyledNotification.Format(Localization.LocalizeString("Gameplay/University:OneDayLeft"), StyledNotification.NotificationStyle.kSystemMessage);
			StyledNotification.Show(format);
			mLastDayAlarm = AlarmHandle.kInvalidHandle;
		}

		private void ShowTripOverDialog()
		{
			HudModel hudModel = Sims3.UI.Responder.Instance.HudModel as HudModel;
			if (hudModel != null)
			{
				WorldName currentWorld = GameUtils.GetCurrentWorld();
				string text = hudModel.LocationName(currentWorld);
				SimpleMessageDialog.Show(TravelUtil.LocalizeString("TripOverCaption"), TravelUtil.LocalizeString("TripOverText", text), ModalDialog.PauseMode.PauseSimulator);
			}
		}

		private void BeginReturnFromUniversityFlow()
		{
			List<Sim> list = new List<Sim>();
			foreach (Sim allActor in AllActors)
			{
				if (!RoommateManager.IsNPCRoommate(allActor))
				{
					list.Add(allActor);
				}
			}
			List<Sim> roommateSims = GetRoommateSims();
			TravelUtil.TriggerTravelHomeFromUniversity(list, roommateSims);
		}

		private void HalfDayLeft()
		{
			float time = SimClock.HoursUntil(23f);
			mLastDayAlarm = AlarmManager.Global.AddAlarm(time, TimeUnit.Hours, OneHourLeft, "One Hour left TNS", AlarmType.AlwaysPersisted, this);
			if (GameUtils.IsUniversityWorld())
			{
				StyledNotification.Format format = new StyledNotification.Format(Localization.LocalizeString("Gameplay/University:HalfDayLeft"), StyledNotification.NotificationStyle.kSystemMessage);
				StyledNotification.Show(format);
			}
			else
			{
				StyledNotification.Format format2 = new StyledNotification.Format(Localization.LocalizeString("Gameplay/Vacation:HalfDayLeft"), StyledNotification.NotificationStyle.kSystemMessage);
				StyledNotification.Show(format2);
			}
		}

		private void OneHourLeft()
		{
			mLastDayAlarm = AlarmHandle.kInvalidHandle;
			if (GameUtils.IsUniversityWorld())
			{
				StyledNotification.Format format = new StyledNotification.Format(Localization.LocalizeString("Gameplay/University:OneHourLeft"), StyledNotification.NotificationStyle.kSystemMessage);
				StyledNotification.Show(format);
			}
			else
			{
				StyledNotification.Format format2 = new StyledNotification.Format(Localization.LocalizeString("Gameplay/Vacation:OneHourLeft"), StyledNotification.NotificationStyle.kSystemMessage);
				StyledNotification.Show(format2);
			}
		}

		private static void TriggerAtUniversityTutorial()
		{
			Tutorialette.TriggerLesson(Lessons.AtUniversity, null);
			AlarmManager.Global.RemoveAlarm(mAtUnivTutorialAlarm);
			mAtUnivTutorialAlarm = AlarmHandle.kInvalidHandle;
		}

		private static void TriggerDormsTutorial()
		{
			Tutorialette.TriggerLesson(Lessons.Dormitory, null);
			AlarmManager.Global.RemoveAlarm(mDormsTutorialAlarm);
			mDormsTutorialAlarm = AlarmHandle.kInvalidHandle;
		}

		internal void MergeTravelData(Household travelHouse)
		{
			mName = travelHouse.mName;
			mFamilyFunds = travelHouse.mFamilyFunds;
			mBioText = travelHouse.mBioText;
			mbLifetimeHappinessNotificationShown = travelHouse.mbLifetimeHappinessNotificationShown;
			mMoneySaved = travelHouse.mMoneySaved;
			mAncientCoinCount = travelHouse.mAncientCoinCount;
			UniqueObjectsObtained = travelHouse.UniqueObjectsObtained;
			mKeystonePanelsUsed = travelHouse.mKeystonePanelsUsed;
			mCompletedHouseholdOpportunities = travelHouse.mCompletedHouseholdOpportunities;
			mWardrobeCasParts = travelHouse.Wardrobe;
			mServiceUniforms = travelHouse.mServiceUniforms;
			RealEstateManager.PurgingFromTravel = true;
			RealEstateManager = travelHouse.RealEstateManager;
		}

		public void AddOpenedNamedKeystonePanel(string keystonePanelName)
		{
			WorldName currentWorld = GameUtils.GetCurrentWorld();
			if (mKeystonePanelsUsed == null)
			{
				mKeystonePanelsUsed = new PairedListDictionary<WorldName, List<string>>();
			}
			if (!mKeystonePanelsUsed.ContainsKey(currentWorld))
			{
				mKeystonePanelsUsed[currentWorld] = new List<string>();
			}
			mKeystonePanelsUsed[currentWorld].Add(keystonePanelName);
		}

		public void CharacterExport(CustomXmlWriter writer)
		{
			writer.WriteStartElement("Household");
			writer.WriteElementString("Name", Name);
			writer.WriteElementString("ID", HouseholdId.ToString());
			writer.WriteElementString("Funds", FamilyFunds.ToString());
			writer.WriteElementString("Description", BioText);
			writer.WriteEndElement();
		}

		public bool GiveIngredients()
		{
			bool flag = false;
			if (!Sims3.SimIFace.Environment.HasEditInGameModeSwitch && SharedFridgeInventory != null && SharedFridgeInventory.Inventory != null)
			{
				Inventory inventory = SharedFridgeInventory.Inventory;
				foreach (Recipe value in Recipe.NameToRecipeHash.Values)
				{
					if (value.IsSnack || value.CookingSkillLevelRequired != 0)
					{
						continue;
					}
					foreach (KeyValuePair<IngredientData, int> ingredient in value.Ingredients)
					{
						if (!(ingredient.Key.Key == "VampireFruit"))
						{
							int number = ingredient.Value * kNumServingsOnStartup;
							flag &= Ingredient.AddIngredientsToInventory(inventory, number, ingredient.Key.Key, Recipe.kFridgeQualityOfIngredientsPurchased, false, PlayerDisclosure.Exposed);
						}
					}
				}
			}
			return flag;
		}

		public Sim GetRandomNonRoommateSim()
		{
			List<Sim> list = new List<Sim>();
			foreach (Sim sim in Sims)
			{
				if (RoommateManager == null || !RoommateManager.IsNPCRoommate(sim))
				{
					list.Add(sim);
				}
			}
			if (list.Count > 0)
			{
				return RandomUtil.GetRandomObjectFromList(list);
			}
			return null;
		}

		internal void PrepareToBecomeActiveHousehold()
		{
			Sim.Placeholder[] objects = Queries.GetObjects<Sim.Placeholder>();
			Sim.Placeholder[] array = objects;
			foreach (Sim.Placeholder placeholder in array)
			{
				if (placeholder.SimDescription == null || placeholder.SimDescription.Household != this || placeholder is CaregiverRoutingMonitor.ChildPlaceholder)
				{
					continue;
				}
				foreach (Situation item in new List<Situation>(Situation.sAllSituations))
				{
					AgeUpNpcSituation ageUpNpcSituation = item as AgeUpNpcSituation;
					if (ageUpNpcSituation != null && ageUpNpcSituation.SimDescription == placeholder.SimDescription)
					{
						ageUpNpcSituation.Exit();
					}
				}
			}
			if (AllActors.Count != AllSimDescriptions.Count)
			{
				Vector3 position = LotHome.EntryPoint();
				foreach (SimDescription allSimDescription in AllSimDescriptions)
				{
					if (allSimDescription.CreatedSim == null && allSimDescription.IsEnrolledInBoardingSchool())
					{
						continue;
					}
					bool flag = true;
					foreach (Sim allActor in AllActors)
					{
						if (allActor.SimDescription == allSimDescription)
						{
							flag = false;
							break;
						}
					}
					if (flag)
					{
						Sim sim = allSimDescription.Instantiate(position);
						sim.SetObjectToReset();
						Simulator.Sleep(0u);
					}
				}
			}
			if (PrepareToBecomeActiveHouseholdNeedsSimsSentHome())
			{
				Sim sim2 = null;
				Sim sim3 = null;
				foreach (Sim sim5 in Sims)
				{
					if (sim5.SimDescription.TeenOrAbove)
					{
						sim3 = sim5;
						if (sim5.InteractionQueue.GetHeadInteraction() == null)
						{
							sim2 = sim5;
						}
					}
					if (sim5.SimDescription.ToddlerOrBelow && sim5.LotCurrent != sim5.LotHome)
					{
						sim5.SetObjectToReset();
					}
				}
				Sim sim4 = sim2 ?? sim3;
				if (sim4 != null)
				{
					sim4.SetObjectToReset();
				}
			}
			if (GameUtils.IsInstalled(ProductVersion.EP11))
			{
				FutureDescendantService instance = FutureDescendantService.GetInstance();
				if (instance != null)
				{
					instance.CleanUpFutureDescendantService(true);
					instance.InitializeFutureDescendantService();
				}
			}
		}

		public bool PrepareToBecomeActiveHouseholdNeedsSimsSentHome()
		{
			if (LotHome != null)
			{
				uint num = LotHome.CountObjects<CaregiverRoutingMonitor.ChildPlaceholder>();
				foreach (Sim sim in Sims)
				{
					if (sim.LotCurrent == LotHome)
					{
						if (sim.SimDescription.ToddlerOrBelow)
						{
							num++;
						}
						if (sim.SimDescription.TeenOrAbove)
						{
							num = 0u;
							break;
						}
					}
				}
				return num != 0;
			}
			return false;
		}

		public void MarkSimsAsProtected()
		{
			foreach (SimDescription allSimDescription in AllSimDescriptions)
			{
				allSimDescription.GetMiniSimForProtection().AddProtection(MiniSimDescription.ProtectionFlag.PartialFromPlayer);
			}
		}

		public bool HasAnimalExpert()
		{
			if (GameUtils.IsInstalled(ProductVersion.EP5) && CurrentMembers != null)
			{
				foreach (SimDescription simDescription in CurrentMembers.SimDescriptionList)
				{
					if (simDescription.TraitManager.HasElement(TraitNames.AnimalExpert))
					{
						return true;
					}
				}
			}
			return false;
		}

		public bool HasServoBot()
		{
			if (CurrentMembers != null)
			{
				foreach (SimDescription simDescription in CurrentMembers.SimDescriptionList)
				{
					if (simDescription.IsEP11Bot)
					{
						return true;
					}
				}
			}
			return false;
		}
	}
}
