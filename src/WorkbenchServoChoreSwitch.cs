using Sims3.Gameplay;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
    public sealed class WorkbenchServoChoreSwitch : ImmediateInteraction<Sim, Sim>
    {
        private static readonly ulong Disable = 0x18EF0636A0D1EC11UL;

        [DoesntRequireTuning]
        public sealed class Definition : ImmediateInteractionDefinition<Sim, Sim, WorkbenchServoChoreSwitch>
        {
            protected override string GetInteractionName(Sim actor, Sim target, InteractionObjectPair pair)
            {
                WorkbenchServoState state = WorkbenchServoNeeds.Find(target);
                return WorkbenchUseCatalog.Text(state != null && state.DoChores ? Disable : WorkbenchUseCatalog.Chores);
            }

            protected override bool Test(Sim actor, Sim target, bool auto, ref GreyedOutTooltipCallback tip)
            { return !auto && Available(actor, target); }
        }

        private static bool Available(Sim actor, Sim target)
        {
            return Bootstrap.Ready && !ModRemoval.InProgress && actor == target && target != null
                && !target.HasBeenDestroyed && WorkbenchServoNeeds.Find(target) != null;
        }

        protected override bool Run()
        {
            if (!Available(Actor, Target)) return false;
            WorkbenchServoState state = WorkbenchServoNeeds.Find(Target);
            state.DoChores = !state.DoChores;
            state.NextChoresAt = 0;
            return true;
        }
    }
}
