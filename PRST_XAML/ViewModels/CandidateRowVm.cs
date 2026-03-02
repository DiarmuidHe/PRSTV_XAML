using PRSTV_ConsoleApp.LocalDB;
using System;

namespace PRST_XAML.ViewModels
{
    public sealed class CandidateRowVm
    {
        // Main ctor: works for ANY source (EF row, count-state, etc.)
        public CandidateRowVm(
            string? name,
            int totalVotes,
            int status,
            int surplus,
            int? ballotsTransferredAmount,
            int quota)
        {
            Name = string.IsNullOrWhiteSpace(name) ? "-" : name;
            TotalVotes = totalVotes;
            Status = ((CandidateStatus)status).ToString();

            TransferredDisplay = ballotsTransferredAmount?.ToString() ?? "-";
            AvailableSurplus = surplus.ToString("N0");

            ToReachQuota = quota > 0
                ? Math.Max(0, quota - totalVotes).ToString("N0")
                : "-";
        }

        // Convenience ctor for your in-memory CandidateCountState (Counting page)
        public CandidateRowVm(CandidateCountState model, int quota = 0)
            : this(
                model.Name,
                model.TotalVotes,
                model.Status,
                model.Surplus,
                model.BallotsTransferredAmount,
                quota)
        { }

        public string Name { get; }
        public int TotalVotes { get; }
        public string TransferredDisplay { get; }
        public string Status { get; }
        public string AvailableSurplus { get; }
        public string ToReachQuota { get; }
    }
}