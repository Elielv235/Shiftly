using Microsoft.Maui.Controls;
using Shiftly.Maui.ViewModels;

namespace Shiftly.Maui.Views
{
    public partial class ShiftSwapsPage : ContentPage
    {
        private readonly ShiftSwapsViewModel _viewModel;

        public ShiftSwapsPage(ShiftSwapsViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            BindingContext = _viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await _viewModel.LoadAsync();
        }
    }
}
