using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Steamworks;
using Steamworks.Data;

namespace VPet_Simulator.Windows;

public partial class MPUserControl : Border, IComponentConnector
{
	private winMutiPlayer wmp;

	public MPFriends mpf;

	public Friend friend => mpf.friend;

	private Lobby lb => mpf.lb;

	public MPUserControl(winMutiPlayer wmp, MPFriends mpf)
	{
		InitializeComponent();
		this.wmp = wmp;
		this.mpf = mpf;
		Task.Run((Action)LoadInfo);
	}

	public void LoadInfo()
	{
		while (!mpf.Loaded)
		{
			Thread.Sleep(500);
		}
		Dispatcher.Invoke((Func<Task>)(async () =>
		{
			rPetName.Text = mpf.Core.Save.Name;
			hostName.Text = friend.Name;
			Steamworks.Data.Image? img = await friend.GetMediumAvatarAsync();
			uimg.Source = winMutiPlayer.ConvertToImageSource(img);
			info.Text = "Lv " + mpf.Core.Save.Level;
			if (lb.Owner.IsMe)
			{
				Kick.Visibility = Visibility.Visible;
			}
		}));
	}

	private void btn_ReSetLocal(object sender, RoutedEventArgs e)
	{
		mpf.ReSetLocal();
	}

	private void Kick_Click(object sender, RoutedEventArgs e)
	{
		lb.SetData("kick", friend.Id.Value.ToString());
	}
}
