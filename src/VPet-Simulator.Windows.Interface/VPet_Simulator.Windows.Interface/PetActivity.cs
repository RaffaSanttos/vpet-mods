using System;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 效果适用的宠物状态；基础活动按或组合，Schedule 要求日程开启
/// </summary>
[Flags]
public enum PetActivity
{
	/// <summary>不适用于任何活动</summary>
	None = 0,
	/// <summary>空闲时的恢复、消耗及上限调整。</summary>
	Idle = 1,
	/// <summary>睡眠时的恢复及上限调整。</summary>
	Sleep = 2,
	/// <summary>学习</summary>
	Study = 4,
	/// <summary>工作</summary>
	Work = 8,
	/// <summary>娱乐</summary>
	Play = 0x10,
	/// <summary>旅行</summary>
	Travel = 0x20,
	/// <summary>其他活动</summary>
	Other = 0x40,
	/// <summary>仅在使用物品时调整属性收益倍率</summary>
	TakeItem = 0x80,
	/// <summary>适用于所有基础活动，不要求日程开启</summary>
	All = Idle | Sleep | Study | Work | Play | Travel | Other | TakeItem,
	/// <summary>要求日程开启；单独使用时适用于所有基础活动</summary>
	Schedule = 0x100,
	/// <summary>仅适用于对应的已启用日程工作状态</summary>
	ScheduleWork = Work | Schedule,
	ScheduleStudy = Study | Schedule,
	SchedulePlay = Play | Schedule
}
