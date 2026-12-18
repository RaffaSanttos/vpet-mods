using System.IO;
using System.Windows.Media;
using LinePutScript.Localization.WPF;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 字体
/// </summary>
public class IFont
{
	/// <summary>
	/// 字体名字
	/// </summary>
	public string Name;

	private string? transname;

	public string Path;

	/// <summary>
	/// 名字 (翻译)
	/// </summary>
	public string TranslateName
	{
		get
		{
			if (transname == null)
			{
				transname = Name.Translate();
			}
			return transname;
		}
	}

	public FontFamily Font => new FontFamily("file:///" + Path);

	public IFont(FileInfo path)
	{
		Name = path.Name.Substring(0, path.Name.Length - path.Extension.Length);
		Path = path.Directory.FullName + "\\#" + Name;
	}
}
