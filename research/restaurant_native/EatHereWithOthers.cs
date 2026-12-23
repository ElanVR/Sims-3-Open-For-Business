namespace Sims3.Gameplay.Objects.RabbitHoles;

internal class EatHereWithOthers : EatHere.Definition
{
	public EatHereWithOthers()
	{
	}

	public EatHereWithOthers(Restaurant.EatType eatType, string menuText, string[] menuPath, int costPerSim, Restaurant target)
		: base(eatType, menuText, menuPath, costPerSim, target)
	{
	}
}
