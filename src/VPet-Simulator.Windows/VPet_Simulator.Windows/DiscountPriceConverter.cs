using System;
using System.Globalization;
using System.Windows.Data;

namespace VPet_Simulator.Windows;

public class DiscountPriceConverter : IMultiValueConverter
{
	public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
	{
		double num = (double)values[0];
		int num2 = (int)values[1];
		return "¥ " + (num * ((double)num2 / 100.0)).ToString("0.0");
	}

	public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
	{
		throw new NotImplementedException();
	}
}
