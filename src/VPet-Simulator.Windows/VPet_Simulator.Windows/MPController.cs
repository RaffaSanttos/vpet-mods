using System;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using VPet_Simulator.Core;

namespace VPet_Simulator.Windows;

public class MPController : IController
{
	private readonly MPFriends mp;

	private readonly MainWindow mw;

	public bool RePositionActive { get; set; } = true;

	public double ZoomRatio => mw.Set.ZoomLevel;

	public int PressLength => mw.Set.PressLength;

	public bool EnableFunction => false;

	public int InteractionCycle => mw.Set.InteractionCycle;

	public bool AutoChangeWindow => mw.Set.AutoChangeWindow;

	public MPController(MPFriends mp, MainWindow mw)
	{
		this.mp = mp;
		this.mw = mw;
	}

	public double GetWindowsDistanceLeft()
	{
		return mp.Dispatcher.Invoke(() => mw.MWController.IsPrimaryScreen ? mp.Left : (mp.Left - (double)mw.MWController.ScreenBorder.X));
	}

	public double GetWindowsDistanceUp()
	{
		return mp.Dispatcher.Invoke(() => mw.MWController.IsPrimaryScreen ? mp.Top : (mp.Top - (double)mw.MWController.ScreenBorder.Y));
	}

	public double GetWindowsDistanceRight()
	{
		return mp.Dispatcher.Invoke(() => mw.MWController.IsPrimaryScreen ? (SystemParameters.PrimaryScreenWidth - mp.Left - mp.ActualWidth) : ((double)(mw.MWController.ScreenBorder.Width + mw.MWController.ScreenBorder.X) - mp.Left - mp.ActualWidth));
	}

	public double GetWindowsDistanceDown()
	{
		return mp.Dispatcher.Invoke(() => mw.MWController.IsPrimaryScreen ? (SystemParameters.PrimaryScreenHeight - mp.Top - mp.ActualHeight) : ((double)(mw.MWController.ScreenBorder.Height + mw.MWController.ScreenBorder.Y) - mp.Top - mp.ActualHeight));
	}

	public void MoveWindows(double X, double Y)
	{
		mp.Dispatcher.Invoke(() =>
		{
			mp.Left += X * ZoomRatio;
			mp.Top += Y * ZoomRatio;
		});
	}

	public void ShowSetting()
	{
	}

	public void ShowPanel()
	{
	}

	public void ResetPosition()
	{
		mp.Dispatcher.Invoke(() =>
		{
			if (GetWindowsDistanceUp() < -0.25 * mp.ActualHeight && GetWindowsDistanceDown() < SystemParameters.PrimaryScreenHeight)
			{
				MoveWindows(0.0, (0.0 - GetWindowsDistanceUp()) / ZoomRatio);
			}
			else if (GetWindowsDistanceDown() < -0.25 * mp.ActualHeight && GetWindowsDistanceUp() < SystemParameters.PrimaryScreenHeight)
			{
				MoveWindows(0.0, GetWindowsDistanceDown() / ZoomRatio);
			}
			if (GetWindowsDistanceLeft() < -0.25 * mp.ActualWidth && GetWindowsDistanceRight() < SystemParameters.PrimaryScreenWidth)
			{
				MoveWindows((0.0 - GetWindowsDistanceLeft()) / ZoomRatio, 0.0);
			}
			else if (GetWindowsDistanceRight() < -0.25 * mp.ActualWidth && GetWindowsDistanceLeft() < SystemParameters.PrimaryScreenWidth)
			{
				MoveWindows(GetWindowsDistanceRight() / ZoomRatio, 0.0);
			}
		});
	}

	public bool CheckPosition()
	{
		return mp.Dispatcher.Invoke(() => (GetWindowsDistanceUp() < -0.25 * mp.ActualHeight && GetWindowsDistanceDown() < SystemParameters.PrimaryScreenHeight) || (GetWindowsDistanceDown() < -0.25 * mp.ActualHeight && GetWindowsDistanceUp() < SystemParameters.PrimaryScreenHeight) || (GetWindowsDistanceLeft() < -0.25 * mp.ActualWidth && GetWindowsDistanceRight() < SystemParameters.PrimaryScreenWidth) || (GetWindowsDistanceRight() < -0.25 * mp.ActualWidth && GetWindowsDistanceLeft() < SystemParameters.PrimaryScreenWidth));
	}

	public bool IfInActivateScreen()
	{
		try
		{
			if (mp.Dispatcher.HasShutdownStarted || mp.Dispatcher.HasShutdownFinished)
			{
				return false;
			}
		}
		catch
		{
		}
		return mp.Dispatcher.Invoke(() =>
		{
			try
			{
				Screen screen = Screen.FromHandle(new WindowInteropHelper(mp).Handle);
				Screen[] allScreens = Screen.AllScreens;
				for (int i = 0; i < allScreens.Length; i++)
				{
					if (allScreens[i].DeviceName == screen.DeviceName && i == mw.Set.GameScreenIndex)
					{
						return true;
					}
				}
				return false;
			}
			catch (Exception)
			{
				return true;
			}
		});
	}

	public void SetNowScreenActivate()
	{
	}
}
