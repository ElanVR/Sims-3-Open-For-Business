using System;

namespace Sims3.SimIFace
{
	internal class PersistStaticFormatter : IPersistFormatter
	{
		public object Precreate(FastStreamReader reader, IPersistReader persistReader, Type type)
		{
			return PersistStatic.Singleton;
		}

		public void Read(ref object obj, FastStreamReader reader, IPersistReader persistReader, Type type)
		{
			persistReader.ReadReference();
		}

		public void Write(object obj, FastStreamWriter writer, IPersistWriter persistWriter)
		{
			persistWriter.WriteReference(PersistStatic.sPersistList);
		}
	}
}
