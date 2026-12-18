using System.Collections.Generic;
using LinePutScript.Converter;
using LinePutScript.Localization.WPF;
using VPet_Simulator.Core;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 供玩家选择说话的文本
/// </summary>
public class SelectText : ICheckText, IFood
{
	private string? transChoose;

	/// <summary>
	/// 玩家选项名称
	/// </summary>
	[Line(IgnoreCase = true)]
	public string? Choose { get; set; }

	/// <summary>
	/// 玩家选项名称 (翻译)
	/// </summary>
	public string? TranslateChoose
	{
		get
		{
			if (Choose == null)
			{
				return null;
			}
			if (transChoose == null)
			{
				transChoose = Choose.Translate();
			}
			return transChoose;
		}
		set
		{
			transChoose = value;
		}
	}

	/// <summary>
	/// 标签
	/// </summary>
	[Line(IgnoreCase = true)]
	public List<string> Tags { get; set; } = new List<string>();

	/// <summary>
	/// 跳转到标签
	/// </summary>
	[Line(IgnoreCase = true)]
	public List<string> ToTags { get; set; } = new List<string>();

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

	/// <summary>
	/// 查看标签是否命中
	/// </summary>
	/// <param name="totag">跳转到标签</param>
	public bool ContainsTag(IEnumerable<string> totag)
	{
		foreach (string item in totag)
		{
			if (Tags.Contains(item))
			{
				return true;
			}
		}
		return false;
	}
}
