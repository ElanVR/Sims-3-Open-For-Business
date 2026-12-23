using Sims3.Gameplay.Utilities;

namespace Sims3.Gameplay.Objects.CookingObjects
{
	public class PlateServing : ServingContainerGroup
	{
		private const string sLocalizationKey = "Gameplay/Objects/CookingObjects/PlateServing";

		public const string kActorName = "PlateServing";

		private const string kVFXSteamName = "platterSteam";

		private const string kVFXSmokeName = "platterSmoke";

		public override float CarryRouteToObjectRadius
		{
			get
			{
				return 1f;
			}
		}

		public override string CarryModelName
		{
			get
			{
				return "plateDinner";
			}
		}

		public override string ActorName
		{
			get
			{
				return "PlateServing";
			}
		}

		public override string SteamVFXName
		{
			get
			{
				return "platterSteam";
			}
		}

		public override string SmokeVFXName
		{
			get
			{
				return "platterSmoke";
			}
		}

		private static string LocalizeString(string name, params object[] parameters)
		{
			return Localization.LocalizeString("Gameplay/Objects/CookingObjects/PlateServing:" + name, parameters);
		}

		public override void FoodCookStateChanged(FoodCookState newState)
		{
		}

		public override string GetGrabAServingText()
		{
			return LocalizeString("GrabPlate");
		}
	}
}
