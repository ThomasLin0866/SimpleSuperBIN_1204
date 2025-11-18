using System.Windows;
using System.Windows.Media;

namespace SimpleSuperbIN_472.Framework
{
    public class ButtonImageExtension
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
            DependencyProperty.RegisterAttached("OffImageSource", typeof(ImageSource), typeof(ButtonImageExtension), new PropertyMetadata(null));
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
            DependencyProperty.RegisterAttached("OnImageSource", typeof(ImageSource), typeof(ButtonImageExtension), new PropertyMetadata(null));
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
            DependencyProperty.RegisterAttached("DisabledImageSource", typeof(ImageSource), typeof(ButtonImageExtension), new PropertyMetadata(null));
        #endregion
    }
}
