using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using LinePutScript;
using SkiaSharp;

namespace VPet_Simulator.Core;

/// <summary>
/// Picture.xaml 的交互逻辑
/// </summary>
public class Picture : Picture.IImageRun, IGraph, IEquatable<object>, IDisposable
{
	/// <summary>
	/// 可以通过图片模块运行该动画
	/// </summary>
	public interface IImageRun : IGraph, IEquatable<object>, IDisposable
	{
		/// <summary>
		/// 指定图像图像控件准备运行该动画
		/// </summary>
		/// <param name="img">用于显示的Image</param>
		/// <param name="EndAction">结束动画</param>
		/// <returns>准备好的线程</returns>
		Task Run(Image img, Action? EndAction = null);
	}

	private GraphCore? GraphCore;

	private volatile bool disposed;

	private BitmapSource? _cachedImage;

	private readonly object _imageLock = new object();

	public long LastUseTimeTicks = DateTime.UtcNow.Ticks;

	private BitmapSource? GetImageSource()
	{
		lock (_imageLock)
		{
			if (disposed)
			{
				return null;
			}
			Interlocked.Exchange(ref LastUseTimeTicks, DateTime.UtcNow.Ticks);
			if (_cachedImage != null)
			{
				return _cachedImage;
			}
			BitmapImage bitmapImage = new BitmapImage();
			bitmapImage.BeginInit();
			bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
			bitmapImage.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
			bitmapImage.UriSource = new Uri(Path);
			bitmapImage.EndInit();
			bitmapImage.Freeze();
			_cachedImage = bitmapImage;
			return _cachedImage;
		}
	}

	public void CleanupIdleCache(long cleanTicks)
	{
		lock (_imageLock)
		{
			IGraph.TaskControl? control = Control;
			if ((control == null || !control.PlayState) && cleanTicks >= Interlocked.Read(in LastUseTimeTicks))
			{
				_cachedImage = null;
			}
		}
	}

	/// <summary>
	/// 图片资源
	/// </summary>
	public string Path { get; set; }

	public bool IsLoop { get; set; }

	/// <summary>
	/// 播放持续时间 毫秒
	/// </summary>
	public int Length { get; set; }

	/// <summary>
	/// 动画信息
	/// </summary>
	public GraphInfo GraphInfo { get; private set; }

	public bool IsReady { get; set; }

	public IGraph.TaskControl? Control { get; set; }

	public bool IsFail => false;

	public string FailMessage => "";

	/// <summary>
	/// 新建新静态图像
	/// </summary>
	/// <param name="path">图片路径</param>
	public Picture(GraphCore graphCore, string path, GraphInfo graphinfo, int length = 1000, bool isloop = false)
	{
		GraphInfo = graphinfo;
		IsLoop = isloop;
		Length = length;
		GraphCore = graphCore;
		Path = path;
		if (!GraphCore.CommConfig.ContainsKey("PIC_Setup"))
		{
			GraphCore.CommConfig["PIC_Setup"] = true;
			GraphCore.Dispatcher.Invoke(() =>
			{
				GraphCore.CommUIElements["Image1.Picture"] = new Image
				{
					Width = 500.0,
					Height = 500.0
				};
				GraphCore.CommUIElements["Image2.Picture"] = new Image
				{
					Width = 500.0,
					Height = 500.0
				};
				GraphCore.CommUIElements["Image3.Picture"] = new Image
				{
					Width = 500.0,
					Height = 500.0
				};
			});
		}
		IsReady = true;
	}

	public static void LoadGraph(GraphCore graph, FileSystemInfo path, ILine info)
	{
		if (!(path is FileInfo))
		{
			PNGAnimation.LoadGraph(graph, path, info);
		}
		else
		{
			if (path.Extension != ".png")
			{
				return;
			}
			try
			{
				using FileStream stream = File.OpenRead(path.FullName);
				using SKCodec sKCodec = SKCodec.Create(stream);
				if (sKCodec != null && sKCodec.FrameCount > 1)
				{
					APNGAnimation.LoadGraph(graph, path, info);
					return;
				}
			}
			catch
			{
			}
			int result = info.GetInt("length");
			if (result == 0)
			{
				string[] array = path.Name.Split('.');
				if (array.Length > 1 && !int.TryParse(array[^2].Split('_').Last(), out result))
				{
					result = 1000;
				}
			}
			bool isloop = info[(gbol)"loop"];
			Picture graph2 = new Picture(graph, path.FullName, new GraphInfo(path, info), result, isloop);
			graph.AddGraph(graph2);
		}
	}

	public void Run(Decorator parant, Action? EndAction = null)
	{
		if (disposed)
		{
			return;
		}
		IGraph.TaskControl? control = Control;
		if (control != null && control.PlayState)
		{
			Control.SetContinue();
			Control.EndAction = EndAction;
			return;
		}
		IGraph.TaskControl NEWControl = new IGraph.TaskControl(EndAction);
		Control = NEWControl;
		parant.Dispatcher.Invoke(() =>
		{
			if (!disposed)
			{
				if (parant.Tag != this)
				{
					Image image;
					if (parant.Child == GraphCore.CommUIElements["Image1.Picture"])
					{
						image = (Image)GraphCore.CommUIElements["Image1.Picture"];
					}
					else if (parant.Child == GraphCore.CommUIElements["Image3.Picture"])
					{
						image = (Image)GraphCore.CommUIElements["Image3.Picture"];
					}
					else
					{
						image = (Image)GraphCore.CommUIElements["Image2.Picture"];
						if (parant.Child != image)
						{
							if (image.Parent == null)
							{
								parant.Child = image;
							}
							else
							{
								image = (Image)GraphCore.CommUIElements["Image1.Picture"];
								if (image.Parent != null)
								{
									((Decorator)image.Parent).Child = null;
								}
								parant.Child = image;
							}
						}
					}
					image.Width = 500.0;
					image.Source = GetImageSource();
					parant.Tag = this;
				}
				Task.Run(() =>
				{
					Run(NEWControl);
				});
			}
		});
	}

	/// <summary>
	/// 通过控制器运行
	/// </summary>
	/// <param name="Control"></param>
	public void Run(IGraph.TaskControl Control)
	{
		while (!disposed && this.Control == Control && Control.PlayState)
		{
			Thread.Sleep(Length);
			if (!Control.PlayState)
			{
				break;
			}
			if (Control.Type == IGraph.TaskControl.ControlType.Continue)
			{
				Control.Type = IGraph.TaskControl.ControlType.Status_Quo;
			}
			else if (!IsLoop)
			{
				break;
			}
		}
		Control.Type = IGraph.TaskControl.ControlType.Status_Stoped;
		if (!disposed && this.Control == Control)
		{
			Action endAction = Control.EndAction;
			Control.EndAction = null;
			endAction?.Invoke();
		}
	}

	public Task Run(Image img, Action? EndAction = null)
	{
		if (disposed)
		{
			return new Task(() =>
			{
			});
		}
		IGraph.TaskControl? control = Control;
		if (control != null && control.PlayState)
		{
			Control.EndAction = null;
			Control.Type = IGraph.TaskControl.ControlType.Stop;
		}
		IGraph.TaskControl newControl = new IGraph.TaskControl(EndAction);
		Control = newControl;
		img.Dispatcher.Invoke(() =>
		{
			if (!disposed && img.Tag != this)
			{
				img.Tag = this;
				img.Source = GetImageSource();
				img.Width = 500.0;
			}
		});
		return new Task(() =>
		{
			Run(newControl);
		});
	}

	public void Dispose()
	{
		disposed = true;
		IsReady = false;
		Control?.Stop();
		lock (_imageLock)
		{
			_cachedImage = null;
		}
	}
}
