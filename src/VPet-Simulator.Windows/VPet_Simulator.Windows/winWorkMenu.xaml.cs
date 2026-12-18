using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using LinePutScript.Localization.WPF;
using Panuon.WPF;
using Panuon.WPF.UI;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;

namespace VPet_Simulator.Windows;

public partial class winWorkMenu : WindowX, IComponentConnector, IStyleConnector
{
	private MainWindow mw;

	private List<GraphHelper.Work> ws;

	private List<GraphHelper.Work> ss;

	private List<GraphHelper.Work> ps;

	private readonly ObservableCollection<string> _workDetails = new ObservableCollection<string>();

	private readonly ObservableCollection<string> _studyDetails = new ObservableCollection<string>();

	private readonly ObservableCollection<string> _playDetails = new ObservableCollection<string>();

	private readonly ObservableCollection<string> _starDetails = new ObservableCollection<string>();

	private readonly ObservableCollection<ScheduleTask.ScheduleItemBase> _schedules;

	private bool AllowChange;

	private GraphHelper.Work? nowwork;

	private GraphHelper.Work? nowworkdisplay;

	private int sworkTime;

	private int srestTime;

	private ScheduleTask.Package? pack;

	private ScheduleTask.PackageFull? nowselefull;

	public void ShowImageDefault(GraphHelper.Work.WorkType type)
	{
		Dispatcher.BeginInvoke((Action)(() =>
		{
			WorkViewImage.Source = mw.ImageSources.FindImage("work_" + mw.Set.PetGraph + "_t_" + type, "work_" + type);
		}), DispatcherPriority.Loaded);
		_schedules.CollectionChanged += Schedules_CollectionChanged;
		icSchedule.ItemsSource = _schedules;
	}

	public winWorkMenu(MainWindow mw, GraphHelper.Work.WorkType type)
	{
		InitializeComponent();
		this.mw = mw;
		mw.Main.WorkList(out ws, out ss, out ps);
		if (ws.Count == 0)
		{
			LsbCategory.Items.Remove(LsbiWork);
		}
		else
		{
			foreach (GraphHelper.Work w in ws)
			{
				_workDetails.Add(w.NameTrans);
			}
		}
		if (ss.Count == 0)
		{
			LsbCategory.Items.Remove(LsbiStudy);
		}
		else
		{
			foreach (GraphHelper.Work s in ss)
			{
				_studyDetails.Add(s.NameTrans);
			}
		}
		if (ps.Count == 0)
		{
			LsbCategory.Items.Remove(LsbiPlay);
		}
		else
		{
			foreach (GraphHelper.Work p in ps)
			{
				_playDetails.Add(p.NameTrans);
			}
		}
		foreach (GraphHelper.Work item in mw.WorkStar())
		{
			_starDetails.Add(item.NameTrans);
		}
		LsbCategory.SelectedIndex = (int)type;
		_schedules = mw.ScheduleTask.ScheduleItems;
		ShowImageDefault(type);
		CalculateSceduleTime();
		imgAgency.Source = mw.ImageSources.FindImage("work_" + mw.Set.PetGraph + "_agency_job", "work_agency_job");
		tbtnAgencyTraning.IsChecked = false;
		rTaskType.Text = "抽成".Translate();
		cbDIYName.IsChecked = mw.Set["workmenu"].GetBool("DIY_Enable");
		tbDIYName.Text = mw.Set["workmenu"].GetString("DIY_TEXT" + LsbCategory.SelectedIndex);
		foreach (ScheduleTask.PackageFull item2 in mw.SchedulePackage.FindAll((ScheduleTask.PackageFull x) => x.WorkType == GraphHelper.Work.WorkType.Work))
		{
			combTaskType.Items.Add(item2);
		}
		if (mw.Core.Save.Level >= 15)
		{
			blockTask.Visibility = Visibility.Collapsed;
		}
		rpnDisplay(mw.ScheduleTask.PackageWork, GraphHelper.Work.WorkType.Work);
		sliderTaskLevel.Maximum = mw.Core.Save.Level / 5 * 5;
		if (mw.Core.Save.Level > 200)
		{
			sliderTaskLevel.TickFrequency = mw.Core.Save.Level / 100 * 5;
		}
		else
		{
			sliderTaskLevel.TickFrequency = 5.0;
		}
		tbtnCurrentPlan.IsChecked = mw.ScheduleTask.PackageWork?.IsActive() ?? false;
		btnStartSchedule.IsChecked = mw.ScheduleTask.IsOn;
		AllowChange = true;
		combTaskType.SelectedIndex = 0;
		ComboBoxHelper.SetWatermark(detailTypes, "---" + "请选择".Translate() + "---");
		ComboBoxHelper.SetWatermark(combTaskType, "---" + "请选择".Translate() + "套餐".Translate() + "---");
	}

	public bool IsWorkStar(GraphHelper.Work work)
	{
		return mw.Set["work_star"].GetBool(work.Name);
	}

	public void SetWorkStar(GraphHelper.Work work, bool setvalue)
	{
		mw.Set["work_star"].SetBool(work.Name, setvalue);
	}

	public void ShowWork()
	{
		if (nowwork == null)
		{
			return;
		}
		AllowChange = false;
		btnStart.IsEnabled = true;
		if (nowwork.LevelLimit > mw.GameSavesData.GameSave.Level)
		{
			wDouble.Visibility = Visibility.Collapsed;
			wDouble.Value = 1.0;
		}
		else
		{
			int num = Math.Min(4000, mw.GameSavesData.GameSave.Level) / (nowwork.LevelLimit + 10);
			if (num <= 1)
			{
				wDouble.Visibility = Visibility.Collapsed;
				wDouble.Value = 1.0;
			}
			else
			{
				wDouble.Visibility = Visibility.Visible;
				wDouble.Maximum = num;
				if (num > 25)
				{
					wDouble.TickFrequency = num / 25;
				}
				else
				{
					wDouble.TickFrequency = 1.0;
				}
				wDouble.Value = mw.Set["workmenu"].GetInt("double_" + nowwork.Name, 1);
			}
		}
		if (wDouble.Value == 1.0)
		{
			ShowWork((GraphHelper.Work)nowwork.Clone());
		}
		else
		{
			ShowWork(nowwork.Double((int)wDouble.Value));
		}
		AllowChange = true;
	}

	public void ShowWork(GraphHelper.Work work)
	{
		if (!mw.Set["gameconfig"].GetBool("noAutoCal") && work.IsOverLoad())
		{
			work.FixOverLoad();
		}
		nowworkdisplay = work;
		string text = mw.ImageSources.FindSource("work_" + mw.Set.PetGraph + "_" + work.Graph) ?? mw.ImageSources.FindSource("work_" + mw.Set.PetGraph + "_" + work.Name);
		if (text == null)
		{
			ShowImageDefault(work.Type);
		}
		else
		{
			WorkViewImage.Source = ImageResources.NewSafeBitmapImage(text);
		}
		if (work.Type == GraphHelper.Work.WorkType.Work)
		{
			tbGain.Text = "金钱".Translate();
		}
		else
		{
			tbGain.Text = "经验".Translate();
		}
		tbSpeed.Text = work.Get().ToString("f2");
		tbFood.Text = work.StrengthFood.ToString("f2");
		tbDrink.Text = work.StrengthDrink.ToString("f2");
		tbSpirit.Text = work.Feeling.ToString("f2");
		tbLvLimit.Text = work.LevelLimit.ToString("f0");
		if (work.Time > 100)
		{
			tbTime.Text = (work.Time / 60).ToString("f2") + "h";
		}
		else
		{
			tbTime.Text = work.Time + "m";
		}
		tbBonus.Text = "x" + (1.0 + work.FinishBonus).ToString("f2");
		tbRatio.Text = "x" + wDouble.Value.ToString("f0");
		tbtn_star.IsChecked = IsWorkStar(work);
	}

	private void LsbCategory_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		Dispatcher.BeginInvoke((Action)(() =>
		{
			_ = detailTypes.SelectedIndex;
			if (LsbCategory.SelectedIndex < 3)
			{
				ShowImageDefault((GraphHelper.Work.WorkType)LsbCategory.SelectedIndex);
			}
			gdWork.Visibility = Visibility.Visible;
			gdSchedule.Visibility = Visibility.Collapsed;
			tbDIYName.Text = mw.Set["workmenu"].GetString("DIY_TEXT" + LsbCategory.SelectedIndex);
			switch (LsbCategory.SelectedIndex)
			{
			case 0:
				detailTypes.ItemsSource = _workDetails;
				btnStart.Content = "开始工作".Translate();
				ComboBoxHelper.SetWatermark(detailTypes, "---" + "请选择".Translate() + "工作".Translate() + "---");
				TextBoxHelper.SetWatermark(tbDIYName, "自定义{0}名称".Translate("工作".Translate()));
				break;
			case 1:
				detailTypes.ItemsSource = _studyDetails;
				btnStart.Content = "开始学习".Translate();
				ComboBoxHelper.SetWatermark(detailTypes, "---" + "请选择".Translate() + "学习".Translate() + "---");
				TextBoxHelper.SetWatermark(tbDIYName, "自定义{0}名称".Translate("学习".Translate()));
				break;
			case 2:
				detailTypes.ItemsSource = _playDetails;
				btnStart.Content = "开始玩耍".Translate();
				ComboBoxHelper.SetWatermark(detailTypes, "---" + "请选择".Translate() + "玩耍".Translate() + "---");
				TextBoxHelper.SetWatermark(tbDIYName, "自定义{0}名称".Translate("玩耍".Translate()));
				break;
			case 3:
				detailTypes.ItemsSource = _starDetails;
				btnStart.Content = "开始活动".Translate();
				ComboBoxHelper.SetWatermark(detailTypes, "---" + "请选择".Translate() + "---");
				TextBoxHelper.SetWatermark(tbDIYName, "自定义{0}名称".Translate(""));
				break;
			case 4:
				gdWork.Visibility = Visibility.Collapsed;
				gdSchedule.Visibility = Visibility.Visible;
				return;
			}
			detailTypes_SelectionChanged(null, null);
		}), DispatcherPriority.Loaded);
	}

	private void wDouble_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
	{
		if (AllowChange && nowwork != null)
		{
			mw.Set["workmenu"].SetInt("double_" + nowwork.Name, (int)wDouble.Value);
			ShowWork(nowwork.Double((int)wDouble.Value));
		}
	}

	private void detailTypes_SelectionChanged(object? sender, SelectionChangedEventArgs? e)
	{
		Dispatcher.BeginInvoke((Action)(() =>
		{
			if (detailTypes.SelectedIndex < 0)
			{
				btnStart.IsEnabled = false;
				btnAddAuto.IsEnabled = false;
				tbtn_star.IsChecked = false;
				tbGain.Text = "??";
				tbSpeed.Text = "??";
				tbFood.Text = "??";
				tbDrink.Text = "??";
				tbSpirit.Text = "??";
				tbLvLimit.Text = "??";
				tbTime.Text = "??";
				tbBonus.Text = "??";
				tbRatio.Text = "??";
			}
			else
			{
				btnStart.IsEnabled = true;
				switch (LsbCategory.SelectedIndex)
				{
				case 0:
					nowwork = ws[detailTypes.SelectedIndex];
					btnAddAuto.IsEnabled = mw.ScheduleTask.PackageWork?.IsActive() ?? false;
					break;
				case 1:
					nowwork = ss[detailTypes.SelectedIndex];
					btnAddAuto.IsEnabled = mw.ScheduleTask.PackageStudy?.IsActive() ?? false;
					break;
				case 2:
					nowwork = ps[detailTypes.SelectedIndex];
					btnAddAuto.IsEnabled = mw.Core.Save.Level >= 15;
					break;
				case 3:
				{
					if (!AllowChange)
					{
						return;
					}
					List<GraphHelper.Work> list = mw.WorkStar();
					if (list.Count <= detailTypes.SelectedIndex)
					{
						return;
					}
					nowwork = list[detailTypes.SelectedIndex];
					btnAddAuto.IsEnabled = mw.Core.Save.Level >= 15;
					break;
				}
				case 4:
					return;
				}
				ShowWork();
			}
		}), DispatcherPriority.Loaded);
	}

	private void Window_Closed(object sender, EventArgs e)
	{
		mw.winWorkMenu = null;
	}

	private void Schedules_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs? e)
	{
		CalculateSceduleTime();
	}

	private void btnStart_Click(object sender, RoutedEventArgs e)
	{
		if (nowworkdisplay != null)
		{
			mw.Set["workmenu"].SetString("DIY_TEXT" + LsbCategory.SelectedIndex, tbDIYName.Text);
			if (cbDIYName.IsChecked == true && !string.IsNullOrWhiteSpace(tbDIYName.Text))
			{
				nowworkdisplay.nametrans = tbDIYName.Text;
			}
			if (mw.Main.StartWork(nowworkdisplay))
			{
				Close();
			}
		}
	}

	private void tbtn_star_Click(object sender, RoutedEventArgs e)
	{
		if (nowwork == null)
		{
			return;
		}
		SetWorkStar(nowwork, tbtn_star.IsChecked == true);
		AllowChange = false;
		_starDetails.Clear();
		mw.WorkStarMenu.Items.Clear();
		mw.Main.ToolBar.MenuStudy.Items.Clear();
		mw.Main.ToolBar.MenuWork.Items.Clear();
		mw.Main.ToolBar.MenuPlay.Items.Clear();
		foreach (GraphHelper.Work v in mw.WorkStar())
		{
			_starDetails.Add(v.NameTrans);
			MenuItem menuItem = new MenuItem
			{
				Header = v.NameTrans
			};
			menuItem.Click += (object s, RoutedEventArgs e2) =>
			{
				mw.Main.ToolBar.StartWork(v.Double(mw.Set["workmenu"].GetInt("double_" + v.Name, 1)));
			};
			mw.WorkStarMenu.Items.Add(menuItem);
			menuItem = new MenuItem
			{
				Header = v.NameTrans
			};
			menuItem.Click += (object s, RoutedEventArgs e2) =>
			{
				mw.Main.ToolBar.StartWork(v.Double(mw.Set["workmenu"].GetInt("double_" + v.Name, 1)));
			};
			switch (v.Type)
			{
			case GraphHelper.Work.WorkType.Work:
				mw.Main.ToolBar.MenuWork.Items.Add(menuItem);
				break;
			case GraphHelper.Work.WorkType.Study:
				mw.Main.ToolBar.MenuStudy.Items.Add(menuItem);
				break;
			case GraphHelper.Work.WorkType.Play:
				mw.Main.ToolBar.MenuPlay.Items.Add(menuItem);
				break;
			}
		}
		if (detailTypes.ItemsSource == _starDetails)
		{
			detailTypes_SelectionChanged(null, null);
		}
		AllowChange = true;
	}

	private void btnStartSchedule_Click(object sender, RoutedEventArgs e)
	{
		if (btnStartSchedule.IsChecked != mw.ScheduleTask.IsOn)
		{
			if (mw.ScheduleTask.IsOn)
			{
				mw.ScheduleTask.Stop();
			}
			else if ((double)sworkTime / (double)(sworkTime + srestTime) > 0.71)
			{
				MessageBoxX.Show("工作时间过长,请添加更多的休息时间".Translate(), "工作时间过长".Translate());
				btnStartSchedule.IsChecked = false;
			}
			else
			{
				mw.ScheduleTask.Start();
			}
		}
	}

	private void NumberInput_ValueChanged(object sender, SelectedValueChangedRoutedEventArgs<double?> e)
	{
		CalculateSceduleTime();
	}

	private void CalculateSceduleTime()
	{
		sworkTime = 0;
		srestTime = 0;
		for (int i = 0; i < _schedules.Count; i++)
		{
			ScheduleTask.ScheduleItemBase scheduleItemBase = _schedules[i];
			ScheduleTask.ScheduleItemBase scheduleItemBase2 = ((i == 0) ? null : _schedules[i - 1]);
			if (scheduleItemBase is ScheduleTask.WorkScheduleItem workScheduleItem)
			{
				workScheduleItem.IsPreviousIsRest = scheduleItemBase2 is ScheduleTask.RestScheduleItem;
			}
			sworkTime += scheduleItemBase.WorkTime;
			srestTime += scheduleItemBase.RestTime;
		}
		rpgbSchedule.Maximum = sworkTime + srestTime;
		rpgbSchedule.Value = sworkTime;
		runScheduleWork.Text = sworkTime.ToString();
		runScheduleRest.Text = srestTime.ToString();
		double num = (double)sworkTime / (double)(sworkTime + srestTime);
		runSchedulePercentage.Text = num.ToString("p0");
		if (num > 0.71)
		{
			runSchedulePercentage.Foreground = new SolidColorBrush(Colors.OrangeRed);
		}
		else
		{
			runSchedulePercentage.Foreground = Function.ResourcesBrush(Function.BrushType.DARKPrimary);
		}
		rpgbSchedule.Foreground = runSchedulePercentage.Foreground;
	}

	private void rpnDisplay(ScheduleTask.Package? package, GraphHelper.Work.WorkType type)
	{
		if (package == null)
		{
			TextBlock textBlock = rpnDescribe;
			string text = (rpnName.Text = "暂无签署套餐".Translate());
			textBlock.Text = text;
			TextBlock textBlock2 = rpnEndDate;
			TextBlock textBlock3 = rpnPrice;
			string text3 = (rpnCommissions.Text = "-");
			text = (textBlock3.Text = text3);
			textBlock2.Text = text;
			rpnEndDay.Text = "0";
			pack = null;
			rpnAutoRenew.IsEnabled = false;
			rpnAutoRenew.IsChecked = false;
			return;
		}
		AllowChange = false;
		pack = package;
		rpnAutoRenew.IsEnabled = true;
		rpnName.Text = package.NameTrans;
		if (type == GraphHelper.Work.WorkType.Work)
		{
			rpnCommissions.Text = package.Commissions.ToString("p0");
		}
		else
		{
			rpnCommissions.Text = (1.0 - package.Commissions).ToString("p0");
		}
		rpnDescribe.Text = package.DescribeTrans;
		rpnPrice.Text = package.Price.ToString("N0");
		rpnEndDate.Text = package.EndTime.ToString("MM/dd");
		rpnLevelInNeed.Text = package.Level.ToString();
		rpnAutoRenew.IsChecked = package.AutoRenew;
		double totalHours = (package.EndTime - DateTime.Now).TotalHours;
		if (totalHours <= 0.0)
		{
			rpnEndDay.Text = "0";
		}
		else if (totalHours <= 24.0)
		{
			rpnEndDay.Text = totalHours.ToString("f1");
		}
		else
		{
			rpnEndDay.Text = totalHours.ToString("f0");
		}
		AllowChange = true;
	}

	private void tbtn_Agency_CheckChanged(object sender, RoutedEventArgs e)
	{
		if (imgAgency == null)
		{
			return;
		}
		sliderTaskLevel.Maximum = mw.Core.Save.Level / 5 * 5;
		if (mw.Core.Save.Level > 200)
		{
			sliderTaskLevel.TickFrequency = mw.Core.Save.Level / 100 * 5;
		}
		else
		{
			sliderTaskLevel.TickFrequency = 5.0;
		}
		if (sender == tbtnAgencyJob)
		{
			imgAgency.Source = mw.ImageSources.FindImage("work_" + mw.Set.PetGraph + "_agency_job", "work_agency_job");
			tbtnAgencyTraning.IsChecked = false;
			rTaskType.Text = "抽成".Translate();
			combTaskType.Items.Clear();
			foreach (ScheduleTask.PackageFull item in mw.SchedulePackage.FindAll((ScheduleTask.PackageFull x) => x.WorkType == GraphHelper.Work.WorkType.Work))
			{
				combTaskType.Items.Add(item);
			}
			combTaskType.SelectedIndex = 0;
			rpnDisplay(mw.ScheduleTask.PackageWork, nowselefull?.WorkType ?? GraphHelper.Work.WorkType.Work);
			tbtnCurrentPlan.IsChecked = mw.ScheduleTask.PackageWork?.IsActive() ?? false;
		}
		else
		{
			if (sender != tbtnAgencyTraning)
			{
				return;
			}
			imgAgency.Source = mw.ImageSources.FindImage("work_" + mw.Set.PetGraph + "_agency_training", "work_agency_training");
			tbtnAgencyJob.IsChecked = false;
			rTaskType.Text = "效率".Translate();
			combTaskType.Items.Clear();
			foreach (ScheduleTask.PackageFull item2 in mw.SchedulePackage.FindAll((ScheduleTask.PackageFull x) => x.WorkType == GraphHelper.Work.WorkType.Study))
			{
				combTaskType.Items.Add(item2);
			}
			combTaskType.SelectedIndex = 0;
			rpnDisplay(mw.ScheduleTask.PackageStudy, nowselefull?.WorkType ?? GraphHelper.Work.WorkType.Study);
			tbtnCurrentPlan.IsChecked = mw.ScheduleTask.PackageStudy?.IsActive() ?? false;
		}
	}

	private void tbtnAgency_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		if ((sender as ToggleButton).IsChecked == true)
		{
			e.Handled = true;
		}
	}

	private void btnSignAgency_Click(object sender, RoutedEventArgs e)
	{
		if (nowselefull == null)
		{
			return;
		}
		if (nowselefull.WorkType == GraphHelper.Work.WorkType.Work)
		{
			ScheduleTask.Package? packageWork = mw.ScheduleTask.PackageWork;
			if (packageWork != null && packageWork.IsActive() && MessageBoxX.Show("工作套餐已激活,是否替换?".Translate(), "套餐已激活".Translate(), MessageBoxButton.YesNo) != MessageBoxResult.Yes)
			{
				return;
			}
		}
		else
		{
			ScheduleTask.Package? packageStudy = mw.ScheduleTask.PackageStudy;
			if (packageStudy != null && packageStudy.IsActive() && MessageBoxX.Show("学习套餐已激活,是否替换?".Translate(), "套餐已激活".Translate(), MessageBoxButton.YesNo) != MessageBoxResult.Yes)
			{
				return;
			}
		}
		if (!mw.ScheduleTask.TrySignPackage(nowselefull, (int)sliderTaskLevel.Value, out var refund))
		{
			MessageBoxX.Show("金钱不足".Translate(), "签署失败".Translate());
			return;
		}
		ScheduleTask.Package package = ((nowselefull.WorkType == GraphHelper.Work.WorkType.Work) ? mw.ScheduleTask.PackageWork : mw.ScheduleTask.PackageStudy);
		rpnDisplay(package, nowselefull.WorkType);
		tbtnCurrentPlan.IsChecked = true;
		MessageBoxX.Show("套餐 {0} 签署成功".Translate(package.NameTrans) + ((refund == 0.0) ? "" : ("\n" + "获得 {0:f1} 退款".Translate(refund))), "签署成功".Translate());
	}

	private void btn_addRest_Click(object sender, RoutedEventArgs e)
	{
		if (!((sender as Button).DataContext is ScheduleTask.ScheduleItemBase item))
		{
			if (_schedules.LastOrDefault() is ScheduleTask.RestScheduleItem restScheduleItem)
			{
				restScheduleItem.RestTime += 30;
			}
			else
			{
				mw.ScheduleTask.AddRest(30);
			}
		}
		else
		{
			int index = _schedules.IndexOf(item);
			_schedules.Insert(index, new ScheduleTask.RestScheduleItem(mw.ScheduleTask, 30));
		}
	}

	private void btn_removeSchedule_Click(object sender, RoutedEventArgs e)
	{
		ScheduleTask.ScheduleItemBase item = (sender as Button).DataContext as ScheduleTask.ScheduleItemBase;
		int num = _schedules.IndexOf(item);
		ScheduleTask.ScheduleItemBase obj = ((num == 0) ? null : _schedules[num - 1]);
		ScheduleTask.ScheduleItemBase scheduleItemBase = ((num == _schedules.Count - 1) ? null : _schedules[num + 1]);
		if (obj is ScheduleTask.RestScheduleItem restScheduleItem && scheduleItemBase is ScheduleTask.RestScheduleItem restScheduleItem2)
		{
			restScheduleItem.RestTime += restScheduleItem2.RestTime;
			_schedules.Remove(restScheduleItem2);
		}
		_schedules.Remove(item);
	}

	private void btn_scheduleUp_Click(object sender, RoutedEventArgs e)
	{
		ScheduleTask.ScheduleItemBase item = (sender as Button).DataContext as ScheduleTask.ScheduleItemBase;
		int num = _schedules.IndexOf(item);
		if (num != 0)
		{
			ScheduleTask.ScheduleItemBase obj = ((num == 0) ? null : _schedules[num - 1]);
			ScheduleTask.ScheduleItemBase scheduleItemBase = ((num == _schedules.Count - 1) ? null : _schedules[num + 1]);
			if (obj is ScheduleTask.RestScheduleItem restScheduleItem && scheduleItemBase is ScheduleTask.RestScheduleItem restScheduleItem2)
			{
				restScheduleItem.RestTime += restScheduleItem2.RestTime;
				_schedules.Remove(restScheduleItem2);
			}
			_schedules.Remove(item);
			_schedules.Insert(Math.Max(num - 1, 0), item);
		}
	}

	private void btn_scheduleDown_Click(object sender, RoutedEventArgs e)
	{
		ScheduleTask.ScheduleItemBase item = (sender as Button).DataContext as ScheduleTask.ScheduleItemBase;
		int num = _schedules.IndexOf(item);
		if (num != _schedules.Count - 1)
		{
			ScheduleTask.ScheduleItemBase obj = ((num == 0) ? null : _schedules[num - 1]);
			ScheduleTask.ScheduleItemBase scheduleItemBase = ((num == _schedules.Count - 1) ? null : _schedules[num + 1]);
			if (obj is ScheduleTask.RestScheduleItem restScheduleItem && scheduleItemBase is ScheduleTask.RestScheduleItem restScheduleItem2)
			{
				restScheduleItem.RestTime += restScheduleItem2.RestTime;
				_schedules.Remove(restScheduleItem2);
			}
			_schedules.Remove(item);
			_schedules.Insert(Math.Min(num + 1, _schedules.Count), item);
		}
	}

	private void btnAddAuto_Click(object sender, RoutedEventArgs e)
	{
		if (nowwork == null || nowworkdisplay == null)
		{
			return;
		}
		switch (nowwork.Type)
		{
		case GraphHelper.Work.WorkType.Work:
		{
			ScheduleTask.Package? packageWork = mw.ScheduleTask.PackageWork;
			if (packageWork == null || !packageWork.IsActive())
			{
				MessageBoxX.Show("工作套餐未激活,请前往日程表签署工作中介套餐".Translate(), "套餐未激活".Translate());
			}
			else if (mw.ScheduleTask.PackageWork.Level < nowworkdisplay.LevelLimit)
			{
				MessageBoxX.Show("工作套餐等级不足({0}/{1}),\n请选择更低等级要求/倍率的工作或前往日程表签署新的工作中介套餐".Translate(mw.ScheduleTask.PackageWork.Level, nowworkdisplay.LevelLimit), "套餐等级不足".Translate());
			}
			else
			{
				mw.ScheduleTask.AddWork(nowwork, (int)wDouble.Value);
			}
			break;
		}
		case GraphHelper.Work.WorkType.Study:
		{
			ScheduleTask.Package? packageStudy = mw.ScheduleTask.PackageStudy;
			if (packageStudy == null || !packageStudy.IsActive())
			{
				MessageBoxX.Show("学习套餐未激活,请前往日程表签署培训机构套餐".Translate(), "套餐未激活".Translate());
			}
			else if (mw.ScheduleTask.PackageStudy.Level < nowworkdisplay.LevelLimit)
			{
				MessageBoxX.Show("学习套餐等级不足({0}/{1}),\n请选择更低等级要求/倍率的学习或前往日程表签署新的培训机构套餐".Translate(mw.ScheduleTask.PackageStudy.Level, nowworkdisplay.LevelLimit), "套餐等级不足".Translate());
			}
			else
			{
				mw.ScheduleTask.AddStudy(nowwork, (int)wDouble.Value);
			}
			break;
		}
		case GraphHelper.Work.WorkType.Play:
			if (mw.Core.Save.Level < 15)
			{
				MessageBoxX.Show("等级不足15级,无法使用日程表".Translate(), "等级不足".Translate());
			}
			else
			{
				mw.ScheduleTask.AddPlay(nowwork, (int)wDouble.Value);
			}
			break;
		}
	}

	private void combTaskType_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (AllowChange && combTaskType.SelectedItem is ScheduleTask.PackageFull packageFull)
		{
			nowselefull = packageFull;
			nowselefullDisplay();
		}
	}

	private void nowselefullDisplay()
	{
		if (nowselefull != null)
		{
			if (nowselefull.WorkType == GraphHelper.Work.WorkType.Work)
			{
				rCommissions.Text = nowselefull.Commissions.ToString("p0");
			}
			else
			{
				rCommissions.Text = (1.0 - nowselefull.Commissions).ToString("p0");
			}
			int num = (int)sliderTaskLevel.Value;
			rLevelNeed.Text = ((int)(sliderTaskLevel.Value / nowselefull.LevelInNeed)).ToString();
			rDuration.Text = nowselefull.Duration.ToString();
			rpPrice.Text = ((double)(200 * num - 100) * nowselefull.Price).ToString("N0");
			rDescribe.Text = nowselefull.DescribeTrans;
		}
	}

	private void sliderTaskLevel_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
	{
		if (AllowChange)
		{
			nowselefullDisplay();
		}
	}

	private void rpnAutoRenew_Checked(object sender, RoutedEventArgs e)
	{
		if (!AllowChange || pack == null)
		{
			return;
		}
		pack.AutoRenew = rpnAutoRenew.IsChecked == true;
		if (mw.ScheduleTask.AutoRenew())
		{
			rpnEndDate.Text = pack.EndTime.ToString("MM/dd");
			double totalHours = (pack.EndTime - DateTime.Now).TotalHours;
			if (totalHours <= 0.0)
			{
				rpnEndDay.Text = "0";
			}
			else if (totalHours <= 24.0)
			{
				rpnEndDay.Text = totalHours.ToString("f1");
			}
			else
			{
				rpnEndDay.Text = totalHours.ToString("f0");
			}
		}
	}

	private void cbDIYName_Checked(object sender, RoutedEventArgs e)
	{
		if (AllowChange)
		{
			mw.Set["workmenu"].SetBool("DIY_Enable", cbDIYName.IsChecked == true);
		}
	}
}
