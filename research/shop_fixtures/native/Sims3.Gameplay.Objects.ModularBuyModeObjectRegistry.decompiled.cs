using System.Collections.Generic;
using Sims3.Gameplay.Interfaces;
using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;
using Sims3.SimIFace.CAS;
using Sims3.UI;

namespace Sims3.Gameplay.Objects;

public static class ModularBuyModeObjectRegistry
{
	private static Dictionary<ResourceKey, ResourceKey[]> sKeyTables;

	public static VoidEventHandler PostLoad;

	public static VoidEventHandler PreExit;

	public static void Init()
	{
		UIManager.NewContentInstalled += NewContentAdded;
		RefreshKeyTable();
	}

	private static void NewContentAdded(string message)
	{
		RefreshKeyTable();
	}

	private static void RefreshKeyTable()
	{
		Dictionary<ResourceKey, ResourceKey> dictionary = new Dictionary<ResourceKey, ResourceKey>();
		sKeyTables = new Dictionary<ResourceKey, ResourceKey[]>();
		KeySearch keySearch = new KeySearch(3482995406u);
		foreach (ResourceKey item in keySearch)
		{
			ModularObject modularObject = new ModularObject((ResourceKey)keySearch.Current);
			ResourceKey[] resourceKeys = modularObject.GetResourceKeys();
			ResourceKey[] array = resourceKeys;
			foreach (ResourceKey resourceKey in array)
			{
				if (!(resourceKey == ResourceKey.kInvalidResourceKey))
				{
					if (sKeyTables.ContainsKey(resourceKey))
					{
						ResourceKey[] array2 = sKeyTables[resourceKey];
						_ = array2[0];
						_ = dictionary[array2[0]];
					}
					else
					{
						sKeyTables[resourceKey] = resourceKeys;
						dictionary[resourceKey] = item;
					}
				}
			}
		}
	}

	public static void PostWorldLoadFixup()
	{
		if (PostLoad != null)
		{
			PostLoad();
		}
	}

	public static void PostWorldShutdownFixup()
	{
		if (PreExit != null)
		{
			PreExit();
		}
	}

	public static ResourceKey[] GetKeyTable(IGameObject obj)
	{
		if (obj == null || sKeyTables == null)
		{
			return null;
		}
		if (!sKeyTables.TryGetValue(obj.GetResourceKey(), out var value))
		{
			return null;
		}
		return value;
	}

	public static ResourceKey[] GetKeyTable(ResourceKey key)
	{
		return new ResourceKey[0];
	}

	public static ResourceKey GetBaseKey(IGameObject obj)
	{
		if (obj == null)
		{
			return ResourceKey.kInvalidResourceKey;
		}
		if (sKeyTables == null)
		{
			obj.GetResourceKey();
		}
		if (!sKeyTables.TryGetValue(obj.GetResourceKey(), out var value) || value.Length == 0)
		{
			return obj.GetResourceKey();
		}
		return value[0];
	}

	public static bool IsNativeSection<UnitType>(IModularBuyModeObject<UnitType> unit) where UnitType : class, IModularBuyModeObject<UnitType>
	{
		ResourceKey resourceKey = unit.GetResourceKey();
		ResourceKey[] keyTable = GetKeyTable(unit);
		if (keyTable == null)
		{
			return false;
		}
		if (keyTable.Length <= unit.Section)
		{
			return false;
		}
		return resourceKey == keyTable[unit.Section];
	}
}
