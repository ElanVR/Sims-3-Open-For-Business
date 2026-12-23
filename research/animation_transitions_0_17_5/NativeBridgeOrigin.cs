using System;
using System.Diagnostics;
using Sims3.SimIFace.SACS;

namespace Sims3.SimIFace;

[Persistable]
public class BridgeOrigin
{
	private static readonly string kLogChannel = "SACS/Bridge";

	private StateMachineClient mStateMachineClient;

	public BridgeOrigin PreviousOrigin;

	private string mActorName;

	private string[] mExitStateNames;

	private Slot mSlotName;

	private ObjectGuid mSlotTarget;

	private DriverRequestFlags mRequestFlags;

	private bool mUseInterrupt;

	public StateMachineClient StateMachineClient => mStateMachineClient;

	public Slot SlotName => mSlotName;

	public IScriptProxy TargetProxy
	{
		get
		{
			if (!mSlotTarget.IsValid)
			{
				return null;
			}
			return Simulator.GetProxy(mSlotTarget);
		}
	}

	public bool UseInterrupt => mUseInterrupt;

	public event VoidEventHandler BridgeOriginUsed;

	public bool IsOnStateMachine(StateMachineClient smc)
	{
		return smc == mStateMachineClient;
	}

	public BridgeOrigin(StateMachineClient stateMachineClient, string actorName, params string[] exitStateNames)
		: this()
	{
		if (stateMachineClient == null)
		{
			throw new ArgumentNullException("stateMachineClient");
		}
		_ = stateMachineClient.TraceEvents;
		if (exitStateNames.Length < 1)
		{
			throw new ArgumentException("One or more exit state names are required", "exitStateNames");
		}
		for (int i = 0; i < exitStateNames.Length; i++)
		{
			if (exitStateNames[i] == null)
			{
				throw new ArgumentNullException("exitStateNames[" + i + "]");
			}
		}
		mStateMachineClient = stateMachineClient;
		mActorName = actorName;
		mSlotName = Slot.None;
		mSlotTarget = ObjectGuid.InvalidObjectGuid;
		mExitStateNames = exitStateNames;
		mRequestFlags = DriverRequestFlags.kFastExit | DriverRequestFlags.kRequestEmulateEdith;
	}

	[Conditional("ENABLE_SACS_WEAK_REFERENCE_LISTS")]
	public static void DebugDump()
	{
	}

	private BridgeOrigin()
	{
	}

	public BridgeOrigin(StateMachineClient stateMachineClient, string actorName, DriverRequestFlags requestFlags, params string[] exitStateNames)
		: this(stateMachineClient, actorName, requestFlags, useInterrupt: false, exitStateNames)
	{
	}

	public BridgeOrigin(StateMachineClient stateMachineClient, string actorName, DriverRequestFlags requestFlags, bool useInterrupt, params string[] exitStateNames)
		: this(stateMachineClient, actorName, exitStateNames)
	{
		mRequestFlags = requestFlags;
		mUseInterrupt = useInterrupt;
	}

	public BridgeOrigin(StateMachineClient stateMachineClient, string actorName, bool useInterrupt, params string[] exitStateNames)
		: this(stateMachineClient, actorName, exitStateNames)
	{
		mUseInterrupt = useInterrupt;
	}

	public BridgeOrigin(StateMachineClient stateMachineClient, string actorName, IScriptProxy targetProxy, Slot slotName, params string[] exitStateNames)
		: this(stateMachineClient, actorName, exitStateNames)
	{
		mSlotTarget = targetProxy.ObjectId;
		mSlotName = slotName;
	}

	public BridgeOrigin(StateMachineClient stateMachineClient, string actorName, IScriptProxy targetProxy, Slot slotName, DriverRequestFlags requestFlags, params string[] exitStateNames)
		: this(stateMachineClient, actorName, targetProxy, slotName, exitStateNames)
	{
		mRequestFlags = requestFlags;
	}

	internal void BridgeTo(StateMachineClient bridgeClient, string bridgeActorName, params string[] entryStateNames)
	{
		bool flag = mStateMachineClient.TraceEvents || bridgeClient.TraceEvents;
		_ = entryStateNames.Length;
		string stateName = mExitStateNames[0];
		DriverRequestFlags requestFlags = GetRequestFlags();
		mStateMachineClient.RequestState(yield: false, mActorName, stateName, requestFlags, 0, bridgeClient, bridgeActorName, PreviousOrigin);
		if (BridgeOriginUsed != null)
		{
			BridgeOriginUsed();
		}
	}

	public void MakeRequest()
	{
		MakeRequest(yield: true);
	}

	public void MakeRequest(bool yield)
	{
		MakeRequest(yield, GetRequestFlags());
	}

	public void MakeRequest(bool yield, DriverRequestFlags flags)
	{
		string stateName = mExitStateNames[0];
		_ = mStateMachineClient.TraceEvents;
		if (PreviousOrigin != null)
		{
			PreviousOrigin.MakeRequest(yield);
			PreviousOrigin = null;
		}
		mStateMachineClient.RequestState(yield, mActorName, stateName, flags, 0);
		if (BridgeOriginUsed != null)
		{
			BridgeOriginUsed();
		}
	}

	public DriverRequestFlags GetRequestFlags()
	{
		DriverRequestFlags driverRequestFlags = mRequestFlags;
		if (UseInterrupt)
		{
			driverRequestFlags |= DriverRequestFlags.kRequestInterruptThisMachineOnly;
		}
		return driverRequestFlags;
	}

	public void MakeOrSkipRequest(bool yield, StateMachineClient skipIfOriginIsFromThisSmc)
	{
		if (mStateMachineClient == skipIfOriginIsFromThisSmc)
		{
			if (BridgeOriginUsed != null)
			{
				BridgeOriginUsed();
			}
		}
		else
		{
			MakeRequest(yield);
		}
	}

	internal bool ShouldBridgeTo(StateMachineClient stateMachineClient)
	{
		return mStateMachineClient != stateMachineClient;
	}

	public override string ToString()
	{
		return $"BridgeOrigin({mStateMachineClient.Name}:{mActorName})";
	}
}
