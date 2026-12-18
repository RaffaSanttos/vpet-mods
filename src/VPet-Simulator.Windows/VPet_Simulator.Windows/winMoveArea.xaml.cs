using System;
using System.Drawing;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Markup;
using Panuon.WPF.UI;

namespace VPet_Simulator.Windows;

public partial class winMoveArea : WindowX, IComponentConnector
{
	private MainWindow mw;

	public winMoveArea(MainWindow mw)
	{
		InitializeComponent();
		this.mw = mw;
	}

	private void Grid_PreviewMouseDown(object sender, MouseButtonEventArgs e)
	{
		DragMove();
	}

	private void Save_Click(object sender, RoutedEventArgs e)
	{
		MWController obj = mw.Core.Controller as MWController;
		Rectangle screenBorder;
		if (WindowState == WindowState.Maximized)
		{
			if (winGameSetting.leftGetter == null)
			{
				winGameSetting.leftGetter = typeof(Window).GetField("_actualLeft", BindingFlags.Instance | BindingFlags.NonPublic);
			}
			if (winGameSetting.topGetter == null)
			{
				winGameSetting.topGetter = typeof(Window).GetField("_actualTop", BindingFlags.Instance | BindingFlags.NonPublic);
			}
			int x = Convert.ToInt32(winGameSetting.leftGetter?.GetValue(this));
			int y = Convert.ToInt32(winGameSetting.topGetter?.GetValue(this));
			screenBorder = new Rectangle(x, y, (int)ActualWidth, (int)ActualHeight);
		}
		else
		{
			screenBorder = new Rectangle((int)Left, (int)Top, (int)Width, (int)Height);
		}
		obj.ScreenBorder = screenBorder;
		mw.winSetting.UpdateMoveAreaText();
		Close();
	}

	private void Close_Click(object sender, RoutedEventArgs e)
	{
		Close();
	}
}
