using System;
using System.Collections.Generic;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.FireFightingObjects;
using Sims3.Gameplay.Seasons;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;
using Sims3.SimIFace.RouteDestinations;

namespace Sims3.Gameplay.Abstracts
{
	public abstract class Windows : RoomConnectionObject, IExtinguishable, IStayInCommonSeason, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
	{
		public enum FireStates
		{
			None,
			Smoking,
			OnFire,
			PutOut
		}

		public sealed class LookOutWindow : InteractionGameObjectHit<Sim, Windows>
		{
			private sealed class Definition : InteractionDefinition<Sim, Windows, LookOutWindow>, IOverridesCalculateScore
			{
				protected override bool Test(Sim a, Windows target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (!a.IsPet)
					{
						if (!isAutonomous)
						{
							return false;
						}
						if (a.LotCurrent == target.mLotCurrent && a.RoomId != -1 && a.RoomId != 0)
						{
							int[] roomConnections = target.GetRoomConnections();
							int roomId = a.RoomId;
							if (roomConnections[0] != roomConnections[1] && target.ConnectsToRoom(0))
							{
								if (roomId != roomConnections[0])
								{
									return roomId == roomConnections[1];
								}
								return true;
							}
						}
						return false;
					}
					if (isAutonomous)
					{
						return target.Level == a.Level;
					}
					return true;
				}

				[ScoringFunction]
				public static float LookOutWindowFunScoring(Sim Actor, InteractionObjectPair interactionObjectPair)
				{
					if (Actor != null && Actor.IsPet)
					{
						return 1f;
					}
					return 0f;
				}

				public override string GetInteractionName(ref InteractionInstanceParameters parameters)
				{
					Windows windows = parameters.Target as Windows;
					int[] roomConnections = windows.GetRoomConnections();
					int roomIdForLookThrough = GetRoomIdForLookThrough(parameters.Actor as Sim, windows, parameters.Hit, parameters.Autonomous);
					if (roomConnections[0] == roomConnections[1] || (roomConnections[0] != 0 && roomConnections[1] != 0))
					{
						return Localization.LocalizeSpeciesString(parameters.Actor, parameters.Actor.IsFemale, "Gameplay/Abstracts/Windows/LookThroughWindow:InteractionName");
					}
					if (roomIdForLookThrough == 0)
					{
						return Localization.LocalizeSpeciesString(parameters.Actor, parameters.Actor.IsFemale, "Gameplay/Abstracts/Windows/LookInWindow:InteractionName");
					}
					return base.GetInteractionName(ref parameters);
				}

				public float CalculateScore(InteractionObjectPair interactionObjectPair, Sims3.Gameplay.Autonomy.Autonomy autonomy)
				{
					float num = autonomy.CalculateScoreForObjectInteraction(interactionObjectPair);
					if (autonomy.Actor.IsPet)
					{
						Windows windows = interactionObjectPair.Target as Windows;
						if (windows.ShouldPutPawsOnWindow(autonomy.Actor))
						{
							return num * kInteractionScoreMultiplierPawsOnWall;
						}
						return num * kInteractionScoreMultiplierPawsOnWallNotAllowed;
					}
					return num;
				}
			}

			[Tunable]
			private static float kInteractionTimeLength = 8f;

			public static readonly InteractionDefinition Singleton = new Definition();

			private int mRoomIdForLookThrough;

			private static int GetRoomIdForLookThrough(Sim actor, Windows window, GameObjectHit hit, bool bAutonomous)
			{
				if (bAutonomous)
				{
					if (window.ConnectsToRoom(actor.RoomId))
					{
						return actor.RoomId;
					}
					return 36863;
				}
				return window.GetRoomIdForHitPoint(hit.mPoint);
			}

			public override void ConfigureInteraction()
			{
				TimedStage timedStage = new TimedStage(GetInteractionName(), kInteractionTimeLength, false, true, false);
				Stages = new List<Stage>(new Stage[1] { timedStage });
				mRoomIdForLookThrough = GetRoomIdForLookThrough(Actor, Target, Hit, Autonomous);
			}

			protected override bool Run()
			{
				if (Actor.HasTrait(TraitNames.Insane))
				{
					RequestWalkStyle(Sim.WalkStyle.Run);
				}
				bool bPutPawsOnWindow = false;
				StandardEntry();
				if (!Target.RouteToWindow(Actor, mRoomIdForLookThrough, RouteDistancePreference.PreferNearestToRouteDestination, out bPutPawsOnWindow))
				{
					StandardExit();
					return false;
				}
				BeginCommodityUpdates();
				StartStages();
				bool succeeded = true;
				Actor.LookAtManager.SetInteractionLookAt(Target, kLookAtPriorityToLookOutOfWindow, LookAtJointFilter.TorsoBones | LookAtJointFilter.HeadBones);
				Target.WindowLookPreLoop(this, bPutPawsOnWindow);
				if (Actor.HasTrait(TraitNames.Insane))
				{
					DoLoop(ExitReason.Default, InsaneDelegate, null);
				}
				else
				{
					DoLoop(ExitReason.Default);
				}
				Target.WindowLookPostLoop(this, bPutPawsOnWindow);
				Actor.LookAtManager.ClearInteractionLookAt();
				EndCommodityUpdates(succeeded);
				StandardExit();
				return true;
			}

			private void InsaneDelegate(StateMachineClient smc, LoopData loopData)
			{
				if (RandomUtil.RandomChance01(TraitTuning.InsaneTraitSimChanceToWanderAround))
				{
					bool bPutPawsOnWindow;
					Target.RouteToWindow(Actor, Actor.RoomId, RouteDistancePreference.PreferFurthestFromRouteOrigin, out bPutPawsOnWindow);
				}
			}
		}

		public sealed class LookInWindow : Interaction<Sim, Windows>
		{
			private sealed class Definition : InteractionDefinition<Sim, Windows, LookInWindow>
			{
				protected override bool Test(Sim a, Windows target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					bool result = false;
					if (isAutonomous && a.IsSelectable)
					{
						return false;
					}
					if (a.LotCurrent == null)
					{
						return false;
					}
					if (a.LotHome != target.mLotCurrent && a.LotCurrent.IsResidentialLot && !a.IsOnAGreetedLot)
					{
						if (a.LotCurrent != target.mLotCurrent)
						{
							if (a.LotCurrent.LotId == ulong.MaxValue)
							{
								result = a.RoomId == -1;
							}
						}
						else
						{
							int[] roomConnections = target.GetRoomConnections();
							if (roomConnections[0] != roomConnections[1] && target.ConnectsToRoom(0))
							{
								result = a.RoomId == 0;
							}
						}
					}
					if (isAutonomous && a.LotCurrent.Household != null)
					{
						if (a.LotCurrent.Household == null || a.LotCurrent.Household.AllActors == null)
						{
							return false;
						}
						foreach (Sim sim in a.LotCurrent.Household.Sims)
						{
							if (sim.LotCurrent == a.LotCurrent && sim.RoomId == a.RoomId)
							{
								return false;
							}
						}
					}
					return result;
				}
			}

			[TunableComment("Chance of a sim (from the intruded household) coming out and shooing the intruding sim away. Positive float between 0 and 0.99")]
			[Tunable]
			private static float kProbabilityOfSomeoneShooingAway = 0.75f;

			[Tunable]
			private static float kInteractionTimeLength = 10f;

			public bool IsPeeping;

			public static readonly InteractionDefinition Singleton = new Definition();

			public override void ConfigureInteraction()
			{
				TimedStage timedStage = new TimedStage(GetInteractionName(), kInteractionTimeLength, false, true, false);
				Stages = new List<Stage>(new Stage[1] { timedStage });
			}

			protected override bool Run()
			{
				bool flag = false;
				if (Actor.TraitManager.HasElement(TraitNames.Burglar))
				{
					RequestWalkStyle(Sim.WalkStyle.Sneak);
				}
				bool bPutPawsOnWindow = false;
				StandardEntry();
				if (!Target.RouteToWindow(Actor, Actor.RoomId, RouteDistancePreference.PreferNearestToRouteDestination, out bPutPawsOnWindow))
				{
					StandardExit();
					return false;
				}
				if (!Autonomous)
				{
					IsPeeping = true;
					if (Actor.IsActiveSim)
					{
						LotManager.ActiveLot = Actor.LotCurrent;
					}
					World.LotSetDisplayLevel(Target.mLotCurrent.LotId, Target.Level);
				}
				StartStages();
				BeginCommodityUpdates();
				if (!Actor.Motives.HasMotive(CommodityKind.BeSuspicious) && RandomUtil.RandomChance01(kProbabilityOfSomeoneShooingAway))
				{
					Household household = Target.mLotCurrent.Household;
					if (household != null)
					{
						List<Sim> list = new List<Sim>(Target.mLotCurrent.GetSims());
						list.Remove(Actor);
						if (list.Count > 0)
						{
							list[0].InteractionQueue.Add(RunTowardsPeepingSimAndShooAway.Singleton.CreateInstance(Actor, list[0], new InteractionPriority(InteractionPriorityLevel.UserDirected), false, true));
							flag = true;
						}
					}
				}
				Target.WindowLookPreLoop(this, bPutPawsOnWindow);
				flag &= DoLoop(ExitReason.Default);
				Target.WindowLookPostLoop(this, bPutPawsOnWindow);
				EndCommodityUpdates(flag);
				if (!Autonomous)
				{
					Target.mLotCurrent.RoofUp();
					IsPeeping = false;
				}
				StandardExit();
				return flag;
			}
		}

		private sealed class LookThrough : Interaction<Sim, Windows>
		{
			private sealed class Definition : InteractionDefinition<Sim, Windows, LookThrough>
			{
				protected override bool Test(Sim a, Windows target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.LotCurrent != null)
					{
						if (target.LotCurrent.TombRoomManager == null || !target.LotCurrent.TombRoomManager.DoesObjectConnectAFoggedRoomToAnUnfoggedRoom(target, false))
						{
							return target.LotCurrent.CountObjects<ISlidingBookcase>() != 0;
						}
						return true;
					}
					return false;
				}
			}

			[TunableComment("Range:  0+  Description:  The time necessary, in Sim minutes, before looking into a room unfogs it")]
			[Tunable]
			private static float kTimeNecessaryToUnfog = 15f;

			[Tunable]
			[TunableComment("Range:  0 - 100  Description:  The Look At priority for the window when performing this interaction")]
			private static int kLookAtPriority = 90;

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				StandardEntry();
				bool bPutPawsOnWindow;
				if (!Target.RouteToWindow(Actor, Actor.RoomId, RouteDistancePreference.PreferNearestToRouteDestination, out bPutPawsOnWindow))
				{
					StandardExit();
					return false;
				}
				BeginCommodityUpdates();
				Actor.LookAtManager.SetInteractionLookAt(Target, kLookAtPriority, LookAtJointFilter.TorsoBones | LookAtJointFilter.HeadBones);
				Actor.LoopIdle();
				bool flag = DoTimedLoop(kTimeNecessaryToUnfog);
				if (flag)
				{
					LotLocation location = default(LotLocation);
					World.GetLotLocation(Actor.Position, ref location, eRoomDefinition.LightBlocking);
					int adjoiningRoom = Target.GetAdjoiningRoom(location.mRoom, eRoomDefinition.LightBlocking);
					if (Target.LotCurrent.TombRoomManager != null)
					{
						Target.LotCurrent.TombRoomManager.UnfogRoom((short)adjoiningRoom, Actor);
					}
					List<ISlidingBookcase> objectsInRoom = Actor.LotCurrent.GetObjectsInRoom<ISlidingBookcase>(adjoiningRoom);
					foreach (ISlidingBookcase item in objectsInRoom)
					{
						item.ForceCanOpen(Actor);
					}
				}
				Actor.LookAtManager.ClearInteractionLookAt();
				EndCommodityUpdates(flag);
				StandardExit();
				return flag;
			}
		}

		public class ExtinguishWindow : ExtinguishBase
		{
			public class Definition : InteractionDefinition<Sim, Windows, ExtinguishWindow>, IUsableDuringBirthSequence, IUsableWhileOnFire, IUsableDuringFire
			{
				protected override bool Test(Sim actor, Windows target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (target.IsOnFire() && target.Level < 2)
					{
						return true;
					}
					return false;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override IExtinguishable[] GetObjects(Lot lot)
			{
				return lot.GetObjects<Windows>();
			}

			protected override string GetExtinguishEffectName(IExtinguishable extinguishable)
			{
				float num = extinguishable.PositionOnFloor.y - Actor.PositionOnFloor.y;
				if (num > kPlayHighAnimation)
				{
					return "ep2fireextinguisherfloor2";
				}
				if (num > 0f)
				{
					return "ep2fireextinguisherfloor1";
				}
				return base.GetExtinguishEffectName(extinguishable);
			}

			protected override void InteractionStarted()
			{
			}

			protected override bool LookForNextExguishable()
			{
				InteractionInstance nextInteraction = Actor.InteractionQueue.GetNextInteraction();
				if (nextInteraction is ExtinguishWindow)
				{
					return false;
				}
				return true;
			}
		}

		private sealed class RunTowardsPeepingSimAndShooAway : Interaction<Sim, Sim>
		{
			private sealed class Definition : InteractionDefinition<Sim, Sim, RunTowardsPeepingSimAndShooAway>
			{
				protected override bool Test(Sim a, Sim target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return true;
				}
			}

			[Tunable]
			[TunableComment("Amount of loss in LTR after someone from house has shooed the peeping sim away. Should be a small negative float. Bounds -100.0 and 100.0")]
			private static float kLossInLTRLiking = -4f;

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				RequestWalkStyle(Sim.WalkStyle.Run);
				bool flag = RouteToSimOutside(Actor, Target);
				Actor.RouteTurnToFace(Target.Position);
				UnrequestWalkStyle(Sim.WalkStyle.Run);
				StandardEntry();
				BeginCommodityUpdates();
				if (flag)
				{
					Actor.PlaySoloAnimation("a_neutral_shoo_x", true);
					Lot lot = Target.LotHome;
					if (lot == null)
					{
						foreach (Lot allLot in LotManager.AllLots)
						{
							if (allLot != Actor.LotCurrent && !allLot.IsWorldLot)
							{
								lot = allLot;
								break;
							}
						}
					}
					Target.InteractionQueue.Add(GoHome.Singleton.CreateInstance(lot, Target, new InteractionPriority(InteractionPriorityLevel.UserDirected), false, true));
					Relationship relationship = Relationship.Get(Actor, Target, true);
					relationship.UpdateSTCFromOutsideConversation(Target, Actor, CommodityTypes.Creepy, 40f);
					relationship.LTR.UpdateLiking(kLossInLTRLiking);
				}
				EndCommodityUpdates(flag);
				StandardExit();
				return flag;
			}

			private bool RouteToSimOutside(Sim simThatRoutes, Sim simToReach)
			{
				List<Door> listOfObjects = new List<Door>(simToReach.LotCurrent.GetObjects<Door>());
				Door closestObject = GlobalFunctions.GetClosestObject(listOfObjects, simToReach);
				int roomId = simToReach.RoomId;
				if (closestObject != null)
				{
					Route route = simThatRoutes.CreateRoute();
					route.PlanToPointRadialRange(simToReach.Position, kMinDistanceFromPeepingSim, kMaxDistanceFromPeepingSim, RouteDistancePreference.PreferNearestToRouteOrigin, RouteOrientationPreference.TowardsObject, closestObject.LotCurrent.LotId, new int[1] { roomId });
					return simThatRoutes.DoRoute(route);
				}
				return false;
			}
		}

		public class LookAtPrecipitation : Interaction<Sim, Windows>
		{
			private sealed class Definition : InteractionDefinition<Sim, Windows, LookAtPrecipitation>
			{
				protected override bool Test(Sim actor, Windows target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					if (!SeasonsManager.Enabled)
					{
						return false;
					}
					if (actor.IsOutside)
					{
						return false;
					}
					if (actor.LotCurrent == target.mLotCurrent && actor.RoomId != -1 && actor.RoomId != 0)
					{
						int[] roomConnections = target.GetRoomConnections();
						int roomId = actor.RoomId;
						if (roomConnections[0] != roomConnections[1] && target.ConnectsToRoom(0) && roomId != roomConnections[0] && roomId != roomConnections[1])
						{
							return false;
						}
					}
					switch (SeasonsManager.CurrentWeather)
					{
					default:
						return false;
					case Weather.Rain:
					case Weather.Snow:
					case Weather.Hail:
						if (target.mTimeLastLookedAtPrecipitation != DateAndTime.Invalid && target.mTimeLastLookedAtPrecipitation > SeasonsManager.CurrentWeatherStartTime)
						{
							return false;
						}
						return true;
					}
				}
			}

			[TunableComment("How long in minutes a Sim will look through a window at precipitation.")]
			[Tunable]
			private static float kWatchTime = 5f;

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				bool flag = false;
				bool bPutPawsOnWindow = false;
				StandardEntry();
				if (!Target.RouteToWindow(Actor, Actor.RoomId, RouteDistancePreference.PreferNearestToRouteDestination, out bPutPawsOnWindow))
				{
					StandardExit();
					return false;
				}
				Target.mTimeLastLookedAtPrecipitation = SimClock.CurrentTime();
				BeginCommodityUpdates();
				Target.WindowLookPreLoop(this, bPutPawsOnWindow);
				flag = DoTimedLoop(kWatchTime);
				Target.WindowLookPostLoop(this, bPutPawsOnWindow);
				EndCommodityUpdates(flag);
				StandardExit();
				return flag;
			}
		}

		private const string kFirstFloorExtinguishEffectName = "ep2fireextinguisherfloor1";

		private const string kSecondFloorExtinguishEffectName = "ep2fireextinguisherfloor2";

		private const int kMaxLevelFireHeight = 2;

		private VisualEffect mFireVfx;

		private AlarmHandle mStartFireAlarm = AlarmHandle.kInvalidHandle;

		private AlarmHandle mSpreadAlarm = AlarmHandle.kInvalidHandle;

		private AlarmHandle mExtinguishAlarm = AlarmHandle.kInvalidHandle;

		protected FireStates mFireState;

		protected bool mbAllowSpread = true;

		public bool bSpreadable;

		private DateAndTime mTimeLastLookedAtPrecipitation = DateAndTime.Invalid;

		[Tunable]
		[TunableComment("Range: 0 to 100. Description: How important to look at a Window when performing the autonomous interaction 'Look out of window'")]
		private static int kLookAtPriorityToLookOutOfWindow = 30;

		[Tunable]
		[TunableComment("Minimum distance between a sim and the window with which he/she is interacting. Positive float.")]
		private static float kMinConeDistanceBetweenSimAndWindow = 1.25f;

		[TunableComment("Maximum distance between a sim and the window with which he/she is interacting. Positive float. At least greater than its min counterpart.")]
		[Tunable]
		private static float kMaxConeDistanceBetweenSimAndWindow = 2f;

		[Tunable]
		[TunableComment("Angle of the cone in front of the window. Positive float between 0 and 180.")]
		private static float kConeAngleToViewWindow = 45f;

		[TunableComment("Minimum distance between you and the ungreeted sim 'Looking into Window'. Positive float.")]
		[Tunable]
		private static float kMinDistanceFromPeepingSim = 1f;

		[Tunable]
		[TunableComment("Maximum distance between shooing sim and the ungreeted sim that is 'Looking into Window'. Positive float just above kMinDistanceFromPeepingSim")]
		private static float kMaxDistanceFromPeepingSim = 1.5f;

		[TunableComment("Added to tune look-at threshold.  Also used to tune interestingness.")]
		[Tunable]
		private static LookAtTuning kLookAtTuning = LookAtTuning.DefaultHighThreshold();

		[Tunable]
		[TunableComment("Length in minutes of time before smoldering fire is extinguished.")]
		private static float kExtinguishTimeForSmolder = 5f;

		[Tunable]
		[TunableComment("Length in minutes of time before full fire is extinguished.")]
		private static float kExtinguishTimeForFire = 15f;

		[TunableComment("Length in minutes before trying to spread to more windows")]
		[Tunable]
		private static float kSpreadFrequency = 5f;

		[TunableComment("Length in minutes of smolder before real fire starts.")]
		[Tunable]
		private static float kSmolderTime = 15f;

		[TunableComment("Description:  Min Distance sim must be to extinguish a fire")]
		[Tunable]
		private static float kMinExtinguishDistance = 4f;

		[Tunable]
		[TunableComment("Description:  Max Distance sim must be to extinguish a fire")]
		private static float kMaxExtinguishDistance = 6f;

		[Tunable]
		[TunableComment("Range: degrees  Description:  Cone Angle Sim must be to extinguish a large fire")]
		private static float kConeAngle = 65f;

		[Tunable]
		[TunableComment("Description:  Minutes till Window Fire goes out after attempting to extinguish fire")]
		private static float kMinTillExtinguish = 15f;

		[TunableComment("Range:  float  Description:  Height to start high extinguish animations")]
		[Tunable]
		private static float kPlayHighAnimation = 2f;

		[TunableComment("Height at which pets will put paws on the wall when performing look out window.  Make sure this is high enough that pets do not put their paws on the window itself.")]
		[Tunable]
		private static float kMinHeightForPawsOnWall = 0.65f;

		[TunableComment("Max height at which pets will put paws on the wall when performing look out window.  Make sure this is low enough that pets could plausibly look out the window.")]
		[Tunable]
		private static float kMaxHeightForPawsOnWall = 1.25f;

		[Tunable]
		[TunableComment("Max distance that window comes out of the wall at which pets will put paws on the wall when performing look out window.  Make sure this is low enough to exclude being on the wrong side of window that comes out of the wall (like a bay window) such that the pet's head might clip with the window.")]
		private static float kMaxDepthForPawsOnWall = 0.5f;

		[Tunable]
		[TunableComment("Autonomy score multiplier for windows that are low enough for pets to put their paws on the wall.  This is to encourage them to choose these windows over the higher up windows.")]
		private static float kInteractionScoreMultiplierPawsOnWall = 1.05f;

		[Tunable]
		[TunableComment("Autonomy score multiplier for windows that are too high for pets to put their paws on the wall.  This is to discourage pets from choosing higher up windows.")]
		private static float kInteractionScoreMultiplierPawsOnWallNotAllowed = 0.5f;

		private static InteractionDefinition[] sInteractionDefinitions = new InteractionDefinition[2]
		{
			LookThrough.Singleton,
			ExtinguishWindow.Singleton
		};

		private static float kOffsetRoutingSlot = 0f;

		private static float kOffsetRoutingSlot_BigDog = 0.3f;

		public override LookAtTuning LookAtTuning
		{
			get
			{
				return kLookAtTuning;
			}
		}

		protected virtual string EffectFireName
		{
			get
			{
				return "ep2windowfire1x1fx";
			}
		}

		protected virtual string EffectSmolderName
		{
			get
			{
				return "ep2windowfire1x1smolderfx";
			}
		}

		public bool UsesFireHoseProp
		{
			get
			{
				return true;
			}
		}

		public bool CheckForBurningSims
		{
			get
			{
				return false;
			}
		}

		public Windows()
		{
		}

		public override void OnStartup()
		{
			AddInteraction(LookInWindow.Singleton);
			AddInteraction(LookOutWindow.Singleton);
			AddInteraction(LookAtPrecipitation.Singleton);
		}

		public override List<InteractionObjectPair> GetAllInteractionsForActor(IActor s)
		{
			return BuildInteractions(s, base.GetAllInteractionsForActor(s), sInteractionDefinitions);
		}

		public override bool HasAnyInteraction(IActor actor, ref InteractionInstanceParameters parameters)
		{
			if (TestInteractions(actor, ref parameters, sInteractionDefinitions))
			{
				return true;
			}
			return base.HasAnyInteraction(actor, ref parameters);
		}

		public override void Dispose()
		{
			CleanUp();
			base.Dispose();
		}

		public void GetCurtains(out ICurtain c0, out ICurtain c1)
		{
			c0 = null;
			c1 = null;
			ICurtain[] objects = Queries.GetObjects<ICurtain>(Position, 2.25f);
			foreach (ICurtain curtain in objects)
			{
				if (curtain.PlacedOn(this))
				{
					if (c0 == null)
					{
						c0 = curtain;
					}
					else if (c1 == null)
					{
						c1 = curtain;
					}
				}
			}
		}

		private Route GetRouteToCone(Sim actor, float minRadius, float maxRadius, Vector3 direction, float coneAngle, RouteDistancePreference distancePreference, RouteOrientationPreference orientationPreference, ulong lotId, int[] validRoomIds)
		{
			Route route = actor.CreateRoute();
			Vector3 centeredWindowPosition = GetCenteredWindowPosition();
			route.PlanToPointRadialRange(centeredWindowPosition, minRadius, maxRadius, direction, coneAngle, distancePreference, orientationPreference, lotId, validRoomIds);
			return route;
		}

		private bool RouteToWindow(Sim actor, int validRoomId, RouteDistancePreference routeDistancePreference, out bool bPutPawsOnWindow)
		{
			bPutPawsOnWindow = ShouldPutPawsOnWindow(actor);
			if (bPutPawsOnWindow && !RouteToWindowPawsOnWallPosition(actor, validRoomId, routeDistancePreference))
			{
				bPutPawsOnWindow = false;
			}
			if (!bPutPawsOnWindow && !RouteToFrontOfWindow(actor, validRoomId, routeDistancePreference))
			{
				return false;
			}
			if (bPutPawsOnWindow && CheckForProtrusion(actor))
			{
				bPutPawsOnWindow = false;
			}
			return true;
		}

		private bool RouteToFrontOfWindow(Sim actor, int validRoomId, RouteDistancePreference routeDistancePreference)
		{
			int roomIdContainingFrontTile = GetRoomIdContainingFrontTile();
			int adjoiningRoom = GetAdjoiningRoom(roomIdContainingFrontTile);
			Vector3 forwardVector = ForwardVector;
			if (validRoomId != 36863 && roomIdContainingFrontTile != adjoiningRoom)
			{
				Vector3 direction;
				if (roomIdContainingFrontTile == validRoomId)
				{
					direction = forwardVector;
				}
				else
				{
					if (adjoiningRoom != validRoomId)
					{
						return false;
					}
					direction = forwardVector * -1f;
				}
				Route routeToCone = GetRouteToCone(actor, kMinConeDistanceBetweenSimAndWindow + Dimensions.z, kMaxConeDistanceBetweenSimAndWindow, direction, kConeAngleToViewWindow, RouteDistancePreference.PreferNearestToRouteDestination, RouteOrientationPreference.TowardsObject, LotCurrent.LotId, new int[1] { validRoomId });
				return actor.DoRoute(routeToCone);
			}
			Vector3 vector = forwardVector;
			Route routeToCone2 = GetRouteToCone(actor, kMinConeDistanceBetweenSimAndWindow + Dimensions.z, kMaxConeDistanceBetweenSimAndWindow, vector, kConeAngleToViewWindow, RouteDistancePreference.PreferNearestToRouteDestination, RouteOrientationPreference.TowardsObject, LotCurrent.LotId, new int[1] { roomIdContainingFrontTile });
			vector = -vector;
			Route routeToCone3 = GetRouteToCone(actor, kMinConeDistanceBetweenSimAndWindow + Dimensions.z, kMaxConeDistanceBetweenSimAndWindow, vector, kConeAngleToViewWindow, RouteDistancePreference.PreferNearestToRouteDestination, RouteOrientationPreference.TowardsObject, LotCurrent.LotId, new int[1] { adjoiningRoom });
			Route r;
			if (routeToCone2.PlanResult.Succeeded() && routeToCone3.PlanResult.Succeeded())
			{
				r = ((!(routeToCone2.GetDistanceRemaining() <= routeToCone3.GetDistanceRemaining())) ? routeToCone3 : routeToCone2);
			}
			else
			{
				r = ((!routeToCone2.PlanResult.Succeeded()) ? routeToCone3 : routeToCone2);
			}
			return actor.DoRoute(r);
		}

		private bool ShouldPutPawsOnWindow(Sim actor)
		{
			if (!actor.IsPet)
			{
				return false;
			}
			ICurtain c;
			ICurtain c2;
			GetCurtains(out c, out c2);
			if (c != null || c2 != null)
			{
				return false;
			}
			float y = BoundingBox.min.y;
			if (y > kMinHeightForPawsOnWall)
			{
				return y < kMaxHeightForPawsOnWall;
			}
			return false;
		}

		private bool CheckForProtrusion(Sim actor)
		{
			Vector3 centeredWindowPosition = GetCenteredWindowPosition();
			Vector3 vector = actor.Position - centeredWindowPosition;
			float num = vector * ForwardVector;
			if (num >= 0f)
			{
				float num2 = BoundingBox.max.z + 0.5f;
				return num2 > kMaxDepthForPawsOnWall;
			}
			float num3 = BoundingBox.min.z + 0.5f;
			return num3 < 0f - kMaxDepthForPawsOnWall;
		}

		private bool RouteToWindowPawsOnWallPosition(Sim actor, int validRoomId, RouteDistancePreference routeDistancePreference)
		{
			Vector3 forwardVector = ForwardVector;
			Vector3 centeredWindowPosition = GetCenteredWindowPosition();
			float num = (actor.IsFullSizeDog ? kOffsetRoutingSlot_BigDog : kOffsetRoutingSlot);
			Vector3 vector = centeredWindowPosition + num * forwardVector + 0.5f * forwardVector;
			Vector3 vector2 = centeredWindowPosition + num * -forwardVector + 0.5f * -forwardVector;
			LotLocation location = default(LotLocation);
			World.GetLotLocationAtFloor(vector, ref location, eRoomDefinition.PlacementBlocking);
			LotLocation location2 = default(LotLocation);
			World.GetLotLocationAtFloor(vector2, ref location2, eRoomDefinition.PlacementBlocking);
			Route r;
			if (location.mRoom != location2.mRoom && validRoomId != 36863)
			{
				Vector3 routingPos;
				Vector3 routingFwd;
				if (location.mRoom == validRoomId)
				{
					routingPos = vector;
					routingFwd = -forwardVector;
				}
				else
				{
					if (location2.mRoom != validRoomId)
					{
						return false;
					}
					routingPos = vector2;
					routingFwd = forwardVector;
				}
				r = GetRouteToPositionWithLosCheck(actor, routingPos, routingFwd, num);
			}
			else
			{
				if (location.mRoom != validRoomId && validRoomId != 36863)
				{
					return false;
				}
				Route routeToPositionWithLosCheck = GetRouteToPositionWithLosCheck(actor, vector, -forwardVector, num);
				Route routeToPositionWithLosCheck2 = GetRouteToPositionWithLosCheck(actor, vector2, forwardVector, num);
				if (routeToPositionWithLosCheck.PlanResult.Succeeded() && routeToPositionWithLosCheck2.PlanResult.Succeeded())
				{
					r = ((!(routeToPositionWithLosCheck.GetDistanceRemaining() < routeToPositionWithLosCheck2.GetDistanceRemaining())) ? routeToPositionWithLosCheck2 : routeToPositionWithLosCheck);
				}
				else
				{
					r = ((!routeToPositionWithLosCheck.PlanResult.Succeeded()) ? routeToPositionWithLosCheck2 : routeToPositionWithLosCheck);
				}
			}
			return actor.DoRoute(r);
		}

		private Route GetRouteToPositionWithLosCheck(Sim actor, Vector3 routingPos, Vector3 routingFwd, float fRoutingOffset)
		{
			Route route = actor.CreateRoute();
			Vector3 end = routingPos + (0.4f + fRoutingOffset) * routingFwd;
			if (World.CanSeePoint(routingPos, end, ObjectId))
			{
				Vector4 v = routingFwd.V4;
				Vector4 vector = Vector4.CrossProduct(v, Vector4.UnitY);
				Vector4 u = Vector4.CrossProduct(v, vector);
				Matrix44 destMat = new Matrix44(vector, u, v, routingPos.P4);
				route.SetOption(Route.RouteOption.OffsetDestinationForLongAnimals, false);
				route.PlanToMatrix(ref destMat);
			}
			return route;
		}

		private Vector3 GetCenteredWindowPosition()
		{
			BoundingBox boundingBox = BoundingBox;
			Vector3 zero = Vector3.Zero;
			zero.x = (boundingBox.min.x + boundingBox.max.x) * 0.5f;
			Vector3 vector = Transform * zero;
			return vector - 0.5f * ForwardVector;
		}

		private void WindowLookPreLoop(InteractionInstance instance, bool bPutPawsOnWindow)
		{
			if (!bPutPawsOnWindow)
			{
				instance.InstanceActor.LoopIdle();
				return;
			}
			instance.AcquireStateMachine("LookOutWindow");
			instance.SetActorAndEnter("x", instance.InstanceActor, "Enter");
			instance.AnimateSimNoYield("Look Out Window");
		}

		private void WindowLookPostLoop(InteractionInstance instance, bool bPutPawsOnWindow)
		{
			Sim instanceActor = instance.InstanceActor;
			SimDescription simDescription = instanceActor.SimDescription;
			if (bPutPawsOnWindow)
			{
				instance.AnimateSim("Exit");
			}
			else if (simDescription.IsHuman && (simDescription.Child || instanceActor.HasTrait(TraitNames.Childish)))
			{
				instanceActor.PlayReaction(ReactionTypes.Cheer, ReactionSpeed.Immediate);
			}
		}

		private int GetRoomIdForHitPoint(Vector3 hitPoint)
		{
			int[] roomConnections = GetRoomConnections();
			Vector3 centeredWindowPosition = GetCenteredWindowPosition();
			Vector3 position = CameraController.GetPosition();
			Vector3 vector = position - centeredWindowPosition;
			float num = vector * ForwardVector;
			if (num >= 0f)
			{
				return roomConnections[0];
			}
			return roomConnections[1];
		}

		protected override void OnCharredChanged(bool charred)
		{
			if (charred)
			{
				World.BurninateWindow(ObjectId);
			}
		}

		public bool IsOnFire()
		{
			if (mFireState != FireStates.OnFire)
			{
				return mFireState == FireStates.Smoking;
			}
			return true;
		}

		public override Vector3[] GetFirePositions()
		{
			return new Vector3[2]
			{
				PositionOnFloor,
				PositionOnFloor - ForwardVector
			};
		}

		public Route PlanRouteToExtinguish(Sim actor)
		{
			int roomIdContainingFrontTile = GetRoomIdContainingFrontTile();
			Vector3 forwardVector = ForwardVector;
			Vector3 vector = PositionOnFloor - ForwardVector;
			Vector3 mConeVector;
			Vector3 mCenterPoint;
			if (roomIdContainingFrontTile != 36863 && roomIdContainingFrontTile == actor.RoomId)
			{
				mConeVector = forwardVector;
				mCenterPoint = PositionOnFloor;
			}
			else
			{
				mConeVector = forwardVector * -1f;
				mCenterPoint = vector;
			}
			RadialRangeDestination radialRangeDestination = new RadialRangeDestination();
			radialRangeDestination.mTargetObject = this;
			radialRangeDestination.mCenterPoint = mCenterPoint;
			radialRangeDestination.mConeVector = mConeVector;
			radialRangeDestination.mfConeAngle = MathUtils.Degree2Radian(kConeAngle);
			radialRangeDestination.mfMinRadius = kMinExtinguishDistance;
			radialRangeDestination.mfMaxRadius = kMaxExtinguishDistance;
			radialRangeDestination.mFacingPreference = RouteOrientationPreference.TowardsObject;
			radialRangeDestination.ScoreFunctionWeights[6] = 1f;
			radialRangeDestination.mfRayCastVerticalOffset = 1.6f;
			Route route = actor.CreateRoute();
			route.AddDestination(radialRangeDestination);
			route.SetOption(Route.RouteOption.DoLineOfSightCheckUserOverride, true);
			route.SetOption(Route.RouteOption.ForcePhysicsBasedRaycast, true);
			ulong lotId = LotCurrent.LotId;
			int[] validRooms = new int[1];
			route.SetValidRooms(lotId, validRooms);
			if (!route.Plan().Succeeded())
			{
				route.ClearDestinationList();
				radialRangeDestination.mCenterPoint.y = World.GetTerrainHeight(Position.x, Position.z);
				route.AddDestination(radialRangeDestination);
				route.Plan();
			}
			return route;
		}

		public void StartOnFire(FireStates state, bool spreadable)
		{
			if (mFireState != FireStates.None)
			{
				return;
			}
			if (!ConnectsToRoom(0))
			{
				mFireState = FireStates.PutOut;
				Charred = true;
				return;
			}
			mFireState = state;
			bSpreadable = spreadable;
			string text = null;
			if (mFireState == FireStates.Smoking)
			{
				mStartFireAlarm = AddAlarm(kSmolderTime, TimeUnit.Minutes, TryBurstIntoFlames, "Start Window Fire", AlarmType.AlwaysPersisted);
				text = EffectSmolderName;
			}
			else
			{
				text = EffectFireName;
			}
			StartFireEffect(text);
			LotCurrent.FireManager.RegisterWindowFire(this);
		}

		public void TryBurstIntoFlames()
		{
			if (mFireState != FireStates.OnFire && mActorsUsingMe.Count <= 0)
			{
				mFireState = FireStates.OnFire;
				StopEffect();
				StartFireEffect(EffectFireName);
				StartSpreadableAlarm();
			}
		}

		private void StartFireEffect(string effectName)
		{
			if (mFireState == FireStates.OnFire)
			{
				World.BurninateWindow(ObjectId);
			}
			Vector3 position = Position;
			Vector3 forwardVector = ForwardVector;
			if (World.GetRoomId(Position) == 0)
			{
				Vector3[] firePositions = GetFirePositions();
				Vector3 vector = firePositions[firePositions.Length - 1];
				Vector3 vector2 = -ForwardVector;
			}
			mFireVfx = VisualEffect.Create(effectName);
			mFireVfx.SetUseBoneParenting(true);
			mFireVfx.ParentTo(this, Slot.TransformBone);
			mFireVfx.Start();
		}

		private void StopEffect()
		{
			if (mFireVfx != null)
			{
				mFireVfx.Stop();
				mFireVfx.Dispose();
				mFireVfx = null;
			}
		}

		public void StartSpreadableAlarm()
		{
			if (bSpreadable)
			{
				mSpreadAlarm = AddAlarmRepeating(kSpreadFrequency, TimeUnit.Minutes, SpreadWindowFire, kSpreadFrequency, TimeUnit.Minutes, "Spread Window Fire", AlarmType.AlwaysPersisted);
			}
		}

		private void SpreadWindowFire()
		{
			mSpreadAlarm = AlarmHandle.kInvalidHandle;
			if (!mbAllowSpread || !LotCurrent.FireManager.HasMajorWindowFires())
			{
				return;
			}
			Windows[] objects = LotCurrent.GetObjects<Windows>();
			Windows[] array = objects;
			foreach (Windows windows in array)
			{
				if (windows.TestCanBeSetOnFire())
				{
					windows.StartOnFire(FireStates.Smoking, true);
					break;
				}
			}
		}

		public bool TestCanBeSetOnFire()
		{
			if (mFireState != FireStates.None)
			{
				return false;
			}
			if (Level >= 2)
			{
				return false;
			}
			if (!ConnectsToRoom(0))
			{
				return false;
			}
			LotLocation location = LotLocation.Invalid;
			World.GetLotLocation(PositionOnFloor, ref location);
			if (location == LotLocation.Invalid || World.HasDiagonalWall(LotCurrent.LotId, location))
			{
				return false;
			}
			Route route = PlanRouteToExtinguish(Sim.ActiveActor);
			if (!route.PlanResult.Succeeded())
			{
				return false;
			}
			return true;
		}

		public void StartExtinguishAlarm()
		{
			if (mExtinguishAlarm == AlarmHandle.kInvalidHandle)
			{
				mExtinguishAlarm = AddAlarm(kMinTillExtinguish, TimeUnit.Minutes, ExtinguishFire, "Extinguish Window Fire", AlarmType.AlwaysPersisted);
				RemoveAlarm(mSpreadAlarm);
				mSpreadAlarm = AlarmHandle.kInvalidHandle;
			}
			LotCurrent.FireManager.UnRegisterWindowFire(this);
		}

		private void CleanUp()
		{
			StopEffect();
			RemoveAlarm(mStartFireAlarm);
			RemoveAlarm(mSpreadAlarm);
			RemoveAlarm(mExtinguishAlarm);
			mStartFireAlarm = AlarmHandle.kInvalidHandle;
			mSpreadAlarm = AlarmHandle.kInvalidHandle;
			mExtinguishAlarm = AlarmHandle.kInvalidHandle;
		}

		public void ExtinguishFire()
		{
			CleanUp();
			if (mFireState != FireStates.None && mFireState != FireStates.PutOut)
			{
				if (mFireState == FireStates.OnFire)
				{
					Charred = true;
				}
				mFireState = FireStates.PutOut;
				FireManager fireManager = LotManager.GetLot(LotCurrent.LotId).FireManager;
				if (!bSpreadable)
				{
					Vector3[] firePositions = GetFirePositions();
					Vector3[] array = firePositions;
					foreach (Vector3 worldPos in array)
					{
						LotLocation location = LotLocation.Invalid;
						World.GetLotLocation(worldPos, ref location);
						Fire fire = fireManager.GetFire(location);
						if (fire != null)
						{
							fire.ExtinguishFire();
						}
					}
				}
				LotCurrent.FireManager.UnRegisterWindowFire(this);
			}
			bSpreadable = false;
		}

		public float TimeToExtinguish(Sim actor)
		{
			float num = 1f;
			ActiveFireFighter activeFireFighter = actor.Occupation as ActiveFireFighter;
			if (activeFireFighter != null)
			{
				num = Math.Min(num, activeFireFighter.ExtinguishMultiplier);
			}
			if (mFireState == FireStates.Smoking)
			{
				return kExtinguishTimeForSmolder * num;
			}
			return kExtinguishTimeForFire * num;
		}

		public bool CanExtinguish()
		{
			if (UseCount == 0 && IsOnFire())
			{
				return Level < 2;
			}
			return false;
		}

		public string ExtinguishAnimName(Sim s, bool isFirefighter)
		{
			float num = PositionOnFloor.y - s.PositionOnFloor.y;
			string result = "Medium";
			if (num < 0f)
			{
				result = "Low";
			}
			else if (num > kPlayHighAnimation)
			{
				result = "High";
			}
			return result;
		}

		public string JazzGraphName(bool isFireFighter)
		{
			return "ExtinguishWindow";
		}

		public bool AddExtinguishEventHandle(bool isFirefighter)
		{
			return true;
		}
	}
}
