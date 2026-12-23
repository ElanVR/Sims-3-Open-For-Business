using System;
using System.Collections.Generic;
using System.Reflection;

namespace Sims3.SimIFace
{
	[Persistable(FormatterType = typeof(PersistStaticFormatter))]
	public class PersistStatic
	{
		internal struct PersistVariableDesc
		{
			public Type mDeclaringType;

			public string mFieldName;
		}

		internal struct PersistVariable : IPersistable
		{
			public RuntimeFieldHandle mField;

			public PersistVariable(RuntimeFieldHandle fieldHandle)
			{
				mField = fieldHandle;
			}

			public void Read(FastStreamReader reader, IPersistReader persistReader)
			{
				Type type = (Type)persistReader.ReadReference();
				string name = reader.ReadString();
				object value = persistReader.ReadReference();
				if (type == null)
				{
					return;
				}
				FieldInfo fieldInfo = null;
				fieldInfo = type.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (fieldInfo != null && fieldInfo.IsStatic && IsFieldSerializable(fieldInfo))
				{
					try
					{
						fieldInfo.SetValue(null, value);
					}
					catch (ArgumentException)
					{
					}
				}
			}

			public void Write(FastStreamWriter writer, IPersistWriter persistWriter)
			{
				FieldInfo fieldFromHandle = FieldInfo.GetFieldFromHandle(mField);
				Type declaringType = fieldFromHandle.DeclaringType;
				persistWriter.WriteReference(declaringType);
				writer.Write(fieldFromHandle.Name);
				object value = fieldFromHandle.GetValue(null);
				if (persistWriter.WriteReference(value))
				{
				}
			}
		}

		public static bool MainMenuLoading = true;

		private static readonly PersistStatic sSingleton = new PersistStatic();

		internal static List<PersistVariable> sPersistList;

		public static PersistStatic Singleton
		{
			get
			{
				return sSingleton;
			}
		}

		public static void GameplayInitialize()
		{
			LoadSaveManager.ObjectGroupCreated += LoadSaveManager_ObjectGroupCreated;
			sPersistList = new List<PersistVariable>();
			if (CacheManager.IsCachingEnabled)
			{
				object obj = CacheManager.LoadTuningData("PersistStatic");
				if (obj != null)
				{
					PersistVariableDesc[] array = obj as PersistVariableDesc[];
					if (array != null)
					{
						int num = array.Length;
						bool flag = true;
						sPersistList.Capacity = num;
						for (int i = 0; i < num; i++)
						{
							PersistVariableDesc persistVariableDesc = array[i];
							if (persistVariableDesc.mDeclaringType == null)
							{
								flag = false;
								break;
							}
							FieldInfo field = persistVariableDesc.mDeclaringType.GetField(persistVariableDesc.mFieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
							if (field == null)
							{
								flag = false;
								break;
							}
							sPersistList.Add(new PersistVariable(field.FieldHandle));
						}
						if (flag)
						{
							return;
						}
						sPersistList.Clear();
					}
				}
			}
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			Assembly[] array2 = assemblies;
			foreach (Assembly assembly in array2)
			{
				if (assembly.GetCustomAttributes(typeof(PersistableStaticAttribute), true).Length == 0)
				{
					continue;
				}
				AssemblyName assemblyName = new AssemblyName(assembly.FullName);
				string name = assemblyName.Name;
				Type[] array3 = null;
				try
				{
					array3 = assembly.GetTypes();
				}
				catch (Exception)
				{
					throw new ApplicationException("PersistableStatic: GetTypes failed for '" + name + "' - this assembly may be dependent on another that was not loaded");
				}
				Type[] array4 = array3;
				foreach (Type type in array4)
				{
					FieldInfo[] fields = type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
					FieldInfo[] array5 = fields;
					foreach (FieldInfo fieldInfo in array5)
					{
						if (IsFieldSerializable(fieldInfo))
						{
							sPersistList.Add(new PersistVariable(fieldInfo.FieldHandle));
						}
					}
				}
			}
			if (CacheManager.IsCachingEnabled)
			{
				int count = sPersistList.Count;
				PersistVariableDesc[] array6 = new PersistVariableDesc[count];
				for (int m = 0; m < count; m++)
				{
					FieldInfo fieldFromHandle = FieldInfo.GetFieldFromHandle(sPersistList[m].mField);
					array6[m].mDeclaringType = fieldFromHandle.DeclaringType;
					array6[m].mFieldName = fieldFromHandle.Name;
				}
				CacheManager.SaveTuningData("PersistStatic", array6);
			}
		}

		private static void LoadSaveManager_ObjectGroupCreated(IScriptObjectGroup group)
		{
			if (group == LoadSaveManager.GetGlobalObjectGroup())
			{
				group.AttachObject(sSingleton);
			}
		}

		private static bool IsFieldSerializable(FieldInfo fieldInfo)
		{
			object[] customAttributes = fieldInfo.GetCustomAttributes(typeof(PersistableStaticAttribute), true);
			if (customAttributes.Length > 0)
			{
				if (!MainMenuLoading)
				{
					PersistableStaticAttribute persistableStaticAttribute = customAttributes[0] as PersistableStaticAttribute;
					if (persistableStaticAttribute.LoadFromMainMenuOnly)
					{
						return false;
					}
				}
				return true;
			}
			return false;
		}
	}
}
