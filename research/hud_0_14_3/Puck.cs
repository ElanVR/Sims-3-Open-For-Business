using System;
using Sims3.SimIFace;

namespace Sims3.UI.Hud;

internal class Puck : Window
{
	private enum ControlIDs : uint
	{
		Base = 2414866432u
	}

	private static Layout sLayout = null;

	private static Puck sInstance = null;

	[TunableComment("Zoom Tick amount.")]
	[Tunable]
	internal static int kZoomIncrement = 10;

	[TunableComment("Pitch Tick amount.")]
	[Tunable]
	internal static int kPitchIncrement = 10;

	[TunableComment("Yaw Tick amount.")]
	[Tunable]
	internal static int kYawIncrement = 45;

	[Tunable]
	[TunableComment("Time to determine a click (in seconds).")]
	internal static float kClickTime = 0.3f;

	[TunableComment("Camera Lerp time on click (in seconds)")]
	[Tunable]
	internal static float kLerpTime = 0.5f;

	private PuckController mPuckController;

	private static bool sBuildModeEnabled = true;

	private static bool sBuyModeEnabled = true;

	private IHudModel mHudModel;

	internal static bool BuildModeEnabled
	{
		set
		{
			if (sInstance != null && sInstance.mPuckController != null)
			{
				sInstance.mPuckController.BuildModeEnabled = value;
			}
			sBuildModeEnabled = value;
		}
	}

	internal static bool BuyModeEnabled
	{
		set
		{
			if (sInstance != null && sInstance.mPuckController != null)
			{
				sInstance.mPuckController.BuyModeEnabled = value;
			}
			sBuyModeEnabled = value;
		}
	}

	internal static bool MapViewMode
	{
		set
		{
			if (sInstance != null && sInstance.mPuckController != null)
			{
				sInstance.mPuckController.MapViewMode = value;
			}
		}
	}

	internal static Puck Instance => sInstance;

	internal static void Load()
	{
		ResourceKey resKey = ResourceKey.CreateUILayoutKey("HUDPuck", 0u);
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

	public Puck(uint winHandle)
		: base(winHandle)
	{
		mHudModel = HudController.Instance.Model;
		mPuckController = new PuckController();
	}

	public override void Init()
	{
		sInstance = this;
		base.Init();
		mPuckController.Init(this, 2414866432u, sBuildModeEnabled, sBuyModeEnabled, bInGameStoreIconEnabled: false, bHookUpTriggers: true, kZoomIncrement, kPitchIncrement, kYawIncrement, kClickTime, kLerpTime);
		PuckController.OnModeChangeCallback = (PuckController.ModeChangeHandler)Delegate.Combine(PuckController.OnModeChangeCallback, new PuckController.ModeChangeHandler(OnModeChangeHandler));
	}

	public override void Dispose()
	{
		mPuckController.Dispose();
		mPuckController = null;
		mHudModel = null;
		PuckController.OnModeChangeCallback = (PuckController.ModeChangeHandler)Delegate.Remove(PuckController.OnModeChangeCallback, new PuckController.ModeChangeHandler(OnModeChangeHandler));
		base.Dispose();
	}

	private void OnModeChangeHandler(PuckController.Mode newMode)
	{
		if (BlueprintController.Active)
		{
			return;
		}
		switch (newMode)
		{
		case PuckController.Mode.Build:
			if (sBuildModeEnabled)
			{
				mHudModel.TransitionToBuildMode();
			}
			break;
		case PuckController.Mode.Buy:
			if (sBuyModeEnabled)
			{
				mHudModel.TransitionToBuyMode();
			}
			break;
		case PuckController.Mode.CAS:
			mHudModel.TransitionToCASMode();
			break;
		}
	}
}
