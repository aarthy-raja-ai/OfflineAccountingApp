using System.Windows;

namespace OfflineAccounting.WPF.Views
{
    public partial class LoadingDialog : Window
    {
        public LoadingDialog(string message = "Processing... Please wait", string title = "Processing", string icon = "⏳")
        {
            InitializeComponent();
            MessageText.Text = message;
            TitleText.Text = title;
            IconText.Text = icon;
        }

        public void UpdateMessage(string message)
        {
            Dispatcher.Invoke(() =>
            {
                MessageText.Text = message;
            });
        }
    }
}
