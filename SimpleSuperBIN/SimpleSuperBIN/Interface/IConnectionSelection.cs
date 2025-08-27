using SimpleSuperBIN.Enum;

namespace SimpleSuperBIN.Interface
{
    public interface IConnectionSelection
    {
        string Name { get; set; }
        ConnectionType PageType { get; }
        IConnectionSelection Duplicate();
    }
}