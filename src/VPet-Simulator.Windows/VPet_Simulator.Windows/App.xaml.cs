using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using LinePutScript.Localization.WPF;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows;

public partial class App : Application
{
	private HashSet<string> ErrorReport = new HashSet<string>();

	public static string[] Args { get; set; } = Array.Empty<string>();

	public static List<string> MutiSaves { get; set; } = new List<string>();

	public static List<MainWindow> MainWindows { get; set; } = new List<MainWindow>();

	public static HashSet<string> MODType { get; set; } = new HashSet<string>();

	public App()
	{
		Environment.CurrentDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
		DispatcherUnhandledException += (object s, DispatcherUnhandledExceptionEventArgs e) =>
		{
			e.Handled = true;
			UnhandledException(e.Exception, isFatality: false);
		};
		AppDomain.CurrentDomain.UnhandledException += (object s, UnhandledExceptionEventArgs e) =>
		{
			UnhandledException(e.ExceptionObject as Exception, isFatality: true);
		};
	}

	protected override void OnStartup(StartupEventArgs e)
	{
		Args = e.Args;
		if (File.Exists(ExtensionValue.BaseDirectory + "\\Setting-.lps"))
		{
			File.Delete(ExtensionValue.BaseDirectory + "\\Setting-.lps");
		}
		FileInfo[] files = new DirectoryInfo(ExtensionValue.BaseDirectory).GetFiles("Setting*.lps");
		for (int i = 0; i < files.Length; i++)
		{
			string text = files[i].Name.Substring(7).Trim('-');
			MutiSaves.Add(text.Substring(0, text.Length - 4));
		}
		if (MutiSaves.Count == 0)
		{
			MutiSaves.Add("");
		}
		if (!Args.Any((string x) => x.Contains("prefix")))
		{
			FileInfo fileInfo = new DirectoryInfo(ExtensionValue.BaseDirectory).GetFiles("startup_*").FirstOrDefault();
			if (fileInfo != null)
			{
				string text2 = fileInfo.Name.Substring(8);
				List<string> list = Args.ToList();
				list.Add("prefix#" + text2 + ":|");
				Args = list.ToArray();
			}
		}
	}

	private void UnhandledException(Exception e, bool isFatality)
	{
		string text = e.ToString();
		if (ErrorReport.Contains(text))
		{
			return;
		}
		ErrorReport.Add(text);
		if (text.Contains("MainWindow.Close") || text.Contains("System.Windows.Window.DragMove") || text.Contains("winConsole"))
		{
			return;
		}
		if (!isFatality && MainWindow != null && ((MainWindow)MainWindow).GameSavesData?.GameSave != null && (((MainWindow)MainWindow).GameSavesData.GameSave.Money > 2147483647.0 || ((MainWindow)MainWindow).GameSavesData.GameSave.Exp > 2147483647.0) && ((text.ToLowerInvariant().Contains("value") && text.ToLowerInvariant().Contains("nan")) || text.Contains("System.OverflowException") || text.Contains("System.DivideByZeroException")))
		{
			MessageBox.Show("由于修改游戏数据导致数据溢出,存档可能会出错\n开发者提醒您请不要使用过于超模的MOD".Translate());
			return;
		}
		if (text.Contains("System.IO.FileNotFoundException") && text.Contains("cache"))
		{
			MessageBox.Show("缓存被其他软件删除,游戏无法继续运行\n请重启游戏重新生成缓存".Translate());
			return;
		}
		if (text.Contains("0x80070008"))
		{
			MessageBox.Show("游戏内存不足,请修改设置中渲染分辨率以便降低内存使用".Translate());
			return;
		}
		if (text.Contains("UnauthorizedAccessException"))
		{
			MessageBox.Show("游戏权限不足,无法写入游戏存档和设置,请检查设置文件是否被其他软件占用".Translate());
			return;
		}
		if (text.Contains("VPet.Plugin"))
		{
			string text2 = text.Split('\n').First((string x) => x.Contains("VPet.Plugin"));
			text2 = text2.Substring(text2.IndexOf("VPet.Plugin") + 12).Split('.')[0];
			MessageBox.Show("游戏发生错误,可能是".Translate() + "MOD(" + text2.Translate() + ")" + "导致的\n如有可能请发送 错误信息截图和引发错误之前的操作给相应MOD作者\n感谢您对MOD开发的支持\n".Translate() + text, "游戏发生错误,可能是".Translate() + text2);
			return;
		}
		foreach (string item in MODType)
		{
			if (text.Contains(item))
			{
				string text3 = item.Split('.').Last();
				MessageBox.Show("游戏发生错误,可能是".Translate() + "MOD(" + item + ")" + "导致的\n如有可能请发送 错误信息截图和引发错误之前的操作给相应MOD作者\n感谢您对MOD开发的支持\n".Translate() + text, "游戏发生错误,可能是".Translate() + text3);
				return;
			}
		}
		string text4 = "游戏发生错误,可能是".Translate() + (string.IsNullOrWhiteSpace(CoreMOD.NowLoading) ? "游戏或者MOD".Translate() : ("MOD(" + CoreMOD.NowLoading + ")")) + "导致的\n如有可能请发送 错误信息截图和引发错误之前的操作 给开发者:service@exlb.net\n感谢您对游戏开发的支持\n".Translate() + text;
		if (isFatality || MainWindow == null)
		{
			MessageBox.Show(text4, "游戏致命性错误".Translate());
		}
		else
		{
			new winReport((MainWindow)MainWindow, text4).Show();
		}
	}
}
