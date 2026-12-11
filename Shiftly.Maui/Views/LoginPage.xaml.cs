using Microsoft.Maui.Controls;
using Shiftly.Maui.ViewModels;

namespace Shiftly.Maui.Views
{
    public partial class LoginPage : ContentPage
    {
        public LoginPage(LoginViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}
