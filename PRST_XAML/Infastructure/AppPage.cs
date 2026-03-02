namespace PRST_XAML.Infastructure
{
    /// <summary>
    /// Logical pages in the application.
    /// </summary>
    public enum AppPage
    {
        Home,
        NewElection,
        ChooseElection,
        Counting,

        Advice,
        SurplusDistribution,

        // Added to support the Solution-master selection flow without changing
        // the existing counting logic.
        PreCountBallotReview,
        EditBallot,
        ElectionResumeHub,
        StateOfPollReport,
        CountResultReport
    }
}
