using System;
using Sims3.SimIFace.CustomContent;

namespace Sims3.SimIFace.BuildBuy;

public class BuildBuyPreset : IComparable
{
	private BuildBuyProduct mProduct;

	private uint mPresetID;

	private ResourceKeyContentCategory mResourceCategory;

	private uint mSubsort;

	private bool mbSubsortAndResourceCategoryValid;

	public BuildBuyProduct Product => mProduct;

	public uint ID => mPresetID;

	public bool IsUserPreset => ContentCategory == ResourceKeyContentCategory.kUserCreated;

	public uint Subsort
	{
		get
		{
			if (!mbSubsortAndResourceCategoryValid)
			{
				CacheData();
			}
			return mSubsort;
		}
	}

	public ResourceKeyContentCategory ContentCategory
	{
		get
		{
			if (!mbSubsortAndResourceCategoryValid)
			{
				CacheData();
			}
			return mResourceCategory;
		}
	}

	public ResourceKey KeyForThumbnail
	{
		get
		{
			ResourceKey productResourceKey = Product.ProductResourceKey;
			return new ResourceKey(productResourceKey.InstanceId, productResourceKey.TypeId, (productResourceKey.GroupId & 0xFF000000u) | (mPresetID & 0xFFFFFF));
		}
	}

	public BuildBuyPreset(BuildBuyProduct product, uint presetID)
	{
		mProduct = product;
		mPresetID = presetID;
		mSubsort = 0u;
		mResourceCategory = ResourceKeyContentCategory.kInstalled;
		mbSubsortAndResourceCategoryValid = false;
	}

	public void Delete()
	{
		UserToolUtils.ProductPresetDeleteAtId(mProduct, mPresetID);
	}

	public int CompareTo(object obj)
	{
		BuildBuyPreset buildBuyPreset = obj as BuildBuyPreset;
		if (buildBuyPreset == null)
		{
			BuildBuyProduct buildBuyProduct = obj as BuildBuyProduct;
			if (buildBuyProduct != null)
			{
				buildBuyPreset = new BuildBuyPreset(buildBuyProduct, 0u);
			}
		}
		if (buildBuyPreset != null && mProduct != null && buildBuyPreset.mProduct != null)
		{
			int num = mProduct.CompareTo(buildBuyPreset.mProduct);
			if (num != 0)
			{
				return num;
			}
			if (mPresetID == buildBuyPreset.mPresetID)
			{
				return 0;
			}
			if (mPresetID < buildBuyPreset.mPresetID)
			{
				return -1;
			}
			return 1;
		}
		return 0;
	}

	private void CacheData()
	{
		if (!mbSubsortAndResourceCategoryValid)
		{
			mbSubsortAndResourceCategoryValid = true;
			uint index = UserToolUtils.ProductPresetIndexFromId(mProduct, mPresetID);
			mResourceCategory = UserToolUtils.ProductPresetContentTypeAtIndex(mProduct, index);
			if (mResourceCategory == ResourceKeyContentCategory.kInstalled)
			{
				mResourceCategory = DownloadContent.GetContentCategory(Product.ProductResourceKey);
			}
			mSubsort = UserToolUtils.ProductPresetSubsortAtIndex(mProduct, index);
		}
	}
}
