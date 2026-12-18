using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LinePutScript;
using SkiaSharp;

namespace VPet_Simulator.Core;

public class APNGAnimation : Picture.IImageRun, IGraph, IEquatable<object>, IDisposable
{
	private class PngChunk
	{
		public string Type = "";

		public byte[] Data = Array.Empty<byte>();
	}

	private class ApngFrameData
	{
		public int Width;

		public int Height;

		public int XOffset;

		public int YOffset;

		public ushort DelayNum;

		public ushort DelayDen;

		public byte DisposeOp;

		public byte BlendOp;

		public List<byte[]> ImageDataChunks = new List<byte[]>();
	}

	private class ParsedApng
	{
		public int CanvasWidth;

		public int CanvasHeight;

		public byte[] IhdrTemplate = Array.Empty<byte>();

		public List<PngChunk> SharedChunks = new List<PngChunk>();

		public List<ApngFrameData> Frames = new List<ApngFrameData>();
	}

	private const int DefaultFrameDuration = 100;

	private static readonly byte[] PngSignature = new byte[8] { 137, 80, 78, 71, 13, 10, 26, 10 };

	private static readonly uint[] CrcTable = BuildCrcTable();

	private GraphCore GraphCore;

	private BitmapSource? SpriteSheetSource;

	private Int32Rect[]? FrameRects;

	private BitmapSource?[]? CachedFrames;

	private readonly object SpriteSheetLock = new object();

	private BitmapSource? CurrentFrame;

	private int CurrentFrameIndex = -1;

	private volatile bool disposed;

	private readonly List<int> FrameDurations = new List<int>();

	private string SpriteSheetPath = string.Empty;

	private int FrameWidth;

	private int FrameHeight;

	public long LastUseTimeTicks = DateTime.UtcNow.Ticks;

	public bool IsLoop { get; set; }

	public bool IsReady { get; private set; }

	public bool IsFail { get; private set; }

	public string FailMessage { get; private set; } = "";

	public GraphInfo GraphInfo { get; private set; }

	public IGraph.TaskControl? Control { get; private set; }

	public string Path { get; private set; }

	public APNGAnimation(GraphCore graphCore, string path, GraphInfo graphinfo, bool isLoop = false)
	{
		GraphCore = graphCore;
		Path = path;
		GraphInfo = graphinfo;
		IsLoop = isLoop;
		if (!GraphCore.CommConfig.ContainsKey("APA_Setup"))
		{
			GraphCore.CommConfig["APA_Setup"] = true;
			GraphCore.Dispatcher.Invoke(() =>
			{
				GraphCore.CommUIElements["Image1.APNGAnimation"] = new Image
				{
					Height = 500.0
				};
				GraphCore.CommUIElements["Image2.APNGAnimation"] = new Image
				{
					Height = 500.0
				};
				GraphCore.CommUIElements["Image3.APNGAnimation"] = new Image
				{
					Height = 500.0
				};
			});
		}
		Task.Run((Func<Task?>)startup);
	}

	public static void LoadGraph(GraphCore graph, FileSystemInfo path, ILine info)
	{
		if (path is FileInfo fileInfo && !(path.Extension.ToLowerInvariant() != ".png"))
		{
			bool isLoop = info[(gbol)"loop"];
			APNGAnimation graph2 = new APNGAnimation(graph, fileInfo.FullName, new GraphInfo(path, info), isLoop);
			graph.AddGraph(graph2);
		}
	}

	private async Task startup()
	{
		while (Function.MemoryUsage() > (double)PNGAnimation.MaxLoadMemory)
		{
			await Task.Delay(100);
		}
		try
		{
			if (!File.Exists(Path))
			{
				throw new FileNotFoundException("Can not find file: " + Path);
			}
			ParsedApng parsed = ParseApng(Path);
			if (parsed.Frames.Count == 0)
			{
				throw new InvalidDataException("No APNG frames found.");
			}
			FrameWidth = parsed.CanvasWidth;
			FrameHeight = parsed.CanvasHeight;
			if (FrameWidth > GraphCore.Resolution)
			{
				FrameWidth = GraphCore.Resolution;
				FrameHeight = (int)((double)FrameHeight * ((double)GraphCore.Resolution / (double)parsed.CanvasWidth));
			}
			if (parsed.Frames.Count * FrameWidth >= 60000)
			{
				FrameWidth = 60000 / parsed.Frames.Count;
				FrameHeight = (int)((double)parsed.CanvasHeight * ((double)FrameWidth / (double)parsed.CanvasWidth));
			}
			FrameRects = new Int32Rect[parsed.Frames.Count];
			for (int i = 0; i < parsed.Frames.Count; i++)
			{
				FrameRects[i] = new Int32Rect(FrameWidth * i, 0, FrameWidth, FrameHeight);
				FrameDurations.Add(GetFrameDuration(parsed.Frames[i]));
			}
			long ticks = File.GetLastWriteTimeUtc(Path).Ticks;
			SpriteSheetPath = System.IO.Path.Combine(VPet_Simulator.Core.GraphCore.CachePath, $"apng_{GraphCore.Resolution}_{Math.Abs(Sub.GetHashCode($"{Path}_{ticks}"))}_{parsed.Frames.Count}.png");
			SemaphoreSlim sem = VPet_Simulator.Core.GraphCore.SpriteSheetBuildLocks.GetOrAdd(SpriteSheetPath, (string _) => new SemaphoreSlim(1, 1));
			await sem.WaitAsync();
			try
			{
				if (!File.Exists(SpriteSheetPath))
				{
					BuildSpriteSheet(parsed);
				}
			}
			finally
			{
				sem.Release();
			}
			IsReady = true;
		}
		catch (Exception ex)
		{
			IsFail = true;
			FailMessage = $"--APNGAnimation--{GraphInfo}--\nPath: {Path}\n{ex.Message}";
		}
	}

	private void BuildSpriteSheet(ParsedApng parsed)
	{
		using SKBitmap sKBitmap = new SKBitmap(parsed.CanvasWidth, parsed.CanvasHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
		using SKBitmap sKBitmap2 = new SKBitmap(FrameWidth * parsed.Frames.Count, FrameHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
		using SKCanvas sKCanvas = new SKCanvas(sKBitmap2);
		sKBitmap.Erase(SKColors.Transparent);
		sKBitmap2.Erase(SKColors.Transparent);
		for (int i = 0; i < parsed.Frames.Count; i++)
		{
			ApngFrameData apngFrameData = parsed.Frames[i];
			using SKBitmap bitmap = ((apngFrameData.DisposeOp == 2) ? sKBitmap.Copy() : null);
			using SKBitmap sKBitmap3 = DecodeFrameBitmap(parsed, apngFrameData);
			if (sKBitmap3 == null)
			{
				throw new InvalidDataException("Decode APNG frame bitmap failed.");
			}
			using (SKCanvas sKCanvas2 = new SKCanvas(sKBitmap))
			{
				if (apngFrameData.BlendOp == 0)
				{
					using SKPaint paint = new SKPaint
					{
						BlendMode = SKBlendMode.Src,
						Color = SKColors.Transparent
					};
					sKCanvas2.DrawRect(new SKRect(apngFrameData.XOffset, apngFrameData.YOffset, apngFrameData.XOffset + apngFrameData.Width, apngFrameData.YOffset + apngFrameData.Height), paint);
				}
				sKCanvas2.DrawBitmap(sKBitmap3, apngFrameData.XOffset, apngFrameData.YOffset);
			}
			SKBitmap bitmap2 = sKBitmap;
			SKBitmap sKBitmap4 = null;
			if (sKBitmap.Width != FrameWidth || sKBitmap.Height != FrameHeight)
			{
				sKBitmap4 = new SKBitmap(FrameWidth, FrameHeight, sKBitmap.ColorType, sKBitmap.AlphaType);
				sKBitmap.ScalePixels(sKBitmap4, SKSamplingOptions.Default);
				bitmap2 = sKBitmap4;
			}
			try
			{
				sKCanvas.DrawBitmap(bitmap2, new SKRect(FrameWidth * i, 0f, FrameWidth * (i + 1), FrameHeight));
			}
			finally
			{
				sKBitmap4?.Dispose();
			}
			switch (apngFrameData.DisposeOp)
			{
			case 1:
			{
				using (SKCanvas sKCanvas4 = new SKCanvas(sKBitmap))
				{
					using SKPaint paint2 = new SKPaint
					{
						BlendMode = SKBlendMode.Src,
						Color = SKColors.Transparent
					};
					sKCanvas4.DrawRect(new SKRect(apngFrameData.XOffset, apngFrameData.YOffset, apngFrameData.XOffset + apngFrameData.Width, apngFrameData.YOffset + apngFrameData.Height), paint2);
				}
				break;
			}
			case 2:
			{
				using (SKCanvas sKCanvas3 = new SKCanvas(sKBitmap))
				{
					sKCanvas3.Clear(SKColors.Transparent);
					sKCanvas3.DrawBitmap(bitmap, 0f, 0f);
				}
				break;
			}
			}
		}
		using SKImage sKImage = SKImage.FromBitmap(sKBitmap2);
		using SKData sKData = sKImage.Encode(SKEncodedImageFormat.Png, 100);
		using FileStream target = File.Open(SpriteSheetPath, FileMode.Create, FileAccess.Write, FileShare.Read);
		sKData.SaveTo(target);
	}

	private static ParsedApng ParseApng(string path)
	{
		using FileStream fileStream = File.OpenRead(path);
		using BinaryReader binaryReader = new BinaryReader(fileStream);
		byte[] array = binaryReader.ReadBytes(8);
		if (array.Length != 8 || !MatchesSignature(array))
		{
			throw new InvalidDataException("Invalid PNG/APNG signature.");
		}
		ParsedApng parsedApng = new ParsedApng();
		ApngFrameData apngFrameData = null;
		bool flag = false;
		while (fileStream.Position < fileStream.Length)
		{
			uint count = ReadUInt32BigEndian(binaryReader);
			string text = Encoding.ASCII.GetString(binaryReader.ReadBytes(4));
			byte[] array2 = binaryReader.ReadBytes((int)count);
			ReadUInt32BigEndian(binaryReader);
			switch (text)
			{
			case "IHDR":
				parsedApng.IhdrTemplate = array2;
				parsedApng.CanvasWidth = (int)ReadUInt32BigEndian(array2, 0);
				parsedApng.CanvasHeight = (int)ReadUInt32BigEndian(array2, 4);
				break;
			case "fcTL":
				if (array2.Length < 26)
				{
					throw new InvalidDataException("Invalid fcTL chunk.");
				}
				apngFrameData = new ApngFrameData
				{
					Width = (int)ReadUInt32BigEndian(array2, 4),
					Height = (int)ReadUInt32BigEndian(array2, 8),
					XOffset = (int)ReadUInt32BigEndian(array2, 12),
					YOffset = (int)ReadUInt32BigEndian(array2, 16),
					DelayNum = ReadUInt16BigEndian(array2, 20),
					DelayDen = ReadUInt16BigEndian(array2, 22),
					DisposeOp = array2[24],
					BlendOp = array2[25]
				};
				parsedApng.Frames.Add(apngFrameData);
				break;
			case "IDAT":
				flag = true;
				if (apngFrameData == null)
				{
					apngFrameData = new ApngFrameData
					{
						Width = parsedApng.CanvasWidth,
						Height = parsedApng.CanvasHeight,
						XOffset = 0,
						YOffset = 0,
						DelayNum = 1,
						DelayDen = 10,
						DisposeOp = 0,
						BlendOp = 0
					};
					parsedApng.Frames.Add(apngFrameData);
				}
				apngFrameData.ImageDataChunks.Add(array2);
				break;
			case "fdAT":
			{
				flag = true;
				if (apngFrameData == null)
				{
					throw new InvalidDataException("fdAT found before fcTL.");
				}
				if (array2.Length < 4)
				{
					throw new InvalidDataException("Invalid fdAT chunk.");
				}
				byte[] array3 = new byte[array2.Length - 4];
				Buffer.BlockCopy(array2, 4, array3, 0, array3.Length);
				apngFrameData.ImageDataChunks.Add(array3);
				break;
			}
			case "IEND":
				return parsedApng;
			default:
				if (!flag)
				{
					parsedApng.SharedChunks.Add(new PngChunk
					{
						Type = text,
						Data = array2
					});
				}
				break;
			case "acTL":
				break;
			}
		}
		return parsedApng;
	}

	private static SKBitmap DecodeFrameBitmap(ParsedApng parsed, ApngFrameData frame)
	{
		using MemoryStream memoryStream = new MemoryStream();
		memoryStream.Write(PngSignature, 0, PngSignature.Length);
		byte[] data = (byte[])parsed.IhdrTemplate.Clone();
		WriteUInt32BigEndian(data, 0, (uint)frame.Width);
		WriteUInt32BigEndian(data, 4, (uint)frame.Height);
		WriteChunk(memoryStream, "IHDR", data);
		foreach (PngChunk sharedChunk in parsed.SharedChunks)
		{
			WriteChunk(memoryStream, sharedChunk.Type, sharedChunk.Data);
		}
		foreach (byte[] imageDataChunk in frame.ImageDataChunks)
		{
			WriteChunk(memoryStream, "IDAT", imageDataChunk);
		}
		WriteChunk(memoryStream, "IEND", Array.Empty<byte>());
		return SKBitmap.Decode(memoryStream.ToArray());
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
				bitmapImage.UriSource = new Uri(SpriteSheetPath);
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

	private static int GetFrameDuration(ApngFrameData frameData)
	{
		uint num = (uint)((frameData.DelayNum == 0) ? 1 : frameData.DelayNum);
		uint num2 = (uint)((frameData.DelayDen == 0) ? 100 : frameData.DelayDen);
		int num3 = (int)Math.Round((double)num * 1000.0 / (double)num2);
		if (num3 > 0)
		{
			return num3;
		}
		return 100;
	}

	private static bool MatchesSignature(byte[] signature)
	{
		for (int i = 0; i < PngSignature.Length; i++)
		{
			if (signature[i] != PngSignature[i])
			{
				return false;
			}
		}
		return true;
	}

	private static uint ReadUInt32BigEndian(BinaryReader reader)
	{
		byte[] array = reader.ReadBytes(4);
		if (array.Length != 4)
		{
			throw new EndOfStreamException();
		}
		return ReadUInt32BigEndian(array, 0);
	}

	private static uint ReadUInt32BigEndian(byte[] data, int offset)
	{
		return (uint)((data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3]);
	}

	private static ushort ReadUInt16BigEndian(byte[] data, int offset)
	{
		return (ushort)((data[offset] << 8) | data[offset + 1]);
	}

	private static void WriteUInt32BigEndian(byte[] data, int offset, uint value)
	{
		data[offset] = (byte)(value >> 24);
		data[offset + 1] = (byte)(value >> 16);
		data[offset + 2] = (byte)(value >> 8);
		data[offset + 3] = (byte)value;
	}

	private static void WriteUInt32BigEndian(Stream stream, uint value)
	{
		stream.WriteByte((byte)(value >> 24));
		stream.WriteByte((byte)(value >> 16));
		stream.WriteByte((byte)(value >> 8));
		stream.WriteByte((byte)value);
	}

	private static void WriteChunk(Stream stream, string type, byte[] data)
	{
		byte[] bytes = Encoding.ASCII.GetBytes(type);
		WriteUInt32BigEndian(stream, (uint)data.Length);
		stream.Write(bytes, 0, bytes.Length);
		if (data.Length != 0)
		{
			stream.Write(data, 0, data.Length);
		}
		WriteUInt32BigEndian(stream, ComputeCrc(bytes, data));
	}

	private static uint[] BuildCrcTable()
	{
		uint[] array = new uint[256];
		for (uint num = 0u; num < array.Length; num++)
		{
			uint num2 = num;
			for (int i = 0; i < 8; i++)
			{
				num2 = (((num2 & 1) != 0) ? (0xEDB88320u ^ (num2 >> 1)) : (num2 >> 1));
			}
			array[num] = num2;
		}
		return array;
	}

	private static uint ComputeCrc(byte[] typeBytes, byte[] data)
	{
		uint num = uint.MaxValue;
		for (int i = 0; i < typeBytes.Length; i++)
		{
			num = CrcTable[(num ^ typeBytes[i]) & 0xFF] ^ (num >> 8);
		}
		for (int j = 0; j < data.Length; j++)
		{
			num = CrcTable[(num ^ data[j]) & 0xFF] ^ (num >> 8);
		}
		return num ^ 0xFFFFFFFFu;
	}

	private void Play(FrameworkElement element, IGraph.TaskControl control)
	{
		int num = 0;
		while (!disposed && Control == control && control.PlayState)
		{
			BitmapSource? frameSource = GetFrameSource(num);
			element.Dispatcher.BeginInvoke(DispatcherPriority.Render, (Action)(() =>
			{
				if (!disposed && Control == control && control.PlayState)
				{
					if (element is Image image)
					{
						image.Source = frameSource;
					}
					element.Margin = new Thickness(0.0);
				}
			}));
			Thread.Sleep(FrameDurations[num]);
			if (!control.PlayState)
			{
				break;
			}
			if (++num < FrameDurations.Count)
			{
				continue;
			}
			if (IsLoop)
			{
				num = 0;
				continue;
			}
			if (control.Type != IGraph.TaskControl.ControlType.Continue)
			{
				break;
			}
			control.Type = IGraph.TaskControl.ControlType.Status_Quo;
			num = 0;
		}
		control.Type = IGraph.TaskControl.ControlType.Status_Stoped;
		if (!disposed && Control == control)
		{
			Touch();
			Action? endAction = control.EndAction;
			control.EndAction = null;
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
			Play(img, newControl);
		});
	}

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
		IGraph.TaskControl newControl = new IGraph.TaskControl(EndAction);
		Control = newControl;
		parant.Dispatcher.Invoke(() =>
		{
			if (!disposed)
			{
				if (parant.Tag == this)
				{
					Image target = (Image)parant.Child;
					Task.Run(() =>
					{
						Play(target, newControl);
					});
				}
				else
				{
					Image img;
					if (parant.Child == GraphCore.CommUIElements["Image1.APNGAnimation"])
					{
						img = (Image)GraphCore.CommUIElements["Image1.APNGAnimation"];
					}
					else if (parant.Child == GraphCore.CommUIElements["Image3.APNGAnimation"])
					{
						img = (Image)GraphCore.CommUIElements["Image3.APNGAnimation"];
					}
					else
					{
						img = (Image)GraphCore.CommUIElements["Image2.APNGAnimation"];
						if (parant.Child != GraphCore.CommUIElements["Image2.APNGAnimation"])
						{
							if (img.Parent == null)
							{
								parant.Child = img;
							}
							else
							{
								img = (Image)GraphCore.CommUIElements["Image1.APNGAnimation"];
								if (img.Parent != null)
								{
									((Decorator)img.Parent).Child = null;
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
						Play(img, newControl);
					});
				}
			}
		});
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
