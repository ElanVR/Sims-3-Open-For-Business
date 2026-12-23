using System;
using System.Collections;
using System.IO;
using Sims3.SimIFace;

namespace Sims3.Gameplay.Utilities
{
	public class CustomXmlWriter
	{
		private const int kBufferSize = 8192;

		private Stack mNodes;

		private char[] mBuffer = new char[8192];

		private int mBufferPosition;

		private uint mFileHandle;

		private StringWriter mStringWriter;

		public CustomXmlWriter(uint fileHandle)
		{
			mNodes = new Stack();
			mBufferPosition = 0;
			mFileHandle = fileHandle;
		}

		public CustomXmlWriter(StringWriter stringWriter)
		{
			mStringWriter = stringWriter;
			mNodes = new Stack();
			mBufferPosition = 0;
		}

		private void WriteToBuffer(string str)
		{
			if (str == null)
			{
				str = "NULL_STRING";
			}
			int num = 0;
			int num2 = str.Length;
			while (num2 > 0)
			{
				int num3 = num2;
				if (num3 >= 8192 - mBufferPosition - 1)
				{
					FlushBufferToFile();
					if (num3 >= 8191)
					{
						num3 = 8191;
					}
				}
				str.CopyTo(num, mBuffer, mBufferPosition, num3);
				mBufferPosition += num3;
				num += num3;
				num2 -= num3;
			}
		}

		public void WriteStartDocument()
		{
			WriteToBuffer("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
			WriteToBuffer(System.Environment.NewLine);
		}

		public void WriteEndDocument()
		{
			while (mNodes.Count > 0)
			{
				WriteEndElement();
			}
			FlushBufferToFile();
			if (mStringWriter == null)
			{
				Simulator.CloseScriptErrorFile(mFileHandle);
			}
		}

		public void WriteStartElement(string localName)
		{
			WriteStartElement(localName, null);
		}

		public void WriteStartElement(string localName, CustomXmlAttribute[] attributes)
		{
			GetIndentation();
			WriteToBuffer("<");
			WriteToBuffer(localName);
			if (attributes != null)
			{
				foreach (CustomXmlAttribute customXmlAttribute in attributes)
				{
					WriteToBuffer(" ");
					WriteToBuffer(customXmlAttribute.name);
					WriteToBuffer("=\"");
					WriteToBuffer(customXmlAttribute.value);
					WriteToBuffer("\"");
				}
			}
			WriteToBuffer(">");
			WriteToBuffer(System.Environment.NewLine);
			mNodes.Push(localName);
		}

		public void WriteEndElement()
		{
			if (mNodes.Count > 0)
			{
				string str = (string)mNodes.Pop();
				GetIndentation();
				WriteToBuffer("</");
				WriteToBuffer(str);
				WriteToBuffer(">");
				WriteToBuffer(System.Environment.NewLine);
			}
		}

		public void WriteElementString(string localName, string value)
		{
			WriteElementString(localName, value, null);
		}

		public void WriteElementString(string localName, string value, CustomXmlAttribute[] attributes)
		{
			GetIndentation();
			WriteToBuffer("<");
			WriteToBuffer(localName);
			if (attributes != null)
			{
				foreach (CustomXmlAttribute customXmlAttribute in attributes)
				{
					WriteToBuffer(" ");
					WriteToBuffer(customXmlAttribute.name);
					WriteToBuffer("=\"");
					WriteToBuffer(customXmlAttribute.value);
					WriteToBuffer("\"");
				}
			}
			WriteToBuffer(">");
			WriteToBuffer(value);
			WriteToBuffer("</");
			WriteToBuffer(localName);
			WriteToBuffer(">");
			WriteToBuffer(System.Environment.NewLine);
		}

		public void WriteComment(string commentText)
		{
			GetIndentation();
			WriteToBuffer("<!--");
			WriteToBuffer(commentText);
			WriteToBuffer("-->");
			WriteToBuffer(System.Environment.NewLine);
		}

		private void GetIndentation()
		{
			for (int i = 0; i < mNodes.Count; i++)
			{
				WriteToBuffer("  ");
			}
		}

		private void FlushBufferToFile()
		{
			mBuffer[mBufferPosition] = '\0';
			if (mStringWriter == null)
			{
				Simulator.AppendToScriptErrorFile(mFileHandle, mBuffer);
			}
			else
			{
				mStringWriter.Write(mBuffer, 0, mBufferPosition);
				mStringWriter.Flush();
			}
			mBufferPosition = 0;
			mBuffer[mBufferPosition] = '\0';
		}
	}
}
