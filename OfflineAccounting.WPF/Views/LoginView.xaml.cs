using OfflineAccounting.WPF.ViewModels;
using System.Windows.Controls;

namespace OfflineAccounting.WPF.Views
{
    public partial class LoginView : UserControl
    {
        public LoginView()
        {
            InitializeComponent();
            LoginPasswordBox.PasswordChanged += (s, e) => { if (DataContext is LoginViewModel vm) vm.Password = LoginPasswordBox.Password; };
            RegPasswordBox.PasswordChanged += (s, e) => { if (DataContext is LoginViewModel vm) vm.Password = RegPasswordBox.Password; };
            
            DataContextChanged += (s, e) =>
            {
                if (DataContext is LoginViewModel vm)
                {
                    vm.PropertyChanged += (s2, e2) =>
                    {
                        if (e2.PropertyName == nameof(LoginViewModel.ShowPassword) && !vm.ShowPassword)
                        {
                            // When switching back to password mode, sync the PasswordBox
                            LoginPasswordBox.Password = vm.Password;
                            RegPasswordBox.Password = vm.Password;
                        }
                    };
                }
            };
        }
    }
}
