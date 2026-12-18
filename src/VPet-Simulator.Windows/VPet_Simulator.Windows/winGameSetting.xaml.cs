using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LinePutScript;
using LinePutScript.Dictionary;
using LinePutScript.Localization.WPF;
using Panuon.WPF;
using Panuon.WPF.UI;
using Steamworks;
using Steamworks.Data;
using Steamworks.Ugc;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows;

public partial class winGameSetting : WindowX, IComponentConnector
{
	private class ModInfo
	{
		public CoreMOD? CoreMod { get; }

		public int LoadOrder { get; }

		public string Name { get; }

		public string Author { get; }

		public long AuthorID { get; }

		public ulong ItemID { get; }

		public string Intro { get; }

		public DirectoryInfo Path { get; }

		public int GameVer { get; }

		public int Ver { get; }

		public HashSet<string> Tag { get; }

		public bool IsLoaded => CoreMod != null;

		public bool IsPlugin => Tag.Contains("plugin");

		private ModInfo(CoreMOD? coreMod, int loadOrder, string name, string author, long authorID, ulong itemID, string intro, DirectoryInfo path, int gameVer, int ver, HashSet<string> tag)
		{
			CoreMod = coreMod;
			LoadOrder = loadOrder;
			Name = name;
			Author = author;
			AuthorID = authorID;
			ItemID = itemID;
			Intro = intro;
			Path = path;
			GameVer = gameVer;
			Ver = ver;
			Tag = tag;
		}

		public bool MatchesSearch(string? searchText)
		{
			if (string.IsNullOrWhiteSpace(searchText))
			{
				return true;
			}
			string[] array = searchText.Split(new char[5] { ' ', '\t', '\\', '/', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
			if (array.Length == 0)
			{
				return true;
			}
			string text = string.Join(" ", Tag.Select((string x) => x.Translate()));
			string searchPool = string.Join("\n", new string[6]
			{
				Name,
				Name.Translate(),
				Intro,
				Intro.Translate(),
				Author,
				text
			});
			return array.Any((string term) => searchPool.Contains(term, StringComparison.OrdinalIgnoreCase));
		}

		public static ModInfo FromCoreMod(CoreMOD mod, int loadOrder)
		{
			long authorID = ((mod.sAuthorID > 0) ? mod.sAuthorID : mod.AuthorID);
			ulong itemID = ((mod.sItemID > 0) ? checked((ulong)mod.sItemID) : mod.ItemID);
			return new ModInfo(mod, loadOrder, mod.Name, mod.Author, authorID, itemID, mod.Intro, mod.Path, mod.GameVer, mod.Ver, new HashSet<string>(mod.Tag));
		}

		public static ModInfo FromDirectory(DirectoryInfo directory, long workshopAuthorId = 0L, ulong workshopItemId = 0uL)
		{
			string text = directory.Name;
			string author = string.Empty;
			long authorID = 0L;
			ulong result = 0uL;
			string intro = string.Empty;
			int gameVer = 0;
			int ver = 0;
			HashSet<string> hashSet = new HashSet<string>();
			foreach (DirectoryInfo item in directory.EnumerateDirectories())
			{
				hashSet.Add(item.Name.ToLowerInvariant());
			}
			string path = System.IO.Path.Combine(directory.FullName, "info.lps");
			if (File.Exists(path))
			{
				try
				{
					LpsDocument lpsDocument = new LpsDocument(File.ReadAllText(path));
					text = lpsDocument.FindLine("vupmod")?.Info ?? text;
					intro = lpsDocument.FindLine("intro")?.Info ?? string.Empty;
					gameVer = lpsDocument.FindSub("gamever")?.InfoToInt ?? 0;
					ver = lpsDocument.FindSub("ver")?.InfoToInt ?? 0;
					author = lpsDocument.FindSub("author")?.Info.Split('[').FirstOrDefault() ?? string.Empty;
					authorID = lpsDocument.FindLine("authorid")?.InfoToInt64 ?? 0;
					string text2 = lpsDocument.FindLine("itemid")?.info;
					if (!string.IsNullOrWhiteSpace(text2))
					{
						ulong.TryParse(text2, out result);
					}
				}
				catch
				{
				}
			}
			if (workshopAuthorId > 0)
			{
				authorID = workshopAuthorId;
			}
			if (workshopItemId != 0)
			{
				result = workshopItemId;
			}
			return new ModInfo(null, int.MaxValue, text, author, authorID, result, intro, directory, gameVer, ver, hashSet);
		}
	}

	private class ProgressClass : IProgress<float>
	{
		private float lastvalue;

		private System.Windows.Controls.ProgressBar pb;

		public ProgressClass(System.Windows.Controls.ProgressBar p)
		{
			pb = p;
		}

		public void Report(float value)
		{
			if (!(lastvalue >= value))
			{
				lastvalue = value;
				pb.Dispatcher.Invoke(() =>
				{
					pb.Value = (int)(lastvalue * 100f);
				});
			}
		}
	}

	private MainWindow mw;

	private bool AllowChange;

	public List<ListBoxItem> ListMenuItems = new List<ListBoxItem>();

	private readonly List<ModInfo> modInfos = new List<ModInfo>();

	private readonly Dictionary<string, string?> workshopVerificationErrors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, Task<string?>> workshopVerificationTasks = new Dictionary<string, Task<string>>(StringComparer.OrdinalIgnoreCase);

	private ModInfo? selectedModInfo;

	private int workshopVerificationRequestId;

	private CoreMOD? mod;

	private bool isWorkshopRefreshing;

	private CancellationTokenSource? pluginCheck;

	internal static FieldInfo? leftGetter;

	internal static FieldInfo? topGetter;

	private int petboxbef;

	private DispatcherTimer voicetimer;

	public winGameSetting(MainWindow mw)
	{
		this.mw = mw;
		InitializeComponent();
		mod = mw.CoreMODs[0];
		Title = "设置".Translate() + " " + mw.PrefixSave;
		SettingMenuWidth.Width = new GridLength(LocalizeCore.GetDouble("SettingMenuWidth", 150.0));
		TopMostBox.IsChecked = mw.Set.TopMost;
		if (mw.Set.IsBiggerScreen)
		{
			FullScreenBox.IsChecked = true;
			ZoomSlider.Maximum = 8.0;
		}
		else
		{
			FullScreenBox.IsChecked = false;
			ZoomSlider.Maximum = 3.0;
		}
		ZoomSlider.Value = mw.Set.ZoomLevel * 2.0;
		CalFunctionBox.IsChecked = mw.Set.EnableFunction;
		CalSlider.Value = mw.Set.LogicInterval;
		InteractionSlider.Value = mw.Set.InteractionCycle;
		MoveEventBox.IsChecked = mw.Set.AllowMove;
		SmartMoveEventBox.IsChecked = mw.Set.SmartMove;
		AutoChangeWindowEvent.IsChecked = mw.Set.AutoChangeWindow;
		PressLengthSlider.Value = (double)mw.Set.PressLength / 1000.0;
		SwitchMsgOut.IsChecked = mw.Set.MessageBarOutside;
		SwitchHideFromTaskControl.IsChecked = mw.Set.HideFromTaskControl;
		ConsoleBox.IsChecked = mw.Set.DeBug;
		StartUpBox.IsChecked = mw.Set.StartUPBoot;
		StartUpSteamBox.IsChecked = mw.Set.StartUPBootSteam;
		TextBoxPetName.Text = mw.Core.Save.Name;
		foreach (PetLoader pet in mw.Pets)
		{
			PetBox.Items.Add(pet.Name.Translate());
		}
		int num = mw.Pets.FindIndex((PetLoader x) => x.Name == mw.Set.PetGraph);
		if (num == -1)
		{
			num = 0;
		}
		PetBox.SelectedIndex = num;
		petboxbef = num;
		PetIntor.Text = mw.Pets[num].Intor.Translate();
		TextBoxStartUpX.Text = mw.Set.StartRecordPoint.X.ToString();
		TextBoxStartUpY.Text = mw.Set.StartRecordPoint.Y.ToString();
		numBackupSaveMaxNum.Value = mw.Set.BackupSaveMaxNum;
		combCalFunState.SelectedIndex = (int)mw.Set.CalFunState;
		combCalFunState.IsEnabled = !mw.Set.EnableFunction;
		TextBoxHostBDay.MaxDateTime = DateTime.Now;
		TextBoxHostBDay.SelectedDateTime = mw.GameSavesData.GetDateTime("HostBDay", mw.GameSavesData[(gdat)"birthday"]);
		TextBoxHostName.Text = mw.GameSavesData.GameSave.HostName;
		CalTimeInteraction();
		swAutoCal.IsChecked = !mw.Set["gameconfig"].GetBool("noAutoCal");
		LoadMutiUI();
		LanguageBox.Items.Add("null");
		string[] availableCultures = LocalizeCore.AvailableCultures;
		foreach (string newItem in availableCultures)
		{
			LanguageBox.Items.Add(newItem);
		}
		LanguageBox.SelectedItem = LocalizeCore.CurrentCulture;
		HitThroughBox.IsChecked = mw.Set.HitThrough;
		PetHelperBox.IsChecked = mw.Set.PetHelper;
		if (mw.Set.StartRecordLast)
		{
			StartPlace.IsChecked = true;
			TextBoxStartUpX.IsEnabled = false;
			TextBoxStartUpY.IsEnabled = false;
			BtnStartUpGet.IsEnabled = false;
		}
		else
		{
			StartPlace.IsChecked = false;
			TextBoxStartUpX.IsEnabled = true;
			TextBoxStartUpY.IsEnabled = true;
			BtnStartUpGet.IsEnabled = true;
		}
		if (mw.Set.Diagnosis)
		{
			RBDiagnosisYES.IsChecked = true;
		}
		else
		{
			RBDiagnosisNO.IsChecked = true;
		}
		int num3 = new List<int> { 200, 500, 1000, 2000, 5000, 10000, 20000 }.IndexOf(mw.Set.DiagnosisInterval);
		if (num3 == -1)
		{
			num3 = 1;
		}
		CBDiagnosis.SelectedIndex = num3;
		foreach (ComboBoxItem item in (IEnumerable)CBAutoSave.Items)
		{
			if ((int)item.Tag == mw.Set.AutoSaveInterval)
			{
				CBAutoSave.SelectedItem = item;
				break;
			}
		}
		foreach (ComboBoxItem item2 in (IEnumerable)CBSmartMove.Items)
		{
			if ((int)item2.Tag == mw.Set.SmartMoveInterval)
			{
				CBSmartMove.SelectedItem = item2;
				break;
			}
		}
		foreach (IFont font in mw.Fonts)
		{
			FontBox.Items.Add(font.TranslateName);
		}
		FontBox.SelectedIndex = mw.Fonts.FindIndex((IFont x) => x.Name == mw.Set.Font);
		foreach (Theme theme in mw.Themes)
		{
			ThemeBox.Items.Add(theme.TranslateName);
		}
		if (mw.Theme != null)
		{
			ThemeBox.SelectedItem = mw.Theme.TranslateName;
		}
		VoiceCatchSilder.Value = mw.Set.MusicCatch;
		VoiceMaxSilder.Value = mw.Set.MusicMax;
		foreach (Sub item3 in mw.Set["diy"])
		{
			StackDIY.Children.Add(new DIYViewer(item3));
		}
		SliderResolution.Maximum = Math.Min(Screen.PrimaryScreen.Bounds.Width, Screen.PrimaryScreen.Bounds.Height);
		SliderResolution.Value = mw.Set.Resolution;
		SwitchOpacityHitThrough.IsChecked = mw.Set.OpacityHitThrough;
		SwitchOpacity.IsChecked = mw.Set.OpacityMain;
		OpacitySlider.Value = mw.Set.Opacity;
		GameVerison.Content = "游戏版本".Translate() + "v" + mw.Version + " x64";
		if (mw.IsSteamUser)
		{
			runUserName.Text = SteamClient.Name;
			runActivate.Text = "已通过Steam[{0}]激活服务注册".Translate(SteamClient.SteamId.Value.ToString("x").Substring(6));
			run_BC.Text = "前往 更好买:贡献兑换".Translate();
		}
		else
		{
			runUserName.Text = Environment.UserName;
			runActivate.Text = "尚未激活 您可能需要启动Steam或去Steam上免费领个".Translate();
			btn_fixdata.Visibility = Visibility.Collapsed;
		}
		if (mw.TalkAPI.Count > 0)
		{
			foreach (ITalkAPI item4 in mw.TalkAPI)
			{
				cbChatAPISelect.Items.Add(item4.APIName.Translate());
			}
			if (mw.TalkAPIIndex != -1)
			{
				cbChatAPISelect.SelectedIndex = mw.TalkAPIIndex;
			}
		}
		else
		{
			cbChatAPISelect.Items.Add("暂无聊天API, 您可以通过订阅MOD添加".Translate());
			cbChatAPISelect.SelectedIndex = 0;
			cbChatAPISelect.IsEnabled = false;
		}
		switch (mw.Set["CGPT"][(gstr)"type"])
		{
		case "DIY":
			RBCGPTDIY.IsChecked = true;
			BtnCGPTReSet.Content = "打开 {0} 设置".Translate(mw.TalkBoxCurr?.APIName ?? "Steam Workshop");
			break;
		case "LB":
			RBCGPTUseLB.IsChecked = true;
			BtnCGPTReSet.Content = "初始化桌宠聊天程序".Translate();
			break;
		default:
			RBCGPTClose.IsChecked = true;
			BtnCGPTReSet.Content = "聊天框已关闭".Translate();
			break;
		}
		runabVer.Text = $"v{mw.Version} ({mw.version})";
		ShowModList();
		voicetimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(0.2)
		};
		voicetimer.Tick += Voicetimer_Tick;
		ListMenuItems.Add(listmenuswith("置于顶层", 0, TopMostBox));
		ListMenuItems.Add(listmenuswith("开机启动", 0, StartUpBox));
		ListMenuItems.Add(listmenuswith("宠物动画", 0, PetBox));
		ListMenuItems.Add(listmenuswith("隐藏窗口", 0, SwitchHideFromTaskControl));
		ListMenuItems.Add(listmenuswith("自动保存频率", 1, CBAutoSave));
		ListMenuItems.Add(listmenuswith("从备份中还原", 1, numBackupSaveMaxNum));
		ListMenuItems.Add(listmenuswith("聊天设置", 1, RBCGPTUseLB));
		ListMenuItems.Add(listmenuswith("游戏操作", 1, btn_cleancache));
		ListMenuItems.Add(listmenuswith("桌宠多开", 1, btn_mutidel));
		ListMenuItems.Add(listmenuswith("互动设置", 2, CalFunctionBox));
		ListMenuItems.Add(listmenuswith("计算间隔", 2, CalSlider));
		ListMenuItems.Add(listmenuswith("桌宠移动", 2, MoveEventBox));
		ListMenuItems.Add(listmenuswith("操作设置", 2, PressLengthSlider));
		ListMenuItems.Add(listmenuswith("桌宠名字", 2, TextBoxPetName));
		ListMenuItems.Add(listmenuswith("音乐识别设置", 2, VoiceMaxSilder));
		ListMenuItems.Add(listmenuswith("自定义链接", 3, btn_DIY));
		ListMenuItems.Add(listmenuswith("自动超模MOD优化", 4, swAutoCal));
		ListMenuItems.Add(listmenuswith("诊断与反馈", 4, RBDiagnosisYES));
		ListMenuItems.Add(listmenuswith("MOD管理", 5, ButtonOpenModFolder));
		ListMenuItems.Add(listmenuswith("关于", 6, ImageWHY));
		foreach (ListBoxItem listMenuItem in ListMenuItems)
		{
			ListMenu.Items.Add(listMenuItem);
		}
		AllowChange = true;
		UpdateMoveAreaText();
		ToolTipService.SetInitialShowDelay(runMODGameVerInfo, 0);
	}

	private void tb_seach_menu_textchange(object sender, TextChangedEventArgs e)
	{
		if (!AllowChange)
		{
			return;
		}
		ListMenu.Items.Clear();
		if (string.IsNullOrEmpty(tb_seach_menu.Text))
		{
			foreach (ListBoxItem listMenuItem in ListMenuItems)
			{
				ListMenu.Items.Add(listMenuItem);
			}
			return;
		}
		foreach (ListBoxItem listMenuItem2 in ListMenuItems)
		{
			if (((string)listMenuItem2.Content).Contains(tb_seach_menu.Text))
			{
				ListMenu.Items.Add(listMenuItem2);
			}
		}
	}

	private ListBoxItem listmenuswith(string content, int page, FrameworkElement element)
	{
		ListBoxItem listBoxItem = new ListBoxItem();
		listBoxItem.Content = content.Translate();
		listBoxItem.PreviewMouseLeftButtonDown += (object _, MouseButtonEventArgs _) =>
		{
			if (page >= 0 && page <= 6)
			{
				MainTab.SelectedIndex = page;
			}
			if (page == 2)
			{
				voicetimer.Start();
			}
			Task.Run(() =>
			{
				Thread.Sleep(100);
				Dispatcher.Invoke(element.BringIntoView);
			});
		};
		return listBoxItem;
	}

	private void Voicetimer_Tick(object? sender, EventArgs? e)
	{
		float num = mw.AudioPlayingVolume();
		RVoice.Text = num.ToString("p2");
		if ((double)num > mw.Set.MusicCatch)
		{
			RVoice.Foreground = new SolidColorBrush(Colors.Green);
			if ((double)num > mw.Set.MusicMax)
			{
				RVoice.FontWeight = FontWeights.Bold;
			}
			else
			{
				RVoice.FontWeight = FontWeights.Normal;
			}
		}
		else
		{
			RVoice.Foreground = Function.ResourcesBrush(Function.BrushType.PrimaryText);
		}
	}

	private IEnumerable<DirectoryInfo> GetModDirectories()
	{
		if (Directory.Exists(MainWindow.ModPath))
		{
			foreach (DirectoryInfo item in new DirectoryInfo(MainWindow.ModPath).EnumerateDirectories())
			{
				yield return item;
			}
		}
		foreach (Sub item2 in mw.Set["workshop"])
		{
			if (Directory.Exists(item2.Name))
			{
				yield return new DirectoryInfo(item2.Name);
			}
		}
	}

	private void RefreshModInfos()
	{
		modInfos.Clear();
		Dictionary<string, ModInfo> dictionary = new Dictionary<string, ModInfo>(StringComparer.OrdinalIgnoreCase);
		Dictionary<string, (long, ulong)> dictionary2 = new Dictionary<string, (long, ulong)>(StringComparer.OrdinalIgnoreCase);
		foreach (Sub item in mw.Set["workshop"])
		{
			try
			{
				string[] infos = item.GetInfos();
				if (infos.Length >= 2 && ulong.TryParse(infos[0], out var result) && ulong.TryParse(infos[1], out var result2))
				{
					dictionary2[new DirectoryInfo(item.Name).FullName] = ((long)result2, result);
				}
			}
			catch
			{
			}
		}
		for (int i = 0; i < mw.CoreMODs.Count; i++)
		{
			CoreMOD coreMOD = mw.CoreMODs[i];
			dictionary[coreMOD.Path.FullName] = ModInfo.FromCoreMod(coreMOD, i);
		}
		foreach (DirectoryInfo modDirectory in GetModDirectories())
		{
			if (File.Exists(Path.Combine(modDirectory.FullName, "info.lps")) && !dictionary.ContainsKey(modDirectory.FullName))
			{
				dictionary2.TryGetValue(modDirectory.FullName, out var value);
				dictionary[modDirectory.FullName] = ModInfo.FromDirectory(modDirectory, value.Item1, value.Item2);
			}
		}
		modInfos.AddRange((from x in dictionary.Values
			orderby mw.Set.IsOnMod(x.Name) descending, mw.Set.IsOnMod(x.Name) && x.IsLoaded descending, (!mw.Set.IsOnMod(x.Name) || !x.IsLoaded) ? int.MaxValue : x.LoadOrder, !x.Path.FullName.Contains("DLC"), !x.Author.Contains("LorisYounger")
			select x).ThenBy((ModInfo x) => x.Name, StringComparer.CurrentCultureIgnoreCase));
	}

	private void RenderModList(string? selectedPath, string? searchText)
	{
		RefreshModInfos();
		ListMod.Items.Clear();
		foreach (ModInfo item in modInfos.Where((ModInfo x) => x.MatchesSearch(searchText)).ToList())
		{
			ListBoxItem listBoxItem = (ListBoxItem)ListMod.Items[ListMod.Items.Add(new ListBoxItem())];
			listBoxItem.Padding = new Thickness(5.0, 0.0, 5.0, 0.0);
			listBoxItem.Content = item.Name;
			listBoxItem.Tag = item;
			if (!mw.Set.IsOnMod(item.Name))
			{
				listBoxItem.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 100, 100));
			}
			else if (item.GameVer / 1000 == mw.version / 1000)
			{
				listBoxItem.Foreground = Function.ResourcesBrush(Function.BrushType.PrimaryText);
			}
			else if (item.IsPlugin)
			{
				listBoxItem.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(190, 0, 0));
			}
		}
		if (ListMod.Items.Count == 0)
		{
			selectedModInfo = null;
			mod = null;
			return;
		}
		int selectedIndex = 0;
		if (!string.IsNullOrWhiteSpace(selectedPath))
		{
			for (int num = 0; num < ListMod.Items.Count; num++)
			{
				if (((ListBoxItem)ListMod.Items[num]).Tag is ModInfo modInfo && modInfo.Path.FullName.Equals(selectedPath, StringComparison.OrdinalIgnoreCase))
				{
					selectedIndex = num;
					break;
				}
			}
		}
		ListMod.SelectedIndex = selectedIndex;
	}

	private async Task RefreshWorkshopListFromSteamAsync()
	{
		if (!mw.IsSteamUser)
		{
			return;
		}
		Line_D workshop = new Line_D("workshop");
		int i = 1;
		while (true)
		{
			ResultPage? resultPage = await Query.ItemsReadyToUse.GetPageAsync(i++);
			if (!resultPage.HasValue || resultPage.Value.ResultCount == 0)
			{
				break;
			}
			foreach (Steamworks.Ugc.Item entry in resultPage.Value.Entries)
			{
				if (entry.Directory != null && !entry.IsBanned)
				{
					workshop.Add(new Sub(entry.Directory, entry.Id.Value.ToString(), entry.Owner.Id.Value.ToString()));
				}
			}
		}
		mw.Set["workshop"] = workshop;
	}

	public async void ShowModList()
	{
		if (isWorkshopRefreshing)
		{
			return;
		}
		string selectedPath = selectedModInfo?.Path.FullName;
		string searchText = tb_seach_mod.Text;
		isWorkshopRefreshing = true;
		TabModManage.IsEnabled = false;
		ButtonReLS.IsEnabled = false;
		try
		{
			await RefreshWorkshopListFromSteamAsync();
		}
		catch
		{
		}
		finally
		{
			RenderModList(selectedPath, searchText);
			ButtonReLS.IsEnabled = true;
			TabModManage.IsEnabled = true;
			isWorkshopRefreshing = false;
		}
	}

	public void ShowMod(string modname)
	{
		ModInfo modInfo = modInfos.FirstOrDefault((ModInfo x) => x.Name == modname);
		if (modInfo != null)
		{
			ShowMod(modInfo);
		}
	}

	private async void ShowMod(ModInfo modInfo)
	{
		if (selectedModInfo != modInfo)
		{
			pluginCheck?.Cancel();
		}
		selectedModInfo = modInfo;
		mod = modInfo.CoreMod;
		ShowWorkshopVerification(modInfo);
		LabelModName.Content = modInfo.Name.Translate();
		runMODAuthor.Text = modInfo.Author;
		runMODGameVer.Text = CoreMOD.INTtoVER(modInfo.GameVer);
		runMODGameVer.Foreground = Function.ResourcesBrush(Function.BrushType.PrimaryText);
		if (ImageMOD.Source is BitmapImage { StreamSource: { } streamSource })
		{
			streamSource.Dispose();
		}
		if (File.Exists(modInfo.Path.FullName + "\\icon.png"))
		{
			BitmapImage bitmapImage2 = new BitmapImage();
			bitmapImage2.BeginInit();
			try
			{
				byte[] buffer = File.ReadAllBytes(modInfo.Path.FullName + "\\icon.png");
				bitmapImage2.StreamSource = new MemoryStream(buffer);
				bitmapImage2.DecodePixelWidth = 250;
			}
			finally
			{
				bitmapImage2.EndInit();
			}
			ImageMOD.Source = bitmapImage2;
		}
		else
		{
			ImageMOD.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/TopLogo2019.PNG");
		}
		runMODGameVerInfo.Visibility = Visibility.Collapsed;
		if (modInfo.GameVer / 100 != mw.version / 100)
		{
			if (modInfo.GameVer < mw.version)
			{
				if (modInfo.GameVer / 1000 == mw.version / 1000)
				{
					runMODGameVer.Text += " (兼容)".Translate();
				}
				else
				{
					runMODGameVer.Text += " (版本低)".Translate();
					runMODGameVerInfo.Visibility = Visibility.Visible;
					if (modInfo.IsPlugin)
					{
						runMODGameVer.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(190, 0, 0));
						runMODGameVerInfo.ToolTip = "MOD对应游戏版本比当前游戏版本低, 因为包含代码插件, 可能有严重的兼容性问题.\n请联系MOD作者更新MOD".Translate() + "\nv" + CoreMOD.INTtoVER(modInfo.GameVer) + " < v" + mw.Version;
					}
					else
					{
						runMODGameVerInfo.ToolTip = "MOD对应游戏版本比当前游戏版本低, 但是游戏的兼容功能可能会生效, MOD可能可以正常使用.\n为确保最佳体验,请联系MOD作者更新MOD".Translate() + "\nv" + CoreMOD.INTtoVER(modInfo.GameVer) + " < v" + mw.Version;
					}
				}
			}
			else if (modInfo.GameVer > mw.version)
			{
				if (modInfo.GameVer / 1000 == mw.version / 1000)
				{
					runMODGameVer.Text += " (兼容)".Translate();
					runMODGameVer.Foreground = Function.ResourcesBrush(Function.BrushType.PrimaryText);
				}
				else
				{
					runMODGameVer.Text += " (版本高)".Translate();
					runMODGameVerInfo.Visibility = Visibility.Visible;
					runMODGameVer.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(190, 0, 0));
					runMODGameVerInfo.ToolTip = "MOD对应游戏版本比当前游戏版本高, 可能会有兼容性问题.\n请更新游戏".Translate() + "\nv" + CoreMOD.INTtoVER(modInfo.GameVer) + " > v" + mw.Version;
				}
			}
		}
		if (!mw.Set.IsOnMod(modInfo.Name))
		{
			LabelModName.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 100, 100));
			ButtonEnable.Foreground = Function.ResourcesBrush(Function.BrushType.DARKPrimaryDarker);
			ButtonDisEnable.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 100, 100));
			ButtonEnable.IsEnabled = true;
			ButtonDisEnable.IsEnabled = false;
		}
		else
		{
			LabelModName.Foreground = runMODGameVer.Foreground;
			ButtonDisEnable.Foreground = Function.ResourcesBrush(Function.BrushType.DARKPrimaryDarker);
			ButtonEnable.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 100, 100));
			ButtonEnable.IsEnabled = false;
			ButtonDisEnable.IsEnabled = true;
		}
		if (mw.IsSteamUser && modInfo.IsLoaded)
		{
			if (modInfo.ItemID == 1)
			{
				ButtonSteam.IsEnabled = false;
				ButtonPublish.Text = "系统自带".Translate();
				ButtonSteam.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 100, 100));
			}
			else if (modInfo.ItemID == 0L)
			{
				ButtonSteam.IsEnabled = false;
				ButtonPublish.Text = "上传至Steam".Translate();
				ButtonSteam.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 100, 100));
			}
			else
			{
				ButtonSteam.IsEnabled = true;
				ButtonPublish.Text = "更新至Steam".Translate();
				ButtonSteam.Foreground = Function.ResourcesBrush(Function.BrushType.DARKPrimaryDarker);
			}
			bool flag = modInfo.AuthorID == (long)SteamClient.SteamId.Value || modInfo.AuthorID == SteamClient.SteamId.AccountId;
			if (modInfo.ItemID != 1 && (flag || modInfo.AuthorID == 0L))
			{
				ButtonPublish.IsEnabled = true;
				ButtonPublish.Foreground = Function.ResourcesBrush(Function.BrushType.DARKPrimaryDarker);
			}
			else
			{
				ButtonPublish.IsEnabled = false;
				ButtonPublish.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 100, 100));
			}
		}
		else
		{
			ButtonSteam.IsEnabled = false;
			ButtonPublish.Text = (modInfo.IsLoaded ? "未登录".Translate() : "重启进行重新校验".Translate());
			ButtonPublish.IsEnabled = false;
			ButtonPublish.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 100, 100));
			ButtonSteam.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(100, 100, 100));
		}
		runMODVer.Text = CoreMOD.INTtoVER(modInfo.Ver);
		GameInfo.Text = modInfo.Intro.Translate();
		string text = "";
		foreach (string item in modInfo.Tag)
		{
			text = text + item.Translate() + "\n";
		}
		GameHave.Text = text;
		ButtonPluginScan.Visibility = ((!modInfo.IsPlugin) ? Visibility.Collapsed : Visibility.Visible);
		ButtonSetting.Visibility = ((mod == null || !mw.Plugins.Any((MainPlugin plugin) => plugin.PluginName == mod.Name && plugin.GetType().GetMethod("Setting").DeclaringType != typeof(MainPlugin) && plugin.GetType().Assembly.Location.Contains(mod.Path.FullName))) ? Visibility.Collapsed : Visibility.Visible);
		ButtonAllow.Visibility = Visibility.Collapsed;
		if (modInfo.IsPlugin && !mw.Set.IsPassMOD(modInfo.Name))
		{
			bool flag2 = modInfo.CoreMod?.PluginScan?.Files.Exists((WorkshopProbablyCheck.PluginFile f) => !f.Trusted) ?? (await Task.Run(() => WorkshopProbablyCheck.HasUnsignedDll(modInfo.Path)));
			if (flag2 && selectedModInfo == modInfo && !mw.Set.IsPassMOD(modInfo.Name))
			{
				ButtonAllow.Visibility = Visibility.Visible;
			}
		}
	}

	private bool IsWorkshopMod(DirectoryInfo directory)
	{
		foreach (Sub item in mw.Set["workshop"])
		{
			try
			{
				if (new DirectoryInfo(item.Name).FullName.Equals(directory.FullName, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
			catch
			{
			}
		}
		return false;
	}

	private async void ShowWorkshopVerification(ModInfo modInfo)
	{
		int requestId = ++workshopVerificationRequestId;
		WorkshopVerificationError.Visibility = Visibility.Collapsed;
		WorkshopVerificationErrorText.Text = string.Empty;
		string path = modInfo.Path.FullName;
		string text = await GetWorkshopVerificationErrorAsync(modInfo);
		if (requestId == workshopVerificationRequestId)
		{
			ModInfo? modInfo2 = selectedModInfo;
			if (modInfo2 != null && modInfo2.Path.FullName.Equals(path, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(text))
			{
				WorkshopVerificationErrorText.Text = text;
				WorkshopVerificationError.Visibility = Visibility.Visible;
			}
		}
	}

	private async Task<string?> GetWorkshopVerificationErrorAsync(ModInfo modInfo)
	{
		if (!IsWorkshopMod(modInfo.Path) || !WorkshopVerificationClient.HasCodePlugin(modInfo.Path))
		{
			return null;
		}
		string path = modInfo.Path.FullName;
		if (workshopVerificationErrors.TryGetValue(path, out string value))
		{
			return value;
		}
		if (!workshopVerificationTasks.TryGetValue(path, out Task<string?> verificationTask))
		{
			verificationTask = VerifyWorkshopModAsync(modInfo);
			workshopVerificationTasks[path] = verificationTask;
		}
		try
		{
			string text = await verificationTask;
			workshopVerificationErrors[path] = text;
			return text;
		}
		finally
		{
			if (workshopVerificationTasks.TryGetValue(path, out Task<string> value2) && value2 == verificationTask)
			{
				workshopVerificationTasks.Remove(path);
			}
		}
	}

	private async Task<string?> VerifyWorkshopModAsync(ModInfo modInfo)
	{
		try
		{
			string verificationErrorMessage = WorkshopVerificationClient.GetVerificationErrorMessage(await Task.Run(() => WorkshopVerificationClient.VerifyAsync(modInfo.Path, checked((long)modInfo.ItemID), modInfo.AuthorID, mw.version)));
			return (verificationErrorMessage == null) ? null : (WorkshopVerificationClient.GetModDisplayName(modInfo.Path) + ": " + verificationErrorMessage);
		}
		catch (Exception ex)
		{
			return WorkshopVerificationClient.GetModDisplayName(modInfo.Path) + ": " + "无法完成创意工坊校验：{0}".Translate(ex.Message);
		}
	}

	private void FullScreenBox_Check(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			if (FullScreenBox.IsChecked == true)
			{
				mw.Set.IsBiggerScreen = true;
				ZoomSlider.Maximum = 8.0;
			}
			else
			{
				mw.Set.IsBiggerScreen = false;
				ZoomSlider.Maximum = 3.0;
			}
		}
	}

	private void ThemeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (AllowChange)
		{
			mw.LoadTheme(mw.Themes[ThemeBox.SelectedIndex].xName);
			mw.Set.Theme = mw.Theme?.xName ?? string.Empty;
		}
	}

	private void FontBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (AllowChange)
		{
			string name = mw.Fonts[FontBox.SelectedIndex].Name;
			mw.LoadFont(name);
			mw.Set.Font = name;
		}
	}

	private void CBAutoSave_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set.SetAutoSaveInterval((int)((ComboBoxItem)CBAutoSave.SelectedItem).Tag);
		}
	}

	private void RBDiagnosisYES_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set.Diagnosis = true;
			CBDiagnosis.IsEnabled = true;
		}
	}

	private void RBDiagnosisNO_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set.Diagnosis = false;
			CBDiagnosis.IsEnabled = false;
		}
	}

	private void CBDiagnosis_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (AllowChange)
		{
			List<int> list = new List<int> { 200, 500, 1000, 2000, 5000, 10000, 20000 };
			mw.Set.DiagnosisInterval = list[CBDiagnosis.SelectedIndex];
		}
	}

	private void ListMod_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (ListMod.SelectedItem is ListBoxItem { Tag: ModInfo tag })
		{
			ShowMod(tag);
		}
	}

	private void ButtonOpenModFolder_MouseDown(object sender, MouseButtonEventArgs e)
	{
		if (selectedModInfo != null)
		{
			Process.Start(new ProcessStartInfo
			{
				FileName = selectedModInfo.Path.FullName,
				UseShellExecute = true
			});
		}
	}

	private async void ButtonEnable_MouseDown(object sender, MouseButtonEventArgs e)
	{
		ModInfo modInfo = selectedModInfo;
		if (modInfo != null && await CheckPluginAsync(modInfo))
		{
			mw.Set.OnMod(modInfo.Name);
			ButtonRestart.Visibility = Visibility.Visible;
			ShowModList();
		}
	}

	private void ButtonDisEnable_MouseDown(object sender, MouseButtonEventArgs e)
	{
		if (selectedModInfo != null)
		{
			if (selectedModInfo.Name == "Core")
			{
				MessageBoxX.Show("模组 Core 为<虚拟桌宠模拟器>核心文件,无法停用".Translate(), "停用失败".Translate());
			}
			else if (!CoreMOD.OnModDefList.Contains(selectedModInfo.Name))
			{
				mw.Set.OnModRemove(selectedModInfo.Name);
				ButtonRestart.Visibility = Visibility.Visible;
				ShowModList();
			}
		}
	}

	private static string GetWorkshopUploadVerificationMessage(WorkshopUploadResponse response)
	{
		string text = response.Message switch
		{
			"NonAuthorMessage" => "该创意工坊作品已绑定其他作者，不能覆盖上传".Translate(), 
			"LowPlayTimeForCodePluginMessage" => "Steam 游戏时长不足，暂不能上传包含代码的 MOD".Translate(), 
			"Illegal calls" => "Steam 身份验证失败，请稍后重试".Translate(), 
			"Steam Server Down" => "Steam 验证服务暂时不可用，请稍后重试".Translate(), 
			"Steam Not purchased" => "当前 Steam 账号未通过游戏拥有验证".Translate(), 
			"Outdated Appid" => "当前游戏版本过旧，无法完成上传验证".Translate(), 
			_ => string.IsNullOrWhiteSpace(response.Message) ? "上传验证未通过".Translate() : response.Message.Translate(), 
		};
		if (response.Conflicts == null || response.Conflicts.Count == 0)
		{
			return text;
		}
		string text2 = string.Join("\n", response.Conflicts.Select((WorkshopUploadResponse.WorkshopConflictResponse x) => $"{x.Type}: {x.Value} (Workshop {x.WorkshopId})"));
		return text + "\n" + text2;
	}

	private static async Task DeleteWorkshopDraftAsync(CoreMOD mods, ulong draftItemId, long originalAuthorId)
	{
		try
		{
			if (await SteamUGC.DeleteFileAsync(draftItemId) && mods.ItemID == draftItemId)
			{
				mods.ItemID = 0uL;
				mods.AuthorID = originalAuthorId;
				mods.WriteFile();
			}
		}
		catch (Exception)
		{
		}
	}

	private async void ButtonPublish_MouseDown(object sender, MouseButtonEventArgs e)
	{
		CoreMOD mods = mod;
		if (mods == null)
		{
			return;
		}
		if (!mw.IsSteamUser)
		{
			MessageBoxX.Show("请先登录Steam后才能上传文件".Translate(), "上传MOD需要Steam登录".Translate(), Panuon.WPF.UI.MessageBoxIcon.Warning);
			return;
		}
		if (CoreMOD.OnModDefList.Contains(mods.Name))
		{
			MessageBoxX.Show("模组 Core 为<虚拟桌宠模拟器>核心文件,无法发布\n如需发布自定义内容,请复制并更改名称".Translate(), "MOD上传失败".Translate(), Panuon.WPF.UI.MessageBoxIcon.Error);
			return;
		}
		if (mods.Path.FullName.Contains("workshop"))
		{
			MessageBoxX.Show("创意工坊物品无法进行上传,请移动到mod文件夹后重试".Translate(), "MOD上传失败".Translate(), Panuon.WPF.UI.MessageBoxIcon.Error);
			return;
		}
		if (!File.Exists(mods.Path.FullName + "\\icon.png") || new FileInfo(mods.Path.FullName + "\\icon.png").Length > 524288)
		{
			MessageBoxX.Show("封面图片(icon.png)大于500kb,请修改后重试".Translate(), "MOD上传失败".Translate(), Panuon.WPF.UI.MessageBoxIcon.Error);
			return;
		}
		mods.GameVer = mw.version;
		uint currentAuthorId = SteamClient.SteamId.AccountId;
		if (mods.ItemID != 0L && mods.AuthorID != currentAuthorId)
		{
			MessageBoxX.Show("该 MOD 记录的作者与当前 Steam 账号不一致，无法更新".Translate(), "MOD上传失败".Translate(), Panuon.WPF.UI.MessageBoxIcon.Error);
			return;
		}
		ButtonPublish.IsEnabled = false;
		ButtonPublish.Text = "正在验证".Translate();
		ProgressBarUpload.Visibility = Visibility.Visible;
		ProgressBarUpload.Value = 0.0;
		bool createdPrivateDraft = false;
		bool publishSubmissionStarted = false;
		long originalAuthorId = mods.AuthorID;
		try
		{
			mods.AuthorID = currentAuthorId;
			mods.WriteFile();
			if (mods.ItemID == 0L)
			{
				ButtonPublish.Text = "正在准备上传".Translate();
				Editor editor = Editor.NewCommunityFile.WithTitle(mods.Name).WithDescription(mods.Intro).WithPrivateVisibility()
					.WithPreviewFile(mods.Path.FullName + "\\icon.png")
					.WithContent(mods.Path.FullName);
				foreach (string item2 in mods.Tag)
				{
					editor = editor.WithTag(item2);
				}
				PublishResult publishResult = await editor.SubmitAsync(new ProgressClass(ProgressBarUpload));
				if (!publishResult.Success)
				{
					mods.AuthorID = originalAuthorId;
					mods.WriteFile();
					MessageBoxX.Show("{0} 准备WorkShop上传失败\n请检查网络后重试\n失败原因:{1}".Translate(mods.Name, publishResult.Result), "MOD上传失败 {0}".Translate(publishResult.Result));
					return;
				}
				mods.ItemID = publishResult.FileId.Value;
				mods.WriteFile();
				createdPrivateDraft = true;
			}
			ButtonPublish.Text = "正在验证".Translate();
			string checkKey = await mw.GenerateAuthKey();
			WorkshopUploadResponse verification = await WorkshopVerificationClient.RegisterUploadAsync(mods.Path, mods.ItemID, SteamClient.SteamId.Value, checkKey, mw.version);
			if (!verification.Ok || !verification.CanUpload)
			{
				if (createdPrivateDraft)
				{
					await DeleteWorkshopDraftAsync(mods, mods.ItemID, originalAuthorId);
				}
				MessageBoxX.Show(GetWorkshopUploadVerificationMessage(verification), "MOD上传验证失败".Translate(), Panuon.WPF.UI.MessageBoxIcon.Warning);
				return;
			}
			ButtonPublish.Text = "正在上传".Translate();
			ProgressBarUpload.Value = 0.0;
			Steamworks.Ugc.Item? item = await Steamworks.Ugc.Item.GetAsync(mods.ItemID);
			Editor editor2 = ((!(!item.HasValue | createdPrivateDraft)) ? new Editor(new PublishedFileId
			{
				Value = mods.ItemID
			}).WithTitle(item.Value.Title).WithDescription(item.Value.Description).WithPublicVisibility()
				.WithPreviewFile(mods.Path.FullName + "\\icon.png")
				.WithContent(mods.Path) : new Editor(new PublishedFileId
			{
				Value = mods.ItemID
			}).WithTitle(mods.Name).WithDescription(mods.Intro).WithPublicVisibility()
				.WithPreviewFile(mods.Path.FullName + "\\icon.png")
				.WithContent(mods.Path));
			foreach (string item3 in mods.Tag)
			{
				editor2 = editor2.WithTag(item3);
			}
			publishSubmissionStarted = true;
			PublishResult r = await editor2.SubmitAsync(new ProgressClass(ProgressBarUpload));
			publishSubmissionStarted = false;
			if (r.Success)
			{
				bool flag = createdPrivateDraft;
				createdPrivateDraft = false;
				mods.AuthorID = currentAuthorId;
				mods.ItemID = r.FileId.Value;
				mods.WriteFile();
				if (MessageBoxX.Show(caption: flag ? "MOD上传成功".Translate() : "MOD更新成功".Translate(), message: flag ? "{0} 成功上传至WorkShop服务器\n是否跳转至创意工坊页面进行编辑详细介绍和图标?".Translate(mods.Name) : "{0} 成功上传至WorkShop服务器\n是否跳转至创意工坊页面进行编辑新内容?".Translate(mods.Name), button: MessageBoxButton.YesNo, icon: Panuon.WPF.UI.MessageBoxIcon.Success) == MessageBoxResult.Yes)
				{
					PublishedFileId fileId = r.FileId;
					ExtensionFunction.StartURL("https://steamcommunity.com/sharedfiles/filedetails/?id=" + fileId.ToString());
				}
			}
			else
			{
				if (createdPrivateDraft)
				{
					await DeleteWorkshopDraftAsync(mods, mods.ItemID, originalAuthorId);
				}
				MessageBoxX.Show("{0} 上传至WorkShop服务器失败\n请检查网络后重试\n请注意:上传和下载工坊物品可能需要良好的网络条件\n失败原因:{1}".Translate(mods.Name, r.Result), "MOD上传失败 {0}".Translate(r.Result));
			}
		}
		catch (Exception ex)
		{
			if (createdPrivateDraft && !publishSubmissionStarted)
			{
				await DeleteWorkshopDraftAsync(mods, mods.ItemID, originalAuthorId);
			}
			MessageBoxX.Show("无法连接创意工坊验证服务，已取消上传。\n{0}".Translate(ex.Message), "MOD上传验证失败".Translate(), Panuon.WPF.UI.MessageBoxIcon.Error);
		}
		finally
		{
			ButtonPublish.IsEnabled = true;
			ButtonPublish.Text = "任务完成".Translate();
			ProgressBarUpload.Visibility = Visibility.Collapsed;
		}
	}

	private void ButtonSteam_MouseDown(object sender, MouseButtonEventArgs e)
	{
		if (AllowChange && selectedModInfo != null)
		{
			ExtensionFunction.StartURL("https://steamcommunity.com/sharedfiles/filedetails/?id=" + selectedModInfo.ItemID);
		}
	}

	private async void ButtonAllow_Click(object sender, RoutedEventArgs e)
	{
		ModInfo modInfo = selectedModInfo;
		bool flag = modInfo != null;
		if (flag)
		{
			flag = await CheckPluginAsync(modInfo);
		}
		if (flag)
		{
			ButtonAllow.Visibility = Visibility.Collapsed;
			ButtonRestart.Visibility = Visibility.Visible;
		}
	}

	private async Task<bool> CheckPluginAsync(ModInfo modInfo, bool detailsOnly = false)
	{
		if (pluginCheck != null)
		{
			return false;
		}
		CancellationTokenSource cancellation = (pluginCheck = new CancellationTokenSource());
		try
		{
			Cursor = System.Windows.Input.Cursors.Wait;
			try
			{
				if (!detailsOnly)
				{
					string text = await GetWorkshopVerificationErrorAsync(modInfo);
					if (IsStale())
					{
						return false;
					}
					if (!string.IsNullOrWhiteSpace(text))
					{
						MessageBoxX.Show("该 MOD 未通过创意工坊校验，无法启用：\n{0}".Translate(text), "启用模组失败".Translate(), Panuon.WPF.UI.MessageBoxIcon.Warning);
						return false;
					}
				}
				if (!modInfo.IsPlugin)
				{
					return true;
				}
				WorkshopProbablyCheck.PluginScanResult pluginScanResult = ((!detailsOnly) ? null : modInfo.CoreMod?.PluginScan);
				if (pluginScanResult == null)
				{
					pluginScanResult = await Task.Run(() => WorkshopProbablyCheck.Scan(modInfo.Path, cancellation.Token, mw.MODPath));
				}
				WorkshopProbablyCheck.PluginScanResult pluginScanResult2 = pluginScanResult;
				if (IsStale())
				{
					return false;
				}
				if (pluginScanResult2.Blocked | detailsOnly)
				{
					WorkshopProbablyCheck.ShowResult(this, modInfo.Name, pluginScanResult2, allow: false);
					return false;
				}
				if (pluginScanResult2.Files.Any((WorkshopProbablyCheck.PluginFile file) => !file.Trusted) && !mw.Set.IsPassMOD(modInfo.Name))
				{
					if (!WorkshopProbablyCheck.ShowResult(this, modInfo.Name, pluginScanResult2, allow: true))
					{
						return false;
					}
					if (IsStale())
					{
						return false;
					}
					mw.Set.PassMod(modInfo.Name);
				}
				return true;
			}
			finally
			{
				Cursor = null;
				pluginCheck = null;
			}
		}
		finally
		{
			if (cancellation != null)
			{
				((IDisposable)cancellation).Dispose();
			}
		}
		bool IsStale()
		{
			if (!cancellation.IsCancellationRequested)
			{
				return selectedModInfo != modInfo;
			}
			return true;
		}
	}

	private async void ButtonPluginScan_Click(object sender, RoutedEventArgs e)
	{
		ModInfo modInfo = selectedModInfo;
		if (modInfo != null)
		{
			await CheckPluginAsync(modInfo, detailsOnly: true);
		}
	}

	private void ButtonRestart_Click(object sender, RoutedEventArgs e)
	{
		if (MessageBoxX.Show("是否退出游戏<虚拟桌宠模拟器>?\n请注意保存游戏".Translate(), "重启游戏".Translate(), MessageBoxButton.YesNo, Panuon.WPF.UI.MessageBoxIcon.Warning) == MessageBoxResult.Yes)
		{
			mw.Restart();
		}
	}

	public void UpdateMoveAreaText()
	{
		MWController mWController = mw.Core.Controller as MWController;
		if (mWController.IsPrimaryScreen && !mWController.AutoChangeWindow)
		{
			textMoveArea.Text = "主屏幕".Translate();
			return;
		}
		if (mWController.AutoChangeWindow)
		{
			textMoveArea.Text = "自动选择窗口".Translate();
			return;
		}
		Rectangle screenBorder = mWController.ScreenBorder;
		textMoveArea.Text = $"X:{screenBorder.X};Y:{screenBorder.Y};W:{screenBorder.Width};H:{screenBorder.Height}";
	}

	private void BtnSetMoveArea_Default_Click(object sender, RoutedEventArgs e)
	{
		(mw.Core.Controller as MWController).ResetScreenBorder();
		UpdateMoveAreaText();
	}

	private void BtnSetMoveArea_DetectScreen_Click(object sender, RoutedEventArgs e)
	{
		(mw.Core.Controller as MWController).SetNowScreenActivate();
		UpdateMoveAreaText();
	}

	private void BtnSetMoveArea_Window_Click(object sender, RoutedEventArgs e)
	{
		winMoveArea winMoveArea2 = new winMoveArea(mw);
		MWController mWController = mw.Core.Controller as MWController;
		if (!mWController.IsPrimaryScreen)
		{
			Rectangle screenBorder = mWController.ScreenBorder;
			winMoveArea2.Width = screenBorder.Width;
			winMoveArea2.Height = screenBorder.Height;
			winMoveArea2.Left = screenBorder.X;
			winMoveArea2.Top = screenBorder.Y;
		}
		winMoveArea2.ShowDialog();
	}

	private void hyper_moreInfo(object sender, RoutedEventArgs e)
	{
		ExtensionFunction.StartURL("https://www.exlb.net/Diagnosis");
	}

	public new void Show()
	{
		if (MainTab.SelectedIndex == 2)
		{
			voicetimer.Start();
		}
		base.Show();
	}

	private void WindowX_Closing(object sender, CancelEventArgs e)
	{
		mw.Topmost = mw.Set.TopMost;
		e.Cancel = mw.CloseConfirm;
		pluginCheck?.Cancel();
		voicetimer.Stop();
		Hide();
	}

	private void TopMostBox_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set.TopMost = true;
			(mw.notifyIcon.ContextMenuStrip.Items.Find("NotifyIcon_TopMost", searchAllChildren: false).First() as ToolStripMenuItem).Checked = true;
		}
	}

	private void TopMostBox_Unchecked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set.TopMost = false;
			(mw.notifyIcon.ContextMenuStrip.Items.Find("NotifyIcon_TopMost", searchAllChildren: false).First() as ToolStripMenuItem).Checked = false;
		}
	}

	private void ZoomSlider_MouseUp(object sender, MouseButtonEventArgs e)
	{
		if (AllowChange)
		{
			mw.SetZoomLevel(ZoomSlider.Value / 2.0);
		}
	}

	private void PressLengthSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
	{
		if (AllowChange)
		{
			mw.Set.PressLength = (int)(PressLengthSlider.Value * 1000.0);
		}
	}

	private void InteractionSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
	{
		if (AllowChange)
		{
			mw.Set.InteractionCycle = (int)InteractionSlider.Value;
			CalTimeInteraction();
		}
	}

	private void CalTimeInteraction()
	{
		double num = 60.0 / mw.Set.LogicInterval;
		rTimeMinute.Text = num.ToString("f2");
		RInter.Text = ((0.08 * (double)mw.Set.InteractionCycle - 0.9) / num * 2.0).ToString("f2");
	}

	private void Git_Click(object sender, RoutedEventArgs e)
	{
		ExtensionFunction.StartURL("https://github.com/LorisYounger/VPet/graphs/contributors");
	}

	private void Steam_Click(object sender, RoutedEventArgs e)
	{
		ExtensionFunction.StartURL("https://store.steampowered.com/app/1920960/_/");
	}

	private void Github_Click(object sender, RoutedEventArgs e)
	{
		ExtensionFunction.StartURL("https://github.com/LorisYounger/VPet");
	}

	private void LB_Click(object sender, RoutedEventArgs e)
	{
		ExtensionFunction.StartURL("https://space.bilibili.com/609610777");
	}

	private void VPET_Click(object sender, RoutedEventArgs e)
	{
		ExtensionFunction.StartURL("https://www.exlb.net/");
	}

	private void VUP_Click(object sender, RoutedEventArgs e)
	{
		ExtensionFunction.StartURL("https://store.steampowered.com/app/1352140/_/");
	}

	private void Group_Click(object sender, RoutedEventArgs e)
	{
		if (LocalizeCore.CurrentCulture.StartsWith("zh"))
		{
			ExtensionFunction.StartURL("https://space.bilibili.com/690425399");
		}
		else
		{
			ExtensionFunction.StartURL("https://github.com/LorisYounger/VPet");
		}
	}

	private void sendkey_click(object sender, RoutedEventArgs e)
	{
		if (LocalizeCore.CurrentCulture.StartsWith("zh"))
		{
			ExtensionFunction.StartURL("https://www.exlb.net/SendKeys");
		}
		else if (LocalizeCore.CurrentCulture == "null")
		{
			ExtensionFunction.StartURL("https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.sendkeys?view=windowsdesktop-7.0#remarks");
		}
		else
		{
			ExtensionFunction.StartURL("https://learn.microsoft.com/" + LocalizeCore.CurrentCulture + "/dotnet/api/system.windows.forms.sendkeys?view=windowsdesktop-7.0#remarks");
		}
	}

	private void CalSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
	{
		if (AllowChange)
		{
			mw.Set.SetLogicInterval(CalSlider.Value);
			CalTimeInteraction();
		}
	}

	private void MoveEventBox_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set.SetAllowMove(MoveEventBox.IsChecked == true);
		}
	}

	private void SmartMoveEventBox_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set.SetSmartMove(SmartMoveEventBox.IsChecked == true);
		}
	}

	private void CBSmartMove_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set.SetSmartMoveInterval((int)((ComboBoxItem)CBSmartMove.SelectedItem).Tag);
		}
	}

	public void GenStartUP()
	{
		mw.Set["v"][(gbol)"newverstartup"] = true;
		string text = Environment.GetFolderPath(Environment.SpecialFolder.Startup) + "\\VPET_Simulator.lnk";
		if (mw.Set.StartUPBoot)
		{
			if (File.Exists(text))
			{
				File.Delete(text);
			}
			Win32.IShellLink shellLink = (Win32.IShellLink)new Win32.ShellLink();
			if (mw.Set.StartUPBootSteam)
			{
				shellLink.SetPath(ExtensionValue.BaseDirectory + "\\VPet.Solution.exe");
				shellLink.SetArguments("launchsteam");
			}
			else
			{
				shellLink.SetPath(Assembly.GetExecutingAssembly().Location.Replace(".dll", ".exe"));
			}
			shellLink.SetDescription("VPet Simulator");
			shellLink.SetIconLocation(ExtensionValue.BaseDirectory + "vpeticon.ico", 0);
			try
			{
				((Win32.IPersistFile)shellLink).Save(text, fRemember: false);
				return;
			}
			catch
			{
				System.Windows.MessageBox.Show("创建快捷方式失败,权限不足\n请以管理员身份运行后重试".Translate(), "权限不足".Translate());
				return;
			}
		}
		if (File.Exists(text))
		{
			File.Delete(text);
		}
	}

	private void StartUpBox_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			if (StartUpBox.IsChecked == true && MessageBoxX.Show("该游戏随着开机启动该程序\r如需卸载游戏\r请关闭该选项".Translate() + "\n------\n" + "我已确认,并在卸载游戏前会关闭该功能".Translate(), "开机启动重要消息".Translate(), MessageBoxButton.YesNo, Panuon.WPF.UI.MessageBoxIcon.Warning) != MessageBoxResult.Yes)
			{
				StartUpBox.IsChecked = false;
				return;
			}
			mw.Set.StartUPBoot = StartUpBox.IsChecked == true;
			GenStartUP();
		}
	}

	private void StartUpSteamBox_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set.StartUPBootSteam = StartUpSteamBox.IsChecked == true;
			GenStartUP();
		}
	}

	private void petbox_back()
	{
		AllowChange = false;
		PetBox.SelectedIndex = petboxbef;
		AllowChange = true;
	}

	private void LoadMutiUI()
	{
		LBHave.Items.Clear();
		foreach (string mutiSafe in App.MutiSaves)
		{
			string text = mutiSafe.Translate();
			if (mutiSafe == "")
			{
				text = "默认存档".Translate();
			}
			if (mutiSafe == mw.PrefixSave.Trim('-'))
			{
				text = text + " (" + "当前存档".Translate() + ")";
			}
			LBHave.Items.Add(text);
		}
	}

	private void PetBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (!AllowChange)
		{
			return;
		}
		PetLoader petLoader = mw.Pets.Find((PetLoader x) => x.Name == mw.Set.PetGraph);
		if (petLoader == null)
		{
			petLoader = mw.Pets[0];
		}
		if (mw.PrefixSave == "" && petLoader.PetName != mw.Pets[PetBox.SelectedIndex].PetName)
		{
			switch (MessageBoxX.Show("是否多开一个新的桌宠使用 {0} 皮肤\n各自存档独立保存,互不影响\n支持同时显示多个宠物".Translate(mw.Pets[PetBox.SelectedIndex].Name.Translate()), "是否多开".Translate(), MessageBoxButton.YesNoCancel))
			{
			case MessageBoxResult.Yes:
			{
				string savename = mw.Pets[PetBox.SelectedIndex].Name;
				petbox_back();
				if (App.MutiSaves.Contains(savename))
				{
					if (App.MainWindows.FirstOrDefault((MainWindow x) => x.PrefixSave.Trim('-') == savename) != null)
					{
						MessageBoxX.Show("当前多开已经加载".Translate());
					}
					else
					{
						new MainWindow(savename, mw).Show();
					}
					return;
				}
				string text = "()#:|/\\?*<>-";
				foreach (char value in text)
				{
					if (savename.Contains(value))
					{
						MessageBoxX.Show("存档名不能包括特殊符号".Translate());
						return;
					}
				}
				LPS lPS = new LPS(mw.Set.ToString());
				lPS.SetInt("savetimes", 0);
				lPS["gameconfig"].SetString("petgraph", savename);
				File.WriteAllText(ExtensionValue.BaseDirectory + "\\Setting-" + savename + ".lps", lPS.ToString());
				App.MutiSaves.Add(savename);
				new MainWindow(savename, mw).Show();
				LoadMutiUI();
				return;
			}
			default:
				petbox_back();
				return;
			case MessageBoxResult.No:
				break;
			}
		}
		bool flag = mw.Core.Save.Name == petLoader.PetName.Translate();
		petboxbef = PetBox.SelectedIndex;
		mw.Set.PetGraph = mw.Pets[petboxbef].Name;
		PetIntor.Text = mw.Pets[petboxbef].Intor.Translate();
		ButtonRestartGraph.Visibility = Visibility.Visible;
		if (flag)
		{
			mw.Core.Save.Name = mw.Pets[petboxbef].PetName.Translate();
			TextBoxPetName.Text = mw.Core.Save.Name;
			if (mw.IsSteamUser)
			{
				SteamFriends.SetRichPresence("username", mw.Core.Save.Name);
			}
		}
	}

	private void TextBoxPetName_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Core.Save.Name = TextBoxPetName.Text;
			if (mw.IsSteamUser)
			{
				SteamFriends.SetRichPresence("username", mw.Core.Save.Name);
			}
		}
	}

	private void DIY_ADD_Click(object sender, RoutedEventArgs e)
	{
		StackDIY.Children.Add(new DIYViewer());
	}

	private void DIY_Save_Click(object sender, RoutedEventArgs e)
	{
		mw.Set["diy"].Clear();
		foreach (DIYViewer child in StackDIY.Children)
		{
			mw.Set["diy"].Add(child.ToSub());
		}
		mw.LoadDIY();
	}

	private void ChatGPT_Reset_Click(object sender, RoutedEventArgs e)
	{
		string text = mw.Set["CGPT"][(gstr)"type"];
		if (!(text == "DIY"))
		{
			if (!(text == "LB"))
			{
				_ = text == "OFF";
			}
		}
		else if (mw.TalkBoxCurr != null)
		{
			mw.TalkBoxCurr.Setting();
		}
		else
		{
			ExtensionFunction.StartURL("https://steamcommunity.com/app/1920960/workshop/");
		}
	}

	private void CGPType_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			if (RBCGPTUseLB.IsChecked == true)
			{
				mw.Set["CGPT"][(gstr)"type"] = "LB";
			}
			else if (RBCGPTDIY.IsChecked == true)
			{
				mw.Set["CGPT"][(gstr)"type"] = "DIY";
			}
			else
			{
				mw.Set["CGPT"][(gstr)"type"] = "OFF";
			}
			switch (mw.Set["CGPT"][(gstr)"type"])
			{
			case "DIY":
				BtnCGPTReSet.IsEnabled = true;
				mw.RemoveTalkBox();
				BtnCGPTReSet.Content = "打开 {0} 设置".Translate(mw.TalkBoxCurr?.APIName ?? "Steam Workshop");
				mw.LoadTalkDIY();
				break;
			case "LB":
				mw.RemoveTalkBox();
				BtnCGPTReSet.IsEnabled = true;
				BtnCGPTReSet.Content = "初始化桌宠聊天程序".Translate();
				mw.TalkBox = new TalkSelect(mw);
				mw.Main.ToolBar.MainGrid.Children.Add(mw.TalkBox);
				break;
			default:
				mw.RemoveTalkBox();
				BtnCGPTReSet.IsEnabled = false;
				BtnCGPTReSet.Content = "聊天框已关闭".Translate();
				break;
			}
		}
	}

	private void ButtonSetting_MouseDown(object sender, MouseButtonEventArgs e)
	{
		if (mod == null)
		{
			return;
		}
		foreach (MainPlugin plugin in mw.Plugins)
		{
			if (plugin.PluginName == mod.Name && plugin.GetType().GetMethod("Setting").DeclaringType != typeof(MainPlugin) && plugin.GetType().Assembly.Location.Contains(mod.Path.FullName))
			{
				plugin.Setting();
				break;
			}
		}
	}

	private void StartPlace_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			if (StartPlace.IsChecked == true)
			{
				mw.Set.StartRecordLast = true;
				TextBoxStartUpX.IsEnabled = false;
				TextBoxStartUpY.IsEnabled = false;
				BtnStartUpGet.IsEnabled = false;
			}
			else
			{
				mw.Set.StartRecordLast = false;
				TextBoxStartUpX.IsEnabled = true;
				TextBoxStartUpY.IsEnabled = true;
				BtnStartUpGet.IsEnabled = true;
			}
		}
	}

	private void TextBoxStartUp_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (AllowChange && double.TryParse(TextBoxStartUpX.Text, out var result) && double.TryParse(TextBoxStartUpY.Text, out var result2))
		{
			mw.Set.StartRecordPoint = new System.Windows.Point(result, result2);
		}
	}

	private void BtnStartUpGet_Click(object sender, RoutedEventArgs e)
	{
		AllowChange = false;
		TextBoxStartUpX.Text = mw.Left.ToString();
		TextBoxStartUpY.Text = mw.Top.ToString();
		mw.Set.StartRecordPoint = new System.Windows.Point(mw.Left, mw.Top);
		AllowChange = true;
	}

	private void CalFunctionBox_Checked(object sender, RoutedEventArgs e)
	{
		if (!AllowChange)
		{
			return;
		}
		if (CalFunctionBox.IsChecked == true)
		{
			mw.Set.EnableFunction = true;
			combCalFunState.IsEnabled = false;
			return;
		}
		mw.Set.EnableFunction = false;
		combCalFunState.IsEnabled = true;
		if (mw.Main.State != Main.WorkingState.Nomal)
		{
			mw.Main.WorkTimer.Visibility = Visibility.Collapsed;
			mw.Main.State = Main.WorkingState.Nomal;
		}
	}

	private void SwitchMsgOut_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set.MessageBarOutside = SwitchMsgOut?.IsChecked == true;
			if (SwitchMsgOut?.IsChecked == true)
			{
				mw.Main.MsgBar?.SetPlaceOUT();
			}
			else
			{
				mw.Main.MsgBar?.SetPlaceIN();
			}
		}
	}

	private void numBackupSaveMaxNum_ValueChanged(object sender, SelectedValueChangedRoutedEventArgs<double?> e)
	{
		if (AllowChange)
		{
			mw.Set.BackupSaveMaxNum = (int)(numBackupSaveMaxNum?.Value).GetValueOrDefault();
		}
	}

	private void BtnOpenSaveManager_Click(object sender, RoutedEventArgs e)
	{
		new winSaveManager(mw).ShowDialog();
	}

	private void Mod_Click(object sender, RoutedEventArgs e)
	{
		List<string> list = new List<string>();
		foreach (CoreMOD coreMOD in mw.CoreMODs)
		{
			string[] array = coreMOD.Author.Split(',');
			foreach (string text in array)
			{
				list.Add(text.Trim());
			}
		}
		list = list.Distinct().ToList();
		MessageBoxX.Show(string.Join("\n", list), "感谢以下MOD开发人员".Translate());
	}

	private void Using_Click(object sender, RoutedEventArgs e)
	{
		List<string> values = (from name in CoreMOD.LoadedDLL.Where((string x) => !string.IsNullOrWhiteSpace(x)).Select(NormalizeDllName).Distinct(StringComparer.OrdinalIgnoreCase)
			select (!ExtensionValue.DllReferenceDescriptions.TryGetValue(name, out string value)) ? ("> " + name + ".dll") : ("> " + name + "\n" + value)).ToList();
		MessageBoxX.Show(string.Join("\n", values), "DLL引用名单".Translate());
		static string NormalizeDllName(string dll)
		{
			string text = Path.GetFileName(dll);
			if (string.IsNullOrWhiteSpace(text))
			{
				text = dll;
			}
			return Path.GetFileNameWithoutExtension(text) ?? text;
		}
	}

	private void combCalFunState_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set.CalFunState = (IGameSave.ModeType)combCalFunState.SelectedIndex;
			mw.Main.NoFunctionMOD = (IGameSave.ModeType)combCalFunState.SelectedIndex;
			mw.Main.EventTimer_Elapsed();
		}
	}

	private void HitThroughBox_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set["v"][(gbol)"HitThrough"] = true;
			mw.Set.HitThrough = HitThroughBox.IsChecked == true;
			if (HitThroughBox.IsChecked ?? mw.HitThrough)
			{
				mw.SetTransparentHitThrough();
			}
			if (HitThroughBox.IsChecked == true)
			{
				PetHelperBox.IsChecked = true;
			}
		}
	}

	private void PetHelperBox_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			if (PetHelperBox.IsChecked == true)
			{
				mw.Set.PetHelper = true;
				mw.LoadPetHelper();
			}
			else
			{
				mw.Set.PetHelper = false;
				mw.petHelper?.Close();
				mw.petHelper = null;
			}
		}
	}

	private void LanguageBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set.SetLanguage((string)LanguageBox.SelectedItem);
			TextBoxPetName.Text = mw.Core.Save.Name;
			ButtonRestartGraph.Visibility = Visibility.Visible;
		}
	}

	private void MainTab_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (!AllowChange)
		{
			return;
		}
		voicetimer.Stop();
		switch (MainTab.SelectedIndex)
		{
		case 2:
			voicetimer.Start();
			break;
		case 4:
			if (mw.HashCheck)
			{
				RHashCheck.Text = "通过".Translate();
			}
			else
			{
				RHashCheck.Text = "失败".Translate();
			}
			break;
		}
	}

	private void VoiceCatchSilder_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
	{
		if (AllowChange)
		{
			mw.Set.MusicCatch = VoiceCatchSilder.Value;
			mw.Set.MusicMax = VoiceMaxSilder.Value;
		}
	}

	private void cleancache_click(object sender, RoutedEventArgs e)
	{
		mw.Set.LastCacheDate = DateTime.MinValue;
		MessageBoxX.Show("清理指令已下达,下次启动桌宠时生效".Translate());
	}

	private void SliderResolution_MouseUp(object sender, MouseButtonEventArgs e)
	{
		mw.Set.Resolution = (int)SliderResolution.Value;
		ButtonRestartGraph.Visibility = Visibility.Visible;
	}

	private void save_click(object sender, RoutedEventArgs e)
	{
		mw.Save();
		MessageBoxX.Show("保存成功".Translate());
	}

	private void swAutoCal_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set["gameconfig"].SetBool("noAutoCal", swAutoCal.IsChecked != true);
		}
	}

	private void restart_click(object sender, RoutedEventArgs e)
	{
		if (MessageBoxX.Show("是否重置游戏数据重新开始?".Translate(), "重新开始".Translate(), MessageBoxButton.YesNo) != MessageBoxResult.Yes)
		{
			return;
		}
		GameSave_v2 gameSavesData = mw.GameSavesData;
		mw.GameSavesData = new GameSave_v2(mw.Core.Save.Name);
		mw.Core.Save = mw.GameSavesData.GameSave;
		mw.GameSavesData.GameSave.Event_LevelUp += mw.LevelUP;
		if (gameSavesData.HashCheck)
		{
			mw.GameSavesData.Statistics = gameSavesData.Statistics;
			if (gameSavesData.GameSave.Money > 10000000.0 || gameSavesData.GameSave.Money < -1000000000.0 || gameSavesData.GameSave.Exp > 100000000.0 || gameSavesData.GameSave.Exp < -10000000000.0)
			{
				mw.Core.Save.Money = 10000.0;
				mw.Core.Save.Exp = 10000.0;
			}
		}
		mw.HashCheck = true;
		MessageBoxX.Show("重置成功".Translate());
	}

	private void cbChatAPISelect_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (AllowChange)
		{
			mw.TalkAPIIndex = cbChatAPISelect.SelectedIndex;
			mw.Set["CGPT"][(gstr)"DIY"] = mw.TalkBoxCurr?.APIName ?? "";
			if (RBCGPTDIY.IsChecked == true)
			{
				mw.LoadTalkDIY();
			}
			BtnCGPTReSet.Content = "打开 {0} 设置".Translate(mw.TalkBoxCurr?.APIName ?? "Steam Workshop");
		}
	}

	private void btn_muti_open_click(object sender, RoutedEventArgs e)
	{
		if (LBHave.SelectedIndex != -1)
		{
			string str = App.MutiSaves[LBHave.SelectedIndex];
			if (str.EndsWith(")") || App.MainWindows.FirstOrDefault((MainWindow x) => x.PrefixSave.Trim('-') == str) != null)
			{
				MessageBoxX.Show("当前多开已经加载".Translate());
			}
			else
			{
				new MainWindow(str, mw).Show();
			}
		}
	}

	private void btn_mutinew_click(object sender, RoutedEventArgs e)
	{
		string savename = TBNew.Text;
		string text = "()#:|/\\?*<>-";
		foreach (char value in text)
		{
			if (savename.Contains(value))
			{
				MessageBoxX.Show("存档名不能包括特殊符号".Translate());
				return;
			}
		}
		if (App.MutiSaves.FirstOrDefault((string x) => x.ToLowerInvariant() == savename.ToLowerInvariant()) != null)
		{
			MessageBoxX.Show("存档名重复".Translate());
			return;
		}
		LPS lPS = new LPS(mw.Set);
		lPS.SetInt("savetimes", 0);
		File.WriteAllText(ExtensionValue.BaseDirectory + "\\Setting-" + savename + ".lps", lPS.ToString());
		App.MutiSaves.Add(savename);
		new MainWindow(savename, mw).Show();
	}

	private void btn_mutidel_Click(object sender, RoutedEventArgs e)
	{
		if (LBHave.SelectedIndex != -1)
		{
			string str = App.MutiSaves[LBHave.SelectedIndex];
			if (str == "默认存档".Translate())
			{
				MessageBoxX.Show("默认存档无法删除,请使用重新开始功能重新开始游戏".Translate());
			}
			else if (str.EndsWith(")") || App.MainWindows.FirstOrDefault((MainWindow x) => x.PrefixSave.Trim('-') == str) != null)
			{
				MessageBoxX.Show("当前多开已经加载,请先关闭改多开后重试".Translate());
			}
			else if (!App.MutiSaves.Contains(str))
			{
				LoadMutiUI();
			}
			else if (MessageBoxX.Show("是否删除当前选择({0})的多开存档?".Translate(str), "删除前确认".Translate(), MessageBoxButton.YesNo) == MessageBoxResult.Yes)
			{
				File.Delete(ExtensionValue.BaseDirectory + "\\Setting-" + str + ".lps");
				App.MutiSaves.Remove(str);
				LoadMutiUI();
			}
		}
	}

	private void btn_muti_master_click(object sender, RoutedEventArgs e)
	{
		if (LBHave.SelectedIndex != -1)
		{
			string text = App.MutiSaves[LBHave.SelectedIndex];
			FileInfo[] files = new DirectoryInfo(ExtensionValue.BaseDirectory).GetFiles("startup_*");
			for (int i = 0; i < files.Length; i++)
			{
				files[i].Delete();
			}
			if (text != "")
			{
				File.Create(ExtensionValue.BaseDirectory + "\\startup_" + text).Close();
			}
			MessageBoxX.Show("已将当前选择 {0} 设为默认启动存档".Translate(text.Translate()));
		}
	}

	private void btn_fixdata_Click(object sender, RoutedEventArgs e)
	{
		int num;
		try
		{
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create("https://aiopen.exlb.net/VPet/GetPlayTime?steamid=" + SteamClient.SteamId.Value);
			httpWebRequest.Method = "GET";
			string s;
			using (HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse())
			{
				s = new StreamReader(httpWebResponse.GetResponseStream(), Encoding.UTF8).ReadToEnd();
				httpWebResponse.Dispose();
			}
			num = int.Parse(s);
		}
		catch
		{
			MessageBoxX.Show("获取玩家游戏时间失败,请检查网络连接或稍后再试".Translate());
			return;
		}
		if (num == 0)
		{
			return;
		}
		if (mw.GameSavesData.HashCheck)
		{
			int num2 = mw.GameSavesData.Statistics[(gint)"stat_total_time"] / 60;
			if (num2 < num)
			{
				mw.GameSavesData.Statistics[(gint)"stat_total_time"] = num * 60;
				MessageBoxX.Show("陪伴时长已更新".Translate() + $"\n{num2}Min->{num}Min", "修复成功".Translate());
			}
			else
			{
				MessageBoxX.Show("当前游戏时间已经大于Steam服务器记录时间,无需修复".Translate());
			}
			if (mw.GameSavesData.GameSave.LikabilityMax < (double)(100 + num))
			{
				mw.GameSavesData.GameSave.LikabilityMax = 100 + num;
			}
			return;
		}
		GameSave_v2 gameSavesData = mw.GameSavesData;
		mw.GameSavesData = new GameSave_v2(gameSavesData.GameSave.Name);
		mw.GameSavesData.Statistics[(gint)"stat_time"] = gameSavesData.Statistics[(gint)"stat_time"];
		mw.GameSavesData.Statistics[(gint)"stat_autobuy"] = gameSavesData.Statistics[(gint)"stat_autobuy"];
		mw.GameSavesData.Statistics[(gint)"autofeel"] = gameSavesData.Statistics[(gint)"autofeel"];
		mw.GameSavesData.Statistics[(gint)"stat_autogift"] = gameSavesData.Statistics[(gint)"stat_autogift"];
		mw.GameSavesData.Statistics[(gint)"stat_buytimes"] = gameSavesData.Statistics[(gint)"stat_buytimes"];
		mw.GameSavesData.Statistics[(gint)"stat_bb_food"] = gameSavesData.Statistics[(gint)"stat_bb_food"];
		mw.GameSavesData.Statistics[(gint)"stat_bb_drink"] = gameSavesData.Statistics[(gint)"stat_bb_drink"];
		mw.GameSavesData.Statistics[(gint)"stat_bb_drug"] = gameSavesData.Statistics[(gint)"stat_bb_drug"];
		mw.GameSavesData.Statistics[(gint)"stat_bb_drug_exp"] = gameSavesData.Statistics[(gint)"stat_bb_drug_exp"];
		mw.GameSavesData.Statistics[(gint)"stat_bb_snack"] = gameSavesData.Statistics[(gint)"stat_bb_snack"];
		mw.GameSavesData.Statistics[(gint)"stat_bb_functional"] = gameSavesData.Statistics[(gint)"stat_bb_functional"];
		mw.GameSavesData.Statistics[(gint)"stat_bb_meal"] = gameSavesData.Statistics[(gint)"stat_bb_meal"];
		mw.GameSavesData.Statistics[(gint)"stat_bb_gift"] = gameSavesData.Statistics[(gint)"stat_bb_gift"];
		mw.GameSavesData.Statistics[(gint)"stat_work_time"] = gameSavesData.Statistics[(gint)"stat_work_time"];
		mw.GameSavesData.Statistics[(gint)"stat_study_time"] = gameSavesData.Statistics[(gint)"stat_study_time"];
		mw.GameSavesData.Statistics[(gint)"stat_sleep_time"] = gameSavesData.Statistics[(gint)"stat_sleep_time"];
		mw.GameSavesData.Statistics[(gint)"stat_betterbuy"] = gameSavesData.Statistics[(gint)"stat_betterbuy"];
		mw.GameSavesData.Statistics[(gint)"stat_total_time"] = num * 60;
		mw.GameSavesData.GameSave.Event_LevelUp += mw.LevelUP;
		int num3 = num / 120;
		int i = 0;
		if (num3 > 0)
		{
			for (; num3 > i * 100 + 1000; i++)
			{
				num3 -= i * 100 + 1000;
			}
			mw.GameSavesData.GameSave.LevelMax = Math.Min(i, gameSavesData.GameSave.LevelMax);
			mw.GameSavesData.GameSave.Level = Math.Min(num3 + (gameSavesData.GameSave.LevelMax - i) * 500, gameSavesData.GameSave.Level);
		}
		int num4 = (200 * mw.GameSavesData.GameSave.Level - 100) * mw.GameSavesData.GameSave.LevelMax + 1;
		mw.GameSavesData.GameSave.Money = Math.Min(num4, gameSavesData.GameSave.Money);
		mw.GameSavesData.GameSave.LikabilityMax += num;
		mw.GameSavesData.GameSave.Likability = gameSavesData.GameSave.Likability;
		MessageBoxX.Show("数据修复成功".Translate());
	}

	private void ConsoleBox_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set.DeBug = ConsoleBox.IsChecked == true;
		}
	}

	private void TextBoxHostName_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (AllowChange)
		{
			mw.GameSavesData.GameSave.HostName = TextBoxHostName.Text;
		}
	}

	private void TextBoxHostBDay_SelectedDateTimeChanged(object sender, SelectedValueChangedRoutedEventArgs<DateTime?> e)
	{
		if (AllowChange && TextBoxHostBDay.SelectedDateTime.HasValue)
		{
			mw.GameSavesData.SetDateTime("HostBDay", TextBoxHostBDay.SelectedDateTime.Value);
		}
	}

	private void SwitchOpacityHitThrough_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set.OpacityHitThrough = SwitchOpacityHitThrough.IsChecked == true;
		}
	}

	private void SwitchOpacity_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			if (SwitchOpacity.IsChecked == true)
			{
				mw.Set.OpacityHitThrough = true;
				mw.Set.OpacityMain = true;
				SwitchOpacityHitThrough.IsChecked = true;
				mw.Opacity = mw.Set.Opacity;
			}
			else
			{
				mw.Set.OpacityMain = false;
				mw.Opacity = 1.0;
			}
		}
	}

	private void OpacitySlider_PreviewMouseUp(object sender, MouseButtonEventArgs e)
	{
		mw.Set.Opacity = OpacitySlider.Value;
		if (mw.Set.OpacityMain)
		{
			mw.Opacity = mw.Set.Opacity;
		}
	}

	private void AutoChangeWindowEvent_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			if (AutoChangeWindowEvent.IsChecked == true)
			{
				mw.Set.AutoChangeWindow = true;
			}
			else
			{
				mw.Set.AutoChangeWindow = false;
			}
			UpdateMoveAreaText();
		}
	}

	private async void BC_Click(object sender, RoutedEventArgs e)
	{
		string stringToEscape = await mw.GenerateAuthKey();
		ExtensionFunction.StartURL($"https://bettercontribution.exlb.net/shop#steamid={mw.SteamID}&checkkey={Uri.EscapeDataString(stringToEscape)}&lang={LocalizeCore.CurrentCulture}");
	}

	private async void TC_Click(object sender, RoutedEventArgs e)
	{
		string stringToEscape = await mw.GenerateAuthKey();
		ExtensionFunction.StartURL($"https://TransContribution.exlb.net/#steamid={mw.SteamID}&checkkey={Uri.EscapeDataString(stringToEscape)}&lang={LocalizeCore.CurrentCulture}");
	}

	private async void VV_Click(object sender, RoutedEventArgs e)
	{
		string stringToEscape = await mw.GenerateAuthKey();
		ExtensionFunction.StartURL($"https://vpetvote.exlb.net/#steamid={mw.SteamID}&checkkey={Uri.EscapeDataString(stringToEscape)}&lang={LocalizeCore.CurrentCulture}");
	}

	private void ButtonReLS_Click(object sender, RoutedEventArgs e)
	{
		workshopVerificationErrors.Clear();
		ShowModList();
	}

	private void tb_seach_mod_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (AllowChange)
		{
			RenderModList(selectedModInfo?.Path.FullName, tb_seach_mod.Text);
		}
	}

	private void SwitchHideFromTaskControl_OnChecked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set.HideFromTaskControl = SwitchHideFromTaskControl.IsChecked == true;
			ButtonRestartGraph.Visibility = Visibility.Visible;
		}
	}
}
