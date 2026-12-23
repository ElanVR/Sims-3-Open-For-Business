using System.Collections.Generic;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI.Hud;

namespace Sims3.UI.CAS;

[Persistable]
public interface ISimDescription : IMiniSimDescription, INameProxy
{
	ITraitManager ITraitManager { get; }

	ILifeEventManager LifeEventManager { get; }

	string Bio { get; set; }

	string AgeLocalizedText { get; }

	CASAgeGenderFlags NextOlderAge { get; }

	bool Toddler { get; }

	bool YoungAdult { get; }

	bool Adult { get; }

	bool Elder { get; }

	bool YoungAdultOrBelow { get; }

	bool IsGhost { get; }

	int DeathStyleVal { get; }

	FavoriteMusicType FavoriteMusic { get; }

	FavoriteFoodType FavoriteFood { get; }

	Color FavoriteColor { get; }

	BodyshapeType Bodyshape { get; }

	SkintoneIndexType Skintone { get; }

	uint SimLifetimeWish { get; set; }

	IDreamAndPromise LifetimeWishNode { get; }

	bool HasCompletedLifetimeWish { get; }

	int NumTraits { get; }

	bool IsValid { get; }

	bool IsVegetarian { get; }

	bool HasAfterschoolActivity { get; }

	List<IAfterschoolActivity> GetAfterschoolActivities { get; }

	float SchoolFinishTime { get; }

	string SchoolFinishTimeText { get; }

	bool HasGraduatedBoardingSchool { get; }

	string BoardingSchoolCareerPanelIconName { get; }

	string BoardingSchoolCareerPanelText { get; }

	string AlmaMaterName { get; }

	ulong LastStudiedDegree { get; }

	ISimDescription GetPartner();

	IEnumerable<ISimDescription> GetHouseholdSims();

	IEnumerable<ISimDescription> GetAllHouseholdPetAndHumanSimDescriptions();

	void SetPartner(ISimDescription other);

	bool IsBloodRelated(ISimDescription sim);

	int CompareTraits(ITraitEntryInfo traitA, ITraitEntryInfo traitB);

	SimOutfit GetOutfit(OutfitCategories category, int index);

	int GetOutfitCount(OutfitCategories category);

	SimOutfit RemoveOutfit(OutfitCategories category, int index, bool release);

	string GetReputationIconName();

	string GetReputationStatistics();

	bool IsEnrolledInBoardingSchool();

	bool HasRoomate(ulong simID);
}
