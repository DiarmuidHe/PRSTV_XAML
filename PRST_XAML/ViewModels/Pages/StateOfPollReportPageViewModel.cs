using Microsoft.EntityFrameworkCore;
using PRST_XAML.Commands;
using PRST_XAML.Infastructure;
using PRST_XAML.ViewModels;
using PRSTV_ConsoleApp.Data;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace PRST_XAML.ViewModels.Pages
{
    public sealed class StateOfPollReportPageViewModel : ViewModelBase
    {
        private readonly INavigationService _nav;
        private readonly MainViewModel _core;

        public ObservableCollection<CandidateRowVm> Rows { get; } = new();

        public RelayCommand BackCommand { get; }
        public AsyncCommand RefreshCommand { get; }

        private string _title = "State Of The Poll";
        public string Title
        {
            get => _title;
            private set => Set(ref _title, value);
        }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            private set => Set(ref _isLoading, value);
        }

        public StateOfPollReportPageViewModel(INavigationService nav, MainViewModel core)
        {
            _nav = nav;
            _core = core;
            BackCommand = new RelayCommand(() => _nav.Navigate(AppPage.ElectionResumeHub));
            RefreshCommand = new AsyncCommand(LoadAsync);
            _ = LoadAsync();
        }

        public async Task LoadAsync()
        {
            if (!_core.SelectedElectionId.HasValue)
                return;

            try
            {
                IsLoading = true;
                Rows.Clear();

                var electionId = _core.SelectedElectionId.Value;
                var countNumber = _core.ReportCountNumber ?? _core.SelectedUnfinishedElection?.CurrentCount ?? 0;
                if (countNumber <= 0 && _core.HasElectionLoaded)
                    countNumber = int.Parse(_core.CurrentCountText);

                Title = $"State Of The Poll (Election {electionId}, Count {countNumber})";

                using var db = new CountContext();

                var election = await db.Elections.AsNoTracking()
                    .FirstOrDefaultAsync(e => e.ElectionId == electionId);

                var quota = election?.Quota ?? 0;

                var candidates = await db.Candidates.AsNoTracking()
                    .Where(c => c.ElectionId == electionId && c.CountNumber == countNumber)
                    .OrderByDescending(c => c.TotalVotes)
                    .ToListAsync();

                foreach (var c in candidates)
                {
                    Rows.Add(new CandidateRowVm(
                        name: c.Name,              // if your column is called differently, change here
                        totalVotes: c.TotalVotes,
                        status: c.Status,
                        surplus: c.Surplus,
                        ballotsTransferredAmount: null,  // report rows don't have this value
                        quota: quota));
                }
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}
