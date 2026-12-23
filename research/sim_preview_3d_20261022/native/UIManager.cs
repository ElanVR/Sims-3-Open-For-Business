using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Xml;
using Sims3.SimIFace;
using Sims3.UI.GameEntry;

namespace Sims3.UI
{
	[ComVisible(false)]
	public sealed class UIManager
	{
		private delegate UIEventArgs EventCreator();

		private delegate WindowBase WindowCreator(uint winHandle);

		public delegate void LocaleChangedCallback();

		public delegate void NewContentInstalledCallback(string message);

		public delegate void NewHotInstallInteractionTuningDataCallback(ResourceKey[] keyList);

		public delegate void NewHotInstallStoreBuffCallback(ResourceKey[] keyList);

		public delegate void NewHotInstallStoreSkillsCallback(ResourceKey[] keyList);

		public delegate void NewHotInstallStoreTraitsCallback(ResourceKey[] keyList);

		public delegate void NewHotInstallStoreDreamsAndPromisesCallback(ResourceKey[] keyList);

		public delegate void NewHotInstallStoreSetObjectsCallback(ResourceKey[] keyList);

		public delegate void NewHotInstallInsectsDataCallback(ResourceKey[] keyList);

		public delegate void NewHotInstallStoreIngredientsDataCallback(ResourceKey[] keyList);

		public delegate void NewHotInstallStoreRecipeMasterListDataCallback(ResourceKey[] keyList);

		public delegate void NewHotInstallStorePlantsDataCallback(ResourceKey[] keyList);

		public delegate void NewHotInstallStoreTextBlobCallback(ResourceKey[] keyList);

		public delegate void NewHotInstallDynamicChallengeCallback(ResourceKey[] keyList);

		private class InitCustomControlTask : Task
		{
			private WindowBase mWinToInit;

			public InitCustomControlTask(WindowBase winToInit)
			{
				mWinToInit = winToInit;
			}

			public override void Simulate()
			{
				if (IsCustomControl(mWinToInit) && !mWinToInit.InitCalled)
				{
					mWinToInit.Init();
					mWinToInit.InitCalled = true;
				}
				Simulator.DestroyObject(ObjectId);
			}
		}

		private class WindowEventData
		{
			public readonly WindowBase Window;

			public readonly Dictionary<uint, UIEventHandlerGlueBase> EventTypesAndCallbacks;

			public WindowEventData(WindowBase win, Dictionary<uint, UIEventHandlerGlueBase> typesAndCallbacks)
			{
				Window = win;
				EventTypesAndCallbacks = typesAndCallbacks;
			}
		}

		private enum LogicalDataGroup
		{
			kLogicalGroupDefault = 1,
			kLogicalGroupInteractionTuning,
			kLogicalGroupSpreadSheetData,
			kLogicalGroupTextBlob,
			kLogicalGroupDynamicChallenge
		}

		private const uint SceneWindowID = 55256203u;

		private const uint UserToolHelperWindowID = 60274018u;

		private const int CONTROL_INSTANCE_CACHE_MAXSIZE = 100;

		private const uint LoadCustomControlEventType = 57251814u;

		private const uint PreLoadCustomControlEventType = 57251813u;

		public const uint HourGlassCursorID = 4099u;

		private const char kGroupDelimeter = '\n';

		private const char kKeysDelimeter = ',';

		private const int kMaxModalStack = 7;

		[Tunable]
		[TunableComment("Square of the distance before a click can become a drag")]
		public static float kMouseDragDistanceSquared;

		private static Cache<uint, WindowBase> mControlInstanceCache;

		private static Dictionary<uint, WindowBase> mCustomControlInstanceDict;

		private static Dictionary<WindowBase, object> mTagRegistry;

		private static Dictionary<WindowBase, WindowBase.CreateTooltipCallback> mCreateTooltipCallbackRegistry;

		private static Dictionary<uint, Type> mClassIDTypeMap;

		private static Dictionary<Type, Stack<WindowBase>> mInstancePools;

		private static IUIManager gUIMgr;

		private static UIEventCallback mUIEventCallbackDelegate;

		private static UILocaleChangedCallback mUILocaleChangedCallbackDelegate;

		private static UIResolutionChangedCallback mUIResolutionChangedCallbackDelegate;

		private static UIWindowShutdownCallback mUIWindowShutdownCallbackDelegate;

		private static UINewContentInstalledCallback mUINewContentInstalledDelegate;

		private static UIInGameStoreCallback mUIInGameStoreDelegate;

		private static UINewHotInstallDataCallback mUINewHotInstallDataCallback;

		private static UIEventHandler<UIEventArgs> CustomControlLoad;

		private static UIEventHandler<UIEventArgs> CustomControlPreLoad;

		private static DragDrop sDragDrop;

		private static bool sbPreShutdown;

		private static Window sDarkenBackground;

		private static Color sDarkenFillColor;

		private static uint sDarkenCount;

		private static Dictionary<uint, EventCreator> mEventArgsConstructors;

		private static Dictionary<Type, WindowCreator> mWindowConstructors;

		private static Dictionary<uint, ConstructorInfo> mCustomControlConstructorRegistry;

		private static Dictionary<uint, WindowEventData> mEventRegistry;

		private static Resolution mRestoreRes;

		private static bool mRestoreFullScreen;

		private static bool mRollbackRes;

		private static bool mIsTogglingFullScreen;

		private static Tooltip mCurrentWindowBaseTooltip;

		private static uint mCurrentWindowBaseTooltipWinHandle;

		private static bool mIsModal;

		private static uint mTaskCount;

		private static bool DisableDisposeOnDetatch;

		private static WindowBase[] mModalStack;

		private static int mModalStackPtr;

		public static Rect ScreenArea
		{
			get
			{
				Window uITopWindow = GetUITopWindow();
				if (uITopWindow != null)
				{
					return uITopWindow.Area;
				}
				return default(Rect);
			}
		}

		public static uint TaskCount
		{
			get
			{
				return mTaskCount;
			}
			set
			{
				mTaskCount = value;
			}
		}

		internal static bool IsRunningDesigner
		{
			get
			{
				return InitUIManagerTask.sIsRunningUTFDesigner;
			}
		}

		internal static object DragData
		{
			get
			{
				if (sDragDrop != null)
				{
					return sDragDrop.DragData;
				}
				return null;
			}
		}

		internal static bool DragDropResult
		{
			set
			{
				if (sDragDrop != null)
				{
					sDragDrop.DragResult = value;
				}
			}
		}

		public static event LocaleChangedCallback LocaleChanged;

		public static event NewContentInstalledCallback NewContentInstalled;

		public static event NewHotInstallInteractionTuningDataCallback NewHotInstallTuningInteractionData;

		public static event NewHotInstallStoreBuffCallback NewHotInstallStoreBuffData;

		public static event NewHotInstallStoreSkillsCallback NewHotInstallStoreSkillsData;

		public static event NewHotInstallStoreTraitsCallback NewHotInstallStoreTraitsData;

		public static event NewHotInstallStoreDreamsAndPromisesCallback NewHotInstallStoreDreamAndPromisesData;

		public static event NewHotInstallStoreSetObjectsCallback NewHotInstallStoreSetObjectsData;

		public static event NewHotInstallInsectsDataCallback NewHotInstallInsectsData;

		public static event NewHotInstallStoreIngredientsDataCallback NewHotInstallStoreIngredientsData;

		public static event NewHotInstallStoreRecipeMasterListDataCallback NewHotInstallStoreRecipeMasterListData;

		public static event NewHotInstallStorePlantsDataCallback NewHotInstallStorePlantsData;

		public static event NewHotInstallStoreTextBlobCallback NewHotInstallStoreTextBlob;

		public static event NewHotInstallDynamicChallengeCallback NewHotInstallDynamicChallenge;

		public static bool IsCustomControl(WindowBase win)
		{
			if (win != null)
			{
				return GetCustomControlID(win) != 0;
			}
			return false;
		}

		public static void ClearEventRegistry()
		{
			if (mEventRegistry != null)
			{
				mEventRegistry.Clear();
			}
			if (mCustomControlInstanceDict != null)
			{
				mCustomControlInstanceDict.Clear();
			}
			if (mControlInstanceCache != null)
			{
				mControlInstanceCache.Clear();
			}
			if (mClassIDTypeMap != null)
			{
				mClassIDTypeMap.Clear();
			}
			if (mInstancePools != null)
			{
				mInstancePools.Clear();
			}
			if (mCustomControlConstructorRegistry != null)
			{
				foreach (uint key in mCustomControlConstructorRegistry.Keys)
				{
					gUIMgr.RegisterCustomControlFactory(key, false);
				}
				mCustomControlConstructorRegistry.Clear();
			}
			SetCurrentWindowBaseTooltip(null, uint.MaxValue);
			gUIMgr.SetUICallbacks(null, null, null, null, null, null, null);
		}

		public static Layout LoadLayout(ResourceKey resKey)
		{
			return new Layout(gUIMgr.LoadLayout(resKey));
		}

		public static Layout LoadLayoutAndAddToWindow(ResourceKey resKey, WindowBase parentWin)
		{
			return new Layout(gUIMgr.LoadLayoutAndAddToWindow(resKey, parentWin.WinHandle));
		}

		public static Layout LoadLayoutAndAddToWindow(ResourceKey resKey, UICategory category)
		{
			return new Layout(gUIMgr.LoadLayoutAndAddToWindowByID(resKey, (uint)category));
		}

		public static UIImage LoadUIImage(ResourceKey resKey)
		{
			UIImage result = null;
			if (resKey != ResourceKey.kInvalidResourceKey)
			{
				uint num = gUIMgr.LoadUIImage(resKey);
				if (num != 0)
				{
					result = new UIImage(num);
				}
			}
			return result;
		}

		public static UIHitMask LoadUIHitMask(ResourceKey resKey)
		{
			uint num = gUIMgr.LoadUIHitMask(resKey);
			if (num == 0)
			{
				return null;
			}
			return new UIHitMask(num);
		}

		public static UIImage CaptureSceneAsImage(PaintingStyle style, uint x, uint y, uint width, uint height, uint skill)
		{
			uint num = gUIMgr.CaptureSceneAsImage((uint)style, x, y, width, height, skill);
			if (num == 0)
			{
				return null;
			}
			return new UIImage(num);
		}

		public static void AddToTopWindow(WindowBase win, UICategory category)
		{
			gUIMgr.AddToTopWindow(win.WinHandle, (uint)category);
		}

		public static void RemoveFromTopWindow(WindowBase win, UICategory category)
		{
			gUIMgr.RemoveFromTopWindow(win.WinHandle, (uint)category);
		}

		public static Window GetMainWindow()
		{
			return WrapperFromHandle(gUIMgr.GetMainWindow()) as Window;
		}

		public static SceneMgrWindow GetSceneWindow()
		{
			return WrapperFromHandle(gUIMgr.GetChildByID(GetMainWindow().WinHandle, 55256203u, false)) as SceneMgrWindow;
		}

		public static Window GetUITopWindow()
		{
			return WrapperFromHandle(gUIMgr.GetChildByID(GetMainWindow().WinHandle, 57857280u, false)) as Window;
		}

		public static void DarkenBackground(bool darken)
		{
			DarkenBackground(darken, false);
		}

		public static void DarkenBackground(bool darken, bool force)
		{
			if (sDarkenBackground == null)
			{
				ResourceKey resKey = ResourceKey.CreateUILayoutKey("DarkenBackground", 0u);
				sDarkenBackground = LoadLayoutAndAddToWindow(resKey, UICategory.Dialogs).GetWindowByExportID(4660) as Window;
				sDarkenFillColor = sDarkenBackground.FillColor;
			}
			if (!(sDarkenBackground != null))
			{
				return;
			}
			if (darken)
			{
				sDarkenCount++;
			}
			else if (sDarkenCount != 0)
			{
				darken = true;
				sDarkenCount--;
				if (force)
				{
					sDarkenCount = 0u;
				}
				if (sDarkenCount == 0)
				{
					darken = false;
				}
			}
			sDarkenBackground.Visible = darken;
			if (darken)
			{
				sDarkenBackground.FillColor = sDarkenFillColor;
				sDarkenBackground.MoveToBack();
			}
		}

		public static void BlackBackground(bool set)
		{
			if (sDarkenBackground == null)
			{
				ResourceKey resKey = ResourceKey.CreateUILayoutKey("DarkenBackground", 0u);
				sDarkenBackground = LoadLayoutAndAddToWindow(resKey, UICategory.Dialogs).GetWindowByExportID(4660) as Window;
				sDarkenFillColor = sDarkenBackground.FillColor;
			}
			if (sDarkenBackground != null)
			{
				sDarkenBackground.Visible = set;
				if (set)
				{
					sDarkenBackground.FillColor = new Color(4278190080u);
					sDarkenBackground.MoveToFront();
				}
			}
		}

		public static void WinAttachToObj(WindowBase window, ObjectGuid scriptHandle, Vector3 effect3DOffset, Vector2 effect2DOffset, bool mapTag, bool simThread, bool stickToScreenBounds)
		{
			World.WinAttachToObj(window.WinHandle, scriptHandle, effect3DOffset, effect2DOffset, mapTag, simThread, stickToScreenBounds);
		}

		public static void WinAttachToObj(WindowBase window, ObjectGuid scriptHandle, Vector3 effectOffset)
		{
			World.WinAttachToObj(window.WinHandle, scriptHandle, effectOffset, new Vector2(0f, 0f), false, false, false);
		}

		public static void WinDetachFromObj(WindowBase window, bool simThread, bool mapTag)
		{
			World.WinDetachFromObj(window.WinHandle, simThread, mapTag);
		}

		public static void WinDetachFromObj(WindowBase window)
		{
			if (window != null)
			{
				World.WinDetachFromObj(window.WinHandle, false, false);
			}
		}

		public static void WinAttachToWorldPosition(WindowBase window, Vector3 worldPos, Vector2 effect2DOffset, bool mapTag, bool simThread, bool stickToScreenBounds)
		{
			World.WinAttachToWorldPosition(window.WinHandle, worldPos, effect2DOffset, mapTag, simThread, stickToScreenBounds, false);
		}

		public static void WinAttachToWorldPosition(WindowBase window, Vector3 worldPos)
		{
			World.WinAttachToWorldPosition(window.WinHandle, worldPos, new Vector2(0f, 0f), false, false, false, false);
		}

		public static void WinAttachToWorldPosition(WindowBase window, Vector3 worldPos, bool round)
		{
			World.WinAttachToWorldPosition(window.WinHandle, worldPos, new Vector2(0f, 0f), false, false, false, round);
		}

		public static void WinAttachToWorldPosition(WindowBase window, Vector3 worldPos, Vector2 effect2DOffset, bool stickToScreenBounds, bool round)
		{
			World.WinAttachToWorldPosition(window.WinHandle, worldPos, effect2DOffset, false, false, stickToScreenBounds, round);
		}

		public static void WinDetachFromWorldPosition(WindowBase window, bool simThread, bool mapTag)
		{
			World.WinDetachFromWorldPosition(window.WinHandle, simThread, mapTag);
		}

		public static void WinDetachFromWorldPosition(WindowBase window)
		{
			World.WinDetachFromWorldPosition(window.WinHandle, false, false);
		}

		public static void SetMapTagStickToScreenBounds(WindowBase window, bool stickToScreenBounds)
		{
			World.SetMapTagStickToScreenBounds(window.WinHandle, stickToScreenBounds);
		}

		internal static void ForceMaptagTick(MapTagWin win)
		{
			World.ForceMaptagTick(win.WinHandle);
		}

		public static void WinAttachToCycle(WindowBase window, float secondsPerFrame)
		{
			gUIMgr.WinAttachToCycle(window.WinHandle, secondsPerFrame);
		}

		public static void WinDetachFromCycle(WindowBase window)
		{
			gUIMgr.WinDetachFromCycle(window.WinHandle);
		}

		public static WindowBase GetFocus(InputContext context)
		{
			return WrapperFromHandle(gUIMgr.GetFocus((uint)context));
		}

		public static void SetFocus(InputContext context, WindowBase newFocus)
		{
			gUIMgr.SetFocus((uint)context, (newFocus != null) ? newFocus.WinHandle : 0u);
		}

		public static WindowBase GetCaptureTarget(InputContext context)
		{
			return WrapperFromHandle(gUIMgr.GetCaptureTarget((uint)context));
		}

		public static void SetCaptureTarget(InputContext context, WindowBase newCapture)
		{
			gUIMgr.SetCaptureTarget((uint)context, newCapture.WinHandle, false);
		}

		public static void SetCaptureTarget(InputContext context, WindowBase newCapture, bool captureOnlyMouseButtons)
		{
			gUIMgr.SetCaptureTarget((uint)context, newCapture.WinHandle, captureOnlyMouseButtons);
		}

		public static void ReleaseCapture(InputContext context, WindowBase oldCapture)
		{
			gUIMgr.ReleaseCapture((uint)context, oldCapture.WinHandle);
		}

		public static Vector2 GetCursorPosition()
		{
			return gUIMgr.GetCursorPosition();
		}

		public static void SetCursorPosition(Vector2 pos)
		{
			gUIMgr.SetCursorPosition(pos);
		}

		public static void FreezeMouse(bool freeze)
		{
			gUIMgr.FreezeMouse(freeze);
		}

		public static WindowBase GetWindowFromPoint(Vector2 pos)
		{
			return WrapperFromHandle(gUIMgr.GetWindowFromPoint(pos));
		}

		public static void SetOverrideCursor(uint cursorID)
		{
			gUIMgr.SetOverrideCursor(cursorID);
		}

		public static void RegisterWindowCursor(uint cursorID, WindowBase win, Vector2 pickPoint)
		{
			gUIMgr.RegisterWindowCursor(cursorID, win.WinHandle, pickPoint, true);
		}

		public static WindowBase GetWindowCursor(uint cursorID)
		{
			return WrapperFromHandle(gUIMgr.GetWindowCursor(cursorID));
		}

		public static void DeRegisterWindowCursor(uint cursorID)
		{
			gUIMgr.RegisterWindowCursor(cursorID, 0u, new Vector2(-1f, -1f), false);
		}

		public static bool BeginModal(WindowBase win)
		{
			bool flag = gUIMgr.BeginModal(win.WinHandle);
			if (flag)
			{
				mIsModal = true;
			}
			return flag;
		}

		public static bool EndModal(WindowBase win)
		{
			bool result = gUIMgr.EndModal(win.WinHandle);
			if (GetModalWindow() == null)
			{
				mIsModal = false;
			}
			return result;
		}

		public static bool IsModal(WindowBase win)
		{
			return gUIMgr.IsModal(win.WinHandle);
		}

		public static bool IsModal()
		{
			return mIsModal;
		}

		public static WindowBase GetModalWindow()
		{
			return WrapperFromHandle(gUIMgr.GetModalWindow());
		}

		public static void ChangeResolution(Resolution res, bool fullScreen)
		{
			gUIMgr.SetResolution(res.mWidth, res.mHeight, res.mRefresh, fullScreen);
		}

		public static void AcceptResolutionChange()
		{
			DeviceConfig.SaveOptions();
			mRollbackRes = false;
		}

		public static void ToggleFullScreen()
		{
			if (!mIsTogglingFullScreen)
			{
				mIsTogglingFullScreen = true;
				CommandSystem.ExecuteCommandString("fullscreen");
			}
		}

		private static void UIResolutionChangedCallback(uint oldWidth, uint oldHeight, uint oldRefresh, bool oldFullScreen, uint newWidth, uint newHeight, uint newRefresh, bool newFullScreen, uint newUIWidth, uint newUIHeight)
		{
			gUIMgr.UpdateResolution(newUIWidth, newUIHeight, newRefresh, newFullScreen);
			SceneMgrWindow sceneWindow = GetSceneWindow();
			if (sceneWindow != null)
			{
				sceneWindow.Area = new Rect(0f, 0f, newUIWidth, newUIHeight);
			}
			mRestoreRes = default(Resolution);
			mRestoreRes.mWidth = oldWidth;
			mRestoreRes.mHeight = oldHeight;
			mRestoreRes.mRefresh = oldRefresh;
			mRestoreFullScreen = oldFullScreen;
			if (!mRollbackRes)
			{
				Simulator.AddObject(new OneShotFunctionTask(RollbackDialogTask));
			}
			else
			{
				DeviceConfig.SaveOptions();
			}
			mRollbackRes = false;
		}

		private static void RollbackDialogTask()
		{
			if (!ResolutionRollback.Show())
			{
				mRollbackRes = true;
				ChangeResolution(mRestoreRes, mRestoreFullScreen);
			}
			else
			{
				AcceptResolutionChange();
			}
			mIsTogglingFullScreen = false;
		}

		public static void InitMapTagSystem(Vector2 default2DOffset, float outsideBounds, float radius, float pushForce, float collisionDamping, float mass, float pullDamping, float pullForce, float timeStep, float idealSeparation, Rect innerBorder, float minFadeDistance, float maxFadeDistance, uint maxFade)
		{
			gUIMgr.InitMapTagSystem(default2DOffset, outsideBounds, radius, pushForce, collisionDamping, mass, pullDamping, pullForce, timeStep, idealSeparation, innerBorder, minFadeDistance, maxFadeDistance, maxFade);
		}

		public static void UpdateMapTagCamera()
		{
			gUIMgr.UpdateMapTagCamera();
		}

		public static bool CullMapTagByPosition(Vector3 position)
		{
			return gUIMgr.CullMapTagByPosition(position);
		}

		public static void UpdateMapTags()
		{
			gUIMgr.UpdateMapTags();
		}

		public static void ShutdownMapTagSystem()
		{
			gUIMgr.ShutdownMapTagSystem();
		}

		public static bool ProcessEventCallback(uint winHandle, uint eventType, uint srcHandle, uint dstHandle, int arg1, int arg2, int arg3, float f1, float f2, float f3, float f4, ref bool result, string text)
		{
			try
			{
				return ProcessEvent(winHandle, eventType, srcHandle, dstHandle, arg1, arg2, arg3, f1, f2, f3, f4, ref result, text);
			}
			finally
			{
				if (winHandle != 0)
				{
					gUIMgr.DestroyWindow(winHandle);
				}
			}
		}

		public static bool ProcessEvent(uint winHandle, uint eventType, uint srcHandle, uint dstHandle, int arg1, int arg2, int arg3, float f1, float f2, float f3, float f4, ref bool result, string text)
		{
			return ProcessEvent(winHandle, eventType, (srcHandle != 0) ? WrapperFromHandle(srcHandle) : null, (dstHandle != 0) ? WrapperFromHandle(dstHandle) : null, arg1, ref arg2, arg3, f1, f2, f3, f4, ref result, text);
		}

		public static void UILocaleChangedCallback()
		{
			if (LocaleChanged != null)
			{
				LocaleChanged();
			}
		}

		public static void UINewContentInstalled(string message)
		{
			if (NewContentInstalled != null)
			{
				NewContentInstalled(message);
			}
		}

		public static void UINewHotInstallData(string textData)
		{
			if (string.IsNullOrEmpty(textData))
			{
				return;
			}
			string[] array = textData.Split('\n');
			if (array.Length <= 0)
			{
				return;
			}
			string[] array2 = array;
			foreach (string text in array2)
			{
				if (string.IsNullOrEmpty(text.Trim()))
				{
					continue;
				}
				string[] array3 = text.Split(',');
				if (array3.Length <= 1)
				{
					continue;
				}
				string text2 = array3[0];
				int result;
				if (!int.TryParse(text2.Trim(), out result))
				{
					continue;
				}
				List<ResourceKey> list = new List<ResourceKey>();
				for (int j = 1; j < array3.Length; j++)
				{
					string text3 = array3[j];
					if (!string.IsNullOrEmpty(text3.Trim()))
					{
						ResourceKey item = ResourceKey.FromString(text3);
						list.Add(item);
					}
				}
				switch ((LogicalDataGroup)result)
				{
				case LogicalDataGroup.kLogicalGroupTextBlob:
					if (list.Count > 0 && NewHotInstallStoreTextBlob != null)
					{
						NewHotInstallStoreTextBlob(list.ToArray());
					}
					break;
				case LogicalDataGroup.kLogicalGroupInteractionTuning:
					if (NewHotInstallTuningInteractionData != null)
					{
						NewHotInstallTuningInteractionData(list.ToArray());
					}
					break;
				case LogicalDataGroup.kLogicalGroupSpreadSheetData:
				{
					List<ResourceKey> list2 = new List<ResourceKey>();
					List<ResourceKey> list3 = new List<ResourceKey>();
					List<ResourceKey> list4 = new List<ResourceKey>();
					List<ResourceKey> list5 = new List<ResourceKey>();
					List<ResourceKey> list6 = new List<ResourceKey>();
					List<ResourceKey> list7 = new List<ResourceKey>();
					List<ResourceKey> list8 = new List<ResourceKey>();
					List<ResourceKey> list9 = new List<ResourceKey>();
					List<ResourceKey> list10 = new List<ResourceKey>();
					foreach (ResourceKey item2 in list)
					{
						switch (item2.TypeId)
						{
						case 3711050663u:
							list2.Add(item2);
							break;
						case 2832567269u:
							list3.Add(item2);
							break;
						case 3843051616u:
							list4.Add(item2);
							break;
						case 3162301119u:
							list5.Add(item2);
							break;
						case 100969434u:
							list5.Add(item2);
							break;
						case 3843051617u:
							list6.Add(item2);
							break;
						case 3843051618u:
							list7.Add(item2);
							break;
						case 3843051619u:
							list7.Add(item2);
							break;
						case 209652431u:
							list7.Add(item2);
							break;
						case 3843051620u:
							list7.Add(item2);
							break;
						case 3843051622u:
							list8.Add(item2);
							break;
						case 3843051623u:
							list9.Add(item2);
							break;
						case 3843051624u:
							list10.Add(item2);
							break;
						}
					}
					if (list2.Count > 0 && NewHotInstallStoreBuffData != null)
					{
						NewHotInstallStoreBuffData(list2.ToArray());
					}
					if (list3.Count > 0 && NewHotInstallStoreSkillsData != null)
					{
						NewHotInstallStoreSkillsData(list3.ToArray());
					}
					if (list4.Count > 0 && NewHotInstallStoreTraitsData != null)
					{
						NewHotInstallStoreTraitsData(list4.ToArray());
					}
					if (list5.Count > 0 && NewHotInstallStoreDreamAndPromisesData != null)
					{
						NewHotInstallStoreDreamAndPromisesData(list5.ToArray());
					}
					if (list6.Count > 0 && NewHotInstallStoreSetObjectsData != null)
					{
						NewHotInstallStoreSetObjectsData(list6.ToArray());
					}
					if (list7.Count > 0 && NewHotInstallInsectsData != null)
					{
						NewHotInstallInsectsData(list7.ToArray());
					}
					if (list8.Count > 0 && NewHotInstallStoreIngredientsData != null)
					{
						NewHotInstallStoreIngredientsData(list8.ToArray());
					}
					if (list9.Count > 0 && NewHotInstallStoreRecipeMasterListData != null)
					{
						NewHotInstallStoreRecipeMasterListData(list9.ToArray());
					}
					if (list10.Count > 0 && NewHotInstallStorePlantsData != null)
					{
						NewHotInstallStorePlantsData(list10.ToArray());
					}
					break;
				}
				case LogicalDataGroup.kLogicalGroupDynamicChallenge:
					if (list.Count > 0 && NewHotInstallDynamicChallenge != null)
					{
						NewHotInstallDynamicChallenge(list.ToArray());
					}
					break;
				}
			}
		}

		public static void UIInGameStoreMessageCallback(int messageId, string text)
		{
			InGameBrowser.InGameStoreMessageHandler(messageId, text);
		}

		static UIManager()
		{
			kMouseDragDistanceSquared = 50f;
			mCustomControlInstanceDict = new Dictionary<uint, WindowBase>();
			mTagRegistry = new Dictionary<WindowBase, object>();
			mCreateTooltipCallbackRegistry = new Dictionary<WindowBase, WindowBase.CreateTooltipCallback>();
			mClassIDTypeMap = new Dictionary<uint, Type>();
			mInstancePools = new Dictionary<Type, Stack<WindowBase>>();
			gUIMgr = null;
			sDragDrop = null;
			sbPreShutdown = false;
			sDarkenBackground = null;
			sDarkenCount = 0u;
			mEventArgsConstructors = new Dictionary<uint, EventCreator>();
			mWindowConstructors = new Dictionary<Type, WindowCreator>();
			mCustomControlConstructorRegistry = new Dictionary<uint, ConstructorInfo>();
			mRollbackRes = false;
			mIsTogglingFullScreen = false;
			mIsModal = false;
			mTaskCount = 0u;
			mModalStack = new WindowBase[8];
			mModalStackPtr = 1;
			gUIMgr = (IUIManager)AppDomain.CurrentDomain.GetData("UIManager");
			bool flag = !InitUIManagerTask.sIsRunningUTFDesigner;
			gUIMgr.RegisterShutdownCallback(Shutdown);
			mUIEventCallbackDelegate = ProcessEventCallback;
			mUILocaleChangedCallbackDelegate = UILocaleChangedCallback;
			mUIResolutionChangedCallbackDelegate = UIResolutionChangedCallback;
			mUIWindowShutdownCallbackDelegate = UIWindowShutdownCallback;
			mUINewContentInstalledDelegate = UINewContentInstalled;
			mUIInGameStoreDelegate = UIInGameStoreMessageCallback;
			mUINewHotInstallDataCallback = UINewHotInstallData;
			gUIMgr.SetUICallbacks(mUIEventCallbackDelegate, mUILocaleChangedCallbackDelegate, mUIResolutionChangedCallbackDelegate, mUIWindowShutdownCallbackDelegate, mUINewContentInstalledDelegate, mUIInGameStoreDelegate, mUINewHotInstallDataCallback);
			mControlInstanceCache = new Cache<uint, WindowBase>(100);
			mControlInstanceCache.CacheEntryErased += OnControlCacheEntryErased;
			InitInstancePools();
			mEventRegistry = new Dictionary<uint, WindowEventData>();
			LoadCustomControls();
			if (flag)
			{
				gUIMgr.InitUIHierarchy();
				gUIMgr.InitUserToolHelper();
				Simulator.AddObject(new TooltipManager());
				Simulator.AddObject(new FeedbackBalloonManager());
			}
		}

		public static void ForceStaticConstructionForUTFDesigner()
		{
		}

		public static void Shutdown()
		{
			ClearEventRegistry();
		}

		private static void OnInternalWindowShutdown(WindowBase sender, UIEventArgs eventArgs)
		{
			mTagRegistry.Remove(sender);
			mCreateTooltipCallbackRegistry.Remove(sender);
		}

		internal static void RegisterCustomControlDelegates(WindowBase window, uint propID, ushort typeID, Delegate getDelegate, Delegate setDelegate)
		{
			if (IsCustomControl(window))
			{
				gUIMgr.RegisterCustomControlDelegates(window.WinHandle, propID, typeID, getDelegate, setDelegate);
			}
		}

		private static void LoadCustomControls()
		{
			XmlDocument xmlDocument = Simulator.LoadXML("CustomControls");
			if (xmlDocument == null)
			{
				return;
			}
			XmlNodeList elementsByTagName = xmlDocument.GetElementsByTagName("CustomControls");
			foreach (XmlElement item in elementsByTagName)
			{
				XmlNodeList elementsByTagName2 = item.GetElementsByTagName("CustomControl");
				foreach (XmlElement item2 in elementsByTagName2)
				{
					string value = item2.Attributes.GetNamedItem("typeName").Value;
					Type type = null;
					uint num = 0u;
					string text = null;
					try
					{
						type = Type.GetType(value, false);
						text = item2.Attributes.GetNamedItem("typeID").Value;
						num = Convert.ToUInt32(text.Trim(), 16);
					}
					catch (Exception)
					{
						continue;
					}
					if (type != null && num != 0 && type.GetConstructors().Length > 0)
					{
						ConstructorInfo constructor = type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[1] { typeof(uint) }, null);
						if (constructor != null)
						{
							mCustomControlConstructorRegistry.Add(num, constructor);
							gUIMgr.RegisterCustomControlFactory(num, true);
						}
					}
				}
			}
			CustomControlPreLoad = (UIEventHandler<UIEventArgs>)Delegate.Combine(CustomControlPreLoad, new UIEventHandler<UIEventArgs>(OnCustomControlPreLoad));
			CustomControlLoad = (UIEventHandler<UIEventArgs>)Delegate.Combine(CustomControlLoad, new UIEventHandler<UIEventArgs>(OnCustomControlLoad));
			Window mainWindow = GetMainWindow();
			RegisterEvent(mainWindow, 57251813u, CustomControlPreLoad);
			RegisterEvent(mainWindow, 57251814u, CustomControlLoad);
		}

		private static void InitTestBeds()
		{
			ColorPickerDialog.InitClass();
			EditTownController.InitClass();
		}

		private static void OnCustomControlPreLoad(WindowBase sender, UIEventArgs args)
		{
			if (IsCustomControl(args.SourceWindow))
			{
				args.SourceWindow.RegisterCustomDelegates();
				if (IsRunningDesigner)
				{
					args.SourceWindow.InitCalled = false;
				}
			}
		}

		private static void OnCustomControlLoad(WindowBase sender, UIEventArgs args)
		{
			if (IsCustomControl(args.SourceWindow) && !args.SourceWindow.InitCalled)
			{
				args.SourceWindow.PreInit();
				args.SourceWindow.Attach += OnCustomAttach;
				if (!args.SourceWindow.InitCalled && gUIMgr.IsWindowAttached(args.SourceWindow.WinHandle))
				{
					OnCustomAttach(sender, args);
				}
				args.SourceWindow.Detach += OnCustomDetach;
			}
		}

		private static void OnCustomAttach(WindowBase sender, UIEventArgs args)
		{
			if (IsCustomControl(args.SourceWindow) && !args.SourceWindow.InitCalled)
			{
				args.SourceWindow.Init();
				args.SourceWindow.InitCalled = true;
			}
		}

		public static void Reparent(WindowBase child, WindowBase newParent, bool preserveArea)
		{
			WindowBase parent = child.Parent;
			if (parent == null)
			{
				if (!(newParent == null))
				{
					newParent.AddChild(child);
				}
				return;
			}
			if (newParent == null)
			{
				parent.RemoveChild(child);
				return;
			}
			try
			{
				DisableDisposeOnDetatch = true;
				Rect area = (preserveArea ? child.Area : Rect.Empty);
				parent.RemoveChild(child);
				newParent.AddChild(child);
				if (preserveArea)
				{
					child.Area = area;
				}
			}
			finally
			{
				DisableDisposeOnDetatch = false;
			}
		}

		private static void OnCustomDetach(WindowBase sender, UIEventArgs args)
		{
			if (!DisableDisposeOnDetatch && args.SourceWindow.DisposeOnDetach && IsCustomControl(args.SourceWindow) && mCustomControlInstanceDict.Remove(args.SourceWindow.WinHandle))
			{
				DeRegisterAllEvents(args.SourceWindow);
				if (!IsRunningDesigner)
				{
					args.SourceWindow.Dispose();
				}
			}
		}

		private static void OnWinDetach(WindowBase sender, UIEventArgs args)
		{
			if (!DisableDisposeOnDetatch && mControlInstanceCache.ContainsKey(args.SourceWindow.WinHandle))
			{
				mControlInstanceCache.Remove(args.SourceWindow.WinHandle);
				DeRegisterAllEvents(args.SourceWindow);
			}
		}

		private static void UIWindowShutdownCallback(uint winHandle)
		{
			if (mEventRegistry.ContainsKey(winHandle))
			{
				mEventRegistry.Remove(winHandle);
			}
		}

		private static bool IsPoolableType(Type type)
		{
			return type.IsSubclassOf(typeof(WindowBase));
		}

		private static void OnControlCacheEntryErased(uint key, WindowBase value)
		{
			value.Detach -= OnWinDetach;
		}

		private static WindowBase RetrieveWindowInstance(uint winHandle, Type type)
		{
			WindowBase value = null;
			mControlInstanceCache.TryGetValue(winHandle, out value);
			if (value == null && IsPoolableType(type))
			{
				Stack<WindowBase> value2 = null;
				mInstancePools.TryGetValue(type, out value2);
				if (value2 != null)
				{
					while (true)
					{
						if (value2.Count > 0)
						{
							value = value2.Pop();
							if (!(value == null))
							{
								value.Revive(winHandle);
								break;
							}
							continue;
						}
						WindowCreator value3;
						if (!mWindowConstructors.TryGetValue(type, out value3))
						{
							MethodInfo method = type.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic, null, new Type[1] { typeof(uint) }, null);
							value3 = (WindowCreator)Delegate.CreateDelegate(typeof(WindowCreator), method);
							mWindowConstructors.Add(type, value3);
						}
						value = value3(winHandle);
						break;
					}
					if (value != null)
					{
						mControlInstanceCache.Add(winHandle, value);
						value.Detach += OnWinDetach;
					}
				}
			}
			else
			{
				DestroyWindow(value);
			}
			return value;
		}

		internal static void InitInstancePools()
		{
			mClassIDTypeMap.Add(1321318616u, typeof(Window));
			mClassIDTypeMap.Add(4008698563u, typeof(Button));
			mClassIDTypeMap.Add(1863709979u, typeof(Text));
			mClassIDTypeMap.Add(1866642672u, typeof(TextEdit));
			mClassIDTypeMap.Add(2398322029u, typeof(Scrollbar));
			mClassIDTypeMap.Add(252414835u, typeof(Dialog));
			mClassIDTypeMap.Add(1865951275u, typeof(MessageDialog));
			mClassIDTypeMap.Add(788577715u, typeof(Slider));
			mClassIDTypeMap.Add(1325808563u, typeof(Spinner));
			mClassIDTypeMap.Add(2941594699u, typeof(ComboBox));
			mClassIDTypeMap.Add(1864309414u, typeof(Grid));
			mClassIDTypeMap.Add(60170003u, typeof(SceneMgrWindow));
			mInstancePools.Add(typeof(Window), new Stack<WindowBase>());
			mInstancePools.Add(typeof(Button), new Stack<WindowBase>());
			mInstancePools.Add(typeof(Text), new Stack<WindowBase>());
			mInstancePools.Add(typeof(TextEdit), new Stack<WindowBase>());
			mInstancePools.Add(typeof(Scrollbar), new Stack<WindowBase>());
			mInstancePools.Add(typeof(Dialog), new Stack<WindowBase>());
			mInstancePools.Add(typeof(MessageDialog), new Stack<WindowBase>());
			mInstancePools.Add(typeof(Slider), new Stack<WindowBase>());
			mInstancePools.Add(typeof(Spinner), new Stack<WindowBase>());
			mInstancePools.Add(typeof(ComboBox), new Stack<WindowBase>());
			mInstancePools.Add(typeof(Grid), new Stack<WindowBase>());
			mInstancePools.Add(typeof(SceneMgrWindow), new Stack<WindowBase>());
		}

		internal static object GetWindowTag(WindowBase win)
		{
			object value = null;
			mTagRegistry.TryGetValue(win, out value);
			return value;
		}

		internal static void SetWindowTag(WindowBase win, object tag)
		{
			if (tag != null)
			{
				if (!mTagRegistry.ContainsKey(win) && !mCreateTooltipCallbackRegistry.ContainsKey(win))
				{
					win.InternalWindowShutdown += OnInternalWindowShutdown;
				}
				mTagRegistry[win] = tag;
			}
			else
			{
				mTagRegistry.Remove(win);
				if (!mCreateTooltipCallbackRegistry.ContainsKey(win))
				{
					win.InternalWindowShutdown -= OnInternalWindowShutdown;
				}
			}
		}

		internal static WindowBase.CreateTooltipCallback GetCreateTooltipCallback(WindowBase win)
		{
			WindowBase.CreateTooltipCallback value = null;
			mCreateTooltipCallbackRegistry.TryGetValue(win, out value);
			return value;
		}

		internal static void SetCreateTooltipCallback(WindowBase win, WindowBase.CreateTooltipCallback function)
		{
			if (function != null)
			{
				if (!mTagRegistry.ContainsKey(win) && !mCreateTooltipCallbackRegistry.ContainsKey(win))
				{
					win.InternalWindowShutdown += OnInternalWindowShutdown;
				}
				mCreateTooltipCallbackRegistry[win] = function;
			}
			else
			{
				mCreateTooltipCallbackRegistry.Remove(win);
				if (!mTagRegistry.ContainsKey(win))
				{
					win.InternalWindowShutdown -= OnInternalWindowShutdown;
				}
			}
		}

		internal static void SetCurrentWindowBaseTooltip(Tooltip tooltip, uint winHandle)
		{
			mCurrentWindowBaseTooltip = tooltip;
			mCurrentWindowBaseTooltipWinHandle = winHandle;
		}

		internal static Tooltip GetCurrentWindowBaseTooltip(uint winHandle)
		{
			if (mCurrentWindowBaseTooltipWinHandle == winHandle)
			{
				return mCurrentWindowBaseTooltip;
			}
			return null;
		}

		internal static void StartDragDrop(WindowBase win, object data, uint validCursorID, uint invalidCursorID, bool dragRelease)
		{
			if (sbPreShutdown || sDragDrop == null)
			{
				sbPreShutdown = false;
				sDragDrop = new DragDrop(win, data);
				Simulator.AddObject(sDragDrop);
				sDragDrop.StartDrag(validCursorID, invalidCursorID, dragRelease);
			}
		}

		internal static void StartDragDrop(WindowBase win, object data, uint validCursorID, uint invalidCursorID)
		{
			StartDragDrop(win, data, validCursorID, invalidCursorID, true);
		}

		internal static void CancelDragDrop(WindowBase win)
		{
			if (sDragDrop != null)
			{
				sDragDrop.ForceEndDrag(win);
			}
		}

		public static void CancelAnyDragDrop()
		{
			if (sDragDrop != null)
			{
				sDragDrop.ForceEndDrag();
			}
		}

		public static void CancelAnyDragDropNow()
		{
			if (sDragDrop != null)
			{
				sDragDrop.ForceEndDrag();
				sDragDrop.Simulate();
			}
		}

		internal static void PreShutdownDragDrop()
		{
			sbPreShutdown = true;
		}

		internal static void ShutdownDragDrop()
		{
			if (sbPreShutdown)
			{
				sDragDrop = null;
				sbPreShutdown = false;
			}
		}

		internal static void DestroyLayout(Layout layout)
		{
			gUIMgr.DestroyLayout(layout.LayoutHandle);
		}

		internal static void ShutdownLayout(Layout layout)
		{
			gUIMgr.ShutdownLayout(layout.LayoutHandle);
		}

		public static void ToggleDebugLayoutNamesVisible()
		{
			gUIMgr.ToggleDebugLayoutNamesVisible();
		}

		internal static void DestroyDrawable(DrawableBase drawable)
		{
			gUIMgr.DestroyDrawable(drawable.DrawableHandle);
		}

		internal static void DestroyUIImage(UIImage image)
		{
			gUIMgr.DestroyUIImage(image.UIImageHandle);
		}

		internal static void DestroyUIHitMask(UIHitMask hitMask)
		{
			gUIMgr.DestroyUIHitMask(hitMask.UIHitMaskHandle);
		}

		public static UIImage GetThumbnailImage(ThumbnailKey key)
		{
			uint thumbnailImage = gUIMgr.GetThumbnailImage(key, 0u);
			if (thumbnailImage == 0)
			{
				return null;
			}
			return new UIImage(thumbnailImage);
		}

		public static UIImage GetThumbnailImage(ThumbnailKey key, UIImage placeholder)
		{
			if (placeholder != null)
			{
				uint thumbnailImage = gUIMgr.GetThumbnailImage(key, placeholder.UIImageHandle);
				if (thumbnailImage == 0)
				{
					return null;
				}
				return new UIImage(thumbnailImage);
			}
			return GetThumbnailImage(key);
		}

		public static UIImage GetCASThumbnailImage(ThumbnailKey key)
		{
			uint cASThumbnailImage = gUIMgr.GetCASThumbnailImage(key);
			if (cASThumbnailImage == 0)
			{
				return null;
			}
			return new UIImage(cASThumbnailImage);
		}

		internal static bool ReturnToPool(WindowBase win)
		{
			Stack<WindowBase> value = null;
			if (mInstancePools != null)
			{
				mInstancePools.TryGetValue(win.GetType(), out value);
				if (value != null && win.Disposed)
				{
					value.Push(win);
					return true;
				}
			}
			return false;
		}

		internal static WindowBase WrapperFromHandle(uint winHandle)
		{
			uint customControlID = gUIMgr.GetCustomControlID(winHandle);
			if (customControlID == 0)
			{
				Type value;
				if (mClassIDTypeMap.TryGetValue(gUIMgr.GetClassID(winHandle), out value))
				{
					return RetrieveWindowInstance(winHandle, value);
				}
				gUIMgr.DestroyWindow(winHandle);
				return null;
			}
			WindowBase value2 = null;
			mCustomControlInstanceDict.TryGetValue(winHandle, out value2);
			if (value2 == null)
			{
				ConstructorInfo value3;
				if (mCustomControlConstructorRegistry.TryGetValue(customControlID, out value3))
				{
					WindowBase windowBase = value3.Invoke(new object[1] { winHandle }) as WindowBase;
					if (windowBase != null)
					{
						mCustomControlInstanceDict.Add(windowBase.WinHandle, windowBase);
						return windowBase;
					}
				}
				WindowBase windowBase2 = null;
				switch (gUIMgr.GetClassID(winHandle))
				{
				case 61489448u:
					windowBase2 = new Window(winHandle);
					break;
				case 61489464u:
					windowBase2 = new Button(winHandle);
					break;
				case 61489480u:
					windowBase2 = new Dialog(winHandle);
					break;
				}
				if (windowBase2 != null)
				{
					mCustomControlInstanceDict.Add(windowBase2.WinHandle, windowBase2);
				}
				return windowBase2;
			}
			DestroyWindow(value2);
			return value2;
		}

		internal static uint GetInstanceID(WindowBase win)
		{
			return gUIMgr.GetInstanceID(win.WinHandle);
		}

		internal static uint GetCustomControlID(WindowBase win)
		{
			if (!(win != null))
			{
				return 0u;
			}
			return gUIMgr.GetCustomControlID(win.WinHandle);
		}

		internal static bool IsCustomProxyControl(WindowBase win)
		{
			if (!(win != null))
			{
				return false;
			}
			return gUIMgr.IsCustomProxyControl(win.WinHandle);
		}

		internal static WindowBase GetWindowByExportID(Layout layout, int exportID)
		{
			return WrapperFromHandle(gUIMgr.GetWindowByExportID(layout.LayoutHandle, exportID));
		}

		internal static WindowBase GetParentWindow(WindowBase child)
		{
			return WrapperFromHandle(gUIMgr.GetParentWindow(child.WinHandle));
		}

		internal static WindowBase GetChildByID(WindowBase parent, uint id, bool recursive)
		{
			return WrapperFromHandle(gUIMgr.GetChildByID(parent.WinHandle, id, recursive));
		}

		internal static WindowBase GetChildByIndex(WindowBase parent, uint index)
		{
			uint childByIndex = gUIMgr.GetChildByIndex(parent.WinHandle, index);
			if (childByIndex != 0)
			{
				return WrapperFromHandle(childByIndex);
			}
			return null;
		}

		internal static void DestroyWindow(WindowBase win)
		{
			gUIMgr.DestroyWindow(win.WinHandle);
		}

		internal static void AddChild(WindowBase parentWin, WindowBase childWin)
		{
			gUIMgr.AddChild(parentWin.WinHandle, childWin.WinHandle);
		}

		internal static void RemoveChild(WindowBase parentWin, WindowBase childWin)
		{
			gUIMgr.RemoveChild(parentWin.WinHandle, childWin.WinHandle);
		}

		internal static void DestroyAllChildren(WindowBase parentWin)
		{
			gUIMgr.DestroyAllChildren(parentWin.WinHandle);
		}

		internal static void MoveDrawOrder(WindowBase win, bool front)
		{
			gUIMgr.MoveDrawOrder(win.WinHandle, front);
		}

		internal static Vector2 WindowScreenTransform(WindowBase win, Vector2 inPos, bool winToScreen)
		{
			return gUIMgr.WindowScreenTransform(win.WinHandle, inPos, winToScreen);
		}

		internal static Rect GetPhysicalArea(WindowBase win)
		{
			return gUIMgr.GetPhysicalArea(win.WinHandle);
		}

		internal static void Invalidate(WindowBase win)
		{
			gUIMgr.Invalidate(win.WinHandle);
		}

		internal static void InvalidateCursor(WindowBase win)
		{
			gUIMgr.InvalidateCursor(win.WinHandle);
		}

		internal static bool ProcessEvent(uint winHandle, uint eventType, WindowBase srcWin, WindowBase dstWin, int arg1, ref int arg2, int arg3, float f1, float f2, float f3, float f4, ref bool result, string text)
		{
			WindowEventData value;
			if (!mEventRegistry.TryGetValue(winHandle, out value))
			{
				return false;
			}
			WindowBase window = value.Window;
			UIEventHandlerGlueBase value2;
			if (!value.EventTypesAndCallbacks.TryGetValue(eventType, out value2))
			{
				return false;
			}
			EventCreator value3;
			if (!mEventArgsConstructors.TryGetValue(eventType, out value3))
			{
				MethodInfo method = value2.EventArgsType.GetMethod("Create", BindingFlags.Static | BindingFlags.Public);
				value3 = (EventCreator)Delegate.CreateDelegate(typeof(EventCreator), method);
				mEventArgsConstructors.Add(eventType, value3);
			}
			if (value3 != null)
			{
				UIEventArgs e = value3();
				e.Init(eventType, srcWin, dstWin, arg1, arg2, arg3, f1, f2, f3, f4, result, text);
				value2.Invoke(window, e);
				UIHitTestEventArgs e2 = e as UIHitTestEventArgs;
				if (e2 != null)
				{
					result = e2.HitTestResult;
				}
				UITextValidateEventArgs e3 = e as UITextValidateEventArgs;
				if (e3 != null)
				{
					result = e3.TextValidated;
				}
				UIDragEventArgs e4 = e as UIDragEventArgs;
				if (e4 != null)
				{
					result = e4.Result;
				}
				UIQueryContinueDragEventArgs e5 = e as UIQueryContinueDragEventArgs;
				if (e5 != null)
				{
					arg2 = (int)e5.Action;
				}
				UIHandledEventArgs e6 = e as UIHandledEventArgs;
				if (e6 != null)
				{
					return e6.Handled;
				}
			}
			return false;
		}

		internal static void RegisterEvent<ArgsType>(WindowBase window, uint eventType, UIEventHandler<ArgsType> callback) where ArgsType : UIEventArgs
		{
			WindowEventData value;
			if (mEventRegistry.TryGetValue(window.WinHandle, out value))
			{
				UIEventHandlerGlueBase value2;
				if (!value.EventTypesAndCallbacks.TryGetValue(eventType, out value2))
				{
					value.EventTypesAndCallbacks.Add(eventType, new UIEventHandlerGlue<ArgsType>(callback));
					gUIMgr.RegisterEvent(window.WinHandle, eventType);
				}
				else
				{
					(value2 as UIEventHandlerGlue<ArgsType>).AddDelegate(callback);
				}
			}
			else
			{
				Dictionary<uint, UIEventHandlerGlueBase> dictionary = new Dictionary<uint, UIEventHandlerGlueBase>();
				dictionary.Add(eventType, new UIEventHandlerGlue<ArgsType>(callback));
				mEventRegistry.Add(window.WinHandle, new WindowEventData(window, dictionary));
				gUIMgr.RegisterEvent(window.WinHandle, eventType);
			}
		}

		internal static void DeRegisterEvent<ArgsType>(WindowBase window, uint eventType, UIEventHandler<ArgsType> callback) where ArgsType : UIEventArgs
		{
			WindowEventData value;
			UIEventHandlerGlueBase value2;
			if (!mEventRegistry.TryGetValue(window.WinHandle, out value) || !value.EventTypesAndCallbacks.TryGetValue(eventType, out value2))
			{
				return;
			}
			(value2 as UIEventHandlerGlue<ArgsType>).RemoveDelegate(callback);
			if (value2.IsEmpty)
			{
				value.EventTypesAndCallbacks.Remove(eventType);
				gUIMgr.DeRegisterEvent(window.WinHandle, eventType);
				if (value.EventTypesAndCallbacks.Count == 0)
				{
					mEventRegistry.Remove(window.WinHandle);
				}
			}
		}

		internal static void DeRegisterAllEvents(WindowBase window)
		{
			if (mEventRegistry.ContainsKey(window.WinHandle))
			{
				gUIMgr.DeRegisterAllEvents(window.WinHandle);
				mEventRegistry.Remove(window.WinHandle);
			}
		}

		internal static void SetupScrollbars(Window window, uint hScrollbarSetting, uint vScrollbarSetting)
		{
			gUIMgr.SetupScrollbars(window.WinHandle, hScrollbarSetting, vScrollbarSetting);
		}

		internal static void SetFlagProperty(uint handle, uint flagsetPropID, uint flagMask, bool value)
		{
			uint uInt32Property = gUIMgr.GetUInt32Property(handle, flagsetPropID);
			uint value2 = (value ? (uInt32Property | flagMask) : (uInt32Property & ~flagMask));
			gUIMgr.SetUInt32Property(handle, flagsetPropID, value2);
		}

		internal static bool GetFlagProperty(uint handle, uint flagsetPropID, uint flagMask)
		{
			uint uInt32Property = gUIMgr.GetUInt32Property(handle, flagsetPropID);
			return (uInt32Property & flagMask) != 0;
		}

		internal static void SetColorProperty(uint handle, uint propID, Color value)
		{
			gUIMgr.SetUInt32Property(handle, propID, value.ARGB);
		}

		internal static Color GetColorProperty(uint handle, uint propID)
		{
			return new Color(gUIMgr.GetUInt32Property(handle, propID));
		}

		internal static void SetUInt32Property(uint handle, uint propID, uint value)
		{
			gUIMgr.SetUInt32Property(handle, propID, value);
		}

		internal static uint GetUInt32Property(uint handle, uint propID)
		{
			return gUIMgr.GetUInt32Property(handle, propID);
		}

		internal static void SetFloatProperty(uint handle, uint propID, float value)
		{
			gUIMgr.SetFloatProperty(handle, propID, value);
		}

		internal static float GetFloatProperty(uint handle, uint propID)
		{
			return gUIMgr.GetFloatProperty(handle, propID);
		}

		internal static void SetRectProperty(uint handle, uint propID, Rect value)
		{
			gUIMgr.SetRectFloatProperty(handle, propID, value);
		}

		internal static Rect GetRectProperty(uint handle, uint propID)
		{
			return gUIMgr.GetRectFloatProperty(handle, propID);
		}

		internal static void SetVector2Property(uint handle, uint propID, Vector2 value)
		{
			gUIMgr.SetVector2FloatProperty(handle, propID, value);
		}

		internal static Vector2 GetVector2Property(uint handle, uint propID)
		{
			return gUIMgr.GetVector2FloatProperty(handle, propID);
		}

		internal static void SetStringProperty(uint handle, uint propID, string value)
		{
			gUIMgr.SetStringProperty(handle, propID, value);
		}

		internal static string GetStringProperty(uint handle, uint propID)
		{
			return gUIMgr.GetStringProperty(handle, propID);
		}

		internal static void SetImageProperty(uint handle, uint imagePropID, uint componentID, UIImage image)
		{
			gUIMgr.SetImageProperty(handle, imagePropID, componentID, (image != null) ? image.UIImageHandle : 0u);
		}

		internal static UIImage GetImageProperty(uint handle, uint imagePropID, uint componentID)
		{
			uint imageProperty = gUIMgr.GetImageProperty(handle, imagePropID, componentID);
			if (imageProperty == 0)
			{
				return null;
			}
			return new UIImage(imageProperty);
		}

		internal static void SetHitMaskProperty(uint handle, uint hitMaskPropID, uint componentID, UIHitMask hitMask)
		{
			gUIMgr.SetImageProperty(handle, hitMaskPropID, componentID, (hitMask != null) ? hitMask.UIHitMaskHandle : 0u);
		}

		internal static UIHitMask GetHitMaskProperty(uint handle, uint hitMaskPropID, uint componentID)
		{
			uint imageProperty = gUIMgr.GetImageProperty(handle, hitMaskPropID, componentID);
			if (imageProperty == 0)
			{
				return null;
			}
			return new UIHitMask(imageProperty);
		}

		internal static DrawableBase GetDrawableProperty(uint handle, uint drawablePropID, uint componentID)
		{
			return DrawableWrapperFromHandle(gUIMgr.GetDrawableProperty(handle, drawablePropID, componentID));
		}

		internal static string GridGetCellTextValue(Grid grid, int column, int row)
		{
			return gUIMgr.GridGetCellTextValue(grid.WinHandle, column, row);
		}

		internal static void GridSetCellTextValue(Grid grid, int column, int row, string text)
		{
			gUIMgr.GridSetCellTextValue(grid.WinHandle, column, row, text);
		}

		internal static bool GridGeneric(Grid grid, Grid.GridGenericID funcID, ref int int1, ref int int2, ref uint uint1, ref float float1)
		{
			return gUIMgr.GridGeneric(grid.WinHandle, (uint)funcID, ref int1, ref int2, ref uint1, ref float1);
		}

		internal static int ComboBoxGeneric(ComboBox comboBox, ComboBox.ComboBoxGenericID funcID, int index, string value)
		{
			return gUIMgr.ComboBoxGeneric(comboBox.WinHandle, (uint)funcID, index, value);
		}

		internal static string ComboBoxGetValue(ComboBox comboBox, int index)
		{
			return gUIMgr.ComboBoxGetValue(comboBox.WinHandle, index);
		}

		internal static uint AddTriggerHook(WindowBase window, string map, TriggerActivationMode mode, int priority, bool modal)
		{
			return gUIMgr.AddTriggerHook(window.WinHandle, map, (int)mode, priority, modal);
		}

		internal static bool RemoveTriggerHook(uint triggerHandle)
		{
			return gUIMgr.RemoveTriggerHook(triggerHandle);
		}

		internal static bool ActivateTriggerHook(uint triggerHandle)
		{
			return gUIMgr.ActivateTriggerHook(triggerHandle);
		}

		internal static bool DeactivateTriggerHook(uint triggerHandle)
		{
			return gUIMgr.DeactivateTriggerHook(triggerHandle);
		}

		internal static uint NewEffect(EffectBase.EffectType type)
		{
			return gUIMgr.NewEffect((uint)type);
		}

		internal static void DestroyEffect(EffectBase effect)
		{
			gUIMgr.DestroyEffect(effect.EffectHandle);
		}

		internal static void TriggerEffect(EffectBase effect, bool reverse)
		{
			gUIMgr.TriggerEffect(effect.EffectHandle, reverse);
		}

		internal static void ResetEffect(EffectBase effect, bool reverse)
		{
			gUIMgr.ResetEffect(effect.EffectHandle, reverse);
		}

		internal static int EffectListGeneric(WindowBase win, WindowBase.EffectListGenericID funcID, int index, EffectBase effect)
		{
			return gUIMgr.EffectListGeneric(win.WinHandle, (uint)funcID, index, (effect != null) ? effect.EffectHandle : 0u);
		}

		internal static uint FrameDrawableGeneric(FrameDrawable drawable, FrameDrawable.FrameDrawableGenericID funcID, DrawableBase.ControlStates state, uint value)
		{
			return gUIMgr.FrameDrawableGeneric(drawable.DrawableHandle, (uint)funcID, (uint)state, value);
		}

		internal static void ButtonAutoSize(Button button)
		{
			gUIMgr.ButtonAutoSize(button.WinHandle);
		}

		internal static void TextAutoSize(Text text, bool vertical)
		{
			gUIMgr.TextAutoSize(text.WinHandle, vertical);
		}

		internal static void GetPickInfo(SceneMgrWindow win, ref int x, ref int y, ref ulong objectId, ref uint objectType, ref Vector3 worldPos, ref Vector3 displayPos, ref int CASId)
		{
			gUIMgr.GetPickInfo(win.WinHandle, ref x, ref y, ref objectId, ref objectType, ref worldPos, ref displayPos, ref CASId);
		}

		internal static bool GetMapTagInfo(ulong objectId, ref Vector3 bbMin, ref Vector3 bbMax)
		{
			return gUIMgr.GetMapTagInfo(objectId, ref bbMin, ref bbMax);
		}

		public static Color[] GetColorPickerSwatches(ulong id)
		{
			uint[] colorPickerSwatches = gUIMgr.GetColorPickerSwatches(id);
			if (colorPickerSwatches != null && colorPickerSwatches.Length == 100)
			{
				Color[] array = new Color[100];
				for (int i = 0; i < 100; i++)
				{
					array[i].ARGB = colorPickerSwatches[i];
				}
				return array;
			}
			return null;
		}

		internal static void AttachCameraFlashWinProc(WindowBase cameraFlashWin)
		{
			gUIMgr.AttachCameraFlashWinProc(cameraFlashWin.WinHandle);
		}

		internal static EffectBase EffectWrapperFromHandle(uint effectHandle)
		{
			switch (gUIMgr.GetClassID(effectHandle))
			{
			case 1865116972u:
				return new FadeEffect(effectHandle);
			case 3475712724u:
				return new GlideEffect(effectHandle);
			case 1329442562u:
				return new InflateEffect(effectHandle);
			case 797686605u:
				return new ModulateEffect(effectHandle);
			case 3475712725u:
				return new RotateEffect(effectHandle);
			case 65805300u:
				return new GrowEffect(effectHandle);
			case 2688279006u:
				return new GlowModulateEffect(effectHandle);
			case 136551502u:
				return new BiStateControllerEffect(effectHandle);
			default:
				return null;
			}
		}

		internal static DrawableBase DrawableWrapperFromHandle(uint drawableHandle)
		{
			switch (gUIMgr.GetClassID(drawableHandle))
			{
			case 2956728687u:
				return new StdDrawable(drawableHandle);
			case 3476836014u:
				return new ImageDrawable(drawableHandle);
			case 51205305u:
				return new FrameDrawable(drawableHandle);
			case 1325614686u:
				return new Button.ButtonDrawable(drawableHandle);
			case 794111182u:
				return new ComboBox.ComboBoxDrawable(drawableHandle);
			case 251872823u:
				return new Scrollbar.ScrollbarDrawable(drawableHandle);
			case 4009969156u:
				return new Slider.SliderDrawable(drawableHandle);
			case 2956728703u:
				return new MultiDrawable(drawableHandle);
			case 3212574256u:
				return new IconDrawable(drawableHandle);
			default:
				return null;
			}
		}

		public static void PushModal(WindowBase modalDialog)
		{
			if (Sims3.SimIFace.Environment.HasConsoleFeatures && mModalStackPtr < 7)
			{
				mModalStack[mModalStackPtr++] = modalDialog;
				SetFocus(InputContext.kICController0, modalDialog);
			}
		}

		public static void PopModal(WindowBase modalDialog)
		{
			if (!Sims3.SimIFace.Environment.HasConsoleFeatures || mModalStackPtr <= 1)
			{
				return;
			}
			int i = mModalStackPtr - 1;
			while (i > 0 && !(mModalStack[i] == modalDialog))
			{
				i--;
			}
			if (i > 0)
			{
				for (; i < mModalStackPtr; i++)
				{
					mModalStack[i] = mModalStack[i + 1];
				}
				mModalStack[--mModalStackPtr] = null;
				WindowBase windowBase = mModalStack[mModalStackPtr - 1];
				if (windowBase != null)
				{
					SetFocus(InputContext.kICController0, windowBase);
				}
			}
		}

		public static void SetControllerFocus(WindowBase focusWindow)
		{
			mModalStack[0] = focusWindow;
			if (mModalStackPtr == 1)
			{
				SetFocus(InputContext.kICController0, focusWindow);
			}
		}

		public static void ApplyOptions()
		{
			DeviceConfig.ApplyOptions();
		}

		public static bool GetSaveGameMetadata(string saveFile, ref string householdDelimitedData, ref UIImage householdThumbnail, ref UIImage lotThumbnail)
		{
			uint householdThumbnail2 = 0u;
			uint lotThumbnail2 = 0u;
			householdDelimitedData = gUIMgr.GetSaveGameMetadata(saveFile, ref householdThumbnail2, ref lotThumbnail2);
			if (householdThumbnail2 != 0)
			{
				householdThumbnail = new UIImage(householdThumbnail2);
			}
			else
			{
				householdThumbnail = null;
			}
			if (lotThumbnail2 != 0)
			{
				lotThumbnail = new UIImage(lotThumbnail2);
			}
			return householdDelimitedData != null;
		}

		public static void SetSaveGameMetadata(string saveFile, string householdName, string householdBio, string homeworldName, ulong householdId, ulong lotId, bool travelSave)
		{
			gUIMgr.SetSaveGameMetadata(saveFile, householdName, householdBio, homeworldName, householdId, lotId, travelSave);
		}

		public static string GetWorldMetadata(string worldFile, ref uint lotCount, ref UIImage worldThumbnail, ref ulong worldNameKey, ref WorldType worldType, ref WorldName worldName)
		{
			uint worldThumbnail2 = 0u;
			uint worldType2 = 0u;
			uint worldName2 = 0u;
			string worldMetadata = gUIMgr.GetWorldMetadata(worldFile, ref lotCount, ref worldThumbnail2, ref worldNameKey, ref worldType2, ref worldName2);
			if (worldThumbnail2 != 0)
			{
				worldThumbnail = new UIImage(worldThumbnail2);
			}
			worldType = (WorldType)worldType2;
			worldName = (WorldName)worldName2;
			return worldMetadata;
		}

		public static string GetWorldNameMetadata(string worldFile)
		{
			return gUIMgr.GetWorldNameMetadata(worldFile);
		}

		public static bool GetCustomMusicInfo(uint songNumber, ref string stringKey, ref string name, ref string artist)
		{
			string customMusicInfo = gUIMgr.GetCustomMusicInfo(songNumber);
			if (customMusicInfo != null)
			{
				char[] separator = new char[1] { '|' };
				string[] array = customMusicInfo.Split(separator);
				if (array.Length > 0)
				{
					stringKey = array[0];
				}
				else
				{
					stringKey = null;
				}
				if (array.Length > 1)
				{
					name = array[1];
				}
				else
				{
					name = "";
				}
				if (array.Length > 2)
				{
					artist = array[2];
				}
				if (array.Length <= 2 || string.IsNullOrEmpty(artist))
				{
					artist = Responder.Instance.LocalizationModel.LocalizeString("Ui/Caption/Options/MusicSelection:UnknownArtist");
				}
				return true;
			}
			return false;
		}

		public static void WinAttachToCycle(uint windowHandle, float secondsPerFrame)
		{
			gUIMgr.WinAttachToCycle(windowHandle, secondsPerFrame);
		}

		public static void WinDetachFromCycle(uint windowHandle)
		{
			gUIMgr.WinDetachFromCycle(windowHandle);
		}

		public static bool SendBrowserCommand(uint command)
		{
			return gUIMgr.SendBrowserCommand(command);
		}
	}
}
