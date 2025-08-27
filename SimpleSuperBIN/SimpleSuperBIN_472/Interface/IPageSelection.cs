using SimpleSuperBIN_472.Enum;

namespace SimpleSuperBIN_472.Interface
{
    public interface IPageSelection
    {
        string Name { get; }
        PageEnum PageType { get; }
        EngSubPageEnum EngSubPageType { get; }

        IPageSelection Duplicate();
    }
}