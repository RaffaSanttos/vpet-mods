using System;
using System.Windows;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 场景句柄；UI 线程设置边距及释放，具体布局由本体实现。
/// </summary>
public interface IPetSceneAttachment : IDisposable
{
	Thickness OriginalMargin { get; }

	void SetPadding(double value);
}
