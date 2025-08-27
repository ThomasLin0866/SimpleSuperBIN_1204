using SimpleSuperBIN_472.Enum;

namespace SimpleSuperBIN_472.Interface
{
    public interface IConnectionSelection
    {
        string Name { get; set; }
        ConnectionEnum PageEnum { get; }
        IConnectionSelection Duplicate();
    }
}