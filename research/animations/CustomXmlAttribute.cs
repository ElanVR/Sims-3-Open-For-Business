namespace Sims3.Gameplay.Utilities
{
	public class CustomXmlAttribute
	{
		public string name;

		public string value;

		private CustomXmlAttribute()
		{
		}

		public CustomXmlAttribute(string attrName, string attrValue)
		{
			name = attrName;
			value = attrValue;
		}
	}
}
