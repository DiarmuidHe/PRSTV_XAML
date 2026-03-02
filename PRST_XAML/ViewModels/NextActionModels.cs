using System.Collections.Generic;

namespace PRST_XAML
{
    public enum NextActionType
    {
        None,
        SurplusDistribution,
        Exclusion
    }

    public sealed class NextActionPlan
    {
        public int ElectionId { get; set; }
        public int FromCount { get; set; }
        public NextActionType ActionType { get; set; }

        // Surplus distribution
        public int? SourceCandidateId { get; set; }
        public string? SourceCandidateName { get; set; }
        public int? SurplusAmount { get; set; }

        // Exclusion
        public List<int> ExcludedCandidateIds { get; } = new();
        public List<string> ExcludedCandidateNames { get; } = new();
    }

    public sealed record TransferLine(string Name, string Detail);

    public sealed class SurplusDistributionSummary
    {
        public int ElectionId { get; set; }
        public int FromCount { get; set; }
        public int ToCount { get; set; }
        public string SourceCandidateName { get; set; } = "";

        // ExhaustedAfter - ExhaustedBefore for the count transition.
        // Used to split ordinary non-transferables from "Non-Transferable Not Effective" (quota-trimming).
        public int ExhaustedDelta { get; set; }

        // Optional: captured when known by the UI workflow.
        public int? SourceCandidateId { get; set; }
        public List<TransferLine> Transfers { get; } = new();
    }

    public sealed class AdviceCandidateLineVm
    {
        public AdviceCandidateLineVm(string name, string detail)
        {
            Name = name;
            Detail = detail;
        }

        public string Name { get; }
        public string Detail { get; }
    }
}
