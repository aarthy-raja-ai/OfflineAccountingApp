using OfflineAccounting.Domain.Models;
using System.Windows;
using System.Windows.Input;

namespace OfflineAccounting.WPF.Views
{
    public partial class OcrResultDialog : Window
    {
        public bool IsApplied { get; private set; }

        public OcrResultDialog(PurchaseOcrData ocrData)
        {
            InitializeComponent();
            PopulateData(ocrData);
        }

        private void PopulateData(PurchaseOcrData data)
        {
            SupplierText.Text = data.SupplierName ?? "Not detected";
            BillNumberText.Text = data.BillNumber ?? "Not detected";
            DateText.Text = data.BillDate?.ToString("dd-MM-yyyy") ?? "Not detected";
            TotalText.Text = data.TotalAmount.HasValue ? $"₹ {data.TotalAmount:N2}" : "Not detected";
            ItemsText.Text = $"{data.Items.Count} items";
            
            // Set confidence bar
            ConfidenceBar.Value = data.Confidence * 100;
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 1)
            {
                DragMove();
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            IsApplied = false;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            IsApplied = false;
            Close();
        }

        private void ApplyButton_Click(object sender, RoutedEventArgs e)
        {
            IsApplied = true;
            Close();
        }
    }
}
