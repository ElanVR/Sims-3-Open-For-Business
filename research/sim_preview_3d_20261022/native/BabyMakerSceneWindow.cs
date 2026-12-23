using System;
using Sims3.UI;

namespace Sims3.SimIFace.CAS
{
	public sealed class BabyMakerSceneWindow : Window
	{
		private static ICASUtils gUtils;

		private bool bInit;

		public bool SceneLoaded
		{
			get
			{
				return gUtils.IsSceneLoaded(WinHandle);
			}
		}

		static BabyMakerSceneWindow()
		{
			gUtils = (ICASUtils)AppDomain.CurrentDomain.GetData("CASUtils");
		}

		public BabyMakerSceneWindow(uint winHandle)
			: base(winHandle)
		{
		}

		public bool InitScene()
		{
			if (!bInit)
			{
				Simulator.CheckYieldingContext();
				bInit = gUtils.InitScene(WinHandle);
			}
			return bInit;
		}

		public void AddObject(ObjectGuid scriptHandle)
		{
			if (!bInit)
			{
				throw new ApplicationException("Init the scene before adding objects!");
			}
			gUtils.AddObjectToBabyMakerSceneWindow(WinHandle, scriptHandle);
		}

		public static void SetupSimHeadAnimation(ObjectGuid scriptHandle)
		{
			gUtils.AddPieMenuTweakEvalNodeToObject(scriptHandle);
		}

		public void RemoveObject(ObjectGuid scriptHandle)
		{
			gUtils.RemoveObjectFromBabyMakerSceneWindow(WinHandle, scriptHandle);
		}

		public void FrameAll()
		{
			gUtils.FrameAll(WinHandle);
		}

		public void FrameBound(Vector3 min, Vector3 max)
		{
			gUtils.FrameBound(WinHandle, min, max);
		}

		public void FrameHead()
		{
			gUtils.FrameHead(WinHandle);
		}

		public void SetupSimHeadScene(Vector2 cursorDelta)
		{
			gUtils.SetupSimHeadScene(WinHandle, cursorDelta.x, cursorDelta.y);
		}

		public void SetCameraOrientation(float yaw, float pitch, float roll, float zoom)
		{
			gUtils.SetCameraOrientation(WinHandle, yaw, pitch, roll, zoom);
		}
	}
}
