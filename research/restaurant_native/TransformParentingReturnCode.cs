using System.Runtime.InteropServices;

namespace Sims3.SimIFace;

[ComVisible(false)]
public enum TransformParentingReturnCode
{
	Success = 0,
	SuccessAlreadyAttached = 1,
	Unknown = 2,
	ParentHasNoSlotComponent = 3,
	ParentSlotUndefined = 4,
	ParentSlotNotContainment = 5,
	ContainmentViolation = 6,
	ParentChildCycle = 7,
	ParentBoneNotFound = 8,
	SlotPlacementFailedSlotOccupied = 9,
	SlotPlacementFailedIntersection = 10,
	SlotPlacementFailedPlacementFlags = 11,
	SlotPlacementFailed = 12,
	ScriptHostErrorStart = 1000,
	ChildObjectError = 1001,
	ParentObjectError = 1002,
	InternalErrorStart = 2000,
	InternalErrorNullParent = 2001,
	InternalErrorNullSlot = 2002,
	InternalErrorSlotNotOnParent = 2003
}
