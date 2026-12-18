using System.Windows;
using System.Windows.Controls;

namespace VPet_Simulator.Windows;

internal class ScheduleItemTemplateSelector : DataTemplateSelector
{
	public override DataTemplate? SelectTemplate(object item, DependencyObject container)
	{
		return (container as FrameworkElement)?.FindResource(item.GetType().Name) as DataTemplate;
	}
}
