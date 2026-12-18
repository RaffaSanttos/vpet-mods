using System;
using System.Security.Cryptography;
using System.Text;
using LinePutScript;
using LinePutScript.Dictionary;
using LinePutScript.Localization.WPF;
using Panuon.WPF.UI;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 游戏存档 最新版
/// </summary>
public class GameSave_v2 : IGetOBJ<ILine>
{
	/// <summary>
	/// 游戏相关数据
	/// </summary>
	public LPS_D Data = new LPS_D();

	/// <summary>
	/// 游戏存档
	/// </summary>
	public GameSave_VPet GameSave = new GameSave_VPet();

	/// <summary>
	/// 统计
	/// </summary>
	public Statistics Statistics = new Statistics();

	/// <summary>
	/// Hash检查
	/// </summary>
	public bool HashCheck { get; private set; } = true;

	public DateTime this[gdat subName]
	{
		get
		{
			return Data[subName];
		}
		set
		{
			Data[subName] = value;
		}
	}

	public FInt64 this[gflt subName]
	{
		get
		{
			return Data[subName];
		}
		set
		{
			Data[subName] = value;
		}
	}

	public double this[gdbe subName]
	{
		get
		{
			return Data[subName];
		}
		set
		{
			Data[subName] = value;
		}
	}

	public long this[gi64 subName]
	{
		get
		{
			return Data[subName];
		}
		set
		{
			Data[subName] = value;
		}
	}

	public int this[gint subName]
	{
		get
		{
			return Data[subName];
		}
		set
		{
			Data[subName] = value;
		}
	}

	public bool this[gbol subName]
	{
		get
		{
			return Data[subName];
		}
		set
		{
			Data[subName] = value;
		}
	}

	public string? this[gstr subName]
	{
		get
		{
			return Data[subName];
		}
		set
		{
			Data[subName] = value;
		}
	}

	public ILine this[string subName]
	{
		get
		{
			return Data[subName];
		}
		set
		{
			Data[subName] = value;
		}
	}

	/// <summary>
	/// 新存档
	/// </summary>
	public GameSave_v2(string petname)
	{
		GameSave = new GameSave_VPet(petname);
	}

	protected void load(ILPS lps, Statistics? oldStatistics = null, GameSave_VPet? oldGameSave = null, ILPS? olddata = null)
	{
		if (lps.FindLine("statistics") == null)
		{
			Statistics = oldStatistics ?? new Statistics();
		}
		else
		{
			Statistics = new Statistics(lps["statistics"].ToList());
		}
		ILine line = lps.FindLine("vpet");
		bool flag = true;
		if (line != null)
		{
			GameSave = GameSave_VPet.Load(line);
			long @int = line.GetInt64("hash", 0L);
			if (line.Remove("hash"))
			{
				flag = false;
				try
				{
					using MD5 mD = MD5.Create();
					long num = BitConverter.ToInt64(mD.ComputeHash(Encoding.UTF8.GetBytes(line.Name)), 0) * 2 + BitConverter.ToInt64(mD.ComputeHash(Encoding.UTF8.GetBytes(line.info)), 0) * 3 + BitConverter.ToInt64(mD.ComputeHash(Encoding.UTF8.GetBytes(line.text)), 0) * 4;
					foreach (ISub item in line.ToList())
					{
						num += BitConverter.ToInt64(mD.ComputeHash(Encoding.UTF8.GetBytes(item.Name)), 0) * 2 + BitConverter.ToInt64(mD.ComputeHash(Encoding.UTF8.GetBytes(item.Info)), 0) * 3;
					}
					HashCheck = num == @int;
				}
				catch
				{
					flag = true;
				}
			}
		}
		else if (oldGameSave != null)
		{
			GameSave = oldGameSave;
		}
		if (flag)
		{
			long @int = lps.GetInt64("hash", 0L);
			int num2 = lps["hash"].GetInt("ver");
			if (lps.Remove("hash"))
			{
				if (num2 == 2)
				{
					HashCheck = Sub.GetHashCode(lps.ToString()) == @int;
				}
				else
				{
					try
					{
						using (MD5 mD2 = MD5.Create())
						{
							HashCheck = BitConverter.ToInt64(mD2.ComputeHash(Encoding.UTF8.GetBytes(lps.ToString())), 0) == @int;
						}
						if (!HashCheck)
						{
							HashCheck = Sub.GetHashCode(lps.ToString()) == @int;
						}
					}
					catch (Exception ex)
					{
						HashCheck = false;
						MessageBoxX.Show(ex.ToString(), "当前存档Hash验证信息".Translate() + ":" + "失败".Translate());
					}
				}
			}
		}
		if (olddata != null)
		{
			Data.AddRange(olddata);
		}
		Data.AddRange(lps);
	}

	/// <summary>
	/// 读存档, 带入老数据
	/// </summary>
	/// <param name="lps">数据</param>
	/// <param name="oldStatistics">老统计</param>
	/// <param name="oldGameSave">老存档</param>
	/// <param name="olddata">老数据</param>
	public GameSave_v2(ILPS lps, Statistics? oldStatistics = null, GameSave_VPet? oldGameSave = null, ILPS? olddata = null)
	{
		load(lps, oldStatistics, oldGameSave, olddata);
	}

	/// <summary>
	/// 读存档, 带入老存档
	/// </summary>
	/// <param name="lps"></param>
	/// <param name="oldSave"></param>
	public GameSave_v2(ILPS lps, GameSave_v2 oldSave)
	{
		load(lps, oldSave.Statistics, oldSave.GameSave, oldSave.Data);
	}

	public ILPS ToLPS()
	{
		LPS_D lPS_D = new LPS_D();
		lPS_D.AddRange(Data);
		lPS_D.AddLine(GameSave.ToLine());
		lPS_D.Add(new Line("statistics", "", Statistics.ToSubs()));
		lPS_D.Remove("hash");
		if (HashCheck)
		{
			lPS_D[(gi64)"hash"] = Sub.GetHashCode(lPS_D.ToString());
			lPS_D["hash"][(gint)"ver"] = 2;
		}
		else
		{
			lPS_D[(gint)"hash"] = -1;
			lPS_D["hash"][(gint)"ver"] = 2;
		}
		return lPS_D;
	}

	/// <summary>
	/// 关闭该玩家的HashCheck检查
	/// 请使用imw中的HashCheckOff
	/// </summary>
	public void HashCheckOff()
	{
		HashCheck = false;
	}

	public bool GetBool(string subName)
	{
		return Data.GetBool(subName);
	}

	public void SetBool(string subName, bool value)
	{
		Data.SetBool(subName, value);
	}

	public int GetInt(string subName, int defaultvalue = 0)
	{
		return Data.GetInt(subName, defaultvalue);
	}

	public void SetInt(string subName, int value)
	{
		Data.SetInt(subName, value);
	}

	public long GetInt64(string subName, long defaultvalue = 0L)
	{
		return Data.GetInt64(subName, defaultvalue);
	}

	public void SetInt64(string subName, long value)
	{
		Data.SetInt64(subName, value);
	}

	public FInt64 GetFloat(string subName, FInt64 defaultvalue = default(FInt64))
	{
		return Data.GetFloat(subName, defaultvalue);
	}

	public void SetFloat(string subName, FInt64 value)
	{
		Data.SetFloat(subName, value);
	}

	public DateTime GetDateTime(string subName, DateTime defaultvalue = default(DateTime))
	{
		return Data.GetDateTime(subName, defaultvalue);
	}

	public void SetDateTime(string subName, DateTime value)
	{
		Data.SetDateTime(subName, value);
	}

	public string? GetString(string subName, string? defaultvalue = null)
	{
		return Data.GetString(subName, defaultvalue);
	}

	public void SetString(string subName, string? value)
	{
		Data.SetString(subName, value);
	}

	public double GetDouble(string subName, double defaultvalue = 0.0)
	{
		return Data.GetDouble(subName, defaultvalue);
	}

	public void SetDouble(string subName, double value)
	{
		Data.SetDouble(subName, value);
	}
}
