using System;

namespace Sims3.SimIFace
{
	[AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Field, AllowMultiple = false)]
	public class PersistableStaticAttribute : Attribute
	{
		public readonly bool LoadFromMainMenuOnly;

		public readonly Type FormatterType;

		public PersistableStaticAttribute()
		{
			LoadFromMainMenuOnly = false;
		}

		public PersistableStaticAttribute(bool loadFromMainMenuOnly)
		{
			LoadFromMainMenuOnly = loadFromMainMenuOnly;
		}
	}
}
