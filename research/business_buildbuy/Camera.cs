using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.Island;
using Sims3.Gameplay.Passport;
using Sims3.Gameplay.Telemetry;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.Hud;

namespace Sims3.Gameplay.Core;

public class Camera : Task
{
	public class LerpParams
	{
		[TunableComment("Time in seconds the camera movement should take.")]
		public float Time;

		[TunableComment("Distance in meters from the target point the camera should float.")]
		public float Zoom;

		[TunableComment("Angle from the horizon the camera should point down from.  Negative values are the camera above the horizon, looking down.")]
		public float Pitch;

		[TunableComment("Angle about the target the camera should point from. Positive values are clockwise around the target (to the right-hand side) from the target's point of view.  Valid range: [-90, 90]")]
		public float Yaw;

		[TunableComment("Determines whether the camera should swing down to look at the ground if currently in look at sky mode.  Valid range: [0, 360)")]
		public bool Swing;

		public LerpParams(float time, float zoom, float pitch, float yaw, bool swing)
		{
			Time = time;
			Zoom = zoom;
			Pitch = pitch;
			Yaw = yaw;
			Swing = swing;
		}

		public LerpParams(float time, float zoom, float pitch)
			: this(time, zoom, pitch, swing: true)
		{
		}

		public LerpParams(float time, float zoom, float pitch, bool swing)
			: this(time, zoom, pitch, -100f, swing)
		{
		}

		public LerpParams(float time)
			: this(time, -100f, -100f, -100f, swing: true)
		{
		}
	}

	private enum NineQuadrants : uint
	{
		Zero = 0u,
		Top = 1u,
		Middle = 2u,
		Bottom = 4u,
		Left = 8u,
		Center = 16u,
		Right = 32u,
		TopLeft = 9u,
		TopCenter = 17u,
		TopRight = 33u,
		MiddleLeft = 10u,
		MiddleCenter = 18u,
		MiddleRight = 34u,
		BottomLeft = 12u,
		BottomCenter = 20u,
		BottomRight = 36u
	}

	private class SimLotInfo
	{
		public Lot mLot;

		public bool mIsInside;

		public bool mNotLevelZero;
	}

	[Persistable(false)]
	public class CameraFollow
	{
		private delegate void OnLevelChanged(Sim actor);

		private delegate void OnRouteEnded(Sim actor);

		private Sim mActorBeingFollowed;

		private OnLevelChanged mOnLevelChangedDelegate;

		private OnRouteEnded mOnRouteEndedDelegate;

		private event OnLevelChanged OnLevelChangedEvent
		{
			add
			{
				mOnLevelChangedDelegate = (OnLevelChanged)Delegate.Combine(mOnLevelChangedDelegate, value);
			}
			remove
			{
				mOnLevelChangedDelegate = (OnLevelChanged)Delegate.Remove(mOnLevelChangedDelegate, value);
			}
		}

		private event OnRouteEnded OnRouteEndedEvent
		{
			add
			{
				mOnRouteEndedDelegate = (OnRouteEnded)Delegate.Combine(mOnRouteEndedDelegate, value);
			}
			remove
			{
				mOnRouteEndedDelegate = (OnRouteEnded)Delegate.Remove(mOnRouteEndedDelegate, value);
			}
		}

		public bool IsSimBeingFollowed(Sim actor)
		{
			if (mActorBeingFollowed != null)
			{
				return mActorBeingFollowed == actor;
			}
			return false;
		}

		public void OnSimChangedLevel(Sim actor)
		{
			if (actor == mActorBeingFollowed)
			{
				LotManager.SetBestDisplayLevelForSim(actor);
			}
		}

		private void OnSimsRouteEnd(Sim actor)
		{
			if (sbSmartFollowEnabled && actor == mActorBeingFollowed)
			{
				sbSmartFollowEnabled = false;
				CameraController.DisableObjectFollow();
			}
		}

		public void SetCameraFollowCallbacks(Sim actor)
		{
			if (mActorBeingFollowed != null)
			{
				ResetCameraFollowCallbacks(mActorBeingFollowed);
			}
			if (mActorBeingFollowed == null)
			{
				mActorBeingFollowed = actor;
				OnLevelChangedEvent += OnSimChangedLevel;
				if (sbSmartFollowEnabled)
				{
					OnRouteEndedEvent += OnSimsRouteEnd;
				}
			}
		}

		public void ResetCameraFollowCallbacks(Sim actor)
		{
			if (mActorBeingFollowed == actor)
			{
				mActorBeingFollowed = null;
				OnLevelChangedEvent -= OnSimChangedLevel;
				OnRouteEndedEvent -= OnSimsRouteEnd;
				sbSmartFollowEnabled = false;
			}
		}

		public void RequestLevelChangeDelegate(Sim actor)
		{
			if (actor == mActorBeingFollowed && mOnLevelChangedDelegate != null)
			{
				mOnLevelChangedDelegate(actor);
			}
		}

		public void RequestRouteEndedDelegate(Sim actor)
		{
			if (actor == mActorBeingFollowed && mOnRouteEndedDelegate != null)
			{
				mOnRouteEndedDelegate(actor);
			}
		}
	}

	[Persistable]
	private class PersistedData
	{
		public Vector3 mPosition;

		public Vector3 mTarget;
	}

	private class GetHitFromMapViewData : IGetHitFromMapViewData
	{
		public GameObjectHit Hit;

		public bool IsValid;

		public void OnHitFromMapView(GameObjectHit hit)
		{
			Hit = hit;
			IsValid = true;
		}
	}

	public class CameraNotification
	{
		private const string sLocalizationKey = "Gameplay/Core/Camera/CameraNotification";

		private Lot mLotToFocus;

		private Sim mSimToFocus;

		private LerpParams mLerpParams;

		private StyledNotification mNotification;

		private Vector3 mPositionToFocus = Vector3.Invalid;

		private StyledNotification.Format mNotificationFormat;

		private int mLevelToDisplay = int.MaxValue;

		private static int mCameraNotificationLevel = int.MaxValue;

		public static int CameraNotificationLevel => mCameraNotificationLevel;

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/Core/Camera/CameraNotification:" + name, parameters);
		}

		public static void ResetCameraNotificationLevel()
		{
			mCameraNotificationLevel = int.MaxValue;
		}

		private CameraNotification(StyledNotification.Format notificationFormat, LerpParams lerpParams, Lot lot, int level)
		{
			mNotificationFormat = notificationFormat;
			mLerpParams = lerpParams;
			mLotToFocus = lot;
			mLevelToDisplay = level;
		}

		private CameraNotification(StyledNotification.Format notificationFormat, Sim actor)
		{
			mNotificationFormat = notificationFormat;
			mSimToFocus = actor;
		}

		private CameraNotification(StyledNotification.Format notificationFormat, LerpParams lerpParams, Vector3 position, int level)
		{
			mNotificationFormat = notificationFormat;
			mLerpParams = lerpParams;
			mPositionToFocus = position;
			mLevelToDisplay = level;
		}

		public void FocusOnLot()
		{
			if (mLotToFocus != null)
			{
				CameraController.FocusOnLot(mLotToFocus.LotId, mLerpParams.Zoom, mLerpParams.Pitch, mLerpParams.Time);
				if (mLevelToDisplay != int.MaxValue)
				{
					mCameraNotificationLevel = mLevelToDisplay;
				}
				else
				{
					Door door = mLotToFocus.FindFrontDoor();
					mCameraNotificationLevel = ((door != null && door.Level != int.MaxValue) ? door.Level : mLotToFocus.InitialLotDisplayLevel);
				}
				CloseNotification();
			}
		}

		public void FocusOnSim()
		{
			if (mSimToFocus != null && mSimToFocus.LotCurrent != null && mSimToFocus.Position != Vector3.Invalid)
			{
				Camera.FocusOnSim(mSimToFocus);
				mCameraNotificationLevel = mSimToFocus.Level;
				CloseNotification();
			}
		}

		public void FocusOnPosition()
		{
			if (mPositionToFocus != Vector3.Invalid)
			{
				FocusOnGivenPosition(mPositionToFocus, mLerpParams, allowZoomIn: true);
				mCameraNotificationLevel = mLevelToDisplay;
				CloseNotification();
			}
		}

		private void CloseNotification()
		{
			if (mNotification != null)
			{
				mNotification.CloseNow();
				mNotification = null;
			}
		}

		private static StyledNotification.Format GenerateStyledNotificationFormat(ObjectGuid objectGuid, string messageText, string buttonText)
		{
			return (!(objectGuid == ObjectGuid.InvalidObjectGuid)) ? new StyledNotification.Format(messageText, ObjectGuid.InvalidObjectGuid, objectGuid, buttonText, StyledNotification.NotificationStyle.kSystemMessage) : new StyledNotification.Format(messageText, buttonText, StyledNotification.NotificationStyle.kSystemMessage);
		}

		public static void ShowNotificationAndFocusOnLot(ObjectGuid objectGuid, string messageText, Lot lot, LerpParams lerpParams)
		{
			ShowNotificationAndFocusOnLot(objectGuid, messageText, lot, lerpParams, int.MaxValue);
		}

		public static void ShowNotificationAndFocusOnLot(ObjectGuid objectGuid, string messageText, Lot lot, LerpParams lerpParams, int levelToDisplay)
		{
			StyledNotification.Format notificationFormat = GenerateStyledNotificationFormat(objectGuid, messageText, LocalizeString("FocusOnLot"));
			CameraNotification cameraNotification = new CameraNotification(notificationFormat, lerpParams, lot, levelToDisplay);
			cameraNotification.mNotificationFormat.mButtonPressed = cameraNotification.FocusOnLot;
			cameraNotification.mNotification = StyledNotification.Show(cameraNotification.mNotificationFormat);
		}

		public static void ShowNotificationAndFocusOnSim(ObjectGuid objectGuid, string messageText, Sim actor)
		{
			StyledNotification.Format notificationFormat = GenerateStyledNotificationFormat(objectGuid, messageText, LocalizeString("FocusOnSim"));
			CameraNotification cameraNotification = new CameraNotification(notificationFormat, actor);
			cameraNotification.mNotificationFormat.mButtonPressed = cameraNotification.FocusOnSim;
			cameraNotification.mNotification = StyledNotification.Show(cameraNotification.mNotificationFormat);
		}

		public static void ShowNotificationAndFocusToPoint(ObjectGuid objectGuid, string messageText, Vector3 position, LerpParams lerpParams)
		{
			ShowNotificationAndFocusToPoint(objectGuid, messageText, position, lerpParams, int.MaxValue);
		}

		public static void ShowNotificationAndFocusToPoint(ObjectGuid objectGuid, string messageText, Vector3 position, LerpParams lerpParams, int levelToDisplay)
		{
			StyledNotification.Format notificationFormat = GenerateStyledNotificationFormat(objectGuid, messageText, LocalizeString("FocusOnPosition"));
			CameraNotification cameraNotification = new CameraNotification(notificationFormat, lerpParams, position, levelToDisplay);
			cameraNotification.mNotificationFormat.mButtonPressed = cameraNotification.FocusOnPosition;
			cameraNotification.mNotification = StyledNotification.Show(cameraNotification.mNotificationFormat);
		}
	}

	[Tunable]
	private static float kSimViewZoom = 6f;

	[Tunable]
	private static float kSimViewPitch = -10f;

	[Tunable]
	[TunableComment("This is for the active viewable lot's view. This need not be the active household's lot.")]
	private static float kLotViewZoom = 20f;

	[Tunable]
	[TunableComment("This is for the active viewable lot's view. This need not be the active household's lot.")]
	private static float kLotViewPitch = -30f;

	[Tunable]
	[TunableComment("This is for the active household's view.")]
	private static float kHouseViewZoom = 20f;

	[TunableComment("This is for the active household's view.")]
	[Tunable]
	private static float kHouseViewPitch = -30f;

	[TunableComment("Determines whether the Sim view button in the HUD should follow the currently selected sim (irrespective of where the sim is in a rabbithole or regular lot.")]
	[Tunable]
	private static bool kSimViewButtonFollowsSim = true;

	[TunableComment("Determines whether the lot view mode should follow the currently selected sim")]
	[Tunable]
	private static bool kLotViewButtonFollowsSim = false;

	[Tunable]
	[TunableComment("Determines whether the house view button in the HUD should follow the currently selected sim")]
	private static bool kHouseViewButtonFollowsSim = false;

	[Tunable]
	[TunableComment("Zoom after the player exits from Map View.")]
	private static float kZoomAfterExitFromMapView = 30f;

	[TunableComment("Pitch after the player exits from Map View.")]
	[Tunable]
	private static float kPitchAfterExitFromMapView = -30f;

	[Tunable]
	[TunableComment("Default duration supplied to our lerps. Positive float. Initial GPE default: 1f.")]
	public static float kDefaultLerpDuration = 1f;

	[Tunable]
	[TunableComment("Lot boundary tolerance to use when focusing on a lot for build/buy.")]
	public static float kLotBoundaryTolerance = 5f;

	[Tunable]
	[TunableComment("The scrolling speed for the keyboard")]
	private static float kMainKeyboardMoveDefaultSpeed = 5f;

	[Tunable]
	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	private static float kMainKeyboardMoveBoostSpeed = 10f;

	[Tunable]
	[TunableComment("The scrolling speed for the mouse")]
	private static float kMainMouseMoveDefaultSpeed = 0.025f;

	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	[Tunable]
	private static float kMainMouseMoveBoostSpeed = 0.05f;

	[TunableComment("The scrolling speed for the controller")]
	[Tunable]
	private static float kMainControllerMoveDefaultSpeed = 2.5f;

	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	[Tunable]
	private static float kMainControllerMoveBoostSpeed = 5f;

	[Tunable]
	[TunableComment("The scrolling speed for the UI")]
	private static float kMainUIMoveDefaultSpeed = 2.5f;

	[Tunable]
	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	private static float kMainUIMoveBoostSpeed = 5f;

	[TunableComment("The zoom in speed for the keyboard")]
	[Tunable]
	private static float kMainKeyboardZoomInDefaultSpeed = 3f;

	[Tunable]
	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	private static float kMainKeyboardZoomInBoostSpeed = 8f;

	[TunableComment("The zoom in speed for the mouse")]
	[Tunable]
	private static float kMainMouseZoomInDefaultSpeed = 1.5f;

	[Tunable]
	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	private static float kMainMouseZoomInBoostSpeed = 4f;

	[TunableComment("The zoom in speed for the controller")]
	[Tunable]
	private static float kMainControllerZoomInDefaultSpeed = 1.5f;

	[Tunable]
	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	private static float kMainControllerZoomInBoostSpeed = 4f;

	[TunableComment("The zoom in speed for the UI")]
	[Tunable]
	private static float kMainUIZoomInDefaultSpeed = 1.5f;

	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	[Tunable]
	private static float kMainUIZoomInBoostSpeed = 4f;

	[Tunable]
	[TunableComment("The zoom out speed for the keyboard")]
	private static float kMainKeyboardZoomOutDefaultSpeed = 3f;

	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	[Tunable]
	private static float kMainKeyboardZoomOutBoostSpeed = 8f;

	[Tunable]
	[TunableComment("The zoom out speed for the mouse")]
	private static float kMainMouseZoomOutDefaultSpeed = 1.5f;

	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	[Tunable]
	private static float kMainMouseZoomOutBoostSpeed = 4f;

	[Tunable]
	[TunableComment("The zoom out speed for the controller")]
	private static float kMainControllerZoomOutDefaultSpeed = 1.5f;

	[Tunable]
	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	private static float kMainControllerZoomOutBoostSpeed = 4f;

	[Tunable]
	[TunableComment("The zoom out speed for the UI")]
	private static float kMainUIZoomOutDefaultSpeed = 1.5f;

	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	[Tunable]
	private static float kMainUIZoomOutBoostSpeed = 4f;

	[Tunable]
	[TunableComment("How fast the camera rotates up and down using keyboard")]
	private static float kMainKeyboardPitchDefaultSpeed = 6f;

	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	[Tunable]
	private static float kMainKeyboardPitchBoostSpeed = 20f;

	[Tunable]
	[TunableComment("How fast the camera rotates up and down using mouse")]
	private static float kMainMousePitchDefaultSpeed = 0.03f;

	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	[Tunable]
	private static float kMainMousePitchBoostSpeed = 0.1f;

	[TunableComment("How fast the camera rotates up and down using controller")]
	[Tunable]
	private static float kMainControllerPitchDefaultSpeed = 3f;

	[Tunable]
	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	private static float kMainControllerPitchBoostSpeed = 10f;

	[TunableComment("How fast the camera rotates up and down using UI")]
	[Tunable]
	private static float kMainUIPitchDefaultSpeed = 3f;

	[Tunable]
	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	private static float kMainUIPitchBoostSpeed = 10f;

	[TunableComment("How fast the camera rotates side to side using keyboard")]
	[Tunable]
	private static float kMainKeyboardYawDefaultSpeed = 10f;

	[Tunable]
	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	private static float kMainKeyboardYawBoostSpeed = 40f;

	[TunableComment("How fast the camera rotates side to side using mouse")]
	[Tunable]
	private static float kMainMouseYawDefaultSpeed = 0.05f;

	[Tunable]
	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	private static float kMainMouseYawBoostSpeed = 0.2f;

	[Tunable]
	[TunableComment("How fast the camera rotates side to side using controller")]
	private static float kMainControllerYawDefaultSpeed = 5f;

	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	[Tunable]
	private static float kMainControllerYawBoostSpeed = 20f;

	[TunableComment("How fast the camera rotates side to side using UI")]
	[Tunable]
	private static float kMainUIYawDefaultSpeed = 5f;

	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	[Tunable]
	private static float kMainUIYawBoostSpeed = 20f;

	[TunableComment("This value controls the exponential decay applied to movement velocity after user input stops.  It should be between 0 and 1.  For example a value of 0.2 means that after one second, the speed will be at 20% of its starting value.")]
	[Tunable]
	private static float kMainDecayTrans = 0.02f;

	[Tunable]
	[TunableComment("This value controls the exponential decay applied to rotation velocity after user input stops.  It should be between 0 and 1.  For example a value of 0.2 means that after one second, the speed will be at 20% of its starting value.")]
	private static float kMainDecayRot = 0.01f;

	[TunableComment("This value controls the exponential decay applied to zoom velocity after user input stops.  It should be between 0 and 1.  For example a value of 0.2 means that after one second, the speed will be at 20% of its starting value.")]
	[Tunable]
	private static float kMainDecayZoom = 0.01f;

	[TunableComment("The movement velocity is multiplied by this amount when at the farthest zoom level")]
	[Tunable]
	private static float kMainVelTransScale = 50f;

	[Tunable]
	[TunableComment("The zoom velocity is multiplied by this amount when at the farthest zoom level")]
	private static float kMainVelZoomScale = 100f;

	[Tunable]
	private static float kMainTargetHeight = 1.75f;

	[Tunable]
	private static float kMainMinPosHeight = 0.5f;

	[Tunable]
	private static bool kMainAllowLookAtSky = true;

	[Tunable]
	[TunableComment("This value controls the length of the lerp from the sky target back to the ground target when the user zooms while looking at the sky")]
	private static float kMainLerpFromSkyDuration = 0.8f;

	[Tunable]
	private static float kMainFOVDegrees = 45f;

	[Tunable]
	[TunableComment("SunsetValley: This defines the minimum zoom distance")]
	private static float kMainZoom1 = 2.5f;

	[Tunable]
	private static float kMainZoom2 = 7f;

	[Tunable]
	[TunableComment("This defines be the maximum zoom distance before going to map view")]
	private static float kMainZoom3 = 30f;

	[TunableComment("This defines be the map view zoom distance")]
	[Tunable]
	private static float kMainZoom4 = 350f;

	[Tunable]
	[TunableComment("China: This defines the minimum zoom distance")]
	private static float kMainZoom1China = 2.5f;

	[Tunable]
	private static float kMainZoom2China = 7f;

	[Tunable]
	[TunableComment("China: This defines be the maximum zoom distance before going to map view")]
	private static float kMainZoom3China = 30f;

	[Tunable]
	[TunableComment("China: This defines be the map view zoom distance")]
	private static float kMainZoom4China = 350f;

	[TunableComment("Egypt: This defines the minimum zoom distance")]
	[Tunable]
	private static float kMainZoom1Egypt = 2.5f;

	[Tunable]
	private static float kMainZoom2Egypt = 7f;

	[TunableComment("Egypt: This defines be the maximum zoom distance before going to map view")]
	[Tunable]
	private static float kMainZoom3Egypt = 30f;

	[Tunable]
	[TunableComment("Egypt: This defines be the map view zoom distance")]
	private static float kMainZoom4Egypt = 350f;

	[Tunable]
	[TunableComment("France: This defines the minimum zoom distance")]
	private static float kMainZoom1France = 2.5f;

	[Tunable]
	private static float kMainZoom2France = 7f;

	[Tunable]
	[TunableComment("France: This defines be the maximum zoom distance before going to map view")]
	private static float kMainZoom3France = 30f;

	[Tunable]
	[TunableComment("France: This defines be the map view zoom distance")]
	private static float kMainZoom4France = 350f;

	[Tunable]
	[TunableComment("Island: This defines the minimum zoom distance")]
	private static float kMainZoom1Island = 2.5f;

	[Tunable]
	private static float kMainZoom2Island = 7f;

	[TunableComment("Island: This defines be the maximum zoom distance before going to map view")]
	[Tunable]
	private static float kMainZoom3Island = 100f;

	[Tunable]
	[TunableComment("Island: This defines be the map view zoom distance")]
	private static float kMainZoom4Island = 700f;

	[TunableComment("This is the maximum allowable pitch (how far up the camera is looking) before switching to look at sky mode at the minimum zoom distance")]
	[Tunable]
	private static float kMainPitch1 = 0f;

	[Tunable]
	private static float kMainPitch2 = -10f;

	[Tunable]
	[TunableComment("This is the maximum allowable pitch (how far up the camera is looking) before switching to look at sky mode at the maximum regular zoom distance")]
	private static float kMainPitch3 = -30f;

	[TunableComment("This is the maximum allowable pitch (how far up the camera is looking) before switching to look at sky mode at the map view zoom distance")]
	[Tunable]
	private static float kMainPitch4 = -50f;

	[TunableComment("This defines how far up the camera can look at the minimum zoom distance")]
	[Tunable]
	private static float kMainMaxAngleUp1 = 85f;

	[Tunable]
	private static float kMainMaxAngleUp2 = 55f;

	[Tunable]
	[TunableComment("This defines how far up the camera can look at the maximum regular zoom distance")]
	private static float kMainMaxAngleUp3 = 15f;

	[Tunable]
	[TunableComment("This defines how far up the camera can look at the map view zoom distance")]
	private static float kMainMaxAngleUp4 = 10f;

	[TunableComment("This defines how far down the camera can look at the minimum zoom distance")]
	[Tunable]
	private static float kMainMaxAngleDown1 = -85f;

	[Tunable]
	private static float kMainMaxAngleDown2 = -85f;

	[Tunable]
	[TunableComment("This defines how far down the camera can look at the maximum regular zoom distance")]
	private static float kMainMaxAngleDown3 = -85f;

	[Tunable]
	[TunableComment("This defines how far down the camera can look at the map view zoom distance")]
	private static float kMainMaxAngleDown4 = -85f;

	[Tunable]
	[TunableComment("The tether distance for sims at the min zoom level")]
	private static float kMainMinTetherDistanceSim = 5f;

	[TunableComment("The tether distance for sims at the max zoom level")]
	[Tunable]
	private static float kMainMaxTetherDistanceSim = 50f;

	[Tunable]
	[TunableComment("The tether distance for lots at the min zoom level")]
	private static float kMainMinTetherDistanceLot = 5f;

	[TunableComment("The tether distance for lots at the max zoom level")]
	[Tunable]
	private static float kMainMaxTetherDistanceLot = 50f;

	[TunableComment("How far from the tether distance does the camera start slowing down (when tethered to sim)")]
	[Tunable]
	private static float kMainTetherSlowDownDistanceSim = 2f;

	[TunableComment("How far from the tether distance does the camera start slowing down (when tethered to lot)")]
	[Tunable]
	private static float kMainTetherSlowDownDistanceLot = 2f;

	[TunableComment("Spring constant for the spring used to smooth out camera's vertical motion")]
	[Tunable]
	private static float kMainHeightSpringConstant = 30f;

	[TunableComment("Damping constant for the spring used to smooth out camera's vertical motion")]
	[Tunable]
	private static float kMainHeightDampingConstant = 10f;

	[Tunable]
	[TunableComment("Spring constant for the spring used to smooth out camera's vertical motion when in follow mode")]
	private static float kMainHeightSpringConstantFollow = 40f;

	[Tunable]
	[TunableComment("Damping constant for the spring used to smooth out camera's vertical motion when in follow mode")]
	private static float kMainHeightDampingConstantFollow = 10f;

	[TunableComment("How far from the min zoom limit does the zoom speed start slowing to a stop")]
	[Tunable]
	private static float kMainMinZoomStopDistance = 1.5f;

	[TunableComment("How far from the max zoom limit does the zoom speed start slowing to a stop")]
	[Tunable]
	private static float kMainMaxZoomStopDistance = 150f;

	[TunableComment("Controls the amount of time the camera takes to stop at the edge of the routable region")]
	[Tunable]
	private static float kMainRoutableEdgeStopTime = 0.25f;

	[TunableComment("Threshold for distance between the camera position and the terrain height at camera target. Once this is crossed, the visibility updates stop. Positive float.")]
	[Tunable]
	private static float kMainHeightAtWhichVisibilityUpdatesStop = 200f;

	[Tunable]
	[TunableComment("Duration for camera lerping to the Active household (whenever we change the active household). Small, positive float value.")]
	private static float kMainLerpDurationToActiveHousehold = 5f;

	[Tunable]
	[TunableComment("Duration for camera lerping to the new Active Lot (i.e. the new visible lot) when someone enters the build/buy mode. Small, positive float value.")]
	private static float kMainLerpDurationForBuildBuyLotVisibility = 2f;

	[Tunable]
	[TunableComment("Default zoom level when entering build/buy mode.")]
	private static float kMainDefaultBuildBuyZoom = 30f;

	[Tunable]
	[TunableComment("Default pitch when entering build/buy mode.")]
	private static float kMainDefaultBuildBuyPitchDegrees = -45f;

	[Tunable]
	[TunableComment("The minimum lerp distance needed to activate the long distance lerp.")]
	private static float kMainLongDistanceLerpMinDistance = 50f;

	[Tunable]
	[TunableComment("Duration (in seconds) of a long distance lerp covering minDistance.")]
	private static float kMainLongDistanceLerpTimeAtMinDistance = 1f;

	[Tunable]
	[TunableComment("Seconds by which the long distance lerp duration increases for each meter beyond minDistance.")]
	private static float kMainLongDistanceLerpTimeIncreasePerMeter = 0.001f;

	[Tunable]
	[TunableComment("Height reached by a long distance lerp covering minDistance.")]
	private static float kMainLongDistanceHeightAtMinDistance = 100f;

	[TunableComment("Meters by which the long distance lerp height increases for each meter beyond minDistance.")]
	[Tunable]
	private static float kMainLongDistanceLerpHeightIncreasePerMeter = 1f;

	[Tunable]
	[TunableComment("Maximum height that can be achieved during long distance lerp.")]
	private static float kMainLongDistanceLerpMaxHeight = 300f;

	[TunableComment("Vertical velocity (m/s) of long distance lerp during ascent.")]
	[Tunable]
	private static float kMainLongDistanceLerpVelocityUp = 200f;

	[TunableComment("Vertical velocity (m/s) of long distance lerp during descent.")]
	[Tunable]
	private static float kMainLongDistanceLerpVelocityDown = 100f;

	[TunableComment("Controls the ease-in/out of the height during the period of ascent.  > 1: ease-out (camera ascends rapidly then flattens out); = 1: linear; < 1: ease-in (camera ascends gradually, then picks up speed)")]
	[Tunable]
	private static float kMainLongDistanceLerpEaseInExponentUp = 1.5f;

	[Tunable]
	[TunableComment("Controls the ease-in/out of the height during the period of descent.  > 1: ease-out (camera descends rapidly then flattens out); = 1: linear; < 1: ease-in (camera descends gradually, then picks up speed)")]
	private static float kMainLongDistanceLerpEaseInExponentDown = 1f;

	[Tunable]
	[TunableComment("Ratio used for taking the weighted average between the camera target and position height, when the position is over world terrain.  If this average height is less than the terrain height\r\nunderneath the camera position, the position and target are shifted up by the difference.  Must be between 0 and 1.  If 0, this is the old behavior\r\nwhere the target's height is unaffected by the terrain under the position.  If 1, the target's height can never be less than the terrain height under\r\nthe position.")]
	private static float kMainTargetToPositionHeightRatioTerrain = 0.6f;

	[Tunable]
	[TunableComment("Ratio used for taking the weighted average between the camera target and position height, when the position is over a lot.  If this average height is less than the terrain height\r\nunderneath the camera position, the position and target are shifted up by the difference.  Must be between 0 and 1.  If 0, this is the old behavior\r\nwhere the target's height is unaffected by the terrain under the position.  If 1, the target's height can never be less than the terrain height under\r\nthe position.")]
	private static float kMainTargetToPositionHeightRatioLot = 1f;

	[Tunable]
	[TunableComment("Minimum velocity clamp for vertical ascent/descent (m/s).  Used to limit slow vertical creep of the camera when it nears its target.")]
	private static float kMainHeightSpringMinClamp = 0.3f;

	[Tunable]
	private static float kTargetMoveDefaultSpeed = 2f;

	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	[Tunable]
	private static float kTargetMoveBoostSpeed = 25f;

	[Tunable]
	private static float kTargetZoomDefaultSpeed = 30f;

	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	[Tunable]
	private static float kTargetZoomBoostSpeed = 60f;

	[Tunable]
	private static float kTargetTurnDefaultSpeed = 45f;

	[Tunable]
	[TunableComment("This value is added to default when shift is held down to get the speed when shift is held down")]
	private static float kTargetTurnBoostSpeed = 90f;

	[Tunable]
	private static float kTargetPitchInPlaceSpeed = 40f;

	[Tunable]
	private static bool kTargetDoZoomPitching = false;

	[Tunable]
	private static float kTargetMinZoom = 2f;

	[Tunable]
	private static float kTargetMaxZoom = 192f;

	[Tunable]
	private static float kTargetMinAltitude = -85f;

	[Tunable]
	private static float kTargetMaxAltitude = 85f;

	[Tunable]
	private static float kTargetTargetHeight = 1.75f;

	[Tunable]
	private static float kTargetMinPosHeight = 0.5f;

	[Tunable]
	private static float kTargetZoomRadiusAtZeroPitch = -1f;

	[Tunable]
	private static float kTargetPitchInPlaceAngle = 0f;

	[Tunable]
	private static float kFlyMoveDefaultSpeed = 30f;

	[Tunable]
	private static float kFlyMoveBoostSpeed = 60f;

	[Tunable]
	private static float kFlyZoomDefaultSpeed = 30f;

	[Tunable]
	private static float kFlyZoomBoostSpeed = 60f;

	[Tunable]
	private static float kFlyTurnDefaultSpeed = 45f;

	[Tunable]
	private static float kFlyTurnBoostSpeed = 90f;

	[Tunable]
	private static float kFlyMinZoom = 0f;

	[Tunable]
	private static float kFlyMaxZoom = 192f;

	[Tunable]
	private static bool kFlyConstantHeight = false;

	[Tunable]
	[TunableComment("Edit in game: This defines the minimum zoom distance")]
	private static float kEditInGameZoom1 = 2.5f;

	[Tunable]
	private static float kEditInGameZoom2 = 7f;

	[Tunable]
	[TunableComment("This defines be the maximum zoom distance before going to map view for edit in game")]
	private static float kEditInGameZoom3 = 900f;

	[Tunable]
	[TunableComment("This defines be the map view zoom distance for edit in game")]
	private static float kEditInGameZoom4 = 950f;

	[Tunable]
	[TunableComment("Time in simulation ticks after which we re-evaluate the active lot even if nothing changed")]
	private static long kActiveLotEvaluationPeriod = 60L;

	private static bool sbSmartFollowEnabled = false;

	private static Lot sActiveLotOverride = null;

	private static bool sbMapViewActive = false;

	private Vector3 mPreviousPosition = Vector3.Invalid;

	private Vector3 mPreviousTarget = Vector3.Invalid;

	private ObjectGuid mPreviousActiveActorId = ObjectGuid.InvalidObjectGuid;

	private long mLastEvaluationTime;

	private Vector3 mLastCutawayFocusPos = Vector3.Zero;

	private static Lot sCurrentFocusedGreetedLot = null;

	private static ObjectGuid mCameraUpdateGuid;

	private static EventListener mSimSelectedListener;

	public static CameraFollow sCameraFollow;

	public static Lot CurrentFocusedGreetedLot => sCurrentFocusedGreetedLot;

	public static float LerpDurationWhenBuildBuySwitchesVisibleLot => kMainLerpDurationForBuildBuyLotVisibility;

	public static float SimViewZoom => kSimViewZoom;

	public static float LotViewZoom => kLotViewZoom;

	public static float HouseViewZoom => kHouseViewZoom;

	public static event VoidEventHandler LotFocusChanged;

	public override void Simulate()
	{
		try
		{
			while (true)
			{
				if (TelemetryStats.Session != null)
				{
					TelemetryStats.Session.GatherCameraStats(CameraController.GetZoom());
				}
				if (LotManager.sIsBuildBuyModeOn || Sims3.SimIFace.Environment.HasEditInGameModeSwitch)
				{
					Simulator.Sleep(0u);
					continue;
				}
				if (sActiveLotOverride != null)
				{
					LotManager.ActiveLot = sActiveLotOverride;
					Simulator.Sleep(0u);
					continue;
				}
				Vector3 cameraTargetAsVec = CameraController.GetLODInterestPosition();
				Vector3 position = CameraController.GetPosition();
				Sim activeActor = Sim.ActiveActor;
				ObjectGuid objectGuid = activeActor?.ObjectId ?? ObjectGuid.InvalidObjectGuid;
				long currentTicks = SimClock.CurrentTicks;
				long num = currentTicks - mLastEvaluationTime;
				if (mPreviousPosition != position || mPreviousTarget != cameraTargetAsVec || mPreviousActiveActorId != objectGuid || num > kActiveLotEvaluationPeriod)
				{
					mPreviousPosition = position;
					mPreviousTarget = cameraTargetAsVec;
					mPreviousActiveActorId = objectGuid;
					mLastEvaluationTime = currentTicks;
					float terrainHeight = World.GetTerrainHeight(cameraTargetAsVec.x, cameraTargetAsVec.z);
					if (!sbMapViewActive && position.y - terrainHeight >= kMainHeightAtWhichVisibilityUpdatesStop)
					{
						LotManager.ActiveLot = null;
						LotManager.FocusLot = null;
					}
					else
					{
						Lot homeLot = activeActor?.LotHome;
						Lot closestLot = GetClosestVisibleLot(homeLot, ref cameraTargetAsVec);
						Lot focusLot = LotManager.GetLotAtPoint(cameraTargetAsVec);
						FilterActiveAndFocusLots(position, ref closestLot, ref focusLot);
						LotManager.ActiveLot = closestLot;
						if (focusLot != null && !focusLot.IsWorldLot)
						{
							LotManager.FocusLot = focusLot;
						}
					}
				}
				if (activeActor != null && (activeActor.Position - mLastCutawayFocusPos).LengthSqr() > 2f)
				{
					mLastCutawayFocusPos = activeActor.Position;
					World.SetWallCutawayFocusPos(mLastCutawayFocusPos);
				}
				Simulator.Sleep(0u);
			}
		}
		catch (ResetException)
		{
		}
	}

	private static void FilterActiveAndFocusLots(Vector3 cameraPosition, ref Lot closestLot, ref Lot focusLot)
	{
		if (closestLot == null || !closestLot.IsHouseboatLot())
		{
			return;
		}
		Houseboat houseboat = closestLot.GetHouseboat();
		if (houseboat != null)
		{
			Lot lotCurrent = houseboat.LotCurrent;
			if (lotCurrent.IsDivingLot && cameraPosition.y < World.GetSeaLevel())
			{
				closestLot = lotCurrent;
			}
		}
		if (focusLot != null)
		{
			focusLot = closestLot;
		}
	}

	private Lot GetClosestVisibleLot(Lot homeLot, ref Vector3 cameraTargetAsVec3)
	{
		Lot result = null;
		IActor selectedActor = PlumbBob.SelectedActor;
		Household household = selectedActor?.Household;
		Lot lot = LotManager.GetWorldLot();
		if (household != null)
		{
			List<Lot> list = new List<Lot>();
			list.AddRange(household.GreetedLots);
			if (household.RealEstateManager != null)
			{
				list.AddRange(household.RealEstateManager.GetPrivateLotMoveToLots());
			}
			if (selectedActor.CurrentInteraction is Windows.LookInWindow { IsPeeping: not false })
			{
				list.Add(selectedActor.LotCurrent);
			}
			if (homeLot != null && !list.Contains(homeLot))
			{
				list.Add(homeLot);
			}
			float hoursPassedOfDay = SimClock.HoursPassedOfDay;
			List<SimLotInfo> list2 = new List<SimLotInfo>();
			foreach (Sim allActor in household.AllActors)
			{
				SimLotInfo simLotInfo = new SimLotInfo();
				simLotInfo.mLot = allActor.LotCurrent;
				simLotInfo.mIsInside = !allActor.IsOutside;
				simLotInfo.mNotLevelZero = allActor.Level != 0;
				list2.Add(simLotInfo);
			}
			Sim hostedSim = Sims3.Gameplay.Passport.Passport.Instance.GetHostedSim();
			if (hostedSim != null)
			{
				SimLotInfo simLotInfo2 = new SimLotInfo();
				simLotInfo2.mLot = hostedSim.LotCurrent;
				simLotInfo2.mIsInside = !hostedSim.IsOutside;
				simLotInfo2.mNotLevelZero = hostedSim.Level != 0;
				list2.Add(simLotInfo2);
			}
			foreach (Lot allLot in LotManager.AllLots)
			{
				if (allLot.IsCommunityLot)
				{
					if (allLot.IsOpenVenue(hoursPassedOfDay) || allLot.CommercialLotSubType == CommercialLotSubType.kEP6_BigShow)
					{
						if (allLot.BuildableShells.Length == 0)
						{
							list.Add(allLot);
							continue;
						}
						foreach (SimLotInfo item in list2)
						{
							if (item.mLot == allLot && (item.mIsInside || item.mNotLevelZero || LotManager.ActiveLot == allLot))
							{
								list.Add(allLot);
								break;
							}
						}
						continue;
					}
					foreach (SimLotInfo item2 in list2)
					{
						if (item2.mLot == allLot && item2.mIsInside)
						{
							list.Add(allLot);
							break;
						}
					}
				}
				else if (allLot.HasVirtualResidentialSlots)
				{
					foreach (SimLotInfo item3 in list2)
					{
						if (item3.mLot == allLot && (item3.mIsInside || item3.mNotLevelZero || LotManager.ActiveLot == allLot))
						{
							list.Add(allLot);
							break;
						}
					}
				}
				else if (allLot.IsOwned)
				{
					list.Add(allLot);
				}
			}
			float num = float.MaxValue;
			foreach (Lot item4 in list)
			{
				if (item4 == null)
				{
					continue;
				}
				float distanceFromLot = float.MaxValue;
				NineQuadrants nineQuadrants = ComputeQuadrantAndDistanceFromLot(item4, cameraTargetAsVec3, ref distanceFromLot);
				if (nineQuadrants == NineQuadrants.MiddleCenter)
				{
					if (num > 0f || item4.IsHouseboatLot())
					{
						num = 0f;
						result = item4;
						lot = item4;
					}
				}
				else if (distanceFromLot < num)
				{
					num = distanceFromLot;
					result = item4;
				}
			}
		}
		if (lot != sCurrentFocusedGreetedLot)
		{
			sCurrentFocusedGreetedLot = lot;
			if (LotFocusChanged != null)
			{
				LotFocusChanged();
			}
		}
		return result;
	}

	private static NineQuadrants ComputeQuadrantAndDistanceFromLot(Lot lot, Vector3 cameraTargetAsVec3, ref float distanceFromLot)
	{
		NineQuadrants nineQuadrants = ComputeQuadrantForLot(lot, ref cameraTargetAsVec3, out var transformedOriginVector, out var transformedExtentVector, out var transformedCameraTarget);
		float deltaXOriginTarget = Math.Abs(transformedCameraTarget.x - transformedOriginVector.x);
		float deltaZOriginTarget = Math.Abs(transformedCameraTarget.z - transformedOriginVector.z);
		float deltaXExtentTarget = Math.Abs(transformedCameraTarget.x - transformedExtentVector.x);
		float deltaZExtentTarget = Math.Abs(transformedCameraTarget.z - transformedExtentVector.z);
		distanceFromLot = 0f;
		if (nineQuadrants != NineQuadrants.MiddleCenter)
		{
			distanceFromLot = ComputeCameraTargetsDistanceFromLot(lot.Corners, nineQuadrants, cameraTargetAsVec3, deltaXOriginTarget, deltaZOriginTarget, deltaXExtentTarget, deltaZExtentTarget);
		}
		return nineQuadrants;
	}

	private static NineQuadrants ComputeQuadrantForLot(Lot lot, ref Vector3 cameraTargetAsVec3, out Vector3 transformedOriginVector3, out Vector3 transformedExtentVector3, out Vector3 transformedCameraTarget)
	{
		NineQuadrants nineQuadrants = NineQuadrants.Zero;
		Corners corners = lot.Corners;
		if (lot == null || corners == null)
		{
			transformedOriginVector3 = Vector3.Invalid;
			transformedExtentVector3 = Vector3.Invalid;
			transformedCameraTarget = Vector3.Invalid;
			return nineQuadrants;
		}
		float num = 0f;
		if (lot.IsHouseboatLot() && World.GetHouseboatDisplayToWorldPosition(lot.LotId, cameraTargetAsVec3, out var outPos))
		{
			cameraTargetAsVec3 = outPos;
			num = 10f;
			Houseboat houseboat = lot.GetHouseboat();
			if (houseboat != null && houseboat.LotCurrent.IsDivingLot)
			{
				num = 0f;
			}
		}
		Matrix44 worldToLotTransform = lot.WorldToLotTransform;
		Vector3 vector = corners[Corner.Origin];
		Vector3 vector2 = new Vector3(vector.x, 0f, vector.z);
		transformedOriginVector3 = worldToLotTransform * vector2;
		vector = corners[Corner.Extent];
		Vector3 vector3 = new Vector3(vector.x, 0f, vector.z);
		transformedExtentVector3 = worldToLotTransform * vector3;
		Vector3 vector4 = new Vector3(cameraTargetAsVec3.x, 0f, cameraTargetAsVec3.z);
		transformedCameraTarget = worldToLotTransform * vector4;
		if (transformedCameraTarget.x < transformedOriginVector3.x - num)
		{
			nineQuadrants |= NineQuadrants.Left;
		}
		else
		{
			nineQuadrants = ((!(transformedCameraTarget.x > transformedExtentVector3.x + num)) ? (nineQuadrants | NineQuadrants.Center) : (nineQuadrants | NineQuadrants.Right));
		}
		if (transformedCameraTarget.z > transformedExtentVector3.z + num)
		{
			return nineQuadrants | NineQuadrants.Top;
		}
		if (transformedCameraTarget.z < transformedOriginVector3.z - num)
		{
			return nineQuadrants | NineQuadrants.Bottom;
		}
		return nineQuadrants | NineQuadrants.Middle;
	}

	private static float ComputeCameraTargetsDistanceFromLot(Corners lotCorners, NineQuadrants quadrant, Vector3 cameraTargetAsVec3, float deltaXOriginTarget, float deltaZOriginTarget, float deltaXExtentTarget, float deltaZExtentTarget)
	{
		float num = float.MaxValue;
		Vector2 cameraTargetAsVec4 = new Vector2(cameraTargetAsVec3.x, cameraTargetAsVec3.z);
		return quadrant switch
		{
			NineQuadrants.TopLeft => ComputeDistanceSquare(cameraTargetAsVec4, lotCorners[Corner.YAxis]), 
			NineQuadrants.TopCenter => deltaZExtentTarget * deltaZExtentTarget, 
			NineQuadrants.TopRight => ComputeDistanceSquare(cameraTargetAsVec4, lotCorners[Corner.Extent]), 
			NineQuadrants.MiddleLeft => deltaXOriginTarget * deltaXOriginTarget, 
			NineQuadrants.MiddleCenter => 0f, 
			NineQuadrants.MiddleRight => deltaXExtentTarget * deltaXExtentTarget, 
			NineQuadrants.BottomLeft => ComputeDistanceSquare(cameraTargetAsVec4, lotCorners[Corner.Origin]), 
			NineQuadrants.BottomCenter => deltaZOriginTarget * deltaZOriginTarget, 
			NineQuadrants.BottomRight => ComputeDistanceSquare(cameraTargetAsVec4, lotCorners[Corner.XAxis]), 
			_ => 0f, 
		};
	}

	public static void PreWorldStartUp()
	{
		sCameraFollow = new CameraFollow();
	}

	public static void PreWorldShutDown()
	{
		sCameraFollow = null;
	}

	public static void StartUp()
	{
		mCameraUpdateGuid = Simulator.AddObject(new Camera());
		foreach (Lot allLot in LotManager.AllLots)
		{
			if (allLot != null && !allLot.IsCommunityLot)
			{
				allLot.RoofUp();
			}
		}
		LoadSaveManager.ObjectGroupSaving += OnObjectGroupSaving;
		CameraController.OnCameraFollowEnabledCallback = (CameraController.CameraFollowEnabledHandler)Delegate.Combine(CameraController.OnCameraFollowEnabledCallback, new CameraController.CameraFollowEnabledHandler(OnCameraFollowEnabledEvent));
		CameraController.OnCameraFlyThroughFinishedCallback = (CameraController.CameraFlyThroughFinishedHandler)Delegate.Combine(CameraController.OnCameraFlyThroughFinishedCallback, new CameraController.CameraFlyThroughFinishedHandler(OnCameraFlyThroughFinishedEvent));
		CameraController.OnCameraMapViewEnabledCallback += OnCameraMapViewEnabledEvent;
		mSimSelectedListener = EventTracker.AddListener(EventTypeId.kEventSimSelected, OnSelectedSimChanged);
	}

	public static void ShutDown()
	{
		Simulator.DestroyObject(mCameraUpdateGuid);
		EventTracker.RemoveListener(mSimSelectedListener);
		LoadSaveManager.ObjectGroupSaving -= OnObjectGroupSaving;
		CameraController.OnCameraFollowEnabledCallback = (CameraController.CameraFollowEnabledHandler)Delegate.Remove(CameraController.OnCameraFollowEnabledCallback, new CameraController.CameraFollowEnabledHandler(OnCameraFollowEnabledEvent));
		CameraController.OnCameraFlyThroughFinishedCallback = (CameraController.CameraFlyThroughFinishedHandler)Delegate.Remove(CameraController.OnCameraFlyThroughFinishedCallback, new CameraController.CameraFlyThroughFinishedHandler(OnCameraFlyThroughFinishedEvent));
		CameraController.OnCameraMapViewEnabledCallback -= OnCameraMapViewEnabledEvent;
	}

	public static void LoadTuningValues()
	{
		LoadCameraVars(CameraType.kMainCamera);
		LoadCameraVars(CameraType.kTargetCamera);
		LoadCameraVars(CameraType.kFlyCamera);
		LoadCameraVars(CameraType.kEditInGameCamera);
	}

	private static void OnObjectGroupSaving(IScriptObjectGroup group)
	{
		if (group == LoadSaveManager.GetGlobalObjectGroup())
		{
			PersistedData persistedData = group.FindAttachedObject(typeof(PersistedData)) as PersistedData;
			if (persistedData == null)
			{
				persistedData = new PersistedData();
				group.AttachObject(persistedData);
			}
			persistedData.mPosition = CameraController.GetPosition();
			persistedData.mTarget = CameraController.GetTarget();
		}
	}

	public static bool RestorePersistedState()
	{
		LoadTuningValues();
		IScriptObjectGroup globalObjectGroup = LoadSaveManager.GetGlobalObjectGroup();
		if (!(globalObjectGroup.FindAttachedObject(typeof(PersistedData)) is PersistedData persistedData))
		{
			return false;
		}
		if (CommandLine.FindSwitch("campos") != null || CommandLine.FindSwitch("camtarget") != null)
		{
			return false;
		}
		CameraController.SetPositionAndTarget(persistedData.mPosition, persistedData.mTarget);
		return true;
	}

	public static void FocusOnSelectedSimLotCurrent()
	{
		IActor selectedActor = PlumbBob.SelectedActor;
		if (selectedActor != null && selectedActor.LotCurrent != null)
		{
			CameraController.FocusOnLot(selectedActor.LotCurrent.LotId, -100f, -100f, kDefaultLerpDuration);
		}
	}

	public static void FocusOnSelectedSim()
	{
		FocusOnSim(PlumbBob.SelectedActor);
	}

	public static void FocusOnSim(Sim actor)
	{
		FocusOnSim(actor, kDefaultLerpDuration);
	}

	public static void FocusOnSim(Sim actor, float customDuration)
	{
		FocusOnSim(actor, kSimViewZoom, kSimViewPitch, customDuration, waitForLerpToComplete: false, disallowZoom: true);
	}

	public static void FocusOnSim(Sim actor, float customZoom, float customPitch)
	{
		FocusOnSim(actor, customZoom, customPitch, kDefaultLerpDuration, waitForLerpToComplete: false, disallowZoom: false);
	}

	public static void FocusOnSim(Sim actor, float customZoom, float customPitch, float customDuration, bool waitForLerpToComplete, bool disallowZoom)
	{
		if (actor == null || actor.Position == Vector3.Invalid || actor.Position == Vector3.Zero)
		{
			return;
		}
		RabbitHole rabbitHoleCurrent = actor.RabbitHoleCurrent;
		if (rabbitHoleCurrent == null)
		{
			float zoom = customZoom;
			if (actor != null && actor.LotCurrent != null && actor.Level < 1 && actor.LotCurrent.LotType == LotType.Commercial && actor.LotCurrent.CommercialLotSubType == CommercialLotSubType.kEP10_Diving)
			{
				zoom = Math.Min(customZoom, Math.Abs(World.GetSeaLevel() - actor.Position.y) - 1f);
				zoom = Math.Max(zoom, 6f);
				disallowZoom = false;
			}
			Lot lotCurrent = actor.LotCurrent;
			if (lotCurrent != null)
			{
				LotManager.SetBestDisplayLevelForSim(actor);
			}
			CameraController.RequestLerpToTarget(actor.DisplayPosition, kDefaultLerpDuration, swingToTarget: true);
			if (!disallowZoom)
			{
				CameraController.RequestLerpToZoomAndRotation(zoom, customPitch, -100f, customDuration);
			}
		}
		else
		{
			FocusOnRabbitHole(rabbitHoleCurrent, disallowZoom);
		}
		if (waitForLerpToComplete)
		{
			uint tickCount = (uint)(customDuration / (1f / 30f));
			Simulator.Sleep(tickCount);
		}
	}

	public static void FocusOnRabbitHole(RabbitHole rabbitHole)
	{
		FocusOnRabbitHole(rabbitHole, disallowZoom: false);
	}

	public static void FocusOnRabbitHole(RabbitHole rabbitHole, bool disallowZoom)
	{
		if (rabbitHole != null && rabbitHole.RabbitHoleTuning != null)
		{
			CameraController.RequestLerpToTarget(rabbitHole.DisplayPosition, kDefaultLerpDuration, swingToTarget: true);
			if (!disallowZoom)
			{
				CameraController.RequestLerpToZoomAndRotation(rabbitHole.RabbitHoleTuning.CameraZoomOnRabbithole, rabbitHole.RabbitHoleTuning.CameraPitchOnRabbithole, -100f, kDefaultLerpDuration);
			}
		}
	}

	public static void FocusOnGivenPosition(Vector3 targetPostition, float lerpTime)
	{
		CameraController.RequestLerpToTarget(targetPostition, lerpTime, swingToTarget: true);
	}

	public static void FocusOnGivenPosition(Vector3 targetPostition, LerpParams p, bool allowZoomIn)
	{
		if (!allowZoomIn)
		{
			float zoom = CameraController.GetZoom();
			if (zoom > p.Zoom)
			{
				p.Zoom = -100f;
			}
		}
		CameraController.RequestLerpToTarget(targetPostition, p.Time, p.Swing);
		CameraController.RequestLerpToZoomAndRotation(p.Zoom, p.Pitch, p.Yaw, p.Time);
	}

	public static void FocusOnGivenPosition(Vector3 targetPostition, Vector3 targetForward, LerpParams p)
	{
		float yawDegrees = YawFromForwardVectorAndOffset(targetForward, p.Yaw);
		CameraController.RequestLerpToTarget(targetPostition, p.Time, p.Swing);
		CameraController.RequestLerpToZoomAndRotation(p.Zoom, p.Pitch, yawDegrees, p.Time);
	}

	public static void FocusOnLot(ulong lotId, float lerpTime)
	{
		CameraController.FocusOnLot(lotId, -100f, -100f, lerpTime);
	}

	public static void LockToSim(Sim actor)
	{
		if (CameraController.IsMapViewModeEnabled())
		{
			FocusOnSim(actor, kSimViewZoom, kSimViewPitch, kDefaultLerpDuration, waitForLerpToComplete: false, disallowZoom: false);
		}
		else
		{
			FocusOnSim(actor);
		}
		CameraController.EnableObjectFollow(actor.ObjectId.Value, Vector3.Empty);
	}

	public static void FollowSelectedSim()
	{
		FollowSim(PlumbBob.SelectedActor);
	}

	public static void FollowSim(Sim actor)
	{
		FollowSim(actor, enableSmartFollow: false);
	}

	public static void FollowSim(Sim actor, bool enableSmartFollow)
	{
		if (actor != null && !sbSmartFollowEnabled)
		{
			sbSmartFollowEnabled = enableSmartFollow;
			CameraController.EnableObjectFollow(actor.ObjectId.Value, Vector3.Zero);
		}
	}

	public static void UnlockFromSim()
	{
		CameraController.DisableObjectFollow();
	}

	public static void SetOnStairs(bool onStairs)
	{
		CameraController.SetOnStairs(onStairs);
	}

	public static void LoadCameraVars(CameraType type)
	{
		WorldName currentWorld = GameUtils.GetCurrentWorld();
		bool b;
		float[] array;
		switch (type)
		{
		default:
			return;
		case CameraType.kMainCamera:
		case CameraType.kEditInGameCamera:
			b = kMainAllowLookAtSky;
			array = new float[95]
			{
				kMainKeyboardMoveDefaultSpeed,
				kMainKeyboardMoveBoostSpeed,
				kMainMouseMoveDefaultSpeed,
				kMainMouseMoveBoostSpeed,
				kMainControllerMoveDefaultSpeed,
				kMainControllerMoveBoostSpeed,
				kMainUIMoveDefaultSpeed,
				kMainUIMoveBoostSpeed,
				kMainKeyboardZoomInDefaultSpeed,
				kMainKeyboardZoomInBoostSpeed,
				kMainMouseZoomInDefaultSpeed,
				kMainMouseZoomInBoostSpeed,
				kMainControllerZoomInDefaultSpeed,
				kMainControllerZoomInBoostSpeed,
				kMainUIZoomInDefaultSpeed,
				kMainUIZoomInBoostSpeed,
				kMainKeyboardZoomOutDefaultSpeed,
				kMainKeyboardZoomOutBoostSpeed,
				kMainMouseZoomOutDefaultSpeed,
				kMainMouseZoomOutBoostSpeed,
				kMainControllerZoomOutDefaultSpeed,
				kMainControllerZoomOutBoostSpeed,
				kMainUIZoomOutDefaultSpeed,
				kMainUIZoomOutBoostSpeed,
				kMainKeyboardPitchDefaultSpeed * ((float)Math.PI / 180f),
				kMainKeyboardPitchBoostSpeed * ((float)Math.PI / 180f),
				kMainMousePitchDefaultSpeed * ((float)Math.PI / 180f),
				kMainMousePitchBoostSpeed * ((float)Math.PI / 180f),
				kMainControllerPitchDefaultSpeed * ((float)Math.PI / 180f),
				kMainControllerPitchBoostSpeed * ((float)Math.PI / 180f),
				kMainUIPitchDefaultSpeed * ((float)Math.PI / 180f),
				kMainUIPitchBoostSpeed * ((float)Math.PI / 180f),
				kMainKeyboardYawDefaultSpeed * ((float)Math.PI / 180f),
				kMainKeyboardYawBoostSpeed * ((float)Math.PI / 180f),
				kMainMouseYawDefaultSpeed * ((float)Math.PI / 180f),
				kMainMouseYawBoostSpeed * ((float)Math.PI / 180f),
				kMainControllerYawDefaultSpeed * ((float)Math.PI / 180f),
				kMainControllerYawBoostSpeed * ((float)Math.PI / 180f),
				kMainUIYawDefaultSpeed * ((float)Math.PI / 180f),
				kMainUIYawBoostSpeed * ((float)Math.PI / 180f),
				kMainDecayTrans,
				kMainDecayRot,
				kMainDecayZoom,
				kMainVelTransScale,
				kMainVelZoomScale,
				kMainTargetHeight,
				kMainMinPosHeight,
				kMainLerpFromSkyDuration,
				kMainFOVDegrees,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f,
				0f
			};
			switch (currentWorld)
			{
			case WorldName.China:
				array[49] = kMainZoom1China;
				array[50] = kMainZoom2China;
				array[51] = kMainZoom3China;
				array[52] = kMainZoom4China;
				break;
			case WorldName.France:
				array[49] = kMainZoom1France;
				array[50] = kMainZoom2France;
				array[51] = kMainZoom3France;
				array[52] = kMainZoom4France;
				break;
			case WorldName.Egypt:
				array[49] = kMainZoom1Egypt;
				array[50] = kMainZoom2Egypt;
				array[51] = kMainZoom3Egypt;
				array[52] = kMainZoom4Egypt;
				break;
			case WorldName.IslaParadiso:
				array[49] = kMainZoom1Island;
				array[50] = kMainZoom2Island;
				array[51] = kMainZoom3Island;
				array[52] = kMainZoom4Island;
				break;
			default:
				array[49] = kMainZoom1;
				array[50] = kMainZoom2;
				array[51] = kMainZoom3;
				array[52] = kMainZoom4;
				break;
			}
			array[53] = kMainPitch1;
			array[54] = kMainPitch2;
			array[55] = kMainPitch3;
			array[56] = kMainPitch4;
			array[57] = kMainMaxAngleUp1;
			array[58] = kMainMaxAngleUp2;
			array[59] = kMainMaxAngleUp3;
			array[60] = kMainMaxAngleUp4;
			array[61] = kMainMaxAngleDown1;
			array[62] = kMainMaxAngleDown2;
			array[63] = kMainMaxAngleDown3;
			array[64] = kMainMaxAngleDown4;
			array[65] = kMainMinTetherDistanceSim;
			array[66] = kMainMaxTetherDistanceSim;
			array[67] = kMainMinTetherDistanceLot;
			array[68] = kMainMaxTetherDistanceLot;
			array[69] = kMainTetherSlowDownDistanceSim;
			array[70] = kMainTetherSlowDownDistanceLot;
			array[71] = kMainHeightSpringConstant;
			array[72] = kMainHeightDampingConstant;
			array[73] = kMainHeightSpringConstantFollow;
			array[74] = kMainHeightDampingConstantFollow;
			array[75] = kMainMinZoomStopDistance;
			array[76] = kMainMaxZoomStopDistance;
			array[77] = kMainRoutableEdgeStopTime;
			array[78] = kMainLongDistanceLerpMinDistance;
			array[79] = kMainLongDistanceLerpTimeAtMinDistance;
			array[80] = kMainLongDistanceLerpTimeIncreasePerMeter;
			array[81] = kMainLongDistanceHeightAtMinDistance;
			array[82] = kMainLongDistanceLerpHeightIncreasePerMeter;
			array[83] = kMainLongDistanceLerpMaxHeight;
			array[84] = kMainLongDistanceLerpVelocityUp;
			array[85] = kMainLongDistanceLerpVelocityDown;
			array[86] = kMainLongDistanceLerpEaseInExponentUp;
			array[87] = kMainLongDistanceLerpEaseInExponentDown;
			array[88] = kMainTargetToPositionHeightRatioTerrain;
			array[89] = kMainTargetToPositionHeightRatioLot;
			array[90] = kMainHeightSpringMinClamp;
			array[91] = kMainDefaultBuildBuyZoom;
			array[92] = kMainDefaultBuildBuyPitchDegrees;
			array[93] = kDefaultLerpDuration;
			array[94] = kLotBoundaryTolerance;
			if (type == CameraType.kEditInGameCamera)
			{
				array[49] = kEditInGameZoom1;
				array[50] = kEditInGameZoom2;
				array[51] = kEditInGameZoom3;
				array[52] = kEditInGameZoom4;
			}
			break;
		case CameraType.kFlyCamera:
			b = kFlyConstantHeight;
			array = new float[8]
			{
				kFlyMoveDefaultSpeed,
				kFlyMoveBoostSpeed,
				kFlyZoomDefaultSpeed,
				kFlyZoomBoostSpeed,
				kFlyTurnDefaultSpeed * ((float)Math.PI / 180f),
				kFlyTurnBoostSpeed * ((float)Math.PI / 180f),
				kFlyMinZoom,
				kFlyMaxZoom
			};
			break;
		case CameraType.kTargetCamera:
			b = kTargetDoZoomPitching;
			array = new float[15]
			{
				kTargetMoveDefaultSpeed,
				kTargetMoveBoostSpeed,
				kTargetZoomDefaultSpeed,
				kTargetZoomBoostSpeed,
				kTargetTurnDefaultSpeed * ((float)Math.PI / 180f),
				kTargetTurnBoostSpeed * ((float)Math.PI / 180f),
				kTargetPitchInPlaceSpeed * ((float)Math.PI / 180f),
				kTargetMinZoom,
				kTargetMaxZoom,
				kTargetMinAltitude * ((float)Math.PI / 180f),
				kTargetMaxAltitude * ((float)Math.PI / 180f),
				kTargetTargetHeight,
				kTargetMinPosHeight,
				kTargetZoomRadiusAtZeroPitch,
				kTargetPitchInPlaceAngle * ((float)Math.PI / 180f)
			};
			break;
		}
		CameraController.LoadTuning((uint)type, array, b);
	}

	private static float ComputeDistanceSquare(Vector2 cameraTargetAsVec2, Vector3 lotCorner)
	{
		Vector2 vector = new Vector2(lotCorner.x, lotCorner.z);
		return (vector - cameraTargetAsVec2).LengthSqr();
	}

	public static bool CameraTargetWithInLot(Lot lot)
	{
		Vector3 cameraTargetAsVec = CameraController.GetTarget();
		NineQuadrants nineQuadrants = ComputeQuadrantForLot(lot, ref cameraTargetAsVec, out var _, out var _, out var _);
		return nineQuadrants == NineQuadrants.MiddleCenter;
	}

	private static ListenerAction OnSelectedSimChanged(Event e)
	{
		if (!GameStates.IsEditTownState && e.Actor is Sim { LotHome: not null, Household: not null } sim && e.TargetObject is IActor actor && sim.Household != actor.Household)
		{
			FocusOnSim(sim, kMainLerpDurationToActiveHousehold);
		}
		return ListenerAction.Keep;
	}

	private static float YawFromForwardVectorAndOffset(Vector3 forward, float yawOffset)
	{
		float num = (float)(Math.Atan2(forward.z, forward.x) * (180.0 / Math.PI)) - 90f;
		if (yawOffset != -100f)
		{
			num += yawOffset;
		}
		for (; num < 0f; num += 360f)
		{
		}
		while (num >= 360f)
		{
			num -= 360f;
		}
		return num;
	}

	public static void LockOnObject(ObjectGuid objectId, Vector3 offset, LerpParams p, bool orientToObject)
	{
		float defaultYawDegrees = p.Yaw;
		if (orientToObject)
		{
			GameObject gameObject = GameObject.GetObject(objectId);
			if (gameObject != null)
			{
				defaultYawDegrees = YawFromForwardVectorAndOffset(gameObject.ForwardVector, p.Yaw);
			}
		}
		CameraController.Lock(objectId, offset, p.Zoom, p.Pitch, defaultYawDegrees, p.Time);
	}

	public static void OnEnterBuildBuy(ulong lotId)
	{
		CameraController.FocusOnLotForBuildBuy(lotId, kMainDefaultBuildBuyZoom, kMainDefaultBuildBuyPitchDegrees, kDefaultLerpDuration, kLotBoundaryTolerance);
		CameraController.TetherToLot(lotId);
	}

	public static void OnExitBuildBuy()
	{
		CameraController.Untether();
	}

	public static void SetMotion(MotionFlags flags, bool bSet)
	{
		CameraController.SetMotion((uint)flags, bSet);
	}

	public static void SetRotating(bool bSet)
	{
		CameraController.SetRotating(bSet);
	}

	public static void SetView(CameraView view, bool alsoFollowSelectedSim, bool useLerp)
	{
		float zoom = -100f;
		float pitchDegrees = -100f;
		float yawDegrees = -100f;
		bool flag = false;
		switch (view)
		{
		case CameraView.SimView:
		{
			Sim selectedActor = PlumbBob.SelectedActor;
			if (selectedActor == null || selectedActor.Position == Vector3.Zero || selectedActor.Position == Vector3.Invalid)
			{
				return;
			}
			IntroTutorial.SimViewClicked();
			Tutorialette.TriggerLesson(Lessons.FindingYourSim, null);
			CameraController.DisableMapViewMode();
			flag = kSimViewButtonFollowsSim;
			RabbitHole rabbitHoleCurrent = selectedActor.RabbitHoleCurrent;
			if (rabbitHoleCurrent != null)
			{
				zoom = rabbitHoleCurrent.RabbitHoleTuning.CameraZoomOnRabbithole;
				pitchDegrees = rabbitHoleCurrent.RabbitHoleTuning.CameraPitchOnRabbithole;
			}
			else
			{
				zoom = kSimViewZoom;
				pitchDegrees = kSimViewPitch;
			}
			break;
		}
		case CameraView.LotView:
			CameraController.DisableMapViewMode();
			zoom = kLotViewZoom;
			pitchDegrees = kLotViewPitch;
			flag = kLotViewButtonFollowsSim;
			if (LotManager.ActiveLot != null)
			{
				CameraController.FocusOnLot(LotManager.ActiveLot.LotId, zoom, pitchDegrees, useLerp ? kDefaultLerpDuration : 0f);
			}
			break;
		case CameraView.HouseView:
		{
			CameraController.DisableMapViewMode();
			zoom = kHouseViewZoom;
			pitchDegrees = kHouseViewPitch;
			flag = kHouseViewButtonFollowsSim;
			Household activeHousehold = Household.ActiveHousehold;
			if (activeHousehold != null && activeHousehold.LotHome != null)
			{
				Door door = activeHousehold.LotHome.FindFrontDoor();
				if (door != null)
				{
					CameraController.RequestLerpToTarget(door.DisplayPosition, useLerp ? kDefaultLerpDuration : 0f, swingToTarget: true);
				}
				else
				{
					CameraController.FocusOnLot(activeHousehold.LotId, zoom, pitchDegrees, useLerp ? kDefaultLerpDuration : 0f);
				}
				CameraController.EnableHouseboatFollow(activeHousehold.LotId);
			}
			break;
		}
		case CameraView.MapView:
			CameraController.DisableNHoodPlopMode();
			CameraController.EnableMapViewMode();
			return;
		case CameraView.NHoodPlopView:
			CameraController.EnableNHoodPlopMode();
			return;
		}
		if (alsoFollowSelectedSim && view != CameraView.CurrentView && flag)
		{
			FollowSelectedSim();
		}
		CameraController.RequestLerpToZoomAndRotation(zoom, pitchDegrees, yawDegrees, useLerp ? kDefaultLerpDuration : 0f);
	}

	public static void ToggleMapView()
	{
		if (IntroTutorial.IsRunning)
		{
			IntroTutorial.ExitTutorial(ToggleMapView);
			return;
		}
		bool flag = CameraController.IsMapViewModeEnabled();
		GameStates.GetInWorldSubState();
		InWorldState.SubState nextInWorldStateId = GameStates.NextInWorldStateId;
		if (GameStates.GetInWorldSubState() is LiveModeState && nextInWorldStateId != InWorldState.SubState.BuildMode && nextInWorldStateId != InWorldState.SubState.BuyMode)
		{
			if (flag)
			{
				CameraController.DisableMapViewMode(kZoomAfterExitFromMapView, kPitchAfterExitFromMapView);
				Audio.StartSound("ui_button_preset_zoom_in");
			}
			else
			{
				Tutorialette.TriggerLesson(Lessons.MapView, null);
				SetView(CameraView.MapView, alsoFollowSelectedSim: true, useLerp: true);
				Audio.StartSound("ui_button_preset_zoom_out");
			}
		}
	}

	public static void SetActiveLotOverride(ulong lotId)
	{
		sActiveLotOverride = LotManager.GetLot(lotId);
	}

	public static void SetMapViewActiveLotMode(bool allowActive)
	{
		sbMapViewActive = allowActive;
		World.SetMapViewActiveLotMode(allowActive);
	}

	public static void OnCameraFollowEnabledEvent(object sender, EventArgs args)
	{
		if (args is CameraController.CameraFollowEnabledEventArgs e)
		{
			IGameObject gameObject = GameObject.GetObject(e.ObjectId);
			if (gameObject != null)
			{
				bool enabled = e.Enabled;
				gameObject.InternalOnCameraFollowEnabled(enabled);
			}
		}
	}

	public static void OnCameraFlyThroughFinishedEvent(uint pathIndex)
	{
	}

	public static void OnCameraMapViewEnabledEvent(bool enabled)
	{
	}

	public static bool IsSafeToGetHitFromMapView()
	{
		if (Responder.Instance.CameraModel.IsGetHitFromMapViewModeEnabled)
		{
			return false;
		}
		return true;
	}

	public static bool GetHitFromMapView(Sim actor, out GameObjectHit hit)
	{
		if (!IsSafeToGetHitFromMapView())
		{
			hit = GameObjectHit.NoHit;
			return false;
		}
		GetHitFromMapViewData getHitFromMapViewData = new GetHitFromMapViewData();
		try
		{
			Responder.Instance.CameraModel.GetHitFromMapViewModeData = getHitFromMapViewData;
			SetView(CameraView.MapView, alsoFollowSelectedSim: false, useLerp: false);
			while (!getHitFromMapViewData.IsValid && CameraController.IsMapViewModeEnabled() && !actor.HasExitReason())
			{
				Simulator.Sleep(10u);
			}
		}
		finally
		{
			Responder.Instance.CameraModel.GetHitFromMapViewModeData = null;
		}
		if (getHitFromMapViewData.IsValid)
		{
			hit = getHitFromMapViewData.Hit;
			return true;
		}
		hit = GameObjectHit.NoHit;
		return false;
	}
}
