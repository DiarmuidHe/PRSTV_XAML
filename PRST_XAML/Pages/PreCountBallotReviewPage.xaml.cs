using System.Windows.Controls;
using System.Windows.Input;

namespace PRST_XAML.Pages
{
    public partial class PreCountBallotReviewPage : Page
    {
        public PreCountBallotReviewPage()
        {
            InitializeComponent();
            Loaded += (_, __) =>
            {
                if (DataContext is PRST_XAML.ViewModels.Pages.PreCountBallotReviewPageViewModel vm)
                    _ = vm.LoadAsync();
            };
        }

        private void DataGridRow_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is DataGridRow row)
            {
                if (!row.IsSelected)
                    row.IsSelected = true;

                row.Focus();
                e.Handled = true; // prevents the "first click just focuses a cell" feel
            }
        }
    }
}