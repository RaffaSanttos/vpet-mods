using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows;

public class ConsoleRedirectWriter : TextWriter
{
	private readonly ObservableCollection<ActivityLog> _activityLogs;

	private readonly StringBuilder _currentLine = new StringBuilder();

	public override Encoding Encoding => System.Text.Encoding.UTF8;

	public ConsoleRedirectWriter(ObservableCollection<ActivityLog> activityLogs)
	{
		_activityLogs = activityLogs ?? throw new ArgumentNullException("activityLogs");
	}

	public override void Write(char value)
	{
		switch (value)
		{
		case '\n':
			FlushCurrentLine();
			break;
		default:
			_currentLine.Append(value);
			break;
		case '\r':
			break;
		}
	}

	public override void Write(string? value)
	{
		if (!string.IsNullOrEmpty(value))
		{
			foreach (char value2 in value)
			{
				Write(value2);
			}
		}
	}

	public override void WriteLine(string? value)
	{
		if (!string.IsNullOrEmpty(value))
		{
			_currentLine.Append(value);
		}
		FlushCurrentLine();
	}

	public override void WriteLine()
	{
		FlushCurrentLine();
	}

	private void FlushCurrentLine()
	{
		if (_currentLine.Length > 0)
		{
			string text = _currentLine.ToString();
			_activityLogs.Add(new ActivityLog("console", true, text));
			_currentLine.Clear();
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			FlushCurrentLine();
		}
		base.Dispose(disposing);
	}
}
