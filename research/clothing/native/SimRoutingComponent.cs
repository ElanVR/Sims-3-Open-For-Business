using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.ActorSystems.Children;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.Island;
using Sims3.Gameplay.Objects.Vehicles;
using Sims3.Gameplay.PetSystems;
using Sims3.Gameplay.Pools;
using Sims3.Gameplay.Routing;
using Sims3.Gameplay.Scuba;
using Sims3.Gameplay.Seasons;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.RouteDestinations;
using Sims3.SimIFace.Weather;
using Sims3.UI;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.Actors;

[Version(2)]
public class SimRoutingComponent : RoutingComponent
{
	public delegate void CarSequenceEvent(Sim sim);

	public delegate void BoatSequenceEvent(Sim sim);

	public delegate void HoverTrainSequenceEvent(Sim sim);

	[Persistable]
	public class WalkStyleRequestHelper
	{
		private PairedListDictionary<Sim, List<Sim.WalkStyle>> mWalkStyleRequests;

		public WalkStyleRequestHelper()
		{
			mWalkStyleRequests = new PairedListDictionary<Sim, List<Sim.WalkStyle>>();
		}

		public void Clear()
		{
			foreach (KeyValuePair<Sim, List<Sim.WalkStyle>> mWalkStyleRequest in mWalkStyleRequests)
			{
				foreach (Sim.WalkStyle item in mWalkStyleRequest.Value)
				{
					mWalkStyleRequest.Key.UnrequestWalkStyle(item);
				}
			}
			mWalkStyleRequests.Clear();
		}

		public void ReplaceAllRequests(Sim sim, Sim.WalkStyle walkStyle)
		{
			UnrequestAll(sim);
			Request(sim, walkStyle);
		}

		public void Request(Sim sim, Sim.WalkStyle walkStyle)
		{
			if (!mWalkStyleRequests.TryGetValue(sim, out var value))
			{
				value = new List<Sim.WalkStyle>();
				mWalkStyleRequests.Add(sim, value);
			}
			if (!value.Contains(walkStyle))
			{
				value.Add(walkStyle);
				sim.RequestWalkStyle(walkStyle);
			}
		}

		public void Unrequest(Sim sim, Sim.WalkStyle walkStyle)
		{
			if (mWalkStyleRequests.TryGetValue(sim, out var value) && value.Remove(walkStyle))
			{
				sim.UnrequestWalkStyle(walkStyle);
			}
		}

		public void UnrequestAll(Sim sim)
		{
			if (!mWalkStyleRequests.TryGetValue(sim, out var value))
			{
				return;
			}
			foreach (Sim.WalkStyle item in value)
			{
				sim.UnrequestWalkStyle(item);
			}
			value.Clear();
		}
	}

	private class WalkStyleComparer : Comparer<Sim.WalkStyle>
	{
		private static readonly IDictionary<Sim.WalkStyle, int> sPriorities;

		public static readonly IComparer<Sim.WalkStyle> Singleton;

		static WalkStyleComparer()
		{
			sPriorities = new Dictionary<Sim.WalkStyle, int>();
			Singleton = new WalkStyleComparer();
			for (int i = 0; i < kWalkStylePriorities.Length; i++)
			{
				sPriorities[kWalkStylePriorities[i]] = i;
			}
		}

		public override int Compare(Sim.WalkStyle x, Sim.WalkStyle y)
		{
			return sPriorities[y] - sPriorities[x];
		}
	}

	private delegate void PushCompletedDelegate(Sim s);

	public delegate void OnAboutToStartFollowingRouteDelegate(GameObject routingObject);

	[Persistable]
	private class RouteToUnusedPartHelper
	{
		public List<PartData> parts;

		public PartData preferredPart;

		public void RouteToUnusedPartLastSegmentCallback(Route r, RouteEvent re)
		{
			PlanToUnusedPart(r, parts, preferredPart, lastSegment: true, out var _);
		}
	}

	public class BePushed : Interaction<Sim, Sim>, IRouteFromInventoryOrSelfWithoutCarrying
	{
		public delegate void InteractionEndedDelegate();

		private class Definition : InteractionDefinition<Sim, Sim, BePushed>, IUsableWhileOnFire, IUsableDuringFire, IOverrideStartInteractionBehavior
		{
			protected override string GetInteractionName(Sim a, Sim target, InteractionObjectPair interaction)
			{
				return Localization.LocalizeString(a.IsFemale, "Gameplay/Actors/Sim/BePushed:InteractionName");
			}

			protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}

			public void StartInteraction(Sim actor, IGameObject target)
			{
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		public InteractionEndedDelegate OnInteractionEnded;

		public float PushAwayDistanceMin = kPushSimsAwayDistanceMin;

		public float PushAwayDistanceMax = kPushSimsAwayDistanceMax;

		public Sim Pusher;

		protected override bool Run()
		{
			float num = PushAwayDistanceMin;
			float num2 = PushAwayDistanceMax;
			if ((Actor.IsHorse && Actor.SimDescription.AdultOrAbove) || Actor.IsDeer)
			{
				if (num < kPushHorsesAwayDistanceMin)
				{
					num = kPushHorsesAwayDistanceMin;
				}
				if (num2 < kPushHorsesAwayDistanceMax)
				{
					num2 = kPushHorsesAwayDistanceMax;
				}
			}
			else if (Actor.IsFoal)
			{
				if (num < kPushFoalsAwayDistanceMin)
				{
					num = kPushFoalsAwayDistanceMin;
				}
				if (num2 < kPushFoalsAwayDistanceMax)
				{
					num2 = kPushFoalsAwayDistanceMax;
				}
			}
			else if (Actor.IsFullSizeDog && Actor.SimDescription.AdultOrAbove)
			{
				if (num < kPushDogsAwayDistanceMin)
				{
					num = kPushDogsAwayDistanceMin;
				}
				if (num2 < kPushDogsAwayDistanceMax)
				{
					num2 = kPushDogsAwayDistanceMax;
				}
			}
			Route route = PlanRouteForPush(Actor, Pusher, num, num2);
			route.DoRouteFail = false;
			bool result = Actor.DoRoute(route);
			Conversation conversation = Actor.Conversation;
			if (conversation != null)
			{
				Vector3 zero = Vector3.Zero;
				int num3 = 0;
				foreach (Sim member in conversation.Members)
				{
					if (member != Actor)
					{
						zero += member.Position;
						num3++;
					}
				}
				zero /= (float)num3;
				if ((Actor.Position - zero).LengthSqr() > Conversation.ConversationExitRadius * Conversation.ConversationExitRadius)
				{
					Actor.SocialComponent.LeaveConversation();
				}
			}
			if (OnInteractionEnded != null)
			{
				OnInteractionEnded();
			}
			return result;
		}
	}

	private const string kHorseGallopFxName = "ep5HorseGallop";

	private const string kWorldOffBoneName = "world_offset";

	private const string kPlantSimWalkingFxName = "ep9PlantSimWalking_main";

	[Persistable(false)]
	private DateAndTime mIgnoreAllObstaclesStartTime;

	[Persistable(false)]
	private bool mbIgnoreAllObstaclesStartTimeValid;

	[Persistable(false)]
	private float mfIgnoreAllObstaclesDuration = DefaultIgnoreAllObstaclesDuration;

	private bool mbDisallowBeingPushed;

	private bool mbIgnoreAllObstaclesOverride;

	private bool mbAllowPausingToLetOtherSimsPass = true;

	private bool mbUsingStroller;

	private bool mbModifyingRouteForSpecies;

	private VisualEffect mPlantSimWalkingEffect;

	private DynamicSimFootprint mDynamicFootprint;

	private bool mbRouteLeadInPlaying;

	private bool mbLastEnabledState;

	private bool mbInUpdate;

	private IScriptProxy RouteCurrentObject;

	public Slot RoutePlannedExitSlot;

	private Sim mOwnerSim;

	private Sim.WalkStyle mSimWalkStyle;

	public List<Door> LockedDoorsDuringPlan = new List<Door>();

	public ObjectGuid LastStairsUsedGuid;

	public bool HasRouteFailureFromTurnJig;

	public ObjectGuid RouteFailureTurnJigBlocker = ObjectGuid.InvalidObjectGuid;

	private float mRoutingRacingSkillGain;

	[Tunable]
	[TunableComment("Description: The minimum frequency (in cycles) at which sims may try to replan while standing and waiting")]
	private static int kAvoidanceReplanCheckFrequencyMin = 2;

	[Tunable]
	[TunableComment("Description: The maximum frequency (in cycles) at which sims may try to replan while standing and waiting")]
	private static int kAvoidanceReplanCheckFrequencyMax = 3;

	[TunableComment("Description: The minimum check offset (in cycles) at which sims may try to replan while standing and waiting")]
	private static int kAvoidanceReplanCheckOffsetMin = 0;

	[Tunable]
	[TunableComment("Description: The maximum check offset (in cycles) at which sims may try to replan while standing and waiting")]
	private static int kAvoidanceReplanCheckOffsetMax = 2;

	[TunableComment("Description: The length of time in sim minutes for which a sim will stand stopped, attempting to resolve obstacles.")]
	[Tunable]
	private static float kDefaultStandAndWaitDuration = 50f;

	[Tunable]
	[TunableComment("Description: The minimum length of time a sim will stand and wait after being pushed")]
	private static float kMinimumPostPushStandAndWaitDuration = 1.5f;

	[TunableComment("Description: The maximum length of time a sim will stand and wait after being pushed")]
	[Tunable]
	private static float kMaximumPostPushStandAndWaitDuration = 5f;

	[Tunable]
	[TunableComment("Description: The default length of time in sim minutes for which a sim, once triggered, will be immune to pushing.")]
	private static float kDefaultImmuneToPushesDuration = 15f;

	[TunableComment("Description: The length of time in sim minutes for which a sim will be immune to pushing when starting an 'emergency get-away' route.")]
	[Tunable]
	private static float kOnEmergencyGetAwayRouteStartedImmuneToPushesDuration = 30f;

	[TunableComment("Description: The length of time in sim minutes for which a sim, upon starting a normal route, will be immune to pushing.")]
	[Tunable]
	private static float kOnRouteStartedImmuneToPushesDuration = 5f;

	[TunableComment("Description: The length of time in sim minutes for which a sim, once triggered, will ignore all obstacles along his path.")]
	[Tunable]
	private static float kIgnoreAllObstaclesDuration = 30f;

	[Tunable]
	[TunableComment("Description: The length of time in sim minutes for which a sim will ignore all obstacles along his path, if there are obstacles present when he finishes a portal.")]
	private static float kEndOfPortalInvicibilityDuration = 5f;

	[TunableComment("Description: The routing distance at which Sims will attempt to push Sims away from the route destination.  The distance is in meters (along the route, not straight line distance).")]
	[Tunable]
	private static float kPushSimsCheckDistance = 8f;

	[Tunable]
	[TunableComment("Description: The min distance away to which pushed sims (and smaller animals) will route.  The distance is in meters.")]
	private static float kPushSimsAwayDistanceMin = 0.6f;

	[Tunable]
	[TunableComment("Description: The min distance away to which pushed sims (and smaller animals) will route from a footprint.  The distance is in meters.")]
	private static float kPushSimsAwayDistanceFromFootprintMin = 1.25f;

	[TunableComment("Description: The max distance away to which pushed sims (and smaller animals) will route.  The distance is in meters.")]
	[Tunable]
	private static float kPushSimsAwayDistanceMax = 2.5f;

	[TunableComment("Description: The min distance away to which pushed horses will route.  The distance is in meters.")]
	[Tunable]
	private static float kPushHorsesAwayDistanceMin = 2f;

	[TunableComment("Description: The max distance away to which pushed horses will route.  The distance is in meters.")]
	[Tunable]
	private static float kPushHorsesAwayDistanceMax = 4f;

	[Tunable]
	[TunableComment("Description: The min distance away to which pushed foals will route.  The distance is in meters.")]
	private static float kPushFoalsAwayDistanceMin = 2f;

	[Tunable]
	[TunableComment("Description: The max distance away to which pushed foals will route.  The distance is in meters.")]
	private static float kPushFoalsAwayDistanceMax = 4f;

	[Tunable]
	[TunableComment("Description: The min distance away to which pushed large dogs will route.  The distance is in meters.")]
	private static float kPushDogsAwayDistanceMin = 1.5f;

	[Tunable]
	[TunableComment("Description: The max distance away to which pushed large dogs will route.  The distance is in meters.")]
	private static float kPushDogsAwayDistanceMax = 3f;

	[TunableComment("Description: The total number of minutes a sim will wait for other sims to get out of the way when trying to push them.")]
	[Tunable]
	private static float kTotalSimMinutesToWaitForSimsToBePushed = 15f;

	[Tunable]
	[TunableComment("Approximate distance (in as the bird flies meters) that the route must save in order for the sim to choose using the subway.")]
	private static float kDistanceMustSaveInOrderToUseSubway = 10f;

	[TunableComment("Chance an NPC will consider using the subway on their route. 0-1")]
	[Tunable]
	private static float kNPCSubwayUseChance = 0.75f;

	[TunableComment("Speed in meters per sim minutes for each gallopping speed [Gallop, GallopFaster, GallopFastest]")]
	[Tunable]
	private static float[] kHorseGallopingSpeed = new float[3] { 10.188f, 11.914f, 14.137f };

	[TunableComment("Amount to increase racing skill when not ridden")]
	[Tunable]
	private static float kHorseRacingSkillGainWhileGallopingUnRidden = 10f;

	[TunableComment("This list defines the precedence that the various walk styles take over each other. Please have a GPE review your changes.  Please have SwimInPool at the top of the list.")]
	[Tunable]
	private static readonly Sim.WalkStyle[] kWalkStylePriorities = new Sim.WalkStyle[129]
	{
		Sim.WalkStyle.SpeedboatWaterskiExpertB,
		Sim.WalkStyle.SpeedboatWaterskiTerribleB,
		Sim.WalkStyle.BoatWindSurfBoard,
		Sim.WalkStyle.BoatWindSurfBoardFail,
		Sim.WalkStyle.BoatWindSurfBoardTrick1,
		Sim.WalkStyle.BoatWindSurfBoardTrick2,
		Sim.WalkStyle.BoatWindSurfBoardTrick3,
		Sim.WalkStyle.BoatWindSurfBoardTrick4,
		Sim.WalkStyle.Sailboat,
		Sim.WalkStyle.HouseboatObjectRun,
		Sim.WalkStyle.HouseboatObjectWalk,
		Sim.WalkStyle.RowboatDriverLeft,
		Sim.WalkStyle.RowboatDriverRight,
		Sim.WalkStyle.RowboatSingleDriver,
		Sim.WalkStyle.Jetski,
		Sim.WalkStyle.JetskiFast,
		Sim.WalkStyle.Speedboat,
		Sim.WalkStyle.SpeedboatFast,
		Sim.WalkStyle.SpeedboatWaterski,
		Sim.WalkStyle.SpeedboatWaterskiFast,
		Sim.WalkStyle.SpeedboatWaterskiExpert,
		Sim.WalkStyle.SpeedboatWaterskiTerrible,
		Sim.WalkStyle.SpeedboatWaterskiFall,
		Sim.WalkStyle.RollerSkateBackward,
		Sim.WalkStyle.RollerSkate,
		Sim.WalkStyle.RollerSkateSlowPostStumble2,
		Sim.WalkStyle.RollerSkateSlowPostStumble,
		Sim.WalkStyle.RollerSkateSlow,
		Sim.WalkStyle.IceSkateBackward,
		Sim.WalkStyle.IceSkate,
		Sim.WalkStyle.IceSkateSlowPostStumble2,
		Sim.WalkStyle.IceSkateSlowPostStumble,
		Sim.WalkStyle.IceSkateSlow,
		Sim.WalkStyle.CautiousWalkPondPostStumble,
		Sim.WalkStyle.CautiousWalkPond,
		Sim.WalkStyle.MermaidSwim,
		Sim.WalkStyle.LifeguardSwim,
		Sim.WalkStyle.Snorkel,
		Sim.WalkStyle.RescuedSwim,
		Sim.WalkStyle.SwimInPool,
		Sim.WalkStyle.RunWade,
		Sim.WalkStyle.Wade,
		Sim.WalkStyle.UnicornGallopFastest,
		Sim.WalkStyle.UnicornGallopFaster,
		Sim.WalkStyle.UnicornRun,
		Sim.WalkStyle.PetStumbleRun,
		Sim.WalkStyle.PetStumbleWalk,
		Sim.WalkStyle.PetGallopFastest,
		Sim.WalkStyle.PetGallopFaster,
		Sim.WalkStyle.CatStalk,
		Sim.WalkStyle.DogBallWalk,
		Sim.WalkStyle.StartleWalk,
		Sim.WalkStyle.StartleTrot,
		Sim.WalkStyle.StartleRun,
		Sim.WalkStyle.PetRun,
		Sim.WalkStyle.PetTrot,
		Sim.WalkStyle.PetWalk,
		Sim.WalkStyle.AdultSimWalksDog,
		Sim.WalkStyle.RideHorseGallopFastestUnstable,
		Sim.WalkStyle.RideHorseGallopFasterUnstable,
		Sim.WalkStyle.RideHorseRunUnstable,
		Sim.WalkStyle.RideHorseTrotUnstable,
		Sim.WalkStyle.RideHorseWalkUnstable,
		Sim.WalkStyle.RideHorseGallopFastest,
		Sim.WalkStyle.RideHorseGallopFaster,
		Sim.WalkStyle.RideHorseRun,
		Sim.WalkStyle.RideHorseTrot,
		Sim.WalkStyle.RideHorseWalk,
		Sim.WalkStyle.Crawl,
		Sim.WalkStyle.RideHoverboard,
		Sim.WalkStyle.RideHoverboard_Wobbly,
		Sim.WalkStyle.TombMummyWalk,
		Sim.WalkStyle.MummyWalk,
		Sim.WalkStyle.ImaginaryFriendsRun,
		Sim.WalkStyle.ImaginaryFriendsWalk,
		Sim.WalkStyle.VampireRun,
		Sim.WalkStyle.GenieRun,
		Sim.WalkStyle.WerewolfRun,
		Sim.WalkStyle.FairyRun,
		Sim.WalkStyle.ZombieFastWalk,
		Sim.WalkStyle.FrankenSimRun,
		Sim.WalkStyle.FrankenSimWalk,
		Sim.WalkStyle.FireFighterWalk,
		Sim.WalkStyle.StreakerRun,
		Sim.WalkStyle.RobotBipedRun,
		Sim.WalkStyle.RobotHoverRun,
		Sim.WalkStyle.RobotBipedWalk,
		Sim.WalkStyle.RobotHoverWalk,
		Sim.WalkStyle.WonderlandSimRun,
		Sim.WalkStyle.WonderlandSimWalk,
		Sim.WalkStyle.GhostWalk,
		Sim.WalkStyle.DeathWalk,
		Sim.WalkStyle.OnFire,
		Sim.WalkStyle.MeanChasedRun,
		Sim.WalkStyle.PlayChasedRun,
		Sim.WalkStyle.PlayChaseRun,
		Sim.WalkStyle.BackpackRun,
		Sim.WalkStyle.BackpackWalk,
		Sim.WalkStyle.SouthernGentleman,
		Sim.WalkStyle.ElderCaneWalk,
		Sim.WalkStyle.ElderWalk,
		Sim.WalkStyle.ElderCaneRun,
		Sim.WalkStyle.LifeguardRun,
		Sim.WalkStyle.ForceWalk,
		Sim.WalkStyle.ForceRun,
		Sim.WalkStyle.Pregnant,
		Sim.WalkStyle.FastRun,
		Sim.WalkStyle.Run,
		Sim.WalkStyle.FastJog,
		Sim.WalkStyle.Jog,
		Sim.WalkStyle.Sneak,
		Sim.WalkStyle.Stomp,
		Sim.WalkStyle.StrideOfPrideWalk,
		Sim.WalkStyle.MascotWalk,
		Sim.WalkStyle.WalkOfShameWalk,
		Sim.WalkStyle.FastWalk,
		Sim.WalkStyle.WalkFall,
		Sim.WalkStyle.WalkTrip,
		Sim.WalkStyle.Walk,
		Sim.WalkStyle.WerewolfWalk,
		Sim.WalkStyle.ZombieWalk,
		Sim.WalkStyle.Dinosaur,
		Sim.WalkStyle.Astronaut,
		Sim.WalkStyle.Prince,
		Sim.WalkStyle.Princess,
		Sim.WalkStyle.BirdFlyAround,
		Sim.WalkStyle.MermaidDive,
		Sim.WalkStyle.ScubaDive,
		Sim.WalkStyle.AutoSelect
	};

	private SortedList<Sim.WalkStyle, int> mWalkStyleRequests;

	[Persistable(false)]
	private DateAndTime mPushImmunityStartTime;

	[Persistable(false)]
	private float mfPushImmunityDuration = 15f;

	[Persistable(false)]
	private bool mbPushImmunityStartTimeValid;

	private bool mbPushRequested;

	private bool mbCurrentlyInPush;

	private Sim mPusherSim;

	private float mfMinPushRadius = 2f;

	private float mfMaxPushRadius = 5f;

	private bool mbAllowBikes = true;

	private static float kRangeForGoHereWithFollowerBeingLeader = 8f;

	public bool DisallowBeingPushed
	{
		get
		{
			return mbDisallowBeingPushed;
		}
		set
		{
			mbDisallowBeingPushed = value;
		}
	}

	public bool UsingStroller
	{
		get
		{
			return mbUsingStroller;
		}
		set
		{
			mbUsingStroller = value;
		}
	}

	public bool ShouldIgnoreAllObstacles
	{
		get
		{
			if (mbIgnoreAllObstaclesOverride)
			{
				return true;
			}
			if (mbIgnoreAllObstaclesStartTimeValid)
			{
				if (SimClock.ElapsedTime(TimeUnit.Minutes, mIgnoreAllObstaclesStartTime) > mfIgnoreAllObstaclesDuration)
				{
					mbIgnoreAllObstaclesStartTimeValid = false;
					return false;
				}
				return true;
			}
			return false;
		}
		set
		{
			mbIgnoreAllObstaclesOverride = value;
		}
	}

	public bool AllowPausingToLetOtherSimsPass
	{
		get
		{
			return mbAllowPausingToLetOtherSimsPass;
		}
		set
		{
			mbAllowPausingToLetOtherSimsPass = value;
		}
	}

	public Sim OwnerSim => mOwnerSim;

	public Sim.WalkStyle SimWalkStyle
	{
		get
		{
			return mSimWalkStyle;
		}
		set
		{
			mSimWalkStyle = value;
		}
	}

	public Sim.WalkStyle CurrentWalkStyle
	{
		get
		{
			if (mRouteActions.Count != 0 && mRouteActions[0] is FollowRouteAction { SteeringAdaptor: not null } followRouteAction)
			{
				return SimWalkStyleRules.GetWalkStyleForLocomotionState(followRouteAction.SteeringAdaptor.GetWalkStyleNameHash());
			}
			if (!mOwnerSim.IsPet)
			{
				return Sim.WalkStyle.Walk;
			}
			return Sim.WalkStyle.PetWalk;
		}
	}

	public static int AvoidanceReplanCheckFrequencyMin => kAvoidanceReplanCheckFrequencyMin;

	public static int AvoidanceReplanCheckFrequencyMax => kAvoidanceReplanCheckFrequencyMax;

	public static int AvoidanceReplanCheckOffsetMin => kAvoidanceReplanCheckOffsetMin;

	public static int AvoidanceReplanCheckOffsetMax => kAvoidanceReplanCheckOffsetMax;

	public static float DefaultStandAndWaitDuration => kDefaultStandAndWaitDuration;

	public static float MinimumPostPushStandAndWaitDuration => kMinimumPostPushStandAndWaitDuration;

	public static float MaximumPostPushStandAndWaitDuration => kMaximumPostPushStandAndWaitDuration;

	public static float DefaultImmuneToPushesDuration => kDefaultImmuneToPushesDuration;

	public static float OnEmergencyGetAwayRouteStartedImmuneToPushesDuration => kOnEmergencyGetAwayRouteStartedImmuneToPushesDuration;

	public static float OnRouteStartedImmuneToPushesDuration => kOnRouteStartedImmuneToPushesDuration;

	public static float DefaultIgnoreAllObstaclesDuration => kIgnoreAllObstaclesDuration;

	public static float EndOfPortalInvicibilityDuration => kEndOfPortalInvicibilityDuration;

	public static float PushSimsCheckDistance => kPushSimsCheckDistance;

	public static float PushSimsAwayDistanceMin => kPushSimsAwayDistanceMin;

	public static float PushSimsAwayDistanceFromFootprintMin => kPushSimsAwayDistanceFromFootprintMin;

	public static float PushSimsAwayDistanceMax => kPushSimsAwayDistanceMax;

	public static float PushHorsesAwayDistanceMin => kPushHorsesAwayDistanceMin;

	public static float PushHorsesAwayDistanceMax => kPushHorsesAwayDistanceMax;

	public static float PushFoalsAwayDistanceMin => kPushFoalsAwayDistanceMin;

	public static float PushFoalsAwayDistanceMax => kPushFoalsAwayDistanceMax;

	public static float PushDogsAwayDistanceMin => kPushDogsAwayDistanceMin;

	public static float PushDogsAwayDistanceMax => kPushDogsAwayDistanceMax;

	public static float TotalSimMinutesToWaitForSimsToBePushed => kTotalSimMinutesToWaitForSimsToBePushed;

	public static float DistanceMustSaveInOrderToUseSubway => kDistanceMustSaveInOrderToUseSubway;

	public static float NPCSubwayUseChance => kNPCSubwayUseChance;

	public bool IsInvolvedInPush
	{
		get
		{
			if (!mbPushRequested)
			{
				return mbCurrentlyInPush;
			}
			return true;
		}
	}

	public bool CanBePushed
	{
		get
		{
			if (!CanBePushedShared)
			{
				return false;
			}
			bool flag = false;
			if (mbPushImmunityStartTimeValid)
			{
				if (SimClock.ElapsedTime(TimeUnit.Minutes, mPushImmunityStartTime) > mfPushImmunityDuration)
				{
					mbPushImmunityStartTimeValid = false;
				}
				else
				{
					flag = true;
				}
			}
			if (!flag && !IsInvolvedInPush)
			{
				return !ShouldIgnoreAllObstacles;
			}
			return false;
		}
	}

	private bool CanBePushedShared
	{
		get
		{
			if (mOwnerSim.HasBeenDestroyed)
			{
				return false;
			}
			if (mOwnerSim.SimRoutingComponent.CurrentWalkStyle == Sim.WalkStyle.PetRun || mOwnerSim.SimRoutingComponent.CurrentWalkStyle == Sim.WalkStyle.PetGallopFaster || mOwnerSim.SimRoutingComponent.CurrentWalkStyle == Sim.WalkStyle.PetGallopFastest)
			{
				return false;
			}
			Sim sim = mOwnerSim;
			if (sim.RoutingComponent != null && sim.RoutingComponent.RoutingParent is Sim)
			{
				sim = sim.RoutingComponent.RoutingParent as Sim;
			}
			List<GameObject> slaveObjects = new List<GameObject>();
			bool bSlavesRoute = false;
			if (sim != null && sim.IsRouting && IsSlaveRoute(sim, ref slaveObjects, ref bSlavesRoute, null) && bSlavesRoute)
			{
				return false;
			}
			if (mOwnerSim.Posture is SittingInVehicle || mOwnerSim.Posture is SittingInBoat)
			{
				return false;
			}
			if (mOwnerSim.RoutingComponent.RoutingParent != null)
			{
				return false;
			}
			if (DisallowBeingPushed)
			{
				return false;
			}
			return true;
		}
	}

	public bool CanBePushedWithWait
	{
		get
		{
			if (CanBePushedShared && !IsInvolvedInPush)
			{
				return !ShouldIgnoreAllObstacles;
			}
			return false;
		}
	}

	public bool AllowBikes => mbAllowBikes;

	public event CarSequenceEvent OnCarSequenceStarted;

	public event CarSequenceEvent OnPreCarFollowRoute;

	public event CarSequenceEvent OnCarSequenceFinished;

	public event CarSequenceEvent OnAllSimsEnteredCar;

	public event BoatSequenceEvent OnPreBoatFollowRoute;

	public event BoatSequenceEvent OnBoatSequenceFinished;

	public event HoverTrainSequenceEvent OnPreHoverTrainFollowRoute;

	public event HoverTrainSequenceEvent OnHoverTrainSequenceFinished;

	public event OnAboutToStartFollowingRouteDelegate OnAboutToStartRoute;

	public static void SimStartup()
	{
		Route.AboutToPlanCallback = (Route.AboutToPlanDelegate)Delegate.Combine(Route.AboutToPlanCallback, new Route.AboutToPlanDelegate(AboutToPlanRouteCallback));
		Route.PostPlanCallback = (Route.PostPlanDelegate)Delegate.Combine(Route.PostPlanCallback, new Route.PostPlanDelegate(PostPlanRouteCallback));
	}

	public static void SimShutdown()
	{
		Route.AboutToPlanCallback = (Route.AboutToPlanDelegate)Delegate.Remove(Route.AboutToPlanCallback, new Route.AboutToPlanDelegate(AboutToPlanRouteCallback));
		Route.PostPlanCallback = (Route.PostPlanDelegate)Delegate.Remove(Route.PostPlanCallback, new Route.PostPlanDelegate(PostPlanRouteCallback));
	}

	private static uint GetCurrentInactiveRoute(ulong objId)
	{
		Sim sim = new ObjectGuid(objId).ObjectFromId<Sim>();
		if (sim != null)
		{
			RouteAction currentRouteAction = sim.SimRoutingComponent.GetCurrentRouteAction();
			if (currentRouteAction is FollowRouteAction)
			{
				return (currentRouteAction as FollowRouteAction).RouteToBeFollowed.Handle;
			}
			if (currentRouteAction is RouteInterruptAction)
			{
				return (currentRouteAction as RouteInterruptAction).InterruptedRoute.Handle;
			}
		}
		return 0u;
	}

	public SimRoutingComponent()
	{
	}

	public SimRoutingComponent(GameObject o)
		: base(o)
	{
		mOwnerSim = o as Sim;
	}

	public override void OnStartup()
	{
		InitializeWalkStylePriorities();
		UpdateWalkStyle();
		bool flag = false;
		if (mOwnerSim != null && mOwnerSim.Posture != null)
		{
			flag = mOwnerSim.Posture.Container is IBed bed && bed.IsTent;
		}
		if (!IsRouting && !flag)
		{
			EnableDynamicFootprint();
		}
		if (mOwnerSim != null && mOwnerSim.IsHorse)
		{
			if (!HasTravelingEventCallback(OnHorseRoutingCallback))
			{
				AddTravellingEventCallback(OnHorseRoutingCallback, BeingRiddenPosture.kRidingCallbackTime);
			}
			OnRouteActionsFinished -= OnHorseDoneRoutingCallback;
			OnRouteActionsFinished += OnHorseDoneRoutingCallback;
		}
	}

	public override void Dispose()
	{
		if (mOwnerSim != null && mOwnerSim.IsHorse)
		{
			OnRouteActionsFinished -= OnHorseDoneRoutingCallback;
		}
		if (mOwnerSim != null && mOwnerSim.SimDescription.IsPlantSim)
		{
			OnRouteActionsFinished -= OnPlantSimFinishRouteCallback;
		}
		if (mPlantSimWalkingEffect != null)
		{
			mPlantSimWalkingEffect.Stop(VisualEffect.TransitionType.SoftTransition);
			mPlantSimWalkingEffect.Dispose();
			mPlantSimWalkingEffect = null;
		}
		base.Dispose();
	}

	private void InitializeWalkStylePriorities()
	{
		if (mWalkStyleRequests == null)
		{
			mWalkStyleRequests = new SortedList<Sim.WalkStyle, int>(WalkStyleComparer.Singleton);
			Sim.WalkStyle[] array = kWalkStylePriorities;
			foreach (Sim.WalkStyle key in array)
			{
				mWalkStyleRequests.Add(key, 0);
			}
			return;
		}
		mWalkStyleRequests = new SortedList<Sim.WalkStyle, int>(mWalkStyleRequests, WalkStyleComparer.Singleton);
		Sim.WalkStyle[] array2 = kWalkStylePriorities;
		foreach (Sim.WalkStyle key2 in array2)
		{
			if (!mWalkStyleRequests.ContainsKey(key2))
			{
				mWalkStyleRequests.Add(key2, 0);
			}
		}
	}

	public void RequestWalkStyle(Sim.WalkStyle walkStyle)
	{
		mWalkStyleRequests[walkStyle]++;
		UpdateWalkStyle();
	}

	public void UnrequestWalkStyle(Sim.WalkStyle walkStyle)
	{
		mWalkStyleRequests[walkStyle] = Math.Max(0, mWalkStyleRequests[walkStyle] - 1);
		UpdateWalkStyle();
	}

	public bool IsWalkStyleRequested(Sim.WalkStyle walkStyle)
	{
		return mWalkStyleRequests[walkStyle] > 0;
	}

	public void ClearWalkStyle(Sim.WalkStyle walkStyle)
	{
		mWalkStyleRequests[walkStyle] = 0;
		UpdateWalkStyle();
	}

	public void UpdateWalkStyle()
	{
		for (int num = mWalkStyleRequests.Count - 1; num >= 0; num--)
		{
			if (mWalkStyleRequests.Values[num] > 0)
			{
				mSimWalkStyle = mWalkStyleRequests.Keys[num];
				return;
			}
		}
		mSimWalkStyle = Sim.WalkStyle.AutoSelect;
	}

	public bool IsDynamicFootprintEnabled()
	{
		if (mDynamicFootprint != null)
		{
			return mDynamicFootprint.Enabled;
		}
		return false;
	}

	public void EnableDynamicFootprint()
	{
		if (mDynamicFootprint == null)
		{
			mDynamicFootprint = new DynamicSimFootprint(mOwnerSim);
		}
		mDynamicFootprint.Enabled = true;
	}

	public void DisableDynamicFootprint()
	{
		if (mDynamicFootprint != null)
		{
			mDynamicFootprint.Enabled = false;
		}
	}

	public void ForceUpdateDynamicFootprint()
	{
		if (mDynamicFootprint == null)
		{
			mDynamicFootprint = new DynamicSimFootprint(mOwnerSim);
		}
		if (mDynamicFootprint.Enabled)
		{
			mDynamicFootprint.Enabled = false;
			mDynamicFootprint.Enabled = true;
		}
	}

	public void PreUpdateDynamicFootprint()
	{
		mbInUpdate = true;
		if (mDynamicFootprint != null)
		{
			mbLastEnabledState = mDynamicFootprint.Enabled;
			mDynamicFootprint.Enabled = false;
		}
	}

	public void PostUpdateDynamicFootprint()
	{
		mbInUpdate = false;
		if (mDynamicFootprint != null)
		{
			mDynamicFootprint.Enabled = mbLastEnabledState;
		}
	}

	public void StartIgnoringObstacles()
	{
		mIgnoreAllObstaclesStartTime = SimClock.CurrentTime();
		mfIgnoreAllObstaclesDuration = DefaultIgnoreAllObstaclesDuration;
		mbIgnoreAllObstaclesStartTimeValid = true;
	}

	public void StartIgnoringObstacles(float durationInSimMinutes)
	{
		mIgnoreAllObstaclesStartTime = SimClock.CurrentTime();
		mfIgnoreAllObstaclesDuration = durationInSimMinutes;
		mbIgnoreAllObstaclesStartTimeValid = true;
	}

	public void StopIgnoringObstacles()
	{
		mbIgnoreAllObstaclesStartTimeValid = false;
	}

	public void StartPushImmunity()
	{
		StartPushImmunity(DefaultImmuneToPushesDuration);
	}

	public void StartPushImmunity(float fDuration)
	{
		mPushImmunityStartTime = SimClock.CurrentTime();
		mbPushImmunityStartTimeValid = true;
		mfPushImmunityDuration = fDuration;
	}

	public void StopPushImmunity()
	{
		mbPushImmunityStartTimeValid = false;
	}

	public bool RequestMidRoutePush(Sim pusher, float fMinRadius, float fMaxRadius)
	{
		if (IsRouting && CanBePushed)
		{
			mbPushRequested = true;
			mbCurrentlyInPush = false;
			mPusherSim = pusher;
			mfMinPushRadius = fMinRadius;
			mfMaxPushRadius = fMaxRadius;
			mOwnerSim.AddExitReason(ExitReason.MidRoutePushRequested);
			return true;
		}
		return false;
	}

	private static Route PlanRouteForPush(Sim pushee, Sim pusher, float fMinRadius, float fMaxRadius)
	{
		Route route = pushee.CreateRoute();
		route.ClearDestinationList();
		route.SetValidRooms(pushee.LotCurrent.LotId, new int[1] { pushee.RoomId });
		route.SetOption(Route.RouteOption.BlockedByPeople, value: true);
		route.SetOption(Route.RouteOption.CheckForFootprintsNearGoals, value: true);
		RadialRangeDestination radialRangeDestination = new RadialRangeDestination();
		radialRangeDestination.Weight = 5f;
		radialRangeDestination.mCenterPoint = pushee.Position;
		radialRangeDestination.mfMinRadius = fMinRadius;
		radialRangeDestination.mfMaxRadius = fMaxRadius;
		radialRangeDestination.mfPreferredRadius = (fMinRadius + fMaxRadius) * 0.5f;
		radialRangeDestination.mConeVector = pushee.SideVector;
		radialRangeDestination.mfConeAngle = MathUtils.Degree2Radian(45f);
		radialRangeDestination.mfPreferredSpacing = 0.2f;
		radialRangeDestination.ScoreFunctionWeights[0] = 1.5f;
		radialRangeDestination.ScoreFunctionWeights[6] = 0.1f;
		RadialRangeDestination radialRangeDestination2 = new RadialRangeDestination();
		radialRangeDestination2.Weight = 5f;
		radialRangeDestination2.mCenterPoint = pushee.Position;
		radialRangeDestination2.mfMinRadius = fMinRadius;
		radialRangeDestination2.mfMaxRadius = fMaxRadius;
		radialRangeDestination2.mfPreferredRadius = (fMinRadius + fMaxRadius) * 0.5f;
		radialRangeDestination2.mConeVector = pushee.SideVector * -1f;
		radialRangeDestination2.mfConeAngle = MathUtils.Degree2Radian(45f);
		radialRangeDestination2.mfPreferredSpacing = 0.2f;
		radialRangeDestination2.ScoreFunctionWeights[0] = 1.5f;
		radialRangeDestination2.ScoreFunctionWeights[6] = 0.1f;
		RadialRangeDestination radialRangeDestination3 = new RadialRangeDestination();
		radialRangeDestination3.mCenterPoint = pushee.Position;
		radialRangeDestination3.mfMinRadius = fMinRadius;
		radialRangeDestination3.mfMaxRadius = fMaxRadius;
		radialRangeDestination3.mfPreferredRadius = (fMinRadius + fMaxRadius) * 0.5f;
		radialRangeDestination3.mfPreferredSpacing = 0.2f;
		radialRangeDestination3.ScoreFunctionWeights[0] = 1.5f;
		radialRangeDestination3.ScoreFunctionWeights[6] = 0.1f;
		route.AddDestination(radialRangeDestination);
		route.AddDestination(radialRangeDestination2);
		route.AddDestination(radialRangeDestination3);
		route.Plan();
		return route;
	}

	public void ClearPush()
	{
		mOwnerSim.RemoveExitReason(ExitReason.MidRoutePushRequested);
		mbPushRequested = false;
		mbCurrentlyInPush = false;
	}

	private bool MidRouteBePushed(bool oldRouteExecutionFromNonSimTaskIsSafe)
	{
		bool flag = false;
		try
		{
			mbCurrentlyInPush = true;
			mOwnerSim.RemoveExitReason(ExitReason.MidRoutePushRequested);
			Route route = PlanRouteForPush(mOwnerSim, mPusherSim, mfMinPushRadius, mfMaxPushRadius);
			route.ExecutionFromNonSimTaskIsSafe = oldRouteExecutionFromNonSimTaskIsSafe;
			flag = DoSingleRoute(route, bAllowOverlays: false);
			StandAndWaitController standAndWaitController = new StandAndWaitController();
			standAndWaitController.Duration = RandomUtil.GetFloat(MinimumPostPushStandAndWaitDuration, MaximumPostPushStandAndWaitDuration);
			standAndWaitController.Run(mOwnerSim);
			return flag;
		}
		finally
		{
			StartPushImmunity();
			mbPushRequested = false;
			mbCurrentlyInPush = false;
		}
	}

	public override void OnReset()
	{
		base.OnReset();
		OnCarSequenceStarted = null;
		OnCarSequenceFinished = null;
		OnPreCarFollowRoute = null;
		OnAllSimsEnteredCar = null;
		mbIgnoreAllObstaclesOverride = false;
		mbDisallowBeingPushed = false;
		OnPreHoverTrainFollowRoute = null;
		OnHoverTrainSequenceFinished = null;
	}

	public Sim.WalkStyle GetWalkStyle()
	{
		Sim.WalkStyle result = Sim.WalkStyle.Walk;
		if (mRouteActions.Count > 0 && mRouteActions[0] is FollowRouteAction { SteeringAdaptor: not null } followRouteAction)
		{
			uint walkStyleNameHash = followRouteAction.SteeringAdaptor.GetWalkStyleNameHash();
			result = SimWalkStyleRules.GetWalkStyleForLocomotionState(walkStyleNameHash);
		}
		return result;
	}

	public void SetUpOccultWalkingEffects(OccultTypes occultType)
	{
		if (occultType == OccultTypes.PlantSim)
		{
			OnRouteActionsFinished -= OnPlantSimFinishRouteCallback;
			OnRouteActionsFinished += OnPlantSimFinishRouteCallback;
			if (!HasTravelingEventCallback(OnPlantSimRoutingCallback))
			{
				AddTravellingEventCallback(OnPlantSimRoutingCallback, OccultPlantSim.kRountingCallbackTime);
			}
		}
	}

	public void RemoveOccultWalkingEffects(OccultTypes occultTypes)
	{
		if (occultTypes == OccultTypes.PlantSim)
		{
			OnRouteActionsFinished -= OnPlantSimFinishRouteCallback;
			RemoveTravellingEventCallback(OnPlantSimRoutingCallback);
			if (mPlantSimWalkingEffect != null)
			{
				mPlantSimWalkingEffect.Stop(VisualEffect.TransitionType.SoftTransition);
				mPlantSimWalkingEffect.Dispose();
				mPlantSimWalkingEffect = null;
			}
		}
	}

	private void OnAboutToFinishRoute(Route r, RouteEvent re)
	{
		CleanupOverlays();
	}

	private void OnRouteFinished(Route r, RouteEvent re)
	{
		CleanupOverlays();
	}

	private void HorseDeerRoutingEffectsCallback(Route route, RouteEvent routeEvent)
	{
		if (!GameUtils.IsInstalled(ProductVersion.EP8) || !SeasonsManager.Enabled || WeatherControl.Settings.WeatherTerrain == WeatherTerrainType.None)
		{
			Slot slot = Slot.None;
			switch (routeEvent.Data)
			{
			case 601u:
				slot = Sim.FXJoints.RightMid2;
				break;
			case 602u:
				slot = Sim.FXJoints.LeftMid2;
				break;
			case 603u:
				slot = Sim.FXJoints.RightToe2;
				break;
			case 604u:
				slot = Sim.FXJoints.LeftToe2;
				break;
			}
			if (slot != Slot.None)
			{
				VisualEffect.FireOneShotEffect("ep5HorseGallop", mOwnerSim, slot, VisualEffect.TransitionType.SoftTransition);
			}
		}
	}

	private void PuppyKittenSnowLevelCallback(Route route, RouteEvent routeEvent)
	{
		if (routeEvent.EventType == RouteEvent.tEventType.EventInShallowSnow)
		{
			mOwnerSim.DeepSnowEffectManager.StopAllDeepSnowEffects(fromDispose: false);
		}
		else if (routeEvent.EventType == RouteEvent.tEventType.EventInDeepSnow)
		{
			mOwnerSim.DeepSnowEffectManager.PlayDeepSnowEffect(locomoting: true, forceStartEffects: true);
		}
	}

	private void CleanupOverlays()
	{
		if (mbRouteLeadInPlaying)
		{
			mOwnerSim.OverlayComponent.StopAllOverlays();
		}
		mOwnerSim.IdleManager.StopFacialIdle(isJazzGraph: true);
	}

	private void OnOverlaysEnded()
	{
		if (mbRouteLeadInPlaying)
		{
			mbRouteLeadInPlaying = false;
			OverlayComponent overlayComponent = mOwnerSim.OverlayComponent;
			overlayComponent.OverlaysEnded = (OverlayComponent.OverlaysEndedDelegate)Delegate.Remove(overlayComponent.OverlaysEnded, new OverlayComponent.OverlaysEndedDelegate(OnOverlaysEnded));
		}
	}

	private Route GetRouteFailPath(Route r)
	{
		Route route = null;
		ObjectGuid objID = new ObjectGuid(r.PlanResult.mBlockerObjectId);
		IGameObject gameObject = GameObject.GetObject(objID);
		if (objID.IsValid && r.GetOption(Route.RouteOption.ReplanToFindObstacleWhenPathPlanFails) && gameObject != null)
		{
			route = GetRouteFailPathNearObject(r, gameObject);
		}
		if (route == null || !route.PlanResult.Succeeded())
		{
			route = ((!r.PlanResult.mBlockerLocation.IsSimilarTo(Vector3.Zero)) ? GetRouteFailPathToLocation(r, r.PlanResult.mBlockerLocation) : null);
		}
		return route;
	}

	private Route GetRouteFailPathNearObject(Route r, IGameObject obj)
	{
		r.SetOption(Route.RouteOption.DoLineOfSightCheckUserOverride, value: true);
		r.PlanToPointRadialRange(obj, obj.PositionOnFloor, 1f, 3f, RouteDistancePreference.PreferNearestToRouteDestination, RouteOrientationPreference.TowardsObject, obj.LotCurrent.LotId, new int[1] { obj.RoomId });
		r.DoRouteFail = false;
		return r;
	}

	private Route GetRouteFailPathToLocation(Route r, Vector3 location)
	{
		LotLocation location2 = LotLocation.Invalid;
		ulong lotLocation = World.GetLotLocation(location, ref location2);
		Lot lot = LotManager.GetLot(lotLocation);
		if (lot == null || lot.IsWorldLot)
		{
			return null;
		}
		r.PlanToPointRadius(location, 1f, RouteOrientationPreference.NoPreference, lotLocation, null);
		r.DoRouteFail = false;
		return r;
	}

	private bool ShouldPlayRouteFail(GameObject obj)
	{
		if (!mOwnerSim.HasExitReason(ExitReason.CancelExternal) && mOwnerSim.Autonomy.IsSufficientlyOnScreenForHighLODSimulation && (mOwnerSim.IsSelectable || (!mOwnerSim.IsSelectable && !(obj is Sim))))
		{
			return true;
		}
		return false;
	}

	public bool PlayRouteFailureIfAppropriate(GameObject obj)
	{
		if (ShouldPlayRouteFail(obj))
		{
			mOwnerSim.PlayRouteFailure(obj);
			return true;
		}
		return false;
	}

	private void DoRouteFailureBehavior(Route r)
	{
		if (!r.DoRouteFail || !mOwnerSim.CheckPlayRouteFailFrequency())
		{
			return;
		}
		if (r.PlanResult.mType == RoutePlanResultType.FailedBecauseDestinationPortalLocked)
		{
			Door door = null;
			float num = 100000f;
			_ = mOwnerSim.Position;
			LotLocation location = LotLocation.Invalid;
			ulong lotLocation = World.GetLotLocation(r.GetApproximateOriginalDestination(), ref location);
			Lot lot = LotManager.GetLot(lotLocation);
			if (lot != null)
			{
				foreach (Door item in LockedDoorsDuringPlan)
				{
					int[] roomConnections = item.GetRoomConnections();
					if (roomConnections[0] == location.mRoom || roomConnections[1] == location.mRoom)
					{
						float num2 = (mOwnerSim.Position - item.Position).LengthSqr();
						if (num2 < num)
						{
							num = num2;
							door = item;
						}
					}
				}
			}
			if (door != null)
			{
				if (mOwnerSim.SimDescription.IsPet)
				{
					DoPetRouteFailForDoor(r, door);
					return;
				}
				if (DoRouteFailForDoor(r, door))
				{
					return;
				}
			}
			door = null;
			num = 100000f;
			foreach (Door item2 in LockedDoorsDuringPlan)
			{
				float num3 = (mOwnerSim.Position - item2.Position).LengthSqr();
				if (num3 < num)
				{
					num = num3;
					door = item2;
				}
			}
			if (door != null)
			{
				if (mOwnerSim.SimDescription.IsPet)
				{
					DoPetRouteFailForDoor(r, door);
					return;
				}
				if (DoRouteFailForDoor(r, door))
				{
					return;
				}
				RoutePlanResult planResult = r.PlanResult;
				planResult.mBlockerObjectId = door.ObjectId.mValue;
				planResult.mBlockerLocation = door.Position;
				r.PlanResult = planResult;
			}
		}
		ulong mBlockerObjectId = r.PlanResult.mBlockerObjectId;
		Vector3 mBlockerLocation = r.PlanResult.mBlockerLocation;
		Vector3 approximateOriginalDestination = r.GetApproximateOriginalDestination();
		ObjectGuid objectGuid = new ObjectGuid(mBlockerObjectId);
		Vector3 vector = mBlockerLocation;
		Route routeFailPath = GetRouteFailPath(r);
		if (routeFailPath != null && !routeFailPath.PlanResult.Succeeded())
		{
			objectGuid = ObjectGuid.InvalidObjectGuid;
			vector = Vector3.Zero;
			if (routeFailPath.PlanResult.mBlockerObjectId != 0)
			{
				objectGuid = new ObjectGuid(mBlockerObjectId);
			}
			if (routeFailPath.PlanResult.mBlockerLocation != Vector3.Zero)
			{
				vector = mBlockerLocation;
			}
			routeFailPath = GetRouteFailPath(routeFailPath);
			if (routeFailPath != null && !routeFailPath.PlanResult.Succeeded())
			{
				objectGuid = ObjectGuid.InvalidObjectGuid;
				vector = Vector3.Zero;
				if (routeFailPath.PlanResult.mBlockerObjectId != 0)
				{
					objectGuid = new ObjectGuid(mBlockerObjectId);
				}
				if (routeFailPath.PlanResult.mBlockerLocation != Vector3.Zero)
				{
					vector = mBlockerLocation;
				}
			}
			else
			{
				objectGuid = new ObjectGuid(mBlockerObjectId);
				vector = mBlockerLocation;
			}
		}
		if (objectGuid != ObjectGuid.InvalidObjectGuid)
		{
			GameObject gameObject = objectGuid.ObjectFromId<GameObject>();
			if (gameObject != null)
			{
				vector = gameObject.PositionOnFloor;
			}
		}
		if (routeFailPath != null && routeFailPath.PlanResult.Succeeded())
		{
			DoSingleRoute(routeFailPath, bAllowOverlays: true);
		}
		else
		{
			Lot lotAtPoint = LotManager.GetLotAtPoint(approximateOriginalDestination);
			Lot lot2 = null;
			if (vector != Vector3.Invalid && !vector.IsSimilarTo(Vector3.Zero))
			{
				lot2 = LotManager.GetLotAtPoint(vector);
			}
			if (lot2 != null && lotAtPoint != null && lot2 != lotAtPoint)
			{
				Route route = mOwnerSim.CreateRoute();
				route.ExecutionFromNonSimTaskIsSafe = r.ExecutionFromNonSimTaskIsSafe;
				lotAtPoint.PlanToLot(route);
				if (route.PlanResult.Succeeded())
				{
					DoSingleRoute(route, bAllowOverlays: true);
				}
			}
			else if (Terrain.CanTurnInPlace(r, mOwnerSim))
			{
				Route route2 = ((!(vector != Vector3.Invalid) || vector.IsSimilarTo(Vector3.Zero)) ? mOwnerSim.CreateRouteTurnToFace(approximateOriginalDestination) : mOwnerSim.CreateRouteTurnToFace(vector));
				if (route2 != null)
				{
					route2.ExecutionFromNonSimTaskIsSafe = r.ExecutionFromNonSimTaskIsSafe;
					if (route2.PlanResult.Succeeded())
					{
						DoSingleRoute(route2, bAllowOverlays: false);
					}
				}
			}
		}
		GameObject obj = objectGuid.ObjectFromId<GameObject>();
		PlayRouteFailureIfAppropriate(obj);
	}

	private bool DoRouteFailForDoor(Route r, Door door)
	{
		r.DoRouteFail = false;
		r.ClearDestinationList();
		List<Slot> routingSlotsOnSide = door.GetRoutingSlotsOnSide(CommonDoor.tSide.Front);
		if (routingSlotsOnSide.Count > 0)
		{
			RadialRangeDestination radialRangeDestination = new RadialRangeDestination();
			radialRangeDestination.mCenterPoint = door.GetPositionOfSlot(routingSlotsOnSide[0]);
			radialRangeDestination.mfMinRadius = 1f;
			radialRangeDestination.mfMaxRadius = -1f;
			radialRangeDestination.mConeVector = door.ForwardVector;
			radialRangeDestination.mfConeAngle = (float)Math.PI;
			r.AddDestination(radialRangeDestination);
		}
		List<Slot> routingSlotsOnSide2 = door.GetRoutingSlotsOnSide(CommonDoor.tSide.Back);
		if (routingSlotsOnSide2.Count > 0)
		{
			RadialRangeDestination radialRangeDestination2 = new RadialRangeDestination();
			radialRangeDestination2.mCenterPoint = door.GetPositionOfSlot(routingSlotsOnSide2[0]);
			radialRangeDestination2.mfMinRadius = 1f;
			radialRangeDestination2.mfMaxRadius = -1f;
			radialRangeDestination2.mConeVector = -door.ForwardVector;
			radialRangeDestination2.mfConeAngle = (float)Math.PI;
			r.AddDestination(radialRangeDestination2);
		}
		r.Plan();
		if (r.PlanResult.Succeeded())
		{
			DoSingleRoute(r, bAllowOverlays: true);
			if (PlayRouteFailureIfAppropriate(door))
			{
				Lot lotCurrent = door.LotCurrent;
				if (lotCurrent != null && lotCurrent.ResortManager != null)
				{
					ulong vIPIdContiansDoor = lotCurrent.ResortManager.GetVIPIdContiansDoor(door.ObjectId);
					if (vIPIdContiansDoor != 0)
					{
						mOwnerSim.ShowTNSIfSelectable(Localization.LocalizeString("Gameplay/Objects/Miscellaneous/ResortFrontDesk:NoAccessToTheVIPRoom"), StyledNotification.NotificationStyle.kSimTalking, mOwnerSim.ObjectId);
					}
				}
			}
			return true;
		}
		return false;
	}

	private void DoPetRouteFailForDoor(Route r, Door door)
	{
		r.DoRouteFail = false;
		if (mOwnerSim.IsHorse)
		{
			Vector3 mPoint = door.GetSlotPosition(Door.RoutingSlots.Upgrade_Front) + door.GetForwardOfSlot(Door.RoutingSlots.Upgrade_Front) * -0.325f;
			Vector3 mPoint2 = door.GetSlotPosition(Door.RoutingSlots.Upgrade_Rear) + door.GetForwardOfSlot(Door.RoutingSlots.Upgrade_Rear) * -0.325f;
			PointDestination pointDestination = new PointDestination();
			pointDestination.mPoint = mPoint;
			pointDestination.mFacingDirection = door.GetForwardOfSlot(Door.RoutingSlots.Upgrade_Front);
			r.AddDestination(pointDestination);
			r.Plan();
			if (!r.PlanResult.Succeeded())
			{
				r.ClearDestinationList();
				pointDestination.mPoint = mPoint2;
				pointDestination.mFacingDirection = door.GetForwardOfSlot(Door.RoutingSlots.Upgrade_Rear);
				r.AddDestination(pointDestination);
				r.Plan();
			}
		}
		else
		{
			r.PlanToSlot(door, Door.UpgradeRoutingSlots);
		}
		bool flag = DoSingleRoute(r, bAllowOverlays: true);
		if (ShouldPlayRouteFail(door))
		{
			ThumbnailKey routeFailThumbnailKey = mOwnerSim.GetRouteFailThumbnailKey(door);
			mOwnerSim.PlayRouteFailThoughtBalloon(routeFailThumbnailKey);
			if (flag)
			{
				mOwnerSim.PlayPetDoorReact(door);
			}
			door.RouteSimAwayFromDoor(mOwnerSim, r);
		}
	}

	public override bool DoRoute(Route r)
	{
		if (!r.PlanResult.Succeeded())
		{
			DoRouteFailureBehavior(r);
			mOwnerSim.AddExitReason(ExitReason.RouteFailed);
			return false;
		}
		bool flag = false;
		IGameObject gameObject = r.DestObj as IGameObject;
		try
		{
			if (gameObject != null)
			{
				gameObject.AddToRoutingReferenceList(mOwnerSim);
				mOwnerSim.LookAtManager.SetRoutingLookAt(gameObject as GameObject);
			}
			mbIgnoreAllObstaclesStartTimeValid = false;
			if (mOwnerSim.IsActiveSim)
			{
				Route.SetFadePriority(mOwnerSim.ObjectId, 100003u);
			}
			else if (mOwnerSim.IsInActiveHousehold)
			{
				Route.SetFadePriority(mOwnerSim.ObjectId, 100002u);
			}
			else
			{
				Route.SetFadePriority(mOwnerSim.ObjectId, 100001u);
			}
			while (true)
			{
				flag = false;
				if (mbPushRequested)
				{
					if (!(mOwnerSim.Posture is SittingInVehicle) && !(mOwnerSim.Posture is SittingInBoat) && mOwnerSim.RoutingComponent.RoutingParent == null)
					{
						MidRouteBePushed(r.ExecutionFromNonSimTaskIsSafe);
						r.Replan();
					}
					else
					{
						mbPushRequested = false;
					}
					continue;
				}
				StartPushImmunity(OnRouteStartedImmuneToPushesDuration);
				flag = DoSingleRoute(r, bAllowOverlays: true);
				flag &= r.PlanResult.Succeeded();
				if (mbPushRequested)
				{
					continue;
				}
				if (r.GetOption(Route.RouteOption.CheckForFootprintsNearGoals))
				{
					ObjectGuid objectGuid = r.IsPointObstructedBySim(mOwnerSim.PositionOnFloor);
					if (objectGuid != ObjectGuid.InvalidObjectGuid)
					{
						ObjectGuid objectGuid2 = ObjectGuid.InvalidObjectGuid;
						if (mOwnerSim.InteractionQueue != null && mOwnerSim.InteractionQueue.RunningInteraction != null && mOwnerSim.InteractionQueue.RunningInteraction.Target != null)
						{
							objectGuid2 = mOwnerSim.InteractionQueue.RunningInteraction.Target.ObjectId;
						}
						if (objectGuid != objectGuid2 && !PushSims(mOwnerSim.PositionOnFloor, 0.5f, waitForPushes: false))
						{
							bool option = r.GetOption(Route.RouteOption.BlockedByPeople);
							r.SetOption(Route.RouteOption.BlockedByPeople, value: true);
							r.Replan();
							r.SetOption(Route.RouteOption.BlockedByPeople, option);
							if (!r.PlanResult.Succeeded() || !(r.IsPointObstructedBySim(mOwnerSim.PositionOnFloor) == ObjectGuid.InvalidObjectGuid))
							{
								StartPushImmunity(OnEmergencyGetAwayRouteStartedImmuneToPushesDuration);
								Route r2 = PlanRouteForPush(mOwnerSim, null, PushSimsAwayDistanceMin, PushSimsAwayDistanceMax);
								DoSingleRoute(r2, bAllowOverlays: false);
								flag = false;
								if (r.DoRouteFail)
								{
									Sim obj = objectGuid.ObjectFromId<Sim>();
									PlayRouteFailureIfAppropriate(obj);
								}
								break;
							}
							continue;
						}
					}
				}
				if (HasRouteFailureFromTurnJig && r.DoRouteFail)
				{
					GameObject obj2 = GameObject.GetObject(RouteFailureTurnJigBlocker);
					PlayRouteFailureIfAppropriate(obj2);
				}
				break;
			}
		}
		finally
		{
			gameObject?.RemoveFromRoutingReferenceList(mOwnerSim);
			mbIgnoreAllObstaclesStartTimeValid = false;
			mbPushImmunityStartTimeValid = false;
			Route.SetFadePriority(mOwnerSim.ObjectId, 100000u);
			mOwnerSim.LookAtManager.SetRoutingLookAt(null);
		}
		if (!r.PlanResult.Succeeded())
		{
		}
		RouteFailureTurnJigBlocker = ObjectGuid.InvalidObjectGuid;
		HasRouteFailureFromTurnJig = false;
		return flag;
	}

	private bool DoSingleRoute(Route r, bool bAllowOverlays)
	{
		mbRouteLeadInPlaying = false;
		if (bAllowOverlays && r.GetDistanceRemaining() > TraitTuning.RouteDistanceForIdle && !r.GetOption(Route.RouteOption.DisableRouteLeadIns))
		{
			if (!mOwnerSim.IsHoldingAnything() && RandomUtil.RandomChance01(TraitTuning.ChanceForRouteLeadIn))
			{
				mOwnerSim.OverlayComponent.UpdateInteractionFreeParts(AwarenessLevel.OverlayUpperbody);
				uint segmentAtDistanceBeforeEnd = r.GetSegmentAtDistanceBeforeEnd(SimScriptAdaptor.DistanceToStopOverlay, bCreate: true);
				r.RegisterCallback(OnAboutToFinishRoute, RouteCallbackType.TriggerOnce, RouteCallbackConditions.EnteringSegment(segmentAtDistanceBeforeEnd));
				r.RegisterCallback(OnRouteFinished, RouteCallbackType.TriggerOnce, RouteCallbackConditions.Ended);
				mbRouteLeadInPlaying = mOwnerSim.IdleManager.PlayRouteLeadIn();
				if (mbRouteLeadInPlaying)
				{
					OverlayComponent overlayComponent = mOwnerSim.OverlayComponent;
					overlayComponent.OverlaysEnded = (OverlayComponent.OverlaysEndedDelegate)Delegate.Combine(overlayComponent.OverlaysEnded, new OverlayComponent.OverlaysEndedDelegate(OnOverlaysEnded));
				}
			}
			if (mOwnerSim.IsHuman)
			{
				mOwnerSim.OverlayComponent.PlayReaction(ReactionTypes.FacialAutoSelect, null);
			}
		}
		if (mOwnerSim.IsHorse || mOwnerSim.IsDeer)
		{
			r.RegisterCallback(HorseDeerRoutingEffectsCallback, RouteCallbackType.TriggerWhileTrue, RouteCallbackConditions.AnimationTriggeredEvent);
		}
		else if ((mOwnerSim.IsPuppy || mOwnerSim.IsKitten) && SeasonsManager.Enabled)
		{
			r.RegisterCallback(PuppyKittenSnowLevelCallback, RouteCallbackType.TriggerOnTrue, RouteCallbackConditions.InDeepSnow);
			r.RegisterCallback(PuppyKittenSnowLevelCallback, RouteCallbackType.TriggerOnTrue, RouteCallbackConditions.InShallowSnow);
		}
		bool flag = false;
		_ = r.DestObj;
		try
		{
			flag = base.DoRoute(r);
			float maxMinutesToWaitForRouteLeadIn = SimScriptAdaptor.MaxMinutesToWaitForRouteLeadIn;
			DateAndTime previousDateAndTime = SimClock.CurrentTime();
			while (mbRouteLeadInPlaying && SimClock.ElapsedTime(TimeUnit.Minutes, previousDateAndTime) < maxMinutesToWaitForRouteLeadIn)
			{
				Simulator.Sleep(0u);
			}
			if (UsingStroller)
			{
				new GetOutOfStrollerRouteAction(mOwnerSim, r).PerformAction();
			}
		}
		finally
		{
			if (mbRouteLeadInPlaying)
			{
				mbRouteLeadInPlaying = false;
				OverlayComponent overlayComponent2 = mOwnerSim.OverlayComponent;
				overlayComponent2.OverlaysEnded = (OverlayComponent.OverlaysEndedDelegate)Delegate.Remove(overlayComponent2.OverlaysEnded, new OverlayComponent.OverlaysEndedDelegate(OnOverlaysEnded));
				mOwnerSim.OverlayComponent.StopAllOverlays();
			}
			mOwnerSim.IdleManager.StopFacialIdle(isJazzGraph: true);
			if (UsingStroller)
			{
				new GetOutOfStrollerRouteAction(mOwnerSim, r).PerformAction();
			}
		}
		if (flag && mOwnerSim.HasExitReason(ExitReason.ObjectStateChanged))
		{
			if (r.DoRouteFail)
			{
				InteractionInstance currentInteraction = mOwnerSim.CurrentInteraction;
				if (currentInteraction != null && currentInteraction.Target != null)
				{
					mOwnerSim.PlayRouteFailure(currentInteraction.Target.GetThoughtBalloonThumbnailKey());
				}
				else
				{
					mOwnerSim.PlayRouteFailure();
				}
			}
			return false;
		}
		return flag;
	}

	public bool IsInCarSequence()
	{
		return OwnerSim.Posture is SittingInVehicle;
	}

	public void TriggerOnCarSequenceStartedEvent()
	{
		if (OnCarSequenceStarted != null)
		{
			OnCarSequenceStarted(OwnerSim);
		}
	}

	public void TriggerOnPreCarFollowRouteEvent()
	{
		if (OnPreCarFollowRoute != null)
		{
			OnPreCarFollowRoute(OwnerSim);
		}
	}

	public void TriggerOnCarSequenceFinishedEvent()
	{
		if (OnCarSequenceFinished != null)
		{
			OnCarSequenceFinished(OwnerSim);
		}
	}

	public void TriggerOnAllSimsEnteredCarEvent()
	{
		if (OnAllSimsEnteredCar != null)
		{
			OnAllSimsEnteredCar(OwnerSim);
		}
	}

	public bool IsInBoatSequence()
	{
		return OwnerSim.Posture is SittingInBoat;
	}

	public void TriggerOnPreBoatFollowRouteEvent()
	{
		if (OnPreBoatFollowRoute != null)
		{
			OnPreBoatFollowRoute(OwnerSim);
		}
	}

	public void TriggerOnBoatSequenceFinishedEvent()
	{
		if (OnBoatSequenceFinished != null)
		{
			OnBoatSequenceFinished(OwnerSim);
		}
	}

	public void TriggerOnPreHoverTrainFollowRouteEvent()
	{
		if (OnPreHoverTrainFollowRoute != null)
		{
			OnPreHoverTrainFollowRoute(OwnerSim);
		}
	}

	public void TriggerOnHoverTrainSequenceFinishedEvent()
	{
		if (OnHoverTrainSequenceFinished != null)
		{
			OnHoverTrainSequenceFinished(OwnerSim);
		}
	}

	public void LockExitRoutingSlot(IGameObject obj, Slot slotName)
	{
		if (obj != null && obj.Proxy != null && obj.Proxy.ObjectId != ObjectGuid.InvalidObjectGuid)
		{
			RouteCurrentObject = obj.Proxy;
			RoutePlannedExitSlot = slotName;
			World.ObjectEnableFootprint(RouteCurrentObject.ObjectId, (uint)RoutePlannedExitSlot, enable: true);
			RoutingFootprintLocking.AddLockKey(RouteCurrentObject.ObjectId, RoutingFootprintLocking.LockType.MustHaveKey, Owner.ObjectId.mValue);
		}
	}

	public void FreeExitRoutingSlot()
	{
		if (RouteCurrentObject != null && RouteCurrentObject.Target != null && RouteCurrentObject.Target.Proxy.ObjectId != ObjectGuid.InvalidObjectGuid)
		{
			World.ObjectEnableFootprint(RouteCurrentObject.ObjectId, (uint)RoutePlannedExitSlot, enable: false);
			RoutingFootprintLocking.RemoveLockKey(RouteCurrentObject.ObjectId, RoutingFootprintLocking.LockType.MustHaveKey, Owner.ObjectId.mValue);
		}
		RouteCurrentObject = null;
		RoutePlannedExitSlot = Slot.None;
	}

	public void OnInteractionEnded(bool success)
	{
		if (RouteCurrentObject != null && (!(RouteCurrentObject.Target is IGameObject gameObject) || !gameObject.IsActorUsingMe(OwnerSim) || (OwnerSim.Posture != null && OwnerSim.Posture.Container == gameObject)))
		{
			FreeExitRoutingSlot();
		}
	}

	public void OnPlantSimFinishRouteCallback(GameObject routingObject, bool routeSuccess)
	{
		if (mPlantSimWalkingEffect != null)
		{
			mPlantSimWalkingEffect.Stop(VisualEffect.TransitionType.SoftTransition);
			mPlantSimWalkingEffect.Dispose();
			mPlantSimWalkingEffect = null;
		}
	}

	protected override void OnAboutToStartFollowingRoute(Route r)
	{
		if (!mbModifyingRouteForSpecies)
		{
			try
			{
				mbModifyingRouteForSpecies = true;
				Terrain.ModifyRouteForSpecies(r, OwnerSim);
			}
			finally
			{
				mbModifyingRouteForSpecies = false;
			}
		}
		if (OwnerSim.SimDescription.IsGhost)
		{
			Audio.StartObjectSound(OwnerSim.ObjectId, "ghost_locomotion", loop: false);
		}
		if (OwnerSim.SimDescription.IsFairy && (SimWalkStyle == Sim.WalkStyle.FairyRun || SimWalkStyle == Sim.WalkStyle.Run))
		{
			Audio.StartObjectSound(OwnerSim.ObjectId, "fairy_run_loco", loop: false);
		}
		if (OwnerSim.WasHiddenForLowAutonomy && !OwnerSim.SimDescription.IsImaginaryFriend)
		{
			OwnerSim.SetOpacity(1f, 0.2f);
			OwnerSim.WasHiddenForLowAutonomy = false;
		}
		if (OnAboutToStartRoute != null)
		{
			OnAboutToStartRoute(OwnerSim);
		}
	}

	public void StopPlantSimRoutingVFX()
	{
		if (mPlantSimWalkingEffect != null)
		{
			mPlantSimWalkingEffect.Stop(VisualEffect.TransitionType.HardTransition);
			mPlantSimWalkingEffect.Dispose();
			mPlantSimWalkingEffect = null;
		}
	}

	private void OnPlantSimRoutingCallback(RouteEvent evt, Sim.WalkStyle walkStyle)
	{
		if (mOwnerSim == null || !mOwnerSim.SimDescription.IsPlantSim)
		{
			return;
		}
		if (OwnerSim.Posture.Satisfies(CommodityKind.SittingInCar, null) || OwnerSim.Posture.Satisfies(CommodityKind.Riding, null) || OwnerSim.Posture.Satisfies(CommodityKind.SwimmingInPool, null))
		{
			if (mPlantSimWalkingEffect != null)
			{
				mPlantSimWalkingEffect.Stop(VisualEffect.TransitionType.HardTransition);
				mPlantSimWalkingEffect.Dispose();
				mPlantSimWalkingEffect = null;
			}
		}
		else if (OwnerSim.SimDescription.IsPlantSim && (walkStyle == Sim.WalkStyle.AutoSelect || walkStyle == Sim.WalkStyle.Run || walkStyle == Sim.WalkStyle.Walk || walkStyle == Sim.WalkStyle.FastWalk || walkStyle == Sim.WalkStyle.FastJog || walkStyle == Sim.WalkStyle.StreakerRun || walkStyle == Sim.WalkStyle.Crawl) && mPlantSimWalkingEffect == null)
		{
			mPlantSimWalkingEffect = VisualEffect.Create("ep9PlantSimWalking_main");
			mPlantSimWalkingEffect.SetUseBoneParenting(connectToBone: true);
			mPlantSimWalkingEffect.ParentTo(mOwnerSim, Slots.Hash("world_offset"));
			mPlantSimWalkingEffect.Start(VisualEffect.TransitionType.SoftTransition);
		}
	}

	private void OnHorseRoutingCallback(RouteEvent evt, Sim.WalkStyle walkstyle)
	{
		if (Array.IndexOf(BeingRiddenPosture.kHorseWalkStylesThatCountAsGalloping, walkstyle) >= 0)
		{
			if (!(mOwnerSim.SkillManager.AddElement(SkillNames.Racing) is Racing racing))
			{
				return;
			}
			BeingRiddenPosture beingRiddenPosture = mOwnerSim.Posture as BeingRiddenPosture;
			Sim sim = null;
			bool hideSkillMeter = mOwnerSim.SkillManager.SkillMeter != null;
			if (beingRiddenPosture != null)
			{
				sim = beingRiddenPosture.Container as Sim;
				if (!mOwnerSim.BuffManager.HasElement(BuffNames.PetSkillFatigue) && mRoutingRacingSkillGain == 0f)
				{
					racing.StartSkillGain(BeingRiddenPosture.kHorseRacingSkillGainWhileGalloping, showSkillMeterEvenForNpc: false, hideSkillMeter);
					mRoutingRacingSkillGain = BeingRiddenPosture.kHorseRacingSkillGainWhileGalloping;
				}
			}
			else if (!mOwnerSim.BuffManager.HasElement(BuffNames.PetSkillFatigue) && mRoutingRacingSkillGain == 0f)
			{
				racing.StartSkillGain(kHorseRacingSkillGainWhileGallopingUnRidden, showSkillMeterEvenForNpc: false, hideSkillMeter);
				mRoutingRacingSkillGain = kHorseRacingSkillGainWhileGallopingUnRidden;
			}
			racing.AddGallopDistance(sim?.SimDescription, GetMetersGalloped(walkstyle));
		}
		else
		{
			OnHorseDoneRoutingCallback(mOwnerSim, routeSuccess: true);
		}
	}

	private void OnHorseDoneRoutingCallback(GameObject routingObject, bool routeSuccess)
	{
		if (mRoutingRacingSkillGain != 0f)
		{
			mOwnerSim.SkillManager.StopSkillGain(SkillNames.Racing, mRoutingRacingSkillGain);
			mOwnerSim.SkillManager.HideSkillMeter();
			mRoutingRacingSkillGain = 0f;
		}
	}

	private float GetMetersGalloped(Sim.WalkStyle walkStyle)
	{
		switch (walkStyle)
		{
		case Sim.WalkStyle.PetRun:
		case Sim.WalkStyle.UnicornRun:
			return kHorseGallopingSpeed[0] * BeingRiddenPosture.kRidingCallbackTime;
		case Sim.WalkStyle.PetGallopFaster:
		case Sim.WalkStyle.UnicornGallopFaster:
			return kHorseGallopingSpeed[1] * BeingRiddenPosture.kRidingCallbackTime;
		case Sim.WalkStyle.PetGallopFastest:
		case Sim.WalkStyle.UnicornGallopFastest:
			return kHorseGallopingSpeed[2] * BeingRiddenPosture.kRidingCallbackTime;
		default:
			return 0f;
		}
	}

	public static void AboutToPlanRouteCallback(Route r, string routeType, Vector3 point)
	{
		if (r.Follower == null)
		{
			return;
		}
		Sim sim = r.Follower.Target as Sim;
		IBoat boat = r.Follower.Target as IBoat;
		Vehicle vehicle = r.Follower.Target as Vehicle;
		if (sim != null)
		{
			sim.SimRoutingComponent.LockedDoorsDuringPlan.Clear();
			if (sim.RoutingComponent.RoutingParent is Vehicle && !(sim.RoutingComponent.RoutingParent is IBoat))
			{
				r.SetOption(Route.RouteOption.BeginAsCar, value: true);
			}
			else
			{
				r.SetOption(Route.RouteOption.BeginAsCar, value: false);
			}
			LotLocation location = LotLocation.Invalid;
			ulong lotLocation = World.GetLotLocation(point, ref location);
			Lot lotCurrent = sim.LotCurrent;
			Lot lot = LotManager.GetLot(lotLocation);
			if (sim.SimDescription.IsServicePerson)
			{
				r.SetOption(Route.RouteOption.ForceUseMainEntrance, value: true);
			}
			if (sim.SimDescription.IsGhost && sim.SimDescription.Age != CASAgeGenderFlags.Toddler)
			{
				if (CouldUseGhostRouting(sim, lotCurrent, lot))
				{
					r.SetOption(Route.RouteOption.RouteAsGhost, value: true);
				}
				else
				{
					r.SetOption(Route.RouteOption.RouteAsGhost, value: false);
				}
			}
			if (sim.RoutingComponent.RoutingParent is IBoat boat2)
			{
				r.SetOption2(Route.RouteOption2.BeginAsBoat, value: true);
				r.SetOption2(Route.RouteOption2.UseFollowerStartOrientation, boat2.UsesTurnHelperFootprint());
				r.SetOption(Route.RouteOption.RouteAsGhost, value: false);
			}
			else
			{
				r.SetOption2(Route.RouteOption2.BeginAsBoat, value: false);
			}
			if (GameUtils.GetCurrentWorld() == WorldName.Egypt && !sim.IsSelectable)
			{
				r.SetOption(Route.RouteOption.EnablePlanningAsCar, value: false);
			}
			Hoverboard activeHoverboard = sim.GetActiveHoverboard();
			if (activeHoverboard != null && activeHoverboard.UsingHoverboardAlways)
			{
				r.SetOption(Route.RouteOption.EnablePlanningAsCar, value: false);
			}
			if (!sim.FlagIsSet(Sim.SimFlags.IgnoreClearingForbiddenPortals))
			{
				r.ClearForbiddenPortalList();
			}
			Lot lot2 = lotCurrent;
			bool flag = false;
			Route.RouteMetaType routeMetaType = r.GetRouteMetaType();
			bool flag2 = lot2 == lot && sim.IsInPublicResidentialRoom;
			if (routeMetaType != Route.RouteMetaType.GoHome && routeMetaType != Route.RouteMetaType.GoWork)
			{
				flag = !GlobalFunctions.IsInside(sim.Position.x, sim.Position.y, sim.Position.z, 0f);
			}
			bool flag3 = !lot2.IsResidentialLot && !lot2.IsOpenVenue();
			if (flag3)
			{
				if (sim.CurrentInteraction != null && sim.CurrentInteraction.InteractionDefinition is IAllowedOnClosedVenues)
				{
					flag3 = false;
				}
				else if (sim.InteractionQueue.TransitionInteraction != null && sim.InteractionQueue.TransitionInteraction.InteractionDefinition is IAllowedOnClosedVenues)
				{
					flag3 = false;
				}
			}
			if ((flag || flag2) && lot2 != null && (flag3 || (lot2.IsResidentialLot && !lot2.IsResidentialOwnedBy(sim))) && !r.IgnoreGreetedStatusOnLot && (flag3 || !sim.IsGreetedOnLot(lot2)))
			{
				CommonDoor[] objects = lot2.GetObjects<CommonDoor>();
				foreach (CommonDoor commonDoor in objects)
				{
					if (!(commonDoor is IElectronicGate { IsOpen: not false }) && !(commonDoor is IAmNotAFrontDoor) && !commonDoor.IsInPublicResidentialRoom && !(commonDoor is ISlidingBookcase))
					{
						r.AddObjectToForbiddenPortalList(commonDoor.ObjectId);
					}
				}
			}
			lot2 = lot;
			if (lot2 != null && lotCurrent != lot && lot2.IsResidentialLot && !lot2.IsResidentialOwnedBy(sim) && !r.IgnoreGreetedStatusOnLot && !sim.IsGreetedOnLot(lot2))
			{
				CommonDoor[] objects2 = lot2.GetObjects<CommonDoor>();
				foreach (CommonDoor commonDoor2 in objects2)
				{
					if (!(commonDoor2 is IElectronicGate { IsOpen: not false }) && !(commonDoor2 is IAmNotAFrontDoor) && !commonDoor2.IsInPublicResidentialRoom)
					{
						r.AddObjectToForbiddenPortalList(commonDoor2.ObjectId);
					}
				}
			}
			if (sim.TraitManager.HasAnyElement(TraitNames.Daredevil, TraitNames.ImmuneToFire) || sim.BuffManager.HasElement(BuffNames.Blizzard) || FirefighterSituation.IsSimOnFire(sim) || sim.SimDescription.IsGhost || sim.Service is GrimReaper)
			{
				if (lotCurrent != null && !lotCurrent.IsWorldLot)
				{
					Fire[] objects3 = lotCurrent.GetObjects<Fire>();
					foreach (Fire fire in objects3)
					{
						r.AddObjectToIgnoreForRoute(fire.ObjectId);
					}
				}
				if (lotCurrent != lot && lot != null && !lot.IsWorldLot)
				{
					Fire[] objects4 = lot.GetObjects<Fire>();
					foreach (Fire fire2 in objects4)
					{
						r.AddObjectToIgnoreForRoute(fire2.ObjectId);
					}
				}
			}
			if ((routeType == "Replan" || routeType == "ReplanFromPoint") && r.GetOption(Route.RouteOption.PlanUsingStroller))
			{
				r.SetOption(Route.RouteOption.ReplanUsingStroller, value: true);
			}
			if (RoutingComponent.sPrePlanProfileCallback != null)
			{
				RoutingComponent.sPrePlanProfileCallback(r, point, sim, "walk", lotCurrent, lot);
			}
			Terrain.PreModifyRouteForSpecies(r, sim);
		}
		else if (boat != null)
		{
			r.SetOption2(Route.RouteOption2.BeginAsBoat, value: true);
			r.SetOption2(Route.RouteOption2.UseFollowerStartOrientation, boat.UsesTurnHelperFootprint());
		}
		else if (vehicle != null)
		{
			r.SetOption(Route.RouteOption.BeginAsCar, value: true);
		}
	}

	private static bool CouldUseGhostRouting(Sim sim, Lot currentLot, Lot destinationLot)
	{
		if (currentLot.TombRoomManager != null && currentLot.TombRoomManager.HasAnyTombRooms())
		{
			return false;
		}
		if (currentLot.HasVirtualResidentialSlots || (destinationLot != null && destinationLot.HasVirtualResidentialSlots))
		{
			return false;
		}
		if (destinationLot != null && destinationLot.TombRoomManager != null && destinationLot.TombRoomManager.HasAnyTombRooms())
		{
			return false;
		}
		if (sim.IsActiveFirefighter)
		{
			Job currentJob = sim.Occupation.CurrentJob;
			if (currentJob != null)
			{
				Lot lot = currentJob.Lot;
				if (lot == currentLot || lot == destinationLot)
				{
					return false;
				}
			}
		}
		BeingRiddenPosture beingRiddenPosture = sim.BeingRiddenPosture;
		if (beingRiddenPosture != null && !beingRiddenPosture.Rider.IsGhostOrHasGhostBuff)
		{
			return false;
		}
		RidingPosture ridingPosture = sim.RidingPosture;
		if (ridingPosture != null && !ridingPosture.Mount.SimDescription.IsGhost)
		{
			return false;
		}
		if (sim.Posture is LeadingHorsePosture leadingHorsePosture && !leadingHorsePosture.Horse.SimDescription.IsGhost)
		{
			return false;
		}
		return true;
	}

	public static void PostPlanRouteCallback(Route r, string routeType, string result)
	{
		if (r.Follower == null)
		{
			return;
		}
		Sim sim = r.Follower.Target as Sim;
		IBoat boat = r.Follower.Target as IBoat;
		if (sim != null || boat != null)
		{
			CheckAndUpdateForHouseboats(r);
			if (r.GetOption(Route.RouteOption.EnableSubwayPlanning) || r.GetOption2(Route.RouteOption2.EnableHoverTrainPlanning))
			{
				CheckAndUpdateRouteForStations(r);
			}
			if ((routeType == "Replan" || routeType == "ReplanFromPoint") && r.GetOption(Route.RouteOption.PlanUsingStroller))
			{
				r.SetOption(Route.RouteOption.ReplanUsingStroller, value: false);
			}
			if (RoutingComponent.sPostPlanProfileCallback != null)
			{
				RoutingComponent.sPostPlanProfileCallback(r, routeType, result);
			}
		}
	}

	private static void CheckAndUpdateRouteForStations(Route r)
	{
		if (!r.PlanResult.Succeeded() || !(r.Follower.Target is Sim sim))
		{
			return;
		}
		_ = sim.BuffManager;
		if (sim.IsGhostOrHasGhostBuff)
		{
			return;
		}
		bool flag = sim.CurrentInteraction is IHoverTrainStationInteraction;
		if (!flag)
		{
			Vehicle ownedAndUsableVehicle = sim.GetOwnedAndUsableVehicle(sim.LotCurrent);
			if (ownedAndUsableVehicle != null)
			{
				if (ownedAndUsableVehicle.DestroyOnRelease)
				{
					ownedAndUsableVehicle.Destroy();
					ownedAndUsableVehicle = null;
				}
				return;
			}
		}
		if (!sim.IsSelectable && !RandomUtil.RandomChance01(kNPCSubwayUseChance) && !flag)
		{
			return;
		}
		LotLocation location = LotLocation.Invalid;
		LotLocation location2 = LotLocation.Invalid;
		Vector3 currentStartPoint = r.GetCurrentStartPoint();
		Vector3 destPoint = r.GetDestPoint();
		ulong lotLocation = World.GetLotLocation(currentStartPoint, ref location);
		ulong lotLocation2 = World.GetLotLocation(destPoint, ref location2);
		if (lotLocation == ulong.MaxValue || lotLocation2 == ulong.MaxValue || (lotLocation == lotLocation2 && lotLocation != 0))
		{
			return;
		}
		float distanceRemaining = r.GetDistanceRemaining();
		IStation station = null;
		float num = float.MaxValue;
		IStation station2 = null;
		float num2 = float.MaxValue;
		IStation[] objects = Queries.GetObjects<IStation>();
		foreach (IStation station3 in objects)
		{
			Vector3 vector = station3.Position - currentStartPoint;
			if (vector.Length() < num)
			{
				num = vector.Length();
				station = station3;
			}
			Vector3 vector2 = station3.Position - destPoint;
			if (vector2.Length() < num2)
			{
				num2 = vector2.Length();
				station2 = station3;
			}
		}
		if (station == null || station2 == null || station == station2 || (num + num2 > distanceRemaining + kDistanceMustSaveInOrderToUseSubway && !flag))
		{
			return;
		}
		Route route = sim.CreateRoute();
		route.SetOption(Route.RouteOption.EnableSubwayPlanning, value: false);
		route.SetOption2(Route.RouteOption2.EnableHoverTrainPlanning, value: false);
		route.SetOption(Route.RouteOption.EnablePlanningAsCar, r.GetOption(Route.RouteOption.EnablePlanningAsCar));
		route.SetOption(Route.RouteOption.PlanUsingStroller, r.GetOption(Route.RouteOption.PlanUsingStroller));
		route.SetOption(Route.RouteOption.ReplanUsingStroller, r.GetOption(Route.RouteOption.ReplanUsingStroller));
		route.SetOption(Route.RouteOption.BeginAsStroller, r.GetOption(Route.RouteOption.BeginAsStroller));
		Slot routeEnterEndSlot = station.RouteEnterEndSlot;
		if (routeEnterEndSlot == Slot.None)
		{
			return;
		}
		GameObject routingSlotEnterFootprint = station.RoutingSlotEnterFootprint;
		if (routingSlotEnterFootprint != null)
		{
			route.AddObjectToIgnoreForRoute(routingSlotEnterFootprint.ObjectId);
		}
		if (!route.PlanToSlot(station, routeEnterEndSlot).Succeeded())
		{
			return;
		}
		Slot routeExitBeginSlot = station2.RouteExitBeginSlot;
		Vector3 slotPosition = station2.GetSlotPosition(routeExitBeginSlot);
		GameObject routingSlotExitFootprint = station2.RoutingSlotExitFootprint;
		if (routingSlotExitFootprint != null)
		{
			r.AddObjectToIgnoreForRoute(routingSlotExitFootprint.ObjectId);
		}
		r.SetOption(Route.RouteOption.EnableSubwayPlanning, value: false);
		r.SetOption2(Route.RouteOption2.EnableHoverTrainPlanning, value: false);
		if (!r.ReplanFromPoint(slotPosition).Succeeded())
		{
			r.ReplanFromPoint(currentStartPoint);
		}
		else if (flag || route.GetDistanceRemaining() + r.GetDistanceRemaining() < distanceRemaining + kDistanceMustSaveInOrderToUseSubway)
		{
			if (station is IHoverTrainStation)
			{
				r.ReplanAllowed = false;
				Route route2 = sim.CreateRoute();
				PathType pathType = PathType.ElevatedTrainPath;
				List<Vector3> list = new List<Vector3>();
				list.Add(station.GetSlotPosition(station.RouteEnterEndSlot));
				list.Add(station2.GetSlotPosition(station2.RouteExitBeginSlot));
				if (list.Count > 0)
				{
					route2.InsertCustomPathAtIndex(0u, list.ToArray(), bCyclic: false, bSetRouteDestination: true, pathType);
					route2.ReplanAllowed = false;
					RoutePlanResult planResult = route2.PlanResult;
					planResult.mType = RoutePlanResultType.Succeeded;
					route2.PlanResult = planResult;
					PathData pathData = route2.GetPathData(0u);
					pathData.ObjectId = station2.ObjectId;
					pathData.PathType = PathType.ElevatedTrainPath;
					route2.SetPathData(ref pathData);
					r.InsertRouteSubPathsAtIndex(0u, route2);
				}
			}
			r.InsertRouteSubPathsAtIndex(0u, route);
			r.SetOption(Route.RouteOption.EnableSubwayPlanning, value: true);
			r.SetOption2(Route.RouteOption2.EnableHoverTrainPlanning, value: true);
		}
		else
		{
			r.ReplanFromPoint(currentStartPoint);
		}
	}

	private static void CheckAndUpdateForHouseboats(Route r)
	{
		Route.GangwayRouteState gangwayRouteState = r.GetGangwayRouteState();
		if (gangwayRouteState != Route.GangwayRouteState.None)
		{
			FixupGangwayRoutePlan(r, gangwayRouteState);
			return;
		}
		LotLocation location = LotLocation.Invalid;
		LotLocation location2 = LotLocation.Invalid;
		GameObject gameObject = r.Follower.Target as GameObject;
		Sim sim = gameObject as Sim;
		Vector3 vector = r.GetPlanStartPoint();
		if (vector == Vector3.Invalid)
		{
			vector = gameObject.Position;
		}
		Vector3 vector2 = r.GetDestPoint();
		if (vector2 == Vector3.Invalid)
		{
			vector2 = r.GetApproximateOriginalDestination();
		}
		ulong lotLocation = World.GetLotLocation(vector, ref location);
		ulong lotLocation2 = World.GetLotLocation(vector2, ref location2);
		if (lotLocation == lotLocation2)
		{
			return;
		}
		Lot lot = ((lotLocation == 0) ? LotManager.GetWorldLot() : LotManager.GetLot(lotLocation));
		Lot lot2 = ((lotLocation2 == 0) ? LotManager.GetWorldLot() : LotManager.GetLot(lotLocation2));
		if (lot == null || lot2 == null)
		{
			return;
		}
		bool flag = lot.IsHouseboatLot();
		bool flag2 = lot2.IsHouseboatLot();
		if ((!flag && !flag2) || (sim != null && sim.Posture is BeingRiddenPosture))
		{
			return;
		}
		Lot lot3 = (flag ? lot : lot2);
		Houseboat houseboat = lot3.GetHouseboat();
		if (houseboat == null)
		{
			return;
		}
		HouseboatJig houseboatJig = houseboat.GetHouseboatJig();
		if (houseboatJig == null || Houseboat.sHouseboatStackDepth > 10 || !Houseboat.RegisterHouseboatRoute(r.RouteHandle, houseboat.ObjectId))
		{
			return;
		}
		Houseboat.sHouseboatStackDepth++;
		if (flag)
		{
			if (CanUseGangway(sim, houseboat))
			{
				ExitHouseboatThroughGangway(gameObject, r, lot3, houseboat, houseboatJig, fromFixup: false);
			}
			else if (CanUseLadder(sim) && SimShouldEnterWaterThroughLadder(sim))
			{
				ExitHouseboatThroughLadder(gameObject, r, lot3, houseboat, houseboatJig);
			}
			else
			{
				ExitHouseboatThroughBoat(gameObject, r, lot3, houseboat, houseboatJig);
			}
		}
		else
		{
			Boat boat = gameObject as Boat;
			if (CanUseGangway(sim, houseboat) || (boat != null && CanUseGangway(boat.Driver, houseboat)))
			{
				EnterHouseboatThroughGangway(vector, gameObject, r, lot3, houseboat, houseboatJig, fromFixup: false);
			}
			else if (CanUseLadder(sim) && houseboat.CurrentStatus == Houseboat.Status.StationaryAtSea && sim != null && sim.Posture is SwimmingInPool)
			{
				EnterHouseboatThroughLadder(vector, gameObject, r, lot3, houseboat, houseboatJig);
			}
			else
			{
				EnterHouseboatThroughBoat(vector, gameObject, r, lot3, houseboat, houseboatJig);
			}
		}
		Houseboat.sHouseboatStackDepth--;
		Houseboat.UnregisterHouseboatRoute(r.RouteHandle, houseboat.ObjectId);
	}

	private static bool CanUseGangway(Sim sim, Houseboat houseboat)
	{
		if (houseboat.CurrentStatus != Houseboat.Status.Docked)
		{
			return false;
		}
		if (sim == null || sim.IsHorse)
		{
			return false;
		}
		return true;
	}

	public static bool CanUseLadder(Sim sim)
	{
		if (sim == null || sim.IsPet)
		{
			return false;
		}
		if (sim.Posture is RidingPosture)
		{
			return false;
		}
		return true;
	}

	public static bool SimShouldEnterWaterThroughLadder(Sim s)
	{
		InteractionInstance runningInteraction = s.InteractionQueue.RunningInteraction;
		if (runningInteraction is ITransitionForcesGetOutIntoWater)
		{
			return true;
		}
		return false;
	}

	private static void FixupGangwayRoutePlan(Route r, Route.GangwayRouteState state)
	{
		if (!(r.Follower.Target is GameObject gameObject))
		{
			return;
		}
		Gangway gangway = r.GetGangwayRouteObjectId().ObjectFromId<Gangway>();
		if (gangway == null)
		{
			return;
		}
		Houseboat houseboat = gangway.GetHouseboat();
		if (houseboat == null)
		{
			return;
		}
		Lot houseboatLot = houseboat.GetHouseboatLot();
		if (houseboatLot == null)
		{
			return;
		}
		HouseboatJig houseboatJig = houseboat.GetHouseboatJig();
		if (houseboatJig != null)
		{
			r.ClearGangwayRouteState();
			switch (state)
			{
			case Route.GangwayRouteState.ToHouseboat:
				EnterHouseboatThroughGangway(gameObject.Position, gameObject, r, houseboatLot, houseboat, houseboatJig, fromFixup: true);
				break;
			case Route.GangwayRouteState.ToPort:
				ExitHouseboatThroughGangway(gameObject, r, houseboatLot, houseboat, houseboatJig, fromFixup: true);
				break;
			}
		}
	}

	private static bool ExitHouseboatThroughGangway(GameObject routingObject, Route r, Lot houseboatLot, Houseboat houseboat, HouseboatJig houseboatJig, bool fromFixup)
	{
		Gangway portGangway = houseboat.GetPortGangway();
		if (portGangway == null)
		{
			return false;
		}
		Route route = routingObject.CreateRoute();
		route.AddObjectToIgnoreForRoute(houseboatJig.ObjectId);
		Vector3 outPos;
		if (fromFixup)
		{
			outPos = routingObject.Position;
		}
		else
		{
			Vector3 slotPosition = houseboatJig.GetSlotPosition(Slot.RoutingSlot_2);
			if (!route.PlanToPoint(slotPosition).Succeeded())
			{
				return false;
			}
			route.CreateSegmentAtDistanceBeforeEndOfRoute(5f);
			route.InsertPortalSubPathAtIndex(route.GetNumPaths(), houseboatJig.ObjectId);
			World.GetWorldToHouseboatDisplayPosition(houseboatLot.LotId, slotPosition, out outPos);
		}
		Vector3 positionOfSlot = portGangway.GetPositionOfSlot(Slot.RoutingSlot_0);
		Vector3[] points = new Vector3[2] { outPos, positionOfSlot };
		route.InsertCustomPathAtIndex(route.GetNumPaths(), points, bCyclic: false, bSetRouteDestination: true, PathType.SimPath);
		r.AddObjectToIgnoreForRoute(houseboatJig.ObjectId);
		r.ReplanFromPoint(positionOfSlot);
		r.InsertRouteSubPathsAtIndex(0u, route);
		r.ResetCurrentPath();
		route.ClearPaths();
		if (r.PlanResult.Succeeded())
		{
			r.RegisterCallback(portGangway.ExitHouseboatRouteCallback, RouteCallbackType.TriggerWhileTrue, RouteCallbackConditions.SegmentComplete);
			if (fromFixup)
			{
				portGangway.FixupExitRoute(r);
			}
		}
		return true;
	}

	private static bool EnterHouseboatThroughGangway(Vector3 startPos, GameObject routingObject, Route r, Lot houseboatLot, Houseboat houseboat, HouseboatJig houseboatJig, bool fromFixup)
	{
		Gangway portGangway = houseboat.GetPortGangway();
		if (portGangway == null)
		{
			return false;
		}
		Route route = routingObject.CreateRoute();
		Vector3 position = houseboat.Position;
		if (Terrain.ArePointsConnectedByLand(startPos, position))
		{
			route.SetOption(Route.RouteOption.EnableWaterPlanning, value: false);
			route.SetOption2(Route.RouteOption2.EnablePlanningAsBoat, value: false);
		}
		Vector3 vector;
		if (fromFixup)
		{
			vector = routingObject.Position;
		}
		else
		{
			vector = portGangway.GetPositionOfSlot(Slot.RoutingSlot_0);
			if (!route.PlanToPointFromPoint(startPos, vector).Succeeded())
			{
				return false;
			}
			route.CreateSegmentAtDistanceBeforeEndOfRoute(5f);
		}
		Vector3 slotPosition = houseboatJig.GetSlotPosition(Slot.RoutingSlot_2);
		World.GetWorldToHouseboatDisplayPosition(houseboatLot.LotId, slotPosition, out var outPos);
		Vector3[] points = new Vector3[2] { vector, outPos };
		route.InsertCustomPathAtIndex(route.GetNumPaths(), points, bCyclic: false, bSetRouteDestination: true, PathType.SimPath);
		route.InsertPortalSubPathAtIndex(route.GetNumPaths(), houseboatJig.ObjectId);
		r.AddObjectToIgnoreForRoute(houseboatJig.ObjectId);
		r.ReplanFromPoint(slotPosition);
		r.InsertRouteSubPathsAtIndex(0u, route);
		r.ResetCurrentPath();
		route.ClearPaths();
		if (r.PlanResult.Succeeded())
		{
			r.RegisterCallback(portGangway.EnterHouseboatRouteCallback, RouteCallbackType.TriggerWhileTrue, RouteCallbackConditions.SegmentComplete);
			if (fromFixup)
			{
				portGangway.FixupEnterRoute(r);
			}
		}
		return true;
	}

	private static bool ExitHouseboatThroughLadder(GameObject routingObject, Route r, Lot houseboatLot, Houseboat houseboat, HouseboatJig houseboatJig)
	{
		Route route = routingObject.CreateRoute();
		route.AddObjectToIgnoreForRoute(houseboatJig.ObjectId);
		Vector3 slotPosition = houseboatJig.GetSlotPosition(Slot.RoutingSlot_2);
		if (!route.PlanToPoint(slotPosition).Succeeded())
		{
			return false;
		}
		Vector3 slotPosition2 = houseboatJig.GetSlotPosition(Slot.RoutingSlot_9);
		Vector3[] points = new Vector3[2] { slotPosition, slotPosition2 };
		route.InsertCustomPathAtIndex(route.GetNumPaths(), points, bCyclic: false, bSetRouteDestination: true, PathType.SimPath);
		Vector3 fwd = (slotPosition2 - slotPosition).Normalize();
		Matrix44 orientationMatrix = MathHelpers.MakeMatrix44FromForwardVector(fwd);
		route.SetPathEndOrientation(route.GetNumPaths() - 1, orientationMatrix);
		route.InsertPortalSubPathAtIndex(route.GetNumPaths(), houseboat.ObjectId);
		Vector3 positionOfSlot = houseboat.GetPositionOfSlot(Slot.RoutingSlot_0);
		r.AddObjectToIgnoreForRoute(houseboatJig.ObjectId);
		r.ReplanFromPoint(positionOfSlot);
		r.InsertRouteSubPathsAtIndex(0u, route);
		r.ResetCurrentPath();
		route.ClearPaths();
		return true;
	}

	private static bool EnterHouseboatThroughLadder(Vector3 startPos, GameObject routingObject, Route r, Lot houseboatLot, Houseboat houseboat, HouseboatJig houseboatJig)
	{
		Route route = routingObject.CreateRoute();
		if (!route.PlanToSlotFromPoint(startPos, houseboat, Slot.RoutingSlot_0).Succeeded())
		{
			return false;
		}
		route.InsertPortalSubPathAtIndex(route.GetNumPaths(), houseboat.ObjectId);
		Vector3 positionOfSlot = houseboatJig.GetPositionOfSlot(Slot.RoutingSlot_2);
		r.AddObjectToIgnoreForRoute(houseboatJig.ObjectId);
		r.ReplanFromPoint(positionOfSlot);
		r.InsertRouteSubPathsAtIndex(0u, route);
		r.ResetCurrentPath();
		route.ClearPaths();
		return true;
	}

	private static bool ExitHouseboatThroughBoat(GameObject routingObject, Route r, Lot houseboatLot, Houseboat houseboat, HouseboatJig houseboatJig)
	{
		Route route = houseboat.CreateGetInBoatRoute(routingObject as Sim);
		if (route == null || !route.PlanResult.Succeeded())
		{
			return false;
		}
		route.InsertPortalSubPathAtIndex(route.GetNumPaths(), houseboat.ObjectId);
		r.SetOption(Route.RouteOption.EnableWaterPlanning, value: false);
		Vector3 positionOfSlot = houseboat.GetPositionOfSlot(Slot.RoutingSlot_0);
		r.ReplanFromPoint(positionOfSlot);
		r.InsertRouteSubPathsAtIndex(0u, route);
		r.ResetCurrentPath();
		route.ClearPaths();
		return true;
	}

	private static bool EnterHouseboatThroughBoat(Vector3 startPos, GameObject routingObject, Route r, Lot houseboatLot, Houseboat houseboat, HouseboatJig houseboatJig)
	{
		Route route = routingObject.CreateRoute();
		Vector3 positionOfSlot = houseboat.GetPositionOfSlot(Slot.RoutingSlot_0);
		if ((positionOfSlot - routingObject.Position).LengthSqr() > Houseboat.kBoatToHouseboatMaxRadius * Houseboat.kBoatToHouseboatMaxRadius)
		{
			route.SetOption(Route.RouteOption.MakeDynamicObjectAdjustments, value: true);
			route.SetOption(Route.RouteOption.DoNotEmitDegenerateRoutesForRadialRangeGoals, value: true);
			route.SetOption(Route.RouteOption.DoLineOfSightCheckUserOverride, value: false);
			route.SetOption(Route.RouteOption.CheckForFootprintsNearGoals, value: true);
			route.SetOption2(Route.RouteOption2.EnablePlanningAsBoat, value: true);
			route.SetOption2(Route.RouteOption2.EndAsBoat, value: true);
			route.SetOption2(Route.RouteOption2.DestinationMustBeInDeepWater, value: true);
			route.SetOption2(Route.RouteOption2.DestinationMustBeOnLand, value: false);
			if (World.ArePointsInSameBodyOfWater(routingObject.Position, positionOfSlot))
			{
				route.SetOption2(Route.RouteOption2.DisablePlanningOnLand, value: true);
			}
			RadialRangeDestination radialRangeDestination = new RadialRangeDestination();
			radialRangeDestination.mCenterPoint = positionOfSlot;
			radialRangeDestination.mfMinRadius = Houseboat.kBoatToHouseboatMinRadius;
			radialRangeDestination.mfMaxRadius = Houseboat.kBoatToHouseboatMaxRadius;
			radialRangeDestination.mfPreferredSpacing = 0.15f;
			radialRangeDestination.ScoreFunctionWeights[2] = 1f;
			radialRangeDestination.mConeVector = -houseboat.GetForwardOfSlot(Slot.RoutingSlot_0);
			radialRangeDestination.mfConeAngle = (float)Math.PI / 2f;
			route.AddDestination(radialRangeDestination);
			if (!route.PlanFromPoint(startPos).Succeeded())
			{
				return false;
			}
		}
		route.InsertPortalSubPathAtIndex(route.GetNumPaths(), houseboat.ObjectId);
		Vector3 positionOfSlot2 = houseboatJig.GetPositionOfSlot(Slot.RoutingSlot_2);
		r.AddObjectToIgnoreForRoute(houseboatJig.ObjectId);
		r.SetOption(Route.RouteOption.EnableWaterPlanning, value: false);
		r.SetOption2(Route.RouteOption2.EnablePlanningAsBoat, value: false);
		r.SetOption2(Route.RouteOption2.DestinationMustBeInDeepWater, value: false);
		r.SetOption2(Route.RouteOption2.DestinationMustBeOnLand, value: true);
		r.SetOption2(Route.RouteOption2.EndAsBoat, value: false);
		r.ReplanFromPoint(positionOfSlot2);
		r.InsertRouteSubPathsAtIndex(0u, route);
		r.ResetCurrentPath();
		route.ClearPaths();
		return true;
	}

	public override Route CreateRoute()
	{
		Route route = null;
		uint simFlags = OwnerSim.SimDescription.SimFlags;
		route = Route.Create(Owner.Proxy, simFlags);
		SetRouteOptions(route, simFlags);
		return route;
	}

	public Route CreateRoute(CASAgeGenderFlags ageGenderFlags)
	{
		Route route = null;
		route = Route.Create(Owner.Proxy, (uint)ageGenderFlags);
		SetRouteOptions(route, (uint)ageGenderFlags);
		return route;
	}

	public Route CreateRouteAsAdult()
	{
		Route route = null;
		uint simFlags = OwnerSim.SimDescription.SimFlags;
		simFlags &= 0xFFFFFF80u;
		simFlags |= 0x20;
		route = Route.Create(Owner.Proxy, simFlags);
		SetRouteOptions(route, simFlags);
		return route;
	}

	public bool CheckCanPlayReactionAtEndOfRoute()
	{
		if (GetCurrentRouteAction() is FollowRouteAction { RouteToBeFollowed: not null } followRouteAction)
		{
			return followRouteAction.RouteToBeFollowed.CanPlayReactionsAtEndOfRoute;
		}
		return false;
	}

	public Route.RouteOptionPair GetRouteOptions()
	{
		Route.RouteOptionPair flags = new Route.RouteOptionPair(Route.RouteOption.None, Route.RouteOption2.None);
		AddRouteOption(ref flags, Route.RouteOption.PushSimsAtDestination);
		AddRouteOption(ref flags, Route.RouteOption.UseAutoSlotFootprintLocking);
		if (OwnerSim.Parent is Car)
		{
			AddRouteOption(ref flags, Route.RouteOption.BeginAsCar);
		}
		else if (OwnerSim.Parent is IBoat)
		{
			flags.mOptions2 |= Route.RouteOption2.BeginAsBoat;
			flags.mOptions2 |= Route.RouteOption2.UseFollowerStartOrientation;
		}
		if (OwnerSim.CanDriveOrCallTaxi())
		{
			AddRouteOption(ref flags, Route.RouteOption.EnablePlanningAsCar);
		}
		if (SimSatisfiesSpecialConditions())
		{
			AddRouteOption(ref flags, Route.RouteOption.PassThroughObjects);
			AddRouteOption(ref flags, Route.RouteOption.PassThroughWalls);
		}
		if (OwnerSim.IsHorse && OwnerSim.IsInBeingRiddenPosture)
		{
			AddRouteOption(ref flags, Route.RouteOption.RouteWhileMounted);
		}
		if (OwnerSim.HasGhostBuff && !(OwnerSim.Parent is IBoat))
		{
			AddRouteOption(ref flags, Route.RouteOption.RouteAsGhost);
		}
		if (OwnerSim.IsPet && !OwnerSim.IsInBeingRiddenPosture)
		{
			AddRouteOption(ref flags, Route.RouteOption.IgnoreSidewalkAndLotRestrictions);
		}
		return flags;
	}

	private void AddRouteOption(ref Route.RouteOptionPair flags, Route.RouteOption option)
	{
		if (option != Route.RouteOption.EnablePlanningAsCar || GameUtils.GetCurrentWorld() != WorldName.Egypt || !OwnerSim.IsNPC)
		{
			flags.mOptions |= option;
		}
	}

	private void SetRouteOptions(Route r, uint ageGenderFlags)
	{
		SimDescription simDescription = OwnerSim.SimDescription;
		Posture posture = OwnerSim.Posture;
		if (OwnerSim.CurrentInteraction is IHasCustomRouteOptions)
		{
			return;
		}
		r.SetOption(Route.RouteOption.BeginAsCar, OwnerSim.Parent is Vehicle && !(OwnerSim.Parent is IBoat));
		r.SetOption(Route.RouteOption.EnablePlanningAsCar, simDescription.ChildOrAbove);
		r.SetOption(Route.RouteOption.DisablePlanningAsPedestrian, value: false);
		r.SetOption(Route.RouteOption.PushSimsAtDestination, value: true);
		r.SetOption(Route.RouteOption.UseAutoSlotFootprintLocking, value: true);
		r.SetOption(Route.RouteOption.ReplanToFindObstacleWhenPathPlanFails, value: true);
		r.SetOption(Route.RouteOption.IgnoreParent, value: false);
		r.SetOption(Route.RouteOption.IgnoreChildren, value: false);
		r.SetOption(Route.RouteOption.CreateSubPaths, value: true);
		r.SetOption(Route.RouteOption.CheckForFootprintsNearGoals, value: true);
		r.SetOption(Route.RouteOption.PenalizeGoalsOnDifferentLevels, value: true);
		bool flag = false;
		if (GameUtils.IsInstalled(ProductVersion.EP10))
		{
			IBoat boat = OwnerSim.Parent as IBoat;
			if (boat != null)
			{
				flag = true;
				r.Follower = boat.Proxy;
				r.FollowerAgeGenderSpecies = (uint)boat.GetBoatSpecies();
				r.SetOption2(Route.RouteOption2.EnablePlanningAsBoat, value: true);
				r.SetOption2(Route.RouteOption2.BeginAsBoat, value: true);
				r.SetOption2(Route.RouteOption2.UseFollowerStartOrientation, value: true);
				r.SetOption(Route.RouteOption.OffsetDestinationForLongAnimals, value: true);
				r.AddObjectToIgnoreForRoute(OwnerSim.ObjectId);
			}
			bool flag2 = OccultMermaid.IsEveryOneGroupedWithMeATeenOrAboveMermaid(OwnerSim);
			bool flag3 = false;
			if (!flag2)
			{
				flag3 = posture is CarryingChildPosture || posture is CarryingPetPosture || OwnerSim.Autonomy.SituationComponent.InSituationOfType(typeof(GoHereWithSituation));
			}
			bool childOrAbove = simDescription.ChildOrAbove;
			childOrAbove &= !(posture is ScubaDiving);
			childOrAbove &= !(OwnerSim.InteractionQueue.GetHeadInteraction() is Lifeguard.GiveCPR);
			childOrAbove &= !(OwnerSim.InteractionQueue.GetHeadInteraction() is Lifeguard.FakeInjury);
			childOrAbove &= !(simDescription.CreatedByService is GrimReaper);
			childOrAbove &= !flag2 || flag3;
			childOrAbove &= !(posture is BeingRiddenPosture) && !(posture is RidingPosture);
			bool flag4 = simDescription.ChildOrAbove && simDescription.IsHuman;
			flag4 &= !(posture is CarryingChildPosture) && !(posture is CarryingPetPosture);
			r.SetOption(Route.RouteOption.EnableWaterPlanning, flag4);
			r.SetOption2(Route.RouteOption2.DestinationMustBeOnLand, !flag4);
			r.SetOption2(Route.RouteOption2.EnablePlanningAsBoat, boat != null || childOrAbove);
			if (flag2 && flag4)
			{
				r.SetOption2(Route.RouteOption2.RouteAsMermaid, value: true);
			}
			else
			{
				r.SetOption2(Route.RouteOption2.RouteAsLifeguard, Lifeguard.ShouldUseRescueSwimWade(OwnerSim));
			}
		}
		if (GameUtils.IsInstalled(ProductVersion.EP3))
		{
			r.SetOption(Route.RouteOption.EnableSubwayPlanning, value: true);
		}
		if (GameUtils.IsInstalled(ProductVersion.EP11) && GameUtils.IsFutureWorld())
		{
			r.SetOption2(Route.RouteOption2.EnableHoverTrainPlanning, value: true);
		}
		if (GameUtils.IsInstalled(ProductVersion.EP5) && (OwnerSim.IsWildAnimal || OwnerSim.IsStray || OwnerSim.IsUnicorn || WildHorses.IsWildHorse(OwnerSim)))
		{
			r.SetOption2(Route.RouteOption2.EnablePlanningAsBoat, value: false);
			r.SetOption2(Route.RouteOption2.DestinationMustBeOnLand, value: true);
		}
		if (SimSatisfiesSpecialConditions())
		{
			r.SetOption(Route.RouteOption.PassThroughObjects, value: true);
			r.SetOption(Route.RouteOption.PassThroughWalls, value: true);
		}
		if (OwnerSim.HasGhostBuff && !flag)
		{
			r.SetOption(Route.RouteOption.RouteAsGhost, value: true);
		}
		if (GameUtils.IsInstalled(ProductVersion.EP4) && OwnerSim.CarryingChildPosture != null && Stroller.GetStroller(OwnerSim, OwnerSim.LotCurrent) != null)
		{
			r.SetOption(Route.RouteOption.PlanUsingStroller, value: true);
		}
		if (OwnerSim.IsHuman)
		{
			if (posture is SwimmingInPool swimmingInPool)
			{
				if (swimmingInPool.ContainerIsOcean)
				{
					r.SetOption(Route.RouteOption.EnableWaterPlanning, value: true);
				}
			}
			else if (posture is Ocean.PondAndOceanRoutingPosture { WalkStyleToUse: Sim.WalkStyle.Wade })
			{
				r.SetOption(Route.RouteOption.EnableWaterPlanning, value: true);
			}
		}
		if (GameUtils.IsInstalled(ProductVersion.EP8))
		{
			Vehicle ownedAndUsableVehicle = OwnerSim.GetOwnedAndUsableVehicle(OwnerSim.LotHome, bAddPending: false, bAllowBikes: false, bIgnoreCanDrive: false, bAllowUFO: true);
			if (ownedAndUsableVehicle is CarUFO)
			{
				r.SetOption(Route.RouteOption.EnableUFOPlanning, value: true);
			}
			if (OwnerSim.IsHuman && OwnerSim.SimDescription.ChildOrAbove && PondManager.ArePondsFrozen())
			{
				bool flag5 = true;
				while (posture != null)
				{
					if (posture.Satisfaction(CommodityKind.Standing, null) <= 0f)
					{
						flag5 = false;
						break;
					}
					posture = posture.PreviousPosture;
				}
				if (flag5)
				{
					r.SetOption(Route.RouteOption.EnablePondPlanning, value: true);
				}
			}
		}
		r.ExitReasonsInterrupt = -5652481;
		if (0 != (ageGenderFlags & 3) && !OwnerSim.LotCurrent.IsWorldLot)
		{
			r.SetValidRooms(OwnerSim.LotCurrent.LotId, null);
		}
		if (OwnerSim.IsHorse && OwnerSim.SimDescription.AdultOrAbove && !OwnerSim.SimDescription.IsGhost)
		{
			r.SetOption(Route.RouteOption.RouteAsLargeAnimal, value: true);
		}
		if ((OwnerSim.IsHorse || OwnerSim.IsDeer || (OwnerSim.IsFullSizeDog && OwnerSim.SimDescription.AdultOrAbove)) && !OwnerSim.SimDescription.IsGhost)
		{
			r.SetOption(Route.RouteOption.OffsetDestinationForLongAnimals, value: true);
		}
		if (OwnerSim.IsHorse && OwnerSim.IsInBeingRiddenPosture)
		{
			r.SetOption(Route.RouteOption.RouteWhileMounted, value: true);
		}
		if (posture is LeadingHorsePosture)
		{
			r.SetOption(Route.RouteOption.EnablePlanningAsCar, value: false);
			r.SetOption(Route.RouteOption.RouteAsLargeAnimal, value: true);
			r.SetOption(Route.RouteOption.RouteAsSimLeadingHorse, value: true);
		}
		if (OwnerSim.IsPet && !OwnerSim.IsInBeingRiddenPosture)
		{
			r.SetOption(Route.RouteOption.IgnoreSidewalkAndLotRestrictions, value: true);
		}
	}

	private bool SimSatisfiesSpecialConditions()
	{
		if (OwnerSim.Service is Repoman repoman)
		{
			return repoman.NeedsSpecialRouting;
		}
		if (OwnerSim.Service is SocialWorkerChildAbuse socialWorkerChildAbuse)
		{
			return socialWorkerChildAbuse.NeedsSpecialRouting;
		}
		return false;
	}

	public bool RouteToSlotAndCheckInUse(IGameObject destObj, Slot slotName)
	{
		return RouteToSlotAndCheckInUse(destObj, slotName, ignorePetFaceCheck: false);
	}

	public bool RouteToSlotAndCheckInUse(IGameObject destObj, Slot slotName, bool ignorePetFaceCheck)
	{
		if (!PreRouteCheckForLine(destObj))
		{
			return false;
		}
		if (!RouteToSlot(destObj, slotName, ignorePetFaceCheck))
		{
			return false;
		}
		if (destObj.InUse)
		{
			OwnerSim.AddExitReason(ExitReason.ObjectInUse);
			return false;
		}
		return true;
	}

	public bool RouteToSlotList(IGameObject destObj, Slot[] slots, out int slotIndex)
	{
		return RouteToSlotList(destObj, slots, out slotIndex, ignorePetFaceCheck: false);
	}

	public bool RouteToSlotList(IGameObject destObj, Slot[] slots, out int slotIndex, bool ignorePetFaceCheck)
	{
		if (!PreRouteCheckForLine(destObj))
		{
			slotIndex = -1;
			return false;
		}
		if (!RouteToSlot(destObj, slots, out slotIndex, ignorePetFaceCheck))
		{
			return false;
		}
		return true;
	}

	public bool RouteToSlotListAndCheckInUse(IGameObject destObj, Slot[] slots, out int slotIndex)
	{
		return RouteToSlotListAndCheckInUse(destObj, slots, out slotIndex, false);
	}

	public bool RouteToSlotListAndCheckInUse(IGameObject destObj, Slot[] slots, out int slotIndex, bool ignorePetFaceCheck)
	{
		if (!RouteToSlotList(destObj, slots, out slotIndex, ignorePetFaceCheck))
		{
			return false;
		}
		if (destObj.InUse && !destObj.IsActorUsingMe(OwnerSim))
		{
			OwnerSim.AddExitReason(ExitReason.ObjectInUse);
			return false;
		}
		return true;
	}

	public bool RouteToSlotListAndCheckInUse(IGameObject destObj, Slot[] slots, out Slot slot)
	{
		return RouteToSlotListAndCheckInUse(destObj, slots, out slot, false);
	}

	public bool RouteToSlotListAndCheckInUse(IGameObject destObj, Slot[] slots, out Slot slot, bool ignorePetFaceCheck)
	{
		if (!PreRouteCheckForLine(destObj))
		{
			slot = Slot.None;
			return false;
		}
		bool result = RouteToSlotListAndCheckInUse(destObj, slots, out int slotIndex, ignorePetFaceCheck);
		if (slotIndex >= 0 && slotIndex < slots.Length)
		{
			slot = slots[slotIndex];
		}
		else
		{
			slot = Slot.None;
		}
		return result;
	}

	public bool PreRouteCheckForLine(IGameObject destObj)
	{
		if (destObj.SimLine != null)
		{
			InteractionInstance currentInteraction = OwnerSim.CurrentInteraction;
			if (currentInteraction != null && currentInteraction.Target == destObj && !destObj.SimLine.RouteAndOnlyUseIfLineIsEmpty(currentInteraction, ExitReason.Default))
			{
				OwnerSim.AddExitReason(ExitReason.ObjectInUse);
				return false;
			}
		}
		return true;
	}

	public bool RouteToObjectRadiusAndCheckInUse(IGameObject destObj, float radius)
	{
		bool flag = RouteToObjectRadius(destObj, radius);
		if (flag && destObj.InUse)
		{
			OwnerSim.AddExitReason(ExitReason.ObjectInUse);
			return false;
		}
		return flag;
	}

	public bool RouteToObjectRadialRangeAndCheckInUse(IGameObject destObj, float minRadius, float maxRadius)
	{
		bool flag = RouteToObjectRadialRange(destObj, minRadius, maxRadius);
		if (flag && destObj.InUse)
		{
			OwnerSim.AddExitReason(ExitReason.ObjectInUse);
			return false;
		}
		return flag;
	}

	public void RouteAway(float minDist, float maxDist, bool limitOutdoors, InteractionPriority priority, bool isAutonomous, bool isCancellable, bool hidden, RouteDistancePreference distancePreference)
	{
		Terrain.RouteAway instance = CreateRouteAway(minDist, maxDist, limitOutdoors, priority, isAutonomous, isCancellable, hidden, distancePreference);
		OwnerSim.InteractionQueue.PushAsContinuation(instance, isCancellable);
	}

	public Terrain.RouteAway CreateRouteAway(float minDist, float maxDist, bool limitOutdoors, InteractionPriority priority, bool isAutonomous, bool isCancellable, bool hidden, RouteDistancePreference distancePreference)
	{
		Terrain.RouteAway routeAway = Terrain.RouteAway.Singleton.CreateInstance(Terrain.Singleton, OwnerSim, priority, isAutonomous, isCancellable) as Terrain.RouteAway;
		routeAway.DistancePreference = distancePreference;
		routeAway.Hidden = hidden;
		routeAway.MinDistance = minDist;
		routeAway.MaxDistance = maxDist;
		routeAway.LimitOutdoors = limitOutdoors;
		return routeAway;
	}

	public bool RouteToUnusedPart(List<PartData> parts, PartData preferredPart, bool ignoreSlotObstruction, out Slot slotRoutedTo, out PartData partRoutedTo, out bool reachedObject)
	{
		bool flag = true;
		partRoutedTo = null;
		_ = mOwnerSim.Position;
		uint num = 0u;
		bool alreadyClose;
		bool flag2;
		bool flag3;
		bool flag4;
		bool flag5;
		do
		{
			Route route = CreateRoute();
			if (ignoreSlotObstruction)
			{
				route.SetOption(Route.RouteOption.UserOverrideSlotObstruction, value: true);
				route.SetOption(Route.RouteOption.DoSlotObstructionChecksUserOverride, value: false);
			}
			route.SetOption(Route.RouteOption.OffsetDestinationForLongAnimals, value: false);
			PlanToUnusedPart(route, parts, preferredPart, !flag, out alreadyClose);
			route.Plan();
			flag2 = DoRoute(route);
			flag3 = false;
			flag4 = false;
			flag = false;
			flag5 = false;
			slotRoutedTo = (Slot)route.PlanResult.mDestSlotNameHash;
			if (flag2)
			{
				flag4 = true;
				foreach (PartData part in parts)
				{
					bool flag6 = false;
					for (int i = 0; i < part.RoutingSlot.Length; i++)
					{
						if (part.RoutingSlot[i] == slotRoutedTo)
						{
							Vector3 positionOfSlot = part.RouteTarget.GetPositionOfSlot(part.RoutingSlot[i], mOwnerSim.SimDescription.AgeGenderSpecies, isExitSlot: false);
							Vector3 mDestination = route.PlanResult.mDestination;
							Vector3 vector = positionOfSlot - mDestination;
							float num2 = vector * vector;
							if (num2 < 1E-05f)
							{
								partRoutedTo = part;
								flag6 = true;
								break;
							}
						}
					}
					if (flag6)
					{
						if (!part.InUse)
						{
							flag4 = false;
							break;
						}
						if (part.ContainedSim != null && part.ContainedSim.IsPet)
						{
							flag5 = true;
						}
					}
					else
					{
						flag3 = true;
					}
				}
			}
			num++;
		}
		while (flag3 && flag4 && num < 5);
		reachedObject = alreadyClose || flag2;
		if ((slotRoutedTo == Slot.None && flag2) || (reachedObject && flag5))
		{
			if (mOwnerSim.CheckAndUpdatePlayRouteFailFrequency())
			{
				ThumbnailKey thumbnailKey = ThumbnailKey.kInvalidThumbnailKey;
				bool flag7 = false;
				foreach (PartData part2 in parts)
				{
					if (!part2.InUse)
					{
						flag7 = true;
					}
					if (part2.ContainedSim != null && part2.Container != null)
					{
						if (!part2.ContainedSim.HasBeenDestroyed && ((part2.ContainedSim.Posture != null && part2.ContainedSim.Posture.Container == part2.Container) || part2.Container.ActorsUsingMe.Contains(part2.ContainedSim)))
						{
							thumbnailKey = part2.ContainedSim.GetThoughtBalloonThumbnailKey();
							continue;
						}
						_ = part2.ContainedSim.HasBeenDestroyed;
						part2.SetContainedSim(null, part2.Container.PartComponent);
					}
				}
				if (flag7)
				{
					thumbnailKey = ThumbnailKey.kInvalidThumbnailKey;
				}
				ThoughtBalloonManager.BalloonData balloonData = null;
				balloonData = ((!(thumbnailKey != ThumbnailKey.kInvalidThumbnailKey)) ? new ThoughtBalloonManager.BalloonData("t_balloon_routefail") : new ThoughtBalloonManager.DoubleBalloonData("t_balloon_routefail", thumbnailKey));
				if (balloonData != null)
				{
					balloonData.LowAxis = ThoughtBalloonAxis.kDislike;
					balloonData.BalloonType = ThoughtBalloonTypes.kSpeechBalloon;
					balloonData.mPriority = ThoughtBalloonPriority.High;
					mOwnerSim.ThoughtBalloonManager.ShowBalloon(balloonData);
				}
				if (mOwnerSim.SimDescription.ChildOrAbove)
				{
					StateMachineClient stateMachineClient = StateMachineClient.Acquire(mOwnerSim, "routeFail");
					stateMachineClient.SetActor("x", mOwnerSim);
					stateMachineClient.EnterState("x", "RouteFail");
				}
			}
			mOwnerSim.AddExitReason(ExitReason.RouteFailed);
			return false;
		}
		if (flag2)
		{
			return !flag4;
		}
		return false;
	}

	public static void PlanToUnusedPart(Route r, List<PartData> parts, PartData preferredPart, bool lastSegment, out bool alreadyClose)
	{
		r.ClearDestinationList();
		bool flag = false;
		Vector3 vector = Vector3.Invalid;
		float num = 0f;
		bool flag2 = false;
		foreach (PartData part in parts)
		{
			if (lastSegment && part.InUse)
			{
				continue;
			}
			SlotArrayDestination slotArrayDestination = new SlotArrayDestination();
			SlotArrayDestination.SlotTarget[] array = new SlotArrayDestination.SlotTarget[part.RoutingSlot.Length];
			for (int i = 0; i < part.RoutingSlot.Length; i++)
			{
				array[i] = new SlotArrayDestination.SlotTarget();
				array[i].mSlot = part.RoutingSlot[i];
				array[i].mWeight = 1f;
			}
			slotArrayDestination.mSlotTargets = array;
			slotArrayDestination.mTargetObject = part.RouteTarget;
			slotArrayDestination.Tag = (uint)part.GetHashCode();
			slotArrayDestination.mAgeGenderSpecies = r.FollowerAgeGenderSpecies;
			Vector3 vector2 = part.Container.BoundingBox.max - part.Container.BoundingBox.min;
			vector2.y = 0f;
			num = Math.Max(num, vector2.LengthSqr());
			flag2 |= part.Container.PortalComponent != null;
			bool flag3 = false;
			if (!part.InUse && part.Container.RoutingReferenceList != null)
			{
				foreach (Sim routingReference in part.Container.RoutingReferenceList)
				{
					if (routingReference.RoutingComponent == null)
					{
						continue;
					}
					RouteAction currentRouteAction = routingReference.RoutingComponent.GetCurrentRouteAction();
					if (currentRouteAction is FollowSubPathRouteAction { RouteToBeFollowed: { PlanResult: var planResult } })
					{
						Slot[] routingSlot = part.RoutingSlot;
						foreach (Slot slot in routingSlot)
						{
							if (slot == (Slot)planResult.mDestSlotNameHash)
							{
								flag3 = true;
								break;
							}
						}
					}
					if (flag3)
					{
						break;
					}
				}
			}
			if (part.InUse)
			{
				slotArrayDestination.Weight = 0f;
			}
			else if (flag3)
			{
				slotArrayDestination.Weight = 250f;
			}
			else if (part == preferredPart)
			{
				slotArrayDestination.Weight = 1000f;
			}
			else
			{
				slotArrayDestination.Weight = 500f;
			}
			r.AddDestination(slotArrayDestination);
			flag |= slotArrayDestination.Weight > 0f;
			if (vector == Vector3.Invalid)
			{
				vector = part.Container.Position;
			}
		}
		float num2 = (float)Math.Sqrt(num) / 2f;
		float num3 = Math.Max(3f, num2 + 1f);
		float num4 = (vector - ((Sim)r.Follower.Target).Position).LengthSqr();
		alreadyClose = num4 <= num3 * num3;
		if (!alreadyClose && vector != Vector3.Invalid)
		{
			RadialRangeDestination radialRangeDestination = new RadialRangeDestination();
			radialRangeDestination.mCenterPoint = vector;
			radialRangeDestination.mFacingPreference = RouteOrientationPreference.TowardsObject;
			radialRangeDestination.mfMaxRadius = num3;
			radialRangeDestination.mfMinRadius = num2;
			radialRangeDestination.ScoreFunctionWeights[2] = 1f;
			radialRangeDestination.Weight = 0.001f;
			radialRangeDestination.mTargetObject = r.DestObj;
			r.AddDestination(radialRangeDestination);
		}
		if (!lastSegment)
		{
			RouteToUnusedPartHelper routeToUnusedPartHelper = new RouteToUnusedPartHelper();
			routeToUnusedPartHelper.parts = parts;
			routeToUnusedPartHelper.preferredPart = preferredPart;
			r.RegisterCallback(routeToUnusedPartHelper.RouteToUnusedPartLastSegmentCallback, RouteCallbackType.TriggerOnce, RouteCallbackConditions.SegmentComplete);
		}
	}

	public void RequestRouteInterruptAction(RouteInterruptActionCallback callback, StopMode stopMode)
	{
		RequestRouteInterruptAction(callback, stopMode, callStop: true);
	}

	public void RequestRouteInterruptAction(RouteInterruptActionCallback callback, StopMode stopMode, bool callStop)
	{
		if (callback != null && mRouteActions.Count != 0)
		{
			RouteInterruptAction routeAction = new RouteInterruptAction(OwnerSim, callback, stopMode, callStop);
			InsertRouteActionNext(routeAction);
		}
	}

	public bool DoRouteWithFollowers(Route r, List<Sim> followers, GoHereWithSituation.OnFailBehavior failBehavior, Vector3 teleportLocation)
	{
		if (followers == null || followers.Count == 0)
		{
			return DoRoute(r);
		}
		if (OwnerSim.Autonomy.SituationComponent.InSituationOfType(typeof(GoHereWithSituation)))
		{
			return false;
		}
		bool flag = r.PlanResult.Succeeded();
		if (!flag)
		{
			RidingPosture ridingPosture = OwnerSim.RidingPosture;
			if (ridingPosture != null)
			{
				ObjectGuid objectId = ridingPosture.Mount.ObjectId;
				r.AddObjectToIgnoreForRoute(objectId);
				r.Replan();
				r.RemoveObjectToIgnoreForRoute(objectId);
				flag = r.PlanResult.Succeeded();
			}
		}
		if (flag)
		{
			bool flag2 = false;
			InteractionPriority priority = OwnerSim.InheritedPriority();
			InteractionInstance interactionInstance = CreateGoHereWithInteractionInstance(r, followers, priority, cancellableByPlayer: true, out var ownerInteraction, failBehavior, teleportLocation);
			try
			{
				mbAllowBikes = false;
				if (ownerInteraction != null)
				{
					interactionInstance.InstanceActor.InteractionQueue.Add(interactionInstance);
				}
				else
				{
					ownerInteraction = interactionInstance;
				}
				InteractionInstance currentInteraction = OwnerSim.CurrentInteraction;
				currentInteraction.PartOfGoHereSituation = true;
				ownerInteraction.GroupId = currentInteraction.GroupId;
				return ownerInteraction.RunInteractionWithoutCleanup() && !interactionInstance.InstanceActor.HasExitReason(ExitReason.RouteFailed);
			}
			finally
			{
				mbAllowBikes = true;
				ownerInteraction.Cleanup();
			}
		}
		if (OwnerSim.IsInRidingPosture && r.Follower.Target == OwnerSim && r.DoRouteFail && mOwnerSim.CheckPlayRouteFailFrequency())
		{
			PlayRouteFailureIfAppropriate(null);
			return false;
		}
		return DoRoute(r);
	}

	public bool PushGoHereWithAsContinuation(Route r, List<Sim> followers, InteractionPriority priority, bool cancellableByPlayer)
	{
		if (r.PlanResult.Succeeded())
		{
			InteractionInstance interactionInstance = CreateGoHereWithInteractionInstance(r, followers, new InteractionPriority(InteractionPriorityLevel.UserDirected), cancellableByPlayer: false, out var ownerInteraction, GoHereWithSituation.OnFailBehavior.None, Vector3.Invalid);
			if (ownerInteraction != null)
			{
				OwnerSim.InteractionQueue.PushAsContinuation(ownerInteraction, mustRun: true);
				interactionInstance.InstanceActor.InteractionQueue.PushAsContinuation(interactionInstance, mustRun: true);
			}
			else
			{
				OwnerSim.InteractionQueue.PushAsContinuation(interactionInstance, mustRun: false);
			}
			return true;
		}
		return false;
	}

	private InteractionInstance CreateGoHereWithInteractionInstance(Route r, List<Sim> followers, InteractionPriority priority, bool cancellableByPlayer, out InteractionInstance ownerInteraction, GoHereWithSituation.OnFailBehavior failureBehavior, Vector3 teleportLocation)
	{
		Sim properLeader = GetProperLeader(OwnerSim, followers);
		InteractionInstanceParameters parameters = new InteractionInstanceParameters(new InteractionObjectPair(LeaderGoHereWith.Singleton, Terrain.Singleton), properLeader, priority, autonomous: false, cancellableByPlayer);
		LeaderGoHereWith leaderGoHereWith = LeaderGoHereWith.Singleton.CreateInstanceFromParameters(ref parameters) as LeaderGoHereWith;
		leaderGoHereWith.SetOwner(OwnerSim);
		leaderGoHereWith.OnFailBehavior = failureBehavior;
		if (teleportLocation != Vector3.Invalid)
		{
			leaderGoHereWith.TeleportDestination = teleportLocation;
		}
		else if (failureBehavior == GoHereWithSituation.OnFailBehavior.Teleport)
		{
			leaderGoHereWith.TeleportDestination = r.GetDestPoint();
		}
		if (properLeader != OwnerSim)
		{
			followers = new List<Sim>(followers);
			followers.Remove(properLeader);
			Route route = r.ShallowCopy();
			route.ExitReasonsInterrupt = r.ExitReasonsInterrupt;
			UpdateRoutingOptionsFromLeader(properLeader, route);
			route.Follower = properLeader.Proxy;
			route.Replan();
			leaderGoHereWith.SetRouteToFollow(route);
		}
		else
		{
			leaderGoHereWith.SetRouteToFollow(r);
		}
		leaderGoHereWith.SetFollowers(followers);
		leaderGoHereWith.CreateSituation();
		if (properLeader != OwnerSim)
		{
			SlaveLeaderGoHereWith.Definition definition = new SlaveLeaderGoHereWith.Definition(leaderGoHereWith.Situation);
			ownerInteraction = definition.CreateInstance(Terrain.Singleton, OwnerSim, priority, isAutonomous: false, cancellableByPlayer);
		}
		else
		{
			ownerInteraction = null;
		}
		return leaderGoHereWith;
	}

	private void UpdateRoutingOptionsFromLeader(Sim newLeader, Route r)
	{
		bool isHorse = newLeader.IsHorse;
		bool flag = newLeader.IsFullSizeDog && newLeader.SimDescription.AdultOrAbove;
		r.SetOption(Route.RouteOption.RouteAsLargeAnimal, isHorse && newLeader.SimDescription.AdultOrAbove);
		r.SetOption(Route.RouteOption.OffsetDestinationForLongAnimals, isHorse | flag);
		r.SetOption(Route.RouteOption.EnablePlanningAsCar, !isHorse);
		r.SetOption(Route.RouteOption.IgnoreSidewalkAndLotRestrictions, newLeader.IsPet);
		if (newLeader.IsHuman && newLeader.SimDescription.ChildOrAbove)
		{
			Vehicle ownedAndUsableVehicle = newLeader.GetOwnedAndUsableVehicle(OwnerSim.LotHome, bAddPending: false, bAllowBikes: false, bIgnoreCanDrive: false, bAllowUFO: true);
			r.SetOption(Route.RouteOption.EnableUFOPlanning, ownedAndUsableVehicle != null && ownedAndUsableVehicle is CarUFO);
		}
	}

	public Sim GetProperLeader(Sim preferredLeader, List<Sim> followers)
	{
		if (preferredLeader.IsHorse)
		{
			bool flag = false;
			List<Sim> lazyList = null;
			foreach (Sim follower in followers)
			{
				switch (follower.SimDescription.Species)
				{
				case CASAgeGenderFlags.Cat:
				case CASAgeGenderFlags.Dog:
				case CASAgeGenderFlags.LittleDog:
					flag = true;
					break;
				case CASAgeGenderFlags.None:
				case CASAgeGenderFlags.Human:
					if (follower.SimDescription.TeenOrAbove)
					{
						Lazy.Add(ref lazyList, follower);
					}
					break;
				}
			}
			if (flag && lazyList != null)
			{
				foreach (Sim item in lazyList)
				{
					if (!GoHereWithSituation.RiderCanRideHorse(item, preferredLeader))
					{
						return item;
					}
				}
				foreach (Sim item2 in lazyList)
				{
					if (CanBePreferredLeader(preferredLeader, item2))
					{
						return item2;
					}
				}
				return RandomUtil.GetRandomObjectFromList(lazyList);
			}
			return preferredLeader;
		}
		if (preferredLeader.CurrentInteraction is IHoverTrainStationInteraction)
		{
			return preferredLeader;
		}
		Vehicle ownedAndUsableVehicle = preferredLeader.GetOwnedAndUsableVehicle(preferredLeader.LotCurrent);
		if (ownedAndUsableVehicle != null && ownedAndUsableVehicle is Car)
		{
			if (ownedAndUsableVehicle.DestroyOnRelease)
			{
				ownedAndUsableVehicle.Destroy();
				ownedAndUsableVehicle = null;
			}
			return preferredLeader;
		}
		if (ownedAndUsableVehicle != null && ownedAndUsableVehicle.DestroyOnRelease)
		{
			ownedAndUsableVehicle.Destroy();
			ownedAndUsableVehicle = null;
		}
		foreach (Sim follower2 in followers)
		{
			if (CanBePreferredLeader(preferredLeader, follower2))
			{
				return follower2;
			}
		}
		if (preferredLeader.IsHuman && preferredLeader.SimDescription.TeenOrAbove)
		{
			return preferredLeader;
		}
		foreach (Sim follower3 in followers)
		{
			if (follower3.IsHuman && follower3.SimDescription.TeenOrAbove)
			{
				return follower3;
			}
		}
		return preferredLeader;
	}

	private bool CanBePreferredLeader(Sim preferredLeader, Sim candidate)
	{
		Vehicle ownedAndUsableVehicle = candidate.GetOwnedAndUsableVehicle(candidate.LotCurrent);
		if (ownedAndUsableVehicle is Car)
		{
			float num = (preferredLeader.Position - candidate.Position).LengthSqr();
			if (num < kRangeForGoHereWithFollowerBeingLeader * kRangeForGoHereWithFollowerBeingLeader)
			{
				if (ownedAndUsableVehicle.DestroyOnRelease)
				{
					ownedAndUsableVehicle.Destroy();
					ownedAndUsableVehicle = null;
				}
				return true;
			}
		}
		if (ownedAndUsableVehicle != null && ownedAndUsableVehicle.DestroyOnRelease)
		{
			ownedAndUsableVehicle.Destroy();
			ownedAndUsableVehicle = null;
		}
		return false;
	}
}
