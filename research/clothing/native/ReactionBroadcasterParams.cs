using Sims3.Gameplay.ActorSystems;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;

namespace Sims3.Gameplay.Autonomy;

[Persistable]
public class ReactionBroadcasterParams
{
	[TunableComment("The effect range of the broadcaster in meters.")]
	public float PulseRadius = 3f;

	[TunableComment("Specifies whether or not the broadcaster effects object through walls that define an enclosed room boundary.")]
	public bool AffectBroadcasterRoomOnly = true;

	[TunableComment("Specifies whether or not the broadcaster only effects Sims with line-of-sight to the broadcasting object.")]
	public bool ReactorLineOfSight;

	[TunableComment("Specifies whether or not the broadcaster only effects Sims which pass a \"could-see\" check to the broadcasting object (i.e., they are not in their frontal vision cone but there are no objects between the two actors so the reactor could hypothetically see if they turned around).")]
	public bool ReactorCouldSeeCheck;

	[TunableComment("A repeat time in sim minutes with which a Sim is pulsed with the OnEnter effects of the broadcaster as long as they reside within the broadcaster's range.  A value of -1 means the pulse never repeats.")]
	public int PulseRepeatTime = 20;

	[TunableComment("The time in sim minutes over which the broadcaster range expands from 0 meters to the PulseRadius (the broadcaster range is instantaneously set to PulseRadius if zero minutes is specified).")]
	public float TimeToFullPulseExpansion;

	[TunableComment("DO NOT TUNE a value of -1 unless you speak with the GPE first.  A value of -1 means that the broadcaster pulses until manually deleted by the scripter.  Otherwise it is the lifetime in sim minutes after which the broadcaster is deleted.")]
	public float TimeDuration = -1f;

	[TunableComment("Setting InteractionProhibitsOverlay to true means that if the Sim chooses to use the interaction then the overlay is omitted.  I.e., either the interaction or the overlay is played but not both.")]
	public bool InteractionProhibitsOverlay;

	[TunableComment("The AutonomyLevel at which this reaction fires")]
	public AutonomyLevel AutonomyLevelToReact = AutonomyLevel.One;

	[TunableComment("The max number of sims that PulseSims will consider in one tick (the more we do, the less efficient (but more responsive) the reaction will be)")]
	public int MaxSimsToProcessPerTick = 10;

	[TunableComment("Whether or not the Sim will react anew to the broadcaster when exiting and re-entering the radius of the broadcaster. Do NOT tune to false if you have an ExitCallback or ExitInteraction.")]
	public bool ReactOnRepeatedEntry = true;

	[TunableComment("If true, your sim will be pulsed every time the broadcaster pulses.  Set to false if you only want to be pulsed once per time entering the broadcaster.")]
	public bool ReactToMultiplePulses = true;

	[TunableComment("List of species flags that this reaction broadcaster should broadcast to.  Valid entries are Human, Horse, Cat, Dog, LittleDog or a comma separated list of several of these.")]
	public CASAgeGenderFlags[] SpeciesToEffect = new CASAgeGenderFlags[1] { CASAgeGenderFlags.Human };

	[TunableComment("If true, mounted sims will attempt to do the normal non-mounted behavior for this broadcaster while mounted. If true, this will cause the sim to ignore all other mounted reaction specific params. Note: This may or may not work! Test thoroughly when setting this to true.")]
	public bool MountedSimsDoNonMountedBehavior;

	[TunableComment("If true, your mounted sim will play the OnEnter MountedReactionType specified in MountedReactionTypes on every pulse. Set to false if you only want to be pulsed once per time entering the broadcaster.")]
	public bool MountedReactToMultiplePulses;

	[TunableComment("The MountedReactionType played by mounted horses and riders, instead of doing the normal behavior. If both enter and exit are set to none, mounted sims will not play a mounted reaction. What reaction to play when: [Entering the broadcaster (or initial pulse), exiting the broadcaster].")]
	public MountedReactionType[] MountedReactionTypes = new MountedReactionType[2]
	{
		MountedReactionType.None,
		MountedReactionType.None
	};

	public ReactionBroadcasterParams Clone()
	{
		return (ReactionBroadcasterParams)MemberwiseClone();
	}
}
