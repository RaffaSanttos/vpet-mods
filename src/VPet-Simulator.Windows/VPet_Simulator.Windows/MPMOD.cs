using System.Collections.Generic;
using System.IO;
using System.Linq;
using LinePutScript;
using LinePutScript.Converter;
using LinePutScript.Dictionary;
using LinePutScript.Localization.WPF;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows;

internal class MPMOD
{
	public string Name { get; set; } = string.Empty;

	public static void LoadImage(MPFriends mw, DirectoryInfo di, string pre = "")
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

	public MPMOD(DirectoryInfo directory, MPFriends mw)
	{
		try
		{
			LpsDocument lpsDocument = new LpsDocument(File.ReadAllText(directory.FullName + "\\info.lps"));
			Name = lpsDocument.FindLine("vupmod").Info;
			ILine[] array = lpsDocument.FindAllLine("lang");
			foreach (ILine line in array)
			{
				List<ILine> list = new List<ILine>();
				foreach (ISub item in line)
				{
					list.Add(new Line(item.Name, item.info, ""));
				}
				LocalizeCore.AddCulture(line.info, list);
			}
			if (!IsOnMOD(mw))
			{
				return;
			}
			foreach (DirectoryInfo item2 in directory.EnumerateDirectories())
			{
				switch (item2.Name.ToLowerInvariant())
				{
				case "pet":
					foreach (FileInfo item3 in item2.EnumerateFiles("*.lps"))
					{
						LpsDocument lpsDocument2 = new LpsDocument(File.ReadAllText(item3.FullName));
						if (lpsDocument2.First().Name.ToLowerInvariant() == "pet")
						{
							string name = lpsDocument2.First().Info;
							if (name == "默认虚拟桌宠")
							{
								name = "vup";
							}
							PetLoader petLoader = mw.Pets.FirstOrDefault((PetLoader x) => x.Name == name);
							if (petLoader == null)
							{
								petLoader = new PetLoader(lpsDocument2, item2);
								mw.Pets.Add(petLoader);
							}
							else
							{
								new DirectoryInfo(item2.FullName + "\\" + lpsDocument2.First()["path"].Info);
								petLoader.path.Add(item2.FullName + "\\" + lpsDocument2.First()["path"].Info);
								petLoader.Config.Set(lpsDocument2);
							}
						}
					}
					break;
				case "food":
					foreach (FileInfo item4 in item2.EnumerateFiles("*.lps"))
					{
						foreach (ILine item5 in new LpsDocument(File.ReadAllText(item4.FullName)))
						{
							if (!(item5.Name != "food"))
							{
								string tmps = item5.Find("name").info;
								mw.Foods.RemoveAll((Food x) => x.Name == tmps);
								mw.Foods.Add(LPSConvert.DeserializeObject<Food>(item5));
							}
						}
					}
					break;
				case "image":
					LoadImage(mw, item2);
					break;
				case "lang":
					foreach (FileInfo item6 in item2.EnumerateFiles("*.lps"))
					{
						LocalizeCore.AddCulture(item6.Name.Substring(0, item6.Name.Length - item6.Extension.Length), new LPS_D(File.ReadAllText(item6.FullName)));
					}
					foreach (DirectoryInfo item7 in item2.EnumerateDirectories())
					{
						foreach (FileInfo item8 in item7.EnumerateFiles("*.lps"))
						{
							LocalizeCore.AddCulture(item7.Name, new LPS_D(File.ReadAllText(item8.FullName)));
						}
					}
					break;
				}
			}
		}
		catch
		{
		}
	}

	public bool IsOnMOD(MPFriends mw)
	{
		return mw.IsOnMod(Name);
	}
}
