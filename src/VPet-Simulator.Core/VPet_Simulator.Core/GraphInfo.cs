using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LinePutScript;

namespace VPet_Simulator.Core;

/// <summary>
/// 动画信息
/// </summary>
/// 新版本动画类型是根据整体类型+名字定义而成
/// 动画类型-&gt;动画名字
/// 动画名字-&gt;状态+动作-&gt;动画
/// 类型: 主要动作分类
/// 动画名字: 用户自定义, 同名字动画支持相同随机,不再使用StoreRand
/// 动作: 动画的动作 Start Loop End
/// 状态: 动画的状态 Save.GameSave.ModeType
public class GraphInfo
{
	/// <summary>
	/// 类型: 主要动作分类
	/// </summary>
	/// * 为必须有的动画
	public enum GraphType
	{
		/// <summary>
		/// 通用动画,用于被被其他动画调用或者mod等用途
		/// </summary>
		/// 不被默认启用/使用的 不包含在GrapType
		Common,
		/// <summary>
		/// 被提起动态 *
		/// </summary>
		Raised_Dynamic,
		Raised_Static,
		/// <summary>
		/// 现在所有会动的东西都是MOVE
		/// </summary>
		Move,
		/// <summary>
		/// 呼吸 *
		/// </summary>
		Default,
		Touch_Head,
		Touch_Body,
		Idel,
		Sleep,
		Say,
		StateONE,
		StateTWO,
		/// <summary>
		/// 开机 *
		/// </summary>
		StartUP,
		/// <summary>
		/// 关机
		/// </summary>
		Shutdown,
		Work,
		/// <summary>
		/// 向上切换状态
		/// </summary>
		Switch_Up,
		/// <summary>
		/// 向下切换状态
		/// </summary>
		Switch_Down,
		/// <summary>
		/// 口渴
		/// </summary>
		Switch_Thirsty,
		/// <summary>
		/// 饥饿
		/// </summary>
		Switch_Hunger,
		/// <summary>
		/// 躲藏(侧面)
		/// </summary>
		SideHide_Left_Main,
		/// <summary>
		/// 躲藏(侧面)显示
		/// </summary>
		SideHide_Left_Rise,
		/// <summary>
		/// 躲藏(侧面)
		/// </summary>
		SideHide_Right_Main,
		/// <summary>
		/// 躲藏(侧面)显示
		/// </summary>
		SideHide_Right_Rise
	}

	/// <summary>
	/// 动作: 动画的动作 Start Loop End
	/// </summary>
	public enum AnimatType
	{
		/// <summary>
		/// 动画只有一个动作
		/// </summary>
		Single,
		/// <summary>
		/// 开始动作
		/// </summary>
		A_Start,
		/// <summary>
		/// 循环动作
		/// </summary>
		B_Loop,
		/// <summary>
		/// 结束动作
		/// </summary>
		C_End
	}

	/// <summary>动画源目录相对角色动画根目录的路径；程序生成动画没有源目录。</summary>
	public string? SourceFolder { get; set; }

	/// <summary>
	/// 动画名字: 用户自定义 同名字动画支持相同随机,不再使用StoreRand
	/// </summary>
	public string Name { get; set; } = "";

	/// <summary>
	/// 动作: 动画的动作 Start Loop End
	/// </summary>
	public AnimatType Animat { get; set; }

	/// <summary>
	/// 类型: 主要动作分类
	/// </summary>
	public GraphType Type { get; set; }

	/// <summary>
	/// 状态: 4种状态
	/// </summary>
	public IGameSave.ModeType ModeType { get; set; }

	/// <summary>
	/// 用于Convert的空动画信息
	/// </summary>
	public GraphInfo()
	{
	}

	/// <summary>
	/// 创建动画信息
	/// </summary>
	/// <param name="name">动画名字: 用户自定义 同名字动画支持相同随机,不再使用StoreRand</param>
	/// <param name="animat">动作: 动画的动作 Start Loop End</param>
	/// <param name="type">类型: 主要动作分类</param>
	/// <param name="modeType">状态: 4种状态</param>
	public GraphInfo(string name, GraphType type = GraphType.Common, AnimatType animat = AnimatType.Single, IGameSave.ModeType modeType = IGameSave.ModeType.Nomal)
	{
		Name = name;
		Animat = animat;
		Type = type;
		ModeType = modeType;
	}

	/// <summary>
	/// 通过文件位置和信息获取动画信息
	/// </summary>
	/// <param name="path">文件夹位置</param>
	/// <param name="info">信息</param>
	public GraphInfo(FileSystemInfo path, ILine info)
	{
		string path2 = ((path is DirectoryInfo) ? path.FullName : ((FileInfo)path).DirectoryName);
		string relativePath = Path.GetRelativePath(info[(gstr)"startuppath"], path2);
		SourceFolder = ((relativePath == ".") ? "" : relativePath.Replace('\\', '/'));
		List<string> list = ((!(path is DirectoryInfo)) ? Sub.Split(path.FullName.Substring(0, path.FullName.Length - path.Extension.Length).ToLowerInvariant(), info[(gstr)"startuppath"].ToLowerInvariant()).Last() : Sub.Split(path.FullName.ToLowerInvariant(), info[(gstr)"startuppath"].ToLowerInvariant()).Last()).Replace('\\', '_').Split('_').ToList();
		list.RemoveAll(string.IsNullOrWhiteSpace);
		if (!Enum.TryParse<IGameSave.ModeType>(info[(gstr)"mode"], ignoreCase: true, out var result))
		{
			result = ((!list.Remove("happy")) ? (list.Remove("nomal") ? IGameSave.ModeType.Nomal : (list.Remove("poorcondition") ? IGameSave.ModeType.PoorCondition : ((!list.Remove("ill")) ? IGameSave.ModeType.Nomal : IGameSave.ModeType.Ill))) : IGameSave.ModeType.Happy);
		}
		if (!Enum.TryParse<GraphType>(info[(gstr)"graph"], ignoreCase: true, out var result2))
		{
			result2 = GraphType.Common;
			for (int i = 0; i < GraphHelper.GraphTypeValue.Length; i++)
			{
				if (!list.Contains(GraphHelper.GraphTypeValue[i][0]))
				{
					continue;
				}
				int num = list.IndexOf(GraphHelper.GraphTypeValue[i][0]);
				bool flag = true;
				for (int j = 1; j < GraphHelper.GraphTypeValue[i].Length && j + num < list.Count; j++)
				{
					if (list[num + j] != GraphHelper.GraphTypeValue[i][j])
					{
						flag = false;
						break;
					}
				}
				if (flag)
				{
					result2 = (GraphType)i;
					list.RemoveRange(num, GraphHelper.GraphTypeValue[i].Length);
					break;
				}
			}
		}
		if (!Enum.TryParse<AnimatType>(info[(gstr)"animat"], ignoreCase: true, out var result3))
		{
			result3 = ((list.Remove("a") || list.Remove("start")) ? AnimatType.A_Start : ((!list.Remove("b") && !list.Remove("loop")) ? ((list.Remove("c") || list.Remove("end")) ? AnimatType.C_End : ((!list.Remove("single")) ? AnimatType.Single : AnimatType.Single)) : AnimatType.B_Loop));
		}
		Name = info.Info;
		if (string.IsNullOrWhiteSpace(Name))
		{
			double result4;
			while (list.Count > 0 && (double.TryParse(list.Last(), out result4) || list.Last().StartsWith("~")))
			{
				list.RemoveAt(list.Count - 1);
			}
			if (list.Count > 0)
			{
				Name = list.Last();
			}
		}
		if (string.IsNullOrWhiteSpace(Name))
		{
			Name = result2.ToString().ToLowerInvariant();
		}
		Type = result2;
		Animat = result3;
		ModeType = result;
	}

	public override string ToString()
	{
		return $"[{Name}]{Type}_{ModeType.ToString()[0]}{Animat.ToString()[0]}]";
	}
}
