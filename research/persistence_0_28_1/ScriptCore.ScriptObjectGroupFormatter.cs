using System;
using Sims3.SimIFace;

namespace ScriptCore
{
	internal class ScriptObjectGroupFormatter : IPersistFormatter
	{
		public object Precreate(FastStreamReader reader, IPersistReader persistReader, Type type)
		{
			ulong num = reader.ReadUInt64();
			ObjectGuid id = new ObjectGuid(num);
			IScriptObjectGroup scriptObjectGroup = LoadSaveManager.Instance.GetObjectGroup(id);
			if (scriptObjectGroup == null)
			{
				scriptObjectGroup = LoadSaveManager.Instance.CreateObjectGroup(num);
			}
			return scriptObjectGroup;
		}

		public void Read(ref object obj, FastStreamReader reader, IPersistReader persistReader, Type type)
		{
			ScriptObjectGroup scriptObjectGroup = (ScriptObjectGroup)obj;
			reader.ReadUInt64();
			ScriptObjectGroupData data = (ScriptObjectGroupData)persistReader.ReadReference();
			scriptObjectGroup.Load(data);
			LoadSaveManager.OnObjectGroupLoaded(scriptObjectGroup);
		}

		public void Write(object obj, FastStreamWriter writer, IPersistWriter persistWriter)
		{
			ScriptObjectGroup scriptObjectGroup = (ScriptObjectGroup)obj;
			ScriptObjectGroupData obj2 = scriptObjectGroup.Save();
			writer.Write(scriptObjectGroup.Id);
			persistWriter.WriteReference(obj2);
		}
	}
}
