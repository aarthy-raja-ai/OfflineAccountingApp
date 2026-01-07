using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace OfflineAccounting.WPF.Views
{
    public partial class ModernMessageBox : UserControl
    {
        public enum MessageType
        {
            Success,
            Warning,
            Error,
            Info
        }

        public ModernMessageBox()
        {
            InitializeComponent();
        }

        public static bool? Show(string message, string title, MessageType type = MessageType.Info, bool showCancel = false)
        {
            var window = new Window
            {
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                SizeToContent = SizeToContent.WidthAndHeight,
                ResizeMode = ResizeMode.NoResize,
                Topmost = true
            };

            var messageBox = new ModernMessageBox();
            messageBox.TitleText.Text = title;
            messageBox.MessageText.Text = message;

            // Set icon and colors based on type
            switch (type)
            {
                case MessageType.Success:
                    messageBox.IconBorder.Background = new SolidColorBrush(Color.FromRgb(220, 252, 231)); // green-100
                    messageBox.IconText.Foreground = new SolidColorBrush(Color.FromRgb(22, 163, 74)); // green-600
                    messageBox.IconText.Text = "✓";
                    break;
                case MessageType.Warning:
                    messageBox.IconBorder.Background = new SolidColorBrush(Color.FromRgb(254, 243, 199)); // yellow-100
                    messageBox.IconText.Foreground = new SolidColorBrush(Color.FromRgb(245, 158, 11)); // yellow-500
                    messageBox.IconText.Text = "⚠";
                    break;
                case MessageType.Error:
                    messageBox.IconBorder.Background = new SolidColorBrush(Color.FromRgb(254, 226, 226)); // red-100
                    messageBox.IconText.Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68)); // red-500
                    messageBox.IconText.Text = "✕";
                    break;
                case MessageType.Info:
                    messageBox.IconBorder.Background = new SolidColorBrush(Color.FromRgb(219, 234, 254)); // blue-100
                    messageBox.IconText.Foreground = new SolidColorBrush(Color.FromRgb(59, 130, 246)); // blue-500
                    messageBox.IconText.Text = "ℹ";
                    break;
            }

            if (showCancel)
            {
                messageBox.CancelButton.Visibility = Visibility.Visible;
            }

            bool? result = null;
            messageBox.OkButton.Click += (s, e) => { result = true; window.Close(); };
            messageBox.CancelButton.Click += (s, e) => { result = false; window.Close(); };

            window.Content = messageBox;
            window.ShowDialog();

            return result;
        }
    }
}
