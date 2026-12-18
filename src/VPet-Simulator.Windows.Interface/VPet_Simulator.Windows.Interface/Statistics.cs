using System;
using System.Collections.Generic;
using LinePutScript;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 统计
/// </summary>
public class Statistics : IGetOBJ<SetObject>
{
	/// <summary>
	/// 统计变化通知事件
	/// </summary>
	/// <param name="sender">发送的统计(this)</param>
	/// <param name="name">变动的名称</param>
	/// <param name="value">变动的值</param>
	public delegate void StatisticChangedEventHandler(Statistics sender, string name, SetObject? value);

	/// <summary>
	/// 统计数据字典
	/// </summary>
	public SortedDictionary<string, SetObject?> Data = new SortedDictionary<string, SetObject>();

	public DateTime this[gdat subName]
	{
		get
		{
			return GetDateTime((string)subName);
		}
		set
		{
			SetDateTime((string)subName, value);
		}
	}

	public FInt64 this[gflt subName]
	{
		get
		{
			return GetFloat((string)subName);
		}
		set
		{
			SetFloat((string)subName, value);
		}
	}

	public double this[gdbe subName]
	{
		get
		{
			return GetDouble((string)subName);
		}
		set
		{
			SetDouble((string)subName, value);
		}
	}

	public long this[gi64 subName]
	{
		get
		{
			return GetInt64((string)subName, 0L);
		}
		set
		{
			SetInt64((string)subName, value);
		}
	}

	public int this[gint subName]
	{
		get
		{
			return GetInt((string)subName);
		}
		set
		{
			SetInt((string)subName, value);
		}
	}

	public bool this[gbol subName]
	{
		get
		{
			return GetBool((string)subName);
		}
		set
		{
			SetBool((string)subName, value);
		}
	}

	public string? this[gstr subName]
	{
		get
		{
			return GetString((string)subName);
		}
		set
		{
			SetString((string)subName, value);
		}
	}

	public SetObject this[string subName]
	{
		get
		{
			return Find(subName) ?? new SetObject();
		}
		set
		{
			Set(subName, value);
		}
	}

	public event StatisticChangedEventHandler? StatisticChanged;

	public Statistics()
	{
	}

	public Statistics(IEnumerable<ISub> subs)
	{
		AddRange(subs);
	}

	public void AddRange(IEnumerable<ISub> subs)
	{
		foreach (ISub sub in subs)
		{
			Data.Add(sub.Name, sub.info);
		}
	}

	public SetObject? Find(string subName)
	{
		if (Data.TryGetValue(subName, out SetObject value))
		{
			return value;
		}
		return null;
	}

	public void Set(string subName, SetObject? value)
	{
		StatisticChanged?.Invoke(this, subName, value);
		Data[subName] = value;
	}

	/// <summary>
	/// 输出统计数据
	/// </summary>
	public List<Sub> ToSubs()
	{
		List<Sub> list = new List<Sub>();
		foreach (KeyValuePair<string, SetObject> datum in Data)
		{
			if (datum.Value != null)
			{
				list.Add(new Sub(datum.Key, datum.Value));
			}
		}
		return list;
	}

	public bool GetBool(string subName)
	{
		return Find(subName)?.GetBoolean() ?? false;
	}

	public void SetBool(string subName, bool value)
	{
		Set(subName, value);
	}

	public int GetInt(string subName, int defaultvalue = 0)
	{
		return Find(subName)?.GetInteger() ?? defaultvalue;
	}

	public void SetInt(string subName, int value)
	{
		Set(subName, value);
	}

	public long GetInt64(string subName, long defaultvalue = 0L)
	{
		return Find(subName)?.GetInteger64() ?? defaultvalue;
	}

	public void SetInt64(string subName, long value)
	{
		Set(subName, value);
	}

	public FInt64 GetFloat(string subName, FInt64 defaultvalue = default(FInt64))
	{
		return Find(subName)?.GetFloat() ?? defaultvalue;
	}

	public void SetFloat(string subName, FInt64 value)
	{
		Set(subName, new SetObject(value));
	}

	public DateTime GetDateTime(string subName, DateTime defaultvalue = default(DateTime))
	{
		return Find(subName)?.GetDateTime() ?? defaultvalue;
	}

	public void SetDateTime(string subName, DateTime value)
	{
		Set(subName, value);
	}

	public string? GetString(string subName, string? defaultvalue = null)
	{
		return Find(subName)?.GetString() ?? defaultvalue;
	}

	public void SetString(string subName, string? value)
	{
		Set(subName, (value == null) ? null : ((SetObject)value));
	}

	public double GetDouble(string subName, double defaultvalue = 0.0)
	{
		return Find(subName)?.GetDouble() ?? defaultvalue;
	}

	public void SetDouble(string subName, double value)
	{
		Set(subName, value);
	}
}
