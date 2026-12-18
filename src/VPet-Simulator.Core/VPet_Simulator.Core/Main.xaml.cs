using System;
using System.Collections.Generic;
using System.Linq;
using System.Media;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using LinePutScript;
using LinePutScript.Localization.WPF;
using Panuon.WPF.UI;

namespace VPet_Simulator.Core;

/// <summary>
/// Main.xaml 的交互逻辑
/// </summary>
/// <summary>
/// Main
/// </summary>
public partial class Main : ContentControlX, IDisposable, IComponentConnector
{
	/// <summary>本体属性变化或物品收益的倍率，默认均为 1。</summary>
	public class AttributeModifiers
	{
		public double Strength { get; set; } = 1.0;

		public double Food { get; set; } = 1.0;

		public double Drink { get; set; } = 1.0;

		public double Feeling { get; set; } = 1.0;

		public double Health { get; set; } = 1.0;

		public double Money { get; set; } = 1.0;

		public double Experience { get; set; } = 1.0;

		public double Likability { get; set; } = 1.0;

		public double StrengthCost { get; set; } = 1.0;

		public double FoodCost { get; set; } = 1.0;

		public double DrinkCost { get; set; } = 1.0;

		public double FeelingCost { get; set; } = 1.0;

		public double HealthCost { get; set; } = 1.0;
	}

	/// <summary>
	/// 当前正在的状态
	/// </summary>
	public enum WorkingState
	{
		/// <summary>
		/// 默认:啥都没干
		/// </summary>
		Nomal,
		/// <summary>
		/// 正在干活/学习中
		/// </summary>
		Work,
		/// <summary>
		/// 睡觉
		/// </summary>
		Sleep,
		/// <summary>
		/// 旅游中
		/// </summary>
		Travel,
		/// <summary>
		/// 其他状态,给开发者留个空位计算
		/// </summary>
		Empty
	}

	/// <summary>
	/// 游戏核心
	/// </summary>
	public GameCore Core;

	private volatile bool disposed;

	/// <summary>
	/// 菜单栏
	/// </summary>
	public ToolBar ToolBar;

	/// <summary>
	/// 消息栏
	/// </summary>
	public IMassageBar MsgBar;

	/// <summary>
	/// 工作显示栏
	/// </summary>
	public WorkTimer WorkTimer;

	/// <summary>
	/// 如果不开启功能模式,默认状态设置
	/// </summary>
	public IGameSave.ModeType NoFunctionMOD;

	public SoundPlayer soundPlayer = new SoundPlayer();

	public bool windowMediaPlayerAvailable = true;

	public List<string> ErrorMessage = new List<string>();

	/// <summary>
	/// 当前是否正在播放
	/// </summary>
	public bool PlayingVoice;

	public bool MoveTimerSmartMove;

	/// <summary>
	/// 默认点击事件
	/// </summary>
	public Action? DefaultClickAction;

	/// <summary>
	/// 默认长按事件
	/// </summary>
	public Action? DefaultPressAction;

	public bool isPress;

	private long presstime;

	private int wavetimes;

	private int switchcount;

	private bool? waveleft;

	private bool? wavetop;

	private DateTime wavespan;

	/// <summary>
	/// 当前动画类型
	/// </summary>
	public GraphInfo DisplayType = new GraphInfo("");

	/// <summary>
	/// 默认循环次数
	/// </summary>
	public int CountNomal;

	private int looptimes;

	private int rasetype = int.MinValue;

	private bool petgridcrlf = true;

	private int nodisplayLoop;

	public const int TreeRND = 5;

	/// <summary>
	/// 事件Timer
	/// </summary>
	public System.Timers.Timer EventTimer = new System.Timers.Timer(15000.0)
	{
		AutoReset = true,
		Enabled = true
	};

	/// <summary>
	/// 随机表情的方法, 修改这个方法可以使用指定类型的说话表情
	/// </summary>
	public Func<string, string> SayRndFunction;

	/// <summary>
	/// 说话处理 (请不要阻塞该处理)
	/// </summary>
	public List<Action<SayInfo>> SayProcess = new List<Action<SayInfo>>();

	private int labeldisplaycount = 100;

	private int labeldisplayhash;

	private System.Timers.Timer labeldisplaytimer = new System.Timers.Timer(10.0)
	{
		AutoReset = true
	};

	private double labeldisplaychangenum1;

	private double labeldisplaychangenum2;

	public GraphHelper.Work? NowWork;

	/// <summary>
	/// 想要随机显示的接口 (return:是否成功)
	/// </summary>
	public List<Func<bool>> RandomInteractionAction = new List<Func<bool>>();

	/// <summary>
	/// 定点移动位置向量
	/// </summary>
	public Point MoveTimerPoint = new Point(0.0, 0.0);

	/// <summary>
	/// 定点移动定时器
	/// </summary>
	public System.Timers.Timer MoveTimer = new System.Timers.Timer();

	private System.Timers.Timer SmartMoveTimer = new System.Timers.Timer(1200.0)
	{
		AutoReset = true
	};

	/// <summary>
	/// 是否启用智能移动
	/// </summary>
	private bool SmartMove;

	/// <summary>
	/// 当前状态
	/// </summary>
	public WorkingState State;

	/// <summary>
	/// 工作检测
	/// </summary>
	public Func<GraphHelper.Work, bool>? WorkCheck;

	/// <summary>
	/// 是否开始运行
	/// </summary>
	public bool IsWorking { get; private set; }

	/// <summary>
	/// 声音音量
	/// </summary>
	public double PlayVoiceVolume
	{
		get
		{
			return Dispatcher.Invoke(() => VoicePlayer.Volume);
		}
		set
		{
			Dispatcher.Invoke(() => VoicePlayer.Volume = value);
		}
	}

	/// <summary>
	/// 显示默认情况, 默认为默认动画
	/// </summary>
	public Action DisplayNomal { get; set; }

	/// <summary>
	/// 旅行状态的默认显示。其他动作正常播放，并在结束后通过 DisplayToNomal 返回这里。
	/// </summary>
	public Action? DisplayTravel { get; set; }

	/// <summary>
	/// 尝试触发移动
	/// </summary>
	public Func<bool> DisplayMove { get; set; }

	/// <summary>
	/// 显示待机情况 (只有符合条件的才会显示)
	/// </summary>
	public Func<bool> DisplayIdel { get; set; }

	/// <summary>
	/// 显示待机(模式1)情况
	/// </summary>
	public Action DisplayIdel_StateONE { get; set; }

	/// <summary>
	/// 显示摸头情况
	/// </summary>
	public Action DisplayTouchHead { get; set; }

	/// <summary>
	/// 显示摸身体情况
	/// </summary>
	public Action DisplayTouchBody { get; set; }

	/// <summary>
	/// 上次交互时间
	/// </summary>
	public DateTime LastInteractionTime { get; set; } = DateTime.Now;

	/// <summary>当前活动的属性变化倍率；默认不调整本体变化。</summary>
	public AttributeModifiers? AttributeModifier { get; set; }

	/// <summary>最近一次工作、学习或娱乐结算的状态效率倍率，不含 Buff 加成。</summary>
	public double WorkEfficiency { get; private set; } = 1.0;

	/// <summary>
	/// 判断是否是闲置状态
	/// </summary>
	public bool IsIdel
	{
		get
		{
			if (DisplayType.Type == GraphInfo.GraphType.Default || DisplayType.Type == GraphInfo.GraphType.Work)
			{
				return !isPress;
			}
			return false;
		}
	}

	/// <summary>
	/// 刷新时间时会调用该方法
	/// </summary>
	public event Action<Main>? TimeHandle;

	/// <summary>
	/// 刷新时间时会调用该方法,在所有任务处理完之后
	/// </summary>
	public event Action<Main>? TimeUIHandle;

	/// <summary>
	/// 当发生摸头时触发改方法
	/// </summary>
	public event Action? Event_TouchHead;

	/// <summary>
	/// 当发生摸身体时触发改方法
	/// </summary>
	public event Action? Event_TouchBody;

	/// <summary>
	/// 显示过的动画
	/// </summary>
	public event Action<GraphInfo>? GraphDisplayHandler;

	/// <summary>
	/// 处理说话内容
	/// </summary>
	[Obsolete("Use SayProcess instead")]
	public event Action<string>? OnSay;

	/// <summary>
	/// 状态计算Handle
	/// </summary>
	public event Action? FunctionSpendHandle;

	/// <summary>
	/// 任务开始时调用该参数
	/// </summary>
	public event Action<GraphHelper.Work>? Event_WorkStart;

	/// <summary>
	/// 任务完成时调用该参数 (重定向至WorkTimer.E_FinishWork)
	/// </summary>
	public event Action<WorkTimer.FinishWorkInfo> Event_WorkEnd
	{
		add
		{
			if (WorkTimer != null)
			{
				WorkTimer.E_FinishWork += value;
			}
		}
		remove
		{
			if (WorkTimer != null)
			{
				WorkTimer.E_FinishWork -= value;
			}
		}
	}

	/// <summary>
	/// 移动开始前(未播放动画)调用该参数
	/// </summary>
	public event Action<GraphHelper.Move>? Event_MoveStart;

	/// <summary>
	/// 移动结束后(播放完动画)调用该参数
	/// </summary>
	public event Action<GraphHelper.Move>? Event_MoveEnd;

	public void Load_0_BaseConsole()
	{
		Dispatcher.Invoke(() =>
		{
			WorkTimer = new WorkTimer(this);
			WorkTimer.Visibility = Visibility.Collapsed;
			UIGrid.Children.Add(WorkTimer);
			ToolBar = new ToolBar(this);
			ToolBar.Visibility = Visibility.Collapsed;
			UIGrid.Children.Add(ToolBar);
			MsgBar = new MessageBar(this);
			MsgBar.Visibility = Visibility.Collapsed;
			UIGrid.Children.Add(MsgBar.This);
		});
	}

	public void Load_3_BindingTimer()
	{
		EventTimer.Elapsed += (object? s, ElapsedEventArgs e) =>
		{
			EventTimer_Elapsed();
		};
		MoveTimer.Elapsed += MoveTimer_Elapsed;
		SmartMoveTimer.Elapsed += SmartMoveTimer_Elapsed;
	}

	/// <summary>
	/// 等待图像加载，统一统计进度，避免为每个动画单独启动轮询任务。
	/// </summary>
	public async Task Load_2_WaitGraph(Action<int>? WaitCountAction = null)
	{
		GraphCore graph = Core.Graph;
		DateTime nextProgress = DateTime.UtcNow.AddSeconds(2.0);
		while (true)
		{
			int num = ErrorMessage.Count;
			bool flag = false;
			foreach (Dictionary<GraphInfo.AnimatType, List<IGraph>> value in graph.GraphsList.Values)
			{
				foreach (List<IGraph> value2 in value.Values)
				{
					for (int i = 0; i < value2.Count; i++)
					{
						IGraph graph2 = value2[i];
						if (graph2.IsFail)
						{
							ErrorMessage.Add(graph2.FailMessage);
							value2.RemoveAt(i--);
							num++;
						}
						else if (graph2.IsReady)
						{
							num++;
						}
						else
						{
							flag = true;
						}
					}
				}
			}
			if (DateTime.UtcNow >= nextProgress)
			{
				WaitCountAction?.Invoke(num);
				nextProgress = DateTime.UtcNow.AddSeconds(2.0);
			}
			if (!flag)
			{
				break;
			}
			await Task.Delay(100).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	/// <summary>
	/// 开始运行
	/// </summary>
	/// <param name="startUPGraph">开始运行初始动画</param>
	public void Load_4_Start(IGraph? startUPGraph = null)
	{
		IGraph ig = startUPGraph ?? Core.Graph.FindGraph(Core.Graph.FindName(GraphInfo.GraphType.StartUP), GraphInfo.AnimatType.Single, Core.Save.Mode);
		if (ig == null)
		{
			ig = Core.Graph.FindGraph(Core.Graph.FindName(GraphInfo.GraphType.Default), GraphInfo.AnimatType.Single, Core.Save.Mode);
		}
		if (ig == null)
		{
			MessageBox.Show("Did not find the Default animation, please check the graph configuration.", "Error", MessageBoxButton.OK, MessageBoxImage.Hand);
			return;
		}
		Task.Run(() =>
		{
			ig.Run(PetGrid, () =>
			{
				DisplayNomal();
			});
		});
		IsWorking = true;
	}

	/// <summary>
	/// 等待图像加载和开始
	/// </summary>
	public void Load_24_WaitAndStart()
	{
		Load_2_WaitGraph().Wait();
		Load_4_Start();
	}

	/// <summary>
	/// 等待图像加载和开始
	/// </summary>
	/// <param name="WaitCountAction">当前已等待图像个数</param>
	/// <param name="startUPGraph">开始运行初始动画</param>
	public void Load_24_WaitAndStart(Action<int> WaitCountAction, IGraph? startUPGraph = null)
	{
		Load_2_WaitGraph(WaitCountAction).Wait();
		Load_4_Start(startUPGraph);
	}

	public Main(GameCore core)
	{
		InitializeComponent();
		Core = core;
		labeldisplaytimer.Elapsed += Labledisplaytimer_Elapsed;
		Event_MoveEnd += (GraphHelper.Move _) =>
		{
			MoveSideHideCheck();
		};
		DisplayNomal = DisplayDefault;
		DisplayMove = DisplayToMove;
		DisplayIdel = DisplayToIdel;
		DisplayIdel_StateONE = DisplayToIdel_StateONE;
		DisplayTouchBody = DisplayToTouchBody;
		DisplayTouchHead = DisplayToTouchHead;
		SayRndFunction = (string x) => Core.Graph.FindName(GraphInfo.GraphType.Say) ?? Core.Graph.FindName(GraphInfo.GraphType.Default) ?? "";
		if (!core.Controller.EnableFunction)
		{
			Core.Save.Mode = NoFunctionMOD;
		}
	}

	/// <summary>
	/// 加载所有步骤并开始
	/// </summary>
	/// <param name="WaitCountAction">当前已等待图像个数</param>
	/// <param name="startUPGraph">开始运行初始动画</param>
	public void LoadALL(Action<int>? WaitCountAction = null, IGraph? startUPGraph = null)
	{
		Load_0_BaseConsole();
		Load_2_TouchEvent();
		Load_2_WaitGraph(WaitCountAction).Wait();
		Load_3_BindingTimer();
		Load_4_Start(startUPGraph);
	}

	private void Labledisplaytimer_Elapsed(object? sender, ElapsedEventArgs e)
	{
		if (disposed)
		{
			return;
		}
		if (--labeldisplaycount <= 0)
		{
			labeldisplaytimer.Enabled = false;
			labeldisplaychangenum1 = 0.0;
			labeldisplaychangenum2 = 0.0;
			Dispatcher.Invoke(() =>
			{
				LabelDisplay.Visibility = Visibility.Collapsed;
			});
		}
		else if (labeldisplaycount < 50)
		{
			Dispatcher.Invoke(() =>
			{
				LabelDisplay.Opacity = labeldisplaycount / 50;
			});
		}
	}

	/// <summary>
	/// 自动加载触摸事件
	/// </summary>
	public void Load_2_TouchEvent()
	{
		Core.TouchEvent.Add(new TouchArea(new Point(0.0, 0.0), new Size(500.0, 500.0), () =>
		{
			if (DisplayType.Type == GraphInfo.GraphType.SideHide_Left_Main || DisplayType.Type == GraphInfo.GraphType.SideHide_Left_Rise)
			{
				Core.Controller.MoveWindows((0.0 - Core.Controller.GetWindowsDistanceLeft()) / Core.Controller.ZoomRatio, 0.0);
				DisplayCEndtoNomal(Core.Graph.FindName(GraphInfo.GraphType.SideHide_Left_Main));
				return true;
			}
			if (DisplayType.Type == GraphInfo.GraphType.SideHide_Right_Main || DisplayType.Type == GraphInfo.GraphType.SideHide_Right_Rise)
			{
				Core.Controller.MoveWindows(Core.Controller.GetWindowsDistanceRight() / Core.Controller.ZoomRatio, 0.0);
				DisplayCEndtoNomal(Core.Graph.FindName(GraphInfo.GraphType.SideHide_Right_Main));
				return true;
			}
			return false;
		}));
		Core.TouchEvent.Add(new TouchArea(Core.Graph.GraphConfig.TouchHeadLocate, Core.Graph.GraphConfig.TouchHeadSize, () =>
		{
			DisplayTouchHead();
			return true;
		}));
		Core.TouchEvent.Add(new TouchArea(Core.Graph.GraphConfig.TouchBodyLocate, Core.Graph.GraphConfig.TouchBodySize, () =>
		{
			DisplayTouchBody();
			return true;
		}));
		for (int num = 0; num < 4; num++)
		{
			IGameSave.ModeType m = (IGameSave.ModeType)num;
			Core.TouchEvent.Add(new TouchArea(Core.Graph.GraphConfig.TouchRaisedLocate[num], Core.Graph.GraphConfig.TouchRaisedSize[num], () =>
			{
				if (Core.Save.Mode == m)
				{
					DisplayRaised();
					return true;
				}
				return false;
			}, isPress: true));
		}
	}

	/// <summary>
	/// 播放语音 语音播放时不会停止播放说话表情
	/// </summary>
	/// <param name="VoicePath">语音位置</param>
	public void PlayVoice(Uri VoicePath)
	{
		PlayingVoice = true;
		if (windowMediaPlayerAvailable)
		{
			Dispatcher.Invoke(() =>
			{
				VoicePlayer.Clock = new MediaTimeline(VoicePath).CreateClock();
				VoicePlayer.Clock.Completed += Clock_Completed;
				VoicePlayer.MediaFailed += MediaPlayer_MediaFailed;
				VoicePlayer.Play();
			});
		}
		else
		{
			soundPlayer.SoundLocation = VoicePath.LocalPath;
			soundPlayer.LoadAsync();
		}
	}

	private void MediaPlayer_MediaFailed(object? sender, ExceptionRoutedEventArgs e)
	{
		if (windowMediaPlayerAvailable)
		{
			windowMediaPlayerAvailable = false;
			PlayingVoice = false;
			MessageBoxX.Show("音频播放失败,已尝试自动切换到备用播放器. 如果问题持续,请检查是否已安装WindowsMediaPlayer".Translate(), "音频错误".Translate(), MessageBoxIcon.Warning);
		}
	}

	private void Clock_Completed(object? sender, EventArgs e)
	{
		PlayingVoice = false;
		VoicePlayer.Clock = null;
	}

	private void SmartMoveTimer_Elapsed(object? sender, ElapsedEventArgs e)
	{
		MoveTimerSmartMove = false;
	}

	private void MoveTimer_Elapsed(object? sender, ElapsedEventArgs e)
	{
		if (disposed)
		{
			return;
		}
		if (DisplayType.Type != GraphInfo.GraphType.Move || !MoveTimerSmartMove)
		{
			MoveTimer.Stop();
			return;
		}
		Core.Controller.MoveWindows(MoveTimerPoint.X, MoveTimerPoint.Y);
		double num = -500.0 * Core.Controller.ZoomRatio;
		if (Core.Controller.GetWindowsDistanceLeft() < num)
		{
			Console.WriteLine("当前动画移动设计错误: 已到达边界 左侧\n动画名称: {0}\n距离: {1}".Translate(DisplayType.Name, Core.Controller.GetWindowsDistanceLeft()));
		}
		else if (Core.Controller.GetWindowsDistanceRight() < num)
		{
			Console.WriteLine("当前动画移动设计错误: 已到达边界 右侧\n动画名称: {0}\n距离: {1}".Translate(DisplayType.Name, Core.Controller.GetWindowsDistanceRight()));
		}
		else if (Core.Controller.GetWindowsDistanceUp() < num)
		{
			Console.WriteLine("当前动画移动设计错误: 已到达边界 上侧\n动画名称: {0}\n距离: {1}".Translate(DisplayType.Name, Core.Controller.GetWindowsDistanceUp()));
		}
		else if (Core.Controller.GetWindowsDistanceDown() < num)
		{
			Console.WriteLine("当前动画移动设计错误: 已到达边界 下侧\n动画名称: {0}\n距离: {1}".Translate(DisplayType.Name, Core.Controller.GetWindowsDistanceDown()));
		}
		MoveTimer.Start();
	}

	private readonly ManualResetEventSlim _mouseReleaseSignal = new ManualResetEventSlim(initialState: false);

	private void MainGrid_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		isPress = true;
		CountNomal = 0;
		_mouseReleaseSignal.Reset();
		Point clickMp = e.GetPosition(MainGrid);
		long num = (presstime = DateTime.Now.Ticks);
		Task.Run(() =>
		{
			_mouseReleaseSignal.Wait(Math.Max(1, Core.Controller.PressLength));
			if (presstime != num)
			{
				return;
			}
			Point mp = clickMp;
			if (isPress)
			{
				Dispatcher.Invoke(() =>
				{
					mp = Mouse.GetPosition(MainGrid);
				});
			}
			if (isPress && presstime == num)
			{
				LastInteractionTime = DateTime.Now;
				foreach (TouchArea item in Core.TouchEvent)
				{
					if (item.IsPress && item.Touch(mp) && item.DoAction())
					{
						return;
					}
				}
				DefaultPressAction?.Invoke();
			}
			else
			{
				LastInteractionTime = DateTime.Now;
				foreach (TouchArea item2 in Core.TouchEvent)
				{
					if (!item2.IsPress && item2.Touch(mp) && item2.DoAction())
					{
						return;
					}
				}
				if (DisplayType.Type != GraphInfo.GraphType.Default)
				{
					CleanState();
					if (!IsIdel && State != WorkingState.Sleep && DisplayStop(DisplayToNomal))
					{
						return;
					}
				}
				DefaultClickAction?.Invoke();
			}
		});
	}

	private void MainGrid_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
	{
		isPress = false;
		_mouseReleaseSignal.Set();
		if (DisplayType.Type.ToString().StartsWith("Raised"))
		{
			MainGrid.MouseMove -= MainGrid_MouseWave;
			MainGrid.MouseMove -= MainGrid_MouseMove;
			MainGrid.MouseMove += MainGrid_MouseWave;
			rasetype = -1;
			DisplayRaising();
		}
		else if (SmartMove)
		{
			MoveTimerSmartMove = true;
			SmartMoveTimer.Enabled = false;
			SmartMoveTimer.Start();
		}
		MainGrid.ReleaseMouseCapture();
	}

	private void MainGrid_MouseMove(object sender, MouseEventArgs e)
	{
		if (!MainGrid.CaptureMouse() || !isPress)
		{
			MainGrid.MouseMove -= MainGrid_MouseWave;
			MainGrid.MouseMove -= MainGrid_MouseMove;
			MainGrid.MouseMove += MainGrid_MouseWave;
			rasetype = -1;
			DisplayRaising();
			return;
		}
		Point position = e.GetPosition(MainGrid);
		double num = position.X - Core.Graph.GraphConfig.RaisePoint[(int)Core.Save.Mode].X;
		double num2 = position.Y - Core.Graph.GraphConfig.RaisePoint[(int)Core.Save.Mode].Y;
		if (Math.Abs(num) < 1.0)
		{
			num = 0.0;
		}
		if (Math.Abs(num2) < 1.0)
		{
			num2 = 0.0;
		}
		Core.Controller.MoveWindows(num, num2);
		if (Math.Abs(num) + Math.Abs(num2) > 20.0 && rasetype >= 1)
		{
			rasetype = 0;
		}
	}

	private void MainGrid_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
	{
		ToolBar toolBar = ToolBar;
		if (toolBar != null && toolBar.Visibility == Visibility.Visible)
		{
			ToolBar.CloseTimer.Enabled = false;
			ToolBar.Visibility = Visibility.Collapsed;
		}
		else
		{
			ToolBar?.Show();
		}
	}

	public void Dispose()
	{
		disposed = true;
		EventTimer.Dispose();
		MoveTimer.Dispose();
		SmartMoveTimer.Dispose();
		labeldisplaytimer.Dispose();
		MsgBar?.Dispose();
		ToolBar?.Dispose();
		Dispatcher.Invoke(() =>
		{
			Decorator[] array = new Decorator[2] { PetGrid, PetGrid2 };
			foreach (Decorator decorator in array)
			{
				(decorator.Tag as IGraph)?.Stop(StopEndAction: true);
				if (decorator.Child is Image image)
				{
					image.Source = null;
					image.Tag = null;
				}
				else if (decorator.Child is FoodAnimation.FoodAnimatGrid foodAnimatGrid)
				{
					(foodAnimatGrid.Front.Tag as IGraph)?.Stop(StopEndAction: true);
					(foodAnimatGrid.Back.Tag as IGraph)?.Stop(StopEndAction: true);
					Image front = foodAnimatGrid.Front;
					Image back = foodAnimatGrid.Back;
					ImageSource imageSource = (foodAnimatGrid.Food.Source = null);
					ImageSource source = (back.Source = imageSource);
					front.Source = source;
					Image front2 = foodAnimatGrid.Front;
					object tag = (foodAnimatGrid.Back.Tag = null);
					front2.Tag = tag;
				}
				decorator.Tag = null;
				decorator.Child = null;
			}
		});
	}

	/// <summary>
	/// 清理所有状态
	/// </summary>
	public void CleanState()
	{
		MoveTimer.Enabled = false;
		MainGrid.MouseMove -= MainGrid_MouseWave;
		MainGrid.MouseMove -= MainGrid_MouseMove;
		MainGrid.MouseMove += MainGrid_MouseWave;
	}

	private void MainGrid_MouseWave(object sender, MouseEventArgs e)
	{
		if (e.LeftButton == MouseButtonState.Pressed)
		{
			return;
		}
		isPress = false;
		if (rasetype >= 0 || State != WorkingState.Nomal)
		{
			return;
		}
		if ((DateTime.Now - wavespan).TotalSeconds > 2.0)
		{
			wavetimes = 0;
			switchcount = 0;
			waveleft = null;
			wavetop = null;
		}
		wavespan = DateTime.Now;
		bool flag = false;
		Point position = e.GetPosition(MainGrid);
		if (position.Y < 200.0)
		{
			if (wavetop == false)
			{
				if (switchcount++ > 150)
				{
					wavespan = DateTime.MinValue;
				}
				return;
			}
			wavetop = true;
		}
		else
		{
			if (wavetop == true)
			{
				if (switchcount++ > 150)
				{
					wavespan = DateTime.MinValue;
				}
				return;
			}
			wavetop = false;
		}
		if (position.X < 200.0 && waveleft != true)
		{
			waveleft = true;
			flag = true;
		}
		if (position.X > 300.0 && waveleft != false)
		{
			flag = true;
			waveleft = false;
		}
		if (!flag || wavetimes++ <= 4)
		{
			return;
		}
		if (wavetop == true)
		{
			if (wavetimes >= 10 || IsIdel || DisplayType.Type == GraphInfo.GraphType.Touch_Head)
			{
				DisplayTouchHead();
			}
			LastInteractionTime = DateTime.Now;
		}
		else
		{
			if (wavetimes >= 10 || IsIdel || DisplayType.Type == GraphInfo.GraphType.Touch_Body)
			{
				DisplayTouchBody();
			}
			LastInteractionTime = DateTime.Now;
		}
	}

	private void MainGrid_MouseEnter(object sender, MouseEventArgs e)
	{
		string name;
		if (DisplayType.Type == GraphInfo.GraphType.SideHide_Left_Main && (name = Core.Graph.FindName(GraphInfo.GraphType.SideHide_Left_Rise)) != null)
		{
			Display(name, GraphInfo.AnimatType.A_Start, DisplayBLoopingForce);
		}
		else if (DisplayType.Type == GraphInfo.GraphType.SideHide_Right_Main && (name = Core.Graph.FindName(GraphInfo.GraphType.SideHide_Right_Rise)) != null)
		{
			Display(name, GraphInfo.AnimatType.A_Start, DisplayBLoopingForce);
		}
	}

	private void MainGrid_MouseLeave(object sender, MouseEventArgs e)
	{
		if (DisplayType.Type == GraphInfo.GraphType.SideHide_Left_Rise)
		{
			Display(GraphInfo.GraphType.SideHide_Left_Rise, GraphInfo.AnimatType.C_End, () =>
			{
				Display(GraphInfo.GraphType.SideHide_Left_Main, GraphInfo.AnimatType.B_Loop, DisplayBLoopingForce);
			});
		}
		else if (DisplayType.Type == GraphInfo.GraphType.SideHide_Right_Rise)
		{
			Display(GraphInfo.GraphType.SideHide_Right_Rise, GraphInfo.AnimatType.C_End, () =>
			{
				Display(GraphInfo.GraphType.SideHide_Right_Main, GraphInfo.AnimatType.B_Loop, DisplayBLoopingForce);
			});
		}
	}

	/// <summary>
	/// 以标准形式显示当前默认状态
	/// </summary>
	public void DisplayToNomal()
	{
		switch (State)
		{
		default:
			DisplayNomal();
			break;
		case WorkingState.Sleep:
			DisplaySleep(force: true);
			break;
		case WorkingState.Work:
			NowWork?.Display(this);
			break;
		case WorkingState.Travel:
			if (DisplayTravel != null)
			{
				DisplayTravel();
			}
			else
			{
				DisplayNomal();
			}
			break;
		}
	}

	/// <summary>
	/// 显示默认动画
	/// </summary>
	public void DisplayDefault()
	{
		CountNomal++;
		Display(GraphInfo.GraphType.Default, GraphInfo.AnimatType.Single, DisplayToNomal);
	}

	/// <summary>
	/// 显示结束动画
	/// </summary>
	/// <param name="EndAction">结束后接下来,不结束不运行</param>
	/// <returns>是否成功结束</returns>
	public bool DisplayStop(Action EndAction)
	{
		IGraph graph = Core.Graph.FindGraph(DisplayType.Name, GraphInfo.AnimatType.C_End, Core.Save.Mode);
		if (graph != null)
		{
			if (State == WorkingState.Sleep)
			{
				State = WorkingState.Nomal;
			}
			Display(graph, EndAction);
			return true;
		}
		return false;
	}

	/// <summary>
	/// 显示结束动画 无论是否结束,都强制结束
	/// </summary>
	/// <param name="EndAction">结束后接下来,不结束也运行</param>
	public void DisplayStopForce(Action EndAction)
	{
		if (!DisplayStop(EndAction))
		{
			EndAction?.Invoke();
		}
	}

	/// <summary>
	/// 尝试触发移动
	/// </summary>
	/// <returns></returns>
	public bool DisplayToMove()
	{
		List<GraphHelper.Move> list = Core.Graph.GraphConfig.Moves.ToList();
		int index = Function.Rnd.Next(list.Count);
		while (list.Count != 0)
		{
			GraphHelper.Move move = list[index];
			if (move.Triggered(this))
			{
				move.Display(this);
				return true;
			}
			list.RemoveAt(index);
			index = Function.Rnd.Next(list.Count);
		}
		return false;
	}

	/// <summary>
	/// 显示摸头情况
	/// </summary>
	public void DisplayToTouchHead()
	{
		CountNomal = 0;
		if (Core.Controller.EnableFunction && Core.Save.Strength >= 10.0 && Core.Save.Feeling < Core.Save.FeelingMax)
		{
			Core.Save.StrengthChange(-2.0);
			Core.Save.FeelingChange(1.0);
			Core.Save.Mode = Core.Save.CalMode();
			LabelDisplayShowChangeNumber("体力-{0:f0} 心情+{1:f0}".Translate(), 2.0, 1.0);
		}
		if (DisplayType.Type == GraphInfo.GraphType.Touch_Head)
		{
			if (DisplayType.Animat == GraphInfo.AnimatType.A_Start)
			{
				return;
			}
			if (DisplayType.Animat == GraphInfo.AnimatType.B_Loop)
			{
				if (Dispatcher.Invoke(() => PetGrid.Tag) is IGraph graph && graph.GraphInfo.Type == GraphInfo.GraphType.Touch_Head && graph.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph.SetContinue();
					return;
				}
				if (Dispatcher.Invoke(() => PetGrid2.Tag) is IGraph graph2 && graph2.GraphInfo.Type == GraphInfo.GraphType.Touch_Head && graph2.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph2.SetContinue();
					return;
				}
			}
		}
		Event_TouchHead?.Invoke();
		Display(GraphInfo.GraphType.Touch_Head, GraphInfo.AnimatType.A_Start, (string graphname) =>
		{
			Display(graphname, GraphInfo.AnimatType.B_Loop, (string graphname2) =>
			{
				DisplayCEndtoNomal(graphname2);
			});
		});
	}

	/// <summary>
	/// 显示摸身体情况
	/// </summary>
	public void DisplayToTouchBody()
	{
		CountNomal = 0;
		if (Core.Controller.EnableFunction && Core.Save.Strength >= 10.0 && Core.Save.Feeling < Core.Save.FeelingMax)
		{
			Core.Save.StrengthChange(-2.0);
			Core.Save.FeelingChange(1.0);
			Core.Save.Mode = Core.Save.CalMode();
			LabelDisplayShowChangeNumber("体力-{0:f0} 心情+{1:f0}".Translate(), 2.0, 1.0);
		}
		if (DisplayType.Type == GraphInfo.GraphType.Touch_Body)
		{
			if (DisplayType.Animat == GraphInfo.AnimatType.A_Start)
			{
				return;
			}
			if (DisplayType.Animat == GraphInfo.AnimatType.B_Loop)
			{
				if (Dispatcher.Invoke(() => PetGrid.Tag) is IGraph graph && graph.GraphInfo.Type == GraphInfo.GraphType.Touch_Body && graph.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph.SetContinue();
					return;
				}
				if (Dispatcher.Invoke(() => PetGrid2.Tag) is IGraph graph2 && graph2.GraphInfo.Type == GraphInfo.GraphType.Touch_Body && graph2.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph2.SetContinue();
					return;
				}
			}
		}
		Event_TouchBody?.Invoke();
		Display(GraphInfo.GraphType.Touch_Body, GraphInfo.AnimatType.A_Start, (string graphname) =>
		{
			Display(graphname, GraphInfo.AnimatType.B_Loop, (string graphname2) =>
			{
				DisplayCEndtoNomal(graphname2);
			});
		});
	}

	/// <summary>
	/// 显示待机(模式1)情况
	/// </summary>
	public void DisplayToIdel_StateONE()
	{
		looptimes = 0;
		CountNomal = 0;
		string name = Core.Graph.FindName(GraphInfo.GraphType.StateONE);
		if (name == null)
		{
			DisplayIdel();
			return;
		}
		List<IGraph> list = Core.Graph.FindGraphs(name, GraphInfo.AnimatType.A_Start, Core.Save.Mode)?.FindAll((IGraph x) => x.GraphInfo.Type == GraphInfo.GraphType.StateONE);
		if (list != null && list.Count > 0)
		{
			Display(list[Function.Rnd.Next(list.Count)], () =>
			{
				DisplayIdel_StateONEing(name);
			});
		}
		else
		{
			DisplayIdel();
		}
	}

	/// <summary>
	/// 显示待机(模式1)情况
	/// </summary>
	private void DisplayIdel_StateONEing(string graphname)
	{
		if (Function.Rnd.Next(++looptimes) > Core.Graph.GraphConfig.GetDuration(graphname))
		{
			if (Function.Rnd.Next(2 + CountNomal) == 0)
			{
				DisplayIdel_StateTWO(graphname);
			}
			else
			{
				Display(graphname, GraphInfo.AnimatType.C_End, GraphInfo.GraphType.StateONE, DisplayNomal);
			}
		}
		else
		{
			Display(graphname, GraphInfo.AnimatType.B_Loop, GraphInfo.GraphType.StateONE, DisplayIdel_StateONEing);
		}
	}

	/// <summary>
	/// 显示待机(模式2)情况
	/// </summary>
	public void DisplayIdel_StateTWO(string graphname)
	{
		looptimes = 0;
		CountNomal++;
		Display(graphname, GraphInfo.AnimatType.A_Start, GraphInfo.GraphType.StateTWO, DisplayIdel_StateTWOing);
	}

	/// <summary>
	/// 显示待机(模式2)情况
	/// </summary>
	private void DisplayIdel_StateTWOing(string graphname)
	{
		if (Function.Rnd.Next(++looptimes) > Core.Graph.GraphConfig.GetDuration(graphname))
		{
			looptimes = 0;
			Display(graphname, GraphInfo.AnimatType.C_End, GraphInfo.GraphType.StateTWO, DisplayIdel_StateONEing);
		}
		else
		{
			Display(graphname, GraphInfo.AnimatType.B_Loop, GraphInfo.GraphType.StateTWO, DisplayIdel_StateTWOing);
		}
	}

	/// <summary>
	/// 显示待机情况 (只有符合条件的才会显示)
	/// </summary>
	public bool DisplayToIdel()
	{
		if (Core.Graph.GraphsName.TryGetValue(GraphInfo.GraphType.Idel, out HashSet<string> value))
		{
			List<string> list = value.ToList();
			int index = Function.Rnd.Next(list.Count);
			while (list.Count != 0)
			{
				string idelname = list[index];
				List<IGraph> list2 = Core.Graph.FindGraphs(idelname, GraphInfo.AnimatType.A_Start, Core.Save.Mode);
				if (list2 != null && list2.Count != 0)
				{
					looptimes = 0;
					CountNomal = 0;
					Display(list2[Function.Rnd.Next(list2.Count)], () =>
					{
						DisplayBLoopingToNomal(idelname, Core.Graph.GraphConfig.GetDuration(idelname));
					});
					return true;
				}
				list2 = Core.Graph.FindGraphs(idelname, GraphInfo.AnimatType.Single, Core.Save.Mode);
				if (list2 != null && list2.Count != 0)
				{
					looptimes = 0;
					CountNomal = 0;
					Display(list2[Function.Rnd.Next(list2.Count)], DisplayToNomal);
					return true;
				}
				list.RemoveAt(index);
				index = Function.Rnd.Next(list.Count);
			}
			return false;
		}
		return false;
	}

	/// <summary>
	/// 显示B循环+C循环+ToNomal
	/// </summary>
	public Action<string?> DisplayBLoopingToNomal(int looplength)
	{
		return (string? gn) =>
		{
			DisplayBLoopingToNomal(gn, looplength);
		};
	}

	/// <summary>
	/// 显示B循环+C循环+ToNomal
	/// </summary>
	public void DisplayBLoopingToNomal(string? graphname, int loopLength)
	{
		if (Function.Rnd.Next(++looptimes) > loopLength)
		{
			DisplayCEndtoNomal(graphname);
		}
		else
		{
			Display(graphname, GraphInfo.AnimatType.B_Loop, DisplayBLoopingToNomal(loopLength));
		}
	}

	/// <summary>
	/// 显示睡觉情况
	/// </summary>
	public void DisplaySleep(bool force = false)
	{
		looptimes = 0;
		CountNomal = 0;
		if (force)
		{
			State = WorkingState.Sleep;
			Display(GraphInfo.GraphType.Sleep, GraphInfo.AnimatType.A_Start, DisplayBLoopingForce);
		}
		else
		{
			Display(GraphInfo.GraphType.Sleep, GraphInfo.AnimatType.A_Start, (string x) =>
			{
				DisplayBLoopingToNomal(x, Core.Graph.GraphConfig.GetDuration(x));
			});
		}
	}

	/// <summary>
	/// 显示B循环 (强制)
	/// </summary>
	public void DisplayBLoopingForce(string graphname)
	{
		Display(graphname, GraphInfo.AnimatType.B_Loop, DisplayBLoopingForce);
	}

	/// <summary>
	/// 显示拖拽情况
	/// </summary>
	public void DisplayRaised()
	{
		MainGrid.MouseMove -= MainGrid_MouseWave;
		MainGrid.MouseMove -= MainGrid_MouseMove;
		MainGrid.MouseMove += MainGrid_MouseMove;
		Point point = Dispatcher.Invoke(() => Mouse.GetPosition(MainGrid));
		double num = point.X - Core.Graph.GraphConfig.RaisePoint[(int)Core.Save.Mode].X;
		double num2 = point.Y - Core.Graph.GraphConfig.RaisePoint[(int)Core.Save.Mode].Y;
		if (Math.Abs(num) < 1.0)
		{
			num = 0.0;
		}
		if (Math.Abs(num2) < 1.0)
		{
			num2 = 0.0;
		}
		Core.Controller.MoveWindows(num, num2);
		rasetype = 0;
		DisplayRaising();
	}

	/// <summary>
	/// 显示拖拽中
	/// </summary>
	private void DisplayRaising(string? name = null)
	{
		switch (rasetype)
		{
		case -1:
			rasetype = int.MinValue;
			Core.Controller.RePositionActive = !Core.Controller.CheckPosition();
			if (!MoveSideHideCheck())
			{
				if (string.IsNullOrEmpty(name))
				{
					Display(GraphInfo.GraphType.Raised_Static, GraphInfo.AnimatType.C_End, DisplayToNomal);
				}
				else
				{
					Display(name, GraphInfo.AnimatType.C_End, GraphInfo.GraphType.Raised_Static, DisplayToNomal);
				}
			}
			break;
		case 0:
		case 1:
		case 2:
			rasetype++;
			if (string.IsNullOrEmpty(name))
			{
				Display(GraphInfo.GraphType.Raised_Dynamic, GraphInfo.AnimatType.Single, DisplayRaising);
			}
			else
			{
				Display(name, GraphInfo.AnimatType.Single, GraphInfo.GraphType.Raised_Dynamic, DisplayRaising);
			}
			break;
		case 3:
			rasetype++;
			if (string.IsNullOrEmpty(name))
			{
				Display(name, GraphInfo.AnimatType.A_Start, DisplayRaising);
			}
			else
			{
				Display(name, GraphInfo.AnimatType.A_Start, GraphInfo.GraphType.Raised_Static, DisplayRaising);
			}
			break;
		default:
			rasetype = 4;
			if (string.IsNullOrEmpty(name))
			{
				Display(name, GraphInfo.AnimatType.B_Loop, DisplayRaising);
			}
			else
			{
				Display(name, GraphInfo.AnimatType.B_Loop, GraphInfo.GraphType.Raised_Static, DisplayRaising);
			}
			break;
		case int.MinValue:
			break;
		}
	}

	/// <summary>
	/// 显示结束动画到正常动画 (DisplayToNomal)
	/// </summary>
	public void DisplayCEndtoNomal(string? graphname)
	{
		Display(graphname, GraphInfo.AnimatType.C_End, DisplayToNomal);
	}

	/// <summary>
	/// 显示动画 (自动查找和匹配)
	/// </summary>
	/// <param name="Type">动画类型</param>
	/// <param name="EndAction">动画结束后操作(附带名字)</param>
	/// <param name="animat">动画的动作 Start Loop End</param>
	public void Display(GraphInfo.GraphType Type, GraphInfo.AnimatType animat, Action<string>? EndAction = null)
	{
		string text = Core.Graph.FindName(Type);
		if (text != null)
		{
			Display(text, animat, EndAction);
		}
		else
		{
			EndAction?.Invoke("");
		}
	}

	/// <summary>
	/// 显示动画 根据名字播放
	/// </summary>
	/// <param name="name">动画名称</param>
	/// <param name="EndAction">动画结束后操作(附带名字)</param>
	/// <param name="animat">动画的动作 Start Loop End</param>
	public void Display(string? name, GraphInfo.AnimatType animat, Action<string>? EndAction)
	{
		Display(Core.Graph.FindGraph(name, animat, Core.Save.Mode), () =>
		{
			EndAction?.Invoke(name ?? "");
		});
	}

	/// <summary>
	/// 显示动画 根据名字和类型查找运行,若无则查找类型
	/// </summary>
	/// <param name="Type">动画类型</param>
	/// <param name="name">动画名称</param>
	/// <param name="EndAction">动画结束后操作(附带名字)</param>
	/// <param name="animat">动画的动作 Start Loop End</param>
	public void Display(string name, GraphInfo.AnimatType animat, GraphInfo.GraphType Type, Action<string>? EndAction = null)
	{
		List<IGraph> list = Core.Graph.FindGraphs(name, animat, Core.Save.Mode)?.FindAll((IGraph x) => x.GraphInfo.Type == Type);
		if ((list?.Count ?? (-1)) > 0)
		{
			Display(list[Function.Rnd.Next(list.Count)], () =>
			{
				EndAction?.Invoke(name);
			});
		}
		else
		{
			Display(Type, animat, EndAction);
		}
	}

	/// <summary>
	/// 显示动画 根据名字和类型查找运行,若无则查找类型
	/// </summary>
	/// <param name="Type">动画类型</param>
	/// <param name="name">动画名称</param>
	/// <param name="EndAction">动画结束后操作</param>
	/// <param name="animat">动画的动作 Start Loop End</param>
	public void Display(string name, GraphInfo.AnimatType animat, GraphInfo.GraphType Type, Action? EndAction = null)
	{
		List<IGraph> list = Core.Graph.FindGraphs(name, animat, Core.Save.Mode)?.FindAll((IGraph x) => x.GraphInfo.Type == Type);
		if ((list?.Count ?? (-1)) > 0)
		{
			Display(list[Function.Rnd.Next(list.Count)], EndAction);
		}
		else
		{
			Display(Type, animat, EndAction);
		}
	}

	/// <summary>
	/// 显示动画 (自动查找和匹配)
	/// </summary>
	/// <param name="Type">动画类型</param>
	/// <param name="EndAction">动画结束后操作</param>
	/// <param name="animat">动画的动作 Start Loop End</param>
	public void Display(GraphInfo.GraphType Type, GraphInfo.AnimatType animat, Action? EndAction = null)
	{
		string name = Core.Graph.FindName(Type);
		Display(name, animat, EndAction);
	}

	/// <summary>
	/// 显示动画 根据名字播放
	/// </summary>
	/// <param name="name">动画名称</param>
	/// <param name="EndAction">动画结束后操作</param>
	/// <param name="animat">动画的动作 Start Loop End</param>
	public void Display(string? name, GraphInfo.AnimatType animat, Action? EndAction = null)
	{
		Display(Core.Graph.FindGraph(name, animat, Core.Save.Mode), EndAction);
	}

	/// <summary>
	/// 显示动画 (自动多层切换)
	/// </summary>
	/// <param name="graph">动画</param>
	/// <param name="EndAction">结束操作</param>
	public void Display(IGraph? graph, Action? EndAction = null)
	{
		if (disposed)
		{
			return;
		}
		if (graph == null)
		{
			if (nodisplayLoop++ > 20)
			{
				if (nodisplayLoop < 100)
				{
					Display(GraphInfo.GraphType.Default, GraphInfo.AnimatType.Single, EndAction);
					return;
				}
				Dispatcher.Invoke(() =>
				{
					LabelDisplayText.Text = "未找到可播放动画, 已停止运行桌宠模块".Translate();
					LabelDisplay.Visibility = Visibility.Visible;
					IsEnabled = false;
				});
			}
			else
			{
				EndAction?.Invoke();
			}
			return;
		}
		nodisplayLoop = 0;
		DisplayType = graph.GraphInfo;
		GraphDisplayHandler?.Invoke(graph.GraphInfo);
		(object? obj, object? obj2) tags = (Dispatcher.CheckAccess() ? (PetGrid.Tag, PetGrid2.Tag) : Dispatcher.Invoke(() => (PetGrid.Tag, PetGrid2.Tag)));
		object? obj = tags.obj;
		object? obj2 = tags.obj2;
		if (graph.Equals(obj))
		{
			petgridcrlf = true;
			if (obj2 is IGraph graph2)
			{
				graph2.Stop(StopEndAction: true);
			}
			Dispatcher.Invoke(() =>
			{
				PetGrid.Visibility = Visibility.Visible;
				PetGrid2.Visibility = Visibility.Hidden;
			});
			graph.Run(PetGrid, EndAction);
			return;
		}
		if (graph.Equals(obj2))
		{
			petgridcrlf = false;
			if (obj is IGraph graph3)
			{
				graph3.Stop(StopEndAction: true);
			}
			Dispatcher.Invoke(() =>
			{
				PetGrid2.Visibility = Visibility.Visible;
				PetGrid.Visibility = Visibility.Hidden;
			});
			graph.Run(PetGrid2, EndAction);
			return;
		}
		if (petgridcrlf)
		{
			graph.Run(PetGrid2, EndAction);
			(obj as IGraph)?.Stop(StopEndAction: true);
			Dispatcher.Invoke(() =>
			{
				PetGrid.Visibility = Visibility.Hidden;
				PetGrid2.Visibility = Visibility.Visible;
			});
		}
		else
		{
			graph.Run(PetGrid, EndAction);
			(obj2 as IGraph)?.Stop(StopEndAction: true);
			Dispatcher.Invoke(() =>
			{
				PetGrid2.Visibility = Visibility.Hidden;
				PetGrid.Visibility = Visibility.Visible;
			});
		}
		petgridcrlf = !petgridcrlf;
	}

	/// <summary>
	/// 查找可用与显示的Border (自动多层切换)
	/// </summary>
	/// <param name="graph">动画</param>
	public Decorator FindDisplayBorder(IGraph graph)
	{
		DisplayType = graph.GraphInfo;
		GraphDisplayHandler?.Invoke(graph.GraphInfo);
		(object? obj, object? obj2) tags = (Dispatcher.CheckAccess() ? (PetGrid.Tag, PetGrid2.Tag) : Dispatcher.Invoke(() => (PetGrid.Tag, PetGrid2.Tag)));
		object? obj = tags.obj;
		object? obj2 = tags.obj2;
		if (obj == graph)
		{
			petgridcrlf = true;
			(obj2 as IGraph)?.Stop(StopEndAction: true);
			Dispatcher.Invoke(() =>
			{
				PetGrid.Visibility = Visibility.Visible;
				PetGrid2.Visibility = Visibility.Hidden;
			});
			return PetGrid;
		}
		if (obj2 == graph)
		{
			petgridcrlf = false;
			(obj as IGraph)?.Stop(StopEndAction: true);
			Dispatcher.Invoke(() =>
			{
				PetGrid2.Visibility = Visibility.Visible;
				PetGrid.Visibility = Visibility.Hidden;
			});
			return PetGrid2;
		}
		if (petgridcrlf)
		{
			(obj as IGraph)?.Stop(StopEndAction: true);
			Dispatcher.Invoke(() =>
			{
				PetGrid.Visibility = Visibility.Hidden;
				PetGrid2.Visibility = Visibility.Visible;
			});
			petgridcrlf = !petgridcrlf;
			return PetGrid2;
		}
		(obj2 as IGraph)?.Stop(StopEndAction: true);
		Dispatcher.Invoke(() =>
		{
			PetGrid2.Visibility = Visibility.Hidden;
			PetGrid.Visibility = Visibility.Visible;
		});
		petgridcrlf = !petgridcrlf;
		return PetGrid;
	}

	/// <summary>
	/// 显示夹层动画
	/// </summary>
	/// <param name="Type">动画类型</param>
	/// <param name="img">夹层内容</param>
	/// <param name="EndAction">动画结束后操作</param>
	public void Display(GraphInfo.GraphType Type, ImageSource img, Action EndAction)
	{
		string graphName = Core.Graph.FindName(Type);
		IGraph graph = Core.Graph.FindGraph(graphName, GraphInfo.AnimatType.Single, Core.Save.Mode);
		if (graph != null)
		{
			Decorator parant = FindDisplayBorder(graph);
			graph.Run(parant, img, EndAction);
		}
	}

	/// <summary>
	/// 显示夹层动画
	/// </summary>
	/// <param name="name">动画名称</param>
	/// <param name="img">夹层内容</param>
	/// <param name="EndAction">动画结束后操作</param>
	public void Display(string name, ImageSource img, Action EndAction)
	{
		IGraph graph = Core.Graph.FindGraph(name, GraphInfo.AnimatType.Single, Core.Save.Mode);
		if (graph != null)
		{
			Decorator parant = FindDisplayBorder(graph);
			graph.Run(parant, img, EndAction);
		}
	}

	/// <summary>
	/// 说话,使用随机表情
	/// </summary>
	public void SayRnd(string text, bool force = false, string? desc = null)
	{
		Say(text, SayRndFunction(text), force, desc);
	}

	/// <summary>
	/// 处理sayInfo,使用随机表情
	/// </summary>
	/// <param name="sayInfo">SayInfoWithStream Class 用于提供stream基本信息 以及基本方法</param>
	public void SayRnd(SayInfoWithStream sayInfo)
	{
		Task.Run(() =>
		{
			while (!sayInfo.IsFinishGen && Function.ComCheck(sayInfo.CurrentText.ToString()) < 4 && sayInfo.CurrentText.Length < 80)
			{
				Thread.Sleep(100);
			}
			sayInfo.GraphName = SayRndFunction(sayInfo.CurrentText.ToString());
			if (sayInfo.IsFinishGen)
			{
				Say(sayInfo.ToNoneStream().Result);
			}
			else
			{
				Say(sayInfo);
			}
		});
	}

	/// <summary>
	/// 流式传输的说话
	/// </summary>
	/// <param name="sayInfoWithStream">说话信息</param>
	public void Say(SayInfoWithStream sayInfoWithStream)
	{
		Task.Run(() =>
		{
			sayInfoWithStream.Event_Finish += (string text) =>
			{
				OnSay?.Invoke(text);
			};
			if (sayInfoWithStream.IsFinishGen)
			{
				OnSay?.Invoke(sayInfoWithStream.CurrentText.ToString());
			}
			SayProcess.ForEach((Action<SayInfo> a) =>
			{
				a(sayInfoWithStream);
			});
			Dispatcher.Invoke(() =>
			{
				MsgBar?.Show(Core.Save.Name, sayInfoWithStream);
			});
			if (sayInfoWithStream.Force || (!string.IsNullOrWhiteSpace(sayInfoWithStream.GraphName) && DisplayType.Type == GraphInfo.GraphType.Default))
			{
				Display(sayInfoWithStream.GraphName, GraphInfo.AnimatType.A_Start, () =>
				{
					if (!sayInfoWithStream.IsFinishGen)
					{
						DisplayBLoopingForce(sayInfoWithStream.GraphName);
					}
					else if ((DisplayType.Name == sayInfoWithStream.GraphName || DisplayType.Type == GraphInfo.GraphType.Say) && DisplayType.Animat != GraphInfo.AnimatType.C_End)
					{
						DisplayCEndtoNomal(sayInfoWithStream.GraphName);
					}
				});
			}
		});
	}

	/// <summary>
	/// 普通说话
	/// </summary>
	/// <param name="sayinfo">说话信息</param>
	public void Say(SayInfoWithOutStream sayinfo)
	{
		Task.Run(() =>
		{
			OnSay?.Invoke(sayinfo.Text);
			SayProcess.ForEach((Action<SayInfo> a) =>
			{
				a(sayinfo);
			});
			Dispatcher.Invoke(() =>
			{
				MsgBar?.Show(Core.Save.Name, sayinfo.Text, sayinfo.GraphName, sayinfo.MsgContent ?? (string.IsNullOrWhiteSpace(sayinfo.Desc) ? null : new TextBlock
				{
					Text = sayinfo.Desc,
					FontSize = 20.0,
					ToolTip = sayinfo.Desc,
					HorizontalAlignment = HorizontalAlignment.Right
				}));
			});
			if (sayinfo.Force || (!string.IsNullOrWhiteSpace(sayinfo.GraphName) && DisplayType.Type == GraphInfo.GraphType.Default))
			{
				Display(sayinfo.GraphName, GraphInfo.AnimatType.A_Start, () =>
				{
					if ((MsgBar as MessageBar)?.ShowTimer.Enabled == true)
					{
						DisplayBLoopingForce(sayinfo.GraphName);
					}
					else if ((DisplayType.Name == sayinfo.GraphName || DisplayType.Type == GraphInfo.GraphType.Say) && DisplayType.Animat != GraphInfo.AnimatType.C_End)
					{
						DisplayCEndtoNomal(sayinfo.GraphName);
					}
				});
			}
		});
	}

	/// <summary>
	/// 说话
	/// </summary>
	/// <param name="text">说话内容</param>
	/// <param name="graphname">图像名</param>
	/// <param name="desc">描述</param>
	/// <param name="force">强制显示图像</param>
	public void Say(string text, string? graphname = null, bool force = false, string? desc = null)
	{
		Say(new SayInfoWithOutStream
		{
			Text = text,
			GraphName = graphname,
			Desc = desc,
			Force = force,
			MsgContent = null
		});
	}

	/// <summary>
	/// 说话
	/// </summary>
	/// <param name="text">说话内容</param>
	/// <param name="graphname">图像名</param>
	/// <param name="msgcontent">消息内容</param>
	/// <param name="force">强制显示图像</param>
	public void Say(string text, UIElement msgcontent, string? graphname = null, bool force = false)
	{
		Say(new SayInfoWithOutStream
		{
			Text = text,
			GraphName = graphname,
			Desc = null,
			Force = force,
			MsgContent = msgcontent
		});
	}

	/// <summary>
	/// 显示消息弹窗Label
	/// </summary>
	/// <param name="text">文本</param>
	/// <param name="time">持续时间</param>
	public void LabelDisplayShow(string text, int time = 2000)
	{
		labeldisplayhash = text.GetHashCode();
		Dispatcher.Invoke(() =>
		{
			LabelDisplayText.Text = text;
			LabelDisplay.Opacity = 1.0;
			LabelDisplay.Visibility = Visibility.Visible;
			labeldisplaycount = time / 10;
			labeldisplaytimer.Start();
		});
	}

	/// <summary>
	/// 显示消息弹窗Lable,自动统计数值变化
	/// </summary>
	/// <param name="text">文本, 使用{0:f2}</param>
	/// <param name="changenum1">变化值1</param>
	/// <param name="changenum2">变化值2</param>
	/// <param name="time">持续时间</param>
	public void LabelDisplayShowChangeNumber(string text, double changenum1, double changenum2 = 0.0, int time = 2000)
	{
		if (labeldisplayhash == text.GetHashCode())
		{
			labeldisplaychangenum1 += changenum1;
			labeldisplaychangenum2 += changenum2;
		}
		else
		{
			labeldisplaychangenum1 = changenum1;
			labeldisplaychangenum2 = changenum2;
			labeldisplayhash = text.GetHashCode();
		}
		Dispatcher.Invoke(() =>
		{
			LabelDisplayText.Text = string.Format(text, labeldisplaychangenum1, labeldisplaychangenum2);
			LabelDisplay.Opacity = 1.0;
			LabelDisplay.Visibility = Visibility.Visible;
			labeldisplaycount = time / 10;
			labeldisplaytimer.Start();
		});
	}

	/// <summary>
	/// 根据消耗计算相关数据
	/// </summary>
	/// <param name="TimePass">过去时间倍率</param>
	public void FunctionSpend(double TimePass)
	{
		AttributeModifiers attributeModifiers = AttributeModifier ?? new AttributeModifiers();
		Core.Save.CleanChange();
		Core.Save.StoreTake();
		double totalMinutes = (DateTime.Now - LastInteractionTime).TotalMinutes;
		totalMinutes = ((!(totalMinutes < 1.0)) ? Math.Min(Math.Sqrt(totalMinutes) * TimePass / 4.0, Core.Save.FeelingMax / 800.0) : 0.0);
		double strengthMax = Core.Save.StrengthMax;
		double num = strengthMax * 0.25;
		double num2 = strengthMax * 0.5;
		double num3 = strengthMax * 0.6;
		double num4 = strengthMax * 0.75;
		switch (State)
		{
		case WorkingState.Sleep:
			Core.Save.StrengthChange(TimePass * 2.0 * attributeModifiers.Strength);
			Core.Save.StrengthChangeFood(TimePass * attributeModifiers.Food);
			if (Core.Save.StrengthFood <= num)
			{
				Core.Save.StrengthChangeFood(TimePass * attributeModifiers.Food);
			}
			else if (Core.Save.StrengthFood >= num4)
			{
				Core.Save.Health += TimePass * 2.0 * attributeModifiers.Health;
			}
			Core.Save.StrengthChangeDrink(TimePass * attributeModifiers.Drink);
			if (Core.Save.StrengthDrink >= num)
			{
				Core.Save.StrengthChangeDrink(TimePass * attributeModifiers.Drink);
			}
			else if (Core.Save.StrengthDrink >= num4)
			{
				Core.Save.Health += TimePass * 2.0 * attributeModifiers.Health;
			}
			LastInteractionTime = DateTime.Now;
			break;
		case WorkingState.Work:
		{
			if (NowWork == null)
			{
				break;
			}
			double num6 = TimePass * NowWork.StrengthFood;
			double num7 = TimePass * NowWork.StrengthDrink;
			double num8 = 0.0;
			int num5 = -2;
			double num9 = num6 * 0.3;
			double num10 = num7 * 0.3;
			if (Core.Save.Strength > num + num9 + num10)
			{
				Core.Save.StrengthChange((0.0 - num9 - num10) * attributeModifiers.StrengthCost);
				num8 += 0.1;
				num6 -= num9;
				num7 -= num10;
			}
			if (Core.Save.StrengthFood <= num)
			{
				Core.Save.StrengthChangeFood((0.0 - num6) / 2.0 * attributeModifiers.FoodCost);
				num8 += 0.2;
				if (Core.Save.Strength >= num6)
				{
					Core.Save.StrengthChange((0.0 - num6) * attributeModifiers.StrengthCost);
					num8 += 0.1;
				}
				num5 -= 2;
			}
			else
			{
				Core.Save.StrengthChangeFood((0.0 - num6) * attributeModifiers.FoodCost);
				num8 += 0.4;
				if (Core.Save.StrengthFood >= num3)
				{
					num5 += Function.Rnd.Next(1, 3);
					num8 += 0.1;
				}
			}
			if (Core.Save.StrengthDrink <= num)
			{
				Core.Save.StrengthChangeDrink((0.0 - num7) / 2.0 * attributeModifiers.DrinkCost);
				num8 += 0.2;
				if (Core.Save.Strength >= num7)
				{
					Core.Save.StrengthChange((0.0 - num7) * attributeModifiers.StrengthCost);
					num8 += 0.1;
				}
				num5 -= 2;
			}
			else
			{
				Core.Save.StrengthChangeDrink((0.0 - num7) * attributeModifiers.DrinkCost);
				num8 += 0.4;
				if (Core.Save.StrengthDrink >= num3)
				{
					num5 += Function.Rnd.Next(1, 3);
					num8 += 0.1;
				}
			}
			if (num5 > 0)
			{
				Core.Save.Health += (double)num5 * TimePass * attributeModifiers.Health;
			}
			WorkEfficiency = 2.0 * num8 - 0.5;
			double num11 = Math.Max(0.0, TimePass * NowWork.MoneyBase * WorkEfficiency) * ((NowWork.Type == GraphHelper.Work.WorkType.Work) ? attributeModifiers.Money : attributeModifiers.Experience);
			if (NowWork.Type == GraphHelper.Work.WorkType.Work)
			{
				Core.Save.Money += num11;
			}
			else
			{
				Core.Save.Exp += num11;
			}
			if (WorkTimer != null)
			{
				WorkTimer.GetCount += num11;
			}
			if (NowWork.Type == GraphHelper.Work.WorkType.Play)
			{
				LastInteractionTime = DateTime.Now;
				Core.Save.FeelingChange((0.0 - NowWork.Feeling) * TimePass * ((NowWork.Feeling > 0.0) ? attributeModifiers.FeelingCost : attributeModifiers.Feeling));
			}
			else
			{
				Core.Save.FeelingChange((0.0 - totalMinutes) * (0.5 + NowWork.Feeling / 2.0) * attributeModifiers.FeelingCost);
			}
			break;
		}
		default:
		{
			int num5 = -2;
			if (Core.Save.StrengthFood >= num2)
			{
				Core.Save.StrengthChangeFood((0.0 - TimePass) * attributeModifiers.FoodCost);
				Core.Save.StrengthChange(TimePass * attributeModifiers.Strength);
				if (Core.Save.StrengthFood >= num4)
				{
					num5 += Function.Rnd.Next(1, 3);
				}
			}
			else if (Core.Save.StrengthFood <= num)
			{
				Core.Save.Health -= Function.Rnd.NextDouble() * TimePass * attributeModifiers.HealthCost;
				num5 -= 2;
			}
			if (Core.Save.StrengthDrink >= num2)
			{
				Core.Save.StrengthChangeDrink((0.0 - TimePass) * attributeModifiers.DrinkCost);
				Core.Save.StrengthChange(TimePass * attributeModifiers.Strength);
				if (Core.Save.StrengthDrink >= num4)
				{
					num5 += Function.Rnd.Next(1, 3);
				}
			}
			else if (Core.Save.StrengthDrink <= num)
			{
				Core.Save.Health -= Function.Rnd.NextDouble() * TimePass * attributeModifiers.HealthCost;
				num5 -= 2;
			}
			if (num5 > 0)
			{
				Core.Save.Health += (double)num5 * TimePass * attributeModifiers.Health;
			}
			Core.Save.StrengthChangeFood((0.0 - TimePass) * attributeModifiers.FoodCost);
			Core.Save.StrengthChangeDrink((0.0 - TimePass) * attributeModifiers.DrinkCost);
			Core.Save.FeelingChange((0.0 - totalMinutes) * attributeModifiers.FeelingCost);
			break;
		}
		case WorkingState.Empty:
			break;
		}
		Core.Save.Exp += TimePass * attributeModifiers.Experience;
		if (Core.Save.Feeling >= Core.Save.FeelingMax * 0.75)
		{
			if (Core.Save.Feeling >= Core.Save.FeelingMax * 0.9)
			{
				Core.Save.Likability += TimePass * attributeModifiers.Likability;
			}
			Core.Save.Exp += TimePass * 2.0 * attributeModifiers.Experience;
			Core.Save.Health += TimePass * attributeModifiers.Health;
		}
		else if (Core.Save.Feeling <= 25.0)
		{
			Core.Save.Likability -= TimePass;
			Core.Save.Exp -= TimePass;
		}
		if (Core.Save.StrengthDrink <= num)
		{
			Core.Save.Health -= (double)Function.Rnd.Next(0, 1) * TimePass * attributeModifiers.HealthCost;
			Core.Save.Exp -= TimePass;
		}
		else if (Core.Save.StrengthDrink >= num4)
		{
			Core.Save.Health += (double)Function.Rnd.Next(0, 1) * TimePass * attributeModifiers.Health;
		}
		FunctionSpendHandle?.Invoke();
		IGameSave.ModeType modeType = Core.Save.CalMode();
		if (Core.Save.Mode != modeType)
		{
			PlaySwitchAnimat(Core.Save.Mode, modeType);
			Core.Save.Mode = modeType;
		}
		if (Core.Save.Mode == IGameSave.ModeType.Ill && State == WorkingState.Work)
		{
			Dispatcher.Invoke(() =>
			{
				WorkTimer?.Stop(null, VPet_Simulator.Core.WorkTimer.FinishWorkInfo.StopReason.StateFail);
			});
		}
	}

	/// <summary>
	/// 播放切换动画
	/// </summary>
	/// <param name="before">切换前状态</param>
	/// <param name="after">切换后状态</param>
	public void PlaySwitchAnimat(IGameSave.ModeType before, IGameSave.ModeType after)
	{
		if (DisplayType.Type != GraphInfo.GraphType.Default && DisplayType.Type != GraphInfo.GraphType.Switch_Down && DisplayType.Type != GraphInfo.GraphType.Switch_Up)
		{
			return;
		}
		if (before == after)
		{
			DisplayToNomal();
		}
		else if (before < after)
		{
			Display(Core.Graph.FindGraph(Core.Graph.FindName(GraphInfo.GraphType.Switch_Down), GraphInfo.AnimatType.Single, before), () =>
			{
				PlaySwitchAnimat(before + 1, after);
			});
		}
		else
		{
			Display(Core.Graph.FindGraph(Core.Graph.FindName(GraphInfo.GraphType.Switch_Up), GraphInfo.AnimatType.Single, before), () =>
			{
				PlaySwitchAnimat(before - 1, after);
			});
		}
	}

	/// <summary>
	/// 每隔指定时间自动触发计算 可以关闭EventTimer后手动计算
	/// </summary>
	public void EventTimer_Elapsed()
	{
		if (disposed)
		{
			return;
		}
		TimeHandle?.Invoke(this);
		if (Core.Controller.EnableFunction)
		{
			FunctionSpend(0.05);
		}
		else
		{
			Core.Save.Mode = NoFunctionMOD;
		}
		Dispatcher.Invoke(() =>
		{
			TimeUIHandle?.Invoke(this);
		});
		if (!IsIdel)
		{
			return;
		}
		int num = Math.Max(20, Core.Controller.InteractionCycle - CountNomal);
		if (DisplayType.Type == GraphInfo.GraphType.Work)
		{
			num = 2 * num + 20;
		}
		switch (Function.Rnd.Next(num))
		{
		case 0:
		case 1:
		case 2:
			DisplayMove();
			break;
		case 3:
		case 4:
		case 5:
			DisplayIdel();
			break;
		case 6:
			DisplayIdel_StateONE();
			break;
		case 7:
			DisplaySleep();
			break;
		case 8:
		case 9:
		case 10:
		{
			List<Func<bool>> list = RandomInteractionAction.ToList();
			int index = Function.Rnd.Next(list.Count);
			while (list.Count != 0)
			{
				Func<bool> func = list[index];
				if (!func())
				{
					list.RemoveAt(index);
					index = Function.Rnd.Next(list.Count);
					continue;
				}
				break;
			}
			break;
		}
		}
	}

	/// <summary>
	/// 边缘检查和回正检测, 如果有靠边就进入侧边隐藏模式, 没有就回正
	/// </summary>
	/// <returns>是否成功进入侧边隐藏模式</returns>
	private bool MoveSideHideCheck()
	{
		if (!Core.Controller.IfInActivateScreen() && Core.Controller.AutoChangeWindow)
		{
			Core.Controller.SetNowScreenActivate();
		}
		if (Core.Controller.GetWindowsDistanceLeft() < -50.0 * Core.Controller.ZoomRatio)
		{
			if (Core.Graph.FindName(GraphInfo.GraphType.SideHide_Left_Main) != null)
			{
				Core.Controller.MoveWindows((0.0 - Core.Controller.GetWindowsDistanceLeft()) / Core.Controller.ZoomRatio - Core.Graph.GraphConfig.Data["side"][(gdbe)"left"], 0.0);
				if (Core.Controller.GetWindowsDistanceDown() < 0.0)
				{
					Core.Controller.MoveWindows(0.0, Core.Controller.GetWindowsDistanceDown() / Core.Controller.ZoomRatio - 100.0);
				}
				else if (Core.Controller.GetWindowsDistanceUp() < 0.0)
				{
					Core.Controller.MoveWindows(0.0, (0.0 - Core.Controller.GetWindowsDistanceUp()) / Core.Controller.ZoomRatio);
				}
				Display(GraphInfo.GraphType.SideHide_Left_Main, GraphInfo.AnimatType.A_Start, DisplayBLoopingForce);
				return true;
			}
			if (Core.Controller.RePositionActive)
			{
				Core.Controller.MoveWindows((0.0 - Core.Controller.GetWindowsDistanceLeft()) / Core.Controller.ZoomRatio, 0.0);
			}
		}
		else if (Core.Controller.GetWindowsDistanceRight() < -50.0 * Core.Controller.ZoomRatio)
		{
			if (Core.Graph.FindName(GraphInfo.GraphType.SideHide_Right_Main) != null)
			{
				Core.Controller.MoveWindows(Core.Controller.GetWindowsDistanceRight() / Core.Controller.ZoomRatio + 500.0 - Core.Graph.GraphConfig.Data["side"][(gdbe)"right"], 0.0);
				if (Core.Controller.GetWindowsDistanceDown() < 0.0)
				{
					Core.Controller.MoveWindows(0.0, Core.Controller.GetWindowsDistanceDown() / Core.Controller.ZoomRatio - 100.0);
				}
				else if (Core.Controller.GetWindowsDistanceUp() < 0.0)
				{
					Core.Controller.MoveWindows(0.0, (0.0 - Core.Controller.GetWindowsDistanceUp()) / Core.Controller.ZoomRatio);
				}
				Display(GraphInfo.GraphType.SideHide_Right_Main, GraphInfo.AnimatType.A_Start, DisplayBLoopingForce);
				return true;
			}
			if (Core.Controller.RePositionActive)
			{
				Core.Controller.MoveWindows(Core.Controller.GetWindowsDistanceRight() / Core.Controller.ZoomRatio, 0.0);
			}
		}
		return false;
	}

	/// <summary>
	/// 设置计算间隔
	/// </summary>
	/// <param name="Interval">计算间隔</param>
	public void SetLogicInterval(int Interval)
	{
		EventTimer.Interval = Interval;
	}

	/// <summary>
	/// 设置移动模式
	/// </summary>
	/// <param name="AllowMove">允许移动</param>
	/// <param name="smartMove">启用智能移动</param>
	/// <param name="SmartMoveInterval">智能移动周期</param>
	public void SetMoveMode(bool AllowMove, bool smartMove, int SmartMoveInterval)
	{
		MoveTimer.Enabled = false;
		if (AllowMove)
		{
			MoveTimerSmartMove = true;
			if (smartMove)
			{
				SmartMoveTimer.Interval = SmartMoveInterval;
				SmartMoveTimer.Start();
				SmartMove = true;
			}
			else
			{
				SmartMoveTimer.Enabled = false;
				SmartMove = false;
			}
		}
		else
		{
			MoveTimerSmartMove = false;
		}
	}

	/// <summary>
	/// 获得工作列表分类
	/// </summary>
	/// <param name="ws">所有工作</param>
	/// <param name="ss">所有学习</param>
	/// <param name="ps">所有娱乐</param>
	public void WorkList(out List<GraphHelper.Work> ws, out List<GraphHelper.Work> ss, out List<GraphHelper.Work> ps)
	{
		ws = new List<GraphHelper.Work>();
		ss = new List<GraphHelper.Work>();
		ps = new List<GraphHelper.Work>();
		foreach (GraphHelper.Work work in Core.Graph.GraphConfig.Works)
		{
			switch (work.Type)
			{
			case GraphHelper.Work.WorkType.Study:
				ss.Add(work);
				break;
			case GraphHelper.Work.WorkType.Work:
				ws.Add(work);
				break;
			case GraphHelper.Work.WorkType.Play:
				ps.Add(work);
				break;
			}
		}
	}

	/// <summary>
	/// 开始工作
	/// </summary>
	/// <param name="work">工作内容</param>
	public bool StartWork(GraphHelper.Work? work)
	{
		if (work == null)
		{
			return false;
		}
		if (!Core.Controller.EnableFunction || Core.Save.Mode != IGameSave.ModeType.Ill)
		{
			if (!Core.Controller.EnableFunction || Core.Save.Level >= work.LevelLimit)
			{
				if (State != WorkingState.Work || !(NowWork?.Name == work.Name))
				{
					if (WorkCheck != null && !WorkCheck(work))
					{
						return false;
					}
					WorkTimer?.Start(work);
					return true;
				}
				WorkTimer?.Stop();
			}
			else
			{
				MessageBoxX.Show("您的桌宠等级不足{0}/{2}\n无法进行{1}".Translate(Core.Save.Level.ToString(), work.NameTrans, work.LevelLimit), "{0}取消".Translate(work.NameTrans));
			}
		}
		else
		{
			MessageBoxX.Show("您的桌宠 {0} 生病啦,没法进行{1}".Translate(Core.Save.Name, work.NameTrans), "{0}取消".Translate(work.NameTrans));
		}
		return false;
	}

	internal void Event_WorkStartInvoke(GraphHelper.Work work)
	{
		Event_WorkStart?.Invoke(work);
	}

	internal void Event_MoveStartInvoke(GraphHelper.Move move)
	{
		Event_MoveStart?.Invoke(move);
	}

	internal void Event_MoveEndInvoke(GraphHelper.Move move)
	{
		Event_MoveEnd?.Invoke(move);
	}
}
