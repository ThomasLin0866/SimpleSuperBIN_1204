using SimpleSuperBIN_DLL.Enum;

namespace SimpleSuperBIN_DLL.Interface
{
    public interface IPageSelection
    {
        string Name { get; }
        PageEnum PageType { get; }
        EngSubPageEnum EngSubPageType { get; }

        IPageSelection Duplicate();
    }
}