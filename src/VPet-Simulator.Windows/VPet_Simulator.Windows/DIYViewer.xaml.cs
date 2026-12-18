using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using LinePutScript;
using LinePutScript.Localization.WPF;
using Microsoft.Win32;

namespace VPet_Simulator.Windows;

public partial class DIYViewer : UserControl, IComponentConnector
{
	private bool ReadKeyPress;

	public DIYViewer()
	{
		InitializeComponent();
		TextName.ContextMenu = ContextMenu;
		TextContent.ContextMenu = ContextMenu;
	}

	public DIYViewer(Sub sub)
	{
		InitializeComponent();
		TextName.ContextMenu = ContextMenu;
		TextContent.ContextMenu = ContextMenu;
		TextName.Text = sub.Name;
		TextContent.Text = sub.Info;
	}

	private void TextBox_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		if (!ReadKeyPress)
		{
			return;
		}
		bool flag = false;
		string text = "";
		if (TextContent.Text.EndsWith(")"))
		{
			flag = true;
			TextContent.Text = TextContent.Text.Substring(0, TextContent.Text.Length - 1);
			text = TextContent.Text.Split('(')[0];
		}
		switch (e.Key)
		{
		case Key.Back:
			TextContent.AppendText("{BS}");
			break;
		case Key.Tab:
		case Key.Return:
		case Key.Capital:
		case Key.Space:
		case Key.Prior:
		case Key.Next:
		case Key.End:
		case Key.Home:
		case Key.Left:
		case Key.Up:
		case Key.Right:
		case Key.Down:
		case Key.Insert:
		case Key.Delete:
		case Key.Help:
		case Key.Multiply:
		case Key.Add:
		case Key.Subtract:
		case Key.Divide:
		case Key.F1:
		case Key.F2:
		case Key.F3:
		case Key.F4:
		case Key.F5:
		case Key.F6:
		case Key.F7:
		case Key.F8:
		case Key.F9:
		case Key.F10:
		case Key.F11:
		case Key.F12:
		case Key.F13:
		case Key.F14:
		case Key.F15:
		case Key.F16:
		case Key.NumLock:
			TextContent.AppendText("{" + e.Key.ToString().ToUpperInvariant() + "}");
			break;
		case Key.Escape:
			TextContent.AppendText("{ESC}");
			break;
		case Key.Snapshot:
			TextContent.AppendText("{PRTSC}");
			break;
		case Key.LeftCtrl:
		case Key.RightCtrl:
			if (!text.Contains("^"))
			{
				text += "^";
			}
			break;
		case Key.LeftAlt:
		case Key.RightAlt:
		case Key.System:
			if (!text.Contains("%"))
			{
				text += "%";
			}
			break;
		case Key.LeftShift:
		case Key.RightShift:
			if (!text.Contains("+"))
			{
				text += "+";
			}
			break;
		case Key.OemComma:
			TextContent.AppendText(",");
			break;
		case Key.OemPeriod:
			TextContent.AppendText(".");
			break;
		case Key.Oem2:
			TextContent.AppendText("/");
			break;
		case Key.OemMinus:
			TextContent.AppendText("-");
			break;
		case Key.OemPlus:
			TextContent.AppendText("+");
			break;
		case Key.Oem3:
			TextContent.AppendText("`");
			break;
		case Key.Oem5:
			TextContent.AppendText("|");
			break;
		case Key.D0:
		case Key.D1:
		case Key.D2:
		case Key.D3:
		case Key.D4:
		case Key.D5:
		case Key.D6:
		case Key.D7:
		case Key.D8:
		case Key.D9:
			TextContent.AppendText(e.Key.ToString().Substring(1));
			break;
		default:
			TextContent.AppendText(e.Key.ToString());
			break;
		case Key.LWin:
		case Key.RWin:
			break;
		}
		if (flag)
		{
			TextContent.Text = text + "(" + TextContent.Text.Split('(')[1] + ")";
		}
		else if (text.Length != 0)
		{
			TextContent.Text = text + "(" + TextContent.Text + ")";
		}
		e.Handled = true;
	}

	private void MenuItem_Click(object sender, RoutedEventArgs e)
	{
		bool flag = (ReadKeyPress = ((MenuItem)sender).IsChecked);
		TextContent.AcceptsReturn = flag;
		TextContent.AcceptsTab = flag;
	}

	public Sub ToSub()
	{
		return new Sub(TextName.Text, TextContent.Text);
	}

	private void SelectFilePath_Click(object sender, RoutedEventArgs e)
	{
		OpenFileDialog openFileDialog = new OpenFileDialog();
		openFileDialog.Filter = "所有可执行文件".Translate() + "|*.exe";
		if (openFileDialog.ShowDialog() == true)
		{
			TextContent.Text = openFileDialog.FileName;
		}
	}

	private void del_this_Click(object sender, RoutedEventArgs e)
	{
		((StackPanel)Parent).Children.Remove(this);
	}

	private void Send_Top_Click(object sender, RoutedEventArgs e)
	{
		StackPanel stackPanel = (StackPanel)Parent;
		stackPanel.Children.Remove(this);
		stackPanel.Children.Insert(0, this);
	}

	private void Send_Botton_Click(object sender, RoutedEventArgs e)
	{
		StackPanel stackPanel = (StackPanel)Parent;
		stackPanel.Children.Remove(this);
		stackPanel.Children.Add(this);
	}
}
