using Microsoft.Maui.Controls;
using Shiftly.Maui.ViewModels;

namespace Shiftly.Maui.Views
{
    public partial class RegisterPage : ContentPage
    {
        public RegisterPage(RegisterViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}
