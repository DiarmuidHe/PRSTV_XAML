namespace PRST_XAML
{
    /// <summary>
    /// Small projection for displaying unfinished elections in the Choose Election page.
    /// </summary>
    public sealed class ElectionSummaryVm
    {
        public int ElectionId { get; set; }
        public int Seats { get; set; }
        public int SeatsFilled { get; set; }
        public int CurrentCount { get; set; }
        public int Quota { get; set; }

        public string SeatsDisplay => $"{SeatsFilled}/{Seats}";
    }
}
