using System.Windows;
using System.Windows.Media;

namespace SimpleSuperBIN_472.Framework
{
    public class RoundFlatButttonExtension
    {
        #region PressedDataTemplate
        public static DataTemplate GetPressedDataTemplate(DependencyObject obj)
        {
            return (DataTemplate)obj.GetValue(PressedDataTemplateProperty);
        }

        public static void SetPressedDataTemplate(DependencyObject obj, DataTemplate value)
        {
            obj.SetValue(PressedDataTemplateProperty, value);
        }

        // Using a DependencyProperty as the backing store for PressedDataTemplate.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty PressedDataTemplateProperty =
            DependencyProperty.RegisterAttached("PressedDataTemplate", typeof(DataTemplate), typeof(RoundFlatButttonExtension));
        #endregion

        #region DisableDataTemplate
        public static DataTemplate GetDisableDataTemplate(DependencyObject obj)
        {
            return (DataTemplate)obj.GetValue(DisableDataTemplateProperty);
        }

        public static void SetDisableDataTemplate(DependencyObject obj, DataTemplate value)
        {
            obj.SetValue(DisableDataTemplateProperty, value);
        }

        // Using a DependencyProperty as the backing store for DisableDataTemplate.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty DisableDataTemplateProperty =
            DependencyProperty.RegisterAttached("DisableDataTemplate", typeof(DataTemplate), typeof(RoundFlatButttonExtension));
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
            DependencyProperty.RegisterAttached("PressedButtonBackgroundColor", typeof(SolidColorBrush), typeof(RoundFlatButttonExtension));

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
            DependencyProperty.RegisterAttached("PressedButtonBorderBrushColor", typeof(SolidColorBrush), typeof(RoundFlatButttonExtension)); 
        #endregion
    }
}