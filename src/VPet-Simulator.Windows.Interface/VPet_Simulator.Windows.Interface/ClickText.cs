using System;
using LinePutScript.Converter;
using VPet_Simulator.Core;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 点击桌宠时触发的乱说话
/// </summary>
public class ClickText : ICheckText, IFood
{
	/// <summary>
	/// 日期区间
	/// </summary>
	[Flags]
	public enum DayTime
	{
		Morning = 1,
		Afternoon = 2,
		Night = 4,
		Midnight = 8
	}

	/// <summary>
	/// 指定干活时说, 空为任意, sleep 为睡觉时
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public string? Working { get; set; }

	/// <summary>
	/// 当前时间
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	private int dayTime { get; set; } = 15;

	/// <summary>
	/// 日期区间
	/// </summary>      
	public DayTime DaiTime
	{
		get
		{
			return (DayTime)dayTime;
		}
		set
		{
			dayTime = (int)value;
		}
	}

	/// <summary>
	/// 工作状态
	/// </summary>
	[Line(IgnoreCase = true)]
	public Main.WorkingState State { get; set; }

	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public double Money { get; set; }

	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public int Exp { get; set; }

	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public double Strength { get; set; }

	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public double StrengthFood { get; set; }

	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public double StrengthDrink { get; set; }

	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public double Feeling { get; set; }

	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public double Health { get; set; }

	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public double Likability { get; set; }

	public ClickText()
	{
	}

	public ClickText(string text)
	{
		Text = text;
	}

	/// <summary>
	/// 检查部分状态是否满足需求
	/// </summary>之所以不是全部的,是因为挨个取效率太差了      
	public override bool CheckState(Main m)
	{
		if (!base.CheckState(m))
		{
			return false;
		}
		if (string.IsNullOrWhiteSpace(Working))
		{
			if (State != m.State)
			{
				return false;
			}
		}
		else
		{
			if (m.State != Main.WorkingState.Work)
			{
				return false;
			}
			if (m.NowWork?.Name != Working)
			{
				return false;
			}
		}
		return true;
	}
}
