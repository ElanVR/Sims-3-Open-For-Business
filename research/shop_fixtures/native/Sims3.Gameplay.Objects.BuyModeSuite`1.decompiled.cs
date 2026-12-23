using System;
using System.Collections;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Utilities;
using Sims3.Metadata;
using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;

namespace Sims3.Gameplay.Objects;

[Persistable(false)]
public class BuyModeSuite<UnitType> : IDisposable where UnitType : class, IModularBuyModeObject<UnitType>
{
	[Persistable(false)]
	private class SwapTask : Task
	{
		private enum Stage
		{
			Start,
			Restart,
			CreateObject,
			SlurpComplates,
			SwapObject,
			Done
		}

		internal BuyModeSuite<UnitType> mSuite;

		private UnitType[] mSections;

		private UnitType mUnitInWorld;

		private int mCurrentlyBuildingSection;

		private int mDesiredSection;

		private Vector3 mPosition;

		private Vector3 mForward;

		internal bool Done;

		internal bool Failed;

		private Stage mStage;

		public SwapTask(BuyModeSuite<UnitType> suite, UnitType[] sections, UnitType swingsetInWorld)
		{
			mSuite = suite;
			mSections = sections;
			if (swingsetInWorld.BuyModeIgnore)
			{
				swingsetInWorld = mSuite.GetUnitInWorld();
			}
			mUnitInWorld = swingsetInWorld;
			mPosition = mUnitInWorld.Position;
			mStage = Stage.Start;
		}

		public void SetDesiredSection(int section, Vector3 forward)
		{
			if (mDesiredSection != section)
			{
				mStage = Stage.Restart;
				mDesiredSection = section;
			}
			mForward = forward;
		}

		public int GetDesiredSection()
		{
			return mDesiredSection;
		}

		public Vector3 GetDesiredForwardVector()
		{
			return mForward;
		}

		public override void Simulate()
		{
			while (!Done)
			{
				switch (mStage)
				{
				case Stage.Start:
				case Stage.Restart:
					mStage = Stage.CreateObject;
					break;
				case Stage.CreateObject:
					mStage++;
					CreateObject();
					break;
				case Stage.SlurpComplates:
					mStage++;
					SlurpComplates();
					break;
				case Stage.SwapObject:
					mStage++;
					SwapObject();
					break;
				case Stage.Done:
					Done = true;
					break;
				}
			}
			mSuite.mSwapTask = null;
			mSuite.StartDisposeAlarm();
			Simulator.DestroyObject(ObjectId);
		}

		private void CreateObject()
		{
			mCurrentlyBuildingSection = mDesiredSection;
			int num = mCurrentlyBuildingSection;
			if (!mSuite.ForceRefresh && mSections[num] != null)
			{
				return;
			}
			ref UnitType reference = ref mUnitInWorld;
			int section = mCurrentlyBuildingSection;
			string sectionModelName = reference.GetSectionModelName(section);
			if (sectionModelName != null)
			{
				ResourceKey[] keyTable = ModularBuyModeObjectRegistry.GetKeyTable(mUnitInWorld);
				ResourceKey kInvalidResourceKey = ResourceKey.kInvalidResourceKey;
				IGameObject gameObject = null;
				if (keyTable == null)
				{
					uint type = 23466547u;
					uint num2 = 1u;
					ulong inst = ResourceUtils.HashString24(sectionModelName);
					kInvalidResourceKey = new ResourceKey(inst, type, num2);
					Hashtable hashtable = new Hashtable();
					hashtable["modelKey"] = kInvalidResourceKey;
					gameObject = GlobalFunctions.CreateObjectWithOverrides(mUnitInWorld.GetSuiteInstanceName(), mPosition, mUnitInWorld.Level, mForward, hashtable, null);
				}
				else
				{
					kInvalidResourceKey = keyTable[mCurrentlyBuildingSection];
					gameObject = GlobalFunctions.CreateObject(kInvalidResourceKey, mPosition, mUnitInWorld.Level, mForward);
				}
				UnitType val = gameObject as UnitType;
				if (val == null)
				{
					gameObject?.Destroy();
					Failed = true;
					mStage = Stage.Done;
					return;
				}
				BuyModeSuite<UnitType> buyModeSuite = mSuite;
				val.BuyModeSuite = buyModeSuite;
				HideUnit(val);
				int section2 = mCurrentlyBuildingSection;
				val.Section = section2;
				mSections[num] = val;
			}
		}

		private void HideUnit(UnitType unit)
		{
			unit.SetHiddenFlags(HiddenFlags.Everything);
			unit.BuyModeHide();
			unit.DisableFootprint();
		}

		private void ShowUnit(UnitType unit)
		{
			Vector3 position = mPosition;
			unit.SetPosition(position);
			Vector3 forward = mForward;
			unit.SetForward(forward);
			unit.SetHiddenFlags(HiddenFlags.Nothing);
			unit.BuyModeShow();
		}

		private void SlurpComplates()
		{
			UnitType val = mSections[mDesiredSection];
			if (val != null)
			{
				mSuite.SlurpComplates(val, mUnitInWorld, bUndoable: false);
			}
			if (val.Cleanable != null)
			{
				val.Cleanable.CopyDirtyState(mUnitInWorld);
			}
		}

		private void SwapObject()
		{
			int num = mDesiredSection;
			UnitType val = mSections[num];
			if (val == mUnitInWorld)
			{
				return;
			}
			GameObject gameObject = mUnitInWorld as GameObject;
			if ((gameObject != null && (gameObject.GetHiddenFlags() & HiddenFlags.Model) != 0) || val == null)
			{
				return;
			}
			ref UnitType reference = ref mUnitInWorld;
			int section = val.Section;
			if (!reference.CanSwap(section))
			{
				return;
			}
			if (!mUnitInWorld.BuyModeIgnore)
			{
				_ = val.BuyModeIgnore;
			}
			ShowUnit(val);
			BuyModeSuite<UnitType>.CompleteSwap(mUnitInWorld, val);
			HideUnit(mUnitInWorld);
			val.EnableFootprint();
			if (gameObject != null)
			{
				SeasonalLotMarker[] objects = gameObject.LotCurrent.GetObjects<SeasonalLotMarker>();
				if (objects.Length > 0 && val is GameObject newObject)
				{
					objects[0].Replace(gameObject, newObject);
				}
			}
			if (mSuite.ForceRefresh)
			{
				if (GameStates.IsBuildBuyLikeState)
				{
					mSuite.AddExtraObjectToDeleteOnDispose(mUnitInWorld);
				}
				else
				{
					mUnitInWorld.Destroy();
					Repoman.FireTeleportEffect(val);
				}
				mSuite.ForceRefresh = false;
			}
			World.ReplaceUndoableObject(mUnitInWorld.ObjectId, val.ObjectId);
			mUnitInWorld = val;
		}
	}

	private sealed class RefreshModularObjects : ImmediateInteractionGameObjectHit<Sim, Terrain>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, Terrain, RefreshModularObjects>
		{
			protected override string GetInteractionName(Sim a, Terrain target, InteractionObjectPair interaction)
			{
				string text = typeof(UnitType).Name;
				if (!text.EndsWith("y"))
				{
					text += "s";
				}
				return "Refresh All " + text + " on Lot";
			}

			protected override bool Test(Sim a, Terrain target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}

			public override InteractionTestResult Test(ref InteractionInstanceParameters parameters, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return InteractionDefinitionUtilities.FromBool(Queries.CountObjects<UnitType>(LotManager.GetLotAtPoint(parameters.Hit.mPoint)) != 0);
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		private string mLog;

		public sealed override Vector3 GetTargetPosition()
		{
			return Hit.mPoint;
		}

		public sealed override Lot GetTargetLot()
		{
			return LotManager.GetLotAtPoint(Hit.mPoint);
		}

		protected override bool Run()
		{
			UnitType[] objects = Queries.GetObjects<UnitType>(GetTargetLot());
			ShowTNS("Refreshing " + objects.Length + " objects...", log: true);
			UnitType[] array = objects;
			for (int i = 0; i < array.Length; i++)
			{
				UnitType val = array[i];
				try
				{
					val.BuyModeShow();
					if (val.BuyModeIgnore)
					{
						ShowTNS(string.Concat("Deleted bogus unit: ", val, " (", val.Position, ")"), log: true);
						val.Destroy();
						continue;
					}
					val.BuyModeSuite.ForceRefresh = true;
					val.BuyModeSuite.SectionDirty = true;
					val.OnHandToolMovement(cascadeUpdate: false, forceUpdate: true);
					string text = val.OnForceRefresh();
					if (!string.IsNullOrEmpty(text))
					{
						ShowTNS(text, log: true);
					}
					int effectiveSection = val.BuyModeSuite.GetEffectiveSection(val);
					if (effectiveSection != val.Section)
					{
						ShowTNS(string.Concat("Recovered section: ", val, " => ", effectiveSection), log: true);
					}
					val.BuyModeSuite.SwapObject(val, effectiveSection, val.ForwardVector);
				}
				catch (Exception ex)
				{
					ShowTNS(string.Concat("Exception caught refreshing ", val, ", deleting: ", ex.Message), log: true);
					val.Destroy();
				}
			}
			int num = 0;
			do
			{
				num = 0;
				UnitType[] array2 = objects;
				for (int j = 0; j < array2.Length; j++)
				{
					UnitType val2 = array2[j];
					if (!val2.HasBeenDestroyed)
					{
						num++;
					}
				}
				if (num > 0)
				{
					string message = GetInteractionName() + ": " + num + " left to refresh.";
					ShowTNS(message, log: false);
					if (this != null)
					{
						Simulator.Sleep(1u);
					}
					else
					{
						Actor.WaitForExitReason(1f, ExitReason.UserCanceled);
					}
				}
			}
			while (num > 0);
			bool flag = false;
			objects = Queries.GetObjects<UnitType>(GetTargetLot());
			for (int k = 0; k < objects.Length; k++)
			{
				UnitType val3 = objects[k];
				for (int l = k + 1; l < objects.Length; l++)
				{
					UnitType val4 = objects[l];
					if (val4.GetType() == val3.GetType() && (val3.Position - val4.Position).LengthSqr() < 0.01f)
					{
						ShowTNS(string.Concat("Deleted duplicate unit: ", val3, " (", val3.Position, ")"), log: true);
						flag = true;
						val3.Destroy();
					}
				}
			}
			if (flag)
			{
				ShowTNS("Unfortunately we couldn't be sure all patterns were preserved.  Check carefully for mismatched patterns.", log: true);
			}
			ShowTNS(GetInteractionName() + " Complete!", log: true);
			if (num == 0)
			{
				string titleText = GetInteractionName() + " Summary:" + mLog;
				StyledNotification.Format format = new StyledNotification.Format(titleText, StyledNotification.NotificationStyle.kSimTalking);
				StyledNotification.Show(format);
			}
			return num == 0;
		}

		private void ShowTNS(string message, bool log)
		{
			StyledNotification.Format format = new StyledNotification.Format(message, StyledNotification.NotificationStyle.kSimTalking);
			format.mTimeout = 4f;
			StyledNotification.Show(format);
			if (log)
			{
				mLog = mLog + "\n" + message;
			}
		}
	}

	public readonly int SectionCount;

	public UnitType LeftPartner;

	public UnitType RightPartner;

	public ePickupTypeHandTool PickupType;

	public bool SectionDirty;

	public bool ForceRefresh;

	private UnitType[] mSections;

	private bool[] mComplatesSlurped;

	private SwapTask mSwapTask;

	private AlarmHandle mAlarmHandle;

	private SortedList<string, Complate> mOriginalPatterns;

	private SortedList<string, bool> mOriginalStencils;

	private SortedList<string, Complate> mSlurpedPatterns;

	private List<UnitType> mExtraObjectsToDeleteOnDispose;

	private static bool sPostWorldFixupRegistered;

	private static bool sDoingPostWorldFixup;

	private static bool sPostSaveFixupRegistered;

	public SortedList<string, Complate> OriginalPatterns
	{
		get
		{
			mOriginalPatterns = null;
			mOriginalStencils = new SortedList<string, bool>();
			TrySaveComplates(GetUnitInWorld());
			return mOriginalPatterns;
		}
	}

	public SortedList<string, bool> OriginalStencils
	{
		get
		{
			if (mOriginalStencils == null)
			{
				mOriginalPatterns = null;
				mOriginalStencils = new SortedList<string, bool>();
				TrySaveComplates(GetUnitInWorld());
			}
			return mOriginalStencils;
		}
	}

	public SortedList<string, Complate> CurrentPatterns => OriginalPatterns;

	private bool SwapTaskRunning
	{
		get
		{
			if (mSwapTask == null)
			{
				return false;
			}
			return !mSwapTask.Done;
		}
	}

	public string DebugString()
	{
		if (mSections == null)
		{
			return "";
		}
		string text = "|";
		UnitType[] array = mSections;
		for (int i = 0; i < array.Length; i++)
		{
			UnitType val = array[i];
			if (val != null)
			{
				text += val.ToString();
			}
			text += "|";
		}
		return text;
	}

	public int GetEffectiveSection(UnitType inWorldUnit)
	{
		if (mSwapTask == null)
		{
			return inWorldUnit.Section;
		}
		return mSwapTask.GetDesiredSection();
	}

	public Vector3 GetEffectiveForwardVector(UnitType inWorldUnit)
	{
		if (mSwapTask == null)
		{
			return inWorldUnit.ForwardVector;
		}
		return mSwapTask.GetDesiredForwardVector();
	}

	public bool ShouldSwapSection(UnitType inWorldUnit, int desiredSection)
	{
		if (!inWorldUnit.CanSwap(desiredSection))
		{
			return false;
		}
		if (!ForceRefresh)
		{
			return GetEffectiveSection(inWorldUnit) != desiredSection;
		}
		return true;
	}

	static BuyModeSuite()
	{
		RefreshModularObjectsProxy.Interactions.Add(RefreshModularObjects.Singleton);
	}

	public static void StaticInit()
	{
	}

	public BuyModeSuite(UnitType unit, int sectionCount)
	{
		SectionCount = sectionCount;
		mSections = new UnitType[SectionCount];
		mSections[unit.Section] = unit;
		mComplatesSlurped = new bool[SectionCount];
		mComplatesSlurped[unit.Section] = true;
		DesignModeSwap.DesignModeSwapComplete += DesignModeSwapComplete;
	}

	internal void StartDisposeAlarm()
	{
		if (mAlarmHandle == AlarmHandle.kInvalidHandle)
		{
			mAlarmHandle = AlarmManager.Global.AddAlarm(2f, TimeUnit.Seconds, Dispose, "Dispose of BuildBuyCounterSuite", AlarmType.NeverPersisted, null);
		}
		else
		{
			AlarmManager.Global.SetNewAlarmTime(mAlarmHandle, 2f, TimeUnit.Seconds);
		}
	}

	internal void StopDisposeAlarm()
	{
		if (AlarmManager.Global != null)
		{
			AlarmManager.Global.RemoveAlarm(mAlarmHandle);
			mAlarmHandle = AlarmHandle.kInvalidHandle;
		}
	}

	private void AddExtraObjectToDeleteOnDispose(UnitType unit)
	{
		if (unit != null)
		{
			if (mExtraObjectsToDeleteOnDispose == null)
			{
				mExtraObjectsToDeleteOnDispose = new List<UnitType>();
			}
			else if (mExtraObjectsToDeleteOnDispose.Contains(unit))
			{
				return;
			}
			mExtraObjectsToDeleteOnDispose.Add(unit);
		}
	}

	public bool HasToBeDisposed(UnitType unit)
	{
		if (mExtraObjectsToDeleteOnDispose != null)
		{
			return mExtraObjectsToDeleteOnDispose.Contains(unit);
		}
		return false;
	}

	private void DesignModeSwapComplete(ObjectGuid objectId)
	{
		if (mSections == null)
		{
			return;
		}
		UnitType[] array = mSections;
		for (int i = 0; i < array.Length; i++)
		{
			UnitType val = array[i];
			if (val != null && val.ObjectId == objectId)
			{
				ClearSavedComplates();
				TrySaveComplates(val);
				break;
			}
		}
	}

	private void TrySaveComplates(UnitType unit)
	{
		if (unit != null && mOriginalPatterns == null)
		{
			mOriginalPatterns = Complate.ExtractPatterns(unit.ObjectId, mOriginalStencils);
		}
	}

	public void SlurpComplates(UnitType unitToApplyComplatesTo, UnitType unitToSlurpComplatesFrom, bool bUndoable)
	{
		TrySaveComplates(unitToApplyComplatesTo);
		SortedList<string, bool> sortedList = new SortedList<string, bool>();
		SortedList<string, Complate> sortedList2 = Complate.ExtractPatterns(unitToSlurpComplatesFrom.ObjectId, sortedList);
		if (!unitToApplyComplatesTo.BuyModeIgnore && unitToSlurpComplatesFrom.BuyModeSuite != this)
		{
			bool flag = true;
			SortedList<string, Complate> originalPatterns = OriginalPatterns;
			SortedList<string, bool> originalStencils = OriginalStencils;
			foreach (KeyValuePair<string, bool> item in sortedList)
			{
				if (originalStencils.TryGetValue(item.Key, out var value))
				{
					flag = value == item.Value;
					if (!flag)
					{
						break;
					}
				}
			}
			if (flag)
			{
				foreach (KeyValuePair<string, Complate> item2 in sortedList2)
				{
					if (originalPatterns.TryGetValue(item2.Key, out var value2))
					{
						flag = value2.Equals(item2.Value);
						if (!flag)
						{
							break;
						}
					}
				}
			}
			if (flag)
			{
				return;
			}
		}
		bool flag2 = true;
		ResourceKey[] keyTable = ModularBuyModeObjectRegistry.GetKeyTable(unitToApplyComplatesTo);
		if (keyTable != null)
		{
			ResourceKey resourceKey = keyTable[unitToApplyComplatesTo.Section];
			ContentSourceType contentSource = DownloadContent.GetContentSource(resourceKey);
			if (contentSource == ContentSourceType.kContentType_Download)
			{
				string presetString = UserToolUtils.GetPresetString(resourceKey);
				ObjectDesigner.SetPresetInfo(unitToApplyComplatesTo.ObjectId, presetString);
				flag2 = false;
			}
		}
		if (flag2)
		{
			ObjectDesigner.ClearObjectDesignPreset(unitToApplyComplatesTo.ObjectId);
		}
		DesignModeSwap swap = Complate.SetupDesignSwap(unitToApplyComplatesTo.ObjectId, sortedList2, bUndoable, sortedList);
		ApplyDesignModeSwap(unitToApplyComplatesTo, sortedList2, swap);
	}

	public void RevertComplates(UnitType suiteCounter)
	{
		if (mSlurpedPatterns != null)
		{
			SortedList<string, Complate> originalPatterns = OriginalPatterns;
			SortedList<string, bool> originalStencils = OriginalStencils;
			DesignModeSwap swap = Complate.SetupDesignSwap(suiteCounter.ObjectId, originalPatterns, bUndoable: false, originalStencils);
			ApplyDesignModeSwap(suiteCounter, originalPatterns, swap);
		}
	}

	private void ApplyDesignModeSwap(UnitType suiteCounter, SortedList<string, Complate> patterns, DesignModeSwap swap)
	{
		if (swap != null)
		{
			ApplySwap(swap);
			mSlurpedPatterns = patterns;
			for (int i = 0; i < mComplatesSlurped.Length; i++)
			{
				mComplatesSlurped[i] = mSections[i] == suiteCounter;
			}
		}
	}

	private void ApplySwap(DesignModeSwap swap)
	{
		DesignModeSwap.DesignModeSwapComplete -= DesignModeSwapComplete;
		swap.ApplyToObject();
		DesignModeSwap.DesignModeSwapComplete += DesignModeSwapComplete;
	}

	public void ClearSavedComplates()
	{
		mOriginalPatterns = null;
		mOriginalStencils = null;
		mSlurpedPatterns = null;
		for (int i = 0; i < mComplatesSlurped.Length; i++)
		{
			mComplatesSlurped[i] = false;
		}
	}

	public void SwapObject(UnitType unitToReplace, int section)
	{
		SwapObject(unitToReplace, section, unitToReplace.ForwardVector);
	}

	public void SwapObject(UnitType unitToReplace, int section, Vector3 forward)
	{
		if (BlueprintController.IsPreviewing)
		{
			return;
		}
		if (sDoingPostWorldFixup)
		{
			unitToReplace.Section = section;
		}
		else if (unitToReplace.IsOnHandTool)
		{
			SwapObjectInHandTool(unitToReplace, section);
		}
		else
		{
			if (!ShouldSwapSection(unitToReplace, section))
			{
				return;
			}
			if (unitToReplace.BuyModeIgnore && mSections != null)
			{
				for (int i = 0; i < SectionCount; i++)
				{
					_ = "" + i;
					UnitType val = mSections[i];
					if (val != null)
					{
						val.ToString();
						val.Position.ToString();
						_ = val.BuyModeIgnore;
						_ = val.BuyModeIgnore;
					}
				}
			}
			if (mSections == null)
			{
				mSections = new UnitType[SectionCount];
				mSections[unitToReplace.Section] = unitToReplace;
			}
			if (mSwapTask == null)
			{
				mSwapTask = new SwapTask(this, mSections, unitToReplace);
				Simulator.AddObject(mSwapTask);
			}
			StopDisposeAlarm();
			mSwapTask.SetDesiredSection(section, forward);
		}
	}

	private void SwapObjectInHandTool(UnitType unitInHandTool, int newSection)
	{
		if (!ShouldSwapSection(unitInHandTool, newSection))
		{
			return;
		}
		ObjectGuid objectId = unitInHandTool.ObjectId;
		SortedList<string, bool> enabledStencils = new SortedList<string, bool>();
		SortedList<string, Complate> patterns = Complate.ExtractPatterns(objectId, enabledStencils);
		ResourceKey[] keyTable = ModularBuyModeObjectRegistry.GetKeyTable(unitInHandTool);
		ResourceKey kInvalidResourceKey = ResourceKey.kInvalidResourceKey;
		if (keyTable == null)
		{
			string sectionModelName = unitInHandTool.GetSectionModelName(newSection);
			unitInHandTool.SetModel(sectionModelName);
		}
		else
		{
			kInvalidResourceKey = keyTable[newSection];
			BuildBuyProduct product = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Object, kInvalidResourceKey);
			if (product == null)
			{
				product = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Object, unitInHandTool.GetResourceKey());
				return;
			}
			ResourceKey modelResourceKey = product.ModelResourceKey;
			unitInHandTool.SetModel(modelResourceKey);
		}
		ChangeSectionAndReslotObjects(unitInHandTool, newSection);
		ObjectDesigner.ClearObjectDesignPreset(objectId);
		DesignModeSwap designModeSwap = Complate.SetupDesignSwap(objectId, patterns, bUndoable: false, enabledStencils);
		if (designModeSwap != null)
		{
			ApplySwap(designModeSwap);
		}
	}

	public bool Contains(UnitType swingset)
	{
		if (swingset == null || mSections == null)
		{
			return false;
		}
		for (int i = 0; i < mSections.Length; i++)
		{
			if (mSections[i] == swingset)
			{
				return true;
			}
		}
		return false;
	}

	~BuyModeSuite()
	{
		Dispose(fromDtor: true);
	}

	public void Dispose()
	{
		if (ForceRefresh || SwapTaskRunning)
		{
			StartDisposeAlarm();
		}
		else
		{
			Dispose(fromDtor: false);
		}
	}

	private void Dispose(bool fromDtor)
	{
		StopDisposeAlarm();
		DesignModeSwap.DesignModeSwapComplete -= DesignModeSwapComplete;
		if (mSections != null)
		{
			UnitType[] array = mSections;
			foreach (UnitType unit in array)
			{
				DisposeUnit(unit);
			}
		}
		if (mExtraObjectsToDeleteOnDispose != null)
		{
			foreach (UnitType item in mExtraObjectsToDeleteOnDispose)
			{
				DisposeUnit(item);
			}
		}
		if (mSwapTask != null)
		{
			mSwapTask.Stop();
		}
		if (!fromDtor)
		{
			GC.SuppressFinalize(this);
		}
	}

	private void DisposeUnit(UnitType unit)
	{
		if (unit != null && !unit.HasBeenDestroyed)
		{
			unit.BuyModeSuite = null;
			if (unit.BuyModeIgnore)
			{
				Simulator.DestroyObject(unit.ObjectId);
			}
		}
	}

	public UnitType GetUnitInWorld()
	{
		if (mSections == null)
		{
			return null;
		}
		for (int i = 0; i < mSections.Length; i++)
		{
			if (mSections[i] != null && !mSections[i].BuyModeIgnore)
			{
				return mSections[i];
			}
		}
		return null;
	}

	public void SectionChanged(UnitType unit)
	{
		if (mSections == null)
		{
			return;
		}
		for (int i = 0; i < SectionCount; i++)
		{
			if (mSections[i] == unit && unit.Section != i)
			{
				mSections[i] = null;
			}
		}
		mSections[unit.Section] = unit;
	}

	public void OnHandToolPickup(UnitType unit, ePickupTypeHandTool pickupType)
	{
		PickupType = pickupType;
		SectionDirty = true;
	}

	public void OnHandToolPlacement(UnitType unit)
	{
		if (!SwapTaskRunning && !ModularBuyModeObjectRegistry.IsNativeSection(unit))
		{
			ForceRefresh = true;
			SwapObject(unit, unit.Section, unit.ForwardVector);
		}
	}

	public void OnHandToolRotated(UnitType unit)
	{
	}

	public void OnHandToolDeleted(UnitType unit)
	{
	}

	public void OnHandToolHidden(UnitType unit)
	{
		if (PickupType == ePickupTypeHandTool.kPickupTypeCreated || SectionDirty)
		{
			HiddenFlags hiddenFlags = (unit as GameObject).GetHiddenFlags();
			unit.SetHiddenFlags(HiddenFlags.Nothing);
			unit.CacheModularPartners();
			unit.SetHiddenFlags(hiddenFlags);
		}
		UnitType val = mSections[unit.Section];
		if (val != unit)
		{
			unit = val;
		}
		UnitType leftPartner = LeftPartner;
		UnitType rightPartner = RightPartner;
		if (leftPartner != null)
		{
			leftPartner.BuyModeSuite.RightPartner = null;
			if (!leftPartner.BuyModeIgnore)
			{
				leftPartner.BuyModeSuite.SectionDirty = true;
				leftPartner.OnHandToolMovement(cascadeUpdate: false, forceUpdate: true);
			}
		}
		if (rightPartner != null)
		{
			rightPartner.BuyModeSuite.LeftPartner = null;
			if (!rightPartner.BuyModeIgnore)
			{
				rightPartner.BuyModeSuite.SectionDirty = true;
				rightPartner.OnHandToolMovement(cascadeUpdate: false, forceUpdate: true);
			}
		}
	}

	private void ChangeSectionAndReslotObjects(UnitType unitInWorld, int newSection)
	{
		int section = unitInWorld.Section;
		IEnumerable<SlotObjectPair> slottedObjects = unitInWorld.GetSlottedObjects();
		if (slottedObjects != null)
		{
			foreach (SlotObjectPair item in slottedObjects)
			{
				Slot slot = item.Slot;
				Slot slot2 = unitInWorld.MapSlot(slot, section, newSection);
				if (slot2 == Slot.None)
				{
					item.Object.SetObjectToReset();
				}
				else
				{
					item.Object.ParentToSlot(unitInWorld, slot2);
				}
			}
		}
		unitInWorld.Section = newSection;
		if (unitInWorld.Charred)
		{
			unitInWorld.SetMaterial("Burnt");
		}
		SectionChanged(unitInWorld);
	}

	private static void CompleteSwap(UnitType oldUnit, UnitType newUnit)
	{
		if (oldUnit.BuyModeSuite.LeftPartner != null)
		{
			oldUnit.BuyModeSuite.LeftPartner.BuyModeSuite.RightPartner = newUnit;
		}
		if (oldUnit.BuyModeSuite.RightPartner != null)
		{
			oldUnit.BuyModeSuite.RightPartner.BuyModeSuite.LeftPartner = newUnit;
		}
		IEnumerable<SlotObjectPair> slottedObjects = oldUnit.GetSlottedObjects();
		if (slottedObjects != null)
		{
			foreach (SlotObjectPair item in slottedObjects)
			{
				IGameObject gameObject = item.Object;
				UnitType objectWithSlot = newUnit;
				Slot slot = item.Slot;
				int section = oldUnit.Section;
				int section2 = newUnit.Section;
				gameObject.ParentToSlot(objectWithSlot, oldUnit.MapSlot(slot, section, section2));
			}
		}
		bool charred = oldUnit.Charred;
		newUnit.Charred = charred;
		UnitType oldUnit2 = oldUnit;
		newUnit.CompleteSwap(oldUnit2);
	}

	public static void OnCreation(UnitType unit)
	{
		ResourceKey[] keyTable = ModularBuyModeObjectRegistry.GetKeyTable(unit);
		if (keyTable != null)
		{
			ResourceKey resourceKey = unit.GetResourceKey();
			if (resourceKey == ResourceKey.kInvalidResourceKey)
			{
				unit.Section = 0;
			}
			else
			{
				int num = keyTable.Length;
				for (int i = 0; i < num; i++)
				{
					if (keyTable[i] == resourceKey)
					{
						unit.Section = i;
					}
				}
			}
		}
		if (!sPostWorldFixupRegistered)
		{
			ModularBuyModeObjectRegistry.PostLoad = (VoidEventHandler)Delegate.Combine(ModularBuyModeObjectRegistry.PostLoad, new VoidEventHandler(PostWorldFixup));
			ModularBuyModeObjectRegistry.PreExit = (VoidEventHandler)Delegate.Combine(ModularBuyModeObjectRegistry.PreExit, new VoidEventHandler(PreExitFixup));
			sPostWorldFixupRegistered = true;
		}
		if (!GameStates.IsBuyState)
		{
			unit.BuyModeSuite.mSections = null;
			unit.BuyModeSuite.Dispose();
			unit.BuyModeSuite = null;
		}
	}

	private static void PostWorldFixup()
	{
		ModularBuyModeObjectRegistry.PostLoad = (VoidEventHandler)Delegate.Remove(ModularBuyModeObjectRegistry.PostLoad, new VoidEventHandler(PostWorldFixup));
		sPostWorldFixupRegistered = false;
		sDoingPostWorldFixup = true;
		UnitType[] objects = Queries.GetObjects<UnitType>();
		for (int i = 0; i < objects.Length; i++)
		{
			UnitType obj = objects[i];
			ResourceKey[] keyTable = ModularBuyModeObjectRegistry.GetKeyTable(obj);
			if (keyTable == null)
			{
				obj.BuyModeSuite.SectionDirty = true;
				obj.OnHandToolMovement(cascadeUpdate: false, forceUpdate: true);
			}
			obj.OnWorldLoad();
		}
		sDoingPostWorldFixup = false;
	}

	public static void OnLoad(UnitType unit)
	{
		if (!sPostSaveFixupRegistered)
		{
			ModularBuyModeObjectRegistry.PostLoad = (VoidEventHandler)Delegate.Combine(ModularBuyModeObjectRegistry.PostLoad, new VoidEventHandler(PostSaveFixup));
			ModularBuyModeObjectRegistry.PreExit = (VoidEventHandler)Delegate.Combine(ModularBuyModeObjectRegistry.PreExit, new VoidEventHandler(PreExitFixup));
			sPostSaveFixupRegistered = true;
		}
	}

	private static void PostSaveFixup()
	{
		ModularBuyModeObjectRegistry.PostLoad = (VoidEventHandler)Delegate.Remove(ModularBuyModeObjectRegistry.PostLoad, new VoidEventHandler(PostSaveFixup));
		sPostSaveFixupRegistered = false;
		UnitType[] objects = Queries.GetObjects<UnitType>();
		for (int i = 0; i < objects.Length; i++)
		{
			UnitType val = objects[i];
			val.OnSaveLoad();
		}
	}

	private static void PreExitFixup()
	{
		ModularBuyModeObjectRegistry.PreExit = (VoidEventHandler)Delegate.Remove(ModularBuyModeObjectRegistry.PreExit, new VoidEventHandler(PreExitFixup));
		UnitType[] objects = Queries.GetObjects<UnitType>();
		for (int i = 0; i < objects.Length; i++)
		{
			UnitType val = objects[i];
			val.OnExitBuildBuyMode();
		}
	}
}
