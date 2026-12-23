using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.Decorations;
using Sims3.Gameplay.Objects.Electronics;
using Sims3.Gameplay.Socializing;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;

namespace Sims3.Gameplay.Objects;

public abstract class TableDining : GameObject, ITableDining, IEatingSurface, ISurface, ISmashableObjectWhileBurning, IAmEatingSurface, ICanBeDusted, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent, IPetGuardable, IChairOwningEatingSurface, IChairOwningSurface
{
	protected const float kRadialDistanceFromCenterOfTable = 0.88f;

	protected static Slot[] sRouteSlotsAll = new Slot[7]
	{
		Slot.RoutingSlot_0,
		Slot.RoutingSlot_1,
		Slot.RoutingSlot_2,
		Slot.RoutingSlot_3,
		Slot.RoutingSlot_4,
		Slot.RoutingSlot_5,
		Slot.RoutingSlot_6
	};

	protected static SitDirection[] sDirectionsAll;

	protected SurfaceTypes mSurfaceType;

	[Tunable]
	private static EatingSurfaceTuning kEatingSurfaceTuning;

	public static GlobalFunctions.FindObjectValidityTest sCanUseTableTestDelegate;

	public abstract SurfaceAddOn SurfaceAddOn { get; }

	public abstract SlotPair[] FoodSlotPairs { get; }

	public abstract SlotPair[] PetJumpData { get; }

	public abstract Slot[] CenterContainmentSlots { get; }

	protected abstract Slot[] UnusableFishBowlSlots { get; }

	public abstract Slot[] StealFoodSlots { get; }

	public bool AllowWaitForOthers => true;

	public SurfacePair Surface => new SurfacePair(SurfaceAddOn, this);

	public virtual EatingSurfaceTuning EatingSurfaceTuning => kEatingSurfaceTuning;

	public override bool InUse
	{
		get
		{
			bool result = false;
			SlotPair[] foodSlotPairs = FoodSlotPairs;
			SlotPair[] array = foodSlotPairs;
			foreach (SlotPair slotPair in array)
			{
				if (IsSlotOccupied(slotPair.ChairSlot))
				{
					result = true;
					if (GetContainedObject(slotPair.ChairSlot) is ISittable { BeingUsed: false })
					{
						return false;
					}
				}
			}
			return result;
		}
	}

	public PrivateEyeInteractions.DustingLoopState AnimationStateName => PrivateEyeInteractions.DustingLoopState.DustDiningTableLoop;

	public SurfaceHeight HeightForDusting => SurfaceHeight.Table;

	public override void OnStartup()
	{
		AddInteraction(SitHereForEating.Singleton);
		if (GameUtils.IsInstalled(ProductVersion.EP5))
		{
			PartArea partArea = PartArea.Part_0;
			List<PetSurfaceData> list = new List<PetSurfaceData>();
			SlotPair[] foodSlotPairs = FoodSlotPairs;
			foreach (SlotPair slotPair in foodSlotPairs)
			{
				PetSurfaceData petSurfaceData = new PetSurfaceData(slotPair.ChairSlot, slotPair.FoodSlot, PetSurfaceData.JumpStyle.RadialRoute);
				petSurfaceData.Area = partArea++;
				list.Add(petSurfaceData);
			}
			AddComponent<PetSurfaceComponent>(new object[2]
			{
				list,
				PetSurfaceComponent.kAdultAndElderCats
			});
		}
		AddInteraction(Sim.FreakOutAtObject.Singleton);
		if (GameUtils.IsInstalled(ProductVersion.EP11))
		{
			AddInteraction(FutureFoodSynthesizer.OrderFoodFromWaiter.Singleton);
			AddInteraction(FutureFoodSynthesizer.OrderFavouriteFoodFromWaiter.Singleton);
		}
	}

	public override void OnLoad()
	{
		RemoveComponent<PetSurfaceComponent>();
		base.OnLoad();
	}

	public SurfaceTypes GetSoundMaterial(uint index)
	{
		return mSurfaceType;
	}

	public void SetSoundMaterial(uint index, SurfaceTypes soundMaterial)
	{
		if (index == 0)
		{
			mSurfaceType = soundMaterial;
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

	public Slot GetFoodSlotInFrontOfChair(IGameObject chair)
	{
		SlotPair[] foodSlotPairs = FoodSlotPairs;
		SlotPair[] array = foodSlotPairs;
		foreach (SlotPair slotPair in array)
		{
			IGameObject containedObject = GetContainedObject(slotPair.ChairSlot);
			if (containedObject != null && containedObject.ObjectId == chair.ObjectId)
			{
				return slotPair.FoodSlot;
			}
		}
		return Slot.None;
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

	public bool HasRelativeSittingAtSurface(Sim sim)
	{
		if (sim != null)
		{
			SimDescription simDescription = sim.SimDescription;
			List<Sim> list = EatingSurfaceImpl.SimsAtSurface(this);
			foreach (Sim item in list)
			{
				if (item.IsRelated(sim) || item.SimDescription.Partner == simDescription)
				{
					return true;
				}
			}
		}
		return false;
	}

	public bool HasFriendSittingAtSurface(Sim sim)
	{
		if (sim != null)
		{
			List<Sim> list = EatingSurfaceImpl.SimsAtSurface(this);
			foreach (Sim item in list)
			{
				Relationship relationship = Relationship.Get(sim, item, createIfNone: false);
				if (relationship != null && relationship.AreFriendsOrRomantic())
				{
					return true;
				}
			}
		}
		return false;
	}

	public bool HasNoOne()
	{
		return EatingSurfaceImpl.SimsAtSurface(this).Count == 0;
	}

	public override bool HandToolAllowPlacementInSlot(IGameObject objectToPlaceInSlot, Slot slot, AdditionalSlotPlacementCheckResults checks)
	{
		if (objectToPlaceInSlot is Cake || objectToPlaceInSlot is Computer || objectToPlaceInSlot is WeddingCake)
		{
			Slot[] centerContainmentSlots = CenterContainmentSlots;
			Slot[] array = centerContainmentSlots;
			foreach (Slot slot2 in array)
			{
				if (slot == slot2)
				{
					checks.IgnoreSlotPlacementFlags = true;
					return true;
				}
			}
			return false;
		}
		if (objectToPlaceInSlot is FishBowlBase)
		{
			Slot[] unusableFishBowlSlots = UnusableFishBowlSlots;
			Slot[] array2 = unusableFishBowlSlots;
			foreach (Slot slot3 in array2)
			{
				if (slot == slot3)
				{
					return false;
				}
			}
		}
		if (objectToPlaceInSlot is ServingContainer)
		{
			Slot[] centerContainmentSlots2 = CenterContainmentSlots;
			foreach (Slot slot4 in centerContainmentSlots2)
			{
				if (slot == slot4)
				{
					return false;
				}
			}
		}
		if (objectToPlaceInSlot is CatSurfaceJig)
		{
			checks.IgnoreSlotPlacementFlags = true;
			return true;
		}
		return base.HandToolAllowPlacementInSlot(objectToPlaceInSlot, slot, checks);
	}

	private static bool FindTableSurface(IGameObject candidateTable, ref float score)
	{
		if (!(candidateTable is TableDining { CenterContainmentSlots: var centerContainmentSlots } tableDining))
		{
			return false;
		}
		Slot[] array = centerContainmentSlots;
		foreach (Slot slotName in array)
		{
			if (!tableDining.IsSlotOccupied(slotName))
			{
				return true;
			}
		}
		return false;
	}

	public bool RouteToObjectForDusting(InteractionInstance ii)
	{
		return ii.InstanceActor.RouteToObjectRadius(this, 0.7f);
	}

	static TableDining()
	{
		SitDirection[] array = new SitDirection[7];
		sDirectionsAll = array;
		kEatingSurfaceTuning = new EatingSurfaceTuning();
		sCanUseTableTestDelegate = FindTableSurface;
	}
}
