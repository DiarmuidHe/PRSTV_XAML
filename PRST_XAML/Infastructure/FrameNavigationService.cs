using PRST_XAML.ViewModels.Pages;
using System;
using System.Collections.Generic;
using System.Windows.Controls;

namespace PRST_XAML.Infastructure
{
    /// <summary>
    /// Lightweight navigation service that hosts WPF Pages inside a Frame.
    /// Keeps Page code-behind minimal and stays MVVM-friendly.
    /// </summary>
    public sealed class FrameNavigationService : INavigationService
    {
        private readonly Frame _frame;
        private readonly Func<HomePageViewModel> _homeVm;
        private readonly Func<NewElectionPageViewModel> _newElectionVm;
        private readonly Func<ChooseElectionPageViewModel> _chooseElectionVm;
        private readonly Func<CountingPageViewModel> _countingVm;
        private readonly Func<AdvicePageViewModel> _adviceVm;
        private readonly Func<SurplusDistributionPageViewModel> _surplusVm;
        private readonly Func<PreCountBallotReviewPageViewModel> _preCountReviewVm;
        private readonly Func<EditBallotPageViewModel> _editBallotVm;
        private readonly Func<ElectionResumeHubPageViewModel> _resumeHubVm;
        private readonly Func<StateOfPollReportPageViewModel> _stateOfPollVm;
        private readonly Func<CountResultReportPageViewModel> _countResultVm;

        private readonly Stack<AppPage> _backStack = new();
        private bool _isNavigatingBack;

        public FrameNavigationService(
            Frame frame,
            Func<HomePageViewModel> homeVm,
            Func<NewElectionPageViewModel> newElectionVm,
            Func<ChooseElectionPageViewModel> chooseElectionVm,
            Func<CountingPageViewModel> countingVm,
            Func<AdvicePageViewModel> adviceVm,
            Func<SurplusDistributionPageViewModel> surplusVm,
            Func<PreCountBallotReviewPageViewModel> preCountReviewVm,
            Func<EditBallotPageViewModel> editBallotVm,
            Func<ElectionResumeHubPageViewModel> resumeHubVm,
            Func<StateOfPollReportPageViewModel> stateOfPollVm,
            Func<CountResultReportPageViewModel> countResultVm)
        {
            _frame = frame;
            _homeVm = homeVm;
            _newElectionVm = newElectionVm;
            _chooseElectionVm = chooseElectionVm;
            _countingVm = countingVm;
            _adviceVm = adviceVm;
            _surplusVm = surplusVm;
            _preCountReviewVm = preCountReviewVm;
            _editBallotVm = editBallotVm;
            _resumeHubVm = resumeHubVm;
            _stateOfPollVm = stateOfPollVm;
            _countResultVm = countResultVm;
        }

        public bool CanGoBack => _backStack.Count > 0;

        public void GoBack()
        {
            if (!CanGoBack) return;
            _isNavigatingBack = true;
            var previous = _backStack.Pop();
            Navigate(previous);
            _isNavigatingBack = false;
        }

        public void Navigate(AppPage page)
        {
            // push current page for Back unless we are currently going back
            if (!_isNavigatingBack && _frame.Content is Page current)
            {
                if (current.Tag is AppPage currentPage)
                    _backStack.Push(currentPage);
            }

            var next = CreatePage(page);
            next.Tag = page;
            _frame.Navigate(next);
        }

        private Page CreatePage(AppPage page)
        {
            return page switch
            {
                AppPage.Home => new Pages.HomePage { DataContext = _homeVm() },
                AppPage.NewElection => new Pages.NewElectionPage { DataContext = _newElectionVm() },
                AppPage.ChooseElection => new Pages.ChooseElectionPage { DataContext = _chooseElectionVm() },
                AppPage.Counting => new Pages.CountingPage { DataContext = _countingVm() },
                AppPage.Advice => new Pages.AdvicePage { DataContext = _adviceVm() },
                AppPage.SurplusDistribution => new Pages.SurplusDistributionPage { DataContext = _surplusVm() },
                AppPage.PreCountBallotReview => new Pages.PreCountBallotReviewPage { DataContext = _preCountReviewVm() },
                AppPage.EditBallot => new Pages.EditBallotPage { DataContext = _editBallotVm() },
                AppPage.ElectionResumeHub => new Pages.ElectionResumeHubPage { DataContext = _resumeHubVm() },
                AppPage.StateOfPollReport => new Pages.StateOfPollReportPage { DataContext = _stateOfPollVm() },
                AppPage.CountResultReport => new Pages.CountResultReportPage { DataContext = _countResultVm() },
                _ => throw new ArgumentOutOfRangeException(nameof(page), page, null)
            };
        }
    }
}
