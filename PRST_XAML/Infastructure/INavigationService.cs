namespace PRST_XAML.Infastructure
{
    public interface INavigationService
    {
        void Navigate(AppPage page);
        bool CanGoBack { get; }
        void GoBack();
    }
}
