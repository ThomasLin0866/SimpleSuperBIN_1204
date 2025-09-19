using SimpleSuperBIN_DLL.Enum;

namespace SimpleSuperBIN_DLL.Interface
{
    public interface IConnectionSelection
    {
        string Name { get; set; }
        ConnectionEnum PageEnum { get; }
        IConnectionSelection Duplicate();
    }
}