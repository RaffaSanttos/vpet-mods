using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Packaging;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Navigation;
using VPet_Simulator.Core;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 聊天API接口/显示类
/// </summary>
/// <summary>
/// TalkBox
/// </summary>
public abstract partial class TalkBox : UserControl, ITalkAPI, IComponentConnector
{
	/// <summary>
	/// 插件主体
	/// </summary>
	protected MainPlugin MainPlugin;

	/// <summary>
	/// 该聊天接口名字
	/// </summary>
	public abstract string APIName { get; }

	public UIElement This => this;

	public TalkBox(MainPlugin mainPlugin)
	{
		string uriString = "/VPet-Simulator.Windows.Interface;component/talkbox.xaml";
		Uri uri = new Uri(uriString, UriKind.Relative);
		Stream stream = ((PackagePart)(typeof(Application)?.GetMethod("GetResourceOrContentPart", BindingFlags.Static | BindingFlags.NonPublic)?.Invoke(null, new object[1] { uri }))).GetStream();
		Uri baseUri = new Uri((Uri)typeof(BaseUriHelper).GetProperty("PackAppBaseUri", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null, null), uri);
		ParserContext parserContext = new ParserContext
		{
			BaseUri = baseUri
		};
		typeof(XamlReader).GetMethod("LoadBaml", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[4] { stream, parserContext, this, true });
		InitializeComponent();
		MainPlugin = mainPlugin;
	}

	/// <summary>
	/// 根据内容进行回应 (异步)
	/// </summary>
	/// <param name="text">内容</param>
	public abstract void Responded(string text);

	private void Send_Click(object sender, RoutedEventArgs e)
	{
		if (!string.IsNullOrEmpty(tbTalk.Text))
		{
			string cont = tbTalk.Text;
			tbTalk.Text = "";
			if (MainPlugin.MW.Main.ToolBar != null)
			{
				MainPlugin.MW.Main.ToolBar.Visibility = Visibility.Collapsed;
			}
			Task.Run(() =>
			{
				Responded(cont);
			});
		}
	}

	/// <summary>
	/// 显示思考动画
	/// </summary>
	public void DisplayThink()
	{
		if (!(MainPlugin.MW.Main.DisplayType.Name == "think"))
		{
			List<IGraph> list = MainPlugin.MW.Core.Graph.FindGraphs("think", GraphInfo.AnimatType.B_Loop, MainPlugin.MW.Core.Save.Mode);
			List<IGraph> list2 = MainPlugin.MW.Core.Graph.FindGraphs("think", GraphInfo.AnimatType.A_Start, MainPlugin.MW.Core.Save.Mode);
			if (list != null && list.Count > 0 && list2 != null && list2.Count > 0)
			{
				MainPlugin.MW.Main.Display("think", GraphInfo.AnimatType.A_Start, MainPlugin.MW.Main.DisplayBLoopingForce);
			}
		}
	}

	/// <summary>
	/// 显示思考结束并说话
	/// </summary>
	public void DisplayThinkToSayRnd(string text, string? desc = null)
	{
		List<IGraph> list = MainPlugin.MW.Core.Graph.FindGraphs("think", GraphInfo.AnimatType.C_End, MainPlugin.MW.Core.Save.Mode) ?? new List<IGraph>();
		Action action = () =>
		{
			MainPlugin.MW.Main.SayRnd(text, force: true, desc);
		};
		if (list.Count > 0)
		{
			MainPlugin.MW.Main.Display(list[Function.Rnd.Next(list.Count)], action);
		}
		else
		{
			action();
		}
	}

	/// <summary>
	/// 显示思考结束并说话 流式说话版本
	/// </summary>
	/// <param name="sayInfostream">说话信息</param>
	public void DisplayThinkToSayRnd(SayInfoWithStream sayInfostream)
	{
		List<IGraph> think = MainPlugin.MW.Core.Graph.FindGraphs("think", GraphInfo.AnimatType.C_End, MainPlugin.MW.Core.Save.Mode);
		sayInfostream.Force = true;
		List<IGraph> list = think;
		if (list != null && list.Count > 0)
		{
			Task.Run(() =>
			{
				while (!sayInfostream.IsFinishGen && Function.ComCheck(sayInfostream.CurrentText.ToString()) < 4 && sayInfostream.CurrentText.Length < 80)
				{
					Thread.Sleep(50);
				}
				int num = Function.ComCheck(sayInfostream.CurrentText.ToString());
				int length = sayInfostream.CurrentText.Length;
				MainPlugin.MW.Main.Display(think[Function.Rnd.Next(think.Count)], () =>
				{
					MainPlugin.MW.Main.SayRnd(sayInfostream);
				});
			});
		}
		else
		{
			MainPlugin.MW.Main.SayRnd(sayInfostream);
		}
	}

	/// <summary>
	/// 聊天设置
	/// </summary>
	public abstract void Setting();

	private void tbTalk_KeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key == Key.Return && e.KeyboardDevice.Modifiers.HasFlag(ModifierKeys.Control))
		{
			Send_Click(sender, e);
			e.Handled = true;
			MainPlugin.MW.Main.ToolBar.Visibility = Visibility.Collapsed;
		}
		else if (tbTalk.Text.Length > 0)
		{
			MainPlugin.MW.Main.ToolBar.CloseTimer.Stop();
		}
		else
		{
			MainPlugin.MW.Main.ToolBar.CloseTimer.Start();
		}
	}
}
