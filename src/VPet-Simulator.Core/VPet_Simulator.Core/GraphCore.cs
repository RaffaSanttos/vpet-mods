using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using LinePutScript;
using LinePutScript.Converter;
using LinePutScript.Dictionary;
using LinePutScript.Localization.WPF;

namespace VPet_Simulator.Core;

/// <summary>
/// 图像显示核心
/// </summary>
public class GraphCore : IDisposable
{
	/// <summary>
	/// 动画设置
	/// </summary>
	public class Config
	{
		/// <summary>
		/// 摸头触发位置
		/// </summary>
		public Point TouchHeadLocate;

		/// <summary>
		/// 提起触发位置
		/// </summary>
		public Point[] TouchRaisedLocate;

		/// <summary>
		/// 摸头触发大小
		/// </summary>
		public Size TouchHeadSize;

		/// <summary>
		/// 摸身体触发位置
		/// </summary>
		public Point TouchBodyLocate;

		/// <summary>
		/// 摸身体触发大小
		/// </summary>
		public Size TouchBodySize;

		/// <summary>
		/// 提起触发大小
		/// </summary>
		public Size[] TouchRaisedSize;

		/// <summary>
		/// 提起定位点
		/// </summary>
		public Point[] RaisePoint;

		/// <summary>
		/// 所有移动
		/// </summary>
		public List<GraphHelper.Move> Moves = new List<GraphHelper.Move>();

		/// <summary>
		/// 所有工作/学习
		/// </summary>
		public List<GraphHelper.Work> Works = new List<GraphHelper.Work>();

		public Line_D Str;

		/// <summary>
		/// 持续时间
		/// </summary>
		public Line_D Duration;

		/// <summary>
		/// 剩余设置数据
		/// </summary>
		public LPS_D Data;

		/// <summary>
		/// 获取持续时间
		/// </summary>
		/// <param name="name">动画名称</param>
		/// <returns>持续时间</returns>
		public int GetDuration(string? name)
		{
			return Duration.GetInt(name ?? "", 10);
		}

		/// <summary>
		/// 获得 Str 里面储存的文本 (已翻译)
		/// </summary>
		/// <param name="name">定位名称</param>
		/// <returns>储存的文本 (已翻译)</returns>
		public string StrGetString(string name)
		{
			return (Str.GetString(name) ?? "").Translate();
		}

		/// <summary>
		/// 初始化设置
		/// </summary>
		/// <param name="lps"></param>
		public Config(LpsDocument lps)
		{
			TouchHeadLocate = new Point(lps["touchhead"][(gdbe)"px"], lps["touchhead"][(gdbe)"py"]);
			TouchHeadSize = new Size(lps["touchhead"][(gdbe)"sw"], lps["touchhead"][(gdbe)"sh"]);
			TouchBodyLocate = new Point(lps["touchbody"][(gdbe)"px"], lps["touchbody"][(gdbe)"py"]);
			TouchBodySize = new Size(lps["touchbody"][(gdbe)"sw"], lps["touchbody"][(gdbe)"sh"]);
			TouchRaisedLocate = new Point[4]
			{
				new Point(lps["touchraised"][(gdbe)"happy_px"], lps["touchraised"][(gdbe)"happy_py"]),
				new Point(lps["touchraised"][(gdbe)"nomal_px"], lps["touchraised"][(gdbe)"nomal_py"]),
				new Point(lps["touchraised"][(gdbe)"poorcondition_px"], lps["touchraised"][(gdbe)"poorcondition_py"]),
				new Point(lps["touchraised"][(gdbe)"ill_px"], lps["touchraised"][(gdbe)"ill_py"])
			};
			TouchRaisedSize = new Size[4]
			{
				new Size(lps["touchraised"][(gdbe)"happy_sw"], lps["touchraised"][(gdbe)"happy_sh"]),
				new Size(lps["touchraised"][(gdbe)"nomal_sw"], lps["touchraised"][(gdbe)"nomal_sh"]),
				new Size(lps["touchraised"][(gdbe)"poorcondition_sw"], lps["touchraised"][(gdbe)"poorcondition_sh"]),
				new Size(lps["touchraised"][(gdbe)"ill_sw"], lps["touchraised"][(gdbe)"ill_sh"])
			};
			RaisePoint = new Point[4]
			{
				new Point(lps["raisepoint"][(gdbe)"happy_x"], lps["raisepoint"][(gdbe)"happy_y"]),
				new Point(lps["raisepoint"][(gdbe)"nomal_x"], lps["raisepoint"][(gdbe)"nomal_y"]),
				new Point(lps["raisepoint"][(gdbe)"poorcondition_x"], lps["raisepoint"][(gdbe)"poorcondition_y"]),
				new Point(lps["raisepoint"][(gdbe)"ill_x"], lps["raisepoint"][(gdbe)"ill_y"])
			};
			ILine[] array = lps.FindAllLine("work");
			foreach (ILine value in array)
			{
				GraphHelper.Work work = LPSConvert.DeserializeObject<GraphHelper.Work>(value);
				if (work != null)
				{
					Works.Add(work);
				}
			}
			ILine[] array2 = lps.FindAllLine("move");
			foreach (ILine value2 in array2)
			{
				GraphHelper.Move move = LPSConvert.DeserializeObject<GraphHelper.Move>(value2);
				if (move != null)
				{
					Moves.Add(move);
				}
			}
			Str = new Line_D(lps["str"]);
			Duration = new Line_D(lps["duration"]);
			Data = new LPS_D(lps);
		}

		/// <summary>
		/// 加载更多设置,新的替换后来的,允许空内容
		/// </summary>
		public void Set(LpsDocument lps)
		{
			if (lps.FindLine("touchhead") != null && lps["touchhead"][(gdbe)"py"] != 0.0)
			{
				TouchHeadLocate = new Point(lps["touchhead"][(gdbe)"px"], lps["touchhead"][(gdbe)"py"]);
				TouchHeadSize = new Size(lps["touchhead"][(gdbe)"sw"], lps["touchhead"][(gdbe)"sh"]);
			}
			if (lps.FindLine("touchbody") != null && lps["touchbody"][(gdbe)"py"] != 0.0)
			{
				TouchBodyLocate = new Point(lps["touchbody"][(gdbe)"px"], lps["touchbody"][(gdbe)"py"]);
				TouchBodySize = new Size(lps["touchbody"][(gdbe)"sw"], lps["touchbody"][(gdbe)"sh"]);
			}
			if (lps.FindLine("touchraised") != null)
			{
				if (lps["touchraised"][(gdbe)"happy_py"] != 0.0)
				{
					TouchRaisedLocate = new Point[4]
					{
						new Point(lps["touchraised"].GetDouble("happy_px", TouchRaisedLocate[0].X), lps["touchraised"].GetDouble("happy_py", TouchRaisedLocate[0].Y)),
						new Point(lps["touchraised"].GetDouble("nomal_px", TouchRaisedLocate[1].X), lps["touchraised"].GetDouble("nomal_py", TouchRaisedLocate[1].Y)),
						new Point(lps["touchraised"].GetDouble("poorcondition_px", TouchRaisedLocate[2].X), lps["touchraised"].GetDouble("poorcondition_py", TouchRaisedLocate[2].Y)),
						new Point(lps["touchraised"].GetDouble("ill_px", TouchRaisedLocate[3].X), lps["touchraised"].GetDouble("ill_py", TouchRaisedLocate[3].Y))
					};
				}
				if (lps["touchraised"][(gdbe)"happy_sh"] != 0.0)
				{
					TouchRaisedSize = new Size[4]
					{
						new Size(lps["touchraised"].GetDouble("happy_sw", TouchRaisedSize[0].Width), lps["touchraised"].GetDouble("happy_sh", TouchRaisedSize[0].Height)),
						new Size(lps["touchraised"].GetDouble("nomal_sw", TouchRaisedSize[1].Width), lps["touchraised"].GetDouble("nomal_sh", TouchRaisedSize[1].Height)),
						new Size(lps["touchraised"].GetDouble("poorcondition_sw", TouchRaisedSize[2].Width), lps["touchraised"].GetDouble("poorcondition_sh", TouchRaisedSize[2].Height)),
						new Size(lps["touchraised"].GetDouble("ill_sw", TouchRaisedSize[3].Width), lps["touchraised"].GetDouble("ill_sh", TouchRaisedSize[3].Height))
					};
				}
			}
			if (lps.FindLine("raisepoint") != null && lps["raisepoint"][(gdbe)"happy_y"] != 0.0)
			{
				RaisePoint = new Point[4]
				{
					new Point(lps["raisepoint"].GetDouble("happy_x", RaisePoint[0].X), lps["raisepoint"].GetDouble("happy_y", RaisePoint[0].Y)),
					new Point(lps["raisepoint"].GetDouble("nomal_x", RaisePoint[1].X), lps["raisepoint"].GetDouble("nomal_y", RaisePoint[1].Y)),
					new Point(lps["raisepoint"].GetDouble("poorcondition_x", RaisePoint[2].X), lps["raisepoint"].GetDouble("poorcondition_y", RaisePoint[2].Y)),
					new Point(lps["raisepoint"].GetDouble("ill_x", RaisePoint[3].X), lps["raisepoint"].GetDouble("ill_y", RaisePoint[3].Y))
				};
			}
			Str.AddRange(lps["str"]);
			Duration.AddRange(lps["duration"]);
			ILine[] array = lps.FindAllLine("work");
			foreach (ILine value in array)
			{
				GraphHelper.Work work = LPSConvert.DeserializeObject<GraphHelper.Work>(value);
				if (work != null)
				{
					Works.Add(work);
				}
			}
			ILine[] array2 = lps.FindAllLine("move");
			foreach (ILine value2 in array2)
			{
				GraphHelper.Move move = LPSConvert.DeserializeObject<GraphHelper.Move>(value2);
				if (move != null)
				{
					Moves.Add(move);
				}
			}
			foreach (ILine lp in lps)
			{
				if (!string.IsNullOrEmpty(lp.info))
				{
					Data.Add(lp);
				}
			}
		}
	}

	/// <summary>
	/// 动画缓存空闲超时时间,超过该时间未使用的动画将被释放,单位 Ticks
	/// </summary>
	public long IdleCacheTimeout = TimeSpan.FromMinutes(2.0).Ticks;

	public readonly Dispatcher Dispatcher;

	public readonly Timer CleanTimer;

	/// <summary>
	/// 缓存路径,用于缓存图像,默认在程序目录下的cache文件夹
	/// </summary>
	public static string CachePath = new FileInfo(Assembly.GetExecutingAssembly().Location).DirectoryName + "\\cache";

	/// <summary>
	/// 提供给缓存文件生成的锁,用于防止多线程同时生成同一个缓存文件
	/// </summary>
	public static readonly ConcurrentDictionary<string, SemaphoreSlim> SpriteSheetBuildLocks = new ConcurrentDictionary<string, SemaphoreSlim>();

	/// <summary>
	/// 图像名字字典: 动画类型-&gt;动画名字
	/// </summary>
	public Dictionary<GraphInfo.GraphType, HashSet<string>> GraphsName = new Dictionary<GraphInfo.GraphType, HashSet<string>>();

	/// <summary>
	/// 图像字典 动画名字-&gt;状态+动作-&gt;动画
	/// </summary>
	public Dictionary<string, Dictionary<GraphInfo.AnimatType, List<IGraph>>> GraphsList = new Dictionary<string, Dictionary<GraphInfo.AnimatType, List<IGraph>>>();

	/// <summary>
	/// 所有图像列表, 用于释放资源
	/// </summary>
	public List<IGraph> GraphsALL = new List<IGraph>();

	/// <summary>
	/// 通用UI资源
	/// </summary>
	public Dictionary<string, UIElement> CommUIElements = new Dictionary<string, UIElement>();

	/// <summary>
	/// 通用设置属性/方法
	/// </summary>
	public Dictionary<string, object> CommConfig = new Dictionary<string, object>();

	public Config GraphConfig;

	/// <summary>
	/// 桌宠图形渲染的分辨率,越高图形越清晰
	/// </summary>
	public int Resolution { get; set; } = 1000;

	public GraphCore(int resolution, Dispatcher dispatcher, Config config)
	{
		Dispatcher = dispatcher;
		if (!Directory.Exists(CachePath))
		{
			Directory.CreateDirectory(CachePath);
		}
		Resolution = resolution;
		CleanTimer = new Timer((object? _) =>
		{
			lock (GraphsALL)
			{
				long nowTicks = DateTime.UtcNow.Ticks - IdleCacheTimeout;
				for (int i = 0; i < GraphsALL.Count; i++)
				{
					GraphsALL[i].CleanupIdleCache(nowTicks);
				}
			}
		}, null, TimeSpan.FromSeconds(30.0), TimeSpan.FromSeconds(30.0));
		GraphConfig = config;
	}

	/// <summary>
	/// 添加动画
	/// </summary>
	/// <param name="graph">动画</param>
	public void AddGraph(IGraph graph)
	{
		if (graph.GraphInfo.Type != GraphInfo.GraphType.Common)
		{
			if (!GraphsName.TryGetValue(graph.GraphInfo.Type, out HashSet<string> value))
			{
				value = new HashSet<string>();
				GraphsName.Add(graph.GraphInfo.Type, value);
			}
			value.Add(graph.GraphInfo.Name);
		}
		if (!GraphsList.TryGetValue(graph.GraphInfo.Name, out Dictionary<GraphInfo.AnimatType, List<IGraph>> value2))
		{
			value2 = new Dictionary<GraphInfo.AnimatType, List<IGraph>>();
			GraphsList.Add(graph.GraphInfo.Name, value2);
		}
		if (!value2.TryGetValue(graph.GraphInfo.Animat, out var value3))
		{
			value3 = new List<IGraph>();
			value2.Add(graph.GraphInfo.Animat, value3);
		}
		value3.Add(graph);
		lock (GraphsALL)
		{
			GraphsALL.Add(graph);
		}
	}

	/// <summary>
	/// 获得随机动画名字
	/// </summary>
	/// <param name="type">动画类型</param>
	/// <returns>动画名字,找不到则返回null</returns>
	public string? FindName(GraphInfo.GraphType type)
	{
		if (GraphsName.TryGetValue(type, out HashSet<string> value))
		{
			return value.ElementAt(Function.Rnd.Next(value.Count));
		}
		return null;
	}

	/// <summary>
	/// 查找动画
	/// </summary>
	/// <param name="GraphName">动画名字</param>
	/// <param name="mode">状态类型,找不到就找相同动画类型</param>
	/// <param name="animat">动画的动作 Start Loop End</param>
	public IGraph? FindGraph(string? GraphName, GraphInfo.AnimatType animat, IGameSave.ModeType mode)
	{
		if (GraphName == null)
		{
			return null;
		}
		if (GraphsList.TryGetValue(GraphName, out Dictionary<GraphInfo.AnimatType, List<IGraph>> value) && value.TryGetValue(animat, out var value2))
		{
			List<IGraph> list = value2.FindAll((IGraph x) => x.GraphInfo.ModeType == mode);
			if (list.Count > 0)
			{
				if (list.Count == 1)
				{
					return list[0];
				}
				return list[Function.Rnd.Next(list.Count)];
			}
			if (mode == IGameSave.ModeType.Ill)
			{
				return null;
			}
			int i = (int)(mode + 1);
			if (i < 3)
			{
				list = value2.FindAll((IGraph x) => x.GraphInfo.ModeType == (IGameSave.ModeType)i);
				if (list.Count > 0)
				{
					return list[Function.Rnd.Next(list.Count)];
				}
			}
			i = (int)(mode - 1);
			if (i >= 1)
			{
				list = value2.FindAll((IGraph x) => x.GraphInfo.ModeType == (IGameSave.ModeType)i);
				if (list.Count > 0)
				{
					return list[Function.Rnd.Next(list.Count)];
				}
			}
			list = value2.FindAll((IGraph x) => x.GraphInfo.ModeType != IGameSave.ModeType.Ill);
			if (list.Count > 0)
			{
				return list[Function.Rnd.Next(list.Count)];
			}
		}
		return null;
	}

	/// <summary>
	/// 查找动画列表
	/// </summary>
	/// <param name="GraphName">动画名字</param>
	/// <param name="mode">状态类型,找不到就找相同动画类型</param>
	/// <param name="animat">动画的动作 Start Loop End</param>
	public List<IGraph> FindGraphs(string? GraphName, GraphInfo.AnimatType animat, IGameSave.ModeType mode)
	{
		if (GraphName == null)
		{
			return new List<IGraph>();
		}
		if (GraphsList.TryGetValue(GraphName, out Dictionary<GraphInfo.AnimatType, List<IGraph>> value) && value.TryGetValue(animat, out var value2))
		{
			List<IGraph> list = value2.FindAll((IGraph x) => x.GraphInfo.ModeType == mode);
			if (list.Count > 0)
			{
				return list;
			}
			int i = (int)(mode + 1);
			if (i < 3)
			{
				list = value2.FindAll((IGraph x) => x.GraphInfo.ModeType == (IGameSave.ModeType)i);
				if (list.Count > 0)
				{
					return list;
				}
			}
			i = (int)(mode - 1);
			if (i >= 0)
			{
				list = value2.FindAll((IGraph x) => x.GraphInfo.ModeType == (IGameSave.ModeType)i);
				if (list.Count > 0)
				{
					return list;
				}
			}
			list = value2;
			if (list.Count > 0)
			{
				return list;
			}
		}
		return new List<IGraph>();
	}

	public void Dispose()
	{
		CleanTimer.Dispose();
		lock (GraphsALL)
		{
			foreach (IGraph item in GraphsALL)
			{
				item.Stop(StopEndAction: true);
				item.Dispose();
			}
			GraphsALL.Clear();
		}
		GraphsList.Clear();
		GraphsName.Clear();
		Dispatcher.Invoke(() =>
		{
			foreach (UIElement value in CommUIElements.Values)
			{
				if (value is Image image)
				{
					image.Source = null;
					image.Tag = null;
				}
			}
		});
		CommUIElements.Clear();
		CommConfig.Clear();
	}
}
