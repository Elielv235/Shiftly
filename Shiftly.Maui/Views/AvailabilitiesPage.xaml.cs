using Microsoft.Maui.Controls;
using Shiftly.Maui.ViewModels;

namespace Shiftly.Maui.Views
{
    public partial class AvailabilitiesPage : ContentPage
    {
        private readonly AvailabilitiesViewModel _viewModel;

        public AvailabilitiesPage(AvailabilitiesViewModel viewModel)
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
