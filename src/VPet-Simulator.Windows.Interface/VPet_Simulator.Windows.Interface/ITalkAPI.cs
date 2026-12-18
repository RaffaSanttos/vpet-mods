using System.Windows;

namespace VPet_Simulator.Windows.Interface;

public interface ITalkAPI
{
	/// <summary>
	/// 显示的窗口
	/// </summary>
	UIElement This { get; }

	/// <summary>
	/// 该聊天接口名字
	/// </summary>
	string APIName { get; }

	/// <summary>
	/// 聊天设置
	/// </summary>
	void Setting();
}
