using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;

namespace Sims3.Gameplay.ActorSystems;

public abstract class SittingHelpers
{
	public const float kSimPhysicsRadius = 0.475f;

	public static ISittable CastToSittable(GameObject gameObj)
	{
		if (gameObj is ISittable result)
		{
			return result;
		}
		return gameObj.Sittable;
	}

	public static bool ReserveSittable(InteractionInstance interaction, Sim s, ISittable sittable, SitData partToSitDownIn)
	{
		if (interaction == null || sittable == null || partToSitDownIn == null)
		{
			return false;
		}
		interaction.StandardEntry(addToUseList: false);
		partToSitDownIn.Container.AddToUseList(interaction.InstanceActor);
		partToSitDownIn.SetContainedSim(s, sittable.PartComponent);
		return true;
	}

	public static void UnreserveSittable(InteractionInstance interaction, ISittable sittable, SitData partSimWasSittingIn)
	{
		partSimWasSittingIn?.SetContainedSim(null, sittable.PartComponent);
		if (!(sittable is GameObject gameObject))
		{
			interaction.Target.RemoveFromUseList(interaction.InstanceActor);
		}
		else
		{
			gameObject.RemoveFromUseList(interaction.InstanceActor);
		}
		interaction.StandardExit(removeFromUseList: false);
	}

	public static string GetParentedSeatData(GameObject obj, IGameObject parent)
	{
		return string.Concat(obj.GetObjectLocationInformation(), "\n Parent type: ", parent.GetType(), "\n Parent Object ID: ", parent.ObjectId, "\n");
	}
}
