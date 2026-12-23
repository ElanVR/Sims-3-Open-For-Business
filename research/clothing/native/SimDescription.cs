using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Academics;
using Sims3.Gameplay.ActiveCareer;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.CelebritySystem;
using Sims3.Gameplay.ChildAndTeenUpdates;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.DreamsAndPromises;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.Elevator;
using Sims3.Gameplay.Objects.Environment;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.Gameplay.Objects.Vehicles;
using Sims3.Gameplay.Opportunities;
using Sims3.Gameplay.Passport;
using Sims3.Gameplay.PetSystems;
using Sims3.Gameplay.Rewards;
using Sims3.Gameplay.Roles;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.TimeTravel;
using Sims3.Gameplay.TuningValues;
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
using Sims3.UI.Hud;

namespace Sims3.Gameplay.CAS
{
	[Persistable]
	public class SimDescription : SimDescriptionCore, IExportableContent, IMetaTagExporter, ISimDescription, IMiniSimDescription, INameProxy, IAlarmOwner
	{
		public delegate void TraitToDisplayDelegate(TraitNames traitName);

		public delegate void LifetimeHappinessChangedDelegate();

		public enum DeathType : uint
		{
			None,
			OldAge,
			Drown,
			Starve,
			Electrocution,
			Burn,
			MummyCurse,
			Meteor,
			Thirst,
			PetOldAgeGood,
			PetOldAgeBad,
			InvisibleSim,
			WateryGrave,
			HumanStatue,
			Transmuted,
			HauntingCurse,
			JellyBeanDeath,
			Freeze,
			BluntForceTrauma,
			Ranting,
			Shark,
			ScubaDrown,
			MermaidDehydrated,
			Robot,
			Causality,
			Jetpack,
			FutureUrnstoneHologram
		}

		[Flags]
		private enum FlagField : ulong
		{
			None = 0uL,
			IsGhost = 2uL,
			IsBonehilda = 4uL,
			IsZombie = 8uL,
			IsNeverSelectable = 0x10uL,
			Marked = 0x20uL,
			AgingEnabled = 0x40uL,
			NeedsOpportunityImport = 0x80uL,
			MotivesDontDecay = 0x100uL,
			WasAdopted = 0x200uL,
			HasBff = 0x400uL,
			HasCompletedLifetimeWish = 0x800uL,
			Protected = 0x1000uL,
			StartedHeadingToShow = 0x2000uL,
			GotToShowLot = 0x4000uL,
			IsAwayForPassport = 0x8000uL,
			IsTravelingForPassport = 0x10000uL,
			IsReturningFromPassport = 0x20000uL,
			HadFirstKiss = 0x40000uL,
			HadFirstRomance = 0x80000uL,
			HadFirstWoohoo = 0x100000uL,
			HadBachelorParty = 0x200000uL,
			IsVisuallyPregnant = 0x400000uL,
			Marryable = 0x800000uL,
			CanBeKilledOnJob = 0x1000000uL,
			ShowSocialsOnSim = 0x2000000uL,
			Contactable = 0x4000000uL,
			CanStartFires = 0x8000000uL,
			WasCasCreated = 0x10000000uL
		}

		public struct Charisma
		{
			public int KnownSims;

			public int FriendSims;

			public int BestFriendSims;

			public int JokesSuccesfullyTold;

			public int TraitsLearned;

			public void JokeTold(Sim s)
			{
				JokesSuccesfullyTold++;
				if (s != null)
				{
					Sims3.Gameplay.Skills.Charisma.CheckForNewLifetimeOpp(s.SimDescription);
					if (JokesSuccesfullyTold == Sims3.Gameplay.Skills.Charisma.kNumberOfJokesForComedian)
					{
						s.SocialComponent.AddIncreasedEffectiveness(SocialManager.SocialEffectiveness.Humor);
					}
				}
			}

			public void ResetTrackedStatistics()
			{
				KnownSims = 0;
				FriendSims = 0;
				BestFriendSims = 0;
				JokesSuccesfullyTold = 0;
				TraitsLearned = 0;
			}
		}

		public enum VoiceVariationType
		{
			A,
			B,
			C
		}

		[Flags]
		public enum Repository
		{
			None = 0,
			Household = 1,
			NonPlayableGhost = 2,
			BinHousehold = 4
		}

		[Persistable]
		private class SimDescriptionEnumerable : IEnumerable<SimDescription>, IEnumerable
		{
			private Repository mRepositories;

			private SimDescriptionEnumerable()
			{
			}

			public SimDescriptionEnumerable(Repository repositories)
			{
				mRepositories = repositories;
			}

			public IEnumerator GetEnumerator()
			{
				return new SimDescriptionEnumereator(mRepositories);
			}

			IEnumerator<SimDescription> IEnumerable<SimDescription>.GetEnumerator()
			{
				return new SimDescriptionEnumereator(mRepositories);
			}
		}

		[Persistable]
		private class SimDescriptionEnumereator : IEnumerator<SimDescription>, IDisposable, IEnumerator
		{
			private Repository mRepositories;

			private Repository mRemainingmRepositories;

			private Repository mCurrentRepository;

			private IEnumerator<Household> mHouseholdEnumerator;

			private IEnumerator<HouseholdContents> mHouseholdContentsEnumerator;

			private IEnumerator<Urnstone> mUrnstoneEnumerator;

			private IEnumerator<SimDescription> mSimDescriptionEnumerator;

			public object Current
			{
				get
				{
					return GetCurrent();
				}
			}

			SimDescription IEnumerator<SimDescription>.Current
			{
				get
				{
					return GetCurrent();
				}
			}

			private SimDescriptionEnumereator()
			{
			}

			public SimDescriptionEnumereator(Repository repositories)
			{
				mRepositories = repositories;
				Reset();
			}

			private SimDescription GetCurrent()
			{
				switch (mCurrentRepository)
				{
				case Repository.Household:
					if (mSimDescriptionEnumerator != null)
					{
						return mSimDescriptionEnumerator.Current;
					}
					break;
				case Repository.BinHousehold:
					if (mSimDescriptionEnumerator != null)
					{
						return mSimDescriptionEnumerator.Current;
					}
					break;
				case Repository.NonPlayableGhost:
					if (mUrnstoneEnumerator != null)
					{
						Urnstone current = mUrnstoneEnumerator.Current;
						if (current != null)
						{
							return current.DeadSimsDescription;
						}
					}
					break;
				}
				return null;
			}

			public bool MoveNext()
			{
				if (mCurrentRepository == Repository.None)
				{
					mCurrentRepository = (Repository)MathUtils.IsolateLowestBit((uint)mRemainingmRepositories);
					if (mCurrentRepository == Repository.None)
					{
						return false;
					}
					mRemainingmRepositories &= ~mCurrentRepository;
				}
				switch (mCurrentRepository)
				{
				case Repository.Household:
					if (mSimDescriptionEnumerator != null && !mSimDescriptionEnumerator.MoveNext())
					{
						mSimDescriptionEnumerator = null;
					}
					while (mSimDescriptionEnumerator == null)
					{
						if (!mHouseholdEnumerator.MoveNext())
						{
							mCurrentRepository = Repository.None;
							return MoveNext();
						}
						mSimDescriptionEnumerator = ((IEnumerable<SimDescription>)mHouseholdEnumerator.Current.AllSimDescriptions).GetEnumerator();
						if (!mSimDescriptionEnumerator.MoveNext())
						{
							mSimDescriptionEnumerator = null;
						}
					}
					break;
				case Repository.BinHousehold:
					if (mSimDescriptionEnumerator != null && !mSimDescriptionEnumerator.MoveNext())
					{
						mSimDescriptionEnumerator = null;
					}
					while (mSimDescriptionEnumerator == null)
					{
						if (!mHouseholdContentsEnumerator.MoveNext())
						{
							mCurrentRepository = Repository.None;
							return MoveNext();
						}
						mSimDescriptionEnumerator = ((IEnumerable<SimDescription>)mHouseholdContentsEnumerator.Current.Household.AllSimDescriptions).GetEnumerator();
						if (!mSimDescriptionEnumerator.MoveNext())
						{
							mSimDescriptionEnumerator = null;
						}
					}
					break;
				case Repository.NonPlayableGhost:
					do
					{
						if (!mUrnstoneEnumerator.MoveNext())
						{
							mCurrentRepository = Repository.None;
							return MoveNext();
						}
					}
					while (mUrnstoneEnumerator.Current.DeadSimsDescription == null);
					break;
				default:
					return false;
				}
				return true;
			}

			public void Reset()
			{
				mRemainingmRepositories = mRepositories;
				if ((mRepositories & Repository.Household) != 0)
				{
					mHouseholdEnumerator = ((IEnumerable<Household>)Household.sHouseholdList).GetEnumerator();
				}
				if ((mRepositories & Repository.BinHousehold) != 0)
				{
					mHouseholdContentsEnumerator = ((IEnumerable<HouseholdContents>)Bin.Singleton.Households).GetEnumerator();
				}
				if ((mRepositories & Repository.NonPlayableGhost) != 0)
				{
					Urnstone[] objects = Queries.GetObjects<Urnstone>();
					List<Urnstone> list = new List<Urnstone>();
					Urnstone[] array = objects;
					foreach (Urnstone item in array)
					{
						list.Add(item);
					}
					mUrnstoneEnumerator = ((IEnumerable<Urnstone>)list).GetEnumerator();
				}
			}

			public void Dispose()
			{
				mRepositories = Repository.None;
				mRemainingmRepositories = Repository.None;
				mCurrentRepository = Repository.None;
				mHouseholdEnumerator = null;
				mHouseholdContentsEnumerator = null;
				mUrnstoneEnumerator = null;
				mSimDescriptionEnumerator = null;
			}
		}

		[Persistable]
		public class NameProxy : INameProxy
		{
			private string mFirstName;

			private string mLastName;

			private bool mIsFemale;

			private bool mIsRobot;

			public string FirstName
			{
				get
				{
					return mFirstName;
				}
			}

			public string LastName
			{
				get
				{
					return mLastName;
				}
			}

			public string FullName
			{
				get
				{
					if (mIsRobot)
					{
						return mFirstName;
					}
					return GetLocalizedFullName(mFirstName, mLastName);
				}
			}

			public bool IsFemale
			{
				get
				{
					return mIsFemale;
				}
			}

			private NameProxy()
			{
			}

			public NameProxy(string firstName, string lastName, bool isFemale, bool isRobot)
			{
				mFirstName = firstName;
				mLastName = lastName;
				mIsFemale = isFemale;
				mIsRobot = isRobot;
			}

			public override string ToString()
			{
				if (mIsRobot)
				{
					return mFirstName;
				}
				return mFirstName + " " + mLastName;
			}
		}

		private const string sLocalizationKey = "Gameplay/CAS/SimDescription";

		private const float kTimeForBodyShapeUpdate = 15f;

		public const int kNumberDeathTypes = 26;

		public const int kDeathTypeToThumbnail = 5;

		private const uint kHashId = 1752637606u;

		private const uint kHashFlags = 1758328370u;

		private const uint kHashAgingYearsSinceLastAgeTransition = 3391843422u;

		private const uint kHashSkinToneKey = 2625491639u;

		private const uint kHashSkinToneIndex = 3647343526u;

		private const uint kHashSecondaryNormalMapWeight = 2843729478u;

		private const uint kHashSecondaryNormalMapWeight2 = 3384101496u;

		private const uint kHashHairToneKey = 469519742u;

		private const uint kHashHairToneIndex = 203730787u;

		private const uint kHashDefaultOutfitKey = 4180891374u;

		private const uint kHashHousehold = 2221750924u;

		private const uint kHashFirstName = 3947983776u;

		private const uint kHashLastName = 1883753236u;

		private const uint kHashDeathStyle = 1723164892u;

		private const uint kHashIsGhost = 130688069u;

		private const uint kHashIsNeverSelectable = 2257506273u;

		private const uint kHashLifetimeHappiness = 167162779u;

		private const uint kHashSpendableHappiness = 3632991774u;

		private const uint kHashAgingEnabled = 797789854u;

		private const uint kHashFavouriteMusic = 376622899u;

		private const uint kHashFavouriteFood = 904967806u;

		private const uint kHashFavouriteColor = 2418364207u;

		private const uint kHashBio = 647611013u;

		private const uint kHashZodiac = 176483828u;

		private const uint kHashServiceHistory = 3732926166u;

		private const uint kHashMarryable = 808457844u;

		private const uint kHashKillable = 2446075705u;

		private const uint kHashContactable = 103218814u;

		private const uint kHashPregnant = 452878294u;

		private const uint kHashVisuallyPregant = 1660858165u;

		private const uint kHashPregnancy = 1064352938u;

		private const uint kHashInitialShape = 2805376650u;

		private const uint kHashCurrentShape = 2533203143u;

		private const uint kHashFitnessShapeDelta = 298511592u;

		private const uint kHashWeightShapeDelta = 4088477862u;

		private const uint kHashShapeDeltaModifier = 1817337409u;

		private const uint kHashVoiceVariation = 2011243416u;

		private const uint kHashVoicePitchModifier = 1170154690u;

		private const uint kHashGeneticHairstyleKey = 4008810486u;

		private const uint kHashOutfitCategoryMap = 1481885306u;

		private const uint kHashSpecialOutfitIndexMap = 3152150573u;

		private const uint kHashHairColor1Key = 1343616996u;

		private const uint kHashHairColor2Key = 4135393849u;

		private const uint kHashHairColor3Key = 2471843458u;

		private const uint kHashHairColor4Key = 1055971375u;

		private const uint kHashEyebrowColorKey = 1836098543u;

		private const uint kHashBodyHairColorKey = 1836098544u;

		private const uint kHashFacialHairColorKey = 760180186u;

		private const uint kHashFacialHairColor1Key = 4209090540u;

		private const uint kHashFacialHairColor2Key = 2711019873u;

		private const uint kHashFacialHairColor3Key = 4258326570u;

		private const uint kHashFacialHairColor4Key = 3921444919u;

		private const uint kHashBeardUsesHairColor = 125685374u;

		private const uint kHashEyebrowsUseHairColor = 3390394279u;

		private const uint kHashBodyHairUsesHairColor = 3390394280u;

		private const uint kHashPropagateHairStyle = 992007321u;

		private const uint kHashGenealogy = 2057337028u;

		private const uint kHashRandomSeed = 1962843495u;

		private const uint kHashLifetimeWish = 2216711505u;

		private const uint kHashHasCompletedLifetimeWish = 2264331350u;

		private const uint kHashSkills = 2368840039u;

		private const uint kHashCareers = 3850691202u;

		private const uint kHashReadBookCount = 2081779727u;

		private const uint kHashReadBookTitle = 1155630664u;

		private const uint kHashReadBookData = 2421688682u;

		private const uint kHashOpportunityHistory = 3825310104u;

		private const uint kNeedsOppotunityExport = 148913893u;

		private const uint kHashVisaManager = 243549899u;

		private const uint kHashCelebrityManager = 243549900u;

		private const uint kHashLifeEventManager = 1916741826u;

		private const uint kHashOccultManager = 146573769u;

		private const uint kHashReputationStatistics = 146573776u;

		private const uint kMidlifeCrisisManager = 181659961u;

		private const uint kHashDnPStatus = 3039377755u;

		private const uint kHashRelicStats = 142971188u;

		private const uint kHashTombStats = 4233889236u;

		private const uint kHashTravelBuffs = 143219793u;

		private const uint kHashHomeWorld = 2384582960u;

		private const uint kHashPreferredVehicle = 3836047044u;

		private const uint kHashSingingInfo = 145650758u;

		private const uint kHashCharismaStatsKnownSims = 350667110u;

		private const uint kHashCharismaStatsFriendSims = 2680064337u;

		private const uint kHashCharismaStatsBestFriendSims = 2649604395u;

		private const uint kHashCharismaStatsJokesSuccesfullyTold = 1611073300u;

		private const uint kHashCharismaStatsTraitsLearned = 426808711u;

		private const uint kHadFirstKiss = 150904202u;

		private const uint kHadFirstRomance = 150904210u;

		private const uint kHadFirstWohoo = 150904214u;

		private const uint kHadBachelorParty = 150904215u;

		private const uint kTraitManager = 155067715u;

		private const uint kGraduationType = 183048646u;

		private const uint kAlmaMater = 183048650u;

		private const uint kAlmaMaterName = 183661639u;

		private const uint kUserDaysPassed = 183048852u;

		private const uint kBodyHairStart = 193344880u;

		private const uint kBodyHairStop = 193344887u;

		private const uint kPetManager = 4095203657u;

		private const uint kSupernaturalData = 226598616u;

		private const uint kSupernaturalDataType = 226598758u;

		private const uint kHashKnownSnowmanTypes = 3475610776u;

		private const uint kHealthManager = 222542822u;

		private const uint kAlienDNAPercentage = 233156252u;

		private const uint kHashDegrees = 240491398u;

		private const uint kHashTraitChipManager = 2471919987u;

		private Sim mSim;

		private ulong mSimDescriptionId;

		private ulong mOldSimDescriptionId;

		private CASAgeGenderFlags mSimFlags;

		private ResourceKey mSkinToneKey = default(ResourceKey);

		private float mSkinToneIndex;

		private float[] mSecondaryNormalMapWeights = new float[2];

		private ResourceKey mDefaultOutfitKey;

		private DeathType mDeathStyle;

		private ulong mVirtualLotId;

		private FlagField mFlags = FlagField.Marryable | FlagField.CanBeKilledOnJob | FlagField.ShowSocialsOnSim | FlagField.Contactable | FlagField.CanStartFires | FlagField.WasCasCreated;

		[Persistable(false)]
		public bool mbAgingEnabledPushedToAgingManager;

		[Persistable(false)]
		private bool mIsValidDescription;

		[Persistable(false)]
		private Lot mVirtualLotHome;

		[Persistable(false)]
		public List<BuffInstance> TravelBuffs;

		private float mTimePassedSinceBodyShapeUpdate;

		public GraduationType GraduationType;

		public AlmaMater AlmaMater;

		private string mAlmaMaterName = string.Empty;

		private float mAgingDaysGainedFromGourmetFood;

		public int UserDaysInCurrentAge = int.MaxValue;

		public Charisma CharismaStats = default(Charisma);

		public SkillManager SkillManager;

		public CareerManager CareerManager;

		public OccultManager OccultManager;

		public CelebrityManager CelebrityManager;

		public MidlifeCrisisManager MidlifeCrisisManager;

		public HealthManager HealthManager;

		public LifeEventManager LifeEventManager;

		public AgingState AgingState;

		public Dictionary<string, ReadBookData> ReadBookDataList;

		public Pregnancy Pregnancy;

		public OpportunityHistory OpportunityHistory;

		public DnPExportData DnPExportData;

		public VisaManager VisaManager;

		public RelicStatTracking RelicStats;

		public TombStatTracking TombStats;

		public SingingInfo Singing;

		private ReputationStatistics mReputation;

		public float SarcophagusMinutesSleptInCursed;

		public float SarcophagusMinutesSleptInBlessed;

		private SimDescription mPartner;

		public List<GameObjectRelationship> GameObjectRelationships;

		public Service Service;

		public Service CreatedByService;

		public ServiceType ServiceHistory;

		public Role AssignedRole;

		private float mFitnessShapeDelta;

		private float mWeightShapeDelta;

		public float CardioVectorDays;

		public float HybridVectorDays;

		private float mShapeDeltaMultiplier = 1f;

		private static SimBuilder mFixDataSimBuilder = null;

		private static List<SimDescription> sLoadedSimDescriptions;

		private float mLifetimeHappiness;

		private float mSpendableHappiness;

		[PersistableStatic]
		private static int sNumUserDirectedSameSexGenderPreferences = 0;

		private int mGenderPreferenceMale;

		private int mGenderPreferenceFemale;

		private ObjectGuid mPreferredVehicleGuid = ObjectGuid.InvalidObjectGuid;

		private ObjectGuid mPreferredBoatGuid = ObjectGuid.InvalidObjectGuid;

		private OneShotFunctionTask mPackingDescriptionTask;

		public DateAndTime LastMakeoverReceivedUserDirected = SimClock.CurrentTime() - new DateAndTime(4, DaysOfTheWeek.Sunday, 0, 0, 0);

		public DateAndTime LastTimeWaxed;

		public BoardingSchool.BoardingSchoolInfo BoardingSchool;

		public PetManager PetManager;

		public Sims3.Gameplay.Passport.Passport.PassportTaskInfo PassportInfo;

		public List<InventoryItem> mInventoryItemsWhileInPassport;

		public PassportChallenges.ChallengeIds mCurrentPassportChallengeID;

		public PASSPORTSLOT mStoredSlot = PASSPORTSLOT.PASSPORTSLOT_NUM;

		private ulong mPassportGUID;

		public long mSenderNucleusID;

		public PASSPORTFINISHTYPE mShowResult;

		public AlarmHandle mReturnSimAlarm = AlarmHandle.kInvalidHandle;

		private DateAndTime mReturnTime;

		private uint mPassportStampsAchieved;

		public Snowman.SnowmanFlagType KnownSnowmanTypes;

		public int NumberOfEatingContestsParticpatedIn;

		public TraitChipManager mTraitChipManager;

		public List<DateAndTime> SpoiledGiftHistory;

		[Tunable]
		private static int kNumUserDirectedSameSexGenderPreferencesBeforeSameSexAllowedAutonomously = 3;

		[TunableComment("Range: Positive floats.  Description: Number of Sim days for a Sim to decay from one end of a spectrum (completely thin) to the other end of the spectrum (completely fat) - used in continuous body shape modification calculations.")]
		[Tunable]
		private static float kWeightBodyShapeDecay = 14f;

		[TunableComment("Range: Positive floats.  Description: Number of Sim days for a Sim to decay from one end of a spectrum (completely muscular) to the other end of the spectrum (non-muscular) - used in continuous body shape modification calculations.")]
		[Tunable]
		private static float kFitBodyShapeDecay = 14f;

		[Tunable]
		[TunableComment("Range: Positive floats.  Description: Number of Sim days for a Sim to get completely fat from eating.  Example, a tuning value of 0.1 would mean 2.4 hours.  If the eating interaction is 1 hour, the Sim becomes 1/2.4 ~= 40% fatter.")]
		private static float kFatBodyShapeChange = 0.01f;

		[Tunable]
		[TunableComment("Range:  0 to 1.  Description:  Maximum 'fit' value for a Sim doing cardio exercise.  A Sim can never get more fit than this value through cardio exercise.")]
		private static float kCardioFitValue = 0.75f;

		[Tunable]
		[TunableComment("Range:  -1 to 0.  Description:  Minimum 'thin' value for a Sim doing cardio exercise.  A Sim can never get more skinny than this value through cardio exercise.")]
		private static float kCardioThinValue = -0.5f;

		[TunableComment("Number of generations to sum when computing legacy happiness.  -1 means all")]
		[Tunable]
		private static int kNumGenerationsForLegacyHappiness = 5;

		[TunableComment("The homework skill level Teens will start with.  Does not apply to children who age up to teen.")]
		[Tunable]
		private static int kTeenHomeworkSkillStartLevel = 5;

		[Tunable]
		[TunableComment("This is the number of lifetime happiness points at which we notify the player that he can start purchasing rewards.")]
		private static float kLifetimeHappinessRewardThreshold = 10000f;

		[Tunable]
		[TunableComment("If the sim's lot value exceed this value, the sim counts as being rich")]
		private static int kSimoleonThresholdForBeingRich = 100;

		[Tunable]
		[TunableComment("If the sim's lot value exceed this value, the sim counts as being rich: Future Version")]
		private static int kSimoleonThresholdForBeingRichFutureWorld = 200000;

		[TunableComment("Range:  Body shape change.  Description:  Percentage of body shape change along any axis (fat, fit, thin, pregnant) which will cause a thumbnail refresh.")]
		[Tunable]
		private static float kBodyShapeChangeForUpdate = 0.2f;

		[Tunable]
		[TunableComment("The number of genealogy links that are saved for each living Sim")]
		private static int kPreservedGenealogyLinksForLivingSims = 3;

		[TunableComment("The number of genealogy links that are saved for each dead Sim")]
		[Tunable]
		private static int kPreservedGenealogyLinksForDeadSims = 1;

		[TunableComment("lower end percentage of buildable shells habitable by service sims.")]
		[Tunable]
		private static float kShellsLivableByServiceSims = 0.5f;

		[Tunable]
		[TunableComment("Description:  Min Lifetimehappiness points required for pet to have blue ghost shader applied")]
		private static uint kPetMinLifetimehappinessPointsForBlueGhost = 500u;

		[TunableComment("RangeL: 0 - 1 Description:  Chance Npc sim will be have good ghost shader applied")]
		[Tunable]
		private static float kPetNPCChanceForBlueShader = 0.5f;

		[Tunable]
		private static float kMaxAgingDaysGainedFromGourmetFood = 5f;

		[TunableComment("Range: 0.0 - 1.0 Description:  The minimum alien DNA a percentage required to be considered an alien.")]
		[Tunable]
		public static float kMinAlienDNAPercentToBeAlien = 0.5f;

		[TunableComment("Range: 0.0 - 1.0 Description:  The 'jitter' value when creating an alien from two Sims.  A random value from 0 to this value will be added or subtracted from the base alien DNA.")]
		[Tunable]
		private static float kAlienDNAJitterPercent = 0.05f;

		[TunableComment("Multiplier for the buff HappilyEverAfter")]
		[Tunable]
		public static float kHappilyEverAfterMultiple = 2f;

		public bool IsGhost
		{
			get
			{
				return HasFlags(FlagField.IsGhost);
			}
			set
			{
				SetFlags(FlagField.IsGhost, value);
			}
		}

		public bool IsBonehilda
		{
			get
			{
				return HasFlags(FlagField.IsBonehilda);
			}
			set
			{
				SetFlags(FlagField.IsBonehilda, value);
			}
		}

		public bool IsZombie
		{
			get
			{
				return HasFlags(FlagField.IsZombie);
			}
			set
			{
				SetFlags(FlagField.IsZombie, value);
			}
		}

		public bool IsNeverSelectable
		{
			get
			{
				return HasFlags(FlagField.IsNeverSelectable);
			}
			set
			{
				SetFlags(FlagField.IsNeverSelectable, value);
			}
		}

		public bool Marked
		{
			get
			{
				return HasFlags(FlagField.Marked);
			}
			set
			{
				SetFlags(FlagField.Marked, value);
			}
		}

		public bool AgingEnabled
		{
			get
			{
				return HasFlags(FlagField.AgingEnabled);
			}
			set
			{
				if (AgingEnabled != value)
				{
					SetFlags(FlagField.AgingEnabled, value);
					mbAgingEnabledPushedToAgingManager = false;
					PushAgingEnabledToAgingManager();
				}
			}
		}

		public bool NeedsOpportunityImport
		{
			get
			{
				return HasFlags(FlagField.NeedsOpportunityImport);
			}
			set
			{
				SetFlags(FlagField.NeedsOpportunityImport, value);
			}
		}

		public bool MotivesDontDecay
		{
			get
			{
				return HasFlags(FlagField.MotivesDontDecay);
			}
			set
			{
				SetFlags(FlagField.MotivesDontDecay, value);
			}
		}

		public bool WasAdopted
		{
			get
			{
				return HasFlags(FlagField.WasAdopted);
			}
			set
			{
				SetFlags(FlagField.WasAdopted, value);
			}
		}

		public bool HasBFF
		{
			get
			{
				return HasFlags(FlagField.HasBff);
			}
			set
			{
				SetFlags(FlagField.HasBff, value);
			}
		}

		public bool HasCompletedLifetimeWish
		{
			get
			{
				return HasFlags(FlagField.HasCompletedLifetimeWish);
			}
			set
			{
				SetFlags(FlagField.HasCompletedLifetimeWish, value);
			}
		}

		public bool Protected
		{
			get
			{
				return HasFlags(FlagField.Protected);
			}
			set
			{
				SetFlags(FlagField.Protected, value);
			}
		}

		public bool StartedHeadingToShow
		{
			get
			{
				return HasFlags(FlagField.StartedHeadingToShow);
			}
			set
			{
				SetFlags(FlagField.StartedHeadingToShow, value);
			}
		}

		public bool GotToShowLot
		{
			get
			{
				return HasFlags(FlagField.GotToShowLot);
			}
			set
			{
				SetFlags(FlagField.GotToShowLot, value);
			}
		}

		public bool IsAwayForPassport
		{
			get
			{
				return HasFlags(FlagField.IsAwayForPassport);
			}
			set
			{
				SetFlags(FlagField.IsAwayForPassport, value);
			}
		}

		public bool IsDroppingOut
		{
			get
			{
				if (CareerManager != null && CareerManager.DegreeManager != null)
				{
					return CareerManager.DegreeManager.IsDroppingOut;
				}
				return false;
			}
			set
			{
				if (CareerManager != null && CareerManager.DegreeManager != null)
				{
					CareerManager.DegreeManager.IsDroppingOut = value;
				}
			}
		}

		public bool IsTravelingForPassport
		{
			get
			{
				return HasFlags(FlagField.IsTravelingForPassport);
			}
			set
			{
				SetFlags(FlagField.IsTravelingForPassport, value);
			}
		}

		public bool IsReturningFromPassport
		{
			get
			{
				return HasFlags(FlagField.IsReturningFromPassport);
			}
			set
			{
				SetFlags(FlagField.IsReturningFromPassport, value);
			}
		}

		public bool HadFirstKiss
		{
			get
			{
				return HasFlags(FlagField.HadFirstKiss);
			}
			private set
			{
				SetFlags(FlagField.HadFirstKiss, value);
			}
		}

		public bool HadFirstRomance
		{
			get
			{
				return HasFlags(FlagField.HadFirstRomance);
			}
			private set
			{
				SetFlags(FlagField.HadFirstRomance, value);
			}
		}

		public bool HadFirstWooHoo
		{
			get
			{
				return HasFlags(FlagField.HadFirstWoohoo);
			}
			private set
			{
				SetFlags(FlagField.HadFirstWoohoo, value);
			}
		}

		public bool HadBachelorParty
		{
			get
			{
				return HasFlags(FlagField.HadBachelorParty);
			}
			private set
			{
				SetFlags(FlagField.HadBachelorParty, value);
			}
		}

		public bool IsVisuallyPregnant
		{
			get
			{
				return HasFlags(FlagField.IsVisuallyPregnant);
			}
			private set
			{
				SetFlags(FlagField.IsVisuallyPregnant, value);
			}
		}

		public bool Marryable
		{
			get
			{
				return HasFlags(FlagField.Marryable);
			}
			set
			{
				SetFlags(FlagField.Marryable, value);
			}
		}

		public bool CanBeKilledOnJob
		{
			get
			{
				return HasFlags(FlagField.CanBeKilledOnJob);
			}
			set
			{
				SetFlags(FlagField.CanBeKilledOnJob, value);
			}
		}

		public bool ShowSocialsOnSim
		{
			get
			{
				return HasFlags(FlagField.ShowSocialsOnSim);
			}
			set
			{
				SetFlags(FlagField.ShowSocialsOnSim, value);
			}
		}

		public bool Contactable
		{
			get
			{
				return HasFlags(FlagField.Contactable);
			}
			set
			{
				SetFlags(FlagField.Contactable, value);
			}
		}

		public bool CanStartFires
		{
			get
			{
				return HasFlags(FlagField.CanStartFires);
			}
			set
			{
				SetFlags(FlagField.CanStartFires, value);
			}
		}

		public bool WasCasCreated
		{
			get
			{
				return HasFlags(FlagField.WasCasCreated);
			}
			set
			{
				SetFlags(FlagField.WasCasCreated, value);
			}
		}

		public static float FatBodyShapeChange
		{
			get
			{
				return kFatBodyShapeChange;
			}
		}

		public CASAgeGenderFlags Age
		{
			get
			{
				return mSimFlags & CASAgeGenderFlags.AgeMask;
			}
			set
			{
				CASAgeGenderFlags age = Age;
				mSimFlags &= ~CASAgeGenderFlags.AgeMask;
				mSimFlags |= value & CASAgeGenderFlags.AgeMask;
				if (age != Age)
				{
					AgingYearsSinceLastAgeTransition = AgingManager.GetStaggeredSimAge(Species, Age);
				}
			}
		}

		public CASAgeGenderFlags NextOlderAge
		{
			get
			{
				return AgingState.GetNextOlderAge(Age, Species);
			}
		}

		public CASAgeGenderFlags AgeAfterInstantiation
		{
			get
			{
				if (CreatedSim == null && AgingState != null && AgingState.SimBuilderTaskDeferred)
				{
					return AgingState.GetNextOlderAge(Age, Species);
				}
				return Age;
			}
		}

		public bool Baby
		{
			get
			{
				return (mSimFlags & CASAgeGenderFlags.Baby) != 0;
			}
		}

		public bool Toddler
		{
			get
			{
				return (mSimFlags & CASAgeGenderFlags.Toddler) != 0;
			}
		}

		public bool Child
		{
			get
			{
				return (mSimFlags & CASAgeGenderFlags.Child) != 0;
			}
		}

		public bool Teen
		{
			get
			{
				return (mSimFlags & CASAgeGenderFlags.Teen) != 0;
			}
		}

		public bool YoungAdult
		{
			get
			{
				return (mSimFlags & CASAgeGenderFlags.YoungAdult) != 0;
			}
		}

		public bool Adult
		{
			get
			{
				return (mSimFlags & CASAgeGenderFlags.Adult) != 0;
			}
		}

		public bool Elder
		{
			get
			{
				return (mSimFlags & CASAgeGenderFlags.Elder) != 0;
			}
		}

		public bool ToddlerOrBelow
		{
			get
			{
				return (mSimFlags & (CASAgeGenderFlags.Baby | CASAgeGenderFlags.Toddler)) != 0;
			}
		}

		public bool ChildOrBelow
		{
			get
			{
				return (mSimFlags & (CASAgeGenderFlags.Baby | CASAgeGenderFlags.Toddler | CASAgeGenderFlags.Child)) != 0;
			}
		}

		public bool TeenOrBelow
		{
			get
			{
				return (mSimFlags & (CASAgeGenderFlags.Baby | CASAgeGenderFlags.Toddler | CASAgeGenderFlags.Child | CASAgeGenderFlags.Teen)) != 0;
			}
		}

		public bool YoungAdultOrBelow
		{
			get
			{
				return (mSimFlags & (CASAgeGenderFlags.Baby | CASAgeGenderFlags.Toddler | CASAgeGenderFlags.Child | CASAgeGenderFlags.Teen | CASAgeGenderFlags.YoungAdult)) != 0;
			}
		}

		public bool AdultOrBelow
		{
			get
			{
				return (mSimFlags & (CASAgeGenderFlags.Baby | CASAgeGenderFlags.Toddler | CASAgeGenderFlags.Child | CASAgeGenderFlags.Teen | CASAgeGenderFlags.YoungAdult | CASAgeGenderFlags.Adult)) != 0;
			}
		}

		public bool AdultOrAbove
		{
			get
			{
				return (mSimFlags & (CASAgeGenderFlags.Adult | CASAgeGenderFlags.Elder)) != 0;
			}
		}

		public bool YoungAdultOrAbove
		{
			get
			{
				return (mSimFlags & (CASAgeGenderFlags.YoungAdult | CASAgeGenderFlags.Adult | CASAgeGenderFlags.Elder)) != 0;
			}
		}

		public bool TeenOrAbove
		{
			get
			{
				return (mSimFlags & (CASAgeGenderFlags.Teen | CASAgeGenderFlags.YoungAdult | CASAgeGenderFlags.Adult | CASAgeGenderFlags.Elder)) != 0;
			}
		}

		public bool ChildOrAbove
		{
			get
			{
				return (mSimFlags & (CASAgeGenderFlags.Child | CASAgeGenderFlags.Teen | CASAgeGenderFlags.YoungAdult | CASAgeGenderFlags.Adult | CASAgeGenderFlags.Elder)) != 0;
			}
		}

		public bool ToddlerOrAbove
		{
			get
			{
				return (mSimFlags & (CASAgeGenderFlags.Toddler | CASAgeGenderFlags.Child | CASAgeGenderFlags.Teen | CASAgeGenderFlags.YoungAdult | CASAgeGenderFlags.Adult | CASAgeGenderFlags.Elder)) != 0;
			}
		}

		public bool YoungAdultOrAdult
		{
			get
			{
				return (mSimFlags & (CASAgeGenderFlags.YoungAdult | CASAgeGenderFlags.Adult)) != 0;
			}
		}

		public FavoriteMusicType FavoriteMusic
		{
			get
			{
				return mFavouriteMusicType;
			}
			set
			{
				mFavouriteMusicType = value;
			}
		}

		public FavoriteFoodType FavoriteFood
		{
			get
			{
				return mFavouriteFoodType;
			}
			set
			{
				mFavouriteFoodType = value;
			}
		}

		public Color FavoriteColor
		{
			get
			{
				return mFavouriteColor;
			}
			set
			{
				mFavouriteColor = value;
			}
		}

		public string Bio
		{
			get
			{
				if (Localization.HasLocalizationString(mBio))
				{
					return Localization.LocalizeString(mBio);
				}
				return mBio;
			}
			set
			{
				mBio = value;
			}
		}

		public string BioUnlocalized
		{
			get
			{
				return mBio;
			}
		}

		public string AgeLocalizedText
		{
			get
			{
				string text = string.Empty;
				switch (Age)
				{
				case CASAgeGenderFlags.Baby:
					text = "UI/Feedback/CAS:Baby";
					break;
				case CASAgeGenderFlags.Toddler:
					text = "UI/Feedback/CAS:Toddler";
					break;
				case CASAgeGenderFlags.Child:
					text = "UI/Feedback/CAS:Child";
					break;
				case CASAgeGenderFlags.Teen:
					text = "UI/Feedback/CAS:Teen";
					break;
				case CASAgeGenderFlags.YoungAdult:
					text = "UI/Feedback/CAS:YoungAdult";
					break;
				case CASAgeGenderFlags.Adult:
					text = "UI/Feedback/CAS:Adult";
					break;
				case CASAgeGenderFlags.Elder:
					text = "UI/Feedback/CAS:Elder";
					break;
				}
				if (!string.IsNullOrEmpty(text))
				{
					text = Localization.LocalizeString(IsFemale, text);
				}
				return text;
			}
		}

		public BodyshapeType Bodyshape
		{
			get
			{
				if ((double)Weight < -0.48)
				{
					return BodyshapeType.Thin;
				}
				if ((double)Weight > 0.28)
				{
					return BodyshapeType.Fat;
				}
				return BodyshapeType.Average;
			}
		}

		public SkintoneIndexType Skintone
		{
			get
			{
				if ((double)mSkinToneIndex >= 0.66)
				{
					return SkintoneIndexType.Dark;
				}
				if ((double)mSkinToneIndex < 0.33)
				{
					return SkintoneIndexType.Light;
				}
				return SkintoneIndexType.Medium;
			}
		}

		public bool IsHuman
		{
			get
			{
				CASAgeGenderFlags cASAgeGenderFlags = mSimFlags & CASAgeGenderFlags.SpeciesMask;
				if (cASAgeGenderFlags != CASAgeGenderFlags.Human)
				{
					return cASAgeGenderFlags == CASAgeGenderFlags.None;
				}
				return true;
			}
		}

		public bool IsPet
		{
			get
			{
				CASAgeGenderFlags cASAgeGenderFlags = mSimFlags & CASAgeGenderFlags.SpeciesMask;
				if (cASAgeGenderFlags != CASAgeGenderFlags.Human)
				{
					return cASAgeGenderFlags != CASAgeGenderFlags.None;
				}
				return false;
			}
		}

		public bool IsHorse
		{
			get
			{
				return (mSimFlags & CASAgeGenderFlags.SpeciesMask) == CASAgeGenderFlags.Horse;
			}
		}

		public bool IsCat
		{
			get
			{
				return (mSimFlags & CASAgeGenderFlags.SpeciesMask) == CASAgeGenderFlags.Cat;
			}
		}

		public bool IsFullSizeDog
		{
			get
			{
				return (mSimFlags & CASAgeGenderFlags.SpeciesMask) == CASAgeGenderFlags.Dog;
			}
		}

		public bool IsLittleDog
		{
			get
			{
				return (mSimFlags & CASAgeGenderFlags.SpeciesMask) == CASAgeGenderFlags.LittleDog;
			}
		}

		public bool IsADogSpecies
		{
			get
			{
				CASAgeGenderFlags cASAgeGenderFlags = mSimFlags & CASAgeGenderFlags.SpeciesMask;
				if (cASAgeGenderFlags != CASAgeGenderFlags.Dog)
				{
					return cASAgeGenderFlags == CASAgeGenderFlags.LittleDog;
				}
				return true;
			}
		}

		public bool IsDeer
		{
			get
			{
				return (mSimFlags & CASAgeGenderFlags.SpeciesMask) == CASAgeGenderFlags.Deer;
			}
		}

		public bool IsRaccoon
		{
			get
			{
				return (mSimFlags & CASAgeGenderFlags.SpeciesMask) == CASAgeGenderFlags.Raccoon;
			}
		}

		public bool IsWildAnimal
		{
			get
			{
				if (!IsDeer)
				{
					return IsRaccoon;
				}
				return true;
			}
		}

		public bool IsPuppy
		{
			get
			{
				if (IsADogSpecies)
				{
					return Age == CASAgeGenderFlags.Child;
				}
				return false;
			}
		}

		public bool IsKitten
		{
			get
			{
				if (IsCat)
				{
					return Age == CASAgeGenderFlags.Child;
				}
				return false;
			}
		}

		public bool IsFoal
		{
			get
			{
				if (IsHorse)
				{
					return Age == CASAgeGenderFlags.Child;
				}
				return false;
			}
		}

		public bool IsStray
		{
			get
			{
				PetPoolType petPoolType = PetPoolType.None;
				if (IsCat)
				{
					petPoolType = PetPoolType.StrayCat;
				}
				else if (IsADogSpecies)
				{
					petPoolType = PetPoolType.StrayDog;
				}
				if (petPoolType == PetPoolType.None)
				{
					return false;
				}
				if (Household == null || !Household.IsPetHousehold)
				{
					return false;
				}
				return PetPoolManager.IsPetInPoolType(this, petPoolType);
			}
		}

		public bool IsLargeBird
		{
			get
			{
				return (mSimFlags & CASAgeGenderFlags.SpeciesMask) == CASAgeGenderFlags.LargeBird;
			}
		}

		private static SimBuilder FixDataSimBuilder
		{
			get
			{
				if (mFixDataSimBuilder == null)
				{
					mFixDataSimBuilder = new SimBuilder();
				}
				return mFixDataSimBuilder;
			}
			set
			{
				mFixDataSimBuilder = value;
			}
		}

		public ulong LastStudiedDegree
		{
			get
			{
				if (CareerManager != null && CareerManager.DegreeManager != null)
				{
					return (ulong)CareerManager.DegreeManager.LastStudiedDegree;
				}
				return 0uL;
			}
		}

		public ulong PassportGUID
		{
			get
			{
				if (mPassportGUID == 0)
				{
					mPassportGUID = DownloadContent.GenerateGUID();
				}
				return mPassportGUID;
			}
		}

		public bool IsRich
		{
			get
			{
				if (LotHome == null)
				{
					return false;
				}
				if (GameUtils.IsFutureWorld())
				{
					return LotHome.Cost > kSimoleonThresholdForBeingRichFutureWorld;
				}
				return LotHome.Cost > kSimoleonThresholdForBeingRich;
			}
		}

		public uint SimFlags
		{
			get
			{
				return (uint)mSimFlags;
			}
		}

		public Household Household
		{
			get
			{
				return mHousehold;
			}
		}

		public int FamilyFunds
		{
			get
			{
				if (Household.RoommateManager != null && Household.RoommateManager.IsNPCRoommate(mSimDescriptionId))
				{
					return 1000;
				}
				if (mHousehold != null)
				{
					return mHousehold.FamilyFunds;
				}
				return 0;
			}
		}

		public int UnpaidBills
		{
			get
			{
				if (mHousehold != null)
				{
					return mHousehold.UnpaidBills;
				}
				return 0;
			}
			set
			{
				if (mHousehold != null && (Household.RoommateManager == null || !Household.RoommateManager.IsNPCRoommate(mSimDescriptionId)))
				{
					mHousehold.UnpaidBills = value;
				}
			}
		}

		public Lot LotHome
		{
			get
			{
				if (Household != null)
				{
					return mHousehold.LotHome;
				}
				return null;
			}
		}

		public Lot VirtualLotHome
		{
			get
			{
				if (Household == null || Household.VirtualLotHome == null)
				{
					return mVirtualLotHome;
				}
				return Household.VirtualLotHome;
			}
		}

		public ulong VirtualLotHomeId
		{
			get
			{
				if (Household == null || Household.VirtualLotId == 0)
				{
					return mVirtualLotId;
				}
				return Household.VirtualLotId;
			}
		}

		public bool CanDrive
		{
			get
			{
				if (!GameUtils.IsInstalled(ProductVersion.EP4))
				{
					return TeenOrAbove;
				}
				if (YoungAdultOrAbove)
				{
					return true;
				}
				if (LearnToDriveSkill.SimHasLearnedToDrive(this))
				{
					return true;
				}
				return false;
			}
		}

		public override IDreamAndPromise LifetimeWishNode
		{
			get
			{
				if (CreatedSim != null && CreatedSim.DreamsAndPromisesManager != null)
				{
					return CreatedSim.DreamsAndPromisesManager.LifetimeWishNode;
				}
				return null;
			}
		}

		public CASAgeGenderFlags Gender
		{
			get
			{
				return mSimFlags & CASAgeGenderFlags.GenderMask;
			}
			set
			{
				mSimFlags &= ~CASAgeGenderFlags.GenderMask;
				mSimFlags |= value & CASAgeGenderFlags.GenderMask;
			}
		}

		public CASAgeGenderFlags Species
		{
			get
			{
				return mSimFlags & CASAgeGenderFlags.SpeciesMask;
			}
			set
			{
				mSimFlags &= ~CASAgeGenderFlags.SpeciesMask;
				mSimFlags |= value & CASAgeGenderFlags.SpeciesMask;
			}
		}

		public CASAgeGenderFlags AgeGenderSpecies
		{
			get
			{
				return mSimFlags & (CASAgeGenderFlags.AgeMask | CASAgeGenderFlags.SpeciesMask | CASAgeGenderFlags.GenderMask);
			}
			set
			{
				CASAgeGenderFlags cASAgeGenderFlags = CASAgeGenderFlags.AgeMask | CASAgeGenderFlags.SpeciesMask | CASAgeGenderFlags.GenderMask;
				mSimFlags &= ~cASAgeGenderFlags;
				mSimFlags |= value & cASAgeGenderFlags;
			}
		}

		public CASAgeGenderFlags Handedness
		{
			get
			{
				return mSimFlags & CASAgeGenderFlags.HandednessMask;
			}
			set
			{
				mSimFlags &= ~CASAgeGenderFlags.HandednessMask;
				mSimFlags |= value & CASAgeGenderFlags.HandednessMask;
			}
		}

		public ResourceKey SkinToneKey
		{
			get
			{
				return mSkinToneKey;
			}
			set
			{
				mSkinToneKey = value;
			}
		}

		public float SkinToneIndex
		{
			get
			{
				return mSkinToneIndex;
			}
			set
			{
				mSkinToneIndex = value;
			}
		}

		public float[] SecondaryNormalMapWeights
		{
			get
			{
				return mSecondaryNormalMapWeights;
			}
			set
			{
				mSecondaryNormalMapWeights = value;
			}
		}

		public ResourceKey DefaultOutfitKey
		{
			get
			{
				return mDefaultOutfitKey;
			}
		}

		public bool IsDead
		{
			get
			{
				return DeathStyle != DeathType.None;
			}
		}

		public DeathType DeathStyle
		{
			get
			{
				return mDeathStyle;
			}
		}

		public int DeathStyleVal
		{
			get
			{
				return (int)DeathStyle;
			}
		}

		public bool IsPlayableGhost
		{
			get
			{
				if (IsGhost && CreatedSim != null && CreatedSim.Household != null && !CreatedSim.Household.IsServiceNpcHousehold)
				{
					return !IsNeverSelectable;
				}
				return false;
			}
		}

		public bool IsServicePerson
		{
			get
			{
				if (Service == null)
				{
					if (Household != null)
					{
						return Household.IsServiceNpcHousehold;
					}
					return false;
				}
				return true;
			}
		}

		public bool IsCelebrity
		{
			get
			{
				uint value = 0u;
				OptionsModel.GetOptionSetting("EnableOptOutCeleb", out value);
				if (GameUtils.IsInstalled(ProductVersion.EP3) && CelebrityManager != null && CelebrityManager.Level != 0)
				{
					return value == 0;
				}
				return false;
			}
		}

		public bool CanBeCelebrity
		{
			get
			{
				uint value = 0u;
				OptionsModel.GetOptionSetting("EnableOptOutCeleb", out value);
				if (IsHuman && !IsEP11Bot && ChildOrAbove && !IsServicePerson)
				{
					return value == 0;
				}
				return false;
			}
		}

		public bool IsImaginaryFriend
		{
			get
			{
				if (OccultManager != null)
				{
					return OccultManager.HasOccultType(OccultTypes.ImaginaryFriend);
				}
				return false;
			}
		}

		public Sim CreatedSim
		{
			get
			{
				return mSim;
			}
			set
			{
				if (mSim != value)
				{
					Sim sim = mSim;
					mSim = value;
					Sim sim2 = ((sim != null) ? sim : mSim);
					if (sim2 != null && sim2.Household != null)
					{
						sim2.Household.OnMemberChanged(this, sim2);
					}
				}
			}
		}

		public bool IsValid
		{
			get
			{
				return mSimDescriptionId != 0;
			}
		}

		public bool IsVegetarian
		{
			get
			{
				if (TraitManager != null)
				{
					return TraitManager.HasElement(TraitNames.Vegetarian);
				}
				return false;
			}
		}

		public bool IsValidDescription
		{
			get
			{
				return mIsValidDescription;
			}
		}

		public bool IsPregnant
		{
			get
			{
				return Pregnancy != null;
			}
		}

		public bool IsMale
		{
			get
			{
				return !IsFemale;
			}
		}

		public bool IsFemale
		{
			get
			{
				if (IsPerformingAnyServiceOfType(ServiceType.GrimReaper))
				{
					string text = Localization.LocalizeString("Gameplay/Services/GrimReaper:Gender");
					return text == "Female";
				}
				return Gender == CASAgeGenderFlags.Female;
			}
		}

		public ulong SimDescriptionId
		{
			get
			{
				return mSimDescriptionId;
			}
			set
			{
				mSimDescriptionId = value;
			}
		}

		public ulong OldSimDescriptionId
		{
			get
			{
				return mOldSimDescriptionId;
			}
		}

		public bool HasWrittenSufficientNovels
		{
			get
			{
				return RandomUtil.RandomChance01(0.5f);
			}
		}

		public bool IsMarried
		{
			get
			{
				if (Partner != null)
				{
					Relationship relationship = Relationship.Get(this, Partner, false);
					if (relationship != null && relationship.LTR.CurrentLTR == LongTermRelationshipTypes.Spouse)
					{
						return true;
					}
				}
				return false;
			}
		}

		public bool IsEngaged
		{
			get
			{
				if (Partner != null)
				{
					Relationship relationship = Relationship.Get(this, Partner, false);
					if (relationship != null && relationship.LTR.CurrentLTR == LongTermRelationshipTypes.Fiancee)
					{
						return true;
					}
				}
				return false;
			}
		}

		public bool HasLifetimeWish
		{
			get
			{
				return LifetimeWish != 0;
			}
		}

		public Occupation Occupation
		{
			get
			{
				if (CareerManager != null)
				{
					return CareerManager.Occupation;
				}
				return null;
			}
		}

		public SkillBasedCareer OccupationAsSkillBasedCareer
		{
			get
			{
				if (CareerManager != null)
				{
					return CareerManager.OccupationAsSkillBasedCareer;
				}
				return null;
			}
		}

		public Sims3.Gameplay.ActiveCareer.ActiveCareer OccupationAsActiveCareer
		{
			get
			{
				if (CareerManager != null)
				{
					return CareerManager.OccupationAsActiveCareer;
				}
				return null;
			}
		}

		public PerformanceCareer OccupationAsPerformanceCareer
		{
			get
			{
				if (CareerManager != null)
				{
					return CareerManager.OccupationAsPerformanceCareer;
				}
				return null;
			}
		}

		public AcademicCareer OccupationAsAcademicCareer
		{
			get
			{
				if (CareerManager != null)
				{
					return CareerManager.OccupationAsAcademicCareer;
				}
				return null;
			}
		}

		public bool IsMummy
		{
			get
			{
				if (OccultManager != null)
				{
					return OccultManager.HasOccultType(OccultTypes.Mummy);
				}
				return false;
			}
		}

		public bool IsTombMummy
		{
			get
			{
				if (OccultManager != null)
				{
					if (OccultManager.HasOccultType(OccultTypes.Mummy))
					{
						return Household == Household.NpcHousehold;
					}
					return false;
				}
				return false;
			}
		}

		public bool IsFrankenstein
		{
			get
			{
				if (OccultManager != null)
				{
					return OccultManager.HasOccultType(OccultTypes.Frankenstein);
				}
				return false;
			}
		}

		public bool IsVampire
		{
			get
			{
				if (OccultManager != null)
				{
					return OccultManager.HasOccultType(OccultTypes.Vampire);
				}
				return false;
			}
		}

		public bool IsGenie
		{
			get
			{
				if (OccultManager != null)
				{
					return OccultManager.HasOccultType(OccultTypes.Genie);
				}
				return false;
			}
		}

		public bool IsPlantSim
		{
			get
			{
				if (OccultManager != null)
				{
					return OccultManager.HasOccultType(OccultTypes.PlantSim);
				}
				return false;
			}
		}

		public bool IsWerewolf
		{
			get
			{
				if (OccultManager != null)
				{
					return OccultManager.HasOccultType(OccultTypes.Werewolf);
				}
				return false;
			}
		}

		public bool IsFairy
		{
			get
			{
				bool result = false;
				if (OccultManager != null)
				{
					result = OccultManager.HasOccultType(OccultTypes.Fairy);
				}
				return result;
			}
		}

		public bool IsWitch
		{
			get
			{
				if (OccultManager != null)
				{
					return OccultManager.HasOccultType(OccultTypes.Witch);
				}
				return false;
			}
		}

		public bool IsMermaid
		{
			get
			{
				return OccultManager.HasOccultType(OccultTypes.Mermaid);
			}
		}

		public bool IsMatureMermaid
		{
			get
			{
				if (TeenOrAbove)
				{
					return IsMermaid;
				}
				return false;
			}
		}

		public bool IsEP11Bot
		{
			get
			{
				if (OccultManager != null)
				{
					return OccultManager.HasOccultType(OccultTypes.Robot);
				}
				return false;
			}
		}

		public bool IsRobot
		{
			get
			{
				if (!IsEP11Bot)
				{
					return IsFrankenstein;
				}
				return true;
			}
		}

		public bool IsTimeTraveler
		{
			get
			{
				if (OccultManager != null)
				{
					return OccultManager.HasOccultType(OccultTypes.TimeTraveler);
				}
				return false;
			}
		}

		public TraitChipManager TraitChipManager
		{
			get
			{
				return mTraitChipManager;
			}
			set
			{
				mTraitChipManager = value;
			}
		}

		public bool IsSupernaturalForm
		{
			get
			{
				bool result = false;
				if (mSim != null)
				{
					BuffTransformation transformBuff = mSim.BuffManager.TransformBuff;
					if (transformBuff != null)
					{
						int num = 0;
						if (IsWerewolf)
						{
							num = 1;
						}
						result = GetOutfitCount(OutfitCategories.Supernatural) > num;
					}
				}
				return result;
			}
		}

		public uint CelebrityLevel
		{
			get
			{
				return CelebrityManager.Level;
			}
		}

		public bool IsTownie
		{
			get
			{
				Household household = Household;
				if (household != null)
				{
					return household.LotHome == null;
				}
				return false;
			}
		}

		public bool HasGraduatedBoardingSchool
		{
			get
			{
				if (BoardingSchool != null)
				{
					return BoardingSchool.GraduatedHigh != Sims3.Gameplay.ChildAndTeenUpdates.BoardingSchool.BoardingSchoolTypes.None;
				}
				return false;
			}
		}

		public string BoardingSchoolCareerPanelIconName
		{
			get
			{
				BoardingSchool.BoardingSchoolData value;
				if (BoardingSchool != null && Sims3.Gameplay.ChildAndTeenUpdates.BoardingSchool.BoardingSchoolData.sBoardingSchoolDataList.TryGetValue(BoardingSchool.GraduatedHigh, out value))
				{
					return value.CareerPanelIconName;
				}
				return string.Empty;
			}
		}

		public string BoardingSchoolCareerPanelText
		{
			get
			{
				BoardingSchool.BoardingSchoolData value;
				if (BoardingSchool != null && Sims3.Gameplay.ChildAndTeenUpdates.BoardingSchool.BoardingSchoolData.sBoardingSchoolDataList.TryGetValue(BoardingSchool.GraduatedHigh, out value))
				{
					return Localization.LocalizeString(value.CareerPanelTextKey);
				}
				return string.Empty;
			}
		}

		public string AlmaMaterName
		{
			get
			{
				return mAlmaMaterName;
			}
			set
			{
				mAlmaMaterName = value;
			}
		}

		public bool IsUnicorn
		{
			get
			{
				return OccultManager.HasOccultType(OccultTypes.Unicorn);
			}
		}

		public bool IsAlien
		{
			get
			{
				if (GameUtils.IsInstalled(ProductVersion.EP8))
				{
					return mAlienDNAPercentage >= kMinAlienDNAPercentToBeAlien;
				}
				return false;
			}
		}

		public bool IsAlienEvolved
		{
			get
			{
				if (IsAlien)
				{
					return TeenOrAbove;
				}
				return false;
			}
		}

		public bool HasAlienDNAButNotAlien
		{
			get
			{
				if (mAlienDNAPercentage > 0f)
				{
					return mAlienDNAPercentage < kMinAlienDNAPercentToBeAlien;
				}
				return false;
			}
		}

		public int NumTraits
		{
			get
			{
				return TraitManager.Count;
			}
		}

		public int MaxTraits
		{
			get
			{
				return GetMaxTraitsFor(Age);
			}
		}

		public bool HasAfterschoolActivity
		{
			get
			{
				if (GameUtils.IsInstalled(ProductVersion.EP4))
				{
					School school = CareerManager.School;
					if (school != null)
					{
						List<AfterschoolActivity> afterschoolActivities = school.AfterschoolActivities;
						if (afterschoolActivities != null && afterschoolActivities.Count > 0)
						{
							switch (Age)
							{
							case CASAgeGenderFlags.Teen:
								return !school.HasCompletedTeenAfterschoolActivityRecital;
							case CASAgeGenderFlags.Child:
								foreach (AfterschoolActivity item in afterschoolActivities)
								{
									if (!AfterschoolActivity.HasCompletedRecitalForType(school, item.CurrentActivityType))
									{
										return true;
									}
								}
								break;
							}
						}
					}
				}
				return false;
			}
		}

		public List<IAfterschoolActivity> GetAfterschoolActivities
		{
			get
			{
				if (HasAfterschoolActivity)
				{
					List<IAfterschoolActivity> list = new List<IAfterschoolActivity>();
					{
						foreach (AfterschoolActivity afterschoolActivity in CareerManager.School.AfterschoolActivities)
						{
							list.Add(afterschoolActivity);
						}
						return list;
					}
				}
				return null;
			}
		}

		public float SchoolFinishTime
		{
			get
			{
				return CareerManager.School.FinishTime;
			}
		}

		public string SchoolFinishTimeText
		{
			get
			{
				return CareerManager.School.FinishTimeText;
			}
		}

		ILifeEventManager ISimDescription.LifeEventManager
		{
			get
			{
				return LifeEventManager;
			}
		}

		public CatManager CatManager
		{
			get
			{
				return PetManager as CatManager;
			}
		}

		public DogManager DogManager
		{
			get
			{
				return PetManager as DogManager;
			}
		}

		public HorseManager HorseManager
		{
			get
			{
				return PetManager as HorseManager;
			}
		}

		public uint AchievedPassportStamps
		{
			get
			{
				return mPassportStampsAchieved;
			}
		}

		public bool HasActiveRole
		{
			get
			{
				if (AssignedRole != null)
				{
					return AssignedRole.IsActive;
				}
				return false;
			}
		}

		public ulong LifetimeHappiness
		{
			get
			{
				return (ulong)Math.Ceiling(mLifetimeHappiness);
			}
		}

		public ulong SpendableHappiness
		{
			get
			{
				return (ulong)Math.Ceiling(mSpendableHappiness);
			}
		}

		public string GenderPronoun
		{
			get
			{
				if (!IsMale)
				{
					return Localization.LocalizeString("Localization:FemaleGenderPronoun");
				}
				return Localization.LocalizeString("Localization:MaleGenderPronoun");
			}
		}

		public string GenderPronounObject
		{
			get
			{
				if (!IsMale)
				{
					return Localization.LocalizeString("Localization:FemaleGenderPronounObject");
				}
				return Localization.LocalizeString("Localization:MaleGenderPronounObject");
			}
		}

		public string GenderPossessivePronoun
		{
			get
			{
				if (!IsMale)
				{
					return Localization.LocalizeString("Localization:FemaleGenderPossessivePronoun");
				}
				return Localization.LocalizeString("Localization:MaleGenderPossessivePronoun");
			}
		}

		public bool WillAgeUpOnInstantiation
		{
			get
			{
				if (AgingState != null)
				{
					return AgingState.WillAgeUpOnInstantiation;
				}
				return false;
			}
		}

		public SimDescription Partner
		{
			get
			{
				return mPartner;
			}
			set
			{
				if (mPartner != value)
				{
					mPartner = value;
					HadBachelorParty = false;
					if (value == null && mGenealogy.Spouse != null)
					{
						mGenealogy.Divorce(mGenealogy.Spouse);
					}
					if (value != null)
					{
						Relationship relationship = Relationship.Get(this, value, true);
						relationship.LTR.AddInteractionBit(LongTermRelationship.InteractionBits.HaveBeenPartners);
					}
				}
			}
		}

		public bool CanAutonomouslyBeRomanticWithMales
		{
			get
			{
				return mGenderPreferenceMale > 0;
			}
		}

		public bool CanAutonomouslyBeRomanticWithFemales
		{
			get
			{
				return mGenderPreferenceFemale > 0;
			}
		}

		public static bool AllowSameSexGenderPreferences
		{
			get
			{
				return sNumUserDirectedSameSexGenderPreferences >= kNumUserDirectedSameSexGenderPreferencesBeforeSameSexAllowedAutonomously;
			}
		}

		public Reputation Reputation
		{
			get
			{
				if (mReputation == null)
				{
					return Reputation.None;
				}
				return mReputation.Reputation;
			}
		}

		public int NumberOfRomanticBetrayals
		{
			get
			{
				if (mReputation == null)
				{
					return 0;
				}
				return mReputation.NumberOfRomanticBetrayals;
			}
		}

		public int NumberOfCheatingRelationships
		{
			get
			{
				if (mReputation == null)
				{
					return 0;
				}
				return mReputation.NumberOfCheatingsRelationships;
			}
		}

		public float YearsSinceLastAgeTransition
		{
			get
			{
				return AgingYearsSinceLastAgeTransition;
			}
		}

		public ulong LotHomeId
		{
			get
			{
				MiniSimDescription miniSimDescription = MiniSimDescription.Find(SimDescriptionId);
				if (miniSimDescription != null)
				{
					return miniSimDescription.LotHomeId;
				}
				if (LotHome != null)
				{
					return LotHome.LotId;
				}
				return 0uL;
			}
		}

		public List<ulong> HouseholdMembers
		{
			get
			{
				if (HomeWorld == GameUtils.GetCurrentWorld())
				{
					List<ulong> list = new List<ulong>();
					if (Household != null)
					{
						foreach (SimDescription allSimDescription in Household.AllSimDescriptions)
						{
							list.Add(allSimDescription.SimDescriptionId);
						}
					}
					return list;
				}
				MiniSimDescription miniSimDescription = MiniSimDescription.Find(SimDescriptionId);
				if (miniSimDescription != null)
				{
					return miniSimDescription.HouseholdMembers;
				}
				return new List<ulong>();
			}
		}

		public bool IsContactable
		{
			get
			{
				return Contactable;
			}
		}

		public ulong PartnerId
		{
			get
			{
				if (mPartner == null)
				{
					return 0uL;
				}
				return mPartner.SimDescriptionId;
			}
		}

		[Persistable(false)]
		public event LifetimeHappinessChangedDelegate OnLifetimeHappinessChanged;

		[Persistable(false)]
		public event TraitToDisplayDelegate OnTraitToDisplayUpdated;

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/CAS/SimDescription:" + name, parameters);
		}

		public static MoodID GetMoodIDFromDeathType(DeathType type)
		{
			return (MoodID)(type + 5);
		}

		public static DeathType GetDeathTypeFromMoodID(MoodID moodID)
		{
			return (DeathType)(moodID - 5);
		}

		public static int GetMaxTraitsFor(CASAgeGenderFlags age)
		{
			switch (age)
			{
			case CASAgeGenderFlags.Toddler:
				return 2;
			case CASAgeGenderFlags.Child:
				return 3;
			case CASAgeGenderFlags.Teen:
				return 4;
			default:
				return 5;
			}
		}

		[LoadField("mIsGhost")]
		private void LoadFieldIsGhost(bool value)
		{
			IsGhost = value;
		}

		[LoadField("mIsBonehilda")]
		private void LoadFieldIsBonehilda(bool value)
		{
			IsBonehilda = value;
		}

		[LoadField("mIsZombie")]
		private void LoadFieldIsZombie(bool value)
		{
			IsZombie = value;
		}

		[LoadField("IsNeverSelectable")]
		private void LoadFieldIsNeverSelectable(bool value)
		{
			IsNeverSelectable = value;
		}

		[LoadField("Marked")]
		private void LoadFieldMarked(bool value)
		{
			Marked = value;
		}

		[LoadField("mbAgingEnabled")]
		private void LoadFieldAgingEnabled(bool value)
		{
			SetFlags(FlagField.AgingEnabled, value);
		}

		[LoadField("NeedsOpportunityImport")]
		private void LoadFieldNeedsOpportunityImport(bool value)
		{
			NeedsOpportunityImport = value;
		}

		[LoadField("MotivesDontDecay")]
		private void LoadFieldMotivesDontDecay(bool value)
		{
			MotivesDontDecay = value;
		}

		[LoadField("WasAdopted")]
		private void LoadFieldWasAdopted(bool value)
		{
			WasAdopted = value;
		}

		[LoadField("HasBFF")]
		private void LoadFieldHasBFF(bool value)
		{
			HasBFF = value;
		}

		[LoadField("mbHasCompletedLifetimeWish")]
		private void LoadFieldHasCompletedLifetimeWish(bool value)
		{
			HasCompletedLifetimeWish = value;
		}

		[LoadField("mbProtected")]
		private void LoadFieldProtected(bool value)
		{
			Protected = value;
		}

		[LoadField("mStartedHeadingToShow")]
		private void LoadFieldStartedHeadingToShow(bool value)
		{
			StartedHeadingToShow = value;
		}

		[LoadField("mGotToShowLot")]
		private void LoadFieldGotToShowLot(bool value)
		{
			GotToShowLot = value;
		}

		[LoadField("mIsAwayForPassport")]
		private void LoadFieldIsAwayForPassport(bool value)
		{
			IsAwayForPassport = value;
		}

		[LoadField("mIsTravelingForPassport")]
		private void LoadFieldIsTravelingForPassport(bool value)
		{
			IsTravelingForPassport = value;
		}

		[LoadField("mIsReturningFromPassport")]
		private void LoadFieldIsReturningFromPassport(bool value)
		{
			IsReturningFromPassport = value;
		}

		[LoadField("mHadFirstKiss")]
		private void LoadFieldHadFirstKiss(bool value)
		{
			HadFirstKiss = value;
		}

		[LoadField("mHadFirstRomance")]
		private void LoadFieldHadFirstRomance(bool value)
		{
			HadFirstRomance = value;
		}

		[LoadField("mHadFirstWohoo")]
		private void LoadFieldHadFirstWohoo(bool value)
		{
			HadFirstWooHoo = value;
		}

		[LoadField("mHadBachelorParty")]
		private void LoadFieldHadBachelorParty(bool value)
		{
			HadBachelorParty = value;
		}

		[LoadField("mIsVisuallyPregnant")]
		private void LoadFieldIsVisuallyPregnant(bool value)
		{
			IsVisuallyPregnant = value;
		}

		[LoadField("Marryable")]
		private void LoadFieldMarryable(bool value)
		{
			Marryable = value;
		}

		[LoadField("CanBeKilledOnJob")]
		private void LoadFieldCanBeKilledOnJob(bool value)
		{
			CanBeKilledOnJob = value;
		}

		[LoadField("ShowSocialsOnSim")]
		private void LoadFieldShowSocialsOnSim(bool value)
		{
			ShowSocialsOnSim = value;
		}

		[LoadField("Contactable")]
		private void LoadFieldContactable(bool value)
		{
			Contactable = value;
		}

		[LoadField("CanStartFires")]
		private void LoadFieldCanStartFires(bool value)
		{
			CanStartFires = value;
		}

		[LoadField("WasCasCreated")]
		private void LoadFieldWasCasCreated(bool value)
		{
			WasCasCreated = value;
		}

		[LoadField("CarRelationships")]
		private void LoadOldCarRelationships(List<CarRelationship> values)
		{
			if (values == null || values.Count == 0)
			{
				return;
			}
			Lazy.Allocate(ref GameObjectRelationships);
			foreach (CarRelationship value in values)
			{
				GameObjectRelationships.Add(value);
			}
		}

		private bool HasFlags(FlagField test)
		{
			return (mFlags & test) == test;
		}

		private void SetFlags(FlagField flags, bool add)
		{
			if (add)
			{
				mFlags |= flags;
			}
			else
			{
				mFlags &= ~flags;
			}
		}

		private void CopyPetFields(SimDescriptionCore sdCore)
		{
			SimDescription simDescription = sdCore as SimDescription;
			if (simDescription != null)
			{
				switch (Species)
				{
				case CASAgeGenderFlags.Horse:
				{
					HorseManager horseManager = PetManager as HorseManager;
					HorseManager horseManager2 = simDescription.PetManager as HorseManager;
					horseManager.ManeHairColors = horseManager2.ManeHairColors;
					horseManager.TailHairColors = horseManager2.TailHairColors;
					horseManager.HoofHairColors = horseManager2.HoofHairColors;
					horseManager.UnicornBeardHairColors = horseManager2.UnicornBeardHairColors;
					horseManager.GeneticManeKey = horseManager2.GeneticManeKey;
					horseManager.GeneticTailKey = horseManager2.GeneticTailKey;
					horseManager.GeneticHoofKey = horseManager2.GeneticHoofKey;
					break;
				}
				}
			}
		}

		private PetManager CreatePetManager()
		{
			switch (Species)
			{
			case CASAgeGenderFlags.Dog:
			case CASAgeGenderFlags.LittleDog:
				return new DogManager(this);
			case CASAgeGenderFlags.Cat:
				return new CatManager(this);
			case CASAgeGenderFlags.Horse:
				return new HorseManager(this);
			case CASAgeGenderFlags.Deer:
				return new DeerManager(this);
			case CASAgeGenderFlags.Raccoon:
				return new RaccoonManager(this);
			default:
				return null;
			}
		}

		public static IEnumerable<SimDescription> GetAll(Repository repositories)
		{
			return new SimDescriptionEnumerable(repositories);
		}

		public static void OnWorldLoadStarted()
		{
			sLoadedSimDescriptions = new List<SimDescription>();
		}

		public static void OnWorldLoadFinished()
		{
			bool flag = false;
			int num = 0;
			while (num < sLoadedSimDescriptions.Count)
			{
				SimDescription simDescription = sLoadedSimDescriptions[num];
				if (GameStates.IsIdTravelling(simDescription.SimDescriptionId))
				{
					num++;
					continue;
				}
				flag = false;
				if (simDescription.Household == null)
				{
					if (simDescription.DeathStyle == DeathType.None)
					{
						flag = true;
					}
				}
				else if (!simDescription.Household.AllSimDescriptions.Contains(simDescription))
				{
					flag = true;
				}
				if (flag)
				{
					sLoadedSimDescriptions.RemoveAt(num);
					bool flag2 = true;
					foreach (SimDescription sLoadedSimDescription in sLoadedSimDescriptions)
					{
						if (sLoadedSimDescription.SimDescriptionId == simDescription.SimDescriptionId)
						{
							flag2 = false;
							break;
						}
					}
					MiniSimDescription miniSimDescription = MiniSimDescription.Find(simDescription.SimDescriptionId);
					bool flag3 = flag2 && miniSimDescription == null && !GameStates.IsTravelling && !GameStates.IsEditingOtherTown && simDescription.Genealogy != null && simDescription.Genealogy.HasAnyGenealogyRelations();
					if (flag3)
					{
						simDescription.Fixup();
					}
					simDescription.Dispose(flag2, false, flag3, true, true);
				}
				else
				{
					num++;
				}
			}
			FixDataSimBuilder = null;
			GameStates.CleanupEarlyDepatures();
		}

		public SimDescription()
		{
			if (sLoadedSimDescriptions != null)
			{
				sLoadedSimDescriptions.Add(this);
			}
		}

		public SimDescription(SimDescriptionCore sdCore)
		{
			mIsValidDescription = true;
			if (sLoadedSimDescriptions != null)
			{
				sLoadedSimDescriptions.Add(this);
			}
			TraitManager = new TraitManager(sdCore.TraitManager);
			TraitManager.SetSimDescription(this);
			CopyAllOutfits(sdCore);
			CopyCoreFileds(sdCore);
			SimOutfit outfit = sdCore.GetOutfit(OutfitCategories.Everyday, 0);
			Init(outfit);
			CopyPetFields(sdCore);
		}

		private void CopyCoreFileds(SimDescriptionCore sdCore)
		{
			FirstName = sdCore.FirstNameUnlocalized;
			LastName = sdCore.LastNameUnlocalized;
			mHairColors = sdCore.HairColors;
			mEyebrowColor = sdCore.EyebrowColor;
			mBodyHairColor = sdCore.BodyHairColor;
			mFacialHairColors = sdCore.FacialHairColors;
			mBeardUsesHairColor = sdCore.BeardUsesHairColor;
			mEyebrowsUseHairColor = sdCore.EyebrowsUseHairColor;
			mBodyHairUsesHairColor = sdCore.BodyHairUsesHairColor;
			PropagateHairStyle = sdCore.PropagateHairStyle;
			mGeneticHairstyleKey = sdCore.GeneticHairstyleKey;
			for (uint num = 0u; num < 8; num++)
			{
				mGeneticBodyhairStyleKeys[num] = sdCore.GeneticBodyhairStyleKeys[num];
			}
			mHomeWorld = sdCore.HomeWorld;
			if (sdCore.AgingYearsSinceLastAgeTransition != -1f)
			{
				AgingYearsSinceLastAgeTransition = sdCore.AgingYearsSinceLastAgeTransition;
			}
			LifetimeWish = sdCore.LifetimeWish;
			mFavouriteMusicType = sdCore.mFavouriteMusicType;
			mFavouriteFoodType = sdCore.mFavouriteFoodType;
			mFavouriteColor = sdCore.mFavouriteColor;
			mZodiacSign = sdCore.Zodiac;
			mBio = sdCore.mBio;
			mVoiceVariation = sdCore.VoiceVariation;
			mVoicePitchModifier = sdCore.VoicePitchModifier;
			CASSupernaturalData supernaturalData = sdCore.SupernaturalData;
			if (supernaturalData != null)
			{
				AddSupernaturalData(supernaturalData.OccultType);
				mSupernaturalData.Clone(supernaturalData);
				if (mSupernaturalData is CASRobotData)
				{
					CASRobotData cASRobotData = mSupernaturalData as CASRobotData;
					if (cASRobotData != null)
					{
						cASRobotData.SetupVFXDataIfNeeded(this, true);
					}
				}
			}
			mAlienDNAPercentage = sdCore.AlienDNAPercentage;
		}

		public SimDescription(SimOutfit defaultOutfit)
		{
			mIsValidDescription = true;
			Init(defaultOutfit);
			InitHairColors(defaultOutfit);
		}

		public void Init(SimOutfit defaultOutfit)
		{
			CASAgeGenderFlags age = Age;
			mSimFlags = defaultOutfit.AgeGenderSpecies;
			if (age != Age)
			{
				AgingYearsSinceLastAgeTransition = AgingManager.GetStaggeredSimAge(Species, Age);
			}
			if ((mSimFlags & CASAgeGenderFlags.HandednessMask) == 0)
			{
				double num = RandomGen.NextDouble();
				if (num < 0.30000001192092896)
				{
					Handedness = CASAgeGenderFlags.LeftHanded;
				}
				else if (num < 0.8999999761581421)
				{
					Handedness = CASAgeGenderFlags.RightHanded;
				}
				else
				{
					Handedness = CASAgeGenderFlags.HandednessMask;
				}
			}
			SkinToneKey = defaultOutfit.SkinToneKey;
			SkinToneIndex = defaultOutfit.SkinToneIndex;
			SecondaryNormalMapWeights = defaultOutfit.SecondaryNormalMapWeights;
			mInitialShape.Owner = (mCurrentShape.Owner = this);
			mInitialShape.Fat = (mCurrentShape.Fat = defaultOutfit.MorphWeightA);
			float fit = (mCurrentShape.Fit = defaultOutfit.MorphWeightB);
			mInitialShape.Fit = fit;
			mInitialShape.Thin = (mCurrentShape.Thin = defaultOutfit.MorphWeightC);
			mInitialShape.Pregnant = (mCurrentShape.Pregnant = defaultOutfit.MorphWeightD);
			if (CreatedSim != null)
			{
				CreatedSim.RequireImmediateBodyShapeUpdate = true;
			}
			if (mInitialShape.Fit > 0.5f)
			{
				if (mInitialShape.Fit == 1f)
				{
					mInitialShape.Weight = 0f;
				}
				else
				{
					mInitialShape.Weight = MathUtils.Clamp(mInitialShape.Weight / (mInitialShape.Fit - 1f) * -0.5f, -1f, 1f);
				}
				mInitialShape.Fit = 0.5f;
			}
			mDefaultOutfitKey = defaultOutfit.Key;
			mGenealogy = new Genealogy(this);
			SkillManager = new SkillManager(this);
			CareerManager = new CareerManager(this);
			OccultManager = new OccultManager(this);
			ReadBookDataList = new Dictionary<string, ReadBookData>();
			TraitManager.SetSimDescription(this);
			OpportunityHistory = new OpportunityHistory();
			MakeUniqueId();
			if (!IsEP11Bot)
			{
				AgingEnabled = true;
			}
			else
			{
				AgingEnabled = false;
			}
			VisaManager = new VisaManager(this);
			CelebrityManager = new CelebrityManager(SimDescriptionId);
			LifeEventManager = new LifeEventManager(this);
			RelicStats = new RelicStatTracking(this);
			TombStats = new TombStatTracking(this);
			Singing = new SingingInfo(this);
			PetManager = CreatePetManager();
			if (IsHuman)
			{
				HealthManager = new HealthManager(this, true);
			}
		}

		public void RandomizePreferences()
		{
			mZodiacSign = (Zodiac)RandomUtil.GetInt(0, 11);
			RandomizeFavoriteMusic();
			Array installedFavoriteFoodList = CASCharacter.GetInstalledFavoriteFoodList();
			mFavouriteFoodType = (FavoriteFoodType)installedFavoriteFoodList.GetValue(RandomUtil.GetInt(1, installedFavoriteFoodList.Length - 1));
			int num = RandomUtil.GetInt(0, CASCharacter.kColors.Length - 1);
			mFavouriteColor = CASCharacter.kColors[num].mColor;
		}

		private void RandomizeFavoriteMusic()
		{
			Array installedFavoriteMusicList = CASCharacter.GetInstalledFavoriteMusicList();
			mFavouriteMusicType = FavoriteMusicType.None;
			while (mFavouriteMusicType == FavoriteMusicType.Custom || mFavouriteMusicType == FavoriteMusicType.None)
			{
				mFavouriteMusicType = (FavoriteMusicType)installedFavoriteMusicList.GetValue(RandomUtil.GetInt(1, installedFavoriteMusicList.Length - 1));
			}
		}

		public void CopyGhostInfo(SimDescription sd)
		{
			IsGhost = sd.IsGhost;
			mDeathStyle = sd.mDeathStyle;
		}

		public static void PostLoadFixUp()
		{
			List<SimDescription> list = new List<SimDescription>();
			foreach (Household sHousehold in Household.sHouseholdList)
			{
				bool flag = !sHousehold.IsPreviousTravelerHousehold;
				List<SimDescription> allSimDescriptions = sHousehold.AllSimDescriptions;
				int num = 0;
				while (num < allSimDescriptions.Count)
				{
					try
					{
						sLoadedSimDescriptions.Remove(allSimDescriptions[num]);
						allSimDescriptions[num].Fixup();
						MiniSimDescription miniSimDescription = MiniSimDescription.Find(allSimDescriptions[num].SimDescriptionId);
						if (miniSimDescription != null && flag)
						{
							miniSimDescription.Instantiated = true;
						}
						if (allSimDescriptions[num].IsEnrolledInBoardingSchool())
						{
							list.Add(allSimDescriptions[num]);
						}
					}
					catch (Exception)
					{
						allSimDescriptions[num].Dispose();
						continue;
					}
					num++;
				}
				sHousehold.PostSimDescriptionLoadFixup();
			}
			if (list.Count > 0 && !GameUtils.IsInstalled(ProductVersion.EP4))
			{
				foreach (SimDescription item in list)
				{
					item.BoardingSchool.OnRemovedFromSchool();
					item.AssignSchool();
					if (item.CreatedSim == null)
					{
						item.Instantiate(item.LotHome);
					}
				}
			}
			Dictionary<SimDescription, bool> dictionary = new Dictionary<SimDescription, bool>();
			foreach (KeyValuePair<SimDescription, Dictionary<SimDescription, Relationship>> sAllRelationship in Relationship.sAllRelationships)
			{
				SimDescription key = sAllRelationship.Key;
				if (!key.IsValidDescription)
				{
					dictionary[key] = true;
				}
				List<SimDescription> list2 = new List<SimDescription>(sAllRelationship.Value.Keys);
				foreach (SimDescription item2 in list2)
				{
					if (!item2.IsValidDescription)
					{
						dictionary[item2] = true;
					}
				}
			}
			foreach (SimDescription key2 in dictionary.Keys)
			{
				Relationship.RemoveSimDescriptionRelationships(key2);
			}
			sLoadedSimDescriptions = null;
		}

		public void Fixup()
		{
			mIsValidDescription = true;
			if (TraitManager != null)
			{
				TraitManager.SetSimDescription(this);
				TraitManager.Fixup();
			}
			if (CreatedSim != null)
			{
				List<TraitChip> list = CreatedSim.Inventory.FindAll<TraitChip>(false);
				foreach (TraitChip item in list)
				{
					item.OnLoadFixup();
					if (item.Owner == null)
					{
						item.SetOwner(this);
					}
				}
			}
			MiniSimDescription miniSimDescription = MiniSimDescription.Find(SimDescriptionId);
			if ((GameStates.IsTravelling || GameStates.IsEditingOtherTown) && miniSimDescription != null)
			{
				CASGenealogy = miniSimDescription.Genealogy;
			}
			if (GameObjectRelationships != null)
			{
				int num = 0;
				while (num < GameObjectRelationships.Count)
				{
					if (!Sims3.SimIFace.Objects.IsValid(GameObjectRelationships[num].GameObjectDescription.GameObject.ObjectId))
					{
						GameObjectRelationships.RemoveAt(num);
					}
					else
					{
						num++;
					}
				}
			}
			if (mGenealogy == null)
			{
				mGenealogy = new Genealogy(this);
			}
			if (SkillManager == null)
			{
				SkillManager = new SkillManager(this);
			}
			else
			{
				SkillManager.OnLoadFixup();
			}
			if (CareerManager == null)
			{
				CareerManager = new CareerManager(this);
			}
			else
			{
				CareerManager.OnLoadFixup();
			}
			if (VisaManager == null)
			{
				VisaManager = new VisaManager(this);
			}
			else
			{
				VisaManager.OnLoadFixup();
			}
			if (CelebrityManager == null)
			{
				CelebrityManager = new CelebrityManager(SimDescriptionId);
			}
			else if (CelebrityManager.Owner == null)
			{
				CelebrityManager.ResetOwnerSimDescription(SimDescriptionId);
			}
			if (LifeEventManager == null || !LifeEventManager.IsValid)
			{
				LifeEventManager = new LifeEventManager(this);
			}
			LifeEventManager.ClearInvalidActiveNodes();
			if (OccultManager == null)
			{
				OccultManager = new OccultManager(this);
			}
			else
			{
				OccultManager.OnLoadFixup();
			}
			if (IsPet)
			{
				if (PetManager == null)
				{
					PetManager = CreatePetManager();
				}
			}
			else if (PetManager != null)
			{
				PetManager.Dispose();
				PetManager = null;
			}
			if (IsEP11Bot)
			{
				if (TraitChipManager == null)
				{
					TraitChipManager = new TraitChipManager(this);
				}
				else if (TraitChipManager.Owner == null)
				{
					TraitChipManager.ResetOwnerSimDescription(SimDescriptionId);
				}
				TraitChipManager.OnLoadFixup();
			}
			else if (TraitChipManager != null)
			{
				TraitChipManager.Dispose();
				TraitChipManager = null;
			}
			AssignSchool();
			if (mSimDescriptionId == 0)
			{
				MakeUniqueId();
			}
			if (ReadBookDataList == null)
			{
				ReadBookDataList = new Dictionary<string, ReadBookData>();
			}
			PushAgingEnabledToAgingManager();
			if (mInitialShape.Owner == null || mCurrentShape.Owner == null || mInitialShape.Owner != this || mCurrentShape.Owner != this)
			{
				mInitialShape.Owner = (mCurrentShape.Owner = this);
			}
			if (OpportunityHistory == null)
			{
				OpportunityHistory = new OpportunityHistory();
			}
			if (Gameflow.sGameLoadedFromWorldFile && !Household.IsTravelImport && !GameStates.IsIdTravelling(SimDescriptionId))
			{
				mDisplayedShape.Owner = mCurrentShape.Owner;
				mDisplayedShape.Fit = mCurrentShape.Fit;
				mDisplayedShape.Weight = mCurrentShape.Weight;
				mDisplayedShape.Pregnant = mCurrentShape.Pregnant;
				ResetLifetimeHappinessStatistics();
				mHomeWorld = GameUtils.GetCurrentWorld();
			}
			if (mHomeWorld == WorldName.Undefined)
			{
				mHomeWorld = GameUtils.GetCurrentWorld();
			}
			if (RelicStats == null)
			{
				RelicStats = new RelicStatTracking(this);
			}
			RelicStats.SetSimDescription(this);
			if (TombStats == null)
			{
				TombStats = new TombStatTracking(this);
			}
			TombStats.SetSimDescription(this);
			if (Singing == null)
			{
				Singing = new SingingInfo(this);
			}
			Singing.SetSimDesctiption(this);
			if (AssignedRole != null)
			{
				AssignedRole.OnLoadFixUp();
			}
			Lot lot = LotManager.GetLot(mVirtualLotId);
			if (lot != null)
			{
				lot.VirtualMoveIn(this);
			}
			if (Species == CASAgeGenderFlags.None)
			{
				Species = CASAgeGenderFlags.Human;
			}
			if (!CASLogic.GetSingleton().IsMusicTypeInstalled(FavoriteMusic))
			{
				RandomizeFavoriteMusic();
			}
			OutfitCategories[] array = new OutfitCategories[5]
			{
				OutfitCategories.None,
				OutfitCategories.All,
				OutfitCategories.CategoryMask,
				OutfitCategories.PrimaryCategories,
				OutfitCategories.PrimaryHorseCategories
			};
			foreach (OutfitCategories outfitCategories in array)
			{
				int outfitCount = GetOutfitCount(outfitCategories);
				if (outfitCount > 0)
				{
					RemoveOutfits(outfitCategories, true);
					Outfits.Remove(outfitCategories);
				}
			}
			if (!GameUtils.IsInstalled(ProductVersion.EP4))
			{
				Sim.PlayPretend.RemoveAllChildCostumeOutfits(this);
				if (CreatedSim != null && CreatedSim.CurrentOutfitCategory == OutfitCategories.ChildImagination)
				{
					CreatedSim.SwitchToOutfitWithoutSpin(OutfitCategories.Everyday);
				}
				RemoveOutfits(OutfitCategories.ChildImagination, true);
				Outfits.Remove(OutfitCategories.ChildImagination);
				if (SpoiledGiftHistory != null)
				{
					SpoiledGiftHistory.Clear();
					SpoiledGiftHistory = null;
				}
			}
			if (CreatedSim != null && (OccultManager == null || !OccultManager.HasOccultType(OccultTypes.Vampire | OccultTypes.Genie | OccultTypes.Werewolf | OccultTypes.Ghost)) && mSkinToneKey.InstanceId == 15475186560318337848uL)
			{
				World.ObjectSetVisualOverride(CreatedSim.ObjectId, eVisualOverrideTypes.Genie, null);
			}
		}

		public bool FixData(SimFixes simFixes)
		{
			bool result = false;
			SimBuilder fixDataSimBuilder = FixDataSimBuilder;
			fixDataSimBuilder.Clear();
			SimOutfit outfit = GetOutfit(OutfitCategories.Everyday, 0);
			SimOutfit outfit2 = GetOutfit(OutfitCategories.Naked, 0);
			if (outfit2 == null || outfit == null)
			{
				return false;
			}
			OutfitUtils.SetOutfit(fixDataSimBuilder, outfit, null);
			if ((simFixes & SimFixes.HairColor) == SimFixes.HairColor && OutfitUtils.ExtractOutfitHairColorAndDyeUsage(this, fixDataSimBuilder))
			{
				result = true;
			}
			if ((simFixes & SimFixes.NakedHair) == SimFixes.NakedHair && PropagateHairStyle)
			{
				CASPart cASPart = default(CASPart);
				CASPart[] parts = outfit2.Parts;
				for (int i = 0; i < parts.Length; i++)
				{
					CASPart cASPart2 = parts[i];
					if (cASPart2.BodyType == BodyTypes.Hair)
					{
						cASPart = cASPart2;
					}
				}
				CASPart[] parts2 = outfit.Parts;
				for (int j = 0; j < parts2.Length; j++)
				{
					CASPart part = parts2[j];
					if (part.BodyType == BodyTypes.Hair)
					{
						if (cASPart.Key != OutfitUtils.GetNakedKey(part))
						{
							OutfitUtils.MakeCategoryAppropriate(fixDataSimBuilder, OutfitCategories.Naked, this);
							RemoveOutfit(OutfitCategories.Naked, 0, true);
							ResourceKey key = fixDataSimBuilder.CacheOutfit("FixData_" + FirstName + "_" + LastName + "Naked");
							AddOutfit(new SimOutfit(key), OutfitCategories.Naked);
							result = true;
						}
						break;
					}
				}
			}
			Hashtable hashtable = GetCurrentOutfits().Clone() as Hashtable;
			foreach (OutfitCategories value in Enum.GetValues(typeof(OutfitCategories)))
			{
				int num = 0;
				ArrayList arrayList = hashtable[value] as ArrayList;
				if (arrayList == null)
				{
					continue;
				}
				arrayList = arrayList.Clone() as ArrayList;
				foreach (SimOutfit item in arrayList)
				{
					if (OutfitUtils.FixOutfit(item, simFixes))
					{
						fixDataSimBuilder.Clear();
						OutfitUtils.SetOutfit(fixDataSimBuilder, item, this);
						RemoveOutfit(value, num, true);
						ResourceKey key2 = fixDataSimBuilder.CacheOutfit("FixData_" + FirstName + "_" + LastName + value.ToString() + "_" + num);
						AddOutfit(new SimOutfit(key2), value, num);
						result = true;
					}
					num++;
				}
			}
			if ((simFixes & SimFixes.GeneticHairPart) == SimFixes.GeneticHairPart)
			{
				ResourceKey nakedKey = OutfitUtils.GetNakedKey(new CASPart(GeneticHairstyleKey));
				if (nakedKey != GeneticHairstyleKey)
				{
					GeneticHairstyleKey = nakedKey;
					result = true;
				}
			}
			return result;
		}

		public static void PostWorldLoadCleanUpPets()
		{
			if (GameUtils.IsInstalled(ProductVersion.EP5))
			{
				return;
			}
			List<SimDescription> list = new List<SimDescription>(Household.EverySimDescription());
			foreach (SimDescription item in list)
			{
				if (item.IsPet)
				{
					MiniSimDescription.RemoveMSD(item.SimDescriptionId);
					item.Dispose();
				}
			}
		}

		public static void PostWorldLoadCleanUpSupernatural()
		{
			if (GameUtils.IsInstalled(ProductVersion.EP7))
			{
				return;
			}
			List<SimDescription> list = new List<SimDescription>(Household.EverySimDescription());
			foreach (SimDescription item in list)
			{
				item.RemoveOutfits(OutfitCategories.Supernatural, true);
				if (item.OccultManager != null)
				{
					bool flag = false;
					flag |= item.IsVampire && !GameUtils.IsInstalled(ProductVersion.EP3);
					flag |= item.IsWerewolf;
					flag |= item.IsWitch;
					if (flag | item.IsFairy)
					{
						item.OccultManager.RemoveOccultType(item.OccultManager.CurrentOccultTypes);
					}
				}
				if (item.IsBonehilda)
				{
					item.Dispose();
				}
			}
		}

		public void OnHouseholdChanged(Household household, bool bUpdateHome)
		{
			mHousehold = household;
			if (bUpdateHome && household != null)
			{
				if (Household.RoommateManager != null && Household.RoommateManager.IsNPCRoommate(SimDescriptionId))
				{
					HomeWorld = GameUtils.GetCurrentWorld();
				}
				else
				{
					HomeWorld = household.GetHomeWorld();
				}
			}
			MiniSimDescription miniSimDescription = MiniSimDescription.Find(SimDescriptionId);
			if (miniSimDescription == null)
			{
				return;
			}
			if (bUpdateHome)
			{
				miniSimDescription.LotHomeId = ((LotHome == null) ? 0 : LotHome.LotId);
				if (household != null)
				{
					miniSimDescription.HomeWorld = household.GetHomeWorld();
				}
			}
			else
			{
				miniSimDescription.LotHomeId = LotHomeId;
			}
		}

		public void SetVirtualLot(Lot lot)
		{
			if (lot == null)
			{
				mVirtualLotHome = null;
				mVirtualLotId = 0uL;
			}
			else
			{
				mVirtualLotHome = lot;
				mVirtualLotId = lot.LotId;
			}
		}

		public void UpdateFromOutfit(OutfitCategories sourceCategory)
		{
			SimOutfit outfit = GetOutfit(sourceCategory, 0);
			if (outfit != null)
			{
				mDefaultOutfitKey = outfit.Key;
				CASAgeGenderFlags age = Age;
				mSimFlags = outfit.AgeGenderSpecies;
				if (age != Age)
				{
					AgingYearsSinceLastAgeTransition = AgingManager.GetStaggeredSimAge(Species, Age);
				}
				mSkinToneKey = outfit.SkinToneKey;
				mSkinToneIndex = outfit.SkinToneIndex;
				SecondaryNormalMapWeights = outfit.SecondaryNormalMapWeights;
			}
		}

		public void UpdateFromCasData(OutfitCategories sourceCategory)
		{
			CASLogic instance = CASLogic.Instance;
			mSimFlags = instance.Age | instance.Gender | instance.Species;
			Age = instance.Age;
			Gender = instance.Gender;
			Species = instance.Species;
			SimOutfit outfit = GetOutfit(sourceCategory, 0);
			if (outfit != null)
			{
				mDefaultOutfitKey = outfit.Key;
				mSkinToneKey = outfit.SkinToneKey;
				mSkinToneIndex = outfit.SkinToneIndex;
				SecondaryNormalMapWeights = outfit.SecondaryNormalMapWeights;
				CASAgeGenderFlags age = Age;
				if (age != Age)
				{
					AgingYearsSinceLastAgeTransition = AgingManager.GetStaggeredSimAge(Species, Age);
				}
			}
		}

		public DeathType SetDeathStyle(DeathType deathType, bool isSelectable)
		{
			DeathType deathType2 = mDeathStyle;
			if (deathType != DeathType.None)
			{
				if (IsPet)
				{
					switch (deathType)
					{
					case DeathType.OldAge:
						deathType = ((!isSelectable) ? ((!RandomUtil.RandomChance01(kPetNPCChanceForBlueShader)) ? DeathType.PetOldAgeBad : DeathType.PetOldAgeGood) : ((SpendableHappiness < kPetMinLifetimehappinessPointsForBlueGhost) ? DeathType.PetOldAgeBad : DeathType.PetOldAgeGood));
						break;
					}
				}
				else if (deathType != DeathType.PetOldAgeGood)
				{
					int num = 10;
				}
			}
			mDeathStyle = deathType;
			CASGhostData cASGhostData = mSupernaturalData as CASGhostData;
			if (cASGhostData != null)
			{
				cASGhostData.DeathStyle = mDeathStyle;
			}
			if (deathType != DeathType.None && deathType2 == DeathType.None)
			{
				AgingEnabled = false;
			}
			else if (deathType == DeathType.None && !IsEP11Bot)
			{
				AgingEnabled = true;
			}
			return mDeathStyle;
		}

		public void PushAgingEnabledToAgingManager()
		{
			if (!mbAgingEnabledPushedToAgingManager)
			{
				if (AgingEnabled)
				{
					AgingManager.Singleton.AddSimDescription(this);
				}
				else
				{
					AgingManager.Singleton.RemoveSimDescription(this);
				}
				mbAgingEnabledPushedToAgingManager = true;
			}
		}

		public bool IsPerformingAnyServiceOfType(ServiceType servicesFlag)
		{
			if (Service == null)
			{
				return false;
			}
			ServiceType serviceType = Service.ServiceType;
			return (servicesFlag & serviceType) != 0;
		}

		public int CompareTraits(ITraitEntryInfo traitA, ITraitEntryInfo traitB)
		{
			bool isFemale = IsFemale;
			string text = Localization.LocalizeString(isFemale, traitA.TraitNameInfo);
			string strB = Localization.LocalizeString(isFemale, traitB.TraitNameInfo);
			return text.CompareTo(strB);
		}

		public void UpdateTraitToDisplay(TraitNames traitName)
		{
			if (OnTraitToDisplayUpdated != null)
			{
				OnTraitToDisplayUpdated(traitName);
			}
		}

		public bool AddTrait(Trait t)
		{
			return AddTrait(t, false, true);
		}

		public bool AddTrait(Trait t, bool isTrained)
		{
			return AddTrait(t, isTrained, true);
		}

		public bool AddTrait(Trait t, bool isTrained, bool showFailure)
		{
			if (TraitManager.AddElement(t.Guid, false, showFailure))
			{
				TraitManager.AddTraitEffects(this, t.Guid, isTrained);
				if (CreatedSim != null)
				{
					TraitManager.AddEffectiveness(CreatedSim.SocialComponent, t.Guid);
					CreatedSim.IdleManager.NotifyTraitAdded(t);
					Sims3.Gameplay.UI.Responder.Instance.HudModel.SimTraitsChanged(CreatedSim.ObjectId);
				}
				return true;
			}
			return false;
		}

		public bool AddUniversityGraduateTrait(Trait t)
		{
			if (TraitManager.AddUniversityGraduateTrait(t.Guid))
			{
				TraitManager.AddTraitEffects(this, t.Guid, false);
				if (CreatedSim != null)
				{
					TraitManager.AddEffectiveness(CreatedSim.SocialComponent, t.Guid);
					CreatedSim.IdleManager.NotifyTraitAdded(t);
					Sims3.Gameplay.UI.Responder.Instance.HudModel.SimTraitsChanged(CreatedSim.ObjectId);
				}
				return true;
			}
			return false;
		}

		public bool AddSocialGroupTrait(Trait t)
		{
			if (TraitManager.AddSocialGroupTrait(t.Guid))
			{
				TraitManager.AddTraitEffects(this, t.Guid, false);
				if (CreatedSim != null)
				{
					TraitManager.AddEffectiveness(CreatedSim.SocialComponent, t.Guid);
					CreatedSim.IdleManager.NotifyTraitAdded(t);
					Sims3.Gameplay.UI.Responder.Instance.HudModel.SimTraitsChanged(CreatedSim.ObjectId);
				}
				return true;
			}
			return false;
		}

		public void RemoveTrait(Trait t)
		{
			if (!TraitManager.IsAcademicTrait(t.Guid))
			{
				TraitManager.RemoveTraitEffects(this, t.Guid);
				Sim createdSim = CreatedSim;
				if (createdSim != null)
				{
					TraitManager.RemoveEffectiveness(createdSim.SocialComponent, t.Guid);
					createdSim.IdleManager.NotifyTraitRemoved(t);
				}
				TraitManager.RemoveElement(t.Guid);
				if (createdSim != null)
				{
					Sims3.Gameplay.UI.Responder.Instance.HudModel.SimTraitsChanged(createdSim.ObjectId);
				}
			}
		}

		public void RemoveUniversityGraduateTrait()
		{
			if (TraitManager.UniversityGraduateTrait != null)
			{
				TraitManager.RemoveTraitEffects(this, TraitManager.UniversityGraduateTrait.Guid);
				Sim createdSim = CreatedSim;
				if (createdSim != null)
				{
					TraitManager.RemoveEffectiveness(createdSim.SocialComponent, TraitManager.UniversityGraduateTrait.Guid);
					createdSim.IdleManager.NotifyTraitRemoved(TraitManager.UniversityGraduateTrait);
				}
				TraitManager.RemoveUniversityGraduateTrait();
				if (createdSim != null)
				{
					Sims3.Gameplay.UI.Responder.Instance.HudModel.SimTraitsChanged(createdSim.ObjectId);
				}
			}
		}

		public void RemoveSocialGroupTrait()
		{
			if (TraitManager.SocialGroupTrait != null)
			{
				TraitManager.RemoveTraitEffects(this, TraitManager.SocialGroupTrait.Guid);
				Sim createdSim = CreatedSim;
				if (createdSim != null)
				{
					TraitManager.RemoveEffectiveness(createdSim.SocialComponent, TraitManager.SocialGroupTrait.Guid);
					createdSim.IdleManager.NotifyTraitRemoved(TraitManager.SocialGroupTrait);
				}
				TraitManager.RemoveSocialGroupTrait();
				if (createdSim != null)
				{
					Sims3.Gameplay.UI.Responder.Instance.HudModel.SimTraitsChanged(createdSim.ObjectId);
				}
			}
		}

		public void ResetLifetimeHappinessStatistics()
		{
			mLifetimeHappiness = 0f;
			mSpendableHappiness = 0f;
		}

		public ulong GetLegacyHappiness()
		{
			ulong num = 0uL;
			Dictionary<SimDescription, int> dictionary = new Dictionary<SimDescription, int>();
			AddAncestors(this, dictionary, 0, kNumGenerationsForLegacyHappiness);
			foreach (SimDescription key in dictionary.Keys)
			{
				num += key.LifetimeHappiness;
			}
			return num;
		}

		public void IncrementLifetimeHappiness(float delta)
		{
			if (CreatedSim != null && CreatedSim.IsSelectable && !Sims3.SimIFace.Environment.HasEditInGameModeSwitch && delta > 0f)
			{
				if (CreatedSim.BuffManager.HasElement(BuffNames.HappilyEverAfter))
				{
					delta *= kHappilyEverAfterMultiple;
				}
				mLifetimeHappiness += delta;
				mSpendableHappiness += delta;
				if (OnLifetimeHappinessChanged != null)
				{
					OnLifetimeHappinessChanged();
				}
				if (mLifetimeHappiness >= kLifetimeHappinessRewardThreshold && !Household.LifetimeHappinessNotificationShown)
				{
					CreatedSim.ShowTNSIfSelectable(LocalizeString("LifetimeHappinessNotification", CreatedSim), StyledNotification.NotificationStyle.kGameMessagePositive, ObjectGuid.InvalidObjectGuid, CreatedSim.ObjectId);
					Household.LifetimeHappinessNotificationShown = true;
				}
			}
		}

		public void SpendLifetimeHappiness(float delta)
		{
			if (delta > 0f)
			{
				mSpendableHappiness -= delta;
				if (mSpendableHappiness < 0f)
				{
					mSpendableHappiness = 0f;
				}
				if (OnLifetimeHappinessChanged != null)
				{
					OnLifetimeHappinessChanged();
				}
			}
		}

		private void AddAncestors(SimDescription current, Dictionary<SimDescription, int> sims, int depth, int maxDepth)
		{
			if (sims.ContainsKey(current))
			{
				return;
			}
			sims.Add(current, depth);
			if (Genealogy == null)
			{
				return;
			}
			foreach (Genealogy parent in Genealogy.Parents)
			{
				if (parent.SimDescription != null && (depth < maxDepth || maxDepth == -1))
				{
					AddAncestors(parent.SimDescription, sims, depth + 1, maxDepth);
				}
			}
		}

		public static string GetLocalizedFullName(string firstName, string lastName)
		{
			return Localization.LocalizeString("Ui/Global:FullName", firstName, lastName);
		}

		public bool HasRoomate(ulong toTest)
		{
			SimDescription simDescription = Find(toTest);
			if (simDescription != null && simDescription.Household == Household && Household.RoommateManager != null)
			{
				return Household.RoommateManager.IsNPCRoommate(toTest);
			}
			return false;
		}

		public void ModifyFunds(int delta)
		{
			if (Household != null && (Household.RoommateManager == null || !Household.RoommateManager.IsNPCRoommate(this)))
			{
				Household.ModifyFamilyFunds(delta);
			}
		}

		public CASAGSAvailabilityFlags GetCASAGSAvailabilityFlags()
		{
			return CASUtils.CASAGSAvailabilityFlagsFromCASAgeGenderFlags(Age | Species);
		}

		public bool HasSameCASAGSFlags(CASAGSAvailabilityFlags type)
		{
			CASAGSAvailabilityFlags cASAGSAvailabilityFlags = GetCASAGSAvailabilityFlags();
			if ((cASAGSAvailabilityFlags & type) != 0 || (type == CASAGSAvailabilityFlags.HumanAgeMask && cASAGSAvailabilityFlags == CASAGSAvailabilityFlags.None))
			{
				return true;
			}
			return false;
		}

		public bool IsDueToAgeUp()
		{
			if (AgingState == null)
			{
				return false;
			}
			return AgingManager.Singleton.SimIsOldEnoughToTransition(AgingState);
		}

		public void DisposeTravelImportedSimDesc()
		{
			Dispose(false, false, false, false, false);
		}

		public void Dispose()
		{
			Dispose(true, false, false, false, true);
		}

		public void Dispose(bool clearInstantiatedBit)
		{
			Dispose(clearInstantiatedBit, false, false, false, true);
		}

		public void Dispose(bool clearInstantiatedBit, bool keepPartnerGenealogy)
		{
			Dispose(clearInstantiatedBit, keepPartnerGenealogy, false, false, true);
		}

		public void Dispose(bool clearInstantiatedBit, bool keepPartnerGenealogy, bool addMiniSim)
		{
			Dispose(clearInstantiatedBit, keepPartnerGenealogy, addMiniSim, false, true);
		}

		public void Dispose(bool clearInstantiatedBit, bool keepPartnerGenealogy, bool addMiniSim, bool fromPostWorldInit, bool destroyAging)
		{
			if (clearInstantiatedBit)
			{
				MiniSimDescription miniSimDescription = MiniSimDescription.Find(SimDescriptionId);
				if (miniSimDescription != null)
				{
					miniSimDescription.Instantiated = false;
				}
				EventTracker.SendEvent(new DnPSubjectDestroyedEvent(null, this, true));
			}
			if (!GameStates.IsGameShuttingDown && addMiniSim)
			{
				MiniSimDescription.AddMiniSim(this);
			}
			Relationship.RemoveSimDescriptionRelationships(this);
			mIsValidDescription = false;
			if (destroyAging)
			{
				AgingEnabled = false;
			}
			if (CelebrityManager != null)
			{
				CelebrityManager.OnDispose();
				CelebrityManager = null;
			}
			if (CareerManager != null)
			{
				CareerManager.LeaveAllJobs(Career.LeaveJobReason.kDebug);
				CareerManager = null;
			}
			ClearPregnancyData();
			ClearMaternityOutfits();
			if (Household != null)
			{
				Household.Remove(this);
				mHousehold = null;
			}
			if (CreatedSim != null)
			{
				CreatedSim.Destroy();
				CreatedSim = null;
			}
			if (Service != null)
			{
				Service.EndService(this);
			}
			if (mVirtualLotHome != null)
			{
				mVirtualLotHome.VirtualMoveOut(this);
			}
			if (Partner != null && (GameStates.IsTravelling || keepPartnerGenealogy))
			{
				Partner.mPartner = null;
				mPartner = null;
			}
			else
			{
				ClearPartner();
			}
			if (clearInstantiatedBit)
			{
				if (GameStates.IsTravelling && (Sims3.Gameplay.UI.PieMenu.sSimHead == null || Sims3.Gameplay.UI.PieMenu.sSimHead.PieMenuHeadSimDescription != this))
				{
					if (fromPostWorldInit)
					{
						AssertClearOutfitsUnsafeWorks();
					}
					else
					{
						ClearOutfits(false);
					}
				}
				else if (!GameStates.IsGameShuttingDown)
				{
					ClearOutfitsExcept(OutfitCategories.Everyday, true);
				}
			}
			EventTracker.SendEvent(new SimDescriptionEvent(EventTypeId.kSimDescriptionDisposed, this));
			AlarmManager.Global.OnDispose(this);
			if (mPackingDescriptionTask != null)
			{
				Simulator.DestroyObject(mPackingDescriptionTask.ObjectId);
				mPackingDescriptionTask = null;
			}
			if (sLoadedSimDescriptions != null)
			{
				sLoadedSimDescriptions.Remove(this);
			}
			if (mGenealogy != null)
			{
				Genealogy.ClearSimDescription();
				mGenealogy = null;
			}
			if (AssignedRole != null)
			{
				AssignedRole.RemoveSimFromRole();
			}
			if (PetManager != null)
			{
				PetManager.Dispose();
				PetManager = null;
			}
			if (TraitChipManager != null)
			{
				TraitChipManager.Dispose();
				TraitChipManager = null;
			}
		}

		public void ClearPregnancyData()
		{
			if (Pregnancy != null)
			{
				Pregnancy.ClearPregnancyData();
				NullOutPregnancy();
			}
		}

		public void NullOutPregnancy()
		{
			Pregnancy = null;
			Relationship[] relationships = Relationship.GetRelationships(this);
			Relationship[] array = relationships;
			foreach (Relationship relationship in array)
			{
				relationship.InformationAbout(this).IsPregnancyKnown = false;
			}
		}

		public string LogMemberInformation()
		{
			StringBuilder stringBuilder = new StringBuilder();
			try
			{
				stringBuilder.AppendFormat(string.Format("\n Name: {0}", FullName));
				stringBuilder.AppendFormat(string.Format("\n SimDescriptionId: {0}. IsValidSimDescription: {1}", SimDescriptionId, mIsValidDescription));
				stringBuilder.AppendFormat(string.Format("\n CAS Created: {0}. CAS Flags: {1}.", WasCasCreated, mSimFlags));
				stringBuilder.AppendFormat(string.Format("\n Death Style: {0}. Ghost: {1}.", mDeathStyle, IsGhost));
				stringBuilder.AppendFormat(string.Format("\n Created by Service: {0}. HasRole: {1}. Townie: {2}.", CreatedByService, AssignedRole, IsTownie));
				stringBuilder.AppendFormat(string.Format("\n OccultType: {0}.", (OccultManager != null) ? OccultManager.CurrentOccultTypes.ToString() : "None"));
				stringBuilder.AppendFormat(string.Format("\n Occupation: {0}. Level: {1}.", (Occupation != null) ? Occupation.CareerName : "None", (Occupation != null) ? Occupation.Level : 0));
				Household household = Household;
				if (household != null)
				{
					stringBuilder.AppendFormat(string.Format("\n Household: Name: {0}. Id: {1}. IsSpecial: {2}. Members: {3}.", household.Name, household.HouseholdId, household.IsSpecialHousehold, household.NumMembers));
					string arg = ((household.LotHome != null) ? household.LotHome.ToString() : "No Home Lot");
					stringBuilder.AppendFormat(string.Format("\n Home Lot: {0}", arg));
				}
				else
				{
					stringBuilder.AppendFormat("\n Household: Invalid");
				}
				stringBuilder.AppendFormat(string.Format("\n GenderPref (Male, Female): {0}, {1}", mGenderPreferenceMale, mGenderPreferenceFemale));
				stringBuilder.AppendFormat(string.Format("\n SimDescription FlagField : {0}", mFlags));
				Sim createdSim = CreatedSim;
				string arg2 = "None";
				string arg3 = "None";
				string arg4 = "None";
				string arg5 = "None";
				string arg6 = "None";
				string arg7 = "None";
				string arg8 = "None";
				string text = "None\n";
				string arg9 = "None";
				string arg10 = "None";
				string arg11 = "None";
				if (createdSim != null)
				{
					InteractionInstance currentInteraction = createdSim.CurrentInteraction;
					if (currentInteraction != null)
					{
						arg2 = currentInteraction.GetInteractionName();
						arg4 = currentInteraction.InteractionDefinition.ToString();
						IGameObject target = currentInteraction.Target;
						if (target != null)
						{
							arg6 = target.ToString();
						}
					}
					InteractionQueue interactionQueue = createdSim.InteractionQueue;
					if (interactionQueue != null)
					{
						InteractionInstance runningInteraction = interactionQueue.RunningInteraction;
						if (runningInteraction != null)
						{
							arg3 = runningInteraction.GetInteractionName();
							arg5 = runningInteraction.InteractionDefinition.ToString();
							IGameObject target2 = runningInteraction.Target;
							if (target2 != null)
							{
								arg7 = target2.ToString();
							}
						}
					}
					arg8 = createdSim.ExitReason.ToString();
					bool flag = true;
					foreach (BuffInstance buff in createdSim.BuffManager.Buffs)
					{
						string text2 = "null mBuff";
						float num = -1f;
						Buff mBuff = buff.mBuff;
						if (mBuff != null)
						{
							text2 = mBuff.ToString();
							num = buff.UITimeoutCount;
						}
						string text3 = string.Concat("   ", text2, " from ", buff.mBuffOrigin, " (Mood effect ", buff.mAxisEffected, " ", buff.EffectValue, ", Timeout = ", string.Format("{0:#.##}", num / 60f), " hours)\n");
						if (flag)
						{
							text = "\n" + text3;
							flag = false;
						}
						else
						{
							text += text3;
						}
					}
					if (createdSim.CurrentOutfitCategory != OutfitCategories.None)
					{
						arg9 = createdSim.CurrentOutfitCategory.ToString();
					}
					if (createdSim.OutfitCategoryToUseForRoutingOffLot != OutfitCategories.None)
					{
						arg10 = createdSim.OutfitCategoryToUseForRoutingOffLot.ToString();
					}
					if (createdSim.OutfitCategoryToUseWhenSpinOutOfOuterwear != OutfitCategories.None)
					{
						arg11 = createdSim.OutfitCategoryToUseWhenSpinOutOfOuterwear.ToString();
					}
				}
				stringBuilder.AppendLine();
				stringBuilder.AppendFormat(string.Format("\n Current Interaction Name: {0}", arg2));
				stringBuilder.AppendFormat(string.Format("\n Current Interaction Definition: {0}", arg4));
				stringBuilder.AppendFormat(string.Format("\n Current Interaction Target: {0}", arg6));
				stringBuilder.AppendFormat(string.Format("\n Running Interaction Name: {0}", arg3));
				stringBuilder.AppendFormat(string.Format("\n Running Interaction Definition: {0}", arg5));
				stringBuilder.AppendFormat(string.Format("\n Running Interaction Target: {0}", arg7));
				stringBuilder.AppendFormat(string.Format("\n Exit Reason: {0}", arg8));
				stringBuilder.AppendLine();
				stringBuilder.AppendFormat("\n Current Buffs:");
				stringBuilder.AppendFormat(text);
				stringBuilder.AppendFormat(string.Format("\n Current Outfit: {0}", arg9));
				stringBuilder.AppendFormat(string.Format("\n Routing Off Lot Outfit: {0}", arg10));
				stringBuilder.AppendFormat(string.Format("\n Remove Outerwear Outfit: {0}", arg11));
			}
			catch
			{
				stringBuilder.AppendFormat(string.Format("\n Exception was thrown in LogMemberInformation(). This isn't game breaking, but a GPE should investigate."));
			}
			return stringBuilder.ToString();
		}

		public override string ToString()
		{
			return FullName;
		}

		public NameProxy GetNameProxy()
		{
			return new NameProxy(FirstName, LastName, IsFemale, IsEP11Bot);
		}

		public void UpdateShapeDeltaMultiplier(float multiplier)
		{
			mShapeDeltaMultiplier += multiplier;
			mShapeDeltaMultiplier = Math.Max(0f, mShapeDeltaMultiplier);
		}

		public void SetShapeDelta(float fitnessShapeDelta, float weightShapeDelta)
		{
			mFitnessShapeDelta = fitnessShapeDelta;
			mWeightShapeDelta = weightShapeDelta;
		}

		public bool HasShapeDelta()
		{
			if (mFitnessShapeDelta != 0f || mWeightShapeDelta != 0f || CardioVectorDays != 0f || HybridVectorDays != 0f)
			{
				return true;
			}
			return false;
		}

		private static bool DoesOutfitExistInMap(OutfitCategoryMap outfitMap, SimOutfit outfit)
		{
			foreach (DictionaryEntry item in outfitMap)
			{
				ArrayList arrayList = (ArrayList)item.Value;
				if (arrayList == null)
				{
					continue;
				}
				OutfitCategories outfitCategory = (OutfitCategories)item.Key;
				foreach (SimOutfit item2 in arrayList)
				{
					if (object.ReferenceEquals(outfit, item2))
					{
						return true;
					}
					if (outfit.Key == item2.Key)
					{
						return true;
					}
				}
			}
			return false;
		}

		public bool IsWearingMaternityOutfit()
		{
			if (mMaternityOutfits == null)
			{
				return false;
			}
			return DoesOutfitExistInMap(mMaternityOutfits, CreatedSim.CurrentOutfit);
		}

		public static bool SafeUncacheOutfit(SimOutfit outfit)
		{
			foreach (SimDescription item in GetAll(Repository.Household | Repository.NonPlayableGhost))
			{
				if (DoesOutfitExistInMap(item.mOutfits, outfit))
				{
					return false;
				}
				if (item.mMaternityOutfits != null && DoesOutfitExistInMap(item.mMaternityOutfits, outfit))
				{
					return false;
				}
			}
			outfit.Uncache();
			return true;
		}

		public void ShowPregnancy()
		{
			if (mCurrentShape.Pregnant == 0f)
			{
				SetPregnancy(0.01f, true);
			}
		}

		public void SetPregnancy(float percentPregnant)
		{
			SetPregnancy(percentPregnant, false);
		}

		public void SetPregnancy(float percentPregnant, bool playClothesSpin)
		{
			mCurrentShape.Pregnant = percentPregnant;
			if (mSim == null)
			{
				return;
			}
			if (percentPregnant == 0f)
			{
				RefreshBodyShape();
				IsVisuallyPregnant = false;
			}
			else
			{
				if (IsVisuallyPregnant)
				{
					return;
				}
				IsVisuallyPregnant = true;
				if (CreatedSim != null)
				{
					BuffTransformation transformBuff = CreatedSim.BuffManager.TransformBuff;
					if (transformBuff != null)
					{
						CreatedSim.BuffManager.RemoveElement(transformBuff.BuffGuid);
					}
				}
				OutfitCategories[] listOfCategories = ListOfCategories;
				foreach (OutfitCategories outfitCategories in listOfCategories)
				{
					if (AllowOutfitCategoryForPregnancy(outfitCategories))
					{
						ArrayList arrayList = mOutfits[outfitCategories] as ArrayList;
						if (arrayList != null && arrayList.Count > 0)
						{
							SimOutfit outfit = arrayList[0] as SimOutfit;
							BuildPregnantOutfit(outfit, outfitCategories);
							outfit = null;
						}
					}
				}
				PutOnPregnantOutfit(playClothesSpin);
				RefreshBodyShape();
			}
		}

		public void SetPetPregnant(bool isVisuallyPregnant)
		{
			if (IsPet)
			{
				IsVisuallyPregnant = isVisuallyPregnant;
			}
		}

		public void RefreshBodyShape()
		{
			if (!IsSupernaturalForm)
			{
				ChangeBodyShape(mCurrentShape.Fat, mCurrentShape.Fit, mCurrentShape.Thin, mCurrentShape.Pregnant);
			}
			if (mSim != null)
			{
				mSim.RequireImmediateBodyShapeUpdate = true;
			}
		}

		private void PutOnPregnantOutfit(bool playClothesSpin)
		{
			SimOutfit simOutfit = null;
			OutfitCategories outfitCategories = mSim.CurrentOutfitCategory;
			if (AllowOutfitCategoryForPregnancy(outfitCategories))
			{
				simOutfit = mSim.CurrentOutfit;
			}
			else
			{
				outfitCategories = OutfitCategories.Everyday;
			}
			if (simOutfit == null || !simOutfit.IsValid)
			{
				ArrayList arrayList = mOutfits[outfitCategories] as ArrayList;
				if (arrayList != null && arrayList.Count > 0)
				{
					simOutfit = arrayList[0] as SimOutfit;
				}
			}
			BuildPregnantOutfit(simOutfit, outfitCategories);
			if (playClothesSpin)
			{
				int num = 0;
				CASPart[] parts = simOutfit.Parts;
				for (int i = 0; i < parts.Length; i++)
				{
					CASPart cASPart = parts[i];
					switch (cASPart.BodyType)
					{
					case BodyTypes.FullBody:
						if ((cASPart.CategoryFlags & 0x100000) != 0)
						{
							num += 2;
						}
						break;
					case BodyTypes.UpperBody:
					case BodyTypes.LowerBody:
						if ((cASPart.CategoryFlags & 0x100000) != 0)
						{
							num++;
						}
						break;
					}
				}
				if (num == 2)
				{
					playClothesSpin = false;
				}
			}
			simOutfit = null;
			if (playClothesSpin)
			{
				mSim.SwitchToOutfitWithSpin(Sim.ClothesChangeReason.Force, outfitCategories, true);
			}
			else
			{
				mSim.SwitchToOutfitWithoutSpin(outfitCategories);
			}
		}

		public void ChangeBodyShape(float fatAmount, float fitAmount, float thinAmount)
		{
			ChangeBodyShape(fatAmount, fitAmount, thinAmount, mCurrentShape.Pregnant);
		}

		private void ChangeBodyShape(float fatAmount, float fitAmount, float thinAmount, float pregnantAmount)
		{
			if (pregnantAmount == 0f)
			{
				mOutfits.ChangeBodyShape(fatAmount, fitAmount, thinAmount, pregnantAmount);
			}
			mMaternityOutfits.ChangeBodyShape(fatAmount, fitAmount, thinAmount, pregnantAmount);
		}

		public void UpdateBodyShape(float timePassed, ObjectGuid simID)
		{
			if (IsRobot)
			{
				return;
			}
			bool isSupernaturalForm = IsSupernaturalForm;
			if (!isSupernaturalForm)
			{
				float num = mShapeDeltaMultiplier;
				if (TraitManager.HasElement(TraitNames.FastMetabolism))
				{
					num += TraitTuning.FastMetabolismBodyShapeAdd;
				}
				float num2 = 1f;
				if (CreatedSim != null && CreatedSim.BuffManager.HasElement(BuffNames.HerbGreenleaf))
				{
					num2 += Greenleaf.WeightlossRateBump;
				}
				float weight = mCurrentShape.Weight;
				float fit = mCurrentShape.Fit;
				float num3 = 0f;
				float num4 = 0f;
				if (CardioVectorDays != 0f)
				{
					num3 = 2f / (CardioVectorDays * 1440f) * (timePassed * num * num2);
					if (weight > kCardioThinValue)
					{
						num3 *= -1f;
					}
					if (fit < kCardioFitValue)
					{
						num4 = 1f / (CardioVectorDays * 1440f) * (timePassed * num);
					}
				}
				else if (HybridVectorDays != 0f)
				{
					num3 = 2f / (HybridVectorDays * 1440f) * (timePassed * num * num2);
					if (weight > kCardioThinValue)
					{
						num3 *= -1f;
					}
					num4 = 1f / (HybridVectorDays * 1440f) * timePassed * num;
				}
				else
				{
					num3 = mWeightShapeDelta * timePassed * num;
					num4 = mFitnessShapeDelta * timePassed * num;
				}
				float num5 = Math.Min(1f, timePassed / (1440f * kWeightBodyShapeDecay)) * 2f;
				if (Weight > mInitialShape.Weight)
				{
					num5 *= -1f;
				}
				float num6 = Math.Min(1f, timePassed / (1440f * kFitBodyShapeDecay));
				if (Fitness > mInitialShape.Fit)
				{
					num6 *= -1f;
				}
				if (num3 == 0f)
				{
					if (Weight < mInitialShape.Weight)
					{
						mCurrentShape.Weight = Math.Min(mInitialShape.Weight, Weight + num5);
					}
					else if (Weight > mInitialShape.Weight)
					{
						mCurrentShape.Weight = Math.Max(mInitialShape.Weight, Weight + num5);
					}
				}
				else
				{
					mCurrentShape.Weight = MathUtils.Clamp(Weight + num5 + num3, -1f, 1f);
					if (CardioVectorDays != 0f || HybridVectorDays != 0f)
					{
						if (weight <= kCardioThinValue && mCurrentShape.Weight >= kCardioThinValue)
						{
							mCurrentShape.Weight = kCardioThinValue;
						}
						if (mCurrentShape.Weight <= kCardioThinValue && weight >= kCardioThinValue)
						{
							mCurrentShape.Weight = kCardioThinValue;
						}
					}
				}
				if (num4 == 0f)
				{
					if (Fitness < mInitialShape.Fit)
					{
						mCurrentShape.Fit = Math.Min(mInitialShape.Fit, Fitness + num6);
					}
					else if (Fitness > mInitialShape.Fit)
					{
						mCurrentShape.Fit = Math.Max(mInitialShape.Fit, Fitness + num6);
					}
				}
				else
				{
					mCurrentShape.Fit = MathUtils.Clamp(Fitness + num6 + num4, -1f, 1f);
					if (CardioVectorDays != 0f && fit <= kCardioFitValue && mCurrentShape.Fit >= kCardioFitValue)
					{
						mCurrentShape.Fit = kCardioFitValue;
					}
					if (mCurrentShape.Fit >= Athletic.AthleticSkill_AdonisFitnessAmt)
					{
						EventTracker.SendEvent(EventTypeId.kAchievedMaximumFitness, CreatedSim);
					}
				}
			}
			mTimePassedSinceBodyShapeUpdate += timePassed;
			if (mTimePassedSinceBodyShapeUpdate > 15f || CreatedSim.RequireImmediateBodyShapeUpdate)
			{
				float value = mCurrentShape.Fat - mDisplayedShape.Fat;
				float value2 = mCurrentShape.Thin - mDisplayedShape.Thin;
				float value3 = mCurrentShape.Fit - mDisplayedShape.Fit;
				float value4 = mCurrentShape.Pregnant - mDisplayedShape.Pregnant;
				bool shouldExpireThumbnails = false;
				if (Math.Abs(value) + Math.Abs(value2) + Math.Abs(value3) + Math.Abs(value4) > kBodyShapeChangeForUpdate)
				{
					shouldExpireThumbnails = true;
				}
				if (!isSupernaturalForm)
				{
					ChangeBodyShape(mCurrentShape.Fat, mCurrentShape.Fit, mCurrentShape.Thin, mCurrentShape.Pregnant);
				}
				SetBodyShapeInGameObject(simID, shouldExpireThumbnails);
				mTimePassedSinceBodyShapeUpdate = 0f;
				CreatedSim.RequireImmediateBodyShapeUpdate = false;
			}
		}

		public bool IsInitialBodyShape()
		{
			return Math.Abs(mInitialShape.Weight - mCurrentShape.Weight) + Math.Abs(mInitialShape.Fit - mCurrentShape.Fit) < 0.01f;
		}

		public void ResetBodyShape()
		{
			SetBodyShape(mInitialShape.Weight, mInitialShape.Fit);
		}

		public void SetBodyShape(float weight, float fitness)
		{
			Weight = weight;
			Fitness = fitness;
			ChangeBodyShape(mCurrentShape.Fat, mCurrentShape.Fit, mCurrentShape.Thin, mCurrentShape.Pregnant);
			if (CreatedSim != null)
			{
				CreatedSim.RequireImmediateBodyShapeUpdate = true;
			}
		}

		public void SetBodyShapeInGameObject(ObjectGuid simID, bool shouldExpireThumbnails)
		{
			if (simID != ObjectGuid.InvalidObjectGuid)
			{
				HudModel hudModel = (HudModel)Sims3.UI.Responder.Instance.HudModel;
				if (hudModel != null && shouldExpireThumbnails)
				{
					if (Household != null)
					{
						Household.InvalidateThumbnail();
					}
					mDisplayedShape.Fat = mCurrentShape.Fat;
					mDisplayedShape.Fit = mCurrentShape.Fit;
					mDisplayedShape.Thin = mCurrentShape.Thin;
					mDisplayedShape.Pregnant = mCurrentShape.Pregnant;
					int length = Enum.GetValues(typeof(MoodID)).Length;
					for (int i = 0; i < length; i++)
					{
						int length2 = Enum.GetValues(typeof(ThumbnailSize)).Length;
						for (int j = 0; j < length2; j++)
						{
							ThumbnailKey thumbnailForGameObject = hudModel.GetThumbnailForGameObject(simID, (ThumbnailSize)j, i);
							thumbnailForGameObject.mCamera = ThumbnailCamera.Default;
							ThumbnailManager.ExpireThumbnail(thumbnailForGameObject);
							thumbnailForGameObject.mCamera = ThumbnailCamera.Default;
							ThumbnailManager.ExpireThumbnail(thumbnailForGameObject);
							thumbnailForGameObject.mCamera = ThumbnailCamera.Body;
							ThumbnailManager.ExpireThumbnail(thumbnailForGameObject);
						}
					}
					hudModel.OnSimAppearanceChanged(simID);
				}
			}
			CASUtils.SetBodyShapeInGameObject(mCurrentShape.Fat, mCurrentShape.Fit, mCurrentShape.Thin, mCurrentShape.Pregnant, simID);
		}

		public bool IsBloodRelated(ISimDescription sim)
		{
			return Genealogy.IsBloodRelated(sim.CASGenealogy as Genealogy);
		}

		public int NumNonFamilyFriends()
		{
			IEnumerable<Relationship> enumerable = Relationship.Get(this);
			int num = 0;
			foreach (Relationship item in enumerable)
			{
				SimDescription otherSimDescription = item.GetOtherSimDescription(this);
				if (otherSimDescription != null && !mGenealogy.IsBloodRelated(otherSimDescription.Genealogy))
				{
					LTRData lTRData = LTRData.Get(item.LTR.CurrentLTR);
					if (lTRData.IsFriendly || lTRData.IsRomantic)
					{
						num++;
					}
				}
			}
			MiniSimDescription miniSimDescription = MiniSimDescription.Find(SimDescriptionId);
			if (miniSimDescription != null)
			{
				foreach (MiniRelationship miniRelationship in miniSimDescription.MiniRelationships)
				{
					MiniSimDescription miniSimDescription2 = MiniSimDescription.Find(miniRelationship.SimDescriptionId);
					if (miniSimDescription2 != null && !miniSimDescription2.Instantiated && (miniSimDescription2.mDeathStyle == DeathType.None || miniSimDescription2.IsPlayableGhost) && !miniRelationship.AreRelated() && (miniRelationship.AreFriends() || miniRelationship.AreRomantic()))
					{
						num++;
					}
				}
			}
			if (GameObjectRelationships != null)
			{
				foreach (GameObjectRelationship gameObjectRelationship in GameObjectRelationships)
				{
					LTRData lTRData2 = LTRData.Get(gameObjectRelationship.CurrentLTR);
					if (lTRData2.IsFriendly)
					{
						num++;
					}
				}
			}
			return num;
		}

		public int NumNonFamilyRelationships()
		{
			IEnumerable<Relationship> enumerable = Relationship.Get(this);
			int num = 0;
			foreach (Relationship item in enumerable)
			{
				SimDescription otherSimDescription = item.GetOtherSimDescription(this);
				if (otherSimDescription != null && !mGenealogy.IsBloodRelated(otherSimDescription.Genealogy) && item.LTR.CurrentLTR != LongTermRelationshipTypes.Stranger)
				{
					num++;
				}
			}
			MiniSimDescription miniSimDescription = MiniSimDescription.Find(SimDescriptionId);
			if (miniSimDescription != null)
			{
				foreach (MiniRelationship miniRelationship in miniSimDescription.MiniRelationships)
				{
					MiniSimDescription miniSimDescription2 = MiniSimDescription.Find(miniRelationship.SimDescriptionId);
					if (miniSimDescription2 != null && !miniSimDescription2.Instantiated && (miniSimDescription2.mDeathStyle == DeathType.None || miniSimDescription2.IsPlayableGhost) && !miniRelationship.AreRelated())
					{
						num++;
					}
				}
			}
			if (GameObjectRelationships != null)
			{
				num += GameObjectRelationships.Count;
			}
			return num;
		}

		public Sim Instantiate(Lot lot)
		{
			return Instantiate(lot, mDefaultOutfitKey);
		}

		public Sim Instantiate(Lot lot, ResourceKey outfitKey)
		{
			Lot virtualLotHome = VirtualLotHome;
			if (virtualLotHome == null)
			{
				return InstantiateOffScreen(lot, outfitKey);
			}
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor != null)
			{
				Door associatedNPCDoor = virtualLotHome.GetAssociatedNPCDoor(this);
				if (associatedNPCDoor != null)
				{
					uint numLanes = associatedNPCDoor.PortalComponent.GetNumLanes();
					for (uint num = 0u; num < numLanes; num++)
					{
						Slot[] slotsForLaneIndex = associatedNPCDoor.PortalComponent.GetSlotsForLaneIndex(num);
						foreach (Slot slot in slotsForLaneIndex)
						{
							int roomIdOfSlot = associatedNPCDoor.GetRoomIdOfSlot(slot);
							if (virtualLotHome.IsRoomHidden(roomIdOfSlot))
							{
								continue;
							}
							Vector3 positionOfSlot = associatedNPCDoor.GetPositionOfSlot(slot);
							if (selectedActor.IsPointInLotSafelyRoutable(virtualLotHome, positionOfSlot))
							{
								LotLocation location = default(LotLocation);
								World.GetLotLocation(positionOfSlot, ref location);
								if (lot.LotLocationIsPublicResidential(location))
								{
									Audio.StartObjectSound(associatedNPCDoor.ObjectId, "shell_door_apt_close", false);
									return Instantiate(positionOfSlot, outfitKey);
								}
							}
						}
					}
				}
				ElevatorDoors[] objects = virtualLotHome.GetObjects<ElevatorDoors>();
				ElevatorDoors[] array = objects;
				foreach (ElevatorDoors elevatorDoors in array)
				{
					if (elevatorDoors.Level != virtualLotHome.CurrentLotDisplayLevel && virtualLotHome.IsRoomPublic(elevatorDoors.GetRoomIdOfSlot(Slot.RoutingSlot_0)))
					{
						Vector3 pos = elevatorDoors.GetPositionOfSlot(Slot.RoutingSlot_0);
						Vector3 fwd = Vector3.Invalid;
						World.FindGoodLocationParams fglParams = new World.FindGoodLocationParams(pos);
						fglParams.BooleanConstraints |= FindGoodLocationBooleans.Routable;
						fglParams.BooleanConstraints |= FindGoodLocationBooleans.PreferEmptyTiles;
						fglParams.BooleanConstraints |= FindGoodLocationBooleans.StayInRoom;
						if (GlobalFunctions.FindGoodLocation(selectedActor, fglParams, out pos, out fwd) && selectedActor.IsPointInLotSafelyRoutable(virtualLotHome, pos))
						{
							return Instantiate(pos, outfitKey);
						}
					}
				}
			}
			Vector3 positionNearLotCorners = Service.GetPositionNearLotCorners(virtualLotHome);
			return Instantiate(positionNearLotCorners, outfitKey);
		}

		public Sim InstantiateOffScreen(Lot lot)
		{
			Vector3 positionInRandomLot = Service.GetPositionInRandomLot(lot);
			return Instantiate(positionInRandomLot);
		}

		public Sim InstantiateOffScreen(Lot lot, ResourceKey outfitKey)
		{
			Vector3 positionInRandomLot = Service.GetPositionInRandomLot(lot);
			return Instantiate(positionInRandomLot, outfitKey);
		}

		public Sim Instantiate(Vector3 position)
		{
			return Instantiate(position, mDefaultOutfitKey);
		}

		public Sim Instantiate(Vector3 position, bool addInitialObjects)
		{
			return Instantiate(position, mDefaultOutfitKey, addInitialObjects);
		}

		public Sim Instantiate(Vector3 position, ResourceKey outfitKey)
		{
			return Instantiate(position, outfitKey, true);
		}

		public Sim Instantiate(Vector3 position, ResourceKey outfitKey, bool addInitialObjects)
		{
			return Instantiate(position, outfitKey, addInitialObjects, false);
		}

		public Sim Instantiate(Vector3 position, ResourceKey outfitKey, bool addInitialObjects, bool forceAlwaysAnimate)
		{
			if (CreatedSim != null)
			{
				return CreatedSim;
			}
			if (AgingState != null)
			{
				bool flag = outfitKey == mDefaultOutfitKey;
				AgingState.PreInstantiateSim(ref outfitKey);
				if (flag)
				{
					mDefaultOutfitKey = outfitKey;
				}
			}
			int capacity = (forceAlwaysAnimate ? 4 : 2);
			Hashtable hashtable = new Hashtable(capacity);
			hashtable["simOutfitKey"] = outfitKey;
			hashtable["rigKey"] = CASUtils.GetRigKeyForAgeGenderSpecies(Age | Gender | Species);
			if (forceAlwaysAnimate)
			{
				hashtable["enableSimPoseProcessing"] = 1u;
				hashtable["animationRunsInRealtime"] = 1u;
			}
			string instanceName = "GameSim";
			ProductVersion version = ProductVersion.BaseGame;
			if (Species != CASAgeGenderFlags.Human)
			{
				instanceName = "Game" + Species;
				version = ProductVersion.EP5;
				addInitialObjects = false;
			}
			SimInitParameters initData = new SimInitParameters(this);
			Sim sim = GlobalFunctions.CreateObjectWithOverrides(instanceName, version, position, 0, Vector3.UnitZ, hashtable, initData) as Sim;
			if (sim != null)
			{
				sim.SimRoutingComponent.EnableDynamicFootprint();
				sim.SimRoutingComponent.ForceUpdateDynamicFootprint();
				if (addInitialObjects)
				{
					sim.AddInitialObjects(!sim.IsSelectable);
				}
				PushAgingEnabledToAgingManager();
				if (Teen)
				{
					Skill skill = sim.SkillManager.AddElement(SkillNames.Homework);
					while (skill.SkillLevel < kTeenHomeworkSkillStartLevel)
					{
						skill.ForceGainPointsForLevelUp();
					}
				}
				OccultManager.SetupForInstantiatedSim();
				if (GameUtils.IsFutureWorld())
				{
					CauseEffectService.ApplyCauseAndEffectModsToSim(sim);
				}
				if (IsAlien)
				{
					World.ObjectSetVisualOverride(sim.ObjectId, eVisualOverrideTypes.Alien, null);
				}
				EventTracker.SendEvent(EventTypeId.kSimInstantiated, null, sim);
				MiniSimDescription miniSimDescription = MiniSimDescription.Find(SimDescriptionId);
				if (miniSimDescription != null && (GameStates.IsTravelling || mHomeWorld != GameUtils.GetCurrentWorld()))
				{
					miniSimDescription.UpdateInWorldRelationships(this);
				}
				if (HealthManager != null)
				{
					HealthManager.Startup();
				}
				if (Household.RoommateManager != null && Household.RoommateManager.IsNPCRoommate(SimDescriptionId))
				{
					Household.RoommateManager.AddRoommateInteractions(sim);
				}
			}
			if (SkinToneKey.InstanceId == 15475186560318337848uL && !OccultManager.HasOccultType(OccultTypes.Vampire) && !OccultManager.HasOccultType(OccultTypes.Werewolf) && !IsGhost)
			{
				World.ObjectSetVisualOverride(CreatedSim.ObjectId, eVisualOverrideTypes.Genie, null);
			}
			if (Household.IsAlienHousehold)
			{
				(Sims3.UI.Responder.Instance.HudModel as HudModel).OnSimCurrentWorldChanged(true, this);
			}
			return sim;
		}

		public Relationship GetRelationship(SimDescription d, bool createIfNone)
		{
			return Relationship.Get(this, d, createIfNone, true);
		}

		public Relationship GetRelationship(SimDescription d, bool createIfNone, bool checkForAttraction)
		{
			return Relationship.Get(this, d, createIfNone, checkForAttraction);
		}

		public IMiniRelationship GetMiniRelationship(IMiniSimDescription other)
		{
			SimDescription simDescription = other as SimDescription;
			if (simDescription != null && simDescription.IsValidDescription)
			{
				return GetRelationship(simDescription, false);
			}
			MiniSimDescription miniSimDescription = MiniSimDescription.Find(SimDescriptionId);
			if (miniSimDescription != null)
			{
				return miniSimDescription.GetMiniRelationship(other);
			}
			return null;
		}

		public bool AcquireOccupation(AcquireOccupationParameters occupationParameters)
		{
			if (CareerManager != null)
			{
				return CareerManager.AcquireOccupation(occupationParameters);
			}
			return false;
		}

		public bool AssignSchool()
		{
			return AssignSchool(false);
		}

		public bool AssignSchool(bool debugCreateCareer)
		{
			if (GameUtils.IsInstalled(ProductVersion.EP4) && OccultManager.HasOccultType(OccultTypes.ImaginaryFriend))
			{
				OccultImaginaryFriend occultImaginaryFriend = OccultManager.GetOccultType(OccultTypes.ImaginaryFriend) as OccultImaginaryFriend;
				if (occultImaginaryFriend != null && !occultImaginaryFriend.IsReal)
				{
					return false;
				}
			}
			if (!IsHuman)
			{
				return false;
			}
			School school = CareerManager.School;
			if (Child && (school == null || (school != null && school.CareerLoc == null)) && (DeathStyle == DeathType.None || IsPlayableGhost))
			{
				return AssignSchool(Career.FindClosestCareerLocation(this, OccupationNames.SchoolElementary), debugCreateCareer);
			}
			if (Teen && (school == null || school is SchoolElementary || (school != null && school.CareerLoc == null)) && (DeathStyle == DeathType.None || IsPlayableGhost))
			{
				return AssignSchool(Career.FindClosestCareerLocation(this, OccupationNames.SchoolHigh), debugCreateCareer);
			}
			return false;
		}

		public bool AssignSchool(CareerLocation location, bool debugCreateCareer)
		{
			if (IsEnrolledInBoardingSchool())
			{
				return false;
			}
			if (!IsHuman)
			{
				return false;
			}
			if (location == null)
			{
				return false;
			}
			School school = CareerManager.School;
			if (school != null)
			{
				school.LeaveJob(false, Career.LeaveJobReason.kDebug);
			}
			AcquireOccupationParameters occupationParameters = new AcquireOccupationParameters(location, false, true);
			occupationParameters.CharacterImportRequest = debugCreateCareer;
			return AcquireOccupation(occupationParameters);
		}

		public void OnPickFromPanel(UIMouseEventArgs eventArgs, GameObjectHit gameObjectHit)
		{
			Sims3.Gameplay.UI.PieMenu.ClearInteractions();
			Sims3.Gameplay.UI.PieMenu.HidePieMenuSimHead = true;
			Sims3.UI.Hud.PieMenu.sIncrementalButtonIndexing = true;
			Sim activeActor = Sim.ActiveActor;
			if (activeActor == null)
			{
				return;
			}
			if (activeActor.InteractionQueue.CanPlayerQueue())
			{
				List<InteractionObjectPair> list = new List<InteractionObjectPair>();
				if (IsHuman)
				{
					if (CreatedSim != null && !IsDroppingOut && !GameStates.IsEarlyDepartureSim(SimDescriptionId))
					{
						list.Add(new InteractionObjectPair(CallOver.Singleton, CreatedSim));
					}
					bool flag = Household != null && Household.IsAlienHousehold;
					if (GameUtils.IsInstalled(ProductVersion.EP8) && !flag)
					{
						InteractionDefinition interaction = new Mailbox.WriteLoveLetter.Definition(SimDescriptionId);
						list.Add(new InteractionObjectPair(interaction, activeActor));
					}
					if (GameUtils.IsInstalled(ProductVersion.EP10))
					{
						OccultMermaid.SignalMermaid.Definition interaction2 = new OccultMermaid.SignalMermaid.Definition(this);
						list.Add(new InteractionObjectPair(interaction2, activeActor));
					}
					IPhone phone = activeActor.Inventory.Find<IPhone>();
					if (phone != null)
					{
						list.Add(new InteractionObjectPair(phone.GetCallChatFromRelationPanelDefinition(this), phone));
						if (GameUtils.IsInstalled(ProductVersion.EP4))
						{
							list.Add(new InteractionObjectPair(phone.GetCallPrank(this), phone));
						}
						if (GameUtils.IsInstalled(ProductVersion.EP9))
						{
							list.Add(new InteractionObjectPair(phone.GetSendChatTextFromRelationPanelDefinition(this), phone));
							list.Add(new InteractionObjectPair(phone.GetSendInsultTextFromRelationPanelDefinition(this), phone));
							list.Add(new InteractionObjectPair(phone.GetSendPictureTextFromRelationPanelDefinition(this), phone));
							list.Add(new InteractionObjectPair(phone.GetSendSecretAdmirerTextFromRelationPanelDefinition(this), phone));
							list.Add(new InteractionObjectPair(phone.GetSendBreakUpTextFromRelationPanelDefinition(this), phone));
							list.Add(new InteractionObjectPair(phone.GetSendWooHootyTextFromRelationPanelDefinition(this), phone));
						}
						if (!IsEnrolledInBoardingSchool() && !IsDroppingOut && !GameStates.IsEarlyDepartureSim(SimDescriptionId))
						{
							list.Add(new InteractionObjectPair(phone.GetCallInviteOverFromRelationPanelDefinition(this, true), phone));
							list.Add(new InteractionObjectPair(phone.GetCallInviteToLotFromRelationPanelDefintion(this), phone));
							list.Add(new InteractionObjectPair(phone.GetCallAskOutOnDateFromRelationPanelDefintion(this), phone));
							if (!flag)
							{
								list.Add(new InteractionObjectPair(phone.GetCallInviteHouseholdOverFromRelationshipPanelDefiniton(this), phone));
							}
							list.Add(new InteractionObjectPair(phone.GetCallInviteToAttendGraduationFromRelationPanelDefinition(this), phone));
						}
						else
						{
							list.Add(new InteractionObjectPair(phone.GetRemoveFromBoardingSchool(this), phone));
						}
					}
				}
				else if (IsPet)
				{
					if (CreatedSim != null)
					{
						list.Add(new InteractionObjectPair(Sim.CallPet.Singleton, CreatedSim));
					}
					IPhone phone2 = activeActor.Inventory.Find<IPhone>();
					if (phone2 != null)
					{
						list.Add(new InteractionObjectPair(phone2.GetCallBringPetOverFromRelationshipPanelDefinition(this), phone2));
					}
				}
				if (CelebrityManager.CanSocialize(activeActor.SimDescription, this))
				{
					Sims3.Gameplay.UI.PieMenu.TestAndBringUpPieMenu(CreatedSim, eventArgs, gameObjectHit, list, InteractionMenuTypes.Normal);
					return;
				}
				GreyedOutTooltipCallback greyedOutTooltipCallbackForced = InteractionInstance.CreateTooltipCallback(Localization.LocalizeString("Gameplay/CelebritySystem/CelebrityManager:NotAbleToSocialize"));
				Sims3.Gameplay.UI.PieMenu.TestAndBringUpPieMenu(CreatedSim, eventArgs, gameObjectHit, list, InteractionMenuTypes.Normal, "Gameplay/Abstracts/GameObject:NoInteractions", false, greyedOutTooltipCallbackForced);
			}
			else
			{
				Vector2 position = ((!(eventArgs.DestinationWindow != null)) ? eventArgs.MousePosition : eventArgs.DestinationWindow.WindowToScreen(eventArgs.MousePosition));
				Sims3.Gameplay.UI.PieMenu.ShowGreyedOutTooltip(Localization.LocalizeString("Gameplay/Abstracts/GameObject:TooManyInteractions"), position);
			}
		}

		public void ClearSpecialFlags()
		{
			MotivesDontDecay = false;
			ShowSocialsOnSim = true;
		}

		public void BuildOutfitsOfType(OutfitCategories[] categories, string builderInstanceNamePrefix)
		{
			if (categories == null || categories.Length <= 0)
			{
				return;
			}
			SimBuilder simBuilder = new SimBuilder();
			simBuilder.TextureSize = 1024u;
			simBuilder.UseCompression = true;
			OutfitUtils.SetOutfit(simBuilder, GetOutfit(OutfitCategories.Everyday, 0), this);
			foreach (OutfitCategories outfitCategories in categories)
			{
				if (GetOutfitCount(outfitCategories) == 0)
				{
					OutfitUtils.MakeCategoryAppropriate(simBuilder, outfitCategories, this);
					ResourceKey key = simBuilder.CacheOutfit("BuildOutfitsOfType_" + FullName + "_" + simBuilder.Age.ToString() + "_" + outfitCategories);
					AddOutfit(new SimOutfit(key), outfitCategories);
				}
			}
			if (simBuilder != null)
			{
				simBuilder.Dispose();
				simBuilder = null;
			}
		}

		public void RemoveBodyTypeFromAllOutfits(BodyTypes bodyType)
		{
			List<BodyTypes> list = new List<BodyTypes>(1);
			list.Add(bodyType);
			RemoveBodyTypeFromAllOutfits(list);
		}

		public void RemoveBodyTypeFromAllOutfits(IList<BodyTypes> bodyTypes)
		{
			OutfitCategories[] listOfCategories = ListOfCategories;
			foreach (OutfitCategories outfitCategories in listOfCategories)
			{
				if (outfitCategories != OutfitCategories.Supernatural)
				{
					ArrayList outfitsInCategory = mOutfits[outfitCategories] as ArrayList;
					RemoveBodyTypeFromAllOutfitsInList(bodyTypes, outfitCategories, outfitsInCategory, false);
					ArrayList outfitsInCategory2 = mMaternityOutfits[outfitCategories] as ArrayList;
					RemoveBodyTypeFromAllOutfitsInList(bodyTypes, outfitCategories, outfitsInCategory2, true);
				}
			}
		}

		private void RemoveBodyTypeFromAllOutfitsInList(IList<BodyTypes> bodyTypes, OutfitCategories category, ArrayList outfitsInCategory, bool bMaternity)
		{
			if (outfitsInCategory == null)
			{
				return;
			}
			SimBuilder simBuilder = new SimBuilder();
			if (category == OutfitCategories.Special && IsMermaid)
			{
				List<uint> list = new List<uint>();
				for (int i = 0; i < outfitsInCategory.Count; i++)
				{
					list.Add(GetSpecialOutfitKeyForIndex(i));
				}
				{
					foreach (uint item in list)
					{
						SimOutfit specialOutfit = GetSpecialOutfit(item);
						OutfitUtils.SetOutfit(simBuilder, specialOutfit, this);
						bool flag = false;
						CASPart[] parts = specialOutfit.Parts;
						for (int j = 0; j < parts.Length; j++)
						{
							CASPart part = parts[j];
							if (bodyTypes.Contains(part.BodyType))
							{
								flag = true;
								simBuilder.RemovePart(part);
							}
						}
						if (flag)
						{
							RemoveSpecialOutfit(item);
							ResourceKey resourceKey = simBuilder.CacheOutfit("RemoveBodyTypeFromAllOutfits_" + FullName + "_" + category.ToString() + "_" + item);
							if (resourceKey != ResourceKey.kInvalidResourceKey)
							{
								SimOutfit outfit = new SimOutfit(resourceKey);
								AddSpecialOutfit(outfit, item);
							}
						}
					}
					return;
				}
			}
			for (int k = 0; k < outfitsInCategory.Count; k++)
			{
				SimOutfit simOutfit = outfitsInCategory[k] as SimOutfit;
				OutfitUtils.SetOutfit(simBuilder, simOutfit, this);
				bool flag2 = false;
				CASPart[] parts2 = simOutfit.Parts;
				for (int l = 0; l < parts2.Length; l++)
				{
					CASPart part2 = parts2[l];
					if (bodyTypes.Contains(part2.BodyType))
					{
						flag2 = true;
						simBuilder.RemovePart(part2);
					}
				}
				if (flag2)
				{
					RemoveOutfit(category, k, true, bMaternity);
					ResourceKey resourceKey2 = simBuilder.CacheOutfit("RemoveBodyTypeFromAllOutfits_" + FullName + "_" + category.ToString() + "_" + k);
					if (resourceKey2 != ResourceKey.kInvalidResourceKey)
					{
						SimOutfit outfit2 = new SimOutfit(resourceKey2);
						AddOutfit(outfit2, category, k, bMaternity);
					}
				}
				simBuilder.Clear();
			}
		}

		public void FindSuitableVirtualHome()
		{
			FindSuitableVirtualHome(null);
		}

		public void FindSuitableVirtualHome(List<Lot> lots)
		{
			Service createdByService = CreatedByService;
			if ((createdByService != null && createdByService.ServiceType == ServiceType.GrimReaper) || (createdByService == null && !IsFrankenstein))
			{
				return;
			}
			bool flag = false;
			if (lots == null)
			{
				lots = LotManager.AllHabitableShellLots;
				flag = true;
			}
			if (lots.Count == 0)
			{
				return;
			}
			int num = Math.Max((int)((float)lots.Count * kShellsLivableByServiceSims), lots.Count - 1);
			float num2 = 0f;
			float[] array = new float[num + 1];
			for (int i = 0; i <= num; i++)
			{
				float num3 = lots[i].VirtualSlotsFilled;
				array[i] = lots[i].VirtualSlotsFilled;
				if (num3 > num2)
				{
					num2 = num3;
				}
			}
			for (int j = 0; j <= num; j++)
			{
				array[j] = num2 - array[j] + 1f;
			}
			int weightedIndex = RandomUtil.GetWeightedIndex(array);
			if (weightedIndex < lots.Count)
			{
				lots[weightedIndex].VirtualMoveIn(this);
				if (flag)
				{
					lots[weightedIndex].PlaceInNPCDoor(this);
				}
			}
		}

		public void SendSimHome()
		{
			Lot lotHome = LotHome;
			if (lotHome == null)
			{
				if (CreatedSim != null)
				{
					if (ChildOrAbove)
					{
						Sim.MakeSimGoHome(CreatedSim, false, new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior));
					}
					else
					{
						CreatedSim.FadeOut(false, true);
					}
				}
			}
			else if (CreatedSim != null)
			{
				if (ChildOrAbove)
				{
					Sim.MakeSimGoHome(CreatedSim, false, new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior));
				}
				else
				{
					CreatedSim.SetToResetAndSendHome();
				}
			}
			else
			{
				Sim sim = Instantiate(lotHome.EntryPoint());
				sim.MoveToRoutablePointInsideNearFrontDoor(lotHome);
			}
		}

		public IEnumerable<ISimDescription> GetHouseholdSims()
		{
			List<ISimDescription> list = new List<ISimDescription>();
			if (Household != null)
			{
				foreach (SimDescription simDescription in Household.SimDescriptions)
				{
					list.Add(simDescription);
				}
			}
			return list;
		}

		public IEnumerable<ISimDescription> GetAllHouseholdPetAndHumanSimDescriptions()
		{
			List<ISimDescription> list = new List<ISimDescription>();
			if (Household != null)
			{
				foreach (SimDescription allSimDescription in Household.AllSimDescriptions)
				{
					list.Add(allSimDescription);
				}
			}
			return list;
		}

		public bool IsEnrolledInBoardingSchool()
		{
			if (BoardingSchool != null)
			{
				return BoardingSchool.IsEnrolled;
			}
			return false;
		}

		public bool IsLivingWithAnimalExpert()
		{
			if (Household != null)
			{
				return Household.HasAnimalExpert();
			}
			return false;
		}

		public void SetupReturnAlarm(int hoursTillReturn)
		{
			IsAwayForPassport = true;
			mReturnSimAlarm = AlarmManager.Global.AddAlarm(hoursTillReturn, TimeUnit.Hours, ReturnFromPassport, "ReturnFromPassport", AlarmType.AlwaysPersisted, this);
			mReturnTime = SimClock.CurrentTime();
			mReturnTime = SimClock.Add(mReturnTime, TimeUnit.Hours, hoursTillReturn);
		}

		public void DestroyReturnAlarm()
		{
			IsAwayForPassport = false;
			if (mReturnSimAlarm != AlarmHandle.kInvalidHandle)
			{
				AlarmManager.Global.RemoveAlarm(mReturnSimAlarm);
				mReturnSimAlarm = AlarmHandle.kInvalidHandle;
			}
			mReturnTime = default(DateAndTime);
		}

		public DateAndTime GetReturnTimeFromPassport()
		{
			return mReturnTime;
		}

		public void ReturnFromPassport()
		{
			DestroyReturnAlarm();
			Lot farthestLot = LotManager.GetFarthestLot(LotHome);
			Sim sim = InstantiateOffScreen(farthestLot);
			Sims3.Gameplay.Passport.Passport.SimCleanup_OnReturnToWorld(sim);
			sim.SwitchToOutfitWithoutSpin(OutfitCategories.Everyday);
			sim.ShowTNSIfSelectable(Localization.LocalizeString(sim.IsFemale, "Ui/Caption/SocialFeatures:SimReturnsWithoutRewardTNS"), StyledNotification.NotificationStyle.kSystemMessage);
			RewardsManager.GivePassportRewards(PassportChallenges.Instance.GetMinorRewardsForChallenge((uint)mCurrentPassportChallengeID), CreatedSim, Origin.FromPassport, false);
			(Sims3.UI.Responder.Instance.HudModel as HudModel).OnSimCurrentWorldChanged(false, this);
			Sim.MakeSimGoHome(sim, false, new InteractionPriority(InteractionPriorityLevel.High), Sim.WalkStyle.AutoSelect, Sims3.Gameplay.Passport.Passport.RemoveCommon_StartedGoHomeCallback, Sims3.Gameplay.Passport.Passport.RemoveCommon_CompletedGoHomeCallback, Sims3.Gameplay.Passport.Passport.RemoveCommon_FailedGoHomeCallback);
		}

		public static float GetAlienDNAPercentage(SimDescription simA, SimDescription simB, bool applyJitter)
		{
			float num = ((simA != null) ? simA.mAlienDNAPercentage : 0f);
			float num2 = ((simB != null) ? simB.mAlienDNAPercentage : 0f);
			float num3 = (num + num2) / 2f;
			if (applyJitter)
			{
				num3 += RandomUtil.GetFloat(0f - kAlienDNAJitterPercent, kAlienDNAJitterPercent);
			}
			return MathUtils.Clamp(num3, 0f, 1f);
		}

		public void SetAlienDNAPercentage(float percentage)
		{
			MathUtils.Clamp(percentage, 0f, 1f);
			mAlienDNAPercentage = percentage;
		}

		public bool IsImmuneToAllergiesAndSickness()
		{
			if (TraitManager.HasElement(TraitNames.Simmunity) || (OccultManager != null && OccultManager.HasAnyOccultType()) || IsGhost)
			{
				return true;
			}
			return false;
		}

		public IOwnableVehicle GetPreferredVehicle()
		{
			return GameObject.GetObject(mPreferredVehicleGuid) as IOwnableVehicle;
		}

		public void SetPreferredVehicle(IOwnableVehicle vehicle)
		{
			if (vehicle == null)
			{
				mPreferredVehicleGuid = ObjectGuid.InvalidObjectGuid;
			}
			else
			{
				mPreferredVehicleGuid = vehicle.ObjectId;
			}
		}

		public IOwnableVehicle GetPreferredBoat()
		{
			return GameObject.GetObject(mPreferredBoatGuid) as IOwnableVehicle;
		}

		public void SetPreferredBoat(IOwnableVehicle vehicle)
		{
			if (vehicle == null)
			{
				mPreferredBoatGuid = ObjectGuid.InvalidObjectGuid;
			}
			else
			{
				mPreferredBoatGuid = vehicle.ObjectId;
			}
		}

		public void IncrementPassportStamps()
		{
			mPassportStampsAchieved++;
		}

		public MiniSimDescription GetMiniSimForProtection()
		{
			if (!MiniSimDescription.IsIdUsed(SimDescriptionId))
			{
				MiniSimDescription.AddMiniSimLite(this);
			}
			MiniSimDescription miniSimDescription = MiniSimDescription.Find(SimDescriptionId);
			if (Protected && miniSimDescription != null)
			{
				miniSimDescription.AddProtection(MiniSimDescription.ProtectionFlag.PartialFromPlayer);
				Protected = false;
			}
			return miniSimDescription;
		}

		public float GetAgingBoostFromGourmetFood(float proposedBoost)
		{
			if (mAgingDaysGainedFromGourmetFood == kMaxAgingDaysGainedFromGourmetFood)
			{
				return 0f;
			}
			float num = mAgingDaysGainedFromGourmetFood + proposedBoost;
			if (num <= kMaxAgingDaysGainedFromGourmetFood)
			{
				mAgingDaysGainedFromGourmetFood = num;
				return proposedBoost;
			}
			num = kMaxAgingDaysGainedFromGourmetFood - mAgingDaysGainedFromGourmetFood;
			mAgingDaysGainedFromGourmetFood = kMaxAgingDaysGainedFromGourmetFood;
			return num;
		}

		public bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
		{
			writer.WriteUint64(1752637606u, SimDescriptionId);
			writer.WriteUint32(1758328370u, (uint)mSimFlags);
			writer.WriteFloat(3391843422u, AgingYearsSinceLastAgeTransition);
			writer.WriteInt32(183048852u, UserDaysInCurrentAge);
			writer.WriteInt32(2625491639u, resKeyTable.AddKey(mSkinToneKey));
			writer.WriteFloat(3647343526u, mSkinToneIndex);
			writer.WriteFloat(2843729478u, mSecondaryNormalMapWeights[0]);
			writer.WriteFloat(3384101496u, mSecondaryNormalMapWeights[1]);
			writer.WriteInt32(4180891374u, resKeyTable.AddKey(mDefaultOutfitKey));
			writer.WriteUint32(1343616996u, new uint[3]
			{
				HairColors[0].Genetic.ARGB,
				HairColors[0].Dye.ARGB,
				HairColors[0].UseDye ? 1u : 0u
			});
			writer.WriteUint32(4135393849u, new uint[3]
			{
				HairColors[1].Genetic.ARGB,
				HairColors[1].Dye.ARGB,
				HairColors[1].UseDye ? 1u : 0u
			});
			writer.WriteUint32(2471843458u, new uint[3]
			{
				HairColors[2].Genetic.ARGB,
				HairColors[2].Dye.ARGB,
				HairColors[2].UseDye ? 1u : 0u
			});
			writer.WriteUint32(1055971375u, new uint[3]
			{
				HairColors[3].Genetic.ARGB,
				HairColors[3].Dye.ARGB,
				HairColors[3].UseDye ? 1u : 0u
			});
			writer.WriteUint32(1836098543u, new uint[3]
			{
				EyebrowColor.Genetic.ARGB,
				EyebrowColor.Dye.ARGB,
				EyebrowColor.UseDye ? 1u : 0u
			});
			writer.WriteUint32(1836098544u, new uint[3]
			{
				BodyHairColor.Genetic.ARGB,
				BodyHairColor.Dye.ARGB,
				BodyHairColor.UseDye ? 1u : 0u
			});
			writer.WriteUint32(4209090540u, new uint[3]
			{
				FacialHairColors[0].Genetic.ARGB,
				FacialHairColors[0].Dye.ARGB,
				FacialHairColors[0].UseDye ? 1u : 0u
			});
			writer.WriteUint32(2711019873u, new uint[3]
			{
				FacialHairColors[1].Genetic.ARGB,
				FacialHairColors[1].Dye.ARGB,
				FacialHairColors[1].UseDye ? 1u : 0u
			});
			writer.WriteUint32(4258326570u, new uint[3]
			{
				FacialHairColors[2].Genetic.ARGB,
				FacialHairColors[2].Dye.ARGB,
				FacialHairColors[2].UseDye ? 1u : 0u
			});
			writer.WriteUint32(3921444919u, new uint[3]
			{
				FacialHairColors[3].Genetic.ARGB,
				FacialHairColors[3].Dye.ARGB,
				FacialHairColors[3].UseDye ? 1u : 0u
			});
			writer.WriteUint32(125685374u, BeardUsesHairColor ? 1u : 0u);
			writer.WriteUint32(3390394279u, EyebrowsUseHairColor ? 1u : 0u);
			writer.WriteUint32(3390394280u, BodyHairUsesHairColor ? 1u : 0u);
			writer.WriteUint32(992007321u, PropagateHairStyle ? 1u : 0u);
			if (mHousehold != null)
			{
				writer.WriteUint64(2221750924u, mHousehold.HouseholdId);
			}
			string firstName = mFirstName;
			string lastName = mLastName;
			string bio = mBio;
			if (!DownloadContent.IsDevBuild())
			{
				firstName = FirstName;
				lastName = LastName;
				bio = Bio;
			}
			writer.WriteString(3947983776u, firstName);
			writer.WriteString(1883753236u, lastName);
			writer.WriteUint32(1723164892u, (uint)mDeathStyle);
			writer.WriteBool(2257506273u, IsNeverSelectable);
			writer.WriteBool(797789854u, AgingEnabled);
			writer.WriteFloat(167162779u, mLifetimeHappiness);
			writer.WriteFloat(3632991774u, mSpendableHappiness);
			writer.WriteUint32(376622899u, (uint)mFavouriteMusicType);
			writer.WriteUint32(904967806u, (uint)mFavouriteFoodType);
			writer.WriteUint32(2418364207u, mFavouriteColor.ARGB);
			writer.WriteString(647611013u, bio);
			writer.WriteUint32(176483828u, (uint)mZodiacSign);
			writer.WriteUint32(183048650u, (uint)AlmaMater);
			writer.WriteString(183661639u, mAlmaMaterName);
			writer.WriteUint32(183048646u, (uint)GraduationType);
			writer.WriteUint32(3732926166u, (uint)ServiceHistory);
			writer.WriteBool(808457844u, Marryable);
			writer.WriteBool(2446075705u, CanBeKilledOnJob);
			writer.WriteBool(130688069u, IsGhost);
			writer.WriteBool(103218814u, Contactable);
			writer.WriteBool(452878294u, IsPregnant);
			writer.WriteBool(1660858165u, IsVisuallyPregnant);
			writer.WriteFloat(233156252u, AlienDNAPercentage);
			IPropertyStreamWriter writer2 = writer.CreateChild(2805376650u);
			mInitialShape.ExportContent(resKeyTable, objIdTable, writer2);
			writer.CommitChild();
			writer2 = null;
			writer2 = writer.CreateChild(2533203143u);
			mCurrentShape.ExportContent(resKeyTable, objIdTable, writer2);
			writer.CommitChild();
			writer2 = null;
			writer.WriteFloat(298511592u, mFitnessShapeDelta);
			writer.WriteFloat(4088477862u, mWeightShapeDelta);
			writer.WriteFloat(1817337409u, mShapeDeltaMultiplier);
			writer.WriteUint32(2011243416u, (uint)mVoiceVariation);
			writer.WriteFloat(1170154690u, mVoicePitchModifier);
			writer.WriteInt32(4008810486u, resKeyTable.AddKey(mGeneticHairstyleKey));
			for (uint num = 0u; num < 8; num++)
			{
				writer.WriteInt32(193344880 + num, resKeyTable.AddKey(mGeneticBodyhairStyleKeys[num]));
			}
			writer.WriteInt32(2384582960u, (int)mHomeWorld);
			writer2 = writer.CreateChild(1481885306u);
			mOutfits.ExportContent(resKeyTable, objIdTable, writer2);
			writer.CommitChild();
			writer2 = null;
			writer2 = writer.CreateChild(3152150573u);
			ExportSpecialOutfitIndicies(writer);
			writer.CommitChild();
			writer2 = null;
			List<ulong> list = new List<ulong>();
			foreach (Trait item in TraitManager.List)
			{
				list.Add((ulong)item.Guid);
			}
			if (list.Count > 0)
			{
				writer.WriteUint32(1533688765u, (uint)list.Count);
				writer.WriteUint64(1769582843u, list.ToArray());
			}
			ExportContentChild(resKeyTable, objIdTable, writer, 155067715u, TraitManager);
			ExportContentChild(resKeyTable, objIdTable, writer, 2057337028u, mGenealogy);
			writer.WriteUint32(2216711505u, LifetimeWish);
			writer.WriteBool(2264331350u, HasCompletedLifetimeWish);
			if (mSupernaturalData != null)
			{
				writer.WriteUint32(226598758u, (uint)mSupernaturalData.OccultType);
				mSupernaturalData.ExportContent(resKeyTable, objIdTable, writer);
			}
			ExportContentChild(resKeyTable, objIdTable, writer, 2368840039u, SkillManager);
			ExportContentChild(resKeyTable, objIdTable, writer, 3850691202u, CareerManager);
			ExportContentChild(resKeyTable, objIdTable, writer, 243549899u, VisaManager);
			ExportContentChild(resKeyTable, objIdTable, writer, 243549900u, CelebrityManager);
			ExportContentChild(resKeyTable, objIdTable, writer, 1916741826u, LifeEventManager);
			ExportContentChild(resKeyTable, objIdTable, writer, 146573769u, OccultManager);
			if (HealthManager != null)
			{
				ExportContentChild(resKeyTable, objIdTable, writer, 222542822u, HealthManager);
			}
			if (mReputation != null)
			{
				ExportContentChild(resKeyTable, objIdTable, writer, 146573776u, mReputation);
			}
			if (MidlifeCrisisManager != null)
			{
				ExportContentChild(resKeyTable, objIdTable, writer, 181659961u, MidlifeCrisisManager);
			}
			if (PetManager != null)
			{
				ExportContentChild(resKeyTable, objIdTable, writer, 4095203657u, PetManager);
			}
			writer.WriteInt32(2081779727u, ReadBookDataList.Count);
			uint num2 = 0u;
			foreach (KeyValuePair<string, ReadBookData> readBookData in ReadBookDataList)
			{
				writer.WriteString(1155630664 + num2, readBookData.Key);
				ExportContentChild(resKeyTable, objIdTable, writer, 2421688682u + num2, readBookData.Value);
				num2++;
			}
			if (IsPregnant)
			{
				ExportContentChild(resKeyTable, objIdTable, writer, 1064352938u, Pregnancy);
			}
			if (OpportunityHistory != null)
			{
				ExportContentChild(resKeyTable, objIdTable, writer, 3825310104u, OpportunityHistory);
			}
			writer.WriteBool(148913893u, NeedsOpportunityImport);
			if (CreatedSim != null && CreatedSim.DreamsAndPromisesManager != null)
			{
				DnPExportData = new DnPExportData(this);
				ExportContentChild(resKeyTable, objIdTable, writer, 3039377755u, DnPExportData);
			}
			else
			{
				DnPExportData = null;
			}
			if (RelicStats != null)
			{
				ExportContentChild(resKeyTable, objIdTable, writer, 142971188u, RelicStats);
			}
			if (TombStats != null)
			{
				ExportContentChild(resKeyTable, objIdTable, writer, 4233889236u, TombStats);
			}
			if (TravelBuffs != null)
			{
				int count = TravelBuffs.Count;
				IPropertyStreamWriter propertyStreamWriter = writer.CreateChild(143219793u);
				propertyStreamWriter.WriteInt32(0u, count);
				uint num3 = 1u;
				foreach (BuffInstance travelBuff in TravelBuffs)
				{
					ExportContentChild(resKeyTable, objIdTable, propertyStreamWriter, num3++, travelBuff);
				}
				writer.CommitChild();
			}
			if (mPreferredVehicleGuid != ObjectGuid.InvalidObjectGuid)
			{
				int value = objIdTable.AddId(mPreferredVehicleGuid);
				writer.WriteInt32(3836047044u, value);
			}
			if (Singing != null)
			{
				ExportContentChild(resKeyTable, objIdTable, writer, 145650758u, Singing);
			}
			if (GameStates.IsTravelling)
			{
				writer.WriteInt32(350667110u, CharismaStats.KnownSims);
				writer.WriteInt32(2680064337u, CharismaStats.FriendSims);
				writer.WriteInt32(2649604395u, CharismaStats.BestFriendSims);
				writer.WriteInt32(1611073300u, CharismaStats.JokesSuccesfullyTold);
				writer.WriteInt32(426808711u, CharismaStats.TraitsLearned);
				writer.WriteBool(150904202u, HadFirstKiss);
				writer.WriteBool(150904210u, HadFirstRomance);
				writer.WriteBool(150904214u, HadFirstWooHoo);
				writer.WriteBool(150904215u, HadBachelorParty);
			}
			writer.WriteByte(3475610776u, (byte)KnownSnowmanTypes);
			ExportSurgeryBlends(writer);
			if (CareerManager.DegreeManager != null)
			{
				ExportContentChild(resKeyTable, objIdTable, writer, 240491398u, CareerManager.DegreeManager);
			}
			if (mTraitChipManager != null)
			{
				ExportContentChild(resKeyTable, objIdTable, writer, 2471919987u, mTraitChipManager);
			}
			return true;
		}

		private static void ExportContentChild(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer, uint key, IExportableContent content)
		{
			IPropertyStreamWriter writer2 = writer.CreateChild(key);
			content.ExportContent(resKeyTable, objIdTable, writer2);
			writer.CommitChild();
		}

		public bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
		{
			reader.ReadUint64(1752637606u, out mSimDescriptionId, 0uL);
			if (Household.sRemapSimDescriptionIdsOnImport)
			{
				ulong num = mSimDescriptionId;
				ulong num2 = MakeUniqueId();
				if (num2 != num)
				{
					Household.AddOldIdToDescription(num, this);
				}
			}
			uint value;
			reader.ReadUint32(1758328370u, out value, 0u);
			mSimFlags = (CASAgeGenderFlags)value;
			reader.ReadFloat(3391843422u, out AgingYearsSinceLastAgeTransition, AgingManager.GetStaggeredSimAge(Species, Age));
			reader.ReadInt32(183048852u, out UserDaysInCurrentAge, int.MaxValue);
			int value2;
			if (reader.ReadInt32(2625491639u, out value2, -1))
			{
				mSkinToneKey = resKeyTable[value2];
			}
			reader.ReadFloat(3647343526u, out mSkinToneIndex, 0f);
			reader.ReadFloat(2843729478u, out mSecondaryNormalMapWeights[0], 0f);
			reader.ReadFloat(3384101496u, out mSecondaryNormalMapWeights[1], 0f);
			uint[] values;
			if (reader.ReadUint32(1343616996u, out values))
			{
				mHairColors[0].Genetic.ARGB = values[0];
				mHairColors[0].Dye.ARGB = values[1];
				mHairColors[0].UseDye = values[2] == 1;
			}
			if (reader.ReadUint32(4135393849u, out values))
			{
				mHairColors[1].Genetic.ARGB = values[0];
				mHairColors[1].Dye.ARGB = values[1];
				mHairColors[1].UseDye = values[2] == 1;
			}
			if (reader.ReadUint32(2471843458u, out values))
			{
				mHairColors[2].Genetic.ARGB = values[0];
				mHairColors[2].Dye.ARGB = values[1];
				mHairColors[2].UseDye = values[2] == 1;
			}
			if (reader.ReadUint32(1055971375u, out values))
			{
				mHairColors[3].Genetic.ARGB = values[0];
				mHairColors[3].Dye.ARGB = values[1];
				mHairColors[3].UseDye = values[2] == 1;
			}
			if (reader.ReadUint32(1836098543u, out values))
			{
				mEyebrowColor.Genetic.ARGB = values[0];
				mEyebrowColor.Dye.ARGB = values[1];
				mEyebrowColor.UseDye = values[2] == 1;
			}
			if (reader.ReadUint32(1836098544u, out values))
			{
				mBodyHairColor.Genetic.ARGB = values[0];
				mBodyHairColor.Dye.ARGB = values[1];
				mBodyHairColor.UseDye = values[2] == 1;
			}
			if (reader.ReadUint32(760180186u, out values))
			{
				mFacialHairColors[0].Genetic.ARGB = values[0];
				mFacialHairColors[0].Dye.ARGB = values[1];
				mFacialHairColors[0].UseDye = values[2] == 1;
				mFacialHairColors[3] = (mFacialHairColors[2] = (mFacialHairColors[1] = mFacialHairColors[0]));
			}
			else
			{
				if (reader.ReadUint32(4209090540u, out values))
				{
					mFacialHairColors[0].Genetic.ARGB = values[0];
					mFacialHairColors[0].Dye.ARGB = values[1];
					mFacialHairColors[0].UseDye = values[2] == 1;
				}
				if (reader.ReadUint32(2711019873u, out values))
				{
					mFacialHairColors[1].Genetic.ARGB = values[0];
					mFacialHairColors[1].Dye.ARGB = values[1];
					mFacialHairColors[1].UseDye = values[2] == 1;
				}
				if (reader.ReadUint32(4258326570u, out values))
				{
					mFacialHairColors[2].Genetic.ARGB = values[0];
					mFacialHairColors[2].Dye.ARGB = values[1];
					mFacialHairColors[2].UseDye = values[2] == 1;
				}
				if (reader.ReadUint32(3921444919u, out values))
				{
					mFacialHairColors[3].Genetic.ARGB = values[0];
					mFacialHairColors[3].Dye.ARGB = values[1];
					mFacialHairColors[3].UseDye = values[2] == 1;
				}
			}
			if (reader.ReadInt32(4180891374u, out value2, -1))
			{
				mDefaultOutfitKey = resKeyTable[value2];
			}
			reader.ReadString(3947983776u, out mFirstName, "");
			reader.ReadString(1883753236u, out mLastName, "");
			reader.ReadUint32(125685374u, out value, 0u);
			BeardUsesHairColor = value == 1;
			reader.ReadUint32(3390394279u, out value, 0u);
			EyebrowsUseHairColor = value == 1;
			reader.ReadUint32(3390394280u, out value, 0u);
			BodyHairUsesHairColor = value == 1;
			reader.ReadUint32(992007321u, out value, 1u);
			PropagateHairStyle = value == 1;
			reader.ReadUint32(1723164892u, out value, 0u);
			mDeathStyle = (DeathType)value;
			bool value3;
			reader.ReadBool(2257506273u, out value3, false);
			IsNeverSelectable = value3;
			bool value4;
			reader.ReadBool(130688069u, out value4, false);
			IsGhost = value4;
			reader.ReadFloat(167162779u, out mLifetimeHappiness, 0f);
			reader.ReadFloat(3632991774u, out mSpendableHappiness, 0f);
			bool value5;
			reader.ReadBool(797789854u, out value5, true);
			AgingEnabled = value5;
			reader.ReadUint32(176483828u, out value, 12u);
			mZodiacSign = (Zodiac)value;
			reader.ReadUint32(183048650u, out value, 0u);
			AlmaMater = (AlmaMater)value;
			reader.ReadString(183661639u, out mAlmaMaterName, "");
			reader.ReadUint32(183048646u, out value, 0u);
			GraduationType = (GraduationType)value;
			reader.ReadUint32(376622899u, out value, 0u);
			mFavouriteMusicType = (FavoriteMusicType)value;
			reader.ReadUint32(904967806u, out value, 0u);
			mFavouriteFoodType = (FavoriteFoodType)value;
			reader.ReadUint32(2418364207u, out value, 0u);
			mFavouriteColor = new Color(value);
			reader.ReadString(647611013u, out mBio, "");
			reader.ReadUint32(3732926166u, out value, 0u);
			ServiceHistory = (ServiceType)value;
			reader.ReadInt32(2384582960u, out value2, 0);
			mHomeWorld = (WorldName)value2;
			reader.ReadFloat(233156252u, out mAlienDNAPercentage, 0f);
			IPropertyStreamReader child = reader.GetChild(2805376650u);
			if (child != null)
			{
				mInitialShape.ImportContent(resKeyTable, objIdTable, child);
			}
			child = reader.GetChild(2533203143u);
			if (child != null)
			{
				mCurrentShape.ImportContent(resKeyTable, objIdTable, child);
			}
			reader.ReadUint32(2011243416u, out value, 0u);
			mVoiceVariation = (Sims3.SimIFace.CAS.VoiceVariationType)value;
			reader.ReadFloat(1170154690u, out mVoicePitchModifier, 0.5f);
			if (reader.ReadInt32(4008810486u, out value2, -1))
			{
				mGeneticHairstyleKey = resKeyTable[value2];
			}
			for (uint num3 = 0u; num3 < 8; num3++)
			{
				if (reader.ReadInt32(193344880 + num3, out value2, -1))
				{
					mGeneticBodyhairStyleKeys[num3] = resKeyTable[value2];
				}
			}
			child = reader.GetChild(1481885306u);
			if (child != null)
			{
				mOutfits.ImportContent(resKeyTable, objIdTable, child);
			}
			child = reader.GetChild(3152150573u);
			if (child != null)
			{
				ImportSpecialOutfitIndicies(reader);
			}
			uint value6;
			reader.ReadUint32(1533688765u, out value6, 0u);
			ulong[] values2;
			reader.ReadUint64(1769582843u, out values2);
			ImportContentChild(resKeyTable, objIdTable, reader, 155067715u, TraitManager);
			ulong[] array = values2;
			foreach (ulong num4 in array)
			{
				TraitNames traitNames = (TraitNames)num4;
				if (TraitManager.GetTraitFromDictionary(traitNames) != null)
				{
					if (TraitManager.GetTraitFromDictionary(traitNames).IsHidden)
					{
						TraitManager.AddHiddenElement(traitNames);
					}
					else
					{
						TraitManager.AddElement(traitNames);
					}
				}
			}
			MiniSimDescription miniSimDescription = MiniSimDescription.Find(SimDescriptionId);
			if (GameStates.IsTravelling && miniSimDescription != null)
			{
				CASGenealogy = miniSimDescription.Genealogy;
			}
			else
			{
				mGenealogy = new Genealogy(this);
				ImportContentChild(resKeyTable, objIdTable, reader, 2057337028u, mGenealogy);
			}
			reader.ReadUint32(2216711505u, out LifetimeWish, 0u);
			bool value7;
			reader.ReadBool(2264331350u, out value7, false);
			HasCompletedLifetimeWish = value7;
			if (GameStates.IsTravelling)
			{
				int value8;
				reader.ReadInt32(350667110u, out value8, 0);
				CharismaStats.KnownSims = value8;
				reader.ReadInt32(2680064337u, out value8, 0);
				CharismaStats.FriendSims = value8;
				reader.ReadInt32(2649604395u, out value8, 0);
				CharismaStats.BestFriendSims = value8;
				reader.ReadInt32(1611073300u, out value8, 0);
				CharismaStats.JokesSuccesfullyTold = value8;
				reader.ReadInt32(426808711u, out value8, 0);
				CharismaStats.TraitsLearned = value8;
				bool value9;
				reader.ReadBool(150904202u, out value9, false);
				HadFirstKiss = value9;
				reader.ReadBool(150904210u, out value9, false);
				HadFirstRomance = value9;
				reader.ReadBool(150904214u, out value9, false);
				HadFirstWooHoo = value9;
				reader.ReadBool(150904215u, out value9, false);
				HadBachelorParty = value9;
			}
			uint value10 = 0u;
			reader.ReadUint32(226598758u, out value10, 0u);
			if (value10 != 0 && Enum.IsDefined(typeof(OccultTypes), value10))
			{
				OccultTypes occultType = (OccultTypes)value10;
				mSupernaturalData = CASSupernaturalData.Create(occultType);
				mSupernaturalData.ImportContent(resKeyTable, objIdTable, reader);
				CASGhostData cASGhostData = mSupernaturalData as CASGhostData;
				if (cASGhostData != null)
				{
					mDeathStyle = cASGhostData.DeathStyle;
				}
			}
			else
			{
				mSupernaturalData = null;
			}
			byte value11 = 0;
			reader.ReadByte(3475610776u, out value11, 0);
			KnownSnowmanTypes = (Snowman.SnowmanFlagType)value11;
			child = reader.GetChild(2368840039u);
			if (child != null)
			{
				if (SkillManager == null)
				{
					SkillManager = new SkillManager(this);
				}
				SkillManager.ImportContent(resKeyTable, objIdTable, child);
			}
			child = reader.GetChild(243549899u);
			if (child != null)
			{
				if (VisaManager == null)
				{
					VisaManager = new VisaManager(this);
				}
				VisaManager.ImportContent(resKeyTable, objIdTable, child);
			}
			child = reader.GetChild(243549900u);
			if (child != null)
			{
				if (CelebrityManager == null)
				{
					CelebrityManager = new CelebrityManager(SimDescriptionId);
				}
				CelebrityManager.ImportContent(resKeyTable, objIdTable, child);
			}
			child = reader.GetChild(1916741826u);
			if (child != null)
			{
				if (LifeEventManager == null)
				{
					LifeEventManager = new LifeEventManager(this);
				}
				LifeEventManager.ImportContent(resKeyTable, objIdTable, child);
			}
			child = reader.GetChild(146573769u);
			if (child != null)
			{
				if (OccultManager == null)
				{
					OccultManager = new OccultManager(this);
				}
				OccultManager.ImportContent(resKeyTable, objIdTable, child);
			}
			child = reader.GetChild(146573776u);
			if (child != null)
			{
				SetReputationStatisticsIfNecessary();
				mReputation.ImportContent(resKeyTable, objIdTable, child);
			}
			child = reader.GetChild(181659961u);
			if (child != null)
			{
				if (MidlifeCrisisManager == null && IsHuman)
				{
					MidlifeCrisisManager = new MidlifeCrisisManager(this, false);
				}
				if (MidlifeCrisisManager != null)
				{
					MidlifeCrisisManager.ImportContent(resKeyTable, objIdTable, child);
				}
			}
			if (IsPet)
			{
				child = reader.GetChild(4095203657u);
				if (child != null)
				{
					if (PetManager == null)
					{
						PetManager = CreatePetManager();
					}
					PetManager.ImportContent(resKeyTable, objIdTable, child);
				}
			}
			child = reader.GetChild(222542822u);
			if (child != null)
			{
				if (HealthManager == null)
				{
					HealthManager = new HealthManager(this, false);
				}
				HealthManager.ImportContent(resKeyTable, objIdTable, child);
			}
			else if (!GameUtils.IsOnVacation() && IsHuman)
			{
				HealthManager = new HealthManager(this, true);
			}
			child = reader.GetChild(2471919987u);
			if (child != null)
			{
				if (mTraitChipManager == null)
				{
					mTraitChipManager = new TraitChipManager(this);
				}
				mTraitChipManager.ImportContent(resKeyTable, objIdTable, child);
			}
			Fixup();
			child = reader.GetChild(3850691202u);
			if (child != null)
			{
				if (CareerManager == null)
				{
					CareerManager = new CareerManager(this);
				}
				CareerManager.ImportContent(resKeyTable, objIdTable, child);
			}
			int value12;
			reader.ReadInt32(2081779727u, out value12, 0);
			if (value12 > 0)
			{
				ReadBookDataList = new Dictionary<string, ReadBookData>(value12);
				for (uint num5 = 0u; num5 < value12; num5++)
				{
					string value13;
					if (reader.ReadString(1155630664 + num5, out value13, string.Empty))
					{
						ReadBookData readBookData = new ReadBookData();
						ImportContentChild(resKeyTable, objIdTable, reader, 2421688682u + num5, readBookData);
						ReadBookDataList[value13] = readBookData;
					}
				}
			}
			child = reader.GetChild(1064352938u);
			if (child != null)
			{
				if (Pregnancy == null)
				{
					if (IsHuman)
					{
						Pregnancy = new Pregnancy();
					}
					else
					{
						Pregnancy = new PetPregnancy();
					}
				}
				Pregnancy.ImportContent(resKeyTable, objIdTable, child);
			}
			child = reader.GetChild(3825310104u);
			if (child != null)
			{
				if (OpportunityHistory == null)
				{
					OpportunityHistory = new OpportunityHistory();
				}
				OpportunityHistory.ImportContent(resKeyTable, objIdTable, child);
			}
			bool value14;
			reader.ReadBool(148913893u, out value14, false);
			NeedsOpportunityImport = value14;
			child = reader.GetChild(3039377755u);
			if (child != null)
			{
				DnPExportData = new DnPExportData();
				DnPExportData.ImportContent(resKeyTable, objIdTable, child);
				if (CreatedSim != null)
				{
					CreatedSim.SetUpDnPManagerFromExport();
				}
			}
			else
			{
				DnPExportData = null;
			}
			child = reader.GetChild(142971188u);
			if (child != null)
			{
				if (RelicStats == null)
				{
					RelicStats = new RelicStatTracking(this);
				}
				RelicStats.ImportContent(resKeyTable, objIdTable, child);
				RelicStats.SetSimDescription(this);
			}
			child = reader.GetChild(4233889236u);
			if (child != null)
			{
				if (TombStats == null)
				{
					TombStats = new TombStatTracking(this);
				}
				TombStats.ImportContent(resKeyTable, objIdTable, child);
				TombStats.SetSimDescription(this);
			}
			child = reader.GetChild(143219793u);
			if (child != null)
			{
				int value15;
				child.ReadInt32(0u, out value15, 0);
				TravelBuffs = new List<BuffInstance>();
				while (value15 > 0)
				{
					IPropertyStreamReader child2 = child.GetChild((uint)value15);
					if (child2 != null)
					{
						BuffInstance buffInstance = BuffInstance.ImportBuffInstance(resKeyTable, objIdTable, child2);
						if (buffInstance != null)
						{
							TravelBuffs.Add(buffInstance);
						}
					}
					value15--;
				}
			}
			int value16;
			if (reader.ReadInt32(3836047044u, out value16, 0))
			{
				mPreferredVehicleGuid = objIdTable[value16];
			}
			Singing = new SingingInfo(this);
			ImportContentChild(resKeyTable, objIdTable, reader, 145650758u, Singing);
			ImportSurgeryBlends(reader);
			child = reader.GetChild(240491398u);
			if (child != null)
			{
				if (CareerManager == null)
				{
					CareerManager = new CareerManager(this);
				}
				if (CareerManager.DegreeManager != null)
				{
					CareerManager.DegreeManager.ImportContent(resKeyTable, objIdTable, child);
				}
			}
			return true;
		}

		private static bool ImportContentChild(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader, uint key, IExportableContent content)
		{
			IPropertyStreamReader child = reader.GetChild(key);
			if (child != null)
			{
				return content.ImportContent(resKeyTable, objIdTable, child);
			}
			return false;
		}

		public bool IsSimDescriptionIdUnique(ulong simDescId)
		{
			if (simDescId == 0)
			{
				return false;
			}
			if (MiniSimDescription.IsIdUsed(simDescId))
			{
				return false;
			}
			foreach (Household sHousehold in Household.sHouseholdList)
			{
				foreach (SimDescription allSimDescription in sHousehold.AllSimDescriptions)
				{
					if (allSimDescription != this && allSimDescription.SimDescriptionId == simDescId)
					{
						return false;
					}
				}
			}
			if (Bin.Singleton != null)
			{
				foreach (HouseholdContents household in Bin.Singleton.Households)
				{
					foreach (SimDescription allSimDescription2 in household.Household.AllSimDescriptions)
					{
						if (allSimDescription2 != this && allSimDescription2.SimDescriptionId == simDescId)
						{
							return false;
						}
					}
				}
			}
			Urnstone[] objects = Queries.GetObjects<Urnstone>();
			foreach (Urnstone urnstone in objects)
			{
				SimDescription deadSimsDescription = urnstone.DeadSimsDescription;
				if (deadSimsDescription != null && deadSimsDescription != this && deadSimsDescription.SimDescriptionId == simDescId)
				{
					return false;
				}
			}
			return true;
		}

		public ulong MakeUniqueId()
		{
			ulong num = mSimDescriptionId;
			while (!IsSimDescriptionIdUnique(num))
			{
				num = DownloadContent.GenerateGUID();
			}
			if (num != mSimDescriptionId)
			{
				mOldSimDescriptionId = mSimDescriptionId;
			}
			mSimDescriptionId = num;
			if (CelebrityManager != null)
			{
				CelebrityManager.ResetOwnerSimDescription(mSimDescriptionId);
			}
			if (PetManager != null)
			{
				PetManager.ResetOwnerSimDescription(mSimDescriptionId);
			}
			if (TraitChipManager != null)
			{
				TraitChipManager.ResetOwnerSimDescription(mSimDescriptionId);
			}
			return num;
		}

		public static bool ValidateSim(ulong simDescId)
		{
			SimDescription simDescription = Find(simDescId);
			if (simDescription != null)
			{
				return simDescription.CreatedSim != null;
			}
			return false;
		}

		public static Sim GetCreatedSim(ulong simDescId)
		{
			SimDescription simDescription = Find(simDescId);
			if (simDescription == null)
			{
				return null;
			}
			return simDescription.CreatedSim;
		}

		public static SimDescription Find(ulong simDescriptionId)
		{
			foreach (Household sHousehold in Household.sHouseholdList)
			{
				if (sHousehold.IsPreviousTravelerHousehold && (!GameStates.IsStartingVacation || !GameStates.TravelerIds.Contains(simDescriptionId)))
				{
					continue;
				}
				foreach (SimDescription allSimDescription in sHousehold.AllSimDescriptions)
				{
					if (allSimDescription.SimDescriptionId == simDescriptionId)
					{
						return allSimDescription;
					}
				}
			}
			Urnstone[] objects = Queries.GetObjects<Urnstone>();
			Urnstone[] array = objects;
			foreach (Urnstone urnstone in array)
			{
				if (urnstone.DeadSimsDescription != null && urnstone.DeadSimsDescription.Household == null && urnstone.DeadSimsDescription.SimDescriptionId == simDescriptionId)
				{
					return urnstone.DeadSimsDescription;
				}
			}
			if (IntroTutorial.SimsRemovedFromHousehold != null)
			{
				foreach (Sim item in IntroTutorial.SimsRemovedFromHousehold)
				{
					if (item.SimDescription.SimDescriptionId == simDescriptionId)
					{
						return item.SimDescription;
					}
				}
			}
			return GameStates.GetEarlyDepatureSim(simDescriptionId);
		}

		public static List<SimDescription> GetSimDescriptionsInWorld()
		{
			List<SimDescription> list = new List<SimDescription>();
			list.AddRange(Household.EverySimDescription());
			list.AddRange(GetHomelessSimDescriptionsFromUrnstones());
			return list;
		}

		public static List<SimDescription> GetHomelessSimDescriptionsFromUrnstones()
		{
			List<SimDescription> list = new List<SimDescription>();
			Urnstone[] objects = Queries.GetObjects<Urnstone>();
			for (int i = 0; i < objects.Length; i++)
			{
				SimDescription deadSimsDescription = objects[i].DeadSimsDescription;
				if (deadSimsDescription != null && deadSimsDescription.Household == null)
				{
					list.Add(deadSimsDescription);
				}
			}
			return list;
		}

		public static bool DoesUrnstoneExistForSimDescriptionId(ulong simDescriptionId)
		{
			Urnstone[] objects = Queries.GetObjects<Urnstone>();
			Urnstone[] array = objects;
			foreach (Urnstone urnstone in array)
			{
				if (urnstone.DeadSimsDescription != null && urnstone.DeadSimsDescription.SimDescriptionId == simDescriptionId)
				{
					return true;
				}
			}
			return false;
		}

		public static IMiniSimDescription GetIMiniSimDescription(ulong simDescriptionId)
		{
			IMiniSimDescription miniSimDescription = Find(simDescriptionId);
			if (miniSimDescription == null)
			{
				miniSimDescription = MiniSimDescription.Find(simDescriptionId);
			}
			return miniSimDescription;
		}

		public static void PurgeDistantGenealogyRelations()
		{
			List<Pair<Genealogy, int>> list = new List<Pair<Genealogy, int>>();
			foreach (Household sHousehold in Household.sHouseholdList)
			{
				if (sHousehold.IsPreviousTravelerHousehold || sHousehold.IsTravelHousehold || sHousehold.IsTouristHousehold)
				{
					continue;
				}
				foreach (SimDescription allSimDescription in sHousehold.AllSimDescriptions)
				{
					list.Add(new Pair<Genealogy, int>(allSimDescription.Genealogy, kPreservedGenealogyLinksForLivingSims));
				}
			}
			Urnstone[] objects = Queries.GetObjects<Urnstone>();
			WorldName currentWorld = GameUtils.GetCurrentWorld();
			Urnstone[] array = objects;
			foreach (Urnstone urnstone in array)
			{
				SimDescription deadSimsDescription = urnstone.DeadSimsDescription;
				if (deadSimsDescription != null && deadSimsDescription.HomeWorld == currentWorld)
				{
					list.Add(new Pair<Genealogy, int>(deadSimsDescription.Genealogy, kPreservedGenealogyLinksForDeadSims));
				}
			}
			Genealogy.PurgeDistantGenealogyRelations(list);
		}

		[Conditional("EA_DEBUG_RELEASE")]
		[Conditional("EA_DEBUG")]
		public static void GenealogyValidation()
		{
			foreach (Household sHousehold in Household.sHouseholdList)
			{
				foreach (SimDescription allSimDescription in sHousehold.AllSimDescriptions)
				{
					Genealogy genealogy = allSimDescription.Genealogy;
					genealogy.ValidateGenealogy();
					genealogy.ValidateParentAndChildrenGenealogy();
				}
			}
			Urnstone[] objects = Queries.GetObjects<Urnstone>();
			Urnstone[] array = objects;
			foreach (Urnstone urnstone in array)
			{
				if (urnstone.DeadSimsDescription != null)
				{
					Genealogy genealogy2 = urnstone.DeadSimsDescription.Genealogy;
					genealogy2.ValidateGenealogy();
					genealogy2.ValidateParentAndChildrenGenealogy();
				}
			}
		}

		public bool ExportMetaTags(IPropertyStreamWriter writer)
		{
			if (writer == null)
			{
				return false;
			}
			writer.WriteString(3663119981u, FullName);
			writer.WriteString(1918277202u, Description);
			writer.WriteString(647611013u, Bio);
			writer.WriteUint32(1847566597u, (uint)Age);
			writer.WriteUint32(1660791083u, (uint)Gender);
			writer.WriteUint32(2450365318u, (uint)Species);
			writer.WriteFloat(418657836u, Fitness);
			writer.WriteFloat(3159137924u, Weight);
			writer.WriteUint32(250038780u, FavoriteColor.ARGB);
			writer.WriteUint32(1174513992u, (uint)FavoriteMusic);
			writer.WriteUint32(2889892247u, (uint)FavoriteFood);
			writer.WriteFloat(1116734725u, SkinToneIndex);
			writer.WriteUint32(2669862181u, (uint)Handedness);
			writer.WriteBool(1102218950u, TraitManager.HasElement(TraitNames.VampireHiddenTrait));
			writer.WriteBool(204658305u, TraitManager.HasElement(TraitNames.UnicornHiddenTrait));
			writer.WriteBool(224092530u, TraitManager.HasElement(TraitNames.FairyHiddenTrait));
			writer.WriteBool(228235858u, TraitManager.HasElement(TraitNames.FrankensteinHiddenTrait));
			writer.WriteBool(210934678u, TraitManager.HasElement(TraitNames.GenieHiddenTrait));
			writer.WriteBool(228235878u, TraitManager.HasElement(TraitNames.ImaginaryFriendHiddenTrait));
			writer.WriteBool(228235834u, TraitManager.HasElement(TraitNames.MummyHiddenTrait));
			writer.WriteBool(224010860u, TraitManager.HasElement(TraitNames.LycanthropyHuman));
			writer.WriteBool(224157507u, TraitManager.HasElement(TraitNames.WitchHiddenTrait));
			writer.WriteBool(228235879u, TraitManager.HasElement(TraitNames.GhostHiddenTrait));
			writer.WriteBool(215184781u, IsAlien);
			writer.WriteBool(3193491187u, TraitManager.HasElement(TraitNames.MermaidHiddenTrait));
			CASRobotData cASRobotData = mSupernaturalData as CASRobotData;
			writer.WriteBool(257511933u, cASRobotData != null);
			if (mOutfits != null && mOutfits.Keys != null)
			{
				IPropertyStreamWriter propertyStreamWriter = writer.CreateChild(2513682409u);
				foreach (OutfitCategories key in mOutfits.Keys)
				{
					ArrayList arrayList = mOutfits[key] as ArrayList;
					if (arrayList == null || arrayList.Count == 0)
					{
						continue;
					}
					uint num = 0u;
					switch (key)
					{
					case OutfitCategories.Athletic:
						num = 3587426212u;
						break;
					case OutfitCategories.Career:
						num = 4124297134u;
						break;
					case OutfitCategories.Everyday:
						num = 2513684341u;
						break;
					case OutfitCategories.Formalwear:
						num = 3587426181u;
						break;
					case OutfitCategories.Naked:
						num = 366200681u;
						break;
					case OutfitCategories.Sleepwear:
						num = 4124297104u;
						break;
					case OutfitCategories.Swimwear:
						num = 4124297114u;
						break;
					case OutfitCategories.Outerwear:
						num = 233079063u;
						break;
					default:
						continue;
					}
					IPropertyStreamWriter propertyStreamWriter2 = propertyStreamWriter.CreateChild(num);
					List<ulong> list = new List<ulong>();
					foreach (SimOutfit item in arrayList)
					{
						list.Add(item.Key.InstanceId);
					}
					propertyStreamWriter2.WriteUint32(903073746u, (uint)list.Count);
					propertyStreamWriter2.WriteUint64(1976814136u, list.ToArray());
					propertyStreamWriter.CommitChild();
				}
				writer.CommitChild();
			}
			List<ulong> list2 = new List<ulong>();
			foreach (Trait item2 in TraitManager.List)
			{
				list2.Add((ulong)item2.Guid);
			}
			if (cASRobotData != null)
			{
				if (!list2.Contains(14920707400977249985uL))
				{
					list2.Add(14920707400977249985uL);
				}
				if (cASRobotData.Form == RobotForms.Hovering && !list2.Contains(1433270943995853280uL))
				{
					list2.Add(1433270943995853280uL);
				}
				if (cASRobotData.Form == RobotForms.Humanoid && !list2.Contains(1433270943995853312uL))
				{
					list2.Add(1433270943995853312uL);
				}
			}
			if (list2.Count > 0)
			{
				writer.WriteUint32(1533688765u, (uint)list2.Count);
				writer.WriteUint64(1769582843u, list2.ToArray());
			}
			return true;
		}

		public void ClearPartner()
		{
			if (Partner != null)
			{
				Partner.Partner = null;
				Partner = null;
			}
		}

		public ISimDescription GetPartner()
		{
			return Partner;
		}

		public void SetPartner(ISimDescription x)
		{
			if (Partner == x)
			{
				return;
			}
			SimDescription simDescription = x as SimDescription;
			if (simDescription != null)
			{
				if (simDescription.IsMale)
				{
					IncreaseGenderPreferenceMale();
				}
				else
				{
					IncreaseGenderPreferenceFemale();
				}
				if (IsMale)
				{
					simDescription.IncreaseGenderPreferenceMale();
				}
				else
				{
					simDescription.IncreaseGenderPreferenceFemale();
				}
			}
			if (Partner != null && Partner != simDescription)
			{
				Partner.ClearPartner();
			}
			if (simDescription.Partner != null && simDescription.Partner != this)
			{
				simDescription.ClearPartner();
			}
			Partner = simDescription;
			simDescription.Partner = this;
			if (simDescription != null)
			{
				Relationship relationship = Relationship.Get(this, simDescription, true);
				relationship.InformationAbout(simDescription).PartnerKnown = true;
				relationship.InformationAbout(this).PartnerKnown = true;
			}
			if (Partner.CreatedSim != null && Partner.TraitManager.HasElement(TraitNames.CommitmentIssues))
			{
				ActiveTopic.AddToSim(Partner.CreatedSim, "Has Made Commitment");
			}
			if (CreatedSim != null && TraitManager.HasElement(TraitNames.CommitmentIssues))
			{
				ActiveTopic.AddToSim(CreatedSim, "Has Made Commitment");
			}
		}

		public bool CanHaveRomanceWith(SimDescription other)
		{
			if (Species != other.Species && (!IsADogSpecies || !other.IsADogSpecies))
			{
				return false;
			}
			if (other.OccultManager.HasOccultType(OccultTypes.TimeTraveler) || OccultManager.HasOccultType(OccultTypes.TimeTraveler))
			{
				return false;
			}
			if (FutureDescendantService.IsAncestorOf(this, other) || FutureDescendantService.IsAncestorOf(other, this))
			{
				return false;
			}
			bool flag = false;
			switch (Age)
			{
			case CASAgeGenderFlags.Teen:
				if (other.Age == CASAgeGenderFlags.Teen)
				{
					flag = true;
				}
				break;
			case CASAgeGenderFlags.YoungAdult:
			case CASAgeGenderFlags.Adult:
			case CASAgeGenderFlags.Elder:
				if (other.YoungAdultOrAbove)
				{
					flag = true;
				}
				break;
			}
			if (flag)
			{
				return !Genealogy.IsSufficientlyRelatedToRuleOutRomance(other.Genealogy);
			}
			return false;
		}

		public bool CanHaveAutonomousRomance(SimDescription other)
		{
			if (Household.IsActive || other.Household.IsActive)
			{
				return false;
			}
			if (!CanHaveRomanceWith(other))
			{
				return false;
			}
			return CheckAutonomousGenderPreference(other);
		}

		public bool CheckAutonomousGenderPreference(SimDescription other)
		{
			if (CanAutonomouslyBeRomanticWithGender(other.Gender) && other.CanAutonomouslyBeRomanticWithGender(Gender))
			{
				return true;
			}
			if ((Gender != other.Gender || AllowSameSexGenderPreferences) && NotOpposedToRomanceWithGender(other.Gender) && other.NotOpposedToRomanceWithGender(Gender))
			{
				return true;
			}
			return false;
		}

		public string GetMyFamilialDescriptionFor(SimDescription other)
		{
			if (GameUtils.IsAnyTravelBasedWorld() && GameStates.TravelerIds != null && GameStates.TravelerIds.Contains(SimDescriptionId))
			{
				MiniSimDescription miniSimDescription = MiniSimDescription.Find(SimDescriptionId);
				if (miniSimDescription != null && miniSimDescription.MiniRelationships != null)
				{
					foreach (MiniRelationship miniRelationship in miniSimDescription.MiniRelationships)
					{
						if (miniRelationship.SimDescriptionId == other.SimDescriptionId)
						{
							return miniRelationship.FamilialString;
						}
					}
				}
			}
			string text = string.Empty;
			if (Genealogy.IsGrandparent(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:Grandparent");
			}
			else if (Genealogy.IsParent(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:Parent");
			}
			else if (Genealogy.IsParentInLaw(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:ParentInLaw");
			}
			else if (Genealogy.IsChild(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:Child");
			}
			else if (Genealogy.IsChildInLaw(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:ChildInLaw");
			}
			else if (Genealogy.IsHalfSibling(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:HalfSibling");
			}
			else if (Genealogy.IsSibling(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:Sibling");
			}
			else if (Genealogy.IsSiblingInLaw(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:SiblingInLaw");
			}
			else if (Genealogy.IsGrandchild(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:Grandchild");
			}
			else if (Genealogy.IsStepParent(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:StepParent");
			}
			else if (Genealogy.IsStepChild(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:StepChild");
			}
			else if (Genealogy.IsStepSibling(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:StepSibling");
			}
			else if (Genealogy.IsCousin(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:Cousin");
			}
			else if (Genealogy.IsFatherSideUncle(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:Uncle");
			}
			else if (Genealogy.IsMotherSideUncle(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:UncleMothersSide");
			}
			else if (Genealogy.IsNephew(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:Nephew");
			}
			else if (Genealogy.IsGreatGrandparent(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:GGP");
			}
			else if (Genealogy.IsGreatGrandchild(other.Genealogy, Genealogy))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:GGC");
			}
			if (FutureDescendantService.IsAncestorOf(other, this))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:Ancestor");
			}
			else if (FutureDescendantService.IsDescendantOf(other, this))
			{
				text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:Descendant");
			}
			Relationship relationship = Relationship.Get(this, other, false);
			if (relationship != null)
			{
				if (relationship.CurrentLTR != LongTermRelationshipTypes.Spouse && relationship.LTR.HasInteractionBit(LongTermRelationship.InteractionBits.AreLitterMates))
				{
					text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:Sibling_Pet");
				}
				if (relationship.LTR.HasInteractionBit(LongTermRelationship.InteractionBits.HumanParentPetRel))
				{
					if (IsHuman)
					{
						if (other.IsADogSpecies)
						{
							text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:Owns_puppy");
						}
						if (other.IsCat)
						{
							text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:Owns_kitten");
						}
					}
					else
					{
						text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:Parent");
					}
				}
			}
			if ((other.IsEP11Bot || IsEP11Bot) && !string.IsNullOrEmpty(text))
			{
				if (Genealogy.IsParent(other.Genealogy, Genealogy) && IsEP11Bot)
				{
					text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:Creator");
				}
				else if (Genealogy.IsChild(other.Genealogy, Genealogy) && other.IsEP11Bot)
				{
					text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:Creation");
				}
				else if (IsEP11Bot && !other.IsEP11Bot)
				{
					text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:FamilyMember");
				}
				else if (other.IsEP11Bot)
				{
					text = Localization.LocalizeString(other.IsFemale, "Gameplay/Socializing:FamilyBot");
				}
			}
			return text;
		}

		public bool IsFireAir(SimDescription test)
		{
			switch (test.Zodiac)
			{
			case Zodiac.Aries:
			case Zodiac.Gemini:
			case Zodiac.Leo:
			case Zodiac.Libra:
			case Zodiac.Sagittarius:
			case Zodiac.Aquarius:
				return true;
			default:
				return false;
			}
		}

		public bool HasCompatibleSign(SimDescription other)
		{
			return IsFireAir(this) == IsFireAir(other);
		}

		public bool CanAutonomouslyBeRomanticWithGender(CASAgeGenderFlags gender)
		{
			if (gender == CASAgeGenderFlags.Male)
			{
				return CanAutonomouslyBeRomanticWithMales;
			}
			return CanAutonomouslyBeRomanticWithFemales;
		}

		public bool NotOpposedToRomanceWithGender(CASAgeGenderFlags gender)
		{
			if (gender == CASAgeGenderFlags.Male)
			{
				return mGenderPreferenceMale >= 0;
			}
			return mGenderPreferenceFemale >= 0;
		}

		public bool GenderPreferenceIsFemale()
		{
			if (mGenderPreferenceFemale == mGenderPreferenceMale)
			{
				return !IsFemale;
			}
			return mGenderPreferenceFemale > mGenderPreferenceMale;
		}

		public void IncreaseGenderPreferenceMale()
		{
			if (IsMale)
			{
				sNumUserDirectedSameSexGenderPreferences++;
			}
			InternalIncreaseGenderPreferenceMale();
		}

		public void IncreaseGenderPreferenceFemale()
		{
			if (IsFemale)
			{
				sNumUserDirectedSameSexGenderPreferences++;
			}
			InternalIncreaseGenderPreferenceFemale();
		}

		internal void SetNeutralGenderPreference()
		{
			mGenderPreferenceMale = 0;
			mGenderPreferenceFemale = 0;
		}

		internal static void ResetUserDirectedCountOfSameSexGenderPreference()
		{
			sNumUserDirectedSameSexGenderPreferences = 0;
		}

		internal void InternalIncreaseGenderPreferenceFemale()
		{
			mGenderPreferenceFemale += 2;
			mGenderPreferenceMale--;
			if (CreatedSim != null)
			{
				EventTracker.SendEvent(EventTypeId.kGenderPreferencesChanged, CreatedSim);
			}
		}

		internal void InternalIncreaseGenderPreferenceMale()
		{
			mGenderPreferenceMale += 2;
			mGenderPreferenceFemale--;
			if (CreatedSim != null)
			{
				EventTracker.SendEvent(EventTypeId.kGenderPreferencesChanged, CreatedSim);
			}
		}

		public void SetFirstKiss(SimDescription otherDesc)
		{
			if (otherDesc != null)
			{
				Relationship relationship = Relationship.Get(this, otherDesc, true);
				if (relationship != null)
				{
					relationship.LTR.AddInteractionBit(LongTermRelationship.InteractionBits.Kissed);
				}
			}
			if (!HadFirstKiss && CreatedSim != null && otherDesc.CreatedSim != null)
			{
				EventTracker.SendEvent(EventTypeId.kHadFirstKiss, CreatedSim, otherDesc.CreatedSim);
			}
			HadFirstKiss = true;
		}

		public void SetFirstRomance(SimDescription otherDesc)
		{
			if (!HadFirstRomance)
			{
				HadFirstRomance = true;
				EventTracker.SendEvent(EventTypeId.kHadFirstRomance, CreatedSim, otherDesc.CreatedSim);
				if (CreatedSim != null)
				{
					CreatedSim.BuffManager.AddElement(BuffNames.FirstRomance, Origin.FromSocialization);
				}
			}
		}

		public void SetFirstWooHoo()
		{
			HadFirstWooHoo = true;
		}

		public void SetHadBachelorParty()
		{
			HadBachelorParty = true;
		}

		public string GetReputationIconName()
		{
			switch (Reputation)
			{
			case Reputation.Faithful:
			case Reputation.EternallyFaithful:
				return "romance_rep_pure";
			case Reputation.ExploringTheirOptions:
			case Reputation.Player:
			case Reputation.DonJuan:
				return "romance_rep_experienced";
			case Reputation.Naughty:
			case Reputation.Manipulator:
			case Reputation.Casanova:
				return "romance_rep_romancer";
			case Reputation.Cheater:
			case Reputation.Dirtbag:
			case Reputation.Slimeball:
				return "romance_rep_cheater";
			default:
				return null;
			}
		}

		public string GetReputationStatistics()
		{
			if (ChildOrBelow)
			{
				return null;
			}
			StringBuilder stringBuilder = new StringBuilder();
			bool isFemale = IsFemale;
			stringBuilder.Append(RomanceVisibilityState.LocalizeReputationKey(isFemale, "Reputation", RomanceVisibilityState.LocalizeReputationKey(isFemale, Reputation.ToString())));
			stringBuilder.AppendLine();
			int num = 0;
			int num2 = 0;
			List<string> list = new List<string>();
			float num3 = 0f;
			IMiniSimDescription longestRomanceMsd = null;
			List<IMiniRelationship> miniRelationships = Relationship.GetMiniRelationships(this);
			foreach (IMiniRelationship item in miniRelationships)
			{
				if (item.AreRomantic())
				{
					num++;
					num2++;
					ulong otherSimDescriptionId = item.GetOtherSimDescriptionId(this);
					IMiniSimDescription miniSimDescription = Find(otherSimDescriptionId);
					if (miniSimDescription != null)
					{
						list.Add(miniSimDescription.FullName);
					}
					else
					{
						miniSimDescription = MiniSimDescription.Find(otherSimDescriptionId);
						if (miniSimDescription != null)
						{
							list.Add(miniSimDescription.FullName);
						}
					}
					long startTime;
					if (item.TryGetActiveRomanceStartTime(out startTime))
					{
						float num4 = SimClock.ElapsedTime(TimeUnit.Days, new DateAndTime(startTime));
						if (num4 > num3)
						{
							num3 = num4;
							longestRomanceMsd = miniSimDescription;
						}
					}
				}
				else if (item.WasRomantic())
				{
					num++;
				}
			}
			stringBuilder.Append(RomanceVisibilityState.LocalizeReputationKey(isFemale, "RomanticRelationshipCount", num, num2));
			stringBuilder.AppendLine();
			stringBuilder.Append(RomanceVisibilityState.LocalizeReputationKey(isFemale, "BetrayedSimsCount", NumberOfRomanticBetrayals));
			stringBuilder.AppendLine();
			stringBuilder.Append(RomanceVisibilityState.LocalizeReputationKey(isFemale, "CheatingRelationshipCount", NumberOfCheatingRelationships));
			stringBuilder.AppendLine();
			SetReputationStatisticsIfNecessary();
			string longestRomanceSimName = GetLongestRomanceSimName(isFemale, num3, longestRomanceMsd);
			stringBuilder.Append(RomanceVisibilityState.LocalizeReputationKey(isFemale, "LongestRomanceSimName", longestRomanceSimName));
			stringBuilder.AppendLine();
			stringBuilder.Append(RomanceVisibilityState.LocalizeReputationKey(isFemale, "LongestRomanceDuration", mReputation.LongestRomanceSimDays));
			stringBuilder.AppendLine();
			return stringBuilder.ToString();
		}

		private string GetLongestRomanceSimName(bool isFemale, float longestRomanceDuration, IMiniSimDescription longestRomanceMsd)
		{
			ulong num = 0uL;
			if (longestRomanceMsd != null)
			{
				num = longestRomanceMsd.SimDescriptionId;
				mReputation.UpdateLongestRomanceStatisticsIfNecessary(num, longestRomanceDuration);
			}
			string text = null;
			ulong longestRomanceSimDescriptionId = mReputation.LongestRomanceSimDescriptionId;
			if (longestRomanceMsd != null && longestRomanceSimDescriptionId == num)
			{
				text = longestRomanceMsd.FullName;
			}
			else
			{
				IMiniSimDescription miniSimDescription = Find(longestRomanceSimDescriptionId);
				if (miniSimDescription == null)
				{
					miniSimDescription = MiniSimDescription.Find(longestRomanceSimDescriptionId);
				}
				if (miniSimDescription != null)
				{
					text = miniSimDescription.FullName;
				}
			}
			if (text == null)
			{
				text = RomanceVisibilityState.LocalizeReputationKey(isFemale, "NoName");
			}
			return text;
		}

		public void ResetReputationStatistics()
		{
			if (mReputation != null)
			{
				mReputation.SetReputation(this, Reputation.None);
				mReputation.SetDefaultValues();
			}
		}

		public void IncrementNumberOfRomanticBetrayals()
		{
			SetReputationStatisticsIfNecessary();
			mReputation.IncrementNumberOfRomanticBetrayals();
		}

		public void IncrementNumberOfCheatingRelationships()
		{
			SetReputationStatisticsIfNecessary();
			mReputation.IncrementNumberOfCheatingRelationships();
		}

		public void SetReputation(Reputation reputation)
		{
			if (reputation != Reputation.None)
			{
				SetReputationStatisticsIfNecessary();
			}
			if (mReputation != null)
			{
				mReputation.SetReputation(this, reputation);
			}
		}

		private void SetReputationStatisticsIfNecessary()
		{
			if (mReputation == null)
			{
				mReputation = new ReputationStatistics();
			}
		}

		public ThumbnailKey GetThumbnailKey(ThumbnailSize size, int thumbIndex)
		{
			ThumbnailKey kInvalidThumbnailKey = ThumbnailKey.kInvalidThumbnailKey;
			if (CreatedSim != null)
			{
				kInvalidThumbnailKey = CreatedSim.GetThumbnailKey();
				kInvalidThumbnailKey.mSize = size;
				if (IsGhost)
				{
					kInvalidThumbnailKey.mIndex = (int)(5 + DeathStyle);
				}
				else
				{
					kInvalidThumbnailKey.mIndex = thumbIndex;
				}
				kInvalidThumbnailKey.mAgeGender = (uint)mSimFlags;
			}
			else
			{
				kInvalidThumbnailKey = GetEverydayThumbnail(size);
			}
			return kInvalidThumbnailKey;
		}

		public ThumbnailKey GetEverydayThumbnail(ThumbnailSize size)
		{
			ThumbnailKey result = ThumbnailKey.kInvalidThumbnailKey;
			SimOutfit simOutfit;
			if (OccultManager != null && OccultManager.HasOccultType(OccultTypes.ImaginaryFriend))
			{
				OccultImaginaryFriend occultImaginaryFriend = OccultManager.GetOccultType(OccultTypes.ImaginaryFriend) as OccultImaginaryFriend;
				simOutfit = ((!occultImaginaryFriend.IsWearingSpecialOutfit) ? GetOutfit(OutfitCategories.Everyday, 0) : GetOutfit(OutfitCategories.Special, occultImaginaryFriend.GetSpecialOutfitIndex()));
			}
			else
			{
				simOutfit = GetOutfit(OutfitCategories.Everyday, 0);
			}
			if (simOutfit != null)
			{
				result = new ThumbnailKey(simOutfit, 0, size, ThumbnailCamera.Default);
				if (IsGhost)
				{
					result.mIndex = (int)(5 + DeathStyle);
				}
				result.mAgeGender = (uint)mSimFlags;
			}
			return result;
		}

		public ThumbnailKey GetDeceasedThumbnailKey(ThumbnailSize size, int thumbIndex)
		{
			ThumbnailKey thumbnailKey = GetThumbnailKey(size, thumbIndex);
			if (thumbnailKey != ThumbnailKey.kInvalidThumbnailKey)
			{
				thumbnailKey.mCamera = ThumbnailCamera.Default;
				thumbnailKey.mTechnique = ThumbnailTechnique.Sepia;
			}
			return thumbnailKey;
		}

		public void MergeTravelInformation(SimDescription importedDescription)
		{
			if (SupernaturalData != null)
			{
				RemoveSupernaturalData();
			}
			CopyCoreFileds(importedDescription);
			if (AgingState != null)
			{
				AgingState.MergeTravelInformation(importedDescription);
			}
			CardioVectorDays = importedDescription.CardioVectorDays;
			DnPExportData = importedDescription.DnPExportData;
			OpportunityHistory = importedDescription.OpportunityHistory;
			NeedsOpportunityImport = importedDescription.NeedsOpportunityImport;
			HasBFF = importedDescription.HasBFF;
			HybridVectorDays = importedDescription.HybridVectorDays;
			SetFlags(FlagField.AgingEnabled, importedDescription.AgingEnabled);
			mbAgingEnabledPushedToAgingManager = importedDescription.mbAgingEnabledPushedToAgingManager;
			HasCompletedLifetimeWish = importedDescription.HasCompletedLifetimeWish;
			Protected = importedDescription.Protected;
			mDeathStyle = importedDescription.mDeathStyle;
			mDefaultOutfitKey = importedDescription.mDefaultOutfitKey;
			mFitnessShapeDelta = importedDescription.mFitnessShapeDelta;
			mGenderPreferenceFemale = importedDescription.mGenderPreferenceFemale;
			mGenderPreferenceMale = importedDescription.mGenderPreferenceMale;
			HadFirstKiss = importedDescription.HadFirstKiss;
			HadFirstRomance = importedDescription.HadFirstRomance;
			HadFirstWooHoo = importedDescription.HadFirstWooHoo;
			HadBachelorParty = importedDescription.HadBachelorParty;
			IsVisuallyPregnant = importedDescription.IsVisuallyPregnant;
			mLifetimeHappiness = importedDescription.mLifetimeHappiness;
			MotivesDontDecay = importedDescription.MotivesDontDecay;
			mShapeDeltaMultiplier = importedDescription.mShapeDeltaMultiplier;
			mSimFlags = importedDescription.mSimFlags;
			mSkinToneIndex = importedDescription.mSkinToneIndex;
			mSecondaryNormalMapWeights = importedDescription.mSecondaryNormalMapWeights;
			mSkinToneKey = importedDescription.mSkinToneKey;
			mSpendableHappiness = importedDescription.mSpendableHappiness;
			mTimePassedSinceBodyShapeUpdate = importedDescription.mTimePassedSinceBodyShapeUpdate;
			mCurrentShape = importedDescription.mCurrentShape;
			mCurrentShape.Owner = this;
			mWeightShapeDelta = importedDescription.mWeightShapeDelta;
			ReadBookDataList = importedDescription.ReadBookDataList;
			RelicStats = importedDescription.RelicStats;
			RelicStats.SetSimDescription(this);
			TombStats = importedDescription.TombStats;
			TombStats.SetSimDescription(this);
			SarcophagusMinutesSleptInBlessed = importedDescription.SarcophagusMinutesSleptInBlessed;
			SarcophagusMinutesSleptInCursed = importedDescription.SarcophagusMinutesSleptInCursed;
			WasAdopted = importedDescription.WasAdopted;
			WasCasCreated = importedDescription.WasCasCreated;
			OccultManager.MergeOccults(importedDescription.OccultManager);
			Singing.MergeSingingInfo(importedDescription.Singing);
			CharismaStats = importedDescription.CharismaStats;
			LifeEventManager = importedDescription.LifeEventManager;
			if (importedDescription.SpoiledGiftHistory != null)
			{
				SpoiledGiftHistory = new List<DateAndTime>(importedDescription.SpoiledGiftHistory.ToArray());
			}
			if (CreatedSim != null)
			{
				if (IsGhost && !importedDescription.IsGhost)
				{
					Urnstone urnstone = Urnstone.FindGhostsGrave(this);
					if (urnstone != null)
					{
						urnstone.GhostToSim(CreatedSim, true, !IsPlayableGhost);
					}
				}
				else if (!IsPlayableGhost && importedDescription.IsPlayableGhost)
				{
					Urnstone.SimToPlayableGhost(CreatedSim);
				}
			}
			IsGhost = importedDescription.IsGhost;
			if (CareerManager.DegreeManager != null && importedDescription.CareerManager.DegreeManager != null)
			{
				CareerManager.DegreeManager.MergeTravelData(importedDescription.CareerManager.DegreeManager);
			}
			TraitManager = new TraitManager(importedDescription.TraitManager);
			TraitManager.SetSimDescription(this);
			VisaManager.MergeVisaData(importedDescription.VisaManager);
			SkillManager.MergeTravelData(importedDescription.SkillManager);
			if (importedDescription.TraitChipManager != null)
			{
				TraitChipManager.MergeTravelData(importedDescription.TraitChipManager);
			}
			if (CelebrityManager == null)
			{
				CelebrityManager = new CelebrityManager(mSimDescriptionId);
			}
			CelebrityManager.MergeTravelData(importedDescription.CelebrityManager);
			LifeEventManager.MergeTravelData(this, importedDescription.LifeEventManager);
			mOutfits = importedDescription.mOutfits;
			mSpecialOutfitIndices = importedDescription.mSpecialOutfitIndices;
			if (CreatedSim != null)
			{
				CreatedSim.SwitchToOutfitWithoutSpin(OutfitCategories.Everyday);
			}
			CASGenealogy = importedDescription.CASGenealogy;
			if (importedDescription.mPreferredVehicleGuid != ObjectGuid.InvalidObjectGuid)
			{
				mPreferredVehicleGuid = importedDescription.mPreferredVehicleGuid;
			}
			if (DnPExportData != null && CreatedSim != null)
			{
				CreatedSim.SetUpDnPManagerFromExport();
			}
			mReputation = importedDescription.mReputation;
			if (PetManager == null)
			{
				PetManager = CreatePetManager();
			}
		}

		public void MergeTravelInformation(MiniSimDescription msd)
		{
			foreach (MiniRelationship miniRelationship in msd.MiniRelationships)
			{
				SimDescription simDescription = Find(miniRelationship.SimDescriptionId);
				if (simDescription == null)
				{
					continue;
				}
				Relationship unsafely = Relationship.GetUnsafely(this, simDescription);
				if (unsafely != null)
				{
					float num = miniRelationship.Value - unsafely.LTR.Liking;
					if (num != 0f)
					{
						unsafely.LTR.UpdateLiking(num);
					}
					if (unsafely.CurrentLTR != miniRelationship.CurrentLTR)
					{
						unsafely.ForceChangeState(miniRelationship.CurrentLTR);
					}
					RomanceVisibilityState.MergeTravelInformationOnTravelBackHome(miniRelationship, unsafely);
				}
			}
			CASGenealogy = msd.CASGenealogy;
			if (AgingState != null)
			{
				AgingState.MergeTravelInformation(msd);
			}
		}

		public void MergePregnancyInformation(SimDescription importedDescription)
		{
			if (Pregnancy == null && importedDescription.Pregnancy != null)
			{
				Pregnancy.StartFromMerge(CreatedSim, importedDescription.Pregnancy);
			}
			if (Pregnancy != null)
			{
				if (importedDescription.Pregnancy != null)
				{
					Pregnancy.MergeData(importedDescription.Pregnancy);
				}
				else
				{
					ClearPregnancyData();
				}
			}
		}

		public bool HasSameHomeLot(IMiniSimDescription desc)
		{
			if (HomeWorld == desc.HomeWorld)
			{
				return LotHomeId == desc.LotHomeId;
			}
			return false;
		}

		public bool IsMemberOfMyHousehold(IMiniSimDescription desc)
		{
			if (HomeWorld == GameUtils.GetCurrentWorld())
			{
				if (IntroTutorial.IsRunning && IntroTutorial.SimsRemovedFromHousehold != null)
				{
					if (this == IntroTutorial.TutorialSim.SimDescription)
					{
						foreach (Sim item in IntroTutorial.SimsRemovedFromHousehold)
						{
							if (item.SimDescription.SimDescriptionId == desc.SimDescriptionId)
							{
								return true;
							}
						}
					}
					else if (desc.SimDescriptionId == IntroTutorial.TutorialSim.SimDescription.SimDescriptionId)
					{
						foreach (Sim item2 in IntroTutorial.SimsRemovedFromHousehold)
						{
							if (item2.SimDescription == this)
							{
								return true;
							}
						}
					}
				}
				if (Household == null)
				{
					return false;
				}
				foreach (SimDescription allSimDescription in Household.AllSimDescriptions)
				{
					if (allSimDescription.SimDescriptionId == desc.SimDescriptionId)
					{
						return true;
					}
				}
			}
			else
			{
				MiniSimDescription miniSimDescription = MiniSimDescription.Find(SimDescriptionId);
				if (miniSimDescription != null)
				{
					return miniSimDescription.IsMemberOfMyHousehold(desc);
				}
			}
			return false;
		}

		public bool HasTrait(TraitNames traitName)
		{
			return TraitManager.HasElement(traitName);
		}

		public bool HasTrait(ulong guid)
		{
			return TraitManager.HasElement(guid);
		}

		public bool HasConflictingTrait(ulong guid)
		{
			Trait conflictingTrait;
			return TraitManager.IsConflictingTrait((TraitNames)guid, out conflictingTrait);
		}

		public int CountVisibleTraits()
		{
			return TraitManager.CountVisibleTraits();
		}

		public MiniSimDescription GetMiniSimDescription()
		{
			return MiniSimDescription.Find(SimDescriptionId);
		}

		public void StartPackUpToMiniSimDescriptionTask()
		{
			if (mPackingDescriptionTask == null)
			{
				mPackingDescriptionTask = new OneShotFunctionTask(PackUpToMiniSimDescription);
				Simulator.AddObject(mPackingDescriptionTask);
			}
		}

		public void PackUpToMiniSimDescription()
		{
			if (CreatedSim != null)
			{
				CreatedSim.Destroy();
				Simulator.Sleep(0u);
			}
			MiniSimDescription miniSimDescription = MiniSimDescription.Find(SimDescriptionId);
			if (miniSimDescription != null)
			{
				MiniSimDescription.PackSim(this);
			}
			else
			{
				MiniSimDescription.AddMiniSim(this);
				Household.RemoveTemporary(this);
				MiniSimDescription.GenerateCrossWorldThumbnail(this, true);
				Dispose(true, true);
			}
			mPackingDescriptionTask = null;
			if (!GameStates.IsTravelling)
			{
				(Sims3.Gameplay.UI.Responder.Instance.HudModel as HudModel).OnSimCurrentWorldChanged(false, this);
			}
			ClearOutfits(true);
		}

		public void BoostGameObjectRelationship(IImplementsGameObjectRelationship gameObject, float ltrDelta)
		{
			if (GameObjectRelationships != null)
			{
				foreach (GameObjectRelationship gameObjectRelationship in GameObjectRelationships)
				{
					if (gameObjectRelationship.GameObjectDescription.GameObject == gameObject)
					{
						gameObjectRelationship.BoostLtr(ltrDelta);
						return;
					}
				}
			}
			else
			{
				GameObjectRelationships = new List<GameObjectRelationship>();
			}
			GameObjectRelationships.Add(gameObject.GetNewRelationship(this));
		}

		public float GetGameObjectLTRLiking(IImplementsGameObjectRelationship gameObject, bool createIfDoesNotExist)
		{
			if (GameObjectRelationships != null)
			{
				foreach (GameObjectRelationship gameObjectRelationship in GameObjectRelationships)
				{
					if (gameObjectRelationship.GameObjectDescription.GameObject == gameObject)
					{
						return gameObjectRelationship.CurrentLTRLiking;
					}
				}
			}
			if (createIfDoesNotExist)
			{
				if (GameObjectRelationships == null)
				{
					GameObjectRelationships = new List<GameObjectRelationship>();
				}
				GameObjectRelationship newRelationship = gameObject.GetNewRelationship(this);
				GameObjectRelationships.Add(newRelationship);
				return newRelationship.CurrentLTRLiking;
			}
			return 0f;
		}

		public void RemoveFacePaint()
		{
			if (!FacePaintingBooth.RemoveTimer(this))
			{
				return;
			}
			OutfitCategoryMap outfits = Outfits;
			OutfitCategories[] listOfCategories = ListOfCategories;
			foreach (OutfitCategories outfitCategories in listOfCategories)
			{
				OutfitCategories outfitCategories2 = outfitCategories;
				if (outfitCategories2 == OutfitCategories.Special || outfitCategories2 == OutfitCategories.Supernatural)
				{
					continue;
				}
				ArrayList arrayList = outfits[outfitCategories] as ArrayList;
				if (arrayList == null)
				{
					break;
				}
				for (int j = 0; j < arrayList.Count; j++)
				{
					SimBuilder simBuilder = new SimBuilder();
					simBuilder.UseCompression = true;
					simBuilder.Age = Age;
					SimOutfit outfit = arrayList[j] as SimOutfit;
					OutfitUtils.SetOutfit(simBuilder, outfit, this, false);
					OutfitUtils.SetAutomaticModifiers(simBuilder);
					simBuilder.RemoveParts(BodyTypes.CostumeMakeup);
					ResourceKey key = simBuilder.CacheOutfit(string.Format("MakeCategoryOutfitForFacePainting_{0}_{1}_{2}", simBuilder.Age, Simulator.TicksElapsed(), outfitCategories));
					SimOutfit outfit2;
					if (OutfitUtils.TryGenerateSimOutfit(key, out outfit2))
					{
						RemoveOutfit(outfitCategories, j, true);
						AddOutfit(outfit2, outfitCategories, j);
					}
					simBuilder.Dispose();
				}
				if (CreatedSim != null)
				{
					CreatedSim.SwitchToOutfitWithoutSpin(CreatedSim.CurrentOutfitCategory);
					HudModel hudModel = (HudModel)Sims3.Gameplay.UI.Responder.Instance.HudModel;
					if (hudModel != null)
					{
						hudModel.OnSimAppearanceChanged(CreatedSim.ObjectId);
					}
				}
			}
		}

		public void ApplyFacePaintToOutfits(CASPart facePaint)
		{
			FacePaintingBooth.RemoveTimer(this);
			OutfitCategoryMap outfits = Outfits;
			OutfitCategories[] listOfCategories = ListOfCategories;
			foreach (OutfitCategories outfitCategories in listOfCategories)
			{
				OutfitCategories outfitCategories2 = outfitCategories;
				if (outfitCategories2 == OutfitCategories.Special || outfitCategories2 == OutfitCategories.Supernatural)
				{
					continue;
				}
				ArrayList arrayList = outfits[outfitCategories] as ArrayList;
				if (arrayList == null)
				{
					break;
				}
				for (int j = 0; j < arrayList.Count; j++)
				{
					SimBuilder simBuilder = new SimBuilder();
					simBuilder.UseCompression = true;
					simBuilder.Age = Age;
					SimOutfit outfit = arrayList[j] as SimOutfit;
					OutfitUtils.SetOutfit(simBuilder, outfit, this);
					OutfitUtils.SetAutomaticModifiers(simBuilder);
					simBuilder.RemoveParts(BodyTypes.CostumeMakeup);
					OutfitUtils.AddPartAndPreset(simBuilder, facePaint, false);
					ResourceKey key = simBuilder.CacheOutfit(string.Format("MakeCategoryOutfitForFacePainting_{0}_{1}_{2}", simBuilder.Age, Simulator.TicksElapsed(), outfitCategories));
					SimOutfit outfit2;
					if (OutfitUtils.TryGenerateSimOutfit(key, out outfit2))
					{
						RemoveOutfit(outfitCategories, j, true);
						AddOutfit(outfit2, outfitCategories, j);
					}
					simBuilder.Dispose();
				}
			}
		}

		public override void Set(SimDescriptionCore sdCore)
		{
			base.Set(sdCore);
			SimDescription simDescription = sdCore as SimDescription;
			if (simDescription != null)
			{
				mSimFlags = simDescription.mSimFlags;
				if (simDescription.SupernaturalData is CASRobotData)
				{
					if (TraitChipManager == null)
					{
						TraitChipManager = new TraitChipManager(this);
					}
				}
				else if (TraitChipManager != null)
				{
					TraitChipManager.Dispose();
					TraitChipManager = null;
				}
			}
			if (PetManager != null)
			{
				PetManager.Dispose();
			}
			PetManager = CreatePetManager();
			CopyPetFields(sdCore);
		}
	}
}
