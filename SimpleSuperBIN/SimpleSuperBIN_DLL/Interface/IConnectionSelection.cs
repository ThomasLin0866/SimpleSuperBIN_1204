using SimpleSuperbIN_DLL.Enum;

namespace SimpleSuperbIN_DLL.Interface
{
    public interface IConnectionSelection
    {
        string Name { get; set; }
        ConnectionEnum PageEnum { get; }
        IConnectionSelection Duplicate();
    }
}