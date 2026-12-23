using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.ChildAndTeenUpdates;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.InteractionsShared;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.PetSystems;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.Miscellaneous;

public class TrashPile : GameObject, ICustomCarryable, IHasRouteRadius, IThrowAwayable, IControlHowSimsAcquireMe, ITreasureSpawnableObject, IPlaySpecialAcquisitionBehavior, ISuctionable, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent, IHandleObjectEnviorenmentEvents, IAllowCatchFlies
{
	public enum PileSize
	{
		Small,
		Medium,
		Large,
		Bag
	}

	public enum PileAge : byte
	{
		Fresh,
		Old,
		Ancient
	}

	public class DisposeTrash : Interaction<Sim, TrashPile>
	{
		private sealed class Definition : InteractionDefinition<IActor, TrashPile, DisposeTrash>, IProvidesTraitShortcutName
		{
			protected override bool Test(IActor a, TrashPile target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				Lot lot = (target.InInventory ? a.LotCurrent : target.LotCurrent);
				if (lot.LotType == LotType.Commercial && !Trashcan.IsTrashCanOnLot(lot))
				{
					return false;
				}
				if (target.Parent != a && (target.Parent != null || target.InUse))
				{
					return false;
				}
				if (target.LotCurrent == null)
				{
					return false;
				}
				if (target.mRats != null && !((Sim)a).IsBrave)
				{
					return false;
				}
				if (a is Sim sim && !target.IsServiceableBySim(sim))
				{
					return false;
				}
				return true;
			}

			public string GetTraitShortcutName(Sim actor, IGameObject target, InteractionObjectPair iop)
			{
				return Localization.LocalizeString("Gameplay/Objects/Miscellaneous/TrashPile/DisposeTrash:TraitInteractionName");
			}

			protected override string GetInteractionName(IActor actor, TrashPile target, InteractionObjectPair iop)
			{
				if (CanBeRecycled(target))
				{
					return LocalizeString("RecycleInteractionName");
				}
				return base.GetInteractionName(actor, target, iop);
			}
		}

		private const string sLocalizationKey = "Gameplay/Objects/Miscellaneous/TrashPile/DisposeTrash";

		public static readonly InteractionDefinition Singleton = new Definition();

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/Objects/Miscellaneous/TrashPile/DisposeTrash:" + name, parameters);
		}

		protected override bool Run()
		{
			if (Target.OverrideHidden && Hidden)
			{
				Hidden = false;
			}
			if (Target.Parent != Actor && !CarrySystem.PickUp(Actor, Target, Target.EventCallbackSwitchToBag, 101u))
			{
				return false;
			}
			Target.RemoveRats();
			BeginCommodityUpdates();
			int num = 1;
			List<TrashPile> list = new List<TrashPile>();
			list.Add(Target);
			TrashPile trashPile = null;
			do
			{
				trashPile = GlobalFunctions.GetClosestObject(Actor, skipObjectsInUse: true, searchAllRooms: false, list, null);
				if (trashPile != null && trashPile.OverrideHidden && Hidden)
				{
					Hidden = false;
				}
				if (trashPile != null && trashPile.mIsRecyclePile == Target.mIsRecyclePile)
				{
					if (trashPile.mRats != null && !Actor.IsBrave)
					{
						list.Add(trashPile);
						continue;
					}
					Route route = Actor.CreateRoute();
					route.PlanToPointRadialRange(trashPile.Position, 1f, 1f);
					if (Actor.DoRoute(route))
					{
						if (!trashPile.InUse && trashPile.Parent == null)
						{
							trashPile.RemoveRats();
							Actor.CarryStateMachine.RequestState("x", "PickUpAnother");
							Actor.CarryStateMachine.RequestState("x", "Carry");
							Target.TrashUnits += trashPile.TrashUnits;
							trashPile.Destroy();
							num++;
						}
					}
					else
					{
						list.Add(trashPile);
					}
				}
				else
				{
					list.Add(trashPile);
				}
			}
			while (num < kMaxPilesPickUp && trashPile != null);
			PutHeldTrashInCan(this, forceOutdoor: false, Target.TrashUnits);
			EndCommodityUpdates(succeeded: true);
			return true;
		}
	}

	private sealed class FreakOut : Interaction<Sim, TrashPile>
	{
		private sealed class Definition : InteractionDefinition<Sim, TrashPile, FreakOut>
		{
			protected override bool Test(Sim a, TrashPile target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			BeginCommodityUpdates();
			Actor.PlaySoloAnimation("a_reactRats_coward_x", yield: true);
			EndCommodityUpdates(succeeded: true);
			return true;
		}
	}

	private sealed class Shoo : Interaction<Sim, TrashPile>
	{
		private sealed class Definition : InteractionDefinition<Sim, TrashPile, Shoo>
		{
			protected override bool Test(Sim a, TrashPile target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return target.mRats != null;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (!Actor.RouteToObjectRadiusAndCheckInUse(Target, Target.CarryRouteToObjectRadius))
			{
				return false;
			}
			StandardEntry();
			BeginCommodityUpdates();
			Actor.PlaySoloAnimation("a_reactToRats_brave_x", yield: true);
			Target.RemoveRats();
			EndCommodityUpdates(succeeded: true);
			StandardExit();
			return true;
		}
	}

	public class DisposeOutside : Interaction<Sim, TrashPile>
	{
		private sealed class Definition : InteractionDefinition<Sim, TrashPile, DisposeOutside>
		{
			protected override string GetInteractionName(Sim a, TrashPile target, InteractionObjectPair interaction)
			{
				return Localization.LocalizeString("Gameplay/Objects/Miscellaneous/TrashPile/DisposeTrash:InteractionName");
			}

			protected override bool Test(Sim a, TrashPile target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (!target.IsServiceableBySim(a))
				{
					return false;
				}
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (Target.Parent != Actor && !CarrySystem.PickUp(Actor, Target))
			{
				Actor.CarryStateMachine.SetActor("trashpile", null);
				return false;
			}
			BeginCommodityUpdates();
			bool flag = PutHeldTrashInCan(this, forceOutdoor: true, Target.TrashUnits);
			EndCommodityUpdates(succeeded: true);
			if (flag)
			{
				Punishment.ApplyAbsolvingActionToSim(Actor, Punishment.AbsolvingActionType.TakingOutTrash);
			}
			return true;
		}
	}

	private sealed class RemoveDisgustedBuff : ImmediateInteraction<Sim, TrashPile>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ImmediateInteractionDefinition<Sim, TrashPile, RemoveDisgustedBuff>
		{
			protected override string GetInteractionName(Sim a, TrashPile target, InteractionObjectPair interaction)
			{
				return "Remove Disgusted Buff";
			}

			protected override bool Test(Sim a, TrashPile target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Actor.BuffManager.RemoveElement(BuffNames.Disgusted);
			return true;
		}
	}

	[Persistable]
	public interface IPetBaseInteractionDefinition
	{
		float MinutesToRunInteraction { get; }

		string JazzNode { get; }
	}

	public abstract class PetBaseInteraction : Interaction<Sim, TrashPile>
	{
		public class Definition<TInteraction> : InteractionDefinition<Sim, TrashPile, TInteraction>, IPetBaseInteractionDefinition where TInteraction : PetBaseInteraction, new()
		{
			public float mMinutesToRunInteraction;

			public string mJazzNode;

			public float MinutesToRunInteraction => mMinutesToRunInteraction;

			public string JazzNode => mJazzNode;

			public Definition()
			{
			}

			public Definition(float minutesToRunInteraction, string jazzNode)
			{
				mMinutesToRunInteraction = minutesToRunInteraction;
				mJazzNode = jazzNode;
			}

			protected override bool Test(Sim a, TrashPile target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				if (isAutonomous && a.TraitManager.HasElement(TraitNames.BestBehaviorPet))
				{
					return false;
				}
				return target.PetInteractionTest();
			}
		}

		protected abstract float[] SmallDistances { get; }

		protected abstract float[] MediumDistances { get; }

		protected abstract float[] LargeDistances { get; }

		protected override bool Run()
		{
			IPetBaseInteractionDefinition petBaseInteractionDefinition = InteractionDefinition as IPetBaseInteractionDefinition;
			float routingDistance = GetRoutingDistance();
			if (!Actor.RouteToObjectRadiusAndCheckInUse(Target, routingDistance))
			{
				return false;
			}
			if (!Actor.RouteTurnToFace(Target.Position))
			{
				return false;
			}
			StandardEntry();
			BeginCommodityUpdates();
			EnterStateMachine("PetTrashPiles", "Enter", "x", "trashPile");
			AnimateSim(petBaseInteractionDefinition.JazzNode);
			PreLoopRun();
			bool flag = DoTimedLoop(petBaseInteractionDefinition.MinutesToRunInteraction, ExitReason.Default);
			AnimateSim("Exit");
			EndCommodityUpdates(flag);
			StandardExit();
			PostInteractionRun();
			return flag;
		}

		protected virtual void PostInteractionRun()
		{
		}

		protected virtual void PreLoopRun()
		{
		}

		private float GetRoutingDistance()
		{
			SimDescription simDescription = Actor.SimDescription;
			float[] array = MediumDistances;
			if (simDescription.AdultOrAbove && simDescription.IsFullSizeDog)
			{
				array = LargeDistances;
			}
			else if (simDescription.ChildOrBelow && simDescription.IsADogSpecies)
			{
				array = SmallDistances;
			}
			return array[(int)Target.TrashPileSize];
		}
	}

	public sealed class PetDigThrough : PetBaseInteraction
	{
		private sealed class PetDigDefinition : Definition<PetDigThrough>
		{
			public PetDigDefinition()
				: base(kMinutesToRunInteraction, "DigLoop")
			{
			}

			protected override string GetInteractionName(Sim actor, TrashPile target, InteractionObjectPair iop)
			{
				return LocalizeString(actor.IsFemale, "PetDigThrough");
			}
		}

		[Tunable]
		[TunableComment("The amount of time this interaction should last, in sim minutes.  0.0+")]
		private static float kMinutesToRunInteraction = 10f;

		[Tunable]
		[TunableComment("Adult Large Dog - The routing distance for small, medium, and large trash piles, respectively.")]
		private static float[] kLargeRouteDistanceToTrashPile = new float[3] { 0.6f, 0.4f, 0.2f };

		[TunableComment("Adult Small Dog & Cats - The routing distance for small, medium, and large trash piles, respectively.")]
		[Tunable]
		private static float[] kMediumRouteDistanceToTrashPile = new float[3] { 0.6f, 0.4f, 0.2f };

		[Tunable]
		[TunableComment("Puppies - The routing distance for small, medium, and large trash piles, respectively.")]
		private static float[] kSmallRouteDistanceToTrashPile = new float[3] { 0.6f, 0.4f, 0.2f };

		public static readonly InteractionDefinition Singleton = new PetDigDefinition();

		protected override float[] SmallDistances => kSmallRouteDistanceToTrashPile;

		protected override float[] MediumDistances => kMediumRouteDistanceToTrashPile;

		protected override float[] LargeDistances => kLargeRouteDistanceToTrashPile;

		protected override void PreLoopRun()
		{
			EventTracker.SendEvent(EventTypeId.kDigThroughGarbage, Actor, Target);
		}
	}

	private sealed class PetPlayIn : PetBaseInteraction
	{
		private sealed class PlayInDefinition : Definition<PetPlayIn>
		{
			public PlayInDefinition()
				: base(kMinutesToRunInteraction, "PlayLoop")
			{
			}

			protected override string GetInteractionName(Sim actor, TrashPile target, InteractionObjectPair iop)
			{
				return LocalizeString(actor.IsFemale, "PetPlayIn");
			}
		}

		[TunableComment("The amount of time this interaction should last, in sim minutes.  0.0+")]
		[Tunable]
		private static float kMinutesToRunInteraction = 10f;

		[TunableComment("Adult Large Dog - The routing distance for small, medium, and large trash piles, respectively.")]
		[Tunable]
		private static float[] kLargeRouteDistanceToTrashPile = new float[3] { 0.6f, 0.4f, 0.2f };

		[TunableComment("Adult Small Dog & Cats - The routing distance for small, medium, and large trash piles, respectively.")]
		[Tunable]
		private static float[] kMediumRouteDistanceToTrashPile = new float[3] { 0.6f, 0.4f, 0.2f };

		[Tunable]
		[TunableComment("Puppies - The routing distance for small, medium, and large trash piles, respectively.")]
		private static float[] kSmallRouteDistanceToTrashPile = new float[3] { 0.6f, 0.4f, 0.2f };

		public static readonly InteractionDefinition Singleton = new PlayInDefinition();

		protected override float[] SmallDistances => kSmallRouteDistanceToTrashPile;

		protected override float[] MediumDistances => kMediumRouteDistanceToTrashPile;

		protected override float[] LargeDistances => kLargeRouteDistanceToTrashPile;

		protected override void PreLoopRun()
		{
			EventTracker.SendEvent(EventTypeId.kPlayInTrashPile, Actor, Target);
		}
	}

	private sealed class PetEat : PetBaseInteraction
	{
		private sealed class EatDefinition : Definition<PetEat>
		{
			public EatDefinition()
				: base(kMinutesToRunInteraction, "EatLoop")
			{
			}

			protected override string GetInteractionName(Sim actor, TrashPile target, InteractionObjectPair iop)
			{
				return LocalizeString(actor.IsFemale, "PetEat");
			}
		}

		[TunableComment("The chance the pet will get the nauseous buff after eating the trash. 0.0 - 1.0")]
		[Tunable]
		private static float kChanceToGetNauseousBuff = 65f;

		[Tunable]
		[TunableComment("The amount of time this interaction should last, in sim minutes.  0.0+")]
		private static float kMinutesToRunInteraction = 10f;

		[TunableComment("Adult Large Dog - The routing distance for small, medium, and large trash piles, respectively.")]
		[Tunable]
		private static float[] kLargeRouteDistanceToTrashPile = new float[3] { 0.6f, 0.4f, 0.2f };

		[TunableComment("Adult Small Dog & Cats - The routing distance for small, medium, and large trash piles, respectively.")]
		[Tunable]
		private static float[] kMediumRouteDistanceToTrashPile = new float[3] { 0.6f, 0.4f, 0.2f };

		[Tunable]
		[TunableComment("Puppies - The routing distance for small, medium, and large trash piles, respectively.")]
		private static float[] kSmallRouteDistanceToTrashPile = new float[3] { 0.6f, 0.4f, 0.2f };

		public static readonly InteractionDefinition Singleton = new EatDefinition();

		protected override float[] SmallDistances => kSmallRouteDistanceToTrashPile;

		protected override float[] MediumDistances => kMediumRouteDistanceToTrashPile;

		protected override float[] LargeDistances => kLargeRouteDistanceToTrashPile;

		protected override void PostInteractionRun()
		{
			base.PostInteractionRun();
			if (RandomUtil.RandomChance(kChanceToGetNauseousBuff * PetManager.GetSkittishPetNausousMultiplier(Actor)))
			{
				Actor.BuffManager.AddElement(BuffNames.NauseousPet, Origin.FromEatingTrash);
			}
			switch (Target.TrashPileSize)
			{
			case PileSize.Large:
				Target.TrashUnits = kTrashUnitsMedium;
				Target.UpdateVisualState();
				break;
			case PileSize.Medium:
				Target.TrashUnits = 1;
				Target.UpdateVisualState();
				break;
			case PileSize.Small:
				Target.FadeOut(yield: false, destroyObject: true);
				break;
			}
		}

		protected override void PreLoopRun()
		{
			EventTracker.SendEvent(EventTypeId.kEatTrashPile, Actor, Target);
		}
	}

	public class RaccoonRummage : PetBaseInteraction
	{
		private sealed class RummageDefinition : Definition<RaccoonRummage>
		{
			public RummageDefinition()
				: base(kMinutesToRunInteraction, "RummageLoop")
			{
			}

			protected override string GetInteractionName(Sim actor, TrashPile target, InteractionObjectPair iop)
			{
				return LocalizeString(actor.IsFemale, "RaccoonRummage");
			}
		}

		[TunableComment("The amount of time the Raccoon will rummage in sim minutes.  0.0+")]
		[Tunable]
		private static float kMinutesToRunInteraction = 10f;

		[TunableComment("The distance to get from a small, medium, and large trash pile, respectively")]
		[Tunable]
		private static float[] kRouteDistanceToTrashPile = new float[3] { 0.2f, 0.4f, 0.6f };

		public static readonly InteractionDefinition Singleton = new RummageDefinition();

		protected override float[] SmallDistances => kRouteDistanceToTrashPile;

		protected override float[] MediumDistances => kRouteDistanceToTrashPile;

		protected override float[] LargeDistances => kRouteDistanceToTrashPile;
	}

	public class DEBUGPlayWithCounter : Interaction<Sim, TrashPile>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, TrashPile, DEBUGPlayWithCounter>
		{
			protected override string GetInteractionName(Sim a, TrashPile target, InteractionObjectPair interaction)
			{
				return "Play With Counter";
			}

			protected override bool Test(Sim s, TrashPile target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (Target.Parent == null)
			{
				ISurface surface = GlobalFunctions.FindNearestSurfaceOfType(Target, SurfaceType.Normal, Target);
				if (surface == null)
				{
					Actor.AddExitReason(ExitReason.FailedToStart);
					return false;
				}
				if (!CarrySystem.PickUp(Actor, Target))
				{
					return false;
				}
				if (!CarrySystem.PutDownOnSurface(Actor, surface, SurfaceType.Normal))
				{
					return false;
				}
				return true;
			}
			if (!CarrySystem.PickUp(Actor, Target))
			{
				return false;
			}
			CarrySystem.PutDownOnFloor(Actor);
			Target.UnParent();
			return true;
		}
	}

	public class DEBUG_GoToObject : Interaction<Sim, TrashPile>
	{
		[DoesntRequireTuning]
		private sealed class Definition : InteractionDefinition<Sim, TrashPile, DEBUG_GoToObject>
		{
			protected override bool Test(Sim a, TrashPile target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return true;
			}

			protected override string GetInteractionName(Sim actor, TrashPile target, InteractionObjectPair iop)
			{
				return "GoToObject (debug interaction, non-localized)";
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			if (!Actor.RouteToObjectRadius(Target, 15f))
			{
				return false;
			}
			return true;
		}
	}

	private sealed class DEBUG_MakeSmall : ImmediateInteraction<Sim, TrashPile>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ActorlessInteractionDefinition<Sim, TrashPile, DEBUG_MakeSmall>
		{
			protected override string GetInteractionName(Sim a, TrashPile target, InteractionObjectPair interaction)
			{
				return "DEBUG - Make Small";
			}

			protected override bool Test(Sim a, TrashPile target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return target.TrashPileSize != PileSize.Small;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.TrashUnits = 1;
			Target.UpdateVisualState();
			return true;
		}
	}

	private sealed class DEBUG_MakeMedium : ImmediateInteraction<Sim, TrashPile>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ActorlessInteractionDefinition<Sim, TrashPile, DEBUG_MakeMedium>
		{
			protected override string GetInteractionName(Sim a, TrashPile target, InteractionObjectPair interaction)
			{
				return "DEBUG - Make Medium";
			}

			protected override bool Test(Sim a, TrashPile target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return target.TrashPileSize != PileSize.Medium;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.TrashUnits = kTrashUnitsMedium;
			Target.UpdateVisualState();
			return true;
		}
	}

	private sealed class DEBUG_MakeLarge : ImmediateInteraction<Sim, TrashPile>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ActorlessInteractionDefinition<Sim, TrashPile, DEBUG_MakeLarge>
		{
			protected override string GetInteractionName(Sim a, TrashPile target, InteractionObjectPair interaction)
			{
				return "DEBUG - Make Large";
			}

			protected override bool Test(Sim a, TrashPile target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return target.TrashPileSize != PileSize.Large;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			Target.TrashUnits = kTrashUnitsLarge;
			Target.UpdateVisualState();
			return true;
		}
	}

	private sealed class DEBUG_MakeAdult : ImmediateInteraction<Sim, TrashPile>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ActorlessInteractionDefinition<Sim, TrashPile, DEBUG_MakeAdult>
		{
			protected override string GetInteractionName(Sim a, TrashPile target, InteractionObjectPair interaction)
			{
				return "DEBUG - Make Adult";
			}

			protected override bool Test(Sim a, TrashPile target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return target.TrashPileAge == PileAge.Fresh;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			AlarmManager alarmManager = Target.LotCurrent.AlarmManager;
			alarmManager.SetNewAlarmTime(Target.mAgeAlarm, 0f, TimeUnit.Minutes);
			return true;
		}
	}

	private sealed class DEBUG_MakeElder : ImmediateInteraction<Sim, TrashPile>
	{
		[DoesntRequireTuning]
		private sealed class Definition : ActorlessInteractionDefinition<Sim, TrashPile, DEBUG_MakeElder>
		{
			protected override string GetInteractionName(Sim a, TrashPile target, InteractionObjectPair interaction)
			{
				return "DEBUG - Make Elder";
			}

			protected override bool Test(Sim a, TrashPile target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
			{
				return target.TrashPileAge == PileAge.Old;
			}
		}

		public static readonly InteractionDefinition Singleton = new Definition();

		protected override bool Run()
		{
			AlarmManager alarmManager = Target.LotCurrent.AlarmManager;
			alarmManager.SetNewAlarmTime(Target.mAgeAlarm, 0f, TimeUnit.Minutes);
			return true;
		}
	}

	private const int kTrashPileDefaultUnits = 5;

	private const uint kTrashPileUnits = 178187977u;

	private const uint kTrashPileAge = 178187979u;

	private const uint kExportGuidIsOnSpawner = 148568523u;

	private static readonly string sLocalizationKey = "Sims3/Gameplay/Objects/Miscellaneous/TrashPile:";

	public int SlotIndex;

	public PileAge TrashPileAge;

	public VisualEffect StinkEffect;

	private AlarmHandle mAgeAlarm = AlarmHandle.kInvalidHandle;

	private ReactionBroadcaster mDisgustedEffectBroadcast;

	private VisualEffect mRats;

	private ReactionBroadcaster mRatsBroadcast;

	private ReactionBroadcaster mRatsPetBroadcast;

	private bool mIsOnSpawner;

	private bool mIsBag;

	private bool mIsPottyBag;

	private bool mIsRecyclePile;

	private bool areFliesSpawned;

	private bool mOverrideHidden;

	public int TrashUnits;

	[Tunable]
	private static EnvironmentMotive kEnvironmentTuning = new EnvironmentMotive();

	[TunableComment("Environment hit for a fresh trash pile.")]
	[Tunable]
	private static float kEnvironmentFreshPile = -10f;

	[Tunable]
	[TunableComment("Environment hit for the middle-aged trash pile.")]
	private static float kEnvironmentOldPile = -20f;

	[Tunable]
	[TunableComment("Environment hit for the oldest trash pile.")]
	private static float kEnvironmentAncientPile = -30f;

	[TunableComment("How many minutes until the trash pile becomes old.")]
	[Tunable]
	private static float kMinutesToOld = 30f;

	[Tunable]
	[TunableComment("How many minutes until the trash pile becomes ancient.")]
	private static float kMinutesToAncient = 90f;

	[TunableComment("When a trash pile's trash units is >= to this, it will use the medium sized model.")]
	[Tunable]
	public static int kTrashUnitsMedium = 10;

	[Tunable]
	[TunableComment("When a trash pile's trash units is >= to this, it will use the large sized model.")]
	public static int kTrashUnitsLarge = 15;

	[TunableComment("The max number of trash piles a Sim can pick up before needing to dispose of them.")]
	[Tunable]
	private static int kMaxPilesPickUp = 3;

	[Tunable]
	[TunableComment("The maximum number of times a Sim will try to throw something away.")]
	private static int kMaxDisposeTries = 5;

	[Tunable]
	[TunableComment("Used to broadcast the disgusted buff when the trash is old.")]
	private static ReactionBroadcasterParams kAdultDisgustedBroadcastParams = new ReactionBroadcasterParams();

	[TunableComment("Used to broadcast the disgusted buff when the trash is ancient.")]
	[Tunable]
	private static ReactionBroadcasterParams kElderDisgustedBroadcastParams = new ReactionBroadcasterParams();

	[Tunable]
	[TunableComment("Used to broadcast the scared of rats reaction.")]
	private static ReactionBroadcasterParams kRatsBroadcastParams = new ReactionBroadcasterParams();

	[TunableComment("Used to broadcast the scared of rats for pets reaction.")]
	[Tunable]
	private static ReactionBroadcasterParams kRatsPetBroadcastParams = new ReactionBroadcasterParams();

	public PileSize TrashPileSize
	{
		get
		{
			if (mIsBag)
			{
				return PileSize.Bag;
			}
			if (TrashUnits < kTrashUnitsMedium || mIsPottyBag)
			{
				return PileSize.Small;
			}
			if (TrashUnits < kTrashUnitsLarge)
			{
				return PileSize.Medium;
			}
			return PileSize.Large;
		}
	}

	public bool OverrideHidden
	{
		get
		{
			return mOverrideHidden;
		}
		set
		{
			mOverrideHidden = value;
		}
	}

	public override EnvironmentMotive EnvironmentTuning => kEnvironmentTuning;

	public bool isSlotRoute => false;

	public bool EnableCatchFlies => areFliesSpawned;

	public bool IsRecycleable => mIsRecyclePile;

	public float CarryRouteToObjectRadius => 1f;

	public string CustomCarryGraphName => "CarryTrash";

	public string CustomCarryGraphObjectName => "trashpile";

	public bool HasBeenCollected => true;

	public bool IsOnSpawner
	{
		get
		{
			return mIsOnSpawner;
		}
		set
		{
			mIsOnSpawner = value;
		}
	}

	public static string LocalizeString(bool isFemale, string name, params object[] parameters)
	{
		return Localization.LocalizeString(isFemale, sLocalizationKey + name, parameters);
	}

	public TrashPile()
		: this(5)
	{
	}

	public TrashPile(int t)
	{
		TrashUnits = t;
	}

	public override void OnCreation()
	{
		base.OnCreation();
		if (Simulator.GetObjectInitParameters(ObjectId) is TrashPileInitParameters trashPileInitParameters)
		{
			mIsRecyclePile = trashPileInitParameters.IsRecyclePile;
		}
		UpdateVisualState();
		CreateAlarmAndStartAgeEffects();
	}

	public override void OnStartup()
	{
		AddComponent<ItemComponent>(new object[3]
		{
			BuffNames.Disgusted,
			ReactionTypes.Smelly,
			new List<Type>(new Type[2]
			{
				typeof(Trashcan),
				typeof(Sim)
			})
		});
		AddInteraction(DisposeTrash.Singleton);
		AddInteraction(Shoo.Singleton);
		AddInteraction(PetDigThrough.Singleton);
		AddInteraction(PetPlayIn.Singleton);
		AddInteraction(PetEat.Singleton);
		AddInteraction(RaccoonRummage.Singleton);
		AddInteraction(CatchFlies.Singleton);
		if (InInventory)
		{
			mIsOnSpawner = false;
		}
	}

	protected override void AddDebugInteractions(List<InteractionDefinition> debugInteractions)
	{
		base.AddDebugInteractions(debugInteractions);
		debugInteractions.Add(DEBUGPlayWithCounter.Singleton);
		debugInteractions.Add(DEBUG_GoToObject.Singleton);
		debugInteractions.Add(DEBUG_MakeSmall.Singleton);
		debugInteractions.Add(DEBUG_MakeMedium.Singleton);
		debugInteractions.Add(DEBUG_MakeLarge.Singleton);
		debugInteractions.Add(DEBUG_MakeAdult.Singleton);
		debugInteractions.Add(DEBUG_MakeElder.Singleton);
	}

	protected virtual void CreateAlarmAndStartAgeEffects()
	{
		mAgeAlarm = AddAlarm(kMinutesToOld, TimeUnit.Minutes, AlarmCallbackFreshToOld, "TrashPileAdult", AlarmType.AlwaysPersisted);
		if (TrashPileAge == PileAge.Old)
		{
			AlarmCallbackFreshToOld();
		}
		else if (TrashPileAge == PileAge.Ancient)
		{
			AlarmCallbackOldToAncient();
		}
	}

	public override bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
	{
		bool result = base.ExportContent(resKeyTable, objIdTable, writer);
		writer.WriteInt32(178187977u, TrashUnits);
		writer.WriteByte(178187979u, (byte)TrashPileAge);
		writer.WriteBool(148568523u, mIsOnSpawner);
		return result;
	}

	public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		bool result = base.ImportContent(resKeyTable, objIdTable, reader);
		reader.ReadInt32(178187977u, out TrashUnits, 5);
		reader.ReadBool(148568523u, out mIsOnSpawner, defaultValue: false);
		reader.ReadByte(178187979u, out var value, byte.MaxValue);
		if (value == byte.MaxValue || !Enum.IsDefined(typeof(PileAge), value))
		{
			TrashPileAge = PileAge.Fresh;
		}
		else
		{
			TrashPileAge = (PileAge)value;
		}
		UpdateVisualState();
		CreateAlarmAndStartAgeEffects();
		return result;
	}

	private void AlarmCallbackFreshToOld()
	{
		TrashPileAge = PileAge.Old;
		mDisgustedEffectBroadcast = new ReactionBroadcaster(this, kAdultDisgustedBroadcastParams, BuffSmelly.OnEnterBroadcastCallback, BuffSmelly.OnExitBroadcastCallback);
		string text = null;
		if (TrashPileSize == PileSize.Small)
		{
			if (!GameUtils.IsFutureWorld())
			{
				text = "trashStinkSmall";
			}
		}
		else if (TrashPileSize == PileSize.Medium)
		{
			text = "trashStinkMed";
		}
		else if (TrashPileSize == PileSize.Large)
		{
			text = "trashStinkLarge";
		}
		if (text != null)
		{
			StinkEffect = VisualEffect.Create(text);
			StinkEffect.ParentTo(this, Slot.FXJoint_0);
			StinkEffect.Start();
		}
		RemoveAlarm(mAgeAlarm);
		mAgeAlarm = AddAlarm(kMinutesToAncient, TimeUnit.Minutes, AlarmCallbackOldToAncient, "TrashPileElder", AlarmType.AlwaysPersisted);
	}

	private void AlarmCallbackOldToAncient()
	{
		TrashPileAge = PileAge.Ancient;
		mDisgustedEffectBroadcast.BroadcasterParams = kElderDisgustedBroadcastParams;
		RemoveAlarm(mAgeAlarm);
		if (StinkEffect != null)
		{
			StinkEffect.Stop(VisualEffect.TransitionType.SoftTransition);
			StinkEffect.Dispose();
			StinkEffect = null;
		}
		string text = null;
		areFliesSpawned = false;
		if (TrashPileSize == PileSize.Small)
		{
			areFliesSpawned = true;
			text = "trashStinkNFliesSmall";
		}
		else if (TrashPileSize == PileSize.Medium)
		{
			areFliesSpawned = true;
			text = "trashStinkNFliesMed";
		}
		else if (TrashPileSize == PileSize.Large)
		{
			areFliesSpawned = true;
			text = "trashStinkNFliesLarge";
		}
		if (text != null)
		{
			StinkEffect = VisualEffect.Create(text);
			StinkEffect.ParentTo(this, Slot.FXJoint_0);
			StinkEffect.Start();
		}
	}

	public void EventCallbackSwitchToBag(StateMachineClient sender, IEvent evt)
	{
		if (StinkEffect != null)
		{
			StinkEffect.Stop(VisualEffect.TransitionType.SoftTransition);
			StinkEffect = null;
		}
		areFliesSpawned = false;
		SwitchToBag();
	}

	public void EventCallbackSwitchToPile(StateMachineClient sender, IEvent evt)
	{
		if (mIsPottyBag)
		{
			SetOpacity(0f, 0f);
			return;
		}
		mIsBag = false;
		mIsPottyBag = false;
		UpdateVisualState();
	}

	public void EventCallbackNukeBag(StateMachineClient sender, IEvent evt)
	{
		RemoveFromWorld();
		UnParent();
	}

	public void EventCallbackFadeOutBag(StateMachineClient sender, IEvent evt)
	{
		SetOpacityTransition(1f, 0.1f, 0f);
	}

	public void EventCallbackFadeInBag(StateMachineClient sender, IEvent evt)
	{
		FadeIn();
	}

	public override float GetEnvironmentScore(Sim sim)
	{
		if (sim.TraitManager.HasElement(TraitNames.Slob) || sim.TraitManager.HasElement(TraitNames.StinkySim))
		{
			return 0f;
		}
		if (TrashPileAge == PileAge.Ancient)
		{
			return kEnvironmentAncientPile;
		}
		if (TrashPileAge == PileAge.Old)
		{
			return kEnvironmentOldPile;
		}
		return kEnvironmentFreshPile;
	}

	public override void Dispose()
	{
		if (StinkEffect != null)
		{
			StinkEffect.Stop(VisualEffect.TransitionType.SoftTransition);
			StinkEffect.Dispose();
			StinkEffect = null;
		}
		if (mAgeAlarm != AlarmHandle.kInvalidHandle)
		{
			RemoveAlarm(mAgeAlarm);
			mAgeAlarm = AlarmHandle.kInvalidHandle;
		}
		areFliesSpawned = false;
		base.Dispose();
	}

	public override ThumbnailKey GetThumbnailKey()
	{
		string inModelName = "trashIndoor";
		ResourceKey modelResourceKey = UIUtils.GetModelResourceKey(inModelName);
		return new ThumbnailKey(modelResourceKey, ThumbnailSize.Medium, 0u, 0u);
	}

	public override bool CanBeSold()
	{
		return false;
	}

	protected override void DoReset(ResetInformation resetInformation)
	{
		if (mIsPottyBag)
		{
			Destroy();
			return;
		}
		mIsBag = false;
		UpdateVisualState();
		ResetBindPose();
		base.DoReset(resetInformation);
	}

	public override bool HandToolAllowUserPickup()
	{
		if (mIsOnSpawner)
		{
			return false;
		}
		return base.HandToolAllowUserPickup();
	}

	public bool ShouldBeThrownAway()
	{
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

	public void AddRats()
	{
		mRats = VisualEffect.Create("rats");
		mRats.ParentTo(this, Slot.FXJoint_0);
		mRats.Start();
		mRatsBroadcast = new ReactionBroadcaster(this, kRatsBroadcastParams, FreakOut.Singleton);
		mRatsPetBroadcast = new ReactionBroadcaster(this, kRatsPetBroadcastParams, PetReactions.ReactNegativePet.Singleton);
	}

	private void RemoveRats()
	{
		if (mRatsBroadcast != null)
		{
			mRatsBroadcast.Dispose();
			mRatsBroadcast = null;
		}
		if (mRatsPetBroadcast != null)
		{
			mRatsPetBroadcast.Dispose();
			mRatsPetBroadcast = null;
		}
		if (mRats != null)
		{
			mRats.Stop(VisualEffect.TransitionType.SoftTransition);
			mRats.Dispose();
			mRats = null;
		}
	}

	public static TrashPile CreateTrashBag(Sim sim)
	{
		TrashPile trashPile = (TrashPile)GlobalFunctions.CreateObject("TrashPileIndoor", Vector3.Origin, 0, Vector3.UnitZ);
		trashPile.RemoveFromWorld();
		trashPile.SwitchToBag();
		sim.ParentToRightHand(trashPile);
		CarrySystem.EnterWhileHolding(sim, trashPile);
		return trashPile;
	}

	public static TrashPile CreatePottyBag()
	{
		TrashPile trashPile = (TrashPile)GlobalFunctions.CreateObject("TrashBag", Vector3.Origin, 0, Vector3.UnitZ);
		trashPile.RemoveFromWorld();
		trashPile.SwitchToPottyBag();
		return trashPile;
	}

	public static bool PutHeldTrashInCan(InteractionInstance interaction, bool forceOutdoor, int numTrashUnits)
	{
		return PutHeldTrashInCan(interaction, forceOutdoor, numTrashUnits, null);
	}

	public static bool PutHeldTrashInCan(InteractionInstance interaction, bool forceOutdoor, int numTrashUnits, SacsEventHandler nukeBagHandler)
	{
		Sim instanceActor = interaction.InstanceActor;
		GameObject objectInRightHand = instanceActor.GetObjectInRightHand();
		List<Trashcan> list = new List<Trashcan>();
		List<RecycleBin> list2 = new List<RecycleBin>();
		int num = 0;
		List<WasteChute> list3 = new List<WasteChute>();
		bool flag = instanceActor.LotCurrent.IsHouseboatLot();
		if (flag)
		{
			forceOutdoor = false;
		}
		if (objectInRightHand == null)
		{
			return false;
		}
		bool flag2 = objectInRightHand is IThrowAwayable && (objectInRightHand as IThrowAwayable).IsRecycleable;
		WasteChute wasteChute = null;
		Trashcan trashcan = null;
		RecycleBin recycleBin = null;
		IAcceptsGarbage acceptsGarbage = null;
		do
		{
			if (wasteChute == null)
			{
				wasteChute = GlobalFunctions.GetClosestObject(instanceActor, skipObjectsInUse: false, searchAllRooms: true, list3, null);
			}
			if (forceOutdoor)
			{
				if (trashcan == null)
				{
					trashcan = GlobalFunctions.GetClosestObject<TrashcanOutside>(instanceActor, skipObjectsInUse: false, searchAllRooms: true, null, null);
				}
				if (flag2 && recycleBin == null)
				{
					recycleBin = GlobalFunctions.GetClosestObject<RecycleBinOutdoor>(instanceActor, skipObjectsInUse: false, searchAllRooms: true, null, null);
				}
			}
			else
			{
				if (trashcan == null)
				{
					trashcan = Trashcan.FindBestTrashCan(instanceActor, list);
				}
				if (flag2 && recycleBin == null)
				{
					recycleBin = RecycleBin.FindBestRecycleBin(instanceActor, list2);
				}
			}
			if (instanceActor.HasExitReason(ExitReason.Canceled) || (wasteChute == null && trashcan == null && recycleBin == null))
			{
				bool flag3 = trashcan == null && list.Count == 0;
				if (flag3 && flag)
				{
					instanceActor.PlayRouteFailure();
					flag3 = false;
				}
				PutTrashDown(instanceActor, objectInRightHand, flag3);
				return false;
			}
			if (wasteChute != null)
			{
				bool flag4 = true;
				float distanceToObject = instanceActor.GetDistanceToObject(wasteChute);
				if (recycleBin != null && instanceActor.GetDistanceToObject(recycleBin) < distanceToObject)
				{
					flag4 = false;
				}
				if (trashcan != null && instanceActor.GetDistanceToObject(trashcan) < distanceToObject)
				{
					flag4 = false;
				}
				if (flag4)
				{
					if (!wasteChute.RouteToCan(instanceActor, checkInUse: true))
					{
						instanceActor.RemoveExitReason(ExitReason.ObjectStateChanged);
						if (num >= kMaxDisposeTries)
						{
							PutTrashDown(instanceActor, objectInRightHand, destroyTrash: false);
							return false;
						}
						list3.Add(wasteChute);
						wasteChute = null;
					}
					else
					{
						acceptsGarbage = wasteChute;
					}
				}
			}
			if (acceptsGarbage == null && recycleBin != null)
			{
				if (!recycleBin.RouteToCan(instanceActor, checkInUse: true))
				{
					instanceActor.RemoveExitReason(ExitReason.ObjectStateChanged);
					if (forceOutdoor || num >= kMaxDisposeTries)
					{
						PutTrashDown(instanceActor, objectInRightHand, destroyTrash: false);
						return false;
					}
					list2.Add(recycleBin);
					recycleBin = null;
				}
				else
				{
					acceptsGarbage = recycleBin;
				}
			}
			if (acceptsGarbage == null && trashcan != null)
			{
				if (!trashcan.RouteToCan(instanceActor, checkInUse: true))
				{
					instanceActor.RemoveExitReason(ExitReason.ObjectStateChanged);
					if (forceOutdoor || num >= kMaxDisposeTries)
					{
						PutTrashDown(instanceActor, objectInRightHand, destroyTrash: false);
						return false;
					}
					list.Add(trashcan);
					trashcan = null;
				}
				else
				{
					acceptsGarbage = trashcan;
				}
			}
			num++;
		}
		while (acceptsGarbage == null);
		if (acceptsGarbage is TrashcanOutside { BoobyTrapComponent: not null } trashcanOutside && trashcanOutside.BoobyTrapComponent.CanTriggerTrap(instanceActor.SimDescription) && trashcanOutside.TriggerTrap(instanceActor))
		{
			CreateFairyTrapTrashPiles(trashcanOutside);
			return false;
		}
		return PlaceTrashInCan(interaction, acceptsGarbage, numTrashUnits, nukeBagHandler);
	}

	private static bool PlaceTrashInCan(InteractionInstance interaction, IAcceptsGarbage canToUse, int numTrashUnits, SacsEventHandler nukeBagHandler)
	{
		Sim instanceActor = interaction.InstanceActor;
		GameObject objectInRightHand = instanceActor.GetObjectInRightHand();
		if (canToUse.InUse)
		{
			PutTrashDown(instanceActor, objectInRightHand, destroyTrash: false);
			return false;
		}
		interaction.AddObjectToClearInUseList(canToUse);
		canToUse.AddToUseList(instanceActor);
		StateMachineClient stateMachine = canToUse.GetStateMachine(instanceActor, enterBroken: false);
		if (canToUse.IsTippedOver)
		{
			PutTrashDown(instanceActor, objectInRightHand, destroyTrash: false);
			if (!instanceActor.RouteToSlot(canToUse, Slot.RoutingSlot_4))
			{
				return false;
			}
			canToUse.PickUpCan(instanceActor, stateMachine);
			if (!((!(objectInRightHand is TrashPile trashPile)) ? ((objectInRightHand is ICarryable) ? CarrySystem.PickUp(instanceActor, objectInRightHand as ICarryable) : (objectInRightHand is ICustomCarryable && CarrySystem.PickUp(instanceActor, objectInRightHand as ICustomCarryable))) : CarrySystem.PickUp(instanceActor, trashPile, trashPile.EventCallbackSwitchToBag, 101u)))
			{
				canToUse.RemoveFromUseList(instanceActor);
				return false;
			}
			if (!canToUse.RouteToCan(instanceActor, checkInUse: false))
			{
				PutTrashDown(instanceActor, objectInRightHand, destroyTrash: false);
				return false;
			}
		}
		if (!canToUse.IsCanFull())
		{
			TrashPile trashPile2 = objectInRightHand as TrashPile;
			if (trashPile2 == null)
			{
				trashPile2 = (TrashPile)GlobalFunctions.CreateObject("TrashPileIndoor", Vector3.Origin, 0, Vector3.UnitZ);
				trashPile2.RemoveFromWorld();
				objectInRightHand.RemoveFromWorld();
				objectInRightHand.UnParent();
				interaction.DestroyObject(objectInRightHand);
				trashPile2.SetOpacity(0f, 0f);
				trashPile2.SwitchToBag();
				trashPile2.AddToUseList(instanceActor);
				instanceActor.ParentToRightHand(trashPile2);
				stateMachine.AddSynchronousOneShotScriptEventHandler(777u, trashPile2.EventCallbackFadeInBag);
			}
			ObjectGuid objectGuid = ObjectGuid.InvalidObjectGuid;
			try
			{
				if (canToUse.HasLid())
				{
					stateMachine.AddSynchronousOneShotScriptEventHandler(103u, (nukeBagHandler != null) ? nukeBagHandler : new SacsEventHandler(trashPile2.EventCallbackNukeBag));
					stateMachine.AddSynchronousOneShotScriptEventHandler(104u, canToUse.EventCallbackRemoveLid);
					stateMachine.AddSynchronousOneShotScriptEventHandler(105u, canToUse.EventCallbackAddLid);
					if (canToUse is Trashcan trashcan)
					{
						objectGuid = trashcan.SetupLidProp(stateMachine);
					}
				}
				else
				{
					stateMachine.AddSynchronousOneShotScriptEventHandler(106u, (nukeBagHandler != null) ? nukeBagHandler : new SacsEventHandler(trashPile2.EventCallbackNukeBag));
				}
				CarrySystem.ExitAndKeepHolding(instanceActor);
				stateMachine.SetActor("trashbag", trashPile2);
				stateMachine.AddSynchronousOneShotScriptEventHandler(110u, trashPile2.EventCallbackFadeOutBag);
				stateMachine.AddSynchronousOneShotScriptEventHandler(111u, trashPile2.EventCallbackFadeOutBag);
				stateMachine.RequestState("x", "Dispose");
				EventTracker.SendEvent(EventTypeId.kCleanedObject, instanceActor);
				if (objectInRightHand is IThrowAwayable && (objectInRightHand as IThrowAwayable).IsRecycleable && (canToUse is RecycleBin || canToUse is WasteChute))
				{
					instanceActor.BuffManager.AddElement(BuffNames.Recycled, Origin.FromRecycling);
				}
				if (canToUse.CheckForBreakage(instanceActor))
				{
					stateMachine.RequestState("x", "ExitBroken");
				}
				else
				{
					stateMachine.RequestState("x", "Exit");
				}
				interaction.DestroyObject(trashPile2);
				canToUse.TrashUnitsUsed += numTrashUnits;
				canToUse.RemoveFromUseList(instanceActor);
			}
			finally
			{
				if (objectGuid != ObjectGuid.InvalidObjectGuid)
				{
					Simulator.DestroyObject(objectGuid);
					objectGuid = ObjectGuid.InvalidObjectGuid;
				}
			}
			return true;
		}
		canToUse.RemoveFromUseList(instanceActor);
		PutTrashDown(instanceActor, objectInRightHand, destroyTrash: false);
		return false;
	}

	public static void PutTrashDown(Sim sim, GameObject trash, bool destroyTrash)
	{
		if (trash is TrashPile trashPile)
		{
			CarrySystem.PutDownOnFloor(sim, trashPile.EventCallbackSwitchToPile, 102u);
			if (trash is TrashPile { mIsPottyBag: not false } trashPile2)
			{
				TrashPile trashPile3 = ((!trashPile2.mIsRecyclePile) ? (GlobalFunctions.CreateObject("TrashPileIndoor", trashPile2.PositionOnFloor, trashPile2.Level, trashPile2.ForwardVector) as TrashPile) : (GlobalFunctions.CreateObject("recyclingPile", trashPile2.PositionOnFloor, trashPile2.Level, trashPile2.ForwardVector, null, new TrashPileInitParameters(isRecyclePile: true)) as TrashPile));
				trashPile3.AddToWorld();
				trashPile3.SetOpacity(0f, 0f);
				trashPile3.TrashUnits = trashPile2.TrashUnits;
				trashPile3.UpdateVisualState();
				trashPile3.FadeIn();
				destroyTrash = true;
			}
		}
		else
		{
			CarrySystem.PutDownOnFloor(sim);
		}
		if (destroyTrash)
		{
			trash.FadeOut(yield: true, destroyObject: true);
		}
	}

	public static void CreateFairyTrapTrashPiles(TrashcanOutside outsideCan)
	{
		World.FindGoodLocationParams fglParams = new World.FindGoodLocationParams(outsideCan.Position);
		int num = RandomUtil.GetInt(1, 5);
		for (int i = 0; i < num; i++)
		{
			if (GlobalFunctions.CreateObjectOutOfWorld("TrashPileIndoor") is TrashPile trashPile)
			{
				trashPile.OverrideHidden = true;
				trashPile.TrashUnits = kTrashUnitsMedium;
				trashPile.UpdateVisualState();
				if (GlobalFunctions.FindGoodLocation(trashPile, fglParams, out var pos, out var fwd))
				{
					trashPile.SetPosition(pos);
					trashPile.SetForward(fwd);
					trashPile.AddToWorld();
				}
				else
				{
					trashPile.Destroy();
				}
			}
		}
	}

	public void SwitchToBag()
	{
		mIsBag = true;
		UpdateVisualState();
	}

	public void SwitchToPottyBag()
	{
		mIsPottyBag = true;
		UpdateVisualState();
	}

	public virtual void UpdateVisualState()
	{
		if (mIsPottyBag)
		{
			SetGeometryState("trashBagPotty");
		}
		else
		{
			switch (TrashPileSize)
			{
			case PileSize.Bag:
				SetGeometryState("Bag");
				break;
			case PileSize.Large:
				SetGeometryState("Large");
				break;
			case PileSize.Medium:
				SetGeometryState("Medium");
				break;
			case PileSize.Small:
				SetGeometryState("Small");
				break;
			}
		}
		Sims3.SimIFace.Objects.EnableDropShadow(ObjectId, !mIsPottyBag && !mIsBag);
	}

	public static bool CanBeRecycled(IThrowAwayable toThrowAway)
	{
		if (toThrowAway != null && toThrowAway.IsRecycleable)
		{
			return toThrowAway.LotCurrent.CountObjects<RecycleBin>() != 0;
		}
		return false;
	}

	private bool PetInteractionTest()
	{
		if (TrashPileSize != PileSize.Bag)
		{
			return !IsRecycleable;
		}
		return false;
	}

	public InteractionInstance PutDownHeldObject(Sim parent, Callback onFailureCallback)
	{
		return DisposeTrash.Singleton.CreateInstanceWithCallbacks(this, parent, parent.InheritedPriority(), isAutonomous: false, cancellableByPlayer: true, null, null, onFailureCallback);
	}

	public void GetAcquiredBySim(Sim actor)
	{
		AddToWorld();
		GlobalFunctions.PlaceAtGoodLocation(this, new World.FindGoodLocationParams(actor.Position), deleteOnFailure: true);
	}

	public void OnTreasureCollected(Sim s, bool playCollectionBehavior)
	{
	}

	public void PlayAcquisitionBehavior(Sim actor)
	{
		string message = Localization.LocalizeString(actor.IsFemale, "Gameplay/Objects/Miscellaneous/TrashPile:TrashCollectedTNS", actor);
		actor.ShowTNSIfSelectable(message, StyledNotification.NotificationStyle.kGameMessageNegative, ObjectGuid.InvalidObjectGuid, actor.ObjectId);
	}

	public bool OnSuctioned(Sim actor, bool isOutOfControl)
	{
		return true;
	}

	public void SendEventIfNeeded(Sim sim)
	{
		EventTracker.SendEvent(EventTypeId.kSawTrashPile, sim, this);
	}
}
