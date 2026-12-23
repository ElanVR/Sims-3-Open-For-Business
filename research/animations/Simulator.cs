using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Xml;

namespace Sims3.SimIFace
{
	[ComVisible(false)]
	public sealed class Simulator
	{
		[Persistable]
		public class ObjectInitParameters
		{
			private bool mAddToObjectManager;

			private bool mbForceNoObjectManager;

			private ulong mCreateGroupId;

			private Vector3 mCreateAtPosition;

			private int mCreateAtLevel;

			private Vector3 mCreateFacing;

			private HiddenFlags mHiddenFlags;

			public bool SafeToRefresh;

			public static readonly ObjectInitParameters Empty = new ObjectInitParameters(true);

			public bool AddToObjectManager
			{
				get
				{
					return mAddToObjectManager;
				}
				set
				{
					mAddToObjectManager = value;
					if (!value)
					{
						mbForceNoObjectManager = true;
					}
				}
			}

			public ulong CreateGroupId
			{
				get
				{
					return mCreateGroupId;
				}
				set
				{
					mCreateGroupId = value;
					if (value != 0 && !mbForceNoObjectManager)
					{
						mAddToObjectManager = true;
					}
				}
			}

			public Vector3 CreateAtPosition
			{
				get
				{
					return mCreateAtPosition;
				}
				set
				{
					mCreateAtPosition = value;
					if (value != Vector3.Invalid && !mbForceNoObjectManager)
					{
						mAddToObjectManager = true;
					}
				}
			}

			public int CreateAtLevel
			{
				get
				{
					return mCreateAtLevel;
				}
				set
				{
					mCreateAtLevel = value;
				}
			}

			public Vector3 CreateFacing
			{
				get
				{
					return mCreateFacing;
				}
				set
				{
					mCreateFacing = value;
				}
			}

			public HiddenFlags HiddenFlags
			{
				get
				{
					return mHiddenFlags;
				}
				set
				{
					mHiddenFlags = value;
				}
			}

			public ObjectInitParameters()
			{
				mAddToObjectManager = false;
				mbForceNoObjectManager = false;
				mCreateGroupId = 0uL;
				mCreateAtPosition = Vector3.OutOfWorld;
				mCreateAtLevel = -1;
				mCreateFacing = Vector3.UnitZ;
				mHiddenFlags = HiddenFlags.Nothing;
			}

			public ObjectInitParameters(bool safeToRefresh)
				: this()
			{
				SafeToRefresh = safeToRefresh;
			}

			public ObjectInitParameters(ulong createGroupId, Vector3 createAtPostion, int level, Vector3 createFacing, HiddenFlags hiddenFlags)
			{
				CreateGroupId = createGroupId;
				CreateAtPosition = createAtPostion;
				mCreateAtLevel = level;
				CreateFacing = createFacing;
				HiddenFlags = hiddenFlags;
				mbForceNoObjectManager = false;
			}
		}

		public enum CreateObjectError
		{
			None,
			EngineCreationFailure,
			ObjectManagerFailure
		}

		public enum ObjectRefreshOpType
		{
			kObjectRefresh_Delete,
			kObjectRefresh_Recreate,
			kObjectRefresh_Reapply,
			kObjectRefresh_DeleteThisType,
			kObjectRefresh_RecreateThisType,
			kObjectRefresh_ReapplyThisType
		}

		public delegate void OnAssembliesLoadedDelegate(Assembly[] loadedAssemblies);

		public enum ProfilerNames
		{
			ProfilerAlpha,
			ProfilerBravo,
			ProfilerCharlie,
			ProfilerDelta,
			ProfilerEcho,
			NumProfilers
		}

		public enum ProfilerAction
		{
			ActionBegin,
			ActionDelta,
			ActionEnd
		}

		public enum ProfilerState
		{
			StateNone,
			StateRunning,
			StateStopped
		}

		private const float kNativeSimTickRate = 30f;

		private const float kScriptSimTickRate = 24f;

		private const float kSimulatorFrequency = 37.5f;

		public const float kSimSecondsPerSimulatorTick = 1.6f;

		public const float kRealSecondsPerSimulatorTick = 1f / 30f;

		private static Stack<ObjectInitParameters> sObjectInitParameters;

		public static ObjectGuid kBadObjectGuid;

		private static EventHandler mPostInitHandler;

		private static ISimulator gSimulator;

		private static bool sYieldingDisabled;

		public static CreateObjectError sCreateObjectError;

		private static OnAssembliesLoadedDelegate sOnAssembliesLoaded;

		private static ProfilerState[] mProfileStates;

		public static ObjectGuid CurrentTask
		{
			get
			{
				return gSimulator.CurrentTask;
			}
		}

		public static bool YieldingDisabled
		{
			get
			{
				return sYieldingDisabled;
			}
			set
			{
				sYieldingDisabled = value;
				gSimulator.SetYieldingDisabled(value);
			}
		}

		public static event EventHandler PostInit
		{
			add
			{
				mPostInitHandler = (EventHandler)Delegate.Combine(mPostInitHandler, value);
			}
			remove
			{
				mPostInitHandler = (EventHandler)Delegate.Remove(mPostInitHandler, value);
			}
		}

		public static event OnAssembliesLoadedDelegate OnAssembliesLoaded
		{
			add
			{
				sOnAssembliesLoaded = (OnAssembliesLoadedDelegate)Delegate.Combine(sOnAssembliesLoaded, value);
			}
			remove
			{
				sOnAssembliesLoaded = (OnAssembliesLoadedDelegate)Delegate.Remove(sOnAssembliesLoaded, value);
			}
		}

		public static ObjectInitParameters GetObjectInitParameters(ObjectGuid objectId)
		{
			if (sObjectInitParameters.Count > 0)
			{
				return sObjectInitParameters.Peek();
			}
			return ObjectInitParameters.Empty;
		}

		public static long TicksElapsed()
		{
			return gSimulator.TickCount;
		}

		private static long TicksElapsed(long from)
		{
			return gSimulator.TickCount - from;
		}

		internal static void OnPostInit()
		{
			if (mPostInitHandler != null)
			{
				EventArgs e = new EventArgs();
				mPostInitHandler(gSimulator.GetType(), e);
			}
		}

		static Simulator()
		{
			sObjectInitParameters = new Stack<ObjectInitParameters>();
			kBadObjectGuid = ObjectGuid.InvalidObjectGuid;
			gSimulator = null;
			ProfilerState[] array = new ProfilerState[5];
			mProfileStates = array;
			gSimulator = (ISimulator)AppDomain.CurrentDomain.GetData("Simulator");
		}

		public static bool CheckYieldingContext(bool shouldThrowException)
		{
			if (YieldingDisabled)
			{
				return false;
			}
			if (!CurrentTask.IsValid)
			{
				if (shouldThrowException)
				{
					throw new Exception("Attempting to yield in a non-yielding context - ");
				}
				return false;
			}
			return true;
		}

		public static void CheckYieldingContext()
		{
			CheckYieldingContext(true);
		}

		public static ObjectGuid CreateObject(ResourceKey prototypeKey)
		{
			return CreateObject(prototypeKey, null, null);
		}

		public static ObjectGuid CreateObject(ResourceKey prototypeKey, Hashtable overrideData)
		{
			return CreateObject(prototypeKey, overrideData, null);
		}

		public static ObjectGuid CreateObject(ResourceKey prototypeKey, Hashtable overrideData, ObjectInitParameters initData)
		{
			sCreateObjectError = CreateObjectError.None;
			if (initData == null)
			{
				initData = ObjectInitParameters.Empty;
			}
			if (!initData.SafeToRefresh || (overrideData != null && overrideData.ContainsKey("ScriptClass")))
			{
				if (overrideData == null)
				{
					overrideData = new Hashtable();
				}
				overrideData["scriptUnrefreshable"] = 1u;
			}
			sObjectInitParameters.Push(initData);
			ObjectGuid objectGuid = ObjectGuid.InvalidObjectGuid;
			try
			{
				objectGuid = gSimulator.CreateObject(prototypeKey, overrideData);
				if (objectGuid != ObjectGuid.InvalidObjectGuid)
				{
					if (initData.AddToObjectManager)
					{
						if (!World.AddObjectToObjectManagers(objectGuid, initData))
						{
							DestroyObject(objectGuid);
							sCreateObjectError = CreateObjectError.ObjectManagerFailure;
							return ObjectGuid.InvalidObjectGuid;
						}
					}
					else
					{
						ulong managerIdForObject = World.GetManagerIdForObject(objectGuid);
						if (managerIdForObject == 0)
						{
							World.AddObjectToObjectManager(objectGuid);
						}
					}
				}
			}
			finally
			{
				if (!objectGuid.IsValid)
				{
					sCreateObjectError = CreateObjectError.EngineCreationFailure;
				}
				sObjectInitParameters.Pop();
			}
			return objectGuid;
		}

		public static ObjectGuid CreateScriptLogic(string className)
		{
			if (className != null && className != "")
			{
				Type type = Type.GetType(className, false);
				if (type != null)
				{
					ConstructorInfo constructor = type.GetConstructor(Type.EmptyTypes);
					if (constructor != null)
					{
						object obj = constructor.Invoke(null);
						if (obj != null)
						{
							return AddObject(obj);
						}
					}
				}
			}
			return ObjectGuid.InvalidObjectGuid;
		}

		public static ObjectGuid AddObject(object obj)
		{
			return gSimulator.AddObject(obj, false, ObjectGuid.InvalidObjectGuid);
		}

		public static ObjectGuid AddObjectWithId(object obj, ObjectGuid objectId)
		{
			return gSimulator.AddObject(obj, false, objectId);
		}

		public static ObjectGuid AddObjectPostLoad(object obj, ObjectGuid objectId)
		{
			return gSimulator.AddObject(obj, true, objectId);
		}

		public static ObjectGuid AddObject(IScriptLogic obj, bool yield)
		{
			ObjectGuid result = AddObject(obj);
			if (result.IsValid && yield)
			{
				Sleep(0u);
			}
			return result;
		}

		public static IScriptProxy GetProxy(ObjectGuid objectId)
		{
			return gSimulator.GetProxy(objectId);
		}

		public static IScriptProxy GetProxyPreInit(ObjectGuid objectId)
		{
			return gSimulator.GetProxyPreInit(objectId);
		}

		public static ITask GetTask(ObjectGuid objectId)
		{
			return gSimulator.GetTask(objectId);
		}

		public static bool IsInitDone(ObjectGuid objectId)
		{
			return gSimulator.IsInitDone(objectId);
		}

		public static void DestroyObject(ObjectGuid scriptHandle)
		{
			gSimulator.DestroyObject(scriptHandle);
		}

		public static void DisableScript(ObjectGuid scriptHandle)
		{
			gSimulator.DisableScript(scriptHandle);
		}

		public static void Sleep(uint tickCount)
		{
			CheckYieldingContext();
			gSimulator.Sleep(tickCount);
		}

		public static void Wake(ObjectGuid objectId)
		{
			gSimulator.Wake(objectId, true);
		}

		public static void Wake(ObjectGuid objectId, bool assertIfNotSleeping)
		{
			gSimulator.Wake(objectId, assertIfNotSleeping);
		}

		public static void SetLogicFailureCallback(LogicFailureCallback failurecallback)
		{
			gSimulator.SetLogicFailureCallback(failurecallback);
		}

		public static void SetLogicReplacement(string oldClass, Type type)
		{
			gSimulator.SetLogicReplacement(oldClass, type.FullName);
		}

		public static void SetLogicReplacement(string oldClass, string newClass)
		{
			gSimulator.SetLogicReplacement(oldClass, newClass);
		}

		public static uint CountResources(ResourceKey resKey)
		{
			return gSimulator.CountResources(resKey);
		}

		public static XmlDocument LoadXML(string instanceName)
		{
			return gSimulator.LoadXml(ResourceKey.CreateXMLKey(instanceName, 0u));
		}

		public static XmlDocument LoadFromResourceKey(ResourceKey key)
		{
			return gSimulator.LoadXml(key);
		}

		public static XmlDocument LoadNthXml(ResourceKey key, uint index)
		{
			return gSimulator.LoadNthXml(key, index);
		}

		public static string LoadXMLString(ResourceKey resKey)
		{
			return gSimulator.LoadXmlString(resKey);
		}

		public static XmlReader ReadXml(string instanceName)
		{
			return ReadXml(ResourceKey.CreateXMLKey(instanceName, 0u));
		}

		public static XmlReader ReadXml(ResourceKey key)
		{
			return gSimulator.ReadXml(key);
		}

		public static XmlReader ReadXml(ResourceKey key, uint index)
		{
			return gSimulator.ReadXml(key, index);
		}

		public static string CreateDnPExportFile(ref uint fileHandle)
		{
			return gSimulator.CreateDnPExportFile(ref fileHandle);
		}

		public static string CreateExportFile(ref uint fileHandle, string prefix)
		{
			return gSimulator.CreateExportFile(ref fileHandle, prefix);
		}

		public static string CreateScriptErrorFile(ref uint fileHandle)
		{
			return gSimulator.CreateScriptErrorFile(ref fileHandle);
		}

		public static bool AppendToScriptErrorFile(uint fileHandle, char[] text)
		{
			return gSimulator.AppendToScriptErrorFile(fileHandle, text);
		}

		public static bool CloseScriptErrorFile(uint fileHandle)
		{
			return gSimulator.CloseScriptErrorFile(fileHandle);
		}

		public static long GetUsedBytes()
		{
			return gSimulator.GetUsedBytes();
		}

		public static ResourceKey[] GetAllSimulationObjectKeys()
		{
			return gSimulator.GetAllSimulationObjectKeys();
		}

		public static string GetSimulationObjectName(ResourceKey key)
		{
			return gSimulator.GetSimulationObjectName(key);
		}

		public static void EnableYieldAnalysis(YieldAnalysisTaskHandler checkTaskHandler, YieldAnalysisMethodHandler checkMethodHandler, YieldAnalysisCallHandler callHandler)
		{
			gSimulator.EnableYieldAnalysis(checkTaskHandler, checkMethodHandler, callHandler);
		}

		public static void DisableYieldAnalysis()
		{
			gSimulator.DisableYieldAnalysis();
		}

		public static string GetObjectStackTrace(ObjectGuid objectHandle)
		{
			return gSimulator.GetObjectStackTrace(objectHandle);
		}

		public static string GetEnumSimpleName(Type enumType, ulong val)
		{
			return gSimulator.GetEnumSimpleName(enumType, val);
		}

		public static uint GetEnumSimpleHash(Type enumType, ulong val)
		{
			return gSimulator.GetEnumSimpleHash(enumType, val);
		}

		public static bool DidSecuritySystemFail()
		{
			return gSimulator.DidSecuritySystemFail();
		}

		public static void ClearReflectionCache()
		{
			gSimulator.ClearReflectionCache();
		}

		private static void SignalAssembliesLoaded(Assembly[] loadedAssemblies)
		{
			if (sOnAssembliesLoaded != null)
			{
				sOnAssembliesLoaded(loadedAssemblies);
			}
		}

		public static void KillProfiler(ProfilerNames name)
		{
			mProfileStates[(int)name] = ProfilerState.StateNone;
		}

		public static void StartProfiler(ProfilerNames name)
		{
			mProfileStates[(int)name] = ProfilerState.StateRunning;
			DoCPPProfile(0u, (uint)name);
		}

		public static void StopProfiler(ProfilerNames name)
		{
			ProfilerState profilerState = mProfileStates[(int)name];
			DoCPPProfile(2u, (uint)name);
		}

		public static long GetProfilerDelta(ProfilerNames name)
		{
			ProfilerState profilerState = mProfileStates[(int)name];
			if (mProfileStates[(int)name] == ProfilerState.StateRunning)
			{
				StopProfiler(name);
			}
			return DoCPPProfile(1u, (uint)name);
		}

		public static long ProfilerDoAction(ProfilerAction action, ProfilerNames name)
		{
			return DoCPPProfile((uint)action, (uint)name);
		}

		public static long DoCPPProfile(uint startEndDelta, uint index)
		{
			return gSimulator.DoCPPProfile(startEndDelta, index);
		}
	}
}
