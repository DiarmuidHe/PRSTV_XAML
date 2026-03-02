using PRST_XAML.ViewModels.Pages;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PRST_XAML.Pages
{
    public partial class EditBallotPage : Page
    {
        private static readonly Regex DigitsOnly = new Regex("^[0-9]+$");

        public EditBallotPage()
        {
            InitializeComponent();
        }

        private void DataGridCell_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is not DataGridCell cell) return;

            if (!cell.IsFocused)
                cell.Focus();

            var grid = FindParent<DataGrid>(cell);
            if (grid is null) return;

            if (!cell.IsEditing && !cell.IsReadOnly)
            {
                grid.BeginEdit(e);
                e.Handled = true;
            }
        }

        // Attach these in XAML as EventSetters on the Preference editing TextBox
        private void Preference_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            // Allow empty via backspace etc. (this only handles typed characters)
            e.Handled = !DigitsOnly.IsMatch(e.Text);
        }

        private void Preference_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // block space
            if (e.Key == Key.Space)
                e.Handled = true;
        }

        private void Preference_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            if (!e.DataObject.GetDataPresent(DataFormats.Text))
            {
                e.CancelCommand();
                return;
            }

            var text = (e.DataObject.GetData(DataFormats.Text) as string) ?? "";
            text = text.Trim();

            // allow empty paste = clears field
            if (text.Length == 0) return;

            if (!DigitsOnly.IsMatch(text))
                e.CancelCommand();
        }

        // Optional: makes editing faster (click cell -> edit -> text selected)
        private void Preference_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (sender is TextBox tb)
                tb.SelectAll();
        }

        private static T? FindParent<T>(DependencyObject child) where T : DependencyObject
        {
            var parent = VisualTreeHelper.GetParent(child);
            if (parent is null) return null;
            return parent is T typed ? typed : FindParent<T>(parent);
        }
    }
}