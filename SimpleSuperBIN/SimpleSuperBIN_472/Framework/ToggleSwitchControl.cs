using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace SimpleSuperbIN_472.Framework
{
    [TemplatePart(Name = "PART_Back", Type = typeof(Rectangle))]
    [TemplatePart(Name = "PART_Dot", Type = typeof(Ellipse))]
    public class ToggleSwitchControl : Control
    {
        #region Fields
        private Rectangle _backRectangle;
        private Ellipse _dot;
        private Thickness LeftSide = new Thickness(-39, 0, 0, 0);
        private Thickness RightSide = new Thickness(0, 0, -39, 0); 
        #endregion

        static ToggleSwitchControl()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(ToggleSwitchControl), new FrameworkPropertyMetadata(typeof(ToggleSwitchControl)));
        }

        public override void OnApplyTemplate()
        {
            _backRectangle = GetTemplateChild("PART_Back") as Rectangle;
            _dot = GetTemplateChild("PART_Dot") as Ellipse;

            if (_dot != null)
                _dot.MouseLeftButtonDown += DotOnMouseLeftButtonDown;

            if (_backRectangle != null)
                _backRectangle.MouseLeftButtonDown += BackRectangleOnMouseLeftButtonDown;

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        #region EventHandlers
        private void BackRectangleOnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (IsChecked)
            {
                IsChecked = !IsChecked;
                IsCheckCommand?.Execute(false);
            }
            else
            {
                IsChecked = !IsChecked;
                IsCheckCommand?.Execute(true);
            }
        }

        private void DotOnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (IsChecked)
            {
                IsChecked = !IsChecked;
                IsCheckCommand?.Execute(false);
            }
            else
            {
                IsChecked = !IsChecked;
                IsCheckCommand?.Execute(true);
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            Loaded -= OnLoaded;
            if (_dot != null)
                _dot.MouseLeftButtonDown -= DotOnMouseLeftButtonDown;

            if (_backRectangle != null)
                _backRectangle.MouseLeftButtonDown -= BackRectangleOnMouseLeftButtonDown;

            Unloaded -= OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_backRectangle != null)
                _backRectangle.Fill = OffBackgroundColor;

            if (_dot != null)
                _dot.Margin = LeftSide;

            IsChecked = false;
        } 
        #endregion

        #region DependencyProperty
        #region OffBackgroundColor
        public SolidColorBrush OffBackgroundColor
        {
            get { return (SolidColorBrush)GetValue(OffBackgroundColorProperty); }
            set { SetValue(OffBackgroundColorProperty, value); }
        }

        // Using a DependencyProperty as the backing store for OffBackgroundColor.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty OffBackgroundColorProperty =
            DependencyProperty.Register("OffBackgroundColor", typeof(SolidColorBrush), typeof(ToggleSwitchControl), new PropertyMetadata(new SolidColorBrush(Color.FromRgb(160, 160, 160))));
        #endregion

        #region OnBackgroundColor
        public SolidColorBrush OnBackgroundColor
        {
            get { return (SolidColorBrush)GetValue(OnBackgroundColorProperty); }
            set { SetValue(OnBackgroundColorProperty, value); }
        }

        // Using a DependencyProperty as the backing store for OnBackgroundColor.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty OnBackgroundColorProperty =
            DependencyProperty.Register("OnBackgroundColor", typeof(SolidColorBrush), typeof(ToggleSwitchControl), new PropertyMetadata(new SolidColorBrush(Color.FromRgb(130, 190, 125))));
        #endregion

        #region IsChecked
        public bool IsChecked
        {
            get { return (bool)GetValue(IsCheckedProperty); }
            set { SetValue(IsCheckedProperty, value); }
        }

        // Using a DependencyProperty as the backing store for IsChecked.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty IsCheckedProperty =
            DependencyProperty.Register("IsChecked", typeof(bool), typeof(ToggleSwitchControl), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, PropertyChangedCallback));

        private static void PropertyChangedCallback(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (!(d is ToggleSwitchControl) || !(e.NewValue is bool))
                return;

            var switchControl = d as ToggleSwitchControl;

            if ((bool)e.NewValue)
            {
                switchControl._backRectangle.Fill = switchControl.OnBackgroundColor;
                switchControl._dot.Margin = switchControl.RightSide;
            }
            else
            {
                switchControl._backRectangle.Fill = switchControl.OffBackgroundColor;
                switchControl._dot.Margin = switchControl.LeftSide;
            }
        }
        #endregion

        #region IsCheckCommand
        public ICommand IsCheckCommand
        {
            get { return (ICommand)GetValue(IsCheckCommandProperty); }
            set { SetValue(IsCheckCommandProperty, value); }
        }

        // Using a DependencyProperty as the backing store for IsCheckCommand.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty IsCheckCommandProperty =
            DependencyProperty.Register("IsCheckCommand", typeof(ICommand), typeof(ToggleSwitchControl));
        #endregion 
        #endregion
    }
}
