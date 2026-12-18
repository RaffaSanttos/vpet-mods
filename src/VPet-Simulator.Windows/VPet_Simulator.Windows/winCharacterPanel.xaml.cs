using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LinePutScript;
using LinePutScript.Localization.WPF;
using Microsoft.Win32;
using Panuon.WPF;
using Panuon.WPF.UI;
using Steamworks;
using Steamworks.Data;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows;

public partial class winCharacterPanel : WindowX, IComponentConnector
{
	public sealed class EvaluationSummary
	{
		public DateTime GeneratedAt { get; }

		public string PetName { get; }

		public bool IsSaveVerified { get; }

		public DateTime? Birthday { get; }

		public double DaysTogether { get; }

		public int Level { get; }

		public int LevelMax { get; }

		public double TotalExpGained { get; }

		public double Money { get; }

		public double Likability { get; }

		public double LikabilityMax { get; }

		public double LikabilityShare { get; }

		public double TotalHours { get; }

		public double AverageDailyHours { get; }

		public double WorkHours { get; }

		public double StudyHours { get; }

		public double SleepHours { get; }

		public double OtherHours { get; }

		public double WorkShare { get; }

		public double StudyShare { get; }

		public double SleepShare { get; }

		public double OtherShare { get; }

		public int OpenCount { get; }

		public double AverageSessionMinutes { get; }

		public int TouchHeadCount { get; }

		public int TouchBodyCount { get; }

		public int TouchCount { get; }

		public double TouchHeadShare { get; }

		public int SayCount { get; }

		public int DanceCount { get; }

		public double MoveDistanceMeters { get; }

		public int PositiveExpDialogueCount { get; }

		public int NegativeExpDialogueCount { get; }

		public int PositiveLikabilityDialogueCount { get; }

		public int NegativeLikabilityDialogueCount { get; }

		public int PositiveMoneyDialogueCount { get; }

		public int NegativeMoneyDialogueCount { get; }

		public int PositiveDialogueCount { get; }

		public int NegativeDialogueCount { get; }

		public int DialogueOutcomeCount { get; }

		public double PositiveDialogueShare { get; }

		public double DialogueOutcomeShare { get; }

		public int PurchaseCount { get; }

		public double TotalPurchaseAmount { get; }

		public double AveragePurchaseAmount { get; }

		public int AutoBuyCount { get; }

		public int AutoGiftCount { get; }

		public double AutoPurchaseShare { get; }

		public double GiftLikabilityGained { get; }

		public double DrugExpGained { get; }

		public Dictionary<string, double> SpendingByCategory { get; }

		public Dictionary<string, double> SpendingShareByCategory { get; }

		public string? FavoriteSpendingCategory { get; }

		public double FavoriteSpendingCategoryShare { get; }

		public int DistinctPurchasedItemCount { get; private set; }

		public string? MostPurchasedItem { get; private set; }

		public int MostPurchasedItemCount { get; }

		public int SingleWorkMoneyMax { get; }

		public int SingleStudyExpMax { get; }

		public double LogicIntervalSeconds { get; }

		public double FullStateHours { get; }

		public double FullStateShare { get; }

		public bool EverFeelingEmpty { get; }

		public bool EverHungry { get; }

		public bool EverThirsty { get; }

		public bool EverHungryAndThirsty { get; }

		public bool EverAllNeedsEmpty { get; }

		public bool EverIllWithoutMoney { get; }

		public int UnlockedPhotoCount { get; }

		public int FavoritePhotoCount { get; }

		public int WorkshopModCount { get; }

		public int EnabledWorkshopModCount { get; }

		public EvaluationSummary(MainWindow mw)
		{
			EvaluationSummary evaluationSummary = this;
			ArgumentNullException.ThrowIfNull(mw, "mw");
			GameSave_v2 gameSavesData = mw.GameSavesData;
			GameSave_VPet gameSave = gameSavesData.GameSave;
			Statistics statistics = gameSavesData.Statistics;
			GeneratedAt = DateTime.Now;
			PetName = gameSave.Name;
			IsSaveVerified = gameSavesData.HashCheck;
			Level = gameSave.Level;
			LevelMax = gameSave.LevelMax;
			TotalExpGained = gameSave.TotalExpGained();
			Money = gameSave.Money;
			Likability = gameSave.Likability;
			LikabilityMax = gameSave.LikabilityMax;
			LikabilityShare = SafeRatio(Likability, LikabilityMax);
			DateTime dateTime = gameSavesData[(gdat)"birthday"];
			if (dateTime != default(DateTime))
			{
				Birthday = dateTime;
				DaysTogether = Math.Max(0.0, (GeneratedAt - dateTime).TotalDays);
			}
			long num = statistics[(gi64)"stat_total_time"];
			long num2 = statistics[(gi64)"stat_work_time"];
			long num3 = statistics[(gi64)"stat_study_time"];
			long num4 = statistics[(gi64)"stat_sleep_time"];
			long num5 = Math.Max(0L, num - num2 - num3 - num4);
			TotalHours = (double)num / 3600.0;
			WorkHours = (double)num2 / 3600.0;
			StudyHours = (double)num3 / 3600.0;
			SleepHours = (double)num4 / 3600.0;
			OtherHours = (double)num5 / 3600.0;
			WorkShare = SafeRatio(num2, num);
			StudyShare = SafeRatio(num3, num);
			SleepShare = SafeRatio(num4, num);
			OtherShare = SafeRatio(num5, num);
			AverageDailyHours = SafeRatio(TotalHours, DaysTogether);
			OpenCount = statistics[(gint)"stat_open_times"];
			AverageSessionMinutes = SafeRatio((double)num / 60.0, OpenCount);
			TouchHeadCount = statistics[(gint)"stat_touch_head"];
			TouchBodyCount = statistics[(gint)"stat_touch_body"];
			TouchCount = TouchHeadCount + TouchBodyCount;
			TouchHeadShare = SafeRatio(TouchHeadCount, TouchCount);
			SayCount = statistics[(gint)"stat_say_times"];
			DanceCount = statistics[(gint)"stat_music"];
			MoveDistanceMeters = (double)statistics[(gi64)"stat_move_length"] * 2.54 / 9600.0;
			PositiveExpDialogueCount = statistics[(gint)"stat_say_exp_p"];
			NegativeExpDialogueCount = statistics[(gint)"stat_say_exp_d"];
			PositiveLikabilityDialogueCount = statistics[(gint)"stat_say_like_p"];
			NegativeLikabilityDialogueCount = statistics[(gint)"stat_say_like_d"];
			PositiveMoneyDialogueCount = statistics[(gint)"stat_say_money_p"];
			NegativeMoneyDialogueCount = statistics[(gint)"stat_say_money_d"];
			PositiveDialogueCount = PositiveExpDialogueCount + PositiveLikabilityDialogueCount + PositiveMoneyDialogueCount;
			NegativeDialogueCount = NegativeExpDialogueCount + NegativeLikabilityDialogueCount + NegativeMoneyDialogueCount;
			DialogueOutcomeCount = PositiveDialogueCount + NegativeDialogueCount;
			PositiveDialogueShare = SafeRatio(PositiveDialogueCount, DialogueOutcomeCount);
			DialogueOutcomeShare = SafeRatio(DialogueOutcomeCount, SayCount);
			PurchaseCount = statistics[(gint)"stat_buytimes"];
			TotalPurchaseAmount = statistics[(gdbe)"stat_betterbuy"];
			AveragePurchaseAmount = SafeRatio(TotalPurchaseAmount, PurchaseCount);
			AutoBuyCount = statistics[(gint)"stat_autobuy"];
			AutoGiftCount = statistics[(gint)"stat_autogift"];
			AutoPurchaseShare = SafeRatio(AutoBuyCount + AutoGiftCount, PurchaseCount);
			GiftLikabilityGained = statistics[(gdbe)"stat_bb_gift_like"];
			DrugExpGained = statistics[(gdbe)"stat_bb_drug_exp"];
			SpendingByCategory = new Dictionary<string, double>
			{
				["special"] = statistics[(gdbe)"stat_bb_food"],
				["drink"] = statistics[(gdbe)"stat_bb_drink"],
				["drug"] = statistics[(gdbe)"stat_bb_drug"],
				["functional"] = statistics[(gdbe)"stat_bb_functional"],
				["gift"] = statistics[(gdbe)"stat_bb_gift"],
				["meal"] = statistics[(gdbe)"stat_bb_meal"],
				["snack"] = statistics[(gdbe)"stat_bb_snack"]
			};
			SpendingShareByCategory = SpendingByCategory.ToDictionary((KeyValuePair<string, double> x) => x.Key, (KeyValuePair<string, double> x) => SafeRatio(x.Value, evaluationSummary.TotalPurchaseAmount));
			KeyValuePair<string, double> keyValuePair = SpendingByCategory.MaxBy((KeyValuePair<string, double> x) => x.Value);
			if (keyValuePair.Value > 0.0)
			{
				FavoriteSpendingCategory = keyValuePair.Key;
				FavoriteSpendingCategoryShare = SafeRatio(keyValuePair.Value, TotalPurchaseAmount);
			}
			int num6 = 0;
			foreach (KeyValuePair<string, SetObject> item in statistics.Data.Where((KeyValuePair<string, SetObject> x) => x.Key.StartsWith("buy_", StringComparison.Ordinal) && x.Value != null))
			{
				int integer = item.Value.GetInteger();
				if (integer <= 0)
				{
					continue;
				}
				string itemName = item.Key.Substring(4);
				Food food = mw.Foods.FirstOrDefault((Food x) => x.Name == itemName);
				if (food != null)
				{
					DistinctPurchasedItemCount++;
					if (integer > num6)
					{
						num6 = integer;
						MostPurchasedItem = food.TranslateName;
					}
				}
			}
			MostPurchasedItemCount = num6;
			if (mw.IsSteamUser)
			{
				SingleWorkMoneyMax = SteamUserStats.GetStatInt("stat_single_profit_money");
				SingleStudyExpMax = SteamUserStats.GetStatInt("stat_single_profit_exp");
			}
			else
			{
				SingleWorkMoneyMax = statistics[(gint)"stat_single_profit_money"];
				SingleStudyExpMax = statistics[(gint)"stat_single_profit_exp"];
			}
			LogicIntervalSeconds = mw.Set.LogicInterval;
			FullStateHours = (double)statistics[(gint)"stat_100_all"] * LogicIntervalSeconds / 3600.0;
			FullStateShare = SafeRatio(FullStateHours, TotalHours);
			EverFeelingEmpty = statistics[(gbol)"stat_0_feel"];
			EverHungry = statistics[(gbol)"stat_0_strengthfood"];
			EverThirsty = statistics[(gbol)"stat_0_strengthdrink"];
			EverHungryAndThirsty = statistics[(gbol)"stat_0_sd_sf"];
			EverAllNeedsEmpty = statistics[(gbol)"stat_0_all"];
			EverIllWithoutMoney = statistics[(gbol)"stat_ill_nomoney"];
			UnlockedPhotoCount = Enumerable.Count(mw.Photos, (Photo x) => x.IsUnlock);
			FavoritePhotoCount = Enumerable.Count(mw.Photos, (Photo x) => x.IsUnlock && x.IsStar);
			List<CoreMOD> list = mw.CoreMODs.FindAll((CoreMOD x) => x.Path.FullName.Contains("workshop", StringComparison.OrdinalIgnoreCase));
			WorkshopModCount = list.Count;
			EnabledWorkshopModCount = Enumerable.Count(list, (CoreMOD x) => x.IsOnMOD(mw));
		}

		private static double SafeRatio(double numerator, double denominator)
		{
			if (!(denominator > 0.0))
			{
				return 0.0;
			}
			return numerator / denominator;
		}
	}

	private class StatInfo : INotifyPropertyChanged
	{
		private double _statCount;

		public string StatId { get; set; }

		public string StatName { get; set; }

		public double StatCount
		{
			get
			{
				return Math.Round(_statCount, 2);
			}
			set
			{
				if (_statCount != value)
				{
					_statCount = value;
					OnPropertyChanged("StatCount");
				}
			}
		}

		public event PropertyChangedEventHandler? PropertyChanged;

		public StatInfo(string statId, double statCount)
		{
			StatId = statId;
			StatCount = statCount;
			if (statId.StartsWith("eval_day_", StringComparison.Ordinal))
			{
				StatName = "eval_day".Translate() + "_" + statId.Substring(9);
			}
			else if (statId.StartsWith("eval_month_", StringComparison.Ordinal))
			{
				StatName = "eval_month".Translate() + "_" + statId.Substring(11);
			}
			else if (statId.StartsWith("eval_work_project_", StringComparison.Ordinal))
			{
				StatName = "eval_work_project".Translate() + "_" + Uri.UnescapeDataString(statId.Substring(18)).Translate();
			}
			else if (statId.StartsWith("eval_study_project_", StringComparison.Ordinal))
			{
				StatName = "eval_study_project".Translate() + "_" + Uri.UnescapeDataString(statId.Substring(19)).Translate();
			}
			else if (statId.StartsWith("buy_"))
			{
				StatName = "购买次数".Translate() + "_" + statId.Substring(4).Translate();
			}
			else if (statId.StartsWith("stat_"))
			{
				StatName = "统计".Translate() + "_" + statId.Substring(5).Translate();
			}
			else
			{
				StatName = statId.Translate();
			}
		}

		protected virtual void OnPropertyChanged(string propertyName)
		{
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
		}
	}

	private MainWindow mw;

	private bool load2;

	private List<(string name, PetLoader loader)>? bdpetlist;

	private ObservableCollection<StatInfo> StatList { get; set; } = new ObservableCollection<StatInfo>();

	public winCharacterPanel(MainWindow mw)
	{
		this.mw = mw;
		InitializeComponent();
		Title = "面板".Translate() + " " + mw.PrefixSave;
		mw.Windows.Add(this);
		foreach (KeyValuePair<string, SetObject> datum in mw.GameSavesData.Statistics.Data)
		{
			StatList.Add(new StatInfo(datum.Key, datum.Value.GetDouble()));
		}
		DataGridStatic.ItemsSource = StatList;
		mw.GameSavesData.Statistics.StatisticChanged += Statistics_StatisticChanged;
		if (mw.GameSavesData.HashCheck)
		{
			cb_NoCheat.IsEnabled = true;
			if (mw.IsSteamUser)
			{
				cb_AgreeUpload.IsEnabled = true;
			}
		}
		Task.Run((Action)Load_Log);
	}

	private void Statistics_StatisticChanged(Statistics sender, string name, SetObject? value)
	{
		if (value == null)
		{
			return;
		}
		Dispatcher.Invoke(() =>
		{
			try
			{
				StatInfo statInfo = StatList.FirstOrDefault((StatInfo x) => x.StatId == name);
				if (statInfo != null)
				{
					statInfo.StatCount = value.GetDouble();
				}
				else
				{
					StatList.Add(new StatInfo(name, value.GetDouble()));
				}
			}
			catch
			{
			}
		});
	}

	private void TextBox_Search_TextChanged(object sender, TextChangedEventArgs e)
	{
		TextBox textBox = sender as TextBox;
		if (textBox == null)
		{
			return;
		}
		if (string.IsNullOrWhiteSpace(textBox.Text))
		{
			DataGridStatic.ItemsSource = StatList;
			return;
		}
		DataGridStatic.ItemsSource = StatList.Where((StatInfo i) => i.StatName.IndexOf(textBox.Text, StringComparison.InvariantCultureIgnoreCase) >= 0 || i.StatId.IndexOf(textBox.Text, StringComparison.InvariantCultureIgnoreCase) >= 0);
	}

	private void WindowX_Closed(object sender, EventArgs e)
	{
		mw.GameSavesData.Statistics.StatisticChanged -= Statistics_StatisticChanged;
		mw.Windows.Remove(this);
	}

	private void btn_r_save_Click(object sender, RoutedEventArgs e)
	{
		SaveFileDialog saveFileDialog = new SaveFileDialog
		{
			FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "VPet_Rank.png"),
			Filter = "PNG Image File|*.png"
		};
		if (saveFileDialog.ShowDialog() != true)
		{
			return;
		}
		r_viewbox.ScrollToTop();
		FrameworkElement frameworkElement = ((!(r_output.ActualWidth > r_output_base.ActualWidth)) ? ((FrameworkElement)r_output_base) : ((FrameworkElement)r_output));
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap((int)frameworkElement.ActualWidth, (int)frameworkElement.ActualHeight, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(frameworkElement);
		string fileName = saveFileDialog.FileName;
		using MemoryStream memoryStream = new MemoryStream();
		PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
		pngBitmapEncoder.Frames.Add(BitmapFrame.Create(renderTargetBitmap));
		pngBitmapEncoder.Save(memoryStream);
		File.WriteAllBytes(fileName, memoryStream.ToArray());
		if (mw.IsSteamUser && cb_AgreeUpload.IsChecked == true)
		{
			SteamScreenshots.AddScreenshot(fileName, null, renderTargetBitmap.PixelWidth, renderTargetBitmap.PixelHeight);
		}
		Process.Start(new ProcessStartInfo
		{
			FileName = fileName,
			UseShellExecute = true
		});
	}

	private void cb_AgreeUpload_Checked(object sender, RoutedEventArgs e)
	{
		cb_NoCheat.IsChecked = true;
	}

	private void cb_NoCheat_Unchecked(object sender, RoutedEventArgs e)
	{
		cb_AgreeUpload.IsChecked = false;
	}

	private void btn_r_genRank_Click(object sender, RoutedEventArgs e)
	{
		btn_r_genRank.IsEnabled = false;
		pb_r_genRank.Value = 0.0;
		pb_r_genRank.Visibility = Visibility.Visible;
		Task.Run((Action)GenRank);
	}

	private async void GenRank()
	{
		mw.Set["v"][(gint)"rank"] = DateTime.Now.Year;
		bool flag = mw.IsSteamUser;
		if (flag)
		{
			flag = await Dispatcher.InvokeAsync(() => cb_AgreeUpload.IsChecked == true);
		}
		bool useranking = flag;
		string petname = mw.GameSavesData.GameSave.Name;
		string username = (mw.IsSteamUser ? SteamClient.Name : Environment.UserName);
		int timelength = mw.GameSavesData.Statistics[(gint)"stat_total_time"];
		double timelength_h = (double)timelength / 3600.0;
		double startdatelength = (DateTime.Now - mw.GameSavesData[(gdat)"birthday"]).TotalDays;
		double startlengthrank = 0.0;
		if (useranking)
		{
			Leaderboard? leaderboard = await SteamUserStats.FindOrCreateLeaderboardAsync("stat_total_time", LeaderboardSort.Descending, LeaderboardDisplay.Numeric);
			LeaderboardUpdate? leaderboardUpdate = null;
			if (leaderboard.HasValue)
			{
				leaderboardUpdate = await leaderboard.Value.ReplaceScore(timelength);
			}
			double num = ((double?)leaderboard?.EntryCount) ?? 1.0;
			startlengthrank = 1.0 - (((double?)(leaderboardUpdate.HasValue ? new int?(leaderboardUpdate.GetValueOrDefault().NewGlobalRank - 1) : ((int?)null))) ?? num) / num;
		}
		string startlengthranktext;
		if (startlengthrank < 0.5)
		{
			startlengthranktext = "\"" + "主人~多陪陪我~".Translate() + "\"";
		}
		else
		{
			startlengthranktext = "\"" + "主人~感谢陪伴~".Translate() + "\"";
		}
		double timelengthph = timelength_h / startdatelength;
		string timelengthphtext;
		string timelengthtext;
		int timelength_i;
		if (timelengthph < 2.0)
		{
			timelengthphtext = "同学".Translate();
			timelengthtext = "\"" + "学长~前辈~".Translate() + "\"";
			timelength_i = 1;
		}
		else if (timelengthph < 4.0)
		{
			timelengthphtext = "朋友".Translate();
			timelengthtext = "\"" + "兄弟!".Translate() + "\"";
			timelength_i = 2;
		}
		else if (timelengthph < 7.0)
		{
			timelengthphtext = "挚友".Translate();
			timelengthtext = "\"" + "不求同年同月同日生，但求同年同月同日打开《虚拟桌宠模拟器》".Translate() + "\"";
			timelength_i = 3;
		}
		else if (timelengthph < 10.0)
		{
			timelengthphtext = "家人".Translate();
			timelengthtext = "\"" + "We are 伐木累~".Translate() + "\"";
			timelength_i = 4;
		}
		else
		{
			timelengthphtext = "女鹅".Translate();
			timelengthtext = "\"" + "爸妈~ 这么叫好像不太好".Translate() + "\"";
			timelength_i = 5;
		}
		await Dispatcher.InvokeAsync(() => pb_r_genRank.Value = 10.0);
		string studytext;
		int study_i;
		if (mw.GameSavesData.GameSave.Level < 20)
		{
			studytext = "相当于桌宠的小学学历哦\n\"肃清! {0}的安魂曲☆\"".Translate(petname);
			study_i = 1;
		}
		else if (mw.GameSavesData.GameSave.Level < 40)
		{
			studytext = "相当于桌宠的中学学历哦\n<高考桌宠100天>".Translate();
			study_i = 2;
		}
		else if (mw.GameSavesData.GameSave.Level < 60)
		{
			studytext = "相当于桌宠的大学学历哦\n\"大学生上课吃饭睡觉, {0}学习吃饭睡觉, {0}＝大学生\"".Translate(petname);
			study_i = 3;
		}
		else if (mw.GameSavesData.GameSave.Level < 80)
		{
			studytext = "相当于桌宠的博士学历哦\n\"大学生上课吃饭睡觉, 人家和那个带兜帽的没关系啦\"".Translate();
			study_i = 4;
		}
		else
		{
			studytext = "<虚拟桌宠模拟器砖家>\n\"一定是{0}干的!\"".Translate(username);
			study_i = 5;
		}
		double studyexpmaxrank = 0.0;
		double studymoneymaxrank = 0.0;
		int studyexpmax;
		int studymoneymax;
		if (mw.IsSteamUser)
		{
			studyexpmax = SteamUserStats.GetStatInt("stat_single_profit_exp");
			studymoneymax = SteamUserStats.GetStatInt("stat_single_profit_money");
		}
		else
		{
			studyexpmax = mw.GameSavesData.Statistics[(gint)"stat_single_profit_exp"];
			studymoneymax = mw.GameSavesData.Statistics[(gint)"stat_single_profit_money"];
		}
		await Dispatcher.InvokeAsync(() => pb_r_genRank.Value = 20.0);
		if (useranking)
		{
			Leaderboard? leaderboard = await SteamUserStats.FindOrCreateLeaderboardAsync("stat_single_profit_exp", LeaderboardSort.Descending, LeaderboardDisplay.Numeric);
			LeaderboardUpdate? leaderboardUpdate2 = null;
			if (leaderboard.HasValue)
			{
				leaderboardUpdate2 = await leaderboard.Value.ReplaceScore(studyexpmax);
			}
			double num2 = ((double?)leaderboard?.EntryCount) ?? 1.0;
			int num3;
			if (!leaderboardUpdate2.HasValue)
			{
				num3 = 0;
			}
			else
			{
				leaderboardUpdate2.GetValueOrDefault();
				num3 = 1;
			}
			if (num3 != 0)
			{
				studyexpmaxrank = 1.0 - (double)(leaderboardUpdate2.Value.NewGlobalRank - 1) / num2;
			}
			else
			{
				studyexpmaxrank = 0.0;
			}
			leaderboard = await SteamUserStats.FindOrCreateLeaderboardAsync("stat_single_profit_money", LeaderboardSort.Descending, LeaderboardDisplay.Numeric);
			leaderboardUpdate2 = null;
			if (leaderboard.HasValue)
			{
				leaderboardUpdate2 = await leaderboard.Value.ReplaceScore(studymoneymax);
			}
			num2 = ((double?)leaderboard?.EntryCount) ?? 1.0;
			int num4;
			if (!leaderboardUpdate2.HasValue)
			{
				num4 = 0;
			}
			else
			{
				leaderboardUpdate2.GetValueOrDefault();
				num4 = 1;
			}
			if (num4 != 0)
			{
				studymoneymaxrank = 1.0 - (double)(leaderboardUpdate2.Value.NewGlobalRank - 1) / num2;
			}
			else
			{
				studymoneymaxrank = 0.0;
			}
		}
		string studyexptext;
		int studyexp_i;
		if (studyexpmaxrank < 0.25)
		{
			studyexptext = "\"" + "在你这个年纪,你怎么睡得着觉的?".Translate() + "\"";
			studyexp_i = 5;
		}
		else if (studyexpmaxrank < 0.4)
		{
			studyexptext = "\"" + "孩子学习老不好，多半是废了，快来试试思维驰学习机".Translate() + "\"";
			studyexp_i = 4;
		}
		else if (studyexpmaxrank < 0.55)
		{
			studyexptext = "\"" + "孩子学习老不好，多半是废了，快来试试思维驰学习机".Translate() + "\"";
			studyexp_i = 3;
		}
		else if (studyexpmaxrank < 0.75)
		{
			studyexptext = "\"" + "学而不思则罔，思而不学则die".Translate() + "\"";
			studyexp_i = 2;
		}
		else
		{
			studyexptext = "\"" + "看我量子速读法!".Translate() + "\"";
			studyexp_i = 1;
		}
		string workmoneytext;
		int workmoney_i;
		if (studymoneymaxrank < 0.25)
		{
			workmoneytext = "\"" + "钱钱乃身外之物".Translate() + "\"";
			workmoney_i = 4;
		}
		else if (studymoneymaxrank < 0.5)
		{
			workmoneytext = "\"" + "风声雨声读书声声声入耳，日结月结次次结钱钱入账".Translate() + "\"";
			workmoney_i = 3;
		}
		else if (studymoneymaxrank < 0.75)
		{
			workmoneytext = "\"" + "有钱能使磨推鬼".Translate() + "\"";
			workmoney_i = 2;
		}
		else
		{
			workmoneytext = "\"" + "可是，我真的很需要那些钱钱!".Translate() + "\"";
			workmoney_i = 1;
		}
		await Dispatcher.InvokeAsync(() => pb_r_genRank.Value = 40.0);
		int worktime = mw.GameSavesData.Statistics[(gint)"stat_work_time"];
		double worktimeph = (double)worktime / (double)timelength;
		double worktimephrank = 0.0;
		if (useranking)
		{
			Leaderboard? leaderboard = await SteamUserStats.FindOrCreateLeaderboardAsync("stat_work_time_ph", LeaderboardSort.Descending, LeaderboardDisplay.Numeric);
			LeaderboardUpdate? leaderboardUpdate3 = null;
			if (leaderboard.HasValue)
			{
				leaderboardUpdate3 = await leaderboard.Value.ReplaceScore((int)(worktimeph * 10000.0));
			}
			double num5 = ((double?)leaderboard?.EntryCount) ?? 1.0;
			int num6;
			if (!leaderboardUpdate3.HasValue)
			{
				num6 = 0;
			}
			else
			{
				leaderboardUpdate3.GetValueOrDefault();
				num6 = 1;
			}
			if (num6 != 0)
			{
				worktimephrank = 1.0 - (double)(leaderboardUpdate3.Value.NewGlobalRank - 1) / num5;
			}
			else
			{
				worktimephrank = 0.0;
			}
		}
		string worktimephtext;
		int worktime_i;
		if (worktimephrank < 0.25)
		{
			worktimephtext = "\"" + "干一天来歇一天, 能混一天是一天".Translate() + "\"";
			worktime_i = 1;
		}
		else if (worktimephrank < 0.35)
		{
			worktimephtext = "\"" + "早8晚5，快乐回家".Translate() + "\"";
			worktime_i = 2;
		}
		else if (worktimephrank < 0.45)
		{
			worktimephtext = "\"" + "早8晚5，快乐回家".Translate() + "\"";
			worktime_i = 3;
		}
		else if (worktimephrank < 0.55)
		{
			worktimephtext = "\"" + "早8晚5，快乐回家".Translate() + "\"";
			worktime_i = 4;
		}
		else if (worktimephrank < 0.75)
		{
			worktimephtext = "\"" + "加班没有加班费不是基本常识吗?".Translate() + "\"";
			worktime_i = 5;
		}
		else
		{
			worktimephtext = "\"" + "老板! 路灯已经准备好了!".Translate() + "\"";
			worktime_i = 6;
		}
		int betterbuytimes = mw.GameSavesData.Statistics[(gint)"stat_buytimes"];
		int betterbuycount = (int)mw.GameSavesData.Statistics[(gdbe)"stat_betterbuy"];
		Food mostfood = new Food
		{
			Name = "None"
		};
		foreach (KeyValuePair<string, SetObject> item in from x in mw.GameSavesData.Statistics.Data
			where x.Key.StartsWith("buy_")
			orderby (int)x.Value descending
			select x)
		{
			string fn = item.Key.Substring(4);
			Food food = mw.Foods.FirstOrDefault((Food x) => x.Name == fn);
			if (food != null)
			{
				mostfood = food;
				break;
			}
		}
		string foodtext = "啥也没吃,{0}都饿坏了".Translate(petname);
		switch (mostfood.Type)
		{
		case Food.FoodType.Meal:
			foodtext = "\"" + "人是铁饭是钢, 四菜一汤吃得香".Translate() + "\"";
			break;
		case Food.FoodType.Drug:
			foodtext = "\"" + "自动购买又忘开了吧?".Translate() + "\"";
			break;
		case Food.FoodType.Drink:
			foodtext = "\"" + "多喝热水".Translate() + "\"";
			break;
		case Food.FoodType.Functional:
			foodtext = "\"" + "不是正餐买不起, 而是功能性更有性价比".Translate() + "\"";
			break;
		case Food.FoodType.Snack:
			foodtext = "\"" + "多吃零食有益心理健康".Translate() + "\"";
			break;
		case Food.FoodType.Gift:
			foodtext = "\"" + "公若不弃，{0}愿拜为义父!".Translate(petname) + "\"";
			break;
		}
		await Dispatcher.InvokeAsync(() => pb_r_genRank.Value = 60.0);
		int autobuytimes = mw.GameSavesData.Statistics[(gint)"stat_autobuy"];
		double autobuytimesph = (double)autobuytimes / (double)betterbuytimes;
		double autobuytimesphrank = 0.0;
		if (useranking)
		{
			Leaderboard? leaderboard = await SteamUserStats.FindOrCreateLeaderboardAsync("stat_autobuy_ph", LeaderboardSort.Descending, LeaderboardDisplay.Numeric);
			LeaderboardUpdate? leaderboardUpdate4 = null;
			if (leaderboard.HasValue)
			{
				leaderboardUpdate4 = await leaderboard.Value.ReplaceScore((int)(autobuytimesph * 10000.0));
			}
			double num7 = ((double?)leaderboard?.EntryCount) ?? 1.0;
			int num8;
			if (!leaderboardUpdate4.HasValue)
			{
				num8 = 0;
			}
			else
			{
				leaderboardUpdate4.GetValueOrDefault();
				num8 = 1;
			}
			if (num8 != 0)
			{
				autobuytimesphrank = 1.0 - (double)(leaderboardUpdate4.Value.NewGlobalRank - 1) / num7;
			}
			else
			{
				autobuytimesphrank = 0.0;
			}
		}
		string autobuytext;
		int autobuy_i;
		if (autobuytimesph < 0.25)
		{
			autobuytext = "\"" + "主人, 是担心我乱买东西嘛".Translate() + "\"";
			autobuy_i = 4;
		}
		else if (autobuytimesph < 0.5)
		{
			autobuytext = "\"" + "自己赚的钱自己花".Translate() + "\"";
			autobuy_i = 3;
		}
		else if (autobuytimesph < 0.75)
		{
			autobuytext = "\"" + "不要小看我的情报网! 你自动购买礼物没关,对不对?".Translate() + "\"";
			autobuy_i = 2;
		}
		else
		{
			autobuytext = "\"" + "诚招保姆,工资面议".Translate() + "\"";
			autobuy_i = 1;
		}
		await Dispatcher.InvokeAsync(() => pb_r_genRank.Value = 70.0);
		List<CoreMOD> list = mw.CoreMODs.FindAll((CoreMOD x) => x.Path.FullName.Contains("workshop"));
		int modworkshop = list.Count;
		int modon = list.FindAll((CoreMOD x) => x.IsOnMOD(mw)).Count;
		double modworkshoprank = 0.0;
		if (useranking)
		{
			Leaderboard? leaderboard = await SteamUserStats.FindOrCreateLeaderboardAsync("workshop", LeaderboardSort.Descending, LeaderboardDisplay.Numeric);
			LeaderboardUpdate? leaderboardUpdate5 = null;
			if (leaderboard.HasValue)
			{
				leaderboardUpdate5 = await leaderboard.Value.ReplaceScore(modworkshop);
			}
			double num9 = ((double?)leaderboard?.EntryCount) ?? 1.0;
			int num10;
			if (!leaderboardUpdate5.HasValue)
			{
				num10 = 0;
			}
			else
			{
				leaderboardUpdate5.GetValueOrDefault();
				num10 = 1;
			}
			if (num10 != 0)
			{
				modworkshoprank = 1.0 - (double)(leaderboardUpdate5.Value.NewGlobalRank - 1) / num9;
			}
			else
			{
				modworkshoprank = 0.0;
			}
		}
		string modworkshoptext;
		int modworkshop_i;
		if (modworkshop == 0)
		{
			modworkshoptext = "\"" + "桌宠的steam创意工坊里有许多的mod喵, 主人快去试试吧".Translate() + "\"";
			modworkshop_i = 3;
		}
		else if (modworkshoprank < 0.3)
		{
			modworkshoptext = "\"" + "主人还可以再去创意工坊体验更多MOD喵".Translate() + "\"";
			modworkshop_i = 3;
		}
		else if (modworkshoprank < 0.7)
		{
			modworkshoptext = "\"" + "创意工坊又更新了很多有趣的mod喵, 主人要不要去看看?".Translate() + "\"";
			modworkshop_i = 2;
		}
		else
		{
			modworkshoptext = "\"" + "主人已经是mod大师了喵,要不要试试mod制作器,给我做mod喵!".Translate() + "\"";
			modworkshop_i = 1;
		}
		await Dispatcher.InvokeAsync(() => pb_r_genRank.Value = 80.0);
		int num11 = (int)mw.GameSavesData.GameSave.Likability;
		string liketext = "";
		while (num11 > 100)
		{
			num11 -= 100;
			liketext += "\uee0e";
		}
		while (num11 > 50)
		{
			num11 -= 50;
			liketext += "\uee0f";
		}
		if (liketext.Length == 0)
		{
			liketext = "\ueeca";
		}
		double likerank = 0.0;
		if (useranking)
		{
			Leaderboard? leaderboard = await SteamUserStats.FindOrCreateLeaderboardAsync("stat_likability", LeaderboardSort.Descending, LeaderboardDisplay.Numeric);
			LeaderboardUpdate? leaderboardUpdate6 = null;
			if (leaderboard.HasValue)
			{
				leaderboardUpdate6 = await leaderboard.Value.ReplaceScore((int)mw.GameSavesData.GameSave.Likability);
			}
			double num12 = ((double?)leaderboard?.EntryCount) ?? 1.0;
			int num13;
			if (!leaderboardUpdate6.HasValue)
			{
				num13 = 0;
			}
			else
			{
				leaderboardUpdate6.GetValueOrDefault();
				num13 = 1;
			}
			if (num13 != 0)
			{
				likerank = 1.0 - (double)(leaderboardUpdate6.Value.NewGlobalRank - 1) / num12;
			}
			else
			{
				likerank = 0.0;
			}
		}
		await Dispatcher.InvokeAsync(() => pb_r_genRank.Value = 88.0);
		await Dispatcher.InvokeAsync(() =>
		{
			r_r_startday.Text = mw.GameSavesData[(gdat)"birthday"].ToLongDateString();
			r_r_startlength.Text = startdatelength.ToString("f1");
			r_r_length_h.Text = timelength_h.ToString("f1");
			r_r_length_p.Text = startlengthrank.ToString("p1");
			r_r_lenghranktext.Text = startlengthranktext;
			r_r_lengthph.Text = timelengthph.ToString("f1");
			r_r_lengthphtext.Text = timelengthphtext;
			r_r_lenghtext.Text = timelengthtext;
			r_i_timelength.Source = new BitmapImage(new Uri($"pack://application:,,,/Res/img/r_timelength_{timelength_i}.png"));
			r_r_level.Text = mw.GameSavesData.GameSave.Level.ToString();
			r_r_exp.Text = mw.GameSavesData.GameSave.TotalExpGained().ToString("f0");
			r_r_studytime.Text = (mw.GameSavesData.Statistics[(gint)"stat_study_time"] / 60).ToString();
			r_r_studytext.Text = studytext;
			r_i_exp.Source = new BitmapImage(new Uri($"pack://application:,,,/Res/img/r_level_{study_i}.png"));
			r_r_studyexpmax.Text = studyexpmax.ToString();
			r_r_studyexpmaxrank.Text = studyexpmaxrank.ToString("p1");
			r_r_studyexptext.Text = studyexptext;
			r_i_singleexp.Source = new BitmapImage(new Uri($"pack://application:,,,/Res/img/r_singleexp_{studyexp_i}.png"));
			r_r_worktime.Text = (worktime / 60).ToString();
			r_r_worktimeps.Text = worktimeph.ToString("p1");
			r_r_worktimepsrank.Text = worktimephrank.ToString("p1");
			r_r_worktext.Text = worktimephtext;
			r_i_money.Source = new BitmapImage(new Uri($"pack://application:,,,/Res/img/r_worktime_{worktime_i}.png"));
			r_r_workmoneymax.Text = studymoneymax.ToString();
			r_r_workmoneyrank.Text = studymoneymaxrank.ToString("p1");
			r_r_workmoneytext.Text = workmoneytext;
			r_i_singlemoney.Source = new BitmapImage(new Uri($"pack://application:,,,/Res/img/r_singlemoney_{workmoney_i}.png"));
			r_r_username.Text = username;
			Run run = r_r_petname;
			Run run2 = r_r_petname_2;
			Run run3 = r_r_petname_3;
			string text = (r_r_petname_4.Text = petname);
			string text3 = (run3.Text = text);
			string text5 = (run2.Text = text3);
			run.Text = text5;
			r_r_now.Text = DateTime.Now.ToShortDateString();
			r_r_betterbuytimes.Text = betterbuytimes.ToString();
			r_r_betterbuycount.Text = betterbuycount.ToString();
			r_r_betterbuymosttype.Text = mostfood.Type.ToString().Translate();
			r_r_betterbuymostitem.Text = mostfood.TranslateName;
			r_r_betterbuymosttext.Text = foodtext;
			r_i_mostfood.Source = new BitmapImage(new Uri($"pack://application:,,,/Res/img/r_mostfood_{mostfood.Type}.png"));
			r_r_autobuy.Text = autobuytimes.ToString();
			r_r_autobuypres.Text = autobuytimesph.ToString("p1");
			r_r_autobuyrank.Text = autobuytimesphrank.ToString("p1");
			r_r_autobuytext.Text = autobuytext;
			r_i_autobuy.Source = new BitmapImage(new Uri($"pack://application:,,,/Res/img/r_autobuy_{autobuy_i}.png"));
			r_r_modcount.Text = modworkshop.ToString();
			r_r_modenablecount.Text = modon.ToString();
			r_r_modcountrank.Text = modworkshoprank.ToString("p1");
			r_r_modcounttext.Text = modworkshoptext;
			r_i_mod.Source = new BitmapImage(new Uri($"pack://application:,,,/Res/img/r_mod_{modworkshop_i}.png"));
			r_r_sleeplength.Text = ((double)mw.GameSavesData.Statistics[(gint)"stat_sleep_time"] / 3600.0).ToString("f1");
			r_r_movelength.Text = px_tocm(mw.GameSavesData.Statistics[(gi64)"stat_move_length"], out string cm);
			r_r_movelengthcm.Text = cm;
			r_r_saycount.Text = mw.GameSavesData.Statistics[(gint)"stat_say_times"].ToString();
			r_r_musiccount.Text = mw.GameSavesData.Statistics[(gint)"stat_music"].ToString();
			r_r_touchtotal.Text = (mw.GameSavesData.Statistics[(gint)"stat_touch_body"] + mw.GameSavesData.Statistics[(gint)"stat_touch_head"]).ToString();
			if (mw.GameSavesData.GameSave.Likability > 100.0)
			{
				r_i_like.Visibility = Visibility.Visible;
			}
			else
			{
				r_i_like.Visibility = Visibility.Collapsed;
			}
			r_r_opencount.Text = mw.GameSavesData.Statistics[(gint)"stat_open_times"].ToString();
			r_r_bettercount.Text = mw.GameSavesData.Statistics[(gint)"stat_100_all"].ToString();
			r_r_likecount.Text = liketext;
			r_r_likecountrank.Text = likerank.ToString("p1");
			r_viewbox.Visibility = Visibility.Visible;
			btn_r_genRank.IsEnabled = true;
			btn_r_save.IsEnabled = true;
			pb_r_genRank.Visibility = Visibility.Collapsed;
			Width = 800.0;
			Height = 800.0;
		});
	}

	public static string px_tocm(long px)
	{
		string cm;
		return px_tocm(px, out cm) + cm;
	}

	public static string px_tocm(long px, out string cm)
	{
		if (px < 37795)
		{
			cm = "px";
			return px.ToString();
		}
		if (px < 3779527)
		{
			cm = "cm";
			return ((double)px * 2.54 / 96.0).ToString("f1");
		}
		if (px < 377952755)
		{
			cm = "m";
			return ((double)px * 2.54 / 9600.0).ToString("f1");
		}
		cm = "km";
		return ((double)px * 2.54 / 9600000.0).ToString("f1");
	}

	private async void MainTab_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (MainTab.SelectedIndex != 2 || load2)
		{
			return;
		}
		PetLoader petLoader = mw.Pets.Find((PetLoader x) => x.Name == mw.Set.PetGraph);
		if (petLoader == null)
		{
			petLoader = mw.Pets[0];
		}
		string text = petLoader.PetName.Translate();
		bdpetlist = (from x in mw.Pets.FindAll((PetLoader x) => x.Config.Data.FindLine("bday") != null)
			select (x.PetName.Translate(), x: x)).ToList();
		if (bdpetlist.Count == 0)
		{
			tab_bday.IsEnabled = false;
			return;
		}
		int sidx = 0;
		for (int num = 0; num < bdpetlist.Count; num++)
		{
			if (bdpetlist[num].name == text)
			{
				if (petLoader == bdpetlist[num].loader)
				{
					sidx = num;
					bdpetlist[num] = (mw.GameSavesData.GameSave.Name, bdpetlist[num].loader);
				}
				else
				{
					bdpetlist[num] = (mw.GameSavesData.GameSave.Name + "(" + bdpetlist[num].loader.Name.Translate() + ")", bdpetlist[num].loader);
				}
			}
		}
		cb_birthday.ItemsSource = bdpetlist.Select(((string name, PetLoader loader) x) => x.name);
		lb_b_datetime.Content = "Shot on VPet - " + DateTime.Now.ToShortDateString();
		if (mw.IsSteamUser)
		{
			Steamworks.Data.Image? img = await SteamFriends.GetLargeAvatarAsync(SteamClient.SteamId);
			img_b_head.Source = winMutiPlayer.ConvertToImageSource(img);
		}
		cb_birthday.SelectedIndex = sidx;
		BDay_Load();
		Width = 800.0;
		Height = 675.0;
		load2 = true;
	}

	public void BDay_Load()
	{
		(string, PetLoader) tuple = bdpetlist[cb_birthday.SelectedIndex];
		img_b_background.Source = mw.ImageSources.FindImage("bday_" + tuple.Item2.Name);
		tb_bdiy.Text = "{0} 祝 {1} 生日快乐!".Translate(tuple.Item1, mw.GameSavesData.GameSave.HostName);
		ILine line = tuple.Item2.Config.Data.FindLine("bday");
		img_b_head.Width = line[(gdbe)"w"];
		img_b_head.Margin = new Thickness(line[(gdbe)"x"], line[(gdbe)"y"], 0.0, 0.0);
		lb_b_datetime.VerticalAlignment = Enum.Parse<VerticalAlignment>(line[(gstr)"va"], ignoreCase: true);
		lb_b_datetime.HorizontalAlignment = Enum.Parse<HorizontalAlignment>(line[(gstr)"ha"], ignoreCase: true);
		b_b_text.Background = new SolidColorBrush(Function.HEXToColor("#" + line[(gstr)"tb"]));
		tb_b_text.Foreground = new SolidColorBrush(Function.HEXToColor("#" + line[(gstr)"tf"]));
		vb_b_text.Margin = new Thickness(line[(gdbe)"tleft"], line[(gdbe)"ttop"], line[(gdbe)"tright"], line[(gdbe)"tbottom"]);
	}

	private void cb_birthday_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (load2)
		{
			BDay_Load();
		}
	}

	private void btn_b_headimage_Click(object sender, RoutedEventArgs e)
	{
		OpenFileDialog openFileDialog = new OpenFileDialog
		{
			Filter = "Image File|*.png;*.jpg;*.jpeg;",
			Title = "选择头像图片".Translate()
		};
		if (openFileDialog.ShowDialog() == true)
		{
			img_b_head.Source = new BitmapImage(new Uri(openFileDialog.FileName));
		}
	}

	private void btn_b_save_Click(object sender, RoutedEventArgs e)
	{
		if (!load2)
		{
			return;
		}
		SaveFileDialog saveFileDialog = new SaveFileDialog
		{
			FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "VPet_BDay.png"),
			Filter = "PNG Image File|*.png"
		};
		if (saveFileDialog.ShowDialog() != true)
		{
			return;
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap((int)b_Output.ActualWidth, (int)b_Output.ActualHeight, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(b_Output);
		string fileName = saveFileDialog.FileName;
		using MemoryStream memoryStream = new MemoryStream();
		PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
		pngBitmapEncoder.Frames.Add(BitmapFrame.Create(renderTargetBitmap));
		pngBitmapEncoder.Save(memoryStream);
		File.WriteAllBytes(fileName, memoryStream.ToArray());
		if (mw.IsSteamUser && cb_AgreeUpload.IsChecked == true)
		{
			SteamScreenshots.AddScreenshot(fileName, null, renderTargetBitmap.PixelWidth, renderTargetBitmap.PixelHeight);
		}
		Process.Start(new ProcessStartInfo
		{
			FileName = fileName,
			UseShellExecute = true
		});
	}

	private void dtp_bdiy_SelectedDateTimeChanged(object sender, SelectedValueChangedRoutedEventArgs<DateTime?> e)
	{
		if (load2)
		{
			lb_b_datetime.Content = "Shot on VPet - " + dtp_bdiy.SelectedDateTime?.ToShortDateString();
		}
	}

	private void Load_Log()
	{
		string text = "";
		if (mw.Set.DeBug)
		{
			text = string.Join('\n', mw.ActivityLogs.Select((ActivityLog x) => x.ToString(mw.Main)).ToList());
		}
		else
		{
			text = string.Join('\n', (from x in mw.ActivityLogs
				where !x.IsDebug
				select x.ToString(mw.Main)).ToList());
		}
		Dispatcher.Invoke(() =>
		{
			tb_log.Text = text;
		});
		mw.ActivityLogs.CollectionChanged += ActivityLogs_CollectionChanged;
	}

	private void ActivityLogs_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs? e)
	{
		Dispatcher.Invoke(() =>
		{
			if (e != null && e.NewItems != null)
			{
				foreach (ActivityLog newItem in e.NewItems)
				{
					if (mw.Set.DeBug || !newItem.IsDebug)
					{
						tb_log.AppendText("\n" + newItem.ToString(mw.Main));
					}
				}
			}
		});
	}
}
