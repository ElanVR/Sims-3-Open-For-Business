using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Controllers;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.EventSystem;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.Alchemy;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Gardening;
using Sims3.Gameplay.Objects.Misc;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;
using Sims3.UI.Hud;

namespace Sims3.Gameplay;

[Persistable]
public class Inventory : IDisposable, IExportableContent
{
	private delegate void ItemFunction(InventoryItem item);

	public const uint kStackIdInvalid = 0u;

	private const uint kHashItems = 2151963051u;

	private const uint kHashMaxCapacity = 141312645u;

	public InventoryEventCallback EventCallback;

	public CommodityInteractionMap CommodityInteractionMap;

	public bool IgnoreInventoryValidation;

	public UserToolUtils.UnparentingStyle UnparentingStyle;

	public int mMaxInventoryCapacity;

	public IGameObject Owner;

	private List<InventoryItem> mInventoryItems;

	private Dictionary<uint, InventoryStack> mItems = new Dictionary<uint, InventoryStack>();

	private List<Type> mValidTypes = new List<Type>();

	private Dictionary<BuffNames, int> mBuffCounters = new Dictionary<BuffNames, int>();

	private static List<Inventory> sInventoryList;

	private uint mStackNumberCounter = 1u;

	[CompilerGenerated]
	private static ItemFunction <>9__CachedAnonymousMethodDelegate10;

	public bool IsEmpty => mItems.Count == 0;

	public int NumItemsStored
	{
		get
		{
			int num = 0;
			foreach (InventoryStack value in mItems.Values)
			{
				num += value.List.Count;
			}
			return num;
		}
	}

	public Dictionary<uint, InventoryStack> InventoryItems => mItems;

	public bool HeldBySim
	{
		get
		{
			if (Owner is Sim)
			{
				return true;
			}
			if (Owner.ItemComp == null || Owner.ItemComp.InventoryParent == null)
			{
				return false;
			}
			return Owner.ItemComp.InventoryParent.HeldBySim;
		}
	}

	private int NumSpacesAvailable
	{
		get
		{
			if (mMaxInventoryCapacity == 0)
			{
				return int.MaxValue;
			}
			return mMaxInventoryCapacity - NumItemsStored;
		}
	}

	private Inventory()
	{
		CommodityInteractionMap = new CommodityInteractionMap(this, "Inventory");
	}

	public Inventory(IGameObject owner)
	{
		CommodityInteractionMap = new CommodityInteractionMap(this, "Inventory");
		Owner = owner;
	}

	public Inventory(IGameObject owner, int capacity)
		: this(owner)
	{
		mMaxInventoryCapacity = capacity;
	}

	~Inventory()
	{
		Dispose(bFromDtor: true);
	}

	public virtual void Dispose()
	{
		Dispose(bFromDtor: false);
	}

	private void Dispose(bool bFromDtor)
	{
		DestroyItems();
		if (CommodityInteractionMap != null)
		{
			CommodityInteractionMap.Dispose();
			CommodityInteractionMap = null;
		}
		if (!bFromDtor)
		{
			GC.SuppressFinalize(this);
		}
	}

	public void PostLoad()
	{
		if (sInventoryList == null)
		{
			sInventoryList = new List<Inventory>();
		}
		sInventoryList.Add(this);
	}

	public static void UpdateInventoryDataStructure()
	{
		if (sInventoryList == null)
		{
			return;
		}
		foreach (Inventory sInventory in sInventoryList)
		{
			sInventory.RemoveDeadItems();
			if (sInventory.mInventoryItems != null)
			{
				if (sInventory.mInventoryItems.Count == 0)
				{
					sInventory.mInventoryItems = null;
				}
				else
				{
					sInventory.FixMyDataStructure();
				}
			}
			sInventory.MakeChildrenParentConsistent();
		}
		sInventoryList = null;
	}

	private void MakeChildrenParentConsistent()
	{
		List<IGameObject> lazyList = null;
		foreach (InventoryStack value in mItems.Values)
		{
			if (value.List == null)
			{
				continue;
			}
			foreach (InventoryItem item in value.List)
			{
				IGameObject gameObject = item.Object;
				if (gameObject != null)
				{
					ItemComponent itemComp = gameObject.ItemComp;
					if (itemComp != null && itemComp.InventoryParent != this)
					{
						Lazy.Add(ref lazyList, gameObject);
					}
				}
			}
		}
		if (lazyList == null)
		{
			return;
		}
		foreach (IGameObject item2 in lazyList)
		{
			RemoveByForce(item2);
			if (!TryToAdd(item2))
			{
				item2.Destroy();
			}
		}
	}

	private void RemoveDeadItems()
	{
		List<uint> list = new List<uint>();
		foreach (KeyValuePair<uint, InventoryStack> mItem in mItems)
		{
			ListSorted<InventoryItem> list2 = mItem.Value.List;
			int num = 0;
			while (num < list2.Count)
			{
				InventoryItem inventoryItem = list2[num];
				if (inventoryItem == null || inventoryItem.Object == null || !Sims3.SimIFace.Objects.IsValid(inventoryItem.Object.ObjectId))
				{
					list2.RemoveAt(num);
				}
				else if (inventoryItem.Object is AttractionGift)
				{
					list2.RemoveAt(num);
				}
				else
				{
					num++;
				}
			}
			if (list2.Count == 0)
			{
				list.Add(mItem.Key);
			}
		}
		foreach (uint item in list)
		{
			mItems.Remove(item);
		}
	}

	private void FixMyDataStructure()
	{
		InventoryModel inventoryUIModel = Owner.InventoryComp.InventoryUIModel;
		inventoryUIModel.ClearInvalidItemStacks();
		foreach (KeyValuePair<uint, InventoryStack> mItem in mItems)
		{
			ListSorted<InventoryItem> list = mItem.Value.List;
			inventoryUIModel.StackModifiedCallback(mItem.Key, InventoryEvent.kStackCreated, list[0].Object);
			for (int i = 1; i < list.Count; i++)
			{
				inventoryUIModel.StackModifiedCallback(mItem.Key, InventoryEvent.kStackAddedTo, list[i].Object);
			}
		}
		foreach (InventoryItem mInventoryItem in mInventoryItems)
		{
			if (mInventoryItem != null && mInventoryItem.Object != null && Sims3.SimIFace.Objects.IsValid(mInventoryItem.Object.ObjectId))
			{
				ItemCompRemoval(fromDispose: false, mInventoryItem.Object);
				if (mInventoryItem.Object is IPhoneCell)
				{
					mInventoryItem.Object.Destroy();
				}
				else
				{
					TryToAdd(mInventoryItem.Object, testPurge: false);
				}
			}
		}
		mInventoryItems = null;
	}

	public override string ToString()
	{
		if (Owner != null)
		{
			return "Inventory of " + Owner.ToString();
		}
		return base.ToString();
	}

	public bool CanAdd(IGameObject obj)
	{
		if (ValidForThisInventory(obj))
		{
			return NumSpacesAvailable > 0;
		}
		return false;
	}

	public bool TryToAdd(IGameObject obj)
	{
		return TryToAdd(obj, testPurge: true);
	}

	public bool TryToAddTemporary(IGameObject obj)
	{
		return TryToAdd(obj, testPurge: false);
	}

	private bool TryToAdd(IGameObject obj, bool testPurge)
	{
		if (CanAdd(obj))
		{
			uint stackNumber = FindValidStack(obj);
			AddInternal(obj, stackNumber, testPurge);
			return true;
		}
		return false;
	}

	public bool TryToAddStack(List<IGameObject> stack)
	{
		IGameObject gameObject = stack[0];
		int stackCapacity = gameObject.GetStackCapacity();
		if (ValidForThisInventory(gameObject) && NumSpacesAvailable >= stack.Count)
		{
			if (Owner is IHasObjectInventoryInteractions)
			{
				foreach (IGameObject item in stack)
				{
					AddInternal(item, 0u, testPurge: false);
				}
				return true;
			}
			uint stackNumber = FindValidStack(gameObject);
			int num = stackCapacity;
			if (stackNumber != 0)
			{
				InventoryStack stack2 = GetStack(ref stackNumber);
				num = stackCapacity - stack2.List.Count;
			}
			if (stackCapacity > 0 && num < stack.Count)
			{
				List<IGameObject> list = new List<IGameObject>();
				while (num-- > 0)
				{
					list.Add(stack[0]);
					stack.RemoveAt(0);
				}
				AddInternal(list, stackNumber);
				return TryToAddStack(stack);
			}
			AddInternal(stack, stackNumber);
			return true;
		}
		return false;
	}

	public void ForceAdd(IGameObject obj)
	{
		if (Sims3.SimIFace.Objects.IsValid(obj.ObjectId) && !TryToAdd(obj))
		{
			World.FindGoodLocationParams fglParams = new World.FindGoodLocationParams(Owner.Position);
			GlobalFunctions.PlaceAtGoodLocation(obj, fglParams, deleteOnFailure: true);
		}
	}

	public uint CreateNewStack(IGameObject obj)
	{
		if (CanAdd(obj))
		{
			return AddInternal(obj, 0u, testPurge: true);
		}
		return 0u;
	}

	public uint CreateNewStack(List<IGameObject> initialItems)
	{
		if (ValidForThisInventory(initialItems[0]) && NumSpacesAvailable >= initialItems.Count)
		{
			return AddInternal(initialItems, 0u);
		}
		return 0u;
	}

	public bool TryToMove(IGameObject obj)
	{
		_ = obj.ItemComp;
		Inventory inventory = ParentInventory(obj);
		bool flag = true;
		if (inventory != null)
		{
			flag = inventory.TryToRemove(obj);
		}
		if (flag)
		{
			bool flag2 = false;
			flag2 = TryToAdd(obj);
			if (!flag2)
			{
				inventory?.TryToAdd(obj);
			}
			return flag2;
		}
		return false;
	}

	public bool CanAddToStack(IGameObject obj, uint stackNumber)
	{
		if (CanStack(obj, GetStackTop(stackNumber)))
		{
			return NumSpacesAvailable > 0;
		}
		return false;
	}

	public bool CanAddToStack(List<IGameObject> stack, uint stackNumber)
	{
		if (stack.Count == 0)
		{
			return true;
		}
		if (!IsValidStack(stack))
		{
			return false;
		}
		if (CanStack(stack[0], GetStackTop(stackNumber)))
		{
			return NumSpacesAvailable >= stack.Count;
		}
		return false;
	}

	public bool TryToAddToStack(IGameObject obj, uint stackNumber)
	{
		if (CanAddToStack(obj, stackNumber))
		{
			AddInternal(obj, stackNumber, testPurge: true);
			return true;
		}
		return false;
	}

	public bool TryToAddToStack(List<IGameObject> objects, uint stackNumber)
	{
		if (CanAddToStack(objects, stackNumber))
		{
			AddInternal(objects, stackNumber);
			return true;
		}
		return false;
	}

	private bool IsValidStack(List<IGameObject> objects)
	{
		IGameObject obj = objects[0];
		for (int i = 1; i < objects.Count; i++)
		{
			if (!CanStack(obj, objects[i]))
			{
				return false;
			}
		}
		return true;
	}

	private bool IsValidStack(ListSorted<InventoryItem> items)
	{
		IGameObject obj = items[0].Object;
		for (int i = 1; i < items.Count; i++)
		{
			if (!CanStack(obj, items[i].Object))
			{
				return false;
			}
		}
		return true;
	}

	public List<IGameObject> GetStackObjects(uint stackNumber, bool checkInUse)
	{
		List<IGameObject> list = new List<IGameObject>();
		if (mItems.TryGetValue(stackNumber, out var value))
		{
			if (checkInUse && value.InUse)
			{
				return list;
			}
			foreach (InventoryItem item in value.List)
			{
				if (!checkInUse || !item.InUse)
				{
					list.Add(item.Object);
				}
			}
		}
		return list;
	}

	public IGameObject GetStackTop(uint stackNumber)
	{
		if (mItems.TryGetValue(stackNumber, out var value))
		{
			return value.List[0].Object;
		}
		return null;
	}

	public int GetStackCount(uint stackNumber)
	{
		if (mItems.TryGetValue(stackNumber, out var value))
		{
			return value.List.Count;
		}
		return 0;
	}

	public bool GetStackInUse(uint stackNumber)
	{
		if (mItems.TryGetValue(stackNumber, out var value))
		{
			if (value.InUse)
			{
				return true;
			}
			foreach (InventoryItem item in value.List)
			{
				if (item.InUse)
				{
					return true;
				}
			}
			return false;
		}
		return false;
	}

	public bool GetStackHidden(uint stackNumber)
	{
		if (mItems.TryGetValue(stackNumber, out var value))
		{
			return value.Hidden;
		}
		return false;
	}

	public void SetStackHidden(uint stackNumber, bool isHidden)
	{
		if (mItems.TryGetValue(stackNumber, out var value))
		{
			value.Hidden = isHidden;
		}
	}

	public void SetStackInUse(uint stackNumber, bool inUse)
	{
		if (mItems.TryGetValue(stackNumber, out var value))
		{
			value.InUse = inUse;
		}
	}

	public void GetStackExpandedInfo(uint stackNumber, out List<ExpandedStackItem> items)
	{
		items = new List<ExpandedStackItem>();
		if (!mItems.TryGetValue(stackNumber, out var value))
		{
			return;
		}
		foreach (InventoryItem item2 in value.List)
		{
			ExpandedStackItem item = new ExpandedStackItem
			{
				Guid = item2.Object.ObjectId,
				InUse = item2.InUse
			};
			items.Add(item);
		}
	}

	public List<IGameObject> GetTopStackItems()
	{
		return GetTopStackItems(checkInUse: false);
	}

	public List<IGameObject> GetTopStackItems(bool checkInUse)
	{
		List<IGameObject> list = new List<IGameObject>();
		foreach (InventoryStack value in mItems.Values)
		{
			if (checkInUse && value.InUse)
			{
				continue;
			}
			ListSorted<InventoryItem> list2 = value.List;
			int count = list2.Count;
			for (int i = 0; i < count; i++)
			{
				if (!checkInUse || !list2[i].InUse)
				{
					list.Add(list2[i].Object);
					break;
				}
			}
		}
		return list;
	}

	public bool TryToRemove(IGameObject obj)
	{
		bool addToScene = true;
		return RemoveInternal(obj, fromDispose: false, checkInUse: true, addToScene);
	}

	public bool TryToRemove(IGameObject obj, bool addToScene)
	{
		return RemoveInternal(obj, fromDispose: false, checkInUse: true, addToScene);
	}

	public void RemoveByForce(IGameObject obj)
	{
		RemoveInternal(obj, fromDispose: false, checkInUse: false);
	}

	public void RemoveByForce(IGameObject obj, bool bFromDispose)
	{
		if (bFromDispose && !IsEmpty)
		{
			RemoveInternal(obj, bFromDispose, checkInUse: false);
		}
	}

	public List<IGameObject> RemoveUpToNumberOfType(Type t, int number, ItemTestFunction testFunction, object customData, InventoryItemSortDelegate sortFn, bool bDoDelete)
	{
		List<IGameObject> list = new List<IGameObject>();
		if (number > 0)
		{
			List<InventoryItem> list2 = FindItemListNotInUse(t, testFunction, customData);
			if (sortFn != null)
			{
				list2.Sort((InventoryItem x, InventoryItem y) => sortFn(x, y));
			}
			foreach (InventoryItem item in list2)
			{
				if (!bDoDelete || RemoveInternal(item.Object, fromDispose: false, checkInUse: false))
				{
					list.Add(item.Object);
					number--;
				}
				if (number <= 0)
				{
					return list;
				}
			}
		}
		return list;
	}

	public bool TryToRemoveTopObject(uint stackNum)
	{
		if (mItems.TryGetValue(stackNum, out var value) && !value.List[0].InUse)
		{
			RemoveInternal(value.List[0], fromDispose: false, value);
			return true;
		}
		return false;
	}

	public bool TryToRemoveStack(uint stackNum)
	{
		if (mItems.TryGetValue(stackNum, out var value))
		{
			foreach (InventoryItem item in value.List)
			{
				if (item.InUse)
				{
					return false;
				}
			}
			while (value.List.Count > 0)
			{
				RemoveInternal(value.List[0], fromDispose: false, value);
			}
			return true;
		}
		return false;
	}

	public T Find<T>() where T : class, IGameObject
	{
		return Find<T>(null, null, checkInUse: false);
	}

	public T Find<T>(bool checkInUse) where T : class, IGameObject
	{
		return Find<T>(null, null, checkInUse);
	}

	public T Find<T>(ItemTestFunction testFunction) where T : class, IGameObject
	{
		return Find<T>(testFunction, null, checkInUse: false);
	}

	public T Find<T>(ItemTestFunction testFunction, object customData) where T : class, IGameObject
	{
		return Find<T>(testFunction, customData, checkInUse: false);
	}

	public T Find<T>(ItemTestFunction testFunction, object customData, bool checkInUse) where T : class, IGameObject
	{
		InventoryItem inventoryItem = FindItem(typeof(T), testFunction, customData, checkInUse);
		if (inventoryItem != null)
		{
			return inventoryItem.Object as T;
		}
		return null;
	}

	public List<T> FindAll<T>(bool checkInUse) where T : class, IGameObject
	{
		return FindAll<T>(checkInUse, null, null);
	}

	public List<T> FindAll<T>(bool checkInUse, ItemTestFunction testFunction) where T : class, IGameObject
	{
		return FindAll<T>(checkInUse, testFunction, null);
	}

	public List<T> FindAll<T>(bool checkInUse, ItemTestFunction testFunction, object customData) where T : class, IGameObject
	{
		List<T> retList = new List<T>();
		ApplyFuncToAllItems((InventoryItem item) =>
		{
			if ((!checkInUse || (!item.InUse && !GetStackInUse(item.StackNumber))) && item.Object is T item2 && (testFunction == null || testFunction(item.Object, customData)))
			{
				retList.Add(item2);
			}
		}, stackItemsCanChange: false);
		return retList;
	}

	public List<IGameObject> FindAllOfType(Type t)
	{
		List<IGameObject> retList = new List<IGameObject>();
		ApplyFuncToAllItems((InventoryItem item) =>
		{
			IGameObject gameObject = item.Object;
			if (!item.InUse && t.IsAssignableFrom(gameObject.GetType()))
			{
				retList.Add(gameObject);
			}
		}, stackItemsCanChange: false);
		return retList;
	}

	public T Find<T, U>(bool checkInUse) where T : class, IGameObject where U : class, IGameObject
	{
		return Find<T>((IGameObject obj, object customData) => obj is U, null, checkInUse);
	}

	public List<T> FindAll<T, U>(bool checkInUse) where T : class, IGameObject where U : class, IGameObject
	{
		return FindAll<T>(checkInUse, (IGameObject obj, object customData) => obj is U, null);
	}

	public bool GetInUse(IGameObject obj)
	{
		InventoryItem inventoryItem = FindItem(obj);
		if (inventoryItem != null)
		{
			mItems.TryGetValue(inventoryItem.StackNumber, out var value);
			if (!value.InUse)
			{
				return inventoryItem.InUse;
			}
			return true;
		}
		return false;
	}

	public bool SetInUse(IGameObject obj)
	{
		InventoryItem inventoryItem = FindItem(obj);
		if (inventoryItem != null)
		{
			_ = inventoryItem.InUse;
			inventoryItem.InUse = true;
			CallEventCallbacks(inventoryItem.StackNumber, InventoryEvent.kStackInUseChanged, inventoryItem.Object);
			return true;
		}
		return false;
	}

	public IGameObject SetInUse(Type classType, ItemTestFunction testFunction, object customData)
	{
		IGameObject gameObject = null;
		InventoryItem inventoryItem = FindItem(classType, testFunction, customData, checkInUse: true);
		if (inventoryItem != null)
		{
			inventoryItem.InUse = true;
			gameObject = inventoryItem.Object;
			CallEventCallbacks(inventoryItem.StackNumber, InventoryEvent.kStackInUseChanged, gameObject);
		}
		return gameObject;
	}

	public bool SetNotInUse(IGameObject obj)
	{
		InventoryItem inventoryItem = FindItem(obj);
		if (inventoryItem != null)
		{
			_ = inventoryItem.InUse;
			inventoryItem.InUse = false;
			CallEventCallbacks(inventoryItem.StackNumber, InventoryEvent.kStackInUseChanged, inventoryItem.Object);
			return true;
		}
		return false;
	}

	public int AmountIn<T>() where T : class, IGameObject
	{
		return AmountIn<T>(null, null);
	}

	public int AmountIn<T>(ItemTestFunction testFunction) where T : class, IGameObject
	{
		return AmountIn<T>(testFunction, null);
	}

	public int AmountIn<T>(ItemTestFunction testFunction, object testParam) where T : class, IGameObject
	{
		int num = 0;
		foreach (InventoryStack value in mItems.Values)
		{
			if (!(value.List[0].Object is T))
			{
				continue;
			}
			foreach (InventoryItem item in value.List)
			{
				if (testFunction == null || testFunction(item.Object, testParam))
				{
					num++;
				}
			}
		}
		return num;
	}

	public int AmountIn(Type t, ItemTestFunction testFunction, object customData, int requiredAmount)
	{
		List<InventoryItem> list = FindItemListNotInUse(t, testFunction, customData, requiredAmount);
		return list.Count;
	}

	public IGameObject GetRandomInventoryObject()
	{
		if (IsEmpty)
		{
			return null;
		}
		int num = RandomUtil.GetInt(mItems.Count - 1);
		IEnumerator<InventoryStack> enumerator = mItems.Values.GetEnumerator();
		enumerator.MoveNext();
		while (num > 0)
		{
			enumerator.MoveNext();
			num--;
		}
		return enumerator.Current.List[0].Object;
	}

	public bool Contains(IGameObject instance)
	{
		if (instance == null || !instance.InInventory)
		{
			return false;
		}
		ItemComponent itemComp = instance.ItemComp;
		if (itemComp == null)
		{
			Type type = instance.GetType();
			foreach (InventoryStack value in mItems.Values)
			{
				if (!Reflection.IsTypeAssignableFrom(type, value.List[0].Object.GetType()))
				{
					continue;
				}
				foreach (InventoryItem item in value.List)
				{
					if (item.Object == instance)
					{
						return true;
					}
				}
			}
			return false;
		}
		return itemComp.InventoryParent == this;
	}

	public bool ContainsTypeNotInUse(Type type, int number)
	{
		return ContainsTypeNotInUse(type, number, null, null);
	}

	public bool ContainsTypeNotInUse(Type type, int number, ItemTestFunction testFunction)
	{
		return ContainsTypeNotInUse(type, number, testFunction, null);
	}

	public bool ContainsTypeNotInUse(Type type, int number, ItemTestFunction testFunction, object customData)
	{
		return ContainsType(type, checkInUse: true, number, testFunction, customData);
	}

	public bool ContainsType(Type type, int number)
	{
		return ContainsType(type, checkInUse: false, number, null, null);
	}

	private bool ContainsType(Type type, bool checkInUse, int number, ItemTestFunction testFunction, object customData)
	{
		if (number <= 0)
		{
			return true;
		}
		foreach (InventoryStack value in mItems.Values)
		{
			if (!Reflection.IsTypeAssignableFrom(type, value.List[0].Object.GetType()))
			{
				continue;
			}
			foreach (InventoryItem item in value.List)
			{
				if ((!checkInUse || !item.InUse) && (testFunction == null || testFunction(item.Object, customData)))
				{
					number--;
					if (number <= 0)
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	public uint GetStackNumber(IGameObject instance)
	{
		return FindItem(instance)?.StackNumber ?? 0;
	}

	public void StackStateChanged(IGameObject obj)
	{
		InventoryItem inventoryItem = FindItem(obj);
		InventoryStack inventoryStack = mItems[inventoryItem.StackNumber];
		if (inventoryStack.List.Count >= 2 && (!CanStack(obj, inventoryStack.List[0].Object) || !CanStack(obj, inventoryStack.List[1].Object)))
		{
			RemoveInternal(inventoryItem, fromDispose: false, inventoryStack);
			TryToAdd(obj);
		}
	}

	public int Worth()
	{
		int returnVal = 0;
		ApplyFuncToAllItems((InventoryItem item) =>
		{
			returnVal += item.Object.Value;
		}, stackItemsCanChange: false);
		return returnVal;
	}

	public void AppreciateDepreciateInventoryItems()
	{
		ApplyFuncToAllItems((InventoryItem item) =>
		{
			item.Object.AppreciateDepreciateDailyUpdate();
		}, stackItemsCanChange: false);
	}

	private void ApplyFuncToAllItems(ItemFunction func, bool stackItemsCanChange)
	{
		if (stackItemsCanChange)
		{
			List<InventoryStack> list = new List<InventoryStack>(mItems.Values);
			{
				foreach (InventoryStack item in list)
				{
					List<InventoryItem> list2 = new List<InventoryItem>(item.List);
					foreach (InventoryItem item2 in list2)
					{
						func(item2);
					}
				}
				return;
			}
		}
		foreach (InventoryStack value in mItems.Values)
		{
			foreach (InventoryItem item3 in value.List)
			{
				func(item3);
			}
		}
	}

	public void DestroyItems()
	{
		DestroyItems(bIgnoreInUse: true);
	}

	public void DestroyItems(bool bIgnoreInUse)
	{
		ApplyFuncToAllItems((InventoryItem item) =>
		{
			if (bIgnoreInUse)
			{
				ItemCompRemoval(fromDispose: false, item.Object);
				item.Object.Destroy();
			}
			else if (!item.InUse)
			{
				item.Object.Destroy();
			}
		}, stackItemsCanChange: true);
		if (bIgnoreInUse)
		{
			mItems.Clear();
			if (Owner != null && Owner.InventoryComp != null && Owner.InventoryComp.InventoryUIModel != null)
			{
				Owner.InventoryComp.InventoryUIModel.ClearInvalidItemStacks();
				CallEventCallbacks(0u, InventoryEvent.kInvalidEvent, null);
			}
		}
	}

	public bool ValidForThisInventory(IGameObject obj)
	{
		bool flag = false;
		if (IgnoreInventoryValidation && !(obj is ICanNotAddToFamilyInventory))
		{
			return true;
		}
		if (obj != null && obj != Owner)
		{
			ItemComponent itemComp = obj.ItemComp;
			if (itemComp != null && itemComp.CanAddToInventory(this))
			{
				Type type = Owner.GetType();
				Type[] validInventories = itemComp.ValidInventories;
				foreach (Type type2 in validInventories)
				{
					if (!Reflection.IsTypeAssignableFrom(type2, type))
					{
						continue;
					}
					flag = true;
					if (!itemComp.ShouldAddChildren(UnparentingStyle))
					{
						continue;
					}
					Slot[] containmentSlots = obj.GetContainmentSlots();
					Slot[] array = containmentSlots;
					foreach (Slot slotName in array)
					{
						IGameObject containedObject = obj.GetContainedObject(slotName);
						if (containedObject != null)
						{
							flag &= ValidForThisInventory(containedObject);
						}
					}
					break;
				}
			}
		}
		return flag;
	}

	private InventoryItem FindItem(IGameObject obj)
	{
		foreach (InventoryStack value in mItems.Values)
		{
			if (!CanStack(obj, value.List[0].Object))
			{
				continue;
			}
			foreach (InventoryItem item in value.List)
			{
				if (item.Object == obj)
				{
					return item;
				}
			}
		}
		return null;
	}

	private InventoryItem FindItem(Type classType, ItemTestFunction testFunction, object customData, bool checkInUse)
	{
		foreach (InventoryStack value in mItems.Values)
		{
			if (value == null || value.List == null || value.List[0] == null || value.List[0].Object == null || !Reflection.IsTypeAssignableFrom(classType, value.List[0].Object.GetType()))
			{
				continue;
			}
			foreach (InventoryItem item in value.List)
			{
				if (item != null && item.Object != null && (!checkInUse || !item.InUse) && (testFunction == null || testFunction(item.Object, customData)))
				{
					return item;
				}
			}
		}
		return null;
	}

	public List<InventoryItem> FindItemListNotInUse(Type classType, ItemTestFunction testFunction, object customData)
	{
		return FindItemListNotInUse(classType, testFunction, customData, int.MaxValue);
	}

	private List<InventoryItem> FindItemListNotInUse(Type classType, ItemTestFunction testFunction, object customData, int requiredAmount)
	{
		List<InventoryItem> list = new List<InventoryItem>();
		foreach (InventoryStack value in mItems.Values)
		{
			if (!Reflection.IsTypeAssignableFrom(classType, value.List[0].Object.GetType()))
			{
				continue;
			}
			foreach (InventoryItem item in value.List)
			{
				if (!item.InUse && (testFunction == null || testFunction(item.Object, customData)))
				{
					list.Add(item);
					if (list.Count >= requiredAmount)
					{
						return list;
					}
				}
			}
		}
		return list;
	}

	private InventoryStack GetStack(ref uint stackNumber)
	{
		if (stackNumber == 0 || !mItems.TryGetValue(stackNumber, out var value))
		{
			stackNumber = GenerateNewStackId();
			value = new InventoryStack();
			mItems.Add(stackNumber, value);
		}
		return value;
	}

	private uint AddInternal(IGameObject obj, uint stackNumber, bool testPurge)
	{
		InventoryStack stack = GetStack(ref stackNumber);
		AddInternal(obj, stackNumber, stack, testPurge);
		return stackNumber;
	}

	private uint AddInternal(List<IGameObject> objects, uint stackNumber)
	{
		InventoryStack stack = GetStack(ref stackNumber);
		foreach (IGameObject @object in objects)
		{
			AddInternal(@object, stackNumber, stack, testPurge: true);
		}
		return stackNumber;
	}

	private InventoryItem AddInternal(IGameObject o, uint stackNumber, InventoryStack stack, bool testPurge)
	{
		if (testPurge && !(o is INonPurgeableFromNPCInventory) && Owner is Sim { IsNPC: not false })
		{
			o.Destroy();
			if (stack.List == null)
			{
				mItems.Remove(stackNumber);
			}
			return null;
		}
		GameObject gameObject = o as GameObject;
		if (stack.List != null)
		{
			foreach (InventoryItem item in stack.List)
			{
				if (item.Object == gameObject)
				{
					return item;
				}
			}
		}
		InventoryItem inventoryItem = new InventoryItem(gameObject, stackNumber);
		InventoryEvent inventoryEvent = stack.AddItem(inventoryItem);
		RemoveItemFromWorld(gameObject);
		World.ObjectSetOpacity(gameObject.ObjectId, 1f, 0f);
		gameObject.AddFlags(GameObject.FlagField.InInventory);
		ItemComponent itemComp = gameObject.ItemComp;
		if (itemComp != null)
		{
			itemComp.InventoryParent = this;
			UpdateBuffCounters(itemComp.InventoryBuffs, itemComp.Reaction, 1, gameObject);
		}
		gameObject.SetCommodityInteractionMap(null);
		itemComp?.TriggerOnAddToInventoryEvent(this);
		CallEventCallbacks(stackNumber, inventoryEvent, gameObject);
		if (itemComp == null || (itemComp != null && itemComp.ShouldAddChildren(UnparentingStyle)))
		{
			Slot[] containmentSlots = gameObject.GetContainmentSlots();
			Slot[] array = containmentSlots;
			foreach (Slot slotName in array)
			{
				IGameObject containedObject = gameObject.GetContainedObject(slotName);
				if (containedObject != null && !(containedObject is IUnparentableWhenInInventory) && containedObject.HandToolAllowUserPickupBase())
				{
					containedObject.UnParent();
					uint stackNumber2 = 0u;
					if (CanStack(gameObject, containedObject))
					{
						stackNumber2 = stackNumber;
					}
					AddInternal(containedObject, stackNumber2, testPurge: true);
				}
			}
		}
		SetLotOwner(gameObject);
		return inventoryItem;
	}

	protected void SetLotOwner(GameObject obj)
	{
		Sim sim = Owner as Sim;
		IHouseholdInventory householdInventory = Owner as IHouseholdInventory;
		if (sim != null)
		{
			EventTracker.SendEvent(EventTypeId.kInventoryObjectAdded, sim, obj);
			obj.SetOwnerLot(sim.LotHome);
		}
		else if (householdInventory != null)
		{
			householdInventory.SetLotOwner(obj);
		}
		else
		{
			obj.SetOwnerLot(Owner.GetOwnerLot());
		}
		if (Owner.TreasureComponent != null && !string.IsNullOrEmpty(Owner.AdventureKey))
		{
			EventTracker.SendEvent(new StringEvent(EventTypeId.kObjectMovedToTreasureComponent, null, obj, Owner.AdventureKey));
		}
	}

	private bool RemoveInternal(IGameObject obj, bool fromDispose, bool checkInUse)
	{
		bool addToScene = true;
		return RemoveInternal(obj, fromDispose, checkInUse, addToScene);
	}

	private bool RemoveInternal(IGameObject obj, bool fromDispose, bool checkInUse, bool addToScene)
	{
		if (FindItemStack(obj, out var stack) == 0)
		{
			return false;
		}
		return RemoveInternal(obj, fromDispose, checkInUse, stack, addToScene);
	}

	private bool RemoveInternal(IGameObject obj, bool fromDispose, bool checkInUse, InventoryStack stack)
	{
		bool addToScene = true;
		return RemoveInternal(obj, fromDispose: false, checkInUse, stack, addToScene);
	}

	private bool RemoveInternal(IGameObject obj, bool fromDispose, bool checkInUse, InventoryStack stack, bool addToScene)
	{
		if (checkInUse && stack.InUse)
		{
			return false;
		}
		for (int i = 0; i < stack.List.Count; i++)
		{
			InventoryItem inventoryItem = stack.List[i];
			if (obj == inventoryItem.Object)
			{
				if (checkInUse && inventoryItem.InUse)
				{
					return false;
				}
				RemoveInternal(inventoryItem, fromDispose, stack, addToScene);
				return true;
			}
		}
		return false;
	}

	private void RemoveInternal(InventoryItem item, bool fromDispose, InventoryStack stack)
	{
		bool addToScene = true;
		RemoveInternal(item, fromDispose, stack, addToScene);
	}

	private void RemoveInternal(InventoryItem item, bool fromDispose, InventoryStack stack, bool addToScene)
	{
		InventoryEvent inventoryEvent = stack.RemoveItem(item);
		if (inventoryEvent == InventoryEvent.kStackDeleted)
		{
			mItems.Remove(item.StackNumber);
		}
		IGameObject gameObject = item.Object;
		gameObject.RemoveFlags(GameObject.FlagField.InInventory);
		if (addToScene)
		{
			World.AddObjectToScene(gameObject.ObjectId);
		}
		ItemCompRemoval(fromDispose, gameObject);
		CallEventCallbacks(item.StackNumber, inventoryEvent, gameObject);
	}

	private void ItemCompRemoval(bool fromDispose, IGameObject obj)
	{
		ItemComponent itemComp = obj.ItemComp;
		if (itemComp != null)
		{
			UpdateBuffCounters(itemComp.InventoryBuffs, itemComp.Reaction, -1, obj);
			itemComp.TriggerOnRemoveFromInventoryEvent(this, fromDispose);
			itemComp.InventoryParent = null;
		}
	}

	private uint FindValidStack(IGameObject obj)
	{
		int stackCapacity = obj.GetStackCapacity();
		foreach (KeyValuePair<uint, InventoryStack> mItem in mItems)
		{
			if (CanStack(obj, mItem.Value.List[0].Object) && (stackCapacity <= 0 || stackCapacity > mItem.Value.List.Count))
			{
				return mItem.Key;
			}
		}
		return 0u;
	}

	private uint FindItemStack(IGameObject obj, out InventoryStack stack)
	{
		foreach (InventoryStack value in mItems.Values)
		{
			if (!CanStack(obj, value.List[0].Object))
			{
				continue;
			}
			foreach (InventoryItem item in value.List)
			{
				if (item.Object == obj)
				{
					stack = value;
					return item.StackNumber;
				}
			}
		}
		stack = null;
		return 0u;
	}

	private bool CanStack(IGameObject obj1, IGameObject obj2)
	{
		if (obj1 == obj2)
		{
			return true;
		}
		if (Owner is IHasObjectInventoryInteractions)
		{
			return false;
		}
		if (obj2 == null || (obj2.HasBeenDestroyed && !Sims3.SimIFace.Objects.IsValid(obj2.ObjectId)))
		{
			return false;
		}
		return obj2.StacksWith(obj1);
	}

	private void CallEventCallbacks(uint stackNumber, InventoryEvent inventoryEvent, IGameObject obj)
	{
		if (EventCallback != null)
		{
			EventCallback(stackNumber, inventoryEvent, obj);
		}
	}

	private uint GenerateNewStackId()
	{
		return mStackNumberCounter++;
	}

	public bool IsFull()
	{
		return NumSpacesAvailable == 0;
	}

	public static Inventory ParentInventory(IGameObject obj)
	{
		if (obj.ItemComp != null)
		{
			return obj.ItemComp.InventoryParent;
		}
		if (obj.LotCurrent != null && obj.LotCurrent.Household != null && obj.LotCurrent.Household.SharedFamilyInventory != null && obj.LotCurrent.Household.SharedFamilyInventory.Inventory.Contains(obj))
		{
			return obj.LotCurrent.Household.SharedFamilyInventory.Inventory;
		}
		return null;
	}

	private static void RemoveItemFromWorld(IGameObject obj)
	{
		obj.DoPreLeavingValidSpatialConfiguration();
		obj.UnParent();
		obj.RemoveFromWorld();
		obj.SetPosition(Vector3.OutOfWorld);
	}

	public void AddToObjectIdTable(ObjectIdTable objectIdTable)
	{
		ApplyFuncToAllItems((InventoryItem item) =>
		{
			objectIdTable.AddId(item.Object.ObjectId);
		}, stackItemsCanChange: false);
	}

	public List<InventoryItem> DestroyInventoryAndStoreInList()
	{
		List<InventoryItem> list = null;
		List<InventoryStack> list2 = new List<InventoryStack>(mItems.Values);
		foreach (InventoryStack item2 in list2)
		{
			while (item2.List.Count > 0)
			{
				if (list == null)
				{
					list = new List<InventoryItem>();
				}
				InventoryItem item = item2.List[0];
				RemoveInternal(item, fromDispose: false, item2);
				list.Add(item);
			}
		}
		return list;
	}

	public void RestoreInventoryFromList(List<InventoryItem> items)
	{
		if (items == null)
		{
			return;
		}
		foreach (InventoryItem item in items)
		{
			if (!TryToAdd(item.Object))
			{
				item.Object.Destroy();
			}
		}
	}

	public void MoveObjectsTo(Inventory inventory)
	{
		List<InventoryStack> list = new List<InventoryStack>(mItems.Values);
		foreach (InventoryStack item in list)
		{
			while (item.List.Count > 0)
			{
				InventoryItem inventoryItem = item.List[0];
				RemoveInternal(inventoryItem, fromDispose: false, item);
				if (!inventory.TryToAdd(inventoryItem.Object))
				{
					inventoryItem.Object.Destroy();
				}
			}
		}
	}

	public void MoveItemsToManager(ulong objectManagerId)
	{
		ApplyFuncToAllItems((InventoryItem item) =>
		{
			if (item.Object.Proxy != null)
			{
				World.MoveObjectToObjectManager(item.Object.ObjectId, objectManagerId);
			}
		}, stackItemsCanChange: false);
	}

	public void SetLotOwner(Lot lot)
	{
		ApplyFuncToAllItems((InventoryItem item) =>
		{
			if (item.Object != null)
			{
				item.Object.SetOwnerLot(lot);
			}
		}, stackItemsCanChange: false);
	}

	public void UpdateBuffCounters(BuffNames[] buffs, ReactionTypes reaction, int modValue, IGameObject obj)
	{
		if (!(Owner is Sim sim) || buffs == null)
		{
			return;
		}
		foreach (BuffNames buffNames in buffs)
		{
			if (modValue > 0)
			{
				if (!sim.BuffManager.HasElement(buffNames))
				{
					sim.PlayReaction(reaction, ReactionSpeed.AfterInteraction);
				}
				if (BuffNames.CozyFire == buffNames)
				{
					sim.BuffManager.AddElementPaused(buffNames, BuffCozyFire.kFlameFruitMoodEffect, Origin.FromFlameFruit, obj.ObjectId.Value, inventory: true);
					continue;
				}
				if (buffNames == BuffNames.DryingUp)
				{
					sim.BuffManager.AddElementPaused(buffNames, Origin.FromFlameFruit);
					continue;
				}
				if (obj is TrashPile)
				{
					sim.BuffManager.AddElementPaused(buffNames, Origin.FromTrashPile, obj.ObjectId.Value, inventory: true);
					continue;
				}
				if (sim.IsSelectable)
				{
					bool flag = true;
					BuffManager buffManager = sim.BuffManager;
					BuffInstance element = sim.BuffManager.GetElement(BuffNames.Disgusted);
					if (element != null)
					{
						List<BuffManager.BuffSourceInfo> buffSourceList = buffManager.GetBuffSourceList(BuffNames.Disgusted);
						foreach (BuffManager.BuffSourceInfo item in buffSourceList)
						{
							if (item.InInventory && item.SourceOrigin == Origin.FromDisgustingFood)
							{
								flag = false;
								break;
							}
						}
					}
					if (flag)
					{
						string titleText = Localization.LocalizeString(sim.IsFemale, "Gameplay/Notifications:DisgustedBySpoiledFoodInInventory", sim);
						StyledNotification.Format format = new StyledNotification.Format(titleText, ObjectGuid.InvalidObjectGuid, sim.ObjectId, StyledNotification.NotificationStyle.kSystemMessage);
						StyledNotification.Show(format);
					}
				}
				sim.BuffManager.AddElementPaused(buffNames, Origin.FromDisgustingFood, obj.ObjectId.Value, inventory: true);
			}
			else if (modValue < 0)
			{
				if (buffNames == BuffNames.CozyFire)
				{
					sim.BuffManager.RemoveElement(buffNames, obj.ObjectId.Value, inventory: true);
				}
				else
				{
					sim.BuffManager.UnpauseBuff(buffNames, obj.ObjectId.Value, inventory: true);
				}
			}
		}
	}

	public bool ExportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamWriter writer)
	{
		List<uint> items = new List<uint>(NumItemsStored);
		ApplyFuncToAllItems((InventoryItem item) =>
		{
			uint num = (uint)objIdTable.AddId(item.Object.ObjectId);
			IPropertyStreamWriter propertyStreamWriter = writer.CreateChild(num);
			bool flag;
			try
			{
				flag = item.Object.ExportContent(resKeyTable, objIdTable, propertyStreamWriter);
			}
			catch (Exception)
			{
				flag = false;
			}
			if (!flag)
			{
				objIdTable.InvalidateId(item.Object.ObjectId);
				writer.CancelChild(num);
			}
			else
			{
				items.Add(num);
				if (propertyStreamWriter.Count > 0)
				{
					writer.CommitChild();
				}
				else
				{
					writer.CancelChild(num);
				}
			}
		}, stackItemsCanChange: false);
		writer.WriteUint32(2151963051u, items.ToArray());
		return writer.WriteInt32(141312645u, mMaxInventoryCapacity);
	}

	public bool ImportContent(ResKeyTable resKeyTable, ObjectIdTable objIdTable, IPropertyStreamReader reader)
	{
		DestroyItems();
		Owner.InventoryComp.InventoryUIModel.ClearInvalidItemStacks();
		if (!reader.ReadUint32(2151963051u, out var values))
		{
			return false;
		}
		uint[] array = values;
		foreach (uint num in array)
		{
			IGameObject gameObject = GameObject.GetObject<IGameObject>(objIdTable[(int)num]);
			if (gameObject == null)
			{
				continue;
			}
			IPropertyStreamReader child = reader.GetChild(num);
			if (child != null)
			{
				bool flag = true;
				try
				{
					if (gameObject is Urnstone urnstone)
					{
						flag = urnstone.ImportContent(resKeyTable, objIdTable, child, Owner);
					}
					else if (gameObject is IPhoneCell)
					{
						if (AmountIn<IPhoneCell>() == 1)
						{
							flag = false;
						}
					}
					else
					{
						flag = gameObject.ImportContent(resKeyTable, objIdTable, child);
					}
				}
				catch (Exception)
				{
					flag = false;
				}
				if (!flag)
				{
					gameObject.Destroy();
					continue;
				}
			}
			if (!TryToAdd(gameObject, testPurge: false))
			{
				gameObject.Destroy();
			}
		}
		reader.ReadInt32(141312645u, out mMaxInventoryCapacity, 0);
		return true;
	}

	[Conditional("INVENTORY_DEBUG")]
	public void ValidateInventory()
	{
		Dictionary<ObjectGuid, InventoryItem> dictionary = new Dictionary<ObjectGuid, InventoryItem>();
		List<uint> list = null;
		foreach (KeyValuePair<uint, InventoryStack> mItem in mItems)
		{
			uint key = mItem.Key;
			ListSorted<InventoryItem> list2 = mItem.Value.List;
			if (!IsValidStack(list2))
			{
				if (list == null)
				{
					list = new List<uint>();
				}
				list.Add(key);
				continue;
			}
			foreach (InventoryItem item in list2)
			{
				if (!item.Object.HasBeenDestroyed)
				{
					ObjectGuid objectId = item.Object.ObjectId;
					dictionary.Add(objectId, item);
					_ = item.Object.ItemComp;
				}
			}
		}
		if (list == null)
		{
			return;
		}
		foreach (uint item2 in list)
		{
			foreach (InventoryItem item3 in mItems[item2].List)
			{
				item3.Object.Destroy();
			}
			mItems.Remove(item2);
		}
	}

	internal List<Ingredient> GetCookableIngredients()
	{
		List<Ingredient> list = new List<Ingredient>();
		foreach (InventoryStack value in mItems.Values)
		{
			if (!(value.List[0].Object is Ingredient plantableObject) || PlantHelper.IsSeed(plantableObject))
			{
				continue;
			}
			int num = 0;
			int num2 = 0;
			while (num < 3 && num2 < value.List.Count)
			{
				if (!value.List[num2].InUse)
				{
					list.Add(value.List[num2].Object as Ingredient);
					num++;
				}
				num2++;
			}
		}
		return list;
	}

	public IGameObject FindAlchemyIngredient(AlchemyRecipe.AlchemyIngredientInfo ingredientInfo, bool checkInUse)
	{
		IGameObject result = null;
		int num = int.MaxValue;
		bool flag = ingredientInfo.mIngredientName == "Any";
		foreach (InventoryStack value in mItems.Values)
		{
			if (checkInUse && value.InUse)
			{
				continue;
			}
			IAlchemyIngredient alchemyIngredient = value.List[0].Object as IAlchemyIngredient;
			Ingredient ingredient = value.List[0].Object as Ingredient;
			if (ingredientInfo.mIngredientType == AlchemyRecipe.AlchemyIngredientType.Mushroom && ingredient != null)
			{
				foreach (InventoryItem item in value.List)
				{
					alchemyIngredient = item.Object as IAlchemyIngredient;
					if (item.Object is Ingredient { Data: not null } ingredient2 && alchemyIngredient != null && alchemyIngredient.Cost < num && ingredient2.Data.IsMushrooms)
					{
						num = alchemyIngredient.Cost;
						result = item.Object;
					}
				}
			}
			else
			{
				if (alchemyIngredient == null || ingredientInfo.mIngredientType != alchemyIngredient.AlchemyIngredientType)
				{
					continue;
				}
				if (flag)
				{
					foreach (InventoryItem item2 in value.List)
					{
						if (item2.Object is IAlchemyIngredient alchemyIngredient2 && alchemyIngredient2.Cost < num)
						{
							num = alchemyIngredient2.Cost;
							result = item2.Object;
						}
					}
				}
				else
				{
					if (!(alchemyIngredient.IngredientTypeName == ingredientInfo.mIngredientName))
					{
						continue;
					}
					foreach (InventoryItem item3 in value.List)
					{
						if (!(item3.Object is IAlchemyIngredient alchemyIngredient3) || (checkInUse && item3.InUse))
						{
							continue;
						}
						if (ingredientInfo.mIngredientType == AlchemyRecipe.AlchemyIngredientType.Gem)
						{
							if (string.IsNullOrEmpty(ingredientInfo.mData1) || alchemyIngredient3.IsMatchingCut(ingredientInfo.mData1))
							{
								return item3.Object;
							}
							continue;
						}
						if (ingredientInfo.mIngredientType == AlchemyRecipe.AlchemyIngredientType.Metal)
						{
							if (!ingredientInfo.mBoolData1 || alchemyIngredient3.IsMatchingCut("smelted"))
							{
								return item3.Object;
							}
							continue;
						}
						return item3.Object;
					}
				}
			}
		}
		if (flag)
		{
			return result;
		}
		return null;
	}

	public static bool ObjectHasInventory(IGameObject obj, object customData)
	{
		if (obj != null)
		{
			return obj.Inventory != null;
		}
		return false;
	}

	public void TurnOfMP3()
	{
		foreach (InventoryStack value in mItems.Values)
		{
			foreach (InventoryItem item in value.List)
			{
				if (item.Object is IPortableMp3Player portableMp3Player)
				{
					portableMp3Player.StopMusic();
				}
			}
		}
	}

	public void MuteMP3()
	{
		foreach (InventoryStack value in mItems.Values)
		{
			foreach (InventoryItem item in value.List)
			{
				if (item.Object is IPortableMp3Player portableMp3Player)
				{
					portableMp3Player.MutePlayer();
				}
			}
		}
	}

	public void UnmuteMP3()
	{
		foreach (InventoryStack value in mItems.Values)
		{
			foreach (InventoryItem item in value.List)
			{
				if (item.Object is IPortableMp3Player portableMp3Player)
				{
					portableMp3Player.SetVolume();
				}
			}
		}
	}

	public IComputer FindUsableLaptop()
	{
		List<IComputer> list = FindAll<IComputer>(checkInUse: false);
		foreach (IComputer item in list)
		{
			if (!(item is IFutureObject) && !item.Repairable.Broken)
			{
				return item;
			}
		}
		return null;
	}
}
