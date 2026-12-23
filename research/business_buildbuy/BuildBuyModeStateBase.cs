using Sims3.UI;

namespace Sims3.Gameplay;

public abstract class BuildBuyModeStateBase : InWorldSubState
{
	public BuildBuyModeStateBase(int id, string name)
		: base(id, name)
	{
	}

	public override bool OnTriggerDown(UITriggerEventArgs eventArgs)
	{
		_ = eventArgs.TriggerCode;
		return false;
	}
}
