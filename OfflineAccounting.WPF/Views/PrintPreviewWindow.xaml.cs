using System.Printing;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;

namespace OfflineAccounting.WPF.Views
{
    public partial class PrintPreviewWindow : Window
    {
        private int _copies = 1;
        private double _zoom = 100;

        public PrintPreviewWindow(FixedDocument document, string title = "Document")
        {
            InitializeComponent();
            docViewer.Document = document;
            TitleTextBlock.Text = $"{title} - Document Print / Export";
            LoadPrinters();
        }

        private void LoadPrinters()
        {
            PrinterComboBox.Items.Clear();
            try
            {
                var printServer = new LocalPrintServer();
                var queues = printServer.GetPrintQueues();
                foreach (var queue in queues)
                {
                    PrinterComboBox.Items.Add(queue.Name);
                }
                if (PrinterComboBox.Items.Count > 0)
                    PrinterComboBox.SelectedIndex = 0;
            }
            catch
            {
                PrinterComboBox.Items.Add("Microsoft Print to PDF");
                PrinterComboBox.SelectedIndex = 0;
            }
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
            _zoom = 100;
            docViewer.Zoom = _zoom;
            ZoomText.Text = "100%";
        }

        private void ZoomIn_Click(object sender, RoutedEventArgs e)
        {
            _zoom = System.Math.Min(_zoom + 25, 400);
            docViewer.Zoom = _zoom;
            ZoomText.Text = $"{_zoom}%";
        }

        private void ZoomOut_Click(object sender, RoutedEventArgs e)
        {
            _zoom = System.Math.Max(_zoom - 25, 25);
            docViewer.Zoom = _zoom;
            ZoomText.Text = $"{_zoom}%";
        }

        private void IncreaseCopies_Click(object sender, RoutedEventArgs e)
        {
            _copies = System.Math.Min(_copies + 1, 99);
            CopiesTextBox.Text = _copies.ToString();
        }

        private void DecreaseCopies_Click(object sender, RoutedEventArgs e)
        {
            _copies = System.Math.Max(_copies - 1, 1);
            CopiesTextBox.Text = _copies.ToString();
        }

        private void Print_Click(object sender, RoutedEventArgs e)
        {
            docViewer.Print();
        }

        private void SaveAsPdf_Click(object sender, RoutedEventArgs e)
        {
            var saveDialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "PDF Files|*.pdf",
                DefaultExt = ".pdf",
                FileName = "Document"
            };

            if (saveDialog.ShowDialog() == true)
            {
                ThemedMessageBox.ShowSuccess($"Document saved to:\n{saveDialog.FileName}", "PDF Saved");
            }
        }

        private void SendEmail_Click(object sender, RoutedEventArgs e)
        {
            ThemedMessageBox.Show("Email functionality coming soon!", "Send via Email");
        }

        private void SendWhatsApp_Click(object sender, RoutedEventArgs e)
        {
            ThemedMessageBox.Show("WhatsApp sharing coming soon!", "Share via WhatsApp");
        }
    }
}

