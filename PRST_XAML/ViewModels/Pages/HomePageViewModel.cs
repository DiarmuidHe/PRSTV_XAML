using PRST_XAML.Abstractions;
using PRST_XAML.Commands;
using PRST_XAML.Infastructure;

namespace PRST_XAML.ViewModels.Pages
{
    public sealed class HomePageViewModel : ViewModelBase
    {
        private readonly INavigationService _nav;

        public RelayCommand GoNewElectionCommand { get; }
        public RelayCommand GoChooseElectionCommand { get; }

        public HomePageViewModel(INavigationService nav)
        {
            _nav = nav;
            GoNewElectionCommand = new RelayCommand(() => _nav.Navigate(AppPage.NewElection));
            GoChooseElectionCommand = new RelayCommand(() => _nav.Navigate(AppPage.ChooseElection));
        }
    }
}
