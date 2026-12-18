using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using LinePutScript.Localization.WPF;
using Panuon.WPF;
using Panuon.WPF.UI;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows;

public partial class winInventory : WindowX, IComponentConnector, IStyleConnector
{
	private MainWindow mw;

	private TextBox? _searchTextBox;

	private Run? rTotalValue;

	private Item? _detailItem;

	private int _detailCount = 1;

	private int pageSize = 1;

	private bool updatingPagination;

	private CheckBox? _puswitch;

	public winInventory(MainWindow mw)
	{
		InitializeComponent();
		this.mw = mw;
		Loaded += winInventory_Loaded;
		for (int i = 1; i < Item.ItemTypes.Count; i++)
		{
			LsbCategory.Items.Add(new ListBoxItem
			{
				Content = ("Item_" + Item.ItemTypes[i]).Translate()
			});
		}
	}

	public new void Show()
	{
		if (IsLoaded)
		{
			UpdateList();
		}
		base.Show();
	}

	private void winInventory_Loaded(object sender, RoutedEventArgs e)
	{
		UpdateList();
	}

	private void UpdateList(bool resetPage = false)
	{
		if (mw == null)
		{
			return;
		}
		IEnumerable<Item> source = mw.Items.Where((Item x) => x.Visibility);
		if (_searchTextBox != null && !string.IsNullOrWhiteSpace(_searchTextBox.Text))
		{
			source = source.Where((Item x) => x.TranslateName.Contains(_searchTextBox.Text));
		}
		CheckBox? puswitch = _puswitch;
		if (puswitch != null && puswitch.IsChecked == true)
		{
			source = source.Where((Item x) => x.Star);
		}
		if (LsbCategory.SelectedIndex != 0)
		{
			source = source.Where((Item x) => x.ItemType == Item.ItemTypes[LsbCategory.SelectedIndex]);
		}
		bool flag = LsbSortAsc.SelectedIndex == 0;
		switch (LsbSortRule.SelectedIndex)
		{
		case 1:
			source = (flag ? source.OrderBy((Item x) => x.Name) : source.OrderByDescending((Item x) => x.Name));
			break;
		case 2:
			source = (flag ? source.OrderBy((Item x) => x.Count) : source.OrderByDescending((Item x) => x.Count));
			break;
		case 3:
			source = (flag ? source.OrderBy((Item x) => x.Price) : source.OrderByDescending((Item x) => x.Price));
			break;
		}
		List<Item> list = source.ToList();
		updatingPagination = true;
		pagination.MaxPage = Math.Max(1, (list.Count + pageSize - 1) / pageSize);
		pagination.CurrentPage = (resetPage ? 1 : Math.Max(1, Math.Min(pagination.CurrentPage, pagination.MaxPage)));
		updatingPagination = false;
		IcCommodity.ItemsSource = list.Skip((pagination.CurrentPage - 1) * pageSize).Take(pageSize).ToList();
		ItemsViewport.ScrollToTop();
		double num = mw.Items.Sum((Item x) => x.Price * (double)x.Count);
		if (rTotalValue != null)
		{
			rTotalValue.Text = num.ToString("f2");
		}
		TbNone.Visibility = ((list.Count != 0) ? Visibility.Collapsed : Visibility.Visible);
	}

	private void UseItem(Item item, int count = 1)
	{
		if (item != null && item.CanUse)
		{
			while (count-- > 0)
			{
				item.Use(mw);
			}
			UpdateList();
		}
	}

	private void BtnSearch_Click(object sender, RoutedEventArgs e)
	{
		UpdateList(resetPage: true);
	}

	private void ItemsViewport_SizeChanged(object sender, SizeChangedEventArgs e)
	{
		int num = Math.Max(1, (int)(ItemsViewport.ActualWidth / 120.0)) * Math.Max(1, (int)(ItemsViewport.ActualHeight / 110.0));
		if (num != pageSize)
		{
			pageSize = num;
			if (IsLoaded)
			{
				UpdateList();
			}
		}
	}

	private void pagination_CurrentPageChanged(object sender, SelectedValueChangedRoutedEventArgs<int> e)
	{
		if (IsLoaded && !updatingPagination)
		{
			UpdateList();
		}
	}

	private void TbTitleSearch_Loaded(object? sender, RoutedEventArgs e)
	{
		_searchTextBox = sender as TextBox;
	}

	private void rTotalValue_Loaded(object sender, RoutedEventArgs e)
	{
		rTotalValue = sender as Run;
		double num = mw.Items.Sum((Item x) => x.Price * (double)x.Count);
		if (rTotalValue != null)
		{
			rTotalValue.Text = num.ToString("f2");
		}
	}

	private void LsbSortRule_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (IsLoaded)
		{
			UpdateList(resetPage: true);
		}
	}

	private void BtnHoverUse_Click(object sender, RoutedEventArgs e)
	{
		e.Handled = true;
		if ((sender as Button)?.DataContext is Item item)
		{
			UseItem(item);
		}
	}

	private void BtnHoverView_Click(object sender, RoutedEventArgs e)
	{
		e.Handled = true;
		if ((sender as Button)?.DataContext is Item item)
		{
			DisplayDetail(item);
		}
	}

	private void CellRoot_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
	{
		if ((sender as Border)?.DataContext is Item item)
		{
			DisplayDetail(item);
		}
	}

	private void DisplayDetail(Item item)
	{
		_detailItem = item;
		_detailCount = 1;
		TextItemName.Text = item.TranslateName;
		ImageItemDetail.Source = item.ImageSource;
		TextItemPrice.Text = $"$ {item.Price:f2}";
		TextItemDesc.Text = item.Description ?? "";
		runMax.Text = item.Count.ToString();
		TbDetailCount.Text = _detailCount.ToString();
		TbtnStar.IsChecked = item.Star;
		IsMaskVisible = true;
		IsOverlayerVisible = true;
		BtnDetailUse.Visibility = ((!item.CanUse) ? Visibility.Collapsed : Visibility.Visible);
		if (item.IsSingle)
		{
			spUseEnter.Visibility = Visibility.Collapsed;
			BorderIsSingle.Visibility = Visibility.Visible;
		}
		else
		{
			spUseEnter.Visibility = ((!item.CanUse) ? Visibility.Collapsed : Visibility.Visible);
			BorderIsSingle.Visibility = Visibility.Collapsed;
		}
	}

	private void HideDetail()
	{
		IsMaskVisible = false;
		IsOverlayerVisible = false;
	}

	private void BorderOutDetail_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		HideDetail();
	}

	private void ButtonCloseDetail_Click(object sender, RoutedEventArgs e)
	{
		HideDetail();
	}

	private void RbtnDetailDecrease_Click(object sender, RoutedEventArgs e)
	{
		if (_detailItem != null)
		{
			_detailCount = Math.Max(1, _detailCount - 1);
			TbDetailCount.Text = _detailCount.ToString();
		}
	}

	private void RbtnDetailIncrease_Click(object sender, RoutedEventArgs e)
	{
		if (_detailItem != null)
		{
			_detailCount = Math.Min(Math.Max(1, _detailItem.Count), _detailCount + 1);
			TbDetailCount.Text = _detailCount.ToString();
		}
	}

	private void TbDetailCount_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key == Key.Return)
		{
			ApplyDetailCountFromText();
			e.Handled = true;
		}
	}

	private void TbDetailCount_LostFocus(object sender, RoutedEventArgs e)
	{
		ApplyDetailCountFromText();
	}

	private void ApplyDetailCountFromText()
	{
		if (_detailItem != null)
		{
			if (!int.TryParse(TbDetailCount.Text?.Trim(), out var result))
			{
				result = _detailCount;
			}
			result = Math.Max(1, result);
			result = Math.Min(Math.Max(1, _detailItem.Count), result);
			_detailCount = result;
			TbDetailCount.Text = _detailCount.ToString();
		}
	}

	private void BtnDetailUse_Click(object sender, RoutedEventArgs e)
	{
		if (_detailItem != null)
		{
			ApplyDetailCountFromText();
			UseItem(_detailItem, _detailCount);
			HideDetail();
		}
	}

	private void Switch_Loaded(object sender, RoutedEventArgs e)
	{
		_puswitch = sender as CheckBox;
	}

	private void CheckBox_Checked(object sender, RoutedEventArgs e)
	{
		if (IsLoaded)
		{
			UpdateList(resetPage: true);
		}
	}

	private void TbtnStar_Checked(object sender, RoutedEventArgs e)
	{
		if (_detailItem != null)
		{
			_detailItem.Star = TbtnStar.IsChecked == true;
		}
	}
}
