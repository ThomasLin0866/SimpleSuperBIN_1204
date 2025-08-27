using System.Windows;
using System.Windows.Media;

namespace SimpleSuperBIN.Framework
{
    public class RadioButtonWithoutBulletExtension
    {
        #region RadioButtonCornerRadius
        public static CornerRadius GetRadioButtonCornerRadius(DependencyObject obj)
        {
            return (CornerRadius)obj.GetValue(RadioButtonCornerRadiusProperty);
        }

        public static void SetRadioButtonCornerRadius(DependencyObject obj, CornerRadius value)
        {
            obj.SetValue(RadioButtonCornerRadiusProperty, value);
        }

        // Using a DependencyProperty as the backing store for RadioButtonCornerRadius.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty RadioButtonCornerRadiusProperty =
            DependencyProperty.RegisterAttached("RadioButtonCornerRadius", typeof(CornerRadius), typeof(RadioButtonWithoutBulletExtension), new PropertyMetadata(new CornerRadius(5)));
        #endregion

        #region SelectedRadioButtonBackgroundColor

        public static SolidColorBrush GetSelectedRadioButtonBackgroundColor(DependencyObject obj)
        {
            return (SolidColorBrush)obj.GetValue(SelectedRadioButtonBackgroundColorProperty);
        }

        public static void SetSelectedRadioButtonBackgroundColor(DependencyObject obj, SolidColorBrush value)
        {
            obj.SetValue(SelectedRadioButtonBackgroundColorProperty, value);
        }

        // Using a DependencyProperty as the backing store for SelectedRadioButtonBackgroundColor.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty SelectedRadioButtonBackgroundColorProperty =
            DependencyProperty.RegisterAttached("SelectedRadioButtonBackgroundColor", typeof(SolidColorBrush), typeof(RadioButtonWithoutBulletExtension), new PropertyMetadata(new SolidColorBrush(Colors.BurlyWood)));


        #endregion

        #region SelectedRadioButtonBorderBrushColor

        public static SolidColorBrush GetSelectedRadioButtonBorderBrushColor(DependencyObject obj)
        {
            return (SolidColorBrush)obj.GetValue(SelectedRadioButtonBorderBrushColorProperty);
        }

        public static void SetSelectedRadioButtonBorderBrushColor(DependencyObject obj, SolidColorBrush value)
        {
            obj.SetValue(SelectedRadioButtonBorderBrushColorProperty, value);
        }

        // Using a DependencyProperty as the backing store for SelectedRadioButtonBorderBrushColor.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty SelectedRadioButtonBorderBrushColorProperty =
            DependencyProperty.RegisterAttached("SelectedRadioButtonBorderBrushColor", typeof(SolidColorBrush), typeof(RadioButtonWithoutBulletExtension), new PropertyMetadata(new SolidColorBrush(Colors.Brown)));

        #endregion
    }

    public class RadioButtonImageExtension
    {
        #region OffImageSource
        public static ImageSource GetOffImageSource(DependencyObject obj)
        {
            return (ImageSource)obj.GetValue(OffImageSourceProperty);
        }

        public static void SetOffImageSource(DependencyObject obj, ImageSource value)
        {
            obj.SetValue(OffImageSourceProperty, value);
        }

        public static readonly DependencyProperty OffImageSourceProperty =
            DependencyProperty.RegisterAttached("OffImageSource", typeof(ImageSource), typeof(RadioButtonImageExtension), new PropertyMetadata(null));
        #endregion

        #region OnImageSource
        public static ImageSource GetOnImageSource(DependencyObject obj)
        {
            return (ImageSource)obj.GetValue(OnImageSourceProperty);
        }

        public static void SetOnImageSource(DependencyObject obj, ImageSource value)
        {
            obj.SetValue(OnImageSourceProperty, value);
        }

        public static readonly DependencyProperty OnImageSourceProperty =
            DependencyProperty.RegisterAttached("OnImageSource", typeof(ImageSource), typeof(RadioButtonImageExtension), new PropertyMetadata(null));
        #endregion

        #region DisableImageSource
        public static ImageSource GetDisabledImageSource(DependencyObject obj)
        {
            return (ImageSource)obj.GetValue(DisabledImageSourceProperty);
        }
        public static void SetDisabledImageSource(DependencyObject obj, ImageSource value)
        {
            obj.SetValue(DisabledImageSourceProperty, value);
        }
        public static readonly DependencyProperty DisabledImageSourceProperty =
            DependencyProperty.RegisterAttached("DisabledImageSource", typeof(ImageSource), typeof(RadioButtonImageExtension), new PropertyMetadata(null));
        #endregion
    }
}