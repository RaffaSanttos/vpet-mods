using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LinePutScript;

namespace VPet_Simulator.Core;

/// <summary>
/// 食物动画 支持显示前中后3层夹心动画
/// 不一定只用于食物,只是叫这个名字
/// </summary>
public class FoodAnimation : IGraph.IRunImage, IGraph, IEquatable<object>, IDisposable
{
	/// <summary>
	/// 单帧动画
	/// </summary>
	public class Animation
	{
		private FoodAnimation parent;

		public Thickness MarginWI;

		public double Rotate;

		public double Opacity = 1.0;

		public bool IsVisiable = true;

		public double Width;

		/// <summary>
		/// 帧时间
		/// </summary>
		public int Time;

		/// <summary>
		/// 创建单帧动画
		/// </summary>
		/// <param name="parent">FoodAnimation</param>
		/// <param name="time">持续时间</param>
		/// <param name="wx"></param>
		public Animation(FoodAnimation parent, int time, Thickness wx, double width, double rotate = 0.0, bool isVisiable = true, double opacity = 1.0)
		{
			this.parent = parent;
			Time = time;
			MarginWI = wx;
			Rotate = rotate;
			IsVisiable = isVisiable;
			Width = width;
			Opacity = opacity;
		}

		/// <summary>
		/// 创建单帧动画
		/// </summary>
		public Animation(FoodAnimation parent, ISub sub)
		{
			this.parent = parent;
			string[] infos = sub.GetInfos();
			Time = int.Parse(infos[0]);
			if (infos.Length == 1)
			{
				IsVisiable = false;
				return;
			}
			Width = double.Parse(infos[3]);
			MarginWI = new Thickness(double.Parse(infos[1]), double.Parse(infos[2]), 0.0, 0.0);
			if (infos.Length > 4)
			{
				Rotate = double.Parse(infos[4]);
				if (infos.Length > 5)
				{
					Opacity = double.Parse(infos[5]);
				}
			}
		}

		/// <summary>
		/// 运行该图层
		/// </summary>
		public void Run(FrameworkElement This, IGraph.TaskControl Control)
		{
			int num = parent.Animations.IndexOf(this);
			while (!parent.disposed && parent.Control == Control && Control.PlayState)
			{
				Animation animation = parent.Animations[num];
				This.Dispatcher.Invoke(() =>
				{
					if (!parent.disposed && parent.Control == Control && Control.PlayState && FoodGrid.Parent is Decorator decorator && decorator.Tag == parent)
					{
						if (animation.IsVisiable)
						{
							This.Visibility = Visibility.Visible;
							This.Margin = animation.MarginWI;
							This.LayoutTransform = new RotateTransform(animation.Rotate);
							This.Opacity = animation.Opacity;
							This.Width = animation.Width;
							This.Height = animation.Width;
						}
						else
						{
							This.Visibility = Visibility.Collapsed;
						}
					}
				});
				Thread.Sleep(animation.Time);
				if (!Control.PlayState)
				{
					break;
				}
				if (++num < parent.Animations.Count)
				{
					continue;
				}
				if (parent.IsLoop)
				{
					num = 0;
					continue;
				}
				if (Control.Type != IGraph.TaskControl.ControlType.Continue)
				{
					break;
				}
				Control.Type = IGraph.TaskControl.ControlType.Status_Quo;
				num = 0;
			}
			Control.Type = IGraph.TaskControl.ControlType.Status_Stoped;
			if (!parent.disposed && parent.Control == Control)
			{
				Action endAction = Control.EndAction;
				Control.EndAction = null;
				endAction?.Invoke();
			}
		}
	}

	public class FoodAnimatGrid : Grid
	{
		public Image Front;

		public Image Food;

		public Image Back;

		public FoodAnimatGrid()
		{
			Width = 500.0;
			Height = 500.0;
			VerticalAlignment = VerticalAlignment.Top;
			HorizontalAlignment = HorizontalAlignment.Left;
			Front = new Image();
			Back = new Image();
			Food = new Image
			{
				RenderTransformOrigin = new Point(0.5, 0.5),
				VerticalAlignment = VerticalAlignment.Top,
				HorizontalAlignment = HorizontalAlignment.Left,
				Visibility = Visibility.Collapsed
			};
			Children.Add(Back);
			Children.Add(Food);
			Children.Add(Front);
		}
	}

	/// <summary>
	/// 前层名字
	/// </summary>
	public string Front_Lay;

	/// <summary>
	/// 后层名字
	/// </summary>
	public string Back_Lay;

	/// <summary>
	/// 所有动画帧
	/// </summary>
	public List<Animation> Animations;

	private volatile bool disposed;

	private GraphCore? GraphCore;

	public static FoodAnimatGrid FoodGrid = new FoodAnimatGrid();

	/// <summary>
	/// 是否循环播放
	/// </summary>
	public bool IsLoop { get; set; }

	/// <summary>
	/// 动画信息
	/// </summary>
	public GraphInfo GraphInfo { get; private set; }

	/// <summary>
	/// 是否准备完成
	/// </summary>
	public bool IsReady { get; set; }

	public bool IsFail => false;

	public string FailMessage => "";

	public IGraph.TaskControl? Control { get; set; }

	/// <summary>
	/// 图片资源
	/// </summary>
	public string? Path { get; set; }

	/// <summary>
	/// 创建食物动画 第二层夹心为运行时提供
	/// </summary>
	/// <param name="graphCore">动画核心</param>
	/// <param name="graphinfo">动画信息</param>
	/// <param name="front_Lay">前层 动画名</param>
	/// <param name="back_Lay">后层 动画名</param>
	/// <param name="animations">中间层运动轨迹</param>
	/// <param name="isLoop">是否循环</param>
	public FoodAnimation(GraphCore graphCore, GraphInfo graphinfo, string front_Lay, string back_Lay, ILine animations, bool isLoop = false)
	{
		IsLoop = isLoop;
		GraphInfo = graphinfo;
		GraphCore = graphCore;
		Front_Lay = front_Lay;
		Back_Lay = back_Lay;
		Animations = new List<Animation>();
		int num = 0;
		for (ISub sub = animations.Find("a" + num); sub != null; sub = animations.Find("a" + ++num))
		{
			Animations.Add(new Animation(this, sub));
		}
		IsReady = true;
	}

	public static void LoadGraph(GraphCore graph, FileSystemInfo path, ILine info)
	{
		bool isLoop = info[(gbol)"loop"];
		FoodAnimation graph2 = new FoodAnimation(graph, new GraphInfo(path, info), info[(gstr)"front_lay"], info[(gstr)"back_lay"], info, isLoop);
		graph.AddGraph(graph2);
	}

	public void Run(Decorator parant, Action? EndAction = null)
	{
		Run(parant, null, EndAction);
	}

	public void Run(Decorator parant, ImageSource? image, Action? EndAction = null)
	{
		if (disposed)
		{
			return;
		}
		IGraph.TaskControl? control = Control;
		if (control != null && control.PlayState)
		{
			Control.Stop(() =>
			{
				Run(parant, image, EndAction);
			});
			return;
		}
		IGraph.TaskControl NEWControl = new IGraph.TaskControl(EndAction);
		Control = NEWControl;
		parant.Dispatcher.Invoke(() =>
		{
			if (!disposed)
			{
				parant.Tag = this;
				if (parant.Child != FoodGrid)
				{
					if (FoodGrid.Parent != null)
					{
						((Decorator)FoodGrid.Parent).Child = null;
					}
					parant.Child = FoodGrid;
				}
				IGraph graph = GraphCore.FindGraph(Front_Lay, GraphInfo.Animat, GraphInfo.ModeType);
				IGraph graph2 = GraphCore.FindGraph(Back_Lay, GraphInfo.Animat, GraphInfo.ModeType);
				Task task = ((graph != null) ? graph.Run(FoodGrid.Front) : null);
				Task task2 = ((graph2 != null) ? graph2.Run(FoodGrid.Back) : null);
				if (FoodGrid.Food.Source != image)
				{
					if (FoodGrid.Food.Source is BitmapImage { StreamSource: { } streamSource })
					{
						streamSource.Dispose();
					}
					FoodGrid.Food.Source = image;
				}
				task?.Start();
				task2?.Start();
				Task.Run(() =>
				{
					Animations[0].Run(FoodGrid.Food, NEWControl);
				});
			}
		});
	}

	public void Dispose()
	{
		disposed = true;
		IsReady = false;
		Control?.Stop();
	}
}
