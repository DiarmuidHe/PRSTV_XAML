using PRST_XAML.Abstractions;
using PRST_XAML.Commands;
using PRST_XAML.Infastructure;

namespace PRST_XAML.ViewModels.Pages
{
    public sealed class SurplusRecipientRowVm : ViewModelBase
    {
        public SurplusRecipientRowVm(
            string name,
            string party,
            int transferablesInLastParcel,
            int transferablesByUnits,
            double decimals,
            int decimalRanking,
            int transfersByDecimals,
            int transfers)
        {
            Name = name;
            Party = party;
            _transferablesInLastParcel = transferablesInLastParcel;
            TransferablesByUnits = transferablesByUnits;
            Decimals = decimals;
            DecimalRanking = decimalRanking;
            TransfersByDecimals = transfersByDecimals;
            Transfers = transfers;

            IncrementLastParcelCommand = new RelayCommand(() => TransferablesInLastParcel++);
            DecrementLastParcelCommand = new RelayCommand(() =>
            {
                if (TransferablesInLastParcel > 0) TransferablesInLastParcel--;
            });
        }

        public string Name { get; }
        public string Party { get; }

        private int _transferablesInLastParcel;
        public int TransferablesInLastParcel
        {
            get => _transferablesInLastParcel;
            set => Set(ref _transferablesInLastParcel, value);
        }

        public int TransferablesByUnits { get; }
        public double Decimals { get; }
        public int DecimalRanking { get; }
        public int TransfersByDecimals { get; }
        public int Transfers { get; }

        public RelayCommand IncrementLastParcelCommand { get; }
        public RelayCommand DecrementLastParcelCommand { get; }
    }
}
