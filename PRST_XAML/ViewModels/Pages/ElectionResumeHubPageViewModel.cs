using Microsoft.EntityFrameworkCore;
using PRST_XAML.Commands;
using PRST_XAML.Infastructure;
using PRSTV_ConsoleApp.Data;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace PRST_XAML.ViewModels.Pages
{
    /// <summary>
    /// Hub page shown when an election already has a count in progress.
    /// This is a themed adaptation of the Solution-master "CountMenu" concept.
    /// </summary>
    public sealed class ElectionResumeHubPageViewModel : ViewModelBase
    {
        private readonly INavigationService _nav;
        private readonly MainViewModel _core;

        public MainViewModel Core => _core;

        public RelayCommand BackCommand { get; }
        public AsyncCommand RefreshCommand { get; }
        public RelayCommand ContinueElectionCommand { get; }
        public RelayCommand CountResultCommand { get; }
        public RelayCommand StateOfPollCommand { get; }
        public AsyncCommand EnquireByCountCommand { get; }
        public AsyncCommand EraseElectionDataCommand { get; }

        public ObservableCollection<int> AvailableCounts { get; } = new();

        public ObservableCollection<string> EnquiryTypes { get; } = new()
        {
            "State Of The Poll",
            "Count Result"
        };

        private int? _selectedCount;
        public int? SelectedCount
        {
            get => _selectedCount;
            set
            {
                if (Set(ref _selectedCount, value))
                    EnquireByCountCommand.RaiseCanExecuteChanged();
            }
        }

        private string _selectedEnquiryType = "State Of The Poll";
        public string SelectedEnquiryType
        {
            get => _selectedEnquiryType;
            set => Set(ref _selectedEnquiryType, value);
        }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            private set => Set(ref _isLoading, value);
        }

        public bool CanContinue => _core.HasElectionLoaded && !_core.IsElectionFinished;

        public ElectionResumeHubPageViewModel(INavigationService nav, MainViewModel core)
        {
            _nav = nav;
            _core = core;

            BackCommand = new RelayCommand(() => _nav.Navigate(AppPage.ChooseElection));
            RefreshCommand = new AsyncCommand(LoadAsync);
            ContinueElectionCommand = new RelayCommand(() => _nav.Navigate(AppPage.Counting), () => CanContinue);
            CountResultCommand = new RelayCommand(() => _nav.Navigate(AppPage.CountResultReport));
            StateOfPollCommand = new RelayCommand(() => _nav.Navigate(AppPage.StateOfPollReport));
            EnquireByCountCommand = new AsyncCommand(EnquireByCountAsync, () => SelectedCount.HasValue);
            EraseElectionDataCommand = new AsyncCommand(EraseElectionDataAsync, () => _core.SelectedElectionId.HasValue);

            _ = LoadAsync();
        }

        public async Task LoadAsync()
        {
            try
            {
                IsLoading = true;
                AvailableCounts.Clear();

                if (!_core.SelectedElectionId.HasValue)
                    return;

                var electionId = _core.SelectedElectionId.Value;
                using var db = new CountContext();

                var counts = await db.Candidates.AsNoTracking()
                    .Where(c => c.ElectionId == electionId)
                    .Select(c => c.CountNumber)
                    .Distinct()
                    .OrderByDescending(n => n)
                    .ToListAsync();

                foreach (var c in counts)
                    AvailableCounts.Add(c);

                SelectedCount = AvailableCounts.FirstOrDefault();
            }
            finally
            {
                IsLoading = false;
                RaisePropertyChanged(nameof(CanContinue));
                ContinueElectionCommand.RaiseCanExecuteChanged();
                EraseElectionDataCommand.RaiseCanExecuteChanged();
            }
        }

        private async Task EraseElectionDataAsync()
        {
            if (!_core.SelectedElectionId.HasValue)
                return;

            var electionId = _core.SelectedElectionId.Value;

            var result = MessageBox.Show(
                $"This will permanently erase all count data for election {electionId}.\n\nThis cannot be undone. Continue?",
                "Erase count data",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            await using var db = new CountContext();
            await using var tx = await db.Database.BeginTransactionAsync();

            // 1) Reset election counters (server-side, no entity load)
            var updated = await db.Elections
                .Where(e => e.ElectionId == electionId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(e => e.SeatsFilled, 0)
                    .SetProperty(e => e.CurrentCount, 1));

            if (updated == 0)
            {
                await tx.RollbackAsync();
                return; // election doesn't exist
            }

            // 2) Delete large sets in SQL (fast, no tracking, no materialization)
            await db.Candidates
                .Where(c => c.ElectionId == electionId)
                .ExecuteDeleteAsync();

            await db.BallotCurrentStates
                .Where(b => b.ElectionId == electionId)
                .ExecuteDeleteAsync();

            await tx.CommitAsync();

            _core.ResetCurrentElection();
            _nav.Navigate(AppPage.ChooseElection);
        }

        private async Task EnquireByCountAsync()
        {
            if (!SelectedCount.HasValue)
                return;

            _core.ReportCountNumber = SelectedCount.Value;

            // For now we only route to the two existing report pages.
            // (Surplus distribution report can be added later if it exists in the codebase.)
            if (SelectedEnquiryType == "Count Result")
            {
                _nav.Navigate(AppPage.CountResultReport);
            }
            else
            {
                _nav.Navigate(AppPage.StateOfPollReport);
            }

            await Task.CompletedTask;
        }
    }
}
