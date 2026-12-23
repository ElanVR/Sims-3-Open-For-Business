using System;
using System.Collections.Generic;
using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.UI.CAS;
using Sims3.UI.Hud;
using Sims3.UI.Store;

namespace Sims3.UI;

public class CatalogProductFilter : Window
{
	private class Cell : Window
	{
		public enum Mode
		{
			Everything,
			CustomContent,
			Store,
			ProductVersion,
			FilterText
		}

		private static readonly ResourceKey kLayoutKey = ResourceKey.CreateUILayoutKey("CatalogProductFilterCell", 0u);

		private static readonly int kExportGuid = 189776081;

		private bool mIconAndCaptionSet;

		private bool mInitialTextCleared;

		private Button mCheckBox;

		private TextEdit mTextBox;

		private Text mLabel;

		private Mode mMode;

		private bool mChecked;

		private ProductVersion mVersion;

		private string mFilterText;

		public bool Checked => mChecked;

		public Mode FilterMode => mMode;

		public event VoidEventHandler CheckedChanged;

		public event VoidEventHandler TextFilterChanged;

		private static Cell CreateCell(Mode mode, ProductVersion version, bool isChecked)
		{
			Layout layout = UIManager.LoadLayout(kLayoutKey);
			Cell cell = (Cell)layout.GetWindowByExportID(kExportGuid);
			cell.mMode = mode;
			cell.mVersion = version;
			cell.mChecked = isChecked;
			return cell;
		}

		public static Cell CreateCell(Mode mode, bool isChecked)
		{
			return CreateCell(mode, ProductVersion.Undefined, isChecked);
		}

		public static Cell CreateCell(ProductVersion version, bool isChecked)
		{
			return CreateCell(Mode.ProductVersion, version, isChecked);
		}

		public Cell(uint winHandle)
			: base(winHandle)
		{
		}

		public override void Init()
		{
			base.Init();
			mCheckBox = (Button)GetChildByID(1u, recursive: true);
			mTextBox = (TextEdit)GetChildByID(2u, recursive: true);
			mLabel = (Text)GetChildByID(3u, recursive: false);
			mCheckBox.Click += CheckBox_Click;
			mTextBox.MouseDown += TextBox_MouseDown;
			SetIconAndCaption();
			DataToForm();
		}

		public void SetChecked(bool isChecked)
		{
			mChecked = isChecked;
			DataToForm();
		}

		private void PrimeTextBox()
		{
			if (!mInitialTextCleared)
			{
				mInitialTextCleared = true;
				mTextBox.MouseDown -= TextBox_MouseDown;
				mTextBox.Caption = "";
				mTextBox.TextChange += TextBox_TextChange;
			}
		}

		private void CheckBox_Click(WindowBase sender, UIButtonClickEventArgs eventArgs)
		{
			bool selected = mCheckBox.Selected;
			if (mChecked != selected)
			{
				mChecked = selected;
				if (Checked)
				{
					PrimeTextBox();
				}
				if (this.CheckedChanged != null)
				{
					this.CheckedChanged();
				}
			}
		}

		private void TextBox_MouseDown(WindowBase sender, UIMouseEventArgs eventArgs)
		{
			PrimeTextBox();
		}

		private void TextBox_TextChange(WindowBase sender, UITextChangeEventArgs eventArgs)
		{
			string text = mTextBox.Caption.Trim().ToLower();
			if (mFilterText != text)
			{
				mFilterText = text;
				if (this.TextFilterChanged != null)
				{
					this.TextFilterChanged();
				}
			}
		}

		private void DataToForm()
		{
			mCheckBox.Selected = mChecked;
		}

		private void SetIconAndCaption()
		{
			if (mIconAndCaptionSet)
			{
				return;
			}
			mIconAndCaptionSet = true;
			bool flag = mMode == Mode.FilterText;
			mLabel.Visible = !flag;
			mTextBox.Parent.Parent.Visible = flag;
			mTextBox.Parent.Parent.Enabled = flag;
			string entryKey = null;
			string text = null;
			switch (mMode)
			{
			case Mode.Everything:
			case Mode.CustomContent:
			case Mode.Store:
			case Mode.FilterText:
				entryKey = "Ui/Caption/BuildBuy/CatalogProductFilter:" + mMode;
				break;
			case Mode.ProductVersion:
			{
				ProductVersion productVersion = mVersion;
				if (productVersion == ProductVersion.BaseGame)
				{
					entryKey = "Ui/Caption/BuildBuy/CatalogProductFilter:BaseGame";
					break;
				}
				string text2 = mVersion.ToString();
				if (text2.Length == 3)
				{
					text2 = text2.Replace("P", "P0");
				}
				entryKey = "Engine:Caption" + text2;
				text = Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/BuildBuy/CatalogProductFilter:StringToRemoveFromCaptions");
				break;
			}
			}
			string text3 = (base.TooltipText = Responder.Instance.LocalizationModel.LocalizeString(entryKey));
			mCheckBox.TooltipText = text3;
			mTextBox.Caption = text3;
			if (string.IsNullOrEmpty(text))
			{
				mLabel.Caption = text3;
			}
			else
			{
				mLabel.Caption = text3.Replace(text, "").Trim();
			}
			string name = null;
			switch (mMode)
			{
			case Mode.Everything:
				name = "glb_i_cc_all";
				break;
			case Mode.CustomContent:
				name = "glb_i_cc";
				break;
			case Mode.Store:
				name = "glb_i_cc_store";
				break;
			case Mode.FilterText:
				name = "glb_i_cc_search";
				break;
			case Mode.ProductVersion:
				name = "glb_i_cc_" + mVersion;
				break;
			}
			ResourceKey.CreatePNGKey(name, 0u);
			UIImage image = UIManager.LoadUIImage(ResourceKey.CreatePNGKey(name, 0u));
			((mCheckBox.Drawable as MultiDrawable)[1u] as IconDrawable).Image = image;
		}

		public bool ShouldEnableFiltersFor(object testObject, bool subPresets)
		{
			if (mMode == Mode.Everything)
			{
				return false;
			}
			if (mMode == Mode.ProductVersion && mVersion == ProductVersion.BaseGame)
			{
				return false;
			}
			return ObjectMatchesFilterInternal(testObject, subPresets);
		}

		public bool ObjectMatchesFilter(object testObject, bool subPresets)
		{
			if (!mChecked)
			{
				return false;
			}
			return ObjectMatchesFilterInternal(testObject, subPresets);
		}

		private bool ObjectMatchesFilterInternal(object testObject, bool subPresets)
		{
			ResourceKeyContentCategory resourceKeyContentCategory = ResourceKeyContentCategory.kInstalled;
			ProductVersion productVersion = ProductVersion.Undefined;
			BuildBuyPreset buildBuyPreset = testObject as BuildBuyPreset;
			BuildBuyProduct buildBuyProduct = testObject as BuildBuyProduct;
			CASPartPreset cASPartPreset = testObject as CASPartPreset;
			if (buildBuyPreset != null)
			{
				resourceKeyContentCategory = UIUtils.ExtractCustomContentType(buildBuyPreset.ContentCategory);
				productVersion = UIUtils.GetProductVersion(buildBuyPreset);
			}
			else if (buildBuyProduct != null)
			{
				productVersion = ResourceUtils.GroupIdToProductVersion(buildBuyProduct.ProductResourceKey.GroupId);
				resourceKeyContentCategory = UIUtils.GetCustomContentType(buildBuyProduct.ProductResourceKey);
			}
			else if (testObject is IFeaturedStoreItem)
			{
				productVersion = ProductVersion.Undefined;
				resourceKeyContentCategory = ResourceKeyContentCategory.kPaidDownloadedEA;
			}
			else if (testObject is IBBCollectionData)
			{
				productVersion = ProductVersion.Undefined;
				resourceKeyContentCategory = ResourceKeyContentCategory.kPaidDownloadedEA;
			}
			else if (testObject is ResourceKey)
			{
				resourceKeyContentCategory = UIUtils.GetCustomContentType((ResourceKey)testObject);
				productVersion = UIUtils.ExtractProductVersion(resourceKeyContentCategory);
				resourceKeyContentCategory = UIUtils.ExtractCustomContentType(resourceKeyContentCategory);
			}
			else if (testObject is CASPart cASPart)
			{
				resourceKeyContentCategory = UIUtils.GetCustomContentType(cASPart.Key);
				productVersion = UIUtils.ExtractProductVersion(resourceKeyContentCategory);
				resourceKeyContentCategory = UIUtils.ExtractCustomContentType(resourceKeyContentCategory);
			}
			else
			{
				if (cASPartPreset == null)
				{
					return false;
				}
				resourceKeyContentCategory = UIUtils.GetCASCustomContentType(cASPartPreset.mPart.Key, cASPartPreset.mPresetId);
				productVersion = UIUtils.ExtractProductVersion(resourceKeyContentCategory);
				resourceKeyContentCategory = UIUtils.ExtractCustomContentType(resourceKeyContentCategory);
			}
			switch (mMode)
			{
			case Mode.Everything:
				return true;
			case Mode.ProductVersion:
				return 0 != (mVersion & productVersion);
			case Mode.CustomContent:
				if (buildBuyPreset != null)
				{
					return UIUtils.IsCustomFiltered(buildBuyPreset.ContentCategory);
				}
				if (buildBuyProduct != null)
				{
					if (UIUtils.IsCustomFiltered(resourceKeyContentCategory))
					{
						return true;
					}
					if (subPresets && buildBuyProduct.HasUserPreset)
					{
						uint numPresets = buildBuyProduct.NumPresets;
						for (uint num = 0u; num < numPresets; num++)
						{
							if (UIUtils.IsCustomFiltered(buildBuyProduct.PresetAtIndex(num).ContentCategory))
							{
								return true;
							}
						}
					}
				}
				else if (testObject is CASPart)
				{
					if (UIUtils.IsCustomFiltered(resourceKeyContentCategory))
					{
						return true;
					}
					if (subPresets)
					{
						CASPart cASPart2 = (CASPart)testObject;
						uint num2 = CASUtils.PartDataNumPresets(cASPart2.Key);
						for (int i = 0; i < (int)num2; i++)
						{
							resourceKeyContentCategory = UIUtils.GetCustomContentTypeFromKeyAndPresetIndex(cASPart2.Key, (uint)i);
							if (UIUtils.IsCustomFiltered(resourceKeyContentCategory))
							{
								return true;
							}
						}
					}
					return false;
				}
				return UIUtils.IsCustomFiltered(resourceKeyContentCategory);
			case Mode.Store:
				if (resourceKeyContentCategory != ResourceKeyContentCategory.kFreeDownloadedEA)
				{
					return resourceKeyContentCategory == ResourceKeyContentCategory.kPaidDownloadedEA;
				}
				return true;
			case Mode.FilterText:
				if (buildBuyProduct != null)
				{
					if (string.IsNullOrEmpty(mFilterText))
					{
						return true;
					}
					if (buildBuyProduct.ObjectInstanceName.ToLowerInvariant().Contains(mFilterText))
					{
						return true;
					}
					if (Responder.Instance.LocalizationModel.FillInTokens(false, buildBuyProduct.CatalogName).ToLower().Contains(mFilterText))
					{
						return true;
					}
				}
				return false;
			default:
				return false;
			}
		}
	}

	private List<Cell> mCells = new List<Cell>();

	private Cell mCellEverything;

	private Cell mCellFilterText;

	private ObjectGuid mTextFilterChangedTask;

	public bool Filtered => !mCellEverything.Checked;

	public event VoidEventHandler FiltersChanged;

	public CatalogProductFilter(uint winHandle)
		: base(winHandle)
	{
	}

	public override void Init()
	{
		mCellEverything = Cell.CreateCell(Cell.Mode.Everything, isChecked: true);
		mCells.Add(mCellEverything);
		mCellFilterText = null;
		mCells.Add(Cell.CreateCell(Cell.Mode.CustomContent, isChecked: false));
		mCells.Add(Cell.CreateCell(Cell.Mode.Store, isChecked: false));
		foreach (ProductVersion value in Enum.GetValues(typeof(ProductVersion)))
		{
			if (MathUtils.CountBits((uint)value) == 1 && GameUtils.IsInstalled(value))
			{
				mCells.Add(Cell.CreateCell(value, isChecked: false));
			}
		}
		ItemGrid itemGrid = (ItemGrid)GetChildByID(189775728u, recursive: true);
		itemGrid.DisposeOnDetach = false;
		mCellEverything.CheckedChanged += Everything_CheckedChanged;
		if (mCellFilterText != null)
		{
			mCellFilterText.CheckedChanged += FilterText_CheckedChanged;
			mCellFilterText.TextFilterChanged += TextFilterChanged;
		}
		foreach (Cell mCell in mCells)
		{
			if (mCell != mCellEverything && mCell != mCellFilterText)
			{
				mCell.CheckedChanged += OtherCell_CheckedChanged;
			}
			itemGrid.AddItem(new ItemGridCellItem(mCell, null));
		}
	}

	public override ulong ShouldShowTooltip(Vector2 mousePosition, WindowBase mousedOverWindow)
	{
		return 1uL;
	}

	public override Tooltip CreateTooltip(Vector2 mousePosition, WindowBase mousedOverWindow, ref Vector2 tooltipPosition)
	{
		return null;
	}

	private void TextFilterChanged()
	{
		Simulator.DestroyObject(mTextFilterChangedTask);
		mTextFilterChangedTask = Simulator.AddObject(new OneShotFunctionTask(TextFilterChangedTask));
	}

	private void TextFilterChangedTask()
	{
		for (int i = 0; i < 30; i++)
		{
			Simulator.Sleep(0u);
		}
		mTextFilterChangedTask = ObjectGuid.InvalidObjectGuid;
		if (base.Parent != null)
		{
			mCellFilterText.SetChecked(isChecked: true);
			FilterText_CheckedChanged();
		}
	}

	private void Everything_CheckedChanged()
	{
		mCellEverything.SetChecked(isChecked: true);
		foreach (Cell mCell in mCells)
		{
			if (mCell != mCellEverything)
			{
				mCell.SetChecked(isChecked: false);
			}
		}
		TriggerFiltersChanged();
	}

	private void FilterText_CheckedChanged()
	{
		if (mCellFilterText.Checked)
		{
			foreach (Cell mCell in mCells)
			{
				if (mCell != mCellFilterText)
				{
					mCell.SetChecked(isChecked: false);
				}
			}
			TriggerFiltersChanged();
		}
		else
		{
			OtherCell_CheckedChanged();
		}
	}

	private void OtherCell_CheckedChanged()
	{
		foreach (Cell mCell in mCells)
		{
			if (mCell != mCellEverything && mCell != mCellFilterText && mCell.Checked)
			{
				mCellEverything.SetChecked(isChecked: false);
				if (mCellFilterText != null)
				{
					mCellFilterText.SetChecked(isChecked: false);
				}
				TriggerFiltersChanged();
				return;
			}
		}
		Everything_CheckedChanged();
	}

	private void TriggerFiltersChanged()
	{
		Button button = Tag as Button;
		if (button != null)
		{
			string text = "glb_i_cc_product_filter";
			if (Filtered)
			{
				text += "_ac";
			}
			ResourceKey.CreatePNGKey(text, 0u);
			UIImage image = UIManager.LoadUIImage(ResourceKey.CreatePNGKey(text, 0u));
			((button.Drawable as MultiDrawable)[1u] as IconDrawable).Image = image;
		}
		if (this.FiltersChanged != null)
		{
			this.FiltersChanged();
		}
	}

	private bool ShouldEnableFiltersFor(object testObject, bool subPresets)
	{
		foreach (Cell mCell in mCells)
		{
			if (mCell.ShouldEnableFiltersFor(testObject, subPresets))
			{
				return true;
			}
		}
		return false;
	}

	public void Reset()
	{
		if (Filtered)
		{
			Everything_CheckedChanged();
		}
	}

	public bool ObjectMatchesFilter(object testObject)
	{
		return ObjectMatchesFilter(testObject, subPresets: true);
	}

	public bool ObjectMatchesFilter(object testObject, bool subPresets)
	{
		foreach (Cell mCell in mCells)
		{
			if (!(mCell == mCellFilterText) && mCell.ObjectMatchesFilter(testObject, subPresets))
			{
				return true;
			}
		}
		if (mCellFilterText != null && mCellFilterText.ObjectMatchesFilter(testObject, subPresets))
		{
			return true;
		}
		return false;
	}

	public bool ObjectMatchesFilter(object testObject, ref bool shouldEnableCatalogProductFilter)
	{
		shouldEnableCatalogProductFilter |= Filtered || base.Visible;
		if (Filtered && !ObjectMatchesFilter(testObject, subPresets: false))
		{
			return false;
		}
		if (!shouldEnableCatalogProductFilter && ShouldEnableFiltersFor(testObject, subPresets: false))
		{
			shouldEnableCatalogProductFilter = true;
		}
		return true;
	}

	public void FilterObjects(List<object> objectList, out bool shouldEnableCatalogProductFilter)
	{
		FilterObjects(objectList, out shouldEnableCatalogProductFilter, null);
	}

	public void FilterObjects(List<object> objectList, out bool shouldEnableCatalogProductFilter, object objectToNotRemove)
	{
		shouldEnableCatalogProductFilter = Filtered || base.Visible;
		for (int num = objectList.Count - 1; num >= 0; num--)
		{
			object obj = objectList[num];
			if (obj != null)
			{
				if (Filtered && !ObjectMatchesFilter(obj, subPresets: true))
				{
					if (!obj.Equals(objectToNotRemove))
					{
						objectList.RemoveAt(num);
					}
				}
				else if (!shouldEnableCatalogProductFilter && ShouldEnableFiltersFor(obj, subPresets: true))
				{
					shouldEnableCatalogProductFilter = true;
				}
			}
		}
	}

	public void EnterStoreMode()
	{
		foreach (Cell mCell in mCells)
		{
			if (mCell.FilterMode == Cell.Mode.Store)
			{
				mCell.SetChecked(isChecked: true);
			}
			else
			{
				mCell.SetChecked(isChecked: false);
			}
		}
		TriggerFiltersChanged();
	}

	public void UpdateFilterButtonState()
	{
		Button button = Tag as Button;
		if (!(button == null))
		{
			bool flag = button.Tag != null && (bool)button.Tag;
			button.Enabled = flag;
			if (!flag)
			{
				button.Selected = false;
				base.Visible = false;
				Reset();
			}
		}
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.1.0.9782' (yours is '9.1.0.7988')
