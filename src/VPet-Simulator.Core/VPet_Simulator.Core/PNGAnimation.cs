using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LinePutScript;
using SkiaSharp;

namespace VPet_Simulator.Core;

/// <summary>
/// PNGAnimation.xaml 的交互逻辑
/// </summary>
public class PNGAnimation : Picture.IImageRun, IGraph, IEquatable<object>, IDisposable
{
	/// <summary>
	/// 单帧动画
	/// </summary>
	public class Animation
	{
		private PNGAnimation parent;

		public int FrameIndex;

		/// <summary>
		/// 帧时间
		/// </summary>
		public int Time;

		public Animation(PNGAnimation parent, int time, int frameIndex)
		{
			this.parent = parent;
			Time = time;
			FrameIndex = frameIndex;
		}

		/// <summary>
		/// 运行该图层
		/// </summary>
		/// <param name="Control">动画控制</param>
		/// <param name="This">显示的图层</param>
		public void Run(FrameworkElement This, IGraph.TaskControl Control)
		{
			int num = FrameIndex;
			while (!parent.disposed && parent.Control == Control && Control.PlayState)
			{
				Animation animation = parent.Animations[num];
				BitmapSource? frameSource = parent.GetFrameSource(animation.FrameIndex);
				This.Dispatcher.BeginInvoke(DispatcherPriority.Render, (Action)(() =>
				{
					if (!parent.disposed && parent.Control == Control && Control.PlayState)
					{
						if (This is Image image)
						{
							image.Source = frameSource;
						}
						This.Margin = new Thickness(0.0);
					}
				}));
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
				parent.Touch();
				Action? endAction = Control.EndAction;
				Control.EndAction = null;
				endAction?.Invoke();
			}
		}
	}

	/// <summary>
	/// 所有动画帧
	/// </summary>
	public List<Animation> Animations;

	private GraphCore GraphCore;

	private BitmapSource? SpriteSheetSource;

	private Int32Rect[]? FrameRects;

	private BitmapSource?[]? CachedFrames;

	private readonly object SpriteSheetLock = new object();

	private BitmapSource? CurrentFrame;

	private int CurrentFrameIndex = -1;

	private volatile bool disposed;

	private int FrameWidth;

	private int FrameHeight;

	public long LastUseTimeTicks = DateTime.UtcNow.Ticks;

	/// <summary>
	/// 最大同时加载数
	/// </summary>
	public static int MaxLoadMemory = 2000;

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
	public bool IsReady { get; private set; }

	public IGraph.TaskControl? Control { get; set; }

	/// <summary>
	/// 图片资源
	/// </summary>
	public string Path { get; set; } = "";

	public bool IsFail { get; set; }

	public string FailMessage { get; set; } = "";

	/// <summary>
	/// 新建 PNG 动画
	/// </summary>
	/// <param name="path">文件夹位置</param>
	/// <param name="paths">文件内容列表</param>
	/// <param name="isLoop">是否循环</param>
	public PNGAnimation(GraphCore graphCore, string path, FileInfo[] paths, GraphInfo graphinfo, bool isLoop = false)
	{
		PNGAnimation pNGAnimation = this;
		Animations = new List<Animation>();
		IsLoop = isLoop;
		GraphInfo = graphinfo;
		GraphCore = graphCore;
		if (!GraphCore.CommConfig.ContainsKey("PA_Setup"))
		{
			GraphCore.CommConfig["PA_Setup"] = true;
			GraphCore.Dispatcher.Invoke(() =>
			{
				pNGAnimation.GraphCore.CommUIElements["Image1.PNGAnimation"] = new Image
				{
					Height = 500.0
				};
				pNGAnimation.GraphCore.CommUIElements["Image2.PNGAnimation"] = new Image
				{
					Height = 500.0
				};
				pNGAnimation.GraphCore.CommUIElements["Image3.PNGAnimation"] = new Image
				{
					Height = 500.0
				};
			});
		}
		Task.Run(() => pNGAnimation.startup(path, paths));
	}

	public static void LoadGraph(GraphCore graph, FileSystemInfo path, ILine info)
	{
		if (!(path is DirectoryInfo directoryInfo))
		{
			Picture.LoadGraph(graph, path, info);
			return;
		}
		FileInfo[] files = directoryInfo.GetFiles("*.png");
		if (files.Length != 0)
		{
			if (files.Length == 1)
			{
				Picture.LoadGraph(graph, files[0], info);
				return;
			}
			bool isLoop = info[(gbol)"loop"];
			PNGAnimation graph2 = new PNGAnimation(graph, path.FullName, files, new GraphInfo(path, info), isLoop);
			graph.AddGraph(graph2);
		}
	}

	private async Task startup(string path, FileInfo[] paths)
	{
		while (Function.MemoryUsage() > (double)MaxLoadMemory)
		{
			await Task.Delay(100);
		}
		try
		{
			Path = System.IO.Path.Combine(VPet_Simulator.Core.GraphCore.CachePath, $"{GraphCore.Resolution}_{Math.Abs(Sub.GetHashCode(path))}_{paths.Length}.png");
			SemaphoreSlim sem = VPet_Simulator.Core.GraphCore.SpriteSheetBuildLocks.GetOrAdd(Path, (string _) => new SemaphoreSlim(1, 1));
			await sem.WaitAsync();
			try
			{
				if (!File.Exists(Path))
				{
					int num = 0;
					int num2 = 0;
					using (SKBitmap sKBitmap = SKBitmap.Decode(paths[0].FullName))
					{
						num = sKBitmap.Width;
						num2 = sKBitmap.Height;
						if (num > GraphCore.Resolution)
						{
							num = GraphCore.Resolution;
							num2 = (int)((double)num2 * ((double)GraphCore.Resolution / (double)sKBitmap.Width));
						}
						if (paths.Length * num >= 60000)
						{
							num = 60000 / paths.Length;
							num2 = (int)((double)sKBitmap.Height * ((double)num / (double)sKBitmap.Width));
						}
					}
					FrameWidth = num;
					FrameHeight = num2;
					using SKBitmap bitmap = new SKBitmap(num * paths.Length, num2);
					using SKCanvas sKCanvas = new SKCanvas(bitmap);
					using (SKBitmap bitmap2 = SKBitmap.Decode(paths[0].FullName))
					{
						sKCanvas.DrawBitmap(bitmap2, new SKRect(0f, 0f, num, num2));
					}
					SKBitmap[] bitmaps = new SKBitmap[paths.Length - 1];
					Parallel.For(1, paths.Length, (int i) =>
					{
						SKBitmap sKBitmap3 = SKBitmap.Decode(paths[i].FullName);
						bitmaps[i - 1] = sKBitmap3;
					});
					for (int num3 = 0; num3 < bitmaps.Length; num3++)
					{
						sKCanvas.DrawBitmap(bitmaps[num3], new SKRect(num * (num3 + 1), 0f, num * (num3 + 2), num2));
						bitmaps[num3]?.Dispose();
					}
					using SKImage sKImage = SKImage.FromBitmap(bitmap);
					using SKData sKData = sKImage.Encode(SKEncodedImageFormat.Png, 100);
					using FileStream target = File.OpenWrite(Path);
					sKData.SaveTo(target);
				}
			}
			finally
			{
				sem.Release();
			}
			if (FrameWidth == 0 || FrameHeight == 0)
			{
				using SKBitmap sKBitmap2 = SKBitmap.Decode(paths[0].FullName);
				FrameWidth = sKBitmap2.Width;
				FrameHeight = sKBitmap2.Height;
				if (FrameWidth > GraphCore.Resolution)
				{
					FrameWidth = GraphCore.Resolution;
					FrameHeight = (int)((double)FrameHeight * ((double)GraphCore.Resolution / (double)sKBitmap2.Width));
				}
				if (paths.Length * FrameWidth >= 60000)
				{
					FrameWidth = 60000 / paths.Length;
					FrameHeight = (int)((double)sKBitmap2.Height * ((double)FrameWidth / (double)sKBitmap2.Width));
				}
			}
			FrameRects = new Int32Rect[paths.Length];
			for (int num4 = 0; num4 < paths.Length; num4++)
			{
				FrameRects[num4] = new Int32Rect(FrameWidth * num4, 0, FrameWidth, FrameHeight);
				string fileNameWithoutExtension = System.IO.Path.GetFileNameWithoutExtension(paths[num4].Name);
				int time = int.Parse(fileNameWithoutExtension.Substring(fileNameWithoutExtension.LastIndexOf('_') + 1));
				Animations.Add(new Animation(this, time, num4));
			}
			IsReady = true;
		}
		catch (Exception ex)
		{
			IsFail = true;
			FailMessage = $"--PNGAnimation--{GraphInfo}--\nPath: {path}\n{ex.Message}";
		}
	}

	/// <summary>
	/// 从0开始运行该动画
	/// </summary>
	public void Run(Decorator parant, Action? EndAction = null)
	{
		if (disposed)
		{
			return;
		}
		Touch();
		if (!IsReady)
		{
			EndAction?.Invoke();
			return;
		}
		IGraph.TaskControl? control = Control;
		if (control != null && control.PlayState)
		{
			Control.Stop(() =>
			{
				Run(parant, EndAction);
			});
			return;
		}
		IGraph.TaskControl NEWControl = new IGraph.TaskControl(EndAction);
		Control = NEWControl;
		parant.Dispatcher.Invoke(() =>
		{
			if (!disposed)
			{
				if (parant.Tag == this)
				{
					Image target = (Image)parant.Child;
					Task.Run(() =>
					{
						Animations[0].Run(target, NEWControl);
					});
				}
				else
				{
					Image img;
					if (parant.Child == GraphCore.CommUIElements["Image1.PNGAnimation"])
					{
						img = (Image)GraphCore.CommUIElements["Image1.PNGAnimation"];
					}
					else if (parant.Child == GraphCore.CommUIElements["Image3.PNGAnimation"])
					{
						img = (Image)GraphCore.CommUIElements["Image3.PNGAnimation"];
					}
					else
					{
						img = (Image)GraphCore.CommUIElements["Image2.PNGAnimation"];
						if (parant.Child != img)
						{
							if (img.Parent != null)
							{
								img = (Image)GraphCore.CommUIElements["Image1.PNGAnimation"];
							}
							if (parant.Child != img)
							{
								if (img.Parent is Decorator decorator)
								{
									decorator.Child = null;
								}
								parant.Child = img;
							}
						}
					}
					parant.Tag = this;
					img.Tag = this;
					img.Source = GetFrameSource(0);
					img.Width = 500.0;
					Task.Run(() =>
					{
						Animations[0].Run(img, NEWControl);
					});
				}
			}
		});
	}

	/// <summary>
	/// 指定图像图像控件准备运行该动画
	/// </summary>
	/// <param name="img">用于显示的Image</param>
	/// <param name="EndAction">结束动画</param>
	/// <returns>准备好的线程</returns>
	public Task Run(Image img, Action? EndAction = null)
	{
		if (disposed)
		{
			return new Task(() =>
			{
			});
		}
		Touch();
		if (!IsReady)
		{
			EndAction?.Invoke();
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
				img.Source = GetFrameSource(0);
				img.Width = 500.0;
			}
		});
		return new Task(() =>
		{
			Animations[0].Run(img, newControl);
		});
	}

	private BitmapSource? GetFrameSource(int frameIndex)
	{
		lock (SpriteSheetLock)
		{
			if (disposed || FrameRects == null || (uint)frameIndex >= (uint)FrameRects.Length)
			{
				return null;
			}
			Touch();
			if (CurrentFrameIndex == frameIndex && CurrentFrame != null)
			{
				return CurrentFrame;
			}
			CachedFrames ??= new BitmapSource?[FrameRects.Length];
			BitmapSource? cached = CachedFrames[frameIndex];
			if (cached != null)
			{
				CurrentFrame = cached;
				CurrentFrameIndex = frameIndex;
				return cached;
			}
			if (SpriteSheetSource == null)
			{
				BitmapImage bitmapImage = new BitmapImage();
				bitmapImage.BeginInit();
				bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
				bitmapImage.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
				bitmapImage.UriSource = new Uri(Path);
				bitmapImage.EndInit();
				bitmapImage.Freeze();
				SpriteSheetSource = bitmapImage;
			}
			CroppedBitmap croppedBitmap = new CroppedBitmap(SpriteSheetSource, FrameRects[frameIndex]);
			croppedBitmap.Freeze();
			CachedFrames[frameIndex] = croppedBitmap;
			CurrentFrame = croppedBitmap;
			CurrentFrameIndex = frameIndex;
			return croppedBitmap;
		}
	}

	public void Touch()
	{
		Interlocked.Exchange(ref LastUseTimeTicks, DateTime.UtcNow.Ticks);
	}

	public void CleanupIdleCache(long cleanTicks)
	{
		lock (SpriteSheetLock)
		{
			IGraph.TaskControl? control = Control;
			if ((control == null || !control.PlayState) && cleanTicks >= Interlocked.Read(in LastUseTimeTicks))
			{
				CachedFrames = null;
				CurrentFrame = null;
				CurrentFrameIndex = -1;
				SpriteSheetSource = null;
			}
		}
	}

	public void Dispose()
	{
		disposed = true;
		Control?.Stop();
		lock (SpriteSheetLock)
		{
			IsReady = false;
			CachedFrames = null;
			CurrentFrame = null;
			CurrentFrameIndex = -1;
			SpriteSheetSource = null;
			FrameRects = null;
		}
	}
}
