using System.Windows.Controls;
using OfflineAccounting.WPF.ViewModels;

namespace OfflineAccounting.WPF.Views
{
    /// <summary>
    /// Interaction logic for ExpenseView.xaml
    /// </summary>
    public partial class ExpenseView : UserControl
    {
        public ExpenseView()
        {
            InitializeComponent();
        }
        private async void AddCategory_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (DataContext is ExpenseViewModel vm)
            {
                await vm.AddCategoryAsync(NewCatName.Text);
                NewCatName.Text = "";
            }
        }
    }
}
