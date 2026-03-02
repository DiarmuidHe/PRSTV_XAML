using Microsoft.EntityFrameworkCore;
using PRST_XAML.Abstractions;
using PRST_XAML.Commands;
using PRST_XAML.Infastructure;
using PRST_XAML.ViewModels;
using PRSTV_ConsoleApp;
using PRSTV_ConsoleApp.Data;
using PRSTV_ConsoleApp.LocalDB;
using PRSTV_ClassLibrary.SupabaseTbls;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace PRST_XAML
{
    public sealed class MainViewModel : ViewModelBase, PRSTV_ConsoleApp.IAppUi
    {
        private ElectionState? _electionState;

        // Raw ballot store / count-state derived metrics (populated by RefreshUiFromDbAsync)
        private int? _totalPollAllBallots;
        private int? _spoiledBallots;
        private int? _exhaustedAsOfCurrentCount;

        /// <summary>
        /// Total poll = ALL ballots in the raw ballot store for this election (Valid + Doubtful + Spoiled).
        /// </summary>
        public string TotalPollText
            => _electionState?.Election is null ? "-" : (_totalPollAllBallots?.ToString("N0") ?? "-");

        public string SeatsText
            => _electionState?.Election is null ? "-" : _electionState.Election.Seats.ToString("N0");

        public string CandidatesText
            => _electionState?.Election is null ? "-" : StateOfPole.Count.ToString("N0");

        /// <summary>
        /// Invalid ballot papers = spoiled ballots.
        /// </summary>
        public string InvalidBallotsText
            => _electionState?.Election is null ? "-" : (_spoiledBallots?.ToString("N0") ?? "-");

        /// <summary>
        /// Exhausted ballots as-of the current count.
        /// </summary>
        public string ExhaustedThisCountText
            => _electionState?.Election is null ? "-" : (_exhaustedAsOfCurrentCount?.ToString("N0") ?? "-");

        /// <summary>
        /// Total exhausted ballots (as-of the current count).
        /// </summary>
        public string TotalExhaustedText
            => _electionState?.Election is null ? "-" : (_exhaustedAsOfCurrentCount?.ToString("N0") ?? "-");

        public string SeatsFilledText
            => _electionState?.Election is null ? "-" : _electionState.Election.SeatsFilled.ToString("N0");

        public string QuotaText
            => _electionState?.Election is null ? "-" : _electionState.Election.Quota.ToString("N0");

        public string ValidPollText
            => _electionState?.Election is null ? "-" : _electionState.Election.TotalValidPoll.ToString("N0");
        public bool HasElectionLoaded => _electionState?.Election is not null;

        public ObservableCollection<CandidateRowVm> StateOfPole { get; } = new();
        public ObservableCollection<string> LogLines { get; } = new();

        public ObservableCollection<AdviceCandidateLineVm> AdviceCandidates { get; } = new();

        private NextActionPlan? _plannedNextAction;
        public NextActionPlan? PlannedNextAction
        {
            get => _plannedNextAction;
            private set => Set(ref _plannedNextAction, value);
        }

        private SurplusDistributionSummary? _lastSurplusDistributionSummary;
        public SurplusDistributionSummary? LastSurplusDistributionSummary
        {
            get => _lastSurplusDistributionSummary;
            private set => Set(ref _lastSurplusDistributionSummary, value);
        }

        private string _seatsInput = "3";
        public string SeatsInput
        {
            get => _seatsInput;
            set
            {
                if (Set(ref _seatsInput, value))
                {
                    SeatsValidationError = ValidateSeats(_seatsInput);
                    RaiseComputed();
                    StartNewElectionCommand.RaiseCanExecuteChanged();
                }
            }
        }

        private string? _seatsValidationError;
        public string? SeatsValidationError
        {
            get => _seatsValidationError;
            private set => Set(ref _seatsValidationError, value);
        }

        private string _adviceHeadline = "No election loaded.";
        public string AdviceHeadline
        {
            get => _adviceHeadline;
            private set => Set(ref _adviceHeadline, value);
        }

        private string _adviceExplanation = "";
        public string AdviceExplanation
        {
            get => _adviceExplanation;
            private set => Set(ref _adviceExplanation, value);
        }

        public bool CanExecuteNextCount => _electionState?.Election is not null && !IsElectionFinished;
        public bool IsElectionFinished
            => _electionState?.Election is not null
               && _electionState.Election.SeatsFilled >= _electionState.Election.Seats;

        public string ElectionIdText => _electionState?.Election is null ? "-" : _electionState.Election.ElectionId.ToString();
        public string CurrentCountText => _electionState?.Election is null ? "-" : _electionState.Election.CurrentCount.ToString();
        public string QuotaSeatsText => _electionState?.Election is null
            ? "-"
            : $"{_electionState.Election.Quota}  |  {_electionState.Election.SeatsFilled}/{_electionState.Election.Seats}";
        public ObservableCollection<int> ResumeElectionIds { get; } = new();

        // Used by ChooseElectionPage (unfinished only)
        // Used by ChooseElectionPage. We show elections discovered from the raw ballot store
        // and *overlay* count-state from the count DB when present.
        public ObservableCollection<ElectionSummaryVm> UnfinishedElections { get; } = new();

        // Navigation context: the election the user most recently selected in the UI.
        // This is used by pages that need an election id but the navigation service does not
        // carry parameters.
        private int? _selectedElectionId;
        public int? SelectedElectionId
        {
            get => _selectedElectionId;
            set => Set(ref _selectedElectionId, value);
        }

        // Report context for the resume hub (selected count number for enquiry pages)
        private int? _reportCountNumber;
        public int? ReportCountNumber
        {
            get => _reportCountNumber;
            set => Set(ref _reportCountNumber, value);
        }

        // Navigation context: selected ballot (used by EditBallot page)
        private long? _selectedBallotPaperId;
        public long? SelectedBallotPaperId
        {
            get => _selectedBallotPaperId;
            set => Set(ref _selectedBallotPaperId, value);
        }

        private ElectionSummaryVm? _selectedUnfinishedElection;
        public ElectionSummaryVm? SelectedUnfinishedElection
        {
            get => _selectedUnfinishedElection;
            set
            {
                if (Set(ref _selectedUnfinishedElection, value))
                {
                    ResumeSelectedUnfinishedElectionCommand.RaiseCanExecuteChanged();
                }
            }
        }

        private int? _selectedResumeElectionId;
        public int? SelectedResumeElectionId
        {
            get => _selectedResumeElectionId;
            set
            {
                if (Set(ref _selectedResumeElectionId, value))
                {
                    RaisePropertyChanged(nameof(CanResumeSelected));
                    ResumeChosenElectionCommand.RaiseCanExecuteChanged();
                }
            }
        }

        public bool CanResumeAny => ResumeElectionIds.Count > 0;
        public bool CanResumeSelected => SelectedResumeElectionId.HasValue;
        public AsyncCommand ResumeChosenElectionCommand { get; }

        public AsyncCommand LoadUnfinishedElectionsCommand { get; }
        public AsyncCommand ResumeSelectedUnfinishedElectionCommand { get; }

        public AsyncCommand StartNewElectionCommand { get; }
        public AsyncCommand ResumeElectionCommand { get; }
        public AsyncCommand ExecuteNextCountCommand { get; }

        public MainViewModel()
        {
            SeatsValidationError = ValidateSeats(SeatsInput);


            StartNewElectionCommand = new AsyncCommand(StartNewElectionAsync, CanStartNewElection);

            ResumeElectionCommand = new AsyncCommand(ResumeElectionAsync);
            // Kept for backwards compatibility; primary flow now goes through Advice -> Proceed.
            ExecuteNextCountCommand = new AsyncCommand(ExecutePlannedStepAsync, () => CanExecuteNextCount);

            ResumeChosenElectionCommand = new AsyncCommand(ResumeChosenElectionAsync, () => CanResumeSelected);

            LoadUnfinishedElectionsCommand = new AsyncCommand(LoadUnfinishedElectionsAsync);
            ResumeSelectedUnfinishedElectionCommand = new AsyncCommand(ResumeSelectedUnfinishedElectionAsync, () => SelectedUnfinishedElection is not null);
            _ = LoadResumeElectionIdsAsync();

        }

        // IAppUi
        public Task<string?> PromptAsync(string message) => Task.FromResult<string?>(null);
        public void Log(string message)
        {
            LogLines.Add($"{DateTime.Now:HH:mm:ss}  {message}");
        }

        private bool CanStartNewElection()
            => string.IsNullOrWhiteSpace(SeatsValidationError);

        private static string? ValidateSeats(string seatsInput)
        {
            if (!int.TryParse(seatsInput, out int seats) || seats <= 0)
                return "Seats must be a positive integer.";
            return null;
        }

        private int GetSeatsOrThrow()
        {
            if (!int.TryParse(SeatsInput, out int seats) || seats <= 0)
                throw new InvalidOperationException("Invalid SeatsInput.");
            return seats;
        }

        private void RaiseComputed()
        {
            RaisePropertyChanged(nameof(ElectionIdText));
            RaisePropertyChanged(nameof(CurrentCountText));
            RaisePropertyChanged(nameof(QuotaSeatsText));

            RaisePropertyChanged(nameof(TotalPollText));
            RaisePropertyChanged(nameof(SeatsText));
            RaisePropertyChanged(nameof(CandidatesText));
            RaisePropertyChanged(nameof(InvalidBallotsText));
            RaisePropertyChanged(nameof(ExhaustedThisCountText));
            RaisePropertyChanged(nameof(SeatsFilledText));
            RaisePropertyChanged(nameof(QuotaText));
            RaisePropertyChanged(nameof(ValidPollText));

            RaisePropertyChanged(nameof(TotalExhaustedText));

            RaisePropertyChanged(nameof(CanExecuteNextCount));
            RaisePropertyChanged(nameof(IsElectionFinished));
            RaisePropertyChanged(nameof(HasElectionLoaded));

            ExecuteNextCountCommand.RaiseCanExecuteChanged();
        }



        private async Task LoadUnfinishedElectionsAsync()
        {
            UnfinishedElections.Clear();

            // NOTE: This is a light port of the "Select Election" decision flow from
            // Solution-master. The key difference is that master_refactor stores raw
            // ballots directly in Supabase Postgres via RawBallotDbContext.
            //
            // We list elections from the raw ballot store (BallotPaperTBL.election_id)
            // and overlay count DB information when the count has already started.
            using var rawDb = new RawBallotDbContext();
            using var dbCount = new CountContext();

            var rawElectionIds = await rawDb.BallotPapers
                .AsNoTracking()
                .Select(b => b.ElectionId)
                .Distinct()
                .OrderByDescending(id => id)
                .ToListAsync();

            var countElections = await dbCount.Elections
                .AsNoTracking()
                .Where(e => rawElectionIds.Contains(e.ElectionId))
                .ToDictionaryAsync(e => e.ElectionId);

            foreach (var electionId in rawElectionIds)
            {
                if (countElections.TryGetValue(electionId, out var e))
                {
                    UnfinishedElections.Add(new ElectionSummaryVm
                    {
                        ElectionId = e.ElectionId,
                        Seats = e.Seats,
                        SeatsFilled = e.SeatsFilled,
                        CurrentCount = e.CurrentCount,
                        Quota = e.Quota
                    });
                }
                else
                {
                    // Count not started yet for this election.
                    UnfinishedElections.Add(new ElectionSummaryVm
                    {
                        ElectionId = electionId,
                        Seats = 0,
                        SeatsFilled = 0,
                        CurrentCount = 0,
                        Quota = 0
                    });
                }
            }

            SelectedUnfinishedElection = UnfinishedElections.FirstOrDefault();
            ResumeSelectedUnfinishedElectionCommand.RaiseCanExecuteChanged();
        }
        private async Task LoadResumeElectionIdsAsync()
        {
            ResumeElectionIds.Clear();

            using var dbCount = new CountContext();

            var ids = await dbCount.Elections
                .AsNoTracking()
                .Where(e => e.SeatsFilled < e.Seats)
                .OrderByDescending(e => e.ElectionId)
                .Select(e => e.ElectionId)
                .ToListAsync();

            foreach (var id in ids)
                ResumeElectionIds.Add(id);

            // auto-select most recent if available
            SelectedResumeElectionId = ResumeElectionIds.FirstOrDefault();

            RaisePropertyChanged(nameof(CanResumeAny));
            RaisePropertyChanged(nameof(CanResumeSelected));
            ResumeChosenElectionCommand.RaiseCanExecuteChanged();
        }

        private async Task StartNewElectionAsync()
        {
            try
            {
                Log("Starting new election...");

                int seats = GetSeatsOrThrow();

                using var dbCount = new CountContext();
                using var rawDb = new RawBallotDbContext();

                _electionState = await ElectionState.CreateNewAsync(dbCount, rawDb, seats);

                Log($"Created election ID {_electionState.Election.ElectionId}. Quota={_electionState.Election.Quota}, TotalValidPoll={_electionState.Election.TotalValidPoll}");
                await RefreshUiFromDbAsync();
                await LoadResumeElectionIdsAsync();
            }
            catch (Exception ex)
            {
                Log("ERROR: " + ex.Message);
            }
            finally
            {
                RaiseComputed();
            }

        }

        private async Task ResumeElectionAsync()
        {
            try
            {
                Log("Attempting to resume latest unfinished election...");

                using var dbCount = new CountContext();
                using var rawDb = new RawBallotDbContext();

                _electionState = await ElectionState.ResumeLatestUnfinishedAsync(dbCount, rawDb);

                if (_electionState is null)
                {
                    Log("No unfinished elections found to resume.");
                    AdviceHeadline = "No unfinished elections found.";
                    AdviceExplanation = "Start a new election to begin counting.";
                    StateOfPole.Clear();
                    return;
                }

                Log($"Resumed election ID {_electionState.Election.ElectionId} at Count {_electionState.Election.CurrentCount}.");
                await RefreshUiFromDbAsync();
            }
            catch (Exception ex)
            {
                Log("ERROR: " + ex.Message);
            }
            finally
            {
                RaiseComputed();
            }
        }

        /// <summary>
        /// Computes (but does not execute) the next action.
        /// Stores a structured plan in <see cref="PlannedNextAction"/> and populates
        /// <see cref="AdviceHeadline"/>, <see cref="AdviceExplanation"/>, and <see cref="AdviceCandidates"/>.
        /// </summary>
        public async Task ComputeAdviceAsync()
        {
            AdviceCandidates.Clear();
            PlannedNextAction = null;
            LastSurplusDistributionSummary = null;

            if (_electionState?.Election is null)
            {
                AdviceHeadline = "No election loaded.";
                AdviceExplanation = "Choose an election to view advice.";
                return;
            }

            if (IsElectionFinished)
            {
                AdviceHeadline = "Election finished.";
                AdviceExplanation = "No further counts can be executed.";
                PlannedNextAction = new NextActionPlan { ElectionId = _electionState.Election.ElectionId, FromCount = _electionState.Election.CurrentCount, ActionType = NextActionType.None };
                return;
            }

            try
            {
                using var dbCount = new CountContext();
                using var rawDb = new RawBallotDbContext();

                var electionId = _electionState.Election.ElectionId;
                _electionState.Election = await dbCount.Elections.FirstAsync(e => e.ElectionId == electionId);

                var currentCount = _electionState.Election.CurrentCount;
                if (currentCount <= 0)
                {
                    AdviceHeadline = "Election not started.";
                    AdviceExplanation = "Start the count from the election selection workflow.";
                    PlannedNextAction = new NextActionPlan { ElectionId = electionId, FromCount = currentCount, ActionType = NextActionType.None };
                    return;
                }

                var liveCountState = await CountState.CreateAsync(_electionState);

                // Keep the poll grid in sync
                var quota = _electionState.Election.Quota;
                StateOfPole.Clear();
                foreach (var c in liveCountState.StateOfPole)
                    StateOfPole.Add(new CandidateRowVm(c, quota));

                if (liveCountState.StateOfPole.Count == 0)
                {
                    AdviceHeadline = "No candidate rows found for this count.";
                    AdviceExplanation = "Check ElectionId / CountNumber seeding.";
                    PlannedNextAction = new NextActionPlan { ElectionId = electionId, FromCount = currentCount, ActionType = NextActionType.None };
                    return;
                }

                var advice = new Advice(liveCountState, _electionState);
                bool doSurplus =
                    advice.CanCandidateBeElectedWithSurplus(liveCountState, _electionState.Election.Quota)
                    || advice.CanLowGroupEscapeBySurplus(liveCountState);

                if (doSurplus)
                {
                    var cand = advice.CandidateWithHighestSurplus;
                    AdviceHeadline = $"Distribute surplus: {cand.Name}";
                    AdviceExplanation = $"Highest surplus is {cand.Surplus}.";

                    AdviceCandidates.Add(new AdviceCandidateLineVm(cand.Name, $"Surplus: {cand.Surplus}"));

                    PlannedNextAction = new NextActionPlan
                    {
                        ElectionId = electionId,
                        FromCount = currentCount,
                        ActionType = NextActionType.SurplusDistribution,
                        SourceCandidateId = cand.CandidateId,
                        SourceCandidateName = cand.Name,
                        SurplusAmount = cand.Surplus
                    };
                }
                else
                {
                    AdviceHeadline = "Exclude candidate";
                    AdviceExplanation = "Lowest candidate(s) will be excluded and their votes transferred.";

                    PlannedNextAction = new NextActionPlan
                    {
                        ElectionId = electionId,
                        FromCount = currentCount,
                        ActionType = NextActionType.Exclusion
                    };

                    foreach (var c in advice.LowestRunningCandidates)
                    {
                        AdviceCandidates.Add(new AdviceCandidateLineVm(c.Name, $"Votes: {c.TotalVotes}"));
                        PlannedNextAction.ExcludedCandidateIds.Add(c.CandidateId);
                        PlannedNextAction.ExcludedCandidateNames.Add(c.Name);
                    }
                }
            }
            catch (Exception ex)
            {
                Log("ERROR: " + ex.Message);
            }
            finally
            {
                RaiseComputed();
            }
        }

        /// <summary>
        /// Executes the previously computed plan in <see cref="PlannedNextAction"/>.
        /// If no plan exists, it computes advice first.
        /// </summary>
        public async Task ExecutePlannedStepAsync()
        {
            if (_electionState?.Election is null)
            {
                Log("No election loaded.");
                return;
            }

            if (IsElectionFinished)
            {
                Log("Election is already finished.");
                return;
            }

            if (PlannedNextAction is null)
                await ComputeAdviceAsync();

            var plan = PlannedNextAction;
            if (plan is null || plan.ActionType == NextActionType.None)
            {
                Log("No planned action.");
                return;
            }

            try
            {
                using var dbCount = new CountContext();
                using var rawDb = new RawBallotDbContext();

                var electionId = _electionState.Election.ElectionId;
                _electionState.Election = await dbCount.Elections.FirstAsync(e => e.ElectionId == electionId);
                int currentCount = _electionState.Election.CurrentCount;

                // If the count has moved on, recompute.
                if (plan.FromCount != currentCount)
                {
                    await ComputeAdviceAsync();
                    plan = PlannedNextAction;
                    if (plan is null || plan.ActionType == NextActionType.None)
                        return;
                }

                Log($"Step begin: Election {electionId}, Count {currentCount}");

                // Build CountState (also elects those meeting quota in that count)
                var liveCountState = await CountState.CreateAsync(_electionState);

                // Snapshot totals for summary (used for surplus details)
                var beforeTotals = await dbCount.Candidates.AsNoTracking()
                    .Where(c => c.ElectionId == electionId && c.CountNumber == currentCount)
                    .Select(c => new { c.CandidateId, c.Name, c.TotalVotes })
                    .ToListAsync();

                if (plan.ActionType == NextActionType.SurplusDistribution)
                {
                    if (!plan.SourceCandidateId.HasValue)
                        throw new InvalidOperationException("Planned surplus distribution has no source candidate.");

                    var cand = await dbCount.Candidates
                        .FirstAsync(c => c.ElectionId == electionId && c.CountNumber == currentCount && c.CandidateId == plan.SourceCandidateId.Value);

                    AdviceHeadline = $"Distribute surplus: {cand.Name}";
                    AdviceExplanation = $"Highest surplus is {cand.Surplus}.";

                    Log($"Executing surplus distribution for {cand.Name} (Surplus={cand.Surplus})...");
                    await SurplusDistribution.CreateAsync(electionId, currentCount, cand, this);
                }
                else if (plan.ActionType == NextActionType.Exclusion)
                {
                    var excluded = await dbCount.Candidates
                        .Where(c => c.ElectionId == electionId && c.CountNumber == currentCount && plan.ExcludedCandidateIds.Contains(c.CandidateId))
                        .ToListAsync();

                    if (excluded.Count == 0)
                        throw new InvalidOperationException("Planned exclusion has no candidates to exclude.");

                    if (excluded.Count == 1)
                    {
                        Log($"Executing exclusion distribution for {excluded[0].Name}...");
                        await ExclusionDistribution.CreateAsync(electionId, currentCount, excluded[0]);
                    }
                    else
                    {
                        foreach (var c in excluded)
                            Log($"Exclude: {c.Name} with {c.TotalVotes} votes");
                        await ExclusionDistribution.CreateAsync(electionId, currentCount, excluded);
                    }
                }

                // Move to next count
                _electionState.Election.CurrentCount++;
                await dbCount.SaveChangesAsync();

                // Elect any who meet quota in the new count
                await liveCountState.FindAndElectCandidatesMeetingQuotaAsync(
                    dbCount,
                    _electionState,
                    electionId,
                    _electionState.Election.CurrentCount);

                Log($"Step end: advanced to Count {_electionState.Election.CurrentCount}");

                // Capture surplus distribution summary (for the details page)
                if (plan.ActionType == NextActionType.SurplusDistribution)
                {
                    int toCount = currentCount + 1;
                    var afterTotals = await dbCount.Candidates.AsNoTracking()
                        .Where(c => c.ElectionId == electionId && c.CountNumber == toCount)
                        .Select(c => new { c.CandidateId, c.Name, c.TotalVotes })
                        .ToListAsync();

                    var summary = new SurplusDistributionSummary
                    {
                        ElectionId = electionId,
                        FromCount = currentCount,
                        ToCount = toCount,
                        SourceCandidateName = plan.SourceCandidateName ?? "(unknown)",
                        SourceCandidateId = plan.SourceCandidateId
                    };

                    foreach (var after in afterTotals)
                    {
                        var before = beforeTotals.FirstOrDefault(b => b.CandidateId == after.CandidateId);
                        int delta = after.TotalVotes - (before?.TotalVotes ?? 0);
                        if (delta != 0)
                            summary.Transfers.Add(new TransferLine(after.Name ?? "(unknown)", $"+{delta}"));
                    }

                    // Exhausted delta
                    var exhaustedBefore = await dbCount.BallotCurrentStates.AsNoTracking()
                        .CountAsync(b => b.ElectionId == electionId && b.CountNumber == currentCount && b.IsExhausted);
                    var exhaustedAfter = await dbCount.BallotCurrentStates.AsNoTracking()
                        .CountAsync(b => b.ElectionId == electionId && b.CountNumber == toCount && b.IsExhausted);
                    var exDelta = exhaustedAfter - exhaustedBefore;

                    // Store for the details page (it will split ordinary non-transferables vs quota-trimming).
                    summary.ExhaustedDelta = exDelta;

                    if (exDelta != 0)
                        summary.Transfers.Add(new TransferLine("Exhausted", $"+{exDelta}"));

                    LastSurplusDistributionSummary = summary;
                }
                else
                {
                    LastSurplusDistributionSummary = null;
                }

                await RefreshUiFromDbAsync();

                PlannedNextAction = null;
                AdviceCandidates.Clear();

                if (IsElectionFinished)
                {
                    Log("Election finished. Winners:");
                    var elected = await dbCount.Candidates
                        .Where(c => c.ElectionId == electionId && c.Status == (int)CandidateStatus.Elected)
                        .OrderByDescending(c => c.TotalVotes)
                        .ToListAsync();

                    foreach (var w in elected)
                        Log($"Elected: {w.Name}");
                }
            }
            catch (Exception ex)
            {
                Log("ERROR: " + ex.Message);
            }
            finally
            {
                RaiseComputed();
            }
        }

        private async Task RefreshUiFromDbAsync()
        {
            if (_electionState?.Election is null) return;

            using var dbCount = new CountContext();
            using var rawDb = new RawBallotDbContext();
            var electionId = _electionState.Election.ElectionId;

            _electionState.Election = await dbCount.Elections.FirstAsync(e => e.ElectionId == electionId);

            // Load current StateOfPole directly (matches your display intent)
            var currentCount = _electionState.Election.CurrentCount;

            // ---- Counting UI metrics (raw store + count DB) ----
            // Total poll must include *all* ballots (Valid + Doubtful + Spoiled)
            _totalPollAllBallots = await rawDb.BallotPapers.AsNoTracking()
                .CountAsync(b => b.ElectionId == electionId);

            // Invalid ballots = spoiled ballots
            _spoiledBallots = await rawDb.BallotPapers.AsNoTracking()
                .CountAsync(b => b.ElectionId == electionId && b.BallotState == BALLOT_STATE.Spoiled);

            // Exhausted ballots as-of the current count (count DB)
            _exhaustedAsOfCurrentCount = currentCount > 0
                ? await dbCount.BallotCurrentStates.AsNoTracking()
                    .CountAsync(b => b.ElectionId == electionId && b.CountNumber == currentCount && b.IsExhausted)
                : 0;

            var pole = await dbCount.Candidates
                .Where(c => c.ElectionId == electionId && c.CountNumber == currentCount)
                .OrderByDescending(c => c.TotalVotes)
                .ToListAsync();

            var quota = _electionState.Election.Quota;

            StateOfPole.Clear();
            foreach (var c in pole)
                StateOfPole.Add(new CandidateRowVm(c, quota));

            if (currentCount <= 0)
            {
                AdviceHeadline = "Election not started.";
                AdviceExplanation = "Select the election and start counting to seed Count 1.";
            }
            else if (IsElectionFinished)
            {
                AdviceHeadline = "Election finished.";
                AdviceExplanation = "See log for elected candidates.";
            }
            else
            {
                AdviceHeadline = "Ready.";
                AdviceExplanation = "Click 'Advice' to review the next step.";
            }

            RaiseComputed();
        }
        private async Task ResumeChosenElectionAsync()
        {
            if (!SelectedResumeElectionId.HasValue)
            {
                Log("No election selected.");
                return;
            }

            try
            {
                await ResumeElectionByIdAsync(SelectedResumeElectionId.Value);
            }
            catch (Exception ex)
            {
                Log("ERROR: " + ex.Message);
            }
            finally
            {
                RaiseComputed();
            }
        }

        private async Task ResumeSelectedUnfinishedElectionAsync()
        {
            if (SelectedUnfinishedElection is null)
            {
                Log("No election selected.");
                return;
            }

            await ResumeElectionByIdAsync(SelectedUnfinishedElection.ElectionId);
        }

        public async Task<bool> ResumeElectionByIdAsync(int electionId)
        {
            try
            {
                Log($"Loading election ID {electionId}...");

                using var dbCount = new CountContext();
                using var rawDb = new RawBallotDbContext();

                // Load even if finished so the hub and enquiry pages can be used.
                _electionState = await ElectionState.LoadByIdAsync(dbCount, rawDb, electionId);

                if (_electionState is null)
                {
                    Log($"Election {electionId} not found.");
                    return false;
                }

                Log($"Loaded election ID {_electionState.Election.ElectionId} at Count {_electionState.Election.CurrentCount}.");
                await RefreshUiFromDbAsync();
                return true;
            }
            finally
            {
                RaiseComputed();
            }
        }
        //public void ResetCurrentElection()
        //{
        //    _electionState = null;
        //    SelectedElectionId = null;
        //    ReportCountNumber = null;

        //    StateOfPole.Clear();
        //    AdviceCandidates.Clear();
        //    PlannedNextAction = null;
        //    LastSurplusDistributionSummary = null;

        //    AdviceHeadline = "No election loaded.";
        //    AdviceExplanation = "";

        //    LogLines.Clear();
        //    RaiseComputed();
        //}
        public void ResetCurrentElection()
        {
            _electionState = null;

            _totalPollAllBallots = null;
            _spoiledBallots = null;
            _exhaustedAsOfCurrentCount = null;

            SelectedElectionId = null;
            ReportCountNumber = null;
            SelectedBallotPaperId = null;

            StateOfPole.Clear();
            AdviceCandidates.Clear();
            PlannedNextAction = null;
            LastSurplusDistributionSummary = null;

            AdviceHeadline = "No election loaded.";
            AdviceExplanation = "";

            LogLines.Clear();

            RaiseComputed();
        }

        /// <summary>
        /// Returns true if this election id already has a corresponding count row.
        /// This is part of the Solution-master selection flow port.
        /// </summary>
        public async Task<bool> DoesCountExistAsync(int electionId)
        {
            using var dbCount = new CountContext();
            return await dbCount.BallotCurrentStates.AsNoTracking().AnyAsync(e => e.ElectionId == electionId);
        }

        /// <summary>
        /// Counts doubtful ballots in the raw ballot store for the given election.
        /// </summary>
        public async Task<int> GetDoubtfulBallotCountAsync(int electionId)
        {
            using var rawDb = new RawBallotDbContext();
            return await rawDb.BallotPapers.AsNoTracking()
                .CountAsync(b => b.ElectionId == electionId && b.BallotState == BALLOT_STATE.Doubtful);
        }

        /// <summary>
        /// Starts a new election count for the given raw election id.
        /// IMPORTANT: this does NOT change the existing Supabase/EF integration; it reuses
        /// RawBallotDbContext (Supabase Postgres) and the existing ElectionState pipeline.
        /// </summary>
        public async Task<bool> StartElectionForElectionIdAsync(int electionId)
        {
            try
            {
                Log($"Starting election {electionId}...");

                using var dbCount = new CountContext();
                using var rawDb = new RawBallotDbContext();

                // Ensure an Elections row exists (quota is calculated only when the user starts the election).
                var electionRow = await dbCount.Elections.FirstOrDefaultAsync(e => e.ElectionId == electionId);
                if (electionRow is null)
                {
                    // If this election hasn't been created in the count DB yet, fall back to the UI's SeatsInput.
                    // (PreCount flow normally creates the election row earlier with the correct Seats).
                    int seatsFromUi = GetSeatsOrThrow();
                    electionRow = new PRSTV_ClassLibrary.CountClasses.Election
                    {
                        ElectionId = electionId,
                        Seats = seatsFromUi,
                        TotalValidPoll = 0,
                        Quota = 0,
                        CurrentCount = 1,
                        SeatsFilled = 0
                    };
                    dbCount.Elections.Add(electionRow);
                    await dbCount.SaveChangesAsync();
                }

                // IMPORTANT: use the persisted Seats value for quota calculation (not SeatsInput),
                // otherwise quota can be computed using stale UI input.
                int seats = electionRow.Seats;
                if (seats <= 0)
                {
                    seats = GetSeatsOrThrow();
                    electionRow.Seats = seats;
                    await dbCount.SaveChangesAsync();
                }

                // Compute TotalValidPoll + Quota at START time.
                var totalValid = await rawDb.BallotPapers.AsNoTracking()
                    .CountAsync(b => b.ElectionId == electionId && b.BallotState == BALLOT_STATE.Valid);
                var quota = (totalValid / (seats + 1)) + 1;

                electionRow.TotalValidPoll = totalValid;
                electionRow.Quota = quota;
                await dbCount.SaveChangesAsync();

                // Ported from Solution-master decision flow: start counting only after
                // doubtful ballots are resolved. This will seed Count 1 when required.
                _electionState = await ElectionState.CreateNewForElectionIdAsync(dbCount, rawDb, seats, electionId);

                Log($"Started election ID {_electionState.Election.ElectionId}. Quota={_electionState.Election.Quota}, TotalValidPoll={_electionState.Election.TotalValidPoll}");
                await RefreshUiFromDbAsync();
                await LoadResumeElectionIdsAsync();
                return true;
            }
            catch (Exception ex)
            {
                Log("ERROR: " + ex.Message);
                return false;
            }
            finally
            {
                RaiseComputed();
            }
        }

    }
}