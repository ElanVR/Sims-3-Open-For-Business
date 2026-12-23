using System;
using System.Collections.Generic;
using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.VideoRecording;
using Sims3.UI.CAS;
using Sims3.UI.Controller;
using Sims3.UI.Hud;
using Sims3.UI.Store;

namespace Sims3.UI;

public class BuildController : Window, ITooltippable
{
	private enum ControlID : uint
	{
		Unknown = 0u,
		ItemThumbnailWindow = 32u,
		ItemNameText = 33u,
		ItemPriceText = 34u,
		ContentIcon = 35u,
		FeaturedItemBorder = 48u,
		FeaturedItemDownloading = 49u,
		FeaturedItemSaleIcon = 50u,
		GridOverlayBorder = 64u,
		ToolsPuckWin = 736u,
		MiddlePuckWin = 115831032u,
		ModePuckWin = 115832448u,
		MiddlePuckBackButton = 115904816u,
		FundsText = 523u,
		TotalValueText = 1024u,
		UnfurnishedValueText = 1025u,
		StructureToolsWindow = 528u,
		StructureCreateButton = 529u,
		StructureEditButton = 530u,
		StructurePaintButton = 531u,
		IndoorRailingsButton = 565u,
		ToolSelectionPuckFireplaceButton = 4096u,
		ToolSelectionPuckTreesButton = 4097u,
		ToolSelectionPuckWallsButton = 4098u,
		ToolSelectionPuckWallpaperButton = 4099u,
		ToolSelectionPuckFoundationsButton = 4100u,
		ToolSelectionPuckDoorsButton = 4101u,
		ToolSelectionPuckRabbitHolesButton = 4102u,
		ToolSelectionPuckColumnsButton = 4103u,
		ToolSelectionPuckStairsButton = 4104u,
		ToolSelectionPuckRoofsButton = 4105u,
		ToolSelectionPuckFlowersButton = 4106u,
		ToolSelectionPuckTerrainPaintButton = 4107u,
		ToolSelectionPuckShrubsButton = 4108u,
		ToolSelectionPuckPondsButton = 4109u,
		ToolSelectionPuckRocksButton = 4110u,
		ToolSelectionPuckFencesButton = 4111u,
		ToolSelectionPuckGatesButton = 4112u,
		ToolSelectionPuckTerrainSculptButton = 4113u,
		ToolSelectionPuckFloorsButton = 4114u,
		ToolSelectionPuckPoolsButton = 4115u,
		ToolSelectionPuckWindowsButton = 4116u,
		ToolSelectionPuckArchesButton = 4117u,
		ToolSelectionPuckBasementButton = 4118u,
		ToolSelectionPuckHalfWallsButton = 4119u,
		ToolSelectionPuckFountainButton = 4120u,
		TerrainPaintToolsWindow = 592u,
		TerrainPaintButton = 593u,
		TerrainEraseButton = 594u,
		TerrainSculptToolsWindow = 608u,
		TerrainRaiseButton = 609u,
		TerrainLowerButton = 610u,
		TerrainLevelButton = 611u,
		TerrainWaterButton = 612u,
		TerrainSoftenTerrainButton = 637u,
		TerrainFlattenLotButton = 638u,
		StructureCreateEditWindow = 624u,
		StructureCreateEditCreateButton = 625u,
		StructureCreateEditButton = 626u,
		StructureCreateWindow = 632u,
		StructureCreateCreateButton = 633u,
		CatalogPuckWindow = ToolsPuckWin,
		CatalogPuckUndoButton = 738u,
		CatalogPuckRedoButton = 739u,
		CatalogPuckHandButton = 740u,
		CatalogPuckSellButton = 741u,
		CatalogPuckDesignButton = 742u,
		CatalogPuckEyeDropperButton = 743u,
		CatalogPuckDayNightButton = 744u,
		CatalogPuckIndoorGridButton = 745u,
		CatalogPuckSelectCollectionButton = 746u,
		CatalogPuckSelectExitCollectionButton = 751u,
		CatalogPuckCollectionTabsHolder = 752u,
		CatalogPuckBlueprintButton = 753u,
		CatalogPuckNormalBackgroundWin = 116709400u,
		CatalogPuckUndoRedoBackgroundWin = 116709416u,
		WallCreateTypesWindow = 768u,
		WallCreateWallButton = 769u,
		WallCreateRoomButton = 770u,
		WallCreateWallWindow = 771u,
		WallCreateDiagonalRoomButton = 772u,
		WallCreateHalfWallButton = 773u,
		HalfWallCatalogWindow = 172603795u,
		HalfWallCatalogGrid = 172604039u,
		HalfWallCustomContentButton = 172604048u,
		HalfWallCreateWallButton = 172605057u,
		HalfWallCreateRoomButton = 172605077u,
		HalfWallCreateDiagonalRoomButton = 172605092u,
		HalfWallCreateHalfWallButton = 172605108u,
		HalfWallCreateSelectWallButton = 172659753u,
		HalfWallCreateSelectPaintButton = 172659779u,
		WallCreateAndPaintWindow = 800u,
		WallPaintTabContainer = 802u,
		WallPaintCatalogGrid = 803u,
		WallPaintPanelButton = 804u,
		WallPaintRoomButton = 806u,
		WallPaintCustomContentButton = 809u,
		WallPaintMiscTab = 12810u,
		WallPaintMasonryTab = 12805u,
		WallPaintPaintTab = 12804u,
		WallPaintPanelingTab = 12802u,
		WallPaintRock_StoneTab = 12806u,
		WallPaintSidingTab = 12807u,
		WallPaintTileTab = 12801u,
		WallPaintWallpaperTab = 12803u,
		WallPaintAllTab = 12811u,
		WallPaintWallSetsTab = 12812u,
		WallCreateSelectWallButton = 12826u,
		WallCreateSelectPaintButton = 12827u,
		WallPaintSelectWallButton = 12828u,
		WallPaintSelectPaintButton = 12829u,
		FloorEditTypesWindow = 816u,
		FloorPaintTypesWindow = 832u,
		FloorPaintTabContainer = 834u,
		FloorPaintCatalogGrid = 835u,
		FloorPaintTileButton = 836u,
		FloorPaintFillButton = 837u,
		FloorPaintCustomContentButton = 840u,
		FloorPaintMiscTab = 13320u,
		FloorPaintCarpetTab = 13313u,
		FloorPaintLineoleumTab = 13318u,
		FloorPaintMasonryTab = 13317u,
		FloorPaintMetalTab = 13319u,
		FloorPaintRock_StoneTab = 13316u,
		FloorPaintTileTab = 13314u,
		FloorPaintWoodTab = 13315u,
		FloorPaintCeilingTileTab = 13322u,
		FloorPaintAllTab = 13321u,
		GenericCatalogWindow = 848u,
		GenericCatalogTabContainer = 850u,
		GenericCatalogGrid = 851u,
		GenericCustomContentButton = 854u,
		GenericBuildingsTab = 13569u,
		GenericFacadesTab = 13570u,
		GenericMiscTab = 13571u,
		GenericAllTab = 13572u,
		GenericResortTab = 13573u,
		TerrainBrushesWindow = 880u,
		TerrainBrushButton1 = 41840u,
		TerrainButtonOverlay1 = 45936u,
		TerrainSoftnessSlider1 = 50032u,
		TerrainBrushesShowToolsBackground = 890u,
		TerrainBrushesNoToolsBackground = 891u,
		TerrainPaintTypesWindow = 896u,
		TerrainPaintCatalogGrid = 899u,
		TerrainPaintBrushHolder = 900u,
		TerrainPaintCustomContentButton = 901u,
		TerrainPaintEraseWindow = 902u,
		TerrainPaintTabController = 903u,
		TerrainPaintTab1 = 906u,
		TerrainPaintTab2 = 907u,
		TerrainPaintTab3 = 908u,
		TerrainPaintTab4 = 909u,
		TerrainPaintTab5 = 910u,
		TerrainPaintTab6 = 911u,
		ConstructionCatalogWindow = 912u,
		ConstructionCatalogTabContainer = 914u,
		ConstructionCatalogGrid = 915u,
		ConstructionCustomContentButton = 919u,
		ConstructionWindowsTab = 14593u,
		ConstructionDoorsTab = 14594u,
		ConstructionColumnsTab = 14595u,
		ConstructionArchesTab = 14596u,
		ConstructionFireplacesTab = 14597u,
		ConstructionCatalogColumnSizePanel = 14752u,
		ConstructionCatalogColumnSizeSlider = 14753u,
		ConstructionCatalogColumnSizeNumberText = 14754u,
		GardeningCatalogWindow = 928u,
		GardeningCatalogTabContainer = 930u,
		GardeningCatalogGrid = 931u,
		GardeningCustomContentButton = 934u,
		GardeningFlowersTab = 14849u,
		GardeningShrubsTab = 14850u,
		GardeningTreesTab = 14851u,
		GardeningRocksTab = 14852u,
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
		PoolsCatalogWindow = 116274408u,
		PoolsCatalogToolButton = 116274336u,
		CurvedPoolToolButton = 116274341u,
		PoolsSelectObjects = 116274338u,
		PoolsMiddleWindow = 116274343u,
		PoolsGridBackground = 116274344u,
		PoolsCatalogIconButton = 116274351u,
		PoolsLeftMiddleWindow = 116274345u,
		PoolsLeftMiddleContracted = 116274361u,
		PoolsRightMiddle = 116274366u,
		PoolsRightMiddleExpanded = 116274367u,
		FountainCatalogToolButton = 116274384u,
		FountainSelectObjects = 116274386u,
		CurvedFountainToolButton = 116274389u,
		CurvedAdjustableFountainButton = 116274390u,
		FountainCatalogIconButton = 116274399u,
		CurvedPoolAdjustableToolButton = 174577648u,
		CurvedPoolsAdjustableWindow = 174578464u,
		CurvedPoolsAdjustableConvexButton = 174578336u,
		CurvedPoolsAdjustableConcaveButton = 174593680u,
		CurvedPoolsAdjustableWidthSlider = 174578368u,
		CurvedPoolsAdjustableHeightSlider = 174578384u,
		CurvedPoolsAdjustableWidthText = 174655280u,
		CurvedPoolsAdjustableHeightText = 174655360u,
		PoolObjectsCatalogWindow = 116274664u,
		PoolObjectsCatalogGrid = 116274632u,
		PoolObjectsCustomContentButton = 116274648u,
		PoolObjectsSelectPoolButton = 116274337u,
		PoolObjectsCatalogPoolObjectsButton = 116274347u,
		FountainObjectsSelectFountainButton = 116274415u,
		FountainObjectsCatalogIconButton = 116274414u,
		RoofCatalogWindow = 944u,
		RoofCatalogSkewerWindow = 952u,
		RoofAutoroofButton = 945u,
		RoofAutoroofOnButton = 948u,
		RoofAutoroofOffButton = 949u,
		RoofRemoveAllRoofsButton = 950u,
		RoofPitchButton = 951u,
		RoofCatalogTabContainer = 946u,
		RoofCatalogGrid = 947u,
		RoofCustomContentButton = RoofCatalogSkewerWindow,
		RoofCatalogTexturesTab = 15105u,
		RoofCatalogTypesTab = 15106u,
		RoofCatalogDiagonalTab = 15107u,
		RoofCatalogRoofPitchSlider = 953u,
		RoofCatalogRoofPagodaSlider = 954u,
		FoundationCatalogWindow = 697088u,
		FoundationCatalogTabContainer = 697089u,
		FoundationCatalogGrid = 697090u,
		FoundationCustomContentButton = 697095u,
		FoundationCatalogNormalTab = 697093u,
		FoundationCatalogDiagonalTab = 697094u,
		FenceCatalogWindow = 960u,
		FenceCatalogGrid = 963u,
		FenceCreateWallButton = 964u,
		FenceCreateRoomButton = 965u,
		FenceCreateFencesTab = 966u,
		FenceCreateGatesTab = 967u,
		FenceCustomContentButton = 972u,
		GatesCatalogWindow = 976u,
		StairsCatalogWindow = 992u,
		RailingsCatalogWindow = 993u,
		StairsCatalogGrid = 994u,
		RailingsCatalogGrid = 995u,
		StairsCatalogStairsButton = 996u,
		RailingsCatalogStairsButton = 997u,
		StairsCatalogRailingsButton = 998u,
		RailingsCatalogRailingsButton = 999u,
		StairWidthSlider = 1000u,
		AutoRailingsOnRadioButton = 1001u,
		AutoRailingsOffRadioButton = 1002u,
		StairsCustomContentButton = 1007u,
		RailingsCustomContentButton = 1008u,
		StairWidthNumeric = 1009u,
		StairsTabContainer = 1010u,
		StairsTab = 16161u,
		StairsSpiralTab = 16162u,
		StairWidthText = 1011u,
		AutoRailingText = 1012u,
		AutoRailingOnText = 1013u,
		AutoRailingOffText = 1014u,
		StairsCatalogElevatorsButton = 169142352u,
		RailingsCatalogElevatorsButton = 169151136u,
		ElevatorsCatalogWindow = 169146480u,
		ElevatorsCatalogGrid = 169145904u,
		ElevatorsCatalogStairsButton = 169151664u,
		ElevatorsCatalogRailingsButton = 169151712u,
		ElevatorsCatalogElevatorsButton = 169155216u,
		ElevatorsCustomContentButton = 169154880u,
		BasementCatalogWindow = 1280u,
		BasementCatalogNormalTab = 1281u,
		BasementCatalogDiagonalTab = 1282u,
		CatalogProductFilter = 189723984u,
		ToolsPuckCAStyleBackgroundWin = 1184u,
		WallsTrigger = 2415917575u,
		LevelGroup = 2415917576u,
		WallModeGroup = 2415917577u,
		Unused1 = 2415917578u,
		WallModeAll = 2415917579u,
		WallModeUp = 2415917580u,
		WallModeCutaway = 2415917581u,
		WallModeDown = 2415917582u,
		LevelUp = 2415917583u,
		LevelDown = 2415917584u,
		RoofsUpTrigger = 2415917585u,
		WallssUpTrigger = 2415917586u,
		WallsCutawayTrigger = 2415917587u,
		WallsDownTrigger = 2415917588u,
		LevelText = 2415917589u,
		CameraRotateLeft = 2415917824u,
		CameraRotateRight = 2415917825u,
		CameraZoomOut = 2415917826u,
		CameraZoomIn = 2415917827u,
		CameraPitchUp = 2415917828u,
		CameraPitchDown = 2415917829u
	}

	private enum CollectionGridControlIDs
	{
		ICON_ID = 1,
		TEXT_ID
	}

	public enum CursorIDs
	{
		CustomCursorStart = 95342848,
		DefaultCursor = CustomCursorStart,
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
		GotoLiveMode = 38010881u,
		GotoInGameStore = 38010885u,
		OpenLotFloorUp = 71937810u,
		OpenLotFloorDown = 71937828u,
		DesignTool = 39125003u,
		EyedropperTool = 39125014u,
		HandTool = 39125017u,
		SledgeTool = 39125004u,
		GridToggle = 39129093u,
		DayNightToggle = 39129094u,
		ToggleVideoRecorder = 39129344u,
		TakeSnapshot = 39129345u,
		TopDownCamToggle = 39129346u
	}

	public enum ItemState
	{
		Unknown = -1,
		Wall,
		Floor,
		Foundation,
		Stairs,
		Railing,
		Fence,
		Deck,
		Pool,
		PoolObjects,
		Roof,
		Land,
		GroundCover,
		Construction,
		Gardening,
		WallPaint,
		RabbitHole,
		Basement,
		Elevators,
		HalfWall,
		CurvedPool,
		CurvedPoolAdjustable,
		SpiralStairscase,
		TubeElevator,
		Collections,
		Count
	}

	private enum ToolState
	{
		Unknown = -1,
		Create,
		Edit,
		Paint,
		Erase,
		Raise,
		Lower,
		Level,
		Water,
		Smoothen,
		Flatten,
		SledgeHammer,
		Hand,
		Object,
		Sell,
		Design,
		Eyedropper,
		PoolTool,
		WallTool,
		RoofPitchTool,
		CurvedPool,
		Count
	}

	private enum WallToolState
	{
		Panel,
		Wall,
		Room,
		Diagonal,
		HalfWall
	}

	private enum FloorToolState
	{
		Tile,
		Fill
	}

	private enum ResourceType
	{
		TerrainSculptBrush = 78841449,
		TerrainPaintBrush = 82660274,
		TerrainWaterBrush = 101398796
	}

	public class BuildItemTooltip : Tooltip
	{
		private enum TooltipControlIDs : uint
		{
			ItemNameText = 99498496u,
			ItemDescriptionText = 99498497u,
			PriceText = 99498498u,
			BigPriceText = 117147912u,
			ItemThumbnailWindow = 121981664u,
			ItemThumbnailImage = 121985152u,
			CustomContentIcon = 121983960u,
			BuyItemNameText = 99484672u,
			AutoSizer = 99484679u
		}

		private const string kLayoutName = "BuildItemTooltip";

		private const string kLayoutNameMoneyOnly = "BuildBuyMoneyTooltip";

		private const int kTooltipWinExportID = 1;

		private const int BOTTOM_GUTTER_BUILD_ITEM = 25;

		private const int BOTTOM_GUTTER = 15;

		private const int SIDE_BOTTOM_GUTTER = 30;

		public BuildItemTooltip(BuildBuyProduct product, bool bCanAfford, ResourceKey thumbnailKey, ResourceKeyContentCategory customContentType)
			: base("BuildItemTooltip", 1)
		{
			Text text = mTooltipWindow.GetChildByID(99498496u, recursive: true) as Text;
			text.Caption = Responder.Instance.LocalizationModel.FillInTokens(false, product.CatalogName);
			Text text2 = mTooltipWindow.GetChildByID(99498497u, recursive: true) as Text;
			text2.Caption = product.Description;
			if (text2.Caption.Length == 0)
			{
				text2.Caption = " ";
			}
			Text text3 = mTooltipWindow.GetChildByID(99498498u, recursive: true) as Text;
			text3.Caption = EAText.GetMoneyString((long)product.Price);
			text3.TextColor = new Color(bCanAfford ? 4278231050u : 4290707600u);
			Window window = mTooltipWindow.GetChildByID(121981664u, recursive: true) as Window;
			if (window != null)
			{
				if (thumbnailKey != ResourceKey.kInvalidResourceKey)
				{
					window.Visible = true;
					Window window2 = mTooltipWindow.GetChildByID(121985152u, recursive: true) as Window;
					if (window2 != null)
					{
						ImageDrawable imageDrawable = window2.Drawable as ImageDrawable;
						if (imageDrawable != null)
						{
							imageDrawable.Image = UIManager.GetThumbnailImage(new ThumbnailKey(thumbnailKey, ThumbnailSize.Large));
							window2.Invalidate();
						}
					}
					CustomContentIcon customContentIcon = mTooltipWindow.GetChildByID(121983960u, recursive: true) as CustomContentIcon;
					if (customContentIcon != null)
					{
						customContentIcon.ContentType = customContentType;
						bool isCustomContent = customContentIcon.IsCustomContent;
						customContentIcon.Visible = isCustomContent;
					}
				}
				else
				{
					window.Visible = false;
				}
			}
			text.AutoSize(vertical: true);
			float y = Math.Max(text2.Position.y, text.Area.BottomRight.y + text3.Area.Height);
			text2.Position = new Vector2(text2.Position.x, y);
			text2.AutoSize(vertical: true);
			Rect area = mTooltipWindow.Area;
			float y2 = mTooltipWindow.Parent.ScreenToWindow(text2.Parent.WindowToScreen(text2.Area.BottomRight)).y + 25f;
			area.BottomRight = new Vector2(area.BottomRight.x, y2);
			mTooltipWindow.Area = area;
		}

		public BuildItemTooltip(string itemName, float price, bool bCanAfford)
			: base("BuildBuyMoneyTooltip", 1)
		{
			Text text = mTooltipWindow.GetChildByID(99484672u, recursive: true) as Text;
			text.Caption = itemName;
			Text text2 = mTooltipWindow.GetChildByID(117147912u, recursive: true) as Text;
			text2.Visible = true;
			text2.Caption = EAText.GetMoneyString((long)price);
			text2.TextColor = new Color(bCanAfford ? 4278231050u : 4290707600u);
			AutosizeBaseController autosizeBaseController = mTooltipWindow.GetChildByID(99484679u, recursive: true) as AutosizeBaseController;
			autosizeBaseController.AutosizeFields();
		}

		public BuildItemTooltip(string itemName)
			: base("BuildBuyMoneyTooltip", 1)
		{
			Text text = mTooltipWindow.GetChildByID(99484672u, recursive: true) as Text;
			text.Caption = itemName;
			Text text2 = mTooltipWindow.GetChildByID(117147912u, recursive: true) as Text;
			text2.Visible = false;
			AutosizeBaseController autosizeBaseController = mTooltipWindow.GetChildByID(99484679u, recursive: true) as AutosizeBaseController;
			autosizeBaseController.AutosizeFields();
		}
	}

	private enum PuckControlIDs : uint
	{
		Base = 2415915008u,
		LiveButton = 2415917572u
	}

	private enum SellPanelControlIDs : uint
	{
		Base = 115382032u
	}

	private enum CatalogPreviewPanelControlIDs : uint
	{
		Base = 115487584u,
		ReshowWin = 146252624u
	}

	private struct CatalogGridContext
	{
		public UserToolUtils.BuildBuyProductType mType;

		public uint mCategory;
	}

	private const float kMaxBrushSoftness = 10f;

	private const uint numTerrainBrushPanels = 2u;

	private const uint numTerrainBrushes = 12u;

	private const float PREVIEW_PANEL_SHOW_TIME = 0.3f;

	private const float PREVIEW_PANEL_HIDE_TIME = 0.75f;

	private const int CATALOG_MIN_WINDOW_WIDTH = 100;

	private const int CATALOG_POOL_BUTTON_WIDTH = 24;

	private const int CATALOG_RIGHT_GUTTER_WIDTH = 4;

	private const int CATALOG_RIGHT_GUTTER_COLLECTION_WIDTH = 37;

	private const int CATALOG_SCROLLBAR_WIDTH = 20;

	private const ulong kBuildCategoryRabbitHole = 32uL;

	private const uint kInvalidCategory = uint.MaxValue;

	private const uint kInvalidToolMode = uint.MaxValue;

	private const uint kCatalogItemDetailsWidth = 172u;

	private const uint kCatalogItemDetailsHeight = 54u;

	private const uint kCatalogItemNoDetailsWidth = 54u;

	private const uint kCatalogItemNoDetailsHeight = 54u;

	[Tunable]
	[TunableComment("Zoom Tick amount.")]
	internal static int kZoomIncrement = 10;

	[TunableComment("Pitch Tick amount.")]
	[Tunable]
	internal static int kPitchIncrement = 10;

	[Tunable]
	[TunableComment("Yaw Tick amount.")]
	internal static int kYawIncrement = 45;

	[TunableComment("Time to determine a click (in seconds).")]
	[Tunable]
	internal static float kClickTime = 0.3f;

	[TunableComment("Camera Lerp time on click (in seconds)")]
	[Tunable]
	internal static float kLerpTime = 0.5f;

	private bool mbUseBackButton = true;

	private PuckController mPuckController;

	private IHudModel mHudModel;

	private BBCatalogPreviewPanelController mCatalogPreviewController;

	private WindowBase mCatalogPreviewPanelReshowWin;

	private Rect mOriginalCatalogPreviewPanelReshowWinArea;

	private BBSellPanelController mSellPanelController;

	private bool mbSellPanelToolPuckVisibitySave = true;

	private bool mbSellPanelMiddlePuckVisibitySave = true;

	private bool mbSellPanelModePuckVisibitySave = true;

	private bool mbSellPanelTabHolderVisibilitySave = true;

	private Window mCurrentToolsWindow;

	private Window mCurrentCatalogWindow;

	private ItemGrid mCurrentCatalogGrid;

	private TabContainer mCurrentCatalogTabContainer;

	private Window mToolsPuckCAStyleBackgroundWin;

	private Text mTotalValueText;

	private Text mUnfurnishedValueText;

	private Window mCreateEditPaintToolsWindow;

	private Window mCreateEditToolsWindow;

	private Window mCreateToolsWindow;

	private Window mWallCreateAndPaintWindow;

	private TabContainer mWallPaintTabContainer;

	private ExpandableCatalogGrid mWallPaintCatalogGrid;

	private Window mWallCreateTypesWindow;

	private Window mFloorEditTypesWindow;

	private Window mFloorPaintTypesWindow;

	private TabContainer mFloorPaintTabContainer;

	private ExpandableCatalogGrid mFloorPaintCatalogGrid;

	private Button mFloorPaintCustomContentButton;

	private Window mGenericCatalogWindow;

	private ExpandableCatalogGrid mGenericCatalogGrid;

	private Button mGenericCustomContentButton;

	private TabContainer mGenericCatalogTabContainer;

	private Window mTerrainPaintToolsWindow;

	private Window mTerrainSculptToolsWindow;

	private Window mTerrainBrushesWindow;

	private Button mTerrainRaiseButton;

	private Button mTerrainLowerButton;

	private Button mTerrainLevelButton;

	private Button mTerrainWaterButton;

	private Button mTerrainSoftenTerrainButton;

	private Button mTerrainFlattenLotButton;

	private Window mTerrainPaintTypesWindow;

	private ExpandableCatalogGrid mTerrainPaintCatalogGrid;

	private Window mTerrainPaintBrushHolder;

	private Window mTerrainPaintEraseWindow;

	private Button mTerrainPaintCustomContentButton;

	private TabContainer mTerrainPaintTabContainer;

	private Button mWallCreateSelectWallButton;

	private Button mWallCreateSelectPaintButton;

	private Button mWallPaintSelectWallButton;

	private Button mWallPaintSelectPaintButton;

	private Button mWallCreateWallButton;

	private Button mWallCreateRoomButton;

	private Button mWallCreateDiagonalRoomButton;

	private Button mWallCreateHalfWallButton;

	private Button mWallPaintPanelButton;

	private Button mWallPaintRoomButton;

	private Button mFloorPaintTileButton;

	private Button mFloorPaintFillButton;

	private Button mHalfWallCreateWallButton;

	private Button mHalfWallCreateRoomButton;

	private Button mHalfWallCreateDiagonalRoomButton;

	private Button mHalfWallCreateHalfWallButton;

	private Window mHalfWallCatalogWindow;

	private ExpandableCatalogGrid mHalfWallCatalogGrid;

	private Button mHalfWallCustomContentButton;

	private Button mHalfWallCreateSelectPaintButton;

	private Button mHalfWallCreateSelectWallButton;

	private Window mFenceCatalogWindow;

	private ExpandableCatalogGrid mFenceCatalogGrid;

	private Button mFenceCatalogCreateWallButton;

	private Button mFenceCatalogCreateRoomButton;

	private Button mFenceCustomContentButton;

	private Button mFenceCreateFenceButton;

	private Button mFenceCreateGateButton;

	private Window mGatesCatalogWindow;

	private ExpandableCatalogGrid mGatesCatalogGrid;

	private Button mGatesCustomContentButton;

	private Button mGatesCreateFenceButton;

	private Button mGatesCreateGateButton;

	private Window mConstructionCatalogWindow;

	private ExpandableCatalogGrid mConstructionCatalogGrid;

	private Vector2 mConstructionCatalogGridInitialTopLeft;

	private Button mConstructionCustomContentButton;

	private TabContainer mConstructionCatalogTabContainer;

	private Window mConstructionCatalogColumnSizePanel;

	private Slider mColumnSizeSlider;

	private Text mColumnSizeText;

	private Window mGardeningCatalogWindow;

	private ExpandableCatalogGrid mGardeningCatalogGrid;

	private Button mGardeningCustomContentButton;

	private TabContainer mGardeningCatalogTabContainer;

	private Window mPoolsCatalogWindow;

	private Button mPoolsCatalogToolButton;

	private Button mPoolSelectObjectsButton;

	private Window mPoolsMiddleWindow;

	private Button mPoolsCurvedAdjustableButton;

	private Window mPoolsCurvedAdjustableWindow;

	private Button mPoolsCurvedAdjustableConvexButton;

	private Button mPoolsCurvedAdjustableConcaveButton;

	private Slider mPoolsCurvedAdjustableWidthSlider;

	private Slider mPoolsCurvedAdjustableHeightSlider;

	private Text mPoolsCurvedAdjustableWidthText;

	private Text mPoolsCurvedAdjustableHeightText;

	private BuildBuyProduct mActivePoolCurvedAdjustableProduct;

	private Button mToolSelectionPuckPoolsButton;

	private Button mToolSelectionPuckFountainsButton;

	private Window mPoolObjectsCatalogWindow;

	private ExpandableCatalogGrid mPoolObjectsCatalogGrid;

	private Button mPoolObjectsCustomContentButton;

	private Button mPoolObjectsSelectPoolButton;

	private Button mPoolCatalogIconButton;

	private Button mPoolObjectsCatalogPoolObjectsButton;

	private Window mPoolsLeftMiddleWindow;

	private Window mPoolsLeftMiddleContracted;

	private Window mPoolsRightMiddle;

	private Window mPoolsRightMiddleExpanded;

	private Button mFountainCatalogToolButton;

	private Button mFountainSelectObjects;

	private Button mCurvedAdjustableFountainButton;

	private Button mFountainCatalogIconButton;

	private Button mFountainObjectsSelectFountainButton;

	private Button mFountainObjectsCatalogIconButton;

	private Window mRoofCatalogWindow;

	private Window mRoofCatalogSkewerWindow;

	private TabContainer mRoofCatalogTabContainer;

	private ExpandableCatalogGrid mRoofCatalogGrid;

	private Button mRoofCustomContentButton;

	private Slider mRoofPitchSlider;

	private Slider mRoofPagodaCurveSlider;

	private Button mAutoRoofOnButton;

	private Button mRemoveAllRoofsButton;

	private Button mAutoRoofOffButton;

	private Button mRoofPitchButton;

	private Window mFoundationCatalogWindow;

	private Button mFoundationCatalogSquareButton;

	private Button mFoundationCatalogDiagonalButton;

	private ExpandableCatalogGrid mFoundationCatalogGrid;

	private Button mFoundationCustomContentButton;

	private Window mStairsCatalogWindow;

	private Window mRailingsCatalogWindow;

	private ExpandableCatalogGrid mStairsCatalogGrid;

	private ExpandableCatalogGrid mRailingsCatalogGrid;

	private TabContainer mStairsTabContainer;

	private Button mStairsCatalogStairsButton;

	private Button mRailingsCatalogStairsButton;

	private Button mStairsCatalogRailingsButton;

	private Button mRailingsCatalogRailingsButton;

	private Button mAutoRailingsOnRadioButton;

	private Button mAutoRailingsOffRadioButton;

	private Slider mStairWidthSlider;

	private Button mStairsCustomContentButton;

	private Button mRailingsCustomContentButton;

	private Text mStairWidthNumeric;

	private Text mStairWidthText;

	private Text mAutoRailingText;

	private Text mAutoRailingOnText;

	private Text mAutoRailingOffText;

	private Button mStairsCatalogElevatorsButton;

	private Button mRailingsCatalogElevatorsButton;

	private Window mElevatorsCatalogWindow;

	private ExpandableCatalogGrid mElevatorsCatalogGrid;

	private Button mElevatorsCatalogElevatorsButton;

	private Button mElevatorsCatalogStairsButton;

	private Button mElevatorsCatalogRailingsButton;

	private Button mElevatorsCustomContentButton;

	private Window mBasementCatalogWindow;

	private Button mBasementCatalogSquareButton;

	private Button mBasementCatalogDiagonalButton;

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

	private CatalogProductFilter mCatalogProductFilter;

	private Window mCatalogPuckWindow;

	private Window mToolsPuckWin;

	private Window mMiddlePuckWin;

	private Window mModePuckWin;

	private Window mCatalogPuckNormalBackgroundWin;

	private Window mCatalogPuckUndoRedoBackgroundWin;

	private Button mCatalogPuckUndoButton;

	private Button mCatalogPuckRedoButton;

	private Button mMiddlePuckBackButton;

	private Button mCatalogPuckSellButton;

	private Button mCatalogHandToolButton;

	private Button mCatalogDesignToolButton;

	private Button mCatalogEyeDropperToolButton;

	private Button mCatalogDayNightButton;

	private Button mCatalogIndoorGridButton;

	private Button mCatalogCollectionButton;

	private Button mExitCatalogCollectionButton;

	private WindowBase mCollectionsTabHolder;

	private Button mWallPaintCustomContentButton;

	private ControlID mControlSelection;

	private IBuildModel mBuildModel;

	private static ulong sLotId = 0uL;

	private bool mbInSimlessBuildMode = true;

	private bool mbNoCharge;

	private bool mbEnteredThroughFountain;

	private ToolState mToolState = ToolState.Unknown;

	private ToolState mBrushSizeSelectorState = ToolState.Unknown;

	private ItemState mItemState = ItemState.Unknown;

	private WallToolState mWallToolState;

	private WallToolState mWallPaintToolState;

	private WallToolState mFenceToolState = WallToolState.Wall;

	private FloorToolState mFloorToolState;

	private ToolState[] mItemToolStates = new ToolState[24];

	private ToolMessageID mToolID = ToolMessageID.Unknown;

	private ToolMessageID mToolAssociatedWithCatalog = ToolMessageID.Unknown;

	private ToolState mToolStateAssociatedWithCatalog = ToolState.Unknown;

	private UserToolUtils.BuildBuyProductType mProductTypeAssociatedWithCatalog = UserToolUtils.BuildBuyProductType.Invalid;

	private uint mCategoryAssociatedWithCatalog;

	private BuildBuyProduct.eWallPatternSubsort mWallPatternType = BuildBuyProduct.eWallPatternSubsort.Paint;

	private BuildBuyProduct.eFloorPatternSubsort mFloorPatternType = BuildBuyProduct.eFloorPatternSubsort.Carpet;

	private FenceCreateType mFenceCreateType;

	private DeckType mDeckType = DeckType.Deck;

	private BasementType mBasementType;

	private TerrainBrushSort mTerrainTypeFilter = TerrainBrushSort.Grass;

	private BuildBuyProduct.eBuildCategory mConstructionFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryWindow;

	private BuildBuyProduct.eBuildCategory mGardeningFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryFlower;

	private BuildBuyProduct.eBuildCategory mCommunityFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryRabbitHole;

	private RoofType mRoofType;

	private StairType mStairType;

	private bool mbAutoRoofEnabled = true;

	private bool mbAutoRoofActive = true;

	private bool mbRoofChangesAllowed = true;

	private BuildBuyProduct mAutoRoofProduct;

	private float mTerrainBrushRadius = 1f;

	private float mTerrainBrushSoftness = 5f;

	private int[] mCurvedPoolAdjustableDims = new int[2] { 1, 1 };

	private uint mRoomCategoryFlags = uint.MaxValue;

	private uint mRoomCategoryFlagsToExclude;

	private string[] mItemStateStringIds = new string[24];

	private string[] mToolStateStringIds = new string[20];

	private string[] mProductTypeStringIds = new string[52];

	private bool mSquareBrush;

	private int mLastGroundCoverProductIndex;

	private uint mCatalogProductionFilters = 48u;

	private bool mbTriggersCallbackConnected;

	private float mPreDesignZoom;

	private bool mbCompositorActive;

	private bool mbCompositorSaveModePuckVisibility = true;

	private bool mbCompositorSaveMiddlePuckVisibility;

	public ulong CollectionId;

	public int CollectionIndex;

	private static bool sCollectionMode;

	private static Layout sLayout = null;

	private static BuildController sController = null;

	private bool mbFilter;

	private bool mbChangeBrush;

	private bool mbForceResizeCatalogGrid;

	private CommandHandler mShowAssetNamesHandler;

	private bool mCatalogNeedsARefresh;

	private string mGridItemLayout = "BuildCatalogItem";

	private List<object> mUnfilteredProductList;

	private List<object> mProductList;

	private List<object> mPresetList;

	private UserToolUtils.BuildBuyProductType mCatalogProduct = UserToolUtils.BuildBuyProductType.Invalid;

	private UserToolUtils.BuildBuyProductType mCurrentCatalogProduct = UserToolUtils.BuildBuyProductType.Invalid;

	private uint mCatalogFilter;

	private ItemGrid mCurrCatalogGrid;

	private ExpandableCatalogGrid mCurrExpandableCatalogGrid;

	private ToolMessageID mCurrentCatalogTool;

	public static bool Active => sController != null;

	public static event VoidEventHandler EnterDesignMode;

	public static event VoidEventHandler ExitDesignMode;

	ulong ITooltippable.ShouldShowTooltip(Vector2 mousePosition, WindowBase mousedOverWindow)
	{
		if (mCurrCatalogGrid != null && mCurrCatalogGrid.Visible && mCatalogPuckWindow.Visible && mMiddlePuckWin.Visible)
		{
			ItemGridCellItem cellItem = default;
			if (mCurrCatalogGrid != null && mCurrCatalogGrid.GetItemAtPosition(mCurrCatalogGrid.ScreenToWindow(Parent.WindowToScreen(mousePosition)), ref cellItem))
			{
				return cellItem.mWin.InstanceID;
			}
		}
		return 0uL;
	}

	Tooltip ITooltippable.CreateTooltip(Vector2 mousePosition, WindowBase mousedOverWindow, ref Vector2 tooltipPosition)
	{
		ILocalizationModel localizationModel = Responder.Instance.LocalizationModel;
		if (mCurrCatalogGrid != null && mCurrCatalogGrid.Visible && mCatalogPuckWindow.Visible && mMiddlePuckWin.Visible)
		{
			ItemGridCellItem cellItem = default;
			if (mCurrCatalogGrid != null && mCurrCatalogGrid.GetItemAtPosition(mCurrCatalogGrid.ScreenToWindow(Parent.WindowToScreen(mousePosition)), ref cellItem))
			{
				Tooltip tooltip = null;
				_ = ResourceKey.kInvalidResourceKey;
				BuildBuyProduct buildBuyProduct = cellItem.mTag as BuildBuyProduct;
				if (buildBuyProduct != null)
				{
					_ = buildBuyProduct.ProductResourceKey;
					_ = buildBuyProduct.ContentCategory;
				}
				else if (cellItem.mTag is BuildBuyPreset buildBuyPreset)
				{
					_ = buildBuyPreset.KeyForThumbnail;
					_ = buildBuyPreset.ContentCategory;
					buildBuyProduct = buildBuyPreset.Product;
				}
				if (buildBuyProduct != null)
				{
					if (BuyController.sbShowDebugAssetNames && !string.IsNullOrEmpty(buildBuyProduct.ObjectInstanceName))
					{
						tooltip = new BuildItemTooltip(buildBuyProduct.ObjectInstanceName, buildBuyProduct.Price, cellItem.mWin.ShadeColor.ARGB == uint.MaxValue);
					}
					else
					{
						string text = localizationModel.FillInTokens(false, buildBuyProduct.CatalogName);
						if (mToolAssociatedWithCatalog == ToolMessageID.FloorPattern || mToolAssociatedWithCatalog == ToolMessageID.Wallpaper)
						{
							text = string.Empty;
						}
						if (buildBuyProduct.IsPagodaRoof && mbAutoRoofActive)
						{
							text = text + '\n' + localizationModel.LocalizeString("UI/Feedback/BuildBuy/Errors:NoAutoroofForPagodaRoofs");
						}
						if (buildBuyProduct.IsAColumn)
						{
							if (cellItem.mWin.ShadeColor.ARGB == uint.MaxValue)
							{
								tooltip = new BuildItemTooltip(text, buildBuyProduct.Price, bCanAfford: true);
							}
							else if (cellItem.mWin.ShadeColor.ARGB == 4288256409u)
							{
								text = text + '\n' + localizationModel.LocalizeString("UI/Caption/BuildBuy/BuildCatalog:ColumnSizeNotAvailable");
								tooltip = new BuildItemTooltip(text);
							}
							else
							{
								tooltip = new BuildItemTooltip(text, buildBuyProduct.Price, bCanAfford: false);
							}
						}
						else
						{
							tooltip = new BuildItemTooltip(text, buildBuyProduct.Price, cellItem.mWin.ShadeColor.ARGB == uint.MaxValue);
						}
					}
				}
				else if (cellItem.mTag is IFeaturedStoreItem storeItem)
				{
					tooltip = new FeaturedStoreItemTooltip(storeItem);
				}
				if (tooltip != null)
				{
					float y = mCurrCatalogGrid.WindowToScreen(new Vector2(0f, 0f)).y;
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
		}
		return null;
	}

	void ITooltippable.NotifyTooltipHidden()
	{
	}

	public static bool Load(ulong lotId)
	{
		sLotId = lotId;
		ResourceKey resKey = ResourceKey.CreateUILayoutKey("Build", 0u);
		sLayout = UIManager.LoadLayoutAndAddToWindow(resKey, UICategory.BuildBuy);
		if (sLayout != null)
		{
			sController = sLayout.GetWindowByExportID(1) as BuildController;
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
		if (sController != null)
		{
			sController.Visible = false;
			sController = null;
		}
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
			if (optionalArgs is World.EyedropperPickpEventArgs)
			{
				sController.OnEyedropperPick(null, optionalArgs);
			}
			else if (optionalArgs is World.UndoRedoStateChangeEventArgs)
			{
				sController.OnUndoRedoStateChange(null, optionalArgs);
			}
		}
	}

	public static bool IsCustomFilter()
	{
		return false;
	}

	public static void SetupToolModeStatic()
	{
		if (sController != null)
		{
			sController.SetupToolMode();
		}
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

	public BuildController(uint winHandle)
		: base(winHandle)
	{
		sController = this;
		mHudModel = HudController.Instance.Model;
		mPuckController = new PuckController();
		mSellPanelController = new BBSellPanelController();
		mCatalogPreviewController = new BBCatalogPreviewPanelController();
	}

	public override void Init()
	{
		BBCompositorManager.Load();
		CASCompositorController.Instance.EnterFullEditMode += OnEnterFullEditMode;
		CASCompositorController.Instance.ExitFullEditMode += OnExitFullEditMode;
		mHudModel.LotChanged += OnLotChanged;
		AreaChange += OnAreaChange;
		CameraController.OnCameraControllerSwitchCallback += OnCameraControllerSwitch;
		World.OnPlaceObjectIntoInventoryCallback = (World.InventoryEventHandler)Delegate.Combine(World.OnPlaceObjectIntoInventoryCallback, new World.InventoryEventHandler(OnPlaceObjectIntoInventory));
		mBuildModel = Responder.Instance.BuildModel;
		mbCompositorActive = false;
		mbCompositorSaveModePuckVisibility = true;
		mbCompositorSaveMiddlePuckVisibility = !mbUseBackButton;
		mCreateEditPaintToolsWindow = GetChildByID(528u, recursive: true) as Window;
		mCreateEditToolsWindow = GetChildByID(624u, recursive: true) as Window;
		mCreateToolsWindow = GetChildByID(632u, recursive: true) as Window;
		mTotalValueText = GetChildByID(1024u, recursive: true) as Text;
		mUnfurnishedValueText = GetChildByID(1025u, recursive: true) as Text;
		mTotalValueText.Caption = UIUtils.FormatMoney(World.GetLotWorth(sLotId));
		mUnfurnishedValueText.Caption = UIUtils.FormatMoney(World.GetUnfurnishedLotWorth(sLotId));
		mWallCreateAndPaintWindow = GetChildByID(800u, recursive: true) as Window;
		if (mWallCreateAndPaintWindow != null)
		{
			mWallPaintPanelButton = mWallCreateAndPaintWindow.GetChildByID(804u, recursive: true) as Button;
			mWallPaintRoomButton = mWallCreateAndPaintWindow.GetChildByID(806u, recursive: true) as Button;
			mWallPaintCustomContentButton = mWallCreateAndPaintWindow.GetChildByID(809u, recursive: true) as Button;
			mWallPaintTabContainer = mWallCreateAndPaintWindow.GetChildByID(802u, recursive: true) as TabContainer;
			mWallPaintCatalogGrid = mWallCreateAndPaintWindow.GetChildByID(803u, recursive: true) as ExpandableCatalogGrid;
			if (mWallPaintPanelButton != null)
			{
				mWallPaintPanelButton.Selected = mWallPaintToolState == WallToolState.Panel;
			}
			if (mWallPaintPanelButton != null)
			{
				mWallPaintPanelButton.Selected = mWallPaintToolState == WallToolState.Room;
			}
		}
		mWallCreateTypesWindow = GetChildByID(768u, recursive: true) as Window;
		if (mWallCreateTypesWindow != null)
		{
			mWallCreateWallButton = mWallCreateTypesWindow.GetChildByID(769u, recursive: true) as Button;
			mWallCreateRoomButton = mWallCreateTypesWindow.GetChildByID(770u, recursive: true) as Button;
			mWallCreateDiagonalRoomButton = mWallCreateTypesWindow.GetChildByID(772u, recursive: true) as Button;
			mWallCreateHalfWallButton = mWallCreateTypesWindow.GetChildByID(773u, recursive: true) as Button;
		}
		mHalfWallCatalogWindow = GetChildByID(172603795u, recursive: true) as Window;
		if (mHalfWallCatalogWindow != null)
		{
			mHalfWallCreateWallButton = mHalfWallCatalogWindow.GetChildByID(172605057u, recursive: true) as Button;
			mHalfWallCreateRoomButton = mHalfWallCatalogWindow.GetChildByID(172605077u, recursive: true) as Button;
			mHalfWallCreateDiagonalRoomButton = mHalfWallCatalogWindow.GetChildByID(172605092u, recursive: true) as Button;
			mHalfWallCreateHalfWallButton = mHalfWallCatalogWindow.GetChildByID(172605108u, recursive: true) as Button;
			mHalfWallCatalogGrid = mHalfWallCatalogWindow.GetChildByID(172604039u, recursive: true) as ExpandableCatalogGrid;
			mHalfWallCustomContentButton = mHalfWallCatalogWindow.GetChildByID(172604048u, recursive: true) as Button;
			mHalfWallCreateSelectPaintButton = mHalfWallCatalogWindow.GetChildByID(172659779u, recursive: true) as Button;
			mHalfWallCreateSelectWallButton = mHalfWallCatalogWindow.GetChildByID(172659753u, recursive: true) as Button;
		}
		mFenceCatalogWindow = GetChildByID(960u, recursive: true) as Window;
		mFenceCatalogGrid = mFenceCatalogWindow.GetChildByID(963u, recursive: true) as ExpandableCatalogGrid;
		mFenceCatalogCreateWallButton = mFenceCatalogWindow.GetChildByID(964u, recursive: true) as Button;
		mFenceCatalogCreateRoomButton = mFenceCatalogWindow.GetChildByID(965u, recursive: true) as Button;
		mFenceCustomContentButton = mFenceCatalogWindow.GetChildByID(972u, recursive: true) as Button;
		mFenceCreateFenceButton = mFenceCatalogWindow.GetChildByID(966u, recursive: false) as Button;
		mFenceCreateGateButton = mFenceCatalogWindow.GetChildByID(967u, recursive: false) as Button;
		mGatesCatalogWindow = GetChildByID(976u, recursive: true) as Window;
		mGatesCatalogGrid = mGatesCatalogWindow.GetChildByID(963u, recursive: false) as ExpandableCatalogGrid;
		mGatesCustomContentButton = mGatesCatalogWindow.GetChildByID(972u, recursive: false) as Button;
		mGatesCreateFenceButton = mGatesCatalogWindow.GetChildByID(966u, recursive: false) as Button;
		mGatesCreateGateButton = mGatesCatalogWindow.GetChildByID(967u, recursive: false) as Button;
		mFloorEditTypesWindow = GetChildByID(816u, recursive: true) as Window;
		mFloorPaintTypesWindow = GetChildByID(832u, recursive: true) as Window;
		mFloorPaintTabContainer = mFloorPaintTypesWindow.GetChildByID(834u, recursive: true) as TabContainer;
		mFloorPaintCatalogGrid = mFloorPaintTypesWindow.GetChildByID(835u, recursive: true) as ExpandableCatalogGrid;
		mFloorPaintTileButton = GetChildByID(836u, recursive: true) as Button;
		mFloorPaintFillButton = GetChildByID(837u, recursive: true) as Button;
		mFloorPaintCustomContentButton = GetChildByID(840u, recursive: true) as Button;
		UpdateFloorPaintCatalog();
		mGenericCatalogWindow = GetChildByID(848u, recursive: true) as Window;
		mGenericCatalogGrid = mGenericCatalogWindow.GetChildByID(851u, recursive: true) as ExpandableCatalogGrid;
		mGenericCustomContentButton = GetChildByID(854u, recursive: true) as Button;
		mGenericCatalogTabContainer = GetChildByID(850u, recursive: true) as TabContainer;
		mTerrainPaintToolsWindow = GetChildByID(592u, recursive: true) as Window;
		mTerrainSculptToolsWindow = GetChildByID(608u, recursive: true) as Window;
		mTerrainBrushesWindow = GetChildByID(880u, recursive: true) as Window;
		mTerrainPaintTypesWindow = GetChildByID(896u, recursive: true) as Window;
		mTerrainPaintCatalogGrid = mTerrainPaintTypesWindow.GetChildByID(899u, recursive: true) as ExpandableCatalogGrid;
		mTerrainPaintBrushHolder = mTerrainPaintTypesWindow.GetChildByID(900u, recursive: true) as Window;
		mTerrainPaintEraseWindow = mTerrainPaintTypesWindow.GetChildByID(902u, recursive: true) as Window;
		mTerrainPaintCustomContentButton = GetChildByID(901u, recursive: true) as Button;
		mTerrainPaintTabContainer = GetChildByID(903u, recursive: true) as TabContainer;
		mConstructionCatalogWindow = GetChildByID(912u, recursive: true) as Window;
		mConstructionCatalogGrid = GetChildByID(915u, recursive: true) as ExpandableCatalogGrid;
		mConstructionCatalogGridInitialTopLeft = mConstructionCatalogGrid.Area.TopLeft;
		mConstructionCustomContentButton = GetChildByID(919u, recursive: true) as Button;
		mConstructionCatalogTabContainer = GetChildByID(914u, recursive: true) as TabContainer;
		mConstructionCatalogColumnSizePanel = GetChildByID(14752u, recursive: true) as Window;
		mColumnSizeSlider = GetChildByID(14753u, recursive: true) as Slider;
		if (mColumnSizeSlider != null)
		{
			mColumnSizeSlider.Value = 1;
			mColumnSizeSlider.SliderValueChange += OnColumnSizeSliderChanged;
		}
		mColumnSizeText = GetChildByID(14754u, recursive: true) as Text;
		SetColumnSizeText(1);
		mGardeningCatalogWindow = GetChildByID(928u, recursive: true) as Window;
		mGardeningCatalogGrid = GetChildByID(931u, recursive: true) as ExpandableCatalogGrid;
		mGardeningCustomContentButton = GetChildByID(934u, recursive: true) as Button;
		mGardeningCatalogTabContainer = GetChildByID(930u, recursive: true) as TabContainer;
		mPoolsCatalogWindow = GetChildByID(116274408u, recursive: true) as Window;
		mPoolsCatalogToolButton = GetChildByID(116274336u, recursive: true) as Button;
		if (mPoolsCatalogToolButton != null)
		{
			mPoolsCatalogToolButton.Click += OnPoolCatalogToolButtonClick;
		}
		mFountainCatalogToolButton = GetChildByID(116274384u, recursive: true) as Button;
		if (mFountainCatalogToolButton != null)
		{
			mFountainCatalogToolButton.Click += OnPoolCatalogToolButtonClick;
		}
		mPoolSelectObjectsButton = mPoolsCatalogWindow.GetChildByID(116274338u, recursive: false) as Button;
		mFountainSelectObjects = mPoolsCatalogWindow.GetChildByID(116274386u, recursive: false) as Button;
		mPoolCatalogIconButton = mPoolsCatalogWindow.GetChildByID(116274351u, recursive: false) as Button;
		mFountainCatalogIconButton = mPoolsCatalogWindow.GetChildByID(116274399u, recursive: false) as Button;
		mPoolsCurvedAdjustableButton = GetChildByID(174577648u, recursive: true) as Button;
		if (mPoolsCurvedAdjustableButton != null)
		{
			mPoolsCurvedAdjustableButton.Click += OnCurvedPoolAdjustableCatalogToolButtonClick;
		}
		mCurvedAdjustableFountainButton = mPoolsCatalogWindow.GetChildByID(116274390u, recursive: true) as Button;
		if (mCurvedAdjustableFountainButton != null)
		{
			mCurvedAdjustableFountainButton.Click += OnCurvedPoolAdjustableCatalogToolButtonClick;
		}
		mPoolsCurvedAdjustableWindow = GetChildByID(174578464u, recursive: true) as Window;
		mPoolsCurvedAdjustableConvexButton = GetChildByID(174578336u, recursive: true) as Button;
		if (mPoolsCurvedAdjustableConvexButton != null)
		{
			mPoolsCurvedAdjustableConvexButton.Click += OnCurvedPoolAdjustableTypeButtonClick;
		}
		mPoolsCurvedAdjustableConcaveButton = GetChildByID(174593680u, recursive: true) as Button;
		if (mPoolsCurvedAdjustableConcaveButton != null)
		{
			mPoolsCurvedAdjustableConcaveButton.Click += OnCurvedPoolAdjustableTypeButtonClick;
		}
		mPoolsCurvedAdjustableWidthSlider = GetChildByID(174578368u, recursive: true) as Slider;
		if (mPoolsCurvedAdjustableWidthSlider != null)
		{
			mPoolsCurvedAdjustableWidthSlider.Tag = 0;
			mPoolsCurvedAdjustableWidthSlider.SliderValueChange += OnCurvedPoolAdjustableSliderChange;
		}
		mPoolsCurvedAdjustableHeightSlider = GetChildByID(174578384u, recursive: true) as Slider;
		if (mPoolsCurvedAdjustableHeightSlider != null)
		{
			mPoolsCurvedAdjustableHeightSlider.Tag = 1;
			mPoolsCurvedAdjustableHeightSlider.SliderValueChange += OnCurvedPoolAdjustableSliderChange;
		}
		mPoolsCurvedAdjustableWidthText = GetChildByID(174655280u, recursive: true) as Text;
		mPoolsCurvedAdjustableHeightText = GetChildByID(174655360u, recursive: true) as Text;
		mPoolsMiddleWindow = GetChildByID(116274343u, recursive: true) as Window;
		mPoolsLeftMiddleWindow = GetChildByID(116274345u, recursive: true) as Window;
		mPoolsLeftMiddleContracted = GetChildByID(116274361u, recursive: true) as Window;
		mPoolsRightMiddle = GetChildByID(116274366u, recursive: true) as Window;
		mPoolsRightMiddleExpanded = GetChildByID(116274367u, recursive: true) as Window;
		mPoolObjectsCatalogWindow = GetChildByID(116274664u, recursive: true) as Window;
		mPoolObjectsCatalogGrid = mPoolObjectsCatalogWindow.GetChildByID(116274632u, recursive: true) as ExpandableCatalogGrid;
		mPoolObjectsCustomContentButton = mPoolObjectsCatalogWindow.GetChildByID(116274648u, recursive: true) as Button;
		mPoolObjectsSelectPoolButton = mPoolObjectsCatalogWindow.GetChildByID(116274337u, recursive: true) as Button;
		mFountainObjectsSelectFountainButton = mPoolObjectsCatalogWindow.GetChildByID(116274415u, recursive: true) as Button;
		mPoolObjectsCatalogPoolObjectsButton = mPoolObjectsCatalogWindow.GetChildByID(116274347u, recursive: true) as Button;
		mFountainObjectsCatalogIconButton = mPoolObjectsCatalogWindow.GetChildByID(116274414u, recursive: true) as Button;
		mRoofCatalogWindow = GetChildByID(944u, recursive: true) as Window;
		mRoofCatalogSkewerWindow = GetChildByID(952u, recursive: true) as Window;
		mRoofCatalogTabContainer = GetChildByID(946u, recursive: true) as TabContainer;
		mRoofCatalogGrid = GetChildByID(947u, recursive: true) as ExpandableCatalogGrid;
		mRoofCustomContentButton = GetChildByID(952u, recursive: true) as Button;
		mRoofPitchSlider = GetChildByID(953u, recursive: true) as Slider;
		mRoofPagodaCurveSlider = GetChildByID(954u, recursive: true) as Slider;
		mFoundationCatalogWindow = GetChildByID(697088u, recursive: true) as Window;
		mFoundationCatalogSquareButton = GetChildByID(697093u, recursive: true) as Button;
		mFoundationCatalogDiagonalButton = GetChildByID(697094u, recursive: true) as Button;
		mFoundationCatalogGrid = GetChildByID(697090u, recursive: true) as ExpandableCatalogGrid;
		mFoundationCustomContentButton = GetChildByID(697095u, recursive: true) as Button;
		mStairsCatalogWindow = GetChildByID(992u, recursive: true) as Window;
		mRailingsCatalogWindow = GetChildByID(993u, recursive: true) as Window;
		mStairsCatalogGrid = GetChildByID(994u, recursive: true) as ExpandableCatalogGrid;
		mRailingsCatalogGrid = GetChildByID(995u, recursive: true) as ExpandableCatalogGrid;
		mStairsCatalogStairsButton = GetChildByID(996u, recursive: true) as Button;
		mRailingsCatalogStairsButton = GetChildByID(997u, recursive: true) as Button;
		mStairsCatalogRailingsButton = GetChildByID(998u, recursive: true) as Button;
		mRailingsCatalogRailingsButton = GetChildByID(999u, recursive: true) as Button;
		mAutoRailingsOnRadioButton = GetChildByID(1001u, recursive: true) as Button;
		mAutoRailingsOffRadioButton = GetChildByID(1002u, recursive: true) as Button;
		mStairWidthSlider = GetChildByID(1000u, recursive: true) as Slider;
		mStairsCustomContentButton = GetChildByID(1007u, recursive: true) as Button;
		mRailingsCustomContentButton = GetChildByID(1008u, recursive: true) as Button;
		mStairWidthNumeric = GetChildByID(1009u, recursive: true) as Text;
		mStairWidthText = GetChildByID(1011u, recursive: true) as Text;
		mAutoRailingText = GetChildByID(1012u, recursive: true) as Text;
		mAutoRailingOnText = GetChildByID(1013u, recursive: true) as Text;
		mAutoRailingOffText = GetChildByID(1014u, recursive: true) as Text;
		mStairsCatalogElevatorsButton = GetChildByID(169142352u, recursive: true) as Button;
		mRailingsCatalogElevatorsButton = GetChildByID(169151136u, recursive: true) as Button;
		UpdateElevatorButtonVisibility();
		mElevatorsCatalogWindow = GetChildByID(169146480u, recursive: true) as Window;
		mElevatorsCatalogGrid = GetChildByID(169145904u, recursive: true) as ExpandableCatalogGrid;
		mElevatorsCatalogStairsButton = GetChildByID(169151664u, recursive: true) as Button;
		mElevatorsCatalogRailingsButton = GetChildByID(169151712u, recursive: true) as Button;
		mElevatorsCatalogElevatorsButton = GetChildByID(169155216u, recursive: true) as Button;
		mElevatorsCustomContentButton = GetChildByID(169154880u, recursive: true) as Button;
		mBasementCatalogWindow = GetChildByID(1280u, recursive: true) as Window;
		mBasementCatalogSquareButton = GetChildByID(1281u, recursive: true) as Button;
		mBasementCatalogDiagonalButton = GetChildByID(1282u, recursive: true) as Button;
		mCatalogPuckWindow = GetChildByID(736u, recursive: true) as Window;
		mToolsPuckWin = GetChildByID(736u, recursive: true) as Window;
		mMiddlePuckWin = GetChildByID(115831032u, recursive: true) as Window;
		mModePuckWin = GetChildByID(115832448u, recursive: true) as Window;
		mMiddlePuckBackButton = GetChildByID(115904816u, recursive: true) as Button;
		if (mMiddlePuckBackButton != null)
		{
			mMiddlePuckBackButton.Click += OnCatalogBackButtonClick;
		}
		mToolsPuckCAStyleBackgroundWin = GetChildByID(1184u, recursive: true) as Window;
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
		mDeleteItemFromCollectionButton.Click += OnDeleteSelectedItemClick;
		mOrganizeCollectionItemsButton = GetChildByID(1064u, recursive: true) as Button;
		mOrganizeCollectionItemsButton.Click += OnOrganizeCollectionItemsClick;
		UserToolUtils.OnCollectionChanged += UserToolUtils_OnCollectionChanged;
		mButtonFilterCollection = GetChildByID(1062u, recursive: true) as Button;
		mButtonFilterCollection.Click += OnFilterClick;
		bool flag = mBuildModel.IsCommunityLot(sLotId);
		if (flag)
		{
			mRoomCategoryFlagsToExclude = 1024u;
		}
		else
		{
			mRoomCategoryFlagsToExclude = 512u;
		}
		mItemToolStates[0] = ToolState.WallTool;
		mItemToolStates[1] = ToolState.Create;
		mItemToolStates[2] = ToolState.Create;
		mItemToolStates[3] = ToolState.Create;
		mItemToolStates[4] = ToolState.Create;
		mItemToolStates[5] = ToolState.Create;
		mItemToolStates[6] = ToolState.Create;
		mItemToolStates[7] = ToolState.PoolTool;
		mItemToolStates[8] = ToolState.Create;
		mItemToolStates[9] = ToolState.Create;
		mItemToolStates[10] = ToolState.Raise;
		mItemToolStates[11] = ToolState.Paint;
		mItemToolStates[12] = ToolState.Create;
		mItemToolStates[13] = ToolState.Create;
		mItemToolStates[14] = ToolState.Paint;
		mItemToolStates[15] = ToolState.Create;
		mItemToolStates[16] = ToolState.Create;
		mItemToolStates[17] = ToolState.Create;
		mItemToolStates[18] = ToolState.Create;
		mItemToolStates[21] = ToolState.Object;
		mItemToolStates[23] = ToolState.Create;
		string text = "Ui/Caption/Build/ItemState:";
		mItemStateStringIds[0] = text + "Wall";
		mItemStateStringIds[1] = text + "Floor";
		mItemStateStringIds[2] = text + "Foundation";
		mItemStateStringIds[3] = text + "Stairs";
		mItemStateStringIds[4] = text + "Railing";
		mItemStateStringIds[5] = text + "Fence";
		mItemStateStringIds[6] = text + "Deck";
		mItemStateStringIds[7] = text + "Pool";
		mItemStateStringIds[9] = text + "Roof";
		mItemStateStringIds[10] = text + "Land";
		mItemStateStringIds[11] = text + "GroundCover";
		mItemStateStringIds[12] = text + "Construction";
		mItemStateStringIds[13] = text + "Gardening";
		mItemStateStringIds[15] = text + "RabbitHole";
		mItemStateStringIds[16] = text + "Basement";
		mItemStateStringIds[17] = text + "Elevators";
		mItemStateStringIds[18] = text + "HalfWall";
		mItemStateStringIds[21] = text + "SpiralStairscase";
		text = "Ui/Caption/Build/ToolState:";
		mToolStateStringIds[0] = text + "Create";
		mToolStateStringIds[1] = text + "Edit";
		mToolStateStringIds[2] = text + "Paint";
		mToolStateStringIds[3] = text + "Erase";
		mToolStateStringIds[4] = text + "Raise";
		mToolStateStringIds[5] = text + "Lower";
		mToolStateStringIds[7] = text + "Water";
		mToolStateStringIds[6] = text + "Level";
		mToolStateStringIds[8] = text + "Soften";
		mToolStateStringIds[9] = text + "Flatten";
		mToolStateStringIds[10] = text + "Sledgehammer";
		mToolStateStringIds[11] = text + "Hand";
		mToolStateStringIds[14] = text + "Design";
		text = "Ui/Caption/Build/ProductType:";
		mProductTypeStringIds[0] = text + "Wall";
		mProductTypeStringIds[1] = text + "WallPattern";
		mProductTypeStringIds[2] = text + "FloorPattern";
		mProductTypeStringIds[3] = text + "Deck";
		mProductTypeStringIds[4] = text + "Object";
		mProductTypeStringIds[6] = text + "Roof";
		mProductTypeStringIds[7] = text + "RoofPattern";
		mProductTypeStringIds[8] = text + "Fence";
		mProductTypeStringIds[15] = text + "SculptBrush";
		mProductTypeStringIds[16] = text + "ModularStairs";
		mProductTypeStringIds[17] = text + "ModularRailings";
		mProductTypeStringIds[18] = text + "PaintBrush";
		mProductTypeStringIds[19] = text + "Fireplace";
		mProductTypeStringIds[20] = text + "Column";
		mProductTypeStringIds[26] = text + "HalfWall";
		mRoofPitchSlider.Value = (int)World.GetRoofSlopeAngle();
		mRoofPitchSlider.FocusAcquired += OnRoofPitchSliderFocusAcquired;
		mRoofPagodaCurveSlider.Value = (int)World.GetPagodaRoofCurveChoice();
		UpdatePagodaSlider();
		mWallPaintSelectPaintButton = GetChildByID(12829u, recursive: true) as Button;
		mWallCreateSelectWallButton = GetChildByID(12826u, recursive: true) as Button;
		mWallCreateSelectPaintButton = GetChildByID(12827u, recursive: true) as Button;
		if (mWallCreateSelectPaintButton != null)
		{
			mWallCreateSelectPaintButton.Click += OnWallTypeSelectClick;
		}
		mWallPaintSelectWallButton = GetChildByID(12828u, recursive: true) as Button;
		if (mWallPaintSelectWallButton != null)
		{
			mWallPaintSelectWallButton.Click += OnWallTypeSelectClick;
		}
		button = GetChildByID(529u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnStructureCreateClick;
		}
		button = GetChildByID(530u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnStructureEditClick;
		}
		button = GetChildByID(531u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnStructurePaintClick;
		}
		button = GetChildByID(625u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnFloorCreateClick;
		}
		button = GetChildByID(626u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnFloorEditClick;
		}
		button = GetChildByID(593u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnTerrainPaintClick;
		}
		button = GetChildByID(594u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnTerrainEraseClick;
		}
		mTerrainRaiseButton = GetChildByID(609u, recursive: true) as Button;
		if (mTerrainRaiseButton != null)
		{
			mTerrainRaiseButton.Click += OnTerrainRaiseClick;
		}
		mTerrainLowerButton = GetChildByID(610u, recursive: true) as Button;
		if (mTerrainLowerButton != null)
		{
			mTerrainLowerButton.Click += OnTerrainLowerClick;
		}
		mTerrainLevelButton = GetChildByID(611u, recursive: true) as Button;
		if (mTerrainLevelButton != null)
		{
			mTerrainLevelButton.Click += OnTerrainLevelClick;
		}
		mTerrainWaterButton = GetChildByID(612u, recursive: true) as Button;
		if (mTerrainWaterButton != null)
		{
			mTerrainWaterButton.Click += OnTerrainWaterClick;
		}
		mTerrainSoftenTerrainButton = GetChildByID(637u, recursive: true) as Button;
		if (mTerrainSoftenTerrainButton != null)
		{
			mTerrainSoftenTerrainButton.Click += OnTerrainSoftenTerrainClick;
		}
		mTerrainFlattenLotButton = GetChildByID(638u, recursive: true) as Button;
		if (mTerrainFlattenLotButton != null)
		{
			mTerrainFlattenLotButton.Click += OnTerrainFlattenLotClick;
		}
		button = GetChildByID(4096u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4097u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4098u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4099u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4100u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4101u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4102u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
			if (mBuildModel.FromGameEntry && flag)
			{
				button.Visible = true;
			}
			else if (!flag)
			{
				button.Visible = false;
			}
		}
		button = GetChildByID(4103u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4104u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
			if (GameUtils.IsInstalled(ProductVersion.EP3))
			{
				button.TooltipText = Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/Build/IndoorStructures:StairsAndElevators");
			}
		}
		button = GetChildByID(4105u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4106u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4107u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4108u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4109u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4110u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4111u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4112u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4113u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4114u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		mToolSelectionPuckPoolsButton = GetChildByID(4115u, recursive: true) as Button;
		if (mToolSelectionPuckPoolsButton != null)
		{
			mToolSelectionPuckPoolsButton.Click += OnToolSelectionPuckButtonClick;
		}
		mToolSelectionPuckFountainsButton = GetChildByID(4120u, recursive: true) as Button;
		if (mToolSelectionPuckFountainsButton != null)
		{
			mToolSelectionPuckFountainsButton.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4116u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4117u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4118u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		button = GetChildByID(4119u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnToolSelectionPuckButtonClick;
		}
		mWallPaintTabContainer.TabSelect += OnWallCreateTabSelect;
		mWallCreateWallButton.Click += OnWallCreateWallClick;
		mWallCreateRoomButton.Click += OnWallCreateRoomClick;
		mWallCreateDiagonalRoomButton.Click += OnWallCreateDiagonalRoomClick;
		mWallCreateHalfWallButton.Click += OnWallCreateHalfWallClick;
		mWallPaintPanelButton.Click += OnWallPaintPanelClick;
		mWallPaintRoomButton.Click += OnWallPaintRoomClick;
		mWallPaintCustomContentButton.Click += OnFilterClick;
		if (mHalfWallCatalogWindow != null)
		{
			mHalfWallCreateWallButton.Click += OnWallCreateWallClick;
			mHalfWallCreateRoomButton.Click += OnWallCreateRoomClick;
			mHalfWallCreateDiagonalRoomButton.Click += OnWallCreateDiagonalRoomClick;
			mHalfWallCreateSelectPaintButton.Click += OnWallTypeSelectClick;
			mHalfWallCreateSelectWallButton.Click += OnWallTypeSelectClick;
			mHalfWallCustomContentButton.Click += OnFilterClick;
			mHalfWallCatalogGrid.Grid.ItemClicked += OnCatalogGridSelect;
		}
		mFloorPaintTabContainer.TabSelect += OnFloorCreateTabSelect;
		mFloorPaintTileButton.Click += OnFloorPaintTileClick;
		mFloorPaintFillButton.Click += OnFloorPaintFillClick;
		mFloorPaintCustomContentButton.Click += OnFilterClick;
		mFenceCreateFenceButton.Click += OnFenceCreateSelectClick;
		mFenceCreateGateButton.Click += OnFenceCreateSelectClick;
		mFenceCatalogCreateWallButton.Click += OnFenceCreateWallClick;
		mFenceCatalogCreateRoomButton.Click += OnFenceCreateRoomClick;
		mFenceCustomContentButton.Click += OnFilterClick;
		mGatesCreateFenceButton.Click += OnFenceCreateSelectClick;
		mGatesCreateGateButton.Click += OnFenceCreateSelectClick;
		mGatesCustomContentButton.Click += OnFilterClick;
		mGenericCustomContentButton.Click += OnFilterClick;
		mRoofCatalogTabContainer.TabSelect += OnRoofCatalogTabSelect;
		mRoofCustomContentButton.Click += OnFilterClick;
		mRoofPitchSlider.SliderValueChange += OnRoofPitchSliderChanged;
		mRoofPagodaCurveSlider.SliderValueChange += OnRoofPagodaCurveChanged;
		mFoundationCatalogSquareButton.Click += OnFoundationCatalogButtonClick;
		mFoundationCatalogDiagonalButton.Click += OnFoundationCatalogButtonClick;
		mFoundationCustomContentButton.Click += OnFilterClick;
		mPoolObjectsCustomContentButton.Click += OnFilterClick;
		mPoolSelectObjectsButton.Click += OnPoolSelectButtonClick;
		mFountainSelectObjects.Click += OnPoolSelectButtonClick;
		mPoolObjectsSelectPoolButton.Click += OnPoolSelectButtonClick;
		mFountainObjectsSelectFountainButton.Click += OnPoolSelectButtonClick;
		button = GetChildByID(565u, recursive: true) as Button;
		if (button != null)
		{
			button.Click += OnIndoorRailingsClick;
		}
		for (uint num = 0u; num < 2; num++)
		{
			Slider slider = GetChildByID(50032 + num, recursive: true) as Slider;
			if (slider != null)
			{
				slider.SliderValueChange += OnBrushSliderChanged;
			}
		}
		for (uint num2 = 0u; num2 < 12; num2++)
		{
			button = GetChildByID(41840 + num2, recursive: true) as Button;
			Button button2 = GetChildByID(45936 + num2, recursive: true) as Button;
			if (button != null && button2 != null)
			{
				button2.Tag = button;
				switch ((TerrainBrushType)(num2 % 6))
				{
				case TerrainBrushType.SmallCircle:
					button.Click += OnTerrainSmallCircleClick;
					button2.Click += OnTerrainSmallCircleClick;
					break;
				case TerrainBrushType.MediumCircle:
					button.Click += OnTerrainMediumCircleClick;
					button2.Click += OnTerrainMediumCircleClick;
					break;
				case TerrainBrushType.LargeCircle:
					button.Click += OnTerrainLargeCircleClick;
					button2.Click += OnTerrainLargeCircleClick;
					break;
				case TerrainBrushType.SmallSquare:
					button.Click += OnTerrainSmallSquareClick;
					button2.Click += OnTerrainSmallSquareClick;
					break;
				case TerrainBrushType.MediumSquare:
					button.Click += OnTerrainMediumSquareClick;
					button2.Click += OnTerrainMediumSquareClick;
					break;
				case TerrainBrushType.LargeSquare:
					button.Click += OnTerrainLargeSquareClick;
					button2.Click += OnTerrainLargeSquareClick;
					break;
				}
			}
		}
		mTerrainPaintCustomContentButton.Click += OnFilterClick;
		if (mTerrainPaintTabContainer != null)
		{
			mTerrainPaintTabContainer.TabSelect += OnTerrainPaintTabSelect;
		}
		if (mConstructionCatalogTabContainer != null)
		{
			mConstructionCatalogTabContainer.TabSelect += OnConstructionTabSelect;
		}
		mConstructionCustomContentButton.Click += OnFilterClick;
		if (mGardeningCatalogTabContainer != null)
		{
			mGardeningCatalogTabContainer.TabSelect += OnGardeningTabSelect;
		}
		mGardeningCustomContentButton.Click += OnFilterClick;
		if (mGenericCatalogTabContainer != null)
		{
			mGenericCatalogTabContainer.TabSelect += OnGenericTabSelect;
		}
		mWallPaintCatalogGrid.Grid.ItemClicked += OnCatalogGridSelect;
		mFloorPaintCatalogGrid.Grid.ItemClicked += OnCatalogGridSelect;
		mGenericCatalogGrid.Grid.ItemClicked += OnCatalogGridSelect;
		mFenceCatalogGrid.Grid.ItemClicked += OnCatalogGridSelect;
		mGatesCatalogGrid.Grid.ItemClicked += OnCatalogGridSelect;
		mTerrainPaintCatalogGrid.Grid.ItemClicked += OnCatalogGridSelect;
		mPoolObjectsCatalogGrid.Grid.ItemClicked += OnCatalogGridSelect;
		mRoofCatalogGrid.Grid.ItemClicked += OnCatalogGridSelect;
		mConstructionCatalogGrid.Grid.ItemClicked += OnCatalogGridSelect;
		mGardeningCatalogGrid.Grid.ItemClicked += OnCatalogGridSelect;
		mFoundationCatalogGrid.Grid.ItemClicked += OnCatalogGridSelect;
		mStairsCatalogGrid.Grid.ItemClicked += OnCatalogGridSelect;
		if (mStairsCatalogWindow != null)
		{
			mStairsTabContainer = mStairsCatalogWindow.GetChildByID(1010u, recursive: true) as TabContainer;
		}
		if (mStairsTabContainer != null)
		{
			mStairsTabContainer.TabSelect += OnStairsTabSelect;
		}
		mRailingsCatalogGrid.Grid.ItemClicked += OnCatalogGridSelect;
		mStairWidthSlider.SliderValueChange += OnStairWidthSliderChanged;
		if (mStairWidthNumeric != null)
		{
			mStairWidthNumeric.Caption = mStairWidthSlider.Value.ToString();
		}
		if (mStairsCatalogStairsButton != null)
		{
			mStairsCatalogStairsButton.Click += OnCatalogStairsClick;
		}
		if (mRailingsCatalogStairsButton != null)
		{
			mRailingsCatalogStairsButton.Click += OnCatalogStairsClick;
		}
		if (mStairsCatalogRailingsButton != null)
		{
			mStairsCatalogRailingsButton.Click += OnCatalogRailingsClick;
		}
		if (mRailingsCatalogRailingsButton != null)
		{
			mRailingsCatalogRailingsButton.Click += OnCatalogRailingsClick;
		}
		if (mAutoRailingsOnRadioButton != null)
		{
			mAutoRailingsOnRadioButton.Click += OnAutoRailingsClick;
		}
		if (mAutoRailingsOffRadioButton != null)
		{
			mAutoRailingsOffRadioButton.Click += OnAutoRailingsClick;
		}
		mAutoRailingsOnRadioButton.Selected = true;
		if (mStairsCustomContentButton != null)
		{
			mStairsCustomContentButton.Click += OnFilterClick;
		}
		if (mRailingsCustomContentButton != null)
		{
			mRailingsCustomContentButton.Click += OnFilterClick;
		}
		mBasementCatalogSquareButton.Click += OnBasementCatalogButtonClick;
		mBasementCatalogDiagonalButton.Click += OnBasementCatalogButtonClick;
		if (mStairsCatalogElevatorsButton != null)
		{
			mStairsCatalogElevatorsButton.Click += OnCatalogElevatorsClick;
		}
		if (mRailingsCatalogElevatorsButton != null)
		{
			mRailingsCatalogElevatorsButton.Click += OnCatalogElevatorsClick;
		}
		mElevatorsCatalogGrid.Grid.ItemClicked += OnCatalogGridSelect;
		if (mElevatorsCatalogStairsButton != null)
		{
			mElevatorsCatalogStairsButton.Click += OnCatalogStairsClick;
		}
		if (mElevatorsCatalogRailingsButton != null)
		{
			mElevatorsCatalogRailingsButton.Click += OnCatalogRailingsClick;
		}
		if (mElevatorsCatalogElevatorsButton != null)
		{
			mElevatorsCatalogElevatorsButton.Click += OnCatalogElevatorsClick;
		}
		if (mElevatorsCustomContentButton != null)
		{
			mElevatorsCustomContentButton.Click += OnFilterClick;
		}
		if (mCatalogPuckWindow != null)
		{
			mCatalogPuckNormalBackgroundWin = mCatalogPuckWindow.GetChildByID(116709400u, recursive: true) as Window;
			mCatalogPuckUndoRedoBackgroundWin = mCatalogPuckWindow.GetChildByID(116709416u, recursive: true) as Window;
			mCatalogPuckUndoButton = mCatalogPuckWindow.GetChildByID(738u, recursive: true) as Button;
			if (mCatalogPuckUndoButton != null)
			{
				mCatalogPuckUndoButton.Click += OnUndoClick;
			}
			mCatalogPuckRedoButton = mCatalogPuckWindow.GetChildByID(739u, recursive: true) as Button;
			if (mCatalogPuckRedoButton != null)
			{
				mCatalogPuckRedoButton.Click += OnRedoClick;
			}
			mCatalogHandToolButton = mCatalogPuckWindow.GetChildByID(740u, recursive: true) as Button;
			if (mCatalogHandToolButton != null)
			{
				mCatalogHandToolButton.Click += OnHandClick;
			}
			mCatalogPuckSellButton = mCatalogPuckWindow.GetChildByID(741u, recursive: true) as Button;
			if (mCatalogPuckSellButton != null)
			{
				mCatalogPuckSellButton.Click += OnSellClick;
			}
			mCatalogDesignToolButton = mCatalogPuckWindow.GetChildByID(742u, recursive: true) as Button;
			if (mCatalogDesignToolButton != null)
			{
				mCatalogDesignToolButton.Click += OnDesignClick;
			}
			mCatalogEyeDropperToolButton = mCatalogPuckWindow.GetChildByID(743u, recursive: true) as Button;
			if (mCatalogEyeDropperToolButton != null)
			{
				mCatalogEyeDropperToolButton.Click += OnEyeDropperClick;
			}
			mCatalogDayNightButton = mCatalogPuckWindow.GetChildByID(744u, recursive: true) as Button;
			if (mCatalogDayNightButton != null)
			{
				mCatalogDayNightButton.Click += OnDayNightToggleClick;
				mCatalogDayNightButton.Selected = mHudModel.BuildBuyDayNightMode == BuildBuyDayNightMode.Flipped;
			}
			mCatalogIndoorGridButton = mCatalogPuckWindow.GetChildByID(745u, recursive: true) as Button;
			if (mCatalogIndoorGridButton != null)
			{
				mCatalogIndoorGridButton.Click += OnIndoorGridToggleClick;
				mCatalogIndoorGridButton.Selected = mHudModel.FloorGridMode != FloorGridMode.Normal;
			}
			button = mCatalogPuckWindow.GetChildByID(753u, recursive: true) as Button;
			if (button != null)
			{
				if (Responder.Instance.BuildModel.InteriorDesignerModel != null)
				{
					button.Enabled = false;
				}
				button.Click += OnBlueprintToggleClick;
			}
			mCatalogCollectionButton = mCatalogPuckWindow.GetChildByID(746u, recursive: true) as Button;
			if (mCatalogCollectionButton != null)
			{
				mCatalogCollectionButton.Click += OnCollectionClick;
				mCatalogCollectionButton.Selected = sCollectionMode;
			}
			mExitCatalogCollectionButton = mCatalogPuckWindow.GetChildByID(751u, recursive: true) as Button;
			if (mExitCatalogCollectionButton != null)
			{
				mExitCatalogCollectionButton.Click += OnCatalogBackButtonClick;
				mExitCatalogCollectionButton.Selected = !sCollectionMode;
			}
			mCollectionsTabHolder = mCatalogPuckWindow.GetChildByID(752u, recursive: true);
		}
		World.OnEyedropperPickCallback = (EventHandler)Delegate.Combine(World.OnEyedropperPickCallback, new EventHandler(OnEyedropperPick));
		World.OnHandToolPickupCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolPickupCallback, new World.HandToolEventHandler(OnHandToolPickup));
		World.OnHandToolEditCallback = (World.HandToolEventHandler)Delegate.Combine(World.OnHandToolEditCallback, new World.HandToolEventHandler(OnHandToolEdit));
		World.OnUndoRedoStateChangeCallback = (EventHandler)Delegate.Combine(World.OnUndoRedoStateChangeCallback, new EventHandler(OnUndoRedoStateChange));
		World.OnLotEditZonesChangedCallback = (World.OnLotEditZonesChangedEventHandler)Delegate.Combine(World.OnLotEditZonesChangedCallback, new World.OnLotEditZonesChangedEventHandler(OnLotEditZonesChanged));
		World.StoreFeaturedItemPurchaseResultCallback = (EventHandler)Delegate.Combine(World.StoreFeaturedItemPurchaseResultCallback, new EventHandler(OnStoreFeaturedItemPurchaseResult));
		mBuildModel.FundsChanged += OnFundsChanged;
		mBuildModel.StoreTNSItemSelected += OnStoreTNSItemSelected;
		UserToolUtils.BuildBuyGenericEvent += OnBuildBuyGenericEvent;
		UserToolUtils.UserToolGeneric(502u, new ResourceKey(0uL, 0u, 0u));
		if (mBuildModel != null)
		{
			mBuildModel.EnterBuildMode(sLotId);
		}
		Visible = true;
		mbInSimlessBuildMode = Responder.Instance.HudModel.GetCurrentSimInfo() == null;
		mbNoCharge = mBuildModel.NoCharge() || mbInSimlessBuildMode;
		SceneMgrWindow sceneWindow = UIManager.GetSceneWindow();
		if (sceneWindow != null)
		{
			sceneWindow.TriggerDown += OnTriggerDown;
			sceneWindow.FocusLost += OnSceneWindowFocusChange;
			sceneWindow.MouseUp += OnMouseUp;
			mbTriggersCallbackConnected = true;
		}
		mAutoRoofProduct = mBuildModel.GetAutoRoofProduct();
		mbAutoRoofEnabled = mBuildModel.IsAutoRoofEnabled();
		mbAutoRoofActive = mBuildModel.IsAutoRoofActive();
		mbRoofChangesAllowed = mBuildModel.AreRoofChangesAllowed();
		mAutoRoofOnButton = GetChildByID(948u, recursive: true) as Button;
		mAutoRoofOffButton = GetChildByID(949u, recursive: true) as Button;
		mAutoRoofOffButton.Enabled = !mAutoRoofProduct.IsPagodaRoof && mbAutoRoofEnabled && mbRoofChangesAllowed;
		mAutoRoofOnButton.Enabled = mAutoRoofOffButton.Enabled;
		UpdateAutoRoofButtons();
		mRoofPitchButton = GetChildByID(951u, recursive: true) as Button;
		mRemoveAllRoofsButton = GetChildByID(950u, recursive: true) as Button;
		mRoofCatalogGrid.Grid.PickingDisabled = !mbRoofChangesAllowed;
		mRoofCatalogTabContainer.Enabled = mbRoofChangesAllowed;
		mRemoveAllRoofsButton.Enabled = mbRoofChangesAllowed;
		mRoofPitchButton.Enabled = mbRoofChangesAllowed;
		mRoofPitchSlider.Enabled = mbRoofChangesAllowed;
		mRemoveAllRoofsButton.Click += OnRoofRemoveRoofsClick;
		mAutoRoofOnButton.Click += OnRoofAutoroofClick;
		mAutoRoofOffButton.Click += OnRoofAutoroofClick;
		mAutoRoofOnButton.Selected = mbAutoRoofActive;
		mAutoRoofOffButton.Selected = !mbAutoRoofActive;
		mRoofPitchButton.Click += OnRoofPitchClick;
		mBuildModel.CollectionInfo.LoadCollectionsInfo();
		InitBuildPuck();
		InitSellPanel();
		InitCatalogPreview();
		mCatalogPreviewPanelReshowWin = GetChildByID(146252624u, recursive: true);
		mCatalogPreviewPanelReshowWin.FocusAcquired += OnCatalogPreviewPanelReshowWinFocusAcquired;
		mOriginalCatalogPreviewPanelReshowWinArea = mCatalogPreviewPanelReshowWin.Area;
		mCatalogProductFilter = mFloorPaintCustomContentButton.GetChildByID(189723984u, recursive: true) as CatalogProductFilter;
		mCatalogProductFilter.FiltersChanged += CatalogProductFilterChanged;
		if (mModePuckWin != null)
		{
			mModePuckWin.Visible = true;
		}
		if (mbUseBackButton && mMiddlePuckWin != null)
		{
			mMiddlePuckWin.Visible = false;
		}
		SetupBrushSoftness();
		FlushAllCatalogTabs();
		PopulateCollectionGrid();
		mBuildModel.LoadMoodletXML();
		if (World.LotIsEmpty(sLotId) && (!mBuildModel.FromGameEntry || mBuildModel.IsLotEmptyOfObjects(sLotId)))
		{
			mAutoRoofOnButton.Selected = true;
			OnRoofAutoroofClick(mAutoRoofOnButton, null);
		}
		UIManager.NewContentInstalled += OnNewContentInstalled;
		Responder.Instance.StoreUI.OnFeaturedItemRemoveError += OnFeaturedItemRemoveErrorHandler;
		mShowAssetNamesHandler = OnShowAssetNames;
		CommandSystem.RegisterCommand("objectassetnames", "Shows a special tooltip on object assets in buy/build modes with their asset name", mShowAssetNamesHandler, bHidden: true);
		SetToolState(ToolState.Hand);
		if (sCollectionMode)
		{
			sController.OnToolSelectionPuckButtonClick(mCatalogCollectionButton, null);
		}
		UpdatePoolEnabled();
		RefreshRoofPitchButtonVisibility(null, null);
		World.RefreshRoofPitchButtonVisibilityCallback = (EventHandler)Delegate.Combine(World.RefreshRoofPitchButtonVisibilityCallback, new EventHandler(RefreshRoofPitchButtonVisibility));
		UIManager.SetOverrideCursor(0u);
	}

	public void InitBuildPuck()
	{
		mPuckController.Init(this, 2415915008u, bBuildModeEnabled: true, bBuyModeEnabled: true, bInGameStoreIconEnabled: true, bHookUpTriggers: false, kZoomIncrement, kPitchIncrement, kYawIncrement, kClickTime, kLerpTime);
		PuckController.OnModeChangeCallback = (PuckController.ModeChangeHandler)Delegate.Combine(PuckController.OnModeChangeCallback, new PuckController.ModeChangeHandler(OnModeChangeHandler));
		if (mBuildModel.FromGameEntry)
		{
			mPuckController.SetReturnButtonTooltip(Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/GameEntry/EditTown:ReturnTo"));
			Button button = GetChildByID(2415917572u, recursive: true) as Button;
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

	public void InitSellPanel()
	{
		mSellPanelController.Init(this, mBuildModel, 115382032u);
		BBSellPanelController bBSellPanelController = mSellPanelController;
		bBSellPanelController.ShowHide = (BBSellPanelController.ShowCallback)Delegate.Combine(bBSellPanelController.ShowHide, new BBSellPanelController.ShowCallback(OnSellPanelShowHide));
		mSellPanelController.RegisterEvents();
		SceneMgrWindow sceneWindow = UIManager.GetSceneWindow();
		sceneWindow.LiveDragEnded += OnSellPanelLiveDragEnded;
	}

	public void DisposeSellPanel()
	{
		if (mSellPanelController != null)
		{
			mSellPanelController.UnregisterEvents();
			SceneMgrWindow sceneWindow = UIManager.GetSceneWindow();
			if (sceneWindow != null)
			{
				sceneWindow.LiveDragEnded -= OnSellPanelLiveDragEnded;
			}
			BBSellPanelController bBSellPanelController = mSellPanelController;
			bBSellPanelController.ShowHide = (BBSellPanelController.ShowCallback)Delegate.Remove(bBSellPanelController.ShowHide, new BBSellPanelController.ShowCallback(OnSellPanelShowHide));
			mSellPanelController.Dispose();
			mSellPanelController = null;
		}
	}

	private void ShowSellPanel()
	{
		if (!mSellPanelController.Visible)
		{
			mbSellPanelToolPuckVisibitySave = mToolsPuckWin.Visible;
			mbSellPanelMiddlePuckVisibitySave = mMiddlePuckWin.Visible;
			mbSellPanelModePuckVisibitySave = mModePuckWin.Visible;
			mbSellPanelTabHolderVisibilitySave = mCollectionsTabHolder.Visible;
			mSellPanelController.Visible = true;
			mToolsPuckWin.Visible = true;
			mMiddlePuckWin.Visible = false;
			mModePuckWin.Visible = false;
			mCollectionsTabHolder.Visible = false;
		}
	}

	private void HideSellPanel()
	{
		if (mSellPanelController.Visible)
		{
			mSellPanelController.Visible = false;
			mMiddlePuckWin.Visible = mbSellPanelMiddlePuckVisibitySave;
			mToolsPuckWin.Visible = mbSellPanelToolPuckVisibitySave;
			mModePuckWin.Visible = mbSellPanelModePuckVisibitySave;
			mCollectionsTabHolder.Visible = mbSellPanelTabHolderVisibilitySave;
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
		UserToolUtils.UserToolGeneric(4u, new ResourceKey(0uL, 0u, 0u));
		UIManager.GetSceneWindow().StartForwardingEventsToUserTools();
	}

	private void OnAreaChange(WindowBase sender, UIAreaChangeEventArgs eventArgs)
	{
		mbForceResizeCatalogGrid = true;
		if (mCurrentCatalogGrid != null && mCurrentCatalogGrid.Visible)
		{
			Tick += GridCleanupTick;
		}
	}

	public void InitCatalogPreview()
	{
		mCatalogPreviewController.Init(this, mBuildModel, 115487584u);
		if (mCatalogPreviewController != null)
		{
			BBCatalogPreviewPanelController bBCatalogPreviewPanelController = mCatalogPreviewController;
			bBCatalogPreviewPanelController.ShowHide = (BBCatalogPreviewPanelController.ShowCallback)Delegate.Combine(bBCatalogPreviewPanelController.ShowHide, new BBCatalogPreviewPanelController.ShowCallback(OnCatalogPreviewPanelShowHide));
		}
	}

	public void DisposeCatalogPreviewPanel()
	{
		if (mCatalogPreviewController != null)
		{
			BBCatalogPreviewPanelController bBCatalogPreviewPanelController = mCatalogPreviewController;
			bBCatalogPreviewPanelController.ShowHide = (BBCatalogPreviewPanelController.ShowCallback)Delegate.Remove(bBCatalogPreviewPanelController.ShowHide, new BBCatalogPreviewPanelController.ShowCallback(OnCatalogPreviewPanelShowHide));
			mCatalogPreviewController.Dispose();
			mCatalogPreviewController = null;
		}
	}

	private void ShowCatalogPreviwPanel()
	{
		if (mCatalogPreviewController != null && !mCatalogPreviewController.Visible)
		{
			mCatalogPreviewController.CatalogPreviewWindow.EffectFinished -= OnCatalogPreviewWindowFadeTransitionFinished;
			Audio.StartSound("ui_softwindow_open");
			mCatalogPreviewPanelReshowWin.Visible = false;
			mCatalogPreviewController.FadeTime = 0.3f;
			mCatalogPreviewController.Visible = true;
		}
	}

	public void UpdateCatalogPreviewHeight()
	{
		if (mCatalogPreviewController != null)
		{
			float num = 0f;
			if (mCurrExpandableCatalogGrid != null)
			{
				num = mCurrExpandableCatalogGrid.ExtraHeight;
			}
			Vector2 offset = new Vector2(0f, 0f - num);
			mCatalogPreviewController.Offset = offset;
			Rect rect = mOriginalCatalogPreviewPanelReshowWinArea;
			mCatalogPreviewPanelReshowWin.Area = new Rect(rect.TopLeft.x, rect.TopLeft.y - num, rect.BottomRight.x, rect.BottomRight.y - num);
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

	private void OnCatalogExpandChanged()
	{
		UpdateCatalogPreviewHeight();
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
			if (mCurrentCatalogGrid != null)
			{
				Button button = mCurrentCatalogGrid.Tag as Button;
				if (button != null)
				{
					button.Selected = false;
				}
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

	public static WindowBase GetCurrentCatalogWindow()
	{
		if (!(sController == null))
		{
			return sController.mCurrentCatalogWindow;
		}
		return null;
	}

	private void ShowMiddlePuck(bool bShow)
	{
		if (bShow)
		{
			if (mbUseBackButton)
			{
				mMiddlePuckBackButton.Visible = true;
				mCollectionsTabHolder.Visible = false;
			}
			else
			{
				mMiddlePuckBackButton.Visible = false;
				mCollectionsTabHolder.Visible = true;
			}
			mModePuckWin.Visible = false;
			mMiddlePuckWin.Visible = true;
		}
		else
		{
			mMiddlePuckWin.Visible = false;
			mModePuckWin.Visible = true;
			mCollectionsTabHolder.Visible = true;
		}
	}

	private void TogglePoolFountainButtonVisibility(bool bPool)
	{
		if (bPool)
		{
			mPoolsCatalogToolButton.Visible = true;
			mPoolSelectObjectsButton.Visible = true;
			mPoolObjectsSelectPoolButton.Visible = true;
			mPoolCatalogIconButton.Visible = true;
			mPoolObjectsCatalogPoolObjectsButton.Visible = true;
			mPoolsCurvedAdjustableButton.Visible = true;
			ResourceKey resKey = new ResourceKey(3536889157311529476uL, 171372666u, 0u);
			mPoolsCurvedAdjustableConvexButton.Tag = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.CurvedPool, resKey);
			resKey = new ResourceKey(2889875434113857968uL, 171372666u, 0u);
			mPoolsCurvedAdjustableConcaveButton.Tag = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.CurvedPool, resKey);
			mFountainCatalogToolButton.Visible = false;
			mFountainSelectObjects.Visible = false;
			mCurvedAdjustableFountainButton.Visible = false;
			mFountainCatalogIconButton.Visible = false;
			mFountainObjectsSelectFountainButton.Visible = false;
			mFountainObjectsCatalogIconButton.Visible = false;
		}
		else
		{
			mPoolsCatalogToolButton.Visible = false;
			mPoolSelectObjectsButton.Visible = false;
			mPoolObjectsSelectPoolButton.Visible = false;
			mPoolCatalogIconButton.Visible = false;
			mPoolObjectsCatalogPoolObjectsButton.Visible = false;
			mPoolsCurvedAdjustableButton.Visible = false;
			mFountainCatalogToolButton.Visible = true;
			mFountainSelectObjects.Visible = true;
			mCurvedAdjustableFountainButton.Visible = true;
			mFountainCatalogIconButton.Visible = true;
			mFountainObjectsSelectFountainButton.Visible = true;
			mFountainObjectsCatalogIconButton.Visible = true;
			ResourceKey resKey2 = new ResourceKey(12539145557391786480uL, 171372666u, 0u);
			mPoolsCurvedAdjustableConvexButton.Tag = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.CurvedFountain, resKey2);
			resKey2 = new ResourceKey(16227356634826235052uL, 171372666u, 0u);
			mPoolsCurvedAdjustableConcaveButton.Tag = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.CurvedFountain, resKey2);
		}
		mActivePoolCurvedAdjustableProduct = (mPoolsCurvedAdjustableConvexButton.Selected ? mPoolsCurvedAdjustableConvexButton.Tag : mPoolsCurvedAdjustableConcaveButton.Tag) as BuildBuyProduct;
	}

	private void FlushAllCatalogTabs()
	{
		if (mWallPaintTabContainer != null)
		{
			mWallPaintTabContainer.Flush();
		}
		if (mFloorPaintTabContainer != null)
		{
			mFloorPaintTabContainer.Flush();
		}
		if (mTerrainPaintTabContainer != null)
		{
			mTerrainPaintTabContainer.Flush();
		}
		if (mConstructionCatalogTabContainer != null)
		{
			mConstructionCatalogTabContainer.Flush();
		}
		if (mGardeningCatalogTabContainer != null)
		{
			mGardeningCatalogTabContainer.Flush();
		}
		if (mGenericCatalogTabContainer != null)
		{
			mGenericCatalogTabContainer.Flush();
		}
		if (mRoofCatalogTabContainer != null)
		{
			mRoofCatalogTabContainer.Flush();
		}
	}

	private TabControl GetTabByID(TabContainer tabContainer, uint tabID)
	{
		if (tabContainer != null)
		{
			uint num = 0u;
			WindowBase childByIndex = tabContainer.GetChildByIndex(num);
			while (childByIndex != null)
			{
				TabControl tabControl = childByIndex as TabControl;
				if (tabControl != null && tabControl.ID == tabID)
				{
					return tabControl;
				}
				childByIndex = tabContainer.GetChildByIndex(++num);
			}
		}
		return null;
	}

	private void DeselectAllTerrainEditButtons()
	{
		if (mTerrainRaiseButton != null)
		{
			mTerrainRaiseButton.Selected = false;
		}
		if (mTerrainLowerButton != null)
		{
			mTerrainLowerButton.Selected = false;
		}
		if (mTerrainLevelButton != null)
		{
			mTerrainLevelButton.Selected = false;
		}
		if (mTerrainWaterButton != null)
		{
			mTerrainWaterButton.Selected = false;
		}
		if (mTerrainSoftenTerrainButton != null)
		{
			mTerrainSoftenTerrainButton.Selected = false;
		}
		if (mTerrainFlattenLotButton != null)
		{
			mTerrainFlattenLotButton.Selected = false;
		}
	}

	public override void Dispose()
	{
		mPuckController.Dispose();
		mPuckController = null;
		DisposeSellPanel();
		UserToolUtils.OnCollectionChanged -= UserToolUtils_OnCollectionChanged;
		mCatalogPreviewPanelReshowWin.FocusAcquired -= OnCatalogPreviewPanelReshowWinFocusAcquired;
		DisposeCatalogPreviewPanel();
		CameraController.OnCameraControllerSwitchCallback -= OnCameraControllerSwitch;
		mHudModel.LotChanged -= OnLotChanged;
		mHudModel = null;
		if (mbTriggersCallbackConnected)
		{
			SceneMgrWindow sceneWindow = UIManager.GetSceneWindow();
			if (sceneWindow != null)
			{
				sceneWindow.TriggerDown -= OnTriggerDown;
				sceneWindow.FocusLost -= OnSceneWindowFocusChange;
				sceneWindow.MouseUp -= OnMouseUp;
			}
			mbTriggersCallbackConnected = false;
		}
		PuckController.OnModeChangeCallback = (PuckController.ModeChangeHandler)Delegate.Remove(PuckController.OnModeChangeCallback, new PuckController.ModeChangeHandler(OnModeChangeHandler));
		World.OnEyedropperPickCallback = (EventHandler)Delegate.Remove(World.OnEyedropperPickCallback, new EventHandler(OnEyedropperPick));
		World.OnHandToolPickupCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolPickupCallback, new World.HandToolEventHandler(OnHandToolPickup));
		World.OnHandToolEditCallback = (World.HandToolEventHandler)Delegate.Remove(World.OnHandToolEditCallback, new World.HandToolEventHandler(OnHandToolEdit));
		World.OnUndoRedoStateChangeCallback = (EventHandler)Delegate.Remove(World.OnUndoRedoStateChangeCallback, new EventHandler(OnUndoRedoStateChange));
		World.OnLotEditZonesChangedCallback = (World.OnLotEditZonesChangedEventHandler)Delegate.Remove(World.OnLotEditZonesChangedCallback, new World.OnLotEditZonesChangedEventHandler(OnLotEditZonesChanged));
		UserToolUtils.BuildBuyGenericEvent -= OnBuildBuyGenericEvent;
		World.StoreFeaturedItemPurchaseResultCallback = (EventHandler)Delegate.Remove(World.StoreFeaturedItemPurchaseResultCallback, new EventHandler(OnStoreFeaturedItemPurchaseResult));
		mBuildModel.FundsChanged -= OnFundsChanged;
		mBuildModel.StoreTNSItemSelected -= OnStoreTNSItemSelected;
		World.OnPlaceObjectIntoInventoryCallback = (World.InventoryEventHandler)Delegate.Remove(World.OnPlaceObjectIntoInventoryCallback, new World.InventoryEventHandler(OnPlaceObjectIntoInventory));
		World.RefreshRoofPitchButtonVisibilityCallback = (EventHandler)Delegate.Remove(World.RefreshRoofPitchButtonVisibilityCallback, new EventHandler(RefreshRoofPitchButtonVisibility));
		UIManager.NewContentInstalled -= OnNewContentInstalled;
		Responder.Instance.StoreUI.OnFeaturedItemRemoveError -= OnFeaturedItemRemoveErrorHandler;
		CASCompositorController.Instance.EnterFullEditMode -= OnEnterFullEditMode;
		CASCompositorController.Instance.ExitFullEditMode -= OnExitFullEditMode;
		BBCompositorManager.Unload();
		CommandSystem.UnregisterCommand("objectassetnames");
		base.Dispose();
	}

	public void OnNewContentInstalled(string message)
	{
		mCatalogNeedsARefresh = true;
		RebuildCatalog();
	}

	private void OnFeaturedItemRemoveErrorHandler(ulong instanceID)
	{
		if (!(mCurrentCatalogGrid != null))
		{
			return;
		}
		using List<ItemGridCellItem>.Enumerator enumerator = mCurrentCatalogGrid.Items.GetEnumerator();
		while (enumerator.MoveNext() && enumerator.Current.mTag is IFeaturedStoreItem featuredStoreItem)
		{
			if (featuredStoreItem.InstanceID == instanceID)
			{
				OnNewContentInstalled(null);
				break;
			}
		}
	}

	private void RefreshRoofPitchButtonVisibility(object sender, EventArgs args)
	{
		mRoofPitchButton.Enabled = World.HasAnyRoofWithAdjustableSlope(sLotId) && mbRoofChangesAllowed;
	}

	public void OnPlaceObjectIntoInventory(object sender, World.InventoryEventArgs args)
	{
		if (!(sController == null) && !mBuildModel.FromGameEntry)
		{
			IInventory familyInventory = Responder.Instance.HudModel.FamilyInventory;
			switch ((World.InventoryOperation)args.ChangeDir)
			{
			case World.InventoryOperation.InventoryToWorldUndo:
				familyInventory.TryAddObjectToInventory(args.ObjectId);
				break;
			case World.InventoryOperation.InventoryToWorldRedo:
				familyInventory.TryRemoveObjectFromInventory(args.ObjectId);
				World.ObjectSetHiddenFlags(args.ObjectId, 0u);
				break;
			case World.InventoryOperation.WorldToInventoryUndo:
				familyInventory.TryRemoveObjectFromInventory(args.ObjectId);
				World.ObjectSetHiddenFlags(args.ObjectId, 0u);
				break;
			case World.InventoryOperation.WorldToInventoryRedo:
				familyInventory.TryAddObjectToInventory(args.ObjectId);
				break;
			case World.InventoryOperation.OutOfInventoryDeleteRedo:
				familyInventory.TryRemoveObjectFromInventory(args.ObjectId);
				World.ObjectSetHiddenFlags(args.ObjectId, 0u);
				break;
			case World.InventoryOperation.OutOfInventoryDeleteUndo:
				familyInventory.TryAddObjectToInventory(args.ObjectId);
				break;
			}
		}
	}

	private void OnModeChangeHandler(PuckController.Mode newMode)
	{
		switch (newMode)
		{
		case PuckController.Mode.Buy:
			mBuildModel.TransitionToBuyMode(sLotId, null);
			break;
		default:
			mBuildModel.ExitBuildMode();
			break;
		case PuckController.Mode.Build:
			break;
		}
	}

	private void OnCatalogBackButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		sCollectionMode = false;
		ShowMiddlePuck(bShow: false);
		CancelCurrentTool();
	}

	private void OnColumnSizeSliderChanged(WindowBase sender, UIValueChangedEventArgs eventArgs)
	{
		Slider slider = sender as Slider;
		if (slider == null)
		{
			return;
		}
		int value = slider.Value;
		SetColumnSizeText(value);
		ObjectGuid objectGuid = World.HandToolGetObjectHeld();
		if (objectGuid != ObjectGuid.InvalidObjectGuid)
		{
			ResourceKey resKey = World.ObjectGetProductKey(objectGuid);
			BuildBuyProduct product = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Column, resKey);
			BuildBuyProduct colummOfSizeFromProductSet = GetColummOfSizeFromProductSet(product, (uint)value);
			if (colummOfSizeFromProductSet != null)
			{
				SelectBuildProduct((uint)mToolAssociatedWithCatalog, colummOfSizeFromProductSet);
			}
			else
			{
				CancelCurrentTool();
			}
		}
		Tick += GridCleanupTick;
	}

	private void OnPoolCatalogToolButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetItemState(ItemState.Pool);
		SetToolState(ToolState.PoolTool);
	}

	private void OnCurvedPoolAdjustableCatalogToolButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetItemState(ItemState.CurvedPoolAdjustable);
		SetToolState(ToolState.CurvedPool);
	}

	private void OnCurvedPoolAdjustableTypeButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (mToolState != ToolState.CurvedPool)
		{
			SetToolState(ToolState.CurvedPool);
		}
		mActivePoolCurvedAdjustableProduct = sender.Tag as BuildBuyProduct;
		SelectBuildProduct(31u, mActivePoolCurvedAdjustableProduct);
		UpdateCurvedPoolDimensions();
	}

	private void OnCurvedPoolAdjustableSliderChange(WindowBase sender, UIValueChangedEventArgs eventArgs)
	{
		mCurvedPoolAdjustableDims[(int)sender.Tag] = eventArgs.NewValue;
		UpdateCurvedPoolDimensions();
	}

	private void UpdateCurvedPoolDimensions()
	{
		UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.CurvedPoolAdjustableWidthHeight, 0f, 0f, mCurvedPoolAdjustableDims[0], mCurvedPoolAdjustableDims[1]);
		mPoolsCurvedAdjustableWidthText.Caption = mCurvedPoolAdjustableDims[0].ToString();
		mPoolsCurvedAdjustableHeightText.Caption = mCurvedPoolAdjustableDims[1].ToString();
	}

	private void OnStructureCreateClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetToolState(ToolState.Create);
	}

	private void OnStructureEditClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetToolState(ToolState.Edit);
	}

	private void OnStructurePaintClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetToolState(ToolState.Paint);
	}

	private void OnFloorCreateClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetToolState(ToolState.Create);
	}

	private void OnFloorEditClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetToolState(ToolState.Edit);
	}

	private void OnToolSelectionPuckButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		bool flag = true;
		ToolState toolState = mToolState;
		mbUseBackButton = true;
		switch ((int)sender.ID)
		{
		case 4096:
			mConstructionFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryFireplace;
			SetItemState(ItemState.Construction);
			ShowMiddlePuck(bShow: true);
			flag = false;
			break;
		case 4097:
			mGardeningFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryTree;
			SetItemState(ItemState.Gardening);
			ShowMiddlePuck(bShow: true);
			flag = false;
			break;
		case 4098:
			mWallToolState = WallToolState.Wall;
			SetItemState(ItemState.Wall);
			ShowMiddlePuck(bShow: true);
			break;
		case 4099:
			if (mWallPaintPanelButton != null)
			{
				mWallPaintPanelButton.Selected = mWallPaintToolState == WallToolState.Panel;
			}
			if (mWallPaintRoomButton != null)
			{
				mWallPaintRoomButton.Selected = mWallPaintToolState == WallToolState.Room;
			}
			SetItemStateNoUpdateTools(ItemState.WallPaint);
			SetToolState(ToolState.Paint);
			ShowMiddlePuck(bShow: true);
			break;
		case 4100:
			SetItemState(ItemState.Foundation);
			ShowMiddlePuck(bShow: true);
			break;
		case 4118:
			SetItemState(ItemState.Basement);
			ShowMiddlePuck(bShow: true);
			break;
		case 4101:
			mConstructionFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryDoor;
			SetItemState(ItemState.Construction);
			ShowMiddlePuck(bShow: true);
			flag = false;
			break;
		case 4102:
			if (mBuildModel.IsResort(sLotId))
			{
				if (mCommunityFilter == BuildBuyProduct.eBuildCategory.kBuildCategoryRabbitHole)
				{
					mCommunityFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryResortObjects;
				}
				mGenericCatalogTabContainer.ShowTabByID(13573u);
				mGenericCatalogTabContainer.HideTabByID(13569u);
			}
			else
			{
				mGenericCatalogTabContainer.HideTabByID(13573u);
				mGenericCatalogTabContainer.ShowTabByID(13569u);
			}
			mGenericCatalogTabContainer.Visible = true;
			SetItemState(ItemState.RabbitHole);
			ShowMiddlePuck(bShow: true);
			flag = false;
			break;
		case 4103:
			Responder.Instance.TutorialModel.TriggerTutorial(TutorialTriggers.Columns);
			mConstructionFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryColumn;
			SetItemState(ItemState.Construction);
			UpdateConstructionPanelLayout();
			ShowMiddlePuck(bShow: true);
			SetToolState(ToolState.Hand);
			flag = false;
			break;
		case 4104:
			if (mStairsTabContainer != null && !mStairsTabContainer.Visible)
			{
				mStairsTabContainer.Visible = true;
			}
			SetItemState((mStairType == StairType.Stair) ? ItemState.Stairs : ItemState.SpiralStairscase);
			ShowMiddlePuck(bShow: true);
			break;
		case 4105:
			Responder.Instance.TutorialModel.TriggerTutorial(TutorialTriggers.RoofToolChosen);
			if (mRoofType == RoofType.Pattern)
			{
				SetItemStateNoUpdateTools(ItemState.Roof);
				SetToolState(ToolState.Paint);
			}
			else
			{
				SetItemState(ItemState.Roof);
			}
			ShowMiddlePuck(bShow: true);
			break;
		case 4106:
			mGardeningFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryFlower;
			SetItemState(ItemState.Gardening);
			ShowMiddlePuck(bShow: true);
			flag = false;
			break;
		case 4107:
			Responder.Instance.TutorialModel.TriggerTutorial(TutorialTriggers.TerrainPanelChosen);
			mLastGroundCoverProductIndex = 0;
			SetItemState(ItemState.GroundCover);
			ShowMiddlePuck(bShow: true);
			break;
		case 4108:
			mGardeningFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryShrub;
			SetItemState(ItemState.Gardening);
			ShowMiddlePuck(bShow: true);
			flag = false;
			break;
		case 4109:
			Responder.Instance.TutorialModel.TriggerTutorial(TutorialTriggers.TerrainPanelChosen);
			SetItemState(ItemState.Land);
			ShowMiddlePuck(bShow: true);
			DeselectAllTerrainEditButtons();
			GetChildByID(612u, recursive: true);
			if (mTerrainWaterButton != null)
			{
				OnTerrainWaterClick(mTerrainWaterButton, null);
				mTerrainWaterButton.Selected = true;
			}
			break;
		case 4110:
			mGardeningFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryRock;
			SetItemState(ItemState.Gardening);
			ShowMiddlePuck(bShow: true);
			flag = false;
			break;
		case 4111:
			mFenceCreateType = FenceCreateType.Fences;
			SetItemState(ItemState.Fence);
			ShowMiddlePuck(bShow: true);
			break;
		case 4112:
			mFenceCreateType = FenceCreateType.Gates;
			mConstructionFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryGate;
			SetItemState(ItemState.Fence);
			ShowMiddlePuck(bShow: true);
			flag = false;
			break;
		case 4113:
			Responder.Instance.TutorialModel.TriggerTutorial(TutorialTriggers.TerrainPanelChosen);
			SetItemState(ItemState.Land);
			ShowMiddlePuck(bShow: true);
			DeselectAllTerrainEditButtons();
			if (mTerrainRaiseButton != null)
			{
				OnTerrainRaiseClick(mTerrainRaiseButton, null);
				mTerrainRaiseButton.Selected = true;
			}
			break;
		case 4114:
			SetItemState(ItemState.Floor);
			ShowMiddlePuck(bShow: true);
			break;
		case 4120:
			mbEnteredThroughFountain = true;
			SetItemState(ItemState.Pool);
			ShowMiddlePuck(bShow: true);
			break;
		case 4115:
			mbEnteredThroughFountain = false;
			SetItemState(ItemState.Pool);
			ShowMiddlePuck(bShow: true);
			break;
		case 4116:
			mConstructionFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryWindow;
			SetItemState(ItemState.Construction);
			ShowMiddlePuck(bShow: true);
			flag = false;
			break;
		case 4117:
			mConstructionFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryArch;
			SetItemState(ItemState.Construction);
			ShowMiddlePuck(bShow: true);
			flag = false;
			break;
		case 4119:
			SetItemState(ItemState.HalfWall);
			mWallToolState = WallToolState.HalfWall;
			ShowMiddlePuck(bShow: true);
			break;
		case 746:
			if (mBuildModel.IsResort(sLotId))
			{
				mGenericCatalogTabContainer.ShowTabByID(13573u);
			}
			else
			{
				mGenericCatalogTabContainer.HideTabByID(13573u);
			}
			mGenericCatalogTabContainer.Visible = false;
			mbUseBackButton = false;
			SetItemState(ItemState.Collections);
			ShowMiddlePuck(bShow: true);
			flag = false;
			break;
		}
		if (!flag)
		{
			mCurrCatalogGrid.SelectedItem = -1;
			mDeleteItemFromCollectionButton.Enabled = false;
			SetToolState(toolState);
		}
	}

	public void EditCollectionEnded(ulong collectionId)
	{
		sController.CollectionId = collectionId;
		sController.CollectionIndex = sController.mBuildModel.CollectionInfo.CollectionData.FindIndex(MatchCollectionId);
		Button sender = GetChildByID(746u, recursive: true) as Button;
		if (sController.CollectionIndex != -1)
		{
			sController.OnToolSelectionPuckButtonClick(sender, null);
		}
	}

	private static bool MatchCollectionId(IBBCollectionData collData)
	{
		return collData.CollectionId == sController.CollectionId;
	}

	private void OnCollectionClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		Button sender2 = GetChildByID(746u, recursive: true) as Button;
		sCollectionMode = true;
		sController.OnToolSelectionPuckButtonClick(sender2, null);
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
		mCatalogNeedsARefresh = true;
		RebuildCatalog();
	}

	private void OnWallCreateTabSelect(TabControl oldTab, TabControl newTab)
	{
		if (mWallCreateAndPaintWindow.Visible)
		{
			switch ((ControlID)newTab.ID)
			{
			case ControlID.WallPaintMiscTab:
				mWallPatternType = BuildBuyProduct.eWallPatternSubsort.Miscellaneous;
				break;
			case ControlID.WallPaintMasonryTab:
				mWallPatternType = BuildBuyProduct.eWallPatternSubsort.Masonry;
				break;
			case ControlID.WallPaintPaintTab:
				mWallPatternType = BuildBuyProduct.eWallPatternSubsort.Paint;
				break;
			case ControlID.WallPaintPanelingTab:
				mWallPatternType = BuildBuyProduct.eWallPatternSubsort.Paneling;
				break;
			case ControlID.WallPaintRock_StoneTab:
				mWallPatternType = BuildBuyProduct.eWallPatternSubsort.Rock_Stone;
				break;
			case ControlID.WallPaintSidingTab:
				mWallPatternType = BuildBuyProduct.eWallPatternSubsort.Siding;
				break;
			case ControlID.WallPaintTileTab:
				mWallPatternType = BuildBuyProduct.eWallPatternSubsort.Tile;
				break;
			case ControlID.WallPaintWallpaperTab:
				mWallPatternType = BuildBuyProduct.eWallPatternSubsort.Wallpaper;
				break;
			case ControlID.WallPaintAllTab:
				mWallPatternType = BuildBuyProduct.eWallPatternSubsort.All;
				break;
			case ControlID.WallPaintWallSetsTab:
				mWallPatternType = BuildBuyProduct.eWallPatternSubsort.WallSets;
				break;
			}
			ToolState toolState = mToolState;
			if (!IsGenericToolState(toolState))
			{
				toolState = ToolState.Hand;
			}
			ResetToolState(ToolState.Paint);
			SetToolState(toolState);
			if (mCurrCatalogGrid != null)
			{
				mCurrCatalogGrid.SelectedItem = -1;
			}
		}
	}

	private void SelectWallCreateTab(BuildBuyProduct.eWallPatternSubsort type, bool bResetToolState)
	{
		if (mWallCreateAndPaintWindow == null)
		{
			return;
		}
		uint num = 0u;
		switch (type)
		{
		case BuildBuyProduct.eWallPatternSubsort.Miscellaneous:
			num = 12810u;
			break;
		case BuildBuyProduct.eWallPatternSubsort.Masonry:
			num = 12805u;
			break;
		case BuildBuyProduct.eWallPatternSubsort.Paint:
			num = 12804u;
			break;
		case BuildBuyProduct.eWallPatternSubsort.Paneling:
			num = 12802u;
			break;
		case BuildBuyProduct.eWallPatternSubsort.Rock_Stone:
			num = 12806u;
			break;
		case BuildBuyProduct.eWallPatternSubsort.Siding:
			num = 12807u;
			break;
		case BuildBuyProduct.eWallPatternSubsort.Tile:
			num = 12801u;
			break;
		case BuildBuyProduct.eWallPatternSubsort.Wallpaper:
			num = 12803u;
			break;
		case BuildBuyProduct.eWallPatternSubsort.All:
			num = 12811u;
			break;
		case BuildBuyProduct.eWallPatternSubsort.WallSets:
			num = 12812u;
			break;
		}
		if (num == 0)
		{
			return;
		}
		TabControl tabByID = GetTabByID(mWallPaintTabContainer, num);
		if (!(tabByID != null))
		{
			return;
		}
		mWallPatternType = type;
		mWallPaintTabContainer.SelectTab(tabByID);
		if (bResetToolState)
		{
			ToolState toolState = mToolState;
			if (!IsGenericToolState(toolState))
			{
				toolState = ToolState.Hand;
			}
			ResetToolState(ToolState.Paint);
			SetToolState(toolState);
			if (mCurrCatalogGrid != null)
			{
				mCurrCatalogGrid.SelectedItem = -1;
			}
		}
	}

	private void OnWallTypeSelectClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		switch ((ControlID)sender.ID)
		{
		case ControlID.WallPaintSelectWallButton:
			mWallCreateSelectWallButton.Selected = true;
			mWallPaintSelectWallButton.Selected = true;
			mHalfWallCreateSelectWallButton.Selected = true;
			if (mWallToolState == WallToolState.HalfWall)
			{
				SetItemState(ItemState.HalfWall);
			}
			else
			{
				SetItemState(ItemState.Wall);
			}
			break;
		case ControlID.WallCreateSelectPaintButton:
		case ControlID.HalfWallCreateSelectPaintButton:
			mWallCreateSelectPaintButton.Selected = true;
			mWallPaintSelectPaintButton.Selected = true;
			mHalfWallCreateSelectPaintButton.Selected = true;
			SetItemState(ItemState.WallPaint);
			break;
		}
	}

	private void UpdateWallCreateButtonState()
	{
		switch (mItemState)
		{
		case ItemState.Wall:
		case ItemState.HalfWall:
			mWallCreateSelectWallButton.Selected = true;
			mWallPaintSelectWallButton.Selected = true;
			break;
		case ItemState.WallPaint:
			mWallCreateSelectPaintButton.Selected = true;
			mWallPaintSelectPaintButton.Selected = true;
			break;
		}
	}

	private void OnWallCreateWallClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		mWallCreateWallButton.Selected = true;
		if (mItemState != ItemState.Wall)
		{
			SetItemState(ItemState.Wall);
		}
		mWallToolState = WallToolState.Wall;
		ResetToolState(ToolState.WallTool);
	}

	private void OnWallCreateRoomClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		mWallCreateRoomButton.Selected = true;
		if (mItemState != ItemState.Wall)
		{
			SetItemState(ItemState.Wall);
		}
		mWallToolState = WallToolState.Room;
		ResetToolState(ToolState.WallTool);
	}

	private void OnWallCreateDiagonalRoomClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		mWallCreateDiagonalRoomButton.Selected = true;
		if (mItemState != ItemState.Wall)
		{
			SetItemState(ItemState.Wall);
		}
		mWallToolState = WallToolState.Diagonal;
		ResetToolState(ToolState.WallTool);
	}

	private void OnWallCreateHalfWallClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (mItemState != ItemState.HalfWall)
		{
			SetItemState(ItemState.HalfWall);
		}
		mWallToolState = WallToolState.HalfWall;
		ResetToolState(ToolState.Create);
	}

	private void OnWallPaintPanelClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		mWallPaintToolState = WallToolState.Panel;
		ResetToolState(mToolState);
	}

	private void OnWallPaintRoomClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		mWallPaintToolState = WallToolState.Room;
		ResetToolState(mToolState);
	}

	private void OnRoofCatalogTabSelect(TabControl oldTab, TabControl newTab)
	{
		if (mRoofCatalogWindow.Visible)
		{
			switch ((ControlID)newTab.ID)
			{
			case ControlID.RoofCatalogTypesTab:
				mRoofType = RoofType.Normal;
				ResetToolState(ToolState.Create);
				break;
			case ControlID.RoofCatalogDiagonalTab:
				mRoofType = RoofType.Diagonal;
				ResetToolState(ToolState.Create);
				break;
			case ControlID.RoofCatalogTexturesTab:
				mRoofType = RoofType.Pattern;
				SetToolState(ToolState.Paint);
				break;
			}
		}
	}

	private void SelectRoofTab(ControlID controlID, bool bResetToolState)
	{
		if (mRoofCatalogTabContainer == null || controlID == ControlID.Unknown)
		{
			return;
		}
		TabControl tabByID = GetTabByID(mRoofCatalogTabContainer, (uint)controlID);
		if (!(tabByID != null))
		{
			return;
		}
		mRoofCatalogTabContainer.SelectTab(tabByID);
		switch (controlID)
		{
		case ControlID.RoofCatalogTypesTab:
			mRoofType = RoofType.Normal;
			if (bResetToolState)
			{
				ResetToolState(ToolState.Create);
			}
			break;
		case ControlID.RoofCatalogDiagonalTab:
			mRoofType = RoofType.Diagonal;
			if (bResetToolState)
			{
				ResetToolState(ToolState.Create);
			}
			break;
		case ControlID.RoofCatalogTexturesTab:
			mRoofType = RoofType.Pattern;
			if (bResetToolState)
			{
				SetToolState(ToolState.Paint);
			}
			break;
		}
	}

	private void OnFoundationCatalogButtonClick(WindowBase sender, UIButtonClickEventArgs args)
	{
		if (mFoundationCatalogWindow.Visible)
		{
			switch ((ControlID)sender.ID)
			{
			case ControlID.FoundationCatalogNormalTab:
				mDeckType = DeckType.Foundation;
				ResetToolState(ToolState.Create);
				break;
			case ControlID.FoundationCatalogDiagonalTab:
				mDeckType = DeckType.DiagonalFoundation;
				ResetToolState(ToolState.Create);
				break;
			}
		}
	}

	private void OnBasementCatalogButtonClick(WindowBase sender, UIButtonClickEventArgs args)
	{
		if (mBasementCatalogWindow.Visible)
		{
			switch ((ControlID)sender.ID)
			{
			case ControlID.BasementCatalogNormalTab:
				mBasementType = BasementType.ShapeRectangle;
				ResetToolState(ToolState.Create);
				break;
			case ControlID.BasementCatalogDiagonalTab:
				mBasementType = BasementType.ShapeDiamond;
				ResetToolState(ToolState.Create);
				break;
			}
		}
	}

	private void UpdateFloorPaintCatalog()
	{
		if (!(mFloorPaintTabContainer != null))
		{
			return;
		}
		TabControl tabControl = mFloorPaintTabContainer.GetChildByID(13322u, recursive: false) as TabControl;
		if (!(tabControl != null))
		{
			return;
		}
		bool flag = true;
		uint floorPatternType = 512u;
		List<object> floorPatternPresetListByType = UserToolUtils.GetFloorPatternPresetListByType(floorPatternType);
		foreach (object item in floorPatternPresetListByType)
		{
			if (item is BuildBuyPreset { Product: var product } buildBuyPreset && !(product == null) && mBuildModel.GetShowBuildProduct(product, mCatalogProductionFilters) && !UIUtils.IsContentTypeDisabled(buildBuyPreset.ContentCategory))
			{
				flag = false;
				break;
			}
		}
		if (flag)
		{
			mFloorPaintTabContainer.HideTabByID(13322u);
		}
		else
		{
			mFloorPaintTabContainer.ShowTabByID(13322u);
		}
	}

	private void OnFloorCreateTabSelect(TabControl oldTab, TabControl newTab)
	{
		if (mFloorPaintTypesWindow.Visible)
		{
			switch ((ControlID)newTab.ID)
			{
			case ControlID.FloorPaintMiscTab:
				mFloorPatternType = BuildBuyProduct.eFloorPatternSubsort.Miscellaneous;
				break;
			case ControlID.FloorPaintCarpetTab:
				mFloorPatternType = BuildBuyProduct.eFloorPatternSubsort.Carpet;
				break;
			case ControlID.FloorPaintLineoleumTab:
				mFloorPatternType = BuildBuyProduct.eFloorPatternSubsort.Linoleum;
				break;
			case ControlID.FloorPaintMasonryTab:
				mFloorPatternType = BuildBuyProduct.eFloorPatternSubsort.Masonry;
				break;
			case ControlID.FloorPaintMetalTab:
				mFloorPatternType = BuildBuyProduct.eFloorPatternSubsort.Metal;
				break;
			case ControlID.FloorPaintRock_StoneTab:
				mFloorPatternType = BuildBuyProduct.eFloorPatternSubsort.Rock_Stone;
				break;
			case ControlID.FloorPaintTileTab:
				mFloorPatternType = BuildBuyProduct.eFloorPatternSubsort.Tile;
				break;
			case ControlID.FloorPaintWoodTab:
				mFloorPatternType = BuildBuyProduct.eFloorPatternSubsort.Wood;
				break;
			case ControlID.FloorPaintCeilingTileTab:
				mFloorPatternType = BuildBuyProduct.eFloorPatternSubsort.CeilingTile;
				break;
			case ControlID.FloorPaintAllTab:
				mFloorPatternType = BuildBuyProduct.eFloorPatternSubsort.All;
				break;
			}
			ResetToolState(ToolState.Create);
		}
	}

	private void SelectFloorCreateTab(BuildBuyProduct.eFloorPatternSubsort type, bool bResetToolState)
	{
		if (mFloorPaintTabContainer == null)
		{
			return;
		}
		uint num = 0u;
		switch (type)
		{
		case BuildBuyProduct.eFloorPatternSubsort.Miscellaneous:
			num = 13320u;
			break;
		case BuildBuyProduct.eFloorPatternSubsort.Carpet:
			num = 13313u;
			break;
		case BuildBuyProduct.eFloorPatternSubsort.Linoleum:
			num = 13318u;
			break;
		case BuildBuyProduct.eFloorPatternSubsort.Masonry:
			num = 13317u;
			break;
		case BuildBuyProduct.eFloorPatternSubsort.Metal:
			num = 13319u;
			break;
		case BuildBuyProduct.eFloorPatternSubsort.Rock_Stone:
			num = 13316u;
			break;
		case BuildBuyProduct.eFloorPatternSubsort.Tile:
			num = 13314u;
			break;
		case BuildBuyProduct.eFloorPatternSubsort.Wood:
			num = 13315u;
			break;
		case BuildBuyProduct.eFloorPatternSubsort.CeilingTile:
			num = 13322u;
			break;
		case BuildBuyProduct.eFloorPatternSubsort.All:
			num = 13321u;
			break;
		}
		if (num == 0)
		{
			return;
		}
		TabControl tabByID = GetTabByID(mFloorPaintTabContainer, num);
		if (!(tabByID != null))
		{
			return;
		}
		mFloorPatternType = type;
		mFloorPaintTabContainer.SelectTab(tabByID);
		if (bResetToolState)
		{
			ToolState toolState = mToolState;
			if (!IsGenericToolState(toolState))
			{
				toolState = ToolState.Hand;
			}
			ResetToolState(ToolState.Paint);
			SetToolState(toolState);
			if (mCurrCatalogGrid != null)
			{
				mCurrCatalogGrid.SelectedItem = -1;
			}
		}
	}

	private void OnFloorPaintTileClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		mFloorToolState = FloorToolState.Tile;
		ResetToolState(mToolState);
	}

	private void OnFloorPaintFillClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		mFloorToolState = FloorToolState.Fill;
		ResetToolState(mToolState);
	}

	private void OnFenceCreateSelectClick(WindowBase sender, UIButtonClickEventArgs args)
	{
		switch ((ControlID)sender.ID)
		{
		case ControlID.FenceCreateFencesTab:
			if (mFenceCreateType != FenceCreateType.Fences)
			{
				mCatalogPreviewController.CloseCalatogPreviewAndStopDesigning();
				mFenceCreateFenceButton.Selected = true;
				mGatesCreateFenceButton.Selected = true;
				mFenceCreateType = FenceCreateType.Fences;
				ResetToolState(ToolState.Create);
			}
			break;
		case ControlID.FenceCreateGatesTab:
			if (mFenceCreateType != FenceCreateType.Gates)
			{
				mFenceCreateGateButton.Selected = true;
				mGatesCreateGateButton.Selected = true;
				mConstructionFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryGate;
				mFenceCreateType = FenceCreateType.Gates;
				ToolState toolState = mToolState;
				if (!IsGenericToolState(toolState))
				{
					toolState = ToolState.Hand;
				}
				ResetToolState(ToolState.Create);
				SetToolState(toolState);
				if (mCurrCatalogGrid != null)
				{
					mCurrCatalogGrid.SelectedItem = -1;
				}
			}
			break;
		}
	}

	private void UpdateFenceCreateButtonState()
	{
		switch (mFenceCreateType)
		{
		case FenceCreateType.Fences:
			mFenceCreateFenceButton.Selected = true;
			mGatesCreateFenceButton.Selected = true;
			break;
		case FenceCreateType.Gates:
			mFenceCreateGateButton.Selected = true;
			mGatesCreateGateButton.Selected = true;
			break;
		}
	}

	private void OnFenceCreateWallClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		mFenceToolState = WallToolState.Wall;
		ResetToolState(ToolState.Create);
	}

	private void OnFenceCreateRoomClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		mFenceToolState = WallToolState.Room;
		ResetToolState(ToolState.Create);
	}

	private void OnMouseUp(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		if (mCurrentCatalogGrid != null)
		{
			Button button = mCurrentCatalogGrid.Tag as Button;
			if (button != null && mCatalogProductFilter.Visible && !mCatalogProductFilter.Area.Contains(eventArgs.MousePosition))
			{
				button.Selected = false;
				mCatalogProductFilter.Visible = false;
			}
		}
	}

	private void OnDeleteSelectedItemClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (!(mCurrentCatalogGrid == null) && CollectionIndex != -1)
		{
			object selectedTag = mCurrentCatalogGrid.SelectedTag;
			ulong collectionId = mBuildModel.CollectionInfo.CollectionData[CollectionIndex].CollectionId;
			if (selectedTag is BuildBuyPreset buildBuyPreset)
			{
				_ = mCurrentCatalogGrid.SelectedItem;
				UserToolUtils.UpdateItemInCollection(bAdd: false, collectionId, buildBuyPreset.Product.ProductResourceKey, buildBuyPreset.ID);
				mCatalogNeedsARefresh = true;
				RebuildCatalog();
				sController.OnBuildBuyGenericEvent(null, new UserToolUtils.BuildBuyGenericEventArgs(1u, 0u, 0u));
			}
		}
	}

	private void OnFilterClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (mCurrentCatalogGrid != null)
		{
			Button button = mCurrentCatalogGrid.Tag as Button;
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
	}

	private void CatalogProductFilterChanged()
	{
		mCatalogNeedsARefresh = true;
		RebuildCatalog();
		if (!(mCurrentCatalogGrid != null))
		{
			return;
		}
		Button button = mCurrentCatalogGrid.Tag as Button;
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

	private void SetCustomContentFilter(bool filter, WindowBase sender)
	{
		mbFilter = filter;
		mWallPaintCustomContentButton.Selected = mbFilter;
		mFloorPaintCustomContentButton.Selected = mbFilter;
		mFenceCustomContentButton.Selected = mbFilter;
		mGatesCustomContentButton.Selected = mbFilter;
		mGenericCustomContentButton.Selected = mbFilter;
		mRoofCustomContentButton.Selected = mbFilter;
		mFoundationCustomContentButton.Selected = mbFilter;
		mConstructionCustomContentButton.Selected = mbFilter;
		mGardeningCustomContentButton.Selected = mbFilter;
		mStairsCustomContentButton.Selected = mbFilter;
		mRailingsCustomContentButton.Selected = mbFilter;
		mTerrainPaintCustomContentButton.Selected = mbFilter;
		mPoolObjectsCustomContentButton.Selected = mbFilter;
		mElevatorsCustomContentButton.Selected = mbFilter;
		mCatalogNeedsARefresh = true;
		RebuildCatalog();
	}

	private void OnIndoorRailingsClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetItemState(ItemState.Railing);
	}

	private void OnCatalogStairsClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (mStairsTabContainer != null && !mStairsTabContainer.Visible)
		{
			mStairsTabContainer.Visible = true;
		}
		SetItemState((mStairType == StairType.Stair) ? ItemState.Stairs : ItemState.SpiralStairscase);
	}

	private void OnStairsTabSelect(TabControl oldTab, TabControl newTab)
	{
		if (!(mStairsCatalogWindow == null) && mStairsCatalogWindow.Visible)
		{
			switch ((ControlID)newTab.ID)
			{
			case ControlID.StairsTab:
				mStairType = StairType.Stair;
				SetItemState(ItemState.Stairs);
				ResetToolState(ToolState.Create);
				SetToolState(ToolState.Create);
				break;
			case ControlID.StairsSpiralTab:
				mStairType = StairType.SpiralStair;
				SetItemState(ItemState.SpiralStairscase);
				ResetToolState(ToolState.Object);
				SetToolState(ToolState.Object);
				break;
			}
			if (mCurrCatalogGrid != null)
			{
				mCurrCatalogGrid.SelectedItem = -1;
			}
		}
	}

	private void SelectStairCreateTab(StairType type)
	{
		if (mStairsCatalogWindow == null)
		{
			return;
		}
		uint num = 0u;
		switch (type)
		{
		case StairType.Stair:
			num = 16161u;
			break;
		case StairType.SpiralStair:
			num = 16162u;
			break;
		}
		if (num != 0)
		{
			TabControl tabByID = GetTabByID(mStairsTabContainer, num);
			if (tabByID != null)
			{
				mStairType = type;
				mStairsTabContainer.SelectTab(tabByID);
			}
		}
	}

	private void OnCatalogRailingsClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (mStairsTabContainer != null && mStairsTabContainer.Visible)
		{
			mStairsTabContainer.Visible = false;
		}
		SetItemState(ItemState.Railing);
	}

	private void OnCatalogElevatorsClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (mStairsTabContainer != null && mStairsTabContainer.Visible)
		{
			mStairsTabContainer.Visible = false;
		}
		SetItemState(ItemState.Elevators);
	}

	private void OnAutoRailingsClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		Button button = sender as Button;
		if (!(button == null))
		{
			UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.ToggleAutoRailing, 0f, 0f, (button.ID == 1001) ? 1 : 0, 0);
		}
	}

	private void OnStairWidthSliderChanged(WindowBase sender, UIValueChangedEventArgs eventArgs)
	{
		Slider slider = sender as Slider;
		if (!(slider == null))
		{
			if (mStairWidthNumeric != null)
			{
				mStairWidthNumeric.Caption = slider.Value.ToString();
			}
			UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.StairsWidth, slider.Value, 0f, 0, 0);
		}
	}

	private void OnRoofPitchSliderChanged(WindowBase sender, UIValueChangedEventArgs eventArgs)
	{
		Slider slider = sender as Slider;
		if (!(slider == null))
		{
			World.SetRoofSlopeAngle((uint)slider.Value);
		}
	}

	private void UpdatePagodaSlider()
	{
		bool flag = false;
		if (mAutoRoofProduct != null && mAutoRoofProduct.IsPagodaRoof && mbRoofChangesAllowed)
		{
			flag = true;
		}
		if (!flag && World.HasPagodaRoofs())
		{
			flag = true;
		}
		mRoofPagodaCurveSlider.Enabled = flag;
	}

	private void OnRoofPagodaCurveChanged(WindowBase sender, UIValueChangedEventArgs eventArgs)
	{
		Slider slider = sender as Slider;
		if (!(slider == null))
		{
			World.SetPagodaRoofCurveChoice((uint)slider.Value);
		}
	}

	private void OnRoofPitchSliderFocusAcquired(WindowBase sender, UIFocusChangeEventArgs eventArgs)
	{
		if (eventArgs.FocusAcquired)
		{
			if (World.HasRoofsWhoseSlopesCannotBeChanged())
			{
				sender.TooltipText = Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/Build/Roof:RoofCannotBeScaled");
			}
			else
			{
				sender.TooltipText = Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/Build/Roof:RoofPitchSlider");
			}
		}
	}

	private void OnRoofRemoveRoofsClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		World.RemoveAllRoofs(sLotId);
		mRoofPitchButton.Enabled = false;
		if (mToolState == ToolState.RoofPitchTool)
		{
			SetToolState(ToolState.Hand);
		}
	}

	private void OnRoofAutoroofClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (sender == mAutoRoofOnButton)
		{
			mbAutoRoofActive = true;
		}
		else if (sender == mAutoRoofOffButton)
		{
			mbAutoRoofActive = false;
		}
		mBuildModel.SetAutoroofActive(mbAutoRoofActive, mAutoRoofProduct);
		if (mToolAssociatedWithCatalog == ToolMessageID.AutoRoof || mToolAssociatedWithCatalog == ToolMessageID.Roof)
		{
			if (mbAutoRoofActive)
			{
				mToolAssociatedWithCatalog = ToolMessageID.AutoRoof;
			}
			else
			{
				mToolAssociatedWithCatalog = ToolMessageID.Roof;
			}
		}
		UpdatePagodaRoofsCatalog();
	}

	private void OnRoofPitchClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetToolState(ToolState.RoofPitchTool);
	}

	private void OnTerrainRaiseClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetToolState(ToolState.Raise);
	}

	private void OnTerrainLowerClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetToolState(ToolState.Lower);
	}

	private void OnTerrainWaterClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetToolState(ToolState.Water);
	}

	private void OnTerrainSoftenTerrainClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetToolState(ToolState.Smoothen);
	}

	private void OnTerrainFlattenLotClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		ToolState toolState = mToolState;
		SetToolState(ToolState.Flatten);
		SetToolState(toolState);
	}

	private void OnTerrainLevelClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetToolState(ToolState.Level);
	}

	private void OnTerrainPaintClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		ResetToolState(ToolState.Paint);
	}

	private void OnTerrainEraseClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetToolState(ToolState.Erase);
	}

	private void UpdateTerrainToolsPanel(ToolState toolState)
	{
		ControlID id = ControlID.TerrainBrushesShowToolsBackground;
		ControlID id2 = ControlID.TerrainBrushesNoToolsBackground;
		if (toolState == ToolState.Level)
		{
			id = ControlID.TerrainBrushesNoToolsBackground;
			id2 = ControlID.TerrainBrushesShowToolsBackground;
		}
		WindowBase childByID = mTerrainBrushesWindow.GetChildByID((uint)id, recursive: false);
		WindowBase childByID2 = mTerrainBrushesWindow.GetChildByID((uint)id2, recursive: false);
		childByID.Visible = true;
		childByID2.Visible = false;
		Rect area = mTerrainBrushesWindow.Area;
		area.Width = childByID.Area.Width;
		mTerrainBrushesWindow.Area = area;
	}

	private void OnPoolSelectButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (sender.ID == 116274337 || sender.ID == 116274415)
		{
			SetItemState(ItemState.Pool);
			return;
		}
		ToolState toolState = mToolState;
		if (!IsGenericToolState(toolState))
		{
			toolState = ToolState.Hand;
		}
		SetItemState(ItemState.PoolObjects);
		SetToolState(toolState);
		if (mCurrCatalogGrid != null)
		{
			mCurrCatalogGrid.SelectedItem = -1;
		}
	}

	private static void InGameStoreTask()
	{
		InGameBrowser.Show("IGS/Ui/Caption/InGameStore:Title");
	}

	private void OnTriggerDown(WindowBase sender, UITriggerEventArgs eventArgs)
	{
		if (!BBCompositorManager.DesignModeStarting && !BBCompositorManager.DesignModeActive)
		{
			switch ((UITrigger)eventArgs.TriggerCode)
			{
			case UITrigger.GotoLiveMode:
				if (!mBuildModel.FromGameEntry || CameraController.GetControllerType() != CameraControllerType.Video)
				{
					mBuildModel.ExitBuildMode();
				}
				break;
			case UITrigger.GotoInGameStore:
				if (InGameBrowser.Enable)
				{
					Simulator.AddObject(new OneShotFunctionTask(InGameStoreTask));
				}
				break;
			case UITrigger.DesignTool:
				Audio.StartSound("ui_primary_button");
				OnDesignClick(sender, new UIButtonClickEventArgs());
				break;
			case UITrigger.EyedropperTool:
				Audio.StartSound("ui_primary_button");
				OnEyeDropperClick(sender, new UIButtonClickEventArgs());
				break;
			case UITrigger.HandTool:
				Audio.StartSound("ui_primary_button");
				OnHandClick(sender, new UIButtonClickEventArgs());
				break;
			case UITrigger.SledgeTool:
				Audio.StartSound("ui_primary_button");
				OnSellClick(sender, new UIButtonClickEventArgs());
				break;
			}
		}
		switch ((UITrigger)eventArgs.TriggerCode)
		{
		case UITrigger.GridToggle:
			mCatalogIndoorGridButton.Selected = !mCatalogIndoorGridButton.Selected;
			OnIndoorGridToggleClick(sender, new UIButtonClickEventArgs());
			break;
		case UITrigger.DayNightToggle:
			mCatalogDayNightButton.Selected = !mCatalogDayNightButton.Selected;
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

	private void OnSceneWindowFocusChange(WindowBase sender, UIFocusChangeEventArgs args)
	{
		if (!args.FocusAcquired && (UserToolUtils.TerrainSculptToolActive() || UserToolUtils.TerrainPaintToolActive()))
		{
			SceneMgrWindow sceneWindow = UIManager.GetSceneWindow();
			UIManager.SetCaptureTarget(InputContext.kICMouse, sceneWindow);
			UIManager.SetFocus(InputContext.kICMouse, sceneWindow);
			sceneWindow.MouseUp += OnSceneWindowTerrainToolMouseUp;
		}
	}

	private void OnSceneWindowTerrainToolMouseUp(WindowBase sender, UIMouseEventArgs args)
	{
		if (args.MouseKey == MouseKeys.kMouseLeft)
		{
			SceneMgrWindow sceneWindow = UIManager.GetSceneWindow();
			UIManager.ReleaseCapture(InputContext.kICMouse, sceneWindow);
			sceneWindow.MouseUp -= OnSceneWindowTerrainToolMouseUp;
		}
	}

	private void OnUndoClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (CASCompositorController.Instance.DesignModeToolActive)
		{
			CASCompositorController.Instance.Undo();
		}
		else if (World.HandToolGetObjectHeld() != ObjectGuid.InvalidObjectGuid)
		{
			CancelCurrentTool();
		}
		else
		{
			UserToolUtils.UserToolGeneric(100u, new ResourceKey(0uL, 0u, 0u));
		}
		eventArgs.Handled = true;
	}

	private void OnRedoClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (CASCompositorController.Instance.DesignModeToolActive)
		{
			CASCompositorController.Instance.Redo();
		}
		else if (World.HandToolGetObjectHeld() != ObjectGuid.InvalidObjectGuid)
		{
			CancelCurrentTool();
		}
		else
		{
			UserToolUtils.UserToolGeneric(101u, new ResourceKey(0uL, 0u, 0u));
		}
		eventArgs.Handled = true;
	}

	private void OnHandClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (mCurrCatalogGrid != null)
		{
			mCurrCatalogGrid.SelectedItem = -1;
			mDeleteItemFromCollectionButton.Enabled = false;
		}
		SetToolState(ToolState.Hand);
	}

	private void OnSellClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetToolState(ToolState.SledgeHammer);
	}

	private void OnDesignClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		Responder.Instance.TutorialModel.TriggerTutorial(TutorialTriggers.ClickingOnTextureCompositor);
		Responder.Instance.BuildModel.OnEnteredDesignMode();
		SetToolState(ToolState.Design);
	}

	private void OnEyeDropperClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetToolState(ToolState.Eyedropper);
	}

	private void SetOverlayToRadioState(WindowBase sender)
	{
		Button button = sender as Button;
		if (button != null && button.Tag != null)
		{
			Button button2 = button.Tag as Button;
			button2.Selected = true;
		}
	}

	private void OnTerrainSmallCircleClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetOverlayToRadioState(sender);
		mTerrainBrushRadius = 1f;
		mSquareBrush = false;
		if (mToolState == ToolState.Paint)
		{
			mbChangeBrush = true;
		}
		ResetToolState(mBrushSizeSelectorState);
	}

	private void OnTerrainMediumCircleClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetOverlayToRadioState(sender);
		mTerrainBrushRadius = 2.5f;
		mSquareBrush = false;
		if (mToolState == ToolState.Paint)
		{
			mbChangeBrush = true;
		}
		ResetToolState(mBrushSizeSelectorState);
	}

	private void OnTerrainLargeCircleClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetOverlayToRadioState(sender);
		mTerrainBrushRadius = 5f;
		mSquareBrush = false;
		if (mToolState == ToolState.Paint)
		{
			mbChangeBrush = true;
		}
		ResetToolState(mBrushSizeSelectorState);
	}

	private void OnTerrainSmallSquareClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetOverlayToRadioState(sender);
		mTerrainBrushRadius = 1f;
		mSquareBrush = true;
		if (mToolState == ToolState.Paint)
		{
			mbChangeBrush = true;
		}
		ResetToolState(mBrushSizeSelectorState);
	}

	private void OnTerrainMediumSquareClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetOverlayToRadioState(sender);
		mTerrainBrushRadius = 2f;
		mSquareBrush = true;
		if (mToolState == ToolState.Paint)
		{
			mbChangeBrush = true;
		}
		ResetToolState(mBrushSizeSelectorState);
	}

	private void OnTerrainLargeSquareClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		SetOverlayToRadioState(sender);
		mTerrainBrushRadius = 3f;
		mSquareBrush = true;
		if (mToolState == ToolState.Paint)
		{
			mbChangeBrush = true;
		}
		ResetToolState(mBrushSizeSelectorState);
	}

	private void OnBrushSliderChanged(WindowBase sender, UIValueChangedEventArgs eventArgs)
	{
		Slider slider = sender as Slider;
		if (slider == null)
		{
			return;
		}
		float num = (float)slider.Value / 100f;
		UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.TerrainBrushSoftness, mTerrainBrushSoftness = 10f * num, 0f, 0, 0);
		for (uint num2 = 0u; num2 < 2; num2++)
		{
			Slider slider2 = GetChildByID(50032 + num2, recursive: true) as Slider;
			if (slider2 != null && slider2 != slider)
			{
				slider2.Value = slider.Value;
			}
		}
		SetupBrushSoftness();
	}

	private void SetupBrushSoftness()
	{
		Slider slider = GetChildByID(50032u, recursive: true) as Slider;
		if (slider == null)
		{
			return;
		}
		float num = (float)slider.Value / 100f;
		uint num2 = (uint)(63f + 192f * num);
		Color shadeColor = new Color((num2 << 24) | 0xFFFFFF);
		for (uint num3 = 0u; num3 < 12; num3++)
		{
			ControlID id = (ControlID)(41840 + num3);
			ControlID id2 = (ControlID)(45936 + num3);
			Button button = GetChildByID((uint)id, recursive: true) as Button;
			Button button2 = GetChildByID((uint)id2, recursive: true) as Button;
			if (button != null)
			{
				button.ShadeColor = shadeColor;
			}
			if (button2 != null)
			{
				float width = button.Area.Width;
				float num4 = width * 0.1f + width * 0.8f * (1f - num);
				float num5 = (width - num4) / 2f;
				Vector2 vector = new Vector2(num5, num5);
				button2.Area = new Rect(button.Area.TopLeft + vector, button.Area.BottomRight - vector);
			}
		}
	}

	private void OnSledgeHammerClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		ResetToolState(ToolState.SledgeHammer);
	}

	private void OnDayNightToggleClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		if (mHudModel == null)
		{
			mHudModel = HudController.Instance.Model;
		}
		if (mCatalogDayNightButton.Selected)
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
		if (mCatalogIndoorGridButton.Selected)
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
		mBuildModel.TransitionToBlueprintMode(sLotId, isBuyMode: false);
	}

	private void OnTerrainPaintTabSelect(TabControl oldTab, TabControl newTab)
	{
		if (mTerrainPaintTypesWindow.Visible)
		{
			switch ((ControlID)newTab.ID)
			{
			case ControlID.TerrainPaintTab1:
				mTerrainTypeFilter = TerrainBrushSort.Grass;
				break;
			case ControlID.TerrainPaintTab2:
				mTerrainTypeFilter = TerrainBrushSort.Flowers;
				break;
			case ControlID.TerrainPaintTab3:
				mTerrainTypeFilter = TerrainBrushSort.Stones_Pavers;
				break;
			case ControlID.TerrainPaintTab4:
				mTerrainTypeFilter = TerrainBrushSort.Dirt_Sand;
				break;
			case ControlID.TerrainPaintTab5:
				mTerrainTypeFilter = TerrainBrushSort.Misc;
				break;
			case ControlID.TerrainPaintTab6:
				mTerrainTypeFilter = TerrainBrushSort.Undefined;
				break;
			}
			ToolState toolState = mToolState;
			if (!IsGenericToolState(toolState))
			{
				toolState = ToolState.Paint;
			}
			ResetToolState(ToolState.Paint);
			SetToolState(toolState);
			if (mCurrCatalogGrid != null)
			{
				mCurrCatalogGrid.SelectedItem = -1;
			}
		}
	}

	private void SelectTerrainPaintTabSelect(TerrainBrushSort type, bool bResetToolState)
	{
		if (mTerrainPaintTabContainer == null)
		{
			return;
		}
		uint num = 0u;
		switch (type)
		{
		case TerrainBrushSort.Grass:
			num = 906u;
			break;
		case TerrainBrushSort.Flowers:
			num = 907u;
			break;
		case TerrainBrushSort.Stones_Pavers:
			num = 908u;
			break;
		case TerrainBrushSort.Dirt_Sand:
			num = 909u;
			break;
		case TerrainBrushSort.Misc:
			num = 910u;
			break;
		case TerrainBrushSort.Undefined:
			num = 911u;
			break;
		}
		if (num == 0)
		{
			return;
		}
		TabControl tabByID = GetTabByID(mTerrainPaintTabContainer, num);
		if (!(tabByID != null))
		{
			return;
		}
		mTerrainTypeFilter = type;
		mTerrainPaintTabContainer.SelectTab(tabByID);
		if (bResetToolState)
		{
			ToolState toolState = mToolState;
			if (!IsGenericToolState(toolState))
			{
				toolState = ToolState.Paint;
			}
			ResetToolState(ToolState.Paint);
			SetToolState(toolState);
			if (mCurrCatalogGrid != null)
			{
				mCurrCatalogGrid.SelectedItem = -1;
			}
		}
	}

	private void OnConstructionTabSelect(TabControl oldTab, TabControl newTab)
	{
		if (mConstructionCatalogWindow.Visible)
		{
			switch ((ControlID)newTab.ID)
			{
			case ControlID.ConstructionWindowsTab:
				mConstructionFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryWindow;
				break;
			case ControlID.ConstructionDoorsTab:
				mConstructionFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryDoor;
				break;
			case ControlID.ConstructionColumnsTab:
				mConstructionFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryColumn;
				break;
			case ControlID.ConstructionArchesTab:
				mConstructionFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryArch;
				break;
			case ControlID.ConstructionFireplacesTab:
				mConstructionFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryFireplace;
				break;
			}
			UpdateConstructionPanelLayout();
			ToolState toolState = mToolState;
			if (!IsGenericToolState(toolState))
			{
				toolState = ToolState.Hand;
			}
			ResetToolState(ToolState.Object);
			SetToolState(toolState);
			if (mCurrCatalogGrid != null)
			{
				mCurrCatalogGrid.SelectedItem = -1;
			}
		}
	}

	private void UpdateConstructionPanelLayout()
	{
		if (mConstructionCatalogColumnSizePanel != null)
		{
			if (mConstructionFilter == BuildBuyProduct.eBuildCategory.kBuildCategoryColumn)
			{
				mConstructionCatalogColumnSizePanel.Visible = true;
				Vector2 bottomRight = mConstructionCatalogColumnSizePanel.Area.BottomRight;
				Rect area = mConstructionCatalogGrid.Area;
				Vector2 topLeft = area.TopLeft;
				topLeft.x = bottomRight.x;
				mConstructionCatalogGrid.Area = new Rect(topLeft, area.BottomRight);
			}
			else
			{
				mConstructionCatalogColumnSizePanel.Visible = false;
				Rect area2 = mConstructionCatalogGrid.Area;
				mConstructionCatalogGrid.Area = new Rect(mConstructionCatalogGridInitialTopLeft, area2.BottomRight);
			}
		}
	}

	private void SelectConstructionTabSelect(BuildBuyProduct.eBuildCategory type, bool bResetToolState)
	{
		if (mConstructionCatalogTabContainer == null)
		{
			return;
		}
		uint num = 0u;
		switch (type)
		{
		case BuildBuyProduct.eBuildCategory.kBuildCategoryWindow:
			num = 14593u;
			break;
		case BuildBuyProduct.eBuildCategory.kBuildCategoryDoor:
			num = 14594u;
			break;
		case BuildBuyProduct.eBuildCategory.kBuildCategoryColumn:
			num = 14595u;
			break;
		case BuildBuyProduct.eBuildCategory.kBuildCategoryArch:
			num = 14596u;
			break;
		case BuildBuyProduct.eBuildCategory.kBuildCategoryFireplace:
			num = 14597u;
			break;
		}
		UpdateConstructionPanelLayout();
		if (num == 0)
		{
			return;
		}
		TabControl tabByID = GetTabByID(mConstructionCatalogTabContainer, num);
		if (!(tabByID != null))
		{
			return;
		}
		mConstructionFilter = type;
		mConstructionCatalogTabContainer.SelectTab(tabByID);
		if (bResetToolState)
		{
			ToolState toolState = mToolState;
			if (!IsGenericToolState(toolState))
			{
				toolState = ToolState.Hand;
			}
			ResetToolState(ToolState.Object);
			SetToolState(toolState);
			if (mCurrCatalogGrid != null)
			{
				mCurrCatalogGrid.SelectedItem = -1;
			}
		}
	}

	private void OnGardeningTabSelect(TabControl oldTab, TabControl newTab)
	{
		if (mGardeningCatalogWindow.Visible)
		{
			switch ((ControlID)newTab.ID)
			{
			case ControlID.GardeningFlowersTab:
				mGardeningFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryFlower;
				break;
			case ControlID.GardeningShrubsTab:
				mGardeningFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryShrub;
				break;
			case ControlID.GardeningTreesTab:
				mGardeningFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryTree;
				break;
			case ControlID.GardeningRocksTab:
				mGardeningFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryRock;
				break;
			}
			ToolState toolState = mToolState;
			if (!IsGenericToolState(toolState))
			{
				toolState = ToolState.Hand;
			}
			ResetToolState(ToolState.Object);
			SetToolState(toolState);
			if (mCurrCatalogGrid != null)
			{
				mCurrCatalogGrid.SelectedItem = -1;
			}
		}
	}

	private void SelectGardeningTab(BuildBuyProduct.eBuildCategory type, bool bResetToolState)
	{
		if (mGardeningCatalogTabContainer == null)
		{
			return;
		}
		uint num = 0u;
		switch (type)
		{
		case BuildBuyProduct.eBuildCategory.kBuildCategoryFlower:
			num = 14849u;
			break;
		case BuildBuyProduct.eBuildCategory.kBuildCategoryShrub:
			num = 14850u;
			break;
		case BuildBuyProduct.eBuildCategory.kBuildCategoryTree:
			num = 14851u;
			break;
		case BuildBuyProduct.eBuildCategory.kBuildCategoryRock:
			num = 14852u;
			break;
		}
		if (num == 0)
		{
			return;
		}
		TabControl tabByID = GetTabByID(mGardeningCatalogTabContainer, num);
		if (!(tabByID != null))
		{
			return;
		}
		mGardeningFilter = type;
		mGardeningCatalogTabContainer.SelectTab(tabByID);
		if (bResetToolState)
		{
			ToolState toolState = mToolState;
			if (!IsGenericToolState(toolState))
			{
				toolState = ToolState.Hand;
			}
			ResetToolState(ToolState.Object);
			SetToolState(toolState);
			if (mCurrCatalogGrid != null)
			{
				mCurrCatalogGrid.SelectedItem = -1;
			}
		}
	}

	private void OnGenericTabSelect(TabControl oldTab, TabControl newTab)
	{
		if (!mGenericCatalogWindow.Visible)
		{
			return;
		}
		switch ((ControlID)newTab.ID)
		{
		case ControlID.GenericBuildingsTab:
			mCommunityFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryRabbitHole;
			break;
		case ControlID.GenericFacadesTab:
			mCommunityFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryShell;
			break;
		case ControlID.GenericMiscTab:
			mCommunityFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryMiscObject;
			break;
		case ControlID.GenericResortTab:
			mCommunityFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryResortObjects;
			break;
		case ControlID.GenericAllTab:
			if (mBuildModel.IsResort(sLotId))
			{
				mCommunityFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryAllButBlueprintsAndBuildings;
			}
			else
			{
				mCommunityFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryAllButBlueprintsAndResorts;
			}
			break;
		}
		ToolState toolState = mToolState;
		if (!IsGenericToolState(toolState))
		{
			toolState = ToolState.Hand;
		}
		ResetToolState(ToolState.Object);
		SetToolState(toolState);
		if (mCurrCatalogGrid != null)
		{
			mCurrCatalogGrid.SelectedItem = -1;
		}
	}

	private void SelectGenericTabSelect(BuildBuyProduct.eBuildCategory type, bool bResetToolState)
	{
		if (mGenericCatalogTabContainer == null)
		{
			return;
		}
		uint num = 0u;
		switch (type)
		{
		case BuildBuyProduct.eBuildCategory.kBuildCategoryRabbitHole:
			num = 13569u;
			break;
		case BuildBuyProduct.eBuildCategory.kBuildCategoryShell:
			num = 13570u;
			break;
		case BuildBuyProduct.eBuildCategory.kBuildCategoryMiscObject:
			num = 13571u;
			break;
		case BuildBuyProduct.eBuildCategory.kBuildCategoryAllButBlueprintsAndResorts:
		case BuildBuyProduct.eBuildCategory.kBuildCategoryAllButBlueprintsAndBuildings:
			num = 13572u;
			break;
		case BuildBuyProduct.eBuildCategory.kBuildCategoryResortObjects:
			num = 13573u;
			break;
		}
		if (num == 0)
		{
			return;
		}
		TabControl tabByID = GetTabByID(mGenericCatalogTabContainer, num);
		if (!(tabByID != null))
		{
			return;
		}
		mCommunityFilter = type;
		mGenericCatalogTabContainer.SelectTab(tabByID);
		if (bResetToolState)
		{
			ToolState toolState = mToolState;
			if (!IsGenericToolState(toolState))
			{
				toolState = ToolState.Hand;
			}
			ResetToolState(ToolState.Object);
			SetToolState(toolState);
			if (mCurrCatalogGrid != null)
			{
				mCurrCatalogGrid.SelectedItem = -1;
			}
		}
	}

	private void OnUndoRedoStateChange(object sender, EventArgs eventArgs)
	{
		World.UndoRedoStateChangeEventArgs e = eventArgs as World.UndoRedoStateChangeEventArgs;
		if (CASCompositorController.Instance.DesignModeToolActive)
		{
			mCatalogPuckUndoButton.Enabled = CASCompositorController.Instance.Undoable;
			mCatalogPuckRedoButton.Enabled = CASCompositorController.Instance.Redoable;
		}
		else
		{
			if (e != null)
			{
				mCatalogPuckUndoButton.Enabled = e.UndoListLen != 0;
				mCatalogPuckRedoButton.Enabled = e.RedoListLen != 0;
			}
			mTotalValueText.Caption = UIUtils.FormatMoney(World.GetLotWorth(sLotId));
			mUnfurnishedValueText.Caption = UIUtils.FormatMoney(World.GetUnfurnishedLotWorth(sLotId));
		}
		UpdatePagodaSlider();
	}

	private void OnLotEditZonesChanged(object sender, World.OnLotEditZonesChangedEventArgs args)
	{
		if (args != null && sLotId == args.LotId)
		{
			mTotalValueText.Caption = UIUtils.FormatMoney(World.GetLotWorth(sLotId));
			mUnfurnishedValueText.Caption = UIUtils.FormatMoney(World.GetUnfurnishedLotWorth(sLotId));
			UpdateRoofUI();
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
		bool flag = false;
		switch (e.ToolID)
		{
		case 0:
		{
			Button button26 = GetChildByID(4098u, recursive: true) as Button;
			if (button26 != null)
			{
				OnToolSelectionPuckButtonClick(button26, null);
			}
			if (mWallCreateWallButton != null)
			{
				mWallCreateWallButton.Selected = true;
				OnWallCreateWallClick(mWallCreateWallButton, null);
			}
			break;
		}
		case 8:
		{
			Button button27 = GetChildByID(4111u, recursive: true) as Button;
			if (button27 != null)
			{
				OnToolSelectionPuckButtonClick(button27, null);
			}
			BuildBuyProduct product9 = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Fence, e.Arg1);
			if (product9 != null)
			{
				SelectCatalogGridItem(mCurrentCatalogGrid, product9, bProcessChange: true);
			}
			break;
		}
		case 1:
		{
			flag = true;
			Button button4 = GetChildByID(4099u, recursive: true) as Button;
			if (button4 != null)
			{
				OnToolSelectionPuckButtonClick(button4, null);
			}
			BuildBuyProduct product3 = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Wallpaper, e.Arg1);
			if (product3 != null)
			{
				BuildBuyPreset buildBuyPreset = product3.PresetMatchingString(e.Arg4, bAllowApproxMatch: true);
				if (buildBuyPreset != null)
				{
					SelectWallCreateTab((BuildBuyProduct.eWallPatternSubsort)buildBuyPreset.Subsort, bResetToolState: false);
					SelectCatalogGridItem(mCurrentCatalogGrid, buildBuyPreset, bProcessChange: true);
				}
			}
			break;
		}
		case 2:
		{
			flag = true;
			Button button7 = GetChildByID(4114u, recursive: true) as Button;
			if (button7 != null)
			{
				OnToolSelectionPuckButtonClick(button7, null);
			}
			BuildBuyProduct product6 = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.FloorPattern, e.Arg1);
			if (product6 != null)
			{
				BuildBuyPreset buildBuyPreset2 = product6.PresetMatchingString(e.Arg4, bAllowApproxMatch: true);
				if (buildBuyPreset2 != null)
				{
					SelectFloorCreateTab((BuildBuyProduct.eFloorPatternSubsort)buildBuyPreset2.Subsort, bResetToolState: false);
					SelectCatalogGridItem(mCurrentCatalogGrid, buildBuyPreset2, bProcessChange: true);
				}
			}
			break;
		}
		case 3:
		{
			Button button6 = GetChildByID(4100u, recursive: true) as Button;
			if (button6 != null)
			{
				OnToolSelectionPuckButtonClick(button6, null);
			}
			BuildBuyProduct product5 = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.DeckFoundation, e.Arg1);
			if (product5 != null)
			{
				SelectCatalogGridItem(mCurrentCatalogGrid, product5, bProcessChange: true);
			}
			break;
		}
		case 26:
		{
			Button button3 = GetChildByID(4118u, recursive: true) as Button;
			if (button3 != null)
			{
				OnToolSelectionPuckButtonClick(button3, null);
			}
			ResetToolState(ToolState.Create);
			break;
		}
		case 4:
		{
			BuildBuyProduct product7 = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Object, e.Arg1);
			if (!(product7 != null))
			{
				break;
			}
			uint buyCategoryFlags = product7.BuyCategoryFlags;
			if ((product7.RoomTypeFlags & 0x200) == 0 && buyCategoryFlags != 0 && buyCategoryFlags != 1073741824 && buyCategoryFlags != 2147483648u)
			{
				SetToolState(ToolState.Unknown);
				mBuildModel.TransitionToBuyMode(sLotId, eventArgs);
				break;
			}
			bool flag2 = false;
			uint buildCategoryFlags = product7.BuildCategoryFlags;
			if ((buildCategoryFlags & 2) != 0)
			{
				Button button8 = GetChildByID(4101u, recursive: true) as Button;
				if (button8 != null)
				{
					OnToolSelectionPuckButtonClick(button8, null);
				}
			}
			else if ((buildCategoryFlags & 4) != 0)
			{
				Button button9 = GetChildByID(4116u, recursive: true) as Button;
				if (button9 != null)
				{
					OnToolSelectionPuckButtonClick(button9, null);
				}
			}
			else if ((buildCategoryFlags & 8) != 0)
			{
				Button button10 = GetChildByID(4112u, recursive: true) as Button;
				if (button10 != null)
				{
					OnToolSelectionPuckButtonClick(button10, null);
				}
			}
			else if ((buildCategoryFlags & 0x10) != 0)
			{
				flag2 = true;
				Button button11 = GetChildByID(4103u, recursive: true) as Button;
				if (button11 != null)
				{
					OnToolSelectionPuckButtonClick(button11, null);
				}
			}
			else if ((buildCategoryFlags & 0x40) != 0)
			{
				Button button12 = GetChildByID(4096u, recursive: true) as Button;
				if (button12 != null)
				{
					OnToolSelectionPuckButtonClick(button12, null);
				}
			}
			else if ((buildCategoryFlags & 0x100) != 0)
			{
				Button button13 = GetChildByID(4117u, recursive: true) as Button;
				if (button13 != null)
				{
					OnToolSelectionPuckButtonClick(button13, null);
				}
			}
			else if ((buildCategoryFlags & 0x200) != 0)
			{
				Button button14 = GetChildByID(4106u, recursive: true) as Button;
				if (button14 != null)
				{
					OnToolSelectionPuckButtonClick(button14, null);
				}
			}
			else if ((buildCategoryFlags & 0x400) != 0)
			{
				Button button15 = GetChildByID(4108u, recursive: true) as Button;
				if (button15 != null)
				{
					OnToolSelectionPuckButtonClick(button15, null);
				}
			}
			else if ((buildCategoryFlags & 0x800) != 0)
			{
				Button button16 = GetChildByID(4097u, recursive: true) as Button;
				if (button16 != null)
				{
					OnToolSelectionPuckButtonClick(button16, null);
				}
			}
			else if ((buildCategoryFlags & 0x2000) != 0)
			{
				Button button17 = GetChildByID(4110u, recursive: true) as Button;
				if (button17 != null)
				{
					OnToolSelectionPuckButtonClick(button17, null);
				}
			}
			else if ((product7.RoomTypeFlags & 0x800) != 0)
			{
				mbEnteredThroughFountain = false;
				SetItemState(ItemState.PoolObjects);
				ShowMiddlePuck(bShow: true);
			}
			else if ((product7.RoomTypeFlags & 0x1000) != 0)
			{
				mbEnteredThroughFountain = true;
				SetItemState(ItemState.PoolObjects);
				ShowMiddlePuck(bShow: true);
			}
			else if ((buildCategoryFlags & 0x20) != 0)
			{
				mCommunityFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryRabbitHole;
				Button button18 = GetChildByID(4102u, recursive: true) as Button;
				if (button18 != null && button18.Visible)
				{
					OnToolSelectionPuckButtonClick(button18, null);
				}
			}
			else if ((buildCategoryFlags & 0x8000) != 0)
			{
				mCommunityFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryMiscObject;
				Button button19 = GetChildByID(4102u, recursive: true) as Button;
				if (button19 != null && button19.Visible)
				{
					OnToolSelectionPuckButtonClick(button19, null);
				}
			}
			else if ((buildCategoryFlags & 0x4000) != 0)
			{
				mCommunityFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryShell;
				Button button20 = GetChildByID(4102u, recursive: true) as Button;
				if (button20 != null && button20.Visible)
				{
					OnToolSelectionPuckButtonClick(button20, null);
				}
			}
			else if ((buildCategoryFlags & 0x10000) != 0)
			{
				mCommunityFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryElevator;
				Button button21 = GetChildByID(4104u, recursive: true) as Button;
				if (button21 != null)
				{
					OnToolSelectionPuckButtonClick(button21, null);
					OnCatalogElevatorsClick(mStairsCatalogElevatorsButton, null);
				}
			}
			else if ((buildCategoryFlags & 0x40000) != 0)
			{
				mCommunityFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryTubeElevators;
				Button button22 = GetChildByID(4104u, recursive: true) as Button;
				if (button22 != null)
				{
					OnToolSelectionPuckButtonClick(button22, null);
					OnCatalogElevatorsClick(mStairsCatalogElevatorsButton, null);
				}
			}
			else if ((buildCategoryFlags & 0x20000) != 0)
			{
				mCommunityFilter = BuildBuyProduct.eBuildCategory.kBuildCategorySpiralStairscase;
				Button button23 = GetChildByID(4104u, recursive: true) as Button;
				if (button23 != null)
				{
					OnToolSelectionPuckButtonClick(button23, null);
					mStairType = StairType.SpiralStair;
					OnCatalogStairsClick(mStairsCatalogStairsButton, null);
				}
			}
			else if ((buildCategoryFlags & 0x80000000u) != 0)
			{
				if (mBuildModel.IsResort(sLotId))
				{
					mCommunityFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryAllButBlueprintsAndBuildings;
				}
				else
				{
					mCommunityFilter = BuildBuyProduct.eBuildCategory.kBuildCategoryAllButBlueprintsAndResorts;
				}
				Button button24 = GetChildByID(4102u, recursive: true) as Button;
				if (button24 != null && button24.Visible)
				{
					OnToolSelectionPuckButtonClick(button24, null);
				}
			}
			if (flag2 && mColumnSizeSlider != null)
			{
				int numLevels = (int)product7.NumLevels;
				mColumnSizeSlider.Value = numLevels;
				SetColumnSizeText(numLevels);
				if (mItemState == ItemState.Construction && mConstructionFilter == BuildBuyProduct.eBuildCategory.kBuildCategoryColumn)
				{
					Tick += GridCleanupTick;
				}
			}
			SelectCatalogGridItem(mCurrentCatalogGrid, product7, bProcessChange: true);
			break;
		}
		case 16:
		{
			Button button2 = GetChildByID(4104u, recursive: true) as Button;
			mStairType = StairType.Stair;
			if (button2 != null)
			{
				OnToolSelectionPuckButtonClick(button2, null);
			}
			BuildBuyProduct product2 = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.ModularStairs, e.Arg1);
			if (product2 != null)
			{
				SelectCatalogGridItem(mCurrentCatalogGrid, product2, bProcessChange: true);
			}
			break;
		}
		case 17:
		{
			Button button25 = GetChildByID(4104u, recursive: true) as Button;
			if (button25 != null)
			{
				OnToolSelectionPuckButtonClick(button25, null);
				OnCatalogRailingsClick(mStairsCatalogRailingsButton, null);
			}
			BuildBuyProduct product8 = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.ModularRailings, e.Arg1);
			if (product8 != null)
			{
				SelectCatalogGridItem(mCurrentCatalogGrid, product8, bProcessChange: true);
			}
			break;
		}
		case 19:
		{
			Button button5 = GetChildByID(4096u, recursive: true) as Button;
			if (button5 != null)
			{
				OnToolSelectionPuckButtonClick(button5, null);
			}
			BuildBuyProduct product4 = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Fireplace, e.Arg1);
			if (product4 != null)
			{
				SelectCatalogGridItem(mCurrentCatalogGrid, product4, bProcessChange: true);
			}
			break;
		}
		case 30:
		{
			Button button = GetChildByID(4119u, recursive: true) as Button;
			if (button != null)
			{
				OnToolSelectionPuckButtonClick(button, null);
			}
			BuildBuyProduct product = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.HalfWall, e.Arg1);
			if (product != null)
			{
				SelectCatalogGridItem(mCurrentCatalogGrid, product, bProcessChange: true);
			}
			break;
		}
		}
		UserToolUtils.SetCurrentUserTool(e.ToolID, e.Arg1, e.Arg2, e.Arg3, e.Arg4, 1u);
		if (flag)
		{
			ResetToolState(mToolState);
		}
	}

	private int OnShowAssetNames(object[] param)
	{
		if (param.Length > 0 && param[0] is bool)
		{
			BuyController.sbShowDebugAssetNames = (bool)param[0];
		}
		return 1;
	}

	private void OnHandToolPickup(object sender, World.HandToolEventArgs eventArgs)
	{
	}

	private void OnHandToolEdit(object sender, World.HandToolEventArgs eventArgs)
	{
		_ = eventArgs.ObjectId != ObjectGuid.InvalidObjectGuid;
	}

	private void CancelCurrentTool()
	{
		CancelCurrentTool(shutdown: false);
	}

	private void CancelCurrentTool(bool shutdown)
	{
		if (CASCompositorController.Instance.DesignModeToolActive)
		{
			UserToolUtils.UserToolGeneric(11u, new ResourceKey(0uL, 0u, 0u));
			return;
		}
		BBCompositorManager.Instance.CompositorEnabled = false;
		ResetToolState(shutdown ? ToolState.Unknown : ToolState.Hand);
	}

	private void OnBuildBuyGenericEvent(object sender, UserToolUtils.BuildBuyGenericEventArgs eventArgs)
	{
		switch ((BuildBuyGenericCallbackFuncID)eventArgs.FuncID)
		{
		case BuildBuyGenericCallbackFuncID.kCallbackFuncIDToolCancelled:
		{
			bool shutdown = eventArgs.ToolID == 1;
			CancelCurrentTool(shutdown);
			break;
		}
		case BuildBuyGenericCallbackFuncID.kCallbackFuncIDUpdateAutoRoofUI:
			UpdateRoofUI();
			break;
		case BuildBuyGenericCallbackFuncID.kCallbackFuncIDCollectionsChanged:
			PopulateCollectionGrid();
			break;
		case BuildBuyGenericCallbackFuncID.kCallbackFuncIDCatalogLoaded:
		case BuildBuyGenericCallbackFuncID.kCallbackFuncIDSelectTool:
		case BuildBuyGenericCallbackFuncID.kCallbackFuncIDActiveLotChanged:
			break;
		}
	}

	private void UpdateRoofUI()
	{
		mAutoRoofProduct = mBuildModel.GetAutoRoofProduct();
		mbAutoRoofEnabled = mBuildModel.IsAutoRoofEnabled();
		mbAutoRoofActive = mBuildModel.IsAutoRoofActive();
		mbRoofChangesAllowed = mBuildModel.AreRoofChangesAllowed();
		mAutoRoofOffButton.Enabled = mAutoRoofProduct != null && !mAutoRoofProduct.IsPagodaRoof && mbAutoRoofEnabled && mbRoofChangesAllowed;
		mAutoRoofOnButton.Enabled = mAutoRoofOffButton.Enabled;
		mAutoRoofOnButton.Selected = mbAutoRoofActive;
		mAutoRoofOffButton.Selected = !mbAutoRoofActive;
		mRoofCatalogGrid.Grid.PickingDisabled = !mbRoofChangesAllowed;
		mRemoveAllRoofsButton.Enabled = mbRoofChangesAllowed;
		mRoofPitchSlider.Enabled = mbRoofChangesAllowed;
		RefreshRoofPitchButtonVisibility(null, null);
		UpdatePagodaSlider();
		if (mToolAssociatedWithCatalog == ToolMessageID.AutoRoof || mToolAssociatedWithCatalog == ToolMessageID.Roof)
		{
			if (mbAutoRoofActive && mAutoRoofOnButton.Enabled)
			{
				mToolAssociatedWithCatalog = ToolMessageID.AutoRoof;
			}
			else
			{
				mToolAssociatedWithCatalog = ToolMessageID.Roof;
			}
			if (mAutoRoofProduct != null)
			{
				mCurrentCatalogGrid.SelectedItem = -1;
				SelectCatalogGridItem(mCurrentCatalogGrid, mAutoRoofProduct, bProcessChange: false);
			}
		}
	}

	private void OnFundsChanged(int newFunds)
	{
		if (!mbNoCharge && mCurrentCatalogGrid != null && mCurrentCatalogGrid.Visible)
		{
			UpdateGridItemTint(mCurrentCatalogGrid, newFunds);
		}
	}

	private void UpdatePoolEnabled()
	{
		mToolSelectionPuckPoolsButton.Enabled = true;
		mToolSelectionPuckPoolsButton.TooltipText = Responder.Instance.LocalizationModel.LocalizeString("UI/Tooltip/Build/OutdoorStructures:Pool");
	}

	private void UpdateAutoRoofButtons()
	{
		mAutoRoofOffButton.Enabled = !mAutoRoofProduct.IsPagodaRoof && mbAutoRoofEnabled && mbRoofChangesAllowed;
		mAutoRoofOnButton.Enabled = mAutoRoofOffButton.Enabled;
		if (mAutoRoofOnButton.Enabled)
		{
			mAutoRoofOffButton.TooltipText = Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/Build/Roof:AutoOff");
			mAutoRoofOnButton.TooltipText = Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/Build/Roof:AutoOn");
		}
		else if (!mbRoofChangesAllowed)
		{
			mAutoRoofOffButton.TooltipText = Responder.Instance.LocalizationModel.LocalizeString("UI/Feedback/BuildBuy/Errors:ChangesToBuildingExteriorRestricted");
			mAutoRoofOnButton.TooltipText = mAutoRoofOffButton.TooltipText;
		}
		else
		{
			mAutoRoofOffButton.TooltipText = Responder.Instance.LocalizationModel.LocalizeString("UI/Feedback/BuildBuy/Errors:NoAutoroofForPagodaRoofs");
			mAutoRoofOnButton.TooltipText = mAutoRoofOffButton.TooltipText;
		}
	}

	private void UpdateElevatorButtonVisibility()
	{
		List<object> objectProductListFiltered = UserToolUtils.GetObjectProductListFiltered(uint.MaxValue, 65536u, ulong.MaxValue, ulong.MaxValue, ulong.MaxValue, 0uL, uint.MaxValue, 0u, 0u);
		if (mStairsCatalogElevatorsButton != null)
		{
			mStairsCatalogElevatorsButton.Visible = objectProductListFiltered.Count > 0;
		}
		if (mRailingsCatalogElevatorsButton != null)
		{
			mRailingsCatalogElevatorsButton.Visible = objectProductListFiltered.Count > 0;
		}
	}

	private void OnLotChanged(ulong newLotId)
	{
		UpdatePoolEnabled();
	}

	private void OnEnterFullEditMode()
	{
		mPreDesignZoom = CameraController.GetZoom();
		if (!mbCompositorActive)
		{
			mbCompositorActive = true;
			mCatalogPreviewController.ClearRandomPreset();
			if (mToolsPuckWin != null)
			{
				mToolsPuckWin.Visible = false;
			}
			if (mToolsPuckCAStyleBackgroundWin != null)
			{
				mToolsPuckCAStyleBackgroundWin.Visible = true;
			}
			if (mModePuckWin != null)
			{
				mbCompositorSaveModePuckVisibility = mModePuckWin.Visible;
				mModePuckWin.Visible = false;
			}
			if (mMiddlePuckWin != null)
			{
				mbCompositorSaveMiddlePuckVisibility = mMiddlePuckWin.Visible;
				mMiddlePuckWin.Visible = false;
			}
			mCatalogPuckUndoButton.Enabled = false;
			mCatalogPuckRedoButton.Enabled = false;
			mPuckController.LiveModeEnabled = false;
			mPuckController.BuildModeEnabled = false;
			mPuckController.BuyModeEnabled = false;
			BorderTreatmentsController.SetButtonEnabled(enabled: false);
			if (EnterDesignMode != null)
			{
				EnterDesignMode();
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
			if (mModePuckWin != null)
			{
				mModePuckWin.Visible = mbCompositorSaveModePuckVisibility;
			}
			if (mMiddlePuckWin != null)
			{
				mMiddlePuckWin.Visible = mbCompositorSaveMiddlePuckVisibility;
			}
			mPuckController.LiveModeEnabled = true;
			mPuckController.BuildModeEnabled = true;
			mPuckController.BuyModeEnabled = true;
			UserToolUtils.UserToolGeneric(502u, new ResourceKey(0uL, 0u, 0u));
			RebuildCatalog();
			BorderTreatmentsController.SetButtonEnabled(enabled: true);
			if (ExitDesignMode != null)
			{
				ExitDesignMode();
			}
		}
		CameraController.RequestLerpToZoomAndRotation(mPreDesignZoom, CameraController.GetPitchDegrees(), CameraController.GetYawDegrees(), 1f);
		BBCompositorManager.Instance.CompositorEnabled = false;
		ResetToolState(ToolState.Design);
		UserToolUtils.UserToolGeneric(4u, new ResourceKey(0uL, 0u, 0u));
		OnDesignClick(null, null);
		UserToolUtils.UserToolGeneric(11u, new ResourceKey(0uL, 0u, 0u));
		UIManager.GetSceneWindow().StartForwardingEventsToUserTools();
	}

	private void OnCameraControllerSwitch(CameraControllerType type)
	{
		if (type == CameraControllerType.Video)
		{
			if (Visible)
			{
				Hide();
			}
		}
		else if (!Visible)
		{
			Show();
		}
	}

	private void SetColumnSizeText(int columnSize)
	{
		if (mColumnSizeText != null)
		{
			string text = Responder.Instance.LocalizationModel.LocalizeString("UI/Caption/BuildBuy/BuildCatalog:ColumnSize");
			text += " ";
			text += EAText.GetNumberString(columnSize);
			mColumnSizeText.Caption = text;
		}
	}

	private void OnStoreTNSItemSelected(IFeaturedStoreItem item)
	{
		mBuildModel.TransitionToBuyMode(sLotId, null);
		Simulator.AddObject(new OneShotFunctionTask(() =>
		{
			Responder.Instance.BuildModel.OnStoreTNSItemSelected(item);
		}));
	}

	private bool SetItemStateNoUpdateTools(ItemState state)
	{
		if (mItemState != state || IsGenericToolState(mToolState) || state == ItemState.Collections)
		{
			if (mCurrentToolsWindow != null)
			{
				mCurrentToolsWindow.Visible = false;
				mCurrentToolsWindow = null;
			}
			if (mItemState != ItemState.Unknown && !IsGenericToolState(mToolState))
			{
				mItemToolStates[(int)mItemState] = mToolState;
			}
			mItemState = state;
			mToolState = ToolState.Unknown;
			ControlID controlID = ControlID.Unknown;
			switch (state)
			{
			case ItemState.Foundation:
				mDeckType = (mFoundationCatalogSquareButton.Selected ? DeckType.Foundation : DeckType.DiagonalFoundation);
				break;
			case ItemState.Deck:
				mDeckType = DeckType.Deck;
				break;
			case ItemState.Pool:
				mDeckType = (mbEnteredThroughFountain ? DeckType.Fountain : DeckType.Pool);
				mCurrentToolsWindow = mPoolsCatalogWindow;
				controlID = (mbEnteredThroughFountain ? ControlID.ToolSelectionPuckFountainButton : ControlID.ToolSelectionPuckPoolsButton);
				break;
			case ItemState.Land:
				mCurrentToolsWindow = mTerrainSculptToolsWindow;
				controlID = ControlID.ToolSelectionPuckTerrainSculptButton;
				break;
			case ItemState.GroundCover:
				mCurrentToolsWindow = mTerrainPaintToolsWindow;
				controlID = ControlID.ToolSelectionPuckTerrainPaintButton;
				break;
			case ItemState.Basement:
				mBasementType = ((!mBasementCatalogSquareButton.Selected) ? BasementType.ShapeDiamond : BasementType.ShapeRectangle);
				break;
			}
			if (controlID != ControlID.Unknown)
			{
				Button button = GetChildByID((uint)controlID, recursive: true) as Button;
				if (button != null)
				{
					button.Selected = true;
				}
			}
			if (mCurrentToolsWindow != null)
			{
				mCurrentToolsWindow.Visible = true;
			}
			return true;
		}
		return false;
	}

	private void SetItemState(ItemState state)
	{
		if (SetItemStateNoUpdateTools(state))
		{
			ToolState toolState = ((mItemState != ItemState.Unknown) ? mItemToolStates[(int)mItemState] : ToolState.Unknown);
			SetToolState(toolState);
		}
		World.PostTelemetryEvent(World.TelemetryEventID.kBuildModePanel, (int)state, 0);
	}

	private void SetBrushToolState(ToolState state)
	{
		switch (state)
		{
		case ToolState.Paint:
		case ToolState.Erase:
		case ToolState.Raise:
		case ToolState.Lower:
		case ToolState.Water:
		case ToolState.Smoothen:
			mBrushSizeSelectorState = state;
			break;
		case ToolState.Level:
			break;
		}
	}

	private void SetToolState(ToolState state)
	{
		if (mToolState == state)
		{
			return;
		}
		if (state != ToolState.Design)
		{
			BBCompositorManager.Instance.CompositorEnabled = false;
		}
		else
		{
			BBCompositorManager.Instance.CompositorEnabled = true;
		}
		if (IsGenericToolState(state) && mItemState != ItemState.Unknown && mToolState != ToolState.Unknown && !IsGenericToolState(mToolState))
		{
			mItemToolStates[(int)mItemState] = mToolState;
		}
		ItemGrid itemGrid = null;
		ExpandableCatalogGrid expandableCatalogGrid = null;
		UserToolUtils.BuildBuyProductType productType = UserToolUtils.BuildBuyProductType.Invalid;
		ToolMessageID toolID = ToolMessageID.Object;
		int productIndex = 0;
		if (!IsGenericToolState(state) && mCurrentCatalogWindow != null)
		{
			mCurrentCatalogWindow.Visible = false;
			mCurrentCatalogWindow = null;
			mCurrentCatalogTabContainer = null;
		}
		mToolState = state;
		SetBrushToolState(state);
		mControlSelection = ControlID.Unknown;
		mCatalogHandToolButton.Selected = mToolState == ToolState.Hand;
		mCatalogEyeDropperToolButton.Selected = mToolState == ToolState.Eyedropper;
		mCatalogDesignToolButton.Selected = mToolState == ToolState.Design;
		mCatalogPuckSellButton.Selected = mToolState == ToolState.SledgeHammer;
		if (mRoofPitchButton != null)
		{
			mRoofPitchButton.Selected = mToolState == ToolState.RoofPitchTool;
		}
		if (mWallCreateWallButton != null)
		{
			mWallCreateWallButton.Selected = mToolState == ToolState.WallTool && (mWallToolState == WallToolState.Panel || mWallToolState == WallToolState.Wall);
		}
		if (mWallCreateRoomButton != null)
		{
			mWallCreateRoomButton.Selected = mToolState == ToolState.WallTool && mWallToolState == WallToolState.Room;
		}
		if (mHalfWallCreateHalfWallButton != null)
		{
			mHalfWallCreateHalfWallButton.Selected = mItemState == ItemState.HalfWall;
		}
		if (mWallCreateDiagonalRoomButton != null)
		{
			mWallCreateDiagonalRoomButton.Selected = mToolState == ToolState.WallTool && mWallToolState == WallToolState.Diagonal;
		}
		if (mTerrainFlattenLotButton != null)
		{
			mTerrainFlattenLotButton.Selected = mToolState == ToolState.Flatten;
		}
		if (mTerrainLevelButton != null)
		{
			mTerrainLevelButton.Selected = mToolState == ToolState.Level;
		}
		if (mFountainCatalogToolButton != null)
		{
			mFountainCatalogToolButton.Selected = mItemState == ItemState.Pool;
		}
		if (mPoolsCatalogToolButton != null)
		{
			mPoolsCatalogToolButton.Selected = mItemState == ItemState.Pool;
		}
		if (mCurvedAdjustableFountainButton != null)
		{
			mCurvedAdjustableFountainButton.Selected = mItemState == ItemState.CurvedPoolAdjustable;
		}
		if (mPoolsCurvedAdjustableButton != null)
		{
			mPoolsCurvedAdjustableButton.Selected = mItemState == ItemState.CurvedPoolAdjustable;
		}
		switch (mToolState)
		{
		case ToolState.Design:
			toolID = ToolMessageID.ObjDesignMode;
			break;
		case ToolState.SledgeHammer:
			toolID = ToolMessageID.Sledgehammer;
			break;
		case ToolState.Eyedropper:
			toolID = ToolMessageID.EyeDropper;
			break;
		case ToolState.PoolTool:
			toolID = ToolMessageID.DeckFoundation;
			break;
		case ToolState.WallTool:
			toolID = ToolMessageID.Wall;
			break;
		case ToolState.Flatten:
			toolID = ToolMessageID.FlattenLot;
			break;
		case ToolState.Level:
			toolID = ToolMessageID.LevelRect;
			break;
		case ToolState.RoofPitchTool:
			toolID = ToolMessageID.RoofPitch;
			break;
		case ToolState.CurvedPool:
			toolID = ToolMessageID.CurvedPool;
			break;
		}
		switch (mItemState)
		{
		case ItemState.Wall:
			mCurrentCatalogWindow = mWallCreateTypesWindow;
			mCurrentCatalogTabContainer = null;
			mControlSelection = ControlID.ToolSelectionPuckWallsButton;
			productType = UserToolUtils.BuildBuyProductType.Wall;
			itemGrid = null;
			expandableCatalogGrid = null;
			productIndex = 4;
			switch (mToolState)
			{
			case ToolState.Edit:
				toolID = ToolMessageID.ObjDesignMode;
				break;
			case ToolState.Paint:
				toolID = ToolMessageID.Wallpaper;
				break;
			}
			UpdateWallCreateButtonState();
			mCatalogPreviewController.CloseCalatogPreviewAndStopDesigning();
			break;
		case ItemState.WallPaint:
			mCurrentCatalogWindow = mWallCreateAndPaintWindow;
			mCurrentCatalogTabContainer = mWallPaintTabContainer;
			mControlSelection = ControlID.ToolSelectionPuckWallsButton;
			productType = UserToolUtils.BuildBuyProductType.Wallpaper;
			expandableCatalogGrid = mWallPaintCatalogGrid;
			itemGrid = mWallPaintCatalogGrid.Grid;
			itemGrid.Tag = mWallPaintCustomContentButton;
			switch (mToolState)
			{
			case ToolState.Edit:
				toolID = ToolMessageID.ObjDesignMode;
				break;
			case ToolState.Paint:
				toolID = ToolMessageID.Wallpaper;
				break;
			}
			UpdateWallCreateButtonState();
			mCatalogPreviewController.CloseCalatogPreviewAndStopDesigning();
			break;
		case ItemState.Floor:
			mCurrentCatalogWindow = mFloorPaintTypesWindow;
			mCurrentCatalogTabContainer = mFloorPaintTabContainer;
			mControlSelection = ControlID.ToolSelectionPuckFloorsButton;
			expandableCatalogGrid = mFloorPaintCatalogGrid;
			itemGrid = mFloorPaintCatalogGrid.Grid;
			itemGrid.Tag = mFloorPaintCustomContentButton;
			productType = UserToolUtils.BuildBuyProductType.FloorPattern;
			switch (mToolState)
			{
			case ToolState.Create:
			case ToolState.Paint:
				toolID = ToolMessageID.FloorPattern;
				break;
			}
			mCatalogPreviewController.CloseCalatogPreviewAndStopDesigning();
			break;
		case ItemState.Foundation:
			mCurrentCatalogWindow = mFoundationCatalogWindow;
			mCurrentCatalogTabContainer = null;
			mControlSelection = ControlID.ToolSelectionPuckFoundationsButton;
			expandableCatalogGrid = mFoundationCatalogGrid;
			itemGrid = mFoundationCatalogGrid.Grid;
			itemGrid.Tag = mFoundationCustomContentButton;
			productType = UserToolUtils.BuildBuyProductType.DeckFoundation;
			switch (mToolState)
			{
			case ToolState.Create:
			case ToolState.Paint:
				toolID = ToolMessageID.DeckFoundation;
				break;
			}
			break;
		case ItemState.Basement:
			mCurrentCatalogWindow = mBasementCatalogWindow;
			mCurrentCatalogTabContainer = null;
			mControlSelection = ControlID.ToolSelectionPuckBasementButton;
			productType = UserToolUtils.BuildBuyProductType.Basement;
			itemGrid = null;
			if (mToolState == ToolState.Create)
			{
				toolID = ToolMessageID.Basement;
			}
			break;
		case ItemState.Stairs:
			mCurrentCatalogWindow = mStairsCatalogWindow;
			mCurrentCatalogTabContainer = null;
			mControlSelection = ControlID.StairsCatalogStairsButton;
			expandableCatalogGrid = mStairsCatalogGrid;
			itemGrid = mStairsCatalogGrid.Grid;
			itemGrid.Tag = mStairsCustomContentButton;
			if (mToolState == ToolState.Create)
			{
				toolID = ToolMessageID.ModularStairs;
			}
			productType = UserToolUtils.BuildBuyProductType.ModularStairs;
			mCatalogPreviewController.CloseCalatogPreviewAndStopDesigning();
			break;
		case ItemState.SpiralStairscase:
		{
			mCurrentCatalogWindow = mStairsCatalogWindow;
			mCurrentCatalogTabContainer = null;
			mControlSelection = ControlID.StairsCatalogStairsButton;
			expandableCatalogGrid = mStairsCatalogGrid;
			itemGrid = mStairsCatalogGrid.Grid;
			itemGrid.Tag = mStairsCustomContentButton;
			productType = UserToolUtils.BuildBuyProductType.Object;
			ToolState toolState3 = mToolState;
			if (toolState3 == ToolState.Object)
			{
				toolID = ToolMessageID.Object;
			}
			mCatalogPreviewController.CloseCalatogPreviewAndStopDesigning();
			break;
		}
		case ItemState.Railing:
			mCurrentCatalogWindow = mRailingsCatalogWindow;
			mCurrentCatalogTabContainer = null;
			mControlSelection = ControlID.RailingsCatalogRailingsButton;
			productType = UserToolUtils.BuildBuyProductType.ModularRailings;
			expandableCatalogGrid = mRailingsCatalogGrid;
			itemGrid = mRailingsCatalogGrid.Grid;
			itemGrid.Tag = mRailingsCustomContentButton;
			if (mToolState == ToolState.Create)
			{
				toolID = ToolMessageID.ModularRailings;
			}
			mCatalogPreviewController.CloseCalatogPreviewAndStopDesigning();
			break;
		case ItemState.Fence:
			mCurrentCatalogTabContainer = null;
			mControlSelection = ControlID.ToolSelectionPuckFencesButton;
			if (mFenceCreateType == FenceCreateType.Fences)
			{
				mCurrentCatalogWindow = mFenceCatalogWindow;
				expandableCatalogGrid = mFenceCatalogGrid;
				itemGrid = mFenceCatalogGrid.Grid;
				itemGrid.Tag = mFenceCustomContentButton;
				productType = UserToolUtils.BuildBuyProductType.Fence;
				if (mToolState == ToolState.Create)
				{
					toolID = ToolMessageID.Fence;
				}
				mCatalogPreviewController.CloseCalatogPreviewAndStopDesigning();
			}
			else if (mFenceCreateType == FenceCreateType.Gates)
			{
				mCurrentCatalogWindow = mGatesCatalogWindow;
				expandableCatalogGrid = mGatesCatalogGrid;
				itemGrid = mGatesCatalogGrid.Grid;
				itemGrid.Tag = mGatesCustomContentButton;
				productType = UserToolUtils.BuildBuyProductType.Object;
				ToolState toolState2 = mToolState;
				if (toolState2 == ToolState.Object)
				{
					toolID = ToolMessageID.Object;
				}
			}
			break;
		case ItemState.Deck:
			mCurrentCatalogWindow = mGenericCatalogWindow;
			mCurrentCatalogTabContainer = null;
			mControlSelection = ControlID.ToolSelectionPuckFoundationsButton;
			expandableCatalogGrid = mGenericCatalogGrid;
			itemGrid = mGenericCatalogGrid.Grid;
			itemGrid.Tag = mGenericCustomContentButton;
			productType = UserToolUtils.BuildBuyProductType.DeckFoundation;
			switch (mToolState)
			{
			case ToolState.Create:
			case ToolState.Paint:
				toolID = ToolMessageID.DeckFoundation;
				break;
			}
			break;
		case ItemState.Pool:
			mCurrentCatalogWindow = mPoolsCatalogWindow;
			mCurrentCatalogTabContainer = null;
			mControlSelection = (mbEnteredThroughFountain ? ControlID.ToolSelectionPuckFountainButton : ControlID.ToolSelectionPuckPoolsButton);
			itemGrid = null;
			mPoolsMiddleWindow.Visible = false;
			mPoolsCurvedAdjustableWindow.Visible = false;
			mPoolsRightMiddleExpanded.Visible = false;
			mPoolsLeftMiddleWindow.Visible = false;
			mPoolsRightMiddle.Visible = true;
			mPoolsLeftMiddleContracted.Visible = true;
			TogglePoolFountainButtonVisibility(!mbEnteredThroughFountain);
			mPoolsCatalogWindow.Area = new Rect(mPoolsCatalogWindow.Area.TopLeft.x, mPoolsCatalogWindow.Area.TopLeft.y, mPoolsCatalogWindow.Area.TopLeft.x + 168f, mPoolsCatalogWindow.Area.BottomRight.y);
			productType = UserToolUtils.BuildBuyProductType.Object;
			switch (mToolState)
			{
			case ToolState.Create:
				toolID = ToolMessageID.Object;
				break;
			case ToolState.Edit:
				mControlSelection = ControlID.StructureEditButton;
				toolID = ToolMessageID.ObjDesignMode;
				break;
			}
			break;
		case ItemState.PoolObjects:
			mCurrentCatalogWindow = mPoolObjectsCatalogWindow;
			mCurrentCatalogTabContainer = null;
			mControlSelection = (mbEnteredThroughFountain ? ControlID.ToolSelectionPuckFountainButton : ControlID.ToolSelectionPuckPoolsButton);
			expandableCatalogGrid = mPoolObjectsCatalogGrid;
			itemGrid = mPoolObjectsCatalogGrid.Grid;
			itemGrid.Tag = mPoolObjectsCustomContentButton;
			productType = UserToolUtils.BuildBuyProductType.Object;
			if (mToolState == ToolState.Create)
			{
				toolID = ToolMessageID.Object;
			}
			break;
		case ItemState.CurvedPoolAdjustable:
		{
			mCurrentCatalogWindow = mPoolsCatalogWindow;
			mCurrentCatalogTabContainer = null;
			mControlSelection = ControlID.ToolSelectionPuckPoolsButton;
			itemGrid = null;
			mPoolsMiddleWindow.Visible = true;
			mPoolsCurvedAdjustableWindow.Visible = true;
			mPoolsRightMiddleExpanded.Visible = true;
			mPoolsLeftMiddleWindow.Visible = true;
			mPoolsRightMiddle.Visible = false;
			mPoolsLeftMiddleContracted.Visible = false;
			mPoolsCatalogWindow.Area = new Rect(mPoolsCatalogWindow.Area.TopLeft.x, mPoolsCatalogWindow.Area.TopLeft.y, mPoolsCatalogWindow.Area.TopLeft.x + 132f + mPoolsCurvedAdjustableWindow.Area.Width, mPoolsCatalogWindow.Area.BottomRight.y);
			ToolState toolState = mToolState;
			if (toolState == ToolState.Create || toolState == ToolState.CurvedPool)
			{
				productType = (mbEnteredThroughFountain ? UserToolUtils.BuildBuyProductType.CurvedFountain : UserToolUtils.BuildBuyProductType.CurvedPool);
				toolID = ToolMessageID.CurvedPool;
			}
			else
			{
				productType = UserToolUtils.BuildBuyProductType.Invalid;
			}
			break;
		}
		case ItemState.Roof:
			mCurrentCatalogWindow = mRoofCatalogWindow;
			mCurrentCatalogTabContainer = mRoofCatalogTabContainer;
			mControlSelection = ControlID.ToolSelectionPuckRoofsButton;
			expandableCatalogGrid = mRoofCatalogGrid;
			itemGrid = mRoofCatalogGrid.Grid;
			itemGrid.Tag = mRoofCustomContentButton;
			switch (mToolState)
			{
			case ToolState.Create:
				productType = UserToolUtils.BuildBuyProductType.Roof;
				toolID = ((mbAutoRoofEnabled && mAutoRoofOnButton.Enabled) ? ToolMessageID.AutoRoof : ToolMessageID.Roof);
				break;
			case ToolState.Edit:
				mControlSelection = ControlID.StructureEditButton;
				toolID = ToolMessageID.ObjDesignMode;
				break;
			case ToolState.Paint:
				productType = UserToolUtils.BuildBuyProductType.RoofPattern;
				toolID = ToolMessageID.RoofPattern;
				break;
			}
			mCatalogPreviewController.CloseCalatogPreviewAndStopDesigning();
			break;
		case ItemState.Land:
			mCurrentCatalogWindow = mTerrainBrushesWindow;
			mCurrentCatalogTabContainer = null;
			UpdateTerrainToolsPanel(mToolState);
			switch (mToolState)
			{
			case ToolState.Raise:
				UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.TerrainBrushWidth, mTerrainBrushRadius, 0f, 0, 0);
				mControlSelection = ControlID.TerrainRaiseButton;
				toolID = ToolMessageID.SculptBrush;
				productType = UserToolUtils.BuildBuyProductType.SculptBrush;
				productIndex = 2 + (mSquareBrush ? 1 : 0);
				break;
			case ToolState.Lower:
				UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.TerrainBrushWidth, mTerrainBrushRadius, 0f, 0, 0);
				mControlSelection = ControlID.TerrainLowerButton;
				toolID = ToolMessageID.SculptBrush;
				productType = UserToolUtils.BuildBuyProductType.SculptBrush;
				productIndex = (mSquareBrush ? 1 : 0);
				break;
			case ToolState.Water:
				UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.TerrainBrushWidth, mTerrainBrushRadius, 0f, 0, 0);
				mControlSelection = ControlID.TerrainWaterButton;
				toolID = ToolMessageID.WaterBrush;
				productType = UserToolUtils.BuildBuyProductType.WaterBrush;
				productIndex = (mSquareBrush ? 1 : 0);
				break;
			case ToolState.Smoothen:
				UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.TerrainBrushWidth, mTerrainBrushRadius, 0f, 0, 0);
				mControlSelection = ControlID.TerrainSoftenTerrainButton;
				toolID = ToolMessageID.SculptBrush;
				productType = UserToolUtils.BuildBuyProductType.SculptBrush;
				productIndex = 4 + (mSquareBrush ? 1 : 0);
				break;
			case ToolState.Level:
				mControlSelection = ControlID.TerrainLevelButton;
				toolID = ToolMessageID.LevelRect;
				break;
			case ToolState.Flatten:
				mControlSelection = ControlID.TerrainFlattenLotButton;
				toolID = ToolMessageID.FlattenLot;
				break;
			}
			break;
		case ItemState.GroundCover:
			expandableCatalogGrid = mTerrainPaintCatalogGrid;
			itemGrid = mTerrainPaintCatalogGrid.Grid;
			itemGrid.Tag = mTerrainPaintCustomContentButton;
			mCurrentCatalogWindow = mTerrainPaintTypesWindow;
			mCurrentCatalogTabContainer = null;
			productType = UserToolUtils.BuildBuyProductType.PaintBrush;
			switch (mToolState)
			{
			case ToolState.Paint:
				mCurrentCatalogTabContainer = mTerrainPaintTabContainer;
				expandableCatalogGrid = mTerrainPaintCatalogGrid;
				itemGrid = mTerrainPaintCatalogGrid.Grid;
				if (mbChangeBrush)
				{
					mbChangeBrush = false;
				}
				else
				{
					mCatalogNeedsARefresh = true;
				}
				mControlSelection = ControlID.TerrainPaintButton;
				toolID = ToolMessageID.PaintBrush;
				mTerrainPaintBrushHolder.Visible = true;
				mTerrainPaintEraseWindow.Visible = false;
				break;
			case ToolState.Erase:
			{
				itemGrid = null;
				mControlSelection = ControlID.TerrainEraseButton;
				toolID = ToolMessageID.PaintBrush;
				mTerrainPaintBrushHolder.Visible = false;
				mTerrainPaintEraseWindow.Visible = true;
				Rect area = mTerrainPaintTypesWindow.Area;
				area.Width = mTerrainPaintEraseWindow.Area.Width;
				mTerrainPaintTypesWindow.Area = area;
				break;
			}
			}
			break;
		case ItemState.Construction:
			mCurrentCatalogWindow = mConstructionCatalogWindow;
			mCurrentCatalogTabContainer = mConstructionCatalogTabContainer;
			expandableCatalogGrid = mConstructionCatalogGrid;
			itemGrid = mConstructionCatalogGrid.Grid;
			itemGrid.Tag = mConstructionCustomContentButton;
			switch (mToolState)
			{
			case ToolState.Create:
			case ToolState.Hand:
			case ToolState.Object:
				toolID = ToolMessageID.Object;
				productType = UserToolUtils.BuildBuyProductType.Object;
				break;
			}
			break;
		case ItemState.Gardening:
			mCurrentCatalogWindow = mGardeningCatalogWindow;
			mCurrentCatalogTabContainer = mGardeningCatalogTabContainer;
			expandableCatalogGrid = mGardeningCatalogGrid;
			itemGrid = mGardeningCatalogGrid.Grid;
			itemGrid.Tag = mGardeningCustomContentButton;
			switch (mToolState)
			{
			case ToolState.Create:
			case ToolState.Hand:
			case ToolState.Object:
				toolID = ToolMessageID.Object;
				productType = UserToolUtils.BuildBuyProductType.Object;
				break;
			}
			break;
		case ItemState.RabbitHole:
			mCurrentCatalogWindow = mGenericCatalogWindow;
			mCurrentCatalogTabContainer = mGenericCatalogTabContainer;
			expandableCatalogGrid = mGenericCatalogGrid;
			itemGrid = mGenericCatalogGrid.Grid;
			itemGrid.Tag = mGenericCustomContentButton;
			switch (mToolState)
			{
			case ToolState.Create:
			case ToolState.Hand:
			case ToolState.Object:
				toolID = ToolMessageID.Object;
				productType = UserToolUtils.BuildBuyProductType.Object;
				break;
			}
			break;
		case ItemState.Collections:
			mCurrentCatalogWindow = mCollectionWindow;
			mCurrentCatalogTabContainer = mGenericCatalogTabContainer;
			expandableCatalogGrid = mGridCollection;
			itemGrid = mGridCollection.Grid;
			itemGrid.Tag = mButtonFilterCollection;
			switch (mToolState)
			{
			case ToolState.Create:
			case ToolState.Hand:
			case ToolState.Object:
				toolID = ToolMessageID.Collections;
				productType = UserToolUtils.BuildBuyProductType.Collections;
				break;
			}
			break;
		case ItemState.Elevators:
			mCurrentCatalogWindow = mElevatorsCatalogWindow;
			mCurrentCatalogTabContainer = null;
			mControlSelection = ControlID.ElevatorsCatalogElevatorsButton;
			expandableCatalogGrid = mElevatorsCatalogGrid;
			itemGrid = mElevatorsCatalogGrid.Grid;
			itemGrid.Tag = mElevatorsCustomContentButton;
			switch (mToolState)
			{
			case ToolState.Create:
			case ToolState.Hand:
			case ToolState.Object:
				toolID = ToolMessageID.Object;
				productType = UserToolUtils.BuildBuyProductType.Object;
				break;
			}
			mCatalogPreviewController.CloseCalatogPreviewAndStopDesigning();
			break;
		case ItemState.HalfWall:
			mCurrentCatalogWindow = mHalfWallCatalogWindow;
			mCurrentCatalogTabContainer = null;
			mControlSelection = ControlID.ToolSelectionPuckHalfWallsButton;
			expandableCatalogGrid = mHalfWallCatalogGrid;
			itemGrid = mHalfWallCatalogGrid.Grid;
			itemGrid.Tag = mHalfWallCustomContentButton;
			productType = UserToolUtils.BuildBuyProductType.HalfWall;
			if (mToolState == ToolState.Create)
			{
				toolID = ToolMessageID.HalfWall;
			}
			break;
		}
		if (mControlSelection != ControlID.Unknown)
		{
			Button button = GetChildByID((uint)mControlSelection, recursive: true) as Button;
			if (button != null)
			{
				button.Selected = true;
			}
		}
		if (mCurrentCatalogWindow != null)
		{
			mCurrentCatalogWindow.Visible = true;
		}
		if (itemGrid != mCurrentCatalogGrid)
		{
			if (mCurrentCatalogGrid != null)
			{
				mCurrentCatalogGrid.Clear();
			}
			mCurrentCatalogGrid = itemGrid;
		}
		SelectTool(toolID, expandableCatalogGrid, itemGrid, productType, productIndex);
	}

	private void ResetToolState(ToolState state)
	{
		mToolState = ToolState.Unknown;
		mCurrentCatalogGrid = null;
		SetToolState(state);
	}

	private void SelectTool(ToolMessageID toolID, ExpandableCatalogGrid expandableCatalogGrid, ItemGrid catalogGrid, UserToolUtils.BuildBuyProductType productType, int productIndex)
	{
		uint num = mCatalogFilter;
		bool flag = false;
		if (productType != UserToolUtils.BuildBuyProductType.Invalid)
		{
			mRoomCategoryFlags = uint.MaxValue;
			bool flag2 = false;
			switch (toolID)
			{
			case ToolMessageID.Wallpaper:
				num = (uint)((mItemState != ItemState.Pool || mToolState != ToolState.Paint) ? mWallPatternType : BuildBuyProduct.eWallPatternSubsort.All);
				flag2 = true;
				SelectWallCreateTab(mWallPatternType, bResetToolState: false);
				break;
			case ToolMessageID.FloorPattern:
				num = (uint)((mItemState != ItemState.Pool || mToolState != ToolState.Paint) ? mFloorPatternType : BuildBuyProduct.eFloorPatternSubsort.All);
				flag2 = true;
				SelectFloorCreateTab(mFloorPatternType, bResetToolState: false);
				break;
			case ToolMessageID.DeckFoundation:
				num = (uint)mDeckType;
				break;
			case ToolMessageID.Fence:
				num = (uint)mFenceCreateType;
				UpdateFenceCreateButtonState();
				break;
			case ToolMessageID.Roof:
			case ToolMessageID.AutoRoof:
				num = (uint)mRoofType;
				flag = true;
				break;
			case ToolMessageID.Object:
			case ToolMessageID.ObjDesignMode:
			case ToolMessageID.Fireplace:
			{
				ToolMessageID toolMessageID = ToolMessageID.Object;
				if (mItemState == ItemState.Construction)
				{
					num = (uint)mConstructionFilter;
					if (mConstructionFilter == BuildBuyProduct.eBuildCategory.kBuildCategoryFireplace)
					{
						toolMessageID = ToolMessageID.Fireplace;
					}
					SelectConstructionTabSelect(mConstructionFilter, bResetToolState: false);
				}
				else if (mItemState == ItemState.Gardening)
				{
					num = (uint)mGardeningFilter;
					SelectGardeningTab(mGardeningFilter, bResetToolState: false);
				}
				else if (mItemState == ItemState.Fence && mFenceCreateType == FenceCreateType.Gates)
				{
					num = (uint)mConstructionFilter;
					UpdateFenceCreateButtonState();
				}
				else if (mItemState == ItemState.RabbitHole)
				{
					num = (uint)mCommunityFilter;
					if (mCommunityFilter == BuildBuyProduct.eBuildCategory.kBuildCategoryResortObjects)
					{
						mRoomCategoryFlags = uint.MaxValue;
					}
					else
					{
						mRoomCategoryFlags = 512u;
					}
					SelectGenericTabSelect(mCommunityFilter, bResetToolState: false);
				}
				else if (mItemState == ItemState.PoolObjects)
				{
					num = ((!mBuildModel.IsResort(sLotId)) ? 3489660927u : 4026531839u);
					mRoomCategoryFlags = (mbEnteredThroughFountain ? 4096u : 2048u);
				}
				else if (mItemState == ItemState.Elevators || mItemState == ItemState.TubeElevator)
				{
					num = 65536u;
				}
				else if (mItemState == ItemState.SpiralStairscase)
				{
					num = 131072u;
					SelectStairCreateTab(mStairType);
				}
				if (toolID != ToolMessageID.ObjDesignMode)
				{
					toolID = toolMessageID;
				}
				break;
			}
			case ToolMessageID.PaintBrush:
				flag = true;
				num = (uint)mTerrainTypeFilter;
				break;
			case ToolMessageID.SculptBrush:
			case ToolMessageID.WaterBrush:
				flag = true;
				break;
			case ToolMessageID.HalfWall:
				num = 0u;
				break;
			case ToolMessageID.ModularStairs:
				num = 0u;
				SelectStairCreateTab(mStairType);
				break;
			case ToolMessageID.Collections:
				flag2 = true;
				mCatalogProduct = UserToolUtils.BuildBuyProductType.Object;
				mCurrentCatalogProduct = UserToolUtils.BuildBuyProductType.Object;
				break;
			default:
				num = 0u;
				break;
			case ToolMessageID.Sledgehammer:
			case ToolMessageID.EyeDropper:
				break;
			}
			if ((mCatalogProduct != productType || num != mCatalogFilter) && (mCurrentCatalogProduct != productType || productType == UserToolUtils.BuildBuyProductType.Object || num != mCatalogFilter))
			{
				mCurrentCatalogTool = toolID;
				mCurrentCatalogProduct = productType;
				if (flag2)
				{
					mPresetList = GetPresetList(toolID, productType, num);
					mProductList = null;
					mUnfilteredProductList = null;
				}
				else
				{
					mProductList = GetProductList(toolID, productType, num);
					mUnfilteredProductList = new List<object>(mProductList);
					mPresetList = null;
				}
				flag = true;
			}
			if (toolID != mToolID && toolID == ToolMessageID.CurvedPool)
			{
				flag = true;
				mCatalogNeedsARefresh = true;
			}
		}
		bool flag3 = false;
		if (IsGenericToolState(mToolState))
		{
			flag3 = true;
			mToolID = toolID;
			productType = UserToolUtils.BuildBuyProductType.Invalid;
			if (mToolState == ToolState.PoolTool)
			{
				List<object> productList = GetProductList(mToolID, UserToolUtils.BuildBuyProductType.DeckFoundation, mbEnteredThroughFountain ? 6u : 3u);
				if (productList != null && productList.Count > 0)
				{
					SelectBuildProduct((uint)mToolID, productList[0] as BuildBuyProduct);
				}
			}
			else
			{
				SelectBuildProduct((uint)mToolID, null);
			}
		}
		bool flag4 = toolID != mToolID && !flag3;
		if (flag && !flag3)
		{
			mbForceResizeCatalogGrid = true;
			flag4 |= PopulateCatalog(catalogGrid, productType, num);
			mToolAssociatedWithCatalog = toolID;
			mToolStateAssociatedWithCatalog = mToolState;
			mProductTypeAssociatedWithCatalog = productType;
			mCategoryAssociatedWithCatalog = num;
		}
		else if (mCatalogNeedsARefresh && catalogGrid != null && catalogGrid == mCurrCatalogGrid)
		{
			flag4 |= PopulateCatalog(catalogGrid, mProductTypeAssociatedWithCatalog, mCategoryAssociatedWithCatalog);
		}
		if (flag4)
		{
			if ((mToolState == ToolState.Paint || mToolState == ToolState.Erase) && mItemState == ItemState.GroundCover)
			{
				if (mProductList != null && mProductList.Count > 0)
				{
					BuildBuyProduct buildBuyProduct = null;
					int num2 = 0;
					if (catalogGrid == null)
					{
						num2 = 0;
					}
					else if (catalogGrid.SelectedItem == -1)
					{
						num2 = 0;
						catalogGrid.SelectedItem = 0;
						int num3 = mLastGroundCoverProductIndex / 2;
						if (catalogGrid.Items.Count > num3)
						{
							num2 = num3;
							catalogGrid.SelectedItem = num3;
						}
						if (catalogGrid.Items.Count != 0)
						{
							buildBuyProduct = catalogGrid.Items[num2].mTag as BuildBuyProduct;
						}
					}
					else
					{
						num2 = catalogGrid.SelectedItem;
						buildBuyProduct = catalogGrid.Items[num2].mTag as BuildBuyProduct;
					}
					int num4 = 0;
					if (buildBuyProduct != null)
					{
						num4 = mProductList.IndexOf(buildBuyProduct);
					}
					num4 += (mSquareBrush ? 1 : 0);
					BuildBuyProduct product = mProductList[num4] as BuildBuyProduct;
					SelectBuildProduct((uint)mToolAssociatedWithCatalog, product);
					mToolID = mToolAssociatedWithCatalog;
				}
				else if (mUnfilteredProductList.Count >= 2 && mToolState == ToolState.Erase)
				{
					int index = (mSquareBrush ? 1 : 0);
					BuildBuyProduct product2 = mUnfilteredProductList[index] as BuildBuyProduct;
					SelectBuildProduct((uint)mToolAssociatedWithCatalog, product2);
					mToolID = mToolAssociatedWithCatalog;
				}
				else
				{
					SelectBuildProduct(4u, null);
					mToolID = ToolMessageID.Object;
				}
			}
			else
			{
				switch (productType)
				{
				case UserToolUtils.BuildBuyProductType.Roof:
				{
					mRoofCatalogGrid.Grid.SelectedItem = -1;
					BuildBuyProduct buildBuyProduct3 = null;
					BuildBuyProduct buildBuyProduct4 = null;
					if (mAutoRoofProduct != null)
					{
						for (int i = 0; i < mProductList.Count; i++)
						{
							buildBuyProduct4 = mProductList[i] as BuildBuyProduct;
							if (buildBuyProduct4 == mAutoRoofProduct)
							{
								mRoofCatalogGrid.Grid.SelectedItem = i;
								buildBuyProduct3 = buildBuyProduct4;
								break;
							}
						}
					}
					if (!mbAutoRoofEnabled)
					{
						if (buildBuyProduct3 == null)
						{
							buildBuyProduct4 = ((mProductList != null && mProductList.Count > 0 && productIndex >= 0 && productIndex < mProductList.Count) ? (mProductList[productIndex] as BuildBuyProduct) : null);
							if (buildBuyProduct4 != null && catalogGrid != null)
							{
								int selectedItem3 = productIndex;
								if (!buildBuyProduct4.ShowInCatalog)
								{
									while (productIndex + 1 < mProductList.Count && (buildBuyProduct4 = mProductList[++productIndex] as BuildBuyProduct) != null && !buildBuyProduct4.ShowInCatalog)
									{
									}
								}
								catalogGrid.SelectedItem = selectedItem3;
								buildBuyProduct3 = buildBuyProduct4;
							}
						}
						if (buildBuyProduct3 != null)
						{
							mAutoRoofProduct = buildBuyProduct3;
							mAutoRoofOffButton.Enabled = !mAutoRoofProduct.IsPagodaRoof && mbAutoRoofEnabled;
							mAutoRoofOnButton.Enabled = mAutoRoofOffButton.Enabled;
							SelectBuildProduct((uint)mToolAssociatedWithCatalog, buildBuyProduct3);
						}
					}
					mToolID = mToolAssociatedWithCatalog;
					break;
				}
				case UserToolUtils.BuildBuyProductType.RoofPattern:
					mToolID = mToolAssociatedWithCatalog;
					break;
				default:
				{
					if (flag3)
					{
						break;
					}
					if (mToolState == ToolState.Hand)
					{
						mToolState = ToolState.Object;
					}
					BuildBuyProduct buildBuyProduct2 = ((mProductList != null && mProductList.Count > 0) ? (mProductList[productIndex] as BuildBuyProduct) : null);
					BuildBuyPreset buildBuyPreset = ((mPresetList != null && mPresetList.Count > 0) ? (mPresetList[productIndex] as BuildBuyPreset) : null);
					if (catalogGrid != null)
					{
						if (buildBuyProduct2 != null)
						{
							int selectedItem = productIndex;
							if (!buildBuyProduct2.ShowInCatalog)
							{
								while (productIndex + 1 < mProductList.Count && (buildBuyProduct2 = mProductList[++productIndex] as BuildBuyProduct) != null && !buildBuyProduct2.ShowInCatalog)
								{
								}
							}
							catalogGrid.SelectedItem = selectedItem;
							mDeleteItemFromCollectionButton.Enabled = true;
						}
						if (buildBuyPreset != null)
						{
							int selectedItem2 = productIndex;
							if (!buildBuyPreset.Product.ShowInCatalog)
							{
								while (productIndex + 1 < mPresetList.Count && (buildBuyPreset = mPresetList[++productIndex] as BuildBuyPreset) != null && !buildBuyPreset.Product.ShowInCatalog)
								{
								}
							}
							catalogGrid.SelectedItem = selectedItem2;
							mDeleteItemFromCollectionButton.Enabled = true;
						}
					}
					if (mToolAssociatedWithCatalog != ToolMessageID.Unknown)
					{
						if (buildBuyPreset != null)
						{
							mBuildModel.SelectBuildPreset((uint)mToolAssociatedWithCatalog, buildBuyPreset);
						}
						else
						{
							SelectBuildProduct((uint)mToolAssociatedWithCatalog, buildBuyProduct2);
						}
					}
					mToolID = mToolAssociatedWithCatalog;
					break;
				}
				}
			}
		}
		SetupToolMode();
		if ((mCurrExpandableCatalogGrid != expandableCatalogGrid || toolID != ToolMessageID.Collections || productType != UserToolUtils.BuildBuyProductType.Invalid) && mCurrExpandableCatalogGrid != null)
		{
			mCurrExpandableCatalogGrid.ExpandChanged -= OnCatalogExpandChanged;
			mCurrExpandableCatalogGrid.Expanded = false;
		}
		mCatalogProduct = productType;
		mCatalogFilter = num;
		mCurrCatalogGrid = catalogGrid;
		mCurrExpandableCatalogGrid = expandableCatalogGrid;
		if ((mCurrExpandableCatalogGrid != expandableCatalogGrid || toolID != ToolMessageID.Collections || productType != UserToolUtils.BuildBuyProductType.Invalid) && mCurrExpandableCatalogGrid != null)
		{
			mCurrExpandableCatalogGrid.ExpandChanged += OnCatalogExpandChanged;
			mCurrExpandableCatalogGrid.Expanded = false;
		}
		UpdateCatalogPreviewHeight();
	}

	private void SetupToolMode()
	{
		uint num = uint.MaxValue;
		if (mItemState == ItemState.Wall || mItemState == ItemState.WallPaint || (mItemState == ItemState.Foundation && mToolState == ToolState.Paint))
		{
			switch (mToolState)
			{
			case ToolState.Paint:
				if (mWallCreateWallButton != null)
				{
					mWallCreateWallButton.Selected = false;
				}
				if (mWallCreateRoomButton != null)
				{
					mWallCreateRoomButton.Selected = false;
				}
				if (mWallCreateDiagonalRoomButton != null)
				{
					mWallCreateDiagonalRoomButton.Selected = false;
				}
				switch (mWallPaintToolState)
				{
				case WallToolState.Panel:
					mWallPaintPanelButton.Selected = true;
					num = 0u;
					break;
				case WallToolState.Room:
					mWallPaintRoomButton.Selected = true;
					num = 2u;
					break;
				}
				break;
			case ToolState.WallTool:
				switch (mWallToolState)
				{
				case WallToolState.Panel:
				case WallToolState.Wall:
					mWallCreateWallButton.Selected = true;
					num = 0u;
					break;
				case WallToolState.Room:
					mWallCreateRoomButton.Selected = true;
					num = 2u;
					break;
				case WallToolState.Diagonal:
					mWallCreateDiagonalRoomButton.Selected = true;
					num = 3u;
					break;
				case WallToolState.HalfWall:
					mWallCreateHalfWallButton.Selected = true;
					num = 0u;
					break;
				}
				break;
			}
		}
		else if (mItemState == ItemState.Floor)
		{
			if (mToolState == ToolState.Create)
			{
				switch (mFloorToolState)
				{
				case FloorToolState.Tile:
					mFloorPaintTileButton.Selected = true;
					num = 0u;
					break;
				case FloorToolState.Fill:
					mFloorPaintFillButton.Selected = true;
					num = 2u;
					break;
				}
			}
		}
		else if (mItemState == ItemState.GroundCover)
		{
			switch (mToolState)
			{
			case ToolState.Paint:
				num = 0u;
				break;
			case ToolState.Erase:
				num = 1u;
				break;
			}
		}
		else if (mItemState == ItemState.Fence)
		{
			switch (mFenceToolState)
			{
			case WallToolState.Panel:
			case WallToolState.Wall:
				mFenceCatalogCreateWallButton.Selected = true;
				num = 0u;
				break;
			case WallToolState.Room:
				mFenceCatalogCreateRoomButton.Selected = true;
				num = 2u;
				break;
			}
		}
		else if (mItemState == ItemState.Stairs)
		{
			if (mStairWidthSlider != null)
			{
				UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.StairsWidth, mStairWidthSlider.Value, 0f, 0, 0);
				mStairWidthSlider.Enabled = true;
			}
			if (mAutoRailingsOnRadioButton != null)
			{
				UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.ToggleAutoRailing, 0f, 0f, mAutoRailingsOnRadioButton.Selected ? 1 : 0, 0);
				mAutoRailingsOnRadioButton.Enabled = true;
			}
			if (mAutoRailingsOffRadioButton != null)
			{
				mAutoRailingsOffRadioButton.Enabled = true;
			}
			if (mStairWidthText != null)
			{
				mStairWidthText.TextColor = new Color(4278854502u);
			}
			if (mAutoRailingText != null)
			{
				mAutoRailingText.TextColor = new Color(4278854502u);
			}
			if (mStairWidthNumeric != null)
			{
				mStairWidthNumeric.TextColor = new Color(4278854502u);
			}
			if (mAutoRailingOnText != null)
			{
				mAutoRailingOnText.TextColor = new Color(4278854502u);
			}
			if (mAutoRailingOffText != null)
			{
				mAutoRailingOffText.TextColor = new Color(4278854502u);
			}
		}
		else if (mItemState == ItemState.SpiralStairscase)
		{
			if (mStairWidthSlider != null)
			{
				mStairWidthSlider.Enabled = false;
			}
			if (mAutoRailingsOnRadioButton != null)
			{
				mAutoRailingsOnRadioButton.Enabled = false;
			}
			if (mAutoRailingsOffRadioButton != null)
			{
				mAutoRailingsOffRadioButton.Enabled = false;
			}
			if (mStairWidthText != null)
			{
				mStairWidthText.TextColor = new Color(4288256409u);
			}
			if (mAutoRailingText != null)
			{
				mAutoRailingText.TextColor = new Color(4288256409u);
			}
			if (mStairWidthNumeric != null)
			{
				mStairWidthNumeric.TextColor = new Color(4288256409u);
			}
			if (mAutoRailingOnText != null)
			{
				mAutoRailingOnText.TextColor = new Color(4288256409u);
			}
			if (mAutoRailingOffText != null)
			{
				mAutoRailingOffText.TextColor = new Color(4288256409u);
			}
		}
		else if (mItemState == ItemState.Basement)
		{
			num = (uint)mBasementType;
		}
		else if (mItemState == ItemState.HalfWall)
		{
			num = 0u;
		}
		else if (mItemState == ItemState.CurvedPoolAdjustable && mToolState == ToolState.CurvedPool)
		{
			SelectBuildProduct(31u, mActivePoolCurvedAdjustableProduct);
			UpdateCurvedPoolDimensions();
		}
		if (num != uint.MaxValue)
		{
			UserToolUtils.SetUserToolMode(num);
		}
		if (mToolState == ToolState.Raise || mToolState == ToolState.Lower || mToolState == ToolState.Water || mToolState == ToolState.Smoothen || mToolState == ToolState.Paint || mToolState == ToolState.Erase)
		{
			UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.TerrainBrushWidth, mTerrainBrushRadius, 0f, 0, 0);
			UserToolUtils.ToolInputGeneric(UserToolUtils.ToolInputID.TerrainBrushSoftness, mTerrainBrushSoftness, 0f, 0, 0);
		}
	}

	private void OnCatalogGridSelect(ItemGrid sender, ItemGridCellClickEvent itemClicked)
	{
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
		Audio.StartSound("ui_tertiary_button");
		BBCompositorManager.Instance.CompositorEnabled = false;
		if (IsGenericToolState(mToolState))
		{
			mToolState = mToolStateAssociatedWithCatalog;
			mToolID = mToolAssociatedWithCatalog;
		}
		if (itemClicked.mTag is BuildBuyPreset buildBuyPreset2)
		{
			mBuildModel.SelectBuildPreset((uint)mToolAssociatedWithCatalog, buildBuyPreset2);
			if (itemClicked.mButton != MouseKeys.kNone)
			{
				mCatalogPreviewController.OnNonObjectCatalogItemSelected(buildBuyPreset2, mItemState);
				mCatalogPreviewController.ObjectCost = (int)buildBuyPreset2.Product.Price;
			}
		}
		else
		{
			BuildBuyProduct buildBuyProduct2 = itemClicked.mTag as BuildBuyProduct;
			if (!(buildBuyProduct2 != null))
			{
				IFeaturedStoreItem storeItem = itemClicked.mTag as IFeaturedStoreItem;
				bool visible = mCatalogPreviewController.Visible;
				SetToolState(ToolState.Hand);
				if (mCatalogPreviewController != null)
				{
					mCatalogPreviewController.ClearTargetPreset();
					mCatalogPreviewController.OnSetStoreItem(storeItem, itemClicked.mWin);
					mCatalogPreviewController.ProductChangeInProgress = false;
					if (visible)
					{
						mCatalogPreviewController.Visible = true;
					}
				}
				return;
			}
			if (mItemState == ItemState.GroundCover && mToolState == ToolState.Paint)
			{
				int index = (mLastGroundCoverProductIndex = mProductList.IndexOf(buildBuyProduct2)) + (mSquareBrush ? 1 : 0);
				buildBuyProduct2 = mProductList[index] as BuildBuyProduct;
			}
			if (mItemState == ItemState.Roof && mToolState == ToolState.Create)
			{
				mAutoRoofProduct = buildBuyProduct2;
				UpdateAutoRoofButtons();
				if (mToolAssociatedWithCatalog == ToolMessageID.AutoRoof || mToolAssociatedWithCatalog == ToolMessageID.Roof)
				{
					if (mbAutoRoofActive && mbAutoRoofEnabled && mAutoRoofOnButton.Enabled)
					{
						mToolAssociatedWithCatalog = ToolMessageID.AutoRoof;
					}
					else
					{
						mToolAssociatedWithCatalog = ToolMessageID.Roof;
					}
				}
				mBuildModel.SetAutoroofActive(mbAutoRoofActive && mbAutoRoofEnabled && mAutoRoofOnButton.Enabled, mAutoRoofProduct);
				UpdatePagodaSlider();
			}
			else if (mItemState == ItemState.Construction && mColumnSizeSlider != null && mConstructionFilter == BuildBuyProduct.eBuildCategory.kBuildCategoryColumn)
			{
				uint value = (uint)mColumnSizeSlider.Value;
				if (buildBuyProduct2 != null && mColumnSizeSlider != null && buildBuyProduct2.NumLevels != value)
				{
					BuildBuyProduct colummOfSizeFromProductSet = GetColummOfSizeFromProductSet(buildBuyProduct2, value);
					if (colummOfSizeFromProductSet == null)
					{
						return;
					}
					buildBuyProduct2 = colummOfSizeFromProductSet;
				}
			}
			SelectBuildProduct((uint)mToolAssociatedWithCatalog, buildBuyProduct2);
			if (itemClicked.mButton != MouseKeys.kNone && mToolID != ToolMessageID.Object && mToolID != ToolMessageID.Fireplace)
			{
				mCatalogPreviewController.OnNonObjectCatalogItemSelected(buildBuyProduct2, mItemState);
			}
			mCatalogPreviewController.ObjectCost = (int)buildBuyProduct2.Price;
		}
		mCatalogHandToolButton.Selected = false;
		mCatalogEyeDropperToolButton.Selected = false;
		mCatalogPuckSellButton.Selected = false;
		mCatalogDesignToolButton.Selected = false;
		mDeleteItemFromCollectionButton.Enabled = true;
		SetupToolMode();
	}

	private List<object> GetProductList(ToolMessageID toolID, UserToolUtils.BuildBuyProductType productType, uint category)
	{
		List<object> list = null;
		switch (toolID)
		{
		case ToolMessageID.Wallpaper:
			list = UserToolUtils.GetWallPatternProductListByType(category);
			break;
		case ToolMessageID.FloorPattern:
			list = UserToolUtils.GetFloorPatternProductListByType(category);
			break;
		case ToolMessageID.DeckFoundation:
			if (mDeckType == DeckType.Foundation)
			{
				list = UserToolUtils.GetDeckProductListByType(2u, 0);
				list.AddRange(UserToolUtils.GetDeckProductListByType(1u, 0));
				list.AddRange(UserToolUtils.GetDeckProductListByType(5u, 0));
				list.AddRange(UserToolUtils.GetDeckProductListByType(7u, 0));
				list.AddRange(UserToolUtils.GetDeckProductListByType(8u, 0));
				list.AddRange(UserToolUtils.GetDeckProductListByType(9u, 0));
			}
			else if (mDeckType == DeckType.DiagonalFoundation)
			{
				list = UserToolUtils.GetDeckProductListByType(2u, 1);
				list.AddRange(UserToolUtils.GetDeckProductListByType(1u, 1));
				list.AddRange(UserToolUtils.GetDeckProductListByType(5u, 1));
				list.AddRange(UserToolUtils.GetDeckProductListByType(7u, 1));
				list.AddRange(UserToolUtils.GetDeckProductListByType(8u, 1));
				list.AddRange(UserToolUtils.GetDeckProductListByType(9u, 1));
			}
			else
			{
				list = UserToolUtils.GetDeckProductListByType(category, -1);
			}
			break;
		case ToolMessageID.Roof:
		case ToolMessageID.AutoRoof:
			list = UserToolUtils.GetRoofProductList(mRoofType == RoofType.Diagonal);
			break;
		case ToolMessageID.Object:
		case ToolMessageID.ObjDesignMode:
			list = Responder.Instance.StoreUI.GetBBFeaturedStoreItems(uint.MaxValue, category, ulong.MaxValue, ulong.MaxValue, ulong.MaxValue, 0uL, mRoomCategoryFlags, mRoomCategoryFlagsToExclude, 0u);
			list.AddRange(UserToolUtils.GetObjectProductListFiltered(uint.MaxValue, category, ulong.MaxValue, ulong.MaxValue, ulong.MaxValue, 0uL, mRoomCategoryFlags, mRoomCategoryFlagsToExclude, 0u));
			break;
		case ToolMessageID.Fireplace:
			list = Responder.Instance.StoreUI.GetBBFeaturedStoreItems(UserToolUtils.BuildBuyProductType.Fireplace);
			list.AddRange(UserToolUtils.GetProductList(UserToolUtils.BuildBuyProductType.Fireplace));
			break;
		case ToolMessageID.PaintBrush:
			list = ((category == 0) ? UserToolUtils.GetProductList(productType) : UserToolUtils.GetTerrainProductListByCategory(category));
			break;
		case ToolMessageID.Fence:
		case ToolMessageID.ModularStairs:
			list = Responder.Instance.StoreUI.GetBBFeaturedStoreItems(productType);
			list.AddRange(UserToolUtils.GetProductList(productType));
			break;
		default:
			list = UserToolUtils.GetProductList(productType);
			break;
		}
		return list;
	}

	private List<object> GetPresetList(ToolMessageID toolID, UserToolUtils.BuildBuyProductType productType, uint category)
	{
		List<object> result = null;
		switch (toolID)
		{
		case ToolMessageID.Wallpaper:
			result = UserToolUtils.GetWallPatternPresetListByType(category);
			break;
		case ToolMessageID.FloorPattern:
			result = UserToolUtils.GetFloorPatternPresetListByType(category);
			break;
		case ToolMessageID.Collections:
		{
			List<IBBCollectionData> collectionData = mBuildModel.CollectionInfo.CollectionData;
			if (collectionData != null && collectionData.Count > CollectionIndex && collectionData[CollectionIndex].Items.Count > 0)
			{
				result = UserToolUtils.GetCollectionPresetList(collectionData[CollectionIndex].CollectionId);
			}
			break;
		}
		}
		return result;
	}

	private bool PopulateCatalog(ItemGrid catalogGrid, UserToolUtils.BuildBuyProductType productType, uint category)
	{
		bool flag = false;
		if (mCatalogProduct != productType || category != mCatalogFilter || mCatalogNeedsARefresh)
		{
			flag = true;
			if (catalogGrid != null)
			{
				string text = null;
				switch (productType)
				{
				case UserToolUtils.BuildBuyProductType.Wall:
					text = "BuildStructureItem";
					break;
				case UserToolUtils.BuildBuyProductType.Wallpaper:
					text = "BuildCatalogPatternItem";
					break;
				case UserToolUtils.BuildBuyProductType.FloorPattern:
					text = "BuildCatalogPatternItem";
					break;
				case UserToolUtils.BuildBuyProductType.DeckFoundation:
					text = mGridItemLayout;
					break;
				case UserToolUtils.BuildBuyProductType.Object:
					text = mGridItemLayout;
					if (mItemState == ItemState.Construction)
					{
						category = (uint)mConstructionFilter;
					}
					else if (mItemState == ItemState.Gardening)
					{
						category = (uint)mGardeningFilter;
					}
					else if (mItemState == ItemState.RabbitHole)
					{
						category = (uint)mCommunityFilter;
					}
					break;
				case UserToolUtils.BuildBuyProductType.Roof:
					text = mGridItemLayout;
					break;
				case UserToolUtils.BuildBuyProductType.RoofPattern:
					text = "BuildCatalogPatternItem";
					break;
				case UserToolUtils.BuildBuyProductType.Fence:
					text = mGridItemLayout;
					break;
				case UserToolUtils.BuildBuyProductType.SculptBrush:
					text = "BuildStructureItem";
					break;
				case UserToolUtils.BuildBuyProductType.ModularStairs:
					text = mGridItemLayout;
					break;
				case UserToolUtils.BuildBuyProductType.ModularRailings:
					text = mGridItemLayout;
					break;
				case UserToolUtils.BuildBuyProductType.PaintBrush:
					text = "BuildCatalogTerrainPaintItem";
					break;
				case UserToolUtils.BuildBuyProductType.Fireplace:
					text = mGridItemLayout;
					break;
				case UserToolUtils.BuildBuyProductType.Column:
					text = mGridItemLayout;
					break;
				case UserToolUtils.BuildBuyProductType.HalfWall:
					text = mGridItemLayout;
					break;
				case UserToolUtils.BuildBuyProductType.CurvedPool:
				case UserToolUtils.BuildBuyProductType.CurvedFountain:
					text = mGridItemLayout;
					break;
				case UserToolUtils.BuildBuyProductType.Collections:
				{
					text = "BuildCatalogPatternItem";
					int num = 0;
					if (mPresetList != null)
					{
						num += mPresetList.Count;
					}
					if (mProductList != null)
					{
						num += mProductList.Count;
					}
					mOrganizeCollectionItemsButton.Enabled = num > 1;
					break;
				}
				}
				mCatalogNeedsARefresh = false;
				if ((mProductList != null || mPresetList != null) && text != null)
				{
					PopulateCatalogGrid(catalogGrid, text, mProductList, mPresetList, productType, category);
				}
				else
				{
					mDeleteItemFromCollectionButton.Enabled = false;
					catalogGrid.Clear();
				}
			}
		}
		return flag | (productType == UserToolUtils.BuildBuyProductType.SculptBrush || productType == UserToolUtils.BuildBuyProductType.PaintBrush || productType == UserToolUtils.BuildBuyProductType.WaterBrush || productType == UserToolUtils.BuildBuyProductType.Roof);
	}

	private void RebuildCatalog()
	{
		if (mCurrentCatalogGrid != null)
		{
			if (mPresetList != null)
			{
				mPresetList = GetPresetList(mCurrentCatalogTool, mCurrentCatalogProduct, mCatalogFilter);
				mProductList = null;
				mUnfilteredProductList = null;
			}
			else
			{
				mProductList = GetProductList(mCurrentCatalogTool, mCurrentCatalogProduct, mCatalogFilter);
				mUnfilteredProductList = new List<object>(mProductList);
				mPresetList = null;
			}
			mCurrentCatalogGrid.SelectedItem = -1;
			PopulateCatalog(mCurrentCatalogGrid, mCurrentCatalogProduct, mCatalogFilter);
		}
	}

	private void PopulateCatalogGrid(ItemGrid catalogGrid, string itemLayout, List<object> productList, List<object> presetList, UserToolUtils.BuildBuyProductType type, uint category)
	{
		if (!(catalogGrid != null))
		{
			return;
		}
		bool visible = catalogGrid.Visible;
		catalogGrid.Visible = false;
		catalogGrid.Clear();
		mDeleteItemFromCollectionButton.Enabled = false;
		CatalogGridContext catalogGridContext = default;
		catalogGridContext.mType = type;
		catalogGridContext.mCategory = category;
		if (catalogGrid.VisibleColumns == 0)
		{
			catalogGrid.VisibleColumns = 1u;
		}
		bool shouldEnableCatalogProductFilter = false;
		if (productList != null)
		{
			if (type != UserToolUtils.BuildBuyProductType.DeckFoundation && type != UserToolUtils.BuildBuyProductType.Roof)
			{
				mCatalogProductFilter.FilterObjects(productList, out shouldEnableCatalogProductFilter);
			}
		}
		else if (presetList != null)
		{
			mCatalogProductFilter.FilterObjects(presetList, out shouldEnableCatalogProductFilter);
		}
		Button button = catalogGrid.Tag as Button;
		if (button != null)
		{
			button.Enabled = false;
			button.Tag = shouldEnableCatalogProductFilter;
		}
		if (productList != null)
		{
			ResourceKey layoutKey = ResourceKey.CreateUILayoutKey(itemLayout, 0u);
			ResizeCatalogGrid(catalogGrid, productList.Count, mCurrentCatalogWindow, mMiddlePuckWin);
			catalogGrid.BeginPopulating(AddGridItem, productList, 10, layoutKey, catalogGridContext);
		}
		else if (presetList != null)
		{
			ResourceKey layoutKey2 = ResourceKey.CreateUILayoutKey(itemLayout, 0u);
			ResizeCatalogGrid(catalogGrid, presetList.Count, mCurrentCatalogWindow, mMiddlePuckWin);
			catalogGrid.BeginPopulating(AddGridItem, presetList, 10, layoutKey2, catalogGridContext);
		}
		catalogGrid.Visible = visible;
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

	private BuildBuyProduct GetColummOfSizeFromProductSet(BuildBuyProduct product, uint size)
	{
		if (product == null)
		{
			return null;
		}
		if (product.NumLevels == size)
		{
			return product;
		}
		uint productSetID = product.ProductSetID;
		if (productSetID == 0)
		{
			return null;
		}
		List<object> productSet = UserToolUtils.GetProductSet(UserToolUtils.BuildBuyProductType.Column, productSetID);
		foreach (object item in productSet)
		{
			BuildBuyProduct buildBuyProduct = item as BuildBuyProduct;
			if (buildBuyProduct != null && buildBuyProduct.NumLevels == size)
			{
				return buildBuyProduct;
			}
		}
		return null;
	}

	private void UpdateFilterButtonState(ItemGrid catalogGrid)
	{
		if (!(catalogGrid == null))
		{
			Button button = catalogGrid.Tag as Button;
			if (!(button == null) && !(button.Enabled = button.Tag != null && (bool)button.Tag))
			{
				button.Selected = false;
				mCatalogProductFilter.Visible = false;
				mCatalogProductFilter.Reset();
			}
		}
	}

	public void ResizeCatalogGrid(ItemGrid catalogGrid, int numItems, Window currentCatalogWindow, Window middlePuckWindow)
	{
		bool flag = mCatalogProductFilter.Visible || mCatalogProductFilter.Filtered;
		bool forceResize = mbForceResizeCatalogGrid || !flag;
		mbForceResizeCatalogGrid = false;
		ResizeCatalogGrid(catalogGrid, numItems, currentCatalogWindow, middlePuckWindow, forceResize);
	}

	public static void ResizeCatalogGrid(ItemGrid catalogGrid, int numItems, Window currentCatalogWindow, Window middlePuckWindow, bool forceResize)
	{
		if (!(catalogGrid != null))
		{
			return;
		}
		if (currentCatalogWindow != null)
		{
			float catalogWidthToDisplayAllItems = GetCatalogWidthToDisplayAllItems(catalogGrid, numItems);
			float num = middlePuckWindow.Position.x + middlePuckWindow.Parent.Position.x;
			float num2 = UIManager.GetSceneWindow().Area.Width - num;
			float num3 = num2 - currentCatalogWindow.Area.TopLeft.x;
			float num4 = catalogGrid.Area.TopLeft.x;
			WindowBase parent = catalogGrid.Parent;
			WindowBase parent2 = currentCatalogWindow.Parent;
			while (parent != null && parent != parent2)
			{
				num4 += parent.Area.TopLeft.x;
				parent = parent.Parent;
			}
			float num5 = 100f;
			if (currentCatalogWindow != null)
			{
				num5 = currentCatalogWindow.Area.Width;
			}
			float num6 = 4f;
			if (currentCatalogWindow.ID == 1040)
			{
				num6 = 37f;
			}
			float num7 = num3 + currentCatalogWindow.Area.TopLeft.x - num4 - num6;
			float num8 = catalogGrid.CellPadding.Width + catalogGrid.CellPadding.TopLeft.x * 2f;
			float num9 = catalogGrid.CellArea.x + num8;
			if (catalogWidthToDisplayAllItems > num7)
			{
				int num10 = (int)(catalogWidthToDisplayAllItems - num7);
				int num11 = num10 / (int)num9 + 1;
				catalogWidthToDisplayAllItems -= (float)num11 * num9;
				forceResize = true;
			}
			else
			{
				int num12 = (int)(num5 - catalogWidthToDisplayAllItems);
				int num13 = num12 / (int)num9 + 1;
				catalogWidthToDisplayAllItems += (float)num13 * num9;
				if (catalogWidthToDisplayAllItems > num7)
				{
					num12 = (int)(catalogWidthToDisplayAllItems - num7);
					num13 = num12 / (int)num9 + 1;
					catalogWidthToDisplayAllItems -= (float)num13 * num9;
					forceResize = true;
				}
			}
			if (forceResize || catalogGrid.Area.Width <= catalogWidthToDisplayAllItems)
			{
				catalogGrid.Area = new Rect(catalogGrid.Area.TopLeft.x, catalogGrid.Area.TopLeft.y, catalogGrid.Area.TopLeft.x + catalogWidthToDisplayAllItems, catalogGrid.Area.BottomRight.y);
				currentCatalogWindow.Area = new Rect(currentCatalogWindow.Area.TopLeft.x, currentCatalogWindow.Area.TopLeft.y, num4 + catalogWidthToDisplayAllItems + num6, currentCatalogWindow.Area.BottomRight.y);
			}
		}
		int selectedItem = catalogGrid.SelectedItem;
		catalogGrid.VisibleColumns = GetNumColumnsToDisplay(catalogGrid);
		catalogGrid.SelectedItem = selectedItem;
	}

	private bool SelectCatalogGridItem(ItemGrid catalogGrid, BuildBuyProduct productToSelect, bool bProcessChange)
	{
		if (catalogGrid != null && productToSelect != null && catalogGrid.SelectByComparableTag(productToSelect, bShowImmediate: true))
		{
			if (bProcessChange)
			{
				OnCatalogGridSelect(catalogGrid, new ItemGridCellClickEvent(catalogGrid, productToSelect, MouseKeys.kNone, Modifiers.kModifierMaskNone, doubleClick: false));
			}
			return true;
		}
		return false;
	}

	private bool SelectCatalogGridItem(ItemGrid catalogGrid, BuildBuyPreset presetToSelect, bool bProcessChange)
	{
		if (catalogGrid != null && presetToSelect != null && catalogGrid.SelectByComparableTag(presetToSelect, bShowImmediate: true))
		{
			if (bProcessChange)
			{
				OnCatalogGridSelect(catalogGrid, new ItemGridCellClickEvent(catalogGrid, presetToSelect, MouseKeys.kNone, Modifiers.kModifierMaskNone, doubleClick: false));
			}
			return true;
		}
		return false;
	}

	private void UpdateGridItemTint(ItemGrid catalogGrid, int funds)
	{
		if (catalogGrid != null)
		{
			foreach (ItemGridCellItem item in catalogGrid.Items)
			{
				if (!(item.mWin != null))
				{
					continue;
				}
				BuildBuyProduct buildBuyProduct = item.mTag as BuildBuyProduct;
				if (buildBuyProduct == null && item.mTag is BuildBuyPreset buildBuyPreset)
				{
					buildBuyProduct = buildBuyPreset.Product;
				}
				if (buildBuyProduct != null)
				{
					bool flag = buildBuyProduct.Price <= (float)funds;
					if ((buildBuyProduct.RoomTypeFlags & mRoomCategoryFlagsToExclude) != 0)
					{
						item.mWin.Enabled = false;
						item.mWin.ShadeColor = new Color(4288256409u);
					}
					else if (flag || mbNoCharge)
					{
						item.mWin.ShadeColor = new Color(uint.MaxValue);
					}
					else
					{
						item.mWin.ShadeColor = new Color(4294932343u);
					}
				}
			}
		}
		if (mItemState != ItemState.Construction || mConstructionFilter != BuildBuyProduct.eBuildCategory.kBuildCategoryColumn || !(catalogGrid != null) || !(mColumnSizeSlider != null))
		{
			return;
		}
		uint value = (uint)mColumnSizeSlider.Value;
		foreach (ItemGridCellItem item2 in catalogGrid.Items)
		{
			if (!(item2.mWin != null))
			{
				continue;
			}
			BuildBuyProduct buildBuyProduct2 = item2.mTag as BuildBuyProduct;
			if (!(buildBuyProduct2 != null) || buildBuyProduct2.NumLevels >= value)
			{
				continue;
			}
			BuildBuyProduct colummOfSizeFromProductSet = GetColummOfSizeFromProductSet(buildBuyProduct2, value);
			if (item2.mWin.Enabled)
			{
				if (colummOfSizeFromProductSet == null)
				{
					item2.mWin.ShadeColor = new Color(4288256409u);
				}
				else if (mbNoCharge)
				{
					item2.mWin.ShadeColor = new Color(uint.MaxValue);
				}
			}
		}
	}

	private bool AddGridItem(ItemGrid grid, object current, ResourceKey itemKey, object context)
	{
		if (current == null)
		{
			Tick += GridCleanupTick;
		}
		else
		{
			CatalogGridContext catalogGridContext = (CatalogGridContext)context;
			BuildBuyProduct buildBuyProduct = current as BuildBuyProduct;
			if (buildBuyProduct != null)
			{
				if (mBuildModel.GetShowBuildProduct(buildBuyProduct, mCatalogProductionFilters))
				{
					AddGridProductItem(grid, itemKey, buildBuyProduct, catalogGridContext.mType, catalogGridContext.mCategory);
					return true;
				}
			}
			else if (current is BuildBuyPreset buildBuyPreset)
			{
				if (mItemState == ItemState.Collections || mBuildModel.GetShowBuildProduct(buildBuyPreset.Product, mCatalogProductionFilters))
				{
					AddGridPresetItem(grid, itemKey, buildBuyPreset, catalogGridContext.mType, catalogGridContext.mCategory);
					return true;
				}
			}
			else if (current is IFeaturedStoreItem featuredStoreItem)
			{
				WindowBase windowByExportID = UIManager.LoadLayout(itemKey).GetWindowByExportID(1);
				if (windowByExportID != null)
				{
					ResourceKeyContentCategory contentType = ResourceKeyContentCategory.kFeaturedStoreItem;
					if (UIUtils.IsContentTypeDisabled(contentType))
					{
						return true;
					}
					CustomContentIcon customContentIcon = windowByExportID.GetChildByID(35u, recursive: true) as CustomContentIcon;
					customContentIcon.Visible = true;
					customContentIcon.ContentType = contentType;
					Text text = windowByExportID.GetChildByID(33u, recursive: true) as Text;
					if (text != null)
					{
						text.Caption = featuredStoreItem.Name;
					}
					text = windowByExportID.GetChildByID(34u, recursive: true) as Text;
					if (text != null)
					{
						text.Caption = featuredStoreItem.PriceString;
					}
					Window window = windowByExportID.GetChildByID(32u, recursive: true) as Window;
					if (window != null)
					{
						ImageDrawable imageDrawable = window.Drawable as ImageDrawable;
						if (imageDrawable != null)
						{
							imageDrawable.Image = UIUtils.GetUIImageFromThumbnailKey(featuredStoreItem.ThumbKey);
							window.Invalidate();
						}
					}
					WindowBase childByID = windowByExportID.GetChildByID(48u, recursive: true);
					childByID.Visible = true;
					WindowBase childByID2 = windowByExportID.GetChildByID(50u, recursive: true);
					childByID2.Visible = featuredStoreItem.IsSale;
					grid.AddItem(new ItemGridCellItem(windowByExportID, featuredStoreItem));
					return true;
				}
			}
		}
		return false;
	}

	private void AddGridProductItem(ItemGrid catalogGrid, ResourceKey itemKey, BuildBuyProduct product, UserToolUtils.BuildBuyProductType type, uint category)
	{
		WindowBase windowByExportID = UIManager.LoadLayout(itemKey).GetWindowByExportID(1);
		if (!(windowByExportID != null))
		{
			return;
		}
		ResourceKeyContentCategory customContentType = UIUtils.GetCustomContentType(product.ProductResourceKey);
		if (UIUtils.IsContentTypeDisabled(customContentType))
		{
			return;
		}
		CustomContentIcon customContentIcon = windowByExportID.GetChildByID(35u, recursive: true) as CustomContentIcon;
		customContentIcon.Visible = true;
		customContentIcon.ContentType = customContentType;
		Text text = windowByExportID.GetChildByID(33u, recursive: true) as Text;
		if (text != null)
		{
			if (category == uint.MaxValue)
			{
				category = product.GetProductCategory(type);
			}
			text.Caption = Responder.Instance.LocalizationModel.FillInTokens(false, product.CatalogName);
		}
		text = windowByExportID.GetChildByID(34u, recursive: true) as Text;
		if (text != null)
		{
			text.Caption = EAText.GetMoneyString((long)product.Price);
		}
		Window window = windowByExportID.GetChildByID(32u, recursive: true) as Window;
		if (window != null)
		{
			ImageDrawable imageDrawable = window.Drawable as ImageDrawable;
			if (imageDrawable != null)
			{
				imageDrawable.Image = UIManager.GetThumbnailImage(new ThumbnailKey(product.ProductResourceKey, ThumbnailSize.Medium));
				window.Invalidate();
			}
		}
		catalogGrid.AddItem(new ItemGridCellItem(windowByExportID, product));
		if (product.IsPagodaRoof)
		{
			windowByExportID.MouseWheel += catalogGrid.OnGridMouseWheel;
			if (mbAutoRoofActive && mbAutoRoofEnabled)
			{
				windowByExportID.Enabled = false;
				windowByExportID.DrawState = 1u;
				windowByExportID.IgnoreMouse = false;
			}
		}
	}

	private void AddGridPresetItem(ItemGrid catalogGrid, ResourceKey itemKey, BuildBuyPreset preset, UserToolUtils.BuildBuyProductType type, uint category)
	{
		WindowBase windowByExportID = UIManager.LoadLayout(itemKey).GetWindowByExportID(1);
		if (!(windowByExportID != null))
		{
			return;
		}
		ResourceKeyContentCategory contentCategory = preset.ContentCategory;
		contentCategory |= UIUtils.GetEPContentType(preset.Product.ProductResourceKey);
		if (UIUtils.IsContentTypeDisabled(contentCategory))
		{
			return;
		}
		CustomContentIcon customContentIcon = windowByExportID.GetChildByID(35u, recursive: true) as CustomContentIcon;
		customContentIcon.Visible = true;
		customContentIcon.ContentType = contentCategory;
		Text text = windowByExportID.GetChildByID(33u, recursive: true) as Text;
		if (text != null)
		{
			if (category == uint.MaxValue)
			{
				category = preset.Product.GetProductCategory(type);
			}
			text.Caption = Responder.Instance.LocalizationModel.FillInTokens(false, preset.Product.CatalogName);
		}
		text = windowByExportID.GetChildByID(34u, recursive: true) as Text;
		if (text != null)
		{
			text.Caption = EAText.GetMoneyString((long)preset.Product.Price);
		}
		Window window = windowByExportID.GetChildByID(32u, recursive: true) as Window;
		if (window != null)
		{
			ImageDrawable imageDrawable = window.Drawable as ImageDrawable;
			if (imageDrawable != null)
			{
				imageDrawable.Image = UIManager.GetThumbnailImage(new ThumbnailKey(preset.KeyForThumbnail, ThumbnailSize.Medium));
				window.Invalidate();
			}
		}
		catalogGrid.AddItem(new ItemGridCellItem(windowByExportID, preset));
	}

	private bool IsGenericToolState(ToolState state)
	{
		if (state != ToolState.Hand && state != ToolState.Sell && state != ToolState.SledgeHammer && state != ToolState.Eyedropper && state != ToolState.Design && state != ToolState.Flatten && state != ToolState.Level)
		{
			return state == ToolState.RoofPitchTool;
		}
		return true;
	}

	private static uint GetNumColumnsToDisplay(ItemGrid grid)
	{
		float num = grid.CellPadding.Width + grid.CellPadding.TopLeft.x * 2f;
		float num2 = grid.Area.Width - 16f;
		num2 -= grid.GridPadding.TopLeft.x + grid.GridPadding.BottomRight.x;
		uint val = (uint)((num2 - grid.CellArea.x) / (num + grid.CellArea.x) + 1f);
		return Math.Max(2u, val);
	}

	private static float GetCatalogWidthToDisplayAllItems(ItemGrid grid, int numItems)
	{
		float num = grid.CellPadding.Width + grid.CellPadding.TopLeft.x * 2f;
		float num2 = grid.GridPadding.TopLeft.x + grid.GridPadding.BottomRight.x;
		float num3 = grid.CellArea.x + num;
		int num4 = ((numItems == 0) ? 1 : (1 + (numItems - 1) / 2));
		return (float)(1 + num4) * num3 + num2;
	}

	private string ProductCatalogName(UserToolUtils.BuildBuyProductType productType, uint category)
	{
		return productType switch
		{
			UserToolUtils.BuildBuyProductType.Wallpaper => Responder.Instance.LocalizationModel.LocalizeString(WallPaperCatalogNameId(category)), 
			UserToolUtils.BuildBuyProductType.FloorPattern => Responder.Instance.LocalizationModel.LocalizeString(FloorCatalogNameId(category)), 
			UserToolUtils.BuildBuyProductType.DeckFoundation => Responder.Instance.LocalizationModel.LocalizeString(DeckCatalogNameId(category)), 
			UserToolUtils.BuildBuyProductType.Object => Responder.Instance.LocalizationModel.LocalizeString(ObjectCatalogNameId(category)), 
			_ => Responder.Instance.LocalizationModel.LocalizeString(mProductTypeStringIds[(uint)productType]), 
		};
	}

	private string WallPaperCatalogNameId(uint pattern)
	{
		string text = "Ui/Caption/Build/CatalogName/Wallpaper:";
		return (BuildBuyProduct.eWallPatternSubsort)pattern switch
		{
			BuildBuyProduct.eWallPatternSubsort.Masonry => text + "Masonry", 
			BuildBuyProduct.eWallPatternSubsort.Paint => text + "Paint", 
			BuildBuyProduct.eWallPatternSubsort.Paneling => text + "Paneling", 
			BuildBuyProduct.eWallPatternSubsort.Rock_Stone => text + "Rock_Stone", 
			BuildBuyProduct.eWallPatternSubsort.Siding => text + "Siding", 
			BuildBuyProduct.eWallPatternSubsort.Tile => text + "Tile", 
			BuildBuyProduct.eWallPatternSubsort.Wallpaper => text + "Wallpaper", 
			BuildBuyProduct.eWallPatternSubsort.WallSets => text + "WallSets", 
			_ => text + "Misc", 
		};
	}

	private string FloorCatalogNameId(uint pattern)
	{
		string text = "Ui/Caption/Build/CatalogName/Floor:";
		return (BuildBuyProduct.eFloorPatternSubsort)pattern switch
		{
			BuildBuyProduct.eFloorPatternSubsort.Carpet => text + "Carpet", 
			BuildBuyProduct.eFloorPatternSubsort.Linoleum => text + "Linoleum", 
			BuildBuyProduct.eFloorPatternSubsort.Masonry => text + "Masonry", 
			BuildBuyProduct.eFloorPatternSubsort.Metal => text + "Metal", 
			BuildBuyProduct.eFloorPatternSubsort.Rock_Stone => text + "Rock_Stone", 
			BuildBuyProduct.eFloorPatternSubsort.Tile => text + "Tile", 
			BuildBuyProduct.eFloorPatternSubsort.Wood => text + "Wood", 
			BuildBuyProduct.eFloorPatternSubsort.CeilingTile => text + "CeilingTile", 
			_ => text + "Misc", 
		};
	}

	private string DeckCatalogNameId(uint deck)
	{
		string text = "Ui/Caption/Build/CatalogName/Deck:";
		return (DeckType)deck switch
		{
			DeckType.Deck => text + "Deck", 
			DeckType.Foundation => text + "Foundation", 
			DeckType.Pool => text + "Pool", 
			_ => text + "Misc", 
		};
	}

	private string ObjectCatalogNameId(uint filter)
	{
		string text = "Ui/Caption/Build/CatalogName/Object:";
		return (BuildBuyProduct.eBuildCategory)filter switch
		{
			BuildBuyProduct.eBuildCategory.kBuildCategoryWindow => text + "Window", 
			BuildBuyProduct.eBuildCategory.kBuildCategoryDoor => text + "Door", 
			BuildBuyProduct.eBuildCategory.kBuildCategoryColumn => text + "Column", 
			BuildBuyProduct.eBuildCategory.kBuildCategoryArch => text + "Arch", 
			BuildBuyProduct.eBuildCategory.kBuildCategoryFireplace => text + "Fireplace", 
			BuildBuyProduct.eBuildCategory.kBuildCategoryFlower => text + "Flower", 
			BuildBuyProduct.eBuildCategory.kBuildCategoryShrub => text + "Shrub", 
			BuildBuyProduct.eBuildCategory.kBuildCategoryTree => text + "Tree", 
			_ => text + "Misc", 
		};
	}

	private void RefreshCatalogTick(WindowBase sender, UIEventArgs eventArgs)
	{
		if (mCurrCatalogGrid != null && mCurrCatalogGrid.Visible)
		{
			mCatalogNeedsARefresh = true;
			ResetToolState(mToolState);
		}
		Tick -= RefreshCatalogTick;
	}

	private void GridCleanupTick(WindowBase sender, UIEventArgs eventArgs)
	{
		if (mCurrCatalogGrid != null)
		{
			int funds = ((!mbNoCharge) ? Responder.Instance.BuildModel.AvailableFunds : 0);
			UpdateGridItemTint(mCurrCatalogGrid, funds);
			if (mbFilter && mCurrCatalogGrid.Count == 0)
			{
				SetCustomContentFilter(filter: false, mCurrCatalogGrid.Tag as Button);
			}
			else
			{
				UpdateFilterButtonState(mCurrCatalogGrid);
				ResizeCatalogGrid(mCurrCatalogGrid, mCurrCatalogGrid.Count, mCurrentCatalogWindow, mMiddlePuckWin);
			}
		}
		Tick -= GridCleanupTick;
	}

	private void SelectBuildProduct(uint toolID, BuildBuyProduct product)
	{
		if (mCatalogPreviewController != null && product != null)
		{
			mCatalogPreviewController.ProductChangeInProgress = true;
			mCatalogPreviewController.ObjectCost = (int)product.Price;
		}
		mBuildModel.SelectBuildProduct(toolID, product);
		if (mCatalogPreviewController != null)
		{
			mCatalogPreviewController.ProductChangeInProgress = false;
		}
	}

	private void UpdatePagodaRoofsCatalog()
	{
		if (!(mCurrCatalogGrid != null))
		{
			return;
		}
		foreach (ItemGridCellItem item in mCurrCatalogGrid.Items)
		{
			BuildBuyProduct buildBuyProduct = item.mTag as BuildBuyProduct;
			if (buildBuyProduct != null)
			{
				item.mWin.Enabled = !mbAutoRoofActive || !mbAutoRoofEnabled || !buildBuyProduct.IsPagodaRoof;
				item.mWin.IgnoreMouse = item.mWin.Enabled;
				if (!item.mWin.Enabled)
				{
					item.mWin.DrawState |= 1u;
				}
				else
				{
					item.mWin.DrawState &= 4294967294u;
				}
			}
		}
	}

	private void SelectBuildPreset(uint toolID, BuildBuyPreset preset)
	{
		mBuildModel.SelectBuildPreset(toolID, preset);
	}
}
