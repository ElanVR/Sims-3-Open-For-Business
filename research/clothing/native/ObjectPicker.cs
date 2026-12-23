using System;
using System.Collections.Generic;
using Sims3.SimIFace;
using Sims3.UI.Controller;

namespace Sims3.UI;

public class ObjectPicker(uint winHandle) : Window(winHandle)
{
	public enum ColumnType
	{
		kThumbAndText,
		kThumbAndTextWithButton,
		kText,
		kRelationship,
		kThreeThumbs,
		kThreeThumbWithCount,
		kFourThumbs,
		kImageAndText,
		kThumb,
		kImage,
		kMoney,
		kFiveImage,
		kNumber
	}

	public enum ViewType
	{
		kLarge,
		kMedium,
		kSmall
	}

	public class ColumnInfo
	{
		public ColumnType ColumnType;

		public string TooltipText;

		public bool mbOverrideTextColor;

		public bool mbOverrideTextStyle;

		private Color mTextColor;

		private uint mTextStyle;

		public bool mOverrideSort;

		private int mSortValue = -1;

		public int SortValue
		{
			get
			{
				return mSortValue;
			}
			set
			{
				mOverrideSort = true;
				mSortValue = value;
			}
		}

		public Color TextColor
		{
			get
			{
				return mTextColor;
			}
			set
			{
				mbOverrideTextColor = true;
				mTextColor = value;
			}
		}

		public uint TextStyle
		{
			get
			{
				return mTextStyle;
			}
			set
			{
				mbOverrideTextStyle = true;
				mTextStyle = value;
			}
		}

		public ColumnInfo(ColumnType type)
		{
			ColumnType = type;
		}
	}

	public class ThumbColumn : ColumnInfo
	{
		public ThumbnailKey Thumbnail;

		public float ImageSize;

		public ThumbColumn(ThumbnailKey thumbnail)
			: base(ColumnType.kThumb)
		{
			Thumbnail = thumbnail;
			ImageSize = 0f;
		}

		public ThumbColumn(string modelName)
			: base(ColumnType.kThumb)
		{
			Thumbnail = new ThumbnailKey(UIUtils.GetModelResourceKey(modelName), ThumbnailSize.Medium);
			ImageSize = 0f;
		}

		public ThumbColumn(ThumbnailKey thumbnail, float imageSize)
			: base(ColumnType.kThumb)
		{
			Thumbnail = thumbnail;
			ImageSize = imageSize;
		}

		public ThumbColumn(string modelName, float imageSize)
			: base(ColumnType.kThumb)
		{
			Thumbnail = new ThumbnailKey(UIUtils.GetModelResourceKey(modelName), ThumbnailSize.Medium);
			ImageSize = imageSize;
		}
	}

	public class ImageColumn : ColumnInfo
	{
		public string ImageName;

		public float ImageSize;

		public Color ImageTintColor;

		public ImageColumn(string imageName)
			: base(ColumnType.kImage)
		{
			ImageName = imageName;
			ImageSize = 0f;
			ImageTintColor = new Color(uint.MaxValue);
		}

		public ImageColumn(string imageName, float imageSize)
			: base(ColumnType.kImage)
		{
			ImageName = imageName;
			ImageSize = imageSize;
			ImageTintColor = new Color(uint.MaxValue);
		}

		public ImageColumn(string imageName, float imageSize, Color imageTintColor)
			: base(ColumnType.kImage)
		{
			ImageName = imageName;
			ImageSize = imageSize;
			ImageTintColor = imageTintColor;
		}
	}

	public class ThumbAndTextColumn : ColumnInfo
	{
		public ThumbnailKey Thumbnail;

		public string BodyText;

		public float ImageSize;

		public bool ShowThumbnail = true;

		public ThumbAndTextColumn(ThumbnailKey thumbnail, string text, string tooltipText)
			: this(thumbnail, text, 0f)
		{
			TooltipText = tooltipText;
		}

		public ThumbAndTextColumn(ThumbnailKey thumbnail, string text)
			: this(thumbnail, text, 0f)
		{
		}

		public ThumbAndTextColumn(ThumbnailKey thumbnail, string text, float imageSize)
			: this(thumbnail, text, imageSize, bShowThumb: true)
		{
		}

		public ThumbAndTextColumn(ThumbnailKey thumbnail, string text, float imageSize, bool bShowThumb)
			: base(ColumnType.kThumbAndText)
		{
			Thumbnail = thumbnail;
			BodyText = text;
			ImageSize = imageSize;
			ShowThumbnail = bShowThumb;
		}

		public ThumbAndTextColumn(string modelName, string text)
			: this(modelName, text, 0f)
		{
		}

		public ThumbAndTextColumn(string modelName, string text, float imageSize)
			: this(modelName, text, imageSize, bShowThumb: true)
		{
		}

		public ThumbAndTextColumn(string modelName, string text, float imageSize, bool bShowThumb)
			: base(ColumnType.kThumbAndText)
		{
			Thumbnail = new ThumbnailKey(UIUtils.GetModelResourceKey(modelName), ThumbnailSize.Medium);
			BodyText = text;
			ImageSize = imageSize;
			ShowThumbnail = bShowThumb;
		}
	}

	public class ThumbAndTextWithButtonColumn : ThumbAndTextColumn
	{
		public bool ShowButton;

		public UIEventHandler<UIButtonClickEventArgs> ButtonCallback;

		public ThumbAndTextWithButtonColumn(ThumbnailKey thumbnail, string text, float imageSize, bool bShowThumb, bool bShowButton, UIEventHandler<UIButtonClickEventArgs> buttonCallback)
			: base(thumbnail, text, imageSize, bShowThumb)
		{
			ShowButton = bShowButton;
			ButtonCallback = buttonCallback;
			ColumnType = ColumnType.kThumbAndTextWithButton;
		}
	}

	public class ImageAndTextColumn : ColumnInfo
	{
		public string ImageName;

		public string BodyText;

		public float ImageSize;

		public ImageAndTextColumn(string imageName, string text)
			: base(ColumnType.kImageAndText)
		{
			ImageName = imageName;
			BodyText = text;
			ImageSize = 0f;
		}

		public ImageAndTextColumn(string imageName, string text, float imageSize)
			: base(ColumnType.kImageAndText)
		{
			ImageName = imageName;
			BodyText = text;
			ImageSize = imageSize;
		}
	}

	public class ThreeThumbColumn : ColumnInfo
	{
		public ThumbnailKey[] Thumbnails;

		public string[] TipTexts;

		public ThreeThumbColumn(ThumbnailKey[] thumbnails, string[] tipTexts)
			: base(ColumnType.kThreeThumbs)
		{
			Thumbnails = thumbnails;
			TipTexts = tipTexts;
		}

		public ThreeThumbColumn(string[] modelNames, string[] tipTexts)
			: base(ColumnType.kThreeThumbs)
		{
			Thumbnails = new ThumbnailKey[3];
			for (int i = 0; i < 3 && modelNames[i] != null; i++)
			{
				ref ThumbnailKey reference = ref Thumbnails[i];
				reference = new ThumbnailKey(UIUtils.GetModelResourceKey(modelNames[i]), ThumbnailSize.Small);
			}
			TipTexts = tipTexts;
		}
	}

	public class ThreeThumbWithCountColumn : ColumnInfo
	{
		public ThumbnailKey[] Thumbnails;

		public string[] TipTexts;

		public int[] Counts;

		public ThreeThumbWithCountColumn(ThumbnailKey[] thumbnails, string[] tipTexts, int[] counts)
			: base(ColumnType.kThreeThumbWithCount)
		{
			Thumbnails = thumbnails;
			TipTexts = tipTexts;
			Counts = counts;
		}

		public ThreeThumbWithCountColumn(string[] modelNames, string[] tipTexts, int[] counts)
			: base(ColumnType.kThreeThumbWithCount)
		{
			Thumbnails = new ThumbnailKey[3];
			for (int i = 0; i < 3 && modelNames[i] != null; i++)
			{
				ref ThumbnailKey reference = ref Thumbnails[i];
				reference = new ThumbnailKey(UIUtils.GetModelResourceKey(modelNames[i]), ThumbnailSize.Small);
			}
			TipTexts = tipTexts;
			Counts = counts;
		}
	}

	public class FourThumbColumn : ColumnInfo
	{
		public ThumbnailKey[] Thumbnails;

		public string[] TipTexts;

		public FourThumbColumn(ThumbnailKey[] thumbnails, string[] tipTexts)
			: base(ColumnType.kFourThumbs)
		{
			Thumbnails = thumbnails;
			TipTexts = tipTexts;
		}

		public FourThumbColumn(string[] modelNames, string[] tipTexts)
			: base(ColumnType.kFourThumbs)
		{
			Thumbnails = new ThumbnailKey[4];
			for (int i = 0; i < 4 && modelNames[i] != null; i++)
			{
				ref ThumbnailKey reference = ref Thumbnails[i];
				reference = new ThumbnailKey(UIUtils.GetModelResourceKey(modelNames[i]), ThumbnailSize.Small);
			}
			TipTexts = tipTexts;
		}
	}

	public class FiveImageColumn : ColumnInfo
	{
		private const int kMaxImageCount = 5;

		public ThumbnailKey[] Thumbnails;

		public string[] TipTexts;

		public FiveImageColumn(ulong imageHash, int count)
			: base(ColumnType.kFiveImage)
		{
			if (count > 5)
			{
				count = 5;
			}
			Thumbnails = new ThumbnailKey[5];
			TipTexts = new string[5];
			for (int i = 0; i < count; i++)
			{
				ref ThumbnailKey reference = ref Thumbnails[i];
				reference = new ThumbnailKey(new ResourceKey(imageHash, 796721156u, 0u), ThumbnailSize.Small);
				TipTexts[i] = string.Empty;
			}
			for (int j = count; j < 5; j++)
			{
				ref ThumbnailKey reference2 = ref Thumbnails[j];
				reference2 = ThumbnailKey.kInvalidThumbnailKey;
				TipTexts[j] = string.Empty;
			}
		}
	}

	public class TextColumn : ColumnInfo
	{
		public string BodyText;

		public TextColumn(string text)
			: base(ColumnType.kText)
		{
			BodyText = text;
		}
	}

	public class MoneyColumn : ColumnInfo
	{
		public int Value;

		public MoneyColumn(int value)
			: base(ColumnType.kMoney)
		{
			Value = value;
		}
	}

	public class NumberColumn : ColumnInfo
	{
		public int Value;

		public NumberColumn(int value)
			: base(ColumnType.kNumber)
		{
			Value = value;
		}
	}

	public class RelationshipColumn : ColumnInfo
	{
		public float Relationship;

		public string RelationshipText;

		public LongTermRelationshipTypes LtrType;

		public bool bFillInfo = true;

		public bool IsPetToPetRelType;

		public RelationshipColumn(bool isPetToPetRel)
			: base(ColumnType.kRelationship)
		{
			bFillInfo = false;
			Relationship = 0f;
			RelationshipText = string.Empty;
			LtrType = LongTermRelationshipTypes.Undefined;
			IsPetToPetRelType = isPetToPetRel;
		}

		public RelationshipColumn(float relationship, string relationshipText, LongTermRelationshipTypes ltrType, bool isPetToPetRel)
			: base(ColumnType.kRelationship)
		{
			Relationship = relationship;
			RelationshipText = relationshipText;
			LtrType = ltrType;
			IsPetToPetRelType = isPetToPetRel;
		}

		public RelationshipColumn(float relationship, string relationshipText, bool isPetToPetRel)
			: base(ColumnType.kRelationship)
		{
			Relationship = relationship;
			RelationshipText = relationshipText;
			LtrType = LongTermRelationshipTypes.Undefined;
			IsPetToPetRelType = isPetToPetRel;
		}
	}

	public class RowInfo
	{
		public object Item;

		public List<ColumnInfo> ColumnInfo;

		public bool HasTextColorChanged;

		private Color mTextColor;

		public bool HasTextStyleChanged;

		private uint mTextStyle;

		public Color TextColor
		{
			get
			{
				return mTextColor;
			}
			set
			{
				mTextColor = value;
				HasTextColorChanged = true;
			}
		}

		public uint TextStyle
		{
			get
			{
				return mTextStyle;
			}
			set
			{
				mTextStyle = value;
				HasTextStyleChanged = true;
			}
		}

		public RowInfo(object item, List<ColumnInfo> columnInfo)
		{
			Item = item;
			ColumnInfo = columnInfo;
		}
	}

	public class HeaderInfo
	{
		public const int kDefaultHeaderWidth = 250;

		public string HeaderTextId;

		public string HeaderTooltipId;

		public int Width;

		public bool TextIsImage;

		public HeaderInfo(string headerTextId, string headerTooltipId)
		{
			HeaderTextId = headerTextId;
			HeaderTooltipId = headerTooltipId;
			Width = -1;
			TextIsImage = false;
		}

		public HeaderInfo(string headerTextId, string headerTooltipId, int width)
		{
			HeaderTextId = headerTextId;
			HeaderTooltipId = headerTooltipId;
			Width = width;
			TextIsImage = false;
		}

		public HeaderInfo(string headerTextId, string headerTooltipId, int width, bool bTextIsImage)
		{
			HeaderTextId = headerTextId;
			HeaderTooltipId = headerTooltipId;
			Width = width;
			TextIsImage = bTextIsImage;
		}
	}

	public class TabInfo
	{
		public string ImageName;

		public ProductVersion ImageProductVersion;

		public string TabText;

		public List<RowInfo> RowInfo;

		public uint MinRowHeight;

		public TabInfo(string imageName, string tabText, List<RowInfo> rowInfo)
			: this(imageName, ProductVersion.BaseGame, tabText, rowInfo)
		{
		}

		public TabInfo(string imageName, ProductVersion imageProductVersion, string tabText, List<RowInfo> rowInfo)
		{
			ImageName = imageName;
			ImageProductVersion = imageProductVersion;
			TabText = tabText;
			RowInfo = rowInfo;
			MinRowHeight = 0u;
		}
	}

	public class PickerRowController
	{
		private TableRow mRow;

		private TableContainer mTable;

		private RowInfo mRowInfo;

		public RowInfo Item => mRowInfo;

		public PickerRowController(TableRow row, TableContainer table, RowInfo rowInfo)
		{
			mRow = row;
			mTable = table;
			mRowInfo = rowInfo;
			List<CellController> cellControllers = mRow.CellControllers;
			List<WindowBase> cellWindows = mRow.CellWindows;
			int count = rowInfo.ColumnInfo.Count;
			bool flag = false;
			for (int i = 0; i < count; i++)
			{
				ColumnInfo columnInfo = rowInfo.ColumnInfo[i];
				if (!string.IsNullOrEmpty(columnInfo.TooltipText))
				{
					cellWindows[i].TooltipText = columnInfo.TooltipText;
				}
				int count2 = cellControllers.Count;
				switch (columnInfo.ColumnType)
				{
				case ColumnType.kThumb:
				{
					ThumbColumn thumbColumn = columnInfo as ThumbColumn;
					TableThumbAndTextController tableThumbAndTextController = new TableThumbAndTextController(cellWindows[i])
					{
						Entry = "",
						Thumbnail = thumbColumn.Thumbnail
					};
					if (thumbColumn.ImageSize != 0f)
					{
						tableThumbAndTextController.ImageSize = thumbColumn.ImageSize;
					}
					cellControllers.Add(tableThumbAndTextController);
					break;
				}
				case ColumnType.kImage:
				{
					ImageColumn imageColumn = columnInfo as ImageColumn;
					TableIconAndTextController tableIconAndTextController2 = new TableIconAndTextController(cellWindows[i])
					{
						Entry = "",
						Icon = (string.IsNullOrEmpty(imageColumn.ImageName) ? ResourceKey.kInvalidResourceKey : ResourceKey.CreatePNGKey(imageColumn.ImageName, 0u)),
						ImageTintColor = imageColumn.ImageTintColor
					};
					if (imageColumn.ImageSize != 0f)
					{
						tableIconAndTextController2.ImageSize = imageColumn.ImageSize;
					}
					cellControllers.Add(tableIconAndTextController2);
					break;
				}
				case ColumnType.kThumbAndText:
				{
					ThumbAndTextColumn thumbAndTextColumn = columnInfo as ThumbAndTextColumn;
					TableThumbAndTextController tableThumbAndTextController2 = new TableThumbAndTextController(cellWindows[i])
					{
						Entry = thumbAndTextColumn.BodyText,
						Thumbnail = thumbAndTextColumn.Thumbnail,
						ThumbnailVisible = thumbAndTextColumn.ShowThumbnail
					};
					if (thumbAndTextColumn.ImageSize != 0f)
					{
						tableThumbAndTextController2.ImageSize = thumbAndTextColumn.ImageSize;
					}
					if (CheckForTextColorChange(thumbAndTextColumn, rowInfo, out var color3))
					{
						tableThumbAndTextController2.Color = color3;
					}
					if (CheckForTextStyleChange(thumbAndTextColumn, rowInfo, out var textStyle3))
					{
						tableThumbAndTextController2.TextStyle = textStyle3;
					}
					cellControllers.Add(tableThumbAndTextController2);
					break;
				}
				case ColumnType.kThumbAndTextWithButton:
				{
					ThumbAndTextWithButtonColumn thumbAndTextWithButtonColumn = columnInfo as ThumbAndTextWithButtonColumn;
					TableThumbAndTextWithButtonController tableThumbAndTextWithButtonController = new TableThumbAndTextWithButtonController(cellWindows[i])
					{
						Entry = thumbAndTextWithButtonColumn.BodyText,
						Thumbnail = thumbAndTextWithButtonColumn.Thumbnail,
						ThumbnailVisible = thumbAndTextWithButtonColumn.ShowThumbnail
					};
					if (thumbAndTextWithButtonColumn.ImageSize != 0f)
					{
						tableThumbAndTextWithButtonController.ImageSize = thumbAndTextWithButtonColumn.ImageSize;
					}
					if (CheckForTextColorChange(thumbAndTextWithButtonColumn, rowInfo, out var color4))
					{
						tableThumbAndTextWithButtonController.Color = color4;
					}
					if (CheckForTextStyleChange(thumbAndTextWithButtonColumn, rowInfo, out var textStyle4))
					{
						tableThumbAndTextWithButtonController.TextStyle = textStyle4;
					}
					tableThumbAndTextWithButtonController.ButtonVisible = thumbAndTextWithButtonColumn.ShowButton;
					tableThumbAndTextWithButtonController.ButtonCallback = thumbAndTextWithButtonColumn.ButtonCallback;
					cellControllers.Add(tableThumbAndTextWithButtonController);
					break;
				}
				case ColumnType.kImageAndText:
				{
					ImageAndTextColumn imageAndTextColumn = columnInfo as ImageAndTextColumn;
					TableIconAndTextController tableIconAndTextController = new TableIconAndTextController(cellWindows[i])
					{
						Entry = imageAndTextColumn.BodyText,
						Icon = ResourceKey.CreatePNGKey(imageAndTextColumn.ImageName, 0u)
					};
					if (imageAndTextColumn.ImageSize != 0f)
					{
						tableIconAndTextController.ImageSize = imageAndTextColumn.ImageSize;
					}
					cellControllers.Add(tableIconAndTextController);
					break;
				}
				case ColumnType.kThreeThumbs:
				{
					ThreeThumbColumn threeThumbColumn = columnInfo as ThreeThumbColumn;
					cellControllers.Add(new TableMultiThumbController(cellWindows[i], 3)
					{
						ToolTips = threeThumbColumn.TipTexts,
						Thumbnails = threeThumbColumn.Thumbnails
					});
					break;
				}
				case ColumnType.kThreeThumbWithCount:
				{
					ThreeThumbWithCountColumn threeThumbWithCountColumn = columnInfo as ThreeThumbWithCountColumn;
					cellControllers.Add(new TableMultiThumbWithCountsController(cellWindows[i], 3)
					{
						ToolTips = threeThumbWithCountColumn.TipTexts,
						Thumbnails = threeThumbWithCountColumn.Thumbnails,
						Counts = threeThumbWithCountColumn.Counts
					});
					break;
				}
				case ColumnType.kFourThumbs:
				{
					FourThumbColumn fourThumbColumn = columnInfo as FourThumbColumn;
					cellControllers.Add(new TableMultiThumbController(cellWindows[i], 4)
					{
						ToolTips = fourThumbColumn.TipTexts,
						Thumbnails = fourThumbColumn.Thumbnails
					});
					break;
				}
				case ColumnType.kFiveImage:
				{
					FiveImageColumn fiveImageColumn = columnInfo as FiveImageColumn;
					cellControllers.Add(new TableMultiThumbController(cellWindows[i], 5)
					{
						ToolTips = fiveImageColumn.TipTexts,
						Thumbnails = fiveImageColumn.Thumbnails
					});
					break;
				}
				case ColumnType.kText:
				{
					TextColumn textColumn = columnInfo as TextColumn;
					TableTextController tableTextController = new TableTextController(cellWindows[i])
					{
						Entry = textColumn.BodyText
					};
					if (CheckForTextColorChange(textColumn, rowInfo, out var color))
					{
						tableTextController.Color = color;
					}
					if (CheckForTextStyleChange(textColumn, rowInfo, out var textStyle))
					{
						tableTextController.TextStyle = textStyle;
					}
					cellControllers.Add(tableTextController);
					break;
				}
				case ColumnType.kMoney:
				{
					MoneyColumn moneyColumn = columnInfo as MoneyColumn;
					TableMoneyController tableMoneyController = new TableMoneyController(cellWindows[i])
					{
						Number = moneyColumn.Value
					};
					if (CheckForTextColorChange(moneyColumn, rowInfo, out var color5))
					{
						tableMoneyController.Color = color5;
					}
					if (CheckForTextStyleChange(moneyColumn, rowInfo, out var textStyle5))
					{
						tableMoneyController.TextStyle = textStyle5;
					}
					cellControllers.Add(tableMoneyController);
					break;
				}
				case ColumnType.kNumber:
				{
					NumberColumn numberColumn = columnInfo as NumberColumn;
					TableNumberController tableNumberController = new TableNumberController(cellWindows[i])
					{
						Number = numberColumn.Value
					};
					if (CheckForTextColorChange(numberColumn, rowInfo, out var color2))
					{
						tableNumberController.Color = color2;
					}
					if (CheckForTextStyleChange(numberColumn, rowInfo, out var textStyle2))
					{
						tableNumberController.TextStyle = textStyle2;
					}
					cellControllers.Add(tableNumberController);
					break;
				}
				case ColumnType.kRelationship:
				{
					RelationshipColumn relationshipColumn = columnInfo as RelationshipColumn;
					TableRelationshipController tableRelationshipController = new TableRelationshipController(cellWindows[i], enableCheats: false)
					{
						Number = relationshipColumn.Relationship
					};
					if (relationshipColumn.bFillInfo)
					{
						if (relationshipColumn.LtrType == LongTermRelationshipTypes.Undefined)
						{
							tableRelationshipController.Entry = relationshipColumn.RelationshipText;
						}
						else
						{
							cellWindows[i].Tag = relationshipColumn;
							cellWindows[i].CreateTooltipCallbackFunction = ShowRelationshipTooltip;
							tableRelationshipController.SetRelationshipImage(relationshipColumn.LtrType, relationshipColumn.IsPetToPetRelType);
							tableRelationshipController.ImageSize = 32f;
							flag = true;
						}
					}
					else
					{
						tableRelationshipController.SetRelationshipImage(LongTermRelationshipTypes.Undefined, relationshipColumn.IsPetToPetRelType);
						tableRelationshipController.ImageSize = 16f;
					}
					cellControllers.Add(tableRelationshipController);
					break;
				}
				}
				if (columnInfo.mOverrideSort && count2 != cellControllers.Count)
				{
					cellControllers[count2].SortValue = columnInfo.SortValue;
				}
			}
			if (flag)
			{
				mRow.RowChanged += OnRowChanged;
			}
		}

		private bool CheckForTextColorChange(ColumnInfo columnInfo, RowInfo rowInfo, out Color color)
		{
			bool result = false;
			if (columnInfo.mbOverrideTextColor)
			{
				color = columnInfo.TextColor;
				result = true;
			}
			else if (rowInfo.HasTextColorChanged)
			{
				color = rowInfo.TextColor;
				result = true;
			}
			else
			{
				color = default;
			}
			return result;
		}

		private bool CheckForTextStyleChange(ColumnInfo columnInfo, RowInfo rowInfo, out uint textStyle)
		{
			bool result = false;
			if (columnInfo.mbOverrideTextStyle)
			{
				textStyle = columnInfo.TextStyle;
				result = true;
			}
			else if (rowInfo.HasTextStyleChanged)
			{
				textStyle = rowInfo.TextStyle;
				result = true;
			}
			else
			{
				textStyle = uint.MaxValue;
			}
			return result;
		}

		private void OnRowChanged(TableRow.UpdateFlags flag)
		{
			if ((flag & TableRow.UpdateFlags.kDeleteThis) != 0)
			{
				mRow.RowChanged -= OnRowChanged;
				return;
			}
			List<WindowBase> cellWindows = mRow.CellWindows;
			int count = mRowInfo.ColumnInfo.Count;
			for (int i = 0; i < count; i++)
			{
				ColumnInfo columnInfo = mRowInfo.ColumnInfo[i];
				if (columnInfo.ColumnType == ColumnType.kRelationship)
				{
					RelationshipColumn relationshipColumn = columnInfo as RelationshipColumn;
					if (relationshipColumn.bFillInfo && relationshipColumn.LtrType != LongTermRelationshipTypes.Undefined)
					{
						cellWindows[i].CreateTooltipCallbackFunction = null;
						cellWindows[i].CreateTooltipCallbackFunction = ShowRelationshipTooltip;
						cellWindows[i].Tag = null;
						cellWindows[i].Tag = relationshipColumn;
					}
				}
			}
		}

		private Tooltip ShowRelationshipTooltip(Vector2 mousePosition, WindowBase parent, ref Vector2 tooltipPosition)
		{
			if (parent.Tag is RelationshipColumn relationshipColumn)
			{
				return new RelationshipTooltip(relationshipColumn.Relationship, relationshipColumn.RelationshipText);
			}
			return null;
		}
	}

	public delegate List<HeaderInfo> GetHeaderInfo(int page);

	public delegate void ObjectPickerSelectionChanged(List<RowInfo> selectedRows);

	private const int ITEM_TABLE = 99576784;

	private const int TABS = 99576787;

	private const int SORT_TEXT = 99576788;

	private const int VIEW_BUTTON = 99576789;

	private const int BACK_PANEL = 99576790;

	private const int COMBO_BOX = 99576791;

	private const float kNoHeaderOffset = 50f;

	private const float kColumnHeight = 20f;

	private List<TabInfo> mItems;

	private List<HeaderInfo> mHeaders;

	private int mSortedTab = -1;

	private ViewType mView;

	private uint mTotalRowHeight;

	private float mHeaderHeight;

	private GetHeaderInfo mGetHeaderInfo;

	private bool mUseComboBox;

	private bool mShowHeaders = true;

	private bool mSortTextVisible = true;

	private bool mIsViewTypeToggle;

	private bool mResizePickerToFitTable;

	private List<RowInfo> mSelectedItems = new List<RowInfo>();

	private TableContainer mTable;

	private TabContainer mTabs;

	private ComboBox mComboBox;

	private Text mSortText;

	private Button mViewButton;

	public TableContainer ObjectTable => mTable;

	public Rect TabArea => mTabs.Area;

	public Rect TableArea => mTable.Area;

	public bool SizeToggle
	{
		set
		{
			mViewButton.Visible = value;
		}
	}

	public bool ViewTypeToggle
	{
		set
		{
			mIsViewTypeToggle = value;
		}
	}

	public bool ResizePickerToFitTable
	{
		set
		{
			mResizePickerToFitTable = value;
		}
	}

	public bool ComboBox
	{
		set
		{
			mUseComboBox = value;
			mComboBox.Visible = value;
			mTabs.Visible = !value;
			mSortText.Visible = !value;
		}
	}

	public GetHeaderInfo GetHeaderInfoCallback
	{
		set
		{
			mGetHeaderInfo = value;
		}
	}

	public List<RowInfo> Selected
	{
		get
		{
			int numberRows = mTable.NumberRows;
			List<RowInfo> list = null;
			for (int i = 0; i < numberRows; i++)
			{
				if (!mTable.IsRowSelected(i))
				{
					continue;
				}
				TableRow row = mTable.GetRow(i);
				if (row != null && row.RowController is PickerRowController pickerRowController)
				{
					if (list == null)
					{
						list = new List<RowInfo>();
					}
					list.Add(pickerRowController.Item);
				}
			}
			return list;
		}
		set
		{
			if (value == null || value.Count <= 0)
			{
				return;
			}
			for (int i = 0; i < mTable.NumberRows; i++)
			{
				TableRow row = mTable.GetRow(i);
				if (row.RowController is PickerRowController pickerRowController && value.Contains(pickerRowController.Item))
				{
					mTable.SelectedItem = i;
					mTable.FireTableChanged();
				}
			}
		}
	}

	public bool ShowHeaders
	{
		get
		{
			return mShowHeaders;
		}
		set
		{
			mShowHeaders = value;
		}
	}

	public bool ShowToggle
	{
		get
		{
			return mViewButton.Visible;
		}
		set
		{
			mViewButton.Visible = value;
		}
	}

	public bool BGVisible
	{
		get
		{
			return mTable.BGVisible;
		}
		set
		{
			mTable.BGVisible = value;
		}
	}

	public Rect Gutter
	{
		get
		{
			return mTable.Gutter;
		}
		set
		{
			mTable.Gutter = value;
		}
	}

	public string BGImage
	{
		set
		{
			mTable.BGImage = value;
		}
	}

	public bool CaptionVisible
	{
		set
		{
			mSortText.Visible = value;
			mSortTextVisible = value;
		}
	}

	public event ObjectPickerSelectionChanged SelectionChanged;

	public event ObjectPickerSelectionChanged RowSelected;

	public event VoidEventHandler TablePopulationComplete;

	public event UIEventHandler<UIMouseEventArgs> InternalMouseWheel;

	public override void PreInit()
	{
		ResourceKey resKey = ResourceKey.CreateUILayoutKey("ObjectPicker", 0u);
		UIManager.LoadLayoutAndAddToWindow(resKey, this);
		mTable = GetChildByID(99576784u, recursive: true) as TableContainer;
		mTabs = GetChildByID(99576787u, recursive: true) as TabContainer;
		mSortText = GetChildByID(99576788u, recursive: true) as Text;
		mViewButton = GetChildByID(99576789u, recursive: true) as Button;
		mComboBox = GetChildByID(99576791u, recursive: true) as ComboBox;
	}

	public override void Init()
	{
		mViewButton.Click += OnViewClick;
		mTotalRowHeight = (uint)(Area.Height - mTable.Area.TopLeft.y);
		mHeaderHeight = Area.Height - (float)mTotalRowHeight;
		mTable.InternalGrid.MouseUp += OnMouseUp;
		mTable.InternalMouseWheel += OnMouseWheel;
		mComboBox.MouseWheel += OnMouseWheel;
		mTable.ColumnDividerSpace = false;
	}

	public void Populate(List<TabInfo> listObjs, List<HeaderInfo> headers, int numSelectableRows)
	{
		mTable.NumSelectableRows = numSelectableRows;
		mSelectedItems.Clear();
		if (listObjs != null)
		{
			mItems = listObjs;
			mHeaders = headers;
			mComboBox.SelectionChange -= OnSelectionChange;
			mTabs.TabSelect -= OnTabSelect;
			mTabs.RemoveAllTabs();
			if (mItems.Count == 1)
			{
				mTabs.Visible = false;
				mComboBox.Visible = false;
				if (mSortTextVisible)
				{
					mSortText.Visible = true;
				}
			}
			else if (mUseComboBox)
			{
				mComboBox.Visible = true;
			}
			else
			{
				mTabs.Visible = true;
				if (mSortTextVisible)
				{
					mSortText.Visible = true;
				}
			}
			if (mGetHeaderInfo == null || mGetHeaderInfo(2) == null)
			{
				mSortedTab = 0;
				RepopulateHeaders();
				mTable.Flush();
			}
			mSortedTab = -1;
			mComboBox.ValueList.Clear();
			for (int i = 0; i < mItems.Count; i++)
			{
				ResourceKey resKey = ResourceKey.CreateUILayoutKey("FilterTabControlInstance", 0u);
				TabControl tabControl = UIManager.LoadLayout(resKey).GetWindowByExportID(1) as TabControl;
				_ = tabControl.Area;
				mTabs.AddTab(tabControl);
				tabControl.TooltipText = mItems[i].TabText;
				string imageName = mItems[i].ImageName;
				ProductVersion imageProductVersion = mItems[i].ImageProductVersion;
				ResourceKey resKey2 = ((imageName != string.Empty) ? ResourceKey.CreatePNGKey(imageName, ResourceUtils.ProductVersionToGroupId(imageProductVersion)) : new ResourceKey(0uL, 0u, 0u));
				tabControl.Icon = UIManager.LoadUIImage(resKey2);
				tabControl.Tag = i;
				mComboBox.ValueList.Add(mItems[i].TabText, tabControl);
			}
			mComboBox.CurrentSelection = 0u;
			mComboBox.SelectionChange += OnSelectionChange;
			mTabs.TabSelect += OnTabSelect;
			mTabs.Flush();
			mTable.Flush();
			Rect area = Area;
			area.BottomRight = area.TopLeft + mTable.Area.BottomRight;
			Area = area;
			area = mTabs.Area;
			area.Width = Area.Width;
			mTabs.Area = area;
			mTabs.Flush();
		}
		else
		{
			mItems = null;
			mHeaders = null;
			mTable.ClearColumns();
		}
	}

	private void RepopulateHeaders()
	{
		int num = 0;
		mTable.ClearColumns();
		uint num2 = mItems[mSortedTab].MinRowHeight;
		int num3 = 0;
		_ = mHeaders.Count;
		for (num = 0; num < mHeaders.Count; num++)
		{
			ResourceKey resKey = ResourceKey.CreateUILayoutKey("ColumnControlInstance", 0u);
			ColumnControl columnControl = UIManager.LoadLayout(resKey).GetWindowByExportID(1) as ColumnControl;
			if (!mShowHeaders)
			{
				columnControl.Visible = false;
			}
			mTable.AddColumn(columnControl);
			if (!mHeaders[num].TextIsImage)
			{
				columnControl.HeaderCaptionId = mHeaders[num].HeaderTextId;
			}
			else
			{
				columnControl.ImageName = mHeaders[num].HeaderTextId;
				columnControl.HeaderCaptionId = "none";
			}
			columnControl.HeaderTooltipTextId = mHeaders[num].HeaderTooltipId;
			int num4 = 0;
			if (mItems[mSortedTab].RowInfo.Count > 0)
			{
				ColumnInfo columnInfo = mItems[mSortedTab].RowInfo[0].ColumnInfo[num];
				switch (columnInfo.ColumnType)
				{
				case ColumnType.kThumb:
					num4 = 50;
					columnControl.LayoutName = "TableThumb";
					num2 = Math.Max(num2, 50u);
					break;
				case ColumnType.kImage:
					num4 = 50;
					columnControl.LayoutName = "TableThumbNoFrame";
					num2 = Math.Max(num2, 50u);
					break;
				case ColumnType.kThumbAndText:
				case ColumnType.kImageAndText:
					num4 = 150;
					switch (mView)
					{
					case ViewType.kLarge:
						columnControl.LayoutName = "TableBorderThumbAndText";
						num2 = Math.Max(num2, 50u);
						break;
					case ViewType.kMedium:
						columnControl.LayoutName = "TableThumb";
						num2 = Math.Max(num2, 50u);
						break;
					case ViewType.kSmall:
						columnControl.LayoutName = "TableText";
						num2 = Math.Max(num2, 20u);
						break;
					}
					break;
				case ColumnType.kThumbAndTextWithButton:
					num4 = 150;
					columnControl.LayoutName = "TableBorderThumbAndTextWithButton";
					num2 = Math.Max(num2, 50u);
					break;
				case ColumnType.kFourThumbs:
					num4 = 65;
					columnControl.LayoutName = "TableFourThumb";
					num2 = Math.Max(num2, 60u);
					break;
				case ColumnType.kFiveImage:
					num4 = 160;
					columnControl.LayoutName = "TableFiveThumb";
					num2 = Math.Max(num2, 40u);
					break;
				case ColumnType.kThreeThumbs:
					num4 = 92;
					columnControl.LayoutName = "TableThreeThumb";
					num2 = Math.Max(num2, 40u);
					break;
				case ColumnType.kThreeThumbWithCount:
					num4 = 92;
					columnControl.LayoutName = "TableThreeThumbWithCounts";
					num2 = Math.Max(num2, 40u);
					break;
				case ColumnType.kText:
					num4 = 100;
					num2 = Math.Max(num2, 20u);
					columnControl.LayoutName = "TableTextCenter";
					break;
				case ColumnType.kMoney:
					num4 = 65;
					num2 = Math.Max(num2, 20u);
					columnControl.LayoutName = "TableTextCenter";
					break;
				case ColumnType.kNumber:
					num4 = 65;
					num2 = Math.Max(num2, 20u);
					columnControl.LayoutName = "TableTextCenter";
					break;
				case ColumnType.kRelationship:
				{
					RelationshipColumn relationshipColumn = columnInfo as RelationshipColumn;
					if (relationshipColumn.LtrType == LongTermRelationshipTypes.Undefined && relationshipColumn.bFillInfo)
					{
						num4 = 125;
						num2 = Math.Max(num2, 30u);
						columnControl.LayoutName = "TableRelationship";
					}
					else
					{
						num4 = 40;
						num2 = Math.Max(num2, 32u);
						columnControl.LayoutName = "TableThumbNoFrame";
					}
					break;
				}
				}
			}
			else
			{
				num2 = 20u;
				num4 = 200;
			}
			if (mHeaders[num].Width > 0)
			{
				num4 = mHeaders[num].Width;
			}
			float num5 = Area.Width - mTable.ScrollBarWidth - mTable.ScrollbarPadding;
			if (num == mHeaders.Count - 1 && (float)(num3 + num4) < num5)
			{
				num4 = (int)num5 - num3;
			}
			num3 += num4;
			columnControl.Area = new Rect(0f, mTable.Gutter.TopLeft.y, num4, 20f);
		}
		mTable.RowHeight = num2;
		Rect gutter = mTable.Gutter;
		uint num6 = mTotalRowHeight - (uint)gutter.TopLeft.y - (uint)gutter.BottomRight.y;
		mTable.VisibleRows = num6 / (num2 + 1);
		mTable.Flush();
	}

	private bool RepopulateTable()
	{
		bool result = true;
		if (mSortedTab >= 0)
		{
			if (mGetHeaderInfo != null)
			{
				List<HeaderInfo> list = mGetHeaderInfo(mSortedTab + 1);
				if (list != null)
				{
					mHeaders = list;
				}
			}
			RepopulateHeaders();
			mTable.Flush();
			mTable.Clear();
			TabInfo tabInfo = mItems[mSortedTab];
			if (mResizePickerToFitTable)
			{
				mTable.VisibleRows = (uint)tabInfo.RowInfo.Count;
			}
			result = mTable.BeginPopulating(CreateRow, tabInfo.RowInfo, 15);
		}
		return result;
	}

	private bool CreateRow(TableContainer table, TableRow newRow, object context)
	{
		if (context != null && context is RowInfo)
		{
			RowInfo rowInfo = context as RowInfo;
			PickerRowController rowController = new PickerRowController(newRow, mTable, rowInfo);
			newRow.RowController = rowController;
			mTable.AddRow(newRow);
			return true;
		}
		mTable.ClearSelection();
		if (mResizePickerToFitTable)
		{
			float num = 20f;
			if (mTable.NumberRows > 0)
			{
				num += (float)(mTable.RowHeight * mTable.VisibleRows);
			}
			Rect area = mTable.Area;
			area.Height = num;
			mTable.Area = area;
			area = Area;
			area.Height = mHeaderHeight + num;
			Area = area;
		}
		return false;
	}

	private void OnTabSelect(TabControl oldTab, TabControl newTab)
	{
		int num = (int)newTab.Tag;
		if (mSortedTab != num)
		{
			mSortedTab = num;
			mSortText.Caption = mItems[mSortedTab].TabText;
			mTable.mPopulationCompletedCallback += OnPopulationComplete;
			if (RepopulateTable())
			{
				OnPopulationComplete();
			}
		}
	}

	private void OnSelectionChange(WindowBase sender, UISelectionChangeEventArgs eventArgs)
	{
		ComboBox comboBox = sender as ComboBox;
		if (comboBox != null)
		{
			mTabs.SelectTab((TabControl)comboBox.EntryTags[(int)eventArgs.NewIndex]);
		}
	}

	private void OnViewClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		int numberRows = mTable.NumberRows;
		mSelectedItems.Clear();
		for (int i = 0; i < numberRows; i++)
		{
			if (mTable.IsRowSelected(i))
			{
				TableRow row = mTable.GetRow(mTable.SelectedItem);
				if (row != null && row.RowController is PickerRowController pickerRowController)
				{
					mSelectedItems.Add(pickerRowController.Item);
				}
			}
		}
		if (mIsViewTypeToggle)
		{
			mView = ((mView != ViewType.kSmall) ? ViewType.kSmall : ViewType.kLarge);
		}
		else
		{
			mView++;
			if (mView > ViewType.kSmall)
			{
				mView = ViewType.kLarge;
			}
		}
		RepopulateHeaders();
		mTable.mPopulationCompletedCallback += OnPopulationComplete;
		if (RepopulateTable())
		{
			OnPopulationComplete();
		}
		eventArgs.Handled = true;
	}

	private void OnPopulationComplete()
	{
		if (mSelectedItems.Count > 0)
		{
			for (int i = 0; i < mTable.NumberRows; i++)
			{
				TableRow row = mTable.GetRow(i);
				if (row.RowController is PickerRowController pickerRowController && mSelectedItems.Contains(pickerRowController.Item))
				{
					mTable.SelectedItem = i;
					mTable.FireTableChanged();
				}
			}
			mSelectedItems.Clear();
		}
		mTable.Flush();
		Rect area = Area;
		area.BottomRight = area.TopLeft + mTable.Area.BottomRight;
		Area = area;
		if (TablePopulationComplete != null)
		{
			TablePopulationComplete();
		}
	}

	private void OnMouseUp(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		if (SelectionChanged != null && mTable.NumSelectableRows == 1)
		{
			List<RowInfo> selected = Selected;
			if (selected != null && selected.Count > 0)
			{
				SelectionChanged(selected);
			}
		}
		else if (RowSelected != null)
		{
			RowSelected(Selected);
		}
	}

	private void OnMouseWheel(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		if (InternalMouseWheel != null)
		{
			InternalMouseWheel(sender, eventArgs);
		}
	}
}
