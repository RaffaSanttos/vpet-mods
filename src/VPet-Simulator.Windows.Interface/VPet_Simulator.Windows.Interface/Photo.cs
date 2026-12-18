using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LinePutScript;
using LinePutScript.Localization.WPF;
using VPet_Simulator.Core;

namespace VPet_Simulator.Windows.Interface;

public class Photo
{
	/// <summary>
	/// 图片类型
	/// </summary>
	public enum PhotoType
	{
		/// <summary>
		/// 默认类型
		/// </summary>
		ALL,
		/// <summary>
		/// 插图 
		/// </summary>
		Illustration,
		/// <summary>
		/// 小图 (表情包,头像等)
		/// </summary>
		Thumbnail
	}

	/// <summary>
	/// 解锁条件
	/// </summary>
	public class UnlockCondition
	{
		/// <summary>
		/// 节假日解锁
		/// </summary>
		public enum HolidayType
		{
			/// <summary>
			/// 不启用
			/// </summary>
			None,
			/// <summary>
			/// 中秋
			/// </summary>
			Mid_Autumn_Festival,
			/// <summary>
			/// 端午
			/// </summary>
			Dragon_Boat_Festival,
			/// <summary>
			/// 新年
			/// </summary>
			New_Years_Day,
			/// <summary>
			/// 春节
			/// </summary>
			Spring_Festival,
			/// <summary>
			/// 圣诞
			/// </summary>
			Christmas,
			/// <summary>
			/// 生日(玩家)
			/// </summary>
			Player_Birthday,
			/// <summary>
			/// 七夕
			/// </summary>
			Qixi_Festival
		}

		/// <summary>
		/// 解锁条件 (仅程序锁定显示)
		/// </summary>
		public string LockString { get; set; } = "由程序锁定";

		/// <summary>
		/// 是否强制锁定不可解锁, 仅限于程序手动解锁
		/// </summary>
		public bool Lock { get; set; }

		/// <summary>
		/// 是否不需要任何条件直接解锁
		/// </summary>
		public bool None { get; set; }

		/// <summary>
		/// 可花钱解锁
		/// </summary>
		public int SellPrice { get; set; } = -1;

		/// <summary>
		/// 是否要满足条件后才能花钱解锁
		/// </summary>
		public bool SellBoth { get; set; }

		/// <summary>
		/// 判断统计内容条件
		/// </summary>
		public List<(string, int)> StatCheck { get; set; } = new List<(string, int)>();

		/// <summary>
		/// 需求等级
		/// </summary>
		public int Level { get; set; }

		/// <summary>
		/// 需求突破次数
		/// </summary>
		public int LevelMax { get; set; }

		/// <summary>
		/// 需求金钱(数量/并非消耗)
		/// </summary>
		public int Money { get; set; } = int.MinValue;

		/// <summary>
		/// 需求好感度
		/// </summary>
		public int Likability { get; set; }

		/// <summary>
		/// 需求心情
		/// </summary>
		public int Feeling { get; set; }

		/// <summary>
		/// 解锁需求日期
		/// </summary>
		public DateOnly? Date { get; set; }

		/// <summary>
		/// 解锁需求时间
		/// </summary>
		public TimeOnly? Time { get; set; }

		/// <summary>
		/// 日期偏移容错(天)
		/// </summary>
		public int DateOffset { get; set; } = 2;

		/// <summary>
		/// 时间偏移容错(分钟)
		/// </summary>
		public int TimeOffset { get; set; } = 60;

		/// <summary>
		/// 节假日限定
		/// </summary>
		public HolidayType Holiday { get; set; }

		public UnlockCondition()
		{
		}

		public UnlockCondition(Line line)
		{
			ISub sub = line.Find("llockstring");
			if (sub != null)
			{
				LockString = sub.Info;
			}
			sub = line.Find("llock");
			if (sub != null)
			{
				Lock = sub.GetBoolean();
			}
			sub = line.Find("lnone");
			if (sub != null)
			{
				None = sub.GetBoolean();
			}
			sub = line.Find("lsellprice");
			if (sub != null)
			{
				SellPrice = sub.GetInteger();
			}
			sub = line.Find("lsellboth");
			if (sub != null)
			{
				SellBoth = sub.GetBoolean();
			}
			sub = line.Find("llevel");
			if (sub != null)
			{
				Level = sub.GetInteger();
			}
			sub = line.Find("llevelmax");
			if (sub != null)
			{
				LevelMax = sub.GetInteger();
			}
			sub = line.Find("lmoney");
			if (sub != null)
			{
				Money = sub.GetInteger();
			}
			sub = line.Find("llikability");
			if (sub != null)
			{
				Likability = sub.GetInteger();
			}
			sub = line.Find("lfeeling");
			if (sub != null)
			{
				Feeling = sub.GetInteger();
			}
			sub = line.Find("ldate");
			if (sub != null)
			{
				string[] array = sub.Info.Split(new char[2] { '/', '-' });
				try
				{
					Date = new DateOnly(DateTime.Now.Year, int.Parse(array[0]), int.Parse(array[1]));
				}
				catch
				{
					Date = new DateOnly(DateTime.Now.Year, 1, 1);
				}
			}
			sub = line.Find("ltime");
			if (sub != null)
			{
				Time = TimeOnly.Parse(sub.Info);
			}
			sub = line.Find("ldateoffset");
			if (sub != null)
			{
				DateOffset = sub.GetInteger();
			}
			sub = line.Find("ltimeoffset");
			if (sub != null)
			{
				TimeOffset = sub.GetInteger();
			}
			sub = line.Find("lholiday");
			if (sub != null)
			{
				Holiday = Enum.Parse<HolidayType>(sub.Info);
			}
			foreach (ISub item in line.Subs.FindAll((ISub x) => x.Name.StartsWith("ls_")))
			{
				StatCheck.Add((item.Name.Substring(3), item.GetInteger()));
			}
		}

		/// <summary>
		/// 判断是否满足解锁条件 (不包括花钱)
		/// </summary>
		/// <param name="save">游戏存档</param>
		/// <returns>是否满足解锁条件</returns>
		public bool Check(GameSave_v2 save)
		{
			if (None)
			{
				return true;
			}
			if (Lock)
			{
				return false;
			}
			if (LevelMax > save.GameSave.LevelMax)
			{
				return false;
			}
			if (save.GameSave.LevelMax != 0 && Level > save.GameSave.Level)
			{
				return false;
			}
			if ((double)Money > save.GameSave.Money)
			{
				return false;
			}
			if ((double)Likability > save.GameSave.Likability)
			{
				return false;
			}
			if ((double)Feeling > save.GameSave.Feeling)
			{
				return false;
			}
			DateTime now = DateTime.Now;
			if (Date.HasValue)
			{
				DateTime date = new DateTime(now.Year, Date.Value.Month, Date.Value.Day);
				if (!CheckDate(date))
				{
					return false;
				}
			}
			if (Time.HasValue)
			{
				DateTime dateTime = new DateTime(now.Year, now.Month, now.Day, Time.Value.Hour, Time.Value.Minute, Time.Value.Second);
				if (dateTime > now || dateTime.AddMinutes(TimeOffset) < now)
				{
					return false;
				}
			}
			if (!GetHolidayCheck(Holiday, DateOffset, save))
			{
				return false;
			}
			foreach (var item3 in StatCheck)
			{
				string item = item3.Item1;
				int item2 = item3.Item2;
				int num = save.Statistics.GetInt(item, -1);
				if (num < item2)
				{
					return false;
				}
			}
			return true;
		}

		public static bool GetHolidayCheck(HolidayType holiday, int dateOffset, GameSave_v2 save)
		{
			DateTime now = DateTime.Now;
			switch (holiday)
			{
			case HolidayType.Mid_Autumn_Festival:
				if (CheckDate(GetLunarDate(8, 15), dateOffset))
				{
					return true;
				}
				break;
			case HolidayType.Dragon_Boat_Festival:
				if (CheckDate(GetLunarDate(5, 5), dateOffset))
				{
					return true;
				}
				break;
			case HolidayType.New_Years_Day:
				if (CheckDate(new DateTime(now.Year, 1, 1), dateOffset))
				{
					return true;
				}
				break;
			case HolidayType.Spring_Festival:
				if (CheckDate(GetLunarDate(1, 1), dateOffset))
				{
					return true;
				}
				break;
			case HolidayType.Christmas:
				if (CheckDate(new DateTime(now.Year, 12, 25), dateOffset))
				{
					return true;
				}
				break;
			case HolidayType.Qixi_Festival:
				if (CheckDate(GetLunarDate(7, 7), dateOffset))
				{
					return true;
				}
				break;
			case HolidayType.Player_Birthday:
			{
				DateTime dateTime = save.GetDateTime("HostBDay");
				if (now.Month == dateTime.Month && now.Day == dateTime.Day)
				{
					return true;
				}
				break;
			}
			case HolidayType.None:
				return true;
			}
			return false;
		}

		public string CheckReason(GameSave_v2 gamesave)
		{
			if (None)
			{
				return string.Empty;
			}
			if (Lock)
			{
				return LockString.Translate();
			}
			StringBuilder stringBuilder = new StringBuilder();
			if (LevelMax > 0)
			{
				if (gamesave.GameSave.LevelMax == 0)
				{
					stringBuilder.AppendLine("等级要求: {0}".Translate(1000 + (LevelMax - 1) * 100));
				}
				else
				{
					stringBuilder.AppendLine("等级突破要求: {0}".Translate(LevelMax));
					if (Level > 0)
					{
						stringBuilder.AppendLine("等级要求: {0}".Translate(Level));
					}
				}
			}
			else if (Level > 0)
			{
				stringBuilder.AppendLine("等级要求: {0}".Translate(Level));
			}
			if (Money > 0)
			{
				stringBuilder.AppendLine("金钱要求: ${0}".Translate(Money));
			}
			if (Likability > 0)
			{
				stringBuilder.AppendLine("好感度要求: {0}".Translate(Likability));
			}
			if (Feeling > 0)
			{
				stringBuilder.AppendLine("心情要求: {0}".Translate(Feeling));
			}
			if (Date.HasValue)
			{
				stringBuilder.AppendLine("解锁日期: {0}".Translate(Date.Value.ToString("MM-dd")));
			}
			if (Time.HasValue)
			{
				stringBuilder.AppendLine("解锁时间: {0}".Translate(Time.Value.ToString("HH:mm")));
			}
			if (Holiday != HolidayType.None)
			{
				stringBuilder.AppendLine("解锁节日: {0}".Translate(Holiday.ToString().Translate()));
			}
			foreach (var (text, num) in StatCheck)
			{
				stringBuilder.AppendLine("{0}要求: {1}".Translate((text.StartsWith("stat_") ? text.Substring(5) : text).Translate(), num));
			}
			return stringBuilder.ToString().Trim(new char[2] { '\n', '\r' });
		}

		public bool CheckDate(DateTime date)
		{
			return CheckDate(date, DateOffset);
		}

		/// <summary>
		/// 检查日期是否符合
		/// </summary>
		public static bool CheckDate(DateTime date, int dateOffset)
		{
			DateTime now = DateTime.Now;
			if (date < now)
			{
				return date.AddDays(dateOffset) > now;
			}
			return false;
		}

		/// <summary>
		/// 检查农历日期偏差
		/// </summary>
		public static DateTime GetLunarDate(int month, int day)
		{
			ChineseLunisolarCalendar chineseLunisolarCalendar = new ChineseLunisolarCalendar();
			return chineseLunisolarCalendar.ToDateTime(DateTime.Now.Year, month, day, 0, 0, 0, 0);
		}
	}

	/// <summary>
	/// 玩家数据
	/// </summary>
	public class Info
	{
		private ISub sub;

		public DateTime UnlockTime
		{
			get
			{
				return sub.Infos[(gdat)"time"];
			}
			set
			{
				sub.Infos[(gdat)"time"] = value;
			}
		}

		public bool Star
		{
			get
			{
				return sub.Infos[(gbol)"star"];
			}
			set
			{
				sub.Infos[(gbol)"star"] = value;
			}
		}

		public Info(ISub sub)
		{
			this.sub = sub;
		}
	}

	private string? transname;

	private List<string>? tagstrans;

	/// <summary>
	/// 图片所在ZIP
	/// </summary>
	public string Zip { get; set; } = string.Empty;

	/// <summary>
	/// 图片所在位置
	/// </summary>
	public string Path { get; set; } = string.Empty;

	/// <summary>
	/// 图片类型
	/// </summary>
	public PhotoType Type { get; set; }

	/// <summary>
	/// 图片名字
	/// </summary>
	public string Name { get; set; } = string.Empty;

	/// <summary>
	/// 图片名字 (翻译)
	/// </summary>
	public string TranslateName
	{
		get
		{
			if (transname == null)
			{
				transname = Name.Translate();
			}
			return transname;
		}
	}

	/// <summary>
	/// 标签
	/// </summary>
	public List<string> Tags { get; set; } = new List<string>();

	/// <summary>
	/// 标签 (翻译)
	/// </summary>
	public List<string> TagsTrans
	{
		get
		{
			if (tagstrans == null)
			{
				tagstrans = Tags.Select((string x) => x.Translate()).ToList();
			}
			return tagstrans;
		}
	}

	/// <summary>
	/// 描述
	/// </summary>
	public string Description { get; set; } = string.Empty;

	/// <summary>
	/// 解锁条件
	/// </summary>
	public UnlockCondition UnlockAble { get; set; } = new UnlockCondition();

	/// <summary>
	/// 玩家数据
	/// </summary>
	public Info? PlayerInfo { get; set; }

	/// <summary>
	/// 是否收藏
	/// </summary>
	public bool IsStar
	{
		get
		{
			return PlayerInfo?.Star ?? false;
		}
		set
		{
			if (PlayerInfo != null)
			{
				PlayerInfo.Star = value;
			}
		}
	}

	/// <summary>
	/// 是否解锁
	/// </summary>
	public bool IsUnlock => PlayerInfo != null;

	public Photo()
	{
	}

	public Photo(Line line)
	{
		Zip = line[(gstr)"zip"];
		Path = line[(gstr)"path"];
		if (Enum.TryParse<PhotoType>(line[(gstr)"type"], ignoreCase: true, out var result))
		{
			Type = result;
		}
		Name = line[(gstr)"name"];
		Description = line[(gstr)"desc"];
		ISub sub = line.Find("tags");
		if (sub != null)
		{
			Tags = sub.GetInfos().ToList();
		}
		UnlockAble = new UnlockCondition(line);
	}

	/// <summary>
	/// 解锁这张图片
	/// </summary>
	public void Unlock(IMainWindow imw)
	{
		ISub sub = imw.GameSavesData["photo"][Name];
		PlayerInfo = new Info(sub);
		PlayerInfo.UnlockTime = DateTime.Now;
	}

	public void LoadUserInfo(IMainWindow imw)
	{
		if (imw.GameSavesData["photo"].Contains(Name))
		{
			PlayerInfo = new Info(imw.GameSavesData["photo"][Name]);
		}
		else
		{
			PlayerInfo = null;
		}
	}

	/// <summary>
	/// 创建缩略图 (以最小的为准)
	/// </summary>   
	/// <param name="originalImage">原图</param>
	/// <param name="width">长度</param>
	/// <param name="height">高度</param>
	/// <returns></returns>
	public static BitmapSource ConvertToThumbnail(BitmapImage originalImage, int width, int height)
	{
		if ((originalImage.Width < (double)width && originalImage.Height < (double)height) || width == 0 || height == 0)
		{
			return originalImage;
		}
		double val = (double)width / (double)originalImage.PixelWidth;
		double val2 = (double)height / (double)originalImage.PixelHeight;
		double num = Math.Min(val, val2);
		int num2 = (int)((double)originalImage.PixelWidth * num);
		int num3 = (int)((double)originalImage.PixelHeight * num);
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(num2, num3, 96.0, 96.0, PixelFormats.Pbgra32);
		DrawingVisual drawingVisual = new DrawingVisual();
		using (DrawingContext drawingContext = drawingVisual.RenderOpen())
		{
			drawingContext.DrawImage(originalImage, new Rect(0.0, 0.0, num2, num3));
		}
		renderTargetBitmap.Render(drawingVisual);
		return renderTargetBitmap;
	}

	/// <summary>
	/// 创建灰度图 (未解锁)
	/// </summary>
	/// <param name="originalImage">原图</param>
	/// <returns></returns>
	public static BitmapSource ConvertToGrayScale(BitmapSource originalImage)
	{
		WriteableBitmap writeableBitmap = new WriteableBitmap(originalImage);
		int pixelWidth = writeableBitmap.PixelWidth;
		int pixelHeight = writeableBitmap.PixelHeight;
		int[] array = new int[pixelWidth * pixelHeight];
		writeableBitmap.CopyPixels(array, pixelWidth * 4, 0);
		for (int i = 0; i < array.Length; i++)
		{
			byte b = (byte)((array[i] >> 24) & 0xFF);
			byte b2 = (byte)((array[i] >> 16) & 0xFF);
			byte b3 = (byte)((array[i] >> 8) & 0xFF);
			byte b4 = (byte)(array[i] & 0xFF);
			byte b5 = (byte)((b2 + b3 + b4) / 3);
			array[i] = (b << 24) | (b5 << 16) | (b5 << 8) | b5;
		}
		WriteableBitmap writeableBitmap2 = new WriteableBitmap(pixelWidth, pixelHeight, writeableBitmap.DpiX, writeableBitmap.DpiY, PixelFormats.Pbgra32, null);
		writeableBitmap2.WritePixels(new Int32Rect(0, 0, pixelWidth, pixelHeight), array, pixelWidth * 4, 0);
		return writeableBitmap2;
	}

	/// <summary>
	/// 获得当前图片图片
	/// </summary>
	public BitmapImage GetImage(IMainWindow imw)
	{
		return LoadImage(imw) ?? ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/img/error.png");
	}

	/// <summary>
	/// 获得当前图片图片 若无图片则返回null
	/// </summary>
	public BitmapImage? LoadImage(IMainWindow imw)
	{
		string text = imw.FileSources.FindSource(Zip + ".zlps") ?? imw.FileSources.FindSource(Zip + ".zip");
		if (text == null)
		{
			return null;
		}
		using ZipArchive zipArchive = ZipFile.OpenRead(text);
		ZipArchiveEntry entry = zipArchive.GetEntry(Path);
		if (entry == null)
		{
			return null;
		}
		using Stream stream = entry.Open();
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		memoryStream.Position = 0L;
		BitmapImage bitmapImage = new BitmapImage();
		bitmapImage.BeginInit();
		bitmapImage.StreamSource = memoryStream;
		bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
		bitmapImage.EndInit();
		bitmapImage.Freeze();
		return bitmapImage;
	}

	/// <summary>
	/// 获取适用于GIF的图片
	/// </summary>
	public BitmapImage GetGifImage(IMainWindow imw)
	{
		string text = imw.FileSources.FindSource(Zip + ".zlps");
		if (text == null)
		{
			text = imw.FileSources.FindSource(Zip + ".zip");
		}
		if (text == null)
		{
			return ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/img/error.png");
		}
		using ZipArchive zipArchive = ZipFile.OpenRead(text);
		ZipArchiveEntry entry = zipArchive.GetEntry(Path);
		if (entry != null)
		{
			using (Stream stream = entry.Open())
			{
				MemoryStream memoryStream = new MemoryStream();
				stream.CopyTo(memoryStream);
				BitmapImage bitmapImage = new BitmapImage();
				bitmapImage.BeginInit();
				bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
				bitmapImage.StreamSource = memoryStream;
				bitmapImage.EndInit();
				bitmapImage.Freeze();
				return bitmapImage;
			}
		}
		return ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/img/error.png");
	}

	/// <summary>
	/// 保存到文件夹时自动转换
	/// </summary>
	/// <param name="savedir">文件夹</param>
	public string FilePath(string savedir)
	{
		return savedir + "\\" + FilePath();
	}

	/// <summary>
	/// 保存到文件夹时自动转换
	/// </summary>
	public string FilePath()
	{
		string text = TranslateName;
		char[] array = new char[9] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };
		char[] array2 = array;
		foreach (char c in array2)
		{
			text = text.Replace(c.ToString(), "");
		}
		return text.Replace(' ', '_') + "." + Path.Split('.').Last();
	}

	/// <summary>
	/// 图片另存为文件
	/// </summary>
	public void SaveAs(IMainWindow imw, string filepath)
	{
		string text = imw.FileSources.FindSource(Zip + ".zlps");
		if (text == null)
		{
			text = imw.FileSources.FindSource(Zip + ".zip");
		}
		if (text == null)
		{
			return;
		}
		using ZipArchive zipArchive = ZipFile.OpenRead(text);
		ZipArchiveEntry entry = zipArchive.GetEntry(Path);
		if (entry == null)
		{
			return;
		}
		using Stream stream = entry.Open();
		using FileStream destination = new FileStream(filepath, FileMode.Create, FileAccess.Write);
		stream.CopyTo(destination);
	}

	/// <summary>
	/// 复制图片到剪贴板
	/// </summary>
	public bool CopyImageToClipboard(IMainWindow imw)
	{
		string text = imw.FileSources.FindSource(Zip + ".zlps");
		if (text == null)
		{
			text = imw.FileSources.FindSource(Zip + ".zip");
		}
		if (text == null)
		{
			return false;
		}
		if (!Directory.Exists(System.IO.Path.Combine(GraphCore.CachePath, "photo")))
		{
			Directory.CreateDirectory(System.IO.Path.Combine(GraphCore.CachePath, "photo"));
		}
		string text2 = System.IO.Path.Combine(GraphCore.CachePath, "photo", $"pic_{Zip}_{Sub.GetHashCode(Path):x}.png");
		if (!File.Exists(text2))
		{
			using ZipArchive zipArchive = ZipFile.OpenRead(text);
			ZipArchiveEntry entry = zipArchive.GetEntry(Path);
			if (entry == null)
			{
				return false;
			}
			using Stream stream = entry.Open();
			using FileStream destination = new FileStream(text2, FileMode.Create, FileAccess.Write);
			stream.CopyTo(destination);
		}
		DataObject dataObject = new DataObject();
		dataObject.SetFileDropList(new StringCollection { text2 });
		Clipboard.SetDataObject(dataObject);
		return true;
	}
}
