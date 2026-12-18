using System.Collections.Generic;
using System.IO;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 模组信息接口
/// </summary>
public interface IModInfo
{
	/// <summary>
	/// 模组名称
	/// </summary>
	string Name { get; }

	/// <summary>
	/// 模组作者
	/// </summary>
	string Author { get; }

	/// <summary>
	/// 如果是上传至Steam,则为SteamUserID
	/// </summary>
	long AuthorID { get; }

	/// <summary>
	/// 上传至Steam的ItemID
	/// </summary>
	ulong ItemID { get; }

	/// <summary>
	/// 介绍
	/// </summary>
	string Intro { get; }

	/// <summary>
	/// 模组路径
	/// </summary>
	DirectoryInfo Path { get; }

	/// <summary>
	/// 游戏版本
	/// </summary>
	int GameVer { get; }

	/// <summary>
	/// 模组版本
	/// </summary>
	int Ver { get; }

	/// <summary>
	/// 模组标签
	/// </summary>
	HashSet<string> Tag { get; }
}
