using System;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;

namespace Sims3.UI.CAS
{
	[Persistable(false)]
	public class CASGeneticsTask : Task
	{
		private BabyMakerSceneWindow[] mSceneWindows = new BabyMakerSceneWindow[3];

		private float[] mYaw = new float[3] { 0.36f, 0.36f, 0.36f };

		private StopWatch mAnimationClock;

		private ObjectGuid[] mSimGuids = new ObjectGuid[3];

		private bool[] mDragging = new bool[3];

		private Vector2[] mDragPos = new Vector2[3];

		private Vector2[] mStartDragPos = new Vector2[3];

		private static readonly float kPitch = -0.15f;

		private static readonly float kZoom = 0.8f;

		private static readonly float kMouseMoveSensitivity = 0.018f;

		public ObjectGuid Parent1Guid
		{
			get
			{
				return mSimGuids[0];
			}
			set
			{
				mSimGuids[0] = value;
			}
		}

		public ObjectGuid Parent2Guid
		{
			get
			{
				return mSimGuids[1];
			}
			set
			{
				mSimGuids[1] = value;
			}
		}

		public ObjectGuid ChildGuid
		{
			get
			{
				return mSimGuids[2];
			}
			set
			{
				mSimGuids[2] = value;
			}
		}

		public ObjectGuid[] SimGuids
		{
			get
			{
				return mSimGuids;
			}
			set
			{
				mSimGuids = value;
			}
		}

		public CASGeneticsTask(BabyMakerSceneWindow[] sceneWindows)
		{
			UIManager.SetOverrideCursor(4099u);
			mSceneWindows = sceneWindows;
			for (int i = 0; i < 3; i++)
			{
				mSimGuids[i] = ObjectGuid.InvalidObjectGuid;
				mSceneWindows[i].MouseDown += OnMouseDown;
				mSceneWindows[i].MouseUp += OnMouseUp;
				mSceneWindows[i].MouseMove += OnMouseMove;
			}
			mAnimationClock = StopWatch.Create(StopWatch.TickStyles.Seconds);
			mAnimationClock.Start();
		}

		public override void Dispose()
		{
			for (int i = 0; i < 3; i++)
			{
				if (mSimGuids[i].IsValid && mSceneWindows[i] != null)
				{
					mSceneWindows[i].RemoveObject(mSimGuids[i]);
					Simulator.DestroyObject(mSimGuids[i]);
				}
				mSimGuids[i] = ObjectGuid.InvalidObjectGuid;
			}
			base.Dispose();
		}

		public override void Simulate()
		{
			mAnimationClock.GetElapsedTimeFloat();
			for (int i = 0; i < 3; i++)
			{
				if (mSimGuids[i].IsValid)
				{
					mSceneWindows[i].SetCameraOrientation(mYaw[i], kPitch, 0f, kZoom);
				}
			}
			mAnimationClock.Restart();
		}

		public void SetSceneCameras()
		{
			for (int i = 0; i < 3; i++)
			{
				mSceneWindows[i].SetCameraOrientation(mYaw[i], kPitch, 0f, kZoom);
			}
		}

		private int GetWindowIndex(WindowBase winHandle)
		{
			for (int i = 0; i < 3; i++)
			{
				if (mSceneWindows[i] == winHandle)
				{
					return i;
				}
			}
			return 0;
		}

		private void OnMouseDown(WindowBase sender, UIMouseEventArgs args)
		{
			int windowIndex = GetWindowIndex(sender);
			if (!mDragging[windowIndex] && args.MouseKey == MouseKeys.kMouseLeft)
			{
				mDragging[windowIndex] = true;
				mDragPos[windowIndex] = args.MousePosition;
				mStartDragPos[windowIndex] = UIManager.GetCursorPosition();
				UIManager.SetOverrideCursor(4097u);
				UIManager.SetCaptureTarget(InputContext.kICMouse, sender);
			}
		}

		private void OnMouseUp(WindowBase sender, UIMouseEventArgs args)
		{
			int windowIndex = GetWindowIndex(sender);
			if (mDragging[windowIndex])
			{
				mDragging[windowIndex] = false;
				UIManager.SetOverrideCursor(0u);
				UIManager.ReleaseCapture(InputContext.kICMouse, sender);
				UIManager.SetCursorPosition(mStartDragPos[windowIndex]);
			}
		}

		private void OnMouseMove(WindowBase sender, UIMouseEventArgs args)
		{
			int windowIndex = GetWindowIndex(sender);
			if (mDragging[windowIndex])
			{
				float num = args.MousePosition.x - mDragPos[windowIndex].x;
				mDragPos[windowIndex].x = args.MousePosition.x;
				float num2 = mYaw[windowIndex];
				num2 -= num * kMouseMoveSensitivity;
				if (num2 < -(float)Math.PI)
				{
					num2 = (float)Math.PI;
				}
				if (num2 > (float)Math.PI)
				{
					num2 = -(float)Math.PI;
				}
				mYaw[windowIndex] = num2;
				mSceneWindows[windowIndex].SetCameraOrientation(num2, kPitch, 0f, kZoom);
			}
		}
	}
}
