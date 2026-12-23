using Sims3.SimIFace;
using Sims3.SimIFace.CAS;

namespace Sims3.UI.CAS;

[Persistable]
public interface IMiniSimDescription : INameProxy
{
	ulong SimDescriptionId { get; }

	CASAgeGenderFlags Age { get; }

	CASAgeGenderFlags Species { get; }

	CASAgeGenderFlags Gender { get; }

	bool IsMale { get; }

	bool Baby { get; }

	bool Child { get; }

	bool Teen { get; }

	bool ToddlerOrBelow { get; }

	bool ChildOrBelow { get; }

	bool TeenOrBelow { get; }

	bool AdultOrBelow { get; }

	bool ChildOrAbove { get; }

	bool TeenOrAbove { get; }

	bool YoungAdultOrAbove { get; }

	bool IsCelebrity { get; }

	uint CelebrityLevel { get; }

	bool IsPregnant { get; }

	bool IsMummy { get; }

	bool IsFrankenstein { get; }

	bool IsVampire { get; }

	bool IsUnicorn { get; }

	bool IsGenie { get; }

	bool IsWerewolf { get; }

	bool IsWitch { get; }

	bool IsFairy { get; }

	bool IsAlien { get; }

	bool IsMermaid { get; }

	bool IsEP11Bot { get; }

	bool IsRobot { get; }

	bool IsHuman { get; }

	bool IsPet { get; }

	bool IsStray { get; }

	bool IsHorse { get; }

	bool IsCat { get; }

	bool IsFullSizeDog { get; }

	bool IsLittleDog { get; }

	bool IsADogSpecies { get; }

	bool IsPuppy { get; }

	bool IsKitten { get; }

	bool IsFoal { get; }

	float YearsSinceLastAgeTransition { get; }

	WorldName HomeWorld { get; }

	ulong LotHomeId { get; }

	bool IsDead { get; }

	bool IsContactable { get; }

	bool IsPlayableGhost { get; }

	bool IsMarried { get; }

	bool IsServicePerson { get; }

	IGenealogy CASGenealogy { get; set; }

	ulong PartnerId { get; }

	ThumbnailKey GetThumbnailKey(ThumbnailSize size, int thumbIndex);

	ThumbnailKey GetDeceasedThumbnailKey(ThumbnailSize size, int thumbIndex);

	bool HasSameHomeLot(IMiniSimDescription desc);

	bool IsMemberOfMyHousehold(IMiniSimDescription desc);

	bool HasTrait(ulong guid);

	bool HasConflictingTrait(ulong guid);

	int CountVisibleTraits();

	IMiniRelationship GetMiniRelationship(IMiniSimDescription otherSim);

	void OnPickFromPanel(UIMouseEventArgs eventArgs, GameObjectHit gameObjectHit);
}
