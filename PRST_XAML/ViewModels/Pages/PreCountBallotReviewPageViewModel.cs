using Microsoft.EntityFrameworkCore;
using PRST_XAML.Commands;
using PRST_XAML.Infastructure;
using PRSTV_ClassLibrary.SupabaseTbls;
using PRSTV_ConsoleApp.Data;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace PRST_XAML.ViewModels.Pages
{
    /// <summary>
    /// Pre-count review of doubtful ballots.
    ///
    /// This page is a themed/MVVM-friendly port of Solution-master's ListDoubtful/CountMenu flow,
    /// but it keeps master_refactor's Supabase persistence approach (EF Core via RawBallotDbContext).
    /// </summary>
    public sealed class PreCountBallotReviewPageViewModel : ViewModelBase
    {
        private readonly INavigationService _nav;
        private readonly MainViewModel _core;

        private bool _isStartingElection;
        public bool IsStartingElection
        {
            get => _isStartingElection;
            private set
            {
                if (Set(ref _isStartingElection, value))
                    StartElectionCommand.RaiseCanExecuteChanged();
            }
        }


        public ObservableCollection<BallotPaperEF> DoubtfulBallots { get; } = new();

        private BallotPaperEF? _selected;
        public BallotPaperEF? Selected
        {
            get => _selected;
            set
            {
                if (Set(ref _selected, value))
                    EditSelectedCommand.RaiseCanExecuteChanged();
            }
        }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            private set => Set(ref _isLoading, value);
        }

        private int _doubtfulRemaining;
        public int DoubtfulRemaining
        {
            get => _doubtfulRemaining;
            private set
            {
                if (Set(ref _doubtfulRemaining, value))
                    StartElectionCommand.RaiseCanExecuteChanged();
            }
        }

        public RelayCommand BackCommand { get; }
        public AsyncCommand RefreshCommand { get; }
        public RelayCommand EditSelectedCommand { get; }
        public AsyncCommand StartElectionCommand { get; }

        public PreCountBallotReviewPageViewModel(INavigationService nav, MainViewModel core)
        {
            _nav = nav;
            _core = core;

            BackCommand = new RelayCommand(() => _nav.Navigate(AppPage.ChooseElection));
            RefreshCommand = new AsyncCommand(LoadAsync);
            EditSelectedCommand = new RelayCommand(EditSelected, () => Selected is not null);
            StartElectionCommand = new AsyncCommand(StartElectionAsync, () => DoubtfulRemaining == 0 && !IsStartingElection);
        }

        private void EditSelected()
        {
            if (Selected is null)
                return;

            _core.SelectedBallotPaperId = Selected.Id;
            _nav.Navigate(AppPage.EditBallot);
        }

        public async Task LoadAsync()
        {
            var electionId = _core.SelectedElectionId;
            if (!electionId.HasValue)
                return;

            try
            {
                IsLoading = true;
                DoubtfulBallots.Clear();

                using var rawDb = new RawBallotDbContext();
                var ballots = await rawDb.BallotPapers
                    .AsNoTracking()
                    .Where(b => b.ElectionId == electionId.Value && b.BallotState == BALLOT_STATE.Doubtful)
                    .OrderBy(b => b.Id)
                    .ToListAsync();

                foreach (var b in ballots)
                    DoubtfulBallots.Add(b);

                DoubtfulRemaining = DoubtfulBallots.Count;
                Selected = DoubtfulBallots.FirstOrDefault();
            }
            finally
            {
                IsLoading = false;
            }
        }


        private async Task StartElectionAsync()
        {
            var electionId = _core.SelectedElectionId;
            if (!electionId.HasValue)
                return;

            try
            {
                IsStartingElection = true;

                // Start using the existing counting pipeline.
                var ok = await _core.StartElectionForElectionIdAsync(electionId.Value);
                if (ok)
                    _nav.Navigate(AppPage.ElectionResumeHub);
            }
            finally
            {
                IsStartingElection = false;
            }
        }

    }
}
