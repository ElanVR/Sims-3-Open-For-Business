using System;
using System.Diagnostics;
using System.Reflection;
using Sims3.SimIFace;

namespace ScriptCore
{
	public class Persist
	{
		public static bool EnableTypeRemapping = true;

		public static readonly Type ResourceKeyType = typeof(ResourceKey);

		public static bool RequireAllPersistable = false;

		private static int sIndent = 0;

		public static event PersistedTypeMissingHandler TypeMissing;

		public static event PersistedTypeFoundHandler TypeFound;

		public static void WriteCompressedInt(FastStreamWriter writer, int v)
		{
			if ((uint)(v + 64) >= 128u)
			{
				if ((uint)(v + 8192) >= 16384u)
				{
					if ((uint)(v + 1048576) >= 2097152u)
					{
						if ((uint)(v + 134217728) >= 268435456u)
						{
							writer.Write((byte)((v >> 28) | 0x80));
						}
						writer.Write((byte)((v >> 21) | 0x80));
					}
					writer.Write((byte)((v >> 14) | 0x80));
				}
				writer.Write((byte)((v >> 7) | 0x80));
			}
			writer.Write((byte)(v & 0x7F));
		}

		public static int ReadCompressedInt(FastStreamReader reader)
		{
			int num = -1;
			int num2 = 0;
			byte b;
			do
			{
				b = reader.ReadByte();
				num2 = (num2 << 7) | (b & 0x7F);
				num <<= 7;
			}
			while ((b & 0x80) != 0);
			num >>= 1;
			return (num2 + num) ^ num;
		}

		public static int ReadBrokenCompressedInt(FastStreamReader reader)
		{
			int num = -1;
			int num2 = 0;
			while (true)
			{
				byte b = reader.ReadByte();
				num2 = (num2 << 7) | (b & 0x7F);
				num <<= 7;
				if ((b & 0x80) == 0)
				{
					break;
				}
				reader.ReadByte();
				reader.ReadByte();
				reader.ReadByte();
			}
			num >>= 1;
			return (num2 + num) ^ num;
		}

		public static void WriteCompressedUint(FastStreamWriter writer, uint v)
		{
			if (v >= 128)
			{
				if (v >= 16384)
				{
					if (v >= 2097152)
					{
						if (v >= 268435456)
						{
							writer.Write((byte)((v >> 28) | 0x80));
						}
						writer.Write((byte)((v >> 21) | 0x80));
					}
					writer.Write((byte)((v >> 14) | 0x80));
				}
				writer.Write((byte)((v >> 7) | 0x80));
			}
			writer.Write((byte)(v & 0x7F));
		}

		public static uint ReadCompressedUint(FastStreamReader reader)
		{
			uint num = 0u;
			byte b;
			do
			{
				b = reader.ReadByte();
				num = (num << 7) | (uint)(b & 0x7F);
			}
			while ((b & 0x80) != 0);
			return num;
		}

		public static Type GetTypeByUnqualifiedName(string name)
		{
			AppDomain currentDomain = AppDomain.CurrentDomain;
			Assembly[] assemblies = currentDomain.GetAssemblies();
			Type type = null;
			Assembly[] array = assemblies;
			foreach (Assembly assembly in array)
			{
				type = assembly.GetType(name);
				if (type == null)
				{
					continue;
				}
				if (EnableTypeRemapping && TypeFound != null)
				{
					Delegate[] invocationList = TypeFound.GetInvocationList();
					for (int j = 0; j < invocationList.Length; j++)
					{
						PersistedTypeFoundHandler persistedTypeFoundHandler = (PersistedTypeFoundHandler)invocationList[j];
						if (persistedTypeFoundHandler(ref type))
						{
							break;
						}
					}
					if (type == null)
					{
						continue;
					}
				}
				return type;
			}
			if (EnableTypeRemapping && TypeMissing != null)
			{
				Delegate[] invocationList2 = TypeMissing.GetInvocationList();
				for (int k = 0; k < invocationList2.Length; k++)
				{
					PersistedTypeMissingHandler persistedTypeMissingHandler = (PersistedTypeMissingHandler)invocationList2[k];
					Type type2 = persistedTypeMissingHandler(name);
					if (type2 != null)
					{
						return type2;
					}
				}
			}
			return null;
		}

		[Conditional("SIMS3_SERIALIZER_LOG_VERBOSE")]
		[Conditional("SIMS3_SERIALIZER_LOG_ENABLED")]
		internal static void LogIndentD()
		{
			sIndent += 4;
		}

		[Conditional("SIMS3_SERIALIZER_LOG_ENABLED")]
		[Conditional("SIMS3_SERIALIZER_LOG_VERBOSE")]
		internal static void LogUnindentD()
		{
			sIndent -= 4;
		}

		[Conditional("SIMS3_SERIALIZER_LOG_VERBOSE")]
		internal static void LogD(string format, params object[] args)
		{
		}

		[Conditional("SIMS3_SERIALIZER_LOG_ENABLED")]
		internal static void LogI(string format, params object[] args)
		{
		}

		[Conditional("EA_DEBUG")]
		[Conditional("EA_DEBUGRELEASE")]
		internal static void LogW(string format, params object[] args)
		{
		}

		[Conditional("EA_DEBUGRELEASE")]
		[Conditional("EA_DEBUG")]
		internal static void LogE(string format, params object[] args)
		{
		}

		[Conditional("EA_DEBUG")]
		[Conditional("EA_DEBUGRELEASE")]
		public static void LogX(string format, params object[] args)
		{
		}

		[Conditional("EA_DEBUG")]
		[Conditional("EA_DEBUGRELEASE")]
		public static void Break()
		{
			if (Debugger.IsAttached)
			{
				Debugger.Break();
			}
		}

		internal static Type MakeArrayType(Type type)
		{
			return Array.CreateInstance(type, 0).GetType();
		}

		internal static FieldInfo LookupField(Type objType, string fieldName)
		{
			FieldInfo fieldInfo = null;
			fieldInfo = objType.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (fieldInfo == null)
			{
				fieldInfo = RenameAttribute.FindFieldByOldName(objType, fieldName);
			}
			return fieldInfo;
		}

		internal static PersistedTypeCode GetPersistedTypeCode(Type type, PersistedClassDB pclassDB)
		{
			ReflectionTypeFlags typeFlags = ReflectionTypeFlags.None;
			return GetPersistedTypeCode(type, ref typeFlags, pclassDB);
		}

		internal static PersistedTypeCode GetPersistedTypeCode(Type type, ref ReflectionTypeFlags typeFlags, PersistedClassDB pclassDB)
		{
			typeFlags = (ReflectionTypeFlags)Reflection.Reflection_GetTypeClassification(type);
			if ((typeFlags & ReflectionTypeFlags.IsEnum) != 0)
			{
				if (pclassDB == null || pclassDB.GetPersistedClass(type, true) != null)
				{
					return PersistedTypeCode.EnumInst;
				}
				return PersistedTypeCode.Null;
			}
			switch (Type.GetTypeCode(type))
			{
			case TypeCode.Boolean:
				return PersistedTypeCode.Boolean;
			case TypeCode.Byte:
				return PersistedTypeCode.Byte;
			case TypeCode.Char:
				return PersistedTypeCode.Char;
			case TypeCode.DateTime:
				return PersistedTypeCode.DateTime;
			case TypeCode.Decimal:
				return PersistedTypeCode.Decimal;
			case TypeCode.Double:
				return PersistedTypeCode.Double;
			case TypeCode.Int16:
				return PersistedTypeCode.Int16;
			case TypeCode.Int32:
				return PersistedTypeCode.Int32;
			case TypeCode.Int64:
				return PersistedTypeCode.Int64;
			case TypeCode.SByte:
				return PersistedTypeCode.SByte;
			case TypeCode.Single:
				return PersistedTypeCode.Single;
			case TypeCode.String:
				return PersistedTypeCode.ObjectInst;
			case TypeCode.UInt16:
				return PersistedTypeCode.UInt16;
			case TypeCode.UInt32:
				return PersistedTypeCode.UInt32;
			case TypeCode.UInt64:
				return PersistedTypeCode.UInt64;
			case TypeCode.Object:
				if ((typeFlags & ReflectionTypeFlags.IsArray) != 0)
				{
					if (GetPersistedTypeCode(type.GetElementType(), pclassDB) == PersistedTypeCode.Null)
					{
						return PersistedTypeCode.Null;
					}
					return PersistedTypeCode.ArrayInst;
				}
				if ((typeFlags & ReflectionTypeFlags.IsValueType) != 0)
				{
					if (type == ResourceKeyType)
					{
						return PersistedTypeCode.ResourceKeyInst;
					}
					if (pclassDB == null || pclassDB.GetPersistedClass(type, false) != null)
					{
						return PersistedTypeCode.ObjectInst;
					}
				}
				else
				{
					if (Reflection.Reflection_IsTypeAssignableFrom(typeof(MethodInfo), type))
					{
						return PersistedTypeCode.MethodInst;
					}
					if (Reflection.Reflection_IsTypeAssignableFrom(typeof(Type), type))
					{
						return PersistedTypeCode.TypeInstOneBased;
					}
					if ((typeFlags & ReflectionTypeFlags.IsInterface) != 0)
					{
						if (pclassDB == null || pclassDB.GetPersistedClass(type, false) != null)
						{
							return PersistedTypeCode.ObjectInst;
						}
					}
					else if ((typeFlags & ReflectionTypeFlags.IsClass) != 0)
					{
						if (pclassDB == null || pclassDB.GetPersistedClass(type, false) != null)
						{
							return PersistedTypeCode.ObjectInst;
						}
						if (type == typeof(object))
						{
							return PersistedTypeCode.ObjectInst;
						}
					}
				}
				return PersistedTypeCode.Null;
			default:
				return PersistedTypeCode.Null;
			}
		}

		internal static bool CoerceToEnum(Type enumType, ref object obj)
		{
			switch (Type.GetTypeCode(obj.GetType()))
			{
			case TypeCode.SByte:
			case TypeCode.Byte:
			case TypeCode.Int16:
			case TypeCode.UInt16:
			case TypeCode.Int32:
			case TypeCode.UInt32:
			case TypeCode.Int64:
			case TypeCode.UInt64:
				obj = Enum.ToObject(enumType, obj);
				return true;
			default:
				return false;
			}
		}

		internal static bool IsNullableType(Type type, ReflectionTypeFlags typeFlags)
		{
			if ((typeFlags & ReflectionTypeFlags.IsGenericType) == 0)
			{
				return false;
			}
			return type.GetGenericTypeDefinition() == typeof(Nullable<>);
		}

		internal static Type GetUnnullifiedType(Type type, ReflectionTypeFlags typeFlags)
		{
			if (!IsNullableType(type, typeFlags))
			{
				return type;
			}
			return type.GetGenericArguments()[0];
		}
	}
}
