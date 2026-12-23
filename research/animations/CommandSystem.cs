using System;
using System.Runtime.InteropServices;

namespace Sims3.SimIFace
{
	[ComVisible(false)]
	public sealed class CommandSystem
	{
		private const string kTypeName = "Sims3.SimIFace.CommandSystem, SimIFace";

		private static ICommandSystem gCommandSystem;

		static CommandSystem()
		{
			gCommandSystem = (ICommandSystem)AppDomain.CurrentDomain.GetData("CommandSystem");
		}

		public static bool Exists()
		{
			return gCommandSystem != null;
		}

		public static bool RegisterCommand(string commandName, string commandDesc, CommandHandler commandHandler)
		{
			return RegisterCommand(commandName, commandDesc, commandHandler, false);
		}

		public static bool RegisterCommand(string commandName, string commandDesc, CommandHandler commandHandler, bool bHidden)
		{
			if (gCommandSystem != null)
			{
				return gCommandSystem.RegisterCommand(commandName, commandDesc, commandHandler, bHidden);
			}
			return false;
		}

		public static void UnregisterCommand(string commandName)
		{
			if (gCommandSystem != null)
			{
				gCommandSystem.UnregisterCommand(commandName);
			}
		}

		public static bool ExecuteCommandString(string commandStr)
		{
			if (gCommandSystem != null)
			{
				return gCommandSystem.ExecuteCommandString(commandStr);
			}
			return false;
		}

		public static string GetCommandList()
		{
			if (gCommandSystem != null)
			{
				return gCommandSystem.GetCommandList();
			}
			return null;
		}

		public static string GetCommandHelp(string commandStr)
		{
			if (gCommandSystem != null)
			{
				return gCommandSystem.GetCommandHelp(commandStr);
			}
			return null;
		}

		public static void ParseCommandAndArgument(object[] parameters, out string cmd, out bool hasVal, out bool bVal, out float fVal, out int iVal, out string sVal)
		{
			cmd = null;
			hasVal = false;
			bVal = false;
			fVal = 0f;
			iVal = 0;
			sVal = "";
			if (parameters.Length < 1)
			{
				return;
			}
			cmd = "" + parameters[0];
			if (parameters.Length >= 2)
			{
				hasVal = true;
				if (parameters[1] is bool)
				{
					bVal = (bool)parameters[1];
					iVal = (bVal ? 1 : 0);
					fVal = (bVal ? 1f : 0f);
				}
				if (parameters[1] is float)
				{
					fVal = (float)parameters[1];
					bVal = fVal != 0f;
					iVal = (int)fVal;
				}
				if (parameters[1] is int || parameters[1] is uint)
				{
					iVal = (int)parameters[1];
					bVal = iVal != 0;
					fVal = iVal;
				}
				if (parameters[1] is long || parameters[1] is ulong)
				{
					iVal = (int)(long)parameters[1];
					bVal = iVal != 0;
					fVal = iVal;
				}
				sVal = "" + parameters[1];
			}
		}
	}
}
