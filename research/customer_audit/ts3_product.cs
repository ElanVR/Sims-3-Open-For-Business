using System;
using Sims3.SimIFace.CustomContent;

namespace Sims3.SimIFace.BuildBuy
{
	public class BuildBuyProduct : IDisposable, IComparable, IExportableContent, IMetaTagExporter
	{
		public enum eStatusFlag
		{
			kFlagShowInCatalog = 1,
			kFlagProductForTesting = 2,
			kFlagProductInDevelopment = 4,
			kFlagShippingProduct = 8,
			kFlagDebugProduct = 0x10,
			kFlagProductionProduct = 0x20,
			kFlagObjProductMadeUsingNewEntryScheme = 0x40
		}

		public enum eRoomType : uint
		{
			kRoomTypeLivingRoom = 2u,
			kRoomTypeDiningRoom = 4u,
			kRoomTypeKitchen = 8u,
			kRoomTypeKidsRoom = 16u,
			kRoomTypeBathroom = 32u,
			kRoomTypeBedRoom = 64u,
			kRoomTypeStudy = 128u,
			kRoomTypeOutdoors = 256u,
			kRoomTypeCommunityLot = 512u,
			kRoomTypeResidentialLot = 1024u,
			kRoomTypePool = 2048u,
			kRoomTypeFountain = 4096u,
			kRoomTypeResortLobby = 8192u,
			kRoomTypeResortSpa = 16384u,
			kRoomTypeResortGym = 32768u,
			kRoomTypeResortRestaurant = 65536u,
			kRoomTypeResortTikiLounge = 131072u,
			kRoomTypeResortArcade = 262144u,
			kRoomTypeResortArtGallery = 524288u,
			kRoomTypeResortDanceHall = 1048576u,
			kRoomTypeResortOutdoorPartyArea = 2097152u,
			kRoomTypeResortPoolArea = 4194304u,
			kRoomTypeDefault = 2147483648u,
			kRoomTypeAll = uint.MaxValue
		}

		public enum eBuyCategory : uint
		{
			kBuyCategoryAppliances = 2u,
			kBuyCategoryElectronics = 4u,
			kBuyCategoryEntertainment = 8u,
			kBuyCategoryLighting = 32u,
			kBuyCategoryPlumbing = 64u,
			kBuyCategoryDecor = 128u,
			kBuyCategoryKids = 256u,
			kBuyCategoryStorage = 512u,
			kBuyCategoryComfort = 2048u,
			kBuyCategorySurfaces = 4096u,
			kBuyCategoryVehicles = 8192u,
			kBuyCategoryPets = 16384u,
			kBuyCategoryShowStage = 32768u,
			kBuyCategoryResort = 65536u,
			kBuyCategoryDebug = 1073741824u,
			kBuyCategoryDefault = 2147483648u,
			kBuyCategoryNormal = 1073741823u,
			kBuyCategoryAll = uint.MaxValue
		}

		public enum eBuySubCategory : ulong
		{
			kBuySubCategoryMiscellaneousAppliances = 2uL,
			kBuySubCategorySmallAppliances = 4uL,
			kBuySubCategoryLargeAppliances = 8uL,
			kBuySubCategoryTombObjects = 16uL,
			kBuySubCategoryFishSpawners = 32uL,
			kBuySubCategoryPlantsAndSeedSpawners = 64uL,
			kBuySubCategoryTVs = 128uL,
			kBuySubCategoryMiscellaneousElectronics = 256uL,
			kBuySubCategoryRockGemMetalSpawners = 512uL,
			kBuySubCategoryAudio = 1024uL,
			kBuySubCategoryComputers = 2048uL,
			kBuySubCategoryHobbiesAndSkills = 4096uL,
			kBuySubCategorySportingGoods = 8192uL,
			kBuySubCategoryLivingChairs = 16384uL,
			kBuySubCategoryHorses = 32768uL,
			kBuySubCategoryInsectSpawners = 65536uL,
			kBuySubCategoryParties = 131072uL,
			kBuySubCategoryMiscellaneousEntertainment = 262144uL,
			kBuySubCategoryCeilingLights = 524288uL,
			kBuySubCategoryFloorLamps = 1048576uL,
			kBuySubCategoryTableLamps = 2097152uL,
			kBuySubCategoryWallLamps = 4194304uL,
			kBuySubCategoryOutdoorLights = 8388608uL,
			kBuySubCategoryLoungeChairs = 16777216uL,
			kBuySubCategorySinks = 33554432uL,
			kBuySubCategoryToilets = 67108864uL,
			kBuySubCategoryShowersAndTubs = 134217728uL,
			kBuySubCategoryMiscellaneousDecor = 268435456uL,
			kBuySubCategorySculptures = 536870912uL,
			kBuySubCategoryPaintingsAndPosters = 1073741824uL,
			kBuySubCategoryPlants = 2147483648uL,
			kBuySubCategoryMirrors = 4294967296uL,
			kBuySubCategoryDogs = 8589934592uL,
			kBuySubCategoryMiscObjects = 17179869184uL,
			kBuySubCategoryBookshelves = 34359738368uL,
			kBuySubCategoryDisplays = 68719476736uL,
			kBuySubCategoryDressers = 137438953472uL,
			kBuySubCategoryDiningChairs = 274877906944uL,
			kBuySubCategorySofasAndLoveseats = 549755813888uL,
			kBuySubCategoryMiscellaneousComfort = 1099511627776uL,
			kBuySubCategoryRoofDecorations = 2199023255552uL,
			kBuySubCategoryBeds = 4398046511104uL,
			kBuySubCategoryDebug = 8796093022208uL,
			kBuySubCategoryCoffeeTables = 17592186044416uL,
			kBuySubCategoryCounters = 35184372088832uL,
			kBuySubCategoryDesks = 70368744177664uL,
			kBuySubCategoryEndTables = 140737488355328uL,
			kBuySubCategoryDiningTables = 281474976710656uL,
			kBuySubCategoryFurniture = 562949953421312uL,
			kBuySubCategoryToys = 1125899906842624uL,
			kBuySubCategoryCars = 2251799813685248uL,
			kBuySubCategoryBicycles = 4503599627370496uL,
			kBuySubCategoryCabinets = 9007199254740992uL,
			kBuySubCategoryCurtainsAndBlinds = 18014398509481984uL,
			kBuySubCategoryMiscellaneousKids = 36028797018963968uL,
			kBuySubCategoryMiscellaneousLighting = 72057594037927936uL,
			kBuySubCategoryMiscellaneousPlumbing = 144115188075855872uL,
			kBuySubCategoryMiscellaneousStorage = 288230376151711744uL,
			kBuySubCategoryMiscellaneousSurfaces = 576460752303423488uL,
			kBuySubCategoryMiscellaneousVehicles = 1152921504606846976uL,
			kBuySubCategoryRugs = 2305843009213693952uL,
			kBuySubCategoryCats = 4611686018427387904uL,
			kBuySubCategoryDefault = 9223372036854775808uL,
			kBuySubCategoryAll = ulong.MaxValue,
			kBuySubCategoryMiscellaneous = 2269815311975055618uL
		}

		public enum eBuySubCategory2 : ulong
		{
			kBuySubCategory2FXandLights = 2uL,
			kBuySubCategory2Props = 4uL,
			kBuySubCategory2Misc = 8uL,
			kBuySubCategory2UnderwaterObjects = 16uL,
			kBuySubCategory2ResortMisc = 32uL,
			kBuySubCategory2Boats = 64uL,
			kBuySubCategory2Default = 9223372036854775808uL,
			kBuySubCategory2All = ulong.MaxValue,
			kBuySubCategory2Miscellaneous = kBuySubCategory2Misc
		}

		public enum eBuyRoomSubCategory : ulong
		{
			kBuyRoomSubCategoryDishwashers = 2uL,
			kBuyRoomSubCategorySmallAppliances = 4uL,
			kBuyRoomSubCategoryRefrigerators = 8uL,
			kBuyRoomSubCategoryDisposal = 16uL,
			kBuyRoomSubCategoryAlarms = 32uL,
			kBuyRoomSubCategoryPhones = 64uL,
			kBuyRoomSubCategoryTVs = 128uL,
			kBuyRoomSubCategorySmokeAlarms = 256uL,
			kBuyRoomSubCategoryAudio = 1024uL,
			kBuyRoomSubCategoryComputers = 2048uL,
			kBuyRoomSubCategoryHobbiesAndSkills = 4096uL,
			kBuyRoomSubCategoryIndoorActivities = 8192uL,
			kBuyRoomSubCategoryLivingChairs = 16384uL,
			kBuyRoomSubCategoryOfficeChairs = 32768uL,
			kBuyRoomSubCategoryStoves = 65536uL,
			kBuyRoomSubCategoryEatingOut = 131072uL,
			kBuyRoomSubCategoryOutdoorActivities = 262144uL,
			kBuyRoomSubCategoryCeilingLights = 524288uL,
			kBuyRoomSubCategoryFloorLamps = 1048576uL,
			kBuyRoomSubCategoryTableLamps = 2097152uL,
			kBuyRoomSubCategoryWallLamps = 4194304uL,
			kBuyRoomSubCategoryOutdoorLights = 8388608uL,
			kBuyRoomSubCategoryShowers = 16777216uL,
			kBuyRoomSubCategorySinks = 33554432uL,
			kBuyRoomSubCategoryToilets = 67108864uL,
			kBuyRoomSubCategoryTubs = 134217728uL,
			kBuyRoomSubCategoryAccents = 268435456uL,
			kBuyRoomSubCategoryLawnOrnaments = 536870912uL,
			kBuyRoomSubCategoryPaintingsAndPostersForGrownUps = 1073741824uL,
			kBuyRoomSubCategoryPlants = 2147483648uL,
			kBuyRoomSubCategoryMirrors = 4294967296uL,
			kBuyRoomSubCategoryVideoGames = 8589934592uL,
			kBuyRoomSubCategoryPaintingsAndPostersForKids = 17179869184uL,
			kBuyRoomSubCategoryBookshelves = 34359738368uL,
			kBuyRoomSubCategoryCabinets = 68719476736uL,
			kBuyRoomSubCategoryDressers = 137438953472uL,
			kBuyRoomSubCategoryDiningChairs = 274877906944uL,
			kBuyRoomSubCategorySofasAndLoveseats = 549755813888uL,
			kBuyRoomSubCategoryOutdoorSeating = 1099511627776uL,
			kBuyRoomSubCategoryRoofDecorations = 2199023255552uL,
			kBuyRoomSubCategoryBeds = 4398046511104uL,
			kBuyRoomSubCategoryBarStools = 8796093022208uL,
			kBuyRoomSubCategoryCoffeeTables = 17592186044416uL,
			kBuyRoomSubCategoryCounters = 35184372088832uL,
			kBuyRoomSubCategoryDesks = 70368744177664uL,
			kBuyRoomSubCategoryEndTables = 140737488355328uL,
			kBuyRoomSubCategoryDiningTables = 281474976710656uL,
			kBuyRoomSubCategoryFurniture = 562949953421312uL,
			kBuyRoomSubCategoryToys = 1125899906842624uL,
			kBuyRoomSubCategoryTransportation = 2251799813685248uL,
			kBuyRoomSubCategoryBars = 4503599627370496uL,
			kBuyRoomSubCategoryClocks = 9007199254740992uL,
			kBuyRoomSubCategoryCurtainsAndBlinds = 18014398509481984uL,
			kBuyRoomSubCategoryKidsDecor = 36028797018963968uL,
			kBuyRoomSubCategoryMiscellaneousDecor = 72057594037927936uL,
			kBuyRoomSubCategoryRugs = 144115188075855872uL,
			kBuyRoomSubCategoryLaundry = 288230376151711744uL,
			kBuyRoomSubCategoryPets = 576460752303423488uL,
			kBuyRoomSubCategorySets = 1152921504606846976uL,
			kBuyRoomSubCategoryDefault = 9223372036854775808uL,
			kBuyRoomSubCategoryAll = ulong.MaxValue
		}

		public enum eBuildCategory : uint
		{
			kBuildCategoryDoor = 2u,
			kBuildCategoryWindow = 4u,
			kBuildCategoryGate = 8u,
			kBuildCategoryColumn = 16u,
			kBuildCategoryRabbitHole = 32u,
			kBuildCategoryFireplace = 64u,
			kBuildCategoryChimney = 128u,
			kBuildCategoryArch = 256u,
			kBuildCategoryFlower = 512u,
			kBuildCategoryShrub = 1024u,
			kBuildCategoryTree = 2048u,
			kBuildCategoryRug = 4096u,
			kBuildCategoryRock = 8192u,
			kBuildCategoryShell = 16384u,
			kBuildCategoryMiscObject = 32768u,
			kBuildCategoryElevator = 65536u,
			kBuildCategorySpiralStairscase = 131072u,
			kBuildCategoryTubeElevators = 262144u,
			kBuildCategoryBlueprint = 268435456u,
			kBuildCategoryResortObjects = 536870912u,
			kBuildCategoryModularArch = 1073741824u,
			kBuildCategoryDefault = 2147483648u,
			kBuildCategoryAllButBlueprints = 4026531839u,
			kBuildCategoryAllButBlueprintsAndResorts = 3489660927u,
			kBuildCategoryAllButBlueprintsAndBuildings = 4026531807u,
			kBuildCategoryAll = uint.MaxValue
		}

		[Flags]
		public enum eWallFlags
		{
			kWFAnywhere = 0,
			kWFMinX = 1,
			kWFMinZ = 2,
			kWFMaxX = 4,
			kWFMaxZ = 8,
			kWF01To10Diag = 0x10,
			kWF00To11Diag = 0x20,
			kWFRequiredMask = kWFMinX | kWFMinZ | kWFMaxX | kWFMaxZ | kWF01To10Diag | kWF00To11Diag,
			kWFNotMinX = 0x40,
			kWFNotMinZ = 0x80,
			kWFNotMaxX = 0x100,
			kWFNotMaxZ = 0x200,
			kWFNot01To10Diag = 0x400,
			kWFNot00To11Diag = 0x800,
			kWFNotRequiredMask = kWFNotMinX | kWFNotMinZ | kWFNotMaxX | kWFNotMaxZ | kWFNot01To10Diag | kWFNot00To11Diag,
			kWFFlagsApplyToFences = 0x1000,
			kWFProhibitsFenceArch = 0x2000,
			kWFOnWall = 0x4000,
			kWFIntersectsObjectsOffWall = 0x8000,
			kWFApplyCutoutDiagonalShift = 0x10000,
			kWFCanBeMovedUpDownOnWall = 0x20000,
			kWFCannotBeMovedUpDownOnWall = 0x40000
		}

		public enum ePatternType : uint
		{
			Undefined,
			Floor,
			Wall,
			Ceiling,
			FloorEdge
		}

		public enum eWallPatternSubsort : uint
		{
			Miscellaneous = 2u,
			Masonry = 4u,
			Paint = 8u,
			Paneling = 16u,
			Rock_Stone = 32u,
			Siding = 64u,
			Tile = 128u,
			Wallpaper = 256u,
			WallSets = 512u,
			All = uint.MaxValue
		}

		public enum eFloorPatternSubsort : uint
		{
			Miscellaneous = 2u,
			Carpet = 4u,
			Linoleum = 8u,
			Masonry = 16u,
			Metal = 32u,
			Rock_Stone = 64u,
			Tile = 128u,
			Wood = 256u,
			CeilingTile = 512u,
			All = uint.MaxValue
		}

		protected uint mHandle;

		internal uint Handle
		{
			get
			{
				return mHandle;
			}
		}

		public string CatalogName
		{
			get
			{
				return UserToolUtils.GetProductCatalogName(this);
			}
		}

		public ulong CatalogNameKey
		{
			get
			{
				return UserToolUtils.GetProductCatalogNameKey(this);
			}
		}

		public string Description
		{
			get
			{
				return UserToolUtils.GetProductDescription(this);
			}
		}

		public float Price
		{
			get
			{
				return UserToolUtils.GetProductPrice(this);
			}
		}

		public bool ShowInCatalog
		{
			get
			{
				uint productStatusFlag = UserToolUtils.GetProductStatusFlag(this);
				return (productStatusFlag & 1) != 0;
			}
		}

		public bool IsVisibleInWorldBuilder
		{
			get
			{
				return UserToolUtils.GetIsVisibleInWorldBuilder(this);
			}
		}

		public uint StatusFlag
		{
			get
			{
				return UserToolUtils.GetProductStatusFlag(this);
			}
		}

		public ResourceKey ProductResourceKey
		{
			get
			{
				return UserToolUtils.GetProductResourceKey(this);
			}
		}

		public ResourceKey ModelResourceKey
		{
			get
			{
				return UserToolUtils.GetProductModelResourceKey(this);
			}
		}

		public ResourceKey ProxyCatalogObjectKey
		{
			get
			{
				return UserToolUtils.GetProxyCatalogObjectResourceKey(this);
			}
		}

		public float EnvironmentScore
		{
			get
			{
				return UserToolUtils.GetProductEnvironmentScore(this);
			}
		}

		public uint FireType
		{
			get
			{
				return UserToolUtils.GetProductFireType(this);
			}
		}

		public bool IsStealable
		{
			get
			{
				return UserToolUtils.GetProductIsStealable(this);
			}
		}

		public bool CanBeReposesed
		{
			get
			{
				return UserToolUtils.GetProductIsReposesable(this);
			}
		}

		public uint ProductSetID
		{
			get
			{
				return UserToolUtils.GetProductSetID(this);
			}
		}

		public uint NumLevels
		{
			get
			{
				return UserToolUtils.GetProductNumLevels(this);
			}
		}

		public uint RoomTypeFlags
		{
			get
			{
				return UserToolUtils.GetProductRoomTypeFlags(this);
			}
		}

		public uint BuyCategoryFlags
		{
			get
			{
				return UserToolUtils.GetProductBuyCategoryFlags(this);
			}
		}

		public ulong BuySubCategoryFlags
		{
			get
			{
				return UserToolUtils.GetProductBuySubCategoryFlags(this);
			}
		}

		public ulong BuySubCategory2Flags
		{
			get
			{
				return UserToolUtils.GetProductBuySubCategory2Flags(this);
			}
		}

		public ulong BuyRoomSubCategoryFlags
		{
			get
			{
				return UserToolUtils.GetProductBuyRoomSubCategoryFlags(this);
			}
		}

		public uint BuildCategoryFlags
		{
			get
			{
				return UserToolUtils.GetProductBuildCategoryFlags(this);
			}
		}

		public eWallFlags WallPlacementFlags
		{
			get
			{
				return (eWallFlags)UserToolUtils.GetWallPlacementFlags(this);
			}
		}

		public bool IsWallObject
		{
			get
			{
				return 0 != (WallPlacementFlags & eWallFlags.kWFOnWall);
			}
		}

		public ePatternType PatternType
		{
			get
			{
				return (ePatternType)UserToolUtils.GetProductPatternType(this);
			}
		}

		public uint PatternSubsort
		{
			get
			{
				return UserToolUtils.GetProductPatternSubsort(this);
			}
		}

		public string ObjectInstanceName
		{
			get
			{
				return UserToolUtils.GetProductObjectInstanceName(this);
			}
		}

		public ResourceKeyContentCategory ContentCategory
		{
			get
			{
				return DownloadContent.GetContentCategory(ProductResourceKey);
			}
		}

		public uint NumPresets
		{
			get
			{
				return UserToolUtils.ProductNumPresets(this);
			}
		}

		public bool HasUserPreset
		{
			get
			{
				return UserToolUtils.ProductHasUserPreset(this);
			}
		}

		public bool IsPagodaRoof
		{
			get
			{
				return UserToolUtils.ProductIsPagodaRoof(this);
			}
		}

		public bool IsAColumn
		{
			get
			{
				return (BuildCategoryFlags & 0x10) != 0;
			}
		}

		public bool CanPetSitUnder
		{
			get
			{
				return !UserToolUtils.GetPetsCannotSitUnder(this);
			}
		}

		public bool CanPetJumpOn
		{
			get
			{
				return !UserToolUtils.GetPetsCannotJumpOn(this);
			}
		}

		public bool CanLargeAnimalUse
		{
			get
			{
				return !UserToolUtils.GetLargeAnimalsCannotUse(this);
			}
		}

		public bool IsBuildableShell
		{
			get
			{
				return UserToolUtils.GetIsBuildableShell(this);
			}
		}

		public bool IsGiftable
		{
			get
			{
				return UserToolUtils.GetIsGiftable(this);
			}
		}

		public bool IsBlueprint
		{
			get
			{
				return (BuildCategoryFlags & 0x10000000) != 0;
			}
		}

		public BuildBuyProduct(uint handle)
		{
			mHandle = handle;
		}

		~BuildBuyProduct()
		{
			Dispose(true);
		}

		public uint GetProductCategory(UserToolUtils.BuildBuyProductType type)
		{
			return UserToolUtils.GetProductCategory(this, type);
		}

		public BuildBuyPreset PresetAtIndex(uint index)
		{
			uint num = UserToolUtils.ProductPresetIdAtIndex(this, index);
			if (num != uint.MaxValue)
			{
				return new BuildBuyPreset(this, num);
			}
			return null;
		}

		public BuildBuyPreset PresetWithId(uint presetId)
		{
			if (presetId != uint.MaxValue)
			{
				return new BuildBuyPreset(this, presetId);
			}
			return null;
		}

		public BuildBuyPreset PresetMatchingString(string presetStr, bool bAllowApproxMatch)
		{
			return PresetWithId(UserToolUtils.GetPresetIdFromProductAndString(mHandle, presetStr, bAllowApproxMatch));
		}

		public bool CheckObjectPlacement(UserToolUtils.BuildBuyProductType checkForType)
		{
			return UserToolUtils.CheckObjectPlacement(this, checkForType);
		}

		public override bool Equals(object obj)
		{
			if (obj == null)
			{
				return false;
			}
			BuildBuyProduct buildBuyProduct = obj as BuildBuyProduct;
			if ((object)buildBuyProduct == null)
			{
				return false;
			}
			return Handle == buildBuyProduct.Handle;
		}

		public override int GetHashCode()
		{
			return (int)Handle;
		}

		public static bool operator ==(BuildBuyProduct a, BuildBuyProduct b)
		{
			if (object.ReferenceEquals(a, b))
			{
				return true;
			}
			if ((object)a == null || (object)b == null)
			{
				return false;
			}
			return a.Handle == b.Handle;
		}

		public static bool operator !=(BuildBuyProduct a, BuildBuyProduct b)
		{
			return !(a == b);
		}

		private void Dispose(bool fromDtor)
		{
			if (mHandle != 0)
			{
				UserToolUtils.DestroyProduct(this);
				mHandle = 0u;
			}
			if (!fromDtor)
			{
				GC.SuppressFinalize(this);
			}
		}

		public int CompareTo(object obj)
		{
			BuildBuyProduct buildBuyProduct = obj as BuildBuyProduct;
			if (buildBuyProduct != null)
			{
				int num = CatalogName.CompareTo(buildBuyProduct.CatalogName);
				if (num != 0)
				{
					return num;
				}
				ResourceKey productResourceKey = ProductResourceKey;
				ResourceKey productResourceKey2 = buildBuyProduct.ProductResourceKey;
				if (productResourceKey == productResourceKey2)
				{
					return 0;
				}
				if (productResourceKey.TypeId != productResourceKey2.TypeId)
				{
					if (productResourceKey.TypeId >= productResourceKey2.TypeId)
					{
						return 1;
					}
					return -1;
				}
				if (productResourceKey.InstanceId != productResourceKey2.InstanceId)
				{
					if (productResourceKey.InstanceId >= productResourceKey2.InstanceId)
					{
						return 1;
					}
					return -1;
				}
				if (productResourceKey.GroupId >= productResourceKey2.GroupId)
				{
					return 1;
				}
				return -1;
			}
			return 0;
		}

		public virtual void Dispose()
		{
			Dispose(false);
		}

		public bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
		{
			resKeyTable.AddKey(ProductResourceKey);
			return true;
		}

		public bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
		{
			return true;
		}

		public bool ExportMetaTags(IPropertyStreamWriter writer)
		{
			if (writer == null)
			{
				return false;
			}
			writer.WriteString(3663119981u, CatalogName);
			writer.WriteString(1918277202u, Description);
			writer.WriteFloat(3159956723u, Price);
			return true;
		}
	}
}
