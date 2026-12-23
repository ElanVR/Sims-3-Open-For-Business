using System;

namespace Sims3.SimIFace
{
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Field | AttributeTargets.Event | AttributeTargets.Interface | AttributeTargets.Delegate, AllowMultiple = true, Inherited = true)]
	public class PersistableAttribute : Attribute
	{
		public bool Persistable;

		public bool UseLength;

		public Type FormatterType;

		public PersistableAttribute()
		{
			Persistable = true;
		}

		public PersistableAttribute(bool persistable)
		{
			Persistable = persistable;
		}
	}
}
