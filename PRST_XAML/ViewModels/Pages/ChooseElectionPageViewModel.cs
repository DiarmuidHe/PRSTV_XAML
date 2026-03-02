using PRST_XAML.Abstractions;
using PRST_XAML.Commands;
using PRST_XAML.Infastructure;
using PRST_XAML.ViewModels;
using System.Threading.Tasks;

namespace PRST_XAML.ViewModels.Pages
{
    public sealed class ChooseElectionPageViewModel : ViewModelBase
    {
        private readonly INavigationService _nav;
        private readonly MainViewModel _core;

        public MainViewModel Core => _core;

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            private set => Set(ref _isLoading, value);
        }

        public RelayCommand BackCommand { get; }
        public AsyncCommand RefreshCommand { get; }
        public AsyncCommand SelectAndContinueCommand { get; }

        public ChooseElectionPageViewModel(INavigationService nav, MainViewModel core)
        {
            _nav = nav;
            _core = core;

            BackCommand = new RelayCommand(() => _nav.Navigate(AppPage.Home));
            RefreshCommand = new AsyncCommand(LoadAsync);
            SelectAndContinueCommand = new AsyncCommand(SelectAndContinueAsync, () => _core.SelectedUnfinishedElection is not null);

            _core.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.SelectedUnfinishedElection))
                    SelectAndContinueCommand.RaiseCanExecuteChanged();
            };

            // Initial load
            _ = LoadAsync();
        }

        private async Task LoadAsync()
        {
            try
            {
                IsLoading = true;
                await _core.LoadUnfinishedElectionsCommand.ExecuteAsync();
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task SelectAndContinueAsync()
        {
            if (_core.SelectedUnfinishedElection is null)
                return;

            // Solution-master flow port:
            // 1) If a count has started (resumable), go to a resume hub.
            // 2) If not started, require a doubtful-ballot review before starting.
            var electionId = _core.SelectedUnfinishedElection.ElectionId;
            _core.SelectedElectionId = electionId;

            // Determine if the count has started (i.e. Elections row exists)
            var countExists = await _core.DoesCountExistAsync(electionId);
            if (countExists)
            {
                // Load the election state so the hub can display current state and continue.
                var ok = await _core.ResumeElectionByIdAsync(electionId);
                if (ok)
                    _nav.Navigate(AppPage.ElectionResumeHub);
                return;
            }
            else
            {
                _nav.Navigate(AppPage.PreCountBallotReview);
                return;
            }

                // Count not started yet: check if any doubtful ballots exist.
            //    var doubtfulCount = await _core.GetDoubtfulBallotCountAsync(electionId);
            //if (doubtfulCount > 0)
            //{

            //}

            //// No doubtful ballots: start count directly using the existing counting pipeline.
            //var started = await _core.StartElectionForElectionIdAsync(electionId);
            //if (started)
            //    _nav.Navigate(AppPage.ElectionResumeHub);
        }
    }
}
