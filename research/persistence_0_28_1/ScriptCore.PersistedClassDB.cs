using System;
using System.Collections;
using Sims3.SimIFace;

namespace ScriptCore
{
	internal class PersistedClassDB : IPersistClassDB
	{
		private ArrayList mClassesInOrder = new ArrayList();

		private Hashtable mClasses = new Hashtable();

		public ICollection ClassesInOrder
		{
			get
			{
				return mClassesInOrder;
			}
		}

		public int GetPersistedClassRef(Type type)
		{
			PersistedClass persistedClass = (PersistedClass)mClasses[type];
			if (persistedClass == null && !mClasses.ContainsKey(type))
			{
				persistedClass = new PersistedClass();
				mClasses.Add(type, persistedClass);
				persistedClass.InitMinimal(type);
			}
			if (persistedClass.mIndex < 0)
			{
				persistedClass.mIndex = mClassesInOrder.Count;
				mClassesInOrder.Add(persistedClass);
			}
			return persistedClass.mIndex;
		}

		public PersistedClass GetPersistedClass(Type type, bool requireClassReference)
		{
			PersistedClass persistedClass = (PersistedClass)mClasses[type];
			if (persistedClass == null && !mClasses.ContainsKey(type))
			{
				persistedClass = new PersistedClass();
				mClasses.Add(type, persistedClass);
			}
			if (!persistedClass.mPersistabilityTested)
			{
				persistedClass.Init(type, this);
			}
			if (!persistedClass.mPersistable)
			{
				return null;
			}
			if (requireClassReference)
			{
				if (persistedClass.mIndex < 0)
				{
					persistedClass.mIndex = mClassesInOrder.Count;
					mClassesInOrder.Add(persistedClass);
				}
				if (persistedClass.mFields == null)
				{
					persistedClass.InitFieldList(this);
				}
			}
			return persistedClass;
		}

		public bool IsPersistable(Type type)
		{
			PersistedTypeCode persistedTypeCode = Persist.GetPersistedTypeCode(type, this);
			return persistedTypeCode != PersistedTypeCode.Null;
		}
	}
}
