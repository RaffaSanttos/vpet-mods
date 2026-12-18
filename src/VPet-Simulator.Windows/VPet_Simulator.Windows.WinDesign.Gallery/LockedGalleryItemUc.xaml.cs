using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using LinePutScript.Localization.WPF;
using Panuon.WPF.UI;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows.WinDesign.Gallery;

public partial class LockedGalleryItemUc : UserControl, IComponentConnector
{
	private Photo Photo;

	private MainWindow mw;

	public LockedGalleryItemUc(Photo photo, MainWindow mw)
	{
		InitializeComponent();
		Photo = photo;
		this.mw = mw;
		tbTitle.Text = photo.TranslateName;
		string text = photo.UnlockAble.CheckReason(mw.GameSavesData);
		unlocktext.Text = text;
		if (Photo.UnlockAble.SellPrice > 0)
		{
			if (Photo.UnlockAble.SellBoth)
			{
				if (Photo.UnlockAble.Check(mw.GameSavesData))
				{
					btnCan.Visibility = Visibility.Visible;
					rAnd.Text = "并".Translate();
					clmoney.Text = convertk(photo.UnlockAble.SellPrice);
				}
				else
				{
					btnCannot.Visibility = Visibility.Visible;
					nlmoney.Text = convertk(photo.UnlockAble.SellPrice);
				}
				ToolTip = "花费${0} 并 满足以下条件:".Translate(photo.UnlockAble.SellPrice) + "\n" + text;
			}
			else
			{
				btnCan.Visibility = Visibility.Visible;
				clmoney.Text = convertk(photo.UnlockAble.SellPrice);
				ToolTip = "花费${0} 或 满足以下条件:".Translate(photo.UnlockAble.SellPrice) + "\n" + text;
				rAnd.Text = "或".Translate();
			}
		}
		else
		{
			ToolTip = text;
		}
	}

	private string convertk(double price)
	{
		if (price < 100000.0)
		{
			return price.ToString("N0");
		}
		return (price / 1000.0).ToString("N0") + "k";
	}

	private void Button_Click(object sender, RoutedEventArgs e)
	{
		if (mw.GameSavesData.GameSave.Money < (double)Photo.UnlockAble.SellPrice)
		{
			mw.winGallery.Toast("金钱不足".Translate() + " " + convertk(Photo.UnlockAble.SellPrice), MessageBoxIcon.Warning);
			return;
		}
		mw.GameSavesData.GameSave.Money -= Photo.UnlockAble.SellPrice;
		Photo.Unlock(mw);
		int index = mw.winGallery.AutoUniformGridImages.Children.IndexOf(this);
		mw.winGallery.AutoUniformGridImages.Children.Remove(this);
		mw.winGallery.AutoUniformGridImages.Children.Insert(index, new UnLockedGalleryItemUc(Photo, mw));
		mw.winGallery.Toast("已解锁".Translate() + " " + Photo.TranslateName, MessageBoxIcon.Info);
	}

	private void this_Loaded(object sender, RoutedEventArgs e)
	{
		displayimage.Source = VPet_Simulator.Windows.Interface.Photo.ConvertToGrayScale(VPet_Simulator.Windows.Interface.Photo.ConvertToThumbnail(Photo.GetImage(mw), (int)(bbd.ActualWidth * 2.0), (int)(bbd.ActualHeight * 2.0)));
	}
}
