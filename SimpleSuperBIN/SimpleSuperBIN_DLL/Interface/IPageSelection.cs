using SimpleSuperbIN_DLL.Enum;

namespace SimpleSuperbIN_DLL.Interface
{
    public interface IPageSelection
    {
        string Name { get; }
        PageEnum PageType { get; }
        EngSubPageEnum EngSubPageType { get; }

        IPageSelection Duplicate();
    }
}