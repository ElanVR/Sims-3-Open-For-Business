using System.Collections.Generic;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.Enums;
using Sims3.UI.CAS;

namespace Sims3.UI.Hud
{
	public class SimDisplay : Window, ITooltippable
	{
		public enum WaveTypes
		{
			None,
			HeatWave,
			ColdWave
		}

		private enum ControlIDs
		{
			ExpandPanelsButton = 116766720,
			BustWin = 116766721,
			WishStagingAreaButton = 116766724,
			WishStagingAreaPageLeftButton = 116766725,
			WishStagingAreaPageRightButton = 116766726,
			WishStagingAreaGoldFrame = 116766837,
			WishLifetimeCompletedPlaqueWin = 116766838,
			WishLifetimeFrameWin = 116766727,
			WishTooltipAnchorWin = 116766728,
			WishStagingAreaGlowWin = 116766729,
			WishSlotButtonStart = 116766736,
			WishSlotNWButton = WishSlotButtonStart,
			WishSlotNEButton = 116766737,
			WishSlotSWButton = 116766738,
			WishSlotSEButton = 116766739,
			WishSlotButtonCount = 116766740,
			NeedsButton = 116766752,
			MoodletItemGrid = 116766753,
			MoodletTooltipAnchorWin = 116766754,
			WishStagingAreaSmokeFlareWin = 116766755,
			NoWishCoverUpWin = 116766756,
			LifetimeWishTooltipAnchorWin = 116766757,
			NoWishChildPetCoverUpWin = 201120390,
			NoWishPetCoverUpWin = 201120394,
			NoLifetimeWishCoverUpWinRobot = 261497536,
			MoodletIconWin = 116766768,
			MoodletTimeLeftText = 116766769,
			MoodletNoTimeoutIconWin = 116766770,
			MoodMeterSizeReferenceWin = 116766784,
			MoodMeterBackgroundFillWin = 116766785,
			MoodMeterForegroundFillWin = 116766786,
			MoodMeterSizeControlWin = 116766787,
			MoodMeterGlowWin = 116766788,
			MoodMeterHalfwayMarkerWin = 116766789,
			MoodMeterBonusMarkerWin = 116766790,
			QuestTrackerWindow = 116770880,
			QuestTrackerText = 116770881,
			QuestTrackerToggleButton = 116770882,
			QuestTrackerJournalButton = 116770883,
			QuestTrackerInteractionButton = 116770884,
			QuestTrackerPulseWindow = 116770885,
			JobTrackerWindow = 116774976,
			JobTrackerText = 116774977,
			JobTrackerToggleButton = 116774978,
			JobTrackerTaskItemGrid = 116774979,
			JobTrackerTaskText = 1,
			JobTrackerTaskIconIncomplete = 2,
			JobTrackerTaskIconComplete = 3,
			JobTrackerTaskHeader = JobTrackerTaskText,
			LunarCycleIcon = 230824800,
			LunarCycleChangeEffect = 230920288,
			MagicMotiveBar = 234629504,
			MagicMotiveChangeEffect = 234633216,
			MagicMotiveBarSizeReferenceWin = 234629536,
			MagicMotiveBarSizeControlWin = 234629520,
			SeasonsIndicatorHolder = 116779072,
			SeasonsSummer = 116779073,
			SeasonsFall = 116779074,
			SeasonsWinter = 116779075,
			SeasonsSpring = 116779076,
			HeatWaveIndicator = JobTrackerTaskText,
			ColdWaveIndicator = JobTrackerTaskIconIncomplete,
			TutorialHiderHolder = 116781056
		}

		private const int kBadMoodValue = int.MaxValue;

		private static Layout sLayout = null;

		private static SimDisplay sInstance = null;

		private Button mExpandPanelsButton;

		private Window mBustWin;

		private Button mWishStagingAreaButton;

		private Window mWishStagingGoldBorder;

		private Button mWishStagingAreaPageLeftButton;

		private Button mWishStagingAreaPageRightButton;

		private Window mWishLifetimeFrameWin;

		private Window mWishLifetimeCompletedPlaqueWin;

		private Window mWishStagingAreaGlowWin;

		private Window mWishStagingAreaSmokeFlareWin;

		private Button[] mWishSlotButtons;

		private Button mNeedsButton;

		private ItemGrid mMoodletItemGrid;

		private Window mMoodMeterSizeReferenceWin;

		private Window mMoodMeterBackgroundFillWin;

		private Window mMoodMeterForegroundFillWin;

		private Window mMoodMeterSizeControlWin;

		private Window mMoodMeterGlowWin;

		private Window mWishTooltipAnchorWin;

		private Window mLifetimeWishTooltipAnchorWin;

		private Window mMoodletTooltipAnchorWin;

		private Window mNoWishCoverUpWin;

		private Window mNoWishCoverUpWinChildPet;

		private Window mNoLifetimeWishCoverUpWinPet;

		private Window mNoLifetimeWishCoverUpWinRobot;

		private bool mbWishStagingAreaEffectInProgress;

		private InflateEffect mWishStagingAreaButtonInflateEffect;

		private InflateEffect mWishStagingAreaGlowInflateEffect;

		private FadeEffect mWishStagingAreaButtonFadeEffect;

		private FadeEffect mWishStagingAreaGlowFadeEffect;

		private float mStagingAreaEffectScale;

		private float mStagingAreaEffectDuration;

		private ObjectGuid mWishStagingAreaOneShotTask;

		private float mFulfillPromiseGlowEffectDuration;

		private float mFulfillPromiseIconGrowEffectDuration;

		private float mSmokeFlareFadeEffectDuration;

		private float mLifetimePlaqueEffectDuration;

		private float mMoodMeterHalfwayMarker;

		private float mMoodMeterBonusMarker;

		private List<IDreamAndPromise> mStagingAreaDreams = new List<IDreamAndPromise>();

		private int mCurrentStagingAreaIndex = -1;

		private IHudModel mHudModel;

		private IDreamsAndPromisesModel mDAPModel;

		private MoodID mMood = MoodID.Invalid;

		private int mMoodValue = int.MaxValue;

		private ObjectGuid mSimGuid = ObjectGuid.InvalidObjectGuid;

		private float mMoodMeterFullHeight;

		private IOpportunityTrackerModel mOppsModel;

		private WindowBase mQuestWindow;

		private Button mQuestWindowInteractionButton;

		private Text mQuestWindowTodoText;

		private Button mTrackerToggleButton;

		private Button mTrackerJournalButton;

		private WindowBase mQuestTrackerPulseWindow;

		private static readonly Vector2 kQuestWindowInteractionButtonWithJournalPosition = new Vector2(37f, 11f);

		private static readonly Vector2 kQuestWindowInteractionButtonNoJournalButtonPosition = new Vector2(24f, 11f);

		private float mMinQuestWindowTextHeight;

		internal static bool sShowQuestTracker = true;

		private uint mLastMoonPhase;

		private Window mLunarCycleIcon;

		private Window mLunarCycleChangeWindow;

		private Window mMagicMotiveBarWindow;

		private Window mMagicMotiveChangeWindow;

		private WindowBase mMagicMotiveSizeReferenceWin;

		private WindowBase mMagicMotiveSizeControlWin;

		private bool mFlashMagicMotiveBar;

		private WindowBase mJobTrackerWindow;

		private Text mJobTrackerWindowJobText;

		private Button mJobTrackerToggleButton;

		private ItemGrid mJobTrackerTaskItemGrid;

		private float mMinJobTrackerWindowTextHeight;

		internal bool mShowJobTracker;

		private static float kSkewerPadding = 10f;

		private static float kSkewerDisplacement = 80f;

		private WindowBase mCurrentSeasonWindow;

		private WindowBase mSeasonIndicatorHolder;

		private int mLastOppIndex = -1;

		internal static bool QuestTrackerVisibility
		{
			get
			{
				return sShowQuestTracker;
			}
			set
			{
				if (sShowQuestTracker != value)
				{
					sShowQuestTracker = value;
					if (sInstance != null)
					{
						sInstance.UpdateQuestTracker();
					}
				}
			}
		}

		internal bool JobTrackerWindowVisible
		{
			set
			{
				mJobTrackerWindow.Visible = value;
			}
		}

		public static bool JobTrackerVisibility
		{
			get
			{
				if (sInstance != null)
				{
					return sInstance.mShowJobTracker;
				}
				return false;
			}
			set
			{
				if (sInstance != null && sInstance.mShowJobTracker != value)
				{
					sInstance.mShowJobTracker = value;
					sInstance.UpdateJobTracker();
				}
			}
		}

		internal static bool SeasonalLunarVisibility
		{
			set
			{
				if (sInstance != null)
				{
					WindowBase childByID = sInstance.GetChildByID(116781056u, true);
					childByID.Visible = value;
				}
			}
		}

		internal static SimDisplay Instance
		{
			get
			{
				return sInstance;
			}
		}

		internal static void Load()
		{
			ResourceKey resKey = ResourceKey.CreateUILayoutKey("HUDSimDisplay", 0u);
			sLayout = UIManager.LoadLayoutAndAddToWindow(resKey, UICategory.NewHUD);
		}

		internal static void Unload()
		{
			sInstance = null;
			if (sLayout != null)
			{
				sLayout.Shutdown();
				sLayout.Dispose();
				sLayout = null;
			}
		}

		internal static void CheckJobTrackerSkewerDisplacement()
		{
			if (sInstance != null)
			{
				sInstance.CheckSkewerDisplacement();
			}
		}

		public SimDisplay(uint winHandle)
			: base(winHandle)
		{
			mHudModel = HudController.Instance.Model;
		}

		public void SetupMoodMeterMouseOverHandlers()
		{
			mMoodMeterSizeReferenceWin.FocusAcquired += Responder.Instance.TutorialModel.FocusAcquired;
			mMoodMeterSizeReferenceWin.FocusLost += Responder.Instance.TutorialModel.FocusLost;
		}

		public void RemoveMoodMeterMouseOverHandlers()
		{
			mMoodMeterSizeReferenceWin.FocusAcquired -= Responder.Instance.TutorialModel.FocusAcquired;
			mMoodMeterSizeReferenceWin.FocusLost -= Responder.Instance.TutorialModel.FocusLost;
		}

		public void SetupMoodletMouseOverHandlers()
		{
			mMoodletItemGrid.InternalGrid.MouseOver += Responder.Instance.TutorialModel.CellMouseOver;
			mMoodletItemGrid.InternalGrid.FocusLost += Responder.Instance.TutorialModel.FocusLost;
		}

		public void RemoveMoodletMouseOverHandlers()
		{
			mMoodletItemGrid.InternalGrid.MouseOver -= Responder.Instance.TutorialModel.CellMouseOver;
			mMoodletItemGrid.InternalGrid.FocusLost -= Responder.Instance.TutorialModel.FocusLost;
		}

		public void SetupPromiseMouseOverHandlers()
		{
			Button[] array = mWishSlotButtons;
			foreach (Button button in array)
			{
				button.FocusAcquired += Responder.Instance.TutorialModel.FocusAcquired;
				button.FocusLost += Responder.Instance.TutorialModel.FocusLost;
			}
		}

		public void RemovePromiseMouseOverHandlers()
		{
			Button[] array = mWishSlotButtons;
			foreach (Button button in array)
			{
				button.FocusAcquired -= Responder.Instance.TutorialModel.FocusAcquired;
				button.FocusLost -= Responder.Instance.TutorialModel.FocusLost;
			}
		}

		public object GetCellWindow(int column, int row)
		{
			return mMoodletItemGrid.InternalGrid.GetCellWindow(column, row);
		}

		public override void Init()
		{
			sInstance = this;
			mHudModel.SimImageCache().AddCacheReference();
			mExpandPanelsButton = GetChildByID(116766720u, true) as Button;
			mExpandPanelsButton.Click += OnExpandPanelsButtonClick;
			mExpandPanelsButton.Selected = HudController.InfoState != InfoState.None;
			mBustWin = GetChildByID(116766721u, true) as Window;
			mBustWin.MouseDown += OnBustWinMouseDown;
			mBustWin.MouseUp += OnBustWinMouseUp;
			mWishStagingGoldBorder = GetChildByID(116766837u, true) as Window;
			mWishStagingAreaButton = GetChildByID(116766724u, true) as Button;
			mWishStagingAreaButton.MouseDown += OnWishStagingAreaMouseDown;
			mWishStagingAreaButton.MouseUp += OnWishStagingAreaMouseUp;
			mWishStagingAreaPageLeftButton = GetChildByID(116766725u, true) as Button;
			mWishStagingAreaPageRightButton = GetChildByID(116766726u, true) as Button;
			mWishStagingAreaPageLeftButton.Click += OnStagingAreaPageButtonClick;
			mWishStagingAreaPageRightButton.Click += OnStagingAreaPageButtonClick;
			mWishLifetimeFrameWin = GetChildByID(116766727u, true) as Window;
			mWishLifetimeCompletedPlaqueWin = GetChildByID(116766838u, true) as Window;
			mLifetimePlaqueEffectDuration = (mWishLifetimeCompletedPlaqueWin.EffectList[0] as InflateEffect).Duration;
			mWishStagingAreaGlowWin = GetChildByID(116766729u, true) as Window;
			mWishStagingAreaButtonInflateEffect = mWishStagingAreaButton.EffectList[0] as InflateEffect;
			mWishStagingAreaButtonFadeEffect = mWishStagingAreaButton.EffectList[1] as FadeEffect;
			mWishStagingAreaGlowInflateEffect = mWishStagingAreaGlowWin.EffectList[0] as InflateEffect;
			mWishStagingAreaGlowFadeEffect = mWishStagingAreaGlowWin.EffectList[1] as FadeEffect;
			mWishStagingAreaSmokeFlareWin = GetChildByID(116766755u, true) as Window;
			mStagingAreaEffectScale = mWishStagingAreaButtonInflateEffect.Scale;
			mStagingAreaEffectDuration = mWishStagingAreaButtonInflateEffect.Duration;
			mWishSlotButtons = new Button[4];
			for (ControlIDs controlIDs = ControlIDs.WishSlotButtonStart; controlIDs < ControlIDs.WishSlotButtonCount; controlIDs++)
			{
				mWishSlotButtons[(int)(controlIDs - 116766736)] = GetChildByID((uint)controlIDs, true) as Button;
				mWishSlotButtons[(int)(controlIDs - 116766736)].MouseDown += OnWishSlotButtonMouseDown;
				mWishSlotButtons[(int)(controlIDs - 116766736)].MouseUp += OnWishSlotButtonMouseUp;
			}
			mFulfillPromiseGlowEffectDuration = (mWishSlotButtons[0].GetChildByID(3u, false).EffectList[1] as FadeEffect).Duration;
			mFulfillPromiseIconGrowEffectDuration = (mWishSlotButtons[0].GetChildByID(1u, false).EffectList[0] as InflateEffect).Duration;
			mSmokeFlareFadeEffectDuration = (mWishSlotButtons[0].GetChildByID(4u, true).EffectList[1] as FadeEffect).Duration;
			mNeedsButton = GetChildByID(116766752u, true) as Button;
			mMoodletItemGrid = GetChildByID(116766753u, true) as ItemGrid;
			mMoodletItemGrid.ItemClicked += OnMoodletClicked;
			mMoodMeterSizeReferenceWin = GetChildByID(116766784u, true) as Window;
			mMoodMeterSizeReferenceWin.CreateTooltipCallbackFunction = CreateMoodMeterTooltip;
			mMoodMeterFullHeight = mMoodMeterSizeReferenceWin.Area.Height;
			mMoodMeterBackgroundFillWin = GetChildByID(116766785u, true) as Window;
			mMoodMeterForegroundFillWin = GetChildByID(116766786u, true) as Window;
			mMoodMeterSizeControlWin = GetChildByID(116766787u, true) as Window;
			mMoodMeterGlowWin = GetChildByID(116766788u, true) as Window;
			mMoodMeterSizeReferenceWin.MouseDown += OnMoodBarMouseDown;
			mMoodMeterHalfwayMarker = 1f - GetChildByID(116766789u, true).Area.TopLeft.y / mMoodMeterSizeReferenceWin.Area.Height;
			mMoodMeterBonusMarker = 1f - GetChildByID(116766790u, true).Area.TopLeft.y / mMoodMeterSizeReferenceWin.Area.Height;
			mWishTooltipAnchorWin = GetChildByID(116766728u, true) as Window;
			mLifetimeWishTooltipAnchorWin = GetChildByID(116766757u, true) as Window;
			mMoodletTooltipAnchorWin = GetChildByID(116766754u, true) as Window;
			mNoWishCoverUpWin = GetChildByID(116766756u, true) as Window;
			mNoLifetimeWishCoverUpWinPet = GetChildByID(201120394u, true) as Window;
			mNoLifetimeWishCoverUpWinRobot = GetChildByID(261497536u, true) as Window;
			mNoWishCoverUpWinChildPet = GetChildByID(201120390u, true) as Window;
			mQuestWindow = GetChildByID(116770880u, true);
			mQuestWindowInteractionButton = GetChildByID(116770884u, true) as Button;
			mQuestWindowInteractionButton.Click += OnQuestTrackerInteractionClick;
			mQuestWindowTodoText = GetChildByID(116770881u, true) as Text;
			mMinQuestWindowTextHeight = mQuestWindowTodoText.Area.Height;
			mTrackerToggleButton = GetChildByID(116770882u, true) as Button;
			if (!GameUtils.IsInstalled(ProductVersion.EP1))
			{
				mTrackerToggleButton.Visible = false;
			}
			if (!GameUtils.IsOnVacation())
			{
				mTrackerToggleButton.TooltipText = Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/Hud/SimDisplay:OppTracker");
				mTrackerToggleButton.Visible = false;
			}
			mTrackerToggleButton.Selected = QuestTrackerVisibility;
			mTrackerToggleButton.Click += OnToggleQuestTracker;
			mTrackerJournalButton = GetChildByID(116770883u, true) as Button;
			mTrackerJournalButton.Click += OnAdventureJournalOpen;
			if (!GameUtils.IsInstalled(ProductVersion.EP1))
			{
				mTrackerJournalButton.Visible = false;
				mQuestWindowInteractionButton.Position = kQuestWindowInteractionButtonNoJournalButtonPosition;
			}
			mQuestTrackerPulseWindow = GetChildByID(116770885u, true);
			mOppsModel = Responder.Instance.OpportunityTrackerModel;
			mOppsModel.OpportunitiesChanged += UpdateQuestTracker;
			mLastMoonPhase = 8u;
			mLunarCycleChangeWindow = GetChildByID(230920288u, true) as Window;
			mLunarCycleIcon = GetChildByID(230824800u, true) as Window;
			if (GameUtils.IsInstalled(ProductVersion.EP7))
			{
				mLunarCycleIcon.Visible = true;
				OnLunarCycleUpdate((uint)World.GetLunarPhase());
			}
			mMagicMotiveBarWindow = GetChildByID(234629504u, true) as Window;
			mMagicMotiveChangeWindow = GetChildByID(234633216u, true) as Window;
			mMagicMotiveSizeReferenceWin = mMagicMotiveBarWindow.GetChildByID(234629536u, true);
			mMagicMotiveSizeControlWin = mMagicMotiveBarWindow.GetChildByID(234629520u, true);
			mJobTrackerWindow = GetChildByID(116774976u, true);
			mJobTrackerWindowJobText = GetChildByID(116774977u, true) as Text;
			mMinJobTrackerWindowTextHeight = mJobTrackerWindowJobText.Area.Height;
			mJobTrackerToggleButton = GetChildByID(116774978u, true) as Button;
			mJobTrackerTaskItemGrid = GetChildByID(116774979u, true) as ItemGrid;
			mJobTrackerTaskItemGrid.InternalGrid.IgnoreMouse = true;
			if (mHudModel.ActiveCareerInstalled)
			{
				mJobTrackerToggleButton.Visible = false;
			}
			mJobTrackerToggleButton.Click += OnToggleJobTracker;
			mHudModel.SimChanged += OnSimChanged;
			mHudModel.SimAppearanceChanged += OnSimAppearanceChanged;
			mHudModel.SimMoodValueChanged += OnMoodValueChanged;
			mHudModel.SimMotivesChanged += OnMotivesChanged;
			mHudModel.SimMoodChanged += OnMoodChanged;
			mHudModel.SimBuffsChanged += OnBuffsChanged;
			mHudModel.SimNameChanged += OnSimNameChanged;
			mHudModel.CareerUpdated += UpdateJobTracker;
			mHudModel.JobTrackingUpdated += UpdateJobTracker;
			mHudModel.SimLotChanged += OnSimLotChanged;
			mHudModel.OccultUpdated += OnOccultChanged;
			mHudModel.MagicMotiveChanged += OnMagicMotiveChange;
			Responder.Instance.SimMinuteChanged += OnSimMinuteChanged;
			HudController.Instance.InfoStateChange += OnInfoStateChange;
			if (GameUtils.IsInstalled(ProductVersion.EP7))
			{
				mHudModel.LunarUpdate += OnLunarCycleUpdate;
			}
			mDAPModel = Responder.Instance.CreateDreamsAndPromisesModel();
			if (mDAPModel != null)
			{
				mDAPModel.AddDream += OnAddDream;
				mDAPModel.RemoveDream += OnRemoveDream;
				mDAPModel.PromiseDream += OnPromiseDream;
				mDAPModel.RefreshAll += OnRefreshWishes;
				mDAPModel.BreakPromise += OnBreakPromise;
				mDAPModel.FulfillPromise += OnFulfillPromise;
				mDAPModel.VerifyUI += OnVerifyUI;
				mDAPModel.Init();
			}
			if (GameUtils.IsInstalled(ProductVersion.EP8) && !GameUtils.IsOnVacation())
			{
				mSeasonIndicatorHolder = GetChildByID(116779072u, true);
				mSeasonIndicatorHolder.CreateTooltipCallbackFunction = CreateSeasonTooltip;
				mSeasonIndicatorHolder.Visible = true;
				mCurrentSeasonWindow = null;
				mHudModel.SeasonTransitioned += UpdateSeason;
				UpdateSeason();
				UpdateTemperatureWaveType(mHudModel.GetTemperatureWaveType());
				mHudModel.TemperatureWaveChanged += OnTemperatureWaveChanged;
			}
			mBustWin.CreateTooltipCallbackFunction = CreateSimTooltip;
		}

		public override void Dispose()
		{
			mHudModel.SimImageCache().ReleaseCacheReference();
			KillFulfillPromiseEffects();
			KillWishStagingAreaEffect();
			KillBrokenPromiseEffects();
			mHudModel.SimChanged -= OnSimChanged;
			mHudModel.SimAppearanceChanged -= OnSimAppearanceChanged;
			mHudModel.SimMoodValueChanged -= OnMoodValueChanged;
			mHudModel.SimMotivesChanged -= OnMotivesChanged;
			mHudModel.SimMoodChanged -= OnMoodChanged;
			mHudModel.SimBuffsChanged -= OnBuffsChanged;
			mHudModel.SimNameChanged -= OnSimNameChanged;
			mHudModel.CareerUpdated -= UpdateJobTracker;
			mHudModel.JobTrackingUpdated -= UpdateJobTracker;
			mHudModel.SimLotChanged -= OnSimLotChanged;
			Responder.Instance.SimMinuteChanged -= OnSimMinuteChanged;
			HudController.Instance.InfoStateChange -= OnInfoStateChange;
			mOppsModel.OpportunitiesChanged -= UpdateQuestTracker;
			if (mDAPModel != null)
			{
				mDAPModel.Shutdown();
				mDAPModel.AddDream -= OnAddDream;
				mDAPModel.RemoveDream -= OnRemoveDream;
				mDAPModel.PromiseDream -= OnPromiseDream;
				mDAPModel.RefreshAll -= OnRefreshWishes;
				mDAPModel.BreakPromise -= OnBreakPromise;
				mDAPModel.FulfillPromise -= OnFulfillPromise;
				mDAPModel.VerifyUI -= OnVerifyUI;
				mDAPModel = null;
				Responder.Instance.DestroyDreamsAndPromisesModel();
			}
			mHudModel.TemperatureWaveChanged -= OnTemperatureWaveChanged;
			mHudModel.SeasonTransitioned -= UpdateSeason;
			mHudModel = null;
			mDAPModel = null;
			sInstance = null;
			base.Dispose();
		}

		private void OnExpandPanelsButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
		{
			Navigation.Instance.ToggleVisible();
			if (mHudModel.GetCurrentSimInfo() == null)
			{
				OnInfoStateChange(InfoState.None);
			}
		}

		private void OnInfoStateChange(InfoState state)
		{
			mExpandPanelsButton.Selected = state != InfoState.None;
		}

		private void OnBustWinMouseDown(WindowBase sender, UIMouseEventArgs eventArgs)
		{
			if (eventArgs.MouseKey == MouseKeys.kMouseLeft || eventArgs.MouseKey == MouseKeys.kMouseRight)
			{
				UIManager.SetCaptureTarget(InputContext.kICMouse, sender);
				eventArgs.Handled = true;
			}
		}

		private void OnBustWinMouseUp(WindowBase sender, UIMouseEventArgs eventArgs)
		{
			if ((eventArgs.MouseKey != MouseKeys.kMouseLeft && eventArgs.MouseKey != MouseKeys.kMouseRight) || !(UIManager.GetCaptureTarget(InputContext.kICMouse) == sender))
			{
				return;
			}
			SimInfo currentSimInfo = mHudModel.GetCurrentSimInfo();
			if (currentSimInfo != null)
			{
				if (eventArgs.MouseKey == MouseKeys.kMouseLeft)
				{
					mHudModel.MoveCameraToSim(currentSimInfo.mGuid);
					float zoom = CameraController.GetZoom();
					float viewZoom = Responder.Instance.CameraModel.GetViewZoom(CameraView.SimView);
					if (!MathUtils.IsSimilar(viewZoom, zoom))
					{
						if (viewZoom > zoom)
						{
							Audio.StartSound("ui_button_preset_zoom_out");
						}
						else
						{
							Audio.StartSound("ui_button_preset_zoom_in");
						}
					}
				}
				else if (eventArgs.MouseKey == MouseKeys.kMouseRight)
				{
					mHudModel.AttachCameraToSim(currentSimInfo.mGuid);
				}
			}
			UIManager.ReleaseCapture(InputContext.kICMouse, sender);
			eventArgs.Handled = true;
		}

		private void OnAdventureJournalOpen(WindowBase sender, UIButtonClickEventArgs eventArgs)
		{
			Simulator.AddObject(new OneShotFunctionTask(ShowAdventureJournal));
			eventArgs.Handled = true;
		}

		private void ShowAdventureJournal()
		{
			AdventureJournalDialog.Show();
		}

		private void OnToggleQuestTracker(WindowBase sender, UIButtonClickEventArgs eventArgs)
		{
			sShowQuestTracker = eventArgs.ButtonSelected;
			UpdateQuestTracker(false);
			eventArgs.Handled = true;
		}

		private void OnQuestTrackerInteractionClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
		{
			if (sender.Tag is int)
			{
				int n = (int)sender.Tag;
				if (mOppsModel.TriggerInteraction(n) == PushInteractionErrorCode.TooManyInteractions)
				{
					Vector2 windowPosition = new Vector2(sender.Area.TopLeft.x, sender.Area.BottomRight.y);
					mHudModel.ShowGreyedOutTooltip("Gameplay/Abstracts/GameObject:TooManyInteractions", sender.WindowToScreen(windowPosition));
				}
			}
			eventArgs.Handled = true;
		}

		private void OnToggleJobTracker(WindowBase sender, UIButtonClickEventArgs eventArgs)
		{
			mShowJobTracker = false;
			UpdateJobTracker();
		}

		private void OnSimMinuteChanged()
		{
			UpdateMoodletTimeouts();
		}

		private void OnMoodValueChanged(SimInfo info)
		{
			if (info != null && info == mHudModel.GetCurrentSimInfo())
			{
				UpdateMoodBar(info);
			}
		}

		private void OnMotivesChanged(SimInfo info)
		{
			if (info != null && mMagicMotiveBarWindow.Visible)
			{
				float num = -100f;
				float num2 = 0.005f;
				Rect area = mMagicMotiveSizeControlWin.Area;
				float num3 = (info.OccultInfo.MagicMotiveValue - num) * num2;
				area.Set(area.TopLeft.x, area.TopLeft.y, area.TopLeft.x + num3 * mMagicMotiveSizeReferenceWin.Area.Width, area.BottomRight.y);
				mMagicMotiveSizeControlWin.Area = area;
				if (mFlashMagicMotiveBar)
				{
					mMagicMotiveChangeWindow.Visible = true;
					Simulator.AddObject(new OneShotFunctionTask(OnMagicMotiveChangeFinish, StopWatch.TickStyles.Seconds, 3f));
					mFlashMagicMotiveBar = false;
				}
			}
		}

		private void OnMagicMotiveChange()
		{
			mFlashMagicMotiveBar = true;
		}

		private void OnMagicMotiveChangeFinish()
		{
			mMagicMotiveChangeWindow.Visible = false;
		}

		private void OnMoodChanged(SimInfo info)
		{
			if (info != null && info == mHudModel.GetCurrentSimInfo() && mMood != info.mMood)
			{
				mMood = info.mMood;
				UpdateSimBust(true);
				UpdateMoodTooltip();
			}
		}

		private void OnMoodBarMouseDown(WindowBase sender, UIMouseEventArgs eventArgs)
		{
			if ((eventArgs.Modifiers & Modifiers.kModifierMaskControl) != 0 && mHudModel.CheatsEnabled)
			{
				mHudModel.NextMoodState();
			}
		}

		private void OnBuffsChanged(SimInfo info)
		{
			if (info != null && info == mHudModel.GetCurrentSimInfo())
			{
				PopulateBuffGrid(info);
			}
		}

		private Tooltip CreateSimTooltip(Vector2 mousePos, WindowBase parent, ref Vector2 tooltipPosition)
		{
			SimInfo currentSimInfo = mHudModel.GetCurrentSimInfo();
			float offsetX = -20f;
			float offsetY = -50f;
			if (GameUtils.IsInstalled(ProductVersion.EP9) && currentSimInfo != null)
			{
				int nerdLevel = -1;
				int rebelLevel = -1;
				int socialiteLevel = -1;
				mHudModel.GetCurrentSimInfluence(currentSimInfo, ref nerdLevel, ref rebelLevel, ref socialiteLevel);
				return InfluentialCelebrityTooltip.CreateTooltipWithOffset(parent, ref tooltipPosition, currentSimInfo, nerdLevel, rebelLevel, socialiteLevel, offsetX, offsetY);
			}
			return CelebrityTooltip.CreateTooltipWithOffset(parent, ref tooltipPosition, currentSimInfo, offsetX, offsetY);
		}

		private void OnSimChanged(ObjectGuid objectGuid)
		{
			KillWishStagingAreaEffect();
			KillFulfillPromiseEffects();
			KillBrokenPromiseEffects();
			SimInfo currentSimInfo = mHudModel.GetCurrentSimInfo();
			if (currentSimInfo != null && objectGuid != ObjectGuid.InvalidObjectGuid)
			{
				mMoodValue = int.MaxValue;
				mSimGuid = objectGuid;
				mMood = currentSimInfo.mMood;
				UpdateWishArea();
				UpdateMoodBar(currentSimInfo);
				UpdateMagicMotiveBar(currentSimInfo);
				UpdateSimBust(false);
				UpdateMoodTooltip();
				PopulateBuffGrid(currentSimInfo);
				UpdateQuestTracker(false);
				UpdateJobTracker();
			}
			else
			{
				UpdateMoodBar(null);
				mBustWin.Visible = false;
				mSimGuid = ObjectGuid.InvalidObjectGuid;
			}
		}

		private void OnSimNameChanged(ObjectGuid objectGuid)
		{
			SimInfo simInfo = mHudModel.GetSimInfo(objectGuid);
			if (simInfo != null)
			{
				mBustWin.TooltipText = simInfo.mName;
			}
		}

		private void OnLunarCycleUpdate(uint moonPhase)
		{
			if (moonPhase != mLastMoonPhase)
			{
				string image = "MoonPhase" + moonPhase;
				mLunarCycleIcon.SetImage(image);
				string entryKey = "UI/LunarCycle:MoonString" + (moonPhase + 1);
				mLunarCycleIcon.TooltipText = Responder.Instance.LocalizationModel.LocalizeString(entryKey);
				int numDaysUntilFullMoon = World.GetNumDaysUntilFullMoon();
				if (numDaysUntilFullMoon > 0)
				{
					mLunarCycleIcon.TooltipText += "\n";
					mLunarCycleIcon.TooltipText += Responder.Instance.LocalizationModel.LocalizeString("UI/LunarCycle:NextFullMoon", numDaysUntilFullMoon);
				}
				mLunarCycleChangeWindow.Visible = true;
				Simulator.AddObject(new OneShotFunctionTask(OnMoonChangeInFinish, StopWatch.TickStyles.Seconds, 0.4f));
				mLastMoonPhase = moonPhase;
			}
		}

		private void OnMoonChangeInFinish()
		{
			mLunarCycleChangeWindow.Visible = false;
		}

		private void OnSimAppearanceChanged(ObjectGuid objectGuid)
		{
			SimInfo currentSimInfo = mHudModel.GetCurrentSimInfo();
			if (currentSimInfo != null && currentSimInfo.mGuid == objectGuid)
			{
				if (mMood != currentSimInfo.mMood)
				{
					mMood = currentSimInfo.mMood;
					UpdateMoodTooltip();
				}
				UpdateWishArea();
				UpdateSimBust(true);
			}
		}

		private void OnSimLotChanged(ulong lotID, bool isHome)
		{
			if (mHudModel.SimOnJobLot && !mShowJobTracker)
			{
				mShowJobTracker = true;
				UpdateJobTracker();
			}
		}

		private void OnMoodletClicked(ItemGrid sender, ItemGridCellClickEvent itemClicked)
		{
			if (itemClicked.mButton != MouseKeys.kMouseLeft)
			{
				return;
			}
			IBuff buff = itemClicked.mTag as IBuff;
			if (buff != null)
			{
				if ((itemClicked.mModifiers & Modifiers.kModifierMaskControl) != 0 && mHudModel.CheatsEnabled)
				{
					mHudModel.RemoveBuff(buff);
				}
				else if (mHudModel.TrySolveBuff(buff))
				{
					Audio.StartSound("ui_queue");
				}
			}
		}

		private void OnOccultChanged()
		{
			SimInfo currentSimInfo = mHudModel.GetCurrentSimInfo();
			mHudModel.UpdateSimInfo(currentSimInfo, SimUpdateContext.MotivesChange);
			UpdateMagicMotiveBar(currentSimInfo);
		}

		private void OnAddDream(IDreamAndPromise dream)
		{
			if (!mStagingAreaDreams.Contains(dream))
			{
				mWishStagingGoldBorder.Visible = dream.IsMajorWish;
				mStagingAreaDreams.Add(dream);
				if (!mbWishStagingAreaEffectInProgress)
				{
					PlayStagingAreaEntranceEffectStep(1);
				}
				Audio.StartSound("ui_dream_open");
			}
		}

		private void PlayStagingAreaEntranceEffectStep(object stepObj)
		{
			switch ((int)stepObj)
			{
			case 1:
				mbWishStagingAreaEffectInProgress = true;
				if (mCurrentStagingAreaIndex != -1)
				{
					mWishStagingAreaButtonFadeEffect.Duration = mStagingAreaEffectDuration;
					mWishStagingAreaButtonInflateEffect.Scale = 1f;
					mWishStagingAreaButton.Visible = false;
					mWishStagingAreaOneShotTask = Simulator.AddObject(new OneShotFunctionWithParams(PlayStagingAreaEntranceEffectStep, 2, StopWatch.TickStyles.Seconds, mWishStagingAreaButtonFadeEffect.Duration));
				}
				else
				{
					PlayStagingAreaEntranceEffectStep(2);
				}
				break;
			case 2:
				mWishStagingAreaGlowInflateEffect.Scale = mStagingAreaEffectScale;
				mWishStagingAreaGlowFadeEffect.Duration = mStagingAreaEffectDuration;
				mWishStagingAreaGlowWin.Visible = true;
				mWishStagingAreaOneShotTask = Simulator.AddObject(new OneShotFunctionWithParams(PlayStagingAreaEntranceEffectStep, 3, StopWatch.TickStyles.Seconds, mWishStagingAreaGlowFadeEffect.Duration / 2f));
				break;
			case 3:
				mWishStagingAreaButtonFadeEffect.Duration = mStagingAreaEffectDuration;
				mWishStagingAreaButtonInflateEffect.Scale = mStagingAreaEffectScale;
				mCurrentStagingAreaIndex = mStagingAreaDreams.Count - 1;
				RefreshStagingAreaCurrent();
				mWishStagingAreaOneShotTask = Simulator.AddObject(new OneShotFunctionWithParams(PlayStagingAreaEntranceEffectStep, 4, StopWatch.TickStyles.Seconds, mWishStagingAreaButtonFadeEffect.Duration / 2f));
				break;
			case 4:
				mWishStagingAreaGlowInflateEffect.Scale = mStagingAreaEffectScale;
				mWishStagingAreaGlowFadeEffect.Duration = mStagingAreaEffectDuration;
				mWishStagingAreaGlowWin.Visible = false;
				mbWishStagingAreaEffectInProgress = false;
				UpdateStagingAreaArrows();
				RefreshStagingAreaCurrent();
				mWishStagingAreaOneShotTask = ObjectGuid.InvalidObjectGuid;
				break;
			}
		}

		private void KillWishStagingAreaEffect()
		{
			if (mbWishStagingAreaEffectInProgress)
			{
				if (mWishStagingAreaOneShotTask != ObjectGuid.InvalidObjectGuid)
				{
					Simulator.DestroyObject(mWishStagingAreaOneShotTask);
					mWishStagingAreaGlowFadeEffect.Duration = 0f;
					mWishStagingAreaButtonFadeEffect.Duration = 0f;
					mWishStagingAreaGlowInflateEffect.Scale = 1f;
					mWishStagingAreaButtonInflateEffect.Scale = 1f;
					(mWishStagingAreaSmokeFlareWin.EffectList[1] as FadeEffect).Duration = 0f;
					mWishStagingAreaGlowWin.Visible = false;
					mWishStagingAreaButton.Visible = false;
					mWishStagingAreaSmokeFlareWin.Visible = false;
					mWishStagingAreaOneShotTask = ObjectGuid.InvalidObjectGuid;
				}
				mbWishStagingAreaEffectInProgress = false;
			}
		}

		private void PlayDeclinedPromiseEffectStep(object stepObj)
		{
			int num = (int)stepObj;
			Window window = mWishStagingAreaSmokeFlareWin;
			FadeEffect fadeEffect = window.EffectList[1] as FadeEffect;
			WindowBase windowBase = mWishStagingAreaButton;
			InflateEffect inflateEffect = windowBase.EffectList[0] as InflateEffect;
			switch (num)
			{
			case 1:
				mbWishStagingAreaEffectInProgress = true;
				fadeEffect.Duration = mSmokeFlareFadeEffectDuration;
				window.Visible = true;
				mWishStagingAreaOneShotTask = Simulator.AddObject(new OneShotFunctionWithParams(PlayDeclinedPromiseEffectStep, 2, StopWatch.TickStyles.Seconds, mSmokeFlareFadeEffectDuration));
				break;
			case 2:
				inflateEffect.Scale = 1f;
				windowBase.Visible = false;
				mWishStagingAreaOneShotTask = Simulator.AddObject(new OneShotFunctionWithParams(PlayDeclinedPromiseEffectStep, 3, StopWatch.TickStyles.Seconds, 0.2f));
				break;
			case 3:
				fadeEffect.Duration = mSmokeFlareFadeEffectDuration;
				window.Visible = false;
				mWishStagingAreaOneShotTask = Simulator.AddObject(new OneShotFunctionWithParams(PlayDeclinedPromiseEffectStep, 4, StopWatch.TickStyles.Seconds, mSmokeFlareFadeEffectDuration));
				break;
			case 4:
				inflateEffect.Scale = mStagingAreaEffectScale;
				mWishStagingAreaOneShotTask = ObjectGuid.InvalidObjectGuid;
				mbWishStagingAreaEffectInProgress = false;
				mCurrentStagingAreaIndex = mStagingAreaDreams.Count - 1;
				RefreshStagingAreaCurrent();
				UpdateStagingAreaArrows();
				window.Tag = null;
				break;
			}
		}

		private void OnRemoveDream(IDreamAndPromise dream)
		{
			int num = mStagingAreaDreams.IndexOf(dream);
			if (num == -1)
			{
				return;
			}
			mStagingAreaDreams.Remove(dream);
			if (mCurrentStagingAreaIndex == num)
			{
				if (!mbWishStagingAreaEffectInProgress)
				{
					PlayDeclinedPromiseEffectStep(1);
				}
			}
			else
			{
				if (mCurrentStagingAreaIndex < 0 || mCurrentStagingAreaIndex >= mStagingAreaDreams.Count)
				{
					mCurrentStagingAreaIndex = 0;
				}
				if (mStagingAreaDreams.Count == 0)
				{
					mCurrentStagingAreaIndex = -1;
				}
				RefreshStagingAreaCurrent();
			}
			UpdateStagingAreaArrows();
		}

		private void OnPromiseDream(IDreamAndPromise dream)
		{
			int num = mStagingAreaDreams.IndexOf(dream);
			if (num == -1)
			{
				return;
			}
			mStagingAreaDreams.Remove(dream);
			if (mCurrentStagingAreaIndex == num)
			{
				if (mCurrentStagingAreaIndex < 0 || mCurrentStagingAreaIndex >= mStagingAreaDreams.Count)
				{
					mCurrentStagingAreaIndex = 0;
				}
				if (mStagingAreaDreams.Count == 0)
				{
					mCurrentStagingAreaIndex = -1;
				}
				RefreshStagingAreaCurrent();
			}
			UpdateStagingAreaArrows();
		}

		private void OnRefreshWishes(IDreamAndPromise[] promises, List<IDreamAndPromise> dreams)
		{
			if (mDAPModel == null)
			{
				return;
			}
			IDreamAndPromise dreamAndPromise = null;
			if (mCurrentStagingAreaIndex >= 0 && mCurrentStagingAreaIndex < mStagingAreaDreams.Count)
			{
				dreamAndPromise = mStagingAreaDreams[mCurrentStagingAreaIndex];
			}
			mStagingAreaDreams = dreams;
			mCurrentStagingAreaIndex = -1;
			if (dreamAndPromise != null)
			{
				int num = mStagingAreaDreams.IndexOf(dreamAndPromise);
				if (num != -1)
				{
					mCurrentStagingAreaIndex = num;
				}
			}
			if (mStagingAreaDreams.Count > 0 && mCurrentStagingAreaIndex == -1)
			{
				mCurrentStagingAreaIndex = 0;
			}
			RefreshStagingAreaCurrent();
			UpdateStagingAreaArrows();
			bool flag = false;
			if (promises[mDAPModel.MajorWishIndex] != null)
			{
				SetWishIcon(mWishLifetimeFrameWin, promises[0]);
				mWishLifetimeFrameWin.Visible = true;
				InflateEffect inflateEffect = mWishLifetimeCompletedPlaqueWin.EffectList[0] as InflateEffect;
				inflateEffect.Scale = 1f;
				inflateEffect.Duration = 0.1f;
				mWishLifetimeCompletedPlaqueWin.Visible = false;
				flag = true;
			}
			for (int i = 1; i < promises.Length; i++)
			{
				Button button = mWishSlotButtons[i - 1];
				if (button != null)
				{
					if (promises[i] != null)
					{
						SetWishIcon(button, promises[i]);
						button.Selected = promises[i].IsHelperDream;
						button.Visible = true;
					}
					else
					{
						button.Tag = null;
						button.Visible = false;
					}
				}
			}
			if (!flag)
			{
				ISimDescription simDescription = mHudModel.GetSimDescription();
				if (simDescription != null && simDescription.LifetimeWishNode != null && simDescription.HasCompletedLifetimeWish)
				{
					KillFulfillEffect(mWishLifetimeFrameWin);
					SetWishIcon(mWishLifetimeFrameWin, simDescription.LifetimeWishNode);
					mWishLifetimeFrameWin.Visible = true;
					InflateEffect inflateEffect2 = mWishLifetimeCompletedPlaqueWin.EffectList[0] as InflateEffect;
					inflateEffect2.Scale = 1f;
					inflateEffect2.Duration = 0.1f;
					mWishLifetimeCompletedPlaqueWin.Visible = true;
					flag = true;
				}
				else
				{
					mWishLifetimeFrameWin.Tag = null;
					mWishLifetimeFrameWin.Visible = false;
					InflateEffect inflateEffect3 = mWishLifetimeCompletedPlaqueWin.EffectList[0] as InflateEffect;
					inflateEffect3.Scale = 1f;
					inflateEffect3.Duration = 0.1f;
					mWishLifetimeCompletedPlaqueWin.Visible = false;
				}
			}
		}

		private void RefreshStagingAreaCurrent()
		{
			if (!mbWishStagingAreaEffectInProgress)
			{
				mWishStagingAreaButtonInflateEffect.Scale = 1f;
				mWishStagingAreaButtonFadeEffect.Duration = 0f;
			}
			if (mCurrentStagingAreaIndex < 0 || mCurrentStagingAreaIndex >= mStagingAreaDreams.Count)
			{
				mWishStagingAreaButton.Tag = null;
				mWishStagingGoldBorder.Visible = false;
				mWishStagingAreaButton.Visible = false;
			}
			else
			{
				SetWishIcon(mWishStagingAreaButton, mStagingAreaDreams[mCurrentStagingAreaIndex]);
				mWishStagingAreaButton.Selected = mStagingAreaDreams[mCurrentStagingAreaIndex].IsHelperDream;
				mWishStagingGoldBorder.Visible = mStagingAreaDreams[mCurrentStagingAreaIndex].IsMajorWish;
				mWishStagingAreaButton.Visible = true;
			}
		}

		private void UpdateStagingAreaArrows()
		{
			if (mStagingAreaDreams.Count > 1)
			{
				mWishStagingAreaPageLeftButton.Visible = true;
				mWishStagingAreaPageRightButton.Visible = true;
			}
			else
			{
				mWishStagingAreaPageLeftButton.Visible = false;
				mWishStagingAreaPageRightButton.Visible = false;
			}
		}

		private void OnStagingAreaPageButtonClick(WindowBase sender, UIButtonClickEventArgs eventArgs)
		{
			if (mbWishStagingAreaEffectInProgress)
			{
				KillWishStagingAreaEffect();
				mCurrentStagingAreaIndex = mStagingAreaDreams.Count - 1;
				UpdateStagingAreaArrows();
			}
			mCurrentStagingAreaIndex = (mCurrentStagingAreaIndex + ((!(sender == mWishStagingAreaPageLeftButton)) ? 1 : (mStagingAreaDreams.Count - 1))) % mStagingAreaDreams.Count;
			RefreshStagingAreaCurrent();
		}

		private void SetWishIcon(WindowBase mainWin, IDreamAndPromise wish)
		{
			mainWin.Tag = wish;
			Window window = mainWin.GetChildByID(5u, false) as Window;
			if (window != null)
			{
				window.Visible = wish.IsMLCrisisDream;
			}
			Window window2 = mainWin.GetChildByID(6u, false) as Window;
			if (window2 != null)
			{
				window2.Visible = wish.IsTeenMoodSwingDream;
			}
			Window window3 = mainWin.GetChildByID(7u, false) as Window;
			if (window3 != null)
			{
				window3.Visible = wish.IsHolidayDream;
			}
			Window window4 = mainWin.GetChildByID(1u, false) as Window;
			if (window4 != null)
			{
				Window secondaryWin = window4.GetChildByID(2u, false) as Window;
				UIUtils.SetWishIcons(wish, window4, secondaryWin);
			}
		}

		private void OnWishStagingAreaMouseDown(WindowBase sender, UIMouseEventArgs eventArgs)
		{
			eventArgs.Handled = true;
		}

		private void OnWishStagingAreaMouseUp(WindowBase sender, UIMouseEventArgs eventArgs)
		{
			if (mbWishStagingAreaEffectInProgress)
			{
				KillWishStagingAreaEffect();
				mCurrentStagingAreaIndex = mStagingAreaDreams.Count - 1;
				RefreshStagingAreaCurrent();
				UpdateStagingAreaArrows();
			}
			IDreamAndPromise dreamAndPromise = sender.Tag as IDreamAndPromise;
			if (dreamAndPromise != null)
			{
				if (eventArgs.MouseKey == MouseKeys.kMouseRight)
				{
					if (!dreamAndPromise.IsMajorWish && dreamAndPromise.IsOneOffDream)
					{
						Vector2 position = mWishTooltipAnchorWin.Parent.WindowToScreen(new Vector2(mWishTooltipAnchorWin.Area.TopLeft.x, mWishTooltipAnchorWin.Area.BottomRight.y));
						Responder.Instance.HudModel.ShowGreyedOutTooltip("Gameplay/Tutorial:CancelWish", position);
					}
					else
					{
						mDAPModel.DreamRemoved(dreamAndPromise);
						Audio.StartSound("ui_dream_deny");
					}
				}
				else if (eventArgs.MouseKey == MouseKeys.kMouseLeft)
				{
					if ((!dreamAndPromise.IsMajorWish && NextEmptyDreamSlot() != -1) || (dreamAndPromise.IsMajorWish && mWishLifetimeFrameWin.Tag == null))
					{
						if (mDAPModel.IsLifetimeWishForChild(dreamAndPromise))
						{
							Simulator.AddObject(new OneShotFunctionWithParams(ShowDreamAcceptDialog, dreamAndPromise));
						}
						else if (dreamAndPromise.IsMLCrisisDream && mDAPModel.ShouldShowMidlifeCrisisPromisePrompt())
						{
							Simulator.AddObject(new OneShotFunctionWithParams(ShowMidlifeCrisisDreamAcceptDialog, dreamAndPromise));
						}
						else
						{
							AcceptDream(dreamAndPromise);
						}
					}
					else
					{
						Vector2 position2 = mWishTooltipAnchorWin.Parent.WindowToScreen(new Vector2(mWishTooltipAnchorWin.Area.TopLeft.x, mWishTooltipAnchorWin.Area.BottomRight.y));
						Responder.Instance.HudModel.ShowGreyedOutTooltip("Ui/Tooltip/HUD/SimDisplay/Wish:WishSlotsFull", position2);
					}
				}
			}
			eventArgs.Handled = true;
		}

		private int NextEmptyDreamSlot()
		{
			for (int i = 0; i < mWishSlotButtons.Length; i++)
			{
				Button button = mWishSlotButtons[i];
				if (button.Tag == null || button.Tag is int)
				{
					return i;
				}
			}
			return -1;
		}

		private void ShowDreamAcceptDialog(object dreamObj)
		{
			IDreamAndPromise dreamAndPromise = dreamObj as IDreamAndPromise;
			if (dreamAndPromise != null)
			{
				string promptText = Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/Hud/Dreams:Accept", dreamAndPromise.Name);
				if (AcceptCancelDialog.Show(promptText))
				{
					AcceptDream(dreamAndPromise);
				}
			}
		}

		private void ShowMidlifeCrisisDreamAcceptDialog(object dreamObj)
		{
			IDreamAndPromise dreamAndPromise = dreamObj as IDreamAndPromise;
			if (dreamAndPromise != null)
			{
				string promptText = Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/Hud/Dreams:MidLifeCrisisDreamAccept", dreamAndPromise.Name);
				if (AcceptCancelDialog.Show(promptText))
				{
					AcceptDream(dreamAndPromise);
				}
			}
		}

		private void AcceptDream(IDreamAndPromise dream)
		{
			BeginDreamZoop(dream);
			AddPromise(dream);
			mDAPModel.DreamPromised(dream);
			Audio.StartSound("ui_dream_confirm");
		}

		private void BeginDreamZoop(IDreamAndPromise dream)
		{
			int num = NextEmptyDreamSlot();
			if (mStagingAreaDreams.Contains(dream) && ((!dream.IsMajorWish && num >= 0 && num < mWishSlotButtons.Length) || (dream.IsMajorWish && mWishLifetimeFrameWin.Tag == null)))
			{
				WindowBase windowBase = (dream.IsMajorWish ? ((WindowBase)mWishLifetimeFrameWin) : ((WindowBase)mWishSlotButtons[num]));
				KillFulfillEffect(windowBase);
				if (!dream.IsMajorWish)
				{
					KillBrokenPromiseEffect(windowBase);
				}
				Vector2 startPt = mWishStagingAreaButton.GetChildByID(1u, false).WindowToScreen(Vector2.Zero);
				Vector2 endPt = windowBase.GetChildByID(1u, false).WindowToScreen(Vector2.Zero);
				UIImage image = ((mWishStagingAreaButton.GetChildByID(1u, false) as Window).Drawable as ImageDrawable).Image;
				UIImage image2 = ((mWishStagingAreaButton.GetChildByID(2u, true) as Window).Drawable as ImageDrawable).Image;
				Window window = windowBase.GetChildByID(3u, false) as Window;
				window.Tag = Simulator.AddObject(new OneShotFunctionWithParams(PlayPromiseWishEffect, windowBase));
				IconZoop.Zoop(image2, image, startPt, endPt, dream, OnZoopFinished);
			}
		}

		public bool AddPromise(IDreamAndPromise promise)
		{
			if (promise.IsMajorWish)
			{
				SetWishIcon(mWishLifetimeFrameWin, promise);
				Window window = mWishLifetimeFrameWin.GetChildByID(1u, false) as Window;
				window.Visible = false;
				mWishLifetimeFrameWin.Visible = true;
			}
			else
			{
				int num = NextEmptyDreamSlot();
				if (num >= 0 && num <= mWishSlotButtons.Length)
				{
					SetWishIcon(mWishSlotButtons[num], promise);
					Window window2 = mWishSlotButtons[num].GetChildByID(1u, false) as Window;
					window2.Visible = false;
					mWishSlotButtons[num].Visible = true;
					mWishSlotButtons[num].Selected = false;
					return true;
				}
			}
			return false;
		}

		public void OnZoopFinished(object zoopTag)
		{
			IDreamAndPromise dreamAndPromise = zoopTag as IDreamAndPromise;
			if (dreamAndPromise == null)
			{
				return;
			}
			if (dreamAndPromise.IsMajorWish)
			{
				Window window = mWishLifetimeFrameWin.GetChildByID(1u, false) as Window;
				InflateEffect inflateEffect = window.EffectList[0] as InflateEffect;
				inflateEffect.Scale = 1f;
				window.Visible = true;
				return;
			}
			int num = 0;
			Button[] array = mWishSlotButtons;
			foreach (Button button in array)
			{
				if (button.Tag == zoopTag)
				{
					Window window2 = button.GetChildByID(1u, false) as Window;
					InflateEffect inflateEffect2 = window2.EffectList[0] as InflateEffect;
					inflateEffect2.Scale = 1f;
					window2.Visible = true;
					button.Selected = dreamAndPromise.IsHelperDream;
					break;
				}
				num++;
			}
		}

		private void PlayPromiseWishEffect(object slotObj)
		{
			WindowBase windowBase = slotObj as WindowBase;
			if (!(windowBase == null))
			{
				Window window = windowBase.GetChildByID(3u, false) as Window;
				FadeEffect fadeEffect = window.EffectList[1] as FadeEffect;
				fadeEffect.Duration = mFulfillPromiseGlowEffectDuration;
				window.Visible = true;
				window.Tag = Simulator.AddObject(new OneShotFunctionWithParams(ShutdownPromiseWishEffect, windowBase, StopWatch.TickStyles.Seconds, mFulfillPromiseGlowEffectDuration));
			}
		}

		private void ShutdownPromiseWishEffect(object slotObj)
		{
			WindowBase windowBase = slotObj as WindowBase;
			if (!(windowBase == null))
			{
				Window window = windowBase.GetChildByID(3u, false) as Window;
				FadeEffect fadeEffect = window.EffectList[1] as FadeEffect;
				fadeEffect.Duration = mFulfillPromiseGlowEffectDuration;
				window.Tag = null;
				window.Visible = false;
			}
		}

		private void OnFulfillPromise(IDreamAndPromise promise)
		{
			if (promise.IsMajorWish)
			{
				if (mWishLifetimeFrameWin.Tag == promise)
				{
					mWishLifetimeFrameWin.Tag = null;
					mWishLifetimeFrameWin.Tag = 1;
					PlayFulfillPromiseEffectStep(mWishLifetimeFrameWin);
				}
				return;
			}
			Button[] array = mWishSlotButtons;
			foreach (Button button in array)
			{
				if (button.Tag == promise)
				{
					button.Tag = null;
					button.Tag = 1;
					PlayFulfillPromiseEffectStep(button);
					break;
				}
			}
		}

		private void PlayFulfillPromiseEffectStep(object slotObj)
		{
			WindowBase windowBase = slotObj as WindowBase;
			if (windowBase == null || !(windowBase.Tag is int))
			{
				return;
			}
			int num = (int)windowBase.Tag;
			Window window = windowBase.GetChildByID(3u, false) as Window;
			FadeEffect fadeEffect = window.EffectList[1] as FadeEffect;
			Window window2 = windowBase.GetChildByID(1u, false) as Window;
			InflateEffect inflateEffect = window2.EffectList[0] as InflateEffect;
			switch (num)
			{
			case 1:
				fadeEffect.Duration = mFulfillPromiseGlowEffectDuration;
				window.Visible = true;
				windowBase.Tag = 2;
				window.Tag = Simulator.AddObject(new OneShotFunctionWithParams(PlayFulfillPromiseEffectStep, windowBase, StopWatch.TickStyles.Seconds, mFulfillPromiseGlowEffectDuration));
				break;
			case 2:
				if (windowBase == mWishLifetimeFrameWin)
				{
					InflateEffect inflateEffect2 = mWishLifetimeCompletedPlaqueWin.EffectList[0] as InflateEffect;
					inflateEffect2.Scale = mStagingAreaEffectScale;
					inflateEffect2.Duration = mLifetimePlaqueEffectDuration;
					mWishLifetimeCompletedPlaqueWin.Visible = true;
				}
				else
				{
					inflateEffect.Scale = mStagingAreaEffectScale;
					window2.Visible = false;
				}
				windowBase.Tag = 3;
				window.Tag = Simulator.AddObject(new OneShotFunctionWithParams(PlayFulfillPromiseEffectStep, windowBase, StopWatch.TickStyles.Seconds, mFulfillPromiseIconGrowEffectDuration / 2f));
				break;
			case 3:
				fadeEffect.Duration = mFulfillPromiseGlowEffectDuration;
				window.Visible = false;
				RewardTraitsPanel.Instance.TriggerWishFulfilledEffect();
				inflateEffect.Scale = mStagingAreaEffectScale;
				window2.Visible = true;
				if (windowBase != mWishLifetimeFrameWin)
				{
					windowBase.Visible = false;
					windowBase.Tag = null;
				}
				else
				{
					ISimDescription simDescription = Responder.Instance.HudModel.GetSimDescription();
					if (simDescription != null && simDescription.LifetimeWishNode != null)
					{
						windowBase.Tag = simDescription.LifetimeWishNode;
						windowBase.Visible = true;
					}
				}
				window.Tag = null;
				break;
			}
		}

		private void KillFulfillPromiseEffects()
		{
			for (int i = 0; i < mWishSlotButtons.Length; i++)
			{
				KillFulfillEffect(mWishSlotButtons[i]);
			}
			KillFulfillEffect(mWishLifetimeFrameWin);
		}

		private void KillFulfillEffect(WindowBase mainWin)
		{
			Window window = mainWin.GetChildByID(3u, false) as Window;
			if (window.Visible)
			{
				if (window.Tag is ObjectGuid)
				{
					RewardTraitsPanel.Instance.TriggerWishFulfilledEffect();
					Simulator.DestroyObject((ObjectGuid)window.Tag);
					window.Tag = null;
				}
				(window.EffectList[1] as FadeEffect).Duration = 0f;
				window.Visible = false;
				Window window2 = mainWin.GetChildByID(1u, false) as Window;
				mainWin.Visible = true;
				window2.Visible = true;
				mainWin.Visible = false;
			}
		}

		private void OnBreakPromise(IDreamAndPromise promise)
		{
			Button[] array = mWishSlotButtons;
			foreach (Button button in array)
			{
				if (button.Tag == promise)
				{
					button.Tag = null;
					button.Tag = 1;
					PlayBrokenPromiseEffectStep(button);
					break;
				}
			}
		}

		private void PlayBrokenPromiseEffectStep(object slotObj)
		{
			WindowBase windowBase = slotObj as WindowBase;
			if (!(windowBase == null) && windowBase.Tag is int)
			{
				int num = (int)windowBase.Tag;
				Window window = windowBase.GetChildByID(4u, true) as Window;
				FadeEffect fadeEffect = window.EffectList[1] as FadeEffect;
				Window window2 = windowBase.GetChildByID(1u, false) as Window;
				InflateEffect inflateEffect = window2.EffectList[0] as InflateEffect;
				switch (num)
				{
				case 1:
					fadeEffect.Duration = mSmokeFlareFadeEffectDuration;
					window.Visible = true;
					windowBase.Tag = 2;
					window.Tag = Simulator.AddObject(new OneShotFunctionWithParams(PlayBrokenPromiseEffectStep, windowBase, StopWatch.TickStyles.Seconds, mSmokeFlareFadeEffectDuration));
					break;
				case 2:
					inflateEffect.Scale = 1f;
					window2.Visible = false;
					windowBase.Tag = 3;
					window.Tag = Simulator.AddObject(new OneShotFunctionWithParams(PlayBrokenPromiseEffectStep, windowBase, StopWatch.TickStyles.Seconds, 0.2f));
					break;
				case 3:
					fadeEffect.Duration = mSmokeFlareFadeEffectDuration;
					window.Visible = false;
					windowBase.Tag = 4;
					window.Tag = Simulator.AddObject(new OneShotFunctionWithParams(PlayBrokenPromiseEffectStep, windowBase, StopWatch.TickStyles.Seconds, mSmokeFlareFadeEffectDuration));
					break;
				case 4:
					inflateEffect.Scale = mStagingAreaEffectScale;
					window2.Visible = true;
					windowBase.Visible = false;
					windowBase.Tag = null;
					window.Tag = null;
					break;
				}
			}
		}

		private void KillBrokenPromiseEffects()
		{
			for (int i = 0; i < mWishSlotButtons.Length; i++)
			{
				KillBrokenPromiseEffect(mWishSlotButtons[i]);
			}
		}

		private void KillBrokenPromiseEffect(WindowBase slot)
		{
			Window window = slot.GetChildByID(4u, true) as Window;
			if (window.Tag is ObjectGuid)
			{
				Simulator.DestroyObject((ObjectGuid)window.Tag);
				window.Tag = null;
				(window.EffectList[1] as FadeEffect).Duration = 0f;
				window.Visible = false;
			}
			Window window2 = slot.GetChildByID(1u, false) as Window;
			slot.Visible = true;
			window2.Visible = true;
			slot.Visible = false;
		}

		private void OnVerifyUI(out IDreamAndPromise[] promises, out List<IDreamAndPromise> dreams)
		{
			promises = new IDreamAndPromise[mWishSlotButtons.Length + 1];
			promises[0] = mWishLifetimeFrameWin.Tag as IDreamAndPromise;
			for (int i = 0; i < mWishSlotButtons.Length; i++)
			{
				promises[i + 1] = mWishSlotButtons[i].Tag as IDreamAndPromise;
			}
			dreams = new List<IDreamAndPromise>(mStagingAreaDreams);
		}

		private void OnWishSlotButtonMouseDown(WindowBase sender, UIMouseEventArgs eventArgs)
		{
			eventArgs.Handled = true;
			if (eventArgs.MouseKey == MouseKeys.kMouseRight)
			{
				Audio.StartSound("ui_tertiary_button");
			}
		}

		private void OnWishSlotButtonMouseUp(WindowBase sender, UIMouseEventArgs eventArgs)
		{
			IDreamAndPromise dreamAndPromise = sender.Tag as IDreamAndPromise;
			if (dreamAndPromise != null)
			{
				if (eventArgs.MouseKey == MouseKeys.kMouseRight)
				{
					if (dreamAndPromise.IsOneOffDream)
					{
						Vector2 position = mWishTooltipAnchorWin.Parent.WindowToScreen(new Vector2(mWishTooltipAnchorWin.Area.TopLeft.x, mWishTooltipAnchorWin.Area.BottomRight.y));
						Responder.Instance.HudModel.ShowGreyedOutTooltip("Gameplay/Tutorial:CancelWish", position);
					}
					else if (dreamAndPromise.IsMLCrisisDream)
					{
						Vector2 position2 = mWishTooltipAnchorWin.Parent.WindowToScreen(new Vector2(mWishTooltipAnchorWin.Area.TopLeft.x, mWishTooltipAnchorWin.Area.BottomRight.y));
						Responder.Instance.HudModel.ShowGreyedOutTooltip("Ui/Caption/Hud/Dreams:MidLifeCrisisDreamUnableToCancel", position2);
					}
					else
					{
						mDAPModel.PromiseBroken(dreamAndPromise);
						Audio.StartSound("ui_dream_deny");
					}
				}
				else if (eventArgs.MouseKey == MouseKeys.kMouseLeft && (eventArgs.Modifiers & Modifiers.kModifierMaskControl) != 0 && mHudModel.CheatsEnabled)
				{
					mDAPModel.PromiseFullfilled(dreamAndPromise);
				}
			}
			eventArgs.Handled = true;
		}

		private void OnTemperatureWaveChanged(WaveTypes waveType)
		{
			UpdateTemperatureWaveType(waveType);
		}

		private void UpdateTemperatureWaveType(WaveTypes waveType)
		{
			if (!(mCurrentSeasonWindow != null))
			{
				return;
			}
			uint num = 0u;
			WindowBase childByIndex = mCurrentSeasonWindow.GetChildByIndex(num);
			while (childByIndex != null)
			{
				switch (childByIndex.ID)
				{
				case 1u:
					childByIndex.Visible = waveType == WaveTypes.HeatWave;
					break;
				case 2u:
					childByIndex.Visible = waveType == WaveTypes.ColdWave;
					break;
				}
				childByIndex = mCurrentSeasonWindow.GetChildByIndex(++num);
			}
		}

		private void UpdateSeason()
		{
			if (mCurrentSeasonWindow != null)
			{
				mCurrentSeasonWindow.Visible = false;
			}
			switch (mHudModel.GetCurrentSeason())
			{
			case Season.Summer:
				mCurrentSeasonWindow = GetChildByID(116779073u, true);
				mSeasonIndicatorHolder.Tag = Season.Summer;
				break;
			case Season.Fall:
				mCurrentSeasonWindow = GetChildByID(116779074u, true);
				mSeasonIndicatorHolder.Tag = Season.Fall;
				break;
			case Season.Winter:
				mCurrentSeasonWindow = GetChildByID(116779075u, true);
				mSeasonIndicatorHolder.Tag = Season.Winter;
				break;
			case Season.Spring:
				mCurrentSeasonWindow = GetChildByID(116779076u, true);
				mSeasonIndicatorHolder.Tag = Season.Spring;
				break;
			}
			mCurrentSeasonWindow.Visible = true;
		}

		private Tooltip CreateSeasonTooltip(Vector2 mousePosition, WindowBase parent, ref Vector2 tooltipPosition)
		{
			return new SeasonTooltip();
		}

		private Tooltip CreateBuffTooltip(Vector2 mousePosition, WindowBase parent, ref Vector2 tooltipPosition)
		{
			IBuff buff = parent.Tag as IBuff;
			if (buff != null)
			{
				Tooltip tooltip = new MoodletTooltip(buff);
				tooltipPosition = mMoodletTooltipAnchorWin.Parent.WindowToScreen(new Vector2(mMoodletTooltipAnchorWin.Area.TopLeft.x, mMoodletTooltipAnchorWin.Area.BottomRight.y));
				tooltipPosition.y -= tooltip.TooltipWindow.Area.Height;
				return tooltip;
			}
			return null;
		}

		private void UpdateMoodBar(SimInfo info)
		{
			if (info == null)
			{
				return;
			}
			int num = info.mMoodValue;
			if (mMoodValue != num)
			{
				float num2 = mHudModel.MoodValueMin;
				float num3 = 0f;
				float num4 = mHudModel.MoodValueLifetimeRewards;
				float num5 = mHudModel.MoodValueMax;
				if (num != int.MaxValue)
				{
					Rect area = mMoodMeterSizeControlWin.Area;
					float num6 = 0f;
					if ((float)num <= num3)
					{
						num6 = ((float)num - num2) / (num3 - num2) * mMoodMeterHalfwayMarker;
					}
					else
					{
						num6 = ((!((float)num <= num4)) ? (((float)num - num4) / (num5 - num4) * (1f - mMoodMeterBonusMarker) + mMoodMeterBonusMarker) : (((float)num - num3) / (num4 - num3) * (mMoodMeterBonusMarker - mMoodMeterHalfwayMarker) + mMoodMeterHalfwayMarker));
					}
					area.Set(area.TopLeft.x, area.BottomRight.y - num6 * mMoodMeterFullHeight, area.BottomRight.x, area.BottomRight.y);
					mMoodMeterSizeControlWin.Area = area;
					mMoodMeterBackgroundFillWin.ShadeColor = info.mMoodBackColor;
					mMoodMeterForegroundFillWin.ShadeColor = info.mMoodFillColor;
					mMoodMeterGlowWin.Visible = (float)num >= num4;
				}
				mMoodValue = num;
			}
		}

		private void UpdateMagicMotiveBar(SimInfo info)
		{
			if (info != null && info.OccultInfo != null && (IsFairyAndChildOrOlder(info) || IsWitchAndTeenOrOlder(info)))
			{
				mMagicMotiveBarWindow.Visible = true;
				OnMotivesChanged(info);
			}
			else
			{
				mMagicMotiveBarWindow.Visible = false;
			}
		}

		private bool IsFairyAndChildOrOlder(SimInfo info)
		{
			if (info.OccultInfo.OccultType == OccultTypes.Fairy)
			{
				return (info.mAge & (CASAgeGenderFlags.Child | CASAgeGenderFlags.Teen | CASAgeGenderFlags.YoungAdult | CASAgeGenderFlags.Adult | CASAgeGenderFlags.Elder)) != 0;
			}
			return false;
		}

		private bool IsWitchAndTeenOrOlder(SimInfo info)
		{
			if (info.OccultInfo.OccultType == OccultTypes.Witch)
			{
				return (info.mAge & (CASAgeGenderFlags.Teen | CASAgeGenderFlags.YoungAdult | CASAgeGenderFlags.Adult | CASAgeGenderFlags.Elder)) != 0;
			}
			return false;
		}

		private void UpdateSimBust(bool useCurrentThumbAsPlaceholder)
		{
			ImageDrawable imageDrawable = mBustWin.Drawable as ImageDrawable;
			if (imageDrawable != null && mSimGuid != ObjectGuid.InvalidObjectGuid)
			{
				int num = (int)mMood;
				if (num < 0)
				{
					num = 0;
				}
				ThumbnailKey thumbnailForGameObject = mHudModel.GetThumbnailForGameObject(mSimGuid, ThumbnailSize.Large, num);
				thumbnailForGameObject.mCamera = ThumbnailCamera.BustCam;
				if (useCurrentThumbAsPlaceholder)
				{
					imageDrawable.Image = UIManager.GetThumbnailImage(thumbnailForGameObject, imageDrawable.Image);
				}
				else
				{
					UIImage placeholderImageForSimBust = mHudModel.SimImageCache().GetPlaceholderImageForSimBust(mSimGuid);
					imageDrawable.Image = UIManager.GetThumbnailImage(thumbnailForGameObject, placeholderImageForSimBust);
				}
				mHudModel.SimImageCache().CacheBustImageForSim(mSimGuid, imageDrawable.Image);
				mBustWin.Invalidate();
				mBustWin.Visible = true;
			}
			else
			{
				mBustWin.Visible = false;
			}
		}

		private void UpdateMoodTooltip()
		{
			SimInfo currentSimInfo = mHudModel.GetCurrentSimInfo();
			if (currentSimInfo != null)
			{
				int mActualMoodFlavor = currentSimInfo.mActualMoodFlavor;
				string tooltipText = Responder.Instance.LocalizationModel.LocalizeString("Ui/Tooltip/HUD/SimDisplay:MoodFlavor" + mActualMoodFlavor);
				mMoodMeterSizeReferenceWin.TooltipText = tooltipText;
			}
		}

		private Tooltip CreateMoodMeterTooltip(Vector2 mousePosition, WindowBase parent, ref Vector2 tooltipPosition)
		{
			SimInfo currentSimInfo = mHudModel.GetCurrentSimInfo();
			if (currentSimInfo != null)
			{
				Tooltip tooltip = new MoodMeterTooltip(currentSimInfo);
				tooltipPosition = mMoodletTooltipAnchorWin.Parent.WindowToScreen(new Vector2(mMoodletTooltipAnchorWin.Area.TopLeft.x, mMoodletTooltipAnchorWin.Area.BottomRight.y));
				tooltipPosition.y -= tooltip.TooltipWindow.Area.Height;
				return tooltip;
			}
			return null;
		}

		private void PopulateBuffGrid(SimInfo info)
		{
			ResourceKey resKey = ResourceKey.CreateUILayoutKey("HUDMoodletGridCell", 0u);
			mMoodletItemGrid.Clear();
			if (info == null || info.mBuffs.Count <= 0)
			{
				return;
			}
			List<IBuff> list = new List<IBuff>(info.mBuffs);
			foreach (IBuff item in list)
			{
				int exportID = 1;
				switch (item.UIBuffPolarity)
				{
				case BuffPolarity.Positive:
					exportID = 1;
					break;
				case BuffPolarity.Negative:
					exportID = 2;
					break;
				case BuffPolarity.Neutral:
					exportID = 3;
					break;
				}
				Window window = UIManager.LoadLayout(resKey).GetWindowByExportID(exportID) as Window;
				if (window != null)
				{
					window.Tag = item;
					window.CreateTooltipCallbackFunction = CreateBuffTooltip;
					Window window2 = window.GetChildByID(116766768u, true) as Window;
					ImageDrawable imageDrawable = window2.Drawable as ImageDrawable;
					if (imageDrawable != null)
					{
						imageDrawable.Image = UIManager.LoadUIImage(item.ThumbKey);
					}
					Text text = window.GetChildByID(116766769u, true) as Text;
					Window window3 = window.GetChildByID(116766770u, true) as Window;
					string timeLeftText = GetTimeLeftText(item);
					if (timeLeftText != string.Empty)
					{
						text.Caption = timeLeftText;
						text.Visible = true;
						window3.Visible = false;
					}
					else
					{
						text.Visible = false;
						window3.Visible = true;
					}
					mMoodletItemGrid.AddItem(new ItemGridCellItem(window, item));
				}
			}
		}

		private void UpdateMoodletTimeouts()
		{
			foreach (ItemGridCellItem item in mMoodletItemGrid.Items)
			{
				IBuff buff = item.mTag as IBuff;
				if (buff != null)
				{
					Text text = item.mWin.GetChildByID(116766769u, true) as Text;
					Window window = item.mWin.GetChildByID(116766770u, true) as Window;
					string timeLeftText = GetTimeLeftText(buff);
					if (timeLeftText != string.Empty)
					{
						text.Caption = timeLeftText;
						text.Visible = true;
						window.Visible = false;
					}
					else
					{
						text.Visible = false;
						window.Visible = true;
					}
				}
			}
		}

		private string GetTimeLeftText(IBuff buff)
		{
			if (buff.UITimeoutCount < 0f)
			{
				return string.Empty;
			}
			return Responder.Instance.LocalizationModel.LocalizeRelativeTime("Ui/Caption/HUD/Buffs:Timeout", buff.UITimeoutCount, true);
		}

		private void UpdateWishArea()
		{
			ISimDescription simDescription = mHudModel.GetSimDescription();
			if (simDescription.IsEP11Bot && !simDescription.HasTrait(1433270944659617984uL))
			{
				mNoLifetimeWishCoverUpWinRobot.Visible = true;
				mNoLifetimeWishCoverUpWinPet.Visible = false;
				mNoWishCoverUpWinChildPet.Visible = false;
				mNoWishCoverUpWin.Visible = false;
			}
			else if (simDescription.IsHuman)
			{
				mNoLifetimeWishCoverUpWinRobot.Visible = false;
				mNoLifetimeWishCoverUpWinPet.Visible = false;
				mNoWishCoverUpWinChildPet.Visible = false;
				mNoWishCoverUpWin.Visible = simDescription.ToddlerOrBelow;
			}
			else
			{
				mNoLifetimeWishCoverUpWinRobot.Visible = false;
				mNoLifetimeWishCoverUpWinPet.Visible = true;
				mNoWishCoverUpWinChildPet.Visible = simDescription.Child;
				mNoWishCoverUpWin.Visible = false;
			}
		}

		private void PulseTracker()
		{
			if (mQuestTrackerPulseWindow != null)
			{
				mQuestTrackerPulseWindow.EffectFinished -= OnTrackerPulseIn;
				mQuestTrackerPulseWindow.EffectFinished += OnTrackerPulseIn;
				mQuestTrackerPulseWindow.Visible = true;
			}
		}

		private void OnTrackerPulseIn(WindowBase sender, UIHandledEventArgs args)
		{
			if (sender == mQuestTrackerPulseWindow && sender.Visible)
			{
				mQuestTrackerPulseWindow.EffectFinished -= OnTrackerPulseIn;
				mQuestTrackerPulseWindow.Visible = false;
				args.Handled = true;
			}
		}

		public void UpdateQuestTracker()
		{
			UpdateQuestTracker(true);
		}

		public void UpdateQuestTracker(bool canFlash)
		{
			bool flag = false;
			if (mOppsModel.HasAnyOpportunity())
			{
				int num = 0;
				OpportunityData opportunity = default(OpportunityData);
				switch (GameUtils.GetCurrentWorld())
				{
				case WorldName.China:
					num = 3;
					break;
				case WorldName.Egypt:
					num = 4;
					break;
				case WorldName.France:
					num = 5;
					break;
				default:
					num = 0;
					break;
				}
				int num2 = 0;
				if (mOppsModel.GetOpportunity(OpportunitiesPanel.Instance.CurrentOppIndex, ref opportunity))
				{
					num2 = OpportunitiesPanel.Instance.CurrentOppIndex;
				}
				else if (mOppsModel.GetOpportunity(mLastOppIndex, ref opportunity))
				{
					num2 = mLastOppIndex;
				}
				else if (mOppsModel.GetOpportunity(num, ref opportunity))
				{
					num2 = num;
				}
				else
				{
					for (int i = 0; i < 9; i++)
					{
						if (mOppsModel.GetOpportunity(i, ref opportunity))
						{
							num2 = i;
							break;
						}
					}
				}
				mLastOppIndex = num2;
				if (!mTrackerToggleButton.Visible)
				{
					flag = true;
				}
				mTrackerToggleButton.Visible = true;
				if (QuestTrackerVisibility)
				{
					if (num2 == 5 || num2 == 3 || num2 == 4)
					{
						mTrackerJournalButton.Visible = true;
						mQuestWindowInteractionButton.Position = kQuestWindowInteractionButtonWithJournalPosition;
					}
					else
					{
						mTrackerJournalButton.Visible = false;
						mQuestWindowInteractionButton.Position = kQuestWindowInteractionButtonNoJournalButtonPosition;
					}
					string text = string.Empty;
					foreach (string item in opportunity.mProgressText)
					{
						if (!string.IsNullOrEmpty(text))
						{
							text += "\n";
						}
						text += item;
					}
					mQuestWindowTodoText.Caption = text;
					string empty = string.Empty;
					empty += opportunity.mInteractionText;
					mQuestWindowInteractionButton.Visible = !string.IsNullOrEmpty(empty);
					if (mQuestWindowInteractionButton.Caption != empty)
					{
						flag = true;
					}
					mQuestWindowInteractionButton.Caption = empty;
					mQuestWindowInteractionButton.Invalidate();
					mQuestWindowInteractionButton.TooltipText = text;
					if (mQuestWindowInteractionButton.Visible)
					{
						mQuestWindowTodoText.Caption = string.Empty;
						UIUtils.TooltipEllipsisTextIfNecessary(mQuestWindowInteractionButton);
					}
					mQuestWindowInteractionButton.Tag = num2;
					float num3 = 0f;
					float height = mQuestWindowTodoText.Area.Height;
					mQuestWindowTodoText.AutoSize(true);
					Rect area = mQuestWindowTodoText.Area;
					if (area.Height < mMinQuestWindowTextHeight || string.IsNullOrEmpty(mQuestWindowTodoText.Caption))
					{
						area.Height = mMinQuestWindowTextHeight;
						mQuestWindowTodoText.Area = area;
					}
					num3 = area.Height - height;
					Rect area2 = mQuestWindow.Area;
					height = area2.Height;
					area2.Height += num3;
					Vector2 position = mQuestWindow.Position;
					position.y -= area2.Height - height;
					mQuestWindow.Area = area2;
					mQuestWindow.Position = position;
					foreach (EffectBase effect in mQuestWindow.EffectList)
					{
						GlideEffect glideEffect = effect as GlideEffect;
						if (glideEffect != null)
						{
							glideEffect.Offset = new Vector2(0f, area2.Height);
						}
					}
					mQuestWindow.Visible = true;
					mTrackerToggleButton.Selected = true;
					if (flag && canFlash)
					{
						PulseTracker();
					}
				}
				else
				{
					mQuestWindow.Visible = false;
				}
			}
			else
			{
				mTrackerToggleButton.Visible = false;
				mQuestWindow.Visible = false;
			}
		}

		private bool IsJobTrackerJob(IOccupationEntry currentJob)
		{
			if (!currentJob.UsesJobTracker)
			{
				return false;
			}
			return true;
		}

		public void UpdateJobTracker()
		{
			IOccupationEntry currentOccupation = mHudModel.CurrentOccupation;
			if (currentOccupation != null && IsJobTrackerJob(currentOccupation) && JobTrackerVisibility)
			{
				Dictionary<uint, TaskInfo> activeJobTasks = currentOccupation.ActiveJobTasks;
				if (activeJobTasks.Count > 0)
				{
					if (mJobTrackerWindowJobText.Visible && mHudModel.SimOnJobLot)
					{
						mShowJobTracker = true;
					}
					mJobTrackerWindowJobText.Visible = false;
					mJobTrackerTaskItemGrid.Clear();
					Text text = mJobTrackerWindow.GetChildByID(1u, true) as Text;
					text.Caption = currentOccupation.ActiveJobTitle;
					float height = text.Area.Height;
					text.AutoSize(true);
					float num = text.Area.Height - height;
					List<string> list = currentOccupation.ActiveJobExtraInfo();
					if (list != null)
					{
						ResourceKey resKey = ResourceKey.CreateUILayoutKey("HUDJobTrackerTaskItemExtraInfo", 0u);
						foreach (string item3 in list)
						{
							Window window = UIManager.LoadLayout(resKey).GetWindowByExportID(1) as Window;
							if (window != null)
							{
								WindowBase childByID = window.GetChildByID(1u, true);
								childByID.Caption = item3;
							}
							ItemGridCellItem item = new ItemGridCellItem(window, null);
							mJobTrackerTaskItemGrid.AddItem(item);
						}
					}
					ResourceKey resKey2 = ResourceKey.CreateUILayoutKey("HUDJobTrackerTaskItem", 0u);
					foreach (TaskInfo value in activeJobTasks.Values)
					{
						Window window2 = UIManager.LoadLayout(resKey2).GetWindowByExportID(1) as Window;
						if (window2 != null)
						{
							Text text2 = window2.GetChildByID(1u, true) as Text;
							text2.Caption = value.TaskDescription;
							if (value.IsComplete)
							{
								WindowBase childByID2 = window2.GetChildByID(3u, true);
								childByID2.Visible = true;
							}
						}
						ItemGridCellItem item2 = new ItemGridCellItem(window2, null);
						mJobTrackerTaskItemGrid.AddItem(item2);
					}
					mJobTrackerTaskItemGrid.VisibleRows = (uint)mJobTrackerTaskItemGrid.Count;
					mJobTrackerTaskItemGrid.Visible = true;
					float height2 = mJobTrackerTaskItemGrid.Area.Height;
					Rect area = mJobTrackerTaskItemGrid.Area;
					area.Height = mJobTrackerTaskItemGrid.CellArea.y * (float)mJobTrackerTaskItemGrid.VisibleRows;
					mJobTrackerTaskItemGrid.Area = area;
					float num2 = mJobTrackerTaskItemGrid.Area.Height - height2 + num;
					Rect area2 = mJobTrackerWindow.Area;
					height2 = area2.Height;
					area2.Height += num2;
					mJobTrackerWindow.Area = area2;
					CheckSkewerDisplacement();
					JobTrackerWindowVisible = true;
					return;
				}
			}
			JobTrackerWindowVisible = false;
		}

		private void CheckSkewerDisplacement()
		{
			WindowBase parent = mJobTrackerWindow.Parent;
			float num = parent.WindowToScreen(mJobTrackerWindow.Area.BottomRight).y + kSkewerPadding;
			Vector2 minumumSimSkewerPosition = Skewer.GetMinumumSimSkewerPosition();
			Vector2 minumumPetSkewerPosition = Skewer.GetMinumumPetSkewerPosition();
			if (minumumPetSkewerPosition != Vector2.Invalid && num > minumumPetSkewerPosition.y)
			{
				parent.Position = new Vector2(minumumPetSkewerPosition.x + kSkewerDisplacement, parent.Position.y);
			}
			else if (num > minumumSimSkewerPosition.y)
			{
				parent.Position = new Vector2(minumumSimSkewerPosition.x + kSkewerDisplacement, parent.Position.y);
			}
			else
			{
				parent.Position = new Vector2(0f, parent.Position.y);
			}
		}

		ulong ITooltippable.ShouldShowTooltip(Vector2 mousePosition, WindowBase mousedOverWindow)
		{
			bool flag = false;
			for (int i = 0; i < mWishSlotButtons.Length; i++)
			{
				if (mousedOverWindow == mWishSlotButtons[i])
				{
					flag = true;
				}
			}
			if (flag || mousedOverWindow == mWishLifetimeFrameWin || mousedOverWindow == mWishStagingAreaButton)
			{
				IDreamAndPromise dreamAndPromise = mousedOverWindow.Tag as IDreamAndPromise;
				if (dreamAndPromise != null)
				{
					return (ulong)dreamAndPromise.GetHashCode();
				}
			}
			uint iD = mousedOverWindow.ID;
			if (iD == 116774976 || iD == 116774979)
			{
				IOccupationEntry currentOccupation = mHudModel.CurrentOccupation;
				if (currentOccupation != null && currentOccupation.IsActive && currentOccupation.ShouldShowJobTrackerTooltip)
				{
					return currentOccupation.CareerGuid;
				}
			}
			return 0uL;
		}

		Tooltip ITooltippable.CreateTooltip(Vector2 mousePosition, WindowBase mousedOverWindow, ref Vector2 tooltipPosition)
		{
			bool flag = false;
			for (int i = 0; i < mWishSlotButtons.Length; i++)
			{
				if (mousedOverWindow == mWishSlotButtons[i])
				{
					flag = true;
				}
			}
			bool flag2 = mousedOverWindow == mWishStagingAreaButton;
			if (flag || mousedOverWindow == mWishLifetimeFrameWin || flag2)
			{
				IDreamAndPromise dreamAndPromise = mousedOverWindow.Tag as IDreamAndPromise;
				if (dreamAndPromise != null)
				{
					Tooltip tooltip = ((mousedOverWindow == mWishLifetimeFrameWin || dreamAndPromise.IsMajorWish) ? ((Tooltip)new LifetimeWishTooltip(dreamAndPromise, !flag2)) : ((Tooltip)new WishTooltip(dreamAndPromise, flag2)));
					Window window = (dreamAndPromise.IsMajorWish ? mLifetimeWishTooltipAnchorWin : mWishTooltipAnchorWin);
					tooltipPosition = window.Parent.WindowToScreen(new Vector2(window.Area.TopLeft.x, window.Area.BottomRight.y));
					tooltipPosition.y -= tooltip.TooltipWindow.Area.Height;
					return tooltip;
				}
			}
			uint iD = mousedOverWindow.ID;
			if (iD == 116774976 || iD == 116774979)
			{
				IOccupationEntry currentOccupation = mHudModel.CurrentOccupation;
				if (currentOccupation != null && currentOccupation.IsActive && currentOccupation.ShouldShowJobTrackerTooltip)
				{
					return currentOccupation.JobTrackerTooltip();
				}
			}
			return null;
		}

		void ITooltippable.NotifyTooltipHidden()
		{
		}

		bool ITooltippable.UseDefaultTiming(ref float startTime, ref float timeoutTime, ref float transitionTime)
		{
			return true;
		}
	}
}
