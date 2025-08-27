using SimpleSuperBIN.Enum;

namespace SimpleSuperBIN.Interface
{
    public interface IACSCOM
    {
        string Name { get; set; }
        ACSDeviceType DeviceType { get; }
        IACSCOM Duplicate();
    }
}
