using System;
using LinePutScript;
using LinePutScript.Converter;
using VPet_Simulator.Core;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 游戏存档 桌宠桌面端订制版本
/// </summary>
public class GameSave_VPet : IGameSave
{
	public class LevelUpEventArgs : EventArgs
	{
		/// <summary>
		/// 是否升级
		/// </summary>
		public bool IsLevelUp => true;

		/// <summary>
		/// 是否升级指上限
		/// </summary>
		public bool IsLevelMaxUp { get; set; }

		/// <summary>
		/// 之前的等级
		/// </summary>
		public int BeforeLevel { get; set; }

		/// <summary>
		/// 之前的等级上限
		/// </summary>
		public int BeforeLevelMax { get; set; }
	}

	/// <summary>
	/// 宠物名字
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, "name", null, false, false, false, false)]
	public string Name { get; set; } = "";

	/// <summary>
	/// 主人称呼
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, "hostname", null, false, false, false, false)]
	public string HostName { get; set; } = "";

	/// <summary>
	/// 金钱
	/// </summary>
	[Line(Type = LPSConvert.ConvertType.ToFloat, Name = "money")]
	public double Money { get; set; }

	private double exp { get; set; }

	/// <summary>
	/// 等级
	/// </summary>
	[Line]
	public int Level { get; set; } = 1;

	/// <summary>
	/// 等级上限
	/// </summary>
	[Line]
	public int LevelMax { get; set; }

	/// <summary>
	/// 经验值
	/// </summary>
	[Line(LPSConvert.ConvertType.ToFloat, null, "exp", null, false, false, false, false)]
	public double Exp
	{
		get
		{
			return exp;
		}
		set
		{
			int num = LevelUpNeed();
			bool flag = false;
			bool isLevelMaxUp = false;
			int level = Level;
			int levelMax = LevelMax;
			while (value >= (double)num)
			{
				flag = true;
				value -= (double)num;
				LikabilityMax += 10.0;
				if (++Level > 1000 + LevelMax * 100)
				{
					LevelMax++;
					isLevelMaxUp = true;
					Level = 100 * LevelMax;
				}
				num = LevelUpNeed();
			}
			exp = value;
			if (flag)
			{
				Event_LevelUp?.Invoke(new LevelUpEventArgs
				{
					IsLevelMaxUp = isLevelMaxUp,
					BeforeLevel = level,
					BeforeLevelMax = levelMax
				});
			}
		}
	}

	/// <summary>
	/// 体力 0-100
	/// </summary>
	public double Strength
	{
		get
		{
			return strength;
		}
		set
		{
			strength = Math.Min(Math.Max(StrengthMax, strength), Math.Max(0.0, value));
		}
	}

	/// <summary>
	/// 运行时基础上限的百分比调整量，0 为不调整，0.1 为增加 10%。
	/// </summary>
	public (double Strength, double Feeling) AttributeLimits { get; set; }

	public double StrengthMax => Math.Max(1.0, (double)(100 + (int)(Math.Pow(Level * (1 + LevelMax), 0.75) * 4.0)) * (1.0 + AttributeLimits.Strength));

	[Line(Type = LPSConvert.ConvertType.ToFloat, IgnoreCase = true)]
	protected double strength { get; set; }

	/// <summary>
	/// 待补充的体力,随着时间缓慢加给桌宠
	/// </summary>//让游戏更有游戏性
	[Line(Type = LPSConvert.ConvertType.ToFloat, IgnoreCase = true)]
	public double StoreStrength { get; set; }

	/// <summary>
	/// 变化 体力
	/// </summary>
	public double ChangeStrength { get; set; }

	/// <summary>
	/// 饱腹度
	/// </summary>
	public double StrengthFood
	{
		get
		{
			return strengthFood;
		}
		set
		{
			value = Math.Min(Math.Max(StrengthMax, strengthFood), value);
			if (value <= 0.0)
			{
				Health += value;
				strengthFood = 0.0;
			}
			else
			{
				strengthFood = value;
			}
		}
	}

	[Line(Type = LPSConvert.ConvertType.ToFloat)]
	protected double strengthFood { get; set; }

	/// <summary>
	/// 待补充的饱腹度,随着时间缓慢加给桌宠
	/// </summary>//让游戏更有游戏性
	[Line(Type = LPSConvert.ConvertType.ToFloat)]
	public double StoreStrengthFood { get; set; }

	/// <summary>
	/// 变化 食物
	/// </summary>
	public double ChangeStrengthFood { get; set; }

	/// <summary>
	/// 口渴度
	/// </summary>
	public double StrengthDrink
	{
		get
		{
			return strengthDrink;
		}
		set
		{
			value = Math.Min(Math.Max(StrengthMax, strengthDrink), value);
			if (value <= 0.0)
			{
				Health += value;
				strengthDrink = 0.0;
			}
			else
			{
				strengthDrink = value;
			}
		}
	}

	[Line(Type = LPSConvert.ConvertType.ToFloat)]
	protected double strengthDrink { get; set; }

	/// <summary>
	/// 待补充的口渴度,随着时间缓慢加给桌宠
	/// </summary>//让游戏更有游戏性
	[Line(Type = LPSConvert.ConvertType.ToFloat)]
	public double StoreStrengthDrink { get; set; }

	/// <summary>
	/// 变化 口渴度
	/// </summary>
	public double ChangeStrengthDrink { get; set; }

	/// <summary>
	/// 心情
	/// </summary>
	public double Feeling
	{
		get
		{
			return feeling;
		}
		set
		{
			value = Math.Min(Math.Max(FeelingMax, feeling), value);
			if (value <= 0.0)
			{
				Health += value / 2.0;
				Likability += value / 2.0;
				feeling = 0.0;
			}
			else
			{
				feeling = value;
			}
		}
	}

	[Line(Type = LPSConvert.ConvertType.ToFloat)]
	protected double feeling { get; set; }

	/// <summary>
	/// 变化 心情
	/// </summary>
	public double ChangeFeeling { get; set; }

	/// <summary>
	/// 健康(生病)(隐藏)
	/// </summary>
	public double Health
	{
		get
		{
			return health;
		}
		set
		{
			health = Math.Min(100.0, Math.Max(0.0, value));
		}
	}

	[Line(Type = LPSConvert.ConvertType.ToFloat)]
	protected double health { get; set; }

	/// <summary>
	/// 好感度(隐藏)(累加值)
	/// </summary>
	public double Likability
	{
		get
		{
			return likability;
		}
		set
		{
			double likabilityMax = LikabilityMax;
			value = Math.Max(0.0, value);
			if (value > likabilityMax)
			{
				likability = likabilityMax;
				Health += value - likabilityMax;
			}
			else
			{
				likability = value;
			}
		}
	}

	[Line(Type = LPSConvert.ConvertType.ToFloat)]
	protected double likability { get; set; }

	/// <summary>
	/// 宠物当前状态
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, "mode", null, false, false, false, false)]
	public IGameSave.ModeType Mode { get; set; } = IGameSave.ModeType.Nomal;

	[Line]
	public double LikabilityMax { get; set; } = 100.0;

	public double FeelingMax => Math.Max(1.0, (double)(100 + (int)(Math.Pow(Level * (1 + LevelMax), 0.75) * 2.0)) * (1.0 + AttributeLimits.Feeling));

	/// <summary>
	/// 经验值加成 TODO
	/// </summary>
	public double ExpBonus { get; set; } = 1.0;

	public event Action<LevelUpEventArgs>? Event_LevelUp;

	/// <summary>
	/// 玩家总共获得的经验值数量
	/// </summary>
	public double TotalExpGained()
	{
		double num = 0.0;
		for (int i = 1; i <= LevelMax; i++)
		{
			for (int j = 100 * i + 1; j <= 1000 + 100 * i; j++)
			{
				num += (double)(200 * j - 100);
			}
		}
		num += (double)((Level - 100 * LevelMax) * (200 * (Level - 1) - 100));
		return num + Exp;
	}

	/// <summary>
	/// 升级所需经验值
	/// </summary>
	public int LevelUpNeed()
	{
		return 200 * Level - 100;
	}

	public void StrengthChange(double value)
	{
		ChangeStrength += value;
		Strength += value;
	}

	public void StrengthChangeFood(double value)
	{
		ChangeStrengthFood += value;
		StrengthFood += value;
	}

	public void StrengthChangeDrink(double value)
	{
		ChangeStrengthDrink += value;
		StrengthDrink += value;
	}

	public void FeelingChange(double value)
	{
		ChangeFeeling += value;
		Feeling += value;
	}

	/// <summary>
	/// 清除变化
	/// </summary>
	public void CleanChange()
	{
		ChangeStrength /= 2.0;
		ChangeFeeling /= 2.0;
		ChangeStrengthDrink /= 2.0;
		ChangeStrengthFood /= 2.0;
	}

	/// <summary>
	/// 取回被储存的体力
	/// </summary>
	public void StoreTake()
	{
		double num = StoreStrength / 10.0;
		StoreStrength -= num;
		if (Math.Abs(StoreStrength) < 1.0)
		{
			StoreStrength = 0.0;
		}
		else
		{
			StrengthChange(num);
		}
		num = StoreStrengthDrink / 10.0;
		StoreStrengthDrink -= num;
		if (Math.Abs(StoreStrengthDrink) < 1.0)
		{
			StoreStrengthDrink = 0.0;
		}
		else
		{
			StrengthChangeDrink(num);
		}
		num = StoreStrengthFood / 10.0;
		StoreStrengthFood -= num;
		if (Math.Abs(StoreStrengthFood) < 1.0)
		{
			StoreStrengthFood = 0.0;
		}
		else
		{
			StrengthChangeFood(num);
		}
	}

	/// <summary>
	/// 吃食物
	/// </summary>
	/// <param name="food">食物类</param>
	public void EatFood(IFood food)
	{
		Exp += food.Exp;
		double num = food.Strength / 2.0;
		StrengthChange(num);
		StoreStrength += num;
		num = food.StrengthFood / 2.0;
		StrengthChangeFood(num);
		StoreStrengthFood += num;
		num = food.StrengthDrink / 2.0;
		StrengthChangeDrink(num);
		StoreStrengthDrink += num;
		FeelingChange(food.Feeling);
		Health += food.Health;
		Likability += food.Likability;
	}

	/// <summary>
	/// 计算宠物当前状态
	/// </summary>
	public IGameSave.ModeType CalMode()
	{
		int num = 60 - ((Feeling / FeelingMax >= 80.0) ? 12 : 0) - ((Likability >= 80.0) ? 12 : ((Likability >= 40.0) ? 6 : 0));
		if (Health <= (double)num)
		{
			if (Health <= (double)(num / 2))
			{
				return IGameSave.ModeType.Ill;
			}
			return IGameSave.ModeType.PoorCondition;
		}
		double num2 = 0.9 - ((Likability >= 80.0) ? 0.2 : ((Likability >= 40.0) ? 0.1 : 0.0));
		double num3 = Feeling / FeelingMax;
		if (num3 >= num2)
		{
			return IGameSave.ModeType.Happy;
		}
		if (num3 <= num2 / 2.0)
		{
			return IGameSave.ModeType.PoorCondition;
		}
		return IGameSave.ModeType.Nomal;
	}

	/// <summary>
	/// 新游戏
	/// </summary>
	public GameSave_VPet(string name)
	{
		Name = name;
		Money = 100.0;
		Exp = 0.0;
		Strength = 100.0;
		StrengthFood = 100.0;
		StrengthDrink = 100.0;
		Feeling = 60.0;
		Health = 100.0;
		Likability = 0.0;
		Mode = CalMode();
	}

	/// <summary>
	/// 读档
	/// </summary>
	public GameSave_VPet()
	{
	}

	/// <summary>
	/// 读档
	/// </summary>
	public static GameSave_VPet Load(ILine data)
	{
		return LPSConvert.DeserializeObject<GameSave_VPet>(data);
	}

	/// <summary>
	/// 存档
	/// </summary>
	/// <returns>存档行</returns>
	public Line ToLine()
	{
		return LPSConvert.SerializeObject(this, "vpet");
	}
}
