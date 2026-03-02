using PRST_XAML.Abstractions;
using PRST_XAML.Infastructure;
using PRST_XAML.ViewModels.Pages;
using System;
using System.Windows;

namespace PRST_XAML
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _core;
        private readonly FrameNavigationService _nav;

        public MainWindow()
        {
            InitializeComponent();

            // Core counting VM (existing logic + DB behavior)
            _core = new MainViewModel();

            // Navigation service with factories (keeps pages lightweight)
            _nav = new FrameNavigationService(
                frame: MainFrame,
                homeVm: () => new HomePageViewModel(_nav),
                newElectionVm: () => new NewElectionPageViewModel(_nav, _core),
                chooseElectionVm: () => new ChooseElectionPageViewModel(_nav, _core),
                countingVm: () => new CountingPageViewModel(_nav, _core),
                adviceVm: () => new AdvicePageViewModel(_nav, _core),
                surplusVm: () => new SurplusDistributionPageViewModel(_nav, _core),
                preCountReviewVm: () => new PreCountBallotReviewPageViewModel(_nav, _core),
                editBallotVm: () => new EditBallotPageViewModel(_nav, _core),
                resumeHubVm: () => new ElectionResumeHubPageViewModel(_nav, _core),
                stateOfPollVm: () => new StateOfPollReportPageViewModel(_nav, _core),
                countResultVm: () => new CountResultReportPageViewModel(_nav, _core));

            // Start on Home
            _nav.Navigate(AppPage.Home);
        }
    }
}
