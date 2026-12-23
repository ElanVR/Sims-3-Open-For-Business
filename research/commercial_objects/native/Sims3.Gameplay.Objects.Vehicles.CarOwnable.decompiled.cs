using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActiveCareer;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Situations;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.Vehicles;

public abstract class CarOwnable : Car, IOwnableVehicle, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent, GameObject.IDoNotDuplicateOnClone
{
	public sealed class SetOwner : ImmediateInteraction<Sim, IOwnableVehicle>
	{
		private sealed class Definition : ImmediateInteractionDefinition<Sim, IOwnableVehicle, SetOwner>
		{
			protected override bool Test(Sim a, IOwnableVehicle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target == a.GetPreferredVehicle())
				{
					return false;
				}
				if (target.GetOwnerLot() == a.LotHome && (target.Parent is ParkingSpace || target.ItemComp.InventoryParent != null))
				{
					return target.IsOwnershipMeaningful(a);
				}
				return false;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Actor.SetPreferredVehicle(Target);
			return true;
		}

		protected override bool RunFromInventory()
		{
			return Run();
		}
	}

	public abstract class OwnableVehicleInteraction : Interaction<Sim, IOwnableVehicle>
	{
		protected override bool TargetInventoryChangeIsValid(Inventory newInventory)
		{
			if (newInventory != null)
			{
				return newInventory == Actor.Inventory;
			}
			return true;
		}

		protected override bool RunFromInventory()
		{
			return Run();
		}
	}

	public class GoHome : OwnableVehicleInteraction
	{
		private sealed class Definition : InteractionDefinition<Sim, IOwnableVehicle, GoHome>
		{
			protected override string GetInteractionName(Sim actor, IOwnableVehicle target, InteractionObjectPair iop)
			{
				return Localization.LocalizeString((target is CarOwnable) ? "Gameplay/Objects/Vehicles/CarOwnable/GoHome:InteractionName" : "Gameplay/Objects/Vehicles/Bicycle/GoHome:InteractionName");
			}

			protected override bool Test(Sim a, IOwnableVehicle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (TestGoHome(a, target))
				{
					return a.CanUseVehicleRightNow(target, ref greyedOutTooltipCallback);
				}
				return false;
			}

			private static bool TestGoHome(Sim a, IOwnableVehicle target)
			{
				if (a.Inventory.Contains(target))
				{
					return a.LotCurrent != a.LotHome;
				}
				return target.LotCurrent != a.LotHome;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (Target is CarOwnable car)
			{
				Sim.MakeSimGoHomeInCarOrBoat(Actor, car, pushAsContinuation: true, GetPriority());
			}
			else
			{
				Sims3.Gameplay.Core.GoHome instance = Sims3.Gameplay.Core.GoHome.Singleton.CreateInstance(Actor.LotHome, Actor, GetPriority(), Autonomous, CancellableByPlayer) as Sims3.Gameplay.Core.GoHome;
				Actor.InteractionQueue.PushAsContinuation(instance, mustRun: false);
			}
			Actor.SetReservedVehicle(Target as Vehicle);
			return true;
		}
	}

	public sealed class GoShopping : OwnableVehicleInteraction
	{
		private sealed class Definition : InteractionDefinition<Sim, IOwnableVehicle, GoShopping>
		{
			protected override bool Test(Sim a, IOwnableVehicle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.LotCurrent == target.LotCurrent || a.Inventory.Contains(target))
				{
					return a.CanUseVehicleRightNow(target, ref greyedOutTooltipCallback);
				}
				return false;
			}

			protected override string GetInteractionName(Sim actor, IOwnableVehicle target, InteractionObjectPair iop)
			{
				return Localization.LocalizeString("Gameplay/Objects/Vehicles/CarOwnable/GoShopping:InteractionName");
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			ShoppingRabbitHole[] objects = Queries.GetObjects<ShoppingRabbitHole>();
			ShoppingRabbitHole shoppingRabbitHole = ChooseStore(objects);
			if (shoppingRabbitHole == null)
			{
				return false;
			}
			Actor.DisableHoverboardForNextRoute();
			Actor.InteractionQueue.PushAsContinuation(shoppingRabbitHole.GetShoppingInteraction().CreateInstance(shoppingRabbitHole, Actor, GetPriority(), Autonomous, CancellableByPlayer), mustRun: false);
			Actor.SetReservedVehicle(Target as Vehicle);
			return true;
		}
	}

	public sealed class VisitLot : OwnableVehicleInteraction
	{
		private sealed class Definition : InteractionDefinition<Sim, IOwnableVehicle, VisitLot>
		{
			protected override bool Test(Sim a, IOwnableVehicle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.LotCurrent != target.LotCurrent && !a.Inventory.Contains(target))
				{
					return false;
				}
				if (GetValidResidentialLots(a).Count == 0)
				{
					return false;
				}
				if (!a.CanUseVehicleRightNow(target, ref greyedOutTooltipCallback))
				{
					return false;
				}
				return true;
			}

			protected override string GetInteractionName(Sim actor, IOwnableVehicle target, InteractionObjectPair iop)
			{
				return Localization.LocalizeString("Gameplay/Objects/Vehicles/CarOwnable/VisitLot:InteractionName");
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Lot lot = ChooseLot(GetValidResidentialLots(Actor));
			if (lot != null)
			{
				Actor.DisableHoverboardForNextRoute();
				Actor.InteractionQueue.PushAsContinuation(Sims3.Gameplay.Core.VisitLot.Singleton.CreateInstance(lot, Actor, GetPriority(), Autonomous, CancellableByPlayer), mustRun: false);
				Actor.SetReservedVehicle(Target as Vehicle);
				return true;
			}
			return false;
		}
	}

	public sealed class VisitCommunityLot : OwnableVehicleInteraction
	{
		private sealed class Definition : InteractionDefinition<Sim, IOwnableVehicle, VisitCommunityLot>
		{
			protected override bool Test(Sim a, IOwnableVehicle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.LotCurrent != target.LotCurrent && !a.Inventory.Contains(target))
				{
					return false;
				}
				if (GetValidCommunityLots(a).Count == 0)
				{
					return false;
				}
				if (!a.CanUseVehicleRightNow(target, ref greyedOutTooltipCallback))
				{
					return false;
				}
				return true;
			}

			protected override string GetInteractionName(Sim actor, IOwnableVehicle target, InteractionObjectPair iop)
			{
				return Localization.LocalizeString("Gameplay/Objects/Vehicles/CarOwnable/VisitCommunityLot:InteractionName");
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Lot lot = ChooseLot(GetValidCommunityLots(Actor));
			if (lot != null)
			{
				InteractionDefinition interactionDefinition = (((!lot.IsBaseCampLotType && !lot.IsDormitoryLot) || lot != Actor.LotHome) ? Sims3.Gameplay.Core.VisitCommunityLot.Singleton : Sims3.Gameplay.Core.GoHome.Singleton);
				Actor.DisableHoverboardForNextRoute();
				Actor.InteractionQueue.PushAsContinuation(interactionDefinition.CreateInstance(lot, Actor, GetPriority(), Autonomous, CancellableByPlayer), mustRun: false);
				Actor.SetReservedVehicle(Target as Vehicle);
				return true;
			}
			return false;
		}
	}

	public sealed class VisitLotWith : OwnableVehicleInteraction, ISyncViaGroupId
	{
		private sealed class Definition : InteractionDefinition<Sim, IOwnableVehicle, VisitLotWith>
		{
			protected override bool Test(Sim a, IOwnableVehicle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.Household.Sims.Count < 2 && !a.IsInGroupingSituation())
				{
					return false;
				}
				if (target is Stroller)
				{
					if (a.IsInGroupingSituation())
					{
						return false;
					}
					if (target.GetValidFollowers(a, out var _).Count == 0)
					{
						return false;
					}
				}
				else
				{
					uint num = 0u;
					foreach (Sim sim in a.Household.Sims)
					{
						if (sim.LotCurrent == target.LotCurrent)
						{
							num++;
						}
					}
					if (num < 2 && !a.IsInGroupingSituation())
					{
						return false;
					}
				}
				if (a.LotCurrent != target.LotCurrent && !a.Inventory.Contains(target))
				{
					return false;
				}
				if (GetValidResidentialLots(a).Count == 0)
				{
					return false;
				}
				if (!a.CanUseVehicleRightNow(target, ref greyedOutTooltipCallback))
				{
					return false;
				}
				return true;
			}

			protected override string GetInteractionName(Sim actor, IOwnableVehicle target, InteractionObjectPair iop)
			{
				if (actor.IsInGroupingSituation())
				{
					return GroupingSituation.LocalizeString(actor.IsFemale, "VisitLotWith");
				}
				return Localization.LocalizeString("Gameplay/Objects/Vehicles/CarOwnable/VisitLotWith:InteractionName");
			}

			public override void PopulatePieMenuPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows)
			{
				Sim sim = parameters.Actor as Sim;
				if (sim.IsInGroupingSituation())
				{
					listObjs = null;
					headers = null;
					NumSelectableRows = 0;
				}
				else
				{
					IOwnableVehicle ownableVehicle = parameters.Target as IOwnableVehicle;
					PopulateSimPicker(ref parameters, out listObjs, out headers, ownableVehicle.GetValidFollowers(parameters.Actor, out NumSelectableRows), includeActor: false);
				}
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		private Lot mLotToVisit;

		private static readonly ulong kIconNameHash = ResourceUtils.HashString64("hud_interactions_goheregroup");

		public override Lot GetTargetLot()
		{
			return mLotToVisit ?? Target.LotCurrent;
		}

		public override Vector3 GetTargetPosition()
		{
			return GetTargetLot().Position;
		}

		protected override bool Run()
		{
			mLotToVisit = ChooseLot(GetValidResidentialLots(Actor));
			if (mLotToVisit != null)
			{
				Vehicle reservedVehicle = Target as Vehicle;
				Stroller stroller = Target as Stroller;
				DetachFromTarget();
				List<Sim> list = new List<Sim>();
				if (SelectedObjects != null)
				{
					foreach (IGameObject selectedObject in SelectedObjects)
					{
						if (selectedObject is Sim item)
						{
							list.Add(item);
						}
					}
				}
				Actor.SetReservedVehicle(reservedVehicle);
				Actor.DisableHoverboardForNextRoute();
				Route route = Actor.CreateRoute();
				if (stroller != null && list.Count == 1)
				{
					route.SetOption(Route.RouteOption.PlanUsingStroller, value: true);
					route.SetOption(Route.RouteOption.EnablePlanningAsCar, value: false);
					if (Actor.CarryingChildPosture != null)
					{
						Actor.CarryingChildPosture.PreferredStroller = stroller;
					}
				}
				mLotToVisit.PlanToLotEx(route);
				if (!route.PlanResult.Succeeded())
				{
					Actor.PlayRouteFailure(mLotToVisit.GetThoughtBalloonThumbnailKey());
					return false;
				}
				return Actor.DoRouteWithFollowers(route, list);
			}
			return false;
		}

		public override ThumbnailKey GetIconKey()
		{
			if (Target != null)
			{
				return Target.GetThumbnailKey();
			}
			if (mLotToVisit != null)
			{
				return mLotToVisit.GetThumbnailKey();
			}
			return new ThumbnailKey(new ResourceKey(kIconNameHash, 796721156u, 0u), ThumbnailSize.Medium);
		}
	}

	public sealed class VisitCommunityLotWith : OwnableVehicleInteraction, ISyncViaGroupId
	{
		private sealed class Definition : InteractionDefinition<Sim, IOwnableVehicle, VisitCommunityLotWith>
		{
			protected override bool Test(Sim a, IOwnableVehicle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.Household.Sims.Count < 2 && !a.IsInGroupingSituation())
				{
					return false;
				}
				Lot lot = null;
				if (target.InInventory)
				{
					Inventory inventory = Inventory.ParentInventory(target);
					if (inventory != null)
					{
						IGameObject owner = inventory.Owner;
						if (owner != null)
						{
							lot = owner.LotCurrent;
						}
					}
				}
				else
				{
					lot = target.LotCurrent;
				}
				if (lot == null)
				{
					return false;
				}
				if (target is Stroller)
				{
					if (a.IsInGroupingSituation())
					{
						return false;
					}
					if (target.GetValidFollowers(a, out var _).Count == 0)
					{
						return false;
					}
				}
				else
				{
					uint num = 0u;
					foreach (Sim sim in a.Household.Sims)
					{
						if (sim.LotCurrent == lot)
						{
							num++;
						}
					}
					if (num < 2 && !a.IsInGroupingSituation())
					{
						return false;
					}
				}
				if (a.LotCurrent != target.LotCurrent && !a.Inventory.Contains(target))
				{
					return false;
				}
				if (GetValidCommunityLots(a).Count == 0)
				{
					return false;
				}
				if (!a.CanUseVehicleRightNow(target, ref greyedOutTooltipCallback))
				{
					return false;
				}
				return true;
			}

			protected override string GetInteractionName(Sim actor, IOwnableVehicle target, InteractionObjectPair iop)
			{
				bool isDate = false;
				if (actor.IsInGroupOrDateSituation(out isDate))
				{
					return GroupingSituation.LocalizeString(actor.IsFemale, isDate ? "VisitCommunityLotWithVehicleDate" : "VisitCommunityLotWithVehicle");
				}
				return Localization.LocalizeString("Gameplay/Objects/Vehicles/CarOwnable/VisitCommunityLotWith:InteractionName");
			}

			public override void PopulatePieMenuPicker(ref InteractionInstanceParameters parameters, out List<ObjectPicker.TabInfo> listObjs, out List<ObjectPicker.HeaderInfo> headers, out int NumSelectableRows)
			{
				Sim sim = parameters.Actor as Sim;
				if (sim.IsInGroupingSituation())
				{
					listObjs = null;
					headers = null;
					NumSelectableRows = 0;
				}
				else
				{
					IOwnableVehicle ownableVehicle = parameters.Target as IOwnableVehicle;
					PopulateSimPicker(ref parameters, out listObjs, out headers, ownableVehicle.GetValidFollowers(parameters.Actor, out NumSelectableRows), includeActor: false);
				}
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		private Lot mLotToVisit;

		public override Lot GetTargetLot()
		{
			return mLotToVisit ?? Target.LotCurrent;
		}

		public override Vector3 GetTargetPosition()
		{
			return GetTargetLot().Position;
		}

		protected override bool Run()
		{
			mLotToVisit = ChooseLot(GetValidCommunityLots(Actor));
			if (mLotToVisit != null)
			{
				Vehicle reservedVehicle = Target as Vehicle;
				Stroller stroller = Target as Stroller;
				DetachFromTarget();
				List<Sim> followersFromSelectedObjects = Terrain.GoHereWith.GetFollowersFromSelectedObjects(Actor, SelectedObjects);
				Actor.SetReservedVehicle(reservedVehicle);
				Actor.DisableHoverboardForNextRoute();
				Route route = Actor.CreateRoute();
				if (stroller != null && followersFromSelectedObjects.Count == 1)
				{
					route.SetOption(Route.RouteOption.PlanUsingStroller, value: true);
					route.SetOption(Route.RouteOption.EnablePlanningAsCar, value: false);
					if (Actor.CarryingChildPosture != null)
					{
						Actor.CarryingChildPosture.PreferredStroller = stroller;
					}
				}
				mLotToVisit.PlanToLotEx(route);
				if (!route.PlanResult.Succeeded())
				{
					Actor.PlayRouteFailure(mLotToVisit.GetThoughtBalloonThumbnailKey());
					return false;
				}
				return Actor.DoRouteWithFollowers(route, followersFromSelectedObjects);
			}
			return false;
		}

		public override ThumbnailKey GetIconKey()
		{
			if (mLotToVisit != null)
			{
				return mLotToVisit.GetThumbnailKey();
			}
			return base.GetIconKey();
		}
	}

	public sealed class GoToWorkOrSchoolProxy : Interaction<Sim, IOwnableVehicle>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, IOwnableVehicle, GoToWorkOrSchoolProxy>
		{
			protected override bool Test(Sim a, IOwnableVehicle target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (a.LotCurrent != target.LotCurrent)
				{
					return false;
				}
				return a.CanUseVehicleRightNow(target, ref greyedOutTooltipCallback);
			}

			protected override void AddInteractions(InteractionObjectPair iop, Sim actor, IOwnableVehicle target, List<InteractionObjectPair> results)
			{
				if (!target.CanBeUsedBy(actor, bIgnoreCanDrive: false))
				{
					return;
				}
				if (actor.School != null)
				{
					GoToSchoolInRabbitHole.Definition interaction = new GoToSchoolInRabbitHole.Definition(target as Vehicle);
					results.Add(new InteractionObjectPair(interaction, actor.School.CareerLoc.Owner));
				}
				if (actor.Occupation != null && actor.Occupation.CareerLoc != null)
				{
					WorkInRabbitHole.Definition interaction2 = new WorkInRabbitHole.Definition(target as Vehicle);
					results.Add(new InteractionObjectPair(interaction2, actor.Occupation.CareerLoc.Owner));
					if (actor.Occupation is ProSports)
					{
						ProSports.PlayGame.Definition interaction3 = new ProSports.PlayGame.Definition(target as Vehicle);
						results.Add(new InteractionObjectPair(interaction3, actor.Occupation.CareerLoc.Owner));
					}
				}
				else
				{
					if (!(actor.Occupation is Sims3.Gameplay.ActiveCareer.ActiveCareer))
					{
						return;
					}
					Sims3.Gameplay.ActiveCareer.ActiveCareer activeCareer = actor.Occupation as Sims3.Gameplay.ActiveCareer.ActiveCareer;
					if (activeCareer.PlayerVisibleJobCount > 0)
					{
						Job currentOrRandomActiveJob = activeCareer.GetCurrentOrRandomActiveJob();
						if (currentOrRandomActiveJob != null)
						{
							results.Add(new InteractionObjectPair(GoToOccupationJobLocation.Singleton, currentOrRandomActiveJob.Lot));
						}
						return;
					}
					ActiveCareerLevelStaticData currentLevelStaticDataForActiveCareer = activeCareer.GetCurrentLevelStaticDataForActiveCareer();
					if (currentLevelStaticDataForActiveCareer != null && currentLevelStaticDataForActiveCareer.RequiredInOffice && activeCareer.IsAllowedToWork())
					{
						Lot lot = LotManager.GetLot(activeCareer.ActiveCareerLotID);
						if (lot != null)
						{
							results.Add(new InteractionObjectPair(Sims3.Gameplay.Core.VisitCommunityLot.Singleton, lot));
						}
					}
				}
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();
	}

	public static bool sCanShowCarTns;

	public Lot mPreviousLot;

	public Lot LotHome;

	public DateAndTime TimeOfPurchase;

	public bool GeneratedOwnableForNpc;

	public bool mPendingUse;

	private Sim[] mPreviousPassengers;

	private List<Sim> mPreviousCarriedPassengers;

	private Vector3 mGetInChirpSoundPosition;

	private ObjectSound mGetOutChirpSound;

	private static string kPickDestinationTitleLocKey = "Gameplay/Objects/Vehicles/CarOwnable:PickADestination";

	private static string kPickDestinationConfirmLocKey = "Gameplay/Objects/Vehicles/CarOwnable:ConfirmDestination";

	[Tunable]
	[TunableComment("minimum price for an expensive car.  used in snob enthusing about car checks")]
	public static float kExpensiveCarTestThreshold = 100000f;

	protected abstract string GetInChirpSoundName { get; }

	protected abstract string GetOutChirpSoundName { get; }

	protected abstract bool ShouldAddNewCarSmell { get; }

	public bool IsNewCar => SimClock.ElapsedTime(TimeUnit.Days, TimeOfPurchase) <= BuffNewCarSmell.DaysOfNewCarSmell;

	public bool PendingUse
	{
		get
		{
			return mPendingUse;
		}
		set
		{
			mPendingUse = value;
		}
	}

	public Lot PreviousLot()
	{
		return mPreviousLot;
	}

	public override void OnCreation()
	{
		base.OnCreation();
		if (World.HandToolGetObjectHeld() == ObjectId)
		{
			DoParkingSpaceCheck();
		}
		TimeOfPurchase = SimClock.CurrentTime();
	}

	public override void OnStartup()
	{
		AddComponent<ItemComponent>(new object[1] { ItemComponent.SimInventoryItem });
		AddFlags(FlagField.DoesNotStack);
		AddComponent<NameComponent>(new object[0]);
		ItemComp.CanAddToInventoryDelegate = CanAddToInventory;
		base.OnStartup();
		CreateSound();
		AddInteraction(SetOwner.Singleton);
		AddInteraction(GoHome.Singleton);
		AddInventoryInteraction(GoHome.Singleton);
		AddInteraction(GoShopping.Singleton);
		AddInventoryInteraction(GoShopping.Singleton);
		AddInteraction(VisitLot.Singleton);
		AddInventoryInteraction(VisitLot.Singleton);
		AddInteraction(VisitLotWith.Singleton);
		AddInventoryInteraction(VisitLotWith.Singleton);
		AddInteraction(VisitCommunityLot.Singleton);
		AddInventoryInteraction(VisitCommunityLot.Singleton);
		AddInteraction(VisitCommunityLotWith.Singleton);
		AddInventoryInteraction(VisitCommunityLotWith.Singleton);
		AddInteraction(GoToWorkOrSchoolProxy.Singleton);
		AddInventoryInteraction(GoToWorkOrSchoolProxy.Singleton);
		if (LotHome == null && mOwnerLot != null && mOwnerLot.IsResidentialLot && !mOwnerLot.IsWorldLot)
		{
			LotHome = mOwnerLot;
		}
	}

	public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		bool result = base.ImportContent(resKeyTable, objIdTable, reader);
		CreateSound();
		return result;
	}

	private void CreateSound()
	{
		if (mGetOutChirpSound == null && !Sims3.SimIFace.Objects.IsValid(ObjectId))
		{
			mGetOutChirpSound = new ObjectSound(ObjectId, GetOutChirpSoundName);
		}
	}

	public override void Dispose()
	{
		Lot ownerLot = GetOwnerLot();
		if (ownerLot != null)
		{
			Household household = ownerLot.Household;
			if (household != null)
			{
				foreach (Sim allActor in household.AllActors)
				{
					if (allActor.GetReservedVehicle() == this)
					{
						allActor.SetReservedVehicle(null);
						break;
					}
				}
			}
		}
		base.Dispose();
		if (mGetOutChirpSound != null)
		{
			mGetOutChirpSound.Stop();
			mGetOutChirpSound.Dispose();
			mGetOutChirpSound = null;
		}
	}

	protected override void DoReset(ResetInformation resetInformation)
	{
		if (!(Parent is ParkingSpace) && ItemComp != null && ItemComp.InventoryParent == null)
		{
			Park(LotHome, Driver);
		}
		base.DoReset(resetInformation);
	}

	public override string ToTooltipString()
	{
		Sim selectedActor = PlumbBob.SelectedActor;
		string empty = string.Empty;
		empty = ((selectedActor == null || selectedActor.GetPreferredVehicle() != this) ? base.ToTooltipString() : Localization.LocalizeString("Gameplay/Objects/Vehicles/CarOwnable:TooltipTextCarAndOwner", this, selectedActor));
		string name = NameComponent.Name;
		if (!string.IsNullOrEmpty(name))
		{
			empty = empty + " (" + name + ")";
		}
		return empty;
	}

	public override Tooltip CreateTooltip(Vector2 mousePosition, WindowBase mousedOverWindow, ref Vector2 tooltipPosition)
	{
		return new SimpleTextTooltip(ToTooltipString(), debug: false);
	}

	public override void OnHandToolPlacement()
	{
		base.OnHandToolPlacement();
		UpdateHeadlights();
		LotHome = LotCurrent;
		if (LotCurrent == null || LotCurrent.Household == null || !IsNewCar)
		{
			return;
		}
		foreach (Sim sim in LotCurrent.Household.Sims)
		{
			ActiveTopic.AddToSim(sim, "New Car");
		}
	}

	private void DoParkingSpaceCheck()
	{
		if (LotManager.ActiveLot != null && sCanShowCarTns)
		{
			if (Queries.CountObjects<ParkingSpace>(LotManager.ActiveLot) == 0)
			{
				string titleText = Localization.LocalizeString("Gameplay/Objects/Vehicles/CarOwnable:NoParkingSpacesTns");
				StyledNotification.Format format = new StyledNotification.Format(titleText, ObjectId, StyledNotification.NotificationStyle.kSystemMessage);
				StyledNotification.Show(format);
			}
			sCanShowCarTns = false;
		}
	}

	protected virtual bool SetReservedVehicle()
	{
		return true;
	}

	protected override void OnCarEntered(Sim s)
	{
		if (s == Driver && SetReservedVehicle())
		{
			s.SetReservedVehicle(this);
		}
		if (ShouldAddNewCarSmell && IsNewCar)
		{
			s.BuffManager.AddElementPaused(BuffNames.NewCarSmell, Origin.FromNewCar);
		}
		base.OnCarEntered(s);
	}

	protected override bool ShouldRelease()
	{
		if (Driver == null)
		{
			return mPassengers.Count == 0;
		}
		return false;
	}

	public override bool HandToolAllowUserPickup()
	{
		if (Parent is ParkingSpace || ItemComp.InventoryParent != null)
		{
			if (!mPendingUse)
			{
				return base.HandToolAllowUserPickup();
			}
		}
		else if (LotManager.sIsBuildBuyModeOn && !LotCurrent.IsWorldLot)
		{
			return base.HandToolAllowUserPickup();
		}
		return false;
	}

	public override bool PackForMovingOverride()
	{
		return true;
	}

	public override void SetOwnerLot(Lot lot)
	{
		if (LotHome != null)
		{
			LotHome = lot;
		}
		base.SetOwnerLot(lot);
	}

	public bool CanAddToInventory(Inventory inventory)
	{
		if (inventory.Owner is Sim sim)
		{
			return sim.SimDescription.TeenOrAbove;
		}
		return false;
	}

	public virtual bool CanBeUsedBy(Sim s, bool bIgnoreCanDrive)
	{
		if (OwnableCarCanBeUsedBy(s, bIgnoreCanDrive))
		{
			return GetOwnerLot() == s.LotHome;
		}
		return false;
	}

	public bool OwnableCarCanBeUsedBy(Sim s, bool bIgnoreCanDrive)
	{
		if (LiveDragHelperModel.Singleton.TopDraggedObject == this)
		{
			return false;
		}
		return ValidAgeToUse(s.SimDescription, bIgnoreCanDrive);
	}

	public override void OnReservingSimDisposed(Sim sim)
	{
		if (!sim.IsSelectable && sim.LotHome == null)
		{
			if (Simulator.CheckYieldingContext(shouldThrowException: false))
			{
				FadeOut(yield: false, destroyObject: true);
			}
			else
			{
				Destroy();
			}
		}
		else if (!TryParkCarInSpace(sim.LotHome, this))
		{
			if (sim.IsSelectable)
			{
				string titleText = Localization.LocalizeString("Gameplay/Objects/Vehicles/CarKeys:CarSoldDueToSimDeath", this, sim, Value);
				StyledNotification.Format format = new StyledNotification.Format(titleText, ObjectId, sim.ObjectId, StyledNotification.NotificationStyle.kSystemMessage);
				StyledNotification.Show(format);
			}
			SellBase();
		}
	}

	public void Park(Lot targetlot, Sim driver)
	{
		mPendingUse = false;
		TurnHeadlightsOff();
		IdleAudio(enable: false);
		if (targetlot != null && ((driver != null && !driver.IsNPC) || !GeneratedOwnableForNpc || targetlot.IsCommunityLot) && TryParkCarInSpace(targetlot, this))
		{
			return;
		}
		if (driver != null)
		{
			if (!driver.Inventory.Contains(this))
			{
				driver.Inventory.TryToAdd(this);
			}
		}
		else
		{
			if (targetlot == null || targetlot.Household == null)
			{
				return;
			}
			foreach (SimDescription simDescription in targetlot.Household.SimDescriptions)
			{
				Sim createdSim = simDescription.CreatedSim;
				if (createdSim != null && !createdSim.Inventory.Contains(this) && createdSim.Inventory.TryToAdd(this))
				{
					break;
				}
			}
		}
	}

	public List<Sim> GetSimsThatGoHomeWithActor(Sim sim)
	{
		Lot lotCurrent = sim.LotCurrent;
		List<Sim> list = new List<Sim>();
		if (mPreviousPassengers != null)
		{
			Sim[] array = mPreviousPassengers;
			foreach (Sim sim2 in array)
			{
				if (sim2.LotCurrent == lotCurrent)
				{
					list.Add(sim2);
				}
			}
		}
		if (mPreviousCarriedPassengers != null)
		{
			foreach (Sim mPreviousCarriedPassenger in mPreviousCarriedPassengers)
			{
				if (mPreviousCarriedPassenger.LotCurrent == lotCurrent)
				{
					list.Add(mPreviousCarriedPassenger);
				}
			}
		}
		return list;
	}

	public override void OnHandToolPickup(ePickupTypeHandTool pickupType)
	{
		if (pickupType == ePickupTypeHandTool.kPickupTypeCreated || pickupType == ePickupTypeHandTool.kPickupTypeCreatedDuplicate)
		{
			DoParkingSpaceCheck();
		}
	}

	public override bool HandToolAllowPlacement(ref string errorStr)
	{
		return Parent != null;
	}

	public override void PlaceAt(Vector3 carPos, Vector3 carFwd, Sim sim)
	{
		mPreviousLot = LotCurrent;
		mGetInChirpSoundPosition = carPos;
		StateMachineClient stateMachineClient = StateMachineClient.Acquire(sim, "carChirp");
		stateMachineClient.SetActor("x", sim);
		stateMachineClient.EnterState("x", "Enter");
		stateMachineClient.AddOneShotScriptEventHandler(1001u, PlayChirp);
		stateMachineClient.RequestState("x", "Exit");
		base.PlaceAt(carPos, carFwd, sim);
	}

	private void PlayChirp(StateMachineClient smc, IEvent evt)
	{
		Audio.StartSound(GetInChirpSoundName, mGetInChirpSoundPosition);
	}

	protected override void Release(bool fadeOut)
	{
		if (mGetOutChirpSound != null)
		{
			mGetOutChirpSound.Start();
		}
	}

	public override void OnRouteFinished(Route r, bool routeSuccess, bool atDestination)
	{
		base.OnRouteFinished(r, routeSuccess, atDestination);
		Sim driver = Driver;
		if (driver == null)
		{
			return;
		}
		mPreviousPassengers = Passengers;
		mPreviousCarriedPassengers = null;
		GetOut(Occupants);
		Lot lotToParkAt = GetLotToParkAt(driver, r, routeSuccess);
		if (lotToParkAt == driver.LotHome)
		{
			mPreviousPassengers = null;
			driver.SetReservedVehicle(null);
		}
		else
		{
			Sim[] array = mPreviousPassengers;
			foreach (Sim sim in array)
			{
				if (sim.GetObjectInRightHand() is Sim item)
				{
					Lazy.Add(ref mPreviousCarriedPassengers, item);
				}
			}
		}
		Park(lotToParkAt, driver);
		NotifySelectVehicleInteractionOnRouteFinished(r, routeSuccess, atDestination, driver);
	}

	public static Lot ChooseLot(ICollection<Lot> lots)
	{
		return ChooseLot(lots, kPickDestinationTitleLocKey, kPickDestinationConfirmLocKey);
	}

	public static Lot ChooseLot(ICollection<Lot> lots, string titleTextKey, string confirmTextKey)
	{
		List<IMapTagPickerInfo> list = new List<IMapTagPickerInfo>();
		foreach (Lot lot in lots)
		{
			MapTagPickerLotInfo item = ((!lot.IsPlayerHomeLot) ? new MapTagPickerLotInfo(lot, (!lot.IsResidentialLot) ? MapTagType.Venue : MapTagType.NeighborLot) : new MapTagPickerLotInfo(lot, MapTagType.HomeLot));
			list.Add(item);
		}
		IMapTagPickerInfo mapTagPickerInfo = ChooseMapTag(list, titleTextKey, confirmTextKey);
		if (mapTagPickerInfo != null)
		{
			return LotManager.GetLot(mapTagPickerInfo.LotId);
		}
		return null;
	}

	public static ShoppingRabbitHole ChooseStore(ShoppingRabbitHole[] stores)
	{
		List<IMapTagPickerInfo> list = new List<IMapTagPickerInfo>();
		foreach (ShoppingRabbitHole store in stores)
		{
			MapTagPickerStoreInfo item = new MapTagPickerStoreInfo(store);
			list.Add(item);
		}
		IMapTagPickerInfo mapTagPickerInfo = ChooseMapTag(list);
		ShoppingRabbitHole shoppingRabbitHole = null;
		if (mapTagPickerInfo != null)
		{
			shoppingRabbitHole = mapTagPickerInfo.ObjectGuid.ObjectFromId<ShoppingRabbitHole>();
			if (shoppingRabbitHole == null)
			{
				shoppingRabbitHole = mapTagPickerInfo.NonProxyObjectGuid.ObjectFromId<ShoppingRabbitHole>();
			}
		}
		return shoppingRabbitHole;
	}

	private static IMapTagPickerInfo ChooseMapTag(List<IMapTagPickerInfo> candidates)
	{
		return ChooseMapTag(candidates, kPickDestinationTitleLocKey, kPickDestinationConfirmLocKey);
	}

	private static IMapTagPickerInfo ChooseMapTag(List<IMapTagPickerInfo> candidates, string titleTextKey, string confirmTextKey)
	{
		string titleText = Localization.LocalizeString(titleTextKey);
		string confirmText = Localization.LocalizeString(confirmTextKey);
		if (IntroTutorial.IsRunning && !IntroTutorial.AreYouExitingTutorial())
		{
			return null;
		}
		if (!UIUtils.IsOkayToStartModalDialog())
		{
			return null;
		}
		return MapTagPickerDialog.Show(candidates, titleText, confirmText);
	}

	private static InteractionInstance CreateGoHereWithInteraction(Sim actor, List<object> group, Lot lot, InteractionPriority priority, bool autonomous, bool cancellableByPlayer)
	{
		Door door = null;
		Route r = null;
		List<Sim> list = new List<Sim>();
		if (!lot.RouteToFrontDoor(actor, Sim.MinDistanceFromDoorWhenVisiting, Sim.MaxDistanceFromDoorWhenVisiting, ref door, wantToBeOutside: true, ref r, doRoute: false))
		{
			return null;
		}
		foreach (object item in group)
		{
			list.Add(item as Sim);
		}
		LeaderGoHereWith leaderGoHereWith = LeaderGoHereWith.Singleton.CreateInstance(Terrain.Singleton, actor, priority, autonomous, cancellableByPlayer) as LeaderGoHereWith;
		leaderGoHereWith.SetOwner(actor);
		leaderGoHereWith.SetRouteToFollow(r);
		leaderGoHereWith.SetFollowers(list);
		return leaderGoHereWith;
	}

	private static ICollection<Lot> GetValidResidentialLots(Sim actor)
	{
		ICollection<Lot> collection = new List<Lot>();
		foreach (Lot allLot in LotManager.AllLots)
		{
			if (!allLot.IsResidentialLot || allLot.Household == null || actor.LotHome == allLot || actor.LotCurrent == allLot)
			{
				continue;
			}
			bool flag = false;
			bool flag2 = false;
			foreach (Sim sim in allLot.Household.Sims)
			{
				Relationship relationship = sim.GetRelationship(actor, bCreateIfNotPresent: false);
				if (relationship != null && relationship.AreFriends())
				{
					flag = true;
				}
				if (sim.IsAtHome)
				{
					flag2 = true;
				}
			}
			if (flag && flag2)
			{
				collection.Add(allLot);
			}
		}
		return collection;
	}

	public static ICollection<Lot> GetValidCommunityLots(Sim actor)
	{
		ICollection<Lot> collection = new List<Lot>();
		foreach (Lot allLot in LotManager.AllLots)
		{
			if (allLot.IsCommunityLot && actor.LotCurrent != allLot && allLot.GetMetaAutonomyVenueType() != MetaAutonomyVenueType.None && allLot.CommercialLotSubType != CommercialLotSubType.kEP1_HiddenTomb)
			{
				collection.Add(allLot);
			}
		}
		return collection;
	}

	public List<Sim> GetValidFollowers(IActor actor, out int numSelectableSims)
	{
		numSelectableSims = -1;
		return Terrain.GoHereWith.GetValidFollowers(actor);
	}
}
