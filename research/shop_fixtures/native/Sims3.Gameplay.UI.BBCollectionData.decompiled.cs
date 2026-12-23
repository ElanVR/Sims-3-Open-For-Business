using System.Collections.Generic;
using Sims3.SimIFace;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.UI;

public class BBCollectionData : IBBCollectionData
{
	private ulong mCollectionId;

	private string mCollectionName;

	private string mCollectionDesc;

	public ResourceKey mKey;

	private uint mFlags;

	private uint mRoomTypeFlag;

	public ulong CollectionId
	{
		get
		{
			return mCollectionId;
		}
		set
		{
			mCollectionId = value;
		}
	}

	public string CollectionName
	{
		get
		{
			if (StringTable.HasLocalizedString(mCollectionName))
			{
				return StringTable.GetLocalizedString(mCollectionName);
			}
			return mCollectionName;
		}
		set
		{
			mCollectionName = value;
		}
	}

	public string CollectionDesc
	{
		get
		{
			return mCollectionDesc;
		}
		set
		{
			mCollectionDesc = value;
		}
	}

	public ResourceKey IconKey => mKey;

	public uint Flags
	{
		get
		{
			return mFlags;
		}
		set
		{
			mFlags = value;
		}
	}

	public uint RoomTypeFlag
	{
		get
		{
			return mRoomTypeFlag;
		}
		set
		{
			mRoomTypeFlag = value;
		}
	}

	public List<object> Items
	{
		get
		{
			if (mCollectionId == 0)
			{
				return null;
			}
			return UserToolUtils.GetCollectionPresetList(mCollectionId);
		}
	}

	public BBCollectionData()
	{
		mCollectionId = 0uL;
	}
}
