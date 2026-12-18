using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Timers;
using System.Windows;
using System.Windows.Media;
using LinePutScript;
using LinePutScript.Converter;
using LinePutScript.Localization.WPF;
using Panuon.WPF;
using Panuon.WPF.UI;
using VPet_Simulator.Core;

namespace VPet_Simulator.Windows.Interface;

/// <summary>
/// 日程表功能
/// </summary>
public class ScheduleTask : IDisposable
{
	/// <summary>
	/// 日程表日程
	/// </summary>
	public class ScheduleItemBase : NotifyPropertyChangedBase
	{
		public ScheduleTask Task;

		/// <summary>
		/// 休息时间
		/// </summary>
		public virtual int RestTime { get; set; }

		/// <summary>
		/// 工作时间
		/// </summary>
		public virtual int WorkTime { get; set; }

		/// <summary>
		/// 是否是当前正在进行的日程
		/// </summary>
		public bool IsNow
		{
			get
			{
				if (Task.ScheduleItems.Count < Task.NowIndex)
				{
					return false;
				}
				return Task.ScheduleItems[Task.NowIndex] == this;
			}
		}

		public Visibility IsNowVisibility
		{
			get
			{
				if (!IsNow)
				{
					return Visibility.Collapsed;
				}
				return Visibility.Visible;
			}
			set
			{
			}
		}

		public ScheduleItemBase(ScheduleTask task)
		{
			Task = task;
		}
	}

	/// <summary>
	/// 工作日程表日程
	/// </summary>
	public class WorkScheduleItem : ScheduleItemBase
	{
		private bool _isPreviousIsRest;

		/// <summary>
		/// 翻倍倍率
		/// </summary>
		public int DBL { get; set; }

		/// <summary>
		/// 当前绑定工作
		/// </summary>
		public GraphHelper.Work Work { get; set; }

		public ImageSource Image { get; set; }

		public string WorkName
		{
			get
			{
				return Work.NameTrans;
			}
			set
			{
			}
		}

		public string WorkLevel
		{
			get
			{
				return $"Lv {((DBL == 0) ? Work.LevelLimit : ((Work.LevelLimit + 10) * DBL))}";
			}
			set
			{
			}
		}

		public override int WorkTime
		{
			get
			{
				return Work.Time;
			}
			set
			{
			}
		}

		public Visibility IsOKVisibility
		{
			get
			{
				Package? packageWork = Task.PackageWork;
				if (packageWork != null && packageWork.IsActive() && Task.PackageWork.Level >= Work.LevelLimit)
				{
					return Visibility.Collapsed;
				}
				return Visibility.Visible;
			}
			set
			{
			}
		}

		public bool IsPreviousIsRest
		{
			get
			{
				return _isPreviousIsRest;
			}
			set
			{
				Set(ref _isPreviousIsRest, value, "IsPreviousIsRest");
			}
		}

		public WorkScheduleItem(ScheduleTask task, GraphHelper.Work work, int dbl)
			: base(task)
		{
			DBL = dbl;
			Work = work;
			string text = task.mw.ImageSources.FindSource("work_" + task.mw.Set.PetGraph + "_" + work.Graph) ?? task.mw.ImageSources.FindSource("work_" + task.mw.Set.PetGraph + "_" + work.Name);
			if (text == null)
			{
				Image = task.mw.ImageSources.FindImage("work_" + task.mw.Set.PetGraph + "_t_" + work.Type, "work_" + work.Type);
			}
			else
			{
				Image = ImageResources.NewSafeBitmapImage(text);
			}
			Image.Freeze();
		}
	}

	/// <summary>
	/// 学习日程表日程
	/// </summary>
	public class StudyScheduleItem : WorkScheduleItem
	{
		public new Visibility IsOKVisibility
		{
			get
			{
				Package? packageStudy = Task.PackageStudy;
				if (packageStudy != null && packageStudy.IsActive() && Task.PackageStudy.Level >= Work.LevelLimit)
				{
					return Visibility.Collapsed;
				}
				return Visibility.Visible;
			}
		}

		public StudyScheduleItem(ScheduleTask task, GraphHelper.Work work, int dbl)
			: base(task, work, dbl)
		{
		}
	}

	/// <summary>
	/// 工作日程表日程
	/// </summary>
	public class PlayScheduleItem : WorkScheduleItem
	{
		public override int WorkTime
		{
			get
			{
				return Work.Time / 2;
			}
			set
			{
			}
		}

		public override int RestTime
		{
			get
			{
				return Work.Time / 2;
			}
			set
			{
			}
		}

		public new Visibility IsOKVisibility => Visibility.Collapsed;

		public PlayScheduleItem(ScheduleTask task, GraphHelper.Work work, int dbl)
			: base(task, work, dbl)
		{
		}
	}

	/// <summary>
	/// 休息日程表日程
	/// </summary>
	public class RestScheduleItem : ScheduleItemBase
	{
		private int _restTime;

		/// <summary>
		/// 休息时间
		/// </summary>
		public override int RestTime
		{
			get
			{
				return _restTime;
			}
			set
			{
				Set(ref _restTime, value, "RestTime");
			}
		}

		public RestScheduleItem(ScheduleTask task, int restTime)
			: base(task)
		{
			RestTime = restTime;
		}
	}

	/// <summary>
	/// 套餐信息
	/// </summary>
	public class Package
	{
		private string? nametrans;

		private string? describetrans;

		/// <summary>
		/// 扣除比例，工作金钱和学习经验的实际收益倍率为 1 - Commissions，限制在 10%～1000%。
		/// </summary>
		private double commissions;

		/// <summary>
		/// 套餐名称
		/// </summary>
		[Line]
		public string Name { get; set; } = string.Empty;

		/// <summary>
		/// 协议名称 (已翻译)
		/// </summary>
		public string NameTrans
		{
			get
			{
				if (string.IsNullOrEmpty(nametrans))
				{
					nametrans = (string.IsNullOrEmpty(Name) ? "" : Name.Translate());
				}
				return nametrans;
			}
			set
			{
				nametrans = value;
			}
		}

		/// <summary>
		/// 描述
		/// </summary>
		[Line]
		public string Describe { get; set; } = string.Empty;

		/// <summary>
		/// 描述 已翻译
		/// </summary>
		public string DescribeTrans
		{
			get
			{
				if (string.IsNullOrEmpty(describetrans))
				{
					describetrans = (string.IsNullOrEmpty(Describe) ? "" : Describe.Translate());
				}
				return describetrans;
			}
			set
			{
				describetrans = value;
			}
		}

		[Line]
		public double Commissions
		{
			get
			{
				return commissions;
			}
			set
			{
				commissions = Math.Clamp(value, -9.0, 0.9);
			}
		}

		/// <summary>
		/// 办理费用
		/// </summary>
		[Line]
		public double Price { get; set; }

		/// <summary>
		/// 截止时间
		/// </summary>
		[Line]
		public DateTime EndTime { get; set; } = DateTime.MinValue;

		/// <summary>
		/// 是否自动续费
		/// </summary>
		[Line]
		public bool AutoRenew { get; set; }

		/// <summary>
		/// 可用等级
		/// </summary>
		[Line]
		public int Level { get; set; }

		public Package()
		{
		}

		/// <summary>
		/// 是否生效
		/// </summary>
		/// <returns>判断套餐是否生效</returns>
		public bool IsActive()
		{
			return DateTime.Now < EndTime;
		}

		public Package(PackageFull packageFull, int level)
		{
			Name = packageFull.Name;
			Describe = packageFull.Describe;
			Commissions = packageFull.Commissions;
			Price = packageFull.Price * (double)(200 * level - 100);
			EndTime = DateTime.Now.AddDays(packageFull.Duration);
			Level = (int)((double)level / packageFull.LevelInNeed);
		}
	}

	/// <summary>
	/// 套餐详细
	/// </summary>
	public class PackageFull : Package
	{
		/// <summary>
		/// 持续时间 (天)
		/// </summary>
		[Line]
		public int Duration { get; set; }

		/// <summary>
		/// 等级需求
		/// </summary>
		[Line]
		public double LevelInNeed { get; set; }

		/// <summary>
		/// 工作类型
		/// </summary>
		[Line]
		public GraphHelper.Work.WorkType WorkType { get; set; }

		public void FixOverLoad()
		{
			if (Duration < 1)
			{
				Duration = 1;
			}
			if (!double.IsFinite(LevelInNeed) || LevelInNeed < 1.0)
			{
				LevelInNeed = 1.25;
			}
			if (!double.IsFinite(Commissions))
			{
				Commissions = 0.2;
			}
			double num = (double)Math.Min(Duration, 7) + 0.85 * (double)Math.Min(Math.Max(Duration - 7, 0), 7) + 0.7 * (double)Math.Max(Duration - 14, 0);
			double num2 = Math.Pow(Math.Max(0.0, (1.0 - Commissions - 0.5) / 0.3), 1.5);
			double num3 = Math.Clamp(1.25 / LevelInNeed, 0.75, 1.25);
			double num4 = 0.2 * (num / 7.0) * num2 * num3;
			double num5 = Math.Ceiling(num4 * 0.8 * 100.0 - 1E-09) / 100.0;
			if (!double.IsFinite(Price) || Price < 0.0)
			{
				Price = Math.Ceiling(num4 * 100.0 - 1E-09) / 100.0;
			}
			else if (Price < num5)
			{
				Price = num5;
			}
		}

		public override string ToString()
		{
			return NameTrans;
		}
	}

	private IMainWindow mw;

	private bool isOn;

	private int RestTime = 2;

	private Timer RestTimer = new Timer
	{
		Interval = 30000.0,
		AutoReset = false
	};

	private Package? packageWork;

	private Package? packageStudy;

	public ObservableCollection<ScheduleItemBase> ScheduleItems { get; set; } = new ObservableCollection<ScheduleItemBase>();

	public int NowIndex { get; set; }

	public bool IsOn
	{
		get
		{
			return isOn;
		}
		set
		{
			if (isOn != value)
			{
				isOn = value;
				mw.Buff.IsScheduleOn = value;
			}
		}
	}

	public Package? PackageWork
	{
		get
		{
			return packageWork;
		}
		set
		{
			packageWork = value;
			RefreshCommissions();
		}
	}

	public Package? PackageStudy
	{
		get
		{
			return packageStudy;
		}
		set
		{
			packageStudy = value;
			RefreshCommissions();
		}
	}

	private void RefreshCommissions()
	{
		Package? package = PackageWork;
		Package package2 = ((package != null && package.IsActive()) ? PackageWork : null);
		Package? package3 = PackageStudy;
		Package package4 = ((package3 != null && package3.IsActive()) ? PackageStudy : null);
		List<Buff.Effect> list = new List<Buff.Effect>();
		if (package2 != null && package2.Commissions != 0.0)
		{
			list.Add(new Buff.Effect
			{
				SourceKey = "schedule.commissions",
				Activity = PetActivity.ScheduleWork,
				Reward = 1.0 - package2.Commissions,
				EndTime = package2.EndTime,
				IsDebuff = (package2.Commissions > 0.0),
				Icon = "\uf2ac",
				Source = package2.NameTrans,
				Name = "工作中介抽成".Translate(),
				Description = package2.DescribeTrans
			});
		}
		if (package4 != null && package4.Commissions != 0.0)
		{
			list.Add(new Buff.Effect
			{
				SourceKey = "schedule.commissions",
				Activity = PetActivity.ScheduleStudy,
				Reward = 1.0 - package4.Commissions,
				EndTime = package4.EndTime,
				IsDebuff = (package4.Commissions > 0.0),
				Icon = "\ued3d",
				Source = package4.NameTrans,
				Name = "培训机构学习效率".Translate(),
				Description = package4.DescribeTrans
			});
		}
		if (list.Count == 0)
		{
			mw.Buff.Remove("schedule.commissions");
		}
		else
		{
			mw.Buff.Update(list);
		}
	}

	/// <summary>
	/// 根据设置获取日程表
	/// </summary>
	public ScheduleTask(IMainWindow imw)
	{
		mw = imw;
		if (mw.GameSavesData.Data.ContainsLine("schedule"))
		{
			int num = 0;
			ILine line = mw.GameSavesData.Data["schedule"];
			while (line.Contains(num.ToString()))
			{
				string[] sub = line[(gstr)num.ToString()]?.Split(',');
				if (sub == null)
				{
					num++;
					continue;
				}
				if (sub[0] == "rest")
				{
					ScheduleItems.Add(new RestScheduleItem(this, int.Parse(sub[1])));
				}
				else
				{
					GraphHelper.Work work = mw.Core.Graph.GraphConfig.Works.Find((GraphHelper.Work w) => w.Name == sub[0]);
					if (work != null)
					{
						int dbl = int.Parse(sub[1]);
						switch (work.Type)
						{
						case GraphHelper.Work.WorkType.Work:
							ScheduleItems.Add(new WorkScheduleItem(this, work, dbl));
							break;
						case GraphHelper.Work.WorkType.Study:
							ScheduleItems.Add(new StudyScheduleItem(this, work, dbl));
							break;
						case GraphHelper.Work.WorkType.Play:
							ScheduleItems.Add(new PlayScheduleItem(this, work, dbl));
							break;
						}
					}
				}
				num++;
			}
			if (mw.GameSavesData.Data.ContainsLine("schedule_work"))
			{
				packageWork = LPSConvert.DeserializeObject<Package>(mw.GameSavesData.Data["schedule_work"]);
			}
			if (mw.GameSavesData.Data.ContainsLine("schedule_study"))
			{
				packageStudy = LPSConvert.DeserializeObject<Package>(mw.GameSavesData.Data["schedule_study"]);
			}
			NowIndex = line[(gint)"now"];
			isOn = line[(gbol)"ison"];
		}
		imw.Main.WorkTimer.E_FinishWork += WorkTimer_E_FinishWork;
		imw.Buff.IsScheduleOn = IsOn;
		RefreshCommissions();
		RestTimer.Elapsed += RestTimer_Elapsed;
		if (IsOn)
		{
			RestTimer.Start();
		}
	}

	public void Save()
	{
		mw.GameSavesData.Data["schedule"].Clear();
		mw.GameSavesData.Data["schedule"][(gint)"now"] = NowIndex;
		mw.GameSavesData.Data["schedule"][(gbol)"ison"] = IsOn;
		for (int i = 0; i < ScheduleItems.Count; i++)
		{
			if (ScheduleItems[i] is RestScheduleItem restScheduleItem)
			{
				mw.GameSavesData.Data["schedule"][(gstr)i.ToString()] = $"rest,{restScheduleItem.RestTime}";
			}
			else if (ScheduleItems[i] is WorkScheduleItem workScheduleItem)
			{
				mw.GameSavesData.Data["schedule"][(gstr)i.ToString()] = $"{workScheduleItem.Work.Name},{workScheduleItem.DBL}";
			}
		}
		if (PackageWork == null)
		{
			mw.GameSavesData.Data.Remove("schedule_work");
		}
		else
		{
			mw.GameSavesData.Data["schedule_work"] = LPSConvert.SerializeObject(PackageWork, "schedule_work");
		}
		if (PackageStudy == null)
		{
			mw.GameSavesData.Data.Remove("schedule_study");
		}
		else
		{
			mw.GameSavesData.Data["schedule_study"] = LPSConvert.SerializeObject(PackageStudy, "schedule_study");
		}
	}

	public bool AutoRenew()
	{
		bool result = false;
		if (PackageWork != null && PackageWork.AutoRenew && !PackageWork.IsActive())
		{
			PackageFull packageFull = mw.SchedulePackage.Find((PackageFull x) => x.WorkType == GraphHelper.Work.WorkType.Work && x.Name == PackageWork.Name);
			if (packageFull != null)
			{
				Package package = new Package(packageFull, Math.Max(1, (int)Math.Ceiling((double)PackageWork.Level * packageFull.LevelInNeed)))
				{
					Level = PackageWork.Level,
					AutoRenew = true
				};
				if (package.Price <= mw.GameSavesData.GameSave.Money)
				{
					PackageWork = package;
					mw.GameSavesData.GameSave.Money -= package.Price;
					result = true;
				}
			}
		}
		if (PackageStudy != null && PackageStudy.AutoRenew && !PackageStudy.IsActive())
		{
			PackageFull packageFull2 = mw.SchedulePackage.Find((PackageFull x) => x.WorkType == GraphHelper.Work.WorkType.Study && x.Name == PackageStudy.Name);
			if (packageFull2 != null)
			{
				Package package2 = new Package(packageFull2, Math.Max(1, (int)Math.Ceiling((double)PackageStudy.Level * packageFull2.LevelInNeed)))
				{
					Level = PackageStudy.Level,
					AutoRenew = true
				};
				if (package2.Price <= mw.GameSavesData.GameSave.Money)
				{
					PackageStudy = package2;
					mw.GameSavesData.GameSave.Money -= package2.Price;
					result = true;
				}
			}
		}
		return result;
	}

	/// <summary>
	/// 签约或改签，按当前套餐期限折算退款后结算差价。
	/// </summary>
	public bool TrySignPackage(PackageFull template, int level, out double refund)
	{
		Package package = new Package(template, level);
		Package previous = ((template.WorkType == GraphHelper.Work.WorkType.Work) ? PackageWork : PackageStudy);
		refund = 0.0;
		Package package2 = previous;
		if (package2 != null && package2.IsActive())
		{
			PackageFull packageFull = mw.SchedulePackage.Find((PackageFull x) => x.WorkType == template.WorkType && x.Name == previous.Name);
			if (packageFull != null)
			{
				refund = previous.Price * Math.Clamp((previous.EndTime - DateTime.Now).TotalDays / (double)packageFull.Duration, 0.0, 1.0);
			}
		}
		if (package.Price > mw.GameSavesData.GameSave.Money + refund)
		{
			return false;
		}
		mw.GameSavesData.GameSave.Money += refund - package.Price;
		if (template.WorkType == GraphHelper.Work.WorkType.Work)
		{
			PackageWork = package;
		}
		else
		{
			PackageStudy = package;
		}
		return true;
	}

	private void RestTimer_Elapsed(object? sender, ElapsedEventArgs? e)
	{
		if (RestTime-- >= 0)
		{
			if (RestTime == 0)
			{
				StartWork();
			}
			else
			{
				RestTimer.Start();
			}
		}
	}

	/// <summary>
	/// 开始工作
	/// </summary>
	public void StartWork()
	{
		RestTime = -100;
		if (!IsOn || ScheduleItems.Count <= 0)
		{
			return;
		}
		if (NowIndex >= ScheduleItems.Count)
		{
			NowIndex = 0;
		}
		AutoRenew();
		ScheduleItemBase scheduleItemBase = ScheduleItems[NowIndex];
		WorkScheduleItem wsi = scheduleItemBase as WorkScheduleItem;
		if (wsi != null)
		{
			if (wsi.Work.Type == GraphHelper.Work.WorkType.Work)
			{
				Package? package = PackageWork;
				if (package == null || !package.IsActive())
				{
					mw.Dispatcher.Invoke(() => MessageBoxX.Show("工作套餐未激活,请前往日程表签署工作中介套餐".Translate(), "套餐未激活".Translate()));
					IsOn = false;
					return;
				}
				if (PackageWork.Level < wsi.Work.LevelLimit)
				{
					mw.Dispatcher.Invoke(() => MessageBoxX.Show("工作套餐等级不足({0}/{1}),\n请选择更低等级要求/倍率的工作或前往日程表签署新的工作中介套餐".Translate(PackageWork.Level, wsi.Work.LevelLimit), "套餐等级不足".Translate()));
					IsOn = false;
					return;
				}
			}
			else if (wsi.Work.Type == GraphHelper.Work.WorkType.Study)
			{
				Package? package2 = PackageStudy;
				if (package2 == null || !package2.IsActive())
				{
					mw.Dispatcher.Invoke(() => MessageBoxX.Show("学习套餐未激活,请前往日程表签署培训机构套餐".Translate(), "套餐未激活".Translate()));
					IsOn = false;
					return;
				}
				if (PackageStudy.Level < wsi.Work.LevelLimit)
				{
					mw.Dispatcher.Invoke(() => MessageBoxX.Show("学习套餐等级不足({0}/{1}),\n请选择更低等级要求/倍率的学习或前往日程表签署新的培训机构套餐".Translate(PackageStudy.Level, wsi.Work.LevelLimit), "套餐等级不足".Translate()));
					IsOn = false;
					return;
				}
			}
			GraphHelper.Work newwork = wsi.Work.Double(wsi.DBL);
			while (mw.GameSavesData.GameSave.Level < newwork.LevelLimit && wsi.DBL > 1)
			{
				wsi.DBL -= 1;
				newwork = wsi.Work.Double(wsi.DBL);
			}
			mw.Dispatcher.Invoke(() => mw.Main.StartWork(newwork));
			NowIndex++;
		}
		else if (ScheduleItems[NowIndex] is RestScheduleItem restScheduleItem)
		{
			NowIndex++;
			RestTime = restScheduleItem.RestTime * 2;
			RestTimer.Start();
		}
	}

	/// <summary>
	/// 开始日程表
	/// </summary>
	public void Start()
	{
		IsOn = true;
		NowIndex = 0;
		StartWork();
	}

	/// <summary>
	/// 停止日程表
	/// </summary>
	public void Stop()
	{
		IsOn = false;
		RestTime = -100;
		RestTimer.Stop();
	}

	public void Dispose()
	{
		Stop();
		mw.Main.WorkTimer.E_FinishWork -= WorkTimer_E_FinishWork;
		RestTimer.Elapsed -= RestTimer_Elapsed;
		RestTimer.Dispose();
	}

	private void WorkTimer_E_FinishWork(WorkTimer.FinishWorkInfo obj)
	{
		if (IsOn)
		{
			if (obj.spendtime < (double)(obj.work.Time / 2))
			{
				Stop();
				return;
			}
			RestTime = 1;
			RestTimer.Start();
		}
	}

	/// <summary>
	/// 添加工作到日程表
	/// </summary>
	/// <param name="work">工作</param>
	/// <param name="dbl">倍率</param>
	public void AddWork(GraphHelper.Work work, int dbl)
	{
		ScheduleItems.Add(new WorkScheduleItem(this, work, dbl));
	}

	/// <summary>
	/// 添加学习到日程表
	/// </summary>
	/// <param name="work">工作</param>
	/// <param name="dbl">倍率</param>
	public void AddStudy(GraphHelper.Work work, int dbl)
	{
		ScheduleItems.Add(new StudyScheduleItem(this, work, dbl));
	}

	/// <summary>
	/// 添加游玩到日程表
	/// </summary>
	/// <param name="work">工作</param>
	/// <param name="dbl">倍率</param>
	public void AddPlay(GraphHelper.Work work, int dbl)
	{
		ScheduleItems.Add(new PlayScheduleItem(this, work, dbl));
	}

	/// <summary>
	/// 添加休息到日程表
	/// </summary>
	/// <param name="restTime">休息时间</param>
	public void AddRest(int restTime)
	{
		ScheduleItems.Add(new RestScheduleItem(this, restTime));
	}
}
