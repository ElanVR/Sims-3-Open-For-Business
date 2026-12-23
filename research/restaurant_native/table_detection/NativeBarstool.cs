using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.InteractionsShared;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;

namespace Sims3.Gameplay.Objects.Seating;

public abstract class ChairBarStool : GameObject, ISittable, ISmashableObjectWhileBurning, IGiveComfort, IChairBarStool, IChairScootable, IBoobyTrapExtended, IBoobyTrap, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
{
	public class ChairTuning
	{
		[TunableComment("Range: Positive integers.  Description:  Strength of the 'Comfy' buff that is added to the Sim when using the dining chair.")]
		public int ComfyBuffStrength = 30;
	}

	private sealed class Footprint1On : Interaction<Sim, ChairBarStool>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, ChairBarStool, Footprint1On>
		{
			protected override string GetInteractionName(Sim a, ChairBarStool target, InteractionObjectPair interaction)
			{
				return "Footprint1On";
			}

			protected override bool Test(Sim a, ChairBarStool target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.EnableFootprint("barstool_ftp_Feet");
			return true;
		}
	}

	private sealed class Footprint1Off : Interaction<Sim, ChairBarStool>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, ChairBarStool, Footprint1Off>
		{
			protected override string GetInteractionName(Sim a, ChairBarStool target, InteractionObjectPair interaction)
			{
				return "Footprint1Off";
			}

			protected override bool Test(Sim a, ChairBarStool target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.DisableFootprint("barstool_ftp_Feet");
			return true;
		}
	}

	private sealed class Footprint2On : Interaction<Sim, ChairBarStool>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, ChairBarStool, Footprint2On>
		{
			protected override string GetInteractionName(Sim a, ChairBarStool target, InteractionObjectPair interaction)
			{
				return "Footprint2On";
			}

			protected override bool Test(Sim a, ChairBarStool target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.EnableFootprint("barstool_ftp_Back");
			return true;
		}
	}

	private sealed class Footprint2Off : Interaction<Sim, ChairBarStool>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, ChairBarStool, Footprint2Off>
		{
			protected override string GetInteractionName(Sim a, ChairBarStool target, InteractionObjectPair interaction)
			{
				return "Footprint2Off";
			}

			protected override bool Test(Sim a, ChairBarStool target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.DisableFootprint("barstool_ftp_Back");
			return true;
		}
	}

	public const string kFootprintMain = "barstool_ftp_Center";

	public const string kFootprintSimFeet = "barstool_ftp_Feet";

	public const string kFootprintScootedOut = "barstool_ftp_Back";

	[Tunable]
	private static ChairTuning kTuning = new ChairTuning();

	[Tunable]
	private static LookAtTuning sLookAtTuning = new LookAtTuning();

	[TunableComment("Booby Trap Component Tuning.")]
	[Tunable]
	private static BoobyTrapComponent.BoobyTrapTuning kBoobyTrapTuning = new BoobyTrapComponent.BoobyTrapTuning();

	protected static Slot[] sRouteSlotsAll = new Slot[5]
	{
		Slot.RoutingSlot_0,
		Slot.RoutingSlot_1,
		Slot.RoutingSlot_2,
		Slot.RoutingSlot_3,
		Slot.RoutingSlot_4
	};

	protected static Slot[] sRouteSlotsSurface = new Slot[2]
	{
		Slot.RoutingSlot_0,
		Slot.RoutingSlot_1
	};

	protected static Slot[] sRouteSlotsPullOut = new Slot[2]
	{
		Slot.RoutingSlot_2,
		Slot.RoutingSlot_3
	};

	protected static Slot[] sRouteSlotsNoPullOut = new Slot[3]
	{
		Slot.RoutingSlot_0,
		Slot.RoutingSlot_1,
		Slot.RoutingSlot_4
	};

	public SitData SitData;

	public bool PulledOut;

	private IGameObject mAllowIntersectionObject;

	public virtual ChairTuning Tuning => kTuning;

	public override LookAtTuning LookAtTuning => sLookAtTuning;

	public BoobyTrapComponent.BoobyTrapTuning BoobyTrapTuning => kBoobyTrapTuning;

	public CounterIsland Counter => Parent as CounterIsland;

	public bool BeingUsed => InUse;

	public int ComfyScore => Tuning.ComfyBuffStrength;

	public string SetTrapInteractionName => Localization.LocalizeString("Gameplay/Objects/Seating:SetBoobyTrap");

	public string SetTrapInteractionTooltip => Localization.LocalizeString("Gameplay/Objects/Seating:SetBoobyTrapAlreadySet");

	public Slot TrapFxSlot => Slot.TransformBone;

	public Origin PrankedBuffOrigin => Origin.FromPrankWhoopeeCushion;

	public override void OnCreation()
	{
		Slot[] routingSlots = sRouteSlotsAll;
		SitDirection[] sitDirections = new SitDirection[1];
		SitData = new SitData(PartArea.Middle, routingSlots, sitDirections, Slot.None, "", SitStyle.Stool);
		base.OnCreation();
	}

	public override void OnStartup()
	{
		if (GameUtils.IsInstalled(ProductVersion.EP5) || GameUtils.IsInstalled(ProductVersion.EP7))
		{
			AddComponent<ScratchableRepairable>(new object[0]);
		}
		AddComponent<PartComponent<SitData>>(new object[1]
		{
			new List<SitData>(new SitData[1] { SitData })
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
		base.OnStartup();
	}

	protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
	{
		base.AddDebugInteractions(debugInteractions);
		debugInteractions.Add(Footprint1On.Singleton);
		debugInteractions.Add(Footprint1Off.Singleton);
		debugInteractions.Add(Footprint2On.Singleton);
		debugInteractions.Add(Footprint2Off.Singleton);
	}

	protected override void DoReset(ResetInformation resetInformation)
	{
		base.DoReset(resetInformation);
		ResetBindPose();
		PulledOut = false;
		DisableFootprint("barstool_ftp_Feet");
		DisableFootprint("barstool_ftp_Back");
	}

	public override void OnHandToolPickup(ePickupTypeHandTool pickupType)
	{
		if (pickupType == ePickupTypeHandTool.kPickupTypeGrabbed && Counter != null)
		{
			Counter.RepairSectionBasedOnContainedObjects();
		}
	}

	public override bool HandToolAllowIntersection(IGameObject objectToIntersect, Matrix44 testMatrix, bool bThisObjectShifted)
	{
		if (mAllowIntersectionObject == objectToIntersect)
		{
			return true;
		}
		return base.HandToolAllowIntersection(objectToIntersect, testMatrix, bThisObjectShifted);
	}

	public bool RouteToForSitting(Sim s, Slot preferredSlot, bool bCheckScootBack, out SitData partToSitDownIn, out Slot routingSlot, out object sitContext)
	{
		partToSitDownIn = null;
		routingSlot = Slot.None;
		sitContext = null;
		ISurface parentedSurface = GetParentedSurface();
		bool flag = IsParentedToSurface();
		Slot[] array = sRouteSlotsAll;
		if (flag)
		{
			InteractionInstance headInteraction = s.InteractionQueue.GetHeadInteraction();
			if (headInteraction.PosturePreconditions != null && headInteraction.PosturePreconditions.ContainsCheck(CommodityKind.ChairNotScootedIntoSurface))
			{
				array = sRouteSlotsPullOut;
			}
			if (headInteraction.PosturePreconditions != null && headInteraction.PosturePreconditions.ContainsCheck(CommodityKind.ChairScootedIntoSurface))
			{
				array = sRouteSlotsNoPullOut;
			}
			SurfaceSlot surfaceSlotFromContainedObject = parentedSurface.Surface.GetSurfaceSlotFromContainedObject(headInteraction.Target);
			if (surfaceSlotFromContainedObject != null)
			{
				Slot[] chairSlots = surfaceSlotFromContainedObject.ChairSlots;
				foreach (Slot slotName in chairSlots)
				{
					if (Parent.GetContainedObject(slotName) == this)
					{
						array = sRouteSlotsSurface;
					}
				}
			}
		}
		float[] array2 = new float[array.Length];
		bool flag2 = !bCheckScootBack || CanScootBack(s);
		if (!flag && IsRoutingSlotObstructed(s, Slot.RoutingSlot_4))
		{
			for (int j = 0; j < array2.Length; j++)
			{
				array2[j] = 0f;
				for (int k = 0; k < sRouteSlotsPullOut.Length; k++)
				{
					if (sRouteSlotsPullOut[k] == array[j])
					{
						array2[j] = (flag2 ? 3 : 0);
					}
				}
			}
		}
		else
		{
			for (int l = 0; l < array2.Length; l++)
			{
				array2[l] = 2f;
				if (array[l] == Slot.RoutingSlot_4)
				{
					array2[l] = 3f;
				}
				if (array[l] == preferredSlot)
				{
					array2[l] = 6f;
				}
				else if (flag)
				{
					for (int m = 0; m < sRouteSlotsSurface.Length; m++)
					{
						if (sRouteSlotsSurface[m] == array[l])
						{
							array2[l] = 5f;
						}
					}
				}
				for (int n = 0; n < sRouteSlotsPullOut.Length; n++)
				{
					if (sRouteSlotsPullOut[n] == array[l])
					{
						array2[l] = (flag2 ? (array2[l] - 1f) : 0f);
					}
				}
			}
		}
		PushSimsFromFootprint(ResourceUtils.HashString32("barstool_ftp_Center"), s, null, waitForPushes: false, 0.475f);
		uint num = ResourceUtils.HashString32("barstool_ftp_Back");
		uint num2 = ResourceUtils.HashString32("barstool_ftp_Feet");
		PushSimsFromFootprint(num, s, null, waitForPushes: false, 0.475f);
		PushSimsFromFootprint(num2, s, null, waitForPushes: false, 0.475f);
		Route route = s.CreateRoute();
		RoutePlanResult planResult = route.PlanToSlot(this, array, array2);
		if (!planResult.Succeeded())
		{
			route = s.CreateRoute();
			planResult.mType = RoutePlanResultType.FailedBecauseNoDestinationSpecified;
			planResult.mBlockerObjectId = ObjectId.Value;
			route.PlanResult = planResult;
		}
		if (!s.DoRoute(route))
		{
			return false;
		}
		if (bCheckScootBack && InUse && !ActorsUsingMe.Contains(s))
		{
			s.AddExitReason(ExitReason.ObjectInUse);
			return false;
		}
		routingSlot = (Slot)route.PlanResult.mDestSlotNameHash;
		bool flag3 = UsesPullOut(routingSlot);
		if (flag3 || !flag)
		{
			bool flag4 = IsActorUsingMe(s);
			if (!flag4)
			{
				AddToUseList(s);
			}
			if (bCheckScootBack && !PushSimsFromFootprint(flag3 ? num : num2, s, null, waitForPushes: true, 0.475f))
			{
				s.RouteTurnToFace(Position);
				s.PlayRouteFailure();
				if (!flag4)
				{
					RemoveFromUseList(s);
				}
				return false;
			}
			if (!flag4)
			{
				RemoveFromUseList(s);
			}
		}
		if (flag3 && bCheckScootBack && !CanScootBack(s))
		{
			s.RouteTurnToFace(Position);
			s.PlayRouteFailure();
			return false;
		}
		partToSitDownIn = SitData;
		return true;
	}

	public bool CanGetInAndOut(Sim s)
	{
		return CanScootBack(s);
	}

	public bool CanScootBack(Sim s)
	{
		Vector3 position = Position - ForwardVector * 0.75f;
		mAllowIntersectionObject = s;
		bool result = World.TestObjectPlacement(ObjectId, TestObjectPlacementBooleans.TemporaryPlacement, position, ForwardVector);
		mAllowIntersectionObject = null;
		return result;
	}

	public bool CanEnableFeetFootprint(Sim s)
	{
		if (IsParentedToSurface())
		{
			return false;
		}
		return !IsRoutingSlotObstructed(s, Slot.RoutingSlot_4);
	}

	public StateMachineClient StateMachineAcquireAndInit(Sim s)
	{
		StateMachineClient stateMachineClient = StateMachineClient.Acquire(s, "ChairBarStool");
		stateMachineClient.SetActor("x", s);
		stateMachineClient.SetActor("Stool", this);
		return stateMachineClient;
	}

	private static void SetIsMirrored(StateMachineClient smc, Slot routingSlot)
	{
		smc.SetParameter("IsMirrored", routingSlot == Slot.RoutingSlot_1 || routingSlot == Slot.RoutingSlot_3);
	}

	public bool StateMachineEnterAndSit(StateMachineClient smc, SittingPosture sitPosture, Slot routingSlot, object sitContext)
	{
		if (smc == null || sitPosture == null || sitPosture.Sim == null)
		{
			return false;
		}
		PulledOut = UsesPullOut(routingSlot);
		List<Sim> list = new List<Sim>();
		foreach (Sim sim in LotCurrent.GetSims())
		{
			if (sim.RoomId == RoomId && sim.CurrentInteraction is DanceOnCounterOrTable)
			{
				list.Add(sim);
			}
		}
		if (!PushSimsFromFootprint(ResourceUtils.HashString32("barstool_ftp_Center"), sitPosture.Sim, list, waitForPushes: true, 0.475f))
		{
			return false;
		}
		if (PulledOut)
		{
			if (!EnableFootprintAndPushSims(ResourceUtils.HashString32("barstool_ftp_Back"), sitPosture.Sim, list, 0.475f))
			{
				return false;
			}
		}
		else if (!IsParentedToSurface() && !EnableFootprintAndPushSims(ResourceUtils.HashString32("barstool_ftp_Feet"), sitPosture.Sim, list, 0.475f))
		{
			return false;
		}
		smc.EnterState("x", "EnterStanding" + GetStateNameSuffix(routingSlot));
		SetIsMirrored(smc, routingSlot);
		bool flag = BoobyTrapComponent != null && BoobyTrapComponent.CanTriggerTrap(sitPosture.Sim.SimDescription);
		smc.SetParameter("isBoobyTrapped", flag);
		smc.RequestState("x", "Sitting");
		if (flag)
		{
			TriggerTrap(sitPosture.Sim);
		}
		if (SculptureComponent != null && SculptureComponent.Material == SculptureComponent.SculptureMaterial.Ice)
		{
			sitPosture.Sim.BuffManager.AddElementPaused(BuffNames.Chilly, Origin.FromSittingOnIce);
		}
		return true;
	}

	public void StateMachineStandAndExit(Sim sim, StateMachineClient smc)
	{
		Slot slot = Slot.None;
		int num = -1;
		try
		{
			if (!PulledOut && -1 != FindAvailableExitSlot(sim, new Slot[1] { Slot.RoutingSlot_4 }, 0))
			{
				slot = Slot.RoutingSlot_4;
				EnableFootprintAndPushSims(824351304u, sim, waitForPushes: false);
			}
			if (slot == Slot.None)
			{
				Slot[] array = (PulledOut ? sRouteSlotsPullOut : sRouteSlotsNoPullOut);
				num = -1;
				int num2 = 0;
				while (num == -1 && num2 < 3)
				{
					num = FindAvailableExitSlot(sim, array, 0);
					if (num == -1)
					{
						Slot[] array2 = array;
						foreach (Slot footprintNameHash in array2)
						{
							EnableFootprintAndPushSims((uint)footprintNameHash, sim, waitForPushes: false);
						}
					}
					num2++;
				}
				if (num < 0)
				{
					ThoughtBalloonManager.BalloonData balloonData = new ThoughtBalloonManager.BalloonData("t_balloon_routefail");
					balloonData.BalloonType = ThoughtBalloonTypes.kSpeechBalloon;
					balloonData.mPriority = ThoughtBalloonPriority.High;
					balloonData.LowAxis = ThoughtBalloonAxis.kDislike;
					sim.ThoughtBalloonManager.ShowBalloon(balloonData);
					smc.RequestState("x", "routeFail");
					return;
				}
				slot = array[num];
			}
			SetIsMirrored(smc, slot);
			EnableFootprintAndPushSims((uint)slot, sim);
			smc.RequestState("x", "ExitStanding" + GetStateNameSuffix(slot));
			DisableFootprint("barstool_ftp_Feet");
			DisableFootprint("barstool_ftp_Back");
			sim.BuffManager.UnpauseBuff(BuffNames.Chilly);
			sim.PopPosture();
		}
		finally
		{
			DisableFootprint((uint)slot);
			Slot[] array3 = sRouteSlotsNoPullOut;
			foreach (Slot footprintNameHash2 in array3)
			{
				DisableFootprint((uint)footprintNameHash2);
			}
			Slot[] array4 = sRouteSlotsPullOut;
			foreach (Slot footprintNameHash3 in array4)
			{
				DisableFootprint((uint)footprintNameHash3);
			}
			DisableFootprint(824351304u);
		}
	}

	private bool UsesPullOut(Slot routingSlot)
	{
		switch (routingSlot)
		{
		case Slot.RoutingSlot_4:
		case Slot.RoutingSlot_0:
		case Slot.RoutingSlot_1:
			return false;
		case Slot.RoutingSlot_2:
		case Slot.RoutingSlot_3:
			return true;
		default:
			return false;
		}
	}

	private static string GetStateNameSuffix(Slot routingSlot)
	{
		switch (routingSlot)
		{
		case Slot.RoutingSlot_4:
			return "North";
		case Slot.RoutingSlot_0:
		case Slot.RoutingSlot_1:
			return "Normal";
		case Slot.RoutingSlot_2:
		case Slot.RoutingSlot_3:
			return "PullOut";
		default:
			return "Normal";
		}
	}

	public string GetSitStateName()
	{
		return "Sitting";
	}

	public string GetIdleStateName(Sim actor)
	{
		return "SittingIdle";
	}

	public InteractionInstance GetSitAngleTransition(InteractionInstance interaction)
	{
		return null;
	}

	public float GetCouchPotatoMultiplier(Sim sim)
	{
		return 1f;
	}

	public void UnparentedSitCheck()
	{
		if (!CanEnableFeetFootprint(null) && !CanScootBack(null))
		{
		}
	}

	public void ParentedScootBackCheck()
	{
		if (IsParentedToSurface())
		{
			CanScootBack(null);
		}
	}

	public bool IsParentedToSurface()
	{
		ISurface parentedSurface = GetParentedSurface();
		return parentedSurface != null;
	}

	private ISurface GetParentedSurface()
	{
		return Parent as ISurface;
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
		if (!RouteToForSitting(sim, Slot.None, bCheckScootBack: false, out var _, out var routingSlot, out var _))
		{
			return false;
		}
		smc.EnterState("x", routingSlot switch
		{
			Slot.RoutingSlot_0 => "Enter Set Trap - East", 
			Slot.RoutingSlot_4 => "Enter Set Trap - West", 
			_ => "Enter Set Trap - North", 
		});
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
		return SetBoobyTrap.Singleton.CreateInstance(this, sim, new InteractionPriority(InteractionPriorityLevel.High), isAutonomous: false, cancellableByPlayer: true);
	}

	public InteractionInstance GetSetTrapForInteraction(Sim sim)
	{
		return Sit.Singleton.CreateInstance(this, sim, new InteractionPriority(InteractionPriorityLevel.High), isAutonomous: false, cancellableByPlayer: false);
	}
}
