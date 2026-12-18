using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using LinePutScript.Localization.WPF;
using VPet_Simulator.Core;

namespace VPet_Simulator.Windows.Interface;

public static class ExtensionFunction
{
	/// <summary>
	/// 工作获取效率
	/// </summary>
	/// <param name="work">工作</param>
	/// <returns>工作获取效率</returns>
	public static double Get(this GraphHelper.Work work)
	{
		if (work.Type == GraphHelper.Work.WorkType.Work)
		{
			return MathPow(Math.Abs(work.MoneyBase) * (1.0 + work.FinishBonus / 2.0) + 1.0, 1.25);
		}
		return MathPow((Math.Abs(work.MoneyBase) * (1.0 + work.FinishBonus / 2.0) + 1.0) / 10.0, 1.25);
	}

	/// <summary>
	/// 求幂(带符号)
	/// </summary>
	public static double MathPow(double value, double pow)
	{
		return Math.Pow(Math.Abs(value), pow) * (double)Math.Sign(value);
	}

	/// <summary>
	/// 工作花费效率
	/// </summary>
	/// <param name="work">工作</param>
	/// <returns>工作花费效率</returns>
	public static double Spend(this GraphHelper.Work work)
	{
		return (MathPow(work.StrengthFood, 1.5) / 3.0 + MathPow(work.StrengthDrink, 1.5) / 4.0 + MathPow(work.Feeling, 1.5) / 4.0 + (double)work.LevelLimit / 10.0 + MathPow(work.StrengthFood + work.StrengthDrink + work.Feeling, 1.5) / 10.0) * 3.0;
	}

	/// <summary>
	/// 判断这个工作是否超模
	/// </summary>
	/// <param name="work">工作</param>
	/// <returns>是否超模</returns>
	public static bool IsOverLoad(this GraphHelper.Work work)
	{
		if (work.LevelLimit < 0)
		{
			work.LevelLimit = 0;
		}
		if (work.FinishBonus < 0.0)
		{
			work.FinishBonus = 0.0;
		}
		if (work.Type == GraphHelper.Work.WorkType.Play && work.Feeling > 0.0)
		{
			work.Feeling *= -1.0;
		}
		if (work.Time < 10)
		{
			work.Time = 10;
		}
		if (work.FinishBonus > 2.0)
		{
			work.FinishBonus = 2.0;
		}
		double num = work.Spend();
		double num2 = work.Get();
		double num3 = num2 / num;
		if (num3 < 0.0)
		{
			return true;
		}
		double num4 = 1.1 * (double)work.LevelLimit + 10.0;
		if (work.Type != GraphHelper.Work.WorkType.Work)
		{
			num4 *= 10.0;
		}
		if (Math.Abs(work.MoneyBase) > num4)
		{
			return true;
		}
		return num3 > 1.4;
	}

	/// <summary>
	/// 为所有工作进行1.2倍效率修正
	/// </summary>
	/// <param name="work"></param>
	public static void FixOverLoad(this GraphHelper.Work work)
	{
		if (work.LevelLimit < 0)
		{
			work.LevelLimit = 0;
		}
		if (work.FinishBonus < 0.0)
		{
			work.FinishBonus = 0.0;
		}
		if (work.Type == GraphHelper.Work.WorkType.Play && work.Feeling > 0.0)
		{
			work.Feeling *= -1.0;
		}
		if (work.Time < 10)
		{
			work.Time = 10;
		}
		if (work.FinishBonus > 2.0)
		{
			work.FinishBonus = 2.0;
		}
		double num = work.Spend();
		if (num > 0.0)
		{
			work.MoneyBase = 2.0 * (1.15 * Math.Pow(num, 0.8) - 1.0) / (2.0 + work.FinishBonus);
			double num2 = 1.1 * (double)work.LevelLimit + 10.0;
			if (work.Type != GraphHelper.Work.WorkType.Work)
			{
				num2 *= 10.0;
			}
			if (work.Type == GraphHelper.Work.WorkType.Work)
			{
				work.MoneyBase = Math.Round(work.MoneyBase, 1);
			}
			else
			{
				work.MoneyBase = Math.Round(work.MoneyBase * 10.0, 1);
			}
			work.MoneyBase = Math.Min(work.MoneyBase, num2);
		}
		if (work.IsOverLoad())
		{
			switch (work.Type)
			{
			case GraphHelper.Work.WorkType.Play:
				work.FinishBonus = 0.2;
				work.MoneyBase = 18.0;
				work.StrengthFood = 1.0;
				work.StrengthDrink = 1.5;
				work.Feeling = -1.0;
				work.LevelLimit = 0;
				break;
			case GraphHelper.Work.WorkType.Work:
				work.FinishBonus = 0.1;
				work.MoneyBase = 8.0;
				work.StrengthFood = 3.5;
				work.StrengthDrink = 2.5;
				work.Feeling = 1.0;
				work.LevelLimit = 0;
				break;
			case GraphHelper.Work.WorkType.Study:
				work.FinishBonus = 0.2;
				work.MoneyBase = 80.0;
				work.StrengthFood = 2.0;
				work.StrengthDrink = 2.0;
				work.Feeling = 3.0;
				work.LevelLimit = 0;
				break;
			}
		}
	}

	/// <summary>
	/// 将工作的属性值翻倍
	/// </summary>
	public static GraphHelper.Work Double(this GraphHelper.Work work, int value)
	{
		if (value == 1)
		{
			return work;
		}
		GraphHelper.Work work2 = (GraphHelper.Work)work.Clone();
		work2.StrengthFood *= 0.5 + 0.4 * (double)value;
		work2.StrengthDrink *= 0.5 + 0.4 * (double)value;
		work2.Feeling *= 0.5 + 0.4 * (double)value;
		work2.LevelLimit = (work.LevelLimit + 10) * value;
		work2.FixOverLoad();
		return work2;
	}

	public static string FoodToDescription(this IFood food)
	{
		List<Tuple<string, double, string>> source = new List<Tuple<string, double, string>>
		{
			new Tuple<string, double, string>("经验值".Translate(), food.Exp, ValueToPlusPlus(food.Exp, 0.0, 5)),
			new Tuple<string, double, string>("饱腹度".Translate(), food.StrengthFood, ValueToPlusPlus(food.StrengthFood, 0.0, 5)),
			new Tuple<string, double, string>("口渴度".Translate(), food.StrengthDrink, ValueToPlusPlus(food.StrengthDrink, 0.4, 5)),
			new Tuple<string, double, string>("体力".Translate(), food.Strength, ValueToPlusPlus(food.Strength, 0.0, 5)),
			new Tuple<string, double, string>("心情".Translate(), food.Feeling, ValueToPlusPlus(food.Feeling, 0.0, 5)),
			new Tuple<string, double, string>("健康".Translate(), food.Health, ValueToPlusPlus(food.Health, 1.0, 5)),
			new Tuple<string, double, string>("好感度".Translate(), food.Likability, ValueToPlusPlus(food.Likability, 1.5, 5))
		};
		IEnumerable<string> values = from x in source
			where x.Item2 != 0.0
			select x.Item1 + x.Item3;
		return string.Join("\n", values);
	}

	/// <summary>
	/// 把值变成++
	/// </summary>
	/// <param name="value">值</param>
	/// <param name="magnification">倍率</param>
	/// <returns></returns>
	public static string ValueToPlusPlus(double value, double magnification, int max = 10)
	{
		int num = (int)Math.Abs(value);
		num = (int)Math.Pow(num, magnification);
		num = Math.Min(Math.Max(num, 0), max);
		if (value < 0.0)
		{
			return new string('-', num);
		}
		return new string('+', num);
	}

	/// <summary>
	/// 启动URL
	/// </summary>
	public static void StartURL(string url)
	{
		try
		{
			ProcessStartInfo startInfo = new ProcessStartInfo
			{
				FileName = url,
				UseShellExecute = true
			};
			Process.Start(startInfo);
		}
		catch
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo();
			processStartInfo.FileName = "explorer.exe";
			processStartInfo.UseShellExecute = false;
			processStartInfo.Arguments = url;
			Process.Start(processStartInfo);
		}
	}
}
