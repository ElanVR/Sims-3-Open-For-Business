using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.SimIFace.Enums;

namespace Sims3.Gameplay.Objects.Tables;

public abstract class TableEnd : GameObject, ISurface, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent, ISmashableObjectWhileBurning
{
	public static SurfaceAddOn mTableEndSurfaceAddOn;

	protected SurfaceTypes mSurfaceType;

	public SurfacePair Surface => new SurfacePair(mTableEndSurfaceAddOn, this);

	static TableEnd()
	{
		mTableEndSurfaceAddOn = new SurfaceAddOn();
		mTableEndSurfaceAddOn.AddSurface("ContainmentSlot_0", 1f, SurfaceType.Normal, SurfaceHeight.Table, CarrySystemPutDownRule.PreferOtherSlotsOnSurface, null);
		mTableEndSurfaceAddOn.AddSurface("DecorativeSlot_0", 1f, SurfaceType.Normal, SurfaceHeight.Table, CarrySystemPutDownRule.Default, null);
		mTableEndSurfaceAddOn.AddSurface("DecorativeSlot_1", 1f, SurfaceType.Normal, SurfaceHeight.Table, CarrySystemPutDownRule.Default, null);
		mTableEndSurfaceAddOn.AddSurface("DecorativeSlot_2", 1f, SurfaceType.Normal, SurfaceHeight.Table, CarrySystemPutDownRule.Default, null);
		mTableEndSurfaceAddOn.AddSurface("DecorativeSlot_3", 1f, SurfaceType.Normal, SurfaceHeight.Table, CarrySystemPutDownRule.Default, null);
		mTableEndSurfaceAddOn.AddSurface("DecorativeSlot_8", 1f, SurfaceType.Normal, SurfaceHeight.Table, CarrySystemPutDownRule.Default, null);
		mTableEndSurfaceAddOn.AddSurface("DecorativeSlot_9", 1f, SurfaceType.Normal, SurfaceHeight.Table, CarrySystemPutDownRule.Default, null);
		mTableEndSurfaceAddOn.AddSurface("DecorativeSlot_10", 1f, SurfaceType.Normal, SurfaceHeight.Table, CarrySystemPutDownRule.Default, null);
		mTableEndSurfaceAddOn.AddSurface("DecorativeSlot_11", 1f, SurfaceType.Normal, SurfaceHeight.Table, CarrySystemPutDownRule.Default, null);
	}

	public override void OnStartup()
	{
		if (GameUtils.IsInstalled(ProductVersion.EP5))
		{
			AddComponent<PetSurfaceComponent>(new object[2]
			{
				new PetSurfaceData(Slot.ContainmentSlot_0),
				PetSurfaceComponent.kAdultAndElderCats
			});
		}
		if (GameUtils.IsInstalled(ProductVersion.EP5) || GameUtils.IsInstalled(ProductVersion.EP7))
		{
			AddComponent<ScratchableRepairable>(new object[0]);
		}
		AddInteraction(Sim.FreakOutAtObject.Singleton);
		base.OnStartup();
	}

	public override void OnLoad()
	{
		RemoveComponent<PetSurfaceComponent>();
		base.OnLoad();
	}

	public SurfaceTypes GetSoundMaterial(uint index)
	{
		return mSurfaceType;
	}

	public void SetSoundMaterial(uint index, SurfaceTypes soundMaterial)
	{
		if (index == 0)
		{
			mSurfaceType = soundMaterial;
		}
	}
}
