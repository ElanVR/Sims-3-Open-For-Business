using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.PetSystems;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;

namespace Sims3.Gameplay.Objects.CookingObjects;

public abstract class PreparedFood : GameObject, ISpoilable, IThrowAwayable, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent, IPreparedFood, IAllowCatchFlies
{
	public class Debug_SpoilNow : ImmediateInteraction<Sim, PreparedFood>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ActorlessInteractionDefinition<Sim, PreparedFood, Debug_SpoilNow>
		{
			protected override string GetInteractionName(Sim a, PreparedFood target, InteractionObjectPair interaction)
			{
				return "Make spoiled";
			}

			protected override bool Test(Sim a, PreparedFood target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (!target.IsSpoiled && target.CookingProcess != null)
				{
					return target.CookingProcess.Quality != Quality.Horrifying;
				}
				return false;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.ForceSpoil();
			return true;
		}
	}

	private float mTimeOfCreation;

	private AlarmHandle mSpoilageAlarm;

	private float mSpoilageTimeLeft = -1f;

	private VisualEffect mSpoiledEffectHandle;

	private ReactionBroadcaster mDisgustedBroadcaster;

	private bool areFliesSpawned;

	protected CookingProcess mCookingProcess;

	[TunableComment("Broadcaster for spoiled food to add disgusted.")]
	[Tunable]
	private static ReactionBroadcasterParams kDisgustedBroadcastParams = new ReactionBroadcasterParams();

	[Tunable]
	[TunableComment("The base time for how long food takes to spoil, in hours.")]
	private static float kBaseTimeToNextFoodSpoilageStage = 8f;

	public static float kInvalidSpoilageTime = -1f;

	public string Key
	{
		get
		{
			if (mCookingProcess == null || mCookingProcess.Recipe == null)
			{
				return string.Empty;
			}
			return mCookingProcess.Recipe.Key;
		}
	}

	public CookingProcess CookingProcess
	{
		get
		{
			return mCookingProcess;
		}
		set
		{
			mCookingProcess = value;
		}
	}

	public bool isSlotRoute => false;

	public bool EnableCatchFlies
	{
		get
		{
			if (IsSpoiled)
			{
				return areFliesSpawned;
			}
			return false;
		}
	}

	public virtual float BaseTimeToNextSpoilageStage => kBaseTimeToNextFoodSpoilageStage;

	public bool IsRecycleable
	{
		get
		{
			if (CookingProcess != null)
			{
				if ((!(this is Snack) || !(CookingProcess.RecipeKey == "IceCream")) && !(CookingProcess.RecipeKey == "Juice"))
				{
					return HasFoodLeft();
				}
				if (!HasFoodLeft())
				{
					return true;
				}
			}
			return false;
		}
	}

	public float TimeOfCreation => mTimeOfCreation;

	public bool IsSpoiled
	{
		get
		{
			if (CookingProcess != null)
			{
				return CookingProcess.IsSpoiled;
			}
			return false;
		}
	}

	public virtual void StopVFX()
	{
	}

	public void OnRecipeUninstalled()
	{
		Destroy();
	}

	public virtual void InitializeForRecipe(Recipe recipe, bool dontSpoil)
	{
		if (!dontSpoil)
		{
			AddSpoilageAlarm();
		}
	}

	public override void Dispose()
	{
		base.Dispose();
		RemoveAlarm(mSpoilageAlarm);
		StopSpoiledVFX();
		if (mDisgustedBroadcaster != null)
		{
			mDisgustedBroadcaster.Dispose();
			mDisgustedBroadcaster = null;
		}
	}

	public override bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
	{
		if (base.ExportContent(resKeyTable, objIdTable, writer))
		{
			if (mCookingProcess != null)
			{
				return mCookingProcess.ExportContent(resKeyTable, objIdTable, writer);
			}
			return true;
		}
		return false;
	}

	public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		bool flag = base.ImportContent(resKeyTable, objIdTable, reader);
		if (flag)
		{
			mCookingProcess = new CookingProcess();
			if (mCookingProcess.ImportContent(resKeyTable, objIdTable, reader))
			{
				if (mCookingProcess.Quality != Quality.Horrifying)
				{
					AddSpoilageAlarm();
				}
				if (mCookingProcess.IsSpoiled)
				{
					StartSpoiledVFX();
				}
			}
			else
			{
				mCookingProcess = null;
			}
		}
		return flag;
	}

	public override void OnHandToolUndoPlacedFailed()
	{
		if (Sim.ActiveActor != null)
		{
			Sim.ActiveActor.Inventory.TryToAdd(this);
		}
	}

	public abstract bool HasFoodLeft();

	public bool ShouldBeThrownAway()
	{
		if (Parent is IBuffetTable)
		{
			return false;
		}
		if (!IsSpoiled && HasFoodLeft())
		{
			if (LotCurrent != null)
			{
				return LotCurrent.Household == null;
			}
			return false;
		}
		return true;
	}

	public void ThrowAwayImmediately()
	{
		Destroy();
	}

	public override void Destroy()
	{
		EventTracker.SendEvent(EventTypeId.kCleanedOrThrewAwayObject);
		base.Destroy();
	}

	public void AddSpoilageAlarm()
	{
		mTimeOfCreation = SimClock.ElapsedTime(TimeUnit.Minutes);
		AddSpoilageAlarm(BaseTimeToNextSpoilageStage);
	}

	public void RemoveSpoilageAlarm()
	{
		RemoveAlarm(mSpoilageAlarm);
		mSpoilageAlarm = AlarmHandle.kInvalidHandle;
	}

	public void AddSpoilageAlarm(float timeToSpoil)
	{
		if (CookingProcess == null || CookingProcess.Recipe == null || CookingProcess.Recipe.CanSpoil)
		{
			RemoveAlarm(mSpoilageAlarm);
			mSpoilageAlarm = AddAlarm(timeToSpoil, TimeUnit.Hours, ForceSpoil, ToString() + " - Spoilage alarm", AlarmType.AlwaysPersisted);
		}
	}

	private void FoodSpoilageAlarmHandler()
	{
		ForceSpoil();
	}

	public void ForceSpoil()
	{
		StopVFX();
		CookingProcess.IsSpoiled = true;
		CookingProcess.Quality = GetNextSpoilageState();
		if (this is ServingContainer servingContainer)
		{
			servingContainer.CreateDirtyReactionBroadcaster();
		}
		bool flag = IsInFridge();
		float time = (flag ? (BaseTimeToNextSpoilageStage * GetFridgeSpoilageMultiplier()) : BaseTimeToNextSpoilageStage);
		if (CookingProcess.Quality != Quality.Horrifying)
		{
			mSpoilageAlarm = AddAlarm(time, TimeUnit.Hours, ForceSpoil, ToString() + " - Spoilage alarm", AlarmType.AlwaysPersisted);
		}
		else
		{
			mSpoilageAlarm = AlarmHandle.kInvalidHandle;
		}
		if (ItemComp == null)
		{
			return;
		}
		if (flag)
		{
			if (ItemComp.InventoryParent.Owner is SharedFridgeInventory sharedFridgeInventory)
			{
				sharedFridgeInventory.FoodSpoiledCallback(this);
			}
		}
		else if (ItemComp.InventoryParent == null)
		{
			StartSpoiledVFX();
		}
		mDisgustedBroadcaster = new ReactionBroadcaster(this, kDisgustedBroadcastParams, AddDisgustedBuff, ExitDisgustedRegion);
		if (ItemComp.InventoryParent != null && ItemComp.InventoryParent.Owner is Sim)
		{
			ItemComp.InventoryParent.UpdateBuffCounters(new BuffNames[1] { BuffNames.Disgusted }, ReactionTypes.Retch, 1, this);
		}
	}

	private void AddDisgustedBuff(Sim s, ReactionBroadcaster rb)
	{
		PreparedFood preparedFood = rb.BroadcastingObject as PreparedFood;
		if (preparedFood.IsInFridge() || !preparedFood.IsSpoiled || s.HasTrait(TraitNames.Slob) || s.HasTrait(TraitNames.StinkySim))
		{
			return;
		}
		if (!s.BuffManager.HasElement(BuffNames.Disgusted))
		{
			if (!s.IsPet)
			{
				s.PlayReaction(ReactionTypes.SmellsBad, ReactionSpeed.Immediate);
			}
			else
			{
				s.InteractionQueue.Add(PetReactions.ReactNeutralPet.Singleton.CreateInstance(rb.BroadcastingObject as GameObject, s, new InteractionPriority(InteractionPriorityLevel.NonCriticalNPCBehavior), isAutonomous: true, cancellableByPlayer: false));
			}
		}
		s.BuffManager.AddElementPaused(BuffNames.Disgusted, Origin.FromDisgustingFood, rb.BroadcastingObject.ObjectId.Value);
	}

	private void ExitDisgustedRegion(Sim s, ReactionBroadcaster rb)
	{
		s.BuffManager.UnpauseBuff(BuffNames.Disgusted, rb.BroadcastingObject.ObjectId.Value);
	}

	private Quality GetNextSpoilageState()
	{
		switch (CookingProcess.Quality)
		{
		case Quality.Bad:
			return Quality.Foul;
		case Quality.Foul:
			return Quality.Putrid;
		case Quality.Horrifying:
		case Quality.Putrid:
			return Quality.Horrifying;
		default:
			return Quality.Bad;
		}
	}

	public void CheckForEatSpoiledFoodBuffs(Sim actor)
	{
		if (CookingProcess.IsSpoiled && !actor.TraitManager.HasElement(TraitNames.Slob) && !actor.TraitManager.HasElement(TraitNames.StinkySim))
		{
			actor.BuffManager.AddElement(BuffNames.Nauseous, Origin.FromDisgustingFood);
		}
	}

	public void StartSpoiledVFX()
	{
		StopSpoiledVFX();
		string text = "";
		if (CookingProcess.Quality == Quality.Bad)
		{
			text = ((!(this is ServingContainerGroup)) ? ServingContainer.kPlateStinkFXName : ServingContainer.kPlatterStinkFXName);
		}
		else if (CookingProcess.Quality == Quality.Foul)
		{
			text = ((!(this is ServingContainerGroup)) ? ServingContainer.kPlateFliesFXName : ServingContainer.kPlatterFliesFXName);
			areFliesSpawned = true;
		}
		else
		{
			text = ((!(this is ServingContainerGroup)) ? ServingContainer.kPlateFliesHeavyFXName : ServingContainer.kPlatterFliesHeavyFXName);
			areFliesSpawned = true;
		}
		if (text.Length > 0)
		{
			mSpoiledEffectHandle = VisualEffect.Create(text);
			if (mSpoiledEffectHandle != null)
			{
				mSpoiledEffectHandle.ParentTo(this, Slot.FXJoint_0);
				mSpoiledEffectHandle.Start();
			}
		}
	}

	public void StopSpoiledVFX()
	{
		if (mSpoiledEffectHandle != null)
		{
			mSpoiledEffectHandle.Stop(VisualEffect.TransitionType.HardTransition);
			mSpoiledEffectHandle.Dispose();
			mSpoiledEffectHandle = null;
		}
		areFliesSpawned = false;
	}

	public float GetFridgeSpoilageMultiplier()
	{
		SharedFridgeInventory sharedFridgeInventory = null;
		if (ItemComp != null && ItemComp.InventoryParent != null && ItemComp.InventoryParent.Owner is SharedFridgeInventory)
		{
			sharedFridgeInventory = ItemComp.InventoryParent.Owner as SharedFridgeInventory;
		}
		else if (LotCurrent.Household != null)
		{
			sharedFridgeInventory = LotCurrent.Household.SharedFridgeInventory;
		}
		return sharedFridgeInventory?.FridgeSpoilageMultiplier ?? 1f;
	}

	public void UpdateSpoilageTime(bool bInFridge, float fridgeMultiplier)
	{
		float timeLeft = GetTimeLeft(mSpoilageAlarm, TimeUnit.Hours);
		if (timeLeft > 0f)
		{
			float num = 0f;
			num = ((!bInFridge) ? (timeLeft / fridgeMultiplier) : (timeLeft * fridgeMultiplier));
			if (num < 0f)
			{
				mSpoilageTimeLeft = timeLeft;
				RemoveAlarm(mSpoilageAlarm);
				mSpoilageAlarm = AlarmHandle.kInvalidHandle;
			}
			else
			{
				SetNewAlarmTime(mSpoilageAlarm, num, TimeUnit.Hours);
			}
		}
		else if (mSpoilageTimeLeft > 0f && !bInFridge)
		{
			AddSpoilageAlarm(mSpoilageTimeLeft);
			mSpoilageTimeLeft = -1f;
		}
	}

	public void UpdateSpoilageTimeFromFridge(float previousSpoilageMultiplier, float newSpoilageMultiplier)
	{
		if (previousSpoilageMultiplier == newSpoilageMultiplier)
		{
			return;
		}
		if (mSpoilageAlarm != AlarmHandle.kInvalidHandle)
		{
			float timeLeft = GetTimeLeft(mSpoilageAlarm, TimeUnit.Hours);
			timeLeft /= previousSpoilageMultiplier;
			timeLeft *= newSpoilageMultiplier;
			if (timeLeft < 0f)
			{
				mSpoilageTimeLeft = timeLeft / newSpoilageMultiplier;
				RemoveAlarm(mSpoilageAlarm);
				mSpoilageAlarm = AlarmHandle.kInvalidHandle;
			}
			else
			{
				SetNewAlarmTime(mSpoilageAlarm, timeLeft, TimeUnit.Hours);
			}
		}
		else if (previousSpoilageMultiplier < 0f && newSpoilageMultiplier > 0f && mSpoilageTimeLeft > 0f)
		{
			AddSpoilageAlarm(mSpoilageTimeLeft * newSpoilageMultiplier);
			mSpoilageTimeLeft = -1f;
		}
	}

	public void Unspoil()
	{
		if (CookingProcess != null)
		{
			CookingProcess.IsSpoiled = false;
			CookingProcess.Quality = Quality.Neutral;
		}
		StopSpoiledVFX();
		if (this is ServingContainer servingContainer)
		{
			servingContainer.RemoveDirtyReactionBroadcaster();
		}
		if (mDisgustedBroadcaster != null)
		{
			mDisgustedBroadcaster.Dispose();
			mDisgustedBroadcaster = null;
		}
		AddSpoilageAlarm();
	}

	public bool IsInFridge()
	{
		bool result = false;
		if (ItemComp != null && ItemComp.InventoryParent != null && ItemComp.InventoryParent.Owner is SharedFridgeInventory)
		{
			result = true;
		}
		return result;
	}

	public float GetTimeToNextSpoilageState()
	{
		if (mSpoilageAlarm != AlarmHandle.kInvalidHandle)
		{
			if (IsInFridge())
			{
				SharedFridgeInventory sharedFridgeInventory = ItemComp.InventoryParent.Owner as SharedFridgeInventory;
				return GetTimeLeft(mSpoilageAlarm, TimeUnit.Hours) / sharedFridgeInventory.FridgeSpoilageMultiplier;
			}
			return GetTimeLeft(mSpoilageAlarm, TimeUnit.Hours);
		}
		if (mSpoilageTimeLeft > 0f)
		{
			return mSpoilageTimeLeft;
		}
		return kInvalidSpoilageTime;
	}
}
