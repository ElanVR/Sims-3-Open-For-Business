using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.ChildAndTeenUpdates;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.InteractionsShared;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Opportunities;
using Sims3.Gameplay.Pools;
using Sims3.Gameplay.RealEstate;
using Sims3.Gameplay.Scuba;
using Sims3.Gameplay.Services;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.StoreSystems;
using Sims3.Gameplay.ThoughtBalloons;
using Sims3.Gameplay.TuningValues;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.Gameplay.WorldBuilderUtil;
using Sims3.Metadata;
using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;
using Sims3.SimIFace.RouteDestinations;
using Sims3.UI;
using Sims3.UI.GameEntry;

namespace Sims3.Gameplay.Abstracts;

[Persistable]
public abstract class GameObject : ScriptObject, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent, ITooltippable, IDisposable, IAlarmOwner
{
	public enum OneShotFunctionDisposeFlag : uint
	{
		OnDispose,
		OnReset
	}

	private struct OneShotFunctionData
	{
		public ObjectGuid sourceObjectID;

		public ObjectGuid oneShotFunctionHandle;

		public OneShotFunctionDisposeFlag disposeFlags;
	}

	public delegate void FootprintChangedDelegate(IGameObject obj, uint footprintNameHash, bool enabled);

	[Flags]
	public enum FlagField : ushort
	{
		WasHarvested = 1,
		Charred = 2,
		InWorld = 4,
		IsUsed = 8,
		InInventory = 0x10,
		Smashed = 0x20,
		OwnedBySpawner = 0x40,
		IsStolen = 0x80,
		MovingToOtherLot = 0x100,
		HiddenFlagsFootprint = 0x200,
		HiddenFlagsModel = 0x400,
		DoesNotStack = 0x800,
		Scratched = 0x1000,
		HiddenFlagsDarkLot = 0x2000,
		JustPurchased = 0x4000
	}

	public enum BuildBuyRestrictionMode
	{
		RestrictNone,
		RestrictAll,
		RestrictShowStage
	}

	public class EnvironmentMotive
	{
		[TunableComment("Range: Any float value.  Description:  Each game object can define an environment score to contribute to the room environment score when Sims are in it.  It is expected that fancier, pretty objects will give a positive Environment score while dirty, ugly objects will give a negative Environment score.  The score contribution is defined by this tunable.")]
		public float EnvironmentScore;
	}

	public delegate void ObjectDisposedEvent(GameObject objectToDispose);

	protected class ResetInformation
	{
		private Dictionary<ObjectGuid, bool> mResetObjects = new Dictionary<ObjectGuid, bool>();

		private Dictionary<GameObject, bool> mPendingObjects = new Dictionary<GameObject, bool>();

		public bool HasPendingObjects => mPendingObjects.Count > 0;

		public GameObject NextPendingObject
		{
			get
			{
				IEnumerator<GameObject> enumerator = mPendingObjects.Keys.GetEnumerator();
				enumerator.MoveNext();
				return enumerator.Current;
			}
		}

		public void AddObjectToReset(GameObject obj)
		{
			if (obj.IsSimulating)
			{
				obj.SetObjectToReset(this);
			}
			else if (!mResetObjects.ContainsKey(obj.ObjectId))
			{
				mPendingObjects[obj] = true;
			}
		}

		public bool HasReset(GameObject obj)
		{
			return mResetObjects.ContainsKey(obj.ObjectId);
		}

		public void SetObjectAsReset(GameObject obj)
		{
			mPendingObjects.Remove(obj);
			mResetObjects[obj.ObjectId] = true;
		}
	}

	public interface IDoNotDuplicateOnClone
	{
	}

	public delegate bool GetObjectForCommonInteractionAdditionalTest(GameObject obj);

	[Persistable]
	public class RunAroundPathLengthTuning
	{
		[TunableComment("The target total length of the run around path in meters.")]
		public float fTotalLengthTarget = 15f;

		[TunableComment("The minimum length of a sub path in meters.")]
		public float fSubPathLengthMin = 3f;

		[TunableComment("The maximum length of a sub path in meters.")]
		public float fSubPathLengthMax = 5f;

		[TunableComment("The maximum angle deviation of a sub path in degrees.")]
		public float fSubPathDirectionChangeConeAngleDegrees = 120f;

		public void GetValidatedSubPathLengths(out float subPathLengthMin, out float subPathLengthMax)
		{
			float num = fTotalLengthTarget;
			subPathLengthMin = fSubPathLengthMin;
			subPathLengthMax = fSubPathLengthMax;
			if (Math.Ceiling(fTotalLengthTarget / subPathLengthMax) > 20.0)
			{
				float num2 = 0.5f;
				float num3 = num / 20f + num2;
				subPathLengthMax = num3;
			}
			if (subPathLengthMax < subPathLengthMin)
			{
				subPathLengthMax = subPathLengthMin;
			}
		}
	}

	protected abstract class DebugInteractionDefinition<TInteraction> : ActorlessInteractionDefinition<IActor, IGameObject, TInteraction> where TInteraction : InteractionInstance, IImmediateInteraction, new()
	{
		public override string[] GetPath(bool isFemale)
		{
			return Cheats.ObjectPath;
		}

		protected override bool Test(IActor actor, IGameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
		{
			return true;
		}
	}

	protected class DEBUG_Reset : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : DebugInteractionDefinition<DEBUG_Reset>
		{
			protected override string GetInteractionName(IActor a, IGameObject target, InteractionObjectPair interaction)
			{
				return "Reset";
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.SetObjectToReset();
			return true;
		}
	}

	protected class DEBUG_NonImmediateReset : Interaction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<IActor, IGameObject, DEBUG_NonImmediateReset>
		{
			protected override string GetInteractionName(IActor a, IGameObject target, InteractionObjectPair interaction)
			{
				return "Force Non-Immediate Reset";
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[1] { Cheats.LocalizeString("ObjectPath") };
			}

			protected override bool Test(IActor actor, IGameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return ((GameObject)target).IsSimulating;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.SetObjectToReset();
			return true;
		}
	}

	protected class DEBUG_ForceObjectError : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : DebugInteractionDefinition<DEBUG_ForceObjectError>
		{
			protected override string GetInteractionName(IActor a, IGameObject target, InteractionObjectPair interaction)
			{
				return "Force Error";
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			throw new ApplicationException("Intentional Reset Exception");
		}
	}

	protected class DEBUG_ResetTexture : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : DebugInteractionDefinition<DEBUG_ResetTexture>
		{
			private bool mResetAll;

			public bool ResetAll => mResetAll;

			public Definition()
			{
			}

			private Definition(bool resetAll)
			{
				mResetAll = resetAll;
			}

			protected override void AddInteractions(InteractionObjectPair iop, IActor actor, IGameObject target, List<InteractionObjectPair> results)
			{
				results.Add(new InteractionObjectPair(new Definition(resetAll: false), target));
				results.Add(new InteractionObjectPair(new Definition(resetAll: true), target));
			}

			protected override string GetInteractionName(IActor a, IGameObject target, InteractionObjectPair interaction)
			{
				if (mResetAll)
				{
					return "All " + target.GetType().ToString();
				}
				return "This Object";
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[2]
				{
					Cheats.LocalizeString("ObjectPath"),
					"Reset Textures..."
				};
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			CASUtils.ResetTexture(Target.ObjectId, ((Definition)base.InteractionDefinition).ResetAll);
			return true;
		}
	}

	private sealed class DEBUG_ShowDropShadow : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : DebugInteractionDefinition<DEBUG_ShowDropShadow>
		{
			private bool mIsEnable;

			public bool IsEnable => mIsEnable;

			public Definition()
			{
			}

			private Definition(bool isEnable)
			{
				mIsEnable = isEnable;
			}

			protected override void AddInteractions(InteractionObjectPair iop, IActor actor, IGameObject target, List<InteractionObjectPair> results)
			{
				results.Add(new InteractionObjectPair(new Definition(isEnable: true), target));
				results.Add(new InteractionObjectPair(new Definition(isEnable: false), target));
			}

			protected override string GetInteractionName(IActor a, IGameObject target, InteractionObjectPair interaction)
			{
				if (mIsEnable)
				{
					return "Enable";
				}
				return "Disable";
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[2]
				{
					Cheats.LocalizeString("ObjectPath"),
					"Drop Shadow..."
				};
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Sims3.SimIFace.Objects.EnableDropShadow(Target.ObjectId, ((Definition)base.InteractionDefinition).IsEnable);
			return true;
		}
	}

	protected sealed class DEBUG_ShowHeadline : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ImmediateInteractionDefinition<Sim, GameObject, DEBUG_ShowHeadline>
		{
			protected override string GetInteractionName(Sim a, GameObject target, InteractionObjectPair interaction)
			{
				return "Show Headline";
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[1] { Cheats.LocalizeString("ObjectPath") };
			}

			protected override bool Test(Sim a, GameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			VisualEffect visualEffect = VisualEffect.Create("speechBalloonThumbnailNeutralFx");
			(Actor as Sim).ParentHeadlineFx(visualEffect);
			visualEffect.SetEffectHeadlineTextureOverride(Target.GetLocalizedName());
			visualEffect.SubmitOneShotEffect(VisualEffect.TransitionType.SoftTransition);
			Simulator.Sleep(100u);
			return true;
		}
	}

	protected sealed class DEBUG_ShowThumbnail : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ImmediateInteractionDefinition<Sim, GameObject, DEBUG_ShowThumbnail>
		{
			protected override string GetInteractionName(Sim a, GameObject target, InteractionObjectPair interaction)
			{
				return "Show Thumbnail";
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[1] { Cheats.LocalizeString("ObjectPath") };
			}

			protected override bool Test(Sim a, GameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (Actor is Sim sim)
			{
				ThoughtBalloonManager.DoubleBalloonData doubleBalloonData = new ThoughtBalloonManager.DoubleBalloonData(Target.GetThoughtBalloonThumbnailKey(), ThoughtBalloonManager.GetRandomBalloon(sim).LowIcon);
				doubleBalloonData.BalloonType = ThoughtBalloonTypes.kSpeechBalloon;
				doubleBalloonData.mPriority = ThoughtBalloonPriority.Low;
				sim.ThoughtBalloonManager.ShowBalloon(doubleBalloonData);
			}
			else
			{
				VisualEffect visualEffect = VisualEffect.Create("speechBalloonThumbnailNeutralFx");
				visualEffect.ParentTo(Actor, Sim.FXJoints.HatGrip);
				visualEffect.SetEffectThumbnailTextureOverride(new ThumbnailKey(Target.ObjectId, 0, ThumbnailSize.Small), 0);
				visualEffect.SubmitOneShotEffect(VisualEffect.TransitionType.SoftTransition);
			}
			return true;
		}
	}

	protected sealed class DEBUG_TestLineOfSight : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ImmediateInteractionDefinition<Sim, GameObject, DEBUG_TestLineOfSight>
		{
			protected override string GetInteractionName(Sim a, GameObject target, InteractionObjectPair interaction)
			{
				return "Test Line-of-Sight";
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[1] { Cheats.LocalizeString("ObjectPath") };
			}

			protected override bool Test(Sim a, GameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (Actor is Sim { ThoughtBalloonManager: not null } sim)
			{
				ThoughtBalloonManager.BalloonData balloonData = new ThoughtBalloonManager.BalloonData(Target.GetThoughtBalloonThumbnailKey());
				balloonData.BalloonType = ThoughtBalloonTypes.kSpeechBalloon;
				balloonData.mPriority = ThoughtBalloonPriority.Low;
				if (sim.CanSeeObject(Target))
				{
					balloonData.LowAxis = ThoughtBalloonAxis.kLike;
				}
				else
				{
					balloonData.LowAxis = ThoughtBalloonAxis.kDislike;
				}
				sim.ThoughtBalloonManager.ShowBalloon(balloonData);
			}
			return true;
		}
	}

	protected sealed class DEBUG_SetOwnerLot : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ImmediateInteractionDefinition<IActor, IGameObject, DEBUG_SetOwnerLot>
		{
			protected override string GetInteractionName(IActor a, IGameObject target, InteractionObjectPair interaction)
			{
				if (target.GetOwnerLot() == null)
				{
					return "Set Lot Owner: Active Sim's Lot";
				}
				return "Set Lot Owner: Null";
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[1] { Cheats.LocalizeString("ObjectPath") };
			}

			protected override bool Test(IActor a, IGameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target is IActor)
				{
					return false;
				}
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (Target.GetOwnerLot() == null)
			{
				Target.SetOwnerLot(Actor.LotHome);
			}
			else
			{
				Target.SetOwnerLot(null);
			}
			return true;
		}
	}

	private sealed class DEBUG_AddDiscourageRegion : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : DebugInteractionDefinition<DEBUG_AddDiscourageRegion>
		{
			protected override string GetInteractionName(IActor a, IGameObject target, InteractionObjectPair interaction)
			{
				return "Add Discourage Region";
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[2]
				{
					Cheats.LocalizeString("ObjectPath"),
					"MoTech..."
				};
			}

			protected override bool Test(IActor a, IGameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target is IActor)
				{
					return false;
				}
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Vector3 forwardVector = Target.ForwardVector;
			Vector3 sideVector = ((GameObject)Target).SideVector;
			Vector3 positionOnFloor = Target.PositionOnFloor;
			Vector3[] array = new Vector3[4]
			{
				positionOnFloor - sideVector - sideVector,
				default(Vector3),
				default(Vector3),
				default(Vector3)
			};
			array[0].y = positionOnFloor.y;
			ref Vector3 reference = ref array[1];
			reference = positionOnFloor + forwardVector;
			array[1].y = positionOnFloor.y;
			ref Vector3 reference2 = ref array[2];
			reference2 = positionOnFloor + sideVector + sideVector;
			array[2].y = positionOnFloor.y;
			ref Vector3 reference3 = ref array[3];
			reference3 = positionOnFloor - forwardVector;
			array[3].y = positionOnFloor.y;
			for (int i = 0; i < 4; i++)
			{
				DebugDraw.DrawCircleTimed(array[i], 0.1f, Color.Preset.OpaqueLtBlue, 5f);
			}
			return Route.AddDiscourageFootprint(Target.ObjectId.Value, array, bHighImpassable: false, bAllowPlacementInWorld: false);
		}
	}

	private sealed class DEBUG_RemoveDiscourageRegion : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : DebugInteractionDefinition<DEBUG_RemoveDiscourageRegion>
		{
			protected override string GetInteractionName(IActor a, IGameObject target, InteractionObjectPair interaction)
			{
				return "Remove Discourage Region";
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[2]
				{
					Cheats.LocalizeString("ObjectPath"),
					"MoTech..."
				};
			}

			protected override bool Test(IActor a, IGameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target is IActor)
				{
					return false;
				}
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			return Route.RemoveDiscourageFootprint(Target.ObjectId.Value);
		}
	}

	private sealed class DEBUG_ToggleFootprint : ImmediateInteraction<Sim, GameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ActorlessInteractionDefinition<Sim, GameObject, DEBUG_ToggleFootprint>
		{
			public uint mFootprintNameHash;

			public bool mPush;

			public Definition()
			{
			}

			public Definition(uint footprintNameHash, bool push)
			{
				mFootprintNameHash = footprintNameHash;
				mPush = push;
			}

			protected override string GetInteractionName(Sim a, GameObject target, InteractionObjectPair interaction)
			{
				return "Toggle Footprint: " + ResourceUtils.UnHash(mFootprintNameHash);
			}

			public override string[] GetPath(bool isFemale)
			{
				if (mPush)
				{
					return new string[3]
					{
						Cheats.LocalizeString("ObjectPath"),
						"MoTech...",
						"Footprint (Push)..."
					};
				}
				return new string[3]
				{
					Cheats.LocalizeString("ObjectPath"),
					"MoTech...",
					"Footprint..."
				};
			}

			protected override bool Test(Sim a, GameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}

			protected override void AddInteractions(InteractionObjectPair iop, Sim actor, GameObject target, List<InteractionObjectPair> results)
			{
				uint[] footprintNameHashes = target.GetFootprintNameHashes();
				uint[] array = footprintNameHashes;
				foreach (uint footprintNameHash in array)
				{
					results.Add(new InteractionObjectPair(new Definition(footprintNameHash, push: false), target));
					results.Add(new InteractionObjectPair(new Definition(footprintNameHash, push: true), target));
				}
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Definition definition = (Definition)base.InteractionDefinition;
			if (Target.IsFootprintEnabled(definition.mFootprintNameHash))
			{
				return Target.DisableFootprint(definition.mFootprintNameHash);
			}
			if (definition.mPush)
			{
				return Target.EnableFootprintAndPushSims(definition.mFootprintNameHash, null, null);
			}
			return Target.EnableFootprint(definition.mFootprintNameHash);
		}
	}

	protected sealed class DEBUG_Clone : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : DebugInteractionDefinition<DEBUG_Clone>
		{
			protected override string GetInteractionName(IActor a, IGameObject target, InteractionObjectPair interaction)
			{
				return Localization.LocalizeString("Gameplay/Abstracts/GameObject:Clone");
			}

			protected override bool Test(IActor a, IGameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target is Sim || target.GetResourceKeyForClone(movingOut: false) == ResourceKey.kInvalidResourceKey)
				{
					return false;
				}
				if (GameStates.IsLiveState)
				{
					return true;
				}
				if (Cheats.sTestingCheatsEnabled)
				{
					return true;
				}
				return target is ICanHasTombObjectComponent;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		private IGameObject mClone;

		protected override bool Run()
		{
			IGameObject gameObject = Target;
			if (Target is IOverrideHandToolCloneObject overrideHandToolCloneObject)
			{
				gameObject = overrideHandToolCloneObject.HandToolGetObjectForClone();
			}
			mClone = gameObject.Clone();
			if (mClone == null)
			{
				return false;
			}
			Vector3 position = gameObject.Position;
			Vector3 forward = gameObject.ForwardVector;
			if (GameStates.IsLiveState)
			{
				if (GlobalFunctions.FindGoodLocationNearby(mClone, ref position, ref forward, tempPlacement: false))
				{
					mClone.SetPosition(position);
					mClone.SetForward(forward);
					mClone.AddToWorld();
					mClone = null;
					return true;
				}
			}
			else
			{
				mClone.SetPosition(position);
				mClone.SetForward(forward);
				mClone.AddToWorld();
				if (GlobalFunctions.PlaceWithHandTool(mClone))
				{
					SceneMgrWindow sceneWindow = UIManager.GetSceneWindow();
					if ((sceneWindow.GetPreviousMouseMovePickArgs().mMouseEvent.Modifiers & Modifiers.kModifierMaskShift) != Modifiers.kModifierMaskNone)
					{
						Simulator.AddObject(new ImmediateInteractionTask(Sim.ActiveActor, Singleton.CreateInstance(mClone, Actor, GetPriority(), base.Autonomous, base.CancellableByPlayer)));
					}
					mClone = null;
					return true;
				}
			}
			return false;
		}

		public override void Cleanup()
		{
			if (mClone != null)
			{
				mClone.Destroy();
				mClone = null;
			}
			base.Cleanup();
		}
	}

	private sealed class DEBUG_FadeTest : ImmediateInteraction<Sim, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : DebugInteractionDefinition<DEBUG_FadeTest>
		{
			protected override string GetInteractionName(IActor a, IGameObject target, InteractionObjectPair interaction)
			{
				return "Fade";
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			((GameObject)Target).FadeOut(yield: false);
			DateAndTime firstDate = SimClock.CurrentTime();
			while (SimClock.ElapsedTime(TimeUnit.Minutes, firstDate, SimClock.CurrentTime()) < 0.5f * kGlobalObjectFadeTime)
			{
				Simulator.Sleep(30u);
			}
			Target.FadeIn();
			return true;
		}
	}

	private sealed class DEBUG_ToggleVisibility : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : DebugInteractionDefinition<DEBUG_ToggleVisibility>
		{
			protected override string GetInteractionName(IActor a, IGameObject target, InteractionObjectPair interaction)
			{
				return "Toggle Visibility";
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.SetHiddenFlags(Target.GetHiddenFlags() ^ HiddenFlags.Model);
			return true;
		}
	}

	private sealed class DEBUG_ToggleLOSVisibility : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : DebugInteractionDefinition<DEBUG_ToggleLOSVisibility>
		{
			protected override string GetInteractionName(IActor a, IGameObject target, InteractionObjectPair interaction)
			{
				return "Toggle LOS Visibility";
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (Target.ObjectId != ObjectGuid.InvalidObjectGuid)
			{
				Sims3.SimIFace.Objects.SetVisibleForLOS(Target.ObjectId, !Sims3.SimIFace.Objects.IsVisibleForLOS(Target.ObjectId));
			}
			return true;
		}
	}

	private sealed class DEBUG_Haunt : Interaction<Sim, IGameObject>, IHauntInteraction
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, IGameObject, DEBUG_Haunt>
		{
			protected override string GetInteractionName(Sim a, IGameObject target, InteractionObjectPair interaction)
			{
				return "Haunt";
			}

			protected override bool Test(Sim a, IGameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target is IRockingRider && !a.SimDescription.ChildOrBelow)
				{
					return false;
				}
				if (!a.SimDescription.IsGhost)
				{
					return false;
				}
				if (target is INotHauntable)
				{
					if (!(target is IMaybeHauntable maybeHauntable))
					{
						return false;
					}
					if (!maybeHauntable.CanHaunt())
					{
						return false;
					}
				}
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		private ObjectSound mHauntLoop;

		public GameObject ObjectBeingHaunted => Target as GameObject;

		protected override bool Run()
		{
			if (!Actor.RouteToObjectRadius(Target, 1f))
			{
				return false;
			}
			StandardEntry();
			AcquireStateMachine("Haunt");
			SetActor("x", Actor);
			SetActor("object", Target);
			if (Target is IRockingChair)
			{
				SetParameter("ObjectType", HauntedObjectType.RockingChair);
			}
			else if (Target is IRockingRider)
			{
				SetParameter("ObjectType", HauntedObjectType.RockingRider);
			}
			else if (Target is IBedSingle || Target is IAltar)
			{
				SetParameter("ObjectType", HauntedObjectType.SingleBed);
			}
			else
			{
				SetParameter("ObjectType", HauntedObjectType.Generic);
			}
			AddOneShotScriptEventHandler(1001u, EventCallbackStartSound);
			AddOneShotScriptEventHandler(1002u, EventCallbackStopSound);
			EnterState("x", "Enter");
			AnimateSim("HauntLoop");
			DoTimedLoop(RandomUtil.GetFloat(7f, 10f), ExitReason.Default, 30);
			AnimateSim("Exit");
			StandardExit();
			return true;
		}

		private void EventCallbackStartSound(StateMachineClient sender, IEvent evt)
		{
			mHauntLoop = new ObjectSound(Target.ObjectId, "ghost_haunt_obj_float_obj");
			mHauntLoop.StartLoop();
		}

		private void EventCallbackStopSound(StateMachineClient sender, IEvent evt)
		{
			mHauntLoop.Dispose();
			mHauntLoop = null;
		}
	}

	private sealed class DEBUG_ToggleAdventureFXComponent : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : DebugInteractionDefinition<DEBUG_ToggleAdventureFXComponent>
		{
			protected override bool Test(IActor a, IGameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}

			protected override string GetInteractionName(IActor actor, IGameObject target, InteractionObjectPair iop)
			{
				if (target.AdventureFXComponent == null)
				{
					return "Add AdventureFXComponent";
				}
				return "Remove AdventureFXComponent";
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (Target.AdventureFXComponent == null)
			{
				bool flag = true;
				if (!AdventureFXComponent.CanObjectGetAdventureFXComponent((GameObject)Target))
				{
					flag = AcceptCancelDialog.Show("This object is not setup to have an adventure component, are you sure you want to add one?");
				}
				if (flag)
				{
					((GameObject)Target).AddComponent<AdventureFXComponent>(new object[0]);
				}
			}
			else
			{
				((GameObject)Target).RemoveComponent<AdventureFXComponent>();
			}
			return true;
		}
	}

	private sealed class DEBUG_Sculpturify : ImmediateInteraction<Sim, GameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, GameObject, DEBUG_Sculpturify>
		{
			public SculptureComponent.SculptureMaterial selectedMaterial = SculptureComponent.SculptureMaterial.Clay;

			public string MenuText = string.Empty;

			public string[] MenuPath;

			public Definition()
			{
			}

			public Definition(string menuText, SculptureComponent.SculptureMaterial material, string[] menuPath)
			{
				MenuText = menuText;
				MenuPath = menuPath;
				selectedMaterial = material;
			}

			public override string[] GetPath(bool isFemale)
			{
				return MenuPath;
			}

			protected override string GetInteractionName(Sim actor, GameObject target, InteractionObjectPair iop)
			{
				if (target is Sim)
				{
					if (string.IsNullOrEmpty(MenuText))
					{
						return base.GetInteractionName(actor, target, iop);
					}
					return MenuText;
				}
				if (target.SculptureComponent == null)
				{
					return LocalizeString("Sculpturify");
				}
				return LocalizeString("Unsculpturify");
			}

			protected override bool Test(Sim a, GameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}

			protected override void AddInteractions(InteractionObjectPair iop, Sim actor, GameObject target, List<InteractionObjectPair> results)
			{
				string[] menuPath = new string[1] { LocalizeString("Sculpturify") + Localization.Ellipsis };
				foreach (SculptureComponent.SculptureMaterial value in Enum.GetValues(typeof(SculptureComponent.SculptureMaterial)))
				{
					if (value != SculptureComponent.SculptureMaterial.None && value != SculptureComponent.SculptureMaterial.Metal && value != SculptureComponent.SculptureMaterial.Topiary)
					{
						InteractionObjectPair item = new InteractionObjectPair(new Definition(SculptingSkill.GetLocalizedMaterialName(value), value, menuPath), target);
						results.Add(item);
					}
				}
			}
		}

		private const string sLocalizationKey = "Gameplay/Abstracts/GameObject/DEBUG_Sculpturify";

		public static readonly InteractionDefinition Singleton = new Definition();

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/Abstracts/GameObject/DEBUG_Sculpturify:" + name, parameters);
		}

		protected override bool Run()
		{
			if (Target.SculptureComponent == null)
			{
				SculptureComponent.SculptureMaterial selectedMaterial = (base.InteractionDefinition as Definition).selectedMaterial;
				if (Target is Sim)
				{
					GameObject gameObject = GlobalFunctions.CreateObjectOutOfWorld("sculptureSim", ProductVersion.EP2, null, null) as GameObject;
					ResourceKey resourceKey = World.CaptureMeshForSculpture(Target.ObjectId);
					gameObject.SetModel(resourceKey);
					ModelGrab modelGrab = new ModelGrab(resourceKey);
					gameObject.AddComponent<SculptureComponent>(new object[0]);
					SculptingSkill.SculptureQuality quality = SculptingSkill.SculptureQuality.Normal;
					gameObject.SculptureComponent.SetSculptureInfo(Actor, selectedMaterial, 10f, quality, Target as Sim);
					gameObject.SculptureComponent.SetModelGrab(modelGrab);
					gameObject.SetPosition(Target.Position);
					gameObject.AddToWorld();
				}
				else
				{
					Target.AddComponent<SculptureComponent>(new object[0]);
					Target.SculptureComponent.SetSculptureInfo(Actor, selectedMaterial, 10f, SculptingSkill.SculptureQuality.Normal, null);
					Target.SculptureComponent.StartMelting();
				}
			}
			else
			{
				Target.RemoveComponent<SculptureComponent>();
			}
			return true;
		}
	}

	private sealed class DEBUG_TestTNS : ImmediateInteraction<Sim, GameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ImmediateInteractionDefinition<Sim, GameObject, DEBUG_TestTNS>
		{
			protected override string GetInteractionName(Sim actor, GameObject target, InteractionObjectPair iop)
			{
				return LocalizeString("TestTNS");
			}

			protected override bool Test(Sim a, GameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		private const string sLocalizationKey = "Gameplay/Abstracts/GameObject/DEBUG_TestTNS";

		public static readonly InteractionDefinition Singleton = new Definition();

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/Abstracts/GameObject/DEBUG_TestTNS:" + name, parameters);
		}

		protected override bool Run()
		{
			string text = StringInputDialog.Show(LocalizeString("DialogTitle"), LocalizeString("DialogCaption"), "", numbersOnly: false);
			if (text == "")
			{
				return false;
			}
			ParserFunctions.TryParseEnum(text, out var value, TNSNames.Invalid);
			if (value != TNSNames.Invalid)
			{
				object obj = Target as Sim;
				if (obj == null)
				{
					obj = Target.CatalogName;
				}
				NotificationSystem.Show(value, Actor, Target, TestCallback, TestCallback, new bool[1] { Actor.IsFemale }, Actor.IsFemale, null, Actor, obj);
			}
			return true;
		}

		private void TestCallback()
		{
		}
	}

	private sealed class DEBUG_ToggleCharredState : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : DebugInteractionDefinition<DEBUG_ToggleCharredState>
		{
			protected override string GetInteractionName(IActor actor, IGameObject target, InteractionObjectPair iop)
			{
				return LocalizeString("ToggleCharredState");
			}

			protected override bool Test(IActor a, IGameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return !(target is IActor);
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.Charred = !Target.Charred;
			return true;
		}
	}

	private sealed class DEBUG_ToggleScratchedState : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : DebugInteractionDefinition<DEBUG_ToggleScratchedState>
		{
			protected override string GetInteractionName(IActor actor, IGameObject target, InteractionObjectPair iop)
			{
				return LocalizeString("ToggleScratchedState");
			}

			protected override bool Test(IActor a, IGameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return !(target is IActor);
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.Scratched = !Target.Scratched;
			return true;
		}
	}

	private sealed class DEBUG_EnableDisableInteractions : ImmediateInteraction<Sim, GameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ActorlessInteractionDefinition<Sim, GameObject, DEBUG_EnableDisableInteractions>
		{
			public bool Reset;

			public bool Disable;

			public InteractionsDisabledType EnableDisableType;

			protected override bool Test(Sim a, GameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (Reset)
				{
					return target.GetComponent<InteractionsDisabledComponent>() != null;
				}
				return true;
			}

			public override string[] GetPath(bool isFemale)
			{
				return new string[2]
				{
					Cheats.LocalizeString("ObjectPath"),
					"Enable/Disable Interactions..."
				};
			}

			protected override string GetInteractionName(Sim actor, GameObject target, InteractionObjectPair iop)
			{
				InteractionsDisabledComponent component = target.GetComponent<InteractionsDisabledComponent>();
				if (Reset)
				{
					return "Reset";
				}
				int num = 0;
				if (component != null)
				{
					num = component.GetDisabledCount(EnableDisableType);
				}
				return string.Concat(Disable ? "Disable " : "Enable ", EnableDisableType, " (", num, ")", (num == 0 && !Disable) ? " [invalid operation]" : "");
			}

			protected override void AddInteractions(InteractionObjectPair iop, Sim actor, GameObject target, List<InteractionObjectPair> results)
			{
				Definition definition = new Definition();
				definition.Reset = true;
				results.Add(new InteractionObjectPair(definition, target));
				foreach (InteractionsDisabledType value in Enum.GetValues(typeof(InteractionsDisabledType)))
				{
					definition = new Definition();
					definition.Disable = true;
					definition.EnableDisableType = value;
					results.Add(new InteractionObjectPair(definition, target));
					definition = new Definition();
					definition.Disable = false;
					definition.EnableDisableType = value;
					results.Add(new InteractionObjectPair(definition, target));
				}
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Definition definition = base.InteractionDefinition as Definition;
			if (definition.Reset)
			{
				Target.RemoveComponent<InteractionsDisabledComponent>();
			}
			else if (definition.Disable)
			{
				Target.DisableInteractions(definition.EnableDisableType);
			}
			else
			{
				Target.EnableInteractions(definition.EnableDisableType);
			}
			return true;
		}
	}

	public sealed class MidasTouch : Interaction<Sim, GameObject>
	{
		private sealed class Definition : InteractionDefinition<Sim, GameObject, MidasTouch>
		{
			protected override bool Test(Sim a, GameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (target.SculptureComponent != null && target.SculptureComponent.Material == SculptureComponent.SculptureMaterial.Gold)
				{
					return false;
				}
				return a.BuffManager.HasElement(BuffNames.Golden);
			}
		}

		[TunableComment("Midas Touch Value Multiplier (Note: < 1 will make it drop in value.)")]
		[Tunable]
		private static float kMidasTouchValueMultiplier = 1.5f;

		[Tunable]
		[TunableComment("Range: 0+  Description:  The routing distance between the Sim and the target statue")]
		private static float kRoutingDistance = 1.5f;

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (!Actor.RouteToObjectRadius(Target, kRoutingDistance))
			{
				return false;
			}
			StandardEntry();
			BeginCommodityUpdates();
			EnterStateMachine("MidasTouch", "Enter", "x");
			AnimateSim("Touch");
			Target.AddComponent<SculptureComponent>(new object[0]);
			Target.SculptureComponent.SetSculptureInfo(Actor, SculptureComponent.SculptureMaterial.Gold, (float)Target.Cost * kMidasTouchValueMultiplier, SculptingSkill.SculptureQuality.Normal, null);
			Target.SculptureComponent.IsFinished = true;
			EndCommodityUpdates(succeeded: true);
			StandardExit();
			return true;
		}
	}

	private sealed class DEBUG_ThumbnailCameraGenerateView : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : DebugInteractionDefinition<DEBUG_ThumbnailCameraGenerateView>
		{
			public override string[] GetPath(bool isFemale)
			{
				return new string[1] { "Thumbnail Camera..." };
			}

			protected override string GetInteractionName(IActor actor, IGameObject target, InteractionObjectPair iop)
			{
				return "Generate Position From Scale (View)";
			}

			protected override bool Test(IActor a, IGameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Vector3 position = Target.Position;
			Vector3 forwardVector = Target.ForwardVector;
			Vector3 position2 = CameraController.GetPosition();
			Quaternion q = ~Quaternion.MakeFromForwardVector(forwardVector);
			Vector3 vector = Quaternion.VRotate(q, position2 - position);
			BoundingBox boundingBox = Target.BoundingBox;
			Vector3 vector2 = 0.5f * (boundingBox.min + boundingBox.max);
			Vector3 vector3 = (vector2 - vector).Normalize();
			string titleText = "Thumbnail Camera Parameters";
			string promptText = "For best results, run the Center View interaction and only do camera rotations (hold middle mouse button and move mouse).";
			string defaultEntryText = $"View = ({vector3.x:F2}, {vector3.y:F2}, {vector3.z:F2})";
			StringInputDialog.Show(titleText, promptText, defaultEntryText);
			return true;
		}
	}

	private sealed class DEBUG_ThumbnailCameraCenterView : ImmediateInteraction<IActor, IGameObject>
	{
		[DoesntRequireTuning]
		private sealed class Definition : DebugInteractionDefinition<DEBUG_ThumbnailCameraCenterView>
		{
			public override string[] GetPath(bool isFemale)
			{
				return new string[1] { "Thumbnail Camera..." };
			}

			protected override string GetInteractionName(IActor actor, IGameObject target, InteractionObjectPair iop)
			{
				return "Center View";
			}

			protected override bool Test(IActor a, IGameObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			BoundingBox boundingBox = Target.BoundingBox;
			Vector3 v = 0.5f * (boundingBox.min + boundingBox.max);
			Vector3 forwardVector = Target.ForwardVector;
			Quaternion q = Quaternion.MakeFromForwardVector(forwardVector);
			Vector3 vector = Quaternion.VRotate(q, v);
			Vector3 vector2 = vector + Target.Position;
			Vector3 pos = vector2 + Target.ForwardVector;
			CameraController.SetPositionAndTarget(pos, vector2);
			return true;
		}
	}

	public abstract class ScienceExperiment<TObject> : Interaction<Sim, TObject> where TObject : GameObject
	{
		public abstract class Definition<TInteraction> : InteractionDefinition<Sim, TObject, TInteraction> where TInteraction : InteractionInstance, new()
		{
			[CompilerGenerated]
			private static Predicate<IResearchStation> <>9__CachedAnonymousMethodDelegate5;

			protected override bool Test(Sim a, TObject target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (!IsProperScienceSkillLevel(a) || !IsTargetValid(a, target, ref greyedOutTooltipCallback))
				{
					return false;
				}
				IResearchStation[] objects = Queries.GetObjects<IResearchStation>(a.LotCurrent);
				List<IResearchStation> objects2 = a.LotCurrent.GetObjects((IResearchStation p) => !p.Repairable.Broken);
				if (objects.Length < 1)
				{
					greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(ScienceExperiment<TObject>.LocalizeString(a.IsFemale, "NoStationOnLot"));
					return false;
				}
				if (objects2.Count < 1)
				{
					greyedOutTooltipCallback = InteractionInstance.CreateTooltipCallback(Localization.LocalizeString(a.IsFemale, "Gameplay/Objects/HobbiesSkills/ScienceResearchStation:IsBroken"));
					return false;
				}
				return true;
			}

			protected abstract bool IsTargetValid(Sim a, TObject target, ref GreyedOutTooltipCallback greyedOutTooltipCallback);

			protected abstract bool IsProperScienceSkillLevel(Sim a);
		}

		private const string sLocalizationKey = "Gameplay/Objects/HobbiesSkills/ScienceResearchStation";

		protected GameObject mSlottableObject;

		protected GameObject mReplacementObject;

		protected IResearchStation mResearchStation;

		private static uint kScienceStationFootprintHash = ResourceUtils.HashString32("scienceStation_ftp_pathingToggleShape");

		[CompilerGenerated]
		private static Predicate<IResearchStation> <>9__CachedAnonymousMethodDelegate3;

		public IResearchStation ResearchStation
		{
			get
			{
				return mResearchStation;
			}
			set
			{
				mResearchStation = value;
			}
		}

		public abstract ExperimentType Type { get; }

		public abstract ScienceSkill.AnalysisType ObjectType { get; }

		protected abstract float ScienceSkillGain { get; }

		protected abstract float ExperimentLoopDuration { get; }

		protected abstract float SuccessChance { get; }

		protected abstract float EpicChance { get; }

		protected abstract float SuccessIncreasePerLevel { get; }

		protected virtual string SuccessStateName => "ExperimentSuccess";

		protected virtual string EpicSuccessStateName => "ExperimentRareEpicSucces";

		protected virtual string FailureStateName => "ExperimentFailure";

		protected virtual string EpicFailureStateName => "ExperimentRareEpicFail";

		protected static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/Objects/HobbiesSkills/ScienceResearchStation:" + name, parameters);
		}

		protected static string LocalizeString(bool isFemale, string name, params object[] parameters)
		{
			return Localization.LocalizeString(isFemale, "Gameplay/Objects/HobbiesSkills/ScienceResearchStation:" + name, parameters);
		}

		protected static string GetLocalizationKey(string name)
		{
			return "Gameplay/Objects/HobbiesSkills/ScienceResearchStation:" + name;
		}

		protected override bool Run()
		{
			if (!Actor.RouteToObjectRadiusAndCheckInUse(Target, 0.7f))
			{
				return false;
			}
			Actor.PlaySoloAnimation("a2o_object_genericSwipe_x", yield: true);
			Target.FadeOut(yield: true);
			if (!Actor.Inventory.TryToAdd(Target))
			{
				Target.SetOpacity(1f, 0f);
				Actor.AddExitReason(ExitReason.FailedToStart);
				return false;
			}
			Actor.RemoveExitReason(ExitReason.ObjectStateChanged);
			return RunFromInventory();
		}

		protected override bool RunFromInventory()
		{
			if (mResearchStation == null)
			{
				IResearchStation[] objects = Queries.GetObjects<IResearchStation>(Actor.LotCurrent);
				List<IResearchStation> objects2 = Actor.LotCurrent.GetObjects((IResearchStation p) => !p.Repairable.Broken);
				if (objects.Length < 1)
				{
					Actor.AddExitReason(ExitReason.FailedToStart);
					return false;
				}
				if (objects2.Count < 1)
				{
					Actor.AddExitReason(ExitReason.FailedToStart);
					return false;
				}
				mResearchStation = objects[0];
			}
			if (!Actor.RouteToSlotAndCheckInUse(mResearchStation, Slot.RoutingSlot_0))
			{
				return false;
			}
			if (mResearchStation is GameObject gameObject)
			{
				gameObject.EnableFootprint(kScienceStationFootprintHash);
			}
			StandardEntry();
			mResearchStation.AddToUseList(Actor);
			BeginCommodityUpdates();
			if (Actor.TraitManager.HasElement(TraitNames.AntiTV))
			{
				Actor.BuffManager.AddElementPaused(BuffNames.AntiTV, Origin.FromScienceEquipment);
			}
			EnterStateMachine("ScienceStation", "EnterScienceStation", "x");
			AddOneShotScriptEventHandler(101u, OnPlaceTargetOnTray);
			AddOneShotScriptEventHandler(102u, OnRemoveTargetOnTray);
			AddOneShotScriptEventHandler(111u, OnStartStationLaser);
			AddOneShotScriptEventHandler(222u, OnStopStationLaser);
			SetActor("researchStation", mResearchStation);
			SetupSlottableObject();
			AnimateSim("PerformExperiment");
			Actor.Inventory.TryToRemove(Target);
			bool flag = DoLoop(ExitReason.Default, LoopDel, mCurrentStateMachine);
			EndCommodityUpdates(flag);
			ScienceSkill scienceSkill = (ScienceSkill)Actor.SkillManager.GetElement(SkillNames.Science);
			DetermineOutcome(flag, scienceSkill.SkillLevel);
			EventTracker.SendEvent(new GuidEvent<ExperimentType>(EventTypeId.kPerformedExperiment, Actor, Type));
			EndCommodityUpdates(flag);
			mResearchStation.RemoveFromUseList(Actor);
			StandardExit();
			return flag;
		}

		private void DetermineOutcome(bool succeeded, int skillLevel)
		{
			ScienceSkill scienceSkill = (ScienceSkill)Actor.SkillManager.GetElement(SkillNames.Science);
			if (succeeded)
			{
				bool flag = RandomUtil.RandomChance01(SuccessChance + SuccessIncreasePerLevel * (float)skillLevel);
				bool flag2 = RandomUtil.RandomChance01(EpicChance);
				if (flag)
				{
					if (flag2)
					{
						OnEpicSuccess();
						AnimateSim(EpicSuccessStateName);
					}
					else
					{
						OnSuccess();
						AnimateSim(SuccessStateName);
					}
					scienceSkill.NumExperimentsCompleted++;
					if (scienceSkill.NumExperimentsCompleted >= ScienceSkill.kNumExperimentsForExperiencedExperimentalist && !scienceSkill.PlaqueAwarded)
					{
						Actor.ModifyFunds(ScienceSkill.kCashForExperiencedExperimentalist);
						IGameObject gameObject = GlobalFunctions.CreateObjectOutOfWorld("sculptureWallRewardExperimentalist", ProductVersion.EP9);
						if (gameObject != null && Actor.Household != null && Actor.Household.SharedFamilyInventory != null && Actor.Household.SharedFamilyInventory.Inventory != null)
						{
							Actor.Household.SharedFamilyInventory.Inventory.TryToAdd(gameObject);
						}
						Actor.ShowTNSIfSelectable(LocalizeString(Actor.IsFemale, "InternationalScienceAchievementAward", Actor, ScienceSkill.kCashForExperiencedExperimentalist), StyledNotification.NotificationStyle.kGameMessagePositive, Actor.ObjectId);
						scienceSkill.PlaqueAwarded = true;
					}
				}
				else if (flag2)
				{
					OnEpicFailure();
					AnimateSim(EpicFailureStateName);
					scienceSkill.AddEpicFail();
				}
				else
				{
					OnFailure();
					AnimateSim(FailureStateName);
				}
				Actor.SkillManager.AddSkillPoints(SkillNames.Science, ScienceSkillGain);
			}
			else
			{
				OnFailure();
				AnimateSim(FailureStateName);
			}
		}

		private void LoopDel(StateMachineClient smc, LoopData loopData)
		{
			if (loopData.mLifeTime > ExperimentLoopDuration)
			{
				Actor.AddExitReason(ExitReason.Finished);
			}
		}

		public override void Cleanup()
		{
			if (base.StandardEntryCalled)
			{
				OnRemoveTargetOnTray(null, null);
			}
			Actor.BuffManager.UnpauseBuff(BuffNames.AntiTV);
			if (mSlottableObject != null && mSlottableObject != Target)
			{
				mSlottableObject.Destroy();
			}
			if (mResearchStation != null)
			{
				mResearchStation.CleanUpStationLasers();
				if (mResearchStation is GameObject gameObject)
				{
					gameObject.DisableFootprint(kScienceStationFootprintHash);
				}
				if (mResearchStation.InUse)
				{
					mResearchStation.RemoveFromUseList(Actor);
				}
			}
			base.Cleanup();
		}

		protected abstract void OnEpicSuccess();

		protected abstract void OnEpicFailure();

		protected abstract void OnSuccess();

		protected abstract void OnFailure();

		public virtual void OnStartStationLaser(StateMachineClient sender, IEvent evt)
		{
			mResearchStation.StartStationLasers(ObjectType);
		}

		public virtual void OnStopStationLaser(StateMachineClient sender, IEvent evt)
		{
			mResearchStation.CleanUpStationLasers();
		}

		public virtual void OnPlaceTargetOnTray(StateMachineClient sender, IEvent evt)
		{
			mSlottableObject.ParentToSlot(mResearchStation, Slot.ContainmentSlot_0);
		}

		public virtual void SetupSlottableObject()
		{
			mSlottableObject = Target;
		}

		public virtual void OnRemoveTargetOnTray(StateMachineClient sender, IEvent evt)
		{
			if (mSlottableObject != null && mSlottableObject != Target && mSlottableObject != mReplacementObject)
			{
				mSlottableObject.SetOpacity(1f, 0f);
				mSlottableObject.UnParent();
				mSlottableObject.Destroy();
				mSlottableObject = null;
			}
			if (Target != null && !Target.HasBeenDestroyed)
			{
				Target.SetOpacity(1f, 0f);
				Target.UnParent();
				if (!Actor.Inventory.Contains(Target))
				{
					Actor.Inventory.TryToAdd(Target);
				}
			}
			if (mReplacementObject != null)
			{
				mReplacementObject.SetOpacity(1f, 0f);
				mReplacementObject.UnParent();
				if (!Actor.Inventory.Contains(mReplacementObject))
				{
					Actor.Inventory.TryToAdd(mReplacementObject);
					mReplacementObject.RemoveFromUseList(Actor);
				}
			}
		}
	}

	private const string sLocalizationKey = "Gameplay/Abstracts/GameObject";

	private const FlagField kDefaultFlags = FlagField.InWorld | FlagField.IsUsed;

	public const float kSimRadius = 0.123f;

	public const float kSimPlusPetRadius = 0.987f;

	private const int kMaximumStackHeight = 16;

	private const uint kHashObjects = 1695690031u;

	private const uint kValueModifierKey = 111236096u;

	private const uint kPurchasedPriceKey = 111236097u;

	private const uint kFlagField = 122466359u;

	private const uint kDynamicComponents = 128718515u;

	private const int kMaxSubPaths = 20;

	private const int kMaxFailPaths = 10;

	[PersistableStatic]
	private static List<OneShotFunctionData> sOneShotFunctionList = new List<OneShotFunctionData>();

	private static Dictionary<Type, Pair<Type, int>> sComponentVersionCache = new Dictionary<Type, Pair<Type, int>>();

	private static bool sDebugTooltipString;

	private static List<GameObject> sNewPurchases;

	private static Dictionary<GameObject, GameObject> sObjectsPickedUpInBuildBuy;

	public static float sFundsDeltaInBuildBuy = 0f;

	private static AlarmHandle sAppreciationDepreciationAlarm;

	protected static BuildBuyRestrictionMode sBuildBuyRestrictionMode = BuildBuyRestrictionMode.RestrictNone;

	private static List<GameObject> sDeleteObjectsPostWorldLoad = null;

	[Persistable(false)]
	protected int mLevel = int.MaxValue;

	[Persistable(false)]
	private int mRoomId = -1;

	[Persistable(false)]
	protected Lot mLotCurrent;

	[Persistable(false)]
	private int mIntPrice = -1;

	[Persistable(false)]
	private int mMinValueModifier = 1;

	[Persistable(false)]
	private bool mbInited;

	[Persistable(false)]
	private List<InteractionObjectPair> mInteractions;

	[Persistable(false)]
	private BuildBuyProduct mProduct;

	[Persistable(false)]
	private bool mbProductInited;

	protected Lot mOwnerLot;

	private int mValueModifier;

	private int mPurchasedPrice = -1;

	private List<Sim> mReferenceList = new List<Sim>();

	protected List<Sim> mActorsUsingMe = new List<Sim>();

	private List<Sim> mRoutingReferenceList;

	private FlagField mFlags = FlagField.InWorld | FlagField.IsUsed;

	[Persistable(false)]
	protected CommodityInteractionMap mCurrentCommodityInteractionMap;

	private List<ObjectComponent> mObjComponents;

	public FootprintChangedDelegate OnFootprintChangedCallback;

	public readonly ItemTestFunction TypeCompareDelegate;

	public int mHandToolUserPickupRequestCount;

	private static EnvironmentMotive kEnvironmentTuning = new EnvironmentMotive();

	[Tunable]
	private static LookAtTuning sBaseLookAtTuning = new LookAtTuning();

	[TunableComment("The length of time (in Sim minutes) that a Sim will not autonomously consider an object after he (or someone else) has failed to interact with it")]
	[Tunable]
	private static float kBlockingTimeToTestOut = 1f;

	[Tunable]
	[TunableComment("The length of time (in Sim minutes) that a Sim will lower the score of autonomous interactions on the object after he (or someone else) has failed to interact with it. This should be longer than kBlockingTimeToTestOut")]
	private static float kBlockingTimeToLowerScore = 30f;

	[Tunable]
	private static float kRouteSpeed = 0.25f;

	[Tunable]
	[TunableComment("When object is in use, autonomy will multiply the score to pick this object by this factor. Positive float between 0 (do not pick object in use) and 1 (object in use should not effect autonomy).")]
	public static float kAutonomyMultiplierForObjectSelectionWhenInUse = 0.2f;

	[TunableComment("When object supports more than one actor, this is the multiplier on the autonomy score to encourage people to act together.")]
	[Tunable]
	public static float kAutonomyMultiplierForJoiningInWithOthers = 2f;

	[Tunable]
	[TunableComment("When object being used by a sim who the actor dislikes, autonomy will multiply the score to pick this object by this factor. This should be significantly less than 1")]
	public static float kAutonomyMultiplierForJoiningInWithDislikedSim = 0.1f;

	[TunableComment("When someone is routing to the object and the object is not in use, autonomy will multiply the score to pick this object by this factor. Positive float between 0 (do not consider object) and 1 (someone routing to the object should not effect autonomy). Initial GPE Default: 0.90f")]
	[Tunable]
	public static float kAutonomyMultiplierForObjectSelectionWhenSomeSimIsRouting = 0.9f;

	[TunableComment("Number of real-time seconds that objects will fade in/out over.")]
	[Tunable]
	public static float kGlobalObjectFadeTime = 1f;

	[TunableComment("Percentage of intial value an object depreciates once purchased (0-1).")]
	[Tunable]
	public static float kInitialDepreciation = 0.15f;

	[Tunable]
	[TunableComment("Percentage of intial value an object depreciates once purchased (0-1).")]
	public static float kInitialStoreDepreciation = 0.25f;

	[TunableComment("Percentage of intial value an object depreciates each day (0-1).")]
	[Tunable]
	public static float kDailyDepreciation = 0.1f;

	[TunableComment("Maximum percentage of intial value an object can have due to depreciation (0-1).")]
	[Tunable]
	public static float kDepreciationLimit = 0.4f;

	[TunableComment("The marginal value a stolen object has over this threshold is multiplied by kStolenObjectPriceAttenuation")]
	[Tunable]
	public static int kStolenObjectPriceAttenuationThreshold = 100;

	[TunableComment("Multiplier on the portion of the value of a stolen object over the threshold [0-1].")]
	[Tunable]
	public static float kStolenObjectPriceAttenuation = 0.1f;

	[Tunable]
	[TunableComment("Positive float - vertical distance, such that (if indoors) objects whose bounding boxes come within this vertical distance of the floor above are counted as clipping the ceiling.")]
	public static float kCeilingClipThreshold = 0.05f;

	[Tunable]
	[TunableComment("Range:  1 - ???  Description:  Radius in meters a Sim looks for an object to run a common interaction on.")]
	private static float kRadiusForCommonInteractionObjects = 10f;

	[TunableComment("For global 'Sit' interaction to make Sims more likely to autonomously choose to sit on objects with higher Comfy scores.  Each point of Comfy score that a sittable object has is multiplied by this value, and that is added to 1.0 to get the sitting multiplier due to Comfy.")]
	[Tunable]
	private static float kSitAdditionalPercentPerComfyPoint = 0.05f;

	[TunableComment("Number of days until a kleptomaniac swiped object is respawned.")]
	[Tunable]
	private static float kKleptoRespawnTimeDays = 5f;

	private static GameObject sLastHoverTarget;

	private static IGameObject sPreviousHandToolMovementParent = null;

	private static Slot sPreviousHandToolMovementSlot = Slot.None;

	private long mLastBlocked;

	private float kMaxDeviationFromCircle = 2f;

	[CompilerGenerated]
	private static Converter<object, Type> <>9__CachedAnonymousMethodDelegate1;

	public List<Sim> RoutingReferenceList => mRoutingReferenceList;

	public virtual EnvironmentMotive EnvironmentTuning => kEnvironmentTuning;

	public virtual LookAtTuning LookAtTuning => sBaseLookAtTuning;

	public static float RouteSpeed => kRouteSpeed;

	public bool IsOnDivingFloor
	{
		get
		{
			if (Level == 0 && LotCurrent != null)
			{
				return LotCurrent.IsDivingLot;
			}
			return false;
		}
	}

	public virtual float KleptoRespawnTimeDays => kKleptoRespawnTimeDays;

	public List<InteractionObjectPair> Interactions
	{
		get
		{
			if (mInteractions == null)
			{
				mInteractions = new List<InteractionObjectPair>();
			}
			return mInteractions;
		}
	}

	public virtual Vector3 DisplayPosition => Sims3.SimIFace.Objects.GetDisplayPosition(base.ObjectId);

	public virtual Vector3 Position => Sims3.SimIFace.Objects.GetPosition(base.ObjectId);

	public Vector2 PositionXZ
	{
		get
		{
			Vector3 position = Position;
			return new Vector2(position.x, position.z);
		}
	}

	public virtual Vector3 PositionOnFloor
	{
		get
		{
			Vector3 position = Position;
			if (position != Vector3.OutOfWorld && position != Vector3.Empty && position != Vector3.Invalid)
			{
				position.y -= HeightAboveFloor;
			}
			return position;
		}
	}

	public float HeightAboveFloor => Sims3.SimIFace.Objects.GetHeightAboveFloor(base.ObjectId);

	public Vector3 ForwardVector => Sims3.SimIFace.Objects.GetForward(base.ObjectId);

	public Vector3 UpVector => Sims3.SimIFace.Objects.GetTransform(base.ObjectId).up.V3;

	public Vector3 SideVector => Sims3.SimIFace.Objects.GetTransform(base.ObjectId).right.V3;

	public Vector3 Dimensions
	{
		get
		{
			BoundingBox boundingBox = Sims3.SimIFace.Objects.GetBoundingBox(base.ObjectId);
			return boundingBox.max - boundingBox.min;
		}
	}

	public BoundingBox BoundingBox => Sims3.SimIFace.Objects.GetBoundingBox(base.ObjectId);

	public Matrix44 Transform
	{
		get
		{
			return Sims3.SimIFace.Objects.GetTransform(base.ObjectId);
		}
		set
		{
			Sims3.SimIFace.Objects.SetTransform(base.ObjectId, value);
		}
	}

	public int Level => mLevel;

	public int StaleRoomId => mRoomId;

	public int RoomId => mRoomId;

	public Lot LotCurrent
	{
		get
		{
			GameObject gameObject = this;
			for (GameObject gameObject2 = (GameObject)gameObject.Parent; gameObject2 != null; gameObject2 = (GameObject)gameObject.Parent)
			{
				if (gameObject is Sim)
				{
					return gameObject.mLotCurrent;
				}
				gameObject = gameObject2;
			}
			return gameObject.mLotCurrent;
		}
	}

	public Lot InternalLotCurrent => mLotCurrent;

	public GameObject GameObjectStolenFrom => ObjectOwnerComponent?.GameObjectStolenFrom;

	protected virtual bool UsableByCommonInteractions => true;

	public Sim Thief => ObjectOwnerComponent?.Thief;

	public virtual bool InUse
	{
		get
		{
			for (IGameObject parent = Parent; parent != null; parent = parent.Parent)
			{
				if (parent is Sim)
				{
					return true;
				}
				if (parent.ObjectId == base.ObjectId)
				{
					break;
				}
			}
			return mActorsUsingMe.Count > 0;
		}
	}

	public bool MovingToOtherLot
	{
		get
		{
			return HasFlags(FlagField.MovingToOtherLot);
		}
		set
		{
			SetFlags(FlagField.MovingToOtherLot, value);
		}
	}

	public int UseCount => mActorsUsingMe.Count;

	public virtual SimQueue SimLine => null;

	public bool InteractionsDisabled => InteractionsAreDisabled(InteractionsDisabledType.All);

	public SculptureComponent SculptureComponent => GetComponent<SculptureComponent>();

	public BuildBuyProduct Product
	{
		get
		{
			if (!mbProductInited)
			{
				mbProductInited = true;
				mProduct = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Object, GetResourceKey());
			}
			return mProduct;
		}
	}

	public virtual string CatalogName
	{
		get
		{
			BuildBuyProduct product = Product;
			if (product == null)
			{
				return "";
			}
			return Sims3.UI.Responder.Instance.LocalizationModel.FillInTokens(false, product.CatalogName);
		}
	}

	public virtual string ObjectInstanceName
	{
		get
		{
			BuildBuyProduct product = Product;
			if (product == null)
			{
				return "";
			}
			return product.ObjectInstanceName;
		}
	}

	public virtual string CatalogDescription
	{
		get
		{
			BuildBuyProduct product = Product;
			if (product == null)
			{
				return "";
			}
			return product.Description;
		}
	}

	public uint BuildCategoryFlags
	{
		get
		{
			BuildBuyProduct product = Product;
			if (!(product != null))
			{
				return 0u;
			}
			return product.BuildCategoryFlags;
		}
	}

	public uint BuyCategoryFlags
	{
		get
		{
			BuildBuyProduct product = Product;
			if (!(product != null))
			{
				return 0u;
			}
			return product.BuyCategoryFlags;
		}
	}

	public ulong BuySubCategoryFlags
	{
		get
		{
			BuildBuyProduct product = Product;
			if (!(product != null))
			{
				return 0uL;
			}
			return product.BuySubCategoryFlags;
		}
	}

	public ulong BuySubCategory2Flags
	{
		get
		{
			BuildBuyProduct product = Product;
			if (!(product != null))
			{
				return 0uL;
			}
			return product.BuySubCategory2Flags;
		}
	}

	public uint RoomTypeFlags
	{
		get
		{
			BuildBuyProduct product = Product;
			if (!(product != null))
			{
				return 0u;
			}
			return product.RoomTypeFlags;
		}
	}

	public ResourceKey CatalogModelKey
	{
		get
		{
			BuildBuyProduct product = Product;
			if (!(product != null))
			{
				return ResourceKey.kInvalidResourceKey;
			}
			return product.ModelResourceKey;
		}
	}

	public bool CanPetSitUnder
	{
		get
		{
			BuildBuyProduct product = Product;
			if (!(product != null))
			{
				return false;
			}
			return product.CanPetSitUnder;
		}
	}

	public bool CanPetJumpOn
	{
		get
		{
			BuildBuyProduct product = Product;
			if (!(product != null))
			{
				return false;
			}
			return product.CanPetJumpOn;
		}
	}

	public bool CanLargeAnimalUse
	{
		get
		{
			BuildBuyProduct product = Product;
			if (!(product != null))
			{
				return false;
			}
			return product.CanLargeAnimalUse;
		}
	}

	public IGameObject Parent
	{
		get
		{
			ObjectGuid parentId = Slots.GetParentId(base.ObjectId);
			return GetObject(parentId);
		}
	}

	public virtual bool EmitsLight => false;

	public virtual bool IsOutside => World.IsPositionOutside(Position);

	public bool IsOnRoof => World.IsOnRoof(base.ObjectId.mValue);

	public virtual bool IsInPublicResidentialRoom
	{
		get
		{
			Lot lotCurrent = LotCurrent;
			if (lotCurrent != null && lotCurrent.HasVirtualResidentialSlots)
			{
				return lotCurrent.IsRoomPublic(RoomId);
			}
			return false;
		}
	}

	public virtual bool IsInHiddenResidentialRoom
	{
		get
		{
			Lot lotCurrent = LotCurrent;
			if (lotCurrent != null && lotCurrent.HasVirtualResidentialSlots)
			{
				return lotCurrent.IsRoomHidden(RoomId);
			}
			return false;
		}
	}

	public bool Charred
	{
		get
		{
			return HasFlags(FlagField.Charred);
		}
		set
		{
			if (value)
			{
				if (!HasFlags(FlagField.Charred))
				{
					AddFlags(FlagField.Charred);
					SetMaterial("Burnt");
					if (!(this is FireSource))
					{
						ComeAndSeeComponent.AddComeAndSeeComponent(this, ComeAndSeeType.Charred);
					}
					OnCharredChanged(charred: true);
					ObjectStateChanged();
				}
			}
			else if (HasFlags(FlagField.Charred))
			{
				RemoveFlags(FlagField.Charred);
				SetMaterial("Default");
				ComeAndSeeComponent.RemoveComeAndSeeComponent(this, ComeAndSeeType.Charred);
				OnCharredChanged(charred: false);
			}
		}
	}

	public bool Scratched
	{
		get
		{
			return HasFlags(FlagField.Scratched);
		}
		set
		{
			if (value)
			{
				if (!HasFlags(FlagField.Scratched))
				{
					AddFlags(FlagField.Scratched);
					OnScratchedChanged(scratched: true);
				}
			}
			else if (HasFlags(FlagField.Scratched))
			{
				RemoveFlags(FlagField.Scratched);
				OnScratchedChanged(scratched: false);
			}
		}
	}

	public bool Smashed
	{
		get
		{
			return HasFlags(FlagField.Smashed);
		}
		set
		{
			SetFlags(FlagField.Smashed, value);
		}
	}

	public virtual int Cost
	{
		get
		{
			if (mIntPrice == -1)
			{
				BuildBuyProduct product = Product;
				mIntPrice = ((!(product == null)) ? ((int)product.Price) : 0);
			}
			return mIntPrice;
		}
	}

	public int Value
	{
		get
		{
			if (Charred || Smashed)
			{
				return 0;
			}
			int num = 0;
			if (SculptureComponent != null)
			{
				num = SculptureComponent.Value;
			}
			else if (mValueModifier < 0 || !InteriorDesigner.ShouldApplyDefaultBuybackFactor(this))
			{
				num = ((!(this is IHasCustomPrice)) ? Math.Max(0, PurchasedPrice + mValueModifier) : (this as IHasCustomPrice).CustomPrice);
			}
			else
			{
				float num2 = InteriorDesigner.kBuybackValueFactor * (float)(PurchasedPrice + mValueModifier);
				num = Math.Max(0, (int)num2);
			}
			if (HasFlags(FlagField.IsStolen) && num > kStolenObjectPriceAttenuationThreshold)
			{
				num = kStolenObjectPriceAttenuationThreshold + (int)Math.Floor((float)(num - kStolenObjectPriceAttenuationThreshold) * kStolenObjectPriceAttenuation);
			}
			return num;
		}
	}

	public int PurchasedPrice
	{
		get
		{
			if (mPurchasedPrice < 0)
			{
				return Cost;
			}
			return mPurchasedPrice;
		}
	}

	protected int ValueModifier
	{
		get
		{
			return mValueModifier;
		}
		set
		{
			if (mMinValueModifier == 1)
			{
				mMinValueModifier = (int)((float)PurchasedPrice * (0f - kDepreciationLimit));
			}
			mValueModifier = Math.Max(value, mMinValueModifier);
		}
	}

	public bool IsHaunted
	{
		get
		{
			foreach (Sim item in mActorsUsingMe)
			{
				if (item.IsGhostOrHasGhostBuff && item.InteractionQueue.RunningInteraction is IHauntInteraction hauntInteraction && hauntInteraction.ObjectBeingHaunted == this)
				{
					return true;
				}
			}
			return false;
		}
	}

	public bool IsWallObject
	{
		get
		{
			BuildBuyProduct product = Product;
			if (!(product == null))
			{
				return product.IsWallObject;
			}
			return false;
		}
	}

	public virtual bool IsOnWall
	{
		get
		{
			if (!InWorld || !IsWallObject)
			{
				return false;
			}
			LotLocation location = LotLocation.Invalid;
			LotLocation location2 = LotLocation.Invalid;
			if (World.GetLotLocation(Position, ref location) == 0)
			{
				return false;
			}
			if (World.GetLotLocation(Position - ForwardVector, ref location2) == 0)
			{
				return false;
			}
			return World.WallExistsBetween(LotCurrent.LotId, location, location2);
		}
	}

	public virtual bool CanBeLookedAt
	{
		get
		{
			if (LookAtTuning != null)
			{
				return LookAtTuning.LookAtInterestingness > 0;
			}
			return false;
		}
	}

	protected virtual bool IsSimulating => false;

	public bool InWorld => HasFlags(FlagField.InWorld);

	public bool InInventory => HasFlags(FlagField.InInventory);

	public bool IsHiddenForDarkLot => HasFlags(FlagField.HiddenFlagsDarkLot);

	public CommodityInteractionMap CurrentCommodityInteractionMap => mCurrentCommodityInteractionMap;

	public virtual ulong ObjectGroupId
	{
		get
		{
			ulong num = World.GetManagerIdForObject(base.Proxy.ObjectId);
			if (num == 0)
			{
				num = World.GlobalObjectManagerId.mValue;
			}
			return num;
		}
	}

	public DonatableComponent Donatable => GetComponent<DonatableComponent>();

	public bool IsRepairable => GetComponent<RepairableComponent>() != null;

	public RepairableComponent Repairable => GetComponent<RepairableComponent>();

	public WorldBuilderDeathComponent WorldBuilderDeath => GetComponent<WorldBuilderDeathComponent>();

	public bool IsUpgradable => GetComponent<UpgradableComponent>() != null;

	public UpgradableComponent Upgradable => GetComponent<UpgradableComponent>();

	public bool IsCleanable => GetComponent<CleanableComponent>() != null;

	public CleanableComponent Cleanable => GetComponent<CleanableComponent>();

	public ITombObjectComponent TombObjectComponent
	{
		get
		{
			ITombObjectComponent component = GetComponent<TombObjectDynamicComponent>();
			if (component != null)
			{
				return component;
			}
			component = GetComponent<TombObjectStaticComponent>();
			if (component != null)
			{
				return component;
			}
			if (!(this is ICanHasTombObjectComponent))
			{
				return null;
			}
			return TombObjectPlaceholderComponent.Singleton;
		}
	}

	public TreasureComponent TreasureComponent => GetComponent<TreasureComponent>();

	public AdventureComponent AdventureComponent => GetComponent<AdventureComponent>();

	public string AdventureKey
	{
		get
		{
			if (AdventureComponent != null)
			{
				return AdventureComponent.AdventureKey;
			}
			if (TombObjectComponent != null)
			{
				return TombObjectComponent.AdventureKey;
			}
			return string.Empty;
		}
	}

	public bool IsSittable => GetComponent<SittableComponent>() != null;

	public SittableComponent Sittable => GetComponent<SittableComponent>();

	public PetSurfaceComponent PetSurfaceComponent => GetComponent<PetSurfaceComponent>();

	public bool IsItem => ItemComp != null;

	public ItemComponent ItemComp
	{
		get
		{
			ItemComponent component = GetComponent<ItemComponent>();
			if (component == null)
			{
				component = GetComponent<IngredientItemComponent>();
			}
			return component;
		}
	}

	public bool HasInventory => GetComponent<InventoryComponent>() != null;

	public virtual InventoryComponent InventoryComp => GetComponent<InventoryComponent>();

	public Inventory Inventory => InventoryComp?.Inventory;

	public RoutingComponent RoutingComponent => GetComponent<RoutingComponent>();

	public OverlayComponent OverlayComponent => GetComponent<OverlayComponent>();

	public NameComponent NameComponent => GetComponent<NameComponent>();

	public PlantableComponent Plantable => GetComponent<PlantableComponent>();

	public FertilizerComponent FertilizerComp => GetComponent<FertilizerComponent>();

	public PartComponent PartComponent
	{
		get
		{
			PartComponent component = GetComponent<PartComponent>();
			if (component == null)
			{
				component = GetComponent<SittableComponent>();
			}
			return component;
		}
	}

	public PortalComponent PortalComponent => GetComponent<PortalComponent>();

	public ComeAndSeeComponent ComeAndSee => GetComponent<ComeAndSeeComponent>();

	public HarvestableComponent HarvestableComponent => GetComponent<HarvestableComponent>();

	public UpgradableComponent UpgradableComponent => GetComponent<UpgradableComponent>();

	public ObjectOwnerComponent ObjectOwnerComponent => GetComponent<ObjectOwnerComponent>();

	public ScienceComponent ScienceComponent => GetComponent<ScienceComponent>();

	public SandsOfUnderstandingComponent SandsOfUnderstandingComponent => GetComponent<SandsOfUnderstandingComponent>();

	public AdventureFXComponent AdventureFXComponent => GetComponent<AdventureFXComponent>();

	public OpportunitySetupObjectComponent OpportunitySetupObjectComponent => GetComponent<OpportunitySetupObjectComponent>();

	public MaintenanceComponent MaintenenceComponent => GetComponent<MaintenanceComponent>();

	public BoobyTrapComponent BoobyTrapComponent => GetComponent<BoobyTrapComponent>();

	public CatHuntingComponent CatHuntingComponent => GetComponent<CatHuntingComponent>();

	public ResortStaffedObjectComponent ResortStaffedObjectComponent => GetComponent<ResortStaffedObjectComponent>();

	public List<Sim> ReferenceList => mReferenceList;

	public List<Sim> ActorsUsingMe => mActorsUsingMe;

	public List<SimDescription> ActorsUsingMeAsSimDescriptions
	{
		get
		{
			List<SimDescription> list = new List<SimDescription>();
			foreach (Sim item in ActorsUsingMe)
			{
				list.Add(item.SimDescription);
			}
			return list;
		}
	}

	public bool IsOnHandTool
	{
		get
		{
			if (base.ObjectId == World.HandToolGetObjectHeld())
			{
				return true;
			}
			SceneMgrWindow sceneWindow = UIManager.GetSceneWindow();
			if (sceneWindow != null)
			{
				return base.ObjectId == sceneWindow.TopDraggedObject;
			}
			return false;
		}
	}

	public bool IsBlocked
	{
		get
		{
			if (mLastBlocked == 0)
			{
				return false;
			}
			long num = SimClock.ConvertToTicks(kBlockingTimeToTestOut, TimeUnit.Minutes);
			long num2 = SimClock.CurrentTicks - mLastBlocked;
			if (num2 < num)
			{
				return true;
			}
			return false;
		}
	}

	public bool IsOrHasBeenBlocked => GetBlockingScore() < 1f;

	public event ObjectDisposedEvent ObjectDisposed;

	private static string LocalizeString(string name, params object[] parameters)
	{
		return Localization.LocalizeString("Gameplay/Abstracts/GameObject:" + name, parameters);
	}

	public void StartOneShotFunction(Function f, OneShotFunctionDisposeFlag disposeFlags)
	{
		ObjectGuid oneShotFunctionHandle = Simulator.AddObject(new OneShotFunction(f));
		OneShotFunctionData item = new OneShotFunctionData
		{
			sourceObjectID = base.ObjectId,
			oneShotFunctionHandle = oneShotFunctionHandle,
			disposeFlags = disposeFlags
		};
		sOneShotFunctionList.Add(item);
	}

	public void StartOneShotFunctionTask(Function f, OneShotFunctionDisposeFlag disposeFlags)
	{
		ObjectGuid oneShotFunctionHandle = Simulator.AddObject(new OneShotFunctionTask(f));
		OneShotFunctionData item = new OneShotFunctionData
		{
			sourceObjectID = base.ObjectId,
			oneShotFunctionHandle = oneShotFunctionHandle,
			disposeFlags = disposeFlags
		};
		sOneShotFunctionList.Add(item);
	}

	public void AddOneShotFunction(ObjectGuid oneShotHandle, OneShotFunctionDisposeFlag disposeFlags)
	{
		OneShotFunctionData item = new OneShotFunctionData
		{
			sourceObjectID = base.ObjectId,
			oneShotFunctionHandle = oneShotHandle,
			disposeFlags = disposeFlags
		};
		sOneShotFunctionList.Add(item);
	}

	private static void RemoveOneShotFunctionOnReset(ObjectGuid sourceObject)
	{
		int num = 0;
		while (num < sOneShotFunctionList.Count)
		{
			OneShotFunctionData item = sOneShotFunctionList[num];
			if (item.sourceObjectID == sourceObject && (item.disposeFlags & OneShotFunctionDisposeFlag.OnReset) == OneShotFunctionDisposeFlag.OnReset)
			{
				sOneShotFunctionList.Remove(item);
				Simulator.DestroyObject(item.oneShotFunctionHandle);
			}
			else
			{
				num++;
			}
		}
	}

	private static void RemoveOneShotFunctionOnDispose(ObjectGuid sourceObject)
	{
		int num = 0;
		while (num < sOneShotFunctionList.Count)
		{
			OneShotFunctionData item = sOneShotFunctionList[num];
			if (item.sourceObjectID == sourceObject)
			{
				sOneShotFunctionList.Remove(item);
				Simulator.DestroyObject(item.oneShotFunctionHandle);
			}
			else
			{
				num++;
			}
		}
	}

	public static void RemoveOneShotFunctionOnFinish(ObjectGuid oneShotFunctionHandle)
	{
		for (int i = 0; i < sOneShotFunctionList.Count; i++)
		{
			OneShotFunctionData item = sOneShotFunctionList[i];
			if (item.oneShotFunctionHandle == oneShotFunctionHandle)
			{
				sOneShotFunctionList.Remove(item);
				break;
			}
		}
	}

	public bool IsOneShotValidForThisObject(ObjectGuid oneShotHandle)
	{
		foreach (OneShotFunctionData sOneShotFunction in sOneShotFunctionList)
		{
			if (sOneShotFunction.oneShotFunctionHandle == oneShotHandle && base.ObjectId == sOneShotFunction.sourceObjectID)
			{
				return true;
			}
		}
		return false;
	}

	public void AddToRoutingReferenceList(Sim actor)
	{
		if (mRoutingReferenceList == null)
		{
			mRoutingReferenceList = new List<Sim>();
		}
		mRoutingReferenceList.Add(actor);
	}

	public void RemoveFromRoutingReferenceList(Sim actor)
	{
		if (mRoutingReferenceList != null)
		{
			mRoutingReferenceList.Remove(actor);
		}
	}

	[LoadField("mHiddenFlags")]
	private void LoadFieldHiddenFlags(HiddenFlags value)
	{
		SetFlags(FlagField.HiddenFlagsFootprint, (value & HiddenFlags.Footprint) != 0);
		SetFlags(FlagField.HiddenFlagsModel, (value & HiddenFlags.Model) != 0);
		SetFlags(FlagField.HiddenFlagsDarkLot, (value & HiddenFlags.Darklot) != 0);
	}

	[LoadField("mbMovingToOtherLot")]
	private void LoadFieldMovingToOtherLot(bool value)
	{
		MovingToOtherLot = value;
	}

	private bool HasFlags(FlagField test)
	{
		return (mFlags & test) == test;
	}

	public void AddFlags(FlagField add)
	{
		mFlags |= add;
	}

	public void RemoveFlags(FlagField remove)
	{
		mFlags &= (FlagField)(ushort)(~(int)remove);
	}

	public void SetFlags(FlagField flags, bool add)
	{
		if (add)
		{
			mFlags |= flags;
		}
		else
		{
			mFlags &= (FlagField)(ushort)(~(int)flags);
		}
	}

	public int GetRoomId(eRoomDefinition roomDef)
	{
		return World.GetRoomId(Position, roomDef);
	}

	protected virtual float GetRoutePendingAutonomyMultiplier()
	{
		return kAutonomyMultiplierForObjectSelectionWhenSomeSimIsRouting;
	}

	public virtual float GetInUseAutonomyMultiplier(Sim actor)
	{
		if (InUse)
		{
			return kAutonomyMultiplierForObjectSelectionWhenInUse;
		}
		if (mRoutingReferenceList != null && mRoutingReferenceList.Count > 0)
		{
			return GetRoutePendingAutonomyMultiplier();
		}
		return 1f;
	}

	public bool ContainsObjectInUse()
	{
		Slot[] containmentSlots = GetContainmentSlots();
		if (containmentSlots.Length > 0)
		{
			List<GameObject> containedObjectList = GetContainedObjectList<GameObject>(containmentSlots);
			foreach (GameObject item in containedObjectList)
			{
				if (item.InUse)
				{
					return true;
				}
			}
		}
		return false;
	}

	public bool InteractionsAreDisabled(ref InteractionInstanceParameters parameters)
	{
		InteractionsDisabledType type = ((!parameters.EffectivelyAutonomous) ? InteractionsDisabledType.UserDirected : InteractionsDisabledType.Autonomous);
		if (parameters.Actor is Sim sim)
		{
			return InteractionsAreDisabled(sim, type);
		}
		return InteractionsAreDisabled(type);
	}

	public bool InteractionsAreDisabled(Sim sim, InteractionsDisabledType type)
	{
		return GetComponent<InteractionsDisabledComponent>()?.InteractionsAreDisabled(sim.SimDescription.SimDescriptionId, type) ?? false;
	}

	public bool InteractionsAreDisabled(InteractionsDisabledType type)
	{
		return GetComponent<InteractionsDisabledComponent>()?.InteractionsAreDisabled(type) ?? false;
	}

	public IViewableBase GetViewable()
	{
		if (SculptureComponent != null)
		{
			return SculptureComponent;
		}
		if (CatHuntingComponent != null)
		{
			return CatHuntingComponent;
		}
		return this as IViewable;
	}

	public bool GetBuildBuyCategoryFlags(out uint buildFlags, out uint buyFlags, out ulong buySubCategoryFlags, out ulong buySubCategory2Flags)
	{
		buildFlags = 0u;
		buyFlags = 0u;
		buySubCategoryFlags = 0uL;
		buySubCategory2Flags = 0uL;
		BuildBuyProduct product = Product;
		if (product != null)
		{
			buildFlags = product.BuildCategoryFlags;
			buyFlags = product.BuyCategoryFlags;
			buySubCategoryFlags = product.BuySubCategoryFlags;
			buySubCategory2Flags = product.BuySubCategory2Flags;
			return true;
		}
		return false;
	}

	public void SetModel(string modelName)
	{
		SetModel(modelName, ProductVersion.BaseGame);
	}

	public void SetModel(string modelName, ProductVersion version)
	{
		uint groupId = ResourceUtils.ProductVersionToGroupId(version);
		World.ObjectSetModel(base.ObjectId, modelName, groupId);
	}

	public void SetModel(ResourceKey modelKey)
	{
		World.ObjectSetModel(base.ObjectId, modelKey);
	}

	public void SetModelForModularObject(int modelIndex)
	{
		if (modelIndex < 0)
		{
			return;
		}
		ResourceKey[] keyTable = ModularBuyModeObjectRegistry.GetKeyTable(this);
		if (keyTable != null && modelIndex < keyTable.Length)
		{
			BuildBuyProduct product = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Object, keyTable[modelIndex]);
			if (!(product == null))
			{
				SetModel(product.ModelResourceKey);
			}
		}
	}

	public void PreloadMaterial(string materialSetName)
	{
		World.ObjectPreloadMaterial(base.ObjectId, materialSetName);
	}

	public void SetMaterial(string materialSetName)
	{
		World.ObjectSetMaterial(base.ObjectId, materialSetName, 0f, bTransitionToOverlay: true);
	}

	public void SetMaterialTransitionToOverlay(string materialSetName, float transitionTime)
	{
		World.ObjectSetMaterial(base.ObjectId, materialSetName, transitionTime, bTransitionToOverlay: true);
	}

	public void SetMaterialTransitionFromOverlay(string materialSetName, float transitionTime)
	{
		World.ObjectSetMaterial(base.ObjectId, materialSetName, transitionTime, bTransitionToOverlay: false);
	}

	public virtual void SetOpacity(float opacity, float transitionTime)
	{
		TombRoomManager.SetOpacity(this, opacity, transitionTime);
	}

	public virtual void SetOpacityTransition(float opacity1, float transitionTime, float opacity2)
	{
		TombRoomManager.SetOpacityTransition(this, opacity1, transitionTime, opacity2);
	}

	public void FadeIn()
	{
		FadeIn(yield: false);
	}

	public void FadeIn(bool yield)
	{
		FadeIn(yield, kGlobalObjectFadeTime);
	}

	public void FadeIn(bool yield, float fadeTime)
	{
		SetHiddenFlags((HiddenFlags)((uint)GetHiddenFlags() & 0xFFFFFFFEu));
		SetOpacity(1f, fadeTime);
		if (yield && !GameUtils.IsPaused())
		{
			DateAndTime previousDateAndTime = SimClock.CurrentTime();
			while (SimClock.ElapsedTime(TimeUnit.Minutes, previousDateAndTime) <= fadeTime)
			{
				Simulator.Sleep(30u);
			}
		}
	}

	public void FadeOutThisAndChildren(bool yield, List<GameObject> fadedOut)
	{
		foreach (GameObject containedObject in GetContainedObjectList<GameObject>(GetContainmentSlots()))
		{
			containedObject.FadeOutThisAndChildren(fadedOut);
		}
		FadeOut(yield);
		fadedOut.Add(this);
	}

	public void FadeOutThisAndChildren(List<GameObject> fadedOut)
	{
		FadeOutThisAndChildren(yield: false, fadedOut);
	}

	public void FadeOut()
	{
		FadeOut(yield: false, destroyObject: false, kGlobalObjectFadeTime);
	}

	public void FadeOut(bool yield)
	{
		FadeOut(yield, destroyObject: false, kGlobalObjectFadeTime);
	}

	public void FadeOut(bool yield, bool destroyObject)
	{
		FadeOut(yield, destroyObject, kGlobalObjectFadeTime);
	}

	public void FadeOut(bool yield, bool destroyObject, float fadeTime)
	{
		if (destroyObject)
		{
			FadeOut(yield, fadeTime, DestroyObjectOnFadeOutCallBack);
		}
		else
		{
			FadeOut(yield, fadeTime, null);
		}
	}

	public void FadeOut(bool yield, float fadeTime, AlarmTimerCallback callback)
	{
		SetOpacity(0f, fadeTime);
		if (yield)
		{
			DateAndTime previousDateAndTime = SimClock.CurrentTime();
			if (!GameUtils.IsPaused())
			{
				while (SimClock.ElapsedTime(TimeUnit.Minutes, previousDateAndTime) <= fadeTime)
				{
					Simulator.Sleep(30u);
				}
			}
			callback?.Invoke();
		}
		else if (callback != null)
		{
			AlarmManager.Global.AddAlarm(fadeTime, TimeUnit.Minutes, callback, "Fade Out Callback", AlarmType.AlwaysPersisted, this);
		}
	}

	private void DestroyObjectOnFadeOutCallBack()
	{
		Destroy();
	}

	public void SetColorTint(float red, float green, float blue, float transitionTime)
	{
		World.ObjectSetColorTint(base.ObjectId, red, green, blue, transitionTime);
	}

	public void SetColorTintTransition(float red1, float green1, float blue1, float transitionTime, float red2, float green2, float blue2)
	{
		World.ObjectSetColorTintTransition(base.ObjectId, red1, green1, blue1, transitionTime, red2, green2, blue2);
	}

	public void ResetBindPose()
	{
		World.ObjectResetBindPose(base.ObjectId);
	}

	public void ResetBindPoseWithRotation()
	{
		World.ObjectResetBindPoseWithRotation(base.ObjectId);
	}

	public bool EnableFootprint(uint footprintNameHash)
	{
		return World.ObjectEnableFootprint(base.ObjectId, footprintNameHash, enable: true);
	}

	public bool EnableFootprintAndPushSims(uint footprintNameHash, Sim actor)
	{
		return EnableFootprintAndPushSims(footprintNameHash, actor, null, 0.123f, waitForPushes: true);
	}

	public bool EnableFootprintAndPushSims(uint footprintNameHash, Sim actor, bool waitForPushes)
	{
		return EnableFootprintAndPushSims(footprintNameHash, actor, null, 0.123f, waitForPushes);
	}

	public bool EnableFootprintAndPushSims(uint footprintNameHash, Sim actor, List<Sim> exceptions)
	{
		return EnableFootprintAndPushSims(footprintNameHash, actor, exceptions, 0.123f, waitForPushes: true);
	}

	public bool EnableFootprintAndPushSims(uint footprintNameHash, Sim actor, List<Sim> exceptions, float footprintExtension)
	{
		return EnableFootprintAndPushSims(footprintNameHash, actor, exceptions, footprintExtension, waitForPushes: true);
	}

	public bool EnableFootprintAndPushSims(uint footprintNameHash, Sim actor, List<Sim> exceptions, bool waitForPushes)
	{
		return EnableFootprintAndPushSims(footprintNameHash, actor, exceptions, 0.123f, waitForPushes);
	}

	public bool EnableFootprintAndPushSims(uint footprintNameHash, Sim actor, List<Sim> exceptions, float footprintExtension, bool waitForPushes)
	{
		bool flag = PushSimsFromFootprint(footprintNameHash, actor, exceptions, waitForPushes, footprintExtension);
		bool result = World.ObjectEnableFootprint(base.ObjectId, footprintNameHash, enable: true);
		if (flag)
		{
			return result;
		}
		return false;
	}

	public bool PushSimsFromFootprint(uint footprintNameHash, Sim actor, List<Sim> exceptions, bool waitForPushes)
	{
		return PushSimsFromFootprint(footprintNameHash, actor, exceptions, waitForPushes, 0.987f);
	}

	public bool PushSimsFromFootprint(uint footprintNameHash, Sim actor, List<Sim> exceptions, bool waitForPushes, float footprintExtension)
	{
		return PushSimsFromFootprint(footprintNameHash, actor, exceptions, waitForPushes, footprintExtension, bGangwayPush: false);
	}

	public bool PushSimsFromFootprint(uint footprintNameHash, Sim actor, List<Sim> exceptions, bool waitForPushes, float footprintExtension, bool bGangwayPush)
	{
		AddExceptions(actor, ref exceptions);
		bool result = false;
		if (GetFootprintExtents(footprintNameHash, out var v, out var v2, out var level))
		{
			float levelHeight = World.GetLevelHeight(v.x, v.y, level);
			Vector3 vector = new Vector3(v.x, levelHeight, v.y);
			Vector3 vector2 = new Vector3(v2.x, levelHeight, v2.y);
			float num = footprintExtension;
			if (footprintExtension == 0.987f)
			{
				num = 0.123f;
			}
			Vector3 vector3 = (vector2 - vector).Normalize();
			vector -= vector3 * num;
			vector2 += vector3 * num;
			Vector3 vector4 = (vector + vector2) * 0.5f;
			Vector3 vector5 = vector2 - vector;
			vector5.y = 0f;
			float num2 = vector5.Length() * 0.5f;
			List<Sim> list = new List<Sim>(Queries.GetSimsIntersectingFootprint(base.ObjectId, footprintNameHash, footprintExtension));
			if (exceptions != null)
			{
				foreach (Sim exception in exceptions)
				{
					list.Remove(exception);
				}
			}
			List<Sim> list2 = new List<Sim>();
			if (footprintExtension == 0.987f)
			{
				foreach (Sim item in list)
				{
					if (item.IsHuman)
					{
						if ((item.Position - vector4).Length() <= num2)
						{
							list2.Add(item);
						}
					}
					else
					{
						list2.Add(item);
					}
				}
			}
			else
			{
				list2 = list;
			}
			float minPushAwayDist = SimRoutingComponent.PushSimsAwayDistanceFromFootprintMin;
			float maxPushAwayDist = 2f * num2 + 1f;
			if (bGangwayPush)
			{
				minPushAwayDist = num2;
			}
			result = RoutingComponent.PushSimsStatic(actor, list2, minPushAwayDist, maxPushAwayDist, allowPushOutOfConversation: false, waitForPushes, new InteractionPriority(InteractionPriorityLevel.Zero), bForceAllowPushOutOfInteraction: true);
		}
		return result;
	}

	private static void AddExceptions(Sim actor, ref List<Sim> exceptions)
	{
		if (actor != null && actor.Posture != null && actor.Posture.Container is Sim sim && sim.SimDescription.ToddlerOrBelow)
		{
			if (exceptions == null)
			{
				exceptions = new List<Sim>();
			}
			if (!exceptions.Contains(sim))
			{
				exceptions.Add(sim);
			}
		}
	}

	public bool PushSimsFromRadius(Sim actor, List<Sim> exceptions, bool waitForPushes, float radius)
	{
		AddExceptions(actor, ref exceptions);
		List<Sim> list = new List<Sim>(Queries.GetObjects<Sim>(Position, radius));
		if (exceptions != null)
		{
			foreach (Sim exception in exceptions)
			{
				list.Remove(exception);
			}
		}
		return RoutingComponent.PushSimsStatic(actor, list, radius, 2f * radius + 1f, allowPushOutOfConversation: false, waitForPushes, new InteractionPriority(InteractionPriorityLevel.Zero), bForceAllowPushOutOfInteraction: true);
	}

	public bool DisableFootprint(uint footprintNameHash)
	{
		return World.ObjectEnableFootprint(base.ObjectId, footprintNameHash, enable: false);
	}

	public bool EnableFootprint(string footprintName)
	{
		return World.ObjectEnableFootprint(base.ObjectId, ResourceUtils.HashString32(footprintName), enable: true);
	}

	public bool DisableFootprint(string footprintName)
	{
		return World.ObjectEnableFootprint(base.ObjectId, ResourceUtils.HashString32(footprintName), enable: false);
	}

	public bool IsFootprintEnabled(uint footprintNameHash)
	{
		return World.ObjectIsFootprintEnabled(base.ObjectId, footprintNameHash);
	}

	public bool GetFootprintExtents(uint footprintNameHash, out Vector2 v0, out Vector2 v1, out sbyte level)
	{
		return World.ObjectGetFootprintExtents(base.ObjectId, footprintNameHash, out v0, out v1, out level);
	}

	public uint[] GetFootprintNameHashes()
	{
		return World.ObjectGetFootprintNameHashes(base.ObjectId);
	}

	public bool ResetFootprintState()
	{
		return World.ObjectResetFootprintState(base.ObjectId);
	}

	public void EnablePhysicsForLineOfSightChecks()
	{
		if (base.ObjectId != ObjectGuid.InvalidObjectGuid)
		{
			Sims3.SimIFace.Objects.SetVisibleForLOS(base.ObjectId, visible: true);
		}
	}

	public void DisablePhysicsForLineOfSightChecks()
	{
		if (base.ObjectId != ObjectGuid.InvalidObjectGuid)
		{
			Sims3.SimIFace.Objects.SetVisibleForLOS(base.ObjectId, visible: false);
		}
	}

	public bool IsEnabledForPhysicsBasedLineOfSightChecks()
	{
		if (base.ObjectId != ObjectGuid.InvalidObjectGuid)
		{
			return Sims3.SimIFace.Objects.IsVisibleForLOS(base.ObjectId);
		}
		return true;
	}

	protected virtual void OnCharredChanged(bool charred)
	{
	}

	protected virtual void OnScratchedChanged(bool scratched)
	{
		World.ScratchObject(base.ObjectId, scratched);
	}

	public static void InitAppreciationDepreciation()
	{
		sAppreciationDepreciationAlarm = AlarmManager.Global.AddAlarmDay(0f, DaysOfTheWeek.All, AppreciationDepreciationCallback, "Global appreciation/depreciation", AlarmType.NeverPersisted, null);
	}

	public static void ShutdownAppreciationDepreciation()
	{
		AlarmManager.Global.RemoveAlarm(sAppreciationDepreciationAlarm);
	}

	private static void AppreciationDepreciationCallback()
	{
		Sim activeActor = Sim.ActiveActor;
		if (activeActor == null)
		{
			return;
		}
		Lot lotHome = activeActor.LotHome;
		if (lotHome == null)
		{
			return;
		}
		Array objects = Queries.GetObjects<GameObject>(lotHome);
		foreach (GameObject item in objects)
		{
			item.AppreciateDepreciateDailyUpdate();
		}
		foreach (Sim allActor in activeActor.Household.AllActors)
		{
			allActor.Inventory.AppreciateDepreciateInventoryItems();
		}
		lotHome.UpdateCachedCost();
	}

	public static void DepreciateNewPurchasesAndSendBoughtEvent()
	{
		Sim activeActor = Sim.ActiveActor;
		Household household = null;
		if (activeActor != null && activeActor.Household != null)
		{
			household = Sim.ActiveActor.Household;
		}
		if (sNewPurchases != null)
		{
			List<GameObject> list = new List<GameObject>(sNewPurchases);
			foreach (GameObject item in list)
			{
				if (!item.HasBeenDestroyed && household != null)
				{
					foreach (Sim allActor in household.AllActors)
					{
						EventTracker.SendEvent(EventTypeId.kBoughtObject, allActor, item);
						EventTracker.SendEvent(EventTypeId.kHighTechCollector, allActor, item);
						if (item is IStageProp)
						{
							EventTracker.SendEvent(EventTypeId.kBoughtObjectStageProp, allActor, item);
						}
						if (item is IOpportunityObject && allActor.OpportunityManager != null && allActor.HasOpportunity())
						{
							allActor.OpportunityManager.AddOpportunityInteractionIfNecessary(item as IOpportunityObject);
						}
					}
				}
				item.InitialDepreciation();
			}
			sNewPurchases = null;
		}
		sObjectsPickedUpInBuildBuy = null;
		if (sFundsDeltaInBuildBuy != 0f && household != null)
		{
			if (!GameUtils.IsAnyTravelBasedWorld())
			{
				foreach (Sim sim in household.Sims)
				{
					EventTracker.SendEvent(new IncrementalEvent(EventTypeId.kHomeValueIncreasedInBB, sim, null, 0f - sFundsDeltaInBuildBuy));
				}
			}
			household.SendEventsOnFundsChanged((float)household.FamilyFunds - sFundsDeltaInBuildBuy);
		}
		sFundsDeltaInBuildBuy = 0f;
	}

	public static void SendBoughtEventForEditTownMode()
	{
		if (sNewPurchases == null)
		{
			return;
		}
		foreach (GameObject sNewPurchase in sNewPurchases)
		{
			if (!sNewPurchase.HasBeenDestroyed)
			{
				EventTracker.SendEvent(EventTypeId.kBoughtObjectInEditTownMode, null, sNewPurchase);
			}
		}
	}

	protected void AppreciateDepreciateDailyUpdateBase()
	{
		if (SculptureComponent != null)
		{
			SculptureComponent.AppreciateSculpture();
			return;
		}
		int val = (int)((float)Cost * kDailyDepreciation);
		val = Math.Max(1, val);
		ValueModifier -= val;
	}

	public virtual void AppreciateDepreciateDailyUpdate()
	{
		AppreciateDepreciateDailyUpdateBase();
	}

	protected void InitialDepreciationBase()
	{
		ValueModifier = (int)((float)Cost * (0f - kInitialDepreciation));
	}

	public virtual void InitialDepreciation()
	{
		InitialDepreciationBase();
	}

	public void InitialStoreDepreciation(int purchasedPrice)
	{
		mPurchasedPrice = purchasedPrice;
		ValueModifier = (int)((float)purchasedPrice * (0f - kInitialStoreDepreciation));
	}

	public GameObject()
	{
		TypeCompareDelegate = IsThisObjectOfSameType;
	}

	private void Dispose(bool fromDtor)
	{
		RemoveOneShotFunctionOnDispose(base.ObjectId);
		if (sPreviousHandToolMovementParent == this)
		{
			sPreviousHandToolMovementParent = null;
		}
		if (sLastHoverTarget == this)
		{
			sLastHoverTarget = null;
		}
		if (sNewPurchases != null)
		{
			SetFlags(FlagField.JustPurchased, add: false);
			sNewPurchases.Remove(this);
		}
		if (LotCurrent != null)
		{
			SeasonalLotMarker[] objects = LotCurrent.GetObjects<SeasonalLotMarker>();
			if (objects.Length > 0)
			{
				objects[0].Remove(base.ObjectId);
			}
		}
		if (LotManager.sIsBuildBuyModeOn && Household.ActiveHousehold != null)
		{
			NotifySellBase();
			foreach (Sim allActor in Household.ActiveHousehold.AllActors)
			{
				if (allActor != Sim.ActiveActor)
				{
					SendObjectSoldEvent(allActor);
				}
			}
		}
		List<Sim> list = new List<Sim>(mReferenceList);
		foreach (Sim item in list)
		{
			if (item != null && !item.HasBeenDestroyed)
			{
				item.InteractionQueue.PurgeInteractions(this);
			}
		}
		if (mRoutingReferenceList != null)
		{
			foreach (Sim mRoutingReference in mRoutingReferenceList)
			{
				if (mRoutingReference != null && !mRoutingReference.HasBeenDestroyed)
				{
					mRoutingReference.AddExitReason(ExitReason.CanceledByScript);
				}
			}
		}
		if (!(this is SocialJigOnePerson))
		{
			bool flag = !InInventory && !GameStates.IsGameShuttingDown;
			if (mLotCurrent != null)
			{
				if (flag)
				{
					mLotCurrent.PuddleManager.OnDispose(this);
					mLotCurrent.FireManager.OnDispose(this);
				}
				if (this is Sim)
				{
					AlarmManager.Global.OnDispose(this);
				}
				else
				{
					mLotCurrent.AlarmManager?.OnDispose(this);
				}
				mLotCurrent.OnDisposeReaction(this);
			}
			else
			{
				if (AlarmManager.Global != null)
				{
					AlarmManager.Global.OnDispose(this);
				}
				LotManager.GetWorldLot()?.OnDisposeReaction(this);
			}
			if (flag)
			{
				ChangeCommodityInteractionMap(null);
				LotManager.RemoveRoomLookAtAndValidate(this, mLotCurrent, mRoomId);
			}
		}
		mInteractions = null;
		if (Sims3.SimIFace.Environment.HasEditInGameModeSwitch && !GameStates.IsGameShuttingDown)
		{
			WorldBuilderData.Clear(base.ObjectId);
		}
		if (!fromDtor)
		{
			if (InInventory && ItemComp == null && mOwnerLot != null && mOwnerLot.Household != null && mOwnerLot.Household.SharedFamilyInventory != null && mOwnerLot.Household.SharedFamilyInventory.Inventory != null)
			{
				mOwnerLot.Household.SharedFamilyInventory.Inventory.RemoveByForce(this, bFromDispose: true);
			}
			if (mObjComponents != null)
			{
				for (int i = 0; i < mObjComponents.Count; i++)
				{
					mObjComponents[i].Dispose();
				}
				mObjComponents = null;
			}
			GC.SuppressFinalize(this);
		}
		if (this.ObjectDisposed != null)
		{
			this.ObjectDisposed(this);
		}
		EventTracker.SendEvent(EventTypeId.kEventObjectDisposed, null, this);
	}

	public override void Dispose()
	{
		base.Dispose();
		Dispose(fromDtor: false);
	}

	public static void RegisterForDeletePostWorldLoad(GameObject gameObj)
	{
		if (sDeleteObjectsPostWorldLoad == null)
		{
			sDeleteObjectsPostWorldLoad = new List<GameObject>();
		}
		sDeleteObjectsPostWorldLoad.Add(gameObj);
	}

	public static void PostWorldLoadDeleteInvalidObjects()
	{
		if (sDeleteObjectsPostWorldLoad == null)
		{
			return;
		}
		foreach (GameObject item in sDeleteObjectsPostWorldLoad)
		{
			if (item.InInventory)
			{
				Inventory inventory = Inventory.ParentInventory(item);
				inventory.RemoveByForce(item);
			}
			item.Destroy();
		}
		sDeleteObjectsPostWorldLoad.Clear();
		sDeleteObjectsPostWorldLoad = null;
	}

	public virtual Vector3[] GetFirePositions()
	{
		return new Vector3[1] { PositionOnFloor };
	}

	public FireType GetFireType()
	{
		BuildBuyProduct product = Product;
		if (!(product == null))
		{
			return (FireType)product.FireType;
		}
		return FireType.DoesNotBurn;
	}

	public virtual bool IsStealable()
	{
		return StealableFlagSet();
	}

	public virtual bool StealableFlagSet()
	{
		if ((mFlags & FlagField.OwnedBySpawner) != 0)
		{
			return false;
		}
		BuildBuyProduct product = Product;
		if (!(product == null))
		{
			return product.IsStealable;
		}
		return false;
	}

	public virtual InteractionDefinition GetStealInteraction()
	{
		return BurglarSituation.Stealing.Steal.Singleton;
	}

	public void SetStealActors(Sim thief, GameObject victim)
	{
		if (thief == null)
		{
			RemoveComponent<ObjectOwnerComponent>();
			return;
		}
		ObjectOwnerComponent objectOwnerComponent = ObjectOwnerComponent;
		if (objectOwnerComponent == null)
		{
			if (victim != null)
			{
				AddComponent<ObjectOwnerComponent>(new object[2] { victim, thief });
			}
			else
			{
				AddComponent<ObjectOwnerComponent>(new object[2] { thief.LotCurrent, thief });
			}
		}
		else
		{
			objectOwnerComponent.ObjectStolen(thief, victim);
		}
		EventTracker.SendEvent(EventTypeId.kStoleObject, thief, this);
	}

	public void SetRewardGiver(Sim sim)
	{
		AddComponent<ObjectOwnerComponent>(new object[2] { sim, null });
	}

	public virtual bool CanObjBePackedOrSold()
	{
		if (this is ISubObject)
		{
			return false;
		}
		if (IsInPublicResidentialRoom && !(this is ICarryable))
		{
			return this is IPlaceableObject;
		}
		return true;
	}

	public bool IsServiceableBySim(Sim sim)
	{
		Lot activeHouseholdLot = Household.ActiveHouseholdLot;
		Household activeHousehold = Household.ActiveHousehold;
		RealEstateManager realEstateManager = null;
		if (activeHousehold != null)
		{
			realEstateManager = activeHousehold.RealEstateManager;
		}
		Lot lotCurrent = LotCurrent;
		if ((lotCurrent == activeHouseholdLot || (realEstateManager != null && realEstateManager.FindProperty(lotCurrent) != null)) && sim.SimDescription.IsServicePerson && (IsInPublicResidentialRoom || IsInHiddenResidentialRoom) && ServiceSituation.IsSimOnJob(sim))
		{
			return false;
		}
		return true;
	}

	public virtual bool CanBeRepossessed(bool doInUseCheck)
	{
		if (!CanBeRepossessedFlagSet())
		{
			return false;
		}
		if (doInUseCheck && InUse)
		{
			return false;
		}
		if (!InWorld)
		{
			return false;
		}
		if (IsInPublicResidentialRoom)
		{
			return false;
		}
		if (IsInHiddenResidentialRoom)
		{
			return false;
		}
		return true;
	}

	private bool CanBeRepossessedFlagSet()
	{
		BuildBuyProduct product = Product;
		if (!(product == null))
		{
			return product.CanBeReposesed;
		}
		return false;
	}

	public bool CheckObjectPlacement(UserToolUtils.BuildBuyProductType checkForType)
	{
		BuildBuyProduct product = Product;
		if (!(product == null))
		{
			return product.CheckObjectPlacement(checkForType);
		}
		return false;
	}

	public virtual bool WouldBeOnWallAtPosition(Vector3 testPos)
	{
		if (!InWorld || !IsWallObject)
		{
			return false;
		}
		if (Math.Abs(ForwardVector.x) * Math.Abs(ForwardVector.z) > 0.5f)
		{
			Vector3 a = testPos + 0.1f * ForwardVector;
			Vector3 b = testPos - 0.6f * ForwardVector;
			return World.WallExistsBetweenPoints(LotCurrent.LotId, a, b, eRoomDefinition.LightBlocking);
		}
		Vector3 a2 = testPos + 0.1f * ForwardVector;
		Vector3 b2 = testPos - ForwardVector;
		return World.WallExistsBetweenPoints(LotCurrent.LotId, a2, b2, eRoomDefinition.LightBlocking);
	}

	public uint GetSlotNameHashToLookAt()
	{
		LookAtTuning lookAtTuning = LookAtTuning;
		if (lookAtTuning != null)
		{
			string slotNameHashToLookAt = lookAtTuning.SlotNameHashToLookAt;
			if (slotNameHashToLookAt == "")
			{
				return 0u;
			}
			return ResourceUtils.HashString32(slotNameHashToLookAt);
		}
		return 0u;
	}

	public virtual int GetLookAtInterestingness(Sim watcher)
	{
		return LookAtTuning?.LookAtInterestingness ?? 0;
	}

	public virtual void Log(LogLevel level, string group, string message)
	{
	}

	public virtual void LogD(string group, string message)
	{
	}

	public virtual void LogI(string group, string message)
	{
	}

	public virtual void LogW(string group, string message)
	{
	}

	public virtual void LogE(string group, string message)
	{
	}

	private string FormatClassnameForLog(string group)
	{
		return group + " Object:" + GetClassName();
	}

	public string GetObjectLocationInformation()
	{
		try
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendFormat($"\n Name: {GetLocalizedName()}");
			stringBuilder.AppendFormat($"\n Type: {GetType()}");
			stringBuilder.AppendFormat($"\n Object id: {base.ObjectId}");
			stringBuilder.AppendFormat($"\n Position: {Position}");
			stringBuilder.AppendFormat($"\n Room id: {RoomId}");
			stringBuilder.AppendFormat($"\n Level: {Level}");
			stringBuilder.AppendFormat($"\n Flags: {mFlags}");
			Lot lotCurrent = LotCurrent;
			if (lotCurrent != null)
			{
				stringBuilder.AppendFormat($"\n Lot: {lotCurrent}");
				stringBuilder.AppendFormat($"\n Lot Name: {lotCurrent.Name}");
				stringBuilder.AppendFormat($"\n Lot Address: {lotCurrent.Address}");
			}
			else
			{
				stringBuilder.AppendFormat("\n Lot: Invalid");
			}
			return stringBuilder.ToString();
		}
		catch (Exception ex)
		{
			return ex.ToString();
		}
	}

	public string GetTabDelimitedObjectLocationInformation()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendFormat(string.Format(GetLocalizedName()));
		stringBuilder.AppendFormat($"\t{GetType()}");
		stringBuilder.AppendFormat($"\t{base.ObjectId}");
		stringBuilder.AppendFormat($"\t{Position}");
		stringBuilder.AppendFormat($"\t{RoomId}");
		stringBuilder.AppendFormat($"\t{Level}");
		stringBuilder.AppendFormat($"\t{mFlags}");
		Lot lotCurrent = LotCurrent;
		if (lotCurrent != null)
		{
			stringBuilder.AppendFormat($"\t{lotCurrent}");
			stringBuilder.AppendFormat($"\t{lotCurrent.Name}");
			stringBuilder.AppendFormat($"\t{lotCurrent.Address}");
		}
		else
		{
			stringBuilder.AppendFormat("\tNull Lot");
			stringBuilder.AppendFormat("\tNull Lot");
			stringBuilder.AppendFormat("\tNull Lot");
		}
		return stringBuilder.ToString();
	}

	public virtual bool AttemptToPutInSafeLocation(bool sendHome)
	{
		if (InInventory)
		{
			return true;
		}
		Vector3 pos = Vector3.Invalid;
		Vector3 fwd = Vector3.Invalid;
		World.FindGoodLocationParams fglParams = new World.FindGoodLocationParams(Position);
		if ((!sendHome || mOwnerLot == LotCurrent) && !GlobalFunctions.FindGoodLocation(this, fglParams, out pos, out fwd))
		{
			fglParams.BooleanConstraints = FindGoodLocationBooleans.None;
			GlobalFunctions.FindGoodLocation(this, fglParams, out pos, out fwd);
		}
		if (pos == Vector3.Invalid && mOwnerLot != null)
		{
			Mailbox mailbox = mOwnerLot.FindMailbox();
			if (mailbox != null)
			{
				fglParams.StartPosition = mailbox.Position;
				fglParams.BooleanConstraints = FindGoodLocationBooleans.PreferEmptyTiles | FindGoodLocationBooleans.Routable;
				if (!GlobalFunctions.FindGoodLocation(this, fglParams, out pos, out fwd))
				{
					fglParams.BooleanConstraints = FindGoodLocationBooleans.None;
					GlobalFunctions.FindGoodLocation(this, fglParams, out pos, out fwd);
				}
			}
		}
		if (pos != Vector3.Invalid)
		{
			ResetBindPoseWithRotation();
			SetPosition(pos);
			SetForward(fwd);
			RemoveFromWorld();
			AddToWorld();
			SetHiddenFlags(HiddenFlags.Nothing);
			SetOpacity(1f, 0f);
			return true;
		}
		return false;
	}

	public void ClearReferenceList()
	{
		mReferenceList.Clear();
	}

	public sealed override void OnReset()
	{
		DoRootReset(new ResetInformation());
		base.OnReset();
	}

	public void SetObjectToReset()
	{
		SetObjectToReset(new ResetInformation());
	}

	protected virtual void SetObjectToReset(ResetInformation resetInformation)
	{
		DoRootReset(resetInformation);
	}

	private void DoRootReset(ResetInformation resetInformation)
	{
		if (IsSimulating)
		{
			resetInformation.SetObjectAsReset(this);
			DoReset(resetInformation);
		}
		else
		{
			resetInformation.AddObjectToReset(this);
		}
		while (resetInformation.HasPendingObjects)
		{
			GameObject nextPendingObject = resetInformation.NextPendingObject;
			resetInformation.SetObjectAsReset(nextPendingObject);
			nextPendingObject.DoReset(resetInformation);
		}
	}

	protected virtual void DoReset(ResetInformation resetInformation)
	{
		if (mObjComponents != null)
		{
			for (int i = 0; i < mObjComponents.Count; i++)
			{
				mObjComponents[i].OnReset();
			}
		}
		if (mLotCurrent != null)
		{
			mLotCurrent.AlarmManager?.OnReset(this);
		}
		ResetParentingHierarchy(resetInformation, breakConnections: false);
		foreach (Sim item in mActorsUsingMe)
		{
			if (item != null)
			{
				resetInformation.AddObjectToReset(item);
			}
		}
		mActorsUsingMe.Clear();
		List<Sim> list = new List<Sim>(mReferenceList);
		foreach (Sim item2 in list)
		{
			if (item2 != null && !item2.HasBeenDestroyed)
			{
				item2.InteractionQueue.PurgeInteractions(this);
			}
		}
		foreach (Sim mReference in mReferenceList)
		{
			if (mReference != null)
			{
				resetInformation.AddObjectToReset(mReference);
			}
		}
		mReferenceList.Clear();
		if (mRoutingReferenceList != null)
		{
			foreach (Sim mRoutingReference in mRoutingReferenceList)
			{
				if (mRoutingReference != null)
				{
					resetInformation.AddObjectToReset(mRoutingReference);
				}
			}
			mRoutingReferenceList.Clear();
		}
		if (SimLine != null)
		{
			SimLine.DoReset();
		}
		AnimationUtil.StopAllAnimation(this);
		RemoveOneShotFunctionOnReset(base.ObjectId);
		if (Parent is GameObject gameObject)
		{
			gameObject.OnChildReset();
		}
	}

	protected virtual void OnChildReset()
	{
	}

	public void ResetParentingHierarchy(bool breakConnections)
	{
		ResetParentingHierarchy(new ResetInformation(), breakConnections);
	}

	protected void ResetParentingHierarchy(ResetInformation resetInformation, bool breakConnections)
	{
		Inventory inventory = Inventory;
		Slot[] containmentSlots = GetContainmentSlots();
		PlumbBob singleton = PlumbBob.Singleton;
		Slot[] array = containmentSlots;
		foreach (Slot slot in array)
		{
			ObjectGuid[] children = Slots.GetChildren(base.ObjectId, slot);
			foreach (ObjectGuid objectGuid in children)
			{
				if (objectGuid == ObjectGuid.InvalidObjectGuid || (singleton != null && objectGuid == singleton.ObjectId))
				{
					continue;
				}
				GameObject objectPreInit = GetObjectPreInit(objectGuid);
				if (objectPreInit != null)
				{
					if (breakConnections)
					{
						objectPreInit.UnParent();
						bool flag = false;
						ItemComponent itemComp = objectPreInit.ItemComp;
						if (itemComp != null)
						{
							if (itemComp.InventoryParent != null)
							{
								objectPreInit.RemoveFromWorld();
								objectPreInit.SetPosition(Vector3.OutOfWorld);
								itemComp.InventoryParent.SetNotInUse(objectPreInit);
								flag = true;
							}
							else if (inventory != null && itemComp.CanAddToInventory(inventory))
							{
								inventory.TryToAdd(objectPreInit);
								flag = true;
							}
						}
						if (!flag && !objectPreInit.AttemptToPutInSafeLocation(sendHome: false))
						{
							objectPreInit.Destroy();
						}
					}
					resetInformation.AddObjectToReset(objectPreInit);
				}
				else
				{
					Simulator.DestroyObject(objectGuid);
				}
			}
		}
		if (Parent is GameObject obj)
		{
			if (breakConnections)
			{
				UnParent();
			}
			resetInformation.AddObjectToReset(obj);
		}
	}

	public virtual void OnReplace()
	{
	}

	public void SetPosition(float x, float z)
	{
		Sims3.SimIFace.Objects.SetPosition(position: new Vector3(x, World.GetTerrainHeight(x, z), z), id: base.ObjectId);
	}

	public void SetPosition(Vector3 pos)
	{
		Sims3.SimIFace.Objects.SetPosition(base.ObjectId, pos);
	}

	public void SetPosition(IGameObject obj, Slot slotName)
	{
		if (obj != null)
		{
			Vector3 slotPosition = obj.GetSlotPosition(slotName);
			Sims3.SimIFace.Objects.SetPosition(base.ObjectId, slotPosition);
		}
	}

	public void SetRotation(float angle)
	{
		Sims3.SimIFace.Objects.SetRotation(base.ObjectId, angle);
	}

	public void SetForward(Vector3 forward)
	{
		if (!(forward == Vector3.Empty))
		{
			Sims3.SimIFace.Objects.SetForward(base.ObjectId, forward);
		}
	}

	public void DoPreLeavingValidSpatialConfiguration()
	{
		Sims3.SimIFace.Objects.DoPreLeavingValidSpatialConfiguration(base.ObjectId);
	}

	public void DoPostReachingValidSpatialConfiguration()
	{
		Sims3.SimIFace.Objects.DoPostReachingValidSpatialConfiguration(base.ObjectId);
	}

	public float GetDistanceToObject(IGameObject other)
	{
		return (other.Position - Position).Length();
	}

	public float GetDistanceToObjectSquared(IGameObject other)
	{
		return (other.Position - Position).LengthSqr();
	}

	public float GetDotProductToObject(GameObject target)
	{
		Vector3 vector = ForwardVector.Normalize();
		Vector3 vector2 = (target.Position - Position).Normalize();
		return vector * vector2;
	}

	public float GetDistanceToCameraTarget()
	{
		return CameraController.GetDistanceFromTargetToObject(base.ObjectId);
	}

	public virtual bool IsObjectInFrontOfMe(IGameObject gameObject)
	{
		return false;
	}

	public virtual float ObjectFacingMe(IGameObject gameObject)
	{
		return ObjectFacingMeBase(gameObject);
	}

	protected float ObjectFacingMeBase(IGameObject gameObject)
	{
		float num = GetDotProductToObject(gameObject as GameObject);
		if (num < 0f)
		{
			num = 0f;
		}
		return num;
	}

	public static float MutuallyFacing(IGameObject gameObjectA, IGameObject gameObjectB)
	{
		return gameObjectA.ObjectFacingMe(gameObjectB) * gameObjectB.ObjectFacingMe(gameObjectA);
	}

	public bool PointIsInVisionCone(Vector3 target)
	{
		float num = (Position - target).LengthSqr();
		Vector3 vector = (target - Position).Normalize();
		float num2 = (float)(Math.Acos(vector * ForwardVector) * (180.0 / Math.PI));
		float num3 = Sim.VisionCone + 160f / num;
		if (num2 > num3 / 2f)
		{
			return false;
		}
		return true;
	}

	public HiddenFlags GetHiddenFlags()
	{
		return (HiddenFlags)World.ObjectGetHiddenFlags(base.ObjectId);
	}

	public void SetHiddenFlags(HiddenFlags hiddenFlags)
	{
		if (HasFlags(FlagField.InWorld))
		{
			World.ObjectSetHiddenFlags(base.Proxy.ObjectId, (uint)hiddenFlags);
		}
		SetFlags(FlagField.HiddenFlagsFootprint, (hiddenFlags & HiddenFlags.Footprint) != 0);
		SetFlags(FlagField.HiddenFlagsModel, (hiddenFlags & HiddenFlags.Model) != 0);
		SetFlags(FlagField.HiddenFlagsDarkLot, (hiddenFlags & HiddenFlags.Darklot) != 0);
	}

	public void ResetParentVisibilityFlags()
	{
		World.ObjectResetParentVisibilityFlags(base.ObjectId);
	}

	public virtual bool PreTransition(InteractionInstance instance)
	{
		return true;
	}

	public virtual void RemoveFromWorld()
	{
		if (LotCurrent != null && CanBeLookedAt)
		{
			LotCurrent.RemoveRoomLookAt(this, RoomId);
		}
		Slot[] containmentSlotNames = Slots.GetContainmentSlotNames(base.ObjectId);
		GameObject gameObject = null;
		Slot[] array = containmentSlotNames;
		foreach (Slot slotName in array)
		{
			if (GetContainedObject(slotName) is GameObject gameObject2)
			{
				gameObject2.RemoveFromWorld();
			}
		}
		if (HasFlags(FlagField.InWorld))
		{
			RemoveFlags(FlagField.InWorld);
			SetCommodityInteractionMap(null);
			World.ObjectSetHiddenFlags(base.Proxy.ObjectId, uint.MaxValue);
			ObjectStateChanged();
		}
	}

	public virtual void AddToWorld()
	{
		bool flag = false;
		if (LotCurrent != null)
		{
			if (CanBeLookedAt)
			{
				LotCurrent.AddRoomLookAt(this, RoomId);
			}
			if (LotCurrent.IsWorldLot && this is IHasFootprintOnWorldLot)
			{
				flag = true;
			}
		}
		if (!HasFlags(FlagField.InWorld))
		{
			AddFlags(FlagField.InWorld);
			HiddenFlags hiddenFlags = HiddenFlags.Nothing;
			if (HasFlags(FlagField.HiddenFlagsFootprint))
			{
				hiddenFlags |= HiddenFlags.Footprint;
			}
			if (HasFlags(FlagField.HiddenFlagsModel))
			{
				hiddenFlags |= HiddenFlags.Model;
			}
			if (HasFlags(FlagField.HiddenFlagsDarkLot) && LotCurrent != null && World.IsDarkLotRenderingEnabled(LotCurrent.LotId))
			{
				hiddenFlags |= HiddenFlags.Darklot;
			}
			if (flag)
			{
				World.ObjectSetHiddenFlagsWithWorldFootprint(base.Proxy.ObjectId, (uint)hiddenFlags);
			}
			else
			{
				World.ObjectSetHiddenFlags(base.Proxy.ObjectId, (uint)hiddenFlags);
			}
			UpdateCommodityInteractionMap();
		}
		Slot[] containmentSlotNames = Slots.GetContainmentSlotNames(base.ObjectId);
		GameObject gameObject = null;
		Slot[] array = containmentSlotNames;
		foreach (Slot slotName in array)
		{
			if (GetContainedObject(slotName) is GameObject gameObject2)
			{
				gameObject2.AddToWorld();
			}
		}
	}

	public bool CanBeSoldBase()
	{
		return CanBeSold();
	}

	public virtual bool CanBeSold()
	{
		return true;
	}

	public virtual void SoldFor(int value)
	{
		if (SculptureComponent != null && SculptureComponent.Artist != null && SculptureComponent.Artist.SkillManager.GetElement(SkillNames.Sculpting) is SculptingSkill sculptingSkill)
		{
			sculptingSkill.SculptureSold(value, this);
			sculptingSkill.UpdateXpForEarningMoney(value);
		}
	}

	public override void Destroy()
	{
		if (InInventory)
		{
			if (ItemComp == null)
			{
				if (mOwnerLot != null && mOwnerLot.Household != null && mOwnerLot.Household.SharedFamilyInventory != null && mOwnerLot.Household.SharedFamilyInventory.Inventory != null)
				{
					mOwnerLot.Household.SharedFamilyInventory.Inventory.RemoveByForce(this, bFromDispose: true);
				}
			}
			else
			{
				ItemComp.InventoryParent?.RemoveByForce(this, bFromDispose: true);
			}
		}
		Slot[] containmentSlotNames = Slots.GetContainmentSlotNames(base.ObjectId);
		GameObject gameObject = null;
		UnParent();
		Slot[] array = containmentSlotNames;
		foreach (Slot slotName in array)
		{
			if (GetContainedObject(slotName) is GameObject gameObject2)
			{
				gameObject2.Destroy();
			}
		}
		base.Destroy();
	}

	public virtual bool PackForMovingOverride()
	{
		return false;
	}

	public virtual IGameObject Clone()
	{
		IGameObject gameObject = Copy();
		if (!(gameObject is FailureObject))
		{
			SortedList<string, bool> enabledStencils = new SortedList<string, bool>();
			SortedList<string, Complate> patterns = Complate.ExtractPatterns(base.ObjectId, enabledStencils);
			Complate.SetupDesignSwap(gameObject.ObjectId, patterns, bUndoable: false, enabledStencils)?.ApplyToObject();
			if (CloneScriptData(gameObject))
			{
				return gameObject;
			}
			gameObject.Destroy();
		}
		return gameObject;
	}

	public virtual ResourceKey GetResourceKeyForClone(bool movingOut)
	{
		return GetResourceKey();
	}

	public IGameObject Copy()
	{
		return Copy(movingOut: false);
	}

	public virtual IGameObject Copy(bool movingOut)
	{
		if (this is IDoNotDuplicateOnClone)
		{
			return this;
		}
		return GlobalFunctions.CreateObject(GetResourceKeyForClone(movingOut), Vector3.OutOfWorld, 0, Vector3.UnitZ);
	}

	public static List<IGameObject> CloneObjects(List<IGameObject> objList, Dictionary<ObjectGuid, ObjectGuid> originalsToClones)
	{
		List<IGameObject> list = new List<IGameObject>();
		List<IGameObject> list2 = new List<IGameObject>();
		foreach (IGameObject obj in objList)
		{
			IGameObject gameObject = obj.Copy(movingOut: true);
			if (!gameObject.InUse)
			{
				if (!(gameObject is FailureObject))
				{
					originalsToClones?.Add(obj.ObjectId, gameObject.ObjectId);
					SortedList<string, bool> enabledStencils = new SortedList<string, bool>();
					SortedList<string, Complate> patterns = Complate.ExtractPatterns(obj.ObjectId, enabledStencils);
					Complate.SetupDesignSwap(gameObject.ObjectId, patterns, bUndoable: false, enabledStencils)?.ApplyToObject();
					list2.Add(obj);
					list.Add(gameObject);
				}
				else
				{
					gameObject.Destroy();
				}
			}
		}
		List<IGameObject> list3 = new List<IGameObject>();
		List<IGameObject> list4 = new List<IGameObject>();
		if (CloneScriptDataList(list2, list, list3, list4))
		{
			foreach (IGameObject item in list4)
			{
				item.Destroy();
			}
			return list3;
		}
		foreach (IGameObject item2 in list)
		{
			item2.Destroy();
		}
		return null;
	}

	private bool CloneScriptData(IGameObject clone)
	{
		ResKeyTable resKeyTable = new ResKeyTable();
		ObjectIdTable objectIdTable = new ObjectIdTable();
		MemoryStream output = new MemoryStream();
		PropertyStreamWriter propertyStreamWriter = new PropertyStreamWriter();
		PropertyStreamReader propertyStreamReader = new PropertyStreamReader();
		bool flag = false;
		try
		{
			_ = InventoryComp;
			BinaryWriter binaryWriter = new BinaryWriter(output);
			propertyStreamWriter.Open(binaryWriter);
			flag = this is IDoNotDuplicateOnClone || ExportContent(resKeyTable, objectIdTable, propertyStreamWriter);
			propertyStreamWriter.Close();
			if (!objectIdTable.RemapId(base.ObjectId, clone.ObjectId))
			{
				objectIdTable.InvalidateId(base.ObjectId);
			}
			BinaryReader binaryReader = new BinaryReader(binaryWriter.BaseStream);
			binaryReader.BaseStream.Position = 0L;
			propertyStreamReader.Open(binaryReader);
			flag &= clone is IDoNotDuplicateOnClone || clone.ImportContent(resKeyTable, objectIdTable, propertyStreamReader);
			objectIdTable.InvokePostImportCallbacks();
		}
		catch
		{
			flag = false;
		}
		finally
		{
			propertyStreamWriter.Close();
			propertyStreamReader.Close();
		}
		return flag;
	}

	private static bool CloneScriptDataList(List<IGameObject> originals, List<IGameObject> clones, List<IGameObject> successfulClones, List<IGameObject> unsuccessfulClones)
	{
		if (originals.Count != clones.Count)
		{
			return false;
		}
		ResKeyTable resKeyTable = new ResKeyTable();
		ObjectIdTable objectIdTable = new ObjectIdTable();
		MemoryStream output = new MemoryStream();
		PropertyStreamWriter propertyStreamWriter = new PropertyStreamWriter();
		PropertyStreamReader propertyStreamReader = new PropertyStreamReader();
		bool result = true;
		foreach (IGameObject original in originals)
		{
			objectIdTable.AddId(original.ObjectId);
		}
		try
		{
			BinaryWriter binaryWriter = new BinaryWriter(output);
			propertyStreamWriter.Open(binaryWriter);
			for (int i = 0; i < originals.Count; i++)
			{
				IGameObject gameObject = originals[i];
				IPropertyStreamWriter propertyStreamWriter2 = propertyStreamWriter.CreateChild((uint)i);
				bool flag = false;
				try
				{
					flag = gameObject is IDoNotDuplicateOnClone || gameObject.ExportContent(resKeyTable, objectIdTable, propertyStreamWriter2);
				}
				catch
				{
					flag = false;
				}
				if (flag)
				{
					if (propertyStreamWriter2.Count > 0)
					{
						propertyStreamWriter.CommitChild();
					}
					else
					{
						propertyStreamWriter.CancelChild((uint)i);
					}
				}
				else
				{
					propertyStreamWriter.CancelChild((uint)i);
					objectIdTable.InvalidateId(gameObject.ObjectId);
				}
			}
			propertyStreamWriter.Close();
			List<ObjectGuid> list = new List<ObjectGuid>(objectIdTable.IdList);
			for (int j = 0; j < originals.Count; j++)
			{
				if (objectIdTable.RemapId(originals[j].ObjectId, clones[j].ObjectId))
				{
					list.Remove(originals[j].ObjectId);
				}
			}
			foreach (ObjectGuid item in list)
			{
				objectIdTable.InvalidateId(item);
			}
			BinaryReader binaryReader = new BinaryReader(binaryWriter.BaseStream);
			binaryReader.BaseStream.Position = 0L;
			propertyStreamReader.Open(binaryReader);
			for (int k = 0; k < originals.Count; k++)
			{
				IPropertyStreamReader child = propertyStreamReader.GetChild((uint)k);
				bool flag2 = false;
				try
				{
					flag2 = clones[k] is IDoNotDuplicateOnClone || (child != null && clones[k].ImportContent(resKeyTable, objectIdTable, child));
				}
				catch
				{
					flag2 = false;
				}
				if (flag2)
				{
					successfulClones.Add(clones[k]);
				}
				else
				{
					unsuccessfulClones.Add(clones[k]);
				}
			}
			objectIdTable.InvokePostImportCallbacks();
		}
		catch
		{
			result = false;
		}
		finally
		{
			propertyStreamWriter.Close();
			propertyStreamReader.Close();
		}
		return result;
	}

	protected void AddInteractionsForObject(IActor s, IGameObject obj, ref List<InteractionObjectPair> outInteractions)
	{
		if (obj != null)
		{
			List<InteractionObjectPair> allInteractionsForActor = obj.GetAllInteractionsForActor(s);
			outInteractions.AddRange(allInteractionsForActor);
		}
	}

	protected void AddDebugInteractionsForObject(IActor s, IGameObject obj, ref List<InteractionObjectPair> outInteractions)
	{
		if (obj != null)
		{
			List<InteractionObjectPair> allDebugInteractionsForActor = obj.GetAllDebugInteractionsForActor(s);
			outInteractions.AddRange(allDebugInteractionsForActor);
		}
	}

	protected void AddInteractionsForContainedObject(IActor s, Slot containmentSlot, ref List<InteractionObjectPair> parentInteractions)
	{
		GameObject obj = GetContainedObject(containmentSlot) as GameObject;
		AddInteractionsForObject(s, obj, ref parentInteractions);
	}

	protected void AddDebugInteractionsForContainedObject(IActor s, Slot containmentSlot, ref List<InteractionObjectPair> parentInteractions)
	{
		GameObject obj = GetContainedObject(containmentSlot) as GameObject;
		AddDebugInteractionsForObject(s, obj, ref parentInteractions);
	}

	public virtual List<InteractionObjectPair> GetAllInteractionsForActor(IActor s)
	{
		List<InteractionObjectPair> list;
		if (mInteractions == null)
		{
			list = new List<InteractionObjectPair>();
			if (s != null)
			{
				s.AddSelfObjectInteractions(this, list);
				(s as Sim).OpportunityManager?.GetAllInteractionsForTargetAndActor(s as Sim, this, list);
			}
			return list;
		}
		list = BuildInteractions(s, mInteractions);
		if (s != null)
		{
			s.AddSelfObjectInteractions(this, list);
			(s as Sim).OpportunityManager?.GetAllInteractionsForTargetAndActor(s as Sim, this, list);
		}
		return list;
	}

	private List<InteractionObjectPair> BuildInteractions(IActor s, List<InteractionObjectPair> interactions)
	{
		List<InteractionObjectPair> list = new List<InteractionObjectPair>();
		foreach (InteractionObjectPair interaction in interactions)
		{
			if (s != null || interaction.InteractionDefinition is IActorlessDefinition)
			{
				interaction.AddInteractions(s, list);
			}
		}
		return list;
	}

	protected List<InteractionObjectPair> BuildInteractions(IActor s, List<InteractionObjectPair> interactions, params InteractionDefinition[] definitions)
	{
		foreach (InteractionDefinition interactionDefinition in definitions)
		{
			if (s != null || interactionDefinition is IActorlessDefinition)
			{
				interactionDefinition.AddInteractions(new InteractionObjectPair(interactionDefinition, this), s, interactions);
			}
		}
		return interactions;
	}

	public virtual bool HasAnyInteraction(IActor actor, ref InteractionInstanceParameters parameters)
	{
		if (Charred)
		{
			if (actor is Sim { IsPet: not false } sim)
			{
				if (PetSurfaceComponent != null)
				{
					return PetSurfaceComponent.CanUsePetSurface(sim);
				}
				return false;
			}
			return true;
		}
		OpportunityManager opportunityManager = (actor as Sim).OpportunityManager;
		if (opportunityManager != null && opportunityManager.GetAllInteractionsForTargetAndActor(actor as Sim, this, new List<InteractionObjectPair>()).Count != 0)
		{
			return true;
		}
		if (mInteractions == null)
		{
			return false;
		}
		if (TestInteractions(actor, mInteractions, ref parameters))
		{
			return true;
		}
		List<InteractionObjectPair> list = new List<InteractionObjectPair>();
		actor.AddSelfObjectInteractions(this, list);
		return TestInteractions(actor, list, ref parameters);
	}

	public virtual bool HasAnyInventoryInteraction(IActor actor, ref InteractionInstanceParameters parameters)
	{
		List<InteractionObjectPair> allInventoryInteractionsForActor = GetAllInventoryInteractionsForActor(actor);
		if (allInventoryInteractionsForActor == null)
		{
			return false;
		}
		return TestInteractions(actor, allInventoryInteractionsForActor, ref parameters);
	}

	public virtual void DisableInteractions(InteractionsDisabledType type)
	{
		InteractionsDisabledComponent component = GetComponent<InteractionsDisabledComponent>();
		if (component == null && AddComponent<InteractionsDisabledComponent>(new object[0]))
		{
			component = GetComponent<InteractionsDisabledComponent>();
		}
		component.DisableInteractions(type);
	}

	public virtual void EnableInteractions(InteractionsDisabledType type)
	{
		InteractionsDisabledComponent component = GetComponent<InteractionsDisabledComponent>();
		if (component != null)
		{
			component.EnableInteractions(type);
			if (component.CanBeRemoved)
			{
				RemoveComponent<InteractionsDisabledComponent>();
			}
		}
	}

	public void AddAccessControlRecord(AccessControlRecord acr)
	{
		InteractionsDisabledComponent component = GetComponent<InteractionsDisabledComponent>();
		if (component == null && AddComponent<InteractionsDisabledComponent>(new object[0]))
		{
			component = GetComponent<InteractionsDisabledComponent>();
		}
		component.AddAccessControlRecord(acr);
	}

	public void RemoveAccessControlRecord(AccessControlRecord acr)
	{
		InteractionsDisabledComponent component = GetComponent<InteractionsDisabledComponent>();
		if (component != null)
		{
			component.RemoveAccessControlRecord(acr);
			if (component.CanBeRemoved)
			{
				RemoveComponent<InteractionsDisabledComponent>();
			}
		}
	}

	public void DisableInteractions()
	{
		DisableInteractions(InteractionsDisabledType.All);
	}

	public void EnableInteractions()
	{
		EnableInteractions(InteractionsDisabledType.All);
	}

	public void DisableAutonomousInteractions()
	{
		DisableInteractions(InteractionsDisabledType.Autonomous);
	}

	public void EnableAutonomousInteractions()
	{
		EnableInteractions(InteractionsDisabledType.Autonomous);
	}

	protected bool TestInteractions(IActor actor, ref InteractionInstanceParameters parameters, params InteractionDefinition[] definitions)
	{
		List<InteractionObjectPair> list = new List<InteractionObjectPair>();
		BuildInteractions(actor, list, definitions);
		return TestInteractions(actor, list, ref parameters);
	}

	private bool TestInteractions(IActor actor, List<InteractionObjectPair> iops, ref InteractionInstanceParameters parameters)
	{
		List<InteractionObjectPair> list = new List<InteractionObjectPair>();
		foreach (InteractionObjectPair iop in iops)
		{
			if (actor == null && !(iop.InteractionDefinition is IActorlessDefinition))
			{
				continue;
			}
			iop.AddInteractions(actor, list);
			foreach (InteractionObjectPair item in list)
			{
				parameters.SetInteractionObjectPair(item);
				GreyedOutTooltipCallback greyedOutTooltipCallback = null;
				if (item.InteractionDefinition.Test(ref parameters, ref greyedOutTooltipCallback) == InteractionTestResult.Pass)
				{
					return true;
				}
				if (greyedOutTooltipCallback != null)
				{
					return true;
				}
			}
			list.Clear();
		}
		return false;
	}

	public virtual List<InteractionObjectPair> GetAllDebugInteractionsForActor(IActor s)
	{
		List<InteractionDefinition> list = new List<InteractionDefinition>();
		AddDebugInteractions(list);
		if (list.Count > 0)
		{
			List<InteractionObjectPair> list2 = new List<InteractionObjectPair>();
			foreach (InteractionDefinition item in list)
			{
				list2.Add(new InteractionObjectPair(item, this));
			}
			return BuildInteractions(s, list2);
		}
		return new List<InteractionObjectPair>();
	}

	public virtual List<InteractionObjectPair> GetAllCheatInteractionsForActor(Sim s)
	{
		List<InteractionDefinition> list = new List<InteractionDefinition>();
		AddCheatInteractions(list);
		if (list.Count > 0)
		{
			List<InteractionObjectPair> list2 = new List<InteractionObjectPair>();
			foreach (InteractionDefinition item in list)
			{
				list2.Add(new InteractionObjectPair(item, this));
			}
			return BuildInteractions(s, list2);
		}
		return new List<InteractionObjectPair>();
	}

	public virtual List<InteractionObjectPair> GetAllInventoryInteractionsForActor(IActor s)
	{
		List<InteractionObjectPair> list = new List<InteractionObjectPair>();
		ItemComponent itemComp = ItemComp;
		if (itemComp != null)
		{
			Sim sim = s as Sim;
			Inventory inventoryParent = itemComp.InventoryParent;
			if (inventoryParent != null)
			{
				bool flag = inventoryParent.Owner is IHasObjectInventoryInteractions;
				if (flag || inventoryParent.Owner == s)
				{
					foreach (InteractionObjectPair item in itemComp.InteractionsInventory)
					{
						if (!flag || item.InteractionDefinition is IObjectInventoryInteraction)
						{
							item.AddInteractions(s, list);
						}
					}
					sim.OpportunityManager?.GetAllInteractionsForTargetAndActor(sim, this, list);
				}
			}
			if (GameUtils.IsInstalled(ProductVersion.EP4) && Sim.GiveGift.CanObjectBeGivenAsGift(sim, null, this, fromSimsInventory: true))
			{
				list.Add(new InteractionObjectPair(Sim.GiveGiftObjectVersion.Singleton, this));
			}
		}
		return list;
	}

	public virtual List<InteractionObjectPair> GetAllBuildBuyInteractionsForActor(IActor s)
	{
		List<InteractionDefinition> list = new List<InteractionDefinition>();
		AddBuildBuyInteractions(list);
		if (list.Count > 0)
		{
			List<InteractionObjectPair> list2 = new List<InteractionObjectPair>();
			foreach (InteractionDefinition item in list)
			{
				list2.Add(new InteractionObjectPair(item, this));
			}
			return BuildInteractions(s, list2);
		}
		return new List<InteractionObjectPair>();
	}

	public virtual bool HasAnyBuildBuyInteractions()
	{
		List<InteractionDefinition> list = new List<InteractionDefinition>();
		AddBuildBuyInteractions(list);
		foreach (InteractionDefinition item in list)
		{
			InteractionInstanceParameters parameters = new InteractionInstanceParameters(new InteractionObjectPair(item, this), null, default(InteractionPriority), autonomous: false, cancellableByPlayer: true);
			GreyedOutTooltipCallback greyedOutTooltipCallback = null;
			if (IUtil.IsPass(item.Test(ref parameters, ref greyedOutTooltipCallback)) || greyedOutTooltipCallback != null)
			{
				return true;
			}
		}
		return false;
	}

	public void AddInteraction(InteractionDefinition interactionDefinition)
	{
		InteractionObjectPair iop = new InteractionObjectPair(interactionDefinition, this);
		AddInteraction(iop);
	}

	public void AddInteractionToFront(InteractionDefinition interactionDefinition)
	{
		InteractionObjectPair iop = new InteractionObjectPair(interactionDefinition, this);
		AddInteractionToFront(iop);
	}

	public void AddInteraction(InteractionDefinition interactionDefinition, bool checkForDuplicate)
	{
		InteractionObjectPair interactionObjectPair = new InteractionObjectPair(interactionDefinition, this);
		if (checkForDuplicate)
		{
			foreach (InteractionObjectPair interaction in Interactions)
			{
				if (interaction.Equals(interactionObjectPair))
				{
					return;
				}
			}
		}
		AddInteraction(interactionObjectPair);
	}

	protected virtual void AddCheatInteractions(List<InteractionDefinition> cheatInteractions)
	{
		Cheats.AddGameObjectCheatInteractions(cheatInteractions);
	}

	protected virtual void AddBuildBuyInteractions(List<InteractionDefinition> buildBuyInteractions)
	{
		buildBuyInteractions.Add(DEBUG_ThumbnailCameraGenerateView.Singleton);
		buildBuyInteractions.Add(DEBUG_ThumbnailCameraCenterView.Singleton);
		buildBuyInteractions.Add(TombObjectData.AddTombObjectComponent.Singleton);
		buildBuyInteractions.Add(DEBUG_Clone.Singleton);
		if (Cheats.sTestingCheatsEnabled)
		{
			buildBuyInteractions.Add(DEBUG_Reset.Singleton);
			buildBuyInteractions.Add(Cheats.DeleteIt.Singleton);
		}
		if (Sims3.SimIFace.Environment.HasEditInGameModeSwitch)
		{
			buildBuyInteractions.Add(DEBUG_ToggleCharredState.Singleton);
		}
		if (this is IGivesTombObjectStatus)
		{
			buildBuyInteractions.Add(ShowTombObjectStatus.Singleton);
		}
		if (mObjComponents != null)
		{
			for (int i = 0; i < mObjComponents.Count; i++)
			{
				mObjComponents[i].AddBuildBuyInteractions(buildBuyInteractions);
			}
		}
	}

	public void AddInventoryInteraction(InteractionDefinition def)
	{
		ItemComp?.InteractionsInventory.Add(new InteractionObjectPair(def, this));
	}

	public void RemoveAllInventoryInteractions()
	{
		ItemComponent itemComp = ItemComp;
		if (itemComp == null)
		{
			return;
		}
		List<InteractionObjectPair> interactionsInventory = itemComp.InteractionsInventory;
		if (interactionsInventory == null)
		{
			return;
		}
		List<InteractionObjectPair> list = new List<InteractionObjectPair>(interactionsInventory);
		foreach (InteractionObjectPair item in list)
		{
			interactionsInventory.Remove(item);
		}
	}

	public void RemoveInteractionByType(InteractionDefinition interactionDefinition)
	{
		if (interactionDefinition != null)
		{
			RemoveInteractionByType(interactionDefinition.GetType());
		}
	}

	public void RemoveInteractionByType(Type interactionDefinitionType)
	{
		if (mInteractions == null)
		{
			return;
		}
		InteractionObjectPair interactionObjectPair = null;
		foreach (InteractionObjectPair mInteraction in mInteractions)
		{
			if (mInteraction.InteractionDefinition.GetType() == interactionDefinitionType)
			{
				interactionObjectPair = mInteraction;
				break;
			}
		}
		if (interactionObjectPair != null)
		{
			RemoveInteraction(interactionObjectPair);
		}
	}

	private static void ValidateInteractionList(Sim s, List<InteractionObjectPair> interactions)
	{
		if (interactions == null)
		{
			return;
		}
		for (int num = interactions.Count - 1; num >= 0; num--)
		{
			InteractionObjectPair interactionObjectPair = interactions[num];
			if (!interactionObjectPair.CheckIfInteractionValid())
			{
				interactions.RemoveAt(num);
			}
		}
	}

	protected virtual void AddInteraction(InteractionObjectPair iop)
	{
		if (iop.CheckIfInteractionValid())
		{
			Interactions.Add(iop);
			if (mCurrentCommodityInteractionMap != null)
			{
				mCurrentCommodityInteractionMap.AddInteractionsForObject(iop);
			}
		}
	}

	public void AddInteractionList(List<InteractionObjectPair> iopList)
	{
		foreach (InteractionObjectPair iop in iopList)
		{
			AddInteraction(iop);
		}
	}

	private void AddInteractionToFront(InteractionObjectPair iop)
	{
		Interactions.Insert(0, iop);
		if (mCurrentCommodityInteractionMap != null)
		{
			mCurrentCommodityInteractionMap.AddInteractionsForObject(iop);
		}
	}

	protected virtual void RemoveInteraction(InteractionObjectPair iop)
	{
		if (mInteractions != null)
		{
			mInteractions.Remove(iop);
			if (mCurrentCommodityInteractionMap != null)
			{
				mCurrentCommodityInteractionMap.RemoveInteractionForObject(iop);
			}
		}
	}

	public void RemoveAllInteractions()
	{
		if (mInteractions == null)
		{
			return;
		}
		List<InteractionObjectPair> list = new List<InteractionObjectPair>(mInteractions);
		foreach (InteractionObjectPair item in list)
		{
			RemoveInteraction(item);
		}
		list.Clear();
		list = null;
	}

	public virtual ThumbnailKey GetThoughtBalloonThumbnailKey()
	{
		ThumbnailKey thumbnailKey = GetThumbnailKey();
		thumbnailKey.mSize = ThumbnailSize.Large;
		return thumbnailKey;
	}

	public virtual ThumbnailKey GetThumbnailKey()
	{
		return BaseGetThumbnailKey();
	}

	protected ThumbnailKey BaseGetThumbnailKey()
	{
		ResourceKey resourceKey = GetResourceKey();
		if (resourceKey == ResourceKey.kInvalidResourceKey)
		{
			return ThumbnailKey.kInvalidThumbnailKey;
		}
		return new ThumbnailKey(resourceKey, ThumbnailSize.Medium);
	}

	public bool SimIsInOwnerHousehold(Sim sim)
	{
		Lot ownerLot = GetOwnerLot();
		if (ownerLot != null && ownerLot.Household != null)
		{
			return ownerLot.Household.Contains(sim.SimDescription);
		}
		if (sim.IsSelectable && LotCurrent.IsCommunityLot)
		{
			return ownerLot != LotCurrent;
		}
		if (LotCurrent.Household != null)
		{
			return LotCurrent.Household.Contains(sim.SimDescription);
		}
		return false;
	}

	public IGameObject FindSlotted(Type type)
	{
		Slot[] containmentSlotNames = Slots.GetContainmentSlotNames(base.ObjectId);
		IGameObject result = null;
		Slot[] array = containmentSlotNames;
		foreach (Slot slotNameHash in array)
		{
			ObjectGuid containedObject = Slots.GetContainedObject(base.ObjectId, (uint)slotNameHash);
			if (containedObject != ObjectGuid.InvalidObjectGuid)
			{
				IScriptProxy proxy = Simulator.GetProxy(containedObject);
				if (proxy != null && Reflection.IsTypeAssignableFrom(type, proxy.Target.GetType()))
				{
					result = proxy.Target as IGameObject;
					break;
				}
			}
		}
		return result;
	}

	public bool IsSlotted(Type type)
	{
		return FindSlotted(type) != null;
	}

	private void EnsureConsistencyWithParent(IGameObject objectWithSlot)
	{
		if (objectWithSlot.InWorld)
		{
			if (!InWorld)
			{
				AddToWorld();
			}
		}
		else
		{
			_ = InWorld;
		}
	}

	public bool ParentToSlot(IGameObject objectWithSlot, string slotName)
	{
		return ParentToSlot(objectWithSlot, Slots.Hash(slotName));
	}

	public bool ParentToSlot(IGameObject objectWithSlot, string slotName, ref TransformParentingReturnCode parentReturnCode)
	{
		return ParentToSlot(objectWithSlot, Slots.Hash(slotName), ref parentReturnCode);
	}

	public bool ParentToSlot(IGameObject objectWithSlot, Slot slotName)
	{
		return ParentToSlot(objectWithSlot, (uint)slotName);
	}

	public bool ParentToSlot(IGameObject objectWithSlot, Slot slotName, ref TransformParentingReturnCode parentReturnCode)
	{
		return ParentToSlot(objectWithSlot, (uint)slotName, ref parentReturnCode);
	}

	public bool ParentToSlot(IGameObject objectWithSlot, uint slotName)
	{
		TransformParentingReturnCode returnCode = TransformParentingReturnCode.Unknown;
		return ParentToSlot(objectWithSlot, slotName, ref returnCode);
	}

	public bool ParentToSlot(IGameObject objectWithSlot, uint slotName, ref TransformParentingReturnCode returnCode)
	{
		returnCode = Slots.AttachToSlot(base.ObjectId, objectWithSlot.ObjectId, slotName, occupySlot: true);
		if (returnCode == TransformParentingReturnCode.Success)
		{
			EnsureConsistencyWithParent(objectWithSlot);
			if (this is IParentedToObjectListener parentedToObjectListener)
			{
				parentedToObjectListener.OnParentedToGameObject(objectWithSlot);
			}
			return true;
		}
		return false;
	}

	public bool ParentToSlot(IGameObject objectWithSlot, string slotName, float angleInRadians)
	{
		return ParentToSlot(objectWithSlot, Slots.Hash(slotName), angleInRadians);
	}

	public bool ParentToSlot(IGameObject objectWithSlot, Slot slotName, float angleInRadians)
	{
		return ParentToSlot(objectWithSlot, (uint)slotName, angleInRadians);
	}

	public bool ParentToSlot(IGameObject objectWithSlot, Slot slotName, float angleInRadians, bool bForceBindPose)
	{
		return ParentToSlot(objectWithSlot, (uint)slotName, angleInRadians, bForceBindPose);
	}

	public bool ParentToSlot(IGameObject objectWithSlot, uint slotName, float angleInRadians)
	{
		return ParentToSlot(objectWithSlot, slotName, angleInRadians, bForceBindPose: true);
	}

	public bool ParentToSlot(IGameObject objectWithSlot, uint slotName, float angleInRadians, bool bForceBindPose)
	{
		Vector3 trans = Vector3.Zero;
		Vector3 axis = Vector3.UnitY;
		if (Slots.IsSuccess(Slots.AttachToSlot(base.ObjectId, objectWithSlot.ObjectId, slotName, occupySlot: true, bForceBindPose, ref trans, ref axis, angleInRadians)))
		{
			EnsureConsistencyWithParent(objectWithSlot);
			if (this is IParentedToObjectListener parentedToObjectListener)
			{
				parentedToObjectListener.OnParentedToGameObject(objectWithSlot);
			}
			return true;
		}
		return false;
	}

	public Vector3 GetPositionOfSlot(Slot slotName)
	{
		return Slots.GetPositionOfSlot(base.ObjectId, (uint)slotName);
	}

	public Vector3 GetPositionOfSlot(Slot slotName, CASAgeGenderFlags ageGenderSpecies, bool isExitSlot)
	{
		return Slots.GetPositionOfSlot(base.ObjectId, (uint)slotName, (uint)ageGenderSpecies, isExitSlot);
	}

	public Matrix44 GetMatrixOfSlot(Slot slotName)
	{
		return Slots.GetMatrixOfSlot(base.ObjectId, slotName);
	}

	public Vector3 GetSideOfSlot(Slot slotName)
	{
		return Slots.GetSideOfSlot(base.ObjectId, slotName);
	}

	public Vector3 GetUpOfSlot(Slot slotName)
	{
		return Slots.GetUpOfSlot(base.ObjectId, slotName);
	}

	public Vector3 GetForwardOfSlot(Slot slotName)
	{
		return Slots.GetForwardOfSlot(base.ObjectId, slotName);
	}

	public bool IsRoutingSlotObstructed(Sim s, Slot slotName)
	{
		BlockedStatus blockedStatus;
		return IsRoutingSlotObstructed(s, slotName, null, checkForSims: true, Route.RouteOption.None, CASAgeGenderFlags.None, isExitSlot: false, out blockedStatus);
	}

	public bool IsRoutingSlotObstructed(Sim s, Slot slotName, GameObject objectToIgnore, bool checkForSims, Route.RouteOption routeOptions)
	{
		BlockedStatus blockedStatus;
		return IsRoutingSlotObstructed(s, slotName, objectToIgnore, checkForSims, routeOptions, CASAgeGenderFlags.None, isExitSlot: false, out blockedStatus);
	}

	public bool IsRoutingSlotObstructed(Sim s, Slot slotName, GameObject objectToIgnore, bool checkForSims, Route.RouteOption routeOptions, CASAgeGenderFlags agsFlags, bool isExitSlot)
	{
		BlockedStatus blockedStatus;
		return IsRoutingSlotObstructed(s, slotName, objectToIgnore, checkForSims, routeOptions, agsFlags, isExitSlot, out blockedStatus);
	}

	public bool IsRoutingSlotObstructed(Sim s, Slot slotName, GameObject objectToIgnore, bool checkForSims, Route.RouteOption routeOptions, CASAgeGenderFlags agsFlags, bool isExitSlot, out BlockedStatus blockedStatus)
	{
		ObjectGuid objectGuid = ObjectGuid.InvalidObjectGuid;
		if (s != null)
		{
			objectGuid = s.ObjectId;
		}
		ObjectGuid objectIdToIgnore = objectGuid;
		if (objectToIgnore != null)
		{
			objectIdToIgnore = objectToIgnore.ObjectId;
		}
		Fire[] array = null;
		if (s != null && FirefighterSituation.IsSimOnFire(s))
		{
			array = Queries.GetObjects<Fire>(GetSlotPosition(slotName), 1f);
			for (int i = 0; i < array.Length; i++)
			{
				array[i].SetHiddenFlags(HiddenFlags.Footprint);
			}
		}
		blockedStatus = Route.IsSlotUnobstructed(objectGuid, base.ObjectId, slotName, checkForSims, routeOptions, objectIdToIgnore, agsFlags, isExitSlot);
		if (array != null)
		{
			for (int j = 0; j < array.Length; j++)
			{
				array[j].SetHiddenFlags(HiddenFlags.Nothing);
			}
		}
		return blockedStatus != BlockedStatus.Unobstructed;
	}

	[Conditional("EA_LOG_ENABLED")]
	private void LogUnParentingEvent()
	{
		_ = Parent;
	}

	[Conditional("EA_LOG_ENABLED")]
	private void LogParentingEvents(IGameObject objectWithSlot, uint slotName, string eventText, TransformParentingReturnCode parentingReturnCodeValue)
	{
		bool flag = false;
		bool flag2 = false;
		if (this is ISacsAware sacsAware && objectWithSlot is GameObject && (objectWithSlot as GameObject).mActorsUsingMe.Contains(this as Sim))
		{
			sacsAware.LogDebugOutput(ToString(), objectWithSlot.ToString(), eventText + " : " + parentingReturnCodeValue, ResourceUtils.UnHash(slotName), "--Parenting Event--");
			flag = true;
		}
		if (objectWithSlot is ISacsAware sacsAware2 && mActorsUsingMe.Contains(objectWithSlot as Sim))
		{
			sacsAware2.LogDebugOutput(ToString(), objectWithSlot.ToString(), eventText + " : " + parentingReturnCodeValue, ResourceUtils.UnHash(slotName), "--Parenting Event--");
			flag2 = true;
		}
		if (!flag && !flag2 && Sim.ActiveActor != null)
		{
			((ISacsAware)Sim.ActiveActor).LogDebugOutput(ToString(), objectWithSlot.ToString(), eventText + " : " + parentingReturnCodeValue, ResourceUtils.UnHash(slotName), "--Parenting Event--");
		}
	}

	public void SnapToSlot(IGameObject objectWithSlot, string slotName)
	{
		SnapToSlot(objectWithSlot, Slots.Hash(slotName));
	}

	public void SnapToSlot(IGameObject objectWithSlot, Slot slot)
	{
		Vector3 slotPosition = objectWithSlot.GetSlotPosition(slot);
		Vector3 forwardOfSlot = objectWithSlot.GetForwardOfSlot(slot);
		SetPosition(slotPosition);
		SetForward(forwardOfSlot);
	}

	public void SnapToSlot(IGameObject objectWithSlot, Slot slot, CASAgeGenderFlags ageGenderSpecies, bool isExitSlot)
	{
		Vector3 slotPosition = objectWithSlot.GetSlotPosition(slot, (uint)ageGenderSpecies, isExitSlot);
		Vector3 forwardOfSlot = objectWithSlot.GetForwardOfSlot(slot);
		SetPosition(slotPosition);
		SetForward(forwardOfSlot);
	}

	public bool UnParent()
	{
		IGameObject parent = Parent;
		bool flag = Slots.DetachFromSlot(base.ObjectId);
		if (flag && this is Sim)
		{
			World.AddObjectToScene(base.ObjectId);
		}
		OnUnParent(parent);
		return flag;
	}

	public bool UnParent(Vector3 newPosition, Vector3 newForward)
	{
		bool result = UnParent();
		SetPosition(newPosition);
		SetForward(newForward);
		return result;
	}

	public virtual void OnUnParent(IGameObject parent)
	{
	}

	public bool IsTransformDescendantOf(IGameObject obj)
	{
		for (IGameObject parent = Parent; parent != null; parent = parent.Parent)
		{
			if (Parent == obj)
			{
				return true;
			}
		}
		return false;
	}

	public bool IsTransformAncestorOrDescendant(IGameObject obj)
	{
		if (!IsTransformDescendantOf(obj))
		{
			return obj.IsTransformDescendantOf(this);
		}
		return true;
	}

	public IGameObject GetTopMostTransformAncestor()
	{
		IGameObject parent = Parent;
		if (parent != null)
		{
			while (parent.Parent != null)
			{
				parent = parent.Parent;
			}
		}
		return parent;
	}

	public Slot[] GetContainmentSlots()
	{
		return Slots.GetContainmentSlotNames(base.ObjectId);
	}

	public Slot[] GetRoutingSlots()
	{
		return Slots.GetRoutingSlotNames(base.ObjectId);
	}

	public Slot[] GetUnobstructedRoutingSlots(Sim s)
	{
		List<Slot> list = new List<Slot>();
		Slot[] routingSlotNames = Slots.GetRoutingSlotNames(base.ObjectId);
		foreach (Slot slot in routingSlotNames)
		{
			if (!IsRoutingSlotObstructed(s, slot))
			{
				list.Add(slot);
			}
		}
		return list.ToArray();
	}

	public Slot GetNearestRoutingSlot(Vector3 pos)
	{
		return GetNearestSlot(pos, GetRoutingSlots());
	}

	public Slot GetNearestContainmentSlot(Vector3 pos)
	{
		return GetNearestSlot(pos, GetContainmentSlots());
	}

	public Slot GetNearestUnusedContainmentSlot(Vector3 pos)
	{
		Slot[] containmentSlots = GetContainmentSlots();
		List<Slot> list = new List<Slot>();
		Slot[] array = containmentSlots;
		foreach (Slot slot in array)
		{
			if (GetContainedObject(slot) == null)
			{
				list.Add(slot);
			}
		}
		return GetNearestSlot(pos, list.ToArray());
	}

	public Slot GetNearestSlot(Sim s, bool isExitSlot, Vector3 pos, Slot[] slots)
	{
		Slot result = Slot.None;
		float num = float.MaxValue;
		foreach (Slot slot in slots)
		{
			Vector3 positionOfSlot = Slots.GetPositionOfSlot(base.ObjectId, (uint)slot, (uint)s.SimDescription.AgeGenderSpecies, isExitSlot);
			if (positionOfSlot != Vector3.Empty)
			{
				float num2 = (positionOfSlot - pos).LengthSqr();
				if (num2 < num)
				{
					result = slot;
					num = num2;
				}
			}
		}
		return result;
	}

	public Slot GetNearestSlot(Vector3 pos, Slot[] slots)
	{
		Slot result = Slot.None;
		float num = float.MaxValue;
		foreach (Slot slot in slots)
		{
			Vector3 positionOfSlot = Slots.GetPositionOfSlot(base.ObjectId, (uint)slot);
			if (positionOfSlot != Vector3.Empty)
			{
				float num2 = (positionOfSlot - pos).LengthSqr();
				if (num2 < num)
				{
					result = slot;
					num = num2;
				}
			}
		}
		return result;
	}

	private bool TestExitSlot(Sim s, Slot exitSlot)
	{
		return !IsRoutingSlotObstructed(s, exitSlot);
	}

	protected int FindAvailableExitSlot(Sim s, Slot[] slotList, int startingIndex)
	{
		int num = slotList.Length;
		int num2 = startingIndex;
		do
		{
			if (TestExitSlot(s, slotList[num2]))
			{
				return num2;
			}
			num2++;
			if (num2 == num)
			{
				num2 = 0;
			}
		}
		while (num2 != startingIndex);
		Simulator.Sleep(10u);
		return -1;
	}

	public int GetRoomIdOfSlot(Slot slot)
	{
		return GetRoomIdOfSlot(slot, eRoomDefinition.PlacementBlocking);
	}

	public int GetRoomIdOfSlot(Slot slot, eRoomDefinition roomDef)
	{
		LotLocation location = default(LotLocation);
		World.GetLotLocationAtFloor(GetPositionOfSlot(slot), ref location, roomDef);
		return location.mRoom;
	}

	public List<T> GetContainedObjectList<T>(params Slot[] slotList) where T : class, IGameObject
	{
		List<T> list = new List<T>();
		foreach (Slot slotName in slotList)
		{
			if (GetContainedObject(slotName) is T item)
			{
				list.Add(item);
			}
		}
		return list;
	}

	public IGameObject GetContainedObject(string slotName)
	{
		return GetContainedObject(Slots.Hash(slotName));
	}

	public IGameObject GetContainedObject(Slot slotName)
	{
		return GetContainedObject((uint)slotName);
	}

	public IGameObject GetContainedObject(uint slotName)
	{
		IGameObject result = null;
		ObjectGuid containedObject = Slots.GetContainedObject(base.ObjectId, slotName);
		if (containedObject != ObjectGuid.InvalidObjectGuid)
		{
			IScriptProxy proxy = Simulator.GetProxy(containedObject);
			if (proxy != null)
			{
				result = proxy.Target as IGameObject;
			}
		}
		return result;
	}

	public static GameObject GetObject(ObjectGuid objID)
	{
		if (objID != ObjectGuid.InvalidObjectGuid)
		{
			IScriptProxy proxy = Simulator.GetProxy(objID);
			if (proxy != null)
			{
				return proxy.Target as GameObject;
			}
		}
		return null;
	}

	public static GameObject GetObjectPreInit(ObjectGuid objID)
	{
		if (objID != ObjectGuid.InvalidObjectGuid)
		{
			IScriptProxy proxyPreInit = Simulator.GetProxyPreInit(objID);
			if (proxyPreInit != null)
			{
				return proxyPreInit.Target as GameObject;
			}
		}
		return null;
	}

	public static T GetObject<T>(ObjectGuid objID) where T : class, IGameObject
	{
		return GetObject(objID) as T;
	}

	public bool IsSlotOccupied(Slot slotName)
	{
		return IsSlotOccupied((uint)slotName);
	}

	public bool IsSlotOccupied(uint slotName)
	{
		return Slots.GetContainedObject(base.ObjectId, slotName) != ObjectGuid.InvalidObjectGuid;
	}

	public Vector3 GetSlotPosition(uint slotName)
	{
		return Slots.GetPositionOfSlot(base.ObjectId, slotName);
	}

	public Vector3 GetSlotPosition(Slot slotName)
	{
		return Slots.GetPositionOfSlot(base.ObjectId, (uint)slotName);
	}

	public Vector3 GetSlotPosition(Slot slotName, uint ageGenderSpecies, bool isExitSlot)
	{
		return Slots.GetPositionOfSlot(base.ObjectId, (uint)slotName, ageGenderSpecies, isExitSlot);
	}

	public Vector3 GetSlotPosition(string slotName)
	{
		return Slots.GetPositionOfSlot(base.ObjectId, (uint)Slots.Hash(slotName));
	}

	public void CopySlotting(IGameObject newObj)
	{
		if (newObj == null)
		{
			return;
		}
		Matrix44 transform = Transform;
		if (Parent != null)
		{
			ObjectGuid objectId = Parent.ObjectId;
			Slot[] containmentSlots = Parent.GetContainmentSlots();
			foreach (Slot slotNameHash in containmentSlots)
			{
				if (Slots.GetContainedObject(objectId, (uint)slotNameHash) == base.ObjectId)
				{
					Slots.DetachFromSlot(base.ObjectId);
					Slots.AttachToSlot(newObj.ObjectId, objectId, (uint)slotNameHash, occupySlot: true);
					GameObject gameObject = newObj as GameObject;
					gameObject.Transform = transform;
					break;
				}
			}
		}
		Slot[] containmentSlots2 = GetContainmentSlots();
		foreach (Slot slotNameHash2 in containmentSlots2)
		{
			ObjectGuid containedObject = Slots.GetContainedObject(base.ObjectId, (uint)slotNameHash2);
			if (containedObject != ObjectGuid.InvalidObjectGuid)
			{
				GameObject gameObject2 = Simulator.GetProxy(containedObject).Target as GameObject;
				transform = gameObject2.Transform;
				Slots.AttachToSlot(containedObject, newObj.ObjectId, (uint)slotNameHash2, occupySlot: true);
				gameObject2.Transform = transform;
			}
		}
	}

	public virtual void OnPick(UIMouseEventArgs eventArgs, GameObjectHit gameObjectHit)
	{
		if (GameStates.IsPlayFlowState)
		{
			return;
		}
		Sim activeActor = Sim.ActiveActor;
		List<InteractionObjectPair> list = null;
		if (GameStates.IsBuildBuyLikeState)
		{
			List<InteractionObjectPair> allBuildBuyInteractionsForActor = GetAllBuildBuyInteractionsForActor(Sim.ActiveActor);
			list = new List<InteractionObjectPair>();
			foreach (InteractionObjectPair item in allBuildBuyInteractionsForActor)
			{
				if (item.InteractionDefinition is IActorlessDefinition)
				{
					list.Add(item);
				}
			}
			PieMenu.HidePieMenuSimHead = true;
			PieMenu.TestAndBringUpPieMenu(this, eventArgs, gameObjectHit, list, InteractionMenuTypes.Debug);
			PieMenu.HidePieMenuSimHead = false;
		}
		else if ((eventArgs.Modifiers & Modifiers.kModifierMaskShift) != Modifiers.kModifierMaskNone && Cheats.sTestingCheatsEnabled)
		{
			List<InteractionObjectPair> allCheatInteractionsForActor = GetAllCheatInteractionsForActor(activeActor);
			if (list != null)
			{
				list.InsertRange(0, allCheatInteractionsForActor);
			}
			else
			{
				list = allCheatInteractionsForActor;
			}
			ValidateInteractionList(activeActor, list);
			PieMenu.TestAndBringUpPieMenu(this, eventArgs, gameObjectHit, list, InteractionMenuTypes.Debug);
		}
		else if (activeActor != null && activeActor.InteractionQueue.CanPlayerQueue())
		{
			list = ((!Charred) ? GetAllInteractionsForActor(activeActor) : GetCharredInteractions(activeActor));
			ValidateInteractionList(activeActor, list);
			Lot lot = LotManager.GetLot(gameObjectHit.mId);
			if (IsOnDivingFloor && (activeActor.Level != Level || activeActor.LotCurrent != LotCurrent))
			{
				list.Add(new InteractionObjectPair(ProxyGoToTargetsLotAndScubaDive.Singleton, LotCurrent));
			}
			else if (lot != null && lot.IsDivingLot && gameObjectHit.mType == GameObjectHitType.LotTerrain && (activeActor.Level != 0 || activeActor.LotCurrent != lot))
			{
				list.Add(new InteractionObjectPair(ProxyGoToTargetsLotAndScubaDive.Singleton, lot));
			}
			PieMenu.TestAndBringUpPieMenu(this, eventArgs, gameObjectHit, list, InteractionMenuTypes.Normal);
		}
		else if (activeActor != null && !activeActor.InteractionQueue.CanPlayerQueue())
		{
			PieMenu.ShowGreyedOutTooltip(Localization.LocalizeString("Gameplay/Abstracts/GameObject:TooManyInteractions"), eventArgs.MousePosition);
		}
		else
		{
			PieMenu.ShowGreyedOutTooltip(Localization.LocalizeString("Gameplay/Abstracts/GameObject:NoInteractions"), eventArgs.MousePosition);
		}
	}

	public virtual void OnHover(UIMouseEventArgs eventArgs, GameObjectHit gameObjectHit)
	{
		if (sLastHoverTarget != null && sLastHoverTarget != this)
		{
			sLastHoverTarget.OnUnHover(eventArgs, gameObjectHit);
		}
		sLastHoverTarget = this;
		if (TombObjectComponent != null)
		{
			TombObjectComponent.OnHover();
		}
	}

	public virtual void OnUnHover(UIMouseEventArgs eventArgs, GameObjectHit gameObjectHit)
	{
	}

	public void OnPickFromInventory(UIMouseEventArgs eventArgs, bool stackOfObjectsPicked)
	{
		Sim activeActor = Sim.ActiveActor;
		if (activeActor != null && ItemComp != null && ItemComp.InventoryParent != null)
		{
			Inventory inventoryParent = ItemComp.InventoryParent;
			if (!(inventoryParent.Owner is Sim) && !(inventoryParent.Owner is IHasObjectInventoryInteractions))
			{
				bool flag = true;
				foreach (Sim mReference in mReferenceList)
				{
					InteractionInstance headInteraction = ((IActor)mReference).InteractionQueue.GetHeadInteraction();
					if (headInteraction != null && headInteraction.Target == this && InWorld)
					{
						flag = false;
					}
				}
				if (flag)
				{
					flag = HandToolAllowUserPickup();
				}
				if (flag && inventoryParent.Owner is ITreasureChest treasureChest && treasureChest.CanItemsBeRemovedFromInventory())
				{
					flag = treasureChest.CanItemsBeRemovedFromInventory();
				}
				if (flag)
				{
					Inventory inventory = activeActor.Inventory;
					if (stackOfObjectsPicked)
					{
						uint stackNumber = inventoryParent.GetStackNumber(this);
						List<IGameObject> stack = new List<IGameObject>(inventoryParent.GetStackObjects(stackNumber, checkInUse: true));
						if (inventoryParent.TryToRemoveStack(stackNumber))
						{
							inventory.TryToAddStack(stack);
						}
					}
					else if (inventoryParent.TryToRemove(this))
					{
						inventory.TryToAdd(this);
					}
					return;
				}
			}
		}
		if (activeActor != null && activeActor.InteractionQueue.CanPlayerQueue())
		{
			List<InteractionObjectPair> list = null;
			PieMenu.TestAndBringUpPieMenu(interactions: (!Charred) ? GetAllInventoryInteractionsForActor(Sim.ActiveActor) : GetCharredInteractions(activeActor), scriptObject: this, eventArgs: eventArgs, gameObjectHit: GameObjectHit.NoHit, menuType: InteractionMenuTypes.Inventory, noInteractionsTextKey: "Ui/Caption/HUD/InventoryPanel:GreyedOutTooltip", wasInventoryStackOfObjectsPicked: stackOfObjectsPicked, greyedOutTooltipCallbackForced: null);
		}
		else
		{
			PieMenu.ShowGreyedOutTooltip(Localization.LocalizeString("Gameplay/Abstracts/GameObject:TooManyInteractions"), eventArgs.MousePosition);
		}
	}

	public virtual List<InteractionObjectPair> GetCharredInteractions(Sim sim)
	{
		List<InteractionObjectPair> list = new List<InteractionObjectPair>();
		if (sim.IsPet)
		{
			if (PetSurfaceComponent != null && PetSurfaceComponent.CanUsePetSurface(sim))
			{
				list.Add(new InteractionObjectPair(JumpOnObject.Singleton, this));
				list.Add(new InteractionObjectPair(SleepAndNapOnObject.Singleton, this));
				list.Add(new InteractionObjectPair(SleepAndNapOnObject.NapSingleton, this));
				list.Add(new InteractionObjectPair(StretchOnObject.Singleton, this));
			}
			return list;
		}
		list.Add(new InteractionObjectPair(RepairableComponent.Replace.Singleton, this));
		list.Add(new InteractionObjectPair(Sim.LootObject.Singleton, this));
		list.Add(new InteractionObjectPair(ActiveFireFighter.SmashObject.Singleton, this));
		list.Add(new InteractionObjectPair(InventingSkill.Detonate_Setup.Singleton, this));
		if (SittingHelpers.CastToSittable(this) != null)
		{
			list.Add(new InteractionObjectPair(Sit.Singleton, this));
			list.Add(new InteractionObjectPair(SitAndWait.MySingleton, this));
			list.Add(new InteractionObjectPair(Punishment.Sulk.Singleton, this));
		}
		if (this is ITerrainMimic)
		{
			list.AddRange(GetAllInteractionsForActor(sim));
		}
		if (this is IStove stove)
		{
			list.Add(new InteractionObjectPair(stove.GetFixGasLeakDefinition(), this));
		}
		if (this is IFireRubblePile fireRubblePile)
		{
			list.Add(new InteractionObjectPair(fireRubblePile.GetClearFireRubbleDefinition(), this));
		}
		if (this is Door)
		{
			list.Add(new InteractionObjectPair(Door.BreakDownDoor.Singleton, this));
		}
		return list;
	}

	public virtual bool OnSelect(UIMouseEventArgs eventArgs)
	{
		return false;
	}

	public virtual void InternalOnSetLotCurrent(Lot lot)
	{
		Lot worldLot = LotManager.GetWorldLot();
		Lot lot2 = ((mLotCurrent != null) ? mLotCurrent : worldLot);
		Lot lot3 = ((lot != null) ? lot : worldLot);
		if (mLotCurrent == lot3)
		{
			return;
		}
		UpdateOwnerLot(lot);
		lot2.RefreshObjectCachesIfNecessary(this);
		if (mLotCurrent != null)
		{
			lot2.MoveReactions(this, lot3);
			lot2.RemoveRoomLookAt(this, RoomId);
		}
		if (!(this is Sim sim))
		{
			if (Inventory != null)
			{
				ulong objectGroupId = ObjectGroupId;
				Inventory.MoveItemsToManager(objectGroupId);
				if (lot3 != null && !lot3.IsWorldLot)
				{
					Inventory.SetLotOwner(lot3);
				}
			}
			if (lot2 != worldLot)
			{
				lot2.AlarmManager.MoveAlarms(this, lot3);
			}
			else
			{
				AlarmManager.Global.MoveAlarms(this, lot3);
			}
		}
		else if (Sim.ShouldSwitchToFormalOutfitIfCocktail(sim, lot3))
		{
			SimDescription simDescription = sim.SimDescription;
			if (sim.CurrentOutfitCategory != OutfitCategories.Formalwear && simDescription != null && simDescription.Service == null && simDescription.AssignedRole == null)
			{
				sim.PushSwitchToOutfitInteraction(Sim.ClothesChangeReason.GoingToRabbitHole, OutfitCategories.Formalwear);
			}
		}
		mLotCurrent = lot3;
	}

	public virtual void InternalOnSetLevel(int level)
	{
		mLevel = level;
	}

	public virtual void InternalOnSetRoomAndLevel(int roomId, int level, int previousRoomId, Lot previousLot)
	{
		Lot lotCurrent = LotCurrent;
		InternalOnSetLevel(level);
		if (previousLot != lotCurrent || previousRoomId != roomId)
		{
			if (CanBeLookedAt)
			{
				previousLot?.RemoveRoomLookAt(this, previousRoomId);
				lotCurrent?.AddRoomLookAt(this, roomId);
			}
			mRoomId = roomId;
			RoomChanged(roomId, previousRoomId, previousLot);
			UpdateCommodityInteractionMap();
		}
	}

	private void UpdateCommodityInteractionMap()
	{
		Lot lotCurrent = LotCurrent;
		if (RoomId == -1 || lotCurrent == null)
		{
			ChangeCommodityInteractionMap(null);
		}
		else
		{
			ChangeCommodityInteractionMap(lotCurrent.Map);
		}
	}

	public virtual void LotChanged(Lot previousLot, int previousLevel, int previousRoomId)
	{
	}

	protected virtual void RoomChanged(int roomId, int previousRoomId, Lot previousLot)
	{
	}

	public virtual void InternalOnVideoStopped()
	{
	}

	public virtual void InternalOnCameraFollowEnabled(bool enabled)
	{
	}

	public void SetCommodityInteractionMap(CommodityInteractionMap newValue)
	{
		ChangeCommodityInteractionMap(newValue);
	}

	protected virtual void ChangeCommodityInteractionMap(CommodityInteractionMap newValue)
	{
		if (mCurrentCommodityInteractionMap != newValue)
		{
			if (mCurrentCommodityInteractionMap != null)
			{
				mCurrentCommodityInteractionMap.RemoveObject(this);
			}
			mCurrentCommodityInteractionMap = newValue;
			if (mCurrentCommodityInteractionMap != null)
			{
				mCurrentCommodityInteractionMap.AddObject(this);
			}
		}
	}

	public virtual void SetOwnerLot(Lot lot)
	{
		mOwnerLot = lot;
		if (Inventory != null)
		{
			Inventory.SetLotOwner(lot);
		}
		foreach (GameObject containedObject in GetContainedObjectList<GameObject>(GetContainmentSlots()))
		{
			containedObject.SetOwnerLot(lot);
		}
	}

	public Lot GetOwnerLot()
	{
		return mOwnerLot;
	}

	public virtual string GetLocalizedNameForInventoryStack()
	{
		return null;
	}

	public virtual int GetStackCapacity()
	{
		return 0;
	}

	public virtual string GetObjectPickerUiName()
	{
		return GetLocalizedName();
	}

	public virtual string GetLocalizedName()
	{
		return BaseGetLocalizedName();
	}

	public ulong GetNameKey()
	{
		return BaseGetNameKey();
	}

	protected string BaseGetLocalizedName()
	{
		NameComponent nameComponent = NameComponent;
		if (nameComponent != null && nameComponent.Name != null)
		{
			return nameComponent.Name;
		}
		return CatalogName;
	}

	protected ulong BaseGetNameKey()
	{
		BuildBuyProduct product = Product;
		if (product == null)
		{
			return 0uL;
		}
		return product.CatalogNameKey;
	}

	private void UpdateOwnerLot(Lot lot)
	{
		if (mOwnerLot != null || lot == null)
		{
			return;
		}
		if (lot != null && lot.LotId != ulong.MaxValue)
		{
			SetOwnerLot(lot);
		}
		else
		{
			if (!InInventory)
			{
				return;
			}
			Inventory inventory = Inventory.ParentInventory(this);
			if (inventory != null)
			{
				Sim sim = inventory.Owner as Sim;
				SharedFamilyInventory sharedFamilyInventory = inventory.Owner as SharedFamilyInventory;
				SharedFridgeInventory sharedFridgeInventory = inventory.Owner as SharedFridgeInventory;
				if (sim != null)
				{
					SetOwnerLot(sim.LotHome);
				}
				else if (sharedFamilyInventory != null)
				{
					SetOwnerLot(sharedFamilyInventory.OwnerHousehold.LotHome);
				}
				else if (sharedFridgeInventory != null)
				{
					SetOwnerLot(sharedFridgeInventory.OwnerHousehold.LotHome);
				}
				else
				{
					SetOwnerLot(inventory.Owner.GetOwnerLot());
				}
			}
		}
	}

	public virtual bool StacksWith(IGameObject other)
	{
		if (other == null || HasFlags(FlagField.DoesNotStack))
		{
			return false;
		}
		return other.GetResourceKey() == GetResourceKey();
	}

	public sealed override ScriptExecuteType Init(bool postLoad)
	{
		if (mbInited)
		{
			return GetScriptExecuteType();
		}
		mbInited = true;
		base.Init(postLoad);
		mProduct = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Object, GetResourceKey());
		if (mProduct != null)
		{
			mbProductInited = true;
		}
		while (mActorsUsingMe.Remove(null))
		{
		}
		if (postLoad)
		{
			if (mRoutingReferenceList != null)
			{
				int num = 0;
				while (num < mRoutingReferenceList.Count)
				{
					if (mRoutingReferenceList[num] == null || !Sims3.SimIFace.Objects.IsValid(mRoutingReferenceList[num].ObjectId))
					{
						mRoutingReferenceList.RemoveAt(num);
					}
					else
					{
						num++;
					}
				}
			}
			OnLoad();
		}
		else
		{
			OnCreation();
		}
		if (AddToLot())
		{
			LotManager.PlaceObjectOnLot(this, base.Proxy.ObjectId);
		}
		OnStartup();
		if (mObjComponents != null)
		{
			int num2 = 0;
			while (num2 < mObjComponents.Count)
			{
				ObjectComponent objectComponent = mObjComponents[num2];
				if (objectComponent != null)
				{
					if (postLoad)
					{
						objectComponent.OnLoad();
					}
					objectComponent.OnStartup();
					num2++;
				}
				else
				{
					mObjComponents.RemoveAt(num2);
				}
			}
			if (mObjComponents.Count == 0)
			{
				mObjComponents = null;
			}
		}
		if (!postLoad && LotManager.sIsBuildBuyModeOn)
		{
			SetOwnerLot(LotManager.ActiveLot);
		}
		UpdateOwnerLot(LotCurrent);
		return GetScriptExecuteType();
	}

	public virtual bool AddToLot()
	{
		return true;
	}

	public virtual ScriptExecuteType GetScriptExecuteType()
	{
		return ScriptExecuteType.None;
	}

	public virtual void OnCreation()
	{
	}

	public virtual void OnLoad()
	{
	}

	public static void ValidateDataDrivenObjects()
	{
		Dictionary<ObjectGuid, GameObject> dictionary = new Dictionary<ObjectGuid, GameObject>();
		IDataDrivenObject[] objects = Queries.GetObjects<IDataDrivenObject>();
		IDataDrivenObject[] array = objects;
		foreach (IDataDrivenObject dataDrivenObject in array)
		{
			if (!dataDrivenObject.IsDataValid())
			{
				GameObject objectToDeleteOnInvalidData = dataDrivenObject.GetObjectToDeleteOnInvalidData();
				dictionary[objectToDeleteOnInvalidData.ObjectId] = objectToDeleteOnInvalidData;
			}
		}
		int num = 1;
		foreach (GameObject value in dictionary.Values)
		{
			num++;
			value.Destroy();
		}
	}

	public static void ValidateAllReferenceListsAndUseLists()
	{
		GameObject[] objects = Queries.GetObjects<GameObject>();
		foreach (GameObject gameObject in objects)
		{
			gameObject.ValidateReferenceListAndUseList();
		}
	}

	private void ValidateReferenceListAndUseList()
	{
		List<Sim> list = new List<Sim>();
		foreach (Sim reference in ReferenceList)
		{
			if (Simulator.GetProxyPreInit(reference.ObjectId) == null)
			{
				list.Add(reference);
			}
		}
		foreach (Sim item in list)
		{
			ReferenceList.Remove(item);
		}
		list.Clear();
		foreach (Sim item2 in mActorsUsingMe)
		{
			if (Simulator.GetProxyPreInit(item2.ObjectId) == null)
			{
				list.Add(item2);
			}
		}
		foreach (Sim item3 in list)
		{
			mActorsUsingMe.Remove(item3);
		}
	}

	public static void FixupObjectsWithFootprintsOnWorldLot()
	{
		IHasFootprintOnWorldLot[] objects = Queries.GetObjects<IHasFootprintOnWorldLot>();
		IHasFootprintOnWorldLot[] array = objects;
		foreach (IHasFootprintOnWorldLot hasFootprintOnWorldLot in array)
		{
			if (hasFootprintOnWorldLot.LotCurrent != null && hasFootprintOnWorldLot.LotCurrent.IsWorldLot)
			{
				HiddenFlags hiddenFlags = (HiddenFlags)World.ObjectGetHiddenFlags(hasFootprintOnWorldLot.Proxy.ObjectId);
				if ((hiddenFlags & HiddenFlags.Footprint) == 0)
				{
					HiddenFlags hiddenFlags2 = hiddenFlags | HiddenFlags.Footprint;
					World.ObjectSetHiddenFlagsWithWorldFootprint(hasFootprintOnWorldLot.Proxy.ObjectId, (uint)hiddenFlags2);
					World.ObjectSetHiddenFlagsWithWorldFootprint(hasFootprintOnWorldLot.Proxy.ObjectId, (uint)hiddenFlags);
				}
			}
		}
	}

	public virtual void OnStartup()
	{
	}

	private Type GetComponentType(Type type, out int currentVersionNumber)
	{
		ObjectComponent objectComponent = (ObjectComponent)type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[0], null).Invoke(null);
		object[] customAttributes = type.GetCustomAttributes(typeof(VersionAttribute), inherit: true);
		if (customAttributes.Length == 0)
		{
			currentVersionNumber = 0;
		}
		else
		{
			currentVersionNumber = (customAttributes[0] as VersionAttribute).mVersionNumber;
		}
		return objectComponent.BaseType;
	}

	public bool AddComponent<C>(params object[] args) where C : ObjectComponent
	{
		Type typeFromHandle = typeof(C);
		bool staticAllowed = Simulator.GetProxy(base.ObjectId) == null;
		return AddComponentInternal(typeFromHandle, staticAllowed, args);
	}

	public bool AddComponentFromImport<C>(params object[] args) where C : ObjectComponent
	{
		Type typeFromHandle = typeof(C);
		return AddComponentInternal(typeFromHandle, staticAllowed: true, args);
	}

	private bool AddComponentInternal(Type cType, bool staticAllowed, params object[] args)
	{
		if (staticAllowed)
		{
			if (!typeof(StaticObjectComponent).IsAssignableFrom(cType))
			{
				return false;
			}
		}
		else if (!typeof(DynamicObjectComponent).IsAssignableFrom(cType))
		{
			return false;
		}
		Type type;
		int currentVersionNumber;
		if (sComponentVersionCache.TryGetValue(cType, out var value))
		{
			type = value.First;
			currentVersionNumber = value.Second;
		}
		else
		{
			type = GetComponentType(cType, out currentVersionNumber);
			sComponentVersionCache[cType] = new Pair<Type, int>(type, currentVersionNumber);
		}
		List<object> list = new List<object>();
		list.Add(this);
		list.AddRange(args);
		ObjectComponent objectComponent = null;
		if (mObjComponents == null)
		{
			mObjComponents = new List<ObjectComponent>();
		}
		else
		{
			for (int i = 0; i < mObjComponents.Count; i++)
			{
				ObjectComponent objectComponent2 = mObjComponents[i];
				if (objectComponent2 != null && objectComponent2.BaseType == type)
				{
					objectComponent = objectComponent2;
				}
			}
			if (objectComponent != null && objectComponent.VersionNumber != currentVersionNumber)
			{
				bool flag = objectComponent.UpdateVersion(currentVersionNumber, list);
				if (flag)
				{
					typeof(ObjectComponent).GetField("mVersionNumber", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(objectComponent, currentVersionNumber);
				}
				return flag;
			}
		}
		if (objectComponent == null)
		{
			List<Type> list2 = list.ConvertAll((object o) => o.GetType());
			ConstructorInfo constructor = cType.GetConstructor(list2.ToArray());
			if (constructor != null)
			{
				objectComponent = constructor.Invoke(list.ToArray()) as ObjectComponent;
				objectComponent.OnCreation();
				typeof(ObjectComponent).GetField("mVersionNumber", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(objectComponent, currentVersionNumber);
				mObjComponents.Add(objectComponent);
				return true;
			}
		}
		else
		{
			objectComponent.ValidateComponent(list);
		}
		return false;
	}

	public void RemoveComponent<C>() where C : ObjectComponent
	{
		int currentVersionNumber;
		Type componentType = GetComponentType(typeof(C), out currentVersionNumber);
		RemoveComponentInternal(componentType);
	}

	private void RemoveComponentInternal(Type cType)
	{
		if (mObjComponents == null)
		{
			return;
		}
		for (int i = 0; i < mObjComponents.Count; i++)
		{
			if (mObjComponents[i].BaseType == cType)
			{
				mObjComponents[i].Dispose();
				mObjComponents.RemoveAt(i);
				break;
			}
		}
		if (mObjComponents.Count == 0)
		{
			mObjComponents = null;
		}
	}

	private C GetComponent<C>() where C : ObjectComponent
	{
		if (mObjComponents != null)
		{
			Type typeFromHandle = typeof(C);
			for (int i = 0; i < mObjComponents.Count; i++)
			{
				ObjectComponent objectComponent = mObjComponents[i];
				if (objectComponent != null && objectComponent.BaseType == typeFromHandle)
				{
					return objectComponent as C;
				}
			}
		}
		return null;
	}

	[ScoringFunction]
	public static float SitInteractionModifier(Sim actor, InteractionObjectPair iop)
	{
		GameObject gameObject = iop.Target as GameObject;
		ISittable sittable = SittingHelpers.CastToSittable(gameObject);
		if (sittable == null)
		{
			return 1f;
		}
		float num = (float)sittable.ComfyScore * kSitAdditionalPercentPerComfyPoint + 1f;
		num *= sittable.GetCouchPotatoMultiplier(actor);
		if (gameObject.InUse)
		{
			return 0f;
		}
		return num * Sims3.Gameplay.Autonomy.Autonomy.SittingOnChairMultiplier(gameObject, actor);
	}

	public void SetInventorysLot(Lot lot)
	{
		if (lot != null)
		{
			Inventory?.SetLotOwner(lot);
		}
	}

	public uint GetNumSpeedTree()
	{
		return World.GetNumSpeedTree(base.ObjectId);
	}

	public void AddToReferenceList(Sim actor)
	{
		mReferenceList.Add(actor);
	}

	public void RemoveFromReferenceList(Sim actor)
	{
		mReferenceList.Remove(actor);
	}

	public List<Sim> GetUniqueReferenceList()
	{
		List<Sim> list = new List<Sim>();
		foreach (Sim mReference in mReferenceList)
		{
			if (!list.Contains(mReference))
			{
				list.Add(mReference);
			}
		}
		return list;
	}

	public int GetNumUniqueReferences()
	{
		return GetUniqueReferenceList().Count;
	}

	public bool IsSelectableSimInReferenceList()
	{
		foreach (Sim mReference in mReferenceList)
		{
			if (mReference.IsSelectable)
			{
				return true;
			}
		}
		return false;
	}

	public virtual void AddToUseList(Sim a)
	{
		mActorsUsingMe.Add(a);
		ScienceComponent?.OnAddToUseList(a);
	}

	public virtual void RemoveFromUseList(Sim a)
	{
		mActorsUsingMe.Remove(a);
		ScienceComponent?.OnRemoveFromUseList(a);
		if (SimLine != null)
		{
			SimLine.RemoveFromQueue(a);
		}
	}

	public virtual void ClearUseList()
	{
		mActorsUsingMe.Clear();
	}

	public bool IsActorUsingMe(Sim a)
	{
		return mActorsUsingMe.Contains(a);
	}

	public Sim OtherActor(Sim me)
	{
		foreach (Sim item in mActorsUsingMe)
		{
			if (item != me)
			{
				return item;
			}
		}
		return null;
	}

	public List<Sim> GetReferrersUsersAndContainedActors()
	{
		return GetReferrersUsersAndContainedActors(null);
	}

	public List<Sim> GetReferrersUsersAndContainedActors(Sim actorToSkip)
	{
		Dictionary<Sim, bool> dictionary = new Dictionary<Sim, bool>();
		AddReferrersUsersAndContainedActors(dictionary, this);
		if (actorToSkip != null)
		{
			dictionary.Remove(actorToSkip);
		}
		return new List<Sim>(dictionary.Keys);
	}

	private static void AddReferrersUsersAndContainedActors(Dictionary<Sim, bool> set, GameObject obj)
	{
		foreach (Sim reference in obj.ReferenceList)
		{
			set[reference] = true;
		}
		if (obj.RoutingReferenceList != null)
		{
			foreach (Sim routingReference in obj.RoutingReferenceList)
			{
				set[routingReference] = true;
			}
		}
		foreach (Sim item in obj.ActorsUsingMe)
		{
			set[item] = true;
		}
		foreach (GameObject containedObject in obj.GetContainedObjectList<IGameObject>(obj.GetContainmentSlots()))
		{
			if (!(containedObject is Sim key))
			{
				AddReferrersUsersAndContainedActors(set, containedObject);
			}
			else
			{
				set[key] = true;
			}
		}
	}

	public static bool IsDebugTooltipString()
	{
		return sDebugTooltipString;
	}

	public static void ToggleToStringDebugOutput()
	{
		sDebugTooltipString = !sDebugTooltipString;
	}

	public virtual string ToTooltipString()
	{
		if (sDebugTooltipString)
		{
			return $"{base.Proxy.ObjectId.Value:x16},{GetResourceKey():s}={GetClassName():s}, {ToString():s}, LotId: {((LotCurrent != null) ? LotCurrent.LotId : 0):x16}, Level: {Level:d}, RoomId:{RoomId:d}, Value: ${Value:d}";
		}
		ObjectOwnerComponent objectOwnerComponent = ObjectOwnerComponent;
		if (objectOwnerComponent != null)
		{
			return objectOwnerComponent.ToTooltipString(CatalogName);
		}
		return CatalogName;
	}

	public virtual ulong ShouldShowTooltip(Vector2 mousePosition, WindowBase mousedOverWindow)
	{
		if (PieMenu.IsVisible())
		{
			return 0uL;
		}
		return base.Proxy.ObjectId.Value;
	}

	public virtual Tooltip CreateTooltip(Vector2 mousePosition, WindowBase mousedOverWindow, ref Vector2 tooltipPosition)
	{
		TriggerOnHover();
		return null;
	}

	public void TriggerOnHover()
	{
		SceneMgrWindow sceneWindow = UIManager.GetSceneWindow();
		OnHover(sceneWindow.GetPreviousMouseMovePickArgs().mMouseEvent, sceneWindow.GetPreviousMouseMovePickArgs().AsGameObjectHit());
	}

	public void NotifyTooltipHidden()
	{
	}

	public virtual bool UseDefaultTiming(ref float startTime, ref float timeoutTime, ref float transitionTime)
	{
		bool flag = true;
		if (!flag)
		{
			startTime = TooltipManager.TOOLTIP_DEFAULT_START_TIME;
			timeoutTime = TooltipManager.TOOLTIP_DEFAULT_TIMEOUT_TIME;
			transitionTime = TooltipManager.TOOLTIP_DEFAULT_TRANSITION_TIME;
		}
		return flag;
	}

	public virtual float GetEnvironmentScore(Sim mSim)
	{
		float num = 0f;
		bool flag = true;
		if (SculptureComponent == null)
		{
			CleanableComponent cleanable = Cleanable;
			if (cleanable != null && cleanable.VisuallyDirty)
			{
				flag = false;
				float num2 = ((cleanable.VisualDirtyState == CleanableComponent.DirtyState.Dirty) ? EnvironmentScore.DirtyEnvironmentScore : EnvironmentScore.VeryDirtyEnvironmentScore);
				num = (mSim.TraitManager.HasElement(TraitNames.Slob) ? 0f : ((!mSim.TraitManager.HasElement(TraitNames.Neat)) ? num2 : (num2 * EnvironmentScore.NeatTraitDirtyPenaltyScalar)));
			}
			RepairableComponent repairable = Repairable;
			if (repairable != null && repairable.Broken)
			{
				flag = false;
				num += EnvironmentScore.BrokenPenalty;
			}
		}
		else
		{
			num = SculptureComponent.GetEnvironmentScore(mSim);
			flag = false;
		}
		if (Charred)
		{
			flag = false;
			num += EnvironmentScore.CharredPenalty;
		}
		if (flag)
		{
			num = EnvironmentTuning.EnvironmentScore;
		}
		if (mSim.HasTrait(TraitNames.Snob))
		{
			num *= TraitTuning.SnobTraitEnvironmentScoreMultiplier;
		}
		ScienceComponent scienceComponent = ScienceComponent;
		if (scienceComponent != null)
		{
			num += (float)scienceComponent.EnvironmentScoreBoost;
		}
		return num;
	}

	protected virtual bool HandToolRestrictInteractions()
	{
		return sBuildBuyRestrictionMode != BuildBuyRestrictionMode.RestrictNone;
	}

	public static bool IsBuildBuyRestrictedForStageSetup()
	{
		return sBuildBuyRestrictionMode == BuildBuyRestrictionMode.RestrictShowStage;
	}

	public bool HandToolAllowIntersectionBase(IGameObject objectToIntersect, Matrix44 testMatrix, bool bThisObjectShifted)
	{
		return HandToolAllowIntersection(objectToIntersect, testMatrix, bThisObjectShifted);
	}

	public virtual bool HandToolAllowIntersection(IGameObject objectToIntersect, Matrix44 testMatrix, bool bThisObjectShifted)
	{
		return false;
	}

	protected virtual bool HandToolAllowUserPickupOnCommunityLot()
	{
		return false;
	}

	protected virtual bool HandToolAllowPickupOnOtherResidentialLots()
	{
		return false;
	}

	public void DisableHandToolUserPickup()
	{
		mHandToolUserPickupRequestCount++;
	}

	public void EnableHandToolUserPickup()
	{
		if (mHandToolUserPickupRequestCount > 0)
		{
			mHandToolUserPickupRequestCount--;
		}
	}

	public bool HandToolAllowUserPickupBase()
	{
		if (HandToolRestrictInteractions())
		{
			return false;
		}
		if (mHandToolUserPickupRequestCount != 0)
		{
			return false;
		}
		if (GameStates.IsPlayFlowState)
		{
			return false;
		}
		if (GameStates.IsEditTownState)
		{
			if (EditTownController.CanPickupObjectInNeighborhoodPloppablesMode(Product))
			{
				return true;
			}
			return false;
		}
		if (VideoGrabHelper.InUse)
		{
			return false;
		}
		if (!IsSafeToDelete())
		{
			return false;
		}
		if (LotManager.sActiveBuildBuyLot == null || LotManager.sActiveBuildBuyLot != LotCurrent)
		{
			if (LotCurrent.IsCommunityLot || LotCurrent.IsWorldLot || (ItemComp != null && ItemComp.InventoryParent != null))
			{
				if (Sim.ActiveActor != null && Sim.ActiveActor.LotHome != mOwnerLot)
				{
					bool flag = false;
					if (ItemComp != null && ItemComp.InventoryParent != null)
					{
						if (ItemComp.InventoryParent.Owner is ITreasureChest treasureChest)
						{
							flag = treasureChest.CanItemsBeRemovedFromInventory();
						}
						if (ItemComp.InventoryParent.Owner is ILiveDragOutOfMyInventoryAvailableOnCommunityLot)
						{
							flag = true;
						}
					}
					if (!flag && (!HandToolAllowUserPickupOnCommunityLot() || !HandToolAllowUserPickup()))
					{
						return false;
					}
				}
			}
			else if (Sim.ActiveActor != null && !LotCurrent.CanSimTreatAsHome(Sim.ActiveActor))
			{
				return HandToolAllowPickupOnOtherResidentialLots();
			}
		}
		if (HarvestableComponent != null)
		{
			return false;
		}
		if (SculptureComponent != null && Parent is ISculptingStation sculptingStation && !sculptingStation.HasFinishedSculpture())
		{
			return false;
		}
		if (LotManager.sIsBuildBuyModeOn && GameStates.IsBuildBuyLikeState)
		{
			return HandToolAllowUserPickup();
		}
		if (IsLiveDraggingEnabled())
		{
			bool flag2 = true;
			foreach (Sim mReference in mReferenceList)
			{
				InteractionInstance headInteraction = ((IActor)mReference).InteractionQueue.GetHeadInteraction();
				if (headInteraction != null && headInteraction.Target == this && InWorld)
				{
					flag2 = false;
				}
			}
			if (flag2)
			{
				return HandToolAllowUserPickup();
			}
		}
		return false;
	}

	public bool IsSafeToDelete()
	{
		if (UseCount <= 0 && !InUse)
		{
			return !ContainsObjectInUse();
		}
		return false;
	}

	public virtual bool HandToolAllowUserPickup()
	{
		return true;
	}

	public bool HandToolAllowPlacementBase(ref string errorStr)
	{
		if (HandToolRestrictInteractions())
		{
			return false;
		}
		if (LotManager.sActiveBuildBuyLot == null || LotManager.sActiveBuildBuyLot != LotCurrent)
		{
			if (LotCurrent.IsResidentialLot)
			{
				if (Sim.ActiveActor != null && !LotCurrent.CanSimTreatAsHome(Sim.ActiveActor) && !(this is IPlaceableObject { CanBePlacedOnOtherResidentialLots: not false }))
				{
					return false;
				}
			}
			else if (LotCurrent.IsWorldLot)
			{
				return false;
			}
		}
		return HandToolAllowPlacement(ref errorStr);
	}

	public virtual bool HandToolAllowPlacement(ref string errorStr)
	{
		return true;
	}

	public SlotPlacementCheckResults HandToolAllowPlacementInSlotBase(IGameObject objectToPlaceInSlot, Slot slot)
	{
		AdditionalSlotPlacementCheckResults additionalSlotPlacementCheckResults = new AdditionalSlotPlacementCheckResults();
		bool flag = true;
		if (GameStates.IsBuildBuyLikeState || objectToPlaceInSlot == LiveDragHelperModel.Singleton.TopDraggedObject)
		{
			if (LotManager.sActiveBuildBuyLot == null || LotManager.sActiveBuildBuyLot != LotCurrent)
			{
				if (LotCurrent.IsResidentialLot)
				{
					if (Sim.ActiveActor != null && !LotCurrent.CanSimTreatAsHome(Sim.ActiveActor))
					{
						flag = false;
					}
				}
				else if (LotCurrent.IsWorldLot)
				{
					flag = false;
				}
				if (TombRoomManager.IsObjectInATombOrHiddenRoom(this))
				{
					flag = false;
				}
			}
			if (flag)
			{
				int num = GetParentDepth() + 2 + ((GameObject)objectToPlaceInSlot).GetChildHeight();
				if (num > 16)
				{
					flag = false;
				}
			}
		}
		if (flag)
		{
			flag = HandToolAllowPlacementInSlot(objectToPlaceInSlot, slot, additionalSlotPlacementCheckResults);
		}
		SlotPlacementCheckResults slotPlacementCheckResults = (flag ? SlotPlacementCheckResults.Valid : SlotPlacementCheckResults.Invalid);
		return slotPlacementCheckResults | additionalSlotPlacementCheckResults.GetResults();
	}

	public virtual bool HandToolAllowPlacementInSlot(IGameObject objectToPlaceInSlot, Slot slot, AdditionalSlotPlacementCheckResults checks)
	{
		return true;
	}

	public bool HandToolChildAllowPlacementInSlotBase(IGameObject objectWithSlot, Slot slot)
	{
		return HandToolChildAllowPlacementInSlot(objectWithSlot, slot);
	}

	public virtual bool HandToolChildAllowPlacementInSlot(IGameObject objectWithSlot, Slot slot)
	{
		return true;
	}

	public bool HandToolAllowDragDropBase()
	{
		if (HandToolRestrictInteractions())
		{
			return false;
		}
		if ((LotManager.sActiveBuildBuyLot == null || LotManager.sActiveBuildBuyLot != LotCurrent) && GetOwnerLot() == LotCurrent && TombRoomManager.IsObjectInATombOrHiddenRoom(this))
		{
			return false;
		}
		GameObject gameObject = LiveDragHelperModel.Singleton.TopDraggedObject as GameObject;
		if (gameObject != null && gameObject != this && (!gameObject.InInventory || gameObject.mReferenceList.Count == 0) && Inventory != null && Inventory.CanAdd(gameObject) && InventoryComp != null && InventoryComp.AcceptsLiveDragObjects)
		{
			if (Inventory.Owner is Sim sim)
			{
				return sim.IsSelectable;
			}
			if (Inventory.Owner != null && Inventory.Owner.LotCurrent != null && Inventory.Owner.LotCurrent.Household == Household.ActiveHousehold)
			{
				return true;
			}
			if (Inventory.Owner != null && Inventory.Owner is SharedFridgeInventory && (Inventory.Owner as SharedFridgeInventory).OwnerHousehold == Household.ActiveHousehold)
			{
				return true;
			}
			return false;
		}
		return HandToolAllowDragDrop(gameObject);
	}

	public virtual bool HandToolAllowDragDrop(IGameObject objectToDrop)
	{
		return false;
	}

	public IGameObject HandToolGetObjectToAttachBase()
	{
		return HandToolGetObjectToAttach();
	}

	public virtual IGameObject HandToolGetObjectToAttach()
	{
		return this;
	}

	public void HandToolLetScriptRotateObjectBase()
	{
		HandToolLetScriptRotateObject();
	}

	public void HandToolLetScriptChangeModelBase(Vector3 testPosition)
	{
		HandToolLetScriptChangeModel(testPosition);
	}

	public virtual void HandToolLetScriptChangeModel(Vector3 testPosition)
	{
	}

	public virtual void HandToolLetScriptRotateObject()
	{
	}

	public void OnHandToolWallAdjacencyChangedBase(WallAdjacencyFlags flags)
	{
		OnHandToolWallAdjacencyChanged(flags);
	}

	public virtual void OnHandToolWallAdjacencyChanged(WallAdjacencyFlags flags)
	{
	}

	public void OnHandToolMovementBase()
	{
		OnHandToolMovement();
		if (sPreviousHandToolMovementParent != null && sPreviousHandToolMovementParent != Parent)
		{
			sPreviousHandToolMovementParent.OnHandToolMovementFromSlotBase(this, sPreviousHandToolMovementSlot);
			sPreviousHandToolMovementParent = null;
		}
	}

	public virtual void OnHandToolMovement()
	{
	}

	public void OnHandToolInvalidMovementBase()
	{
		OnHandToolInvalidMovement();
	}

	public virtual void OnHandToolInvalidMovement()
	{
	}

	public void OnHandToolPickupBase(ePickupTypeHandTool pickupType)
	{
		sPreviousHandToolMovementParent = null;
		sPreviousHandToolMovementSlot = Slot.None;
		OnHandToolPickup(pickupType);
		PortalComponent?.OnHandToolPickup(pickupType);
		if (!LotManager.sIsBuildBuyModeOn || GameStates.PrevInWorldStateId == InWorldState.SubState.EditTown)
		{
			return;
		}
		if (sObjectsPickedUpInBuildBuy == null)
		{
			sObjectsPickedUpInBuildBuy = new Dictionary<GameObject, GameObject>();
		}
		if (pickupType == ePickupTypeHandTool.kPickupTypeCreated || pickupType == ePickupTypeHandTool.kPickupTypeCreatedDuplicate)
		{
			if (!sObjectsPickedUpInBuildBuy.ContainsKey(this))
			{
				if (sNewPurchases == null)
				{
					sNewPurchases = new List<GameObject>();
				}
				SetFlags(FlagField.JustPurchased, add: true);
				sNewPurchases.Add(this);
			}
		}
		else if (!sObjectsPickedUpInBuildBuy.ContainsKey(this))
		{
			sObjectsPickedUpInBuildBuy.Add(this, this);
		}
		TriggerSetObjectBonus(SetObjectHelper.AddRemove.Remove);
	}

	public virtual void OnHandToolPickup(ePickupTypeHandTool pickupType)
	{
		if ((pickupType == ePickupTypeHandTool.kPickupTypeCreated || pickupType == ePickupTypeHandTool.kPickupTypeCreatedDuplicate) && (RoomTypeFlags & 0x800) == 0)
		{
			ComeAndSeeComponent.AddComeAndSeeComponent(this, ComeAndSeeType.AddedFromCatalog);
		}
	}

	public void OnHandToolChildUnslottedBase(IGameObject objectRemovedFromSlot, Slot slot)
	{
		OnHandToolChildUnslotted(objectRemovedFromSlot, slot);
	}

	public virtual void OnHandToolChildUnslotted(IGameObject objectRemovedFromSlot, Slot slot)
	{
	}

	public void OnHandToolUnslottedBase(IGameObject objectSlottedInto, Slot slot)
	{
		OnHandToolUnslotted(objectSlottedInto, slot);
	}

	public virtual void OnHandToolUnslotted(IGameObject objectSlottedInto, Slot slot)
	{
	}

	public void OnHandToolPlacementBase()
	{
		PortalComponent?.OnHandToolPlacement();
		Sims3.SimIFace.Objects.EnableDropShadow(base.ObjectId, bEnable: true);
		if (SculptureComponent != null)
		{
			EventTracker.SendEvent(EventTypeId.kPlacedSculpture, Sim.ActiveActor, this);
		}
		if (this is IReduceBills)
		{
			string key = "BillTns" + GetType().FullName;
			if (DeviceConfig.GetProperty(key, 0) == 0)
			{
				DeviceConfig.SetProperty(key, 1);
				DeviceConfig.SaveOptions();
				IReduceBills reduceBills = this as IReduceBills;
				StyledNotification.Format format = new StyledNotification.Format(reduceBills.TnsTextWhenPlaced(), base.ObjectId, StyledNotification.NotificationStyle.kGameMessagePositive);
				StyledNotification.Show(format);
			}
		}
		OnHandToolPlacement();
		if (LotManager.sIsBuildBuyModeOn && GameStates.PrevInWorldStateId != InWorldState.SubState.EditTown)
		{
			TriggerSetObjectBonus(SetObjectHelper.AddRemove.Add);
		}
		if (GameUtils.IsInstalled(ProductVersion.EP10) && LotManager.sIsBuildBuyModeOn && LotCurrent.IsControllable && LotCurrent.ResortManager != null && HasFlags(FlagField.JustPurchased))
		{
			SetFlags(FlagField.JustPurchased, add: false);
			LotCurrent.ResortManager.CalculateObjectFeedback(this);
		}
	}

	public virtual void OnHandToolPlacement()
	{
	}

	public void OnHandToolPlacementOnTerrainBase()
	{
		OnHandToolPlacementOnTerrain();
		OnHandToolPlacementBase();
	}

	public virtual void OnHandToolPlacementOnTerrain()
	{
	}

	public void OnHandToolChildSlottedBase(IGameObject objectPlacedInSlot, Slot slot)
	{
		OnHandToolChildSlotted(objectPlacedInSlot, slot);
	}

	public virtual void OnHandToolChildSlotted(IGameObject objectPlacedInSlot, Slot slot)
	{
	}

	public void OnHandToolPlacementInSlotBase(IGameObject objectSlottedInto, Slot slot)
	{
		OnHandToolPlacementInSlot(objectSlottedInto, slot);
		OnHandToolPlacementBase();
	}

	public virtual void OnHandToolPlacementInSlot(IGameObject objectSlottedInto, Slot slot)
	{
	}

	public void OnHandToolUndoPlacedFailedBase()
	{
		OnHandToolUndoPlacedFailed();
	}

	public virtual void OnHandToolUndoPlacedFailed()
	{
	}

	public void OnHandToolMovementInSlotBase(IGameObject objectPlacedInSlot, Slot slot)
	{
		OnHandToolMovementInSlot(objectPlacedInSlot, slot);
		objectPlacedInSlot.OnHandToolMovementBase();
		if (objectPlacedInSlot.Parent != null)
		{
			sPreviousHandToolMovementParent = objectPlacedInSlot.Parent;
			sPreviousHandToolMovementSlot = slot;
		}
	}

	public virtual void OnHandToolMovementInSlot(IGameObject objectPlacedInSlot, Slot slot)
	{
	}

	public void OnHandToolMovementFromSlotBase(IGameObject objectRemovedFromSlot, Slot slot)
	{
		OnHandToolMovementFromSlot(objectRemovedFromSlot, slot);
	}

	public virtual void OnHandToolMovementFromSlot(IGameObject objectRemovedFromSlot, Slot slot)
	{
	}

	public void OnHandToolHiddenBase()
	{
		OnHandToolHidden();
	}

	public virtual void OnHandToolHidden()
	{
	}

	public void OnHandToolRotatedBase()
	{
		OnHandToolRotated();
	}

	public virtual void OnHandToolRotated()
	{
	}

	public void OnHandToolPlacementValidityChangedBase(uint valid)
	{
		OnHandToolPlacementValidityChanged(valid);
	}

	public virtual void OnHandToolPlacementValidityChanged(uint valid)
	{
	}

	public void OnHandToolPlacementModeChangedBase(HandToolPlacementMode mode)
	{
		OnHandToolPlacementModeChanged(mode);
	}

	public virtual void OnHandToolPlacementModeChanged(HandToolPlacementMode mode)
	{
	}

	public bool DoesObjectHaveBuildBuyInteractionsBase()
	{
		return HasAnyBuildBuyInteractions();
	}

	public void ShowBuildBuyInteractionsBase()
	{
		ScenePickArgs previousMouseUpPickArgs = UIManager.GetSceneWindow().GetPreviousMouseUpPickArgs();
		OnPick(previousMouseUpPickArgs.mMouseEvent, previousMouseUpPickArgs.AsGameObjectHit());
	}

	public void OnHandToolDragDropBase()
	{
		if (HandToolAllowDragDropBase())
		{
			if (Inventory != null)
			{
				LiveDragHelperModel.Singleton.RequestAddHandToolObjectToInventory(this);
			}
			else
			{
				OnHandToolDragDrop();
			}
		}
	}

	public virtual void OnHandToolDragDrop()
	{
	}

	public void OnHandToolDeletedBase()
	{
		OnHandToolDeleted();
	}

	public virtual void OnHandToolDeleted()
	{
	}

	public virtual void OnWallsChanged()
	{
	}

	public void SellBase()
	{
		SellBase(Value);
	}

	public void SellBase(int value)
	{
		NotifySellBase(value);
		Sim activeActor = Sim.ActiveActor;
		if (activeActor != null && activeActor.Household != null && CanBeSold())
		{
			activeActor.Household.ModifyFamilyFunds(value);
			Simulator.AddObject(new OneShotFunction(Destroy));
		}
	}

	public static void SellAllItems(List<IGameObject> items)
	{
		int num = 0;
		while (items.Count > 0)
		{
			IGameObject gameObject = items[0];
			items.RemoveAt(0);
			if (gameObject.CanBeSoldBase())
			{
				num += gameObject.Value;
				gameObject.Destroy();
			}
		}
		Sim activeActor = Sim.ActiveActor;
		if (activeActor != null && activeActor.Household != null)
		{
			activeActor.Household.ModifyFamilyFunds(num);
		}
	}

	public static void SellAllItems(List<ObjectGuid> items)
	{
		int num = 0;
		while (items.Count > 0)
		{
			IGameObject gameObject = items[0].ObjectFromId<IGameObject>();
			items.RemoveAt(0);
			if (gameObject != null && gameObject.CanBeSoldBase())
			{
				num += gameObject.Value;
				gameObject.Destroy();
			}
		}
		Sim activeActor = Sim.ActiveActor;
		if (activeActor != null && activeActor.Household != null)
		{
			activeActor.Household.ModifyFamilyFunds(num);
		}
	}

	public void NotifySellBase()
	{
		NotifySellBase(Sim.ActiveActor, Value);
	}

	public void NotifySellBase(int value)
	{
		NotifySellBase(Sim.ActiveActor, value);
	}

	public void NotifySellBase(Sim seller, int value)
	{
		SoldFor(value);
		if (seller == null || seller.Household == null || !CanBeSold())
		{
			return;
		}
		if (HasFlags(FlagField.WasHarvested))
		{
			seller.SkillManager.GetSkill<Gardening>(SkillNames.Gardening)?.HarvestableSold(value);
			foreach (Sim sim in seller.Household.Sims)
			{
				sim.SkillManager.GetSkill<Gardening>(SkillNames.Gardening)?.UpdateXpForEarningMoney(value);
			}
		}
		if (this is INectarBottle)
		{
			seller.SkillManager.GetSkill<NectarSkill>(SkillNames.Nectar)?.SellNectarBottle(value);
			foreach (Sim sim2 in seller.Household.Sims)
			{
				sim2.SkillManager.GetSkill<NectarSkill>(SkillNames.Nectar)?.UpdateXpForEarningMoney(value);
			}
		}
		if (this is IInvention)
		{
			IInvention invention = this as IInvention;
			SimDescription inventor = invention.Inventor;
			if (inventor != null && inventor.IsValid)
			{
				inventor.SkillManager.GetSkill<InventingSkill>(SkillNames.Inventing)?.UpdateXpForEarningMoney(value);
			}
		}
		if (this is IScubaCollectible)
		{
			ScubaDivingSkill scubaDivingSkill = (ScubaDivingSkill)seller.SkillManager.AddElement(SkillNames.ScubaDiving);
			if (scubaDivingSkill != null)
			{
				scubaDivingSkill.SimoleonsFromSellingCollectibles += value;
				scubaDivingSkill.UpdateXpForEarningMoney(value);
			}
		}
		SendObjectSoldEvent(seller, value);
	}

	public void SendObjectSoldEvent(Sim seller)
	{
		SendObjectSoldEvent(seller, Value);
	}

	public void SendObjectSoldEvent(Sim seller, float valueUsed)
	{
		EventTracker.SendEvent(EventTypeId.kSoldObject, seller, this);
		if (Ingredient.IsFruitOrVegetable(this, null))
		{
			EventTracker.SendEvent(new SoldHarvestablesEvent(seller, valueUsed));
		}
	}

	private int GetTotalStackHeight()
	{
		return GetParentDepth() + 1 + GetChildHeight();
	}

	private int GetParentDepth()
	{
		GameObject gameObject = (GameObject)Parent;
		if (gameObject == null)
		{
			return 0;
		}
		return 1 + gameObject.GetParentDepth();
	}

	private int GetChildHeight()
	{
		int num = 0;
		Slot[] containmentSlotNames = Slots.GetContainmentSlotNames(base.ObjectId);
		Slot[] array = containmentSlotNames;
		foreach (Slot slotName in array)
		{
			GameObject gameObject = (GameObject)GetContainedObject(slotName);
			if (gameObject != null)
			{
				int num2 = 1 + gameObject.GetChildHeight();
				if (num2 > num)
				{
					num = num2;
				}
			}
		}
		return num;
	}

	public void OnFootprintChanged(uint footprintNameHash, bool enabled)
	{
		if (OnFootprintChangedCallback != null)
		{
			OnFootprintChangedCallback(this, footprintNameHash, enabled);
		}
	}

	private void TriggerSetObjectBonus(SetObjectHelper.AddRemove addRemoveOption)
	{
		if (!(this is ISetObject setObject))
		{
			return;
		}
		Lot lotCurrent = LotCurrent;
		int roomId = RoomId;
		uint setObjectID = setObject.SetObjectID;
		uint iD = setObject.ID;
		bool flag = false;
		if (SetObjectHelper.IsSetComplete(setObjectID, iD, SetObjectHelper.LocationType.Lot, lotCurrent, roomId))
		{
			flag = true;
			foreach (Sim item in lotCurrent.GetObjectsInRoom<Sim>(roomId))
			{
				item.ActivateSetObjectBonusesOnPlacement(SetObjectHelper.LocationType.Room, setObjectID, addRemoveOption);
			}
		}
		if (SetObjectHelper.IsSetComplete(setObjectID, iD, SetObjectHelper.LocationType.Room, lotCurrent, roomId))
		{
			flag = true;
			foreach (Sim sim in lotCurrent.GetSims())
			{
				sim.ActivateSetObjectBonusesOnPlacement(SetObjectHelper.LocationType.Lot, setObjectID, addRemoveOption);
			}
		}
		if (!flag)
		{
			return;
		}
		Household activeHousehold = Household.ActiveHousehold;
		if (activeHousehold == null || (LotCurrent.LotType != LotType.Commercial && LotCurrent != activeHousehold.LotHome))
		{
			return;
		}
		uint lifetimeHappynesForSet = SetObjectHelper.GetLifetimeHappynesForSet(setObjectID);
		if (lifetimeHappynesForSet == 0)
		{
			return;
		}
		foreach (Sim allActor in activeHousehold.AllActors)
		{
			allActor.SimDescription.IncrementLifetimeHappiness(lifetimeHappynesForSet);
		}
	}

	public void AlarmWillYield(AlarmHandle handle)
	{
		if (mLotCurrent == null || this is Sim)
		{
			AlarmManager.Global.AlarmWillYield(handle);
		}
		else if (mLotCurrent != null && mLotCurrent.AlarmManager != null)
		{
			mLotCurrent.AlarmManager.AlarmWillYield(handle);
		}
	}

	public AlarmHandle AddAlarm(float time, TimeUnit unit, AlarmTimerCallback callback, string name, AlarmType alarmType)
	{
		if (mLotCurrent == null || this is Sim)
		{
			return AlarmManager.Global.AddAlarm(time, unit, callback, name, alarmType, this);
		}
		if (mLotCurrent != null && mLotCurrent.AlarmManager != null)
		{
			return mLotCurrent.AlarmManager.AddAlarm(time, unit, callback, name, alarmType, this);
		}
		return AlarmHandle.kInvalidHandle;
	}

	public AlarmHandle AddAlarmRepeating(float repeatLength, TimeUnit repeatUnit, AlarmTimerCallback callback, string name, AlarmType alarmType)
	{
		return AddAlarmRepeating(repeatLength, repeatUnit, callback, repeatLength, repeatUnit, name, alarmType);
	}

	public AlarmHandle AddAlarmRepeating(float time, TimeUnit unit, AlarmTimerCallback callback, float repeatLength, TimeUnit repeatUnit, string name, AlarmType alarmType)
	{
		if (mLotCurrent == null || this is Sim)
		{
			return AlarmManager.Global.AddAlarmRepeating(time, unit, callback, repeatLength, repeatUnit, name, alarmType, this);
		}
		if (mLotCurrent != null && mLotCurrent.AlarmManager != null)
		{
			return mLotCurrent.AlarmManager.AddAlarmRepeating(time, unit, callback, repeatLength, repeatUnit, name, alarmType, this);
		}
		return AlarmHandle.kInvalidHandle;
	}

	public AlarmHandle AddAlarmDay(float hourOfDay, DaysOfTheWeek daysToTrigger, AlarmTimerCallback callback, string name, AlarmType alarmType)
	{
		if (mLotCurrent == null || this is Sim)
		{
			return AlarmManager.Global.AddAlarmDay(hourOfDay, daysToTrigger, callback, name, alarmType, this);
		}
		if (mLotCurrent != null && mLotCurrent.AlarmManager != null)
		{
			return mLotCurrent.AlarmManager.AddAlarmDay(hourOfDay, daysToTrigger, callback, name, alarmType, this);
		}
		return AlarmHandle.kInvalidHandle;
	}

	public void AddOrResetAlarm(ref AlarmHandle handle, float time, TimeUnit timeUnit, AlarmTimerCallback callback, string alarmName, AlarmType alarmType)
	{
		if (handle != AlarmHandle.kInvalidHandle)
		{
			SetNewAlarmTime(handle, time, timeUnit);
		}
		else
		{
			handle = AddAlarm(time, timeUnit, callback, alarmName, alarmType);
		}
	}

	public void RemoveAlarm(AlarmHandle handle)
	{
		if (this is Sim)
		{
			AlarmManager.Global.RemoveAlarm(handle);
		}
		else if (mLotCurrent != null && mLotCurrent.AlarmManager != null)
		{
			mLotCurrent.AlarmManager.RemoveAlarm(handle);
		}
	}

	public float GetTimeLeft(AlarmHandle handle, TimeUnit unit)
	{
		if (this is Sim)
		{
			return AlarmManager.Global.GetTimeLeft(handle, unit);
		}
		if (mLotCurrent != null && mLotCurrent.AlarmManager != null)
		{
			return mLotCurrent.AlarmManager.GetTimeLeft(handle, unit);
		}
		return 0f;
	}

	public void UpdateAlarmTime(AlarmHandle handle, float timeDelta, TimeUnit unit)
	{
		if (this is Sim)
		{
			AlarmManager.Global.UpdateAlarmTime(handle, timeDelta, unit);
		}
		else if (mLotCurrent != null && mLotCurrent.AlarmManager != null)
		{
			mLotCurrent.AlarmManager.UpdateAlarmTime(handle, timeDelta, unit);
		}
	}

	public void SetNewAlarmTime(AlarmHandle handle, float newTime, TimeUnit unit)
	{
		if (this is Sim)
		{
			AlarmManager.Global.SetNewAlarmTime(handle, newTime, unit);
		}
		else if (mLotCurrent != null && mLotCurrent.AlarmManager != null)
		{
			mLotCurrent.AlarmManager.SetNewAlarmTime(handle, newTime, unit);
		}
	}

	public bool SetAlarmType(AlarmHandle handle, AlarmType type)
	{
		if (this is Sim)
		{
			return AlarmManager.Global.SetAlarmType(handle, type);
		}
		if (mLotCurrent != null && mLotCurrent.AlarmManager != null)
		{
			return mLotCurrent.AlarmManager.SetAlarmType(handle, type);
		}
		return false;
	}

	public void SetGeometryState(string state)
	{
		World.ObjectSetGeometryVisibilityState(base.ObjectId, state);
	}

	public virtual bool IsLiveDraggingEnabled()
	{
		return World.IsLiveDraggingEnabled(base.ObjectId);
	}

	public bool StaysAfterEvict()
	{
		return World.StaysAfterEvict(base.ObjectId);
	}

	public float GetBlockingScore()
	{
		if (mLastBlocked == 0)
		{
			return 1f;
		}
		long num = SimClock.ConvertToTicks(kBlockingTimeToLowerScore, TimeUnit.Minutes);
		long num2 = SimClock.CurrentTicks - mLastBlocked;
		if (num2 < num)
		{
			return (float)num2 / (float)num;
		}
		return 1f;
	}

	public void UpdateBlockTime()
	{
		mLastBlocked = SimClock.CurrentTicks;
	}

	public void ClearBlockTime()
	{
		mLastBlocked = 0L;
	}

	public virtual string BrokenTopic()
	{
		return null;
	}

	public virtual string DirtyTopic()
	{
		return null;
	}

	public virtual bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
	{
		List<uint> list = new List<uint>();
		if (mObjComponents != null)
		{
			foreach (ObjectComponent mObjComponent in mObjComponents)
			{
				if (mObjComponent is DynamicObjectComponent)
				{
					uint idByType = DynamicObjectComponent.GetIdByType(mObjComponent.GetType());
					if (idByType != 0)
					{
						list.Add(idByType);
					}
				}
				mObjComponent.ExportContent(resKeyTable, objIdTable, writer);
			}
		}
		writer.WriteUint32(128718515u, list.ToArray());
		if (mPurchasedPrice != -1)
		{
			writer.WriteInt32(111236097u, mPurchasedPrice);
		}
		writer.WriteInt32(111236096u, mValueModifier);
		writer.WriteUint16(122466359u, (ushort)mFlags);
		return true;
	}

	public virtual bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		bool result = true;
		reader.ReadUint32(128718515u, out var values);
		for (int i = 0; i < values.Length; i++)
		{
			Type typeById = DynamicObjectComponent.GetTypeById(values[i]);
			if (typeById != null)
			{
				AddComponentInternal(typeById, false);
			}
		}
		if (mObjComponents != null)
		{
			int num = 0;
			while (num < mObjComponents.Count)
			{
				ObjectComponent objectComponent = mObjComponents[num];
				if (!objectComponent.ImportContent(resKeyTable, objIdTable, reader))
				{
					if (objectComponent is DynamicObjectComponent)
					{
						RemoveComponentInternal(objectComponent.GetType());
						if (mObjComponents == null)
						{
							break;
						}
						continue;
					}
					result = false;
				}
				num++;
			}
		}
		reader.ReadInt32(111236097u, out mPurchasedPrice, -1);
		reader.ReadInt32(111236096u, out mValueModifier, int.MinValue);
		if (mValueModifier == int.MinValue)
		{
			InitialDepreciation();
		}
		reader.ReadUint16(122466359u, out var value, 12);
		if ((value & 4) == 0)
		{
			RemoveFromWorld();
		}
		mFlags = (FlagField)value;
		SetOwnerLot(LotCurrent);
		return result;
	}

	public static void AudioEventQualityModifier(ulong objectId, ref string name, out int quality)
	{
		quality = 0;
		name = name + "_" + quality;
	}

	public static bool AudioEventMaterialModifier(ulong objectId, ref string name)
	{
		ISurface surface = new ObjectGuid(objectId).ObjectFromId<ISurface>();
		if (surface != null)
		{
			SurfaceTypes soundMaterial = surface.GetSoundMaterial(0u);
			if (soundMaterial == SurfaceTypes.unknown)
			{
				return false;
			}
			name = name + "_" + soundMaterial;
			return true;
		}
		return false;
	}

	internal static GameObject GetObjectForCommonInteraction(Vector3 vector3, GetObjectForCommonInteractionAdditionalTest additionalTest)
	{
		GameObject[] objects = Queries.GetObjects<GameObject>(vector3, kRadiusForCommonInteractionObjects);
		return GetObjectForCommonInteraction(objects, additionalTest);
	}

	internal static GameObject GetObjectForCommonInteraction(GameObject[] objects, GetObjectForCommonInteractionAdditionalTest additionalTest)
	{
		int num = objects.Length;
		List<int> list = new List<int>(num);
		for (int i = 0; i < num; i++)
		{
			GameObject gameObject = objects[i];
			if (gameObject.UsableByCommonInteractions && gameObject.HasFlags(FlagField.InWorld) && !gameObject.CheckObjectPlacement(UserToolUtils.BuildBuyProductType.Ceiling) && !gameObject.CheckObjectPlacement(UserToolUtils.BuildBuyProductType.Wall) && (additionalTest == null || additionalTest(gameObject)))
			{
				list.Add(i);
			}
		}
		if (list.Count == 0)
		{
			return null;
		}
		int randomObjectFromList = RandomUtil.GetRandomObjectFromList(list);
		return objects[randomObjectFromList];
	}

	public void ObjectStateChanged()
	{
		ObjectStateChanged(cancelPostures: false);
	}

	public void ObjectStateChanged(bool cancelPostures)
	{
		foreach (Sim mReference in mReferenceList)
		{
			if (!mActorsUsingMe.Contains(mReference))
			{
				InteractionInstance currentInteraction = mReference.CurrentInteraction;
				if (currentInteraction != null && currentInteraction.Target == this)
				{
					mReference.AddExitReason(ExitReason.ObjectStateChanged);
				}
			}
		}
		if (cancelPostures)
		{
			foreach (Sim item in mActorsUsingMe)
			{
				if (item.Posture != null && item.Posture.Container == this)
				{
					item.Posture.CancelPosture(item);
				}
			}
		}
		if (mRoutingReferenceList != null)
		{
			foreach (Sim mRoutingReference in mRoutingReferenceList)
			{
				if (!mActorsUsingMe.Contains(mRoutingReference))
				{
					mRoutingReference.AddExitReason(ExitReason.ObjectStateChanged);
				}
			}
		}
		EventTracker.SendEvent(EventTypeId.kObjectStateChanged, null, this);
	}

	public bool IsObjectValidSubjectForHouseholdDnP(Household h)
	{
		if (LotCurrent == h.LotHome)
		{
			return true;
		}
		foreach (Sim allActor in h.AllActors)
		{
			if (allActor.GetObjectInLeftHand() == this || allActor.GetObjectInRightHand() == this)
			{
				return true;
			}
			if (InInventory && allActor.Inventory != null && allActor.Inventory.Contains(this))
			{
				return true;
			}
		}
		if (InInventory)
		{
			if (h.SharedFamilyInventory != null && h.SharedFamilyInventory.Inventory != null && h.SharedFamilyInventory.Inventory.Contains(this))
			{
				return true;
			}
			if (h.SharedFridgeInventory != null && h.SharedFridgeInventory.Inventory != null && h.SharedFridgeInventory.Inventory.Contains(this))
			{
				return true;
			}
		}
		return false;
	}

	public bool IsThisObjectOfSameType(IGameObject obj, object customData)
	{
		if (obj.GetType() == GetType())
		{
			return true;
		}
		return false;
	}

	public virtual InteractionDefinition GetTurnOffInteraction()
	{
		return null;
	}

	public Route CreateRoute()
	{
		return RoutingComponent?.CreateRoute();
	}

	public virtual bool DoRoute(Route r)
	{
		return RoutingComponent?.DoRoute(r) ?? false;
	}

	private bool ValidRoamingPathPoint(Vector3 pt)
	{
		ulong lotIdOfPt;
		return ValidRoamingPathPoint(pt, out lotIdOfPt);
	}

	private bool ValidRoamingPathPoint(Vector3 pt, out ulong lotIdOfPt)
	{
		return ValidRoamingPathPoint(pt, out lotIdOfPt, isBoat: false);
	}

	private bool ValidRoamingPathPoint(Vector3 pt, out ulong lotIdOfPt, bool isBoat)
	{
		LotLocation location = default(LotLocation);
		lotIdOfPt = World.GetLotLocation(pt, ref location);
		bool flag = false;
		if (lotIdOfPt == 0)
		{
			lotIdOfPt = ulong.MaxValue;
		}
		else
		{
			Lot lot = LotManager.GetLot(lotIdOfPt);
			if (lot != null && lot.IsHouseboatLot())
			{
				flag = true;
			}
		}
		Rect terrainExtents = World.GetTerrainExtents();
		float x = terrainExtents.TopLeft.x;
		float y = terrainExtents.TopLeft.y;
		float x2 = terrainExtents.BottomRight.x;
		float y2 = terrainExtents.BottomRight.y;
		if (!flag && (pt.x < x || pt.x > x2 || pt.z < y || pt.z > y2))
		{
			return false;
		}
		TerrainType terrainType = World.GetTerrainType(pt);
		if (lotIdOfPt != LotCurrent.LotId)
		{
			return false;
		}
		if (isBoat)
		{
			if (terrainType != TerrainType.LotPond && terrainType != TerrainType.WorldPond && terrainType != TerrainType.WorldSea)
			{
				return false;
			}
		}
		else if (terrainType == TerrainType.LotPool || terrainType == TerrainType.LotPond || terrainType == TerrainType.WorldPond || terrainType == TerrainType.WorldSea)
		{
			return false;
		}
		return true;
	}

	public Route CreateRoamingBoatPath(RunAroundPathLengthTuning tuning, int[] validRooms, ulong routeOptionAddFlags, ulong routeOption2AddFlags, Vector3 startPosition, Vector3 startForward)
	{
		Route route = null;
		int num = 0;
		bool flag = false;
		Vector3 vector = startForward;
		while (!flag && num < 4)
		{
			route = CreateRoamingPath(tuning, validRooms, routeOptionAddFlags, routeOption2AddFlags, startPosition, Vector3.Invalid, vector, Vector3.Invalid);
			flag = route.PlanResult.Succeeded();
			if (!flag)
			{
				vector = MathHelpers.RotateVectorNinetyDegrees(vector, isClockwise: true);
				num++;
			}
		}
		return route;
	}

	public Route CreateRoamingPath(RunAroundPathLengthTuning tuning, int[] validRooms, ulong routeOptionAddFlags, ulong routeOption2AddFlags, Vector3 startPosition, Vector3 endPosition, Vector3 startDir, Vector3 endDir)
	{
		Route route = CreateRoamingPathInternal(tuning, validRooms, routeOptionAddFlags, routeOption2AddFlags, startPosition, endPosition, startDir, endDir);
		route?.SubdividePathsWithSelfIntersections();
		return route;
	}

	private Route CreateRoamingPathInternal(RunAroundPathLengthTuning tuning, int[] validRooms, ulong routeOptionAddFlags, ulong routeOption2AddFlags, Vector3 startPosition, Vector3 endPosition, Vector3 startDir, Vector3 endDir)
	{
		float fTotalLengthTarget = tuning.fTotalLengthTarget;
		float fSubPathDirectionChangeConeAngleDegrees = tuning.fSubPathDirectionChangeConeAngleDegrees;
		tuning.GetValidatedSubPathLengths(out var subPathLengthMin, out var subPathLengthMax);
		bool flag = (routeOption2AddFlags & 2) != 0;
		Route r = null;
		int num = 0;
		int num2 = 0;
		bool flag2 = true;
		bool flag3 = (routeOption2AddFlags & 0x20) != 0;
		int num3 = (flag ? 40 : 20);
		while ((r == null || r.GetDistanceRemaining() < fTotalLengthTarget) && num < num3 && num2 < 10)
		{
			Route route = CreateSubPath(validRooms, routeOptionAddFlags, routeOption2AddFlags);
			Vector3 outPosition = Vector3.Zero;
			Vector3 outDirection = Vector3.Zero;
			if (r == null)
			{
				outPosition = startPosition;
				outDirection = startDir;
			}
			else
			{
				uint numPaths = r.GetNumPaths();
				r.GetPathEndPoint(numPaths - 1, ref outPosition);
				r.GetPathEndDirection(numPaths - 1, ref outDirection);
				flag2 = false;
			}
			outDirection.Normalize();
			Vector3 pt = outPosition + outDirection * subPathLengthMax;
			if ((!flag || subPathLengthMax <= 50f) && !ValidRoamingPathPoint(pt, out var lotIdOfPt, flag))
			{
				bool flag4 = false;
				if (!((lotIdOfPt == LotCurrent.LotId || LotCurrent.LotId == ulong.MaxValue) ? SameLotOrWorldLotForwardVectorAdjustment(outPosition, subPathLengthMax, ref outDirection) : OnLotToOffLotForwardVectorAdjustment(outPosition, subPathLengthMax, ref outDirection)))
				{
					r?.ClearPaths();
					r = null;
					break;
				}
			}
			RadialRangeDestination radialRangeDestination = new RadialRangeDestination();
			radialRangeDestination.ScoreFunctionWeights[6] = 0.1f;
			radialRangeDestination.mCenterPoint = outPosition;
			radialRangeDestination.mfMinRadius = subPathLengthMin;
			radialRangeDestination.mfMaxRadius = subPathLengthMax;
			radialRangeDestination.mConeVector = ((flag3 && flag2) ? startDir : outDirection);
			if (flag3 && flag2)
			{
				radialRangeDestination.mfConeAngle = MathUtils.Degree2Radian(fSubPathDirectionChangeConeAngleDegrees / 3f);
			}
			else
			{
				radialRangeDestination.mfConeAngle = MathUtils.Degree2Radian(fSubPathDirectionChangeConeAngleDegrees);
			}
			route.AddDestination(radialRangeDestination);
			route.PlanFromPoint(outPosition);
			if (route.PlanResult.Succeeded())
			{
				if (flag)
				{
					num2 = 0;
				}
				if (r == null)
				{
					r = route;
				}
				else
				{
					uint numPaths2 = r.GetNumPaths();
					r.InsertRouteSubPathsAtIndex(numPaths2, route);
					route.ClearPaths();
				}
			}
			else
			{
				num2++;
			}
			num++;
		}
		RunAroundPathPostProcessing(ref r, considerValidRooms: true, validRooms, endPosition, endDir, bSmoothen: true, ObjectGuid.InvalidObjectGuid, routeOptionAddFlags, routeOption2AddFlags);
		return r;
	}

	private bool OnLotToOffLotForwardVectorAdjustment(Vector3 vStartPt, float subPathLengthMax, ref Vector3 vConeDir)
	{
		Vector3 point = vStartPt + vConeDir * subPathLengthMax;
		LotCurrent.GetClosestPointOnLotBoundary(point, out var _, out var lotEdgeNormal);
		vConeDir = Vector3.Reflect(-vConeDir, -lotEdgeNormal);
		Vector3 pt = vStartPt + vConeDir * subPathLengthMax;
		if (!ValidRoamingPathPoint(pt))
		{
			Vector3 position = LotCurrent.Position;
			vConeDir = position - vStartPt;
			vConeDir.Normalize();
			pt = vStartPt + vConeDir * subPathLengthMax;
			if (!ValidRoamingPathPoint(pt))
			{
				return false;
			}
		}
		return true;
	}

	private bool SameLotOrWorldLotForwardVectorAdjustment(Vector3 vStartPt, float subPathLengthMax, ref Vector3 vConeDir)
	{
		vConeDir = -vConeDir;
		Vector3 pt = vStartPt + vConeDir * subPathLengthMax;
		return ValidRoamingPathPoint(pt);
	}

	public Route CreateCircularPath(RunAroundPathLengthTuning tuning, int[] validRooms, ulong routeOptionAddFlags, ulong routeOption2AddFlags, Vector3 startPosition, Vector3 startDirection, Vector3 endPosition, Vector3 endDir, int nLoops, float minDepth, bool bForceSmoothen)
	{
		return CreateCircularPath(tuning, validRooms, routeOptionAddFlags, routeOption2AddFlags, startPosition, startDirection, endPosition, endDir, nLoops, minDepth, bForceSmoothen, counterClockwise: true);
	}

	public Route CreateCircularPath(RunAroundPathLengthTuning tuning, int[] validRooms, ulong routeOptionAddFlags, ulong routeOption2AddFlags, Vector3 startPosition, Vector3 startDirection, Vector3 endPosition, Vector3 endDir, int nLoops, float minDepth, bool bForceSmoothen, bool counterClockwise)
	{
		_ = tuning.fTotalLengthTarget;
		_ = tuning.fSubPathDirectionChangeConeAngleDegrees;
		tuning.GetValidatedSubPathLengths(out var subPathLengthMin, out var subPathLengthMax);
		float num = 180f - tuning.fSubPathDirectionChangeConeAngleDegrees;
		float num2 = (subPathLengthMin + subPathLengthMax) / 2f;
		float num3 = num2 * 360f / ((float)Math.PI * 2f * num);
		int num4 = 8;
		if (tuning.fSubPathDirectionChangeConeAngleDegrees > 0f)
		{
			num4 = (int)(360f / num);
		}
		Vector3 vector = startPosition;
		float num5 = 0f;
		if (startDirection != Vector3.Invalid)
		{
			startDirection.Normalize();
			num5 = MathUtils.Radian2Degree((float)Math.Atan2(0.0 - (double)startDirection.z, startDirection.x));
		}
		else
		{
			switch (RandomUtil.GetInt(3))
			{
			case 0:
				vector = startPosition - Vector3.UnitX * num3;
				num5 = 0f;
				break;
			case 1:
				vector = startPosition + Vector3.UnitZ * num3;
				num5 = 90f;
				break;
			case 2:
				vector = startPosition + Vector3.UnitX * num3;
				num5 = 180f;
				break;
			case 3:
				vector = startPosition - Vector3.UnitZ * num3;
				num5 = 270f;
				break;
			}
		}
		List<Vector3> list = new List<Vector3>();
		for (int i = 0; i < num4; i++)
		{
			float num6 = 0f;
			if (counterClockwise)
			{
				num6 = (num * (float)i + num5) % 360f;
			}
			else
			{
				num6 = num5 - num * (float)i;
				if (num6 < 360f)
				{
					num6 += 360f;
				}
			}
			Vector3 zero = Vector3.Zero;
			float num7 = MathUtils.Degree2Radian(num6);
			zero += Vector3.UnitX * (float)Math.Cos(num7);
			zero += -Vector3.UnitZ * (float)Math.Sin(num7);
			Vector3 item = zero * num3 + vector;
			list.Add(item);
		}
		if (list.Count == 0)
		{
			return null;
		}
		bool flag = (routeOption2AddFlags & 1) != 0;
		bool flag2 = (routeOption2AddFlags & 4) != 0;
		Route r = null;
		Vector3 outPosition = list[0];
		for (int j = 1; j < num4; j++)
		{
			Vector3 vector2 = list[j];
			LotLocation location = default(LotLocation);
			World.GetLotLocation(vector2, ref location);
			if (World.HasPool(LotCurrent.LotId, location))
			{
				continue;
			}
			if (flag || flag2)
			{
				bool flag3 = true;
				if (flag)
				{
					float terrainHeight = World.GetTerrainHeight(vector2.x, vector2.z, considerBridges: false);
					float num8 = World.GetSeaLevel() - terrainHeight;
					if (num8 < minDepth || num8 < 0f)
					{
						flag3 = false;
					}
				}
				if (flag2)
				{
					TerrainTypes terrainSurfaceType = World.GetTerrainSurfaceType(vector2);
					if (terrainSurfaceType != TerrainTypes.Water_Deep && terrainSurfaceType != TerrainTypes.Water_PondOrPool)
					{
						flag3 = false;
					}
				}
				if (!flag3)
				{
					continue;
				}
			}
			RadialRangeDestination radialRangeDestination = new RadialRangeDestination();
			radialRangeDestination.ScoreFunctionWeights[2] = 1f;
			radialRangeDestination.mCenterPoint = vector2;
			radialRangeDestination.mfMinRadius = 0f;
			radialRangeDestination.mfMaxRadius = kMaxDeviationFromCircle;
			radialRangeDestination.mfConeAngle = 360f;
			Route route = CreateSubPath(validRooms, routeOptionAddFlags, routeOption2AddFlags);
			route.AddDestination(radialRangeDestination);
			route.PlanFromPoint(outPosition);
			if (route.PlanResult.Succeeded())
			{
				uint num9 = 0u;
				if (r == null)
				{
					r = route;
				}
				else
				{
					num9 = r.GetNumPaths();
					r.InsertRouteSubPathsAtIndex(num9, route);
					route.ClearPaths();
				}
				num9 = r.GetNumPaths();
				r.GetPathEndPoint(num9 - 1, ref outPosition);
			}
			Simulator.Sleep(0u);
		}
		if (r != null && r.PlanResult.Succeeded())
		{
			if (bForceSmoothen && (endPosition - startPosition).LengthSqr() < 0.001f)
			{
				float num10 = num5;
				num10 -= 1f;
				Vector3 zero2 = Vector3.Zero;
				float num11 = MathUtils.Degree2Radian(num10);
				zero2 += Vector3.UnitX * (float)Math.Cos(num11);
				zero2 += -Vector3.UnitZ * (float)Math.Sin(num11);
				endPosition = zero2 * num3 + vector;
			}
			if (!(this is MinorPet) && !bForceSmoothen)
			{
				r.SmoothenSubPathConnections();
			}
			uint numPaths = r.GetNumPaths();
			Vector3 outPosition2 = Vector3.Zero;
			r.GetPathEndPoint(numPaths - 1, ref outPosition2);
			Route route2 = CreateSubPath(validRooms, routeOptionAddFlags, routeOption2AddFlags);
			PointDestination pointDestination = new PointDestination();
			pointDestination.mPoint = endPosition;
			if (endDir != Vector3.Invalid)
			{
				pointDestination.mFacingDirection = endDir;
			}
			route2.AddDestination(pointDestination);
			route2.PlanFromPoint(outPosition2);
			if (route2.PlanResult.Succeeded())
			{
				r.InsertRouteSubPathsAtIndex(numPaths, route2);
				route2.ClearPaths();
				AddCyclesToRoute(ref r, nLoops - 1);
			}
			else
			{
				RoutePlanResult planResult = new RoutePlanResult
				{
					mType = RoutePlanResultType.FailedBecauseNoPathToDestination
				};
				r.PlanResult = planResult;
			}
		}
		if (bForceSmoothen && (r == null || !r.PlanResult.Succeeded()))
		{
			return null;
		}
		bool bSmoothen = this is MinorPet || bForceSmoothen;
		RunAroundPathPostProcessing(ref r, considerValidRooms: true, validRooms, endPosition, endDir, bSmoothen, ObjectGuid.InvalidObjectGuid, routeOptionAddFlags, routeOption2AddFlags);
		return r;
	}

	public Route CreateIceSkatingPath(List<Vector3> targetPoints, ISkatableObject skatingObject, bool looping)
	{
		Route route = CreateSubPath(0uL, 0uL);
		PathType pathType = PathType.SimPath;
		if (skatingObject is SkatableTerrain)
		{
			route.SetOption(Route.RouteOption.EnablePondPlanning, value: true);
			pathType = PathType.FrozenPondPath;
		}
		else
		{
			ObjectGuid objectGuid = skatingObject?.ObjectId ?? ObjectGuid.InvalidObjectGuid;
			if (objectGuid != ObjectGuid.InvalidObjectGuid)
			{
				route.AddObjectToIgnoreForRoute(objectGuid);
			}
		}
		if (targetPoints.Count > 0)
		{
			route.InsertCustomPathAtIndex(0u, targetPoints.ToArray(), looping, bSetRouteDestination: true, pathType);
			route.ReplanAllowed = false;
			RoutePlanResult planResult = route.PlanResult;
			planResult.mType = RoutePlanResultType.Succeeded;
			route.PlanResult = planResult;
		}
		return route;
	}

	public Route CreateGoForARidePath(Sim actor, RunAroundPathLengthTuning tuning, ulong routeOptionAddFlags, Vector3 startPosition, Vector3 endPosition, Vector3 endDir)
	{
		float fTotalLengthTarget = tuning.fTotalLengthTarget;
		float fSubPathDirectionChangeConeAngleDegrees = tuning.fSubPathDirectionChangeConeAngleDegrees;
		tuning.GetValidatedSubPathLengths(out var subPathLengthMin, out var subPathLengthMax);
		Route r = null;
		int num = 0;
		int num2 = 0;
		while ((r == null || r.GetDistanceRemaining() < fTotalLengthTarget) && num < 20 && num2 < 10)
		{
			num++;
			Vector3 outPosition = Vector3.Zero;
			Vector3 outDirection = Vector3.Zero;
			if (r == null)
			{
				outPosition = startPosition;
				outDirection = ForwardVector;
			}
			else
			{
				uint numPaths = r.GetNumPaths();
				r.GetPathEndPoint(numPaths - 1, ref outPosition);
				r.GetPathEndDirection(numPaths - 1, ref outDirection);
			}
			outDirection.Normalize();
			RadialRangeDestination radialRangeDestination = new RadialRangeDestination();
			radialRangeDestination.ScoreFunctionWeights[6] = 1f;
			radialRangeDestination.mCenterPoint = outPosition;
			radialRangeDestination.mfMinRadius = subPathLengthMin;
			radialRangeDestination.mfMaxRadius = subPathLengthMax;
			radialRangeDestination.mConeVector = outDirection;
			radialRangeDestination.mfConeAngle = MathUtils.Degree2Radian(fSubPathDirectionChangeConeAngleDegrees);
			Route route = CreateSubPath(routeOptionAddFlags, 0uL);
			route.AddDestination(radialRangeDestination);
			route.PlanFromPoint(outPosition);
			if (!route.PlanResult.Succeeded())
			{
				num2++;
				continue;
			}
			Vector3 destPoint = route.GetDestPoint();
			Lot lotAtPoint = LotManager.GetLotAtPoint(destPoint);
			if (lotAtPoint != null && lotAtPoint.IsResidentialLot && lotAtPoint != LotManager.GetLotAtPoint(outPosition))
			{
				bool flag = false;
				route = CreateSubPath(routeOptionAddFlags, 0uL);
				if (World.FindPlacesOnRoad(actor.Proxy, new ObjectGuid[0], destPoint, FindPlaceOnRoadOption.HorseLane, 10u, 3f, out var posResults, out var _))
				{
					List<Vector3> list = new List<Vector3>(posResults);
					RandomUtil.RandomizeListOfObjects(list);
					foreach (Vector3 item in list)
					{
						if (route.PlanToPointFromPoint(outPosition, item).Succeeded())
						{
							flag = true;
							break;
						}
					}
				}
				if (!flag)
				{
					num2++;
					continue;
				}
			}
			if (r == null)
			{
				r = route;
				continue;
			}
			uint numPaths2 = r.GetNumPaths();
			r.InsertRouteSubPathsAtIndex(numPaths2, route);
			route.ClearPaths();
		}
		RunAroundPathPostProcessing(ref r, considerValidRooms: false, null, endPosition, endDir, bSmoothen: true, ObjectGuid.InvalidObjectGuid, routeOptionAddFlags, 0uL);
		return r;
	}

	private void RunAroundPathPostProcessing(ref Route r, bool considerValidRooms, int[] validRooms, Vector3 endPosition, Vector3 endDir, bool bSmoothen, ObjectGuid ignoreObject, ulong routeOptionAddFlags, ulong routeOption2AddFlags)
	{
		if (r == null)
		{
			r = CreateRoute();
			RoutePlanResult planResult = new RoutePlanResult
			{
				mType = RoutePlanResultType.FailedBecauseNoPathToDestination
			};
			r.PlanResult = planResult;
		}
		else if (endPosition != Vector3.Invalid)
		{
			uint numPaths = r.GetNumPaths();
			Vector3 outPosition = Vector3.Zero;
			r.GetPathEndPoint(numPaths - 1, ref outPosition);
			Route route = CreateSubPath(routeOptionAddFlags, routeOption2AddFlags, considerValidRooms, validRooms);
			PointDestination pointDestination = new PointDestination();
			pointDestination.mPoint = endPosition;
			if (endDir != Vector3.Invalid)
			{
				pointDestination.mFacingDirection = endDir;
			}
			if (ignoreObject != ObjectGuid.InvalidObjectGuid)
			{
				route.AddObjectToIgnoreForRoute(ignoreObject);
			}
			route.AddDestination(pointDestination);
			route.PlanFromPoint(outPosition);
			if (route.PlanResult.Succeeded())
			{
				r.InsertRouteSubPathsAtIndex(numPaths, route);
				route.ClearPaths();
			}
			else
			{
				RoutePlanResult planResult2 = new RoutePlanResult
				{
					mType = RoutePlanResultType.FailedBecauseNoPathToDestination
				};
				r.PlanResult = planResult2;
			}
		}
		if (r.PlanResult.Succeeded() && bSmoothen)
		{
			r.SmoothenSubPathConnections();
		}
	}

	private void AddCyclesToRoute(ref Route r, int nCycles)
	{
		if (nCycles > 0)
		{
			Route route = r.Clone();
			for (int i = 0; i < nCycles; i++)
			{
				Route route2 = null;
				route2 = ((i != nCycles - 1) ? route.Clone() : route);
				uint numPaths = r.GetNumPaths();
				r.InsertRouteSubPathsAtIndex(numPaths, route2);
				route2.ClearPaths();
			}
		}
	}

	public Route CreateSubPath(ulong routeOptionAddFlags, ulong routeOption2AddFlags)
	{
		return CreateSubPath(routeOptionAddFlags, routeOption2AddFlags, considerValidRooms: false, null);
	}

	public Route CreateSubPath(int[] validRooms, ulong routeOptionAddFlags, ulong routeOption2AddFlags)
	{
		return CreateSubPath(routeOptionAddFlags, routeOption2AddFlags, considerValidRooms: true, validRooms);
	}

	private Route CreateSubPath(ulong routeOptionAddFlags, ulong routeOption2AddFlags, bool considerValidRooms, int[] validRooms)
	{
		Route route = CreateRoute();
		if (route != null)
		{
			route.SetOption(Route.RouteOption.DisableRouteLeadIns, value: true);
			route.SetOption(Route.RouteOption.CheckForFootprintsNearGoals, value: true);
			route.SetOption(Route.RouteOption.DisallowGoalsOnRoads, value: true);
			route.SetOption(Route.RouteOption.AllowGoalsToLeavePlatforms, value: true);
			route.SetOption(Route.RouteOption.ConstrainGoalsToSingleLevel, value: true);
			if (considerValidRooms)
			{
				route.SetValidRooms(LotCurrent.LotId, validRooms);
			}
			while (routeOptionAddFlags != 0)
			{
				ulong num = MathUtils.IsolateLowestBit(routeOptionAddFlags);
				route.SetOption((Route.RouteOption)num, value: true);
				routeOptionAddFlags &= ~num;
			}
			while (routeOption2AddFlags != 0)
			{
				ulong num2 = MathUtils.IsolateLowestBit(routeOption2AddFlags);
				route.SetOption2((Route.RouteOption2)num2, value: true);
				routeOption2AddFlags &= ~num2;
			}
		}
		return route;
	}

	protected virtual void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
	{
		debugInteractions.Add(DEBUG_Reset.Singleton);
		debugInteractions.Add(DEBUG_NonImmediateReset.Singleton);
		debugInteractions.Add(DEBUG_ForceObjectError.Singleton);
		debugInteractions.Add(DEBUG_Clone.Singleton);
		debugInteractions.Add(DEBUG_EnableDisableInteractions.Singleton);
		debugInteractions.Add(DEBUG_AddDiscourageRegion.Singleton);
		debugInteractions.Add(DEBUG_RemoveDiscourageRegion.Singleton);
		debugInteractions.Add(DEBUG_ToggleFootprint.Singleton);
		debugInteractions.Add(DEBUG_FadeTest.Singleton);
		debugInteractions.Add(DEBUG_ResetTexture.Singleton);
		debugInteractions.Add(DEBUG_ToggleCharredState.Singleton);
		debugInteractions.Add(DEBUG_ToggleScratchedState.Singleton);
		debugInteractions.Add(DEBUG_ShowThumbnail.Singleton);
		debugInteractions.Add(DEBUG_ShowHeadline.Singleton);
		debugInteractions.Add(DEBUG_TestLineOfSight.Singleton);
		debugInteractions.Add(DEBUG_SetOwnerLot.Singleton);
		debugInteractions.Add(DEBUG_ShowDropShadow.Singleton);
		debugInteractions.Add(DEBUG_ToggleVisibility.Singleton);
		debugInteractions.Add(DEBUG_ToggleLOSVisibility.Singleton);
		debugInteractions.Add(DEBUG_Haunt.Singleton);
		debugInteractions.Add(DEBUG_ToggleAdventureFXComponent.Singleton);
		debugInteractions.Add(DEBUG_Sculpturify.Singleton);
		debugInteractions.Add(DEBUG_TestTNS.Singleton);
		debugInteractions.Add(Terrain.DEBUG_LightningStrike.Singleton);
		if (mObjComponents != null)
		{
			for (int i = 0; i < mObjComponents.Count; i++)
			{
				mObjComponents[i].AddDebugInteractions(debugInteractions);
			}
		}
	}
}
You are not using the latest version of the tool, please update.
Latest version is '11.1.0.9782' (yours is '9.1.0.7988')
