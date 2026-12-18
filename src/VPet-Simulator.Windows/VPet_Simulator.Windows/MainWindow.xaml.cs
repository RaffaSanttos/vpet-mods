#define TRACE
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Web;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using LinePutScript;
using LinePutScript.Converter;
using LinePutScript.Dictionary;
using LinePutScript.Localization.WPF;
using NAudio.CoreAudioApi;
using Panuon.WPF.UI;
using Steamworks;
using Steamworks.Data;
using Steamworks.Ugc;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows;

public partial class MainWindow : WindowX, IMainWindow, IComponentConnector
{
	public class PetSceneAttachment : IPetSceneAttachment, IDisposable
	{
		private readonly Grid host;

		private readonly Grid petGrid;

		private readonly UIElement?[] layers;

		private double padding;

		public Thickness OriginalMargin { get; }

		public PetSceneAttachment(Grid host, Grid petGrid, UIElement background, UIElement foreground, UIElement? overlay = null)
		{
			layers = new UIElement[3] { background, foreground, overlay };
			this.host = host;
			this.petGrid = petGrid;
			OriginalMargin = petGrid.Margin;
			for (int i = 0; i < layers.Length; i++)
			{
				UIElement uIElement = layers[i];
				if (uIElement != null)
				{
					host.Children.Add(uIElement);
					System.Windows.Controls.Panel.SetZIndex(uIElement, System.Windows.Controls.Panel.GetZIndex(petGrid) + ((i == 0) ? (-1) : i));
				}
			}
		}

		public void SetPadding(double value)
		{
			Thickness margin = petGrid.Margin;
			double num = value - padding;
			petGrid.Margin = new Thickness(margin.Left + num, margin.Top + num, margin.Right + num, margin.Bottom + num);
			Window window = Window.GetWindow(host);
			if (window != null)
			{
				window.Left -= num;
				window.Top -= num;
			}
			padding = value;
		}

		public void Dispose()
		{
			SetPadding(0.0);
			UIElement[] array = layers;
			foreach (UIElement uIElement in array)
			{
				if (uIElement != null)
				{
					host.Children.Remove(uIElement);
				}
			}
		}
	}

	private System.Windows.Controls.Image? hashcheckimg;

	private BuffViewer? buffViewer;

	private int lowstrengthAskCountFood = 20;

	private int lowstrengthAskCountDrink = 20;

	private bool? AudioPlayingVolumeOK;

	public System.Timers.Timer MusicTimer;

	private double catch_MusicVolSum;

	private int catch_MusicVolCount;

	private int LastDiagnosisTime;

	public int TalkAPIIndex = -1;

	public static object LogsLock = new object();

	private TextBlock tlvplus;

	private bool showeatanm = true;

	private int newday;

	public System.Windows.Controls.MenuItem WorkStarMenu;

	internal NotifyIcon notifyIcon;

	public PetHelper? petHelper;

	public System.Timers.Timer AutoSaveTimer = new System.Timers.Timer();

	internal winMutiPlayer? winMutiPlayer;

	private readonly bool _dwmEnabled;

	private readonly nint _hwnd;

	private bool evaluationStatisticsInitialized;

	private long evaluationSessionSeconds;

	private static readonly SemaphoreSlim authKeyLock = new SemaphoreSlim(1, 1);

	private static AuthTicket? authKeyTicket;

	public static readonly string ModPath = ExtensionValue.BaseDirectory + "\\mod";

	private string? prefixsavetrans;

	internal List<CoreMOD> CoreMODs = new List<CoreMOD>();

	public UIElement? TalkBox;

	public List<Theme> Themes = new List<Theme>();

	public Theme? Theme;

	public bool HashCheck
	{
		get
		{
			return GameSavesData.HashCheck;
		}
		set
		{
			if (!value)
			{
				GameSavesData.HashCheckOff();
			}
			Main?.Dispatcher.Invoke(() =>
			{
				if (Main.ToolBar != null && buffViewer == null)
				{
					buffViewer = new BuffViewer(this);
					Main.ToolBar.gdPanel.Children.Add(buffViewer.Entry);
				}
				if (buffViewer != null)
				{
					buffViewer.Entry.Margin = new Thickness(0.0, 0.0, GameSavesData.HashCheck ? 70 : 0, 0.0);
				}
				if (GameSavesData.HashCheck)
				{
					if (hashcheckimg == null)
					{
						hashcheckimg = new System.Windows.Controls.Image();
						int num = GameSavesData.Statistics[(gint)"stat_total_time"] / 3600;
						if (num < 10)
						{
							hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash.png");
						}
						else if (num < 50)
						{
							hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash0.png");
						}
						else if (num < 100)
						{
							hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash1.png");
						}
						else if (num < 200)
						{
							hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash2.png");
						}
						else if (num < 500)
						{
							hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash3.png");
						}
						else if (num < 1000)
						{
							hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash4.png");
						}
						else if (num < 2000)
						{
							hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash5.png");
						}
						else if (num < 5000)
						{
							hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash6.png");
						}
						else if (num < 10000)
						{
							hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash7.png");
						}
						else
						{
							hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash8.png");
						}
						hashcheckimg.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
						hashcheckimg.ToolTip = "是没有修改过存档/使用超模MOD的玩家专属标志".Translate() + " " + ((int)Math.Sqrt(num)).ToString("X");
						hashcheckimg.Width = 64.0;
						hashcheckimg.Height = 64.0;
						Grid.SetColumn(hashcheckimg, 4);
						Grid.SetRowSpan(hashcheckimg, 2);
						if (Main.ToolBar != null)
						{
							Main.ToolBar.gdPanel.Children.Add(hashcheckimg);
						}
					}
				}
				else if (hashcheckimg != null)
				{
					if (Main.ToolBar != null)
					{
						Main.ToolBar.gdPanel.Children.Remove(hashcheckimg);
					}
					hashcheckimg = null;
				}
			});
		}
	}

	public bool? CurrMusicType { get; private set; }

	public bool CloseConfirm { get; private set; } = true;

	public List<ITalkAPI> TalkAPI { get; } = new List<ITalkAPI>();

	public ITalkAPI? TalkBoxCurr
	{
		get
		{
			if (TalkAPIIndex == -1)
			{
				return null;
			}
			return TalkAPI[TalkAPIIndex];
		}
	}

	Grid IMainWindow.MGHost => MGHost;

	Grid IMainWindow.PetGrid => MGrid;

	internal MWController MWController { get; set; }

	public List<DirectoryInfo> MODPath { get; private set; } = new List<DirectoryInfo>();

	public IEnumerable<IModInfo> ModInfo => CoreMODs;

	public IEnumerable<IModInfo> OnModInfo => CoreMODs.FindAll((CoreMOD x) => x.IsOnMOD(this));

	public long lastclicktime { get; set; }

	public bool HitThrough { get; private set; }

	public bool MouseHitThrough
	{
		get
		{
			return HitThrough;
		}
		set
		{
			if (value != HitThrough)
			{
				SetTransparentHitThrough();
			}
		}
	}

	public DateTime LastTakeItemTime { get; set; } = DateTime.MinValue;

	public PetActivity Activity => Main.State switch
	{
		VPet_Simulator.Core.Main.WorkingState.Nomal => PetActivity.Idle, 
		VPet_Simulator.Core.Main.WorkingState.Sleep => PetActivity.Sleep, 
		VPet_Simulator.Core.Main.WorkingState.Travel => PetActivity.Travel, 
		VPet_Simulator.Core.Main.WorkingState.Work => Main.NowWork?.Type switch
		{
			GraphHelper.Work.WorkType.Study => PetActivity.Study, 
			GraphHelper.Work.WorkType.Work => PetActivity.Work, 
			GraphHelper.Work.WorkType.Play => PetActivity.Play, 
			_ => PetActivity.Other, 
		}, 
		_ => PetActivity.Other, 
	};

	public int version { get; } = 11075;

	public string Version => $"{version / 10000}.{version % 10000 / 100}.{version % 100:00}";

	public ulong SteamID
	{
		get
		{
			if (!IsSteamUser)
			{
				return 0uL;
			}
			return SteamClient.SteamId.Value;
		}
	}

	public uint SteamAuthorID
	{
		get
		{
			if (!IsSteamUser)
			{
				return 0u;
			}
			return SteamClient.SteamId.AccountId;
		}
	}

	public List<LowText> LowFoodText { get; set; } = new List<LowText>();

	public List<LowText> LowDrinkText { get; set; } = new List<LowText>();

	public List<SelectText> SelectTexts { get; set; } = new List<SelectText>();

	public List<ClickText> ClickTexts { get; set; } = new List<ClickText>();

	public List<Food> Foods { get; } = new List<Food>();

	public List<Photo> Photos { get; } = new List<Photo>();

	public GameSave_v2 GameSavesData { get; set; } = new GameSave_v2("VPET");

	public List<Buff.Effect> BuffEffects { get; set; } = new List<Buff.Effect>();

	public bool IsSteamUser { get; }

	public LPS_D Args { get; }

	public string PrefixSave { get; } = "";

	public string PrefixSaveTrans
	{
		get
		{
			if (prefixsavetrans == null)
			{
				if (PrefixSave == "")
				{
					prefixsavetrans = "";
				}
				else
				{
					prefixsavetrans = "-" + PrefixSave.TrimStart('-').Translate();
				}
			}
			return prefixsavetrans;
		}
	}

	internal new Setting Set { get; set; }

	ISetting IMainWindow.Set => Set;

	public List<PetLoader> Pets { get; set; } = new List<PetLoader>();

	public GameCore Core { get; set; } = new GameCore();

	public List<Window> Windows { get; set; } = new List<Window>();

	public Main Main { get; set; }

	public Buff Buff { get; set; }

	public winGameSetting? winSetting { get; set; }

	public winBetterBuy? winBetterBuy { get; set; }

	public winGallery? winGallery { get; set; }

	public winInventory? winInventory { get; set; }

	public winWorkMenu? winWorkMenu { get; set; }

	public ImageResources ImageSources { get; set; } = new ImageResources();

	public Resources FileSources { get; set; } = new Resources();

	public Dictionary<string, object> DynamicResources { get; set; } = new Dictionary<string, object>();

	public List<MainPlugin> Plugins { get; } = new List<MainPlugin>();

	public List<IFont> Fonts { get; } = new List<IFont>();

	public ScheduleTask ScheduleTask { get; set; }

	public List<VPet_Simulator.Windows.Interface.Item> Items { get; set; } = new List<VPet_Simulator.Windows.Interface.Item>();

	public List<ScheduleTask.PackageFull> SchedulePackage { get; set; } = new List<ScheduleTask.PackageFull>();

	public ObservableCollection<ActivityLog> ActivityLogs { get; set; } = new ObservableCollection<ActivityLog>();

	public event Action<Food>? Event_TakeItem;

	public event Action<Food, int, string>? Event_TakeItemHandle;

	public event Action<IMPWindows>? MutiPlayerHandle;

	public event Action? Event_NewDay;

	public void LoadTheme(string themename)
	{
		Theme theme = Themes.Find((Theme x) => x.xName == themename);
		if (theme == null)
		{
			return;
		}
		Theme = theme;
		ImageSources.AddSources(theme.Images);
		System.Windows.Application.Current.Resources["ShadowColor"] = Function.HEXToColor("#" + theme.ThemeColor[(gstr)"ShadowColor"]);
		foreach (ILine item in theme.ThemeColor.Assemblage.FindAll((ILine x) => !x.Name.Contains("Color")))
		{
			System.Windows.Application.Current.Resources[item.Name] = new SolidColorBrush(Function.HEXToColor("#" + item.info));
		}
		System.Windows.Media.Color color = Function.HEXToColor("#" + theme.ThemeColor["Primary"].info);
		color.A = 204;
		System.Windows.Application.Current.Resources["PrimaryTrans"] = new SolidColorBrush(color);
		color.A = 44;
		System.Windows.Application.Current.Resources["PrimaryTrans4"] = new SolidColorBrush(color);
		color.A = 170;
		System.Windows.Application.Current.Resources["PrimaryTransA"] = new SolidColorBrush(color);
		color.A = 238;
		System.Windows.Application.Current.Resources["PrimaryTransE"] = new SolidColorBrush(color);
		color = Function.HEXToColor("#" + theme.ThemeColor["Secondary"].info);
		color.A = 204;
		System.Windows.Application.Current.Resources["SecondaryTrans"] = new SolidColorBrush(color);
		color.A = 44;
		System.Windows.Application.Current.Resources["SecondaryTrans4"] = new SolidColorBrush(color);
		color.A = 170;
		System.Windows.Application.Current.Resources["SecondaryTransA"] = new SolidColorBrush(color);
		color.A = 238;
		System.Windows.Application.Current.Resources["SecondaryTransE"] = new SolidColorBrush(color);
		color = Function.HEXToColor("#" + theme.ThemeColor["DARKPrimary"].info);
		color.A = 204;
		System.Windows.Application.Current.Resources["DARKPrimaryTrans"] = new SolidColorBrush(color);
		color.A = 44;
		System.Windows.Application.Current.Resources["DARKPrimaryTrans4"] = new SolidColorBrush(color);
		color.A = 170;
		System.Windows.Application.Current.Resources["DARKPrimaryTransA"] = new SolidColorBrush(color);
		color.A = 238;
		System.Windows.Application.Current.Resources["DARKPrimaryTransE"] = new SolidColorBrush(color);
	}

	public void LoadFont(string fontname)
	{
		IFont font = Fonts.Find((IFont x) => x.Name == fontname);
		if (font != null)
		{
			System.Windows.Media.FontFamily font2 = font.Font;
			System.Windows.Application.Current.Resources["MainFont"] = font2;
			GlobalSettings.Setting.FontFamily = font2;
		}
	}

	public ClickText? GetClickText()
	{
		int hour = DateTime.Now.Hour;
		ClickText.DayTime dt;
		if (hour < 6)
		{
			dt = ClickText.DayTime.Midnight;
		}
		else if (hour < 12)
		{
			dt = ClickText.DayTime.Morning;
		}
		else if (hour < 18)
		{
			dt = ClickText.DayTime.Afternoon;
		}
		else
		{
			dt = ClickText.DayTime.Night;
		}
		ICheckText.ModeType mt;
		switch (Core.Save.Mode)
		{
		case IGameSave.ModeType.PoorCondition:
			mt = ICheckText.ModeType.PoorCondition;
			break;
		default:
			mt = ICheckText.ModeType.Nomal;
			break;
		case IGameSave.ModeType.Happy:
			mt = ICheckText.ModeType.Happy;
			break;
		case IGameSave.ModeType.Ill:
			mt = ICheckText.ModeType.Ill;
			break;
		}
		List<ClickText> list = ClickTexts.FindAll((ClickText x) => x.DaiTime.HasFlag(dt) && x.Mode.HasFlag(mt) && x.CheckState(Main));
		if (list.Count == 0)
		{
			return null;
		}
		return list[Function.Rnd.Next(list.Count)];
	}

	public void HashCheckOff()
	{
		HashCheck = false;
	}

	public void SetZoomLevel(double zl)
	{
		Set.ZoomLevel = zl;
		MGrid.Width = 500.0 * zl;
		if (petHelper != null)
		{
			petHelper.Width = 50.0 * zl;
			petHelper.Height = 50.0 * zl;
			petHelper.ReloadLocation();
		}
	}

	public void Save()
	{
		ScheduleTask?.Save();
		Buff?.Save();
		foreach (string item in GameSavesData.Data.Assemblage.Keys.Where((string x) => x.StartsWith("item")))
		{
			GameSavesData.Data.Remove(item);
		}
		for (int num = 0; num < Items.Count; num++)
		{
			GameSavesData.Data.Add(LPSConvert.SerializeObjectToLine<Line>(Items[num], "item" + num));
		}
		try
		{
			foreach (MainPlugin plugin in Plugins)
			{
				plugin.Save();
			}
		}
		catch (Exception ex)
		{
			System.Windows.MessageBox.Show(ex.ToString(), "由于插件引起的保存错误".Translate());
		}
		if (Set == null)
		{
			return;
		}
		int saveTimesPP = Set.SaveTimesPP;
		if (Main != null)
		{
			Set.VoiceVolume = Main.PlayVoiceVolume;
			List<string> list = new List<string>();
			Foods.FindAll((Food x) => x.Star).ForEach((Food x) =>
			{
				list.Add(x.Name);
			});
			Set["betterbuy"]["star"].info = string.Join(",", list);
		}
		Set.StartRecordLastPoint = new System.Windows.Point(Dispatcher.Invoke(() => Left), Dispatcher.Invoke(() => Top));
		if (PrefixSave == "" && File.Exists(ExtensionValue.BaseDirectory + "\\Setting.lps"))
		{
			if (new FileInfo(ExtensionValue.BaseDirectory + "\\Setting.lps").Length < 10)
			{
				File.Delete(ExtensionValue.BaseDirectory + "\\Setting.lps");
			}
			else
			{
				if (File.Exists(ExtensionValue.BaseDirectory + "\\Setting.bkp"))
				{
					File.Delete(ExtensionValue.BaseDirectory + "\\Setting.bkp");
				}
				File.Move(ExtensionValue.BaseDirectory + "\\Setting.lps", ExtensionValue.BaseDirectory + "\\Setting.bkp");
			}
		}
		File.WriteAllText(ExtensionValue.BaseDirectory + "\\Setting" + PrefixSave + ".lps", Set.ToString());
		if (!Directory.Exists(ExtensionValue.BaseDirectory + "\\Saves"))
		{
			Directory.CreateDirectory(ExtensionValue.BaseDirectory + "\\Saves");
		}
		if (!Directory.Exists(ExtensionValue.BaseDirectory + "\\Saves_BKP"))
		{
			Directory.CreateDirectory(ExtensionValue.BaseDirectory + "\\Saves_BKP");
		}
		if (Core == null || Core.Save == null)
		{
			return;
		}
		List<string> list2 = new List<string>(Directory.GetFiles(ExtensionValue.BaseDirectory + "\\Saves", "Save" + PrefixSave + "_*.lps")).OrderBy((string x) => int.TryParse(x.Split('_').Last().Split('.')[0], out var result) ? result : 0).ToList();
		while (list2.Count > Set.BackupSaveMaxNum)
		{
			File.Delete(list2[0]);
			list2.RemoveAt(0);
		}
		if (File.Exists(ExtensionValue.BaseDirectory + $"\\Saves\\Save{PrefixSave}_{saveTimesPP}.lps"))
		{
			File.Delete(ExtensionValue.BaseDirectory + $"\\Saves\\Save{PrefixSave}_{saveTimesPP}.lps");
		}
		ILPS iLPS = GameSavesData.ToLPS();
		string text = iLPS.ToString();
		if (text == null)
		{
			throw new Exception("Save data is null");
		}
		int value = Math.Abs(iLPS.GetHashCode() % 255);
		if (File.Exists(ExtensionValue.BaseDirectory + $"\\Saves_BKP\\Save{PrefixSave}_{value:X}.lps"))
		{
			File.Delete(ExtensionValue.BaseDirectory + $"\\Saves_BKP\\Save{PrefixSave}_{value:X}.lps");
		}
		File.WriteAllText(ExtensionValue.BaseDirectory + $"\\Saves\\Save{PrefixSave}_{saveTimesPP}.lps", text);
		File.WriteAllText(ExtensionValue.BaseDirectory + $"\\Saves_BKP\\Save{PrefixSave}_{value:X}.lps", text);
		if (File.Exists(ExtensionValue.BaseDirectory + "\\Save.lps"))
		{
			if (File.Exists(ExtensionValue.BaseDirectory + "\\Save.bkp"))
			{
				File.Delete(ExtensionValue.BaseDirectory + "\\Save.bkp");
			}
			File.Move(ExtensionValue.BaseDirectory + "\\Save.lps", ExtensionValue.BaseDirectory + "\\Save.bkp");
		}
		if (!IsSteamUser)
		{
			return;
		}
		try
		{
			List<string> list3 = SteamRemoteStorage.Files.Where((string x) => x.StartsWith("VPetCloud/Save" + PrefixSave + "_")).ToList();
			if (list3.Count > Set.BackupSaveMaxNum)
			{
				list3 = list3.OrderBy((string x) => int.TryParse(x.Split('_').Last().Split('.')[0], out var result) ? result : 0).ToList();
				while (list3.Count > Set.BackupSaveMaxNum)
				{
					SteamRemoteStorage.FileDelete(list3[0]);
					list3.RemoveAt(0);
				}
			}
			SteamRemoteStorage.FileWrite($"VPetCloud/Save{PrefixSave}_{DateTime.Now.Ticks / 60000:X}.lps", Encoding.UTF8.GetBytes(text));
		}
		catch (Exception value2)
		{
			Console.WriteLine(value2);
		}
	}

	public void LoadDIY()
	{
		Main.ToolBar.MenuDIY.Items.Clear();
		if (App.MutiSaves.Count > 1)
		{
			List<string> list = App.MutiSaves.ToList();
			foreach (MainWindow mainWindow in App.MainWindows)
			{
				list.Remove(mainWindow.PrefixSave);
			}
			list.Remove(PrefixSave);
			if (list.Count > 0)
			{
				System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem
				{
					Header = "桌宠多开".Translate(),
					HorizontalContentAlignment = System.Windows.HorizontalAlignment.Center
				};
				foreach (string win in list)
				{
					System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem
					{
						Header = win.Translate(),
						HorizontalContentAlignment = System.Windows.HorizontalAlignment.Center
					};
					menuItem2.Click += (object s, RoutedEventArgs e) =>
					{
						if (App.MainWindows.FirstOrDefault((MainWindow x) => x.PrefixSave.Trim('-') == win) == null)
						{
							new MainWindow(win, this).Show();
						}
						menuItem.Items.Remove(s);
					};
					menuItem.Items.Add(menuItem2);
				}
				Main.ToolBar.MenuDIY.Items.Add(menuItem);
			}
		}
		foreach (ISub sub in Set["diy"])
		{
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.DIY, sub.Name, () =>
			{
				Main.ToolBar.Visibility = Visibility.Collapsed;
				RunDIY(sub.Info);
			});
		}
		foreach (MainPlugin plugin in Plugins)
		{
			try
			{
				plugin.LoadDIY();
			}
			catch (Exception ex)
			{
				MessageBoxX.Show(ex.ToString(), "由于插件引起的自定按钮加载错误".Translate() + "-" + plugin.PluginName);
			}
		}
		Main.ToolBar.LoadDIY();
	}

	public void LoadPetHelper()
	{
		petHelper = new PetHelper(this);
		petHelper.Show();
	}

	public void RunDIY(string content)
	{
		if (content.Contains(":\\"))
		{
			try
			{
				if (!Set["v"][(gbol)"rundiy"])
				{
					MessageBoxX.Show("由于操作系统的设计，通过我们软件启动的程序可能会在任务管理器中归类为我们软件的子进程，这可能导致CPU/内存占用显示较高".Translate(), "关于CPU/内存占用显示较高的一次性提示".Translate());
					Set["v"][(gbol)"rundiy"] = true;
				}
				Process.Start(new ProcessStartInfo
				{
					FileName = content,
					UseShellExecute = false
				});
				return;
			}
			catch
			{
				try
				{
					try
					{
						Process.Start(content);
						return;
					}
					catch
					{
						Process.Start(new ProcessStartInfo
						{
							FileName = content,
							UseShellExecute = true
						});
						return;
					}
				}
				catch (Exception ex)
				{
					MessageBoxX.Show("快捷键运行失败:无法运行指定内容".Translate() + "\n" + ex.Message);
					return;
				}
			}
		}
		if (content.Contains("://"))
		{
			try
			{
				ExtensionFunction.StartURL(content);
				return;
			}
			catch (Exception ex2)
			{
				MessageBoxX.Show("快捷键运行失败:无法运行指定内容".Translate() + "\n" + ex2.Message);
				return;
			}
		}
		try
		{
			SendKeys.SendWait(content);
		}
		catch (Exception ex3)
		{
			MessageBoxX.Show("快捷键运行失败:无法运行指定内容".Translate() + "\n" + ex3.Message);
		}
	}

	public void ShowSetting(int page = -1)
	{
		if (page >= 0 && page <= 6)
		{
			winSetting.MainTab.SelectedIndex = page;
		}
		winSetting.Show();
	}

	public void ShowWorkMenu(GraphHelper.Work.WorkType type)
	{
		if (winWorkMenu == null)
		{
			winWorkMenu = new winWorkMenu(this, type);
			winWorkMenu.Show();
		}
		else
		{
			winWorkMenu.LsbCategory.SelectedIndex = (int)type;
			winWorkMenu.Focus();
			winWorkMenu.Topmost = true;
		}
	}

	public void ShowBetterBuy(Food.FoodType type)
	{
		winBetterBuy.Show(type);
	}

	public void ShowGallery(string? search = null)
	{
		if (winGallery == null)
		{
			winGallery winGallery2 = (winGallery = new winGallery(this));
		}
		winGallery.Show();
		if (search == null)
		{
			winGallery.RefreshList();
		}
		else
		{
			winGallery.Search(search);
		}
		winGallery.Focus();
	}

	private void lowStrength()
	{
		double strengthMax = Core.Save.StrengthMax;
		if (Set.AutoBuy && Core.Save.Money >= 100.0)
		{
			double havemoney = Core.Save.Money * 0.8;
			List<Food> list = Foods.FindAll((Food x) => x.Price >= 2.0 && x.Health >= -5.0 && x.Exp >= -10 && x.Likability >= 0.0 && x.Price < havemoney && !x.IsOverLoad());
			if (Core.Save.StrengthFood + Core.Save.StoreStrengthFood < strengthMax * 0.7)
			{
				list = list.FindAll((Food x) => x.Type == Food.FoodType.Meal && x.StrengthFood > Math.Min(strengthMax * 0.2, 100.0));
				if (list.Count != 0)
				{
					Food food = list[Function.Rnd.Next(list.Count)];
					Core.Save.Money -= food.Price * 1.2;
					TakeItemHandle(food, 1, "autofood");
					TakeItem(food);
					GameSavesData.Statistics[(gint)"stat_autobuy"]++;
					Main.Display(food.GetGraph(), food.ImageSource, Main.DisplayToNomal);
				}
			}
			else if (Core.Save.StrengthDrink + Core.Save.StoreStrengthDrink < strengthMax * 0.7)
			{
				list = list.FindAll((Food x) => x.Type == Food.FoodType.Drink && x.StrengthDrink > Math.Min(strengthMax * 0.2, 50.0));
				if (list.Count != 0)
				{
					Food food2 = list[Function.Rnd.Next(list.Count)];
					Core.Save.Money -= food2.Price * 1.2;
					TakeItemHandle(food2, 1, "autodrink");
					TakeItem(food2);
					GameSavesData.Statistics[(gint)"stat_autobuy"]++;
					Main.Display(food2.GetGraph(), food2.ImageSource, Main.DisplayToNomal);
				}
			}
			else
			{
				if (!(Core.Save.Feeling < Core.Save.FeelingMax * 0.5))
				{
					return;
				}
				if (Set.AutoGift)
				{
					list = list.FindAll((Food x) => x.Type == Food.FoodType.Gift && x.Feeling > Math.Min(Core.Save.FeelingMax * 0.1, 50.0));
					if (list.Count == 0)
					{
						return;
					}
				}
				else
				{
					list = list.FindAll((Food x) => x.Type == Food.FoodType.Snack && x.Feeling > Math.Min(Core.Save.FeelingMax * 0.1, 40.0));
					if (list.Count == 0)
					{
						return;
					}
				}
				Food food3 = list[Function.Rnd.Next(list.Count)];
				Core.Save.Money -= food3.Price * 1.2;
				TakeItemHandle(food3, 1, "autofeel");
				TakeItem(food3);
				GameSavesData.Statistics[(gint)"stat_autogift"]++;
				Main.Display(food3.GetGraph(), food3.ImageSource, Main.DisplayToNomal);
			}
		}
		else if (Core.Save.Mode == IGameSave.ModeType.Happy || Core.Save.Mode == IGameSave.ModeType.Nomal)
		{
			if (Core.Save.StrengthFood < strengthMax * 0.7 && Function.Rnd.Next(lowstrengthAskCountFood--) == 0)
			{
				lowstrengthAskCountFood = Set.InteractionCycle;
				int like = ((!(Core.Save.Likability < 40.0)) ? ((Core.Save.Likability < 70.0) ? 1 : ((Core.Save.Likability < 100.0) ? 2 : 3)) : 0);
				List<LowText> list2 = LowFoodText.FindAll((LowText x) => x.Mode == LowText.ModeType.H && (int)x.Like <= like);
				if (list2.Count != 0)
				{
					if (Core.Save.StrengthFood > strengthMax * 0.6)
					{
						list2 = list2.FindAll((LowText x) => x.Strength == LowText.StrengthType.L);
						if (list2.Count != 0)
						{
							Main.Say(list2[Function.Rnd.Next(list2.Count)].TranslateTextConvert(Main));
						}
					}
					else if (Core.Save.StrengthFood > strengthMax * 0.4)
					{
						list2 = list2.FindAll((LowText x) => x.Strength == LowText.StrengthType.M);
						if (list2.Count != 0)
						{
							Main.Say(list2[Function.Rnd.Next(list2.Count)].TranslateTextConvert(Main));
						}
					}
					else
					{
						list2 = list2.FindAll((LowText x) => x.Strength == LowText.StrengthType.S);
						if (list2.Count != 0)
						{
							Main.Say(list2[Function.Rnd.Next(list2.Count)].TranslateTextConvert(Main));
						}
					}
				}
				Main.DisplayStopForce(() =>
				{
					Main.Display(GraphInfo.GraphType.Switch_Hunger, GraphInfo.AnimatType.Single, Main.DisplayToNomal);
				});
			}
			else
			{
				if (!(Core.Save.StrengthDrink < strengthMax * 0.7) || Function.Rnd.Next(lowstrengthAskCountDrink--) != 0)
				{
					return;
				}
				lowstrengthAskCountDrink = Set.InteractionCycle;
				int like2 = ((!(Core.Save.Likability < 40.0)) ? ((Core.Save.Likability < 70.0) ? 1 : ((Core.Save.Likability < 100.0) ? 2 : 3)) : 0);
				List<LowText> list3 = LowDrinkText.FindAll((LowText x) => x.Mode == LowText.ModeType.H && (int)x.Like <= like2);
				if (list3.Count != 0)
				{
					if (Core.Save.StrengthDrink > strengthMax * 0.6)
					{
						list3 = list3.FindAll((LowText x) => x.Strength == LowText.StrengthType.L);
						if (list3.Count != 0)
						{
							Main.Say(list3[Function.Rnd.Next(list3.Count)].TranslateTextConvert(Main));
						}
					}
					else if (Core.Save.StrengthDrink > strengthMax * 0.4)
					{
						list3 = list3.FindAll((LowText x) => x.Strength == LowText.StrengthType.M);
						if (list3.Count != 0)
						{
							Main.Say(list3[Function.Rnd.Next(list3.Count)].TranslateTextConvert(Main));
						}
					}
					else
					{
						list3 = list3.FindAll((LowText x) => x.Strength == LowText.StrengthType.S);
						if (list3.Count != 0)
						{
							Main.Say(list3[Function.Rnd.Next(list3.Count)].TranslateTextConvert(Main));
						}
					}
				}
				Main.DisplayStopForce(() =>
				{
					Main.Display(GraphInfo.GraphType.Switch_Thirsty, GraphInfo.AnimatType.Single, Main.DisplayToNomal);
				});
			}
		}
		else if (Core.Save.StrengthFood < strengthMax * 0.6 && Function.Rnd.Next(lowstrengthAskCountFood--) == 0)
		{
			lowstrengthAskCountFood = Set.InteractionCycle;
			int like3 = ((!(Core.Save.Likability < 40.0)) ? ((Core.Save.Likability < 70.0) ? 1 : ((Core.Save.Likability < 100.0) ? 2 : 3)) : 0);
			List<LowText> list4 = LowFoodText.FindAll((LowText x) => x.Mode == LowText.ModeType.L && (int)x.Like < like3);
			if (Core.Save.StrengthFood > strengthMax * 0.4)
			{
				list4 = list4.FindAll((LowText x) => x.Strength == LowText.StrengthType.L);
				if (list4.Count != 0)
				{
					Main.Say(list4[Function.Rnd.Next(list4.Count)].TranslateTextConvert(Main));
				}
			}
			else if (Core.Save.StrengthFood > strengthMax * 0.2)
			{
				list4 = list4.FindAll((LowText x) => x.Strength == LowText.StrengthType.M);
				if (list4.Count != 0)
				{
					Main.Say(list4[Function.Rnd.Next(list4.Count)].TranslateTextConvert(Main));
				}
			}
			else
			{
				list4 = list4.FindAll((LowText x) => x.Strength == LowText.StrengthType.S);
				if (list4.Count != 0)
				{
					Main.Say(list4[Function.Rnd.Next(list4.Count)].TranslateTextConvert(Main));
				}
			}
			Main.DisplayStopForce(() =>
			{
				Main.Display(GraphInfo.GraphType.Switch_Hunger, GraphInfo.AnimatType.Single, Main.DisplayToNomal);
			});
		}
		else
		{
			if (!(Core.Save.StrengthDrink < strengthMax * 0.6) || Function.Rnd.Next(lowstrengthAskCountDrink--) != 0)
			{
				return;
			}
			lowstrengthAskCountDrink = Set.InteractionCycle;
			int like4 = ((!(Core.Save.Likability < 40.0)) ? ((Core.Save.Likability < 70.0) ? 1 : ((Core.Save.Likability < 100.0) ? 2 : 3)) : 0);
			List<LowText> list5 = LowDrinkText.FindAll((LowText x) => x.Mode == LowText.ModeType.L && (int)x.Like < like4);
			if (Core.Save.StrengthDrink > strengthMax * 0.4)
			{
				list5 = list5.FindAll((LowText x) => x.Strength == LowText.StrengthType.L);
				if (list5.Count != 0)
				{
					Main.Say(list5[Function.Rnd.Next(list5.Count)].TranslateTextConvert(Main));
				}
			}
			else if (Core.Save.StrengthDrink > strengthMax * 0.2)
			{
				list5 = list5.FindAll((LowText x) => x.Strength == LowText.StrengthType.M);
				if (list5.Count != 0)
				{
					Main.Say(list5[Function.Rnd.Next(list5.Count)].TranslateTextConvert(Main));
				}
			}
			else
			{
				list5 = list5.FindAll((LowText x) => x.Strength == LowText.StrengthType.S);
				if (list5.Count != 0)
				{
					Main.Say(list5[Function.Rnd.Next(list5.Count)].TranslateTextConvert(Main));
				}
			}
			Main.DisplayStopForce(() =>
			{
				Main.Display(GraphInfo.GraphType.Switch_Thirsty, GraphInfo.AnimatType.Single, Main.DisplayToNomal);
			});
		}
	}

	public void TakeItemHandle(Food item, int count, string from)
	{
		Event_TakeItemHandle?.Invoke(item, count, from);
	}

	public void TakeItem(Food item)
	{
		Main.LastInteractionTime = DateTime.Now;
		DateTime now = DateTime.Now;
		DateTime dateTime = GameSavesData["buytime"].GetDateTime(item.Name, now);
		double num = 0.0;
		if (dateTime > now)
		{
			num = (dateTime - now).TotalHours;
		}
		AddEffect(item.Buff, item.BuffTime, item.Type.ToString().Translate() + " " + item.TranslateName);
		double num2 = ((item.Type != Food.FoodType.Gift) ? Math.Max(0.5, 1.0 - num * num * 0.02) : Math.Max(0.5, 1.0 - num * num * 0.01));
		Main.AttributeModifiers attributeMultipliers = Buff.GetAttributeMultipliers(PetActivity.TakeItem);
		IGameSave? save = Core.Save;
		save.Exp += (double)item.Exp * num2 * ((item.Exp > 0) ? attributeMultipliers.Experience : 1.0);
		double num3 = item.Strength / 2.0 * num2 * ((item.Strength > 0.0) ? attributeMultipliers.Strength : 1.0);
		save.StrengthChange(num3);
		save.StoreStrength += num3;
		double num4 = item.StrengthFood / 2.0 * num2 * ((item.StrengthFood > 0.0) ? attributeMultipliers.Food : 1.0);
		save.StrengthChangeFood(num4);
		save.StoreStrengthFood += num4;
		double num5 = item.StrengthDrink / 2.0 * num2 * ((item.StrengthDrink > 0.0) ? attributeMultipliers.Drink : 1.0);
		save.StrengthChangeDrink(num5);
		save.StoreStrengthDrink += num5;
		save.FeelingChange(item.Feeling * num2 * ((item.Feeling > 0.0) ? attributeMultipliers.Feeling : 1.0));
		save.Health += item.Health * num2 * ((item.Health > 0.0) ? attributeMultipliers.Health : 1.0);
		save.Likability += item.Likability * num2 * ((item.Likability > 0.0) ? attributeMultipliers.Likability : 1.0);
		num += Math.Max(0.5, Math.Min(4.0, 2.0 - (item.Likability + item.Feeling / 2.0) / 5.0));
		GameSavesData["buytime"].SetDateTime(item.Name, now.AddHours(num));
		item.LoadEatTimeSource(this);
		item.NotifyOfPropertyChange("Description");
		if (GameSavesData.Statistics != null)
		{
			GameSavesData.Statistics[(gint)"stat_buytimes"]++;
			GameSavesData.Statistics[(gint)("buy_" + item.Name)]++;
			GameSavesData.Statistics[(gdbe)"stat_betterbuy"] += item.Price;
			switch (item.Type)
			{
			case Food.FoodType.Food:
				GameSavesData.Statistics[(gdbe)"stat_bb_food"] += item.Price;
				break;
			case Food.FoodType.Drink:
				GameSavesData.Statistics[(gdbe)"stat_bb_drink"] += item.Price;
				break;
			case Food.FoodType.Drug:
				GameSavesData.Statistics[(gdbe)"stat_bb_drug"] += item.Price;
				GameSavesData.Statistics[(gdbe)"stat_bb_drug_exp"] += item.Exp;
				break;
			case Food.FoodType.Snack:
				GameSavesData.Statistics[(gdbe)"stat_bb_snack"] += item.Price;
				break;
			case Food.FoodType.Functional:
				GameSavesData.Statistics[(gdbe)"stat_bb_functional"] += item.Price;
				break;
			case Food.FoodType.Meal:
				GameSavesData.Statistics[(gdbe)"stat_bb_meal"] += item.Price;
				break;
			case Food.FoodType.Gift:
				GameSavesData.Statistics[(gdbe)"stat_bb_gift"] += item.Price;
				GameSavesData.Statistics[(gdbe)"stat_bb_gift_like"] += item.Likability;
				break;
			}
			Event_TakeItem?.Invoke(item);
		}
	}

	public void RunAction(string action)
	{
		if (action == null)
		{
			return;
		}
		switch (action.Length)
		{
		case 12:
			switch (action[7])
			{
			case 'N':
				if (action == "DisplayNomal")
				{
					Main.DisplayNomal();
				}
				break;
			case 'S':
				if (action == "DisplaySleep")
				{
					Main.DisplaySleep();
				}
				break;
			}
			break;
		case 16:
			switch (action[12])
			{
			case 'H':
				if (action == "DisplayTouchHead")
				{
					Main.DisplayTouchHead();
				}
				break;
			case 'B':
				if (action == "DisplayTouchBody")
				{
					Main.DisplayTouchBody();
				}
				break;
			}
			break;
		case 11:
			switch (action[7])
			{
			case 'I':
				if (action == "DisplayIdel")
				{
					Main.DisplayIdel();
				}
				break;
			case 'M':
				if (action == "DisplayMove")
				{
					Main.DisplayMove();
				}
				break;
			}
			break;
		case 14:
			if (action == "DisplayToNomal")
			{
				Main.DisplayToNomal();
			}
			break;
		case 20:
			if (action == "DisplayIdel_StateONE")
			{
				Main.DisplayIdel_StateONE();
			}
			break;
		case 13:
			if (action == "DisplayRaised")
			{
				Main.DisplayRaised();
			}
			break;
		case 15:
		case 17:
		case 18:
		case 19:
			break;
		}
	}

	private void Statistics_StatisticChanged(Statistics sender, string name, SetObject? value)
	{
		if (name.StartsWith("stat_") && value != null)
		{
			double num = value.GetDouble();
			if (!double.IsNaN(num) && !double.IsInfinity(num) && !(num < -2147483648.0) && !(num > 2147483647.0))
			{
				SteamUserStats.SetStat(name, (int)num);
			}
		}
	}

	private void StatisticsCalHandle()
	{
		Statistics statistics = GameSavesData.Statistics;
		if (statistics == null)
		{
			return;
		}
		IGameSave save = Core.Save;
		statistics["stat_money"] = save.Money;
		statistics["stat_level"] = save.Level;
		statistics["stat_likability"] = save.Likability;
		statistics[(gi64)"stat_total_time"] += (int)Set.LogicInterval;
		switch (Main.State)
		{
		case VPet_Simulator.Core.Main.WorkingState.Work:
		{
			GraphHelper.Work? nowWork = Main.NowWork;
			if (nowWork != null && nowWork.Type == GraphHelper.Work.WorkType.Work)
			{
				statistics[(gi64)"stat_work_time"] += (int)Set.LogicInterval;
			}
			else
			{
				statistics[(gi64)"stat_study_time"] += (int)Set.LogicInterval;
			}
			break;
		}
		case VPet_Simulator.Core.Main.WorkingState.Sleep:
			statistics[(gi64)"stat_sleep_time"] += (int)Set.LogicInterval;
			break;
		}
		if (save.Mode == IGameSave.ModeType.Ill && save.Money < 100.0)
		{
			statistics["stat_ill_nomoney"] = 1;
		}
		if (save.Money < (double)save.Level)
		{
			statistics["stat_level_g_money"] = 1;
		}
		if (save.Feeling < 1.0)
		{
			statistics["stat_0_feel"] = 1;
			if (save.StrengthDrink < 1.0)
			{
				statistics["stat_0_f_sd"] = 1;
			}
		}
		if (save.Strength < 1.0 && save.Feeling < 1.0 && save.StrengthFood < 1.0 && save.StrengthDrink < 1.0)
		{
			statistics["stat_0_all"] = 1;
		}
		if (save.StrengthFood < 1.0)
		{
			statistics["stat_0_strengthfood"] = 1;
		}
		if (save.StrengthDrink < 1.0)
		{
			statistics["stat_0_strengthdrink"] = 1;
			if (save.StrengthFood < 1.0)
			{
				statistics["stat_0_sd_sf"] = 1;
			}
		}
		double num = save.StrengthMax - 1.0;
		if (save.Strength > num && save.Feeling > save.FeelingMax - 1.0 && save.StrengthFood > save.StrengthMax - 1.0 && save.StrengthDrink > save.StrengthMax - 1.0)
		{
			statistics[(gint)"stat_100_all"]++;
		}
		if (IsSteamUser)
		{
			Task.Run((Func<bool>)SteamUserStats.StoreStats);
		}
	}

	public bool SavesLoad(ILPS lps)
	{
		if (lps == null)
		{
			return false;
		}
		if (string.IsNullOrWhiteSpace(lps.ToString()))
		{
			return false;
		}
		GameSave_v2 gameSave_v = new GameSave_v2(lps);
		if (gameSave_v.GameSave == null)
		{
			return false;
		}
		if (gameSave_v.GameSave.Money == 0.0 && gameSave_v.GameSave.Likability == 0.0 && gameSave_v.GameSave.Exp == 0.0 && gameSave_v.GameSave.StrengthDrink == 0.0 && gameSave_v.GameSave.StrengthFood == 0.0)
		{
			return false;
		}
		if (gameSave_v.GameSave.Exp < -1000000000.0)
		{
			gameSave_v.GameSave.Exp = 1000000.0;
			gameSave_v.Data[(gbol)"round"] = true;
			Dispatcher.Invoke(() => NoticeBox.Show("检测到经验值超过 9,223,372,036 导致算数溢出\n已经自动回正".Translate(), "数据溢出警告".Translate()));
		}
		if (gameSave_v.GameSave.Money < -1000000000.0)
		{
			gameSave_v.GameSave.Money = 100000.0;
			Dispatcher.Invoke(() => NoticeBox.Show("检测到金钱超过 9,223,372,036 导致算数溢出\n已经自动回正".Translate(), "数据溢出警告".Translate()));
		}
		if (gameSave_v.Data[(gbol)"round"])
		{
			Dispatcher.Invoke(() => NoticeBox.Show("您以前遭遇过数据溢出, 已根据游戏时长自动添加进当前数值".Translate(), "数据溢出恢复".Translate()));
			int num = gameSave_v.Statistics[(gint)"stat_total_time"] / 3600;
			if (num < 500)
			{
				gameSave_v.GameSave.Exp += num * 200;
			}
			else
			{
				double num2 = Math.Sqrt(num / 500);
				gameSave_v.GameSave.LevelMax += (int)num2;
				gameSave_v.GameSave.Exp += ((double)(num % 500) + (num2 - (double)(int)num2) * 500.0) * 200.0;
			}
			gameSave_v.GameSave.LikabilityMax += num / 10;
			gameSave_v.Data[(gbol)"round"] = false;
		}
		if (Main.State != VPet_Simulator.Core.Main.WorkingState.Nomal)
		{
			Main.WorkTimer.Dispatcher.Invoke(() => Main.WorkTimer.Visibility = Visibility.Collapsed);
			Main.State = VPet_Simulator.Core.Main.WorkingState.Nomal;
		}
		if (winWorkMenu != null)
		{
			Dispatcher.Invoke(() =>
			{
				winWorkMenu.Close();
			});
			winWorkMenu = null;
		}
		ScheduleTask?.Dispose();
		Buff?.Dispose();
		GameSavesData = gameSave_v;
		if (evaluationStatisticsInitialized)
		{
			ResetEvaluationSessionStatistics();
		}
		Core.Save = gameSave_v.GameSave;
		Buff = new Buff(this);
		ScheduleTask = new ScheduleTask(this);
		Items.Clear();
		foreach (KeyValuePair<string, ILine> item in GameSavesData.Data.Assemblage.Where((KeyValuePair<string, ILine> x) => x.Key.StartsWith("item")))
		{
			VPet_Simulator.Windows.Interface.Item itm = VPet_Simulator.Windows.Interface.Item.CreateItem(this, item.Value);
			if (itm != null)
			{
				Dispatcher.Invoke(() =>
				{
					itm.LoadSource(this);
				});
				ItemsAdd(itm);
			}
		}
		if (DateTime.Now.Month == 8 || DateTime.Now.Month == 9)
		{
			foreach (VPet_Simulator.Windows.Interface.Item item2 in Items)
			{
				if (item2.Name == "每日礼包")
				{
					if (item2.Count > 400)
					{
						item2.Count = 365;
					}
				}
				else if (item2.Count > 32)
				{
					item2.Count = 32;
				}
				else if (item2.Count <= 0)
				{
					item2.Count = 1;
				}
			}
		}
		HashCheck = HashCheck;
		GameSavesData.GameSave.Event_LevelUp += LevelUP;
		return true;
	}

	private void Handle_Steam(Main obj)
	{
		string text = " ";
		if (winMutiPlayer != null)
		{
			if (winMutiPlayer.Joinable)
			{
				text += "可加入".Translate();
			}
			SteamFriends.SetRichPresence("steam_player_group", winMutiPlayer.LobbyID.ToString("x"));
			SteamFriends.SetRichPresence("steam_player_group_size", winMutiPlayer.lb.MemberCount.ToString());
		}
		else
		{
			SteamFriends.SetRichPresence("steam_player_group_size", "0");
		}
		if (App.MainWindows.Count > 1)
		{
			if (App.MainWindows.FirstOrDefault() != this)
			{
				return;
			}
			string text2 = "";
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			int num4 = 0;
			int num5 = App.MainWindows.Count * 2 / 3;
			foreach (MainWindow mainWindow in App.MainWindows)
			{
				if (mainWindow.GameSavesData == null || mainWindow.Main == null)
				{
					continue;
				}
				text2 = text2 + mainWindow.GameSavesData.GameSave.Name + ",";
				num = ((!mainWindow.HashCheck) ? int.MinValue : (num + mainWindow.GameSavesData.GameSave.Level));
				switch (mainWindow.Main.State)
				{
				case VPet_Simulator.Core.Main.WorkingState.Work:
					num2++;
					break;
				case VPet_Simulator.Core.Main.WorkingState.Sleep:
					num3++;
					break;
				case VPet_Simulator.Core.Main.WorkingState.Nomal:
					if (mainWindow.Main.DisplayType.Name == "music")
					{
						num4++;
					}
					break;
				}
			}
			SteamFriends.SetRichPresence("usernames", text2.Trim(','));
			if (num > 0)
			{
				SteamFriends.SetRichPresence("lv", $" (lv{num}/{App.MainWindows.Count})" + text);
			}
			else
			{
				SteamFriends.SetRichPresence("lv", " " + text);
			}
			if (num2 > num5)
			{
				SteamFriends.SetRichPresence("steam_display", "#Status_MUTI_Work");
			}
			else if (num3 > num5)
			{
				SteamFriends.SetRichPresence("steam_display", "#Status_MUTI_Sleep");
			}
			else if (num4 > num5)
			{
				SteamFriends.SetRichPresence("steam_display", "#Status_MUTI_Music");
			}
			else
			{
				SteamFriends.SetRichPresence("steam_display", "#Status_MUTI_Play");
			}
			return;
		}
		if (HashCheck)
		{
			SteamFriends.SetRichPresence("lv", $" (lv{GameSavesData.GameSave.Level})" + text);
		}
		else
		{
			SteamFriends.SetRichPresence("lv", " " + text);
		}
		if (Core.Save.Mode == IGameSave.ModeType.Ill)
		{
			SteamFriends.SetRichPresence("steam_display", "#Status_Ill");
			return;
		}
		SteamFriends.SetRichPresence("mode", (Core.Save.Mode.ToString() + "ly").Translate());
		switch (obj.State)
		{
		case VPet_Simulator.Core.Main.WorkingState.Work:
			if (obj.NowWork != null)
			{
				SteamFriends.SetRichPresence("work", obj.NowWork.NameTrans);
				SteamFriends.SetRichPresence("steam_display", "#Status_Work");
			}
			return;
		case VPet_Simulator.Core.Main.WorkingState.Sleep:
			SteamFriends.SetRichPresence("steam_display", "#Status_Sleep");
			return;
		}
		if (obj.DisplayType.Name == "music")
		{
			SteamFriends.SetRichPresence("steam_display", "#Status_Music");
			return;
		}
		switch (obj.DisplayType.Type)
		{
		case GraphInfo.GraphType.Move:
			SteamFriends.SetRichPresence("idel", "乱爬".Translate());
			break;
		case GraphInfo.GraphType.Idel:
		case GraphInfo.GraphType.StateONE:
		case GraphInfo.GraphType.StateTWO:
			SteamFriends.SetRichPresence("idel", "发呆".Translate());
			break;
		default:
			SteamFriends.SetRichPresence("idel", "闲逛".Translate());
			break;
		}
		SteamFriends.SetRichPresence("steam_display", "#Status_IDLE");
	}

	public float AudioPlayingVolume()
	{
		if (!AudioPlayingVolumeOK.HasValue)
		{
			try
			{
				using MMDeviceEnumerator mMDeviceEnumerator = new MMDeviceEnumerator();
				if (mMDeviceEnumerator.HasDefaultAudioEndpoint(DataFlow.Render, Role.Console))
				{
					MMDevice defaultAudioEndpoint = mMDeviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console);
					AudioPlayingVolumeOK = true;
					return defaultAudioEndpoint.AudioMeterInformation.MasterPeakValue;
				}
				AudioPlayingVolumeOK = false;
				return -1f;
			}
			catch
			{
				AudioPlayingVolumeOK = false;
				return -1f;
			}
		}
		if (AudioPlayingVolumeOK == false)
		{
			return -1f;
		}
		try
		{
			using MMDeviceEnumerator mMDeviceEnumerator2 = new MMDeviceEnumerator();
			if (mMDeviceEnumerator2.HasDefaultAudioEndpoint(DataFlow.Render, Role.Console))
			{
				return mMDeviceEnumerator2.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console).AudioMeterInformation.MasterPeakValue;
			}
			return -1f;
		}
		catch
		{
			return -1f;
		}
	}

	private void Handle_Music(Main obj)
	{
		if (MusicTimer.Enabled || Core.Graph.FindGraphs("music", GraphInfo.AnimatType.B_Loop, Core.Save.Mode) == null || !Main.IsIdel || !((double)AudioPlayingVolume() > Set.MusicCatch))
		{
			return;
		}
		catch_MusicVolSum = 0.0;
		catch_MusicVolCount = 0;
		CurrMusicType = null;
		MusicTimer.Start();
		Task.Run(() =>
		{
			Thread.Sleep(3000);
			if (CurrMusicType.HasValue && Main.IsIdel)
			{
				GameSavesData.Statistics[(gint)"stat_music"]++;
				Main.Display(Core.Graph.FindGraph("music", GraphInfo.AnimatType.A_Start, Core.Save.Mode), Display_Music);
			}
			else
			{
				MusicTimer.Stop();
			}
		});
	}

	private void Display_Music()
	{
		if (CurrMusicType.HasValue)
		{
			if (CurrMusicType.Value)
			{
				IGraph graph = Core.Graph.FindGraph("music", GraphInfo.AnimatType.Single, Core.Save.Mode);
				if (graph == null)
				{
					graph = Core.Graph.FindGraph("music", GraphInfo.AnimatType.B_Loop, Core.Save.Mode);
				}
				Main.Display(graph, Display_Music);
			}
			else
			{
				Main.Display(Core.Graph.FindGraph("music", GraphInfo.AnimatType.B_Loop, Core.Save.Mode), Display_Music);
			}
		}
		else
		{
			Main.Display("music", GraphInfo.AnimatType.C_End, Main.DisplayToNomal);
		}
	}

	private void MusicTimer_Elapsed(object? sender, ElapsedEventArgs? e)
	{
		if (!Main.IsIdel && !(Main.DisplayType.Name == "music"))
		{
			return;
		}
		catch_MusicVolSum += AudioPlayingVolume();
		catch_MusicVolCount++;
		if (catch_MusicVolCount >= 10)
		{
			double num = catch_MusicVolSum / (double)catch_MusicVolCount;
			catch_MusicVolSum /= 4.0;
			catch_MusicVolCount /= 4;
			if (num > Set.MusicCatch)
			{
				bool? currMusicType = CurrMusicType;
				CurrMusicType = num > Set.MusicMax;
				if (currMusicType.HasValue && currMusicType != CurrMusicType)
				{
					Display_Music();
				}
				MusicTimer.Start();
			}
			else
			{
				CurrMusicType = null;
				if (Main.DisplayType.Name == "music")
				{
					Main.Display("music", GraphInfo.AnimatType.C_End, Main.DisplayToNomal);
				}
			}
		}
		else
		{
			MusicTimer.Start();
		}
	}

	public void DiagnosisUPLoad()
	{
		if (IsSteamUser && Set.DiagnosisDayEnable && Set.Diagnosis && HashCheck && LastDiagnosisTime++ >= Set.DiagnosisInterval)
		{
			LastDiagnosisTime = 0;
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append("action=data");
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder3 = stringBuilder2;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(9, 1, stringBuilder2);
			handler.AppendLiteral("&steamid=");
			handler.AppendFormatted(SteamClient.SteamId.Value);
			stringBuilder3.Append(ref handler);
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder4 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(5, 1, stringBuilder2);
			handler.AppendLiteral("&ver=");
			handler.AppendFormatted(version);
			stringBuilder4.Append(ref handler);
			stringBuilder.Append("&save=");
			stringBuilder.AppendLine(HttpUtility.UrlEncode(Core.Save.ToLine().ToString() + Set.ToString()));
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create("https://report.exlb.net/VPET/Report");
			httpWebRequest.Method = "POST";
			httpWebRequest.ContentType = "application/x-www-form-urlencoded";
			byte[] bytes = Encoding.UTF8.GetBytes(stringBuilder.ToString());
			int num = bytes.Length;
			httpWebRequest.ContentLength = num;
			using (Stream stream = httpWebRequest.GetRequestStream())
			{
				stream.Write(bytes, 0, num);
				stream.Close();
				stream.Dispose();
			}
			string text;
			using (HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse())
			{
				text = new StreamReader(httpWebResponse.GetResponseStream(), Encoding.UTF8).ReadToEnd();
				httpWebResponse.Dispose();
			}
			if (text == "IP times Max")
			{
				Set.DiagnosisDayEnable = false;
			}
		}
	}

	public void RemoveTalkBox()
	{
		if (TalkBox != null)
		{
			Main.ToolBar.MainGrid.Children.Remove(TalkBox);
			TalkBox = null;
		}
		if (TalkAPIIndex != -1)
		{
			Main.ToolBar.MainGrid.Children.Remove(TalkAPI[TalkAPIIndex].This);
		}
	}

	public void LoadTalkDIY()
	{
		RemoveTalkBox();
		if (TalkAPIIndex != -1)
		{
			Main.ToolBar.MainGrid.Children.Add(TalkAPI[TalkAPIIndex].This);
		}
	}

	public bool WorkCheck(GraphHelper.Work work)
	{
		if (HashCheck && work.IsOverLoad())
		{
			if (!Set["gameconfig"].GetBool("noAutoCal"))
			{
				MessageBoxX.Show("当前工作数据属性超模,已自动取消".Translate(), "超模工作提醒".Translate());
				return false;
			}
			if (MessageBoxX.Show("当前工作数据属性超模,是否继续工作?\n超模工作可能会导致游戏发生不可预料的错误\n超模工作不影响大部分成就解锁\n可以在设置中开启自动计算自动为工作设置合理数值".Translate(), "超模工作提醒".Translate(), MessageBoxButton.YesNo) != MessageBoxResult.Yes)
			{
				return false;
			}
			HashCheck = false;
		}
		return true;
	}

	public void GameInitialization()
	{
		Console.SetOut(new ConsoleRedirectWriter(ActivityLogs));
		Console.WriteLine($"VPet Simulator {version}");
		App.MainWindows.Add(this);
		try
		{
			if (new FileInfo(ExtensionValue.BaseDirectory + "\\Setting" + PrefixSave + ".lps").Exists)
			{
				Set = new Setting(this, File.ReadAllText(ExtensionValue.BaseDirectory + "\\Setting" + PrefixSave + ".lps"));
			}
			if (PrefixSave == "" && (Set == null || (Set != null && !Set["SingleTips"].GetBool("helloworld"))) && File.Exists(ExtensionValue.BaseDirectory + "\\Setting.bkp"))
			{
				Set = new Setting(this, File.ReadAllText(ExtensionValue.BaseDirectory + "\\Setting.bkp"));
			}
			if (Set == null)
			{
				Setting setting = (Set = new Setting(this, "Setting#VPET:|\n"));
			}
			WorkshopVerificationClient.Initialize(this);
			FrameworkElementFactory frameworkElementFactory = new FrameworkElementFactory(typeof(Border));
			frameworkElementFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(System.Windows.Controls.Control.BackgroundProperty));
			FrameworkElementFactory frameworkElementFactory2 = new FrameworkElementFactory(typeof(ContentPresenter));
			frameworkElementFactory2.SetValue(UIElement.ClipToBoundsProperty, true);
			frameworkElementFactory.AppendChild(frameworkElementFactory2);
			Template = new ControlTemplate
			{
				TargetType = typeof(Window),
				VisualTree = frameworkElementFactory
			};
			InitializeComponent();
			MGrid.Width = 500.0 * Set.ZoomLevel;
			if (Set.OpacityMain)
			{
				Opacity = Set.Opacity;
			}
			double left = 0.0;
			double top = 0.0;
			if (Set.StartRecordLast)
			{
				System.Windows.Point startRecordLastPoint = Set.StartRecordLastPoint;
				if (startRecordLastPoint.X != 0.0 || startRecordLastPoint.Y != 0.0)
				{
					left = startRecordLastPoint.X;
					top = startRecordLastPoint.Y;
				}
			}
			else
			{
				System.Windows.Point startRecordPoint = Set.StartRecordPoint;
				left = startRecordPoint.X;
				top = startRecordPoint.Y;
			}
			Left = left;
			Top = top;
			MWController = new MWController(this);
			Core.Controller = MWController;
			Task.Run(() =>
			{
				double dist;
				if ((dist = Core.Controller.GetWindowsDistanceLeft()) < 0.0)
				{
					Thread.Sleep(100);
					Dispatcher.Invoke(() => Left -= dist);
				}
				if ((dist = Core.Controller.GetWindowsDistanceRight()) < 0.0)
				{
					Thread.Sleep(100);
					Dispatcher.Invoke(() => Left += dist);
				}
				if ((dist = Core.Controller.GetWindowsDistanceUp()) < 0.0)
				{
					Thread.Sleep(100);
					Dispatcher.Invoke(() => Top -= dist);
				}
				if ((dist = Core.Controller.GetWindowsDistanceDown()) < 0.0)
				{
					Thread.Sleep(100);
					Dispatcher.Invoke(() => Top += dist);
				}
			});
			if (Set.TopMost)
			{
				Topmost = true;
			}
			if (!new DirectoryInfo(ModPath + "\\0000_core\\pet\\vup").Exists)
			{
				MessageBoxX.Show("缺少模组Core,无法启动桌宠\nMissing module Core, can't start up", "启动错误 boot error", Panuon.WPF.UI.MessageBoxIcon.Error);
				Close();
			}
		}
		catch (Exception ex)
		{
			MessageBoxX.Show("游戏发生错误,可能是".Translate() + (string.IsNullOrWhiteSpace(CoreMOD.NowLoading) ? "游戏或者MOD".Translate() : ("MOD(" + CoreMOD.NowLoading + ")")) + "导致的\n如有可能请发送 错误信息截图和引发错误之前的操作 给开发者:service@exlb.net\n感谢您对游戏开发的支持\n".Translate() + ex.ToString(), "游戏致命性错误".Translate() + " " + "启动错误".Translate(), Panuon.WPF.UI.MessageBoxIcon.Error);
			Close();
		}
	}

	public MainWindow(string? prefixsave, MainWindow? basemw = null)
	{
		MainWindow mainWindow = this;
		PrefixSave = prefixsave ?? "";
		if (prefixsave != string.Empty && !PrefixSave.StartsWith("-"))
		{
			PrefixSave = "-" + prefixsave;
		}
		IsSteamUser = App.MainWindows[0].IsSteamUser;
		Args = new LPS_D();
		string[] args = App.Args;
		foreach (string lpsLine in args)
		{
			Args.Add(new Line(lpsLine));
		}
		_dwmEnabled = Win32.Dwmapi.DwmIsCompositionEnabled();
		_hwnd = new WindowInteropHelper(this).EnsureHandle();
		GameInitialization();
		if (basemw != null)
		{
			Set["workshop"] = basemw.Set["workshop"];
			Set.Resolution = basemw.Set.Resolution;
		}
		List<(long, long, DirectoryInfo)> Path = new List<(long, long, DirectoryInfo)>();
		Path.AddRange(from directory in new DirectoryInfo(ModPath).EnumerateDirectories()
			select (-2L, -2L, directory: directory));
		foreach (ISub item in Set["workshop"])
		{
			Path.Add(GetWorkshopModPath(item));
		}
		Task.Run(() => mainWindow.GameLoad(Path));
	}

	public async Task GameLoad(List<(long, long, DirectoryInfo)> Path)
	{
		Path = (from @group in Path.GroupBy(((long, long, DirectoryInfo) x) => x.Item3.FullName, StringComparer.OrdinalIgnoreCase)
			select @group.First()).ToList();
		MODPath = Path.Select(((long, long, DirectoryInfo) x) => x.Item3).ToList();
		await Dispatcher.InvokeAsync(() =>
		{
			LoadingText.Content = "Loading MOD";
		});
		List<string> blockedWorkshopMods = new List<string>();
		bool workshopVerificationAvailable = true;
		foreach (var item6 in Path)
		{
			var (sItemID, sAuthorID, di) = item6;
			if (!File.Exists(di.FullName + "\\info.lps"))
			{
				continue;
			}
			await Dispatcher.InvokeAsync(() =>
			{
				LoadingText.Content = "Loading MOD: " + di.Name;
			});
			if (((sItemID > 0 && sAuthorID > 0 && IsSteamUser) & workshopVerificationAvailable) && SteamClient.IsValid && SteamClient.IsLoggedOn && WorkshopVerificationClient.HasCodePlugin(di))
			{
				string modName = WorkshopVerificationClient.GetModDisplayName(di);
				try
				{
					string verificationErrorMessage = WorkshopVerificationClient.GetVerificationErrorMessage(await WorkshopVerificationClient.VerifyAsync(di, sItemID, sAuthorID, version));
					if (verificationErrorMessage != null)
					{
						blockedWorkshopMods.Add(modName + ": " + verificationErrorMessage);
						continue;
					}
				}
				catch (Exception ex) when ((ex is HttpRequestException || ex is OperationCanceledException || ex is InvalidDataException) ? true : false)
				{
					workshopVerificationAvailable = false;
					Trace.TraceWarning("Workshop verification unavailable; skipping verification for this load: " + ex.Message);
				}
				catch (Exception ex2)
				{
					blockedWorkshopMods.Add(modName + ": " + "无法完成创意工坊校验：{0}".Translate(ex2.Message));
					continue;
				}
			}
			CoreMODs.Add(new CoreMOD(di, this, sItemID, sAuthorID));
		}
		CoreMOD.NowLoading = null;
		if (blockedWorkshopMods.Count > 0)
		{
			await Dispatcher.InvokeAsync(() => MessageBoxX.Show("以下创意工坊 MOD 未通过完整性或风险验证，已阻止加载：\n{0}".Translate(string.Join("\n", blockedWorkshopMods)), "创意工坊 MOD 验证失败".Translate(), MessageBoxButton.OK, Panuon.WPF.UI.MessageBoxIcon.Warning));
		}
		if (App.MainWindows.Count == 1 && Set.LastCacheDate < CoreMODs.Max((CoreMOD x) => x.CacheDate))
		{
			Set.LastCacheDate = DateTime.Now;
			if (Directory.Exists(GraphCore.CachePath))
			{
				Directory.Delete(GraphCore.CachePath, recursive: true);
				Directory.CreateDirectory(GraphCore.CachePath);
			}
		}
		await Dispatcher.InvokeAsync(() =>
		{
			MessageBoxXSettings.Setting.OKButtonContent = "好的".Translate();
			MessageBoxXSettings.Setting.CancelButtonContent = "取消".Translate();
			MessageBoxXSettings.Setting.YesButtonContent = "是".Translate();
			MessageBoxXSettings.Setting.NoButtonContent = "否".Translate();
			PendingBoxSettings.Setting.CancelButtonContent = "取消".Translate();
			LoadingText.Content = "尝试加载游戏MOD".Translate();
		});
		if (Set.PetGraph == "默认虚拟桌宠")
		{
			Set.PetGraph = "vup";
		}
		PetLoader petloader = Pets.Find((PetLoader x) => x.Name == Set.PetGraph);
		if (petloader == null)
		{
			petloader = Pets[0];
		}
		string[] tag = petloader.Config.Data.GetString("tag", "all").Split(',');
		LowDrinkText.RemoveAll((LowText x) => !x.FindTag(tag));
		LowFoodText.RemoveAll((LowText x) => !x.FindTag(tag));
		ClickTexts.RemoveAll((ClickText x) => !x.FindTag(tag));
		SelectTexts.RemoveAll((SelectText x) => !x.FindTag(tag));
		await Dispatcher.InvokeAsync(() => LoadingText.Content = "尝试加载动画和生成缓存\n该步骤可能会耗时比较长\n请耐心等待".Translate());
		Core.Save = GameSavesData.GameSave;
		Core.Graph = petloader.Graph(Set.Resolution, Dispatcher);
		Main = await Dispatcher.InvokeAsync(() => new Main(Core));
		Main.Load_0_BaseConsole();
		Main.Load_2_TouchEvent();
		Main.Load_2_WaitGraph((int c) =>
		{
			Dispatcher.Invoke(() => LoadingText.Content = "尝试加载动画和生成缓存\n该步骤可能会耗时比较长\n请耐心等待".Translate() + $"\n  {c} / {petloader.GraphCount}");
		}).Wait();
		await Dispatcher.InvokeAsync(() =>
		{
			LoadingText.Content = "尝试加载游戏存档".Translate();
		});
		if (File.Exists(ExtensionValue.BaseDirectory + "\\Save.lps"))
		{
			try
			{
				if (!SavesLoad(new LpsDocument(File.ReadAllText(ExtensionValue.BaseDirectory + "\\Save.lps"))))
				{
					LoadLatestSave(petloader.PetName);
				}
			}
			catch (Exception ex3)
			{
				MessageBoxX.Show("存档损毁,无法加载该存档\n可能是数据溢出/超模导致的\n" + ex3.Message, "存档损毁".Translate());
				LoadLatestSave(petloader.PetName);
			}
		}
		else
		{
			LoadLatestSave(petloader.PetName);
		}
		if (!Set["gameconfig"].GetBool("noAutoCal"))
		{
			foreach (SelectText selectText in SelectTexts)
			{
				selectText.Exp = Math.Max(Math.Min(selectText.Exp, 1000), -1000);
				selectText.Feeling = Math.Max(Math.Min(selectText.Feeling, 100.0), -100.0);
				selectText.Health = Math.Max(Math.Min(selectText.Health, 100.0), -100.0);
				selectText.Likability = Math.Max(Math.Min(selectText.Likability, 50.0), -50.0);
				selectText.Money = Math.Max(Math.Min(selectText.Money, 1000.0), -1000.0);
				selectText.Strength = Math.Max(Math.Min(selectText.Strength, 1000.0), -1000.0);
				selectText.StrengthDrink = Math.Max(Math.Min(selectText.StrengthDrink, 1000.0), -1000.0);
				selectText.StrengthFood = Math.Max(Math.Min(selectText.StrengthFood, 1000.0), -1000.0);
			}
			foreach (ClickText clickText2 in ClickTexts)
			{
				clickText2.Exp = Math.Max(Math.Min(clickText2.Exp, 1000), -1000);
				clickText2.Feeling = Math.Max(Math.Min(clickText2.Feeling, 1000.0), -1000.0);
				clickText2.Health = Math.Max(Math.Min(clickText2.Health, 100.0), -100.0);
				clickText2.Likability = Math.Max(Math.Min(clickText2.Likability, 50.0), -50.0);
				clickText2.Money = Math.Max(Math.Min(clickText2.Money, 1000.0), -1000.0);
				clickText2.Strength = Math.Max(Math.Min(clickText2.Strength, 1000.0), -1000.0);
				clickText2.StrengthDrink = Math.Max(Math.Min(clickText2.StrengthDrink, 1000.0), -1000.0);
				clickText2.StrengthFood = Math.Max(Math.Min(clickText2.StrengthFood, 1000.0), -1000.0);
			}
		}
		if (GameSavesData.Data.FindLine("birthday") == null)
		{
			FileInfo fileInfo = new FileInfo(ExtensionValue.BaseDirectory + "\\Setting" + PrefixSave + ".lps");
			if (fileInfo.Exists)
			{
				GameSavesData[(gdat)"birthday"] = fileInfo.CreationTime.Date;
			}
			else
			{
				GameSavesData[(gdat)"birthday"] = DateTime.Now.Date;
			}
		}
		if (string.IsNullOrEmpty(GameSavesData.GameSave.HostName))
		{
			if (IsSteamUser)
			{
				GameSavesData.GameSave.HostName = SteamClient.Name;
			}
			else
			{
				GameSavesData.GameSave.HostName = Environment.UserName;
			}
		}
		AutoSaveTimer.Elapsed += AutoSaveTimer_Elapsed;
		if (GameSavesData.Statistics[(gdbe)"stat_bb_food"] < 0.0 || GameSavesData.Statistics[(gdbe)"stat_bb_drink"] < 0.0 || GameSavesData.Statistics[(gdbe)"stat_bb_drug"] < 0.0 || GameSavesData.Statistics[(gdbe)"stat_bb_snack"] < 0.0 || GameSavesData.Statistics[(gdbe)"stat_bb_functional"] < 0.0 || GameSavesData.Statistics[(gdbe)"stat_bb_meal"] < 0.0 || GameSavesData.Statistics[(gdbe)"stat_bb_gift"] < 0.0)
		{
			HashCheck = false;
		}
		if (Set.AutoSaveInterval > 0)
		{
			AutoSaveTimer.Interval = Set.AutoSaveInterval * 60000;
			AutoSaveTimer.Start();
		}
		ClickTexts.Add(new ClickText("你知道吗? 鼠标右键可以打开菜单栏"));
		ClickTexts.Add(new ClickText("你知道吗? 你可以在设置里面修改游戏的缩放比例"));
		ClickTexts.Add(new ClickText("想要宠物不乱动? 设置里可以设置智能移动或者关闭移动"));
		ClickTexts.Add(new ClickText("这游戏开发这么慢,都怪画师太咕了"));
		ClickTexts.Add(new ClickText("长按脑袋拖动桌宠到你喜欢的任意位置"));
		await Dispatcher.InvokeAsync(() =>
		{
			LoadingText.Content = "尝试加载Steam内容".Translate();
		});
		if (IsSteamUser)
		{
			ClickTexts.Add(new ClickText("关注 {0} 谢谢喵")
			{
				TranslateText = "关注 {0} 谢谢喵".Translate(SteamClient.Name)
			});
			GameSavesData.Statistics.StatisticChanged += Statistics_StatisticChanged;
			SteamFriends.SetRichPresence("username", Core.Save.Name);
			SteamFriends.SetRichPresence("mode", (Core.Save.Mode.ToString() + "ly").Translate());
			SteamFriends.SetRichPresence("steam_display", "#Status_IDLE");
			SteamFriends.SetRichPresence("idel", "闲逛".Translate());
			if (HashCheck)
			{
				SteamFriends.SetRichPresence("lv", $" (lv{GameSavesData.GameSave.Level})");
			}
			else
			{
				SteamFriends.SetRichPresence("lv", " ");
			}
		}
		else
		{
			ClickTexts.Add(new ClickText("关注 {0} 谢谢喵")
			{
				TranslateText = "关注 {0} 谢谢喵".Translate(Environment.UserName)
			});
		}
		MusicTimer = new System.Timers.Timer(200.0)
		{
			AutoReset = false
		};
		MusicTimer.Elapsed += MusicTimer_Elapsed;
		await Dispatcher.InvokeAsync(() => LoadingText.Content = "尝试启动桌宠".Translate());
		Main.NoFunctionMOD = Set.CalFunState;
		Main.Load_3_BindingTimer();
		Main.Load_4_Start();
		await Dispatcher.InvokeAsync(() =>
		{
			Main.Resources = System.Windows.Application.Current.Resources;
			if (Main.MsgBar != null)
			{
				Main.MsgBar.This.Resources = System.Windows.Application.Current.Resources;
			}
			if (Main.ToolBar != null)
			{
				Main.ToolBar.Resources = System.Windows.Application.Current.Resources;
			}
			Main.ToolBar?.LoadClean();
			Main.WorkList(out List<GraphHelper.Work> ws, out List<GraphHelper.Work> ss, out List<GraphHelper.Work> ps);
			if (ws.Count == 0)
			{
				Main.ToolBar.MenuWork.Visibility = Visibility.Collapsed;
			}
			else
			{
				Main.ToolBar.MenuWork.MouseDoubleClick += (object x, MouseButtonEventArgs y) =>
				{
					Main.ToolBar.Visibility = Visibility.Collapsed;
					ShowWorkMenu(GraphHelper.Work.WorkType.Work);
				};
				Main.ToolBar.MenuWork.Click += (object x, RoutedEventArgs y) =>
				{
					Main.ToolBar.Visibility = Visibility.Collapsed;
					if (Main.ToolBar.MenuWork.Items.Count == 0)
					{
						ShowWorkMenu(GraphHelper.Work.WorkType.Work);
					}
				};
			}
			if (ss.Count == 0)
			{
				Main.ToolBar.MenuStudy.Visibility = Visibility.Collapsed;
			}
			else
			{
				Main.ToolBar.MenuStudy.MouseDoubleClick += (object x, MouseButtonEventArgs y) =>
				{
					Main.ToolBar.Visibility = Visibility.Collapsed;
					ShowWorkMenu(GraphHelper.Work.WorkType.Study);
				};
				Main.ToolBar.MenuStudy.Click += (object x, RoutedEventArgs y) =>
				{
					Main.ToolBar.Visibility = Visibility.Collapsed;
					if (Main.ToolBar.MenuStudy.Items.Count == 0)
					{
						ShowWorkMenu(GraphHelper.Work.WorkType.Study);
					}
				};
			}
			if (ps.Count == 0)
			{
				Main.ToolBar.MenuPlay.Visibility = Visibility.Collapsed;
			}
			else
			{
				Main.ToolBar.MenuPlay.MouseDoubleClick += (object x, MouseButtonEventArgs y) =>
				{
					Main.ToolBar.Visibility = Visibility.Collapsed;
					ShowWorkMenu(GraphHelper.Work.WorkType.Play);
				};
				Main.ToolBar.MenuPlay.Click += (object x, RoutedEventArgs y) =>
				{
					Main.ToolBar.Visibility = Visibility.Collapsed;
					if (Main.ToolBar.MenuPlay.Items.Count == 0)
					{
						ShowWorkMenu(GraphHelper.Work.WorkType.Play);
					}
				};
			}
			WorkStarMenu = new System.Windows.Controls.MenuItem
			{
				Header = "收藏".Translate(),
				HorizontalContentAlignment = System.Windows.HorizontalAlignment.Center
			};
			foreach (GraphHelper.Work w in WorkStar())
			{
				System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem
				{
					Header = w.NameTrans
				};
				menuItem.Click += (object s, RoutedEventArgs e) =>
				{
					Main.ToolBar.StartWork(w.Double(Set["workmenu"].GetInt("double_" + w.Name, 1)));
				};
				WorkStarMenu.Items.Add(menuItem);
			}
			Main.ToolBar.MenuInteract.Items.Add(WorkStarMenu);
			LoadTheme(Set.Theme);
			LoadFont(Set.Font);
			LoadingText.Content = "正在加载游戏\n该步骤可能会耗时比较长\n请耐心等待".Translate();
			if (!Set["gameconfig"].GetBool("noAutoCal"))
			{
				foreach (GraphHelper.Work work in Core.Graph.GraphConfig.Works)
				{
					if (work.LevelLimit > 200)
					{
						work.LevelLimit = 200;
					}
					work.FixOverLoad();
				}
			}
			foreach (ScheduleTask.PackageFull item7 in SchedulePackage)
			{
				item7.FixOverLoad();
			}
			System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem
			{
				Header = "MOD管理".Translate(),
				HorizontalContentAlignment = System.Windows.HorizontalAlignment.Center
			};
			menuItem2.Click += (object x, RoutedEventArgs y) =>
			{
				Main.ToolBar.Visibility = Visibility.Collapsed;
				winSetting.MainTab.SelectedIndex = 5;
				winSetting.Show();
			};
			Main.FunctionSpendHandle += lowStrength;
			if (Main.WorkTimer != null)
			{
				Main.WorkTimer.E_FinishWork += WorkTimer_E_FinishWork;
			}
			Main.ToolBar.MenuMODConfig.Items.Add(menuItem2);
			foreach (MainPlugin plugin in Plugins)
			{
				try
				{
					plugin.LoadPlugin();
				}
				catch (Exception ex4)
				{
					NoticeBox.Show("由于插件引起的游戏启动错误".Translate() + "\n" + ex4.ToString(), "由于插件引起的游戏启动错误".Translate() + "-" + plugin.PluginName);
				}
			}
			Foods.ForEach((Food food2) =>
			{
				food2.LoadImageSource(this);
			});
			if (!Set["gameconfig"].GetBool("noAutoCal"))
			{
				foreach (Food food2 in Foods)
				{
					if (food2.IsOverLoad())
					{
						food2.Price = Math.Max((int)food2.RealPrice, 1);
						food2.isoverload = false;
					}
				}
			}
			Photos.ForEach((Photo photo) =>
			{
				photo.LoadUserInfo(this);
			});
			if (Set.PetGraph == "vup")
			{
				if (!Items.Any((VPet_Simulator.Windows.Interface.Item x) => x.Name == "L徽章"))
				{
					VPet_Simulator.Windows.Interface.Item item = new VPet_Simulator.Windows.Interface.Item
					{
						Name = "L徽章",
						Desc = "我有异议! 证物档案 - L徽章 - 出示!\n请勿在法庭当证据出示".Translate(),
						ItemType = "Item",
						Price = 100.0,
						IsSingle = true,
						CanUse = false
					};
					item.LoadSource(this);
					ItemsAdd(item);
				}
				if (!Items.Any((VPet_Simulator.Windows.Interface.Item x) => x.Name == "逗猫棒"))
				{
					VPet_Simulator.Windows.Interface.Item item2 = new VPet_Simulator.Windows.Interface.Item
					{
						Name = "逗猫棒",
						Desc = "钓竿式逗猫棒. 一般挂的是鼠鼠,毛球,W等。这款挂的是珠颈斑鸠呢。\n谁说逗猫棒就不能逗人?".Translate(),
						ItemType = "Toy",
						Price = 100.0,
						IsSingle = true,
						Data = "meow"
					};
					item2.LoadSource(this);
					ItemsAdd(item2);
				}
				if (!Items.Any((VPet_Simulator.Windows.Interface.Item x) => x.Name == "泡泡枪"))
				{
					VPet_Simulator.Windows.Interface.Item item3 = new VPet_Simulator.Windows.Interface.Item
					{
						Name = "泡泡枪",
						Desc = "粉白色带蝴蝶结装饰的泡泡枪, 没见到加肥皂水的地方, 莫非是高科技?\n对小朋友来说有点幼稚，但是对萝莉丝来说刚刚好".Translate(),
						ItemType = "Toy",
						Price = 100.0,
						IsSingle = true,
						Data = "bubbles"
					};
					item3.LoadSource(this);
					ItemsAdd(item3);
				}
				if (!Items.Any((VPet_Simulator.Windows.Interface.Item x) => x.Name == "球拍"))
				{
					VPet_Simulator.Windows.Interface.Item item4 = new VPet_Simulator.Windows.Interface.Item
					{
						Name = "球拍",
						Desc = "老板牌的最新款碳纤维球拍. 内置辅助动力, 让您可以轻松用出\"零式发球\"\"天衣无缝\"等球技\n你刚刚说了，网球?".Translate(),
						ItemType = "Toy",
						Price = 100.0,
						IsSingle = true,
						Data = "tennis"
					};
					item4.LoadSource(this);
					ItemsAdd(item4);
				}
				if (!Items.Any((VPet_Simulator.Windows.Interface.Item x) => x.Name == "指南针"))
				{
					VPet_Simulator.Windows.Interface.Item item5 = new VPet_Simulator.Windows.Interface.Item
					{
						Name = "指南针",
						Desc = "指?针, 指针已经扭曲了, 实在看不懂在指哪边, 而且时不时还会乱晃, 有点吓人\n我亲爱的达瓦里氏,这玩意怎么在乱晃啊".Translate(),
						ItemType = "Tool",
						Price = 100.0,
						IsSingle = true
					};
					item5.LoadSource(this);
					ItemsAdd(item5);
				}
			}
			everydaygift();
			Main.TimeHandle += Handle_Music;
			if (IsSteamUser)
			{
				Main.TimeHandle += Handle_Steam;
			}
			Main.TimeHandle += (Main x) =>
			{
				DiagnosisUPLoad();
			};
			TextBlock tlv = Main.ToolBar.Tlv;
			Main.ToolBar.gdPanel.Children.Remove(tlv);
			StackPanel stackPanel = new StackPanel();
			Grid.SetColumnSpan(stackPanel, 3);
			stackPanel.Orientation = System.Windows.Controls.Orientation.Horizontal;
			stackPanel.Children.Add(tlv);
			tlvplus = new TextBlock();
			tlvplus.Margin = new Thickness(1.0);
			tlvplus.VerticalAlignment = VerticalAlignment.Bottom;
			tlvplus.FontSize = 18.0;
			tlvplus.Foreground = Function.ResourcesBrush(Function.BrushType.PrimaryText);
			stackPanel.Children.Add(tlvplus);
			Main.ToolBar.gdPanel.Children.Add(stackPanel);
			Main.TimeUIHandle += MWUIHandle;
			Main.ToolBar.EventMenuPanelShow += () =>
			{
				MWUIHandle(Main);
			};
			string text = Set["CGPT"][(gstr)"type"];
			if (!(text == "DIY"))
			{
				if (text == "LB")
				{
					TalkBox = new TalkSelect(this);
					Main.ToolBar.MainGrid.Children.Add(TalkBox);
				}
			}
			else
			{
				TalkAPIIndex = TalkAPI.FindIndex((ITalkAPI x) => x.APIName == Set["CGPT"][(gstr)"DIY"]);
				LoadTalkDIY();
			}
			winSetting = new winGameSetting(this);
			winBetterBuy = new winBetterBuy(this);
			Main.DefaultClickAction = () =>
			{
				if (new TimeSpan(DateTime.Now.Ticks - lastclicktime).TotalSeconds > 20.0)
				{
					lastclicktime = DateTime.Now.Ticks;
					ClickText clickText = GetClickText();
					if (clickText != null)
					{
						if (clickText.Exp != 0)
						{
							if (clickText.Exp > 0)
							{
								GameSavesData.Statistics[(gint)"stat_say_exp_p"]++;
							}
							else
							{
								GameSavesData.Statistics[(gint)"stat_say_exp_d"]++;
							}
						}
						if (clickText.Likability != 0.0)
						{
							if (clickText.Likability > 0.0)
							{
								GameSavesData.Statistics[(gint)"stat_say_like_p"]++;
							}
							else
							{
								GameSavesData.Statistics[(gint)"stat_say_like_d"]++;
							}
						}
						if (clickText.Money != 0.0)
						{
							if (clickText.Money > 0.0)
							{
								GameSavesData.Statistics[(gint)"stat_say_money_p"]++;
							}
							else
							{
								GameSavesData.Statistics[(gint)"stat_say_money_d"]++;
							}
						}
						Main.Core.Save.EatFood(clickText);
						Main.Core.Save.Money += clickText.Money;
						Main.SayRnd(clickText.TranslateTextConvert(Main), force: false, clickText.FoodToDescription());
					}
				}
			};
			Main.PlayVoiceVolume = Set.VoiceVolume;
			Main.FunctionSpendHandle += StatisticsCalHandle;
			InitializeEvaluationStatistics();
			DisplayGrid.Child = Main;
			Task.Run(async () =>
			{
				while (!Main.IsWorking)
				{
					Thread.Sleep(100);
				}
				await Dispatcher.InvokeAsync((Func<Task>)(async () =>
				{
					while (LoadingText.Visibility != Visibility.Collapsed)
					{
						LoadingText.Visibility = Visibility.Collapsed;
						await Task.Delay(1000);
					}
				}));
			});
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Setting, "退出桌宠".Translate(), () =>
			{
				Main.ToolBar.Visibility = Visibility.Collapsed;
				Close();
			});
			if (Set.DeBug)
			{
				Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Setting, "开发控制台".Translate(), () =>
				{
					Main.ToolBar.Visibility = Visibility.Collapsed;
					new winConsole(this).Show();
				});
			}
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Setting, "照片图库".Translate(), () =>
			{
				ShowGallery();
			});
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Setting, "操作教程".Translate(), () =>
			{
				if (LocalizeCore.CurrentCulture == "zh-Hans")
				{
					ExtensionFunction.StartURL("https://wiki.exlb.net/vpet/tutorial");
				}
				else if (LocalizeCore.CurrentCulture == "zh-Hant")
				{
					ExtensionFunction.StartURL("https://wiki.exlb.net/zh-hant/vpet/tutorial");
				}
				else
				{
					ExtensionFunction.StartURL("https://wiki.exlb.net/en/vpet/tutorial");
				}
			});
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Setting, "反馈中心".Translate(), () =>
			{
				Main.ToolBar.Visibility = Visibility.Collapsed;
				new winReport(this).Show();
			});
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Setting, "设置面板".Translate(), () =>
			{
				Main.ToolBar.Visibility = Visibility.Collapsed;
				winSetting.Show();
				winSetting.Activate();
			});
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Feed, "吃饭".Translate(), () =>
			{
				winBetterBuy.Show(Food.FoodType.Meal);
			});
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Feed, "喝水".Translate(), () =>
			{
				winBetterBuy.Show(Food.FoodType.Drink);
			});
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Feed, "收藏".Translate(), () =>
			{
				winBetterBuy.Show(Food.FoodType.Star);
			});
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Feed, "药品".Translate(), () =>
			{
				winBetterBuy.Show(Food.FoodType.Drug);
			});
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Feed, "礼品".Translate(), () =>
			{
				winBetterBuy.Show(Food.FoodType.Gift);
			});
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Feed, "背包".Translate(), () =>
			{
				if (winInventory != null && !winInventory.IsClosed)
				{
					winInventory.Show();
				}
				else
				{
					winInventory = new winInventory(this);
					winInventory.Show();
				}
			});
			Main.SetMoveMode(Set.AllowMove, Set.SmartMove, Set.SmartMoveInterval * 1000);
			Main.SetLogicInterval((int)(Set.LogicInterval * 1000.0));
			if (Set.MessageBarOutside)
			{
				Main.MsgBar?.SetPlaceOUT();
			}
			Main.WorkCheck = WorkCheck;
			notifyIcon = new NotifyIcon();
			notifyIcon.Text = "虚拟桌宠模拟器".Translate() + PrefixSave;
			if (Set.PetHelper)
			{
				LoadPetHelper();
			}
			ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
			contextMenuStrip.Opening += (object? x, CancelEventArgs y) =>
			{
				if (GameSavesData.Statistics != null)
				{
					GameSavesData.Statistics[(gint)"stat_menu_pop"]++;
				}
			};
			ToolStripMenuItem value = new ToolStripMenuItem("鼠标穿透".Translate(), null, (object? x, EventArgs y) =>
			{
				SetTransparentHitThrough();
			})
			{
				Name = "NotifyIcon_HitThrough",
				Checked = HitThrough
			};
			contextMenuStrip.Items.Add(value);
			ToolStripMenuItem value2 = new ToolStripMenuItem("置于顶层".Translate(), null, (object? x, EventArgs y) =>
			{
				Topmost = ((ToolStripMenuItem)x).Checked;
			})
			{
				Name = "NotifyIcon_TopMost",
				CheckOnClick = true,
				Checked = Topmost
			};
			contextMenuStrip.Items.Add(value2);
			contextMenuStrip.Items.Add(new ToolStripMenuItem("操作教程".Translate(), null, (object? x, EventArgs y) =>
			{
				if (LocalizeCore.CurrentCulture == "zh-Hans")
				{
					ExtensionFunction.StartURL("https://wiki.exlb.net/vpet/tutorial");
				}
				else if (LocalizeCore.CurrentCulture == "zh-Hant")
				{
					ExtensionFunction.StartURL("https://wiki.exlb.net/zh-hant/vpet/tutorial");
				}
				else
				{
					ExtensionFunction.StartURL("https://wiki.exlb.net/en/vpet/tutorial");
				}
			}));
			contextMenuStrip.Items.Add(new ToolStripMenuItem("重置位置与状态".Translate(), null, (object? x, EventArgs y) =>
			{
				Main.CleanState();
				Main.DisplayToNomal();
				Left = (SystemParameters.PrimaryScreenWidth - Width) / 2.0;
				Top = (SystemParameters.PrimaryScreenHeight - Height) / 2.0;
			}));
			contextMenuStrip.Items.Add(new ToolStripMenuItem("反馈中心".Translate(), null, (object? x, EventArgs y) =>
			{
				new winReport(this).Show();
			}));
			if (Set.DeBug)
			{
				contextMenuStrip.Items.Add(new ToolStripMenuItem("开发控制台".Translate(), null, (object? x, EventArgs y) =>
				{
					new winConsole(this).Show();
				}));
			}
			contextMenuStrip.Items.Add(new ToolStripMenuItem("设置面板".Translate(), null, (object? x, EventArgs y) =>
			{
				winSetting.Show();
			}));
			contextMenuStrip.Items.Add(new ToolStripMenuItem("重启桌宠".Translate(), null, (object? x, EventArgs y) =>
			{
				Restart();
			}));
			contextMenuStrip.Items.Add(new ToolStripMenuItem("退出桌宠".Translate(), null, (object? x, EventArgs y) =>
			{
				Close();
			}));
			LoadDIY();
			notifyIcon.ContextMenuStrip = contextMenuStrip;
			notifyIcon.Icon = new Icon(System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/vpeticon.ico")).Stream);
			notifyIcon.Visible = true;
			notifyIcon.BalloonTipClicked += (object? a, EventArgs b) =>
			{
				winSetting.Show();
			};
			if (Set.StartUPBoot && !Set["v"][(gbol)"newverstartup"])
			{
				try
				{
					winSetting.GenStartUP();
					Set["v"][(gbol)"newverstartup"] = true;
				}
				catch
				{
				}
			}
			GameSavesData.Statistics[(gint)"stat_open_times"]++;
			Main.MoveTimer.Elapsed += MoveTimer_Elapsed;
			Main.SayProcess.Add(Main_OnSay);
			Main.Event_TouchHead += Main_Event_TouchHead;
			Main.Event_TouchBody += Main_Event_TouchBody;
			HashCheck = HashCheck;
			if (Core.Graph.GraphConfig.Data.ContainsLine("pinch"))
			{
				ILine line = Core.Graph.GraphConfig.Data["pinch"];
				Main.Core.TouchEvent.Insert(0, new TouchArea(new System.Windows.Point(line[(gdbe)"px"], line[(gdbe)"py"]), new System.Windows.Size(line[(gdbe)"sw"], line[(gdbe)"sh"]), DisplayPinch, isPress: true));
			}
			if (Set.HitThrough)
			{
				if (!Set["v"][(gbol)"HitThrough"])
				{
					Set["v"][(gbol)"HitThrough"] = true;
					Set.HitThrough = false;
				}
				else
				{
					SetTransparentHitThrough();
				}
			}
			if (Set["SingleTips"].GetDateTime("tutorial") <= new DateTime(2023, 10, 20) && App.MainWindows.Count == 1)
			{
				Set["SingleTips"].SetDateTime("tutorial", DateTime.Now);
				if (LocalizeCore.CurrentCulture == "zh-Hans")
				{
					ExtensionFunction.StartURL("https://wiki.exlb.net/vpet/tutorial");
				}
				else if (LocalizeCore.CurrentCulture == "zh-Hant")
				{
					ExtensionFunction.StartURL("https://wiki.exlb.net/zh-hant/vpet/tutorial");
				}
				else
				{
					ExtensionFunction.StartURL("https://wiki.exlb.net/en/vpet/tutorial");
				}
			}
			if (!Set["SingleTips"].GetBool("helloworld"))
			{
				Task.Run(() =>
				{
					Thread.Sleep(2000);
					Set["SingleTips"].SetBool("helloworld", value: true);
					NoticeBox.Show("欢迎使用虚拟桌宠模拟器!\n如果遇到桌宠爬不见了,可以在我这里设置居中或退出桌宠".Translate(), "你好".Translate() + (IsSteamUser ? SteamClient.Name : Environment.UserName), Panuon.WPF.UI.MessageBoxIcon.Info, canClose: true, 5000);
				});
			}
			if (Set["v"][(gint)"rank"] != DateTime.Now.Year)
			{
				Statistics statistics = GameSavesData.Statistics;
				if (statistics != null && statistics[(gint)"stat_total_time"] > 3600)
				{
					Task.Run(() =>
					{
						Thread.Sleep(Function.Rnd.Next(200000, 400000));
						Set["v"][(gint)"rank"] = DateTime.Now.Year;
						System.Windows.Controls.Button msgcontent = Dispatcher.Invoke(() =>
						{
							System.Windows.Controls.Button button = new System.Windows.Controls.Button();
							button.Content = "点击前往查看".Translate();
							button.FontSize = 20.0;
							button.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
							button.Background = Function.ResourcesBrush(Function.BrushType.PrimaryDark);
							button.Foreground = Function.ResourcesBrush(Function.BrushType.PrimaryText);
							button.Click += (object x, RoutedEventArgs y) =>
							{
								winCharacterPanel winCharacterPanel2 = new winCharacterPanel(this);
								winCharacterPanel2.MainTab.SelectedIndex = 1;
								winCharacterPanel2.Show();
								Main.MsgBar?.ForceClose();
							};
							return button;
						});
						Main.Say("哼哼~主人，我的考试成绩出炉了哦，快来和我一起看我的成绩单喵".Translate(), msgcontent, "shining");
					});
				}
			}
			if (GameSavesData.Data.FindLine("HostBDay") == null)
			{
				Task.Run(() =>
				{
					Thread.Sleep(Function.Rnd.Next(100000, 200000));
					System.Windows.Controls.Button msgcontent = Dispatcher.Invoke(() =>
					{
						System.Windows.Controls.Button button = new System.Windows.Controls.Button();
						button.Content = "设置".Translate();
						button.FontSize = 20.0;
						button.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
						button.Background = Function.ResourcesBrush(Function.BrushType.PrimaryDark);
						button.Foreground = Function.ResourcesBrush(Function.BrushType.PrimaryText);
						button.Click += (object x, RoutedEventArgs y) =>
						{
							ShowSetting(2);
						};
						return button;
					});
					Main.Say("不要忘记设置生日时间哦 {0}，我会偷偷给你准备礼物的。".Translate(GameSavesData.GameSave.HostName), msgcontent, "shining");
				});
			}
			else
			{
				DateTime dateTime = GameSavesData.GetDateTime("HostBDay");
				if (DateTime.Now.Month == dateTime.Month && DateTime.Now.Day == dateTime.Day)
				{
					Task.Run(() =>
					{
						Thread.Sleep(Function.Rnd.Next(100000, 200000));
						HostBDay();
					});
				}
			}
			Food food = new Food
			{
				Name = "生日蛋糕",
				Likability = 5.0,
				Exp = 1000,
				Feeling = 100.0,
				StrengthDrink = Core.Save.StrengthMax,
				StrengthFood = Core.Save.StrengthMax,
				Type = Food.FoodType.Food,
				Desc = "萝莉丝的专属生日蛋糕，由3桶牛奶+2份糖+1个鸡蛋+3份小麦合。制作而成。营养丰富，可使所有状态回满。只有在萝莉丝生日才能吃的到哦。"
			};
			food.LoadImageSource(this);
			food.Star = true;
			food.Price = (int)Math.Max(0.0, food.RealPrice * 0.6);
			food.isoverload = false;
			Foods.Add(food);
			food = new Food
			{
				Name = "生日蛋糕2",
				Likability = Core.Save.Level / 10,
				Exp = Core.Save.Level,
				Feeling = Core.Save.FeelingMax / 20.0,
				StrengthDrink = Core.Save.StrengthMax / 20.0,
				StrengthFood = Core.Save.StrengthMax / 20.0,
				Type = Food.FoodType.Food,
				Desc = "主人给萝莉丝制作的惊喜蛋糕，每次品尝都会随机回满一个状态或者获得一次收益，还有神秘惊喜奖励!\n具体配方是：取出 香草 草中的 香草籽 并立刻将 香草荚 研磨投入 热牛奶 中， 香草籽 需要在含有 糖分 的瞬间投入 蛋糊，且需添加 柠檬 的 皮 之气息。 巧克力甘纳许 需要使用 秋 季后的 可可豆 并在 温热 的状态下使用 鲜奶油 进行混合。添加 天然 鲸油（澄清黄油）， 香草荚 需要在不切割的情况下萃取出 风味 并 避免 接触 金属，黏度维持在 绸缎状 以上。需要制备后时长不超过 4小时 的 香缇奶油，在将其粉碎（打发）前使其维持 冷藏 状态并在 冰水浴 之下 打发。"
			};
			food.LoadImageSource(this);
			food.Star = true;
			food.Price = food.RealPrice;
			food.isoverload = false;
			Foods.Add(food);
			food = new Food
			{
				Name = "生日蛋糕3",
				Exp = Core.Save.Level,
				Feeling = Core.Save.FeelingMax / 20.0,
				StrengthDrink = Core.Save.StrengthMax / 20.0,
				StrengthFood = Core.Save.StrengthMax / 20.0,
				Type = Food.FoodType.Food,
				Desc = "为了报答主人去年生日制作的惊喜蛋糕，今年萝莉丝打算扳回一局，制作了带考验的生日蛋糕，每个蛋糕都有一个关于桌宠的问题，只有回答正确才能好好享用生日蛋糕，回答错误虽然也可以享用惊喜蛋糕但是会被调皮萝莉丝恶作剧，真是记仇呢。"
			};
			food.LoadImageSource(this);
			food.Star = true;
			food.Price = food.RealPrice;
			food.isoverload = false;
			Foods.Add(food);
			if (DateTime.Now < new DateTime(2026, 8, 22) && DateTime.Now >= new DateTime(2026, 8, 14))
			{
				Task.Run(() =>
				{
					Thread.Sleep(10000);
					System.Windows.Controls.Button msgcontent = Dispatcher.Invoke(() =>
					{
						System.Windows.Controls.Button button = new System.Windows.Controls.Button();
						button.Content = "查看生日公告/视频".Translate();
						button.FontSize = 20.0;
						button.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
						button.Background = Function.ResourcesBrush(Function.BrushType.PrimaryDark);
						button.Foreground = Function.ResourcesBrush(Function.BrushType.PrimaryText);
						button.Click += (object x, RoutedEventArgs y) =>
						{
							if (LocalizeCore.CurrentCulture.StartsWith("zh"))
							{
								ExtensionFunction.StartURL("https://www.bilibili.com/opus/1236088065966997511");
							}
							else
							{
								ExtensionFunction.StartURL("https://store.steampowered.com/news/app/1920960/view/705528385946780595");
							}
						};
						return button;
					});
					string key = DateTime.Now.Day switch
					{
						14 => "祝我生日快乐~祝我生日快乐~♪急急急，怎么晚上才能过生日喵！别藏了喵！{hostname}生日会的准备和生日礼物早就被聪明的{name}看透了喵！谢谢{hostname}！最喜欢你了喵！", 
						15 => "昨天真开心喵，好想再过一次生日会喵，要不{hostname}陪我再看一遍生日会二创视频回放，然后在做好吃的给我！", 
						16 => "三。三。。三。。。啊，已经是第三天了，我见到三就想起了三周年的事喵", 
						17 => "四周年生日快乐{hostname}！什么？是第四天不是第四年喵？", 
						18 => "啊！{hostname}！我在看前几天生日会拍的照片和视频！真开心呀！", 
						19 => "嗯哼哼~怎么啦{hostname}？人家在想象明年{hostname}会怎么给{name}过生日喵~", 
						_ => "生日已经过去了一个星期吗？和{hostname}在一起的时间真是过得很快喵~今年请继续和{name}在一起喵！", 
					};
					Main.Say(IText.ConverText(key.Translate(), Main), msgcontent, "self");
				});
			}
			newday = DateTime.Now.Day;
			Main.TimeHandle += NewDayHandle;
			Event_NewDay += () =>
			{
				DateTime dateTime2 = GameSavesData.GetDateTime("HostBDay");
				if (DateTime.Now.Month == dateTime2.Month && DateTime.Now.Day == dateTime2.Day)
				{
					HostBDay();
				}
			};
			Event_NewDay += everydaygift;
			Event_TakeItem += MainWindow_Event_TakeItem;
			Event_TakeItemHandle += (Food food2, int count, string from) =>
			{
				ActivityLogs.Add(new ActivityLog("take_" + from, food2.TranslateName, count.ToString()));
			};
			Main.Event_WorkStart += (GraphHelper.Work work) =>
			{
				ActivityLogs.Add(new ActivityLog("work_start", work.NameTrans));
			};
			Main.Event_WorkEnd += (WorkTimer.FinishWorkInfo workinfo) =>
			{
				ActivityLogs.Add(new ActivityLog("work_end", workinfo.work.NameTrans, workinfo.Reason.ToString(), workinfo.spendtime.ToString("f0"), workinfo.count.ToString("f0")));
			};
			Main.SayProcess.Add((SayInfo sayinfo) =>
			{
				Task.Run(async () =>
				{
					ObservableCollection<ActivityLog> activityLogs = ActivityLogs;
					string text3 = await sayinfo.GetSayText();
					activityLogs.Add(new ActivityLog("petsay", text3));
				});
			});
			if (!GameSavesData.HashCheck && GameSavesData["debug"].Find("losthash") == null)
			{
				GameSavesData["debug"][(gdat)"losthash"] = DateTime.Now;
			}
			List<CoreMOD> list = CoreMODs.Where((CoreMOD cm) => cm.PluginScan?.Blocked ?? false).ToList();
			if (list.Count != 0)
			{
				MessageBoxX.Show("以下 MOD 的代码未加载。普通资源仍可用；原因可在 MOD 管理中查看。".Translate() + "\n" + string.Join("\n", list.Select((CoreMOD cm) => cm.Name)), "代码插件检测".Translate());
			}
			foreach (CoreMOD coreMOD in CoreMODs)
			{
				if (!coreMOD.SuccessLoad)
				{
					WorkshopProbablyCheck.PluginScanResult? pluginScan = coreMOD.PluginScan;
					if (pluginScan == null || !pluginScan.Blocked)
					{
						if (coreMOD.Tag.Contains("该模组已损坏"))
						{
							MessageBoxX.Show("模组 {0} 插件损坏\n虚拟桌宠模拟器未能成功加载该插件\n请联系MOD作者修复该问题".Translate(coreMOD.Name) + "\n" + coreMOD.ErrorMessage, "该模组已损坏".Translate());
						}
						else if (Set.IsPassMOD(coreMOD.Name) || !string.IsNullOrEmpty(coreMOD.ErrorMessage))
						{
							MessageBoxX.Show("模组 {0} 的代码插件损坏\n虚拟桌宠模拟器未能成功加载该插件\n请联系MOD作者修复该问题".Translate(coreMOD.Name) + "\n" + coreMOD.ErrorMessage, "{0} 未加载代码插件".Translate(coreMOD.Name));
						}
						else if (Set.IsMSGMOD(coreMOD.Name))
						{
							MessageBoxX.Show("由于 {0} 包含代码插件\n虚拟桌宠模拟器已自动停止加载该插件\n请手动前往设置允许启用该mod 代码插件".Translate(coreMOD.Name), "{0} 未加载代码插件".Translate(coreMOD.Name));
						}
					}
				}
			}
			if (Main.ErrorMessage.Count != 0)
			{
				string text2 = string.Join("\n------\n", Main.ErrorMessage);
				if (text2.Contains("0000_core"))
				{
					MessageBoxX.Show("动画加载错误,请尝试以下解决方法修复问题:\n\t1. 删除游戏根目录`Cache`文件夹\n\t2. 删除游戏根目录`mod\\0000_core\\pet`文件夹,并在Steam验证游戏完整性".Translate(), "动画加载错误".Translate());
					winReport winReport2 = new winReport(this, text2);
					winReport2.tDescription.Text = "动画加载错误".Translate();
					winReport2.Show();
				}
				else
				{
					MessageBoxX.Show("动画加载错误\n虚拟桌宠模拟器未能成功加载该动画\n请联系MOD作者修复该问题".Translate() + "\n" + text2, "动画加载错误".Translate());
				}
				Main.ErrorMessage.Clear();
			}
			foreach (MainPlugin plugin2 in Plugins)
			{
				try
				{
					plugin2.GameLoaded();
				}
				catch (Exception ex5)
				{
					NoticeBox.Show("由于插件引起的游戏启动错误".Translate() + "\n" + ex5.ToString(), "由于插件引起的游戏启动错误".Translate() + "-" + plugin2.PluginName);
				}
			}
			if (GameSavesData.GameSave.Likability < 520.0)
			{
				Core.Graph.GraphsName[GraphInfo.GraphType.Idel].Remove("like520");
			}
			else if (Core.Graph.FindGraph("like520", GraphInfo.AnimatType.Single, IGameSave.ModeType.Happy) != null)
			{
				Event_NewDay += like520;
				like520();
			}
			if (Set.DeBug)
			{
				ActivityLogs.CollectionChanged += ActivityLogs_WriteFile;
			}
		});
	}

	private void ActivityLogs_WriteFile(object? sender, NotifyCollectionChangedEventArgs? e)
	{
		if (e == null || e.NewItems == null)
		{
			return;
		}
		List<string> list = new List<string>();
		foreach (ActivityLog newItem in e.NewItems)
		{
			list.Add(newItem.ToString(Main));
		}
		string text = ExtensionValue.BaseDirectory + "\\Logs" + PrefixSave + ".txt";
		lock (LogsLock)
		{
			if (File.Exists(text) && new FileInfo(text).Length > 1048576)
			{
				string[] array = File.ReadAllLines(text);
				if (array.Length > 2000)
				{
					File.WriteAllLines(text, array.Skip(array.Length - 2000));
				}
			}
			File.AppendAllLines(text, list);
		}
	}

	private void everydaygift()
	{
		if (Set["dailydata"][(gint)"everydaygift"] != DateTime.Now.DayOfYear)
		{
			Set["dailydata"][(gint)"everydaygift"] = DateTime.Now.DayOfYear;
			VPet_Simulator.Windows.Interface.Item itm = new VPet_Simulator.Windows.Interface.Item
			{
				Name = "每日礼包",
				Desc = "物品系统附赠的每日礼包, 打开后会获得3个随机物品. 教程还送礼物, 萝莉丝真大方.".Translate(),
				ItemType = "Mail",
				Price = 15.0
			};
			Dispatcher.Invoke(() =>
			{
				itm.LoadSource(this);
			});
			ItemsAdd(itm);
		}
	}

	private void like520()
	{
		int num = DateTime.Now.Day + DateTime.Now.Month * 100;
		DateTime lunarDate = Photo.UnlockCondition.GetLunarDate(7, 7);
		if (num == 520 || num == 521 || num == 214 || num == lunarDate.Day + lunarDate.Month * 100)
		{
			Task.Run(() =>
			{
				Thread.Sleep(52000);
				Main.Display("like520", GraphInfo.AnimatType.Single, Main.DisplayNomal);
			});
		}
	}

	private static (long, long, DirectoryInfo) GetWorkshopModPath(ISub workshop)
	{
		string[] infos = workshop.GetInfos();
		if (infos.Length >= 2 && ulong.TryParse(infos[0], out var result) && ulong.TryParse(infos[1], out var result2))
		{
			return ((long)result, (long)result2, new DirectoryInfo(workshop.Name));
		}
		return (0L, 0L, new DirectoryInfo(workshop.Name));
	}

	public void MutiPlayerStart(IMPWindows mp)
	{
		MutiPlayerHandle?.Invoke(mp);
	}

	private void MWUIHandle(Main main)
	{
		if (Main.ToolBar.BdrPanel.Visibility == Visibility.Visible)
		{
			int levelMax = GameSavesData.GameSave.LevelMax;
			if (!(tlvplus.Tag is int num) || num != levelMax)
			{
				tlvplus.Tag = levelMax;
				tlvplus.Text = ((levelMax == 0) ? "" : $" / {1000 + levelMax * 100} x{levelMax}");
			}
		}
	}

	public void DisplayFoodAnimation(string graphName, ImageSource imageSource)
	{
		if (showeatanm)
		{
			showeatanm = false;
			Main.Display(graphName, imageSource, () =>
			{
				showeatanm = true;
				if (Core.Controller.EnableFunction)
				{
					IGameSave.ModeType modeType = Core.Save.CalMode();
					if (Core.Save.Mode != modeType)
					{
						Main.DisplayType.Type = GraphInfo.GraphType.Default;
						Main.PlaySwitchAnimat(Core.Save.Mode, modeType);
						Core.Save.Mode = modeType;
					}
					else
					{
						Main.DisplayToNomal();
					}
				}
				else
				{
					Main.DisplayToNomal();
				}
			});
		}
		else if (Main.DisplayType.Animat != GraphInfo.AnimatType.Single && Main.DisplayType.Name != graphName)
		{
			showeatanm = true;
		}
	}

	public void HostBDay()
	{
		PetLoader petLoader = Pets.Find((PetLoader x) => x.Name == Set.PetGraph);
		if (petLoader == null)
		{
			petLoader = Pets[0];
		}
		string text = "Special_Birthday_Voice_" + petLoader.Name;
		string text2 = text.Translate(GameSavesData.GameSave.HostName);
		if (text == text2)
		{
			Main.Say("今天是{0}的生日！祝{0}生日快乐！".Translate(GameSavesData.GameSave.HostName), "bday", force: true);
			return;
		}
		Main.Say(text2, "bday");
		Dispatcher.Invoke(() =>
		{
			winCharacterPanel winCharacterPanel2 = new winCharacterPanel(this);
			winCharacterPanel2.MainTab.SelectedIndex = 2;
			winCharacterPanel2.Show();
		});
	}

	private void NewDayHandle(Main main)
	{
		if (DateTime.Now.Hour == 0 && newday != DateTime.Now.Day)
		{
			newday = DateTime.Now.Day;
			Event_NewDay?.Invoke();
		}
	}

	public bool DisplayPinch()
	{
		if (Core.Graph.FindGraphs("pinch", GraphInfo.AnimatType.A_Start, Core.Save.Mode) == null)
		{
			return false;
		}
		Main.CountNomal = 0;
		if (Core.Controller.EnableFunction && Core.Save.Strength >= 10.0 && Core.Save.Feeling < Core.Save.FeelingMax)
		{
			Core.Save.StrengthChange(-2.0);
			Core.Save.FeelingChange(1.0);
			Core.Save.Mode = Core.Save.CalMode();
			Main.LabelDisplayShowChangeNumber("体力-{0:f0} 心情+{1:f0}".Translate(), 2.0, 1.0);
		}
		if (Main.DisplayType.Name == "pinch")
		{
			if (Main.DisplayType.Animat == GraphInfo.AnimatType.A_Start)
			{
				return false;
			}
			if (Main.DisplayType.Animat == GraphInfo.AnimatType.B_Loop)
			{
				if (Dispatcher.Invoke(() => Main.PetGrid.Tag) is IGraph graph && graph.GraphInfo.Name == "pinch" && graph.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph.SetContinue();
					return true;
				}
				if (Dispatcher.Invoke(() => Main.PetGrid2.Tag) is IGraph graph2 && graph2.GraphInfo.Name == "pinch" && graph2.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph2.SetContinue();
					return true;
				}
			}
		}
		Main_Event_TouchHead();
		Main_Event_TouchBody();
		Main.Display("pinch", GraphInfo.AnimatType.A_Start, () =>
		{
			Main.Display("pinch", GraphInfo.AnimatType.B_Loop, DisplayPinch_loop);
		});
		return true;
	}

	private void DisplayPinch_loop()
	{
		if (Main.isPress && Main.DisplayType.Name == "pinch" && Main.DisplayType.Animat == GraphInfo.AnimatType.B_Loop)
		{
			if (Core.Controller.EnableFunction && Core.Save.Strength >= 10.0 && Core.Save.Feeling < Core.Save.FeelingMax)
			{
				Core.Save.StrengthChange(-2.0);
				Core.Save.FeelingChange(1.0);
				Core.Save.Mode = Core.Save.CalMode();
				Main.LabelDisplayShowChangeNumber("体力-{0:f0} 心情+{1:f0}".Translate(), 2.0, 1.0);
			}
			Main.Display("pinch", GraphInfo.AnimatType.B_Loop, DisplayPinch_loop);
		}
		else
		{
			Main.DisplayCEndtoNomal("pinch");
		}
	}

	public List<GraphHelper.Work> WorkStar()
	{
		List<GraphHelper.Work> list = new List<GraphHelper.Work>();
		foreach (GraphHelper.Work work in Core.Graph.GraphConfig.Works)
		{
			if (Set["work_star"].GetBool(work.Name))
			{
				list.Add(work);
			}
		}
		return list;
	}

	public async void LevelUP(GameSave_VPet.LevelUpEventArgs args)
	{
		if (Main.DisplayType.Name != "levelup")
		{
			IGraph graph = Core.Graph.FindGraph("levelup", GraphInfo.AnimatType.Single, GameSavesData.GameSave.Mode);
			if (graph != null)
			{
				Main.Display(graph, Main.DisplayToNomal);
				Main.Say("邦邦咔邦,{0}等级突破了!".Translate(GameSavesData.GameSave.Name));
			}
		}
		if (args.IsLevelMaxUp)
		{
			await Task.Delay(5000).ConfigureAwait(continueOnCapturedContext: false);
			int levelMax = GameSavesData.GameSave.LevelMax;
			string message = "系统提示\n您的桌宠等级已经突破\nLv{0}→LV{1} x{2}\n已突破为尊贵的x{3}阶".Translate(1000 + args.BeforeLevelMax * 100, 100 * levelMax, levelMax, levelMax);
			await Task.Delay(5000).ConfigureAwait(continueOnCapturedContext: false);
			await Dispatcher.InvokeAsync(() =>
			{
				MessageBoxX.Show(message, "桌宠等级突破".Translate());
			});
		}
	}

	public MainWindow()
	{
		Args = new LPS_D();
		string[] args = App.Args;
		foreach (string lpsLine in args)
		{
			Args.Add(new Line(lpsLine));
		}
		if (Args.ContainsLine("prefix"))
		{
			PrefixSave = "-" + Args["prefix"].Info;
		}
		if (Args.ContainsLine("linux"))
		{
			AllowsTransparency = true;
			WindowStyle = WindowStyle.None;
		}
		PNGAnimation.MaxLoadMemory = (int)Function.MemoryAvailable() / 2;
		if (PNGAnimation.MaxLoadMemory < 512)
		{
			PNGAnimation.MaxLoadMemory = 512;
		}
		PNGAnimation.MaxLoadMemory += (int)Function.MemoryUsage();
		ExtensionValue.BaseDirectory = new FileInfo(Assembly.GetExecutingAssembly().Location).DirectoryName;
		LocalizeCore.StoreTranslation = true;
		LocalizeCore.TranslateFunc = (string str) =>
		{
			string text = Sub.TextDeReplace(str);
			if (text != str && LocalizeCore.CurrentLPS != null && LocalizeCore.CurrentLPS.Assemblage.TryGetValue(text, out ILine value))
			{
				return value.GetString();
			}
			double result;
			return (str.Contains('_') && double.TryParse(str.Split('_').Last(), out result)) ? result.ToString() : null;
		};
		CultureInfo.CurrentCulture = new CultureInfo(CultureInfo.CurrentCulture.Name);
		CultureInfo.CurrentCulture.NumberFormat = new CultureInfo("en-US").NumberFormat;
		try
		{
			SteamClient.Init(1920960u);
			SteamClient.RunCallbacks();
			IsSteamUser = SteamClient.IsValid;
		}
		catch
		{
			IsSteamUser = false;
		}
		if (Directory.Exists(ExtensionValue.BaseDirectory + "\\BackUP"))
		{
			if (!Directory.Exists(ExtensionValue.BaseDirectory + "\\Saves"))
			{
				Directory.Move(ExtensionValue.BaseDirectory + "\\BackUP", ExtensionValue.BaseDirectory + "\\Saves");
			}
			else
			{
				FileInfo[] files = new DirectoryInfo(ExtensionValue.BaseDirectory + "\\BackUP").GetFiles();
				foreach (FileInfo fileInfo in files)
				{
					if (!File.Exists(ExtensionValue.BaseDirectory + "\\Saves\\" + fileInfo.Name))
					{
						fileInfo.MoveTo(ExtensionValue.BaseDirectory + "\\Saves\\" + fileInfo.Name);
					}
					else
					{
						fileInfo.Delete();
					}
				}
				Directory.Delete(ExtensionValue.BaseDirectory + "\\BackUP", recursive: true);
			}
		}
		_dwmEnabled = Win32.Dwmapi.DwmIsCompositionEnabled();
		_hwnd = new WindowInteropHelper(this).EnsureHandle();
		GameInitialization();
		Task.Run(async () =>
		{
			List<(long, long, DirectoryInfo)> Path = new List<(long, long, DirectoryInfo)>();
			Path.AddRange(from directory in new DirectoryInfo(ModPath).EnumerateDirectories()
				select (-2L, -2L, directory: directory));
			bool NOCancel = true;
			CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
			Task task = Task.Run(async () =>
			{
				if (IsSteamUser)
				{
					Line_D workshop2 = new Line_D("workshop");
					await Dispatcher.InvokeAsync(() =>
					{
						LoadingText.Content = "Loading Steam Workshop\nDouble Click To Skip";
						LoadingText.MouseDoubleClick += (object _, MouseButtonEventArgs _) =>
						{
							if ((string)LoadingText.Content == "Loading Steam Workshop\nDouble Click To Skip")
							{
								NOCancel = false;
							}
						};
					});
					int i2 = 1;
					while (true)
					{
						ResultPage? resultPage = await Query.ItemsReadyToUse.GetPageAsync(i2++);
						if (!resultPage.HasValue || resultPage.Value.ResultCount == 0)
						{
							break;
						}
						foreach (Steamworks.Ugc.Item entry in resultPage.Value.Entries)
						{
							if (!NOCancel)
							{
								return;
							}
							if (entry.Directory != null && !entry.IsBanned)
							{
								Path.Add(((long)entry.Id.Value, (long)entry.Owner.Id.Value, new DirectoryInfo(entry.Directory)));
								workshop2.Add(new Sub(entry.Directory, entry.Id.Value.ToString(), entry.Owner.Id.Value.ToString()));
							}
						}
					}
					if (workshop2.Count != 0)
					{
						Set["workshop"] = workshop2;
					}
					return;
				}
				foreach (Sub item2 in Set["workshop"])
				{
					Path.Add(GetWorkshopModPath(item2));
				}
			}, cancellationTokenSource.Token);
			while (NOCancel && !task.IsCompleted)
			{
				Thread.Sleep(500);
			}
			if (!NOCancel)
			{
				cancellationTokenSource.Cancel();
				foreach (Sub item3 in Set["workshop"])
				{
					Path.Add(GetWorkshopModPath(item3));
				}
			}
			Dispatcher.InvokeAsync(() =>
			{
				LoadingText.Content = "Loading Translate";
			}).Wait();
			LocalizeCore.StoreTranslation = true;
			if (Set.Language == "null")
			{
				LocalizeCore.LoadDefaultCulture();
				if (LocalizeCore.CurrentCulture == "null")
				{
					LocalizeCore.CurrentCulture = "en";
				}
				Set.Language = LocalizeCore.CurrentCulture;
			}
			else
			{
				LocalizeCore.LoadCulture(Set.Language);
			}
			ILine line = Set.FindLine("CGPT");
			if (line != null)
			{
				ISub sub = line.Find("enable");
				if (sub != null)
				{
					if (Set["CGPT"][(gbol)"enable"])
					{
						Set["CGPT"][(gstr)"type"] = "API";
					}
					else
					{
						Set["CGPT"][(gstr)"type"] = "LB";
					}
					Set["CGPT"].Remove(sub);
				}
			}
			else if (Set["CGPT"][(gstr)"type"] == "OFF")
			{
				Set["CGPT"][(gstr)"type"] = "LB";
			}
			else
			{
				Set["CGPT"][(gstr)"type"] = "LB";
			}
			await GameLoad(Path);
			if (IsSteamUser)
			{
				if (!Set["v"][(gbol)"CODC"])
				{
					DirectoryInfo parent = new DirectoryInfo(ExtensionValue.BaseDirectory).Parent;
					if (parent.Exists && parent.GetDirectories("*Call of Duty*").Length != 0)
					{
						Dispatcher.Invoke(() => NoticeBox.Show("检测到游戏库中包含使命召唤,建议不要在运行COD时运行桌宠\n根据社区反馈, COD可能会误报桌宠为作弊软件".Translate(), "Call of Duty Check"));
					}
					Set["v"][(gbol)"CODC"] = true;
				}
				Set.SteamID = (long)SteamID;
				Dispatcher.Invoke(() =>
				{
					System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem
					{
						Header = "访客表".Translate(),
						HorizontalContentAlignment = System.Windows.HorizontalAlignment.Center
					};
					Main.ToolBar.MenuInteract.Items.Add(menuItem);
					System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem
					{
						Header = "创建".Translate(),
						HorizontalContentAlignment = System.Windows.HorizontalAlignment.Center
					};
					menuItem2.Click += (object _, RoutedEventArgs _) =>
					{
						if (winMutiPlayer == null)
						{
							winMutiPlayer = new winMutiPlayer(this);
							winMutiPlayer.Show();
						}
						else
						{
							MessageBoxX.Show("已经有加入了一个访客表,无法再创建更多".Translate());
							winMutiPlayer.Focus();
						}
					};
					menuItem.Items.Add(menuItem2);
					System.Windows.Controls.MenuItem menuItem3 = new System.Windows.Controls.MenuItem
					{
						Header = "加入".Translate(),
						HorizontalContentAlignment = System.Windows.HorizontalAlignment.Center
					};
					menuItem3.Click += (object _, RoutedEventArgs _) =>
					{
						if (winMutiPlayer == null)
						{
							winInputBox.Show(this, "请输入访客表ID/固定ID".Translate(), "加入访客表".Translate(), "1860000", async (string id) =>
							{
								int result3;
								if (ulong.TryParse(id, NumberStyles.HexNumber, null, out var result2))
								{
									winMutiPlayer = new winMutiPlayer(this, result2);
									winMutiPlayer.Show();
								}
								else if ((id.StartsWith('V') || id.StartsWith('v')) && int.TryParse(id.Substring(1), out result3))
								{
									if (ulong.TryParse(await GetVPetRoom("SteamRoomGetLobbyID", result3, 0uL), out result2) && result2 > 1860000)
									{
										winMutiPlayer = new winMutiPlayer(this, result2);
										winMutiPlayer.Show();
									}
									else
									{
										MessageBoxX.Show("未找到该固定ID,请检查输入".Translate());
									}
								}
							});
						}
						else
						{
							MessageBoxX.Show("已经有加入了一个访客表,无法再创建更多".Translate());
							winMutiPlayer.Focus();
						}
					};
					menuItem.Items.Add(menuItem3);
					int num = Array.IndexOf(App.Args, "+connect_lobby");
					if (num != -1 && ulong.TryParse(App.Args[num + 1], out var result))
					{
						winMutiPlayer = new winMutiPlayer(this, result);
						winMutiPlayer.Show();
					}
				});
				SteamMatchmaking.OnLobbyInvite += SteamMatchmaking_OnLobbyInvite;
				SteamFriends.OnGameLobbyJoinRequested += SteamFriends_OnGameLobbyJoinRequested;
			}
			VPet_Simulator.Windows.Interface.Item.UseAction.Add("Food", new List<Func<IMainWindow, VPet_Simulator.Windows.Interface.Item, bool>>(1)
			{
				(IMainWindow imw, VPet_Simulator.Windows.Interface.Item Item) =>
				{
					if (Item is Food food)
					{
						imw.TakeItem(food);
						imw.TakeItemHandle(food, 1, "item");
						imw.DisplayFoodAnimation(food.GetGraph(), food.ImageSource);
						Item.Consume(imw);
						return true;
					}
					return false;
				}
			});
			VPet_Simulator.Windows.Interface.Item.UseAction.Add("Toy", new List<Func<IMainWindow, VPet_Simulator.Windows.Interface.Item, bool>>(1)
			{
				(IMainWindow imw, VPet_Simulator.Windows.Interface.Item Item) =>
				{
					IGraph graph = imw.Core.Graph.FindGraph(Item.Data, GraphInfo.AnimatType.A_Start, imw.GameSavesData.GameSave.Mode);
					imw.ActivityLogs.Add(new ActivityLog("al_take_item", Item.TranslateName));
					if (graph == null)
					{
						graph = imw.Core.Graph.FindGraph(Item.Data, GraphInfo.AnimatType.Single, imw.GameSavesData.GameSave.Mode);
						if (graph != null)
						{
							imw.Main.Display(graph, Main.DisplayToNomal);
						}
						else
						{
							imw.Main.SayRnd("这个玩具好像不能玩耍呢".Translate());
						}
						return true;
					}
					imw.Main.Display(Item.Data, GraphInfo.AnimatType.A_Start, imw.Main.DisplayBLoopingToNomal(imw.Core.Graph.GraphConfig.GetDuration(graph.GraphInfo.Name)));
					return true;
				}
			});
			VPet_Simulator.Windows.Interface.Item.UseAction.Add("Mail", new List<Func<IMainWindow, VPet_Simulator.Windows.Interface.Item, bool>>(2)
			{
				(IMainWindow imw, VPet_Simulator.Windows.Interface.Item Item) =>
				{
					if (Item.Name == "每日礼包")
					{
						int moneylimit = Math.Min(20000, (50 * (imw.GameSavesData.GameSave.LevelMax + 1) + imw.GameSavesData.GameSave.Level + 1) * 50);
						List<Food> list = imw.Foods.FindAll((Food x) => x.Price > 10.0 && x.Price < (double)moneylimit);
						if (list.Count == 0)
						{
							return false;
						}
						imw.ItemsAdd(list[Function.Rnd.Next(list.Count)].Clone());
						imw.ItemsAdd(list[Function.Rnd.Next(list.Count)].Clone());
						imw.ItemsAdd(list[Function.Rnd.Next(list.Count)].Clone());
						Item.Consume(imw);
						return true;
					}
					return false;
				},
				(IMainWindow imw, VPet_Simulator.Windows.Interface.Item Item) =>
				{
					LpsDocument lpsDocument = new LpsDocument(Item.Data);
					List<string> list = new List<string>();
					foreach (ILine item4 in lpsDocument)
					{
						VPet_Simulator.Windows.Interface.Item item = VPet_Simulator.Windows.Interface.Item.CreateItem(imw, item4);
						if (item != null)
						{
							item.LoadSource(this);
							imw.ItemsAdd(item);
							list.Add(item.TranslateName);
						}
					}
					if (list.Count != 0)
					{
						Main.SayRnd("你打开了{0},获得了物品".Translate(Item.Name) + "\n" + string.Join(',', list));
					}
					Item.Consume(this);
					return true;
				}
			});
			VPet_Simulator.Windows.Interface.Item.UseAction.Add("Tool", new List<Func<IMainWindow, VPet_Simulator.Windows.Interface.Item, bool>>(1)
			{
				(IMainWindow imw, VPet_Simulator.Windows.Interface.Item Item) =>
				{
					if (Item.Name == "指南针")
					{
						imw.Main.DisplayMove();
						return true;
					}
					return false;
				}
			});
		});
	}

	private void SteamFriends_OnGameLobbyJoinRequested(Lobby lobby, SteamId id)
	{
		Dispatcher.Invoke(() =>
		{
			if (winMutiPlayer == null)
			{
				winMutiPlayer = new winMutiPlayer(this, lobby.Id.Value);
				winMutiPlayer.Show();
			}
			else
			{
				MessageBoxX.Show("已经有加入了一个访客表,无法再创建更多".Translate());
				winMutiPlayer.Focus();
			}
		});
	}

	private void SteamMatchmaking_OnLobbyInvite(Friend friend, Lobby lobby)
	{
		if (Set["banuser"][(gbol)friend.Id.Value.ToString()])
		{
			return;
		}
		if (!friend.IsPlayingThisGame)
		{
			ActivityLogs.Add(new ActivityLog("stream_invite_other", friend.Name));
			TextBlock element = new TextBlock
			{
				Text = "SID:" + friend.Id.Value,
				FontSize = 18.0,
				ToolTip = "SID:" + friend.Id.Value
			};
			System.Windows.Controls.Button button = new System.Windows.Controls.Button();
			button.Content = "屏蔽该用户".Translate();
			button.Style = FindResource("ThemedButtonStyle") as Style;
			button.FontSize = 18.0;
			button.Padding = new Thickness(2.0, 0.0, 2.0, 0.0);
			button.Margin = new Thickness(3.0, 0.0, 0.0, 0.0);
			button.Click += (object _, RoutedEventArgs _) =>
			{
				Set["banuser"][(gbol)friend.Id.Value.ToString()] = true;
				Main.MsgBar?.ForceClose();
			};
			StackPanel stackPanel = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Right
			};
			stackPanel.Children.Add(element);
			stackPanel.Children.Add(button);
			Main.Say("你的好友{0}邀请你玩游戏,快去回应ta吧".Translate(friend.Name), stackPanel);
			return;
		}
		Dispatcher.Invoke(() =>
		{
			System.Windows.Controls.Button button2 = new System.Windows.Controls.Button();
			button2.Content = "加入访客表".Translate();
			button2.Style = FindResource("ThemedButtonStyle") as Style;
			button2.Click += (object _, RoutedEventArgs _) =>
			{
				if (winMutiPlayer == null)
				{
					winMutiPlayer = new winMutiPlayer(this, lobby.Id);
					winMutiPlayer.Show();
					Main.MsgBar?.ForceClose();
				}
				else
				{
					MessageBoxX.Show("已经有加入了一个访客表,无法再创建更多".Translate());
					winMutiPlayer.Focus();
				}
			};
			ActivityLogs.Add(new ActivityLog("stream_invite_vpet", friend.Name));
			Main.Say("收到来自{0}的访客邀请,是否加入?".Translate(friend.Name), button2);
		});
	}

	public new void Close()
	{
		if (Main == null)
		{
			base.Close();
			return;
		}
		Main.Display(GraphInfo.GraphType.Shutdown, GraphInfo.AnimatType.Single, () =>
		{
			Dispatcher.Invoke(base.Close);
		});
	}

	public void Restart()
	{
		Closed -= Window_Closed;
		Closed += Restart_Closed;
		base.Close();
	}

	private void Restart_Closed(object? sender, EventArgs? e)
	{
		CloseConfirm = false;
		try
		{
			foreach (MainPlugin plugin in Plugins)
			{
				plugin.EndGame();
			}
		}
		catch
		{
		}
		Save();
		if (App.MainWindows.Count == 1)
		{
			Process.Start(new ProcessStartInfo
			{
				FileName = Path.ChangeExtension(Assembly.GetExecutingAssembly().Location, "exe"),
				UseShellExecute = true
			});
		}
		else
		{
			new MainWindow(PrefixSave, this).Show();
		}
		Exit();
	}

	private void Exit()
	{
		if (App.MainWindows.Count <= 1)
		{
			Task.Run(() =>
			{
				Thread.Sleep(10000);
				Environment.Exit(0);
			});
			try
			{
				while (Windows.Count != 0)
				{
					Window window = Windows[0];
					window.Close();
					Windows.Remove(window);
				}
				buffViewer?.Dispose();
				ScheduleTask?.Dispose();
				Buff?.Dispose();
				Main?.Dispose();
				Core?.Graph?.Dispose();
				AutoSaveTimer?.Dispose();
				MusicTimer?.Dispose();
				petHelper?.Close();
				winSetting?.Close();
				winBetterBuy?.Close();
				winWorkMenu?.Close();
				winGallery?.Close();
				winInventory?.Close();
				if (winMutiPlayer != null)
				{
					winMutiPlayer.lb.Leave();
					winMutiPlayer.lb = default;
					winMutiPlayer.Close();
				}
				if (IsSteamUser)
				{
					authKeyTicket?.Cancel();
					authKeyTicket = null;
					SteamClient.Shutdown();
				}
				if (notifyIcon != null)
				{
					notifyIcon.Visible = false;
					notifyIcon.Dispose();
				}
				notifyIcon?.Dispose();
			}
			finally
			{
				Environment.Exit(0);
			}
			while (true)
			{
				Environment.Exit(0);
			}
		}
		while (Windows.Count != 0)
		{
			Windows[0].Close();
		}
		buffViewer?.Dispose();
		ScheduleTask?.Dispose();
		Buff?.Dispose();
		Main?.Dispose();
		Core?.Graph?.Dispose();
		AutoSaveTimer?.Dispose();
		MusicTimer?.Dispose();
		petHelper?.Close();
		winSetting?.Close();
		winBetterBuy?.Close();
		winWorkMenu?.Close();
		winGallery?.Close();
		winInventory?.Close();
		if (winMutiPlayer != null)
		{
			winMutiPlayer.lb.Leave();
			winMutiPlayer.lb = default;
			winMutiPlayer.Close();
		}
		App.MainWindows.Remove(this);
		if (notifyIcon != null)
		{
			notifyIcon.Visible = false;
			notifyIcon.Dispose();
		}
		notifyIcon?.Dispose();
	}

	public void LoadLatestSave(string petname)
	{
		if (Directory.Exists(ExtensionValue.BaseDirectory + "\\Saves"))
		{
			List<string> list = new List<string>(Directory.GetFiles(ExtensionValue.BaseDirectory + "\\Saves", "Save" + PrefixSave + "_*.lps")).OrderBy((string x) => int.TryParse(x.Split('_').Last().Split('.')[0], out var result2) ? result2 : 0).ToList();
			if (list.Count != 0)
			{
				int.TryParse(list.Last().Split('_').Last()
					.Split('.')[0], out var result);
				if (Set.SaveTimes < result)
				{
					Set.SaveTimes = result;
				}
			}
			for (int num = list.Count - 1; num >= 0; num--)
			{
				string text = list[num];
				if (text != null && TryLoadSaveFile(text))
				{
					return;
				}
			}
		}
		GameSave_v2 gameSave_v = new GameSave_v2(petname.Translate());
		CheckBackupConsistency(gameSave_v, "New Game");
		SavesLoad(gameSave_v.ToLPS());
	}

	private bool TryLoadSaveFile(string saveFilePath)
	{
		if (string.IsNullOrEmpty(saveFilePath))
		{
			return false;
		}
		try
		{
			string lps = File.ReadAllText(saveFilePath);
			GameSave_v2 gs = new GameSave_v2(new LPS(lps));
			CheckBackupConsistency(gs, new FileInfo(saveFilePath).Name);
			if (SavesLoad(new LPS(lps)))
			{
				return true;
			}
		}
		catch (Exception ex)
		{
			MessageBoxX.Show("存档损毁,无法加载该存档\n可能是数据溢出/超模导致的\n" + ex.Message, "存档损毁".Translate());
		}
		return false;
	}

	private void CheckBackupConsistency(GameSave_v2 gs, string currentName)
	{
		if (!Directory.Exists(ExtensionValue.BaseDirectory + "\\Saves_BKP"))
		{
			return;
		}
		try
		{
			FileInfo fileInfo = (from x in new DirectoryInfo(ExtensionValue.BaseDirectory + "\\Saves_BKP").GetFiles("Save" + PrefixSave + "_*.lps")
				orderby x.LastWriteTime descending
				select x).FirstOrDefault();
			if (fileInfo == null)
			{
				return;
			}
			try
			{
				GameSave_v2 gameSave_v = new GameSave_v2(new LPS(File.ReadAllText(fileInfo.FullName)));
				if (gameSave_v.GameSave.Level != gs.GameSave.Level || gameSave_v.GameSave.Exp != gs.GameSave.Exp || gameSave_v.GameSave.Money != gs.GameSave.Money)
				{
					System.Windows.MessageBox.Show("检测到存档和备份不一致\n当前存档:{0} Lv{1} ${4:f0}\n备份存档:{2} Lv{3} ${5:f0}\n如需还原请在设置中加载备份还原存档".Translate(currentName, gs.GameSave.Level, fileInfo.Name, gameSave_v.GameSave.Level, gs.GameSave.Money, gameSave_v.GameSave.Money), "存档不一致提示".Translate());
				}
			}
			catch
			{
			}
		}
		catch
		{
		}
	}

	private void WorkTimer_E_FinishWork(WorkTimer.FinishWorkInfo obj)
	{
		if (obj.work.Type == GraphHelper.Work.WorkType.Work)
		{
			GameSavesData.Statistics[(gint)"stat_single_profit_money"] = (int)obj.count;
		}
		else
		{
			GameSavesData.Statistics[(gint)"stat_single_profit_exp"] = (int)obj.count;
		}
	}

	private void Main_Event_TouchBody()
	{
		GameSavesData.Statistics[(gint)"stat_touch_body"]++;
	}

	private void Main_Event_TouchHead()
	{
		GameSavesData.Statistics[(gint)"stat_touch_head"]++;
	}

	private void Main_OnSay(SayInfo obj)
	{
		GameSavesData.Statistics[(gint)"stat_say_times"]++;
	}

	private void MoveTimer_Elapsed(object? sender, ElapsedEventArgs? e)
	{
		GameSavesData.Statistics[(gint)"stat_move_length"] += (int)(Math.Abs(Main.MoveTimerPoint.X) + Math.Abs(Main.MoveTimerPoint.Y));
	}

	private void AutoSaveTimer_Elapsed(object? sender, ElapsedEventArgs? e)
	{
		CheckGalleryUnlock();
		Save();
	}

	private void Window_Closed(object? sender, EventArgs? e)
	{
		CloseConfirm = false;
		try
		{
			foreach (MainPlugin plugin in Plugins)
			{
				plugin.EndGame();
			}
		}
		catch
		{
		}
		Save();
		Exit();
	}

	[DllImport("user32")]
	private static extern uint SetWindowLong(nint hwnd, int nIndex, uint dwNewLong);

	[DllImport("user32")]
	private static extern uint GetWindowLong(nint hwnd, int nIndex);

	private void Window_SourceInitialized(object sender, EventArgs e)
	{
		((HwndSource)PresentationSource.FromVisual(this)).AddHook(delegate(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
		{
			if (msg == 124 && (long)wParam == -20)
			{
				PerformanceDesktopTransparentWindow.STYLESTRUCT structure = (PerformanceDesktopTransparentWindow.STYLESTRUCT)Marshal.PtrToStructure(lParam, typeof(PerformanceDesktopTransparentWindow.STYLESTRUCT));
				structure.styleNew |= 524288;
				if (Set.HideFromTaskControl)
				{
					structure.styleNew |= 128;
				}
				Marshal.StructureToPtr(structure, lParam, fDeleteOld: false);
				handled = true;
			}
			return IntPtr.Zero;
		});
	}

	public void SetTransparentHitThrough()
	{
		if (!_dwmEnabled)
		{
			return;
		}
		HitThrough = !HitThrough;
		(notifyIcon.ContextMenuStrip.Items.Find("NotifyIcon_HitThrough", searchAllChildren: false).First() as ToolStripMenuItem).Checked = HitThrough;
		if (HitThrough)
		{
			Win32.User32.SetWindowLongPtr(_hwnd, Win32.GetWindowLongFields.GWL_EXSTYLE, (int)((long)Win32.User32.GetWindowLongPtr(_hwnd, Win32.GetWindowLongFields.GWL_EXSTYLE) | 0x20L));
			petHelper?.SetOpacity(isOn: false);
			if (Set.OpacityHitThrough)
			{
				Opacity = Set.Opacity;
			}
		}
		else
		{
			Win32.User32.SetWindowLongPtr(_hwnd, Win32.GetWindowLongFields.GWL_EXSTYLE, (int)((long)Win32.User32.GetWindowLongPtr(_hwnd, Win32.GetWindowLongFields.GWL_EXSTYLE) & -33L));
			petHelper?.SetOpacity(isOn: true);
			if (Set.OpacityMain)
			{
				Opacity = Set.Opacity;
			}
			else
			{
				Opacity = 1.0;
			}
		}
	}

	private void WindowX_LocationChanged(object sender, EventArgs e)
	{
		petHelper?.SetLocation();
	}

	public void ShowInputBox(string title, string text, string defaulttext, Action<string> ENDAction, bool AllowMutiLine = false, bool TextCenter = true, bool CanHide = false)
	{
		winInputBox.Show(this, title, text, defaulttext, ENDAction, AllowMutiLine, TextCenter, CanHide);
	}

	public async Task<string> GetVPetRoom(string action, int fixID = 0, ulong lobbyid = 0uL)
	{
		string stringToEscape = await GenerateAuthKey();
		string requestUri = $"https://report.exlb.net/VPET/{action}?hoststeamid={SteamID}&fixid={fixID}&lobbyid={lobbyid}&checkkey={Uri.EscapeDataString(stringToEscape)}";
		using HttpClient client = new HttpClient();
		_ = 1;
		try
		{
			return await client.GetStringAsync(requestUri);
		}
		catch (Exception ex)
		{
			return ex.Message;
		}
	}

	private void MainWindow_Event_TakeItem(Food obj)
	{
		string name = obj.Name;
		Statistics stats;
		string hostName;
		if (!(name == "生日蛋糕2"))
		{
			if (name == "生日蛋糕3" && !(LastTakeItemTime.AddSeconds(5.0) > DateTime.Now))
			{
				stats = GameSavesData.Statistics;
				hostName = (string.IsNullOrWhiteSpace(GameSavesData.GameSave.HostName) ? Environment.UserName : GameSavesData.GameSave.HostName);
				string message;
				bool flag;
				switch (Function.Rnd.Next(95))
				{
				case 0:
					message = IText.ConverText("{name}今年一岁啦".Translate(), Main);
					flag = false;
					break;
				case 1:
					message = IText.ConverText("{name}今年两岁啦".Translate(), Main);
					flag = false;
					break;
				case 2:
					message = IText.ConverText("{name}今年三岁啦".Translate(), Main);
					flag = true;
					break;
				case 3:
					message = IText.ConverText("{name}今年两岁啦".Translate(), Main);
					flag = false;
					break;
				case 4:
					message = IText.ConverText("{name}的生日是8月13日".Translate(), Main);
					flag = false;
					break;
				case 5:
					message = IText.ConverText("{name}的生日是8月14日".Translate(), Main);
					flag = true;
					break;
				case 6:
					message = IText.ConverText("{name}的生日是7月14日".Translate(), Main);
					flag = false;
					break;
				case 7:
					message = IText.ConverText("{name}的生日是3月25日".Translate(), Main);
					flag = false;
					break;
				case 8:
					message = IText.ConverText("{name}没开过生日会".Translate(), Main);
					flag = false;
					break;
				case 9:
					message = IText.ConverText("{name}生日会有很多二创作品".Translate(), Main);
					flag = true;
					break;
				case 10:
					message = IText.ConverText("{name}生日会在b站直播".Translate(), Main);
					flag = true;
					break;
				case 11:
					message = "更好买有1种生日蛋糕".Translate();
					flag = false;
					break;
				case 12:
					message = "更好买有2种生日蛋糕".Translate();
					flag = false;
					break;
				case 13:
					message = "更好买有3种生日蛋糕".Translate();
					flag = true;
					break;
				case 14:
					message = "生日蛋糕在更好买收藏里".Translate();
					flag = true;
					break;
				case 15:
					message = "生日蛋糕在更好买礼品里".Translate();
					flag = false;
					break;
				case 16:
					message = "一周年的生日蛋糕叫“全回复生日蛋糕”".Translate();
					flag = true;
					break;
				case 17:
					message = "二周年的生日蛋糕叫“惊喜生日蛋糕”".Translate();
					flag = true;
					break;
				case 18:
					message = "LBGame制作组（虚拟桌宠模拟器的制作组）是一个效率高，产能大，更新快，不画饼，永不跳票的好制作组。".Translate();
					flag = false;
					break;
				case 19:
					message = "桌宠的DLC是宅女".Translate();
					flag = true;
					break;
				case 20:
					message = "桌宠的DLC是小恶魔".Translate();
					flag = false;
					break;
				case 21:
					message = "桌宠的DLC是女仆".Translate();
					flag = false;
					break;
				case 22:
					message = "桌宠的DLC是JK".Translate();
					flag = false;
					break;
				case 23:
					message = IText.ConverText("在面板详细里可以查看{name}的统计面板".Translate(), Main);
					flag = true;
					break;
				case 24:
					message = IText.ConverText("在面板详细里可以查看{name}的活动日志".Translate(), Main);
					flag = true;
					break;
				case 25:
					message = IText.ConverText("在面板详细里可以生成{name}的统计总结".Translate(), Main);
					flag = true;
					break;
				case 26:
					message = IText.ConverText("在面板详细里可以生成{name}的生日祝福".Translate(), Main);
					flag = true;
					break;
				case 27:
					message = IText.ConverText("想使用日程表来让{name}自动学习要签署培训机构".Translate(), Main);
					flag = true;
					break;
				case 28:
					message = IText.ConverText("想使用日程表来让{name}自动工作要签署工作中介".Translate(), Main);
					flag = true;
					break;
				default:
					message = "在互动里可以打开访客表功能邀请其他桌宠来玩".Translate();
					flag = true;
					break;
				case 30:
					message = ConvertQuestionText("你的桌宠名叫{name}".Translate());
					flag = true;
					break;
				case 31:
					message = string.Format(ConvertQuestionText("{name}目前已经升到{0}级啦".Translate()), GameSavesData.GameSave.Level);
					flag = true;
					break;
				case 32:
					message = string.Format(ConvertQuestionText("{name}目前已经升到{0}级啦".Translate()), GameSavesData.GameSave.Level * 10);
					flag = false;
					break;
				case 33:
					message = string.Format(ConvertQuestionText("{name}目前已经升到{0}级啦".Translate()), ((double)GameSavesData.GameSave.Level / 10.0).ToString("f1"));
					flag = false;
					break;
				case 34:
					message = string.Format(ConvertQuestionText("{name}当前的饱食度为{0}".Translate()), GameSavesData.GameSave.StrengthFood.ToString("f1"));
					flag = true;
					break;
				case 35:
					message = string.Format(ConvertQuestionText("{name}当前的饱食度为{0}".Translate()), (GameSavesData.GameSave.StrengthFood * 10.0).ToString("f1"));
					flag = false;
					break;
				case 36:
					message = string.Format(ConvertQuestionText("{name}当前的饱食度为{0}".Translate()), (GameSavesData.GameSave.StrengthFood / 10.0).ToString("f1"));
					flag = false;
					break;
				case 37:
					message = string.Format(ConvertQuestionText("{name}当前的口渴度为{0}".Translate()), GameSavesData.GameSave.StrengthDrink.ToString("f1"));
					flag = true;
					break;
				case 38:
					message = string.Format(ConvertQuestionText("{name}当前的口渴度为{0}".Translate()), (GameSavesData.GameSave.StrengthDrink * 10.0).ToString("f1"));
					flag = false;
					break;
				case 39:
					message = string.Format(ConvertQuestionText("{name}当前的口渴度为{0}".Translate()), (GameSavesData.GameSave.StrengthDrink / 10.0).ToString("f1"));
					flag = false;
					break;
				case 40:
					message = string.Format(ConvertQuestionText("{name}在更好买中购买最多的是{0}".Translate()), GetMostBoughtFoodName());
					flag = true;
					break;
				case 41:
					message = string.Format(ConvertQuestionText("{name}最常购买的正餐是{0}".Translate()), GetMostBoughtFoodName(Food.FoodType.Meal));
					flag = true;
					break;
				case 42:
					message = string.Format(ConvertQuestionText("{name}最常购买的零食是{0}".Translate()), GetMostBoughtFoodName(Food.FoodType.Snack));
					flag = true;
					break;
				case 43:
					message = string.Format(ConvertQuestionText("{name}最常购买的饮料是{0}".Translate()), GetMostBoughtFoodName(Food.FoodType.Drink));
					flag = true;
					break;
				case 44:
					message = string.Format(ConvertQuestionText("{name}最常购买的功能性物品是{0}".Translate()), GetMostBoughtFoodName(Food.FoodType.Functional));
					flag = true;
					break;
				case 45:
					message = string.Format(ConvertQuestionText("{name}最常购买的药品是{0}".Translate()), GetMostBoughtFoodName(Food.FoodType.Drug));
					flag = true;
					break;
				case 46:
					message = string.Format(ConvertQuestionText("{name}最常购买的礼品是{0}".Translate()), GetMostBoughtFoodName(Food.FoodType.Gift));
					flag = true;
					break;
				case 47:
					message = string.Format(ConvertQuestionText("{name}一共在饮料上花费了{0}".Translate()), stats[(gdbe)"stat_bb_drink"].ToString("f1"));
					flag = true;
					break;
				case 48:
					message = string.Format(ConvertQuestionText("{name}一共在饮料上花费了{0}".Translate()), (stats[(gdbe)"stat_bb_drink"] * 10.0).ToString("f1"));
					flag = false;
					break;
				case 49:
					message = string.Format(ConvertQuestionText("{name}一共在饮料上花费了{0}".Translate()), (stats[(gdbe)"stat_bb_drink"] / 10.0).ToString("f1"));
					flag = false;
					break;
				case 50:
					message = string.Format(ConvertQuestionText("{name}一共在药品上花费了{0}".Translate()), stats[(gdbe)"stat_bb_drug"].ToString("f0"));
					flag = true;
					break;
				case 51:
					message = string.Format(ConvertQuestionText("{name}一共在药品上花费了{0}".Translate()), (stats[(gdbe)"stat_bb_drug"] * 10.0).ToString("f0"));
					flag = false;
					break;
				case 52:
					message = string.Format(ConvertQuestionText("{name}一共在药品上花费了{0}".Translate()), (stats[(gdbe)"stat_bb_drug"] / 10.0).ToString("f1"));
					flag = false;
					break;
				case 53:
					message = string.Format(ConvertQuestionText("{name}通过药品获得了{0}点经验".Translate()), stats[(gdbe)"stat_bb_drug_exp"].ToString("f1"));
					flag = true;
					break;
				case 54:
					message = string.Format(ConvertQuestionText("{name}通过药品获得了{0}点经验".Translate()), (stats[(gdbe)"stat_bb_drug_exp"] * 10.0).ToString("f1"));
					flag = false;
					break;
				case 55:
					message = string.Format(ConvertQuestionText("{name}通过药品获得了{0}点经验".Translate()), (stats[(gdbe)"stat_bb_drug_exp"] / 10.0).ToString("f1"));
					flag = false;
					break;
				case 56:
					message = string.Format(ConvertQuestionText("{name}一共在礼物上花费了{0}".Translate()), stats[(gdbe)"stat_bb_gift"].ToString("f1"));
					flag = true;
					break;
				case 57:
					message = string.Format(ConvertQuestionText("{name}一共在礼物上花费了{0}".Translate()), (stats[(gdbe)"stat_bb_gift"] * 10.0).ToString("f1"));
					flag = false;
					break;
				case 58:
					message = string.Format(ConvertQuestionText("{name}一共在礼物上花费了{0}".Translate()), (stats[(gdbe)"stat_bb_gift"] / 10.0).ToString("f1"));
					flag = false;
					break;
				case 59:
					message = string.Format(ConvertQuestionText("{name}一共在正餐上花费了{0}".Translate()), stats[(gdbe)"stat_bb_meal"].ToString("f1"));
					flag = true;
					break;
				case 60:
					message = string.Format(ConvertQuestionText("{name}一共在正餐上花费了{0}".Translate()), (stats[(gdbe)"stat_bb_meal"] * 10.0).ToString("f1"));
					flag = false;
					break;
				case 61:
					message = string.Format(ConvertQuestionText("{name}一共在正餐上花费了{0}".Translate()), (stats[(gdbe)"stat_bb_meal"] / 10.0).ToString("f1"));
					flag = false;
					break;
				case 62:
					message = string.Format(ConvertQuestionText("{name}一共在零食上花费了{0}".Translate()), stats[(gdbe)"stat_bb_snack"].ToString("f1"));
					flag = true;
					break;
				case 63:
					message = string.Format(ConvertQuestionText("{name}一共在零食上花费了{0}".Translate()), (stats[(gdbe)"stat_bb_snack"] * 10.0).ToString("f1"));
					flag = false;
					break;
				case 64:
					message = string.Format(ConvertQuestionText("{name}一共在零食上花费了{0}".Translate()), (stats[(gdbe)"stat_bb_snack"] / 10.0).ToString("f1"));
					flag = false;
					break;
				case 65:
					message = string.Format(ConvertQuestionText("{name}在更好买中累计花费了{0}".Translate()), stats[(gdbe)"stat_betterbuy"].ToString("f0"));
					flag = true;
					break;
				case 66:
					message = string.Format(ConvertQuestionText("{name}在更好买中累计花费了{0}".Translate()), (stats[(gdbe)"stat_betterbuy"] * 10.0).ToString("f0"));
					flag = false;
					break;
				case 67:
					message = string.Format(ConvertQuestionText("{name}在更好买中累计花费了{0}".Translate()), (stats[(gdbe)"stat_betterbuy"] / 10.0).ToString("f1"));
					flag = false;
					break;
				case 68:
					message = string.Format(ConvertQuestionText("{name}已经移动了足足{0}".Translate()), winCharacterPanel.px_tocm(stats[(gi64)"stat_move_length"]));
					flag = true;
					break;
				case 69:
					message = string.Format(ConvertQuestionText("{name}已经移动了足足{0}".Translate()), winCharacterPanel.px_tocm(stats[(gi64)"stat_move_length"] * 100));
					flag = false;
					break;
				case 70:
					message = string.Format(ConvertQuestionText("{name}已经移动了足足{0}".Translate()), winCharacterPanel.px_tocm(stats[(gi64)"stat_move_length"] / 100));
					flag = false;
					break;
				case 71:
					message = string.Format(ConvertQuestionText("{name}跟着音乐跳了{0}次舞".Translate()), stats[(gint)"stat_music"]);
					flag = true;
					break;
				case 72:
					message = string.Format(ConvertQuestionText("{name}跟着音乐跳了{0}次舞".Translate()), stats[(gint)"stat_music"] * 10);
					flag = false;
					break;
				case 73:
					message = string.Format(ConvertQuestionText("{name}跟着音乐跳了{0}次舞".Translate()), stats[(gint)"stat_music"] / 10);
					flag = false;
					break;
				case 74:
					message = string.Format(ConvertQuestionText("{hostname}一共启动了{name}所在的游戏{0}次".Translate()), stats[(gint)"stat_open_times"]);
					flag = true;
					break;
				case 75:
					message = string.Format(ConvertQuestionText("{hostname}一共启动了{name}所在的游戏{0}次".Translate()), stats[(gint)"stat_open_times"] * 10);
					flag = false;
					break;
				case 76:
					message = string.Format(ConvertQuestionText("{hostname}一共启动了{name}所在的游戏{0}次".Translate()), stats[(gint)"stat_open_times"] / 10);
					flag = false;
					break;
				case 77:
					message = string.Format(ConvertQuestionText("{name}一共睡了{0}小时".Translate()), ((double)stats[(gint)"stat_sleep_time"] / 3600.0).ToString("f1"));
					flag = true;
					break;
				case 78:
					message = string.Format(ConvertQuestionText("{name}一共睡了{0}小时".Translate()), ((double)stats[(gint)"stat_sleep_time"] / 3600.0 * 10.0).ToString("f1"));
					flag = false;
					break;
				case 79:
					message = string.Format(ConvertQuestionText("{name}一共睡了{0}小时".Translate()), ((double)stats[(gint)"stat_sleep_time"] / 3600.0 / 10.0).ToString("f1"));
					flag = false;
					break;
				case 80:
					message = string.Format(ConvertQuestionText("{name}认真学习了{0}小时".Translate()), ((double)stats[(gint)"stat_study_time"] / 3600.0).ToString("f1"));
					flag = true;
					break;
				case 81:
					message = string.Format(ConvertQuestionText("{name}认真学习了{0}小时".Translate()), ((double)stats[(gint)"stat_study_time"] / 3600.0 * 10.0).ToString("f1"));
					flag = false;
					break;
				case 82:
					message = string.Format(ConvertQuestionText("{name}认真学习了{0}小时".Translate()), ((double)stats[(gint)"stat_study_time"] / 3600.0 / 10.0).ToString("f1"));
					flag = false;
					break;
				case 83:
					message = string.Format(ConvertQuestionText("{hostname}已经陪伴{name}度过了{0}小时".Translate()), ((double)stats[(gint)"stat_total_time"] / 3600.0).ToString("f1"));
					flag = true;
					break;
				case 84:
					message = string.Format(ConvertQuestionText("{hostname}已经陪伴{name}度过了{0}小时".Translate()), ((double)stats[(gint)"stat_total_time"] / 3600.0 * 10.0).ToString("f1"));
					flag = false;
					break;
				case 85:
					message = string.Format(ConvertQuestionText("{hostname}已经陪伴{name}度过了{0}小时".Translate()), ((double)stats[(gint)"stat_total_time"] / 3600.0 / 10.0).ToString("f1"));
					flag = false;
					break;
				case 86:
					message = string.Format(ConvertQuestionText("{name}被{hostname}摸了{0}次身体".Translate()), stats[(gint)"stat_touch_body"]);
					flag = true;
					break;
				case 87:
					message = string.Format(ConvertQuestionText("{name}被{hostname}摸了{0}次身体".Translate()), stats[(gint)"stat_touch_body"] * 10);
					flag = false;
					break;
				case 88:
					message = string.Format(ConvertQuestionText("{name}被{hostname}摸了{0}次身体".Translate()), ((double)stats[(gint)"stat_touch_body"] / 10.0).ToString("f1"));
					flag = false;
					break;
				case 89:
					message = string.Format(ConvertQuestionText("{name}被{hostname}摸了{0}次头".Translate()), stats[(gint)"stat_touch_head"]);
					flag = true;
					break;
				case 90:
					message = string.Format(ConvertQuestionText("{name}被{hostname}摸了{0}次头".Translate()), stats[(gint)"stat_touch_head"] * 10);
					flag = false;
					break;
				case 91:
					message = string.Format(ConvertQuestionText("{name}被{hostname}摸了{0}次头".Translate()), ((double)stats[(gint)"stat_touch_head"] / 10.0).ToString("f1"));
					flag = false;
					break;
				case 92:
					message = string.Format(ConvertQuestionText("{name}勤勤恳恳地工作了{0}小时".Translate()), ((double)stats[(gint)"stat_work_time"] / 60.0).ToString("f1"));
					flag = true;
					break;
				case 93:
					message = string.Format(ConvertQuestionText("{name}勤勤恳恳地工作了{0}小时".Translate()), ((double)stats[(gint)"stat_work_time"] / 60.0 * 10.0).ToString("f1"));
					flag = false;
					break;
				case 94:
					message = string.Format(ConvertQuestionText("{name}勤勤恳恳地工作了{0}小时".Translate()), ((double)stats[(gint)"stat_work_time"] / 60.0 / 10.0).ToString("f1"));
					flag = false;
					break;
				}
				if (MessageBoxX.Show(message, "生日蛋糕提问!".Translate(), MessageBoxButton.YesNo) == MessageBoxResult.Yes == flag)
				{
					Food food = obj.Clone();
					food.Name = "双份蛋糕".Translate();
					TakeItem(food);
					Main.LabelDisplayShow("答对啦! 奖励双份蛋糕!".Translate(), 4000);
				}
				else
				{
					Task.Run(() =>
					{
						Thread.Sleep(5000);
						switch (Function.Rnd.Next(11))
						{
						case 0:
						{
							int num4 = (int)Math.Min(GameSavesData.GameSave.Money / 100.0, Function.Rnd.Next(GameSavesData.GameSave.Level * 10));
							GameSavesData.GameSave.Money -= num4;
							GameSavesData.Data["loss"][(gint)"money"] += num4;
							Main.LabelDisplayShowChangeNumber(IText.ConverText("{name}偷偷藏零花钱了".Translate(), Main), num4, 0.0, 4000);
							break;
						}
						case 1:
						{
							int num2 = (int)Math.Min(GameSavesData.GameSave.Exp / 100.0, Function.Rnd.Next(GameSavesData.GameSave.Level * 50));
							GameSavesData.GameSave.Exp -= num2;
							GameSavesData.Data["loss"][(gint)"exp"] += num2;
							Main.LabelDisplayShowChangeNumber(IText.ConverText("{name}变聪明了".Translate(), Main), num2, 0.0, 4000);
							break;
						}
						case 2:
						{
							double num3 = Math.Min(GameSavesData.GameSave.StrengthFood, Math.Max(1.0, Math.Ceiling(GameSavesData.GameSave.StrengthMax * 0.2)));
							GameSavesData.GameSave.StrengthChangeFood(0.0 - num3);
							GameSavesData.GameSave.Mode = GameSavesData.GameSave.CalMode();
							Main.LabelDisplayShowChangeNumber(IText.ConverText("{name}想吃东西了".Translate(), Main), num3, 0.0, 4000);
							break;
						}
						case 3:
						{
							double num5 = Math.Min(GameSavesData.GameSave.StrengthDrink, Math.Max(1.0, Math.Ceiling(GameSavesData.GameSave.StrengthMax * 0.2)));
							GameSavesData.GameSave.StrengthChangeDrink(0.0 - num5);
							GameSavesData.GameSave.Mode = GameSavesData.GameSave.CalMode();
							Main.LabelDisplayShowChangeNumber(IText.ConverText("{name}想喝东西了".Translate(), Main), num5, 0.0, 4000);
							break;
						}
						case 4:
							Main.Display((Function.Rnd.Next(2) == 0) ? GraphInfo.GraphType.StartUP : GraphInfo.GraphType.Shutdown, GraphInfo.AnimatType.Single, Main.DisplayToNomal);
							Main.LabelDisplayShowChangeNumber(IText.ConverText("{name}假装逃跑了".Translate(), Main), 0.0, 0.0, 4000);
							break;
						case 5:
						{
							List<Food> list3 = Foods.FindAll((Food x) => x.Price >= 2.0 && x.Health >= -5.0 && x.Exp >= -10 && x.Likability >= 0.0 && !x.IsOverLoad());
							if (list3.Count != 0)
							{
								Food food2 = list3[Function.Rnd.Next(list3.Count)];
								Main.Display(food2.GetGraph(), food2.ImageSource, Main.DisplayToNomal);
								Main.LabelDisplayShowChangeNumber(IText.ConverText("{name}假装偷吃了".Translate(), Main), 0.0, 0.0, 4000);
							}
							break;
						}
						case 6:
							Main.DisplaySleep();
							Main.LabelDisplayShowChangeNumber(IText.ConverText("{name}假装睡觉了".Translate(), Main), 0.0, 0.0, 4000);
							break;
						case 7:
							DisplayWorkLikeAnimation(GraphHelper.Work.WorkType.Work);
							Main.LabelDisplayShowChangeNumber(IText.ConverText("{name}假装工作了".Translate(), Main), 0.0, 0.0, 4000);
							break;
						case 8:
							DisplayWorkLikeAnimation(GraphHelper.Work.WorkType.Study);
							Main.LabelDisplayShowChangeNumber(IText.ConverText("{name}假装学习了".Translate(), Main), 0.0, 0.0, 4000);
							break;
						case 9:
							DisplayWorkLikeAnimation(GraphHelper.Work.WorkType.Play);
							Main.LabelDisplayShowChangeNumber(IText.ConverText("{name}假装去玩了".Translate(), Main), 0.0, 0.0, 4000);
							break;
						default:
							if (!Main.DisplayMove())
							{
								Main.DisplayToNomal();
							}
							Main.LabelDisplayShowChangeNumber(IText.ConverText("{name}跑掉了".Translate(), Main), 0.0, 0.0, 4000);
							break;
						}
					});
				}
			}
		}
		else
		{
			obj.Exp = GameSavesData.GameSave.Level;
			obj.Likability = GameSavesData.GameSave.LikabilityMax / 20.0;
			obj.StrengthDrink = GameSavesData.GameSave.StrengthMax / 20.0;
			obj.StrengthFood = GameSavesData.GameSave.StrengthMax / 20.0;
			obj.isoverload = false;
			obj.Price = (int)Math.Max(0.0, obj.RealPrice * 0.5);
			switch (Function.Rnd.Next(15))
			{
			case 1:
			case 2:
			case 3:
				GameSavesData.GameSave.Strength = GameSavesData.GameSave.StrengthMax;
				Main.LabelDisplayShow("{0}充满抛瓦!".Translate(GameSavesData.GameSave.Name), 3000);
				break;
			case 4:
			case 5:
				GameSavesData.GameSave.Feeling = GameSavesData.GameSave.FeelingMax;
				Main.LabelDisplayShow("{0}今天也是好心情!".Translate(GameSavesData.GameSave.Name), 3000);
				break;
			case 6:
			case 7:
				GameSavesData.GameSave.StrengthFood = GameSavesData.GameSave.StrengthMax;
				Main.LabelDisplayShow("{0}吃饱了!".Translate(GameSavesData.GameSave.Name), 3000);
				break;
			case 8:
			case 9:
				GameSavesData.GameSave.StrengthDrink = GameSavesData.GameSave.StrengthMax;
				Main.LabelDisplayShow("{0}加满水了!".Translate(GameSavesData.GameSave.Name), 3000);
				break;
			case 10:
			{
				int num = (Function.Rnd.Next(GameSavesData.GameSave.LevelUpNeed() * (GameSavesData.GameSave.LevelMax + 1)) / 200 + 1) * 100;
				GameSavesData.GameSave.Exp += num;
				Main.LabelDisplayShow("{0}经验 +{1} 告辞".Translate(GameSavesData.GameSave.Name, num.ToString("N0")), 4000);
				break;
			}
			case 11:
			{
				int num = (Function.Rnd.Next(GameSavesData.GameSave.LevelUpNeed() * (GameSavesData.GameSave.LevelMax + 1)) / 500 + 1) * 10;
				GameSavesData.GameSave.Exp += num;
				Main.LabelDisplayShow("{0}在马路边捡到{1}金钱".Translate(GameSavesData.GameSave.Name, num.ToString("N0")), 4000);
				break;
			}
			case 12:
			{
				if (Function.Rnd.Next(3) != 0)
				{
					int num = Function.Rnd.Next((int)GameSavesData.GameSave.LikabilityMax / 25) + 1;
					GameSavesData.GameSave.Likability += num;
					Main.LabelDisplayShow("{0}更喜欢{1}了".Translate(GameSavesData.GameSave.Name, GameSavesData.GameSave.HostName), 4000);
					break;
				}
				List<Photo> list = Photos.FindAll((Photo x) => !x.IsUnlock && !x.UnlockAble.Lock);
				if (list.Count > 0)
				{
					List<Photo> list2 = list.FindAll((Photo x) => x.UnlockAble.Time.HasValue || x.UnlockAble.Date.HasValue || x.UnlockAble.Holiday != Photo.UnlockCondition.HolidayType.None);
					if (list2.Count > 0)
					{
						list = list2;
					}
					else
					{
						list2 = list.FindAll((Photo x) => !x.UnlockAble.SellBoth && (x.UnlockAble.Feeling > 10 || x.UnlockAble.Likability >= 10 || x.UnlockAble.Money >= 10));
						if (list2.Count > 0)
						{
							list = list2;
						}
					}
					Photo photo = list[Function.Rnd.Next(list.Count)];
					photo.Unlock(this);
					Main.LabelDisplayShow("{0}收到了新照片".Translate(GameSavesData.GameSave.Name) + "\n" + photo.Name, 4000);
					break;
				}
				goto case 11;
			}
			default:
				Main.LabelDisplayShow("{0}获得了谢谢惠顾".Translate(GameSavesData.GameSave.Name), 4000);
				break;
			}
		}
		LastTakeItemTime = DateTime.Now;
		string ConvertQuestionText(string text)
		{
			return IText.ConverText(text.Replace("{hostname}", hostName), Main);
		}
		void DisplayWorkLikeAnimation(GraphHelper.Work.WorkType workType)
		{
			List<GraphHelper.Work> list3 = Core.Graph.GraphConfig.Works.FindAll((GraphHelper.Work x) => x.Type == workType);
			if (list3.Count == 0)
			{
				Main.DisplayToNomal();
			}
			else
			{
				Main.Display(list3[Function.Rnd.Next(list3.Count)].Graph, GraphInfo.AnimatType.A_Start, (string x) =>
				{
					Main.DisplayBLoopingToNomal(x, 20);
				});
			}
		}
		int GetBuyCount(Food food2)
		{
			if (stats.Data.TryGetValue("buy_" + food2.Name, out SetObject value) && value != null)
			{
				return (int)value;
			}
			return 0;
		}
		string GetMostBoughtFoodName(Food.FoodType? type = null)
		{
			IEnumerable<Food> source;
			if (type.HasValue)
			{
				source = Foods.Where((Food x) => x.Type == type.Value);
			}
			else
			{
				IEnumerable<Food> foods = Foods;
				source = foods;
			}
			return source.OrderByDescending(GetBuyCount).FirstOrDefault()?.TranslateName ?? "";
		}
	}

	private void InitializeEvaluationStatistics()
	{
		if (!evaluationStatisticsInitialized)
		{
			evaluationStatisticsInitialized = true;
			ResetEvaluationSessionStatistics();
			Main.FunctionSpendHandle += EvaluationStatisticsCalHandle;
			Main.Event_WorkStart += EvaluationStatistics_WorkStart;
			Main.Event_WorkEnd += EvaluationStatistics_WorkEnd;
		}
	}

	private void ResetEvaluationSessionStatistics()
	{
		evaluationSessionSeconds = 0L;
		RegisterEvaluationActiveDay(DateTime.Now.Date);
	}

	private void EvaluationStatisticsCalHandle()
	{
		Statistics statistics = GameSavesData.Statistics;
		int num = Math.Max(1, (int)Set.LogicInterval);
		DateTime date = DateTime.Now.Date;
		RegisterEvaluationActiveDay(date);
		evaluationSessionSeconds += num;
		if (evaluationSessionSeconds > statistics[(gi64)"eval_longest_session_seconds"])
		{
			statistics[(gi64)"eval_longest_session_seconds"] = evaluationSessionSeconds;
		}
		statistics[(gi64)$"eval_day_{date:yyyyMMdd}"] += num;
		statistics[(gi64)$"eval_month_{date:yyyyMM}"] += num;
		statistics[(gi64)"eval_recent_7_days_seconds"] = SumEvaluationDailySeconds(date, 7);
		statistics[(gi64)"eval_recent_30_days_seconds"] = SumEvaluationDailySeconds(date, 30);
	}

	private long SumEvaluationDailySeconds(DateTime today, int days)
	{
		long num = 0L;
		for (int i = 0; i < days; i++)
		{
			num += GameSavesData.Statistics[(gi64)$"eval_day_{today.AddDays(-i):yyyyMMdd}"];
		}
		return num;
	}

	private void RegisterEvaluationActiveDay(DateTime today)
	{
		Statistics statistics = GameSavesData.Statistics;
		int num = int.Parse($"{today:yyyyMMdd}");
		if (statistics[(gint)"eval_last_active_day"] == num)
		{
			return;
		}
		int num2 = int.Parse($"{today.AddDays(-1.0):yyyyMMdd}");
		int num3 = ((statistics[(gint)"eval_last_active_day"] != num2) ? 1 : (statistics[(gint)"eval_active_streak"] + 1));
		statistics[(gint)"eval_last_active_day"] = num;
		statistics[(gint)"eval_active_days"]++;
		statistics[(gint)"eval_active_streak"] = num3;
		statistics[(gint)"eval_longest_active_streak"] = Math.Max(statistics[(gint)"eval_longest_active_streak"], num3);
		int num4 = int.Parse($"{today.AddDays(-30.0):yyyyMMdd}");
		foreach (string item in statistics.Data.Keys.Where((string x) => x.StartsWith("eval_day_", StringComparison.Ordinal)).ToList())
		{
			if (int.TryParse(item.Substring("eval_day_".Length), out var result) && result < num4)
			{
				statistics.Data.Remove(item);
			}
		}
	}

	private void EvaluationStatistics_WorkStart(GraphHelper.Work work)
	{
		Statistics statistics = GameSavesData.Statistics;
		string text = ((work.Type == GraphHelper.Work.WorkType.Work) ? "work" : "study");
		statistics[(gint)("eval_" + text + "_started")]++;
		statistics[(gint)("eval_" + text + "_project_" + Uri.EscapeDataString(work.Name))]++;
		UpdateEvaluationCompletionRate(text);
	}

	private void EvaluationStatistics_WorkEnd(WorkTimer.FinishWorkInfo info)
	{
		Statistics statistics = GameSavesData.Statistics;
		string text = ((info.work.Type == GraphHelper.Work.WorkType.Work) ? "work" : "study");
		if (info.Reason == WorkTimer.FinishWorkInfo.StopReason.TimeFinish)
		{
			statistics[(gint)("eval_" + text + "_completed")]++;
		}
		UpdateEvaluationCompletionRate(text);
		double num = info.count;
		if (info.Reason != WorkTimer.FinishWorkInfo.StopReason.TimeFinish)
		{
			double num2 = 1.0 + info.work.FinishBonus;
			if (num2 > 0.0)
			{
				num /= num2;
			}
		}
		statistics[(gdbe)((text == "work") ? "eval_work_total_money" : "eval_study_total_exp")] += num;
	}

	private void UpdateEvaluationCompletionRate(string type)
	{
		Statistics statistics = GameSavesData.Statistics;
		int num = statistics[(gint)("eval_" + type + "_started")];
		int num2 = statistics[(gint)("eval_" + type + "_completed")];
		statistics[(gdbe)("eval_" + type + "_completion_rate")] = ((num > 0) ? ((double)num2 / (double)num) : 0.0);
	}

	public void CheckGalleryUnlock()
	{
		List<Photo> list = Photos.FindAll((Photo x) => !x.IsUnlock && !x.UnlockAble.SellBoth && x.UnlockAble.Check(GameSavesData));
		if (list.Count == 0)
		{
			return;
		}
		StringBuilder sb = new StringBuilder();
		foreach (Photo item in list)
		{
			sb.Append(", ");
			item.Unlock(this);
			sb.Append(item.TranslateName);
		}
		ActivityLogs.Add(new ActivityLog("photo_unlock", sb.ToString().AsSpan(2).ToString()));
		Dispatcher.Invoke(() => NoticeBox.Show(string.Concat(sb.ToString().AsSpan(2), "\n", "以上照片已解锁".Translate()), "新的照片已解锁".Translate(), Panuon.WPF.UI.MessageBoxIcon.Info, canClose: true, 5000));
	}

	public async Task<string> GenerateAuthKey()
	{
		if (!IsSteamUser)
		{
			return string.Empty;
		}
		await authKeyLock.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			if (authKeyTicket == null || authKeyTicket.Handle == 0)
			{
				authKeyTicket = await SteamUser.GetAuthTicketForWebApiAsync("VPet").ConfigureAwait(continueOnCapturedContext: false);
			}
			byte[] array = authKeyTicket?.Data;
			return (array != null && array.Length > 0) ? Convert.ToHexString(array) : string.Empty;
		}
		catch
		{
			Dispatcher.Invoke(() => MessageBoxX.Show("Steam 身份验证失败，请稍后重试".Translate()));
			return string.Empty;
		}
		finally
		{
			authKeyLock.Release();
		}
	}

	public void ItemsAdd(VPet_Simulator.Windows.Interface.Item item)
	{
		VPet_Simulator.Windows.Interface.Item item2 = Items.Find((VPet_Simulator.Windows.Interface.Item x) => x.Name == item.Name);
		if (item2 != null)
		{
			item2.Count += item.Count;
		}
		else
		{
			Items.Add(item);
		}
	}

	public void AddEffect(string sourcekey, int time, string? source)
	{
		if (string.IsNullOrWhiteSpace(sourcekey) || time <= 0)
		{
			return;
		}
		DateTime dateTime = DateTime.Now.AddHours(time);
		List<Buff.Effect> list = new List<Buff.Effect>();
		foreach (string key in sourcekey.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct())
		{
			Buff.Effect effect = BuffEffects.Find((Buff.Effect effect4) => effect4.SourceKey == key);
			if (effect == null)
			{
				continue;
			}
			Buff.Effect effect2 = null;
			int num = 0;
			for (int num2 = 0; num2 < Buff.Effects.Count; num2++)
			{
				Buff.Effect effect3 = Buff.Effects[num2];
				if (!(effect3.SourceKey != key))
				{
					num++;
					if (effect2 == null || effect3.EndTime > effect2.EndTime)
					{
						effect2 = effect3;
					}
				}
			}
			if (effect2 != null && effect2.EndTime >= dateTime)
			{
				if (num > 1)
				{
					list.Add(effect2);
				}
				continue;
			}
			list.Add(new Buff.Effect
			{
				SourceKey = effect.SourceKey,
				EndTime = dateTime,
				Description = effect.Description,
				Source = (source ?? effect.Source),
				Name = effect.Name,
				Icon = effect.Icon,
				IsDebuff = effect.IsDebuff,
				Activity = effect.Activity,
				Reward = effect.Reward,
				Strength = effect.Strength,
				Food = effect.Food,
				Drink = effect.Drink,
				Feeling = effect.Feeling,
				Health = effect.Health,
				Money = effect.Money,
				Experience = effect.Experience,
				Likability = effect.Likability,
				StrengthCost = effect.StrengthCost,
				FoodCost = effect.FoodCost,
				DrinkCost = effect.DrinkCost,
				FeelingCost = effect.FeelingCost,
				HealthCost = effect.HealthCost,
				StrengthMax = effect.StrengthMax,
				FeelingMax = effect.FeelingMax,
				EmptyString = effect.EmptyString
			});
		}
		if (list.Count > 0)
		{
			Buff.Update(list);
		}
	}
}
