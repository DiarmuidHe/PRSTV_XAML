namespace PRST_XAML.Infastructure
{
    /// <summary>
    /// Small app-wide constants that are shared by pages/view-models.
    /// </summary>
    public static class AppConstants
    {
        /// <summary>
        /// Base URL for ballot images. The DB stores the object key / relative path in BallotPaperTBL.image_url.
        /// </summary>
        public const string BallotImageBaseUrl = "https://ballot-imgs.s3.us-east-1.amazonaws.com/raw-images/";
    }
}
