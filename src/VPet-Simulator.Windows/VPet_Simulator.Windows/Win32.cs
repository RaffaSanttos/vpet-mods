using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace VPet_Simulator.Windows;

internal static class Win32
{
	[ComImport]
	[Guid("00021401-0000-0000-C000-000000000046")]
	internal class ShellLink
	{
	}

	[ComImport]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	[Guid("000214F9-0000-0000-C000-000000000046")]
	internal interface IShellLink
	{
		void GetPath([Out][MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, out nint pfd, int fFlags);

		void GetIDList(out nint ppidl);

		void SetIDList(nint pidl);

		void GetDescription([Out][MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);

		void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);

		void GetWorkingDirectory([Out][MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);

		void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);

		void GetArguments([Out][MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);

		void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);

		void GetHotkey(out short pwHotkey);

		void SetHotkey(short wHotkey);

		void GetShowCmd(out int piShowCmd);

		void SetShowCmd(int iShowCmd);

		void GetIconLocation([Out][MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);

		void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);

		void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, int dwReserved);

		void Resolve(nint hwnd, int fFlags);

		void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
	}

	[ComImport]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	[Guid("0000010b-0000-0000-C000-000000000046")]
	internal interface IPersistFile
	{
		void GetClassID(out Guid pClassID);

		void IsDirty();

		void Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, uint dwMode);

		void Save([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, bool fRemember);

		void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string pszFileName);

		void GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string ppszFileName);
	}

	[Flags]
	public enum ExtendedWindowStyles : long
	{
		WS_EX_ACCEPTFILES = 0x10L,
		WS_EX_APPWINDOW = 0x40000L,
		WS_EX_CLIENTEDGE = 0x200L,
		WS_EX_COMPOSITED = 0x2000000L,
		WS_EX_CONTEXTHELP = 0x400L,
		WS_EX_CONTROLPARENT = 0x10000L,
		WS_EX_DLGMODALFRAME = 1L,
		WS_EX_LAYERED = 0x80000L,
		WS_EX_LAYOUTRTL = 0x400000L,
		WS_EX_LEFT = 0L,
		WS_EX_LEFTSCROLLBAR = 0x4000L,
		WS_EX_LTRREADING = 0L,
		WS_EX_MDICHILD = 0x40L,
		WS_EX_NOACTIVATE = 0x8000000L,
		WS_EX_NOINHERITLAYOUT = 0x100000L,
		WS_EX_NOPARENTNOTIFY = 4L,
		WS_EX_NOREDIRECTIONBITMAP = 0x200000L,
		WS_EX_OVERLAPPEDWINDOW = 0x300L,
		WS_EX_PALETTEWINDOW = 0x188L,
		WS_EX_RIGHT = 0x1000L,
		WS_EX_RIGHTSCROLLBAR = 0L,
		WS_EX_RTLREADING = 0x2000L,
		WS_EX_STATICEDGE = 0x20000L,
		WS_EX_TOOLWINDOW = 0x80L,
		WS_EX_TOPMOST = 8L,
		WS_EX_TRANSPARENT = 0x20L,
		WS_EX_WINDOWEDGE = 0x100L
	}

	public static class User32
	{
		public const string LibraryName = "user32";

		public static nint GetWindowLongPtr(nint hWnd, GetWindowLongFields nIndex)
		{
			return GetWindowLongPtr(hWnd, (int)nIndex);
		}

		public static nint GetWindowLongPtr(nint hWnd, int nIndex)
		{
			if (IntPtr.Size <= 4)
			{
				return new IntPtr(GetWindowLong(hWnd, nIndex));
			}
			return GetWindowLongPtr_x64(hWnd, nIndex);
		}

		[DllImport("user32", CharSet = CharSet.Unicode)]
		[Obsolete("请使用 GetWindowLongPtr 解决 x86 和 x64 需要使用不同方法")]
		public static extern int GetWindowLong(nint hWnd, int nIndex);

		[DllImport("user32", CharSet = CharSet.Unicode, EntryPoint = "GetWindowLongPtr")]
		[Obsolete("请使用 GetWindowLongPtr 解决 x86 和 x64 需要使用不同方法")]
		public static extern nint GetWindowLongPtr_x64(nint hWnd, int nIndex);

		public static nint SetWindowLongPtr(nint hWnd, GetWindowLongFields nIndex, nint dwNewLong)
		{
			return SetWindowLongPtr(hWnd, (int)nIndex, dwNewLong);
		}

		public static nint SetWindowLongPtr(nint hWnd, int nIndex, nint dwNewLong)
		{
			if (IntPtr.Size <= 4)
			{
				return new IntPtr(SetWindowLong(hWnd, nIndex, ((IntPtr)dwNewLong).ToInt32()));
			}
			return SetWindowLongPtr_x64(hWnd, nIndex, dwNewLong);
		}

		[DllImport("user32", CharSet = CharSet.Unicode)]
		[Obsolete("请使用 SetWindowLongPtr 解决 x86 和 x64 需要使用不同方法")]
		public static extern int SetWindowLong(nint hWnd, int nIndex, int dwNewLong);

		[DllImport("user32", CharSet = CharSet.Unicode, EntryPoint = "SetWindowLongPtr")]
		[Obsolete("请使用 SetWindowLongPtr 解决 x86 和 x64 需要使用不同方法")]
		public static extern nint SetWindowLongPtr_x64(nint hWnd, int nIndex, nint dwNewLong);
	}

	internal static class Properties
	{
		public const CharSet BuildCharSet = CharSet.Unicode;
	}

	public enum GetWindowLongFields
	{
		GWL_EXSTYLE = -20,
		GWL_HINSTANCE = -6,
		GWL_HWNDPARENT = -8,
		GWL_ID = -12,
		GWL_STYLE = -16,
		GWL_USERDATA = -21,
		GWL_WNDPROC = -4
	}

	public static class Dwmapi
	{
		public const string LibraryName = "Dwmapi.dll";

		[DllImport("Dwmapi.dll", ExactSpelling = true, PreserveSig = false)]
		[return: MarshalAs(UnmanagedType.Bool)]
		public static extern bool DwmIsCompositionEnabled();
	}

	public enum WM
	{
		NULL = 0,
		CREATE = 1,
		DESTROY = 2,
		MOVE = 3,
		SIZE = 5,
		ACTIVATE = 6,
		SETFOCUS = 7,
		KILLFOCUS = 8,
		ENABLE = 10,
		SETREDRAW = 11,
		SETTEXT = 12,
		GETTEXT = 13,
		GETTEXTLENGTH = 14,
		PAINT = 15,
		CLOSE = 16,
		QUERYENDSESSION = 17,
		QUERYOPEN = 19,
		ENDSESSION = 22,
		QUIT = 18,
		ERASEBKGND = 20,
		SYSCOLORCHANGE = 21,
		SHOWWINDOW = 24,
		WININICHANGE = 26,
		SETTINGCHANGE = WININICHANGE,
		DEVMODECHANGE = 27,
		ACTIVATEAPP = 28,
		FONTCHANGE = 29,
		TIMECHANGE = 30,
		CANCELMODE = 31,
		SETCURSOR = 32,
		MOUSEACTIVATE = 33,
		CHILDACTIVATE = 34,
		QUEUESYNC = 35,
		GETMINMAXINFO = 36,
		PAINTICON = 38,
		ICONERASEBKGND = 39,
		NEXTDLGCTL = 40,
		SPOOLERSTATUS = 42,
		DRAWITEM = 43,
		MEASUREITEM = 44,
		DELETEITEM = 45,
		VKEYTOITEM = 46,
		CHARTOITEM = 47,
		SETFONT = 48,
		GETFONT = 49,
		SETHOTKEY = 50,
		GETHOTKEY = 51,
		QUERYDRAGICON = 55,
		COMPAREITEM = 57,
		GETOBJECT = 61,
		COMPACTING = 65,
		COMMNOTIFY = 68,
		WINDOWPOSCHANGING = 70,
		WINDOWPOSCHANGED = 71,
		POWER = 72,
		COPYDATA = 74,
		CANCELJOURNAL = 75,
		NOTIFY = 78,
		INPUTLANGCHANGEREQUEST = 80,
		INPUTLANGCHANGE = 81,
		TCARD = 82,
		HELP = 83,
		USERCHANGED = 84,
		NOTIFYFORMAT = 85,
		CONTEXTMENU = 123,
		STYLECHANGING = 124,
		STYLECHANGED = 125,
		DISPLAYCHANGE = 126,
		GETICON = 127,
		SETICON = 128,
		NCCREATE = 129,
		NCDESTROY = 130,
		NCCALCSIZE = 131,
		NCHITTEST = 132,
		NCPAINT = 133,
		NCACTIVATE = 134,
		GETDLGCODE = 135,
		SYNCPAINT = 136,
		NCMOUSEMOVE = 160,
		NCLBUTTONDOWN = 161,
		NCLBUTTONUP = 162,
		NCLBUTTONDBLCLK = 163,
		NCRBUTTONDOWN = 164,
		NCRBUTTONUP = 165,
		NCRBUTTONDBLCLK = 166,
		NCMBUTTONDOWN = 167,
		NCMBUTTONUP = 168,
		NCMBUTTONDBLCLK = 169,
		NCXBUTTONDOWN = 171,
		NCXBUTTONUP = 172,
		NCXBUTTONDBLCLK = 173,
		INPUT_DEVICE_CHANGE = 254,
		INPUT = 255,
		KEYFIRST = 256,
		KEYDOWN = KEYFIRST,
		KEYUP = 257,
		CHAR = 258,
		DEADCHAR = 259,
		SYSKEYDOWN = 260,
		SYSKEYUP = 261,
		SYSCHAR = 262,
		SYSDEADCHAR = 263,
		UNICHAR = 265,
		KEYLAST = UNICHAR,
		IME_STARTCOMPOSITION = 269,
		IME_ENDCOMPOSITION = 270,
		IME_COMPOSITION = 271,
		IME_KEYLAST = IME_COMPOSITION,
		INITDIALOG = 272,
		COMMAND = 273,
		SYSCOMMAND = 274,
		TIMER = 275,
		HSCROLL = 276,
		VSCROLL = 277,
		INITMENU = 278,
		INITMENUPOPUP = 279,
		GESTURE = 281,
		GESTURENOTIFY = 282,
		MENUSELECT = 287,
		MENUCHAR = 288,
		ENTERIDLE = 289,
		MENURBUTTONUP = 290,
		MENUDRAG = 291,
		MENUGETOBJECT = 292,
		UNINITMENUPOPUP = 293,
		MENUCOMMAND = 294,
		CHANGEUISTATE = 295,
		UPDATEUISTATE = 296,
		QUERYUISTATE = 297,
		CTLCOLORMSGBOX = 306,
		CTLCOLOREDIT = 307,
		CTLCOLORLISTBOX = 308,
		CTLCOLORBTN = 309,
		CTLCOLORDLG = 310,
		CTLCOLORSCROLLBAR = 311,
		CTLCOLORSTATIC = 312,
		MOUSEFIRST = 512,
		MOUSEMOVE = MOUSEFIRST,
		LBUTTONDOWN = 513,
		LBUTTONUP = 514,
		LBUTTONDBLCLK = 515,
		RBUTTONDOWN = 516,
		RBUTTONUP = 517,
		RBUTTONDBLCLK = 518,
		MBUTTONDOWN = 519,
		MBUTTONUP = 520,
		MBUTTONDBLCLK = 521,
		MOUSEWHEEL = 522,
		XBUTTONDOWN = 523,
		XBUTTONUP = 524,
		XBUTTONDBLCLK = 525,
		MOUSEHWHEEL = 526,
		MOUSELAST = MOUSEHWHEEL,
		PARENTNOTIFY = 528,
		ENTERMENULOOP = 529,
		EXITMENULOOP = 530,
		NEXTMENU = 531,
		SIZING = 532,
		CAPTURECHANGED = 533,
		MOVING = 534,
		POWERBROADCAST = 536,
		DEVICECHANGE = 537,
		MDICREATE = 544,
		MDIDESTROY = 545,
		MDIACTIVATE = 546,
		MDIRESTORE = 547,
		MDINEXT = 548,
		MDIMAXIMIZE = 549,
		MDITILE = 550,
		MDICASCADE = 551,
		MDIICONARRANGE = 552,
		MDIGETACTIVE = 553,
		MDISETMENU = 560,
		ENTERSIZEMOVE = 561,
		EXITSIZEMOVE = 562,
		DROPFILES = 563,
		MDIREFRESHMENU = 564,
		POINTERDEVICECHANGE = 568,
		POINTERDEVICEINRANGE = 569,
		POINTERDEVICEOUTOFRANGE = 570,
		TOUCH = 576,
		NCPOINTERUPDATE = 577,
		NCPOINTERDOWN = 578,
		NCPOINTERUP = 579,
		POINTERUPDATE = 581,
		POINTERDOWN = 582,
		POINTERUP = 583,
		POINTERENTER = 585,
		POINTERLEAVE = 586,
		POINTERACTIVATE = 587,
		POINTERCAPTURECHANGED = 588,
		TOUCHHITTESTING = 589,
		POINTERWHEEL = 590,
		POINTERHWHEEL = 591,
		IME_SETCONTEXT = 641,
		IME_NOTIFY = 642,
		IME_CONTROL = 643,
		IME_COMPOSITIONFULL = 644,
		IME_SELECT = 645,
		IME_CHAR = 646,
		IME_REQUEST = 648,
		IME_KEYDOWN = 656,
		IME_KEYUP = 657,
		MOUSEHOVER = 673,
		MOUSELEAVE = 675,
		NCMOUSEHOVER = 672,
		NCMOUSELEAVE = 674,
		WTSSESSION_CHANGE = 689,
		TABLET_FIRST = 704,
		TABLET_LAST = 735,
		DPICHANGED = 736,
		CUT = 768,
		COPY = 769,
		PASTE = 770,
		CLEAR = 771,
		UNDO = 772,
		RENDERFORMAT = 773,
		RENDERALLFORMATS = 774,
		DESTROYCLIPBOARD = 775,
		DRAWCLIPBOARD = 776,
		PAINTCLIPBOARD = 777,
		VSCROLLCLIPBOARD = 778,
		SIZECLIPBOARD = 779,
		ASKCBFORMATNAME = 780,
		CHANGECBCHAIN = 781,
		HSCROLLCLIPBOARD = 782,
		QUERYNEWPALETTE = 783,
		PALETTEISCHANGING = 784,
		PALETTECHANGED = 785,
		HOTKEY = 786,
		PRINT = 791,
		PRINTCLIENT = 792,
		APPCOMMAND = 793,
		THEMECHANGED = 794,
		CLIPBOARDUPDATE = 797,
		DWMCOMPOSITIONCHANGED = 798,
		DWMNCRENDERINGCHANGED = 799,
		DWMCOLORIZATIONCOLORCHANGED = 800,
		DWMWINDOWMAXIMIZEDCHANGE = 801,
		DWMSENDICONICTHUMBNAIL = 803,
		DWMSENDICONICLIVEPREVIEWBITMAP = 806,
		GETTITLEBARINFOEX = 831,
		HANDHELDFIRST = 856,
		HANDHELDLAST = 863,
		AFXFIRST = 864,
		AFXLAST = 895,
		PENWINFIRST = 896,
		PENWINLAST = 911,
		APP = 32768,
		USER = 1024
	}

	public static class AuthenticodeHelper
	{
		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		private struct WINTRUST_FILE_INFO
		{
			public uint cbStruct;

			[MarshalAs(UnmanagedType.LPWStr)]
			public string pcwszFilePath;

			public nint hFile;

			public nint pgKnownSubject;
		}

		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		private struct WINTRUST_DATA
		{
			public uint cbStruct;

			public nint pPolicyCallbackData;

			public nint pSIPClientData;

			public uint dwUIChoice;

			public uint fdwRevocationChecks;

			public uint dwUnionChoice;

			public nint pFile;

			public uint dwStateAction;

			public nint hWVTStateData;

			public nint pwszURLReference;

			public uint dwProvFlags;

			public uint dwUIContext;
		}

		private static readonly Guid WinTrustActionGenericVerifyV2 = new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE");

		private const uint WTD_UI_NONE = 2u;

		private const uint WTD_REVOKE_NONE = 0u;

		private const uint WTD_CHOICE_FILE = 1u;

		private const uint WTD_STATEACTION_IGNORE = 0u;

		[DllImport("wintrust.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
		private static extern int WinVerifyTrust(nint hwnd, ref Guid pgActionID, ref WINTRUST_DATA pWVTData);

		public static bool Verify(string filePath)
		{
			filePath = Path.GetFullPath(filePath);
			WINTRUST_FILE_INFO structure = new WINTRUST_FILE_INFO
			{
				cbStruct = (uint)Marshal.SizeOf<WINTRUST_FILE_INFO>(),
				pcwszFilePath = filePath,
				hFile = IntPtr.Zero,
				pgKnownSubject = IntPtr.Zero
			};
			nint num = Marshal.AllocHGlobal(Marshal.SizeOf<WINTRUST_FILE_INFO>());
			bool flag = false;
			try
			{
				Marshal.StructureToPtr(structure, num, fDeleteOld: false);
				flag = true;
				WINTRUST_DATA pWVTData = new WINTRUST_DATA
				{
					cbStruct = (uint)Marshal.SizeOf<WINTRUST_DATA>(),
					dwUIChoice = 2u,
					fdwRevocationChecks = 0u,
					dwUnionChoice = 1u,
					pFile = num,
					dwStateAction = 0u,
					hWVTStateData = IntPtr.Zero,
					pwszURLReference = IntPtr.Zero,
					dwProvFlags = 0u,
					dwUIContext = 0u
				};
				Guid pgActionID = WinTrustActionGenericVerifyV2;
				return WinVerifyTrust(new IntPtr(-1), ref pgActionID, ref pWVTData) == 0;
			}
			finally
			{
				if (flag)
				{
					Marshal.DestroyStructure<WINTRUST_FILE_INFO>(num);
				}
				Marshal.FreeHGlobal(num);
			}
		}
	}
}
