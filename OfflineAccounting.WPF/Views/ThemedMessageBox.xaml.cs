using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace OfflineAccounting.WPF.Views
{
    public partial class ThemedMessageBox : Window
    {
        public enum MessageType
        {
            Information,
            Success,
            Warning,
            Error
        }

        public ThemedMessageBox(string message, string title, MessageType type = MessageType.Information)
        {
            InitializeComponent();
            MessageText.Text = message;
            TitleText.Text = title;
            
            // Set appropriate icon and color based on type
            switch (type)
            {
                case MessageType.Success:
                    IconText.Text = "✅";
                    HeaderBorder.Background = new LinearGradientBrush(
                        Color.FromRgb(16, 185, 129), 
                        Color.FromRgb(5, 150, 105), 
                        90);
                    break;
                case MessageType.Warning:
                    IconText.Text = "⚠️";
                    HeaderBorder.Background = new LinearGradientBrush(
                        Color.FromRgb(245, 158, 11), 
                        Color.FromRgb(217, 119, 6), 
                        90);
                    break;
                case MessageType.Error:
                    IconText.Text = "❌";
                    HeaderBorder.Background = new LinearGradientBrush(
                        Color.FromRgb(239, 68, 68), 
                        Color.FromRgb(220, 38, 38), 
                        90);
                    break;
                default:
                    IconText.Text = "ℹ️";
                    break;
            }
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
            Close();
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // Static helper methods for easy usage
        public static void Show(string message, string title = "Information", MessageType type = MessageType.Information)
        {
            var dialog = new ThemedMessageBox(message, title, type);
            dialog.ShowDialog();
        }

        public static void ShowSuccess(string message, string title = "Success")
        {
            Show(message, title, MessageType.Success);
        }

        public static void ShowWarning(string message, string title = "Warning")
        {
            Show(message, title, MessageType.Warning);
        }

        public static void ShowError(string message, string title = "Error")
        {
            Show(message, title, MessageType.Error);
        }
    }
}
