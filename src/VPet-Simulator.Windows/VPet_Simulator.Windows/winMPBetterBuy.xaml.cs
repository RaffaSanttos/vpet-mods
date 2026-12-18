using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using LinePutScript.Localization.WPF;
using Panuon.WPF;
using Panuon.WPF.UI;
using Steamworks;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows;

public partial class winMPBetterBuy : WindowX, IComponentConnector, IStyleConnector
{
	private TextBox? _searchTextBox;

	private MPFriends mf;

	private bool AllowChange;

	private Switch? _puswitch;

	private int _columns;

	private int _rows;

	private Run? rMoney;

	public winMPBetterBuy(MPFriends mf)
	{
		InitializeComponent();
		this.mf = mf;
		Title = "给更好的{0}买".Translate(mf.friend.Name);
		LsbSortRule.SelectedIndex = mf.mw.Set["betterbuy"].GetInt("lastorder");
		LsbSortAsc.SelectedIndex = ((!mf.mw.Set["betterbuy"].GetBool("lastasc")) ? 1 : 0);
		AllowChange = true;
	}

	public void Show(Food.FoodType type)
	{
		if (AllowChange)
		{
			if (_searchTextBox != null)
			{
				_searchTextBox.Text = "";
			}
			if (LsbCategory.SelectedIndex == (int)type)
			{
				OrderItemSource(type, LsbSortRule.SelectedIndex, LsbSortAsc.SelectedIndex == 0);
			}
			else
			{
				LsbCategory.SelectedIndex = (int)type;
			}
			if (rMoney != null)
			{
				rMoney.Text = mf.Core.Save.Money.ToString("f2");
			}
			Show();
		}
	}

	public void OrderItemSource(Food.FoodType type, int sortrule, bool sortasc, string? searchtext = null)
	{
		Task.Run(() =>
		{
			List<Food> list = type switch
			{
				Food.FoodType.Food => mf.Foods, 
				Food.FoodType.Star => mf.Foods.FindAll((Food x) => x.Star), 
				_ => mf.Foods.FindAll((Food x) => x.Type == type), 
			};
			if (!string.IsNullOrEmpty(searchtext))
			{
				list = list.FindAll((Food x) => x.TranslateName.Contains(searchtext));
			}
			IOrderedEnumerable<Food> ordered;
			switch (sortrule)
			{
			default:
				if (sortasc)
				{
					ordered = list.OrderBy((Food x) => x.TranslateName);
				}
				else
				{
					ordered = list.OrderByDescending((Food x) => x.TranslateName);
				}
				break;
			case 1:
				if (sortasc)
				{
					ordered = list.OrderBy((Food x) => x.Price);
				}
				else
				{
					ordered = list.OrderByDescending((Food x) => x.Price);
				}
				break;
			case 2:
				if (sortasc)
				{
					ordered = list.OrderBy((Food x) => x.StrengthFood);
				}
				else
				{
					ordered = list.OrderByDescending((Food x) => x.StrengthFood);
				}
				break;
			case 3:
				if (sortasc)
				{
					ordered = list.OrderBy((Food x) => x.StrengthDrink);
				}
				else
				{
					ordered = list.OrderByDescending((Food x) => x.StrengthDrink);
				}
				break;
			case 4:
				if (sortasc)
				{
					ordered = list.OrderBy((Food x) => x.Strength);
				}
				else
				{
					ordered = list.OrderByDescending((Food x) => x.Strength);
				}
				break;
			case 5:
				if (sortasc)
				{
					ordered = list.OrderBy((Food x) => x.Feeling);
				}
				else
				{
					ordered = list.OrderByDescending((Food x) => x.Feeling);
				}
				break;
			case 6:
				if (sortasc)
				{
					ordered = list.OrderBy((Food x) => x.Health);
				}
				else
				{
					ordered = list.OrderByDescending((Food x) => x.Health);
				}
				break;
			case 7:
				if (sortasc)
				{
					ordered = list.OrderBy((Food x) => x.Exp);
				}
				else
				{
					ordered = list.OrderByDescending((Food x) => x.Exp);
				}
				break;
			case 8:
				if (sortasc)
				{
					ordered = list.OrderBy((Food x) => x.Likability);
				}
				else
				{
					ordered = list.OrderByDescending((Food x) => x.Likability);
				}
				break;
			}
			Dispatcher.Invoke(() =>
			{
				int num = ordered.Count();
				int num2 = _rows * _columns;
				pagination.MaxPage = (int)Math.Ceiling((double)num * 1.0 / (double)num2);
				int num3 = Math.Max(0, Math.Min(pagination.MaxPage, pagination.CurrentPage) - 1);
				pagination.CurrentPage = num3 + 1;
				IcCommodity.ItemsSource = ordered.Skip(num2 * num3).Take(num2);
			});
		});
	}

	private void ScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
	{
	}

	private void BtnBuy_Click(object sender, RoutedEventArgs e)
	{
		Food food = (sender as Button).DataContext as Food;
		bool flag = mf.mw.Set.EnableFunction && mf.mw.HashCheck && !food.IsOverLoad() && food.Price >= 1.0 && food.Price <= (double)((100 * (mf.mw.GameSavesData.GameSave.LevelMax + 1) + mf.mw.GameSavesData.GameSave.Level) * 10) && food.Health >= 0.0 && food.Exp >= 0 && food.Likability >= 0.0 && food.Price + 1000.0 < mf.mw.GameSavesData.GameSave.Money && food.Strength >= 0.0 && food.StrengthDrink >= 0.0 && food.StrengthFood >= 0.0 && food.Feeling >= 0.0;
		if (flag)
		{
			mf.mw.GameSavesData.GameSave.Money -= food.Price;
		}
		mf.DisplayFoodAnimation(food.GetGraph(), food.ImageSource);
		if (flag)
		{
			mf.wmp.Log("{0}花费${3}给{1}买了{2}".Translate(SteamClient.Name, mf.Core.Save.Name, food.TranslateName, food.Price));
			mf.Main.LabelDisplayShow("{0}花费${3}给{1}买了{2}".Translate(SteamClient.Name, mf.Core.Save.Name, food.TranslateName, food.Price), 6000);
		}
		else
		{
			mf.wmp.Log("{0}给{1}买了{2}".Translate(SteamClient.Name, mf.Core.Save.Name, food.TranslateName));
			mf.Main.LabelDisplayShow("{0}给{1}买了{2}".Translate(SteamClient.Name, mf.Core.Save.Name, food.TranslateName), 6000);
		}
		MPMessage msg = new MPMessage
		{
			To = mf.friend.Id.Value,
			Type = 4
		};
		MPMessage.Feed feed = new MPMessage.Feed
		{
			EnableFunction = flag,
			Item = food
		};
		msg.SetContent(feed);
		mf.wmp.SendMessageALL(msg);
		if (!_puswitch.IsChecked == true)
		{
			Close();
		}
		else
		{
			rMoney.Text = mf.mw.Core.Save.Money.ToString("f2");
		}
	}

	private void BtnSearch_Click(object sender, RoutedEventArgs e)
	{
		Search();
	}

	private void BtnTitle_Click(object sender, RoutedEventArgs e)
	{
		_searchTextBox.Text = "";
		Search();
	}

	private void Search()
	{
		if (AllowChange)
		{
			string searchtext = "";
			if (_searchTextBox != null)
			{
				searchtext = _searchTextBox.Text;
			}
			OrderItemSource((Food.FoodType)LsbCategory.SelectedIndex, LsbSortRule.SelectedIndex, LsbSortAsc.SelectedIndex == 0, searchtext);
		}
	}

	private void TbTitleSearch_Loaded(object sender, RoutedEventArgs e)
	{
		_searchTextBox = sender as TextBox;
	}

	private void LsbSortRule_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (AllowChange)
		{
			int selectedIndex = LsbSortRule.SelectedIndex;
			bool sortasc = LsbSortAsc.SelectedIndex == 0;
			OrderItemSource((Food.FoodType)LsbCategory.SelectedIndex, selectedIndex, sortasc, _searchTextBox?.Text);
		}
	}

	private void WindowX_Closing(object sender, CancelEventArgs e)
	{
		mf.winMPBetterBuy = null;
	}

	private void Switch_Loaded(object sender, RoutedEventArgs e)
	{
		_puswitch = sender as Switch;
		_puswitch.IsChecked = mf.mw.Set["betterbuy"].GetBool("noautoclose");
		_puswitch.Click += Switch_Checked;
	}

	private void Switch_Checked(object sender, RoutedEventArgs e)
	{
	}

	private void AutoUniformGrid_SizeChanged(object sender, SizeChangedEventArgs e)
	{
		int num = Math.Max(0, (int)Math.Floor(IcCommodity.ActualHeight / 150.0));
		if (num != _rows)
		{
			_rows = num;
			Search();
		}
		_rows = num;
	}

	private void AutoUniformGrid_Changed(object sender, RoutedEventArgs e)
	{
		int columns = (e.OriginalSource as AutoUniformGrid).Columns;
		if (columns != _columns)
		{
			_columns = columns;
			Search();
		}
		_columns = columns;
	}

	private void pagination_CurrentPageChanged(object sender, SelectedValueChangedRoutedEventArgs<int> e)
	{
		if (AllowChange)
		{
			Search();
			TbPage.Text = e.NewValue.ToString();
		}
	}

	private void rMoney_Loaded(object sender, RoutedEventArgs e)
	{
		rMoney = sender as Run;
		rMoney.Text = mf.mw.Core.Save.Money.ToString("f2");
	}

	private void Button_Loaded(object sender, RoutedEventArgs e)
	{
		((Button)sender).Content = "给更好的{0}买".Translate(mf.friend.Name);
	}

	private void TbPage_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key == Key.Return && int.TryParse(TbPage.Text?.Trim(), out var result))
		{
			pagination.CurrentPage = Math.Max(0, Math.Min(pagination.MaxPage, result));
		}
	}
}
