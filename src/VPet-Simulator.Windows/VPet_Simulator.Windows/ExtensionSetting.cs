using System;
using LinePutScript;

namespace VPet_Simulator.Windows;

public static class ExtensionSetting
{
	internal static bool IsOnMod(this Setting t, string ModName)
	{
		if (CoreMOD.OnModDefList.Contains(ModName))
		{
			return true;
		}
		ILine line = t.FindLine("onmod");
		if (line == null)
		{
			return false;
		}
		return line.Find(ModName.ToLowerInvariant()) != null;
	}

	internal static bool IsPassMOD(this Setting t, string ModName)
	{
		ILine line = t.FindLine("passmod");
		if (line == null)
		{
			return false;
		}
		return line.Find(ModName.ToLowerInvariant()) != null;
	}

	internal static bool IsMSGMOD(this Setting t, string ModName)
	{
		ILine line = t.FindorAddLine("msgmod");
		if (line.GetBool(ModName))
		{
			return false;
		}
		line.SetBool(ModName, value: true);
		return true;
	}

	internal static void OnMod(this Setting t, string ModName)
	{
		if (!string.IsNullOrWhiteSpace(ModName))
		{
			t.FindorAddLine("onmod").AddorReplaceSub(new Sub(ModName.ToLowerInvariant()));
		}
	}

	internal static void OnModRemove(this Setting t, string ModName)
	{
		t.FindorAddLine("onmod").Remove(ModName.ToLowerInvariant());
	}

	internal static void PassMod(this Setting t, string ModName)
	{
		t.FindorAddLine("passmod").AddorReplaceSub(new Sub(ModName.ToLowerInvariant()));
	}

	internal static void PassModRemove(this Setting t, string ModName)
	{
		t.FindorAddLine("passmod").Remove(ModName.ToLowerInvariant());
	}
}
