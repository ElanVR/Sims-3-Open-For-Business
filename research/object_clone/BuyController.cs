using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Xml;
using Sims3.Metadata;
using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.VideoRecording;
using Sims3.UI.CAS;
using Sims3.UI.Controller;
using Sims3.UI.Hud;
using Sims3.UI.InteriorDesigner;
using Sims3.UI.Store;

namespace Sims3.UI;

public class BuyController : Window, ITooltippable
{
	private struct SubCategory
	{
		public string mName;

		public string mLocalizedName;

		public byte mFlagBit;

		public ResourceKey mImageKey;

		public bool mbShowAllItems;
	}

	private struct Category
	{
		public string mName;

		public string mLocalizedName;

		public byte mFlagBit;

		public ResourceKey mImageKey;

		public List<SubCategory> mSubCategoryList;
	}

	private struct Room
	{
		public string mName;

		public string mLocalizedName;

		public byte mFlagBit;

		public ResourceKey mImageKey;
	}

	private struct RoomCatalogButtonInfo
	{
		public string mName;

		public string mLocalizedName;

		public string mLocalizedNameKey;

		public ulong mCombinedMask;

		public List<ulong> mMaskParts;

		public uint mButtonId;

		public Room mRoom;
	}

	private enum RoomType
	{
		FirstRoom = 1,
		LivingRoom = 1,
		DiningRoom = 2,
		Kitchen = 3,
		KidsRoom = 4,
		Bathroom = 5,
		BedRoom = 6,
		Study = 7,
		Outdoors = 8,
		LastRoom = 8
	}

	private enum CatalogType
	{
		None,
		ByCategory,
		ByRoom,
		Inventory,
		Collections,
		StoreNotable
	}

	private struct Catalog
	{
		public CatalogType mCatalogType;

		public string mName;

		public string mLocalizedName;

		public ResourceKey mImageKey;

		public List<string> mCategoryList;

		public List<Room> mRoomList;
	}

	public enum CursorIDs
	{
		CustomCursorStart = 95342848,
		DefaultCursor = 95342848,
		MoveCursor = 95342849,
		PlaceCursor = 95342850,
		RotateCursor = 95342851,
		SellCursor = 95342852,
		SledgehammerCursor = 95342853,
		DesignCursor = 95342854,
		EyeDropperCursor = 95342855,
		CustomCursorEnd = 95342856
	}

	public enum UITrigger : uint
	{
		DesignTool = 39125003u,
		EyedropperTool = 39125014u,
		HandTool = 39125017u,
		OpenLotFloorUp = 71937810u,
		OpenLotFloorDown = 71937828u,
		GotoLiveMode = 38010881u,
		GotoBuildMode = 38010882u,
		GotoInGameStore = 38010885u,
		SledgeTool = 39125004u,
		GridToggle = 39129093u,
		DayNightToggle = 39129094u,
		ToggleVideoRecorder = 39129344u,
		TakeSnapshot = 39129345u,
		TopDownCamToggle = 39129346u,
		DeleteProductFromInventoryWhileDragging = 39129092u
	}

	private enum InventoryDropTrigger : uint
	{
		DropObject = 39129092u
	}

	public class BuyItemTooltip : Tooltip
	{
		private enum TooltipControlIDs : uint
		{
			ItemNameText = 99484672u,
			ItemDescriptionText = 99484673u,
			PriceText = 99484678u,
			BigPriceText = 117147912u,
			AutoSizer = 99484679u
		}

		private const string kLayoutName = "BuyItemTooltip";

		private const string kLayoutNameMoneyOnly = "BuildBuyMoneyTooltip";

		private const int kTooltipWinExportID = 1;

		private const int BOTTOM_GUTTER = 15;

		private const int SIDE_BOTTOM_GUTTER = 30;

		public BuyItemTooltip(string titleText, string descriptionText, float price)
			: base("BuyItemTooltip", 1)
		{
			Text text = mTooltipWindow.GetChildByID(99484672u, recursive: true) as Text;
			text.Caption = titleText;
			Text text2 = mTooltipWindow.GetChildByID(99484673u, recursive: true) as Text;
			text2.Caption = descriptionText;
			mTooltipWindow.GetChildByID(99484678u, recursive: true).Caption = EAText.GetMoneyString((long)price);
			text.AutoSize(vertical: true);
			text2.AutoSize(vertical: true);
			Rect area = mTooltipWindow.Area;
			area.BottomRight = new Vector2(area.BottomRight.x, mTooltipWindow.Parent.ScreenToWindow(text2.Parent.WindowToScreen(text2.Area.BottomRight)).y + 15f);
			mTooltipWindow.Area = area;
		}

		public BuyItemTooltip(string titleText, float price, bool bCanAfford)
			: base("BuildBuyMoneyTooltip", 1)
		{
			Text text = mTooltipWindow.GetChildByID(99484672u, recursive: true) as Text;
			text.Caption = titleText;
			Text text2 = mTooltipWindow.GetChildByID(117147912u, recursive: true) as Text;
			text2.Visible = true;
			text2.Caption = EAText.GetMoneyString((long)price);
			text2.TextColor = new Color(bCanAfford ? 4278231050u : 4290707600u);
			AutosizeBaseController autosizeBaseController = mTooltipWindow.GetChildByID(99484679u, recursive: true) as AutosizeBaseController;
			autosizeBaseController.AutosizeFields();
		}
	}

	private enum ControlID : uint
	{
		WindowSortByRoom = 8192u,
		WindowSortByFunction = 8193u,
		WindowFamilyInventory = 8194u,
		WindowSortByRoomEmpty = 8195u,
		WindowStoreNotable = 8196u,
		ExpandableGridSortByRoom = 8449u,
		ItemGridSortByFunction = 8450u,
		ItemGridSortByFamily = 8451u,
		ExpandableGridStoreNotable = 8452u,
		ButtonFilterSortByRoom = 8705u,
		ButtonFilterSortByFunction = 8706u,
		TabContainerSortByRoom = 8961u,
		TabContainerSortByFunction = 8962u,
		SizeMarkerSortByRoom = 9216u,
		SizeMarkerSortByFunction = 9217u,
		TabContainer = 95163649u,
		CategoryText = 95163650u,
		CatalogGrid = 95163652u,
		BuyPanel = 95163653u,
		CatalogDivider = 95163656u,
		UndoButton = 95163661u,
		RedoButton = 95163662u,
		FilterAllButton = 95163663u,
		ItemThumbnailWindow = 95163904u,
		ItemNameText = 95163905u,
		ItemPriceText = 95163906u,
		MiddlePuckWin = 95163911u,
		CategorySelectionPanel = 115818680u,
		CatalogFirstButton = 95515392u,
		CatalogLastButton = 95515394u,
		CatalogInventoryButton = 95515394u,
		ToolsPuckWin = 115496792u,
		DesignButton = 95881056u,
		HandButton = 95880768u,
		SellButton = 95881000u,
		CloneButton = 95880880u,
		ToggleDayNightButton = 95880896u,
		ToggleIndoorGridButton = 95880912u,
		CollectionButton = 95880913u,
		ToolsPuckNormalBackgroundWin = 117032920u,
		ToolsPuckUndoRedoBackgroundWin = 117032968u,
		ToolsPuckCAStyleBackgroundWin = 117032969u,
		BlueprintButton = 117032970u,
		CategorySelectionButton = 95515393u,
		RoomSelectionButton = 95515392u,
		FamilyInventoryButton = 95515394u,
		CatalogBackButton = 115904816u,
		CatalogSubsetSelectionWin = 115998872u,
		FirstCategoryTypeButton = 115926736u,
		LastCategoryTypeButton = 115926755u,
		ComfortCategoryTypeButton = 115926740u,
		DecorCategoryTypeButton = 115926742u,
		PetsCategoryTypeButton = 115926747u,
		PetsCategoryP2TypeButton = 115926751u,
		ResortCategoryTypeButton = 115926753u,
		ResortCategoryP2TypeButton = 115926754u,
		StagePropsCategoryTypeButton = 115926748u,
		StagePropsCategoryP2TypeButton = 115926752u,
		ToggleCategoryTypeButton = 208529760u,
		MiddlePuckDivider = 116175736u,
		MiddlePuckControlsStartMarker = 116192432u,
		FamilyInventoryInstructionText = 118440160u,
		FamilyInventorySellAllButton = 118440161u,
		FamilyInventorySellButton = 118440162u,
		TotalValueText = 1024u,
		UnfurnishedValueText = 1025u,
		ContentIcon = 35u,
		FeaturedItemBorder = 48u,
		FeaturedItemDownloading = 49u,
		FeaturedItemSaleIcon = 50u,
		ChangingPaintingBorder = 230209760u,
		CollectionParentWindow = 1040u,
		CollectionOnlyBG = 1041u,
		CollectionGrid = 1042u,
		CollectionsOrganizeButton = 1043u,
		CollectionsDeleteButton = 1044u,
		CollectionsEditButton = 1045u,
		CollectionsCatalogWindow = 1056u,
		CollectionsCatalogGrid = 1059u,
		CollectionsFilterButton = 1062u,
		CollectionsDeleteSelectedItemButton = 1063u,
		CollectionsOrganizeContentButton = 1064u,
		CollectionsNewButton = 1065u,
		CollectionsNoCollectionTextWindow = 1066u,
		CatalogProductFilter = 189723984u,
		PetEssentialKidsCategory = 130097264u,
		ShopModeToggleSortByRoom = 230226832u,
		ShopModeToggleSortByFunction = 230226833u,
		ShopModeToggleNotable = 231946624u,
		ShopModeToggleEmpty = 231946864u,
		ShopModeByRoomBorder = 230306240u,
		ShopModeByFunctionBorder = 230307216u,
		ShopModeEmptyBorder = 231946528u,
		ShopModeNotableBorder = 231946192u,
		NewAndNotableButton = 231935088u,
		SimPointsBalanceText = 230381488u,
		BuyMoreSimPointsButton = 230383648u,
		SimPointsWindow = 230384576u
	}

	private enum CollectionGridControlIDs
	{
		ICON_ID = 1,
		TEXT_ID
	}

	private enum PuckControlIDs : uint
	{
		Base = 2413817856u,
		LiveButton = 2413820420u
	}

	private enum CatalogPageState
	{
		None,
		PageOne,
		PageTwo
	}

	private enum SellPanelControlIDs : uint
	{
		Base = 115393648u
	}

	private enum CatalogPreviewPanelControlIDs : uint
	{
		Base = 115487584u,
		ReshowWin = 146252624u
	}

	private class PopulateGridTaskHelper
	{
		public ObjectGuid PopulateGridTaskHandle = ObjectGuid.InvalidObjectGuid;

		public IEnumerable Collection;

		public ResourceKey LayoutKey = ResourceKey.kInvalidResourceKey;

		public PopulateGridTaskHelper()
		{
		}

		public PopulateGridTaskHelper(IEnumerable collection, ResourceKey layoutKey)
		{
			Collection = collection;
			LayoutKey = layoutKey;
		}

		public void Reset()
		{
			if (PopulateGridTaskHandle.IsValid)
			{
				Simulator.DestroyObject(PopulateGridTaskHandle);
				PopulateGridTaskHandle = ObjectGuid.InvalidObjectGuid;
			}
		}
	}

	private struct StoreModeTabData
	{
		public object Tag;

		public string TooltipText;

		public uint SoundGroup;

		public UIImage Icon;

		public Window Panel;

		public bool Selected;

		public StoreModeTabData(TabControl tab)
		{
			Tag = tab.Tag;
			TooltipText = tab.TooltipText;
			SoundGroup = tab.SoundGroup;
			Icon = tab.Icon;
			Panel = tab.Panel;
			Selected = tab.Selected;
		}
	}

	private enum DropInventoryObjectType
	{
		NotAnInventoryObject,
		Parent,
		Child,
		InventoryOrigin,
		InventoryOriginStack
	}

	private const float PREVIEW_PANEL_SHOW_TIME = 0.3f;

	private const float PREVIEW_PANEL_HIDE_TIME = 0.75f;

	private const int kNumberNotableItemsToShow = 18;

	private const float ITEM_CONCISE_WIDTH = 54f;

	private const float kTabWidth = 43f;

	private const float kTabContainerPadding = 30f;

	private const float kZoopDuration = 0.2f;

	private const float kZoopDurationPlusDelta = 0.25f;

	[TunableComment("Set to false if Buy Controller is going to use these tunable values.")]
	[Tunable]
	private static bool kToolTip_Use_ToolTipManager_Defaults;

	[TunableComment("Time before tooltip show up.")]
	[Tunable]
	private static float kToolTip_BuyController_StartTime;

	[TunableComment("Timeout time, when tooltip will go away. Set to -1 if tooltip should always display when on")]
	[Tunable]
	private static float kToolTip_BuyController_TimeoutTime;

	[TunableComment("Transition Time when to use start time after rolling off another tooltip item. Set to -1 if transition time will use Tooltip Manager Default")]
	[Tunable]
	private static float kToolTip_BuyController_TransitionTime;

	[Tunable]
	[TunableComment("Zoom Tick amount.")]
	internal static int kZoomIncrement;

	[TunableComment("Pitch Tick amount.")]
	[Tunable]
	internal static int kPitchIncrement;

	[Tunable]
	[TunableComment("Yaw Tick amount.")]
	internal static int kYawIncrement;

	[Tunable]
	[TunableComment("Time to determine a click (in seconds).")]
	internal static float kClickTime;

	[Tunable]
	[TunableComment("Camera Lerp time on click (in seconds)")]
	internal static float kLerpTime;

	private PuckController mPuckController;

	private BBSellPanelController mSellPanelController;

	private BBCatalogPreviewPanelController mCatalogPreviewController;

	private WindowBase mCatalogPreviewPanelReshowWin;

	private Rect mOriginalCatalogPreviewPanelReshowWinArea;

	private WindowBase mWindowSortByRoom;

	private WindowBase mWindowSortByRoomEmpty;

	private WindowBase mWindowSortByFunction;

	private WindowBase mWindowFamilyInventory;

	private WindowBase mWindowStoreNotable;

	private Window mCollectionWindow;

	private ItemGrid mCollectionGrid;

	private Window mCollectionBackgroundWindow;

	private Button mOrganizeCollectionsButton;

	private Button mDeleteCollectionButton;

	private Button mEditCollectionButton;

	private Window mCollectionCatalogWindow;

	private ExpandableCatalogGrid mGridCollection;

	private Button mDeleteItemFromCollectionButton;

	private Button mOrganizeCollectionItemsButton;

	private Button mButtonFilterCollection;

	private WindowBase mNoCollectionWindow;

	private ExpandableCatalogGrid mGridSortByRoom;

	private ExpandableCatalogGrid mGridSortByFunction;

	private ExpandableCatalogGrid mGridInventory;

	private ExpandableCatalogGrid mGridStoreNotable;

	private ItemGrid mGridDebug;

	private Button mButtonFilterSortByRoom;

	private Button mButtonFilterSortByFunction;

	private CatalogProductFilter mCatalogProductFilter;

	private Button mButtonShopModeSortByRoom;

	private Button mButtonShopModeSortByFunction;

	private Button mButtonShopModeNotable;

	private Button mButtonShopModeEmpty;

	private Window mShopModeByRoomBorder;

	private Window mShopModeByFunctionBorder;

	private Window mShopModeNotableBorder;

	private Window mShopModeEmptyBorder;

	private Text mSimPointBalance;

	private Button mBuySimPointsButton;

	private Window mSimPointsWindow;

	private TabContainer mTabContainerSortByRoom;

	private TabContainer mTabContainerSortByFunction;

	private WindowBase mFamilyInventoryDragDropWindow;

	private TabContainer mTabContainer;

	private ItemGrid mCatalogGrid;

	private ExpandableCatalogGrid mExpandableCatalogGrid;

	private Text mFamilyInventoryInstructionText;

	private Button mFamilyInventorySellAllButton;

	private Button mFamilyInventorySellButton;

	private Rect mOriginalCatalogGridArea;

	private IBuyModel mBuyModel;

	private Button mFilterAllButton;

	private Button mUndoButton;

	private Button mRedoButton;

	private Text mTotalValueText;

	private Text mUnfurnishedValueText;

	private bool mbUseBackButton;

	private bool mbHandtoolResetEnabled = true;

	private EventArgs mOptionalInitArgs;

	private bool mClearGridSelectionOnDelete = true;

	private readonly Vector2 GRID_CATEGORY_CONCISE_DIMENSIONS = new Vector2(9f, 2f);

	private readonly Vector2 GRID_ROOM_CONCISE_DIMENSIONS = new Vector2(9f, 2f);

	private readonly Vector2 GRID_INVENTORY_CONCISE_DIMENSIONS = new Vector2(9f, 2f);

	private readonly uint SCROLL_BAR_WIDTH = 17u;

	private readonly uint PUCK_EXTRA = 30u;

	private readonly uint PUCK_EXTRA_INVENTORY = 50u;

	private readonly uint MIDDLE_PUCK_MIN_SIZE = 400u;

	private readonly uint MIDDLE_PUCK_PADDING = 12u;

	private readonly uint ROOM_CATEGORY_ALL = uint.MaxValue;

	private readonly uint BUILD_CATEGORY_ALL = 4026531839u;

	private readonly uint BUY_CATEGORY_ALL = 3221225471u;

	private readonly ulong BUY_SUBCATEGORY_ALL = ulong.MaxValue;

	private readonly ulong BUY_SUBCATEGORY2_ALL = ulong.MaxValue;

	private readonly ulong BUY_ROOM_SUBCATEGORY_ALL = ulong.MaxValue;

	private readonly byte BUY_SUBCATEGORY_HIGHEST_BIT = 63;

	private CatalogPageState mCatalogPageState;

	private uint[] mCatalogueExceptions = new uint[3] { 115926747u, 115926748u, 115926753u };

	private CatalogType mCurrCatalogType;

	private Window mToolsPuckWin;

	private Window mToolsPuckNormalBackgroundWin;

	private Window mToolsPuckUndoRedoBackgroundWin;

	private Window mToolsPuckCAStyleBackgroundWin;

	private Button mDesignButton;

	private Button mHandButton;

	private Button mSellButton;

	private Button mCloneButton;

	private Button mDayNightToggleButton;

	private Button mIndoorGridToggleButton;

	private Button mCollectionButton;

	private Window mCatalogDivider;

	private Window mCategorySelectionPanel;

	private Window mMiddlePuckWin;

	private Window mCatalogSubsetSelectionWin;

	private Window mMiddlePuckDivider;

	private Window mMiddlePuckControlsStartMarker;

	private Button mCatalogCategoryModeButton;

	private Button mCatalogRoomModeButton;

	private Button mCatalogInventoryModeButton;

	private Button mCatalogStoreNotableModeButton;

	private static Layout sLayout;

	private static BuyController sController;

	private static List<Category> sCategoryList;

	private static List<Catalog> sCatalogList;

	private static Dictionary<uint, RoomCatalogButtonInfo> mRoomCatalogButtonInfoDict;

	private static bool sBuyDebug;

	internal static bool sbShowDebugAssetNames;

	private uint mCurrCategoryFilter;

	private ulong mCurrSubCategoryFilter;

	private ulong mCurrSubCategory2Filter;

	private ulong mCurrRoomSubCategoryFilter;

	private List<ulong> mCurrRoomSubCategoryFilterParts;

	private uint mCurrRoomFilter;

	private uint mRoomCategoryFlagsToExclude;

	private Button mCurrSelectedByRoomButton;

	private bool mbInSimlessBuildMode = true;

	private bool mbNoCharge;

	public int CollectionIndex;

	public ulong CollectionId;

	private bool mbTriggersCallbackConnected;

	private static ulong mLotId;

	private IHudModel mHudModel;

	private bool mbFilter;

	private float mDefaultSortByRoomWidth;

	private uint mDefaultSortByRoomGridColumns;

	private float mDefaultSortByFunctionWidth;

	private uint mDefaultSortByFunctionGridColumns;

	private float mDefaultInventoryWidth;

	private uint mDefaultInventoryGridColumns;

	private float mDefaultCollectionsWidth;

	private uint mDefaultCollectionsGridColumns;

	private float mDefaultStoreNotableWidth;

	private uint mDefaultStoreNotableGridColumns;

	private IInventory mFamilyInventory;

	private bool mbBuyModeHandToolEventsRegistered;

	private bool mbInventoryEventsRegistered;

	private InventoryItemWin mClickedItemWin;

	private InventoryItemWin mLastHighlightedItemWin;

	private InventoryItemWin mLastDragHighlightedWin;

	private bool mbLastDragCanStack;

	private InventoryItemWin.InsertionType mInsertionType;

	private bool mbDragging;

	private SceneMgrWindow mLiveDragHelper;

	private InventoryPanel.InventoryDragInfo mDragInfo;

	private InventoryItemWin mZoopWindow;

	private static readonly ResourceKey kBuyCatalogItemKey;

	private static readonly ResourceKey kBuildCatalogPatternItemKey;

	private List<WindowBase> mBuyCatalogGridItemCache = new List<WindowBase>();

	private List<WindowBase> mBuildCatalogPatternGridItemCache = new List<WindowBase>();

	private PopulateGridTaskHelper mPopulateGridTaskHelper;

	private float mPreDesignZoom;

	private bool mbCompositorActive;

	private bool mbCompositorSaveMiddlePuckVisibility;

	private int mLastItemPlaced = -1;

	private List<object> mFailedAutoPlaceProducts;

	private StyledNotification mManualAutoPlaceNotification;

	private ObjectGuid mManualPlaceTask = ObjectGuid.InvalidObjectGuid;

	private ObjectGuid mManualAutoPlaceTask = ObjectGuid.InvalidObjectGuid;

	private bool mIsEp6RestrictionEnabled;

	public bool mIsBuildModeAllowed = true;

	public bool mIsBuyModeAllowed = true;

	private uint mNumObjectsInGrid;

	private static Comparison<object> FSIComparer;

	private static bool changingShopMode;

	private CommandHandler mShowAssetNamesHandler;

	[CompilerGenerated]
	private static Comparison<object> <>9__CachedAnonymousMethodDelegate1;

	public static bool Active => sController != null;

	public static bool IsSimless
	{
		get
		{
			if (sController != null)
			{
				return sController.mbInSimlessBuildMode;
			}
			return false;
		}
	}

	public static event VoidEventHandler EnterDesignMode;

	public static event VoidEventHandler ExitDesignMode;

	ulong ITooltippable.ShouldShowTooltip(Vector2 mousePosition, WindowBase mousedOverWindow)
	{
		ItemGridCellItem cellItem = default(ItemGridCellItem);
		if (mCatalogGrid != null && mCatalogGrid.Visible && mCatalogGrid.GetItemAtPosition(mCatalogGrid.ScreenToWindow(base.Parent.WindowToScreen(mousePosition)), ref cellItem))
		{
			BuildBuyProduct buildBuyProduct = cellItem.mTag as BuildBuyProduct;
			if (buildBuyProduct != null)
			{
				return buildBuyProduct.ProductResourceKey.InstanceId;
			}
			if (cellItem.mTag is BuildBuyPreset buildBuyPreset && buildBuyPreset.Product != null)
			{
				return buildBuyPreset.Product.ProductResourceKey.InstanceId;
			}
			if (cellItem.mTag is IInventoryItemStack)
			{
				return cellItem.mWin.InstanceID;
			}
			if (cellItem.mTag is IFeaturedStoreItem featuredStoreItem)
			{
				return featuredStoreItem.InstanceID;
			}
			if (cellItem.mTag is IBBCollectionData iBBCollectionData)
			{
				return iBBCollectionData.CollectionId;
			}
		}
		return 0uL;
	}

	Tooltip ITooltippable.CreateTooltip(Vector2 mousePosition, WindowBase mousedOverWindow, ref Vector2 tooltipPosition)
	{
		ItemGridCellItem cellItem = default(ItemGridCellItem);
		if (mCatalogGrid.GetItemAtPosition(mCatalogGrid.ScreenToWindow(base.Parent.WindowToScreen(mousePosition)), ref cellItem))
		{
			BuildBuyProduct buildBuyProduct = cellItem.mTag as BuildBuyProduct;
			if (buildBuyProduct == null && cellItem.mTag is BuildBuyPreset buildBuyPreset)
			{
				buildBuyProduct = buildBuyPreset.Product;
			}
			Tooltip tooltip = null;
			if (buildBuyProduct != null)
			{
				tooltip = ((mCurrCatalogType == CatalogType.Inventory) ? new BuyItemTooltip(Responder.Instance.LocalizationModel.FillInTokens(false, buildBuyProduct.CatalogName), buildBuyProduct.Description, buildBuyProduct.Price) : ((!sbShowDebugAssetNames || string.IsNullOrEmpty(buildBuyProduct.ObjectInstanceName)) ? new BuyItemTooltip(Responder.Instance.LocalizationModel.FillInTokens(false, buildBuyProduct.CatalogName), buildBuyProduct.Price, cellItem.mWin.ShadeColor.ARGB == uint.MaxValue) : new BuyItemTooltip(buildBuyProduct.ObjectInstanceName, buildBuyProduct.Price, cellItem.mWin.ShadeColor.ARGB == uint.MaxValue)));
			}
			else if (cellItem.mTag is IInventoryItemStack { Count: >0 } inventoryItemStack)
			{
				tooltip = Responder.Instance.HudModel.GetTooltipForInventoryItem(mousePosition, mousedOverWindow, inventoryItemStack.TopObject, ref tooltipPosition);
			}
			else if (cellItem.mTag is IFeaturedStoreItem storeItem)
			{
				tooltip = new FeaturedStoreItemTooltip(storeItem);
			}
			else if (cellItem.mTag is IBBCollectionData collectionData)
			{
				tooltip = new CollectionsSetTooltip(collectionData);
			}
			if (tooltip != null)
			{
				float y = mCatalogGrid.WindowToScreen(new Vector2(0f, 0f)).y;
				Vector2 vector = tooltip.TooltipWindow.Parent.ScreenToWindow(tooltipPosition + TooltipManager.TOOLTIP_OFFSET) - new Vector2(0f, tooltip.TooltipWindow.Area.Height);
				Vector2 topLeft = UIManager.GetUITopWindow().Parent.WindowToScreen(UIManager.GetUITopWindow().Area.TopLeft);
				Vector2 bottomRight = UIManager.GetUITopWindow().Parent.WindowToScreen(UIManager.GetUITopWindow().Area.BottomRight);
				bottomRight.y = y;
				Rect rect = new Rect(topLeft, bottomRight);
				Vector2 topLeft2 = tooltip.TooltipWindow.Parent.WindowToScreen(vector);
				Vector2 bottomRight2 = tooltip.TooltipWindow.Parent.WindowToScreen(vector + new Vector2(tooltip.TooltipWindow.Area.Width, tooltip.TooltipWindow.Area.Height));
				Rect rect2 = new Rect(topLeft2, bottomRight2);
				Vector2 topLeft3 = rect2.TopLeft;
				if (rect2.BottomRight.x > rect.BottomRight.x)
				{
					topLeft3.x = rect2.TopLeft.x - (rect2.BottomRight.x - rect.BottomRight.x);
				}
				if (rect2.TopLeft.y < rect.TopLeft.y)
				{
					topLeft3.y = rect.TopLeft.y;
				}
				if (rect2.BottomRight.y > rect.BottomRight.y)
				{
					topLeft3.y = rect2.TopLeft.y - (rect2.BottomRight.y - rect.BottomRight.y);
				}
				tooltipPosition = topLeft3;
				return tooltip;
			}
		}
		return null;
	}

	void ITooltippable.NotifyTooltipHidden()
	{
		ItemGridCellItem cellItem = default(ItemGridCellItem);
		if (mCatalogGrid.GetItemAtPosition(mCatalogGrid.ScreenToWindow(UIManager.GetCursorPosition()), ref cellItem) && cellItem.mTag is IInventoryItemStack { Count: >0 } inventoryItemStack)
		{
			Responder.Instance.HudModel.NotifyTooltipHidden(inventoryItemStack.TopObject);
		}
	}

	bool ITooltippable.UseDefaultTiming(ref float startTime, ref float timeoutTime, ref float transitionTime)
	{
		if (!kToolTip_Use_ToolTipManager_Defaults)
		{
			startTime = kToolTip_BuyController_StartTime;
			timeoutTime = kToolTip_BuyController_TimeoutTime;
			transitionTime = kToolTip_BuyController_TransitionTime;
		}
		return kToolTip_Use_ToolTipManager_Defaults;
	}

	public static bool Load(ulong lotId)
	{
		mLotId = lotId;
		ResourceKey resKey = ResourceKey.CreateUILayoutKey("Buy", 0u);
		sLayout = UIManager.LoadLayoutAndAddToWindow(resKey, UICategory.BuildBuy);
		if (sLayout != null)
		{
			TutorialControlMask.ShowBuy();
			TutorialBubbleDialog.HideArrow();
			sController = sLayout.GetWindowByExportID(1) as BuyController;
			if (sController != null)
			{
				return true;
			}
			sLayout.Shutdown();
			sLayout.Dispose();
			sLayout = null;
		}
		return false;
	}

	public static void Unload()
	{
		TutorialBubbleDialog.ShowDelayedArrow();
		TutorialControlMask.ShowLive();
		sController = null;
		if (sLayout != null)
		{
			sLayout.Shutdown();
			sLayout.Dispose();
			sLayout = null;
		}
	}

	public static void Show()
	{
		WindowBase uITopWindow = UIManager.GetUITopWindow();
		if (uITopWindow != null)
		{
			WindowBase childByID = uITopWindow.GetChildByID(57857284u, recursive: true);
			WindowBase childByID2 = uITopWindow.GetChildByID(57857297u, recursive: true);
			childByID.Visible = true;
			childByID2.Visible = true;
		}
		if (sController != null)
		{
			sController.Visible = true;
		}
	}

	public static void Hide()
	{
		if (sController != null)
		{
			sController.Visible = false;
		}
	}

	public static void ProcessOptionalSetupArg(EventArgs optionalArgs)
	{
		if (sController != null && optionalArgs != null)
		{
			sController.mOptionalInitArgs = optionalArgs;
		}
	}

	public static void BuyDebug(bool bEnabled)
	{
		sBuyDebug = bEnabled;
		if (sController != null)
		{
			sController.ShowDebugItems(sBuyDebug);
		}
		World.EnableBuyDebugMode(sBuyDebug);
	}

	public static bool IsBuyDebugEnabled()
	{
		return sBuyDebug;
	}

	public static void ShowHouseholdFundsChanged(int oldFunds, int newFunds)
	{
		if (sController != null && sController.mPuckController != null)
		{
			sController.mPuckController.ShowHouseholdFundsChanged(oldFunds, newFunds);
		}
	}

	public static ulong CollectionID()
	{
		if (sController != null)
		{
			return sController.CollectionId;
		}
		return 0uL;
	}

	public BuyController(uint winHandle)
		: base(winHandle)
	{
		mHudModel = HudController.Instance.Model;
		mPuckController = new PuckController();
		mSellPanelController = new BBSellPanelController();
		mCatalogPreviewController = new BBCatalogPreviewPanelController();
	}

	static BuyController()
	{
		kToolTip_Use_ToolTipManager_Defaults = true;
		kToolTip_BuyController_StartTime = 1.5f;
		kToolTip_BuyController_TimeoutTime = 15f;
		kToolTip_BuyController_TransitionTime = -1f;
		kZoomIncrement = 10;
		kPitchIncrement = 10;
		kYawIncrement = 45;
		kClickTime = 0.3f;
		kLerpTime = 0.5f;
		sLayout = null;
		sController = null;
		mRoomCatalogButtonInfoDict = null;
		sBuyDebug = false;
		sbShowDebugAssetNames = false;
		mLotId = 0uL;
		kBuyCatalogItemKey = ResourceKey.CreateUILayoutKey("BuyCatalogItem", 0u);
		kBuildCatalogPatternItemKey = ResourceKey.CreateUILayoutKey("BuildCatalogPatternItem", 0u);
		FSIComparer = (object obj1, object obj2) => (obj1 is IFeaturedStoreItem featuredStoreItem) ? ((!(obj2 is IFeaturedStoreItem { Score: var score })) ? 1 : score.CompareTo(featuredStoreItem.Score)) : (-1);
		changingShopMode = false;
		LoadCategoryXML();
	}

	public override void Init()
	{
		mBuyModel = Responder.Instance.BuyModel;
		InitBuyPuck();
		mbHandtoolResetEnabled = true;
		base.FocusAcquired += OnFocusChange;
		base.FocusLost += OnFocusChange;
		base.AreaChange += OnAreaChange;
		CameraController.OnCameraControllerSwitchCallback += OnCameraControllerSwitch;
		UIManager.NewContentInstalled += OnNewContentInstalled;
		Responder.Instance.StoreUI.OnFeaturedItemRemoveError += OnFeaturedItemRemoveErrorHandler;
		if (mBuyModel.IsCommunityLot(mLotId))
		{
			mRoomCategoryFlagsToExclude = 1024u;
		}
		else
		{
			mRoomCategoryFlagsToExclude = 512u;
		}
		mbCompositorActive = false;
		mbCompositorSaveMiddlePuckVisibility = true;
		mWindowSortByRoom = GetChildByID(8192u, recursive: true);
		mWindowSortByFunction = GetChildByID(8193u, recursive: true);
		mWindowFamilyInventory = GetChildByID(8194u, recursive: true);
		mWindowSortByRoomEmpty = GetChildByID(8195u, recursive: true);
		mWindowStoreNotable = GetChildByID(8196u, recursive: true);
		mCollectionWindow = GetChildByID(1040u, recursive: true) as Window;
		mCollectionGrid = GetChildByID(1042u, recursive: true) as ItemGrid;
		mCollectionGrid.ItemClicked += OnCollectionGridItemClick;
		mNoCollectionWindow = GetChildByID(1066u, recursive: true);
		mCollectionBackgroundWindow = GetChildByID(1041u, recursive: true) as Window;
		mOrganizeCollectionsButton = GetChildByID(1043u, recursive: true) as Button;
		mOrganizeCollectionsButton.Click += OnOrganizeCollectionsClick;
		mDeleteCollectionButton = GetChildByID(1044u, recursive: true) as Button;
		mDeleteCollectionButton.Click += OnDeleteCollectionClick;
		mEditCollectionButton = GetChildByID(1045u, recursive: true) as Button;
		mEditCollectionButton.Click += OnEditCollectionClick;
		Button button = GetChildByID(1065u, recursive: true) as Button;
		button.Click += OnNewCollectionClick;
		mCollectionCatalogWindow = GetChildByID(1056u, recursive: true) as Window;
		mGridCollection = GetChildByID(1059u, recursive: true) as ExpandableCatalogGrid;
		if (mGridCollection != null)
		{
			mGridCollection.Grid.ItemClicked += OnCatalogGridSelect;
		}
		mDeleteItemFromCollectionButton = GetChildByID(1063u, recursive: true) as Button;
		mDeleteItemFromCollectionButton.Click += OnDeleteItemFromCollectionClick;
		mOrganizeCollectionItemsButton = GetChildByID(1064u, recursive: true) as Button;
		mOrganizeCollectionItemsButton.Click += OnOrganizeCollectionItemsClick;
		mGridSortByRoom = GetChildByID(8449u, recursive: true) as ExpandableCatalogGrid;
		mGridSortByRoom.Grid.ItemClicked += OnCatalogGridSelect;
		mGridSortByFunction = GetChildByID(8450u, recursive: true) as ExpandableCatalogGrid;
		mGridSortByFunction.Grid.ItemClicked += OnCatalogGridSelect;
		mGridInventory = GetChildByID(8451u, recursive: true) as ExpandableCatalogGrid;
		mGridInventory.Grid.ItemClicked += OnCatalogGridSelect;
		mGridStoreNotable = GetChildByID(8452u, recursive: true) as ExpandableCatalogGrid;
		mGridStoreNotable.Grid.ItemClicked += OnCatalogGridSelect;
		mDefaultSortByRoomWidth = mWindowSortByRoom.Area.Width;
		mDefaultSortByRoomGridColumns = mGridSortByRoom.Grid.VisibleColumns;
		mDefaultSortByFunctionWidth = mWindowSortByFunction.Area.Width;
		mDefaultSortByFunctionGridColumns = mGridSortByFunction.VisibleColumns;
		mDefaultInventoryWidth = mWindowFamilyInventory.Area.Width;
		mDefaultInventoryGridColumns = mGridInventory.VisibleColumns;
		mDefaultCollectionsWidth = mCollectionCatalogWindow.Area.Width;
		mDefaultCollectionsGridColumns = mGridCollection.VisibleColumns;
		mDefaultStoreNotableWidth = mWindowStoreNotable.Area.Width;
		mDefaultStoreNotableGridColumns = mGridStoreNotable.VisibleColumns;
		mButtonFilterSortByRoom = GetChildByID(8705u, recursive: true) as Button;
		mButtonFilterSortByRoom.Click += OnFilterButtonClick;
		mButtonFilterSortByFunction = GetChildByID(8706u, recursive: true) as Button;
		mButtonFilterSortByFunction.Click += OnFilterButtonClick;
		mButtonFilterCollection = GetChildByID(1062u, recursive: true) as Button;
		mButtonFilterCollection.Click += OnFilterButtonClick;
		mCatalogProductFilter = mButtonFilterSortByFunction.GetChildByID(189723984u, recursive: true) as CatalogProductFilter;
		mCatalogProductFilter.FiltersChanged += CatalogProductFilterChanged;
		mButtonShopModeSortByRoom = GetChildByID(230226832u, recursive: true) as Button;
		mButtonShopModeSortByRoom.Click += OnShopModeButtonClick;
		mButtonShopModeSortByFunction = GetChildByID(230226833u, recursive: true) as Button;
		mButtonShopModeSortByFunction.Click += OnShopModeButtonClick;
		mButtonShopModeNotable = GetChildByID(231946624u, recursive: true) as Button;
		mButtonShopModeNotable.Click += OnShopModeButtonClick;
		mButtonShopModeEmpty = GetChildByID(231946864u, recursive: true) as Button;
		mButtonShopModeEmpty.Click += OnShopModeButtonClick;
		if (OnlineFeatures.IsSims3ServiceUnreachable())
		{
			mButtonShopModeSortByRoom.Enabled = false;
			mButtonShopModeSortByRoom.Visible = false;
			mButtonShopModeSortByFunction.Enabled = false;
			mButtonShopModeSortByFunction.Visible = false;
			mButtonShopModeNotable.Enabled = false;
			mButtonShopModeNotable.Visible = false;
			mButtonShopModeEmpty.Enabled = false;
			mButtonShopModeEmpty.Visible = false;
		}
		mShopModeByFunctionBorder = GetChildByID(230307216u, recursive: true) as Window;
		mShopModeByRoomBorder = GetChildByID(230306240u, recursive: true) as Window;
		mShopModeEmptyBorder = GetChildByID(231946528u, recursive: true) as Window;
		mShopModeNotableBorder = GetChildByID(231946192u, recursive: true) as Window;
		mSimPointBalance = GetChildByID(230381488u, recursive: true) as Text;
		mSimPointBalance.Caption = UserToolUtils.GetSimPointBalance().ToString();
		mSimPointsWindow = GetChildByID(230384576u, recursive: true) as Window;
		mBuySimPointsButton = GetChildByID(230383648u, recursive: true) as Button;
		mBuySimPointsButton.Click += OnBuySimPointsClicked;
		mBuySimPointsButton.FocusAcquired += OnBuyButtonFocusAcquired;
		mBuySimPointsButton.FocusLost += OnBuyButtonFocusLost;
		mTabContainerSortByRoom = GetChildByID(8961u, recursive: true) as TabContainer;
		mTabContainerSortByRoom.TabSelect += OnTabSelect;
		mTabContainerSortByFunction = GetChildByID(8962u, recursive: true) as TabContainer;
		mTabContainerSortByFunction.TabSelect += OnTabSelect;
		mFamilyInventoryDragDropWindow = mGridInventory;
		mCatalogDivider = GetChildByID(95163656u, recursive: true) as Window;
		mMiddlePuckWin = GetChildByID(95163911u, recursive: true) as Window;
		mMiddlePuckDivider = GetChildByID(116175736u, recursive: true) as Window;
		mMiddlePuckControlsStartMarker = GetChildByID(116192432u, recursive: true) as Window;
		mCatalogSubsetSelectionWin = GetChildByID(115998872u, recursive: true) as Window;
		mCategorySelectionPanel = GetChildByID(115818680u, recursive: true) as Window;
		if (mCategorySelectionPanel != null)
		{
			uint num = 0u;
			WindowBase childByIndex = mCategorySelectionPanel.GetChildByIndex(num);
			while (childByIndex != null)
			{
				Button button2 = childByIndex as Button;
				if (button2 != null)
				{
					button2.Click += OnCategoryButtonClick;
				}
				childByIndex = mCategorySelectionPanel.GetChildByIndex(++num);
			}
		}
		if (sBuyDebug)
		{
			button = mCategorySelectionPanel.GetChildByID(115926755u, recursive: true) as Button;
			button.Visible = true;
		}
		int num2 = 0;
		if (!GameUtils.IsInstalled(ProductVersion.EP5))
		{
			button = mCategorySelectionPanel.GetChildByID(115926747u, recursive: true) as Button;
			button.Visible = false;
			button = GetChildByID(130097264u, recursive: true) as Button;
			button.Visible = false;
		}
		else
		{
			button = mCategorySelectionPanel.GetChildByID(115926747u, recursive: true) as Button;
			button.Visible = true;
			button = GetChildByID(130097264u, recursive: true) as Button;
			button.Visible = true;
			num2++;
		}
		if (!GameUtils.IsInstalled(ProductVersion.EP6))
		{
			button = mCategorySelectionPanel.GetChildByID(115926748u, recursive: true) as Button;
			button.Visible = false;
		}
		else
		{
			button = mCategorySelectionPanel.GetChildByID(115926748u, recursive: true) as Button;
			button.Visible = true;
			num2++;
		}
		if (!GameUtils.IsInstalled(ProductVersion.EP10))
		{
			button = mCategorySelectionPanel.GetChildByID(115926753u, recursive: true) as Button;
			button.Visible = false;
		}
		else
		{
			button = mCategorySelectionPanel.GetChildByID(115926753u, recursive: true) as Button;
			if (!mBuyModel.IsResort(mLotId))
			{
				button.Visible = false;
			}
			else
			{
				button.Visible = true;
				num2++;
			}
		}
		if (num2 > 1)
		{
			InitPagination();
		}
		mFilterAllButton = GetChildByID(95163663u, recursive: true) as Button;
		if (mFilterAllButton != null)
		{
			mFilterAllButton.Click += OnAllButtonClick;
		}
		mToolsPuckWin = GetChildByID(115496792u, recursive: true) as Window;
		mToolsPuckCAStyleBackgroundWin = GetChildByID(117032969u, recursive: true) as Window;
		if (mToolsPuckWin != null)
		{
			mToolsPuckNormalBackgroundWin = mToolsPuckWin.GetChildByID(117032920u, recursive: true) as Window;
			mToolsPuckUndoRedoBackgroundWin = mToolsPuckWin.GetChildByID(117032968u, recursive: true) as Window;
			mDesignButton = mToolsPuckWin.GetChildByID(95881056u, recursive: true) as Button;
			if (mDesignButton != null)
			{
				mDesignButton.Click += OnDesignTool;
			}
			mHandButton = mToolsPuckWin.GetChildByID(95880768u, recursive: true) as Button;
			if (mHandButton != null)
			{
				mHandButton.Click += OnHandTool;
			}
			mSellButton = mToolsPuckWin.GetChildByID(95881000u, recursive: true) as Button;
			if (mSellButton != null)
			{
				mSellButton.Click += OnSellTool;
			}
			mCloneButton = mToolsPuckWin.GetChildByID(95880880u, recursive: true) as Button;
			if (mCloneButton != null)
			{
				mCloneButton.Click += OnCloneTool;
			}
			mDayNightToggleButton = mToolsPuckWin.GetChildByID(95880896u, recursive: true) as Button;
			if (mDayNightToggleButton != null)
			{
				mDayNightToggleButton.Click += OnDayNightToggleClick;
				mDayNightToggleButton.Selected = mHudModel.BuildBuyDayNightMode == BuildBuyDayNightMode.Flipped;
			}
			mIndoorGridToggleButton = mToolsPuckWin.GetChildByID(95880912u, recursive: true) as Button;
			if (mIndoorGridToggleButton != null)
			{
				mIndoorGridToggleButton.Click += OnIndoorGridToggleClick;
				mIndoorGridToggleButton.Selected = mHudModel.FloorGridMode != FloorGridMode.Normal;
			}
			button = mToolsPuckWin.GetChildByID(117032970u, recursive: true) as Button;
			if (button != null)
			{
				if (mIsEp6RestrictionEnabled || Responder.Instance.BuildModel.InteriorDesignerModel != null)
				{
					button.Enabled = false;
				}
				button.Click += OnBlueprintToggleClick;
			}
		}
		mGridDebug = GetChildByID(95163652u, recursive: true) as ItemGrid;
		if (mGridDebug != null)
		{
			mExpandableCatalogGrid = null;
			mCatalogGrid = mGridDebug;
			mCatalogGrid.ItemClicked += OnCatalogGridSelect;
			mCatalogGrid.VisibleColumns = (uint)GRID_ROOM_CONCISE_DIMENSIONS.x;
			mCatalogGrid.VisibleRows = (uint)GRID_ROOM_CONCISE_DIMENSIONS.y;
			mCatalogGrid.Visible = false;
			mOriginalCatalogGridArea = mCatalogGrid.Area;
		}
		mFamilyInventoryInstructionText = mWindowFamilyInventory.GetChildByID(118440160u, recursive: true) as Text;
		mFamilyInventorySellAllButton = mWindowFamilyInventory.GetChildByID(118440161u, recursive: true) as Button;
		if (mFamilyInventorySellAllButton != null)
		{
			mFamilyInventorySellAllButton.Click += OnSellAllButtonClicked;
		}
		mFamilyInventorySellButton = mWindowFamilyInventory.GetChildByID(118440162u, recursive: true) as Button;
		if (mFamilyInventorySellButton != null)
		{
			mFamilyInventorySellButton.DragEnter += OnInventorySellButtonDragEnter;
			mFamilyInventorySellButton.DragDrop += OnInventorySellButtonDragDrop;
		}
		mCatalogCategoryModeButton = GetChildByID(95515393u, recursive: true) as Button;
		if (mCatalogCategoryModeButton != null)
		{
			mCatalogCategoryModeButton.Click += OnCatalogButtonClick;
		}
		mCatalogRoomModeButton = GetChildByID(95515392u, recursive: true) as Button;
		if (mCatalogRoomModeButton != null)
		{
			mCatalogRoomModeButton.Click += OnCatalogButtonClick;
		}
		mCatalogInventoryModeButton = GetChildByID(95515394u, recursive: true) as Button;
		if (mCatalogInventoryModeButton != null)
		{
			mCatalogInventoryModeButton.Click += OnCatalogButtonClick;
		}
		mCollectionButton = GetChildByID(95880913u, recursive: true) as Button;
		if (mCollectionButton != null)
		{
			mCollectionButton.Click += OnCatalogButtonClick;
			mCollectionButton.Selected = false;
		}
		UserToolUtils.OnCollectionChanged += UserToolUtils_OnCollectionChanged;
		mCatalogStoreNotableModeButton = GetChildByID(231935088u, recursive: true) as Button;
		if (mCatalogStoreNotableModeButton != null)
		{
			mCatalogStoreNotableModeButton.Click += OnCatalogButtonClick;
		}
		Button button3 = GetChildByID(115904816u, recursive: true) as Button;
		if (button3 != null)
		{
			button3.Click += OnCatalogBackButtonClick;
		}
		mUndoButton = GetChildByID(95163661u, recursive: true) as Button;
		mUndoButton.Click += OnUndoButtonClick;
		mRedoButton = GetChildByID(95163662u, recursive: true) as Button;
		mRedoButton.Click += OnRedoButtonClick;
		mTotalValueText = GetChildByID(1024u, recursive: true) as Text;
		mUnfurnishedValueText = GetChildByID(1025u, recursive: true) as Text;
		mTotalValueText.Caption = EAText.GetMoneyString(World.GetLotWorth(mLotId));
		mUnfurnishedValueText.Caption = EAText.GetMoneyString(World.GetUnfurnishedLotWorth(mLotId));
		if (mRoomCatalogButtonInfoDict != null)
		{
			Dictionary<uint, RoomCatalogButtonInfo>.Enumerator enumerator = mRoomCatalogButtonInfoDict.GetEnumerator();
			while (enumerator.MoveNext())
			{
				KeyValuePair<uint, RoomCatalogButtonInfo> current = enumerator.Current;
				RoomCatalogButtonInfo value = current.Value;
				Button button4 = GetChildByID(current.Key, recursive: true) as Button;
				if (button4 != null)
				{
					button4.Click += OnByRoomObjectButtonClick;
					if (mRoomCatalogButtonInfoDict != null)
					{
						button4.TooltipText = value.mLocalizedName;
					}
				}
			}
		}
		SceneMgrWindow sceneWindow = UIManager.GetSceneWindow();
		if (sceneWindow != null)
		{
			sceneWindow.TriggerDown += OnTriggerDown;
			sceneWindow.MouseUp += OnMouseUp;
			mbTriggersCallbackConnected = true;
		}
		UserToolUtils.BuildBuyGenericEvent += OnBuildBuyGenericEvent;
		UIManager.LocaleChanged += OnLocaleChange;
		if (mBuyModel != null)
		{
			mBuyModel.FundsChanged += OnFundsChanged;
			mBuyModel.EnterBuyMode(mLotId);
		}
		mbInSimlessBuildMode = Responder.Instance.HudModel.GetCurrentSimInfo() == null;
		mbNoCharge = mBuyModel.NoCharge() || mbInSimlessBuildMode;
		mBuyModel.StoreTNSItemSelected += OnStoreTNSItemSelected;
		if (!mBuyModel.FromGameEntry)
		{
			mFamilyInventory = Responder.Instance.BuyModel.FamilyInventory;
		}
		else
		{
			mFamilyInventory = null;
			Button button5 = GetChildByID(95515394u, recursive: true) as Button;
			if (button5 != null)
			{
				button5.Enabled = false;
			}
			if (mBuyModel.GetBuildCurrCatalogButtonId() == 95515394)
			{
				mBuyModel.SetBuildCurrCatalogButtonId(95515392u);
			}
		}
		World.OnPlaceObjectIntoInventoryCallback = (World.InventoryEventHandler)Delegate.Combine(World.OnPlaceObjectIntoInventoryCallback, new World.InventoryEventHandler(OnPlaceObjectIntoInventory));
		mLiveDragHelper = UIManager.GetSceneWindow();
		BBCompositorManager.Load();
		if (CASCompositorController.Instance != null)
		{
			CASCompositorController.Instance.EnterFullEditMode += OnEnterFullEditMode;
			CASCompositorController.Instance.ExitFullEditMode += OnExitFullEditMode;
		}
		mBuyModel.CollectionInfo.LoadCollectionsInfo();
		SelectHandTool();
		ResetHandTool();
		sceneWindow.AreaChange += OnResolutionChanged;
		ResizeCatalogGrids(forceResize: false);
		base.Tick += InitTick;
		UIManager.SetOverrideCursor(0u);
	}

	private void InitPagination()
	{
		uint[] array = mCatalogueExceptions;
		Button button;
		foreach (uint id in array)
		{
			button = mCategorySelectionPanel.GetChildByID(id, recursive: true) as Button;
			button.Visible = false;
		}
		mCatalogPageState = CatalogPageState.PageTwo;
		button = mCategorySelectionPanel.GetChildByID(208529760u, recursive: true) as Button;
		button.Visible = true;
		button.Click += OnTogglePageClicked;
		OnTogglePageClicked(null, null);
	}

	private void OnTogglePageClicked(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		bool flag = mCatalogPageState == CatalogPageState.PageTwo;
		mCatalogPageState = ((mCatalogPageState != CatalogPageState.PageOne) ? CatalogPageState.PageOne : CatalogPageState.PageTwo);
		Button button;
		for (uint num = 115926736u; num < 115926755; num++)
		{
			if (!CheckCategoryException(num))
			{
				button = mCategorySelectionPanel.GetChildByID(num, recursive: true) as Button;
				if (button != null && num < 115926747)
				{
					button.Visible = flag;
				}
			}
		}
		button = mCategorySelectionPanel.GetChildByID(115926751u, recursive: true) as Button;
		Vector2 position = button.Position;
		if (GameUtils.IsInstalled(ProductVersion.EP5))
		{
			button = mCategorySelectionPanel.GetChildByID(115926751u, recursive: true) as Button;
			button.Visible = !flag;
			button.Position = position;
			position.x += 51f;
		}
		else
		{
			button = mCategorySelectionPanel.GetChildByID(115926751u, recursive: true) as Button;
			button.Visible = false;
		}
		if (GameUtils.IsInstalled(ProductVersion.EP6))
		{
			button = mCategorySelectionPanel.GetChildByID(115926752u, recursive: true) as Button;
			button.Visible = !flag;
			button.Position = position;
			position.x += 51f;
		}
		else
		{
			button = mCategorySelectionPanel.GetChildByID(115926752u, recursive: true) as Button;
			button.Visible = false;
		}
		if (GameUtils.IsInstalled(ProductVersion.EP10) && mBuyModel.IsResort(mLotId))
		{
			button = mCategorySelectionPanel.GetChildByID(115926754u, recursive: true) as Button;
			button.Visible = !flag;
			button.Position = position;
			position.x += 51f;
		}
		else
		{
			button = mCategorySelectionPanel.GetChildByID(115926754u, recursive: true) as Button;
			button.Visible = false;
		}
	}

	private bool CheckCategoryException(uint index)
	{
		uint[] array = mCatalogueExceptions;
		foreach (uint num in array)
		{
			if (num == index)
			{
				return true;
			}
		}
		return false;
	}

	private void InitTick(WindowBase sender, UIEventArgs eventArgs)
	{
		InitCatalogs();
		World.OnEyedropperPickCallback = (EventHandler)Delegate.Combine(World.OnEyedropperPickCallback, new EventHandler(OnEyedropperPick));
		World.OnUndoRedoStateChangeCallback = (EventHandler)Delegate.Combine(World.OnUndoRedoStateChangeCallback, new EventHandler(OnUndoRedoStateChange));
		World.OnLotEditZonesChangedCallback = (World.OnLotEditZonesChangedEventHandler)Delegate.Combine(World.OnLotEditZonesChangedCallback, new World.OnLotEditZonesChangedEventHandler(OnLotEditZonesChanged));
		World.StoreFeaturedItemPurchaseResultCallback = (EventHandler)Delegate.Combine(World.StoreFeaturedItemPurchaseResultCallback, new EventHandler(OnStoreFeaturedItemPurchaseResult));
		UserToolUtils.UserToolGeneric(502u, new ResourceKey(0uL, 0u, 0u));
		InitSellPanel();
		InitCatalogPreview();
		mCatalogPreviewPanelReshowWin = GetChildByID(146252624u, recursive: true);
		mCatalogPreviewPanelReshowWin.FocusAcquired += OnCatalogPreviewPanelReshowWinFocusAcquired;
		mOriginalCatalogPreviewPanelReshowWinArea = mCatalogPreviewPanelReshowWin.Area;
		mBuyModel.LoadMoodletXML();
		if (!mbInventoryEventsRegistered)
		{
			Button button;
			if (mBuyModel != null && mBuyModel.IsCurrCatalogButtonIdSet())
			{
				button = GetChildByID(mBuyModel.GetBuildCurrCatalogButtonId(), recursive: true) as Button;
				if (button.ID == 231935088)
				{
					button = GetChildByID(95515392u, recursive: true) as Button;
				}
			}
			else
			{
				button = GetChildByID(95515392u, recursive: true) as Button;
			}
			if (button != null)
			{
				button.Selected = true;
				OnCatalogButtonClick(button, null);
			}
		}
		RegisterDebugCommand();
		mToolsPuckWin.Visible = true;
		mMiddlePuckWin.Visible = true;
		SelectHandTool();
		ResetHandTool();
		HandleOptionalInitArg();
		base.Tick -= InitTick;
	}

	public void InitBuyPuck()
	{
		mPuckController.Init(this, 2413817856u, mIsBuildModeAllowed, mIsBuyModeAllowed, bInGameStoreIconEnabled: true, bHookUpTriggers: false, kZoomIncrement, kPitchIncrement, kYawIncrement, kClickTime, kLerpTime);
		PuckController.OnModeChangeCallback = (PuckController.ModeChangeHandler)Delegate.Combine(PuckController.OnModeChangeCallback, new PuckController.ModeChangeHandler(OnModeChangeHandler));
		if (mBuyModel.FromGameEntry)
		{
			mPuckController.SetReturnButtonTooltip(Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/GameEntry/EditTown:ReturnTo"));
			Button button = GetChildByID(2413820420u, recursive: true) as Button;
			StdDrawable stdDrawable = button.Drawable as StdDrawable;
			if (stdDrawable != null)
			{
				stdDrawable[DrawableBase.ControlStates.kNormal] = UIManager.LoadUIImage(ResourceKey.CreatePNGKey("puck_modes_mapview_normal_r2", 0u));
				stdDrawable[DrawableBase.ControlStates.kDisabled] = UIManager.LoadUIImage(ResourceKey.CreatePNGKey("puck_modes_mapview_di_r2", 0u));
				stdDrawable[DrawableBase.ControlStates.kHighlighted] = UIManager.LoadUIImage(ResourceKey.CreatePNGKey("puck_modes_mapview_hi_r2", 0u));
				stdDrawable[DrawableBase.ControlStates.kActive] = UIManager.LoadUIImage(ResourceKey.CreatePNGKey("puck_modes_mapview_active_r2", 0u));
				stdDrawable[DrawableBase.ControlStates.kCheckedActive] = UIManager.LoadUIImage(ResourceKey.CreatePNGKey("puck_modes_mapview_active_r2", 0u));
				stdDrawable[DrawableBase.ControlStates.kCheckedDisabled] = UIManager.LoadUIImage(ResourceKey.CreatePNGKey("puck_modes_mapview_active_r2", 0u));
				stdDrawable[DrawableBase.ControlStates.kCheckedNormal] = UIManager.LoadUIImage(ResourceKey.CreatePNGKey("puck_modes_mapview_active_r2", 0u));
				stdDrawable[DrawableBase.ControlStates.kCheckedHighlighted] = UIManager.LoadUIImage(ResourceKey.CreatePNGKey("puck_modes_mapview_active_r2", 0u));
			}
		}
	}

	public override void Dispose()
	{
		foreach (WindowBase item in mBuyCatalogGridItemCache)
		{
			CustomContentIcon customContentIcon = item.GetChildByID(35u, recursive: true) as CustomContentIcon;
			customContentIcon.Dispose();
		}
		foreach (WindowBase item2 in mBuildCatalogPatternGridItemCache)
		{
			CustomContentIcon customContentIcon2 = item2.GetChildByID(35u, recursive: true) as CustomContentIcon;
			customContentIcon2.Dispose();
		}
		foreach (ItemGridCellItem item3 in mCatalogGrid.Items)
		{
			CustomContentIcon customContentIcon3 = item3.mWin.GetChildByID(35u, recursive: true) as CustomContentIcon;
			if (customContentIcon3 != null)
			{
				customContentIcon3.Dispose();
			}
		}
		mPuckController.Dispose();
		mPuckController = null;
		DisposeSellPanel();
		UserToolUtils.OnCollectionChanged -= UserToolUtils_OnCollectionChanged;
		mCatalogPreviewPanelReshowWin.FocusAcquired -= OnCatalogPreviewPanelReshowWinFocusAcquired;
		DisposeCatalogPreview();
		mHudModel = null;
		UnregisterDebugCommand();
		CameraController.OnCameraControllerSwitchCallback -= OnCameraControllerSwitch;
		UIManager.NewContentInstalled -= OnNewContentInstalled;
		Responder.Instance.StoreUI.OnFeaturedItemRemoveError -= OnFeaturedItemRemoveErrorHandler;
		if (mbTriggersCallbackConnected)
		{
			SceneMgrWindow sceneWindow = UIManager.GetSceneWindow();
			if (sceneWindow != null)
			{
				sceneWindow.AreaChange -= OnResolutionChanged;
				sceneWindow.TriggerDown -= OnTriggerDown;
				sceneWindow.AreaChange -= OnResolutionChanged;
				sceneWindow.MouseUp -= OnMouseUp;
			}
			mbTriggersCallbackConnected = false;
		}
		PuckController.OnModeChangeCallback = (PuckController.ModeChangeHandler)Delegate.Remove(PuckController.OnModeChangeCallback, new PuckController.ModeChangeHandler(OnModeChangeHandler));
		base.FocusAcquired -= OnFocusChange;
		base.FocusLost -= OnFocusChange;
		World.OnEyedropperPickCallback = (EventHandler)Delegate.Remove(World.OnEyedropperPickCallback, new EventHandler(OnEyedropperPick));
		World.OnUndoRedoStateChangeCallback = (EventHandler)Delegate.Remove(World.OnUndoRedoStateChangeCallback, new EventHandler(OnUndoRedoStateChange));
		World.OnLotEditZonesChangedCallback = (World.OnLotEditZonesChangedEventHandler)Delegate.Remove(World.OnLotEditZonesChangedCallback, new World.OnLotEditZonesChangedEventHandler(OnLotEditZonesChanged));
		World.StoreFeaturedItemPurchaseResultCallback = (EventHandler)Delegate.Remove(World.StoreFeaturedItemPurchaseResultCallback, new EventHandler(OnStoreFeaturedItemPurchaseResult));
		UnregisterBuyModeHandToolEvents();
		UserToolUtils.BuildBuyGenericEvent -= OnBuildBuyGenericEvent;
		UIManager.LocaleChanged -= OnLocaleChange;
		mBuyModel.StoreTNSItemSelected -= OnStoreTNSItemSelected;
		mBuyModel.FundsChanged -= OnFundsChanged;
		if (CASCompositorController.Instance != null)
		{
			CASCompositorController.Instance.EnterFullEditMode -= OnEnterFullEditMode;
			CASCompositorController.Instance.ExitFullEditMode -= OnExitFullEditMode;
		}
		BBCompositorManager.Unload();
		SetInventoryMode(bTurnOn: false);
		World.OnPlaceObjectIntoInventoryCallback = (World.InventoryEventHandler)Delegate.Remove(World.OnPlaceObjectIntoInventoryCallback, new World.InventoryEventHandler(OnPlaceObjectIntoInventory));
		World.UnloadHeightMapRelatedData(bForceRelease: false);
		if (mManualAutoPlaceTask.IsValid)
		{
			Simulator.DestroyObject(mManualAutoPlaceTask);
		}
		if (mManualAutoPlaceNotification != null)
		{
			mManualAutoPlaceNotification.CloseNow();
			mManualAutoPlaceNotification = null;
		}
		base.Dispose();
	}

	private void RegisterBuyModeHandToolEvents()
	{
		if (!mbBuyModeHandToolEventsRegistered)
		{
			World.OnHandToolPickupCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolPickupCallback, new World.HandToolEventHandler(OnHandToolPickup));
			World.OnHandToolEditCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolEditCallback, new World.HandToolEventHandler(OnHandToolEdit));
			if (mSellPanelController != null)
			{
				mSellPanelController.RegisterEvents();
			}
			mLiveDragHelper.LiveDragEnded += OnSellPanelLiveDragEnded;
			mbBuyModeHandToolEventsRegistered = true;
		}
	}

	private void UnregisterBuyModeHandToolEvents()
	{
		if (mbBuyModeHandToolEventsRegistered)
		{
			World.OnHandToolPickupCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolPickupCallback, new World.HandToolEventHandler(OnHandToolPickup));
			World.OnHandToolEditCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolEditCallback, new World.HandToolEventHandler(OnHandToolEdit));
			if (mSellPanelController != null)
			{
				mSellPanelController.UnregisterEvents();
			}
			mLiveDragHelper.LiveDragEnded -= OnSellPanelLiveDragEnded;
			mbBuyModeHandToolEventsRegistered = false;
		}
	}

	private void ResizeCatalogGrid(WindowBase window, ExpandableCatalogGrid exGrid, float defaultWidth, uint defaultColumns, int gridCount, bool forceResize)
	{
		gridCount = Math.Max(4, gridCount);
		SceneMgrWindow sceneWindow = UIManager.GetSceneWindow();
		if (sceneWindow == null)
		{
			return;
		}
		Vector2 vector = window.WindowToScreen(new Vector2(defaultWidth, 0f));
		float num = sceneWindow.Area.Width - vector.x;
		float num2 = exGrid.CellArea.x + exGrid.CellPadding.Width;
		int val = (int)Math.Floor(num / num2);
		int val2 = (gridCount + 1) / 2 - (int)defaultColumns;
		val = Math.Min(val, val2);
		float num3 = (float)val * num2;
		float num4 = defaultWidth + num3;
		if (mCurrCatalogType == CatalogType.ByCategory && mTabContainer != null)
		{
			float num5 = 30f + mTabContainer.Position.x + mTabContainer.Area.Width;
			float num6 = 30f + mTabContainer.Position.x + (float)mTabContainer.Count * 43f;
			if (num6 > num5)
			{
				num6 = num5;
			}
			while (num4 < num6)
			{
				val++;
				num3 = (float)val * num2;
				num4 = defaultWidth + num3;
			}
		}
		Rect area = window.Area;
		if (window.Tag != null && (bool)window.Tag)
		{
			num4 += (float)SCROLL_BAR_WIDTH;
		}
		if (forceResize || area.Width <= num4 || (!mCatalogProductFilter.Visible && !mCatalogProductFilter.Filtered))
		{
			area.Width = num4;
			window.Area = area;
			exGrid.VisibleColumns = defaultColumns + (uint)val;
		}
	}

	private void ResizeCatalogGrid(ItemGrid grid, int count)
	{
		if (grid != null && count == -1)
		{
			count = grid.Count;
		}
		if (grid == mGridSortByRoom.Grid)
		{
			ResizeCatalogGrid(mWindowSortByRoom, mGridSortByRoom, mDefaultSortByRoomWidth, mDefaultSortByRoomGridColumns, count, forceResize: false);
		}
		else if (grid == mGridSortByFunction.Grid)
		{
			ResizeCatalogGrid(mWindowSortByFunction, mGridSortByFunction, mDefaultSortByFunctionWidth, mDefaultSortByFunctionGridColumns, count, forceResize: false);
		}
		else if (grid == mGridInventory.Grid)
		{
			ResizeCatalogGrid(mWindowFamilyInventory, mGridInventory, mDefaultInventoryWidth, mDefaultInventoryGridColumns, count, forceResize: false);
		}
		else if (grid == mGridCollection.Grid)
		{
			ResizeCatalogGrid(mCollectionCatalogWindow, mGridCollection, mDefaultCollectionsWidth, mDefaultCollectionsGridColumns, count, forceResize: false);
		}
		else if (grid == mGridStoreNotable.Grid)
		{
			ResizeCatalogGrid(mWindowStoreNotable, mGridStoreNotable, mDefaultStoreNotableWidth, mDefaultStoreNotableGridColumns, count, forceResize: false);
		}
	}

	private void ResizeCatalogGrids(bool forceResize)
	{
		ResizeCatalogGrid(mWindowSortByRoom, mGridSortByRoom, mDefaultSortByRoomWidth, mDefaultSortByRoomGridColumns, mGridSortByRoom.Grid.Count, forceResize);
		ResizeCatalogGrid(mWindowSortByFunction, mGridSortByFunction, mDefaultSortByFunctionWidth, mDefaultSortByFunctionGridColumns, mGridSortByFunction.Grid.Count, forceResize);
		ResizeCatalogGrid(mWindowFamilyInventory, mGridInventory, mDefaultInventoryWidth, mDefaultInventoryGridColumns, 2147483646, forceResize);
		ResizeCatalogGrid(mCollectionCatalogWindow, mGridCollection, mDefaultCollectionsWidth, mDefaultCollectionsGridColumns, 2147483646, forceResize);
		AdjustForGridScrollbars();
	}

	private void OnResolutionChanged(WindowBase sender, UIAreaChangeEventArgs args)
	{
		ResizeCatalogGrids(forceResize: true);
		if (mbInventoryEventsRegistered)
		{
			RepopulateInventory();
		}
	}

	private void InitCatalogs()
	{
		if (mBuyModel.GetLastRoomFilter() == 0)
		{
			mBuyModel.SetLastRoomFilter(ROOM_CATEGORY_ALL);
		}
		for (uint num = 95515392u; num <= 95515394; num++)
		{
			int num2 = (int)(num - 95515392);
			if (num2 >= sCatalogList.Count)
			{
				continue;
			}
			Catalog catalog = sCatalogList[num2];
			Button button = GetChildByID(num, recursive: true) as Button;
			if (!(button != null))
			{
				continue;
			}
			button.Tag = catalog;
			button.TooltipText = catalog.mLocalizedName;
			if (catalog.mImageKey.InstanceId != 0)
			{
				Window window = button.GetChildByID(1u, recursive: true) as Window;
				if (window != null)
				{
					(window.Drawable as ImageDrawable).Image = UIManager.LoadUIImage(catalog.mImageKey);
					window.Invalidate();
				}
			}
		}
		if (sCatalogList.Count >= 2 && mCategorySelectionPanel != null)
		{
			Catalog catalog2 = sCatalogList[1];
			if (catalog2.mCatalogType == CatalogType.ByCategory)
			{
				uint num3 = 115926736u;
				foreach (string mCategory in catalog2.mCategoryList)
				{
					Category categoryFromName = GetCategoryFromName(mCategory);
					if (categoryFromName.mName != string.Empty && num3 <= 115926755)
					{
						Button button2 = mCategorySelectionPanel.GetChildByID(num3, recursive: true) as Button;
						if (button2 != null)
						{
							button2.Tag = categoryFromName;
							button2.TooltipText = categoryFromName.mLocalizedName;
						}
					}
					num3++;
				}
			}
		}
		if (sCatalogList.Count > 3)
		{
			Catalog catalog3 = sCatalogList[3];
			if (mCollectionButton != null)
			{
				mCollectionButton.Tag = catalog3;
			}
		}
		if (sCatalogList.Count > 4)
		{
			Catalog catalog4 = sCatalogList[4];
			if (mCatalogStoreNotableModeButton != null)
			{
				mCatalogStoreNotableModeButton.Tag = catalog4;
			}
		}
		PopulateCollectionGrid();
	}

	private void HandleOptionalInitArg()
	{
		if (mOptionalInitArgs == null)
		{
			return;
		}
		if (mOptionalInitArgs is World.EyedropperPickpEventArgs)
		{
			sController.OnEyedropperPick(null, mOptionalInitArgs);
		}
		else if (mOptionalInitArgs is World.UndoRedoStateChangeEventArgs)
		{
			sController.OnUndoRedoStateChange(null, mOptionalInitArgs);
		}
		else if (mOptionalInitArgs is Ep6PerformanceBuyRestrictionEventArgs)
		{
			Ep6PerformanceBuyRestrictionEventArgs e = mOptionalInitArgs as Ep6PerformanceBuyRestrictionEventArgs;
			if (e.RestrictionMode == BuildBuyRestrictionEventArgs.eRestrictionMode.RestrictionEp6Performance)
			{
				mIsEp6RestrictionEnabled = true;
				mPuckController.BuildModeEnabled = (mIsBuildModeAllowed = false);
				mPuckController.mIsBuildModeDisabled = true;
				mCatalogRoomModeButton.Enabled = false;
				mSellButton.Enabled = false;
				mCloneButton.Enabled = false;
				uint num = 0u;
				WindowBase childByIndex = mCategorySelectionPanel.GetChildByIndex(num);
				Button button = childByIndex as Button;
				while (childByIndex != null)
				{
					button = childByIndex as Button;
					if (button != null)
					{
						button.Enabled = false;
						button.Visible = false;
					}
					childByIndex = mCategorySelectionPanel.GetChildByIndex(++num);
				}
				button = mCategorySelectionPanel.GetChildByID(115926748u, recursive: true) as Button;
				if (button != null)
				{
					button.Enabled = true;
					button.Visible = true;
					button.Selected = true;
				}
				button = mToolsPuckWin.GetChildByID(117032970u, recursive: true) as Button;
				if (button != null)
				{
					button.Enabled = false;
				}
				mFamilyInventory = e.PerformerInventory;
				RepopulateInventory();
				mBuyModel.SetBuildCurrCatalogButtonId(mCatalogCategoryModeButton.ID);
				SelectCatalog((Catalog)mCatalogCategoryModeButton.Tag);
				mCatalogCategoryModeButton.Selected = true;
				mCatalogInventoryModeButton.Selected = false;
				mCatalogRoomModeButton.Selected = false;
				OnSelectCategory(GetCategoryFromName("ShowStage"));
			}
		}
		mOptionalInitArgs = null;
	}

	private static void LoadCategoryXML()
	{
		XmlDocument xmlDocument = Simulator.LoadXML("BuyCatalog");
		if (xmlDocument == null)
		{
			return;
		}
		XmlElement xmlElement = xmlDocument.GetElementsByTagName("BuyCatalog")[0] as XmlElement;
		sCategoryList = new List<Category>();
		XmlElement xmlElement2 = xmlElement.GetElementsByTagName("Categories")[0] as XmlElement;
		XmlNodeList elementsByTagName = xmlElement2.GetElementsByTagName("Category");
		foreach (XmlElement item4 in elementsByTagName)
		{
			Category item = new Category
			{
				mName = item4.Attributes.GetNamedItem("name").Value,
				mLocalizedName = Responder.Instance.LocalizationModel.LocalizeString(item4.Attributes.GetNamedItem("localizedName").Value),
				mFlagBit = Convert.ToByte(item4.Attributes.GetNamedItem("flagBit").Value.Trim(), 10)
			};
			string value = item4.Attributes.GetNamedItem("image").Value;
			item.mImageKey = ((value != string.Empty) ? ResourceKey.CreatePNGKey(value, 0u) : new ResourceKey(0uL, 0u, 0u));
			item.mSubCategoryList = new List<SubCategory>();
			XmlNodeList elementsByTagName2 = item4.GetElementsByTagName("SubCategory");
			foreach (XmlElement item5 in elementsByTagName2)
			{
				SubCategory item2 = new SubCategory
				{
					mName = item5.Attributes.GetNamedItem("name").Value,
					mLocalizedName = Responder.Instance.LocalizationModel.LocalizeString(item5.Attributes.GetNamedItem("localizedName").Value),
					mFlagBit = Convert.ToByte(item5.Attributes.GetNamedItem("flagBit").Value.Trim(), 10)
				};
				value = item5.Attributes.GetNamedItem("image").Value;
				item2.mImageKey = ((value != string.Empty) ? ResourceKey.CreatePNGKey(value, 0u) : new ResourceKey(0uL, 0u, 0u));
				XmlNode namedItem = item5.Attributes.GetNamedItem("showAllInCategory");
				item2.mbShowAllItems = namedItem != null && Convert.ToBoolean(namedItem.Value.Trim());
				item.mSubCategoryList.Add(item2);
			}
			sCategoryList.Add(item);
		}
		sCatalogList = new List<Catalog>();
		XmlElement xmlElement5 = xmlElement.GetElementsByTagName("Catalogs")[0] as XmlElement;
		XmlNodeList elementsByTagName3 = xmlElement5.GetElementsByTagName("Catalog");
		foreach (XmlElement item6 in elementsByTagName3)
		{
			Catalog item3 = new Catalog
			{
				mName = item6.Attributes.GetNamedItem("name").Value,
				mLocalizedName = Responder.Instance.LocalizationModel.LocalizeString(item6.Attributes.GetNamedItem("localizedName").Value)
			};
			string value2 = item6.Attributes.GetNamedItem("type").Value;
			string value3 = item6.Attributes.GetNamedItem("image").Value;
			item3.mImageKey = ((value3 != string.Empty) ? ResourceKey.CreatePNGKey(value3, 0u) : new ResourceKey(0uL, 0u, 0u));
			switch (value2)
			{
			case "byCategory":
				item3.mCatalogType = CatalogType.ByCategory;
				break;
			case "byRoom":
				item3.mCatalogType = CatalogType.ByRoom;
				break;
			case "inventory":
				item3.mCatalogType = CatalogType.Inventory;
				break;
			case "collections":
				item3.mCatalogType = CatalogType.Collections;
				break;
			case "storeNotable":
				item3.mCatalogType = CatalogType.StoreNotable;
				break;
			}
			if (item3.mCatalogType == CatalogType.ByCategory)
			{
				item3.mCategoryList = new List<string>();
				XmlNodeList elementsByTagName4 = item6.GetElementsByTagName("IncludedCategory");
				foreach (XmlElement item7 in elementsByTagName4)
				{
					item3.mCategoryList.Add(item7.Attributes.GetNamedItem("name").Value);
				}
			}
			else if (item3.mCatalogType == CatalogType.ByRoom)
			{
				mRoomCatalogButtonInfoDict = new Dictionary<uint, RoomCatalogButtonInfo>();
				item3.mRoomList = new List<Room>();
				XmlNodeList elementsByTagName5 = item6.GetElementsByTagName("Room");
				foreach (XmlElement item8 in elementsByTagName5)
				{
					Room room = new Room
					{
						mName = item8.Attributes.GetNamedItem("name").Value,
						mLocalizedName = Responder.Instance.LocalizationModel.LocalizeString(item8.Attributes.GetNamedItem("localizedName").Value),
						mFlagBit = Convert.ToByte(item8.Attributes.GetNamedItem("flagBit").Value.Trim(), 10)
					};
					string value4 = item8.Attributes.GetNamedItem("image").Value;
					room.mImageKey = ((value4 != string.Empty) ? ResourceKey.CreatePNGKey(value4, 0u) : new ResourceKey(0uL, 0u, 0u));
					item3.mRoomList.Add(room);
					XmlNodeList elementsByTagName6 = item8.GetElementsByTagName("RoomButton");
					foreach (XmlElement item9 in elementsByTagName6)
					{
						RoomCatalogButtonInfo value5 = default(RoomCatalogButtonInfo);
						value5.mRoom = room;
						value5.mName = item9.Attributes.GetNamedItem("name").Value;
						value5.mLocalizedNameKey = item9.Attributes.GetNamedItem("localizedName").Value;
						value5.mLocalizedName = Responder.Instance.LocalizationModel.LocalizeString(value5.mLocalizedNameKey);
						value5.mButtonId = Convert.ToUInt32(item9.Attributes.GetNamedItem("buttonId").Value.Trim(), 16);
						value5.mCombinedMask = 0uL;
						value5.mMaskParts = null;
						string value6 = item9.Attributes.GetNamedItem("flagBits").Value;
						if (value6.Length > 0)
						{
							uint num = 0u;
							string[] array = value6.Split(',');
							string[] array2 = array;
							foreach (string text in array2)
							{
								byte b = Convert.ToByte(text.Trim(), 10);
								if (b >= 64)
								{
									continue;
								}
								ulong num2 = (ulong)(1L << (int)b);
								if (num != 0)
								{
									if (value5.mMaskParts == null)
									{
										value5.mMaskParts = new List<ulong>();
										value5.mMaskParts.Add(value5.mCombinedMask);
									}
									value5.mMaskParts.Add(num2);
								}
								value5.mCombinedMask |= num2;
								num++;
							}
						}
						mRoomCatalogButtonInfoDict.ContainsKey(value5.mButtonId);
						mRoomCatalogButtonInfoDict.Add(value5.mButtonId, value5);
					}
				}
			}
			sCatalogList.Add(item3);
		}
	}

	public void InitSellPanel()
	{
		mSellPanelController.Init(this, mBuyModel, 115393648u);
		BBSellPanelController bBSellPanelController = mSellPanelController;
		bBSellPanelController.ShowHide = (BBSellPanelController.ShowCallback)Delegate.Combine(bBSellPanelController.ShowHide, new BBSellPanelController.ShowCallback(OnSellPanelShowHide));
	}

	public void DisposeSellPanel()
	{
		if (mSellPanelController != null)
		{
			BBSellPanelController bBSellPanelController = mSellPanelController;
			bBSellPanelController.ShowHide = (BBSellPanelController.ShowCallback)Delegate.Remove(bBSellPanelController.ShowHide, new BBSellPanelController.ShowCallback(OnSellPanelShowHide));
			mSellPanelController.Dispose();
			mSellPanelController = null;
		}
	}

	private void ShowSellPanel()
	{
		if (mCurrCatalogType != CatalogType.Inventory && !mSellPanelController.Visible)
		{
			mSellPanelController.Visible = true;
			mMiddlePuckWin.Visible = false;
		}
	}

	private void HideSellPanel()
	{
		if (mSellPanelController.Visible)
		{
			mSellPanelController.Visible = false;
			mMiddlePuckWin.Visible = true;
		}
	}

	public void OnSellPanelShowHide(bool b)
	{
		if (b)
		{
			ShowSellPanel();
		}
		else
		{
			HideSellPanel();
		}
	}

	private void OnSellPanelLiveDragEnded()
	{
		SelectHandTool();
		ResetHandTool();
	}

	public void InitCatalogPreview()
	{
		mCatalogPreviewController.Init(this, mBuyModel, 115487584u);
		if (mCatalogPreviewController != null)
		{
			BBCatalogPreviewPanelController bBCatalogPreviewPanelController = mCatalogPreviewController;
			bBCatalogPreviewPanelController.ShowHide = (BBCatalogPreviewPanelController.ShowCallback)Delegate.Combine(bBCatalogPreviewPanelController.ShowHide, new BBCatalogPreviewPanelController.ShowCallback(OnCatalogPreviewPanelShowHide));
		}
	}

	public void DisposeCatalogPreview()
	{
		if (mCatalogPreviewController != null)
		{
			BBCatalogPreviewPanelController bBCatalogPreviewPanelController = mCatalogPreviewController;
			bBCatalogPreviewPanelController.ShowHide = (BBCatalogPreviewPanelController.ShowCallback)Delegate.Remove(bBCatalogPreviewPanelController.ShowHide, new BBCatalogPreviewPanelController.ShowCallback(OnCatalogPreviewPanelShowHide));
			mCatalogPreviewController.Dispose();
			mCatalogPreviewController = null;
		}
	}

	public void UpdateCatalogPreviewHeight()
	{
		if (mCatalogPreviewController != null)
		{
			float num = 0f;
			if (mExpandableCatalogGrid != null)
			{
				num = mExpandableCatalogGrid.ExtraHeight;
			}
			Vector2 offset = new Vector2(0f, 0f - num);
			mCatalogPreviewController.Offset = offset;
			Rect rect = mOriginalCatalogPreviewPanelReshowWinArea;
			mCatalogPreviewPanelReshowWin.Area = new Rect(rect.TopLeft.x, rect.TopLeft.y - num, rect.BottomRight.x, rect.BottomRight.y - num);
		}
	}

	private void ShowCatalogPreviwPanel()
	{
		if (mCurrCatalogType != CatalogType.Inventory && mCatalogPreviewController != null && !mCatalogPreviewController.Visible)
		{
			mCatalogPreviewController.CatalogPreviewWindow.EffectFinished -= OnCatalogPreviewWindowFadeTransitionFinished;
			Audio.StartSound("ui_softwindow_open");
			mCatalogPreviewPanelReshowWin.Visible = false;
			mCatalogPreviewController.FadeTime = 0.3f;
			mCatalogPreviewController.Visible = true;
		}
	}

	private void HideCatalogPreviwPanel()
	{
		if (mCatalogPreviewController != null && mCatalogPreviewController.Visible)
		{
			mCatalogPreviewController.CatalogPreviewWindow.EffectFinished -= OnCatalogPreviewWindowFadeTransitionFinished;
			Audio.StartSound("ui_softwindow_close");
			if (mCatalogPreviewController.ShouldShowReshowWin)
			{
				mCatalogPreviewPanelReshowWin.Visible = true;
			}
			mCatalogPreviewController.FadeTime = 0.75f;
			mCatalogPreviewController.CatalogPreviewWindow.EffectFinished += OnCatalogPreviewWindowFadeTransitionFinished;
			mCatalogPreviewController.Visible = false;
		}
	}

	private void OnCatalogPreviewWindowFadeTransitionFinished(WindowBase sender, UIHandledEventArgs eventArgs)
	{
		if (eventArgs.SourceWindow == mCatalogPreviewController.CatalogPreviewWindow)
		{
			mCatalogPreviewController.CatalogPreviewWindow.EffectFinished -= OnCatalogPreviewWindowFadeTransitionFinished;
			mCatalogPreviewPanelReshowWin.Visible = false;
		}
	}

	public void OnCatalogPreviewPanelShowHide(bool b)
	{
		if (b)
		{
			ShowCatalogPreviwPanel();
			mCatalogProductFilter.Visible = false;
			Button button = mCatalogGrid.Tag as Button;
			if (button != null)
			{
				button.Selected = false;
			}
		}
		else
		{
			HideCatalogPreviwPanel();
		}
	}

	private void OnCatalogPreviewPanelReshowWinFocusAcquired(WindowBase sender, UIFocusChangeEventArgs eventArgs)
	{
		if (eventArgs.InputContext == InputContext.kICMouse)
		{
			ShowCatalogPreviwPanel();
		}
	}

	private void OnFocusChange(WindowBase sender, UIFocusChangeEventArgs eventArgs)
	{
		_ = eventArgs.InputContext;
		_ = 1;
	}

	private void OnAreaChange(WindowBase sender, UIAreaChangeEventArgs eventArgs)
	{
		if (mCatalogGrid.Visible)
		{
			base.Tick += GridCleanupTick;
		}
	}

	private void ShowCatalogBackButton(bool b)
	{
		Button button = GetChildByID(95515393u, recursive: true) as Button;
		if (button != null)
		{
			button.Visible = !b;
		}
		button = GetChildByID(95515392u, recursive: true) as Button;
		if (button != null)
		{
			button.Visible = !b;
		}
		button = GetChildByID(95515394u, recursive: true) as Button;
		if (button != null)
		{
			button.Visible = !b;
		}
		button = GetChildByID(231935088u, recursive: true) as Button;
		if (button != null)
		{
			button.Visible = !b && mBuyModel.IsInShopMode();
		}
		button = GetChildByID(115904816u, recursive: true) as Button;
		if (button != null)
		{
			button.Visible = b;
		}
	}

	private void ShowCatalogGrid(bool bShow)
	{
		if (mExpandableCatalogGrid != null)
		{
			mExpandableCatalogGrid.Expanded = false;
		}
		if (bShow)
		{
			if (mbUseBackButton)
			{
				if (mCatalogSubsetSelectionWin != null)
				{
					mCatalogSubsetSelectionWin.Visible = false;
				}
				ShowCatalogBackButton(b: true);
				if (mMiddlePuckDivider != null)
				{
					mMiddlePuckDivider.Visible = false;
				}
				if (mCurrCatalogType == CatalogType.ByCategory)
				{
					mTabContainer.Visible = true;
				}
				else
				{
					mTabContainer.Visible = false;
				}
			}
			else
			{
				ShowCatalogBackButton(b: false);
				if (mMiddlePuckDivider != null)
				{
					mMiddlePuckDivider.Visible = true;
				}
				if (mCurrCatalogType != CatalogType.Inventory && mCurrCatalogType != CatalogType.Collections)
				{
					mTabContainer.Visible = true;
				}
				else if (mTabContainer != null)
				{
					mTabContainer.Visible = false;
				}
			}
			mWindowSortByRoomEmpty.Visible = false;
			mWindowSortByRoom.Visible = mCurrCatalogType == CatalogType.ByRoom;
			mWindowSortByFunction.Visible = mCurrCatalogType == CatalogType.ByCategory;
			mCollectionWindow.Visible = mCurrCatalogType == CatalogType.Collections;
			if (mCurrCatalogType != CatalogType.Inventory)
			{
				RepopulateCatalogGrid();
			}
			else
			{
				RepopulateInventory();
			}
			mCatalogGrid.Visible = true;
			return;
		}
		if (mbUseBackButton)
		{
			ShowCatalogBackButton(b: false);
			if (mCurrCatalogType != CatalogType.Inventory && mCatalogSubsetSelectionWin != null)
			{
				mCatalogSubsetSelectionWin.Visible = true;
			}
		}
		if (mCurrCatalogType != CatalogType.ByRoom)
		{
			mTabContainer.Visible = false;
		}
		else
		{
			mTabContainer.Visible = true;
		}
		ControlID id = ((mCurrCatalogType == CatalogType.ByRoom) ? ControlID.SizeMarkerSortByRoom : ControlID.SizeMarkerSortByFunction);
		WindowBase childByID = mWindowSortByRoomEmpty.GetChildByID((uint)id, recursive: false);
		mWindowSortByRoomEmpty.Area = childByID.Area;
		mWindowSortByRoomEmpty.Visible = true;
		mWindowSortByRoom.Visible = false;
		mWindowSortByFunction.Visible = false;
		if (mMiddlePuckDivider != null)
		{
			mMiddlePuckDivider.Visible = false;
		}
		mCatalogGrid.Visible = false;
		mCatalogGrid.Clear();
		UpdateMiddlePuckSize(bUseProdidedSize: false, 0f);
	}

	private void UpdateMiddlePuckSize(bool bUseProdidedSize, float providedSize)
	{
		float num = providedSize;
		if (!bUseProdidedSize)
		{
			if (mCurrCatalogType == CatalogType.None)
			{
				num = MIDDLE_PUCK_MIN_SIZE;
			}
			else if (mCurrCatalogType != CatalogType.Inventory)
			{
				float num2 = mCatalogSubsetSelectionWin.Area.BottomRight.x;
				if (mTabContainer.Visible)
				{
					float x = mTabContainer.Area.BottomRight.x;
					if (x > num2)
					{
						num2 = x;
					}
				}
				num = num2 + (float)PUCK_EXTRA + (float)MIDDLE_PUCK_PADDING;
			}
			else
			{
				num = MIDDLE_PUCK_MIN_SIZE;
				if (mCatalogGrid.Visible)
				{
					float num3 = mCatalogGrid.Area.BottomRight.x + (float)PUCK_EXTRA + (float)MIDDLE_PUCK_PADDING;
					if (num3 > num)
					{
						num = num3;
					}
				}
			}
		}
		mMiddlePuckWin.Area = new Rect(mMiddlePuckWin.Area.TopLeft.x, mMiddlePuckWin.Area.TopLeft.y, mMiddlePuckWin.Area.TopLeft.x + num, mMiddlePuckWin.Area.BottomRight.y);
		UpdateCatalogPreviewHeight();
	}

	private void PopulateCollectionGrid()
	{
		if (mCollectionGrid.InternalGrid != null)
		{
			mCollectionGrid.Clear();
		}
		ResourceKey resKey = ResourceKey.CreateUILayoutKey("CollectionsPickerEntry", 0u);
		Responder.Instance.BuyModel.CollectionInfo.LoadCollectionsInfo();
		List<IBBCollectionData> collectionData = Responder.Instance.BuyModel.CollectionInfo.CollectionData;
		bool flag = false;
		foreach (IBBCollectionData item in collectionData)
		{
			if (item.RoomTypeFlag != 0)
			{
				continue;
			}
			WindowBase windowByExportID = UIManager.LoadLayout(resKey).GetWindowByExportID(1);
			if (windowByExportID != null)
			{
				Window window = windowByExportID.GetChildByID(1u, recursive: false) as Window;
				if (window != null)
				{
					window.SetImage(item.IconKey);
				}
				windowByExportID.TooltipText = item.CollectionName;
				mCollectionGrid.AddItem(new ItemGridCellItem(windowByExportID, item));
				if (sController.CollectionId == item.CollectionId)
				{
					flag = true;
					mCollectionGrid.SelectedItem = mCollectionGrid.Count - 1;
				}
			}
		}
		mNoCollectionWindow.Visible = mCollectionGrid.Count == 0;
		mCollectionBackgroundWindow.Visible = !flag;
		mCollectionCatalogWindow.Visible = flag;
		mOrganizeCollectionsButton.Enabled = mCollectionGrid.Count > 1;
		mDeleteCollectionButton.Enabled = flag;
		mEditCollectionButton.Enabled = flag;
	}

	private void StopGridPopulation()
	{
		if (mPopulateGridTaskHelper != null)
		{
			mPopulateGridTaskHelper.Reset();
			mPopulateGridTaskHelper = null;
		}
	}

	private void PopulateGrid(IEnumerable collection, ResourceKey layoutKey)
	{
		StopGridPopulation();
		mPopulateGridTaskHelper = new PopulateGridTaskHelper(collection, layoutKey);
		mPopulateGridTaskHelper.PopulateGridTaskHandle = Simulator.AddObject(new OneShotFunctionTask(PopulateGridTask));
	}

	private void PopulateGridTask()
	{
		if (mPopulateGridTaskHelper == null)
		{
			return;
		}
		int num = 0;
		int num2 = 0;
		ResourceKey layoutKey = mPopulateGridTaskHelper.LayoutKey;
		foreach (object item in mPopulateGridTaskHelper.Collection)
		{
			if (GetGridItem(layoutKey, out var win))
			{
				num++;
			}
			else
			{
				num2++;
			}
			AddGridItem(mCatalogGrid, item, win, null);
			if (num >= 10 || num2 >= 60)
			{
				num = 0;
				num2 = 0;
				Simulator.Sleep(0u);
			}
		}
		base.Tick += GridCleanupTick;
	}

	private void RepopulateCatalogGrid()
	{
		if (mCatalogGrid == null)
		{
			return;
		}
		foreach (ItemGridCellItem item in mCatalogGrid.Items)
		{
			CatalogType catalogType = mCurrCatalogType;
			if (catalogType != CatalogType.Collections)
			{
				mBuyCatalogGridItemCache.Add(item.mWin);
			}
			else
			{
				mBuildCatalogPatternGridItemCache.Add(item.mWin);
			}
		}
		mNumObjectsInGrid = 0u;
		mCatalogGrid.Clear();
		mDeleteItemFromCollectionButton.Enabled = false;
		if (mFamilyInventoryInstructionText != null)
		{
			mFamilyInventoryInstructionText.Visible = false;
			mFamilyInventorySellAllButton.Enabled = false;
		}
		if (mCurrCatalogType == CatalogType.StoreNotable)
		{
			ResourceKey layoutKey = kBuyCatalogItemKey;
			List<object> list = new List<object>();
			IStoreUIModel storeUI = Responder.Instance.StoreUI;
			list = storeUI.GetBBFeaturedStoreItems(BUY_CATEGORY_ALL, BUILD_CATEGORY_ALL, BUY_SUBCATEGORY_ALL, 0uL, BUY_ROOM_SUBCATEGORY_ALL, 0uL, ROOM_CATEGORY_ALL, 0u, 0u);
			if (list.Count > 18)
			{
				list.Sort(FSIComparer);
				list.RemoveRange(18, list.Count - 18);
			}
			ResizeCatalogGrid(mCatalogGrid, list.Count);
			PopulateGrid(list, layoutKey);
		}
		else if (mCurrCatalogType != CatalogType.Collections)
		{
			ResourceKey layoutKey2 = kBuyCatalogItemKey;
			uint showAllInCatFlag = 0u;
			if (mCurrSubCategoryFilter != BUY_SUBCATEGORY_ALL && mCurrRoomSubCategoryFilter != BUY_ROOM_SUBCATEGORY_ALL && mCurrRoomFilter != ROOM_CATEGORY_ALL)
			{
				showAllInCatFlag = GetCatFlagForShowAllItemsSubCat(mCurrCategoryFilter, mCurrSubCategoryFilter, mCurrSubCategory2Filter);
			}
			List<object> list2 = new List<object>();
			IStoreUIModel storeUI2 = Responder.Instance.StoreUI;
			if (mCurrRoomSubCategoryFilterParts != null && mCurrRoomSubCategoryFilterParts.Count > 1)
			{
				ulong num = 0uL;
				foreach (ulong mCurrRoomSubCategoryFilterPart in mCurrRoomSubCategoryFilterParts)
				{
					List<object> bBFeaturedStoreItems = storeUI2.GetBBFeaturedStoreItems(mCurrCategoryFilter, BUILD_CATEGORY_ALL, mCurrSubCategoryFilter, mCurrSubCategory2Filter, mCurrRoomSubCategoryFilterPart, num, mCurrRoomFilter, mRoomCategoryFlagsToExclude, showAllInCatFlag);
					list2.AddRange(bBFeaturedStoreItems);
					num |= mCurrRoomSubCategoryFilterPart;
				}
				int maxFSI = storeUI2.MaxFSI;
				if (maxFSI > 0 && list2.Count > maxFSI)
				{
					list2.Sort(FSIComparer);
					list2.RemoveRange(maxFSI, list2.Count - maxFSI);
				}
				SendFeaturedItemTelemetry(list2);
				num = 0uL;
				foreach (ulong mCurrRoomSubCategoryFilterPart2 in mCurrRoomSubCategoryFilterParts)
				{
					List<object> objectProductListFiltered = UserToolUtils.GetObjectProductListFiltered(mCurrCategoryFilter, BUILD_CATEGORY_ALL, mCurrSubCategoryFilter, mCurrSubCategory2Filter, mCurrRoomSubCategoryFilterPart2, num, mCurrRoomFilter, mRoomCategoryFlagsToExclude, showAllInCatFlag);
					list2.AddRange(objectProductListFiltered);
					num |= mCurrRoomSubCategoryFilterPart2;
				}
			}
			else
			{
				if (mCurrSubCategoryFilter == BUY_SUBCATEGORY_ALL && mCurrRoomSubCategoryFilter == BUY_ROOM_SUBCATEGORY_ALL)
				{
					list2 = new List<object>();
					uint num2 = 0u;
					WindowBase childByIndex = mTabContainerSortByFunction.GetChildByIndex(num2);
					while (childByIndex != null)
					{
						TabControl tabControl = childByIndex as TabControl;
						if (tabControl != null && tabControl.Tag is SubCategory)
						{
							ulong buySubCategoryFlag = (ulong)(1L << (int)((SubCategory)tabControl.Tag).mFlagBit);
							List<object> bBFeaturedStoreItems2 = storeUI2.GetBBFeaturedStoreItems(mCurrCategoryFilter, BUILD_CATEGORY_ALL, buySubCategoryFlag, mCurrSubCategory2Filter, mCurrRoomSubCategoryFilter, 0uL, mCurrRoomFilter, mRoomCategoryFlagsToExclude, showAllInCatFlag);
							foreach (object item2 in bBFeaturedStoreItems2)
							{
								if (!(item2 is IFeaturedStoreItem featuredStoreItem))
								{
									continue;
								}
								bool flag = false;
								foreach (object item3 in list2)
								{
									if (item3 is IFeaturedStoreItem featuredStoreItem2 && featuredStoreItem2.InstanceID == featuredStoreItem.InstanceID)
									{
										flag = true;
										break;
									}
								}
								if (!flag)
								{
									list2.Add(item2);
								}
							}
						}
						childByIndex = mTabContainerSortByFunction.GetChildByIndex(++num2);
					}
				}
				else
				{
					list2 = storeUI2.GetBBFeaturedStoreItems(mCurrCategoryFilter, BUILD_CATEGORY_ALL, mCurrSubCategoryFilter, mCurrSubCategory2Filter, mCurrRoomSubCategoryFilter, 0uL, mCurrRoomFilter, mRoomCategoryFlagsToExclude, showAllInCatFlag);
				}
				SendFeaturedItemTelemetry(list2);
				if (mCurrRoomSubCategoryFilter == 1152921504606846976L)
				{
					List<IBBCollectionData> collectionData = Responder.Instance.BuyModel.CollectionInfo.CollectionData;
					foreach (IBBCollectionData item4 in collectionData)
					{
						if ((item4.RoomTypeFlag & mCurrRoomFilter) == mCurrRoomFilter)
						{
							list2.Add(item4);
						}
					}
				}
				List<object> list3 = new List<object>();
				list3 = UserToolUtils.GetObjectProductListFiltered(mCurrCategoryFilter, BUILD_CATEGORY_ALL, mCurrSubCategoryFilter, mCurrSubCategory2Filter, mCurrRoomSubCategoryFilter, 0uL, mCurrRoomFilter, mRoomCategoryFlagsToExclude, showAllInCatFlag);
				list2.AddRange(list3);
			}
			if (mCatalogGrid.VisibleColumns == 0)
			{
				mCatalogGrid.VisibleColumns = 1u;
			}
			mCatalogProductFilter.FilterObjects(list2, out var shouldEnableCatalogProductFilter);
			Button button = mCatalogGrid.Tag as Button;
			if (button != null)
			{
				button.Enabled = false;
				button.Tag = shouldEnableCatalogProductFilter;
			}
			ResizeCatalogGrid(mCatalogGrid, list2.Count);
			PopulateGrid(list2, layoutKey2);
		}
		else
		{
			if (mBuyModel.CollectionInfo.CollectionData.Count <= (uint)CollectionIndex || CollectionIndex == -1)
			{
				return;
			}
			List<object> collectionPresetList = UserToolUtils.GetCollectionPresetList(mBuyModel.CollectionInfo.CollectionData[CollectionIndex].CollectionId);
			if (collectionPresetList != null)
			{
				mCatalogProductFilter.FilterObjects(collectionPresetList, out var shouldEnableCatalogProductFilter2);
				Button button2 = mCatalogGrid.Tag as Button;
				if (button2 != null)
				{
					button2.Enabled = false;
					button2.Tag = shouldEnableCatalogProductFilter2;
				}
				ResourceKey layoutKey3 = kBuildCatalogPatternItemKey;
				ResizeCatalogGrid(mCatalogGrid, collectionPresetList.Count);
				PopulateGrid(collectionPresetList, layoutKey3);
				mOrganizeCollectionItemsButton.Enabled = collectionPresetList.Count > 1;
			}
		}
	}

	private void SendFeaturedItemTelemetry(List<object> list)
	{
		if (list == null || list.Count == 0)
		{
			return;
		}
		foreach (object item in list)
		{
			if (item is IFeaturedStoreItem featuredStoreItem)
			{
				Responder.Instance.SendFeaturedItemViewedEvent(featuredStoreItem);
				UserToolUtils.IncViewCountStoreFeaturedItem(featuredStoreItem.InstanceID);
			}
		}
	}

	private bool GetGridItem(ResourceKey itemKey, out WindowBase win)
	{
		if (itemKey == kBuyCatalogItemKey)
		{
			if (mBuyCatalogGridItemCache.Count > 0)
			{
				win = mBuyCatalogGridItemCache[0];
				mBuyCatalogGridItemCache.Remove(win);
				return false;
			}
		}
		else if (itemKey == kBuildCatalogPatternItemKey && mBuildCatalogPatternGridItemCache.Count > 0)
		{
			win = mBuildCatalogPatternGridItemCache[0];
			mBuildCatalogPatternGridItemCache.Remove(win);
			return false;
		}
		win = UIManager.LoadLayout(itemKey).GetWindowByExportID(1);
		return true;
	}

	private bool AddGridItem(ItemGrid grid, object current, WindowBase window, object context)
	{
		BuildBuyProduct buildBuyProduct = current as BuildBuyProduct;
		if (buildBuyProduct != null)
		{
			if (mCurrCatalogType == CatalogType.Collections || !mBuyModel.GetShowBuyProduct(buildBuyProduct, 32u))
			{
				return false;
			}
			if (window != null)
			{
				ResourceKeyContentCategory customContentType = UIUtils.GetCustomContentType(buildBuyProduct.ProductResourceKey);
				if (UIUtils.IsContentTypeDisabled(customContentType))
				{
					return false;
				}
				CustomContentIcon customContentIcon = window.GetChildByID(35u, recursive: true) as CustomContentIcon;
				if (customContentIcon != null)
				{
					customContentIcon.DisposeOnDetach = false;
					customContentIcon.Visible = true;
					customContentIcon.ContentType = customContentType;
				}
				mNumObjectsInGrid++;
				float num = 54f;
				window.Area = new Rect(window.Area.TopLeft.x, window.Area.TopLeft.y, window.Area.TopLeft.x + num, window.Area.BottomRight.y);
				Text text = window.GetChildByID(95163905u, recursive: true) as Text;
				if (text != null)
				{
					text.Caption = Responder.Instance.LocalizationModel.FillInTokens(false, buildBuyProduct.CatalogName);
				}
				text = window.GetChildByID(95163906u, recursive: true) as Text;
				if (text != null)
				{
					text.Caption = EAText.GetMoneyString((long)buildBuyProduct.Price);
				}
				Window window2 = window.GetChildByID(95163904u, recursive: true) as Window;
				if (window2 != null)
				{
					ImageDrawable imageDrawable = window2.Drawable as ImageDrawable;
					if (imageDrawable != null)
					{
						imageDrawable.Image = UIManager.GetThumbnailImage(new ThumbnailKey(buildBuyProduct.ProductResourceKey, ThumbnailSize.Medium));
						window2.Invalidate();
					}
				}
				WindowBase childByID = window.GetChildByID(230209760u, recursive: true);
				childByID.Visible = buildBuyProduct.ProductSetID == 2166151339u;
				WindowBase childByID2 = window.GetChildByID(48u, recursive: true);
				childByID2.Visible = false;
				WindowBase childByID3 = window.GetChildByID(49u, recursive: true);
				if (childByID3 != null)
				{
					childByID3.Visible = false;
				}
				WindowBase childByID4 = window.GetChildByID(50u, recursive: true);
				childByID4.Visible = false;
				grid.AddItem(new ItemGridCellItem(window, buildBuyProduct));
				return true;
			}
		}
		else if (current is BuildBuyPreset buildBuyPreset)
		{
			if (mCurrCatalogType == CatalogType.Collections || mBuyModel.GetShowBuyProduct(buildBuyPreset.Product, 32u))
			{
				if (window != null)
				{
					ResourceKeyContentCategory contentCategory = buildBuyPreset.ContentCategory;
					contentCategory |= UIUtils.GetEPContentType(buildBuyPreset.Product.ProductResourceKey);
					if (UIUtils.IsContentTypeDisabled(contentCategory))
					{
						return true;
					}
					CustomContentIcon customContentIcon2 = window.GetChildByID(35u, recursive: true) as CustomContentIcon;
					customContentIcon2.DisposeOnDetach = false;
					customContentIcon2.Visible = true;
					customContentIcon2.ContentType = contentCategory;
					mNumObjectsInGrid++;
					float num2 = 54f;
					window.Area = new Rect(window.Area.TopLeft.x, window.Area.TopLeft.y, window.Area.TopLeft.x + num2, window.Area.BottomRight.y);
					Text text2 = window.GetChildByID(95163905u, recursive: true) as Text;
					if (text2 != null)
					{
						text2.Caption = Responder.Instance.LocalizationModel.FillInTokens(false, buildBuyPreset.Product.CatalogName);
					}
					text2 = window.GetChildByID(95163906u, recursive: true) as Text;
					if (text2 != null)
					{
						text2.Caption = EAText.GetMoneyString((long)buildBuyPreset.Product.Price);
					}
					uint id = 32u;
					Window window3 = window.GetChildByID(id, recursive: true) as Window;
					if (window3 != null)
					{
						ImageDrawable imageDrawable2 = window3.Drawable as ImageDrawable;
						if (imageDrawable2 != null)
						{
							imageDrawable2.Image = UIManager.GetThumbnailImage(new ThumbnailKey(buildBuyPreset.KeyForThumbnail, ThumbnailSize.Medium));
							window3.Invalidate();
						}
					}
					WindowBase childByID5 = window.GetChildByID(230209760u, recursive: true);
					if (childByID5 != null)
					{
						childByID5.Visible = false;
					}
					WindowBase childByID6 = window.GetChildByID(48u, recursive: true);
					if (childByID6 != null)
					{
						childByID6.Visible = false;
					}
					WindowBase childByID7 = window.GetChildByID(49u, recursive: true);
					if (childByID7 != null)
					{
						childByID7.Visible = false;
					}
					WindowBase childByID8 = window.GetChildByID(50u, recursive: true);
					if (childByID8 != null)
					{
						childByID8.Visible = false;
					}
					grid.AddItem(new ItemGridCellItem(window, buildBuyPreset));
				}
				return true;
			}
		}
		else
		{
			if (current is IFeaturedStoreItem featuredStoreItem)
			{
				if (window != null)
				{
					ResourceKeyContentCategory contentType = ResourceKeyContentCategory.kFeaturedStoreItem;
					if (UIUtils.IsContentTypeDisabled(contentType))
					{
						return true;
					}
					CustomContentIcon customContentIcon3 = window.GetChildByID(35u, recursive: true) as CustomContentIcon;
					customContentIcon3.DisposeOnDetach = false;
					customContentIcon3.Visible = true;
					customContentIcon3.ContentType = contentType;
					mNumObjectsInGrid++;
					float num3 = 54f;
					window.Area = new Rect(window.Area.TopLeft.x, window.Area.TopLeft.y, window.Area.TopLeft.x + num3, window.Area.BottomRight.y);
					Text text3 = window.GetChildByID(95163905u, recursive: true) as Text;
					if (text3 != null)
					{
						text3.Caption = featuredStoreItem.Name;
					}
					text3 = window.GetChildByID(95163906u, recursive: true) as Text;
					if (text3 != null)
					{
						text3.Caption = null;
					}
					Window window4 = window.GetChildByID(95163904u, recursive: true) as Window;
					if (window4 != null)
					{
						ImageDrawable imageDrawable3 = window4.Drawable as ImageDrawable;
						if (imageDrawable3 != null)
						{
							imageDrawable3.Image = UIUtils.GetUIImageFromThumbnailKey(featuredStoreItem.ThumbKey);
							window4.Invalidate();
						}
					}
					WindowBase childByID9 = window.GetChildByID(230209760u, recursive: true);
					childByID9.Visible = false;
					WindowBase childByID10 = window.GetChildByID(48u, recursive: true);
					childByID10.Visible = true;
					WindowBase childByID11 = window.GetChildByID(49u, recursive: true);
					if (childByID11 != null)
					{
						childByID11.Visible = false;
					}
					WindowBase childByID12 = window.GetChildByID(50u, recursive: true);
					childByID12.Visible = featuredStoreItem.IsSale;
					grid.AddItem(new ItemGridCellItem(window, featuredStoreItem));
				}
				return true;
			}
			if (current is IBBCollectionData iBBCollectionData && iBBCollectionData.Items.Count != 0)
			{
				if (window != null)
				{
					CustomContentIcon customContentIcon4 = window.GetChildByID(35u, recursive: true) as CustomContentIcon;
					customContentIcon4.DisposeOnDetach = false;
					customContentIcon4.Visible = true;
					customContentIcon4.ContentType = ResourceKeyContentCategory.kPaidDownloadedEA;
					mNumObjectsInGrid++;
					float num4 = 54f;
					window.Area = new Rect(window.Area.TopLeft.x, window.Area.TopLeft.y, window.Area.TopLeft.x + num4, window.Area.BottomRight.y);
					Text text4 = window.GetChildByID(95163905u, recursive: true) as Text;
					if (text4 != null)
					{
						text4.Caption = iBBCollectionData.CollectionName;
					}
					text4 = window.GetChildByID(95163906u, recursive: true) as Text;
					if (text4 != null)
					{
						text4.Caption = null;
					}
					Window window5 = window.GetChildByID(95163904u, recursive: true) as Window;
					if (window5 != null)
					{
						window5.SetImage(iBBCollectionData.IconKey);
					}
					WindowBase childByID13 = window.GetChildByID(230209760u, recursive: true);
					childByID13.Visible = false;
					WindowBase childByID14 = window.GetChildByID(48u, recursive: true);
					childByID14.Visible = false;
					WindowBase childByID15 = window.GetChildByID(49u, recursive: true);
					if (childByID15 != null)
					{
						childByID15.Visible = false;
					}
					WindowBase childByID16 = window.GetChildByID(50u, recursive: true);
					childByID16.Visible = false;
					grid.AddItem(new ItemGridCellItem(window, iBBCollectionData));
				}
			}
			else
			{
				base.Tick += GridCleanupTick;
			}
		}
		return false;
	}

	private void GridCleanupTick(WindowBase sender, UIEventArgs eventArgs)
	{
		int availableFunds = Responder.Instance.BuyModel.AvailableFunds;
		UpdateGridItemTint(availableFunds);
		if (mbFilter && mCatalogGrid.Count == 0)
		{
			SetCustomContentFilter(filter: false);
		}
		else
		{
			UpdateFilterButtonState();
			int count = ((mCurrCatalogType == CatalogType.Inventory) ? 2147483646 : mCatalogGrid.Count);
			ResizeCatalogGrid(mCatalogGrid, count);
			AdjustForGridScrollbars();
		}
		base.Tick -= GridCleanupTick;
	}

	private void ResizeGrid(uint numItems)
	{
		float num = mCatalogGrid.CellPadding.Width + mCatalogGrid.CellPadding.TopLeft.x * 2f;
		float num2 = mCatalogGrid.GridPadding.TopLeft.x + mCatalogGrid.GridPadding.BottomRight.x;
		float num3 = mCatalogGrid.CellArea.x + num;
		float num4 = 0f;
		num4 = ((!mbUseBackButton && mCurrCatalogType != CatalogType.Inventory) ? mCatalogSubsetSelectionWin.Area.BottomRight.x : mMiddlePuckControlsStartMarker.Area.TopLeft.x);
		if (mMiddlePuckWin == null || mMiddlePuckWin.Parent == null)
		{
			return;
		}
		float num5 = mMiddlePuckWin.Position.x + mMiddlePuckWin.Parent.Position.x;
		float num6 = PUCK_EXTRA;
		if (mCurrCatalogType == CatalogType.Inventory)
		{
			num6 = PUCK_EXTRA_INVENTORY;
		}
		float num7 = UIManager.GetSceneWindow().Area.Width - num5;
		float num8 = num7 - num4 - (float)SCROLL_BAR_WIDTH - num6;
		uint num9 = (uint)((num8 - num2) / num3);
		if (num9 < 1)
		{
			num9 = 1u;
		}
		uint num10 = 0u;
		if (mCurrCatalogType == CatalogType.ByCategory)
		{
			num10 = (uint)GRID_CATEGORY_CONCISE_DIMENSIONS.y;
		}
		else if (mCurrCatalogType == CatalogType.ByRoom)
		{
			num10 = (uint)GRID_ROOM_CONCISE_DIMENSIONS.y;
		}
		else if (mCurrCatalogType == CatalogType.Inventory)
		{
			num10 = (uint)GRID_INVENTORY_CONCISE_DIMENSIONS.y;
		}
		if (num10 < 1)
		{
			num10 = 1u;
		}
		uint num11 = (numItems + 1) / 2;
		uint num12 = num11;
		if (num11 > num9)
		{
			num12 = num9;
			num11 = num9;
		}
		uint visibleRows = num10;
		bool flag = num12 == num9;
		uint num13 = (uint)((float)num12 * num3 + num2 + (float)(flag ? SCROLL_BAR_WIDTH : 0u));
		uint num14 = (uint)(num4 + (float)num13 + num6);
		if (mTabContainer != null)
		{
			uint num15 = (uint)(mTabContainer.Area.BottomRight.x + num6);
			if (num15 > num14)
			{
				num14 = num15;
			}
		}
		if (num14 < MIDDLE_PUCK_MIN_SIZE)
		{
			num14 = MIDDLE_PUCK_MIN_SIZE;
		}
		if (num14 > (uint)num7)
		{
			num14 = (uint)num7;
		}
		mCatalogGrid.VisibleColumns = num12;
		mCatalogGrid.VisibleRows = visibleRows;
		UpdateMiddlePuckSize(bUseProdidedSize: true, num14);
	}

	private void AdjustForGridScrollbars()
	{
	}

	private void UpdateFilterButtonState()
	{
		if (mCatalogGrid == null)
		{
			return;
		}
		Button button = mCatalogGrid.Tag as Button;
		if (!(button == null))
		{
			bool flag = button.Tag != null && (bool)button.Tag;
			button.Enabled = flag;
			if (!flag)
			{
				button.Selected = false;
				mCatalogProductFilter.Visible = false;
				mCatalogProductFilter.Reset();
			}
		}
	}

	private bool SelectCatalogGridItem(BuildBuyProduct productToSelect, bool bProcessChange)
	{
		if (mCatalogGrid != null && productToSelect != null && mCatalogGrid.SelectByComparableTag(productToSelect, bShowImmediate: true) && bProcessChange)
		{
			OnCatalogGridSelect(mCatalogGrid, new ItemGridCellClickEvent(mCatalogGrid, productToSelect, MouseKeys.kMouseLeft, Modifiers.kModifierMaskNone, doubleClick: false));
		}
		return false;
	}

	private bool UpdateGridItemTint(int funds)
	{
		if (mCatalogGrid != null && mCurrCatalogType != CatalogType.Inventory)
		{
			foreach (ItemGridCellItem item in mCatalogGrid.Items)
			{
				BuildBuyProduct buildBuyProduct = item.mTag as BuildBuyProduct;
				if (item.mTag is BuildBuyPreset buildBuyPreset)
				{
					buildBuyProduct = buildBuyPreset.Product;
				}
				if (buildBuyProduct != null && item.mWin != null)
				{
					bool flag = buildBuyProduct.Price <= (float)funds;
					if ((mRoomCategoryFlagsToExclude & buildBuyProduct.RoomTypeFlags) != 0)
					{
						item.mWin.ShadeColor = new Color(4288256409u);
						item.mWin.Enabled = false;
					}
					else if (flag || mbNoCharge)
					{
						item.mWin.ShadeColor = new Color(uint.MaxValue);
					}
					else if (!mbNoCharge)
					{
						item.mWin.ShadeColor = new Color(4294932343u);
					}
				}
			}
		}
		return false;
	}

	private void OnModeChangeHandler(PuckController.Mode newMode)
	{
		switch (newMode)
		{
		case PuckController.Mode.Build:
			mBuyModel.TransitionToBuildMode(mLotId, null);
			break;
		default:
			mBuyModel.ExitBuyMode();
			break;
		case PuckController.Mode.Buy:
			break;
		}
	}

	private void OnMouseUp(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		Button button = mCatalogGrid.Tag as Button;
		if (button != null && mCatalogProductFilter.Visible && !mCatalogProductFilter.Area.Contains(eventArgs.MousePosition))
		{
			button.Selected = false;
			mCatalogProductFilter.Visible = false;
		}
	}

	private void OnFilterButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		Button button = mCatalogGrid.Tag as Button;
		if (button == null)
		{
			mCatalogProductFilter.Visible = false;
		}
		else if (button.Selected)
		{
			UIManager.Reparent(mCatalogProductFilter, button, preserveArea: true);
			mCatalogProductFilter.Visible = true;
			HideCatalogPreviwPanel();
		}
		else
		{
			mCatalogProductFilter.Visible = false;
		}
	}

	private void OnShopModeButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		changingShopMode = true;
		bool flag = !mBuyModel.IsInShopMode();
		mBuyModel.SetShopMode(flag, OnSimPointsChanged);
		mButtonShopModeSortByFunction.Selected = flag;
		mButtonShopModeSortByRoom.Selected = flag;
		mButtonShopModeNotable.Selected = flag;
		mButtonShopModeEmpty.Selected = flag;
		mShopModeByFunctionBorder.Visible = flag;
		mShopModeByRoomBorder.Visible = flag;
		mShopModeEmptyBorder.Visible = flag;
		mShopModeNotableBorder.Visible = flag;
		mSimPointsWindow.Visible = flag;
		mButtonFilterSortByRoom.Visible = !flag;
		mButtonFilterSortByFunction.Visible = !flag;
		mCatalogStoreNotableModeButton.Visible = flag;
		mCatalogProductFilter.Visible = false;
		mCatalogProductFilter.Reset();
		if (flag)
		{
			mCatalogProductFilter.EnterStoreMode();
		}
		if (!flag && mCurrCatalogType == CatalogType.StoreNotable)
		{
			SelectCatalog(sCatalogList[0]);
			mCatalogRoomModeButton.Selected = true;
		}
		RepopulateTabs();
	}

	private void OnSimPointsChanged()
	{
		mSimPointBalance.Caption = UserToolUtils.GetSimPointBalance().ToString();
	}

	private void RepopulateTabs()
	{
		List<StoreModeTabData> list = new List<StoreModeTabData>();
		foreach (TabControl tab2 in mTabContainer.TabList)
		{
			StoreModeTabData item = new StoreModeTabData(tab2);
			list.Add(item);
		}
		mTabContainer.TabSelect -= OnTabSelect;
		mTabContainer.RemoveAllTabs();
		TabControl tab = null;
		foreach (StoreModeTabData item2 in list)
		{
			string text = "TabControlInstance";
			if (mBuyModel.IsInShopMode())
			{
				text = "Store" + text;
			}
			ResourceKey resKey = ResourceKey.CreateUILayoutKey(text, 0u);
			TabControl tabControl = UIManager.LoadLayout(resKey).GetWindowByExportID(1) as TabControl;
			tabControl.Tag = item2.Tag;
			tabControl.TooltipText = item2.TooltipText;
			mTabContainer.AddTab(tabControl);
			tabControl.SoundGroup = item2.SoundGroup;
			tabControl.Icon = item2.Icon;
			tabControl.Panel = item2.Panel;
			tabControl.Invalidate();
			if (item2.Selected)
			{
				tab = tabControl;
			}
		}
		mTabContainer.Invalidate();
		mTabContainer.SelectTab(tab);
		mTabContainer.TabSelect += OnTabSelect;
	}

	private void OnBuySimPointsClicked(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		Simulator.AddObject(new OneShotFunctionTask(InGameBrowser.ShowBuySimPointsPage));
	}

	private void OnBuyButtonFocusAcquired(WindowBase sender, UIFocusChangeEventArgs eventArgs)
	{
		if (eventArgs.FocusChangeWindow == sender && eventArgs.InputContext == InputContext.kICMouse)
		{
			WindowBase childByIndex = sender.GetChildByIndex(0u);
			sender.Caption = string.Empty;
			childByIndex.Visible = true;
		}
	}

	private void OnBuyButtonFocusLost(WindowBase sender, UIFocusChangeEventArgs eventArgs)
	{
		if (eventArgs.FocusChangeWindow == sender)
		{
			WindowBase childByIndex = sender.GetChildByIndex(0u);
			sender.Caption = Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/Buy/Store:SimPoints");
			childByIndex.Visible = false;
		}
	}

	public void UserToolUtils_OnCollectionChanged()
	{
		PopulateCollectionGrid();
	}

	private void OnEditSingleCollectionAccepted(ulong collectionId)
	{
		PopulateCollectionGrid();
	}

	private void OnCollectionGridItemClick(WindowBase sender, ItemGridCellClickEvent itemClicked)
	{
		if (itemClicked.mButton == MouseKeys.kMouseLeft && mCollectionGrid.SelectedItem >= 0 && mCollectionGrid.SelectedItem < mCollectionGrid.Items.Count)
		{
			IBBCollectionData iBBCollectionData = mCollectionGrid.Items[mCollectionGrid.SelectedItem].mTag as IBBCollectionData;
			EditCollectionEnded(iBBCollectionData.CollectionId);
			mCollectionBackgroundWindow.Visible = false;
			mCollectionCatalogWindow.Visible = true;
			mDeleteCollectionButton.Enabled = true;
			mEditCollectionButton.Enabled = true;
		}
	}

	private void OnOrganizeCollectionsClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		OrganizeCollectionsDialog.Show(OnEditSingleCollectionAccepted, 0uL, showCancelButton: true);
	}

	private void OnDeleteCollectionClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (mCollectionGrid.SelectedItem >= 0 && mCollectionGrid.SelectedItem < mCollectionGrid.Items.Count)
		{
			IBBCollectionData param = mCollectionGrid.Items[mCollectionGrid.SelectedItem].mTag as IBBCollectionData;
			Simulator.AddObject(new OneShotFunctionWithParams(DeleteConfirmTask, param));
		}
	}

	private void DeleteConfirmTask(object arg)
	{
		if (arg is IBBCollectionData iBBCollectionData)
		{
			string promptText = Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/BuildBuy/DeleteCollectionDialog:Title", iBBCollectionData.CollectionName);
			string buttonTrue = Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/Global:Yes");
			string buttonFalse = Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/Global:No");
			if (TwoButtonDialog.Show(promptText, buttonTrue, buttonFalse))
			{
				UserToolUtils.DeleteCollection(iBBCollectionData.CollectionId, bSendCollectionChangedEvent: true);
				PopulateCollectionGrid();
				mDeleteCollectionButton.Enabled = false;
				mEditCollectionButton.Enabled = false;
				mCollectionBackgroundWindow.Visible = true;
				mCollectionCatalogWindow.Visible = false;
			}
		}
	}

	private void OnEditCollectionClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		eventArgs.Handled = true;
		if (mCollectionGrid.SelectedItem >= 0 && mCollectionGrid.SelectedItem < mCollectionGrid.Items.Count)
		{
			IBBCollectionData iBBCollectionData = mCollectionGrid.Items[mCollectionGrid.SelectedItem].mTag as IBBCollectionData;
			EditCollectionDialog.Show(iBBCollectionData.CollectionId, OnEditSingleCollectionAccepted, null);
		}
	}

	private void OnNewCollectionClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		eventArgs.Handled = true;
		EditCollectionDialog.Show(0uL, OnEditSingleCollectionAccepted, OnNewSingleCollectionCanceled);
	}

	private void OnNewSingleCollectionCanceled(ulong collectionId)
	{
		UserToolUtils.DeleteCollection(collectionId, bSendCollectionChangedEvent: false);
		PopulateCollectionGrid();
	}

	private void OnDeleteItemFromCollectionClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		object selectedTag = mCatalogGrid.SelectedTag;
		if (selectedTag != null && CollectionIndex != -1 && selectedTag is BuildBuyPreset buildBuyPreset)
		{
			_ = mCatalogGrid.SelectedItem;
			UserToolUtils.UpdateItemInCollection(bAdd: false, CollectionId, buildBuyPreset.Product.ProductResourceKey, buildBuyPreset.ID);
			RepopulateCatalogGrid();
			sController.OnBuildBuyGenericEvent(null, new UserToolUtils.BuildBuyGenericEventArgs(1u, 0u, 0u));
		}
	}

	private void OnOrganizeCollectionItemsClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (mCollectionGrid.SelectedItem >= 0 && mCollectionGrid.SelectedItem < mCollectionGrid.Items.Count)
		{
			IBBCollectionData iBBCollectionData = mCollectionGrid.Items[mCollectionGrid.SelectedItem].mTag as IBBCollectionData;
			OrganizeCollectionsDialog.Show(OnOrganizeCollectionItemsAccepted, iBBCollectionData.CollectionId, showCancelButton: true);
		}
	}

	private void OnOrganizeCollectionItemsAccepted(ulong collection)
	{
		OnCatalogButtonClick(mCollectionButton, new UIButtonClickEventArgs());
	}

	private void CatalogProductFilterChanged()
	{
		RepopulateCatalogGrid();
		Button button = mCatalogGrid.Tag as Button;
		if (!(button == null))
		{
			string text = "glb_i_cc_product_filter";
			if (mCatalogProductFilter.Filtered)
			{
				text += "_ac";
			}
			ResourceKey.CreatePNGKey(text, 0u);
			UIImage image = UIManager.LoadUIImage(ResourceKey.CreatePNGKey(text, 0u));
			((button.Drawable as MultiDrawable)[1u] as IconDrawable).Image = image;
		}
	}

	private void OnNewContentInstalled(string message)
	{
		RepopulateCatalogGrid();
	}

	private void OnFeaturedItemRemoveErrorHandler(ulong instanceID)
	{
		if (!(mCatalogGrid != null))
		{
			return;
		}
		using List<ItemGridCellItem>.Enumerator enumerator = mCatalogGrid.Items.GetEnumerator();
		while (enumerator.MoveNext() && enumerator.Current.mTag is IFeaturedStoreItem featuredStoreItem)
		{
			if (featuredStoreItem.InstanceID == instanceID)
			{
				OnNewContentInstalled(null);
				break;
			}
		}
	}

	private void SetCustomContentFilter(bool filter)
	{
		mbFilter = filter;
		mButtonFilterSortByRoom.Selected = mbFilter;
		mButtonFilterSortByFunction.Selected = mbFilter;
		RepopulateCatalogGrid();
	}

	private void ClearCategorySelection()
	{
		if (!(mCategorySelectionPanel != null))
		{
			return;
		}
		uint num = 0u;
		WindowBase childByIndex = mCategorySelectionPanel.GetChildByIndex(num);
		while (childByIndex != null)
		{
			Button button = childByIndex as Button;
			if (button != null)
			{
				button.Selected = false;
			}
			childByIndex = mCategorySelectionPanel.GetChildByIndex(++num);
		}
	}

	private void OnCatalogExpandChanged()
	{
		UpdateCatalogPreviewHeight();
	}

	private void SelectCatalog(Catalog catalog)
	{
		if (mExpandableCatalogGrid != null)
		{
			mExpandableCatalogGrid.ExpandChanged -= OnCatalogExpandChanged;
			mExpandableCatalogGrid.Expanded = false;
		}
		mWindowSortByRoom.Visible = false;
		mWindowSortByRoomEmpty.Visible = false;
		mWindowSortByFunction.Visible = catalog.mCatalogType == CatalogType.ByCategory;
		mWindowFamilyInventory.Visible = catalog.mCatalogType == CatalogType.Inventory;
		mCollectionWindow.Visible = catalog.mCatalogType == CatalogType.Collections;
		mWindowStoreNotable.Visible = catalog.mCatalogType == CatalogType.StoreNotable;
		if (catalog.mCatalogType == CatalogType.ByCategory)
		{
			mCatalogGrid = mGridSortByFunction.Grid;
			mExpandableCatalogGrid = mGridSortByFunction;
			mGridSortByFunction.Expanded = false;
			mCatalogGrid.Tag = mButtonFilterSortByFunction;
			mButtonFilterSortByFunction.Selected = mbFilter;
			mTabContainerSortByRoom.Visible = false;
			mTabContainer = mTabContainerSortByFunction;
			mbUseBackButton = false;
			HideCatalogSubsetSelectionWindowChildren();
			mCategorySelectionPanel.Visible = true;
			mCatalogSubsetSelectionWin.Visible = true;
			mTabContainer.Visible = false;
			mCatalogGrid.Visible = false;
			mTabContainer.RemoveAllTabs();
			ClearCategorySelection();
			if (mCurrCatalogType != catalog.mCatalogType)
			{
				SetInventoryMode(bTurnOn: false);
				RegisterBuyModeHandToolEvents();
				mCurrCatalogType = catalog.mCatalogType;
			}
			SelectHandTool();
			ResetHandTool();
			ShowCatalogGrid(bShow: false);
			UpdateMiddlePuckSize(bUseProdidedSize: false, 0f);
			if (mCurrCategoryFilter == BUY_CATEGORY_ALL || mCurrCategoryFilter == 0)
			{
				OpenDefaultByCategoryObject();
			}
		}
		else if (catalog.mCatalogType == CatalogType.ByRoom)
		{
			mCatalogGrid = mGridSortByRoom.Grid;
			mExpandableCatalogGrid = mGridSortByRoom;
			mGridSortByRoom.Expanded = false;
			mCatalogGrid.Tag = mButtonFilterSortByRoom;
			mButtonFilterSortByRoom.Selected = mbFilter;
			mTabContainer = mTabContainerSortByRoom;
			mbUseBackButton = false;
			mTabContainer.RemoveAllTabs();
			HideCatalogSubsetSelectionWindowChildren();
			mCategorySelectionPanel.Visible = false;
			mCatalogSubsetSelectionWin.Visible = true;
			mCatalogGrid.Visible = false;
			mTabContainer.Visible = true;
			uint lastRoomFilter = mBuyModel.GetLastRoomFilter();
			foreach (Room mRoom in catalog.mRoomList)
			{
				if (mRoom.mName != string.Empty)
				{
					AddTabControl(mRoom);
				}
			}
			mTabContainer.Flush();
			SelectTabMatchingFilter(lastRoomFilter, 0uL);
			if (mCurrCatalogType != catalog.mCatalogType)
			{
				mCurrCatalogType = catalog.mCatalogType;
				SetInventoryMode(bTurnOn: false);
				RegisterBuyModeHandToolEvents();
			}
			SelectHandTool();
			ResetHandTool();
			ShowCatalogGrid(bShow: false);
			UpdateMiddlePuckSize(bUseProdidedSize: false, 0f);
		}
		else if (catalog.mCatalogType == CatalogType.Inventory)
		{
			mCatalogGrid = mGridInventory.Grid;
			mExpandableCatalogGrid = mGridInventory;
			mGridInventory.Expanded = false;
			mTabContainerSortByRoom.Visible = false;
			mbUseBackButton = false;
			mCatalogSubsetSelectionWin.Visible = false;
			mCurrCategoryFilter = BUY_CATEGORY_ALL;
			if (mTabContainer == null)
			{
				mTabContainer = mTabContainerSortByFunction;
			}
			if (mTabContainer != null)
			{
				mTabContainer.RemoveAllTabs();
			}
			mCurrCatalogType = catalog.mCatalogType;
			UnregisterBuyModeHandToolEvents();
			SetInventoryMode(bTurnOn: true);
			UpdateMiddlePuckSize(bUseProdidedSize: false, 0f);
			ShowCatalogGrid(bShow: true);
		}
		else if (catalog.mCatalogType == CatalogType.Collections)
		{
			mCatalogGrid = mGridCollection.Grid;
			mExpandableCatalogGrid = mGridCollection;
			mGridCollection.Expanded = false;
			mCatalogGrid.Tag = mButtonFilterCollection;
			mButtonFilterCollection.Selected = mbFilter;
			mCurrCategoryFilter = BUY_CATEGORY_ALL;
			mTabContainerSortByRoom.Visible = false;
			mbUseBackButton = false;
			mCatalogSubsetSelectionWin.Visible = false;
			mFamilyInventoryInstructionText.Visible = false;
			mFamilyInventorySellAllButton.Enabled = false;
			if (mTabContainer == null)
			{
				mTabContainer = mTabContainerSortByFunction;
			}
			if (mTabContainer != null)
			{
				mTabContainer.RemoveAllTabs();
			}
			if (mCurrCatalogType != catalog.mCatalogType)
			{
				mCurrCatalogType = catalog.mCatalogType;
				SetInventoryMode(bTurnOn: false);
			}
			UpdateMiddlePuckSize(bUseProdidedSize: false, 0f);
			ShowCatalogGrid(bShow: true);
		}
		else if (catalog.mCatalogType == CatalogType.StoreNotable)
		{
			mCatalogGrid = mGridStoreNotable.Grid;
			mExpandableCatalogGrid = mGridStoreNotable;
			mGridCollection.Expanded = false;
			mTabContainerSortByRoom.Visible = false;
			mbUseBackButton = false;
			mCatalogSubsetSelectionWin.Visible = false;
			mFamilyInventoryInstructionText.Visible = false;
			mFamilyInventorySellAllButton.Enabled = false;
			mCurrCategoryFilter = BUY_CATEGORY_ALL;
			if (mTabContainer == null)
			{
				mTabContainer = mTabContainerSortByFunction;
			}
			if (mTabContainer != null)
			{
				mTabContainer.RemoveAllTabs();
			}
			if (mCurrCatalogType != catalog.mCatalogType)
			{
				mCurrCatalogType = catalog.mCatalogType;
				SetInventoryMode(bTurnOn: false);
			}
			UpdateMiddlePuckSize(bUseProdidedSize: false, 0f);
			ShowCatalogGrid(bShow: true);
		}
		UpdateCatalogPreviewHeight();
		if (mExpandableCatalogGrid != null)
		{
			mExpandableCatalogGrid.ExpandChanged += OnCatalogExpandChanged;
		}
	}

	private void ShowAllItems(uint category, uint buttonId)
	{
		if (mExpandableCatalogGrid != null)
		{
			mExpandableCatalogGrid.ExpandChanged -= OnCatalogExpandChanged;
			mExpandableCatalogGrid.Expanded = false;
		}
		mExpandableCatalogGrid = null;
		mCatalogGrid = mGridDebug;
		Button button = GetChildByID(mBuyModel.GetBuildCurrCatalogButtonId(), recursive: true) as Button;
		button.Selected = false;
		mTabContainer.RemoveAllTabs();
		mCurrCatalogType = CatalogType.ByCategory;
		mbUseBackButton = true;
		mBuyModel.SetBuildCurrCatalogButtonId(95515392u);
		mCurrCategoryFilter = category;
		mCurrSubCategoryFilter = BUY_SUBCATEGORY_ALL;
		mCurrSubCategory2Filter = BUY_SUBCATEGORY_ALL;
		mCurrRoomSubCategoryFilterParts = null;
		mCurrRoomSubCategoryFilter = BUY_ROOM_SUBCATEGORY_ALL;
		mCurrRoomFilter = ROOM_CATEGORY_ALL;
		mBuyModel.SetLastRoomFilter(mCurrRoomFilter);
		mBuyModel.SetLastCategoryFilter(95515392u, mCurrCategoryFilter);
		mBuyModel.SetLastSubCategoryFilter(mCurrCategoryFilter, mCurrSubCategoryFilter, mCurrSubCategory2Filter);
		RepopulateCatalogGrid();
		ShowCatalogGrid(bShow: true);
	}

	private void HideCatalogSubsetSelectionWindowChildren()
	{
		if (mCatalogSubsetSelectionWin != null)
		{
			uint num = 0u;
			WindowBase childByIndex = mCatalogSubsetSelectionWin.GetChildByIndex(num);
			while (childByIndex != null)
			{
				childByIndex.Visible = false;
				childByIndex = mCatalogSubsetSelectionWin.GetChildByIndex(++num);
			}
		}
	}

	private bool SelectSkewerTab(uint categoryFlag)
	{
		Button button = GetChildByID(95515393u, recursive: true) as Button;
		if (button != null)
		{
			button.Selected = true;
			OnCatalogButtonClick(button, null);
		}
		if (mCategorySelectionPanel != null)
		{
			uint num = 0u;
			WindowBase childByIndex = mCategorySelectionPanel.GetChildByIndex(num);
			while (childByIndex != null)
			{
				Button button2 = childByIndex as Button;
				if (button2 != null && button2.Tag is Category)
				{
					uint num2 = (uint)(1 << (int)((Category)button2.Tag).mFlagBit);
					if ((num2 & categoryFlag) == num2)
					{
						button2.Selected = true;
						OnCategoryButtonClick(button2, null);
						return true;
					}
				}
				childByIndex = mCategorySelectionPanel.GetChildByIndex(++num);
			}
		}
		return false;
	}

	private void OnSelectCategory(Category category)
	{
		mCurrRoomFilter = ROOM_CATEGORY_ALL;
		mCurrCategoryFilter = ((category.mName == "All") ? BUY_CATEGORY_ALL : ((uint)(1 << (int)category.mFlagBit)));
		if (mCurrCategoryFilter == 8192)
		{
			Responder.Instance.TutorialModel.TriggerTutorial(TutorialTriggers.Vehicles);
		}
		mBuyModel.SetLastCategoryFilter(mBuyModel.GetBuildCurrCatalogButtonId(), mCurrCategoryFilter);
		mCurrSubCategoryFilter = BUY_SUBCATEGORY_ALL;
		mCurrSubCategory2Filter = BUY_SUBCATEGORY_ALL;
		mCurrRoomSubCategoryFilter = BUY_ROOM_SUBCATEGORY_ALL;
		mCurrRoomSubCategoryFilterParts = null;
		mTabContainer.RemoveAllTabs();
		ulong value = 0uL;
		ulong value2 = 0uL;
		bool lastSubCategoryFilter = mBuyModel.GetLastSubCategoryFilter(mCurrCategoryFilter, ref value, ref value2);
		ResourceKey kInvalidResourceKey = ResourceKey.kInvalidResourceKey;
		TabControl tabControl = null;
		foreach (SubCategory mSubCategory in category.mSubCategoryList)
		{
			ulong num = 0uL;
			ulong num2 = 0uL;
			if (mSubCategory.mFlagBit <= BUY_SUBCATEGORY_HIGHEST_BIT)
			{
				num = (ulong)(1L << (int)mSubCategory.mFlagBit);
			}
			else
			{
				num2 = (ulong)(1L << mSubCategory.mFlagBit - BUY_SUBCATEGORY_HIGHEST_BIT);
			}
			if ((num & 0x1F80010010040102L) != 0)
			{
				List<object> bBFeaturedStoreItems = Responder.Instance.StoreUI.GetBBFeaturedStoreItems(mCurrCategoryFilter, BUILD_CATEGORY_ALL, num, BUY_SUBCATEGORY_ALL, mCurrRoomSubCategoryFilter, 0uL, mCurrRoomFilter, mRoomCategoryFlagsToExclude, 0u);
				bBFeaturedStoreItems.AddRange(UserToolUtils.GetObjectProductListFiltered(mCurrCategoryFilter, BUILD_CATEGORY_ALL, num, BUY_SUBCATEGORY_ALL, mCurrRoomSubCategoryFilter, 0uL, mCurrRoomFilter, mRoomCategoryFlagsToExclude, 0u));
				if (bBFeaturedStoreItems.Count == 0)
				{
					continue;
				}
			}
			else if ((num2 & 8) != 0)
			{
				List<object> bBFeaturedStoreItems2 = Responder.Instance.StoreUI.GetBBFeaturedStoreItems(mCurrCategoryFilter, BUILD_CATEGORY_ALL, BUY_SUBCATEGORY_ALL, num2, mCurrRoomSubCategoryFilter, 0uL, mCurrRoomFilter, mRoomCategoryFlagsToExclude, 0u);
				bBFeaturedStoreItems2.AddRange(UserToolUtils.GetObjectProductListFiltered(mCurrCategoryFilter, BUILD_CATEGORY_ALL, BUY_SUBCATEGORY_ALL, num2, mCurrRoomSubCategoryFilter, 0uL, mCurrRoomFilter, mRoomCategoryFlagsToExclude, 0u));
				if (bBFeaturedStoreItems2.Count == 0)
				{
					continue;
				}
			}
			if (!GameUtils.IsInstalled(ProductVersion.EP1) && (num & 0x10) != 0)
			{
				List<object> bBFeaturedStoreItems3 = Responder.Instance.StoreUI.GetBBFeaturedStoreItems(mCurrCategoryFilter, BUILD_CATEGORY_ALL, num, num2, mCurrRoomSubCategoryFilter, 0uL, mCurrRoomFilter, mRoomCategoryFlagsToExclude, 0u);
				bBFeaturedStoreItems3.AddRange(UserToolUtils.GetObjectProductListFiltered(mCurrCategoryFilter, BUILD_CATEGORY_ALL, num, num2, mCurrRoomSubCategoryFilter, 0uL, mCurrRoomFilter, mRoomCategoryFlagsToExclude, 0u));
				if (bBFeaturedStoreItems3.Count == 0)
				{
					continue;
				}
			}
			if (!GameUtils.IsInstalled(ProductVersion.EP10) && ((num2 & 0x10) != 0 || (num2 & 0x40) != 0))
			{
				List<object> bBFeaturedStoreItems4 = Responder.Instance.StoreUI.GetBBFeaturedStoreItems(mCurrCategoryFilter, BUILD_CATEGORY_ALL, BUY_SUBCATEGORY_ALL, num2, mCurrRoomSubCategoryFilter, 0uL, mCurrRoomFilter, mRoomCategoryFlagsToExclude, 0u);
				bBFeaturedStoreItems4.AddRange(UserToolUtils.GetObjectProductListFiltered(mCurrCategoryFilter, BUILD_CATEGORY_ALL, BUY_SUBCATEGORY_ALL, num2, mCurrRoomSubCategoryFilter, 0uL, mCurrRoomFilter, mRoomCategoryFlagsToExclude, 0u));
				if (bBFeaturedStoreItems4.Count == 0)
				{
					continue;
				}
			}
			if ((num & 0x80000000000L) == 0)
			{
				string text = "TabControlInstance";
				if (mBuyModel.IsInShopMode())
				{
					text = "Store" + text;
				}
				kInvalidResourceKey = ResourceKey.CreateUILayoutKey(text, 0u);
				tabControl = UIManager.LoadLayout(kInvalidResourceKey).GetWindowByExportID(1) as TabControl;
				tabControl.Tag = mSubCategory;
				tabControl.TooltipText = mSubCategory.mLocalizedName;
				mTabContainer.AddTab(tabControl);
				if (mSubCategory.mImageKey.InstanceId != 0)
				{
					tabControl.Icon = UIManager.LoadUIImage(mSubCategory.mImageKey);
				}
			}
		}
		if ((long)(1 << (int)category.mFlagBit) != 1073741824)
		{
			string text2 = "TabControlInstance";
			if (mBuyModel.IsInShopMode())
			{
				text2 = "Store" + text2;
			}
			kInvalidResourceKey = ResourceKey.CreateUILayoutKey(text2, 0u);
			tabControl = UIManager.LoadLayout(kInvalidResourceKey).GetWindowByExportID(1) as TabControl;
			tabControl.Tag = null;
			tabControl.TooltipText = Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/Buy/Catalog/All:All");
			mTabContainer.AddTab(tabControl);
			ResourceKey resourceKey = ResourceKey.CreatePNGKey("glb_i_all_r2", 0u);
			if (resourceKey != ResourceKey.kInvalidResourceKey)
			{
				tabControl.Icon = UIManager.LoadUIImage(resourceKey);
			}
		}
		mTabContainer.Flush();
		if (lastSubCategoryFilter)
		{
			SelectTabMatchingFilter(value, value2);
		}
		ShowCatalogGrid(bShow: true);
	}

	private bool SelectTab(ulong flag, ulong flag2)
	{
		uint num = 0u;
		WindowBase childByIndex = mTabContainer.GetChildByIndex(num);
		while (childByIndex != null)
		{
			TabControl tabControl = childByIndex as TabControl;
			if (tabControl != null)
			{
				if (tabControl.Tag is Room)
				{
					ulong num2 = (ulong)(1L << (int)((Room)tabControl.Tag).mFlagBit);
					if ((num2 & flag) == num2)
					{
						mTabContainer.SelectTab(tabControl);
						mTabContainer.Flush();
						return true;
					}
				}
				else if (tabControl.Tag is SubCategory)
				{
					SubCategory subCategory = (SubCategory)tabControl.Tag;
					ulong num3 = 0uL;
					if (subCategory.mFlagBit <= BUY_SUBCATEGORY_HIGHEST_BIT)
					{
						num3 = (ulong)(1L << (int)subCategory.mFlagBit);
						if ((num3 & flag) == num3)
						{
							mTabContainer.SelectTab(tabControl);
							mTabContainer.Flush();
							return true;
						}
					}
					else
					{
						num3 = (ulong)(1L << subCategory.mFlagBit - BUY_SUBCATEGORY_HIGHEST_BIT);
						if ((num3 & flag2) == num3)
						{
							mTabContainer.SelectTab(tabControl);
							mTabContainer.Flush();
							return true;
						}
					}
				}
			}
			childByIndex = mTabContainer.GetChildByIndex(++num);
		}
		return false;
	}

	private void OnRoomTabSelected(Room room)
	{
		mCurrRoomFilter = (uint)(1 << (int)room.mFlagBit);
		mBuyModel.SetLastRoomFilter(mCurrRoomFilter);
		mCurrCategoryFilter = BUY_CATEGORY_ALL;
		mCurrRoomSubCategoryFilter = BUY_ROOM_SUBCATEGORY_ALL;
		mCurrRoomSubCategoryFilterParts = null;
		if (mCurrSelectedByRoomButton != null)
		{
			mCurrSelectedByRoomButton.Selected = false;
			mCurrSelectedByRoomButton = null;
		}
		mCurrSubCategoryFilter = BUY_SUBCATEGORY_ALL;
		mCurrSubCategory2Filter = BUY_SUBCATEGORY_ALL;
		mCurrRoomSubCategoryFilter = BUY_ROOM_SUBCATEGORY_ALL;
		mCurrRoomSubCategoryFilterParts = null;
	}

	private void AddTabControl(Room room)
	{
		string text = "TabControlInstance";
		if (mBuyModel.IsInShopMode())
		{
			text = "Store" + text;
		}
		ResourceKey resKey = ResourceKey.CreateUILayoutKey(text, 0u);
		TabControl tabControl = UIManager.LoadLayout(resKey).GetWindowByExportID(1) as TabControl;
		tabControl.Tag = room;
		tabControl.TooltipText = room.mLocalizedName;
		mTabContainer.AddTab(tabControl);
		tabControl.SoundGroup = 4u;
		if (room.mImageKey.InstanceId != 0)
		{
			tabControl.Icon = UIManager.LoadUIImage(room.mImageKey);
		}
		if (mCatalogSubsetSelectionWin != null)
		{
			Window window = mCatalogSubsetSelectionWin.GetChildByID(room.mFlagBit, recursive: false) as Window;
			if (window != null)
			{
				tabControl.Panel = window;
			}
		}
	}

	private bool SelectTabMatchingFilter(ulong filter, ulong filter2)
	{
		if (filter == 0)
		{
			return false;
		}
		if (!TutorialControlMask.IsVisible(TutorialControlMask.ControlIds.Categories))
		{
			filter = 2uL;
		}
		uint num = 0u;
		WindowBase childByIndex = mTabContainer.GetChildByIndex(num);
		while (childByIndex != null)
		{
			TabControl tabControl = childByIndex as TabControl;
			if (tabControl != null)
			{
				if (tabControl.Tag is Room)
				{
					if (filter == (ulong)(1L << (int)((Room)tabControl.Tag).mFlagBit))
					{
						mTabContainer.SelectTab(tabControl);
						return true;
					}
				}
				else if (tabControl.Tag is SubCategory)
				{
					SubCategory subCategory = (SubCategory)tabControl.Tag;
					if (subCategory.mFlagBit <= BUY_SUBCATEGORY_HIGHEST_BIT)
					{
						if (filter == (ulong)(1L << (int)subCategory.mFlagBit))
						{
							mTabContainer.SelectTab(tabControl);
							return true;
						}
					}
					else if (filter2 == (ulong)(1L << subCategory.mFlagBit - BUY_SUBCATEGORY_HIGHEST_BIT))
					{
						mTabContainer.SelectTab(tabControl);
						return true;
					}
				}
			}
			childByIndex = mTabContainer.GetChildByIndex(++num);
		}
		return false;
	}

	private Category GetCategoryFromName(string categoryName)
	{
		foreach (Category sCategory in sCategoryList)
		{
			if (sCategory.mName == categoryName)
			{
				return sCategory;
			}
		}
		return default(Category);
	}

	private uint GetCategoryButtonMatchingFlags(uint flags, ulong subCategoryFlags, ulong subCategory2Flags)
	{
		for (uint num = 95515392u; num <= 95515394; num++)
		{
			int num2 = (int)(num - 95515392);
			if (num2 >= sCatalogList.Count)
			{
				continue;
			}
			Catalog catalog = sCatalogList[num2];
			if (catalog.mCategoryList == null)
			{
				continue;
			}
			foreach (string mCategory in catalog.mCategoryList)
			{
				Category categoryFromName = GetCategoryFromName(mCategory);
				if (!(categoryFromName.mName != string.Empty))
				{
					continue;
				}
				ulong num3 = (ulong)(1L << (int)categoryFromName.mFlagBit);
				if ((num3 & flags) == 0)
				{
					continue;
				}
				if (subCategoryFlags == 0 && subCategory2Flags == 0)
				{
					return num;
				}
				foreach (SubCategory mSubCategory in categoryFromName.mSubCategoryList)
				{
					ulong num4 = 0uL;
					ulong num5 = 0uL;
					if (mSubCategory.mFlagBit <= BUY_SUBCATEGORY_HIGHEST_BIT)
					{
						num4 = (ulong)(1L << (int)mSubCategory.mFlagBit);
					}
					else
					{
						num5 = (ulong)(1L << mSubCategory.mFlagBit - BUY_SUBCATEGORY_HIGHEST_BIT);
					}
					if ((num4 & subCategoryFlags) != 0)
					{
						return num;
					}
					if ((num5 & subCategory2Flags) != 0)
					{
						return num;
					}
				}
			}
		}
		return 0u;
	}

	private bool GetByRoomButtonMatchingProduct(BuildBuyProduct bbProduct, out TabControl tabOut, out Button buttonOut)
	{
		uint roomTypeFlags = bbProduct.RoomTypeFlags;
		ulong buyRoomSubCategoryFlags = bbProduct.BuyRoomSubCategoryFlags;
		if (mRoomCatalogButtonInfoDict != null)
		{
			Dictionary<uint, RoomCatalogButtonInfo>.Enumerator enumerator = mRoomCatalogButtonInfoDict.GetEnumerator();
			while (enumerator.MoveNext())
			{
				KeyValuePair<uint, RoomCatalogButtonInfo> current = enumerator.Current;
				RoomCatalogButtonInfo value = current.Value;
				if ((value.mCombinedMask & buyRoomSubCategoryFlags) == 0)
				{
					continue;
				}
				uint num = (uint)(1 << (int)value.mRoom.mFlagBit);
				if ((num & roomTypeFlags) == 0)
				{
					continue;
				}
				Button button = GetChildByID(current.Key, recursive: true) as Button;
				if (!(button != null))
				{
					continue;
				}
				Window window = button.Parent as Window;
				if (!(window != null))
				{
					continue;
				}
				uint num2 = 0u;
				WindowBase childByIndex = mTabContainer.GetChildByIndex(num2);
				while (childByIndex != null)
				{
					TabControl tabControl = childByIndex as TabControl;
					if (tabControl != null && tabControl.Panel == window)
					{
						tabOut = tabControl;
						buttonOut = button;
						return true;
					}
					childByIndex = mTabContainer.GetChildByIndex(++num2);
				}
			}
		}
		tabOut = null;
		buttonOut = null;
		return false;
	}

	private uint GetCatFlagForShowAllItemsSubCat(uint flags, ulong subCategoryFlags, ulong subCategory2Flags)
	{
		foreach (Category sCategory in sCategoryList)
		{
			uint num = (uint)(1 << (int)sCategory.mFlagBit);
			if ((num & flags) == 0)
			{
				continue;
			}
			foreach (SubCategory mSubCategory in sCategory.mSubCategoryList)
			{
				ulong num2 = 0uL;
				if (mSubCategory.mFlagBit <= BUY_SUBCATEGORY_HIGHEST_BIT)
				{
					num2 = (ulong)(1L << (int)mSubCategory.mFlagBit);
					if ((num2 & subCategoryFlags) != 0)
					{
						return mSubCategory.mbShowAllItems ? num : 0u;
					}
				}
				else
				{
					num2 = (ulong)(1L << mSubCategory.mFlagBit - BUY_SUBCATEGORY_HIGHEST_BIT);
					if ((num2 & subCategory2Flags) != 0)
					{
						return mSubCategory.mbShowAllItems ? num : 0u;
					}
				}
			}
		}
		return 0u;
	}

	private byte GetRoomFlagBitMatchingProductRoomTypeFlags(uint roomTypeFlags)
	{
		uint num = (uint)(roomTypeFlags & (0L - (long)roomTypeFlags));
		byte b = 0;
		if (num != 0)
		{
			if ((num & 0xFFFF) == 0)
			{
				num >>= 16;
				b += 16;
			}
			if ((num & 0xFF) == 0)
			{
				num >>= 8;
				b += 8;
			}
			if ((num & 0xF) == 0)
			{
				num >>= 4;
				b += 4;
			}
			if ((num & 3) == 0)
			{
				num >>= 2;
				b += 2;
			}
			if ((num & 1) == 0)
			{
				b++;
			}
		}
		return b;
	}

	private void OnByRoomObjectButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (eventArgs == null || eventArgs.ButtonSelected)
		{
			Button button = mCurrSelectedByRoomButton;
			mCurrSelectedByRoomButton = sender as Button;
			if (button != null && button != mCurrSelectedByRoomButton)
			{
				button.Selected = false;
			}
			mCurrSubCategoryFilter = BUY_SUBCATEGORY_ALL;
			mCurrSubCategory2Filter = BUY_SUBCATEGORY_ALL;
			if (mRoomCatalogButtonInfoDict != null && mRoomCatalogButtonInfoDict.TryGetValue(sender.ID, out var value))
			{
				mCurrRoomSubCategoryFilter = value.mCombinedMask;
				mCurrRoomSubCategoryFilterParts = value.mMaskParts;
			}
			if (mCurrRoomSubCategoryFilter == 2251799813685248L)
			{
				Responder.Instance.TutorialModel.TriggerTutorial(TutorialTriggers.Vehicles);
			}
			mBuyModel.SetLastRoomSubCategoryFilter(mCurrRoomFilter, (int)sender.ID);
			ShowCatalogGrid(bShow: true);
		}
		else
		{
			mCurrSubCategoryFilter = BUY_SUBCATEGORY_ALL;
			mCurrSubCategory2Filter = BUY_SUBCATEGORY_ALL;
			mCurrRoomSubCategoryFilter = BUY_ROOM_SUBCATEGORY_ALL;
			mCurrRoomSubCategoryFilterParts = null;
			mCurrSelectedByRoomButton = null;
			mBuyModel.SetLastRoomSubCategoryFilter(mCurrRoomFilter, -1);
			ShowCatalogGrid(bShow: false);
		}
		SelectHandTool();
		ResetHandTool();
	}

	private void OpenDefaultByRoomObject()
	{
		if (mCurrSelectedByRoomButton != null)
		{
			return;
		}
		Button button = null;
		switch (mCurrRoomFilter)
		{
		case 8u:
			button = mCatalogSubsetSelectionWin.GetChildByID(225469890u, recursive: true) as Button;
			break;
		case 32u:
			button = mCatalogSubsetSelectionWin.GetChildByID(225469894u, recursive: true) as Button;
			break;
		case 64u:
			button = mCatalogSubsetSelectionWin.GetChildByID(225469892u, recursive: true) as Button;
			break;
		case 2u:
			button = mCatalogSubsetSelectionWin.GetChildByID(225469888u, recursive: true) as Button;
			break;
		case 4u:
			button = mCatalogSubsetSelectionWin.GetChildByID(225469889u, recursive: true) as Button;
			break;
		case 128u:
			button = mCatalogSubsetSelectionWin.GetChildByID(225469895u, recursive: true) as Button;
			break;
		case 16u:
			button = mCatalogSubsetSelectionWin.GetChildByID(225469891u, recursive: true) as Button;
			break;
		case 256u:
			button = mCatalogSubsetSelectionWin.GetChildByID(225469893u, recursive: true) as Button;
			break;
		}
		if (button != null && button.Enabled)
		{
			Button button2 = mCurrSelectedByRoomButton;
			mCurrSelectedByRoomButton = button;
			if (button2 != null && button2 != mCurrSelectedByRoomButton)
			{
				button2.Selected = false;
			}
			mCurrSelectedByRoomButton.Selected = true;
			mCurrSubCategoryFilter = BUY_SUBCATEGORY_ALL;
			mCurrSubCategory2Filter = BUY_SUBCATEGORY_ALL;
			if (mRoomCatalogButtonInfoDict != null && mRoomCatalogButtonInfoDict.TryGetValue(button.ID, out var value))
			{
				mCurrRoomSubCategoryFilter = value.mCombinedMask;
				mCurrRoomSubCategoryFilterParts = value.mMaskParts;
			}
			if (mCurrRoomSubCategoryFilter == 2251799813685248L)
			{
				Responder.Instance.TutorialModel.TriggerTutorial(TutorialTriggers.Vehicles);
			}
			mBuyModel.SetLastRoomSubCategoryFilter(mCurrRoomFilter, (int)button.ID);
			ShowCatalogGrid(bShow: true);
		}
		SelectHandTool();
		ResetHandTool();
	}

	private void OpenDefaultByCategoryObject()
	{
		Simulator.AddObject(new OneShotFunctionTask(delegate
		{
			OpenDefaultByCategoryObjectDelayedTask();
		}, StopWatch.TickStyles.Milliseconds, 0.5f));
	}

	private void OpenDefaultByCategoryObjectDelayedTask()
	{
		if (mCurrCategoryFilter == BUY_CATEGORY_ALL || mCurrCategoryFilter == 0)
		{
			OnSelectCategory(sCategoryList[2]);
			Button button = mCategorySelectionPanel.GetChildByID(115926736u, recursive: true) as Button;
			button.Selected = true;
		}
	}

	private void OnCatalogButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		Catalog catalog = (Catalog)sender.Tag;
		mBuyModel.SetBuildCurrCatalogButtonId(sender.ID);
		SelectCatalog(catalog);
	}

	private void OnCatalogBackButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		ShowCatalogGrid(bShow: false);
	}

	private void OnCategoryButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (sender.Tag is Category)
		{
			Category category = (Category)sender.Tag;
			OnSelectCategory(category);
			SelectHandTool();
			ResetHandTool();
		}
	}

	private void OnTabSelect(TabControl oldTab, TabControl newTab)
	{
		if (changingShopMode)
		{
			changingShopMode = false;
		}
		else if (newTab.Tag == null)
		{
			mCurrSubCategoryFilter = BUY_SUBCATEGORY_ALL;
			mCurrSubCategory2Filter = BUY_SUBCATEGORY_ALL;
			mCurrRoomSubCategoryFilter = BUY_ROOM_SUBCATEGORY_ALL;
			mCurrRoomSubCategoryFilterParts = null;
			mBuyModel.SetLastSubCategoryFilter(mCurrCategoryFilter, mCurrSubCategoryFilter, mCurrSubCategory2Filter);
			RepopulateCatalogGrid();
		}
		else if (newTab.Tag is SubCategory)
		{
			SubCategory subCategory = (SubCategory)newTab.Tag;
			if (subCategory.mFlagBit <= BUY_SUBCATEGORY_HIGHEST_BIT)
			{
				mCurrSubCategoryFilter = (ulong)(1L << (int)subCategory.mFlagBit);
				mCurrSubCategory2Filter = BUY_SUBCATEGORY_ALL;
			}
			else
			{
				mCurrSubCategoryFilter = BUY_SUBCATEGORY_ALL;
				mCurrSubCategory2Filter = (ulong)(1L << subCategory.mFlagBit - BUY_SUBCATEGORY_HIGHEST_BIT);
			}
			mCurrRoomSubCategoryFilter = BUY_ROOM_SUBCATEGORY_ALL;
			mCurrRoomSubCategoryFilterParts = null;
			mBuyModel.SetLastSubCategoryFilter(mCurrCategoryFilter, mCurrSubCategoryFilter, mCurrSubCategory2Filter);
			RepopulateCatalogGrid();
		}
		else if (newTab.Tag is Room)
		{
			Room room = (Room)newTab.Tag;
			OnRoomTabSelected(room);
			SelectHandTool();
			ResetHandTool();
			ShowCatalogGrid(bShow: false);
			DisableEmptyCategories((Room)newTab.Tag);
			Simulator.AddObject(new OneShotFunctionTask(OpenDefaultByRoomObject, StopWatch.TickStyles.Milliseconds, 0.5f));
		}
	}

	private void DisableEmptyCategories(Room room)
	{
		List<object> list = null;
		WindowBase childByID = mCatalogSubsetSelectionWin.GetChildByID(room.mFlagBit, recursive: false);
		uint num = 0u;
		Button button = childByID.GetChildByIndex(num) as Button;
		while (button != null)
		{
			ulong bUY_SUBCATEGORY_ALL = BUY_SUBCATEGORY_ALL;
			if (mRoomCatalogButtonInfoDict != null && mRoomCatalogButtonInfoDict.TryGetValue(button.ID, out var value))
			{
				bUY_SUBCATEGORY_ALL = value.mCombinedMask;
				list = Responder.Instance.StoreUI.GetBBFeaturedStoreItems(mCurrCategoryFilter, BUILD_CATEGORY_ALL, mCurrSubCategoryFilter, mCurrSubCategory2Filter, bUY_SUBCATEGORY_ALL, 0uL, mCurrRoomFilter, mRoomCategoryFlagsToExclude, 0u);
				list.AddRange(UserToolUtils.GetObjectProductListFiltered(mCurrCategoryFilter, BUILD_CATEGORY_ALL, mCurrSubCategoryFilter, mCurrSubCategory2Filter, bUY_SUBCATEGORY_ALL, 0uL, mCurrRoomFilter, mRoomCategoryFlagsToExclude, 0u));
				if (bUY_SUBCATEGORY_ALL == 1152921504606846976L)
				{
					List<IBBCollectionData> collectionData = Responder.Instance.BuyModel.CollectionInfo.CollectionData;
					foreach (IBBCollectionData item in collectionData)
					{
						if ((item.RoomTypeFlag & mCurrRoomFilter) == mCurrRoomFilter)
						{
							list.Add(item);
						}
					}
				}
				if (list.Count <= 0)
				{
					if ((bUY_SUBCATEGORY_ALL & 0x400000000000000L) != 0)
					{
						button.Visible = false;
					}
					else if ((bUY_SUBCATEGORY_ALL & 0x1000000000000000L) != 0)
					{
						button.Visible = false;
						button.Enabled = false;
					}
					else if (button.Enabled)
					{
						button.Enabled = false;
						Button button2 = button;
						button2.TooltipText = button2.TooltipText + "\n" + Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/Buy:NotAvailableOnLotTooltip");
					}
				}
				else if ((bUY_SUBCATEGORY_ALL & 0x400000000000000L) != 0)
				{
					button.Visible = true;
				}
				else if ((bUY_SUBCATEGORY_ALL & 0x1000000000000000L) != 0)
				{
					button.Visible = true;
					button.Enabled = true;
				}
			}
			num++;
			button = childByID.GetChildByIndex(num) as Button;
		}
	}

	private bool IsDraggingFromInventory()
	{
		if (mbDragging && mbInventoryEventsRegistered && mDragInfo != null && mDragInfo.mDragOriginStack != null)
		{
			return mDragInfo.mDragOriginStack.Count > 0;
		}
		return false;
	}

	private void ExitBuyMode()
	{
		mBuyModel.ExitBuyMode();
	}

	private void DeleteWhileDraggingFromInventory()
	{
		while (mLiveDragHelper.DraggedObjectsCount > 0)
		{
			int draggedObjectsCount = mLiveDragHelper.DraggedObjectsCount;
			SetInventoryDragFlag();
			UserToolUtils.ForwardUserToolTriggerEvent(UserToolUtils.TriggerAction.kTypeTriggerDown, 39129092u);
			if (draggedObjectsCount == mLiveDragHelper.DraggedObjectsCount)
			{
				break;
			}
		}
		if (mDragInfo.mbDragOriginIsStack)
		{
			foreach (ObjectGuid stackObject in mDragInfo.mDragOriginStack.StackObjects)
			{
				if (UserToolUtils.CheckDeleteObject(stackObject) == null)
				{
					mFamilyInventory.TryRemoveObjectFromInventory(stackObject);
				}
			}
			return;
		}
		ObjectGuid topObject = mDragInfo.mDragOriginStack.TopObject;
		if (UserToolUtils.CheckDeleteObject(topObject) == null)
		{
			mFamilyInventory.TryRemoveObjectFromInventory(topObject);
		}
	}

	private static void InGameStoreTask()
	{
		InGameBrowser.Show("IGS/Ui/Caption/InGameStore:Title");
	}

	private void OnTriggerDown(WindowBase sender, UITriggerEventArgs eventArgs)
	{
		if (Responder.Instance.TutorialModel.IsTutorialRunning())
		{
			if (eventArgs.TriggerCode == 38010881)
			{
				if (TutorialControlMask.IsVisible(TutorialControlMask.ControlIds.LiveButton))
				{
					if (IsDraggingFromInventory() && sController != null)
					{
						sController.OnBuildBuyGenericEvent(null, new UserToolUtils.BuildBuyGenericEventArgs(1u, 0u, 0u));
						Simulator.AddObject(new OneShotFunctionTask(ExitBuyMode, StopWatch.TickStyles.Seconds, 0.25f));
					}
					else
					{
						mBuyModel.ExitBuyMode();
					}
				}
			}
			else if (eventArgs.TriggerCode == 39129092 && IsDraggingFromInventory())
			{
				DeleteWhileDraggingFromInventory();
			}
			return;
		}
		if (!BBCompositorManager.DesignModeStarting && !BBCompositorManager.DesignModeActive)
		{
			switch ((UITrigger)eventArgs.TriggerCode)
			{
			case UITrigger.GotoLiveMode:
				if (!mBuyModel.FromGameEntry || CameraController.GetControllerType() != CameraControllerType.Video)
				{
					if (IsDraggingFromInventory() && sController != null)
					{
						sController.OnBuildBuyGenericEvent(null, new UserToolUtils.BuildBuyGenericEventArgs(1u, 0u, 0u));
						Simulator.AddObject(new OneShotFunctionTask(ExitBuyMode, StopWatch.TickStyles.Seconds, 0.25f));
					}
					else
					{
						mBuyModel.ExitBuyMode();
					}
				}
				break;
			case UITrigger.DesignTool:
				Audio.StartSound("ui_primary_button");
				OnDesignTool(sender, new UIButtonClickEventArgs());
				break;
			case UITrigger.EyedropperTool:
				Audio.StartSound("ui_primary_button");
				OnCloneTool(sender, new UIButtonClickEventArgs());
				break;
			case UITrigger.HandTool:
				Audio.StartSound("ui_primary_button");
				OnHandTool(sender, new UIButtonClickEventArgs());
				break;
			case UITrigger.DeleteProductFromInventoryWhileDragging:
				if (IsDraggingFromInventory())
				{
					DeleteWhileDraggingFromInventory();
				}
				break;
			case UITrigger.SledgeTool:
				Audio.StartSound("ui_primary_button");
				OnSellTool(sender, new UIButtonClickEventArgs());
				break;
			}
		}
		switch ((UITrigger)eventArgs.TriggerCode)
		{
		case UITrigger.GotoBuildMode:
			if (IsDraggingFromInventory())
			{
				UIManager.CancelAnyDragDropNow();
			}
			break;
		case UITrigger.GotoInGameStore:
			if (InGameBrowser.Enable)
			{
				Simulator.AddObject(new OneShotFunctionTask(InGameStoreTask));
			}
			break;
		case UITrigger.GridToggle:
			mIndoorGridToggleButton.Selected = !mIndoorGridToggleButton.Selected;
			OnIndoorGridToggleClick(sender, new UIButtonClickEventArgs());
			break;
		case UITrigger.DayNightToggle:
			mDayNightToggleButton.Selected = !mDayNightToggleButton.Selected;
			OnDayNightToggleClick(sender, new UIButtonClickEventArgs());
			break;
		case UITrigger.ToggleVideoRecorder:
		{
			Audio.StartSound("ui_primary_button");
			Status status = VideoRecorder.Status;
			if (status == Status.Running)
			{
				UIUtils.StopVideoRecorder();
			}
			else
			{
				UIUtils.StartVideoRecorder();
			}
			break;
		}
		case UITrigger.TakeSnapshot:
			Audio.StartSound("ui_camera_photo");
			VideoRecorder.SnapshotFileName = "Screenshot";
			CameraFlash.Flash();
			VideoRecorder.TakeSnapshot();
			break;
		}
	}

	private void OnAllButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		ShowAllItems(BUY_CATEGORY_ALL, sender.ID);
		eventArgs.Handled = true;
	}

	private bool UndoRedoCanceledBecauseObjectIsHeld(UIButtonClickEventArgs eventArgs)
	{
		if (World.HandToolGetObjectHeld() != ObjectGuid.InvalidObjectGuid)
		{
			UserToolUtils.ForwardUserToolTriggerEvent(UserToolUtils.TriggerAction.kTypeTriggerDown, 39129091u);
			eventArgs.Handled = true;
			return true;
		}
		return false;
	}

	private void OnUndoButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (!UndoRedoCanceledBecauseObjectIsHeld(eventArgs))
		{
			if (CASCompositorController.Instance.DesignModeToolActive)
			{
				CASCompositorController.Instance.Undo();
			}
			else
			{
				UserToolUtils.UserToolGeneric(100u, new ResourceKey(0uL, 0u, 0u));
			}
			eventArgs.Handled = true;
		}
	}

	private void OnRedoButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (!UndoRedoCanceledBecauseObjectIsHeld(eventArgs))
		{
			if (CASCompositorController.Instance.DesignModeToolActive)
			{
				CASCompositorController.Instance.Redo();
			}
			else
			{
				UserToolUtils.UserToolGeneric(101u, new ResourceKey(0uL, 0u, 0u));
			}
			eventArgs.Handled = true;
		}
	}

	private void OnCatalogGridSelect(ItemGrid sender, ItemGridCellClickEvent itemClicked)
	{
		if (mCurrCatalogType == CatalogType.Inventory)
		{
			return;
		}
		if (!itemClicked.mWin.Enabled)
		{
			BuildBuyProduct buildBuyProduct = itemClicked.mTag as BuildBuyProduct;
			if (itemClicked.mTag is BuildBuyPreset buildBuyPreset)
			{
				buildBuyProduct = buildBuyPreset.Product;
			}
			if (buildBuyProduct != null && (buildBuyProduct.RoomTypeFlags & mRoomCategoryFlagsToExclude) != 0)
			{
				Responder.Instance.HudModel.ShowGreyedOutTooltip("Ui/Caption/BuildBuy:CommercialInResidentialWarning", itemClicked.mWin.WindowToScreen(new Vector2(0f, 0f)));
			}
			return;
		}
		BuildBuyProduct buildBuyProduct2 = itemClicked.mTag as BuildBuyProduct;
		BuildBuyPreset buildBuyPreset2 = itemClicked.mTag as BuildBuyPreset;
		IFeaturedStoreItem featuredStoreItem = itemClicked.mTag as IFeaturedStoreItem;
		IBBCollectionData iBBCollectionData = itemClicked.mTag as IBBCollectionData;
		if (mCatalogPreviewController != null)
		{
			mCatalogPreviewController.LastSetSelected = null;
		}
		if (buildBuyProduct2 != null)
		{
			bool flag = true;
			if (!mbNoCharge)
			{
				int availableFunds = Responder.Instance.BuyModel.AvailableFunds;
				flag = buildBuyProduct2.Price <= (float)availableFunds;
			}
			if (mCatalogPreviewController != null)
			{
				mCatalogPreviewController.ProductChangeInProgress = true;
			}
			if (World.HandToolGetObjectHeld() != ObjectGuid.InvalidObjectGuid)
			{
				mClearGridSelectionOnDelete = false;
			}
			Audio.StartSound("ui_tertiary_button");
			mBuyModel.SelectBuyProduct(buildBuyProduct2, !flag);
			if (mCatalogPreviewController != null)
			{
				mCatalogPreviewController.ProductChangeInProgress = false;
				mCatalogPreviewController.ObjectCost = (int)buildBuyProduct2.Price;
			}
		}
		else if (buildBuyPreset2 != null)
		{
			buildBuyProduct2 = buildBuyPreset2.Product;
			bool flag2 = true;
			if (buildBuyProduct2 != null && !mbNoCharge)
			{
				int availableFunds2 = Responder.Instance.BuyModel.AvailableFunds;
				flag2 = buildBuyProduct2.Price <= (float)availableFunds2;
			}
			if (mCatalogPreviewController != null)
			{
				mCatalogPreviewController.ProductChangeInProgress = true;
			}
			if (World.HandToolGetObjectHeld() != ObjectGuid.InvalidObjectGuid)
			{
				mClearGridSelectionOnDelete = false;
			}
			Audio.StartSound("ui_tertiary_button");
			mBuyModel.SelectBuyPreset(buildBuyPreset2, !flag2);
			if (mCatalogPreviewController != null)
			{
				if (buildBuyProduct2 != null && buildBuyProduct2.ProductResourceKey.TypeId != 832458525)
				{
					mCatalogPreviewController.ClearTargetPreset();
					mCatalogPreviewController.OnNonObjectCatalogItemSelected(buildBuyPreset2, BuildController.ItemState.Collections);
				}
				else
				{
					mCatalogPreviewController.SetPresetToLoad(buildBuyPreset2);
				}
				mCatalogPreviewController.ProductChangeInProgress = false;
				mCatalogPreviewController.ObjectCost = (int)buildBuyProduct2.Price;
			}
		}
		else
		{
			if (featuredStoreItem != null)
			{
				if (mCatalogPreviewController != null)
				{
					mCatalogPreviewController.ProductChangeInProgress = true;
				}
				if (World.HandToolGetObjectHeld() != ObjectGuid.InvalidObjectGuid)
				{
					mClearGridSelectionOnDelete = false;
				}
				Audio.StartSound("ui_tertiary_button");
				mBuyModel.SelectBuyPreset(null, bHide: false);
				ClearTools();
				mHandButton.Selected = true;
				UserToolUtils.UserToolGeneric(4u, new ResourceKey(0uL, 0u, 0u));
				UIManager.GetSceneWindow().StartForwardingEventsToUserTools();
				if (mCatalogPreviewController != null)
				{
					mCatalogPreviewController.ClearTargetPreset();
					mCatalogPreviewController.OnSetStoreItem(featuredStoreItem, itemClicked.mWin);
					mCatalogPreviewController.ProductChangeInProgress = false;
				}
				return;
			}
			if (iBBCollectionData != null)
			{
				if (mCatalogPreviewController != null)
				{
					mCatalogPreviewController.ProductChangeInProgress = true;
				}
				if (World.HandToolGetObjectHeld() != ObjectGuid.InvalidObjectGuid)
				{
					mClearGridSelectionOnDelete = false;
				}
				Audio.StartSound("ui_tertiary_button");
				mBuyModel.SelectBuyPreset(null, bHide: false);
				ClearTools();
				mHandButton.Selected = true;
				mCatalogPreviewController.LastSetSelected = iBBCollectionData;
				UserToolUtils.UserToolGeneric(4u, new ResourceKey(0uL, 0u, 0u));
				UIManager.GetSceneWindow().StartForwardingEventsToUserTools();
				if (mCatalogPreviewController != null)
				{
					mCatalogPreviewController.ClearTargetPreset();
					mCatalogPreviewController.OnCollectionSetItem(iBBCollectionData, itemClicked.mWin);
					mCatalogPreviewController.ProductChangeInProgress = false;
				}
				return;
			}
		}
		ClearTools();
		mDeleteItemFromCollectionButton.Enabled = true;
		mHandButton.Selected = false;
		TutorialControlMask.ShowControl(TutorialControlMask.ControlIds.Categories, flashIt: false);
		TutorialControlMask.ShowControl(TutorialControlMask.ControlIds.Catalog, flashIt: false);
	}

	private void OnDesignTool(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		Responder.Instance.TutorialModel.TriggerTutorial(TutorialTriggers.ClickingOnTextureCompositor);
		Responder.Instance.BuyModel.OnEnteredDesignMode();
		ClearTools();
		mDesignButton.Selected = true;
		mCatalogGrid.SelectedItem = -1;
		UserToolUtils.UserToolGeneric(11u, new ResourceKey(0uL, 0u, 0u));
		UIManager.GetSceneWindow().StartForwardingEventsToUserTools();
		BBCompositorManager.Instance.CompositorEnabled = true;
	}

	private void OnHandTool(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		ClearTools();
		mHandButton.Selected = true;
		mCatalogGrid.SelectedItem = -1;
		UserToolUtils.UserToolGeneric(4u, new ResourceKey(0uL, 0u, 0u));
		UIManager.GetSceneWindow().StartForwardingEventsToUserTools();
		BBCompositorManager.Instance.CompositorEnabled = false;
	}

	private void OnSellTool(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (!mIsEp6RestrictionEnabled)
		{
			ClearTools();
			mSellButton.Selected = true;
			mCatalogGrid.SelectedItem = -1;
			UserToolUtils.UserToolGeneric(12u, new ResourceKey(0uL, 0u, 0u));
			UIManager.GetSceneWindow().StartForwardingEventsToUserTools();
			BBCompositorManager.Instance.CompositorEnabled = false;
		}
	}

	private void OnCloneTool(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (!mIsEp6RestrictionEnabled)
		{
			ClearTools();
			mCloneButton.Selected = true;
			mCatalogGrid.SelectedItem = -1;
			UserToolUtils.UserToolGeneric(22u, new ResourceKey(0uL, 0u, 0u));
			UIManager.GetSceneWindow().StartForwardingEventsToUserTools();
			BBCompositorManager.Instance.CompositorEnabled = false;
		}
	}

	private void OnDayNightToggleClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (mHudModel == null)
		{
			mHudModel = HudController.Instance.Model;
		}
		if (mDayNightToggleButton.Selected)
		{
			Audio.StartSound("ui_build_daynight");
			if (mHudModel != null)
			{
				mHudModel.BuildBuyDayNightMode = BuildBuyDayNightMode.Flipped;
			}
		}
		else
		{
			Audio.StartSound("ui_build_daynight");
			if (mHudModel != null)
			{
				mHudModel.BuildBuyDayNightMode = BuildBuyDayNightMode.Normal;
			}
		}
	}

	private void OnIndoorGridToggleClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (mHudModel == null)
		{
			mHudModel = HudController.Instance.Model;
		}
		if (mIndoorGridToggleButton.Selected)
		{
			Audio.StartSound("ui_build_grid_on");
			if (mHudModel != null)
			{
				mHudModel.FloorGridMode = FloorGridMode.Inside;
			}
		}
		else
		{
			Audio.StartSound("ui_build_grid_off");
			if (mHudModel != null)
			{
				mHudModel.FloorGridMode = FloorGridMode.Normal;
			}
		}
	}

	private void OnBlueprintToggleClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		mBuyModel.TransitionToBlueprintMode(mLotId, isBuyMode: true);
	}

	public void EditCollectionEnded(ulong collectionId)
	{
		sController.CollectionId = collectionId;
		sController.CollectionIndex = sController.mBuyModel.CollectionInfo.CollectionData.FindIndex(MatchCollectionId);
		Button sender = GetChildByID(95880913u, recursive: true) as Button;
		if (sController.CollectionIndex != -1)
		{
			sController.OnCatalogButtonClick(sender, null);
		}
	}

	private static bool MatchCollectionId(IBBCollectionData collData)
	{
		return collData.CollectionId == sController.CollectionId;
	}

	private void ClearTools()
	{
		mDesignButton.Selected = false;
		mHandButton.Selected = false;
		mSellButton.Selected = false;
		mCloneButton.Selected = false;
		mDeleteItemFromCollectionButton.Enabled = false;
	}

	private void SelectHandTool()
	{
		mHandButton.Selected = true;
	}

	private void UnselectHandTool()
	{
		mHandButton.Selected = false;
	}

	private void ResetHandTool()
	{
		if (mbHandtoolResetEnabled)
		{
			if (World.HandToolGetObjectHeld() != ObjectGuid.InvalidObjectGuid)
			{
				mCatalogGrid.SelectedItem = -1;
				mDeleteItemFromCollectionButton.Enabled = false;
				mBuyModel.SelectBuyProduct(null, bHide: false);
				BBCompositorManager.Instance.CompositorEnabled = false;
			}
			else
			{
				ClearTools();
				mHandButton.Selected = true;
				mCatalogGrid.SelectedItem = -1;
				mDeleteItemFromCollectionButton.Enabled = false;
				UserToolUtils.UserToolGeneric(4u, new ResourceKey(0uL, 0u, 0u));
				UIManager.GetSceneWindow().StartForwardingEventsToUserTools();
				BBCompositorManager.Instance.CompositorEnabled = false;
			}
		}
	}

	private void OnHandToolPickup(object sender, World.HandToolEventArgs eventArgs)
	{
		if (!(eventArgs.ObjectId != ObjectGuid.InvalidObjectGuid))
		{
			return;
		}
		World.HandToolPickupEventArgs e = eventArgs as World.HandToolPickupEventArgs;
		if (e.PickupType == ePickupTypeHandTool.kPickUpTypeUndoGrab)
		{
			if (mManualPlaceTask.IsValid)
			{
				Simulator.Wake(mManualPlaceTask);
			}
			return;
		}
		if (mLastItemPlaced >= 0 && mCatalogGrid.SelectedItem < 0 && mLastItemPlaced < mCatalogGrid.Items.Count)
		{
			BuildBuyProduct buildBuyProduct = mCatalogGrid.Items[mLastItemPlaced].mTag as BuildBuyProduct;
			if (buildBuyProduct == null && mCatalogGrid.Items[mLastItemPlaced].mTag is BuildBuyPreset buildBuyPreset)
			{
				buildBuyProduct = buildBuyPreset.Product;
			}
			if (buildBuyProduct != null && buildBuyProduct.ProductResourceKey == e.ProductKey)
			{
				mCatalogGrid.SelectedItem = mLastItemPlaced;
				mDeleteItemFromCollectionButton.Enabled = true;
			}
		}
		mLastItemPlaced = -1;
	}

	private void OnHandToolEdit(object sender, World.HandToolEventArgs eventArgs)
	{
		if (!(eventArgs.ObjectId != ObjectGuid.InvalidObjectGuid))
		{
			return;
		}
		World.HandToolEditEventArgs e = eventArgs as World.HandToolEditEventArgs;
		if (e.EditType == World.eEditTypeHandTool.kEditTypePlaced)
		{
			mLastItemPlaced = mCatalogGrid.SelectedItem;
			mCatalogGrid.SelectedItem = -1;
			mDeleteItemFromCollectionButton.Enabled = false;
			if (mManualPlaceTask.IsValid)
			{
				Simulator.Wake(mManualPlaceTask);
			}
		}
		else if (e.EditType == World.eEditTypeHandTool.kEditTypeDeleted)
		{
			if (mClearGridSelectionOnDelete)
			{
				mCatalogGrid.SelectedItem = -1;
				mDeleteItemFromCollectionButton.Enabled = false;
			}
			mClearGridSelectionOnDelete = true;
		}
	}

	private void OnBuildBuyGenericEvent(object sender, UserToolUtils.BuildBuyGenericEventArgs eventArgs)
	{
		switch ((BuildBuyGenericCallbackFuncID)eventArgs.FuncID)
		{
		case BuildBuyGenericCallbackFuncID.kCallbackFuncIDToolCancelled:
			if (CASCompositorController.Instance.DesignModeToolActive)
			{
				UserToolUtils.UserToolGeneric(11u, new ResourceKey(0uL, 0u, 0u));
				break;
			}
			BBCompositorManager.Instance.CompositorEnabled = false;
			ClearTools();
			if (eventArgs.ToolID != 1)
			{
				SelectHandTool();
				ResetHandTool();
			}
			break;
		case BuildBuyGenericCallbackFuncID.kCallbackFuncIDCollectionsChanged:
			PopulateCollectionGrid();
			break;
		case BuildBuyGenericCallbackFuncID.kCallbackFuncIDCatalogLoaded:
		case BuildBuyGenericCallbackFuncID.kCallbackFuncIDSelectTool:
		case BuildBuyGenericCallbackFuncID.kCallbackFuncIDUpdateAutoRoofUI:
		case BuildBuyGenericCallbackFuncID.kCallbackFuncIDActiveLotChanged:
			break;
		}
	}

	private void OnFundsChanged(int funds)
	{
		if (!mbNoCharge)
		{
			UpdateGridItemTint(funds);
		}
	}

	private void OnLocaleChange()
	{
		LoadCategoryXML();
		RepopulateCatalogGrid();
	}

	private void OnStoreTNSItemSelected(IFeaturedStoreItem item)
	{
		if (mCatalogPreviewController != null)
		{
			mCatalogPreviewController.LastSetSelected = null;
		}
		if (item != null)
		{
			if (mCatalogPreviewController != null)
			{
				mCatalogPreviewController.ProductChangeInProgress = true;
			}
			if (World.HandToolGetObjectHeld() != ObjectGuid.InvalidObjectGuid)
			{
				mClearGridSelectionOnDelete = false;
			}
			Audio.StartSound("ui_tertiary_button");
			mBuyModel.SelectBuyPreset(null, bHide: false);
			ClearTools();
			mHandButton.Selected = true;
			UserToolUtils.UserToolGeneric(4u, new ResourceKey(0uL, 0u, 0u));
			UIManager.GetSceneWindow().StartForwardingEventsToUserTools();
			if (mCatalogPreviewController != null)
			{
				mCatalogPreviewController.ClearTargetPreset();
				mCatalogPreviewController.OnSetStoreItem(item, null);
				mCatalogPreviewController.ProductChangeInProgress = false;
			}
		}
		else
		{
			ClearTools();
			mDeleteItemFromCollectionButton.Enabled = true;
			mHandButton.Selected = false;
		}
	}

	private void OnEnterFullEditMode()
	{
		mPreDesignZoom = CameraController.GetZoom();
		if (!mbCompositorActive)
		{
			mbCompositorActive = true;
			if (mToolsPuckWin != null)
			{
				mToolsPuckWin.Visible = false;
			}
			if (mToolsPuckCAStyleBackgroundWin != null)
			{
				mToolsPuckCAStyleBackgroundWin.Visible = true;
			}
			if (mMiddlePuckWin != null)
			{
				mbCompositorSaveMiddlePuckVisibility = mMiddlePuckWin.Visible;
				mMiddlePuckWin.Visible = false;
			}
			mUndoButton.Enabled = false;
			mRedoButton.Enabled = false;
			UserToolUtils.SetCurrentUserTool(11, ResourceKey.kInvalidResourceKey, ResourceKey.kInvalidResourceKey, ResourceKey.kInvalidResourceKey, "", 1u);
			mPuckController.BuildModeEnabled = false;
			mPuckController.BuyModeEnabled = false;
			mPuckController.LiveModeEnabled = false;
			BorderTreatmentsController.SetButtonEnabled(enabled: false);
			if (BuyController.EnterDesignMode != null)
			{
				BuyController.EnterDesignMode();
			}
		}
	}

	private void OnExitFullEditMode()
	{
		if (mbCompositorActive)
		{
			mbCompositorActive = false;
			if (mToolsPuckWin != null)
			{
				mToolsPuckWin.Visible = true;
			}
			if (mToolsPuckCAStyleBackgroundWin != null)
			{
				mToolsPuckCAStyleBackgroundWin.Visible = false;
			}
			if (mMiddlePuckWin != null)
			{
				mMiddlePuckWin.Visible = mbCompositorSaveMiddlePuckVisibility;
			}
			UserToolUtils.UserToolGeneric(502u, new ResourceKey(0uL, 0u, 0u));
			mPuckController.BuildModeEnabled = mIsBuildModeAllowed;
			mPuckController.BuyModeEnabled = mIsBuildModeAllowed;
			mPuckController.LiveModeEnabled = true;
			BorderTreatmentsController.SetButtonEnabled(enabled: true);
			if (BuyController.ExitDesignMode != null)
			{
				BuyController.ExitDesignMode();
			}
		}
		CameraController.RequestLerpToZoomAndRotation(mPreDesignZoom, CameraController.GetPitchDegrees(), CameraController.GetYawDegrees(), 1f);
		BBCompositorManager.Instance.CompositorEnabled = false;
		ClearTools();
		ResetHandTool();
		OnDesignTool(null, null);
		if (mCurrCatalogType != CatalogType.Inventory)
		{
			RepopulateCatalogGrid();
		}
	}

	private void RegisterDebugCommand()
	{
		mShowAssetNamesHandler = OnShowAssetNames;
		CommandSystem.RegisterCommand("objectassetnames", "Shows a special tooltip on object assets in buy/build modes with their asset name", mShowAssetNamesHandler, bHidden: true);
	}

	private void UnregisterDebugCommand()
	{
		CommandSystem.UnregisterCommand("objectassetnames");
	}

	private int ShowDebugItems(bool bShow)
	{
		Button button = mCategorySelectionPanel.GetChildByID(115926755u, recursive: true) as Button;
		bool selected = button.Selected;
		button.Visible = bShow;
		if (bShow)
		{
			mCatalogRoomModeButton.Selected = false;
			mCatalogInventoryModeButton.Selected = false;
			mCatalogCategoryModeButton.Selected = true;
			Catalog catalog = (Catalog)mCatalogCategoryModeButton.Tag;
			mBuyModel.SetBuildCurrCatalogButtonId(mCatalogCategoryModeButton.ID);
			SelectCatalog(catalog);
			Category category = (Category)button.Tag;
			button.Selected = true;
			OnSelectCategory(category);
		}
		else if (mCatalogCategoryModeButton.Selected && selected)
		{
			Button button2 = mCategorySelectionPanel.GetChildByID(115926736u, recursive: true) as Button;
			button.Selected = false;
			button2.Selected = true;
			Category category2 = (Category)button2.Tag;
			OnSelectCategory(category2);
		}
		SelectHandTool();
		ResetHandTool();
		return 0;
	}

	private int OnPlaceObjectsCommand(object[] param)
	{
		string param2 = null;
		if (param.Length > 0)
		{
			param2 = param[0] as string;
		}
		Simulator.AddObject(new OneShotFunctionWithParams(PlaceObjectsTask, param2));
		return 1;
	}

	private void PlaceObjectsTask(object arg)
	{
		ProductID_CS id = ProductID_CS.kProductID_Invalid;
		if (arg != null && arg is string text)
		{
			string str = text.ToLower();
			if (!ResourceUtils.TryConvertStringToProductId(str, out id))
			{
				SimpleMessageDialog.Show(null, "Invalid argument: " + (arg as string) + "\nShould be BaseGame, EP01, SP01, etc. or Blank to try (and probably fail) to place all installed");
				return;
			}
		}
		ProgressDialog.Show("Adding objects");
		mFailedAutoPlaceProducts = new List<object>();
		try
		{
			List<object> objectProductListFiltered = UserToolUtils.GetObjectProductListFiltered(BUY_CATEGORY_ALL, BUILD_CATEGORY_ALL, BUY_SUBCATEGORY_ALL, BUY_SUBCATEGORY2_ALL, BUY_SUBCATEGORY_ALL, 0uL, ROOM_CATEGORY_ALL, mRoomCategoryFlagsToExclude, 0u);
			foreach (BuildBuyProduct item in objectProductListFiltered)
			{
				if (!item.ShowInCatalog || (item.BuildCategoryFlags & 0x20) == 32 || item.IsBuildableShell)
				{
					continue;
				}
				uint num = ContentCategoryHandler.ProductID(item.ProductResourceKey.GroupId) + 1;
				Vector3 lotPosition = mBuyModel.GetLotPosition(mLotId);
				Vector3 vector = new Vector3(1f, 0f, 0f);
				if (id != ProductID_CS.kProductID_Invalid && id != (ProductID_CS)num)
				{
					continue;
				}
				Simulator.ObjectInitParameters objectInitParameters = new Simulator.ObjectInitParameters(0uL, lotPosition, 0, vector, HiddenFlags.Nothing);
				objectInitParameters.SafeToRefresh = true;
				ObjectGuid objectGuid = Simulator.CreateObject(item.ProductResourceKey, null, objectInitParameters);
				if (objectGuid != ObjectGuid.InvalidObjectGuid)
				{
					World.FindGoodLocationParams fglParams = new World.FindGoodLocationParams(lotPosition);
					Vector3 outPos = lotPosition;
					Vector3 outFwd = vector;
					Simulator.Sleep(0u);
					Simulator.Sleep(0u);
					if (!World.FindGoodLocation(objectGuid, fglParams, out outPos, out outFwd))
					{
						World.RemoveObjectFromObjectManager(objectGuid);
						Simulator.DestroyObject(objectGuid);
						mFailedAutoPlaceProducts.Add(item);
					}
					else
					{
						Objects.SetPosition(objectGuid, outPos);
						Objects.SetForward(objectGuid, outFwd);
					}
					Simulator.Sleep(0u);
				}
			}
		}
		finally
		{
			ProgressDialog.Close();
			if (mFailedAutoPlaceProducts.Count > 0)
			{
				string text2 = string.Empty;
				foreach (BuildBuyProduct mFailedAutoPlaceProduct in mFailedAutoPlaceProducts)
				{
					if (!string.IsNullOrEmpty(text2))
					{
						text2 += ", ";
					}
					text2 += Responder.Instance.LocalizationModel.FillInTokens(false, mFailedAutoPlaceProduct.CatalogName);
				}
				string titleText = "The following objects failed to place:\n" + text2;
				StyledNotification.Format format = new StyledNotification.Format(titleText, StyledNotification.NotificationStyle.kDebugAlert);
				StyledNotification.Show(format);
				format = new StyledNotification.Format("Do you want to place manually?", "Place Objects", PlaceObjectsCallback, StyledNotification.NotificationStyle.kDebugAlert);
				mManualAutoPlaceNotification = StyledNotification.Show(format);
				mManualAutoPlaceNotification.Closed += OnNotificationClosed;
			}
		}
	}

	private void OnNotificationClosed()
	{
		mManualAutoPlaceNotification = null;
	}

	private void PlaceObjectsCallback()
	{
		if (Responder.Instance.HudModel.IsBuildBuyMode())
		{
			mManualAutoPlaceTask = Simulator.AddObject(new OneShotFunctionTask(PlaceObjectsCallbackTask));
		}
	}

	private void PlaceObjectsCallbackTask()
	{
		foreach (BuildBuyProduct mFailedAutoPlaceProduct in mFailedAutoPlaceProducts)
		{
			if (mCatalogPreviewController != null)
			{
				mCatalogPreviewController.ProductChangeInProgress = true;
			}
			mBuyModel.SelectBuyProduct(mFailedAutoPlaceProduct, bHide: false);
			if (mCatalogPreviewController != null)
			{
				mCatalogPreviewController.ProductChangeInProgress = false;
				mCatalogPreviewController.ObjectCost = (int)mFailedAutoPlaceProduct.Price;
			}
			ClearTools();
			mManualPlaceTask = Simulator.CurrentTask;
			if (mManualPlaceTask.IsValid)
			{
				Simulator.Sleep(uint.MaxValue);
			}
			mManualPlaceTask = ObjectGuid.InvalidObjectGuid;
		}
	}

	private int OnShowAllItems(object[] param)
	{
		ShowAllItems(BUY_CATEGORY_ALL, 0u);
		return 0;
	}

	private int OnShowAssetNames(object[] param)
	{
		if (param.Length > 0 && param[0] is bool)
		{
			sbShowDebugAssetNames = (bool)param[0];
		}
		return 1;
	}

	private void SetInventoryMode(bool bTurnOn)
	{
		ItemGrid grid = mGridInventory.Grid;
		if (bTurnOn && mFamilyInventory != null)
		{
			if (!mbInventoryEventsRegistered)
			{
				if (mFamilyInventory != null)
				{
					mFamilyInventory.InventoryChanged += OnInventoryChanged;
				}
				grid.InternalGrid.MouseDown += OnGridMouseDown;
				grid.InternalGrid.MouseMove += OnGridMouseMove;
				grid.InternalGrid.MouseUp += OnGridMouseUp;
				grid.InternalGrid.DragEnter += OnGridDragEnter;
				grid.InternalGrid.DragLeave += OnGridDragLeave;
				grid.InternalGrid.DragOver += OnGridDragOver;
				grid.InternalGrid.DragQueryContinue += OnGridDragQueryContinue;
				grid.InternalGrid.DragDrop += OnGridDragDrop;
				grid.InternalGrid.DragEnd += OnGridDragEnd;
				grid.InternalGrid.FocusLost += OnGridFocusLost;
				mFamilyInventoryDragDropWindow.DragEnter += OnGridDragEnter;
				mFamilyInventoryDragDropWindow.DragLeave += OnGridDragLeave;
				mFamilyInventoryDragDropWindow.DragOver += OnGridDragOver;
				mFamilyInventoryDragDropWindow.DragDrop += OnGridDragDrop;
				World.OnHandToolRotateToMoveCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolRotateToMoveCallback, new World.HandToolEventHandler(HandToolPickupHandler));
				World.IsInLiveDragModeCallback = (World.IsInLiveDragModeEventHandler)Delegate.Combine(World.IsInLiveDragModeCallback, new World.IsInLiveDragModeEventHandler(IsInLiveDragModeHandler));
				mLiveDragHelper.LiveDragStarted += OnLiveDragStarted;
				mLiveDragHelper.LiveDragEnded += OnLiveDragEnded;
				mbInventoryEventsRegistered = true;
			}
		}
		else if (mbInventoryEventsRegistered)
		{
			if (mFamilyInventory != null)
			{
				mFamilyInventory.InventoryChanged -= OnInventoryChanged;
			}
			grid.InternalGrid.MouseDown -= OnGridMouseDown;
			grid.InternalGrid.MouseMove -= OnGridMouseMove;
			grid.InternalGrid.MouseUp -= OnGridMouseUp;
			grid.InternalGrid.DragEnter -= OnGridDragEnter;
			grid.InternalGrid.DragLeave -= OnGridDragLeave;
			grid.InternalGrid.DragOver -= OnGridDragOver;
			grid.InternalGrid.DragQueryContinue -= OnGridDragQueryContinue;
			grid.InternalGrid.DragDrop -= OnGridDragDrop;
			grid.InternalGrid.DragEnd -= OnGridDragEnd;
			mFamilyInventoryDragDropWindow.DragEnter -= OnGridDragEnter;
			mFamilyInventoryDragDropWindow.DragLeave -= OnGridDragLeave;
			mFamilyInventoryDragDropWindow.DragOver -= OnGridDragOver;
			mFamilyInventoryDragDropWindow.DragDrop -= OnGridDragDrop;
			World.OnHandToolRotateToMoveCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolRotateToMoveCallback, new World.HandToolEventHandler(HandToolPickupHandler));
			World.IsInLiveDragModeCallback = (World.IsInLiveDragModeEventHandler)Delegate.Remove(World.IsInLiveDragModeCallback, new World.IsInLiveDragModeEventHandler(IsInLiveDragModeHandler));
			mLiveDragHelper.LiveDragStarted -= OnLiveDragStarted;
			mLiveDragHelper.LiveDragEnded -= OnLiveDragEnded;
			mbInventoryEventsRegistered = false;
		}
	}

	private void OnGridMouseDown(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		if (eventArgs.MouseKey != MouseKeys.kMouseLeft)
		{
			return;
		}
		ItemGridCellItem cellItem = default(ItemGridCellItem);
		if (mCatalogGrid.GetItemAtPosition(eventArgs.MousePosition, ref cellItem))
		{
			mClickedItemWin = cellItem.mWin as InventoryItemWin;
			if (mClickedItemWin != null && !mClickedItemWin.InUse)
			{
				mClickedItemWin.ItemDrawState |= 3u;
			}
		}
		UIManager.SetCaptureTarget(InputContext.kICMouse, sender);
	}

	private void OnGridMouseMove(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		if (!(mClickedItemWin == null) || mbDragging)
		{
			return;
		}
		ItemGridCellItem cellItem = default(ItemGridCellItem);
		if (mCatalogGrid.GetItemAtPosition(eventArgs.MousePosition, ref cellItem))
		{
			InventoryItemWin inventoryItemWin = cellItem.mWin as InventoryItemWin;
			if (inventoryItemWin != mLastHighlightedItemWin)
			{
				if (mLastHighlightedItemWin != null)
				{
					mLastHighlightedItemWin.ItemDrawState &= 4294967293u;
				}
				mLastHighlightedItemWin = inventoryItemWin;
				if (mLastHighlightedItemWin != null && !mLastHighlightedItemWin.InUse)
				{
					mLastHighlightedItemWin.ItemDrawState |= 2u;
				}
			}
		}
		else if (mLastHighlightedItemWin != null)
		{
			mLastHighlightedItemWin.ItemDrawState &= 4294967293u;
			mLastHighlightedItemWin = null;
		}
	}

	private void OnGridMouseUp(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		if (eventArgs.MouseKey != MouseKeys.kMouseLeft)
		{
			return;
		}
		if (mClickedItemWin != null && !mClickedItemWin.InUse)
		{
			mClickedItemWin.ItemDrawState &= 4294967292u;
		}
		UIManager.ReleaseCapture(InputContext.kICMouse, sender);
		if (mClickedItemWin != null && mClickedItemWin.Tag is IInventoryItemStack inventoryItemStack)
		{
			World.OnHandToolRotateToMoveCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolRotateToMoveCallback, new World.HandToolEventHandler(HandToolPickupHandler));
			if (mClickedItemWin != null && !mClickedItemWin.InUse && mLiveDragHelper.TryAttachToHandTool(inventoryItemStack.TopObject, external: false))
			{
				mDragInfo = new InventoryPanel.InventoryDragInfo();
				mDragInfo.mDragOriginatingInventory = mFamilyInventory;
				mDragInfo.mbDragOriginIsStack = false;
				mDragInfo.mDragOriginStack = inventoryItemStack;
				mDragInfo.mDragOriginWin = mClickedItemWin;
				if (mLastHighlightedItemWin != null)
				{
					mLastHighlightedItemWin.ItemDrawState = 0u;
					mLastHighlightedItemWin = null;
				}
				mClickedItemWin.ItemDrawState = 1u;
				mClickedItemWin.GrabAllHandleWin.DrawState = 1u;
				mClickedItemWin.PreviewStackItemCount -= mLiveDragHelper.DraggedObjectsCount;
				mLiveDragHelper.StartBuyModeDrag(sender, new LiveDragData(mDragInfo), fromHandTool: false);
			}
			World.OnHandToolRotateToMoveCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolRotateToMoveCallback, new World.HandToolEventHandler(HandToolPickupHandler));
		}
		mClickedItemWin = null;
	}

	private void OnGridFocusLost(WindowBase sender, UIFocusChangeEventArgs eventArgs)
	{
		if (!mbDragging && mLastHighlightedItemWin != null)
		{
			mLastHighlightedItemWin.ItemDrawState &= 4294967293u;
			mLastHighlightedItemWin = null;
		}
	}

	private void OnGridDragEnter(WindowBase sender, UIDragEventArgs eventArgs)
	{
		if (!(eventArgs.Data is LiveDragData) || mFamilyInventory == null)
		{
			return;
		}
		if (mDragInfo != null && mDragInfo.mDragOriginStack != null && mDragInfo.mDragOriginStack.Count > 0)
		{
			if (mDragInfo.mbDragOriginIsStack)
			{
				eventArgs.Result = mFamilyInventory.CanAddStackToInventory(mDragInfo.mDragOriginStack);
			}
			else
			{
				eventArgs.Result = mFamilyInventory.CanAddObjectToInventory(mDragInfo.mDragOriginStack.TopObject);
			}
		}
		else
		{
			eventArgs.Result = CanAddDraggedObjectsToFamilyInventory();
		}
	}

	private void OnGridDragOver(WindowBase sender, UIDragEventArgs eventArgs)
	{
		if (!(eventArgs.Data is LiveDragData))
		{
			return;
		}
		ItemGridCellItem cellItem = default(ItemGridCellItem);
		if (mLastDragHighlightedWin != null)
		{
			mInsertionType = mLastDragHighlightedWin.UpdateHighlight(mLastDragHighlightedWin.ScreenToWindow(sender.WindowToScreen(eventArgs.MousePosition)), mbLastDragCanStack);
		}
		if (mCatalogGrid.GetItemAtPosition(mCatalogGrid.ScreenToWindow(sender.WindowToScreen(eventArgs.MousePosition)), ref cellItem))
		{
			InventoryItemWin inventoryItemWin = cellItem.mWin as InventoryItemWin;
			if (mLastDragHighlightedWin != inventoryItemWin && (inventoryItemWin == null || !inventoryItemWin.InUse) && (mDragInfo == null || mDragInfo.mDragOriginWin == null || mDragInfo.mDragOriginWin != inventoryItemWin))
			{
				mLastDragHighlightedWin = inventoryItemWin;
				if (mLastDragHighlightedWin != null)
				{
					IInventoryItemStack stack = cellItem.mTag as IInventoryItemStack;
					mbLastDragCanStack = mLiveDragHelper.DraggedObjectsCount > 0 && mFamilyInventory.CanAddObjectToStack(mLiveDragHelper.TopDraggedObject, stack);
					mInsertionType = mLastDragHighlightedWin.UpdateHighlight(mLastDragHighlightedWin.ScreenToWindow(sender.WindowToScreen(eventArgs.MousePosition)), mbLastDragCanStack);
				}
			}
			else if (inventoryItemWin == null)
			{
				mInsertionType = InventoryItemWin.InsertionType.None;
			}
		}
		else
		{
			mInsertionType = InventoryItemWin.InsertionType.None;
		}
		if (mInsertionType == InventoryItemWin.InsertionType.None)
		{
			mMiddlePuckWin.DrawState |= 2u;
		}
		else
		{
			mMiddlePuckWin.DrawState &= 4294967293u;
		}
	}

	private void OnGridDragLeave(WindowBase sender, UIDragEventArgs eventArgs)
	{
		if (!(eventArgs.Data is LiveDragData))
		{
			return;
		}
		WindowBase windowFromPoint = UIManager.GetWindowFromPoint(sender.WindowToScreen(eventArgs.MousePosition));
		if ((!(windowFromPoint != null) || windowFromPoint.ID != 107707907) && !(windowFromPoint == mCatalogGrid))
		{
			mMiddlePuckWin.DrawState &= 4294967293u;
			if (mLastDragHighlightedWin != null)
			{
				mInsertionType = mLastDragHighlightedWin.UpdateHighlight(mLastDragHighlightedWin.ScreenToWindow(sender.WindowToScreen(eventArgs.MousePosition)), mbLastDragCanStack);
				mLastDragHighlightedWin = null;
			}
		}
	}

	private void OnGridDragQueryContinue(WindowBase sender, UIQueryContinueDragEventArgs eventArgs)
	{
		if (eventArgs.MouseKey == MouseKeys.kMouseLeft)
		{
			if (!eventArgs.MouseDown)
			{
				if (!(eventArgs.DestinationWindow == mLiveDragHelper))
				{
					eventArgs.Action = DragAction.Drop;
					return;
				}
				UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.ToggleInventoryObject, 0f, 0f, 1, 0);
				World.OnHandToolRotateToMoveCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolRotateToMoveCallback, new World.HandToolEventHandler(HandToolPickupHandler));
				if (mLiveDragHelper.ShouldEndBuyModeDrag())
				{
					eventArgs.Action = DragAction.Drop;
					World.OnHandToolRotateToMoveCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolRotateToMoveCallback, new World.HandToolEventHandler(HandToolPickupHandler));
					return;
				}
				if (IsDraggingFromInventory())
				{
					if (mDragInfo.mbDragOriginIsStack && mDragInfo.mDragOriginatingInventory != null)
					{
						while (mDragInfo.mDragOriginStack.Count > mLiveDragHelper.DraggedObjectsCount && mDragInfo.mDragOriginatingInventory.TryRemoveTopObjectFromStack(mDragInfo.mDragOriginStack))
						{
						}
					}
					SetInventoryDragFlag();
				}
				World.OnHandToolRotateToMoveCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolRotateToMoveCallback, new World.HandToolEventHandler(HandToolPickupHandler));
			}
			else
			{
				Vector2 cursorPosition = UIManager.GetCursorPosition();
				UserToolUtils.ForwardUserToolMouseEvent(UserToolUtils.UserToolMouseEventType.kUserToolMouseDown, cursorPosition.x, cursorPosition.y, 1000u, 0u);
			}
		}
		eventArgs.Action = DragAction.Continue;
	}

	private void SubmitUndoableForInventoryDrop(int t)
	{
		UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.ToggleInventoryObject, 0f, 0f, t, 0);
		UserToolUtils.ForwardUserToolTriggerEvent(UserToolUtils.TriggerAction.kTypeTriggerDown, 39129092u);
	}

	private void ResetCurrentHandToolOperation()
	{
		ClearTools();
		SelectHandTool();
		ResetHandTool();
	}

	private bool CanAddDraggedObjectsToFamilyInventory()
	{
		bool flag = true;
		List<ObjectGuid> childrenAsList = mFamilyInventory.GetChildrenAsList(mLiveDragHelper.TopDraggedObject);
		IRenovationModel interiorDesignerModel = Responder.Instance.BuyModel.InteriorDesignerModel;
		if (interiorDesignerModel != null)
		{
			flag = interiorDesignerModel.CanAddObjectToFamilyInventory(mLiveDragHelper.TopDraggedObject);
			foreach (ObjectGuid item in childrenAsList)
			{
				flag = flag && interiorDesignerModel.CanAddObjectToFamilyInventory(item);
			}
			if (!flag)
			{
				return false;
			}
		}
		if (childrenAsList.Count <= 0)
		{
			flag = UserToolUtils.CheckDeleteObject(mLiveDragHelper.TopDraggedObject) == null && mFamilyInventory.CanAddObjectToInventory(mLiveDragHelper.TopDraggedObject);
		}
		else
		{
			flag = mFamilyInventory.CanAddObjectToInventory(mLiveDragHelper.TopDraggedObject);
			foreach (ObjectGuid item2 in childrenAsList)
			{
				flag = flag && mFamilyInventory.CanAddObjectToInventory(item2) && UserToolUtils.CheckDeleteObject(item2) == null;
			}
		}
		return flag;
	}

	private bool AddDraggedObjectsToFamilyInventory(int index)
	{
		if (mLiveDragHelper.DraggedObjects.Count == 0)
		{
			return true;
		}
		if (!CanAddDraggedObjectsToFamilyInventory())
		{
			return false;
		}
		ObjectGuid[] array = new ObjectGuid[mLiveDragHelper.DraggedObjects.Count];
		mLiveDragHelper.DraggedObjects.CopyTo(array);
		ObjectGuid[] array2 = array;
		foreach (ObjectGuid objectGuid in array2)
		{
			UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.ToggleInventoryObject, 0f, 0f, 2, 0);
			ResetCurrentHandToolOperation();
			if (!mFamilyInventory.CanAddObjectToInventory(objectGuid))
			{
				continue;
			}
			List<ObjectGuid> childrenAsList = mFamilyInventory.GetChildrenAsList(objectGuid);
			foreach (ObjectGuid item in childrenAsList)
			{
				UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.ToggleInventoryObject, 0f, 0f, 2, 0);
				World.HandToolAttach(item, dropOnMouseUp: false);
				if (mFamilyInventory.CanAddObjectToInventory(item))
				{
					World.AddObjectToScene(item);
					SubmitUndoableForInventoryDrop(2);
					World.HandToolDetach();
					mFamilyInventory.TryUnparentAndAddObjectToInventory(item);
					continue;
				}
				return false;
			}
			UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.ToggleInventoryObject, 0f, 0f, 1, 0);
			World.HandToolAttach(objectGuid, dropOnMouseUp: false);
			bool flag = false;
			if ((index < 0) ? mFamilyInventory.TryAddObjectToInventory(objectGuid) : mFamilyInventory.TryInsertObjectAt(objectGuid, index, mInsertionType == InventoryItemWin.InsertionType.Stack))
			{
				SubmitUndoableForInventoryDrop(1);
				World.AddObjectToScene(objectGuid);
				mLiveDragHelper.ConsumeDraggedObjectsTopObject(removeFromWorld: true);
				return true;
			}
		}
		return false;
	}

	private void OnGridDragDrop(WindowBase sender, UIDragEventArgs eventArgs)
	{
		if (!(eventArgs.Data is LiveDragData))
		{
			return;
		}
		mbDragging = false;
		bool flag = false;
		int num = mCatalogGrid.GetItemIndexAtPosition(mCatalogGrid.ScreenToWindow(sender.WindowToScreen(eventArgs.MousePosition)));
		if (mInsertionType == InventoryItemWin.InsertionType.After)
		{
			num++;
		}
		bool flag2 = mInsertionType != InventoryItemWin.InsertionType.None;
		if (mDragInfo != null && mDragInfo.mDragOriginatingInventory != null)
		{
			mDragInfo.mDragDestinationInventory = mFamilyInventory;
			if (mDragInfo.mDragOriginatingInventory == mDragInfo.mDragDestinationInventory && (mDragInfo.mbDragOriginIsStack || mDragInfo.mDragOriginStack.Count == 1))
			{
				int num2 = mDragInfo.mDragOriginatingInventory.InventoryItems.IndexOf(mDragInfo.mDragOriginStack);
				if (num2 == num && mInsertionType == InventoryItemWin.InsertionType.Stack)
				{
					mInsertionType = InventoryItemWin.InsertionType.Before;
				}
			}
			mDragInfo.mDragDestinationIndex = num;
			mDragInfo.mbDragDestinationInsert = flag2;
			flag = true;
		}
		else
		{
			flag = true;
			mFamilyInventory.InventoryChanged -= OnInventoryChanged;
			World.OnHandToolRotateToMoveCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolRotateToMoveCallback, new World.HandToolEventHandler(HandToolPickupHandler));
			if (flag2)
			{
				flag = AddDraggedObjectsToFamilyInventory(num);
				if (flag)
				{
					mLiveDragHelper.PurgeHandToolObjects();
				}
			}
			else if (mLiveDragHelper.DragIsFromInventoryToInventory())
			{
				eventArgs.Result = mLiveDragHelper.TryAddHandToolObjectsToInventory(mFamilyInventory);
			}
			else
			{
				int index = -1;
				flag = AddDraggedObjectsToFamilyInventory(index);
				if (flag)
				{
					mLiveDragHelper.PurgeHandToolObjects();
				}
			}
			mFamilyInventory.InventoryChanged += OnInventoryChanged;
			World.OnHandToolRotateToMoveCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolRotateToMoveCallback, new World.HandToolEventHandler(HandToolPickupHandler));
			RepopulateInventory();
		}
		eventArgs.Result = flag;
	}

	private void OnGridDragEnd(WindowBase sender, UIDragEventArgs eventArgs)
	{
		if (!(eventArgs.Data is LiveDragData))
		{
			return;
		}
		mbDragging = false;
		int num = -1;
		bool flag = true;
		mFamilyInventorySellAllButton.Visible = true;
		mFamilyInventorySellButton.Visible = false;
		if (eventArgs.Result)
		{
			mFamilyInventory.InventoryChanged -= OnInventoryChanged;
			World.OnHandToolRotateToMoveCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolRotateToMoveCallback, new World.HandToolEventHandler(HandToolPickupHandler));
			if (mDragInfo != null)
			{
				if (mDragInfo.mDragOriginStack != null && mDragInfo.mDragOriginatingInventory != null)
				{
					int num2 = mDragInfo.mDragOriginatingInventory.InventoryItems.IndexOf(mDragInfo.mDragOriginStack);
					int count = mDragInfo.mDragOriginatingInventory.InventoryItems.Count;
					flag = ((!mDragInfo.mbDragOriginIsStack || mDragInfo.mDragDestinationInventory == null) ? (flag & mDragInfo.mDragOriginatingInventory.TryRemoveTopObjectFromStack(mDragInfo.mDragOriginStack)) : (flag & mDragInfo.mDragOriginatingInventory.TryRemoveStackFromInventory(mDragInfo.mDragOriginStack)));
					if (flag && mDragInfo.mDragDestinationInventory == mDragInfo.mDragOriginatingInventory && mDragInfo.mbDragDestinationInsert && num2 < mDragInfo.mDragDestinationIndex)
					{
						mDragInfo.mDragDestinationIndex -= count - mDragInfo.mDragOriginatingInventory.InventoryItems.Count;
					}
				}
				if (mDragInfo.mDragDestinationInventory != null)
				{
					if (mDragInfo.mbDragDestinationInsert)
					{
						flag &= mDragInfo.mDragDestinationInventory.TryInsertNewStackAt(mLiveDragHelper.DraggedObjects, mDragInfo.mDragDestinationIndex, mInsertionType == InventoryItemWin.InsertionType.Stack);
						mLiveDragHelper.PurgeHandToolObjects();
					}
					else
					{
						flag &= mLiveDragHelper.TryAddHandToolObjectsToInventory(mDragInfo.mDragDestinationInventory);
					}
				}
			}
			mFamilyInventory.InventoryChanged += OnInventoryChanged;
			World.OnHandToolRotateToMoveCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolRotateToMoveCallback, new World.HandToolEventHandler(HandToolPickupHandler));
			if (flag)
			{
				if (mDragInfo != null && mDragInfo.mDragOriginWin != null)
				{
					num = mCatalogGrid.Items.FindIndex((ItemGridCellItem item) => item.mWin == mDragInfo.mDragOriginWin);
				}
				RepopulateInventory();
			}
		}
		else
		{
			World.OnHandToolRotateToMoveCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolRotateToMoveCallback, new World.HandToolEventHandler(HandToolPickupHandler));
			mLiveDragHelper.PurgeHandToolObjects();
			if (mDragInfo != null && mDragInfo.mDragOriginWin != null)
			{
				num = mCatalogGrid.Items.FindIndex((ItemGridCellItem item) => item.mWin == mDragInfo.mDragOriginWin);
				if (num >= 0)
				{
					ZoopBack(mDragInfo.mDragOriginStack.TopObject, sender.WindowToScreen(eventArgs.MousePosition), mDragInfo.mDragOriginWin.Parent.WindowToScreen(mDragInfo.mDragOriginWin.Position));
				}
			}
			World.OnHandToolRotateToMoveCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolRotateToMoveCallback, new World.HandToolEventHandler(HandToolPickupHandler));
		}
		if (mLiveDragHelper.DraggedObjectsCount == 0)
		{
			mDragInfo = null;
		}
		else if (mDragInfo != null && mDragInfo.mDragOriginWin != null && num != -1)
		{
			InventoryItemWin inventoryItemWin = mCatalogGrid.Items[num].mWin as InventoryItemWin;
			if (inventoryItemWin != null)
			{
				mDragInfo.mDragOriginWin = inventoryItemWin;
				mDragInfo.mDragOriginWin.ItemDrawState = 1u;
				mDragInfo.mDragOriginWin.GrabAllHandleWin.DrawState = 1u;
				mDragInfo.mDragOriginWin.PreviewStackItemCount = mDragInfo.mDragOriginStack.Count - mLiveDragHelper.DraggedObjectsCount;
			}
		}
	}

	private void OnGrabAllHandleWinMouseDown(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		if (eventArgs.MouseKey == MouseKeys.kMouseLeft)
		{
			sender.DrawState |= 3u;
			mClickedItemWin = sender.Parent as InventoryItemWin;
			UIManager.SetCaptureTarget(InputContext.kICMouse, sender);
		}
	}

	private void OnGrabAllHandleWinMouseUp(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		if (eventArgs.MouseKey != MouseKeys.kMouseLeft)
		{
			return;
		}
		sender.DrawState &= 4294967292u;
		IInventoryItemStack inventoryItemStack = ((mClickedItemWin != null) ? (mClickedItemWin.Tag as IInventoryItemStack) : null);
		if (inventoryItemStack != null)
		{
			World.OnHandToolRotateToMoveCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolRotateToMoveCallback, new World.HandToolEventHandler(HandToolPickupHandler));
			if (mClickedItemWin != null && !mClickedItemWin.InUse && mLiveDragHelper.TryAttachToHandTool(inventoryItemStack.StackObjects))
			{
				mDragInfo = new InventoryPanel.InventoryDragInfo();
				mDragInfo.mDragOriginatingInventory = mFamilyInventory;
				mDragInfo.mbDragOriginIsStack = true;
				mDragInfo.mDragOriginStack = inventoryItemStack;
				mDragInfo.mDragOriginWin = mClickedItemWin;
				if (mLastHighlightedItemWin != null)
				{
					mLastHighlightedItemWin.ItemDrawState = 0u;
					mLastHighlightedItemWin = null;
				}
				mClickedItemWin.ItemDrawState = 1u;
				mClickedItemWin.GrabAllHandleWin.DrawState = 1u;
				mClickedItemWin.PreviewStackItemCount -= mLiveDragHelper.DraggedObjectsCount;
				mLiveDragHelper.StartBuyModeDrag(mCatalogGrid.InternalGrid, new LiveDragData(mDragInfo), fromHandTool: false);
			}
			World.OnHandToolRotateToMoveCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolRotateToMoveCallback, new World.HandToolEventHandler(HandToolPickupHandler));
		}
		UIManager.ReleaseCapture(InputContext.kICMouse, sender);
		mClickedItemWin = null;
	}

	private void OnGrabAllHandleFocusAcquired(WindowBase sender, UIFocusChangeEventArgs eventArgs)
	{
		if (!mbDragging)
		{
			sender.DrawState |= 2u;
		}
	}

	private void OnGrabAllHandleFocusLost(WindowBase sender, UIFocusChangeEventArgs eventArgs)
	{
		if (!mbDragging)
		{
			sender.DrawState &= 4294967293u;
		}
	}

	private void OnUndoRedoStateChange(object sender, EventArgs eventArgs)
	{
		World.UndoRedoStateChangeEventArgs e = eventArgs as World.UndoRedoStateChangeEventArgs;
		if (CASCompositorController.Instance.DesignModeToolActive)
		{
			mUndoButton.Enabled = CASCompositorController.Instance.Undoable;
			mRedoButton.Enabled = CASCompositorController.Instance.Redoable;
			return;
		}
		if (e != null)
		{
			mUndoButton.Enabled = e.UndoListLen != 0;
			mRedoButton.Enabled = e.RedoListLen != 0;
		}
		mTotalValueText.Caption = EAText.GetMoneyString(World.GetLotWorth(mLotId));
		mUnfurnishedValueText.Caption = EAText.GetMoneyString(World.GetUnfurnishedLotWorth(mLotId));
	}

	private void OnLotEditZonesChanged(object sender, World.OnLotEditZonesChangedEventArgs args)
	{
		if (args != null && mLotId == args.LotId)
		{
			mTotalValueText.Caption = UIUtils.FormatMoney(World.GetLotWorth(mLotId));
			mUnfurnishedValueText.Caption = UIUtils.FormatMoney(World.GetUnfurnishedLotWorth(mLotId));
		}
	}

	private void OnStoreFeaturedItemPurchaseResult(object sender, EventArgs args)
	{
		if (args is World.StoreFeaturedItemPurchaseResultEventArgs e)
		{
			Responder.Instance.StoreUI.PurchaseResult(e.ItemId, e.Type, e.FeedbackString);
		}
	}

	private void OnEyedropperPick(object sender, EventArgs eventArgs)
	{
		if (!(eventArgs is World.EyedropperPickpEventArgs e))
		{
			return;
		}
		if (e.ToolID == 4)
		{
			ResourceKey arg = e.Arg1;
			BuildBuyProduct product = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Object, arg);
			if (product != null)
			{
				uint buyCategoryFlags = product.BuyCategoryFlags;
				if (buyCategoryFlags == 0 || buyCategoryFlags == 2147483648u || product.RoomTypeFlags == 512)
				{
					mBuyModel.TransitionToBuildMode(mLotId, eventArgs);
					return;
				}
			}
			mbHandtoolResetEnabled = false;
			if (mCatalogGrid != null && product != null && ((product.BuyCategoryFlags & 0x3FFFFFFF) != 0 || sBuyDebug) && !SelectCatalogGridItem(product, bProcessChange: true) && mCatalogCategoryModeButton != null)
			{
				if (mCurrCatalogType != CatalogType.ByCategory)
				{
					OnCatalogButtonClick(mCatalogCategoryModeButton, null);
				}
				if (mCurrCatalogType == CatalogType.ByCategory)
				{
					uint categoryButtonMatchingFlags = GetCategoryButtonMatchingFlags(product.BuyCategoryFlags, product.BuySubCategoryFlags, product.BuySubCategory2Flags);
					if (categoryButtonMatchingFlags != 0)
					{
						uint buildCurrCatalogButtonId = mBuyModel.GetBuildCurrCatalogButtonId();
						if (categoryButtonMatchingFlags != buildCurrCatalogButtonId)
						{
							Button button = GetChildByID(categoryButtonMatchingFlags, recursive: true) as Button;
							if (button != null)
							{
								button.Selected = true;
								OnCatalogButtonClick(button, null);
							}
						}
					}
					if (SelectSkewerTab(product.BuyCategoryFlags) && SelectTab(product.BuySubCategoryFlags, product.BuySubCategory2Flags))
					{
						SelectCatalogGridItem(product, bProcessChange: true);
						mClearGridSelectionOnDelete = false;
					}
				}
			}
			UserToolUtils.SetCurrentUserTool(e.ToolID, e.Arg1, e.Arg2, e.Arg3, e.Arg4, 1u);
			mbHandtoolResetEnabled = true;
		}
		else
		{
			mBuyModel.TransitionToBuildMode(mLotId, eventArgs);
		}
	}

	private void HandToolPickupHandler(object sender, World.HandToolEventArgs eventArgs)
	{
		if (eventArgs.ObjectId != ObjectGuid.InvalidObjectGuid)
		{
			ObjectGuid objectGuid = World.HandToolGetObjectHeld();
			if (objectGuid == eventArgs.ObjectId && mLiveDragHelper.DraggedObjectsCount == 0)
			{
				mLiveDragHelper.StartBuyModeDrag(mLiveDragHelper, new LiveDragData(), fromHandTool: true);
			}
		}
	}

	private bool IsInLiveDragModeHandler(object sender, EventArgs eventArgs)
	{
		return true;
	}

	private void SetInventoryDragFlag()
	{
		if (mLiveDragHelper.DraggedObjectsCount == 1)
		{
			UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.ToggleInventoryObject, 0f, 0f, 3, 0);
		}
		else
		{
			UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.ToggleInventoryObject, 0f, 0f, 4, 0);
		}
	}

	private void OnLiveDragStarted()
	{
		mbDragging = true;
		if (IsDraggingFromInventory())
		{
			SetInventoryDragFlag();
			foreach (ObjectGuid draggedObject in mLiveDragHelper.DraggedObjects)
			{
				sController.mBuyModel.UnhideAndAddToWorld(draggedObject);
			}
		}
		if (mDragInfo != null)
		{
			List<ObjectGuid> draggedObjects = mLiveDragHelper.DraggedObjects;
			if (draggedObjects.Count > 0 && mHudModel.CanSellObjs(draggedObjects, out var price))
			{
				mFamilyInventorySellButton.Caption = UIUtils.FormatMoney(price);
			}
			else
			{
				mFamilyInventorySellButton.Caption = "";
			}
		}
		else
		{
			List<ObjectGuid> list = new List<ObjectGuid>();
			list.Add(World.HandToolGetObjectHeld());
			if (mHudModel.CanSellObjs(list, out var price2))
			{
				mFamilyInventorySellButton.Caption = UIUtils.FormatMoney(price2);
			}
			else
			{
				mFamilyInventorySellButton.Caption = "";
			}
		}
		mFamilyInventorySellButton.Visible = true;
		mFamilyInventorySellAllButton.Visible = false;
	}

	private void OnLiveDragEnded()
	{
		if (mbDragging && mLiveDragHelper.DraggedObjectsCount == 0)
		{
			mMiddlePuckWin.DrawState &= 4294967293u;
			if (mLastDragHighlightedWin != null)
			{
				if (mLastDragHighlightedWin.Parent != null)
				{
					mLastDragHighlightedWin.UpdateHighlight(mLastDragHighlightedWin.ScreenToWindow(Vector2.Zero), mbLastDragCanStack);
				}
				mLastDragHighlightedWin = null;
			}
			SelectHandTool();
			ResetHandTool();
			mbDragging = false;
		}
		mFamilyInventorySellAllButton.Visible = true;
		mFamilyInventorySellButton.Visible = false;
	}

	private void OnInventoryChanged()
	{
		RepopulateInventory();
	}

	private void RepopulateInventory()
	{
		StopGridPopulation();
		if (mFamilyInventory == null)
		{
			mFamilyInventorySellAllButton.Enabled = false;
			return;
		}
		int firstVisibleItem = mCatalogGrid.GetFirstVisibleItem();
		mCatalogGrid.Clear();
		List<IInventoryItemStack> inventoryItems = mFamilyInventory.InventoryItems;
		foreach (IInventoryItemStack item in inventoryItems)
		{
			int count = item.Count;
			if (count > 0)
			{
				InventoryItemWin inventoryItemWin = InventoryItemWin.MakeEmptySlot();
				inventoryItemWin.Thumbnail = item.TopObject;
				inventoryItemWin.StackItemCount = count;
				inventoryItemWin.InUse = item.InUse;
				if (inventoryItemWin.StackItemCount > 1)
				{
					inventoryItemWin.GrabAllHandleWin.MouseDown += OnGrabAllHandleWinMouseDown;
					inventoryItemWin.GrabAllHandleWin.MouseUp += OnGrabAllHandleWinMouseUp;
					inventoryItemWin.GrabAllHandleWin.DragEnter += OnGridDragEnter;
					inventoryItemWin.GrabAllHandleWin.DragLeave += OnGridDragLeave;
					inventoryItemWin.GrabAllHandleWin.DragDrop += OnGridDragDrop;
					inventoryItemWin.GrabAllHandleWin.DragOver += OnGridDragOver;
					inventoryItemWin.GrabAllHandleWin.FocusAcquired += OnGrabAllHandleFocusAcquired;
					inventoryItemWin.GrabAllHandleWin.FocusLost += OnGrabAllHandleFocusLost;
				}
				inventoryItemWin.Tag = item;
				mCatalogGrid.AddItem(new ItemGridCellItem(inventoryItemWin, item));
			}
		}
		if (mCatalogGrid.Count > 0)
		{
			mFamilyInventoryInstructionText.Visible = false;
			mFamilyInventorySellAllButton.Enabled = true;
		}
		else
		{
			mFamilyInventoryInstructionText.Visible = true;
			mFamilyInventorySellAllButton.Enabled = false;
		}
		if (firstVisibleItem >= 0)
		{
			firstVisibleItem += mCatalogGrid.InternalGrid.ColumnCount;
			if (firstVisibleItem > mCatalogGrid.Count)
			{
				firstVisibleItem = mCatalogGrid.Count - 1;
			}
			mCatalogGrid.MakeItemVisible(firstVisibleItem);
		}
		ResizeCatalogGrid(mWindowFamilyInventory, mGridInventory, mDefaultInventoryWidth, mDefaultInventoryGridColumns, 2147483646, forceResize: false);
	}

	private void OnInventorySellButtonDragEnter(WindowBase sender, UIDragEventArgs eventArgs)
	{
		eventArgs.Result = false;
		if (!(eventArgs.Data is LiveDragData))
		{
			return;
		}
		if (mDragInfo != null && mDragInfo.mDragOriginStack != null && mDragInfo.mDragOriginStack.Count > 0)
		{
			if (UserToolUtils.CheckDeleteObject(mDragInfo.mDragOriginStack.TopObject) == null)
			{
				eventArgs.Result = true;
			}
		}
		else
		{
			eventArgs.Result = UserToolUtils.CheckDeleteObject(World.HandToolGetObjectHeld()) == null;
		}
	}

	private void OnInventorySellButtonDragDrop(WindowBase sender, UIDragEventArgs args)
	{
		if (args.Data is LiveDragData)
		{
			if (mDragInfo != null && mDragInfo.mDragOriginatingInventory != null)
			{
				DeleteWhileDraggingFromInventory();
				args.Result = false;
			}
			else
			{
				UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.DeleteHandToolObject, 0f, 0f, 0, 0);
			}
		}
	}

	private void OnSellAllButtonClicked(WindowBase sender, UIButtonClickEventArgs args)
	{
		Simulator.AddObject(new OneShotFunctionTask(SellAllTask));
	}

	private void SellAllTask()
	{
		ILocalizationModel localizationModel = Responder.Instance.LocalizationModel;
		string promptText = localizationModel.LocalizeString("Ui/Caption/Buy/FamilyInventory:SellAllPrompt");
		string buttonTrue = localizationModel.LocalizeString("Ui/Caption/Buy/FamilyInventory:SellAllYes");
		string buttonFalse = localizationModel.LocalizeString("Ui/Caption/Buy/FamilyInventory:DontSellAll");
		if (!TwoButtonDialog.Show(promptText, buttonTrue, buttonFalse))
		{
			return;
		}
		ProgressDialog.Show(localizationModel.LocalizeString("Ui/Caption/Global:Processing"));
		new List<IInventoryItemStack>(mFamilyInventory.InventoryItems);
		List<ObjectGuid> list = new List<ObjectGuid>();
		foreach (IInventoryItemStack inventoryItem in mFamilyInventory.InventoryItems)
		{
			List<ObjectGuid> list2 = new List<ObjectGuid>(inventoryItem.StackObjects);
			if (mFamilyInventory.TryRemoveStackFromInventory(inventoryItem))
			{
				foreach (ObjectGuid item in list2)
				{
					list.Add(item);
				}
			}
			Simulator.Sleep(0u);
		}
		mBuyModel.SellAllItems(list);
		mUndoButton.Enabled = false;
		ProgressDialog.Close();
	}

	public static void OnPlaceObjectIntoInventory(object sender, World.InventoryEventArgs args)
	{
		if (!(sController == null))
		{
			switch ((World.InventoryOperation)args.ChangeDir)
			{
			case World.InventoryOperation.InventoryToWorldUndo:
				sController.mFamilyInventory.TryAddObjectToInventory(args.ObjectId);
				World.ObjectSetHiddenFlags(args.ObjectId, uint.MaxValue);
				break;
			case World.InventoryOperation.InventoryToWorldRedo:
				sController.mFamilyInventory.TryRemoveObjectFromInventory(args.ObjectId, addToScene: true);
				World.ObjectSetHiddenFlags(args.ObjectId, 0u);
				break;
			case World.InventoryOperation.WorldToInventoryUndo:
				sController.mFamilyInventory.TryRemoveObjectFromInventory(args.ObjectId, addToScene: true);
				World.ObjectSetHiddenFlags(args.ObjectId, 0u);
				break;
			case World.InventoryOperation.WorldToInventoryRedo:
				sController.mFamilyInventory.TryAddObjectToInventory(args.ObjectId);
				break;
			case World.InventoryOperation.OutOfInventoryDeleteRedo:
				sController.mFamilyInventory.TryRemoveObjectFromInventory(args.ObjectId);
				World.ObjectSetHiddenFlags(args.ObjectId, 0u);
				break;
			case World.InventoryOperation.OutOfInventoryDeleteUndo:
				sController.mFamilyInventory.TryAddObjectToInventory(args.ObjectId);
				break;
			}
		}
	}

	private void ZoopBack(ObjectGuid objectGuid, Vector2 startPosition, Vector2 endPosition)
	{
		if (mZoopWindow == null)
		{
			Layout layout = UIManager.LoadLayout(ResourceKey.CreateUILayoutKey("HudInventoryItemWin", 0u));
			mZoopWindow = layout.GetWindowByExportID(1) as InventoryItemWin;
			mZoopWindow.BackgroundWin.Visible = false;
			mZoopWindow.Thumbnail = objectGuid;
			mZoopWindow.Position = startPosition;
			GlideEffect glideEffect = new GlideEffect();
			glideEffect.TriggerType = EffectBase.TriggerTypes.Manual;
			glideEffect.Duration = 0.2f;
			glideEffect.InterpolationType = EffectBase.InterpolationTypes.EaseInOut;
			glideEffect.EaseTimes = new Vector2(0.2f, 0f);
			glideEffect.Offset = endPosition - startPosition;
			mZoopWindow.EffectList.Add(glideEffect);
			UIManager.GetUITopWindow().AddChild(mZoopWindow);
			glideEffect.TriggerEffect(reverse: false);
			Simulator.AddObject(new OneShotFunctionTask(KillZoop, StopWatch.TickStyles.Seconds, 0.2f));
		}
	}

	private void KillZoop()
	{
		if (mZoopWindow != null)
		{
			mZoopWindow.Parent.DestroyChild(mZoopWindow);
			mZoopWindow = null;
		}
		RepopulateInventory();
	}

	private void OnCameraControllerSwitch(CameraControllerType type)
	{
		if (type == CameraControllerType.Video)
		{
			if (base.Visible)
			{
				Hide();
			}
		}
		else if (!base.Visible)
		{
			Show();
		}
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.1.0.9782' (yours is '9.1.0.7988')
