using PRST_XAML.Abstractions;
using PRST_XAML.Commands;
using PRST_XAML.Infastructure;

namespace PRST_XAML.ViewModels.Pages
{
    public sealed class CountingPageViewModel : ViewModelBase
    {
        private readonly INavigationService _nav;
        private readonly MainViewModel _core;

        public MainViewModel Core => _core;

        public RelayCommand BackHomeCommand { get; }
        public RelayCommand StartNewElectionCommand { get; }
        public RelayCommand ChooseElectionCommand { get; }
        public RelayCommand BackToHubCommand { get; }
        public RelayCommand AdviceCommand { get; }

        public CountingPageViewModel(INavigationService nav, MainViewModel core)
        {
            _nav = nav;
            _core = core;

            BackHomeCommand = new RelayCommand(() => _nav.Navigate(AppPage.Home));
            StartNewElectionCommand = new RelayCommand(() => _nav.Navigate(AppPage.NewElection));
            ChooseElectionCommand = new RelayCommand(() => _nav.Navigate(AppPage.ChooseElection));

            BackToHubCommand = new RelayCommand(
                () => _nav.Navigate(AppPage.ElectionResumeHub),
                () => _core.HasElectionLoaded);

            AdviceCommand = new RelayCommand(
                () => _nav.Navigate(AppPage.Advice),
                () => _core.CanExecuteNextCount);

            _core.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.HasElectionLoaded)
                    || e.PropertyName == nameof(MainViewModel.CanExecuteNextCount))
                {
                    BackToHubCommand.RaiseCanExecuteChanged();
                    AdviceCommand.RaiseCanExecuteChanged();
                }
            };
        }
    }
}
