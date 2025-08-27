using SimpleSuperBIN_472.Enum;

namespace SimpleSuperBIN_472.Interface
{
    public interface IACSCOM
    {
        string Name { get; set; }
        ACSDeviceEnum DeviceEnum { get; }
        IACSCOM Duplicate();
    }
}
