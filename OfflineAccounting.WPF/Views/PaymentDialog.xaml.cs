using System;
using System.Windows;
using System.Windows.Input;

namespace OfflineAccounting.WPF.Views
{
    public partial class PaymentDialog : Window
    {
        public DateTime PaymentDate { get; set; } = DateTime.Today;
        public decimal PaymentAmount { get; set; }
        public string PaymentMode { get; set; } = "Cash";
        public string BalanceDisplay { get; set; } = "₹ 0.00";
        
        public bool IsSaved { get; private set; } = false;

        public PaymentDialog(decimal balance)
        {
            InitializeComponent();
            DataContext = this;
            PaymentAmount = balance;
            BalanceDisplay = $"₹ {balance:N2}";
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
            IsSaved = false;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            IsSaved = false;
            Close();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (PaymentAmount <= 0)
            {
                MessageBox.Show("Please enter a valid payment amount.", "Invalid Amount", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            PaymentMode = PaymentModeCombo.SelectedItem?.ToString() ?? "Cash";
            IsSaved = true;
            Close();
        }
    }
}

