using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Sims3.SimIFace.BuildBuy;
using Sims3.SimIFace.CustomContent;

namespace Sims3.SimIFace;

[ComVisible(false)]
public sealed class UserToolUtils
{
	public enum ToolInputID : uint
	{
		Invalid = 0u,
		TerrainBrushWidth = 79094647u,
		TerrainBrushSoftness = 79094705u,
		StairsWidth = 82869131u,
		ToggleAutoRailing = 2928532072u,
		EnableHandToolDelete = 115495534u,
		DeleteHandToolObject = 115495535u,
		ToggleInventoryObject = 863691670u,
		CurvedPoolAdjustableWidthHeight = 174577942u
	}

	public enum CollectionFlags : uint
	{
		User = 1u,
		Featured = 16u,
		Undefined = uint.MaxValue
	}

	public enum UnparentingStyle
	{
		DefaultUnparenting,
		FamilyInventoryUnparenting
	}

	[Flags]
	public enum SetCurrentToolFlags : uint
	{
		None = 0u,
		FromEyedropper = 1u,
		HideObjectOnCreate = 2u
	}

	public enum BuildBuyProductType : uint
	{
		Invalid = uint.MaxValue,
		Wall = 0u,
		Wallpaper = 1u,
		FloorPattern = 2u,
		DeckFoundation = 3u,
		Object = 4u,
		Roof = 6u,
		RoofPattern = 7u,
		Fence = 8u,
		SculptBrush = 15u,
		ModularStairs = 16u,
		ModularRailings = 17u,
		PaintBrush = 18u,
		Fireplace = 19u,
		Column = 20u,
		Ceiling = 21u,
		WaterBrush = 23u,
		Basement = 24u,
		FloorEdge = 25u,
		HalfWall = 26u,
		CurvedPool = 31u,
		CurvedFountain = 32u,
		Collections = 51u,
		Count = 52u
	}

	public enum FeaturedProductGenericFuncID
	{
		kFeaturedProductName,
		kFeaturedProductDescription,
		kFeaturedProductPrice,
		kFeaturedProductScore,
		kFeaturedProductNumPresets,
		kFeaturedProductPresetKey,
		kFeaturedProductSalesInfo,
		kFeaturedProductMoodletIconFlagAndDegree,
		kFeaturedProductMoodletTextFlagAndValue,
		kFeaturedProductMoodletCount,
		kFeaturedProductIsOnSale,
		kFeaturedProductIsASet,
		kFeaturedProductIsCAS,
		kFeaturedProductNumInSet,
		kFeaturedProductGetSetItemId,
		kFeaturedProductOFBId,
		kFeaturedWorldFileName,
		kFeaturedWorldMetaData,
		kFeaturedWorldQuery,
		kFeaturedMainMenuSetURLName,
		kFeaturedMainMenuSetQuery,
		kFeaturedProductTNSCustomText
	}

	internal enum BuildBuyProductGenericFuncID
	{
		kProductFuncIDResourceKey,
		kProductFuncIDCatalogName,
		kProductFuncIDDescription,
		kProductFuncIDStatusFlag,
		kProductFuncIDDestroy,
		kProductFuncIDPrice,
		kProductFuncIDEnvScore,
		kProductFuncIDFireType,
		kProductFuncIDIsStealable,
		kProductFuncIDIsReposesable,
		kProductFuncIDRoomType,
		kProductFuncIDBuyCategory,
		kProductFuncIDBuildCategory,
		kProductFuncIDBuySubCategory,
		kProductFuncIDBuyRoomSubCategory,
		kProductFuncIDPatternType,
		kProductFuncIDPatternSubsort,
		kProductFuncIDNumPresets,
		kProductFuncIDHasUserPreset,
		kProductFuncIDPresetIndexFromId,
		kProductFuncIDPresetIdAtIndex,
		kProductFuncIDPresetContentTypeAtIndex,
		kProductFuncIDPresetSubsortAtIndex,
		kProductFuncIDModelResourceKey,
		kProductFuncIDObjectInstanceName,
		kProductFuncIDTerrainPaintSort,
		kProductFuncIDPresetDeleteAtId,
		kProductFuncIDIsPagodaRoof,
		kProductFuncIDProductSetID,
		kProductFuncIDProductNumLevels,
		kProductFuncIDVisibleInWB,
		kProductFuncIDWallPlacementFlags,
		kProductFuncIDPetCannotSitUnder,
		kProductFuncIDPetsCannotJumpOn,
		kProductFuncIDProxyCatalogObjectRef,
		kProductFuncIDLargeAnimalsCannotUse,
		kProductFuncIDBuySubCategory2,
		kProductFuncIDIsBuildableShell,
		kProductFuncIDIsGiftable,
		kProductFuncIDCatalogNameKey
	}

	public delegate void CollectionChangedDelegate();

	public enum UserToolMouseEventType
	{
		kUserToolMouseDown,
		kUserToolMouseUp,
		kUserToolMouseMove,
		kUserToolFocusLost
	}

	public enum TriggerAction
	{
		kTypeTriggerDown = 1590558720,
		kTypeTriggerUp,
		kTypeTriggerOutOfScope
	}

	public class BuildBuyGenericEventArgs : EventArgs
	{
		private uint mFuncID;

		private uint mToolID;

		private BuildBuyProduct mProduct;

		public uint FuncID => mFuncID;

		public uint ToolID => mToolID;

		public BuildBuyProduct Product => mProduct;

		public BuildBuyGenericEventArgs(uint funcID, uint toolID, uint productHandle)
		{
			mFuncID = funcID;
			mToolID = toolID;
			mProduct = ((productHandle != 0) ? new BuildBuyProduct(productHandle) : null);
		}
	}

	public delegate void BuildBuyGenericEventHandler(object sender, BuildBuyGenericEventArgs eventArgs);

	private static IUserToolUtils gUserToolUtils;

	private static BuildBuyGenericEventHandler mBuildBuyGenericEvent;

	public static event CollectionChangedDelegate OnCollectionChanged;

	public static event BuildBuyGenericEventHandler BuildBuyGenericEvent
	{
		add
		{
			mBuildBuyGenericEvent = (BuildBuyGenericEventHandler)Delegate.Combine(mBuildBuyGenericEvent, value);
		}
		remove
		{
			mBuildBuyGenericEvent = (BuildBuyGenericEventHandler)Delegate.Remove(mBuildBuyGenericEvent, value);
		}
	}

	static UserToolUtils()
	{
		gUserToolUtils = (IUserToolUtils)AppDomain.CurrentDomain.GetData("UserToolUtils");
	}

	public static void InitUserToolManager()
	{
		gUserToolUtils.InitUserToolManager();
	}

	public static void ShutdownUserToolManager()
	{
		gUserToolUtils.ShutdownUserToolManager();
	}

	public static void ToolInputGeneric(ToolInputID inputID, float floatParam1, float floatParam2, int intParam1, int intParam2)
	{
		if (gUserToolUtils != null)
		{
			gUserToolUtils.ToolInputGeneric((uint)inputID, floatParam1, floatParam2, intParam1, intParam2);
		}
	}

	public static void UserToolGeneric(uint funcId, ResourceKey productKey)
	{
		if (gUserToolUtils != null)
		{
			gUserToolUtils.UserToolGeneric(funcId, productKey, 0u);
		}
	}

	public static void UserToolGeneric(uint funcId, ResourceKey productKey, uint presetId)
	{
		if (gUserToolUtils != null)
		{
			gUserToolUtils.UserToolGeneric(funcId, productKey, presetId);
		}
	}

	public static bool SetCurrentUserTool(int toolID, ResourceKey arg1, ResourceKey arg2, ResourceKey arg3, string arg4, uint flags)
	{
		if (gUserToolUtils != null)
		{
			return gUserToolUtils.SetCurrentUserTool(toolID, arg1, arg2, arg3, arg4, flags);
		}
		return false;
	}

	public static void SetUserToolMode(uint mode)
	{
		if (gUserToolUtils != null)
		{
			gUserToolUtils.SetUserToolMode(mode);
		}
	}

	public static void OnClose()
	{
		if (gUserToolUtils != null)
		{
			gUserToolUtils.OnClose();
		}
	}

	public static void FlushCommandQueues()
	{
		if (gUserToolUtils != null)
		{
			gUserToolUtils.FlushCommandQueues();
		}
	}

	internal static ResourceKey GetProductResourceKey(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 0u, ref retUint, ref retResKey, ref retFloat);
		return retResKey;
	}

	internal static string GetProductCatalogName(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		return gUserToolUtils.ProductGeneric(product.Handle, 1u, ref retUint, ref retResKey, ref retFloat);
	}

	internal static ulong GetProductCatalogNameKey(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 39u, ref retUint, ref retResKey, ref retFloat);
		return retResKey.InstanceId;
	}

	internal static string GetProductDescription(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		return gUserToolUtils.ProductGeneric(product.Handle, 2u, ref retUint, ref retResKey, ref retFloat);
	}

	internal static uint GetProductStatusFlag(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 3u, ref retUint, ref retResKey, ref retFloat);
		return retUint;
	}

	internal static float GetProductPrice(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 5u, ref retUint, ref retResKey, ref retFloat);
		return retFloat;
	}

	internal static bool GetIsVisibleInWorldBuilder(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 30u, ref retUint, ref retResKey, ref retFloat);
		return retUint == 1;
	}

	internal static uint GetWallPlacementFlags(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 31u, ref retUint, ref retResKey, ref retFloat);
		return retUint;
	}

	internal static bool GetPetsCannotSitUnder(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 32u, ref retUint, ref retResKey, ref retFloat);
		return retUint != 0;
	}

	internal static bool GetPetsCannotJumpOn(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 33u, ref retUint, ref retResKey, ref retFloat);
		return retUint != 0;
	}

	internal static bool GetLargeAnimalsCannotUse(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 35u, ref retUint, ref retResKey, ref retFloat);
		return retUint != 0;
	}

	internal static bool GetIsBuildableShell(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 37u, ref retUint, ref retResKey, ref retFloat);
		return retUint != 0;
	}

	internal static bool GetIsGiftable(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 38u, ref retUint, ref retResKey, ref retFloat);
		return retUint != 0;
	}

	internal static float GetProductEnvironmentScore(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 6u, ref retUint, ref retResKey, ref retFloat);
		return retFloat;
	}

	internal static uint GetProductCategory(BuildBuyProduct product, BuildBuyProductType type)
	{
		return gUserToolUtils.GetProductCategory(product.Handle, (uint)type);
	}

	internal static uint GetProductFireType(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 7u, ref retUint, ref retResKey, ref retFloat);
		return retUint;
	}

	internal static bool GetProductIsStealable(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 8u, ref retUint, ref retResKey, ref retFloat);
		return retUint == 1;
	}

	internal static bool GetProductIsReposesable(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 9u, ref retUint, ref retResKey, ref retFloat);
		return retUint == 1;
	}

	internal static uint GetProductSetID(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 28u, ref retUint, ref retResKey, ref retFloat);
		return retUint;
	}

	internal static uint GetProductNumLevels(BuildBuyProduct product)
	{
		uint retUint = 1u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 29u, ref retUint, ref retResKey, ref retFloat);
		return retUint;
	}

	internal static uint GetProductRoomTypeFlags(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 10u, ref retUint, ref retResKey, ref retFloat);
		return retUint;
	}

	internal static uint GetProductBuyCategoryFlags(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 11u, ref retUint, ref retResKey, ref retFloat);
		return retUint;
	}

	internal static ulong GetProductBuySubCategoryFlags(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 13u, ref retUint, ref retResKey, ref retFloat);
		return retResKey.InstanceId;
	}

	internal static ulong GetProductBuySubCategory2Flags(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 36u, ref retUint, ref retResKey, ref retFloat);
		return retResKey.InstanceId;
	}

	internal static ulong GetProductBuyRoomSubCategoryFlags(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 14u, ref retUint, ref retResKey, ref retFloat);
		return retResKey.InstanceId;
	}

	internal static uint GetProductBuildCategoryFlags(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 12u, ref retUint, ref retResKey, ref retFloat);
		return retUint;
	}

	internal static uint GetProductPatternType(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 15u, ref retUint, ref retResKey, ref retFloat);
		return retUint;
	}

	internal static uint GetProductPatternSubsort(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 16u, ref retUint, ref retResKey, ref retFloat);
		return retUint;
	}

	internal static ResourceKey GetProductModelResourceKey(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 23u, ref retUint, ref retResKey, ref retFloat);
		return retResKey;
	}

	internal static ResourceKey GetProxyCatalogObjectResourceKey(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 34u, ref retUint, ref retResKey, ref retFloat);
		return retResKey;
	}

	internal static string GetProductObjectInstanceName(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		return gUserToolUtils.ProductGeneric(product.Handle, 24u, ref retUint, ref retResKey, ref retFloat);
	}

	internal static uint GetTerrainPaintSort(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 25u, ref retUint, ref retResKey, ref retFloat);
		return retUint;
	}

	internal static void DestroyProduct(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 4u, ref retUint, ref retResKey, ref retFloat);
	}

	public static string GetFeatureItemProductName(ulong itemId)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		return gUserToolUtils.FeaturedItemGeneric(itemId, 0u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
	}

	public static string GetFeatureItemProductDescription(ulong itemId)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		return gUserToolUtils.FeaturedItemGeneric(itemId, 1u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
	}

	public static string GetFeatureItemTNSCustomText(ulong itemId)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		return gUserToolUtils.FeaturedItemGeneric(itemId, 21u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
	}

	public static string GetFeatureItemProductSalesInfo(ulong itemId)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		return gUserToolUtils.FeaturedItemGeneric(itemId, 6u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
	}

	public static string GetFeatureItemOFBId(ulong itemId)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		return gUserToolUtils.FeaturedItemGeneric(itemId, 15u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
	}

	public static uint GetFeatureItemProductPrice(ulong itemId)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		gUserToolUtils.FeaturedItemGeneric(itemId, 2u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
		return retUint;
	}

	public static uint GetFeatureItemProductScore(ulong itemId)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		gUserToolUtils.FeaturedItemGeneric(itemId, 3u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
		return retUint;
	}

	public static uint GetFeatureItemProductIsOnSale(ulong itemId)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		gUserToolUtils.FeaturedItemGeneric(itemId, 10u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
		return retUint;
	}

	public static bool IsFeaturedWorld(ulong itemId)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		gUserToolUtils.FeaturedItemGeneric(itemId, 18u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
		return retUint != 0;
	}

	public static uint GetFeatureItemProductNumPresets(ulong itemId)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		gUserToolUtils.FeaturedItemGeneric(itemId, 4u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
		return retUint;
	}

	public static ResourceKey GetFeatureItemProductPresetKey(ulong itemId, uint presetIndex)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		gUserToolUtils.FeaturedItemGeneric(itemId, 5u, presetIndex, ref retUint, ref retResKey, ref retFloat, ref retUint2);
		return retResKey;
	}

	public static uint GetFeatureItemProductIsASet(ulong itemId)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		gUserToolUtils.FeaturedItemGeneric(itemId, 11u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
		return retUint;
	}

	public static uint GetFeatureItemProductIsCAS(ulong itemId)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		gUserToolUtils.FeaturedItemGeneric(itemId, 12u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
		return retUint;
	}

	public static uint GetFeatureItemNumInSet(ulong itemId)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		gUserToolUtils.FeaturedItemGeneric(itemId, 13u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
		return retUint;
	}

	public static ulong GetFeatureItemSetItemId(ulong itemId, uint index)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		gUserToolUtils.FeaturedItemGeneric(itemId, 14u, index, ref retUint, ref retResKey, ref retFloat, ref retUint2);
		return retUint2;
	}

	public static void GetMoodletIconFlagAndDegree(ulong itemId, ref uint iconFlag, ref uint iconDegree)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		gUserToolUtils.FeaturedItemGeneric(itemId, 7u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
		iconFlag = retUint;
		iconDegree = retResKey.TypeId;
	}

	public static void GetMoodletTextInfoAndDegree(ulong itemId, uint moodletIndex, ref uint flag, ref uint degree)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		gUserToolUtils.FeaturedItemGeneric(itemId, 8u, moodletIndex, ref retUint, ref retResKey, ref retFloat, ref retUint2);
		flag = retUint;
		degree = retResKey.TypeId;
	}

	public static string GetFeaturedWorldFileName(ulong itemId)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		return gUserToolUtils.FeaturedItemGeneric(itemId, 16u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
	}

	public static string GetFeaturedBBSetURLName(ulong itemId)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		return gUserToolUtils.FeaturedItemGeneric(itemId, 19u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
	}

	public static void GetFeaturedWorldMetaData(ulong itemId, ref uint numLots, ref uint numResidentialLots, ref uint numOccupiedLots, ref uint numCommercialLots, ref uint numSims)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		gUserToolUtils.FeaturedItemGeneric(itemId, 17u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
		numLots = retUint;
		numResidentialLots = retResKey.TypeId;
		numCommercialLots = (uint)(retResKey.InstanceId & 0xFFFFFFFFu);
		numOccupiedLots = (uint)((retResKey.InstanceId >> 32) & 0xFFFFFFFFu);
		numSims = retResKey.GroupId;
	}

	public static uint GetMoodletCount(ulong itemId)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		ulong retUint2 = 0uL;
		gUserToolUtils.FeaturedItemGeneric(itemId, 9u, 0u, ref retUint, ref retResKey, ref retFloat, ref retUint2);
		return retUint;
	}

	public static BuildBuyProduct GetProduct(BuildBuyProductType productType, ResourceKey resKey)
	{
		uint product = gUserToolUtils.GetProduct((uint)productType, resKey);
		if (product == 0)
		{
			return null;
		}
		return new BuildBuyProduct(product);
	}

	public static uint GetPresetIdFromProductAndString(uint productHandle, string preset, bool bAllowApproxMatch)
	{
		return gUserToolUtils.GetPresetIdFromProductAndString(productHandle, preset, bAllowApproxMatch);
	}

	public static uint[] GetObjectProductPresetIdList(ResourceKey key)
	{
		return gUserToolUtils.GetObjectProductPresetIdList(key);
	}

	public static string GetPresetString(ResourceKey objKey)
	{
		return gUserToolUtils.GetPresetString(objKey);
	}

	public static uint ProductNumPresets(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 17u, ref retUint, ref retResKey, ref retFloat);
		return retUint;
	}

	public static bool ProductHasUserPreset(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 18u, ref retUint, ref retResKey, ref retFloat);
		return retUint != 0;
	}

	public static bool ProductIsPagodaRoof(BuildBuyProduct product)
	{
		uint retUint = 0u;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 27u, ref retUint, ref retResKey, ref retFloat);
		return retUint != 0;
	}

	public static uint ProductPresetIndexFromId(BuildBuyProduct product, uint presetId)
	{
		uint retUint = presetId;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 19u, ref retUint, ref retResKey, ref retFloat);
		return retUint;
	}

	public static uint ProductPresetIdAtIndex(BuildBuyProduct product, uint index)
	{
		uint retUint = index;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 20u, ref retUint, ref retResKey, ref retFloat);
		return retUint;
	}

	public static ResourceKeyContentCategory ProductPresetContentTypeAtIndex(BuildBuyProduct product, uint index)
	{
		uint retUint = index;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 21u, ref retUint, ref retResKey, ref retFloat);
		return (ResourceKeyContentCategory)retUint;
	}

	public static uint ProductPresetSubsortAtIndex(BuildBuyProduct product, uint index)
	{
		uint retUint = index;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 22u, ref retUint, ref retResKey, ref retFloat);
		return retUint;
	}

	public static void ProductPresetDeleteAtId(BuildBuyProduct product, uint id)
	{
		uint retUint = id;
		ResourceKey retResKey = new ResourceKey(0uL, 0u, 0u);
		float retFloat = 0f;
		gUserToolUtils.ProductGeneric(product.Handle, 26u, ref retUint, ref retResKey, ref retFloat);
	}

	public static bool GetMoodletIconInfo(ResourceKey key, ref uint iconId, ref uint iconDegree)
	{
		return gUserToolUtils.GetMoodletIconInfo(key, ref iconId, ref iconDegree);
	}

	public static uint[] GetMoodletEffectTextIds(ResourceKey key)
	{
		return gUserToolUtils.GetMoodletEffectTextIds(key);
	}

	public static uint[] GetMoodletEffectTextValues(ResourceKey key)
	{
		return gUserToolUtils.GetMoodletEffectTextValues(key);
	}

	private static List<object> WrapProductList(uint[] uintList)
	{
		if (uintList != null)
		{
			List<object> list = new List<object>();
			for (int i = 0; i < uintList.Length; i++)
			{
				list.Add(new BuildBuyProduct(uintList[i]));
			}
			return list;
		}
		return null;
	}

	private static List<object> WrapPresetList(uint[] uintList)
	{
		if (uintList != null)
		{
			List<object> list = new List<object>();
			uint num = 0u;
			BuildBuyProduct product = null;
			for (int i = 0; i + 1 < uintList.Length; i += 2)
			{
				uint num2 = uintList[i];
				uint presetID = uintList[i + 1];
				if (num2 != num)
				{
					num = num2;
					product = new BuildBuyProduct(num);
				}
				else
				{
					DestroyProduct(product);
				}
				list.Add(new BuildBuyPreset(product, presetID));
			}
			return list;
		}
		return null;
	}

	public static List<object> GetProductSet(BuildBuyProductType productType, uint productSetID)
	{
		return WrapProductList(gUserToolUtils.GetProductSet((uint)productType, productSetID));
	}

	public static List<object> GetProductList(BuildBuyProductType productType)
	{
		return WrapProductList(gUserToolUtils.GetProductList((uint)productType));
	}

	public static List<object> GetTerrainProductListByCategory(uint category)
	{
		return WrapProductList(gUserToolUtils.GetTerrainProductListByCategory(category));
	}

	public static List<object> GetWallPatternProductListByType(uint wallPatternType)
	{
		return WrapProductList(gUserToolUtils.GetWallPatternProductListByType(wallPatternType));
	}

	public static List<object> GetWallPatternPresetListByType(uint wallPatternType)
	{
		return WrapPresetList(gUserToolUtils.GetWallPatternPresetListByType(wallPatternType));
	}

	public static List<object> GetFloorPatternProductListByType(uint floorPatternType)
	{
		return WrapProductList(gUserToolUtils.GetFloorPatternProductListByType(floorPatternType));
	}

	public static List<object> GetFloorPatternPresetListByType(uint floorPatternType)
	{
		return WrapPresetList(gUserToolUtils.GetFloorPatternPresetListByType(floorPatternType));
	}

	public static List<object> GetDeckProductListByType(uint deckType, int subcatType)
	{
		return WrapProductList(gUserToolUtils.GetDeckProductListByType(deckType, subcatType));
	}

	public static List<object> GetRoofProductList(bool isDiagonal)
	{
		return WrapProductList(gUserToolUtils.GetRoofProductList(isDiagonal));
	}

	public static string[] GetCollectionList()
	{
		return gUserToolUtils.GetCollectionList();
	}

	public static List<object> GetCollectionPresetList(ulong collectionId)
	{
		return WrapPresetList(gUserToolUtils.GetCollectionPresetList(collectionId));
	}

	public static ulong CreateNewCollection(string collectionName, uint flags, ResourceKey iconKey, bool bSendCollectionChangedEvent)
	{
		ulong result = gUserToolUtils.CreateNewCollection(collectionName, flags, iconKey);
		if (bSendCollectionChangedEvent && OnCollectionChanged != null)
		{
			OnCollectionChanged();
		}
		return result;
	}

	public static bool ModifyCollectionInfo(ulong collectionId, string collectionName, uint flags, ResourceKey iconKey, bool bSendCollectionChangedEvent)
	{
		bool result = gUserToolUtils.ModifyCollectionInfo(collectionId, collectionName, flags, iconKey);
		if (bSendCollectionChangedEvent && OnCollectionChanged != null)
		{
			OnCollectionChanged();
		}
		return result;
	}

	public static void DeleteCollection(ulong collectionId, bool bSendCollectionChangedEvent)
	{
		gUserToolUtils.DeleteCollection(collectionId);
		if (bSendCollectionChangedEvent && OnCollectionChanged != null)
		{
			OnCollectionChanged();
		}
	}

	public static void UpdateItemInCollection(bool bAdd, ulong collectionId, ResourceKey productKey, uint presetId)
	{
		gUserToolUtils.UpdateItemInCollection(bAdd, collectionId, productKey, presetId);
	}

	public static void SetCollectionOrder(ulong[] newOrder)
	{
		gUserToolUtils.SetCollectionOrder(newOrder);
	}

	public static void SetItemOrderInCollection(ulong collectionId, byte[] itemKeys, uint[] itemPresetIds)
	{
		gUserToolUtils.SetItemOrderInCollection(collectionId, itemKeys, itemPresetIds);
	}

	public static bool IsBlueprintOnLot()
	{
		return gUserToolUtils.IsBlueprintOnLot();
	}

	public static void DeleteBlueprintsOnLot()
	{
		gUserToolUtils.DeleteBlueprintsOnLot();
	}

	public static List<object> GetObjectProductListFiltered(uint buyCategoryFlag, uint buildCategoryFlag, ulong buySubCategoryFlag, ulong buyRoomSubCategoryFlag, ulong excludeBuyRoomSubCategoryFlag, uint includeRoomFlag, uint excludeRoomFlag, uint showAllInCatFlag)
	{
		return GetObjectProductListFiltered(buyCategoryFlag, buildCategoryFlag, buySubCategoryFlag, 0uL, buyRoomSubCategoryFlag, excludeBuyRoomSubCategoryFlag, includeRoomFlag, excludeRoomFlag, showAllInCatFlag);
	}

	public static List<object> GetObjectProductListFiltered(uint buyCategoryFlag, uint buildCategoryFlag, ulong buySubCategoryFlag, ulong buySubCategory2Flag, ulong buyRoomSubCategoryFlag, ulong excludeBuyRoomSubCategoryFlag, uint includeRoomFlag, uint excludeRoomFlag, uint showAllInCatFlag)
	{
		List<object> list = new List<object>();
		Dictionary<uint, uint> dictionary = new Dictionary<uint, uint>();
		uint[] objectProductListFiltered = gUserToolUtils.GetObjectProductListFiltered(buyCategoryFlag, buildCategoryFlag, buySubCategoryFlag, buySubCategory2Flag, buyRoomSubCategoryFlag, excludeBuyRoomSubCategoryFlag, includeRoomFlag, excludeRoomFlag, 0u);
		for (int i = 0; i < objectProductListFiltered.Length; i++)
		{
			list.Add(new BuildBuyProduct(objectProductListFiltered[i]));
			if (!dictionary.ContainsKey(objectProductListFiltered[i]))
			{
				dictionary.Add(objectProductListFiltered[i], 0u);
			}
		}
		if (showAllInCatFlag != 0)
		{
			uint[] objectProductListFiltered2 = gUserToolUtils.GetObjectProductListFiltered(showAllInCatFlag, buildCategoryFlag, ulong.MaxValue, ulong.MaxValue, ulong.MaxValue, 0uL, includeRoomFlag, excludeRoomFlag, 0u);
			for (int j = 0; j < objectProductListFiltered2.Length; j++)
			{
				if (!dictionary.ContainsKey(objectProductListFiltered2[j]))
				{
					list.Add(new BuildBuyProduct(objectProductListFiltered2[j]));
				}
			}
		}
		return list;
	}

	public static ulong[] GetFeaturedCASItemsListFiltered(uint bodyPart, uint outfitTypeFlags, uint ageGenderFlags, uint numNonSetItems, bool isHat)
	{
		return gUserToolUtils.GetFeaturedCASItemsListFiltered(bodyPart, outfitTypeFlags, ageGenderFlags, numNonSetItems, isHat);
	}

	public static ulong[] GetFeaturedMainMenuItemsList()
	{
		return gUserToolUtils.GetFeaturedMainMenuItemsList();
	}

	public static ulong[] GetTNSFeatureItem()
	{
		return gUserToolUtils.GetTNSFeatureItem();
	}

	public static ulong[] GetTNSListFeatureItems()
	{
		return gUserToolUtils.GetTNSListFeatureItems();
	}

	public static ulong[] GetFeaturedItemsList(BuildBuyProductType productType)
	{
		return gUserToolUtils.GetFeaturedItemsList((uint)productType);
	}

	public static ulong[] GetFeaturedItemsListFiltered(uint buyCategoryFlag, uint buildCategoryFlag, ulong buySubCategoryFlag, ulong buySubCategoryFlag2, ulong buyRoomSubCategoryFlag, ulong excludeBuyRoomSubCategoryFlag, uint includeRoomFlag, uint excludeRoomFlag)
	{
		return gUserToolUtils.GetFeaturedItemsListFiltered(buyCategoryFlag, buildCategoryFlag, buySubCategoryFlag, buySubCategoryFlag2, buyRoomSubCategoryFlag, excludeBuyRoomSubCategoryFlag, includeRoomFlag, excludeRoomFlag);
	}

	public static void TryBuyingStoreFeaturedItem(ulong itemId)
	{
		gUserToolUtils.TryBuyingStoreFeaturedItem(itemId);
	}

	public static void MainMenuFeaturedSetUpdate(ulong itemId)
	{
		gUserToolUtils.MainMenuFeaturedSetUpdate(itemId);
	}

	public static void IncViewCountStoreFeaturedItem(ulong itemId)
	{
		gUserToolUtils.IncViewCountStoreFeaturedItem(itemId);
	}

	public static void SaveViewCountStoreFeaturedItem()
	{
		gUserToolUtils.SaveViewCountStoreFeaturedItem();
	}

	public static bool ShouldShowFeaturedItemTNS()
	{
		return gUserToolUtils.ShouldShowFeaturedItemTNS();
	}

	public static bool ShouldShowSingleFeaturedItemTNSFirst()
	{
		return gUserToolUtils.ShouldShowSingleFeaturedItemTNSFirst();
	}

	public static uint GetSimPointBalance()
	{
		return gUserToolUtils.GetSimPointBalance();
	}

	public static void ForwardUserToolMouseEvent(UserToolMouseEventType eventType, float x, float y, uint button, uint modifiers)
	{
		gUserToolUtils.ForwardUserToolMouseEvent((uint)eventType, x, y, button, modifiers);
	}

	private static bool UndoRedoCanceledBecauseObjectIsHeld(TriggerAction action, uint triggerCode)
	{
		if ((triggerCode == 39129088 || triggerCode == 39129089) && World.HandToolGetObjectHeld() != ObjectGuid.InvalidObjectGuid)
		{
			gUserToolUtils.ForwardUserToolTriggerEvent((uint)action, 39129091u);
			return true;
		}
		return false;
	}

	public static void CheckAndForwardUserToolTriggerEvent(TriggerAction action, uint triggerCode)
	{
		if (!UndoRedoCanceledBecauseObjectIsHeld(action, triggerCode))
		{
			gUserToolUtils.ForwardUserToolTriggerEvent((uint)action, triggerCode);
		}
	}

	public static void ForwardUserToolTriggerEvent(TriggerAction action, uint triggerCode)
	{
		gUserToolUtils.ForwardUserToolTriggerEvent((uint)action, triggerCode);
	}

	public static void ProcessBuildBuyGenericCallback(uint funcID, uint toolID, uint productHandle)
	{
		BuildBuyGenericEventArgs eventArgs = new BuildBuyGenericEventArgs(funcID, toolID, productHandle);
		if (mBuildBuyGenericEvent != null)
		{
			mBuildBuyGenericEvent(null, eventArgs);
		}
	}

	public static bool IsCatalogLoaded()
	{
		return gUserToolUtils.IsCatalogLoaded();
	}

	public static void SetBuildModePriceScale(float s)
	{
		if (gUserToolUtils != null)
		{
			gUserToolUtils.SetBuildModePriceScale(s);
		}
	}

	public static float GetBuildModePriceScale()
	{
		if (gUserToolUtils != null)
		{
			return gUserToolUtils.GetBuildModePriceScale();
		}
		return 1f;
	}

	public static void SetBuyModePriceScale(float s)
	{
		if (gUserToolUtils != null)
		{
			gUserToolUtils.SetBuyModePriceScale(s);
		}
	}

	public static float GetBuyModePriceScale()
	{
		if (gUserToolUtils != null)
		{
			return gUserToolUtils.GetBuyModePriceScale();
		}
		return 1f;
	}

	public static void SetElectronicsPriceScale(float s)
	{
		if (gUserToolUtils != null)
		{
			gUserToolUtils.SetElectronicsPriceScale(s);
		}
	}

	public static float GetElectronicsPriceScale()
	{
		if (gUserToolUtils != null)
		{
			return gUserToolUtils.GetElectronicsPriceScale();
		}
		return 1f;
	}

	public static bool CheckObjectPlacement(BuildBuyProduct product, BuildBuyProductType checkForType)
	{
		if (gUserToolUtils != null)
		{
			return gUserToolUtils.CheckObjectPlacement(product.Handle, (uint)checkForType);
		}
		return false;
	}

	public static string CheckDeleteObject(ObjectGuid objId)
	{
		if (gUserToolUtils != null)
		{
			return gUserToolUtils.CheckDeleteObject(objId.mValue);
		}
		return null;
	}

	public static bool TerrainSculptToolActive()
	{
		if (gUserToolUtils != null)
		{
			return gUserToolUtils.TerrainSculptToolActive();
		}
		return false;
	}

	public static bool TerrainPaintToolActive()
	{
		if (gUserToolUtils != null)
		{
			return gUserToolUtils.TerrainPaintToolActive();
		}
		return false;
	}

	public static bool IsUserToolBusy()
	{
		if (gUserToolUtils != null)
		{
			return gUserToolUtils.IsUserToolBusy();
		}
		return false;
	}
}
