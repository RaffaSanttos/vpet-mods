using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using LinePutScript.Converter;

namespace VPet_Simulator.Core;

public static class Function
{
	public enum BrushType
	{
		Primary,
		PrimaryTrans,
		PrimaryTrans4,
		PrimaryTransA,
		PrimaryTransE,
		PrimaryLight,
		PrimaryLighter,
		PrimaryDark,
		PrimaryDarker,
		PrimaryText,
		Secondary,
		SecondaryTrans,
		SecondaryTrans4,
		SecondaryTransA,
		SecondaryTransE,
		SecondaryLight,
		SecondaryLighter,
		SecondaryDark,
		SecondaryDarker,
		SecondaryText,
		DARKPrimary,
		DARKPrimaryTrans,
		DARKPrimaryTrans4,
		DARKPrimaryTransA,
		DARKPrimaryTransE,
		DARKPrimaryLight,
		DARKPrimaryLighter,
		DARKPrimaryDark,
		DARKPrimaryDarker,
		DARKPrimaryText
	}

	public class LPSConvertToLower : LPSConvert.ConvertFunction
	{
		public override string Convert(dynamic value)
		{
			return value;
		}

		public override dynamic ConvertBack(string info)
		{
			return info.ToLowerInvariant();
		}
	}

	public static Random Rnd = new Random();

	/// <summary>
	/// 用于区分句子数量的标点符号
	/// </summary>
	public static List<char> com { get; } = new List<char>
	{
		'，', '。', '！', '？', '；', '：', '\n', '.', ',', '!',
		'?', ';', ':'
	};

	/// <summary>
	/// HEX值转颜色
	/// </summary>
	/// <param name="HEX">HEX值</param>
	/// <returns>颜色</returns>
	public static Color HEXToColor(string HEX)
	{
		return (Color)ColorConverter.ConvertFromString(HEX);
	}

	/// <summary>
	/// 颜色转HEX值
	/// </summary>
	/// <param name="color">颜色</param>
	/// <returns>HEX值</returns>
	public static string ColorToHEX(Color color)
	{
		return "#" + color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");
	}

	/// <summary>
	/// 获取资源笔刷
	/// </summary>
	/// <param name="name"></param>
	/// <returns></returns>
	public static Brush ResourcesBrush(BrushType name)
	{
		return (Brush)Application.Current.Resources[name.ToString()];
	}

	private static long _lastMemoryCheckTick;

	private static double _cachedMemoryUsageMb;

	/// <summary>
	/// 获取内存使用情况(MB)
	/// </summary>
	public static double MemoryUsage()
	{
		long now = Environment.TickCount64;
		if (now - _lastMemoryCheckTick < 500 && _cachedMemoryUsageMb > 0.0)
		{
			return _cachedMemoryUsageMb;
		}
		_lastMemoryCheckTick = now;
		_cachedMemoryUsageMb = (double)Environment.WorkingSet / 1048576.0;
		return _cachedMemoryUsageMb;
	}

	public static double MemoryAvailable()
	{
		try
		{
			DateTime now = DateTime.Now;
			return (double)GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1024.0 / 1024.0 / 3.0 * 2.0;
		}
		catch
		{
			return 4000.0;
		}
	}

	/// <summary>
	/// 计算说话内容的句子数量
	/// </summary>
	/// <param name="text">句子</param>
	public static int ComCheck(string text)
	{
		return text.Replace("\r", "").Replace("\n\n", "\n").Count(com.Contains);
	}
}
