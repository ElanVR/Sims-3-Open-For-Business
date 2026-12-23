using System;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.UI;
using Sims3.SimIFace;

namespace Sims3.Gameplay;

public class SharedFamilyInventory : GameObject, IHouseholdInventory
{
	public class DEBUG_AddToFamilyInventory : Interaction<Sim, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, IGameObject, DEBUG_AddToFamilyInventory>
		{
			protected override string GetInteractionName(Sim a, IGameObject target, InteractionObjectPair interaction)
			{
				return "DEBUG_AddToFamilyInventory";
			}

			protected override bool Test(Sim a, IGameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target.LotCurrent != null && target.LotCurrent.Household != null && target.LotCurrent.Household.SharedFamilyInventory.Inventory.Contains(target))
				{
					return false;
				}
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (Target.LotCurrent != null && Target.LotCurrent.Household != null && Target.LotCurrent.Household.SharedFamilyInventory.Inventory.TryToAdd(Target))
			{
				HudModel.OpenObjectInventoryForOwner(Target.LotCurrent.Household.SharedFamilyInventory.Inventory.Owner);
			}
			return true;
		}
	}

	public class DEBUG_RemoveFromFamilyInventory : Interaction<Sim, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, IGameObject, DEBUG_RemoveFromFamilyInventory>
		{
			protected override string GetInteractionName(Sim a, IGameObject target, InteractionObjectPair interaction)
			{
				return "DEBUG_RemoveFromFamilyInventory";
			}

			protected override bool Test(Sim a, IGameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target.LotCurrent != null && target.LotCurrent.Household != null && target.LotCurrent.Household.SharedFamilyInventory.Inventory.Contains(target))
				{
					return true;
				}
				return false;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (Target.LotCurrent != null && Target.LotCurrent.Household != null && Target.LotCurrent.Household.SharedFamilyInventory.Inventory.TryToRemove(Target))
			{
				HudModel.OpenObjectInventoryForOwner(Target.LotCurrent.Household.SharedFamilyInventory.Inventory.Owner);
			}
			return true;
		}
	}

	private Household mHousehold;

	public Household OwnerHousehold => mHousehold;

	private SharedFamilyInventory()
	{
	}

	private SharedFamilyInventory(Household household)
	{
		mHousehold = household;
	}

	public void SetOwnerHousehold(Household household)
	{
		mHousehold = household;
	}

	public override void OnStartup()
	{
		AddComponent<InventoryComponent>(new object[0]);
		Inventory.IgnoreInventoryValidation = true;
		Inventory inventory = Inventory;
		inventory.EventCallback = (InventoryEventCallback)Delegate.Combine(inventory.EventCallback, new InventoryEventCallback(InventoryEventCallback));
		InventoryComp.OnLoadFixup();
		Inventory.UnparentingStyle = UserToolUtils.UnparentingStyle.FamilyInventoryUnparenting;
	}

	public static SharedFamilyInventory Create(Household household)
	{
		SharedFamilyInventory sharedFamilyInventory = new SharedFamilyInventory(household);
		Simulator.AddObject(sharedFamilyInventory);
		Household.GetPersistGroup().AttachObject(sharedFamilyInventory);
		return sharedFamilyInventory;
	}

	public override void Dispose()
	{
		Household.GetPersistGroup()?.DetachObject(this);
		base.Dispose();
	}

	public override bool AddToLot()
	{
		return false;
	}

	public void InventoryEventCallback(uint stackNumber, InventoryEvent inventoryEvent, IGameObject obj)
	{
		Household activeHousehold = Household.ActiveHousehold;
		if ((inventoryEvent == InventoryEvent.kStackAddedTo || inventoryEvent == InventoryEvent.kStackCreated) && activeHousehold != null && activeHousehold.SharedFamilyInventory == this)
		{
			Tutorialette.TriggerLesson(Lessons.OpportunityFamilyInventory, null);
		}
	}

	public bool DEBUG_ToggleInventoryDisplay()
	{
		HudModel.OpenObjectInventoryForOwner(Inventory.Owner);
		return true;
	}

	void IHouseholdInventory.SetLotOwner(IGameObject obj)
	{
		if (OwnerHousehold != null && OwnerHousehold.LotHome != null)
		{
			obj.SetOwnerLot(OwnerHousehold.LotHome);
		}
	}
}
