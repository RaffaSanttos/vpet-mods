using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Web;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using LinePutScript.Localization.WPF;
using Panuon.WPF.UI;
using Steamworks;
using VPet_Simulator.Core;

namespace VPet_Simulator.Windows;

public partial class winReport : WindowX, IComponentConnector
{
	private MainWindow mw;

	private string save;

	public bool IsUniformSizeChanged => false;

	public bool StoreSize => false;

	public winReport(MainWindow mainw, string? errmsg = null)
	{
		mainw.Windows.Add(this);
		InitializeComponent();
		mw = mainw;
		Title = "反馈中心".Translate() + " " + mw.PrefixSave;
		save = mw.Core?.Save?.ToLine().ToString() + mw.Set;
		if (errmsg != null)
		{
			tType.SelectedIndex = 0;
			tContent.Text = errmsg;
			tContent.IsReadOnly = true;
		}
		if (!mw.IsSteamUser)
		{
			MessageBoxX.Show("您不是Steam用户，无法使用反馈中心\n欢迎加入虚拟主播模拟器群430081239反馈问题".Translate(), "非Steam用户无法使用反馈中心".Translate(), MessageBoxButton.OK, MessageBoxIcon.Info);
			btn_Report.IsEnabled = false;
		}
	}

	private void Timer_Elapsed(object sender, ElapsedEventArgs e)
	{
		throw new NotImplementedException();
	}

	private void tUpload_Click(object sender, RoutedEventArgs e)
	{
		if (tUpload.IsChecked == true)
		{
			save = mw.Core.Save.ToLine().ToString() + mw.Set.ToString();
		}
		else
		{
			save = "玩家取消上传存档".Translate();
		}
	}

	private void btn_upload(object sender, RoutedEventArgs e)
	{
		if (tDescription.Text == "" && tType.SelectedIndex != 0)
		{
			MessageBoxX.Show("问题详细描述是反馈具体问题\n例如如何触发这个报错,游戏有什么地方不合理等".Translate(), "请填写问题描述".Translate());
			return;
		}
		if (!mw.IsSteamUser)
		{
			MessageBoxX.Show("您不是Steam用户，无法使用反馈中心\n欢迎加入虚拟主播模拟器群430081239反馈问题".Translate(), "非Steam用户无法使用反馈中心".Translate(), MessageBoxButton.OK, MessageBoxIcon.Info);
			return;
		}
		MainGrid.IsEnabled = false;
		pgload.Value = 0.0;
		gridLoading.Visibility = Visibility.Visible;
		string _url = "https://report.exlb.net/VPET/Report";
		StringBuilder sb = new StringBuilder();
		sb.Append("action=error");
		sb.Append("&type=" + HttpUtility.UrlEncode(tType.Text));
		sb.Append("&description=" + HttpUtility.UrlEncode(tDescription.Text));
		sb.Append("&content=" + HttpUtility.UrlEncode(tContent.Text));
		sb.Append("&contact=" + HttpUtility.UrlEncode(tContact.Text));
		StringBuilder stringBuilder = sb;
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(9, 1, stringBuilder);
		handler.AppendLiteral("&steamid=");
		handler.AppendFormatted(SteamClient.SteamId.Value);
		stringBuilder2.Append(ref handler);
		stringBuilder = sb;
		StringBuilder stringBuilder3 = stringBuilder;
		handler = new StringBuilder.AppendInterpolatedStringHandler(20, 2, stringBuilder);
		handler.AppendLiteral("&ver=");
		handler.AppendFormatted(mw.version);
		handler.AppendLiteral("&repver=3&lang=");
		handler.AppendFormatted(LocalizeCore.CurrentCulture);
		stringBuilder3.Append(ref handler);
		sb.Append("&save=");
		sb.Append(HttpUtility.UrlEncode(save));
		Task.Run(async () =>
		{
			_ = 1;
			try
			{
				ShowTimeLoading();
				using HttpClient client = new HttpClient();
				client.Timeout = TimeSpan.FromSeconds(120L);
				byte[] bytes = Encoding.UTF8.GetBytes(sb.ToString());
				using ByteArrayContent content = new ByteArrayContent(bytes);
				content.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");
				string responseString = await (await client.PostAsync(_url, content)).Content.ReadAsStringAsync();
				Dispatcher.Invoke(() =>
				{
					gridLoading.Visibility = Visibility.Collapsed;
					if (responseString == "Report Error Success")
					{
						MessageBoxX.Show("您的反馈已提交成功,感谢您的反馈与提交\nVOS将会尽快处理您的反馈并做的更好".Translate(), "感谢您的反馈和提交".Translate());
						Close();
					}
					else if (responseString == "IP times Max")
					{
						mw.Set.DiagnosisDayEnable = false;
						MessageBoxX.Show("您今天的反馈次数已达上限,请明天再来反馈.\n或欢迎加入虚拟主播模拟器群430081239反馈问题".Translate(), "您今天的反馈次数已达上限".Translate(), MessageBoxButton.OK, MessageBoxIcon.Error);
					}
					else if (responseString.StartsWith("ReportMessage:"))
					{
						MessageBoxX.Show(responseString.Substring(14), "感谢您的反馈和提交".Translate());
						Close();
					}
					else
					{
						MessageBoxX.Show("反馈上传失败\n欢迎加入虚拟主播模拟器群430081239手动反馈问题\n服务器消息:".Translate() + responseString, "反馈提交失败,遇到错误".Translate(), MessageBoxButton.OK, MessageBoxIcon.Error);
					}
					MainGrid.IsEnabled = true;
				});
			}
			catch (Exception ex)
			{
				Exception ex2 = ex;
				Exception exp = ex2;
				Dispatcher.Invoke(() => MessageBoxX.Show("反馈上传失败,可能是网络或其他问题导致无法上传\n欢迎加入虚拟主播模拟器群430081239手动反馈问题\n".Translate() + exp.ToString(), "反馈提交失败,遇到错误".Translate(), MessageBoxButton.OK, MessageBoxIcon.Error));
			}
			Dispatcher.Invoke(() => MainGrid.IsEnabled = true);
		});
	}

	public void ShowTimeLoading()
	{
		Dispatcher.Invoke(() =>
		{
			if (gridLoading.Visibility == Visibility.Visible)
			{
				if (pgload.Value >= 117.0)
				{
					pgload.Value = 120.0;
				}
				else
				{
					pgload.Value += (double)Function.Rnd.Next(5, 15) * 0.1;
					Task.Run(() =>
					{
						Thread.Sleep(Function.Rnd.Next(500, 1500));
						ShowTimeLoading();
					});
				}
			}
		});
	}

	private void MainGrid_SizeChanged(object sender, SizeChangedEventArgs e)
	{
		Height = MainGrid.ActualHeight + 50.0;
	}

	private void tType_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (tType.SelectedIndex != 5)
		{
			return;
		}
		try
		{
			StringBuilder stringBuilder = new StringBuilder();
			foreach (string storeTranslation in LocalizeCore.StoreTranslationList)
			{
				stringBuilder.AppendLine(storeTranslation.Replace("\n", "\\n").Replace("\r", "\\r"));
			}
			tContent.Text = stringBuilder.ToString();
			if (string.IsNullOrEmpty(tContent.Text))
			{
				tContent.Text = "没有需要提交的翻译的内容".Translate();
			}
			tUpload.IsChecked = false;
		}
		catch
		{
		}
	}

	private void WindowX_Closed(object sender, EventArgs e)
	{
		mw.Windows.Remove(this);
	}
}
