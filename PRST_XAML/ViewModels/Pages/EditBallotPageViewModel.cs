using Microsoft.EntityFrameworkCore;
using PRST_XAML.Commands;
using PRST_XAML.Infastructure;
using PRST_XAML.Services;
using PRSTV_ClassLibrary.SupabaseTbls;
using PRSTV_ConsoleApp.Data;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PRST_XAML.ViewModels.Pages
{
    /// <summary>
    /// Edit a single ballot's preferences (explicit SAVE, like Solution-master EditDoubtful).
    ///
    /// This is a small, themed port of Solution-master's EditDoubtful page,
    /// but uses the existing EF Core -> Supabase Postgres approach in master_refactor.
    /// </summary>
    public sealed class EditBallotPageViewModel : ViewModelBase
    {
        private readonly INavigationService _nav;
        private readonly MainViewModel _core;
        private readonly BallotEditorService _svc = new();

        public RelayCommand BackCommand { get; }
        public AsyncCommand ReloadCommand { get; }
        public AsyncCommand SaveCommand { get; }

        public RelayCommand ZoomInCommand { get; }
        public RelayCommand ZoomOutCommand { get; }
        public RelayCommand ZoomResetCommand { get; }

        private BallotPaperEF? _ballot;
        public BallotPaperEF? Ballot
        {
            get => _ballot;
            private set => Set(ref _ballot, value);
        }

        public ObservableCollection<BallotPreferenceEditRowVm> Rows { get; } = new();

        public ObservableCollection<BALLOT_STATE> BallotStates { get; }
            = new ObservableCollection<BALLOT_STATE>(Enum.GetValues(typeof(BALLOT_STATE)).Cast<BALLOT_STATE>());

        private string _statusText = "";
        public string StatusText
        {
            get => _statusText;
            private set => Set(ref _statusText, value);
        }

        private BALLOT_STATE _selectedBallotState;
        public BALLOT_STATE SelectedBallotState
        {
            get => _selectedBallotState;
            set => Set(ref _selectedBallotState, value);
        }

        private ImageSource? _ballotImageSource;
        public ImageSource? BallotImageSource
        {
            get => _ballotImageSource;
            private set => Set(ref _ballotImageSource, value);
        }

        private double _zoomScale = 1.0;
        public double ZoomScale
        {
            get => _zoomScale;
            set
            {
                var clamped = Math.Max(MinZoom, Math.Min(MaxZoom, value));
                Set(ref _zoomScale, clamped);
            }
        }

        private const double ZoomStep = 0.1;
        private const double MinZoom = 0.2;
        private const double MaxZoom = 5.0;

        public EditBallotPageViewModel(INavigationService nav, MainViewModel core)
        {
            _nav = nav;
            _core = core;

            BackCommand = new RelayCommand(() => _nav.GoBack());
            ReloadCommand = new AsyncCommand(LoadAsync);

            SaveCommand = new AsyncCommand(SaveAsync, () => Ballot is not null);

            ZoomInCommand = new RelayCommand(() => ZoomScale += ZoomStep);
            ZoomOutCommand = new RelayCommand(() => ZoomScale -= ZoomStep);
            ZoomResetCommand = new RelayCommand(() => ZoomScale = 1.0);

            _ = LoadAsync();
        }

        public async Task LoadAsync()
        {
            var ballotId = _core.SelectedBallotPaperId;
            if (!ballotId.HasValue)
                return;

            try
            {
                StatusText = "Loading...";
                Rows.Clear();

                using var db = new RawBallotDbContext();

                Ballot = await db.BallotPapers.AsNoTracking()
                    .FirstOrDefaultAsync(b => b.Id == ballotId.Value);

                if (Ballot is null)
                {
                    StatusText = "Ballot not found.";
                    return;
                }

                SelectedBallotState = Ballot.BallotState;
                ZoomScale = 1.0;
                BallotImageSource = BuildBallotImageSource(Ballot.ImageUrl);

                var prefs = await db.BallotPreferences.AsNoTracking()
                    .Where(p => p.RandomBallotId == Ballot.RandomBallotId)
                    .ToListAsync();

                var candidates = await db.Candidates.AsNoTracking()
                    .Where(c => c.ElectionId == Ballot.ElectionId)
                    .OrderBy(c => c.Id)
                    .ToListAsync();

                var prefByCandidate = prefs.ToDictionary(p => p.CandidateId, p => p);

                foreach (var c in candidates)
                {
                    if (prefByCandidate.TryGetValue(c.Id, out var p))
                    {
                        Rows.Add(new BallotPreferenceEditRowVm
                        {
                            PreferenceId = p.Id,
                            CandidateId = p.CandidateId,
                            RandomBallotId = p.RandomBallotId,
                            CandidateName = $"{c.FirstName} {c.LastName}".Trim(),
                            Preference = p.Preference
                        });
                    }
                    else
                    {
                        Rows.Add(new BallotPreferenceEditRowVm
                        {
                            PreferenceId = 0,
                            CandidateId = c.Id,
                            RandomBallotId = Ballot.RandomBallotId,
                            CandidateName = $"{c.FirstName} {c.LastName}".Trim(),
                            Preference = null
                        });
                    }
                }

                StatusText = "Ready. Edit values then click SAVE.";

                SaveCommand.RaiseCanExecuteChanged();
            }
            catch (Exception ex)
            {
                StatusText = "Load failed: " + ex.Message;
            }
        }

        private async Task SaveAsync()
        {
            if (Ballot is null) return;

            // Validate (same rules as Solution-master EditDoubtful): positive numbers only + unique.
            var filled = Rows.Where(r => r.Preference.HasValue).ToList();

            if (filled.Any(r => r.Preference!.Value <= 0))
            {
                StatusText = "Preferences must be positive integers (1,2,3...) or left blank.";
                return;
            }

            var dupes = filled
                .GroupBy(r => r.Preference!.Value)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (dupes.Any())
            {
                StatusText = "Duplicate preference numbers: " + string.Join(", ", dupes);
                return;
            }

            try
            {
                StatusText = "Saving...";

                await _svc.SaveBallotAsync(
                    ballotId: Ballot.Id,
                    randomBallotId: Ballot.RandomBallotId,
                    newState: SelectedBallotState,
                    rows: Rows);

                // keep local model in sync (and so reload isn't required)
                Ballot.BallotState = SelectedBallotState;

                StatusText = "Saved.";
            }
            catch (Exception ex)
            {
                StatusText = "Save failed: " + ex.Message;
            }
        }

        private static ImageSource? BuildBallotImageSource(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
                return null;

            var full = AppConstants.BallotImageBaseUrl + imageUrl.Trim();

            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri(full, UriKind.Absolute);

            // IMPORTANT: don't force OnLoad + Freeze for remote images
            // Let WPF download it async.
            bmp.CacheOption = BitmapCacheOption.OnDemand;
            bmp.CreateOptions = BitmapCreateOptions.IgnoreImageCache;

            bmp.EndInit();

            // REMOVE THIS LINE (it causes your exception):
            // bmp.Freeze();

            return bmp;
        }

    }

    public sealed class BallotPreferenceEditRowVm : ViewModelBase
    {
        private long _preferenceId;
        public long PreferenceId
        {
            get => _preferenceId;
            set => Set(ref _preferenceId, value);
        }

        public int CandidateId { get; set; }
        public long RandomBallotId { get; set; }

        public string CandidateName { get; set; } = string.Empty;

        private int? _preference;
        public int? Preference
        {
            get => _preference;
            set => Set(ref _preference, value);
        }
    }
}
