using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Sims3.SimIFace;

namespace ScriptCore
{
	internal class PersistedClass : IPersistFormatter
	{
		private enum TypeCode : byte
		{
			BaseType = 0,
			Pointer = 1,
			ByRef = 2,
			Vector = 3,
			AnonymousBaseType = 4,
			Array = 16,
			Generic = 32
		}

		private enum FieldPersistability
		{
			Yes,
			No,
			Enforced
		}

		internal static PersistedFieldInfo[] sEmptyFields = new PersistedFieldInfo[0];

		public int mIndex = -1;

		public bool mPersistable;

		public bool mPersistabilityTested;

		public bool mHasGroupAffinity;

		public bool mCustomFormatterRequiresProtection;

		public string mFullName;

		public Type mType;

		public ReflectionTypeFlags mTypeFlags;

		public ConstructorInfo mCtor;

		public PersistedFieldInfo[] mFields;

		public PersistFastField[] mFastFields;

		public uint mMaxFastFieldsSize;

		public IPersistFormatter mCustomFormatter;

		public IPersistGroupMarshaler mGroupMarshaler;

		public override string ToString()
		{
			return mFullName;
		}

		public void InitMinimal(Type type)
		{
			mFullName = type.FullName;
			mType = type;
			mTypeFlags = (ReflectionTypeFlags)Reflection.Reflection_GetTypeClassification(type);
		}

		public bool Init(Type type, PersistedClassDB pclassDB)
		{
			mFullName = type.FullName;
			mType = type;
			mPersistabilityTested = true;
			if (type.Name.StartsWith("<"))
			{
				Type declaringType = type.DeclaringType;
				int num = 0;
				Type[] nestedTypes = declaringType.GetNestedTypes(BindingFlags.DeclaredOnly | BindingFlags.NonPublic);
				foreach (Type type2 in nestedTypes)
				{
					if (type2.IsClass && type2.Name.StartsWith("<"))
					{
						num++;
					}
				}
				if (num > 1)
				{
					mPersistable = false;
					return false;
				}
				mPersistable = true;
			}
			CheckGroupAffinity();
			mTypeFlags = (ReflectionTypeFlags)Reflection.Reflection_GetTypeClassification(type);
			bool flag = true;
			bool flag2 = false;
			for (Type type3 = type; type3 != null; type3 = type3.BaseType)
			{
				object[] customAttributes = type3.GetCustomAttributes(typeof(PersistableAttribute), false);
				if (customAttributes.Length > 0)
				{
					PersistableAttribute persistableAttribute = (PersistableAttribute)customAttributes[0];
					if (!persistableAttribute.Persistable)
					{
						return false;
					}
					flag = persistableAttribute.UseLength;
					if (persistableAttribute.FormatterType != null)
					{
						mCustomFormatterRequiresProtection = flag;
						object obj = persistableAttribute.FormatterType.GetConstructor(Type.EmptyTypes).Invoke(null);
						IGenericPersistFormatter genericPersistFormatter = obj as IGenericPersistFormatter;
						if (genericPersistFormatter != null)
						{
							mCustomFormatter = genericPersistFormatter.CreatePersistFormatter(mType);
						}
						else
						{
							mCustomFormatter = (IPersistFormatter)obj;
						}
						mFields = sEmptyFields;
						mPersistable = true;
						return true;
					}
					mPersistable = true;
					flag2 = true;
					if ((mTypeFlags & ReflectionTypeFlags.IsEnum) != 0)
					{
						mFields = sEmptyFields;
					}
					break;
				}
			}
			if (Reflection.Reflection_IsTypeAssignableFrom(typeof(IPersistable), mType))
			{
				mCustomFormatter = this;
				mCustomFormatterRequiresProtection = flag;
				mFields = sEmptyFields;
				mPersistable = true;
				return true;
			}
			if (mCustomFormatter == null)
			{
				if (Reflection.Reflection_IsTypeAssignableFrom(typeof(Delegate), mType))
				{
					mCustomFormatter = BCLDefaultFormatter.CreatePersistFormatter(mType, (mTypeFlags & ReflectionTypeFlags.IsGenericType) != 0, pclassDB);
					mPersistable = true;
					mFields = sEmptyFields;
					return true;
				}
				if (!mPersistable)
				{
					mCustomFormatter = BCLDefaultFormatter.CreatePersistFormatter(mType, (mTypeFlags & ReflectionTypeFlags.IsGenericType) != 0, pclassDB);
					if (mCustomFormatter != null)
					{
						mPersistable = true;
						mFields = sEmptyFields;
						return true;
					}
				}
			}
			if ((mTypeFlags & ReflectionTypeFlags.IsValueType) != 0)
			{
				if ((mTypeFlags & ReflectionTypeFlags.IsEnum) != 0)
				{
					mFields = sEmptyFields;
				}
				mPersistable = true;
				return true;
			}
			if (mPersistable && mCustomFormatter == null && (mTypeFlags & ReflectionTypeFlags.IsInterface) == 0 && (mTypeFlags & ReflectionTypeFlags.IsAbstract) == 0)
			{
				ConstructorInfo constructor = mType.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
				if (constructor == null)
				{
					mPersistable = false;
				}
			}
			if (!mPersistable)
			{
				return false;
			}
			return true;
		}

		public void InitFieldList(PersistedClassDB pclassDB)
		{
			if (mFields != null)
			{
				return;
			}
			List<PersistedFieldInfo> list = new List<PersistedFieldInfo>();
			FieldInfo[] fields = mType.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			PersistedFieldInfo item = default(PersistedFieldInfo);
			List<PersistFastField> list2 = new List<PersistFastField>();
			FieldInfo[] array = fields;
			foreach (FieldInfo fieldInfo in array)
			{
				Type fieldType = fieldInfo.FieldType;
				ReflectionTypeFlags typeFlags = (ReflectionTypeFlags)Reflection.Reflection_GetTypeClassification(fieldType);
				Type unnullifiedType = Persist.GetUnnullifiedType(fieldType, typeFlags);
				EventInfo eventForField = GetEventForField(fieldInfo);
				ReflectionTypeFlags typeFlags2 = ReflectionTypeFlags.None;
				PersistedTypeCode persistedTypeCode = Persist.GetPersistedTypeCode(unnullifiedType, ref typeFlags2, pclassDB);
				FieldPersistability fieldPersistability = IsFieldPersistable((eventForField != null) ? ((MemberInfo)eventForField) : ((MemberInfo)fieldInfo));
				if (fieldPersistability == FieldPersistability.No)
				{
					continue;
				}
				switch (persistedTypeCode)
				{
				case PersistedTypeCode.Null:
					if (fieldPersistability != FieldPersistability.Enforced)
					{
					}
					continue;
				case PersistedTypeCode.ObjectInst:
					if ((typeFlags2 & ReflectionTypeFlags.IsValueType) != 0 && !Persist.IsNullableType(fieldType, typeFlags))
					{
						PersistedClass persistedClass = pclassDB.GetPersistedClass(unnullifiedType, false);
						if (persistedClass.mCustomFormatter != null && persistedClass.mCustomFormatterRequiresProtection)
						{
							persistedTypeCode = PersistedTypeCode.ProtectedObjectInst;
						}
					}
					else
					{
						persistedTypeCode = PersistedTypeCode.ObjectRef;
					}
					break;
				case PersistedTypeCode.ArrayInst:
					persistedTypeCode = PersistedTypeCode.ObjectRef;
					break;
				}
				item.mCode = persistedTypeCode;
				item.mFullName = fieldInfo.Name;
				item.mFieldInfo = fieldInfo;
				list.Add(item);
				list2.Add(new PersistFastField
				{
					mPersistedTypeCode = (uint)persistedTypeCode,
					mRuntimeFieldHandleOrOffset = fieldInfo.FieldHandle.Value
				});
			}
			if (list2.Count > 0)
			{
				mFastFields = list2.ToArray();
				mMaxFastFieldsSize = PersistImports.Serializer_LookupFieldOffsets(mFastFields);
				int count = list.Count;
				mFields = new PersistedFieldInfo[count];
				list2.Clear();
				int num = 0;
				for (int j = 0; j < count; j++)
				{
					if ((int)mFastFields[j].mRuntimeFieldHandleOrOffset >= 0)
					{
						mFields[num] = list[j];
						list2.Add(mFastFields[j]);
						num++;
					}
				}
				for (int k = 0; k < count; k++)
				{
					if ((int)mFastFields[k].mRuntimeFieldHandleOrOffset < 0)
					{
						mFields[num++] = list[k];
					}
				}
				list.RemoveRange(num, count - num);
				mFastFields = list2.ToArray();
			}
			else
			{
				mFields = list.ToArray();
			}
		}

		public void Read(FastStreamReader reader, int version)
		{
			if (version >= 768)
			{
				StringBuilder stringBuilder = new StringBuilder();
				mType = ReadEncodedType(reader, stringBuilder);
				mFullName = stringBuilder.ToString();
			}
			else
			{
				mFullName = reader.ReadString();
				mType = Persist.GetTypeByUnqualifiedName(mFullName);
			}
			mPersistable = false;
			int num = ((version >= 512) ? Persist.ReadCompressedInt(reader) : reader.ReadInt32());
			if (num >= 0)
			{
				mFields = new PersistedFieldInfo[num];
				for (int i = 0; i < mFields.Length; i++)
				{
					mFields[i].mFullName = reader.ReadString();
					mFields[i].mCode = (PersistedTypeCode)reader.ReadByte();
				}
			}
			if (num < 0)
			{
				CheckGroupAffinity();
				if (mType != null)
				{
				}
			}
			else
			{
				if (mType == null)
				{
					return;
				}
				mTypeFlags = (ReflectionTypeFlags)Reflection.Reflection_GetTypeClassification(mType);
				if ((mTypeFlags & ReflectionTypeFlags.IsInterface) != 0 || ((mTypeFlags & ReflectionTypeFlags.IsClass) == 0 && (mTypeFlags & ReflectionTypeFlags.IsValueType) == 0))
				{
					return;
				}
				mCtor = mType.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
				CheckGroupAffinity();
				if (Reflection.Reflection_IsTypeAssignableFrom(typeof(IPersistable), mType))
				{
					mCustomFormatter = this;
					mPersistable = true;
					return;
				}
				mPersistable = (mTypeFlags & ReflectionTypeFlags.IsValueType) != 0;
				for (Type baseType = mType; baseType != null; baseType = baseType.BaseType)
				{
					object[] customAttributes = baseType.GetCustomAttributes(typeof(PersistableAttribute), false);
					if (customAttributes.Length > 0)
					{
						PersistableAttribute persistableAttribute = (PersistableAttribute)customAttributes[0];
						if (!persistableAttribute.Persistable)
						{
							mCtor = null;
							mPersistable = false;
							return;
						}
						if (persistableAttribute.FormatterType != null)
						{
							object obj = persistableAttribute.FormatterType.GetConstructor(Type.EmptyTypes).Invoke(null);
							IGenericPersistFormatter genericPersistFormatter = obj as IGenericPersistFormatter;
							if (genericPersistFormatter != null)
							{
								mCustomFormatter = genericPersistFormatter.CreatePersistFormatter(mType);
							}
							else
							{
								mCustomFormatter = (IPersistFormatter)obj;
							}
							mFields = sEmptyFields;
							mPersistable = true;
							return;
						}
						mPersistable = true;
					}
				}
				if (Reflection.Reflection_IsTypeAssignableFrom(typeof(Delegate), mType))
				{
					mCustomFormatter = BCLDefaultFormatter.CreatePersistFormatter(mType, (mTypeFlags & ReflectionTypeFlags.IsGenericType) != 0, null);
					mPersistable = true;
				}
				else if (!mPersistable)
				{
					mCustomFormatter = BCLDefaultFormatter.CreatePersistFormatter(mType, (mTypeFlags & ReflectionTypeFlags.IsGenericType) != 0, null);
					if (mCustomFormatter != null)
					{
						mPersistable = true;
					}
					else if (mType.Name.StartsWith("<"))
					{
						mPersistable = true;
					}
				}
				if (mCustomFormatter == null && (mTypeFlags & ReflectionTypeFlags.IsAbstract) != 0)
				{
					return;
				}
				List<PersistFastField> list = new List<PersistFastField>();
				bool flag = true;
				for (int j = 0; j < mFields.Length; j++)
				{
					string fieldName = mFields[j].mFullName;
					FieldInfo fieldInfo = Persist.LookupField(mType, fieldName);
					if (fieldInfo == null)
					{
						flag = false;
						continue;
					}
					EventInfo eventForField = GetEventForField(fieldInfo);
					FieldPersistability fieldPersistability = IsFieldPersistable((eventForField != null) ? ((MemberInfo)eventForField) : ((MemberInfo)fieldInfo));
					if (fieldPersistability == FieldPersistability.No)
					{
						flag = false;
						continue;
					}
					Type fieldType = fieldInfo.FieldType;
					ReflectionTypeFlags typeFlags = ReflectionTypeFlags.None;
					PersistedTypeCode persistedTypeCode = Persist.GetPersistedTypeCode(fieldType, ref typeFlags, null);
					if (persistedTypeCode == PersistedTypeCode.Null)
					{
						int num4 = 2;
						flag = false;
						continue;
					}
					if (version < 1280 && persistedTypeCode == PersistedTypeCode.ResourceKeyInst)
					{
						persistedTypeCode = PersistedTypeCode.ObjectInst;
					}
					if ((persistedTypeCode == PersistedTypeCode.ObjectInst && ((typeFlags & ReflectionTypeFlags.IsValueType) == 0 || Persist.IsNullableType(fieldType, typeFlags))) || persistedTypeCode == PersistedTypeCode.ArrayInst)
					{
						persistedTypeCode = PersistedTypeCode.ObjectRef;
					}
					PersistedTypeCode mCode = mFields[j].mCode;
					switch (persistedTypeCode)
					{
					case PersistedTypeCode.ObjectInst:
						switch (mCode)
						{
						case PersistedTypeCode.ProtectedObjectInst:
							persistedTypeCode = PersistedTypeCode.ProtectedObjectInst;
							break;
						case PersistedTypeCode.BrokenProtectedObjectInst:
							persistedTypeCode = PersistedTypeCode.BrokenProtectedObjectInst;
							break;
						}
						break;
					case PersistedTypeCode.ProtectedObjectInst:
						if (mCode == PersistedTypeCode.BrokenProtectedObjectInst)
						{
							persistedTypeCode = mCode;
						}
						break;
					case PersistedTypeCode.EnumInst:
						if (mCode == PersistedTypeCode.BrokenEnumInst)
						{
							persistedTypeCode = mCode;
						}
						break;
					}
					if (persistedTypeCode == mCode)
					{
						mFields[j].mFieldInfo = fieldInfo;
						if (flag)
						{
							list.Add(new PersistFastField
							{
								mPersistedTypeCode = (uint)persistedTypeCode,
								mRuntimeFieldHandleOrOffset = fieldInfo.FieldHandle.Value
							});
						}
					}
					else
					{
						flag = false;
					}
				}
				PersistFastField[] array = list.ToArray();
				PersistImports.Serializer_LookupFieldOffsets(array);
				for (int k = 0; k < array.Length; k++)
				{
					if ((int)array[k].mRuntimeFieldHandleOrOffset < 0)
					{
						PersistFastField[] array2 = new PersistFastField[k];
						Array.Copy(array, array2, k);
						array = array2;
						break;
					}
				}
				int num2 = array.Length;
				if (num2 > 0)
				{
					mFastFields = array;
					int num3 = mFields.Length - num2;
					PersistedFieldInfo[] destinationArray = new PersistedFieldInfo[num3];
					Array.Copy(mFields, num2, destinationArray, 0, num3);
					mFields = destinationArray;
				}
			}
		}

		public void Write(FastStreamWriter writer)
		{
			WriteEncodedType(writer, mType);
			if (mFields == null)
			{
				Persist.WriteCompressedInt(writer, -1);
				return;
			}
			int num = mFields.Length;
			Persist.WriteCompressedInt(writer, num);
			for (int i = 0; i < num; i++)
			{
				writer.Write(mFields[i].mFullName);
				writer.Write((byte)mFields[i].mCode);
			}
		}

		private void WriteEncodedType(FastStreamWriter writer, Type type)
		{
			while (true)
			{
				ReflectionTypeFlags reflectionTypeFlags = (ReflectionTypeFlags)Reflection.Reflection_GetTypeClassification(type);
				if ((reflectionTypeFlags & ReflectionTypeFlags.IsArray) != 0)
				{
					int arrayRank = type.GetArrayRank();
					Type elementType = type.GetElementType();
					if (arrayRank == 1 && type == elementType.MakeArrayType())
					{
						writer.Write((byte)3);
					}
					else
					{
						writer.Write((byte)(16 + (arrayRank - 1)));
					}
					type = elementType;
					continue;
				}
				if ((reflectionTypeFlags & ReflectionTypeFlags.IsPointer) != 0)
				{
					writer.Write((byte)1);
					type = type.GetElementType();
					continue;
				}
				if ((reflectionTypeFlags & ReflectionTypeFlags.IsByRef) != 0)
				{
					writer.Write((byte)2);
					type = type.GetElementType();
					continue;
				}
				if ((reflectionTypeFlags & ReflectionTypeFlags.IsGenericType) == 0 || (reflectionTypeFlags & ReflectionTypeFlags.IsGenericTypeDefinition) != 0)
				{
					break;
				}
				Type[] genericArguments = type.GetGenericArguments();
				int num = genericArguments.Length;
				writer.Write((byte)(32 + (num - 1)));
				WriteEncodedType(writer, type.GetGenericTypeDefinition());
				for (int i = 0; i < num - 1; i++)
				{
					WriteEncodedType(writer, genericArguments[i]);
				}
				type = genericArguments[num - 1];
			}
			string name = type.Name;
			if (name.StartsWith("<"))
			{
				writer.Write((byte)4);
				Type declaringType = type.DeclaringType;
				writer.Write(declaringType.FullName);
			}
			else
			{
				writer.Write((byte)0);
				string fullName = type.FullName;
				writer.Write(fullName);
			}
		}

		private Type ReadEncodedType(FastStreamReader reader, StringBuilder readableName)
		{
			byte b = reader.ReadByte();
			switch (b)
			{
			case 0:
			{
				string text = reader.ReadString();
				if (readableName != null)
				{
					readableName.Append(text);
				}
				return Persist.GetTypeByUnqualifiedName(text);
			}
			case 2:
			{
				Type type4 = ReadEncodedType(reader, readableName);
				readableName.Append('&');
				if (type4 == null)
				{
					return null;
				}
				return type4.MakeByRefType();
			}
			case 1:
			{
				Type type3 = ReadEncodedType(reader, readableName);
				readableName.Append('*');
				if (type3 == null)
				{
					return null;
				}
				return type3.MakePointerType();
			}
			case 3:
			{
				Type type7 = ReadEncodedType(reader, readableName);
				readableName.Append("[]");
				if (type7 == null)
				{
					return null;
				}
				return type7.MakeArrayType();
			}
			case 4:
			{
				string text2 = reader.ReadString();
				Type typeByUnqualifiedName = Persist.GetTypeByUnqualifiedName(text2);
				if (typeByUnqualifiedName == null)
				{
					return null;
				}
				if (readableName != null)
				{
					readableName.Append(text2);
					readableName.Append("+<>");
				}
				Type type5 = null;
				Type[] nestedTypes = typeByUnqualifiedName.GetNestedTypes(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic);
				Type[] array2 = nestedTypes;
				foreach (Type type6 in array2)
				{
					if (type6.IsClass && type6.Name.StartsWith("<"))
					{
						if (type5 != null)
						{
							return null;
						}
						type5 = type6;
					}
				}
				return type5;
			}
			default:
				if ((b & 0xF0) == 16)
				{
					int num = (b & 0xF) + 1;
					Type type = ReadEncodedType(reader, readableName);
					readableName.Append('[');
					readableName.Append(',', num - 1);
					readableName.Append(']');
					if (type == null)
					{
						return null;
					}
					return type.MakeArrayType(num);
				}
				if ((b & 0xF0) == 32)
				{
					int num2 = (b & 0xF) + 1;
					Type[] array = new Type[num2];
					Type type2 = ReadEncodedType(reader, readableName);
					bool flag = type2 != null;
					readableName.Append('<');
					for (int i = 0; i < num2; i++)
					{
						if (i > 0)
						{
							readableName.Append(", ");
						}
						array[i] = ReadEncodedType(reader, readableName);
						if (array[i] == null)
						{
							flag = false;
						}
					}
					readableName.Append('>');
					if (flag)
					{
						if (type2.IsGenericTypeDefinition)
						{
							return type2.MakeGenericType(array);
						}
						return type2;
					}
					return null;
				}
				return null;
			}
		}

		private EventInfo GetEventForField(FieldInfo fieldInfo)
		{
			if (!fieldInfo.IsPrivate || !Reflection.Reflection_IsTypeAssignableFrom(typeof(Delegate), fieldInfo.FieldType))
			{
				return null;
			}
			return fieldInfo.DeclaringType.GetEvent(fieldInfo.Name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		}

		private FieldPersistability IsFieldPersistable(MemberInfo fieldInfo)
		{
			object[] customAttributes = fieldInfo.GetCustomAttributes(typeof(PersistableAttribute), false);
			if (customAttributes.Length == 0)
			{
				if (!Persist.RequireAllPersistable)
				{
					return FieldPersistability.Yes;
				}
				return FieldPersistability.Enforced;
			}
			PersistableAttribute persistableAttribute = (PersistableAttribute)customAttributes[0];
			if (!persistableAttribute.Persistable)
			{
				return FieldPersistability.No;
			}
			return FieldPersistability.Enforced;
		}

		private void CheckGroupAffinity()
		{
			if (!Reflection.Reflection_IsTypeAssignableFrom(typeof(IPersistGroupAffinity), mType))
			{
				return;
			}
			mHasGroupAffinity = true;
			object[] customAttributes = mType.GetCustomAttributes(typeof(PersistableGroupAttribute), false);
			if (customAttributes.Length > 0)
			{
				PersistableGroupAttribute persistableGroupAttribute = (PersistableGroupAttribute)customAttributes[0];
				Type marshalerType = persistableGroupAttribute.MarshalerType;
				ConstructorInfo constructor = marshalerType.GetConstructor(Type.EmptyTypes);
				if (constructor != null)
				{
					mGroupMarshaler = (IPersistGroupMarshaler)constructor.Invoke(null);
				}
			}
		}

		public object Precreate(FastStreamReader reader, IPersistReader persistReader, Type type)
		{
			if ((mTypeFlags & ReflectionTypeFlags.IsValueType) == ReflectionTypeFlags.IsValueType)
			{
				return Array.CreateInstance(mType, 1).GetValue(0);
			}
			return mCtor.Invoke(null);
		}

		public void Read(ref object obj, FastStreamReader reader, IPersistReader persistReader, Type type)
		{
			if (obj != null)
			{
				((IPersistable)obj).Read(reader, persistReader);
			}
		}

		public void Write(object obj, FastStreamWriter writer, IPersistWriter persistWriter)
		{
			((IPersistable)obj).Write(writer, persistWriter);
		}
	}
}
