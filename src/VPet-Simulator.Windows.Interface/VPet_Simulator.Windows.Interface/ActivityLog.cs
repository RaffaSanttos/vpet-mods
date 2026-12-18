using System;
using LinePutScript.Converter;
using LinePutScript.Localization.WPF;
using VPet_Simulator.Core;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 活动日志: eg: 工作, 事件等
/// </summary>
public class ActivityLog
{
	/// <summary>
	/// 日志时间
	/// </summary>
	[Line]
	public DateTime Time { get; set; }

	/// <summary>
	/// 日志类型
	/// </summary>
	[Line]
	public string Type { get; set; } = string.Empty;

	/// <summary>
	/// 日志详细信息, `|`分割
	/// </summary>
	[Line]
	public string Description { get; set; } = string.Empty;

	/// <summary>
	/// 是否是调试日志 (仅在调试模式下显示给玩家)
	/// </summary>
	[Line]
	public bool IsDebug { get; set; }

	/// <summary>
	/// 活动日志: eg: 工作, 事件等
	/// </summary>
	public ActivityLog()
	{
	}

	/// <summary>
	/// 活动日志: eg: 工作, 事件等
	/// </summary>
	/// <param name="type">日志类型</param>
	/// <param name="isDebug">是否是调试日志 (仅在调试模式下显示给玩家)</param>
	/// <param name="description">日志详细信息</param>
	public ActivityLog(string type, bool isDebug = false, params string[] description)
	{
		Time = DateTime.Now;
		Type = type;
		Description = string.Join('|', description);
		IsDebug = isDebug;
	}

	/// <summary>
	/// 活动日志(非调试日志): eg: 工作, 事件等
	/// </summary>
	/// <param name="type">日志类型</param>
	/// <param name="description">日志详细信息</param>
	public ActivityLog(string type, params string[] description)
	{
		Time = DateTime.Now;
		Type = type;
		Description = string.Join('|', description);
		IsDebug = false;
	}

	/// <summary>
	/// 转换成玩家可读的字符串
	/// </summary>
	public string ToString(Main m)
	{
		string text = Time.ToShortTimeString();
		string format = IText.ConverText(("al_" + Type).Translate(), m);
		object[] args = Description.Split('|');
		return "[" + text + "] " + string.Format(format, args);
	}
}
