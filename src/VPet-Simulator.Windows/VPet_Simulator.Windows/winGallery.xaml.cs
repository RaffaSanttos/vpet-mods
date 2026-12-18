using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media.Imaging;
using LinePutScript.Localization.WPF;
using Microsoft.Win32;
using Panuon.WPF;
using Panuon.WPF.UI;
using VPet_Simulator.Windows.Interface;
using VPet_Simulator.Windows.WinDesign.Gallery;
using WpfAnimatedGif;

namespace VPet_Simulator.Windows;

public partial class winGallery : WindowX, IComponentConnector, IStyleConnector
{
	private TextBox? _searchTextBox;

	private MainWindow mw;

	private int _columns;

	private int _rows;

	private bool process;

	private Photo? nowphoto;

	public winGallery(MainWindow mw)
	{
		InitializeComponent();
		this.mw = mw;
		mw.CheckGalleryUnlock();
		IEnumerable<string> itemsSource = from item in mw.Photos.SelectMany((Photo p) => p.TagsTrans)
			group item by item into @group
			select new
			{
				Item = @group.Key,
				Count = @group.Count()
			} into x
			orderby x.Count descending
			select x.Item;
		ToggleButtonGroupTags.ItemsSource = itemsSource;
	}

	private void Window_Closed(object sender, EventArgs e)
	{
		mw.winGallery = null;
	}

	private void Button_Loaded(object sender, RoutedEventArgs e)
	{
		((Button)sender).Content = "照片图库".Translate() + mw.PrefixSave;
	}

	private void BtnSearch_Click(object sender, RoutedEventArgs e)
	{
		RefreshList();
	}

	private void TbTitleSearch_Loaded(object? sender, RoutedEventArgs e)
	{
		_searchTextBox = sender as TextBox;
		RefreshList();
	}

	public void Search(string search)
	{
		process = true;
		_searchTextBox.Text = search;
		ToggleButton toggleButtonIllustration = ToggleButtonIllustration;
		bool? isChecked = (ToggleButtonThumbnail.IsChecked = true);
		toggleButtonIllustration.IsChecked = isChecked;
		ToggleButtonLocked.IsChecked = false;
		ToggleButtonUnlocked.IsChecked = true;
		CheckBoxFavorite.IsChecked = false;
		ToggleButtonGroupTags.SelectedItems.Clear();
		OrderBox.SelectedIndex = 2;
		pagination.CurrentPage = 1;
		bool isMaskVisible = (IsOverlayerVisible = false);
		IsMaskVisible = isMaskVisible;
		process = false;
		RefreshList();
	}

	private void ToggleButtonGroupTags_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		RefreshList();
	}

	private void ToggleButtonSearchParameters_CheckChanged(object sender, RoutedEventArgs e)
	{
		RefreshList();
	}

	public void RefreshList()
	{
		if (!IsLoaded || process)
		{
			return;
		}
		process = true;
		AutoUniformGridImages.Children.Clear();
		string[] searchTerms = (_searchTextBox?.Text ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		bool isIllustrationChecked = ToggleButtonIllustration.IsChecked == true || ToggleButtonThumbnail.IsChecked == false;
		bool isThumbnailChecked = ToggleButtonThumbnail.IsChecked == true || ToggleButtonIllustration.IsChecked == false;
		bool num = ToggleButtonLocked.IsChecked == true || ToggleButtonUnlocked.IsChecked == false;
		bool flag = ToggleButtonUnlocked.IsChecked == true || ToggleButtonLocked.IsChecked == false;
		bool isFavoriteChecked = CheckBoxFavorite.IsChecked == true;
		IEnumerable<string> selectedTags = ToggleButtonGroupTags.SelectedItems.Cast<string>();
		List<Photo> list = new List<Photo>();
		if (num)
		{
			List<Photo> collection = mw.Photos.FindAll((Photo p) => !p.IsUnlock && (!isFavoriteChecked || p.IsStar) && (isIllustrationChecked || p.Type != Photo.PhotoType.Illustration) && (isThumbnailChecked || p.Type != Photo.PhotoType.Thumbnail) && (!selectedTags.Any() || selectedTags.All((string st) => p.TagsTrans.Contains(st))) && (searchTerms.Length == 0 || searchTerms.Any((string term) => p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) || p.Description.Contains(term, StringComparison.OrdinalIgnoreCase) || p.TranslateName.Contains(term, StringComparison.OrdinalIgnoreCase) || p.Description.Translate().Contains(term, StringComparison.OrdinalIgnoreCase))));
			list.AddRange(collection);
		}
		if (flag)
		{
			List<Photo> collection2 = mw.Photos.FindAll((Photo p) => p.IsUnlock && (!isFavoriteChecked || p.IsStar) && (isIllustrationChecked || p.Type != Photo.PhotoType.Illustration) && (isThumbnailChecked || p.Type != Photo.PhotoType.Thumbnail) && (!selectedTags.Any() || selectedTags.All((string st) => p.TagsTrans.Contains(st))) && (searchTerms.Length == 0 || searchTerms.Any((string term) => p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) || p.Description.Contains(term, StringComparison.OrdinalIgnoreCase) || p.TranslateName.Contains(term, StringComparison.OrdinalIgnoreCase) || p.Description.Translate().Contains(term, StringComparison.OrdinalIgnoreCase))));
			list.AddRange(collection2);
		}
		switch (OrderBox.SelectedIndex)
		{
		case 1:
			list = list.OrderBy((Photo p) => p.TranslateName).ToList();
			break;
		case 2:
			list = list.OrderByDescending((Photo p) => p.PlayerInfo?.UnlockTime ?? DateTime.MinValue).ToList();
			break;
		}
		int num2 = Enumerable.Count(list);
		int num3 = _rows * _columns;
		pagination.MaxPage = (int)Math.Ceiling((double)num2 * 1.0 / (double)num3);
		int num4 = Math.Max(0, Math.Min(pagination.MaxPage, pagination.CurrentPage) - 1);
		pagination.CurrentPage = num4 + 1;
		list = list.Skip(num4 * num3).Take(num3).ToList();
		foreach (Photo item in list)
		{
			if (item.IsUnlock)
			{
				UnLockedGalleryItemUc element = new UnLockedGalleryItemUc(item, mw);
				AutoUniformGridImages.Children.Add(element);
			}
			else
			{
				LockedGalleryItemUc element2 = new LockedGalleryItemUc(item, mw);
				AutoUniformGridImages.Children.Add(element2);
			}
		}
		BorderEmpty.Visibility = ((AutoUniformGridImages.Children.Count != 0) ? Visibility.Collapsed : Visibility.Visible);
		process = false;
	}

	public void DisplayDetail(Photo photo)
	{
		nowphoto = photo;
		LablePhotoLoading.Visibility = Visibility.Visible;
		TextBlockPhotoDetailTitle.Text = photo.TranslateName;
		TextBlockPhotoDetailDescription.Text = "解锁时间".Translate() + ": " + photo.PlayerInfo.UnlockTime.ToString() + "\n" + photo.Description.Translate();
		IsMaskVisible = true;
		IsOverlayerVisible = true;
		if (photo.Type == Photo.PhotoType.Illustration)
		{
			DisplayGrid.Margin = new Thickness(50.0, 40.0, 50.0, 40.0);
		}
		else
		{
			DisplayGrid.Margin = new Thickness(150.0, 120.0, 150.0, 120.0);
		}
		Task.Run(() =>
		{
			BitmapImage img = photo.GetGifImage(mw);
			Dispatcher.Invoke(() =>
			{
				ImageBehavior.SetAnimatedSource(ImagePhotoDetail, img);
				LablePhotoLoading.Visibility = Visibility.Collapsed;
			});
		});
	}

	private void BorderOutDetail_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		IsMaskVisible = false;
		IsOverlayerVisible = false;
	}

	private void ButtonClose_Click(object sender, RoutedEventArgs e)
	{
		IsMaskVisible = false;
		IsOverlayerVisible = false;
	}

	private void ButtonCopy_Click(object sender, RoutedEventArgs e)
	{
		if (nowphoto != null)
		{
			nowphoto.CopyImageToClipboard(mw);
			Toast("已复制图片！".Translate(), MessageBoxIcon.Info);
		}
	}

	private void ButtonSave_Click(object sender, RoutedEventArgs e)
	{
		if (nowphoto == null)
		{
			return;
		}
		SaveFileDialog dialog = new SaveFileDialog();
		string text = nowphoto.Path.Split('.').Last();
		dialog.FileName = nowphoto.FilePath();
		dialog.Filter = text + "|*." + text;
		if (dialog.ShowDialog() != true)
		{
			return;
		}
		Task.Run(() =>
		{
			nowphoto.SaveAs(mw, dialog.FileName);
			Dispatcher.Invoke(() =>
			{
				Toast("已保存图片！".Translate(), MessageBoxIcon.Info);
			});
		});
	}

	private void ButtonExportAll_Click(object sender, RoutedEventArgs e)
	{
		List<Photo> selectedPhotos = mw.Photos.FindAll((Photo p) => p.IsUnlock);
		if (selectedPhotos.Count == 0)
		{
			Toast("当前没有解锁任何图片！".Translate(), MessageBoxIcon.Error);
			return;
		}
		OpenFolderDialog dialog = new OpenFolderDialog();
		if (dialog.ShowDialog() != true)
		{
			return;
		}
		Task.Run(() =>
		{
			foreach (Photo item in selectedPhotos)
			{
				item.SaveAs(mw, item.FilePath(dialog.FolderName));
			}
			Dispatcher.Invoke(() =>
			{
				Toast("已导出全部解锁的图片！".Translate(), MessageBoxIcon.Info);
			});
		});
	}

	private void ButtonExportSele_Click(object sender, RoutedEventArgs e)
	{
		List<Photo> list = new List<Photo>();
		foreach (object child in AutoUniformGridImages.Children)
		{
			if (child is UnLockedGalleryItemUc { IsSelected: not false } unLockedGalleryItemUc)
			{
				list.Add(unLockedGalleryItemUc.Photo);
			}
		}
		if (list.Count == 0)
		{
			Toast("当前没有选中任何图片！".Translate(), MessageBoxIcon.Error);
			return;
		}
		if (list.Count == 1)
		{
			SaveFileDialog dialog = new SaveFileDialog();
			nowphoto = list[0];
			string text = nowphoto.Path.Split('.').Last();
			dialog.FileName = nowphoto.FilePath();
			dialog.Filter = text + "|*." + text;
			if (dialog.ShowDialog() != true)
			{
				return;
			}
			Task.Run(() =>
			{
				nowphoto.SaveAs(mw, dialog.FileName);
				Dispatcher.Invoke(() =>
				{
					Toast("已保存图片！".Translate(), MessageBoxIcon.Info);
				});
			});
			return;
		}
		OpenFolderDialog openFolderDialog = new OpenFolderDialog();
		if (openFolderDialog.ShowDialog() != true)
		{
			return;
		}
		foreach (Photo item in list)
		{
			item.SaveAs(mw, item.FilePath(openFolderDialog.FolderName));
		}
		Toast("已导出选中的图片！".Translate(), MessageBoxIcon.Info);
	}

	private void Pagination_CurrentPageChanged(object sender, SelectedValueChangedRoutedEventArgs<int> e)
	{
		RefreshList();
	}

	private void AutoUniformGridImages_Changed(object sender, RoutedEventArgs e)
	{
		AutoUniformGrid obj = e.OriginalSource as AutoUniformGrid;
		int columns = obj.Columns;
		int rows = obj.Rows;
		bool flag = false;
		if (columns != _columns)
		{
			_columns = columns;
			flag = true;
		}
		if (rows != _rows)
		{
			_rows = rows;
			flag = true;
		}
		if (flag)
		{
			RefreshList();
		}
	}

	private void CheckBoxALL_Checked(object sender, RoutedEventArgs e)
	{
		bool valueOrDefault = CheckBoxALL.IsChecked == true;
		foreach (object child in AutoUniformGridImages.Children)
		{
			if (child is UnLockedGalleryItemUc unLockedGalleryItemUc)
			{
				unLockedGalleryItemUc.IsSelected = valueOrDefault;
			}
		}
	}
}
