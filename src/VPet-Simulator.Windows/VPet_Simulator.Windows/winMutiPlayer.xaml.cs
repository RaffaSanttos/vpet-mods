using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LinePutScript.Localization.WPF;
using Panuon.WPF.UI;
using Steamworks;
using Steamworks.Data;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows;

public partial class winMutiPlayer : WindowX, IMPWindows, IComponentConnector
{
	public class SelfFriends : IMPFriend
	{
		private MainWindow mw;

		private Lobby lb;

		private Friend friend;

		private winMutiPlayer? wmp => mw.winMutiPlayer;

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

		public string Name => friend.Name;

		public ImageSource Avatar
		{
			get
			{
				Task<Steamworks.Data.Image?> mediumAvatarAsync = friend.GetMediumAvatarAsync();
				mediumAvatarAsync.Wait();
				return ConvertToImageSource(mediumAvatarAsync.Result);
			}
		}

		public GameCore Core => mw.Core;

		public ImageResources ImageSources => mw.ImageSources;

		public string SetPetGraph => mw.Set.PetGraph;

		public Main Main => mw.Main;

		public bool NOTouch => mw.Set.MPNOTouch;

		public SelfFriends(MainWindow mw, Lobby lb)
		{
			this.mw = mw;
			this.lb = lb;
			friend = lb.Members.First((Friend x) => (ulong)x.Id == (ulong)SteamClient.SteamId);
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

		public void DisplayFoodAnimation(string graphName, ImageSource imageSource)
		{
			mw.DisplayFoodAnimation(graphName, imageSource);
		}

		public bool InConvenience()
		{
			return IMPFriend.InConvenience(Main);
		}
	}

	public Lobby lb;

	private readonly MainWindow mw;

	public List<MPFriends> MPFriends = new List<MPFriends>();

	public List<MPUserControl> MPUserControls = new List<MPUserControl>();

	private GraphInfo lastgraph = new GraphInfo
	{
		Type = GraphInfo.GraphType.Common
	};

	private double giveprice;

	private bool isOPEN = true;

	public ulong HostID { get; set; }

	public bool IsHost { get; set; }

	public ulong LobbyID => lb.Id.Value;

	public bool Joinable { get; set; } = true;

	public IEnumerable<IMPFriend> Friends => MPFriends;

	public bool IsGameRunning { get; set; }

	public TabControl TabControl => tabControl;

	public event Action<ulong>? OnMemberLeave;

	public event Action<ulong>? OnMemberJoined;

	public event Action<ulong, MPMessage>? ReceivedMessage;

	public event Action? ClosingMutiPlayer;

	public winMutiPlayer(MainWindow mw, ulong? lobbyid = null)
	{
		InitializeComponent();
		this.mw = mw;
		if (mw.Core.Save.Mode == IGameSave.ModeType.Ill)
		{
			MessageBoxX.Show("{0}生病了,无法创建或者加入访客表".Translate());
			Close();
			return;
		}
		swAllowTouch.IsChecked = !mw.Set.MPNOTouch;
		if (!lobbyid.HasValue)
		{
			CreateLobby();
		}
		else
		{
			JoinLobby(lobbyid.Value);
		}
	}

	public async void JoinLobby(ulong lobbyid)
	{
		Lobby? lobby = await SteamMatchmaking.JoinLobbyAsync(lobbyid);
		if (!lobby.HasValue || lobby.Value.Owner.Id.Value == 0L)
		{
			MessageBoxX.Show("加入访客表失败，可能是房间已关闭".Translate());
			Close();
			return;
		}
		lb = lobby.Value;
		ShowLobbyInfo();
		Task.Run(async () =>
		{
			if (int.TryParse(await mw.GetVPetRoom("SteamRoomGetFixID", 0, lb.Id.Value), out var FixID))
			{
				Dispatcher.Invoke(() =>
				{
					lbLFix.Text = "V" + FixID;
					btnRels.Visibility = Visibility.Collapsed;
					panFixID.Visibility = Visibility.Visible;
				});
			}
		});
	}

	public async void CreateLobby()
	{
		Lobby? lobby = await SteamMatchmaking.CreateLobbyAsync();
		if (!lobby.HasValue)
		{
			MessageBoxX.Show("创建访客表失败，请检查网络连接或重启游戏".Translate());
			Close();
			return;
		}
		lb = lobby.Value;
		lb.SetJoinable(b: true);
		lb.SetPublic();
		lb.SetData("isvpets", "true");
		IsHost = true;
		swAllowJoin.IsEnabled = true;
		ShowLobbyInfo();
		Task.Run(async () =>
		{
			if (int.TryParse(await mw.GetVPetRoom("SteamRoomSet", 0, lb.Id.Value), out var FixID))
			{
				Dispatcher.Invoke(() =>
				{
					lbLFix.Text = "V" + FixID;
					panFixID.Visibility = Visibility.Visible;
				});
			}
		});
	}

	public static ImageSource ConvertToImageSource(Steamworks.Data.Image? img)
	{
		if (!img.HasValue)
		{
			return new BitmapImage(new Uri("pack://application:,,,/Res/vpeticon.png"));
		}
		Steamworks.Data.Image value = img.Value;
		int stride = (int)((value.Width * 32 + 7) / 8);
		for (int i = 0; i < value.Data.Length; i += 4)
		{
			byte b = value.Data[i];
			value.Data[i] = value.Data[i + 2];
			value.Data[i + 2] = b;
		}
		BitmapSource source = BitmapSource.Create((int)value.Width, (int)value.Height, 96.0, 96.0, PixelFormats.Bgra32, null, value.Data, stride);
		MemoryStream memoryStream = new MemoryStream();
		PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
		pngBitmapEncoder.Frames.Add(BitmapFrame.Create(source));
		pngBitmapEncoder.Save(memoryStream);
		memoryStream.Seek(0L, SeekOrigin.Begin);
		return BitmapFrame.Create(memoryStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
	}

	public void ShowLobbyInfo()
	{
		giveprice = -1000 - (100 * (mw.GameSavesData.GameSave.LevelMax + 1) + mw.GameSavesData.GameSave.Level) * 100;
		Task.Run(async () =>
		{
			lb.SetMemberData("save", mw.GameSavesData.GameSave.ToLine().ToString());
			lb.SetMemberData("onmod", mw.Set.FindLine("onmod")?.ToString() ?? "onmod");
			lb.SetMemberData("petgraph", mw.Set.PetGraph);
			lb.SetMemberData("notouch", mw.Set.MPNOTouch.ToString());
			lb.SetMemberData("hash", mw.HashCheck.ToString());
			SteamMatchmaking.OnLobbyMemberJoined += SteamMatchmaking_OnLobbyMemberJoined;
			SteamMatchmaking.OnLobbyMemberLeave += SteamMatchmaking_OnLobbyMemberLeave;
			SteamMatchmaking.OnLobbyDataChanged += SteamMatchmaking_OnLobbyDataChanged;
			Steamworks.Data.Image? img = await lb.Owner.GetMediumAvatarAsync();
			Dispatcher.Invoke(() =>
			{
				hostName.Text = lb.Owner.Name;
				HostID = lb.Owner.Id.Value;
				lbLid.Text = lb.Id.Value.ToString("x");
				HostHead.ImageSource = ConvertToImageSource(img);
			});
			SteamNetworking.AllowP2PPacketRelay(allow: true);
			SteamNetworking.OnP2PSessionRequest = (SteamId steamid) =>
			{
				SteamNetworking.AcceptP2PSessionWithUser(steamid);
			};
			mw.Main.GraphDisplayHandler += Main_GraphDisplayHandler;
			mw.Main.TimeHandle += Main_TimeHandle;
			if (IsHost)
			{
				Dispatcher.Invoke(() =>
				{
					hostPet.Text = mw.GameSavesData.GameSave.Name;
					Title = "{0}的访客表".Translate(mw.GameSavesData.GameSave.Name);
				});
			}
			foreach (Friend v in lb.Members)
			{
				if ((ulong)v.Id != (ulong)SteamClient.SteamId)
				{
					MPFriends mpf = Dispatcher.Invoke(() =>
					{
						MPFriends mPFriends = new MPFriends(this, mw, lb, v);
						MPFriends.Add(mPFriends);
						mPFriends.Show();
						MPUserControl mPUserControl = new MPUserControl(this, mPFriends);
						MUUCList.Children.Add(mPUserControl);
						MPUserControls.Add(mPUserControl);
						return mPFriends;
					});
					if ((ulong)v.Id == (ulong)lb.Owner.Id)
					{
						Task.Run(() =>
						{
							while (!mpf.Loaded)
							{
								Thread.Sleep(500);
							}
							Dispatcher.Invoke(() =>
							{
								Title = "{0}的访客表".Translate(mpf.Core.Save.Name);
								hostPet.Text = mpf.Core.Save.Name;
							});
						});
					}
				}
			}
			mw.MutiPlayerStart(this);
			Log("已成功连接到访客表".Translate());
			LoopP2PPacket();
		});
	}

	private void Main_TimeHandle(Main obj)
	{
		lb.SetMemberData("save", mw.GameSavesData.GameSave.ToLine().ToString());
	}

	private void SteamMatchmaking_OnLobbyDataChanged(Lobby lobby)
	{
		if ((ulong)lb.Id != (ulong)lobby.Id)
		{
			return;
		}
		if (lb.GetData("kick") == SteamClient.SteamId.Value.ToString())
		{
			Task.Run(() => MessageBox.Show("访客表已被房主{0}关闭".Translate(lb.Owner.Name)));
			lb.Leave();
			lb = default;
			Close();
		}
		if (lb.GetData("nojoin") == "true")
		{
			Joinable = false;
			Dispatcher.Invoke(() => swAllowJoin.IsChecked = false);
		}
		else
		{
			Joinable = true;
			Dispatcher.Invoke(() => swAllowJoin.IsChecked = true);
		}
	}

	private void SteamMatchmaking_OnLobbyMemberLeave(Lobby lobby, Friend friend)
	{
		if ((ulong)lobby.Id != (ulong)lb.Id)
		{
			return;
		}
		OnMemberLeave?.Invoke(friend.Id);
		if ((ulong)friend.Id == HostID)
		{
			Task.Run(() => MessageBox.Show("访客表已被房主{0}关闭".Translate(friend.Name)));
			lb = default;
			Close();
			return;
		}
		MPUserControl mPUserControl = MPUserControls.Find((MPUserControl x) => (ulong)x.mpf.friend.Id == (ulong)friend.Id);
		if (mPUserControl != null)
		{
			MPUserControls.Remove(mPUserControl);
			MUUCList.Children.Remove(mPUserControl);
			MPFriends.Remove(mPUserControl.mpf);
			mPUserControl.mpf.Quit();
		}
		Log("好友{0}已退出访客表".Translate(friend.Name));
	}

	private void Main_GraphDisplayHandler(GraphInfo info)
	{
		if (info.Type != GraphInfo.GraphType.Shutdown && info.Type != GraphInfo.GraphType.Common && info.Type != GraphInfo.GraphType.Raised_Dynamic && info.Type != GraphInfo.GraphType.Raised_Static && info.Type != GraphInfo.GraphType.Say && (lastgraph.Type != info.Type || lastgraph.Animat != info.Animat || !(info.Name == lastgraph.Name)))
		{
			lastgraph = info;
			MPMessage msg = default;
			msg.Type = 2;
			msg.SetContent(info);
			msg.To = SteamClient.SteamId.Value;
			SendMessageALL(msg);
		}
	}

	public bool SendMessage(ulong friendid, MPMessage msg)
	{
		byte[] data = MPMessage.ConverTo(msg);
		return SteamNetworking.SendP2PPacket(friendid, data);
	}

	public void SendMessageALL(MPMessage msg)
	{
		byte[] data = MPMessage.ConverTo(msg);
		for (int i = 0; i < MPFriends.Count; i++)
		{
			SteamNetworking.SendP2PPacket(MPFriends[i].friend.Id, data);
		}
	}

	public void Log(string message)
	{
		Dispatcher.Invoke(() =>
		{
			tbLog.AppendText($"[{DateTime.Now.ToShortTimeString()}]{message}\n");
		});
	}

	private void SteamMatchmaking_OnLobbyMemberJoined(Lobby lobby, Friend friend)
	{
		if ((ulong)lobby.Id == (ulong)lb.Id && MPFriends.Find((MPFriends x) => (ulong)x.friend.Id == (ulong)friend.Id) == null)
		{
			Log("好友{0}已加入访客表".Translate(friend.Name));
			MPFriends mPFriends = new MPFriends(this, mw, lb, friend);
			MPFriends.Add(mPFriends);
			mPFriends.Show();
			MPUserControl mPUserControl = new MPUserControl(this, mPFriends);
			MUUCList.Children.Add(mPUserControl);
			MPUserControls.Add(mPUserControl);
			OnMemberJoined?.Invoke(friend.Id);
		}
	}

	private void LoopP2PPacket()
	{
		while (isOPEN)
		{
			try
			{
				while (SteamNetworking.IsP2PPacketAvailable())
				{
					P2Packet? p2Packet = SteamNetworking.ReadP2PPacket();
					if (p2Packet.HasValue)
					{
						SteamId From = p2Packet.Value.SteamId;
						MPMessage MSG = MPMessage.ConverTo(p2Packet.Value.Data);
						ReceivedMessage?.Invoke(From.Value, MSG);
						switch (MSG.Type)
						{
						case 2:
							MPFriends.Find((MPFriends x) => (ulong)x.friend.Id == MSG.To)?.DisplayGraph(MSG.GetContent<GraphInfo>());
							break;
						case 1:
							MPFriends.Find((MPFriends x) => (ulong)x.friend.Id == MSG.To)?.DisplayMessage(MSG.GetContent<MPMessage.Chat>());
							break;
						case 3:
						{
							string name = lb.Members.First((Friend x) => (ulong)x.Id == (ulong)From).Name;
							MPMessage.Interact content2 = MSG.GetContent<MPMessage.Interact>();
							if (MSG.To == SteamClient.SteamId.Value)
							{
								if (mw.Set.MPNOTouch)
								{
									return;
								}
								bool flag = !IMPFriend.InConvenience(mw.Main);
								switch (content2)
								{
								case MPMessage.Interact.TouchHead:
									mw.Main.LabelDisplayShow("{0}在摸{1}的头".Translate(name, mw.Core.Save.Name), 3000);
									if (flag)
									{
										DisplayNOCALTouchHead();
									}
									break;
								case MPMessage.Interact.TouchBody:
									mw.Main.LabelDisplayShow("{0}在摸{1}的头".Translate(name, mw.Core.Save.Name), 3000);
									if (flag)
									{
										DisplayNOCALTouchBody();
									}
									break;
								case MPMessage.Interact.TouchPinch:
									mw.Main.LabelDisplayShow("{0}在捏{1}的脸".Translate(name, mw.Core.Save.Name), 3000);
									if (flag)
									{
										DisplayNOCALTouchPinch();
									}
									break;
								}
							}
							else
							{
								MPFriends.Find((MPFriends x) => (ulong)x.friend.Id == MSG.To)?.ActiveInteract(name, content2);
							}
							break;
						}
						case 4:
						{
							string name = lb.Members.First((Friend x) => (ulong)x.Id == (ulong)From).Name;
							MPMessage.Feed content = MSG.GetContent<MPMessage.Feed>();
							if (MSG.To == SteamClient.SteamId.Value)
							{
								Food item = content.Item;
								content.Item.ImageSource = Dispatcher.Invoke(() => mw.ImageSources.FindImage("food_" + (item.Image ?? item.Name), "food"));
								mw.DisplayFoodAnimation(content.Item.GetGraph(), content.Item.ImageSource);
								if (content.EnableFunction)
								{
									mw.Main.LabelDisplayShow("{0}花费${3}给{1}买了{2}".Translate(name, mw.GameSavesData.GameSave.Name, content.Item.TranslateName, content.Item.Price), 6000);
									Log("{0}花费${3}给{1}买了{2}".Translate(name, mw.GameSavesData.GameSave.Name, content.Item.TranslateName, content.Item.Price));
									if (item.Price >= 10.0 && item.Price <= (double)((100 * (mw.GameSavesData.GameSave.LevelMax + 1) + mw.GameSavesData.GameSave.Level) * 10) && item.Health >= 0.0 && item.Exp >= 0 && item.Likability >= 0.0 && giveprice < 0.0 && item.Strength >= 0.0 && item.StrengthDrink >= 0.0 && item.StrengthFood >= 0.0 && item.Feeling >= 0.0)
									{
										giveprice += item.Price;
										mw.TakeItemHandle(item, 1, "friend");
										mw.TakeItem(content.Item);
									}
								}
								else
								{
									mw.Main.LabelDisplayShow("{0}给{1}买了{2}".Translate(name, mw.GameSavesData.GameSave.Name, content.Item.TranslateName), 6000);
									Log("{0}给{1}买了{2}".Translate(name, mw.GameSavesData.GameSave.Name, content.Item.TranslateName));
								}
							}
							else
							{
								MPFriends.Find((MPFriends x) => (ulong)x.friend.Id == MSG.To)?.Feed(name, content);
							}
							break;
						}
						}
					}
					Thread.Sleep(100);
				}
				Thread.Sleep(1000);
			}
			catch
			{
			}
		}
	}

	private void Window_Closed(object sender, EventArgs e)
	{
		mw.Main.TimeHandle -= Main_TimeHandle;
		mw.Main.GraphDisplayHandler -= Main_GraphDisplayHandler;
		SteamMatchmaking.OnLobbyMemberJoined -= SteamMatchmaking_OnLobbyMemberJoined;
		SteamMatchmaking.OnLobbyMemberLeave -= SteamMatchmaking_OnLobbyMemberLeave;
		SteamMatchmaking.OnLobbyDataChanged -= SteamMatchmaking_OnLobbyDataChanged;
		lb.Leave();
		for (int i = 0; i < MPFriends.Count; i++)
		{
			MPFriends[i].Quit();
		}
		mw.winMutiPlayer = null;
	}

	private void Window_Closing(object sender, CancelEventArgs e)
	{
		if (!lb.Equals(default(Lobby)) && MessageBoxX.Show("确定要关闭访客表吗?".Translate(), "离开访客表".Translate(), MessageBoxButton.YesNo) != MessageBoxResult.Yes)
		{
			e.Cancel = true;
			return;
		}
		ClosingMutiPlayer?.Invoke();
		isOPEN = false;
	}

	private void swAllowJoin_Checked(object sender, RoutedEventArgs e)
	{
		lb.SetData("nojoin", "false");
		lb.SetJoinable(b: true);
	}

	private void swAllowJoin_Unchecked(object sender, RoutedEventArgs e)
	{
		lb.SetData("nojoin", "true");
		lb.SetJoinable(b: false);
	}

	public void DisplayNOCALTouchHead()
	{
		if (mw.Main.DisplayType.Type == GraphInfo.GraphType.Touch_Head)
		{
			if (mw.Main.DisplayType.Animat == GraphInfo.AnimatType.A_Start)
			{
				return;
			}
			if (mw.Main.DisplayType.Animat == GraphInfo.AnimatType.B_Loop)
			{
				if (Dispatcher.Invoke(() => mw.Main.PetGrid.Tag) is IGraph graph && graph.GraphInfo.Type == GraphInfo.GraphType.Touch_Head && graph.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph.SetContinue();
					return;
				}
				if (Dispatcher.Invoke(() => mw.Main.PetGrid2.Tag) is IGraph graph2 && graph2.GraphInfo.Type == GraphInfo.GraphType.Touch_Head && graph2.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph2.SetContinue();
					return;
				}
			}
		}
		mw.Main.Display(GraphInfo.GraphType.Touch_Head, GraphInfo.AnimatType.A_Start, (string graphname) =>
		{
			mw.Main.Display(graphname, GraphInfo.AnimatType.B_Loop, (string name) =>
			{
				mw.Main.Display(name, GraphInfo.AnimatType.B_Loop, (string graphname2) =>
				{
					mw.Main.DisplayCEndtoNomal(graphname2);
				});
			});
		});
	}

	public void DisplayNOCALTouchBody()
	{
		if (mw.Main.DisplayType.Type == GraphInfo.GraphType.Touch_Body)
		{
			if (mw.Main.DisplayType.Animat == GraphInfo.AnimatType.A_Start)
			{
				return;
			}
			if (mw.Main.DisplayType.Animat == GraphInfo.AnimatType.B_Loop)
			{
				if (Dispatcher.Invoke(() => mw.Main.PetGrid.Tag) is IGraph graph && graph.GraphInfo.Type == GraphInfo.GraphType.Touch_Body && graph.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph.SetContinue();
					return;
				}
				if (Dispatcher.Invoke(() => mw.Main.PetGrid2.Tag) is IGraph graph2 && graph2.GraphInfo.Type == GraphInfo.GraphType.Touch_Body && graph2.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph2.SetContinue();
					return;
				}
			}
		}
		mw.Main.Display(GraphInfo.GraphType.Touch_Body, GraphInfo.AnimatType.A_Start, (string graphname) =>
		{
			mw.Main.Display(graphname, GraphInfo.AnimatType.B_Loop, (string name) =>
			{
				mw.Main.Display(name, GraphInfo.AnimatType.B_Loop, (string graphname2) =>
				{
					mw.Main.DisplayCEndtoNomal(graphname2);
				});
			});
		});
	}

	public void DisplayNOCALTouchPinch()
	{
		if (mw.Main.DisplayType.Name == "pinch")
		{
			if (mw.Main.DisplayType.Animat == GraphInfo.AnimatType.A_Start)
			{
				return;
			}
			if (mw.Main.DisplayType.Animat == GraphInfo.AnimatType.B_Loop)
			{
				if (Dispatcher.Invoke(() => mw.Main.PetGrid.Tag) is IGraph graph && graph.GraphInfo.Type == GraphInfo.GraphType.Touch_Head && graph.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph.SetContinue();
					return;
				}
				if (Dispatcher.Invoke(() => mw.Main.PetGrid2.Tag) is IGraph graph2 && graph2.GraphInfo.Type == GraphInfo.GraphType.Touch_Head && graph2.GraphInfo.Animat == GraphInfo.AnimatType.B_Loop)
				{
					graph2.SetContinue();
					return;
				}
			}
		}
		mw.Main.Display("pinch", GraphInfo.AnimatType.A_Start, (string graphname) =>
		{
			mw.Main.Display(graphname, GraphInfo.AnimatType.B_Loop, (string name) =>
			{
				mw.Main.Display(name, GraphInfo.AnimatType.B_Loop, (string graphname2) =>
				{
					mw.Main.DisplayCEndtoNomal(graphname2);
				});
			});
		});
	}

	private void swAllowTouch_Checked(object sender, RoutedEventArgs e)
	{
		if (mw != null)
		{
			lb.SetMemberData("notouch", "false");
			mw.Set.MPNOTouch = false;
		}
	}

	private void swAllowTouch_Unchecked(object sender, RoutedEventArgs e)
	{
		if (mw != null)
		{
			lb.SetMemberData("notouch", "true");
			mw.Set.MPNOTouch = true;
		}
	}

	public IMPFriend SelftoIMPFriend()
	{
		return new SelfFriends(mw, lb);
	}

	private void btnRels_Click(object sender, RoutedEventArgs e)
	{
		btnRels.IsEnabled = false;
		Task.Run(async () =>
		{
			if (!int.TryParse(await mw.GetVPetRoom("SteamRoomReset", 0, lb.Id.Value), out var FixID))
			{
				Dispatcher.Invoke(() =>
				{
					lbLFix.Text = "ERROR";
					btnRels.IsEnabled = true;
				});
			}
			else
			{
				Dispatcher.Invoke(() =>
				{
					lbLFix.Text = "V" + FixID;
				});
				Thread.Sleep(3000);
				Dispatcher.Invoke(() =>
				{
					btnRels.IsEnabled = true;
				});
			}
		});
	}
}
