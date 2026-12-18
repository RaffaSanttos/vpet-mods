using LinePutScript;
using LinePutScript.Localization.WPF;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 游戏主题
/// </summary>
public class Theme
{
	private string? transname;

	public string Name;

	public string xName;

	public string Image;

	public ImageResources Images;

	public LpsDocument ThemeColor;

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

	public Theme(LpsDocument lps)
	{
		xName = lps.First().Name;
		Name = lps.First().Info;
		Image = lps.First().Find("image").info;
		lps.RemoveAt(0);
		ThemeColor = lps;
		Images = new ImageResources();
	}
}
