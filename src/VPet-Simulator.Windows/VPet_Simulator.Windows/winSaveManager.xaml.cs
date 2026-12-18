using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using LinePutScript;
using LinePutScript.Localization.WPF;
using Panuon.WPF;
using Panuon.WPF.UI;
using Steamworks;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows;

public partial class winSaveManager : WindowX, IComponentConnector
{
	private sealed class SaveEntry
	{
		public enum SourceType
		{
			Local,
			Backup,
			Steam
		}

		public SourceType Source { get; init; }

		public string SourceText => Source switch
		{
			SourceType.Local => "本地".Translate(), 
			SourceType.Backup => "备份".Translate(), 
			SourceType.Steam => "Steam云".Translate(), 
			_ => string.Empty, 
		};

		public string SourceToolTip => Source switch
		{
			SourceType.Local => "本地存档, 会被Steam自动同步".Translate(), 
			SourceType.Backup => "本地备份文件, 不会被steam云存档同步".Translate(), 
			SourceType.Steam => "Steam云备份存档, 跟随Steam账号保存".Translate(), 
			_ => string.Empty, 
		};

		public string SaveId { get; init; } = string.Empty;

		public string PetName { get; init; } = string.Empty;

		public DateTime SaveTime { get; init; } = DateTime.MinValue;

		public string SaveTimeText { get; init; } = string.Empty;

		public string LevelText { get; init; } = string.Empty;

		public string MoneyText { get; init; } = string.Empty;

		public string FullPath { get; init; } = string.Empty;

		public string SteamPath { get; init; } = string.Empty;

		public bool HashCheck { get; init; }

		public string HashCheckText
		{
			get
			{
				if (!HashCheck)
				{
					return "Fail";
				}
				return "Pass";
			}
		}
	}

	private readonly MainWindow mw;

	private List<SaveEntry> allEntries = new List<SaveEntry>();

	public winSaveManager(MainWindow mw)
	{
		InitializeComponent();
		this.mw = mw;
		Owner = mw;
		Title = "存档管理器".Translate() + " " + mw.PrefixSave;
		DPStart.SelectedDateTime = DateTime.Now.AddYears(-1);
		RefreshSaveList();
	}

	private void RefreshSaveList()
	{
		List<SaveEntry> list = new List<SaveEntry>();
		foreach (SaveEntry localSaveEntry in GetLocalSaveEntries())
		{
			list.Add(localSaveEntry);
		}
		foreach (SaveEntry steamSaveEntry in GetSteamSaveEntries())
		{
			list.Add(steamSaveEntry);
		}
		allEntries = list.OrderByDescending((SaveEntry x) => x.SaveTime).ToList();
		ApplyFilters();
	}

	private void ApplyFilters()
	{
		IEnumerable<SaveEntry> source = allEntries;
		if (CBTypeFilter.SelectedItem is ComboBoxItem { Tag: var tag })
		{
			switch (tag?.ToString())
			{
			case "local":
				source = source.Where((SaveEntry x) => x.Source == SaveEntry.SourceType.Local);
				break;
			case "localbackup":
				source = source.Where((SaveEntry x) => x.Source == SaveEntry.SourceType.Backup);
				break;
			case "steam":
				source = source.Where((SaveEntry x) => x.Source == SaveEntry.SourceType.Steam);
				break;
			}
		}
		if (DPStart.SelectedDateTime.HasValue)
		{
			DateTime start = DPStart.SelectedDateTime.Value.Date;
			source = source.Where((SaveEntry x) => x.SaveTime >= start);
		}
		if (DPEnd.SelectedDateTime.HasValue)
		{
			DateTime endExclusive = DPEnd.SelectedDateTime.Value.Date.AddDays(1.0);
			source = source.Where((SaveEntry x) => x.SaveTime < endExclusive);
		}
		List<SaveEntry> itemsSource = source.OrderByDescending((SaveEntry x) => x.SaveTime).ToList();
		DataGridSaves.ItemsSource = itemsSource;
		ICollectionView defaultView = CollectionViewSource.GetDefaultView(DataGridSaves.ItemsSource);
		if (defaultView != null)
		{
			defaultView.SortDescriptions.Clear();
			defaultView.SortDescriptions.Add(new SortDescription("SaveTime", ListSortDirection.Descending));
			defaultView.Refresh();
		}
		foreach (DataGridColumn column in DataGridSaves.Columns)
		{
			column.SortDirection = null;
		}
		DataGridColumn dataGridColumn = DataGridSaves.Columns.FirstOrDefault((DataGridColumn c) => c.SortMemberPath == "SaveTime");
		if (dataGridColumn != null)
		{
			dataGridColumn.SortDirection = ListSortDirection.Descending;
		}
		if (DataGridSaves.Items.Count > 0)
		{
			DataGridSaves.SelectedIndex = 0;
		}
	}

	private IEnumerable<SaveEntry> GetLocalSaveEntries()
	{
		List<SaveEntry> list = new List<SaveEntry>();
		List<FileInfo> list2 = new List<FileInfo>();
		string searchPattern = "Save" + mw.PrefixSave + "_*.lps";
		string path = Path.Combine(ExtensionValue.BaseDirectory, "Saves");
		string path2 = Path.Combine(ExtensionValue.BaseDirectory, "Saves_BKP");
		if (Directory.Exists(path))
		{
			list2.AddRange(new DirectoryInfo(path).GetFiles(searchPattern));
		}
		if (Directory.Exists(path2))
		{
			list2.AddRange(new DirectoryInfo(path2).GetFiles(searchPattern));
		}
		foreach (FileInfo item in list2.OrderByDescending((FileInfo x) => x.LastWriteTime))
		{
			try
			{
				GameSave_v2 gameSave_v = new GameSave_v2(new LPS(File.ReadAllText(item.FullName)));
				list.Add(new SaveEntry
				{
					Source = ((item.Directory?.Name == "Saves_BKP") ? SaveEntry.SourceType.Backup : SaveEntry.SourceType.Local),
					SaveId = Path.GetFileNameWithoutExtension(item.Name),
					PetName = gameSave_v.GameSave.Name,
					SaveTime = item.LastWriteTime,
					SaveTimeText = item.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"),
					LevelText = $"{gameSave_v.GameSave.Level} (x{gameSave_v.GameSave.LevelMax})",
					MoneyText = gameSave_v.GameSave.Money.ToString("f2"),
					FullPath = item.FullName,
					HashCheck = gameSave_v.HashCheck
				});
			}
			catch
			{
			}
		}
		return list;
	}

	private IEnumerable<SaveEntry> GetSteamSaveEntries()
	{
		List<SaveEntry> list = new List<SaveEntry>();
		if (!mw.IsSteamUser)
		{
			return list;
		}
		foreach (string item in (from x in SteamRemoteStorage.Files.ToList()
			where x.StartsWith("VPetCloud/Save" + mw.PrefixSave + "_") && x.EndsWith(".lps")
			select x).ToList())
		{
			string lps;
			try
			{
				byte[] array = SteamRemoteStorage.FileRead(item);
				if (array == null || array.Length == 0)
				{
					continue;
				}
				lps = Encoding.UTF8.GetString(array);
				goto IL_0074;
			}
			catch
			{
			}
			continue;
			IL_0074:
			try
			{
				GameSave_v2 gameSave_v = new GameSave_v2(new LPS(lps));
				DateTime dateTime = ParseSteamSaveTime(item);
				list.Add(new SaveEntry
				{
					Source = SaveEntry.SourceType.Steam,
					SaveId = Path.GetFileNameWithoutExtension(item),
					PetName = gameSave_v.GameSave.Name,
					SaveTime = dateTime,
					SaveTimeText = ((dateTime == DateTime.MinValue) ? "-" : dateTime.ToString("yyyy-MM-dd HH:mm:ss")),
					LevelText = $"{gameSave_v.GameSave.Level} (x{gameSave_v.GameSave.LevelMax})",
					MoneyText = gameSave_v.GameSave.Money.ToString("f2"),
					SteamPath = item,
					HashCheck = gameSave_v.HashCheck
				});
			}
			catch
			{
			}
		}
		return list;
	}

	private static DateTime ParseSteamSaveTime(string steamFilePath)
	{
		try
		{
			string text = Path.GetFileNameWithoutExtension(steamFilePath).Split('_').LastOrDefault();
			if (string.IsNullOrEmpty(text))
			{
				return DateTime.MinValue;
			}
			if (long.TryParse(text, NumberStyles.HexNumber, null, out var result))
			{
				return new DateTime(result * 60000);
			}
		}
		catch
		{
		}
		return DateTime.MinValue;
	}

	private void LoadSelectedSave()
	{
		if (!(DataGridSaves.SelectedItem is SaveEntry saveEntry))
		{
			return;
		}
		string lps;
		if (!string.IsNullOrEmpty(saveEntry.SteamPath))
		{
			try
			{
				byte[] array = SteamRemoteStorage.FileRead(saveEntry.SteamPath);
				if (array == null || array.Length == 0)
				{
					MessageBoxX.Show("Steam云存档文件不存在,请刷新后重试".Translate(), "加载失败".Translate(), MessageBoxIcon.Warning);
					return;
				}
				lps = Encoding.UTF8.GetString(array);
			}
			catch
			{
				MessageBoxX.Show("读取Steam云存档失败,请稍后重试".Translate(), "加载失败".Translate(), MessageBoxIcon.Warning);
				return;
			}
		}
		else
		{
			if (!File.Exists(saveEntry.FullPath))
			{
				MessageBoxX.Show("存档文件不存在,请刷新后重试".Translate(), "加载失败".Translate(), MessageBoxIcon.Warning);
				return;
			}
			lps = File.ReadAllText(saveEntry.FullPath);
		}
		if (MessageBoxX.Show("存档名称:{0}\n保存时间:{1}\n存档等级:{2}\n存档金钱:{3}\nHashCheck:{4}\n是否加载该备份存档? 当前游戏数据会丢失".Translate(saveEntry.PetName, saveEntry.SaveTimeText, saveEntry.LevelText, saveEntry.MoneyText, saveEntry.HashCheck), "是否加载该备份存档? 当前游戏数据会丢失".Translate(), MessageBoxButton.YesNo, MessageBoxIcon.Info) != MessageBoxResult.Yes)
		{
			return;
		}
		try
		{
			if (!mw.SavesLoad(new LPS(lps)))
			{
				MessageBoxX.Show("存档损毁,无法加载该存档\n可能是上次储存出错或Steam云同步导致的\n请在设置中加载备份还原存档", "存档损毁".Translate());
			}
			else
			{
				MessageBoxX.Show("加载成功".Translate());
			}
		}
		catch (Exception ex)
		{
			MessageBoxX.Show("存档损毁,无法加载该存档\n可能是数据溢出/超模导致的\n" + ex.Message, "存档损毁".Translate());
		}
	}

	private void BtnRefresh_Click(object sender, RoutedEventArgs e)
	{
		RefreshSaveList();
	}

	private void BtnLoad_Click(object sender, RoutedEventArgs e)
	{
		LoadSelectedSave();
	}

	private void Filter_Changed(object sender, SelectedValueChangedRoutedEventArgs<DateTime?> e)
	{
		if (IsLoaded)
		{
			ApplyFilters();
		}
	}

	private void BtnClose_Click(object sender, RoutedEventArgs e)
	{
		Close();
	}

	private void Filter_Changed(object sender, SelectionChangedEventArgs e)
	{
		if (IsLoaded)
		{
			ApplyFilters();
		}
	}
}
