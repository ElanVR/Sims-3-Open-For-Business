using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;

namespace Sims3.Gameplay.Objects.CookingObjects
{
	public class FoodProp : GameObject, IDoNotMoveInEditTown
	{
		private const uint kAssetResourceKey = 101642683u;

		private const uint kProductVersionKey = 173982213u;

		private string mAssetResourceKey;

		private ProductVersion mProductVersion = ProductVersion.BaseGame;

		public override bool CanBeRepossessed(bool doInUseCheck)
		{
			return false;
		}

		public override IGameObject HandToolGetObjectToAttach()
		{
			if (Parent is ServingContainer)
			{
				return Parent;
			}
			return base.HandToolGetObjectToAttach();
		}

		public override bool HandToolAllowUserPickup()
		{
			return Parent is ServingContainer;
		}

		protected override void DoReset(ResetInformation resetInformation)
		{
			bool flag = false;
			IPartOfCookingProcess partOfCookingProcess = Parent as IPartOfCookingProcess;
			if (partOfCookingProcess != null && partOfCookingProcess.CookingProcess != null && partOfCookingProcess.CookingProcess.FoodState == FoodCookState.Burnt)
			{
				flag = true;
			}
			base.DoReset(resetInformation);
			if (flag)
			{
				SetMaterial("Burnt");
			}
		}

		public override bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
		{
			bool result = base.ExportContent(resKeyTable, objIdTable, writer);
			writer.WriteString(101642683u, mAssetResourceKey);
			writer.WriteUint32(173982213u, (uint)mProductVersion);
			return result;
		}

		public override bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
		{
			bool result = base.ImportContent(resKeyTable, objIdTable, reader);
			uint value;
			reader.ReadUint32(173982213u, out value, 1u);
			mProductVersion = (ProductVersion)value;
			string value2;
			if (reader.ReadString(101642683u, out value2, ""))
			{
				InitToModelAndMaterial(value2);
			}
			else
			{
				result = false;
			}
			return result;
		}

		public void InitToModelAndMaterial(string assetResourceKey)
		{
			string geometryState = null;
			string materialName = null;
			string text = mAssetResourceKey;
			ProductVersion productVersion = ProductVersion.Undefined;
			ParserFunctions.ParseModelGeoStateMaterialNames(assetResourceKey, out mAssetResourceKey, out geometryState, out materialName, out productVersion);
			if (productVersion != ProductVersion.Undefined)
			{
				SetProductVersion(productVersion);
			}
			if (text != mAssetResourceKey)
			{
				SetModel(mAssetResourceKey, mProductVersion);
			}
			if (materialName != null)
			{
				SetMaterial(materialName);
			}
			if (geometryState != null)
			{
				SetGeometryState(geometryState);
			}
		}

		private void SetProductVersion(ProductVersion version)
		{
			mProductVersion = version;
		}

		public static FoodProp Create(string assetResourceKeyPlusOptionalMaterial)
		{
			return Create(assetResourceKeyPlusOptionalMaterial, ProductVersion.BaseGame);
		}

		public static FoodProp Create(string assetResourceKeyPlusOptionalMaterial, ProductVersion productVersion)
		{
			FoodProp foodProp = (FoodProp)GlobalFunctions.CreateObject("FoodProp", Vector3.OutOfWorld, 0, Vector3.UnitZ);
			foodProp.InitToModelAndMaterial(assetResourceKeyPlusOptionalMaterial);
			return foodProp;
		}

		public override bool HasAnyInteraction(IActor actor, ref InteractionInstanceParameters parameters)
		{
			if (Parent != null && !(Parent is ICookingAppliance))
			{
				return Parent.HasAnyInteraction(actor, ref parameters);
			}
			return base.HasAnyInteraction(actor, ref parameters);
		}

		public override List<InteractionObjectPair> GetAllInteractionsForActor(IActor s)
		{
			List<InteractionObjectPair> allInteractionsForActor = base.GetAllInteractionsForActor(s);
			if (Parent != null && !(Parent is ICookingAppliance))
			{
				List<InteractionObjectPair> outInteractions = new List<InteractionObjectPair>();
				AddInteractionsForObject(s, Parent, ref outInteractions);
				List<string> list = new List<string>();
				foreach (InteractionObjectPair item in allInteractionsForActor)
				{
					list.Add(item.InteractionDefinition.GetInteractionName(s, item.Target, item));
				}
				foreach (InteractionObjectPair item2 in outInteractions)
				{
					string interactionName = item2.InteractionDefinition.GetInteractionName(s, item2.Target, item2);
					if (!list.Contains(interactionName))
					{
						allInteractionsForActor.Add(item2);
					}
				}
			}
			return allInteractionsForActor;
		}

		public override List<InteractionObjectPair> GetAllDebugInteractionsForActor(IActor s)
		{
			List<InteractionObjectPair> outInteractions = base.GetAllDebugInteractionsForActor(s);
			if (Parent != null && !(Parent is ICookingAppliance))
			{
				AddDebugInteractionsForObject(s, Parent, ref outInteractions);
			}
			return outInteractions;
		}

		public override Tooltip CreateTooltip(Vector2 mousePosition, WindowBase mousedOverWindow, ref Vector2 tooltipPosition)
		{
			ServingContainer servingContainer = Parent as ServingContainer;
			if (servingContainer != null)
			{
				return servingContainer.CreateTooltip(mousePosition, mousedOverWindow, ref tooltipPosition);
			}
			return base.CreateTooltip(mousePosition, mousedOverWindow, ref tooltipPosition);
		}
	}
}
