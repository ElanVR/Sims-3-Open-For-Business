using System;
using System.Collections.Generic;
using System.Xml;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActiveCareer.ActiveCareers;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.InteractionsShared;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Passport;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Tutorial;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;
using Sims3.UI;
using Sims3.UI.Hud;
using Sims3.UI.InteriorDesigner;
using Sims3.UI.Store;

namespace Sims3.Gameplay.UI;

public class BuildBuyModel : IBuildModel, IBuyModel, IBuildBuyModel
{
	private struct MoodletIcon
	{
		public uint mId;

		public string mLocalizedName;

		public ResourceKey mImageKey;
	}

	private struct MoodletEffect
	{
		public uint mId;

		public string mLocalizedName;
	}

	private uint mBuildCurrCatalogButtonId;

	private uint mLastRoomFilter;

	private bool mIsCurrCatalogButtonIdSet;

	private Dictionary<uint, int> mLastRoomSubCategoryDict = new Dictionary<uint, int>();

	private Dictionary<uint, uint> mLastCategoryFilterDict = new Dictionary<uint, uint>();

	private Dictionary<uint, ulong> mLastSubCategoryFilterDict = new Dictionary<uint, ulong>();

	private Dictionary<uint, ulong> mLastSubCategory2FilterDict = new Dictionary<uint, ulong>();

	private Dictionary<uint, ulong> mLastRoomSubCategoryFilterDict = new Dictionary<uint, ulong>();

	private bool mIsInShopMode;

	private Sims3.UI.Function mUpdateSimPointsCallback;

	private bool mHasAddedStoreTNS;

	private Dictionary<uint, MoodletIcon> mMoodletIconsDict = new Dictionary<uint, MoodletIcon>();

	private Dictionary<uint, MoodletEffect> mMoodletEffectsDict = new Dictionary<uint, MoodletEffect>();

	private IBBCollectionInfo mBBCollectionInfo = new BBCollectionInfo();

	public bool FromGameEntry => GameStates.ReturnState == InWorldState.SubState.EditTown;

	public int AvailableFunds
	{
		get
		{
			if (InteriorDesignerModel == null)
			{
				return Responder.Instance.HudModel.HouseholdFunds;
			}
			return InteriorDesignerModel.AvailableFunds;
		}
	}

	public IInventory FamilyInventory
	{
		get
		{
			if (InteriorDesignerModel == null)
			{
				return Responder.Instance.HudModel.FamilyInventory;
			}
			return InteriorDesignerModel.FamilyInventory;
		}
	}

	public IBBCollectionInfo CollectionInfo => mBBCollectionInfo;

	public IRenovationModel InteriorDesignerModel
	{
		get
		{
			InteriorDesigner.Renovation activeRenovation = InteriorDesigner.ActiveRenovation;
			if (activeRenovation != null && activeRenovation.Lot == LotManager.ActiveLot)
			{
				return activeRenovation;
			}
			return null;
		}
	}

	public event FundsChangedDelegate FundsChanged;

	public event EventHandler EnteredDesignMode;

	public event StoreTNSItemSelected StoreTNSItemSelected;

	public void EnterBuildMode(ulong lotId)
	{
		Lot lot = LotManager.GetLot(lotId);
		SetBuildBuyPriceScales(lot);
		LotManager.EnterBuildBuyMode(lot, FromGameEntry);
		Tutorialette.TriggerLesson(Lessons.BuildMode, null);
		Tutorialette.TriggerLesson(Lessons.InGameStore, null);
		if (FromGameEntry)
		{
			UserToolUtils.UserToolGeneric(601u, new ResourceKey(0uL, 0u, 0u));
		}
		else
		{
			UserToolUtils.UserToolGeneric(600u, new ResourceKey(0uL, 0u, 0u));
		}
		if (!mHasAddedStoreTNS)
		{
			AddStoreTNSMessages();
		}
		UserToolUtils.UserToolGeneric(201u, new ResourceKey(0uL, 0u, 0u));
		if (PlumbBob.SelectedActor != null && PlumbBob.SelectedActor.Household != null)
		{
			PlumbBob.SelectedActor.Household.FamilyFundsChanged += OnFamilyFundsChanged;
		}
		OnFamilyFundsChanged(0, 0);
	}

	public void ExitBuildMode()
	{
		ExitMode();
	}

	private void ExitWrongLotForResortDeskPrompt()
	{
		Lot activeLot = LotManager.ActiveLot;
		if (activeLot.IsCommunityLot && activeLot.CommercialLotSubType == CommercialLotSubType.kEP10_Resort)
		{
			string promptText = Localization.LocalizeString("Ui/Caption:BuildBuyLLeavingBBNoResortDeskPrompt");
			Household activeHousehold = Household.ActiveHousehold;
			if (activeHousehold != null && activeHousehold.RealEstateManager != null && activeHousehold.RealEstateManager.FindVenueProperty(activeLot) != null)
			{
				promptText = Localization.LocalizeString("Ui/Caption:BuildBuyLLeavingBBNoResortDeskPromptOwned");
			}
			if (AcceptCancelDialog.Show(promptText))
			{
				EditTownModel.ChangeLotType(activeLot, LotType.Commercial, CommercialLotSubType.kMisc_NoVisitors, ResidentialLotSubType.kResidentialUndefined);
				DoExitMode();
			}
		}
		else if (AcceptCancelDialog.Show(Localization.LocalizeString("UI/Caption/BuildBuy:LeavingBBResortDeskPrompt")))
		{
			EditTownModel.ChangeLotType(activeLot, LotType.Commercial, CommercialLotSubType.kEP10_Resort, ResidentialLotSubType.kResidentialUndefined);
			DoExitMode();
		}
	}

	private void ExitMode()
	{
		Lot activeLot = LotManager.ActiveLot;
		if ((activeLot.IsCommunityLot && activeLot.CommercialLotSubType == CommercialLotSubType.kEP10_Resort) == activeLot.GetObjects<IResortFrontDesk>().Length > 0)
		{
			DoExitMode();
		}
		else
		{
			Simulator.AddObject(new OneShotFunctionTask(ExitWrongLotForResortDeskPrompt));
		}
	}

	private void DoExitMode()
	{
		if (PlumbBob.SelectedActor != null && PlumbBob.SelectedActor.Household != null)
		{
			PlumbBob.SelectedActor.Household.FamilyFundsChanged -= OnFamilyFundsChanged;
		}
		mIsInShopMode = false;
		ClearStoreTNSMessages();
		GameStates.TransitionToReturnState();
	}

	public void ClearStoreTNSMessages()
	{
		NotificationManager.Instance?.ClearAllInCategory(NotificationManager.TNSCategory.Store);
		mHasAddedStoreTNS = false;
	}

	public void TransitionToBuyMode(ulong lotId, EventArgs optionalArgs)
	{
		Lot lot = LotManager.GetLot(lotId);
		GameStates.TransitionToBuyMode(lot, optionalArgs);
	}

	public bool GetShowBuildProduct(BuildBuyProduct product, uint categoryFlags)
	{
		uint statusFlag = product.StatusFlag;
		if ((statusFlag & 1) != 0)
		{
			return (statusFlag & categoryFlags) != 0;
		}
		return false;
	}

	public void SelectBuildProduct(uint toolID, BuildBuyProduct product)
	{
		UserToolUtils.UserToolGeneric(toolID, (product != null) ? product.ProductResourceKey : new ResourceKey(0uL, 0u, 0u));
		UIManager.GetSceneWindow().StartForwardingEventsToUserTools();
	}

	public void SelectBuildPreset(uint toolID, BuildBuyPreset preset)
	{
		if (preset != null)
		{
			UserToolUtils.UserToolGeneric(toolID, (preset.Product != null) ? preset.Product.ProductResourceKey : new ResourceKey(0uL, 0u, 0u), preset.ID);
		}
		else
		{
			UserToolUtils.UserToolGeneric(toolID, new ResourceKey(0uL, 0u, 0u), 0u);
		}
		UIManager.GetSceneWindow().StartForwardingEventsToUserTools();
	}

	public void SetAutoroofActive(bool enable, BuildBuyProduct roofProduct)
	{
		Lot activeLot = LotManager.ActiveLot;
		if (activeLot == null)
		{
			return;
		}
		if (enable)
		{
			if (roofProduct == null)
			{
				ResourceKey defaultAutoRoofStyle = activeLot.GetDefaultAutoRoofStyle();
				roofProduct = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Roof, defaultAutoRoofStyle);
			}
			SelectBuildProduct(21u, roofProduct);
			activeLot.SetAutoRoofStyle(roofProduct.ProductResourceKey);
		}
		else
		{
			activeLot.SetAutoRoofStyle(ResourceKey.kInvalidResourceKey);
			SelectBuildProduct(6u, roofProduct);
		}
	}

	public bool IsAutoRoofActive()
	{
		Lot activeLot = LotManager.ActiveLot;
		if (activeLot != null)
		{
			if (activeLot.GetAutoRoofStyle() != ResourceKey.kInvalidResourceKey)
			{
				return activeLot.GetIsAutoRoofEnabled();
			}
			return false;
		}
		return false;
	}

	public bool IsAutoRoofEnabled()
	{
		return LotManager.ActiveLot?.GetIsAutoRoofEnabled() ?? false;
	}

	public bool AreRoofChangesAllowed()
	{
		return LotManager.ActiveLot?.GetAreRoofChangesAllowed() ?? false;
	}

	public BuildBuyProduct GetAutoRoofProduct()
	{
		BuildBuyProduct result = null;
		Lot activeLot = LotManager.ActiveLot;
		if (activeLot != null)
		{
			ResourceKey resourceKey = activeLot.GetAutoRoofStyle();
			if (resourceKey == ResourceKey.kInvalidResourceKey)
			{
				resourceKey = activeLot.GetDefaultAutoRoofStyle();
			}
			if (resourceKey != ResourceKey.kInvalidResourceKey)
			{
				result = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Roof, resourceKey);
			}
		}
		return result;
	}

	public bool IsLotEmptyOfObjects(ulong lotId)
	{
		return LotManager.GetLot(lotId)?.IsLotEmptyFromObjects() ?? false;
	}

	public bool IsResort(ulong lotId)
	{
		Lot lot = LotManager.GetLot(lotId);
		if (lot != null)
		{
			if (lot.IsCommunityLot && lot.CommercialLotSubType == CommercialLotSubType.kEP10_Resort)
			{
				return true;
			}
			return lot.GetObjects<IResortFrontDesk>().Length > 0;
		}
		return false;
	}

	public void EnterBuyMode(ulong lotId)
	{
		UserToolUtils.SetBuyModePriceScale(1f);
		UserToolUtils.SetBuildModePriceScale(1f);
		UserToolUtils.SetElectronicsPriceScale(1f);
		Lot lot = LotManager.GetLot(lotId);
		SetBuildBuyPriceScales(lot);
		LotManager.EnterBuildBuyMode(lot, FromGameEntry);
		Tutorialette.TriggerLesson(Lessons.BuyMode, null);
		Tutorialette.TriggerLesson(Lessons.InGameStore, null);
		if (FromGameEntry)
		{
			UserToolUtils.UserToolGeneric(601u, new ResourceKey(0uL, 0u, 0u));
		}
		else
		{
			UserToolUtils.UserToolGeneric(600u, new ResourceKey(0uL, 0u, 0u));
		}
		UserToolUtils.UserToolGeneric(202u, new ResourceKey(0uL, 0u, 0u));
		if (PlumbBob.SelectedActor != null && PlumbBob.SelectedActor.Household != null)
		{
			PlumbBob.SelectedActor.Household.FamilyFundsChanged += OnFamilyFundsChanged;
		}
		mIsInShopMode = false;
		if (!mHasAddedStoreTNS)
		{
			AddStoreTNSMessages();
		}
		OnAvailableFundsChanged();
	}

	public void ExitBuyMode()
	{
		ExitMode();
	}

	public void TransitionToBuildMode(ulong lotId, EventArgs optionalArgs)
	{
		Lot lot = LotManager.GetLot(lotId);
		GameStates.TransitionToBuildMode(lot, optionalArgs);
	}

	public void TransitionToBlueprintMode(ulong lotId, bool isBuyMode)
	{
		Lot lot = LotManager.GetLot(lotId);
		GameStates.TransitionToBlueprintMode(lot, isBuyMode);
	}

	public bool GetShowBuyProduct(BuildBuyProduct product, uint categoryFlags)
	{
		uint statusFlag = product.StatusFlag;
		if ((statusFlag & 1) != 0 || PassportChallenges.Instance.IsObjectUnlocked(product.ProductResourceKey))
		{
			return (statusFlag & categoryFlags) != 0;
		}
		return false;
	}

	public void SelectBuyProduct(BuildBuyProduct product, bool bHide)
	{
		UserToolUtils.SetCurrentUserTool(4, (product != null) ? product.ProductResourceKey : new ResourceKey(0uL, 0u, 0u), ResourceKey.kInvalidResourceKey, ResourceKey.kInvalidResourceKey, "", bHide ? 2u : 0u);
		UIManager.GetSceneWindow().StartForwardingEventsToUserTools();
	}

	public void SelectBuyPreset(BuildBuyPreset preset, bool bHide)
	{
		if (preset != null)
		{
			if (preset.Product != null)
			{
				if (preset.Product.PatternType == BuildBuyProduct.ePatternType.Floor)
				{
					UserToolUtils.UserToolGeneric(2u, preset.Product.ProductResourceKey, preset.ID);
				}
				else if (preset.Product.PatternType == BuildBuyProduct.ePatternType.Wall)
				{
					UserToolUtils.UserToolGeneric(1u, preset.Product.ProductResourceKey, preset.ID);
				}
				else
				{
					UserToolUtils.UserToolGeneric(51u, preset.Product.ProductResourceKey, preset.ID);
				}
			}
			else
			{
				UserToolUtils.UserToolGeneric(4u, new ResourceKey(0uL, 0u, 0u), preset.ID);
			}
		}
		UIManager.GetSceneWindow().StartForwardingEventsToUserTools();
	}

	public uint GetBuildCurrCatalogButtonId()
	{
		return mBuildCurrCatalogButtonId;
	}

	public void SetBuildCurrCatalogButtonId(uint id)
	{
		mBuildCurrCatalogButtonId = id;
		mIsCurrCatalogButtonIdSet = true;
	}

	public bool IsCurrCatalogButtonIdSet()
	{
		return mIsCurrCatalogButtonIdSet;
	}

	public uint GetLastRoomFilter()
	{
		return mLastRoomFilter;
	}

	public void SetLastRoomFilter(uint filter)
	{
		mLastRoomFilter = filter;
	}

	public bool GetLastRoomSubCategoryFilter(uint key, ref int value)
	{
		return mLastRoomSubCategoryDict.TryGetValue(key, out value);
	}

	public void SetLastRoomSubCategoryFilter(uint key, int value)
	{
		mLastRoomSubCategoryDict.Remove(key);
		mLastRoomSubCategoryDict.Add(key, value);
	}

	public bool GetLastCategoryFilter(uint key, ref uint value)
	{
		return mLastCategoryFilterDict.TryGetValue(key, out value);
	}

	public void SetLastCategoryFilter(uint key, uint value)
	{
		mLastCategoryFilterDict.Remove(key);
		mLastCategoryFilterDict.Add(key, value);
	}

	public bool GetLastSubCategoryFilter(uint key, ref ulong value, ref ulong value2)
	{
		bool flag = false;
		flag = mLastSubCategoryFilterDict.TryGetValue(key, out value);
		return flag & mLastSubCategory2FilterDict.TryGetValue(key, out value2);
	}

	public void SetLastSubCategoryFilter(uint key, ulong value, ulong value2)
	{
		mLastSubCategoryFilterDict.Remove(key);
		mLastSubCategory2FilterDict.Remove(key);
		mLastSubCategoryFilterDict.Add(key, value);
		mLastSubCategory2FilterDict.Add(key, value2);
	}

	public void SellAllItems(List<ObjectGuid> listToSell)
	{
		GameObject.SellAllItems(listToSell);
		UserToolUtils.FlushCommandQueues();
	}

	public void SetShopMode(bool enabled, Sims3.UI.Function updateCallback)
	{
		mIsInShopMode = enabled;
		mUpdateSimPointsCallback = updateCallback;
	}

	public bool IsInShopMode()
	{
		if (mIsInShopMode)
		{
			return GameStates.IsBuyState;
		}
		return false;
	}

	public void SimPointsChanged()
	{
		if (mUpdateSimPointsCallback != null)
		{
			mUpdateSimPointsCallback();
		}
	}

	private void SetBuildBuyPriceScales(Lot lot)
	{
		float num = 1f;
		float num2 = 1f;
		float num3 = 1f;
		if (!FromGameEntry && Sim.ActiveActor != null)
		{
			if (Sim.ActiveActor.Household != null && Sim.ActiveActor.Household != null && Sim.ActiveActor.Household.Sims.Count > 0)
			{
				num *= 1f - SkillManager.GetHousholdBuildDiscount(Sim.ActiveActor.Household.Sims);
			}
			num *= 1f - InteriorDesigner.GetBuildDiscount(Sim.ActiveActor, lot);
			num2 *= 1f - InteriorDesigner.GetBuyDiscount(Sim.ActiveActor, lot);
			num3 *= 1f - GameDeveloperCareer.GetElectronicsDiscount(Sim.ActiveActor, lot);
		}
		UserToolUtils.SetBuildModePriceScale(num);
		UserToolUtils.SetBuyModePriceScale(num2);
		UserToolUtils.SetElectronicsPriceScale(num3);
	}

	private void AddStoreTNSMessages()
	{
		if (!InGameBrowser.Enable || !UserToolUtils.ShouldShowFeaturedItemTNS())
		{
			return;
		}
		NotificationManager instance = NotificationManager.Instance;
		if (instance == null)
		{
			return;
		}
		mHasAddedStoreTNS = true;
		List<IFeaturedStoreItem> featuredTNSItems = Responder.Instance.StoreUI.GetFeaturedTNSItems();
		List<IFeaturedStoreItem> featuredTNSListItems = Responder.Instance.StoreUI.GetFeaturedTNSListItems();
		if (UserToolUtils.ShouldShowSingleFeaturedItemTNSFirst())
		{
			if (featuredTNSListItems.Count > 0)
			{
				StoreListNotification notification = new StoreListNotification(featuredTNSListItems);
				instance.Add(notification, NotificationManager.TNSCategory.Store);
			}
			for (int num = featuredTNSItems.Count - 1; num >= 0; num--)
			{
				IFeaturedStoreItem item = featuredTNSItems[num];
				StoreFeaturedItemNotification notification2 = new StoreFeaturedItemNotification(item);
				instance.Add(notification2, NotificationManager.TNSCategory.Store);
			}
		}
		else
		{
			for (int num2 = featuredTNSItems.Count - 1; num2 >= 0; num2--)
			{
				IFeaturedStoreItem item2 = featuredTNSItems[num2];
				StoreFeaturedItemNotification notification3 = new StoreFeaturedItemNotification(item2);
				instance.Add(notification3, NotificationManager.TNSCategory.Store);
			}
			if (featuredTNSListItems.Count > 0)
			{
				StoreListNotification notification4 = new StoreListNotification(featuredTNSListItems);
				instance.Add(notification4, NotificationManager.TNSCategory.Store);
			}
		}
		foreach (IFeaturedStoreItem item3 in featuredTNSItems)
		{
			UserToolUtils.IncViewCountStoreFeaturedItem(item3.InstanceID);
		}
		foreach (IFeaturedStoreItem item4 in featuredTNSListItems)
		{
			UserToolUtils.IncViewCountStoreFeaturedItem(item4.InstanceID);
		}
	}

	public void OnFamilyFundsChanged(int oldValue, int newValue)
	{
		if (PlumbBob.SelectedActor != null && PlumbBob.SelectedActor.Household != null)
		{
			OnAvailableFundsChanged();
		}
	}

	public void OnAvailableFundsChanged()
	{
		if (FundsChanged != null)
		{
			FundsChanged(AvailableFunds);
		}
	}

	public void OnEnteredDesignMode()
	{
		if (EnteredDesignMode != null)
		{
			EnteredDesignMode(this, new EventArgs());
		}
	}

	public void OnStoreTNSItemSelected(IFeaturedStoreItem product)
	{
		if (StoreTNSItemSelected != null)
		{
			StoreTNSItemSelected(product);
		}
	}

	public bool IsCommunityLot(ulong lotId)
	{
		return LotManager.GetLot(lotId)?.IsCommunityLot ?? false;
	}

	public bool NoCharge()
	{
		return !LotManager.FamilyFundsCanBeCharged(null, null);
	}

	public bool CanObjectBeSold(ObjectGuid obj)
	{
		bool result = true;
		GameObject gameObject = obj.ObjectFromId<GameObject>();
		if (gameObject != null)
		{
			result = gameObject.CanBeSoldBase();
		}
		return result;
	}

	public string ActorsUsingObject(ObjectGuid obj)
	{
		GameObject gameObject = obj.ObjectFromId<GameObject>();
		if (gameObject != null)
		{
			List<Sim> actorsUsingMe = gameObject.ActorsUsingMe;
			if (actorsUsingMe != null && actorsUsingMe.Count > 0)
			{
				using List<Sim>.Enumerator enumerator = actorsUsingMe.GetEnumerator();
				if (enumerator.MoveNext())
				{
					Sim current = enumerator.Current;
					return "\\n" + current.Name;
				}
			}
		}
		return "";
	}

	public void UnhideAndAddToWorld(ObjectGuid objectGuid)
	{
		GameObject gameObject = objectGuid.ObjectFromId<GameObject>();
		if (gameObject != null)
		{
			gameObject.AddToWorld();
			gameObject.SetHiddenFlags(HiddenFlags.Nothing);
		}
	}

	public ThumbnailKey GetObjectThumbnailKey(ObjectGuid objGuid, ThumbnailSize size)
	{
		if (objGuid != ObjectGuid.InvalidObjectGuid)
		{
			IScriptProxy proxy = Simulator.GetProxy(objGuid);
			GameObject gameObject = ((proxy != null) ? (proxy.Target as GameObject) : null);
			if (gameObject != null)
			{
				if (gameObject is RabbitHole || gameObject is IArtPedestal)
				{
					ResourceKey resourceKey = gameObject.GetResourceKey();
					return new ThumbnailKey(resourceKey, size);
				}
				ThumbnailKey thumbnailKey = gameObject.GetThumbnailKey();
				thumbnailKey.mSize = size;
				return thumbnailKey;
			}
			ResourceKey objectProductKey = GetObjectProductKey(objGuid);
			BuildBuyProduct product = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Object, objectProductKey);
			if (product != null)
			{
				return new ThumbnailKey(product.ProductResourceKey, size);
			}
		}
		return new ThumbnailKey(ResourceKey.kInvalidResourceKey, size);
	}

	public ThumbnailKey GetObjectProductThumbnailKey(ObjectGuid objGuid, ThumbnailSize size)
	{
		if (objGuid != ObjectGuid.InvalidObjectGuid)
		{
			ResourceKey objectProductKey = GetObjectProductKey(objGuid);
			BuildBuyProduct product = UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Object, objectProductKey);
			if (product != null)
			{
				return new ThumbnailKey(product.ProductResourceKey, size);
			}
		}
		return new ThumbnailKey(ResourceKey.kInvalidResourceKey, size);
	}

	public uint[] GetObjectPresetIdList(ObjectGuid objGuid)
	{
		if (objGuid != ObjectGuid.InvalidObjectGuid)
		{
			ResourceKey objectProductKey = GetObjectProductKey(objGuid);
			if (objectProductKey != ResourceKey.kInvalidResourceKey)
			{
				return UserToolUtils.GetObjectProductPresetIdList(objectProductKey);
			}
		}
		return new uint[0];
	}

	public string GetPresetString(ResourceKey objKey)
	{
		if (objKey.GroupId != 0)
		{
			return UserToolUtils.GetPresetString(objKey);
		}
		return "";
	}

	public string GetObjectCatalogName(ObjectGuid objGuid)
	{
		GameObject gameObject = objGuid.ObjectFromId<GameObject>();
		if (gameObject != null)
		{
			return gameObject.GetLocalizedName();
		}
		BuildBuyProduct objectProduct = GetObjectProduct(objGuid);
		if (objectProduct != null)
		{
			return Responder.Instance.LocalizationModel.FillInTokens(false, objectProduct.CatalogName);
		}
		return "";
	}

	public string GetObjectDescription(ObjectGuid objGuid)
	{
		GameObject gameObject = objGuid.ObjectFromId<GameObject>();
		if (gameObject != null)
		{
			return gameObject.CatalogDescription;
		}
		BuildBuyProduct objectProduct = GetObjectProduct(objGuid);
		if (objectProduct != null)
		{
			return objectProduct.Description;
		}
		return "";
	}

	public int GetObjectValue(ObjectGuid objGuid)
	{
		GameObject gameObject = objGuid.ObjectFromId<GameObject>();
		if (gameObject != null)
		{
			return gameObject.Value;
		}
		BuildBuyProduct objectProduct = GetObjectProduct(objGuid);
		if (objectProduct != null)
		{
			return (int)objectProduct.Price;
		}
		return 0;
	}

	public ResourceKey GetObjectProductKey(ObjectGuid objGuid)
	{
		return World.ObjectGetProductKey(objGuid);
	}

	public BuildBuyProduct GetObjectProduct(ObjectGuid objGuid)
	{
		ResourceKey objectProductKey = GetObjectProductKey(objGuid);
		return UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Object, objectProductKey);
	}

	public void LoadMoodletXML()
	{
		if (mMoodletEffectsDict.Count > 0 && mMoodletIconsDict.Count > 0)
		{
			return;
		}
		mMoodletEffectsDict.Clear();
		mMoodletIconsDict.Clear();
		XmlDocument xmlDocument = Simulator.LoadXML("Moodlet");
		if (xmlDocument == null)
		{
			return;
		}
		XmlElement xmlElement = xmlDocument.GetElementsByTagName("Moodlet")[0] as XmlElement;
		XmlElement xmlElement2 = xmlElement.GetElementsByTagName("Icons")[0] as XmlElement;
		XmlNodeList elementsByTagName = xmlElement2.GetElementsByTagName("Icon");
		foreach (XmlElement item in elementsByTagName)
		{
			MoodletIcon value = new MoodletIcon
			{
				mId = Convert.ToUInt32(item.Attributes.GetNamedItem("id").Value.Trim(), 10),
				mLocalizedName = Responder.Instance.LocalizationModel.LocalizeString(item.Attributes.GetNamedItem("localizedName").Value)
			};
			string value2 = item.Attributes.GetNamedItem("image").Value;
			value.mImageKey = ((value2 != string.Empty) ? ResourceKey.CreatePNGKey(value2, 0u) : new ResourceKey(0uL, 0u, 0u));
			mMoodletIconsDict.Add(value.mId, value);
		}
		XmlElement xmlElement4 = xmlElement.GetElementsByTagName("Effects")[0] as XmlElement;
		XmlNodeList elementsByTagName2 = xmlElement4.GetElementsByTagName("Effect");
		foreach (XmlElement item2 in elementsByTagName2)
		{
			MoodletEffect value3 = new MoodletEffect
			{
				mId = Convert.ToUInt32(item2.Attributes.GetNamedItem("id").Value.Trim(), 10),
				mLocalizedName = Responder.Instance.LocalizationModel.LocalizeString(item2.Attributes.GetNamedItem("localizedName").Value)
			};
			mMoodletEffectsDict.Add(value3.mId, value3);
		}
	}

	public bool MoodletEffectData(uint id, out string localizedName)
	{
		bool result = false;
		if (mMoodletEffectsDict.TryGetValue(id, out var value))
		{
			result = true;
		}
		localizedName = value.mLocalizedName;
		return result;
	}

	public bool MoodletIconData(uint id, out string localizedName, out ResourceKey resourceKey)
	{
		bool result = false;
		if (mMoodletIconsDict.TryGetValue(id, out var value))
		{
			result = true;
		}
		localizedName = value.mLocalizedName;
		resourceKey = value.mImageKey;
		return result;
	}

	public bool GetMoodletIconInfo(ObjectGuid objGuid, ref uint iconId, ref uint iconDegree)
	{
		ResourceKey objectProductKey = GetObjectProductKey(objGuid);
		if (objectProductKey != ResourceKey.kInvalidResourceKey)
		{
			return UserToolUtils.GetMoodletIconInfo(objectProductKey, ref iconId, ref iconDegree);
		}
		return false;
	}

	public uint[] GetMoodletEffectTextIds(ObjectGuid objGuid)
	{
		ResourceKey objectProductKey = GetObjectProductKey(objGuid);
		if (objectProductKey != ResourceKey.kInvalidResourceKey)
		{
			return UserToolUtils.GetMoodletEffectTextIds(objectProductKey);
		}
		return new uint[0];
	}

	public uint[] GetMoodletEffectTextValues(ObjectGuid objGuid)
	{
		ResourceKey objectProductKey = GetObjectProductKey(objGuid);
		if (objectProductKey != ResourceKey.kInvalidResourceKey)
		{
			return UserToolUtils.GetMoodletEffectTextValues(objectProductKey);
		}
		return new uint[0];
	}

	public Vector3 GetLotPosition(ulong lotId)
	{
		Lot lot = LotManager.GetLot(lotId);
		return lot.GetRandomPosition(insideValid: true, outsideValid: true);
	}

	public void EnterBlueprintMode(ulong lotId)
	{
		UserToolUtils.SetBuyModePriceScale(1f);
		UserToolUtils.SetBuildModePriceScale(1f);
		UserToolUtils.SetElectronicsPriceScale(1f);
		Lot lot = LotManager.GetLot(lotId);
		SetBuildBuyPriceScales(lot);
		LotManager.EnterBuildBuyMode(lot, FromGameEntry);
		Tutorialette.TriggerLesson(Lessons.BlueprintMode, null);
		if (FromGameEntry)
		{
			UserToolUtils.UserToolGeneric(601u, new ResourceKey(0uL, 0u, 0u));
		}
		else
		{
			UserToolUtils.UserToolGeneric(600u, new ResourceKey(0uL, 0u, 0u));
		}
		UserToolUtils.UserToolGeneric(204u, new ResourceKey(0uL, 0u, 0u));
		if (PlumbBob.SelectedActor != null && PlumbBob.SelectedActor.Household != null)
		{
			PlumbBob.SelectedActor.Household.FamilyFundsChanged -= OnFamilyFundsChanged;
			PlumbBob.SelectedActor.Household.FamilyFundsChanged += OnFamilyFundsChanged;
		}
		OnAvailableFundsChanged();
	}

	public void ExitBlueprintMode()
	{
		if (PlumbBob.SelectedActor != null && PlumbBob.SelectedActor.Household != null)
		{
			PlumbBob.SelectedActor.Household.FamilyFundsChanged -= OnFamilyFundsChanged;
		}
		GameStates.TransitionToReturnState();
	}
}
