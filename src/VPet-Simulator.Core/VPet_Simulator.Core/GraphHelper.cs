using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LinePutScript.Converter;
using LinePutScript.Localization.WPF;

namespace VPet_Simulator.Core;

public static class GraphHelper
{
	/// <summary>
	/// 工作/学习
	/// </summary>
	public class Work : ICloneable
	{
		/// <summary>
		/// 类型
		/// </summary>
		public enum WorkType
		{
			Work,
			Study,
			Play
		}

		public string? nametrans;

		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public string BorderBrush = "0290D5";

		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public string Background = "81d4fa";

		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public string ButtonBackground = "0286C6";

		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public string ButtonForeground = "ffffff";

		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public string Foreground = "0286C6";

		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public double Left = 100.0;

		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public double Top = 160.0;

		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public double Width = 300.0;

		/// <summary>
		/// 工作/学习
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public WorkType Type { get; set; }

		/// <summary>
		/// 工作名称
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public string Name { get; set; } = "";

		/// <summary>
		/// 工作名称 已翻译
		/// </summary>
		public string NameTrans
		{
			get
			{
				if (nametrans == null)
				{
					nametrans = Name.Translate();
				}
				return nametrans;
			}
		}

		/// <summary>
		/// 使用动画名称
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, typeof(Function.LPSConvertToLower), null, null, false, true, false, false)]
		public string Graph { get; set; } = "";

		/// <summary>
		/// 工作盈利/学习基本倍率
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public double MoneyBase { get; set; }

		/// <summary>
		/// 工作体力(食物)消耗倍率
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public double StrengthFood { get; set; }

		/// <summary>
		/// 工作体力(饮料)消耗倍率
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public double StrengthDrink { get; set; }

		/// <summary>
		/// 心情消耗倍率
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public double Feeling { get; set; }

		/// <summary>
		/// 等级限制
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public int LevelLimit { get; set; }

		/// <summary>
		/// 花费时间(分钟)
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public int Time { get; set; }

		/// <summary>
		/// 完成奖励倍率(0+)
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public double FinishBonus { get; set; }

		public void SetStyle(WorkTimer wt)
		{
			wt.Margin = new Thickness(Left, Top, 0.0, 0.0);
			wt.Width = Width;
			wt.Height = Width / 300.0 * 180.0;
			wt.Resources.Clear();
			wt.Resources.Add("BorderBrush", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF" + BorderBrush)));
			wt.Resources.Add("Background", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF" + Background)));
			wt.Resources.Add("ButtonBackground", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#AA" + ButtonBackground)));
			wt.Resources.Add("ButtonBackgroundHover", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF" + ButtonBackground)));
			wt.Resources.Add("ButtonForeground", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF" + ButtonForeground)));
			wt.Resources.Add("Foreground", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF" + Foreground)));
		}

		/// <summary>
		/// 显示工作/学习动画
		/// </summary>
		/// <param name="m"></param>
		public void Display(Main m)
		{
			m.Display(Graph, GraphInfo.AnimatType.A_Start, () =>
			{
				m.DisplayBLoopingForce(Graph);
			});
		}

		/// <summary>
		/// 克隆相同的工作/学习
		/// </summary>
		public object Clone()
		{
			return new Work
			{
				Type = Type,
				Name = Name,
				Graph = Graph,
				MoneyBase = MoneyBase,
				StrengthFood = StrengthFood,
				StrengthDrink = StrengthDrink,
				Feeling = Feeling,
				LevelLimit = LevelLimit,
				Time = Time,
				FinishBonus = FinishBonus,
				BorderBrush = BorderBrush,
				Background = Background,
				ButtonBackground = ButtonBackground,
				ButtonForeground = ButtonForeground,
				Foreground = Foreground,
				Left = Left,
				Top = Top,
				Width = Width
			};
		}
	}

	/// <summary>
	/// 移动
	/// </summary>
	public class Move
	{
		/// <summary>
		/// 定位类型
		/// </summary>
		[Flags]
		public enum DirectionType
		{
			None = 0,
			Left = 1,
			Right = 2,
			Top = 4,
			Bottom = 8,
			LeftGreater = 0x10,
			RightGreater = 0x20,
			TopGreater = 0x40,
			BottomGreater = 0x80
		}

		/// <summary>
		/// 宠物状态模式 (Flag版)
		/// </summary>
		[Flags]
		public enum ModeType
		{
			/// <summary>
			/// 高兴
			/// </summary>
			Happy = 2,
			/// <summary>
			/// 普通
			/// </summary>
			Nomal = 4,
			/// <summary>
			/// 状态不佳
			/// </summary>
			PoorCondition = 8,
			/// <summary>
			/// 生病(躺床)
			/// </summary>
			Ill = 0x10
		}

		private int walklength;

		/// <summary>
		/// 使用动画名称
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, typeof(Function.LPSConvertToLower), null, null, false, true, false, false)]
		public string Graph { get; set; } = "";

		/// <summary>
		/// 定位类型: 需要固定到屏幕边缘启用这个
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public DirectionType LocateType { get; set; }

		/// <summary>
		/// 移动间隔
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public int Interval { get; set; } = 125;

		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		private int checkType { get; set; }

		/// <summary>
		/// 检查类型
		/// </summary>
		public DirectionType CheckType
		{
			get
			{
				return (DirectionType)checkType;
			}
			set
			{
				checkType = (int)value;
			}
		}

		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		private int modeType { get; set; } = 30;

		/// <summary>
		/// 支持的动画模式
		/// </summary>
		public ModeType Mode
		{
			get
			{
				return (ModeType)modeType;
			}
			set
			{
				checkType = (int)value;
			}
		}

		/// <summary>
		/// 检查距离左边
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public int CheckLeft { get; set; } = 100;

		/// <summary>
		/// 检查距离右边
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public int CheckRight { get; set; } = 100;

		/// <summary>
		/// 检查距离上面
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public int CheckTop { get; set; } = 100;

		/// <summary>
		/// 检查距离下面
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public int CheckBottom { get; set; } = 100;

		/// <summary>
		/// 移动速度(X轴)
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public int SpeedX { get; set; }

		/// <summary>
		/// 移动速度(Y轴)
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public int SpeedY { get; set; }

		/// <summary>
		/// 定位位置
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public int LocateLength { get; set; }

		/// <summary>
		/// 移动距离
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public int Distance { get; set; } = 5;

		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		private int triggerType { get; set; }

		/// <summary>
		/// 触发检查类型
		/// </summary>
		public DirectionType TriggerType
		{
			get
			{
				return (DirectionType)triggerType;
			}
			set
			{
				triggerType = (int)value;
			}
		}

		/// <summary>
		/// 检查距离左边
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public int TriggerLeft { get; set; } = 100;

		/// <summary>
		/// 检查距离右边
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public int TriggerRight { get; set; } = 100;

		/// <summary>
		/// 检查距离上面
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public int TriggerTop { get; set; } = 100;

		/// <summary>
		/// 检查距离下面
		/// </summary>
		[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
		public int TriggerBottom { get; set; } = 100;

		public static ModeType GetModeType(IGameSave.ModeType type)
		{
			return type switch
			{
				IGameSave.ModeType.Happy => ModeType.Happy, 
				IGameSave.ModeType.Nomal => ModeType.Nomal, 
				IGameSave.ModeType.PoorCondition => ModeType.PoorCondition, 
				IGameSave.ModeType.Ill => ModeType.Ill, 
				_ => ModeType.Nomal, 
			};
		}

		/// <summary>
		/// 是否可以触发
		/// </summary>
		public bool Triggered(Main m)
		{
			IController controller = m.Core.Controller;
			if (!Mode.HasFlag(GetModeType(m.Core.Save.Mode)))
			{
				return false;
			}
			if (TriggerType == DirectionType.None)
			{
				return true;
			}
			if (TriggerType.HasFlag(DirectionType.Left) && controller.GetWindowsDistanceLeft() > (double)TriggerLeft * controller.ZoomRatio)
			{
				return false;
			}
			if (TriggerType.HasFlag(DirectionType.Right) && controller.GetWindowsDistanceRight() > (double)TriggerRight * controller.ZoomRatio)
			{
				return false;
			}
			if (TriggerType.HasFlag(DirectionType.Top) && controller.GetWindowsDistanceUp() > (double)TriggerTop * controller.ZoomRatio)
			{
				return false;
			}
			if (TriggerType.HasFlag(DirectionType.Bottom) && controller.GetWindowsDistanceDown() > (double)TriggerBottom * controller.ZoomRatio)
			{
				return false;
			}
			if (TriggerType.HasFlag(DirectionType.LeftGreater) && controller.GetWindowsDistanceLeft() < (double)TriggerLeft * controller.ZoomRatio)
			{
				return false;
			}
			if (TriggerType.HasFlag(DirectionType.RightGreater) && controller.GetWindowsDistanceRight() < (double)TriggerRight * controller.ZoomRatio)
			{
				return false;
			}
			if (TriggerType.HasFlag(DirectionType.TopGreater) && controller.GetWindowsDistanceUp() < (double)TriggerTop * controller.ZoomRatio)
			{
				return false;
			}
			if (TriggerType.HasFlag(DirectionType.BottomGreater) && controller.GetWindowsDistanceDown() < (double)TriggerBottom * controller.ZoomRatio)
			{
				return false;
			}
			return true;
		}

		/// <summary>
		/// 是否可以继续动
		/// </summary>
		public bool Checked(IController c)
		{
			if (CheckType == DirectionType.None)
			{
				return true;
			}
			if (CheckType.HasFlag(DirectionType.Left) && c.GetWindowsDistanceLeft() > (double)CheckLeft * c.ZoomRatio)
			{
				return false;
			}
			if (CheckType.HasFlag(DirectionType.Right) && c.GetWindowsDistanceRight() > (double)CheckRight * c.ZoomRatio)
			{
				return false;
			}
			if (CheckType.HasFlag(DirectionType.Top) && c.GetWindowsDistanceUp() > (double)CheckTop * c.ZoomRatio)
			{
				return false;
			}
			if (CheckType.HasFlag(DirectionType.Bottom) && c.GetWindowsDistanceDown() > (double)CheckBottom * c.ZoomRatio)
			{
				return false;
			}
			if (CheckType.HasFlag(DirectionType.LeftGreater) && c.GetWindowsDistanceLeft() < (double)CheckLeft * c.ZoomRatio)
			{
				return false;
			}
			if (CheckType.HasFlag(DirectionType.RightGreater) && c.GetWindowsDistanceRight() < (double)CheckRight * c.ZoomRatio)
			{
				return false;
			}
			if (CheckType.HasFlag(DirectionType.TopGreater) && c.GetWindowsDistanceUp() < (double)CheckTop * c.ZoomRatio)
			{
				return false;
			}
			if (CheckType.HasFlag(DirectionType.BottomGreater) && c.GetWindowsDistanceDown() < (double)CheckBottom * c.ZoomRatio)
			{
				return false;
			}
			return true;
		}

		/// <summary>
		/// 获取兼容支持下个播放的移动
		/// </summary>
		public Move? GetCompatibilityMove(Main main)
		{
			List<Move> list = new List<Move>();
			bool flag = SpeedX > 0;
			bool flag2 = SpeedY > 0;
			foreach (Move move in main.Core.Graph.GraphConfig.Moves)
			{
				int num = 0;
				if (SpeedX != 0 && move.SpeedX != 0)
				{
					num = ((move.SpeedX > 0 == flag) ? (num + 1) : (num - 1));
				}
				if (SpeedY != 0 && move.SpeedY != 0)
				{
					num = ((move.SpeedY > 0 == flag2) ? (num + 1) : (num - 1));
				}
				if (num >= 0 && move.Triggered(main))
				{
					list.Add(move);
				}
			}
			if (list.Count == 0)
			{
				return null;
			}
			return list[Function.Rnd.Next(list.Count)];
		}

		/// <summary>
		/// 显示开始移动 (假设已经检查过了)
		/// </summary>
		public void Display(Main m)
		{
			m.Event_MoveStartInvoke(this);
			walklength = 0;
			m.CountNomal = 0;
			m.Display(Graph, GraphInfo.AnimatType.A_Start, () =>
			{
				if (m.MoveTimerSmartMove)
				{
					switch (LocateType)
					{
					case DirectionType.Top:
						m.Core.Controller.MoveWindows(0.0, (0.0 - m.Core.Controller.GetWindowsDistanceUp()) / m.Core.Controller.ZoomRatio - (double)LocateLength);
						break;
					case DirectionType.Bottom:
						m.Core.Controller.MoveWindows(0.0, m.Core.Controller.GetWindowsDistanceDown() / m.Core.Controller.ZoomRatio + (double)LocateLength);
						break;
					case DirectionType.Left:
						m.Core.Controller.MoveWindows((0.0 - m.Core.Controller.GetWindowsDistanceLeft()) / m.Core.Controller.ZoomRatio - (double)LocateLength, 0.0);
						break;
					case DirectionType.Right:
						m.Core.Controller.MoveWindows(m.Core.Controller.GetWindowsDistanceRight() / m.Core.Controller.ZoomRatio + (double)LocateLength, 0.0);
						break;
					}
					m.MoveTimerPoint = new Point(SpeedX, SpeedY);
					m.MoveTimer.Interval = Interval;
					m.MoveTimer.Start();
				}
				Displaying(m);
			});
		}

		/// <summary>
		/// 显示正在移动
		/// </summary>
		/// <param name="m"></param>
		public void Displaying(Main m)
		{
			if (!Checked(m.Core.Controller))
			{
				if (Function.Rnd.Next(5) <= 1)
				{
					Move compatibilityMove = GetCompatibilityMove(m);
					if (compatibilityMove != null)
					{
						compatibilityMove.Display(m);
						return;
					}
				}
				StopMoving(m);
				return;
			}
			if (Function.Rnd.Next(walklength++) < Distance)
			{
				m.Display(Graph, GraphInfo.AnimatType.B_Loop, () =>
				{
					Displaying(m);
				});
				return;
			}
			if (Function.Rnd.Next(5) <= 1)
			{
				Move compatibilityMove2 = GetCompatibilityMove(m);
				if (compatibilityMove2 != null)
				{
					compatibilityMove2.Display(m);
					return;
				}
			}
			StopMoving(m);
		}

		private void StopMoving(Main m)
		{
			if (m.Core.Controller.RePositionActive)
			{
				m.Core.Controller.ResetPosition();
			}
			m.Core.Controller.RePositionActive = !m.Core.Controller.CheckPosition();
			m.MoveTimer.Enabled = false;
			m.Display(Graph, GraphInfo.AnimatType.C_End, () =>
			{
				m.Event_MoveEndInvoke(this);
				m.DisplayToNomal();
			});
		}
	}

	internal static string[][]? graphtypevalue;

	/// <summary>
	/// 动画类型默认前文本
	/// </summary>
	public static string[][] GraphTypeValue
	{
		get
		{
			if (graphtypevalue == null)
			{
				List<string[]> list = new List<string[]>();
				string[] names = Enum.GetNames(typeof(GraphInfo.GraphType));
				foreach (string text in names)
				{
					list.Add(text.ToLowerInvariant().Split('_'));
				}
				graphtypevalue = list.ToArray();
			}
			return graphtypevalue;
		}
	}

	/// <summary>
	/// 使用RunImage 从0开始运行该动画 若无RunImage 则使用Run
	/// </summary>
	/// <param name="graph">动画接口</param>
	/// <param name="parant">显示位置</param>
	/// <param name="EndAction">结束方法</param>
	/// <param name="image">额外图片</param>
	public static void Run(this IGraph graph, Decorator parant, ImageSource image, Action? EndAction = null)
	{
		if (graph is IGraph.IRunImage runImage)
		{
			runImage.Run(parant, image, EndAction);
		}
		else
		{
			graph.Run(parant, EndAction);
		}
	}

	/// <summary>
	/// 使用ImageRun 指定图像图像控件准备运行该动画
	/// </summary>
	/// <param name="graph">动画接口</param>
	/// <param name="img">用于显示的Image</param>
	/// <param name="EndAction">结束动画</param>
	/// <returns>准备好的线程</returns>
	public static Task? Run(this IGraph graph, Image img, Action? EndAction = null)
	{
		if (graph is Picture.IImageRun imageRun)
		{
			return imageRun.Run(img, EndAction);
		}
		return null;
	}
}
