using System;
using LinePutScript.Converter;
using VPet_Simulator.Core;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 所有可以检查的文本格式
/// </summary>
public abstract class ICheckText : IText
{
	/// <summary>
	/// 宠物状态模式
	/// </summary>
	[Flags]
	public enum ModeType
	{
		/// <summary>
		/// 高兴
		/// </summary>
		Happy = 1,
		/// <summary>
		/// 普通
		/// </summary>
		Nomal = 2,
		/// <summary>
		/// 状态不佳
		/// </summary>
		PoorCondition = 4,
		/// <summary>
		/// 生病(躺床)
		/// </summary>
		Ill = 8
	}

	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public int mode { get; set; } = 7;

	/// <summary>
	/// 需求状态模式
	/// </summary>      
	public ModeType Mode
	{
		get
		{
			return (ModeType)mode;
		}
		set
		{
			mode = (int)value;
		}
	}

	/// <summary>
	/// 好感度要求:最小值
	/// </summary>
	[Line(IgnoreCase = true)]
	public double LikeMin { get; set; }

	/// <summary>
	/// 好感度要求:最大值
	/// </summary>
	[Line(IgnoreCase = true)]
	public double LikeMax { get; set; } = 2147483647.0;

	/// <summary>
	/// 健康度要求:最小值
	/// </summary>
	[Line(IgnoreCase = true)]
	public double HealthMin { get; set; }

	/// <summary>
	/// 健康度要求:最大值
	/// </summary>
	[Line(IgnoreCase = true)]
	public double HealthMax { get; set; } = 2147483647.0;

	/// <summary>
	/// 等级要求:最小值
	/// </summary>
	[Line(IgnoreCase = true)]
	public double LevelMin { get; set; }

	/// <summary>
	/// 等级要求:最大值
	/// </summary>
	[Line(IgnoreCase = true)]
	public double LevelMax { get; set; } = 2147483647.0;

	/// <summary>
	/// 金钱要求:最小值
	/// </summary>
	[Line(IgnoreCase = true)]
	public double MoneyMin { get; set; } = -2147483648.0;

	/// <summary>
	/// 金钱要求:最大值
	/// </summary>
	[Line(IgnoreCase = true)]
	public double MoneyMax { get; set; } = 2147483647.0;

	/// <summary>
	/// 食物要求:最小值
	/// </summary>
	[Line(IgnoreCase = true)]
	public double FoodMin { get; set; }

	/// <summary>
	/// 食物要求:最大值
	/// </summary>
	[Line(IgnoreCase = true)]
	public double FoodMax { get; set; } = 2147483647.0;

	/// <summary>
	/// 口渴要求:最小值
	/// </summary>
	[Line(IgnoreCase = true)]
	public double DrinkMin { get; set; }

	/// <summary>
	/// 口渴要求:最大值
	/// </summary>
	[Line(IgnoreCase = true)]
	public double DrinkMax { get; set; } = 2147483647.0;

	/// <summary>
	/// 心情要求:最小值
	/// </summary>
	[Line(IgnoreCase = true)]
	public double FeelMin { get; set; }

	/// <summary>
	/// 心情要求:最大值
	/// </summary>
	[Line(IgnoreCase = true)]
	public double FeelMax { get; set; } = 2147483647.0;

	/// <summary>
	/// 体力要求:最小值
	/// </summary>
	[Line(IgnoreCase = true)]
	public double StrengthMin { get; set; }

	/// <summary>
	/// 体力要求:最大值
	/// </summary>
	[Line(IgnoreCase = true)]
	public double StrengthMax { get; set; } = 2147483647.0;

	/// <summary>
	/// 检查部分状态是否满足需求
	/// </summary>之所以不是全部的,是因为挨个取效率太差了
	public virtual bool CheckState(IGameSave save)
	{
		if (save.Likability < LikeMin || save.Likability > LikeMax)
		{
			return false;
		}
		if (save.Health < HealthMin || save.Health > HealthMax)
		{
			return false;
		}
		if ((double)save.Level < LevelMin || (double)save.Level > LevelMax)
		{
			return false;
		}
		if (save.Money < MoneyMin || save.Money > MoneyMax)
		{
			return false;
		}
		if (save.StrengthFood < FoodMin || save.StrengthFood > FoodMax)
		{
			return false;
		}
		if (save.StrengthDrink < DrinkMin || save.StrengthDrink > DrinkMax)
		{
			return false;
		}
		if (save.Feeling < FeelMin || save.Feeling > FeelMax)
		{
			return false;
		}
		if (save.Strength < StrengthMin || save.Strength > StrengthMax)
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// 检查部分状态是否满足需求
	/// </summary>之所以不是全部的,是因为挨个取效率太差了
	public virtual bool CheckState(Main m)
	{
		return CheckState(m.Core.Save);
	}
}
