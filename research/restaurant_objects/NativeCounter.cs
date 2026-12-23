using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.InteractionsShared;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Plumbing;
using Sims3.Gameplay.Objects.Seating;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;

namespace Sims3.Gameplay.Objects.Counters
{
	public abstract class Counter : Cabinetry, ISurface, ICounter, ISmashableObjectWhileBurning, INotHauntable, ICanBeDusted, IDanceOnCounterOrTableObject, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
	{
		public class Clean : CleanableComponent.Clean<Counter>
		{
			private new sealed class Definition : Definition<Clean>, IProvidesTraitShortcutName
			{
				public string GetTraitShortcutName(Sim actor, IGameObject target, InteractionObjectPair iop)
				{
					if (actor.HasTrait(TraitNames.Neat))
					{
						return LocalizeString("NeatInteractionName");
					}
					return LocalizeString("TraitInteractionName");
				}
			}

			private const string sLocalizationKey = "Gameplay/Objects/Counters/Counter/Clean";

			private List<GameObject> mFadedOutObjects = new List<GameObject>();

			public static readonly InteractionDefinition Singleton = new Definition();

			private static string LocalizeString(string name, params object[] parameters)
			{
				return Localization.LocalizeString("Gameplay/Objects/Counters/Counter/Clean:" + name, parameters);
			}

			protected override bool Run()
			{
				if (Target.InUse && Target.PetSurfaceComponent != null && Target.PetSurfaceComponent.BeingUsed)
				{
					foreach (Sim item in Target.ActorsUsingMe)
					{
						if (item.IsPet)
						{
							ShooOff.Singleton.CreateInstance(item, Actor, GetPriority(), Autonomous, CancellableByPlayer).RunInteraction();
							Actor.LoopIdle();
							while (item.InteractionQueue.HasInteractionOfType(JumpOffObject.Singleton))
							{
								Simulator.Sleep(5u);
							}
							break;
						}
					}
				}
				Route route = Actor.CreateRoute();
				foreach (GameObject containedObject in Target.GetContainedObjectList<GameObject>(Target.ContainmentSlots))
				{
					route.AddObjectToIgnoreForRoute(containedObject.ObjectId);
				}
				route.PlanToSlot(Target, Target.MapSlot(Cabinetry.kRoutingSlotBase));
				if (!Actor.DoRoute(route) || Target.InUse)
				{
					return false;
				}
				CleanableComponent cleanable = Target.Cleanable;
				if (!cleanable.NeedsToBeCleaned)
				{
					return false;
				}
				foreach (GameObject containedObject2 in Target.GetContainedObjectList<GameObject>(Target.ContainmentSlots))
				{
					if (TestFadeOut(containedObject2))
					{
						containedObject2.FadeOutThisAndChildren(mFadedOutObjects);
					}
				}
				StandardEntry();
				EnterStateMachine("Counter", "Enter", "x", "counter");
				SetParameter("IkSuffix", Target.IkSuffix);
				AnimateSim("Clean");
				cleanable.CleanStart(this);
				BeginCommodityUpdates();
				bool flag = DoLoop(ExitReason.Default);
				EndCommodityUpdates(flag);
				cleanable.CleanStop(this);
				AnimateSim("Exit");
				StandardExit();
				return flag;
			}

			public static bool TestFadeOut(GameObject containedObject)
			{
				if (containedObject == null || containedObject is Sink || containedObject is ChairBarStool)
				{
					return false;
				}
				return true;
			}

			public override void Cleanup()
			{
				foreach (GameObject mFadedOutObject in mFadedOutObjects)
				{
					mFadedOutObject.FadeIn();
				}
				base.Cleanup();
			}
		}

		[Tunable]
		private static CleanableComponent.Tuning kCleanableTuning;

		private static Slot[][] CounterBaseContainmentSlots;

		private static SurfaceAddOn[] CounterBaseSurfaceAddOns;

		protected SurfaceTypes mSurfaceType;

		public virtual CleanableComponent.Tuning CleanableTuning
		{
			get
			{
				return kCleanableTuning;
			}
		}

		public Cabinet Cabinet
		{
			get
			{
				Vector3 positionOfSlot = GetPositionOfSlot(Cabinetry.kCabinetSlot);
				Cabinet[] objects = LotCurrent.GetObjects<Cabinet>();
				foreach (Cabinet cabinet in objects)
				{
					if ((positionOfSlot - cabinet.Position).LengthSqr() < 0.01f)
					{
						return cabinet;
					}
				}
				return null;
			}
		}

		public bool Island
		{
			get
			{
				return IsIsland;
			}
		}

		public virtual SurfacePair Surface
		{
			get
			{
				return new SurfacePair(CounterBaseSurfaceAddOns[(int)Section], this);
			}
		}

		public PrivateEyeInteractions.DustingLoopState AnimationStateName
		{
			get
			{
				return PrivateEyeInteractions.DustingLoopState.DustCounterLoop;
			}
		}

		public SurfaceHeight HeightForDusting
		{
			get
			{
				return SurfaceHeight.Counter;
			}
		}

		static Counter()
		{
			kCleanableTuning = new CleanableComponent.Tuning();
			CounterBaseSurfaceAddOns = new SurfaceAddOn[Cabinetry.SectionCount];
			SurfaceAddOn surfaceAddOn = new SurfaceAddOn();
			surfaceAddOn.AddSurface(Cabinetry.kContainmentSlotCenterBase, new Slot[1] { Cabinetry.kRoutingSlotBase }, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, null);
			surfaceAddOn.AddSurface(Cabinetry.kContainmentSlotCenterBase, new Slot[1] { Cabinetry.kRoutingSlotChildBase }, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, null, true);
			surfaceAddOn.AddSurface(Cabinetry.kContainmentSlotFoodPrepBase, new Slot[1] { Cabinetry.kRoutingSlotBase }, SurfaceType.Prep, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, null);
			surfaceAddOn.AddSurface(Cabinetry.kSinkSlotBase, new Slot[1] { Cabinetry.kRoutingSlotSinkBase }, SurfaceType.Sink, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, null);
			surfaceAddOn.AddSurface(Cabinetry.kSinkSlotBase, new Slot[1] { Cabinetry.kRoutingSlotBase }, SurfaceType.Sink, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, null, true);
			surfaceAddOn.AddSurface(Cabinetry.kDecoBase0, 1f, 360f, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.Default, null);
			surfaceAddOn.AddSurface(Cabinetry.kDecoBase1, 1f, 360f, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.Default, null);
			surfaceAddOn.AddSurface(Cabinetry.kDecoBase2, 1f, 360f, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.Default, null);
			CounterBaseSurfaceAddOns[0] = surfaceAddOn;
			CounterBaseSurfaceAddOns[1] = surfaceAddOn;
			CounterBaseSurfaceAddOns[3] = surfaceAddOn;
			CounterBaseSurfaceAddOns[2] = surfaceAddOn;
			SurfaceAddOn surfaceAddOn2 = new SurfaceAddOn();
			surfaceAddOn2.AddSurface(Cabinetry.kContainmentSlotCenterCorner, new Slot[1] { Cabinetry.kRoutingSlotCorner }, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, null);
			surfaceAddOn2.AddSurface(Cabinetry.kContainmentSlotCenterCorner, new Slot[1] { Cabinetry.kRoutingSlotChildCorner }, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, null, true);
			surfaceAddOn2.AddSurface(Cabinetry.kContainmentSlotFoodPrepCorner, new Slot[1] { Cabinetry.kRoutingSlotCorner }, SurfaceType.Prep, SurfaceHeight.Counter, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, null);
			surfaceAddOn2.AddSurface(Cabinetry.kDecoCorner0, 1f, 360f, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.Default, null);
			surfaceAddOn2.AddSurface(Cabinetry.kDecoCorner1, 1f, 360f, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.Default, null);
			surfaceAddOn2.AddSurface(Cabinetry.kDecoCorner2, 1f, 360f, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.Default, null);
			surfaceAddOn2.AddSurface(Cabinetry.kDecoCorner3, 1f, 360f, SurfaceType.Normal, SurfaceHeight.Counter, CarrySystemPutDownRule.Default, null);
			CounterBaseSurfaceAddOns[4] = surfaceAddOn2;
			CounterBaseContainmentSlots = new Slot[Cabinetry.SectionCount][];
			CounterBaseContainmentSlots[0] = Slots.HashA("ContainmentSlotCenterBase", "ContainmentSlotFoodPrepBase", "DecoBase0", "DecoBase1", "DecoBase2", "DecoCommon0", "DecoCommon1", "DecoCommon2", "DecoCommon3");
			CounterBaseContainmentSlots[3] = CounterBaseContainmentSlots[0];
			CounterBaseContainmentSlots[2] = CounterBaseContainmentSlots[0];
			CounterBaseContainmentSlots[1] = CounterBaseContainmentSlots[0];
			CounterBaseContainmentSlots[5] = null;
			CounterBaseContainmentSlots[4] = Slots.HashA("ContainmentSlotCenterCorner", "ContainmentSlotFoodPrepCorner", "DecoCorner0", "DecoCorner1", "DecoCorner2", "DecoCorner3", "DecoCommon1", "DecoCommon2", "DecoCommon3");
		}

		public override void OnCreation()
		{
			base.OnCreation();
			TypeName = "Counter";
		}

		public override void OnStartup()
		{
			base.OnStartup();
			ContainmentSlotSuite = CounterBaseContainmentSlots;
			RemoveComponent<UpgradableComponent>();
			AddComponent<CleanableComponent>(new object[1] { CleanableTuning });
			AddInteraction(Clean.Singleton);
			AddInteraction(DanceOnCounterOrTable.Singleton);
			if (GameUtils.IsInstalled(ProductVersion.EP5))
			{
				AddComponent<PetSurfaceComponent>(new object[2]
				{
					new PetSurfaceData(Slot.None, Cabinetry.kContainmentSlotCenterBase, PetSurfaceData.JumpStyle.RadialRouteContainmentForwardOnly),
					PetSurfaceComponent.kAdultAndElderCats
				});
			}
		}

		public override void OnLoad()
		{
			RemoveComponent<PetSurfaceComponent>();
			base.OnLoad();
		}

		public override void OnWorldLoad()
		{
			base.OnWorldLoad();
			ICounterAppliance appliance = Appliance;
			if (appliance != null)
			{
				appliance.Counter = this;
			}
		}

		public override bool HandToolAllowIntersection(IGameObject objectToIntersect, Matrix44 testMatrix, bool bThisObjectShifted)
		{
			if (objectToIntersect is Cabinet)
			{
				return true;
			}
			return base.HandToolAllowIntersection(objectToIntersect, testMatrix, bThisObjectShifted);
		}

		public override void OnHandToolPickup(ePickupTypeHandTool pickupType)
		{
			base.OnHandToolPickup(ePickupTypeHandTool.kPickupTypeGrabbed);
			CheckCabinetFootprintOnBuyModeExit();
			if (InInventory && ePickupTypeHandTool.kPickupTypeCreated == pickupType)
			{
				AddToWorld();
			}
		}

		public override void OnHandToolPlacementOnTerrain()
		{
			base.OnHandToolPlacementOnTerrain();
			CheckCabinetFootprintOnBuyModeExit();
		}

		public override void SlurpComplatesFromNeighbors(bool bUndoable)
		{
			if (LeftPartner != null)
			{
				BuyModeSuite.SlurpComplates(this, LeftPartner, bUndoable);
			}
			else if (RightPartner != null)
			{
				BuyModeSuite.SlurpComplates(this, RightPartner, bUndoable);
			}
		}

		private void CheckCabinetFootprintOnBuyModeExit()
		{
			Cabinet cabinet = Cabinet;
			if (cabinet != null)
			{
				cabinet.SetFootprintCheckAlarm();
			}
		}

		public override ResourceKey GetResourceKeyForClone(bool movingOut)
		{
			if (movingOut)
			{
				return ModularBuyModeObjectRegistry.GetBaseKey(this);
			}
			return base.GetResourceKeyForClone(movingOut);
		}

		public string GetPetOnSurfaceJazzState(bool accepted)
		{
			string text = (accepted ? "Accept " : "Reject ");
			string text2 = "Counter";
			if (accepted)
			{
				if (Section == Section.InsideCorner || Section == Section.OutsideCorner)
				{
					text2 = "Counter_Corner";
				}
				else if (Island)
				{
					if (Section == Section.EastCap)
					{
						text2 = "Counter_IslandE";
					}
					else if (Section == Section.WestCap)
					{
						text2 = "Counter_IslandW";
					}
				}
			}
			return text + text2;
		}

		public SurfaceTypes GetSoundMaterial(uint index)
		{
			return mSurfaceType;
		}

		public void SetSoundMaterial(uint index, SurfaceTypes soundMaterial)
		{
			if (index == 1)
			{
				mSurfaceType = soundMaterial;
			}
		}

		public bool RouteToObjectOnSurface(Sim sim, IGameObject objectOnSurface)
		{
			return SurfaceUtil.RouteToObjectOnSurface(this, sim, objectOnSurface);
		}

		public Slot GetDanceSlot()
		{
			return Slots.Hash("ContainmentSlotCenterBase");
		}

		public virtual List<Slot> GetDanceOnRoutingSlots(Sim dancer)
		{
			List<Slot> list = new List<Slot>();
			list.Add(Slots.Hash("RoutingSlotBase"));
			return list;
		}

		public bool IsIslandCounter(Slot slot, ref bool slotIsBackSide)
		{
			slotIsBackSide = slot != Slots.Hash("RoutingSlotBase");
			return IsIsland;
		}

		public List<GameObject> GetContainedObjects()
		{
			List<Slot> list = new List<Slot>(ContainmentSlots);
			foreach (SurfaceSlot surfaceSlot in Surface.AddOn.SurfaceSlots)
			{
				list.Add(surfaceSlot.ContainmentSlot);
			}
			return new List<GameObject>(GetContainedObjectList<GameObject>(list.ToArray()));
		}

		public string GetDanceOnObjectInteractionLocalizedString()
		{
			return Localization.LocalizeString("Gameplay/Objects/Counters/Counter:DanceOnCounter");
		}

		public bool ObjectSpecificTest(Sim a, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
		{
			switch (Section)
			{
			case Section.InsideCorner:
			case Section.OutsideCorner:
				return false;
			default:
				return true;
			}
		}

		public static void PostWorldLoadFixup()
		{
			List<Counter> list = new List<Counter>(Queries.GetObjects<Counter>());
			foreach (Counter item in list)
			{
				Sink sink = item.GetContainedObject(item.MapSlot(Cabinetry.kContainmentSlotFoodPrepBase)) as Sink;
				if (sink != null)
				{
					sink.ParentToSlot(item, item.MapSlot(Cabinetry.kSinkSlotBase));
				}
			}
		}

		public bool RouteToObjectForDusting(InteractionInstance ii)
		{
			return ii.InstanceActor.RouteToObjectRadius(this, 0.7f);
		}
	}
}
