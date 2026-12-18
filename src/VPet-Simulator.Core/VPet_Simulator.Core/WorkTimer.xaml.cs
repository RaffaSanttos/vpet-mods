using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using LinePutScript.Localization.WPF;

namespace VPet_Simulator.Core;

/// <summary>
/// WorkTimer.xaml 的交互逻辑
/// </summary>
/// <summary>
/// WorkTimer
/// </summary>
public partial class WorkTimer : Viewbox, IComponentConnector
{
	/// <summary>
	/// 完成工作信息
	/// </summary>
	public struct FinishWorkInfo
	{
		/// <summary>
		/// 停止工作的原因
		/// </summary>
		public enum StopReason
		{
			/// <summary>
			/// 时间结束完成
			/// </summary>
			TimeFinish,
			/// <summary>
			/// 玩家手动停止
			/// </summary>
			MenualStop,
			/// <summary>
			/// 因为状态等停止
			/// </summary>
			StateFail,
			/// <summary>
			/// 其他原因
			/// </summary>
			Other
		}

		/// <summary>
		/// 当前完成工作
		/// </summary>
		public GraphHelper.Work work;

		/// <summary>
		/// 当前完成工作收入
		/// </summary>
		public double count;

		/// <summary>
		/// 当前完成工作花费时间 (分钟)
		/// </summary>
		public double spendtime;

		/// <summary>
		/// 停止原因
		/// </summary>
		public StopReason Reason;

		/// <summary>
		/// 完成工作信息
		/// </summary>
		/// <param name="work">当前工作</param>
		/// <param name="count">当前盈利(自动计算附加)</param>
		public FinishWorkInfo(GraphHelper.Work work, double count, StopReason reason)
		{
			this.work = work;
			this.count = count * (1.0 + work.FinishBonus);
			spendtime = work.Time;
			Reason = reason;
		}

		/// <summary>
		/// 完成工作信息
		/// </summary>
		/// <param name="work">当前工作</param>
		/// <param name="count">当前盈利(自动计算附加)</param>
		public FinishWorkInfo(GraphHelper.Work work, double count, DateTime starttime, StopReason reason)
		{
			this.work = work;
			this.count = count * (1.0 + work.FinishBonus);
			spendtime = DateTime.Now.Subtract(starttime).TotalMinutes;
			Reason = reason;
		}
	}

	private Main m;

	/// <summary>
	/// 显示模式
	/// 0 = 默认
	/// 1 = 剩余时间
	/// 2 = 已获取(金钱/等级)
	/// </summary>
	public int DisplayType;

	/// <summary>
	/// 累计获得的钱/经验值
	/// </summary>
	public double GetCount;

	/// <summary>
	/// 开始时间
	/// </summary>
	public DateTime StartTime;

	/// <summary>
	/// 任务完成时调用该参数
	/// </summary>
	public event Action<FinishWorkInfo>? E_FinishWork;

	public WorkTimer(Main m)
	{
		InitializeComponent();
		this.m = m;
		m.TimeUIHandle += M_TimeUIHandle;
	}

	/// <summary>
	/// UI相关显示
	/// </summary>
	/// <param name="m"></param>
	private void M_TimeUIHandle(Main m)
	{
		if (Visibility == Visibility.Collapsed || m.NowWork == null)
		{
			return;
		}
		TimeSpan timeSpan = DateTime.Now - StartTime;
		if (timeSpan.TotalMinutes > (double?)m.NowWork?.Time)
		{
			FinishWorkInfo fwi = new FinishWorkInfo(m.NowWork, GetCount, FinishWorkInfo.StopReason.TimeFinish);
			if (m.NowWork.Type == GraphHelper.Work.WorkType.Work)
			{
				m.Core.Save.Money += GetCount * m.NowWork.FinishBonus;
				Stop(() =>
				{
					m.SayRnd("{2}完成啦, 累计赚了 {0:f2} 金钱\n共计花费了{1}分钟".Translate(fwi.count, fwi.spendtime, fwi.work.NameTrans), force: true);
				}, FinishWorkInfo.StopReason.TimeFinish);
			}
			else
			{
				m.Core.Save.Exp += GetCount * m.NowWork.FinishBonus;
				Stop(() =>
				{
					m.SayRnd("{2}完成啦, 累计获得 {0:f2} 经验\n共计花费了{1}分钟".Translate(fwi.count, fwi.spendtime, fwi.work.NameTrans), force: true);
				}, FinishWorkInfo.StopReason.TimeFinish);
			}
			return;
		}
		TimeSpan ts = TimeSpan.FromMinutes((double)m.NowWork.Time) - timeSpan;
		PBLeft.Value = timeSpan.TotalMinutes;
		switch (DisplayType)
		{
		default:
			ShowTimeSpan(timeSpan);
			break;
		case 1:
			ShowTimeSpan(ts);
			break;
		case 2:
			tNumber.Text = GetCount.ToString("f0");
			if (m.NowWork.Type == GraphHelper.Work.WorkType.Work)
			{
				tNumberUnit.Text = "钱".Translate();
			}
			else
			{
				tNumberUnit.Text = "EXP";
			}
			break;
		case 3:
			break;
		}
	}

	public void ShowTimeSpan(TimeSpan ts)
	{
		if (ts.TotalSeconds < 90.0)
		{
			tNumber.Text = ts.TotalSeconds.ToString("f1");
			tNumberUnit.Text = "秒".Translate();
		}
		else if (ts.TotalMinutes < 90.0)
		{
			tNumber.Text = ts.TotalMinutes.ToString("f1");
			tNumberUnit.Text = "分钟".Translate();
		}
		else
		{
			tNumber.Text = ts.TotalHours.ToString("f1");
			tNumberUnit.Text = "小时".Translate();
		}
	}

	public void DisplayUI()
	{
		if (DisplayType == 3)
		{
			btnSwitch.Opacity = 0.5;
			DisplayBorder.Visibility = Visibility.Collapsed;
		}
		else
		{
			btnSwitch.Opacity = 1.0;
			DisplayBorder.Visibility = Visibility.Visible;
			btnStop.Content = "停止".Translate() + m.NowWork.NameTrans;
			switch (DisplayType)
			{
			default:
				tNow.Text = "当前已{0}".Translate(m.NowWork.NameTrans);
				break;
			case 1:
				tNow.Text = "剩余{0}时间".Translate(m.NowWork.NameTrans);
				break;
			case 2:
				if (m.NowWork.Type == GraphHelper.Work.WorkType.Work)
				{
					tNow.Text = "累计金钱收益".Translate();
				}
				else
				{
					tNow.Text = "获得经验值".Translate();
				}
				break;
			}
		}
		M_TimeUIHandle(m);
	}

	private void SwitchState_Click(object sender, RoutedEventArgs e)
	{
		DisplayType++;
		if (DisplayType >= 4)
		{
			DisplayType = 0;
		}
		DisplayUI();
	}

	public void Start(GraphHelper.Work work)
	{
		Visibility = Visibility.Visible;
		m.State = Main.WorkingState.Work;
		m.NowWork = work;
		StartTime = DateTime.Now;
		GetCount = 0.0;
		work.SetStyle(this);
		work.Display(m);
		m.Event_WorkStartInvoke(work);
		PBLeft.Maximum = work.Time;
		DisplayUI();
	}

	/// <summary>
	/// 停止工作
	/// </summary>
	/// <param name="then"></param>
	public void Stop(Action? then = null, FinishWorkInfo.StopReason reason = FinishWorkInfo.StopReason.MenualStop)
	{
		if (m.State == Main.WorkingState.Work && m.NowWork != null)
		{
			FinishWorkInfo obj = new FinishWorkInfo(m.NowWork, GetCount, StartTime, reason);
			E_FinishWork?.Invoke(obj);
		}
		Visibility = Visibility.Collapsed;
		m.State = Main.WorkingState.Nomal;
		m.Display(m.NowWork?.Graph, GraphInfo.AnimatType.C_End, then ?? m.DisplayNomal);
	}

	private void btnStop_Click(object sender, RoutedEventArgs e)
	{
		Stop();
	}
}
