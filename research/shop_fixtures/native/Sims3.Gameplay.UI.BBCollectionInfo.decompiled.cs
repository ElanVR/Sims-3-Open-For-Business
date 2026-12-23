using System;
using System.Collections.Generic;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.UI;

public class BBCollectionInfo : IBBCollectionInfo
{
	private List<IBBCollectionData> mCollectionData = new List<IBBCollectionData>();

	public List<IBBCollectionData> CollectionData => mCollectionData;

	public void LoadCollectionsInfo()
	{
		mCollectionData.Clear();
		string[] collectionList = UserToolUtils.GetCollectionList();
		if (collectionList != null)
		{
			string[] array = collectionList;
			foreach (string info in array)
			{
				AddCollectionData(info);
			}
		}
	}

	private int SortByCollectionName(IBBCollectionData a, IBBCollectionData b)
	{
		return string.Compare(a.CollectionName, b.CollectionName);
	}

	private void AddCollectionData(string info)
	{
		if (info != null && info.Length != 0)
		{
			string[] separator = new string[1] { "\u001d" };
			string[] array = info.Split(separator, StringSplitOptions.None);
			BBCollectionData bBCollectionData = new BBCollectionData();
			bBCollectionData.CollectionId = ParserFunctions.ParseHex(array[0]);
			bBCollectionData.CollectionName = array[1];
			bBCollectionData.mKey.TypeId = ParserFunctions.ParseUInt(array[2], 0u);
			bBCollectionData.mKey.InstanceId = ParserFunctions.ParseHex(array[3]);
			bBCollectionData.mKey.GroupId = ParserFunctions.ParseUInt(array[4], 0u);
			bBCollectionData.Flags = ParserFunctions.ParseUInt(array[5], 0u);
			bBCollectionData.CollectionDesc = array[6];
			bBCollectionData.RoomTypeFlag = ParserFunctions.ParseUInt(array[7], 0u);
			mCollectionData.Add(bBCollectionData);
		}
	}
}
