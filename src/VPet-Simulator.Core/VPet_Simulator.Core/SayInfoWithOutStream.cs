using System.Threading.Tasks;
using System.Windows;

namespace VPet_Simulator.Core;

/// <summary>
/// 说话信息类 原本的SayInfo
/// </summary>
public class SayInfoWithOutStream : SayInfo
{
	/// <summary>
	/// 说话内容
	/// </summary>
	public string Text;

	/// <summary>
	/// 说话信息
	/// </summary>
	/// <param name="text">说话内容</param>
	/// <param name="graphname">图像名</param>
	/// <param name="desc">描述</param>
	/// <param name="force">强制显示图像</param>
	public SayInfoWithOutStream(string text, string? graphname = null, bool force = false, string? desc = null)
	{
		Text = text;
		GraphName = graphname;
		Force = force;
		Desc = desc;
	}

	/// <summary>
	/// 说话信息类
	/// </summary>
	/// <param name="text">说话内容</param>
	/// <param name="graphname">图像名</param>
	/// <param name="msgcontent">消息内容</param>
	/// <param name="force">强制显示图像</param>
	public SayInfoWithOutStream(string text, UIElement msgcontent, string? graphname = null, bool force = false)
	{
		Text = text;
		GraphName = graphname;
		MsgContent = msgcontent;
		Force = force;
	}

	/// <summary>
	/// 说话信息类
	/// </summary>
	public SayInfoWithOutStream()
	{
		Text = "";
	}

	/// <summary>
	/// 获得说话内容 接口实现, 就是 返回Text
	/// </summary>
	public override Task<string> GetSayText()
	{
		return Task.FromResult(Text);
	}
}
