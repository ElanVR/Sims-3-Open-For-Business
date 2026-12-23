using Sims3.Gameplay.Abstracts;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;

namespace Sims3.Gameplay.Objects.Decorations;

public class WallClock : GameObject
{
	[Tunable]
	[TunableComment("Environment score for Alarm Clock: Cheap version.")]
	private static EnvironmentMotive kEnvironmentTuning = new EnvironmentMotive();

	public override EnvironmentMotive EnvironmentTuning => kEnvironmentTuning;

	public override void OnStartup()
	{
		SetTimeController();
	}

	public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		bool result = base.ImportContent(resKeyTable, objIdTable, reader);
		SetTimeController();
		return result;
	}

	private void SetTimeController()
	{
		if (Sims3.SimIFace.Objects.IsValid(ObjectId))
		{
			Animation.CreateTimeController(ObjectId);
			Animation.SetBoneTimeRotation(ObjectId, "_bind_0_clockHandMinute", 60f);
			Animation.SetBoneTimeRotation(ObjectId, "_bind_0_clockHandHour", 720f);
		}
	}
}
