using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Threading;
using LinePutScript;

namespace VPet_Simulator.Core;

/// <summary>
/// 宠物加载器
/// </summary>
public class PetLoader
{
	public delegate void LoadGraphDelegate(GraphCore graph, FileSystemInfo path, ILine info);

	/// <summary>
	/// 图像位置
	/// </summary>
	public List<string> path = new List<string>();

	/// <summary>
	/// 宠物介绍名字
	/// </summary>
	public string Name;

	/// <summary>
	/// 宠物介绍
	/// </summary>
	public string Intor;

	/// <summary>
	/// 宠物默认名字
	/// </summary>
	public string PetName;

	public GraphCore.Config Config;

	/// <summary>
	/// 自定义图片加载方法
	/// </summary>
	public static Dictionary<string, LoadGraphDelegate> IGraphConvert = new Dictionary<string, LoadGraphDelegate>
	{
		{
			"pnganimation",
			PNGAnimation.LoadGraph
		},
		{
			"apnganimation",
			APNGAnimation.LoadGraph
		},
		{
			"picture",
			Picture.LoadGraph
		},
		{
			"foodanimation",
			FoodAnimation.LoadGraph
		}
	};

	/// <summary>
	/// 动画数量
	/// </summary>
	public int GraphCount { get; private set; }

	/// <summary>
	/// 宠物图像
	/// </summary>
	public GraphCore Graph(int Resolution, Dispatcher dispatcher)
	{
		GraphCount = 0;
		GraphCore graphCore = new GraphCore(Resolution, dispatcher, Config);
		foreach (string item in path)
		{
			GraphCount += LoadGraph(graphCore, new DirectoryInfo(item), item);
		}
		return graphCore;
	}

	public PetLoader(LpsDocument lps, DirectoryInfo directory)
	{
		Name = lps.First().Info;
		Intor = lps.First()["intor"].Info;
		PetName = lps.First()["petname"].Info;
		path.Add(directory.FullName + "\\" + lps.First()["path"].Info);
		Config = new GraphCore.Config(lps);
	}

	/// <summary>
	/// 加载图像动画
	/// </summary>
	/// <param name="graph">要加载的动画核心</param>
	/// <param name="di">当前历遍的目录</param>
	/// <param name="startuppath">起始目录</param>
	public static int LoadGraph(GraphCore graph, DirectoryInfo di, string startuppath)
	{
		if (!di.Exists)
		{
			return 0;
		}
		int num = 0;
		IEnumerable<DirectoryInfo> enumerable = di.EnumerateDirectories();
		if (File.Exists(di.FullName + "\\info.lps"))
		{
			LpsDocument lpsDocument = new LpsDocument(File.ReadAllText(di.FullName + "\\info.lps"));
			foreach (ILine item in lpsDocument)
			{
				if (IGraphConvert.TryGetValue(item.Name.ToLowerInvariant(), out LoadGraphDelegate value))
				{
					item.Add(new Sub("startuppath", startuppath));
					string text = item.GetString("path");
					if (!string.IsNullOrEmpty(text))
					{
						string text2 = Path.Combine(di.FullName, text);
						if (Directory.Exists(text2))
						{
							value(graph, new DirectoryInfo(text2), item);
						}
						else if (File.Exists(text2))
						{
							value(graph, new FileInfo(text2), item);
						}
						else
						{
							Console.WriteLine("Unknow Graph Type: " + text2);
						}
					}
					else
					{
						value(graph, di, item);
					}
					num++;
				}
				else if (!string.IsNullOrEmpty(item.Name))
				{
					Console.WriteLine("Unknow Graph Type: " + item.Name.ToLowerInvariant());
				}
			}
		}
		else if (!enumerable.Any())
		{
			FileInfo[] files = di.GetFiles();
			if (files.Length == 0)
			{
				return num;
			}
			if (files.Length == 1)
			{
				Picture.LoadGraph(graph, files[0], new Line("picture", "", "", new Sub("startuppath", startuppath)));
			}
			else
			{
				PNGAnimation.LoadGraph(graph, di, new Line("pnganimation", "", "", new Sub("startuppath", startuppath)));
			}
			num++;
		}
		else
		{
			foreach (DirectoryInfo item2 in enumerable)
			{
				num += LoadGraph(graph, item2, startuppath);
			}
		}
		return num;
	}
}
