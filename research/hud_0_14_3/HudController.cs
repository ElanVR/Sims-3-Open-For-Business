using System;
using Sims3.SimIFace;
using Sims3.SimIFace.VideoRecording;

namespace Sims3.UI.Hud;

public class HudController : IDisposable
{
	internal delegate void InfoStateChangeHandler(InfoState state);

	internal delegate void InfoStateFlashHandler(InfoState state, Color color);

	private const uint kCarryingCommandFlag = 32768u;

	private static HudController sController;

	private IHudModel mHudModel;

	private InfoState mInfoState = InfoState.None;

	private WindowBase mCategoryWindow;

	public static readonly uint kNegativeFlashColor = 452984273u;

	public static readonly uint kNeutralFlashColor = 449969663u;

	public static readonly uint kPositiveFlashColor = 449970129u;

	private bool mAllowMapViewController = true;

	public static InfoState InfoState
	{
		get
		{
			if (sController != null)
			{
				return sController.mInfoState;
			}
			return InfoState.None;
		}
	}

	public static bool EnableBuildMode
	{
		set
		{
			Puck.BuildModeEnabled = value;
		}
	}

	public static bool EnableBuyMode
	{
		set
		{
			Puck.BuyModeEnabled = value;
		}
	}

	public static WallMode SetWallMode
	{
		set
		{
			Instance.Model.WallMode = value;
		}
	}

	public static bool AllowMapViewController
	{
		set
		{
			if (Instance != null)
			{
				Instance.mAllowMapViewController = value;
			}
		}
	}

	internal IHudModel Model => mHudModel;

	internal static HudController Instance => sController;

	internal event InfoStateChangeHandler InfoStateChange;

	internal static event InfoStateFlashHandler InfoStateFlash;

	public static bool Load()
	{
		IHudModel hudModel = Responder.Instance.HudModel;
		if (hudModel != null)
		{
			sController = new HudController(hudModel);
			sController.Init();
			return true;
		}
		return false;
	}

	public static void Unload()
	{
		if (sController != null)
		{
			sController.Dispose();
		}
	}

	public static void SetInfoState(InfoState state)
	{
		if (sController != null)
		{
			sController.InternalSetInfoState(state);
		}
	}

	public static float GetInfoStateY()
	{
		if (sController != null)
		{
			Panel currentInfoStatePanel = Instance.GetCurrentInfoStatePanel();
			if (currentInfoStatePanel != null)
			{
				return currentInfoStatePanel.WindowToScreen(new Vector2(0f, 0f)).y;
			}
		}
		return -1f;
	}

	public static void FlashInfoState(InfoState state, FlashLevel level)
	{
		if (InfoStateFlash != null)
		{
			Color color = Color.Preset.OpaqueLtPurple;
			switch (level)
			{
			case FlashLevel.Negative:
				color = new Color(kNegativeFlashColor);
				break;
			case FlashLevel.Neutral:
				color = new Color(kNeutralFlashColor);
				break;
			case FlashLevel.Positive:
				color = new Color(kPositiveFlashColor);
				break;
			}
			InfoStateFlash(state, color);
		}
	}

	public bool IsInfoStateActive(InfoState state)
	{
		return mInfoState == state;
	}

	public void UpdatePanelTooltip(InfoState state, string tooltipText)
	{
		if (Navigation.Instance != null)
		{
			Navigation.Instance.UpdateInfoTooltip(state, tooltipText);
		}
	}

	public void UpdatePanelIcon(InfoState state, ResourceKey resourceKey, ThumbnailSize thumbSize)
	{
		if (Navigation.Instance != null)
		{
			Navigation.Instance.UpdateInfoIcon(state, resourceKey, thumbSize);
		}
	}

	public static void ForceShowFullHud()
	{
		MapViewController.Unload();
		Navigation.Instance.Visible = true;
		SimDisplay.Instance.Visible = true;
		Puck.Instance.Visible = true;
		SetInfoState(InfoState.None);
		Puck.MapViewMode = true;
		UIManager.GetSceneWindow().MapViewModeEnabled = true;
	}

	internal HudController(IHudModel model)
	{
		mHudModel = model;
		mHudModel.Initialize();
	}

	private void Init()
	{
		WindowBase uITopWindow = UIManager.GetUITopWindow();
		if (uITopWindow != null)
		{
			mCategoryWindow = uITopWindow.GetChildByID(57857293u, recursive: true);
			if (mCategoryWindow != null)
			{
				mCategoryWindow.Visible = false;
			}
		}
		Puck.BuildModeEnabled = mHudModel.CanEnableBuildBuy;
		Puck.BuyModeEnabled = mHudModel.CanEnableBuildBuy;
		Puck.Load();
		Navigation.Load();
		Skewer.Load();
		InteractionQueue.Load();
		SimDisplay.Load();
		SimologyPanel.Load();
		SkillsPanel.Load();
		RewardTraitsPanel.Load();
		CareerPanel.Load();
		InventoryPanel.Load();
		OpportunitiesPanel.Load();
		MotivesPanel.Load();
		RelationshipsPanel.Load();
		BorderTreatmentsController.Load();
		MapviewHoverButton.Load();
		HudCompetitionPanel.Load();
		HUDBotCompetitionPanel.Load();
		SimDisplay.Instance.MoveToFront();
		Puck.Instance.MoveToFront();
		IconZoop.Load();
		mHudModel.InitializeSimInfo();
		CameraController.OnCameraControllerSwitchCallback += OnCameraControllerSwitch;
		CameraController.OnCameraMapViewEnabledCallback += OnCameraMapViewEnabled;
		mHudModel.HouseholdChanged += OnHouseholdChanged;
		mAllowMapViewController = true;
	}

	private void Dispose(bool fromDtor)
	{
		CameraController.OnCameraControllerSwitchCallback -= OnCameraControllerSwitch;
		CameraController.OnCameraMapViewEnabledCallback -= OnCameraMapViewEnabled;
		mHudModel.HouseholdChanged -= OnHouseholdChanged;
		OpportunityTask.Unload();
		Puck.Unload();
		Navigation.Unload();
		Skewer.Unload();
		InteractionQueue.Unload();
		SimDisplay.Unload();
		SimologyPanel.Unload();
		SkillsPanel.Unload();
		RewardTraitsPanel.Unload();
		CareerPanel.Unload();
		InventoryPanel.Unload();
		OpportunitiesPanel.Unload();
		MotivesPanel.Unload();
		RelationshipsPanel.Unload();
		BorderTreatmentsController.Unload();
		MapviewHoverButton.Unload();
		IconZoop.Unload();
		MapViewController.Unload();
		HudCompetitionPanel.Unload();
		HUDBotCompetitionPanel.Unload();
		if (VideoRecorder.Status == Status.Running)
		{
			UIUtils.StopVideoRecorder();
		}
		if (mHudModel != null)
		{
			mHudModel.Shutdown();
		}
		if (!fromDtor)
		{
			GC.SuppressFinalize(this);
		}
	}

	public void Dispose()
	{
		Dispose(fromDtor: false);
	}

	private void OnHouseholdChanged(HouseholdEvent ev, ObjectGuid objectGuid)
	{
		if (mHudModel.GetCurrentSimInfo() == null)
		{
			SetInfoState(InfoState.None);
		}
	}

	private void OnCameraControllerSwitch(CameraControllerType type)
	{
		bool visible = true;
		if (type == CameraControllerType.Video)
		{
			visible = false;
		}
		if (MapViewController.Instance != null)
		{
			MapViewController.Instance.Visible = visible;
		}
		if (Skewer.Instance != null)
		{
			Skewer.Instance.Visible = visible;
		}
		if (mInfoState != InfoState.None)
		{
			Panel infoStatePanel = GetInfoStatePanel(mInfoState);
			if (infoStatePanel != null)
			{
				infoStatePanel.Visible = visible;
			}
		}
		if (Puck.Instance != null)
		{
			Puck.Instance.Visible = visible;
		}
		if (Navigation.Instance != null)
		{
			Navigation.Instance.Visible = visible;
		}
		if (SimDisplay.Instance != null)
		{
			SimDisplay.Instance.Visible = visible;
		}
	}

	private void OnCameraMapViewEnabled(bool enabled)
	{
		enabled = enabled && mAllowMapViewController;
		if (enabled && Responder.Instance.InLiveMode)
		{
			MapViewController.Load();
			if (InventoryPanel.Instance != null)
			{
				InventoryPanel.Instance.SetMapMode(enabled: true);
			}
		}
		else
		{
			MapViewController.Unload();
			if (InventoryPanel.Instance != null)
			{
				InventoryPanel.Instance.SetMapMode(enabled: false);
			}
		}
		Puck.MapViewMode = enabled;
		UIManager.GetSceneWindow().MapViewModeEnabled = enabled;
		MapTagController.Instance.RefreshAllMaptags();
	}

	internal void InternalSetInfoState(InfoState state)
	{
		if (Navigation.Instance == null || !Navigation.Instance.Visible || mHudModel.GetCurrentSimInfo() == null || mInfoState == state)
		{
			return;
		}
		if (mInfoState != InfoState.None)
		{
			Panel infoStatePanel = GetInfoStatePanel(mInfoState);
			if (infoStatePanel != null)
			{
				infoStatePanel.Visible = false;
			}
		}
		mInfoState = state;
		switch (mInfoState)
		{
		case InfoState.Skills:
			Responder.Instance.TutorialModel.TriggerTutorial(TutorialTriggers.SkillsOpened);
			break;
		case InfoState.RewardTraits:
			Responder.Instance.TutorialModel.TriggerTutorial(TutorialTriggers.RewardsOpened);
			break;
		case InfoState.Inventory:
			Responder.Instance.TutorialModel.TriggerTutorial(TutorialTriggers.InventoryOpened);
			break;
		case InfoState.Motives:
			Responder.Instance.TutorialModel.TriggerTutorial(TutorialTriggers.MotivesOpened);
			break;
		case InfoState.Simology:
			Responder.Instance.TutorialModel.TriggerTutorial(TutorialTriggers.TraitsOpened);
			break;
		}
		if (mInfoState != InfoState.None)
		{
			Panel infoStatePanel2 = GetInfoStatePanel(mInfoState);
			if (infoStatePanel2 != null)
			{
				infoStatePanel2.Visible = true;
			}
		}
		if (InfoStateChange != null)
		{
			InfoStateChange(mInfoState);
		}
		World.PostTelemetryEvent(World.TelemetryEventID.kHudSubPanel, (int)mInfoState, 0);
	}

	internal Panel GetInfoStatePanel(InfoState state)
	{
		return state switch
		{
			InfoState.Simology => (Panel)SimologyPanel.Instance, 
			InfoState.Career => CareerPanel.Instance, 
			InfoState.Skills => SkillsPanel.Instance, 
			InfoState.RewardTraits => RewardTraitsPanel.Instance, 
			InfoState.Relationships => RelationshipsPanel.Instance, 
			InfoState.Inventory => InventoryPanel.Instance, 
			InfoState.Opportunities => OpportunitiesPanel.Instance, 
			InfoState.Motives => MotivesPanel.Instance, 
			_ => null, 
		};
	}

	internal Panel GetCurrentInfoStatePanel()
	{
		return GetInfoStatePanel(mInfoState);
	}

	internal void ClosePanel(Panel panel)
	{
		if (GetCurrentInfoStatePanel() == panel)
		{
			uint commandID = panel.CommandID;
			InternalSetInfoState((InfoState)commandID);
		}
	}
}
