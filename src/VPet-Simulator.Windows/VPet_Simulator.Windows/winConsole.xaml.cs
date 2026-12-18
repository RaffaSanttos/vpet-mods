using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using LinePutScript;
using LinePutScript.Localization.WPF;
using VPet_Simulator.Core;

namespace VPet_Simulator.Windows;

public partial class winConsole : Window, IComponentConnector
{
	private sealed class WorkShopSessionExport
	{
		public long Sid { get; init; }

		public DateTime UploadDate { get; init; }

		public long WorkshopID { get; init; }

		public long SteamID { get; init; }

		public long FileHash { get; init; }

		public int Version { get; set; }
	}

	private MainWindow mw;

	private System.Timers.Timer DestanceTimer = new System.Timers.Timer
	{
		AutoReset = true,
		Interval = 100.0
	};

	private List<Tuple<string, IGameSave.ModeType>> playlist = new List<Tuple<string, IGameSave.ModeType>>();

	public winConsole(MainWindow mw)
	{
		mw.Windows.Add(this);
		InitializeComponent();
		Title = "桌宠管理开发控制台".Translate() + " " + mw.PrefixSave;
		this.mw = mw;
		foreach (KeyValuePair<string, Dictionary<GraphInfo.AnimatType, List<IGraph>>> graphs in mw.Core.Graph.GraphsList)
		{
			foreach (GraphInfo.AnimatType key in graphs.Value.Keys)
			{
				string newItem = graphs.Key.ToString() + "++" + key;
				GraphListBox.Items.Add(newItem);
				GraphListPlayerBox.Items.Add(newItem);
			}
		}
		if (mw.Core.Graph.GraphsName.TryGetValue(GraphInfo.GraphType.Say, out HashSet<string> value))
		{
			foreach (string item in value)
			{
				CombSay.Items.Add(item);
			}
		}
		DestanceTimer.Elapsed += DestanceTimer_Elapsed;
	}

	private void DestanceTimer_Elapsed(object? sender, ElapsedEventArgs e)
	{
		Dispatcher.Invoke(() =>
		{
			RLeft.Text = mw.Core.Controller.GetWindowsDistanceLeft().ToString("f2");
			RRight.Text = mw.Core.Controller.GetWindowsDistanceRight().ToString("f2");
			RTop.Text = mw.Core.Controller.GetWindowsDistanceUp().ToString("f2");
			RDown.Text = mw.Core.Controller.GetWindowsDistanceDown().ToString("f2");
		});
	}

	public void DisplayLoop(IGraph graph)
	{
		mw.Main.Display(graph, () =>
		{
			DisplayLoop(graph);
		});
	}

	private void GraphListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		if (GraphListBox.SelectedItem != null)
		{
			List<string> list = Sub.Split((string)GraphListBox.SelectedItem, "++");
			IGraph graph = mw.Main.Core.Graph.FindGraph(list[0], (GraphInfo.AnimatType)Enum.Parse(typeof(GraphInfo.AnimatType), list[1]), (IGameSave.ModeType)ComboxMode.SelectedIndex);
			if (graph == null)
			{
				LabelNowPlay.Content = "未找到对应类型图像资源".Translate();
				return;
			}
			LabelNowPlay.Content = "当前正在播放".Translate() + ": " + GraphListBox.SelectedItem;
			DisplayLoop(graph);
		}
	}

	private void DisplayListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		if (DisplayListBox.SelectedItem != null)
		{
			LabelSuccess.Content = "当前正在运行".Translate() + ": " + (string)((ListBoxItem)DisplayListBox.SelectedItem).Content;
			mw.RunAction((string)((ListBoxItem)DisplayListBox.SelectedItem).Content);
		}
	}

	private void Say_Click(object sender, RoutedEventArgs e)
	{
		if (string.IsNullOrWhiteSpace(CombSay.Text))
		{
			mw.Main.SayRnd(SayTextBox.Text, force: true);
		}
		else
		{
			mw.Main.Say(SayTextBox.Text, CombSay.Text, force: true);
		}
	}

	private void SaySteam_Click(object sender, RoutedEventArgs e)
	{
		SayInfoWithStream sayinfosteam = new SayInfoWithStream();
		if (string.IsNullOrWhiteSpace(CombSay.Text))
		{
			mw.Main.SayRnd(sayinfosteam);
		}
		else
		{
			mw.Main.Say(sayinfosteam);
		}
		List<string> str = new List<string>();
		string text = SayTextBox.Text;
		Random rand = new Random();
		int num;
		for (int i = 0; i < text.Length; i += num)
		{
			num = rand.Next(3, 6);
			if (i + num > text.Length)
			{
				num = text.Length - i;
			}
			str.Add(text.Substring(i, num));
		}
		Task.Run(() =>
		{
			foreach (string item in str)
			{
				sayinfosteam.UpdateText(item);
				Thread.Sleep(rand.Next(30, 300));
			}
			sayinfosteam.FinishGenerate();
		});
	}

	private void CheckBox_Checked(object sender, RoutedEventArgs e)
	{
		DestanceTimer.Start();
	}

	private void CheckBox_Unchecked(object sender, RoutedEventArgs e)
	{
		DestanceTimer.Stop();
	}

	private void GraphListPlayerBox_MouseDoubleClick(object sender, MouseButtonEventArgs? e)
	{
		playlist.Add(new Tuple<string, IGameSave.ModeType>((string)GraphListPlayerBox.SelectedItem, (IGameSave.ModeType)Enum.Parse(typeof(IGameSave.ModeType), (string)((ComboBoxItem)ComboxPlayMode.SelectedItem).Content)));
		GraphListWillPlayBox.Items.Add((string)GraphListPlayerBox.SelectedItem + "_" + (string)((ComboBoxItem)ComboxPlayMode.SelectedItem).Content);
	}

	private void Play_Click(object sender, RoutedEventArgs e)
	{
		DisplayList(new Queue<Tuple<string, IGameSave.ModeType>>(playlist));
	}

	public void DisplayList(Queue<Tuple<string, IGameSave.ModeType>> list)
	{
		if (list.Count == 0)
		{
			mw.Main.DisplayToNomal();
			return;
		}
		Tuple<string, IGameSave.ModeType> tuple = list.Dequeue();
		List<string> list2 = Sub.Split(tuple.Item1, "++");
		IGraph graph = mw.Main.Core.Graph.FindGraph(list2[0], (GraphInfo.AnimatType)Enum.Parse(typeof(GraphInfo.AnimatType), list2[1]), tuple.Item2);
		if (graph != null)
		{
			mw.Main.Display(graph, () =>
			{
				DisplayList(list);
			});
		}
		else
		{
			DisplayList(list);
		}
	}

	private void GraphListWillPlayBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		playlist.RemoveAt(GraphListWillPlayBox.SelectedIndex);
		GraphListWillPlayBox.Items.RemoveAt(GraphListWillPlayBox.SelectedIndex);
	}

	private void PlayADD_Click(object sender, RoutedEventArgs e)
	{
		GraphListPlayerBox_MouseDoubleClick(sender, null);
	}

	private void Local_SelectAll_Click(object sender, MouseButtonEventArgs e)
	{
		LocalTextBox.SelectAll();
	}

	private void Output_No_Local(object sender, RoutedEventArgs e)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (string storeTranslation in LocalizeCore.StoreTranslationList)
		{
			stringBuilder.AppendLine(storeTranslation.Replace("\n", "\\n").Replace("\r", "\\r"));
		}
		LocalTextBox.Text = stringBuilder.ToString();
	}

	private void Button_MoveToLeft_Click(object sender, RoutedEventArgs e)
	{
		mw.Core.Graph.GraphConfig.Moves.Find((GraphHelper.Move x) => x.SpeedX < 0 && x.Checked(mw.MWController))?.Display(mw.Main);
	}

	private void Button_MoveToUp_Click(object sender, RoutedEventArgs e)
	{
		mw.Core.Graph.GraphConfig.Moves.Find((GraphHelper.Move x) => x.SpeedY < 0 && x.Checked(mw.MWController))?.Display(mw.Main);
	}

	private void Button_MoveToButton_Click(object sender, RoutedEventArgs e)
	{
		mw.Core.Graph.GraphConfig.Moves.Find((GraphHelper.Move x) => x.SpeedY > 0 && x.Checked(mw.MWController))?.Display(mw.Main);
	}

	private void Button_MoveToRight_Click(object sender, RoutedEventArgs e)
	{
		mw.Core.Graph.GraphConfig.Moves.Find((GraphHelper.Move x) => x.SpeedX > 0 && x.Checked(mw.MWController))?.Display(mw.Main);
	}

	private void Window_Closed(object sender, EventArgs e)
	{
		mw.Windows.Remove(this);
	}

	private void Output_Graph(object sender, RoutedEventArgs e)
	{
		StringBuilder stringBuilder = new StringBuilder();
		foreach (Dictionary<GraphInfo.AnimatType, List<IGraph>> value in mw.Core.Graph.GraphsList.Values)
		{
			foreach (List<IGraph> value2 in value.Values)
			{
				foreach (IGraph item in value2)
				{
					stringBuilder.AppendLine(item.GraphInfo.ToString());
					stringBuilder.AppendLine("path: " + item.Path);
					StringBuilder stringBuilder2 = stringBuilder;
					StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(30, 5, stringBuilder2);
					handler.AppendLiteral("PlayState:");
					handler.AppendFormatted(item.Control?.PlayState);
					handler.AppendLiteral(" ready:");
					handler.AppendFormatted(item.IsReady);
					handler.AppendLiteral(" loop:");
					handler.AppendFormatted(item.IsLoop);
					handler.AppendLiteral(" fail:");
					handler.AppendFormatted(item.IsFail);
					handler.AppendLiteral(" ");
					handler.AppendFormatted(item.FailMessage);
					stringBuilder2.AppendLine(ref handler);
				}
			}
		}
		LocalTextBox.Text = stringBuilder.ToString();
	}

	private async void Output_WorkShopSession(object sender, RoutedEventArgs e)
	{
		Button button = (Button)sender;
		button.IsEnabled = false;
		try
		{
			List<(DirectoryInfo Directory, ulong? WorkshopID, ulong? SteamID)> workshopMods = new List<(DirectoryInfo, ulong?, ulong?)>();
			foreach (Sub item3 in mw.Set["workshop"])
			{
				string[] infos = item3.GetInfos();
				ulong? item = ((infos.Length >= 1 && ulong.TryParse(infos[0], out var result)) ? new ulong?(result) : ((ulong?)null));
				ulong? item2 = ((infos.Length >= 2 && ulong.TryParse(infos[1], out var result2)) ? new ulong?(result2) : ((ulong?)null));
				workshopMods.Add((new DirectoryInfo(item3.Name), item, item2));
			}
			DateTime uploadDate = DateTime.Now;
			List<WorkShopSessionExport> value = await Task.Run(() =>
			{
				List<WorkShopSessionExport> list = new List<WorkShopSessionExport>();
				foreach (var item4 in workshopMods)
				{
					WorkshopMetadata workshopMetadata = WorkshopVerificationClient.ReadMetadata(item4.Directory, item4.WorkshopID, item4.SteamID);
					if (workshopMetadata.WorkshopId > 0 && workshopMetadata.SteamId > 0)
					{
						list.Add(new WorkShopSessionExport
						{
							Sid = 0L,
							UploadDate = uploadDate,
							WorkshopID = workshopMetadata.WorkshopId,
							SteamID = workshopMetadata.SteamId,
							FileHash = workshopMetadata.FileHash,
							Version = mw.version
						});
					}
				}
				return list;
			});
			LocalTextBox.Text = JsonSerializer.Serialize(value, new JsonSerializerOptions
			{
				WriteIndented = true
			});
		}
		catch (Exception ex)
		{
			MessageBox.Show("导出创意工坊会话失败：{0}".Translate(ex.Message), "导出失败".Translate(), MessageBoxButton.OK, MessageBoxImage.Hand);
		}
		finally
		{
			button.IsEnabled = true;
		}
	}
}
