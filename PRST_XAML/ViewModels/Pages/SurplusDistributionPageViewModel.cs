using PRST_XAML.Abstractions;
using PRST_XAML.Commands;
using PRST_XAML.Infastructure;
using PRSTV_ConsoleApp.Data;
using PRSTV_ConsoleApp.LocalDB;
using PRSTV_ConsoleApp;
using Microsoft.EntityFrameworkCore;
using System.Collections.ObjectModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PRST_XAML.ViewModels.Pages
{
    public sealed class SurplusDistributionPageViewModel : ViewModelBase
    {
        private readonly INavigationService _nav;
        private readonly MainViewModel _core;

        public RelayCommand BackCommand { get; }
        public RelayCommand ContinueCommand { get; }

        // Legacy (kept for now): simple delta list
        public ObservableCollection<AdviceCandidateLineVm> TransferLines { get; } = new();

        // New: detailed surplus distribution table
        public ObservableCollection<SurplusRecipientRowVm> Recipients { get; } = new();

        private string _surplusOfName = "-";
        public string SurplusOfName
        {
            get => _surplusOfName;
            private set => Set(ref _surplusOfName, value);
        }

        private int _votesAtCount;
        public int VotesAtCount
        {
            get => _votesAtCount;
            private set => Set(ref _votesAtCount, value);
        }

        private int _quota;
        public int Quota
        {
            get => _quota;
            private set => Set(ref _quota, value);
        }

        private int _surplus;
        public int Surplus
        {
            get => _surplus;
            private set => Set(ref _surplus, value);
        }

        private int _lastParcelVotes;
        public int LastParcelVotes
        {
            get => _lastParcelVotes;
            private set => Set(ref _lastParcelVotes, value);
        }

        private int _transferable;
        public int Transferable
        {
            get => _transferable;
            private set => Set(ref _transferable, value);
        }

        private int _nonTransferable;
        public int NonTransferable
        {
            get => _nonTransferable;
            set => Set(ref _nonTransferable, value);
        }

        private int _nonTransferableNotEffective;
        public int NonTransferableNotEffective
        {
            get => _nonTransferableNotEffective;
            private set => Set(ref _nonTransferableNotEffective, value);
        }

        private int _currentCount;
        public int CurrentCount
        {
            get => _currentCount;
            private set => Set(ref _currentCount, value);
        }

        private int _occurredOnCount;
        public int OccurredOnCount
        {
            get => _occurredOnCount;
            private set => Set(ref _occurredOnCount, value);
        }

        private int _transferablesRetainedForQuota;
        public int TransferablesRetainedForQuota
        {
            get => _transferablesRetainedForQuota;
            private set => Set(ref _transferablesRetainedForQuota, value);
        }

        private int _nonTransferablesRetainedForQuota;
        public int NonTransferablesRetainedForQuota
        {
            get => _nonTransferablesRetainedForQuota;
            private set => Set(ref _nonTransferablesRetainedForQuota, value);
        }

        private int _totalRetainedForQuota;
        public int TotalRetainedForQuota
        {
            get => _totalRetainedForQuota;
            private set => Set(ref _totalRetainedForQuota, value);
        }

        private double _transferFactor;
        public double TransferFactor
        {
            get => _transferFactor;
            private set => Set(ref _transferFactor, value);
        }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            private set => Set(ref _isLoading, value);
        }

        private string _summaryTitle = "";
        public string SummaryTitle
        {
            get => _summaryTitle;
            private set => Set(ref _summaryTitle, value);
        }

        private string _summarySubtitle = "";
        public string SummarySubtitle
        {
            get => _summarySubtitle;
            private set => Set(ref _summarySubtitle, value);
        }

        public SurplusDistributionPageViewModel(INavigationService nav, MainViewModel core)
        {
            _nav = nav;
            _core = core;

            BackCommand = new RelayCommand(() => _nav.Navigate(AppPage.Advice));
            ContinueCommand = new RelayCommand(() => _nav.Navigate(AppPage.Counting));

            _ = LoadAsync();
        }

        private async Task LoadAsync()
        {
            try
            {
                IsLoading = true;
                TransferLines.Clear();
                Recipients.Clear();

                var s = _core.LastSurplusDistributionSummary;
                if (s is null)
                {
                    SummaryTitle = "No surplus distribution summary available.";
                    SummarySubtitle = "";
                    return;
                }

                SummaryTitle = $"Distributed surplus: {s.SourceCandidateName}";
                SummarySubtitle = $"Count {s.FromCount} → {s.ToCount}";

                foreach (var line in s.Transfers)
                    TransferLines.Add(new AdviceCandidateLineVm(line.Name, line.Detail));

                // Detailed calculation (best-effort; never block the page if something is missing)
                await LoadDetailedAsync(s);
            }
            finally
            {
                IsLoading = false;
                await Task.CompletedTask;
            }
        }

        private async Task LoadDetailedAsync(SurplusDistributionSummary s)
        {
            try
            {
                using var countDb = new CountContext();
                using var rawDb = new RawBallotDbContext();

                var election = await countDb.Elections.AsNoTracking()
                    .FirstOrDefaultAsync(e => e.ElectionId == s.ElectionId);
                if (election is null) return;

                // Context
                OccurredOnCount = s.FromCount;
                CurrentCount = s.ToCount;
                Quota = election.Quota;

                // Resolve source candidate (prefer captured id, fallback to highest surplus elected in FromCount)
                CandidateCountState? source;
                if (s.SourceCandidateId.HasValue)
                {
                    source = await countDb.Candidates.AsNoTracking()
                        .FirstOrDefaultAsync(c => c.ElectionId == s.ElectionId && c.CountNumber == s.FromCount && c.CandidateId == s.SourceCandidateId.Value);
                }
                else
                {
                    source = await countDb.Candidates.AsNoTracking()
                        .Where(c => c.ElectionId == s.ElectionId && c.CountNumber == s.FromCount && c.Status == (int)CandidateStatus.Elected && c.Surplus > 0)
                        .OrderByDescending(c => c.Surplus)
                        .FirstOrDefaultAsync();
                }

                if (source is null) return;

                SurplusOfName = source.Name ?? "(unknown)";
                VotesAtCount = source.TotalVotes;
                Surplus = source.Surplus;

                // Determine continuing candidates in the FROM count
                var continuingCandidateIds = await countDb.Candidates.AsNoTracking()
                    .Where(c => c.ElectionId == s.ElectionId && c.CountNumber == s.FromCount && c.Status == (int)CandidateStatus.Running)
                    .Select(c => c.CandidateId)
                    .ToHashSetAsync();

                // Determine which ballots were in the last parcel for the source candidate
                var latestTransferCount = await countDb.BallotCurrentStates.AsNoTracking()
                    .Where(b => b.ElectionId == s.ElectionId && b.CurrentCandidateId == source.CandidateId)
                    .OrderByDescending(b => b.LatestCountTransfered)
                    .Select(b => b.LatestCountTransfered)
                    .FirstOrDefaultAsync();

                var sourceBallots = await countDb.BallotCurrentStates.AsNoTracking()
                    .Where(b => b.ElectionId == s.ElectionId
                             && b.CountNumber == latestTransferCount
                             && b.LatestCountTransfered == latestTransferCount
                             && b.CurrentCandidateId == source.CandidateId
                             && !b.IsExhausted)
                    .Select(b => new { b.RandomBallotId, b.CurrentPreference })
                    .ToListAsync();

                LastParcelVotes = sourceBallots.Count;
                if (LastParcelVotes == 0) return;

                // Load preferences
                var ballotIds = sourceBallots.Select(b => b.RandomBallotId).Distinct().ToList();
                var prefs = await (
                    from p in rawDb.BallotPreferences.AsNoTracking()
                    join bp in rawDb.BallotPapers.AsNoTracking() on p.RandomBallotId equals bp.RandomBallotId
                    where ballotIds.Contains(p.RandomBallotId) && bp.ElectionId == s.ElectionId
                    select new
                    {
                        p.RandomBallotId,
                        p.CandidateId,
                        p.Preference
                    }).ToListAsync();

                var prefsByBallot = prefs
                    .GroupBy(p => p.RandomBallotId)
                    .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Preference).ToList());

                // Compute next continuing preference (or exhausted)
                var nextPrefs = new List<(int? CandidateId, bool IsExhausted)>(sourceBallots.Count);
                foreach (var b in sourceBallots)
                {
                    if (!prefsByBallot.TryGetValue(b.RandomBallotId, out var prefList))
                    {
                        nextPrefs.Add((null, true));
                        continue;
                    }

                    var next = prefList.FirstOrDefault(p => p.Preference > b.CurrentPreference && continuingCandidateIds.Contains(p.CandidateId));
                    if (next is null)
                        nextPrefs.Add((null, true));
                    else
                        nextPrefs.Add((next.CandidateId, false));
                }

                NonTransferable = nextPrefs.Count(x => x.IsExhausted);
                Transferable = nextPrefs.Count - NonTransferable;

                // UI breakdown:
                // - NonTransferable: last-parcel ballots with no next continuing preference (retained with source candidate)
                // - NonTransferableNotEffective: exhausted increase caused by quota-trimming to force the source candidate
                //   down to exactly the quota.
                NonTransferableNotEffective = Math.Max(0, s.ExhaustedDelta);

                // Retained-for-quota stats (matches console logic)
                TotalRetainedForQuota = LastParcelVotes - Surplus;
                // Under this engine, "non-transferable" (no next continuing preference) ballots remain with the elected
                // candidate, and only quota-trimming creates exhausted ballots.
                NonTransferablesRetainedForQuota = NonTransferable;
                TransferablesRetainedForQuota = Math.Max(0, TotalRetainedForQuota - NonTransferablesRetainedForQuota);
                // NonTransferableNotEffective already computed above from ExhaustedDelta.

                // Transfer factor
                TransferFactor = 0;
                if (Transferable <= 0) return;

                if (TransferablesRetainedForQuota <= Surplus)
                    TransferFactor = 1;
                else
                    TransferFactor = (double)Surplus / (double)Transferable;

                // Build candidate recipient rows
                var recipientCounts = nextPrefs
                    .Where(x => !x.IsExhausted && x.CandidateId.HasValue)
                    .GroupBy(x => x.CandidateId!.Value)
                    .ToDictionary(g => g.Key, g => g.Count());

                // Candidate names in FROM count (good enough for display)
                var nameMap = await countDb.Candidates.AsNoTracking()
                    .Where(c => c.ElectionId == s.ElectionId && c.CountNumber == s.FromCount)
                    .Select(c => new { c.CandidateId, c.Name })
                    .ToDictionaryAsync(x => x.CandidateId, x => x.Name ?? "(unknown)");

                var working = new List<RowWork>();
                foreach (var kvp in recipientCounts)
                {
                    var total = kvp.Value;
                    var unitsExact = total * TransferFactor;
                    var units = (int)Math.Floor(unitsExact);
                    var rem = unitsExact - units;
                    working.Add(new RowWork(
                        CandidateId: kvp.Key,
                        Name: nameMap.TryGetValue(kvp.Key, out var nm) ? nm : "(unknown)",
                        TotalTransferables: total,
                        Units: units,
                        Remainder: rem));
                }

                // Decimal ranking
                working = working
                    .OrderByDescending(r => r.Remainder)
                    .ThenBy(r => r.CandidateId)
                    .ToList();

                for (int i = 0; i < working.Count; i++)
                    working[i] = working[i] with { DecimalRanking = i + 1 };

                int sumFloor = working.Sum(x => x.Units);
                int remaining = Math.Max(0, Surplus - sumFloor);

                // Stop "visually rounding up" when transfer factor is effectively 1.
                // If TransferFactor >= 0.999999, do NOT allocate remaining surplus by decimals.
                if (TransferFactor < 0.999999)
                {
                    // Allocate by decimals
                    for (int i = 0; i < working.Count && remaining > 0; i++)
                    {
                        working[i] = working[i] with { TransfersByDecimals = 1 };
                        remaining--;
                    }
                }

                foreach (var r in working)
                {
                    int final = r.Units + r.TransfersByDecimals;
                    Recipients.Add(new SurplusRecipientRowVm(
                        name: r.Name,
                        party: "Non-Party",
                        transferablesInLastParcel: r.TotalTransferables,
                        transferablesByUnits: r.Units,
                        decimals: r.Remainder,
                        decimalRanking: r.DecimalRanking,
                        transfersByDecimals: r.TransfersByDecimals,
                        transfers: final));
                }
            }
            catch
            {
                // Swallow: the page should still render even if detailed calc fails.
            }
        }

        private sealed record RowWork(
            int CandidateId,
            string Name,
            int TotalTransferables,
            int Units,
            double Remainder)
        {
            public int DecimalRanking { get; init; }
            public int TransfersByDecimals { get; init; }
        }
    }
}
