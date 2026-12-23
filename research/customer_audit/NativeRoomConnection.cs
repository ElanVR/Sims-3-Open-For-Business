using Sims3.Gameplay.Interfaces;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;

namespace Sims3.Gameplay.Abstracts;

public abstract class RoomConnectionObject : GameObject, INotHauntable, ICantBeStruckByLightning, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
{
	public override bool IsOutside => ConnectsToRoom(0);

	public RoomConnectionObject()
	{
	}

	public bool ConnectsToRoom(int roomId)
	{
		return ConnectsToRoom(roomId, eRoomDefinition.PlacementBlocking);
	}

	public bool ConnectsToRoom(int roomId, eRoomDefinition roomDef)
	{
		int[] doorRooms = World.GetDoorRooms(ObjectId, roomDef);
		int[] array = doorRooms;
		foreach (int num in array)
		{
			if (num == roomId)
			{
				return true;
			}
		}
		return false;
	}

	public int GetAdjoiningRoom(int roomId)
	{
		return GetAdjoiningRoom(roomId, eRoomDefinition.PlacementBlocking);
	}

	public int GetAdjoiningRoom(int roomId, eRoomDefinition roomDef)
	{
		int result = 36863;
		int[] roomConnections = GetRoomConnections(roomDef);
		if (roomConnections.Length >= 2)
		{
			if (roomConnections[0] == roomId)
			{
				result = roomConnections[1];
			}
			else if (roomConnections[1] == roomId)
			{
				result = roomConnections[0];
			}
		}
		return result;
	}

	public int[] GetRoomConnections()
	{
		return GetRoomConnections(eRoomDefinition.PlacementBlocking);
	}

	public int[] GetRoomConnections(eRoomDefinition roomDef)
	{
		int[] array = World.GetDoorRooms(ObjectId, roomDef);
		if (array.Length < 2)
		{
			array = new int[2] { 36863, 36863 };
		}
		else if (array.Length > 2)
		{
			array = new int[2]
			{
				array[0],
				array[1]
			};
		}
		return array;
	}

	public int GetRoomIdContainingFrontTile()
	{
		int[] roomConnections = GetRoomConnections();
		return roomConnections[0];
	}
}
