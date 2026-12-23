using Sims3.SimIFace;

namespace Sims3.Gameplay.Abstracts;

public static class EnvironmentScore
{
	[TunableComment("Range: Float values above 1.0f.  Description:  Sims possessing the 'Neat' Trait are affected more by dirty objects.  This tunable defines a multiplier that intensities the dirty environment score (usually negative) of the dirty object.")]
	[Tunable]
	private static float kNeatTraitDirtyPenaltyScalar = 2f;

	[Tunable]
	[TunableComment("Range: Negative floats.  Description:  Game objects that are dirty will advertise a negative environment score instead of its usual environment score.  This tunable defines the environment score of objects that are lightly dirty.")]
	private static float kDirtyEnvironmentScore = -20f;

	[Tunable]
	[TunableComment("Range: Negative floats.  Description:  Should be more negative than DirtyEnvironmentScore.  Game objects that are very dirty will advertise a negative environment score instead of its usual environment score.  This tunable defines the environment score of objects that are very dirty.")]
	private static float kVeryDirtyEnvironmentScore = -40f;

	[Tunable]
	private static float kBrokenPenalty = -10f;

	[Tunable]
	private static float kCharredPenalty = -15f;

	[Tunable]
	[TunableComment("Range: Positive floats.  Description:  When outdoors, this value is the distance in tiles from the Sim at which environment objects are included in the area of effect calculation.")]
	private static float kOutdoorEnvironmentRange = 10f;

	[TunableComment("Range:  Tile parts.  Description:  Square root of the room size that is counted as the smallest room for purposes of contributions.")]
	[Tunable]
	private static float kTilePartsOfSmallRoom = 5f;

	[TunableComment("Range:  Tile parts.  Description:  Square root of the room size that is counted as the largest room for purposes of contributions.")]
	[Tunable]
	private static float kTilePartsOfLargeRoom = 20f;

	[TunableComment("Range:  Float under 1.0f.  Description:  Contribution percentage of the best object in the smallest room.")]
	[Tunable]
	private static float kContributionPercentageSmallRoom = 1f;

	[TunableComment("Range:  Float under 1.0f.  Description:  Contribution percentage of the best object in the largest room.")]
	[Tunable]
	private static float kContributionPercentageLargeRoom = 0.5f;

	[Tunable]
	[TunableComment("Range:  Float under 1.0f.  Description:  Contribution percentage of the best object while outside.")]
	private static float kContributionPercentageOutside = 1f;

	[TunableComment("Range:  Number of objects.  Description:  Number of objects in a room before the lowest contributing one would contribute minimally in the smallest room.")]
	[Tunable]
	private static int kNumberOfObjectsSmallRoom = 5;

	[Tunable]
	[TunableComment("Range:  Number of objects.  Description:  Number of objects in a room before the lowest contributing one would contribute minimally in the largest room.")]
	private static int kNumberOfObjectsLargeRoom = 15;

	[Tunable]
	[TunableComment("Range:  Number of objects.  Description:  Number of objects in a room before the lowest contributing one would contribute minimally in the outside.")]
	private static int kNumberOfObjectsOutside = 10;

	[TunableComment("Range:  Percentage under 1.0f.  Description:  Minimum percent that any object can ever contribute of its full score.")]
	[Tunable]
	private static float kMinimumContributionPercentage = 0f;

	[Tunable]
	[TunableComment("Score decrement per puddle in the Sim's current room.")]
	private static float kPenaltyPerPuddleInRoom = -2.5f;

	[TunableComment("Score decrement per burnt tile in the Sim's current room.")]
	[Tunable]
	public static float PenaltyPerBurntTileInRoom = -2.5f;

	public static float NeatTraitDirtyPenaltyScalar => kNeatTraitDirtyPenaltyScalar;

	public static float DirtyEnvironmentScore => kDirtyEnvironmentScore;

	public static float VeryDirtyEnvironmentScore => kVeryDirtyEnvironmentScore;

	public static float BrokenPenalty => kBrokenPenalty;

	public static float CharredPenalty => kCharredPenalty;

	public static float OutdoorEnvironmentRange => kOutdoorEnvironmentRange;

	public static float TilePartsOfSmallRoom => kTilePartsOfSmallRoom;

	public static float TilePartsOfLargeRoom => kTilePartsOfLargeRoom;

	public static float ContributionPercentageSmallRoom => kContributionPercentageSmallRoom;

	public static float ContributionPercentageLargeRoom => kContributionPercentageLargeRoom;

	public static float ContributionPercentageOutside => kContributionPercentageOutside;

	public static int NumberOfObjectsSmallRoom => kNumberOfObjectsSmallRoom;

	public static int NumberOfObjectsLargeRoom => kNumberOfObjectsLargeRoom;

	public static int NumberOfObjectsOutside => kNumberOfObjectsOutside;

	public static float MinimumContributionPercentage => kMinimumContributionPercentage;

	public static float PenaltyPerPuddleInRoom => kPenaltyPerPuddleInRoom;
}
