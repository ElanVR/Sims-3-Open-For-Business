using System;
using System.Runtime.InteropServices;

namespace Sims3.SimIFace;

[ComVisible(false)]
public sealed class Slots
{
	private const string kTypeName = "Sims3.SimIFace.Slots, SimIFace";

	private static ISlots gSlots;

	static Slots()
	{
		gSlots = (ISlots)AppDomain.CurrentDomain.GetData("Slots");
	}

	public static bool EnableSlot(ObjectGuid handle, uint slotNameHash)
	{
		return gSlots.EnableSlot(handle, slotNameHash);
	}

	public static bool DisableSlot(ObjectGuid handle, uint slotNameHash)
	{
		return gSlots.DisableSlot(handle, slotNameHash);
	}

	public static bool IsSlotEnabled(ObjectGuid handle, uint slotNameHash)
	{
		return gSlots.IsSlotEnabled(handle, slotNameHash);
	}

	public static Vector3 GetPositionOfSlot(ObjectGuid handle, uint slotNameHash)
	{
		return gSlots.GetPositionOfSlot(handle, slotNameHash, 0u, isExitSlot: false);
	}

	public static Vector3 GetPositionOfSlot(ObjectGuid handle, uint slotNameHash, uint ageGenderSpecies, bool isExitSlot)
	{
		return gSlots.GetPositionOfSlot(handle, slotNameHash, ageGenderSpecies, isExitSlot);
	}

	public static Matrix44 GetMatrixOfSlot(ObjectGuid handle, Slot slotName)
	{
		return gSlots.GetMatrixOfSlot(handle, (uint)slotName);
	}

	public static Vector3 GetSideOfSlot(ObjectGuid handle, Slot slotName)
	{
		return GetMatrixOfSlot(handle, slotName).right.V3;
	}

	public static Vector3 GetUpOfSlot(ObjectGuid handle, Slot slotName)
	{
		return GetMatrixOfSlot(handle, slotName).up.V3;
	}

	public static Vector3 GetForwardOfSlot(ObjectGuid handle, Slot slotName)
	{
		return GetMatrixOfSlot(handle, slotName).at.V3;
	}

	public static TransformParentingReturnCode AttachToSlot(ObjectGuid objectId, ObjectGuid parentId, uint slotNameHash, bool occupySlot)
	{
		return gSlots.AttachToSlot(objectId, parentId, slotNameHash, occupySlot, forceBindPose: true);
	}

	public static TransformParentingReturnCode AttachToSlot(ObjectGuid objectId, ObjectGuid parentId, uint slotNameHash, bool occupySlot, bool forceBindPose)
	{
		return gSlots.AttachToSlot(objectId, parentId, slotNameHash, occupySlot, forceBindPose);
	}

	public static TransformParentingReturnCode AttachToSlot(ObjectGuid objectId, ObjectGuid parentId, uint slotNameHash, bool occupySlot, ref Vector3 trans, ref Vector3 axis, float angle)
	{
		return gSlots.AttachToSlot(objectId, parentId, slotNameHash, occupySlot, forceBindPose: true, ref trans, ref axis, angle);
	}

	public static TransformParentingReturnCode AttachToSlot(ObjectGuid objectId, ObjectGuid parentId, uint slotNameHash, bool occupySlot, bool forceBindPose, ref Vector3 trans, ref Vector3 axis, float angle)
	{
		return gSlots.AttachToSlot(objectId, parentId, slotNameHash, occupySlot, forceBindPose, ref trans, ref axis, angle);
	}

	public static TransformParentingReturnCode AttachToBone(ObjectGuid objectId, ObjectGuid parentId, uint boneNameHash, bool occupySlot, ref Vector3 trans, ref Vector3 axis, float angle)
	{
		return gSlots.AttachToBone(objectId, parentId, boneNameHash, occupySlot, forceBindPose: true, ref trans, ref axis, angle);
	}

	public static bool IsSuccess(TransformParentingReturnCode result)
	{
		if (result != TransformParentingReturnCode.Success)
		{
			return result == TransformParentingReturnCode.SuccessAlreadyAttached;
		}
		return true;
	}

	public static TransformParentingReturnCode CanAttachToSlot(ObjectGuid objectId, ObjectGuid parentId, uint slotNameHash, bool occupySlot)
	{
		return gSlots.CanAttachToSlot(objectId, parentId, slotNameHash, occupySlot, forceBindPose: true);
	}

	public static TransformParentingReturnCode CanAttachToSlot(ObjectGuid objectId, ObjectGuid parentId, uint slotNameHash, bool occupySlot, bool forceBindPose)
	{
		return gSlots.CanAttachToSlot(objectId, parentId, slotNameHash, occupySlot, forceBindPose);
	}

	public static TransformParentingReturnCode CanAttachToSlot(ObjectGuid objectId, ObjectGuid parentId, uint slotNameHash, bool occupySlot, ref Vector3 trans, ref Vector3 axis, float angle)
	{
		return gSlots.CanAttachToSlot(objectId, parentId, slotNameHash, occupySlot, forceBindPose: true, ref trans, ref axis, angle);
	}

	public static TransformParentingReturnCode CanAttachToSlot(ObjectGuid objectId, ObjectGuid parentId, uint slotNameHash, bool occupySlot, bool forceBindPose, ref Vector3 trans, ref Vector3 axis, float angle)
	{
		return gSlots.CanAttachToSlot(objectId, parentId, slotNameHash, occupySlot, forceBindPose, ref trans, ref axis, angle);
	}

	public static bool DetachFromSlot(ObjectGuid objectId)
	{
		return gSlots.DetachFromSlot(objectId);
	}

	public static ObjectGuid GetParentId(ObjectGuid handle)
	{
		return gSlots.GetParentId(handle);
	}

	public static Slot GetParentSlot(ObjectGuid handle, ref bool connectToBone)
	{
		return gSlots.GetParentSlot(handle, ref connectToBone);
	}

	public static ObjectGuid GetContainedObject(ObjectGuid handle, uint slotNameHash)
	{
		return gSlots.GetContainedObject(handle, slotNameHash);
	}

	public static Slot[] GetContainmentSlotNames(ObjectGuid scriptHandle)
	{
		return ConvertToSlotArray(gSlots.GetContainmentSlotNames(scriptHandle));
	}

	public static ObjectGuid GetContainedObject(ObjectGuid handle, string slotName)
	{
		return gSlots.GetContainedObject(handle, (uint)Hash(slotName));
	}

	public static Slot[] GetRoutingSlotNames(ObjectGuid scriptHandle)
	{
		return ConvertToSlotArray(gSlots.GetRoutingSlotNames(scriptHandle));
	}

	public static Slot Hash(string slotName)
	{
		return (Slot)ResourceUtils.HashString32(slotName);
	}

	public static Slot[] HashA(params string[] slotNames)
	{
		int num = slotNames.Length;
		Slot[] array = new Slot[num];
		for (int i = 0; i < num; i++)
		{
			array[i] = Hash(slotNames[i]);
		}
		return array;
	}

	public static Slot[] ConvertToSlotArray(uint[] uArray)
	{
		Slot[] array;
		if (uArray == null)
		{
			array = new Slot[0];
		}
		else
		{
			int num = uArray.Length;
			array = new Slot[num];
			for (int i = 0; i < num; i++)
			{
				array[i] = (Slot)uArray[i];
			}
		}
		return array;
	}

	public static uint[] ConvertToUInt32Array(Slot[] slotArray)
	{
		uint[] array;
		if (slotArray == null)
		{
			array = new uint[0];
		}
		else
		{
			int num = slotArray.Length;
			array = new uint[num];
			for (int i = 0; i < num; i++)
			{
				array[i] = (uint)slotArray[i];
			}
		}
		return array;
	}

	public static ObjectGuid[] GetChildren(ObjectGuid parent, Slot slot)
	{
		ulong[] children = gSlots.GetChildren(parent, (uint)slot);
		if (children == null)
		{
			return new ObjectGuid[0];
		}
		ObjectGuid[] array = new ObjectGuid[children.Length];
		for (int i = 0; i < children.Length; i++)
		{
			ref ObjectGuid reference = ref array[i];
			reference = new ObjectGuid(children[i]);
		}
		return array;
	}
}
