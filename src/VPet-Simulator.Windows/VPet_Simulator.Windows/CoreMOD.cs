using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography.X509Certificates;
using LinePutScript;
using LinePutScript.Converter;
using LinePutScript.Dictionary;
using LinePutScript.Localization.WPF;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows;

internal class CoreMOD : IModInfo
{
	public static readonly string[] OnModDefList = new string[2] { "Core", "PCat" };

	public static string? NowLoading = null;

	public bool SuccessLoad = true;

	public WorkshopProbablyCheck.PluginScanResult? PluginScan;

	public DateTime CacheDate;

	public string ErrorMessage = string.Empty;

	public static HashSet<string> LoadedDLL { get; } = new HashSet<string>
	{
		"Panuon.WPF.dll", "steam_api.dll", "Panuon.WPF.UI.dll", "steam_api64.dll", "LinePutScript.dll", "Facepunch.Steamworks.Win32.dll", "Facepunch.Steamworks.Win64.dll", "VPet-Simulator.Core.dll", "VPet-Simulator.Windows.Interface.dll", "LinePutScript.Localization.WPF.dll",
		"NAudio.Asio.dll", "libSkiaSharp.dll", "NAudio.Core.dll", "NAudio.dll", "SkiaSharp.dll", "NAudio.Midi.dll", "NAudio.Wasapi.dll", "NAudio.WinForms.dll", "NAudio.WinMM.dll", "WpfAnimatedGif.dll"
	};

	public static Dictionary<string, (Type Type, string Hash)> LoadPlug { get; } = new Dictionary<string, (Type, string)>(StringComparer.OrdinalIgnoreCase);

	public string Name { get; set; } = string.Empty;

	public string Author { get; set; } = string.Empty;

	public long AuthorID { get; set; }

	public ulong ItemID { get; set; }

	public long sAuthorID { get; set; }

	public long sItemID { get; set; }

	public string Intro { get; set; } = string.Empty;

	public DirectoryInfo Path { get; set; }

	public int GameVer { get; set; }

	public int Ver { get; set; }

	public HashSet<string> Tag { get; set; } = new HashSet<string>();

	public static string INTtoVER(int ver)
	{
		if (ver < 10000)
		{
			return $"{ver / 100}.{ver % 100:00}";
		}
		return $"{ver / 10000}.{ver % 10000 / 100}.{ver % 100:00}";
	}

	public static void LoadImage(MainWindow mw, DirectoryInfo di, string pre = "")
	{
		foreach (FileInfo item in di.EnumerateFiles("*.png"))
		{
			mw.ImageSources.AddSource(pre + item.Name.ToLowerInvariant().Substring(0, item.Name.Length - 4), item.FullName);
		}
		foreach (DirectoryInfo item2 in di.EnumerateDirectories())
		{
			LoadImage(mw, item2, pre + item2.Name + "_");
		}
		foreach (FileInfo item3 in di.EnumerateFiles("*.lps"))
		{
			LpsDocument lpsDocument = new LpsDocument(File.ReadAllText(item3.FullName));
			if (item3.Name.ToLowerInvariant().StartsWith("set_"))
			{
				foreach (ILine item4 in lpsDocument)
				{
					mw.ImageSources.ImageSetting.AddorReplaceLine(item4);
				}
			}
			else
			{
				mw.ImageSources.AddImages(lpsDocument, di.FullName);
			}
		}
	}

	public static void LoadFile(MainWindow mw, DirectoryInfo di, string pre = "")
	{
		foreach (FileInfo item in di.EnumerateFiles())
		{
			mw.FileSources.AddSource(pre + item.Name, item.FullName);
		}
		foreach (DirectoryInfo item2 in di.EnumerateDirectories())
		{
			LoadFile(mw, item2, pre + item2.Name + "_");
		}
	}

	public CoreMOD(DirectoryInfo directory, MainWindow mw, long steamItemId = 0L, long steamAuthorId = 0L)
	{
		try
		{
			Path = directory;
			sItemID = steamItemId;
			sAuthorID = steamAuthorId;
			LpsDocument lpsDocument = new LpsDocument(File.ReadAllText(directory.FullName + "\\info.lps"));
			Name = lpsDocument.FindLine("vupmod").Info;
			NowLoading = Name;
			Intro = lpsDocument.FindLine("intro").Info;
			GameVer = lpsDocument.FindSub("gamever").InfoToInt;
			Ver = lpsDocument.FindSub("ver").InfoToInt;
			Author = lpsDocument.FindSub("author").Info.Split('[').First();
			if (lpsDocument.FindLine("authorid") != null)
			{
				AuthorID = lpsDocument.FindLine("authorid").InfoToInt64;
			}
			else
			{
				AuthorID = 0L;
			}
			if (lpsDocument.FindLine("itemid") != null)
			{
				ItemID = Convert.ToUInt64(lpsDocument.FindLine("itemid").info);
			}
			else
			{
				ItemID = 0uL;
			}
			CacheDate = lpsDocument.GetDateTime("cachedate", DateTime.MinValue);
			foreach (ISub item in lpsDocument["dllskip"])
			{
				LoadedDLL.Add(item.Name);
			}
			if (CacheDate > DateTime.Now)
			{
				CacheDate = DateTime.MinValue;
			}
			ILine[] array = lpsDocument.FindAllLine("lang");
			foreach (ILine line in array)
			{
				List<ILine> list = new List<ILine>();
				foreach (ISub item2 in line)
				{
					list.Add(new Line(item2.Name, item2.info, ""));
				}
				LocalizeCore.AddCulture(line.info, list);
			}
			if (mw.CoreMODs.FirstOrDefault((CoreMOD x) => x.Name == Name) != null)
			{
				Name = Name + "(" + "MOD名称重复".Translate() + ")";
				ErrorMessage = "MOD名称重复".Translate();
				return;
			}
			if (!IsOnMOD(mw))
			{
				Tag.Add("该模组已停用");
				{
					foreach (DirectoryInfo item3 in Path.EnumerateDirectories())
					{
						Tag.Add(item3.Name.ToLowerInvariant());
					}
					return;
				}
			}
			foreach (DirectoryInfo item4 in Path.EnumerateDirectories())
			{
				switch (item4.Name.ToLowerInvariant())
				{
				case "theme":
					Tag.Add("theme");
					if (Directory.Exists(item4.FullName + "\\fonts"))
					{
						foreach (string item5 in Directory.EnumerateFiles(item4.FullName + "\\fonts", "*.ttf"))
						{
							mw.Fonts.Add(new IFont(new FileInfo(item5)));
						}
					}
					foreach (FileInfo item6 in item4.EnumerateFiles("*.lps"))
					{
						Theme tmp = new Theme(new LpsDocument(File.ReadAllText(item6.FullName)));
						Theme theme = mw.Themes.Find((Theme x) => x.xName == tmp.xName);
						if (theme != null)
						{
							mw.Themes.Remove(theme);
						}
						mw.Themes.Add(tmp);
						DirectoryInfo directoryInfo = new DirectoryInfo(item4.FullName + "\\" + tmp.Image);
						if (!directoryInfo.Exists)
						{
							continue;
						}
						foreach (FileInfo item7 in directoryInfo.EnumerateFiles("*.png"))
						{
							tmp.Images.AddSource(item7.Name.ToLowerInvariant().Substring(0, item7.Name.Length - 4), item7.FullName);
						}
						foreach (DirectoryInfo item8 in directoryInfo.EnumerateDirectories())
						{
							foreach (FileInfo item9 in item8.EnumerateFiles("*.png"))
							{
								tmp.Images.AddSource(item8.Name + "_" + item9.Name.ToLowerInvariant().Substring(0, item9.Name.Length - 4), item9.FullName);
							}
						}
					}
					break;
				case "pet":
					foreach (FileInfo item10 in item4.EnumerateFiles("*.lps"))
					{
						LpsDocument lpsDocument3 = new LpsDocument(File.ReadAllText(item10.FullName));
						if (!(lpsDocument3.First().Name.ToLowerInvariant() == "pet"))
						{
							continue;
						}
						string name = lpsDocument3.First().Info;
						if (name == "默认虚拟桌宠")
						{
							name = "vup";
						}
						PetLoader petLoader = mw.Pets.FirstOrDefault((PetLoader x) => x.Name == name);
						if (petLoader == null)
						{
							Tag.Add("pet");
							petLoader = new PetLoader(lpsDocument3, item4);
							if (petLoader.Config.Works.Count > 0)
							{
								Tag.Add("work");
							}
							mw.Pets.Add(petLoader);
							continue;
						}
						if (lpsDocument3.FindAllLine("work").Length >= 0)
						{
							Tag.Add("work");
						}
						DirectoryInfo directoryInfo2 = new DirectoryInfo(item4.FullName + "\\" + lpsDocument3.First()["path"].Info);
						if (directoryInfo2.Exists && directoryInfo2.GetDirectories().Length != 0)
						{
							Tag.Add("pet");
						}
						petLoader.path.Add(item4.FullName + "\\" + lpsDocument3.First()["path"].Info);
						petLoader.Config.Set(lpsDocument3);
					}
					break;
				case "food":
					Tag.Add("food");
					foreach (FileInfo item11 in item4.EnumerateFiles("*.lps"))
					{
						foreach (ILine item12 in new LpsDocument(File.ReadAllText(item11.FullName)))
						{
							if (!(item12.Name != "food"))
							{
								string tmps = item12.Find("name").info;
								mw.Foods.RemoveAll((Food x) => x.Name == tmps);
								mw.Foods.Add(LPSConvert.DeserializeObject<Food>(item12));
							}
						}
					}
					break;
				case "image":
					Tag.Add("image");
					LoadImage(mw, item4);
					break;
				case "file":
					Tag.Add("file");
					LoadFile(mw, item4);
					break;
				case "photo":
					Tag.Add("photo");
					foreach (FileInfo item13 in item4.EnumerateFiles("*.lps"))
					{
						foreach (Line item14 in new LPS(File.ReadAllText(item13.FullName)))
						{
							if (!(item14.Name != "photo"))
							{
								mw.Photos.Add(new Photo(item14));
							}
						}
					}
					break;
				case "text":
					Tag.Add("text");
					foreach (FileInfo item15 in item4.EnumerateFiles("*.lps"))
					{
						foreach (ILine item16 in new LpsDocument(File.ReadAllText(item15.FullName)))
						{
							switch (item16.Name.ToLowerInvariant())
							{
							case "lowfoodtext":
								mw.LowFoodText.Add(LPSConvert.DeserializeObject<LowText>(item16));
								Tag.Add("lowtext");
								break;
							case "lowdrinktext":
								mw.LowDrinkText.Add(LPSConvert.DeserializeObject<LowText>(item16));
								Tag.Add("lowtext");
								break;
							case "clicktext":
								mw.ClickTexts.Add(LPSConvert.DeserializeObject<ClickText>(item16));
								Tag.Add("clicktext");
								break;
							case "selecttext":
								mw.SelectTexts.Add(LPSConvert.DeserializeObject<SelectText>(item16));
								Tag.Add("selecttext");
								break;
							case "schedulepackage":
								mw.SchedulePackage.Add(LPSConvert.DeserializeObject<ScheduleTask.PackageFull>(item16));
								break;
							case "buff":
								mw.BuffEffects.Add(LPSConvert.DeserializeObject<Buff.Effect>(item16));
								break;
							}
						}
					}
					break;
				case "lang":
					Tag.Add("lang");
					foreach (FileInfo item17 in item4.EnumerateFiles("*.lps"))
					{
						LocalizeCore.AddCulture(item17.Name.Substring(0, item17.Name.Length - item17.Extension.Length), new LPS_D(File.ReadAllText(item17.FullName)));
					}
					foreach (DirectoryInfo item18 in item4.EnumerateDirectories())
					{
						foreach (FileInfo item19 in item18.EnumerateFiles("*.lps"))
						{
							LocalizeCore.AddCulture(item18.Name, new LPS_D(File.ReadAllText(item19.FullName)));
						}
					}
					if (mw.Set.Language == "null")
					{
						LocalizeCore.LoadDefaultCulture();
					}
					else
					{
						LocalizeCore.LoadCulture(mw.Set.Language);
					}
					break;
				case "plugin":
				{
					Tag.Add("plugin");
					DirectoryInfo path = Path;
					IEnumerable<DirectoryInfo> mODPath = mw.MODPath;
					PluginScan = WorkshopProbablyCheck.Scan(path, default, mODPath);
					if (!WorkshopProbablyCheck.CheckBeforeLoad(Path, PluginScan))
					{
						SuccessLoad = false;
						break;
					}
					string path2 = System.IO.Path.Combine(item4.FullName, "load.lps");
					LpsDocument lpsDocument2 = (File.Exists(path2) ? new LpsDocument(File.ReadAllText(path2)) : new LpsDocument());
					string text = "";
					foreach (WorkshopProbablyCheck.PluginFile file in PluginScan.Files)
					{
						string relativePath = file.RelativePath;
						if (relativePath.Contains(System.IO.Path.DirectorySeparatorChar) || relativePath.Contains("x86"))
						{
							continue;
						}
						ILine line2 = lpsDocument2[relativePath];
						string text2 = line2.GetString("cpu", "anycpu")?.ToLowerInvariant();
						if (line2[(gbol)"skip"] || (text2 != "anycpu" && text2 != "x64"))
						{
							continue;
						}
						try
						{
							bool flag = LoadPlug.TryGetValue(relativePath, out (Type, string) value);
							if (!flag && LoadedDLL.Contains(relativePath))
							{
								continue;
							}
							if (file.Trusted)
							{
								if (text != "FAIL" && text != "[V]")
								{
									text = (file.Official ? "[认证]".Translate() : "[V]");
								}
								goto IL_0f54;
							}
							text = "FAIL";
							if (IsPassMOD(mw))
							{
								goto IL_0f54;
							}
							SuccessLoad = false;
							continue;
							IL_0f54:
							if (flag)
							{
								mw.Plugins.Add((MainPlugin)Activator.CreateInstance(value.Item1, mw));
								continue;
							}
							Assembly assembly = Assembly.LoadFrom(file.Path);
							IEnumerable<Type> enumerable = from type in assembly.GetExportedTypes()
								where type.BaseType == typeof(MainPlugin)
								select type;
							if (!string.Equals(assembly.Location, file.Path, StringComparison.OrdinalIgnoreCase) && enumerable.Any())
							{
								PluginScan.BlockEntryConflict(file, assembly.Location);
								SuccessLoad = false;
								break;
							}
							LoadedDLL.Add(relativePath);
							foreach (Type item20 in enumerable)
							{
								string fullName = item20.FullName;
								if (!fullName.Contains("modmaker", StringComparison.OrdinalIgnoreCase) && !fullName.Contains("dlc", StringComparison.OrdinalIgnoreCase))
								{
									App.MODType.Add(fullName);
								}
								LoadPlug.Add(relativePath, (item20, file.Hash));
								mw.Plugins.Add((MainPlugin)Activator.CreateInstance(item20, mw));
							}
						}
						catch (Exception ex)
						{
							if (!line2[(gbol)"ignoreError"])
							{
								Console.WriteLine($"{Name}:Load DLL {file.Path} failed: {ex.Message}");
								ErrorMessage = ex.ToString();
								SuccessLoad = false;
							}
						}
					}
					if (text != "FAIL")
					{
						Author += text;
					}
					break;
				}
				}
			}
		}
		catch (Exception ex2)
		{
			Console.WriteLine("{Name}:Error {e.Message}");
			ErrorMessage = ex2.Message;
			Tag.Add("该模组已损坏");
			SuccessLoad = false;
		}
	}

	public bool IsOnMOD(MainWindow mw)
	{
		return mw.Set.IsOnMod(Name);
	}

	public bool IsPassMOD(MainWindow mw)
	{
		return mw.Set.IsPassMOD(Name);
	}

	public void WriteFile()
	{
		LpsDocument lpsDocument = new LpsDocument(File.ReadAllText(Path.FullName + "\\info.lps"));
		lpsDocument.FindLine("vupmod").Info = Name;
		lpsDocument.FindLine("intro").Info = Intro;
		lpsDocument.FindSub("gamever").InfoToInt = GameVer;
		lpsDocument.FindSub("ver").InfoToInt = Ver;
		lpsDocument.FindSub("author").Info = Author;
		lpsDocument.FindorAddLine("authorid").InfoToInt64 = AuthorID;
		lpsDocument.FindorAddLine("itemid").info = ItemID.ToString();
		File.WriteAllText(Path.FullName + "\\info.lps", lpsDocument.ToString());
	}

	public static bool IsLBGameCertificate(X509Certificate2 certificate)
	{
		if (!(certificate.Subject == "CN=\"Shenzhen Lingban Computer Technology Co., Ltd.\", O=\"Shenzhen Lingban Computer Technology Co., Ltd.\", L=Shenzhen, S=Guangdong Province, C=CN, SERIALNUMBER=91440300MA5H8REU3K, OID.2.5.4.15=Private Organization, OID.1.3.6.1.4.1.311.60.2.1.1=Shenzhen, OID.1.3.6.1.4.1.311.60.2.1.2=Guangdong Province, OID.1.3.6.1.4.1.311.60.2.1.3=CN") || !(certificate.Issuer == "CN=DigiCert Trusted G4 Code Signing RSA4096 SHA384 2021 CA1, O=\"DigiCert, Inc.\", C=US"))
		{
			if (certificate.Subject == "CN=\"Shenzhen Zero Edition Computer Technology Co., Ltd.\", O=\"Shenzhen Zero Edition Computer Technology Co., Ltd.\", L=Shenzhen, S=Guangdong, C=CN, SERIALNUMBER=91440300MA5H8REU3K, OID.1.3.6.1.4.1.311.60.2.1.1=Shenzhen, OID.1.3.6.1.4.1.311.60.2.1.2=Guangdong, OID.1.3.6.1.4.1.311.60.2.1.3=CN, OID.2.5.4.15=Private Organization")
			{
				return certificate.Issuer == "CN=Certum Extended Validation Code Signing 2021 CA, O=Asseco Data Systems S.A., C=PL";
			}
			return false;
		}
		return true;
	}
}
