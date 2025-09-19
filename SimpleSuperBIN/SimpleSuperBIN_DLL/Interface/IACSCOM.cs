using SimpleSuperBIN_DLL.Enum;

namespace SimpleSuperBIN_DLL.Interface
{
    public interface IACSCOM
    {
        string Name { get; set; }
        ACSDeviceEnum DeviceEnum { get; }
        IACSCOM Duplicate();
    }
}
