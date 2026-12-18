using System;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using LinePutScript;
using LinePutScript.Localization.WPF;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows;

public partial class BuffViewer : Border, IDisposable, IComponentConnector
{
	private const int MaxVisibleEffects = 9;

	private const int IconsPerRow = 5;

	private readonly MainWindow mw;

	private readonly UniformGrid icons = new UniformGrid();

	private readonly Popup popup;

	private readonly DispatcherTimer hoverDelay;

	private readonly DispatcherTimer countdown;

	private bool pinned;

	private int category;

	internal Label Entry { get; } = new Label();

	public BuffViewer(MainWindow mw)
	{
		BuffViewer buffViewer = this;
		this.mw = mw;
		InitializeComponent();
		Entry.Content = icons;
		Entry.Padding = new Thickness(0.0);
		Entry.Background = Brushes.Transparent;
		Entry.HorizontalAlignment = HorizontalAlignment.Right;
		Entry.VerticalAlignment = VerticalAlignment.Center;
		Entry.Visibility = Visibility.Collapsed;
		Entry.Focusable = true;
		Grid.SetColumn(Entry, 2);
		Grid.SetColumnSpan(Entry, 3);
		Grid gdPanel = mw.Main.ToolBar.gdPanel;
		gdPanel.RowDefinitions[0].MinHeight = 30.0;
		gdPanel.RowDefinitions[0].Height = GridLength.Auto;
		popup = new Popup
		{
			Child = this,
			PlacementTarget = Entry,
			Placement = PlacementMode.Bottom,
			VerticalOffset = 4.0,
			AllowsTransparency = true,
			PopupAnimation = PopupAnimation.Fade,
			StaysOpen = true
		};
		mw.Main.UIGrid.Children.Add(popup);
		countdown = new DispatcherTimer(DispatcherPriority.Background, Dispatcher)
		{
			Interval = TimeSpan.FromSeconds(1L)
		};
		countdown.Tick += (object? _, EventArgs _) =>
		{
			buffViewer.UpdateRemainingTime();
		};
		hoverDelay = new DispatcherTimer(DispatcherPriority.Input, Dispatcher)
		{
			Interval = TimeSpan.FromMilliseconds(200L)
		};
		hoverDelay.Tick += (object? _, EventArgs _) =>
		{
			buffViewer.hoverDelay.Stop();
			if (buffViewer.Entry.IsMouseOver || buffViewer.IsMouseOver)
			{
				buffViewer.popup.IsOpen = true;
			}
			else if (!buffViewer.pinned)
			{
				buffViewer.popup.IsOpen = false;
			}
		};
		popup.Opened += (object? _, EventArgs _) =>
		{
			buffViewer.RefreshEntry();
			if (buffViewer.popup.IsOpen)
			{
				buffViewer.Refresh();
				mw.Main.ToolBar.CloseTimer.Stop();
				mw.Main.ToolBar.closePanelTimer.Stop();
			}
		};
		popup.Closed += Popup_Closed;
		Entry.MouseEnter += (object _, MouseEventArgs _) =>
		{
			buffViewer.hoverDelay.Stop();
			if (!buffViewer.popup.IsOpen)
			{
				buffViewer.hoverDelay.Interval = TimeSpan.FromMilliseconds(200L);
				buffViewer.hoverDelay.Start();
			}
		};
		Entry.MouseLeave += (object _, MouseEventArgs _) =>
		{
			if (!buffViewer.pinned)
			{
				buffViewer.hoverDelay.Interval = TimeSpan.FromMilliseconds(600L);
				buffViewer.hoverDelay.Start();
			}
		};
		Entry.MouseLeftButtonDown += (object _, MouseButtonEventArgs e) =>
		{
			e.Handled = true;
			buffViewer.TogglePin();
		};
		Entry.KeyDown += (object _, KeyEventArgs e) =>
		{
			Key key = e.Key;
			if ((key == Key.Return || key == Key.Space) ? true : false)
			{
				e.Handled = true;
				buffViewer.TogglePin();
			}
		};
		MouseEnter += (object _, MouseEventArgs _) =>
		{
			buffViewer.hoverDelay.Stop();
		};
		MouseLeave += (object _, MouseEventArgs _) =>
		{
			if (!buffViewer.pinned)
			{
				buffViewer.hoverDelay.Interval = TimeSpan.FromMilliseconds(600L);
				buffViewer.hoverDelay.Start();
			}
		};
		PreviewKeyDown += (object _, KeyEventArgs e) =>
		{
			if (e.Key == Key.Escape)
			{
				buffViewer.popup.IsOpen = false;
				e.Handled = true;
			}
		};
		Entry.Loaded += Entry_Loaded;
		Entry.Unloaded += Entry_Unloaded;
	}

	private void Entry_Loaded(object sender, RoutedEventArgs e)
	{
		mw.Main.ToolBar.EventMenuPanelShow += RefreshEntry;
		mw.Main.ToolBar.MouseLeave += PauseAutoHide;
		mw.Main.ToolBar.BdrPanel.MouseLeave += PauseAutoHide;
		mw.Main.ToolBar.gdPanel.IsVisibleChanged += Panel_IsVisibleChanged;
		mw.PreviewMouseDown += Host_PreviewMouseDown;
		mw.Deactivated += Host_Deactivated;
		if (mw.Main.ToolBar.gdPanel.IsVisible)
		{
			RefreshEntry();
		}
	}

	private void Entry_Unloaded(object sender, RoutedEventArgs e)
	{
		popup.IsOpen = false;
		hoverDelay.Stop();
		countdown.Stop();
		mw.Main.ToolBar.EventMenuPanelShow -= RefreshEntry;
		mw.Main.ToolBar.MouseLeave -= PauseAutoHide;
		mw.Main.ToolBar.BdrPanel.MouseLeave -= PauseAutoHide;
		mw.Main.ToolBar.gdPanel.IsVisibleChanged -= Panel_IsVisibleChanged;
		mw.PreviewMouseDown -= Host_PreviewMouseDown;
		mw.Deactivated -= Host_Deactivated;
	}

	private void PauseAutoHide(object sender, MouseEventArgs e)
	{
		if (popup.IsOpen)
		{
			mw.Main.ToolBar.CloseTimer.Stop();
			mw.Main.ToolBar.closePanelTimer.Stop();
		}
	}

	private void Popup_Closed(object? sender, EventArgs e)
	{
		pinned = false;
		hoverDelay.Stop();
		countdown.Stop();
		if (IsKeyboardFocusWithin)
		{
			Entry.Focus();
		}
		if (Entry.IsLoaded && mw.Main.ToolBar.IsVisible && !mw.Main.ToolBar.IsMouseOver)
		{
			mw.Main.ToolBar.CloseTimer.Start();
			mw.Main.ToolBar.closePanelTimer.Start();
		}
	}

	private void TogglePin()
	{
		hoverDelay.Stop();
		if (pinned)
		{
			popup.IsOpen = false;
			return;
		}
		pinned = true;
		popup.IsOpen = true;
		RadioButton uIElement;
		if (category == 1)
		{
			uIElement = BenefitTab;
		}
		else if (category == 2)
		{
			uIElement = DebuffTab;
		}
		else
		{
			uIElement = ((category == 3) ? SpecialTab : AllTab);
		}
		uIElement.Focus();
	}

	private void Panel_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
	{
		if (!mw.Main.ToolBar.gdPanel.IsVisible)
		{
			popup.IsOpen = false;
		}
	}

	private void Host_PreviewMouseDown(object sender, MouseButtonEventArgs e)
	{
		if (!Entry.IsMouseOver && !IsMouseOver)
		{
			popup.IsOpen = false;
		}
	}

	private void Host_Deactivated(object? sender, EventArgs e)
	{
		popup.IsOpen = false;
	}

	private void RefreshEntry()
	{
		Buff.Effect effect = mw.Buff.Effects.Find((Buff.Effect effect3) => effect3.SourceKey == "core:efficiency");
		if (!mw.Main.Core.Controller.EnableFunction || mw.Main.State != Main.WorkingState.Work || mw.Main.NowWork == null || mw.Main.WorkEfficiency == 1.0)
		{
			if (effect != null)
			{
				mw.Buff.Effects.Remove(effect);
			}
		}
		else
		{
			double num = Math.Round((mw.Main.WorkEfficiency - 1.0) * 100.0);
			string text = ((num >= 0.0) ? "{0} 当前状态很好! 工作／学习／娱乐效率提升{1}%" : "{0} 当前状态不佳, 工作／学习／娱乐效率降低{1}%").Translate(mw.Main.Core.Save.Name, Math.Abs(num));
			if (effect?.Description != text)
			{
				if (effect != null)
				{
					mw.Buff.Effects.Remove(effect);
				}
				mw.Buff.Effects.Add(new Buff.Effect
				{
					SourceKey = "core:efficiency",
					Name = "状态效率".Translate(),
					Source = "当前状态".Translate(),
					Description = text,
					IsDebuff = (num < 0.0),
					Icon = ((num < 0.0) ? "\uec96" : "\uec8d"),
					Activity = (PetActivity.Study | PetActivity.Work | PetActivity.Play)
				});
			}
		}
		int num2 = 0;
		int num3 = 0;
		for (int num4 = 0; num4 < mw.Buff.Effects.Count; num4++)
		{
			Buff.Effect effect2 = mw.Buff.Effects[num4];
			if (effect2.IsExpired)
			{
				continue;
			}
			num2++;
			if (num3 >= 9)
			{
				continue;
			}
			TextBlock textBlock;
			if (num3 < icons.Children.Count && ((TextBlock)icons.Children[num3]).Tag == effect2)
			{
				textBlock = (TextBlock)icons.Children[num3];
			}
			else
			{
				textBlock = new TextBlock
				{
					Tag = effect2,
					Text = effect2.Icon,
					Width = 24.0,
					Height = 24.0,
					FontSize = 22.0
				};
				textBlock.SetResourceReference(TextBlock.FontFamilyProperty, "RemixIcon");
				if (num3 < icons.Children.Count)
				{
					icons.Children.RemoveAt(num3);
				}
				icons.Children.Insert(num3, textBlock);
			}
			Brush brush = (Brush)FindResource(AccentResource(effect2));
			if (textBlock.Foreground != brush)
			{
				textBlock.Foreground = brush;
			}
			num3++;
		}
		if (num2 > 9)
		{
			if (num3 == icons.Children.Count || ((TextBlock)icons.Children[num3]).Tag != null)
			{
				TextBlock textBlock2 = new TextBlock
				{
					Text = "\uef79",
					Width = 24.0,
					Height = 24.0,
					FontSize = 22.0
				};
				textBlock2.SetResourceReference(TextBlock.FontFamilyProperty, "RemixIcon");
				textBlock2.SetResourceReference(TextBlock.ForegroundProperty, "DARKPrimary");
				icons.Children.Insert(num3, textBlock2);
			}
			num3++;
		}
		while (icons.Children.Count > num3)
		{
			icons.Children.RemoveAt(icons.Children.Count - 1);
		}
		icons.Columns = Math.Min(5, Math.Max(1, num3));
		Entry.Visibility = ((num2 == 0) ? Visibility.Collapsed : Visibility.Visible);
		AutomationProperties.SetName(Entry, "增减益：{0}".Translate(num2));
		if (num2 == 0)
		{
			popup.IsOpen = false;
		}
	}

	public void Dispose()
	{
		popup.Closed -= Popup_Closed;
		Entry.Loaded -= Entry_Loaded;
		Entry.Unloaded -= Entry_Unloaded;
		Entry_Unloaded(this, new RoutedEventArgs());
		mw.Main.UIGrid.Children.Remove(popup);
	}

	private string AccentResource(Buff.Effect effect)
	{
		bool flag = mw.Buff.IsActivityActive(effect.Activity);
		if (effect.IsDebuff == true)
		{
			if (!flag)
			{
				return "BuffInactiveDebuff";
			}
			return "BuffDebuff";
		}
		if (!effect.IsDebuff.HasValue)
		{
			if (!flag)
			{
				return "BuffInactiveSpecial";
			}
			return "PrimaryText";
		}
		if (!flag)
		{
			return "BuffInactiveBenefit";
		}
		return "DARKPrimary";
	}

	private void Refresh()
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		bool flag = false;
		DataTemplate dataTemplate = (DataTemplate)Resources["BuffRow"];
		for (int i = 0; i < mw.Buff.Effects.Count; i++)
		{
			Buff.Effect effect = mw.Buff.Effects[i];
			if (effect.IsExpired)
			{
				continue;
			}
			if (effect.IsDebuff == true)
			{
				num3++;
			}
			else if (!effect.IsDebuff.HasValue)
			{
				num4++;
			}
			else
			{
				num2++;
			}
			flag |= effect.EndTime != DateTime.MaxValue;
			Expander expander = null;
			for (int j = num; j < Rows.Children.Count; j++)
			{
				Expander expander2 = (Expander)Rows.Children[j];
				if (expander2.DataContext == effect)
				{
					expander = expander2;
					if (j != num)
					{
						Rows.Children.RemoveAt(j);
						Rows.Children.Insert(num, expander);
					}
					break;
				}
			}
			StringBuilder values;
			if (expander == null)
			{
				expander = (Expander)dataTemplate.LoadContent();
				expander.DataContext = effect;
				TextBlock textBlock = (TextBlock)expander.FindName("NameText");
				string text;
				if (string.IsNullOrWhiteSpace(effect.Name))
				{
					text = (string.IsNullOrWhiteSpace(effect.Source) ? "未命名效果".Translate() : TranslateEffectText(effect.Source));
				}
				else
				{
					text = TranslateEffectText(effect.Name);
				}
				textBlock.Text = text;
				((TextBlock)expander.FindName("SourceText")).Text = "来源：{0}".Translate(string.IsNullOrWhiteSpace(effect.Source) ? "未知来源".Translate() : TranslateEffectText(effect.Source));
				TextBlock textBlock2 = (TextBlock)expander.FindName("TypeText");
				string key;
				if (effect.IsDebuff == true)
				{
					key = "减益";
				}
				else
				{
					key = ((!effect.IsDebuff.HasValue) ? "特殊" : "增益");
				}
				textBlock2.Text = key.Translate();
				((TextBlock)expander.FindName("ActivityText")).Text = "适用活动：{0}".Translate(ActivityName(effect.Activity));
				TextBlock textBlock3 = (TextBlock)expander.FindName("DescriptionText");
				textBlock3.Text = (string.IsNullOrWhiteSpace(effect.Description) ? "" : TranslateEffectText(effect.Description));
				textBlock3.Visibility = (string.IsNullOrWhiteSpace(effect.Description) ? Visibility.Collapsed : Visibility.Visible);
				TextBlock summary = (TextBlock)expander.FindName("SummaryText");
				summary.Text = textBlock3.Text;
				if (string.IsNullOrWhiteSpace(effect.Description))
				{
					summary.Visibility = Visibility.Collapsed;
				}
				else
				{
					expander.Expanded += (object _, RoutedEventArgs _) =>
					{
						summary.Visibility = Visibility.Collapsed;
					};
					expander.Collapsed += (object _, RoutedEventArgs _) =>
					{
						summary.Visibility = Visibility.Visible;
					};
				}
				values = new StringBuilder();
				PetActivity petActivity = effect.Activity & PetActivity.All;
				bool flag2 = petActivity == PetActivity.TakeItem;
				AddValue("体力获取倍率", effect.Strength);
				AddValue("饱腹度获取倍率", effect.Food);
				AddValue("口渴值获取倍率", effect.Drink);
				AddValue("心情获取倍率", effect.Feeling);
				AddValue("健康获取倍率", effect.Health);
				AddValue("体力消耗倍率", effect.StrengthCost);
				AddValue("饱腹度消耗倍率", effect.FoodCost);
				AddValue("口渴值消耗倍率", effect.DrinkCost);
				AddValue("心情消耗倍率", effect.FeelingCost);
				AddValue("健康消耗倍率", effect.HealthCost);
				AddValue("金钱收益倍率", effect.Money);
				AddValue(flag2 ? "物品经验收益倍率" : "经验获取倍率", effect.Experience);
				AddValue(flag2 ? "物品好感度收益倍率" : "好感度获取倍率", effect.Likability);
				AddValue(petActivity switch
				{
					PetActivity.Play => "娱乐经验收益倍率", 
					PetActivity.Study => "学习经验收益倍率", 
					PetActivity.Work => "工作金钱收益倍率", 
					_ => "工作／学习／娱乐收益倍率", 
				}, effect.Reward);
				AddValue("体力／饱腹度／口渴值上限", effect.StrengthMax, multiplier: false);
				AddValue("心情上限", effect.FeelingMax, multiplier: false);
				TextBlock textBlock4 = (TextBlock)expander.FindName("ValuesText");
				textBlock4.Text = ((values.Length == 0) ? effect.EmptyString : values.ToString());
				textBlock4.Visibility = (string.IsNullOrWhiteSpace(textBlock4.Text) ? Visibility.Collapsed : Visibility.Visible);
				Rows.Children.Insert(num, expander);
			}
			string resourceKey = AccentResource(effect);
			Brush brush = (Brush)FindResource(resourceKey);
			if (expander.BorderBrush != brush)
			{
				expander.BorderBrush = brush;
			}
			bool flag3 = mw.Buff.IsActivityActive(effect.Activity);
			BuffViewer buffViewer = this;
			string resourceKey2;
			if (flag3)
			{
				if (effect.IsDebuff == true)
				{
					resourceKey2 = "BuffDebuffBackground";
				}
				else
				{
					resourceKey2 = ((!effect.IsDebuff.HasValue) ? "BuffSpecialBackground" : "DARKPrimaryTrans4");
				}
			}
			else if (effect.IsDebuff == true)
			{
				resourceKey2 = "BuffInactiveDebuffBackground";
			}
			else
			{
				resourceKey2 = ((!effect.IsDebuff.HasValue) ? "BuffSpecialBackground" : "BuffInactiveBenefitBackground");
			}
			Brush brush2 = (Brush)buffViewer.FindResource(resourceKey2);
			if (expander.Background != brush2)
			{
				expander.Background = brush2;
			}
			((TextBlock)expander.FindName("InactiveText")).Visibility = (flag3 ? Visibility.Collapsed : Visibility.Visible);
			num++;
			void AddValue(string name, double value, bool multiplier = true)
			{
				if (value != (double)(multiplier ? 1 : 0))
				{
					if (values.Length != 0)
					{
						values.AppendLine();
					}
					StringBuilder stringBuilder = values.Append(name.Translate()).Append(' ');
					string value2;
					if (multiplier)
					{
						value2 = "×";
					}
					else
					{
						value2 = ((value > 0.0) ? "+" : "");
					}
					stringBuilder.Append(value2).Append(value.ToString(multiplier ? "G" : "0.##%"));
				}
			}
		}
		while (Rows.Children.Count > num)
		{
			Rows.Children.RemoveAt(Rows.Children.Count - 1);
		}
		AllTab.Content = "全部({0})".Translate(num);
		BenefitTab.Content = "增益({0})".Translate(num2);
		DebuffTab.Content = "减益({0})".Translate(num3);
		SpecialTab.Content = "特殊({0})".Translate(num4);
		CurrentActivityText.Text = "当前：{0}".Translate(ActivityName(mw.Activity));
		FilterRows();
		UpdateRemainingTime();
		if (flag)
		{
			countdown.Start();
		}
		else
		{
			countdown.Stop();
		}
		static string TranslateEffectText(string text2)
		{
			if (LocalizeCore.CurrentLPS == null || !LocalizeCore.CurrentLPS.Assemblage.TryGetValue(text2, out ILine value))
			{
				return text2;
			}
			return value.GetString();
		}
	}

	private void UpdateRemainingTime()
	{
		DateTime now = DateTime.Now;
		foreach (Expander child in Rows.Children)
		{
			Buff.Effect effect = (Buff.Effect)child.DataContext;
			if (effect.IsExpired)
			{
				RefreshEntry();
				if (popup.IsOpen)
				{
					Refresh();
				}
				break;
			}
			if (child.Visibility == Visibility.Visible)
			{
				string text;
				if (effect.EndTime == DateTime.MaxValue)
				{
					text = "永久".Translate();
				}
				else
				{
					TimeSpan timeSpan = TimeSpan.FromSeconds(Math.Max(0.0, Math.Ceiling((effect.EndTime - now).TotalSeconds)));
					if (timeSpan.TotalDays >= 1.0)
					{
						text = "{0}天{1}小时".Translate((int)timeSpan.TotalDays, timeSpan.Hours);
					}
					else if (timeSpan.TotalHours >= 1.0)
					{
						text = "{0}小时{1}分".Translate((int)timeSpan.TotalHours, timeSpan.Minutes);
					}
					else
					{
						text = ((timeSpan.TotalMinutes >= 1.0) ? "{0}分{1}秒".Translate((int)timeSpan.TotalMinutes, timeSpan.Seconds) : "{0}秒".Translate(timeSpan.Seconds));
					}
				}
				TextBlock textBlock = (TextBlock)child.FindName("DurationText");
				if (textBlock.Text != text)
				{
					textBlock.Text = text;
				}
			}
		}
	}

	private void FilterRows()
	{
		bool flag = false;
		foreach (Expander child in Rows.Children)
		{
			Buff.Effect effect = (Buff.Effect)child.DataContext;
			int num = ((effect.IsDebuff == true) ? 2 : (effect.IsDebuff.HasValue ? 1 : 3));
			bool flag2 = category == 0 || category == num;
			child.Visibility = ((!flag2) ? Visibility.Collapsed : Visibility.Visible);
			flag |= flag2;
		}
		EmptyText.Visibility = (flag ? Visibility.Collapsed : Visibility.Visible);
	}

	private void Category_Checked(object sender, RoutedEventArgs e)
	{
		category = int.Parse((string)((RadioButton)sender).Tag);
		if (IsInitialized)
		{
			FilterRows();
			UpdateRemainingTime();
		}
	}

	private void Close_Click(object sender, RoutedEventArgs e)
	{
		popup.IsOpen = false;
	}

	private static string ActivityName(PetActivity activity)
	{
		PetActivity scope = activity & PetActivity.All;
		StringBuilder name = new StringBuilder();
		if (scope == PetActivity.None)
		{
			name.Append("无活动".Translate());
		}
		else if (scope == PetActivity.All)
		{
			name.Append("所有活动".Translate());
		}
		else
		{
			Add(PetActivity.Idle, "空闲");
			Add(PetActivity.Sleep, "睡觉");
			Add(PetActivity.Study, "学习");
			Add(PetActivity.Work, "工作");
			Add(PetActivity.Play, "娱乐");
			Add(PetActivity.Travel, "旅行");
			Add(PetActivity.Other, "其他");
			Add(PetActivity.TakeItem, "使用物品");
		}
		if ((activity & PetActivity.Schedule) == 0)
		{
			return name.ToString();
		}
		PetActivity petActivity = scope;
		bool flag = ((petActivity == PetActivity.None || petActivity == PetActivity.All) ? true : false);
		return flag ? "日程表开启期间".Translate() : "日程表开启期间的{0}".Translate(name);
		void Add(PetActivity petActivity2, string text)
		{
			if ((scope & petActivity2) != PetActivity.None)
			{
				if (name.Length != 0)
				{
					name.Append('／');
				}
				name.Append(text.Translate());
			}
		}
	}
}
