using System;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Sims3.SimIFace;

[ComVisible(false)]
[Persistable]
public abstract class VisualEffect : IDisposable
{
	public enum TransitionType
	{
		SoftTransition,
		HardTransition
	}

	public enum tFloatParamType
	{
		kParamEmitStrength = 0,
		kParamEmitDir = 1,
		kParamParticleSizeScale = 2,
		kParamParticleLifeScale = 3,
		kParamEmitRateScale = 4,
		kParamTransparency = 5,
		kParamColor = 6,
		kParamColorList = 7,
		kParamTargetPoint = 8,
		kParamExplosionLocation = 9,
		kParamAttractorLocation = 10,
		kParamAttractorIntensity = 11,
		kParamViewRay = 12,
		kParamEmissionVolume = 13,
		kParamPositions = 14,
		kParamPath = kParamPositions,
		kParamShaderParams = 15,
		kParamVolume = 16,
		kParamHeightRange = 17,
		kParamSubdivWindow = 18,
		kParamMapForceScale = 19,
		kParamFloatUser1 = 20,
		kParamFloatUser2 = 21,
		kParamFloatUser3 = 22,
		kParamFloatUser4 = 23,
		kFloatParamTypesMax = 24
	}

	public enum tIntParamType
	{
		kParamModelOverride,
		kParamTextureOverride,
		kParamSelectFrame,
		kParamSelectState,
		kParamDistributeID,
		kParamIntUser1,
		kParamIntUser2,
		kParamIntUser3,
		kParamIntUser4,
		kParamObjectId,
		kIntParamTypesMax
	}

	public class EffectFinishedEventArgs : EventArgs
	{
		private ObjectGuid mEffectId;

		public ObjectGuid ObjectId => mEffectId;

		public EffectFinishedEventArgs(ulong effectId)
		{
			mEffectId = new ObjectGuid(effectId);
		}
	}

	private const string kTypeName = "Sims3.SimIFace.VisualEffect, SimIFace";

	private static ConstructorInfo sCtorInfo;

	private static bool sbCallbackRegistered;

	private static EventHandler sOnEffectFinishedEventHandler;

	public abstract ObjectGuid ObjectId { get; }

	public abstract string EffectName { get; }

	public static event EventHandler OnEffectFinishedEventHandler
	{
		add
		{
			sOnEffectFinishedEventHandler = (EventHandler)Delegate.Combine(sOnEffectFinishedEventHandler, value);
		}
		remove
		{
			sOnEffectFinishedEventHandler = (EventHandler)Delegate.Remove(sOnEffectFinishedEventHandler, value);
		}
	}

	public static VisualEffect Create(string effectName)
	{
		if (sCtorInfo == null)
		{
			sCtorInfo = (ConstructorInfo)AppDomain.CurrentDomain.GetData("VisualEffectCtor");
			if (sCtorInfo == null)
			{
				return null;
			}
		}
		VisualEffect visualEffect = (VisualEffect)sCtorInfo.Invoke(new object[1] { effectName });
		if (!sbCallbackRegistered)
		{
			visualEffect.RegisterAllCallbacks();
			sbCallbackRegistered = true;
		}
		return visualEffect;
	}

	public abstract bool Start();

	public abstract bool Stop();

	public abstract bool Start(TransitionType transitionType);

	public abstract bool Start(TransitionType transitionType, bool bNotifyOnFinish);

	public abstract bool Stop(TransitionType transitionType);

	public abstract void SetPosAndOrient(Vector3 pos, Vector3 fwd, Vector3 up);

	public abstract bool ParentTo(IHasScriptProxy objectWithSlot, Slot slotName);

	public abstract bool ParentTo(IHasScriptProxy objectWithSlot, Slot slotName, ref Vector3 trans);

	public abstract bool SetEffectColorScale(float rScale, float gScale, float bScale);

	public abstract bool SetEffectColorScale(Vector3 color);

	public abstract bool SetEffectModelOverride(int model, int modelOverride);

	public abstract bool SetEffectTextureOverride(ulong textureHash, int textureOverride, uint groupId);

	public abstract bool SetEffectDoubleTextureOverride(ulong texture1Hash, int texture1Override, uint groupId1, ulong texture2Hash, int texture2Override, uint groupId2);

	public abstract bool SetEffectThumbnailTextureOverride(ThumbnailKey key, int texureOverride);

	public abstract bool SetEffectHeadlineTextureOverride(string str);

	public abstract bool SetEffectLifeScale(float scale);

	public abstract void SetAutoDestroy(bool destroy);

	public abstract void SetNeverHide(bool neverHide);

	public abstract bool SetFloatParams(int paramType, params float[] vars);

	public abstract bool SetIntParams(int paramType, params int[] vars);

	public abstract bool HasEffectStarted();

	public abstract void SetUseBoneParenting(bool connectToBone);

	public abstract bool SetTargetObjectAndSlotOrBone(IHasScriptProxy objectWithSlot, Slot slotName, bool bIsBone);

	public abstract bool SetTargetObjectAndSlotOrBone(IHasScriptProxy objectWithSlot, Slot slotName, Vector3 trans, bool bIsBone);

	public abstract bool SetPickOverriderId(ObjectGuid pickId);

	public static void FireOneShotEffect(string name, IHasScriptProxy objectWithSlot, Slot slotName, TransitionType transitionType)
	{
		VisualEffect visualEffect = Create(name);
		visualEffect.ParentTo(objectWithSlot, slotName);
		visualEffect.SubmitOneShotEffect(transitionType);
	}

	public void SubmitOneShotEffect(TransitionType transitionType)
	{
		SubmitOneShotEffect(transitionType, bNotifyOnFinish: false);
	}

	public void SubmitOneShotEffect(TransitionType transitionType, bool bNotifyOnFinish)
	{
		Start(transitionType, bNotifyOnFinish);
		SetAutoDestroy(destroy: true);
	}

	public abstract void Dispose();

	public bool SetState(int stateId, bool bHardTransition)
	{
		int[] vars = new int[2]
		{
			stateId,
			bHardTransition ? 1 : 0
		};
		return SetIntParams(3, vars);
	}

	public bool SetState(int stateId)
	{
		int[] vars = new int[2] { stateId, 0 };
		return SetIntParams(3, vars);
	}

	public bool SetAttractorLocation(Vector3 location, float intensity)
	{
		SetFloatParams(11, intensity);
		return SetFloatParams(10, 0f - location.x, location.z, location.y);
	}

	public bool SetAttractorLocation(Vector3 location)
	{
		return SetFloatParams(10, 0f - location.x, location.z, location.y);
	}

	public bool SetParentObjectId(ObjectGuid parentId)
	{
		return SetIntParams(9, (int)(parentId.Value & 0xFFFFFFFFu), (int)((parentId.Value >> 32) & 0xFFFFFFFFu));
	}

	protected abstract void RegisterCallbackMethod(SwarmEvent swarmEvent, string typeName, string methodName);

	protected void RegisterCallbackMethod(SwarmEvent swarmEvent)
	{
		RegisterCallbackMethod(swarmEvent, "Sims3.SimIFace.VisualEffect, SimIFace", swarmEvent.ToString());
	}

	public void RegisterAllCallbacks()
	{
		RegisterCallbackMethod(SwarmEvent.OnEffectFinished);
	}

	private static void OnEffectFinished(ulong effectId)
	{
		if (sOnEffectFinishedEventHandler != null)
		{
			sOnEffectFinishedEventHandler(null, new EffectFinishedEventArgs(effectId));
		}
	}
}
