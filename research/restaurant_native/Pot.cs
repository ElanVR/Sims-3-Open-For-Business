using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Objects.Appliances;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;

namespace Sims3.Gameplay.Objects.CookingObjects
{
	public class Pot : GameObject, IPartOfCookingProcess, ICarryable, IBaseCarryable, IHasRouteRadius, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent
	{
		public const string kActorName = "Pot";

		public static readonly Slot kContainmentSlot = Slot.ContainmentSlot_0;

		public static readonly Slot kFXSlot = Slot.FXJoint_0;

		public static readonly string kSteamEffect = "potSteam";

		public static readonly string kSmokeEffect = "potSmoke";

		private VisualEffect mPotVFX;

		public ObjectGuid SpoonHandle = ObjectGuid.InvalidObjectGuid;

		private CookingProcess mCookingProcess;

		public string ActorName
		{
			get
			{
				return "Pot";
			}
		}

		public CookingProcess CookingProcess
		{
			get
			{
				return mCookingProcess;
			}
			set
			{
				mCookingProcess = value;
			}
		}

		public float CarryRouteToObjectRadius
		{
			get
			{
				return 1f;
			}
		}

		public string CarryModelName
		{
			get
			{
				return "pot";
			}
		}

		public override void OnStartup()
		{
			AddInteraction(Pot_Prepare.Singleton);
			AddInteraction(Pot_CookOnStove.Singleton);
			AddInteraction(Pot_CleanUp.Singleton);
		}

		public override bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
		{
			if (base.ExportContent(resKeyTable, objIdTable, writer))
			{
				return CookingProcess.ExportContent(resKeyTable, objIdTable, writer);
			}
			return false;
		}

		public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
		{
			bool flag = base.ImportContent(resKeyTable, objIdTable, reader);
			if (mCookingProcess == null)
			{
				mCookingProcess = new CookingProcess();
			}
			if (flag)
			{
				return CookingProcess.ImportContent(resKeyTable, objIdTable, reader);
			}
			return false;
		}

		public override bool HandToolAllowUserPickup()
		{
			return !(Parent is Stove);
		}

		public override void Dispose()
		{
			DestroySpoon();
			StopVFX();
			base.Dispose();
		}

		public void FoodCookStateChanged(FoodCookState newState)
		{
			FoodProp foodProp = GetContainedObject(kContainmentSlot) as FoodProp;
			foodProp.InitToModelAndMaterial(CookingProcess.Recipe.ModelsAndMaterials.PotMaterials[(int)newState]);
			if (newState == FoodCookState.Burnt)
			{
				StopVFX();
				StartVFX(kSmokeEffect);
			}
		}

		public void StopVFX()
		{
			if (mPotVFX != null)
			{
				mPotVFX.Stop();
				mPotVFX.Dispose();
				mPotVFX = null;
			}
		}

		public void OnRecipeUninstalled()
		{
			Destroy();
		}

		public void StartVFX(string fxName)
		{
			mPotVFX = VisualEffect.Create(fxName);
			mPotVFX.ParentTo(this, kFXSlot);
			mPotVFX.Start();
		}

		public void DestroySpoon()
		{
			if (SpoonHandle != ObjectGuid.InvalidObjectGuid)
			{
				Simulator.DestroyObject(SpoonHandle);
				SpoonHandle = ObjectGuid.InvalidObjectGuid;
			}
		}

		public void InteractionCleanup(Sim actor)
		{
			DestroySpoon();
			if (Parent is Stove)
			{
				Stove stove = Parent as Stove;
				stove.SimStoppedCooking(actor);
			}
		}
	}
}
