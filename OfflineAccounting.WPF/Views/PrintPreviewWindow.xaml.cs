using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;

namespace OfflineAccounting.WPF.Views
{
    public partial class PrintPreviewWindow : Window
    {
        public PrintPreviewWindow(FixedDocument document)
        {
            InitializeComponent();
            docViewer.Document = document;
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            }
            else
            {
                DragMove();
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void FitToWindow_Click(object sender, RoutedEventArgs e)
        {
            docViewer.FitToWidth();
        }

        private void Zoom100_Click(object sender, RoutedEventArgs e)
        {
            docViewer.Zoom = 100;
        }

        private void Print_Click(object sender, RoutedEventArgs e)
        {
            docViewer.Print();
        }
    }
}
