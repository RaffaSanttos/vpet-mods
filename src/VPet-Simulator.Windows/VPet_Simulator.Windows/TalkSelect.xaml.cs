using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using LinePutScript;
using LinePutScript.Localization.WPF;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows;

public partial class TalkSelect : UserControl, IComponentConnector
{
	private List<SelectText> textList = new List<SelectText>();

	private HashSet<string> textSaid = new HashSet<string>();

	public DateTime RelsTime;

	private DateTime lastAddTime;

	private MainWindow mw;

	public TalkSelect(MainWindow mw)
	{
		InitializeComponent();
		this.mw = mw;
		mw.Main.ToolBar.EventShow += RelsSelect;
		RelsSelect();
	}

	public void RelsSelect()
	{
		if (RelsTime < DateTime.Now)
		{
			RelsTime = DateTime.Now.AddMinutes(10.0);
			lastAddTime = DateTime.Now;
			textList.Clear();
			textSaid.Clear();
			List<SelectText> list = mw.SelectTexts.ToList();
			while (list.Count > 0 && textList.Count < 5)
			{
				int index = Function.Rnd.Next(list.Count);
				SelectText select = list[index];
				list.RemoveAt(index);
				if (textList.Find((SelectText x) => x.Choose == select.Choose) == null && select.CheckState(mw.Main))
				{
					textList.Add(select);
				}
			}
		}
		if (textList.Count > 0)
		{
			tbTalk.Items.Clear();
			foreach (SelectText text in textList)
			{
				if (text.Choose != null && !textSaid.Contains(text.Choose))
				{
					tbTalk.Items.Add(text.TranslateChoose);
				}
			}
			btn_Send.IsEnabled = true;
		}
		else
		{
			tbTalk.Items.Clear();
			tbTalk.Items.Add("没有可以说的话".Translate());
			btn_Send.IsEnabled = false;
		}
		double totalMinutes = (RelsTime - DateTime.Now).TotalMinutes;
		double totalMinutes2 = (RelsTime - lastAddTime).TotalMinutes;
		double val = 1.0 - totalMinutes / totalMinutes2;
		val = Math.Min(1.0, Math.Max(0.0, val));
		PrograssUsed.Value = val;
		PrograssUsed.ToolTip = "下次刷新剩余时间: {0:f1}分钟".Translate(totalMinutes);
	}

	private void btn_Send_Click(object sender, RoutedEventArgs e)
	{
		if (tbTalk.SelectedIndex == -1 || tbTalk.Text == "没有可以说的话".Translate() || textList.Count == 0)
		{
			return;
		}
		mw.Main.ToolBar.Visibility = Visibility.Collapsed;
		SelectText say = textList[tbTalk.SelectedIndex];
		textList.RemoveAt(tbTalk.SelectedIndex);
		if (say.TranslateChoose != null)
		{
			mw.ActivityLogs.Add(new ActivityLog("hostsay", say.TranslateChoose));
		}
		if (say.Exp != 0)
		{
			if (say.Exp > 0)
			{
				mw.GameSavesData.Statistics[(gint)"stat_say_exp_p"]++;
			}
			else
			{
				mw.GameSavesData.Statistics[(gint)"stat_say_exp_d"]++;
			}
		}
		if (say.Likability != 0.0)
		{
			if (say.Likability > 0.0)
			{
				mw.GameSavesData.Statistics[(gint)"stat_say_like_p"]++;
			}
			else
			{
				mw.GameSavesData.Statistics[(gint)"stat_say_like_d"]++;
			}
		}
		if (say.Money != 0.0)
		{
			if (say.Money > 0.0)
			{
				mw.GameSavesData.Statistics[(gint)"stat_say_money_p"]++;
			}
			else
			{
				mw.GameSavesData.Statistics[(gint)"stat_say_money_d"]++;
			}
		}
		mw.Main.Core.Save.EatFood(say);
		mw.Main.Core.Save.Money += say.Money;
		if (say.Choose != null)
		{
			textSaid.Add(say.Choose);
		}
		RelsTime = RelsTime.AddMinutes(5.0);
		lastAddTime = DateTime.Now;
		mw.Main.SayRnd(say.TranslateTextConvert(mw.Main), force: false, say.FoodToDescription());
		if (say.ToTags.Count > 0)
		{
			List<SelectText> list = mw.SelectTexts.FindAll((SelectText x) => x.ContainsTag(say.ToTags)).ToList();
			while (list.Count > 0)
			{
				int index = Function.Rnd.Next(list.Count);
				SelectText select = list[index];
				list.RemoveAt(index);
				if (select.Choose != null && textList.Find((SelectText x) => x.Choose == select.Choose) == null && !textSaid.Contains(select.Choose) && select.CheckState(mw.Main))
				{
					textList.Add(select);
					break;
				}
			}
		}
		RelsSelect();
	}
}
