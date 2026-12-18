using System;
using LinePutScript;
using LinePutScript.Dictionary;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 资源集
/// </summary>
public class Resources : LPS_D
{
	/// <summary>
	/// 添加资源,后来覆盖之前
	/// </summary>
	/// <param name="line">资源行</param>
	/// <param name="modpath">功能位置</param>
	public void AddSource(ILine line, string modpath)
	{
		ISub sub = line.Find("source");
		if (sub != null)
		{
			sub.Info = modpath + "\\" + sub.Info;
			line.Name = line.Name.ToLowerInvariant();
			AddorReplaceLine(line);
		}
	}

	/// <summary>
	/// 添加资源,后来覆盖之前
	/// </summary>
	/// <param name="line">资源行</param>
	public void AddSource(ILine line)
	{
		ISub sub = line.Find("source");
		if (sub != null)
		{
			line.Name = line.Name.ToLowerInvariant();
			AddorReplaceLine(line);
		}
	}

	/// <summary>
	/// 添加多个资源,后来覆盖之前
	/// </summary>
	/// <param name="lps">资源表</param>
	public void AddSources(ILPS lps)
	{
		foreach (ILine lp in lps)
		{
			lp.Name = lp.Name.ToLowerInvariant();
			AddSource(lp);
		}
	}

	/// <summary>
	/// 添加多个资源,后来覆盖之前
	/// </summary>
	/// <param name="lps">资源表</param>
	/// <param name="modpath">功能位置</param>
	public void AddSources(ILPS lps, string modpath = "")
	{
		foreach (ILine lp in lps)
		{
			AddSource(lp, modpath);
		}
	}

	/// <summary>
	/// 添加资源,后来覆盖之前的
	/// </summary>
	/// <param name="name">资源名字</param>
	/// <param name="path">资源位置</param>
	public void AddSource(string name, string path)
	{
		AddorReplaceLine(new Line(name.ToLowerInvariant(), "", "", new Sub("source", path)));
	}

	/// <summary>
	/// 查找资源
	/// </summary>
	/// <param name="name">资源名称</param>
	/// <param name="nofind">如果未找到,退回这个值</param>
	/// <returns>返回资源位置,如果未找到,则退回nofind</returns>
	public string? FindSource(string name, string? nofind = null)
	{
		ILine line = FindLine(name.ToLowerInvariant());
		if (line == null)
		{
			return nofind;
		}
		return line.Find("source")?.Info;
	}

	/// <summary>
	/// 查找资源
	/// </summary>
	/// <param name="name">资源名称</param>
	/// <param name="nofind">如果未找到,退回这个值</param>
	/// <returns>返回资源位置,如果未找到,则退回nofind</returns>
	public Uri? FindSourceUri(string name, string? nofind = null)
	{
		ILine line = FindLine(name.ToLowerInvariant());
		if (line == null)
		{
			if (nofind != null)
			{
				return new Uri(nofind);
			}
			return null;
		}
		if (line.Find("source") == null)
		{
			if (nofind != null)
			{
				return new Uri(nofind);
			}
			return null;
		}
		return new Uri(line.Find("source").Info);
	}
}
