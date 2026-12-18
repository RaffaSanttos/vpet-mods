using System;
using System.Windows;
using System.Windows.Controls.Primitives;

namespace VPet_Simulator.Windows;

public class AutoUniformGrid : UniformGrid
{
	public static readonly DependencyProperty ItemsMinWidthProperty = DependencyProperty.Register("ItemsMinWidth", typeof(double), typeof(AutoUniformGrid), new PropertyMetadata(double.NaN));

	public static readonly DependencyProperty ItemsMinHeightProperty = DependencyProperty.Register("ItemsMinHeight", typeof(double), typeof(AutoUniformGrid), new PropertyMetadata(double.NaN));

	public static readonly RoutedEvent ChangedEvent = EventManager.RegisterRoutedEvent("Changed", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(AutoUniformGrid));

	public double ItemsMinWidth
	{
		get
		{
			return (double)GetValue(ItemsMinWidthProperty);
		}
		set
		{
			SetValue(ItemsMinWidthProperty, value);
		}
	}

	public double ItemsMinHeight
	{
		get
		{
			return (double)GetValue(ItemsMinHeightProperty);
		}
		set
		{
			SetValue(ItemsMinHeightProperty, value);
		}
	}

	public event RoutedEventHandler Changed
	{
		add
		{
			AddHandler(ChangedEvent, value);
		}
		remove
		{
			RemoveHandler(ChangedEvent, value);
		}
	}

	protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
	{
		base.OnRenderSizeChanged(sizeInfo);
		bool flag = false;
		if (!double.IsNaN(ItemsMinWidth))
		{
			int num = (int)Math.Floor(sizeInfo.NewSize.Width / ItemsMinWidth);
			if (Columns != num)
			{
				flag = true;
			}
			SetCurrentValue(UniformGrid.ColumnsProperty, num);
		}
		if (!double.IsNaN(ItemsMinHeight))
		{
			int num2 = (int)Math.Floor(sizeInfo.NewSize.Height / ItemsMinHeight);
			if (Rows != num2)
			{
				flag = true;
			}
			SetCurrentValue(UniformGrid.RowsProperty, num2);
		}
		if (flag)
		{
			RaiseEvent(new RoutedEventArgs(ChangedEvent));
		}
	}
}
