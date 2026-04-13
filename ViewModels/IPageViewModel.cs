namespace Nastiks.ViewModels
{
    public interface IPageViewModel
    {
        string PageTitle { get; }
        void RefreshData();
    }
}
