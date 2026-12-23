using System;
using System.Collections.Generic;
using System.Diagnostics;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.Plumbing;
using Sims3.Metadata;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;

namespace Sims3.Gameplay.Objects.Counters;

[DebuggerDisplay("{DebugName}")]
public abstract class Cabinetry : GameObject, IModularBuyModeObject<Cabinetry>, IDeletedIfOutOfWorldOnLoad, IBuildBuyListener, IInteriorDesignerAwareObject, ICantBeDetonated, ICabinetryExtender, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent, IRenamePostLoad
{
	private const uint kSectionKey = 124036962u;

	public static readonly int SectionCount;

	public static readonly Slot kContainmentSlotCenterBase;

	public static readonly Slot kContainmentSlotCenterCorner;

	public static readonly Slot kContainmentSlotFoodPrepBase;

	public static readonly Slot kContainmentSlotFoodPrepCorner;

	public static readonly Slot kPlateCommon;

	public static readonly Slot kPlateCorner;

	public static readonly Slot kLaptopCommon;

	public static readonly Slot kLaptopCorner;

	public static readonly Slot kStoolCommon;

	public static readonly Slot kStoolCorner;

	public static readonly Slot kRoutingSlotBase;

	public static readonly Slot kRoutingSlotChildBase;

	public static readonly Slot kRoutingSlotCorner;

	public static readonly Slot kRoutingSlotChildCorner;

	public static readonly Slot kRoutingSlotSinkBase;

	public static readonly Slot kRoutingSlotFutureBar;

	public static readonly Slot kPlacementSlotNorth;

	public static readonly Slot kPlacementSlotSouth;

	public static readonly Slot kPlacementSlotEast;

	public static readonly Slot kPlacementSlotWest;

	public static readonly Slot kApplianceSlot;

	public static readonly Slot kCabinetSlot;

	public static readonly Slot kCounterSlot;

	public static readonly Slot kDecoBase0;

	public static readonly Slot kDecoBase1;

	public static readonly Slot kDecoBase2;

	public static readonly Slot kDecoCommon0;

	public static readonly Slot kDecoCorner0;

	public static readonly Slot kDecoCorner1;

	public static readonly Slot kDecoCorner2;

	public static readonly Slot kDecoCorner3;

	public static readonly Slot kSinkSlotBase;

	public static readonly Slot kFutureBarSlot;

	public string SuiteName = "";

	public string TypeName = "";

	public bool IsIsland;

	[Persistable(false)]
	public Slot[][] ContainmentSlotSuite;

	public Section Section;

	private BuyModeSuite<Cabinetry> mBuildBuySuite;

	[TunableComment("If true, cabinets and counters will copy nearby cabinty while the user drags it around.")]
	[Tunable]
	private static bool SlurpComplatesWhileMoving;

	[TunableComment("If true, cabinets and counters will copy nearby cabinty patterns on placement.")]
	[Tunable]
	private static bool SlurpComplatesOnPlacement;

	[Tunable]
	[TunableComment("If true, cabinets and counters will revert to their old pattern when pulled away from other cabinetry.")]
	private static bool RememberOldComplatesAfterDrop;

	private Vector3 mBuildBuyPosition;

	private Vector3 mBuildBuyForward;

	private bool mEverPickedUp;

	private Vector3 mNewForward = Vector3.Zero;

	private bool mbUpdatingNeighboursOnWorldAddRemove;

	public static GlobalFunctions.FindObjectValidityTest sCanUseCounterForPrepTestDelegate;

	public Slot[] ContainmentSlots => ContainmentSlotSuite[(int)Section];

	public Cabinetry LeftPartner
	{
		get
		{
			return BuyModeSuite.LeftPartner;
		}
		set
		{
			BuyModeSuite.LeftPartner = value;
		}
	}

	public Cabinetry RightPartner
	{
		get
		{
			return BuyModeSuite.RightPartner;
		}
		set
		{
			BuyModeSuite.RightPartner = value;
		}
	}

	public bool SectionDirty
	{
		get
		{
			return BuyModeSuite.SectionDirty;
		}
		set
		{
			BuyModeSuite.SectionDirty = value;
		}
	}

	public Section EffectiveSection => (Section)BuyModeSuite.GetEffectiveSection(this);

	public SortedList<string, Complate> OriginalPatterns => BuyModeSuite.OriginalPatterns;

	public SortedList<string, Complate> CurrentPatterns => BuyModeSuite.CurrentPatterns;

	public BuyModeSuite<Cabinetry> BuyModeSuite
	{
		get
		{
			if (mBuildBuySuite == null)
			{
				mBuildBuySuite = new BuyModeSuite<Cabinetry>(this, SectionCount);
			}
			return mBuildBuySuite;
		}
		set
		{
			mBuildBuySuite = value;
		}
	}

	public bool BuyModeIgnore
	{
		get
		{
			if (InInventory)
			{
				return false;
			}
			SeasonalLotMarker[] objects = LotCurrent.GetObjects<SeasonalLotMarker>();
			if (objects.Length > 0 && objects[0].IsSeasonItem(ObjectId))
			{
				return false;
			}
			if (InWorld && !(Position == Vector3.OutOfWorld))
			{
				return 0 != (GetHiddenFlags() & HiddenFlags.Model);
			}
			return true;
		}
	}

	protected string DebugName => ToString();

	public ICounterAppliance Appliance => GetContainedObject(MapSlot(kApplianceSlot)) as ICounterAppliance;

	public IGameObject ContainedApplianceAsGameObject => Appliance;

	public Sink Sink => GetContainedObject(MapSlot(kSinkSlotBase)) as Sink;

	public string IkSuffix
	{
		get
		{
			Section section = Section;
			if (section == Section.InsideCorner)
			{
				return "_corner";
			}
			return "";
		}
	}

	int IModularBuyModeObject<Cabinetry>.Section
	{
		get
		{
			return (int)Section;
		}
		set
		{
			Section = (Section)value;
		}
	}

	public void CacheModularPartners()
	{
		FindLeftAndRightPartners();
	}

	private void FindLeftAndRightPartners()
	{
		Cabinetry north = null;
		Cabinetry south = null;
		Cabinetry east = null;
		Cabinetry west = null;
		GetAdjacentCabinetry(this, ref north, ref south, ref east, ref west);
		switch (Section)
		{
		case Section.InsideCorner:
			LeftPartner = east;
			RightPartner = north;
			break;
		case Section.Base:
		case Section.TopOnly:
		case Section.WestCap:
		case Section.EastCap:
			LeftPartner = east;
			RightPartner = west;
			break;
		}
	}

	public void RefreshPartnersAndAdjacentPartners()
	{
		FindLeftAndRightPartners();
		if (LeftPartner != null)
		{
			LeftPartner.FindLeftAndRightPartners();
		}
		if (RightPartner != null)
		{
			RightPartner.FindLeftAndRightPartners();
		}
	}

	static Cabinetry()
	{
		SectionCount = 6;
		kContainmentSlotCenterBase = Slots.Hash("ContainmentSlotCenterBase");
		kContainmentSlotCenterCorner = Slots.Hash("ContainmentSlotCenterCorner");
		kContainmentSlotFoodPrepBase = Slots.Hash("ContainmentSlotFoodPrepBase");
		kContainmentSlotFoodPrepCorner = Slots.Hash("ContainmentSlotFoodPrepCorner");
		kPlateCommon = Slots.Hash("PlateCommon");
		kPlateCorner = Slots.Hash("PlateCorner");
		kLaptopCommon = Slots.Hash("LaptopCommon");
		kLaptopCorner = Slots.Hash("LaptopCorner");
		kStoolCommon = Slots.Hash("StoolCommon");
		kStoolCorner = Slots.Hash("StoolCorner");
		kRoutingSlotBase = Slots.Hash("RoutingSlotBase");
		kRoutingSlotChildBase = Slots.Hash("RoutingSlotChildBase");
		kRoutingSlotCorner = Slots.Hash("RoutingSlotCorner");
		kRoutingSlotChildCorner = Slots.Hash("RoutingSlotChildCorner");
		kRoutingSlotSinkBase = Slots.Hash("RoutingSlotSink");
		kRoutingSlotFutureBar = Slots.Hash("RoutingSlotFutureBar");
		kPlacementSlotNorth = Slots.Hash("PlacementSlotNorth");
		kPlacementSlotSouth = Slots.Hash("PlacementSlotSouth");
		kPlacementSlotEast = Slots.Hash("PlacementSlotEast");
		kPlacementSlotWest = Slots.Hash("PlacementSlotWest");
		kApplianceSlot = Slots.Hash("ApplianceSlot");
		kCabinetSlot = Slots.Hash("PlacementSlotCabinet");
		kCounterSlot = Slots.Hash("PlacementSlotCounter");
		kDecoBase0 = Slots.Hash("DecoBase0");
		kDecoBase1 = Slots.Hash("DecoBase1");
		kDecoBase2 = Slots.Hash("DecoBase2");
		kDecoCommon0 = Slots.Hash("DecoCommon0");
		kDecoCorner0 = Slots.Hash("DecoCorner0");
		kDecoCorner1 = Slots.Hash("DecoCorner1");
		kDecoCorner2 = Slots.Hash("DecoCorner2");
		kDecoCorner3 = Slots.Hash("DecoCorner3");
		kSinkSlotBase = Slots.Hash("ContainmentSlotSinkBase");
		kFutureBarSlot = Slots.Hash("ContainmentSlotFutureBar");
		SlurpComplatesWhileMoving = false;
		SlurpComplatesOnPlacement = true;
		RememberOldComplatesAfterDrop = false;
		sCanUseCounterForPrepTestDelegate = FindCounterForPrepUseTest;
		BuyModeSuite<Cabinetry>.StaticInit();
	}

	public Cabinetry()
	{
	}

	public override void OnCreation()
	{
		BuyModeSuite<Cabinetry>.OnCreation(this);
	}

	public override void OnLoad()
	{
		BuyModeSuite<Cabinetry>.OnLoad(this);
	}

	public override void OnStartup()
	{
	}

	public virtual void OnWorldLoad()
	{
	}

	public virtual void OnSaveLoad()
	{
	}

	public override bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
	{
		bool result = base.ExportContent(resKeyTable, objIdTable, writer);
		writer.WriteInt32(124036962u, (int)Section);
		return result;
	}

	public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		bool result = base.ImportContent(resKeyTable, objIdTable, reader);
		reader.ReadInt32(124036962u, out var value, 0);
		Section = (Section)value;
		return result;
	}

	public void BuyModeHide()
	{
	}

	public void BuyModeShow()
	{
		ClearSavedPosition();
	}

	private void ClearSavedPosition()
	{
		mBuildBuyPosition = Vector3.OutOfWorld;
		mBuildBuyForward = Vector3.Zero;
	}

	protected override string DefineToString()
	{
		return base.ToString();
	}

	public override ThumbnailKey GetThumbnailKey()
	{
		return new ThumbnailKey(ModularBuyModeObjectRegistry.GetBaseKey(this), ThumbnailSize.Medium);
	}

	public override bool CanBeRepossessed(bool doInUseCheck)
	{
		return false;
	}

	public Slot MapSlot(Slot slot)
	{
		if (Section == Section.Base)
		{
			return slot;
		}
		return MapSlot(slot, Section.Base, Section);
	}

	public Slot MapSlot(Slot slot, int from, int to)
	{
		return MapSlot(slot, (Section)from, (Section)to);
	}

	public virtual Slot MapSlot(Slot slot, Section from, Section to)
	{
		if (from == to)
		{
			return slot;
		}
		if (slot == kStoolCommon)
		{
			return kStoolCommon;
		}
		if (slot == kDecoCommon0)
		{
			return kDecoCommon0;
		}
		switch (from)
		{
		case Section.Base:
		case Section.TopOnly:
		case Section.WestCap:
		case Section.EastCap:
			switch (to)
			{
			case Section.InsideCorner:
				if (slot == kContainmentSlotCenterBase)
				{
					return kContainmentSlotCenterCorner;
				}
				if (slot == kContainmentSlotFoodPrepBase)
				{
					return kContainmentSlotFoodPrepCorner;
				}
				if (slot == kDecoBase0)
				{
					return kDecoCorner0;
				}
				if (slot == kDecoBase1)
				{
					return kDecoCorner1;
				}
				if (slot == kDecoBase2)
				{
					return kDecoCorner3;
				}
				if (slot == kRoutingSlotBase)
				{
					return kRoutingSlotCorner;
				}
				if (slot == kContainmentSlotCenterCorner || slot == kDecoCorner0 || slot == kDecoCorner1 || slot == kDecoCorner2 || slot == kDecoCorner3 || slot == kDecoCommon0)
				{
					return slot;
				}
				break;
			case Section.Base:
			case Section.TopOnly:
			case Section.WestCap:
			case Section.EastCap:
				return slot;
			}
			break;
		case Section.InsideCorner:
			switch (to)
			{
			case Section.Base:
			case Section.TopOnly:
			case Section.WestCap:
			case Section.EastCap:
				if (slot == kContainmentSlotCenterCorner)
				{
					return kContainmentSlotCenterBase;
				}
				if (slot == kContainmentSlotFoodPrepCorner)
				{
					return kContainmentSlotFoodPrepBase;
				}
				if (slot == kDecoCorner0)
				{
					return kDecoBase0;
				}
				if (slot == kDecoCorner1)
				{
					return kDecoBase1;
				}
				if (slot == kDecoCorner3)
				{
					return kDecoBase2;
				}
				if (slot == kRoutingSlotCorner)
				{
					return kRoutingSlotBase;
				}
				if (slot == kStoolCorner && GetContainedObject(kStoolCommon) == null)
				{
					return kStoolCommon;
				}
				break;
			}
			break;
		}
		return Slot.None;
	}

	public IEnumerable<SlotObjectPair> GetSlottedObjects()
	{
		List<SlotObjectPair> list = new List<SlotObjectPair>();
		Slot[] containmentSlots = GetContainmentSlots();
		foreach (Slot slot in containmentSlots)
		{
			IGameObject containedObject = GetContainedObject(slot);
			if (containedObject != null)
			{
				list.Add(new SlotObjectPair(slot, containedObject));
			}
		}
		return list;
	}

	public bool CanSwap(int newSection)
	{
		return CanSwap(this, (Section)newSection);
	}

	public static bool CanSwap(Cabinetry oldCounter, Cabinetry newCounter)
	{
		return CanSwap(oldCounter, newCounter.Section);
	}

	public static bool CanSwap(Cabinetry oldCounter, Section newSection)
	{
		if (newSection != Section.Base && oldCounter.Sink != null)
		{
			return false;
		}
		if (newSection != Section.TopOnly && oldCounter.Appliance != null)
		{
			return false;
		}
		if (oldCounter.PetSurfaceComponent != null && oldCounter.PetSurfaceComponent.BeingUsed)
		{
			return false;
		}
		if ((newSection == Section.InsideCorner || newSection == Section.OutsideCorner) && oldCounter.GetContainedObject(oldCounter.MapSlot(kContainmentSlotCenterBase)) is SnowConeMachineCounter)
		{
			return false;
		}
		Slot[] containmentSlots = oldCounter.ContainmentSlots;
		foreach (Slot slot in containmentSlots)
		{
			IGameObject containedObject = oldCounter.GetContainedObject(slot);
			if (containedObject != null && oldCounter.MapSlot(slot, oldCounter.Section, newSection) == Slot.None)
			{
				return false;
			}
		}
		return true;
	}

	private static bool Similar(Vector3 a, Vector3 b)
	{
		return (a - b).LengthSqr() < 0.01f;
	}

	private static Vector3 Rotate(Vector3 a, float angle)
	{
		return Quaternion.MakeFromEulerAngles(0f, angle, 0f).ToMatrix().TransformVector(a);
	}

	private static Vector3 RotateClockwise(Vector3 a)
	{
		return Quaternion.MakeFromEulerAngles(0f, (float)Math.PI / 2f, 0f).ToMatrix().TransformVector(a);
	}

	private bool ForwardVectorCompatible(Cabinetry otherCounter)
	{
		if (otherCounter == null)
		{
			return false;
		}
		if (Similar(otherCounter.ForwardVector, ForwardVector))
		{
			return true;
		}
		if (EffectiveSection == Section.InsideCorner && Similar(otherCounter.ForwardVector, RotateClockwise(ForwardVector)))
		{
			return true;
		}
		if (otherCounter.EffectiveSection == Section.InsideCorner && Similar(RotateClockwise(otherCounter.ForwardVector), ForwardVector))
		{
			return true;
		}
		return false;
	}

	private bool ForwardVectorCompatible(ICabinetryExtender otherObject)
	{
		if (otherObject == null)
		{
			return false;
		}
		if (Similar(otherObject.ForwardVector, ForwardVector))
		{
			return true;
		}
		if (Similar(otherObject.ForwardVector, RotateClockwise(ForwardVector)))
		{
			return true;
		}
		if (Similar(RotateClockwise(otherObject.ForwardVector), ForwardVector))
		{
			return true;
		}
		return false;
	}

	public override bool HandToolAllowUserPickup()
	{
		if (BuyModeIgnore)
		{
			return false;
		}
		if (LeftPartner != null && LeftPartner.InUse && (LeftPartner.Section == Section.InsideCorner || LeftPartner.Section == Section.OutsideCorner))
		{
			return false;
		}
		if (RightPartner != null && RightPartner.InUse && (RightPartner.Section == Section.InsideCorner || RightPartner.Section == Section.OutsideCorner))
		{
			return false;
		}
		return base.HandToolAllowUserPickup();
	}

	public override bool HandToolAllowPlacementInSlot(IGameObject objectToPlaceInSlot, Slot slot, AdditionalSlotPlacementCheckResults checks)
	{
		if (objectToPlaceInSlot is CatSurfaceJig)
		{
			checks.IgnoreSlotPlacementFlags = true;
			return true;
		}
		bool flag = true;
		if (BuyModeIgnore)
		{
			return false;
		}
		if (objectToPlaceInSlot is Sink && Section != Section.InsideCorner && Section != Section.OutsideCorner)
		{
			if (slot == MapSlot(kSinkSlotBase))
			{
				return Appliance == null;
			}
			return false;
		}
		if (objectToPlaceInSlot is ICounterAppliance)
		{
			if (slot == MapSlot(kApplianceSlot))
			{
				return Sink == null;
			}
			return false;
		}
		if (objectToPlaceInSlot is Cabinetry)
		{
			flag = false;
			if (slot == kPlacementSlotNorth || slot == kPlacementSlotEast || slot == kPlacementSlotWest)
			{
				if (this is Counter)
				{
					if (objectToPlaceInSlot is Counter)
					{
						checks.IgnoreSlotPlacementFlags = true;
						return true;
					}
					return false;
				}
				if (this is Cabinet)
				{
					if (objectToPlaceInSlot is Cabinet)
					{
						checks.IgnoreSlotPlacementFlags = true;
						return true;
					}
					return false;
				}
			}
			else
			{
				if (slot == kCabinetSlot)
				{
					if (objectToPlaceInSlot is Cabinet)
					{
						checks.IgnoreSlotPlacementFlags = true;
						return true;
					}
					return false;
				}
				if (slot == kCounterSlot)
				{
					if (objectToPlaceInSlot is Counter)
					{
						checks.IgnoreSlotPlacementFlags = true;
						return true;
					}
					return false;
				}
			}
		}
		else if (ObjectShouldUseCabinetryPlacementSlots(objectToPlaceInSlot))
		{
			flag = false;
			if (slot == kPlacementSlotEast || slot == kPlacementSlotWest)
			{
				checks.IgnoreSlotPlacementFlags = true;
				return true;
			}
		}
		else
		{
			if (slot == MapSlot(kContainmentSlotCenterBase) && objectToPlaceInSlot is ICounterSurfaceAppliance)
			{
				checks.IgnoreSlotPlacementFlags = true;
				return true;
			}
			if (objectToPlaceInSlot is Cake || objectToPlaceInSlot is WeddingCake)
			{
				flag = false;
				if (slot == MapSlot(kContainmentSlotCenterBase))
				{
					checks.IgnoreSlotPlacementFlags = true;
					return true;
				}
			}
			else
			{
				if (objectToPlaceInSlot is FoodTray)
				{
					return true;
				}
				if (objectToPlaceInSlot is PreparedFood)
				{
					IGameObject containedObject = GetContainedObject(MapSlot(kContainmentSlotFoodPrepBase));
					IGameObject containedObject2 = GetContainedObject(MapSlot(kContainmentSlotFoodPrepCorner));
					if ((containedObject != null && containedObject != objectToPlaceInSlot) || (containedObject2 != null && containedObject2 != objectToPlaceInSlot))
					{
						return false;
					}
				}
			}
		}
		if (flag)
		{
			Slot[] containmentSlots = ContainmentSlots;
			foreach (Slot slot2 in containmentSlots)
			{
				if (slot == slot2)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool ObjectShouldUseCabinetryPlacementSlots(IGameObject objectToPlaceInSlot)
	{
		return objectToPlaceInSlot is ICabinetryExtender;
	}

	public override bool HandToolAllowIntersection(IGameObject iObjectToIntersect, Matrix44 testMatrix, bool bThisObjectShifted)
	{
		return false;
	}

	public override void OnHandToolPickup(ePickupTypeHandTool pickupType)
	{
		pickupType = ((!mEverPickedUp) ? ePickupTypeHandTool.kPickupTypeCreated : ePickupTypeHandTool.kPickupTypeGrabbed);
		mEverPickedUp = true;
		if (pickupType == ePickupTypeHandTool.kPickupTypeGrabbed)
		{
			FindLeftAndRightPartners();
		}
		BuyModeSuite.OnHandToolPickup(this, pickupType);
	}

	public override void OnHandToolChildUnslotted(IGameObject objectRemovedFromSlot, Slot slot)
	{
		if (!BuyModeIgnore && slot == kApplianceSlot && GetSectionModelName(Section.Base) != null && objectRemovedFromSlot is ICounterAppliance)
		{
			BuyModeSuite.SwapObject(this, 0, ForwardVector);
		}
	}

	public void RepairSectionBasedOnContainedObjects()
	{
		List<GameObject> containedObjectList = GetContainedObjectList<GameObject>(GetContainmentSlots());
		if (containedObjectList.Count == GetContainedObjectList<GameObject>(ContainmentSlots).Count)
		{
			return;
		}
		for (int i = 0; i < SectionCount; i++)
		{
			if (ContainmentSlotSuite[i] != null && containedObjectList.Count == GetContainedObjectList<GameObject>(ContainmentSlotSuite[i]).Count)
			{
				Section = (Section)i;
				break;
			}
		}
	}

	public override void OnHandToolMovement()
	{
		if (mBuildBuyPosition != Position)
		{
			OnHandToolMovement(cascadeUpdates: true, ShouldForceUpdate());
		}
	}

	public override void OnHandToolRotated()
	{
		if (mBuildBuyForward != ForwardVector)
		{
			OnHandToolMovement(cascadeUpdates: true, ShouldForceUpdate());
			BuyModeSuite.OnHandToolRotated(this);
		}
	}

	public void OnHandToolMovement(bool cascadeUpdates, bool forceUpdate)
	{
		if (forceUpdate)
		{
			ClearSavedPosition();
		}
		if (cascadeUpdates)
		{
			if ((Position - mBuildBuyPosition).LengthSqr() < 0.04f && mBuildBuyForward == ForwardVector)
			{
				return;
			}
			string errorStr = null;
			if (!HandToolAllowPlacement(ref errorStr))
			{
				return;
			}
			mBuildBuyPosition = Position;
			mBuildBuyForward = ForwardVector;
			OnHandToolMovement(this);
			if (SlurpComplatesWhileMoving)
			{
				SlurpComplatesFromNeighbors(bUndoable: false);
			}
		}
		else
		{
			CleanSection(this);
		}
		if (SectionDirty)
		{
			CleanSection(this);
		}
	}

	private static void OnHandToolMovement(Cabinetry newCounter)
	{
		Cabinetry leftPartner = newCounter.LeftPartner;
		Cabinetry rightPartner = newCounter.RightPartner;
		newCounter.LeftPartner = null;
		newCounter.RightPartner = null;
		Cabinetry north = null;
		Cabinetry south = null;
		Cabinetry east = null;
		Cabinetry west = null;
		ICabinetryExtender north2 = null;
		ICabinetryExtender south2 = null;
		ICabinetryExtender east2 = null;
		ICabinetryExtender west2 = null;
		GetAdjacentCabinetry(newCounter, ref north, ref south, ref east, ref west);
		GetAdjacentCounterExtenders(newCounter, ref north2, ref south2, ref east2, ref west2);
		if (east != null)
		{
			east.SectionDirty = true;
		}
		if (west != null)
		{
			west.SectionDirty = true;
		}
		Section newCenterSection = newCounter.GetBaseSection();
		Vector3 newCenterForward = Vector3.Empty;
		bool flag = false || AttemptStraightRun(east, newCounter, west, ref newCenterSection, ref newCenterForward) || AttemptStraightRun(north, newCounter, south, ref newCenterSection, ref newCenterForward) || AttemptInsideCorner(east, newCounter, north, ref newCenterSection, ref newCenterForward) || AttemptInsideCorner(north, newCounter, west, ref newCenterSection, ref newCenterForward) || AttemptStraightRun(east2, newCounter, west2, ref newCenterSection, ref newCenterForward) || AttemptStraightRun(north2, newCounter, south2, ref newCenterSection, ref newCenterForward) || AttemptInsideCorner(east2, newCounter, north2, ref newCenterSection, ref newCenterForward) || AttemptInsideCorner(north2, newCounter, west2, ref newCenterSection, ref newCenterForward);
		if (flag && newCenterForward != newCounter.ForwardVector)
		{
			newCounter.mNewForward = newCenterForward;
		}
		else
		{
			newCenterForward = newCounter.ForwardVector;
		}
		if (!flag)
		{
			newCounter.FindLeftAndRightPartners();
		}
		newCenterSection = newCounter.AttemptEastOrWestCap(newCenterSection);
		if (newCounter.Section != newCenterSection)
		{
			SwapObject(newCounter, newCenterSection, newCenterForward);
		}
		if (leftPartner != null && leftPartner != newCounter.LeftPartner)
		{
			leftPartner.RightPartner = null;
			if (!leftPartner.BuyModeIgnore)
			{
				leftPartner.SectionDirty = true;
				CleanSection(leftPartner);
			}
		}
		if (rightPartner != null && rightPartner != newCounter.RightPartner)
		{
			rightPartner.LeftPartner = null;
			if (!rightPartner.BuyModeIgnore)
			{
				rightPartner.SectionDirty = true;
				CleanSection(rightPartner);
			}
		}
		CleanSection(east);
		CleanSection(west);
		CleanSection(newCounter.LeftPartner);
		CleanSection(newCounter.RightPartner);
	}

	public override void HandToolLetScriptRotateObject()
	{
		if (mNewForward != Vector3.Zero)
		{
			SetForward(mNewForward);
			mNewForward = Vector3.Zero;
		}
	}

	private List<Cabinetry> GetNearbyCabinetry()
	{
		return GetNearbyCabinetry(2f);
	}

	private List<Cabinetry> GetNearbyCabinetry(float radius)
	{
		radius *= radius;
		Cabinetry[] objects = LotCurrent.GetObjects<Cabinetry>();
		List<Cabinetry> list = new List<Cabinetry>(objects.Length);
		Cabinetry[] array = objects;
		foreach (Cabinetry cabinetry in array)
		{
			if (!cabinetry.BuyModeIgnore && SeasonalLotMarker.SameSeason(cabinetry, this) && (cabinetry.Position - Position).LengthSqr() < radius)
			{
				list.Add(cabinetry);
			}
		}
		return list;
	}

	private Section GetBaseSection()
	{
		if (Appliance != null)
		{
			return Section.TopOnly;
		}
		return Section.Base;
	}

	private void DirtyPartners()
	{
		if (LeftPartner != null)
		{
			LeftPartner.SectionDirty = true;
		}
		if (RightPartner != null)
		{
			RightPartner.SectionDirty = true;
		}
	}

	private static void LinkAndDirty(Cabinetry left, Cabinetry center, Cabinetry right)
	{
		if (left != null)
		{
			left.SectionDirty = true;
			left.RightPartner = center;
		}
		if (right != null)
		{
			right.SectionDirty = true;
			right.LeftPartner = center;
		}
		center.LeftPartner = left;
		center.RightPartner = right;
	}

	private static bool AttemptStraightRun(Cabinetry left, Cabinetry center, Cabinetry right, ref Section newCenterSection, ref Vector3 newCenterForward)
	{
		if (left == null)
		{
			if (right != null && (right.LeftPartner == null || right.LeftPartner == center) && right.EffectiveSection != Section.InsideCorner && right.EffectiveSection != Section.OutsideCorner && right.ForwardVectorCompatible(center))
			{
				LinkAndDirty(left, center, right);
			}
			return false;
		}
		if (right == null)
		{
			if ((left.RightPartner == null || left.RightPartner == center) && left.EffectiveSection != Section.InsideCorner && left.EffectiveSection != Section.OutsideCorner && left.ForwardVectorCompatible(center))
			{
				LinkAndDirty(left, center, right);
			}
			return false;
		}
		if (left.ForwardVectorCompatible(center) && right.ForwardVectorCompatible(center))
		{
			if (left.EffectiveSection == Section.InsideCorner)
			{
				newCenterForward = right.ForwardVector;
			}
			else
			{
				newCenterForward = left.ForwardVector;
			}
			newCenterSection = center.GetBaseSection();
			LinkAndDirty(left, center, right);
			return true;
		}
		return false;
	}

	private static bool AttemptInsideCorner(Cabinetry left, Cabinetry center, Cabinetry right, ref Section newCenterSection, ref Vector3 newCenterForward)
	{
		if (left == null || right == null)
		{
			return false;
		}
		if (center.Appliance != null)
		{
			return false;
		}
		if (center.GetContainedObject(center.MapSlot(kContainmentSlotCenterBase)) is SnowConeMachineCounter)
		{
			return false;
		}
		if (left.Section == Section.InsideCorner || right.Section == Section.InsideCorner)
		{
			return false;
		}
		if (Similar(RotateClockwise(left.ForwardVector), right.ForwardVector) && Similar(center.Position + left.ForwardVector, right.Position))
		{
			newCenterForward = left.ForwardVector;
			newCenterSection = Section.InsideCorner;
			LinkAndDirty(left, center, right);
			return true;
		}
		return false;
	}

	private static bool AttemptStraightRun(ICabinetryExtender left, Cabinetry center, ICabinetryExtender right, ref Section newCenterSection, ref Vector3 newCenterForward)
	{
		if (left == null || right == null)
		{
			return false;
		}
		if (left is Cabinetry && right is Cabinetry)
		{
			return false;
		}
		if (center.ForwardVectorCompatible(left) && center.ForwardVectorCompatible(right) && !left.Position.IsSimilarTo(right.Position))
		{
			Vector3 vector = right.Position - left.Position;
			float x = vector * left.ForwardVector;
			if (MathUtils.IsSimilar(x, 0f))
			{
				newCenterForward = left.ForwardVector;
			}
			else
			{
				float x2 = vector * right.ForwardVector;
				if (MathUtils.IsSimilar(x2, 0f))
				{
					newCenterForward = right.ForwardVector;
				}
				else
				{
					vector.Normalize();
					newCenterForward = RotateClockwise(vector);
				}
			}
			newCenterSection = center.GetBaseSection();
			return true;
		}
		return false;
	}

	private static bool AttemptInsideCorner(ICabinetryExtender left, Cabinetry center, ICabinetryExtender right, ref Section newCenterSection, ref Vector3 newCenterForward)
	{
		if (left == null || right == null)
		{
			return false;
		}
		if (left is Cabinetry && right is Cabinetry)
		{
			return false;
		}
		if (center.Appliance != null)
		{
			return false;
		}
		if (Similar(RotateClockwise(left.ForwardVector), right.ForwardVector) && Similar(center.Position + left.ForwardVector, right.Position))
		{
			newCenterForward = left.ForwardVector;
			newCenterSection = Section.InsideCorner;
			return true;
		}
		return false;
	}

	internal void CleanSection()
	{
		SectionDirty = true;
		if (!BuyModeIgnore)
		{
			CleanSection(this);
		}
	}

	private static void CleanSection(Cabinetry existingCounter)
	{
		if (existingCounter == null || !existingCounter.SectionDirty || existingCounter.BuyModeIgnore)
		{
			return;
		}
		Cabinetry north = null;
		Cabinetry south = null;
		Cabinetry east = null;
		Cabinetry west = null;
		ICabinetryExtender north2 = null;
		ICabinetryExtender south2 = null;
		ICabinetryExtender east2 = null;
		ICabinetryExtender west2 = null;
		GetAdjacentCabinetry(existingCounter, ref north, ref south, ref east, ref west);
		GetAdjacentCounterExtenders(existingCounter, ref north2, ref south2, ref east2, ref west2);
		Section newCenterSection = existingCounter.GetBaseSection();
		Vector3 newCenterForward = Vector3.Empty;
		bool flag = false;
		flag = ((existingCounter.Section != Section.InsideCorner) ? (flag || AttemptStraightRun(east, existingCounter, west, ref newCenterSection, ref newCenterForward) || AttemptStraightRun(north, existingCounter, south, ref newCenterSection, ref newCenterForward) || AttemptInsideCorner(east, existingCounter, north, ref newCenterSection, ref newCenterForward) || AttemptInsideCorner(north, existingCounter, west, ref newCenterSection, ref newCenterForward) || AttemptStraightRun(east2, existingCounter, west2, ref newCenterSection, ref newCenterForward) || AttemptStraightRun(north2, existingCounter, south2, ref newCenterSection, ref newCenterForward) || AttemptInsideCorner(east2, existingCounter, north2, ref newCenterSection, ref newCenterForward) || AttemptInsideCorner(north2, existingCounter, west2, ref newCenterSection, ref newCenterForward)) : (flag || AttemptInsideCorner(east, existingCounter, north, ref newCenterSection, ref newCenterForward) || AttemptInsideCorner(north, existingCounter, west, ref newCenterSection, ref newCenterForward) || AttemptStraightRun(east, existingCounter, west, ref newCenterSection, ref newCenterForward) || AttemptStraightRun(west, existingCounter, east, ref newCenterSection, ref newCenterForward) || AttemptStraightRun(north, existingCounter, south, ref newCenterSection, ref newCenterForward) || AttemptStraightRun(south, existingCounter, north, ref newCenterSection, ref newCenterForward) || AttemptInsideCorner(east2, existingCounter, north2, ref newCenterSection, ref newCenterForward) || AttemptInsideCorner(north2, existingCounter, west2, ref newCenterSection, ref newCenterForward) || AttemptStraightRun(east2, existingCounter, west2, ref newCenterSection, ref newCenterForward) || AttemptStraightRun(west2, existingCounter, east2, ref newCenterSection, ref newCenterForward) || AttemptStraightRun(north2, existingCounter, south2, ref newCenterSection, ref newCenterForward) || AttemptStraightRun(south2, existingCounter, north2, ref newCenterSection, ref newCenterForward)));
		if (!flag)
		{
			existingCounter.FindLeftAndRightPartners();
		}
		newCenterSection = existingCounter.AttemptEastOrWestCap(newCenterSection);
		if (flag)
		{
			newCenterForward = SwapObject(existingCounter, newCenterSection, newCenterForward);
		}
		else
		{
			if ((existingCounter.LeftPartner == null || existingCounter.RightPartner == null) && existingCounter.Section == Section.InsideCorner)
			{
				if (existingCounter.LeftPartner != null)
				{
					newCenterForward = existingCounter.LeftPartner.ForwardVector;
				}
				else if (existingCounter.RightPartner != null)
				{
					newCenterForward = existingCounter.RightPartner.ForwardVector;
				}
			}
			if (newCenterForward == Vector3.Zero)
			{
				newCenterForward = existingCounter.ForwardVector;
			}
			existingCounter.BuyModeSuite.SwapObject(existingCounter, (int)newCenterSection, newCenterForward);
		}
		existingCounter.SectionDirty = false;
	}

	private static Vector3 SwapObject(Cabinetry existingCounter, Section newSection, Vector3 newForward)
	{
		if (existingCounter.IsOnHandTool)
		{
			existingCounter.mNewForward = newForward;
			existingCounter.BuyModeSuite.SwapObject(existingCounter, (int)newSection);
		}
		else
		{
			existingCounter.BuyModeSuite.SwapObject(existingCounter, (int)newSection, newForward);
		}
		return newForward;
	}

	public virtual Section AttemptEastOrWestCap(Section newSection)
	{
		return newSection;
	}

	public virtual bool UseExtender(ICabinetryExtender extender)
	{
		return true;
	}

	private static bool IsObjectAdjacent(Cabinetry counter, IGameObject otherObject)
	{
		Vector3 slotPosition = counter.GetSlotPosition(kPlacementSlotNorth);
		Vector3 slotPosition2 = counter.GetSlotPosition(kPlacementSlotEast);
		Vector3 slotPosition3 = counter.GetSlotPosition(kPlacementSlotSouth);
		Vector3 slotPosition4 = counter.GetSlotPosition(kPlacementSlotWest);
		Vector3 position = otherObject.Position;
		if ((slotPosition - position).LengthSqr() < 0.01f)
		{
			return true;
		}
		if ((slotPosition2 - position).LengthSqr() < 0.01f)
		{
			return true;
		}
		if ((slotPosition3 - position).LengthSqr() < 0.01f)
		{
			return true;
		}
		if ((slotPosition4 - position).LengthSqr() < 0.01f)
		{
			return true;
		}
		return false;
	}

	public static void GetAdjacentCabinetry(Cabinetry counter, ref Cabinetry north, ref Cabinetry south, ref Cabinetry east, ref Cabinetry west)
	{
		Vector3 slotPosition = counter.GetSlotPosition(kPlacementSlotNorth);
		Vector3 slotPosition2 = counter.GetSlotPosition(kPlacementSlotEast);
		Vector3 slotPosition3 = counter.GetSlotPosition(kPlacementSlotSouth);
		Vector3 slotPosition4 = counter.GetSlotPosition(kPlacementSlotWest);
		ResourceKey baseKey = ModularBuyModeObjectRegistry.GetBaseKey(counter);
		foreach (Cabinetry item in counter.GetNearbyCabinetry())
		{
			if (item != counter && !(ModularBuyModeObjectRegistry.GetBaseKey(item) != baseKey) && item.RoomId == counter.RoomId)
			{
				if ((slotPosition - item.Position).LengthSqr() < 0.01f)
				{
					north = item;
				}
				else if ((slotPosition2 - item.Position).LengthSqr() < 0.01f)
				{
					east = item;
				}
				else if ((slotPosition3 - item.Position).LengthSqr() < 0.01f)
				{
					south = item;
				}
				else if ((slotPosition4 - item.Position).LengthSqr() < 0.01f)
				{
					west = item;
				}
			}
		}
	}

	private static void GetAdjacentCounterExtenders(Cabinetry counter, ref ICabinetryExtender north, ref ICabinetryExtender south, ref ICabinetryExtender east, ref ICabinetryExtender west)
	{
		Vector3 slotPosition = counter.GetSlotPosition(kPlacementSlotNorth);
		Vector3 slotPosition2 = counter.GetSlotPosition(kPlacementSlotEast);
		Vector3 slotPosition3 = counter.GetSlotPosition(kPlacementSlotSouth);
		Vector3 slotPosition4 = counter.GetSlotPosition(kPlacementSlotWest);
		counter.GetType();
		ICabinetryExtender[] objects = Queries.GetObjects<ICabinetryExtender>(counter.Position, 3f);
		foreach (ICabinetryExtender cabinetryExtender in objects)
		{
			if (counter.UseExtender(cabinetryExtender))
			{
				if ((slotPosition - cabinetryExtender.Position).LengthSqr() < 0.01f)
				{
					north = cabinetryExtender;
				}
				else if ((slotPosition2 - cabinetryExtender.Position).LengthSqr() < 0.01f)
				{
					east = cabinetryExtender;
				}
				else if ((slotPosition3 - cabinetryExtender.Position).LengthSqr() < 0.01f)
				{
					south = cabinetryExtender;
				}
				else if ((slotPosition4 - cabinetryExtender.Position).LengthSqr() < 0.01f)
				{
					west = cabinetryExtender;
				}
			}
		}
	}

	public void OnCounterApplianceHandToolMovement(ICounterAppliance appliance)
	{
		if (appliance.Parent == this)
		{
			return;
		}
		bool flag = true;
		if (appliance.Parent is Counter { BuyModeIgnore: not false } counter)
		{
			Counter counter2 = counter.BuyModeSuite.GetUnitInWorld() as Counter;
			appliance.ParentToSlot(counter2, kApplianceSlot);
			if (counter2 == this)
			{
				flag = false;
			}
		}
		if (flag)
		{
			appliance.Counter = appliance.Parent as Counter;
			if (!BuyModeIgnore)
			{
				BuyModeSuite.SwapObject(this, (int)GetBaseSection(), ForwardVector);
			}
		}
	}

	public override void OnHandToolMovementInSlot(IGameObject objectPlacedInSlot, Slot slot)
	{
		if (!BuyModeIgnore && slot == kApplianceSlot && GetSectionModelName(Section.TopOnly) != null && objectPlacedInSlot is ICounterAppliance counterAppliance)
		{
			if (counterAppliance.Counter != null && !BuyModeSuite.Contains(counterAppliance.Counter))
			{
				counterAppliance.Counter.OnCounterApplianceHandToolMovement(counterAppliance);
			}
			counterAppliance.Counter = this as Counter;
			BuyModeSuite.SwapObject(this, 1, ForwardVector);
		}
	}

	public override void OnHandToolPlacementOnTerrain()
	{
		BuyModeSuite.OnHandToolPlacement(this);
		if (SlurpComplatesOnPlacement)
		{
			SlurpComplatesFromNeighbors(!ShouldForceUpdate());
		}
		if (!RememberOldComplatesAfterDrop)
		{
			BuyModeSuite.ClearSavedComplates();
		}
		EnableFootprint();
	}

	private bool ShouldForceUpdate()
	{
		return !IsOnHandTool;
	}

	public override void OnHandToolDeleted()
	{
		BuyModeSuite.OnHandToolDeleted(this);
	}

	public override void OnHandToolHidden()
	{
		BuyModeSuite.OnHandToolHidden(this);
		ClearSavedPosition();
	}

	public override bool StacksWith(IGameObject other)
	{
		return ModularBuyModeObjectRegistry.GetBaseKey(this) == ModularBuyModeObjectRegistry.GetBaseKey(other);
	}

	private void ForceUpdateAllNeighbours()
	{
		if (!BuyModeIgnore && GameStates.IsBuildBuyLikeState)
		{
			mbUpdatingNeighboursOnWorldAddRemove = true;
			OnHandToolMovement(cascadeUpdates: true, forceUpdate: true);
			mbUpdatingNeighboursOnWorldAddRemove = false;
		}
	}

	public override void AddToWorld()
	{
		if (!mbUpdatingNeighboursOnWorldAddRemove)
		{
			base.AddToWorld();
			if (!InInventory)
			{
				ForceUpdateAllNeighbours();
			}
		}
	}

	public override void RemoveFromWorld()
	{
		if (!mbUpdatingNeighboursOnWorldAddRemove)
		{
			ForceUpdateAllNeighbours();
			base.RemoveFromWorld();
		}
	}

	public abstract void SlurpComplatesFromNeighbors(bool bUndoable);

	public virtual string GetSuiteInstanceName()
	{
		if (IsIsland)
		{
			return TypeName + "Island" + SuiteName + "Suite";
		}
		return TypeName + SuiteName + "Suite";
	}

	public string GetSectionModelName()
	{
		return GetSectionModelName(Section);
	}

	public string GetSectionModelName(int section)
	{
		return GetSectionModelName((Section)section);
	}

	public virtual string GetSectionModelName(Section section)
	{
		if (!IsIsland)
		{
			switch (section)
			{
			case Section.Base:
			case Section.WestCap:
			case Section.EastCap:
				return TypeName + "Base" + SuiteName;
			case Section.InsideCorner:
				return TypeName + "Corner" + SuiteName;
			case Section.OutsideCorner:
				return null;
			case Section.TopOnly:
				return TypeName + "Top" + SuiteName;
			}
		}
		else
		{
			switch (section)
			{
			case Section.Base:
				return TypeName + "IslandBase" + SuiteName;
			case Section.EastCap:
				return TypeName + "IslandEndE" + SuiteName;
			case Section.WestCap:
				return TypeName + "IslandEndW" + SuiteName;
			case Section.InsideCorner:
				return TypeName + "IslandCorner" + SuiteName;
			case Section.OutsideCorner:
				return null;
			case Section.TopOnly:
				return null;
			}
		}
		return null;
	}

	public string GetCustomFootprintName()
	{
		return GetPlacementFootprintName(Section);
	}

	public virtual string GetPlacementFootprintName(Section section)
	{
		switch (section)
		{
		case Section.Base:
		case Section.TopOnly:
		case Section.WestCap:
		case Section.EastCap:
			return "counterBase_ftp_placementShape";
		case Section.InsideCorner:
			return "counterCorner_ftp_placementShape";
		case Section.OutsideCorner:
			return null;
		default:
			return null;
		}
	}

	private static bool FindCounterForPrepUseTest(IGameObject candidateCounter, ref float score)
	{
		Counter counter = candidateCounter as Counter;
		bool flag = IsCounterFree(counter);
		if (flag)
		{
			if (counter.Section == Section.InsideCorner)
			{
				score *= 0.5f;
			}
			Lot lotCurrent = counter.LotCurrent;
			if (lotCurrent != null)
			{
				if (lotCurrent.GetObjectsInRoom<Fridge>(counter.RoomId).Count == 0 && lotCurrent.GetObjectsInRoom<Stove>(counter.RoomId).Count == 0)
				{
					score *= 0.25f;
				}
				if (lotCurrent.GetObjectsInRoom<Toilet>(counter.RoomId).Count > 0)
				{
					score *= 0.25f;
				}
			}
		}
		return flag;
	}

	public static bool IsCounterFree(Counter counter)
	{
		if (counter == null || counter.InUse || (counter.LotCurrent != null && counter.LotCurrent.IsWorldLot))
		{
			return false;
		}
		if (counter.IsSlotOccupied(counter.MapSlot(kContainmentSlotFoodPrepBase)) || counter.IsSlotOccupied(counter.MapSlot(kContainmentSlotCenterBase)) || counter.IsSlotOccupied(counter.MapSlot(kSinkSlotBase)) || counter.IsRoutingSlotObstructed(null, counter.MapSlot(kRoutingSlotBase), null, checkForSims: false, Route.RouteOption.None))
		{
			return false;
		}
		return true;
	}

	internal void ParentFood(GameObject container)
	{
		container.ParentToSlot(this, MapSlot(kContainmentSlotFoodPrepBase));
	}

	public string OnForceRefresh()
	{
		string text = "";
		Slot[] containmentSlots = GetContainmentSlots();
		foreach (Slot slot in containmentSlots)
		{
			if (GetContainedObject(slot) == null)
			{
				Vector3 positionOfSlot = GetPositionOfSlot(slot);
				IGameObject[] objects = Queries.GetObjects<IGameObject>(positionOfSlot, 3f);
				IGameObject[] array = objects;
				foreach (IGameObject gameObject in array)
				{
					if (gameObject != this && gameObject.Parent == null && !(gameObject is Cabinetry) && !(gameObject is ICabinetryExtender) && !((gameObject.Position - positionOfSlot).LengthSqr() > 0.1f) && Slots.CanAttachToSlot(objects[0].ObjectId, ObjectId, (uint)slot, occupySlot: true) == TransformParentingReturnCode.Success)
					{
						objects[0].ParentToSlot(this, slot);
						if (text.Length > 0)
						{
							text += "\n";
						}
						text = text + "Recovered child object " + objects[0];
					}
				}
			}
			IGameObject containedObject = GetContainedObject(slot);
			if (containedObject != null)
			{
				OnHandToolMovementInSlot(containedObject, slot);
			}
		}
		if (text.Length <= 0)
		{
			return null;
		}
		return text;
	}

	public void DisableFootprint()
	{
		DisableFootprint(GetCustomFootprintName());
	}

	public void EnableFootprint()
	{
		EnableFootprint(GetCustomFootprintName());
	}

	public void CompleteSwap(Cabinetry oldUnit)
	{
		CompleteSwap(oldUnit, this);
	}

	private static void CompleteSwap(Cabinetry oldCounter, Cabinetry newCounter)
	{
		if (oldCounter.LeftPartner != null)
		{
			oldCounter.LeftPartner.RightPartner = newCounter;
			oldCounter.LeftPartner = null;
		}
		if (oldCounter.RightPartner != null)
		{
			oldCounter.RightPartner.LeftPartner = newCounter;
			oldCounter.RightPartner = null;
		}
		foreach (SlotObjectPair slottedObject in oldCounter.GetSlottedObjects())
		{
			slottedObject.Object.ParentToSlot(newCounter, oldCounter.MapSlot(slottedObject.Slot, oldCounter.Section, newCounter.Section));
		}
		ICounterAppliance appliance = newCounter.Appliance;
		if (appliance != null)
		{
			appliance.Counter = newCounter as Counter;
		}
		newCounter.ValueModifier = oldCounter.ValueModifier;
	}

	public bool EqualsForPurposesOfRenovation(IGameObject obj)
	{
		if (obj == this)
		{
			return true;
		}
		if (BuyModeSuite.Contains(obj as Cabinetry))
		{
			return true;
		}
		return false;
	}

	public GameObject GetCanonicalObjectForRenovation()
	{
		return BuyModeSuite.GetUnitInWorld() ?? this;
	}

	public bool ShouldPenalizeForObstructedSlots(Sim client)
	{
		List<Slot> list = new List<Slot>(GetRoutingSlots());
		Slot slot = MapSlot(kRoutingSlotBase);
		if (list.Contains(slot) && IsRoutingSlotObstructed(client, slot))
		{
			DebugDraw.DrawCircleTimed(GetPositionOfSlot(MapSlot(kRoutingSlotBase)) + new Vector3(0f, 0.2f, 0f), 0.2f, Color.Preset.OpaqueRed, 1f);
			return true;
		}
		return false;
	}

	public void OnEnterBuildBuyMode()
	{
		if (InUse)
		{
			RefreshPartnersAndAdjacentPartners();
		}
	}

	public void OnExitBuildBuyMode()
	{
		if (mBuildBuySuite != null)
		{
			mBuildBuySuite.Dispose();
		}
		if (BuyModeIgnore)
		{
			Simulator.DestroyObject(ObjectId);
		}
	}

	public void RenamePostLoad()
	{
		if (RenameAttribute.Version < 2)
		{
			RemoveComponent<ItemComponent>();
		}
	}
}
