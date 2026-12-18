using System;
using System.Collections.Generic;
using System.Windows.Media.Imaging;
using LinePutScript;
using LinePutScript.Converter;
using LinePutScript.Localization.WPF;
using Panuon.WPF;
using Panuon.WPF.UI;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 物品 (这里的物品指的是能够在背包中查看和使用的物品)
/// </summary>
/// 注: 物品的使用方法均需要代码插件手写, 在 imw.TakeItem 中实现
public class Item : NotifyPropertyChangedBase
{
	/// <summary>
	/// 创建物品方法集合, 在这里添加自定义物品类型的创建方法 在LoadPlugin之后,GameLoaded之前. 请不要添加阻塞内容
	/// </summary>
	public static Dictionary<string, Func<IMainWindow, ILine, Item?>> Creators = new Dictionary<string, Func<IMainWindow, ILine, Item>> { 
	{
		"Food",
		(IMainWindow _, ILine line) => LPSConvert.DeserializeObject<Food>(line)
	} };

	/// <summary>
	/// 对应类型物品的使用方法 (物品/是否使用完成)
	/// </summary>
	public static Dictionary<string, List<Func<IMainWindow, Item, bool>>> UseAction = new Dictionary<string, List<Func<IMainWindow, Item, bool>>>();

	private string? transname;

	private string? transdesc;

	/// <summary>
	/// 支持自定义的物品类型列表 (记得进行翻译 eg: Item_Item =&gt; 物品)
	/// </summary>
	public static List<string> ItemTypes = new List<string> { "Item", "Food", "Tool", "Toy", "Mail" };

	/// <summary>
	/// 物品图片 (图片默认在 {itemtypes}/{Image or itemname}.png )
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public virtual string? Image { get; set; }

	/// <summary>
	/// 物品名字 (ID)
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, "name", null, false, false, false, false)]
	public string Name { get; set; } = string.Empty;

	/// <summary>
	/// 物品名字 (翻译)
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

	/// <summary>
	/// 物品类型
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, "itemtype", null, false, false, false, false)]
	public virtual string ItemType { get; set; } = "Item";

	/// <summary>
	/// 描述 (翻译后)
	/// </summary>
	public virtual string Description
	{
		get
		{
			if (transdesc == null)
			{
				transdesc = Desc.Translate();
			}
			return transdesc;
		}
	}

	/// <summary>
	/// 物品价格
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public virtual double Price { get; set; }

	/// <summary>
	/// 描述
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public string Desc { get; set; } = string.Empty;

	/// <summary>
	/// 显示的图片 (图片默认在 {itemtypes}/{itemname}.png )
	/// </summary>
	public virtual BitmapImage ImageSource { get; set; }

	/// <summary>
	/// 物品个数
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public virtual int Count { get; set; } = 1;

	/// <summary>
	/// 其他数据, 用于给程序储存个性化数据用
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public virtual string Data { get; set; } = "";

	/// <summary>
	/// 能否使用
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public virtual bool CanUse { get; set; } = true;

	/// <summary>
	/// 是否收藏了物品
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public virtual bool Star { get; set; }

	/// <summary>
	/// 是否为单个物品 (不可堆叠) (同时使用不会被消耗) (注: 无论这里标注消不消耗, 最终的消耗逻辑都需要在 Use 方法中自行实现)
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public virtual bool IsSingle { get; set; }

	/// <summary>
	/// 能否在背包中显示
	/// </summary>
	[Line(LPSConvert.ConvertType.Default, null, null, null, false, true, false, false)]
	public virtual bool Visibility { get; set; } = true;

	/// <summary>
	/// 创建物品方法
	/// </summary>
	/// <param name="data">物品数据</param>
	/// <returns>物品</returns>
	public static Item? CreateItem(IMainWindow imw, ILine data)
	{
		if (Creators.ContainsKey(data[(gstr)"itemtype"] ?? ""))
		{
			return Creators[data[(gstr)"itemtype"] ?? ""](imw, data);
		}
		return LPSConvert.DeserializeObject<Item>(data);
	}

	/// <summary>
	/// 使用该物品
	/// </summary>
	public virtual void Use(IMainWindow imw)
	{
		if (UseAction.ContainsKey(ItemType))
		{
			foreach (Func<IMainWindow, Item, bool> item in UseAction[ItemType])
			{
				if (item(imw, this))
				{
					break;
				}
			}
			return;
		}
		MessageBoxX.Show("物品 {0} 使用失败".Translate(TranslateName), "该物品无法使用".Translate());
	}

	/// <summary>
	/// 消耗该物品, 如果物品数量小于等于0时则销毁物品(从背包中移除) (不会主动调用)
	/// </summary>
	/// <param name="count">消耗数量</param>
	public virtual void Consume(IMainWindow imw, int count = 1)
	{
		Count -= count;
		if (Count <= 0)
		{
			imw.Items.Remove(this);
		}
	}

	/// <summary>
	/// 加载物品图片
	/// </summary>
	public virtual void LoadSource(IMainWindow imw)
	{
		ImageSource = imw.ImageSources.FindImage(ItemType + "_" + (Image ?? Name), "food");
	}
}
