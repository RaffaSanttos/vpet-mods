using System;
using System.Drawing;
using System.Windows;
using LinePutScript;
using LinePutScript.Dictionary;
using LinePutScript.Localization.WPF;
using Steamworks;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows;

internal class Setting : LPS_D, ISetting
{
	private MainWindow mw;

	private double zoomlevel;

	public bool DiagnosisDayEnable = true;

	private int presslength;

	private int intercycle;

	private bool allowmove;

	private bool smartmove;

	private bool enablefunction;

	private bool autochangewindow;

	private bool autobuy;

	private bool autogift;

	public double ZoomLevel
	{
		get
		{
			return zoomlevel;
		}
		set
		{
			FindorAddLine("zoomlevel").InfoToDouble = value;
			zoomlevel = value;
		}
	}

	public double VoiceVolume
	{
		get
		{
			return GetFloat("voicevolume", 0.5);
		}
		set
		{
			SetFloat("voicevolume", value);
		}
	}

	public bool IsBiggerScreen
	{
		get
		{
			return GetBool("bigscreen");
		}
		set
		{
			SetBool("bigscreen", value);
		}
	}

	public bool Diagnosis
	{
		get
		{
			return base["diagnosis"].GetBool("enable");
		}
		set
		{
			base["diagnosis"].SetBool("enable", value);
		}
	}

	public IGameSave.ModeType CalFunState
	{
		get
		{
			return (IGameSave.ModeType)base[(gint)"calfunstate"];
		}
		set
		{
			base[(gint)"calfunstate"] = (int)value;
		}
	}

	public int DiagnosisInterval
	{
		get
		{
			return Math.Max(base["diagnosis"].GetInt("interval", 500), 20000);
		}
		set
		{
			base["diagnosis"].SetInt("interval", value);
		}
	}

	public int AutoSaveInterval
	{
		get
		{
			return Math.Max(GetInt("autosave", 10), -1);
		}
		set
		{
			SetInt("autosave", value);
		}
	}

	public int BackupSaveMaxNum
	{
		get
		{
			return Math.Max(GetInt("bakupsave", 50), 1);
		}
		set
		{
			SetInt("bakupsave", value);
		}
	}

	public bool TopMost
	{
		get
		{
			return !GetBool("topmost");
		}
		set
		{
			SetBool("topmost", !value);
		}
	}

	public bool PetHelper
	{
		get
		{
			return GetBool("pethelper");
		}
		set
		{
			SetBool("pethelper", value);
		}
	}

	public bool HitThrough
	{
		get
		{
			return GetBool("hitthrough");
		}
		set
		{
			SetBool("hitthrough", value);
		}
	}

	public DateTime LastCacheDate
	{
		get
		{
			return GetDateTime("lastcachedate", DateTime.MinValue);
		}
		set
		{
			SetDateTime("lastcachedate", value);
		}
	}

	public string Language
	{
		get
		{
			return GetString("language", "null");
		}
		set
		{
			base[(gstr)"language"] = value;
		}
	}

	public string Font
	{
		get
		{
			return GetString("font", "OPPOSans R");
		}
		set
		{
			base[(gstr)"font"] = value;
		}
	}

	public string Theme
	{
		get
		{
			ILine line = FindLine("theme");
			if (line == null)
			{
				return "default";
			}
			return line.Info;
		}
		set
		{
			FindorAddLine("theme").Info = value;
		}
	}

	public ILine PetData_OLD => base["petdata"];

	public int SaveTimesPP
	{
		get
		{
			int num = GetInt("savetimes", 100000) + 1;
			SetInt("savetimes", num);
			return num;
		}
	}

	public int SaveTimes
	{
		get
		{
			return GetInt("savetimes", 100000);
		}
		set
		{
			SetInt("savetimes", value);
		}
	}

	public int PressLength
	{
		get
		{
			return presslength;
		}
		set
		{
			presslength = value;
			base["gameconfig"].SetInt("presslength", value);
		}
	}

	public int InteractionCycle
	{
		get
		{
			return intercycle;
		}
		set
		{
			intercycle = value;
			base["gameconfig"].SetInt("intercycle", value);
		}
	}

	public double LogicInterval
	{
		get
		{
			return base["gameconfig"].GetDouble("logicinterval", 15.0);
		}
		set
		{
			base["gameconfig"].SetDouble("logicinterval", value);
		}
	}

	public double PetHelpLeft
	{
		get
		{
			return base["pethelp"].GetFloat("left", 0.0);
		}
		set
		{
			base["pethelp"].SetFloat("left", value);
		}
	}

	public double PetHelpTop
	{
		get
		{
			return base["pethelp"].GetFloat("top", 0.0);
		}
		set
		{
			base["pethelp"].SetFloat("top", value);
		}
	}

	public bool AllowMove
	{
		get
		{
			return allowmove;
		}
		set
		{
			allowmove = value;
			base["gameconfig"].SetBool("allowmove", !value);
		}
	}

	public bool SmartMove
	{
		get
		{
			return smartmove;
		}
		set
		{
			smartmove = value;
			base["gameconfig"].SetBool("smartmove", value);
		}
	}

	public bool EnableFunction
	{
		get
		{
			return enablefunction;
		}
		set
		{
			enablefunction = value;
			base["gameconfig"].SetBool("nofunction", !value);
		}
	}

	public bool AutoChangeWindow
	{
		get
		{
			return !autochangewindow;
		}
		set
		{
			autochangewindow = !value;
			base["gameconfig"].SetBool("autochangewindow", value);
		}
	}

	public int SmartMoveInterval
	{
		get
		{
			return base["gameconfig"].GetInt("smartmoveinterval", 1200);
		}
		set
		{
			base["gameconfig"].SetInt("smartmoveinterval", value);
		}
	}

	public bool MessageBarOutside
	{
		get
		{
			return base["gameconfig"].GetBool("msgbarout");
		}
		set
		{
			base["gameconfig"].SetBool("msgbarout", value);
		}
	}

	public bool StartUPBoot
	{
		get
		{
			return base["gameconfig"].GetBool("startboot");
		}
		set
		{
			base["gameconfig"].SetBool("startboot", value);
		}
	}

	public bool StartUPBootSteam
	{
		get
		{
			return !base["gameconfig"].GetBool("startbootsteam");
		}
		set
		{
			base["gameconfig"].SetBool("startbootsteam", !value);
		}
	}

	public string PetGraph
	{
		get
		{
			return base["gameconfig"].GetString("petgraph", "vup");
		}
		set
		{
			base["gameconfig"].SetString("petgraph", value);
		}
	}

	public bool StartRecordLast
	{
		get
		{
			return !base["startrecordlast"].GetBool("enable");
		}
		set
		{
			base["startrecordlast"].SetBool("enable", !value);
		}
	}

	public System.Windows.Point StartRecordLastPoint
	{
		get
		{
			ILine line = FindLine("startrecordlast");
			if (line == null)
			{
				return new System.Windows.Point(100.0, 100.0);
			}
			return new System.Windows.Point(line.GetDouble("x", 100.0), line.GetDouble("y", 100.0));
		}
		set
		{
			ILine line = FindorAddLine("startrecordlast");
			line.SetDouble("x", Math.Min(Math.Max(value.X, -65000.0), 65000.0));
			line.SetDouble("y", Math.Min(Math.Max(value.Y, -65000.0), 65000.0));
		}
	}

	public System.Windows.Point StartRecordPoint
	{
		get
		{
			ILine line = FindLine("startrecord");
			if (line == null)
			{
				return StartRecordLastPoint;
			}
			return new System.Windows.Point(line.GetDouble("x"), line.GetDouble("y"));
		}
		set
		{
			ILine line = FindorAddLine("startrecord");
			line.SetDouble("x", Math.Min(Math.Max(value.X, -65000.0), 65000.0));
			line.SetDouble("y", Math.Min(Math.Max(value.Y, -65000.0), 65000.0));
		}
	}

	public double MusicCatch
	{
		get
		{
			return Math.Max(base["gameconfig"].GetDouble("musiccatch", 0.3), 0.02);
		}
		set
		{
			base["gameconfig"].SetDouble("musiccatch", value);
		}
	}

	public double MusicMax
	{
		get
		{
			return Math.Max(base["gameconfig"].GetDouble("musicmax", 0.7), 0.02);
		}
		set
		{
			base["gameconfig"].SetDouble("musicmax", value);
		}
	}

	public int Resolution
	{
		get
		{
			return base["gameconfig"].GetInt("resolution", 500);
		}
		set
		{
			base["gameconfig"].SetInt("resolution", value);
		}
	}

	public bool AutoBuy
	{
		get
		{
			return autobuy;
		}
		set
		{
			autobuy = value;
			base["gameconfig"].SetBool("autobuy", value);
		}
	}

	public bool AutoGift
	{
		get
		{
			return autogift;
		}
		set
		{
			autogift = value;
			base["gameconfig"].SetBool("autogift", value);
		}
	}

	public bool HideFromTaskControl
	{
		get
		{
			return base["gameconfig"].GetBool("hide_from_task_control");
		}
		set
		{
			base["gameconfig"].SetBool("hide_from_task_control", value);
		}
	}

	public bool MoveAreaDefault
	{
		get
		{
			return FindLine("movearea")?.GetBool("set") ?? true;
		}
		set
		{
			FindorAddLine("movearea").SetBool("set", value);
		}
	}

	public Rectangle MoveArea
	{
		get
		{
			ILine line = FindLine("movearea");
			if (line == null)
			{
				return default;
			}
			return new Rectangle(line.GetInt("x"), line.GetInt("y"), line.GetInt("w", 114), line.GetInt("h", 514));
		}
		set
		{
			ILine line = FindorAddLine("movearea");
			line.SetInt("x", value.X);
			line.SetInt("y", value.Y);
			line.SetInt("w", value.Width);
			line.SetInt("h", value.Height);
		}
	}

	public bool MPNOTouch
	{
		get
		{
			return base["mutiplay"].GetBool("notouch");
		}
		set
		{
			base["mutiplay"].SetBool("notouch", value);
		}
	}

	public bool DeBug
	{
		get
		{
			return base[(gbol)"debug"];
		}
		set
		{
			base[(gbol)"debug"] = value;
		}
	}

	public double Opacity
	{
		get
		{
			return Math.Min(Math.Max(base["gameconfig"].GetDouble("opacity", 0.6), 0.05), 1.0);
		}
		set
		{
			base["gameconfig"].SetDouble("opacity", value);
		}
	}

	public bool OpacityMain
	{
		get
		{
			return base["gameconfig"].GetBool("opacitymain");
		}
		set
		{
			base["gameconfig"].SetBool("opacitymain", value);
		}
	}

	public bool OpacityHitThrough
	{
		get
		{
			return !base["gameconfig"].GetBool("opacityhitthrough");
		}
		set
		{
			base["gameconfig"].SetBool("opacityhitthrough", !value);
		}
	}

	public int GameScreenIndex
	{
		get
		{
			return base["gameconfig"].GetInt("gamescreenindex");
		}
		set
		{
			base["gameconfig"].SetInt("gamescreenindex", value);
		}
	}

	public long SteamID
	{
		get
		{
			return base[(gi64)"steamid"];
		}
		set
		{
			base[(gi64)"steamid"] = value;
		}
	}

	ILine ISetting.this[string lineName]
	{
		get
		{
			if (lineName == "onmod")
			{
				return new Line("onmod", "true", "");
			}
			return FindorAddLine(lineName);
		}
		set
		{
			if (!(value.Name == "onmod"))
			{
				AddorReplaceLine(value);
			}
		}
	}

	public Setting(MainWindow mw, string lps)
		: base(lps)
	{
		ILine line = FindLine("zoomlevel");
		if (line == null)
		{
			zoomlevel = 0.5;
		}
		else
		{
			zoomlevel = line.InfoToDouble;
			if (zoomlevel < 0.1 || zoomlevel > 8.0)
			{
				zoomlevel = 0.5;
			}
		}
		presslength = base["gameconfig"].GetInt("presslength", 300);
		intercycle = base["gameconfig"].GetInt("intercycle", 200);
		allowmove = !base["gameconfig"].GetBool("allowmove");
		smartmove = base["gameconfig"].GetBool("smartmove");
		enablefunction = !base["gameconfig"].GetBool("nofunction");
		autobuy = base["gameconfig"].GetBool("autobuy");
		autogift = base["gameconfig"].GetBool("autogift");
		autochangewindow = !base["gameconfig"].GetBool("autochangewindow");
		this.mw = mw;
	}

	public void SetZoomLevel(double level)
	{
		mw.SetZoomLevel(level);
	}

	public void SetVoiceVolume(double volume)
	{
		VoiceVolume = volume;
		mw.Main.PlayVoiceVolume = volume;
	}

	public void SetAutoSaveInterval(int interval)
	{
		AutoSaveInterval = interval;
		if (AutoSaveInterval > 0)
		{
			mw.AutoSaveTimer.Interval = AutoSaveInterval * 60000;
			mw.AutoSaveTimer.Start();
		}
		else
		{
			mw.AutoSaveTimer.Stop();
		}
	}

	public void SetTopMost(bool topMost)
	{
		TopMost = true;
		mw.Topmost = topMost;
	}

	public void SetLanguage(string language)
	{
		PetLoader petLoader = mw.Pets.Find((PetLoader x) => x.Name == PetGraph);
		if (petLoader == null)
		{
			petLoader = mw.Pets[0];
		}
		bool flag = mw.Core.Save.Name == petLoader.PetName.Translate();
		LocalizeCore.LoadCulture(language);
		Language = LocalizeCore.CurrentCulture;
		if (flag)
		{
			mw.Core.Save.Name = petLoader.PetName.Translate();
			if (mw.IsSteamUser)
			{
				SteamFriends.SetRichPresence("username", mw.Core.Save.Name);
			}
		}
	}

	public void SetLogicInterval(double interval)
	{
		LogicInterval = interval;
		mw.Main.SetLogicInterval((int)(interval * 1000.0));
	}

	public void SetAllowMove(bool allowMove)
	{
		AllowMove = allowMove;
		mw.Main.SetMoveMode(AllowMove, SmartMove, SmartMoveInterval * 1000);
	}

	public void SetSmartMove(bool smartMove)
	{
		SmartMove = smartMove;
		mw.Main.SetMoveMode(AllowMove, SmartMove, SmartMoveInterval * 1000);
	}

	public void SetEnableFunction(bool enableFunction)
	{
		EnableFunction = enableFunction;
		if (!enableFunction && mw.Main.State != Main.WorkingState.Nomal)
		{
			if (mw.Main.WorkTimer != null)
			{
				mw.Main.WorkTimer.Visibility = Visibility.Collapsed;
			}
			mw.Main.State = Main.WorkingState.Nomal;
		}
	}

	public void SetSmartMoveInterval(int interval)
	{
		SmartMoveInterval = interval;
		mw.Main.SetMoveMode(AllowMove, SmartMove, SmartMoveInterval * 1000);
	}
}
