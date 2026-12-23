using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems.Children;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Sims3.Gameplay.ActorSystems
{
	[Persistable]
	public class InteractionQueue : IDisposable
	{
		public delegate bool ShouldPrecede(InteractionInstance instanceA, InteractionInstance instanceB);

		public delegate void QueueChangedCallback();

		[Persistable]
		private class PropDestroyer
		{
			public InteractionInstance i;

			public ObjectGuid id;

			public Slot slot;

			public void Callback()
			{
				if (!i.InstanceActor.HasBeenDestroyed && Sims3.SimIFace.Objects.IsValid(id))
				{
					Simulator.DestroyObject(id);
				}
			}
		}

		private class PutDownFailed
		{
			public InteractionInstance i;

			public InteractionInstance ii;

			public IGameObject obj;

			public void Callback(Sim s, float f)
			{
				if (obj.Parent == s)
				{
					OnError(s, string.Concat(s.Name, ": Interaction ", i.GetType().FullName, " left an object in the Sim's hand: ", obj, ".  Attempting to put down that object failed: ", ii));
				}
			}
		}

		private const int kAbsoluteMaximumInteractionQueueEntries = 200;

		private const int kMaximumNumberOfPushedInteractionsThatGetCleanedUp = 3;

		private List<InteractionInstance> mInteractionList = new List<InteractionInstance>(kUserMaxLength + 2);

		private Stack<InteractionInstance> mRunningInteractions = new Stack<InteractionInstance>(kUserMaxLength + 2);

		private float mCurrentInteractionTimeRemaining;

		private Sim mActor;

		private bool mInteractionTimerRunning;

		private bool mIsHeadInteractionLocked;

		private bool mIsHeadInteractionActive;

		private InteractionInstance mCurrentTransitionInteraction;

		private InteractionInstance mBabyOrToddlerTransitionTargetInteraction;

		[TunableComment("Float: If the number of minutes remaining in the interaction is <= to this, the Sim will not exit to autosolve.")]
		[Tunable]
		private static float kMaxMinutesRemainingNotToAutosolve = 10f;

		[Tunable]
		[TunableComment("Float: If the Sim is in an interaction using fun exit and their fun is >= to this value, they will not return to this interaction if interrupted")]
		private static float kFunInteractionReturnThreshold = 99f;

		[Tunable]
		[TunableComment("Range:  1-10  Description:  Number of visible interactions the player can enqueue.")]
		public static int kUserMaxLength = 8;

		[Tunable]
		public static bool kApplyLocalToddlerCareRulesToUserDirectedActions = false;

		public static bool sDebugShowInteractions = false;

		public IEnumerable<InteractionInstance> InteractionList
		{
			get
			{
				return mInteractionList;
			}
		}

		public InteractionInstance TransitionInteraction
		{
			get
			{
				return mCurrentTransitionInteraction;
			}
		}

		public int Count
		{
			get
			{
				return mInteractionList.Count;
			}
		}

		public InteractionInstance RunningInteraction
		{
			get
			{
				if (mRunningInteractions.Count == 0)
				{
					return null;
				}
				return mRunningInteractions.Peek();
			}
		}

		public event QueueChangedCallback QueueChanged;

		public bool IsRunning(InteractionInstance ii, bool includeHeadInteraction)
		{
			if (ii == null)
			{
				return false;
			}
			if (mRunningInteractions.Contains(ii))
			{
				return true;
			}
			if (includeHeadInteraction && GetHeadInteraction() == ii)
			{
				return true;
			}
			return false;
		}

		public bool IsRunning(InteractionDefinition def, bool includeHeadInteraction)
		{
			if (def == null)
			{
				return false;
			}
			foreach (InteractionInstance mRunningInteraction in mRunningInteractions)
			{
				if (mRunningInteraction.InteractionDefinition == def)
				{
					return true;
				}
			}
			if (includeHeadInteraction)
			{
				InteractionInstance headInteraction = GetHeadInteraction();
				if (headInteraction != null && headInteraction.InteractionDefinition == def)
				{
					return true;
				}
			}
			return false;
		}

		public InteractionQueue()
		{
		}

		public InteractionQueue(Sim actor)
		{
			mActor = actor;
		}

		~InteractionQueue()
		{
			Dispose(true);
		}

		public virtual void Dispose()
		{
			Dispose(false);
		}

		private void Dispose(bool bFromDtor)
		{
			if (mInteractionList != null)
			{
				OnReset();
				while (mInteractionList.Count > 0)
				{
					RemoveInteraction(0, false);
				}
			}
			if (!bFromDtor)
			{
				GC.SuppressFinalize(this);
			}
		}

		public void OnLoadFixup()
		{
			int num = 0;
			while (num < mInteractionList.Count)
			{
				if (mInteractionList[num] == null || !mInteractionList[num].InteractionObjectPair.IsValidPostLoad)
				{
					mInteractionList.RemoveAt(num);
				}
				else
				{
					num++;
				}
			}
			Stack<InteractionInstance> stack = new Stack<InteractionInstance>();
			while (mRunningInteractions.Count > 0)
			{
				InteractionInstance interactionInstance = mRunningInteractions.Pop();
				if (interactionInstance != null && interactionInstance.InteractionObjectPair.IsValidPostLoad)
				{
					stack.Push(interactionInstance);
				}
			}
			while (stack.Count > 0)
			{
				mRunningInteractions.Push(stack.Pop());
			}
			bool flag = false;
			foreach (InteractionInstance mRunningInteraction in mRunningInteractions)
			{
				if (!mRunningInteraction.OnLoadFixup())
				{
					flag = true;
				}
			}
			foreach (InteractionInstance mInteraction in mInteractionList)
			{
				if (!mRunningInteractions.Contains(mInteraction) && !mInteraction.OnLoadFixup())
				{
					flag = true;
				}
			}
			if (flag && mActor != null)
			{
				mActor.SetObjectToReset();
			}
		}

		private bool AddInteraction(InteractionInstance entry, bool ForceNext)
		{
			if (!ForceNext || mInteractionList.Count == 0)
			{
				return InsertInteraction(entry, mInteractionList.Count);
			}
			if (mCurrentTransitionInteraction != null && mCurrentTransitionInteraction.GroupId == entry.GroupId)
			{
				int i;
				for (i = 0; i < mInteractionList.Count; i++)
				{
					InteractionInstance interactionInstance = mInteractionList[i];
					if (interactionInstance.GroupId != entry.GroupId || !interactionInstance.MustRun)
					{
						break;
					}
				}
				return InsertInteraction(entry, i);
			}
			int j = 0;
			if (mIsHeadInteractionLocked)
			{
				j = 1;
			}
			bool flag = mInteractionList[0].GroupId == entry.GroupId;
			if (flag && entry.MustRun)
			{
				for (; j < mInteractionList.Count; j++)
				{
					InteractionInstance interactionInstance2 = mInteractionList[j];
					if (interactionInstance2.GroupId != entry.GroupId || !interactionInstance2.MustRun)
					{
						break;
					}
				}
			}
			else
			{
				for (; j < mInteractionList.Count && mInteractionList[j].MustRun; j++)
				{
					if (flag && mInteractionList[j].GroupId != entry.GroupId)
					{
						return false;
					}
				}
			}
			return InsertInteraction(entry, j);
		}

		private bool InsertInteraction(InteractionInstance entry, int index)
		{
			if (entry.Autonomous && entry.InstanceActor.IsSelectable)
			{
				EventTracker.SendEvent(new GuidEvent<ulong>(EventTypeId.kSelectableSimAutonomousActionInsertedIntoQueue, null, entry.GroupId));
			}
			if (mInteractionList.Count >= 200)
			{
				mActor.SetObjectToReset();
				throw new ApplicationException("Too many interaction queue entries (" + mInteractionList.Count + ") and trying to insert " + entry);
			}
			mActor.Autonomy.AssignTraitDeterminingLastDecision(entry.InteractionObjectPair);
			if (entry == null)
			{
				return false;
			}
			if (entry.InstanceActor != null)
			{
				Sim instanceActor = entry.InstanceActor;
				Sim mActor2 = mActor;
			}
			if (!entry.Test())
			{
				entry.CallCallbackOnFailure(entry.InstanceActor);
				return false;
			}
			mInteractionList.Insert(index, entry);
			entry.OnAddedToQueue();
			RemoveLowerPriorityInteractions();
			entry.InteractionPriorityChangedCallback = RemoveLowerPriorityInteractions;
			if (QueueChanged != null)
			{
				QueueChanged();
			}
			return true;
		}

		public void RemoveGoHomeInteractions(bool forceRemoveAll)
		{
			List<InteractionInstance> list = new List<InteractionInstance>(mInteractionList);
			for (int num = list.Count - 1; num >= 0; num--)
			{
				InteractionInstance interactionInstance = list[num];
				if ((forceRemoveAll || (!interactionInstance.MustRun && interactionInstance.CancellableByPlayer)) && (interactionInstance is GoHome || interactionInstance is Sim.GoToVirtualHome))
				{
					RemoveInteractionByRef(interactionInstance);
				}
			}
		}

		public bool Add(InteractionInstance entry)
		{
			return AddInteraction(entry, false);
		}

		public bool AddNext(InteractionInstance entry)
		{
			return AddInteraction(entry, true);
		}

		private bool DoesQueueContainDuplicateInteraction(InteractionInstance instance)
		{
			Type type = instance.InteractionDefinition.GetType();
			foreach (InteractionInstance mInteraction in mInteractionList)
			{
				if (mInteraction.InstanceActor == instance.InstanceActor && mInteraction.Target == instance.Target && mInteraction.InteractionDefinition.GetType() == type)
				{
					return true;
				}
			}
			return false;
		}

		private bool IsPossibleToAddInteraction(InteractionInstance instance)
		{
			if (mInteractionList.Count > 1 && instance.GetPriority().CompareTo(mInteractionList[1].GetPriority()) != 1)
			{
				return false;
			}
			return true;
		}

		public bool AddAfterCheckingForDuplicates(InteractionInstance instance)
		{
			if (!DoesQueueContainDuplicateInteraction(instance))
			{
				return Add(instance);
			}
			return false;
		}

		public bool AddNextIfPossible(InteractionInstance instance)
		{
			if (IsPossibleToAddInteraction(instance))
			{
				return AddInteraction(instance, true);
			}
			return false;
		}

		public bool AddNextIfPossibleAfterCheckingForDuplicates(InteractionInstance instance)
		{
			if (IsPossibleToAddInteraction(instance) && !DoesQueueContainDuplicateInteraction(instance))
			{
				return AddInteraction(instance, true);
			}
			return false;
		}

		public bool AddNext(InteractionInstance entry, ShouldPrecede orderFn)
		{
			int i = 0;
			if (mIsHeadInteractionLocked)
			{
				i = 1;
			}
			if (mInteractionList.Count > 0)
			{
				ulong groupId = mInteractionList[0].GroupId;
				for (; i < mInteractionList.Count; i++)
				{
					InteractionInstance interactionInstance = mInteractionList[i];
					if ((!interactionInstance.MustRun || interactionInstance.GroupId != groupId) && orderFn(entry, interactionInstance))
					{
						break;
					}
				}
			}
			return InsertInteraction(entry, i);
		}

		public bool ReplaceInteraction(InteractionInstance entry, int index)
		{
			CancelNthInteraction(index);
			return InsertInteraction(entry, index);
		}

		public bool TryPushAsContinuation(InteractionInstance trigger, InteractionInstance continuation)
		{
			return PushAsContinuation(trigger, continuation, true, false);
		}

		public bool TryPushAsContinuation(InteractionInstance trigger, InteractionDefinition continuationDefinition)
		{
			InteractionInstance inst = PushAsContinuation(trigger, continuationDefinition, trigger.Target, true, false);
			return HasInteraction(inst);
		}

		public bool TryPushAsContinuation(InteractionInstance trigger, InteractionDefinition continuationDefinition, IGameObject target)
		{
			InteractionInstance inst = PushAsContinuation(trigger, continuationDefinition, target, true, false);
			return HasInteraction(inst);
		}

		public bool PushAsContinuation(InteractionInstance instance, bool mustRun)
		{
			return PushAsContinuation(null, instance, mustRun, true);
		}

		public InteractionInstance PushAsContinuation(InteractionDefinition interactionDefinition, IGameObject target, bool bCancellableByPlayer, InteractionPriority priority, bool mustRun)
		{
			return PushAsContinuation(interactionDefinition, target, bCancellableByPlayer, priority, mustRun, true);
		}

		public InteractionInstance PushAsContinuation(InteractionDefinition interactionDefinition, IGameObject target, bool bCancellableByPlayer, InteractionPriority priority, bool mustRun, bool assertOnFail)
		{
			InteractionInstance headInteraction = GetHeadInteraction();
			bool flag = priority.Level <= InteractionPriorityLevel.Autonomous;
			if (headInteraction != null)
			{
				flag = headInteraction.Autonomous;
			}
			InteractionFlags interactionFlags = InteractionFlags.Continuation;
			if (flag)
			{
				interactionFlags |= InteractionFlags.Autonomous | InteractionFlags.TriggeringInteractionAutonomous;
			}
			if (!bCancellableByPlayer)
			{
				interactionFlags |= InteractionFlags.Uncancellable;
			}
			InteractionInstanceParameters parameters = new InteractionInstanceParameters(new InteractionObjectPair(interactionDefinition, target), mActor, priority, AutonomySearchType.None, interactionFlags);
			InteractionInstance interactionInstance = interactionDefinition.CreateInstanceFromParameters(ref parameters);
			if (interactionInstance != null)
			{
				PushAsContinuation(null, interactionInstance, mustRun, assertOnFail);
				return interactionInstance;
			}
			return null;
		}

		public bool PushAsContinuation(InteractionInstance triggeringInteraction, InteractionInstance instance, bool mustRun, bool assertOnFail)
		{
			InteractionInstance headInteraction = mCurrentTransitionInteraction;
			if (headInteraction == null && mIsHeadInteractionLocked)
			{
				headInteraction = GetHeadInteraction();
			}
			instance.SetAsContinuation(triggeringInteraction, headInteraction, mustRun, assertOnFail);
			return AddNext(instance);
		}

		public InteractionInstance PushAsContinuation(InteractionDefinition interactionDefinition, IGameObject target, bool mustRun)
		{
			return PushAsContinuation(interactionDefinition, target, true, mActor.InheritedPriority(), mustRun, true);
		}

		public InteractionInstance PushAsContinuation(InteractionInstance triggeringInteraction, InteractionDefinition interactionDefinition, IGameObject target, bool mustRun, bool assertOnFail)
		{
			InteractionInstance interactionInstance = InteractionUtil.CreateInstance(triggeringInteraction, interactionDefinition, target, mActor);
			PushAsContinuation(triggeringInteraction, interactionInstance, mustRun, assertOnFail);
			return interactionInstance;
		}

		public void FireQueueChanged()
		{
			if (QueueChanged != null)
			{
				QueueChanged();
			}
		}

		public static void OnInteractionPriorityChanged(InteractionQueue queue)
		{
			queue.RemoveLowerPriorityInteractions();
		}

		public bool ProcessOneInteraction()
		{
			if (mCurrentTransitionInteraction != null)
			{
				CleanupInteraction(mCurrentTransitionInteraction, true, false);
			}
			mCurrentTransitionInteraction = null;
			if (mRunningInteractions.Count != 0)
			{
				OnReset();
			}
			if (mInteractionList.Count == 0)
			{
				return false;
			}
			if (mInteractionList[0].Target == null)
			{
				DeQueue(false);
				return false;
			}
			InsertInteractionsToHandleBabiesAndToddlers();
			mIsHeadInteractionLocked = true;
			if (mInteractionList.Count == 0)
			{
				return false;
			}
			Sim sim = mActor;
			InteractionInstance interactionInstance = mInteractionList[0];
			if (interactionInstance.Autonomous && mActor.Autonomy.IsRunningLocalAutonomy && !mActor.IsActiveSim && (mActor.IsSelectable || RandomUtil.GetFloat(100f) < Sim.AutonomyThoughtBalloonPercentageChance) && interactionInstance.InteractionObjectPair.Tradeoff != null)
			{
				CommodityKind physicalOrTraitMotive = sim.Motives.GetPhysicalOrTraitMotive(interactionInstance.InteractionObjectPair.Tradeoff);
				sim.ShowBalloonForMotive(ThoughtBalloonTypes.kThoughtBalloon, ThoughtBalloonPriority.Low, ThoughtBalloonDuration.Short, ThoughtBalloonCooldown.None, ThoughtBalloonAxis.kNeutral, physicalOrTraitMotive, interactionInstance.Target);
			}
			if (mActor.Posture != null)
			{
				int num = 4;
				bool flag = false;
				int num2 = 10;
				mActor.PlayRouteFailFrequency = Sim.RouteFailFrequency.PlayRouteFailNextTimeOnly;
				List<InteractionObjectPair> list = new List<InteractionObjectPair>();
				while (num > 0 && num2 > 0)
				{
					if (!interactionInstance.Autonomous)
					{
						interactionInstance.Target.ClearBlockTime();
						if (mActor.Posture.Container != null)
						{
							mActor.Posture.Container.ClearBlockTime();
						}
					}
					mActor.ClearExitReasons();
					if (!interactionInstance.Target.PreTransition(interactionInstance))
					{
						interactionInstance.PostureTransitionFailed(false);
						OnValidInteractionFailed(interactionInstance);
						mActor.PlayRouteFailFrequency = Sim.RouteFailFrequency.AlwaysPlayRouteFail;
						return false;
					}
					InteractionInstance interactionInstance2 = null;
					if (interactionInstance.Target is IGlass && mActor.SimDescription.IsBonehilda)
					{
						interactionInstance.PosturePreconditions = null;
					}
					interactionInstance2 = ((interactionInstance.PosturePreconditions != null || mActor.Posture is IHaveCustomTransitionForNullPosturePreconditions) ? mActor.Posture.GetTransition(interactionInstance) : mActor.Posture.GetStandingTransition());
					if (interactionInstance2 == null)
					{
						num = 0;
					}
					else
					{
						if (num == 4 && !RunTest(interactionInstance))
						{
							OnValidInteractionFailed(interactionInstance);
							mActor.PlayRouteFailFrequency = Sim.RouteFailFrequency.AlwaysPlayRouteFail;
							return false;
						}
						if (list.Contains(interactionInstance2.InteractionObjectPair))
						{
							CleanupInteraction(interactionInstance2, false, false);
							num--;
							continue;
						}
						list.Add(interactionInstance2.InteractionObjectPair);
						mActor.ClearExitReasons();
						mCurrentTransitionInteraction = interactionInstance2;
						flag = false;
						try
						{
							if (interactionInstance.Target != null && interactionInstance.Target.Parent != mActor)
							{
								mActor.LookAtManager.SetInteractionLookAt(interactionInstance.Target as GameObject, Sim.LookAtInterestingnessOfTargetWhenRunningTransition, LookAtJointFilter.HeadBones);
							}
							flag = interactionInstance2.RunInteractionWithoutCleanup();
						}
						finally
						{
							mActor.ClearSynchronizationData();
							CleanupInteraction(interactionInstance2, false, flag);
							mCurrentTransitionInteraction = null;
						}
						if (interactionInstance.Target == null || interactionInstance.Target.HasBeenDestroyed)
						{
							mIsHeadInteractionLocked = false;
							mActor.PlayRouteFailFrequency = Sim.RouteFailFrequency.AlwaysPlayRouteFail;
							return false;
						}
						if (flag && GetHeadInteraction() != interactionInstance)
						{
							mIsHeadInteractionLocked = false;
							mActor.PlayRouteFailFrequency = Sim.RouteFailFrequency.AlwaysPlayRouteFail;
							return false;
						}
						if (flag && mActor.HasExitReason(ExitReason.SuspensionRequested))
						{
							DeQueue(false);
							mActor.PlayRouteFailFrequency = Sim.RouteFailFrequency.AlwaysPlayRouteFail;
							return false;
						}
						if (mActor.HasExitReason(ExitReason.CancelExternal))
						{
							if (!(mActor.Posture is IDoNotGoToStandingOnTransitionFailed))
							{
								InteractionInstance standingTransition = mActor.Posture.GetStandingTransition();
								if (standingTransition != null)
								{
									standingTransition.Hidden = true;
									AddNext(standingTransition);
								}
							}
							interactionInstance.PostureTransitionFailed(flag);
							OnValidInteractionFailed(interactionInstance);
							mActor.PlayRouteFailFrequency = Sim.RouteFailFrequency.AlwaysPlayRouteFail;
							return false;
						}
						if (!flag)
						{
							if (ShouldUpdateBlockTime(interactionInstance2))
							{
								interactionInstance2.Target.UpdateBlockTime();
							}
							num = 4;
						}
					}
					num--;
					num2--;
				}
				mActor.PlayRouteFailFrequency = Sim.RouteFailFrequency.AlwaysPlayRouteFail;
				if (!mActor.Posture.Satisfies(interactionInstance.PosturePreconditions, interactionInstance.Target, mActor.Posture.GetRequiredCheck()))
				{
					interactionInstance.PostureTransitionFailed(flag);
					OnValidInteractionFailed(interactionInstance);
					return false;
				}
			}
			if (!RunTest(interactionInstance))
			{
				OnValidInteractionFailed(interactionInstance);
				return false;
			}
			if (sim != null)
			{
				interactionInstance.CallCallbackOnStart(sim);
			}
			mActor.ClearExitReasons();
			mIsHeadInteractionActive = true;
			bool flag2 = interactionInstance.RunInteractionWithoutCleanup();
			mActor.ClearSynchronizationData();
			if (!Simulator.CheckYieldingContext(false))
			{
				throw new ResetException();
			}
			if (sim.HasExitReason(ExitReason.CancelledByPosture) && !mActor.Posture.HasBeenCanceled)
			{
				mActor.Posture.CancelPosture(mActor);
			}
			if (!interactionInstance.WasInUse && sim.OnlyHasExitReason(ExitReason.ObjectInUse))
			{
				interactionInstance.WasInUse = true;
			}
			if (!flag2 && ShouldUpdateBlockTime(interactionInstance))
			{
				interactionInstance.Target.UpdateBlockTime();
			}
			if (flag2 && sim.IsSelectable)
			{
				EventTracker.SendEvent(new InteractionSuccessEvent(EventTypeId.kInteractionSuccess, sim, interactionInstance.Target, interactionInstance.InteractionObjectPair));
			}
			DeQueue(flag2);
			if (interactionInstance.ShouldReenque)
			{
				ConsiderReenqueing(interactionInstance);
			}
			PutDownCarriedObjects(interactionInstance);
			if (mInteractionList.Count == 0)
			{
				mActor.QueueIdleLogic();
			}
			return flag2;
		}

		private void OnValidInteractionFailed(InteractionInstance i)
		{
			if (i.Autonomous && ShouldUpdateBlockTime(i))
			{
				i.Target.UpdateBlockTime();
			}
			DeQueue(false);
			PutDownCarriedObjects(i);
		}

		private bool ShouldUpdateBlockTime(InteractionInstance i)
		{
			return i.IsTargetValid() && !i.Cancelled && i.InstanceActor.HasExitReason(ExitReason.CausesBlocking);
		}

		private void PutDownCarriedObjects(InteractionInstance i)
		{
			if (mInteractionList.Count != 0 && i.GroupId == mInteractionList[0].GroupId)
			{
				return;
			}
			Sim sim = mActor;
			if (sim.Posture.Satisfies(CommodityKind.CarryingObject, null))
			{
				return;
			}
			if (sim.Parent is Sim && !(sim.Posture is BeingCarriedPosture) && !sim.IsInRidingPosture && !(sim.Posture is BeingCarriedPetPosture))
			{
				string msg = mActor.Name + ": Interaction " + i.GetType().FullName + " left a Sim being carried with no posture.";
				OnError(sim, msg);
			}
			Slot rightHand = Sim.ContainmentSlots.RightHand;
			ObjectGuid objectGuid = Slots.GetContainedObject(mActor.ObjectId, (uint)rightHand);
			bool flag = false;
			ObjectGuid[] children = Slots.GetChildren(mActor.ObjectId, rightHand);
			foreach (ObjectGuid objectGuid2 in children)
			{
				if (!(objectGuid2 != objectGuid))
				{
					continue;
				}
				GameObject gameObject = GameObject.GetObject(objectGuid2);
				if (gameObject != null)
				{
					if (objectGuid == ObjectGuid.InvalidObjectGuid)
					{
						objectGuid = objectGuid2;
						Slots.DetachFromSlot(objectGuid);
						Slots.AttachToSlot(objectGuid, mActor.ObjectId, (uint)rightHand, true);
					}
					else
					{
						flag = true;
					}
					if (ChildUtils.ToddlerCarrySlot == rightHand)
					{
						continue;
					}
					Sim sim2 = gameObject as Sim;
					if (sim2 != null && sim2.SimDescription.Toddler)
					{
						gameObject.ParentToSlot(mActor, ChildUtils.ToddlerCarrySlot);
						if (objectGuid == objectGuid2)
						{
							flag = false;
							objectGuid = ObjectGuid.InvalidObjectGuid;
						}
					}
				}
				else
				{
					PropDestroyer propDestroyer = new PropDestroyer();
					propDestroyer.i = i;
					propDestroyer.id = objectGuid2;
					propDestroyer.slot = rightHand;
					AlarmManager.Global.AddAlarm(1f, TimeUnit.Minutes, propDestroyer.Callback, "Prop Destroy Callback", AlarmType.DeleteOnReset, mActor);
				}
			}
			if (flag)
			{
				OnError(mActor, "Interaction " + i.GetType().FullName + " left multiple objects parented to the Sim's hand.");
			}
			if (objectGuid == ObjectGuid.InvalidObjectGuid)
			{
				Sim sim3 = mActor.GetContainedObject(ChildUtils.ToddlerCarrySlot) as Sim;
				if (sim3 != null)
				{
					objectGuid = sim3.ObjectId;
				}
			}
			if (objectGuid != ObjectGuid.InvalidObjectGuid)
			{
				GameObject gameObject2 = GameObject.GetObject(objectGuid);
				Sim sim4 = gameObject2 as Sim;
				if (gameObject2 == null)
				{
					World.ObjectSetHiddenFlags(objectGuid, uint.MaxValue);
					Slots.DetachFromSlot(objectGuid);
					Simulator.DestroyObject(objectGuid);
				}
				else if (sim4 != null)
				{
					if (sim4.IsHuman && sim.CarryingChildPosture == null)
					{
						BeingCarriedPosture beingCarriedPosture = sim4.Posture as BeingCarriedPosture;
						if (beingCarriedPosture == null)
						{
							sim4.SetObjectToReset();
							OnError(sim, mActor.Name + ": Interaction " + i.GetType().FullName + " left a child in the Sim's hand with no being carried posture on the child!  Resetting parent and child.");
						}
						else
						{
							CarryingChildPosture posture = new CarryingChildPosture(sim, sim4, sim4.Posture.CurrentStateMachine);
							sim.Posture = posture;
							sim.LoopIdle();
						}
					}
				}
				else if (mActor.CarryStateMachine != null)
				{
					InteractionInstance interactionInstance = null;
					PutDownFailed putDownFailed = new PutDownFailed();
					if (gameObject2 is ICustomCarryable)
					{
						ICustomCarryable customCarryable = gameObject2 as ICustomCarryable;
						interactionInstance = customCarryable.PutDownHeldObject(sim, putDownFailed.Callback);
					}
					else if (gameObject2.ItemComp != null && !(gameObject2 is ISpoilable) && ((gameObject2.GetOwnerLot() != null && gameObject2.GetOwnerLot() == mActor.LotHome) || mActor.LotHome == mActor.LotCurrent))
					{
						if (gameObject2.ItemComp.InventoryParent != null)
						{
							gameObject2.ItemComp.InventoryParent.RemoveByForce(gameObject2);
						}
						interactionInstance = PutInInventory.Singleton.CreateInstanceWithCallbacks(gameObject2, mActor, mActor.InheritedPriority(), false, true, null, null, putDownFailed.Callback);
					}
					else if (gameObject2 is ICarryable)
					{
						interactionInstance = CarrySystem.PutDownHeldObject.Singleton.CreateInstanceWithCallbacks(gameObject2, mActor, mActor.InheritedPriority(), false, true, null, null, putDownFailed.Callback);
					}
					if (interactionInstance == null)
					{
						OnError(mActor, mActor.Name + ": Interaction " + i.GetType().FullName + " left a non-carryable object in the Sim's hand with a carry state machine: " + gameObject2);
					}
					else
					{
						interactionInstance.MustRun = true;
						interactionInstance.SetPriority(new InteractionPriority(InteractionPriorityLevel.ESRB));
						interactionInstance.Hidden = true;
						putDownFailed.i = i;
						putDownFailed.ii = interactionInstance;
						putDownFailed.obj = gameObject2;
						AddNext(interactionInstance);
					}
				}
				else if (!(gameObject2 is CaneProp))
				{
					OnError(sim, mActor.Name + ": Interaction " + i.GetType().FullName + " left an object in the Sim's hand with no carry state machine: " + gameObject2);
				}
			}
			else if (mActor.CarryStateMachine != null)
			{
				mActor.CarryStateMachine = null;
			}
		}

		private static void OnError(Sim actor, string msg)
		{
			throw new ApplicationException(msg);
		}

		private bool RunTest(InteractionInstance i)
		{
			if (i.IsTargetValid())
			{
				return i.Test();
			}
			return false;
		}

		public void PushRunningInteraction(InteractionInstance ii)
		{
			mRunningInteractions.Push(ii);
		}

		public void PopRunningInteraction(InteractionInstance ii)
		{
			if (mRunningInteractions.Count != 0 && ii == RunningInteraction)
			{
				mRunningInteractions.Pop();
			}
		}

		private void RemoveLowerPriorityInteractions()
		{
			int num = mInteractionList.Count - 1;
			if (num <= 0)
			{
				return;
			}
			List<ulong> list = new List<ulong>();
			InteractionInstance interactionInstance = mInteractionList[num];
			for (int num2 = num - 1; num2 >= 0; num2--)
			{
				bool flag = false;
				InteractionInstance interactionInstance2 = mInteractionList[num2];
				if (!interactionInstance2.MustRun && interactionInstance.GroupId != interactionInstance2.GroupId && (!interactionInstance.PartOfGoHereSituation || !interactionInstance2.PartOfGoHereSituation))
				{
					if (interactionInstance.GetPriority().CompareTo(interactionInstance2.GetPriority()) > 0)
					{
						flag = true;
					}
					else if (interactionInstance.ShouldReplace(interactionInstance2))
					{
						flag = true;
					}
				}
				if (flag)
				{
					list.Add(interactionInstance2.Id);
				}
				else
				{
					interactionInstance = interactionInstance2;
				}
			}
			foreach (ulong item in list)
			{
				CancelInteraction(item, ExitReason.HigherPriorityNext);
			}
		}

		public void DeQueue(bool succeeded)
		{
			mInteractionTimerRunning = false;
			mIsHeadInteractionActive = false;
			mIsHeadInteractionLocked = false;
			bool flag = mInteractionList.Count == 0;
			RemoveInteraction(0, succeeded);
			if (!flag && mInteractionList.Count == 0)
			{
				mActor.Autonomy.SetTimeInteractionQueueBecameEmpty();
			}
		}

		public bool IsInteractionCancellableByPlayer(ulong id)
		{
			foreach (InteractionInstance mInteraction in mInteractionList)
			{
				if (id == mInteraction.Id && mInteraction.CancellableByPlayer)
				{
					return true;
				}
			}
			return false;
		}

		public bool CancelInteraction(ulong id)
		{
			EventTracker.SendEvent(EventTypeId.kInteractionCanceled);
			return CancelInteraction(id, ExitReason.UserCanceled);
		}

		public bool CancelInteraction(ulong id, ExitReason reasonToExit)
		{
			int num = 0;
			foreach (InteractionInstance mInteraction in mInteractionList)
			{
				if (id == mInteraction.Id)
				{
					CancelNthInteraction(num, false, reasonToExit);
					return true;
				}
				num++;
			}
			return false;
		}

		public void CancelInteractionByType(InteractionDefinition id)
		{
			Type type = id.GetType();
			foreach (InteractionInstance mInteraction in mInteractionList)
			{
				if (mInteraction.InteractionDefinition.GetType() == type)
				{
					RemoveInteractionByRef(mInteraction);
					break;
				}
			}
		}

		public void CancelAllInteractionsByType(InteractionDefinition id)
		{
			Type type = id.GetType();
			List<InteractionInstance> list = new List<InteractionInstance>(mInteractionList);
			foreach (InteractionInstance item in list)
			{
				if (item.InteractionDefinition.GetType() == type)
				{
					RemoveInteractionByRef(item);
				}
			}
		}

		public void CancelInteraction(InteractionInstance interactionInstance, bool succeeded)
		{
			ExitReason reasonToExit = ((!succeeded) ? ExitReason.CanceledByScript : ExitReason.Finished);
			int num = mInteractionList.IndexOf(interactionInstance);
			if (num < 0 || num >= mInteractionList.Count)
			{
				if (!mRunningInteractions.Contains(interactionInstance))
				{
					bool cancelled = interactionInstance.Cancelled;
					return;
				}
				num = 0;
			}
			CancelNthInteraction(num, succeeded, reasonToExit);
		}

		public void CancelPosture(Sim actor)
		{
			Posture posture = actor.Posture;
			if (posture != null)
			{
				posture.CancelPosture(actor);
			}
		}

		public void CancelSocializing(Sim actor)
		{
			Posture posture = actor.Posture;
			if (posture != null)
			{
				posture.CancelSocializing(actor);
			}
		}

		public void CancelNthInteraction(int index)
		{
			CancelNthInteraction(index, false, ExitReason.UserCanceled);
		}

		public void CancelNthInteraction(int index, bool succeeded, ExitReason reasonToExit)
		{
			if (index > 0 && mInteractionList.Count > index && IsRunning(mInteractionList[index], false))
			{
				index = 0;
			}
			if (!succeeded)
			{
				mInteractionList[index].Cancelled = true;
				mInteractionList[index].CancelledReason = reasonToExit;
			}
			FireQueueChanged();
			if (IsRunning(mInteractionList[index], true) && (mIsHeadInteractionLocked || mCurrentTransitionInteraction != null))
			{
				mActor.AddExitReason(reasonToExit);
			}
			else
			{
				RemoveInteraction(index, false);
			}
		}

		private void ImmediatelyStopInteraction(ulong id)
		{
			int num = 0;
			foreach (InteractionInstance mInteraction in mInteractionList)
			{
				if (id == mInteraction.Id)
				{
					RemoveInteraction(num, true, true);
					break;
				}
				num++;
			}
		}

		private void RemoveInteraction(int index, bool succeeded)
		{
			RemoveInteraction(index, false, succeeded);
		}

		private void RemoveInteraction(int index, bool stopImmediately, bool succeeded)
		{
			if (index >= 0 && index < mInteractionList.Count)
			{
				InteractionInstance interactionInstance = mInteractionList[index];
				if (mIsHeadInteractionLocked && index == 0)
				{
					throw new ApplicationException("Sim: " + interactionInstance.InstanceActor.SimDescription.FullName + " is removing head interaction: " + interactionInstance.GetInteractionName() + " while it is locked.");
				}
				interactionInstance.OnRemovedFromQueue(index == 0);
				mInteractionList.RemoveAt(index);
				if (!interactionInstance.InstanceActor.HasExitReason(ExitReason.SuspensionRequested))
				{
					CleanupInteraction(interactionInstance, stopImmediately, succeeded);
				}
				if (succeeded || mBabyOrToddlerTransitionTargetInteraction == interactionInstance || mInteractionList.Count == 0)
				{
					mBabyOrToddlerTransitionTargetInteraction = null;
				}
				if (QueueChanged != null)
				{
					QueueChanged();
				}
			}
		}

		private void CleanupInteraction(InteractionInstance i, bool stopImmediately, bool succeeded)
		{
			if (i.InteractionObjectPair == null)
			{
				return;
			}
			InteractionInstance linkedInteractionInstance = i.LinkedInteractionInstance;
			if (linkedInteractionInstance != null)
			{
				i.LinkedInteractionInstance = null;
				Sim instanceActor = linkedInteractionInstance.InstanceActor;
				if (instanceActor != null && !instanceActor.HasBeenDestroyed)
				{
					if (instanceActor.InteractionQueue.IsRunning(linkedInteractionInstance, false) && stopImmediately)
					{
						instanceActor.SetObjectToReset();
					}
					else
					{
						instanceActor.InteractionQueue.CancelInteraction(linkedInteractionInstance, succeeded);
					}
				}
			}
			if (succeeded && !stopImmediately)
			{
				i.CallCallbackOnCompletion(mActor);
			}
			else
			{
				i.CallCallbackOnFailure(mActor);
			}
			i.Cleanup();
		}

		public void RemoveInteractionByRef(InteractionInstance instance)
		{
			int num = -1;
			if (IsRunning(instance, true))
			{
				num = 0;
			}
			else
			{
				for (int i = 0; i < mInteractionList.Count; i++)
				{
					if (num != -1)
					{
						break;
					}
					InteractionInstance interactionInstance = mInteractionList[i];
					if (interactionInstance == instance)
					{
						num = i;
					}
				}
			}
			switch (num)
			{
			case 0:
				if (mIsHeadInteractionLocked)
				{
					if (!mActor.HasExitReason(ExitReason.UserCanceled))
					{
						mActor.AddExitReason(ExitReason.CanceledByScript);
					}
					break;
				}
				goto default;
			default:
				RemoveInteraction(num, false);
				break;
			case -1:
				break;
			}
		}

		public void PurgeInteractions(GameObject obj)
		{
			if (mInteractionList.Count == 0)
			{
				return;
			}
			List<InteractionInstance> list = new List<InteractionInstance>();
			for (int i = 0; i < mInteractionList.Count; i++)
			{
				if (mInteractionList[i].Target == obj)
				{
					list.Add(mInteractionList[i]);
				}
			}
			foreach (InteractionInstance item in list)
			{
				RemoveInteractionByRef(item);
			}
		}

		public void RemoveAutoSolveInteractionsWhichAreNoLongerValid()
		{
			List<InteractionInstance> list = new List<InteractionInstance>();
			foreach (InteractionInstance mInteraction in mInteractionList)
			{
				if (mInteraction.AutoSolve && mInteraction != GetCurrentInteraction() && mInteraction.Target != null && mInteraction.Target.LotCurrent != mActor.LotCurrent)
				{
					list.Add(mInteraction);
				}
			}
			foreach (InteractionInstance item in list)
			{
				CancelInteraction(item, false);
			}
		}

		public void OnReset()
		{
			mIsHeadInteractionLocked = false;
			mIsHeadInteractionActive = false;
			List<InteractionInstance> list = new List<InteractionInstance>();
			if (mCurrentTransitionInteraction != null)
			{
				list.Add(mCurrentTransitionInteraction);
				mCurrentTransitionInteraction = null;
			}
			if (mBabyOrToddlerTransitionTargetInteraction != null)
			{
				list.Add(mBabyOrToddlerTransitionTargetInteraction);
				mBabyOrToddlerTransitionTargetInteraction = null;
			}
			while (mRunningInteractions.Count > 0)
			{
				list.Add(mRunningInteractions.Pop());
			}
			int num = 0;
			while (mInteractionList.Count > 0 && num < 3)
			{
				List<InteractionInstance> list2 = new List<InteractionInstance>(mInteractionList);
				foreach (InteractionInstance item in list2)
				{
					ImmediatelyStopInteraction(item.Id);
					list.Remove(item);
				}
				foreach (InteractionInstance item2 in list)
				{
					item2.Cleanup();
				}
				list.Clear();
				num++;
			}
			mInteractionList.Clear();
		}

		public InteractionInstance GetCurrentInteraction()
		{
			if (!mIsHeadInteractionActive || mInteractionList.Count == 0)
			{
				return null;
			}
			return mInteractionList[0];
		}

		public bool HasInteraction(InteractionInstance inst)
		{
			return mInteractionList.Contains(inst);
		}

		public bool HasInteractionOfType(InteractionDefinition id)
		{
			Type type = id.GetType();
			foreach (InteractionInstance mInteraction in mInteractionList)
			{
				if (mInteraction.InteractionDefinition.GetType() == type)
				{
					return true;
				}
			}
			return false;
		}

		public bool HasInteractionOfType(Type type)
		{
			foreach (InteractionInstance mRunningInteraction in mRunningInteractions)
			{
				if (Reflection.IsTypeAssignableFrom(type, mRunningInteraction.GetType()) || Reflection.IsTypeAssignableFrom(type, mRunningInteraction.InteractionDefinition.GetType()))
				{
					return true;
				}
			}
			foreach (InteractionInstance mInteraction in mInteractionList)
			{
				if (!mRunningInteractions.Contains(mInteraction) && (Reflection.IsTypeAssignableFrom(type, mInteraction.GetType()) || Reflection.IsTypeAssignableFrom(type, mInteraction.InteractionDefinition.GetType())))
				{
					return true;
				}
			}
			return false;
		}

		public bool HasInteractionOfTypeAndTarget(InteractionDefinition id, GameObject target)
		{
			Type type = id.GetType();
			foreach (InteractionInstance mInteraction in mInteractionList)
			{
				if (mInteraction.InteractionDefinition.GetType() == type && mInteraction.InteractionObjectPair != null && mInteraction.InteractionObjectPair.Target == target)
				{
					return true;
				}
			}
			return false;
		}

		public bool HasInteractionOfSocialActionKey(string key, ref InteractionInstance instance)
		{
			foreach (InteractionInstance mInteraction in mInteractionList)
			{
				if (mInteraction.IsSocialInteraction)
				{
					SocialInteractionA.Definition definition = mInteraction.InteractionDefinition as SocialInteractionA.Definition;
					if (definition != null && definition.ActionKey == key)
					{
						instance = mInteraction;
						return true;
					}
				}
			}
			return false;
		}

		public bool HasInteractionOfPriorityOrAbove(InteractionPriority priority)
		{
			foreach (InteractionInstance mInteraction in mInteractionList)
			{
				if (mInteraction.GetPriority() >= priority)
				{
					return true;
				}
			}
			return false;
		}

		public bool IsInteractionQueueEmpty()
		{
			return mInteractionList.Count == 0;
		}

		public bool IsInteractionRunning()
		{
			if (!mIsHeadInteractionActive)
			{
				return mCurrentTransitionInteraction != null;
			}
			return true;
		}

		public bool IsInteractionRunning(InteractionInstance ii)
		{
			if (mCurrentTransitionInteraction != ii)
			{
				return GetCurrentInteraction() == ii;
			}
			return true;
		}

		public bool IsHeadInteractionAutonomous()
		{
			InteractionInstance headInteraction = GetHeadInteraction();
			if (headInteraction != null)
			{
				return headInteraction.Autonomous;
			}
			if (mCurrentTransitionInteraction != null)
			{
				return mCurrentTransitionInteraction.Autonomous;
			}
			if (mActor.IsInBeingRiddenPosture)
			{
				BeingRiddenPosture beingRiddenPosture = mActor.Posture as BeingRiddenPosture;
				if (beingRiddenPosture.Container is Sim)
				{
					Sim sim = beingRiddenPosture.Container as Sim;
					return sim.InteractionQueue.IsHeadInteractionAutonomous();
				}
			}
			return true;
		}

		public InteractionInstance GetHeadInteraction()
		{
			if (mInteractionList.Count == 0)
			{
				return null;
			}
			return mInteractionList[0];
		}

		public InteractionInstance GetInteractionSatisfying(CommodityKind commodity)
		{
			foreach (InteractionInstance mInteraction in mInteractionList)
			{
				if (mInteraction.SatisfiesCommodity(commodity))
				{
					return mInteraction;
				}
			}
			return null;
		}

		public InteractionInstance GetNextInteraction()
		{
			if (mInteractionList.Count > 1)
			{
				return mInteractionList[1];
			}
			return null;
		}

		public bool QueueEmptyAfter(InteractionInstance ii)
		{
			if (!mActor.HasExitReason() && TransitionInteraction == null)
			{
				return GetNextInteraction() == null;
			}
			return false;
		}

		public void UpdateTimer(float timePassed)
		{
			if (mInteractionTimerRunning && mInteractionList.Count != 0)
			{
				mCurrentInteractionTimeRemaining -= timePassed;
				if (mCurrentInteractionTimeRemaining <= 0f)
				{
					mActor.AddExitReason(ExitReason.Finished);
				}
			}
		}

		public void CancelUserDirectedInteractions()
		{
			for (int num = mInteractionList.Count - 1; num >= 0; num--)
			{
				InteractionInstance interactionInstance = mInteractionList[num];
				if (interactionInstance.GetInteractionParameters().UserDirected)
				{
					CancelNthInteraction(num);
				}
			}
		}

		public void CancelAutonomousInteractions()
		{
			for (int num = mInteractionList.Count - 1; num >= 0; num--)
			{
				InteractionInstance interactionInstance = mInteractionList[num];
				if (interactionInstance.Autonomous)
				{
					CancelNthInteraction(num);
				}
			}
		}

		public void CancelAllInteractions()
		{
			for (int num = mInteractionList.Count - 1; num >= 0; num--)
			{
				InteractionInstance interactionInstance = mInteractionList[num];
				CancelNthInteraction(num);
			}
		}

		private int GetFirstFreeIndexAfter(InteractionInstance instance)
		{
			if (instance == null)
			{
				return 0;
			}
			ulong groupId = instance.GroupId;
			int num = 0;
			bool flag = false;
			foreach (InteractionInstance mInteraction in mInteractionList)
			{
				if (!flag)
				{
					if (mInteraction == instance)
					{
						flag = true;
					}
				}
				else if (mInteraction.MustRun || mInteraction.GroupId != groupId)
				{
					break;
				}
				num++;
			}
			return num;
		}

		private int GetInsertionPointAfter(InteractionInstance instance)
		{
			int num = GetFirstFreeIndexAfter(instance);
			for (int i = num; i < mInteractionList.Count; i++)
			{
				if (mInteractionList[i].Prioritized)
				{
					num = i + 1;
				}
			}
			return num;
		}

		private void ConsiderReenqueing(InteractionInstance instance)
		{
			if (instance.Cancelled)
			{
				return;
			}
			Tradeoff tradeoff = instance.InteractionObjectPair.Tradeoff;
			if (tradeoff == null || !tradeoff.FunExit || !(mActor.Motives.GetValue(CommodityKind.Fun) >= kFunInteractionReturnThreshold))
			{
				int insertionPointAfter = GetInsertionPointAfter(GetHeadInteraction());
				if (insertionPointAfter != 0)
				{
					instance.Resume();
					InsertInteraction(instance, insertionPointAfter);
				}
			}
		}

		public bool PrioritizeInteraction(InteractionInstance instance)
		{
			InteractionInstance interactionInstance = ((TransitionInteraction == null) ? GetCurrentInteraction() : GetHeadInteraction());
			if (interactionInstance == instance)
			{
				return true;
			}
			if (interactionInstance != null && interactionInstance.ActiveStage is TimedStage)
			{
				float num = interactionInstance.ActiveStage.PortionComplete(mActor.CurrentInteraction);
				float num2 = interactionInstance.ActiveStage.TotalTime();
				if (num > 0f && num2 > 0f)
				{
					float num3 = num2 - num * num2;
					if (num3 <= kMaxMinutesRemainingNotToAutosolve)
					{
						return false;
					}
				}
			}
			if (!mInteractionList.Remove(instance))
			{
				return false;
			}
			int insertionPointAfter = GetInsertionPointAfter(interactionInstance);
			mInteractionList.Insert(insertionPointAfter, instance);
			if (interactionInstance != null)
			{
				mActor.AddExitReason(ExitReason.InterruptionRequested);
				Tradeoff tradeoff = interactionInstance.InteractionObjectPair.Tradeoff;
				if (tradeoff != null && tradeoff.Interruptible)
				{
					interactionInstance.ShouldReenque = true;
				}
			}
			instance.Prioritized = true;
			if (QueueChanged != null)
			{
				QueueChanged();
			}
			return true;
		}

		public bool CanPlayerQueue()
		{
			return GetNumVisibleInteractions() < kUserMaxLength;
		}

		public int GetNumVisibleInteractions()
		{
			InteractionInstance headInstance;
			return GetNumAndHeadVisibleInteraction(out headInstance);
		}

		public int GetNumAndHeadVisibleInteraction(out InteractionInstance headInstance)
		{
			headInstance = null;
			int num = 0;
			ulong num2 = ulong.MaxValue;
			foreach (InteractionInstance mInteraction in mInteractionList)
			{
				if (mInteraction.GroupId != num2 && !mInteraction.Hidden)
				{
					if (headInstance == null)
					{
						headInstance = mInteraction;
					}
					num++;
				}
				num2 = mInteraction.GroupId;
			}
			return num;
		}

		private void InsertInteractionsToHandleBabiesAndToddlers()
		{
			DaycareTransportSituation daycareTransportSituation = DaycareSituation.GetDaycareSituationForSim(mActor) as DaycareTransportSituation;
			if (daycareTransportSituation != null || mBabyOrToddlerTransitionTargetInteraction != null)
			{
				return;
			}
			Sim sim = mActor;
			InteractionInstance interactionInstance = mInteractionList[0];
			Lot targetLot = interactionInstance.GetTargetLot();
			LotLocation location = LotLocation.Invalid;
			World.GetLotLocation(interactionInstance.GetTargetPosition(), ref location);
			int mRoom = location.mRoom;
			int mLevel = location.mLevel;
			if (interactionInstance.Target == mActor || interactionInstance.Target == mActor.Posture.Container)
			{
				return;
			}
			ItemComponent itemComp = interactionInstance.Target.ItemComp;
			if ((itemComp != null && itemComp.InventoryParent != null && itemComp.InventoryParent.Owner == sim) || TryLocalToddlerCareRules(sim, interactionInstance, targetLot, mLevel, mRoom) || interactionInstance is Terrain.GoHereWith || (interactionInstance is Terrain.TeleportMeHere && !(interactionInstance is Terrain.TeleporterTeleportMe)))
			{
				return;
			}
			PreconditionOptions posturePreconditions = interactionInstance.PosturePreconditions;
			bool flag = posturePreconditions != null && posturePreconditions.ContainsPosture(CommodityKind.CarryingChild);
			Lot lotHome = sim.LotHome;
			bool flag2 = lotHome == sim.LotCurrent;
			if (flag2 && lotHome != null && lotHome.HasVirtualResidentialSlots)
			{
				flag2 = !sim.IsInPublicResidentialRoom;
			}
			CarryingChildPosture carryingChildPosture = sim.CarryingChildPosture;
			if (carryingChildPosture != null && carryingChildPosture.Child.Household == sim.Household && !flag2 && !flag)
			{
				if (ShouldTakeBabyOrToddlerWithUsTo(interactionInstance))
				{
					float num = (mActor.Position - interactionInstance.GetTargetPosition()).LengthSqr();
					float num2 = 0.99f;
					float num3 = 9.01f;
					if (!(num < num2) && !(num > num3))
					{
						return;
					}
					Route route = sim.CreateRoute();
					int[] validRooms = new int[1] { interactionInstance.Target.RoomId };
					route.PlanToPointRadialRange(interactionInstance.GetTargetPosition(), 1f, 3f, RouteDistancePreference.NoPreference, RouteOrientationPreference.NoPreference, targetLot.LotId, validRooms);
					if (route.PlanResult.Succeeded())
					{
						float num4 = (route.GetDestPoint() - mActor.Position).LengthSqr();
						if (num4 >= 0.0025000002f)
						{
							Terrain.GoHere goHere = Terrain.GoHere.OtherLotWithCarriedChildSingleton.CreateInstance(Terrain.Singleton, mActor, interactionInstance.GetPriority(), interactionInstance.Autonomous, true) as Terrain.GoHere;
							goHere.SetDestination(route.PlanResult.mDestination, false);
							InsertBabyOrToddlerTransition(goHere);
						}
					}
					return;
				}
				if (targetLot != lotHome || (lotHome.HasVirtualResidentialSlots && mActor.IsInPublicResidentialRoom && !targetLot.IsRoomPublic(mRoom)))
				{
					InsertTakeBabyOrToddlerHome(sim, interactionInstance);
					return;
				}
			}
			if ((interactionInstance.Autonomous || CaregiverRoutingMonitor.TreatPlayerSimsLikeNPCs) && sim.SimDescription.TeenOrAbove && sim.Household != null && sim.Household.LotHome != null && sim.InheritedPriority().Level < InteractionPriorityLevel.ESRB)
			{
				bool flag3 = false;
				bool flag4 = false;
				if (targetLot == null || targetLot.IsResidentialLot)
				{
					flag4 = true;
				}
				else
				{
					MetaAutonomyTuning tuning = MetaAutonomyManager.GetTuning(interactionInstance.GetTargetLot().GetMetaAutonomyVenueType());
					if (tuning != null)
					{
						flag3 = tuning.BabiesCanVisit;
						flag4 = tuning.ToddlersCanVisit;
					}
				}
				if (flag3 || flag4)
				{
					foreach (Sim sim2 in sim.Household.Sims)
					{
						if ((!sim2.SimDescription.Baby || sim2.LotCurrent != sim2.LotHome) && (!sim2.SimDescription.Baby || flag3) && (!sim2.SimDescription.Toddler || flag4) && sim2.SimDescription.ToddlerOrBelow && sim2.LotCurrent == sim.LotCurrent)
						{
							if (!CaregiverRoutingMonitor.EnoughCaregiversRemain(sim.Household, sim.LotCurrent, false) && (carryingChildPosture == null || carryingChildPosture.Child.Household != sim.Household) && (flag || !flag2))
							{
								InsertPickUpBabyOrToddler(sim, sim2, sim2.LotCurrent.IsActive || sim2.Posture.Container != sim2);
								return;
							}
							break;
						}
					}
				}
			}
			if (carryingChildPosture != null && carryingChildPosture.Child.Household != sim.Household)
			{
				InsertPutDownBabyOrToddler(sim);
				return;
			}
			if (carryingChildPosture != null)
			{
				DaycareSituation daycareSituationForChild = DaycareSituation.GetDaycareSituationForChild(carryingChildPosture.Child);
				if (daycareSituationForChild != null && daycareSituationForChild.Lot != interactionInstance.GetTargetLot())
				{
					InsertPutDownBabyOrToddler(sim);
					return;
				}
			}
			if ((interactionInstance.Autonomous || CaregiverRoutingMonitor.TreatPlayerSimsLikeNPCs) && carryingChildPosture != null && carryingChildPosture.Child.SimDescription.Baby && flag2 && targetLot != sim.LotCurrent)
			{
				InsertPutDownBabyOrToddler(sim);
			}
			else
			{
				if (sim.Household == null || sim.Household.LotHome == null)
				{
					return;
				}
				foreach (Sim sim3 in sim.Household.Sims)
				{
					if (sim3.SimDescription.ToddlerOrBelow)
					{
						CaregiverRoutingMonitor.StartMonitoring(sim3);
					}
				}
			}
		}

		private bool TryLocalToddlerCareRules(Sim actor, InteractionInstance pendingInteraction, Lot destLot, int destLevel, int destRoom)
		{
			if (pendingInteraction.PushedAsContinuation)
			{
				return destLot == actor.LotCurrent;
			}
			if (destLot != actor.LotCurrent)
			{
				return false;
			}
			if (actor.SimDescription.ChildOrBelow)
			{
				return true;
			}
			if (!kApplyLocalToddlerCareRulesToUserDirectedActions && !pendingInteraction.Autonomous)
			{
				return true;
			}
			bool flag = false;
			ICrib[] objects = Queries.GetObjects<ICrib>(actor.LotCurrent);
			foreach (ICrib crib in objects)
			{
				if (crib.IsEmpty())
				{
					flag = true;
					break;
				}
			}
			if (flag && actor.CarryingChildPosture != null && actor.CarryingChildPosture.Child.SimDescription.Baby)
			{
				return true;
			}
			foreach (Sim sim in actor.LotCurrent.GetSims())
			{
				if (!sim.SimDescription.ToddlerOrBelow || sim.Household != actor.Household || sim.CurrentInteraction != null)
				{
					continue;
				}
				DaycareTransportSituation daycareTransportSituation = DaycareSituation.GetDaycareSituationForChild(sim) as DaycareTransportSituation;
				if (daycareTransportSituation != null || sim.Parent is BabyBasket || (sim.Posture != sim.Standing && sim.Posture.Container as Sim != actor) || (flag && sim.SimDescription.Baby) || (actor.CarryingChildPosture != null && actor.CarryingChildPosture.Child != sim) || (sim.RoomId != actor.RoomId && !sim.IsOutside && sim.Level == destLevel) || ((pendingInteraction.GetTargetPosition() - sim.Position).LengthSqr() < CaregiverRoutingMonitor.kMaxRadius * CaregiverRoutingMonitor.kMaxRadius && destLevel == sim.Level && (destRoom == sim.RoomId || !sim.IsOutside)))
				{
					continue;
				}
				if (pendingInteraction.PosturePreconditions != null && pendingInteraction.PosturePreconditions.ContainsPosture(CommodityKind.CarryingChild) && actor.Posture.Container == sim)
				{
					return true;
				}
				if (AnotherCaregiverIsAround(actor, sim))
				{
					continue;
				}
				if (actor.Posture.Container == sim)
				{
					if (pendingInteraction.PosturePreconditions != null && pendingInteraction.PosturePreconditions.ContainsPosture(CommodityKind.CarryingChild))
					{
						continue;
					}
					Route route = actor.CreateRoute();
					route.PlanToPointRadialRangeFromPoint(mActor.Position, pendingInteraction.GetTargetPosition(), 1f, CaregiverRoutingMonitor.kMaxRadius - 1f, RouteDistancePreference.PreferNearestToRouteDestination, RouteOrientationPreference.NoPreference, destLot.LotId, new int[1] { destRoom });
					if (route.PlanResult.Succeeded())
					{
						LotLocation location = LotLocation.Invalid;
						World.GetLotLocation(route.PlanResult.mDestination, ref location);
						if (destLevel == location.mLevel)
						{
							Terrain.GoHere goHere = Terrain.GoHere.OtherLotWithCarriedChildSingleton.CreateInstance(Terrain.Singleton, mActor, pendingInteraction.GetPriority(), pendingInteraction.Autonomous, true) as Terrain.GoHere;
							goHere.SetDestination(route.PlanResult.mDestination, false);
							InsertBabyOrToddlerTransition(goHere);
							return true;
						}
					}
					continue;
				}
				PostureTransitionProxyInteraction postureTransitionProxyInteraction = PostureTransitionProxyInteraction.Singleton.CreateInstanceWithCallbacks(sim, actor, pendingInteraction.GetPriority(), pendingInteraction.Autonomous, true, null, ClearChildcareTargetInteraction, null) as PostureTransitionProxyInteraction;
				ChildUtils.SetPosturePrecondition(postureTransitionProxyInteraction, CommodityKind.CarryingChild, CommodityKind.IsTarget);
				InsertBabyOrToddlerTransition(postureTransitionProxyInteraction);
				return true;
			}
			return true;
		}

		private void ClearChildcareTargetInteraction(Sim s, float f)
		{
			mBabyOrToddlerTransitionTargetInteraction = null;
		}

		private static bool AnotherCaregiverIsAround(Sim actor, Sim sim)
		{
			bool isInPublicResidentialRoom = actor.IsInPublicResidentialRoom;
			bool result = false;
			Lot lotCurrent = actor.LotCurrent;
			foreach (Sim sim2 in lotCurrent.GetSims())
			{
				if (sim2 == sim || sim2 == actor || !sim2.SimDescription.TeenOrAbove || sim2.Household != sim.Household || sim.IsOutside != sim2.IsOutside || sim2.Level != sim.Level)
				{
					continue;
				}
				if (isInPublicResidentialRoom)
				{
					InteractionInstance runningInteraction = sim2.InteractionQueue.RunningInteraction;
					if (runningInteraction != null)
					{
						Lot targetLot = runningInteraction.GetTargetLot();
						if (targetLot != lotCurrent)
						{
							continue;
						}
						LotLocation location = LotLocation.Invalid;
						World.GetLotLocation(runningInteraction.GetTargetPosition(), ref location);
						if (location != LotLocation.Invalid && !targetLot.IsRoomPublic(location.mRoom))
						{
							continue;
						}
					}
				}
				result = true;
				break;
			}
			return result;
		}

		private bool ShouldTakeBabyOrToddlerWithUsTo(InteractionInstance interaction)
		{
			if (interaction.Target is RabbitHole)
			{
				return false;
			}
			if (interaction.GetTargetLot() == mActor.LotCurrent)
			{
				return true;
			}
			return ChildUtils.ShouldApplyAutonomousOffLotToddlerRoutingRules(mActor, interaction);
		}

		private void InsertPutDownBabyOrToddler(Sim sim)
		{
			InteractionInstance ii = PostureTransitionProxyInteraction.Singleton.CreateInstanceWithCallbacks(sim.CarryingChildPosture.Child, sim, new InteractionPriority(InteractionPriorityLevel.ESRB), true, true, null, null, VitalChildcareTransitionFailed);
			InsertBabyOrToddlerTransition(ii);
		}

		private void VitalChildcareTransitionFailed(Sim s, float f)
		{
			CancelBabyOrToddlerTransitionTargetInteraction(mBabyOrToddlerTransitionTargetInteraction);
		}

		private void InsertBabyOrToddlerTransition(InteractionInstance ii)
		{
			ii.MustRun = true;
			InteractionInstance interactionInstance = (mBabyOrToddlerTransitionTargetInteraction = mInteractionList[0]);
			if (interactionInstance != null)
			{
				ii.SetPriority(interactionInstance.GetPriority());
			}
			if (!InsertInteraction(ii, 0))
			{
				mBabyOrToddlerTransitionTargetInteraction = null;
			}
		}

		private void InsertPickUpBabyOrToddler(Sim sim, Sim chosenChild, bool cancelTargetInteractionOnFailure)
		{
			if (chosenChild == null)
			{
				Sim sim2 = null;
				float num = float.MaxValue;
				float num2 = float.MaxValue;
				foreach (Sim sim4 in sim.Household.Sims)
				{
					if (!sim4.SimDescription.ToddlerOrBelow)
					{
						continue;
					}
					float num3 = (sim.Position - sim4.Position).LengthSqr();
					Sim sim3 = sim4.Posture.Container as Sim;
					if (sim3 == null || sim3 == sim4)
					{
						if (num3 < num)
						{
							num = num3;
							chosenChild = sim4;
						}
					}
					else if (num3 < num2)
					{
						num2 = num3;
						sim2 = sim4;
					}
				}
				if (chosenChild == null)
				{
					chosenChild = sim2;
				}
			}
			if (chosenChild != null)
			{
				InteractionInstance interactionInstance = ((!cancelTargetInteractionOnFailure) ? PostureTransitionProxyInteraction.Singleton.CreateInstance(chosenChild, sim, new InteractionPriority(InteractionPriorityLevel.ESRB), true, true) : PostureTransitionProxyInteraction.Singleton.CreateInstanceWithCallbacks(chosenChild, sim, new InteractionPriority(InteractionPriorityLevel.ESRB), true, true, null, null, VitalChildcareTransitionFailed));
				ChildUtils.SetPosturePrecondition(interactionInstance, CommodityKind.CarryingChild, CommodityKind.IsTarget);
				InsertBabyOrToddlerTransition(interactionInstance);
			}
		}

		private void InsertTakeBabyOrToddlerHome(Sim sim, InteractionInstance currentInteraction)
		{
			InteractionInstance ii = GoHome.Singleton.CreateInstance(sim.LotHome, sim, new InteractionPriority(InteractionPriorityLevel.NonCriticalNPCBehavior), false, true);
			InsertBabyOrToddlerTransition(ii);
		}

		internal void CancelBabyOrToddlerTransitionTargetInteraction(InteractionInstance transitionInteraction)
		{
			RemoveInteractionByRef(mBabyOrToddlerTransitionTargetInteraction);
		}

		public static void LogAllInteractions()
		{
			Sim[] objects = Queries.GetObjects<Sim>();
			Sim[] array = objects;
			foreach (Sim sim in array)
			{
				InteractionQueue interactionQueue = sim.InteractionQueue;
				if (interactionQueue == null)
				{
					continue;
				}
				int num = 0;
				interactionQueue.IsInteractionRunning();
				InteractionInstance transitionInteraction = interactionQueue.TransitionInteraction;
				if (transitionInteraction != null)
				{
					num++;
				}
				foreach (InteractionInstance mInteraction in interactionQueue.mInteractionList)
				{
					try
					{
						mInteraction.ToString();
					}
					catch (Exception ex)
					{
						string text = "*** Exception: " + ex.ToString() + " ***";
					}
					num++;
				}
			}
		}
	}
}
