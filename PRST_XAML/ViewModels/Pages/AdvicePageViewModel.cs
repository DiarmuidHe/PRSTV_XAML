using PRST_XAML.Abstractions;
using PRST_XAML.Commands;
using PRST_XAML.Infastructure;
using System.Threading.Tasks;

namespace PRST_XAML.ViewModels.Pages
{
    public sealed class AdvicePageViewModel : ViewModelBase
    {
        private readonly INavigationService _nav;
        private readonly MainViewModel _core;

        public MainViewModel Core => _core;

        public RelayCommand BackCommand { get; }
        public AsyncCommand ProceedCommand { get; }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            private set => Set(ref _isLoading, value);
        }

        public AdvicePageViewModel(INavigationService nav, MainViewModel core)
        {
            _nav = nav;
            _core = core;

            BackCommand = new RelayCommand(() => _nav.Navigate(AppPage.Counting));
            ProceedCommand = new AsyncCommand(ProceedAsync, () => _core.CanExecuteNextCount);

            _core.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.CanExecuteNextCount)
                    || e.PropertyName == nameof(MainViewModel.PlannedNextAction))
                {
                    ProceedCommand.RaiseCanExecuteChanged();
                }
            };

            _ = LoadAsync();
        }

        private async Task LoadAsync()
        {
            try
            {
                IsLoading = true;
                await _core.ComputeAdviceAsync();
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task ProceedAsync()
        {
            var plan = _core.PlannedNextAction;
            if (plan is null)
                return;

            if (plan.ActionType == NextActionType.SurplusDistribution)
            {
                await _core.ExecutePlannedStepAsync();
                _nav.Navigate(AppPage.SurplusDistribution);
                return;
            }

            if (plan.ActionType == NextActionType.Exclusion)
            {
                await _core.ExecutePlannedStepAsync();
                _nav.Navigate(AppPage.Counting);
                return;
            }

            // No planned action.
        }
    }
}
