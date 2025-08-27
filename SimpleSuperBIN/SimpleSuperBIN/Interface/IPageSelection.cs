using SimpleSuperBIN.Enum;

namespace SimpleSuperBIN.Interface
{
    public interface IPageSelection
    {
        string Name { get; }
        PageType PageType { get; }
        SubPageType SubPageType { get; }

        IPageSelection Duplicate();
    }
}