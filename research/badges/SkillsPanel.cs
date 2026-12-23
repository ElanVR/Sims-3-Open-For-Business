using System;
using System.Collections.Generic;
using Sims3.SimIFace;
using Sims3.UI.CAS;

namespace Sims3.UI.Hud;

internal class SkillsPanel : Panel, ITooltippable
{
	private enum ControlIDs
	{
		Base = 799349248,
		Close = 799349249,
		ScrollWindow = 799349250,
		DragWindow = 799349251,
		ScrollingWindow = 799349252,
		NoSkillsText = 799349253,
		SkillJournal = 799349254,
		ScrollBorderWinID = 799349255,
		NoSkillsToddlerText = 799349256,
		ScrollBackgroundWinID = 799349257,
		NoSkillsBabyText = 799349258,
		SkillIcon = 105545888,
		SkillLevel = 105545889,
		SkillName = 105545890,
		ExpClip = 105545891,
		ExpFill = 105545892,
		Opportunity1 = 105545893,
		Opportunity2 = 105545894,
		Opportunity3 = 105545895,
		Opportunity4 = 105545896,
		SkillButton = 105545897,
		ExpBar = 105545898,
		MasteredText = 105545899,
		UpArrow = 105545900,
		DownArrow = 105545901,
		CheatClick = 105545902,
		BubbleMeterID = 105545903,
		TooltipMaskID = 105545904,
		NoSkillsPets = 201041249
	}

	private static Layout sLayout;

	private static SkillsPanel sInstance;

	private IHudModel mHudModel;

	private ScrollWindow mScrollWindow;

	private Window mScrollBorderWin;

	private Window mScrollBGWin;

	private bool mbDragging;

	private Rect mInitialRect;

	private float mAnchor;

	private Window mScrollingWindow;

	private Text mNoSkillsText;

	private Text mNoSkillsToddlerText;

	private WindowBase mNoSkillsBabyText;

	private WindowBase mNoSkillPets;

	private List<Layout> mScrollingLayouts;

	private SkillTooltip mSkillTooltip;

	private List<ISkillJournalEntry> mEntries;

	protected uint mTriggerHandle;

	private bool mDragging;

	private float mNewProgress;

	internal static SkillsPanel Instance => sInstance;

	internal static void Load()
	{
		ResourceKey resKey = ResourceKey.CreateUILayoutKey("HUDSkillsPanel", 0u);
		sLayout = UIManager.LoadLayoutAndAddToWindow(resKey, UICategory.NewHUD);
	}

	internal static void Unload()
	{
		if (sLayout != null)
		{
			foreach (Layout mScrollingLayout in sInstance.mScrollingLayouts)
			{
				mScrollingLayout.Shutdown();
				mScrollingLayout.Dispose();
			}
			sInstance.mScrollingLayouts.Clear();
			sInstance.mHudModel.SimChanged -= sInstance.OnSimChanged;
			sInstance.mHudModel.SkillChanged -= sInstance.OnSkillChanged;
			sInstance.RemoveTriggerHook(sInstance.mTriggerHandle);
			sLayout.Shutdown();
			sLayout.Dispose();
			sLayout = null;
		}
		sInstance = null;
	}

	public SkillsPanel(uint winHandle)
		: base(winHandle)
	{
		mHudModel = HudController.Instance.Model;
	}

	public override void Init()
	{
		sInstance = this;
		base.Init();
		mbDragging = false;
		mScrollWindow = GetChildByID(799349250u, recursive: true) as ScrollWindow;
		mScrollBorderWin = GetChildByID(799349255u, recursive: true) as Window;
		mScrollBGWin = GetChildByID(799349257u, recursive: true) as Window;
		mScrollingWindow = GetChildByID(799349252u, recursive: true) as Window;
		mScrollingWindow.MouseWheel += OnScrollingWindowMouseWheel;
		Scrollbar verticalScrollBar = mScrollWindow.VerticalScrollBar;
		verticalScrollBar.ScrollToIncrement = true;
		mNoSkillsText = GetChildByID(799349253u, recursive: true) as Text;
		mNoSkillsToddlerText = GetChildByID(799349256u, recursive: true) as Text;
		mNoSkillsBabyText = GetChildByID(799349258u, recursive: true);
		mNoSkillPets = GetChildByID(201041249u, recursive: true);
		Button button = GetChildByID(799349254u, recursive: true) as Button;
		button.Click += OnSkillJsournalClick;
		mScrollingLayouts = new List<Layout>();
		PopulateSkills();
		if (Visible)
		{
			mHudModel.SimChanged += OnSimChanged;
		}
		mHudModel.SkillChanged += OnSkillChanged;
		VisibilityChange += OnVisibilityChange;
		mTriggerHandle = AddTriggerHook("SkillJournal", TriggerActivationMode.kPermanent, 1);
		TriggerDown += OnTriggerDown;
	}

	public override void Dispose()
	{
		sInstance = null;
		base.Dispose();
	}

	private void PopulateSkills()
	{
		mScrollingWindow.Visible = false;
		foreach (Layout mScrollingLayout in mScrollingLayouts)
		{
			mScrollingLayout.Shutdown();
			mScrollingLayout.Dispose();
		}
		mScrollingLayouts.Clear();
		mEntries = mHudModel.SkillPanelEntries;
		if (mEntries.Count != 0)
		{
			mScrollBorderWin.Visible = true;
			mScrollBGWin.Visible = true;
			mNoSkillsToddlerText.Visible = false;
			mNoSkillsText.Visible = false;
			mNoSkillsBabyText.Visible = false;
			mNoSkillPets.Visible = false;
			float num = 0f;
			foreach (ISkillJournalEntry mEntry in mEntries)
			{
				ResourceKey resKey = ResourceKey.CreateUILayoutKey("HUDSmallSkillEntry", 0u);
				Layout layout = UIManager.LoadLayoutAndAddToWindow(resKey, mScrollingWindow);
				if (layout == null)
				{
					continue;
				}
				mScrollingLayouts.Add(layout);
				Window window = layout.GetWindowByExportID(1) as Window;
				Vector2 vector = new Vector2(window.Area.Width, window.Area.Height);
				Vector2 vector2 = new Vector2(0f, num);
				window.Area = new Rect(vector2, vector2 + vector);
				Window window2 = window.GetChildByID(105545888u, recursive: true) as Window;
				ImageDrawable imageDrawable = window2.Drawable as ImageDrawable;
				imageDrawable.Image = UIManager.LoadUIImage(mEntry.IconKey);
				window2.Invalidate();
				BubbleMeter bubbleMeter = window.GetChildByID(105545903u, recursive: true) as BubbleMeter;
				bubbleMeter.Initialize(0, mEntry.MaxSkillLevel, mEntry.SkillLevel);
				IOccupationEntry currentOccupation = mHudModel.CurrentOccupation;
				if (currentOccupation != null && !currentOccupation.ShowRetiredCareerUI)
				{
					List<PerfFactor> perfFactors = currentOccupation.PerfFactors;
					if (perfFactors != null)
					{
						foreach (PerfFactor item in perfFactors)
						{
							if (item.SkillGuid == mEntry.SkillGuid)
							{
								bubbleMeter.SetupCareerHighlighting(mEntry.SkillLevel, item.NegPerfLevel, item.NeutralPerfLevel, item.PosPerfLevel);
							}
						}
					}
				}
				Button button = window.GetChildByID(105545897u, recursive: true) as Button;
				button.Click += OnOpenSkillJournal;
				button.Tag = mEntry.Name;
				button.MouseWheel += OnScrollingWindowMouseWheel;
				Window window3 = window.GetChildByID(105545904u, recursive: true) as Window;
				window3.Tag = mEntry;
				window3.MouseWheel += OnScrollingWindowMouseWheel;
				num = window.Area.BottomRight.y;
			}
			Vector2 vector3 = new Vector2(mScrollingWindow.Area.Width, num);
			Vector2 vector4 = new Vector2(mScrollingWindow.Area.TopLeft.x, 0f);
			mScrollingWindow.Area = new Rect(vector4, vector4 + vector3);
			Scrollbar verticalScrollBar = mScrollWindow.VerticalScrollBar;
			verticalScrollBar.ArrowDelta = (int)num / mEntries.Count;
			verticalScrollBar.Value = 0;
			verticalScrollBar.TargetValue = 0;
			mScrollWindow.Update();
			mScrollingWindow.Visible = true;
			return;
		}
		ISimDescription simDescription = mHudModel.GetSimDescription();
		mNoSkillsText.Visible = true;
		mNoSkillsToddlerText.Visible = false;
		mNoSkillsBabyText.Visible = false;
		mNoSkillPets.Visible = false;
		if (simDescription != null)
		{
			if (simDescription.IsPet)
			{
				mNoSkillPets.Visible = true;
				mNoSkillsText.Visible = false;
			}
			else if (simDescription.Toddler)
			{
				mNoSkillsText.Visible = false;
				mNoSkillsToddlerText.Visible = true;
				mNoSkillsBabyText.Visible = false;
			}
			else if (simDescription.Baby)
			{
				mNoSkillsText.Visible = false;
				mNoSkillsToddlerText.Visible = false;
				mNoSkillsBabyText.Visible = true;
			}
		}
		mScrollBorderWin.Visible = false;
		mScrollBGWin.Visible = false;
		mScrollWindow.VerticalScrollBar.Visible = false;
	}

	protected void DialogTask(object tag)
	{
		SkillJournalDialog.Show(tag as string);
	}

	private void OnScrollingWindowMouseWheel(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		if (mScrollWindow.VerticalScrollBar.Visible)
		{
			int num = -(eventArgs.MouseWheelDelta / 100);
			if (num == 0)
			{
				num = ((eventArgs.MouseWheelDelta >= 0) ? 1 : (-1));
			}
			if ((num < 0 && !mScrollWindow.VerticalScrollBar.AtTop()) || (num > 0 && !mScrollWindow.VerticalScrollBar.AtBottom()))
			{
				int num2 = num * mScrollWindow.VerticalScrollBar.ArrowDelta;
				num2 = ((mScrollWindow.VerticalScrollBar.Value + num2 < mScrollWindow.VerticalScrollBar.MinValue) ? (mScrollWindow.VerticalScrollBar.MinValue - mScrollWindow.VerticalScrollBar.Value) : num2);
				num2 = ((mScrollWindow.VerticalScrollBar.Value + num2 > mScrollWindow.VerticalScrollBar.UpperBoundValue - mScrollWindow.VerticalScrollBar.VisibleRange) ? (mScrollWindow.VerticalScrollBar.UpperBoundValue - mScrollWindow.VerticalScrollBar.VisibleRange - mScrollWindow.VerticalScrollBar.Value) : num2);
				mScrollingWindow.Position = new Vector2(mScrollingWindow.Position.x, mScrollingWindow.Position.y - (float)num2);
				mScrollWindow.Update();
			}
		}
	}

	private void OnArrowFade(WindowBase sender, UIHandledEventArgs eventArgs)
	{
		if (sender.Visible)
		{
			sender.Visible = false;
			sender.Tag = true;
		}
		else
		{
			sender.Tag = null;
		}
	}

	private void OnOpenSkillJournal(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		Simulator.AddObject(new OneShotFunctionWithParams(DialogTask, sender.Tag));
		eventArgs.Handled = true;
	}

	private void OnCapturedMouseButtonEvent(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		if (eventArgs.MouseKey == MouseKeys.kMouseLeft && !mbDragging)
		{
			mInitialRect = Area;
			sender.MouseUp += OnReleaseMouseButtonEvent;
			sender.MouseMove += OnMouseMoveEvent;
			UIManager.SetCaptureTarget(InputContext.kICMouse, sender);
			mAnchor = sender.WindowToScreen(eventArgs.MousePosition).y;
			mbDragging = true;
			eventArgs.Handled = true;
		}
	}

	private void OnReleaseMouseButtonEvent(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		if (eventArgs.MouseKey == MouseKeys.kMouseLeft && mbDragging)
		{
			sender.MouseUp -= OnReleaseMouseButtonEvent;
			sender.MouseMove -= OnMouseMoveEvent;
			UIManager.ReleaseCapture(InputContext.kICMouse, sender);
			mbDragging = false;
			eventArgs.Handled = true;
		}
	}

	public void OnMouseMoveEvent(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		if (mbDragging)
		{
			float num = sender.WindowToScreen(eventArgs.MousePosition).y - mAnchor;
			Vector2 topLeft = mInitialRect.TopLeft;
			topLeft.y += num;
			topLeft.y = Math.Min(topLeft.y, Area.BottomRight.y - 20f);
			Vector2 screenPosition = mScrollWindow.Parent.WindowToScreen(mScrollWindow.Area.BottomRight);
			Area = new Rect(topLeft, Area.BottomRight);
			mScrollWindow.Area = new Rect(mScrollWindow.Area.TopLeft, mScrollWindow.Parent.ScreenToWindow(screenPosition));
		}
	}

	private void OnSimChanged(ObjectGuid objectGuid)
	{
		PopulateSkills();
	}

	protected void OnTriggerDown(WindowBase sender, UITriggerEventArgs eventArgs)
	{
		if ((mHudModel.GetSimDescription() != null && mHudModel.GetSimDescription().IsEP11Bot && !mHudModel.RobotSkillsEnabled) || Responder.Instance.HudModel.IsCasState() || Responder.Instance.HudModel.IsBuildBuyMode() || mHudModel.GetSimDescription() == null || mHudModel.GetSimDescription().ToddlerOrBelow)
		{
			return;
		}
		WindowBase uITopWindow = UIManager.GetUITopWindow();
		if (uITopWindow != null)
		{
			WindowBase childByID = uITopWindow.GetChildByID(57857293u, recursive: true);
			if (childByID.Visible)
			{
				Simulator.AddObject(new OneShotFunctionWithParams(DialogTask, null));
			}
		}
	}

	private void OnSkillJsournalClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
	{
		Simulator.AddObject(new OneShotFunctionWithParams(DialogTask, null));
	}

	private void OnSkillChanged()
	{
		uint count = (uint)mEntries.Count;
		HudController.FlashInfoState(InfoState.Skills, FlashLevel.Positive);
		if (!Visible)
		{
			return;
		}
		mEntries = mHudModel.SkillPanelEntries;
		if (mEntries.Count != count)
		{
			PopulateSkills();
			return;
		}
		count = (uint)mEntries.Count;
		bool flag = false;
		if (mEntries.Count == 0)
		{
			return;
		}
		foreach (ISkillJournalEntry mEntry in mEntries)
		{
			Window window = mScrollingWindow.GetChildByIndex(--count) as Window;
			if (window != null)
			{
				Button button = window.GetChildByID(105545897u, recursive: true) as Button;
				if (mEntry.Name != button.Tag as string)
				{
					flag = true;
					break;
				}
				BubbleMeter bubbleMeter = window.GetChildByID(105545903u, recursive: true) as BubbleMeter;
				bubbleMeter.FillValue = mEntry.SkillLevel;
				if (mSkillTooltip != null)
				{
					SkillTooltip skillTooltip = mSkillTooltip;
					skillTooltip.Update(mEntry);
				}
			}
		}
		if (flag)
		{
			PopulateSkills();
		}
	}

	private void OnVisibilityChange(WindowBase sender, UIVisibilityChangeEventArgs eventArgs)
	{
		mHudModel.SimChanged -= OnSimChanged;
		if (eventArgs.Visible)
		{
			PopulateSkills();
			mHudModel.SimChanged += OnSimChanged;
		}
	}

	private void CheatClickMouseDown(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		if (HudController.Instance != null && HudController.Instance.Model.CheatsEnabled)
		{
			UIManager.SetCaptureTarget(InputContext.kICMouse, sender);
			mDragging = true;
			SetSkillBar(sender, ComputeDragValue(sender, eventArgs.MousePosition.x));
		}
	}

	private void CheatClickMouseUp(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		if (mDragging)
		{
			UIManager.ReleaseCapture(InputContext.kICMouse, sender);
			mDragging = false;
			if (sender.Tag is ISkillJournalEntry param)
			{
				mNewProgress = ComputeDragValue(sender, eventArgs.MousePosition.x);
				Simulator.AddObject(new OneShotFunctionWithParams(CheatSetSkillProgress, param));
			}
		}
	}

	private void CheatClickMouseMove(WindowBase sender, UIMouseEventArgs eventArgs)
	{
		if (mDragging)
		{
			SetSkillBar(sender, ComputeDragValue(sender, eventArgs.MousePosition.x));
		}
	}

	private float ComputeDragValue(WindowBase sender, float x)
	{
		float num = x / sender.Area.Width;
		if (num < 0f)
		{
			num = 0f;
		}
		if (num > 1f)
		{
			num = 1f;
		}
		return num;
	}

	private void CheatSetSkillProgress(object param)
	{
		if (param is ISkillJournalEntry skillJournalEntry)
		{
			skillJournalEntry.ChangeSkillProgress(mNewProgress);
		}
	}

	private void SetSkillBar(WindowBase container, float value)
	{
	}

	public override ulong ShouldShowTooltip(Vector2 mousePosition, WindowBase mousedOverWindow)
	{
		if (mousedOverWindow.Tag != null && mousedOverWindow.Tag is ISkillJournalEntry)
		{
			return mousedOverWindow.InstanceID;
		}
		return 0uL;
	}

	public override Tooltip CreateTooltip(Vector2 mousePosition, WindowBase mousedOverWindow, ref Vector2 tooltipPosition)
	{
		if (mousedOverWindow.Tag is ISkillJournalEntry entry)
		{
			mSkillTooltip = new SkillTooltip(entry);
			return mSkillTooltip;
		}
		return null;
	}

	public override void NotifyTooltipHidden()
	{
		mSkillTooltip = null;
	}
}
