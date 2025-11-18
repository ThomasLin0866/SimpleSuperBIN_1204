using SimpleSuperbIN_DLL.Enum;

namespace SimpleSuperbIN_DLL.Interface
{
    public interface IACSCOM
    {
        string Name { get; set; }
        ACSDeviceEnum DeviceEnum { get; }
        IACSCOM Duplicate();
    }
}
