using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using LinePutScript;
using LinePutScript.Localization.WPF;
using Panuon.WPF.UI;
using Steamworks;
using Steamworks.Data;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows;

public partial class MPFriends : WindowX, IMPFriend, IComponentConnector
{
	public Lobby lb;

	internal MainWindow mw;

	public Friend friend;

	public winMutiPlayer wmp;

	internal List<MPMOD> MPMODs = new List<MPMOD>();

	private bool showeatanm = true;

	public winMPBetterBuy? winMPBetterBuy;

	public new bool Loaded;

	private System.Windows.Controls.Image? hashcheckimg;

	public GameCore Core { get; set; } = new GameCore();

	public List<Food> Foods { get; } = new List<Food>();

	public ImageResources ImageSources { get; } = new ImageResources();

	public List<PetLoader> Pets { get; set; } = new List<PetLoader>();

	public ILine OnMod { get; set; }

	public string SetPetGraph { get; set; } = string.Empty;

	public bool NOTouch { get; set; }

	public new string Name => friend.Name;

	public Main Main { get; set; }

	public ulong LobbyID => lb.Id;

	public ulong FriendID => friend.Id;

	public bool IsMe => friend.IsMe;

	public bool IsFriend => friend.IsFriend;

	public bool IsBlocked => friend.IsBlocked;

	public bool IsPlayingThisGame => friend.IsPlayingThisGame;

	public bool IsOnline => friend.IsOnline;

	public bool IsAway => friend.IsAway;

	public bool IsBusy => friend.IsBusy;

	public bool IsSnoozing => friend.IsSnoozing;

	public int SteamLevel => friend.SteamLevel;

	public ImageSource Avatar
	{
		get
		{
			Task<Steamworks.Data.Image?> mediumAvatarAsync = friend.GetMediumAvatarAsync();
			mediumAvatarAsync.Wait();
			return winMutiPlayer.ConvertToImageSource(mediumAvatarAsync.Result);
		}
	}

	public bool IsOnMod(string ModName)
	{
		if (CoreMOD.OnModDefList.Contains(ModName))
		{
			return true;
		}
		return OnMod.Find(ModName.ToLowerInvariant()) != null;
	}

	public MPFriends(winMutiPlayer wmp, MainWindow mw, Lobby lb, Friend friend)
	{
		MPFriends mPFriends = this;
		this.wmp = wmp;
		this.mw = mw;
		this.lb = lb;
		this.friend = friend;
		mw.Windows.Add(this);
		try
		{
			InitializeComponent();
			MGrid.Width = 500.0 * mw.Set.ZoomLevel;
			double left = 0.0;
			double top = 0.0;
			if (mw.Set.StartRecordLast)
			{
				Point startRecordLastPoint = mw.Set.StartRecordLastPoint;
				if (startRecordLastPoint.X != 0.0 || startRecordLastPoint.Y != 0.0)
				{
					left = startRecordLastPoint.X;
					top = startRecordLastPoint.Y;
				}
			}
			else
			{
				Point startRecordPoint = mw.Set.StartRecordPoint;
				left = startRecordPoint.X;
				top = startRecordPoint.Y;
			}
			Left = left;
			Top = top;
			Core.Controller = new MPController(this, mw);
			Task.Run(() =>
			{
				double dist;
				if ((dist = mPFriends.Core.Controller.GetWindowsDistanceLeft()) < 0.0)
				{
					Thread.Sleep(100);
					mPFriends.Dispatcher.Invoke(() => mPFriends.Left -= dist);
				}
				if ((dist = mPFriends.Core.Controller.GetWindowsDistanceRight()) < 0.0)
				{
					Thread.Sleep(100);
					mPFriends.Dispatcher.Invoke(() => mPFriends.Left += dist);
				}
				if ((dist = mPFriends.Core.Controller.GetWindowsDistanceUp()) < 0.0)
				{
					Thread.Sleep(100);
					mPFriends.Dispatcher.Invoke(() => mPFriends.Top -= dist);
				}
				if ((dist = mPFriends.Core.Controller.GetWindowsDistanceDown()) < 0.0)
				{
					Thread.Sleep(100);
					mPFriends.Dispatcher.Invoke(() => mPFriends.Top += dist);
				}
			});
			if (mw.Set.TopMost)
			{
				Topmost = true;
			}
		}
		catch
		{
			Close();
			return;
		}
		Task.Run(async () =>
		{
			mPFriends.ImageSources.AddRange(mw.ImageSources);
			List<DirectoryInfo> list = new List<DirectoryInfo>();
			list.AddRange(new DirectoryInfo(MainWindow.ModPath).EnumerateDirectories());
			foreach (Sub item in mw.Set["workshop"])
			{
				list.Add(new DirectoryInfo(item.Name));
			}
			string tmp = lb.GetMemberData(friend, "save");
			while (string.IsNullOrEmpty(tmp))
			{
				Thread.Sleep(500);
				tmp = lb.GetMemberData(friend, "save");
			}
			mPFriends.Core.Save = GameSave_VPet.Load(new Line(tmp));
			tmp = lb.GetMemberData(friend, "onmod");
			while (string.IsNullOrEmpty(tmp))
			{
				Thread.Sleep(100);
				tmp = lb.GetMemberData(friend, "onmod");
			}
			mPFriends.OnMod = new Line(tmp);
			tmp = lb.GetMemberData(friend, "petgraph");
			while (string.IsNullOrEmpty(tmp))
			{
				Thread.Sleep(100);
				tmp = lb.GetMemberData(friend, "onmod");
			}
			mPFriends.SetPetGraph = tmp;
			tmp = lb.GetMemberData(friend, "hash");
			await mPFriends.GameLoad(list);
			int num = 0;
			while (string.IsNullOrEmpty(tmp) && num >= 10)
			{
				Thread.Sleep(100);
				tmp = lb.GetMemberData(friend, "hash");
			}
			mPFriends.Dispatcher.Invoke(() =>
			{
				if (tmp == "True")
				{
					if (mPFriends.hashcheckimg == null)
					{
						mPFriends.hashcheckimg = new System.Windows.Controls.Image();
						mPFriends.hashcheckimg.Source = ImageResources.NewSafeBitmapImage("pack://application:,,,/Res/hash.png");
						mPFriends.hashcheckimg.HorizontalAlignment = HorizontalAlignment.Right;
						mPFriends.hashcheckimg.ToolTip = "是没有修改过存档/使用超模MOD的玩家专属标志".Translate();
						Grid.SetColumn(mPFriends.hashcheckimg, 4);
						Grid.SetRowSpan(mPFriends.hashcheckimg, 2);
						mPFriends.Main.ToolBar.gdPanel.Children.Add(mPFriends.hashcheckimg);
					}
				}
				else if (mPFriends.hashcheckimg != null)
				{
					mPFriends.Main.ToolBar.gdPanel.Children.Remove(mPFriends.hashcheckimg);
					mPFriends.hashcheckimg = null;
				}
			});
			mPFriends.Main.Event_TouchHead += mPFriends.Main_Event_TouchHead;
			mPFriends.Main.Event_TouchBody += mPFriends.Main_Event_TouchBody;
			SteamMatchmaking.OnLobbyMemberDataChanged += mPFriends.SteamMatchmaking_OnLobbyMemberDataChanged;
		});
	}

	private void SteamMatchmaking_OnLobbyMemberDataChanged(Lobby lobby, Friend friend)
	{
		if ((ulong)lobby.Id != (ulong)lb.Id || (ulong)friend.Id != (ulong)this.friend.Id)
		{
			return;
		}
		string tmp = lb.GetMemberData(friend, "save");
		Dispatcher.Invoke(() =>
		{
			if (!string.IsNullOrEmpty(tmp))
			{
				Core.Save = GameSave_VPet.Load(new Line(tmp));
				Main.ToolBar.M_TimeUIHandle(Main);
				Main.ToolBar.tfun.Visibility = Visibility.Collapsed;
			}
			if (lb.GetMemberData(friend, "notouch") == "true")
			{
				NoTouchTrue();
			}
			else
			{
				NoTouchFalse();
			}
		});
	}

	private void NoTouchTrue()
	{
		NOTouch = true;
		Main.ToolBar.MenuInteract.IsEnabled = false;
	}

	private void NoTouchFalse()
	{
		NOTouch = false;
		Main.ToolBar.MenuInteract.IsEnabled = true;
	}

	private void Main_Event_TouchHead()
	{
		Main.LabelDisplayShow("{0}在摸{1}的头".Translate(SteamClient.Name, Core.Save.Name), 3000);
		MPMessage msg = new MPMessage
		{
			Type = 3,
			To = friend.Id
		};
		msg.SetContent(MPMessage.Interact.TouchHead);
		wmp.SendMessageALL(msg);
	}

	private void Main_Event_TouchBody()
	{
		Main.LabelDisplayShow("{0}在摸{1}的头".Translate(SteamClient.Name, Core.Save.Name), 3000);
		MPMessage msg = new MPMessage
		{
			Type = 3,
			To = friend.Id
		};
		msg.SetContent(MPMessage.Interact.TouchBody);
		wmp.SendMessageALL(msg);
	}

	public void DisplayFoodAnimation(string graphName, ImageSource imageSource)
	{
		if (showeatanm)
		{
			showeatanm = false;
			Main.Display(graphName, imageSource, () =>
			{
				showeatanm = true;
				Main.DisplayToNomal();
				Main.EventTimer_Elapsed();
			});
		}
	}

	public void Feed(string byname, MPMessage.Feed feed)
	{
		DisplayFoodAnimation(feed.Item.GetGraph(), Dispatcher.Invoke(() => ImageSources.FindImage("food_" + (feed.Item.Image ?? feed.Item.Name), "food")));
		if (feed.EnableFunction)
		{
			mw.Main.LabelDisplayShow("{0}花费${3}给{4}的{1}买了{2}".Translate(byname, mw.GameSavesData.GameSave.Name, feed.Item.TranslateName, feed.Item.Price, friend.Name));
			wmp.Log("{0}花费${3}{4}的给{1}买了{2}".Translate(byname, mw.GameSavesData.GameSave.Name, feed.Item.TranslateName, feed.Item.Price, friend.Name));
			mw.TakeItem(feed.Item);
		}
		else
		{
			mw.Main.LabelDisplayShow("{0}给{3}的{1}买了{2}".Translate(byname, mw.GameSavesData.GameSave.Name, feed.Item.TranslateName, friend.Name));
			wmp.Log("{0}给{3}的{1}买了{2}".Translate(byname, mw.GameSavesData.GameSave.Name, feed.Item.TranslateName, friend.Name));
		}
	}

	public async Task GameLoad(List<DirectoryInfo> Path)
	{
		Path = Path.Distinct().ToList();
		await Dispatcher.InvokeAsync(() =>
		{
			LoadingText.Content = "Loading MOD";
		});
		foreach (DirectoryInfo di in Path)
		{
			if (File.Exists(di.FullName + "\\info.lps"))
			{
				await Dispatcher.InvokeAsync(() =>
				{
					LoadingText.Content = "Loading MOD: " + di.Name;
				});
				MPMODs.Add(new MPMOD(di, this));
			}
		}
		await Dispatcher.InvokeAsync(() =>
		{
			LoadingText.Content = "尝试加载游戏MOD".Translate();
		});
		PetLoader petloader = Pets.Find((PetLoader x) => x.Name == SetPetGraph);
		if (petloader == null)
		{
			petloader = Pets[0];
		}
		foreach (Food food in Foods)
		{
			if (food.IsOverLoad())
			{
				food.Price = Math.Max((int)food.RealPrice, 1);
				food.isoverload = false;
			}
		}
		await Dispatcher.InvokeAsync(() =>
		{
			LoadingText.Content = "尝试加载动画和生成缓存\n该步骤可能会耗时比较长\n请耐心等待".Translate();
			Core.Graph = petloader.Graph(mw.Set.Resolution, Dispatcher);
			Main = new Main(Core);
			Main.MsgBar = new MessageBar(Main);
			Main.MsgBar.Visibility = Visibility.Collapsed;
			Main.UIGrid.Children.Add(Main.MsgBar.This);
			Main.ToolBar = new VPet_Simulator.Core.ToolBar(Main);
			Main.ToolBar.Visibility = Visibility.Collapsed;
			Main.UIGrid.Children.Add(Main.ToolBar);
			Core.TouchEvent.Add(new TouchArea(Core.Graph.GraphConfig.TouchHeadLocate, Core.Graph.GraphConfig.TouchHeadSize, () =>
			{
				DisplayTouchHead();
				return true;
			}));
			Core.TouchEvent.Add(new TouchArea(Core.Graph.GraphConfig.TouchBodyLocate, Core.Graph.GraphConfig.TouchBodySize, () =>
			{
				DisplayTouchBody();
				return true;
			}));
			for (int num = 0; num < 4; num++)
			{
				IGameSave.ModeType m = (IGameSave.ModeType)num;
				Core.TouchEvent.Add(new TouchArea(Core.Graph.GraphConfig.TouchRaisedLocate[num], Core.Graph.GraphConfig.TouchRaisedSize[num], () =>
				{
					if (Core.Save.Mode == m)
					{
						Main.DisplayRaised();
						return true;
					}
					return false;
				}, isPress: true));
			}
			Task.Run((Action)Main.Load_24_WaitAndStart);
			Main.ToolBar.MenuInteract.Items.Clear();
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Interact, "摸头".Translate(), DisplayTouchHead);
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Interact, "摸身体".Translate(), DisplayTouchBody);
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Interact, "捏脸".Translate(), () =>
			{
				DisplayPinch();
			});
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Setting, "退出访客表".Translate(), wmp.Close);
			MenuItem menuItem = new MenuItem
			{
				Header = "置于顶层".Translate(),
				HorizontalContentAlignment = HorizontalAlignment.Center,
				IsCheckable = true,
				IsChecked = Topmost
			};
			menuItem.Click += delegate
			{
				Topmost = !Topmost;
			};
			Main.ToolBar.MenuSetting.Items.Add(menuItem);
			Main.ToolBar.tfun.Visibility = Visibility.Collapsed;
			Main.EventTimer.AutoReset = false;
			Main.EventTimer.Enabled = false;
			Main.Resources = Application.Current.Resources;
			Main.MsgBar.This.Resources = Application.Current.Resources;
			Main.ToolBar.Resources = Application.Current.Resources;
			HideForDesign.Children.Remove(MPTalkBox);
			Main.ToolBar.MainGrid.Children.Add(MPTalkBox);
			if (lb.GetMemberData(friend, "notouch") == "true")
			{
				NoTouchTrue();
			}
			else
			{
				NoTouchFalse();
			}
			cbTalk.Items.Add("私聊".Translate());
			cbTalk.Items.Add("公聊".Translate());
			cbTalk.Items.Add("大家".Translate());
			cbTalk.SelectedIndex = 1;
			LoadingText.Content = "正在加载游戏\n该步骤可能会耗时比较长\n请耐心等待".Translate();
			Foods.ForEach((Food item) =>
			{
				item.ImageSource = ImageSources.FindImage("food_" + (item.Image ?? item.Name), "food");
				item.Star = mw.Set["betterbuy"]["star"].GetInfos().Contains(Name);
			});
			Main.PlayVoiceVolume = mw.Set.VoiceVolume;
			DisplayGrid.Child = Main;
			if (mw.Set.MessageBarOutside)
			{
				Main.MsgBar.SetPlaceOUT();
			}
			if (Core.Graph.GraphConfig.Data.ContainsLine("pinch"))
			{
				ILine line = Core.Graph.GraphConfig.Data["pinch"];
				Main.Core.TouchEvent.Insert(0, new TouchArea(new Point(line[(gdbe)"px"], line[(gdbe)"py"]), new Size(line[(gdbe)"sw"], line[(gdbe)"sh"]), DisplayPinch, isPress: true));
			}
			Title = "{0}的{1}".Translate(friend.Name, Core.Save.Name);
			LoadingText.Content = "{0}的{1}".Translate(friend.Name, Core.Save.Name);
			LoadingText.Background = Function.ResourcesBrush(Function.BrushType.DARKPrimaryTransA);
			LoadingText.VerticalAlignment = VerticalAlignment.Top;
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Feed, "吃饭".Translate(), () =>
			{
				ShowBetterBuy(Food.FoodType.Meal);
			});
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Feed, "喝水".Translate(), () =>
			{
				ShowBetterBuy(Food.FoodType.Drink);
			});
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Feed, "收藏".Translate(), () =>
			{
				ShowBetterBuy(Food.FoodType.Star);
			});
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Feed, "药品".Translate(), () =>
			{
				ShowBetterBuy(Food.FoodType.Drug);
			});
			Main.ToolBar.AddMenuButton(VPet_Simulator.Core.ToolBar.MenuType.Feed, "礼品".Translate(), () =>
			{
				ShowBetterBuy(Food.FoodType.Gift);
			});
			Loaded = true;
		});
	}

	public void ShowBetterBuy(Food.FoodType foodType)
	{
		if (winMPBetterBuy != null)
		{
			winMPBetterBuy.Show(foodType);
			return;
		}
		winMPBetterBuy = new winMPBetterBuy(this);
		winMPBetterBuy.Show(foodType);
	}

	public void DisplayTouchHead()
	{
		if (!NOTouch)
		{
			Main.DisplayTouchHead();
		}
	}

	public void DisplayTouchBody()
	{
		if (!NOTouch)
		{
			Main.DisplayTouchBody();
		}
	}

	public bool DisplayPinch()
	{
		if (NOTouch)
		{
			return false;
		}
		if (Core.Graph.FindGraphs("pinch", GraphInfo.AnimatType.A_Start, Core.Save.Mode) == null)
		{
			return false;
		}
		Main.CountNomal = 0;
		Main.LabelDisplayShow("{0}在捏{1}的脸".Translate(SteamClient.Name, Core.Save.Name), 3000);
		if (Main.DisplayType.Name == "pinch")
		{
			if (Main.DisplayType.Animat == GraphInfo.AnimatType.A_Start)
			{
				return false;
			}
			if (Main.DisplayType.Animat == GraphInfo.AnimatType.B_Loop)
			{
				if (Dispatcher.Invoke(() => Main.PetGrid.Tag) is IGraph graph && graph.GraphInfo.Name == "pinch" && graph.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph.SetContinue();
					return true;
				}
				if (Dispatcher.Invoke(() => Main.PetGrid2.Tag) is IGraph graph2 && graph2.GraphInfo.Name == "pinch" && graph2.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph2.SetContinue();
					return true;
				}
			}
		}
		Main.Display("pinch", GraphInfo.AnimatType.A_Start, () =>
		{
			Main.Display("pinch", GraphInfo.AnimatType.B_Loop, DisplayPinch_loop);
		});
		return true;
	}

	private void DisplayPinch_loop()
	{
		Main.LabelDisplayShow("{0}在捏{1}的脸".Translate(SteamClient.Name, Core.Save.Name), 3000);
		MPMessage msg = new MPMessage
		{
			Type = 3,
			To = friend.Id
		};
		msg.SetContent(MPMessage.Interact.TouchPinch);
		wmp.SendMessageALL(msg);
		if (Main.isPress && Main.DisplayType.Name == "pinch" && Main.DisplayType.Animat == GraphInfo.AnimatType.B_Loop)
		{
			Main.Display("pinch", GraphInfo.AnimatType.B_Loop, DisplayPinch_loop);
		}
		else
		{
			Main.DisplayCEndtoNomal("pinch");
		}
	}

	public void DisplayNOCALTouchHead()
	{
		if (Main.DisplayType.Type == GraphInfo.GraphType.Touch_Head)
		{
			if (Main.DisplayType.Animat == GraphInfo.AnimatType.A_Start)
			{
				return;
			}
			if (Main.DisplayType.Animat == GraphInfo.AnimatType.B_Loop)
			{
				if (Dispatcher.Invoke(() => Main.PetGrid.Tag) is IGraph graph && graph.GraphInfo.Type == GraphInfo.GraphType.Touch_Head && graph.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph.SetContinue();
					return;
				}
				if (Dispatcher.Invoke(() => Main.PetGrid2.Tag) is IGraph graph2 && graph2.GraphInfo.Type == GraphInfo.GraphType.Touch_Head && graph2.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph2.SetContinue();
					return;
				}
			}
		}
		Main.Display(GraphInfo.GraphType.Touch_Head, GraphInfo.AnimatType.A_Start, (string graphname) =>
		{
			Main.Display(graphname, GraphInfo.AnimatType.B_Loop, (string name) =>
			{
				Main.Display(name, GraphInfo.AnimatType.B_Loop, (string graphname2) =>
				{
					Main.DisplayCEndtoNomal(graphname2);
				});
			});
		});
	}

	public void DisplayNOCALTouchBody()
	{
		if (Main.DisplayType.Type == GraphInfo.GraphType.Touch_Body)
		{
			if (Main.DisplayType.Animat == GraphInfo.AnimatType.A_Start)
			{
				return;
			}
			if (Main.DisplayType.Animat == GraphInfo.AnimatType.B_Loop)
			{
				if (Dispatcher.Invoke(() => Main.PetGrid.Tag) is IGraph graph && graph.GraphInfo.Type == GraphInfo.GraphType.Touch_Body && graph.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph.SetContinue();
					return;
				}
				if (Dispatcher.Invoke(() => Main.PetGrid2.Tag) is IGraph graph2 && graph2.GraphInfo.Type == GraphInfo.GraphType.Touch_Body && graph2.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph2.SetContinue();
					return;
				}
			}
		}
		Main.Display(GraphInfo.GraphType.Touch_Body, GraphInfo.AnimatType.A_Start, (string graphname) =>
		{
			Main.Display(graphname, GraphInfo.AnimatType.B_Loop, (string name) =>
			{
				Main.Display(name, GraphInfo.AnimatType.B_Loop, (string graphname2) =>
				{
					Main.DisplayCEndtoNomal(graphname2);
				});
			});
		});
	}

	public void DisplayNOCALTouchPinch()
	{
		if (Main.DisplayType.Name == "pinch")
		{
			if (Main.DisplayType.Animat == GraphInfo.AnimatType.A_Start)
			{
				return;
			}
			if (Main.DisplayType.Animat == GraphInfo.AnimatType.B_Loop)
			{
				if (Dispatcher.Invoke(() => Main.PetGrid.Tag) is IGraph graph && graph.GraphInfo.Type == GraphInfo.GraphType.Touch_Body && graph.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph.SetContinue();
					return;
				}
				if (Dispatcher.Invoke(() => Main.PetGrid2.Tag) is IGraph graph2 && graph2.GraphInfo.Type == GraphInfo.GraphType.Touch_Body && graph2.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph2.SetContinue();
					return;
				}
			}
		}
		Main.Display("pinch", GraphInfo.AnimatType.A_Start, (string graphname) =>
		{
			Main.Display(graphname, GraphInfo.AnimatType.B_Loop, (string name) =>
			{
				Main.Display(name, GraphInfo.AnimatType.B_Loop, (string graphname2) =>
				{
					Main.DisplayCEndtoNomal(graphname2);
				});
			});
		});
	}

	public void ActiveInteract(string byname, MPMessage.Interact interact)
	{
		if (!Loaded || NOTouch)
		{
			return;
		}
		if (InConvenience())
		{
			switch (interact)
			{
			case MPMessage.Interact.TouchHead:
			case MPMessage.Interact.TouchBody:
				Main.LabelDisplayShow("{0}在摸{1}的头".Translate(byname, Core.Save.Name), 3000);
				break;
			case MPMessage.Interact.TouchPinch:
				Main.LabelDisplayShow("{0}在捏{1}的脸".Translate(byname, Core.Save.Name));
				break;
			}
			return;
		}
		switch (interact)
		{
		case MPMessage.Interact.TouchHead:
			DisplayNOCALTouchHead();
			Main.LabelDisplayShow("{0}在摸{1}的头".Translate(byname, Core.Save.Name), 3000);
			break;
		case MPMessage.Interact.TouchBody:
			DisplayNOCALTouchBody();
			Main.LabelDisplayShow("{0}在摸{1}的头".Translate(byname, Core.Save.Name), 3000);
			break;
		case MPMessage.Interact.TouchPinch:
			DisplayNOCALTouchPinch();
			Main.LabelDisplayShow("{0}在捏{1}的脸".Translate(byname, Core.Save.Name), 3000);
			break;
		}
	}

	public void Quit()
	{
		try
		{
			Main.Display(GraphInfo.GraphType.Shutdown, GraphInfo.AnimatType.Single, () =>
			{
				Dispatcher.Invoke(Close);
			});
			Task.Run(() =>
			{
				Thread.Sleep(3000);
				if (Loaded)
				{
					Dispatcher.Invoke(Close);
				}
			});
		}
		catch
		{
			Close();
		}
	}

	public void DisplayAuto(GraphInfo gi)
	{
		switch (gi.Animat)
		{
		case GraphInfo.AnimatType.A_Start:
		{
			gi.Animat = GraphInfo.AnimatType.B_Loop;
			List<IGraph> list = Core.Graph.FindGraphs(gi.Name, gi.Animat, Core.Save.Mode).FindAll((IGraph x) => x.GraphInfo.Type == gi.Type);
			if (list.Count != 0)
			{
				Main.Display(list[Function.Rnd.Next(list.Count)], () =>
				{
					DisplayAuto(gi);
				});
			}
			else
			{
				Main.DisplayToNomal();
			}
			break;
		}
		case GraphInfo.AnimatType.B_Loop:
		{
			List<IGraph> list = Core.Graph.FindGraphs(gi.Name, gi.Animat, Core.Save.Mode).FindAll((IGraph x) => x.GraphInfo.Type == gi.Type);
			if (list.Count != 0)
			{
				Main.Display(list[Function.Rnd.Next(list.Count)], () =>
				{
					DisplayAuto(gi);
				});
			}
			else
			{
				Main.DisplayToNomal();
			}
			break;
		}
		case GraphInfo.AnimatType.Single:
		case GraphInfo.AnimatType.C_End:
			Main.DisplayToNomal();
			break;
		}
	}

	public bool DisplayGraph(GraphInfo gi)
	{
		if (!Loaded)
		{
			return false;
		}
		if (InConvenience())
		{
			return false;
		}
		if (gi.Type == Main.DisplayType.Type && gi.Animat == Main.DisplayType.Animat && gi.Type != GraphInfo.GraphType.Common)
		{
			return false;
		}
		List<IGraph> list = Core.Graph.FindGraphs(gi.Name, gi.Animat, Core.Save.Mode).FindAll((IGraph x) => x.GraphInfo.Type == gi.Type);
		if (list.Count != 0)
		{
			Main.Display(list[Function.Rnd.Next(list.Count)], () =>
			{
				DisplayAuto(gi);
			});
			return true;
		}
		return false;
	}

	public void DisplayMessage(MPMessage.Chat msg)
	{
		switch (msg.ChatType)
		{
		case MPMessage.Chat.Type.Private:
			Main.Say("{0} 悄悄地对你说: {1}".Translate(msg.SendName, msg.Content));
			wmp.Log("{0} 悄悄地对你说: {1}".Translate(msg.SendName, msg.Content));
			break;
		case MPMessage.Chat.Type.Internal:
			Main.Say("{0} 对 {2} 说: {1}".Translate(msg.SendName, msg.Content, msg.ToName));
			wmp.Log("{0} 对 {2} 说: {1}".Translate(msg.SendName, msg.Content, msg.ToName));
			break;
		case MPMessage.Chat.Type.Public:
			Main.Say("{0} 对大家说: {1}".Translate(msg.SendName, msg.Content));
			wmp.Log("{0} 对大家说: {1}".Translate(msg.SendName, msg.Content));
			break;
		}
	}

	private void WindowX_Closed(object sender, EventArgs e)
	{
		SteamMatchmaking.OnLobbyMemberDataChanged -= SteamMatchmaking_OnLobbyMemberDataChanged;
		winMPBetterBuy?.Close();
		Main?.Dispose();
		Core?.Graph?.Dispose();
		mw.Windows.Remove(this);
	}

	private void tbTalk_KeyDown(object sender, KeyEventArgs e)
	{
		if (e.Key == Key.Return && e.KeyboardDevice.Modifiers.HasFlag(ModifierKeys.Control))
		{
			Send_Click(sender, e);
			e.Handled = true;
			Main.ToolBar.Visibility = Visibility.Collapsed;
		}
		else if (tbTalk.Text.Length > 0)
		{
			Main.ToolBar.CloseTimer.Stop();
		}
		else
		{
			Main.ToolBar.CloseTimer.Start();
		}
	}

	private void Send_Click(object sender, RoutedEventArgs e)
	{
		if (string.IsNullOrEmpty(tbTalk.Text))
		{
			return;
		}
		string cont = tbTalk.Text;
		tbTalk.Text = "";
		Main.ToolBar.Visibility = Visibility.Collapsed;
		int talktype = cbTalk.SelectedIndex;
		Task.Run(() =>
		{
			MPMessage msg = default;
			msg.Type = 1;
			msg.SetContent(new MPMessage.Chat
			{
				Content = cont,
				ChatType = (MPMessage.Chat.Type)talktype,
				SendName = SteamClient.Name,
				ToName = friend.Name
			});
			msg.To = SteamClient.SteamId;
			switch (talktype)
			{
			case 0:
				wmp.SendMessage(friend.Id, msg);
				mw.Main.Say("{0} 悄悄地对你说: {1}".Translate(SteamClient.Name, cont));
				wmp.Log("{0} 悄悄地对你说: {1}".Translate(SteamClient.Name, cont));
				break;
			case 1:
				wmp.SendMessageALL(msg);
				mw.Main.Say("{0} 对 {2} 说: {1}".Translate(SteamClient.Name, cont, friend.Name));
				wmp.Log("{0} 对 {2} 说: {1}".Translate(SteamClient.Name, cont, friend.Name));
				break;
			case 2:
				wmp.SendMessageALL(msg);
				mw.Main.Say("{0} 对大家说: {1}".Translate(SteamClient.Name, cont));
				wmp.Log("{0} 对大家说: {1}".Translate(SteamClient.Name, cont));
				break;
			}
		});
	}

	private void cbTalk_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		switch (cbTalk.SelectedIndex)
		{
		case 0:
			TextBoxHelper.SetWatermark(tbTalk, "和{0}悄悄说".Translate(friend.Name));
			break;
		case 1:
			TextBoxHelper.SetWatermark(tbTalk, "和{0}说".Translate(friend.Name));
			break;
		case 2:
			TextBoxHelper.SetWatermark(tbTalk, "和大家说");
			break;
		}
	}

	public bool InConvenience()
	{
		return IMPFriend.InConvenience(Main);
	}

	public void ReSetLocal()
	{
		Main?.CleanState();
		Main?.DisplayToNomal();
		Left = (SystemParameters.PrimaryScreenWidth - ActualWidth) / 2.0;
		Top = (SystemParameters.PrimaryScreenHeight - ActualHeight) / 2.0;
	}
}
