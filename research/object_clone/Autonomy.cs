using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.ActorSystems.Children;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.ChildAndTeenUpdates;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Opportunities;
using Sims3.Gameplay.PetSystems;
using Sims3.Gameplay.Scuba;
using Sims3.Gameplay.Seasons;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.Enums;
using Sims3.UI.Controller;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.Autonomy;

[Persistable]
public class Autonomy : IAutonomy
{
	private enum YieldResult
	{
		Continue,
		SearchInterrupted,
		ActorDestroyed
	}

	public class VenueCount
	{
		public DateAndTime Time;

		public int NumSims;

		public int NumSimsWithEncouragedTraits;

		public VenueCount(DateAndTime time, int numSims, int numSimsWithEncouragedTraits)
		{
			Time = time;
			NumSims = numSims;
			NumSimsWithEncouragedTraits = numSimsWithEncouragedTraits;
		}
	}

	private class InteractionCheckTable
	{
		private class Node
		{
			public Node Next;

			public InteractionObjectPair Iop;

			public int HashCode;
		}

		private const int kHashTableSize = 109;

		private static Node sNodeCache;

		private static ArrayList sTableCache = new ArrayList();

		private Node[] mTable;

		public static InteractionCheckTable Allocate()
		{
			if (sTableCache.Count == 0)
			{
				return new InteractionCheckTable();
			}
			int index = sTableCache.Count - 1;
			InteractionCheckTable result = (InteractionCheckTable)sTableCache[index];
			sTableCache.RemoveAt(index);
			return result;
		}

		public static void Free(InteractionCheckTable table)
		{
			table.Clear();
			sTableCache.Add(table);
		}

		protected InteractionCheckTable()
		{
			mTable = new Node[109];
		}

		public void Clear()
		{
			for (int i = 0; i < 109; i++)
			{
				Node node = mTable[i];
				mTable[i] = null;
				while (node != null)
				{
					Node next = node.Next;
					node.Next = sNodeCache;
					sNodeCache = node;
					node.Iop = null;
					node = next;
				}
			}
		}

		public bool TryAdd(InteractionObjectPair iop)
		{
			int hashCode = iop.GetHashCode();
			int num = (hashCode & 0x7FFFFFFF) % 109;
			Node node;
			for (node = mTable[num]; node != null; node = node.Next)
			{
				if (node.HashCode == hashCode && node.Iop.Equals(iop))
				{
					return false;
				}
			}
			if (sNodeCache == null)
			{
				sNodeCache = new Node();
			}
			node = sNodeCache;
			sNodeCache = node.Next;
			node.Next = mTable[num];
			node.Iop = iop;
			node.HashCode = hashCode;
			mTable[num] = node;
			return true;
		}
	}

	private const int kObjectsToScorePerTick = 5;

	private const float kObjectsScoreTimePerTick = 1f;

	private const float kSimMinutesBetweenUpdatesForNonActiveSims = 1f;

	private const int kTickFrequencyForRecomputingHighLODSimulation = 60;

	private static AlarmHandle sOnceADayAlarm;

	private static AlarmHandle sOnceAnHourAlarm;

	private static StopWatch sUpdateTimer = StopWatch.Create(StopWatch.TickStyles.Milliseconds);

	public static List<CheckWhat> sAllChecks = new List<CheckWhat>();

	private bool IsRunningAutonomyForInspectionWindow;

	public static bool DisableMoodContributors = false;

	private bool mForceRunLocalAutonomy;

	private bool mForceScoreSoloInteractions;

	public bool IsRunningLocalAutonomy;

	[Persistable(false)]
	private Lot mOldLotHome;

	[Persistable(false)]
	private InteractionObjectPair mMetaInteractionGoHome;

	[Persistable(false)]
	private InteractionObjectPair mMetaInteractionStayHome;

	[Persistable(false)]
	private InteractionObjectPair mMetaInteractionGoOutToYard;

	private string mName;

	private Sim mActor;

	private Motives mMotives;

	private InteractionScorer mInteractionScorer;

	private SituationComponent mSituationComponent;

	private BestScores mBestScores = new BestScores();

	[Persistable(false)]
	private bool mbHighLOD;

	[Persistable(false)]
	private long mLODCheckTick = long.MinValue;

	private int mAutonomyDisabledCount;

	private AutonomySearchType mCurrentSearchType;

	private InteractionFlags mCurrentSearchFlags;

	private bool mAutonomySearchWasInterrupted;

	[Persistable(false)]
	private InteractionCheckTable mHasBeenScored;

	[Persistable(false)]
	public bool InAutonomyManagerQueue;

	private Lot mOverriddenLocalAutonomyLot;

	private bool mPrioritizeDistance;

	public InteractionInstanceParameters? OverrideInteractionParameters;

	private DateAndTime mTimeInteractionQueueBecameEmpty = new DateAndTime(0, 0);

	private List<IMetaObject> mLotsKnownAbout = new List<IMetaObject>();

	private List<ulong> mLotIDsKnownAbout = new List<ulong>();

	public bool AllowedToRunMetaAutonomy = true;

	[Persistable(false)]
	public Dictionary<IMetaObject, bool> PreferredVenues = new Dictionary<IMetaObject, bool>();

	private static List<IMetaObject> sPublicMetaObjects = new List<IMetaObject>();

	private float mLastTime;

	public bool OverrideCurrentInteraction;

	public bool IsOnFire;

	public bool BabyIsComing;

	public bool IsNeat;

	public bool IsGuestAtAParty;

	public bool IsFireOnLot;

	public bool IsActorInTombRoom;

	public bool IsActorScubaDiving;

	private GroupingSituation ActorsGroupSituation;

	public List<ulong> CachedSimHouseholdMembers;

	private bool mUseCachedValues;

	[TunableComment("Range: -100 to 100. The Energy value below which they will want to go to sleep (but at a reduced intensity). From this level to sleepy, the Sim will consider sleeping even if they don't have a sleepy moddlet.")]
	[Tunable]
	public static float kEnergyThresholdBelowWhichTheyWantToSleepWhenSleepyDuringTheirBedTime = -60f;

	[Tunable]
	[TunableComment("Range: desire intensity. The score for going to sleep during bed-time when the Sim has not actually got a debuff on him, but should sleep anyway.")]
	public static float kDesireToGoToSleepWhenSleepy = 400f;

	[TunableComment("Range: 0 - 1. How LTR score is converted into a scoring increase when deciding whether to sit next to people I know (a multiplier of 0.1 means that an LTR score of 100 (the max) would turn into an increase of 10")]
	[Tunable]
	public static float kAutonomyLTRToScoreMultiplier = 0.2f;

	[Tunable]
	[TunableComment("Range: 0 - 1. How much bubbled-up ads compare to real ads. This should be less than 1 to reflect the fact that going somewhere else takes a long time. (It takes an hour plus the time lost getting to where we currently are plus the time to do the interaction (typically one hour). So the total time lost by the interaction is 3 hours rather than 1, so the multiplier should be no higher than 0.33 to reflect this)")]
	public static float kBubbledUpAutonomyMultiplier = 0.1f;

	[TunableComment("Range: Sim hours. The number of hours a Sim has to have been staying at the lot after which bubbled-up scores are maxed")]
	[Tunable]
	public static float kHoursAfterWhichBubbledUpScoreIsMax = 3f;

	[Tunable]
	[TunableComment("Range: 0 - 1. Multiplier to discourage sims from choosing to do homework when outside")]
	private static float kHomeworkScoringMultiplierWhenOutside = 0.01f;

	[Tunable]
	[TunableComment("Positive multiplier to encourage admonished children (a daycare interaction) to do their homework")]
	private static float kHomeworkScoringMultiplierWhenAdmonished = 1.5f;

	[TunableComment("Range: 0 - 1. Multiplier to discourage sims from choosing to talk to sims who are already doing something")]
	[Tunable]
	private static float kChooseSimToSocializeWithMultiplierWhenAlreadyDoingSomething = 0.1f;

	[TunableComment("Max distance in meters for closest lot to consider when running autonomy on the world lot")]
	[Tunable]
	private static float kDistanceThresholdForClosestLot = 20f;

	[Tunable]
	[TunableComment("Time (in Sim hours) after which Sims will exit fun and stress interactions when running meta-autonomy")]
	private static float kTimeoutForFunOrStressInteractions = 3f;

	[Tunable]
	[TunableComment("FunExit is not considered until the interaction has been running for this long (in Sim hours)")]
	private static float kInteractionTimeBeforeConsideringFunExit = 2.4f;

	[Tunable]
	[TunableComment("Float (-100 to 100) Hunger value below which sims will autonomously go home")]
	private static float kHungerThresholdForGoingHome = 5f;

	[TunableComment("Float (-100 to 100) Energy value below which sims will autonomously go home")]
	[Tunable]
	private static float kEnergyThresholdForGoingHome = -5f;

	[Tunable]
	[TunableComment("Float (-100 to 100) Bladder value below which sims will autonomously go home")]
	private static float kBladderThresholdForGoingHome = -60f;

	[TunableComment("Float (-100 to 0) Sim temperature value below which sims will autonomously go home from being too cold")]
	[Tunable]
	private static float kSimTemperatureColdThresholdForGoingHome = -60f;

	[TunableComment("Float (0 to 100) Sim temperature value above which sims will autonomously go home from being too hot")]
	[Tunable]
	private static float kSimTemperatureHotThresholdForGoingHome = 60f;

	[TunableComment("Float (0.5 - 1) representing what proportion of top-scoring interactions will be considered when running FindBestObject")]
	[Tunable]
	private static float kProportionOfTopScore = 0.8f;

	[Tunable]
	[TunableComment("Unit: Sim Minutes. After this period of time, low LOD Sims will exit out of any interaction (during the day)")]
	private static float kMaxTimeForLowLODInteractionDuringTheDay = 420f;

	[TunableComment("Unit: Sim Minutes. After this period of time, low LOD Sims will exit out of any interaction (during the night)")]
	[Tunable]
	private static float kMaxTimeForLowLODInteractionDuringTheNight = 120f;

	[TunableComment("Unit: Sim hours. What counts as the beginning of the day for low LOD sims when considering how long before exiting out")]
	[Tunable]
	private static float kLowLODBeginDayTime = 4f;

	[TunableComment("Unit: Sim hours. What counts as the end of the day for low LOD sims when considering how long before exiting out")]
	[Tunable]
	private static float kLowLODEndDayTime = 22f;

	[Tunable]
	[TunableComment("Range: Float > 0. Description: Autonomy multiplier for romantic socials if sim has Loins Burning Buff.")]
	public static float kLoinsBurningAdvMultiplier = 5f;

	[TunableComment("Range: Float between 0 & 1. Description: Autonomy multiplier for romantic socials if sim has Loins Freezing Buff.")]
	[Tunable]
	public static float kLoinsFreezingAdvMultiplier = 0.2f;

	[Tunable]
	[TunableComment("Positive float.  The small LTR Liking bonus given to Sims with Loins Burning buff if Action data is romantic. Increases chance of accepting romantic socials")]
	public static float kLoinsBurningSocialLikingBonus = 10f;

	[Tunable]
	[TunableComment("Positive int.  The small Mood bonus given to Sims with Loins Burning buff if Action data is romantic. Increases chance of accepting romantic socials")]
	public static int kLoinsBurningSocialMoodBonus = 10;

	[Tunable]
	[TunableComment("Negative float.  The small LTR Liking bonus given to Sims with Loins Freezing buff if Action data is romantic. Decreases chance of accepting romantic socials")]
	public static float kLoinsFreezingSocialLikingBonus = -10f;

	[Tunable]
	[TunableComment("Negatvie int.  The small Mood bonus given to Sims with Loins Freezing buff if Action data is romantic. Decreases chance of accepting romantic socials")]
	public static int kLoinsFreezingSocialMoodBonus = -10;

	[Tunable]
	private static float kInterruptabilityFactor = 0.1f;

	[Tunable]
	private static float kMinInterruptabilityRatio = 2f;

	[Tunable]
	private static bool kShowLocalAutonomyRadius = false;

	[Tunable]
	private static float kMaxDistanceForLocalAutonomy = 15f;

	[TunableComment("Amount of randomness in choosing an interaction to do.  Range: 0 -> 1 (0 means no randomness, 1 means scoring is irrelevant")]
	[Tunable]
	private static float kRandomness = 0.15f;

	[Tunable]
	[TunableComment("Range: Sim minutes. The min number of minutes that the Sim thinks the interaction can take")]
	private static float kMinWalkTime = 0.05f;

	[TunableComment("Frequency (in minutes) of running autonomy if fully on-screen")]
	[Tunable]
	private static float kAutonomyDelayNormal = 5f;

	[Tunable]
	[TunableComment("Frequency (in minutes) of running autonomy after user-cancellation")]
	private static float kAutonomyDelayAfterUserCancellation = 2f;

	[TunableComment("Frequency (in minutes) of running autonomy during socializing (keep this long because the user will be reading the many social options)")]
	[Tunable]
	private static float kAutonomyDelayDuringSocializing = 7f;

	[TunableComment("Frequency (in minutes) of running autonomy while either being ridden (as a horse) or riding a horse (as a sim)")]
	[Tunable]
	private static float kAutonomyDelayWhileMounted = 10f;

	[Tunable]
	[TunableComment("modifier for lowering score of interactions leaving private area/going to public area over private area when going to a lot")]
	private static float kAutonomyPublicAreaPenaltyMultiplier = 0.5f;

	[Tunable]
	[TunableComment("multiplier to prefer seated socials when one of the sims is seated")]
	private static float kPreferSeatedSocialsMultiplier = 1.1f;

	[Tunable]
	[TunableComment("The advertising multiplier for vampires on objects that are outside during daylight hours.")]
	private static float kVampireDaylightOutdoorMultiplier = 0.25f;

	[Tunable]
	[TunableComment("Range: positive floats. Multiplier applied for interactions marked AllowEvenIfNotAllowedInRoomAutonomous if the actor is not allowed in the room of the target")]
	private static float kAllowEvenIfNotAllowedInRoomAutonomousMultiplier = 0.1f;

	[TunableComment("Range: positive floats. Multiplier applied to socials that will result in a Sim dismounting its horse.")]
	[Tunable]
	private static float kSocialThatWillCauseDismountMultiplier = 0f;

	private static Dictionary<string, ScoringFunctionDelegate> sScoringFunctions = new Dictionary<string, ScoringFunctionDelegate>();

	[Tunable]
	[TunableComment("Min time (in Sim hours) to display trait")]
	private static float kMinTimeToDisplayTrait = 0.3f;

	private TraitNames mTraitToDisplay;

	private float mTimeLastUpdatedTraitToDisplay;

	public Sim Actor => mActor;

	public Motives Motives => mMotives;

	public InteractionScorer InteractionScorer => mInteractionScorer;

	public SituationComponent SituationComponent => mSituationComponent;

	public float TimeSinceInteractionQueueBecameEmpty => SimClock.ElapsedTime(TimeUnit.Minutes, mTimeInteractionQueueBecameEmpty);

	public static float MinInterruptabilityRatio => kMinInterruptabilityRatio;

	public static float InterruptabilityFactor => kInterruptabilityFactor;

	public static float MaxDistanceForLocalAutonomy => kMaxDistanceForLocalAutonomy;

	public bool ShouldRunLocalAutonomy
	{
		get
		{
			if (mForceRunLocalAutonomy)
			{
				IsRunningLocalAutonomy = true;
				return true;
			}
			if (!CanRunLocalAutonomy())
			{
				IsRunningLocalAutonomy = false;
				return false;
			}
			IsRunningLocalAutonomy = IsSufficientlyOnScreenForHighLODSimulation;
			return IsRunningLocalAutonomy;
		}
	}

	public bool IsSufficientlyOnScreenForHighLODSimulation
	{
		get
		{
			long num = Simulator.TicksElapsed();
			if (num <= mLODCheckTick + 60)
			{
				return mbHighLOD;
			}
			mLODCheckTick = num;
			Sim activeActor = Sim.ActiveActor;
			if (activeActor != null)
			{
				if (mActor.Household == activeActor.Household)
				{
					SetIsHighAutonomyLOD(highLOD: true);
					return true;
				}
				Lot lotCurrent = mActor.LotCurrent;
				if (lotCurrent != null)
				{
					if (lotCurrent.IsActive)
					{
						SetIsHighAutonomyLOD(highLOD: true);
						return true;
					}
					if (!lotCurrent.IsWorldLot && lotCurrent == activeActor.LotCurrent)
					{
						SetIsHighAutonomyLOD(highLOD: true);
						return true;
					}
					foreach (Situation situation in SituationComponent.Situations)
					{
						if (situation is HostedSituation hostedSituation && hostedSituation.Host.IsSelectable && hostedSituation.Guests.Contains(mActor) && hostedSituation.Started)
						{
							SetIsHighAutonomyLOD(highLOD: true);
							return true;
						}
					}
					DaycareSituation daycareSituationForChild = DaycareSituation.GetDaycareSituationForChild(mActor);
					if (daycareSituationForChild != null)
					{
						SetIsHighAutonomyLOD(highLOD: true);
						return true;
					}
					if (ResortManager.IsResortWorker(mActor))
					{
						SetIsHighAutonomyLOD(highLOD: true);
						return true;
					}
				}
				if ((mActor.RoomId == -1 || mActor.RoomId == 0 || mActor.IsOutside) && World.IsObjectOnScreen(mActor.ObjectId))
				{
					SetIsHighAutonomyLOD(highLOD: true);
					return true;
				}
			}
			SetIsHighAutonomyLOD(highLOD: false);
			return false;
		}
	}

	public bool GetCachedHighLODValue => mbHighLOD;

	public bool IsRunningHighLODSimulation => IsSufficientlyOnScreenForHighLODSimulation;

	public bool AutonomyDisabled => mAutonomyDisabledCount > 0;

	public AutonomySearchType CurrentSearchType => mCurrentSearchType;

	public bool OverriddenPrioritizeDistance => mPrioritizeDistance;

	public static IEnumerable<IMetaObject> PublicMetaObjects => sPublicMetaObjects;

	public static float ChooseSimToSocializeWithMultiplierWhenAlreadyDoingSomething => kChooseSimToSocializeWithMultiplierWhenAlreadyDoingSomething;

	public static float TimeoutForFunOrStressInteractions => kTimeoutForFunOrStressInteractions;

	public static float InteractionTimeBeforeConsideringFunExit => kInteractionTimeBeforeConsideringFunExit;

	public static float HungerThresholdForGoingHome => kHungerThresholdForGoingHome;

	public static float EnergyThresholdForGoingHome => kEnergyThresholdForGoingHome;

	public static float BladderThresholdForGoingHome => kBladderThresholdForGoingHome;

	public static float SimTemperatureColdThresholdForGoingHome => kSimTemperatureColdThresholdForGoingHome;

	public static float SimTemperatureHotThresholdForGoingHome => kSimTemperatureHotThresholdForGoingHome;

	public static float ProportionOfTopScore => kProportionOfTopScore;

	public static float MaxTimeForLowLODInteractionDuringTheDay => kMaxTimeForLowLODInteractionDuringTheDay;

	public static float MaxTimeForLowLODInteractionDuringTheNight => kMaxTimeForLowLODInteractionDuringTheNight;

	public static float LowLODBeginDayTime => kLowLODBeginDayTime;

	public static float LowLODEndDayTime => kLowLODEndDayTime;

	public static float Randomness
	{
		get
		{
			return kRandomness;
		}
		set
		{
			kRandomness = value;
		}
	}

	public static float MinWalkTime => kMinWalkTime;

	public static float AutonomyDelayNormal => kAutonomyDelayNormal;

	public static float AutonomyDelayAfterUserCancellation => kAutonomyDelayAfterUserCancellation;

	public static float AutonomyDelayDuringSocializing => kAutonomyDelayDuringSocializing;

	public static float AutonomyDelayWhileMounted => kAutonomyDelayWhileMounted;

	public static float AutonomyPublicAreaPenaltyMultiplier => kAutonomyPublicAreaPenaltyMultiplier;

	public TraitNames TraitToDisplay
	{
		get
		{
			return mTraitToDisplay;
		}
		set
		{
			mTraitToDisplay = value;
			if (mTraitToDisplay != TraitNames.Unknown)
			{
				mTimeLastUpdatedTraitToDisplay = SimClock.ElapsedTime(TimeUnit.Hours);
				Actor.MoodManager.TriggerMoodChanged();
			}
			Actor.SimDescription?.UpdateTraitToDisplay(mTraitToDisplay);
		}
	}

	public Autonomy()
	{
	}

	public Autonomy(string name, Sim actor)
	{
		if (kShowLocalAutonomyRadius)
		{
			GameUtils.UpdateLocalAutonomyRadiusDisplay(MaxDistanceForLocalAutonomy);
		}
		else
		{
			GameUtils.UpdateLocalAutonomyRadiusDisplay(0f);
		}
		mName = name;
		mActor = actor;
		mInteractionScorer = new InteractionScorer(mName, mActor);
		mSituationComponent = new SituationComponent(mActor);
		mMotives = new Motives(mActor, mInteractionScorer);
		mLastTime = SimClock.ElapsedTime(TimeUnit.Minutes);
		OverrideInteractionParameters = null;
	}

	public static void SetAutonomyLevel()
	{
		string autonomy = CommandLine.FindSwitch("autonomy");
		if (Sims3.SimIFace.Environment.HasEditInGameModeSwitch)
		{
			autonomy = "off";
		}
		SetAutonomy(autonomy);
		sAllChecks.Add(new CheckWhat(CheckType.All, 0f));
	}

	public static void SetAutonomy(string level)
	{
		AutonomyRestrictions.SetLevel(level);
	}

	public static List<Sim> FindSimsWithMotiveBelow(CommodityKind c, float threshold, bool restrictToActiveLot)
	{
		List<Sim> list = new List<Sim>();
		foreach (Sim visibleActor in Sim.VisibleActors)
		{
			if (visibleActor.Motives.HasMotive(c) && (!restrictToActiveLot || visibleActor.LotCurrent.IsActive))
			{
				float value = visibleActor.Motives.GetValue(c);
				if (value <= threshold)
				{
					list.Add(visibleActor);
				}
			}
		}
		return list;
	}

	public void Dispose()
	{
		mLotsKnownAbout = null;
	}

	public static void AddOnceADayAlarm()
	{
		sOnceADayAlarm = AlarmManager.Global.AddAlarmRepeating(24.1f - SimClock.HoursPassedOfDay, TimeUnit.Hours, OnceADayCallback, 1f, TimeUnit.Days, "AutomomyManager.OnceADayAlarm", AlarmType.NeverPersisted, null);
	}

	private static void OnceADayCallback()
	{
		foreach (Sim actor in LotManager.Actors)
		{
			if (actor.HasTrait(TraitNames.SupernaturalSkeptic) && SimClock.IsFullMoon())
			{
				actor.BuffManager.AddElement(BuffNames.MagicalRubbish, Origin.None);
			}
		}
		foreach (IMetaObject sPublicMetaObject in sPublicMetaObjects)
		{
			sPublicMetaObject.SetRandomChanceThatChangesOnceADay();
		}
		SimDescription.PurgeDistantGenealogyRelations();
		List<Household> sHouseholdList = Household.sHouseholdList;
		if (sHouseholdList != null)
		{
			foreach (Household item in sHouseholdList)
			{
				item.EnsureMinimumFunds();
			}
		}
		MetaAutonomyManager.DecidePlayersLotPreferences();
		OpportunityManager.ResetOpportunityPhoneCallDailyLimit();
		LifeEventManager.PurgeLifeEvents();
	}

	public static void RemoveOnceADayAlarm()
	{
		AlarmManager.Global.RemoveAlarm(sOnceADayAlarm);
		sOnceADayAlarm = AlarmHandle.kInvalidHandle;
	}

	public static void AddOnceAnHourAlarm()
	{
		float time = 1f - (SimClock.HoursPassedOfDay - (float)SimClock.Hours24);
		sOnceAnHourAlarm = AlarmManager.Global.AddAlarmRepeating(time, TimeUnit.Hours, MetaAutonomyManager.CalculateTotalDesiredNumSims, 1f, TimeUnit.Hours, "AutomomyManager.OnceAnHourAlarm", AlarmType.NeverPersisted, null);
	}

	private static void OnceAnHourCallback()
	{
		foreach (Sim actor in LotManager.Actors)
		{
			actor.LogDebugOutput(actor.Name, "RouteFails", "Num Route Fails / Hour", actor.NumRouteFailsPerHour.ToString(), "SMN");
			actor.LastNumRouteFailsPerHour = actor.NumRouteFailsPerHour;
			actor.NumRouteFailsPerHour = 0;
		}
		foreach (IMetaObject sPublicMetaObject in sPublicMetaObjects)
		{
			sPublicMetaObject.UpdateVenueCount();
		}
		MetaAutonomyManager.CalculateTotalDesiredNumSims();
	}

	public static void RemoveOnceAnHourAlarm()
	{
		AlarmManager.Global.RemoveAlarm(sOnceAnHourAlarm);
		sOnceAnHourAlarm = AlarmHandle.kInvalidHandle;
	}

	public void OnLoadFixup(string name, Sim actor)
	{
		while (mSituationComponent.Situations.Contains(null))
		{
			mSituationComponent.Situations.Remove(null);
		}
		if (mName == null)
		{
			mName = name;
		}
		if (mActor == null)
		{
			mActor = actor;
		}
		if (mInteractionScorer == null)
		{
			mInteractionScorer = new InteractionScorer(mName, mActor);
		}
		if (mSituationComponent == null)
		{
			mSituationComponent = new SituationComponent(mActor);
		}
		if (mMotives == null)
		{
			mMotives = new Motives(mActor, mInteractionScorer);
		}
		mMotives.OnLoadFixup();
		mInteractionScorer.OnLoadFixup(mName);
		if (mInteractionScorer.Actor == null)
		{
			mInteractionScorer.Actor = actor;
		}
		mLotsKnownAbout.Clear();
		foreach (ulong item in mLotIDsKnownAbout)
		{
			Lot lot = LotManager.GetLot(item);
			if (lot != null)
			{
				mLotsKnownAbout.Add(lot);
			}
		}
		foreach (ulong playerNeighbor in Lot.PlayerNeighbors)
		{
			Lot lot2 = LotManager.GetLot(playerNeighbor);
			if (lot2 != null)
			{
				mLotsKnownAbout.Add(lot2);
			}
		}
	}

	public void TryFindBestAction()
	{
		RunAutonomy(addToQueue: true);
	}

	public InteractionInstance FindBestAction()
	{
		SetSearchType(AutonomySearchType.Generic);
		InteractionInstance result = FindBestAction(CommodityKind.None, metaAutonomy: false);
		ClearSearchType(AutonomySearchType.Generic);
		return result;
	}

	public InteractionInstance FindBestSocial(Sim target)
	{
		ClearScoring();
		SetSearchType(AutonomySearchType.FindBestSocial);
		mHasBeenScored = InteractionCheckTable.Allocate();
		AddDecisionSnapshot();
		try
		{
			mUseCachedValues = true;
			CacheValuesToOptimizeTestFunctions(target);
			mActor.SocialComponent.ScoreSocialsOnSims(target);
		}
		finally
		{
			mUseCachedValues = false;
		}
		InteractionInstance result = AssignProbabilitiesAndChooseInteraction();
		ClearSearchType(AutonomySearchType.FindBestSocial);
		ClearScoring();
		return result;
	}

	public bool AutoSolveCommodity(CommodityKind c, bool enableAutonomousSoloFallback)
	{
		bool inMotiveDistress = mActor.Motives.InMotiveDistress;
		mForceRunLocalAutonomy = true;
		SetSearchType(AutonomySearchType.BuffAutoSolve, InteractionFlags.UserDirected);
		InteractionInstance interactionInstance = FindBestAction(c, inMotiveDistress);
		ClearSearchType(AutonomySearchType.BuffAutoSolve);
		mForceRunLocalAutonomy = false;
		if (interactionInstance == null && enableAutonomousSoloFallback)
		{
			try
			{
				mForceRunLocalAutonomy = true;
				mForceScoreSoloInteractions = true;
				SetSearchType(AutonomySearchType.BuffAutoSolve, InteractionFlags.Autonomous);
				interactionInstance = FindBestAction(c, inMotiveDistress);
				ClearSearchType(AutonomySearchType.BuffAutoSolve);
			}
			finally
			{
				mForceRunLocalAutonomy = false;
				mForceScoreSoloInteractions = false;
			}
		}
		if (interactionInstance != null)
		{
			if (c == CommodityKind.BreatheFreely)
			{
				interactionInstance.SetPriority(InteractionPriorityLevel.High);
			}
			else
			{
				interactionInstance.SetPriority(InteractionPriorityLevel.UserDirected);
			}
			return mActor.InteractionQueue.Add(interactionInstance);
		}
		return false;
	}

	public List<InteractionInstance> FindActionsForCommodity(CommodityKind c, int numToFind, AutonomySearchType searchType)
	{
		mForceRunLocalAutonomy = true;
		List<InteractionInstance> result = FindActionsForCommodity(c, 1f, numToFind, searchType);
		mForceRunLocalAutonomy = false;
		return result;
	}

	private List<InteractionInstance> FindActionsForCommodity(CommodityKind c, float value, int numToFind, AutonomySearchType searchType)
	{
		SetSearchType(searchType);
		float useValue = InteractionScorer.GetUseValue(c);
		InteractionScorer.UpdateUseValue(c, value);
		List<InteractionInstance> result = FindActions(c, metaAutonomy: false, numToFind);
		InteractionScorer.SetUseValue(c, useValue);
		mInteractionScorer.AddSnapshot();
		ClearSearchType(searchType);
		return result;
	}

	public InteractionInstance FindBestActionForCommodityOnLot(CommodityKind commodity, Lot lot, AutonomySearchType searchType)
	{
		return FindBestActionForCommodityOnLot(commodity, lot, prioritizeDistance: true, searchType, GetDefaultSearchFlags(searchType));
	}

	public InteractionInstance FindBestActionForCommodityOnLot(CommodityKind commodity, Lot lot, AutonomySearchType searchType, InteractionFlags flags)
	{
		return FindBestActionForCommodityOnLot(commodity, lot, prioritizeDistance: true, searchType, flags);
	}

	public InteractionInstance FindBestActionForCommodityOnLot(CommodityKind commodity, Lot lot, bool prioritizeDistance, AutonomySearchType searchType)
	{
		return FindBestActionForCommodityOnLot(commodity, lot, prioritizeDistance, searchType, GetDefaultSearchFlags(searchType));
	}

	public InteractionInstance FindBestActionForCommodityOnLot(CommodityKind commodity, Lot lot, bool prioritizeDistance, AutonomySearchType searchType, InteractionFlags flags)
	{
		mPrioritizeDistance = prioritizeDistance;
		mOverriddenLocalAutonomyLot = lot;
		InteractionInstance result = FindBestActionForCommodity(commodity, searchType, flags);
		mOverriddenLocalAutonomyLot = null;
		mPrioritizeDistance = false;
		return result;
	}

	public InteractionInstance FindBestActionForCommodity(CommodityKind c, AutonomySearchType searchType)
	{
		return FindBestActionForCommodity(c, searchType, GetDefaultSearchFlags(searchType));
	}

	public InteractionInstance FindBestActionForCommodity(CommodityKind c, AutonomySearchType searchType, InteractionFlags flags)
	{
		mForceRunLocalAutonomy = true;
		SetSearchType(searchType, flags);
		float useValue = InteractionScorer.GetUseValue(c);
		InteractionScorer.UpdateUseValue(c, 1f);
		InteractionInstance result = FindBestAction(c, metaAutonomy: false);
		InteractionScorer.SetUseValue(c, useValue);
		mInteractionScorer.AddSnapshot();
		ClearSearchType(searchType);
		mForceRunLocalAutonomy = false;
		return result;
	}

	public void RespondToEvent(InteractionObjectPair i, Overlay o, bool exclusive, bool requiresScoring, InteractionFlags flags)
	{
		bool flag = false;
		flags |= InteractionFlags.Autonomous;
		float num = 0f;
		if (CanRunLocalAutonomy() && i != null && requiresScoring)
		{
			num = CalculateScore(i, AutonomySearchType.None, flags);
		}
		bool flag2 = false;
		if (!requiresScoring)
		{
			flag2 = true;
		}
		if (num > 0f)
		{
			float num2 = mActor.InteractionQueue.GetCurrentInteraction()?.GetPriority().Value ?? 0f;
			if (num > num2)
			{
				flag2 = true;
			}
		}
		if (flag2)
		{
			InteractionInstanceParameters parameters = new InteractionInstanceParameters(i, mActor, new InteractionPriority(InteractionPriorityLevel.NonCriticalNPCBehavior, num), CurrentSearchType, flags);
			InteractionInstance reaction = i.InteractionDefinition.CreateInstanceFromParameters(ref parameters);
			flag = ConsiderPerformingReaction(reaction, requiresScoring);
		}
		if (o != null && (!flag || !exclusive))
		{
			mActor.OverlayComponent.RequestOverlay(new OverlayInstance(o, mActor));
		}
	}

	public void RespondToEvent(InteractionObjectPair i, InteractionFlags flags)
	{
		RespondToEvent(i, null, exclusive: false, requiresScoring: true, flags);
	}

	public void ScoreAllInteractionsForInspectionWindow()
	{
		IsRunningAutonomyForInspectionWindow = true;
		RunAutonomy(addToQueue: false);
		IsRunningAutonomyForInspectionWindow = false;
	}

	public void ClearReferencesToObjects(Lot lot)
	{
		InteractionScorer.ClearDecisionSnapshots();
		RemoveReferences();
	}

	public override string ToString()
	{
		if (mActor != null)
		{
			return mActor.ToString();
		}
		return mName;
	}

	public void Update()
	{
		if (mLastTime == 0f)
		{
			mLastTime = SimClock.ElapsedTime(TimeUnit.Minutes);
		}
		bool isActiveSim = mActor.IsActiveSim;
		float num = mLastTime;
		float num2 = SimClock.ElapsedTimeInMinutes(ref mLastTime);
		if (num2 < 0f || (!isActiveSim && num2 < 1f))
		{
			mLastTime = num;
			return;
		}
		mActor.Motives.UpdateMotives(num2, mActor);
		if (!mActor.HasBeenDestroyed)
		{
			mActor.BuffManager.UpdateBuffs(num2);
			mActor.MoodManager.UpdateMood(num2, isActiveSim);
			mActor.SkillManager.UpdateSkills(num2);
			mActor.CareerManager.UpdateCareers(num2);
			mActor.SocialComponent.UpdateRelationships(num2);
			if (mActor.OpportunityManager != null)
			{
				mActor.OpportunityManager.UpdateOpportunities();
			}
			if (mActor.ThoughtBalloonManager != null && mActor.ThoughtBalloonManager.NeedsToUpdate)
			{
				mActor.ThoughtBalloonManager.Update(num2);
			}
			if (Actor.MapTagManager != null)
			{
				mActor.MapTagManager.Update(num2);
			}
			EventTracker.SendEvent(EventTypeId.kSimHeartbeat, mActor);
			EventTracker.SendEvent(EventTypeId.kDnPSynchronizeEvent, mActor);
			if (Actor.DreamsAndPromisesManager != null && Actor.DreamsAndPromisesManager.NeedsUpdate)
			{
				Actor.DreamsAndPromisesManager.SetToUpdate(fullUpdate: true, forceFullRefresh: false);
			}
		}
	}

	private void GetCreationParameters(InteractionObjectPair i, float score, out InteractionInstanceParameters creationParams, InteractionPriorityLevel priorityLevel)
	{
		if (OverrideInteractionParameters.HasValue)
		{
			InteractionInstanceParameters value = OverrideInteractionParameters.Value;
			creationParams = new InteractionInstanceParameters(i, value.Actor, new InteractionPriority(value.Priority.Level, score), value.AutonomySearchType, value.Flags);
		}
		else
		{
			InteractionFlags interactionFlagsForCurrentSearch = GetInteractionFlagsForCurrentSearch();
			creationParams = new InteractionInstanceParameters(i, mActor, new InteractionPriority(priorityLevel, score), CurrentSearchType, interactionFlagsForCurrentSearch);
		}
	}

	public void SetTimeInteractionQueueBecameEmpty()
	{
		mTimeInteractionQueueBecameEmpty = SimClock.CurrentTime();
	}

	public bool CanRunLocalAutonomy()
	{
		if (AutonomyDisabled)
		{
			return false;
		}
		return AutonomyRestrictions.IsLocalAutonomyEnabled(mActor);
	}

	public void SetIsHighAutonomyLOD(bool highLOD)
	{
		if (mbHighLOD != highLOD)
		{
			mbHighLOD = highLOD;
			mActor.OnAutonomyLODChanged(highLOD);
		}
	}

	private bool RunAutonomy(bool addToQueue)
	{
		SetSearchType(AutonomySearchType.Autonomy);
		if (!IsRunningHighLODSimulation)
		{
			Update();
			if (mActor.HasBeenDestroyed)
			{
				ClearSearchType(AutonomySearchType.Autonomy);
				return false;
			}
		}
		bool result = RunAutonomy(CommodityKind.None, addToQueue);
		ClearSearchType(AutonomySearchType.Autonomy);
		return result;
	}

	private bool RunAutonomy(CommodityKind c, bool addToQueue)
	{
		bool metaAutonomy = true;
		if (mActor.InteractionQueue.GetHeadInteraction() != null && !IsRunningAutonomyForInspectionWindow)
		{
			if (!OverrideCurrentInteraction)
			{
				return false;
			}
			OverrideCurrentInteraction = false;
			metaAutonomy = false;
		}
		ClearScoring();
		mHasBeenScored = InteractionCheckTable.Allocate();
		AddDecisionSnapshot();
		InteractionInstance interactionInstance = null;
		if (mActor.HasTrait(TraitNames.Insane) && TestInsaneAutonomy(c, addToQueue))
		{
			return true;
		}
		if (mActor.Conversation != null && ShouldRunLocalAutonomy)
		{
			mActor.SocialComponent.ScoreSocialsOnSims();
		}
		bool flag = false;
		if (mActor.Conversation != null)
		{
			string exitBalloon = null;
			flag = mActor.ShouldConsiderExitingConversation(ref exitBalloon);
			if (flag && exitBalloon != null)
			{
				ThoughtBalloonManager.BalloonData balloonData = ThoughtBalloonManager.GetBalloonData(exitBalloon, mActor);
				balloonData.mPriority = ThoughtBalloonPriority.High;
				balloonData.Duration = ThoughtBalloonDuration.Medium;
				balloonData.mCoolDown = ThoughtBalloonCooldown.Medium;
				mActor.ThoughtBalloonManager.ShowBalloon(balloonData);
			}
			if (!ShouldRunLocalAutonomy)
			{
				flag = true;
			}
		}
		if ((mActor.Conversation == null || flag) && ScoreInteractionsOnObjects(c, metaAutonomy) != YieldResult.Continue)
		{
			ClearScoring();
			return false;
		}
		interactionInstance = AssignProbabilitiesAndChooseInteraction();
		bool result = false;
		if (addToQueue)
		{
			result = ConsiderPerformingAutonomousAction(interactionInstance);
		}
		ClearScoring();
		if (!mActor.HasBeenDestroyed && addToQueue && interactionInstance == null && mActor.LotCurrent != null && mActor.Service == null && !mActor.IsSelectable && !mActor.IsSimInSituationWhichRulesOutMetaAutonomy)
		{
			Sim.MakeSimGoHome(mActor, drivenSimsGoHomeWith: false);
			return true;
		}
		return result;
	}

	private void ConsiderBringingToddlersInside()
	{
		if (!mActor.IsAtHome || mActor.IsOutside || ShouldRunLocalAutonomy)
		{
			return;
		}
		foreach (Genealogy child in mActor.SimDescription.Genealogy.Children)
		{
			if (child.SimDescription != null && child.SimDescription.CreatedSim != null && child.SimDescription.ToddlerOrBelow)
			{
				Sim createdSim = child.SimDescription.CreatedSim;
				if (createdSim != null && createdSim.IsAtHome && createdSim.IsOutside && (createdSim.RoutingReferenceList == null || createdSim.RoutingReferenceList.Count == 0) && createdSim.Posture is Sim.StandingPosture)
				{
					InteractionObjectPair iop = new InteractionObjectPair(PickUpChildOutside.Singleton, createdSim);
					CalculateScoreAndAddToCandidates(iop);
				}
			}
		}
	}

	private void ConsiderBringingPetsInside()
	{
		if (!mActor.IsAtHome || mActor.IsOutside || ShouldRunLocalAutonomy)
		{
			return;
		}
		foreach (Sim pet in mActor.Household.Pets)
		{
			if (pet != null && (pet.SimDescription.IsPuppy || pet.SimDescription.IsKitten) && pet.IsAtHome && pet.IsOutside && pet.Posture is Sim.StandingPosture && (pet.RoutingReferenceList == null || pet.RoutingReferenceList.Count == 0))
			{
				InteractionObjectPair iop = new InteractionObjectPair(Sim.BringPuppyOrKittenInside.Singleton, pet);
				CalculateScoreAndAddToCandidates(iop);
			}
		}
	}

	private bool TestInsaneAutonomy(CommodityKind c, bool addToQueue)
	{
		if (mActor.Conversation == null && !mActor.BuffManager.HasDebuff() && mActor.InteractionQueue.IsInteractionQueueEmpty() && ShouldRunLocalAutonomy)
		{
			List<InteractionObjectPair> list = new List<InteractionObjectPair>();
			Lot lotCurrent = mActor.LotCurrent;
			if (mOverriddenLocalAutonomyLot != null)
			{
				lotCurrent = mOverriddenLocalAutonomyLot;
			}
			if (lotCurrent != null)
			{
				foreach (List<InteractionObjectPair> interaction in lotCurrent.Map.Interactions)
				{
					foreach (InteractionObjectPair item3 in interaction)
					{
						InteractionObjectPair item = item3 as InteractionObjectPair;
						list.Add(item);
					}
				}
			}
			foreach (List<InteractionObjectPair> interaction2 in mActor.Inventory.CommodityInteractionMap.Interactions)
			{
				foreach (InteractionObjectPair item4 in interaction2)
				{
					InteractionObjectPair item2 = item4 as InteractionObjectPair;
					list.Add(item2);
				}
			}
			int num = 0;
			mUseCachedValues = true;
			try
			{
				CacheValuesToOptimizeTestFunctions(mActor);
				while ((float)num < TraitTuning.InsaneTraitChancesToTestRandomInteraction && list.Count > 0)
				{
					InteractionObjectPair randomObjectFromList = RandomUtil.GetRandomObjectFromList(list);
					InteractionInstanceParameters parameters = new InteractionInstanceParameters(randomObjectFromList, mActor, new InteractionPriority(InteractionPriorityLevel.Autonomous), autonomous: true, cancellableByPlayer: true);
					GreyedOutTooltipCallback greyedOutTooltipCallback = null;
					try
					{
						if (IUtil.IsPass(randomObjectFromList.InteractionDefinition.Test(ref parameters, ref greyedOutTooltipCallback)))
						{
							if (addToQueue)
							{
								ConsiderPerformingAutonomousAction(randomObjectFromList.InteractionDefinition.CreateInstanceFromParameters(ref parameters));
							}
							return true;
						}
					}
					catch (Exception)
					{
						lotCurrent.Map.RemoveInteractionForObject(randomObjectFromList);
						mActor.Inventory.CommodityInteractionMap.RemoveInteractionForObject(randomObjectFromList);
					}
					num++;
					list.Remove(randomObjectFromList);
				}
			}
			finally
			{
				mUseCachedValues = false;
			}
		}
		return false;
	}

	private void ClearScoring()
	{
		mBestScores.Clear();
		if (mHasBeenScored != null)
		{
			InteractionCheckTable.Free(mHasBeenScored);
			mHasBeenScored = null;
		}
	}

	private void RemoveReferences()
	{
		mBestScores.RemoveReferences();
		if (mHasBeenScored != null)
		{
			InteractionCheckTable.Free(mHasBeenScored);
			mHasBeenScored = null;
		}
	}

	private void ScoreInteractions(CommodityInteractionMap commodityInteractionMap, CommodityKind c)
	{
		if (commodityInteractionMap != null)
		{
			if (c == CommodityKind.None)
			{
				ScoreInteractions(commodityInteractionMap);
			}
			else
			{
				ScoreInteractionsForCommodity(commodityInteractionMap, c);
			}
		}
	}

	private void ScoreInteractions(CommodityInteractionMap commodityInteractionMap)
	{
		if (commodityInteractionMap == null)
		{
			return;
		}
		foreach (KeyValuePair<int, float> useValue in mInteractionScorer.UseValues)
		{
			float value = useValue.Value;
			if (value > 0f)
			{
				CommodityKind key = (CommodityKind)useValue.Key;
				ScoreInteractionsForCommodity(commodityInteractionMap, key);
			}
		}
		foreach (Desire mDesire in mInteractionScorer.mDesires)
		{
			float desireValue = mInteractionScorer.GetDesireValue(mDesire);
			if (desireValue < mDesire.MaxY)
			{
				ScoreInteractionsForCommodity(commodityInteractionMap, mDesire.Commodity);
			}
			else if (mDesire.Commodity == CommodityKind.Energy && ConsiderSleepingEvenWhenNotSleepy())
			{
				ScoreInteractionsForCommodity(commodityInteractionMap, mDesire.Commodity);
			}
		}
	}

	public bool ConsiderSleepingEvenWhenNotSleepy()
	{
		if (mActor.IsTimeForBed)
		{
			float value = Commodities.GetValue(mActor, CommodityKind.Energy);
			return value <= kEnergyThresholdBelowWhichTheyWantToSleepWhenSleepyDuringTheirBedTime;
		}
		return false;
	}

	private void ScoreInteractionsForCommodity(CommodityInteractionMap commodityInteractionMap, CommodityKind c)
	{
		List<InteractionObjectPair> list = commodityInteractionMap.InteractionsForCommodity(c);
		if (list == null)
		{
			return;
		}
		int num = 0;
		while (num < list.Count)
		{
			InteractionObjectPair iop = list[num];
			try
			{
				CalculateScoreAndAddToCandidates(iop);
				num++;
			}
			catch (ResetException)
			{
				throw;
			}
			catch (Exception)
			{
				commodityInteractionMap.RemoveInteractionForObject(iop);
			}
		}
	}

	public InteractionInstance AssignProbabilitiesAndChooseInteraction()
	{
		DecisionSnapshot ts = null;
		float randomness = Randomness;
		if (mPrioritizeDistance)
		{
			randomness = 0f;
		}
		InteractionCandidate interactionCandidate = mBestScores.ChooseInteraction(randomness, ts);
		if (interactionCandidate != null)
		{
			GetCreationParameters(interactionCandidate.InteractionObjectPair, interactionCandidate.InteractionScore, out var creationParams, InteractionPriorityLevel.Autonomous);
			return interactionCandidate.CreateInstance(ref creationParams);
		}
		return null;
	}

	public void CalculateScoreAndAddToCandidates(InteractionObjectPair iop)
	{
		if (mHasBeenScored == null)
		{
			mHasBeenScored = InteractionCheckTable.Allocate();
		}
		if (mHasBeenScored.TryAdd(iop))
		{
			float score = CalculateScore(iop);
			mBestScores.Add(iop, score);
		}
	}

	public float ComputeCheckScore(List<CheckWhat> interactionChecks, ScoreDebugInfo tradeoffScore, Tradeoff tradeoff, Sim actor, IGameObject target)
	{
		if (actor.Service != null)
		{
			foreach (CommodityKind serviceMotive in actor.Service.ServiceMotives)
			{
				if (tradeoff.SatisfiesCommodity(serviceMotive))
				{
					return 0f;
				}
			}
		}
		float num = 0f;
		foreach (Situation situation2 in actor.Autonomy.SituationComponent.Situations)
		{
			for (Situation situation = situation2; situation != null; situation = situation.Child)
			{
				object obj = situation.Checks[actor];
				if (obj is Hashtable hashtable)
				{
					foreach (CheckWhat interactionCheck in interactionChecks)
					{
						CheckType mType = interactionCheck.mType;
						if (!(hashtable[mType] is ArrayList arrayList))
						{
							continue;
						}
						foreach (Check item in arrayList)
						{
							if (item.Test(actor, target))
							{
								float num2 = interactionCheck.mThreshold - item.mThreshold;
								if (num2 >= 0f)
								{
									CommodityChange commodityChange = item.CommodityChange;
									CommodityKind commodity = commodityChange.Commodity;
									float actualChange = commodityChange.GetActualChange();
									float num3 = actor.Autonomy.InteractionScorer.HowMuchCommodityChangeIsValued(commodity, actualChange, TradeoffSide.kOutput, commodityChange);
									num += num3;
								}
							}
						}
					}
				}
			}
		}
		if (actor.LotCurrent != null)
		{
			foreach (Check check in actor.LotCurrent.Checks)
			{
				if (!check.Test(actor, target))
				{
					continue;
				}
				foreach (CheckWhat interactionCheck2 in interactionChecks)
				{
					CheckType mType2 = interactionCheck2.mType;
					if (mType2 == check.mType)
					{
						float num4 = interactionCheck2.mThreshold - check.mThreshold;
						if (num4 >= 0f)
						{
							CommodityChange commodityChange2 = check.CommodityChange;
							CommodityKind commodity2 = commodityChange2.Commodity;
							float actualChange2 = commodityChange2.GetActualChange();
							float num5 = actor.Autonomy.InteractionScorer.HowMuchCommodityChangeIsValued(commodity2, actualChange2, TradeoffSide.kOutput, commodityChange2);
							num += num5;
						}
					}
				}
			}
		}
		return num;
	}

	public float CalculateScore(InteractionObjectPair iop)
	{
		return iop.TestAndCalculateScore(this, CurrentSearchType, GetInteractionFlagsForCurrentSearch());
	}

	public float CalculateScore(InteractionObjectPair iop, AutonomySearchType autonomySearchType, InteractionFlags flags)
	{
		return iop.TestAndCalculateScore(this, autonomySearchType, flags);
	}

	public float CalculateScoreForSocial(SocialInteractionA.Definition social, InteractionObjectPair iop)
	{
		SocialInteractionA.Definition definition = iop.InteractionDefinition as SocialInteractionA.Definition;
		if (definition.IsInitialGreeting)
		{
			InteractionInstanceParameters parameters = new InteractionInstanceParameters(iop, mActor, new InteractionPriority(InteractionPriorityLevel.Autonomous), autonomous: true, cancellableByPlayer: true);
			GreyedOutTooltipCallback greyedOutTooltipCallback = null;
			InteractionTestResult result = iop.InteractionDefinition.Test(ref parameters, ref greyedOutTooltipCallback);
			if (!IUtil.IsPass(result))
			{
				return 0f;
			}
		}
		Sim sim = iop.Target as Sim;
		Relationship relationship = Relationship.Get(mActor, sim, createIfNone: false);
		bool isPet = sim.IsPet;
		float num = Actor.SocialComponent.SocialScore(sim, relationship, social.ActionKey, social.Topic);
		ActionData actionData = ActionData.Get(social.ActionKey);
		if ((actionData.IntendedCommodityString == CommodityTypes.Friendly || actionData.IntendedCommodityString == CommodityTypes.Funny) && isPet && sim.TraitManager.HasElement(TraitNames.BelovedPet))
		{
			num *= TraitTuning.BelovedPetAdvertisingMultiplier;
		}
		HolidayManager instance = HolidayManager.Instance;
		if (actionData.IntendedCommodityString == CommodityTypes.Friendly)
		{
			if (mActor.BuffManager.HasElement(BuffNames.FeelingFestive))
			{
				num *= HolidayManager.kFeelingFestiveAdvMultiplier;
			}
			if (instance != null && instance.IsWinterHoliday)
			{
				num *= HolidayManager.kWinterHolidayAdvMultiplier;
			}
		}
		if (actionData.IntendedCommodityString == CommodityTypes.Amorous)
		{
			if (instance != null && instance.IsSpringHoliday)
			{
				num *= HolidayManager.kSpringHolidayAdvMultiplier;
			}
			if (Actor.BuffManager.HasElement(BuffNames.LoinsBurning))
			{
				num *= kLoinsBurningAdvMultiplier;
			}
			if (Actor.BuffManager.HasElement(BuffNames.LoinsFreezing))
			{
				num *= kLoinsFreezingAdvMultiplier;
			}
		}
		if (mActor.BuffManager.HasElement(BuffNames.FeelingGreen) && mActor.BuffManager.GetElement(BuffNames.FeelingGreen) is BuffFeelingGreen.BuffInstanceFeelingGreen buffInstanceFeelingGreen && actionData.IntendedCommodityString == buffInstanceFeelingGreen.GetBiasCommodityType())
		{
			float socialMultiplier = buffInstanceFeelingGreen.GetSocialMultiplier();
			num *= socialMultiplier;
		}
		if (mActor.BuffManager.HasElement(BuffNames.FeelingPink) && mActor.BuffManager.GetElement(BuffNames.FeelingPink) is BuffFeelingPink.BuffInstanceFeelingPink buffInstanceFeelingPink && actionData.IntendedCommodityString == buffInstanceFeelingPink.GetBiasCommodityType())
		{
			float socialMultiplier2 = buffInstanceFeelingPink.GetSocialMultiplier();
			num *= socialMultiplier2;
		}
		if (mActor.BuffManager.HasElement(BuffNames.FeelingRed) && mActor.BuffManager.GetElement(BuffNames.FeelingRed) is BuffFeelingRed.BuffInstanceFeelingRed buffInstanceFeelingRed && actionData.IntendedCommodityString == buffInstanceFeelingRed.GetBiasCommodityType())
		{
			float socialMultiplier3 = buffInstanceFeelingRed.GetSocialMultiplier();
			num *= socialMultiplier3;
		}
		if (mActor.BuffManager.HasElement(BuffNames.FeelingYellow) && mActor.BuffManager.GetElement(BuffNames.FeelingYellow) is BuffFeelingYellow.BuffInstanceFeelingYellow buffInstanceFeelingYellow && actionData.IntendedCommodityString == buffInstanceFeelingYellow.GetBiasCommodityType())
		{
			float socialMultiplier4 = buffInstanceFeelingYellow.GetSocialMultiplier();
			num *= socialMultiplier4;
		}
		if (mActor.IsHorse && mActor.Posture is IInBoxStallPosture && !mActor.BuffManager.HasAnyElement(BuffNames.LonelyPet, BuffNames.DesolatePet) && !(social is IBoxStallAllowedInteractionDefinition))
		{
			return 0f;
		}
		if (sim.IsHorse && sim.Posture is IInBoxStallPosture && !(social is IBoxStallAllowedInteractionDefinition))
		{
			return 0f;
		}
		if (((mActor.IsInRidingPosture && !mActor.IsRiding(sim)) || sim.IsInRidingPosture) && (actionData.IntendedCommodityString != CommodityTypes.Friendly || !actionData.AllowCarryChild))
		{
			return kSocialThatWillCauseDismountMultiplier;
		}
		if (sim.IsInBeingRiddenPosture && sim.Posture.Container == Actor && !actionData.SocialCanBeDoneToMounedHorse)
		{
			return kSocialThatWillCauseDismountMultiplier;
		}
		TraitManager traitManager = Actor.TraitManager;
		if (traitManager.HasElement(TraitNames.FamilyOriented) && sim != null && (sim.Household.Contains(Actor.SimDescription) || sim.Genealogy.IsSufficientlyRelatedToRuleOutRomance(mActor.Genealogy)))
		{
			num *= TraitTuning.FamilyOrientedTraitAdvertisingMultiplier;
		}
		if (traitManager.HasElement(TraitNames.IndependentPet))
		{
			num *= TraitTuning.IndependentPetTraitSocialAdvertisingMultiplier;
		}
		Sim sim2 = null;
		if (traitManager.HasElement(TraitNames.ShyPet))
		{
			if (isPet)
			{
				num *= TraitTuning.ShyPetTraitSocialAdvertisingMultiplier;
			}
			else
			{
				sim2 = Relationship.GetBFFOrSimWithHighestLikingForPet(Actor);
				if (sim2 == sim)
				{
					num *= TraitTuning.ShyPetTraitSocialAdvertisingMultiplierForFavoriteHuman;
				}
			}
		}
		if (!isPet && Actor.IsADogSpecies && traitManager.HasElement(TraitNames.LoyalPet))
		{
			if (sim2 == null)
			{
				sim2 = Relationship.GetBFFOrSimWithHighestLikingForPet(Actor);
			}
			if (sim2 == sim)
			{
				num *= TraitTuning.LoyalDogTraitAdvertisingMultiplierForFavoriteSim;
			}
		}
		if (mActor.IsHorse && sim.IsHuman && WildHorses.IsWildHorse(mActor))
		{
			num *= WildHorses.GetWildHorseSocialMultiplier(mActor, sim);
		}
		if (social.ActionKey == "Feed Treat")
		{
			num *= CalculateScoreModifierForFeedTreatSocial(Actor, sim);
		}
		else if (social.ActionKey == "Pet Groom")
		{
			num *= CalculateScoreModifierForPetGroomSocial(Actor, sim);
		}
		else if (social.ActionKey == "Mark Sim")
		{
			num *= CalculateScoreModifierForMarkSimSocial(Actor, sim);
		}
		else if (social.ActionKey == "Nuzzle")
		{
			num *= CalculateScoreModifierForNuzzleSocial(Actor, sim);
		}
		if (iop.Tuning.ScoringFunction != null && iop.Tuning.ScoringFunctionOnlyAppliesToSpecificCommodity == CommodityKind.None)
		{
			num *= iop.Tuning.ScoringFunction(mActor, iop);
		}
		if (iop.InteractionDefinition is SeatedSocialInteractionA)
		{
			num *= kPreferSeatedSocialsMultiplier;
		}
		if (social.ActionKey == "Tell About Betrayers Other Relationship" && SocialTest.CanActorTellTargetAboutTargetsIgnoranceOfBetrayal(mActor, sim))
		{
			num *= RomanceVisibilityState.kSocialMultiplierToTellAboutBetrayersOtherRelationship;
		}
		if (relationship != null && actionData.IsRomantic)
		{
			RomanceVisibilityState romanceVisibilityState = relationship.RomanceVisibilityState;
			if (romanceVisibilityState != null && romanceVisibilityState.IsActive)
			{
				num *= RomanceVisibilityState.kIncreasedRomanticSocialMultiplier;
			}
			GroupingSituation situationOfType = mActor.GetSituationOfType<GroupingSituation>();
			if (situationOfType != null && situationOfType.RomanticGrouping && situationOfType.AreBothSimsInDate(mActor, sim))
			{
				num *= GroupingSituation.kDateRomanticSocialMultiplier;
			}
			if (mActor.BuffManager.HasElement(BuffNames.AnniversaryTime) && sim.BuffManager.HasElement(BuffNames.AnniversaryTime))
			{
				num *= WeddingAnniversary.kWeddingAnniversaryRomanticSocialMultiplier;
			}
			if (relationship.AreAttracted)
			{
				num *= Relationship.kAttractedRomanticSocialChanceMultiplier;
			}
		}
		return num;
	}

	private float CalculateScoreModifierForFeedTreatSocial(Sim Actor, Sim Target)
	{
		Sim sim = (Actor.IsPet ? Actor : Target);
		float value = sim.Motives.GetValue(CommodityKind.Hunger);
		return MathHelpers.LinearInterpolate(SocialCallback.kFeedTreatSocialMultiplierMotiveRange[0], SocialCallback.kFeedTreatSocialMultiplierMotiveRange[1], SocialCallback.kFeedTreatSocialMultiplierScoreRange[0], SocialCallback.kFeedTreatSocialMultiplierScoreRange[1], value);
	}

	private float CalculateScoreModifierForPetGroomSocial(Sim Actor, Sim Target)
	{
		float num = 1f;
		if (Target.SimDescription.AdultOrAbove)
		{
			float value = Target.Motives.GetValue(CommodityKind.Hygiene);
			num = MathHelpers.LinearInterpolate(PetSocialTunables.kPetGroomSocialMultiplierMotiveRangeHygiene[0], PetSocialTunables.kPetGroomSocialMultiplierMotiveRangeHygiene[1], PetSocialTunables.kPetGroomSocialMultiplierScoreRangeHygiene[0], PetSocialTunables.kPetGroomSocialMultiplierScoreRangeHygiene[1], value);
		}
		else
		{
			float value2 = Target.Motives.GetValue(CommodityKind.Social);
			num = MathHelpers.LinearInterpolate(PetSocialTunables.kPetGroomSocialMultiplierMotiveRangeSocial[0], PetSocialTunables.kPetGroomSocialMultiplierMotiveRangeSocial[1], PetSocialTunables.kPetGroomSocialMultiplierScoreRangeSocial[0], PetSocialTunables.kPetGroomSocialMultiplierScoreRangeSocial[1], value2);
		}
		if (Actor.IsCat && Target.IsCat)
		{
			Relationship relationship = Relationship.Get(Actor, Target, createIfNone: false);
			if (relationship != null && relationship.LTR.CurrentLTR == LongTermRelationshipTypes.Spouse)
			{
				num *= PetSocialTunables.kPetGroomCatMateScoringMultiplier;
			}
		}
		return num;
	}

	private float CalculateScoreModifierForNuzzleSocial(Sim Actor, Sim Target)
	{
		float num = 1f;
		if (Actor.IsCat && Target.IsCat)
		{
			Relationship relationship = Relationship.Get(Actor, Target, createIfNone: false);
			if (relationship != null && relationship.LTR.CurrentLTR == LongTermRelationshipTypes.Spouse)
			{
				num *= PetSocialTunables.kNuzzleCatMateScoringMultiplier;
			}
		}
		return num;
	}

	private float CalculateScoreModifierForMarkSimSocial(Sim Actor, Sim Target)
	{
		if (Relationship.GetBFFForPet(Actor) == Target)
		{
			return PetSocialTunables.kMarkSimSocialMultiplierForBFF;
		}
		return 1f;
	}

	public float CalculateScoreForObjectInteraction(InteractionObjectPair iop)
	{
		ScoreDebugInfo tradeoffScore;
		return CalculateScoreForObjectInteraction(iop, out tradeoffScore);
	}

	public float CalculateScoreForObjectInteraction(InteractionObjectPair iop, out ScoreDebugInfo tradeoffScore)
	{
		tradeoffScore = null;
		Tradeoff tradeoff = iop.Tradeoff;
		if (tradeoff != null)
		{
			float num = 1f;
			if (iop.Tuning.ScoringFunction != null)
			{
				num = iop.Tuning.ScoringFunction(mActor, iop);
			}
			CommodityKind mostValuedCommodity = CommodityKind.None;
			float metaOutputScore = 0f;
			if (iop.InteractionDefinition is IMetaInteractionDefinition metaInteractionDefinition)
			{
				metaOutputScore = metaInteractionDefinition.MetaAdScore(mActor, iop.Target, mInteractionScorer, ref mostValuedCommodity);
			}
			Sim sim = null;
			if (ActorsGroupSituation != null)
			{
				sim = ActorsGroupSituation.Leader;
			}
			if (sim == null)
			{
				sim = mActor;
			}
			float num2 = tradeoff.GetScore(sim, mInteractionScorer, iop.Target, iop, metaOutputScore, out tradeoffScore, num, iop.Tuning.ScoringFunctionOnlyAppliesToSpecificCommodity);
			float num3 = 1f;
			IGameObject target = iop.Target;
			Sim sim2 = iop.Target as Sim;
			bool isOutside = target.IsOutside;
			if (isOutside)
			{
				if (mActor.TraitManager.HasElement(TraitNames.HatesOutdoors))
				{
					num3 -= TraitTuning.HatesOutdoorsTraitAdvertisingMultiplier;
				}
				else if (mActor.TraitManager.HasElement(TraitNames.LovesTheOutdoors))
				{
					num3 += TraitTuning.LovesOutdoorsTraitAdvertisingMultiplier;
				}
			}
			if (mActor.IsADogSpecies && mActor.TraitManager.HasElement(TraitNames.LoyalPet) && Actor != sim2)
			{
				Sim bFFOrSimWithHighestLikingForPet = Relationship.GetBFFOrSimWithHighestLikingForPet(mActor);
				if (bFFOrSimWithHighestLikingForPet != null)
				{
					if (sim2 == bFFOrSimWithHighestLikingForPet)
					{
						num3 *= TraitTuning.LoyalDogTraitAdvertisingMultiplierForFavoriteSim;
					}
					else if (bFFOrSimWithHighestLikingForPet.LotCurrent == Actor.LotCurrent && bFFOrSimWithHighestLikingForPet.RoomId == target.RoomId)
					{
						num3 *= TraitTuning.LoyalDogTraitAdvertisingMultiplier;
					}
				}
			}
			if (mActor.TraitManager.HasElement(TraitNames.Loner))
			{
				if (mActor.Bed != null && mActor.Bed.LotCurrent == target.LotCurrent && mActor.Bed.RoomId == target.RoomId)
				{
					num3 += TraitTuning.LonerTraitAdvertisingMultiplier;
				}
				int num4 = 0;
				if (target.LotCurrent != null)
				{
					IEnumerable<Sim> allActors = iop.Target.LotCurrent.GetAllActors();
					foreach (Sim item in allActors)
					{
						if (item != mActor && item.RoomId == mActor.RoomId)
						{
							num4++;
						}
					}
				}
				num3 -= Math.Min((float)num4 * TraitTuning.LonerTraitAdvertisingMultiplierForSims, TraitTuning.LonerTraitAdvertisingMultiplierForSimsMax);
				num3 = Math.Max(0f, num3);
			}
			if (IsGuestAtAParty)
			{
				Party partyIAmGuestAt = Party.GetPartyIAmGuestAt(mActor);
				if (partyIAmGuestAt != null)
				{
					Sim host = partyIAmGuestAt.Host;
					if (mActor.LotCurrent == host.LotCurrent && target.RoomId == host.RoomId)
					{
						num3 += Party.ScoringMultiplierForNearHostAtParty;
					}
				}
			}
			if (ActorsGroupSituation != null && (tradeoff.SatisfiesCommodity(CommodityKind.Fun) || tradeoff.SatisfiesCommodity(CommodityKind.Social)))
			{
				num3 += GroupingSituation.kScoringMulitplierForGroup;
			}
			if (mActor.SimDescription.Teen && (iop.Target as GameObject).ActorsUsingMe.Count > 0)
			{
				foreach (Sim item2 in (target as GameObject).ActorsUsingMe)
				{
					Sim s = item2 as Sim;
					Relationship relationship = Relationship.Get(s, mActor, createIfNone: false);
					if (relationship != null && (relationship.LTR.LTRInteractionBits & LongTermRelationship.InteractionBits.BFF) != LongTermRelationship.InteractionBits.None)
					{
						num3 += SocialComponent.BFFAutonomyMultiplier;
						break;
					}
				}
			}
			if (mActor.Service != null)
			{
				if (mActor.Service.ServiceType == ServiceType.Babysitter)
				{
					if ((target as GameObject).ActorsUsingMe.Count > 0)
					{
						foreach (Sim item3 in (target as GameObject).ActorsUsingMe)
						{
							if (item3 is Sim { Service: null } sim3 && sim3.SimDescription.ChildOrBelow && num2 != 0f)
							{
								num2 *= Babysitter.UseObjectInSameRoomAsChildMultiplier;
							}
						}
					}
					Household household = mActor.LotCurrent.Household;
					if (household != null && !iop.Tradeoff.SatisfiesCommodity(CommodityKind.LookAfterBabyOrToddler))
					{
						foreach (Sim sim4 in household.Sims)
						{
							if (mActor.RoomId != sim4.RoomId && sim4.SimDescription.ChildOrBelow && sim4.RoomId == target.RoomId && num2 != 0f)
							{
								num2 += Babysitter.UseObjectInSameRoomAsChildBaseScore;
							}
						}
					}
				}
				else if (mActor.Service.ServiceType == ServiceType.Butler && !(target is IBed))
				{
					int roomId = iop.Target.RoomId;
					Household household2 = mActor.LotCurrent.Household;
					if (household2 != null)
					{
						foreach (Sim sim5 in household2.Sims)
						{
							if (sim5.IsSleeping && sim5.RoomId == roomId)
							{
								num2 *= Butler.UseObjectInSameRoomAsSleeperMultiplier;
							}
						}
					}
				}
			}
			if (iop.Tuning.ScoringFunction != null && iop.Tuning.ScoringFunctionOnlyAppliesToSpecificCommodity == CommodityKind.None)
			{
				num3 *= num;
			}
			if (target != null)
			{
				num3 *= target.GetBlockingScore();
			}
			if (target.IsInPublicResidentialRoom && (target.LotCurrent != mActor.LotCurrent || !mActor.IsInPublicResidentialRoom))
			{
				num3 *= AutonomyPublicAreaPenaltyMultiplier;
			}
			for (Posture posture = mActor.Posture; posture != null; posture = posture.PreviousPosture)
			{
				num3 *= posture.GetAutonomyScoreMultiplierForInteraction(mActor, target, iop.Tuning.PosturePreconditions);
			}
			if (isOutside && mActor.SimDescription.IsVampire && !SimClock.IsNightTime())
			{
				num3 *= kVampireDaylightOutdoorMultiplier;
			}
			if (sim2 != null && sim2.Posture is IInBoxStallPosture && !(iop.InteractionDefinition is IBoxStallAllowedInteractionDefinition) && (mActor != sim2 || mCurrentSearchType != AutonomySearchType.BuffAutoSolve))
			{
				return 0f;
			}
			if (mActor.mSnubManager != null && mActor.mSnubManager.ListOfSnubTargets != null)
			{
				foreach (ulong listOfSnubTarget in mActor.mSnubManager.ListOfSnubTargets)
				{
					SimDescription simDescription = SimDescription.Find(listOfSnubTarget);
					if (simDescription == null)
					{
						continue;
					}
					Sim createdSim = simDescription.CreatedSim;
					if (createdSim != null)
					{
						float num5 = (iop.Target.Position - createdSim.Position).LengthSqr();
						if (num5 <= (float)SnubManager.kAutonomousInteractionLimiterDistanceSqr)
						{
							num3 *= SnubManager.kAutonomousInteractionLimiterMultiplier;
						}
					}
				}
			}
			if (iop.Tuning.Availability.HasFlags(Availability.FlagField.AllowEvenIfNotAllowedInRoomAutonomous) && !mActor.IsAllowedInRoom(iop.Target.RoomId))
			{
				num3 *= kAllowEvenIfNotAllowedInRoomAutonomousMultiplier;
			}
			if (SeasonsManager.Enabled && (SeasonsManager.CurrentWeather == Weather.Rain || SeasonsManager.CurrentWeather == Weather.Hail) && mCurrentSearchType == AutonomySearchType.Autonomy)
			{
				if (isOutside && sim2 == null && !SeasonsManager.IsShelteredFromPrecipitation(target, iop.InteractionDefinition.CreateInstance(target, Actor, new InteractionPriority(InteractionPriorityLevel.Autonomous), isAutonomous: true, cancellableByPlayer: true)))
				{
					num3 *= SeasonsManager.kRainHailObjectAutonomyScoringMultiplier;
				}
				if (target.InInventory)
				{
					ItemComponent itemComp = target.ItemComp;
					Inventory inventory = mActor.Inventory;
					if (itemComp != null && inventory != null && itemComp.InventoryParent == inventory && !SeasonsManager.IsShelteredFromPrecipitation(mActor))
					{
						num3 = ((!(target is IDontUseAutonomouslyOutsideInRainObject)) ? (num3 * SeasonsManager.kRainHailObjectAutonomyScoringMultiplier) : 0f);
					}
				}
			}
			num2 *= num3;
			float num6 = 0f;
			InteractionInstance currentInteraction = Actor.CurrentInteraction;
			if (!(currentInteraction is OccultImaginaryFriend.ImaginaryFriendCleanHouse))
			{
				num6 = ComputeCheckScore(iop.Checks, tradeoffScore, tradeoff, mActor, iop.Target);
			}
			float num7 = num2 + num6;
			if (mInteractionScorer.InteractionModifier != null)
			{
				num7 *= mInteractionScorer.InteractionModifier(iop);
			}
			float inUseAutonomyMultiplier = target.GetInUseAutonomyMultiplier(mActor);
			num7 *= inUseAutonomyMultiplier;
			num3 *= inUseAutonomyMultiplier;
			return num7;
		}
		AddSnapshotScore(iop, "[No tradeoff] " + iop.InteractionDefinition.ToString(), iop.Target.ToString());
		return 0f;
	}

	public static float GetJoiningInAutonomyMultiplier(Sim actor, List<Sim> actorsUsingMe)
	{
		foreach (Sim item in actorsUsingMe)
		{
			if (item != null)
			{
				Relationship relationship = Relationship.Get(actor, item, createIfNone: false);
				if (relationship != null && relationship.LTR.Liking <= -10f)
				{
					return GameObject.kAutonomyMultiplierForJoiningInWithDislikedSim;
				}
			}
		}
		return GameObject.kAutonomyMultiplierForJoiningInWithOthers;
	}

	private void AddSnapshotScore(InteractionObjectPair iop, string tradeoff, string targetObject)
	{
	}

	public void AddSnapshotScore(InteractionObjectPair iop, ScoreDebugInfo tradeoffScore)
	{
	}

	private bool ConsiderPerformingReaction(InteractionInstance reaction, bool requiresScoring)
	{
		if (reaction != null)
		{
			foreach (InteractionInstance interaction in mActor.InteractionQueue.InteractionList)
			{
				if (reaction.Target == interaction.Target && reaction.InteractionDefinition == interaction.InteractionDefinition)
				{
					return false;
				}
			}
			if (!reaction.Test())
			{
				return false;
			}
			bool flag = false;
			InteractionInstance currentInteraction = mActor.InteractionQueue.GetCurrentInteraction();
			if (currentInteraction != null)
			{
				if (!requiresScoring)
				{
					flag = true;
				}
				else if (currentInteraction.GetPriority().Level <= InteractionPriorityLevel.Autonomous && reaction.ScoreIsConsiderablyHigher(currentInteraction.GetPriority().Value))
				{
					flag = true;
				}
			}
			else
			{
				flag = true;
			}
			if (flag)
			{
				PerformInteraction(reaction, isReaction: true);
				return true;
			}
		}
		return false;
	}

	private bool ConsiderPerformingAutonomousAction(InteractionInstance bestInteraction)
	{
		if (bestInteraction != null)
		{
			InteractionInstance headInteraction = mActor.InteractionQueue.GetHeadInteraction();
			if (headInteraction == null)
			{
				PerformInteraction(bestInteraction, isReaction: false);
				return true;
			}
			if (headInteraction.Autonomous && headInteraction.GetPriority().Level <= InteractionPriorityLevel.Autonomous && bestInteraction.ScoreIsConsiderablyHigher(headInteraction.GetPriority().Value))
			{
				if (headInteraction.GetPriority().Value == 0f)
				{
					PerformInteraction(bestInteraction, isReaction: false);
					return true;
				}
				float timeSinceInteractionQueueBecameEmpty = TimeSinceInteractionQueueBecameEmpty;
				double num = 1.0 - Math.Exp((0f - InterruptabilityFactor) * timeSinceInteractionQueueBecameEmpty * bestInteraction.GetPriority().Value / headInteraction.GetPriority().Value);
				double num2 = RandomGen.NextDouble();
				if (num2 < num)
				{
					PerformInteraction(bestInteraction, isReaction: false);
					return true;
				}
			}
		}
		return false;
	}

	private void PerformInteraction(InteractionInstance interactionInstance, bool isReaction)
	{
		mInteractionScorer.AddSnapshot();
		if (interactionInstance is IImmediateInteraction)
		{
			Simulator.AddObject(new ImmediateInteractionTask(mActor, interactionInstance));
		}
		else if (isReaction)
		{
			mActor.InterruptWithNewInteraction(interactionInstance);
		}
		else
		{
			UseThisInteraction(interactionInstance);
		}
	}

	private void UseThisInteraction(InteractionInstance bestInteraction)
	{
		mActor.InteractionQueue.Add(bestInteraction);
	}

	private void AddDecisionSnapshot()
	{
	}

	private InteractionInstance FindBestAction(CommodityKind c, bool metaAutonomy)
	{
		ClearScoring();
		mHasBeenScored = InteractionCheckTable.Allocate();
		AddDecisionSnapshot();
		ScoreInteractionsOnObjects(c, metaAutonomy);
		InteractionInstance result = AssignProbabilitiesAndChooseInteraction();
		ClearScoring();
		LiveDragHelperModel.ClearCachedTopDraggedObject();
		return result;
	}

	private List<InteractionInstance> FindActions(CommodityKind c, bool metaAutonomy, int numToFind)
	{
		ClearScoring();
		mHasBeenScored = InteractionCheckTable.Allocate();
		AddDecisionSnapshot();
		mBestScores.AllowZeroScore = true;
		ScoreInteractionsOnObjects(c, metaAutonomy);
		mBestScores.AllowZeroScore = false;
		List<InteractionCandidate> list = mBestScores.ChooseInteractions(numToFind);
		List<InteractionInstance> list2 = new List<InteractionInstance>();
		foreach (InteractionCandidate item in list)
		{
			GetCreationParameters(item.InteractionObjectPair, item.InteractionScore, out var creationParams, InteractionPriorityLevel.Autonomous);
			list2.Add(item.CreateInstance(ref creationParams));
		}
		ClearScoring();
		return list2;
	}

	private YieldResult ScoreInteractionsOnObjects(CommodityKind c, bool metaAutonomy)
	{
		YieldResult result = YieldResult.Continue;
		mUseCachedValues = true;
		try
		{
			CacheValuesToOptimizeTestFunctions(mActor);
			if (ShouldRunLocalAutonomy)
			{
				ScoreInteractionsForLocalAutonomy(c);
			}
			if (metaAutonomy)
			{
				result = ScoreInteractionsForMetaAutonomy(c);
			}
		}
		finally
		{
			mUseCachedValues = false;
		}
		return result;
	}

	private void CacheValuesToOptimizeTestFunctions(IGameObject obj)
	{
		IsOnFire = FirefighterSituation.IsSimOnFire(mActor);
		BabyIsComing = mActor.BuffManager.HasElement(BuffNames.BabyIsComing);
		IsNeat = mActor.TraitManager.HasElement(TraitNames.Neat);
		IsGuestAtAParty = Party.IsGuestAtAParty(mActor);
		ActorsGroupSituation = mActor.GetSituationOfType<GroupingSituation>();
		IsActorScubaDiving = mActor.Posture is ScubaDiving;
		Lot lot = obj?.LotCurrent;
		if (lot != null && lot.IsFireOnLot())
		{
			IsFireOnLot = lot.FireManager.IsSimNearSource(mActor);
		}
		else
		{
			IsFireOnLot = false;
		}
		IsActorInTombRoom = TombRoomManager.IsObjectInATombRoom(mActor);
		CachedSimHouseholdMembers = ((PlumbBob.SelectedActor != null) ? PlumbBob.SelectedActor.SimDescription.HouseholdMembers : null);
	}

	public void UpdateCacheIfNeeded(IGameObject obj)
	{
		if (!mUseCachedValues)
		{
			CacheValuesToOptimizeTestFunctions(obj);
		}
	}

	public bool IsCacheActive()
	{
		return mUseCachedValues;
	}

	private void ScoreInteractionsForLocalAutonomy(CommodityKind c)
	{
		Lot lot = mActor.LotCurrent;
		if (mOverriddenLocalAutonomyLot != null)
		{
			lot = mOverriddenLocalAutonomyLot;
		}
		else if (lot.IsWorldLot)
		{
			lot = FindClosestLotForLocalAutonomy();
		}
		if (lot != null)
		{
			ScoreInteractions(lot.Map, c);
			ScoreInteractions(mActor.SimCommodityInteractionMap, c);
			if (!lot.IsWorldLot || mOverriddenLocalAutonomyLot != null)
			{
				Sim[] objects = lot.GetObjects<Sim>();
				Sim[] array = objects;
				foreach (Sim sim in array)
				{
					if (sim != mActor)
					{
						ScoreInteractions(sim.SimCommodityInteractionMap, c);
					}
				}
			}
		}
		bool flag = true;
		if (mActor.IsNPC && mActor.LotCurrent.IsWorldLot)
		{
			flag = false;
		}
		if (flag)
		{
			ScoreInteractions(mActor.Inventory.CommodityInteractionMap, c);
		}
		if (c == CommodityKind.None)
		{
			ScoreInteractionsForSituations();
		}
		if (c == CommodityKind.None || c == CommodityKind.AlienBrainPower || mForceScoreSoloInteractions)
		{
			ScoreSoloSimInteractions(c);
		}
	}

	private Lot FindClosestLotForLocalAutonomy()
	{
		Lot result = null;
		float num = float.MaxValue;
		List<IMetaObject> list = new List<IMetaObject>(sPublicMetaObjects);
		list.AddRange(mLotsKnownAbout);
		foreach (IMetaObject item in list)
		{
			if (item is Lot lot)
			{
				float distanceToObject = mActor.GetDistanceToObject(lot);
				if (distanceToObject < kDistanceThresholdForClosestLot && distanceToObject < num)
				{
					num = distanceToObject;
					result = lot;
				}
			}
		}
		return result;
	}

	private void ScoreSoloSimInteractions(CommodityKind c)
	{
		foreach (InteractionObjectPair soloInteraction in mActor.SoloInteractions)
		{
			if (c == CommodityKind.None || (soloInteraction.Tradeoff != null && soloInteraction.Tradeoff.SatisfiesCommodity(c)))
			{
				CalculateScoreAndAddToCandidates(soloInteraction);
			}
		}
	}

	private void ScoreInteractionsForSituations()
	{
		foreach (Situation situation in mSituationComponent.Situations)
		{
			foreach (Sim simsWithInteraction in situation.SimsWithInteractions)
			{
				if (simsWithInteraction.HasBeenDestroyed)
				{
					continue;
				}
				List<InteractionObjectPair> situationSpecificInteractionsForActor = simsWithInteraction.GetSituationSpecificInteractionsForActor(mActor);
				if (situationSpecificInteractionsForActor == null)
				{
					continue;
				}
				foreach (InteractionObjectPair item in situationSpecificInteractionsForActor)
				{
					CalculateScoreAndAddToCandidates(item);
				}
			}
		}
	}

	private bool CanRunFullMetaAutonomy()
	{
		return AutonomyRestrictions.IsMetaAutonomyEnabled(mActor);
	}

	private bool CanRunAnyMetaAutonomy()
	{
		if (!AllowedToRunMetaAutonomy)
		{
			return false;
		}
		if (AutonomyDisabled)
		{
			return false;
		}
		if (mActor.IsSimInSituationWhichRulesOutMetaAutonomy)
		{
			return false;
		}
		return true;
	}

	private YieldResult ScoreInteractionsForMetaAutonomy(CommodityKind c)
	{
		YieldResult result = YieldResult.Continue;
		if (CanRunAnyMetaAutonomy())
		{
			Sim.CalculateNumSimsAtHomeOrGoingHome();
			int num = 0;
			sUpdateTimer.Restart();
			if (CanRunFullMetaAutonomy())
			{
				List<IMetaObject> list = new List<IMetaObject>(sPublicMetaObjects);
				list.AddRange(mLotsKnownAbout);
				foreach (IMetaObject item in list)
				{
					if (item.HasBeenDestroyed)
					{
						continue;
					}
					ScoreInteractionsForMetaObject(item, c);
					num++;
					if (!IsRunningAutonomyForInspectionWindow && num % 5 == 0 && sUpdateTimer.GetElapsedTimeFloat() > 1f)
					{
						if ((result = YieldIfPossible()) != YieldResult.Continue)
						{
							return result;
						}
						sUpdateTimer.Restart();
					}
				}
			}
			ConsiderBringingToddlersInside();
			ConsiderBringingPetsInside();
			if (CanRunLocalAutonomy())
			{
				if (mActor.LotCurrent != null)
				{
					ScoreInteractionsForMetaObject(mActor.LotCurrent, c);
					num++;
					if (!IsRunningAutonomyForInspectionWindow && num % 5 == 0 && sUpdateTimer.GetElapsedTimeFloat() > 1f)
					{
						if ((result = YieldIfPossible()) != YieldResult.Continue)
						{
							return result;
						}
						sUpdateTimer.Restart();
					}
				}
				if (mActor.LotCurrent != mActor.LotHome && mActor.LotHome != null)
				{
					ScoreInteractionsForMetaObject(mActor.LotHome, c);
					num++;
					if (!IsRunningAutonomyForInspectionWindow && num % 5 == 0 && sUpdateTimer.GetElapsedTimeFloat() > 1f)
					{
						if ((result = YieldIfPossible()) != YieldResult.Continue)
						{
							return result;
						}
						sUpdateTimer.Restart();
					}
				}
				if (mActor.CareerLocation != null)
				{
					ScoreInteractionsForMetaObject(mActor.CareerLocation, c);
					num++;
					if (!IsRunningAutonomyForInspectionWindow && num % 5 == 0 && sUpdateTimer.GetElapsedTimeFloat() > 1f)
					{
						if ((result = YieldIfPossible()) != YieldResult.Continue)
						{
							return result;
						}
						sUpdateTimer.Restart();
					}
				}
				if (mActor.LotHome != mOldLotHome)
				{
					mOldLotHome = mActor.LotHome;
					if (mActor.LotHome != null)
					{
						mMetaInteractionGoHome = new InteractionObjectPair(GoHome.Singleton, mActor.LotHome);
						mMetaInteractionStayHome = new InteractionObjectPair(StayHome.Singleton, mActor.LotHome);
						mMetaInteractionGoOutToYard = new InteractionObjectPair(GoOutToYard.Singleton, mActor.LotHome);
					}
					else
					{
						mMetaInteractionGoHome = new InteractionObjectPair(Sim.GoToVirtualHomeMeta.Singleton, LotManager.GetWorldLot());
					}
				}
				else if (mMetaInteractionGoHome == null)
				{
					mMetaInteractionGoHome = new InteractionObjectPair(Sim.GoToVirtualHomeMeta.Singleton, LotManager.GetWorldLot());
				}
				CalculateScoreAndAddToCandidates(mMetaInteractionGoHome);
				if (mActor.LotHome != null)
				{
					CalculateScoreAndAddToCandidates(mMetaInteractionStayHome);
					CalculateScoreAndAddToCandidates(mMetaInteractionGoOutToYard);
				}
			}
		}
		return result;
	}

	private void ScoreInteractionsForMetaObject(IMetaObject metaObject, CommodityKind c)
	{
		ArrayList metaAds = metaObject.MetaAds;
		for (int i = 0; i < metaAds.Count; i++)
		{
			InteractionObjectPair interactionObjectPair = metaAds[i] as InteractionObjectPair;
			if (interactionObjectPair.Tradeoff != null)
			{
				bool flag = c == CommodityKind.None || interactionObjectPair.Tradeoff.SatisfiesCommodity(c);
				if (!flag && interactionObjectPair.InteractionDefinition is IMetaInteractionDefinition metaInteractionDefinition)
				{
					flag = metaInteractionDefinition.MetaAdSatisfiesCommodity(interactionObjectPair.Target as Lot, c);
				}
				if (flag)
				{
					CalculateScoreAndAddToCandidates(interactionObjectPair);
				}
			}
		}
	}

	public static float GetDesiredNumSimsForMetaObject(IMetaObject venue, MetaAutonomyTuning tuning, float hours24)
	{
		return GetDesiredNumSimsForMetaObject(venue, tuning, hours24, bConsiderPlayersCommunityLotPreference: false);
	}

	public static float GetDesiredNumSimsForMetaObject(IMetaObject venue, MetaAutonomyTuning tuning, float hours24, bool bConsiderPlayersCommunityLotPreference)
	{
		if (tuning != null)
		{
			float num = tuning.DesiredNumSims(venue, hours24, bConsiderPlayersCommunityLotPreference);
			int count = LotManager.Actors.Count;
			float num2 = Math.Min(1f, (float)count / MetaAutonomyManager.GetTotalSimsRequired(hours24));
			return num * num2;
		}
		return 0f;
	}

	public static float ScoreMetaObject(float randomChanceThatChangesOnceADay, float currentNumSims, float desiredNumSims, float intensity)
	{
		if (currentNumSims >= desiredNumSims)
		{
			return 0f;
		}
		float num = desiredNumSims - currentNumSims;
		if (num < 1f)
		{
			if (num > randomChanceThatChangesOnceADay)
			{
				return intensity;
			}
			return 0f;
		}
		float num2 = (desiredNumSims - currentNumSims) / desiredNumSims;
		return num2 * intensity;
	}

	private bool ShouldPerformMetaAutonomy()
	{
		return true;
	}

	public void AddLotKnownAbout(Lot lot)
	{
		if (lot != null)
		{
			ulong lotId = lot.LotId;
			if (!mLotIDsKnownAbout.Contains(lotId))
			{
				mLotsKnownAbout.Add(lot);
				mLotIDsKnownAbout.Add(lotId);
			}
		}
	}

	public static void AddPublicMetaObject(IMetaObject metaObject)
	{
		if (!sPublicMetaObjects.Contains(metaObject))
		{
			sPublicMetaObjects.Add(metaObject);
		}
	}

	public static void InitializeStatics()
	{
		Sim.sMotiveVersionNumber = 0;
	}

	public static void ClearStatics()
	{
		sPublicMetaObjects.Clear();
	}

	public static void RemovePublicMetaObject(IMetaObject metaObject)
	{
		sPublicMetaObjects.Remove(metaObject);
	}

	public void IncrementAutonomyDisabled()
	{
		mAutonomyDisabledCount++;
	}

	public void DecrementAutonomyDisabled()
	{
		if (mAutonomyDisabledCount > 0)
		{
			mAutonomyDisabledCount--;
		}
	}

	private static InteractionFlags GetDefaultSearchFlags(AutonomySearchType searchType)
	{
		return searchType switch
		{
			AutonomySearchType.None => InteractionFlags.None, 
			AutonomySearchType.PieMenuChoices => InteractionFlags.UserDirected, 
			_ => InteractionFlags.Autonomous, 
		};
	}

	private void SetSearchType(AutonomySearchType searchType)
	{
		SetSearchType(searchType, GetDefaultSearchFlags(searchType));
	}

	private void SetSearchType(AutonomySearchType searchType, InteractionFlags flags)
	{
		if ((int)mCurrentSearchType <= 1)
		{
			if (mCurrentSearchType == AutonomySearchType.Autonomy)
			{
				mAutonomySearchWasInterrupted = true;
			}
			mCurrentSearchType = searchType;
			mCurrentSearchFlags = flags;
		}
	}

	private void ClearSearchType(AutonomySearchType searchType)
	{
		if (searchType == mCurrentSearchType)
		{
			if (mAutonomySearchWasInterrupted)
			{
				mCurrentSearchType = AutonomySearchType.Autonomy;
			}
			else
			{
				mCurrentSearchType = AutonomySearchType.None;
			}
			mCurrentSearchFlags = GetDefaultSearchFlags(mCurrentSearchType);
		}
	}

	public void OnReset()
	{
		if ((int)CurrentSearchType > 1)
		{
			ClearSearchType(CurrentSearchType);
		}
	}

	public InteractionFlags GetInteractionFlagsForCurrentSearch()
	{
		InteractionFlags defaultSearchFlags = mCurrentSearchFlags;
		if (mCurrentSearchType == AutonomySearchType.None)
		{
			defaultSearchFlags = GetDefaultSearchFlags(AutonomySearchType.Autonomy);
		}
		return defaultSearchFlags;
	}

	private YieldResult YieldIfPossible()
	{
		if (CurrentSearchType != AutonomySearchType.Autonomy)
		{
			return YieldResult.Continue;
		}
		if (Simulator.CheckYieldingContext(shouldThrowException: false))
		{
			Simulator.Sleep(0u);
		}
		if (mAutonomySearchWasInterrupted)
		{
			mAutonomySearchWasInterrupted = false;
			return YieldResult.SearchInterrupted;
		}
		if (mActor.HasBeenDestroyed)
		{
			return YieldResult.ActorDestroyed;
		}
		return YieldResult.Continue;
	}

	public static void Assert(bool exp, string e)
	{
	}

	public static void AssertFail(string e)
	{
	}

	public InteractionTestResult CheckAvailability(bool autonomous, Availability availability, InteractionObjectPair iop)
	{
		CASAGSAvailabilityFlags cASAGSAvailabilityFlags = CASUtils.CASAGSAvailabilityFlagsFromCASAgeGenderFlags(mActor.SimDescription.Age | mActor.SimDescription.Species);
		if ((cASAGSAvailabilityFlags & availability.AgeSpeciesAvailabilityFlags) != cASAGSAvailabilityFlags)
		{
			return InteractionTestResult.Tuning_Age;
		}
		if (availability.WorldRestrictionType == WorldRestrictionType.Allow)
		{
			if (!availability.WorldRestrictionWorldTypes.Contains(GameUtils.GetCurrentWorldType()) && !availability.WorldRestrictionWorldNames.Contains(GameUtils.GetCurrentWorld()))
			{
				return InteractionTestResult.Tuning_World;
			}
		}
		else if (availability.WorldRestrictionType == WorldRestrictionType.Disallow && (availability.WorldRestrictionWorldTypes.Contains(GameUtils.GetCurrentWorldType()) || availability.WorldRestrictionWorldNames.Contains(GameUtils.GetCurrentWorld())))
		{
			return InteractionTestResult.Tuning_World;
		}
		if (availability.MotiveThresholdType != CommodityKind.None)
		{
			float value = Motives.GetValue(availability.MotiveThresholdType);
			if (availability.HasFlags(Availability.FlagField.MotiveBelowCheck))
			{
				if (value > availability.MotiveThresholdValue)
				{
					return InteractionTestResult.Tuning_MotiveTooHigh;
				}
			}
			else if (value < availability.MotiveThresholdValue)
			{
				return InteractionTestResult.Tuning_MotiveTooLow;
			}
		}
		if ((autonomous || mActor.SimDescription.IsEP11Bot) && availability.ExcludingTraits != null)
		{
			foreach (TraitNames excludingTrait in availability.ExcludingTraits)
			{
				if (mActor.TraitManager.HasElement(excludingTrait))
				{
					return InteractionTestResult.Tuning_HasTrait;
				}
			}
		}
		if (availability.RequiredTraits != null)
		{
			bool flag = mActor.HasTrait(TraitNames.RobotHiddenTrait);
			bool flag2 = false;
			bool flag3 = false;
			foreach (TraitNames requiredTrait in availability.RequiredTraits)
			{
				bool flag4 = ActionData.IsBotSpecificTrait(requiredTrait);
				if (flag4 && flag)
				{
					flag3 |= mActor.TraitManager.HasElement(requiredTrait);
				}
				else if (!flag4 && !flag)
				{
					flag2 = true;
					flag3 |= mActor.TraitManager.HasElement(requiredTrait);
				}
			}
			if ((flag2 || flag) && !flag3)
			{
				return InteractionTestResult.Tuning_MissingTrait;
			}
		}
		if (availability.SkillThresholdType != SkillNames.None && mActor.SkillManager.GetSkillLevel(availability.SkillThresholdType) < availability.SkillThresholdValue)
		{
			return InteractionTestResult.Tuning_SkillTooLow;
		}
		if (availability.CareerThresholdType != OccupationNames.Undefined)
		{
			bool flag5 = true;
			if (availability.HasFlags(Availability.FlagField.IncludePastCareers) && mActor.CareerManager.PreviouslySatisfied(availability.CareerThresholdType, availability.CareerThresholdValue))
			{
				flag5 = false;
			}
			if (flag5)
			{
				if (mActor.Occupation == null)
				{
					return InteractionTestResult.Tuning_NoCareer;
				}
				if (mActor.Occupation.Guid != availability.CareerThresholdType)
				{
					return InteractionTestResult.Tuning_WrongCareer;
				}
				if (mActor.Occupation.HighestLevelAchieved < availability.CareerThresholdValue)
				{
					return InteractionTestResult.Tuning_CareerLevelTooLow;
				}
			}
		}
		if (availability.ExcludingBuffs != null)
		{
			foreach (BuffNames excludingBuff in availability.ExcludingBuffs)
			{
				if (mActor.BuffManager.HasElement(excludingBuff))
				{
					return InteractionTestResult.Tuning_HasBuff;
				}
			}
		}
		if (availability.RequiredBuffs != null)
		{
			bool flag6 = false;
			foreach (BuffNames requiredBuff in availability.RequiredBuffs)
			{
				if (mActor.BuffManager.HasElement(requiredBuff))
				{
					flag6 = true;
					break;
				}
			}
			if (!flag6)
			{
				return InteractionTestResult.Tuning_MissingBuff;
			}
		}
		Lot lot = iop.Target.GetOwnerLot();
		if (iop.InteractionDefinition is ISoloInteractionDefinition)
		{
			lot = mActor.LotCurrent;
		}
		DaycareSituation daycareSituationForSim = DaycareSituation.GetDaycareSituationForSim(mActor);
		if ((lot == null || !lot.IsResidentialOwnedBy(Actor)) && (daycareSituationForSim == null || daycareSituationForSim.Lot != lot) && !CheckAvailabilityOnLot(iop, availability, iop.Target.LotCurrent, autonomous))
		{
			return InteractionTestResult.Tuning_LotAvailability;
		}
		if (availability.HasFlags(Availability.FlagField.DisallowedFromInventory) && mActor.Inventory.Contains(iop.Target))
		{
			return InteractionTestResult.Tuning_InInventory;
		}
		if (CurrentSearchType != AutonomySearchType.PostureTransition && autonomous && !availability.HasFlags(Availability.FlagField.AllowInTombRoomAutonomous) && (IsActorInTombRoom || TombRoomManager.IsObjectInATombRoom(iop.Target)))
		{
			return InteractionTestResult.Tuning_AutonomousDisableInTombRoom;
		}
		switch (availability.MoodThresholdType)
		{
		case MoodThresholdType.TrueOnlyIfMoodAboveBad:
			if ((float)mActor.MoodManager.MoodValue < MoodManager.MoodStrongNegativeValue)
			{
				return InteractionTestResult.Tuning_MoodIsBad;
			}
			break;
		case MoodThresholdType.TrueOnlyIfMoodBelowBad:
			if ((float)mActor.MoodManager.MoodValue > MoodManager.MoodStrongNegativeValue)
			{
				return InteractionTestResult.Tuning_MoodIsNotBad;
			}
			break;
		case MoodThresholdType.TrueOnlyIfMoodAboveThreshold:
			if ((float)mActor.MoodManager.MoodValue < availability.MoodThresholdValue)
			{
				return InteractionTestResult.Tuning_MoodTooLow;
			}
			break;
		case MoodThresholdType.TrueOnlyIfMoodBelowThreshold:
			if ((float)mActor.MoodManager.MoodValue > availability.MoodThresholdValue)
			{
				return InteractionTestResult.Tuning_MoodTooHigh;
			}
			break;
		}
		if (availability.OccultRestrictionType != OccultRestrictionType.Ignore)
		{
			if (availability.HasFlags(Availability.FlagField.OccultRestrictionsHumanDisallowed) && mActor.CurrentOccultType == OccultTypes.None && availability.OccultRestrictionType == OccultRestrictionType.Inclusive)
			{
				return InteractionTestResult.Tuning_OccultTypeNotAllowed;
			}
			if (!availability.HasFlags(Availability.FlagField.OccultRestrictionsHumanDisallowed) && mActor.CurrentOccultType == OccultTypes.None && availability.OccultRestrictionType == OccultRestrictionType.Exclusive)
			{
				return InteractionTestResult.Tuning_OccultTypeNotAllowed;
			}
			if ((availability.OccultRestrictions ^ (availability.OccultRestrictions | mActor.OccultManager.CurrentOccultTypes)) != OccultTypes.None && availability.OccultRestrictionType == OccultRestrictionType.Inclusive)
			{
				return InteractionTestResult.Tuning_OccultTypeNotAllowed;
			}
			if ((availability.OccultRestrictions & mActor.OccultManager.CurrentOccultTypes) != OccultTypes.None && availability.OccultRestrictionType == OccultRestrictionType.Exclusive)
			{
				return InteractionTestResult.Tuning_OccultTypeNotAllowed;
			}
		}
		return InteractionTestResult.Pass;
	}

	private bool CheckAvailabilityOnLot(InteractionObjectPair iop, Availability availability, Lot lot, bool autonomous)
	{
		if (lot != null)
		{
			if (lot.IsCommunityLot && iop.Target.Level != int.MaxValue && (iop.Target.Level != 0 || !iop.Target.IsOutside) && !lot.IsOpenVenue() && !(iop.InteractionDefinition is IAllowedOnClosedVenues))
			{
				return false;
			}
			InteractionDefinition interactionDefinition = iop.InteractionDefinition;
			if (autonomous && !availability.HasFlags(Availability.FlagField.AllowEvenIfNotAllowedInRoomAutonomous) && !(interactionDefinition is IIgnoreIsAllowedInRoomCheck))
			{
				Sim sim = mActor;
				int roomId = iop.Target.RoomId;
				ulong lotId = lot.LotId;
				if (interactionDefinition is IUseTargetForAutonomousIsAllowedInRoomCheck && iop.Target is Sim sim2)
				{
					sim = sim2;
					roomId = mActor.RoomId;
					lotId = mActor.LotCurrent.LotId;
				}
				if (!sim.IsAllowedInRoom(lotId, roomId))
				{
					return false;
				}
			}
			if (mActor.IsStray && !mActor.IsGreetedOnLot(lot) && iop.Target.RoomId != 0)
			{
				return false;
			}
			if (lot.LotId != ulong.MaxValue && lot != mActor.LotHome)
			{
				if (availability.HasFlags(Availability.FlagField.AllowOnAllLots))
				{
					return true;
				}
				if (autonomous)
				{
					if (availability.HasFlags(Availability.FlagField.AllowNonGreetedSimsIfObjectOutsideAutonomous) && iop.Target.IsOutside)
					{
						return true;
					}
				}
				else if (availability.HasFlags(Availability.FlagField.AllowNonGreetedSimsIfObjectOutsideUserDirected) && iop.Target.IsOutside)
				{
					return true;
				}
				if (availability.HasFlags(Availability.FlagField.AllowGreetedSims))
				{
					if (mActor.Household != null && lot.IsResidentialLot && mActor.IsGreetedOnLot(lot))
					{
						return true;
					}
					if (iop.Target.IsInPublicResidentialRoom)
					{
						return true;
					}
				}
				if (availability.HasFlags(Availability.FlagField.AllowOnCommunityLots) && lot != null && lot.IsCommunityLot)
				{
					return true;
				}
				if (mActor.LotCurrent == lot && !mActor.IsOutside && !mActor.IsInPublicResidentialRoom)
				{
					return true;
				}
				return false;
			}
		}
		return true;
	}

	public bool CheckAvailabilityOnLot(InteractionObjectPair iop, Lot lot, bool isAutonomous)
	{
		if (iop.Tuning == null)
		{
			return true;
		}
		return CheckAvailabilityOnLot(iop, iop.Tuning.Availability, lot, isAutonomous);
	}

	public InteractionTestResult CheckAvailabilityTooltip(InteractionDefinition definition, IGameObject target, Availability availability, InteractionInstanceParameters parameters, Tradeoff tradeoff, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
	{
		if (SeasonsManager.Enabled && target is IDisallowInteractionsInHeavySnow && SeasonsManager.CurrentSnowLevel == SnowLevel.Deep && !SeasonsManager.IsShelteredFromPrecipitation(target))
		{
			greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(Sim.LocalizeString(false, "InteractionDisabledHeavySnow"));
			return InteractionTestResult.Special_HeavySnow;
		}
		if (availability.SnowLevelValue != 0)
		{
			SnowLevel snowLevel = SnowLevel.None;
			if (SeasonsManager.Enabled)
			{
				Vector3 mPoint = parameters.Hit.mPoint;
				if (mPoint != Vector3.Empty && mPoint != Vector3.Invalid && mPoint != Vector3.OutOfWorld)
				{
					if (!SeasonsManager.IsShelteredFromPrecipitation(mPoint))
					{
						snowLevel = SeasonsManager.CurrentSnowLevel;
					}
				}
				else if (!SeasonsManager.IsShelteredFromPrecipitation(target))
				{
					snowLevel = SeasonsManager.CurrentSnowLevel;
				}
			}
			SnowLevel snowLevel2 = (SnowLevel)Math.Abs(availability.SnowLevelValue);
			bool flag = true;
			if (availability.SnowLevelValue > 0)
			{
				if (snowLevel < snowLevel2)
				{
					if (snowLevel != SnowLevel.None)
					{
						greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(Sim.LocalizeString(false, "InteractionDisabledSnowLevelTooThin"));
					}
					flag = false;
				}
			}
			else if (snowLevel >= snowLevel2)
			{
				if (snowLevel != SnowLevel.None)
				{
					greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(Sim.LocalizeString(false, "InteractionDisabledSnowLevelTooThick"));
				}
				flag = false;
			}
			if (!flag)
			{
				return InteractionTestResult.Tuning_SnowLevel;
			}
		}
		if (tradeoff.StressExit && (Actor.InteractionQueue.Count == 0 || (Actor.InteractionQueue.GetHeadInteraction().InteractionObjectPair.Tradeoff != null && Actor.InteractionQueue.GetHeadInteraction().InteractionObjectPair.Tradeoff.StressExit)) && (!IsNeat || !(definition is CleanableComponent.ICleaningInteractionDefinition)) && (mActor.MoodManager.StressInteractionTest(ref greyedOutTooltipCallback) || mActor.Motives.StressInteractionTest(ref greyedOutTooltipCallback, tradeoff)))
		{
			return InteractionTestResult.Tuning_TooStressed;
		}
		if (availability.HasFlags(Availability.FlagField.DisallowedIfPregnant) && mActor.SimDescription.IsVisuallyPregnant)
		{
			greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(Localization.LocalizeString("Gameplay/Actors/Sim:PregnantFailure"));
			return InteractionTestResult.Tuning_Pregnant;
		}
		return InteractionTestResult.Pass;
	}

	public static ScoringFunctionDelegate GetScoringFunction(string functionName)
	{
		if (functionName != "" && sScoringFunctions.TryGetValue(functionName, out var value))
		{
			return value;
		}
		return null;
	}

	public static void FindAllScoringFunctions()
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		Assembly[] array = assemblies;
		foreach (Assembly assembly in array)
		{
			if (assembly.GetCustomAttributes(typeof(TunableAttribute), inherit: true).Length == 0)
			{
				continue;
			}
			AssemblyName assemblyName = new AssemblyName(assembly.FullName);
			string name = assemblyName.Name;
			Type[] array2 = null;
			try
			{
				array2 = assembly.GetTypes();
			}
			catch (Exception)
			{
				throw new ApplicationException("FindAllScoringFunctions: GetTypes failed for '" + name + "' - this assembly may be dependent on another that was not loaded");
			}
			Type[] array3 = array2;
			foreach (Type type in array3)
			{
				MethodInfo[] methods = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				MethodInfo[] array4 = methods;
				foreach (MethodInfo methodInfo in array4)
				{
					if (methodInfo.GetCustomAttributes(typeof(ScoringFunctionAttribute), inherit: true).Length > 0)
					{
						string name2 = methodInfo.Name;
						ScoringFunctionDelegate value = null;
						try
						{
							Delegate obj = Delegate.CreateDelegate(typeof(ScoringFunctionDelegate), methodInfo);
							value = obj as ScoringFunctionDelegate;
						}
						catch
						{
						}
						sScoringFunctions[name2] = value;
					}
				}
			}
		}
	}

	[ScoringFunction]
	public static float HomeworkScoringFunction(Sim actor, InteractionObjectPair iop)
	{
		float num = 1f;
		if (actor.IsOutside)
		{
			num *= kHomeworkScoringMultiplierWhenOutside;
		}
		if (actor.BuffManager.HasElement(BuffNames.Admonished))
		{
			num *= kHomeworkScoringMultiplierWhenAdmonished;
		}
		return 1f;
	}

	[ScoringFunction]
	public static float HowMuchFunIsDancing(Sim actor, InteractionObjectPair iop)
	{
		float num = 1f;
		if (iop.Target is IDanceable danceable)
		{
			num *= danceable.GetDanceMotiveMultiplier();
		}
		if (actor.TraitManager.HasElement(TraitNames.PartyAnimal) || actor.BuffManager.HasElement(BuffNames.Blizzard))
		{
			return num;
		}
		if (Party.GetPartyIAmGuestAt(actor) != null)
		{
			return num;
		}
		return 0.1f * num;
	}

	public static float SittingOnChairMultiplier(GameObject chair, Sim actor)
	{
		float num = 1f;
		float num2 = 1f;
		foreach (Sim reference in chair.ReferenceList)
		{
			float num3 = actor.SocialComponent.SocializeWithMultiplier(reference, Relationship.Get(actor, reference, createIfNone: false));
			num += 2f * num3;
			num2 += 1f;
		}
		foreach (Sim item in chair.ActorsUsingMe)
		{
			float num4 = actor.SocialComponent.SocializeWithMultiplier(item, Relationship.Get(actor, item, createIfNone: false));
			num += 2f * num4;
			num2 += 1f;
		}
		return num / num2;
	}

	public static float GetScoreIncreaseForPeopleIKnow(Sim actor, Sim sim)
	{
		if (actor == sim)
		{
			return 0f;
		}
		float num = 0f;
		if (sim.Household == actor.Household)
		{
			num += (float)LTRData.Get(LongTermRelationshipTypes.Friend).Score;
		}
		Relationship relationship = Relationship.Get(actor, sim, createIfNone: false);
		if (relationship != null && relationship.LTR.CurrentLTR != LongTermRelationshipTypes.Acquaintance)
		{
			float num2 = LTRData.Get(relationship.LTR.CurrentLTR).Score;
			num2 += relationship.LTR.Liking;
			num += num2;
		}
		num = Math.Min(100f, num);
		return num * kAutonomyLTRToScoreMultiplier;
	}

	public void UpdateMotivesWhenTuningsChange()
	{
		InteractionScorer.UpdateDesiresWhenTuningsChange();
		Motives.UpdateWhenTuningsChange();
	}

	public void RecreateAllMotives()
	{
		while (InteractionScorer.mDesires.Count > 0)
		{
			Desire d = (Desire)InteractionScorer.mDesires[0];
			InteractionScorer.RemoveDesire(d);
		}
		mMotives = new Motives(mActor, mInteractionScorer);
		Motives.CreateMotives(mActor, InteractionScorer);
	}

	private void SetTraitHeadline(TraitNames trait)
	{
		VisualEffect visualEffect = VisualEffect.Create("traitSplash");
		Actor.ParentHeadlineFx(visualEffect);
		Trait traitFromDictionary = TraitManager.GetTraitFromDictionary(trait);
		string effectHeadlineTextureOverride = traitFromDictionary.TraitName(Actor);
		visualEffect.SetEffectHeadlineTextureOverride(effectHeadlineTextureOverride);
		visualEffect.SubmitOneShotEffect(VisualEffect.TransitionType.SoftTransition);
	}

	public void AssignTraitDeterminingLastDecision(InteractionObjectPair iop)
	{
		if (Actor.IsSelectable)
		{
			AssignDeterminingTraitBasedOnOutputs(iop);
			if (iop.InteractionDefinition is IAssignsTraitDeterminingLastDecision assignsTraitDeterminingLastDecision)
			{
				assignsTraitDeterminingLastDecision.AssignTraitDeterminingLastDecision(Actor, iop.Target as Sim);
			}
		}
	}

	private void AssignDeterminingTraitBasedOnOutputs(InteractionObjectPair iop)
	{
		if (iop.Tradeoff == null)
		{
			return;
		}
		float num = 0f;
		TraitNames traitNames = TraitNames.Unknown;
		foreach (CommodityChange mOutput in iop.Tradeoff.mOutputs)
		{
			TraitNames traitFromCommodity = Trait.GetTraitFromCommodity(mOutput.Commodity);
			if (traitFromCommodity != TraitNames.Unknown)
			{
				float num2 = InteractionScorer.ScoreCommodityChange(mOutput, TradeoffSide.kOutput);
				if (num2 > num)
				{
					traitNames = traitFromCommodity;
					num = num2;
				}
			}
		}
		if (traitNames != TraitNames.Unknown)
		{
			TryToSetTraitToDisplay(traitNames);
		}
	}

	public void SetRandomTraitToDisplay()
	{
		Trait randomElement = mActor.TraitManager.GetRandomElement();
		if (randomElement != null)
		{
			TryToSetTraitToDisplay(randomElement.Guid);
		}
	}

	public void TryToSetTraitToDisplay(TraitNames trait)
	{
		if (TraitToDisplay == TraitNames.Unknown)
		{
			TraitToDisplay = trait;
			return;
		}
		float num = SimClock.ElapsedTime(TimeUnit.Hours) - mTimeLastUpdatedTraitToDisplay;
		if (num >= kMinTimeToDisplayTrait)
		{
			TraitToDisplay = trait;
		}
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.1.0.9782' (yours is '9.1.0.7988')
