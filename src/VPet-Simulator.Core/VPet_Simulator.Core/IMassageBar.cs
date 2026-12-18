using System;
using System.Windows;
using System.Windows.Controls;

namespace VPet_Simulator.Core;

public interface IMassageBar : IDisposable
{
	/// <summary>
	/// 显示状态
	/// </summary>
	Visibility Visibility { get; set; }

	/// <summary>
	/// 该消息框的Control
	/// </summary>
	Control This { get; }

	/// <summary>
	/// 被关闭时事件
	/// </summary>
	event Action EndAction;

	/// <summary>
	/// 显示消息
	/// </summary>
	/// <param name="name">名字</param>
	/// <param name="text">内容</param>
	/// <param name="graphName">图像名</param>
	/// <param name="msgContent">消息框内容</param>
	void Show(string name, string text, string? graphName = null, UIElement? msgContent = null);

	/// <summary>
	/// 显示流式消息
	/// </summary>
	/// <param name="name">名字</param>
	/// <param name="sayInfoWithStream">内容</param>
	void Show(string name, SayInfoWithStream sayInfoWithStream);

	/// <summary>
	/// 强制关闭
	/// </summary>
	void ForceClose();

	/// <summary>
	/// 设置位置在桌宠内
	/// </summary>
	void SetPlaceIN();

	/// <summary>
	/// 设置位置在桌宠外
	/// </summary>
	void SetPlaceOUT();
}
