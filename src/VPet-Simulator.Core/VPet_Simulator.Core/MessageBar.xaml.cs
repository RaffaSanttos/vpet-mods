using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;

namespace VPet_Simulator.Core;

/// <summary>
/// MessageBar.xaml 的交互逻辑
/// </summary>
/// <summary>
/// MessageBar
/// </summary>
public partial class MessageBar : UserControl, IDisposable, IMassageBar, IComponentConnector
{
	private Main m;

	private List<char> outputtext = new List<char>();

	private StringBuilder outputtextsample = new StringBuilder();

	public System.Timers.Timer EndTimer = new System.Timers.Timer
	{
		Interval = 200.0
	};

	public System.Timers.Timer ShowTimer = new System.Timers.Timer
	{
		Interval = 150.0
	};

	public System.Timers.Timer CloseTimer = new System.Timers.Timer
	{
		Interval = 50.0
	};

	private int timeleft;

	private string? graphName;

	private SayInfoWithStream? oldsaystream;

	/// <summary>
	/// 流式传输用的阻断文字显示用的计时器
	/// </summary>
	private DateTime nextshow = DateTime.Now;

	private readonly object nextshowLock = new object();

	public Control This => this;

	/// <summary>
	/// 被关闭时事件
	/// </summary>
	public event Action? EndAction;

	public MessageBar(Main m)
	{
		InitializeComponent();
		EndTimer.Elapsed += EndTimer_Elapsed;
		ShowTimer.Elapsed += ShowTimer_Elapsed;
		CloseTimer.Elapsed += CloseTimer_Elapsed;
		this.m = m;
	}

	private void CloseTimer_Elapsed(object? sender, ElapsedEventArgs e)
	{
		bool shouldFireEnd = false;
		Dispatcher.Invoke(() =>
		{
			if (Opacity <= 0.05)
			{
				CloseTimer.Stop();
				Opacity = 1.0;
				Visibility = Visibility.Collapsed;
				MessageBoxContent.Children.Clear();
				shouldFireEnd = true;
			}
			else
			{
				Opacity -= 0.02;
			}
		});
		if (shouldFireEnd)
		{
			EndAction?.Invoke();
		}
	}

	private void ShowTimer_Elapsed(object? sender, ElapsedEventArgs e)
	{
		if (outputtext.Count > 0)
		{
			int num = Math.Min(2, outputtext.Count);
			string text = string.Empty;
			for (int i = 0; i < num; i++)
			{
				text += outputtext[0];
				outputtext.RemoveAt(0);
			}
			outputtextsample.Append(text);
			Dispatcher.BeginInvoke((Action)(() =>
			{
				TText.Text = outputtextsample.ToString();
			}), DispatcherPriority.Background);
			return;
		}
		if (m.PlayingVoice)
		{
			if (m.windowMediaPlayerAvailable)
			{
				if (Dispatcher.Invoke(() =>
				{
					MediaElement voicePlayer = m.VoicePlayer;
					return (voicePlayer == null || voicePlayer.Clock?.NaturalDuration.HasTimeSpan != true) ? TimeSpan.Zero : (m.VoicePlayer.Clock.NaturalDuration.TimeSpan - (m.VoicePlayer.Clock.CurrentTime ?? TimeSpan.Zero));
				}).TotalSeconds > 2.0)
				{
					return;
				}
			}
			else
			{
				Dispatcher.Invoke(() =>
				{
					if (m.soundPlayer.IsLoadCompleted)
					{
						m.PlayingVoice = false;
						m.soundPlayer.PlaySync();
					}
				});
			}
		}
		ShowTimer.Stop();
		EndTimer.Start();
		if ((m.DisplayType.Name == graphName || m.DisplayType.Type == GraphInfo.GraphType.Say) && m.DisplayType.Animat != GraphInfo.AnimatType.C_End && m.DisplayType.Animat != GraphInfo.AnimatType.A_Start)
		{
			m.DisplayCEndtoNomal(m.DisplayType.Name);
		}
	}

	private void EndTimer_Elapsed(object? sender, ElapsedEventArgs e)
	{
		if (--timeleft <= 0)
		{
			EndTimer.Stop();
			CloseTimer.Start();
		}
	}

	/// <summary>
	/// 显示消息
	/// </summary>
	/// <param name="name">名字</param>
	/// <param name="text">内容</param>
	public void Show(string name, string text, string? graphName = null, UIElement? msgContent = null)
	{
		if (m.UIGrid.Children.IndexOf(this) != m.UIGrid.Children.Count - 1)
		{
			Panel.SetZIndex(this, m.UIGrid.Children.Count - 1);
		}
		MessageBoxContent.Children.Clear();
		TText.Text = "";
		outputtext = text.ToList();
		outputtextsample.Clear();
		LName.Content = name;
		timeleft = Function.ComCheck(text) * 10 + 20;
		ShowTimer.Start();
		EndTimer.Stop();
		CloseTimer.Stop();
		Visibility = Visibility.Visible;
		Opacity = 0.8;
		this.graphName = graphName;
		if (msgContent != null)
		{
			MessageBoxContent.Children.Add(msgContent);
		}
	}

	/// <summary>
	/// 流式传输模式 显示文字
	/// </summary>
	public void Show(string name, SayInfoWithStream sayInfoWithStream)
	{
		if (m.UIGrid.Children.IndexOf(this) != m.UIGrid.Children.Count - 1)
		{
			Panel.SetZIndex(this, m.UIGrid.Children.Count - 1);
		}
		if (oldsaystream != null)
		{
			oldsaystream.Event_Update -= DealWithUpdate;
			oldsaystream.Event_Finish -= DealWithStreamFinish;
		}
		oldsaystream = sayInfoWithStream;
		MessageBoxContent.Children.Clear();
		TText.Text = "";
		LName.Content = name;
		ShowTimer.Stop();
		EndTimer.Stop();
		CloseTimer.Stop();
		Visibility = Visibility.Visible;
		Opacity = 0.8;
		graphName = sayInfoWithStream.GraphName;
		UIElement uIElement = sayInfoWithStream.MsgContent ?? (string.IsNullOrWhiteSpace(sayInfoWithStream.Desc) ? null : new TextBlock
		{
			Text = sayInfoWithStream.Desc,
			FontSize = 20.0,
			ToolTip = sayInfoWithStream.Desc,
			HorizontalAlignment = HorizontalAlignment.Right
		});
		if (uIElement != null)
		{
			MessageBoxContent.Children.Add(uIElement);
		}
		Dispatcher.Invoke(() =>
		{
			TText.Text = sayInfoWithStream.CurrentText.ToString();
		});
		sayInfoWithStream.Event_Update += DealWithUpdate;
		if (sayInfoWithStream.IsFinishGen)
		{
			DealWithStreamFinish(sayInfoWithStream.CurrentText.ToString());
		}
		else
		{
			sayInfoWithStream.Event_Finish += DealWithStreamFinish;
		}
	}

	/// <summary>
	/// 增加显示新词
	/// </summary>
	/// <param name="data">更新内容</param>
	public void DealWithUpdate((string fullText, string changedText) data)
	{
		timeleft = data.fullText.Length;
		Task.Run(() =>
		{
			int num = 0;
			lock (nextshowLock)
			{
				DateTime now = DateTime.Now;
				if (now < nextshow)
				{
					num = (int)(nextshow - now).TotalMilliseconds;
					nextshow = nextshow.AddMilliseconds(150.0);
				}
				else
				{
					nextshow = now.AddMilliseconds(150.0);
				}
			}
			if (num > 0)
			{
				Thread.Sleep(num);
			}
			Dispatcher.BeginInvoke(DispatcherPriority.Render, (Action)(() =>
			{
				TText.Text = data.fullText;
			}));
		});
	}

	/// <summary>
	/// 处理流式传输结束
	/// </summary>
	public void DealWithStreamFinish(string fullText)
	{
		Task.Run(() =>
		{
			if (m.PlayingVoice)
			{
				if (m.windowMediaPlayerAvailable)
				{
					TimeSpan timeSpan = Dispatcher.Invoke(() =>
					{
						MediaElement voicePlayer = m.VoicePlayer;
						return (voicePlayer == null || voicePlayer.Clock?.NaturalDuration.HasTimeSpan != true) ? TimeSpan.Zero : (m.VoicePlayer.Clock.NaturalDuration.TimeSpan - (m.VoicePlayer.Clock.CurrentTime ?? TimeSpan.Zero));
					});
					while (timeSpan.TotalSeconds > 2.0)
					{
						timeSpan = Dispatcher.Invoke(() =>
						{
							MediaElement voicePlayer = m.VoicePlayer;
							return (voicePlayer == null || voicePlayer.Clock?.NaturalDuration.HasTimeSpan != true) ? TimeSpan.Zero : (m.VoicePlayer.Clock.NaturalDuration.TimeSpan - (m.VoicePlayer.Clock.CurrentTime ?? TimeSpan.Zero));
						});
						Thread.Sleep(100);
					}
				}
				else
				{
					Dispatcher.Invoke(() =>
					{
						if (m.soundPlayer.IsLoadCompleted)
						{
							m.PlayingVoice = false;
							m.soundPlayer.PlaySync();
						}
					});
				}
			}
			if (oldsaystream?.CurrentText.ToString() == fullText)
			{
				oldsaystream.Event_Update -= DealWithUpdate;
				oldsaystream.Event_Finish -= DealWithStreamFinish;
				oldsaystream = null;
			}
			int minTicks = Math.Max(Function.ComCheck(fullText) * 5 + 10, Math.Clamp(fullText.Length / 3 + 20, 25, 90));
			timeleft = Math.Max(timeleft, minTicks);
			EndTimer.Start();
			if ((m.DisplayType.Name == graphName || m.DisplayType.Type == GraphInfo.GraphType.Say) && m.DisplayType.Animat != GraphInfo.AnimatType.C_End && m.DisplayType.Animat != GraphInfo.AnimatType.A_Start)
			{
				m.DisplayCEndtoNomal(m.DisplayType.Name);
			}
		});
	}

	public void Border_MouseEnter(object? sender, MouseEventArgs? e)
	{
		EndTimer.Stop();
		CloseTimer.Stop();
		Opacity = 0.8;
	}

	public void Border_MouseLeave(object? sender, MouseEventArgs? e)
	{
		if (!ShowTimer.Enabled)
		{
			EndTimer.Start();
		}
	}

	private void UserControl_MouseDoubleClick(object sender, MouseButtonEventArgs e)
	{
		ForceClose();
	}

	/// <summary>
	/// 强制关闭
	/// </summary>
	public void ForceClose()
	{
		EndTimer.Stop();
		ShowTimer.Stop();
		CloseTimer.Close();
		Visibility = Visibility.Collapsed;
		MessageBoxContent.Children.Clear();
		if ((m.DisplayType.Name == graphName || m.DisplayType.Type == GraphInfo.GraphType.Say) && m.DisplayType.Animat != GraphInfo.AnimatType.C_End)
		{
			m.DisplayCEndtoNomal(m.DisplayType.Name);
		}
		EndAction?.Invoke();
	}

	public void Dispose()
	{
		EndTimer.Dispose();
		ShowTimer.Dispose();
		CloseTimer.Dispose();
	}

	public void SetPlaceIN()
	{
		Height = 500.0;
		BorderMain.VerticalAlignment = VerticalAlignment.Bottom;
		Margin = new Thickness(0.0);
	}

	public void SetPlaceOUT()
	{
		Height = double.NaN;
		BorderMain.VerticalAlignment = VerticalAlignment.Top;
		Margin = new Thickness(0.0, 500.0, 0.0, 0.0);
	}

	private void MenuItemCopy_Click(object sender, RoutedEventArgs e)
	{
		Clipboard.SetText(TText.Text);
	}

	private void MenuItemClose_Click(object sender, RoutedEventArgs e)
	{
		ForceClose();
	}

	private void ContextMenu_Opened(object sender, RoutedEventArgs e)
	{
		Border_MouseEnter(null, null);
	}

	private void ContextMenu_Closed(object sender, RoutedEventArgs e)
	{
		Border_MouseLeave(null, null);
	}

	private void TText_SizeChanged(object sender, SizeChangedEventArgs e)
	{
		sv.ScrollToEnd();
	}
}
