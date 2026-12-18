using System;
using System.Drawing;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media;
using VPet_Simulator.Core;

namespace VPet_Simulator.Windows;

public class MWController : IController
{
	private readonly MainWindow mw;

	private Rectangle _screenBorder;

	private bool _isPrimaryScreen = true;

	public bool IsPrimaryScreen
	{
		get
		{
			return _isPrimaryScreen;
		}
		private set
		{
			_isPrimaryScreen = value;
			mw.Set.MoveAreaDefault = value;
		}
	}

	public Rectangle ScreenBorder
	{
		get
		{
			return _screenBorder;
		}
		set
		{
			_screenBorder = value;
			mw.Set.MoveArea = value;
			IsPrimaryScreen = false;
		}
	}

	public bool RePositionActive { get; set; } = true;

	public double ZoomRatio => mw.Set.ZoomLevel;

	public int PressLength => mw.Set.PressLength;

	public bool EnableFunction => mw.Set.EnableFunction;

	public int InteractionCycle => mw.Set.InteractionCycle;

	public bool AutoChangeWindow => mw.Set.AutoChangeWindow;

	public MWController(MainWindow mw)
	{
		this.mw = mw;
		_isPrimaryScreen = mw.Set.MoveAreaDefault;
		_screenBorder = mw.Set.MoveArea;
	}

	public void ResetScreenBorder()
	{
		IsPrimaryScreen = true;
	}

	private static Screen[]? _cachedScreens;

	private static long _lastScreensTick;

	private static Screen[] GetCachedScreens()
	{
		long now = Environment.TickCount64;
		if (_cachedScreens == null || now - _lastScreensTick > 5000)
		{
			_cachedScreens = Screen.AllScreens;
			_lastScreensTick = now;
		}
		return _cachedScreens;
	}

	public double GetWindowsDistanceLeft()
	{
		if (mw.Dispatcher.CheckAccess())
		{
			return IsPrimaryScreen ? mw.Left : (mw.Left - (double)ScreenBorder.X);
		}
		return mw.Dispatcher.Invoke(() => IsPrimaryScreen ? mw.Left : (mw.Left - (double)ScreenBorder.X));
	}

	public double GetWindowsDistanceUp()
	{
		if (mw.Dispatcher.CheckAccess())
		{
			return IsPrimaryScreen ? mw.Top : (mw.Top - (double)ScreenBorder.Y);
		}
		return mw.Dispatcher.Invoke(() => IsPrimaryScreen ? mw.Top : (mw.Top - (double)ScreenBorder.Y));
	}

	public double GetWindowsDistanceRight()
	{
		if (mw.Dispatcher.CheckAccess())
		{
			return IsPrimaryScreen ? (SystemParameters.PrimaryScreenWidth - mw.Left - mw.ActualWidth) : ((double)(ScreenBorder.Width + ScreenBorder.X) - mw.Left - mw.ActualWidth);
		}
		return mw.Dispatcher.Invoke(() => IsPrimaryScreen ? (SystemParameters.PrimaryScreenWidth - mw.Left - mw.ActualWidth) : ((double)(ScreenBorder.Width + ScreenBorder.X) - mw.Left - mw.ActualWidth));
	}

	public double GetWindowsDistanceDown()
	{
		if (mw.Dispatcher.CheckAccess())
		{
			return IsPrimaryScreen ? (SystemParameters.PrimaryScreenHeight - mw.Top - mw.ActualHeight) : ((double)(ScreenBorder.Height + ScreenBorder.Y) - mw.Top - mw.ActualHeight);
		}
		return mw.Dispatcher.Invoke(() => IsPrimaryScreen ? (SystemParameters.PrimaryScreenHeight - mw.Top - mw.ActualHeight) : ((double)(ScreenBorder.Height + ScreenBorder.Y) - mw.Top - mw.ActualHeight));
	}

	public void MoveWindows(double X, double Y)
	{
		if (mw.Dispatcher.CheckAccess())
		{
			mw.Left += X * ZoomRatio;
			mw.Top += Y * ZoomRatio;
			return;
		}
		mw.Dispatcher.Invoke(() =>
		{
			mw.Left += X * ZoomRatio;
			mw.Top += Y * ZoomRatio;
		});
	}

	public bool IfInActivateScreen()
	{
		try
		{
			if (mw.Dispatcher.HasShutdownStarted || mw.Dispatcher.HasShutdownFinished)
			{
				return false;
			}
			if (mw.winSetting != null && mw.winSetting.Visibility == Visibility.Visible)
			{
				return false;
			}
			if (mw.winBetterBuy != null && mw.winBetterBuy.Visibility == Visibility.Visible)
			{
				return false;
			}
			if (mw.winWorkMenu != null && mw.winWorkMenu.Visibility == Visibility.Visible)
			{
				return false;
			}
			if (mw.winMutiPlayer != null && mw.winMutiPlayer.Visibility == Visibility.Visible)
			{
				return false;
			}
			for (int i = 0; i < mw.Windows.Count; i++)
			{
				if (mw.Windows[i] != null && mw.Windows[i].Visibility == Visibility.Visible)
				{
					return false;
				}
			}
		}
		catch
		{
		}
		return mw.Dispatcher.Invoke(() =>
		{
			try
			{
				Screen screen = Screen.FromHandle(new WindowInteropHelper(mw).Handle);
				Screen[] allScreens = GetCachedScreens();
				for (int j = 0; j < allScreens.Length; j++)
				{
					if (allScreens[j].DeviceName == screen.DeviceName && j == mw.Set.GameScreenIndex)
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
		mw.Dispatcher.Invoke(() =>
		{
			if (mw.IsLoaded && (mw.winSetting == null || mw.winSetting.Visibility != Visibility.Visible) && (mw.winBetterBuy == null || mw.winBetterBuy.Visibility != Visibility.Visible) && (mw.winWorkMenu == null || mw.winWorkMenu.Visibility != Visibility.Visible) && (mw.winMutiPlayer == null || mw.winMutiPlayer.Visibility != Visibility.Visible))
			{
				WindowInteropHelper windowInteropHelper = new WindowInteropHelper(mw);
				Screen screen = Screen.FromHandle(windowInteropHelper.Handle);
				HwndSource hwndSource = HwndSource.FromHwnd(windowInteropHelper.Handle);
				Rectangle screenBorder;
				if (hwndSource?.CompositionTarget != null)
				{
					Matrix transformToDevice = hwndSource.CompositionTarget.TransformToDevice;
					screenBorder = new Rectangle((int)((double)screen.Bounds.X / transformToDevice.M11), (int)((double)screen.Bounds.Y / transformToDevice.M22), (int)((double)screen.Bounds.Width / transformToDevice.M11), (int)((double)screen.Bounds.Height / transformToDevice.M22));
				}
				else
				{
					screenBorder = new Rectangle(screen.Bounds.X, screen.Bounds.Y, screen.Bounds.Width, screen.Bounds.Height);
				}
				ScreenBorder = screenBorder;
				Screen[] allScreens = Screen.AllScreens;
				for (int i = 0; i < allScreens.Length; i++)
				{
					if (allScreens[i].DeviceName == screen.DeviceName)
					{
						mw.Set.GameScreenIndex = i;
						break;
					}
				}
			}
		});
	}

	public void ShowSetting()
	{
		mw.Topmost = false;
		mw.ShowSetting();
	}

	public void ShowPanel()
	{
		new winCharacterPanel(mw).Show();
	}

	public void ResetPosition()
	{
		mw.Dispatcher.Invoke(() =>
		{
			if (GetWindowsDistanceUp() < -0.25 * mw.ActualHeight && GetWindowsDistanceDown() < SystemParameters.PrimaryScreenHeight)
			{
				MoveWindows(0.0, (0.0 - GetWindowsDistanceUp()) / ZoomRatio);
			}
			else if (GetWindowsDistanceDown() < -0.25 * mw.ActualHeight && GetWindowsDistanceUp() < SystemParameters.PrimaryScreenHeight)
			{
				MoveWindows(0.0, GetWindowsDistanceDown() / ZoomRatio);
			}
			if (GetWindowsDistanceLeft() < -0.25 * mw.ActualWidth && GetWindowsDistanceRight() < SystemParameters.PrimaryScreenWidth)
			{
				MoveWindows((0.0 - GetWindowsDistanceLeft()) / ZoomRatio, 0.0);
			}
			else if (GetWindowsDistanceRight() < -0.25 * mw.ActualWidth && GetWindowsDistanceLeft() < SystemParameters.PrimaryScreenWidth)
			{
				MoveWindows(GetWindowsDistanceRight() / ZoomRatio, 0.0);
			}
		});
	}

	public bool CheckPosition()
	{
		return mw.Dispatcher.Invoke(() => (GetWindowsDistanceUp() < -0.25 * mw.ActualHeight && GetWindowsDistanceDown() < SystemParameters.PrimaryScreenHeight) || (GetWindowsDistanceDown() < -0.25 * mw.ActualHeight && GetWindowsDistanceUp() < SystemParameters.PrimaryScreenHeight) || (GetWindowsDistanceLeft() < -0.25 * mw.ActualWidth && GetWindowsDistanceRight() < SystemParameters.PrimaryScreenWidth) || (GetWindowsDistanceRight() < -0.25 * mw.ActualWidth && GetWindowsDistanceLeft() < SystemParameters.PrimaryScreenWidth));
	}
}
