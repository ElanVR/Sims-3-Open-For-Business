using System;
using System.Collections;
using System.Collections.Generic;
using Sims3.SimIFace;

namespace Sims3.UI;

public class ItemGrid : Window
{
	private enum ControlIDs
	{
		InsetBG = 92407408,
		Grid = 92407409,
		VScrollbar = 92407410,
		HScrollbar = 92407411,
		VScrollbarMini = 92407426,
		HScrollbarMini = 92407427,
		HScrollLeftButton = 92407412,
		HScrollRightButton = 92407413,
		VScrollUpButton = 92407414,
		VScrollDownButton = 92407415,
		OverrideScrollBackButton = 100663296,
		OverrideScrollForwardButton = 100663297,
		OverrideScrollbarV = 100663298,
		OverrideScrollbarH = 100663299
	}

	public delegate void ItemGridItemClickedEventHandler(ItemGrid sender, ItemGridCellClickEvent itemClicked);

	public delegate void ItemGridItemRowsChangedCallback();

	public delegate void ItemGridVisibleSizeChangedCallback();

	private const int kTicksBeforeScroll = 12;

	private const int kTicksPerScroll = 2;

	private Window mInsetBG;

	private Grid mGrid;

	private Scrollbar mVScrollbar;

	private Scrollbar mHScrollbar;

	private Button mHScrollLeftButton;

	private Button mHScrollRightButton;

	private Button mVScrollUpButton;

	private Button mVScrollDownButton;

	private uint mVisibleCols;

	private uint mVisibleRows;

	private bool mbStretchCellWindows = true;

	private string msDefaultLayout;

	private uint mDefaultCellCount;

	private bool mUseMiniScrollbars;

	private bool mbOverrideScrollButtons;

	private bool mbOverrideScrollbars;

	private bool mbOverrideScrollbarsFromParent;

	private bool mbPickingDisabled;

	private bool mMouseHoverEffects;

	private Rect mGridClipScrolling = Rect.Empty;

	private Rect mGridClipEffects;

	private bool mUseSeparateClipForEffects;

	private WindowBase mCurrentHighlighted;

	private int mLastEntryI = -1;

	private int mLastEntryJ = -1;

	private int mTempEntryI = -1;

	private int mTempEntryJ = -1;

	private Layout mSubLayout;

	private bool mbHorizontalScrolling;

	private bool mbUseArrowsForScrolling;

	private bool mbForceCellTooltips;

	private int mCurrPagesPerScroll;

	private Grid.Orientation mScrollOrientation = Grid.Orientation.Horizontal;

	private uint mScrollIncrement;

	private bool mButtonScroll;

	private int mElapsedTicksSinceLastScroll;

	private bool mbTickEventRegisteredForScroll;

	private bool mPopulating;

	private Rect mGridArea;

	private int mPopulateStride;

	private ItemGridPopulateCallback mPopulateCallback;

	private IEnumerable mPopulateEnumerable;

	private IEnumerator mPopulateEnumerator;

	private ResourceKey mPopulateKey;

	private object mPopulateContext;

	private int mPopulateSelection = -1;

	private object mPopulateSelectionItem;

	private bool mPopulateSelectionShowImmediate = true;

	public Scrollbar VScrollbar => mVScrollbar;

	public Scrollbar HScrollbar => mHScrollbar;

	public List<ItemGridCellItem> Items
	{
		get
		{
			List<ItemGridCellItem> list = new List<ItemGridCellItem>();
			for (int i = 0; i < NumUsedJEntries; i++)
			{
				for (int j = 0; j < EntriesCountI; j++)
				{
					int column = (mbHorizontalScrolling ? i : j);
					int row = (mbHorizontalScrolling ? j : i);
					WindowBase cellWindow = mGrid.GetCellWindow(column, row);
					if (cellWindow != null)
					{
						list.Add(new ItemGridCellItem(cellWindow, mGrid.CellTags[column, row]));
					}
				}
			}
			return list;
		}
	}

	public bool PickingDisabled
	{
		get
		{
			return mbPickingDisabled;
		}
		set
		{
			mbPickingDisabled = value;
		}
	}

	public uint ItemRows => (uint)NumUsedJEntries;

	public uint ItemColumns => (uint)EntriesCountI;

	[DesignerEditable(92408064u)]
	public uint VisibleColumns
	{
		get
		{
			return mVisibleCols;
		}
		set
		{
			if (mVisibleCols != value)
			{
				if (!mbHorizontalScrolling)
				{
					RepopulateGrid(mbHorizontalScrolling, value);
				}
				else
				{
					mVisibleCols = value;
				}
				UpdateGridSize();
				UpdateScrollbar();
				if (UIManager.IsRunningDesigner)
				{
					mGrid.ColumnCount = (int)mVisibleCols;
					mGrid.DrawPastLastColumn = true;
				}
				if (VisibleSizeChanged != null)
				{
					VisibleSizeChanged();
				}
			}
		}
	}

	[DesignerEditable(92408065u)]
	public uint VisibleRows
	{
		get
		{
			return mVisibleRows;
		}
		set
		{
			if (mVisibleRows != value)
			{
				if (mbHorizontalScrolling)
				{
					RepopulateGrid(mbHorizontalScrolling, value);
				}
				else
				{
					mVisibleRows = value;
				}
				UpdateGridSize();
				UpdateScrollbar();
				if (UIManager.IsRunningDesigner)
				{
					mGrid.RowCount = (int)mVisibleRows;
					mGrid.DrawPastLastRow = true;
				}
				if (VisibleSizeChanged != null)
				{
					VisibleSizeChanged();
				}
			}
		}
	}

	[DesignerEditable(92408066u)]
	public Vector2 CellArea
	{
		get
		{
			return new Vector2(mGrid.DefaultColumnWidth - CellPadding.TopLeft.x - CellPadding.BottomRight.x, mGrid.DefaultRowHeight - CellPadding.TopLeft.y - CellPadding.BottomRight.y);
		}
		set
		{
			mGrid.DefaultColumnWidth = value.x + CellPadding.TopLeft.x + CellPadding.BottomRight.x;
			mGrid.DefaultRowHeight = value.y + CellPadding.TopLeft.y + CellPadding.BottomRight.y;
			UpdateGridSize();
		}
	}

	[DesignerEditable(92408067u)]
	public Rect CellPadding
	{
		get
		{
			return mGrid.CellGutter;
		}
		set
		{
			float x = CellArea.x;
			float y = CellArea.y;
			mGrid.CellGutter = value;
			mGrid.DefaultColumnWidth = x + value.TopLeft.x + value.BottomRight.x;
			mGrid.DefaultRowHeight = y + value.TopLeft.y + value.BottomRight.y;
			UpdateGridSize();
		}
	}

	[DesignerEditable(92408076u)]
	public Rect GridPadding
	{
		get
		{
			return mGrid.Gutter;
		}
		set
		{
			mGrid.Gutter = value;
			UpdateGridSize();
		}
	}

	[DesignerEditable(92408083u)]
	public Rect GridClipGutter
	{
		get
		{
			return mGrid.ClipGutter;
		}
		set
		{
			mGrid.ClipGutter = value;
		}
	}

	[DesignerEditable(92408068u)]
	public bool HorizontalScrolling
	{
		get
		{
			return mbHorizontalScrolling;
		}
		set
		{
			if (mbHorizontalScrolling != value)
			{
				uint visibleJEntries = VisibleJEntries;
				RepopulateGrid(value, visibleJEntries);
				InitScrollButtons();
				if (mbUseArrowsForScrolling)
				{
					UpdateGridSize();
				}
				UpdateScrollbarType();
			}
		}
	}

	[DesignerEditable(92408069u)]
	public bool GridLines
	{
		get
		{
			if (!mGrid.RowGrid)
			{
				return mGrid.ColumnGrid;
			}
			return true;
		}
		set
		{
			Grid grid = mGrid;
			bool rowGrid = (mGrid.ColumnGrid = value);
			grid.RowGrid = rowGrid;
		}
	}

	[DesignerEditable(92408070u)]
	public Color GridLineColor
	{
		get
		{
			return mGrid.ColumnGridColor;
		}
		set
		{
			Grid grid = mGrid;
			Color columnGridColor = (mGrid.RowGridColor = value);
			grid.ColumnGridColor = columnGridColor;
		}
	}

	[DesignerEditable(92408071u)]
	public Color GridBackgroundColor
	{
		get
		{
			return new Color(mGrid.GetBackgroundColor());
		}
		set
		{
			mGrid.SetBackgroundColor(value.ARGB);
		}
	}

	[DesignerEditable(92408072u)]
	public Color GridSelectedBackgroundColor
	{
		get
		{
			return new Color(mGrid.GetSelectedBackgroundColor());
		}
		set
		{
			mGrid.SetSelectedBackgroundColor(value.ARGB);
		}
	}

	[DesignerEditable(92408073u)]
	public Color GridHighlightedBackgroundColor
	{
		get
		{
			return new Color(mGrid.GetHighlightedBackgroundColor());
		}
		set
		{
			mGrid.SetHighlightedBackgroundColor(value.ARGB);
		}
	}

	[DesignerEditable(92408074u)]
	public Color GridDisabledBackgroundColor
	{
		get
		{
			return new Color(mGrid.GetDisabledBackgroundColor());
		}
		set
		{
			mGrid.SetDisabledBackgroundColor(value.ARGB);
		}
	}

	[DesignerEditable(92408075u)]
	public bool ForceCellTooltips
	{
		get
		{
			return mbForceCellTooltips;
		}
		set
		{
			mbForceCellTooltips = value;
		}
	}

	[DesignerEditable(92408077u)]
	public bool UseCellColors
	{
		get
		{
			return !mGrid.ForwardDrawStates;
		}
		set
		{
			mGrid.ForwardDrawStates = !value;
		}
	}

	[DesignerEditable(92408078u)]
	public bool StretchCellWindows
	{
		get
		{
			return mbStretchCellWindows;
		}
		set
		{
			mbStretchCellWindows = value;
		}
	}

	[DesignerEditable(92408079u)]
	public bool UseArrowsForScrolling
	{
		get
		{
			return mbUseArrowsForScrolling;
		}
		set
		{
			mbUseArrowsForScrolling = value;
			UpdateGridSize();
			UpdateScrollbar();
		}
	}

	[DesignerEditable(92408080u)]
	public string DefaultLayout
	{
		get
		{
			return msDefaultLayout;
		}
		set
		{
			if (msDefaultLayout != value)
			{
				msDefaultLayout = value;
				if (InitCalled)
				{
					InitGrid();
				}
			}
		}
	}

	[DesignerEditable(92408081u)]
	public uint DefaultCellCount
	{
		get
		{
			return mDefaultCellCount;
		}
		set
		{
			if (mDefaultCellCount != value)
			{
				mDefaultCellCount = value;
				if (InitCalled)
				{
					InitGrid();
				}
			}
		}
	}

	[DesignerEditable(92408082u)]
	public bool SmoothScrolling
	{
		get
		{
			return mGrid.SmoothScrolling;
		}
		set
		{
			mGrid.SmoothScrolling = value;
			mHScrollbar.ScrollToIncrement = value;
			mVScrollbar.ScrollToIncrement = value;
		}
	}

	[DesignerEditable(92408088u)]
	public bool OverrideScrollButtons
	{
		get
		{
			return mbOverrideScrollButtons;
		}
		set
		{
			mbOverrideScrollButtons = value;
			InitScrollButtons();
			UpdateGridSize();
			UpdateScrollbar();
		}
	}

	[DesignerEditable(92408084u)]
	public bool UseMiniScrollbars
	{
		get
		{
			return mUseMiniScrollbars;
		}
		set
		{
			if (value != mUseMiniScrollbars)
			{
				mUseMiniScrollbars = value;
				UpdateScrollbarType();
			}
		}
	}

	[DesignerEditable(92408085u)]
	public bool MouseHoverEffects
	{
		get
		{
			return mMouseHoverEffects;
		}
		set
		{
			if (mMouseHoverEffects != value)
			{
				mMouseHoverEffects = value;
				UseMouseHoverEffects(value);
			}
		}
	}

	[DesignerEditable(92408086u)]
	public bool UseSeparateClipForHoverEffects
	{
		get
		{
			return mUseSeparateClipForEffects;
		}
		set
		{
			mUseSeparateClipForEffects = value;
			if (value)
			{
				mGridClipScrolling = mGrid.ClipGutter;
			}
		}
	}

	[DesignerEditable(92408087u)]
	public Rect HoverEffectsClip
	{
		get
		{
			return mGridClipEffects;
		}
		set
		{
			mGridClipEffects = value;
		}
	}

	[DesignerEditable(92408089u)]
	public bool AcceptKeyboardModifiers
	{
		get
		{
			return mGrid.AcceptKeyboardModifiers;
		}
		set
		{
			mGrid.AcceptKeyboardModifiers = value;
		}
	}

	[DesignerEditable(92408090u)]
	public bool OverrideScrollbars
	{
		get
		{
			return mbOverrideScrollbars;
		}
		set
		{
			mbOverrideScrollbars = value;
			UpdateScrollbarType();
		}
	}

	[DesignerEditable(178128542u)]
	public bool OverrideScrollbarsFromParent
	{
		get
		{
			return mbOverrideScrollbarsFromParent;
		}
		set
		{
			mbOverrideScrollbarsFromParent = value;
			UpdateScrollbarType();
		}
	}

	private int EntriesCountI
	{
		get
		{
			if (!mbHorizontalScrolling)
			{
				return mGrid.ColumnCount;
			}
			return mGrid.RowCount;
		}
		set
		{
			if (mbHorizontalScrolling)
			{
				mGrid.RowCount = value;
			}
			else
			{
				mGrid.ColumnCount = value;
			}
		}
	}

	private int EntriesCountJ
	{
		get
		{
			if (!mbHorizontalScrolling)
			{
				return mGrid.RowCount;
			}
			return mGrid.ColumnCount;
		}
		set
		{
			if (mbHorizontalScrolling)
			{
				mGrid.ColumnCount = value;
			}
			else
			{
				mGrid.RowCount = value;
			}
		}
	}

	private uint VisibleIEntries
	{
		get
		{
			if (!mbHorizontalScrolling)
			{
				return mVisibleCols;
			}
			return mVisibleRows;
		}
		set
		{
			if (mbHorizontalScrolling)
			{
				mVisibleRows = value;
			}
			else
			{
				mVisibleCols = value;
			}
		}
	}

	private uint VisibleJEntries
	{
		get
		{
			if (!mbHorizontalScrolling)
			{
				return mVisibleRows;
			}
			return mVisibleCols;
		}
		set
		{
			if (mbHorizontalScrolling)
			{
				mVisibleCols = value;
			}
			else
			{
				mVisibleRows = value;
			}
		}
	}

	private int NumUsedJEntries => mLastEntryJ + 1;

	internal Grid InternalGrid => mGrid;

	public bool HasTempItem => mTempEntryI != -1;

	public int Count
	{
		get
		{
			if (mLastEntryJ == -1 || mLastEntryI == -1)
			{
				return 0;
			}
			return (int)(mLastEntryJ * (uint)EntriesCountI + mLastEntryI + 1);
		}
	}

	public int SelectedItem
	{
		get
		{
			int outRow = 0;
			int outColumn = 0;
			if (mGrid.GetSelection(ref outColumn, ref outRow))
			{
				int num = (mbHorizontalScrolling ? outRow : outColumn);
				int num2 = (mbHorizontalScrolling ? outColumn : outRow);
				return num2 * EntriesCountI + num;
			}
			return -1;
		}
		set
		{
			if (value == -1)
			{
				mGrid.ClearSelection();
				return;
			}
			int entriesCountI = EntriesCountI;
			if (entriesCountI != 0)
			{
				int num = value / entriesCountI;
				int num2 = value % entriesCountI;
				int column = (mbHorizontalScrolling ? num : num2);
				int row = (mbHorizontalScrolling ? num2 : num);
				mGrid.SetSelection(column, row);
			}
		}
	}

	public object SelectedTag
	{
		get
		{
			object result = null;
			int outColumn = -1;
			int outRow = -1;
			if (InternalGrid.GetSelection(ref outColumn, ref outRow))
			{
				result = InternalGrid.CellTags[outColumn, outRow];
			}
			return result;
		}
	}

	public Rect GridArea => mGridArea;

	public event UIEventHandler<UISelectionChangeEventArgs> SelectionChanged;

	public event ItemGridItemClickedEventHandler ItemClicked;

	public event ItemGridItemClickedEventHandler ItemDoubleClicked;

	public event ItemGridItemRowsChangedCallback ItemRowsChanged;

	public event ItemGridVisibleSizeChangedCallback VisibleSizeChanged;

	public ItemGrid(uint winHandle)
		: base(winHandle)
	{
	}

	public override void PreInit()
	{
		ResourceKey resKey = ResourceKey.CreateUILayoutKey("ItemGrid", 0u);
		if (!UIManager.IsRunningDesigner && mSubLayout != null)
		{
			mSubLayout.Shutdown();
		}
		mSubLayout = UIManager.LoadLayoutAndAddToWindow(resKey, this);
		mInsetBG = GetChildByID(92407408u, recursive: true) as Window;
		mGrid = GetChildByID(92407409u, recursive: true) as Grid;
		mGrid.ForwardDrawStates = true;
		if (mUseMiniScrollbars)
		{
			mVScrollbar = GetChildByID(92407426u, recursive: true) as Scrollbar;
			mHScrollbar = GetChildByID(92407427u, recursive: true) as Scrollbar;
		}
		else
		{
			mVScrollbar = GetChildByID(92407410u, recursive: true) as Scrollbar;
			mHScrollbar = GetChildByID(92407411u, recursive: true) as Scrollbar;
		}
		mHScrollLeftButton = GetChildByID(92407412u, recursive: true) as Button;
		mHScrollRightButton = GetChildByID(92407413u, recursive: true) as Button;
		mVScrollUpButton = GetChildByID(92407414u, recursive: true) as Button;
		mVScrollDownButton = GetChildByID(92407415u, recursive: true) as Button;
	}

	public override void Init()
	{
		if (UIManager.IsRunningDesigner)
		{
			mGrid.SelectionChanged -= OnGridSelectionChanged;
			mGrid.SingleClick -= OnGridSingleClick;
			mGrid.DoubleClick -= OnGridDoubleClick;
			mVScrollbar.ScrollbarValueChange -= OnScrollbarValueChange;
			mHScrollbar.ScrollbarValueChange -= OnScrollbarValueChange;
			mGrid.MouseWheel -= OnGridMouseWheel;
			InitComplete -= InitGrid;
		}
		mGrid.HighlightNonEmptyCellsOnly = true;
		mGrid.SetSelectionRule(Grid.SelectionRule.SelectByCells, 1);
		mGrid.SelectionChanged += OnGridSelectionChanged;
		mGrid.SingleClick += OnGridSingleClick;
		mGrid.DoubleClick += OnGridDoubleClick;
		mVScrollbar.ScrollbarValueChange += OnScrollbarValueChange;
		mHScrollbar.ScrollbarValueChange += OnScrollbarValueChange;
		InitScrollButtons();
		mGrid.MouseWheel += OnGridMouseWheel;
		InitComplete += InitGrid;
	}

	private void InitScrollButtons()
	{
		if (mHScrollLeftButton != null)
		{
			mHScrollLeftButton.MouseDown -= OnScrollButtonMouseDown;
			mHScrollLeftButton.MouseUp -= OnScrollButtonMouseUp;
			mHScrollLeftButton.Visible = false;
			mHScrollLeftButton = null;
		}
		if (mHScrollRightButton != null)
		{
			mHScrollRightButton.MouseDown -= OnScrollButtonMouseDown;
			mHScrollRightButton.MouseUp -= OnScrollButtonMouseUp;
			mHScrollRightButton.Visible = false;
			mHScrollRightButton = null;
		}
		if (mVScrollUpButton != null)
		{
			mVScrollUpButton.MouseDown -= OnScrollButtonMouseDown;
			mVScrollUpButton.MouseUp -= OnScrollButtonMouseUp;
			mVScrollUpButton.Visible = false;
			mVScrollUpButton = null;
		}
		if (mVScrollDownButton != null)
		{
			mVScrollDownButton.MouseDown -= OnScrollButtonMouseDown;
			mVScrollDownButton.MouseUp -= OnScrollButtonMouseUp;
			mVScrollDownButton.Visible = false;
			mVScrollDownButton = null;
		}
		if (!mbOverrideScrollButtons)
		{
			mHScrollLeftButton = GetChildByID(92407412u, recursive: true) as Button;
			mHScrollRightButton = GetChildByID(92407413u, recursive: true) as Button;
			mVScrollUpButton = GetChildByID(92407414u, recursive: true) as Button;
			mVScrollDownButton = GetChildByID(92407415u, recursive: true) as Button;
			mHScrollLeftButton.MouseDown += OnScrollButtonMouseDown;
			mHScrollLeftButton.MouseUp += OnScrollButtonMouseUp;
			mHScrollRightButton.MouseDown += OnScrollButtonMouseDown;
			mHScrollRightButton.MouseUp += OnScrollButtonMouseUp;
			mVScrollUpButton.MouseDown += OnScrollButtonMouseDown;
			mVScrollUpButton.MouseUp += OnScrollButtonMouseUp;
			mVScrollDownButton.MouseDown += OnScrollButtonMouseDown;
			mVScrollDownButton.MouseUp += OnScrollButtonMouseUp;
		}
		else if (mbHorizontalScrolling)
		{
			mHScrollLeftButton = GetChildByID(100663296u, recursive: true) as Button;
			mHScrollRightButton = GetChildByID(100663297u, recursive: true) as Button;
			if (mHScrollLeftButton != null && mHScrollRightButton != null)
			{
				mHScrollLeftButton.MouseDown += OnScrollButtonMouseDown;
				mHScrollLeftButton.MouseUp += OnScrollButtonMouseUp;
				mHScrollRightButton.MouseDown += OnScrollButtonMouseDown;
				mHScrollRightButton.MouseUp += OnScrollButtonMouseUp;
			}
			mVScrollUpButton = GetChildByID(92407414u, recursive: true) as Button;
			mVScrollDownButton = GetChildByID(92407415u, recursive: true) as Button;
		}
		else
		{
			mVScrollUpButton = GetChildByID(100663296u, recursive: true) as Button;
			mVScrollDownButton = GetChildByID(100663297u, recursive: true) as Button;
			if (mVScrollUpButton != null && mVScrollDownButton != null)
			{
				mVScrollUpButton.MouseDown += OnScrollButtonMouseDown;
				mVScrollUpButton.MouseUp += OnScrollButtonMouseUp;
				mVScrollDownButton.MouseDown += OnScrollButtonMouseDown;
				mVScrollDownButton.MouseUp += OnScrollButtonMouseUp;
			}
			mHScrollLeftButton = GetChildByID(92407412u, recursive: true) as Button;
			mHScrollRightButton = GetChildByID(92407413u, recursive: true) as Button;
		}
	}

	private void InitGrid()
	{
		mGrid.ColumnCount = (int)VisibleColumns;
		mGrid.RowCount = (int)VisibleRows;
		UpdateGridSize();
		UpdateScrollbar();
		Clear();
		if (!UIManager.IsRunningDesigner || DefaultCellCount == 0 || DefaultLayout == null || DefaultLayout.Length <= 0)
		{
			return;
		}
		for (uint num = 0u; num < DefaultCellCount; num++)
		{
			ResourceKey resKey = ResourceKey.CreateUILayoutKey(DefaultLayout, 0u);
			WindowBase windowByExportID = UIManager.LoadLayout(resKey).GetWindowByExportID(1);
			if (windowByExportID != null)
			{
				AddItem(new ItemGridCellItem(windowByExportID, null));
			}
		}
	}

	private void UpdateScrollbarType()
	{
		mVScrollbar.Visible = false;
		mHScrollbar.Visible = false;
		mVScrollbar.ScrollbarValueChange -= OnScrollbarValueChange;
		mHScrollbar.ScrollbarValueChange -= OnScrollbarValueChange;
		Scrollbar scrollbar = null;
		Scrollbar scrollbar2 = null;
		if (mbOverrideScrollbarsFromParent)
		{
			WindowBase windowBase = Parent;
			if (windowBase == null)
			{
				windowBase = this;
			}
			scrollbar = windowBase.GetChildByID(100663298u, recursive: true) as Scrollbar;
			scrollbar2 = windowBase.GetChildByID(100663299u, recursive: true) as Scrollbar;
		}
		else if (mbOverrideScrollbars)
		{
			scrollbar = GetChildByID(100663298u, recursive: true) as Scrollbar;
			scrollbar2 = GetChildByID(100663299u, recursive: true) as Scrollbar;
		}
		if (mUseMiniScrollbars)
		{
			if (scrollbar == null)
			{
				scrollbar = GetChildByID(92407426u, recursive: true) as Scrollbar;
			}
			if (scrollbar2 == null)
			{
				scrollbar2 = GetChildByID(92407427u, recursive: true) as Scrollbar;
			}
		}
		else
		{
			if (scrollbar == null)
			{
				scrollbar = GetChildByID(92407410u, recursive: true) as Scrollbar;
			}
			if (scrollbar2 == null)
			{
				scrollbar2 = GetChildByID(92407411u, recursive: true) as Scrollbar;
			}
		}
		scrollbar.ScrollToIncrement = mVScrollbar.ScrollToIncrement;
		scrollbar2.ScrollToIncrement = mHScrollbar.ScrollToIncrement;
		mVScrollbar = scrollbar;
		mHScrollbar = scrollbar2;
		mVScrollbar.ScrollbarValueChange += OnScrollbarValueChange;
		mHScrollbar.ScrollbarValueChange += OnScrollbarValueChange;
		UpdateScrollbar();
	}

	public void UseMouseHoverEffects(bool use)
	{
		mGrid.MouseOver -= OnHoverEffectMouseOver;
		mGrid.MouseMove -= OnHoverEffectMouseMove;
		mGrid.FocusLost -= OnHoverEffectFocusLost;
		mVScrollbar.ScrollbarValueChange -= OnHoverEffectScrollbarValueChange;
		mHScrollbar.ScrollbarValueChange -= OnHoverEffectScrollbarValueChange;
		if (use)
		{
			mGrid.MouseOver += OnHoverEffectMouseOver;
			mGrid.MouseMove += OnHoverEffectMouseMove;
			mGrid.FocusLost += OnHoverEffectFocusLost;
			mVScrollbar.ScrollbarValueChange += OnHoverEffectScrollbarValueChange;
			mHScrollbar.ScrollbarValueChange += OnHoverEffectScrollbarValueChange;
		}
	}

	private void UpdateGridSize()
	{
		if (InitCalled && !(mHScrollRightButton == null) && !(mHScrollLeftButton == null) && !(mVScrollUpButton == null) && !(mVScrollDownButton == null))
		{
			float num = mGrid.Gutter.TopLeft.x + mGrid.DefaultColumnWidth * (float)VisibleColumns + mGrid.Gutter.BottomRight.x;
			float num2 = mGrid.Gutter.TopLeft.y + mGrid.DefaultRowHeight * (float)VisibleRows + mGrid.Gutter.BottomRight.y;
			Vector2 vector = mInsetBG.ScreenToWindow(mHScrollLeftButton.Parent.WindowToScreen(mHScrollLeftButton.Position));
			Vector2 vector2 = mInsetBG.ScreenToWindow(mVScrollUpButton.Parent.WindowToScreen(mVScrollUpButton.Position));
			float num3 = ((mbUseArrowsForScrolling && mbHorizontalScrolling && !mbOverrideScrollButtons) ? (0f - vector.x) : 0f);
			float num4 = ((mbUseArrowsForScrolling && !mbHorizontalScrolling && !mbOverrideScrollButtons) ? (0f - vector2.y) : 0f);
			mGridArea = new Rect(num3, num4, num + num3, num2 + num4);
			mInsetBG.Area = mGridArea;
			for (int i = 0; i < mGrid.ColumnCount; i++)
			{
				mGrid.SetColumnWidth(i, mGrid.DefaultColumnWidth);
			}
			for (int j = 0; j < mGrid.RowCount; j++)
			{
				mGrid.SetRowHeight(j, mGrid.DefaultRowHeight);
			}
		}
	}

	private void RepopulateGrid(bool bNewHorizontalScrolling, uint newNumVisI)
	{
		if (!InitCalled)
		{
			mbHorizontalScrolling = bNewHorizontalScrolling;
			EntriesCountI = (int)newNumVisI;
			VisibleIEntries = newNumVisI;
			return;
		}
		mPopulating = true;
		Queue<ItemGridCellItem> queue = new Queue<ItemGridCellItem>();
		for (int i = 0; i < NumUsedJEntries; i++)
		{
			for (int j = 0; j < EntriesCountI; j++)
			{
				int column = (mbHorizontalScrolling ? i : j);
				int row = (mbHorizontalScrolling ? j : i);
				WindowBase cellWindow = mGrid.GetCellWindow(column, row);
				if (cellWindow != null)
				{
					queue.Enqueue(new ItemGridCellItem(cellWindow, mGrid.CellTags[column, row]));
				}
			}
		}
		mGrid.ClearAllCells();
		mbHorizontalScrolling = bNewHorizontalScrolling;
		EntriesCountI = (int)newNumVisI;
		VisibleIEntries = newNumVisI;
		EntriesCountJ = 0;
		mLastEntryI = -1;
		mLastEntryJ = -1;
		mTempEntryI = -1;
		mTempEntryJ = -1;
		int count = queue.Count;
		for (int k = 0; k < count; k++)
		{
			AddItem(queue.Dequeue());
		}
		mGrid.Refresh();
		UpdateScrollbar();
		mPopulating = false;
		if (ItemRowsChanged != null)
		{
			ItemRowsChanged();
		}
	}

	private void UpdateScrollbar()
	{
		if (UIManager.IsRunningDesigner)
		{
			if (mHScrollLeftButton != null && mHScrollRightButton != null)
			{
				mHScrollbar.Visible = mbHorizontalScrolling && !mbUseArrowsForScrolling;
				mVScrollbar.Visible = !mbHorizontalScrolling && !mbUseArrowsForScrolling;
				if (mbHorizontalScrolling)
				{
					mHScrollLeftButton.Visible = mbUseArrowsForScrolling;
					mHScrollRightButton.Visible = mbUseArrowsForScrolling;
					mVScrollUpButton.Visible = false;
					mVScrollDownButton.Visible = false;
				}
				else
				{
					mHScrollLeftButton.Visible = false;
					mHScrollRightButton.Visible = false;
					mVScrollUpButton.Visible = mbUseArrowsForScrolling;
					mVScrollDownButton.Visible = mbUseArrowsForScrolling;
				}
			}
			return;
		}
		Scrollbar scrollbar = (mbHorizontalScrolling ? mHScrollbar : mVScrollbar);
		Scrollbar scrollbar2 = (mbHorizontalScrolling ? mVScrollbar : mHScrollbar);
		scrollbar2.Visible = false;
		int visibleRange = 0;
		int upperBound = 0;
		mGrid.GetScrollMetrics(mbHorizontalScrolling, ref visibleRange, ref upperBound, ref mScrollIncrement);
		scrollbar.UpperBoundValue = upperBound;
		scrollbar.VisibleRange = visibleRange;
		scrollbar.ArrowDelta = (int)mScrollIncrement;
		if (!mbUseArrowsForScrolling)
		{
			mHScrollLeftButton.Visible = false;
			mHScrollRightButton.Visible = false;
			mVScrollUpButton.Visible = false;
			mVScrollDownButton.Visible = false;
			scrollbar.Visible = upperBound > visibleRange;
		}
		else if (!mbTickEventRegisteredForScroll)
		{
			Tick += OnTickForUpdateScrollbar;
			mbTickEventRegisteredForScroll = true;
		}
	}

	private void OnTickForUpdateScrollbar(WindowBase sender, UIEventArgs eventArgs)
	{
		Tick -= OnTickForUpdateScrollbar;
		mbTickEventRegisteredForScroll = false;
		mHScrollbar.Visible = false;
		mVScrollbar.Visible = false;
		if (mbHorizontalScrolling)
		{
			mHScrollLeftButton.Visible = Count > 0 && !mGrid.IsCellVisible(0, 0);
			mHScrollRightButton.Visible = Count > VisibleColumns * VisibleRows && !mGrid.IsCellVisible(mGrid.ColumnCount - 1, 0);
			mVScrollUpButton.Visible = false;
			mVScrollDownButton.Visible = false;
		}
		else
		{
			mVScrollUpButton.Visible = Count > 0 && !mGrid.IsCellVisible(0, 0);
			mVScrollDownButton.Visible = Count > VisibleColumns * VisibleRows && !mGrid.IsCellVisible(0, mGrid.RowCount - 1);
			mHScrollLeftButton.Visible = false;
			mHScrollRightButton.Visible = false;
		}
	}

	private void OnScrollbarValueChange(WindowBase sender, UIValueChangedEventArgs eventArgs)
	{
		mGrid.ScrollUnits(mbHorizontalScrolling ? Grid.Orientation.Horizontal : Grid.Orientation.Vertical, eventArgs.NewValue - eventArgs.OldValue);
	}

	public void OnScrollButtonMouseDown(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		switch ((ControlIDs)sender.ID)
		{
		case ControlIDs.HScrollLeftButton:
			mCurrPagesPerScroll = -1;
			mScrollOrientation = Grid.Orientation.Horizontal;
			break;
		case ControlIDs.HScrollRightButton:
			mCurrPagesPerScroll = 1;
			mScrollOrientation = Grid.Orientation.Horizontal;
			break;
		case ControlIDs.VScrollUpButton:
			mCurrPagesPerScroll = -1;
			mScrollOrientation = Grid.Orientation.Vertical;
			break;
		case ControlIDs.VScrollDownButton:
			mCurrPagesPerScroll = 1;
			mScrollOrientation = Grid.Orientation.Vertical;
			break;
		case ControlIDs.OverrideScrollBackButton:
			mCurrPagesPerScroll = -1;
			mScrollOrientation = (mbHorizontalScrolling ? Grid.Orientation.Horizontal : Grid.Orientation.Vertical);
			break;
		case ControlIDs.OverrideScrollForwardButton:
			mCurrPagesPerScroll = 1;
			mScrollOrientation = (mbHorizontalScrolling ? Grid.Orientation.Horizontal : Grid.Orientation.Vertical);
			break;
		}
		if (mGrid.SmoothScrolling)
		{
			(mbHorizontalScrolling ? mHScrollbar : mVScrollbar).TargetValue += mCurrPagesPerScroll * (int)mScrollIncrement;
			mButtonScroll = true;
		}
		else
		{
			mGrid.ScrollUnits(mScrollOrientation, mCurrPagesPerScroll);
		}
		Tick += OnScrollTicker;
		mElapsedTicksSinceLastScroll = -10;
		UpdateScrollbar();
		if (!sender.Visible)
		{
			OnScrollButtonMouseUp(sender, eventArgs);
		}
	}

	private void OnScrollTicker(WindowBase sender, UIEventArgs eventArgs)
	{
		if (mGrid.SmoothScrolling)
		{
			Scrollbar scrollbar = (mbHorizontalScrolling ? mHScrollbar : mVScrollbar);
			if (scrollbar.TargetValue == scrollbar.Value)
			{
				if (mButtonScroll)
				{
					scrollbar.TargetValue = scrollbar.Value + mCurrPagesPerScroll * (int)mScrollIncrement;
					UpdateScrollbar();
				}
				else
				{
					UpdateScrollbar();
					mCurrPagesPerScroll = 0;
					Tick -= OnScrollTicker;
				}
			}
		}
		else
		{
			mElapsedTicksSinceLastScroll++;
			if (mElapsedTicksSinceLastScroll > 2)
			{
				mElapsedTicksSinceLastScroll = 0;
				mGrid.ScrollUnits(mScrollOrientation, mCurrPagesPerScroll);
				UpdateScrollbar();
			}
		}
	}

	public void OnScrollButtonMouseUp(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		if (mGrid.SmoothScrolling)
		{
			mButtonScroll = false;
			return;
		}
		mCurrPagesPerScroll = 0;
		Tick -= OnScrollTicker;
	}

	private void OnGridSelectionChanged(WindowBase sender, UISelectionChangeEventArgs eventArgs)
	{
		int outColumn = 0;
		int outRow = 0;
		mGrid.GetFirstVisibleCell(ref outColumn, ref outRow);
		if (mbHorizontalScrolling)
		{
			mHScrollbar.TargetValue = outColumn * (int)mScrollIncrement;
		}
		else
		{
			mVScrollbar.TargetValue = outRow * (int)mScrollIncrement;
		}
		if (SelectionChanged != null)
		{
			SelectionChanged(this, eventArgs);
		}
	}

	private void OnGridSingleClick(WindowBase sender, UIGridMouseEventArgs eventArgs)
	{
		if (eventArgs.CursorHitTestResult != Grid.CursorHitTestResult.CellArea || mbPickingDisabled)
		{
			return;
		}
		Grid grid = sender as Grid;
		WindowBase cellWindow = grid.GetCellWindow(eventArgs.Column, eventArgs.Row);
		if (cellWindow != null)
		{
			object tag = grid.CellTags[eventArgs.Column, eventArgs.Row];
			if (ItemClicked != null)
			{
				mPopulateSelection = -1;
				mPopulateSelectionItem = null;
				ItemClicked(this, new ItemGridCellClickEvent(cellWindow, tag, eventArgs.Button, eventArgs.Modifiers, doubleClick: false));
			}
		}
	}

	private void OnGridDoubleClick(WindowBase sender, UIGridMouseEventArgs eventArgs)
	{
		if (eventArgs.CursorHitTestResult != Grid.CursorHitTestResult.CellArea || mbPickingDisabled)
		{
			return;
		}
		Grid grid = sender as Grid;
		WindowBase cellWindow = grid.GetCellWindow(eventArgs.Column, eventArgs.Row);
		if (cellWindow != null)
		{
			object tag = grid.CellTags[eventArgs.Column, eventArgs.Row];
			if (ItemDoubleClicked != null)
			{
				ItemDoubleClicked(this, new ItemGridCellClickEvent(cellWindow, tag, eventArgs.Button, eventArgs.Modifiers, doubleClick: true));
			}
		}
	}

	public void OnGridMouseWheel(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		if (!mbUseArrowsForScrolling)
		{
			int num = eventArgs.MouseWheelDelta / 100;
			if (num == 0)
			{
				num = ((eventArgs.MouseWheelDelta >= 0) ? 1 : (-1));
			}
			Scrollbar scrollbar = (mbHorizontalScrolling ? mHScrollbar : mVScrollbar);
			if (mGrid.SmoothScrolling)
			{
				scrollbar.TargetValue -= num * (int)mScrollIncrement;
			}
			else
			{
				scrollbar.Value -= num * (int)mScrollIncrement;
				mGrid.ScrollUnits(mbHorizontalScrolling ? Grid.Orientation.Horizontal : Grid.Orientation.Vertical, -(num * (int)mScrollIncrement));
			}
		}
		eventArgs.Handled = true;
	}

	private void OnHoverEffectMouseOver(WindowBase sender, UIGridMouseEventArgs eventArgs)
	{
		RemoveGrowEffect();
		Grid grid = sender as Grid;
		WindowBase cellWindow = grid.GetCellWindow(eventArgs.Column, eventArgs.Row);
		if (!(cellWindow != null) || cellWindow.EffectList.Count <= 0 || !cellWindow.Enabled)
		{
			return;
		}
		cellWindow.MoveToFront();
		mGrid.ClipGutter = mGridClipEffects;
		GrowEffect growEffect = cellWindow.EffectList[0] as GrowEffect;
		if (growEffect != null)
		{
			growEffect.TriggerEffect(reverse: false);
			mCurrentHighlighted = cellWindow;
		}
		uint num = 0u;
		WindowBase childByIndex = cellWindow.GetChildByIndex(num++);
		while (childByIndex != null)
		{
			EffectsList effectList = childByIndex.EffectList;
			foreach (EffectBase item in effectList)
			{
				item.TriggerEffect(reverse: false);
			}
			childByIndex = cellWindow.GetChildByIndex(num++);
		}
	}

	private void OnHoverEffectMouseMove(WindowBase sender, UIMouseEventArgs args)
	{
		if (mCurrentHighlighted != null)
		{
			int outColumn = 0;
			int outRow = 0;
			Grid.CursorHitTestResult cursorHitTestResult = mGrid.DoCursorHitTest(args.MousePosition, ref outColumn, ref outRow);
			if (cursorHitTestResult != Grid.CursorHitTestResult.CellArea)
			{
				RemoveGrowEffect();
			}
		}
	}

	private void OnHoverEffectFocusLost(WindowBase sender, UIFocusChangeEventArgs eventArgs)
	{
		RemoveGrowEffect();
	}

	private void OnHoverEffectScrollbarValueChange(WindowBase sender, UIValueChangedEventArgs args)
	{
		RemoveGrowEffect();
		mGrid.ClipGutter = mGridClipScrolling;
	}

	private void RemoveGrowEffect()
	{
		if (!(mCurrentHighlighted != null))
		{
			return;
		}
		uint num = 0u;
		WindowBase childByIndex = mCurrentHighlighted.GetChildByIndex(num++);
		while (childByIndex != null)
		{
			EffectsList effectList = childByIndex.EffectList;
			foreach (EffectBase item in effectList)
			{
				item.TriggerEffect(reverse: true);
			}
			childByIndex = mCurrentHighlighted.GetChildByIndex(num++);
		}
		if (mCurrentHighlighted.EffectList.Count > 0)
		{
			GrowEffect growEffect = mCurrentHighlighted.EffectList[0] as GrowEffect;
			if (growEffect != null)
			{
				growEffect.TriggerEffect(reverse: true);
			}
			mCurrentHighlighted = null;
		}
	}

	public bool BeginPopulating(ItemGridPopulateCallback callback, IEnumerable collection, int itemsPerTick, ResourceKey layoutKey, object context)
	{
		if (mPopulateCallback != null)
		{
			Tick -= OnPopulateTick;
			mPopulateCallback = null;
		}
		mPopulateSelection = -1;
		mPopulateSelectionItem = null;
		mPopulateEnumerable = collection;
		mPopulateEnumerator = collection.GetEnumerator();
		if (itemsPerTick < 0)
		{
			itemsPerTick = (int)(mVisibleRows * mVisibleCols);
		}
		mPopulateCallback = callback;
		mPopulateStride = itemsPerTick;
		mPopulateContext = context;
		mPopulateKey = layoutKey;
		mPopulating = true;
		bool flag = false;
		while (itemsPerTick >= 0)
		{
			object obj = null;
			flag = mPopulateEnumerator.MoveNext();
			if (flag)
			{
				obj = mPopulateEnumerator.Current;
			}
			if (mPopulateCallback(this, obj, mPopulateKey, mPopulateContext))
			{
				itemsPerTick--;
			}
			if (obj == null)
			{
				break;
			}
		}
		mPopulating = false;
		UpdateScrollbar();
		mGrid.Refresh();
		if (ItemRowsChanged != null)
		{
			ItemRowsChanged();
		}
		if (flag)
		{
			Tick += OnPopulateTick;
			return false;
		}
		if (mPopulateSelectionItem != null)
		{
			SelectPolulateSelection();
		}
		mPopulateEnumerator = null;
		mPopulateCallback = null;
		mPopulateContext = null;
		mPopulateEnumerable = null;
		return true;
	}

	public void AbortPopulating()
	{
		if (mPopulateCallback != null)
		{
			Tick -= OnPopulateTick;
			mPopulateEnumerator = null;
			mPopulateCallback = null;
			mPopulateContext = null;
			mPopulateEnumerable = null;
			mPopulateSelection = -1;
			mPopulateSelectionItem = null;
		}
	}

	private void OnPopulateTick(WindowBase sender, UIEventArgs eventArgs)
	{
		if (mPopulateCallback != null)
		{
			int num = mPopulateStride;
			mPopulating = true;
			bool flag = false;
			while (num >= 0)
			{
				object obj = null;
				flag = mPopulateEnumerator.MoveNext();
				if (flag)
				{
					obj = mPopulateEnumerator.Current;
				}
				if (obj == null)
				{
					UpdateScrollbar();
					mGrid.Refresh();
				}
				if (mPopulateCallback(this, obj, mPopulateKey, mPopulateContext))
				{
					num--;
				}
				if (obj == null)
				{
					break;
				}
			}
			mPopulating = false;
			if (ItemRowsChanged != null)
			{
				ItemRowsChanged();
			}
			if (flag)
			{
				UpdateScrollbar();
				mGrid.Refresh();
				return;
			}
		}
		if (mPopulateSelectionItem != null)
		{
			SelectPolulateSelection();
		}
		AbortPopulating();
	}

	private bool LegalToPlaceItem()
	{
		if (VisibleRows != 0)
		{
			return VisibleColumns != 0;
		}
		return false;
	}

	public void AddItem(ItemGridCellItem item)
	{
		int num = 0;
		int num2 = 0;
		if (!LegalToPlaceItem())
		{
			return;
		}
		if (mTempEntryI == -1)
		{
			mLastEntryI = (mLastEntryI + 1) % EntriesCountI;
			if (mLastEntryI == 0)
			{
				mLastEntryJ++;
				EntriesCountJ = mLastEntryJ + 1;
				if (mbHorizontalScrolling)
				{
					mGrid.SetColumnWidth(mLastEntryJ, mGrid.DefaultColumnWidth);
				}
				else
				{
					mGrid.SetRowHeight(mLastEntryJ, mGrid.DefaultRowHeight);
				}
			}
			num = (mbHorizontalScrolling ? mLastEntryJ : mLastEntryI);
			num2 = (mbHorizontalScrolling ? mLastEntryI : mLastEntryJ);
		}
		else
		{
			mLastEntryJ = mTempEntryJ;
			mLastEntryI = mTempEntryI;
			num = (mbHorizontalScrolling ? mLastEntryJ : mLastEntryI);
			num2 = (mbHorizontalScrolling ? mLastEntryI : mLastEntryJ);
			mGrid.ClearCell(num, num2);
			mTempEntryI = -1;
			mTempEntryJ = -1;
		}
		item.mWin.Visible = false;
		mGrid.SetCellWindow(num, num2, item.mWin, mbStretchCellWindows);
		mGrid.CellTags[num, num2] = item.mTag;
		if (!mPopulating)
		{
			mGrid.Refresh();
			UpdateScrollbar();
			if (ItemRowsChanged != null)
			{
				ItemRowsChanged();
			}
		}
	}

	public void AddTempItem(ItemGridCellItem item)
	{
		if (!LegalToPlaceItem())
		{
			return;
		}
		if (mTempEntryI == -1)
		{
			mTempEntryI = (mLastEntryI + 1) % EntriesCountI;
			mTempEntryJ = mLastEntryJ;
			if (mTempEntryI == 0)
			{
				mTempEntryJ = mLastEntryJ + 1;
				EntriesCountJ = mTempEntryJ + 1;
				if (mbHorizontalScrolling)
				{
					mGrid.SetColumnWidth(mTempEntryJ, mGrid.DefaultColumnWidth);
				}
				else
				{
					mGrid.SetRowHeight(mTempEntryJ, mGrid.DefaultRowHeight);
				}
			}
		}
		int column = (mbHorizontalScrolling ? mTempEntryJ : mTempEntryI);
		int row = (mbHorizontalScrolling ? mTempEntryI : mTempEntryJ);
		item.mWin.Visible = false;
		mGrid.SetCellWindow(column, row, item.mWin, mbStretchCellWindows);
		mGrid.Refresh();
		mGrid.CellTags[column, row] = item.mTag;
		mGrid.SetSelection(column, row);
		UpdateScrollbar();
	}

	public void RemoveTempItem()
	{
		if (mTempEntryI != -1)
		{
			int column = (mbHorizontalScrolling ? mTempEntryJ : mTempEntryI);
			int row = (mbHorizontalScrolling ? mTempEntryI : mTempEntryJ);
			mGrid.ClearCell(column, row);
			EntriesCountJ = mLastEntryJ + 1;
			mGrid.Refresh();
			UpdateScrollbar();
			mTempEntryI = -1;
			mTempEntryJ = -1;
		}
	}

	public void Sort(bool sortByTag, IComparer comparer, bool isComparable)
	{
		RemoveTempItem();
		SortedList sortedList = null;
		sortedList = ((!isComparable) ? new SortedList(comparer) : new SortedList());
		for (int i = 0; i < NumUsedJEntries; i++)
		{
			for (int j = 0; j < EntriesCountI; j++)
			{
				int column = (mbHorizontalScrolling ? i : j);
				int row = (mbHorizontalScrolling ? j : i);
				WindowBase cellWindow = mGrid.GetCellWindow(column, row);
				if (cellWindow != null)
				{
					if (sortByTag)
					{
						sortedList.Add(mGrid.CellTags[column, row], mGrid.GetCellWindow(column, row));
					}
					else
					{
						sortedList.Add(mGrid.GetCellWindow(column, row), mGrid.CellTags[column, row]);
					}
				}
			}
		}
		int num = GetFirstVisibleItem() + (int)(VisibleColumns * VisibleRows - 1);
		mGrid.ClearAllCells();
		EntriesCountJ = 0;
		mLastEntryI = -1;
		mLastEntryJ = -1;
		foreach (DictionaryEntry item in sortedList)
		{
			if (sortByTag)
			{
				AddItem(new ItemGridCellItem(item.Value as WindowBase, item.Key));
			}
			else
			{
				AddItem(new ItemGridCellItem(item.Key as WindowBase, item.Value));
			}
		}
		if (num <= Count)
		{
			MakeItemVisible(num);
		}
		sortedList.Clear();
	}

	public void Clear()
	{
		Clear(bSetDisposeOnDetach: false);
	}

	public void Clear(bool bSetDisposeOnDetach)
	{
		AbortPopulating();
		for (int i = 0; i < NumUsedJEntries; i++)
		{
			for (int j = 0; j < EntriesCountI; j++)
			{
				int column = (mbHorizontalScrolling ? i : j);
				int row = (mbHorizontalScrolling ? j : i);
				WindowBase cellWindow = mGrid.GetCellWindow(column, row);
				if (cellWindow != null)
				{
					cellWindow.CreateTooltipCallbackFunction = null;
					cellWindow.Tag = null;
					if (bSetDisposeOnDetach)
					{
						cellWindow.DisposeOnDetach = true;
					}
				}
			}
		}
		mGrid.ClearAllCells();
		mLastEntryI = -1;
		mLastEntryJ = -1;
		mTempEntryI = -1;
		mTempEntryJ = -1;
		EntriesCountJ = 0;
		Scrollbar scrollbar = (mbHorizontalScrolling ? mHScrollbar : mVScrollbar);
		scrollbar.Value = 0;
		scrollbar.TargetValue = 0;
		UpdateScrollbar();
		mGrid.ScrollToCell(0, 0);
	}

	public bool GetItemAtPosition(Vector2 position, ref ItemGridCellItem cellItem)
	{
		int outColumn = -1;
		int outRow = -1;
		Vector2 mouseCursor = mGrid.ScreenToWindow(WindowToScreen(position));
		if (mGrid.DoCursorHitTest(mouseCursor, ref outColumn, ref outRow) == Grid.CursorHitTestResult.CellArea)
		{
			WindowBase cellWindow = mGrid.GetCellWindow(outColumn, outRow);
			object mTag = mGrid.CellTags[outColumn, outRow];
			cellItem.mWin = cellWindow;
			cellItem.mTag = mTag;
			return true;
		}
		return false;
	}

	public int GetItemIndexAtPosition(Vector2 position)
	{
		int outColumn = -1;
		int outRow = -1;
		Vector2 mouseCursor = mGrid.ScreenToWindow(WindowToScreen(position));
		if (mGrid.DoCursorHitTest(mouseCursor, ref outColumn, ref outRow) == Grid.CursorHitTestResult.CellArea)
		{
			int num = (mbHorizontalScrolling ? outRow : outColumn);
			int num2 = (mbHorizontalScrolling ? outColumn : outRow);
			return num2 * EntriesCountI + num;
		}
		return -1;
	}

	public void ShowSelectedItem(bool immediate)
	{
		int outColumn = 0;
		int outRow = 0;
		int outColumn2 = 0;
		int outRow2 = 0;
		int num = 0;
		if (!mGrid.GetSelection(ref outColumn, ref outRow))
		{
			return;
		}
		mGrid.GetFirstVisibleCell(ref outColumn2, ref outRow2);
		Scrollbar scrollbar = (mbHorizontalScrolling ? mHScrollbar : mVScrollbar);
		num = scrollbar.VisibleRange / (int)mScrollIncrement;
		int value = scrollbar.Value;
		int num2 = scrollbar.TargetValue;
		if (mbHorizontalScrolling)
		{
			if (outColumn < outColumn2)
			{
				num2 = outColumn * (int)mScrollIncrement;
			}
			else if (outColumn > outColumn2 + num - 1)
			{
				num2 = (outColumn - num + 1) * (int)mScrollIncrement;
			}
		}
		else if (outRow < outRow2)
		{
			num2 = outRow * (int)mScrollIncrement;
		}
		else if (outRow > outRow2 + num - 1)
		{
			num2 = (outRow - num + 1) * (int)mScrollIncrement;
		}
		if (immediate)
		{
			scrollbar.Value = num2;
			scrollbar.TargetValue = num2;
			mGrid.ScrollUnits(mbHorizontalScrolling ? Grid.Orientation.Horizontal : Grid.Orientation.Vertical, num2 - value);
		}
		else
		{
			scrollbar.TargetValue = num2;
		}
	}

	public void MakeItemVisible(int index)
	{
		int entriesCountI = EntriesCountI;
		if (entriesCountI != 0)
		{
			int num = index / entriesCountI;
			int num2 = index % entriesCountI;
			int column = (mbHorizontalScrolling ? num : num2);
			int row = (mbHorizontalScrolling ? num2 : num);
			mGrid.MakeCellVisible(column, row);
			int outColumn = 0;
			int outRow = 0;
			mGrid.GetFirstVisibleCell(ref outColumn, ref outRow);
			if (mbHorizontalScrolling)
			{
				mHScrollbar.Value = outColumn * (int)mScrollIncrement;
				mHScrollbar.TargetValue = mHScrollbar.Value;
			}
			else
			{
				mVScrollbar.Value = outRow * (int)mScrollIncrement;
				mVScrollbar.TargetValue = mVScrollbar.Value;
			}
		}
	}

	public int GetFirstVisibleItem()
	{
		if (EntriesCountI == 0)
		{
			return -1;
		}
		int outColumn = -1;
		int outRow = -1;
		if (mGrid.GetFirstVisibleCell(ref outColumn, ref outRow))
		{
			int num = (mbHorizontalScrolling ? outRow : outColumn);
			int num2 = (mbHorizontalScrolling ? outColumn : outRow);
			return num2 * EntriesCountI + num;
		}
		return -1;
	}

	private void SelectPolulateSelection()
	{
		if (mPopulateSelectionItem != null && mPopulateSelection >= 0)
		{
			if (mPopulateSelection >= Items.Count)
			{
				mPopulateSelection = Items.Count - 1;
			}
			List<ItemGridCellItem> range = Items.GetRange(0, mPopulateSelection + 1);
			range.Reverse();
			int num = mPopulateSelection;
			foreach (ItemGridCellItem item in range)
			{
				if (item.mTag is IComparable)
				{
					IComparable comparable = (IComparable)item.mTag;
					if (comparable.CompareTo(mPopulateSelectionItem) == 0)
					{
						SelectedItem = num;
						ShowSelectedItem(mPopulateSelectionShowImmediate);
						mPopulateSelection = -1;
						mPopulateSelectionItem = null;
						return;
					}
				}
				num--;
			}
		}
		mPopulateSelection = -1;
		mPopulateSelectionItem = null;
	}

	public bool SelectByComparableTag(IComparable target, bool bShowImmediate)
	{
		if (mPopulateCallback != null)
		{
			if (mPopulateEnumerable != null)
			{
				IEnumerator enumerator = mPopulateEnumerable.GetEnumerator();
				int num = 0;
				if (enumerator != null)
				{
					while (enumerator.MoveNext() && enumerator.Current != null)
					{
						if (enumerator.Current is IComparable comparable && comparable.CompareTo(target) == 0)
						{
							mPopulateSelection = num;
							mPopulateSelectionItem = target;
							mPopulateSelectionShowImmediate = bShowImmediate;
							return true;
						}
						num++;
					}
				}
			}
		}
		else
		{
			int num2 = 0;
			foreach (ItemGridCellItem item in Items)
			{
				if (item.mTag is IComparable)
				{
					IComparable comparable2 = (IComparable)item.mTag;
					if (comparable2.CompareTo(target) == 0)
					{
						SelectedItem = num2;
						ShowSelectedItem(bShowImmediate);
						return true;
					}
				}
				num2++;
			}
		}
		return false;
	}

	public override void Dispose()
	{
		if (mPopulateCallback != null)
		{
			Tick -= OnPopulateTick;
			mPopulateCallback = null;
			mPopulateEnumerator = null;
			mPopulateEnumerable = null;
		}
		if (mSubLayout != null)
		{
			mSubLayout.Shutdown();
			mSubLayout.Dispose();
			mSubLayout = null;
		}
		base.Dispose();
	}

	public override Tooltip CreateTooltip(Vector2 mousePosition, WindowBase mousedOverWindow, ref Vector2 tooltipPosition)
	{
		if (ForceCellTooltips)
		{
			int outColumn = 0;
			int outRow = 0;
			mousePosition -= Position + mGrid.Position;
			mGrid.DoCursorHitTest(mousePosition, ref outColumn, ref outRow);
			WindowBase cellWindow = mGrid.GetCellWindow(outColumn, outRow);
			object tag = mGrid.CellTags[outColumn, outRow];
			if (cellWindow != null)
			{
				object tag2 = cellWindow.Tag;
				cellWindow.Tag = tag;
				Tooltip result = cellWindow.CreateTooltip(mousePosition, mousedOverWindow, ref tooltipPosition);
				cellWindow.Tag = tag2;
				return result;
			}
		}
		return base.CreateTooltip(mousePosition, mousedOverWindow, ref tooltipPosition);
	}

	public override ulong ShouldShowTooltip(Vector2 mousePosition, WindowBase mousedOverWindow)
	{
		if (ForceCellTooltips)
		{
			int outColumn = 0;
			int outRow = 0;
			mousePosition -= Position + mGrid.Position;
			mGrid.DoCursorHitTest(mousePosition, ref outColumn, ref outRow);
			WindowBase cellWindow = mGrid.GetCellWindow(outColumn, outRow);
			_ = mGrid.CellTags[outColumn, outRow];
			if (cellWindow != null)
			{
				return cellWindow.ShouldShowTooltip(mousePosition, mousedOverWindow);
			}
		}
		return base.ShouldShowTooltip(mousePosition, mousedOverWindow);
	}
}
