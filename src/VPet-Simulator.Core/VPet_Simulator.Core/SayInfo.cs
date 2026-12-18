using System.Threading.Tasks;
using System.Windows;

namespace VPet_Simulator.Core;

/// <summary>
/// 增加父类 以便适应带有流式传输的说话
/// </summary>
public abstract class SayInfo
{
	/// <summary>
	/// 图像名
	/// </summary>
	public string? GraphName;

	/// <summary>
	/// 说话的描述
	/// </summary>
	public string? Desc;

	/// <summary>
	/// 消息内容
	/// </summary>
	public UIElement? MsgContent;

	/// <summary>
	/// 是否强制显示图像
	/// </summary>
	public bool Force;

	/// <summary>
	/// 是否已经播放了语音
	/// </summary>
	public bool IsGenVoice;

	public SayInfo()
	{
	}

	/// <summary>
	/// 获得说话内容 (若是流式传输则会等待完成)
	/// </summary>
	public abstract Task<string> GetSayText();
}
