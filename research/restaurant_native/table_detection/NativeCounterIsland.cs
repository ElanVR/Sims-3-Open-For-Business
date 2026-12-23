using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.Electronics;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;

namespace Sims3.Gameplay.Objects.Counters;

public abstract class CounterIsland : Counter, IEatingSurface, ISurface, ISmashableObjectWhileBurning, IAmEatingSurface, IHasSnackBowl, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
{
	private sealed class PlaceSnackBowl : ImmediateInteraction<Sim, CounterIsland>
	{
		private sealed class Definition : ImmediateInteractionDefinition<Sim, CounterIsland, PlaceSnackBowl>
		{
			private SnackBowlType mType;

			protected override string GetInteractionName(Sim a, CounterIsland target, InteractionObjectPair interaction)
			{
				return SnackBowl.LocalizeString("PlaceSnackBowl" + mType, "", SnackBowl.kRefillEmptyCost);
			}

			protected override bool Test(Sim a, CounterIsland target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.FamilyFunds < SnackBowl.kRefillEmptyCost)
				{
					greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(SnackBowl.LocalizeString("NotEnoughMoney"));
					return false;
				}
				if (target.GetContainedObject("ContainmentSlotCenterBase") == null && target.CurrentSnackBowl == null)
				{
					return a.LotHome == target.LotCurrent;
				}
				return false;
			}

			public Definition()
			{
			}

			public Definition(SnackBowlType type)
			{
				mType = type;
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[1] { SnackBowl.LocalizeString("CreatePath") };
			}

			protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters parameters)
			{
				PlaceSnackBowl placeSnackBowl = new PlaceSnackBowl();
				placeSnackBowl.SetSnackType(mType);
				placeSnackBowl.Init(ref parameters);
				return placeSnackBowl;
			}

			protected override void AddInteractions(InteractionObjectPair iop, Sim actor, CounterIsland target, List<InteractionObjectPair> results)
			{
				foreach (SnackBowlType value in Enum.GetValues(typeof(SnackBowlType)))
				{
					results.Add(new InteractionObjectPair(new Definition(value), target));
				}
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		private SnackBowlType mSnackType;

		public void SetSnackType(SnackBowlType type)
		{
			mSnackType = type;
		}

		protected override bool Run()
		{
			if (Actor.FamilyFunds < SnackBowl.kRefillEmptyCost)
			{
				return false;
			}
			Actor.ModifyFunds(-SnackBowl.kRefillEmptyCost);
			SnackBowlInitParameters initData = new SnackBowlInitParameters(mSnackType);
			SnackBowl snackBowl = GlobalFunctions.CreateObjectOutOfWorld("BowlSnack", ProductVersion.EP6, "Sims3.Gameplay.Objects.Miscellaneous.SnackBowl", initData) as SnackBowl;
			snackBowl.SetSnackType(mSnackType);
			snackBowl.SetOpacity(0f, 0f);
			if (snackBowl.ParentToSurface(Target, Target.SlotSnackBowl))
			{
				EventTracker.SendEvent(EventTypeId.kPutOutSnackBowl, Actor);
				snackBowl.FadeIn(yield: true, 1f);
				return true;
			}
			return false;
		}
	}

	private static Slot[][] CounterIslandSuiteContainmentSlots;

	private static SurfaceAddOn[] CounterIslandSurfaceAddOns;

	private static readonly float kRouteRadius;

	private static float kRouteAngle;

	private static SlotPair[][] CounterIslandSuiteFoodSlotPairs;

	[Tunable]
	private static EatingSurfaceTuning kEatingSurfaceTuning;

	public override SurfacePair Surface => new SurfacePair(CounterIslandSurfaceAddOns[(int)Section], this);

	public virtual EatingSurfaceTuning EatingSurfaceTuning => kEatingSurfaceTuning;

	public SlotPair[] FoodSlotPairs => CounterIslandSuiteFoodSlotPairs[(int)Section];

	public bool AllowWaitForOthers => true;

	public Slot SlotSnackBowlRouting => MapSlot(Slot.RoutingSlotBase);

	public Slot SlotSnackBowl => MapSlot(Cabinetry.kContainmentSlotFoodPrepBase);

	public Slot SlotSnackBowlChair => MapSlot(Cabinetry.kStoolCommon);

	public ISnackBowl CurrentSnackBowl
	{
		get
		{
			ISnackBowl result = null;
			if (GetContainedObject(SlotSnackBowl) != null && GetContainedObject(SlotSnackBowl) is ISnackBowl)
			{
				result = GetContainedObject(SlotSnackBowl) as ISnackBowl;
			}
			return result;
		}
	}

	static CounterIsland()
	{
		kRouteRadius = 0.7f;
		kRouteAngle = 360f;
		kEatingSurfaceTuning = new EatingSurfaceTuning();
		CounterIslandSurfaceAddOns = new SurfaceAddOn[Cabinetry.SectionCount];
		SurfaceType surfaceType = SurfaceType.Computer;
		SurfaceAddOn surfaceAddOn = new SurfaceAddOn();
		surfaceAddOn.AddSurface(Cabinetry.kContainmentSlotCenterBase, new Slot[1] { Cabinetry.kRoutingSlotBase }, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, new Slot[0]);
		surfaceAddOn.AddSurface(Cabinetry.kContainmentSlotCenterBase, new Slot[1] { Cabinetry.kRoutingSlotChildBase }, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, new Slot[0], isChildOnlySlot: true);
		surfaceAddOn.AddSurface(Cabinetry.kContainmentSlotFoodPrepBase, new Slot[1] { Cabinetry.kRoutingSlotBase }, SurfaceType.Prep, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, new Slot[0]);
		surfaceAddOn.AddSurface(Cabinetry.kPlateCommon, kRouteRadius, kRouteAngle, SurfaceType.Eating, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, new Slot[1] { Cabinetry.kStoolCommon }, bUseChairRoutingSlots: true);
		surfaceAddOn.AddSurface(Cabinetry.kLaptopCommon, kRouteRadius, kRouteAngle, surfaceType, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, new Slot[1] { Cabinetry.kStoolCommon });
		surfaceAddOn.AddSurface(Cabinetry.kFutureBarSlot, new Slot[1] { Cabinetry.kRoutingSlotFutureBar }, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, new Slot[1] { Cabinetry.kStoolCommon });
		surfaceAddOn.AddSurface(Cabinetry.kDecoBase0, 1f, 360f, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.Default, null);
		surfaceAddOn.AddSurface(Cabinetry.kDecoBase1, 1f, 360f, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.Default, null);
		surfaceAddOn.AddSurface(Cabinetry.kDecoCommon0, 1f, 360f, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.Default, null);
		CounterIslandSurfaceAddOns[0] = surfaceAddOn;
		CounterIslandSurfaceAddOns[3] = surfaceAddOn;
		CounterIslandSurfaceAddOns[2] = surfaceAddOn;
		SurfaceAddOn surfaceAddOn2 = new SurfaceAddOn();
		surfaceAddOn2.AddSurface(Cabinetry.kContainmentSlotCenterCorner, new Slot[1] { Cabinetry.kRoutingSlotCorner }, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, new Slot[0]);
		surfaceAddOn2.AddSurface(Cabinetry.kContainmentSlotCenterCorner, new Slot[1] { Cabinetry.kRoutingSlotChildCorner }, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, new Slot[0], isChildOnlySlot: true);
		surfaceAddOn2.AddSurface(Cabinetry.kContainmentSlotFoodPrepCorner, new Slot[1] { Cabinetry.kRoutingSlotBase }, SurfaceType.Prep, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, new Slot[0]);
		surfaceAddOn2.AddSurface(Cabinetry.kPlateCommon, kRouteRadius, kRouteAngle, SurfaceType.Eating, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, new Slot[1] { Cabinetry.kStoolCommon }, bUseChairRoutingSlots: true);
		surfaceAddOn2.AddSurface(Cabinetry.kPlateCorner, kRouteRadius, kRouteAngle, SurfaceType.Eating, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, new Slot[1] { Cabinetry.kStoolCorner });
		surfaceAddOn2.AddSurface(Cabinetry.kLaptopCommon, kRouteRadius, kRouteAngle, surfaceType, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, new Slot[1] { Cabinetry.kStoolCommon });
		surfaceAddOn2.AddSurface(Cabinetry.kLaptopCorner, kRouteRadius, kRouteAngle, surfaceType, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, new Slot[1] { Cabinetry.kStoolCorner });
		surfaceAddOn2.AddSurface(Cabinetry.kDecoCorner0, 1f, 360f, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.Default, null);
		surfaceAddOn2.AddSurface(Cabinetry.kDecoCorner1, 1f, 360f, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.Default, null);
		surfaceAddOn2.AddSurface(Cabinetry.kDecoCommon0, 1f, 360f, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.Default, null);
		CounterIslandSurfaceAddOns[4] = surfaceAddOn2;
		CounterIslandSuiteContainmentSlots = new Slot[Cabinetry.SectionCount][];
		CounterIslandSuiteContainmentSlots[0] = new Slot[8]
		{
			Cabinetry.kContainmentSlotCenterBase,
			Cabinetry.kDecoBase0,
			Cabinetry.kDecoBase1,
			Cabinetry.kDecoCommon0,
			Cabinetry.kPlateCommon,
			Cabinetry.kLaptopCommon,
			Cabinetry.kFutureBarSlot,
			Cabinetry.kStoolCommon
		};
		CounterIslandSuiteContainmentSlots[3] = CounterIslandSuiteContainmentSlots[0];
		CounterIslandSuiteContainmentSlots[2] = CounterIslandSuiteContainmentSlots[0];
		CounterIslandSuiteContainmentSlots[1] = null;
		CounterIslandSuiteContainmentSlots[5] = null;
		CounterIslandSuiteContainmentSlots[4] = new Slot[11]
		{
			Cabinetry.kContainmentSlotCenterCorner,
			Cabinetry.kDecoCorner0,
			Cabinetry.kDecoCorner1,
			Cabinetry.kDecoCommon0,
			Cabinetry.kPlateCommon,
			Cabinetry.kPlateCorner,
			Cabinetry.kLaptopCommon,
			Cabinetry.kFutureBarSlot,
			Cabinetry.kLaptopCorner,
			Cabinetry.kStoolCommon,
			Cabinetry.kStoolCorner
		};
		CounterIslandSuiteFoodSlotPairs = new SlotPair[Cabinetry.SectionCount][];
		CounterIslandSuiteFoodSlotPairs[0] = new SlotPair[1];
		CounterIslandSuiteFoodSlotPairs[0][0] = new SlotPair(Cabinetry.kStoolCommon, Cabinetry.kPlateCommon);
		CounterIslandSuiteFoodSlotPairs[3] = CounterIslandSuiteFoodSlotPairs[0];
		CounterIslandSuiteFoodSlotPairs[2] = CounterIslandSuiteFoodSlotPairs[0];
		CounterIslandSuiteFoodSlotPairs[4] = new SlotPair[2];
		CounterIslandSuiteFoodSlotPairs[4][0] = new SlotPair(Cabinetry.kStoolCommon, Cabinetry.kPlateCommon);
		CounterIslandSuiteFoodSlotPairs[4][1] = new SlotPair(Cabinetry.kStoolCorner, Cabinetry.kPlateCorner);
	}

	public override void OnStartup()
	{
		base.OnStartup();
		ContainmentSlotSuite = CounterIslandSuiteContainmentSlots;
		AddInteraction(SitHereForEating.Singleton);
		AddInteraction(PlaceSnackBowl.Singleton);
		if (GameUtils.IsInstalled(ProductVersion.EP3))
		{
			AddInteraction(BarProfessional.CounterInteractionProxy.Singleton);
		}
	}

	protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
	{
		base.AddDebugInteractions(debugInteractions);
		debugInteractions.Add(SnackBowl.DEBUG_PlaceSnackBowl.Singleton);
	}

	public override Section AttemptEastOrWestCap(Section newSection)
	{
		if (newSection == Section.Base)
		{
			if (LeftPartner == null && RightPartner != null)
			{
				newSection = Section.EastCap;
			}
			else if (LeftPartner != null && RightPartner == null)
			{
				newSection = Section.WestCap;
			}
		}
		return newSection;
	}

	public override bool HandToolAllowPlacementInSlot(IGameObject objectToPlaceInSlot, Slot slot, AdditionalSlotPlacementCheckResults checks)
	{
		if (objectToPlaceInSlot is FutureBar)
		{
			if (slot == Cabinetry.kFutureBarSlot)
			{
				checks.IgnoreSlotPlacementFlags = true;
				return true;
			}
			return false;
		}
		bool flag = base.HandToolAllowPlacementInSlot(objectToPlaceInSlot, slot, checks);
		if (flag)
		{
			ComputerLaptop computerLaptop = objectToPlaceInSlot as ComputerLaptop;
			HoloComputer holoComputer = objectToPlaceInSlot as HoloComputer;
			if (computerLaptop != null || holoComputer != null)
			{
				flag = (checks.IgnoreSlotPlacementFlags = slot == Cabinetry.kLaptopCommon || slot == Cabinetry.kLaptopCorner);
			}
		}
		return flag;
	}

	public override string GetPlacementFootprintName(Section section)
	{
		switch (section)
		{
		case Section.Base:
		case Section.TopOnly:
		case Section.WestCap:
		case Section.EastCap:
			return "counterIslandBase_ftp_placementShape";
		case Section.InsideCorner:
			return "counterIslandCorner_ftp_placementShape";
		case Section.OutsideCorner:
			return null;
		default:
			return null;
		}
	}

	public bool IsSimInFrontOfFood(Sim sim, IEdible food)
	{
		return EatingSurfaceImpl.IsSimInFrontOfFood(this, sim, food);
	}

	public bool IsFoodInFoodSlot(IEdible food)
	{
		return EatingSurfaceImpl.IsFoodInFoodSlot(this, food);
	}

	public SitData GetChairInFrontOfFood(IEdible food)
	{
		return EatingSurfaceImpl.GetChairInFrontOfFood(this, food);
	}

	public SlotPair GetClosestFreeSlotPair(Sim sim, IEdible food, bool bCheckForFoodSlot, ref bool bHasFreeFoodSlot)
	{
		return EatingSurfaceImpl.GetClosestFreeSlotPair(this, sim, food, bCheckForFoodSlot, ref bHasFreeFoodSlot);
	}

	public int NumOtherSimsAtSurface(Sim sim)
	{
		return EatingSurfaceImpl.NumOtherSimsAtSurface(this, sim);
	}

	public InteractionInstance GetSitHereForEatingTransition(Sim sim, ISittable chair, SlotPair foodSlotPair, InteractionPriority priority, bool autonomous, bool cancellableByPlayer)
	{
		return EatingSurfaceImpl.GetSitHereForEatingTransition(sim, chair, foodSlotPair, priority, autonomous, cancellableByPlayer);
	}

	public override List<Slot> GetDanceOnRoutingSlots(Sim dancer)
	{
		Slot slot = Slots.Hash("StoolCommon");
		Vector3 slotPosition = GetSlotPosition(slot);
		if (!dancer.CanRouteToPoint(slotPosition))
		{
			return base.GetDanceOnRoutingSlots(dancer);
		}
		List<Slot> list = new List<Slot>();
		list.Add(slot);
		return list;
	}

	public void DeleteSnackBowl()
	{
		CurrentSnackBowl.Destroy();
	}
}
