using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Markup;
using Panuon.WPF.UI;

namespace VPet_Simulator.Windows;

public partial class winInputBox : WindowX, IComponentConnector
{
	private MainWindow mw;

	public bool ReturnYes;

	private Action<string>? ENDAction;

	public winInputBox(MainWindow mainw, string title, string text, string defaulttext, bool AllowMutiLine = false, bool CanHide = false, bool TextCenter = true)
	{
		InitializeComponent();
		mw = mainw;
		Text.Text = text;
		Title = title;
		TextBoxInput.AcceptsReturn = AllowMutiLine;
		TextBoxInput.Text = defaulttext;
		if (!TextCenter)
		{
			Text.TextAlignment = TextAlignment.Left;
		}
	}

	private void TextBoxInput_PreviewKeyDown(object sender, KeyEventArgs e)
	{
		if (!TextBoxInput.AcceptsReturn && e.Key == Key.Return)
		{
			ReturnYes = true;
			Close();
		}
	}

	private void ButtonYes_Click(object sender, RoutedEventArgs e)
	{
		ReturnYes = true;
		Close();
	}

	private void Window_Closing(object sender, CancelEventArgs e)
	{
		if (!ReturnYes)
		{
			TextBoxInput.Text = "";
		}
	}

	public static winInputBox Show(MainWindow mainw, string title, string text, string defaulttext, Action<string> ENDAction, bool AllowMutiLine = false, bool TextCenter = true, bool CanHide = false)
	{
		winInputBox winInputBox2 = new winInputBox(mainw, title, text, defaulttext, AllowMutiLine, CanHide, TextCenter);
		winInputBox2.ENDAction = ENDAction;
		mainw.Windows.Add(winInputBox2);
		winInputBox2.ShowDialog();
		return winInputBox2;
	}

	private void Window_Closed(object sender, EventArgs e)
	{
		ENDAction?.Invoke(TextBoxInput.Text);
		mw.Windows.Remove(this);
	}
}
