using System;
using System.Collections.Generic;
using System.Linq;
using LinePutScript.Converter;
using LinePutScript.Localization.WPF;
using VPet_Simulator.Core;

namespace VPet_Simulator.Windows.Interface;

public class Food : Item, IFood
{
	/// <summary>
	/// 食物类型
	/// </summary>
	public enum FoodType
	{
		/// <summary>
		/// 食物 (默认)
		/// </summary>
		Food,
		/// <summary>
		/// 收藏 (自定义)
		/// </summary>
		Star,
		/// <summary>
		/// 正餐
		/// </summary>
		Meal,
		/// <summary>
		/// 零食
		/// </summary>
		Snack,
		/// <summary>
		/// 饮料
		/// </summary>
		Drink,
		/// <summary>
		/// 功能性
		/// </summary>
		Functional,
		/// <summary>
		/// 药品
		/// </summary>
		Drug,
		/// <summary>
		/// 礼品
		/// </summary>
		Gift
	}

	public bool? isoverload;

	private string outputdata = "";

	private string outputbuff = "";

	public override string ItemType => "Food";

	/// <summary>
	/// 食物类型
	/// </summary>
	[Line(LPSConvert.ConvertType.ToEnum, null, null, null, false, true, false, false)]
	public FoodType Type { get; set; }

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

	[Line(LPSConvert.ConvertType.Default, null, "lholiday", null, false, true, false, false)]
	public Photo.UnlockCondition.HolidayType Holiday { get; set; }

	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public string Buff { get; set; } = string.Empty;

	/// <summary>
	/// Buff 生效时间（现实小时）
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public int BuffTime { get; set; }

	/// <summary>
	/// 描述(ToBetterBuy)
	/// </summary>
	public override string Description => outputdata + "\n" + Desc.Translate();

	public IDictionary<string, string> DescriptionValues
	{
		get
		{
			Dictionary<string, double> source = new Dictionary<string, double>
			{
				{
					"经验值".Translate(),
					Exp
				},
				{
					"饱腹度".Translate(),
					StrengthFood
				},
				{
					"口渴度".Translate(),
					StrengthDrink
				},
				{
					"体力".Translate(),
					Strength
				},
				{
					"心情".Translate(),
					Feeling
				},
				{
					"健康".Translate(),
					Health
				},
				{
					"好感度".Translate(),
					Likability
				}
			};
			Dictionary<string, string> dictionary = source.Where((KeyValuePair<string, double> kv) => kv.Value != 0.0).ToDictionary((KeyValuePair<string, double> kv) => kv.Key, (KeyValuePair<string, double> kv) => ((kv.Value > 0.0) ? "+" : "") + kv.Value.ToString("f2"));
			if (!string.IsNullOrWhiteSpace(outputbuff))
			{
				dictionary.Add("效果".Translate(), outputbuff);
				dictionary.Add("持续".Translate(), BuffTime.ToString("f1") + "h");
			}
			return dictionary;
		}
	}

	/// <summary>
	/// 是否已收藏
	/// </summary>
	public override bool Star { get; set; }

	/// <summary>
	/// 当前物品推荐价格
	/// </summary>
	public double RealPrice { get; private set; }

	/// <summary>
	/// 食用时显示的动画
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public string? Graph { get; set; }

	/// <summary>
	/// 该食物是否超模
	/// </summary>
	public bool IsOverLoad()
	{
		if (!isoverload.HasValue)
		{
			isoverload = Price < (RealPrice - 10.0) * 0.7;
		}
		return isoverload.Value;
	}

	public void CalRealPrice(IMainWindow imw)
	{
		RealPrice = ((double)(Exp / 3) + Strength / 5.0 + StrengthDrink / 3.0 + StrengthFood / 2.0 + Feeling / 6.0) / 3.0 + Health + Likability * 10.0;
		List<string> list = new List<string>();
		if (BuffTime > 0)
		{
			foreach (string key in Buff.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct())
			{
				Buff.Effect effect = imw.BuffEffects.Find((Buff.Effect effect2) => effect2.SourceKey == key);
				if (effect != null)
				{
					RealPrice += effect.RealPrice * (double)BuffTime;
					list.Add(effect.Name.Translate());
				}
			}
		}
		outputbuff = string.Join(", ", list);
		isoverload = Price < (RealPrice - 10.0) * 0.7;
	}

	/// <summary>
	/// 加载物品图片
	/// </summary>
	public void LoadImageSource(IMainWindow imw)
	{
		ImageSource = imw.ImageSources.FindImage("food_" + (Image ?? Name), "food");
		Star = imw.Set["betterbuy"]["star"].GetInfos().Contains(Name);
		LoadEatTimeSource(imw);
		CalRealPrice(imw);
	}

	public void LoadEatTimeSource(IMainWindow imw)
	{
		DateTime now = DateTime.Now;
		DateTime dateTime = imw.GameSavesData["buytime"].GetDateTime(Name, now);
		if (dateTime <= now)
		{
			if (Type == FoodType.Meal || Type == FoodType.Snack || Type == FoodType.Drink || Type == FoodType.Gift)
			{
				outputdata = "喜好度".Translate();
			}
			else
			{
				outputdata = "有效度".Translate();
			}
			outputdata += ":\t100%";
			return;
		}
		if (Type == FoodType.Meal || Type == FoodType.Snack || Type == FoodType.Drink || Type == FoodType.Gift)
		{
			outputdata = "喜好度".Translate();
		}
		else
		{
			outputdata = "有效度".Translate();
		}
		if (Type == FoodType.Gift)
		{
			outputdata = outputdata + ":\t" + Math.Max(0.5, 1.0 - Math.Pow((dateTime - now).TotalHours, 2.0) * 0.01).ToString("p0");
		}
		else
		{
			outputdata = outputdata + ":\t" + Math.Max(0.5, 1.0 - Math.Pow((dateTime - now).TotalHours, 2.0) * 0.02).ToString("p0");
		}
		outputdata = outputdata + "\t\t" + "恢复".Translate() + ":\t" + dateTime.ToString("MM/dd HH");
	}

	/// <summary>
	/// 获取食用时显示的动画
	/// </summary>
	public string GetGraph()
	{
		if (string.IsNullOrEmpty(Graph))
		{
			return Type switch
			{
				FoodType.Drink => "drink", 
				FoodType.Gift => "gift", 
				_ => "eat", 
			};
		}
		return Graph;
	}

	/// <summary>
	/// 克隆食物对象
	/// </summary>
	public Food Clone()
	{
		return (Food)MemberwiseClone();
	}
}
