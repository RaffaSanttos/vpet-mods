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
using LinePutScript;
using LinePutScript.Localization.WPF;
using Panuon.WPF;
using Panuon.WPF.UI;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows;

public partial class winBetterBuy : WindowX, IComponentConnector, IStyleConnector
{
	private TextBox? _searchTextBox;

	private MainWindow mw;

	private bool AllowChange;

	private Switch? _puswitch;

	private int _columns;

	private int _rows;

	private Run? rMoney;

	public bool showeatanm = true;

	private Switch? _puswitchautobuy;

	private Switch? _puswitchautogift;

	public winBetterBuy(MainWindow mw)
	{
		InitializeComponent();
		this.mw = mw;
		Title = "更好买".Translate() + " " + mw.PrefixSave;
		LsbSortRule.SelectedIndex = mw.Set["betterbuy"].GetInt("lastorder");
		LsbSortAsc.SelectedIndex = ((!mw.Set["betterbuy"].GetBool("lastasc")) ? 1 : 0);
		AllowChange = true;
	}

	public void Show(Food.FoodType type)
	{
		if (!AllowChange)
		{
			return;
		}
		nibuytimes.Maximum = Math.Max(2.0, mw.Core.Save.StrengthMax / 100.0);
		nibuytimes.Value = mw.GameSavesData["betterbuysetting"].GetInt("double", 1);
		showeatanm = true;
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
			rMoney.Text = mw.Core.Save.Money.ToString("f2");
		}
		foreach (ISub item in mw.GameSavesData["buytime"])
		{
			string name = item.Name;
			Food food = mw.Foods.FirstOrDefault((Food x) => x.Name == name);
			if (food != null)
			{
				food.LoadEatTimeSource(mw);
				food.NotifyOfPropertyChange("Description");
			}
		}
		if (mw.Core.Save.Money <= 1.0)
		{
			if (mw.GameSavesData[(gbol)"self"])
			{
				MessageBoxX.Show("更好买老顾客大优惠!桌宠的食物钱我来出!\n更好买提示您:$1000以下的食物/药品等随便赊账\n(不包括大于1000经验值的食物或礼品)".Translate());
			}
			else
			{
				MessageBoxX.Show("看到您囊中羞涩,{0}拿出了1000块私房钱出来给你".Translate(mw.Core.Save.Name));
				mw.GameSavesData[(gbol)"self"] = true;
				mw.Core.Save.Money += 1000.0;
			}
		}
		else if (mw.Core.Save.Money >= 11000.0 && mw.GameSavesData[(gbol)"self"])
		{
			mw.Core.Save.Money -= 1000.0;
			mw.GameSavesData[(gbol)"self"] = false;
			MessageBoxX.Show("{0}偷偷藏了1000块私房钱".Translate(mw.Core.Save.Name));
		}
		Show();
	}

	public void OrderItemSource(Food.FoodType type, int sortrule, bool sortasc, string? searchtext = null)
	{
		Task.Run(() =>
		{
			List<Food> list = type switch
			{
				Food.FoodType.Food => mw.Foods, 
				Food.FoodType.Star => mw.Foods.FindAll((Food x) => x.Star), 
				_ => mw.Foods.FindAll((Food x) => x.Type == type), 
			};
			if (!string.IsNullOrEmpty(searchtext))
			{
				list = list.FindAll((Food x) => x.TranslateName.Contains(searchtext));
			}
			list.RemoveAll((Food x) => !Photo.UnlockCondition.GetHolidayCheck(x.Holiday, 30, mw.GameSavesData));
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
				if (num2 > 0)
				{
					pagination.MaxPage = (int)Math.Ceiling((double)num * 1.0 / (double)num2);
					int num3 = Math.Max(0, Math.Min(pagination.MaxPage, pagination.CurrentPage) - 1);
					pagination.CurrentPage = num3 + 1;
					IcCommodity.ItemsSource = ordered.Skip(num2 * num3).Take(num2);
				}
			});
		});
	}

	private void ScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
	{
	}

	private void BtnBuy_Click(object sender, RoutedEventArgs e)
	{
		Food food = (sender as Button).DataContext as Food;
		if (mw.Set.EnableFunction)
		{
			for (int i = 0; i < (int)nibuytimes.Value.GetValueOrDefault(); i++)
			{
				if ((food.Price >= 1000.0 || food.Exp >= 1000) && food.Price >= mw.Core.Save.Money)
				{
					MessageBoxX.Show("您没有足够金钱来购买 {0}\n您需要 {1:f2} 金钱来购买\n您当前 {2:f2} 拥有金钱".Translate(food.TranslateName, food.Price, mw.Core.Save.Money), "金钱不足".Translate());
					return;
				}
				if (mw.HashCheck && food.IsOverLoad())
				{
					if (MessageBoxX.Show("当前食物/物品属性超模,是否继续使用?\n使用超模食物可能会导致游戏发生不可预料的错误\n使用超模食物不影响大部分成就解锁\n本物品推荐价格为{0:f0}".Translate(food.RealPrice), "超模食物/物品使用提醒".Translate(), MessageBoxButton.YesNo) != MessageBoxResult.Yes)
					{
						return;
					}
					mw.HashCheck = false;
				}
				mw.Core.Save.Money -= food.Price;
				mw.TakeItem(food);
			}
			mw.TakeItemHandle(food, (int)nibuytimes.Value.GetValueOrDefault(), "betterbuy");
		}
		mw.DisplayFoodAnimation(food.GetGraph(), food.ImageSource);
		if (!_puswitch.IsChecked == true)
		{
			TryClose();
		}
		else
		{
			rMoney.Text = mw.Core.Save.Money.ToString("f2");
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
			bool flag = LsbSortAsc.SelectedIndex == 0;
			mw.Set["betterbuy"].SetInt("lastorder", selectedIndex);
			mw.Set["betterbuy"].SetBool("lastasc", flag);
			OrderItemSource((Food.FoodType)LsbCategory.SelectedIndex, selectedIndex, flag, _searchTextBox?.Text);
		}
	}

	public void TryClose()
	{
		IcCommodity.ItemsSource = null;
		Hide();
	}

	private void WindowX_Closing(object sender, CancelEventArgs e)
	{
		TryClose();
		e.Cancel = mw.CloseConfirm;
	}

	private void Switch_Loaded(object sender, RoutedEventArgs e)
	{
		_puswitch = sender as Switch;
		_puswitch.IsChecked = mw.Set["betterbuy"].GetBool("noautoclose");
		_puswitch.Click += Switch_Checked;
	}

	private void Switch_Checked(object sender, RoutedEventArgs e)
	{
		mw.Set["betterbuy"].SetBool("noautoclose", _puswitch.IsChecked == true);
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
		rMoney.Text = mw.Core.Save.Money.ToString("f2");
	}

	private void Switch_Loaded_1(object sender, RoutedEventArgs e)
	{
		_puswitchautobuy = sender as Switch;
		_puswitchautobuy.IsChecked = mw.Set.AutoBuy;
		_puswitchautobuy.Click += Switch_AutoBuy_Checked;
	}

	private void Switch_AutoBuy_Checked(object sender, RoutedEventArgs e)
	{
		Switch? puswitchautobuy = _puswitchautobuy;
		if (puswitchautobuy != null && puswitchautobuy.IsChecked == true && mw.Core.Save.Money < 100.0)
		{
			_puswitchautobuy.IsChecked = false;
			MessageBoxX.Show(mw, "余额不足100，无法开启自动购买".Translate(), "更好买".Translate());
			return;
		}
		Switch? puswitchautobuy2 = _puswitchautobuy;
		if (puswitchautobuy2 != null && puswitchautobuy2.IsChecked == true)
		{
			mw.Set.AutoBuy = true;
			_puswitchautogift.Visibility = Visibility.Visible;
		}
		else
		{
			mw.Set.AutoBuy = false;
			_puswitchautogift.Visibility = Visibility.Collapsed;
		}
	}

	private void Switch_Loaded_2(object sender, RoutedEventArgs e)
	{
		_puswitchautogift = sender as Switch;
		_puswitchautogift.IsChecked = mw.Set.AutoGift;
		_puswitchautogift.Click += Switch_AutoGift_Checked;
		if (mw.Set.AutoBuy)
		{
			_puswitchautogift.Visibility = Visibility.Visible;
		}
	}

	private void Switch_AutoGift_Checked(object sender, RoutedEventArgs e)
	{
		mw.Set.AutoGift = _puswitchautogift.IsChecked == true;
	}

	private void Button_Loaded(object sender, RoutedEventArgs e)
	{
		((Button)sender).Content = "更好买".Translate() + mw.PrefixSave;
	}

	private void TbPage_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key == Key.Return && int.TryParse(TbPage.Text?.Trim(), out var result))
		{
			pagination.CurrentPage = Math.Max(0, Math.Min(pagination.MaxPage, result));
		}
	}

	private void nibuytimes_ValueChanged(object sender, SelectedValueChangedRoutedEventArgs<double?> e)
	{
		if (AllowChange)
		{
			mw.GameSavesData["betterbuysetting"][(gint)"double"] = (int)nibuytimes.Value.GetValueOrDefault();
		}
	}
}
