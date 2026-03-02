using Microsoft.EntityFrameworkCore;
using PRST_XAML.Commands;
using PRST_XAML.Infastructure;
using PRST_XAML.ViewModels;
using PRSTV_ConsoleApp.Data;
using PRSTV_ConsoleApp.LocalDB;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace PRST_XAML.ViewModels.Pages
{
    public sealed class CountResultReportPageViewModel : ViewModelBase
    {
        private readonly INavigationService _nav;
        private readonly MainViewModel _core;

        public ObservableCollection<CandidateRowVm> ElectedCandidates { get; } = new();

        public RelayCommand BackCommand { get; }
        public AsyncCommand RefreshCommand { get; }

        private string _headline = "Count Result";
        public string Headline
        {
            get => _headline;
            private set => Set(ref _headline, value);
        }

        private string _details = "";
        public string Details
        {
            get => _details;
            private set => Set(ref _details, value);
        }

        public CountResultReportPageViewModel(INavigationService nav, MainViewModel core)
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

            ElectedCandidates.Clear();
            var electionId = _core.SelectedElectionId.Value;

            using var db = new CountContext();
            var election = await db.Elections.AsNoTracking().FirstOrDefaultAsync(e => e.ElectionId == electionId);
            if (election is null)
            {
                Headline = "Count Result";
                Details = "Election not found.";
                return;
            }

            var countNumber = _core.ReportCountNumber ?? election.CurrentCount;
            Headline = $"Count Result (Election {electionId}, Count {countNumber})";
            Details = $"Quota {election.Quota} | Seats filled {election.SeatsFilled}/{election.Seats}";

            var elected = await db.Candidates.AsNoTracking()
                .Where(c => c.ElectionId == electionId && c.CountNumber == countNumber && c.Status == (int)CandidateStatus.Elected)
                .OrderByDescending(c => c.TotalVotes)
                .ToListAsync();

            var quota = election.Quota;

            foreach (var c in elected)
            {
                ElectedCandidates.Add(new CandidateRowVm(
                    name: c.Name,              // adjust if different
                    totalVotes: c.TotalVotes,
                    status: c.Status,
                    surplus: c.Surplus,
                    ballotsTransferredAmount: null,
                    quota: quota));
            }
        }
    }
}
