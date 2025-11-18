using System.Windows;

namespace SimpleSuperbIN_472.Framework
{
    public class TextBoxTemplateBaseExtension
    {
        #region TextBoxBorderBrushThickness
        public static Thickness GetTextBoxBorderBrushThickness(DependencyObject obj)
        {
            return (Thickness)obj.GetValue(TextBoxBorderBrushThicknessProperty);
        }

        public static void SetTextBoxBorderBrushThickness(DependencyObject obj, Thickness value)
        {
            obj.SetValue(TextBoxBorderBrushThicknessProperty, value);
        }

        // Using a DependencyProperty as the backing store for TextBoxBorderBrushThickness.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty TextBoxBorderBrushThicknessProperty =
            DependencyProperty.RegisterAttached("TextBoxBorderBrushThickness", typeof(Thickness), typeof(TextBoxTemplateBaseExtension), new PropertyMetadata(new Thickness(1)));
        #endregion
    }
}