using PRST_XAML.Abstractions;
using PRST_XAML.Commands;
using PRST_XAML.Infastructure;
using System.Threading.Tasks;

namespace PRST_XAML.ViewModels.Pages
{
    public sealed class NewElectionPageViewModel : ViewModelBase
    {
        private readonly INavigationService _nav;
        private readonly MainViewModel _core;

        public MainViewModel Core => _core;

        public RelayCommand BackCommand { get; }
        public AsyncCommand StartAndContinueCommand { get; }

        public NewElectionPageViewModel(INavigationService nav, MainViewModel core)
        {
            _nav = nav;
            _core = core;

            BackCommand = new RelayCommand(() => _nav.Navigate(AppPage.Home));
            StartAndContinueCommand = new AsyncCommand(StartAndContinueAsync, () => _core.StartNewElectionCommand.CanExecute(null));

            // Keep button enabled state in sync with seat validation
            _core.StartNewElectionCommand.CanExecuteChanged += (_, __) => StartAndContinueCommand.RaiseCanExecuteChanged();
        }

        private async Task StartAndContinueAsync()
        {
            // Reuse existing logic
            await _core.StartNewElectionCommand.ExecuteAsync();

            // Creating an election should not auto-start counting.
            _nav.Navigate(AppPage.Home);
        }
    }
}
