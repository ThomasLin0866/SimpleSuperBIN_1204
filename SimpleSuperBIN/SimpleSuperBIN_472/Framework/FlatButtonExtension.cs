using System.Windows;
using System.Windows.Media;

namespace SimpleSuperbIN_472.Framework
{
    public class FlatButtonExtension
    {
        #region ButtonCornerRadius

        public static Thickness GetButtonCornerRadius(DependencyObject obj)
        {
            return (Thickness)obj.GetValue(ButtonCornerRadiusProperty);
        }

        public static void SetButtonCornerRadius(DependencyObject obj, Thickness value)
        {
            obj.SetValue(ButtonCornerRadiusProperty, value);
        }

        // Using a DependencyProperty as the backing store for ButtonCornerRadius.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty ButtonCornerRadiusProperty =
            DependencyProperty.RegisterAttached("ButtonCornerRadius", typeof(Thickness), typeof(FlatButtonExtension));

        #endregion

        #region PressedButtonBackgroundColor
        public static SolidColorBrush GetPressedButtonBackgroundColor(DependencyObject obj)
        {
            return (SolidColorBrush)obj.GetValue(PressedButtonBackgroundColorProperty);
        }

        public static void SetPressedButtonBackgroundColor(DependencyObject obj, SolidColorBrush value)
        {
            obj.SetValue(PressedButtonBackgroundColorProperty, value);
        }

        // Using a DependencyProperty as the backing store for PressedButtonBackgroundColor.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty PressedButtonBackgroundColorProperty =
            DependencyProperty.RegisterAttached("PressedButtonBackgroundColor", typeof(SolidColorBrush), typeof(FlatButtonExtension));

        #endregion

        #region PressedButtonBorderBrushColor
        public static SolidColorBrush GetPressedButtonBorderBrushColor(DependencyObject obj)
        {
            return (SolidColorBrush)obj.GetValue(PressedButtonBorderBrushColorProperty);
        }

        public static void SetPressedButtonBorderBrushColor(DependencyObject obj, SolidColorBrush value)
        {
            obj.SetValue(PressedButtonBorderBrushColorProperty, value);
        }

        // Using a DependencyProperty as the backing store for PressedButtonBorderBrushColor.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty PressedButtonBorderBrushColorProperty =
            DependencyProperty.RegisterAttached("PressedButtonBorderBrushColor", typeof(SolidColorBrush), typeof(FlatButtonExtension));

        #endregion 
        
        #region PressedButtonForegroundColor
        public static SolidColorBrush GetPressedButtonForegroundColor(DependencyObject obj)
        {
            return (SolidColorBrush)obj.GetValue(PressedButtonForegroundColorProperty);
        }

        public static void SetPressedButtonForegroundColor(DependencyObject obj, SolidColorBrush value)
        {
            obj.SetValue(PressedButtonForegroundColorProperty, value);
        }

        // Using a DependencyProperty as the backing store for PressedButtonForegroundColor.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty PressedButtonForegroundColorProperty =
            DependencyProperty.RegisterAttached("PressedButtonForegroundColor", typeof(SolidColorBrush), typeof(FlatButtonExtension));

        #endregion

        #region PressedButtonThickness

        public static Thickness GetPressedButtonThickness(DependencyObject obj)
        {
            return (Thickness)obj.GetValue(PressedButtonThicknessProperty);
        }

        public static void SetPressedButtonThickness(DependencyObject obj, Thickness value)
        {
            obj.SetValue(PressedButtonThicknessProperty, value);
        }

        // Using a DependencyProperty as the backing store for PressedButtonThickness.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty PressedButtonThicknessProperty =
            DependencyProperty.RegisterAttached("PressedButtonThickness", typeof(Thickness), typeof(FlatButtonExtension));

        #endregion
    }
}