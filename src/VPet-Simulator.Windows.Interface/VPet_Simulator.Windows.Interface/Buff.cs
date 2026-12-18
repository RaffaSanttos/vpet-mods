using System;
using System.Collections.Generic;
using System.Linq;
using LinePutScript.Converter;
using LinePutScript.Dictionary;
using VPet_Simulator.Core;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 特殊效果管理器
/// </summary>
public class Buff : IDisposable
{
	/// <summary>
	/// 单个效果 (BUFF)
	/// </summary>
	public class Effect
	{
		private class DebuffConverter : LPSConvert.ConvertFunction
		{
			public override string Convert(dynamic value)
			{
				return value.ToString();
			}

			public override dynamic ConvertBack(string info)
			{
				return bool.Parse(info);
			}
		}

		private double realPrice = double.NaN;

		/// <summary>
		/// 到期时间（本地时间），DateTime.MaxValue 为永久效果；暂停和休眠不延长效果。
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, "eendtime", null, false, false, false, false)]
		public DateTime EndTime { get; set; } = DateTime.MaxValue;

		/// <summary>
		/// 由来源方提供的稳定标识，用于更新或移除同一来源的效果
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, "esourcekey", null, false, false, false, false)]
		public string SourceKey { get; init; } = "";

		/// <summary>是否过期</summary>
		public bool IsExpired => EndTime <= DateTime.Now;

		/// <summary>
		/// 是否仅适用于工作、学习或娱乐，包含日程限定和组合范围
		/// </summary>
		public bool IsWorkActivity
		{
			get
			{
				if ((Activity & PetActivity.All) != 0)
				{
					return (Activity & PetActivity.All & ~(PetActivity.Study | PetActivity.Work | PetActivity.Play)) == 0;
				}
				return false;
			}
		}

		/// <summary>
		/// 描述
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, "edescription", null, false, true, false, false)]
		public string Description { get; init; } = "";

		/// <summary>
		/// 文本显示来源；稳定标识使用 SourceKey
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, "esource", null, false, true, false, false)]
		public string Source { get; init; } = "";

		/// <summary>
		/// 显示名称
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, "ename", null, false, true, false, false)]
		public string Name { get; init; } = "";

		/// <summary>
		/// Remix Icon 字符
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, "eicon", null, false, true, false, false)]
		public string Icon { get; init; } = "\uec7a";

		/// <summary>
		/// 效果显示分类：true 为减益，false 为增益，null 为特殊效果。
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, typeof(DebuffConverter), "edebuff", null, false, true, false, false)]
		public bool? IsDebuff { get; init; }

		/// <summary>
		/// 限定条件/范围
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, false, true, false)]
		public PetActivity Activity { get; init; } = PetActivity.All;

		/// <summary>
		/// 限定条件/范围
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, "eactivity", null, false, false, false, false)]
		public int ActivityMask
		{
			get
			{
				return (int)Activity;
			}
			init
			{
				Activity = (PetActivity)value;
			}
		}

		/// <summary>
		/// 工作收益倍率
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, "ereward", null, false, true, false, false)]
		public double Reward { get; init; } = 1.0;

		/// <summary>
		/// 体力获取倍率，默认 1；消耗使用 StrengthCost。
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, "estrength", null, false, true, false, false)]
		public double Strength { get; init; } = 1.0;

		[Line(LPSConvert.ConvertType.Default, null, "efood", null, false, true, false, false)]
		public double Food { get; init; } = 1.0;

		[Line(LPSConvert.ConvertType.Default, null, "edrink", null, false, true, false, false)]
		public double Drink { get; init; } = 1.0;

		[Line(LPSConvert.ConvertType.Default, null, "efeeling", null, false, true, false, false)]
		public double Feeling { get; init; } = 1.0;

		/// <summary>
		/// 健康获取倍率，默认 1；消耗使用 HealthCost。
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, "ehealth", null, false, true, false, false)]
		public double Health { get; init; } = 1.0;

		/// <summary>
		/// 金钱收益倍率，默认 1。
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, "emoney", null, false, true, false, false)]
		public double Money { get; init; } = 1.0;

		/// <summary>
		/// 经验变化倍率，默认 1。
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, "eexperience", null, false, true, false, false)]
		public double Experience { get; init; } = 1.0;

		/// <summary>
		/// 好感度变化倍率，默认 1。
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, "elikability", null, false, true, false, false)]
		public double Likability { get; init; } = 1.0;

		/// <summary>
		/// 本体活动的体力消耗倍率，不影响食物的负属性。
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, "estrengthcost", null, false, true, false, false)]
		public double StrengthCost { get; init; } = 1.0;

		[Line(LPSConvert.ConvertType.Default, null, "efoodcost", null, false, true, false, false)]
		public double FoodCost { get; init; } = 1.0;

		[Line(LPSConvert.ConvertType.Default, null, "edrinkcost", null, false, true, false, false)]
		public double DrinkCost { get; init; } = 1.0;

		[Line(LPSConvert.ConvertType.Default, null, "efeelingcost", null, false, true, false, false)]
		public double FeelingCost { get; init; } = 1.0;

		[Line(LPSConvert.ConvertType.Default, null, "ehealthcost", null, false, true, false, false)]
		public double HealthCost { get; init; } = 1.0;

		/// <summary>
		/// 体力、饱腹度和口渴值共用基础上限的百分比调整量，0.1 为 +10%；倍率限制在 0.5～20。
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, "estrengthmax", null, false, true, false, false)]
		public double StrengthMax { get; init; }

		/// <summary>
		/// 心情基础上限的百分比调整量，0.1 为 +10%；倍率限制在 0.5～20。
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, "efeelingmax", null, false, true, false, false)]
		public double FeelingMax { get; init; }

		/// <summary>
		/// 没有可显示的内置数值效果时展示的文本；自定义效果由 MOD 自行实现，不影响显示分类。
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, "eemptystring", null, false, true, false, false)]
		public string EmptyString { get; init; } = "";

		/// <summary>
		/// 每小时推荐价 (低于此价格75%视为超模)
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, false, true, false)]
		public double RealPrice
		{
			get
			{
				double positive;
				double negative;
				if (double.IsNaN(realPrice))
				{
					PetActivity petActivity = ((Activity == PetActivity.Schedule) ? PetActivity.All : (Activity & PetActivity.All));
					double num = (petActivity.HasFlag(PetActivity.Idle) ? 0.4 : 0.0);
					double num2 = (petActivity.HasFlag(PetActivity.Sleep) ? 0.2 : 0.0);
					double num3 = (petActivity.HasFlag(PetActivity.Study) ? 0.1 : 0.0);
					double num4 = (petActivity.HasFlag(PetActivity.Work) ? 0.2 : 0.0);
					double num5 = (petActivity.HasFlag(PetActivity.Play) ? 0.1 : 0.0);
					double num6 = (petActivity.HasFlag(PetActivity.TakeItem) ? 1 : 0);
					double num7 = num + num2 + num3 + num4 + num5;
					double num8 = Math.Max(num7, num6);
					positive = 0.0;
					negative = 0.0;
					Value((Math.Clamp(Strength, 0.0, 20.0) - 1.0) * 24.0 * (num + num2 + num6) / 15.0);
					Value((Math.Clamp(Food, 0.0, 20.0) - 1.0) * (12.0 * num2 + 24.0 * num6) / 6.0);
					Value((Math.Clamp(Drink, 0.0, 20.0) - 1.0) * 24.0 * (num2 + num6) / 9.0);
					Value((Math.Clamp(Feeling, 0.0, 20.0) - 1.0) * 12.0 * (num5 + num6) / 18.0);
					Value((Math.Clamp(Health, 0.0, 20.0) - 1.0) * 2.0 * (num7 + num6));
					Value((1.0 - Math.Clamp(StrengthCost, 0.0, 20.0)) * (14.4 * num3 + 21.6 * num4 + 9.0 * num5) / 15.0);
					Value((1.0 - Math.Clamp(FoodCost, 0.0, 20.0)) * (24.0 * num + 16.8 * num3 + 29.4 * num4 + 8.4 * num5) / 6.0);
					Value((1.0 - Math.Clamp(DrinkCost, 0.0, 20.0)) * (24.0 * num + 16.8 * num3 + 21.0 * num4 + 12.6 * num5) / 9.0);
					Value((1.0 - Math.Clamp(FeelingCost, 0.0, 20.0)) * (15.0 * num + 30.0 * num3 + 15.0 * num4) / 18.0);
					Value((1.0 - Math.Clamp(HealthCost, 0.0, 20.0)) * 5.0 * num);
					Value((Math.Clamp(Money + Reward - 1.0, 0.0, 20.0) - 1.0) * 179.52 * num4);
					double num9 = Math.Clamp(Experience + Reward - 1.0, 0.0, 20.0) - 1.0;
					Value(num9 * (1958.4 * num3 + 440.64 * num5) / 9.0);
					Value(num9 * (24.0 * num7 + 30.0 * num6) / 9.0);
					Value((Math.Clamp(Likability, 0.0, 20.0) - 1.0) * (3.0 * num7 + 0.2 * num6) * 10.0);
					Value((Math.Clamp(1.0 + StrengthMax, 0.0, 20.0) - 1.0) * 104.0 * (31.0 / 90.0) * 0.15 * num7);
					Value((Math.Clamp(1.0 + FeelingMax, 0.0, 20.0) - 1.0) * 102.0 / 18.0 * 0.15 * num7);
					double val = 40.0 * num8 * (Curve(Reward - 1.0) + Curve(Experience - 1.0)) + num8 * (Curve(Strength - 1.0) + Curve(Food - 1.0) + Curve(Drink - 1.0) + Curve(Feeling - 1.0) + Curve(Likability - 1.0)) + 0.2 * num8 * Curve(Health - 1.0) + 20.0 * num4 * Curve(Money - 1.0) + 0.1 * num7 * (3.0 * Curve(StrengthMax) + Curve(FeelingMax)) + num7 * (Curve(1.0 - StrengthCost) + Curve(1.0 - FoodCost) + Curve(1.0 - DrinkCost) + Curve(1.0 - FeelingCost)) + 0.2 * num7 * Curve(1.0 - HealthCost);
					double num10 = Math.Max(0.6 * positive, val);
					double num11 = 0.25 * (0.0 - negative);
					if (num10 > 0.0)
					{
						num11 = Math.Min(num11, 0.3 * num10);
					}
					realPrice = (num10 - num11) * (Activity.HasFlag(PetActivity.Schedule) ? 0.5 : 1.0);
					realPrice = Math.Floor(realPrice * 1.25 * 4.0) / 4.0;
				}
				return realPrice;
				static double Curve(double delta)
				{
					double num12 = Math.Max(delta, 0.0) / 0.1;
					return (num12 + num12 * num12) / 2.0;
				}
				void Value(double value)
				{
					positive += Math.Max(value, 0.0);
					negative += Math.Min(value, 0.0);
				}
			}
		}
	}

	private const double MaxMultiplier = 20.0;

	private readonly IMainWindow mw;

	private PetActivity appliedActivity;

	private bool isScheduleOn;

	/// <summary>
	/// 效果列表；请使用 Add/Update/Remove 方法修改，避免直接操作列表导致结算不正确。
	/// </summary>
	public List<Effect> Effects { get; }

	/// <summary>
	/// 日程表是否正在生效
	/// </summary>
	public bool IsScheduleOn
	{
		get
		{
			return isScheduleOn;
		}
		set
		{
			if (isScheduleOn != value)
			{
				isScheduleOn = value;
				RebuildModifiers();
			}
		}
	}

	public Buff(IMainWindow mw)
	{
		this.mw = mw;
		Effects = LPSConvert.DeserializeObject<List<Effect>>(mw.GameSavesData.Data["buff"]) ?? new List<Effect>();
		Effects.RemoveAll((Effect effect) => effect.IsExpired);
		RebuildModifiers();
		mw.Main.TimeHandle += OnTime;
	}

	/// <summary>
	/// 查看两个效果是否匹配活动和日程状态
	/// </summary>
	public bool IsActivityActive(PetActivity effect, PetActivity activity)
	{
		if (((effect & PetActivity.Schedule) == 0 || IsScheduleOn) && (activity & PetActivity.All) != 0)
		{
			if (effect != PetActivity.Schedule)
			{
				return (effect & activity & PetActivity.All) != 0;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// 查看效果是否匹配当前桌宠的活动和日程状态
	/// </summary>
	public bool IsActivityActive(PetActivity effect)
	{
		if (((effect & PetActivity.Schedule) == 0 || IsScheduleOn) && (mw.Activity & PetActivity.All) != 0)
		{
			if (effect != PetActivity.Schedule)
			{
				return (effect & mw.Activity & PetActivity.All) != 0;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// 添加效果
	/// </summary>
	public Effect Add(Effect effect)
	{
		Effects.Add(effect);
		RebuildModifiers();
		return effect;
	}

	/// <summary>
	/// 按 SourceKey 替换对应来源的全部效果
	/// </summary>
	public void Update(List<Effect> values)
	{
		HashSet<string> keys = values.Select((Effect effect) => effect.SourceKey).ToHashSet();
		Effects.RemoveAll((Effect effect) => keys.Contains(effect.SourceKey));
		Effects.AddRange(values);
		RebuildModifiers();
	}

	/// <summary>
	/// 删除指定 SourceKey 的效果
	/// </summary>
	public void Remove(string sourceKey)
	{
		if (Effects.RemoveAll((Effect effect) => effect.SourceKey == sourceKey) > 0)
		{
			RebuildModifiers();
		}
	}

	public bool Remove(Effect effect)
	{
		bool flag = Effects.Remove(effect);
		if (flag)
		{
			RebuildModifiers();
		}
		return flag;
	}

	/// <summary>刷新当前活动的倍率和上限。</summary>
	public void RebuildModifiers()
	{
		PetActivity activity = (appliedActivity = mw.Activity);
		mw.Main.AttributeModifier = GetAttributeMultipliers(activity);
		GameSave_VPet gameSave = mw.GameSavesData.GameSave;
		(double, double) tuple = (0.0, 0.0);
		for (int i = 0; i < Effects.Count; i++)
		{
			Effect effect = Effects[i];
			if (!effect.IsExpired && IsActivityActive(effect.Activity, activity))
			{
				tuple.Item1 += effect.StrengthMax;
				tuple.Item2 += effect.FeelingMax;
			}
		}
		gameSave.AttributeLimits = (Strength: Math.Clamp(1.0 + tuple.Item1, 0.5, 20.0) - 1.0, Feeling: Math.Clamp(1.0 + tuple.Item2, 0.5, 20.0) - 1.0);
	}

	/// <summary>读取指定活动下的倍率；获取与收益按增减量加算，Cost 连乘，汇总后限制在 0～20。配置方保证倍率有效，不推进时间。</summary>
	public Main.AttributeModifiers GetAttributeMultipliers(PetActivity activity)
	{
		Main.AttributeModifiers attributeModifiers = new Main.AttributeModifiers();
		for (int i = 0; i < Effects.Count; i++)
		{
			Effect effect = Effects[i];
			if (!effect.IsExpired && IsActivityActive(effect.Activity, activity))
			{
				attributeModifiers.Strength += effect.Strength - 1.0;
				attributeModifiers.Food += effect.Food - 1.0;
				attributeModifiers.Drink += effect.Drink - 1.0;
				attributeModifiers.Feeling += effect.Feeling - 1.0;
				attributeModifiers.Health += effect.Health - 1.0;
				attributeModifiers.Money += effect.Money - 1.0 + (effect.Reward - 1.0);
				attributeModifiers.Experience += effect.Experience - 1.0 + (effect.Reward - 1.0);
				attributeModifiers.Likability += effect.Likability - 1.0;
				attributeModifiers.StrengthCost *= effect.StrengthCost;
				attributeModifiers.FoodCost *= effect.FoodCost;
				attributeModifiers.DrinkCost *= effect.DrinkCost;
				attributeModifiers.FeelingCost *= effect.FeelingCost;
				attributeModifiers.HealthCost *= effect.HealthCost;
			}
		}
		attributeModifiers.Strength = Math.Clamp(attributeModifiers.Strength, 0.0, 20.0);
		attributeModifiers.Food = Math.Clamp(attributeModifiers.Food, 0.0, 20.0);
		attributeModifiers.Drink = Math.Clamp(attributeModifiers.Drink, 0.0, 20.0);
		attributeModifiers.Feeling = Math.Clamp(attributeModifiers.Feeling, 0.0, 20.0);
		attributeModifiers.Health = Math.Clamp(attributeModifiers.Health, 0.0, 20.0);
		attributeModifiers.Money = Math.Clamp(attributeModifiers.Money, 0.0, 20.0);
		attributeModifiers.Experience = Math.Clamp(attributeModifiers.Experience, 0.0, 20.0);
		attributeModifiers.Likability = Math.Clamp(attributeModifiers.Likability, 0.0, 20.0);
		attributeModifiers.StrengthCost = Math.Clamp(attributeModifiers.StrengthCost, 0.0, 20.0);
		attributeModifiers.FoodCost = Math.Clamp(attributeModifiers.FoodCost, 0.0, 20.0);
		attributeModifiers.DrinkCost = Math.Clamp(attributeModifiers.DrinkCost, 0.0, 20.0);
		attributeModifiers.FeelingCost = Math.Clamp(attributeModifiers.FeelingCost, 0.0, 20.0);
		attributeModifiers.HealthCost = Math.Clamp(attributeModifiers.HealthCost, 0.0, 20.0);
		return attributeModifiers;
	}

	private void OnTime(Main value)
	{
		if (Effects.RemoveAll((Effect effect) => effect.IsExpired) > 0 || appliedActivity != mw.Activity)
		{
			RebuildModifiers();
		}
	}

	public void Save()
	{
		mw.GameSavesData.Data["buff"] = LPSConvert.GetObjectLine<Line_D>(Effects.Where((Effect x) => !x.IsExpired && x.EndTime != DateTime.MaxValue).ToList(), "buff");
	}

	/// <summary>取消定时刷新并清除效果、倍率和上限调整。</summary>
	public void Dispose()
	{
		mw.Main.TimeHandle -= OnTime;
		Effects.Clear();
		RebuildModifiers();
		mw.Main.AttributeModifier = null;
	}
}
