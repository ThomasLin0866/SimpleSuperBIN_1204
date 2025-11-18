using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SimpleSuperbIN_472.Framework
{
    public class AlertTowerControl : Control
    {
        #region CheckedBackgroundColor

        public static SolidColorBrush GetCheckedBackgroundColor(DependencyObject obj)
        {
            return (SolidColorBrush)obj.GetValue(CheckedBackgroundColorColorProperty);
        }

        public static void SetCheckedBackgroundColorColor(DependencyObject obj, SolidColorBrush value)
        {
            obj.SetValue(CheckedBackgroundColorColorProperty, value);
        }

        // Using a DependencyProperty as the backing store for PressedButtonBackgroundColor.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty CheckedBackgroundColorColorProperty =
            DependencyProperty.RegisterAttached("CheckedBackgroundColorColor", typeof(SolidColorBrush), typeof(AlertTowerControl));

        #endregion

        #region UnCheckedBackgroundColor

        public static SolidColorBrush GetUnCheckedBackgroundColor(DependencyObject obj)
        {
            return (SolidColorBrush)obj.GetValue(UnCheckedBackgroundColorColorProperty);
        }

        public static void SetUnCheckedBackgroundColorColor(DependencyObject obj, SolidColorBrush value)
        {
            obj.SetValue(UnCheckedBackgroundColorColorProperty, value);
        }

        // Using a DependencyProperty as the backing store for PressedButtonBackgroundColor.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty UnCheckedBackgroundColorColorProperty =
            DependencyProperty.RegisterAttached("UnCheckedBackgroundColorColor", typeof(SolidColorBrush), typeof(AlertTowerControl));

        #endregion
    }
}
