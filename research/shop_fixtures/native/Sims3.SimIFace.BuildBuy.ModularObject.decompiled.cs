using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Sims3.SimIFace.CustomContent;

namespace Sims3.SimIFace.BuildBuy;

[ComVisible(false)]
public sealed class ModularObject
{
	private uint mHandle;

	private static IModularObject gModularObject;

	static ModularObject()
	{
		gModularObject = AppDomain.CurrentDomain.GetData("CTProductModularObject") as IModularObject;
	}

	public ModularObject(ResourceKey key)
	{
		mHandle = gModularObject.LoadModularObject(key);
	}

	~ModularObject()
	{
		if (mHandle != 0)
		{
			gModularObject.FreeModularObject(mHandle);
			mHandle = 0u;
		}
	}

	public ResourceKey[] GetResourceKeys()
	{
		if (mHandle != 0)
		{
			ResKeyTable resourceKeys = gModularObject.GetResourceKeys(mHandle);
			List<ResourceKey> list = new List<ResourceKey>();
			foreach (ResourceKey key in resourceKeys.KeyList)
			{
				list.Add(key);
			}
			return list.ToArray();
		}
		return new ResourceKey[0];
	}

	public ushort GetModularObjectType()
	{
		if (mHandle != 0)
		{
			return gModularObject.GetModularObjectType(mHandle);
		}
		return 0;
	}
}
