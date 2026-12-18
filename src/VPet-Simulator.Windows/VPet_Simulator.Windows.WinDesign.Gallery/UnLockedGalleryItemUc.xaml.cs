using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using LinePutScript.Localization.WPF;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows.WinDesign.Gallery;

public partial class UnLockedGalleryItemUc : UserControl, IComponentConnector
{
	public Photo Photo;

	private MainWindow mw;

	public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register("IsSelected", typeof(bool), typeof(UnLockedGalleryItemUc));

	public bool IsSelected
	{
		get
		{
			return (bool)GetValue(IsSelectedProperty);
		}
		set
		{
			SetValue(IsSelectedProperty, value);
		}
	}

	public UnLockedGalleryItemUc(Photo photo, MainWindow mw)
	{
		InitializeComponent();
		Photo = photo;
		this.mw = mw;
		cbDesc.ToolTip = (tbTitle.Text = photo.TranslateName);
		ToolTip = photo.Description.Translate();
		tbStar.IsChecked = photo.IsStar;
	}

	private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		mw.winGallery?.DisplayDetail(Photo);
	}

	private void ToggleButtonStar_CheckChanged(object sender, RoutedEventArgs e)
	{
		Photo.IsStar = tbStar.IsChecked == true;
	}

	private void this_Loaded(object sender, RoutedEventArgs e)
	{
		displayimage.Source = VPet_Simulator.Windows.Interface.Photo.ConvertToThumbnail(Photo.GetImage(mw), (int)(bbd.ActualWidth * 2.0), (int)(bbd.ActualHeight * 2.0));
	}
}
