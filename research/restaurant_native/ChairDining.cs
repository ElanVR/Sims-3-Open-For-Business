using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.ActorSystems.Children;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.ChildAndTeenUpdates;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.InteractionsShared;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.HobbiesSkills;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;

namespace Sims3.Gameplay.Objects.Seating
{
	public abstract class ChairDining : GameObject, ISittable, ISmashableObjectWhileBurning, IGiveComfort, IChairDining, IChairScootable, ICanBeDusted, IBoobyTrapExtended, IBoobyTrap, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
	{
		public enum State
		{
			Straight,
			Angled
		}

		public class ChairTuning
		{
			[TunableComment("Range: Positive integers.  Description:  Strength of the 'Comfy' buff that is added to the Sim when using the dining chair.")]
			public int ComfyBuffStrength = 30;
		}

		public const string kFootprintMain = "ftp_Center";

		public const string kFootprintSimFeet = "ftp_Feet";

		public const string kFootprintScootedOut = "ftp_Back";

		public const string kFootprintScootedOutPlacement = "ftp_BackPlacement";

		public static string kStateSittingNoTable;

		public static string kStateSittingAngled;

		public static string kStateSittingStraight;

		protected static Slot[] sRouteSlotsAll;

		protected static SitDirection[] sDirectionsAll;

		protected static Slot[] sRouteSlotsTable;

		protected static Slot[] sRouteSlotsNoTable;

		protected static Slot[] sRouteSlotsTableExitA;

		protected static Slot[] sRouteSlotsTableExitB;

		protected static Slot[] sRouteSlotsNoTableExitA;

		protected static Slot[] sRouteSlotsNoTableExitB;

		protected static Dictionary<Slot, string> GeographicDirections;

		[TunableComment("Description:  Distance the chair scoots back ")]
		[Tunable]
		private static float kScootBackDistance;

		[Tunable]
		[TunableComment("Description:  Distance the chair scoots backs when parented to a chess table")]
		private static float kScootBackDistanceChessTable;

		public State ChairState;

		protected SitData mSitPart = new SitData(PartArea.Middle, sRouteSlotsAll, sDirectionsAll, Slot.None, "", SitStyle.Dining);

		private Slot mSlot;

		private SimQueue mSimQueue = new SimQueue(SimQueue.WaitLocation.HangAroundNearObject, 2);

		private IGameObject mAllowIntersectionObject;

		private bool mAllowIntersectionAllSims;

		[TunableComment("If this chair is attached to a chess table and someone is already routing to it, this multiplier is applied to the autonomy score for sitting there.  This gets multiplied by any base reduction multiplier towards the same purpose. Positive float. Range: [0, 1]. Initial GPE Default: 1.0f")]
		[Tunable]
		private static float kAutonomyScoreMultiplierWhenRoutingToChairParentedToChessTable;

		[TunableComment("Booby Trap Component Tuning.")]
		[Tunable]
		private static BoobyTrapComponent.BoobyTrapTuning kBoobyTrapTuning;

		[Tunable]
		private static ChairTuning kTuning;

		[Tunable]
		private static LookAtTuning sLookAtTuning;

		public BoobyTrapComponent.BoobyTrapTuning BoobyTrapTuning
		{
			get
			{
				return kBoobyTrapTuning;
			}
		}

		public virtual ChairTuning Tuning
		{
			get
			{
				return kTuning;
			}
		}

		public override LookAtTuning LookAtTuning
		{
			get
			{
				return sLookAtTuning;
			}
		}

		private Slot ChosenSlot
		{
			get
			{
				if (GeographicDirections.ContainsKey(mSlot))
				{
					return mSlot;
				}
				if (IsParentedToSurface())
				{
					return Slot.RoutingSlot_5;
				}
				return Slot.ContainmentSlot_2;
			}
			set
			{
				mSlot = value;
			}
		}

		public override SimQueue SimLine
		{
			get
			{
				return mSimQueue;
			}
		}

		public bool BeingUsed
		{
			get
			{
				return InUse;
			}
		}

		public int ComfyScore
		{
			get
			{
				return Tuning.ComfyBuffStrength;
			}
		}

		public string SetTrapInteractionName
		{
			get
			{
				return Localization.LocalizeString("Gameplay/Objects/Seating:SetBoobyTrap");
			}
		}

		public string SetTrapInteractionTooltip
		{
			get
			{
				return Localization.LocalizeString("Gameplay/Objects/Seating:SetBoobyTrapAlreadySet");
			}
		}

		public Slot TrapFxSlot
		{
			get
			{
				return Slot.TransformBone;
			}
		}

		public Origin PrankedBuffOrigin
		{
			get
			{
				return Origin.FromPrankWhoopeeCushion;
			}
		}

		public PrivateEyeInteractions.DustingLoopState AnimationStateName
		{
			get
			{
				return PrivateEyeInteractions.DustingLoopState.DustChairLoop;
			}
		}

		public SurfaceHeight HeightForDusting
		{
			get
			{
				return SurfaceHeight.CoffeeTable;
			}
		}

		public override int GetLookAtInterestingness(Sim watcher)
		{
			if (mSitPart.ContainedSim != null && !watcher.TraitManager.HasElement(TraitNames.Inappropriate))
			{
				return 0;
			}
			return sLookAtTuning.LookAtInterestingness;
		}

		static ChairDining()
		{
			kStateSittingNoTable = "Sitting - No Table";
			kStateSittingAngled = "Sitting 45";
			kStateSittingStraight = "Sitting";
			sRouteSlotsAll = new Slot[7]
			{
				Slot.RoutingSlot_0,
				Slot.RoutingSlot_1,
				Slot.RoutingSlot_2,
				Slot.RoutingSlot_3,
				Slot.RoutingSlot_4,
				Slot.RoutingSlot_5,
				Slot.RoutingSlot_6
			};
			SitDirection[] array = new SitDirection[7];
			sDirectionsAll = array;
			sRouteSlotsTable = new Slot[2]
			{
				Slot.RoutingSlot_5,
				Slot.RoutingSlot_6
			};
			sRouteSlotsNoTable = new Slot[5]
			{
				Slot.RoutingSlot_0,
				Slot.RoutingSlot_1,
				Slot.RoutingSlot_2,
				Slot.RoutingSlot_3,
				Slot.RoutingSlot_4
			};
			sRouteSlotsTableExitA = new Slot[2]
			{
				Slot.RoutingSlot_5,
				Slot.RoutingSlot_6
			};
			sRouteSlotsTableExitB = new Slot[2]
			{
				Slot.RoutingSlot_6,
				Slot.RoutingSlot_5
			};
			sRouteSlotsNoTableExitA = new Slot[5]
			{
				Slot.RoutingSlot_2,
				Slot.RoutingSlot_1,
				Slot.RoutingSlot_3,
				Slot.RoutingSlot_0,
				Slot.RoutingSlot_4
			};
			sRouteSlotsNoTableExitB = new Slot[5]
			{
				Slot.RoutingSlot_2,
				Slot.RoutingSlot_3,
				Slot.RoutingSlot_1,
				Slot.RoutingSlot_4,
				Slot.RoutingSlot_0
			};
			GeographicDirections = new Dictionary<Slot, string>();
			kScootBackDistance = 0.33f;
			kScootBackDistanceChessTable = 0.29f;
			kAutonomyScoreMultiplierWhenRoutingToChairParentedToChessTable = 1f;
			kBoobyTrapTuning = new BoobyTrapComponent.BoobyTrapTuning();
			kTuning = new ChairTuning();
			sLookAtTuning = new LookAtTuning();
			GeographicDirections.Add(Slot.RoutingSlot_0, "E");
			GeographicDirections.Add(Slot.RoutingSlot_1, "NE");
			GeographicDirections.Add(Slot.RoutingSlot_2, "N");
			GeographicDirections.Add(Slot.RoutingSlot_3, "NW");
			GeographicDirections.Add(Slot.RoutingSlot_4, "W");
			GeographicDirections.Add(Slot.RoutingSlot_5, "E");
			GeographicDirections.Add(Slot.RoutingSlot_6, "W");
		}

		public ChairDining()
		{
		}

		public override void OnCreation()
		{
			base.OnCreation();
			DisableFootprint("ftp_Back");
			DisableFootprint("ftp_Feet");
		}

		public override void OnStartup()
		{
			if (GameUtils.IsInstalled(ProductVersion.EP5) || GameUtils.IsInstalled(ProductVersion.EP7))
			{
				AddComponent<ScratchableRepairable>(new object[0]);
			}
			if (GameUtils.IsInstalled(ProductVersion.EP5))
			{
				AddComponent<PetSurfaceComponent>(new object[2]
				{
					new PetSurfaceData(sRouteSlotsAll, Slots.Hash("Detonate_0"), PetSurfaceData.JumpStyle.RoutingSlot),
					PetSurfaceComponent.kAdultAndElderCats
				});
			}
			AddComponent<PartComponent<SitData>>(new object[1]
			{
				new List<SitData>(new SitData[1] { mSitPart })
			});
			if (GameUtils.IsInstalled(ProductVersion.EP4))
			{
				AddComponent<BoobyTrapComponent>(new object[1] { kBoobyTrapTuning });
			}
			else
			{
				RemoveComponent<BoobyTrapComponent>();
			}
			AddInteraction(Sit.Singleton);
			AddInteraction(SitAndWait.MySingleton);
			AddInteraction(BeKingOrQueenForADay.Singleton);
			AddInteraction(Punishment.Sulk.Singleton);
			AddInteraction(Sim.FreakOutAtObject.Singleton);
			if (GameUtils.IsInstalled(ProductVersion.EP7))
			{
				AddInteraction(MidasTouch.Singleton);
			}
		}

		public override void OnLoad()
		{
			RemoveComponent<PetSurfaceComponent>();
			base.OnLoad();
		}

		protected override void DoReset(ResetInformation resetInformation)
		{
			base.DoReset(resetInformation);
			DisableFootprint("ftp_Feet");
			DisableFootprint("ftp_Back");
			mAllowIntersectionObject = null;
			mAllowIntersectionAllSims = false;
		}

		protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
		{
			base.AddDebugInteractions(debugInteractions);
			debugInteractions.Add(DEBUGSlotChairInDesk.Singleton);
			debugInteractions.Add(DEBUGSlotChairInChessTable.Singleton);
			debugInteractions.Add(DEBUG_SlotFootprintOn.Singleton);
			debugInteractions.Add(DEBUG_SlotFootprintOff.Singleton);
			debugInteractions.Add(DEBUG_Footprint1On.Singleton);
			debugInteractions.Add(DEBUG_Footprint1Off.Singleton);
			debugInteractions.Add(DEBUG_Footprint2On.Singleton);
			debugInteractions.Add(DEBUG_Footprint2Off.Singleton);
		}

		public override void OnHandToolPickup(ePickupTypeHandTool pickupType)
		{
			base.OnHandToolPickup(pickupType);
			DisableScootedOutPlacementFootprint();
		}

		public override void OnHandToolPlacement()
		{
			base.OnHandToolPlacement();
			if (IsParentedToSurface())
			{
				EnableScootedOutPlacementFootprint();
			}
			else
			{
				DisableScootedOutPlacementFootprint();
			}
		}

		public override bool HandToolChildAllowPlacementInSlot(IGameObject objectWithSlot, Slot slot)
		{
			Vector3 slotPosition = objectWithSlot.GetSlotPosition(slot);
			Vector3 forwardOfSlot = objectWithSlot.GetForwardOfSlot(slot);
			EnableScootedOutPlacementFootprint();
			mAllowIntersectionObject = objectWithSlot;
			bool result = World.TestObjectPlacement(ObjectId, TestObjectPlacementBooleans.TemporaryPlacement, slotPosition, forwardOfSlot);
			mAllowIntersectionObject = null;
			DisableScootedOutPlacementFootprint();
			return result;
		}

		protected override float GetRoutePendingAutonomyMultiplier()
		{
			float routePendingAutonomyMultiplier = base.GetRoutePendingAutonomyMultiplier();
			if (Parent is ChessTable)
			{
				return kAutonomyScoreMultiplierWhenRoutingToChairParentedToChessTable * routePendingAutonomyMultiplier;
			}
			return routePendingAutonomyMultiplier;
		}

		public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
		{
			bool result = base.ImportContent(resKeyTable, objIdTable, reader);
			DisableFootprint("ftp_Back");
			DisableFootprint("ftp_Feet");
			return result;
		}

		public void UnparentedSitCheck()
		{
			CanEnableFeetFootprint(null, true);
		}

		public void ParentedScootBackCheck()
		{
			if (IsParentedToSurface())
			{
				CanScootBack(null);
			}
		}

		public void EnableScootedOutPlacementFootprint()
		{
			EnableFootprint("ftp_BackPlacement");
		}

		public void DisableScootedOutPlacementFootprint()
		{
			DisableFootprint("ftp_BackPlacement");
		}

		public bool IsScootedIn()
		{
			if (IsParentedToSurface())
			{
				return ChairState == State.Straight;
			}
			return false;
		}

		public bool ScootIn(Sim actor, InteractionInstance ii)
		{
			if (actor != null && actor.Posture != null)
			{
				if (this != null && Parent != null && actor.CurrentInteraction != null)
				{
					if (ChairState == State.Angled && Parent != actor)
					{
						ChildUtils.SetPosturePrecondition(ii, CommodityKind.Sitting, CommodityKind.InFrontOfSurfaceForTarget, CommodityKind.ChairScootedIntoSurface);
						InteractionInstance sitAngleTransition = GetSitAngleTransition(ii);
						if (sitAngleTransition != null)
						{
							return sitAngleTransition.RunInteraction();
						}
					}
					else if (ChairState == State.Straight)
					{
						return true;
					}
				}
			}
			return false;
		}

		public override bool HandToolAllowIntersection(IGameObject objectToIntersect, Matrix44 testMatrix, bool bThisObjectShifted)
		{
			if (mAllowIntersectionObject != null && (mAllowIntersectionObject == objectToIntersect || objectToIntersect.Parent == mAllowIntersectionObject))
			{
				return true;
			}
			if (mAllowIntersectionAllSims && objectToIntersect is Sim)
			{
				return true;
			}
			return base.HandToolAllowIntersection(objectToIntersect, testMatrix, bThisObjectShifted);
		}

		public bool RouteToForSitting(Sim s, Slot preferredSlot, bool bCheckScootBack, out SitData partToSitDownIn, out Slot routingSlot, out object context)
		{
			context = null;
			partToSitDownIn = null;
			routingSlot = Slot.None;
			uint num = ResourceUtils.HashString32("ftp_Feet");
			uint num2 = ResourceUtils.HashString32("ftp_Back");
			bool flag = IsParentedToSurface();
			Slot[] array = new Slot[0];
			if (!s.OnlyHasExitReason(ExitReason.ObjectInUse) && InWorld)
			{
				bool flag2 = false;
				if (!flag)
				{
					flag2 = !CanEnableFeetFootprint(s, false);
				}
				if (!flag2)
				{
					array = (flag ? sRouteSlotsTable : sRouteSlotsNoTable);
					PushSimsFromFootprint(flag ? num2 : num, s, null, false, 0.475f);
				}
			}
			Route route = s.CreateRoute();
			if (array.Length > 0)
			{
				route.PlanToSlot(this, array);
			}
			else
			{
				route.PlanResult = new RoutePlanResult
				{
					mType = RoutePlanResultType.FailedBecauseNoDestinationSpecified,
					mBlockerObjectId = ObjectId.Value
				};
			}
			if (!s.DoRoute(route))
			{
				return false;
			}
			if (flag && !IsParentedToSurface())
			{
				s.RouteTurnToFace(Position);
				s.PlayRouteFailure();
				return false;
			}
			if (bCheckScootBack && InUse && !IsActorUsingMe(s))
			{
				s.RouteTurnToFace(Position);
				s.PlayRouteFailure();
				return false;
			}
			bool flag3 = IsActorUsingMe(s);
			if (!flag3)
			{
				AddToUseList(s);
			}
			if (bCheckScootBack && !PushSimsFromFootprint(flag ? num2 : num, s, null, true, 0.475f))
			{
				s.RouteTurnToFace(Position);
				s.PlayRouteFailure();
				if (!flag3)
				{
					RemoveFromUseList(s);
				}
				return false;
			}
			if (!flag3)
			{
				RemoveFromUseList(s);
			}
			if (flag && bCheckScootBack && !CanScootBack(s))
			{
				s.RouteTurnToFace(Position);
				s.PlayRouteFailure();
				return false;
			}
			ChosenSlot = (Slot)route.PlanResult.mDestSlotNameHash;
			partToSitDownIn = mSitPart;
			routingSlot = ChosenSlot;
			return true;
		}

		private float GetScootBackDistance()
		{
			if (Parent is ChessTable)
			{
				return kScootBackDistanceChessTable;
			}
			return kScootBackDistance;
		}

		public bool CanGetInAndOut(Sim s)
		{
			return CanScootBack(s);
		}

		public bool CanScootBack(Sim s)
		{
			DisableFootprint("ftp_Center");
			if (IsFootprintEnabled(ResourceUtils.HashString32("ftp_Feet")))
			{
				DisableFootprint("ftp_Feet");
			}
			mAllowIntersectionObject = s;
			bool result = World.TestObjectPlacement(ObjectId, TestObjectPlacementBooleans.TemporaryPlacement, Position, ForwardVector);
			mAllowIntersectionObject = null;
			EnableFootprint("ftp_Center");
			return result;
		}

		public bool CanEnableFeetFootprint(Sim s, bool considerSimsAsBlocking)
		{
			if (IsParentedToSurface())
			{
				return false;
			}
			EnableFootprint(ResourceUtils.HashString32("ftp_Feet"));
			mAllowIntersectionObject = s;
			if (!considerSimsAsBlocking)
			{
				mAllowIntersectionAllSims = true;
			}
			bool result = World.TestObjectPlacement(ObjectId, TestObjectPlacementBooleans.TemporaryPlacement, Position);
			if (!considerSimsAsBlocking)
			{
				mAllowIntersectionAllSims = false;
			}
			mAllowIntersectionObject = null;
			DisableFootprint(ResourceUtils.HashString32("ftp_Feet"));
			return result;
		}

		public StateMachineClient StateMachineAcquireAndInit(Sim s)
		{
			StateMachineClient stateMachineClient = StateMachineClient.Acquire(s, "ChairDining");
			if (stateMachineClient == null)
			{
				return null;
			}
			stateMachineClient.SetActor("x", s);
			stateMachineClient.SetActor("chairDining", this);
			return stateMachineClient;
		}

		public bool StateMachineEnterAndSit(StateMachineClient smc, SittingPosture sitPosture, Slot routingSlot, object context)
		{
			if (smc == null || sitPosture == null)
			{
				return false;
			}
			Sim sim = sitPosture.Sim;
			if (sim == null)
			{
				return false;
			}
			bool flag = IsParentedToSurface();
			string text = (flag ? "In_Table_" : "In_NoTable_");
			if (!EnableFootprintAndPushSims(flag ? ResourceUtils.HashString32("ftp_Back") : ResourceUtils.HashString32("ftp_Feet"), sim, null, 0.475f))
			{
				return false;
			}
			string text2 = GeographicDirections[ChosenSlot];
			smc.EnterState("x", text + text2);
			bool flag2 = BoobyTrapComponent != null && BoobyTrapComponent.CanTriggerTrap(sim.SimDescription);
			smc.SetParameter("isBoobyTrapped", flag2);
			if (flag)
			{
				smc.SetParameter("scootEast?", text2 == "E");
				smc.SetParameter("ChessTable", Parent is ChessTable);
				ChairState = State.Angled;
				smc.RequestState("x", kStateSittingAngled);
			}
			else
			{
				ChairState = State.Straight;
				smc.RequestState("x", kStateSittingNoTable);
			}
			if (flag2)
			{
				TriggerTrap(sitPosture.Sim);
			}
			if (SculptureComponent != null && SculptureComponent.Material == SculptureComponent.SculptureMaterial.Ice)
			{
				sim.BuffManager.AddElementPaused(BuffNames.Chilly, Origin.FromSittingOnIce);
			}
			return true;
		}

		public void StateMachineStandAndExit(Sim sim, StateMachineClient smc)
		{
			bool flag = IsParentedToSurface();
			Slot[] array2;
			if (flag)
			{
				if (ChosenSlot != Slot.None)
				{
					Slot[] array = (RandomUtil.CoinFlip() ? sRouteSlotsTableExitA : sRouteSlotsTableExitB);
					array2 = new Slot[3]
					{
						ChosenSlot,
						array[0],
						array[1]
					};
				}
				else
				{
					array2 = (RandomUtil.CoinFlip() ? sRouteSlotsTableExitA : sRouteSlotsTableExitB);
				}
			}
			else
			{
				array2 = (RandomUtil.CoinFlip() ? sRouteSlotsNoTableExitA : sRouteSlotsNoTableExitB);
			}
			int num = -1;
			int num3 = array2.Length;
			int num2 = 0;
			try
			{
				if (!DisableFootprint("ftp_Feet"))
				{
				}
				while (num == -1 && num2 < 3)
				{
					num = FindAvailableExitSlot(sim, array2, 0);
					if (num == -1)
					{
						Slot[] array3 = array2;
						foreach (Slot footprintNameHash in array3)
						{
							EnableFootprintAndPushSims((uint)footprintNameHash, sim, false);
						}
					}
					num2++;
				}
				if (!flag)
				{
					EnableFootprintAndPushSims(ResourceUtils.HashString32("ftp_Feet"), sim, null, 0.475f);
				}
				if (num < 0)
				{
					ThoughtBalloonManager.BalloonData balloonData = new ThoughtBalloonManager.BalloonData("t_balloon_routefail");
					balloonData.BalloonType = ThoughtBalloonTypes.kSpeechBalloon;
					balloonData.mPriority = ThoughtBalloonPriority.High;
					balloonData.LowAxis = ThoughtBalloonAxis.kDislike;
					sim.ThoughtBalloonManager.ShowBalloon(balloonData);
					smc.RequestState("x", "routeFail");
				}
				else
				{
					ChosenSlot = array2[num];
					sim.RoutePlannedExitSlot = ChosenSlot;
					string text = ((!flag) ? "Out_NoTable_" : "Out_Table_");
					ChairState = State.Straight;
					string text2 = GeographicDirections[ChosenSlot];
					EnableFootprintAndPushSims((uint)ChosenSlot, sim);
					smc.RequestState("x", text + text2);
					DisableFootprint("ftp_Feet");
					DisableFootprint("ftp_Back");
					sim.BuffManager.UnpauseBuff(BuffNames.Chilly);
					sim.PopPosture();
				}
			}
			finally
			{
				Slot[] array4 = array2;
				foreach (Slot footprintNameHash2 in array4)
				{
					DisableFootprint((uint)footprintNameHash2);
				}
				if (num < 0 && !flag)
				{
					EnableFootprintAndPushSims(ResourceUtils.HashString32("ftp_Feet"), sim, null, 0.475f);
				}
				if (flag)
				{
					IsFootprintEnabled(ResourceUtils.HashString32("ftp_Feet"));
				}
			}
		}

		public InteractionInstance GetSitAngleTransition(InteractionInstance interaction)
		{
			if (interaction.InstanceActor.Posture.Container == this && IsParentedToSurface())
			{
				if (ChairState == State.Straight && interaction.PosturePreconditions.ContainsCheck(CommodityKind.ChairNotScootedIntoSurface))
				{
					return SitTransitionStraightToAngled.Singleton.CreateInstance(this, interaction.InstanceActor, interaction.GetPriority(), false, false);
				}
				if (ChairState == State.Angled && interaction.PosturePreconditions.ContainsCheck(CommodityKind.ChairScootedIntoSurface))
				{
					return SitTransitionAngledToStraight.Singleton.CreateInstance(this, interaction.InstanceActor, interaction.GetPriority(), false, false);
				}
			}
			return null;
		}

		public string GetSitStateName()
		{
			if (!IsParentedToSurface())
			{
				return kStateSittingNoTable;
			}
			if (ChairState != State.Straight)
			{
				return kStateSittingAngled;
			}
			return kStateSittingStraight;
		}

		public string GetIdleStateName(Sim actor)
		{
			return "SitIdles";
		}

		public float GetCouchPotatoMultiplier(Sim sim)
		{
			return 1f;
		}

		public bool CanSetTrap(Sim sim, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
		{
			if (IsParentedToSurface())
			{
				greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(Localization.LocalizeString("Gameplay/Objects/Seating:SetBoobyTrapParentedToTable"));
				return false;
			}
			return !BeingUsed;
		}

		public StateMachineClient GetSetTrapStateMachine(Sim sim)
		{
			return StateMachineAcquireAndInit(sim);
		}

		public bool PreSetTrap(Sim sim, StateMachineClient smc)
		{
			SitData partToSitDownIn;
			Slot routingSlot;
			object context;
			if (!RouteToForSitting(sim, Slot.None, false, out partToSitDownIn, out routingSlot, out context))
			{
				return false;
			}
			string stateName;
			switch (routingSlot)
			{
			case Slot.RoutingSlot_0:
				stateName = "Enter Set Trap - East";
				break;
			case Slot.RoutingSlot_4:
				stateName = "Enter Set Trap - West";
				break;
			default:
				stateName = "Enter Set Trap - North";
				break;
			}
			smc.EnterState("x", stateName);
			AddToUseList(sim);
			return true;
		}

		public bool SetTrap(Sim sim, StateMachineClient smc)
		{
			smc.RequestState("x", "Set Booby Trap");
			return true;
		}

		public void PostSetTrap(Sim sim, StateMachineClient smc)
		{
			smc.RequestState("x", "Exit Set Trap");
			RemoveFromUseList(sim);
		}

		public bool TriggerTrap(Sim sim)
		{
			BoobyTrapComponent.OnTrapTriggered(sim);
			BuffNames guid = (sim.TraitManager.HasAnyElement(BoobyTrapComponent.TrapTuning.PositivePrankTraits) ? BuffNames.Amused : BuffNames.Embarrassed);
			sim.BuffManager.AddElement(guid, Origin.FromPrankWhoopeeCushion);
			return true;
		}

		public InteractionInstance GetSetTrapInteraction(Sim sim)
		{
			return SetBoobyTrap.Singleton.CreateInstance(this, sim, new InteractionPriority(InteractionPriorityLevel.High), false, true);
		}

		public InteractionInstance GetSetTrapForInteraction(Sim sim)
		{
			return Sit.Singleton.CreateInstance(this, sim, new InteractionPriority(InteractionPriorityLevel.High), false, false);
		}

		public bool IsParentedToSurface()
		{
			return Parent is IChairOwningSurface;
		}

		public bool GetInChair(Sim s)
		{
			return false;
		}

		public bool GetOutOfChair(Sim s)
		{
			return false;
		}

		public bool RouteToObjectForDusting(InteractionInstance ii)
		{
			SitData partToSitDownIn;
			Slot routingSlot;
			object context;
			if (!RouteToForSitting(ii.InstanceActor, Slot.RoutingSlot_0, false, out partToSitDownIn, out routingSlot, out context))
			{
				return false;
			}
			return ii.InstanceActor.RouteTurnToFace(Position);
		}
	}
}
