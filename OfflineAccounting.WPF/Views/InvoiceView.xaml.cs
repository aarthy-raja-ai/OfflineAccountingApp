using System.Windows.Controls;
using System.Windows;
using OfflineAccounting.WPF.ViewModels;

namespace OfflineAccounting.WPF.Views
{
    public partial class InvoiceView : UserControl
    {
        public InvoiceView()
        {
            InitializeComponent();
        }

        private async void OnSaveClick(object sender, RoutedEventArgs e)
        {
            var vm = DataContext as InvoiceViewModel;
            if (vm != null)
            {
                await vm.SaveInvoiceAsync();
            }
            else
            {
                MessageBox.Show($"DataContext is null or not InvoiceViewModel. Type: {DataContext?.GetType().Name ?? "null"}", "Debug");
            }
        }
    }
}
