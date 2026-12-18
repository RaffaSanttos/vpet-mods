using System;
using System.Windows.Media.Imaging;
using LinePutScript;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 图片资源集合
/// </summary>
public class ImageResources : Resources
{
	/// <summary>
	/// 图片设置 (eg:定位锚点等)
	/// </summary>
	public LpsDocument ImageSetting = new LpsDocument();

	/// <summary>
	/// 添加图片集,后来覆盖之前
	/// </summary>
	/// <param name="lps">图片集</param>
	/// <param name="modpath">文件夹位置</param>
	public void AddImages(LpsDocument lps, string modpath = "")
	{
		AddSources(lps, modpath);
	}

	/// <summary>
	/// 添加单个图片,后来覆盖之前
	/// </summary>
	/// <param name="line">图片行</param>
	/// <param name="modpath">文件夹位置</param>
	public void AddImage(ILine line, string modpath = "")
	{
		AddSource(line, modpath);
	}

	/// <summary>
	/// 查找图片资源
	/// </summary>
	/// <param name="imagename">图片名称</param>
	/// <returns>图片资源,如果未找到则退回错误提示图片</returns>
	public BitmapImage FindImage(string imagename)
	{
		return NewSafeBitmapImage(FindImageUri(imagename));
	}

	public Uri? FindImageUri(string imagename)
	{
		return FindSourceUri(imagename, "pack://application:,,,/Res/img/error.png");
	}

	/// <summary>
	/// 查找图片资源 如果找不到则使用上级
	/// </summary>
	/// <param name="imagename">图片名称</param>
	/// <returns>图片资源,如果未找到则退回错误提示图片</returns>
	/// <param name="superior">上级图片 如果没有专属的图片,则提供上级的图片</param>
	public BitmapImage FindImage(string imagename, string superior)
	{
		string text = FindSource(imagename);
		if (text == null)
		{
			return NewSafeBitmapImage(FindImageUri(superior));
		}
		return NewSafeBitmapImage(text);
	}

	/// <summary>
	/// 更加安全的图片URI加载
	/// </summary>
	/// <param name="source">图片源</param>
	/// <returns>BitmapImage</returns>
	public static BitmapImage NewSafeBitmapImage(string source)
	{
		return NewSafeBitmapImage(new Uri(source));
	}

	/// <summary>
	/// 更加安全的图片URI加载
	/// </summary>
	/// <param name="source">图片源</param>
	/// <returns>BitmapImage</returns>
	public static BitmapImage NewSafeBitmapImage(Uri? source)
	{
		if ((object)source == null)
		{
			source = new Uri("pack://application:,,,/Res/img/error.png");
		}
		BitmapImage bitmapImage = new BitmapImage();
		bitmapImage.BeginInit();
		bitmapImage.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
		bitmapImage.UriSource = source;
		bitmapImage.EndInit();
		bitmapImage.Freeze();
		return bitmapImage;
	}
}
