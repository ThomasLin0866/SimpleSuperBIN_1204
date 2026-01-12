using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace SimpleSuperbIN_DLL.Enum
{
    public enum PageEnum
    {
        User,
        Recipe,
        Home,
        Engineer,
        Canvas,
        Manual,
        Analysis,
        Log,
        Errors,
        Status,
        Process,
        DataBase,
        Exit,
        Digital_IO_Board,
        Total = 14
    }

    public class PageToBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value != null && value.ToString() == parameter.ToString();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if ((bool)value)
                return System.Enum.Parse(typeof(PageEnum), parameter.ToString());
            return Binding.DoNothing;
        }
    }

    public enum EngSubPageEnum
    {
        MotionController,
        Vision,
        Laser,
        PointSensor,
        PowerMeter,
        EFEM,
        Canvas,
        DIO,
        Mappting2D,
        LCIGalvo,
        System,
        SuperbCON2,
        BeamView,
        EnergyMax,
        Total = 14
    }

    public class EngSubPageToBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value != null && value.ToString() == parameter.ToString();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if ((bool)value)
                return System.Enum.Parse(typeof(EngSubPageEnum), parameter.ToString());
            return Binding.DoNothing;
        }
    }

    public class EngSubPageToToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool isMatch = value != null && value.ToString() == parameter.ToString();
            return isMatch ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public enum EngStageSubPageEnum
    {
        Add,
        Delete,
        GO,
        Renew,
        Save,
        Set,
        Total = 6
    }

    public class EngStageSubPageToBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value != null && value.ToString() == parameter.ToString();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if ((bool)value)
                return System.Enum.Parse(typeof(EngStageSubPageEnum), parameter.ToString());
            return Binding.DoNothing;
        }
    }
}
